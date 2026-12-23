\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ Licensed under the Apache License, Version 2.0 (the "License");
\ you may not use this file except in compliance with the License.
\ You may obtain a copy of the License at
\
\     http://www.apache.org/licenses/LICENSE-2.0
\
\ Unless required by applicable law or agreed to in writing, software
\ distributed under the License is distributed on an "AS IS" BASIS,
\ WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
\ See the License for the specific language governing permissions and
\ limitations under the License.

\ An unpacker for the LHA archives of one file, method -lh5- (and -lh0-, stored): the YM music
\ files of the Atari ST scene are packed this way. Written from the public description of the
\ method (a sliding window of 8 KiB, Huffman codes for the letters and lengths, and for the
\ distances), standard Forth, no tables of codes: the Huffman codes are canonical, so they are
\ read bit by bit. Level 0 headers only. It is made to be small, not fast.
\   ( addr len ) lha-unpack ( -- addr' len' )    the data of the first file of the archive, in
\                                                memory that is allocated (free it when done)
\ It throws -1 after saying why when the archive is not one it understands.

decimal

variable lh-src   variable lh-end   variable lh-acc   variable lh-n
: lh-bit ( -- b )
   lh-n @ 0= if
      lh-src @ lh-end @ < if lh-src @ c@ 1 lh-src +! else 0 then lh-acc !  8 lh-n !
   then
   -1 lh-n +!  lh-acc @ lh-n @ rshift 1 and ;
: lh-bits ( n -- v )   0 swap 0 ?do 2* lh-bit or loop ;

( ---- Canonical Huffman codes ---- )
\ a code is: a constant (or -1), 17 counts by length, the symbols sorted by length then number
1 17 + 512 + constant hf-cells
: hf-new ( -- )   create hf-cells cells allot ;
: hf-count ( h -- a )   cell+ ;
: hf-sym ( h -- a )   18 cells + ;
create hf-offs 18 cells allot
: hf-build ( h lens n -- )
   { h lens n }
   -1 h !
   17 0 do 0 i cells h hf-count + ! loop
   n 0 do  lens i cells + @  cells h hf-count + 1 swap +!  loop
   0 hf-offs !  0 hf-offs cell+ !
   17 1 do  i cells hf-offs + @  i cells h hf-count + @ +  i 1+ cells hf-offs + !  loop
   n 0 do
      lens i cells + @ ?dup if
         dup cells hf-offs + @  i swap cells h hf-sym + !
         cells hf-offs + 1 swap +!
      then
   loop ;
: hf-const! ( h c -- )   swap ! ;
variable hd-code   variable hd-first   variable hd-index
: hf-decode ( h -- sym )
   dup @ 0< 0= if @ exit then
   0 hd-code !  0 hd-first !  0 hd-index !
   17 1 do
      hd-code @ lh-bit or hd-code !
      dup hf-count i cells + @                                    ( h count )
      hd-code @ over - hd-first @ < if
         drop  hd-code @ hd-first @ - hd-index @ +  cells swap hf-sym + @  unloop exit
      then
      dup hd-index +!  hd-first +!                                 ( h )
      hd-first @ 2* hd-first !  hd-code @ 2* hd-code !
   loop
   ." bad Huffman code in the archive" cr -1 throw ;

( ---- The three codes of a block ---- )
510 constant lh-nc
hf-new hf-t   hf-new hf-c   hf-new hf-p
create lh-clen 512 cells allot   create lh-tlen 32 cells allot   create lh-plen 32 cells allot
variable lh-special   variable lh-cnt-n

: lh-read-pt ( h lens nn nbit special -- )
   lh-special !  { h lens nn nbit }
   nbit lh-bits lh-cnt-n !
   lh-cnt-n @ 0= if
      nbit lh-bits  nn 0 do 0 lens i cells + ! loop  h swap hf-const!  exit
   then
   0
   begin dup lh-cnt-n @ < while
      3 lh-bits  dup 7 = if begin lh-bit while 1+ repeat then
      over cells lens + !  1+
      dup lh-special @ = if 2 lh-bits 0 ?do 0 over cells lens + ! 1+ loop then
   repeat
   begin dup nn < while 0 over cells lens + ! 1+ repeat drop
   h lens nn hf-build ;

: lh-read-c ( -- )
   9 lh-bits dup 0= if
      drop 9 lh-bits  lh-nc 0 do 0 lh-clen i cells + ! loop  hf-c swap hf-const!  exit
   then
   lh-cnt-n !  0
   begin dup lh-cnt-n @ < while
      hf-t hf-decode
      dup 2 > if
         2 - over cells lh-clen + !  1+
      else
         dup 0= if drop 1 else 1 = if 4 lh-bits 3 + else 9 lh-bits 20 + then then
         0 ?do 0 over cells lh-clen + ! 1+ loop
      then
   repeat
   begin dup lh-nc < while 0 over cells lh-clen + ! 1+ repeat drop
   hf-c lh-clen lh-nc hf-build ;

: lh-dist ( -- n )
   hf-p hf-decode  dup 0= if exit then
   1- dup lh-bits swap 1 swap lshift + ;

variable lh-out   variable lh-osz   variable lh-pos   variable lh-block
: lh-decode ( src len out osz -- )
   lh-osz !  lh-out !  over + lh-end !  lh-src !
   0 lh-n !  0 lh-pos !  0 lh-block !
   begin lh-pos @ lh-osz @ < while
      lh-block @ 0= if
         16 lh-bits lh-block !
         hf-t lh-tlen 19 5 3 lh-read-pt   lh-read-c   hf-p lh-plen 14 4 -1 lh-read-pt
      then
      -1 lh-block +!
      hf-c hf-decode
      dup 256 < if
         lh-pos @ lh-out @ + c!  1 lh-pos +!
      else
         253 -  lh-dist  lh-pos @ swap - 1-                       ( len from )
         swap 0 ?do
            lh-pos @ lh-osz @ < if
               dup 0< if 0 else dup lh-out @ + c@ then
               lh-pos @ lh-out @ + c!  1 lh-pos +!
            then
            1+
         loop drop
      then
   repeat ;

( ---- The archive: one header, then the packed data ---- )
variable lha-a   variable lha-len
: lha-b ( off -- b )   lha-a @ + c@ ;
: lha-32 ( off -- n )   dup lha-b over 1+ lha-b 8 lshift or over 2 + lha-b 16 lshift or swap 3 + lha-b 24 lshift or ;
: lha-method? ( a n -- f )   0 do dup i + c@  i 2 + lha-b <> if drop 0 unloop exit then loop drop -1 ;

\ the CRC-16 of the data (polynomial $a001, bit by bit), kept in the header after the name
: lha-crc ( addr len -- crc )
   0 -rot  0 ?do
      dup i + c@  rot xor
      8 0 do  dup 1 and if 1 rshift $a001 xor else 1 rshift then  loop
      swap
   loop drop ;
: lha-check ( addr len -- )
   2dup lha-crc   21 lha-b 22 + dup lha-b swap 1+ lha-b 8 lshift or
   <> if ." the CRC of the archive does not match: damaged file, or a bug of the unpacker" cr -1 throw then
   2drop ;
: lha-unpack ( addr len -- addr' len' )
   lha-len !  lha-a !
   lha-len @ 22 < if ." not an LHA archive (too short)" cr -1 throw then
   20 lha-b 0<> if ." LHA header of level " 20 lha-b . ." : only level 0 is read" cr -1 throw then
   0 lha-b 2 +                                                   ( data offset )
   7 lha-32  11 lha-32                                           ( data psz osz )
   s" -lh5-" lha-method? if
      dup allocate throw >r
      2 pick lha-a @ +  2 pick  r@  3 pick  lh-decode
      nip nip r> swap  2dup lha-check exit
   then
   s" -lh0-" lha-method? if
      dup allocate throw >r
      2 pick lha-a @ +  r@  2 pick move
      nip nip r> swap  2dup lha-check exit
   then
   ." LHA method " 2 lha-b emit 3 lha-b emit 4 lha-b emit 5 lha-b emit ."  is not read (only -lh5- and -lh0-)" cr -1 throw ;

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

\ Tests of the LHA unpacker and of the YM player. Plain standard Forth: lugforth, lugforth-mini,
\ gforth.   lugforth examples/music/ym2149/ymf_tests.fs
\ The last line says PASS or FAIL. The files go to /tmp/claude/.
\ The two packed archives below were made with a small encoder written for the purpose (LHA
\ method -lh5-, tables of Huffman codes, literals and matches); lhasa unpacks them to the original
\ bytes. The unpacker was also compared byte for byte with lhasa on two real YM files of 50 KB
\ and 130 KB (and the CRC of each archive is checked by lha-unpack at every run).

include ymf.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;
variable bl   variable bh   variable bn
: between? ( n lo hi -- f )   bh ! bl ! dup bn !  bl @ >=  bn @ bh @ <=  and ;

\ a text of 637 bytes, packed to 339 (it starts with "Atari while Spectrum three squ")
create fx-lzh
   $1c c, $e7 c, $2d c, $6c c, $68 c, $35 c, $2d c, $34 c, $01 c, $00 c, $00 c, $7d c, $02 c, $00 c, $00 c, $00 c,
   $00 c, $21 c, $5a c, $20 c, $00 c, $06 c, $66 c, $78 c, $2e c, $74 c, $78 c, $74 c, $cd c, $f6 c, $01 c, $02 c,
   $5a c, $b4 c, $00 c, $46 c, $da c, $88 c, $79 c, $df c, $80 c, $7b c, $22 c, $19 c, $54 c, $6a c, $23 c, $91 c,
   $53 c, $06 c, $05 c, $07 c, $c0 c, $82 c, $0a c, $16 c, $88 c, $aa c, $0a c, $73 c, $77 c, $62 c, $41 c, $96 c,
   $4a c, $db c, $2d c, $ae c, $7e c, $71 c, $92 c, $74 c, $b3 c, $08 c, $21 c, $ac c, $00 c, $34 c, $ac c, $ad c,
   $d6 c, $d1 c, $b1 c, $21 c, $82 c, $12 c, $a2 c, $09 c, $eb c, $2a c, $5b c, $65 c, $d5 c, $03 c, $51 c, $61 c,
   $10 c, $5b c, $f7 c, $70 c, $d8 c, $40 c, $2b c, $d2 c, $ee c, $02 c, $8f c, $22 c, $0a c, $c6 c, $fe c, $c3 c,
   $ef c, $5a c, $87 c, $5d c, $a1 c, $80 c, $de c, $56 c, $80 c, $86 c, $09 c, $6a c, $31 c, $f4 c, $59 c, $aa c,
   $5c c, $c7 c, $89 c, $10 c, $bd c, $8a c, $ba c, $ac c, $70 c, $7f c, $fa c, $78 c, $f5 c, $9e c, $3d c, $6c c,
   $4d c, $ae c, $c0 c, $ac c, $f2 c, $06 c, $2e c, $fc c, $31 c, $01 c, $2e c, $f2 c, $53 c, $2b c, $31 c, $0b c,
   $50 c, $35 c, $bb c, $6e c, $f1 c, $78 c, $7d c, $8c c, $a8 c, $cd c, $de c, $59 c, $52 c, $54 c, $a4 c, $bb c,
   $0a c, $20 c, $6c c, $0e c, $12 c, $70 c, $a9 c, $a3 c, $40 c, $82 c, $58 c, $d9 c, $16 c, $7f c, $7a c, $d3 c,
   $d0 c, $14 c, $a9 c, $94 c, $fd c, $3c c, $23 c, $18 c, $1a c, $2f c, $50 c, $68 c, $18 c, $78 c, $47 c, $1a c,
   $e3 c, $aa c, $84 c, $02 c, $70 c, $a4 c, $63 c, $93 c, $96 c, $dd c, $8b c, $7c c, $85 c, $88 c, $8b c, $a1 c,
   $c8 c, $cb c, $07 c, $1d c, $52 c, $81 c, $5a c, $c9 c, $40 c, $dc c, $19 c, $b5 c, $1a c, $40 c, $9e c, $be c,
   $70 c, $a1 c, $e9 c, $42 c, $6b c, $7c c, $bc c, $fa c, $4d c, $c0 c, $63 c, $26 c, $7d c, $8f c, $2e c, $8e c,
   $a3 c, $21 c, $ea c, $d9 c, $68 c, $4a c, $d9 c, $91 c, $61 c, $d6 c, $cb c, $8b c, $34 c, $af c, $9c c, $43 c,
   $4e c, $86 c, $19 c, $0e c, $c5 c, $d7 c, $4b c, $c2 c, $23 c, $65 c, $c3 c, $f1 c, $9c c, $db c, $9c c, $5d c,
   $19 c, $b4 c, $5d c, $a3 c, $77 c, $e1 c, $5d c, $3d c, $9d c, $b9 c, $39 c, $bc c, $8b c, $c5 c, $89 c, $ee c,
   $e5 c, $d7 c, $f3 c, $5b c, $70 c, $cb c, $ed c, $f8 c, $89 c, $e7 c, $a2 c, $79 c, $bd c, $ec c, $a3 c, $7f c,
   $ab c, $83 c, $3f c, $a7 c, $3f c, $27 c, $7d c, $59 c, $66 c, $c8 c, $9c c, $c5 c, $c7 c, $e0 c, $cd c, $ee c,
   $1c c, $ec c, $00 c,
here fx-lzh - constant fx-len
\ a YM6 file: 50 frames at 50 Hz, A4 on channel A (the period 284 at 2 MHz), 873 bytes packed to 135
create ym6-lzh
   $1d c, $93 c, $2d c, $6c c, $68 c, $35 c, $2d c, $67 c, $00 c, $00 c, $00 c, $69 c, $03 c, $00 c, $00 c, $00 c,
   $00 c, $21 c, $5a c, $20 c, $00 c, $07 c, $74 c, $6f c, $6e c, $65 c, $2e c, $79 c, $6d c, $2d c, $c4 c, $00 c,
   $4f c, $4b c, $70 c, $00 c, $46 c, $7e c, $be c, $aa c, $a2 c, $b2 c, $89 c, $b5 c, $d4 c, $45 c, $44 c, $9a c,
   $42 c, $9e c, $45 c, $15 c, $15 c, $44 c, $3c c, $d4 c, $13 c, $f4 c, $99 c, $95 c, $d4 c, $1c c, $66 c, $68 c,
   $e0 c, $bf c, $f0 c, $79 c, $c4 c, $f7 c, $06 c, $96 c, $43 c, $90 c, $01 c, $23 c, $c2 c, $da c, $52 c, $b1 c,
   $b8 c, $94 c, $ea c, $d2 c, $00 c, $13 c, $c2 c, $62 c, $86 c, $73 c, $75 c, $cf c, $9a c, $e3 c, $00 c, $bc c,
   $77 c, $7a c, $1e c, $d2 c, $10 c, $5f c, $1a c, $e8 c, $d7 c, $3d c, $80 c, $aa c, $10 c, $d2 c, $46 c, $4c c,
   $c4 c, $88 c, $76 c, $42 c, $82 c, $53 c, $44 c, $68 c, $71 c, $cf c, $e2 c, $a3 c, $48 c, $6f c, $bd c, $77 c,
   $b3 c, $7b c, $4a c, $f6 c, $16 c, $69 c, $00 c,
here ym6-lzh - constant ym6-len

: put-file ( a n addr len -- )   w/o create-file throw >r  r@ write-file throw  r> close-file throw ;
: str= ( a1 a2 n -- f )   0 do over i + c@ over i + c@ <> if 2drop 0 unloop exit then loop 2drop -1 ;

: t-lha
   fx-lzh fx-len lha-unpack                       ( addr len )
   dup 637 =                                      s" the unpacked text has its length" check
   over s" Atari while Spectrum three squ" drop swap 30 str=
                                                  s" and its first bytes" check
   over 636 + c@ [char] o =                       s" and its last byte" check
   drop free throw ;

\ a stored archive (-lh0-) of five bytes, made here
create st-lzh 64 allot
create hello 5 allot   s" HELLO" hello swap move
: sb! ( b off -- )   st-lzh + c! ;
: t-stored
   st-lzh 64 0 fill
   23 0 sb!  [char] - 2 sb!  [char] l 3 sb!  [char] h 4 sb!  [char] 0 5 sb!  [char] - 6 sb!
   5 7 sb!  5 11 sb!  $20 19 sb!  0 20 sb!  1 21 sb!  [char] x 22 sb!
   hello 5 lha-crc dup $ff and 23 sb!  8 rshift 24 sb!
   hello st-lzh 25 + 5 move
   st-lzh 30 lha-unpack  5 =  swap hello 5 str=  and
                                                  s" a stored archive is unpacked" check ;

: t-ym6
   ym6-lzh ym6-len s" /tmp/claude/ym6_test.ym" put-file
   s" ymf-wav /tmp/claude/ym6_test.ym /tmp/claude/ym6_test.wav" evaluate
   ymf-frames @ 50 =  ymf-freq @ 50 =  and  ymf-clock @ 2000000 = and
   ymf-inter @ 0<> and  ymf-loopf @ 10 = and      s" the header of a YM6 file is read" check
   ymf-name @ s" Test tone" drop 9 str=           s" the name is there" check
   ymf-done @ 44100 =                             s" one second of sound" check ;

create wavbuf 200000 allot   variable wlen
: s16 ( addr -- n )   dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: left@ ( i -- n )   4 * 44 + wavbuf + s16 ;
: crossings ( frames -- c )   0 swap 1 ?do  i 1- left@ 0< i left@ 0< <> if 1+ then  loop ;
: t-pitch
   s" /tmp/claude/ym6_test.wav" r/o open-file throw >r
   wavbuf 200000 r@ read-file throw wlen !  r> close-file throw
   22050 crossings 436 444 between?               s" the file plays A4: 440 Hz" check ;

: t-loop
   1 ymf-loops !
   s" ymf-wav /tmp/claude/ym6_test.ym /tmp/claude/ym6_test.wav" evaluate
   0 ymf-loops !
   ymf-done @ 79380 =                             s" the loop plays frames 10 to 50 once more (90 frames)" check ;

s" mkdir -p /tmp/claude" system
t-lha t-stored t-ym6 t-pitch t-loop
fails @ 0= [if] .( PASS ymf) cr [else] .( FAIL ymf) cr [then]
bye

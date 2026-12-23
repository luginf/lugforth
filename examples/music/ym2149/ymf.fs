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

\ A YM music file of the Atari ST scene (the registers of the YM2149 written 50 times a second,
\ usually packed with LHA) played into a WAV file with the emulator of this folder.
\   lugforth -e "include examples/music/ym2149/ymf.fs" -e "ymf-wav song.ym song.wav" -e bye
\   (a file given first, `lugforth ymf.fs -e ...`, does not run the -e that follow it)
\   gforth   examples/music/ym2149/ymf.fs -e "ymf-wav song.ym song.wav" -e bye
\ `ymf-info song.ym` prints the title, author, comment and length. `n ymf-loops !` plays the loop
\ n more times (0 by default); `n ymf-limit !` stops after n seconds (0: the whole song).
\ Formats: YM2! YM3! YM3b YM5! YM6! (the interleaved and the plain order of the registers), packed
\ with LHA (-lh5-) or not. NOT played: the effects of YM5/YM6 (SID voices, sync buzzer, digidrums,
\ the digital drums of YM2): their registers are written as plain values, so a song that uses
\ them sounds without them. Plain standard Forth.

[undefined] ay-reset [if] include ym2149.fs [then]
[undefined] lha-unpack [if] include lha.fs [then]
[undefined] wav-open [if] include ../ym2612/wav.fs [then]

variable ymf-a   variable ymf-len   variable ymf-loops   variable ymf-limit
variable ymf-frames   variable ymf-clock   variable ymf-freq   variable ymf-loopf
variable ymf-inter   variable ymf-regs   variable ymf-base
variable ymf-name   variable ymf-author   variable ymf-comment      \ addresses of the strings
variable ymf-f   variable ymf-left   variable ymf-done   variable ymf-acc
create ymf-empty 0 c,
: yb ( off -- b )   ymf-a @ + c@ ;
: yb16 ( off -- n )   dup yb 8 lshift swap 1+ yb or ;               \ big endian
: yb32 ( off -- n )   dup yb16 16 lshift swap 2 + yb16 or ;
: ymf-id? ( a n -- f )   0 do dup i + c@ i yb <> if drop 0 unloop exit then loop drop -1 ;
: ymf-skip-z ( off -- off' )   begin dup yb 0<> while 1+ repeat 1+ ;
: ymf-str ( off -- a )   ymf-a @ + ;
: ymf-ztype ( a -- )   dup begin dup c@ while 1+ repeat over - type ;

: ymf-slurp ( a n -- addr len )
   r/o open-file throw >r
   r@ file-size throw drop dup allocate throw swap 2dup r@ read-file throw drop
   r> close-file throw ;

: ymf-plain ( tail -- )                                              \ YM2! YM3! YM3b: 14 registers, interleaved
   ymf-len @ 4 - swap - 14 / ymf-frames !
   14 ymf-regs !  -1 ymf-inter !  4 ymf-base !
   2000000 ymf-clock !  50 ymf-freq !  0 ymf-loopf !
   ymf-empty ymf-name !  ymf-empty ymf-author !  ymf-empty ymf-comment ! ;

: ymf-parse ( -- )
   s" YM6!" ymf-id? s" YM5!" ymf-id? or if
      12 yb32 ymf-frames !
      16 yb32 1 and 0<> ymf-inter !
      22 yb32 ymf-clock !   26 yb16 ymf-freq !   28 yb32 ymf-loopf !
      16 ymf-regs !
      34 32 yb16 +                                                    ( off after the extra data )
      20 yb16 0 ?do  dup yb32 4 + +  loop                             \ the digidrums, skipped
      dup ymf-str ymf-name !  ymf-skip-z
      dup ymf-str ymf-author !  ymf-skip-z
      dup ymf-str ymf-comment !  ymf-skip-z
      ymf-base !  exit
   then
   s" YM3!" ymf-id? s" YM2!" ymf-id? or if 0 ymf-plain exit then
   s" YM3b" ymf-id? if  ymf-len @ 4 - yb32 ymf-loopf !  4 ymf-plain  exit then
   ." not a YM file this player reads (YM2! YM3! YM3b YM5! YM6!)" cr -1 throw ;

: ymf-packed? ( addr -- f )
   dup 2 + c@ [char] - =  over 3 + c@ [char] l = and  swap 4 + c@ [char] h = and ;
: ymf-load ( a n -- )                                                \ the file called a n
   ymf-slurp                                                          ( addr len )
   over ymf-packed? if  over >r lha-unpack  r> free throw  then
   ymf-len !  ymf-a !
   ymf-parse ;

: ymf-reg ( frame reg -- v )
   ymf-inter @ if ymf-frames @ * + else swap ymf-regs @ * + then  ymf-base @ + yb ;
\ the format (YM2! YM3! YM3b YM5! YM6!), and what is not played
: ymf-fmt ( -- a n )   ymf-a @ 4 ;
: ymf-v56? ( -- f )   0 yb [char] Y = 1 yb [char] M = and  2 yb [char] 5 [char] 7 within and ;
: ymf-fx? ( -- f )   \ YM5/6: bits that a plain song leaves at 0 (high bits of 1 3 6 8 9 10, registers 14 15): a guess
   ymf-v56? 0= if 0 exit then
   ymf-frames @ 0 ?do
      i 1 ymf-reg $f0 and  i 3 ymf-reg $f0 and or  i 6 ymf-reg $e0 and or
      i 8 ymf-reg $e0 and or  i 9 ymf-reg $e0 and or  i 10 ymf-reg $e0 and or
      i 14 ymf-reg i 15 ymf-reg or or
      if -1 unloop exit then
   loop 0 ;
: ymf-note ( -- )
   ymf-v56? if
      ."  (support incomplete: the effects of YM5/YM6 are not played" ymf-fx? if ."  - this song seems to use some" else ."  - none detected in this song" then ." )"
   then ;
: ymf-print ( -- )
   ." Format " ymf-fmt type ymf-note cr
   ymf-name @ ymf-ztype  ymf-author @ c@ if ."  - " ymf-author @ ymf-ztype then cr
   ymf-comment @ c@ if ymf-comment @ ymf-ztype cr then
   ymf-frames @ . ." frames at " ymf-freq @ . ." Hz (" ymf-frames @ ymf-freq @ / . ." s), clock "
   ymf-clock @ . ." Hz, loop at frame " ymf-loopf @ . cr ;
\ what the words of this file and of ymf_play.fs do, said when one is called without a file name
: ymf-usage ( -- )
   cr ." YM files (Atari ST), plain or LHA packed:" cr
   ."   ymf-info song.ym              title, author, comment, length" cr
   ."   ymf-wav song.ym song.wav      render to a WAV file (n ymf-loops ! to repeat the loop)" cr
   ."   ymf-play song.ym              play on the sound card (SDL2 build, ymf_play.fs)" cr
   ."   ui_ayplayer.fs                the player (.ym and .ay) in a window, with a file selector" cr
   ."   e.g. lugforth -e 'include examples/music/ym2149/ymf_play.fs' -e 'ymf-play song.ym' -e bye" cr ;
\ ymf-info song.ym : title, author, comment, length, clock (nothing is played)
: ymf-info ( "in.ym" -- )   parse-name dup 0= if 2drop ymf-usage exit then  ymf-load ymf-print ;

( ---- Playing ---- )
: ymf-set-frame ( f -- )                                             \ the 14 registers; 255 in register 13: no new shape
   14 0 do
      dup i ymf-reg
      i 13 = over 255 = and if drop else i ay! then
   loop drop ;
: ymf-samples ( -- n )   ymf-acc @ ay-rate @ +  ymf-freq @ /mod  swap ymf-acc ! ;
: ymf-frame ( f -- )
   ymf-set-frame  ymf-samples dup ymf-done +!
   0 ?do  ay-step wav-frame  loop ;
: ymf-stop? ( -- f )   ymf-limit @ ?dup if  ymf-done @ ay-rate @ / swap < 0=  else 0 then ;
: ymf-run ( -- )
   ymf-loops @ ymf-left !  0 ymf-f !  0 ymf-done !  0 ymf-acc !
   begin
      ymf-stop? 0= while
      ymf-f @ ymf-frames @ >= if
         ymf-left @ 0> 0= if exit then
         -1 ymf-left +!  ymf-loopf @ ymf-f !
      else
         ymf-f @ ymf-frame  1 ymf-f +!
      then
   repeat ;

create y-in 256 allot   create y-out 256 allot
variable y-in-n   variable y-out-n
: ymf-wav ( "in.ym" "out.wav" -- )
   parse-name dup 0= if 2drop ymf-usage exit then
   dup y-in-n !  y-in swap move
   parse-name dup 0= if 2drop ymf-usage exit then
   dup y-out-n !  y-out swap move
   y-in y-in-n @ ymf-load  ymf-print
   ymf-clock @ ay-clock !  0 ay-model !  ay-reset
   y-out y-out-n @ ay-rate @ wav-open
   ymf-run
   wav-close
   ." wrote " y-out y-out-n @ type ."  (" ymf-done @ ay-rate @ / . ." s)" cr ;

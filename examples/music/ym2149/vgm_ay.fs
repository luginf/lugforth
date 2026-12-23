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

\ A VGM file (the log of what a game wrote to its sound chips) played into a WAV file with the
\ YM2149 / AY-3-8910 emulator of this folder: the music of the Atari ST, ZX Spectrum 128, MSX,
\ Amstrad CPC. Only the AY8910 commands (A0 aa dd) and the waits are played; the commands of other
\ chips are skipped. A .vgz file is a gzip: gunzip it first.
\   lugforth examples/music/ym2149/vgm_ay.fs -e "vgm-ay-wav song.vgm song.wav" -e bye
\   gforth   examples/music/ym2149/vgm_ay.fs -e "vgm-ay-wav song.vgm song.wav" -e bye
\ `n vgm-loops !` plays the loop n more times (0 by default). The clock is the one of the header
\ (offset $74); the chip type of the header (offset $78) picks the envelope: 0 to 5 the AY-3-8910
\ family (16 steps), $10 and above the YM family (32 steps). Plain standard Forth.

include ym2149.fs
include ../ym2612/wav.fs

variable v-data   variable v-len   variable v-pos   variable v-time   variable v-frames
variable vgm-loops   variable vgm-limit                   \ limit: stop after this many samples of 44100 Hz (0: all)
: v8 ( off -- b )    v-data @ + c@ ;
: v16 ( off -- n )   dup v8 swap 1+ v8 8 lshift or ;
: v32 ( off -- n )   dup v16 swap 2 + v16 16 lshift or ;
: v-slurp ( a n -- )
   r/o open-file throw >r
   r@ file-size throw drop dup v-len !  allocate throw v-data !
   v-data @ v-len @ r@ read-file throw drop
   r> close-file throw ;
: v-check ( -- )
   v-len @ 64 < if ." not a VGM file (too short)" cr -1 throw then
   0 v8 $1f = 1 v8 $8b = and if ." this is a gzip: gunzip the .vgz file first" cr -1 throw then
   0 v32 $206d6756 <> if ." not a VGM file (no Vgm signature)" cr -1 throw then ;
: v-version ( -- n )   8 v32 ;
: v-offset ( -- n )   v-version $150 >= if $34 v32 ?dup if $34 + else $40 then else $40 then ;
: v-ay-clock ( -- hz )   v-version $151 >= v-len @ $7c > and if $74 v32 $3fffffff and else 0 then ;
: vgm-info ( -- )
   ." version $" base @ hex v-version . base !
   ."   samples " $18 v32 .  ." (" $18 v32 44100 / .  ." s)"
   ."   loop at " $1c v32 ?dup if $1c + . else ." none" then cr
   ." AY8910 " v-ay-clock . ." Hz   type $" base @ hex v-ay-clock if $78 v8 . else 0 . then base !
   ."    data at " v-offset . cr ;

: v-sample ( -- )   ay-step wav-frame ;
: v-wait ( n -- )                                    \ n samples of 44100 Hz
   v-time +!  v-time @ ay-rate @ 44100 */  v-frames @ -   ( frames )
   dup v-frames +!  0 ?do v-sample loop ;
: o1 ( -- b )   v-pos @ 1+ v8 ;
: o2 ( -- b )   v-pos @ 2 + v8 ;
: v-skip ( n -- )   v-pos +! ;
: v-block ( -- )                                      \ 67 66 tt ssssssss data: skipped
   v-pos @ 3 + v32 $7fffffff and  7 + v-skip ;
: v-other ( cmd -- )                                  \ the commands of other chips: skipped
   dup $30 $40 within if drop 2 v-skip exit then
   dup $40 $4f within if drop 3 v-skip exit then
   dup $4f = if drop 2 v-skip exit then
   dup $50 = over $51 = or over $52 $60 within or if drop 3 v-skip exit then
   dup $a0 $c0 within if drop 3 v-skip exit then
   dup $c0 $e0 within if drop 4 v-skip exit then
   dup $e0 $100 within if drop 5 v-skip exit then
   dup $68 = if drop 12 v-skip exit then
   dup $90 = over $91 = or over $95 = or if drop 5 v-skip exit then
   dup $92 = if drop 6 v-skip exit then
   dup $93 = if drop 11 v-skip exit then
   dup $94 = if drop 2 v-skip exit then
   ." unknown command $" base @ swap hex . base !  ."  at " v-pos @ . cr  -1 throw ;
: v-cmd ( -- end? )                                    \ one command; true at the end
   v-pos @ v-len @ >= if -1 exit then
   vgm-limit @ ?dup if v-time @ > 0= if -1 exit then then
   v-pos @ v8
   dup $66 = if drop -1 exit then
   dup $a0 = if drop o2 o1 $0f and ay! 3 v-skip 0 exit then
   dup $61 = if drop v-pos @ 1+ v16 3 v-skip v-wait 0 exit then
   dup $62 = if drop 1 v-skip 735 v-wait 0 exit then
   dup $63 = if drop 1 v-skip 882 v-wait 0 exit then
   dup $67 = if drop v-block 0 exit then
   dup $70 $80 within if $0f and 1+ 1 v-skip v-wait 0 exit then
   dup $80 $90 within if $0f and 1 v-skip v-wait 0 exit then
   v-other 0 ;
: v-run ( -- )
   v-offset v-pos !
   begin
      begin v-cmd 0= while repeat
      vgm-loops @ 0> $1c v32 0<> and if
         -1 vgm-loops +!  $1c v32 $1c + v-pos !  0
      else -1 then
   until ;

create v-in 256 allot   create v-out 256 allot
variable v-in-n   variable v-out-n
: vgm-ay-wav ( "in.vgm" "out.wav" -- )
   parse-name dup v-in-n !  v-in swap move
   parse-name dup v-out-n !  v-out swap move
   v-in v-in-n @ v-slurp  v-check  vgm-info
   v-ay-clock ?dup 0= if 2000000 then  ay-clock !
   v-ay-clock if $78 v8 $10 < 1 and else 0 then  ay-model !       ( 16 steps for the AY family )
   ay-reset
   0 v-time !  0 v-frames !
   v-out v-out-n @ ay-rate @ wav-open
   v-run
   wav-close
   ." wrote " v-out v-out-n @ type ."  (" v-frames @ ay-rate @ / . ." s)" cr ;

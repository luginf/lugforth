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
\ YM2612 and SN76489 emulators of this folder: the chips of the Sega Mega Drive. The commands
\ of the other chips are skipped (said once). A .vgz file is a gzip: gunzip it first.
\   lugforth examples/music/ym2612/vgm.fs -e "vgm-wav song.vgm song.wav" -e bye
\   gforth   examples/music/ym2612/vgm.fs -e "vgm-wav song.vgm song.wav" -e bye
\ vgm-info prints the header; `n vgm-loops !` plays the loop n more times (0 by default).
\ Plain standard Forth. The WAV is at the rate of the YM2612 (53267 Hz for the NTSC clock).

include ym2612.fs
include sn76489.fs
include wav.fs

( ---- The file in memory ---- )
variable v-data   variable v-len   variable v-pos
variable vgm-loops
variable vgm-limit                       \ stop after this many samples of 44100 Hz (0: the whole file)
variable vgm-clock                      \ the clock of the YM2612 to use instead of the one of the header (0: the header)
variable vgm-fm-gain   variable vgm-psg-gain      \ percent, 100 by default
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
: vgm-info ( -- )
   ." version $" base @ hex v-version . base !
   ."   samples " $18 v32 .  ." (" $18 v32 44100 / .  ." s)"
   ."   loop at " $1c v32 ?dup if $1c + . else ." none" then cr
   ." SN76489 " $0c v32 $3fffffff and . ." Hz   YM2612 "
   v-version $110 >= if $2c v32 $3fffffff and . else 0 . then ." Hz   data at " v-offset . cr ;

( ---- The commands ---- )
variable v-time   variable v-frames   variable v-bank   variable v-bank-len   variable v-dacpos
variable v-unknown
: v-sample ( -- )
   ym-step  vgm-fm-gain @ 100 */ swap  vgm-fm-gain @ 100 */ swap
   psg-step vgm-psg-gain @ 100 */        ( l r p )
   tuck + ym-clamp16  -rot +  ym-clamp16  swap  wav-frame ;
: v-wait ( n -- )                          \ n samples of 44100 Hz
   v-time +!  v-time @ ym-rate 44100 */  v-frames @ -   ( frames )
   dup v-frames +!  0 ?do v-sample loop ;
: o1 ( -- b )   v-pos @ 1+ v8 ;
: o2 ( -- b )   v-pos @ 2 + v8 ;
: v-skip ( n -- )   v-pos +! ;
: v-block ( -- )                              \ 67 66 tt ssssssss data
   v-pos @ 2 + v8                             ( type )
   v-pos @ 3 + v32 $7fffffff and              ( type size )
   over 0= if                                 \ type 0: the PCM data of the YM2612, put after what is there
      v-bank @ 0= if v-len @ allocate throw v-bank ! then
      v-data @ v-pos @ + 7 +  v-bank @ v-bank-len @ +  2 pick move
      dup v-bank-len +!
   then
   nip  7 + v-skip ;
: v-dac ( n -- )                              \ 8n: a byte of the PCM data to the DAC, then wait n
   v-bank-len @ v-dacpos @ > if  v-bank @ v-dacpos @ + c@ $2a ym!  1 v-dacpos +!  then
   v-wait ;
: v-other ( cmd -- )                          \ the commands of other chips: skipped, said once
   dup $30 $40 within if drop 2 v-skip exit then
   dup $40 $4f within if drop 3 v-skip exit then
   dup $4f = if drop 2 v-skip exit then
   dup $51 = over $54 $60 within or if drop 3 v-skip exit then
   dup $a0 = over $b0 $c0 within or if drop 3 v-skip exit then
   dup $c0 $e0 within if drop 4 v-skip exit then
   dup $e0 = over $e1 $100 within or if drop 5 v-skip exit then
   dup $68 = if drop 12 v-skip exit then
   dup $90 = over $91 = or over $95 = or if drop 5 v-skip exit then
   dup $92 = if drop 6 v-skip exit then
   dup $93 = if drop 11 v-skip exit then
   dup $94 = if drop 2 v-skip exit then
   ." unknown command $" base @ swap hex . base !  ."  at " v-pos @ . cr  -1 throw ;
: v-cmd ( -- end? )                            \ one command; true at the end
   v-pos @ v-len @ >= if -1 exit then
   vgm-limit @ ?dup if v-time @ > 0= if -1 exit then then
   v-pos @ v8
   dup $66 = if drop -1 exit then
   dup $50 = if drop o1 psg-write 2 v-skip 0 exit then
   dup $52 = if drop o2 o1 ym! 3 v-skip 0 exit then
   dup $53 = if drop o2 o1 ym2! 3 v-skip 0 exit then
   dup $61 = if drop v-pos @ 1+ v16 3 v-skip v-wait 0 exit then
   dup $62 = if drop 1 v-skip 735 v-wait 0 exit then
   dup $63 = if drop 1 v-skip 882 v-wait 0 exit then
   dup $67 = if drop v-block 0 exit then
   dup $70 $80 within if $0f and 1+ 1 v-skip v-wait 0 exit then
   dup $80 $90 within if $0f and 1 v-skip v-dac 0 exit then
   dup $e0 = if drop o1 v-pos @ 2 + v8 8 lshift or v-pos @ 3 + v8 16 lshift or v-pos @ 4 + v8 24 lshift or
                v-dacpos ! 5 v-skip 0 exit then
   v-other 0 ;
: v-run ( -- )
   v-offset v-pos !
   begin
      begin v-cmd 0= while repeat
      vgm-loops @ 0> $1c v32 0<> and if
         -1 vgm-loops +!  $1c v32 $1c + v-pos !  0
      else -1 then
   until ;

( ---- The command ---- )
create v-in 256 allot   create v-out 256 allot
variable v-in-n   variable v-out-n
: vgm-wav ( "in.vgm" "out.wav" -- )
   parse-name dup v-in-n !  v-in swap move
   parse-name dup v-out-n !  v-out swap move
   v-in v-in-n @ v-slurp  v-check  vgm-info
   v-version $110 >= $2c v32 0<> and if  $2c v32 $3fffffff and ym-clock !  then
   vgm-clock @ ?dup if ym-clock ! then
   ym-reset
   $0c v32 $3fffffff and ?dup 0= if 3579545 then psg-reset
   0 v-time !  0 v-frames !  vgm-fm-gain @ 0= vgm-psg-gain @ 0= and if 100 vgm-fm-gain !  100 vgm-psg-gain ! then  0 v-bank !  0 v-bank-len !  0 v-dacpos !
   v-out v-out-n @ ym-rate wav-open
   v-run
   wav-close
   ." wrote " v-out v-out-n @ type ."  (" v-frames @ ym-rate / . ." s)" cr ;

\ Copyright 2026 Luginfo10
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

\ A .ay file (ZXAYEMUL: ZX Spectrum 128, ZXAYAMAD: Amstrad CPC; the music is a Z80 program) played
\ by the Z80 of z80.fs and the chip of ym2149.fs into a WAV file.
\   lugforth -e "include examples/music/ym2149/ayf.fs" -e "ayf-wav song.ay song.wav" -e bye
\   lugforth -e "include examples/music/ym2149/ayf.fs" -e "ayf-info song.ay" -e bye
\ `n ayf-song-n !` chooses the song of the file (0 is the first; default: the one the file names),
\ `n ayf-limit !` the seconds to render (default: the length given in the file, else 180).
\ The format's own player is imitated: the code is loaded, INIT is called, then INTERRUPT every
\ 20 ms (a maskable interrupt if the file gives no routine). The writes to the chip are applied
\ at once and the frame is rendered after them: the timing inside a frame is lost.
\ Checked: the register writes of three Vortex Tracker songs equal, frame by frame, those of the YM
\ files made from the same songs. The Amstrad (ZXAYAMAD) files are NOT checked, and files that
\ play on the beeper (OUT $FE) or use other hardware are silent. Plain standard Forth.

[undefined] ay-reset [if] include ym2149.fs [then]
[undefined] z-step [if] include z80.fs [then]
[undefined] wav-open [if] include ../ym2612/wav.fs [then]

variable ayf-a   variable ayf-len   variable ayf-cpc   variable ayf-song-n   variable ayf-limit
variable ayf-nsongs   variable ayf-first   variable ayf-sd
variable ayf-init   variable ayf-int   variable ayf-sp   variable ayf-hilo
variable ayf-sel   variable ayf-latch   variable ayf-writes   variable ayf-alive
-1 ayf-song-n !   0 ayf-limit !

: ab ( off -- b )   dup 0 >= over ayf-len @ < and if ayf-a @ + c@ else drop 0 then ;
: ab16 ( off -- n )   dup ab 8 lshift swap 1+ ab or ;
: arel ( off -- off' )   dup ab16 dup $8000 and if $10000 - then + ;   \ a pointer relative to its own place

: ayf-slurp ( a n -- addr len )
   r/o open-file throw >r
   r@ file-size throw drop dup allocate throw swap 2dup r@ read-file throw drop
   r> close-file throw ;
: ayf-id? ( a n -- f )   0 do dup i + c@ i ab <> if drop 0 unloop exit then loop drop -1 ;
: ayf-ztype ( off -- )   begin dup ab dup while emit 1+ repeat 2drop ;

: ayf-load ( a n -- )
   ayf-slurp ayf-len ! ayf-a !
   s" ZXAYEMUL" ayf-id? if 0 ayf-cpc ! else
      s" ZXAYAMAD" ayf-id? if -1 ayf-cpc ! else ." not a .ay file (ZXAYEMUL or ZXAYAMAD)" cr -1 throw then
   then
   16 ab 1+ ayf-nsongs !  17 ab ayf-first ! ;

: ayf-song-data ( n -- off )   4 * 18 arel + 2 + arel ;       \ the data of song n (the structure is at 18, relative)
: ayf-song-name ( n -- off )   4 * 18 arel + arel ;
: ayf-frames ( -- n )   ayf-sd @ 4 + ab16 ;                   \ the length of the chosen song, in 50ths of a second

: ayf-info ( "in.ay" -- )
   parse-name dup 0= if 2drop ." usage: ayf-info song.ay    ayf-wav song.ay song.wav" cr exit then
   ayf-load
   ayf-cpc @ if ." Amstrad CPC" else ." ZX Spectrum" then
   ."  file, " ayf-nsongs @ . ." song(s), the first to play is " ayf-first @ . cr
   ." Author: " 12 arel ayf-ztype cr
   ." Misc: " 14 arel ayf-ztype cr
   ayf-nsongs @ 0 do
      i . ." : " i ayf-song-name ayf-ztype
      i ayf-song-data ayf-sd !  ."   (" ayf-frames 50 / . ." s)" cr
   loop ;

\ the memory and the registers of the Z80 as the format wants them
: ayf-block ( p -- )          \ address, length, offset (relative to its own place)
   dup ab16 over 2 + ab16 rot 4 + arel { addr len off }
   len 0 ?do  addr i + 65536 < if off i + ab addr i + zm! then  loop ;
: ayf-memory ( -- )
   z-mem 65536 erase  z-mem $100 $c9 fill  z-mem $100 + $3f00 $ff fill  $fb $38 zm!
   ayf-sd @ 12 + arel
   begin dup ab16 while  dup ayf-block  6 +  repeat drop ;
: ayf-stub ( -- )             \ DI, CALL init, EI, HALT, [CALL int], JR to the EI
   $f3 0 zm!  $cd 1 zm!  ayf-init @ 2 zm16!
   $fb 4 zm!  $76 5 zm!
   ayf-int @ if  $cd 6 zm!  ayf-int @ 7 zm16!  $18 9 zm!  $f9 $0a zm!
   else  $18 6 zm!  $fc 7 zm!  then ;
: ayf-regs ( -- )
   z-reset
   ayf-hilo @ 8 rshift $ff and  ayf-hilo @ $ff and  { hi lo }
   hi 0 zr!  lo 1 zr!  hi 2 zr!  lo 3 zr!  hi 4 zr!  lo 5 zr!  lo 6 zr!  hi 7 zr!
   8 0 do  i zr@ i cells zr2 + !  loop
   hi 8 lshift lo or dup zix !  ziy !
   3 zi !  0 zim !  ayf-sp @ z-sp!  0 z-pc! ;

\ the ports of the chip
: ayf-out-zx ( b port -- )    \ FFFD selects the register, BFFD writes it
   dup $c002 and $c000 = if drop 15 and ayf-sel ! exit then
   $c002 and $8000 = if ayf-sel @ ay!  1 ayf-writes +! else drop then ;
: ayf-out-cpc ( b port -- )   \ the PPI: F4xx the data, F6xx the function (C0 select, 80 write)
   8 rshift $ff and
   dup $f4 = if drop ayf-latch ! exit then
   $f6 = if
      $c0 and dup $c0 = if drop ayf-latch @ 15 and ayf-sel !
      else $80 = if ayf-latch @ ayf-sel @ ay!  1 ayf-writes +! then then
   else drop then ;

: ayf-run ( n -- )            \ at most n instructions, until the CPU halts
   0 ?do  z-halted? if leave then  z-step  loop ;

: ayf-start ( -- )
   ayf-song-n @ 0< if ayf-first @ else ayf-song-n @ then
   dup ayf-nsongs @ >= if drop 0 then
   ayf-song-data ayf-sd !
   ayf-sd @ 10 + arel                                        ( the points )
   dup ab16 ayf-sp !   dup 2 + ab16 ayf-init !   4 + ab16 ayf-int !
   ayf-sd @ 8 + ab16 ayf-hilo !
   ayf-memory
   ayf-init @ 0= if ayf-sd @ 12 + arel ab16 ayf-init ! then
   ayf-stub
   ayf-regs
   ayf-cpc @ if ['] ayf-out-cpc else ['] ayf-out-zx then is z-out
   ayf-cpc @ if 1000000 else 1773400 then ay-clock !
   0 ay-model !  ay-reset  0 ayf-writes !
   3000000 ayf-run  z-halted? ayf-alive ! ;                    \ INIT, up to the first HALT

: ayf-frame ( -- )            \ one 20 ms: the interrupt, the routine, then the sound of it
   z-int drop  200000 ayf-run
   ay-rate @ 50 / 0 ?do  ay-step wav-frame  loop ;

create ayf-in 256 allot   create ayf-out 256 allot   variable ayf-in-n   variable ayf-out-n
: ayf-wav ( "in.ay" "out.wav" -- )
   parse-name dup 0= if 2drop ." usage: ayf-wav song.ay song.wav    (n ayf-song-n ! to choose a song)" cr exit then
   dup ayf-in-n !  ayf-in swap move
   parse-name dup 0= if 2drop ." usage: ayf-wav song.ay song.wav" cr exit then
   dup ayf-out-n !  ayf-out swap move
   ayf-in ayf-in-n @ ayf-load
   ayf-start
   ayf-alive @ 0= if ." INIT never returned (a beeper tune, or a program that needs the whole machine): nothing to play" cr exit then
   ayf-out ayf-out-n @ ay-rate @ wav-open
   ayf-limit @ ?dup 0= if ayf-frames 50 / ?dup 0= if 180 then then  50 *
   0 ?do  ayf-frame  loop
   wav-close
   ayf-writes @ 0= if ." nothing was written to the AY chip: a beeper tune, or a file this player does not run" cr then
   ." wrote " ayf-out ayf-out-n @ type cr ;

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

\ Test of the AY VGM player: a VGM file is made here, played into a WAV file, and the pitch of
\ the WAV is counted. Plain standard Forth.
\   lugforth examples/music/ym2149/vgm_ay_tests.fs
\ The last line says PASS or FAIL. The files go to /tmp/claude/.

include vgm_ay.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;
variable bl   variable bh   variable bn
: between? ( n lo hi -- f )   bh ! bl ! dup bn !  bl @ >=  bn @ bh @ <=  and ;

create vf 4096 allot   variable vn
: b, ( b -- )   vf vn @ + c!  1 vn +! ;
: w16, ( n -- )   dup $ff and b,  8 rshift $ff and b, ;
: poke32 ( n off -- )   >r  dup $ffff and dup $ff and vf r@ + c!  8 rshift vf r@ + 1+ c!
                        16 rshift dup $ff and vf r@ + 2 + c!  8 rshift vf r@ + 3 + c!  r> drop ;
: vgm-start ( -- )                                    \ a header of $c0 bytes, then the commands
   vf 4096 0 fill   $c0 vn !
   $206d6756 0 poke32   $151 8 poke32   22050 $18 poke32
   $8c $34 poke32   2000000 $74 poke32 ;
: awrite, ( val reg -- )   $a0 b, b, b, ;
: vgm-end ( -- )   $61 b, 22050 w16, $66 b, ;
: vgm-save ( a n -- )
   w/o create-file throw >r  vf vn @ r@ write-file throw  r> close-file throw ;

\ channel A, tone only, full volume, A4 (the period 284 at 2 MHz), half a second
: vgm-a4 ( -- )
   vgm-start
   $3e 7 awrite,  15 8 awrite,  284 $ff and 0 awrite,  284 8 rshift 1 awrite,
   vgm-end ;

create wavbuf 600000 allot   variable wlen
: wav-read ( a n -- )
   r/o open-file throw >r  wavbuf 600000 r@ read-file throw wlen !  r> close-file throw ;
: s16 ( addr -- n )   dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: left@ ( i -- n )   4 * 44 + wavbuf + s16 ;
: crossings ( frames -- c )   0 swap 1 ?do  i 1- left@ 0< i left@ 0< <> if 1+ then  loop ;

: run ( -- )
   vgm-a4  s" /tmp/claude/ay_test.vgm" vgm-save
   s" vgm-ay-wav /tmp/claude/ay_test.vgm /tmp/claude/ay_test.wav" evaluate
   s" /tmp/claude/ay_test.wav" wav-read
   wlen @ 44 - 4 / 20000 >                  s" the WAV is a second long" check
   22050 crossings 436 444 between?         s" the A4 of the file gives 440 Hz" check
   v-ay-clock 2000000 =                     s" the clock of the header is read" check ;

s" mkdir -p /tmp/claude" system
run
fails @ 0= [if] .( PASS vgm_ay) cr [else] .( FAIL vgm_ay) cr [then]
bye

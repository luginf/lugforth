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

\ Tests of the YM2612 emulator. Plain standard Forth: lugforth, lugforth-mini, gforth.
\   lugforth examples/music/ym2612/ym2612_tests.fs
\ The last line says PASS or FAIL.

include ym2612.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;
variable bl   variable bh   variable bn
: between? ( n lo hi -- f )   bh ! bl ! dup bn !  bl @ >=  bn @ bh @ <=  and ;

\ a pure tone: algorithm 7, only operator 4 heard (tl 0), the others silent
create tone-init
  0 c, 1 c, 127 c, 0 c, 31 c, 0 c, 0 c, 0 c, 0 c, 15 c, 0 c,
  0 c, 1 c, 127 c, 0 c, 31 c, 0 c, 0 c, 0 c, 0 c, 15 c, 0 c,
  0 c, 1 c, 127 c, 0 c, 31 c, 0 c, 0 c, 0 c, 0 c, 15 c, 0 c,
  0 c, 1 c,   0 c, 0 c, 31 c, 0 c, 0 c, 0 c, 0 c, 15 c, 0 c,
  7 c, 0 c, 0 c, 0 c,
create tone-patch 48 allot
: fresh ( -- )   tone-init tone-patch 48 move ;
: pset ( val field op -- )   11 * + tone-patch + c! ;      \ fields: dt mul tl rs ar am d1r d2r sl rr ssg
: palg ( val -- )   44 tone-patch + c! ;
: pfb ( val -- )   45 tone-patch + c! ;
: tone ( note -- )   ym-reset  tone-patch 0 ym-patch  0 swap ym-note!  0 ym-on ;

26700 constant frames
create buf  frames 4 * allot            \ stereo, 16 bits
: s16 ( addr -- n )   dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: sample@ ( i -- n )    4 * buf + s16 ;     \ the left channel
: rsample@ ( i -- n )   4 * 2 + buf + s16 ;
: crossings ( n -- c )   0 swap 1 ?do  i 1- sample@ 0< i sample@ 0< <> if 1+ then  loop ;
: peak ( from to -- p )   0 -rot swap ?do  i sample@ abs max  loop ;
: render ( n -- )   buf swap ym-render ;

: t-tables
   0 cells ym-logsin + @ 2137 =   s" logsin first" check
   255 cells ym-logsin + @ 0=     s" logsin last" check
   0 cells ym-exp + @ 1018 =      s" exp first" check
   255 cells ym-exp + @ 0=        s" exp last" check ;

: t-silence
   ym-reset  1000 render   0 1000 peak 0=   s" nothing before a key" check ;

: t-pitch
   fresh 69 tone  frames render
   frames crossings  436 444 between?   s" A4 gives 440 Hz (half a second: 440 crossings)" check
   fresh 57 tone  frames render
   frames crossings  216 224 between?   s" A3 gives 220 Hz" check
   fresh 81 tone  frames render
   frames crossings  876 884 between?   s" A5 gives 880 Hz" check ;

: t-mul
   fresh 2 1 3 pset  69 tone  frames render
   frames crossings  872 888 between?   s" MUL 2 doubles the frequency" check
   fresh 0 1 3 pset  69 tone  frames render
   frames crossings  216 224 between?   s" MUL 0 halves it" check ;

: t-detune
   fresh 69 tone  3 ym-pinc @
   fresh 3 0 3 pset 69 tone  3 ym-pinc @
   <   s" DT 3 raises the step of the phase" check
   fresh 69 tone  3 ym-pinc @
   fresh 7 0 3 pset 69 tone  3 ym-pinc @
   >   s" DT 7 lowers the step of the phase" check ;

: t-level
   fresh 69 tone  4000 render  2000 4000 peak  8000 >   s" TL 0 is loud (more than 8000)" check
   fresh 32 2 3 pset 69 tone  4000 render  2000 4000 peak
   dup 300 > swap 700 < and   s" TL 32 is 24 dB lower (about 500)" check ;

: t-release
   fresh 69 tone  3000 render   0 ym-off  22000 render
   20000 22000 peak  4 <   s" key off ends in silence" check ;

: t-attack
   fresh 10 4 3 pset 69 tone  200 render   0 200 peak
   fresh 69 tone  200 render   0 200 peak
   <   s" a slow attack (AR 10) starts quieter than AR 31" check ;

: t-pan
   fresh 69 tone  $40 $b4 ym!  3000 render
   0 3000 peak 0=   s" right only: the left is silent" check
   0  3000 0 do i rsample@ abs max loop  0 >   s" right only: the right is heard" check ;

: t-algorithms
   8 0 do
      fresh i palg 69 tone  frames render
      frames crossings  436 444 between?   s" every algorithm: a pure tone when the modulators are silent" check
   loop ;

: t-fm
   fresh 0 palg   10 2 0 pset  10 2 1 pset  10 2 2 pset  69 tone  frames render
   frames crossings  444 >   s" algorithm 0 with loud modulators changes the sound" check ;

variable diffs
create ref 1600 allot
: t-feedback   \ operator 1 alone, with and without feedback: not the same wave
   fresh 7 palg  0 2 0 pset  127 2 3 pset  0 pfb  69 tone  400 render
   buf ref 1600 move
   7 pfb  69 tone  400 render
   0 diffs !
   400 0 do  i 4 * ref + s16  i sample@ <> if 1 diffs +! then  loop
   diffs @ 200 >   s" feedback 7 changes the wave of operator 1" check ;

variable lo   variable hi
: t-lfo   \ the vibrato moves the step of the phase
   fresh 69 tone  $0f $22 ym!  $c7 $b4 ym!
   3 ym-pinc @ dup lo ! hi !
   3000 0 do  1 render  3 ym-pinc @ dup lo @ min lo !  hi @ max hi !  loop
   hi @ lo @ -  10 >   s" the LFO bends the pitch" check ;

: t-ssg
   fresh 31 6 3 pset  31 7 3 pset  15 8 3 pset  69 tone  8000 render
   6000 8000 peak 10 <   s" without SSG-EG the sound decays to nothing" check
   fresh 31 6 3 pset  31 7 3 pset  15 8 3 pset  $09 10 3 pset  69 tone  8000 render
   6000 8000 peak 10 <   s" SSG-EG 9 (down, then silent)" check
   fresh 31 6 3 pset  31 7 3 pset  15 8 3 pset  $0b 10 3 pset  69 tone  8000 render
   6000 8000 peak 2000 >   s" SSG-EG 11 (down, then loud and held)" check ;

: t-timer
   ym-reset  255 $24 ym!  0 $25 ym!  $05 $27 ym!
   3 0 do ym-step 2drop loop   ym-status @ 1 and 0=    s" timer A: not yet after 3 samples" check
   2 0 do ym-step 2drop loop   ym-status @ 1 and 0<>   s" timer A: flag after 5 samples" check
   $15 $27 ym!                 ym-status @ 1 and 0=    s" timer A: the flag is reset" check ;

: t-dac
   ym-reset  $80 $2b ym!  200 $2a ym!  ym-step
   4608 =  swap 4608 =  and   s" the DAC: (200 - 128) * 64 on both sides" check ;

: tone-ch ( ch -- )   >r  ym-reset  tone-patch r@ ym-patch  r@ 69 ym-note!  r> ym-on ;
: t-channels   \ the key register codes the channels 0 1 2 4 5 6: each one sounds, and only it
   6 0 do
      fresh  i tone-ch  4000 render
      2000 4000 peak 8000 >   s" every channel sounds when its key goes on" check
      6 0 do  i 4 * ym-kon @   j i = if 1 else 0 then  = 0= if 1 fails +! ." FAIL: a key went on the wrong channel" cr then  loop
   loop ;
: run-tests ( -- )
   0 fails !
   t-tables t-silence t-pitch t-mul t-detune t-level t-release t-attack t-pan
   t-algorithms t-fm t-feedback t-lfo t-ssg t-timer t-dac t-channels
   fails @ 0= if ." PASS ym2612" else ." FAIL ym2612: " fails @ . then cr ;
run-tests
bye

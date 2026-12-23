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

\ Tests of the YM2149 emulator. Plain standard Forth: lugforth, lugforth-mini, gforth.
\   lugforth examples/music/ym2149/ym2149_tests.fs
\ The last line says PASS or FAIL.

include ym2149.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;
variable bl   variable bh   variable bn
: between? ( n lo hi -- f )   bh ! bl ! dup bn !  bl @ >=  bn @ bh @ <=  and ;

22050 constant frames                    \ half a second at 44100 Hz
create buf  frames 4 * allot
: s16 ( addr -- n )   dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: sample@ ( i -- n )    4 * buf + s16 ;
: rsample@ ( i -- n )   4 * 2 + buf + s16 ;
: crossings ( -- c )   0  frames 1 ?do  i 1- sample@ 0< i sample@ 0< <> if 1+ then  loop ;
: peak ( -- p )   0  frames 0 ?do  i sample@ abs max  loop ;
: rpeak ( -- p )   0  frames 0 ?do  i rsample@ abs max  loop ;
: render ( -- )   buf frames ay-render ;
: tone-only ( -- )   ay-reset  0 15 ay-vol!  $3e ay-mixer! ;     \ channel A: tone, full volume

: t-tables
   0 cells ay-lvl + @ 0=                          s" level 0 is silence" check
   31 cells ay-lvl + @ 8191 =                     s" level 31 is the peak" check
   31 cells ay-lvl + @ 100 * 27 cells ay-lvl + @ /  199 200 between?
                                                  s" four steps of 1.5 dB make a factor 2" check ;

: t-silence
   ay-reset  render  peak 0=   s" nothing sounds after a reset (all sources off)" check
   tone-only  $3f ay-mixer!  render  crossings 0=  frames 1- sample@ abs 5 <  and
                                                  s" with every source off a channel gives a constant level (no sound)" check ;

: t-pitch
   tone-only  0 69 ay-note!  render
   crossings 436 444 between?                     s" A4 gives 440 Hz (half a second: 440 crossings)" check
   tone-only  0 57 ay-note!  render
   crossings 216 224 between?                     s" A3 gives 220 Hz" check
   tone-only  0 81 ay-note!  render
   crossings 872 888 between?                     s" A5 gives 880 Hz" check
   ay-reset  0 69 ay-note!  0 ay-r 1 ay-r 8 lshift or 284 =   s" A4 is the period 284 at 2 MHz" check
   ay-reset  0 0 ay!  0 0 ay!  0 ay-tp 1 =        s" a period of 0 counts as 1" check ;

: t-volume
   tone-only  0 15 ay-vol!  render  peak
   tone-only  0 11 ay-vol!  render  peak          ( p15 p11 )
   over 100 * swap /  350 450 between?            s" volume 15 is four times volume 11 (6 dB)" check
   drop ;

: t-noise
   ay-reset  1 ay-lfsr !  0
   begin ay-shift 1+  ay-lfsr @ 1 = until
   131071 =                                       s" the noise register has 2^17 - 1 states" check
   ay-reset  0 15 ay-vol!  $37 ay-mixer!  10 6 ay!  render
   peak 1000 >                                    s" the noise sounds" check
   crossings 200 > crossings 6000 < and           s" the noise is not a pitch" check
   ay-reset  0 15 ay-vol!  $37 ay-mixer!  1 6 ay!  render  crossings
   ay-reset  0 15 ay-vol!  $37 ay-mixer!  31 6 ay!  render  crossings
   >                                              s" a smaller noise period gives a higher noise" check ;

\ the values of the envelope: restart with a shape, run n steps, read the value
: shape-run ( shape n -- v )   ay-reset  1 11 ay!  swap 13 ay!  0 ?do ay-env-step loop  ay-eval @ ;
: t-envelope
   8 0 shape-run 31 =        s" shape 8 starts high" check
   8 31 shape-run 0=         s" shape 8 falls to 0 in 31 steps" check
   8 32 shape-run 31 =       s" shape 8 begins again" check
   9 31 shape-run 0=  9 100 shape-run 0= and     s" shape 9 falls and holds at 0" check
   10 31 shape-run 0=  10 32 shape-run 0= and  10 63 shape-run 31 = and
                             s" shape 10 is a triangle that starts down" check
   11 100 shape-run 31 =     s" shape 11 falls, then holds at the top" check
   12 0 shape-run 0=  12 31 shape-run 31 = and  12 32 shape-run 0= and
                             s" shape 12 is a rising saw" check
   13 100 shape-run 31 =     s" shape 13 rises and holds at the top" check
   14 31 shape-run 31 =  14 32 shape-run 31 = and  14 63 shape-run 0= and
                             s" shape 14 is a triangle that starts up" check
   15 100 shape-run 0=       s" shape 15 rises, then holds at 0" check
   3 100 shape-run 0=  7 31 shape-run 31 = and  7 100 shape-run 0= and
                             s" shapes 0 to 7: one ramp, then 0" check
   ay-reset  3 11 ay!  8 13 ay!  3 0 ?do ay-tick loop  ay-epos @ 1 =
   3 0 ?do ay-tick loop  ay-epos @ 2 = and
                             s" a step every EP ticks of the envelope" check ;

: t-model
   ay-reset  16 8 ay!  31 ay-eval !  0 ay-model !  0 ay-amp
   30 ay-eval !  0 ay-amp <>                      s" YM2149: the 32 steps differ" check
   1 ay-model !  31 ay-eval !  0 ay-amp
   30 ay-eval !  0 ay-amp =                       s" AY-3-8910: two steps share a level" check
   0 ay-model ! ;

: t-pan
   ay-reset  0 15 ay-vol!  $3e ay-mixer!  0 69 ay-note!  render
   peak rpeak >                                   s" channel A is mostly on the left" check
   ay-reset  2 15 ay-vol!  $3b ay-mixer!  2 69 ay-note!  render
   rpeak peak >                                   s" channel C is mostly on the right" check ;

: all-tests   t-tables t-silence t-pitch t-volume t-noise t-envelope t-model t-pan ;
all-tests
fails @ 0= [if] .( PASS ym2149) cr [else] .( FAIL ym2149) cr [then]
bye

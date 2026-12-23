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

\ Tests of sid.fs: pitch, envelope, waveforms, filter, volume. Plain standard Forth.
\   lugforth examples/music/sid/sid_tests.fs      (the prev-s line says PASS or FAIL)

include sid.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;

985248 constant clk
: samples ( n -- )   0 ?do  22 sid-step  sid-out drop  loop ;     \ n samples at 44100 Hz, about

\ the number of times the sound crosses zero going up, in n samples
variable prev-s   variable n-ups
: count-n-ups ( n -- count )
   0 n-ups !  0 prev-s !
   0 ?do  22 sid-step sid-out
      dup 0>  prev-s @ 0> 0= and if 1 n-ups +! then  prev-s !
   loop  n-ups @ ;

: voice1 ( freq ctl -- )                 \ voice 1: the frequency, the waveform and the gate
   sid-reset  $0f $18 sid-w  $00 $05 sid-w  $f0 $06 sid-w
   over $ff and 0 sid-w  swap 8 rshift 1 sid-w  4 sid-w ;

: t-pitch
   $1000 $11 voice1   2000 samples  44100 count-n-ups
   dup 227 > swap 247 < and      s" triangle of freq $1000: 240 Hz of 985248 Hz, here 22 cycles a sample: 237 a lap" check
   $2000 $21 voice1   2000 samples  44100 count-n-ups
   dup 460 > swap 490 < and      s" saw of freq $2000: twice as many" check ;

: t-env
   sid-reset  $0f $18 sid-w  $00 $05 sid-w  $f0 $06 sid-w  $00 0 sid-w $10 1 sid-w
   $11 4 sid-w  3000 sid-run  v-env @ 255 =               s" attack 0: 255 in about 2300 cycles" check
   $10 4 sid-w  3000 sid-run  v-env @ 255 < v-env @ 0> and  s" release 0 (6 ms): falling after 3000 cycles" check
   100000 sid-run  v-env @ 0=                              s" and ended at 0" check
   sid-reset  $0f $18 sid-w  $00 $05 sid-w  $a0 $06 sid-w  $00 0 sid-w $10 1 sid-w
   $11 4 sid-w  100000 sid-run  v-env @ $aa =              s" sustain $a: held at 170" check ;

: t-vol
   $1000 $11 voice1  2000 samples
   $00 $18 sid-w  22 sid-step sid-out 0 =                  s" volume 0 is silence" check ;

: span ( n -- range )              \ the peak to peak of n samples
   0 0 { n mn mx }
   n 0 ?do  22 sid-step sid-out dup mn min to mn  mx max to mx  loop
   mx mn - ;

: t-noise
   sid-reset  $0f $18 sid-w  $00 $05 sid-w  $f0 $06 sid-w  $00 0 sid-w $40 1 sid-w  $81 4 sid-w
   2000 samples   500 span 5000 >                         s" noise swings widely" check ;

: t-filter
   \ a low-pass at a low cutoff takes the highs of a saw away
   $4000 $21 voice1  2000 samples   500 span
   $4000 $21 voice1  $01 $17 sid-w  $1f $18 sid-w  $10 $16 sid-w  2000 samples  500 span
   >                                                       s" low-pass: a quieter saw" check ;

t-pitch t-env t-vol t-noise t-filter
fails @ 0= [if] .( PASS sid) cr [else] .( FAIL sid) cr [then]
bye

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

\ Tests of the drone and glitch engine (glitch.fs). Plain standard Forth: lugforth, lugforth-mini, gforth.
\   lugforth examples/music/ym2612/glitch_tests.fs
\ The last line says PASS or FAIL.

include glitch.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;

88200 constant samples                  \ two seconds
create out samples 2* allot
: s@ ( i -- n )   2* out + gl-s16 ;
: peak ( -- p )   0  samples 0 do i s@ abs max loop ;
: checksum ( -- n )   0  samples 0 do  i s@ i 1+ * +  loop ;
: render ( -- )   out samples gl-render ;
: fresh ( seed -- )   gl-seed !  gl-new ;

: t-sound
   12345 fresh render
   peak 500 >   s" the drone is heard" check
   peak 32767 <   s" and does not clip" check ;
: t-same
   777 fresh render checksum
   777 fresh render checksum
   =   s" the same seed gives the same sound" check
   777 fresh render checksum
   778 fresh render checksum
   <>   s" another seed another sound" check ;
: t-volume
   0 gl-volume !  99 fresh render  peak 0=   s" volume 0 is silent" check
   60 gl-volume ! ;
: t-density
   0 gl-density !  5 fresh render checksum
   100 gl-density !  5 fresh render checksum
   <>   s" density changes the sound" check
   0 gl-glitchers !  0 gl-density !  5 fresh render checksum
   100 gl-density !  5 fresh render checksum
   =   s" with no glitch voice the density does nothing" check
   2 gl-glitchers !  50 gl-density ! ;
: t-voices
   1 gl-drones !  21 fresh render peak
   4 gl-drones !  21 fresh render peak
   <>   s" the number of drone voices changes the sound" check
   0 gl-drones !  0 gl-glitchers !  21 fresh render peak 0=   s" no voice, no sound" check
   3 gl-drones !  2 gl-glitchers ! ;
: t-volumes
   100 gl-density !  0 gl-gvol !  0 gl-dvol !  8 fresh render peak 0=
   s" both volumes at 0: silence, the glitches included" check
   60 gl-gvol !
   0 gl-dvol !  8 fresh render peak 0>   s" the glitches sound alone" check
   0 gl-dvol !  0 gl-density !  8 fresh render peak
   100 gl-dvol !  8 fresh render peak
   <   s" the drone volume sets the level" check
   70 gl-dvol !  50 gl-density ! ;
\ the zero crossings of the drone alone tell its pitch: low, whatever the seed
: crossings ( -- n )   0  samples 1- 0 do  i s@ 0< i 1+ s@ 0< 0= and if 1+ then  loop ;
: t-low
   0 gl-glitchers !  0 gl-density !  0 gl-pitch !
   20 0 do  i 100 + fresh render  crossings 2 /   \ hertz, the carriers being the main partials
      2200 <  0= if 1 fails +! ." FAIL: a drone sounds high, seed " i . cr then  loop
   30 gl-pitch !  2 gl-glitchers ! ;
: t-retune
   3 gl-drones !  2 gl-glitchers !  41 fresh
   0 gl-nt @  1 gl-nt @
   12 gl-retune
   1 gl-nt @ swap -  12 =   swap 0 gl-nt @ swap - 12 = and   \ both rose an octave
   s" retune moves the drones" check ;
: run-tests ( -- )
   0 fails !  t-sound t-same t-volume t-density t-voices t-volumes t-low t-retune
   fails @ 0= if ." PASS glitch" else ." FAIL glitch: " fails @ . then cr ;
run-tests
bye

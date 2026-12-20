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
   0 gl-density !  0 gl-drift !  5 fresh render checksum
   100 gl-density !  5 fresh render checksum
   <>   s" density changes the sound" check
   50 gl-density !  30 gl-drift ! ;
: t-voices
   1 gl-voices !  21 fresh render peak
   5 gl-voices !  21 fresh render peak
   <>   s" the number of voices changes the sound" check
   4 gl-voices ! ;
: run-tests ( -- )
   0 fails !  t-sound t-same t-volume t-density t-voices
   fails @ 0= if ." PASS glitch" else ." FAIL glitch: " fails @ . then cr ;
run-tests
bye

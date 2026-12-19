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


\ What the two demos of the cloth share: the mouse, the keys, the
\ buttons, the legend and the finer mesh at each fall. gfx_cloth.fs draws
\ with lines, gl_cloth.fs with OpenGL; each one sets paint (a color
\ $rrggbb for what follows) and tiny-box (a box, as tiny_font.fs draws).
\ Load it after gfx (or opengl).

include cloth.fs
include tiny_font.fs

720 constant w   540 constant h   \ the window
fvariable yaw   fvariable pitch   \ how the cloth is seen, in radians
defer paint ( $rrggbb -- )

\ ---- What is shown, and the buttons ----
0 value auto        -1 to auto     \ a finer mesh at each fall
0 value frame-ms                   \ the time of the last frame of the cloth
0 value frames                     \ frames since the cloth was dropped
: say ( x y a n -- x' y )   2over 2over 2 tiny-type  nip 2 tiny-width rot + swap ;
: say# ( x y n -- x' y )   0 <# #s #> say ;
: legend ( -- )
  $f4f1de paint
  12 12 side say#  s"  x " say  side say#  s"  masses, " say  #springs say#
  s"  springs, " say  frame-ms say#  s"  ms a frame (" say  substeps say#
  s"  steps)" say 2drop
  $8890b0 paint
  12 32 auto if s" finer at each fall" else s" + and - change the mesh" then say 2drop ;
: button ( x a n -- )   ( a button of 60 x 36 at the bottom )
  >r >r  $303a5a paint  dup h 48 - 60 36 tiny-box
  $f4f1de paint  12 + h 36 - r> r> 3 tiny-type ;
: buttons ( -- )
  w 210 - s"  -" button   w 140 - s"  +" button   w 70 - s" new" button ;
: hit ( x y -- n )   ( the button under that point: 1 -, 2 +, 3 again, else 0 )
  h 48 - h 12 - within 0= if drop 0 exit then
  w - 210 + dup 0< if drop 0 exit then
  70 /mod swap 60 < if 1+ dup 4 < and else drop 0 then ;

\ ---- Turning, the keys, the clicks ----
0 value held   0 value moved   0 value press-x   0 value press-y   0 value last-x
0 value was-key
: again ( -- ) drop-cloth 0 to frames ;
: by-hand ( xt -- ) 0 to auto execute 0 to frames ;
: press ( n -- )
  case 1 of ['] smaller by-hand endof  2 of ['] bigger by-hand endof  3 of again endof endcase ;
: mouse ( -- )
  LEFT-BUTTON pressed? if
    held 0= if mouse-x dup to press-x to last-x  mouse-y to press-y  0 to moved  -1 to held then
    mouse-x press-x - abs mouse-y press-y - abs + 8 > if -1 to moved then
    moved if mouse-x last-x - s>f 0.01e f* yaw sf@ f+ yaw sf!  mouse-x to last-x then
  else
    held moved 0= and if press-x press-y hit press then  0 to held
  then ;
: key-hit ( -- n )   ( the key held this frame, as a button number )
  [char] - pressed? if 1 exit then
  [char] + pressed? [char] = pressed? or if 2 exit then
  key-space pressed? if 3 exit then  0 ;
: key-control ( -- )
  key-hit dup was-key <> over and if dup press then to was-key
  key-left pressed? if yaw sf@ 0.03e f- yaw sf! then
  key-right pressed? if yaw sf@ 0.03e f+ yaw sf! then
  key-up pressed? if pitch sf@ 0.02e f+ 1.2e fmin pitch sf! then
  key-down pressed? if pitch sf@ 0.02e f- -0.2e fmax pitch sf! then ;

\ ---- The frame ----
: grow ( -- )   ( in auto mode, a new fall every 5 s, finer while it is fast enough )
  auto 0= if exit then
  frames 300 < if exit then
  frame-ms 40 < side max-side < and if bigger else drop-cloth then  0 to frames ;
: compute ( -- )   ( a frame of the cloth; frame-ms follows its time, smoothed )
  ticks cloth-frame ticks swap -  frame-ms 3 * + 2 + 4 /  to frame-ms  1 +to frames ;
: turn ( -- ) held if exit then  yaw sf@ 0.004e f+ yaw sf! ;

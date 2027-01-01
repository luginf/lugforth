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


\ What the two demos of the cloth share: the mouse, the keys, the
\ buttons, the legend, the finer mesh and the next shape at each fall, and
\ the shapes as triangles. gfx_cloth.fs draws with lines, gl_cloth.fs with
\ OpenGL; each one sets paint (a color $rrggbb for what follows),
\ tiny-box (a box, as tiny_font.fs draws) and triangle (draws tri).
\ Load it after gfx (or opengl).

include cloth.fs
include tiny_font.fs

720 value w   540 value h   \ the window (gl_cloth.fs follows its size)
fvariable yaw   fvariable pitch   \ how the cloth is seen, in radians
defer paint ( $rrggbb -- )
defer shape-changed ( -- )   :noname ; is shape-changed   \ after the shape changed

\ ---- The shapes other than the ball, as triangles ----
create vtab 40 3 * sfloats allot   \ the corners of the shape
fvariable at-x   fvariable at-z   \ where the corners are put: 0, or where the shape stands
: v! ( n F: x y z -- )
  3 * sfloats vtab + >r  at-z sf@ f+ r@ 2 sfloats + sf!  r@ sfloat+ sf!  at-x sf@ f+ r> sf! ;
: v@ ( n c -- F: r ) swap 3 * + sfloats vtab + sf@ ;
create tri 12 sfloats allot        \ a triangle: three corners x y z, then its normal
: tri@ ( k -- F: r ) sfloats tri + sf@ ;
: tri! ( F: r -- ) ( k -- ) sfloats tri + sf! ;
defer triangle ( -- )              \ draws tri
fvariable inside-y                 \ a point (0 inside-y 0) in the shape: normals away from it
fvariable e1x  fvariable e1y  fvariable e1z  fvariable e2x  fvariable e2y  fvariable e2z
: edges ( -- )
  3 tri@ 0 tri@ f- e1x sf!  4 tri@ 1 tri@ f- e1y sf!  5 tri@ 2 tri@ f- e1z sf!
  6 tri@ 0 tri@ f- e2x sf!  7 tri@ 1 tri@ f- e2y sf!  8 tri@ 2 tri@ f- e2z sf! ;
: tri-normal ( -- )
  edges
  e1y sf@ e2z sf@ f*  e1z sf@ e2y sf@ f* f-  9 tri!
  e1z sf@ e2x sf@ f*  e1x sf@ e2z sf@ f* f-  10 tri!
  e1x sf@ e2y sf@ f*  e1y sf@ e2x sf@ f* f-  11 tri!
  9 tri@ fdup f*  10 tri@ fdup f* f+  11 tri@ fdup f* f+  fsqrt 1e-9 fmax
  12 9 do i tri@ fover f/ i tri! loop  fdrop
  9 tri@ 0 tri@ at-x sf@ f- f*  10 tri@ 1 tri@ inside-y sf@ f- f* f+  11 tri@ 2 tri@ at-z sf@ f- f* f+
  f0< if 12 9 do i tri@ fnegate i tri! loop then ;
: vcopy { slot n }   ( slot n -- ) 3 0 do n i v@ slot 3 * i + tri! loop ;
: tri3 { a b c }   ( a b c -- ) 0 a vcopy 1 b vcopy 2 c vcopy tri-normal triangle ;
: quad { a b c d }   ( a b c d -- ) a b c tri3  a c d tri3 ;
: half ( n bit F: r -- F: r' ) and 0= if fnegate then ;
: cube-tris ( -- )
  0e inside-y sf!
  8 0 do i  cube-half i 1 half  cube-half i 2 half  cube-half i 4 half  v! loop
  0 2 6 4 quad  1 3 7 5 quad  0 1 5 4 quad  2 3 7 6 quad  0 1 3 2 quad  4 5 7 6 quad ;
32 constant slices
: cone-tris ( -- )
  floor-y 0.2e f+ inside-y sf!
  0 0e peak-y 0e v!   slices 1+ 0e floor-y 0.002e f+ 0e v!
  slices 0 do
    i 1+  i s>f slices s>f f/ 6.2831853e f* fsincos base-half f* fswap base-half f*
    floor-y 0.002e f+ fswap v!
  loop
  slices 0 do
    0  i 1+  i 1+ slices mod 1+ tri3
    slices 1+  i 1+ slices mod 1+  i 1+ tri3
  loop ;
: pyramid-tris ( -- )
  floor-y 0.2e f+ inside-y sf!
  0 0e peak-y 0e v!
  1 base-half fnegate floor-y 0.002e f+ base-half fnegate v!
  2 base-half floor-y 0.002e f+ base-half fnegate v!
  3 base-half floor-y 0.002e f+ base-half v!
  4 base-half fnegate floor-y 0.002e f+ base-half v!
  0 1 2 tri3  0 2 3 tri3  0 3 4 tri3  0 4 1 tri3  1 2 3 4 quad ;
: hopper-tris ( -- )
  hopper-top 0.5e f* hopper-bottom 0.5e f* f+ inside-y sf!
  4 0 do
    i  top-half i 1+ 2 half  hopper-top  top-half i 2 half  v!   \ around: - - , + - , + + , - +
    i 4 +  bottom-half i 1+ 2 half  hopper-bottom  bottom-half i 2 half  v!
  loop
  0 1 5 4 quad  1 2 6 5 quad  2 3 7 6 quad  3 0 4 7 quad ;
: shape-triangles ( -- )   ( all but the ball, which each demo draws its own way )
  shape case 1 of cube-tris endof 2 of cone-tris endof 3 of pyramid-tris endof
             4 of hopper-tris endof endcase ;
: closed? ( -- f ) shape 4 <> ;   \ the hopper is seen from inside too
: shape-tint ( -- $rrggbb )
  shape case 0 of $7a6cf0 endof 1 of $e0a050 endof 2 of $58a8e8 endof
             3 of $e8c860 endof $a8b0c0 swap endcase ;

\ ---- What is shown, and the buttons ----
0 value auto        -1 to auto     \ a finer mesh at each fall
0 value frame-ms                   \ the time of the last frame of the cloth
0 value frames                     \ frames since the cloth was dropped
0 value shown-ms                   \ the time of a whole frame, drawing too
0 value frame-start
: say ( x y a n -- x' y )   2over 2over 2 tiny-type  nip 2 tiny-width rot + swap ;
: say# ( x y n -- x' y )   0 <# #s #> say ;
: in-c? ( -- f )   ( the step on whole arrays, with the words in C )
  [defined] cloth-step-arrays [if] action-of cloth-step ['] cloth-step-arrays = [else] 0 [then] ;
: legend ( -- )
  $f4f1de paint
  12 12 shape-name say  s" , " say  side say#  s"  x " say  side say#  s"  masses, " say  #springs say#
  s"  springs, " say  substeps say#  s"  steps a frame" say 2drop
  12 30 s" cloth " say  frame-ms say#  s"  ms " say
  in-c? if s" (words in C)" else s" (Forth)" then say
  s" , whole frame " say  shown-ms say#  s"  ms" say 2drop
  $8890b0 paint
  12 48 auto if s" finer and the next shape at each fall" else s" + and - change the mesh" then say
  s" , s the shape" say 2drop ;
: button ( x a n -- )   ( a button of 60 x 36 at the bottom )
  >r >r  $303a5a paint  dup h 48 - 60 36 tiny-box
  $f4f1de paint  12 + h 36 - r> r> 3 tiny-type ;
: buttons ( -- )
  w 350 - s" shp" button  w 280 - in-c? if s" fth" else s"  c" then button
  w 210 - s"  -" button   w 140 - s"  +" button   w 70 - s" new" button ;
: hit ( x y -- n )   ( the button under that point: 1 -, 2 +, 3 again, 4 Forth or C, 5 shape, else 0 )
  h 48 - h 12 - within 0= if drop 0 exit then
  w - 350 + dup 0< if drop 0 exit then
  70 /mod swap 60 < 0= if drop 0 exit then
  dup 0= if drop 5 exit then  dup 1 = if drop 4 exit then  dup 5 < if 1- else drop 0 then ;

\ ---- Turning, the keys, the clicks ----
0 value held   0 value moved   0 value press-x   0 value press-y   0 value last-x   0 value last-y
0 value was-key
: again ( -- ) drop-cloth 0 to frames ;
: by-hand ( xt -- ) 0 to auto execute 0 to frames ;
: forth-or-c ( -- )   ( the other way to compute the cloth: in Forth, or with the words in C )
  [defined] cloth-step-arrays [if]
    in-c? if ['] cloth-step-forth else ['] cloth-step-arrays then is cloth-step
    0 to auto  0 to frame-ms
  [then] ;
: next-shape ( -- ) shape 1+ #shapes mod to shape  shape-changed ;
: press ( n -- )
  case 1 of ['] smaller by-hand endof  2 of ['] bigger by-hand endof  3 of again endof
       4 of forth-or-c endof  5 of next-shape again endof endcase ;
: mouse ( -- )
  LEFT-BUTTON pressed? if
    held 0= if mouse-x dup to press-x to last-x  mouse-y dup to press-y to last-y  0 to moved  -1 to held then
    mouse-x press-x - abs mouse-y press-y - abs + 8 > if -1 to moved then
    moved if
      mouse-x last-x - s>f 0.01e f* yaw sf@ f+ yaw sf!  mouse-x to last-x
      mouse-y last-y - s>f 0.01e f* pitch sf@ f+ pitch sf!   \ all around, over the top too
    then  mouse-y to last-y
  else
    held moved 0= and if press-x press-y hit press then  0 to held
  then ;
: key-hit ( -- n )   ( the key held this frame, as a button number )
  [char] - pressed? if 1 exit then
  [char] + pressed? [char] = pressed? or if 2 exit then
  key-space pressed? if 3 exit then
  [char] f pressed? if 4 exit then
  [char] s pressed? if 5 exit then  0 ;
: push-shape ( F: way -- )   ( away from the eye, or toward it: 1 cm a frame )
  0.01e f*  pitch sf@ fcos f0< if fnegate then   \ seen upside down: the far side is below
  fdup yaw sf@ fsin f* fnegate  fswap yaw sf@ fcos f* fnegate  move-shape ;
: side-shape ( F: way -- )   ( to the right of the eye, or to the left )
  0.01e f*  fdup yaw sf@ fcos f*  fswap yaw sf@ fsin f* fnegate  move-shape ;
: key-control ( -- )
  key-hit dup was-key <> over and if dup press then to was-key
  key-up pressed? if 1e push-shape then   key-down pressed? if -1e push-shape then
  key-left pressed? if -1e side-shape then   key-right pressed? if 1e side-shape then ;

\ ---- The frame ----
: grow ( -- )   ( in auto mode, a new fall every 5 s on the next shape, finer while a frame takes under 45 ms )
  auto 0= if exit then
  frames 300 < if exit then
  next-shape  shown-ms 45 < side max-side < and if bigger else drop-cloth then  0 to frames ;
: smooth ( old new -- ) swap 3 * + 2 + 4 / ;
: compute ( -- )   ( a frame of the cloth; frame-ms and shown-ms follow the times, smoothed )
  ticks  dup frame-start - shown-ms swap smooth to shown-ms  dup to frame-start
  cloth-frame ticks swap -  frame-ms swap smooth to frame-ms  1 +to frames ;
: turn ( -- ) held if exit then  yaw sf@ 0.004e f+ yaw sf! ;

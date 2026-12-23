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

\ An illusion: a carousel that turns one way or the other, as you look at it.
\   lugforth examples/graphics/spin_illusion/gl_carousel.fs
\ Left, Right: push the spin that way (the front of the carousel, as the
\ program means it); through the stop, it turns the other way.  Space: reverses.
\ Up, Down: the tilt, from above, through flat (where it flips most easily)
\ to from below.  p: shows the depth (the
\ back smaller and darker), which holds the eye to the true direction.
\ Esc leaves.
\ Nothing in the picture says what is in front: no perspective, no light, dots
\ on the surfaces that go round with them (the far ones and the near ones
\ alike), white lines drawn over everything. So the eye
\ chooses, and may change its mind: look at one ball, or at the floor, and
\ think of it as going behind when it goes in front.

opengl

( ---- The shader: places in pixels, a colour, a speckle fixed on the screen ---- )
: vertex-source r|
layout(location = 0) in vec2 place;
uniform vec4 size;
void main() {
  gl_Position = vec4(place.x / size.x * 2.0 - 1.0, 1.0 - place.y / size.y * 2.0, 0.0, 1.0);
}
| ;
: fragment-source r|
uniform vec4 paint;
out vec4 color;
void main() { color = vec4(paint.rgb, 1.0); }
| ;
\ The dots of the surfaces are points of the carousel, turned and projected by
\ the card: they go round with everything else.
: dot-source r|
layout(location = 0) in vec3 place;
uniform vec4 size;
uniform vec4 turn;    // cos, sin of the carousel, cos, sin of the tilt
uniform vec4 view;    // pixels for a unit, middle x, middle y, size of a dot
uniform vec4 centre;  // added once turned: the centre of a ball
void main() {
  vec3 p = vec3(place.x * turn.x - place.z * turn.y, place.y,
                place.x * turn.y + place.z * turn.x) * (centre.w > 0.0 ? centre.w : 1.0)
           + centre.xyz;
  vec2 s = vec2(view.y + p.x * view.x,
                view.z - (p.y * turn.z - p.z * turn.w) * view.x);
  gl_Position = vec4(s.x / size.x * 2.0 - 1.0, 1.0 - s.y / size.y * 2.0, 0.0, 1.0);
  gl_PointSize = view.w;
}
| ;
0 value program   0 value u-size   0 value u-paint   0 value buffer

( ---- A batch of corners, two floats each, sent and drawn at once ---- )
24000 constant floats-max
create corners floats-max sfloats allot
0 value used
: v, ( F: x y -- )
   used floats-max 2 - > if fdrop fdrop exit then
   fswap corners used sfloats + sf!   corners used 1+ sfloats + sf!   2 +to used ;
create paint 4 sfloats allot
: paint! ( F: r g b grain -- )
   paint 12 + sf!  paint 8 + sf!  paint 4 + sf!  paint sf! ;
: flush-batch ( -- )   \ what was collected, in the colour of paint
   used if
      u-paint paint gl-vec4
      $8892 used 4 * corners $88E0 glBufferData drop
      0 used 2/ gl-triangles
   then
   0 to used ;

( ---- The view: orthographic, seen a little from above ---- )
fvariable spin        \ the angle of the carousel, radians
fvariable tilt-cos   fvariable tilt-sin
fvariable unit        \ pixels for one unit
fvariable mid-x   fvariable mid-y
18 value tilt
0 value cue           \ true: the depth is shown
fvariable wx   fvariable wy   fvariable wz
: project ( F: x y z -- sx sy )
   wz sf!  wy sf!  wx sf!
   wx sf@ unit sf@ f* mid-x sf@ f+
   mid-y sf@  wy sf@ tilt-cos sf@ f*  wz sf@ tilt-sin sf@ f*  f-  unit sf@ f*  f- ;
1.0e  fconstant floor-radius
1.05e fconstant roof-radius
0.78e fconstant pole-radius
1.55e fconstant roof-height
2.02e fconstant apex-height
0.115e fconstant ball-radius
8 constant poles

: set-view ( -- )   \ the carousel in the middle of the window, as big as it holds
   gl-size { w h }
   tilt s>f 3.14159265e f* 180e f/ fsincos tilt-cos sf! tilt-sin sf!
   w s>f 2.5e f/  h s>f 2.7e f/  fmin unit sf!
   w s>f 2e f/ mid-x sf!
   \ the middle of the picture: between the top of the roof and the front of the floor
   apex-height tilt-cos sf@ f*
   roof-height tilt-cos sf@ f*  roof-radius tilt-sin sf@ fabs f*  f+  fmax
   floor-radius tilt-sin sf@ fabs f*  f-  2e f/  unit sf@ f*
   h s>f 2e f/ f+  mid-y sf! ;

\ a point of a circle of the carousel: radius, height, angle (0 to the right,
\ a quarter turn toward the eye)
fvariable c-r   fvariable c-y   fvariable c-a
: around ( F: radius y angle -- sx sy )
   c-a sf!  c-y sf!  c-r sf!
   c-a sf@ fcos c-r sf@ f*   c-y sf@   c-a sf@ fsin c-r sf@ f*   project ;

( ---- Shapes, in pixels ---- )
fvariable ax   fvariable ay   fvariable bx   fvariable by
fvariable ox   fvariable oy   fvariable half-width
: line ( F: x0 y0 x1 y1 -- )   \ a thick line: two triangles
   by sf!  bx sf!  ay sf!  ax sf!
   bx sf@ ax sf@ f-  by sf@ ay sf@ f-   ( F: dx dy )
   fover fdup f*  fover fdup f*  f+ fsqrt
   fdup 0.001e f< if fdrop fdrop fdrop exit then
   half-width sf@ fswap f/             ( F: dx dy k )
   frot fover f*  ox sf!               ( F: dy k )   \ ox: dx k
   f*  oy sf!                                        \ oy: dy k
   ax sf@ oy sf@ f-  ay sf@ ox sf@ f+  v,
   ax sf@ oy sf@ f+  ay sf@ ox sf@ f-  v,
   bx sf@ oy sf@ f+  by sf@ ox sf@ f-  v,
   ax sf@ oy sf@ f-  ay sf@ ox sf@ f+  v,
   bx sf@ oy sf@ f+  by sf@ ox sf@ f-  v,
   bx sf@ oy sf@ f-  by sf@ ox sf@ f+  v, ;

fvariable disc-x   fvariable disc-y   fvariable disc-r
32 constant disc-sides
: disc-point ( k -- ) ( F: -- x y )
   s>f 6.2831853e f* disc-sides s>f f/
   fdup fcos disc-r sf@ f* disc-x sf@ f+  fswap fsin disc-r sf@ f* disc-y sf@ f+ ;
: disc ( F: x y r -- )   \ filled
   disc-r sf!  disc-y sf!  disc-x sf!
   disc-sides 0 do
      disc-x sf@ disc-y sf@ v,   i disc-point v,   i 1+ disc-point v,
   loop ;
: ring ( F: x y r -- )   \ its outline
   disc-r sf!  disc-y sf!  disc-x sf!
   disc-sides 0 do  i disc-point  i 1+ disc-point  line  loop ;

( ---- The carousel: a floor, a roof with a scalloped edge, poles and balls ---- )
96 constant floor-sides
160 constant roof-sides     \ 16 scallops of 10

: floor-point ( k -- ) ( F: -- sx sy )
   s>f 6.2831853e f* floor-sides s>f f/   floor-radius 0e frot around ;
: roof-point ( k -- ) ( F: -- sx sy )   \ the edge turns with the carousel
   dup 10 mod s>f 10e f/ 3.14159265e f* fsin -0.085e f* roof-height f+  ( F: y )
   s>f 6.2831853e f* roof-sides s>f f/ spin sf@ f+                      ( F: y angle )
   roof-radius  frot frot  around ;
: apex ( F: -- sx sy )   0e apex-height 0e project ;

: pole-angle ( i -- ) ( F: -- a )
   s>f 6.2831853e f* poles s>f f/ spin sf@ f+ ;
fvariable clock
: ball-height ( i -- ) ( F: -- y )   \ each goes up and down
   s>f 2.4e f*  clock sf@ 1.7e f*  f+  fsin 0.48e f*  0.72e f+ ;
: ball-centre ( i -- ) ( F: -- sx sy )
   pole-radius  dup ball-height  pole-angle  around ;
: ball-size ( -- ) ( F: -- r )   ball-radius unit sf@ f* ;
: pole ( i -- )
   pole-radius 0e dup pole-angle around
   pole-radius roof-height pole-angle around
   line ;

( ---- The dots: made once, at random places of each surface ---- )
12345 value seed
: rnd ( F: -- r )   \ from 0 to 1 (xorshift: a weaker one draws stripes on the roof)
   seed  dup 13 lshift xor $ffffffff and  dup 17 rshift xor
   dup 5 lshift xor $ffffffff and  dup to seed
   8 rshift s>f 16777216e f/ ;
: angle-rnd ( F: -- a )   rnd 6.2831853e f* ;

2600 constant floor-dots
3600 constant roof-base-dots   \ all over the cone
2600 constant roof-top-dots    \ more of them towards the point, thinning out
roof-base-dots roof-top-dots + constant roof-dots
420 constant ball-dots
floor-dots roof-dots + ball-dots + constant dots
create dot-places dots 3 * sfloats allot
0 value made
fvariable d-x   fvariable d-y   fvariable d-z
: dot, ( F: x y z -- )
   d-z sf!  d-y sf!  d-x sf!
   made 3 * sfloats dot-places +
   d-x sf@ dup sf!  d-y sf@ dup 4 + sf!  d-z sf@ 8 + sf!  1 +to made ;
fvariable d-a   fvariable d-u
: on-circle ( F: radius y -- )   \ at the angle d-a
   d-y sf!  fdup d-a sf@ fcos f*  d-y sf@  frot d-a sf@ fsin f*  dot, ;
: floor-dot ( -- )   angle-rnd d-a sf!  rnd fsqrt floor-radius f*  0e on-circle ;
: cone-dot ( F: u -- )   \ on the cone, u from 0 (the point) to 1 (the scalloped edge)
   d-u sf!  angle-rnd d-a sf!
   d-u sf@ roof-radius f*
   d-a sf@ 8e f* fsin fabs -0.085e f* roof-height f+   ( F: radius edge-height )
   apex-height fswap f- d-u sf@ f*  apex-height fswap f-   on-circle ;
: roof-dot ( -- )   rnd fsqrt cone-dot ;   \ even over the surface
: top-dot ( -- )   rnd cone-dot ;          \ crowded at the point
: ball-dot ( -- )   \ on a sphere round 0 0 0
   rnd 2e f* 1e f-  d-u sf!                        \ height, uniform
   angle-rnd d-a sf!
   1e d-u sf@ fdup f* f- fsqrt ball-radius f*   d-u sf@ ball-radius f*   on-circle ;
: make-dots ( -- )
   0 to made
   floor-dots 0 do floor-dot loop
   roof-base-dots 0 do roof-dot loop
   roof-top-dots 0 do top-dot loop
   ball-dots 0 do ball-dot loop ;

( ---- Drawing the dots ---- )
create size 4 sfloats allot
0 value dot-program   0 value dot-buffer
0 value d-size   0 value d-turn   0 value d-view   0 value d-centre   0 value d-paint
create turn-v 4 sfloats allot
create view-v 4 sfloats allot
create centre-v 4 sfloats allot   centre-v 4 sfloats 0 fill
: at-centre ( F: x y z -- )   centre-v 8 + sf!  centre-v 4 + sf!  centre-v sf! ;
: scale-dots ( F: unit-scaled -- )   unit sf@ f/ centre-v 12 + sf! ;   \ a ball made smaller or bigger
: points ( first count -- )   0 -rot glDrawArrays drop ;
: use-dots ( -- )
   dot-program gl-use
   spin sf@ fsincos  turn-v sf!  turn-v 4 + sf!
   tilt-cos sf@ turn-v 8 + sf!   tilt-sin sf@ turn-v 12 + sf!
   unit sf@ view-v sf!  mid-x sf@ view-v 4 + sf!  mid-y sf@ view-v 8 + sf!
   unit sf@ 0.0085e f* 1.5e fmax view-v 12 + sf!
   d-size size gl-vec4   d-turn turn-v gl-vec4   d-view view-v gl-vec4
   0e 0e 0e at-centre   0e centre-v 12 + sf!
   dot-buffer gl-bind  0 3 12 0 gl-pointer ;
: use-flat ( -- )   program gl-use   buffer gl-bind  0 2 8 0 gl-pointer ;
\ one dot in three darker than the surface, the others lighter
: two-tones {: first count | third :} ( first count -- ) ( F: light-rgb dark-rgb -- )
   count 3 / to third
   d-centre centre-v gl-vec4
   0e paint!  d-paint paint gl-vec4   first third points
   0e paint!  d-paint paint gl-vec4   first third +  count third - points ;

( ---- Colours ---- )
: floor-paint   0.20e 0.14e 0.17e 0e paint! ;
: ball-paint    0.45e 0.37e 0.40e 0e paint! ;
: white-paint   0.95e 0.93e 0.93e 0e paint! ;

: draw-floor ( -- )
   floor-paint
   floor-sides 0 do
      0e 0e 0e project v,   i floor-point v,   i 1+ floor-point v,
   loop flush-batch
   use-dots   0 floor-dots   0.55e 0.43e 0.49e   0.08e 0.05e 0.07e   two-tones
   use-flat ;
: draw-roof ( -- )
   floor-paint
   roof-sides 0 do
      apex v,   i roof-point v,   i 1+ roof-point v,
   loop flush-batch
   use-dots   floor-dots roof-dots   0.55e 0.43e 0.49e   0.08e 0.05e 0.07e   two-tones
   use-flat ;
fvariable tint   \ 1 for all, less for the balls at the back when the depth shows
: tinted ( F: r -- r' )   tint sf@ f* ;
: ball-dots-of {: i :} ( i -- )
   pole-radius i pole-angle fcos f*   i ball-height   pole-radius i pole-angle fsin f*
   at-centre
   floor-dots roof-dots +  ball-dots
   0.95e tinted 0.82e tinted 0.87e tinted   0.20e tinted 0.14e tinted 0.17e tinted
   two-tones ;
: draw-ball-dots ( -- )
   1e tint sf!   use-dots  poles 0 do i ball-dots-of loop  use-flat ;
: floor-outline ( -- )   floor-sides 0 do  i floor-point  i 1+ floor-point  line  loop ;
: roof-outline ( -- )
   roof-sides 0 do  i roof-point  i 1+ roof-point  line  loop ;   \ no line above: the dots make the shape of the roof
: centre-pole ( -- )   0e 0e 0e project  0e roof-height 0e project  line ;

: draw-plain ( -- )   \ all alike: nothing tells the front from the back
   draw-floor  draw-roof
   ball-paint  poles 0 do  i ball-centre ball-size disc  loop  flush-batch
   draw-ball-dots
   white-paint
   floor-outline  roof-outline  centre-pole
   poles 0 do  i pole  i ball-centre ball-size ring  loop
   flush-batch ;

\ With the depth: the back first, small and dim, the front over it.
fvariable near-ness   \ 0 at the very back, 1 at the very front
: near! ( i -- )   pole-angle fsin 1e f+ 2e f/ near-ness sf! ;
: shade ( F: r -- r' )   near-ness sf@ 0.75e f* 0.25e f+ f* ;
: dim-white ( -- )   \ the white of the lines, darker at the back
   white-paint
   paint sf@ shade paint sf!   paint 4 + sf@ shade paint 4 + sf!   paint 8 + sf@ shade paint 8 + sf! ;
fvariable deep-r
: deep-pole ( i -- )
   dup near!
   ball-size near-ness sf@ 0.6e f* 0.7e f+ f* deep-r sf!
   dim-white  dup pole  flush-batch
   0.45e shade 0.37e shade 0.40e shade 0e paint!
   dup ball-centre deep-r sf@ disc  flush-batch
   near-ness sf@ 0.75e f* 0.25e f+ tint sf!
   dup  use-dots  near-ness sf@ 0.6e f* 0.7e f+ unit sf@ f*   ( F: the ball is scaled )
   scale-dots  ball-dots-of  use-flat
   dim-white  ball-centre deep-r sf@ ring  flush-batch ;
: draw-deep ( -- )
   draw-floor  draw-roof
   white-paint  floor-outline  roof-outline  centre-pole  flush-batch
   poles 0 do  i near!  near-ness sf@ 0.5e f<     if i deep-pole then  loop
   poles 0 do  i near!  near-ness sf@ 0.5e f< 0=  if i deep-pole then  loop ;

create black 4 sfloats allot   0e black sf!  0e black 4 + sf!  0e black 8 + sf!  1e black 12 + sf!
: draw ( -- )
   set-view
   black gl-clear
   program gl-use
   gl-size swap s>f size sf!  s>f size 4 + sf!
   u-size size gl-vec4
   unit sf@ 0.0062e f* 0.9e fmax half-width sf!
   buffer gl-bind  0 2 8 0 gl-pointer
   cue if draw-deep else draw-plain then ;

: prepare ( -- )   \ after gl-screen
   vertex-source fragment-source gl-program to program
   program s" size" gl-uniform to u-size
   program s" paint" gl-uniform to u-paint
   dot-source fragment-source gl-program to dot-program
   dot-program s" size" gl-uniform to d-size
   dot-program s" turn" gl-uniform to d-turn
   dot-program s" view" gl-uniform to d-view
   dot-program s" centre" gl-uniform to d-centre
   dot-program s" paint" gl-uniform to d-paint
   make-dots
   dot-places made 3 * sfloats gl-buffer to dot-buffer
   gl-desktop if $8642 glEnable drop then   \ the desktop GL: the shader gives the size of a dot
   corners floats-max sfloats gl-buffer to buffer
   $0B71 glDisable drop ;   \ no depth test: drawn in order, nothing hides

( ---- The loop ---- )
9 value speed       \ tenths of a radian a second; negative: the front goes right
: key-hit ( k -- f )   dup pressed? if unpress -1 else drop 0 then ;
: control ( -- )
   key-space key-hit if speed negate to speed then
   key-left key-hit if speed 2 + 31 min to speed then
   key-right key-hit if speed 2 - -31 max to speed then
   key-up key-hit if tilt 3 - -36 max to tilt then
   key-down key-hit if tilt 3 + 36 min to tilt then
   [char] p key-hit if cue 0= to cue then ;
: animate ( F: seconds -- )
   fdup clock sf@ f+ clock sf!
   speed s>f 10e f/ f*  spin sf@ f+ spin sf! ;
: step ( -- )   dt 0 max 100 min s>f 1000e f/ animate ;

: demo ( -- )
   720 720 gl-screen   s" Which way does it turn?" title
   prepare  0e spin sf!  0e clock sf!
   ." Space: reverse. Left Right: push the spin that way. Up Down: tilt. p: show the depth. Esc: leave." cr
   begin
      events control step draw gl-flip
   key-esc pressed? quit? or until
   gl-close ;

[defined] gl-carousel-no-run [if] [else]
demo bye
[then]

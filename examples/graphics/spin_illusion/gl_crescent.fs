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

\ An illusion: a speckled crescent, a flat crescent plate (a leaf bent in its plane,
\ turned round its middle) that turns one way or the other, as you look at it.
\   lugforth examples/graphics/spin_illusion/gl_crescent.fs
\ Left, Right: push the spin that way (the near face of the crescent, as the
\ program means it); the spin first goes to zero, and a new push turns it
\ the other way. Space: stops, then starts again the other way. Up, Down: the tilt, from above, through flat to from below. Esc
\ leaves.
\ Nothing in the picture says what is in front: no perspective, no light, no
\ hiding, only a speckle on the skin of the leaf (the far side of the strip is
\ drawn as the near one) and a thin glowing line along its two edges, with
\ faint ribs across. So the eye chooses, and may change its mind: look at
\ the tip, and think of the strip as coming to you, or going away.

opengl

( ---- The shaders: places in pixels, a colour; and the dots ---- )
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
\ The dots are points of the ball, turned and projected by the card: they go
\ round with the crescent. Each has a shade of violet taken from its own place.
: dot-source r|
layout(location = 0) in vec3 place;
uniform vec4 size;
uniform vec4 turn;    // cos, sin of the spin, cos, sin of the tilt
uniform vec4 view;    // pixels for a unit, middle x, middle y, size of a dot
out float shade;
void main() {
  vec3 p = vec3(place.x * turn.x - place.z * turn.y, place.y,
                place.x * turn.y + place.z * turn.x);
  vec2 s = vec2(view.y + p.x * view.x,
                view.z - (p.y * turn.z - p.z * turn.w) * view.x);
  gl_Position = vec4(s.x / size.x * 2.0 - 1.0, 1.0 - s.y / size.y * 2.0, 0.0, 1.0);
  gl_PointSize = view.w;
  shade = fract(sin(dot(place, vec3(12.9898, 78.233, 37.719))) * 43758.5453);
}
| ;
: dot-fragment-source r|
in float shade;
out vec4 color;
void main() {
  float k = shade * shade;
  color = vec4(mix(vec3(0.22, 0.17, 0.32), vec3(0.97, 0.94, 1.0), k), 1.0);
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
fvariable spin        \ the angle of the crescent, radians
fvariable tilt-cos   fvariable tilt-sin
fvariable unit        \ pixels for one unit (the radius of the ball)
fvariable mid-x   fvariable mid-y
18 value tilt
fvariable wx   fvariable wy   fvariable wz
: project ( F: x y z -- sx sy )
   wz sf!  wy sf!  wx sf!
   wx sf@ unit sf@ f* mid-x sf@ f+
   mid-y sf@  wy sf@ tilt-cos sf@ f*  wz sf@ tilt-sin sf@ f*  f-  unit sf@ f*  f- ;
: set-view ( -- )   \ the ball in the middle of the window, as big as it holds
   gl-size { w h }
   tilt s>f 3.14159265e f* 180e f/ fsincos tilt-cos sf! tilt-sin sf!
   w s>f 2.6e f/  h s>f 2.6e f/  fmin unit sf!
   w s>f 2e f/ mid-x sf!   h s>f 2e f/ mid-y sf! ;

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

12345 value seed
: rnd ( F: -- r )   \ from 0 to 1 (xorshift: a weaker one draws stripes)
   seed  dup 13 lshift xor $ffffffff and  dup 17 rshift xor
   dup 5 lshift xor $ffffffff and  dup to seed
   8 rshift s>f 16777216e f/ ;

( ---- The crescent: a flat plate, turned round its vertical middle ---- )
\ A crescent of the plane: along the height y (from -1 to 1) the strip bulges
\ by bend * env, env = sqrt(1 - y y) (0 at the two tips), and is 2 * wide * env
\ across, t going from -1 (inner edge) to 1 (outer edge). It turns round
\ the vertical line x = xmid: seen from the front it is the crescent, edge
\ on it is a line, then it is the crescent again, the other way round.
0.72e fconstant bend
0.28e fconstant wide
0.45e fconstant xmid
fvariable px   fvariable py   fvariable pz
: place ( F: x y z -- sx sy )   \ turned by spin round the vertical, then projected
   pz sf!  py sf!  px sf!
   px sf@ spin sf@ fcos f*  pz sf@ spin sf@ fsin f* f-
   py sf@
   px sf@ spin sf@ fsin f*  pz sf@ spin sf@ fcos f* f+
   project ;
fvariable ey   fvariable et   fvariable ep
: envelope ( F: y -- env )   fdup f* 1e fswap f- 0e fmax fsqrt ;
: strip-xyz ( F: y t -- x y z )   \ the point of the strip at height y, across t
   et sf!  ey sf!
   ey sf@ envelope ep sf!
   ep sf@  bend et sf@ wide f* f+ f*  xmid f-   ey sf@   0e ;
: surface ( F: y t -- sx sy )   strip-xyz place ;
80 constant segments
: level-y ( i -- ) ( F: -- y )   s>f 2e f* segments s>f f/ 1e f- ;
fvariable edge-t
: meridian ( F: t -- )   \ one edge, as a polyline
   edge-t sf!
   segments 0 do
      i level-y edge-t sf@ surface   i 1+ level-y edge-t sf@ surface   line
   loop ;
: outline ( -- )   -1e meridian  1e meridian ;
fvariable rib-y
: parallel ( F: y -- )   \ a faint rib across the strip
   rib-y sf!
   24 0 do
      rib-y sf@  i s>f 12e f/ 1e f-  surface
      rib-y sf@  i 1+ s>f 12e f/ 1e f-  surface  line
   loop ;
: parallels ( -- )   -0.75e parallel -0.5e parallel -0.25e parallel 0e parallel
   0.25e parallel 0.5e parallel 0.75e parallel ;

( ---- The dots: made once, at random places of the strip ---- )
45000 constant dots
create dot-places dots 3 * sfloats allot
0 value made
fvariable d-x   fvariable d-y   fvariable d-z
: dot, ( F: x y z -- )
   d-z sf!  d-y sf!  d-x sf!
   made 3 * sfloats dot-places +
   d-x sf@ dup sf!  d-y sf@ dup 4 + sf!  d-z sf@ 8 + sf!  1 +to made ;
fvariable dy   fvariable dt
: skin-dot ( -- )   \ a point of the strip, kept in proportion to its width there
   rnd 2e f* 1e f-  dy sf!   rnd 2e f* 1e f-  dt sf!
   rnd dy sf@ envelope f> if exit then
   dy sf@ dt sf@ strip-xyz dot, ;
: make-dots ( -- )   0 to made   begin skin-dot made dots = until ;

( ---- Drawing the dots ---- )
create size 4 sfloats allot
0 value dot-program   0 value dot-buffer
0 value d-size   0 value d-turn   0 value d-view
create turn-v 4 sfloats allot
create view-v 4 sfloats allot
: points ( first count -- )   0 -rot glDrawArrays drop ;
: use-dots ( -- )
   dot-program gl-use
   spin sf@ fsincos  turn-v sf!  turn-v 4 + sf!
   tilt-cos sf@ turn-v 8 + sf!   tilt-sin sf@ turn-v 12 + sf!
   unit sf@ view-v sf!  mid-x sf@ view-v 4 + sf!  mid-y sf@ view-v 8 + sf!
   unit sf@ 0.0045e f* 1.2e fmax view-v 12 + sf!
   d-size size gl-vec4   d-turn turn-v gl-vec4   d-view view-v gl-vec4
   dot-buffer gl-bind  0 3 12 0 gl-pointer ;
: use-flat ( -- )   program gl-use   buffer gl-bind  0 2 8 0 gl-pointer ;

( ---- Colours: a violet glow along the two edges, three widths, the faint one first ---- )
: glow-paint ( n -- )   \ 0 wide and dim, 1 middle, 2 thin and bright
   case
     0 of 0.20e 0.07e 0.24e 0e paint! endof
     1 of 0.55e 0.30e 0.62e 0e paint! endof
     2 of 1.00e 0.86e 1.00e 0e paint! endof
   endcase ;
: width! ( n -- )   case  0 of 2.6e endof  1 of 1.5e endof  2 of 0.7e endof endcase
   unit sf@ 0.003e f* 0.6e fmax f*  half-width sf! ;
: draw-lines ( -- )
   0.42e 0.30e 0.52e 0e paint!   0.8e half-width sf!   parallels  flush-batch
   3 0 do  i glow-paint  i width!  outline  flush-batch  loop ;
: draw-speckle ( -- )   use-dots  0 dots points  use-flat ;

create black 4 sfloats allot   0.02e black sf!  0.01e black 4 + sf!  0.04e black 8 + sf!  1e black 12 + sf!
: draw ( -- )
   set-view
   black gl-clear
   program gl-use
   gl-size swap s>f size sf!  s>f size 4 + sf!
   u-size size gl-vec4
   buffer gl-bind  0 2 8 0 gl-pointer
   draw-speckle  draw-lines ;

: prepare ( -- )   \ after gl-screen
   vertex-source fragment-source gl-program to program
   program s" size" gl-uniform to u-size
   program s" paint" gl-uniform to u-paint
   dot-source dot-fragment-source gl-program to dot-program
   dot-program s" size" gl-uniform to d-size
   dot-program s" turn" gl-uniform to d-turn
   dot-program s" view" gl-uniform to d-view
   make-dots
   dot-places made 3 * sfloats gl-buffer to dot-buffer
   gl-desktop if $8642 glEnable drop then   \ the desktop GL: the shader gives the size of a dot
   corners floats-max sfloats gl-buffer to buffer
   $0B71 glDisable drop ;   \ no depth test: drawn in order, nothing hides

( ---- The loop ---- )
9 value speed       \ tenths of a radian a second; negative: the near face goes right
: key-hit ( k -- f )   dup pressed? if unpress -1 else drop 0 then ;
0 value resume      \ the spin before the stop
: push ( n -- )   \ more spin that way; across zero it stops there
   speed +  dup speed * 0< if drop 0 then  31 min -31 max to speed ;
: control ( -- )
   key-space key-hit if
      speed if speed to resume  0 to speed else resume negate dup 0= if drop -9 then to speed then
   then
   key-left key-hit if 2 push then
   key-right key-hit if -2 push then
   key-up key-hit if tilt 3 - -36 max to tilt then
   key-down key-hit if tilt 3 + 36 min to tilt then ;
: animate ( F: seconds -- )   speed s>f 10e f/ f*  spin sf@ f+ spin sf! ;
: step ( -- )   dt 0 max 100 min s>f 1000e f/ animate ;

: demo ( -- )
   800 600 gl-screen   s" Which way does it turn?" title
   prepare  0e spin sf!
   ." Space: stop, then go the other way. Left Right: push the spin (through zero). Up Down: tilt. Esc: leave." cr
   begin
      events control step draw gl-flip
   key-esc pressed? quit? or until
   gl-close ;

[defined] gl-crescent-no-run [if] [else]
demo bye
[then]

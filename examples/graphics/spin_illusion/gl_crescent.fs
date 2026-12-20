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

\ An illusion: a speckled crescent that turns one way or the other, as you look
\ at it. It is a flat eye (pointed at both ends, round between) bent into a
\ regular arc, deeper than a half circle: seen edge on it is a half moon,
\ seen face on it an eye. It turns round the vertical.
\   lugforth examples/graphics/spin_illusion/gl_crescent.fs
\ Left, Right: push the spin that way (the near face, as the program means
\ it); the spin first goes to zero, and a new push turns it the other way.
\ Space: stops, then starts again the other way. Up, Down: the tilt, from
\ above, through flat to from below. Mouse: drag to turn it by hand (the spin
\ waits while you hold) and to tilt it. Esc leaves.
\ Nothing in the picture says what is in front: no perspective, no light, no
\ hiding, only a speckle on the eye (the far side is drawn as the near one) and
\ a thin glowing line along its edge, with faint ribs across. So the eye
\ chooses, and may change its mind: look at a tip, and think of the eye as
\ coming to you, or going away.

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
8 value tilt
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

( ---- The eye: a flat strip bent into an arc of a circle ---- )
\ A point is a place u along the strip (-1 to 1, the tips) and a place t across
\ (-1 to 1). Seen from the side, at spin 0, the strip is an arc of the unit
\ circle, of half angle arc-half (more than a quarter turn: a half moon whose
\ tips curl), bulging to the left. Across, it is flat: the point t is on the
\ straight line (a rib) of its place u, of half depth half-depth * (1 - u u),
\ so it is pointed at the tips and wide in the middle.
2.0e fconstant arc-half       \ half the angle of the arc, radians (115 degrees)
0.50e fconstant half-depth    \ the widest half depth (towards, away from you)
1e arc-half fcos f- fconstant sag   \ how far the middle bulges
fvariable px   fvariable py   fvariable pz
: place ( F: x y z -- sx sy )   \ turned by spin round the vertical, then projected
   pz sf!  py sf!  px sf!
   px sf@ spin sf@ fcos f*  pz sf@ spin sf@ fsin f* f-
   py sf@
   px sf@ spin sf@ fsin f*  pz sf@ spin sf@ fcos f* f+
   project ;
fvariable ly   fvariable lt
: lens-xyz ( F: u t -- x y z )   \ the point of the strip at u along, t across
   lt sf!  ly sf!
   ly sf@ arc-half f*                       ( F: angle )
   fdup fcos arc-half fcos f- fnegate sag 2e f/ f+
   fswap fsin
   1e ly sf@ fdup f* f- half-depth f* lt sf@ f* ;
: surface ( F: y t -- sx sy )   lens-xyz place ;
80 constant segments
: lat ( i -- ) ( F: -- y )   s>f 2e f* segments s>f f/ 1e f- ;
fvariable edge-t
: meridian ( F: t -- )   \ one edge, as a polyline
   edge-t sf!
   segments 0 do
      i lat edge-t sf@ surface   i 1+ lat edge-t sf@ surface   line
   loop ;
: outline ( -- )   -1e meridian  1e meridian ;
fvariable rib-y
: parallel ( F: y -- )   \ a faint rib across the strip: a straight line
   rib-y sf!
   rib-y sf@ -1e surface  rib-y sf@ 1e surface  line ;
: parallels ( -- )   -0.75e parallel -0.5e parallel -0.25e parallel 0e parallel
   0.25e parallel 0.5e parallel 0.75e parallel ;

( ---- The dots: made once, at random places of the eye ---- )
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
   rnd  1e dy sf@ fdup f* f-  f> if exit then
   dy sf@ dt sf@ lens-xyz dot, ;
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
   0.62e 0.46e 0.74e 0e paint!   1.0e half-width sf!   parallels  flush-batch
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
30 value speed      \ hundredths of a radian a second; negative: the near face goes right
: key-hit ( k -- f )   dup pressed? if unpress -1 else drop 0 then ;
0 value resume      \ the spin before the stop
: push ( n -- )   \ more spin that way; across zero it stops there
   speed +  dup speed * 0< if drop 0 then  300 min -300 max to speed ;
0 value held   0 value last-x   0 value last-y   \ the mouse: a drag turns it by hand
: mouse-turn ( -- )
   LEFT-BUTTON pressed? if
      held if
         mouse-x last-x - negate s>f 0.01e f* spin sf@ f+ spin sf!   \ right: the near face goes right
         mouse-y last-y - 2 /  dup tilt + 36 min -36 max to tilt   2 * last-y + to last-y
      else  mouse-y to last-y  then
      -1 to held   mouse-x to last-x
   else  0 to held  then ;
: control ( -- )
   mouse-turn
   key-space key-hit if
      speed if speed to resume  0 to speed else resume negate dup 0= if drop -30 then to speed then
   then
   key-left key-hit if 5 push then
   key-right key-hit if -5 push then
   key-up key-hit if tilt 3 - -36 max to tilt then
   key-down key-hit if tilt 3 + 36 min to tilt then ;
: animate ( F: seconds -- )   speed s>f 100e f/ f*  spin sf@ f+ spin sf! ;
: step ( -- )   dt 0 max 100 min s>f 1000e f/ held if fdrop else animate then ;   \ held by the mouse: still

: demo ( -- )
   800 600 gl-screen   s" Which way does it turn?" title
   prepare  0e spin sf!
   ." Space: stop, then go the other way. Left Right: push the spin (through zero). Up Down: tilt. Mouse: drag to turn and tilt. Esc: leave." cr
   begin
      events control step draw gl-flip
   key-esc pressed? quit? or until
   gl-close ;

[defined] gl-crescent-no-run [if] [else]
demo bye
[then]

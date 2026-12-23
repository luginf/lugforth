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

\ An illusion: a speckled crescent that turns one way or the other, as you look
\ at it. It is a flat eye (pointed at both ends, round between) bent into a
\ regular arc, deeper than a half circle: seen edge on it is a half moon,
\ seen face on it an eye. It turns round the vertical.
\   lugforth examples/graphics/spin_illusion/gl_crescent.fs
\ Left, Right: push the spin that way (the near face, as the program means
\ it); the spin first goes to zero, and a new push turns it the other way.
\ Space: stops, then starts again the other way. Up, Down: the tilt, from
\ above, through flat to from below. The bar at the top: - and + change the
\ arc, the width and the speed. Mouse: drag to turn it by hand (the spin
\ waits while you hold) and to tilt it. Esc leaves.
\ Nothing in the picture says what is in front: no perspective, no light, no
\ hiding, only a speckle on the eye (the far side is drawn as the near one) and
\ a thin glowing line along its edge, with faint ribs across. So the eye
\ chooses, and may change its mind: look at a tip, and think of the eye as
\ coming to you, or going away.

opengl
include ../tiny_font.fs

( ---- The shaders: places in pixels, a colour; and the dots ---- )
: vertex-source r|
layout(location = 0) in vec2 place;
uniform vec4 size;   // width, height, depth (each batch a little nearer)
void main() {
  gl_Position = vec4(place.x / size.x * 2.0 - 1.0, 1.0 - place.y / size.y * 2.0, size.z, 1.0);
}
| ;
: fragment-source r|
uniform vec4 paint;
out vec4 color;
void main() { color = vec4(paint.rgb, 1.0); }
| ;
\ The dots are squares of the ball, turned and projected by the card: they go
\ round with the crescent. Each has a shade of violet taken from its own place.
: dot-source r|
uniform vec4 size;
uniform vec4 turn;    // cos, sin of the spin, cos, sin of the tilt
uniform vec4 view;    // pixels for a unit, middle x, middle y, size of a dot
uniform vec4 shape;   // half angle of the arc, half depth
out float shade;
// a dot is a square of two triangles: which of the six corners
const vec2 corner[6] = vec2[6](vec2(-1.0, -1.0), vec2(1.0, -1.0), vec2(-1.0, 1.0),
                               vec2(1.0, -1.0), vec2(1.0, 1.0), vec2(-1.0, 1.0));
float hash(int n) {
  uint h = uint(n) * 747796405u + 2891336453u;
  h = ((h >> ((h >> 28u) + 4u)) ^ h) * 277803737u;
  h = (h >> 22u) ^ h;
  return float(h) / 4294967296.0;
}
void main() {
  int id = gl_VertexID / 6;
  int c = gl_VertexID - id * 6;
  float u = hash(id * 4) * 2.0 - 1.0;
  float t = hash(id * 4 + 1) * 2.0 - 1.0;
  bool keep = hash(id * 4 + 2) <= 1.0 - u * u;
  shade = hash(id * 4 + 3);
  float ang = u * shape.x;
  vec3 q = vec3((cos(shape.x) - cos(ang)) + (1.0 - cos(shape.x)) * 0.5,
                sin(ang), (1.0 - u * u) * shape.y * t);
  vec3 p = vec3(q.x * turn.x - q.z * turn.y, q.y, q.x * turn.y + q.z * turn.x);
  vec2 s = vec2(view.y + p.x * view.x,
                view.z - (p.y * turn.z - p.z * turn.w) * view.x);
  s += corner[c] * view.w * 0.5;
  gl_Position = vec4(s.x / size.x * 2.0 - 1.0, 1.0 - s.y / size.y * 2.0, size.z, 1.0);
  if (!keep) gl_Position = vec4(3.0, 3.0, 0.0, 1.0);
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
0 value program   0 value u-size   0 value u-paint
create size 4 sfloats allot   \ width, height, depth: each batch nearer than the last (no depth test off on the web)
fvariable layer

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
: flush-batch ( -- )   \ what was collected, in the colour of paint, as a buffer of its own
   used if
      layer sf@ 0.0003e f- layer sf!   layer sf@ size 8 + sf!   u-size size gl-vec4
      u-paint paint gl-vec4
      corners used 4 * gl-buffer   0 2 8 0 gl-pointer
      0 used 2/ gl-triangles
      gl-delete-buffer
   then
   0 to used ;

( ---- The window: wide, or narrow like a phone upright, the bar has two rows ---- )
: narrow? ( -- f )   gl-size drop 700 < ;
: bar-h ( -- n )   narrow? if 62 else 34 then ;
: btn-y ( -- y )   narrow? if 31 else 5 then ;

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
   w s>f 2.6e f/  h bar-h - s>f 2.6e f/  fmin unit sf!
   w s>f 2e f/ mid-x sf!   h bar-h + s>f 2e f/ mid-y sf! ;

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

( ---- The eye: a flat strip bent into an arc of a circle ---- )
\ A point is a place u along the strip (-1 to 1, the tips) and a place t across
\ (-1 to 1). Seen from the side, at spin 0, the strip is an arc of the unit
\ circle, of half angle arc-half (more than a quarter turn: a half moon whose
\ tips curl), bulging to the left. Across, it is flat: the point t is on the
\ straight line (a rib) of its place u, of half depth half-depth * (1 - u u),
\ so it is pointed at the tips and wide in the middle.
\ Set from the bar at the top (arc-set, depth-set), 115 degrees and 50 percent at first.
fvariable arc-a   fvariable depth-a
: arc-half ( F: -- a )   arc-a sf@ ;           \ half the angle of the arc, radians
: half-depth ( F: -- d )   depth-a sf@ ;       \ the widest half depth (towards, away from you)
: sag ( F: -- s )   1e arc-half fcos f- ;      \ how far the middle bulges
115 value arc-deg   50 value depth-pc
: arc-set ( deg -- )   30 max 175 min dup to arc-deg  s>f 3.14159265e f* 180e f/ arc-a sf! ;
: depth-set ( pc -- )   5 max 150 min dup to depth-pc  s>f 100e f/ depth-a sf! ;
115 arc-set   50 depth-set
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

( ---- The dots: made by the card, from the number of the vertex ---- )
\ No array of dots: the vertex shader takes u, t and a shade from a hash of the
\ number of its vertex (6 vertices, two triangles, a square for each dot), and
\ keeps the dot with the probability 1 - u u, which makes them uniform on the
\ strip (it is narrower towards the tips). 68000 candidates, 45000 kept.
68000 constant dots

( ---- Drawing the dots ---- )
0 value dot-program   0 value dummy   \ a buffer for the enabled attribute 0, which the dots do not read
0 value d-size   0 value d-turn   0 value d-view   0 value d-shape
create shape-v 4 sfloats allot
create turn-v 4 sfloats allot
create view-v 4 sfloats allot
: use-dots ( -- )
   dot-program gl-use
   spin sf@ fsincos  turn-v sf!  turn-v 4 + sf!
   tilt-cos sf@ turn-v 8 + sf!   tilt-sin sf@ turn-v 12 + sf!
   unit sf@ view-v sf!  mid-x sf@ view-v 4 + sf!  mid-y sf@ view-v 8 + sf!
   unit sf@ 0.0045e f* 1.2e fmax view-v 12 + sf!
   arc-half shape-v sf!  half-depth shape-v 4 + sf!
   0.99e size 8 + sf!
   d-size size gl-vec4   d-turn turn-v gl-vec4   d-view view-v gl-vec4   d-shape shape-v gl-vec4
   dummy gl-bind  0 2 8 0 gl-pointer ;
: use-flat ( -- )   program gl-use ;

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
: draw-speckle ( -- )   use-dots  0 dots 6 * gl-triangles  use-flat ;

( ---- The state of the spin and the mouse ---- )
30 value speed      \ hundredths of a radian a second; negative: the near face goes right
: key-hit ( k -- f )   dup pressed? if unpress -1 else drop 0 then ;
: push ( n -- )   \ more spin that way; across zero it stops there
   speed +  dup speed * 0< if drop 0 then  300 min -300 max to speed ;
0 value held   0 value down   0 value ui-grab   0 value last-x   0 value last-y   0 value rep-at

( ---- A bar of buttons at the top: - and + for the arc, the width and the speed ---- )
: ui-box {: x y bw bh :}   \ a rectangle of pixels, in the current paint
   x s>f y s>f v,   x bw + s>f y s>f v,   x s>f y bh + s>f v,
   x bw + s>f y s>f v,   x bw + s>f y bh + s>f v,   x s>f y bh + s>f v, ;
' ui-box is tiny-box
: say ( x y a n -- )   2 tiny-type ;
: num-str ( n -- a n )   dup abs s>d <# #s rot sign #> ;
: group-x ( g -- x )   narrow? if gl-size drop 3 / * 6 + else 262 * 8 + then ;
: minus-x ( g -- x )   group-x narrow? 0= if 76 + then ;
: plus-x ( g -- x )   group-x narrow? if 66 else 170 then + ;
: value-x ( g -- x )   group-x narrow? if 28 else 116 then + ;
: text-y ( -- y )   btn-y 5 + ;
: adjust ( g dir -- )   \ one step of a group, dir -1 or 1
   swap case
      0 of 5 * arc-deg + arc-set endof
      1 of 5 * depth-pc + depth-set endof
      2 of 5 * push endof
      nip
   endcase ;
: bar-press ( -- )
   mouse-x mouse-y {: mx my :}
   my btn-y dup 26 + within if
      3 0 do
         mx i minus-x dup 24 + within if i -1 adjust then
         mx i plus-x dup 24 + within if i 1 adjust then
      loop
   then ;
: draw-bar ( -- )
   0.07e 0.05e 0.11e 0e paint!   0 0 gl-size drop bar-h ui-box flush-batch
   0.30e 0.24e 0.40e 0e paint!
   3 0 do  i minus-x btn-y 24 24 ui-box   i plus-x btn-y 24 24 ui-box  loop  flush-batch
   0.95e 0.90e 1.0e 0e paint!
   3 0 do
      i group-x 10  i 0= if s" ARC" else i 1 = if s" WIDTH" else s" SPEED" then then  say
      i minus-x 8 + text-y s" -" say   i plus-x 8 + text-y s" +" say
   loop
   0 value-x text-y arc-deg num-str say
   1 value-x text-y depth-pc num-str say
   2 value-x text-y speed num-str say
   flush-batch ;

create black 4 sfloats allot   0.02e black sf!  0.01e black 4 + sf!  0.04e black 8 + sf!  1e black 12 + sf!
: draw ( -- )
   set-view
   black gl-clear
   program gl-use
   gl-size swap s>f size sf!  s>f size 4 + sf!
   0.9e layer sf!
   draw-speckle  draw-lines  draw-bar ;

: prepare ( -- )   \ after gl-screen
   vertex-source fragment-source gl-program to program
   program s" size" gl-uniform to u-size
   program s" paint" gl-uniform to u-paint
   dot-source dot-fragment-source gl-program to dot-program
   dot-program s" size" gl-uniform to d-size
   dot-program s" turn" gl-uniform to d-turn
   dot-program s" view" gl-uniform to d-view
   dot-program s" shape" gl-uniform to d-shape
   corners 32 gl-buffer to dummy ;

( ---- The loop ---- )
0 value resume      \ the spin before the stop
: mouse-turn ( -- )   \ a press on the bar, or a drag that turns it by hand
   LEFT-BUTTON pressed? if
      down 0= if
         -1 to down   mouse-x to last-x   mouse-y to last-y
         mouse-y bar-h < if  -1 to ui-grab  bar-press  ticks 400 + to rep-at  else  -1 to held  then
      else
         ui-grab if
            ticks rep-at - 0< 0= if bar-press  ticks 90 + to rep-at then
         else
            mouse-x last-x - negate s>f 0.01e f* spin sf@ f+ spin sf!   \ right: the near face goes right
            mouse-y last-y - 2 /  dup tilt + 36 min -36 max to tilt   2 * last-y + to last-y
            mouse-x to last-x
         then
      then
   else  0 to down  0 to held  0 to ui-grab  then ;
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

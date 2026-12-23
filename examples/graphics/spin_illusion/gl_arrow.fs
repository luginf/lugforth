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

\ An illusion: a 3D arrow that turns one way or the other, as you look at it.
\   lugforth examples/graphics/spin_illusion/gl_arrow.fs
\ Left, Right: push the spin that way (the near face of the arrow, as the
\ program means it); through the stop, it turns the other way. Space:
\ reverses. Up, Down: the tilt, from above, through flat (where it flips most
\ easily) to from below. Esc leaves.
\ Nothing in the picture says what is in front: no perspective, no light, only
\ a glowing outline and a speckle that goes round with the arrow, drawn the
\ same on the near and the far side. So the eye chooses, and may change its
\ mind: look at the tip, and think of it as coming to you, or going away.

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
fvariable spin        \ the angle of the arrow, radians
fvariable tilt-cos   fvariable tilt-sin
fvariable unit        \ pixels for one unit
fvariable mid-x   fvariable mid-y
18 value tilt
fvariable wx   fvariable wy   fvariable wz
: project ( F: x y z -- sx sy )
   wz sf!  wy sf!  wx sf!
   wx sf@ unit sf@ f* mid-x sf@ f+
   mid-y sf@  wy sf@ tilt-cos sf@ f*  wz sf@ tilt-sin sf@ f*  f-  unit sf@ f*  f- ;
: set-view ( -- )   \ the arrow in the middle of the window, as big as it holds
   gl-size { w h }
   tilt s>f 3.14159265e f* 180e f/ fsincos tilt-cos sf! tilt-sin sf!
   w s>f 2.5e f/  h s>f 1.6e f/  fmin unit sf!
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

12345 value seed
: rnd ( F: -- r )   \ from 0 to 1 (xorshift: a weaker one draws stripes on the roof)
   seed  dup 13 lshift xor $ffffffff and  dup 17 rshift xor
   dup 5 lshift xor $ffffffff and  dup to seed
   8 rshift s>f 16777216e f/ ;
: angle-rnd ( F: -- a )   rnd 6.2831853e f* ;


( ---- The arrow: a flat shape of 7 corners, thick, in the plane of x and y ---- )
7 constant corners#
0.16e fconstant thick   \ half the thickness, along z
create shape-x  -1.0e sf, 0.25e sf, 0.25e sf, 1.0e sf, 0.25e sf, 0.25e sf, -1.0e sf,
create shape-y  -0.17e sf, -0.17e sf, -0.5e sf, 0.0e sf, 0.5e sf, 0.17e sf, 0.17e sf,
: cx ( i -- ) ( F: -- x )   corners# mod sfloats shape-x + sf@ ;
: cy ( i -- ) ( F: -- y )   corners# mod sfloats shape-y + sf@ ;
fvariable px   fvariable py   fvariable pz
: place ( F: x y z -- sx sy )   \ turned by spin round the vertical, then projected
   pz sf!  py sf!  px sf!
   px sf@ spin sf@ fcos f*  pz sf@ spin sf@ fsin f* f-
   py sf@
   px sf@ spin sf@ fsin f*  pz sf@ spin sf@ fcos f* f+
   project ;
: corner ( i -- ) ( F: z -- sx sy )   dup cx cy frot place ;
: front ( i -- ) ( F: -- sx sy )   thick corner ;
: back ( i -- ) ( F: -- sx sy )   thick fnegate corner ;
: z-at ( F: z -- )   pz sf! ;
: edge-front ( i -- )   dup front  1+ front  line ;
: edge-back ( i -- )   dup back  1+ back  line ;
: edge-side ( i -- )   dup front  back  line ;
: outline ( -- )   corners# 0 do  i edge-front  i edge-back  i edge-side  loop ;

( ---- The dots: made once, at random places along the edges, inside the shape ---- )
16000 constant dots
create dot-places dots 3 * sfloats allot
0 value made
fvariable d-x   fvariable d-y   fvariable d-z
: dot, ( F: x y z -- )
   d-z sf!  d-y sf!  d-x sf!
   made 3 * sfloats dot-places +
   d-x sf@ dup sf!  d-y sf@ dup 4 + sf!  d-z sf@ 8 + sf!  1 +to made ;
fvariable e-t   fvariable e-d   fvariable lt   0 value e-i
: lerp ( F: a b t -- r )   lt sf!  fover f-  lt sf@ f*  f+ ;
: edge-dot ( -- )   \ near an edge of the shape, a little inside it, at a depth between the two faces
   rnd corners# s>f f* f>s to e-i   rnd e-t sf!
   e-i cx  e-i 1+ cx  e-t sf@ lerp
   e-i cy  e-i 1+ cy  e-t sf@ lerp                          \ F: x y, on the edge
   rnd fdup f* 0.12e f* 1e fswap f- e-d sf!                 \ pulled toward the middle, mostly a little
   e-d sf@ f*  fswap e-d sf@ f*  fswap
   rnd 2e f* 1e f- thick f*  dot, ;
: make-dots ( -- )   0 to made   dots 0 do edge-dot loop ;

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

( ---- Colours: a cyan glow, three widths, the faint one first ---- )
: glow-paint ( n -- )   \ 0 wide and dim, 1 middle, 2 thin and bright
   case
     0 of 0.03e 0.20e 0.30e 0e paint! endof
     1 of 0.06e 0.42e 0.62e 0e paint! endof
     2 of 0.55e 0.92e 1.00e 0e paint! endof
   endcase ;
: width! ( n -- )   case  0 of 6e endof  1 of 3e endof  2 of 1.1e endof endcase
   unit sf@ 0.0062e f* 0.9e fmax f*  half-width sf! ;
: draw-lines ( -- )
   3 0 do  i glow-paint  i width!  outline  flush-batch  loop ;
: draw-speckle ( -- )
   use-dots
   0e 0e 0e at-centre  0e centre-v 12 + sf!
   d-centre centre-v gl-vec4
   0.35e 0.80e 0.95e 0e paint!   d-paint paint gl-vec4
   0 dots points
   use-flat ;

create black 4 sfloats allot   0e black sf!  0e black 4 + sf!  0e black 8 + sf!  1e black 12 + sf!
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
9 value speed       \ tenths of a radian a second; negative: the near face goes right
: key-hit ( k -- f )   dup pressed? if unpress -1 else drop 0 then ;
: control ( -- )
   key-space key-hit if speed negate to speed then
   key-left key-hit if speed 2 + 31 min to speed then
   key-right key-hit if speed 2 - -31 max to speed then
   key-up key-hit if tilt 3 - -36 max to tilt then
   key-down key-hit if tilt 3 + 36 min to tilt then ;
: animate ( F: seconds -- )   speed s>f 10e f/ f*  spin sf@ f+ spin sf! ;
: step ( -- )   dt 0 max 100 min s>f 1000e f/ animate ;

: demo ( -- )
   800 600 gl-screen   s" Which way does it turn?" title
   prepare  0e spin sf!
   ." Space: reverse. Left Right: push the spin that way. Up Down: tilt. Esc: leave." cr
   begin
      events control step draw gl-flip
   key-esc pressed? quit? or until
   gl-close ;

[defined] gl-arrow-no-run [if] [else]
demo bye
[then]

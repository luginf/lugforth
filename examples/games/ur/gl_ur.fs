#! /usr/bin/env lugforth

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
\ The Royal Game of Ur in 3D with the opengl words (OpenGL ES 3.0 through SDL2,
\ WebGL 2 in the page gl_ur.html), against the computer: the engine of ur.fs,
\ the game of ur_play.fs, and the drawings of ur_art.fs laid flat on the
\ squares.
\   lugforth examples/games/ur/gl_ur.fs
\ Space (or a click anywhere) rolls; then click a lit piece, or the square
\ with a dot of the same colour. Drag to turn the board.
\   n  a new game        u  take back your choice     f  change sides
\   t  two players, or against the computer again     1 to 4  the level
\   h  the lights        b  another board             m  mirrored
\   arrows  turn         v  the first view            esc  quit
\ Every word of this file starts with ur3-, so that none hides a word of the
\ files it includes.

opengl
include ur.fs
include ur_play.fs
include ur_art.fs
include ../../graphics/gl_scene.fs
include ../../graphics/tiny_font.fs

720 constant ur3-win-w   540 constant ur3-win-h
0.36e fconstant ur3-cell                     \ the side of a square
fvariable ur3-yaw   fvariable ur3-pitch
0 value ur3-hints-off
-1 value ur3-dirty-board   -1 value ur3-dirty   -1 value ur3-dirty-text
0 value ur3-due                              \ when the computer plays, 0: none waiting

( ---- Corners: place, normal, colour, 9 floats as in gl_scene.fs ---- )
30000 constant ur3-max    \ the board is the largest mesh, some 20000
create ur3-mesh ur3-max corner-size * allot
ur3-mesh value ur3-pen
0 value ur3-tint
fvariable ur3-nx   fvariable ur3-ny   fvariable ur3-nz
: ur3-f>pen ( F: r -- )   ur3-pen sf!  sfloat +to ur3-pen ;
: ur3-full? ( -- f )   ur3-pen ur3-mesh - ur3-max 6 - corner-size * > ;
: ur3-corner ( F: x y z -- )   \ with the normal and the colour of now
   frot ur3-f>pen  fswap ur3-f>pen  ur3-f>pen
   ur3-nx sf@ ur3-f>pen  ur3-ny sf@ ur3-f>pen  ur3-nz sf@ ur3-f>pen
   ur3-tint 16 rshift 255 and s>f 255e f/ ur3-f>pen
   ur3-tint 8 rshift 255 and s>f 255e f/ ur3-f>pen
   ur3-tint 255 and s>f 255e f/ ur3-f>pen ;
: ur3-up ( -- )   \ flat faces: full colour, however the board is turned
   0e ur3-nx sf!  1e ur3-ny sf!  0e ur3-nz sf! ;

( ---- Points and triangles ---- )
create ur3-pts 64 3 * sfloats allot
: ur3-p! ( i F: x y z -- )
   3 * sfloats ur3-pts + >r  r@ 2 sfloats + sf!  r@ sfloat+ sf!  r> sf! ;
: ur3-p@ ( i c -- F: r )   swap 3 * + sfloats ur3-pts + sf@ ;
: ur3-out ( i -- )   >r r@ 0 ur3-p@ r@ 1 ur3-p@ r> 2 ur3-p@ ur3-corner ;
fvariable ur3-ux   fvariable ur3-uy   fvariable ur3-uz
fvariable ur3-vx   fvariable ur3-vy   fvariable ur3-vz
: ur3-tri {: a b c :}   \ counter-clockwise from outside: its normal is made
   ur3-full? if exit then
   b 0 ur3-p@ a 0 ur3-p@ f- ur3-ux sf!  b 1 ur3-p@ a 1 ur3-p@ f- ur3-uy sf!
   b 2 ur3-p@ a 2 ur3-p@ f- ur3-uz sf!
   c 0 ur3-p@ a 0 ur3-p@ f- ur3-vx sf!  c 1 ur3-p@ a 1 ur3-p@ f- ur3-vy sf!
   c 2 ur3-p@ a 2 ur3-p@ f- ur3-vz sf!
   ur3-uy sf@ ur3-vz sf@ f*  ur3-uz sf@ ur3-vy sf@ f* f-  ur3-nx sf!
   ur3-uz sf@ ur3-vx sf@ f*  ur3-ux sf@ ur3-vz sf@ f* f-  ur3-ny sf!
   ur3-ux sf@ ur3-vy sf@ f*  ur3-uy sf@ ur3-vx sf@ f* f-  ur3-nz sf!
   a ur3-out b ur3-out c ur3-out ;
: ur3-quad {: a b c d :}   a b c ur3-tri  a c d ur3-tri ;

( ---- Solids ---- )
fvariable ur3-bx   fvariable ur3-by   fvariable ur3-bz
fvariable ur3-hx   fvariable ur3-hy   fvariable ur3-hz
: ur3-box ( F: cx cy cz hx hy hz -- )
   ur3-hz sf! ur3-hy sf! ur3-hx sf!  ur3-bz sf! ur3-by sf! ur3-bx sf!
   8 0 do
      ur3-bx sf@ ur3-hx sf@ i 1 and if f+ else f- then
      ur3-by sf@ ur3-hy sf@ i 2 and if f+ else f- then
      ur3-bz sf@ ur3-hz sf@ i 4 and if f+ else f- then
      i ur3-p!
   loop
   2 6 7 3 ur3-quad   0 1 5 4 ur3-quad   1 3 7 5 ur3-quad
   0 4 6 2 ur3-quad   4 5 7 6 ur3-quad   0 2 3 1 ur3-quad ;
14 constant ur3-ns
fvariable ur3-cx   fvariable ur3-cy   fvariable ur3-cz
fvariable ur3-cr   fvariable ur3-ch
: ur3-round ( i -- F: x z )   \ the point i of the circle of radius cr
   s>f ur3-ns s>f f/ 6.2831853e f* fsincos
   ur3-cr sf@ f* ur3-cx sf@ f+  fswap  ur3-cr sf@ f* ur3-cz sf@ f+ ;
fvariable ur3-tx   fvariable ur3-tz
: ur3-cylinder ( F: cx cy cz r h -- )   \ up from cy, no bottom
   ur3-ch sf! ur3-cr sf! ur3-cz sf! ur3-cy sf! ur3-cx sf!
   ur3-ns 0 do
      i ur3-round ur3-tz sf! ur3-tx sf!
      ur3-tx sf@ ur3-cy sf@ ur3-tz sf@ i ur3-p!
      ur3-tx sf@ ur3-cy sf@ ur3-ch sf@ f+ ur3-tz sf@ i ur3-ns + ur3-p!
   loop
   ur3-cx sf@ ur3-cy sf@ ur3-ch sf@ f+ ur3-cz sf@ ur3-ns 2* ur3-p!
   ur3-ns 0 do
      i  i ur3-ns +  i 1+ ur3-ns mod ur3-ns +  i 1+ ur3-ns mod  ur3-quad
      ur3-ns 2*  i 1+ ur3-ns mod ur3-ns +  i ur3-ns +  ur3-tri
   loop ;

( ---- The drawings of ur_art.fs, flat at a height ---- )
\ art-at 0 0 48: a point of a drawing is then 16 times its units. Each shape
\ goes a little above the one before, as on paper.
fvariable ur3-ox   fvariable ur3-oz   fvariable ur3-layer
: ur3-art-xz ( x y -- F: x z )
   s>f ur3-cell f* 768e f/ ur3-oz sf@ f+  s>f ur3-cell f* 768e f/ ur3-ox sf@ f+
   fswap ;
: ur3-lift ( -- )   ur3-layer sf@ 0.0002e f+ ur3-layer sf! ;
: ur3-poly-point {: a i :}
   a i 2* cells + @  a i 2* 1+ cells + @  ur3-art-xz  ( F: x z )
   ur3-layer sf@ fswap  i ur3-p! ;
: ur3-art-poly ( a n rgb -- )
   to ur3-tint  ur3-up  ur3-lift
   {: a n :}
   n 0 ?do a i ur3-poly-point loop
   n 2 - 0 ?do
      ur3-full? if leave then
      0 ur3-out  i 1+ ur3-out  i 2 + ur3-out
   loop ;
: ur3-art-circle {: x y r rgb :}
   rgb to ur3-tint  ur3-up  ur3-lift
   x y ur3-art-xz ur3-cz sf! ur3-cx sf!
   r s>f ur3-cell f* 768e f/ ur3-cr sf!
   ur3-full? if exit then
   ur3-cx sf@ ur3-layer sf@ ur3-cz sf@ 0 ur3-p!
   ur3-ns 0 do
      i ur3-round ur3-tz sf! ur3-tx sf!
      ur3-tx sf@ ur3-layer sf@ ur3-tz sf@ i 1+ ur3-p!
   loop
   ur3-ns 0 do
      ur3-full? if leave then
      0 ur3-out  i 1+ ur3-out  i 1+ ur3-ns mod 1+ ur3-out
   loop ;
' ur3-art-poly is art-poly
' ur3-art-circle is art-circle

( ---- Where things are ---- )
: ur3-x ( sx -- F: x )   s>f 3.5e f- ur3-cell f* ;
: ur3-z ( sy -- F: z )   s>f 1e f- ur3-cell f* ;
: ur3-place ( col row -- F: x z )   screen-cell  swap ur3-x ur3-z ;
: ur3-at ( col row -- )   ur3-place ur3-oz sf! ur3-ox sf!  0 0 48 art-at ;
: ur3-on-board? ( col row -- f )   1 = if drop -1 exit then  dup 4 < swap 5 > or ;
0.004e fconstant ur3-top      \ the face of a square
0.052e fconstant ur3-thick    \ a piece
0.3e fconstant ur3-deep       \ the board: nearly as high as a square is wide
-0.302e fconstant ur3-floor   \ the table, under it
: ur3-ground ( col row -- F: y )   \ where a thing stands in that cell
   ur3-on-board? if ur3-top else ur3-floor then ;
fvariable ur3-dx   fvariable ur3-dz
: ur3-die-place ( i p -- F: x z )   \ by the side p
   on-top? if -2.25e else 2.25e then ur3-cell f*  ur3-dz sf!
   s>f 0.8e f* 3.4e f- ur3-cell f*  ur3-dz sf@ ;

( ---- The board: made again only for another board or a mirror ---- )
: ur3-block ( F: cx cz hx hz -- )   \ under the frame
   ur3-hz sf! ur3-hx sf! ur3-cz sf! ur3-cx sf!
   ur3-cx sf@  ur3-deep -0.5e f* 0.001e f-  ur3-cz sf@
   ur3-hx sf@  ur3-deep 0.5e f*  ur3-hz sf@  ur3-box ;

( ---- The sides, inlaid as on the board of the British Museum ---- )
fvariable ur3-wx0  fvariable ur3-wz0  fvariable ur3-wdx  fvariable ur3-wdz
fvariable ur3-wox  fvariable ur3-woz  fvariable ur3-out-by
: ur3-wall-point {: t h i :}   \ t units along the wall, h hundredths of its height
   ur3-wx0 sf@ ur3-wdx sf@ t s>f f* f+  ur3-wox sf@ ur3-out-by sf@ f* f+
   ur3-deep h s>f f* 100e f/ fnegate
   ur3-wz0 sf@ ur3-wdz sf@ t s>f f* f+  ur3-woz sf@ ur3-out-by sf@ f* f+
   i ur3-p! ;
: ur3-panel {: t0 t1 h0 h1 rgb :}
   rgb to ur3-tint
   t0 h0 0 ur3-wall-point  t1 h0 1 ur3-wall-point
   t1 h1 2 ur3-wall-point  t0 h1 3 ur3-wall-point
   ur3-full? if exit then  0 ur3-out 1 ur3-out 2 ur3-out  0 ur3-out 2 ur3-out 3 ur3-out ;
: ur3-inlay {: t h0 h1 h2 rgb | m :}   \ a diamond 10 units each way round t
   rgb to ur3-tint  h0 h2 + 2/ to m
   t 10 - m 0 ur3-wall-point  t h0 1 ur3-wall-point
   t 10 + m 2 ur3-wall-point  t h2 3 ur3-wall-point
   ur3-full? if exit then  0 ur3-out 1 ur3-out 2 ur3-out  0 ur3-out 2 ur3-out 3 ur3-out ;
: ur3-strips {: len | t :}   \ along the wall: two strips, an eye, and again
   6 to t
   begin t 44 + len <= while
      0.001e ur3-out-by sf!
      t t 6 + 14 86 $e8d6b0 ur3-panel
      t 8 + t 14 + 14 86 bw? if $909090 else $8a3a28 then ur3-panel
      t 16 + t 42 + 14 86 $e8d6b0 ur3-panel
      0.002e ur3-out-by sf!
      t 29 + 24 0 76 line-col ur3-inlay
      0.003e ur3-out-by sf!
      t 29 + 38 0 62 blue-col ur3-inlay
      t 44 + to t
   repeat ;
: ur3-u ( u -- F: x )   s>f 48e f/ 4e f- ur3-cell f* ;
: ur3-v ( v -- F: z )   s>f 48e f/ 1.5e f- ur3-cell f* ;
: ur3-wall {: u0 v0 u1 v1 ox oz | len :}   \ from one corner to the other, facing ox oz
   u1 u0 - abs v1 v0 - abs max to len
   u0 ur3-u ur3-wx0 sf!  v0 ur3-v ur3-wz0 sf!
   u1 u0 - s>f len s>f f/ ur3-cell f* 48e f/ ur3-wdx sf!
   v1 v0 - s>f len s>f f/ ur3-cell f* 48e f/ ur3-wdz sf!
   ox s>f ur3-wox sf!  oz s>f ur3-woz sf!
   ox s>f ur3-nx sf!  0.2e ur3-ny sf!  oz s>f ur3-nz sf!
   len ur3-strips ;
: ur3-walls {: u0 v0 u1 v1 :}   \ the four sides of a block
   u0 v1 u1 v1 0 1 ur3-wall   u0 v0 u1 v0 0 -1 ur3-wall
   u0 v0 u0 v1 -1 0 ur3-wall  u1 v0 u1 v1 1 0 ur3-wall ;
: ur3-sides ( -- )
   board-style 1 = board-style 2 = or if exit then   \ plain boards, plain sides
   bw? if
      -3 -3 195 147 ur3-walls  285 -3 387 147 ur3-walls
      189 99 291 99 0 1 ur3-wall  189 45 291 45 0 -1 ur3-wall
   else
      -7 -7 199 151 ur3-walls  281 -7 391 151 ur3-walls
      185 103 295 103 0 1 ur3-wall  185 41 295 41 0 -1 ur3-wall
   then ;
: ur3-draw-square ( col row -- )
   2dup ur3-on-board? 0= if 2drop exit then
   2dup ur3-at
   3 style@ to ur3-tint
   ur3-ox sf@ 0e ur3-oz sf@  ur3-cell 0.49e f* 0.0038e fover ur3-box
   ur3-top ur3-layer sf!  art-square ;
: ur3-board-mesh ( -- )
   $6a4a32 to ur3-tint
   0e ur3-floor 0.028e f- 0e  1.75e 0.028e 1.12e ur3-box
   3 style@ to ur3-tint
   -2e ur3-cell f*  0e  2.1e ur3-cell f*  1.6e ur3-cell f*  ur3-block
   3e ur3-cell f*  0e  1.1e ur3-cell f*  1.6e ur3-cell f*  ur3-block
   1e ur3-cell f*  0e  1.1e ur3-cell f*  0.62e ur3-cell f*  ur3-block
   ur3-sides
   \ the frame drawn in units from the top left of the board
   -4e ur3-cell f* ur3-ox sf!  -1.5e ur3-cell f* ur3-oz sf!
   -0.0009e ur3-layer sf!  0 0 48 art-frame
   3 0 do 8 0 do i j ur3-draw-square loop loop ;

( ---- The pieces, the lights and the dice ---- )
fvariable ur3-px   fvariable ur3-py   fvariable ur3-pz
create ur3-dot-x 0 , -1 , 1 , 0 , 0 ,   create ur3-dot-z 0 , 0 , 0 , -1 , 1 ,
fvariable ur3-small   1e ur3-small sf!
: ur3-part ( F: share -- F: r )   ur3-cell f*  ur3-small sf@ f* ;
: ur3-man {: p :} ( p -- ) ( F: x y z -- )   \ a disc with its five dots
   ur3-pz sf! ur3-py sf! ur3-px sf!
   p 0> if $3a2a1c else $0c0a0c then to ur3-tint
   ur3-px sf@ ur3-py sf@ ur3-pz sf@  0.37e ur3-part  ur3-thick 0.7e f*  ur3-cylinder
   p 0> if $fbf7ec else $2e2830 then to ur3-tint
   ur3-px sf@ ur3-py sf@ ur3-pz sf@  0.33e ur3-part  ur3-thick  ur3-cylinder
   p 0> if $181008 else $e8dcc0 then to ur3-tint
   5 0 do
      ur3-px sf@ ur3-dot-x i cells + @ s>f 0.16e ur3-part f* f+
      ur3-py sf@ ur3-thick f+
      ur3-pz sf@ ur3-dot-z i cells + @ s>f 0.16e ur3-part f* f+
      0.055e ur3-part  0.003e  ur3-cylinder
   loop ;
: ur3-pile {: p n col :}   \ waiting or out: small ones in rows of three
   0.42e ur3-small sf!
   n 0 ?do
      col p own-row ur3-place
      i 3 / 1- s>f 0.3e ur3-cell f* f* f+  fswap
      i 3 mod 1- s>f 0.3e ur3-cell f* f* f+  fswap
      p on-top? if -0.3e else 0.3e then ur3-cell f* f+   \ clear of the bridge
      ur3-oz sf! ur3-ox sf!
      ur3-ox sf@  ur3-floor  ur3-oz sf@  p ur3-man
   loop
   1e ur3-small sf! ;
: ur3-men {: p :}
   15 1 do
      p i at@ if
         p i place-col p i place-row ur3-place ur3-oz sf! ur3-ox sf!
         ur3-ox sf@  ur3-top  ur3-oz sf@  p ur3-man
      then
   loop
   p  p 0 at@  start-col ur3-pile   p  p 15 at@  out-col ur3-pile ;
: ur3-taken? ( col row -- f )   \ a piece stands there
   {: col row | n :}
   1 col row cell-place to n
   n 0> n 15 < and if 1 n at@ if -1 exit then then
   -1 col row cell-place to n
   n 0> n 15 < and if -1 n at@ if -1 exit then then
   0 ;
: ur3-light {: col row | k c :}
   col row target to k
   k 0= ur3-hints-off or if exit then
   col row move-rank move-colour to c
   col row ur3-at
   col row ur3-taken? k 2 = and if ur3-top ur3-thick f+ 0.006e f+ else col row ur3-ground 0.026e f+ then
   ur3-layer sf!
   k 1 = if c art-corners else 0 0 22 line-col dsc  0 0 18 c dsc then ;
: ur3-lights   3 0 do 8 0 do i j ur3-light loop loop ;
: ur3-last
   last-to 0< last-to 15 = or if exit then
   last-side last-to place-col  last-side last-to place-row  ur3-at
   ur3-top 0.024e f+ ur3-layer sf!  $ff8020 art-mark ;

\ a die: three corners on the table, one up
create ur3-die-x 0e sf, 0.866e sf, -0.866e sf, 0e sf,
create ur3-die-y 0e sf, 0e sf, 0e sf, 1.3e sf,
create ur3-die-z -1e sf, 0.5e sf, 0.5e sf, 0e sf,
fvariable ur3-dr   fvariable ur3-dcx   fvariable ur3-dcz
: ur3-die-point {: k i :}   \ the corner k into the point i
   k sfloats ur3-die-x + sf@ ur3-dr sf@ f* ur3-dcx sf@ f+
   k sfloats ur3-die-y + sf@ ur3-dr sf@ f* ur3-floor f+
   k sfloats ur3-die-z + sf@ ur3-dr sf@ f* ur3-dcz sf@ f+
   i ur3-p! ;
: ur3-tetra ( -- )   \ of the points 0 to 3
   0 2 3 ur3-tri  2 1 3 ur3-tri  1 0 3 ur3-tri  0 1 2 ur3-tri ;
: ur3-mix ( i c -- F: r )   \ 0.36 of the way from the tip (point 4) to point i
   >r r@ ur3-p@  4 r@ ur3-p@ f-  0.36e f*  4 r> ur3-p@ f+ ;
: ur3-swell {: i :}   \ the point i away from the middle of the die
   i 0 ur3-p@ ur3-dcx sf@ f- 1.07e f* ur3-dcx sf@ f+
   i 1 ur3-p@ ur3-floor f- ur3-dr sf@ 0.325e f* f- 1.07e f*
   ur3-floor f+ ur3-dr sf@ 0.325e f* f+
   i 2 ur3-p@ ur3-dcz sf@ f- 1.07e f* ur3-dcz sf@ f+  i ur3-p! ;
: ur3-tip {: k | n :}   \ the green end of the corner k, a little bigger
   k 4 ur3-die-point
   0 to n
   4 0 do
      i k <> if
         i 5 ur3-die-point
         5 0 ur3-mix  5 1 ur3-mix  5 2 ur3-mix  n ur3-p!  n 1+ to n
      then
   loop
   4 0 ur3-p@  4 1 ur3-p@  4 2 ur3-p@  3 ur3-p!
   4 0 do i ur3-swell loop
   $20b040 to ur3-tint
   k 3 = if 0 2 1 ur3-tri then
   0 1 3 ur3-tri  1 2 3 ur3-tri  2 0 3 ur3-tri
   0 3 1 ur3-tri  1 3 2 ur3-tri  2 3 0 ur3-tri ;
: ur3-die {: d p ghost up | a b :}
   d p ur3-die-place ur3-dcz sf! ur3-dcx sf!
   ur3-cell 0.36e f* ur3-dr sf!
   4 0 do i i ur3-die-point loop
   ghost if $b09868 else $a8b8e0 then to ur3-tint
   ur3-tetra
   ghost if exit then
   d 3 mod to a
   up if 3 to b else a 1+ 3 mod to b  a 2 + 3 mod to a then
   a ur3-tip  b ur3-tip ;
: ur3-ask? ( -- f )   need-roll? computer-turn? 0= and ;
: ur3-dice
   4 0 do
      i dice-owner  dice-side 0=  dice-mask i rshift 1 and  ur3-die
   loop
   ur3-ask? dice-owner side <> and if
      4 0 do i side -1 0 ur3-die loop
   then ;
: ur3-things-mesh ( -- )
   1 ur3-men  -1 ur3-men  ur3-last  ur3-lights  ur3-dice ;

: ur3-vertex r|
layout(location = 0) in vec3 place;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec3 tint;
uniform mat4 mvp;
uniform mat4 model;
out vec3 shade;
void main() {
  vec3 n = normalize(mat3(model) * normal);
  float sun = max(dot(n, normalize(vec3(0.4, 0.7, 0.6))), 0.0);
  shade = tint * min(0.55 + 0.65 * sun, 1.0);
  gl_Position = mvp * vec4(place, 1.0);
}
| ;
: ur3-program ( -- )
   ur3-vertex fragment-shader gl-program to program
   program s" mvp" gl-uniform to u-mvp
   program s" model" gl-uniform to u-model ;

( ---- The camera ---- )
: ur3-turn-y {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 0 m!  a 10 m!  fdup fnegate a 2 m!  a 8 m! ;
: ur3-turn-x {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 5 m!  a 10 m!  fdup a 6 m!  fnegate a 9 m! ;
4.3e fconstant ur3-eye
: ur3-cameras ( -- )
   gl-size {: pw ph :}
   projection pw ph m-perspective
   ur3-yaw sf@ model ur3-turn-y
   ur3-pitch sf@ view-turn ur3-turn-x
   view-move m-identity  ur3-eye fnegate view-move 14 m!
   view-move view-turn view m*
   view model seen m*
   projection seen mvp m* ;
fvariable ur3-wx   fvariable ur3-wy   fvariable ur3-wz
: ur3-clip ( i -- F: c )
   sfloats mvp +  ur3-wx sf@ dup sf@ f*  ur3-wy sf@ dup 4 sfloats + sf@ f* f+
   ur3-wz sf@ dup 8 sfloats + sf@ f* f+  12 sfloats + sf@ f+ ;
: ur3-screen ( F: x y z -- ) ( -- sx sy )   \ in the pixels of the window
   ur3-wz sf! ur3-wy sf! ur3-wx sf!
   0 ur3-clip 3 ur3-clip f/ 1e f+ 2e f/ ur3-win-w s>f f* f>s
   1 ur3-clip 3 ur3-clip f/ fnegate 1e f+ 2e f/ ur3-win-h s>f f* f>s ;
fvariable ur3-qx   fvariable ur3-qz
: ur3-screen-cell {: col row :} ( col row -- sx sy )
   col row ur3-place ur3-qz sf! ur3-qx sf!
   ur3-qx sf@  col row ur3-ground  ur3-qz sf@ ur3-screen ;
: ur3-screen-die ( i p -- sx sy )
   ur3-die-place ur3-qz sf! ur3-qx sf!  ur3-qx sf@ ur3-floor ur3-qz sf@ ur3-screen ;

( ---- Text straight on the screen ---- )
: ur3-screen-corner ( x y -- )
   s>f ur3-win-h s>f f/ 2e f* 1e f- fnegate  s>f ur3-win-w s>f f/ 2e f* 1e f-
   fswap  -0.9e ur3-layer sf@ f- ur3-corner ;
: ur3-text-box {: x y w h :}
   ur3-full? if exit then
   ur3-layer sf@ 0.00002e f+ ur3-layer sf!
   x y ur3-screen-corner  x y h + ur3-screen-corner  x w + y h + ur3-screen-corner
   x y ur3-screen-corner  x w + y h + ur3-screen-corner  x w + y ur3-screen-corner ;
' ur3-text-box is tiny-box
2 value ur3-size
: ur3-say {: x y a n :}   x y a n ur3-size tiny-type  x n ur3-size tiny-width +  y ;
: ur3-side ( p -- a n )   0> if s" WHITE" else s" BLACK" then ;
: ur3-num ( x y n -- x' y )   0 <# #s #> ur3-say ;
: ur3-status
   3 to ur3-size  $f0e070 to ur3-tint
   outcome if
      12 12 outcome 1 = if 1 else -1 then ur3-side ur3-say s"  WINS!" ur3-say 2drop exit
   then
   12 12 side ur3-side ur3-say
   stuck? if s"  CANNOT MOVE - CLICK" ur3-say
   else computer-turn? if s"  THINKS" ur3-say
   else die 0< if s"  TO ROLL" ur3-say else s"  TO MOVE" ur3-say then then then 2drop
   last-lost if
      $ff8060 to ur3-tint  12 40 last-lost ur3-side ur3-say s"  LOST THE TURN" ur3-say 2drop
   then ;
: ur3-players
   2 to ur3-size  $f4f1de to ur3-tint
   computer if 12 64 s" YOU: " ur3-say computer negate ur3-side ur3-say
   else 12 64 s" TWO PLAYERS" ur3-say then
   s"   LEVEL " ur3-say  level ur3-num
   dice-side if s"   ROLLED " ur3-say  dice-mask mask>die ur3-num then 2drop ;
: ur3-label {: col p a n | x y :}
   col p own-row ur3-screen-cell to y to x
   x n 2 tiny-width 2/ -  y p on-top? if 34 - else 24 + then  a n ur3-say 2drop ;
: ur3-labels
   $c8bca8 to ur3-tint
   start-col 1 s" IN" ur3-label   out-col 1 s" OUT" ur3-label
   start-col -1 s" IN" ur3-label  out-col -1 s" OUT" ur3-label
   ur3-ask? if
      $f0e070 to ur3-tint  0 side ur3-screen-die 30 + swap 20 - swap s" ROLL" ur3-say 2drop
   then ;
: ur3-legend
   $8890b0 to ur3-tint
   12 ur3-win-h 22 - s" SPACE ROLL  DRAG TURNS  N U F T 1-4  H  B BOARD  M MIRROR  ESC"
   ur3-say 2drop ;
: ur3-text-mesh   -0.0e ur3-layer sf!  ur3-up
   ur3-status ur3-players ur3-labels ur3-legend ;

( ---- Drawing ---- )
create ur3-night 4 sfloats allot
0.16e ur3-night sf!  0.12e ur3-night 4 + sf!  0.09e ur3-night 8 + sf!  1e ur3-night 12 + sf!
0 value ur3-board-buf   0 value ur3-board-n
0 value ur3-things-buf  0 value ur3-things-n
0 value ur3-text-buf    0 value ur3-text-n
: ur3-begin ( -- )   ur3-mesh to ur3-pen ;
: ur3-card {: old | n :} ( old -- buffer n )
   old if old gl-delete-buffer then
   ur3-pen ur3-mesh - to n  ur3-mesh n gl-buffer  n corner-size / ;
matrix ur3-flat
: ur3-draw
   ur3-cameras  ur3-night gl-clear  scene-use
   ur3-dirty-board if
      ur3-begin ur3-board-mesh ur3-board-buf ur3-card to ur3-board-n to ur3-board-buf
      0 to ur3-dirty-board
   then
   ur3-dirty if
      ur3-begin ur3-things-mesh ur3-things-buf ur3-card to ur3-things-n to ur3-things-buf
      0 to ur3-dirty
   then
   ur3-dirty-text if
      ur3-begin ur3-text-mesh ur3-text-buf ur3-card to ur3-text-n to ur3-text-buf
      0 to ur3-dirty-text
   then
   ur3-board-buf ur3-board-n corners-of
   ur3-things-buf ur3-things-n corners-of
   ur3-flat m-identity  u-mvp ur3-flat gl-matrix  u-model ur3-flat gl-matrix
   ur3-text-buf ur3-text-n corners-of ;

( ---- The game ---- )
: ur3-changed ( -- )   -1 to ur3-dirty  -1 to ur3-dirty-text  0 to ur3-due ;
: ur3-moved ( kind -- )   drop ;
' ur3-changed is changed   ' ur3-moved is moved
: ur3-roll ( -- )
   stuck? if pass-turn exit then
   computer-turn? 0= if roll-it then ;
: ur3-near? {: mx my x y :}   x mx - abs 30 <=  y my - abs 30 <= and ;
: ur3-click {: wx wy | best bd x y d col row mx my :}   \ in the pixels of the window
   gl-size {: pw ph :}   \ the window may have been resized
   wx ur3-win-w pw */ to mx   wy ur3-win-h ph */ to my
   ur3-ask? if ur3-roll exit then   \ a roll to make: a click anywhere
   4 0 do
      mx my i dice-owner ur3-screen-die ur3-near?
      mx my i side ur3-screen-die ur3-near? or if ur3-roll unloop exit then
   loop
   stuck? if pass-turn exit then
   -1 to best  2500 to bd
   3 0 do 8 0 do
      i j ur3-screen-cell to y to x
      x mx - dup *  y my - dup * +  to d
      d bd < if d to bd  j 8 * i + to best then
   loop loop
   best 0< if exit then
   best 8 mod to col  best 8 / to row
   col row click-cell ;
create ur3-was 256 allot   ur3-was 256 erase
: ur3-just ( k -- f )
   dup pressed? swap 255 and ur3-was + 2dup c@ 0= and >r c! r> ;
0 value ur3-held   0 value ur3-dragged
0 value ur3-press-x  0 value ur3-press-y  0 value ur3-last-x  0 value ur3-last-y
: ur3-mouse
   LEFT-BUTTON pressed? if
      ur3-held 0= if
         mouse-x dup to ur3-press-x to ur3-last-x
         mouse-y dup to ur3-press-y to ur3-last-y  0 to ur3-dragged  -1 to ur3-held
      then
      mouse-x ur3-press-x - abs mouse-y ur3-press-y - abs + 14 > if -1 to ur3-dragged then
      ur3-dragged if
         mouse-x ur3-last-x - s>f 0.01e f* ur3-yaw sf@ f+ ur3-yaw sf!
         mouse-y ur3-last-y - s>f 0.01e f* ur3-pitch sf@ f+ 1.5e fmin 0.3e fmax ur3-pitch sf!
         -1 to ur3-dirty-text
      then
      mouse-x to ur3-last-x  mouse-y to ur3-last-y
   else
      ur3-held ur3-dragged 0= and if ur3-press-x ur3-press-y ur3-click then
      0 to ur3-held
   then ;
: ur3-first-view ( -- )   0e ur3-yaw sf!  0.95e ur3-pitch sf!  -1 to ur3-dirty-text ;
: ur3-keys
   32 ur3-just if ur3-roll then
   [char] n ur3-just if restart then
   [char] u ur3-just if take-back then
   [char] f ur3-just if change-sides then
   [char] t ur3-just if two-players then
   5 1 do [char] 0 i + ur3-just if i to level ur3-changed then loop
   [char] h ur3-just if ur3-hints-off 0= to ur3-hints-off ur3-changed then
   [char] b ur3-just if next-style -1 to ur3-dirty-board ur3-changed then
   [char] m ur3-just if mirrored 0= to mirrored -1 to ur3-dirty-board ur3-changed then
   [char] v ur3-just if ur3-first-view then
   key-left pressed? if ur3-yaw sf@ 0.03e f- ur3-yaw sf!  -1 to ur3-dirty-text then
   key-right pressed? if ur3-yaw sf@ 0.03e f+ ur3-yaw sf!  -1 to ur3-dirty-text then
   key-up pressed? if ur3-pitch sf@ 0.02e f- 0.3e fmax ur3-pitch sf!  -1 to ur3-dirty-text then
   key-down pressed? if ur3-pitch sf@ 0.02e f+ 1.5e fmin ur3-pitch sf!  -1 to ur3-dirty-text then ;
: ur3-tick ( -- )   \ the turns that need nobody, one step at a time
   auto? 0= if 0 to ur3-due exit then
   ur3-due 0= if ms-ticks 700 + to ur3-due exit then
   ms-ticks ur3-due < if exit then
   0 to ur3-due  auto-step ;
: ur3-step
   events  ur3-mouse ur3-keys ur3-tick  ur3-draw gl-flip ;
: ur3-open ( -- )
   ur3-win-w ur3-win-h gl-screen  s" Royal Game of Ur in 3D" title
   ur3-program  ur3-first-view  restart ;
: ur-3d ( -- )
   ur3-open
   begin ur3-step key-esc pressed? quit? or until
   gl-close ;

[defined] ur-no-run [if] [else]
ms-ticks ur-seed !
ur-3d bye
[then]

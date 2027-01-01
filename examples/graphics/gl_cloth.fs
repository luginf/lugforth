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

\ A cloth falling on a ball, a cube, a cone, a pyramid or a hopper, in 3D
\ with the opengl words: OpenGL ES 3.0
\ through SDL2, or WebGL 2 in the page gl_cloth.html. The masses and
\ springs are in cloth.fs, the keys and buttons in cloth_controls.fs, as
\ for gfx_cloth.fs, which draws the same cloth with lines.
\   lugforth examples/graphics/gl_cloth.fs
\ The cloth is made again at each frame: two triangles a square, the
\ normal of each mass taken from its neighbours. The card only draws;
\ the computing stays in Forth.

opengl
include gl_scene.fs
include cloth_controls.fs

\ ---- Writing corners: place, normal, color (9 floats, as gl_scene.fs) ----
0 value pen
: f>pen ( F: r -- ) pen sf!  sfloat +to pen ;
0 value tint   ( $rrggbb of the next corners )
: tint>pen ( -- ) tint 16 rshift 255 and s>f 255e f/ f>pen
  tint 8 rshift 255 and s>f 255e f/ f>pen   tint 255 and s>f 255e f/ f>pen ;
fvariable cx   fvariable cy   fvariable cz   fvariable cnx   fvariable cny   fvariable cnz
: corner! ( -- )   ( the corner held in cx cy cz cnx cny cnz )
  cx sf@ f>pen cy sf@ f>pen cz sf@ f>pen  cnx sf@ f>pen cny sf@ f>pen cnz sf@ f>pen  tint>pen ;

\ ---- The normals of the masses ----
max-points sfarray nxs   max-points sfarray nys   max-points sfarray nzs
: clamp# ( i j -- n ) swap 0 max side 1- min  swap 0 max side 1- min  point# ;
fvariable ax   fvariable ay   fvariable az   fvariable bx   fvariable by   fvariable bz
: normal { i j }   ( i j -- )
  xs i 1+ j clamp# at sf@  xs i 1- j clamp# at sf@ f- ax sf!
  ys i 1+ j clamp# at sf@  ys i 1- j clamp# at sf@ f- ay sf!
  zs i 1+ j clamp# at sf@  zs i 1- j clamp# at sf@ f- az sf!
  xs i j 1+ clamp# at sf@  xs i j 1- clamp# at sf@ f- bx sf!
  ys i j 1+ clamp# at sf@  ys i j 1- clamp# at sf@ f- by sf!
  zs i j 1+ clamp# at sf@  zs i j 1- clamp# at sf@ f- bz sf!
  i j point# { n }
  \ b x a: the cloth flat, with i along x and j along z, gives (0, 1, 0)
  by sf@ az sf@ f*  bz sf@ ay sf@ f* f-  nxs n at sf!
  bz sf@ ax sf@ f*  bx sf@ az sf@ f* f-  nys n at sf!
  bx sf@ ay sf@ f*  by sf@ ax sf@ f* f-  nzs n at sf! ;
: normals ( -- ) side 0 do side 0 do i j normal loop loop ;

\ ---- The meshes ----
max-side 1- dup * 6 * corner-size * constant cloth-bytes
create cloth-corners cloth-bytes allot
: mass>pen ( n -- )
  >r  xs r@ at sf@ f>pen  ys r@ at sf@ f>pen  zs r@ at sf@ f>pen
  nxs r@ at sf@ f>pen  nys r@ at sf@ f>pen  nzs r> at sf@ f>pen  tint>pen ;
: square ( i j -- )   ( two triangles over the masses i j to i+1 j+1 )
  2dup + 1 and if $e46fa6 else $5fd3b0 then to tint
  2dup point# >r  2dup swap 1+ swap point# >r  2dup 1+ point# >r  swap 1+ swap 1+ point#
  r> r> r>  { d c b a }   \ a at i j, b at i+1 j, c at i j+1, d at i+1 j+1
  a mass>pen  c mass>pen  d mass>pen
  a mass>pen  d mass>pen  b mass>pen ;
: cloth-mesh ( -- bytes )
  normals  cloth-corners to pen
  side 1- 0 do side 1- 0 do i j square loop loop
  pen cloth-corners - ;

24 constant ball-rings   32 constant ball-slices
ball-rings ball-slices * 6 * corner-size * constant ball-bytes
create ball-corners ball-bytes allot
fvariable a0   fvariable a1   fvariable b0   fvariable b1
: sphere-point ( F: polar azimuth -- )
  fswap fdup fsin fswap fcos   ( az sinp cosp )
  cny sf!  fswap fsincos   ( sinp sin cos )
  frot fswap fover f* cnz sf!  f* cnx sf!
  cnx sf@ ball-radius f* cx sf!  cny sf@ ball-radius f* cy sf!  cnz sf@ ball-radius f* cz sf!
  corner! ;
: ball-mesh ( -- bytes )
  ball-corners to pen   $7a6cf0 to tint
  ball-rings 0 do ball-slices 0 do
    j s>f ball-rings s>f f/ 3.14159265e f* a0 sf!
    j 1+ s>f ball-rings s>f f/ 3.14159265e f* a1 sf!
    i s>f ball-slices s>f f/ 6.2831853e f* b0 sf!
    i 1+ s>f ball-slices s>f f/ 6.2831853e f* b1 sf!
    a0 sf@ b0 sf@ sphere-point  a1 sf@ b0 sf@ sphere-point  a1 sf@ b1 sf@ sphere-point
    a0 sf@ b0 sf@ sphere-point  a1 sf@ b1 sf@ sphere-point  a0 sf@ b1 sf@ sphere-point
  loop loop
  pen ball-corners - ;

\ the other shapes: the triangles of cloth_controls.fs, flat
400 corner-size * constant shape-bytes
create shape-corners shape-bytes allot
: shape-corner ( k -- )
  3 * dup tri@ cx sf!  dup 1+ tri@ cy sf!  2 + tri@ cz sf!  corner! ;
: gl-triangle ( -- )
  9 tri@ cnx sf!  10 tri@ cny sf!  11 tri@ cnz sf!
  0 shape-corner 1 shape-corner 2 shape-corner ;
: shape-mesh ( -- bytes )
  shape-corners to pen  shape-tint to tint  shape-triangles  pen shape-corners - ;

8 constant tiles
tiles dup * 6 * corner-size * constant floor-bytes
create floor-corners floor-bytes allot
: floor-corner ( F: x z -- ) cz sf! cx sf!  floor-y 0.004e f- cy sf!  corner! ;
: floor-mesh ( -- bytes )
  floor-corners to pen
  0e cnx sf!  1e cny sf!  0e cnz sf!
  tiles 0 do tiles 0 do
    i j + 1 and if $27304c else $2e3858 then to tint
    i s>f 0.3e f* 1.2e f- b0 sf!   j s>f 0.3e f* 1.2e f- a0 sf!
    b0 sf@ 0.3e f+ b1 sf!   a0 sf@ 0.3e f+ a1 sf!
    b0 sf@ a0 sf@ floor-corner  b0 sf@ a1 sf@ floor-corner  b1 sf@ a1 sf@ floor-corner
    b0 sf@ a0 sf@ floor-corner  b1 sf@ a1 sf@ floor-corner  b1 sf@ a0 sf@ floor-corner
  loop loop
  pen floor-corners - ;

\ ---- The legend and buttons: the squares of tiny_font.fs as triangles ----
\ Placed in a window of w x h (cloth_controls.fs), straight on the screen. Both follow the window
\ (draw), so the text keeps its size and the buttons are where the mouse clicks.
8000 corner-size * constant text-bytes
create text-corners text-bytes allot
: text-paint ( $rrggbb -- ) to tint ;
fvariable layer   \ the depth of the next box, near the eye
: screen-corner ( x y -- )
  s>f h s>f f/ 2e f* 1e f- fnegate cy sf!   s>f w s>f f/ 2e f* 1e f- cx sf!
  layer sf@ cz sf!  corner! ;
: text-box { x y bw bh }   ( x y w h -- )   ( each one a little nearer: over the last )
  pen text-corners - text-bytes 6 corner-size * - > if exit then   ( full )
  layer sf@ 0.00002e f- layer sf!
  x y screen-corner  x y bh + screen-corner  x bw + y bh + screen-corner
  x y screen-corner  x bw + y bh + screen-corner  x bw + y screen-corner ;
: text-mesh ( -- bytes )
  text-corners to pen  -0.9e layer sf!
  \ the normal toward the light of the shader: the full color
  0.4e cnx sf!  0.7e cny sf!  0.6e cnz sf!
  legend buttons
  pen text-corners - ;
' text-paint is paint   ' text-box is tiny-box

\ ---- The shaders: the light on both sides of the cloth ----
: cloth-vertex r|
layout(location = 0) in vec3 place;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec3 tint;
uniform mat4 mvp;
uniform mat4 model;
out vec3 shade;
void main() {
  vec3 n = normalize(mat3(model) * normal);
  float sun = abs(dot(n, normalize(vec3(0.4, 0.7, 0.6))));
  shade = tint * (0.3 + 0.7 * sun);
  gl_Position = mvp * vec4(place, 1.0);
}
| ;
: cloth-fragment r|
in vec3 shade;
out vec4 color;
void main() { color = vec4(shade, 1.0); }
| ;
0 value cloth-program   0 value c-mvp   0 value c-model
matrix flat
: shaders ( -- )
  cloth-vertex cloth-fragment gl-program to cloth-program
  cloth-program s" mvp" gl-uniform to c-mvp
  cloth-program s" model" gl-uniform to c-model ;

\ ---- The camera, in radians (gl_scene.fs turns by whole degrees) ----
: turn-y { a }   ( a F: radians -- )
  fsincos a m-identity
  fdup a 0 m!  a 10 m!  fdup fnegate a 2 m!  a 8 m! ;
: turn-x { a }   ( a F: radians -- )
  fsincos a m-identity
  fdup a 5 m!  a 10 m!  fdup a 6 m!  fnegate a 9 m! ;
2.7e fconstant eye
matrix shift   matrix shape-model   matrix shape-seen   matrix shape-mvp
: cameras ( -- )
  gl-size { pw ph }
  projection pw ph m-perspective
  yaw sf@ model turn-y
  pitch sf@ view-turn turn-x
  view-move m-identity  -0.12e view-move 13 m!  eye fnegate view-move 14 m!
  view-move view-turn view m*
  view model seen m*
  projection seen mvp m*
  \ the shape where it stands: moved first, then turned and seen as the rest
  shift m-identity  shape-x sf@ shift 12 m!  shape-z sf@ shift 14 m!
  model shift shape-model m*  view shape-model shape-seen m*  projection shape-seen shape-mvp m* ;

create night 4 sfloats allot
0.063e night sf!  0.094e night 4 + sf!  0.19e night 8 + sf!  1e night 12 + sf!
0 value ball-buffer   0 value ball-count   0 value floor-buffer   0 value floor-count
0 value shape-buffer   0 value shape-count
: card ( a bytes -- buffer count ) dup corner-size / >r gl-buffer r> ;
: once ( a bytes -- ) card 2dup corners-of drop gl-delete-buffer ;   ( drawn, then let go )
: draw ( -- )
  gl-size to h to w
  cameras  night gl-clear
  cloth-program gl-use  c-mvp mvp gl-matrix  c-model model gl-matrix
  floor-buffer floor-count corners-of
  c-mvp shape-mvp gl-matrix  c-model shape-model gl-matrix
  shape if shape-buffer shape-count else ball-buffer ball-count then corners-of
  c-mvp mvp gl-matrix  c-model model gl-matrix
  cloth-corners cloth-mesh once
  flat m-identity  c-mvp flat gl-matrix  c-model flat gl-matrix
  text-corners text-mesh once ;
: new-shape ( -- )   ( the triangles of the shape on the card, again )
  shape-buffer if shape-buffer gl-delete-buffer 0 to shape-buffer then
  shape if shape-corners shape-mesh card to shape-count to shape-buffer then ;
: prepare ( -- )
  shaders  ['] gl-triangle is triangle  ['] new-shape is shape-changed  new-shape
  ball-corners ball-mesh card to ball-count to ball-buffer
  floor-corners floor-mesh card to floor-count to floor-buffer ;

: demo ( -- )
  w h gl-screen  s" A cloth on a shape, in 3D" title
  prepare
  0.35e pitch sf!  0.5e yaw sf!
  6 cloth-side!  0 to frames
  begin
    events  mouse key-control turn
    compute grow draw gl-flip
  key-esc pressed? quit? or until
  gl-close ;

[defined] cloth-no-run [if] [else]
demo bye
[then]

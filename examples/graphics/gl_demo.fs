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

\ The letters ": LugForth ;", a small house made here and a house read from an
\ OBJ model, in 3D, with the opengl words:
\ OpenGL ES 3.0 through SDL2, or WebGL 2 in the page gl_demo.html.
\   lugforth examples/graphics/gl_demo.fs
\ Drag with the mouse (or the arrows) to turn, space or a click for the next
\ scene, Esc to leave. See docs/en/GL.md.

opengl
include gl_obj.fs

( ---- The meshes: 9 floats for each corner: place, normal, color ---- )
\ Places are given in hundredths. A face has four corners, seen turning left.
36 constant corner-size
: n, ( n -- ) s>f sf, ;
: h, ( n -- ) s>f 100e f/ sf, ;
: part, ( n -- ) $ff and s>f 255e f/ sf, ;
0 value tone   ( the color of the next faces, $rrggbb )
create corners 12 cells allot
: corner! ( x y z i -- ) 3 * cells corners + >r  r@ 2 cells + !  r@ cell+ !  r> ! ;
: corner@ ( i axis -- n ) swap 3 * + cells corners + @ ;
0 value nx   0 value ny   0 value nz
: edge ( i axis -- n ) tuck corner@  0 rot corner@ - ;   ( from corner 0 to corner i )
: face-normal ( -- )   ( the cross product of two edges )
  1 1 edge 2 2 edge *  1 2 edge 2 1 edge * -  to nx
  1 2 edge 2 0 edge *  1 0 edge 2 2 edge * -  to ny
  1 0 edge 2 1 edge *  1 1 edge 2 0 edge * -  to nz ;
: put-corner ( i -- )
  dup 0 corner@ h,  dup 1 corner@ h,  2 corner@ h,
  nx n,  ny n,  nz n,
  tone 16 rshift part,  tone 8 rshift part,  tone part, ;
: face ( -- )   ( two triangles over the four corners )
  face-normal
  0 put-corner  1 put-corner  2 put-corner
  0 put-corner  2 put-corner  3 put-corner ;

0 value x0   0 value y0   0 value z0   0 value x1   0 value y1   0 value z1
: bounds ( x0 y0 z0 x1 y1 z1 -- ) to z1 to y1 to x1 to z0 to y0 to x0 ;
: front   x0 y0 z1 0 corner!  x1 y0 z1 1 corner!  x1 y1 z1 2 corner!  x0 y1 z1 3 corner!  face ;
: back    x1 y0 z0 0 corner!  x0 y0 z0 1 corner!  x0 y1 z0 2 corner!  x1 y1 z0 3 corner!  face ;
: right   x1 y0 z1 0 corner!  x1 y0 z0 1 corner!  x1 y1 z0 2 corner!  x1 y1 z1 3 corner!  face ;
: left    x0 y0 z0 0 corner!  x0 y0 z1 1 corner!  x0 y1 z1 2 corner!  x0 y1 z0 3 corner!  face ;
: top     x0 y1 z1 0 corner!  x1 y1 z1 1 corner!  x1 y1 z0 2 corner!  x0 y1 z0 3 corner!  face ;
: bottom  x0 y0 z0 0 corner!  x1 y0 z0 1 corner!  x1 y0 z1 2 corner!  x0 y0 z1 3 corner!  face ;
: cuboid ( x0 y0 z0 x1 y1 z1 -- ) bounds front back right left top bottom ;

( ---- The letters: 9 rows, the last two for the tail of the g ---- )
9 constant rows
: glyph ( width "name" "9 rows" -- )
  create dup c,  rows 0 do  parse-name drop  over here swap cmove  dup allot  loop drop ;
2 glyph g-colon  .. .. ## ## .. ## ## .. ..
2 glyph g-semi   .. .. ## ## .. ## ## .# #.
5 glyph g-L   #.... #.... #.... #.... #.... #.... ##### ..... .....
4 glyph g-u   .... .... #..# #..# #..# #..# .### .... ....
4 glyph g-g   .... .... .### #..# #..# #..# .### ...# .##.
5 glyph g-F   ##### #.... #.... ####. #.... #.... #.... ..... .....
4 glyph g-o   .... .... .##. #..# #..# #..# .##. .... ....
4 glyph g-r   .... .... #.## ##.. #... #... #... .... ....
4 glyph g-t   .#.. .#.. #### .#.. .#.. .#.. ..## .... ....
4 glyph g-h   #... #... #.## ##.# #..# #..# #..# .... ....

18 constant dot-side     ( a square of a letter )
36 constant dot-depth    ( how thick the letters are )
0 value shape            ( the glyph being built )
0 value pen-column       ( where it starts, in squares )
0 value left-edge        ( of the whole text, in hundredths )
: shape-width ( -- n ) shape c@ ;
: lit? { column row }   ( column row -- f )
  column 0< column shape-width >= or if 0 exit then
  row 0< row rows >= or if 0 exit then
  shape 1+ row shape-width * + column + c@ [char] # = ;
: square3d { column row }   ( one lit square: the sides that no other square covers )
  column pen-column + dot-side * left-edge +   3 row - dot-side *   dot-depth -2 /
  column pen-column + 1+ dot-side * left-edge +   4 row - dot-side *   dot-depth 2/
  bounds
  front back
  column 1+ row lit? 0= if right then
  column 1- row lit? 0= if left then
  column row 1- lit? 0= if top then
  column row 1+ lit? 0= if bottom then ;
: letter ( glyph color -- )
  to tone  to shape
  rows 0 do shape-width 0 do i j lit? if i j square3d then loop loop
  shape-width 1+ +to pen-column ;
: blank   3 +to pen-column ;

58 constant text-columns   ( all the glyphs and the gaps )
: build-letters ( -- )
  0 to pen-column   text-columns dot-side * -2 / to left-edge
  g-colon $4aa3ff letter  blank
  g-L $ff9f1c letter  g-u $ff9f1c letter  g-g $ff9f1c letter
  g-F $f4f1de letter  g-o $f4f1de letter  g-r $f4f1de letter  g-t $f4f1de letter  g-h $f4f1de letter
  blank  g-semi $4aa3ff letter ;

( ---- The house ---- )
: walls   $e9d8a6 to tone  -200 0 -150  200 200 150 cuboid ;
: gables
  $e9d8a6 to tone
  200 200 150 0 corner!  200 200 -150 1 corner!  200 330 0 2 corner!  200 330 0 3 corner!  face
  -200 200 -150 0 corner!  -200 200 150 1 corner!  -200 330 0 2 corner!  -200 330 0 3 corner!  face ;
: roof
  $bb3e03 to tone
  -225 182 175 0 corner!  225 182 175 1 corner!  225 334 0 2 corner!  -225 334 0 3 corner!  face
  225 182 -175 0 corner!  -225 182 -175 1 corner!  -225 334 0 2 corner!  225 334 0 3 corner!  face ;
: chimney
  $9b2226 to tone  90 220 -90  140 355 -40 cuboid
  $333333 to tone  84 355 -96  146 368 -34 cuboid ;
: door
  $6f4518 to tone  -35 0 150  35 125 154 cuboid
  $ffd60a to tone  18 58 154  27 67 160 cuboid ;
: window-front { x }   ( a window of the front wall, from x on )
  $ffffff to tone  x 70 150  x 90 + 150 153 cuboid
  $5fa8d3 to tone  x 7 + 77 153  x 41 + 143 155 cuboid
                   x 49 + 77 153  x 83 + 143 155 cuboid ;
: window-side { x0w x1w }   ( a window of a side wall, between these two x )
  $ffffff to tone  x0w 70 -45  x1w 150 45 cuboid
  $5fa8d3 to tone  x0w 2 - 78 -37  x1w 2 + 142 -4 cuboid
                   x0w 2 - 78 4    x1w 2 + 142 37 cuboid ;
: ground
  $55a630 to tone  -420 -12 -340  420 -1 340 cuboid
  $c8b6a6 to tone  -40 -1 150  40 1 340 cuboid ;
: leaves { y half top-y }   ( a pyramid over a square of that half width, round 310 120 )
  310 half - y 120 half + 0 corner!  310 half + y 120 half + 1 corner!  310 top-y 120 2 corner!  310 top-y 120 3 corner!  face
  310 half + y 120 half + 0 corner!  310 half + y 120 half - 1 corner!  310 top-y 120 2 corner!  310 top-y 120 3 corner!  face
  310 half + y 120 half - 0 corner!  310 half - y 120 half - 1 corner!  310 top-y 120 2 corner!  310 top-y 120 3 corner!  face
  310 half - y 120 half - 0 corner!  310 half - y 120 half + 1 corner!  310 top-y 120 2 corner!  310 top-y 120 3 corner!  face ;
: tree
  $7f4f24 to tone  298 0 108  322 80 132 cuboid
  $2b9348 to tone  60 70 170 leaves  125 55 225 leaves ;
: build-house ( -- )
  ground walls gables roof chimney door
  -165 window-front  75 window-front
  -203 -200 window-side  200 203 window-side
  tree ;

( ---- Models of City Kit Suburban, by Kenney, CC0: see NOTICE ---- )
also internals
[defined] sourcedirname [if]   ( a file of the folder of this one )
  sourcedirname 2constant demo-folder   ( kept now: demo may be typed later )
  : beside ( a n -- a' n' )   demo-folder 2swap path-join ;
[else]   ( the web page: the files are all beside it )
  : beside ( a n -- a n ) ;
[then]
previous
: model-corners ( mtl-a mtl-n obj-a obj-n -- a bytes )
  beside gl-file  2swap beside gl-file obj-colors  obj-mesh ;
: place-model ( F: scale x z -- )   obj-dz sf!  obj-dx sf!  obj-scale sf!  0e obj-dy sf! ;

( ---- Matrices of 16 floats, column by column ---- )
: matrix ( "name" -- ) create 16 sfloats allot ;
matrix projection   matrix view-turn   matrix view-move   matrix view
matrix model   matrix seen   matrix mvp
: m! ( F: r -- ) ( a index -- ) sfloats + sf! ;
: m-zero ( a -- ) 16 sfloats 0 fill ;
: m-identity ( a -- ) dup m-zero  4 0 do dup i 5 * 1e m! loop drop ;
: m* {: a b d | col row :} ( a b d -- )   ( d is a times b; d is neither of them )
  4 0 do i to col
    4 0 do i to row
      0e  4 0 do  a i 4 * row + sfloats + sf@  b col 4 * i + sfloats + sf@  f*  f+  loop
      d col 4 * row + m!
    loop
  loop ;
: radians ( F: degrees -- radians ) 3.14159265e f* 180e f/ ;
fvariable turn-sin   fvariable turn-cos
: turn! ( degrees -- ) s>f radians fsincos turn-cos sf! turn-sin sf! ;
: m-turn-y { a } ( degrees a -- )
  turn!  a m-identity
  turn-cos sf@ a 0 m!   turn-sin sf@ fnegate a 2 m!
  turn-sin sf@ a 8 m!   turn-cos sf@ a 10 m! ;
: m-turn-x { a } ( degrees a -- )
  turn!  a m-identity
  turn-cos sf@ a 5 m!   turn-sin sf@ a 6 m!
  turn-sin sf@ fnegate a 9 m!   turn-cos sf@ a 10 m! ;
: m-move { x y z a }   ( x y z a -- )   ( in hundredths )
  a m-identity
  x s>f 100e f/ a 12 m!   y s>f 100e f/ a 13 m!   z s>f 100e f/ a 14 m! ;
fvariable focal
: m-perspective { a aw ah }   ( a w h -- )   ( 40 degrees high, from 0.5 to 100 )
  a m-zero
  20e radians fsincos fswap f/ focal sf!
  focal sf@ ah s>f f* aw s>f f/ a 0 m!
  focal sf@ a 5 m!
  -100.5e 99.5e f/ a 10 m!
  -1e a 11 m!
  -100e 99.5e f/ a 14 m! ;

( ---- Drawing ---- )
: vertex-shader r|
layout(location = 0) in vec3 place;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec3 tint;
uniform mat4 mvp;
uniform mat4 model;
out vec3 shade;
void main() {
  vec3 n = normalize(mat3(model) * normal);
  float sun = max(dot(n, normalize(vec3(0.4, 0.7, 0.6))), 0.0);
  shade = tint * (0.35 + 0.65 * sun);
  gl_Position = mvp * vec4(place, 1.0);
}
| ;
: fragment-shader r|
in vec3 shade;
out vec4 color;
void main() { color = vec4(shade, 1.0); }
| ;

create night 4 sfloats allot
0.06e night sf!  0.09e night 4 + sf!  0.19e night 8 + sf!  1e night 12 + sf!
create sky 4 sfloats allot
0.55e sky sf!  0.75e sky 4 + sf!  0.92e sky 8 + sf!  1e sky 12 + sf!

0 value program   0 value u-mvp   0 value u-model
0 value letters-buffer   0 value letters-count
0 value house-buffer     0 value house-count
0 value ground-buffer    0 value ground-count
0 value cottage-buffer   0 value cottage-count   ( the house of the model )
0 value tree-buffer      0 value tree-count
: mesh ( xt -- buffer count )   ( builds a mesh and gives it to the card )
  align here { start }  execute  here start - { bytes }
  start bytes gl-buffer  bytes corner-size / ;
: card ( a bytes -- buffer count )   dup corner-size / >r  gl-buffer  r> ;
: prepare ( -- )
  vertex-shader fragment-shader gl-program to program
  program s" mvp" gl-uniform to u-mvp
  program s" model" gl-uniform to u-model
  ['] build-letters mesh to letters-count to letters-buffer
  ['] build-house mesh to house-count to house-buffer
  ['] ground mesh to ground-count to ground-buffer
  3.8e 0e -0.2e place-model
  s" gl_house.mtl" s" gl_house.obj" model-corners card to cottage-count to cottage-buffer
  3.4e 3.3e 1.2e place-model
  s" gl_tree.mtl" s" gl_tree.obj" model-corners card to tree-count to tree-buffer ;

0 value scene          ( 0 the letters, 1 the house made here, 2 the house of the model )
3 constant scenes
0 value yaw   0 value pitch
0 value held   0 value dragged   0 value drag-x   0 value drag-y   0 value space-held
0 value clock          ( milliseconds, while nobody turns the picture )

: swing ( -- degrees )   ( the letters rock, so they stay readable )
  clock s>f 900e f/ fsin 38e f* f>s ;
: scene-default ( -- )
  0 to dragged  0 to clock
  scene if 25 to yaw  20 to pitch else 0 to yaw  12 to pitch then ;
: switch-scene ( -- )   scene 1+ scenes mod to scene  scene-default ;
0 value press-x   0 value press-y   0 value moved
: mouse-turn ( -- )   ( a drag turns, a click that does not move changes the scene )
  LEFT-BUTTON pressed? if
    held 0= if
      mouse-x dup to press-x to drag-x   mouse-y dup to press-y to drag-y
      0 to moved  -1 to held
    then
    mouse-x press-x - abs  mouse-y press-y - abs +  6 > if -1 to moved  -1 to dragged then
    moved if
      mouse-x drag-x - 2/ +to yaw   mouse-y drag-y - 2/ +to pitch
      mouse-x to drag-x  mouse-y to drag-y
    then
  else
    held moved 0= and if switch-scene then  0 to held
  then ;
: arrow-turn ( -- )
  key-left pressed? if -2 +to yaw -1 to dragged then
  key-right pressed? if 2 +to yaw -1 to dragged then
  key-up pressed? if -2 +to pitch -1 to dragged then
  key-down pressed? if 2 +to pitch -1 to dragged then ;
: animate ( -- )
  dragged if exit then
  dt 0 max 100 min +to clock
  scene if 25 clock 40 / + to yaw  else swing to yaw then ;
: control ( -- )
  key-space pressed? if
    space-held 0= if switch-scene then  -1 to space-held
  else 0 to space-held then
  mouse-turn arrow-turn animate
  pitch -80 max 80 min to pitch ;

: distance {: w h | far :} ( w h -- hundredths )   ( farther in a window narrower than 4 by 3 )
  scene if 1500 else 1300 then to far
  w 3 * h 4 * < if far h * 4 * w 3 * / else far then ;
: cameras ( -- )
  gl-size { w h }
  projection w h m-perspective
  yaw model m-turn-y
  pitch view-turn m-turn-x
  0  scene if -120 else 0 then  w h distance negate  view-move m-move
  view-move view-turn view m*
  view model seen m*
  projection seen mvp m* ;

: corners-of ( buffer count -- )   ( draws that buffer with the matrices set )
  swap gl-bind
  0 3 corner-size 0 gl-pointer
  1 3 corner-size 12 gl-pointer
  2 3 corner-size 24 gl-pointer
  0 swap gl-triangles ;
: draw ( -- )
  cameras
  scene if sky else night then gl-clear
  program gl-use
  u-mvp mvp gl-matrix   u-model model gl-matrix
  scene case
    0 of letters-buffer letters-count corners-of endof
    1 of house-buffer house-count corners-of endof
    ground-buffer ground-count corners-of
    cottage-buffer cottage-count corners-of
    tree-buffer tree-count corners-of
  endcase ;

: demo ( -- )
  800 600 gl-screen   s" Lugforth in 3D" title
  prepare   0 to scene  scene-default
  begin
    events control draw gl-flip
  key-esc pressed? quit? or until
  gl-close ;

[defined] gl-demo-no-run [if] [else]
demo bye
[then]

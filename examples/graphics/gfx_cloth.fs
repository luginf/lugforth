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

\ A cloth falling on a ball, a cube, a cone, a pyramid or a hopper, drawn
\ with lines (SDL2, or the web page gfx_cloth.html). The masses and
\ springs are in cloth.fs.
\   lugforth examples/graphics/gfx_cloth.fs
\ It starts with 6 x 6 masses and takes a finer mesh at each new fall,
\ while a frame of the cloth is computed in less than 40 ms. + and - (or
\ the buttons) choose the mesh yourself, s or "shp" the shape, space or
\ "new" drops the cloth again, a drag turns all around (every way), the
\ arrows move the shape on the floor, Esc leaves.

gfx
include cloth_controls.fs
' color is paint

fvariable yaw-sin   fvariable yaw-cos
fvariable pitch-sin   fvariable pitch-cos
2.7e fconstant eye           \ the distance from the eye to the center
create sx max-points cells allot   create sy max-points cells allot
max-points sfarray far      \ how far each mass is from the eye

: angles ( -- )
  yaw sf@ fsincos yaw-cos sf! yaw-sin sf!
  pitch sf@ fsincos pitch-cos sf! pitch-sin sf! ;
fvariable tx   fvariable ty   fvariable tz
: seen ( F: x y z -- )   ( turned, then seen from the eye: tx ty and the depth tz )
  tz sf! ty sf! tx sf!
  tx sf@ yaw-cos sf@ f*  tz sf@ yaw-sin sf@ f* f-
  tx sf@ yaw-sin sf@ f*  tz sf@ yaw-cos sf@ f* f+  tz sf!  tx sf!
  ty sf@ pitch-cos sf@ f*  tz sf@ pitch-sin sf@ f* f-
  ty sf@ pitch-sin sf@ f*  tz sf@ pitch-cos sf@ f* f+  eye fswap f-  tz sf!  ty sf! ;
: focal ( -- F: r ) h s>f 1.3e f* ;
: screen-x ( -- x ) tx sf@ focal f* tz sf@ f/ f>s w 2/ + ;
: screen-y ( -- y ) ty sf@ focal f* tz sf@ f/ f>s negate h 2/ + 40 + ;
: project ( F: x y z -- x y ) seen screen-x screen-y ;

: project-cloth ( -- )
  #points 0 do
    xs i at sf@ ys i at sf@ zs i at sf@ seen
    screen-x sx i cells + !  screen-y sy i cells + !  tz sf@ far i at sf!
  loop ;

\ ---- The floor: lines a quarter of a meter apart ----
: floor-point ( F: x z -- ) ( -- x y ) floor-y fswap project ;
fvariable across
: draw-floor ( -- )
  $2a3350 color
  9 0 do
    i s>f 0.25e f* 1e f- across sf!
    across sf@ -1e floor-point  across sf@ 1e floor-point line
    -1e across sf@ floor-point  1e across sf@ floor-point line
  loop ;

\ ---- The ball ----
0 value ball-x   0 value ball-y   0 value ball-r   fvariable ball-depth
: place-ball ( -- )
  shape-x sf@ 0e shape-z sf@ seen  screen-x to ball-x  screen-y to ball-y  tz sf@ ball-depth sf!
  ball-radius focal f* tz sf@ f/ f>s to ball-r ;
: draw-ball ( -- )
  $5a4fc8 color  ball-x ball-y ball-r disc
  $7a6cf0 color  ball-x ball-r 6 / - ball-y ball-r 6 / - ball-r 4 * 5 / disc
  $9d93ff color  ball-x ball-r 3 / - ball-y ball-r 3 / - ball-r 2/ disc ;

\ ---- The other shapes: shaded triangles, the far ones first ----
80 constant max-tris
create tri-xy max-tris 6 * cells allot     \ the corners on the screen
create tri-color max-tris cells allot
max-tris sfarray tri-far
create order max-tris cells allot
0 value #tris
fvariable p0x   fvariable p0y   fvariable p0z   fvariable depth
: corner-xy ( k -- )   ( the corner k of tri on the screen, into the triangle #tris )
  dup 3 * >r  r@ tri@ r@ 1+ tri@ r> 2 + tri@ seen  tz sf@ depth sf@ f+ depth sf!
  2* #tris 6 * + cells tri-xy +  screen-x over !  screen-y swap cell+ ! ;
: shade ( F: sun -- ) ( -- $rrggbb )   ( the tint of the shape in that light )
  fabs 0.7e f* 0.3e f+ 256e f* f>s >r  shape-tint
  dup 16 rshift 255 and r@ * 8 rshift 16 lshift
  over 8 rshift 255 and r@ * 8 rshift 8 lshift or
  swap 255 and r> * 8 rshift or ;
: keep-tri ( -- )   ( the triangle of gfx: kept if it is seen, drawn later )
  #tris max-tris = if exit then
  0e depth sf!  0 corner-xy  tx sf@ p0x sf!  ty sf@ p0y sf!  tz sf@ p0z sf!
  1 corner-xy  2 corner-xy
  9 tri@ 10 tri@ 11 tri@ seen  eye tz sf@ f- tz sf!   \ the normal, turned as the eye sees it
  closed? if
    p0x sf@ tx sf@ f* fnegate  p0y sf@ ty sf@ f* f-  p0z sf@ tz sf@ f* f+
    f0< if exit then                 \ its back is toward the eye
  then
  tx sf@ 0.4e f*  ty sf@ 0.7e f* f+  tz sf@ 0.6e f* f+  1.005e f/  shade
  tri-color #tris cells + !  depth sf@ tri-far #tris at sf!
  #tris order #tris cells + !  1 +to #tris ;
: sort-tris ( -- )   ( order: the farthest first )
  #tris 1 ?do
    i begin dup 0> while
      dup 1- cells order + @ tri-far swap at sf@  over cells order + @ tri-far swap at sf@
      f< 0= if drop 0 else dup cells order + dup cell - 2dup @ swap @ rot ! swap ! 1- then
    repeat drop
  loop ;
0 value ax   0 value ay   0 value bx   0 value by   0 value cx   0 value cy
: x-at { y xa ya xb yb }   ( y xa ya xb yb -- x )   ( on the edge from a to b, at the height y )
  yb ya = if xa exit then
  xb xa - y ya - yb ya - */ xa + ;
: fill-tri ( n -- )   ( the triangle n, with lines across )
  6 * cells tri-xy +  dup @ to ax  dup cell+ @ to ay  dup 2 cells + @ to bx
  dup 3 cells + @ to by  dup 4 cells + @ to cx  5 cells + @ to cy
  by ay < if ax bx to ax to bx  ay by to ay to by then
  cy by < if bx cx to bx to cx  by cy to by to cy then
  by ay < if ax bx to ax to bx  ay by to ay to by then
  cy h min  ay 0 max  2dup <= if 2drop exit then
  do
    i ax ay cx cy x-at
    i by < if i ax ay bx by x-at else i bx by cx cy x-at then
    2dup min >r - abs 1+ r> i rot hline
  loop ;
: draw-shape ( -- )
  shape 0= if draw-ball exit then
  shape-x sf@ at-x sf!  shape-z sf@ at-z sf!
  0 to #tris  shape-triangles  sort-tris
  #tris 0 ?do  order i cells + @  dup cells tri-color + @ color  fill-tri  loop ;

\ ---- The cloth: the lines between neighbours, behind the shape or before ----
0 value front?
: segment { a b tint }   ( a b color -- )   ( drawn now if it is on this side of the ball )
  far a at sf@ far b at sf@ f+ 2e f/ ball-depth sf@ f<  front? = if
    tint color  sx a cells + @ sy a cells + @ sx b cells + @ sy b cells + @ line
  then ;
: draw-cloth ( -- )
  side 0 do side 0 do
    i 1+ side < if
      i j point#  i 1+ j point#   i j + 1 and if $e46fa6 else $5fd3b0 then segment
    then
    j 1+ side < if
      i j point#  i j 1+ point#   i j + 1 and if $5fd3b0 else $e46fa6 then segment
    then
  loop loop ;

: draw ( -- )
  $101830 color cls
  angles place-ball project-cloth
  draw-floor
  0 to front?  draw-cloth
  draw-shape
  -1 to front?  draw-cloth
  legend buttons flip ;

: demo ( -- )
  w h screen  s" A cloth on a shape" title  ['] keep-tri is triangle
  0.35e pitch sf!  0.5e yaw sf!
  6 cloth-side!  0 to frames
  begin
    events  mouse key-control turn
    compute grow draw
    dt 16 < if 16 dt - delay then
  key-esc pressed? quit? or until
  close-screen ;

[defined] cloth-no-run [if] [else]
demo script-bye
[then]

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

\ A cloth falling on a ball, drawn with lines (SDL2, or the web page
\ gfx_cloth.html). The masses and springs are in cloth.fs.
\   lugforth examples/graphics/gfx_cloth.fs
\ It starts with 6 x 6 masses and takes a finer mesh at each new fall,
\ while a frame of the cloth is computed in less than 40 ms. + and - (or
\ the buttons) choose the mesh yourself, space or "new" drops the cloth
\ again, a drag or the arrows turn, Esc leaves.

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
  0e 0e 0e seen  screen-x to ball-x  screen-y to ball-y  tz sf@ ball-depth sf!
  ball-radius focal f* tz sf@ f/ f>s to ball-r ;
: draw-ball ( -- )
  $5a4fc8 color  ball-x ball-y ball-r disc
  $7a6cf0 color  ball-x ball-r 6 / - ball-y ball-r 6 / - ball-r 4 * 5 / disc
  $9d93ff color  ball-x ball-r 3 / - ball-y ball-r 3 / - ball-r 2/ disc ;

\ ---- The cloth: the lines between neighbours, behind the ball or before ----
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
  draw-ball
  -1 to front?  draw-cloth
  legend buttons flip ;

: demo ( -- )
  w h screen  s" A cloth on a ball" title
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

\ Copyright 2027 Luginfo10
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

\ "Bonne année 2027" (or "Happy New Year 2027") in 3D, among fir trees, while the snow falls.
\   lugforth examples/graphics/gl_newyear.fs
\ Drag with the mouse (or the arrows) to turn, space to let it rock again,
\ Esc to leave. The letters, the faces and the shader of the light are those
\ of gl_demo.fs, loaded here without its demo.

\ 0: "Bonne année 2027", -1: "Happy New Year 2027". The web page
\ gl_newyear.html defines web-english? (true with ?en in its address).
[defined] web-english? [if] web-english? [else] 0 [then]  value english

opengl
: gl-demo-no-run ;
include gl_demo.fs

( ---- The glyphs that gl_demo.fs does not have ---- )
4 glyph g-B        ###. #..# #..# ###. #..# #..# ###. .... ....
4 glyph g-n        .... .... ###. #..# #..# #..# #..# .... ....
4 glyph g-e        .... .... .##. #..# #### #... .### .... ....
4 glyph g-e-acute  ..#. .... .##. #..# #### #... .### .... ....
4 glyph g-a        .... .... .##. ...# .### #..# .### .... ....
5 glyph g-2        .###. #...# ....# ..##. .#... #.... ##### ..... .....
5 glyph g-0        .###. #...# #...# #...# #...# #...# .###. ..... .....
5 glyph g-7        ##### ....# ...#. ..#.. .#... .#... .#... ..... .....
( for the English wish; words ignore case, hence the "cap-" )
5 glyph g-cap-H    #...# #...# #...# ##### #...# #...# #...# ..... .....
5 glyph g-cap-N    #...# ##..# ##..# #.#.# #..## #..## #...# ..... .....
5 glyph g-cap-Y    #...# #...# .#.#. ..#.. ..#.. ..#.. ..#.. ..... .....
4 glyph g-p        .... .... ###. #..# #..# #..# ###. #... #...
4 glyph g-y        .... .... #..# #..# #..# #..# .### ...# .##.
5 glyph g-w        ..... ..... #...# #...# #.#.# #.#.# .#.#. ..... .....

$ffd166 constant gold
$e63946 constant red
: french-wish ( -- )   ( "Bonne année", 52 squares wide )
  52 dot-side * -2 / to left-edge
  g-B gold letter  g-o gold letter  g-n gold letter  g-n gold letter  g-e gold letter
  blank
  g-a gold letter  g-n gold letter  g-n gold letter  g-e-acute gold letter  g-e gold letter ;
: english-wish ( -- )   ( "Happy New Year", 69 squares wide )
  69 dot-side * -2 / to left-edge
  g-cap-H gold letter  g-a gold letter  g-p gold letter  g-p gold letter  g-y gold letter
  blank
  g-cap-N gold letter  g-e gold letter  g-w gold letter
  blank
  g-cap-Y gold letter  g-e gold letter  g-a gold letter  g-r gold letter ;
: build-wish ( -- )
  0 to pen-column   english if english-wish else french-wish then ;
: wish-percent ( -- n )   english if 90 else 100 then ;   ( the longer one, smaller )
: wish-title ( -- a n )
  english if s" Happy New Year 2027" else s" Bonne année 2027" then ;
: build-year ( -- )   ( "2027", 23 squares wide )
  0 to pen-column   23 dot-side * -2 / to left-edge
  g-2 red letter  g-0 red letter  g-2 red letter  g-7 red letter ;

( ---- A fir tree: a trunk, four tiers with snow on top, a star ---- )
: tri { x0 y0 z0 x1 y1 z1 x2 y2 z2 }   ( one triangle, seen turning left )
  x0 y0 z0 0 corner!  x1 y1 z1 1 corner!  x2 y2 z2 2 corner!
  face-normal  0 put-corner  1 put-corner  2 put-corner ;
: around-x ( i r -- x )   swap 36 * s>f radians fsin s>f f* f>s ;
: around-z ( i r -- z )   swap 36 * s>f radians fcos s>f f* f>s ;
: ring ( i r y -- x y z ) { i r y }   i r around-x  y  i r around-z ;
0 value low-r   0 value low-y   0 value mid-r   0 value mid-y   0 value top-y
: tier { r y apex }   ( a cone, snow along the edge of its branches )
  r to low-r   y to low-y   apex to top-y
  r 7 * 10 / to mid-r   y apex y - 3 * 10 / + to mid-y
  10 0 do
    $eef4ff to tone
    i low-r low-y ring   i 1+ low-r low-y ring   i 1+ mid-r 5 + mid-y 12 - ring   tri
    $1f6f43 to tone
    i low-r low-y ring   i 1+ mid-r 5 + mid-y 12 - ring   i mid-r mid-y ring      tri
    i 1+ mid-r 5 + mid-y 12 - ring   i 1+ mid-r mid-y ring   i mid-r mid-y ring   tri
    i mid-r mid-y ring   i 1+ mid-r mid-y ring   0 top-y 0               tri
  loop ;
: star { y s }   ( eight faces, its middle at height y )
  $ffe14d to tone
  0 y s +  0    0 y s      s y 0      tri      0 y s +  0    s y 0      0 y s negate  tri
  0 y s +  0    0 y s negate   s negate y 0    tri      0 y s +  0    s negate y 0    0 y s  tri
  0 y s -  0    s y 0      0 y s      tri      0 y s -  0    0 y s negate   s y 0  tri
  0 y s -  0    s negate y 0   0 y s negate    tri      0 y s -  0    0 y s    s negate y 0  tri ;
: build-fir ( -- )
  $6f4518 to tone  -18 0 -18  18 60 18 cuboid
  140 45 190 tier   112 115 260 tier   84 185 330 tier   56 255 395 tier
  405 24 star ;

: build-snowfield ( -- )
  $e8eef7 to tone  -1600 -40 -1100  1600 0 1100 cuboid ;

( ---- The snow: still flakes in the card, moved by their shader ---- )
: snow-vertex r|
layout(location = 0) in vec3 place;
layout(location = 1) in vec3 corner;
layout(location = 2) in vec3 fall;
uniform mat4 seen;
uniform mat4 projection;
uniform vec4 time;
out vec2 uv;
void main() {
  vec3 p = place;
  p.y = mod(place.y - time.x * fall.x, 10.0);
  p.x += sin(time.x * 0.9 + fall.y) * fall.z;
  p.z += cos(time.x * 0.7 + fall.y) * fall.z;
  vec4 eye = seen * vec4(p, 1.0);
  eye.xy += corner.xy * corner.z;
  uv = corner.xy;
  gl_Position = projection * eye;
}
| ;
: snow-fragment r|
in vec2 uv;
out vec4 color;
void main() {
  float d = dot(uv, uv);
  if (d > 1.0) discard;
  color = vec4(vec3(1.0 - 0.25 * d), 1.0);
}
| ;

0 value flake-x   0 value flake-y   0 value flake-z   0 value flake-size
0 value flake-speed   0 value flake-phase   0 value flake-sway
: flake-corner { cx cy }   ( place, corner, fall: the 9 floats of a corner )
  flake-x h,  flake-y h,  flake-z h,
  cx n,  cy n,  flake-size h,
  flake-speed h,  flake-phase h,  flake-sway h, ;
: flake ( -- )
  2400 random 1200 - to flake-x   1000 random to flake-y
  1600 random 900 - to flake-z    3 random 2 + to flake-size
  70 random 45 + to flake-speed   628 random to flake-phase
  25 random 8 + to flake-sway
  -1 -1 flake-corner  1 -1 flake-corner  1 1 flake-corner
  -1 -1 flake-corner  1 1 flake-corner  -1 1 flake-corner ;
900 constant flakes
: build-snow ( -- )   flakes 0 do flake loop ;

( ---- Placing a mesh: moved, then made larger, then the whole scene turned ---- )
matrix placed   matrix spin
0 value turned   ( the angle of the scene, in hundredths of a degree )
: m-turn-fine { a } ( hundredths a -- )   ( m-turn-y takes whole degrees: too coarse to rock )
  s>f 100e f/ radians fsincos turn-cos sf! turn-sin sf!  a m-identity
  turn-cos sf@ a 0 m!   turn-sin sf@ fnegate a 2 m!
  turn-sin sf@ a 8 m!   turn-cos sf@ a 10 m! ;
: stand { x y z percent }   ( sets model, seen and mvp; x y z in hundredths )
  x y z placed m-move
  percent s>f 100e f/  fdup placed 0 m!  fdup placed 5 m!  placed 10 m!
  turned spin m-turn-fine
  spin placed model m*
  view model seen m*
  projection seen mvp m* ;

0 value wish-buffer    0 value wish-count
0 value year-buffer    0 value year-count
0 value field-buffer   0 value field-count
0 value fir-buffer     0 value fir-count
0 value snow-buffer    0 value snow-count
0 value snow-shader    0 value u-seen   0 value u-projection   0 value u-time
create snow-time 4 sfloats allot   snow-time 4 sfloats 0 fill
0 value now            ( milliseconds, never stops: the snow falls by it )

: prepare-newyear ( -- )
  scene-program
  snow-vertex snow-fragment gl-program to snow-shader
  snow-shader s" seen" gl-uniform to u-seen
  snow-shader s" projection" gl-uniform to u-projection
  snow-shader s" time" gl-uniform to u-time
  ['] build-wish mesh to wish-count to wish-buffer
  ['] build-year mesh to year-count to year-buffer
  ['] build-snowfield mesh to field-count to field-buffer
  ['] build-fir mesh to fir-count to fir-buffer
  ['] build-snow mesh to snow-count to snow-buffer ;

: fir ( x z percent -- ) { x z percent }
  x 0 z percent stand  scene-use  fir-buffer fir-count corners-of ;
: forest ( -- )
  -590  100 110 fir    590   60 120 fir
  -380 -350  90 fir    390 -420 100 fir
  -820 -300 130 fir    850 -350 105 fir
   -60 -600  85 fir   -300  330  45 fir
   330  370  40 fir   1050   50  80 fir
 -1080  -20  75 fir ;

: framing {: w h | far :} ( w h -- hundredths )   ( farther in a narrow window )
  1500 to far
  w 3 * h 4 * < if far h * 4 * w 3 * / else far then ;
: newyear-cameras ( -- )
  gl-size { w h }
  projection w h m-perspective
  pitch view-turn m-turn-x
  0 -300  w h framing negate  view-move m-move
  view-move view-turn view m* ;

: draw-newyear ( -- )
  newyear-cameras
  night gl-clear
  0 0 0 100 stand  scene-use  field-buffer field-count corners-of
  forest
  0 560 0 wish-percent stand  scene-use  wish-buffer wish-count corners-of
  0 340 0 175 stand  scene-use  year-buffer year-count corners-of
  0 0 0 100 stand   ( the flakes turn with the scene )
  now s>f 1000e f/ snow-time sf!
  snow-shader gl-use
  u-seen seen gl-matrix   u-projection projection gl-matrix
  u-time snow-time gl-vec4
  snow-buffer snow-count corners-of ;

: rock-again ( -- )   0 to dragged  10 to pitch ;
: newyear-control ( -- )
  dt 0 max 100 min +to now
  LEFT-BUTTON pressed? if
    held if
      mouse-x drag-x - 2/ +to yaw   mouse-y drag-y - 2/ +to pitch
      mouse-x drag-x <>  mouse-y drag-y <> or if -1 to dragged then
    then
    mouse-x to drag-x  mouse-y to drag-y  -1 to held
  else 0 to held then
  arrow-turn
  key-space pressed? if rock-again then
  dragged if yaw 100 * to turned
  else now s>f 1600e f/ fsin 1600e f* f>s to turned  turned 100 / to yaw then
  pitch 0 max 45 min to pitch ;

: newyear ( -- )
  800 600 gl-screen   wish-title title
  prepare-newyear   rock-again
  begin
    events newyear-control draw-newyear gl-flip
  key-esc pressed? quit? or until
  gl-close ;

[defined] gl-newyear-no-run [if] [else]
newyear bye
[then]

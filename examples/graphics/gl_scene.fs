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

\ What gl_demo.fs and gl_viewer.fs share, over the opengl words: matrices, a
\ shader with one light, and the drawing of buffers of corners.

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

( ---- Shaders ---- )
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

( ---- Corners of 9 floats: place, normal, color ---- )
36 constant corner-size
0 value program   0 value u-mvp   0 value u-model
: scene-program ( -- )   ( after gl-screen: the program of these shaders )
  vertex-shader fragment-shader gl-program to program
  program s" mvp" gl-uniform to u-mvp
  program s" model" gl-uniform to u-model ;
: corners-of ( buffer count -- )   ( draws that buffer with the matrices set )
  swap gl-bind
  0 3 corner-size 0 gl-pointer
  1 3 corner-size 12 gl-pointer
  2 3 corner-size 24 gl-pointer
  0 swap gl-triangles ;
: scene-use ( -- )   ( the program, and the matrices mvp and model )
  program gl-use   u-mvp mvp gl-matrix   u-model model gl-matrix ;

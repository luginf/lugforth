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

\ Tests of the opengl words. They need a display with OpenGL ES 3.0, so they
\ are not part of ninja posix:
\   xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null
\ Prints PASS and the number of checks, or FAIL and the one that failed.

opengl

0 value checks
: check ( f n -- )
  swap if drop 1 +to checks else ." FAIL: check " . cr 1 terminate then ;

create back 4 sfloats allot
create ink-color 4 sfloats allot
: part! ( n a -- ) >r s>f 255e f/ r> sf! ;
: color! ( r g b addr -- ) {: a :}
  a 8 + part!   a 4 + part!   a part!   1e a 12 + sf! ;
10 20 30 back color!
200 100 50 ink-color color!

: vs r|
layout(location = 0) in vec2 pos;
uniform mat4 m;
void main() { gl_Position = m * vec4(pos, 0.0, 1.0); }
| ;
: fs r|
uniform vec4 ink;
out vec4 color;
void main() { color = ink; }
| ;

create triangle
-1e sf, -1e sf,   1e sf, -1e sf,   0e sf, 1e sf,
create identity
1e sf, 0e sf, 0e sf, 0e sf,   0e sf, 1e sf, 0e sf, 0e sf,
0e sf, 0e sf, 1e sf, 0e sf,   0e sf, 0e sf, 0e sf, 1e sf,

0 value prog
64 64 gl-screen
." GL: " gl-version type cr
gl-version drop c@ char O = 1 check
vs fs gl-program to prog
prog 0<> 2 check
prog gl-use
triangle 24 gl-buffer drop
0 2 8 0 gl-pointer
prog s" nothing" gl-uniform -1 = 3 check
events
back gl-clear
prog s" m" gl-uniform identity gl-matrix
prog s" ink" gl-uniform ink-color gl-vec4
0 3 gl-triangles
gl-error 0= 4 check
gl-size 2/ swap 2/ swap gl-pixel@ $c86432 = 5 check
1 1 gl-pixel@ $0a141e = 6 check
gl-flip
gl-close
screen-open? 0= 7 check
s" ports/posix/gl_tests.fs" gl-file nip 1000 > 8 check
." PASS " checks . cr
bye

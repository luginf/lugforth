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

\ Tests of the cloth of cloth.fs, with no window:
\   lugforth examples/graphics/cloth_tests.fs </dev/null

include cloth.fs

0 value checks
: check ( f n -- )
  swap if drop checks 1+ to checks else ." FAIL: check " . cr 1 terminate then ;

\ the springs: 2n(n-1) beside, 2(n-1)^2 on the diagonals, 2n(n-2) at two steps
: springs-of ( n -- count ) dup dup 1- * 2*  over 1- dup * 2* +  over dup 2 - * 2* +  nip ;
20 cloth-side!  #springs 20 springs-of = 1 check   #points 400 = 2 check
6 cloth-side!   #springs 6 springs-of = 3 check
max-side cloth-side!  #springs max-side springs-of = 4 check
#springs max-springs <= 5 check

( the sizes of + and - )
10 cloth-side!  bigger side 14 = 6 check  smaller smaller side 6 = 7 check
smaller side 6 = 8 check
max-side cloth-side!  bigger side max-side = 9 check

( the step is shorter for a finer mesh )
6 cloth-side!  substeps  20 cloth-side!  substeps < 10 check

( after a fall: every mass is a number, above the floor, out of the shape, and none flies off )
fvariable most   0 value sane
: nan? ( F: r -- ) ( -- f ) fdup f= 0= ;
: distance ( i -- F: r )
  >r xs r@ at sf@ fdup f*  ys r@ at sf@ fdup f* f+  zs r> at sf@ fdup f* f+ fsqrt ;
: speed ( i -- F: r )
  >r vxs r@ at sf@ fdup f*  vys r@ at sf@ fdup f* f+  vzs r> at sf@ fdup f* f+ fsqrt ;
: survey ( -- )   ( sane: no mass broke a rule; most: the fastest )
  -1 to sane  0e most sf!
  #points 0 do
    xs i at sf@ nan?  ys i at sf@ nan? or  zs i at sf@ nan? or if 0 to sane then
    ys i at sf@ floor-y 0.001e f- f< if 0 to sane then
    i shape-at sh-d sf@ -0.05e f< if 0 to sane then
    i speed most sf@ fmax most sf!
  loop ;
: fall ( frames -- ) 0 ?do cloth-frame loop ;
10 cloth-side!  20 fall  survey  sane 11 check
( a third of a second: the middle of the cloth lies on the top of the ball )
: middle ( -- n ) side 2/ side 2/ point# ;
ys middle at sf@ 0.25e f> 12 check
280 fall  survey  sane 13 check   most sf@ 5e f< 14 check
( a fall of 5 s with a finer mesh stays sane too )
20 cloth-side!  300 fall  survey  sane 15 check  most sf@ 5e f< 16 check

( the two ways to compute a step give the same cloth, but for the rounding: the words on arrays
  compute in singles, the others in doubles on a 64-bit Lugforth )
[defined] cloth-step-arrays [if]
max-points sfarray x2   max-points sfarray y2   max-points sfarray z2
fvariable gap
: keep ( -- ) xs x2 #points sfloats move  ys y2 #points sfloats move  zs z2 #points sfloats move ;
: apart ( -- F: r )   ( the largest difference of a place )
  0e gap sf!
  #points 0 do
    xs i at sf@ x2 i at sf@ f- fabs gap sf@ fmax gap sf!
    ys i at sf@ y2 i at sf@ f- fabs gap sf@ fmax gap sf!
    zs i at sf@ z2 i at sf@ f- fabs gap sf@ fmax gap sf!
  loop gap sf@ ;
: both-ways ( side frames -- F: r )
  over cloth-side!  ['] cloth-step-forth is cloth-step  dup fall  keep
  swap cloth-side!  ['] cloth-step-arrays is cloth-step  fall  apart ;
10 60 both-ways 2e-3 f< 17 check
12 30 both-ways 2e-3 f< 18 check
( the arrays alone: a larger cloth, a whole fall, stays sane )
max-side 40 > [if] 64 [else] 40 [then] cloth-side!  300 fall  survey  sane 19 check  most sf@ 5e f< 20 check

( the shapes: a point inside is below 0, one outside above )
: dist ( shape F: x y z -- F: d ) to shape sh-z sf! sh-y sf! sh-x sf! shape-dist sh-d sf@ ;
0 0e 0e 0e dist f0< 21 check   0 0e 0.5e 0e dist 0.18e f> 22 check
1 0e 0e 0e dist f0< 23 check   1 0e 0.5e 0e dist 0.22e f- fabs 1e-5 f< 24 check
2 0e -0.3e 0e dist f0< 25 check  2 0e 0.4e 0e dist f0< 0= 26 check
3 0e -0.3e 0e dist f0< 27 check  3 0.3e 0.2e 0e dist f0< 0= 28 check
4 0.265e 0.075e 0e dist f0< 29 check  4 0e 0.075e 0e dist f0< 0= 30 check
4 0e -0.3e 0e dist f0< 0= 31 check
( each shape: the two ways agree, and a fall of 5 s stays sane )
: shape-fall ( shape -- )
  to shape  20 cloth-side!  300 fall  survey  sane 32 check  most sf@ 5e f< 33 check ;
1 to shape  10 60 both-ways 2e-3 f< 34 check  1 shape-fall  ys middle at sf@ 0.25e f> 35 check
2 to shape  10 60 both-ways 2e-3 f< 36 check  2 shape-fall
3 to shape  10 60 both-ways 2e-3 f< 37 check  3 shape-fall
4 to shape  10 60 both-ways 2e-3 f< 38 check  4 shape-fall  ys middle at sf@ -0.2e f> 39 check
( a shape moved: both ways still agree; the cube 0.9 m away lets the middle fall to the floor )
1 to shape  0.25e shape-x sf!  -0.15e shape-z sf!  10 60 both-ways 2e-3 f< 40 check
0.9e shape-x sf!  0e shape-z sf!  20 cloth-side!  120 fall  survey  sane 41 check
ys middle at sf@ -0.5e f< 42 check
-2e -2e move-shape  shape-x sf@ 0.9e f+ fabs 1e-5 f<  shape-z sf@ 0.9e f+ fabs 1e-5 f< and 43 check
0e shape-x sf!  0e shape-z sf!  0 to shape
[then]

." PASS " checks . ." checks" cr
bye

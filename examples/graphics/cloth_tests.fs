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

( after a fall: every mass is a number, above the floor, out of the ball, and none flies off )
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
    i distance ball-radius 0.05e f- f< if 0 to sane then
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

." PASS " checks . ." checks" cr
bye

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

\ A cloth falling on a ball: masses tied by springs, without any drawing.
\ gfx_cloth.fs draws it with lines (SDL2, the web page gfx_cloth.html),
\ gl_cloth.fs with OpenGL ES / WebGL 2; cloth_tests.fs checks it.
\
\ The cloth is a square of side 1 (meters), n x n masses of 1 kg. Each mass
\ is tied to its 12 nearest neighbours: 4 beside it, 4 on the diagonals
\ (shear), 4 at two steps (bending). A spring pulls by its stretch (its
\ length over its rest length, less 1) and brakes the speed along it.
\ Gravity, a small drag, the ball (radius 0.3, at the origin) and a floor.
\ Semi-implicit Euler: the speed first, then the place with the new speed.
\ The step shrinks as the mesh grows (a stiffer cloth), so that it stays
\ stable: cloth-frame computes 1/60 s whatever n is.

40 constant max-side
max-side dup * constant max-points
max-points 6 * constant max-springs

: sfarray ( n "name" -- ) create sfloats allot ;
max-points sfarray xs   max-points sfarray ys   max-points sfarray zs
max-points sfarray vxs   max-points sfarray vys   max-points sfarray vzs
max-points sfarray fxs   max-points sfarray fys   max-points sfarray fzs
create spring-a max-springs cells allot
create spring-b max-springs cells allot
max-springs sfarray spring-rest

20 value side             \ masses on a side
0 value #points   0 value #springs
: sf+! ( F: r -- ) ( a -- ) dup sf@ f+ sf! ;
: at ( array i -- a ) sfloats + ;

fvariable quad            \ the rest distance between two neighbours
fvariable stiffness       \ the force of a spring stretched by its own length
fvariable damping         \ the brake along a spring, per m/s
fvariable step            \ seconds
fvariable drag            \ kept of the speed at each step
0 value substeps          \ steps of a frame of 1/60 s
1000e fconstant young
-9.8e fconstant gravity
0.3e fconstant ball-radius
-0.62e fconstant floor-y
fvariable ball-limit      \ the radius where a mass touches the ball
fvariable grip            \ kept of the speed of a mass on the ball, at each step

\ ---- The springs ----
: spring, ( a b F: rest -- )
  spring-rest #springs at sf!
  spring-b #springs cells + !  spring-a #springs cells + !
  1 +to #springs ;
: point# ( i j -- n ) side * + ;
: inside? ( i j -- f ) 0 side within swap 0 side within and ;
: tie { i j di dj }   ( i j di dj -- )   ( from i j to the mass at di dj, if there is one )
  i di + j dj + inside? if
    i j point#  i di + j dj + point#
    di di * dj dj * + s>f fsqrt quad sf@ f* spring,
  then ;
: ties ( -- )
  0 to #springs
  side 0 do side 0 do
    i j 1 0 tie   i j 0 1 tie       \ beside
    i j 1 1 tie   i j 1 -1 tie      \ diagonals
    i j 2 0 tie   i j 0 2 tie       \ two steps on
  loop loop ;

\ ---- The constants of a mesh of that side ----
: tune ( -- )
  1e side 1- s>f f/ quad sf!
  young quad sf@ f/ stiffness sf!
  stiffness sf@ fsqrt 0.5e f* damping sf!
  \ the step: stable while the step times the speed of a wave over one quad is small
  0.25e stiffness sf@ 4e f* fsqrt f/   ( the largest step )
  1e 60e f/ fswap f/ f>s 1+ to substeps
  1e 60e f/ substeps s>f f/ step sf!
  1e step sf@ f- drag sf!
  ball-radius 0.01e f+ ball-limit sf!
  1e 40e step sf@ f* f- grip sf! ;   ( so much lost per second whatever the step )

\ ---- Starting over: the cloth flat above the ball, a little off center ----
: lay { col row }   ( col row -- )   ( one mass at rest, in its first place )
  col row point# { n }
  col s>f quad sf@ f* 0.5e f- 0.04e f+  xs n at sf!
  0.6e                                 ys n at sf!
  row s>f quad sf@ f* 0.5e f- 0.03e f+ zs n at sf!
  0e vxs n at sf!  0e vys n at sf!  0e vzs n at sf! ;
: drop-cloth ( -- )
  side dup * to #points
  side 0 do side 0 do i j lay loop loop ;
: cloth-side! ( n -- )   2 max max-side min to side  tune ties drop-cloth ;

\ ---- One step ----
fvariable dx   fvariable dy   fvariable dz   fvariable len   fvariable pull
: gravity! ( -- )
  #points 0 do
    0e fxs i at sf!  gravity fys i at sf!  0e fzs i at sf!
  loop ;
: spring-force { a b }   ( a b -- )   ( the spring between the masses a and b )
  xs a at sf@ xs b at sf@ f- dx sf!
  ys a at sf@ ys b at sf@ f- dy sf!
  zs a at sf@ zs b at sf@ f- dz sf!
  dx sf@ fdup f*  dy sf@ fdup f* f+  dz sf@ fdup f* f+  fsqrt
  fdup 1e-6 f< if fdrop exit then
  len sf!
  dx sf@ len sf@ f/ dx sf!   dy sf@ len sf@ f/ dy sf!   dz sf@ len sf@ f/ dz sf!
  \ the speed of a from b, along the spring
  vxs a at sf@ vxs b at sf@ f- dx sf@ f*
  vys a at sf@ vys b at sf@ f- dy sf@ f* f+
  vzs a at sf@ vzs b at sf@ f- dz sf@ f* f+  damping sf@ f*
  len sf@ pull sf@ f/ 1e f- young f*  f+ fnegate pull sf!
  dx sf@ pull sf@ f* fdup fxs a at sf+!  fnegate fxs b at sf+!
  dy sf@ pull sf@ f* fdup fys a at sf+!  fnegate fys b at sf+!
  dz sf@ pull sf@ f* fdup fzs a at sf+!  fnegate fzs b at sf+! ;
: springs ( -- )
  #springs 0 do
    spring-rest i at sf@ pull sf!
    spring-a i cells + @  spring-b i cells + @  spring-force
  loop ;
: ball ( i -- )   ( a mass in the ball loses its speed toward the center )
  >r
  xs r@ at sf@ dx sf!  ys r@ at sf@ dy sf!  zs r@ at sf@ dz sf!
  dx sf@ fdup f*  dy sf@ fdup f* f+  dz sf@ fdup f* f+  fsqrt
  fdup ball-limit sf@ f< 0= if fdrop rdrop exit then
  len sf!
  dx sf@ len sf@ f/ dx sf!   dy sf@ len sf@ f/ dy sf!   dz sf@ len sf@ f/ dz sf!
  vxs r@ at sf@ dx sf@ f*  vys r@ at sf@ dy sf@ f* f+  vzs r@ at sf@ dz sf@ f* f+
  fdup f0< if
    pull sf!
    dx sf@ pull sf@ f* fnegate vxs r@ at sf+!
    dy sf@ pull sf@ f* fnegate vys r@ at sf+!
    dz sf@ pull sf@ f* fnegate vzs r@ at sf+!
  else fdrop then
  \ what is left slides on the ball, and rubs
  vxs r@ at sf@ grip sf@ f* vxs r@ at sf!
  vys r@ at sf@ grip sf@ f* vys r@ at sf!
  vzs r@ at sf@ grip sf@ f* vzs r> at sf! ;
: ground ( i -- )   ( the floor stops the fall and rubs )
  >r ys r@ at sf@ floor-y f< if
    floor-y ys r@ at sf!
    vys r@ at sf@ f0< if 0e vys r@ at sf! then
    vxs r@ at sf@ 0.9e f* vxs r@ at sf!   vzs r@ at sf@ 0.9e f* vzs r@ at sf!
  then rdrop ;
: advance ( -- )
  #points 0 do
    fxs i at sf@ step sf@ f* vxs i at sf@ f+ drag sf@ f* vxs i at sf!
    fys i at sf@ step sf@ f* vys i at sf@ f+ drag sf@ f* vys i at sf!
    fzs i at sf@ step sf@ f* vzs i at sf@ f+ drag sf@ f* vzs i at sf!
    i ball
    vxs i at sf@ step sf@ f* xs i at sf+!
    vys i at sf@ step sf@ f* ys i at sf+!
    vzs i at sf@ step sf@ f* zs i at sf+!
    i ground
  loop ;
: cloth-step ( -- ) gravity! springs advance ;
: cloth-frame ( -- )   ( 1/60 s of the cloth )
  substeps 0 do cloth-step loop ;

\ ---- The sizes the demos go through with + and - ----
create sides 6 , 10 , 14 , 20 , 26 , 32 , 40 ,
7 constant #sides
: side-index ( -- n )   ( the first size not smaller than the side )
  #sides 1- 0 ?do sides i cells + @ side >= if i unloop exit then loop #sides 1- ;
: bigger ( -- ) side-index 1+ #sides 1- min cells sides + @ cloth-side! ;
: smaller ( -- ) side-index 1- 0 max cells sides + @ cloth-side! ;

20 cloth-side!

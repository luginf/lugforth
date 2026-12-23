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

\ A cloth falling on a shape: masses tied by springs, without any drawing.
\ gfx_cloth.fs draws it with lines (SDL2, the web page gfx_cloth.html),
\ gl_cloth.fs with OpenGL ES / WebGL 2; cloth_tests.fs checks it.
\
\ The cloth is a square of side 1 (meters), n x n masses of 1 kg. Each mass
\ is tied to its 12 nearest neighbours: 4 beside it, 4 on the diagonals
\ (shear), 4 at two steps (bending). A spring pulls by its stretch (its
\ length over its rest length, less 1) and brakes the speed along it.
\ Gravity, a small drag, a shape and a floor. The shape is a ball (radius
\ 0.3, at the origin), a cube, a cone, a pyramid or a hopper (a funnel of
\ four sides, open at the bottom): shape, from 0 to 4. A mass that touches
\ it is pushed back to its surface, loses its speed inward and rubs.
\ Semi-implicit Euler: the speed first, then the place with the new speed.
\ The step shrinks as the mesh grows (a stiffer cloth), so that it stays
\ stable: cloth-frame computes 1/60 s whatever n is.
\
\ Two ways to compute a step, giving the same cloth: one mass and one
\ spring at a time in Forth (cloth-step-forth), or whole arrays at once
\ with the words in C vgather v+ v* vscatter+... (cloth-step-arrays, much
\ faster, used when the system has them). Up to 100 x 100 masses, 40 x 40
\ when the cells are 32 bits (the web page, whose memory is 4 MB).

cell 4 = [if] 40 [else] 100 [then] constant max-side
max-side dup * constant max-points
max-points 6 * constant max-springs

: sfarray ( n "name" -- ) create sfloats allot ;
max-points sfarray xs   max-points sfarray ys   max-points sfarray zs
max-points sfarray vxs   max-points sfarray vys   max-points sfarray vzs
max-points sfarray fxs   max-points sfarray fys   max-points sfarray fzs
create spring-a max-springs cells allot
create spring-b max-springs cells allot
max-springs sfarray spring-rest
\ work arrays of cloth-step-arrays: a value for each mass, or each spring
max-points sfarray pnx   max-points sfarray pny   max-points sfarray pnz
max-points sfarray pd    max-points sfarray ps    max-points sfarray pc
max-points sfarray pt    max-points sfarray pf
max-springs sfarray ga   max-springs sfarray gb   max-springs sfarray st
max-springs sfarray su   max-springs sfarray sdx  max-springs sfarray sdy
max-springs sfarray sdz  max-springs sfarray slen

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

\ ---- The shapes the cloth falls on ----
\ Each shape is told by its distance: sh-d, how far a mass is out of it (less
\ than 0 inside, less the margin of 1 cm), and sh-nx sh-ny sh-nz, the way out.
\ A flat side is a plane (a b c e): a x + b y + c z - e, with (a b c) of
\ length 1; a solid with flat sides is the largest of its planes. The same
\ words compute a mass (in Forth) or all of them (with the words in C): the
\ defers below take one way or the other.
0.27e fconstant cube-half
0.3e fconstant peak-y            \ the tip of the cone and of the pyramid
0.42e fconstant base-half        \ the half base of both, on the floor
0.3e fconstant hopper-top        0.45e fconstant top-half
-0.15e fconstant hopper-bottom   0.08e fconstant bottom-half
0.012e fconstant wall            \ the half thickness of the hopper
fvariable side-cos   fvariable side-sin   fvariable side-k     \ a slope of the cone or pyramid
fvariable wall-cos   fvariable wall-sin   fvariable wall-k     \ a side of the hopper, inside
: slopes ( -- )
  base-half peak-y floor-y f- f/            ( the slope of the cone )
  fdup fdup f* 1e f+ fsqrt                  ( s norm )
  1e fover f/ side-cos sf!  fover fover f/ side-sin sf!
  fswap peak-y f* fswap f/ side-k sf!
  top-half bottom-half f- hopper-top hopper-bottom f- f/
  fdup fdup f* 1e f+ fsqrt
  1e fover f/ wall-cos sf!  fover fnegate fover f/ wall-sin sf!
  fswap hopper-bottom f* bottom-half fswap f- fswap f/ wall-k sf! ;
slopes

defer plane0 ( F: a b c e -- )   \ the first plane
defer plane ( F: a b c e -- )    \ one more plane: the largest wins
defer cone-side ( -- )           \ the round side of the cone, as one more plane
defer ball-dist ( -- )           \ the ball, alone
defer shell ( F: t -- )          \ the solid made a wall: t on each side of its surface
defer margin ( -- )              \ 1 cm less: when a mass touches
0 value shape
: fclamp ( F: r lo hi -- r' ) fswap frot fmax fmin ;   ( as vclamp )
fvariable shape-x   fvariable shape-z   \ where the shape stands: moved on the floor
0e shape-x sf!   0e shape-z sf!
: move-shape ( F: dx dz -- )   ( within the floor, 0.9 m from the middle )
  shape-z sf@ f+ -0.9e 0.9e fclamp shape-z sf!
  shape-x sf@ f+ -0.9e 0.9e fclamp shape-x sf! ;
: ball-shape ( -- ) ball-dist margin ;
: cube-shape ( -- )
  1e 0e 0e cube-half plane0  -1e 0e 0e cube-half plane
  0e 1e 0e cube-half plane   0e -1e 0e cube-half plane
  0e 0e 1e cube-half plane   0e 0e -1e cube-half plane  margin ;
: cone-shape ( -- ) 0e -1e 0e floor-y fnegate plane0  cone-side margin ;
: pyramid-shape ( -- )
  0e -1e 0e floor-y fnegate plane0
  side-cos sf@ side-sin sf@ 0e side-k sf@ plane
  side-cos sf@ fnegate side-sin sf@ 0e side-k sf@ plane
  0e side-sin sf@ side-cos sf@ side-k sf@ plane
  0e side-sin sf@ side-cos sf@ fnegate side-k sf@ plane  margin ;
: hopper-shape ( -- )   ( a funnel of four sides, open at the top and at the bottom )
  wall-cos sf@ wall-sin sf@ 0e wall-k sf@ plane0
  wall-cos sf@ fnegate wall-sin sf@ 0e wall-k sf@ plane
  0e wall-sin sf@ wall-cos sf@ wall-k sf@ plane
  0e wall-sin sf@ wall-cos sf@ fnegate wall-k sf@ plane
  wall shell
  0e 1e 0e hopper-top plane  0e -1e 0e hopper-bottom fnegate plane  margin ;
create shapes ' ball-shape , ' cube-shape , ' cone-shape , ' pyramid-shape , ' hopper-shape ,
5 constant #shapes
: shape-dist ( -- ) shapes shape cells + @ execute ;
: shape-name ( -- a n )
  shape case 0 of s" ball" endof 1 of s" cube" endof 2 of s" cone" endof
             3 of s" pyramid" endof s" hopper" rot endcase ;

\ ---- The distance of one mass, in Forth ----
fvariable sh-x   fvariable sh-y   fvariable sh-z               \ the mass
fvariable sh-d   fvariable sh-nx   fvariable sh-ny   fvariable sh-nz   \ the shape so far
fvariable q-d    fvariable q-nx    fvariable q-ny    fvariable q-nz    \ one more side
fvariable na   fvariable nb   fvariable nc   fvariable ne   fvariable mk
: plane! ( F: a b c e -- ) ne sf! nc sf! nb sf! na sf! ;
: plane-value ( -- F: d )
  sh-x sf@ na sf@ f* ne sf@ fnegate f+  nb sf@ sh-y sf@ f* f+  nc sf@ sh-z sf@ f* f+ ;
: plane0-forth ( F: a b c e -- )
  plane! plane-value sh-d sf!  na sf@ sh-nx sf!  nb sf@ sh-ny sf!  nc sf@ sh-nz sf! ;
: merge-forth ( -- )   ( keeps the side q if it is farther out )
  q-d sf@ sh-d sf@ f-  fdup 1e20 f* 0e f+ 0e 1e fclamp mk sf!
  mk sf@ f* sh-d sf@ f+ sh-d sf!
  q-nx sf@ sh-nx sf@ f- mk sf@ f* sh-nx sf@ f+ sh-nx sf!
  q-ny sf@ sh-ny sf@ f- mk sf@ f* sh-ny sf@ f+ sh-ny sf!
  q-nz sf@ sh-nz sf@ f- mk sf@ f* sh-nz sf@ f+ sh-nz sf! ;
: plane-forth ( F: a b c e -- )
  plane! plane-value q-d sf!  na sf@ q-nx sf!  nb sf@ q-ny sf!  nc sf@ q-nz sf!  merge-forth ;
: cone-forth ( -- )
  sh-x sf@ sh-x sf@ f*  sh-z sf@ sh-z sf@ f* f+ fsqrt 1e-6 1e30 fclamp   ( r )
  fdup side-cos sf@ f* side-k sf@ fnegate f+  side-sin sf@ sh-y sf@ f* f+ q-d sf!
  sh-x sf@ fover f/ side-cos sf@ f* 0e f+ q-nx sf!
  side-sin sf@ q-ny sf!
  sh-z sf@ fswap f/ side-cos sf@ f* 0e f+ q-nz sf!  merge-forth ;
: ball-forth ( -- )
  sh-x sf@ sh-x sf@ f*  sh-y sf@ sh-y sf@ f* f+  sh-z sf@ sh-z sf@ f* f+
  fsqrt 1e-6 1e30 fclamp  fdup sh-d sf!
  sh-x sf@ fover f/ sh-nx sf!  sh-y sf@ fover f/ sh-ny sf!  sh-z sf@ fswap f/ sh-nz sf!
  sh-d sf@ 1e f* ball-radius fnegate f+ sh-d sf! ;
: shell-forth ( F: t -- )
  sh-d sf@ 1e20 f* 0e f+ -1e 1e fclamp mk sf!
  sh-d sf@ mk sf@ f* 1e f* fswap fnegate f+ sh-d sf!
  sh-nx sf@ mk sf@ f* sh-nx sf!  sh-ny sf@ mk sf@ f* sh-ny sf!  sh-nz sf@ mk sf@ f* sh-nz sf! ;
: margin-forth ( -- ) sh-d sf@ 1e f* -0.01e f+ sh-d sf! ;
: forth-shapes ( -- )
  ['] plane0-forth is plane0  ['] plane-forth is plane  ['] cone-forth is cone-side
  ['] ball-forth is ball-dist  ['] shell-forth is shell  ['] margin-forth is margin ;
forth-shapes
: shape-at ( i -- )   ( sh-d and the way out for the mass i )
  dup xs swap at sf@ shape-x sf@ f- sh-x sf!  dup ys swap at sf@ sh-y sf!
  zs swap at sf@ shape-z sf@ f- sh-z sf!  shape-dist ;
: contact ( i -- )   ( the mass i, if it touches: pushed out, its speed inward lost, rubbed )
  >r
  sh-d sf@ -1e20 f* 2e17 f+ 0e 1e fclamp mk sf!
  sh-d sf@ -1e30 0e fclamp
  fdup sh-nx sf@ f* -1e f* xs r@ at sf@ f+ xs r@ at sf!
  fdup sh-ny sf@ f* -1e f* ys r@ at sf@ f+ ys r@ at sf!
  sh-nz sf@ f* -1e f* zs r@ at sf@ f+ zs r@ at sf!
  vxs r@ at sf@ sh-nx sf@ f*  vys r@ at sf@ sh-ny sf@ f* f+  vzs r@ at sf@ sh-nz sf@ f* f+
  -1e30 0e fclamp mk sf@ f*
  fdup sh-nx sf@ f* -1e f* vxs r@ at sf@ f+ vxs r@ at sf!
  fdup sh-ny sf@ f* -1e f* vys r@ at sf@ f+ vys r@ at sf!
  sh-nz sf@ f* -1e f* vzs r@ at sf@ f+ vzs r@ at sf!
  mk sf@ grip sf@ 1e f- f* 1e f+
  vxs r@ at sf@ fover f* vxs r@ at sf!  vys r@ at sf@ fover f* vys r@ at sf!
  vzs r@ at sf@ f* vzs r> at sf! ;
: shape! ( n -- ) #shapes mod to shape  drop-cloth ;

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
    i shape-at i contact
    vxs i at sf@ step sf@ f* xs i at sf+!
    vys i at sf@ step sf@ f* ys i at sf+!
    vzs i at sf@ step sf@ f* zs i at sf+!
    i ground
  loop ;
: cloth-step-forth ( -- ) gravity! springs advance ;

\ ---- The same step on whole arrays ----
[defined] vscatter+ [if]
: gather-diff ( array dst -- )   ( dst: the value at the end a of each spring less the one at b )
  >r  dup spring-a ga #springs vgather  spring-b gb #springs vgather
  ga gb r> #springs v- ;
: push ( axis-array forces -- )   ( the pull st along that axis, onto both ends )
  >r  st ga #springs v*                        \ ga: the pull toward a, along the axis
  ga spring-b r@ #springs vscatter+            \ b is pulled toward a
  ga ga #springs -1e 0e vscale  ga spring-a r> #springs vscatter+ ;
: springs-arrays ( -- )
  #springs >r
  xs sdx gather-diff  ys sdy gather-diff  zs sdz gather-diff
  sdx sdx slen r@ v*  sdy sdy st r@ v*  slen st slen r@ v+
  sdz sdz st r@ v*  slen st slen r@ v+  slen slen r@ vsqrt
  slen slen r@ 1e-6 1e30 vclamp
  sdx slen sdx r@ v/  sdy slen sdy r@ v/  sdz slen sdz r@ v/   \ along the spring, length 1
  \ su: the speed of a from b, along the spring
  vxs su gather-diff  su sdx su r@ v*
  vys st gather-diff  st sdy st r@ v*  su st su r@ v+
  vzs st gather-diff  st sdz st r@ v*  su st su r@ v+
  \ st: how hard the spring pulls its ends together
  slen spring-rest st r@ v/  st st r@ young young fnegate vscale
  su su r@ damping sf@ 0e vscale  st su st r> v+
  sdx fxs push  sdy fys push  sdz fzs push ;
: mask ( a F: m k -- )   ( ps: 1 where m a + k > 0, else 0; m and k huge: no band between )
  ps #points vscale  ps ps #points 0e 1e vclamp ;
\ the distance of all the masses at once: pd and pnx pny pnz, qd and qnx qny qnz for one more side
max-points sfarray qd   max-points sfarray qnx   max-points sfarray qny   max-points sfarray qnz
max-points sfarray rx   max-points sfarray rz   \ the places from the center of the shape
: plane0-arrays ( F: a b c e -- )
  plane!  #points >r
  rx pd r@ na sf@ ne sf@ fnegate vscale  pd ys pd r@ nb sf@ vaxpy  pd rz pd r@ nc sf@ vaxpy
  pnx r@ na sf@ vfill  pny r@ nb sf@ vfill  pnz r> nc sf@ vfill ;
: merge-arrays ( -- )
  #points >r
  qd pd pt r@ v-  pt 1e20 0e mask  pt ps pt r@ v*  pd pt pd r@ v+
  qnx pnx pt r@ v-  pt ps pt r@ v*  pnx pt pnx r@ v+
  qny pny pt r@ v-  pt ps pt r@ v*  pny pt pny r@ v+
  qnz pnz pt r@ v-  pt ps pt r@ v*  pnz pt pnz r> v+ ;
: plane-arrays ( F: a b c e -- )
  plane!  #points >r
  rx qd r@ na sf@ ne sf@ fnegate vscale  qd ys qd r@ nb sf@ vaxpy  qd rz qd r@ nc sf@ vaxpy
  qnx r@ na sf@ vfill  qny r@ nb sf@ vfill  qnz r> nc sf@ vfill  merge-arrays ;
: cone-arrays ( -- )
  #points >r
  rx rx pt r@ v*  rz rz pc r@ v*  pt pc pt r@ v+  pt pt r@ vsqrt  pt pt r@ 1e-6 1e30 vclamp
  pt qd r@ side-cos sf@ side-k sf@ fnegate vscale  qd ys qd r@ side-sin sf@ vaxpy
  rx pt qnx r@ v/  qnx qnx r@ side-cos sf@ 0e vscale
  qny r@ side-sin sf@ vfill
  rz pt qnz r@ v/  qnz qnz r> side-cos sf@ 0e vscale  merge-arrays ;
: ball-arrays ( -- )
  #points >r
  rx rx pd r@ v*  ys ys pt r@ v*  pd pt pd r@ v+  rz rz pt r@ v*  pd pt pd r@ v+
  pd pd r@ vsqrt  pd pd r@ 1e-6 1e30 vclamp
  rx pd pnx r@ v/  ys pd pny r@ v/  rz pd pnz r@ v/
  pd pd r> 1e ball-radius fnegate vscale ;
: shell-arrays ( F: t -- )
  #points >r
  pd ps r@ 1e20 0e vscale  ps ps r@ -1e 1e vclamp
  pd ps pd r@ v*  pd pd r@ 1e fswap fnegate vscale
  pnx ps pnx r@ v*  pny ps pny r@ v*  pnz ps pnz r> v* ;
: margin-arrays ( -- ) pd pd #points 1e -0.01e vscale ;
: arrays-shapes ( -- )
  ['] plane0-arrays is plane0  ['] plane-arrays is plane  ['] cone-arrays is cone-side
  ['] ball-arrays is ball-dist  ['] shell-arrays is shell  ['] margin-arrays is margin ;
: contact-arrays ( -- )   ( as contact, for all the masses )
  #points >r
  pd -1e20 2e17 mask                           \ ps: 1 where the mass touches, or 2 mm off
  pd pc r@ -1e30 0e vclamp
  pc pnx pt r@ v*  xs pt xs r@ -1e vaxpy
  pc pny pt r@ v*  ys pt ys r@ -1e vaxpy
  pc pnz pt r@ v*  zs pt zs r@ -1e vaxpy
  vxs pnx pc r@ v*  vys pny pt r@ v*  pc pt pc r@ v+  vzs pnz pt r@ v*  pc pt pc r@ v+
  pc pc r@ -1e30 0e vclamp  pc ps pc r@ v*     \ pc: the speed inward, where it touches
  pc pnx pt r@ v*  vxs pt vxs r@ -1e vaxpy
  pc pny pt r@ v*  vys pt vys r@ -1e vaxpy
  pc pnz pt r@ v*  vzs pt vzs r@ -1e vaxpy
  ps pf r@ grip sf@ 1e f- 1e vscale            \ pf: grip where it touches, 1 elsewhere
  vxs pf vxs r@ v*  vys pf vys r@ v*  vzs pf vzs r> v* ;
: advance-arrays ( -- )
  #points >r
  vxs fxs vxs r@ step sf@ vaxpy  vys fys vys r@ step sf@ vaxpy  vzs fzs vzs r@ step sf@ vaxpy
  vxs vxs r@ drag sf@ 0e vscale  vys vys r@ drag sf@ 0e vscale  vzs vzs r@ drag sf@ 0e vscale
  xs rx r@ 1e shape-x sf@ fnegate vscale  zs rz r@ 1e shape-z sf@ fnegate vscale
  shape-dist contact-arrays
  xs vxs xs r@ step sf@ vaxpy  ys vys ys r@ step sf@ vaxpy  zs vzs zs r@ step sf@ vaxpy
  \ the floor
  ys -1e20 floor-y 1e20 f* mask
  ys ys r@ floor-y 1e30 vclamp
  vys pc r@ -1e30 0e vclamp  pc ps pc r@ v*  vys pc vys r@ v-
  ps pf r@ -0.1e 1e vscale  vxs pf vxs r@ v*  vzs pf vzs r> v* ;
: gravity-arrays ( -- )
  fxs #points 0e vfill  fys #points gravity vfill  fzs #points 0e vfill ;
: cloth-step-arrays ( -- ) arrays-shapes gravity-arrays springs-arrays advance-arrays forth-shapes ;
' cloth-step-arrays
[else]
' cloth-step-forth
[then]
defer cloth-step   is cloth-step   \ the arrays when there are their words
: cloth-frame ( -- )   ( 1/60 s of the cloth )
  substeps 0 do cloth-step loop ;

\ ---- The sizes the demos go through with + and - ----
create sides 6 , 10 , 14 , 20 , 26 , 32 , 40 , 50 , 64 , 80 , 100 ,
max-side 40 = [if] 7 [else] 11 [then] constant #sides   \ those not over max-side
: side-index ( -- n )   ( the first size not smaller than the side )
  #sides 1- 0 ?do sides i cells + @ side >= if i unloop exit then loop #sides 1- ;
: bigger ( -- ) side-index 1+ #sides 1- min cells sides + @ cloth-side! ;
: smaller ( -- ) side-index 1- 0 max cells sides + @ cloth-side! ;

20 cloth-side!

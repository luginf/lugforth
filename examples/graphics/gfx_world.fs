#! /usr/bin/env lugforth

\ An endless 3D wireframe world to explore in an SDL2 window: rolling hills drawn as a grid,
\ with trees and low comb plants growing on them. The world has no edge: the height of the
\ ground and the plants of each square are computed from the square's coordinates (a hash),
\ so what you leave behind is forgotten and what you reach is grown on the way.
\ Derived from gfx_plants.fs (the same plants, on a flat grid, seen from outside).
\ Idea: Jimmy Söderman. This code is new, written for Lugforth.
\   mouse          drag with the left button to look around (grab the world), wheel to zoom,
\                  right button held to walk forward
\   w s / up down  walk forward / back        a d  step left / right
\   left / right   turn                       space  run
\   i              invert the camera sense of the mouse (look like a head, the default <-> grab the world)
\   esc            quits (or close the window)
\ Needs libSDL2.

gfx

800 value w   600 value h

\ ---- a small random generator (the same plants for the same seed) ----
variable seed   12345 seed !
: rnd ( n -- 0..n-1 )   seed @ 1103515245 * 12345 + $7fffffff and dup seed !  16 rshift swap mod ;
: frnd ( f: -- r )   1000 rnd s>f 1000e f/ ;                       \ 0 ... 1
: fsym ( f: a -- r )   frnd 2e f* 1e f- f* ;                        \ -a ... a

3.14159265e fconstant pi

\ ---- the segments of the plant being grown: two ends, a colour, a width ----
\ They go to the arrays cur-f (6 floats each), cur-c, cur-t, set for a slot of the cache.
0 value cur-f   0 value cur-c   0 value cur-t   0 value cur-n   0 value curmax
1 value segthick

: seg! ( col -- ) ( f: x1 y1 z1 x2 y2 z2 -- )
  cur-n curmax >= if drop 6 0 do fdrop loop exit then
  cur-c cur-n cells + !   segthick cur-t cur-n cells + !
  cur-f cur-n 6 * floats +  >r
  r@ 5 floats + f!  r@ 4 floats + f!  r@ 3 floats + f!
  r@ 2 floats + f!  r@ 1 floats + f!  r> f!
  1 +to cur-n ;

\ a colour between two: t = 0 gives c1, t = 255 gives c2
: chan ( c1 c2 t sh -- v )   { c1 c2 t sh }
  c1 sh rshift 255 and   c2 sh rshift 255 and  over - t * 255 / + ;
: mix ( c1 c2 t -- c )   { c1 c2 t }
  c1 c2 t 16 chan 16 lshift   c1 c2 t 8 chan 8 lshift or   c1 c2 t 0 chan or ;

\ ---- a growing tree: an explicit stack of branches ----
create ws 80 7 * floats allot
0 value wn

: wpush ( depth -- ) ( f: x y z a b l -- )
  wn 7 * floats ws +  >r
  r@ 5 floats + f!  r@ 4 floats + f!  r@ 3 floats + f!
  r@ 2 floats + f!  r@ 1 floats + f!  r@ f!
  s>f r> 6 floats + f!   1 +to wn ;
: wpop ( -- depth ) ( f: -- x y z a b l )
  -1 +to wn   wn 7 * floats ws +  >r
  r@ f@  r@ 1 floats + f@  r@ 2 floats + f@  r@ 3 floats + f@  r@ 4 floats + f@  r@ 5 floats + f@
  r> 6 floats + f@ f>s ;

fvariable cx  fvariable cy  fvariable cz  fvariable ca  fvariable cb  fvariable cl
fvariable ex  fvariable ey  fvariable ez
0 value cdepth   0 value tdepth   0 value kids   0 value trunk   0 value tip
fvariable spread   fvariable ratio

: clamp-pitch ( f: b -- b' )   1.45e fmin  -0.2e fmax ;

\ one more branch: the end point, the segment, the children
: grow-one ( -- )
  wpop to cdepth  cl f! cb f! ca f! cz f! cy f! cx f!
  cb f@ fcos cl f@ f*  ( horizontal run )  fdup ca f@ fcos f* cx f@ f+ ex f!  ca f@ fsin f* cz f@ f+ ez f!
  cb f@ fsin cl f@ f* cy f@ f+ ey f!
  cx f@ cy f@ cz f@ ex f@ ey f@ ez f@
  cdepth tdepth = if 5 else cdepth tdepth 1- = if 3 else cdepth tdepth 2 - = if 2 else 1 then then then to segthick
  trunk tip tdepth cdepth - 255 * tdepth / mix seg!
  cdepth 0 > if
    kids 0 do
      ex f@ ey f@ ez f@
      ca f@ spread f@ 1.6e f* fsym f+                        \ new yaw
      cb f@ 0.8e f+ 2e f/ spread f@ fsym f+ clamp-pitch      \ new pitch, pulled toward 0.4 rad
      cl f@ ratio f@ f* 0.85e frnd 0.3e f* f+ f*             \ new length
      cdepth tdepth = if 0.55e else 1e then f*               \ the crown is shorter than the trunk
      cdepth 1- wpush
    loop
  then ;

fvariable fh

\ a tree at x z: the first branch goes straight up
: tree ( x z depth kids c1 c2 -- ) ( f: height spread ratio -- )
  to tip to trunk  to kids  to tdepth
  ratio f! spread f! fh f!
  >r s>f  0e r> s>f  0e pi 2e f/  fh f@ tdepth wpush   \ the first branch goes up
  begin wn 0> while grow-one repeat ;

\ ---- a fern: arched fronds with pairs of leaflets ----
18 constant FSTEPS
fvariable fa  fvariable fx  fvariable fy  fvariable fz  fvariable fb  fvariable fstep
fvariable gx  fvariable gz  fvariable ll  fvariable fang
0 value fcol

: leaflets ( i -- )                  \ a leaflet on each side of the stem, from (fx fy fz)
  FSTEPS swap - s>f fstep f@ f* 0.5e f* fstep f@ f+ ll f!    \ shorter toward the tip
  2 0 do
    i 2* 1- s>f 1.4e f* fa f@ f+ fang f!   \ almost square to the stem
    fx f@ fy f@ fz f@
    fang f@ fcos ll f@ f* fx f@ f+
    fy f@ ll f@ 0.12e f* f-
    fang f@ fsin ll f@ f* fz f@ f+
    fcol seg!
  loop ;

: frond ( f: yaw len -- )
  1 to segthick
  FSTEPS s>f f/ fstep f!  fa f!  0.35e fb f!
  FSTEPS 0 do
    trunk tip i 255 * FSTEPS / mix to fcol
    fx f@ fy f@ fz f@
    fb f@ fcos fstep f@ f*  fdup fa f@ fcos f* fx f@ f+ fx f!  fa f@ fsin f* fz f@ f+ fz f!
    fb f@ fsin fstep f@ f* fy f@ f+ fy f!
    fx f@ fy f@ fz f@  fcol seg!
    fb f@ 0.015e f- fb f!
    i 1 and 0= if i leaflets then   \ spaced ticks
  loop ;

: fern ( x z c1 c2 -- )
  to tip to trunk
  s>f gz f!  s>f gx f!
  4 0 do
    gx f@ fx f!  0e fy f!  gz f@ fz f!
    i s>f pi f* 2e f/  0.5e fsym f+
    55e frnd 25e f* f+
    frond
  loop ;

\ ---- hash and smooth value noise: the world, from coordinates only ----
: hash ( x z -- u )
  668265263 * swap 374761393 * + $ffffffff and
  dup 13 rshift xor  1274126177 * $ffffffff and  dup 16 rshift xor $ffffff and ;

: lat ( ix iz -- ) ( f: -- v )   hash 2001 mod 1000 - s>f 1000e f/ ;     \ -1 ... 1
: smooth ( f: t -- s )   fdup fdup f* fswap 2e f* 3e fswap f- f* ;
fvariable lt
: lerp ( f: a b t -- r )   lt f!  fover f-  lt f@ f*  f+ ;

fvariable nx  fvariable nz  fvariable sx  fvariable sz
0 value ix   0 value iz
: vnoise ( f: x z -- n )
  nz f! nx f!
  nx f@ floor f>s to ix   nz f@ floor f>s to iz
  nx f@ ix s>f f- smooth sx f!   nz f@ iz s>f f- smooth sz f!
  ix iz lat       ix 1+ iz lat       sx f@ lerp
  ix iz 1+ lat    ix 1+ iz 1+ lat    sx f@ lerp
  sz f@ lerp ;

fvariable hx  fvariable hz
: ground ( f: x z -- h )                    \ the height of the ground
  hz f! hx f!
  hx f@ 480e f/ hz f@ 480e f/ vnoise 80e f*
  hx f@ 160e f/ 11e f+ hz f@ 160e f/ 7e f- vnoise 26e f* f+
  hx f@ 52e f/ hz f@ 52e f/ 3e f+ vnoise 7e f* f+ ;

\ ---- the camera: a walker on the ground ----
fvariable camx  fvariable camy  fvariable camz
fvariable yawd  fvariable pitd  fvariable focal
fvariable cyc  fvariable cys  fvariable cpc  fvariable cps
fvariable px  fvariable py  fvariable pz  fvariable qx  fvariable qy  fvariable qz
520e focal f!

: deg>rad ( f: d -- r )   pi f* 180e f/ ;
: camera ( -- )
  yawd f@ deg>rad fdup fcos cyc f!  fsin cys f!
  pitd f@ deg>rad fdup fcos cpc f!  fsin cps f! ;

\ a point relative to the eye -> its place on the screen, and its depth (0: behind the eye)
: proj ( f: dx dy dz -- ) ( -- sx sy z )
  pz f! py f! px f!
  px f@ cyc f@ f* pz f@ cys f@ f* f-  qx f!
  px f@ cys f@ f* pz f@ cyc f@ f* f+  qz f!
  py f@ cpc f@ f* qz f@ cps f@ f* f-  qy f!
  py f@ cps f@ f* qz f@ cpc f@ f* f+  qz f!
  qz f@ 8e f> if
    qx f@ focal f@ f* qz f@ f/ f>s w 2/ +
    qy f@ focal f@ f* qz f@ f/ f>s negate h 2/ +
    qz f@ f>s 1 max
  else 0 0 0 then ;

1 value lthick
: seg3 ( x1 y1 z1 x2 y2 z2 -- )   { x1 y1 z1 x2 y2 z2 }
  z1 0= z2 0= or if exit then
  x1 abs 4000 > x2 abs 4000 > or y1 abs 4000 > or y2 abs 4000 > or if exit then
  lthick 0 do
    x1 i + lthick 2/ -  y1  x2 i + lthick 2/ -  y2  line
    lthick 3 >= if x1 y1 i + lthick 2/ -  x2 y2 i + lthick 2/ -  line then
  loop ;

\ ---- the ground: a net of lines through the heights, fading with the distance ----
32 constant G   12 constant RAD   25 constant NV        \ the net is NV x NV points, G apart
create hts NV NV * floats allot
create vsx NV NV * cells allot
create vsy NV NV * cells allot
create vz  NV NV * cells allot
create pal16 16 cells allot
$06061e constant BG
$20b8f0 constant NETCOL
: init-pal ( -- )   16 0 do NETCOL BG i 255 * 15 / mix  pal16 i cells + ! loop ;
init-pal
-1000000 value c0x   -1000000 value c0z                    \ the square at the corner of the net
0 value vi

: fill-heights ( -- )
  NV 0 do NV 0 do
    c0x i + G * s>f  c0z j + G * s>f  ground
    j NV * i + floats hts + f!
  loop loop ;

: project-net ( -- )
  NV 0 do NV 0 do
    j NV * i + to vi
    c0x i + G * s>f camx f@ f-
    vi floats hts + f@ camy f@ f-
    c0z j + G * s>f camz f@ f-
    proj  vi cells vz + !  vi cells vsy + !  vi cells vsx + ! 
  loop loop ;

: net-line ( a b -- )   { a b }
  a cells vz + @ { za }   b cells vz + @ { zb }
  za 0= zb 0= or if exit then
  a cells vsx + @ abs 4000 > a cells vsy + @ abs 4000 > or if exit then
  b cells vsx + @ abs 4000 > b cells vsy + @ abs 4000 > or if exit then
  za 15 * RAD G * / 15 min  cells pal16 + @ color
  a cells vsx + @  a cells vsy + @  b cells vsx + @  b cells vsy + @  line ;

: draw-net ( -- )
  camx f@ G s>f f/ floor f>s RAD -   camz f@ G s>f f/ floor f>s RAD -
  { nx0 nz0 }
  nx0 c0x <> nz0 c0z <> or if nx0 to c0x  nz0 to c0z  fill-heights then
  project-net
  NV 0 do NV 0 do
    j NV * i + to vi
    i NV 1- < if vi vi 1+ net-line then
    j NV 1- < if vi vi NV + net-line then
  loop loop ;

\ ---- the plants: grown when their square comes near, forgotten when it is far ----
100 constant PC   3 constant PR                           \ a plant square, and how far we see
64 constant NSLOT   400 constant CAP
create sfloat NSLOT CAP * 6 * floats allot
create scolr NSLOT CAP * cells allot
create sthk NSLOT CAP * cells allot
create skey NSLOT cells allot   skey NSLOT cells 255 fill
create sstamp NSLOT cells allot   sstamp NSLOT cells 0 fill
create sn NSLOT cells allot
0 value frame#   0 value budget

: slot-find ( key -- slot | -1 )
  -1 swap
  NSLOT 0 do dup i cells skey + @ = if nip i swap leave then loop drop ;
: slot-victim ( -- slot )
  0 { best }  sstamp @ { low }
  NSLOT 0 do i cells sstamp + @ low < if i to best  i cells sstamp + @ to low then loop
  best ;

: make-plant ( kind -- )
  case
    0 of 0 0 5 3 $f0ffff $20e0e0  58e 0.75e 0.82e tree endof
    1 of 0 0 6 2 $ff9080 $ffd0e0  50e 0.85e 0.78e tree endof
    2 of 0 0 5 3 $ffa020 $20ffb0  64e 0.6e 0.8e tree endof
    0 0 $e0ffff $20d0e0 fern
  endcase ;

: grow-slot ( slot hv -- )
  seed !
  dup CAP * 6 * floats sfloat + to cur-f
  dup CAP * cells scolr + to cur-c
  dup CAP * cells sthk + to cur-t
  0 to cur-n   CAP to curmax   1 to segthick
  seed @ 12 rshift 10 mod
  dup 3 < if drop 0 else dup 5 < if drop 1 else 5 = if 2 else 3 then then then
  make-plant
  cur-n swap cells sn + ! ;

fvariable rbx  fvariable rby  fvariable rbz
: plant-seg ( addr -- )
  >r
  r@ f@ rbx f@ f+  r@ 1 floats + f@ rby f@ f+  r@ 2 floats + f@ rbz f@ f+  proj
  r@ 3 floats + f@ rbx f@ f+  r@ 4 floats + f@ rby f@ f+  r> 5 floats + f@ rbz f@ f+  proj
  seg3 ;

0 value dslot   0 value dlvl
: draw-slot ( slot lvl -- )
  to dlvl to dslot
  dslot cells sn + @ 0 ?do
    dslot CAP * i + cells scolr + @
    dlvl if BG dlvl 70 * mix then color
    dslot CAP * i + cells sthk + @ to lthick
    dslot CAP * i + 6 * floats sfloat + plant-seg
  loop 1 to lthick ;

0 value pbx   0 value pbz   0 value cell-hv
fvariable ddx  fvariable ddz
: cell-at ( cx cz -- )
  { cx cz }
  cx cz hash to cell-hv
  cell-hv 100 mod 45 >= if exit then
  cx PC * 10 + cell-hv 8 rshift 80 mod + to pbx
  cz PC * 10 + cell-hv 14 rshift 80 mod + to pbz
  pbx s>f camx f@ f- ddx f!   pbz s>f camz f@ f- ddz f!
  ddx f@ fdup f* ddz f@ fdup f* f+ fsqrt f>s { dist }
  dist PR 100 * 20 + > if exit then
  cx 1000003 * cz + { key }
  key slot-find { slot }
  slot 0< if
    budget if exit then
    1 to budget
    slot-victim to slot
    key slot cells skey + !
    slot cell-hv grow-slot
  then
  frame# slot cells sstamp + !
  pbx s>f camx f@ f-  rbx f!
  pbz s>f camz f@ f-  rbz f!
  pbx s>f pbz s>f ground fdup camy f@ f- rby f!  fdrop
  slot  dist 170 < if 0 else dist 215 < if 1 else dist 255 < if 2 else 3 then then then  draw-slot ;

: draw-plants ( -- )
  1 +to frame#   0 to budget
  camx f@ PC s>f f/ floor f>s { pcx }   camz f@ PC s>f f/ floor f>s { pcz }
  PR 2* 1+ 0 do PR 2* 1+ 0 do
    pcx i + PR -   pcz j + PR -   cell-at
  loop loop ;

\ ---- walking, looking ----
0 value dragging   0 value last-mx   0 value last-my
-1 value mouse-sign   0 value was-i          \ -1: look like a head (default), 1: grab the world
: look ( -- )                              \ grab the world and drag it
  LEFT-BUTTON pressed? if
    dragging if
      mouse-x last-mx - mouse-sign * s>f 0.3e f* fnegate  yawd f@ f+ yawd f!
      mouse-y last-my - mouse-sign * s>f 0.25e f*         pitd f@ f+ 80e fmin -80e fmax pitd f!
    then
    mouse-x to last-mx  mouse-y to last-my  -1 to dragging
  else 0 to dragging then
  [char] i pressed? dup was-i 0= and if mouse-sign negate to mouse-sign then to was-i
  wheel if focal f@ wheel s>f 40e f* f+ 250e fmax 1400e fmin focal f! then ;

fvariable fwd  fvariable side  fvariable stp
: walk ( -- )
  dt 1 max 80 min s>f 0.12e f*
  key-space pressed? if 2.5e f* then
  stp f!
  0e fwd f!  0e side f!
  [char] w pressed? key-up pressed? or if stp f@ fwd f! then
  [char] s pressed? key-down pressed? or if stp f@ fnegate fwd f! then
  [char] d pressed? if stp f@ side f! then
  [char] a pressed? if stp f@ fnegate side f! then
  RIGHT-BUTTON pressed? if stp f@ fwd f! then
  key-left pressed? if yawd f@ 2e f- yawd f! then
  key-right pressed? if yawd f@ 2e f+ yawd f! then
  yawd f@ deg>rad fdup fsin fwd f@ f* camx f@ f+ camx f!  fdup fcos fwd f@ f* camz f@ f+ camz f!
  fdup fcos side f@ f* camx f@ f+ camx f!  fsin side f@ f* fnegate camz f@ f+ camz f!
  camx f@ camz f@ ground 34e f+  camy f@ f-  0.3e f*  camy f@ f+ camy f! ;

: draw-all ( -- )
  BG color cls
  camera draw-net draw-plants flip ;

: step ( -- )
  events
  key-esc pressed? if quit! then
  look walk draw-all
  dt 16 < if 16 dt - delay then ;

: run ( -- ) begin step quit? until close-screen ;

0e camx f!  0e camz f!  0e yawd f!  -4e pitd f!
camx f@ camz f@ ground 34e f+ camy f!
w h screen
s" Lugforth world" title
run
script-bye

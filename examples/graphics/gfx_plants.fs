#! /usr/bin/env lugforth

\ 3D wireframe plants in an SDL2 window: trees that branch at random and ferns, on a grid.
\ The look of the old vector plant demos (glowing lines on a dark blue floor).
\ Idea: Jimmy Söderman. This code is new, written for Lugforth.
\   mouse          drag with the left button to turn and tilt, wheel to zoom
\   left / right   turn the scene
\   up / down      look from higher / lower
\   p / o          nearer / farther
\   space          grow new plants
\   r              the slow turn on / off
\   esc            quits (or close the window)
\ Needs libSDL2. A plant is a list of segments: a stack of branches (x y z, yaw, pitch,
\ length, depth) is popped, one segment is stored, the children are pushed back.

gfx

640 value w   480 value h

\ ---- a small random generator (the same plants for the same seed) ----
variable seed   12345 seed !
: rnd ( n -- 0..n-1 )   seed @ 1103515245 * 12345 + $7fffffff and dup seed !  16 rshift swap mod ;
: frnd ( f: -- r )   1000 rnd s>f 1000e f/ ;                       \ 0 ... 1
: fsym ( f: a -- r )   frnd 2e f* 1e f- f* ;                        \ -a ... a

3.14159265e fconstant pi

\ ---- the segments: two ends and a colour ----
12000 constant MAXSEG
create segs MAXSEG 6 * floats allot
create scol MAXSEG cells allot
create sthick MAXSEG cells allot     \ the width of each segment in pixels
0 value nseg   1 value segthick

: seg! ( col -- ) ( f: x1 y1 z1 x2 y2 z2 -- )
  nseg MAXSEG >= if drop 6 0 do fdrop loop exit then
  nseg cells scol + !   segthick nseg cells sthick + !
  nseg 6 * floats segs +  >r
  r@ 5 floats + f!  r@ 4 floats + f!  r@ 3 floats + f!
  r@ 2 floats + f!  r@ 1 floats + f!  r> f!
  1 +to nseg ;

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

\ ---- the scene: five plants at random places ----
: plant ( kind x z -- )
  rot case
    0 of 6 3 $f0ffff $20e0e0  44e 0.75e 0.8e tree endof
    1 of 7 2 $ff9080 $ffd0e0  40e 0.85e 0.78e tree endof
    2 of 6 3 $ffa020 $20ffb0  50e 0.6e 0.78e tree endof
    $e0ffff $20d0e0 fern
  endcase ;

: new-plants ( -- )
  0 to nseg   1 to segthick
  7 0 do  i 4 < if 3 rnd else 3 then  300 rnd 150 -  300 rnd 150 -  plant  loop ;

\ ---- the camera: turn (yaw), tilt (pitch) and distance ----
0 value yaw   24 value pitch   400 value dist   -1 value auto
fvariable kc  fvariable ks  fvariable pc  fvariable ps
fvariable px  fvariable py  fvariable pz  fvariable qx  fvariable qy  fvariable qz

: camera ( -- )
  yaw s>f pi f* 180e f/  fdup fcos kc f!  fsin ks f!
  pitch s>f pi f* 180e f/  fdup fcos pc f!  fsin ps f! ;

: proj ( f: x y z -- ) ( -- sx sy ok )
  pz f! py f! px f!
  px f@ kc f@ f* pz f@ ks f@ f* f-  qx f!
  px f@ ks f@ f* pz f@ kc f@ f* f+  qz f!
  py f@ 50e f-
  fdup pc f@ f* qz f@ ps f@ f* f+ qy f!
  ps f@ f* fnegate qz f@ pc f@ f* f+ dist s>f f+ qz f!
  qz f@ 20e f> if
    qx f@ 420e f* qz f@ f/ f>s w 2/ +
    qy f@ 420e f* qz f@ f/ f>s negate h 2/ + 30 +
    -1
  else 0 0 0 then ;

1 value lthick
: seg-line ( x1 y1 o1 x2 y2 o2 -- )   { x1 y1 o1 x2 y2 o2 }
  o1 o2 and if
    lthick 0 do
      x1 i + lthick 2/ -  y1  x2 i + lthick 2/ -  y2  line
      lthick 3 >= if x1 y1 i + lthick 2/ -  x2 y2 i + lthick 2/ -  line then
    loop
  then ;
: pline ( f: x1 y1 z1 x2 y2 z2 -- )   proj >r >r >r  proj r> r> r> seg-line ;

: draw-grid ( -- )
  $1a9fd8 color
  11 0 do
    10 0 do
      i 5 - 40 *  s>f  0e  j 5 - 40 * s>f   i 4 - 40 * s>f  0e  j 5 - 40 * s>f   pline
      j 5 - 40 * s>f  0e  i 5 - 40 * s>f   j 5 - 40 * s>f  0e  i 4 - 40 * s>f    pline
    loop
  loop ;

: draw-plants ( -- )
  nseg 0 ?do
    i cells scol + @ color   i cells sthick + @ to lthick
    i 6 * floats segs + >r
    r@ f@  r@ 1 floats + f@  r@ 2 floats + f@
    r@ 3 floats + f@  r@ 4 floats + f@  r> 5 floats + f@  pline
  loop ;

: draw-all ( -- )
  $06061e color cls
  camera  1 to lthick draw-grid  draw-plants  flip ;

0 value was-space   0 value dragging   0 value last-mx   0 value last-my
: mouse-nav ( -- )                       \ grab the scene and drag it, the wheel zooms
  LEFT-BUTTON pressed? if
    dragging if
      mouse-x last-mx - 2 * 5 / +to yaw
      mouse-y last-my - 3 * 10 / +to pitch
      pitch 85 min -5 max to pitch   0 to auto
    then
    mouse-x to last-mx  mouse-y to last-my  -1 to dragging
  else 0 to dragging then
  wheel if dist wheel 30 * - 120 max 1200 min to dist then ;

: keys ( -- )
  mouse-nav
  key-space pressed? dup was-space 0= and if new-plants then to was-space
  key-left pressed? if 2 +to yaw  0 to auto then
  key-right pressed? if -2 +to yaw  0 to auto then
  key-up pressed? if pitch 2 + 80 min to pitch then
  key-down pressed? if pitch 2 - -5 max to pitch then
  [char] p pressed? if dist 6 - 120 max to dist then
  [char] o pressed? if dist 6 + 1200 min to dist then
  [char] r pressed? if -1 to auto then ;

: step ( -- )
  events
  key-esc pressed? if quit! then
  keys  auto if 1 +to yaw then  yaw 360 mod to yaw
  draw-all
  dt 16 < if 16 dt - delay then ;

: run ( -- ) begin step quit? until close-screen ;

w h screen
s" Lugforth plants" title
new-plants
run
script-bye

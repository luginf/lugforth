#! /usr/bin/env lugforth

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

\ Hnefatafl in 3D with the opengl words (OpenGL ES 3.0 through SDL2, WebGL 2
\ in a page), against the computer: the engine of hnefatafl.fs and the game
\ of hnefatafl_play.fs, a wooden board, the pieces turned on a lathe.
\   lugforth examples/games/hnefatafl/gl_hnefatafl.fs
\ Click a piece, then the square where it goes (the green rings show them).
\ Drag to turn the board. You have the king at first.
\   n  a new game        u  take back your move     f  change sides
\   1 to 5  the level    t  two players, or against the computer again
\   arrows  a cursor on the board, space clicks its square
\   a d w s (z)  turn the board   v  the first view        esc  quit
\ The solids and the text are those of gl_chess.fs. Every word of this file
\ starts with tf3-, so that none hides a word of the files it includes.

0 value tf3-tall   ( a phone held upright, said by gl_hnefatafl.html: a tall window )
[defined] hnefatafl-tall? [if] hnefatafl-tall? to tf3-tall [then]

opengl
include hnefatafl.fs
include hnefatafl_play.fs
include hnefatafl_rules.fs
include ../../graphics/gl_scene.fs
include ../../graphics/small_font.fs

720 constant tf3-win-w   540 constant tf3-win-h
0.22e fconstant tf3-sq-size
fvariable tf3-yaw   fvariable tf3-pitch
0 value tf3-thinking

$ecdcb4 constant tf3-light   $e0cc9c constant tf3-alt   $8a4a24 constant tf3-royal
$f6e669 constant tf3-chosen  $d8c860 constant tf3-last-color   $d05840 constant tf3-taken-color
$4a2e18 constant tf3-wood    $3fa05a constant tf3-target-color
$d9ad70 constant tf3-defender-color   $43281a constant tf3-attacker-color
$e8bc7c constant tf3-king-color       $e0b030 constant tf3-gold           $5a3414 constant tf3-inlay-color

( ---- Writing corners: place, normal, color, 9 floats as in gl_scene.fs ---- )
0 value tf3-pen
: tf3-f>pen ( F: r -- ) tf3-pen sf!  sfloat +to tf3-pen ;
0 value tf3-tint   ( $rrggbb of the next corners )
: tf3-tint>pen ( -- )
   tf3-tint 16 rshift 255 and s>f 255e f/ tf3-f>pen
   tf3-tint 8 rshift 255 and s>f 255e f/ tf3-f>pen   tf3-tint 255 and s>f 255e f/ tf3-f>pen ;
fvariable tf3-cx   fvariable tf3-cy   fvariable tf3-cz   fvariable tf3-cnx   fvariable tf3-cny   fvariable tf3-cnz
: tf3-corner! ( -- )   ( the corner held in cx cy cz cnx cny cnz )
   tf3-cx sf@ tf3-f>pen tf3-cy sf@ tf3-f>pen tf3-cz sf@ tf3-f>pen  tf3-cnx sf@ tf3-f>pen tf3-cny sf@ tf3-f>pen tf3-cnz sf@ tf3-f>pen  tf3-tint>pen ;

\ One buffer to write corners in, each mesh sent to the card before the next
\ is written: a browser gives Forth 4 MB in all
44000 corner-size * constant tf3-mesh-bytes
create tf3-mesh-corners tf3-mesh-bytes allot

( ---- A local frame: a turn about the vertical, then a move ---- )
fvariable tf3-ox   fvariable tf3-oy   fvariable tf3-oz   fvariable tf3-rs   fvariable tf3-rc
: tf3-frame! ( F: x y z angle -- )   fsincos tf3-rc sf! tf3-rs sf!  tf3-oz sf! tf3-oy sf! tf3-ox sf! ;
fvariable tf3-lx   fvariable tf3-ly   fvariable tf3-lz
\ a normal twice as long says "polished" to the shader below
fvariable tf3-gloss   1e tf3-gloss sf!
: tf3->world ( F: x y z -- )   \ into cx cy cz
   tf3-lz sf! tf3-ly sf! tf3-lx sf!
   tf3-lx sf@ tf3-rc sf@ f*  tf3-lz sf@ tf3-rs sf@ f* f+  tf3-ox sf@ f+  tf3-cx sf!
   tf3-ly sf@ tf3-oy sf@ f+  tf3-cy sf!
   tf3-lz sf@ tf3-rc sf@ f*  tf3-lx sf@ tf3-rs sf@ f* f-  tf3-oz sf@ f+  tf3-cz sf! ;
: tf3->normal ( F: nx ny nz -- )   \ turned as the frame, not moved
   tf3-lz sf! tf3-ly sf! tf3-lx sf!
   tf3-lx sf@ tf3-rc sf@ f*  tf3-lz sf@ tf3-rs sf@ f* f+  tf3-cnx sf!
   tf3-ly sf@ tf3-cny sf!
   tf3-lz sf@ tf3-rc sf@ f*  tf3-lx sf@ tf3-rs sf@ f* f-  tf3-cnz sf!
   tf3-cnx sf@ tf3-gloss sf@ f* tf3-cnx sf!  tf3-cny sf@ tf3-gloss sf@ f* tf3-cny sf!
   tf3-cnz sf@ tf3-gloss sf@ f* tf3-cnz sf! ;

( ---- Points and triangles ---- )
create tf3-pts 400 3 * sfloats allot
: tf3-p! ( i F: x y z -- )   3 * sfloats tf3-pts + >r  r@ 2 sfloats + sf!  r@ sfloat+ sf!  r> sf! ;
: tf3-p@ ( i c -- F: r )   swap 3 * + sfloats tf3-pts + sf@ ;
fvariable tf3-ux   fvariable tf3-uy   fvariable tf3-uz   fvariable tf3-vx   fvariable tf3-vy   fvariable tf3-vz
fvariable tf3-nx   fvariable tf3-ny   fvariable tf3-nz   fvariable tf3-len
: tf3-pt-out ( i -- )   >r  r@ 0 tf3-p@  r@ 1 tf3-p@  r> 2 tf3-p@  tf3->world tf3-corner! ;
: tf3-tri-out {: a b c :}   \ a triangle of the points a b c, counter-clockwise seen from outside
   tf3-pen tf3-mesh-corners - tf3-mesh-bytes 3 corner-size * - > if exit then
   b 0 tf3-p@ a 0 tf3-p@ f- tf3-ux sf!   b 1 tf3-p@ a 1 tf3-p@ f- tf3-uy sf!   b 2 tf3-p@ a 2 tf3-p@ f- tf3-uz sf!
   c 0 tf3-p@ a 0 tf3-p@ f- tf3-vx sf!   c 1 tf3-p@ a 1 tf3-p@ f- tf3-vy sf!   c 2 tf3-p@ a 2 tf3-p@ f- tf3-vz sf!
   tf3-uy sf@ tf3-vz sf@ f*  tf3-uz sf@ tf3-vy sf@ f* f-  tf3-nx sf!
   tf3-uz sf@ tf3-vx sf@ f*  tf3-ux sf@ tf3-vz sf@ f* f-  tf3-ny sf!
   tf3-ux sf@ tf3-vy sf@ f*  tf3-uy sf@ tf3-vx sf@ f* f-  tf3-nz sf!
   tf3-nx sf@ fdup f*  tf3-ny sf@ fdup f* f+  tf3-nz sf@ fdup f* f+  fsqrt 1e-9 fmax tf3-len sf!
   tf3-nx sf@ tf3-len sf@ f/  tf3-ny sf@ tf3-len sf@ f/  tf3-nz sf@ tf3-len sf@ f/  tf3->normal
   a tf3-pt-out b tf3-pt-out c tf3-pt-out ;
: tf3-quad4 {: a b c d :}   a b c tf3-tri-out  a c d tf3-tri-out ;

( ---- Solids ---- )
fvariable tf3-bcx   fvariable tf3-bcy   fvariable tf3-bcz   fvariable tf3-bhx   fvariable tf3-bhy   fvariable tf3-bhz
: tf3-cuboid ( F: cx cy cz hx hy hz -- )   \ a box, its sides along the frame
   tf3-bhz sf! tf3-bhy sf! tf3-bhx sf!  tf3-bcz sf! tf3-bcy sf! tf3-bcx sf!
   8 0 do
      tf3-bcx sf@ tf3-bhx sf@ i 1 and if f+ else f- then
      tf3-bcy sf@ tf3-bhy sf@ i 2 and if f+ else f- then
      tf3-bcz sf@ tf3-bhz sf@ i 4 and if f+ else f- then
      i tf3-p!
   loop
   2 6 7 3 tf3-quad4   0 1 5 4 tf3-quad4   1 3 7 5 tf3-quad4
   0 4 6 2 tf3-quad4   4 5 7 6 tf3-quad4   0 2 3 1 tf3-quad4 ;
16 constant tf3-ns
fvariable tf3-ccx   fvariable tf3-ccy   fvariable tf3-ccz   fvariable tf3-cr   fvariable tf3-ch   fvariable tf3-cr2
fvariable tf3-sx   fvariable tf3-sz   fvariable tf3-cs   fvariable tf3-sn
: tf3-circle-xz ( i -- )   ( F: r -- )   \ the point i of the circle of radius r round ccx ccz, into sx sz
   s>f tf3-ns s>f f/ 6.2831853e f* fsincos   ( F: r sin cos )
   tf3-cs sf! tf3-sn sf!
   fdup tf3-cs sf@ f* tf3-ccx sf@ f+ tf3-sx sf!   tf3-sn sf@ f* tf3-ccz sf@ f+ tf3-sz sf! ;
: tf3-cylinder ( F: cx cy cz r h -- )   \ up from cy, no bottom
   tf3-ch sf! tf3-cr sf! tf3-ccz sf! tf3-ccy sf! tf3-ccx sf!
   tf3-ns 0 do
      tf3-cr sf@ i tf3-circle-xz
      tf3-sx sf@ tf3-ccy sf@ tf3-sz sf@ i tf3-p!
      tf3-sx sf@ tf3-ccy sf@ tf3-ch sf@ f+ tf3-sz sf@ tf3-ns i + tf3-p!
   loop
   tf3-ccx sf@ tf3-ccy sf@ tf3-ch sf@ f+ tf3-ccz sf@ 2 tf3-ns * tf3-p!
   tf3-ns 0 do
      i  i tf3-ns +  i 1+ tf3-ns mod tf3-ns +  i 1+ tf3-ns mod  tf3-quad4
      2 tf3-ns *  i 1+ tf3-ns mod tf3-ns +  i tf3-ns +  tf3-tri-out
   loop ;
: tf3-next ( i -- j )   1+ tf3-ns mod ;
: tf3-annulus ( F: cx cy cz r1 r2 h -- )   \ a ring, up from cy: r1 outside, r2 inside
   tf3-ch sf! tf3-cr2 sf! tf3-cr sf! tf3-ccz sf! tf3-ccy sf! tf3-ccx sf!
   tf3-ns 0 do
      tf3-cr sf@ i tf3-circle-xz
      tf3-sx sf@ tf3-ccy sf@ tf3-ch sf@ f+ tf3-sz sf@ i tf3-p!
      tf3-sx sf@ tf3-ccy sf@ tf3-sz sf@ tf3-ns i + tf3-p!
      tf3-cr2 sf@ i tf3-circle-xz
      tf3-sx sf@ tf3-ccy sf@ tf3-ch sf@ f+ tf3-sz sf@ tf3-ns 2* i + tf3-p!
      tf3-sx sf@ tf3-ccy sf@ tf3-sz sf@ tf3-ns 3 * i + tf3-p!
   loop
   tf3-ns 0 do
      i tf3-ns +  i  i tf3-next  i tf3-next tf3-ns +  tf3-quad4                          \ outside
      i tf3-next tf3-ns 3 * +  i tf3-next tf3-ns 2* +  i tf3-ns 2* +  i tf3-ns 3 * +  tf3-quad4   \ inside
      i tf3-next  i  i tf3-ns 2* +  i tf3-next tf3-ns 2* +  tf3-quad4                    \ the top
   loop ;

( ---- The pieces: blocks of wood, square with round corners and a domed top ---- )
\ the outline: 16 points of a rounded square, in thousandths of the half width
create tf3-outline  1000 , 0 ,  961 , 619 ,  841 , 841 ,  619 , 961 ,
  0 , 1000 ,  -619 , 961 ,  -841 , 841 ,  -961 , 619 ,  -1000 , 0 ,  -961 , -619 ,
  -841 , -841 ,  -619 , -961 ,  0 , -1000 ,  619 , -961 ,  841 , -841 ,  961 , -619 ,
\ a profile: the number of levels, then half width and height, in thousandths
create tf3-man-profile   7 , 64 , 0 ,  72 , 10 ,  70 , 150 ,  65 , 185 ,  52 , 208 ,  32 , 222 ,  0 , 228 ,
create tf3-king-profile  7 , 92 , 0 ,  105 , 18 ,  102 , 310 ,  94 , 375 ,  76 , 418 ,  46 , 442 ,  0 , 452 ,
0 value tf3-tab   0 value tf3-ln   fvariable tf3-lh   fvariable tf3-bw
: tf3-prof@ ( k -- w h )   2* cells tf3-tab + cell+ dup @ swap cell+ @ ;
: tf3-block ( table -- )
   to tf3-tab  tf3-tab @ to tf3-ln
   tf3-ln 0 do
      i tf3-prof@ s>f 1000e f/ tf3-lh sf!  s>f 1000e f/ tf3-bw sf!
      16 0 do
         i 2* cells tf3-outline + @ s>f 1000e f/ tf3-bw sf@ f*
         tf3-lh sf@
         i 2* 1+ cells tf3-outline + @ s>f 1000e f/ tf3-bw sf@ f*
         j 16 * i + tf3-p!
      loop
   loop
   tf3-ln 1- 0 do
      16 0 do
         j 16 * i +  j 1+ 16 * i +  j 1+ 16 * i 1+ 16 mod +  j 16 * i 1+ 16 mod +  tf3-quad4
      loop
   loop ;
\ the king wears the top of a helmet: a dark cross inlaid on the dome, a hair
\ above the wood. Out and height of the points, in thousandths
create tf3-band-profile  4 , 98 , 378 ,  81 , 421 ,  49 , 446 ,  0 , 456 ,
0.022e fconstant tf3-band-half
: tf3-helmet-arm ( -- )   \ from the side to the top, along x; the frame turns it
   tf3-band-profile to tf3-tab  tf3-tab @ to tf3-ln
   tf3-ln 0 do
      i tf3-prof@ s>f 1000e f/ tf3-lh sf!  s>f 1000e f/ tf3-bw sf!
      tf3-bw sf@  tf3-lh sf@  tf3-band-half fnegate  i 2* tf3-p!
      tf3-bw sf@  tf3-lh sf@  tf3-band-half  i 2* 1+ tf3-p!
   loop
   tf3-ln 1- 0 do   i 2*  i 2* 2 +  i 2* 3 +  i 2* 1+  tf3-quad4   loop ;
fvariable tf3-hx   fvariable tf3-hy   fvariable tf3-hz
: tf3-helmet ( F: x y z -- )
   tf3-hz sf! tf3-hy sf! tf3-hx sf!
   4 0 do
      tf3-hx sf@  tf3-hy sf@ i 1 and if 0.0005e f+ then  tf3-hz sf@  i s>f 1.5707963e f*  tf3-frame!  tf3-helmet-arm
   loop ;
fvariable tf3-pxx   fvariable tf3-pzz
: tf3-sq-xz ( n -- )  ( F: -- x z )
   11 /mod swap  s>f 5e f- tf3-sq-size f*   s>f 5e f- tf3-sq-size f* ;
: tf3-wood-tint ( p n -- rgb )   \ no two pieces of quite the same wood
   7 * 5 mod 2 - $040302 * swap
   case 1 of tf3-attacker-color endof  3 of tf3-king-color endof  tf3-defender-color swap endcase + ;
: tf3-draw-piece {: p n :}
   n tf3-sq-xz tf3-pzz sf! tf3-pxx sf!
   p n tf3-wood-tint to tf3-tint
   tf3-pxx sf@  n selected = if 0.07e else 0e then  tf3-pzz sf@  0e tf3-frame!
   p 3 = if
      tf3-king-profile tf3-block  tf3-inlay-color to tf3-tint
      tf3-pxx sf@  n selected = if 0.07e else 0e then  tf3-pzz sf@  tf3-helmet
   else
      p 1 = if 2e tf3-gloss sf! then   \ the black pieces shine
      tf3-man-profile tf3-block  1e tf3-gloss sf!
   then ;

( ---- The board ---- )
: tf3-square-color ( n -- rgb )
   dup selected = if drop tf3-chosen exit then
   dup taken-square? if drop tf3-taken-color exit then
   dup last-square? if drop tf3-last-color exit then
   dup num>sq restricted? if drop tf3-royal exit then
   1 and if tf3-alt else tf3-light then ;
fvariable tf3-fx   fvariable tf3-fz
: tf3-draw-square ( n -- )
   dup tf3-square-color to tf3-tint
   dup tf3-sq-xz tf3-fz sf! tf3-fx sf!
   tf3-fx sf@ -0.05e tf3-fz sf@  0.106e 0.05e 0.106e tf3-cuboid
   num>sq restricted? if
      tf3-gold to tf3-tint  tf3-fx sf@ 0e tf3-fz sf@  0.085e 0.065e 0.004e tf3-annulus
   then ;
: tf3-draw-target ( n -- )
   dup target? if
      tf3-target-color to tf3-tint  tf3-sq-xz tf3-fz sf! tf3-fx sf!
      tf3-fx sf@ 0e tf3-fz sf@ 0.06e 0.035e 0.012e tf3-annulus
   else drop then ;
: tf3-draw-sq-piece ( n -- )   dup square@ ?dup if swap tf3-draw-piece else drop then ;
fvariable tf3-kx   fvariable tf3-kz
: tf3-bar ( F: dx dz hx hz -- )
   tf3-fz sf!  tf3-fx sf!   tf3-kz sf@ f+  fswap tf3-kx sf@ f+
   0.006e  frot
   tf3-fx sf@ 0.006e tf3-fz sf@ tf3-cuboid ;
: tf3-draw-cursor ( -- )
   cursor? 0= if exit then
   0e 0e 0e 0e tf3-frame!   $ffc818 to tf3-tint
   kbd-num tf3-sq-xz tf3-kz sf! tf3-kx sf!
   0e -0.096e 0.108e 0.013e tf3-bar   0e 0.096e 0.108e 0.013e tf3-bar
   -0.096e 0e 0.013e 0.108e tf3-bar   0.096e 0e 0.013e 0.108e tf3-bar ;
( ---- The frame: a plait round the corners, a plate of wood in the middle of the sides ---- )
$3a281c constant tf3-frame-color   $16100a constant tf3-groove-color
$c4b496 constant tf3-metal-color
1.355e fconstant tf3-mid     \ the middle of the frame, from the centre of the board
0.50e fconstant tf3-panel-half
0.855e fconstant tf3-leg       \ tf3-mid - tf3-panel-half: a side of a corner
0.20e fconstant tf3-mitre      \ over which the edges reach out to the corner
\ a corner: from the plate of a side, straight to the corner, turning at a
\ right angle, to the plate of the next side. t along its middle, d across
\ (outward): the outer edge goes further, the inner one less far
fvariable tf3-t    fvariable tf3-px   fvariable tf3-pz   fvariable tf3-tx   fvariable tf3-tz
fvariable tf3-d    fvariable tf3-run
: tf3-reach ( F: r -- x )   \ r along a side: the coordinate that runs along it
   tf3-run sf!
   tf3-run sf@ tf3-leg tf3-mitre f- f-  tf3-mitre f/  0e fmax  1e fmin
   tf3-d sf@ f*  tf3-run sf@ f+  tf3-panel-half f+ ;
: tf3-mitred ( F: t d -- )   \ into px pz
   tf3-d sf!  tf3-t sf!
   tf3-t sf@ tf3-leg f< if
      tf3-t sf@ tf3-reach tf3-px sf!   tf3-mid tf3-d sf@ f+ tf3-pz sf!
   else
      tf3-leg 2e f* tf3-t sf@ f- tf3-reach tf3-pz sf!   tf3-mid tf3-d sf@ f+ tf3-px sf!
   then ;
\ the point of the corner is rounded: an arc in place of the last stretch before
\ it, wider for a line further out
fvariable tf3-r   fvariable tf3-c
: tf3-round ( -- )
   tf3-d sf@ 0.5e f* 0.065e f+ 0.012e fmax tf3-r sf!
   tf3-mid tf3-d sf@ f+ tf3-r sf@ f- tf3-c sf!
   tf3-px sf@ tf3-c sf@ f- 0e fmax   tf3-pz sf@ tf3-c sf@ f- 0e fmax   ( F: a b )
   fover f0= if fdrop fdrop exit then   fdup f0= if fdrop fdrop exit then
   f- tf3-r sf@ f/ 1e f+ 0.7853982e f*   \ from 0 (along x) to 90 degrees (along z)
   fsincos tf3-r sf@ f* tf3-c sf@ f+ tf3-pz sf!   tf3-r sf@ f* tf3-c sf@ f+ tf3-px sf! ;
: tf3-path ( F: t d -- )   tf3-mitred tf3-round ;
\ A plait of four ribbons, black edged: straight diagonals, round turns at the
\ edges and at the ends, one over and one under. A ribbon goes as a ball on a
\ billiard table: across by a triangle wave, turned back before the walls.
0.445333e fconstant tf3-period     \ a corner falls at 1.875 periods: symmetric
0.111e fconstant tf3-swing         \ a quarter of the period: the ribbons at 45 degrees
0.020e fconstant tf3-wall          \ from the plate to the end of the plait
0.024e fconstant tf3-half          \ half the width of a ribbon
128 constant tf3-steps
fvariable tf3-u   fvariable tf3-z   fvariable tf3-qt   fvariable tf3-qd   fvariable tf3-qh
: tf3-ease ( F: x -- y )   \ x, rounded over its last 0.4 before 1
   fdup 0.6e f< if exit then   fdup 0.6e f- fdup f* 0.8e f/ f- ;
: tf3-ribbon-at ( k i -- )   \ sample i of ribbon k: along, across, height
   s>f tf3-steps s>f f/  tf3-leg tf3-wall f- 2e f* f*   ( k F: s )
   fdup tf3-period f/ 0.125e f+  s>f 0.25e f* f+  tf3-u sf!   ( F: s )
   fdup  tf3-leg tf3-wall f- 2e f*  fover f-  fmin  tf3-swing f/  tf3-z sf!
   tf3-wall f+   ( F: t )
   tf3-z sf@ 0.4e f< if
      0.4e tf3-z sf@ f- fdup f* 0.8e f/ tf3-swing f*
      fover tf3-leg f< if f+ else f- then
   then tf3-qt sf!
   tf3-u sf@ fdup f>s s>f f-  4e f* 2e f- fabs 1e f-   ( F: x )
   fdup f0< if fnegate tf3-ease fnegate else tf3-ease then  tf3-swing f* tf3-qd sf!
   tf3-u sf@ 6.2831853e f* fsincos fdrop 3e f* -1e fmax 1e fmin
   tf3-u sf@ 25.132741e f* fsincos fswap fdrop f* fnegate
   tf3-z sf@ 2e f* 1e fmin f*  0.008e f* 0.013e f+ tf3-qh sf! ;
fvariable tf3-at   fvariable tf3-ad   fvariable tf3-ah   fvariable tf3-ot   fvariable tf3-od
: tf3-across {: n | :} ( n F: off -- )   \ point n: off to the side of the ribbon
   fdup tf3-ot sf@ f* tf3-at sf@ f+
   fswap tf3-od sf@ f* tf3-ad sf@ f+  tf3-path
   n  tf3-px sf@  tf3-ah sf@  tf3-pz sf@  tf3-p! ;
: tf3-section {: k i n :}   \ four points across the ribbon k at the sample i, from n
   k i 1- 0 max tf3-ribbon-at  tf3-qt sf@ tf3-ot sf!  tf3-qd sf@ tf3-od sf!
   k i 1+ tf3-steps min tf3-ribbon-at
   tf3-od sf@ tf3-qd sf@ f-   tf3-qt sf@ tf3-ot sf@ f-   ( F: nt nd )
   fover fdup f* fover fdup f* f+ fsqrt 1e-6 fmax   ( F: nt nd len )
   fswap fover f/ tf3-od sf!  f/ tf3-ot sf!
   k i tf3-ribbon-at  tf3-qt sf@ tf3-at sf!  tf3-qd sf@ tf3-ad sf!  tf3-qh sf@ tf3-ah sf!
   tf3-half fnegate n tf3-across   tf3-half -0.6e f* n 1+ tf3-across
   tf3-half 0.6e f* n 2 + tf3-across   tf3-half n 3 + tf3-across ;
: tf3-ribbon {: k :}
   tf3-steps 0 do
      k i 0 tf3-section   k i 1+ 4 tf3-section
      tf3-groove-color to tf3-tint   0 1 5 4 tf3-quad4   2 3 7 6 tf3-quad4
      tf3-metal-color to tf3-tint    1 2 6 5 tf3-quad4
   loop ;
\ flat, of wood, in the middle of the side toward +z, a little above the plait:
\ a rectangle in plan, its top edges bevelled
: tf3-ring {: n x z0 z1 y :}   \ the four corners of a rectangle, from the point n
   4 0 do
      n i +   i 1 and i 2/ xor if x else x negate then s>f 1000e f/
      y s>f 1000e f/   i 2/ if z1 else z0 then s>f 1000e f/   tf3-p!
   loop ;
: tf3-band4 {: n :}   \ the four faces between the rings at n and at n + 4
   4 0 do   n i +  n 4 + i +  n 4 + i 1+ 4 mod +  n i 1+ 4 mod +  tf3-quad4   loop ;
: tf3-plate ( -- )
   tf3-wood to tf3-tint
   0 425 1244 1500 -140 tf3-ring   4 425 1244 1500 17 tf3-ring
   8 393 1276 1468 49 tf3-ring
   0 tf3-band4   4 tf3-band4   8 11 10 9 tf3-quad4 ;
: tf3-make-frame ( -- )
   4 0 do
      0e 0e 0e  i s>f 1.5707963e f*  tf3-frame!
      4 0 do i tf3-ribbon loop
      tf3-plate
   loop
   0e 0e 0e 0e tf3-frame! ;
: tf3-board-mesh ( -- bytes )
   tf3-mesh-corners to tf3-pen
   0e 0e 0e 0e tf3-frame!   tf3-wood to tf3-tint
   0e -0.12e 0e  1.5e 0.02e 1.5e tf3-cuboid
   tf3-frame-color to tf3-tint   0e -0.06e 0e  1.5e 0.055e 1.5e tf3-cuboid
   121 0 do i tf3-draw-square loop
   0e 0e 0e 0e tf3-frame!
   121 0 do i tf3-draw-target loop
   121 0 do i tf3-draw-sq-piece loop
   tf3-draw-cursor
   tf3-pen tf3-mesh-corners - ;

( ---- Text over the board: the 5x7 letters of small_font.fs, straight on the screen ---- )
tf3-mesh-bytes constant tf3-text-bytes
tf3-mesh-corners constant tf3-text-corners
fvariable tf3-layer
: tf3-screen-corner ( x y -- )
   s>f tf3-win-h s>f f/ 2e f* 1e f- fnegate tf3-cy sf!   s>f tf3-win-w s>f f/ 2e f* 1e f- tf3-cx sf!
   tf3-layer sf@ tf3-cz sf! tf3-corner! ;
: tf3-text-box {: x y bw bh :}
   tf3-pen tf3-text-corners - tf3-text-bytes 6 corner-size * - > if exit then
   x y tf3-screen-corner  x y bh + tf3-screen-corner  x bw + y bh + tf3-screen-corner
   x y tf3-screen-corner  x bw + y bh + tf3-screen-corner  x bw + y tf3-screen-corner ;
' tf3-text-box is small-box
: tf3-paint ( $rrggbb -- ) to tf3-tint ;
2 value tf3-tsz
: tf3-say {: x y a n :}   x y a n tf3-tsz small-type   x n tf3-tsz small-width +  y ;
: tf3-.side ( s -- a n )   if s" BLACK" else s" WHITE" then ;
: tf3-say# ( x y n -- x' y )   0 <# #s #> tf3-say ;

: tf3-side-name ( side -- a n )   0> if s" ATTACKERS" else s" DEFENDERS" then ;
: tf3-status ( -- )
   3 to tf3-tsz  $f0e070 tf3-paint
   result case
      1 of 12 12 s" THE ATTACKERS WIN" tf3-say 2drop endof
      2 of 12 12 s" THE KING ESCAPES" tf3-say 2drop endof
      3 of 12 12 s" DRAW" tf3-say 2drop endof
      drop
      tf3-thinking if 12 12 s" THINKING" tf3-say 2drop
      else side tf3-side-name 12 12 2swap tf3-say s"  TO PLAY" tf3-say 2drop then
      0
   endcase ;
: tf3-players ( -- )
   2 to tf3-tsz  $f4f1de tf3-paint
   computer if 12 40 s" YOU: " tf3-say computer negate tf3-side-name tf3-say
   else 12 40 s" TWO PLAYERS" tf3-say then
   s"   LEVEL " tf3-say level tf3-say# 2drop
   moves# if $a0c0ff tf3-paint 12 60 moves# 1- undo-slot @ move>s tf3-say 2drop then ;
: tf3-legend ( -- )
   2 to tf3-tsz  $8890b0 tf3-paint
   12 tf3-win-h 44 - s" DRAG TURNS  N NEW  U UNDO  F SIDES  T TWO" tf3-say 2drop
   12 tf3-win-h 24 - s" 1-5 LEVEL  R RULES  + - ZOOM  ESC QUIT" tf3-say 2drop ;
0 value tf3-showing   \ the rules are on the screen
100 value tf3-zoom   ( percent: the board alone grows, the letters stay )
0 value tf3-frames
: tf3-zoom-by ( n -- )   tf3-zoom + 100 max 250 min to tf3-zoom ;   ( only the matrices change )
\ the two buttons, at the top right of the picture: a finger has no wheel
44 constant tf3-button
: tf3-button-x ( n -- x )   tf3-win-w swap tf3-button 8 + * - ;   ( 1 is the right one )
: tf3-draw-button {: a n x :}
   -0.89e tf3-layer sf!  $50506a tf3-paint  x 8 tf3-button tf3-button tf3-text-box
   -0.9e tf3-layer sf!  4 to tf3-tsz  $f4f1de tf3-paint  x 12 + 16 a n tf3-say 2drop ;
: tf3-buttons ( -- )   s" -" 2 tf3-button-x tf3-draw-button  s" +" 1 tf3-button-x tf3-draw-button ;
0 value tf3-line
: tf3-rules-line ( a n -- )   2>r 24 tf3-line 2r> tf3-say 2drop  18 +to tf3-line ;
: tf3-rules-page ( -- )
   2 to tf3-tsz  $f4f1de tf3-paint  24 to tf3-line
   ['] tf3-rules-line tafl-rules
   $8890b0 tf3-paint  24 tf3-win-h 24 - s" R, ESC OR A CLICK: BACK TO THE GAME" tf3-say 2drop ;
: tf3-text-mesh ( -- bytes )
   tf3-text-corners to tf3-pen  -0.9e tf3-layer sf!
   0.4e tf3-cnx sf!  0.7e tf3-cny sf!  0.6e tf3-cnz sf!
   tf3-showing if tf3-rules-page else tf3-status tf3-players  tf3-tall 0= if tf3-legend then  tf3-buttons then
   tf3-pen tf3-text-corners - ;

( ---- The light: that of gl_scene.fs, and a shine for the black pieces ---- )
\ Dark wood against dark wood does not show: a glint of the sun and a pale edge
\ where the side turns away from the eye draw each piece apart.
: tf3-vertex-shader r|
layout(location = 0) in vec3 place;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec3 tint;
uniform mat4 mvp;
uniform mat4 model;
out vec3 shade;
void main() {
  vec3 n = normalize(mat3(model) * normal);
  vec3 sun = normalize(vec3(0.4, 0.7, 0.6));
  shade = tint * (0.35 + 0.65 * max(dot(n, sun), 0.0));
  if (length(normal) > 1.5) {
    vec3 eye = normalize(vec3(0.0, 0.75, 0.66));
    float glint = pow(max(dot(n, normalize(sun + eye)), 0.0), 14.0);
    float edge = pow(1.0 - max(dot(n, eye), 0.0), 2.0);
    shade += glint * vec3(0.42, 0.37, 0.30) + edge * vec3(0.30, 0.30, 0.34);
  }
  gl_Position = mvp * vec4(place, 1.0);
}
| ;
: tf3-program ( -- )
   tf3-vertex-shader fragment-shader gl-program to program
   program s" mvp" gl-uniform to u-mvp
   program s" model" gl-uniform to u-model ;

( ---- The camera ---- )
: tf3-turn-y {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 0 m!  a 10 m!  fdup fnegate a 2 m!  a 8 m! ;
: tf3-turn-x {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 5 m!  a 10 m!  fdup a 6 m!  fnegate a 9 m! ;
5.5e fconstant tf3-eye
\ The window may have any shape: the picture keeps its own (720 by 540), as
\ large as it goes, or the letters would be squeezed (as in gl_ur.fs).
matrix tf3-fit   matrix tf3-shown   matrix tf3-big   matrix tf3-head
fvariable tf3-lift   ( how far the letters go up: to the top of a tall window )
: tf3-fitting ( -- )
   gl-size {: pw ph :}
   tf3-fit m-identity
   pw tf3-win-h * ph tf3-win-w * > if
      ph tf3-win-w * s>f pw tf3-win-h * s>f f/ tf3-fit 0 m!
   else
      pw tf3-win-h * s>f ph tf3-win-w * s>f f/ tf3-fit 5 m!
   then ;
: tf3-cameras ( -- )
   tf3-fitting
   tf3-zoom 0= if
      tf3-frames 1+ to tf3-frames
      tf3-frames 3 > if gl-size < if 145 else 100 then to tf3-zoom then   ( a phone held upright: larger )
   then
   projection tf3-win-w tf3-win-h m-perspective
   tf3-yaw sf@ model tf3-turn-y
   tf3-pitch sf@ view-turn tf3-turn-x
   view-move m-identity  tf3-eye fnegate view-move 14 m!
   view-move view-turn view m*
   view model seen m*
   projection seen tf3-shown m*
   tf3-big m-identity
   tf3-fit sf@ tf3-zoom ?dup 0= if 100 then s>f 100e f/ f* tf3-big 0 m!
   tf3-fit 5 sfloats + sf@ tf3-zoom ?dup 0= if 100 then s>f 100e f/ f* tf3-big 5 m!
   tf3-big tf3-shown mvp m* ;

create tf3-night 4 sfloats allot
0.063e tf3-night sf!  0.094e tf3-night 4 + sf!  0.19e tf3-night 8 + sf!  1e tf3-night 12 + sf!
: tf3-card ( a bytes -- buffer count )   dup corner-size / >r gl-buffer r> ;
: tf3-free ( buffer -- )   ?dup if gl-delete-buffer then ;
matrix tf3-flat
\ The meshes stay on the card between two changes of the position (a turn of the
\ board is only the matrices): they are made again when tf3-dirty is set.
0 value tf3-board-buf   0 value tf3-board-n   0 value tf3-text-buf   0 value tf3-text-n
-1 value tf3-dirty
\ the frame never changes and is long to reckon: made and sent once
0 value tf3-frame-buf   0 value tf3-frame-n
: tf3-frame-mesh ( -- bytes )
   tf3-mesh-corners to tf3-pen  tf3-make-frame  tf3-pen tf3-mesh-corners - ;
: tf3-rebuild ( -- )
   tf3-frame-buf 0= if
      tf3-mesh-corners tf3-frame-mesh tf3-card to tf3-frame-n to tf3-frame-buf
   then
   tf3-board-buf tf3-free   tf3-text-buf tf3-free
   tf3-mesh-corners tf3-board-mesh tf3-card to tf3-board-n to tf3-board-buf
   tf3-text-corners tf3-text-mesh tf3-card to tf3-text-n to tf3-text-buf
   0 to tf3-dirty ;
: tf3-draw ( -- )
   tf3-cameras  tf3-night gl-clear
   scene-use
   tf3-dirty if tf3-rebuild then
   tf3-showing 0= if
      tf3-frame-buf tf3-frame-n corners-of  tf3-board-buf tf3-board-n corners-of
   then
   tf3-tall if 1e tf3-fit 5 sfloats + sf@ f- else 0e then tf3-lift sf!
   tf3-head m-identity  tf3-fit sf@ tf3-head 0 m!  tf3-fit 5 sfloats + sf@ tf3-head 5 m!  tf3-lift sf@ tf3-head 13 m!
   tf3-flat m-identity  u-mvp tf3-head gl-matrix  u-model tf3-flat gl-matrix
   tf3-text-buf tf3-text-n corners-of ;

( ---- Finding the square under the pointer ---- )
fvariable tf3-vx0   fvariable tf3-vy0   fvariable tf3-vz0
: tf3-m@ ( a i -- F: r )   sfloats + sf@ ;
: tf3-clip ( i -- F: c )   \ a row of mvp times (vx0 vy0 vz0 1)
   >r  tf3-vx0 sf@ mvp r@ tf3-m@ f*  tf3-vy0 sf@ mvp r@ 4 + tf3-m@ f* f+
   tf3-vz0 sf@ mvp r@ 8 + tf3-m@ f* f+  mvp r> 12 + tf3-m@ f+ ;
: tf3-pick-square ( x y -- n )   \ the nearest square centre, within 40 pixels, or -1
   gl-size {: mx my pw ph | best bd :}
   -1 to best  1600 to bd
   121 0 do
      i tf3-sq-xz tf3-vz0 sf! tf3-vx0 sf!  0.05e tf3-vy0 sf!
      0 tf3-clip 3 tf3-clip f/ 1e f+ 2e f/ pw s>f f* f>s  mx -  dup *
      1 tf3-clip 3 tf3-clip f/ fnegate 1e f+ 2e f/ ph s>f f* f>s  my -  dup *  +
      dup bd < if to bd i to best else drop then
   loop best ;

( ---- Keys and the mouse ---- )
create tf3-was 256 allot   tf3-was 256 erase
: tf3-just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and tf3-was + 2dup c@ 0= and >r c! r> ;
0 value tf3-held   0 value tf3-dragged   0 value tf3-press-x   0 value tf3-press-y   0 value tf3-last-x   0 value tf3-last-y
: tf3-button-at {: x y | pw ph px py :}   ( mouse -- zoom step, 0 off the buttons )
   gl-size to ph to pw
   x s>f 2e f* pw s>f f/ 1e f-  tf3-fit sf@ f/  1e f+ tf3-win-w s>f f* 2e f/ f>s to px
   y s>f -2e f* ph s>f f/ 1e f+  tf3-lift sf@ f-  tf3-fit 5 sfloats + sf@ f/  fnegate 1e f+ tf3-win-h s>f f* 2e f/ f>s to py
   py 8 < py 8 tf3-button + >= or if 0 exit then
   px 2 tf3-button-x >=  px 2 tf3-button-x tf3-button + < and if -25 exit then
   px 1 tf3-button-x >=  px 1 tf3-button-x tf3-button + < and if 25 exit then
   0 ;
: tf3-tap ( -- )
   tf3-press-x tf3-press-y tf3-button-at ?dup if tf3-zoom-by exit then
   kbd-off  tf3-press-x tf3-press-y tf3-pick-square click ;
: tf3-mouse ( -- )
   LEFT-BUTTON pressed? if
      tf3-held 0= if mouse-x dup to tf3-press-x to tf3-last-x  mouse-y dup to tf3-press-y to tf3-last-y  0 to tf3-dragged  -1 to tf3-held then
      mouse-x tf3-press-x - abs mouse-y tf3-press-y - abs + 8 > if -1 to tf3-dragged then
      tf3-dragged if
         mouse-x tf3-last-x - s>f 0.01e f* tf3-yaw sf@ f+ tf3-yaw sf!
         mouse-y tf3-last-y - s>f 0.01e f* tf3-pitch sf@ f+  1.5e fmin  0.2e fmax  tf3-pitch sf!
      then
      mouse-x to tf3-last-x  mouse-y to tf3-last-y
   else
      tf3-held tf3-dragged 0= and if
         tf3-tap
      then
      0 to tf3-held
   then ;
: tf3-first-view ( -- )   0e tf3-yaw sf!  0.9e tf3-pitch sf! ;
: tf3-keys ( -- )
   [char] n tf3-just if restart then
   [char] u tf3-just if take-back then
   [char] f tf3-just if change-sides then
   [char] t tf3-just if two-players then
   [char] v tf3-just if tf3-first-view then
   [char] = tf3-just  [char] + tf3-just  or if 25 tf3-zoom-by then
   [char] - tf3-just if -25 tf3-zoom-by then
   wheel ?dup if 10 * tf3-zoom-by then
   6 1 do [char] 0 i + tf3-just if i to level changed then loop
   key-left tf3-just if -1 0 cursor-move then
   key-right tf3-just if 1 0 cursor-move then
   key-up tf3-just if 0 -1 cursor-move then
   key-down tf3-just if 0 1 cursor-move then
   32 tf3-just if kbd-play then
   \ a d w s turn the board while held (z for w on a French keyboard)
   [char] a pressed? if tf3-yaw sf@ 0.03e f- tf3-yaw sf! then
   [char] d pressed? if tf3-yaw sf@ 0.03e f+ tf3-yaw sf! then
   [char] w pressed? [char] z pressed? or if tf3-pitch sf@ 0.02e f- 0.2e fmax tf3-pitch sf! then
   [char] s pressed? if tf3-pitch sf@ 0.02e f+ 1.5e fmin tf3-pitch sf! then ;

: tf3-ignore ( count -- ) drop ;
: tf3-changed ( -- )   -1 to tf3-dirty ;
' tf3-ignore is moved   ' tf3-changed is changed
: tf3-think-now ( -- )   computer-plays  0 to tf3-thinking  -1 to tf3-dirty ;
variable tf3-quit
: tf3-rules! ( f -- )   to tf3-showing  0 to tf3-held  -1 to tf3-dirty ;
: tf3-rules-keys ( -- )
   [char] r tf3-just  key-esc tf3-just or  32 tf3-just or  LEFT-BUTTON tf3-just or
   if 0 tf3-rules! then ;
: tf3-step ( -- )
   events
   tf3-showing if tf3-rules-keys  tf3-draw gl-flip exit then
   key-esc tf3-just if -1 tf3-quit ! exit then
   [char] r tf3-just if -1 tf3-rules! exit then
   tf3-mouse tf3-keys
   tf3-thinking if tf3-think-now else computer-turn? if -1 to tf3-thinking  -1 to tf3-dirty then then
   tf3-draw gl-flip ;
: hnefatafl-3d ( -- )
   tf3-tall if 540 960 else tf3-win-w tf3-win-h then gl-screen  s" Hnefatafl in 3D" title
   tf3-program  0 to tf3-frame-buf  -1 to tf3-dirty
   tf3-first-view  restart  0 tf3-quit !
   0 to tf3-zoom  0 to tf3-frames   ( chosen once the window has its shape )
   begin tf3-step tf3-quit @ quit? or until
   gl-close ;

[defined] hnefatafl-no-run [if] [else]
ticks tafl-seed !
hnefatafl-3d bye
[then]

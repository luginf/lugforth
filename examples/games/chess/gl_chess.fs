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

\ Chess in 3D with the opengl words (OpenGL ES 3.0 through SDL2, WebGL 2 in
\ the page gl_chess.html), against the computer: the engine of chess.fs and
\ the game of chess_play.fs, a board of blocks, the pieces turned on a lathe
\ (a knight of blocks on a round foot).
\   lugforth examples/games/chess/gl_chess.fs
\ Click a piece, then the square where it goes (the green rings show them). A
\ pawn that reaches the last rank becomes a queen, or the piece chosen before
\ with q r b k (k for a knight). Drag to turn the board.
\   n  a new game        u  take back your move     f  change sides
\   1 to 6  the level    t  two players, or against the computer again
\   arrows  a cursor on the board, space clicks its square
\   a d w s (z)  turn the board   v  the first view        esc  quit
\ The mesh is made again at each frame, as gl_qaranta.fs does: the squares, the
\ pieces and the rings go to one buffer of corners (place, normal, color) that
\ gl_scene.fs draws. A click is found by projecting the centre of each square.
\ Every word of this file starts with ch3-, so that none hides a word of the
\ files it includes (chess_play.fs has moved and changed).

opengl
include chess.fs
include chess_play.fs
include ../../graphics/gl_scene.fs
include ../../graphics/small_font.fs

720 constant ch3-win-w   540 constant ch3-win-h
0.3e fconstant ch3-sq-size                  \ the side of a square
fvariable ch3-yaw   fvariable ch3-pitch         \ how the board is seen, in radians
0 value ch3-thinking                        \ the computer is about to think: the screen says so first

$f0d9b5 constant ch3-light   $b58863 constant ch3-dark
$f6f669 constant ch3-chosen  $d8c860 constant ch3-last-light   $aaa23a constant ch3-last-dark
$e05050 constant ch3-check-color   $5a3b24 constant ch3-wood
$3fa05a constant ch3-target-color
$efe6d2 constant ch3-white-piece   $34343e constant ch3-black-piece

( ---- Writing corners: place, normal, color, 9 floats as in gl_scene.fs ---- )
0 value ch3-pen
: ch3-f>pen ( F: r -- ) ch3-pen sf!  sfloat +to ch3-pen ;
0 value ch3-tint   ( $rrggbb of the next corners )
: ch3-tint>pen ( -- )
   ch3-tint 16 rshift 255 and s>f 255e f/ ch3-f>pen
   ch3-tint 8 rshift 255 and s>f 255e f/ ch3-f>pen   ch3-tint 255 and s>f 255e f/ ch3-f>pen ;
fvariable ch3-cx   fvariable ch3-cy   fvariable ch3-cz   fvariable ch3-cnx   fvariable ch3-cny   fvariable ch3-cnz
: ch3-corner! ( -- )   ( the corner held in cx cy cz cnx cny cnz )
   ch3-cx sf@ ch3-f>pen ch3-cy sf@ ch3-f>pen ch3-cz sf@ ch3-f>pen  ch3-cnx sf@ ch3-f>pen ch3-cny sf@ ch3-f>pen ch3-cnz sf@ ch3-f>pen  ch3-tint>pen ;

\ (a browser gives Forth 4 MB in all: these buffers are no larger than needed)
44000 corner-size * constant ch3-mesh-bytes
create ch3-mesh-corners ch3-mesh-bytes allot

( ---- A local frame: a turn about the vertical, then a move ---- )
fvariable ch3-ox   fvariable ch3-oy   fvariable ch3-oz   fvariable ch3-rs   fvariable ch3-rc
: ch3-frame! ( F: x y z angle -- )   fsincos ch3-rc sf! ch3-rs sf!  ch3-oz sf! ch3-oy sf! ch3-ox sf! ;
fvariable ch3-lx   fvariable ch3-ly   fvariable ch3-lz
: ch3->world ( F: x y z -- )   \ into cx cy cz
   ch3-lz sf! ch3-ly sf! ch3-lx sf!
   ch3-lx sf@ ch3-rc sf@ f*  ch3-lz sf@ ch3-rs sf@ f* f+  ch3-ox sf@ f+  ch3-cx sf!
   ch3-ly sf@ ch3-oy sf@ f+  ch3-cy sf!
   ch3-lz sf@ ch3-rc sf@ f*  ch3-lx sf@ ch3-rs sf@ f* f-  ch3-oz sf@ f+  ch3-cz sf! ;
: ch3->normal ( F: nx ny nz -- )   \ turned as the frame, not moved
   ch3-lz sf! ch3-ly sf! ch3-lx sf!
   ch3-lx sf@ ch3-rc sf@ f*  ch3-lz sf@ ch3-rs sf@ f* f+  ch3-cnx sf!
   ch3-ly sf@ ch3-cny sf!
   ch3-lz sf@ ch3-rc sf@ f*  ch3-lx sf@ ch3-rs sf@ f* f-  ch3-cnz sf! ;

( ---- Points and triangles ---- )
create ch3-pts 400 3 * sfloats allot
: ch3-p! ( i F: x y z -- )   3 * sfloats ch3-pts + >r  r@ 2 sfloats + sf!  r@ sfloat+ sf!  r> sf! ;
: ch3-p@ ( i c -- F: r )   swap 3 * + sfloats ch3-pts + sf@ ;
fvariable ch3-ux   fvariable ch3-uy   fvariable ch3-uz   fvariable ch3-vx   fvariable ch3-vy   fvariable ch3-vz
fvariable ch3-nx   fvariable ch3-ny   fvariable ch3-nz   fvariable ch3-len
: ch3-pt-out ( i -- )   >r  r@ 0 ch3-p@  r@ 1 ch3-p@  r> 2 ch3-p@  ch3->world ch3-corner! ;
: ch3-tri-out {: a b c :}   \ a triangle of the points a b c, counter-clockwise seen from outside
   ch3-pen ch3-mesh-corners - ch3-mesh-bytes 3 corner-size * - > if exit then
   b 0 ch3-p@ a 0 ch3-p@ f- ch3-ux sf!   b 1 ch3-p@ a 1 ch3-p@ f- ch3-uy sf!   b 2 ch3-p@ a 2 ch3-p@ f- ch3-uz sf!
   c 0 ch3-p@ a 0 ch3-p@ f- ch3-vx sf!   c 1 ch3-p@ a 1 ch3-p@ f- ch3-vy sf!   c 2 ch3-p@ a 2 ch3-p@ f- ch3-vz sf!
   ch3-uy sf@ ch3-vz sf@ f*  ch3-uz sf@ ch3-vy sf@ f* f-  ch3-nx sf!
   ch3-uz sf@ ch3-vx sf@ f*  ch3-ux sf@ ch3-vz sf@ f* f-  ch3-ny sf!
   ch3-ux sf@ ch3-vy sf@ f*  ch3-uy sf@ ch3-vx sf@ f* f-  ch3-nz sf!
   ch3-nx sf@ fdup f*  ch3-ny sf@ fdup f* f+  ch3-nz sf@ fdup f* f+  fsqrt 1e-9 fmax ch3-len sf!
   ch3-nx sf@ ch3-len sf@ f/  ch3-ny sf@ ch3-len sf@ f/  ch3-nz sf@ ch3-len sf@ f/  ch3->normal
   a ch3-pt-out b ch3-pt-out c ch3-pt-out ;
: ch3-quad4 {: a b c d :}   a b c ch3-tri-out  a c d ch3-tri-out ;

( ---- Solids ---- )
fvariable ch3-bcx   fvariable ch3-bcy   fvariable ch3-bcz   fvariable ch3-bhx   fvariable ch3-bhy   fvariable ch3-bhz
: ch3-cuboid ( F: cx cy cz hx hy hz -- )   \ a box, its sides along the frame
   ch3-bhz sf! ch3-bhy sf! ch3-bhx sf!  ch3-bcz sf! ch3-bcy sf! ch3-bcx sf!
   8 0 do
      ch3-bcx sf@ ch3-bhx sf@ i 1 and if f+ else f- then
      ch3-bcy sf@ ch3-bhy sf@ i 2 and if f+ else f- then
      ch3-bcz sf@ ch3-bhz sf@ i 4 and if f+ else f- then
      i ch3-p!
   loop
   2 6 7 3 ch3-quad4   0 1 5 4 ch3-quad4   1 3 7 5 ch3-quad4
   0 4 6 2 ch3-quad4   4 5 7 6 ch3-quad4   0 2 3 1 ch3-quad4 ;
16 constant ch3-ns
fvariable ch3-ccx   fvariable ch3-ccy   fvariable ch3-ccz   fvariable ch3-cr   fvariable ch3-ch   fvariable ch3-cr2
fvariable ch3-sx   fvariable ch3-sz   fvariable ch3-cs   fvariable ch3-sn
: ch3-circle-xz ( i -- )   ( F: r -- )   \ the point i of the circle of radius r round ccx ccz, into sx sz
   s>f ch3-ns s>f f/ 6.2831853e f* fsincos   ( F: r sin cos )
   ch3-cs sf! ch3-sn sf!
   fdup ch3-cs sf@ f* ch3-ccx sf@ f+ ch3-sx sf!   ch3-sn sf@ f* ch3-ccz sf@ f+ ch3-sz sf! ;
: ch3-cylinder ( F: cx cy cz r h -- )   \ up from cy, no bottom
   ch3-ch sf! ch3-cr sf! ch3-ccz sf! ch3-ccy sf! ch3-ccx sf!
   ch3-ns 0 do
      ch3-cr sf@ i ch3-circle-xz
      ch3-sx sf@ ch3-ccy sf@ ch3-sz sf@ i ch3-p!
      ch3-sx sf@ ch3-ccy sf@ ch3-ch sf@ f+ ch3-sz sf@ ch3-ns i + ch3-p!
   loop
   ch3-ccx sf@ ch3-ccy sf@ ch3-ch sf@ f+ ch3-ccz sf@ 2 ch3-ns * ch3-p!
   ch3-ns 0 do
      i  i ch3-ns +  i 1+ ch3-ns mod ch3-ns +  i 1+ ch3-ns mod  ch3-quad4
      2 ch3-ns *  i 1+ ch3-ns mod ch3-ns +  i ch3-ns +  ch3-tri-out
   loop ;
: ch3-next ( i -- j )   1+ ch3-ns mod ;
: ch3-annulus ( F: cx cy cz r1 r2 h -- )   \ a ring, up from cy: r1 outside, r2 inside
   ch3-ch sf! ch3-cr2 sf! ch3-cr sf! ch3-ccz sf! ch3-ccy sf! ch3-ccx sf!
   ch3-ns 0 do
      ch3-cr sf@ i ch3-circle-xz
      ch3-sx sf@ ch3-ccy sf@ ch3-ch sf@ f+ ch3-sz sf@ i ch3-p!
      ch3-sx sf@ ch3-ccy sf@ ch3-sz sf@ ch3-ns i + ch3-p!
      ch3-cr2 sf@ i ch3-circle-xz
      ch3-sx sf@ ch3-ccy sf@ ch3-ch sf@ f+ ch3-sz sf@ ch3-ns 2* i + ch3-p!
      ch3-sx sf@ ch3-ccy sf@ ch3-sz sf@ ch3-ns 3 * i + ch3-p!
   loop
   ch3-ns 0 do
      i ch3-ns +  i  i ch3-next  i ch3-next ch3-ns +  ch3-quad4                          \ outside
      i ch3-next ch3-ns 3 * +  i ch3-next ch3-ns 2* +  i ch3-ns 2* +  i ch3-ns 3 * +  ch3-quad4   \ inside
      i ch3-next  i  i ch3-ns 2* +  i ch3-next ch3-ns 2* +  ch3-quad4                    \ the top
   loop ;

( ---- The pieces: a profile of radius and height, in hundredths, turned on a lathe ---- )
0 value ch3-tab   0 value ch3-ln   fvariable ch3-lh
: ch3-prof@ ( k -- r h )   2* cells ch3-tab + cell+ dup @ swap cell+ @ ;
: ch3-lathe ( table -- )   \ the profile: the number of points, then radius and height of each
   to ch3-tab  ch3-tab @ to ch3-ln   0e ch3-ccx sf!  0e ch3-ccz sf!
   ch3-ln 0 do
      i ch3-prof@ s>f 100e f/ ch3-lh sf!  s>f 100e f/ ch3-cr sf!
      ch3-ns 0 do
         ch3-cr sf@ i ch3-circle-xz
         ch3-sx sf@ ch3-lh sf@ ch3-sz sf@  j ch3-ns * i + ch3-p!
      loop
   loop
   ch3-ln 1- 0 do
      ch3-ns 0 do
         j ch3-ns * i +
         j 1+ ch3-ns * i +
         j 1+ ch3-ns * i ch3-next +
         j ch3-ns * i ch3-next +
         ch3-quad4
      loop
   loop ;
create ch3-pawn-profile    12 , 12 , 0 ,  12 , 3 ,  8 , 5 ,  5 , 11 ,  6 , 13 ,  8 , 14 ,  8 , 16 ,  5 , 17 ,  6 , 20 ,  6 , 23 ,  4 , 25 ,  0 , 26 ,
create ch3-rook-profile     8 , 12 , 0 ,  12 , 3 ,  9 , 5 ,  7 , 8 ,  7 , 20 ,  10 , 21 ,  10 , 26 ,  0 , 26 ,
create ch3-bishop-profile  12 , 12 , 0 ,  12 , 3 ,  8 , 5 ,  5 , 10 ,  4 , 20 ,  7 , 21 ,  7 , 23 ,  5 , 25 ,  6 , 30 ,  5 , 34 ,  2 , 37 ,  0 , 38 ,
create ch3-queen-profile   14 , 13 , 0 ,  13 , 3 ,  9 , 5 ,  6 , 8 ,  4 , 22 ,  8 , 24 ,  8 , 26 ,  5 , 28 ,  9 , 34 ,  9 , 36 ,  7 , 38 ,  3 , 38 ,  3 , 40 ,  0 , 42 ,
create ch3-king-profile    11 , 13 , 0 ,  13 , 3 ,  9 , 5 ,  6 , 8 ,  4 , 24 ,  8 , 26 ,  8 , 28 ,  5 , 30 ,  8 , 36 ,  7 , 38 ,  0 , 38 ,
create ch3-knight-profile   5 , 12 , 0 ,  12 , 3 ,  9 , 5 ,  8 , 8 ,  0 , 8 ,
: ch3-knight ( -- )   \ a horse of blocks on the foot, its nose to -z
   0e 0.14e 0.01e  0.06e 0.06e 0.07e  ch3-cuboid
   0e 0.22e -0.04e  0.045e 0.05e 0.08e  ch3-cuboid
   0e 0.20e -0.13e  0.035e 0.03e 0.05e  ch3-cuboid
   0.025e 0.29e 0.0e  0.012e 0.03e 0.012e  ch3-cuboid
   -0.025e 0.29e 0.0e  0.012e 0.03e 0.012e  ch3-cuboid ;
: ch3-rook-teeth ( -- )   \ the top of the tower: a ring, and four teeth round it
   0e 0.26e 0e  0.10e 0.065e 0.03e  ch3-annulus
   4 0 do
      i 1 and if 0.065e else -0.065e then
      0.305e
      i 2 and if 0.065e else -0.065e then
      0.022e 0.017e 0.022e  ch3-cuboid
   loop ;
: ch3-king-cross ( -- )
   0e 0.42e 0e  0.012e 0.05e 0.012e  ch3-cuboid
   0e 0.43e 0e  0.04e 0.012e 0.012e  ch3-cuboid ;
fvariable ch3-pxx   fvariable ch3-pzz   fvariable ch3-lift
: ch3-sq-xz ( sq -- )  ( F: -- x z )   \ where a square is, the board seen from the side of the player
   dup sq-file swap sq-rank 1 >screen
   s>f 3.5e f- ch3-sq-size f*  s>f 3.5e f- ch3-sq-size f*  fswap ;
: ch3-draw-piece {: p sq :}
   sq ch3-sq-xz ch3-pzz sf! ch3-pxx sf!
   sq selected = if 0.07e else 0e then ch3-lift sf!
   p 0> if ch3-white-piece else ch3-black-piece then to ch3-tint
   ch3-pxx sf@ ch3-lift sf@ ch3-pzz sf@
   p 0> flipped 0= = if 0e else 3.14159265e then ch3-frame!
   p abs case
      1 of ch3-pawn-profile ch3-lathe endof
      2 of ch3-knight-profile ch3-lathe ch3-knight endof
      3 of ch3-bishop-profile ch3-lathe endof
      4 of ch3-rook-profile ch3-lathe ch3-rook-teeth endof
      5 of ch3-queen-profile ch3-lathe endof
      6 of ch3-king-profile ch3-lathe ch3-king-cross endof
   endcase ;

( ---- The board ---- )
: ch3-last? ( sq -- f )
   last-move 0= if drop 0 exit then
   dup last-move m-from =  swap last-move m-to =  or ;
: ch3-checked? ( sq -- f )   in-check? if side king-sq = else drop 0 then ;
: ch3-square-color ( sq -- rgb )
   dup selected = if drop ch3-chosen exit then
   dup ch3-checked? if drop ch3-check-color exit then
   dup sq-file over sq-rank + 1 and   ( sq light? )
   swap ch3-last? if if ch3-last-light else ch3-last-dark then exit then
   if ch3-light else ch3-dark then ;
fvariable ch3-fx   fvariable ch3-fz
: ch3-each-square ( xt -- )   \ the square on the stack, for the 64
   8 0 do 8 0 do  i j >sq over execute  loop loop drop ;
: ch3-draw-square ( sq -- )
   dup ch3-square-color to ch3-tint
   ch3-sq-xz ch3-fz sf! ch3-fx sf!
   ch3-fx sf@ -0.05e ch3-fz sf@  0.148e 0.05e 0.148e ch3-cuboid ;
: ch3-draw-target ( sq -- )
   dup target? if ch3-sq-xz ch3-fz sf! ch3-fx sf!  ch3-fx sf@ 0e ch3-fz sf@ 0.13e 0.105e 0.012e ch3-annulus
   else drop then ;
: ch3-draw-sq-piece ( sq -- )   dup sq@ dup 0= over off-board = or if 2drop else swap ch3-draw-piece then ;
fvariable ch3-kx   fvariable ch3-kz   \ the square of the keyboard cursor
: ch3-bar ( F: dx dz hx hz -- )   \ a flat bar just over the squares, dx dz from its centre
   ch3-fz sf!  ch3-fx sf!   ch3-kz sf@ f+  fswap ch3-kx sf@ f+   ( F: z x )
   0.006e  frot   ( F: x y z )
   ch3-fx sf@ 0.006e ch3-fz sf@ ch3-cuboid ;
: ch3-draw-cursor ( -- )   \ a gold frame round it
   cursor? 0= if exit then
   0e 0e 0e 0e ch3-frame!   $ffc818 to ch3-tint
   kbd-sq ch3-sq-xz ch3-kz sf! ch3-kx sf!
   0e -0.135e 0.148e 0.018e ch3-bar   0e 0.135e 0.148e 0.018e ch3-bar
   -0.135e 0e 0.018e 0.148e ch3-bar   0.135e 0e 0.018e 0.148e ch3-bar ;
: ch3-board-mesh ( -- bytes )
   ch3-mesh-corners to ch3-pen
   0e 0e 0e 0e ch3-frame!   ch3-wood to ch3-tint
   0e -0.12e 0e  1.3e 0.02e 1.3e ch3-cuboid
   ['] ch3-draw-square ch3-each-square
   0e 0e 0e 0e ch3-frame!   ch3-target-color to ch3-tint
   ['] ch3-draw-target ch3-each-square
   ['] ch3-draw-sq-piece ch3-each-square
   ch3-draw-cursor
   ch3-pen ch3-mesh-corners - ;

( ---- Text over the board: the 5x7 letters of small_font.fs, straight on the screen ---- )
8000 corner-size * constant ch3-text-bytes
create ch3-text-corners ch3-text-bytes allot
fvariable ch3-layer
: ch3-screen-corner ( x y -- )
   s>f ch3-win-h s>f f/ 2e f* 1e f- fnegate ch3-cy sf!   s>f ch3-win-w s>f f/ 2e f* 1e f- ch3-cx sf!
   ch3-layer sf@ ch3-cz sf! ch3-corner! ;
: ch3-text-box {: x y bw bh :}
   ch3-pen ch3-text-corners - ch3-text-bytes 6 corner-size * - > if exit then
   x y ch3-screen-corner  x y bh + ch3-screen-corner  x bw + y bh + ch3-screen-corner
   x y ch3-screen-corner  x bw + y bh + ch3-screen-corner  x bw + y ch3-screen-corner ;
' ch3-text-box is small-box
: ch3-paint ( $rrggbb -- ) to ch3-tint ;
2 value ch3-tsz
: ch3-say {: x y a n :}   x y a n ch3-tsz small-type   x n ch3-tsz small-width +  y ;
: ch3-.side ( s -- a n )   if s" BLACK" else s" WHITE" then ;
: ch3-say# ( x y n -- x' y )   0 <# #s #> ch3-say ;

: ch3-color-name ( color -- a n )   0> if s" WHITE" else s" BLACK" then ;
: ch3-status ( -- )
   3 to ch3-tsz  $f0e070 ch3-paint
   outcome case
      1 of side negate ch3-color-name 12 12 2swap ch3-say s"  WINS BY CHECKMATE" ch3-say 2drop endof
      2 of 12 12 s" STALEMATE" ch3-say 2drop endof
      3 of 12 12 s" DRAW: 50 MOVES" ch3-say 2drop endof
      4 of 12 12 s" DRAW" ch3-say 2drop endof
      drop
      ch3-thinking if 12 12 s" THINKING" ch3-say 2drop
      else side ch3-color-name 12 12 2swap ch3-say s"  TO PLAY" ch3-say 2drop then
      in-check? if $ff8080 ch3-paint 12 38 s" CHECK!" ch3-say 2drop then
      0
   endcase ;
: ch3-players ( -- )
   2 to ch3-tsz  $f4f1de ch3-paint
   computer if 12 64 s" YOU: " ch3-say computer negate ch3-color-name ch3-say
   else 12 64 s" TWO PLAYERS" ch3-say then
   s"   LEVEL " ch3-say level ch3-say# 2drop
   last-move if $a0c0ff ch3-paint 12 84 last-move move>s ch3-say 2drop then ;
: ch3-legend ( -- )
   2 to ch3-tsz  $8890b0 ch3-paint
   12 ch3-win-h 36 - s" DRAG TURNS  N NEW  U UNDO  F SIDES  T TWO" ch3-say 2drop
   12 ch3-win-h 18 - s" 1-6 LEVEL  Q R B K PROMOTE  ESC QUIT" ch3-say 2drop ;
: ch3-text-mesh ( -- bytes )
   ch3-text-corners to ch3-pen  -0.9e ch3-layer sf!
   0.4e ch3-cnx sf!  0.7e ch3-cny sf!  0.6e ch3-cnz sf!
   ch3-status ch3-players ch3-legend
   ch3-pen ch3-text-corners - ;

( ---- The camera ---- )
: ch3-turn-y {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 0 m!  a 10 m!  fdup fnegate a 2 m!  a 8 m! ;
: ch3-turn-x {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 5 m!  a 10 m!  fdup a 6 m!  fnegate a 9 m! ;
4.3e fconstant ch3-eye
\ The window may have any shape: the picture keeps its own (720 by 540), as
\ large as it goes, or the letters would be squeezed (as in gl_ur.fs).
matrix ch3-fit   matrix ch3-shown
: ch3-fitting ( -- )
   gl-size {: pw ph :}
   ch3-fit m-identity
   pw ch3-win-h * ph ch3-win-w * > if
      ph ch3-win-w * s>f pw ch3-win-h * s>f f/ ch3-fit 0 m!
   else
      pw ch3-win-h * s>f ph ch3-win-w * s>f f/ ch3-fit 5 m!
   then ;
: ch3-cameras ( -- )
   ch3-fitting
   projection ch3-win-w ch3-win-h m-perspective
   ch3-yaw sf@ model ch3-turn-y
   ch3-pitch sf@ view-turn ch3-turn-x
   view-move m-identity  ch3-eye fnegate view-move 14 m!
   view-move view-turn view m*
   view model seen m*
   projection seen ch3-shown m*
   ch3-fit ch3-shown mvp m* ;

create ch3-night 4 sfloats allot
0.063e ch3-night sf!  0.094e ch3-night 4 + sf!  0.19e ch3-night 8 + sf!  1e ch3-night 12 + sf!
: ch3-card ( a bytes -- buffer count )   dup corner-size / >r gl-buffer r> ;
: ch3-free ( buffer -- )   ?dup if gl-delete-buffer then ;
matrix ch3-flat
\ The meshes stay on the card between two changes of the position (a turn of the
\ board is only the matrices): they are made again when ch3-dirty is set.
0 value ch3-board-buf   0 value ch3-board-n   0 value ch3-text-buf   0 value ch3-text-n
-1 value ch3-dirty
: ch3-rebuild ( -- )
   ch3-board-buf ch3-free   ch3-text-buf ch3-free
   ch3-mesh-corners ch3-board-mesh ch3-card to ch3-board-n to ch3-board-buf
   ch3-text-corners ch3-text-mesh ch3-card to ch3-text-n to ch3-text-buf
   0 to ch3-dirty ;
: ch3-draw ( -- )
   ch3-cameras  ch3-night gl-clear
   scene-use
   ch3-dirty if ch3-rebuild then
   ch3-board-buf ch3-board-n corners-of
   ch3-flat m-identity  u-mvp ch3-fit gl-matrix  u-model ch3-flat gl-matrix
   ch3-text-buf ch3-text-n corners-of ;

( ---- Finding the square under the pointer ---- )
fvariable ch3-vx0   fvariable ch3-vy0   fvariable ch3-vz0
: ch3-m@ ( a i -- F: r )   sfloats + sf@ ;
: ch3-clip ( i -- F: c )   \ a row of mvp times (vx0 vy0 vz0 1)
   >r  ch3-vx0 sf@ mvp r@ ch3-m@ f*  ch3-vy0 sf@ mvp r@ 4 + ch3-m@ f* f+
   ch3-vz0 sf@ mvp r@ 8 + ch3-m@ f* f+  mvp r> 12 + ch3-m@ f+ ;
: ch3-pick-square ( x y -- sq )   \ the nearest square centre, within 50 pixels, or -1
   gl-size {: mx my pw ph | best bd :}
   -1 to best  2500 to bd
   8 0 do 8 0 do
      i j >sq ch3-sq-xz ch3-vz0 sf! ch3-vx0 sf!  0.05e ch3-vy0 sf!
      0 ch3-clip 3 ch3-clip f/ 1e f+ 2e f/ pw s>f f* f>s  mx -  dup *
      1 ch3-clip 3 ch3-clip f/ fnegate 1e f+ 2e f/ ph s>f f* f>s  my -  dup *  +
      dup bd < if to bd i j >sq to best else drop then
   loop loop best ;

( ---- Keys and the mouse ---- )
create ch3-was 256 allot   ch3-was 256 erase
: ch3-just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and ch3-was + 2dup c@ 0= and >r c! r> ;
0 value ch3-held   0 value ch3-dragged   0 value ch3-press-x   0 value ch3-press-y   0 value ch3-last-x   0 value ch3-last-y
: ch3-mouse ( -- )
   LEFT-BUTTON pressed? if
      ch3-held 0= if mouse-x dup to ch3-press-x to ch3-last-x  mouse-y dup to ch3-press-y to ch3-last-y  0 to ch3-dragged  -1 to ch3-held then
      mouse-x ch3-press-x - abs mouse-y ch3-press-y - abs + 8 > if -1 to ch3-dragged then
      ch3-dragged if
         mouse-x ch3-last-x - s>f 0.01e f* ch3-yaw sf@ f+ ch3-yaw sf!
         mouse-y ch3-last-y - s>f 0.01e f* ch3-pitch sf@ f+  1.5e fmin  0.2e fmax  ch3-pitch sf!
      then
      mouse-x to ch3-last-x  mouse-y to ch3-last-y
   else
      ch3-held ch3-dragged 0= and if
         kbd-off  ch3-press-x ch3-press-y ch3-pick-square dup 0< if drop else click then
      then
      0 to ch3-held
   then ;
: ch3-first-view ( -- )   0e ch3-yaw sf!  0.9e ch3-pitch sf! ;
: ch3-keys ( -- )
   [char] n ch3-just if restart then
   [char] u ch3-just if take-back then
   [char] f ch3-just if change-sides then
   [char] t ch3-just if two-players then
   [char] v ch3-just if ch3-first-view then
   7 1 do [char] 0 i + ch3-just if i to level then loop
   [char] q ch3-just if queen to promote-to then   [char] r ch3-just if rook to promote-to then
   [char] b ch3-just if bishop to promote-to then  [char] k ch3-just if knight to promote-to then
   key-left ch3-just if -1 0 cursor-move then
   key-right ch3-just if 1 0 cursor-move then
   key-up ch3-just if 0 -1 cursor-move then
   key-down ch3-just if 0 1 cursor-move then
   32 ch3-just if kbd-play then
   \ a d w s turn the board while held (z for w on a French keyboard)
   [char] a pressed? if ch3-yaw sf@ 0.03e f- ch3-yaw sf! then
   [char] d pressed? if ch3-yaw sf@ 0.03e f+ ch3-yaw sf! then
   [char] w pressed? [char] z pressed? or if ch3-pitch sf@ 0.02e f- 0.2e fmax ch3-pitch sf! then
   [char] s pressed? if ch3-pitch sf@ 0.02e f+ 1.5e fmin ch3-pitch sf! then ;

: ch3-ignore ( capture? -- ) drop ;
: ch3-changed ( -- )   -1 to ch3-dirty ;
' ch3-ignore is moved   ' ch3-changed is changed   \ the two words of chess_play.fs
: ch3-think-now ( -- )   computer-plays  0 to ch3-thinking  -1 to ch3-dirty ;
: ch3-step ( -- )
   events
   ch3-mouse ch3-keys
   ch3-thinking if ch3-think-now else computer-turn? if -1 to ch3-thinking  -1 to ch3-dirty then then
   ch3-draw gl-flip ;
: chess-3d ( -- )
   ch3-win-w ch3-win-h gl-screen  s" Chess in 3D" title
   scene-program
   ch3-first-view  restart
   begin ch3-step key-esc pressed? quit? or until
   gl-close ;

[defined] chess-no-run [if] [else]
ticks chess-seed !
chess-3d bye
[then]

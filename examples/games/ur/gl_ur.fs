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
\ The Royal Game of Ur in 3D with the opengl words (OpenGL ES 3.0 through SDL2,
\ WebGL 2 in the page gl_ur.html), against the computer: the engine of ur.fs,
\ the game of ur_play.fs, and the drawings of ur_art.fs laid flat on the
\ squares.
\   lugforth examples/games/ur/gl_ur.fs
\ Space (or a click anywhere) rolls; then click a lit piece, or the square
\ with a dot of the same colour. Drag to turn the board. The menu
\ button (three bars) does all the rest, so that a phone or a tablet
\ needs no keyboard.
\   n  a new game        u  take back your choice     f  change sides
\   t  two players, or against the computer again     1 to 4  the level
\   h  the lights        b  another board             m  mirrored
\   o  the options     i  pieces small or piled     r  the rules
\   g  the rules of play: Finkel, Masters, Blitz (a new game) (r, space or a click turns the page, esc closes them)
\   arrows  a cursor on the board, space clicks its cell
\   a d w s (q z)  turn  v  the first view            esc  quit
\ Every word of this file starts with ur3-, so that none hides a word of the
\ files it includes.

opengl
include ur.fs
include ur_play.fs
include ur_art.fs
include ../../graphics/gl_scene.fs
include ../../graphics/small_font.fs

720 constant ur3-win-w   540 constant ur3-win-h
0.36e fconstant ur3-cell                     \ the side of a square
fvariable ur3-yaw   fvariable ur3-pitch
0 value ur3-hints-off
-1 value ur3-dirty-board   -1 value ur3-dirty   -1 value ur3-dirty-text
0 value ur3-due                              \ when the computer plays, 0: none waiting

( ---- Corners: place, normal, colour, 9 floats as in gl_scene.fs ---- )
30000 constant ur3-max    \ the board is the largest mesh, some 20000
create ur3-mesh ur3-max corner-size * allot
ur3-mesh value ur3-pen
0 value ur3-tint
fvariable ur3-nx   fvariable ur3-ny   fvariable ur3-nz
: ur3-f>pen ( F: r -- )   ur3-pen sf!  sfloat +to ur3-pen ;
: ur3-full? ( -- f )   ur3-pen ur3-mesh - ur3-max 6 - corner-size * > ;
: ur3-corner ( F: x y z -- )   \ with the normal and the colour of now
   frot ur3-f>pen  fswap ur3-f>pen  ur3-f>pen
   ur3-nx sf@ ur3-f>pen  ur3-ny sf@ ur3-f>pen  ur3-nz sf@ ur3-f>pen
   ur3-tint 16 rshift 255 and s>f 255e f/ ur3-f>pen
   ur3-tint 8 rshift 255 and s>f 255e f/ ur3-f>pen
   ur3-tint 255 and s>f 255e f/ ur3-f>pen ;
: ur3-up ( -- )   \ flat faces: full colour, however the board is turned
   0e ur3-nx sf!  1e ur3-ny sf!  0e ur3-nz sf! ;

( ---- Points and triangles ---- )
create ur3-pts 64 3 * sfloats allot
: ur3-p! ( i F: x y z -- )
   3 * sfloats ur3-pts + >r  r@ 2 sfloats + sf!  r@ sfloat+ sf!  r> sf! ;
: ur3-p@ ( i c -- F: r )   swap 3 * + sfloats ur3-pts + sf@ ;
: ur3-out ( i -- )   >r r@ 0 ur3-p@ r@ 1 ur3-p@ r> 2 ur3-p@ ur3-corner ;
fvariable ur3-ux   fvariable ur3-uy   fvariable ur3-uz
fvariable ur3-vx   fvariable ur3-vy   fvariable ur3-vz
: ur3-tri {: a b c :}   \ counter-clockwise from outside: its normal is made
   ur3-full? if exit then
   b 0 ur3-p@ a 0 ur3-p@ f- ur3-ux sf!  b 1 ur3-p@ a 1 ur3-p@ f- ur3-uy sf!
   b 2 ur3-p@ a 2 ur3-p@ f- ur3-uz sf!
   c 0 ur3-p@ a 0 ur3-p@ f- ur3-vx sf!  c 1 ur3-p@ a 1 ur3-p@ f- ur3-vy sf!
   c 2 ur3-p@ a 2 ur3-p@ f- ur3-vz sf!
   ur3-uy sf@ ur3-vz sf@ f*  ur3-uz sf@ ur3-vy sf@ f* f-  ur3-nx sf!
   ur3-uz sf@ ur3-vx sf@ f*  ur3-ux sf@ ur3-vz sf@ f* f-  ur3-ny sf!
   ur3-ux sf@ ur3-vy sf@ f*  ur3-uy sf@ ur3-vx sf@ f* f-  ur3-nz sf!
   a ur3-out b ur3-out c ur3-out ;
: ur3-quad {: a b c d :}   a b c ur3-tri  a c d ur3-tri ;

( ---- Solids ---- )
fvariable ur3-bx   fvariable ur3-by   fvariable ur3-bz
fvariable ur3-hx   fvariable ur3-hy   fvariable ur3-hz
: ur3-box ( F: cx cy cz hx hy hz -- )
   ur3-hz sf! ur3-hy sf! ur3-hx sf!  ur3-bz sf! ur3-by sf! ur3-bx sf!
   8 0 do
      ur3-bx sf@ ur3-hx sf@ i 1 and if f+ else f- then
      ur3-by sf@ ur3-hy sf@ i 2 and if f+ else f- then
      ur3-bz sf@ ur3-hz sf@ i 4 and if f+ else f- then
      i ur3-p!
   loop
   2 6 7 3 ur3-quad   0 1 5 4 ur3-quad   1 3 7 5 ur3-quad
   0 4 6 2 ur3-quad   4 5 7 6 ur3-quad   0 2 3 1 ur3-quad ;
14 constant ur3-ns
fvariable ur3-cx   fvariable ur3-cy   fvariable ur3-cz
fvariable ur3-cr   fvariable ur3-ch
: ur3-round ( i -- F: x z )   \ the point i of the circle of radius cr
   s>f ur3-ns s>f f/ 6.2831853e f* fsincos
   ur3-cr sf@ f* ur3-cx sf@ f+  fswap  ur3-cr sf@ f* ur3-cz sf@ f+ ;
fvariable ur3-tx   fvariable ur3-tz
: ur3-cylinder ( F: cx cy cz r h -- )   \ up from cy, no bottom
   ur3-ch sf! ur3-cr sf! ur3-cz sf! ur3-cy sf! ur3-cx sf!
   ur3-ns 0 do
      i ur3-round ur3-tz sf! ur3-tx sf!
      ur3-tx sf@ ur3-cy sf@ ur3-tz sf@ i ur3-p!
      ur3-tx sf@ ur3-cy sf@ ur3-ch sf@ f+ ur3-tz sf@ i ur3-ns + ur3-p!
   loop
   ur3-cx sf@ ur3-cy sf@ ur3-ch sf@ f+ ur3-cz sf@ ur3-ns 2* ur3-p!
   ur3-ns 0 do
      i  i ur3-ns +  i 1+ ur3-ns mod ur3-ns +  i 1+ ur3-ns mod  ur3-quad
      ur3-ns 2*  i 1+ ur3-ns mod ur3-ns +  i ur3-ns +  ur3-tri
   loop ;

( ---- The drawings of ur_art.fs, flat at a height ---- )
\ art-at 0 0 48: a point of a drawing is then 16 times its units. Each shape
\ goes a little above the one before, as on paper.
fvariable ur3-ox   fvariable ur3-oz   fvariable ur3-layer
: ur3-art-xz ( x y -- F: x z )
   s>f ur3-cell f* 768e f/ ur3-oz sf@ f+  s>f ur3-cell f* 768e f/ ur3-ox sf@ f+
   fswap ;
: ur3-lift ( -- )   ur3-layer sf@ 0.00002e f+ ur3-layer sf! ;   \ flat to the eye, above to the depth test
: ur3-poly-point {: a i :}
   a i 2* cells + @  a i 2* 1+ cells + @  ur3-art-xz  ( F: x z )
   ur3-layer sf@ fswap  i ur3-p! ;
: ur3-art-poly ( a n rgb -- )
   to ur3-tint  ur3-up  ur3-lift
   {: a n :}
   n 0 ?do a i ur3-poly-point loop
   n 2 - 0 ?do
      ur3-full? if leave then
      0 ur3-out  i 1+ ur3-out  i 2 + ur3-out
   loop ;
: ur3-art-circle {: x y r rgb :}
   rgb to ur3-tint  ur3-up  ur3-lift
   x y ur3-art-xz ur3-cz sf! ur3-cx sf!
   r s>f ur3-cell f* 768e f/ ur3-cr sf!
   ur3-full? if exit then
   ur3-cx sf@ ur3-layer sf@ ur3-cz sf@ 0 ur3-p!
   ur3-ns 0 do
      i ur3-round ur3-tz sf! ur3-tx sf!
      ur3-tx sf@ ur3-layer sf@ ur3-tz sf@ i 1+ ur3-p!
   loop
   ur3-ns 0 do
      ur3-full? if leave then
      0 ur3-out  i 1+ ur3-out  i 1+ ur3-ns mod 1+ ur3-out
   loop ;
' ur3-art-poly is art-poly
' ur3-art-circle is art-circle

( ---- Where things are ---- )
: ur3-x ( sx -- F: x )   s>f 3.5e f- ur3-cell f* ;
: ur3-z ( sy -- F: z )   s>f 1e f- ur3-cell f* ;
: ur3-place ( col row -- F: x z )   screen-cell  swap ur3-x ur3-z ;
: ur3-at ( col row -- )   ur3-place ur3-oz sf! ur3-ox sf!  0 0 48 art-at ;
: ur3-on-board? ( col row -- f )   1 = if drop -1 exit then  dup 4 < swap 5 > or ;
0.004e fconstant ur3-top      \ the face of a square
0.052e fconstant ur3-thick    \ a piece
0.3e fconstant ur3-deep       \ the board: nearly as high as a square is wide
-0.302e fconstant ur3-floor   \ the table, under it
: ur3-ground ( col row -- F: y )   \ where a thing stands in that cell
   ur3-on-board? if ur3-top else ur3-floor then ;
fvariable ur3-dx   fvariable ur3-dz
: ur3-die-place ( i p -- F: x z )   \ by the side p
   on-top? if -2.25e else 2.25e then ur3-cell f*  ur3-dz sf!
   s>f 0.8e f* 3.4e f- ur3-cell f*  ur3-dz sf@ ;

( ---- The board: made again only for another board or a mirror ---- )
: ur3-block ( F: cx cz hx hz -- )   \ under the frame
   ur3-hz sf! ur3-hx sf! ur3-cz sf! ur3-cx sf!
   ur3-cx sf@  ur3-deep -0.5e f* 0.001e f-  ur3-cz sf@
   ur3-hx sf@  ur3-deep 0.5e f*  ur3-hz sf@  ur3-box ;

( ---- The sides, inlaid as on the board of the British Museum ---- )
fvariable ur3-wx0  fvariable ur3-wz0  fvariable ur3-wdx  fvariable ur3-wdz
fvariable ur3-wox  fvariable ur3-woz  fvariable ur3-out-by
: ur3-wall-point {: t h i :}   \ t units along the wall, h hundredths of its height
   ur3-wx0 sf@ ur3-wdx sf@ t s>f f* f+  ur3-wox sf@ ur3-out-by sf@ f* f+
   ur3-deep h s>f f* 100e f/ fnegate
   ur3-wz0 sf@ ur3-wdz sf@ t s>f f* f+  ur3-woz sf@ ur3-out-by sf@ f* f+
   i ur3-p! ;
: ur3-panel {: t0 t1 h0 h1 rgb :}
   rgb to ur3-tint
   t0 h0 0 ur3-wall-point  t1 h0 1 ur3-wall-point
   t1 h1 2 ur3-wall-point  t0 h1 3 ur3-wall-point
   ur3-full? if exit then  0 ur3-out 1 ur3-out 2 ur3-out  0 ur3-out 2 ur3-out 3 ur3-out ;
\ an eye lying, pointed at both ends: two arcs of parabola, w units each way
\ along the wall, h hundredths of its height up and down the middle m
: ur3-arc ( i -- x y )   \ x in 16ths of w, y in 16ths of h
   case 0 of -16 0 endof  1 of -11 8 endof  2 of -6 14 endof  3 of 0 16 endof
        4 of 6 14 endof   5 of 11 8 endof   6 of 16 0 endof  7 of 11 -8 endof
        8 of 6 -14 endof  9 of 0 -16 endof  10 of -6 -14 endof
        drop -11 -8 0
   endcase ;
: ur3-lens {: t w m h rgb | x y :}
   rgb to ur3-tint
   12 0 do
      i ur3-arc to y to x
      t x w * 16 / +  m y h * 16 / -  i ur3-wall-point
   loop
   ur3-full? if exit then
   11 1 do  0 ur3-out i ur3-out i 1+ ur3-out  loop ;
: ur3-out! ( i -- )   s>f 0.0001e f* ur3-out-by sf! ;   \ the layer of a shape
: ur3-ivory ( -- rgb )   bw? if $ffffff else $e8d6b0 then ;
: ur3-bone ( -- rgb )   bw? if $e4e4e4 else $d8c49c then ;
: ur3-red ( -- rgb )   bw? if $707070 else $8a3a28 then ;
: ur3-gold ( -- rgb )   bw? if $b8b8b8 else $c8882c then ;
: ur3-eye-panel {: t :}   \ t the middle of an ivory plate
   1 ur3-out!  t 18 - t 18 + 16 96 ur3-ivory ur3-panel
   2 ur3-out!  t 17 56 34 line-col ur3-lens
   3 ur3-out!  t 15 56 29 ur3-ivory ur3-lens
   4 ur3-out!  t 12 57 21 line-col ur3-lens
   5 ur3-out!  t 10 57 16 ur3-ivory ur3-lens
   6 ur3-out!  t 4 57 11 blue-col ur3-lens ;
: ur3-strips {: len | n per t a :}   \ red, ivory, an eye, ivory, and again; gold above
   1 ur3-out!  0 len 2 12 ur3-gold ur3-panel
   len 64 / 1 max to n   len 9 - n / to per
   n 0 ?do
      i per * to t
      per 9 - 2/ t 9 + + to a
      1 ur3-out!
      t t 9 + 16 96 ur3-red ur3-panel
      t 10 + a 19 - 16 96 ur3-bone ur3-panel
      a ur3-eye-panel
      a 19 + t per + 1- 16 96 ur3-bone ur3-panel
   loop
   1 ur3-out!  len 9 - len 16 96 ur3-red ur3-panel ;
: ur3-middle {: len | a :}   \ the short sides between the blocks: brown around the eye, as on the board
   1 ur3-out!  0 len 2 12 ur3-gold ur3-panel
   len 2/ to a
   0 a 27 - 16 96 ur3-red ur3-panel
   a 26 - a 19 - 16 96 ur3-bone ur3-panel
   a ur3-eye-panel
   1 ur3-out!
   a 19 + a 26 + 16 96 ur3-bone ur3-panel
   a 27 + len 16 96 ur3-red ur3-panel ;
: ur3-u ( u -- F: x )   s>f 48e f/ 4e f- ur3-cell f* ;
: ur3-v ( v -- F: z )   s>f 48e f/ 1.5e f- ur3-cell f* ;
: ur3-wall {: u0 v0 u1 v1 ox oz | len :}   \ from one corner to the other, facing ox oz
   u1 u0 - abs v1 v0 - abs max to len
   u0 ur3-u ur3-wx0 sf!  v0 ur3-v ur3-wz0 sf!
   u1 u0 - s>f len s>f f/ ur3-cell f* 48e f/ ur3-wdx sf!
   v1 v0 - s>f len s>f f/ ur3-cell f* 48e f/ ur3-wdz sf!
   ox s>f ur3-wox sf!  oz s>f ur3-woz sf!
   ox s>f ur3-nx sf!  0.2e ur3-ny sf!  oz s>f ur3-nz sf!
   len 100 < if len ur3-middle else len ur3-strips then ;
: ur3-walls {: u0 v0 u1 v1 :}   \ the four sides of a block
   u0 v1 u1 v1 0 1 ur3-wall   u0 v0 u1 v0 0 -1 ur3-wall
   u0 v0 u0 v1 -1 0 ur3-wall  u1 v0 u1 v1 1 0 ur3-wall ;
: ur3-sides ( -- )
   board-style 1 = board-style 2 = or if exit then   \ plain boards, plain sides
   -7 -7 199 151 ur3-walls  281 -7 391 151 ur3-walls   \ on the faces of the blocks
   199 103 281 103 0 1 ur3-wall  199 41 281 41 0 -1 ur3-wall ;   \ between the faces of the blocks

: ur3-draw-square ( col row -- )
   2dup ur3-on-board? 0= if 2drop exit then
   2dup ur3-at
   3 style@ to ur3-tint
   ur3-ox sf@ 0e ur3-oz sf@  ur3-cell 0.49e f* 0.0038e fover ur3-box
   ur3-top ur3-layer sf!  art-square ;
: ur3-board-mesh ( -- )
   $6a4a32 to ur3-tint
   0e ur3-floor 0.028e f- 0e  1.75e 0.028e 1.12e ur3-box
   3 style@ to ur3-tint
   -2e ur3-cell f*  0e  2.1e ur3-cell f*  1.6e ur3-cell f*  ur3-block
   3e ur3-cell f*  0e  1.1e ur3-cell f*  1.6e ur3-cell f*  ur3-block
   1e ur3-cell f*  0e  1.1e ur3-cell f*  0.62e ur3-cell f*  ur3-block
   ur3-sides
   \ the frame drawn in units from the top left of the board
   -4e ur3-cell f* ur3-ox sf!  -1.5e ur3-cell f* ur3-oz sf!
   -0.0009e ur3-layer sf!  0 0 48 art-frame
   3 0 do 8 0 do i j ur3-draw-square loop loop ;

( ---- The pieces, the lights and the dice ---- )
fvariable ur3-px   fvariable ur3-py   fvariable ur3-pz
create ur3-dot-x 0 , -1 , 1 , 0 , 0 ,   create ur3-dot-z 0 , 0 , 0 , -1 , 1 ,
fvariable ur3-small   1e ur3-small sf!
: ur3-part ( F: share -- F: r )   ur3-cell f*  ur3-small sf@ f* ;
: ur3-man {: p :} ( p -- ) ( F: x y z -- )   \ a disc with its five dots
   ur3-pz sf! ur3-py sf! ur3-px sf!
   p 0> if $3a2a1c else $0c0a0c then to ur3-tint
   ur3-px sf@ ur3-py sf@ ur3-pz sf@  0.37e ur3-part  ur3-thick 0.7e f*  ur3-cylinder
   p 0> if $fbf7ec else $2e2830 then to ur3-tint
   ur3-px sf@ ur3-py sf@ ur3-pz sf@  0.33e ur3-part  ur3-thick  ur3-cylinder
   p 0> if $181008 else $e8dcc0 then to ur3-tint
   5 0 do
      ur3-px sf@ ur3-dot-x i cells + @ s>f 0.16e ur3-part f* f+
      ur3-py sf@ ur3-thick f+
      ur3-pz sf@ ur3-dot-z i cells + @ s>f 0.16e ur3-part f* f+
      0.055e ur3-part  0.003e  ur3-cylinder
   loop ;
: ur3-beside ( col p k -- F: x z )   \ k hundredths of a square out of the middle row
   {: col p k :}
   col p own-row ur3-place
   k p on-top? if negate then s>f 100e f/ ur3-cell f* f+ ;
0 value ur3-stacked        \ the pieces waiting and out: small ones, or a stack
: ur3-stack {: p n col | out :}   \ full size, two stacks, four then three
   p on-top? if 8 else 0 then to out
   n 0 ?do   \ each a little further out than the one under it, to be counted
      col p  i 4 / 138 * i 4 mod 22 * + out +  ur3-beside  ur3-oz sf! ur3-ox sf!
      ur3-ox sf@  ur3-floor ur3-thick i 4 mod s>f f* f+  ur3-oz sf@  p ur3-man
   loop ;
: ur3-pile {: p n col | out :}   \ waiting or out: off the board, small two by four
   ur3-stacked if p n col ur3-stack exit then
   0.42e ur3-small sf!
   p on-top? if 30 else -15 then to out   \ behind, the bridge hides the near ones
   n 0 ?do
      col p  i 2/ 33 * out +  ur3-beside
      fswap  i 1 and 2* 1- s>f 0.17e ur3-cell f* f* f+  fswap
      ur3-oz sf! ur3-ox sf!
      ur3-ox sf@  ur3-floor  ur3-oz sf@  p ur3-man
   loop
   1e ur3-small sf! ;
: ur3-men {: p :}
   out-place 1 do
      p i at@ if
         p i place-col p i place-row ur3-place ur3-oz sf! ur3-ox sf!
         ur3-ox sf@  ur3-top  ur3-oz sf@  p ur3-man
      then
   loop
   p  p 0 at@  start-col ur3-pile   p  p out-place at@  out-col ur3-pile ;
: ur3-taken? ( col row -- f )   \ a piece stands there
   {: col row | n :}
   1 col row cell-place to n
   n 0> n out-place < and if 1 n at@ if -1 exit then then
   -1 col row cell-place to n
   n 0> n out-place < and if -1 n at@ if -1 exit then then
   0 ;
: ur3-light {: col row | k c :}
   col row target to k
   k 0= ur3-hints-off or if exit then
   col row move-rank move-colour to c
   col row ur3-at
   col row ur3-taken? k 2 = and if ur3-top ur3-thick f+ 0.006e f+ else col row ur3-ground 0.026e f+ then
   ur3-layer sf!
   k 1 = if c art-corners else 0 0 22 line-col dsc  0 0 18 c dsc then ;
: ur3-lights   3 0 do 8 0 do i j ur3-light loop loop ;
: ur3-cursor
   cursor? 0= if exit then
   kbd-col kbd-row 2dup ur3-at  ur3-ground 0.03e f+ ur3-layer sf!  art-cursor ;
: ur3-last
   last-to 0< last-to out-place = or if exit then
   last-side last-to place-col  last-side last-to place-row  ur3-at
   ur3-top 0.024e f+ ur3-layer sf!  $ff8020 art-mark ;

\ a die: three corners on the table, one up
create ur3-die-x 0e sf, 0.866e sf, -0.866e sf, 0e sf,
create ur3-die-y 0e sf, 0e sf, 0e sf, 1.3e sf,
create ur3-die-z -1e sf, 0.5e sf, 0.5e sf, 0e sf,
fvariable ur3-dr   fvariable ur3-dcx   fvariable ur3-dcz
: ur3-die-point {: k i :}   \ the corner k into the point i
   k sfloats ur3-die-x + sf@ ur3-dr sf@ f* ur3-dcx sf@ f+
   k sfloats ur3-die-y + sf@ ur3-dr sf@ f* ur3-floor f+
   k sfloats ur3-die-z + sf@ ur3-dr sf@ f* ur3-dcz sf@ f+
   i ur3-p! ;
: ur3-tetra ( -- )   \ of the points 0 to 3
   0 2 3 ur3-tri  2 1 3 ur3-tri  1 0 3 ur3-tri  0 1 2 ur3-tri ;
\ The marks are a colour of the stone, not a cap: they hardly leave the faces,
\ and are drawn flat so that every one has the same colour.
fvariable ur3-share   fvariable ur3-puff
: ur3-mix ( i c -- F: r )   \ ur3-share of the way from the tip (point 4) to point i
   >r r@ ur3-p@  4 r@ ur3-p@ f-  ur3-share sf@ f*  4 r> ur3-p@ f+ ;
: ur3-swell {: i :}   \ the point i just off the middle of the die
   i 0 ur3-p@ ur3-dcx sf@ f- ur3-puff sf@ f* ur3-dcx sf@ f+
   i 1 ur3-p@ ur3-floor f- ur3-dr sf@ 0.325e f* f- ur3-puff sf@ f*
   ur3-floor f+ ur3-dr sf@ 0.325e f* f+
   i 2 ur3-p@ ur3-dcz sf@ f- ur3-puff sf@ f* ur3-dcz sf@ f+  i ur3-p! ;
: ur3-face {: a b c :}   \ a triangle in its plain colour, seen from both sides
   ur3-full? if exit then
   ur3-up  a ur3-out b ur3-out c ur3-out  a ur3-out c ur3-out b ur3-out ;
: ur3-tip {: k | n :}   \ the end of the corner k, up to ur3-share of its edges
   k 4 ur3-die-point
   0 to n
   4 0 do
      i k <> if
         i 5 ur3-die-point
         5 0 ur3-mix  5 1 ur3-mix  5 2 ur3-mix  n ur3-p!  n 1+ to n
      then
   loop
   4 0 ur3-p@  4 1 ur3-p@  4 2 ur3-p@  3 ur3-p!
   4 0 do i ur3-swell loop
   0 1 3 ur3-face  1 2 3 ur3-face  2 0 3 ur3-face ;
\ A light line along the edges of the three faces seen: a dark die seen from
\ some angles would else be a flat patch.
: ur3-lerp {: i j c :}   ( i j c -- F: r ) \ ur3-share of the way from point i to j
   j c ur3-p@  i c ur3-p@ f-  ur3-share sf@ f*  i c ur3-p@ f+ ;
: ur3-rim {: a b c :}   \ along the edge a b of the face a b c
   a 0 ur3-die-point  b 1 ur3-die-point  c 2 ur3-die-point
   1 2 0 ur3-lerp  1 2 1 ur3-lerp  1 2 2 ur3-lerp  3 ur3-p!
   0 2 0 ur3-lerp  0 2 1 ur3-lerp  0 2 2 ur3-lerp  4 ur3-p!
   0 ur3-swell  1 ur3-swell  3 ur3-swell  4 ur3-swell
   0 1 3 ur3-face  0 3 4 ur3-face ;
: ur3-face-rims {: a b c :}   a b c ur3-rim  b c a ur3-rim  c a b ur3-rim ;
: ur3-rims ( -- )
   0.022e ur3-share sf!  1.003e ur3-puff sf!
   0 2 3 ur3-face-rims  2 1 3 ur3-face-rims  1 0 3 ur3-face-rims ;
: ur3-die {: d p ghost up | a b :}
   d p ur3-die-place ur3-dcz sf! ur3-dcx sf!
   ur3-cell 0.36e f* ur3-dr sf!
   4 0 do i i ur3-die-point loop
   ghost if $8a8a92 else $34343e then to ur3-tint
   ur3-tetra
   ghost if $a2a2aa else $60606e then to ur3-tint  ur3-rims
   ghost if exit then
   4 0 do i i ur3-die-point loop   \ the rims used the points
   d 3 mod to a
   up if 3 to b else a 1+ 3 mod to b  a 2 + 3 mod to a then
   $e4e4ea to ur3-tint  0.36e ur3-share sf!  1.004e ur3-puff sf!
   a ur3-tip  b ur3-tip
   up ur3-hints-off 0= and if   \ with the lights, the top of the white one green
      0 move-colour to ur3-tint  0.17e ur3-share sf!  1.012e ur3-puff sf!
      3 ur3-tip
   then ;
: ur3-ask? ( -- f )   need-roll? computer-turn? 0= and ;
: ur3-dice   \ empty before the first roll, and then only for a human
   dice-side 0=  computer-turn? and if exit then
   dice# 0 do
      i dice-owner  dice-side 0=  dice-mask i rshift 1 and  ur3-die
   loop ;
: ur3-things-mesh ( -- )
   1 ur3-men  -1 ur3-men  ur3-last  ur3-lights  ur3-cursor  ur3-dice ;

: ur3-vertex r|
layout(location = 0) in vec3 place;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec3 tint;
uniform mat4 mvp;
uniform mat4 model;
out vec3 shade;
void main() {
  vec3 n = normalize(mat3(model) * normal);
  float sun = max(dot(n, normalize(vec3(0.4, 0.7, 0.6))), 0.0);
  shade = tint * min(0.55 + 0.65 * sun, 1.0);
  gl_Position = mvp * vec4(place, 1.0);
}
| ;
: ur3-program ( -- )
   ur3-vertex fragment-shader gl-program to program
   program s" mvp" gl-uniform to u-mvp
   program s" model" gl-uniform to u-model ;

( ---- The camera ---- )
: ur3-turn-y {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 0 m!  a 10 m!  fdup fnegate a 2 m!  a 8 m! ;
: ur3-turn-x {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 5 m!  a 10 m!  fdup a 6 m!  fnegate a 9 m! ;
4.3e fconstant ur3-eye
\ The window may have any shape: the picture keeps its own (720 by 540), as
\ large as it goes, or the letters would be squeezed. ur3-fit scales the clip
\ space; ur3-screen works before it, in the points of the picture.
matrix ur3-fit   matrix ur3-shown
fvariable ur3-sx   fvariable ur3-sy   \ the share of the window the picture takes
: ur3-fitting ( -- )
   gl-size {: pw ph :}
   1e ur3-sx sf!  1e ur3-sy sf!
   pw ur3-win-h * ph ur3-win-w * > if
      ph ur3-win-w * s>f pw ur3-win-h * s>f f/ ur3-sx sf!
   else
      pw ur3-win-h * s>f ph ur3-win-w * s>f f/ ur3-sy sf!
   then
   ur3-fit m-identity  ur3-sx sf@ ur3-fit 0 m!  ur3-sy sf@ ur3-fit 5 m! ;
: ur3-cameras ( -- )
   ur3-fitting
   projection ur3-win-w ur3-win-h m-perspective
   ur3-yaw sf@ model ur3-turn-y
   ur3-pitch sf@ view-turn ur3-turn-x
   view-move m-identity  ur3-eye fnegate view-move 14 m!
   view-move view-turn view m*
   view model seen m*
   projection seen mvp m* ;
fvariable ur3-wx   fvariable ur3-wy   fvariable ur3-wz
: ur3-clip ( i -- F: c )
   sfloats mvp +  ur3-wx sf@ dup sf@ f*  ur3-wy sf@ dup 4 sfloats + sf@ f* f+
   ur3-wz sf@ dup 8 sfloats + sf@ f* f+  12 sfloats + sf@ f+ ;
: ur3-screen ( F: x y z -- ) ( -- sx sy )   \ in the pixels of the window
   ur3-wz sf! ur3-wy sf! ur3-wx sf!
   0 ur3-clip 3 ur3-clip f/ 1e f+ 2e f/ ur3-win-w s>f f* f>s
   1 ur3-clip 3 ur3-clip f/ fnegate 1e f+ 2e f/ ur3-win-h s>f f* f>s ;
fvariable ur3-qx   fvariable ur3-qz
: ur3-screen-cell {: col row :} ( col row -- sx sy )
   col row ur3-place ur3-qz sf! ur3-qx sf!
   ur3-qx sf@  col row ur3-ground  ur3-qz sf@ ur3-screen ;
: ur3-screen-die ( i p -- sx sy )
   ur3-die-place ur3-qz sf! ur3-qx sf!  ur3-qx sf@ ur3-floor ur3-qz sf@ ur3-screen ;

( ---- Text straight on the screen ---- )
: ur3-screen-corner ( x y -- )
   s>f ur3-win-h s>f f/ 2e f* 1e f- fnegate  s>f ur3-win-w s>f f/ 2e f* 1e f-
   fswap  -0.9e ur3-layer sf@ f- ur3-corner ;
0 value ur3-showing        \ 1 the presentation, 2 the rules
-1 value ur3-dirty-page
8 constant ur3-cards-max   \ a page of rules is more than one mesh holds
create ur3-card-buf ur3-cards-max cells allot  ur3-card-buf ur3-cards-max cells erase
create ur3-card-n ur3-cards-max cells allot
0 value ur3-cards
: ur3-flush   \ the mesh so far, sent; an empty one to go on
   ur3-cards ur3-cards-max >= if ur3-mesh to ur3-pen exit then
   ur3-cards cells ur3-card-buf + @ ?dup if gl-delete-buffer then
   ur3-pen ur3-mesh - {: n :}
   ur3-mesh n gl-buffer  ur3-cards cells ur3-card-buf + !
   n corner-size /  ur3-cards cells ur3-card-n + !
   ur3-cards 1+ to ur3-cards  ur3-mesh to ur3-pen ;
: ur3-room   ur3-showing ur3-full? and if ur3-flush then ;
: ur3-text-box {: x y w h :}
   ur3-room  ur3-full? if exit then
   ur3-layer sf@ 0.00002e f+ ur3-layer sf!
   x y ur3-screen-corner  x y h + ur3-screen-corner  x w + y h + ur3-screen-corner
   x y ur3-screen-corner  x w + y h + ur3-screen-corner  x w + y ur3-screen-corner ;
' ur3-text-box is small-box
2 value ur3-size
: ur3-say {: x y a n :}   x y a n ur3-size small-type  x n ur3-size small-width +  y ;
: ur3-side ( p -- a n )   0> if s" WHITE" else s" BLACK" then ;
: ur3-num ( x y n -- x' y )   0 <# #s #> ur3-say ;
: ur3-status
   3 to ur3-size  $f0e070 to ur3-tint
   outcome if
      12 12 outcome 1 = if 1 else -1 then ur3-side ur3-say s"  WINS!" ur3-say 2drop exit
   then
   12 12 side ur3-side ur3-say
   stuck? if s"  CANNOT MOVE - CLICK" ur3-say
   else computer-turn? if s"  THINKS" ur3-say
   else die 0< if s"  TO ROLL" ur3-say else s"  TO MOVE" ur3-say then then then 2drop
   last-lost if
      $ff8060 to ur3-tint  12 40 last-lost ur3-side ur3-say s"  LOST THE TURN" ur3-say 2drop
   then ;
: ur3-players
   2 to ur3-size  $f4f1de to ur3-tint
   computer if 12 64 s" YOU: " ur3-say computer negate ur3-side ur3-say
   else 12 64 s" TWO PLAYERS" ur3-say then
   s"   LEVEL " ur3-say  level ur3-num
   dice-side if s"   ROLLED " ur3-say  dice-mask mask>die ur3-num then 2drop ;
4 constant ur3-across          \ the panel of options: buttons in a row,
3 constant ur3-down            \ and rows of them
ur3-win-w ur3-across / constant ur3-bw
44 constant ur3-bh
ur3-bh 4 + constant ur3-step-y
56 constant ur3-mb                           \ the side of the menu button
ur3-win-h ur3-mb - 4 - constant ur3-by       \ the one button, at the bottom right
ur3-win-w ur3-mb - 4 - constant ur3-bx
ur3-by ur3-down ur3-step-y * - constant ur3-oy
0 value ur3-options
: ur3-yes$ ( f -- a n )   if s" ON" else s" OFF" then ;
create ur3-line 32 allot   0 value ur3-line#
: ur3-add ( a n -- )   dup >r ur3-line ur3-line# + swap cmove  r> ur3-line# + to ur3-line# ;
: ur3-with ( a n b m -- c k )   0 to ur3-line#  2swap ur3-add  ur3-add  ur3-line ur3-line# ;
: ur3-opt$ ( i -- a n )   \ the panel
   case
     0 of s" RULES" endof
     1 of s" NEW GAME" endof
     2 of s" UNDO" endof
     3 of computer if s" 2 PLAYERS" else s" 1 PLAYER" then endof
     4 of s" CHANGE SIDES" endof
     5 of s" LEVEL " level 0 <# #s #> ur3-with endof
     6 of s" NEXT BOARD" endof
     7 of s" MIRROR " mirrored ur3-yes$ ur3-with endof
     8 of s" LIGHTS " ur3-hints-off 0= ur3-yes$ ur3-with endof
     9 of s" FIRST VIEW" endof
     10 of ur3-stacked if s" PIECES PILED" else s" PIECES SMALL" then endof
     rules-name s"  RULES" ur3-with rot
   endcase ;
: ur3-button {: x y w a n :}
   $4a3a2c to ur3-tint  x 3 + y w 6 - ur3-bh ur3-text-box
   $f4f1de to ur3-tint  x w n 2 small-width - 2/ +  y 15 +  a n ur3-say 2drop ;
12 constant ur3-choices
: ur3-legend   2 to ur3-size
   $4a3a2c to ur3-tint  ur3-bx ur3-by ur3-mb ur3-mb ur3-text-box
   $f4f1de to ur3-tint
   3 0 do  ur3-bx 12 +  ur3-by 15 + i 11 * +  ur3-mb 24 -  4  ur3-text-box  loop
   ur3-options if
      ur3-choices 0 do
         i ur3-across mod ur3-bw *  i ur3-across / ur3-step-y * ur3-oy +  ur3-bw
         i ur3-opt$ ur3-button
      loop
   then ;
: ur3-centred {: a n x y :}   x n ur3-size small-width 2/ -  y a n ur3-say 2drop ;
: ur3-question   \ over the board: yes or no
   asking 0= if exit then
   $f0e070 to ur3-tint  136 186 448 168 ur3-text-box
   $2a1c12 to ur3-tint  140 190 440 160 ur3-text-box
   $f0e070 to ur3-tint  3 to ur3-size  question 360 214 ur3-centred
   ask-pick if
      $ffc818 to ur3-tint  ask-pick 1 = if 194 else 384 then 264 142 68 ur3-text-box
   then
   $c8bca8 to ur3-tint  200 270 130 56 ur3-text-box  390 270 130 56 ur3-text-box
   $2a1c12 to ur3-tint  s" YES" 265 287 ur3-centred  s" NO" 455 287 ur3-centred ;
: ur3-question-click {: x y :}   ( x y -- )   \ elsewhere: the question stays
   y 270 < y 326 > or if exit then
   x 200 < 0=  x 330 > 0=  and if -1 answer exit then
   x 390 < 0=  x 520 > 0=  and if 0 answer then ;
: ur3-text-mesh   -0.0e ur3-layer sf!  ur3-up
   ur3-status ur3-players ur3-legend ur3-question ;

: ur3-begin ( -- )   ur3-mesh to ur3-pen ;

( ---- The rules, the two pages of ur_art.fs over the whole window ---- )
\ The page is run twice: the drawings, then the letters over them.
0 value ur3-inking         \ 1 the letters, 0 the drawings
: ur3-page-mute {: a n rgb :} ;
: ur3-page-mute-circle {: x y r rgb :} ;
: ur3-page-point {: a i :}   \ a point in sixteenths of a pixel
   a i 2* cells + @ 16 /  a i 2* 1+ cells + @ 16 /  ur3-screen-corner ;
: ur3-page-poly {: a n rgb :}
   rgb to ur3-tint  ur3-up   ur3-layer sf@ 0.00002e f+ ur3-layer sf!
   n 2 - 0 ?do
      ur3-room
      a 0 ur3-page-point  a i 1+ ur3-page-point  a i 2 + ur3-page-point
   loop ;
create ur3-fan 16 cells allot
: ur3-page-circle {: x y r rgb :}   \ an octagon
   x r - ur3-fan !  y r 106 256 */ - ur3-fan cell+ !
   x r 106 256 */ - ur3-fan 2 cells + !  y r - ur3-fan 3 cells + !
   x r 106 256 */ + ur3-fan 4 cells + !  y r - ur3-fan 5 cells + !
   x r + ur3-fan 6 cells + !  y r 106 256 */ - ur3-fan 7 cells + !
   x r + ur3-fan 8 cells + !  y r 106 256 */ + ur3-fan 9 cells + !
   x r 106 256 */ + ur3-fan 10 cells + !  y r + ur3-fan 11 cells + !
   x r 106 256 */ - ur3-fan 12 cells + !  y r + ur3-fan 13 cells + !
   x r - ur3-fan 14 cells + !  y r 106 256 */ + ur3-fan 15 cells + !
   ur3-fan 8 rgb ur3-page-poly ;
: ur3-page-text {: a n x y rgb :}   \ x y in points, two pixels each
   ur3-inking 0= if exit then
   rgb to ur3-tint  ur3-up   x 2* y 2* a n 2 small-type ;
' ur3-page-text is art-text
: ur3-page   \ the page shown, in points of two pixels
   ur3-win-w 2/  ur3-showing 1 = if
      $f4f1de 2 intro-page  s" CLICK FOR THE RULES"
   else
      ur3-win-h 2/ $f4f1de 2 rules-page  rules-footer$
   then
   8  ur3-win-h 2/ 12 -  $8890b0 ur3-page-text ;
: ur3-page-build   \ the drawings, then the letters over them
   0 to ur3-cards  ur3-begin  0e ur3-layer sf!
   ['] ur3-page-poly is art-poly  ['] ur3-page-circle is art-circle
   0 to ur3-inking  ur3-page
   ['] ur3-art-poly is art-poly  ['] ur3-art-circle is art-circle
   1 to ur3-inking  0.03e ur3-layer sf!
   ['] ur3-page-mute is art-poly  ['] ur3-page-mute-circle is art-circle  ur3-page
   ['] ur3-art-poly is art-poly  ['] ur3-art-circle is art-circle
   ur3-flush ;

( ---- Drawing ---- )
create ur3-night 4 sfloats allot
0.16e ur3-night sf!  0.12e ur3-night 4 + sf!  0.09e ur3-night 8 + sf!  1e ur3-night 12 + sf!
0 value ur3-board-buf   0 value ur3-board-n
0 value ur3-things-buf  0 value ur3-things-n
0 value ur3-text-buf    0 value ur3-text-n
: ur3-card {: old | n :} ( old -- buffer n )
   old if old gl-delete-buffer then
   ur3-pen ur3-mesh - to n  ur3-mesh n gl-buffer  n corner-size / ;
matrix ur3-flat
: ur3-flat-matrices   \ for what is laid on the picture itself
   ur3-flat m-identity  u-mvp ur3-fit gl-matrix  u-model ur3-flat gl-matrix ;
: ur3-draw-page
   ur3-night gl-clear  scene-use
   ur3-dirty-page if ur3-page-build 0 to ur3-dirty-page then
   ur3-fitting  ur3-flat-matrices
   ur3-cards 0 ?do
      i cells ur3-card-buf + @  i cells ur3-card-n + @  corners-of
   loop ;
: ur3-draw
   ur3-showing if ur3-draw-page exit then
   ur3-cameras  ur3-night gl-clear  scene-use
   ur3-dirty-board if
      ur3-begin ur3-board-mesh ur3-board-buf ur3-card to ur3-board-n to ur3-board-buf
      0 to ur3-dirty-board
   then
   ur3-dirty if
      ur3-begin ur3-things-mesh ur3-things-buf ur3-card to ur3-things-n to ur3-things-buf
      0 to ur3-dirty
   then
   ur3-dirty-text if
      ur3-begin ur3-text-mesh ur3-text-buf ur3-card to ur3-text-n to ur3-text-buf
      0 to ur3-dirty-text
   then
   ur3-fit mvp ur3-shown m*  u-mvp ur3-shown gl-matrix
   ur3-board-buf ur3-board-n corners-of
   ur3-things-buf ur3-things-n corners-of
   ur3-flat-matrices
   ur3-text-buf ur3-text-n corners-of ;

( ---- The game ---- )
: ur3-changed ( -- )
   asking if 0 to ur3-showing  0 to ur3-options then
   -1 to ur3-dirty  -1 to ur3-dirty-text  0 to ur3-due ;
: ur3-moved ( kind -- )   drop ;
' ur3-changed is changed   ' ur3-moved is moved
: ur3-roll ( -- )
   stuck? if pass-turn exit then
   computer-turn? 0= if roll-it then ;
: ur3-rules ( n -- )   to ur3-showing  -1 to ur3-dirty-page  0 to ur3-due ;
: ur3-next-page ( -- )   ur3-showing 1 = if 2 else 0 then ur3-rules ;
: ur3-first-view ( -- )   0e ur3-yaw sf!  0.95e ur3-pitch sf!  -1 to ur3-dirty-text ;
: ur3-toggle   ur3-options 0= to ur3-options  -1 to ur3-dirty-text ;
: ur3-shut     0 to ur3-options  -1 to ur3-dirty-text ;
: ur3-option ( i -- )   \ a button of the panel; a new setting keeps it open
   case
     0 of ur3-shut 1 ur3-rules endof
     1 of ur3-shut ask-new endof
     2 of ur3-shut take-back ur3-changed endof
     3 of ask-two endof
     4 of ask-sides endof
     5 of level 4 mod 1+ to level ur3-changed endof
     6 of next-style -1 to ur3-dirty-board ur3-changed endof
     7 of mirrored 0= to mirrored -1 to ur3-dirty-board ur3-changed endof
     8 of ur3-hints-off 0= to ur3-hints-off ur3-changed endof
     9 of ur3-shut ur3-first-view endof
     10 of ur3-stacked 0= to ur3-stacked ur3-changed endof
     11 of ask-next-rules endof
   endcase ;
: ur3-menu? {: mx my | k :} ( mx my -- f )   \ the click was for the menu
   mx ur3-bx 4 - >= my ur3-by 4 - >= and if ur3-toggle -1 exit then
   ur3-options 0= if 0 exit then
   my ur3-oy >= my ur3-by < and if
      my ur3-oy - ur3-step-y / ur3-across *
      mx ur3-bw / 0 max ur3-across 1- min + to k
      k ur3-choices < if k ur3-option -1 exit then
   then
   ur3-shut -1 ;
: ur3-near? {: mx my x y :}   x mx - abs 30 <=  y my - abs 30 <= and ;
: ur3-click {: wx wy | best bd x y d col row mx my :}   \ in the pixels of the window
   ur3-showing if ur3-next-page exit then
   gl-size {: pw ph :}   \ the window may have been resized: see ur3-fitting
   ur3-fitting
   wx 2* pw - s>f pw s>f f/ ur3-sx sf@ f/ 1e f+ 2e f/ ur3-win-w s>f f* f>s to mx
   wy 2* ph - s>f ph s>f f/ ur3-sy sf@ f/ 1e f+ 2e f/ ur3-win-h s>f f* f>s to my
   asking if mx my ur3-question-click exit then
   mx my ur3-menu? if exit then
   ur3-ask? if ur3-roll exit then   \ a roll to make: a click anywhere
   dice# 0 do
      mx my i dice-owner ur3-screen-die ur3-near?
      mx my i side ur3-screen-die ur3-near? or if ur3-roll unloop exit then
   loop
   stuck? if pass-turn exit then
   -1 to best  2500 to bd
   3 0 do 8 0 do
      i j ur3-screen-cell to y to x
      x mx - dup *  y my - dup * +  to d
      d bd < if d to bd  j 8 * i + to best then
   loop loop
   best 0< if exit then
   best 8 mod to col  best 8 / to row
   col row click-cell ;
create ur3-was 256 allot   ur3-was 256 erase
: ur3-just ( k -- f )
   dup pressed? swap 255 and ur3-was + 2dup c@ 0= and >r c! r> ;
0 value ur3-held   0 value ur3-dragged
0 value ur3-press-x  0 value ur3-press-y  0 value ur3-last-x  0 value ur3-last-y
: ur3-turning ( F: -- k )   \ radians for a pixel dragged: by the picture's size
   ur3-fitting  gl-size drop {: pw :}
   7.2e  pw s>f ur3-sx sf@ f*  f/ ;
: ur3-mouse
   LEFT-BUTTON pressed? if
      ur3-held 0= if
         mouse-x dup to ur3-press-x to ur3-last-x
         mouse-y dup to ur3-press-y to ur3-last-y  0 to ur3-dragged  -1 to ur3-held
      then
      mouse-x ur3-press-x - abs mouse-y ur3-press-y - abs + 14 > if -1 to ur3-dragged then
      ur3-dragged ur3-showing 0= and if
         mouse-x ur3-last-x - s>f ur3-turning f* ur3-yaw sf@ f+ ur3-yaw sf!
         mouse-y ur3-last-y - s>f ur3-turning f* ur3-pitch sf@ f+ 1.5e fmin 0.3e fmax ur3-pitch sf!
         -1 to ur3-dirty-text
      then
      mouse-x to ur3-last-x  mouse-y to ur3-last-y
   else
      ur3-held ur3-dragged 0= and if ur3-press-x ur3-press-y ur3-click then
      0 to ur3-held
   then ;
0 value ur3-done
: ur3-keys
   asking if   \ only the answer is heard
      [char] y ur3-just if -1 answer exit then
      [char] n ur3-just key-esc ur3-just or if 0 answer exit then
      key-left ur3-just if -1 ask-arrow then
      key-right ur3-just if 0 ask-arrow then
      32 ur3-just if ask-space then exit
   then
   key-esc ur3-just if ur3-showing if 0 ur3-rules else -1 to ur3-done then then
   ur3-showing if
      [char] r ur3-just  32 ur3-just or if ur3-next-page then exit
   then
   [char] r ur3-just if 1 ur3-rules exit then
   [char] o ur3-just if ur3-toggle then
   [char] g ur3-just if ask-next-rules then
   [char] i ur3-just if ur3-stacked 0= to ur3-stacked ur3-changed then
   key-left ur3-just if -1 0 cursor-move then
   key-right ur3-just if 1 0 cursor-move then
   key-up ur3-just if 0 -1 cursor-move then
   key-down ur3-just if 0 1 cursor-move then
   32 ur3-just if kbd-play 0= if ur3-roll then then
   [char] n ur3-just if ask-new then
   [char] u ur3-just if take-back then
   [char] f ur3-just if ask-sides then
   [char] t ur3-just if ask-two then
   5 1 do [char] 0 i + ur3-just if i to level ur3-changed then loop
   [char] h ur3-just if ur3-hints-off 0= to ur3-hints-off ur3-changed then
   [char] b ur3-just if next-style -1 to ur3-dirty-board ur3-changed then
   [char] m ur3-just if mirrored 0= to mirrored -1 to ur3-dirty-board ur3-changed then
   [char] v ur3-just if ur3-first-view then
   [char] a pressed? [char] q pressed? or if ur3-yaw sf@ 0.03e f- ur3-yaw sf!  -1 to ur3-dirty-text then
   [char] d pressed? if ur3-yaw sf@ 0.03e f+ ur3-yaw sf!  -1 to ur3-dirty-text then
   [char] w pressed? [char] z pressed? or if ur3-pitch sf@ 0.02e f- 0.3e fmax ur3-pitch sf!  -1 to ur3-dirty-text then
   [char] s pressed? if ur3-pitch sf@ 0.02e f+ 1.5e fmin ur3-pitch sf!  -1 to ur3-dirty-text then ;
: ur3-tick ( -- )   \ the turns that need nobody, one step at a time
   auto? 0= ur3-showing or if 0 to ur3-due exit then
   ur3-due 0= if ms-ticks 700 + to ur3-due exit then
   ms-ticks ur3-due < if exit then
   0 to ur3-due  auto-step ;
: ur3-step
   events  ur3-mouse ur3-keys ur3-tick  ur3-draw gl-flip ;
: ur3-open ( -- )
   ur3-win-w ur3-win-h gl-screen  s" Royal Game of Ur in 3D" title
   0 to ur3-done  0 to ur3-options  6 to art-cw  10 to art-lh  0 ur3-rules  ur3-program  ur3-first-view  restart ;
: ur-3d ( -- )
   ur3-open
   begin ur3-step ur3-done quit? or until
   gl-close ;

[defined] ur-no-run [if] [else]
ms-ticks ur-seed !
ur-3d bye
[then]

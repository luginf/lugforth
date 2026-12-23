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

\ The boards of ui_chess.fs, ui_draughts.fs and qaranta/ui_qaranta.fs, and a few
\ shapes they draw.
\ Load it after ui.
\   board-theme          0 Classic 1 Green 2 Blue 3 Slate 4 Walnut 5 Marble 6 Original
\   original? ( -- f )   the board 6: thin lines between the squares, a dark frame
\   board-fit ( px n -- size )   the square of a board of n by n in px pixels
\   board-cell ( size -- size' )   what a square of that size covers
\   board-frame ( x y size n flipped named -- )   the frame, when original?;
\                        named: a-h and 1-8 around a board of 8
\   theme-color ( i -- rgb )   a colour of that board, see the names below
\   board-rect ( x y w h rgb -- )    in pixels
\   board-disc ( x y r rgb -- )      in sixteenths of a pixel, smooth
\   board-square ( x y size light? -- )   a square of the board, in pixels
\   board-backdrop ( -- )   after ui-erase: the dark paper of the canvas when ui-dark@
\   toggle-dark ( -- )   dark mode on, off: the menu item "Dark mode" (ui-ondark redraws)

7 constant board-themes
: board-backdrop ( -- )   \ the canvas is white after ui-erase: dark in dark mode
   ui-dark@ if $1c1c20 ui-ink  0 0 ui-canvas-size ui-fill then ;
: toggle-dark ( -- )   ui-dark@ 0= ui-dark! ;
6 constant original-board
7 constant wobbly-board   \ of the chess window only, not counted in board-themes
0 value board-theme

\ the colours of a theme: the squares, the piece taken, the last move on a light
\ and on a dark square, a square a piece was taken from, the dots of the moves
0 constant light-color    1 constant dark-color
2 constant chosen-color   3 constant last-light-color
4 constant last-dark-color   5 constant taken-color   6 constant dot-color
create theme-table
\ Classic
$f0d9b5 , $b58863 , $f6f669 , $cdd26a , $aaa23a , $d07050 , $505050 ,
\ Green
$eeeed2 , $769656 , $f6f669 , $baca44 , $a9bb3c , $d07050 , $404040 ,
\ Blue
$dee3e6 , $6f8fa8 , $f2ea7a , $a9d3e8 , $4f9fc4 , $c87a68 , $303848 ,
\ Slate
$e4e4e4 , $8c8c94 , $f0e070 , $d2d49a , $a9ab62 , $c87060 , $303030 ,
\ Walnut: with the grain of the wood
$e6c595 , $8e5f3c , $f4e268 , $d6cc6c , $a89436 , $c0603c , $3a2a1c ,
\ Marble: with veins
$ebe9e2 , $6d877e , $f1e777 , $c9d391 , $98ac5a , $c47664 , $2c3a36 ,
\ Original: after the board of QARANTA, the game of Steve Gardner
$d6d0c0 , $748094 , $e8d478 , $e0cc88 , $b3a566 , $c98518 , $283048 ,
\ Wobbly: wood, under the crosses of board-wobble
$deac73 , $7d4b2d , $f4e268 , $d6cc6c , $a89436 , $c0603c , $3a2a1c ,
: original? ( -- f )   board-theme original-board = ;
: board-fit ( px n -- size )   \ the frame takes 2/5 of a square on each side
   original? if 5 * 4 + >r 5 r> */ else / then 1 max ;
: board-cell ( size -- size' )   original? if 1- then ;
: theme-color ( i -- rgb )   board-theme 7 * + cells theme-table + @ ;

( ---- Shapes ---- )
create board-points 64 cells allot   0 value board-count
: board-point ( x y -- )   \ in sixteenths of a pixel
   board-count 32 < 0= if 2drop exit then
   board-count 2* cells board-points + >r  r@ cell+ !  r> !
   board-count 1+ to board-count ;
: board-fill ( -- )   board-points board-count ui-polygon  0 to board-count ;
: board-rect {: x y w h rgb :}
   rgb ui-ink  0 to board-count
   x 16 * y 16 * board-point   x w + 16 * y 16 * board-point
   x w + 16 * y h + 16 * board-point   x 16 * y h + 16 * board-point
   board-fill ;
\ the cosines of 0 to 90 degrees, 32 steps for the full turn, times 16384
create board-cosines 16384 , 16069 , 15137 , 13623 , 11585 , 9102 , 6270 , 3196 , 0 ,
: board-cosine ( i -- n )
   31 and
   dup 16 > if 32 swap - then
   dup 8 > if 16 swap - cells board-cosines + @ negate
   else cells board-cosines + @ then ;
: board-disc {: x y r rgb :}
   rgb ui-ink  0 to board-count
   32 0 do
     r i board-cosine 16384 */ x +  r i 24 + board-cosine 16384 */ y +  board-point
   loop board-fill ;

( ---- The wood and the marble: streaks, the same each time for a square ---- )
1 value board-seed
: board-random ( n -- r )   \ 0 to n-1
   board-seed 75 * 74 + 65537 mod dup to board-seed  swap mod ;
: shade {: rgb d | c :}   \ d added to red, green and blue
   rgb 16 rshift 255 and d + 0 max 255 min 16 lshift
   rgb 8 rshift 255 and d + 0 max 255 min 8 lshift or
   rgb 255 and d + 0 max 255 min or ;
create path 5 cells allot   \ across the square, in sixteenths
: streak {: x y size thick upright | u v t :}
   \ a thin band through five places of path, across the square or up it
   0 to board-count
   5 0 do
     size 16 * i 4 */ to u   path i cells + @ to v
     upright if x 16 * v +  y 16 * u + else x 16 * u +  y 16 * v + then board-point
   loop
   5 0 do
     size 16 * 4 i - 4 */ to u
     path 4 i - cells + @ thick + size 16 * min to v
     upright if x 16 * v +  y 16 * u + else x 16 * u +  y 16 * v + then board-point
   loop
   board-fill ;
: grain {: x y size rgb upright | v :}
   5 0 do
     rgb  12 board-random 18 - ( darker )  i 2 = if negate 2/ then  shade ui-ink
     size 16 * 5 / i *  size 2* board-random + to v
     5 0 do  v size board-random + size 2/ -  0 max  size 15 * min  path i cells + !  loop
     x y size  8 size board-random + upright  streak
   loop ;
: veins {: x y size rgb light | v step :}
   3 0 do
     rgb light if -26 else 34 then  10 board-random -  shade ui-ink
     size 16 * board-random to v   size 16 * 3 / board-random size 16 * 6 / - to step
     5 0 do
       v  size 3 * board-random + size 3 * 2/ -  0 max  size 15 * min  path i cells + !
       v step 2/ + to v
     loop
     x y size  i if 8 else 20 then  i 1 and  streak
   loop ;
: board-square {: x y size light | rgb :}
   light if light-color else dark-color then theme-color to rgb
   x y size board-cell dup rgb board-rect
   board-theme 4 < original? or if exit then
   x 131 * y 17 * + light + 65535 and 1+ to board-seed
   board-theme 4 = board-theme wobbly-board = or if x y size rgb light 0= grain else x y size rgb light veins then ;

( ---- Wobbly: an illusion of Kitaoka's kind ---- )
\ Every line of the board is straight. A small cross on each corner, dark or
\ white, makes it seem to ripple: the colour goes by the diagonal, round every
\ 8 corners. For a board whose top left square is light.
: wobble-dark? ( i j -- f )   - 7 and  $2d swap rshift 1 and 0<> ;
: board-wobble {: bx by size n | arm thick x y rgb :}
   size 2 9 */ 2 max to arm   size 14 / 2 max to thick
   n 1 do
     n 1 do
       bx i size * + to x   by j size * + to y
       i j wobble-dark? if $100804 else $fff0d0 then to rgb
       x arm -  y thick 2/ -  arm 2*  thick  rgb board-rect
       x thick 2/ -  y arm -  thick  arm 2*  rgb board-rect
     loop
   loop ;

( ---- The frame of the original board ---- )
create board-figure 1 allot
: board-letter {: c x y scale :}   \ 8 by 8 pixels times scale, its top left at x y
   c board-figure c!  $8c96ac ui-ink  scale ui-print-scale
   board-figure 1 x y ui-print  1 ui-print-scale ;
: board-frame {: bx by size n flip named | m s h :}
   original? 0= if exit then
   size 2 5 */ to m   size 40 / 1 max to s   s 4 * to h   \ h: half a letter
   bx m -  by m -  size n * m 2* +  dup  $121214 board-rect
   named 0= if exit then
   n 0 ?do
     flip if n 1- i - else i then [char] a +
     bx i size * +  size 2/ + h -   by size n * +  m 2/ + h -  s board-letter
     flip if i 1+ else n i - then [char] 0 +
     bx m 2/ - h -   by i size * +  size 2/ + h -  s board-letter
   loop ;

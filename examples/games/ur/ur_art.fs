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
\ The drawings of Ur, for gfx_ur.fs and ui_ur.fs: the board (after the one of
\ the British Museum, or a plainer one), the pieces and the dice. Load it after
\ ur_play.fs. A front end gives the two deferred words art-poly and art-circle,
\ in sixteenths of a pixel.
\ Units: a cell is 48 units wide; a drawing is made around the point and at the
\ cell size given to art-at.

defer art-poly ( a n rgb -- )     \ a convex polygon, n points x y
defer art-circle ( x y r rgb -- )

0 value tall               \ the board upright: 8 rows of 3 cells
0 value board-style        \ 0 the board of Ur, 1 plain, 2 wood, 3 black and white
4 constant board-styles
: bw? ( -- f )   board-style 3 = ;   \ the drawings of Ur in black and white
: next-style ( -- )   board-style 1+ board-styles mod to board-style ;

0 value art-x   0 value art-y   48 value art-size
0 value turns              \ eighths of a turn given to the points
0 value slant              \ and a sixteenth more
: art-at ( x y size -- )   to art-size  16 * to art-y  16 * to art-x ;

: art-turn ( u v -- u' v' )   \ by a sixteenth of a turn if slant, then turns eighths
   slant if
      2dup 98 256 */ >r  237 256 */ r> -  >r
      237 256 */  swap 98 256 */ +  r> swap
   then
   turns 0 ?do
      2dup - 181 256 */ >r  + 181 256 */  r> swap
   loop ;
create art-points 32 cells allot      \ 16 points
0 value art-count
: art-map ( u v -- x y )   \ units from art-at to sixteenths of a pixel
   16 * swap 16 * swap  art-turn
   art-size 48 */ art-y +  swap art-size 48 */ art-x +  swap ;
: pt ( u v -- )
   art-map
   art-count 2* cells art-points + >r  r@ cell+ !  r> !
   art-count 1+ to art-count ;
: ink ( rgb -- )   art-points art-count rot art-poly  0 to art-count ;
: rct {: u v w h rgb :}
   u v pt  u w + v pt  u w + v h + pt  u v h + pt  rgb ink ;
: dsc {: u v r rgb :}   \ r in half units
   u v art-map  r art-size 6 */  rgb art-circle ;
: xy-pt ( x y -- )   \ a point already in sixteenths of a pixel
   art-count 2* cells art-points + >r  r@ cell+ !  r> !
   art-count 1+ to art-count ;
: seg {: u v x y w rgb | x0 y0 x1 y1 dx dy len :}   \ a line w units thick
   u v art-map to y0 to x0   x y art-map to y1 to x1
   x1 x0 - to dx   y1 y0 - to dy
   dx abs dy abs max 61 *  dx abs dy abs min 25 * +  64 /  1 max to len
   w art-size * 6 /  ( half the width )  dup dx swap len */ to dx  dy swap len */ to dy
   x0 dx - dy +  y0 dy - dx -  xy-pt   x1 dx + dy +  y1 dy + dx -  xy-pt
   x1 dx + dy -  y1 dy + dx +  xy-pt   x0 dx - dy -  y0 dy - dx +  xy-pt
   rgb ink ;

( ---- The colours of the boards ---- )
create styles
\ cell, other cell, lines, frame
$f6e8c6 , $f6e8c6 , $24408c , $14100e ,
$f0e6cc , $f0e6cc , $9c8a68 , $4a3c30 ,
$d0a264 , $bc8c50 , $5c3a1e , $3a2414 ,
$ffffff , $ffffff , $101010 , $101010 ,
: style@ ( i -- rgb )   board-style 4 * + cells styles + @ ;
$181008 constant line-col
: blue-col ( -- rgb )   bw? if line-col else $1f3c90 then ;
: ivory-col ( -- rgb )   bw? if $ffffff else $f6e8c6 then ;
$a8321e constant red-col

( ---- The squares ---- )
: ringed {: u v :}   u v 13 line-col dsc  u v 10 ivory-col dsc  u v 6 blue-col dsc ;
: motif-dots5   -11 -11 ringed  11 -11 ringed  0 0 ringed  -11 11 ringed  11 11 ringed ;

: almond {: u v w h rgb | a b c d :}   \ an eye standing up, pointed top and bottom
   w 6 10 */ to a   h 6 10 */ to b   w 9 10 */ to c   h 3 10 */ to d
   u v h - pt  u a + v b - pt  u c + v d - pt  u w + v pt  u c + v d + pt  u a + v b + pt
   u v h + pt  u a - v b + pt  u c - v d + pt  u w - v pt  u c - v d - pt  u a - v b - pt
   rgb ink ;
: oval {: u v w h rgb :}
   u v h - pt   u w 5 10 */ + v h 87 100 */ - pt   u w 87 100 */ + v h 5 10 */ - pt
   u w + v pt   u w 87 100 */ + v h 5 10 */ + pt   u w 5 10 */ + v h 87 100 */ + pt
   u v h + pt   u w 5 10 */ - v h 87 100 */ + pt   u w 87 100 */ - v h 5 10 */ + pt
   u w - v pt   u w 87 100 */ - v h 5 10 */ - pt   u w 5 10 */ - v h 87 100 */ - pt
   rgb ink ;
: eye {: u v :}   \ a round, a pointed lens inside, a blue dot
   u v 8 10 line-col oval     u v 7 9 ivory-col oval
   u v 5 10 line-col almond   u v 4 9 ivory-col almond
   u v 4 blue-col dsc ;
: cross-bars {: v a w h rgb :}   \ an upright and two arms, a half of the middle column
   a negate v a 2* h rgb rct
   w negate v 4 + w 2* a 2* rgb rct   w negate v 11 + w 2* a 2* rgb rct ;
: tall-cross {: v :}
   v 2 4 18 line-col cross-bars
   -1 v 1+ 2 16 ivory-col rct   -3 v 5 + 6 2 ivory-col rct   -3 v 12 + 6 2 ivory-col rct ;
: motif-eyes   \ four eyes, a column of crosses between them
   -13 -11 eye  13 -11 eye  -13 11 eye  13 11 eye
   -22 -1 44 1 line-col rct   -22 1 44 1 line-col rct
   -6 -22 1 44 line-col rct    5 -22 1 44 line-col rct
   -21 tall-cross  3 tall-cross ;

: zz-turn {: x y k :}   ( x y k -- x' y' ) \ k quarter turns about 0 0
   k case 0 of x y endof 1 of y negate x endof 2 of x negate y negate endof y x negate rot endcase ;
0 value zz-u   0 value zz-v   0 value zz-k   0 value zz-x   0 value zz-y
: zz-at ( x y -- )   zz-k zz-turn  zz-v + swap zz-u + swap ;
: zz-from ( x y -- )   zz-at to zz-y to zz-x ;
: zz-to ( x y -- )   \ a line from the last point, as part of the side zz-k
   zz-at  2dup zz-x zz-y 2swap 1 line-col seg  to zz-y to zz-x ;
: five-small {: u v :}
   u v 4 blue-col dsc  u 4 - v 4 - 4 blue-col dsc  u 4 + v 4 - 4 blue-col dsc
   u 4 - v 4 + 4 blue-col dsc  u 4 + v 4 + 4 blue-col dsc ;
: small-teeth   \ one side of a small square, the next one turns a blunt corner
   -9 -9 zz-from  -7 -10 zz-to  -5 -8 zz-to  -2 -10 zz-to  0 -8 zz-to
   2 -10 zz-to  5 -8 zz-to  7 -10 zz-to  9 -9 zz-to ;
: quarter {: u v :}
   u v five-small  u to zz-u  v to zz-v   4 0 do i to zz-k small-teeth loop ;
: motif-quads   \ four small squares, five dots in a zigzag frame each
   -11 -11 quarter  11 -11 quarter  -11 11 quarter  11 11 quarter
   -22 0 44 1 line-col rct   0 -22 1 44 line-col rct ;
: big-five {: u v :}   u v 5 line-col dsc  u v 4 blue-col dsc ;
: outer-stairs   \ a side of the corner squares: a deep tooth, a shallow one, a deep one
   -17 -20 zz-from  -11 -14 zz-to  -6 -20 zz-to  0 -16 zz-to
   6 -20 zz-to  11 -14 zz-to  17 -20 zz-to ;
: inner-stairs   \ three teeth a side around the five dots
   -9 -9 zz-from  -6 -11 zz-to  -3 -8 zz-to  0 -11 zz-to
   3 -8 zz-to  6 -11 zz-to  9 -9 zz-to ;
: motif-zigzag   \ two toothed squares, one in the other, five dots
   -21 -21 42 1 line-col rct   -21 20 42 1 line-col rct
   -21 -21 1 42 line-col rct   20 -21 1 42 line-col rct
   0 to zz-u  0 to zz-v
   4 0 do i to zz-k outer-stairs inner-stairs loop
   0 0 big-five  -5 -5 big-five  5 -5 big-five  -5 5 big-five  5 5 big-five ;
: little-square {: i j | u v :}
   i 11 * 21 - to u   j 11 * 21 - to v
   u v 9 9 line-col rct   u 1+ v 1+ 7 7 ivory-col rct
   j 0= j 3 = or  i 1 = i 2 = or  and 0= if u 4 + v 4 + 5 blue-col dsc then ;
: motif-grid   \ 4 by 4 little squares, 12 of them with a dot
   4 0 do 4 0 do i j little-square loop loop ;

: petal {: w tip rgb :}   \ pointed at both ends, w half its width
   0 -2 pt  w 3 4 */ -7 pt  w tip 6 10 */ negate pt  w 3 4 */ tip 8 10 */ negate pt
   0 tip negate pt  w -3 4 */ tip 8 10 */ negate pt  w negate tip 6 10 */ negate pt
   w -3 4 */ -7 pt  rgb ink ;
: petals {: w tip rgb :}   \ the eight of them, between the axes and the diagonals
   -1 to slant   8 0 do  i to turns  w tip rgb petal  loop
   0 to turns  0 to slant ;
: star {: o in rgb | a b :}   \ eight points: o out to a point, in to a hollow
   in 98 256 */ to a   in 237 256 */ negate to b
   -1 to slant   8 0 do
     i to turns   0 0 pt  a negate b pt  0 o negate pt  a b pt  rgb ink
   loop
   0 to turns  0 to slant ;
: spokes {: in | a b :}   \ a thin line to each hollow
   in 98 256 */ to a   in 237 256 */ negate to b
   -1 to slant   8 0 do  i to turns  0 0 a b 1 line-col seg  loop
   0 to turns  0 to slant ;
: petal-edge {: w tip | x y :}   \ the ink around a petal
   w 3 4 */ to x   tip 8 10 */ negate to y
   0 -2  x -7  1 line-col seg             x -7  w tip 6 10 */ negate  1 line-col seg
   w tip 6 10 */ negate  x y  1 line-col seg   x y  0 tip negate  1 line-col seg
   0 tip negate  x negate y  1 line-col seg    x negate y  w negate tip 6 10 */ negate  1 line-col seg
   w negate tip 6 10 */ negate  x negate -7  1 line-col seg   x negate -7  0 -2  1 line-col seg ;
: rosette-petals   \ red and blue in turn, the ink over them; outlines in black and white
   bw? if 4 17 line-col petals  3 15 ivory-col petals exit then
   -1 to slant
   8 0 do  i to turns  4 17  i 1 and if blue-col else red-col then petal  loop
   8 0 do  i to turns  4 17 petal-edge  loop
   0 to turns  0 to slant ;
: rosette   \ a star drawn twice, eight petals, a round heart
   24 19 line-col star   22 17 ivory-col star
   20 14 line-col star   19 13 ivory-col star
   14 spokes   rosette-petals
   bw? if  0 0 8 line-col dsc  else  0 0 10 line-col dsc  0 0 8 red-col dsc  then ;
: rosette-at? {: col row :}   ( col row -- f )
   row 1 = if col 3 = else col 0=  col 6 = or then ;

\ which drawing where: the rows of the two sides are alike
create motifs
\ 0 eyes  1 ringed dots  2 four quincunxes  3 zigzag  4 grid
4 c, 1 c, 2 c, 0 c, 1 c, 2 c, 0 c, 1 c,     \ the middle row
0 c, 0 c, 1 c, 0 c, 0 c, 0 c, 0 c, 3 c,     \ the other two
: motif {: col row :}
   col  row 1 = if 0 else 8 then +  motifs + c@
   case
     0 of motif-eyes endof
     1 of motif-dots5 endof
     2 of motif-quads endof
     3 of motif-zigzag endof
     motif-grid
   endcase ;
: art-square {: col row :}   \ the square col row, centred at art-at
   -24 -24 48 48 2 style@ rct
   -22 -22 44 44  col row + 1 and if 1 else 0 then style@ rct
   col row rosette-at? if rosette exit then
   board-style 0= bw? or if col row motif then ;

( ---- The frame, around the two blocks and the bridge ---- )
: bpt {: u v :}   \ a point of the board, from its top left, turned when tall
   tall if v u else u v then pt ;
: brct {: u v w h rgb :}
   u v bpt  u w + v bpt  u w + v h + bpt  u v h + bpt  rgb ink ;
: bdiamond {: u v n :}
   u 2 - v bpt  u v 2 - bpt  u 2 + v bpt  u v 2 + bpt
   n 1 and if red-col else ivory-col then ink ;
: diamonds-along {: u v n :}   n 0 ?do  u i 12 * + v i bdiamond  loop ;
: diamonds-down {: u v n :}    n 0 ?do  u v i 12 * + i bdiamond  loop ;
: art-frame ( x y size -- )   \ x y the top left of the board, in pixels
   art-at
   bw? if   \ only a black edge around the squares
      -3 -3 198 150 3 style@ brct
      285 -3 102 150 3 style@ brct
      189 45 102 54 3 style@ brct
   else
      -7 -7 206 158 3 style@ brct
      281 -7 110 158 3 style@ brct
      185 41 110 62 3 style@ brct
   then
   board-style if exit then
   6 -3 16 diamonds-along    294 -3 8 diamonds-along
   6 147 16 diamonds-along   294 147 8 diamonds-along
   198 45 8 diamonds-along   198 99 8 diamonds-along
   387 6 12 diamonds-down ;

( ---- The pieces: white with five black dots, black with five ivory dots ---- )
0 value art-rim            \ the edge of a black piece waiting or out: grey on a dark ground
: art-piece ( p -- )
   0> if
      0 0 35 $3a2a1c dsc   0 0 31 $fbf7ec dsc
      0 0 5 $181008 dsc  -8 0 5 $181008 dsc  8 0 5 $181008 dsc
      0 -8 5 $181008 dsc  0 8 5 $181008 dsc
   else
      0 0 35 $000000 dsc   0 0 31 $2e2824 dsc   0 0 26 $1c1815 dsc
      0 0 5 $d8ccb0 dsc  -8 0 5 $d8ccb0 dsc  8 0 5 $d8ccb0 dsc
      0 -8 5 $d8ccb0 dsc  0 8 5 $d8ccb0 dsc
   then ;
: small-piece {: u v p :}
   p 0> if u v 11 $3a2a1c dsc  u v 9 $fbf7ec dsc  u v 3 $181008 dsc
   else u v 11 art-rim dsc  u v 9 $342c27 dsc  u v 3 $d8ccb0 dsc then ;
: art-pile {: p n v :}   \ n pieces waiting or out: rows of three from v down
   n 0 ?do  i 3 mod 11 * 11 -  i 3 / 10 * v +  p small-piece  loop ;

create move-colours   \ one per possible move: a piece and its spot alike
$20c040 , $2090ff , $e838d0 , $00d0d8 , $9050ff , $f0e000 , $f03028 ,   \ red last: rosettes
: move-colour ( i -- rgb )   cells move-colours + @ ;

( ---- The dice: four tetrahedra seen from above ---- )
\ Obsidian. Three corners around, one up in the middle; two of the four are
\ tipped white, and the die counts when the one up is: with the lights, a green
\ dot on it too.
-1 value die-dot           \ the lights of the front end
create die-u 0 , 19 , -19 , 0 ,      \ the corners, the one up last
create die-v -20 , 13 , 13 , 2 ,
: du ( k -- u )   cells die-u + @ ;
: dv ( k -- v )   cells die-v + @ ;
: die-pt ( k -- )   dup du swap dv pt ;
: toward ( k j n -- )   \ the point n sevenths of the way from corner k to corner j
   {: k j n :}
   k du  j du k du - n 7 */ +   k dv  j dv k dv - n 7 */ +  pt ;
: face {: a b rgb :}   a die-pt  b die-pt  3 die-pt  rgb ink ;
: cap {: k :}   \ the white tip of the corner k
   k 3 = if
      3 0 3 toward  3 1 3 toward  3 2 3 toward  $e4e4ea ink
      die-dot if 0 2 6 0 move-colour dsc then
   else
      k die-pt  k  k 1+ 3 mod  2 toward  k 3 3 toward  k  k 2 + 3 mod  2 toward
      $e4e4ea ink
   then ;
: art-die {: up i | k :}   \ up: the corner in the middle is marked
   0 -23 pt  22 15 pt  -22 15 pt  $8a8a96 ink   \ its edge, seen on dark grounds
   0 1 $4c4c58 face   1 2 $18181e face   2 0 $32323c face
   i 3 mod to k
   up if 3 cap  k cap
   else k 1+ 3 mod cap  k 2 + 3 mod cap then ;

( ---- The lights ---- )
: art-corners ( rgb -- )
   {: c :}
   -23 -23 46 3 c rct  -23 20 46 3 c rct  -23 -23 3 46 c rct  20 -23 3 46 c rct ;
: art-spot ( rgb -- )   >r  0 0 15 line-col dsc  0 0 12 r> dsc ;
: art-mark ( rgb -- )   >r 13 -22 9 9 r> rct ;

( ---- Where a square is on the screen, in cells ---- )
\ Upright is the flat board turned a quarter: white's row, at the bottom, goes to
\ the left. Mirrored swaps the two sides (white on top, or on the right).
0 value mirrored
: screen-cell ( col row -- sx sy )
   mirrored if 2 swap - then  tall if 2 swap - swap then ;
: cell-at ( sx sy -- col row )   \ the other way
   tall if swap 2 swap - then  mirrored if 2 swap - then ;
: on-top? ( p -- f )   0< mirrored 0<> xor ;     \ flat: the side is above
: on-left? ( p -- f )   0> mirrored 0<> xor ;    \ upright: the side is at the left

( ---- The dice stay by who threw them, until the other side rolls ---- )
: dice-owner ( -- p )   dice-side if dice-side else side then ;

( ---- The rules on one page, with drawings ---- )
\ Laid out in points, rules-k pixels each, on a page rules-w points wide. The
\ front end gives art-text: the point x y, capitals of 8 points by character.
defer art-text ( a n x y rgb -- )
8 value art-cw             \ points from a character to the next
12 value art-lh            \ and from a line to the next
1 value rules-k     0 value rules-w     0 value text-ink
0 value line-y      0 value page-c      0 value page-x
24 value mini-top           \ the y of the plain board
: k* ( n -- px )   rules-k * ;
: pixels ( -- )   0 0 48 art-at ;                  \ one unit is one pixel
: icon-at ( x y size -- )   >r k* swap k* swap r> k* art-at ;
: fit ( a n width -- n' )   \ the characters of the next line, width at most
   {: a n w :}
   n w <= if n exit then
   w begin dup 0> if a over + c@ bl <> else 0 then while 1- repeat
   dup 0= if drop w then ;
: para {: a u x | n w :}   \ wrapped from x, down from line-y
   rules-w x - 8 - art-cw / to w
   begin u 0> while
     a u w fit to n
     a n x line-y text-ink art-text   line-y art-lh + to line-y
     n 1+ u min  dup a + to a  u swap - to u
   repeat ;
: mini-x ( col -- px )   page-c * page-x + page-c 2/ + k* ;
: mini-y ( row -- px )   page-c * mini-top + page-c 2/ + k* ;
: way-x {: p n | c x :}   ( p n -- x ) \ and apart where the long ways cross
   n place-col to c   c mini-x to x
   long-path? c 5 > and  n out-place < and if p page-c 8 / * k* x + to x then
   x ;
: way-y {: p n | r y :}   ( p n -- y ) \ the two ways side by side where rows are shared
   p n place-row to r   r mini-y to y
   r p own-row <> if p page-c 6 / * k* y + to y then
   y ;
: leg {: x0 y0 x1 y1 w rgb :}   \ level or upright, its corners filled
   x0 x1 min w 2/ -   y0 y1 min w 2/ -
   x1 x0 - abs w +    y1 y0 - abs w +   rgb rct ;
: way {: p w rgb | x0 y0 x1 y1 :}   \ from the start box to the out box
   out-place 0 do
      p i way-x to x0   p i way-y to y0   p i 1+ way-x to x1   p i 1+ way-y to y1
      x0 x1 = y0 y1 = or if x0 y0 x1 y1 w rgb leg
      else x0 y0 x0 y1 w rgb leg   x0 y1 x1 y1 w rgb leg then   \ a corner
   loop ;
: way-end {: own r rgb | x :}   \ a dot where it starts, a head where it ends
   4 mini-x own r 2* rgb dsc
   5 mini-x to x
   x r 2* - own pt  x own r - pt  x own r + pt  rgb ink ;
: way-ends {: own rgb :}   own 4 k* rgb way-end ;
: mini-board {: | style :}   \ the plain board, so that the ways are seen
   board-style to style  2 to board-style
   3 0 do 8 0 do
     j 1 =  i 4 < or  i 5 > or  if
        i mini-x j mini-y page-c k* art-at   i j art-square
     then
   loop loop
   style to board-style
   pixels
   1 2 k* $1450d0 way   2 mini-y $1450d0 way-ends
   -1 2 k* $e02818 way   0 mini-y $e02818 way-ends ;
: diagram {: width size scale :}   \ the board and the two ways, squares of size points
   scale to rules-k  width to rules-w  size to page-c  24 to mini-top
   rules-w page-c 8 * - 2/ to page-x
   mini-board ;
: item-text ( a n -- )   \ beside its drawing, 32 points at least to the next
   line-y >r  44 para  line-y 4 + r> 28 + max to line-y ;
: item-mid ( -- x y )   24 line-y 10 + ;
: tile {: | style :}   \ a plain square under a piece, seen on any ground
   board-style to style  1 to board-style
   item-mid 28 icon-at  1 0 art-square   style to board-style ;
: rules-footer$ ( -- a n )
   rules# masters-rules = if s" MASTERS RULES - CLICK TO PLAY" exit then
   rules# blitz-rules = if s" BLITZ RULES - CLICK TO PLAY"
   else s" FINKEL RULES - CLICK TO PLAY" then ;
: rules-title {: y | a n :}   \ which rules, centred
   rules-footer$ drop to a   rules-name nip 6 + to n   \ "... RULES"
   a n  rules-w art-cw n * - 2/  y  $f0d870 art-text ;
: path-text$ ( -- a n )
   long-path? if s" THE PATH: 4 OF YOUR ROW, 7 OF THE MIDDLE, 2 OF THE OTHER ROW, 1 MIDDLE, 2 OF YOURS, OUT."
   else s" THE PATH: 4 SQUARES OF YOUR ROW, 8 OF THE MIDDLE, 2 OF YOURS, OUT." then ;
: roll-text$ ( -- a n )
   dice# 3 = if s" ROLL 3 DICE: COUNT THE TOP MARKS, NONE COUNTS 4. MOVE ONE PIECE."
   else s" ROLL: COUNT THE TOP MARKS, 0 TO 4. MOVE ONE PIECE, NOT ONTO YOURS." then ;
: chances   \ of 16 throws 1 4 6 4 1; of 8 with three dice 3 3 1 1
   dice# 3 = if
      s" 1: 37.5%  2: 37.5%" 44 para   s" 3: 12.5%  4: 12.5%" 44 para
   else
      s" 0: 6.25%  1: 25%  2: 37.5%" 44 para   s" 3: 25%  4: 6.25%" 44 para
   then ;
: capture-text$ ( -- a n )
   rules# blitz-rules = if s" LAND ON AN ENEMY: IT GOES BACK TO THE START, AND YOU ROLL AGAIN." exit then
   long-path? if s" LAND ON AN ENEMY: IT GOES BACK TO THE START."
   else s" LAND ON AN ENEMY IN THE MIDDLE: IT GOES BACK TO THE START." then ;
: rosette-text$ ( -- a n )
   long-path? if s" ROSETTE: ROLL AGAIN. NO ROSETTE IS SAFE."
   else s" ROSETTE: ROLL AGAIN. ON THE MIDDLE ONE, A PIECE IS SAFE." then ;
: wins-text$ ( -- a n )
   pieces# 5 = if s" 5 PIECES OUT WINS, BY EXACT ROLLS. NO MOVE: TURN LOST."
   else s" 7 PIECES OUT WINS, BY EXACT ROLLS. NO MOVE: TURN LOST." then ;
: rules-page {: width height ink scale :}
   scale to rules-k  ink to text-ink  width to rules-w
   34 to mini-top
   rules-w 16 - 8 /  height 230 - 3 /  min  32 min  14 max to page-c
   rules-w page-c 8 * - 2/ to page-x
   s" THE ROYAL GAME OF UR"  rules-w art-cw 20 * - 2/ 6  text-ink art-text
   18 rules-title
   mini-board
   s" IN" 4 mini-x rules-k / 8 -  3 page-c * 37 +  text-ink art-text
   s" OUT" 5 mini-x rules-k / 8 -  3 page-c * 37 +  text-ink art-text
   3 page-c * 50 + to line-y
   path-text$ 8 para
   line-y 4 + to line-y
   0 to die-dot   item-mid 30 icon-at  -1 0 art-die   \ no light on the drawing
   roll-text$ item-text
   line-y 2 - to line-y
   chances
   line-y 2 + to line-y
   tile  -1 art-piece
   capture-text$ item-text
   item-mid 22 icon-at  rosette
   rosette-text$ item-text
   tile  1 art-piece
   wins-text$ item-text ;
: intro-page {: width ink scale :}   \ before the rules: what the game is (SDL)
   scale to rules-k  ink to text-ink  width to rules-w
   s" THE ROYAL GAME OF UR"  rules-w art-cw 20 * - 2/ 6  text-ink art-text
   pixels
   rules-w 2/ 46 44 icon-at  rosette
   84 to line-y
   s" THIS BOARD, SOME 4500 YEARS OLD, WAS FOUND AT UR, IN IRAQ, BY LEONARD WOOLLEY IN THE 1920S. IT IS KEPT AT THE BRITISH MUSEUM." 8 para
   line-y 10 + to line-y
   s" IT IS ONE OF THE OLDEST BOARD GAMES KNOWN: A RACE OF TWO SIDES, WHERE THE DICE GIVE THE LUCK AND YOUR CHOICES THE REST." 8 para
   line-y 10 + to line-y
   s" ITS RULES WERE LOST. IRVING FINKEL, OF THE MUSEUM, REBUILT THEM WITH A BABYLONIAN CLAY TABLET, 2000 YEARS YOUNGER THAN THE BOARD." 8 para
   line-y 16 + rules-title ;

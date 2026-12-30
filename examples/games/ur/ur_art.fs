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
: seg {: u v x y w rgb | du dv :}   \ a line w units thick, from u v to x y
   x u - abs y v - abs > if 0 to du  w to dv else w to du  0 to dv then
   u v pt  x y pt  x du + y dv + pt  u du + v dv + pt  rgb ink ;

( ---- The colours of the boards ---- )
create styles
\ cell, other cell, lines, frame
$e8d6b0 , $dcc598 , $24408c , $14100e ,
$f0e6cc , $f0e6cc , $9c8a68 , $4a3c30 ,
$d0a264 , $bc8c50 , $5c3a1e , $3a2414 ,
$ffffff , $ffffff , $101010 , $101010 ,
: style@ ( i -- rgb )   board-style 4 * + cells styles + @ ;
$181008 constant line-col
: blue-col ( -- rgb )   bw? if line-col else $1f3c90 then ;
: ivory-col ( -- rgb )   bw? if $ffffff else $f4ead0 then ;
$a8321e constant red-col

( ---- The squares ---- )
: ringed {: u v :}   u v 13 line-col dsc  u v 10 ivory-col dsc  u v 6 blue-col dsc ;
: motif-dots5   -11 -11 ringed  11 -11 ringed  0 0 ringed  -11 11 ringed  11 11 ringed ;

: almond {: u v w h rgb | a b c d :}   \ an eye standing up, pointed top and bottom
   w 6 10 */ to a   h 6 10 */ to b   w 9 10 */ to c   h 3 10 */ to d
   u v h - pt  u a + v b - pt  u c + v d - pt  u w + v pt  u c + v d + pt  u a + v b + pt
   u v h + pt  u a - v b + pt  u c - v d + pt  u w - v pt  u c - v d - pt  u a - v b - pt
   rgb ink ;
: eye {: u v :}
   u v 7 11 line-col almond   u v 6 10 ivory-col almond
   u v 5 8 line-col almond    u v 4 7 ivory-col almond
   u v 5 blue-col dsc ;
: little-cross {: u v :}   u 3 - v 6 1 line-col rct   u v 3 - 1 7 line-col rct ;
: motif-eyes   \ four eyes, a band of little crosses between the two columns
   -13 -11 eye  13 -11 eye  -13 11 eye  13 11 eye
   -21 -1 42 1 line-col rct   -21 1 42 1 line-col rct
   -4 -21 1 42 line-col rct    4 -21 1 42 line-col rct
   0 -17 little-cross  0 -8 little-cross  0 8 little-cross  0 17 little-cross ;

: zigzag {: u v du dv au av n | x y mx my :}   \ n teeth from u v: step du dv, tips au av aside
   n 0 ?do
      u i du * + to x   v i dv * + to y
      x du 2/ + au + to mx   y dv 2/ + av + to my
      x y mx my 1 line-col seg
      mx my  x du +  y dv +  1 line-col seg
   loop ;
: five-small {: u v :}
   u v 4 blue-col dsc  u 4 - v 4 - 4 blue-col dsc  u 4 + v 4 - 4 blue-col dsc
   u 4 - v 4 + 4 blue-col dsc  u 4 + v 4 + 4 blue-col dsc ;
: zigzag-frame {: u v p n d | h t :}   \ around the point u v: n teeth of p units, d out
   n p * 2/ to h   p 2/ to t
   u h -  v d -  p 0  0 t         n zigzag
   u h -  v d +  p 0  0 t negate  n zigzag
   u d -  v h -  0 p  t 0         n zigzag
   u d +  v h -  0 p  t negate 0  n zigzag ;
: quarter {: u v :}   u v five-small  u v 4 5 10 zigzag-frame ;
: motif-quads   \ four small squares, five dots in a zigzag frame each
   -11 -11 quarter  11 -11 quarter  -11 11 quarter  11 11 quarter
   -21 0 42 1 line-col rct   0 -21 1 42 line-col rct ;
: big-five {: u v :}   u v 5 line-col dsc  u v 4 blue-col dsc ;
: band   \ four large teeth along each side, inside a thin line
   -21 -21 42 1 line-col rct   -21 20 42 1 line-col rct
   -21 -21 1 42 line-col rct   20 -21 1 42 line-col rct
   -20 -20 10 0 0 5 4 zigzag
   -20 20 10 0 0 -5 4 zigzag
   -20 -20 0 10 5 0 4 zigzag
   20 -20 0 10 -5 0 4 zigzag ;
: motif-zigzag   \ the band, a finer zigzag around the five dots
   band   0 0 6 4 12 zigzag-frame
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
: rosette-gold   \ a gold ground and frame, eight petals red and blue, outlined twice
   -23 -23 46 46 $a86810 rct   -21 -21 42 42 $ffd458 rct
   9 23 line-col petals   7 21 $ffeeb0 petals   5 19 line-col petals
   -1 to slant
   8 0 do
     i to turns  3 17  i 1 and if blue-col else red-col then petal
   loop
   0 to turns  0 to slant
   0 0 13 line-col dsc  0 0 9 red-col dsc ;
: rosette-bw   \ a flower drawn in black lines
   9 23 line-col petals   7 21 ivory-col petals
   5 19 line-col petals   3 17 ivory-col petals
   0 0 13 line-col dsc  0 0 9 ivory-col dsc  0 0 4 line-col dsc ;
: rosette ( -- )   bw? if rosette-bw else rosette-gold then ;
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
   u 3 - v bpt  u v 3 - bpt  u 3 + v bpt  u v 3 + bpt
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
   6 -4 16 diamonds-along    294 -4 8 diamonds-along
   6 148 16 diamonds-along   294 148 8 diamonds-along
   198 44 8 diamonds-along   198 100 8 diamonds-along
   388 6 12 diamonds-down ;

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

( ---- The dice: four tetrahedra seen from above ---- )
\ Three corners around, one up in the middle; two of the four are tipped green,
\ and the die counts when the one up is.
create die-u 0 , 19 , -19 , 0 ,      \ the corners, the one up last
create die-v -20 , 13 , 13 , 2 ,
: du ( k -- u )   cells die-u + @ ;
: dv ( k -- v )   cells die-v + @ ;
: die-pt ( k -- )   dup du swap dv pt ;
: toward ( k j n -- )   \ the point n sevenths of the way from corner k to corner j
   {: k j n :}
   k du  j du k du - n 7 */ +   k dv  j dv k dv - n 7 */ +  pt ;
: face {: a b rgb :}   a die-pt  b die-pt  3 die-pt  rgb ink ;
: cap {: k :}   \ the green tip of the corner k
   k 3 = if
      3 0 3 toward  3 1 3 toward  3 2 3 toward  $108028 ink
      0 2 4 $b8f0b0 dsc
   else
      k die-pt  k  k 1+ 3 mod  2 toward  k 3 3 toward  k  k 2 + 3 mod  2 toward
      $149830 ink
   then ;
: art-die {: up i | k :}   \ up: the corner in the middle is marked
   0 -23 pt  22 15 pt  -22 15 pt  $242a48 ink
   0 1 $bcc8ec face   1 2 $6a78a8 face   2 0 $98a8d8 face
   i 3 mod to k
   up if 3 cap  k cap
   else k 1+ 3 mod cap  k 2 + 3 mod cap then ;

( ---- The lights ---- )
: art-corners ( rgb -- )
   {: c :}
   -23 -23 46 3 c rct  -23 20 46 3 c rct  -23 -23 3 46 c rct  20 -23 3 46 c rct ;
: art-spot ( rgb -- )   >r  0 0 15 line-col dsc  0 0 12 r> dsc ;
create move-colours   \ one per possible move: a piece and its spot alike
$20c040 , $2090ff , $e838d0 , $00d0d8 , $9050ff , $f0e000 , $f03028 ,   \ red last: rosettes
: move-colour ( i -- rgb )   cells move-colours + @ ;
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
1 value rules-k     0 value rules-w     0 value text-ink
0 value line-y      0 value page-c      0 value page-x
: k* ( n -- px )   rules-k * ;
: pixels ( -- )   0 0 48 art-at ;                  \ one unit is one pixel
: icon-at ( x y size -- )   >r k* swap k* swap r> k* art-at ;
: fit ( a n width -- n' )   \ the characters of the next line, width at most
   {: a n w :}
   n w <= if n exit then
   w begin dup 0> if a over + c@ bl <> else 0 then while 1- repeat
   dup 0= if drop w then ;
: para {: a u x | n w :}   \ wrapped from x, down from line-y
   rules-w x - 8 - 8 / to w
   begin u 0> while
     a u w fit to n
     a n x line-y text-ink art-text   line-y 12 + to line-y
     n 1+ u min  dup a + to a  u swap - to u
   repeat ;
: dash {: x0 y0 x1 y1 w rgb | n i0 i1 dx dy :}   \ a dashed level or upright line
   x1 x0 - abs y1 y0 - abs max  10 k* /  1 max to n
   n 0 ?do
      x1 x0 - i n */ x0 + to i0   y1 y0 - i n */ y0 + to i1
      x1 x0 - i 10 * 6 + n 10 * */ x0 + to dx   y1 y0 - i 10 * 6 + n 10 * */ y0 + to dy
      y0 y1 = if i0 i1 w 2/ -  dx i0 -  w  rgb rct
      else i0 w 2/ -  i1  w  dy i1 -  rgb rct then
   loop ;
: mini-x ( col -- px )   page-c * page-x + page-c 2/ + k* ;
: mini-y ( row -- px )   page-c * 24 + page-c 2/ + k* ;
: path {: own mid w rgb :}   \ own, mid: the rows, in pixels
   4 mini-x own  0 mini-x own  w rgb dash
   0 mini-x own  0 mini-x mid  w rgb dash
   0 mini-x mid  7 mini-x mid  w rgb dash
   7 mini-x mid  7 mini-x own  w rgb dash
   7 mini-x own  5 mini-x own  w rgb dash ;
: way-end {: own r rgb | x :}   \ a dot where it starts, a head where it ends
   4 mini-x own r 2* rgb dsc
   5 mini-x to x
   x r 2* - own pt  x own r - pt  x own r + pt  rgb ink ;
: way-ends {: own rgb :}   own 7 k* $101010 way-end   own 4 k* rgb way-end ;
: mini-board {: | style :}   \ the plain board, so that the ways are seen
   board-style to style  2 to board-style
   3 0 do 8 0 do
     j 1 =  i 4 < or  i 5 > or  if
        i mini-x j mini-y page-c k* art-at   i j art-square
     then
   loop loop
   style to board-style
   pixels
   2 mini-y  1 mini-y page-c 6 / k* +   {: own mid :}
   own mid 7 k* $101010 path   own mid 3 k* $ffffff path
   own $ffffff way-ends
   0 mini-y  1 mini-y page-c 6 / k* -  to mid  to own
   own mid 3 k* $e02818 path   own $e02818 way-ends ;
: diagram {: width size scale :}   \ the board and the two ways, squares of size points
   scale to rules-k  width to rules-w  size to page-c
   rules-w page-c 8 * - 2/ to page-x
   mini-board ;
: ghost-die   \ an empty die: where the dice will come
   0 -23 pt  22 15 pt  -22 15 pt  $b09868 ink
   0 -16 pt  16 11 pt  -16 11 pt  $f4ead0 ink ;
: item-text ( a n -- )   \ beside its drawing, 32 points at least to the next
   line-y >r  44 para  line-y 8 + r> 32 + max to line-y ;
: item-mid ( -- x y )   24 line-y 10 + ;
: tile {: | style :}   \ a plain square under a piece, seen on any ground
   board-style to style  1 to board-style
   item-mid 28 icon-at  1 0 art-square   style to board-style ;
: rules-page {: width height ink scale :}
   scale to rules-k  ink to text-ink  width to rules-w
   rules-w 16 - 8 /  height 220 - 3 /  min  32 min  14 max to page-c
   rules-w page-c 8 * - 2/ to page-x
   s" THE ROYAL GAME OF UR"  rules-w 160 - 2/ 6  text-ink art-text
   mini-board
   s" IN" 4 mini-x rules-k / 8 -  3 page-c * 27 +  text-ink art-text
   s" OUT" 5 mini-x rules-k / 8 -  3 page-c * 27 +  text-ink art-text
   3 page-c * 40 + to line-y
   s" THE PATH: 4 SQUARES OF YOUR ROW, 8 OF THE MIDDLE, 2 OF YOURS, OUT." 8 para
   line-y 8 + to line-y
   item-mid 30 icon-at  -1 0 art-die
   s" ROLL: COUNT THE TOP MARKS, 0 TO 4. MOVE ONE PIECE, NOT ONTO YOURS." item-text
   tile  -1 art-piece
   s" LAND ON AN ENEMY IN THE MIDDLE: IT GOES BACK TO THE START." item-text
   item-mid 22 icon-at  rosette
   s" ROSETTE: ROLL AGAIN. ON THE MIDDLE ONE, A PIECE IS SAFE." item-text
   tile  1 art-piece
   s" 7 PIECES OUT WINS, BY EXACT ROLLS. NO MOVE: TURN LOST." item-text ;
: intro-page {: width ink scale :}   \ before the rules: what the game is (SDL)
   scale to rules-k  ink to text-ink  width to rules-w
   s" THE ROYAL GAME OF UR"  rules-w 160 - 2/ 6  text-ink art-text
   pixels
   rules-w 2/ 46 44 icon-at  rosette
   84 to line-y
   s" THIS BOARD, SOME 4500 YEARS OLD, WAS FOUND AT UR, IN IRAQ, BY LEONARD WOOLLEY IN THE 1920S. IT IS KEPT AT THE BRITISH MUSEUM." 8 para
   line-y 10 + to line-y
   s" IT IS ONE OF THE OLDEST BOARD GAMES KNOWN: A RACE OF 7 PIECES A SIDE, WHERE THE DICE GIVE THE LUCK AND YOUR CHOICES THE REST." 8 para
   line-y 10 + to line-y
   s" ITS RULES WERE LOST. IRVING FINKEL, OF THE MUSEUM, REBUILT THEM WITH A BABYLONIAN CLAY TABLET, 2000 YEARS YOUNGER THAN THE BOARD." 8 para ;

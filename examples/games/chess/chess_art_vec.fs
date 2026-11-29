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

\ The pieces as shapes, drawn at any size: the skin "vector" of ui_chess.fs.
\ Standard Forth. Each piece is a list of circles, ellipses, rectangles,
\ polygons and lines, on a square of 360 units (y goes down). It is drawn in
\ three passes: the shapes a little larger in the color of the outline (the
\ edges of a polygon as thick lines), the shapes in the color of the inside,
\ then the lines in the color of the details. Rows of pixels are filled by
\ spans, so a front end gives three deferred words:
\   vspan ( x0 x1 y -- )           a row of pixels, from x0 to x1 included
\   vstroke ( x0 y0 x1 y1 w -- )   a line w pixels thick (round ends)
\   vink ( class -- )              0 outline, 1 inside, 2 details
\ and draws a piece with  vector-piece ( kind x y size -- ), kind 1 to 6.

defer vspan ( x0 x1 y -- )
defer vstroke ( x0 y0 x1 y1 w -- )
defer vink ( class -- )

( ---- The shapes: a kind, then its numbers; 0 ends a list ---- )
\ 1 circle cx cy r   2 ellipse cx cy rx ry   3 rectangle x0 y0 x1 y1
\ 4 polygon n x1 y1 ... xn yn   5 line x0 y0 x1 y1 width   6 the foot below
create foot   3 , 70 , 295 , 290 , 339 ,
   4 , 4 , 90 , 300 , 270 , 300 , 250 , 270 , 110 , 270 ,
   5 , 100 , 275 , 260 , 275 , 12 ,   0 ,
create pawn-shapes   1 , 180 , 95 , 50 ,
   4 , 4 , 140 , 140 , 220 , 140 , 240 , 160 , 120 , 160 ,
   4 , 4 , 145 , 160 , 215 , 160 , 250 , 275 , 110 , 275 ,   6 ,   0 ,
create knight-shapes
   4 , 14 , 120 , 280 , 270 , 280 , 275 , 200 , 250 , 120 , 210 , 60 , 175 , 35 ,
     165 , 65 , 130 , 85 , 80 , 145 , 75 , 180 , 100 , 200 , 135 , 180 ,
     165 , 175 , 120 , 240 ,
   6 ,   5 , 160 , 105 , 160 , 105 , 26 ,   5 , 90 , 175 , 110 , 185 , 11 ,   0 ,
create bishop-shapes   1 , 180 , 40 , 24 ,   2 , 180 , 130 , 65 , 82 ,
   3 , 120 , 205 , 240 , 235 ,
   4 , 4 , 140 , 235 , 220 , 235 , 245 , 275 , 115 , 275 ,   6 ,
   5 , 155 , 90 , 205 , 145 , 13 ,   5 , 120 , 205 , 240 , 205 , 11 ,
   5 , 120 , 235 , 240 , 235 , 11 ,   0 ,
create rook-shapes
   4 , 12 , 90 , 45 , 126 , 45 , 126 , 76 , 154 , 76 , 154 , 45 , 206 , 45 ,
     206 , 76 , 234 , 76 , 234 , 45 , 270 , 45 , 270 , 115 , 90 , 115 ,
   4 , 4 , 105 , 115 , 255 , 115 , 235 , 140 , 125 , 140 ,
   3 , 125 , 140 , 235 , 250 ,
   4 , 4 , 125 , 250 , 235 , 250 , 260 , 275 , 100 , 275 ,   6 ,
   5 , 105 , 115 , 255 , 115 , 11 ,   5 , 125 , 250 , 235 , 250 , 11 ,   0 ,
create queen-shapes   1 , 70 , 80 , 22 ,   1 , 125 , 55 , 22 ,   1 , 180 , 42 , 22 ,
   1 , 235 , 55 , 22 ,   1 , 290 , 80 , 22 ,
   4 , 11 , 70 , 80 , 120 , 190 , 125 , 60 , 160 , 180 , 180 , 45 , 200 , 180 ,
     235 , 60 , 240 , 190 , 290 , 80 , 255 , 245 , 105 , 245 ,
   3 , 105 , 240 , 255 , 275 ,   6 ,   5 , 105 , 245 , 255 , 245 , 11 ,   0 ,
create king-shapes   3 , 166 , 8 , 194 , 90 ,   3 , 135 , 32 , 225 , 58 ,
   2 , 180 , 165 , 100 , 65 ,
   4 , 4 , 90 , 165 , 270 , 165 , 250 , 245 , 110 , 245 ,
   3 , 105 , 240 , 255 , 275 ,   6 ,
   5 , 180 , 100 , 180 , 225 , 11 ,   5 , 105 , 245 , 255 , 245 , 11 ,   0 ,
create piece-shapes   pawn-shapes , knight-shapes , bishop-shapes ,
   rook-shapes , queen-shapes , king-shapes ,

( ---- From units to pixels ---- )
0 value v-x   0 value v-y   0 value v-size
0 value grow       \ how much larger the shapes are in the pass of the outline, in units
0 value pass       \ 0 outline, 1 inside, 2 details
: floor/ ( n d -- q )   >r s>d r> fm/mod nip ;
: >px ( u -- px )   v-size * 180 + 360 floor/ ;   \ rounded
: row-u ( y -- u )   2* 1+ 360 * v-size 2* floor/ ;   \ the middle of a row, in units
: hspan ( a b y -- )   \ the pixels of row y whose middle is between a and b
   >r >px 1- swap >px swap
   2dup > if 2drop r> drop exit then
   v-x + swap v-x + swap r> v-y + vspan ;
: isqrt ( n -- r )
   dup 2 < if exit then
   dup >r 2/ begin dup r@ over / + 2/ 2dup > while nip repeat drop r> drop ;
: outline-px ( -- n )   v-size 12 + 24 / 1 max ;

( ---- Shapes, one row of pixels at a time ---- )
: circle-row {: cx cy r y | dy :}
   y row-u cy - to dy
   dy abs r > if exit then
   r r * dy dy * - isqrt  dup cx swap - swap cx + y hspan ;
: ellipse-row {: cx cy rx ry y | dy :}
   y row-u cy - to dy
   dy abs ry > if exit then
   ry ry * dy dy * - isqrt rx ry */  dup cx swap - swap cx + y hspan ;
: rect-row {: x0 y0 x1 y1 y | u :}
   y row-u to u
   u y0 < u y1 > or if exit then
   x0 x1 y hspan ;
create xs 16 cells allot   0 value #xs
: x@ ( i -- x )   cells xs + @ ;
: add-x ( x -- )   #xs 16 < if #xs cells xs + !  #xs 1+ to #xs else drop then ;
: sort-xs {: | k v :}   \ insertion sort of the crossings
   #xs 2 < if exit then
   #xs 1 do
     i x@ to v  i to k
     begin k 0> if k 1- x@ v > else 0 then while
       k 1- x@ k cells xs + !  k 1- to k
     repeat
     v k cells xs + !
   loop ;
: point ( a i -- x y )   2* cells + dup @ swap cell+ @ ;
: poly-row {: a n y | u ax ay bx by :}   \ a: the n points; even-odd rule
   y row-u to u  0 to #xs
   n 0 do
     a i point to ay to ax  a i 1+ n mod point to by to bx
     ay u > by u > <> if
       u ay - bx ax - by ay - */ ax + add-x
     then
   loop
   sort-xs
   #xs 1 > if #xs 1- 0 do i x@ i 1+ x@ y hspan 2 +loop then ;

( ---- Walking the list of a piece ---- )
: v-line ( x0 y0 x1 y1 w -- )   \ units to pixels
   v-size * 360 / 1 max >r
   >px v-y + >r >px v-x + >r >px v-y + >r >px v-x + r> r> r> r> vstroke ;
: poly-edges {: a n | w :}   \ the edges as thick lines, for the outline
   outline-px 2* 1+ to w
   n 0 do
     a i point >px v-y + swap >px v-x + swap
     a i 1+ n mod point >px v-y + swap >px v-x + swap  w vstroke
   loop ;
: do-circle {: a :}
   pass 2 < if v-size 0 ?do a @  a cell+ @  a 2 cells + @ grow +  i circle-row loop then ;
: do-ellipse {: a :}
   pass 2 < if v-size 0 ?do
     a @  a cell+ @  a 2 cells + @ grow +  a 3 cells + @ grow +  i ellipse-row
   loop then ;
: do-rect {: a :}
   pass 2 < if v-size 0 ?do
     a @ grow -  a cell+ @ grow -  a 2 cells + @ grow +  a 3 cells + @ grow +  i rect-row
   loop then ;
: do-poly {: a | n :}   \ the outline: the polygon and its edges as thick lines
   a @ to n
   pass 2 < if
     v-size 0 ?do a cell+ n i poly-row loop
     pass 0= if a cell+ n poly-edges then
   then ;
: do-line {: a :}
   pass 2 = if a @  a cell+ @  a 2 cells + @  a 3 cells + @  a 4 cells + @  v-line then ;
: walk-list ( a -- )
   begin dup @ ?dup while
     swap cell+ swap
     case
       1 of dup do-circle 3 cells + endof
       2 of dup do-ellipse 4 cells + endof
       3 of dup do-rect 4 cells + endof
       4 of dup do-poly dup @ 2* 1+ cells + endof
       5 of dup do-line 5 cells + endof
       6 of foot recurse endof
     endcase
   repeat drop ;
0 value v-list
: vector-piece ( kind x y size -- )   \ kind 1 to 6, x y the top left, size the side
   to v-size to v-y to v-x
   1- cells piece-shapes + @ to v-list
   3 0 do
     i to pass
     pass 0= if outline-px 360 v-size */ else 0 then to grow
     i vink  v-list walk-list
   loop ;

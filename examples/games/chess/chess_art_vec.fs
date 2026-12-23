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

\ The pieces as shapes, drawn at any size: the skin "vector" of ui_chess.fs.
\ Standard Forth. Each piece is a list of circles, ellipses, rectangles,
\ polygons and lines, on a square of 360 units (y goes down). It is drawn in
\ three passes: the shapes a little larger in the color of the outline, the
\ shapes in the color of the inside, then the lines in the color of the
\ details. Every shape becomes a polygon, so a front end gives only two
\ deferred words:
\   vpolygon ( a n -- )   fills n points: x y cells, in sixteenths of a pixel
\   vink ( class -- )     0 outline, 1 inside, 2 details
\ and draws a piece with  vector-piece ( kind x y size -- ), kind 1 to 6.
\ vdisc ( x y r -- ) fills a disc, in sixteenths of a pixel too.

defer vpolygon ( a n -- )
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

( ---- Polygons in sixteenths of a pixel ---- )
create points 64 2* cells allot   0 value #points
: point0 ( -- )   0 to #points ;
: point, ( x y -- )
   #points 64 < 0= if 2drop exit then
   #points 2* cells points + >r  r@ cell+ !  r> !  #points 1+ to #points ;
: fill-points ( -- )   points #points vpolygon ;
: isqrt ( n -- r )
   dup 2 < if exit then
   dup >r 2/ begin dup r@ over / + 2/ 2dup > while nip repeat drop r> drop ;

\ the cosines of 0 to 90 degrees, 32 steps for the full turn, times 16384
create cosines 16384 , 16069 , 15137 , 13623 , 11585 , 9102 , 6270 , 3196 , 0 ,
: cosine ( i -- n )   \ i in 32ths of a turn
   31 and
   dup 16 > if 32 swap - then
   dup 8 > if 16 swap - cells cosines + @ negate else cells cosines + @ then ;
: sine ( i -- n )   24 + cosine ;
: vellipse {: x y rx ry :}
   point0
   32 0 do  rx i cosine 16384 */ x +  ry i sine 16384 */ y +  point,  loop
   fill-points ;
: vdisc ( x y r -- )   dup vellipse ;
: quad {: x0 y0 x1 y1 x2 y2 x3 y3 :}
   point0 x0 y0 point, x1 y1 point, x2 y2 point, x3 y3 point, fill-points ;
: vsegment {: x0 y0 x1 y1 h | dx dy len nx ny :}   \ 2h thick, round ends
   x1 x0 - to dx  y1 y0 - to dy
   dx dx * dy dy * + isqrt to len
   len if
     dy negate h len */ to nx  dx h len */ to ny
     x0 nx + y0 ny +  x1 nx + y1 ny +  x1 nx - y1 ny -  x0 nx - y0 ny -  quad
   then
   x0 y0 h vdisc  x1 y1 h vdisc ;

( ---- From units to pixels ---- )
0 value v-x   0 value v-y   0 value v-size
0 value grow       \ how much larger the shapes are in the pass of the outline, in units
0 value thinnest   \ a pixel, in units
0 value pass       \ 0 outline, 1 inside, 2 details
: >len ( u -- n )   v-size 16 * 360 */ ;
: >x ( u -- x )   >len v-x + ;
: >y ( u -- y )   >len v-y + ;

( ---- Walking the list of a piece ---- )
: poly-point ( a i -- x y )   2* cells + dup @ >x swap cell+ @ >y ;
: do-circle {: a :}
   pass 2 < if a @ >x  a cell+ @ >y  a 2 cells + @ grow + >len  vdisc then ;
: do-ellipse {: a :}
   pass 2 < if
     a @ >x  a cell+ @ >y  a 2 cells + @ grow + >len  a 3 cells + @ grow + >len  vellipse
   then ;
: do-rect {: a | x0 y0 x1 y1 :}
   pass 2 < if
     a @ grow - >x to x0  a cell+ @ grow - >y to y0
     a 2 cells + @ grow + >x to x1  a 3 cells + @ grow + >y to y1
     x0 y0 x1 y0 x1 y1 x0 y1 quad
   then ;
: do-poly {: a | n :}   \ the outline: the polygon and its edges as thick lines
   a @ to n
   pass 2 < if
     point0  n 0 do a cell+ i poly-point point, loop  fill-points
     pass 0= if
       n 0 do
         a cell+ i poly-point  a cell+ i 1+ n mod poly-point  grow >len vsegment
       loop
     then
   then ;
: do-line {: a :}
   pass 2 = if
     a @ >x  a cell+ @ >y  a 2 cells + @ >x  a 3 cells + @ >y
     a 4 cells + @ thinnest max >len 2/  vsegment
   then ;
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
   to v-size  16 * to v-y  16 * to v-x
   360 v-size 1 max / to thinnest
   1- cells piece-shapes + @ to v-list
   3 0 do
     i to pass
     pass 0= if 12 thinnest max else 0 then to grow
     i vink  v-list walk-list
   loop ;

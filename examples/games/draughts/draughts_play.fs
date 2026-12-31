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

\ A game of draughts played with the mouse, for gfx_draughts.fs and
\ ui_draughts.fs: the piece taken, the last move, who the computer is,
\ taking back, changing sides. Standard Forth, on top of draughts.fs. A
\ front end gives the two deferred words: moved ( count -- ) after each move,
\ with the number of pieces taken (a sound), and changed ( -- ) when the
\ board is to be drawn again. Squares are numbered 1 to 50, 0 for none.

-1 value computer      \ the color of the computer, 0 for two players
0 value flipped        \ the board seen from black
0 value selected       \ the square of the piece taken, 0 for none
0 value last?          \ true once a move has been played
create last-move /move cells allot
defer moved ( count -- )
defer changed ( -- )

: computer-turn? ( -- f )   side computer =  outcome 0= and ;
: play-move ( m -- )
   dup last-move /move cells move  -1 to last?
   dup m-count swap make-move
   0 to selected  moved changed ;
: find-move {: f t -- m :}   \ the first legal move from f to t
   legal 0 ?do
     i legal-move dup m-from f =  over m-to t = and if unloop exit then drop
   loop 0 ;
: target? {: n -- f :}   \ a square where the piece taken can go
   selected 0= if 0 exit then
   legal 0 ?do
     i legal-move dup m-from selected =  swap m-to n =  and if -1 unloop exit then
   loop 0 ;
: movable? {: n -- f :}   \ a piece of the side to move that has a legal move
   legal 0 ?do i legal-move m-from n = if -1 unloop exit then loop 0 ;
: last-square? ( n -- f )   \ a square of the last move: from, to, or taken
   last? 0= if drop 0 exit then
   dup last-move m-from =  over last-move m-to = or if drop -1 exit then
   last-move m-count 0 ?do dup last-move i m-taken = if drop -1 unloop exit then loop
   drop 0 ;
: click ( n -- )   \ a click on a square: take a piece, or move it there
   outcome computer-turn? or if drop exit then
   dup 0= if drop exit then
   dup movable? if to selected changed exit then
   selected 0= if drop exit then
   selected swap find-move ?dup if play-move else 0 to selected changed then ;
: computer-plays ( -- )   think ?dup if play-move then ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then
   0 to last?  0 to selected  changed ;
: restart ( -- )   new-game  0 to last?  0 to selected  changed ;
: play-as ( color -- )   negate to computer  computer 0> to flipped  0 to selected  changed ;
: change-sides ( -- )   computer if computer else side negate then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer if 0 else side negate then to computer  changed ;

( ---- Squares on the screen: size is the side of a square, in pixels ---- )
: >screen {: row col size -- x y :}   \ the top left of a square of the board
   flipped if 9 col - 9 row - else col row then  size * swap size * swap ;
: num>screen ( n size -- x y )   >r num>sq dup sq-row swap sq-col r> >screen ;
: screen> {: x y size -- n :}   \ the dark square at x y, from the top left; 0 for none
   x 0< y 0< or if 0 exit then
   x size / y size /  2dup 10 < swap 10 < and 0= if 2drop 0 exit then
   flipped if 9 swap - swap 9 swap - swap then   ( col row )
   2dup + 1 and 0= if 2drop 0 exit then
   swap rc>sq sq>num ;

( ---- Without a mouse: the arrows move a cursor, the space bar clicks ---- )
0 value kbd            \ -1 while the cursor is used; a click of the mouse puts it away
1 value kbd-x   0 value kbd-y   \ its square, as the board is seen: always a dark one
: kbd-num ( -- n )   kbd-x kbd-y 1 screen> ;
: cursor? ( -- f )   kbd  outcome 0= and  computer-turn? 0= and ;
: kbd-off ( -- )   kbd if 0 to kbd changed then ;
: kbd-home ( -- )   \ on a piece that may move
   51 1 do i movable? if i 1 num>screen to kbd-y to kbd-x leave then loop ;
: cursor-move {: dx dy :}   ( dx dy -- )   \ left and right: the next dark square of the row
   kbd if
      kbd-x dx 2* + dup 0 10 within if to kbd-x else drop then
      kbd-y dy + dup 0 10 within dy 0<> and if to kbd-y  kbd-x 1 xor to kbd-x else drop then
   else -1 to kbd  kbd-home then changed ;
: kbd-play ( -- )   cursor? if kbd-num click then ;

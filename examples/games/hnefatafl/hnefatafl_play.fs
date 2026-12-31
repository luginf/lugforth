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

\ A game of Hnefatafl played with the mouse, for gfx_hnefatafl.fs and
\ gl_hnefatafl.fs: the piece taken in hand, the last move, who the computer
\ is, taking back, changing sides. On top of hnefatafl.fs. A front end gives
\ the two deferred words: moved ( count -- ) after each move, with the number
\ of pieces taken (a sound), and changed ( -- ) when the board is to be
\ drawn again. Squares are numbered 0 to 120, -1 for none.

1 value computer       \ the side of the computer: the attackers at first; 0 two players
-1 value selected      \ the square of the piece in hand
0 value result         \ outcome, kept: it is looked at often
defer moved ( count -- )
defer changed ( -- )

: computer-turn? ( -- f )   side computer =  result 0= and ;
: play-move ( m -- )
   make-move  -1 to selected  outcome to result  taken moved changed ;
: find-move {: f t -- m :}   \ the legal move from f to t, -1 none
   legal 0 ?do
      i legal-move dup m-from f =  over m-to t = and if unloop exit then drop
   loop -1 ;
: target? {: n -- f :}
   selected 0< if 0 exit then  selected n find-move -1 <> ;
: movable? {: n -- f :}
   legal 0 ?do i legal-move m-from n = if -1 unloop exit then loop 0 ;
: last-square? ( n -- f )
   moves# 0= if drop 0 exit then
   moves# 1- undo-slot @  over swap 2dup m-from = >r m-to = r> or nip ;
: taken-square? ( n -- f )
   taken 0 ?do i taken-sq over = if drop -1 unloop exit then loop drop 0 ;
: click ( n -- )
   result computer-turn? or if drop exit then
   dup 0< if drop exit then
   dup movable? if to selected changed exit then
   selected 0< if drop exit then
   selected swap find-move dup -1 = if drop -1 to selected changed else play-move then ;
: computer-plays ( -- )   think ?dup if play-move then ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   computer if moves# 1 = side computer <> and if exit then then   \ its opening move
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then
   -1 to selected  outcome to result  changed ;
: restart ( -- )   new-game  0 to result  -1 to selected  changed ;
: change-sides ( -- )   computer if computer negate else side negate then to computer  -1 to selected  changed ;
: two-players ( -- )   computer if 0 else side negate then to computer  changed ;

( ---- Without a mouse: the arrows move a cursor, the space bar clicks ---- )
0 value kbd
5 value kbd-x   3 value kbd-y
: kbd-num ( -- n )   kbd-y 11 * kbd-x + ;
: cursor? ( -- f )   kbd  result 0= and  computer-turn? 0= and ;
: kbd-off ( -- )   kbd if 0 to kbd changed then ;
: cursor-move {: dx dy :}   ( dx dy -- )
   kbd if
      kbd-x dx + 0 max 10 min to kbd-x
      kbd-y dy + 0 max 10 min to kbd-y
   else -1 to kbd then changed ;
: kbd-play ( -- )   cursor? if kbd-num click then ;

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

\ A game of Reversi played with the mouse, for gfx_reversi.fs and
\ ui_reversi.fs: the last move, who the computer is, taking back, changing
\ sides. Standard Forth, on top of reversi.fs. A front end gives the two
\ deferred words: moved ( count -- ) after each move, with the number of discs
\ turned (a sound), and changed ( -- ) when the board is to be drawn again.
\ Squares are numbered 0 to 63, -1 for none.

-1 value computer      \ the color of the computer, 0 for two players
-1 value last-n        \ the square of the last move, -1 when there is none
create last-flips 24 cells allot   0 value last-count
defer moved ( count -- )
defer changed ( -- )

: computer-turn? ( -- f )   side computer =  outcome 0= and ;
: keep-flips ( -- )   \ the discs turned by the move just made, as a pass may follow
   flipped# to last-count  last-count 0 ?do i flipped@ last-flips i cells + ! loop ;
: play-move ( n -- )
   dup to last-n  make-move  keep-flips  last-count settle  moved changed ;
: last-square? ( n -- f )   last-n = ;
: turned? ( n -- f )   \ a disc turned by the last move
   last-n 0< if drop 0 exit then
   last-count 0 ?do dup last-flips i cells + @ = if drop -1 unloop exit then loop drop 0 ;
: click ( n -- )   \ a click on a square: play there when it is a move
   outcome computer-turn? or if drop exit then
   dup 0< if drop exit then
   dup legal? if play-move else drop then ;
: computer-plays ( -- )   think dup 0< if drop else play-move then ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   begin
      unmake-move
      was-pass?  moves# 0> and
      computer if side computer = moves# 0> and or then
   while repeat
   -1 to last-n  changed ;
: restart ( -- )   new-game  -1 to last-n  changed ;
: play-as ( color -- )   negate to computer  restart ;
: change-sides ( -- )   computer if computer else side negate then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer if 0 else side negate then to computer  changed ;

( ---- Squares on the screen: size is the side of a square, in pixels ---- )
: n>screen ( n size -- x y )   >r 8 /mod r@ * swap r> * swap ;
: screen> {: x y size -- n :}   \ the square at x y, from the top left; -1 for none
   x 0< y 0< or if -1 exit then
   x size /  y size /  2dup 8 < swap 8 < and 0= if 2drop -1 exit then
   8 * + ;

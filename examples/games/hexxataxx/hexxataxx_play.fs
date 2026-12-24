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

\ A game of Ataxx or Hexxagon played with the mouse, for gfx_hexxataxx.fs and
\ ui_hexxataxx.fs: the piece chosen, the last move, who the computer is, taking
\ back, changing sides. Standard Forth, on top of ataxx.fs. A move takes two
\ clicks: a piece of yours (the cells one or two steps away light up), then
\ the cell it goes to. A front end gives the two deferred words: moved
\ ( count -- ) after each move, with the number of pieces turned (a sound), and
\ changed ( -- ) when the board is to be drawn again; and cell-xy
\ ( n -- x y ), the center of a cell on its screen, for nearest-cell.
\ Cells are numbered from 0, -1 for none.

-1 value computer      \ the color of the computer, 0 for two players
-1 value last-m        \ the last move made, -1 when there is none
-1 value selected      \ the piece chosen, -1 for none
create last-flips 16 cells allot   0 value last-count
defer moved ( count -- )
defer changed ( -- )
defer cell-xy ( n -- x y )

: computer-turn? ( -- f )   side computer =  outcome 0= and ;
: keep-flips ( -- )   \ the pieces turned by the move just made, as a pass may follow
   flipped# 16 min to last-count
   last-count 0 ?do i flipped@ last-flips i cells + ! loop ;
: play-move ( m -- )
   dup to last-m  make-move  keep-flips  -1 to selected
   last-count settle  moved changed ;
: last-to ( -- n )   last-m 0< if -1 else last-m mv>to then ;
: last-from ( -- n )   \ the cell a jump left, -1 for a clone or no move
   last-m 0< if -1 exit then  last-m clone? if -1 else last-m mv>from then ;
: last-cell? ( n -- f )   last-to = ;
: turned? ( n -- f )   \ a piece turned by the last move
   last-m 0< if drop 0 exit then
   last-count 0 ?do dup last-flips i cells + @ = if drop -1 unloop exit then loop drop 0 ;
: target-kind ( n -- 0|1|2 )   \ what the chosen piece can do with the cell n: nothing, clone, jump
   selected 0< if drop 0 exit then
   dup 0< if drop 0 exit then
   selected swap step-kind ;
: click ( n -- )   \ a click on a cell: choose a piece, or play to there
   outcome computer-turn? or if drop exit then
   dup 0< if drop -1 to selected changed exit then
   dup square@ wall = if drop -1 to selected changed exit then
   dup square@ side = if
      dup selected = if drop -1 to selected
      else dup movable? if to selected else drop -1 to selected then then
      changed exit
   then
   selected 0< if drop exit then
   selected swap move-for  dup 0< if drop -1 to selected changed else play-move then ;
: computer-plays ( -- )   think dup 0< if drop else play-move then ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   begin
      unmake-move
      was-pass?  moves# 0> and
      computer if side computer = moves# 0> and or then
   while repeat
   -1 to last-m  -1 to selected  changed ;
: restart ( -- )   new-game  -1 to last-m  -1 to selected  changed ;
: play-as ( color -- )   negate to computer  restart ;
: change-sides ( -- )   computer if computer else side negate then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer if 0 else side negate then to computer  -1 to selected  changed ;

( ---- Cells on the screen ---- )
: nearest-cell {: x y rr | best bd d cx cy :}   \ the cell whose center is within rr of x y, else -1
   -1 to best   rr rr * to bd
   cells# 0 do
      i square@ wall <> if
         i cell-xy to cy to cx
         cx x - dup *  cy y - dup * +  to d
         d bd < if d to bd i to best then
      then
   loop best ;

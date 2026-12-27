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

\ A game of Mortelle played with the mouse, for gfx_mortelle.fs and
\ ui_mortelle.fs: the piece chosen, the cells it can go to, the last move, who
\ the computer is, taking back, changing sides. Standard Forth, on top of
\ mortelle.fs. A move takes two clicks: a piece of yours (the cells it can
\ reach light up), then the cell. A Mason can also build: press b (or click
\ the chosen Mason again) to light the cells where it can build, then click one.
\ A front end gives the three deferred words: moved ( kind -- ) after each move
\ (the kind of move-kind, a sound), changed ( -- ) when the board is to be drawn
\ again, and cell-xy ( n -- x y ), the center of a cell on its screen, for
\ nearest-cell. Cells are numbered from 0, -1 for none.
\
\   target-kind ( n -- k )   what the chosen piece does on the cell n: 0 nothing, else the
\                            kind of move-kind (1 step, 2 takes, 3 destroys, 4 builds)
\   building ( -- f )        the chosen Mason is shown where it builds, not where it walks

-1 value computer      \ the color of the computer, 0 for two players
-1 value last-m        \ the last move made, -1 when there is none
-1 value last-kind     \ what it did
-1 value selected      \ the piece chosen, -1 for none
0 value building       \ the lights show the buildings of the chosen Mason
create targets 64 cells allot
defer moved ( kind -- )
defer changed ( -- )
defer cell-xy ( n -- x y )

: computer-turn? ( -- f )   side computer =  outcome 0= and ;
: target-kind ( n -- k )   dup 0< if drop 0 else cells targets + @ then ;
: movable? ( n -- f )   \ a piece of side with a move
   #legal 0 ?do dup i legal-move mv>from = if drop -1 unloop exit then loop drop 0 ;
: aim ( -- )   \ the cells the chosen piece can reach, from the legal moves
   64 0 do 0 targets i cells + ! loop
   selected 0< if exit then
   #legal 0 ?do
      i legal-move
      dup mv>from selected =  over build? building = and if
         dup move-kind  over mv>to cells targets + !
      then drop
   loop ;
: can-build? ( -- f )   \ the chosen piece is a Mason with a building to make
   selected 0< if 0 exit then
   #legal 0 ?do i legal-move dup mv>from selected = swap build? and if -1 unloop exit then loop 0 ;
: choose ( n -- )   \ a piece of yours, or nothing (-1)
   to selected  0 to building  aim ;
: play-move ( m -- )
   dup to last-m  dup move-kind to last-kind  make-move
   -1 to selected  0 to building  settle  legal drop  aim
   last-kind moved changed ;
: last-to ( -- n )   last-m 0< if -1 else last-m mv>to then ;
: last-from ( -- n )   \ the cell a piece left, -1 for a building or no move
   last-m 0< if -1 exit then  last-m build? if -1 else last-m mv>from then ;
: last-cell? ( n -- f )   last-to = ;
: toggle-build ( -- )   \ the lights of the chosen Mason: where it walks, where it builds
   can-build? 0= if exit then
   building 0= to building  aim  changed ;
: click ( n -- )   \ a click on a cell: choose a piece, or play to there
   outcome computer-turn? or if drop exit then
   dup 0< if drop -1 choose changed exit then
   dup target-kind if
      selected swap building mk-move play-move exit
   then
   dup square@ side * 0> if
      dup selected = if
         drop can-build? if toggle-build else -1 choose changed then exit
      then
      dup movable? if choose else drop -1 choose then
      changed exit
   then
   drop -1 choose changed ;
: computer-plays ( -- )   think dup 0< if drop else play-move then ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   begin
      unmake-move
      was-pass?  moves# 0> and
      computer if side computer = moves# 0> and or then
   while repeat
   -1 to last-m  -1 to last-kind  0 to passed  legal drop  -1 choose  changed ;
: restart ( -- )   new-game  -1 to last-m  -1 to last-kind  legal drop  -1 choose  changed ;
: play-as ( color -- )   negate to computer  restart ;
: change-sides ( -- )   computer if computer else side negate then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer if 0 else side negate then to computer  -1 choose  changed ;

( ---- Cells on the screen ---- )
: nearest-cell {: x y rr | best bd d cx cy :}   \ the cell whose center is within rr of x y, else -1
   -1 to best   rr rr * to bd
   cells# 0 do
      i cell-xy to cy to cx
      cx x - dup *  cy y - dup * +  to d
      d bd < if d to bd i to best then
   loop best ;

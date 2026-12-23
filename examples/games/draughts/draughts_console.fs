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

\ Draughts on 10x10 (the French rules) in a terminal, against the computer,
\ with the words of Forth 2012 only (as the engine draughts.fs):
\   lugforth examples/games/draughts/draughts_console.fs
\ Type a move by its squares, 32-28, or 28x19 for a capture (28x17x39 for
\ the squares of a longer one: the first and the last count), or a command:
\ help lists them. The numbers of the squares are beside each row.

[defined] new-game 0= [if] include draughts.fs [then]

-1 value computer    \ the color the computer plays: -1 black, 1 white, 0 none
0 value quitting
0 value flipped      \ the board seen from black

( ---- The board ---- )
: piece>char ( p -- c )   \ w b men, W B kings, . an empty dark square
   case 1 of [char] w endof  2 of [char] W endof
        -1 of [char] b endof -2 of [char] B endof
        [char] . swap
   endcase ;
0 value row
: view ( i -- n )   flipped if 9 swap - then ;
: .row ( i -- )
   view to row  ."    | "
   10 0 do
     i view  dup row + 1 and if row swap rc>sq sq@ piece>char emit space
     else drop 2 spaces then
   loop
   ." |  " row 5 * 1+ 2 .r ." -" row 5 * 5 + 2 .r cr ;
: rule ( -- )   ."    +---------------------+" cr ;
: show-board ( -- )   cr rule 10 0 do i .row loop rule ;
: .side ( color -- )   0> if ." White" else ." Black" then ;
: show-numbers ( -- )   \ the number of each dark square, as on the board
   cr 10 0 do
     ."    " i view to row
     10 0 do
       i view  dup row + 1 and if row 5 * swap 2/ + 1+ 3 .r else drop 3 spaces then
     loop cr
   loop ;

( ---- The end of a game ---- )
: .outcome ( -- )   \ what the position says, after a move
   outcome case
     1 of side negate .side ."  wins: " side .side ."  cannot move." cr endof
     2 of ." Draw: 25 moves of each side with kings only." cr endof
     3 of ." Draw: a king against a king." cr endof
   endcase ;
: over? ( -- f )   outcome 0<> ;

( ---- The computer ---- )
: computer-move ( -- )
   ." Thinking (level " level 1 .r ." )..." cr
   think ?dup if
     ." I play " dup move>s type cr  make-move
     show-board .outcome
   then ;
: computer-turn? ( -- f )   side computer =  over? 0= and ;

( ---- Commands ---- )
0 value cmd-a   0 value cmd-n          \ what is left of the line
: skip-blanks ( -- )
   begin cmd-n 0> if cmd-a c@ bl = else 0 then while
     cmd-a char+ to cmd-a  cmd-n 1- to cmd-n
   repeat ;
: next-word ( -- a n )   \ the next word of the line, 0 0 at its end
   skip-blanks  cmd-a 0
   begin dup cmd-n < if over over + c@ bl <> else 0 then while 1+ repeat
   dup cmd-a + to cmd-a  cmd-n over - to cmd-n ;
: is? ( a n a2 n2 -- f )   compare 0= ;

: .help ( -- )
   ." Moves: 32-28, or 28x19 for a capture (28x17x39: the first and last" cr
   ." squares count). Taking is compulsory, the longest capture too." cr
   ." moves      the legal moves" cr
   ." numbers    the numbers of the squares" cr
   ." undo       take back your last move" cr
   ." new        a new game" cr
   ." white      play white (the computer plays black)" cr
   ." black      play black (the computer plays white)" cr
   ." two        two players, no computer" cr
   ." go         the computer plays the side to move" cr
   ." level N    how far the computer looks, 1 (quick) to 9 (slow)" cr
   ." board      the board again" cr
   ." fen TEXT   a position in the FEN of PDN, W:W31-50:B1-20" cr
   ." quit       leave" cr ;
: .moves ( -- )
   legal 0 ?do i legal-move move>s type space loop cr ;
: undo ( -- )   \ back to the last position where it was your turn
   moves# 0= if ." Nothing to take back." cr exit then
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then
   show-board ;
: new ( -- )   new-game show-board ;
: play-as ( color -- )   negate to computer  computer 0> to flipped  show-board ;
: set-level ( -- )
   next-word 1 = if c@ [char] 0 - dup 1 10 within if to level
     ." Level " level 1 .r cr exit then then
   drop ." Give a level from 1 to 9: level 6" cr ;
: try-move ( a n -- )
   over? if 2drop ." The game is over: new, or undo." cr exit then
   >move if make-move show-board .outcome
   else ." Not a legal move here (moves lists them)." cr then ;
: command ( a n -- )   \ one line typed
   to cmd-n to cmd-a  next-word
   dup 0= if 2drop exit then
   2dup s" quit" is? if 2drop -1 to quitting exit then
   2dup s" help" is? if 2drop .help exit then
   2dup s" moves" is? if 2drop .moves exit then
   2dup s" numbers" is? if 2drop show-numbers exit then
   2dup s" undo" is? if 2drop undo exit then
   2dup s" new" is? if 2drop new exit then
   2dup s" white" is? if 2drop 1 play-as exit then
   2dup s" black" is? if 2drop -1 play-as exit then
   2dup s" two" is? if 2drop 0 to computer exit then
   2dup s" go" is? if 2drop side to computer exit then
   2dup s" level" is? if 2drop set-level exit then
   2dup s" board" is? if 2drop show-board exit then
   2dup s" fen" is? if 2drop skip-blanks cmd-a cmd-n setup show-board exit then
   try-move ;

( ---- The game ---- )
create input 80 chars allot
: ask-move ( -- )   side .side ."  to play, your move (help): " ;
: draughts ( -- )
   0 to quitting
   cr ." Draughts on 10x10, the French rules. Type help for the commands." cr
   show-board
   begin quitting 0= while
     computer-turn? if computer-move
     else ask-move input 80 accept cr input swap command then
   repeat ;

[defined] draughts-no-run 0= [if] new-game draughts bye [then]

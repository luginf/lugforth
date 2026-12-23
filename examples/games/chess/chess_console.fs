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

\ Chess in a terminal, against the computer, with the words of Forth 2012
\ only (as the engine chess.fs):
\   lugforth examples/games/chess/chess_console.fs
\ Type a move as its two squares, e2e4 (e7e8n to promote to a knight; the
\ queen is taken when nothing is said), or a command: help lists them.

[defined] new-game 0= [if] include chess.fs [then]

-1 value computer    \ the color the computer plays: -1 black, 1 white, 0 none
0 value quitting
0 value flipped      \ the board seen from black

( ---- The board ---- )
: board-file ( i -- file )   flipped if 7 swap - then ;
: board-rank ( i -- rank )   flipped 0= if 7 swap - then ;
0 value row
: .files ( -- )   ."     " 8 0 do i board-file [char] a + emit space loop cr ;
: .row ( i -- )
   board-rank to row
   row 1+ 1 .r ."  | "
   8 0 do i board-file row piece@ piece>char emit space loop
   ." | " row 1+ 1 .r cr ;
: show-board ( -- )
   cr .files ."   +-----------------+" cr
   8 0 do i .row loop
   ."   +-----------------+" cr .files ;
: .side ( color -- )   0> if ." White" else ." Black" then ;

( ---- The end of a game ---- )
: .outcome ( -- )   \ what the position says, after a move
   outcome case
     1 of ." Checkmate: " side negate .side ."  wins." cr endof
     2 of ." Stalemate: a draw." cr endof
     3 of ." Draw: fifty moves without a capture or a pawn move." cr endof
     4 of ." Draw: no material to mate." cr endof
     drop in-check? if ." Check." cr then 0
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
   ." Moves: e2e4, e1g1 to castle, e7e8n to promote to a knight." cr
   ." moves      the legal moves" cr
   ." undo       take back your last move" cr
   ." new        a new game" cr
   ." white      play white (the computer plays black)" cr
   ." black      play black (the computer plays white)" cr
   ." two        two players, no computer" cr
   ." go         the computer plays the side to move" cr
   ." level N    how far the computer looks, 1 (quick) to 6 (slow)" cr
   ." board      the board again" cr
   ." fen TEXT   a position written in FEN" cr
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
   next-word 1 = if c@ [char] 0 - dup 1 7 within if to level
     ." Level " level 1 .r cr exit then then
   drop ." Give a level from 1 to 6: level 3" cr ;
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
   2dup s" undo" is? if 2drop undo exit then
   2dup s" new" is? if 2drop new exit then
   2dup s" white" is? if 2drop 1 play-as exit then
   2dup s" black" is? if 2drop -1 play-as exit then
   2dup s" two" is? if 2drop 0 to computer exit then
   2dup s" go" is? if 2drop side to computer exit then
   2dup s" level" is? if 2drop set-level exit then
   2dup s" board" is? if 2drop show-board exit then
   2dup s" fen" is? if 2drop skip-blanks cmd-a cmd-n fen! show-board exit then
   try-move ;

( ---- The game ---- )
create input 80 chars allot
: ask-move ( -- )   side .side ."  to play, your move (help): " ;
: chess ( -- )
   0 to quitting
   cr ." Chess in Forth. Type help for the commands." cr
   show-board
   begin quitting 0= while
     computer-turn? if computer-move
     else ask-move input 80 accept cr input swap command then
   repeat ;

[defined] chess-no-run 0= [if] new-game chess bye [then]

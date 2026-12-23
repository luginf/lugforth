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

\ Reversi (Othello) in a terminal, against the computer, with the words of
\ Forth 2012 only (as the engine reversi.fs):
\   lugforth examples/games/reversi/reversi_console.fs
\ Type a move by its square, d3 (a column a to h, a row 1 to 8 from the top),
\ or a command: help lists them. x is black, o is white, + a move you can play.

[defined] new-game 0= [if] include reversi.fs [then]

-1 value computer    \ the color the computer plays: -1 white, 1 black, 0 none
0 value quitting
0 value hints        \ show the legal moves with a +

( ---- The board ---- )
: piece>char ( p -- c )   case 1 of [char] x endof  -1 of [char] o endof  [char] . swap endcase ;
: .square ( n -- )
   dup square@ ?dup if nip piece>char emit exit then
   hints over legal? and if drop [char] + emit exit then
   drop [char] . emit ;
: .row ( r -- )
   dup 1+ 3 .r space  8 0 do dup 8 * i + .square space loop  drop ;
: show-board ( -- )
   cr ."     a b c d e f g h" cr
   8 0 do i .row cr loop
   ."     x " 1 discs . ."  o " -1 discs . cr ;
: .side ( color -- )   0> if ." Black" else ." White" then ;

( ---- The end of a game ---- )
: .outcome ( -- )   \ what the position says, after a move
   outcome case
     1 of ." Black wins " 1 discs . ." to " -1 discs . cr endof
     2 of ." White wins " -1 discs . ." to " 1 discs . cr endof
     3 of ." A draw, " 1 discs . ." discs each." cr endof
   endcase ;
: over? ( -- f )   outcome 0<> ;
: .passed ( -- )   passed if passed .side ."  cannot move and passes." cr then ;
: after-move ( -- )   settle show-board .passed .outcome ;

( ---- The computer ---- )
: computer-move ( -- )
   ." Thinking (level " level 1 .r ." )..." cr
   think dup 0< if drop exit then
   ." I play " dup move>s type cr  make-move  after-move ;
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
   ." Moves: d3, a column a to h and a row 1 to 8. A move must turn at" cr
   ." least one disc; a side that cannot move passes." cr
   ." moves      the legal moves" cr
   ." hints      show or hide the + on the legal squares" cr
   ." undo       take back your last move" cr
   ." new        a new game" cr
   ." black      play black (you begin, the computer plays white)" cr
   ." white      play white (the computer plays black)" cr
   ." two        two players, no computer" cr
   ." go         the computer plays the side to move" cr
   ." level N    how far the computer looks, 1 (quick) to 8 (slow)" cr
   ." board      the board again" cr
   ." quit       leave" cr ;
: .moves ( -- )
   legal 0 ?do i legal-move move>s type space loop cr ;
: undo ( -- )   \ back to the last position where it was your turn
   moves# 0= if ." Nothing to take back." cr exit then
   begin
      unmake-move
      was-pass?  moves# 0> and
      computer if side computer = moves# 0> and or then
   while repeat
   show-board ;
: new ( -- )   new-game show-board ;
: play-as ( color -- )   negate to computer  new ;
: set-level ( -- )
   next-word 1 = if c@ [char] 0 - dup 1 9 within if to level
     ." Level " level 1 .r cr exit then then
   drop ." Give a level from 1 to 8: level 4" cr ;
: try-move ( a n -- )
   over? if 2drop ." The game is over: new, or undo." cr exit then
   >move if make-move after-move
   else ." Not a legal move here (moves lists them)." cr then ;
: command ( a n -- )   \ one line typed
   to cmd-n to cmd-a  next-word
   dup 0= if 2drop exit then
   2dup s" quit" is? if 2drop -1 to quitting exit then
   2dup s" help" is? if 2drop .help exit then
   2dup s" moves" is? if 2drop .moves exit then
   2dup s" hints" is? if 2drop hints 0= to hints show-board exit then
   2dup s" undo" is? if 2drop undo exit then
   2dup s" new" is? if 2drop new exit then
   2dup s" white" is? if 2drop -1 play-as exit then
   2dup s" black" is? if 2drop 1 play-as exit then
   2dup s" two" is? if 2drop 0 to computer exit then
   2dup s" go" is? if 2drop side to computer exit then
   2dup s" level" is? if 2drop set-level exit then
   2dup s" board" is? if 2drop show-board exit then
   try-move ;

( ---- The game ---- )
create input 80 chars allot
: ask-move ( -- )   side .side ."  to play, your move (help): " ;
: reversi ( -- )
   0 to quitting
   cr ." Reversi (Othello). Type help for the commands." cr
   show-board
   begin quitting 0= while
     computer-turn? if computer-move
     else ask-move input 80 accept cr input swap command then
   repeat ;

[defined] reversi-no-run 0= [if] new-game reversi bye [then]

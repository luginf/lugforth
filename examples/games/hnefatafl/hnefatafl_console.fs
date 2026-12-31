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

\ Hnefatafl (11x11, the rules of Fetlar) in a terminal, against the
\ computer, with the words of Forth 2012 only (as the engine hnefatafl.fs):
\   lugforth examples/games/hnefatafl/hnefatafl_console.fs
\ Type a move by its squares, d11-d9, or a command: help lists them.

[defined] new-game 0= [if] include hnefatafl.fs [then]
[defined] tafl-rules 0= [if] include hnefatafl_rules.fs [then]

1 value computer    \ the side of the computer: 1 attackers, -1 defenders, 0 none
0 value quitting

( ---- The board ---- )
: square>char {: n :}   ( n -- c )
   n square@ case
      1 of [char] A endof  2 of [char] D endof  3 of [char] K endof
      n num>sq restricted? if [char] + else [char] . then swap
   endcase ;
: files ( -- )   ."      a b c d e f g h i j k" cr ;
: show-board ( -- )
   cr files
   11 0 do
      11 i - 2 .r ."  | "
      11 0 do  j 11 * i + square>char emit space  loop
      ." | " 11 i - . cr
   loop
   files ;
: .side ( side -- )   0> if ." Attackers" else ." Defenders" then ;

( ---- The end of a game ---- )
: over? ( -- f )   outcome 0<> ;
: .outcome ( -- )
   outcome case
      1 of ." The attackers win." cr endof
      2 of ." The king escapes: the defenders win." cr endof
      3 of ." Draw." cr endof
   endcase ;

( ---- The computer ---- )
: after-move ( -- )
   taken ?dup if ." Pieces taken: " 1 .r cr then  show-board .outcome ;
: computer-move ( -- )
   ." Thinking (level " level 1 .r ." )..." cr
   think ?dup if
      ." I play " dup move>s type cr  make-move  after-move
   then ;
: computer-turn? ( -- f )   side computer =  over? 0= and ;

( ---- Commands ---- )
0 value cmd-a   0 value cmd-n
: skip-blanks ( -- )
   begin cmd-n 0> if cmd-a c@ bl = else 0 then while
      cmd-a char+ to cmd-a  cmd-n 1- to cmd-n
   repeat ;
: next-word ( -- a n )
   skip-blanks  cmd-a 0
   begin dup cmd-n < if over over + c@ bl <> else 0 then while 1+ repeat
   dup cmd-a + to cmd-a  cmd-n over - to cmd-n ;
: is? ( a n a2 n2 -- f )   compare 0= ;

: .help ( -- )
   ." Moves: d11-d9, the file a to k, the rank 1 to 11." cr
   ." A attacker, D defender, K king, + throne and corners." cr
   ." rules      the rules of the game" cr
   ." moves      the legal moves" cr
   ." undo       take back your last move" cr
   ." new        a new game" cr
   ." attack     play the attackers" cr
   ." defend     play the king and the defenders" cr
   ." two        two players, no computer" cr
   ." go         the computer plays the side to move" cr
   ." level N    how far the computer looks, 1 (quick) to 5 (slow)" cr
   ." board      the board again" cr
   ." quit       leave" cr ;
: .line ( a n -- )   type cr ;
: .moves ( -- )
   legal 0 ?do i legal-move move>s type space  i 8 mod 7 = if cr then loop cr ;
: undo ( -- )
   moves# 0= if ." Nothing to take back." cr exit then
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then
   show-board ;
: new ( -- )   new-game show-board ;
: play-as ( side -- )   negate to computer  show-board ;
: set-level ( -- )
   next-word 1 = if c@ [char] 0 - dup 1 6 within if to level
      ." Level " level 1 .r cr exit then then
   drop ." Give a level from 1 to 5: level 3" cr ;
: try-move ( a n -- )
   over? if 2drop ." The game is over: new, or undo." cr exit then
   >move if make-move after-move else ." Not a legal move here (moves lists them)." cr then ;
: command ( a n -- )   \ one line typed
   to cmd-n to cmd-a  next-word
   dup 0= if 2drop exit then
   2dup s" quit" is? if 2drop -1 to quitting exit then
   2dup s" help" is? if 2drop .help exit then
   2dup s" rules" is? if 2drop ['] .line tafl-rules exit then
   2dup s" moves" is? if 2drop .moves exit then
   2dup s" undo" is? if 2drop undo exit then
   2dup s" new" is? if 2drop new exit then
   2dup s" attack" is? if 2drop 1 play-as exit then
   2dup s" defend" is? if 2drop -1 play-as exit then
   2dup s" two" is? if 2drop 0 to computer exit then
   2dup s" go" is? if 2drop side to computer exit then
   2dup s" level" is? if 2drop set-level exit then
   2dup s" board" is? if 2drop show-board exit then
   try-move ;

( ---- The game ---- )
create input 80 chars allot
: ask-move ( -- )   side .side ."  to play, your move (help): " ;
: hnefatafl ( -- )
   0 to quitting
   cr ." Hnefatafl on 11x11. You have the king. Type help for the commands." cr
   show-board
   begin quitting 0= while
      computer-turn? if computer-move
      else ask-move input 80 accept cr input swap command then
   repeat ;

[defined] hnefatafl-no-run 0= [if] new-game hnefatafl bye [then]

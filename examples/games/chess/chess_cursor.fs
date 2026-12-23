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

\ Chess in a terminal, played with the arrow keys: move the cursor, Enter
\ on one of your pieces marks it and shows where it can go, Enter on one of
\ those squares plays it.  The same engine and the same commands as
\ chess_console.fs, which is loaded for them (standard words, plus the ANSI
\ escapes of a terminal and key? to read the arrows):
\   lugforth examples/games/chess/chess_cursor.fs

[defined] new-game 0= [if] include chess.fs [then]
[defined] chess-no-run 0= [if] : chess-no-run ; [then]
[defined] computer-turn? 0= [if] include chess_console.fs [then]

1001 constant ck-up   1002 constant ck-down   1003 constant ck-right   1004 constant ck-left
0 value cur-c   0 value cur-r     \ the cursor, in columns and rows of the screen
0 value sel                       \ the square of the piece taken, 0 for none
0 value msg                       \ what to say: 1 no move there, 2 stuck piece, 3 over, 4 not yours, 5 computer
0 value cpu-m                     \ the last move of the computer

( ---- Keys ---- )
: arrow ( c -- code )
   case
     [char] A of ck-up endof     [char] B of ck-down endof
     [char] C of ck-right endof  [char] D of ck-left endof
     0 swap
   endcase ;
: read-key ( -- code )   \ a key, or an arrow; 27 for Esc alone
   key dup 27 <> if exit then
   drop key? 0= if 27 exit then
   key dup [char] [ = over [char] O = or 0= if drop 27 exit then
   drop begin key dup 64 < while drop repeat arrow ;

( ---- The board ---- )
: scr>sq ( col row -- sq )   board-rank swap board-file swap >sq ;
: move-to ( sq -- m | 0 )   \ a legal move of the piece taken to sq (the queen when promoting)
   {: sq | r :}
   0 to r
   legal 0 ?do
     i legal-move dup m-from sel = over m-to sq = and
     over m-promo dup 0= swap queen = or and if to r leave then drop
   loop r ;
: target? ( sq -- f )   sel 0<> if move-to 0<> else drop false then ;
: movable? ( -- f )   \ has the piece taken any move
   legal 0 ?do i legal-move m-from sel = if true unloop exit then loop false ;

: csi ( -- )   27 emit [char] [ emit ;
: .cell {: c r | sq p :}
   c r scr>sq to sq   sq sq@ to p
   c cur-c = r cur-r = and if csi ." 7m" then
   sq sel = if [char] [ else p 0<> sq target? and if [char] ( else bl then then emit
   p 0= sq target? and if [char] * else p piece>char then emit
   sq sel = if [char] ] else p 0<> sq target? and if [char] ) else bl then then emit
   csi ." 0m" ;
: .files3 ( -- )   ."     " 8 0 do bl emit i board-file [char] a + emit bl emit loop cr ;
: .row3 ( r -- )
   dup board-rank 1+ 1 .r ."   "
   8 0 do i over .cell loop
   ."  " board-rank 1+ 1 .r cr ;
: .message ( -- )
   msg case
     1 of ." Not a move for this piece." endof
     2 of ." This piece cannot move." endof
     3 of ." The game is over: n for a new one, u to take back." endof
     4 of ." Take one of your pieces." endof
     5 of ." I play " cpu-m move>s type endof
   endcase cr ;
: draw ( -- )
   csi ." 2J" csi ." H"
   ." Chess: arrows move, Enter takes a piece and plays, Esc lets go" cr cr
   .files3  8 0 do i .row3 loop  .files3 cr
   .outcome
   over? 0= if side .side ."  to play"
     computer-turn? if ." , thinking (level " level 1 .r ." )..." then cr then
   .message
   ." u undo   n new   w b play white or black   t two players   + - level " level 1 .r
   ."    q quit" cr ;

( ---- Playing ---- )
: ask-promo ( sq -- m | 0 )   \ the piece to promote to, then the move
   {: sq | k r :}
   ." Promote to q r b n (Esc: no): "
   begin key dup 27 = if drop 0 true else promo-of dup 0= if drop false else true then then until
   to k  0 to r
   k if
     legal 0 ?do
       i legal-move dup m-from sel = over m-to sq = and over m-promo k = and
       if to r leave then drop
     loop
   then r ;
: play-to ( sq -- )
   dup move-to dup 0= if 2drop exit then
   dup m-promo if drop ask-promo dup 0= if drop exit then else nip then
   make-move 0 to sel 0 to msg ;
: pick-up ( sq -- )
   to sel   movable? 0= if 0 to sel 2 to msg then ;
: enter-sq ( sq -- )
   {: sq :}
   0 to msg
   over? if 3 to msg exit then
   sel if
     sq sel = if 0 to sel exit then
     sq move-to if sq play-to exit then
     sq sq@ side * 0> if sq pick-up exit then
     1 to msg
   else
     sq sq@ side * 0> if sq pick-up else 4 to msg then
   then ;
: home-cursor ( -- )   4 to cur-c  6 to cur-r  0 to sel ;
: cursor-move ( dc dr -- )
   cur-r + 0 max 7 min to cur-r   cur-c + 0 max 7 min to cur-c ;
: take-back ( -- )
   0 to sel 0 to msg
   moves# 0= if exit then
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then ;
: play-side ( color -- )   negate to computer  computer 0> to flipped  home-cursor ;
: handle ( code -- )
   dup lower
   case
     ck-up of 0 -1 cursor-move endof      [char] k of 0 -1 cursor-move endof
     ck-down of 0 1 cursor-move endof     [char] j of 0 1 cursor-move endof
     ck-left of -1 0 cursor-move endof    [char] h of -1 0 cursor-move endof
     ck-right of 1 0 cursor-move endof    [char] l of 1 0 cursor-move endof
     13 of cur-c cur-r scr>sq enter-sq endof
     10 of cur-c cur-r scr>sq enter-sq endof
     32 of cur-c cur-r scr>sq enter-sq endof
     27 of 0 to sel 0 to msg endof
     [char] u of take-back endof
     [char] n of new-game 0 to msg home-cursor endof
     [char] w of 1 play-side new-game endof
     [char] b of -1 play-side new-game endof
     [char] t of 0 to computer endof
     [char] + of level 1+ 6 min to level endof
     [char] - of level 1- 1 max to level endof
     [char] q of -1 to quitting endof
   endcase drop ;
: cpu-turn ( -- )
   think ?dup if dup to cpu-m make-move 5 to msg then ;
: chess-cursor ( -- )
   0 to quitting  0 to msg  home-cursor
   begin quitting 0= while
     draw
     computer-turn? if cpu-turn else read-key handle then
   repeat cr ;

[defined] chess-cursor-no-run 0= [if] new-game chess-cursor bye [then]

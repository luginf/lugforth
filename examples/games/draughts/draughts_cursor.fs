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

\ Draughts on 10x10 in a terminal, played with the arrow keys: move the
\ cursor, Enter on one of your pieces marks it and shows where it can go
\ (and, on a square, the pieces that move takes), Enter on one of those
\ squares plays it.  The same engine as draughts_console.fs, which is loaded
\ for it (standard words, plus the ANSI escapes of a terminal and key? to
\ read the arrows):
\   lugforth examples/games/draughts/draughts_cursor.fs

[defined] new-game 0= [if] include draughts.fs [then]
[defined] draughts-no-run 0= [if] : draughts-no-run ; [then]
[defined] computer-turn? 0= [if] include draughts_console.fs [then]

1001 constant ck-up   1002 constant ck-down   1003 constant ck-right   1004 constant ck-left
0 value cur-c   0 value cur-r     \ the cursor, in columns and rows of the screen
0 value sel                       \ the number (1..50) of the piece taken, 0 for none
0 value variant                   \ which of the moves to the same square (Tab)
0 value msg                       \ 1 no move there, 2 stuck piece, 3 over, 4 not yours, 5 computer, 6 must take
create cpu-text 16 chars allot   0 value cpu-n   \ the last move of the computer

( ---- Keys ---- )
: lc ( c -- c )   dup [char] A [char] Z 1+ within if 32 + then ;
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
: scr>n ( col row -- n )   \ the number of the square, 0 for a light one
   view swap view  2dup + 1 and if rc>sq sq>num else 2drop 0 then ;
: match? ( n i -- f )   legal-move dup m-from sel = swap m-to rot = and ;
: matches ( n -- k )   0 swap legal 0 ?do dup i match? if swap 1+ swap then loop drop ;
: move-to ( n -- m | 0 )   \ a legal move of the piece taken to the square n (variant: which, if several)
   {: n | k :}
   n matches ?dup 0= if 0 exit then
   variant swap mod to k
   legal 0 ?do
     n i match? if k 0= if i legal-move unloop exit then k 1- to k then
   loop 0 ;
: target? ( n -- f )   sel 0<> over 0<> and if move-to 0<> else drop false then ;
: movable? ( -- f )   \ has the piece taken any move
   legal 0 ?do i legal-move m-from sel = if true unloop exit then loop false ;
: must-take? ( -- f )   legal 0 ?do i legal-move m-count 0> if true unloop exit then loop false ;
: taken? {: n | m :}   \ is the piece of n taken by the move to the square under the cursor
   sel 0= if false exit then
   cur-c cur-r scr>n ?dup 0= if false exit then
   move-to to m   m 0= if false exit then
   m m-count 0 ?do m i m-taken n = if true unloop exit then loop false ;

: csi ( -- )   27 emit [char] [ emit ;
: .cell {: c r | n p :}
   c r scr>n to n
   c cur-c = r cur-r = and if csi ." 7m" then
   n 0= if ."    " else
     n square@ to p
     n sel = if [char] [ else p 0<> n taken? and if [char] ( else bl then then emit
     p 0= n target? and if [char] * else p piece>char then emit
     n sel = if [char] ] else p 0<> n taken? and if [char] ) else bl then then emit
   then
   csi ." 0m" ;
: .files3 ( -- )   ."      " 10 0 do i 1+ 2 .r bl emit loop cr ;
: .row3 ( r -- )
   dup view 1+ 2 .r ."   "
   10 0 do i over .cell loop
   ."  " view 1+ 2 .r cr ;
: .message ( -- )
   msg case
     1 of ." Not a move for this piece." endof
     2 of ." This piece cannot move." endof
     3 of ." The game is over: n for a new one, u to take back." endof
     4 of ." Take one of your pieces." endof
     5 of ." I play " cpu-text cpu-n type endof
     6 of ." Taking is compulsory (and the longest capture)." endof
   endcase cr ;
: draw ( -- )
   csi ." 2J" csi ." H"
   ." Draughts: arrows move, Enter takes a piece and plays, Esc lets go" cr cr
   .files3  10 0 do i .row3 loop  .files3 cr
   .outcome
   over? 0= if side .side ."  to play"
     computer-turn? if ." , thinking (level " level 1 .r ." )..." cr
     else cur-c cur-r scr>n ?dup if ."  (square " 1 .r ." )" then cr then then
   .message
   ." u undo   n new   w b play white or black   t two players   + - level " level 1 .r cr
   ." Tab: another way to the same square   q quit" cr ;

( ---- Playing ---- )
: play-to ( n -- )
   move-to ?dup if make-move 0 to sel 0 to msg 0 to variant then ;
: pick-up ( n -- )
   to sel   0 to variant
   movable? 0= if 0 to sel  must-take? if 6 else 2 then to msg then ;
: enter-n ( n -- )
   {: n :}
   0 to msg
   n 0= if exit then
   over? if 3 to msg exit then
   sel if
     n sel = if 0 to sel exit then
     n move-to if n play-to exit then
     n square@ side * 0> if n pick-up exit then
     1 to msg
   else
     n square@ side * 0> if n pick-up else 4 to msg then
   then ;
: home-cursor ( -- )   1 to cur-c  6 to cur-r  0 to sel  0 to variant ;
: cursor-move ( dc dr -- )
   0 to variant
   cur-r + 0 max 9 min to cur-r   cur-c + 0 max 9 min to cur-c ;
: take-back ( -- )
   0 to sel 0 to msg
   moves# 0= if exit then
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then ;
: play-side ( color -- )   negate to computer  computer 0> to flipped  home-cursor ;
: handle ( code -- )
   dup lc
   case
     ck-up of 0 -1 cursor-move endof      [char] k of 0 -1 cursor-move endof
     ck-down of 0 1 cursor-move endof     [char] j of 0 1 cursor-move endof
     ck-left of -1 0 cursor-move endof    [char] h of -1 0 cursor-move endof
     ck-right of 1 0 cursor-move endof    [char] l of 1 0 cursor-move endof
     13 of cur-c cur-r scr>n enter-n endof
     10 of cur-c cur-r scr>n enter-n endof
     32 of cur-c cur-r scr>n enter-n endof
     9 of variant 1+ to variant endof
     27 of 0 to sel 0 to msg endof
     [char] u of take-back endof
     [char] n of new-game 0 to msg home-cursor endof
     [char] w of 1 play-side new-game endof
     [char] b of -1 play-side new-game endof
     [char] t of 0 to computer endof
     [char] + of level 1+ 9 min to level endof
     [char] - of level 1- 1 max to level endof
     [char] q of -1 to quitting endof
   endcase drop ;
: cpu-turn ( -- )
   think ?dup if
     dup move>s dup to cpu-n cpu-text swap move
     make-move 5 to msg
   then ;
: draughts-cursor ( -- )
   0 to quitting  0 to msg  home-cursor
   begin quitting 0= while
     draw
     computer-turn? if cpu-turn else read-key handle then
   repeat cr ;

[defined] draughts-cursor-no-run 0= [if] new-game draughts-cursor bye [then]

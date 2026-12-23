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

\ Reversi in a terminal, played with the arrow keys: move the cursor, the +
\ are the squares where you can play, Enter (or space) plays on the square
\ under the cursor. The same engine as reversi_console.fs, which is loaded
\ for it (standard words, plus the ANSI escapes of a terminal and key? to
\ read the arrows):
\   lugforth examples/games/reversi/reversi_cursor.fs

[defined] new-game 0= [if] include reversi.fs [then]
[defined] reversi-no-run 0= [if] : reversi-no-run ; [then]
[defined] computer-turn? 0= [if] include reversi_console.fs [then]

1001 constant ck-up   1002 constant ck-down   1003 constant ck-right   1004 constant ck-left
0 value cur-c   0 value cur-r     \ the cursor, in columns and rows of the board
0 value msg                       \ 1 not a move, 3 over, 5 computer played, 6 passed
create cpu-text 16 chars allot   0 value cpu-n   \ the last move of the computer
-1 value last-n                   \ the last move played, -1 for none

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
: scr>n ( col row -- n )   8 * + ;
: csi ( -- )   27 emit [char] [ emit ;
: .cell {: c r | n p :}
   c r scr>n to n   n square@ to p
   c cur-c = r cur-r = and if csi ." 7m" then
   n last-n = if [char] [ else bl then emit
   p 0= if n legal? computer-turn? 0= and over? 0= and if [char] + else [char] . then
   else p piece>char then emit
   n last-n = if [char] ] else bl then emit
   csi ." 0m" ;
: .files3 ( -- )   ."     " 8 0 do bl emit [char] a i + emit bl emit loop cr ;
: .row3 ( r -- )
   dup 1+ 2 .r ."  " 8 0 do i over .cell loop
   ."  " 1+ 2 .r cr ;
: .message ( -- )
   msg case
     1 of ." Not a move: it must turn at least one disc." endof
     3 of ." The game is over: n for a new one, u to take back." endof
     5 of ." I play " cpu-text cpu-n type endof
     6 of passed .side ."  cannot move and passes." endof
   endcase cr ;
: draw ( -- )
   csi ." 2J" csi ." H"
   ." Reversi: arrows move, Enter plays, + are your moves" cr cr
   .files3  8 0 do i .row3 loop  .files3
   ."   x " 1 discs . ."  o " -1 discs . cr cr
   .outcome
   over? 0= if side .side ."  to play"
     computer-turn? if ." , thinking (level " level 1 .r ." )..." cr
     else cur-c cur-r scr>n move>s ."  (" type ." )" cr then then
   .message
   ." u undo   n new   b w play black or white   t two players   + - level " level 1 .r cr
   ." q quit" cr ;

( ---- Playing ---- )
: played ( -- )   settle  passed if 6 else 0 then to msg ;
: enter-n ( n -- )
   {: n :}
   0 to msg
   over? if 3 to msg exit then
   n legal? if n to last-n  n make-move played else 1 to msg then ;
: home-cursor ( -- )   3 to cur-c  2 to cur-r ;
: cursor-move ( dc dr -- )
   cur-r + 0 max 7 min to cur-r   cur-c + 0 max 7 min to cur-c ;
: take-back ( -- )
   0 to msg  -1 to last-n
   moves# 0= if exit then
   begin
      unmake-move
      was-pass?  moves# 0> and
      computer if side computer = moves# 0> and or then
   while repeat ;
: play-side ( color -- )   negate to computer  new-game  -1 to last-n  home-cursor ;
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
     [char] u of take-back endof
     [char] n of new-game 0 to msg -1 to last-n home-cursor endof
     [char] b of 1 play-side endof
     [char] w of -1 play-side endof
     [char] t of 0 to computer endof
     [char] + of level 1+ 8 min to level endof
     [char] - of level 1- 1 max to level endof
     [char] q of -1 to quitting endof
   endcase drop ;
: cpu-turn ( -- )
   think dup 0< if drop exit then
   dup move>s dup to cpu-n cpu-text swap move
   dup to last-n make-move played  msg 0= if 5 to msg then ;
: reversi-cursor ( -- )
   0 to quitting  0 to msg  -1 to last-n  home-cursor
   begin quitting 0= while
     draw
     computer-turn? if cpu-turn else read-key handle then
   repeat cr ;

[defined] reversi-cursor-no-run 0= [if] new-game reversi-cursor bye [then]

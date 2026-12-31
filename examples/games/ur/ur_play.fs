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
\ A game of Ur played with the mouse, for gfx_ur.fs and ui_ur.fs: rolling,
\ choosing a piece, who the computer is, the turns it plays by itself, taking
\ back. Standard Forth, on top of ur.fs.
\
\ A turn: roll (roll-it), then click a lit piece (or the square it goes to).
\ The front end calls auto-step after a pause while auto? is true: the turns of
\ the computer (one step each time: the roll, then the move). A turn with no
\ move, its own or the computer's, stays on the screen until a click: pass-turn.
\
\ The board on the screen is 3 rows of 8 cells: black's own row (0), the middle
\ (1), white's own row (2). In the two own rows the cells 4 and 5 are not part
\ of the board: the start box (the pieces waiting) and the out box stand there.
\ A front end gives the two deferred words: moved ( kind -- ) after a roll (0)
\ or a turn (1 step, 2 takes, 3 rosette, 4 out, 5 lost), changed ( -- ) when
\ the board is to be drawn again.

-1 value computer      \ the side of the computer, 0 for two players
0 value dice-side      \ who rolled the dice shown, 0 before any roll
-1 value last-from     \ the last piece moved: its places, -1 for none
-1 value last-to
0 value last-side
0 value last-lost      \ the side whose turn was just lost, 0 for none
0 value asking         \ a change that waits for a yes (see ask-change), 0 for none
defer moved ( kind -- )
defer changed ( -- )

4 constant start-col
5 constant out-col
: own-row ( p -- row )   0< if 0 else 2 then ;
\ The path: the 4 squares of its own row, then the middle one; the long path of
\ Masters and Blitz goes through the other side's two squares before the last.
: place-col {: n :}   ( n -- col )
   n 0= if start-col exit then
   n out-place = if out-col exit then
   n 5 < if 4 n - exit then
   long-path? if
      n 12 < if n 5 - exit then
      n 14 < if n 6 - exit then
      n 14 = if 7 exit then
      22 n - exit
   then
   n 13 < if n 5 - exit then
   20 n - ;
: place-row {: p n :}   ( p n -- row )
   n 5 < n out-place = or if p own-row exit then
   long-path? if
      n 12 < n 14 = or if 1 exit then
      n 14 < if p negate own-row else p own-row then exit
   then
   n 13 < if 1 else p own-row then ;
: cell-place {: p col row :}   ( p col row -- n ) \ -1: not a place of side p
   out-place 1+ 0 do
      i place-col col = p i place-row row = and if i unloop exit then
   loop -1 ;

: over-game? ( -- f )   outcome 0<> ;
: computer-turn? ( -- f )   side computer =  over-game? 0=  and ;
: need-roll? ( -- f )   die 0<  over-game? 0=  and ;
: stuck? ( -- f )   die 0< if 0 exit then  moves-left 0=  over-game? 0=  and ;
: auto? ( -- f )   computer-turn?  stuck? 0=  and  asking 0=  and ;   \ a turn with no move waits
: choosing? ( -- f )   \ a human has to choose a piece
   die 0< 0=  auto? 0=  and  over-game? 0=  and ;

: roll-it ( -- )
   need-roll? 0= if exit then
   roll-dice  side to dice-side  0 to last-lost  0 moved changed ;
: ur-move {: from | kind :}   ( from -- )   \ -1 loses the turn
   from 0< if
      side to last-lost   -1 make-move   5 moved
   else
      from move-kind to kind
      side to last-side   from to last-from   from die + to last-to
      from make-move   kind moved
   then
   changed ;
: auto-step ( -- )
   auto? 0= if exit then
   need-roll? if roll-it exit then
   think ur-move ;
: pass-turn ( -- )   \ no piece can move, seen and clicked: the turn is lost
   stuck? if -1 ur-move then ;

\ the cells to light: 0 nothing, 1 a piece that may move, 2 where it may go
: target {: col row | n :}   ( col row -- k )
   choosing? 0= if 0 exit then
   side col row cell-place to n
   n 0< if 0 exit then
   n out-place < if n can? if 1 exit then then
   n die < if 0 exit then
   n die - can? if 2 else 0 then ;
: move-rank {: col row | n from r :}   ( col row -- i )   \ for a lit cell
   side col row cell-place to n
   col row target 2 = if n die - else n then to from
   0  from 0 ?do  i can? if 1+ then  loop ;
: click-cell {: col row | n :}   ( col row -- )   \ a click on a cell of the board
   choosing? 0= if exit then
   col row target 0= if exit then
   side col row cell-place to n
   col row target 1 = if n ur-move else n die - ur-move then ;

\ Without a mouse: the arrows show a cursor on a cell, the space bar clicks it.
0 value kbd            \ -1 while the cursor is used; a click of the mouse puts it away
4 value kbd-col   2 value kbd-row
: kbd-off ( -- )   kbd if 0 to kbd changed then ;
: kbd-home ( -- )   \ a piece that may move, else the start box of the side to play
   start-col to kbd-col  side own-row to kbd-row
   3 0 do 8 0 do
      i j target 1 = if i to kbd-col  j to kbd-row  unloop unloop exit then
   loop loop ;
: kbd-play ( -- f )   \ the space bar on the cursor; false: it still rolls or passes
   kbd  choosing? and  stuck? 0=  and  0= if 0 exit then
   kbd-col kbd-row click-cell  -1 ;

: forget-last ( -- )   -1 to last-from  -1 to last-to  0 to last-lost ;
: show-dice ( -- )   \ the dice of the turn to play again, after taking back
   die 0< if 0 to dice-mask  0 to dice-side exit then
   moves# taped < if moves# tape-slot @ set-mask then
   side to dice-side ;
: take-back ( -- )   \ to the last choice of a human, with the same roll
   moves# 0= if exit then
   begin
      unmake-move
      moves# 0>
      moves# ply-from 0<   computer if side computer = or then
      and
   while repeat
   forget-last  show-dice  changed ;
: restart ( -- )   new-game  forget-last  0 to dice-side  0 to asking  changed ;
: play-rules ( k -- )   rules!  restart ;
: next-rules ( -- )   rules# 1+ rule-sets mod play-rules ;
: rules-name ( -- a n )
   rules# masters-rules = if s" MASTERS" exit then
   rules# blitz-rules = if s" BLITZ" else s" FINKEL" then ;
: play-as ( color -- )   negate to computer  restart ;
: change-sides ( -- )   computer if computer else side negate then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer if 0 else side negate then to computer  changed ;

\ A change that ends or alters the game being played is asked first. The front
\ end calls ask-new..., then, while asking is not 0, shows question and gives
\ answer the yes or the no.
: underway? ( -- f )   moves# 0>  dice-side 0<>  or  over-game? 0=  and ;
: do-change {: k :}   ( k -- )   \ 1 a new game, 2 sides, 3 two players, 10+ other rules
   k 1 = if restart then
   k 2 = if change-sides then
   k 3 = if two-players then
   k 10 < 0= if k 10 - play-rules then ;
0 value ask-pick       \ the answer under the keyboard: 1 yes, 2 no, 0 none yet
: ask-change ( k -- )
   underway? if to asking  kbd if 2 else 0 then to ask-pick  changed else do-change then ;
: ask-new ( -- )   1 ask-change ;
: ask-sides ( -- )   2 ask-change ;
: ask-two ( -- )   3 ask-change ;
: ask-next-rules ( -- )   rules# 1+ rule-sets mod 10 + ask-change ;
: question ( -- a n )
   asking 1 = if s" NEW GAME?" exit then
   asking 2 = if s" CHANGE SIDES?" exit then
   asking 3 = if computer if s" TWO PLAYERS?" else s" AGAINST THE COMPUTER?" then exit then
   s" NEW RULES: NEW GAME?" ;
: answer ( f -- )   asking 0 to asking  swap if do-change else drop then  changed ;
: ask-arrow ( f -- )   if 1 else 2 then to ask-pick  changed ;   \ -1 the left one, yes
: ask-space ( -- )   ask-pick if ask-pick 1 = answer then ;

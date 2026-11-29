\ Copyright 2026 Luginfo10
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

\ Draughts on 10x10 (the French rules) in a native window (the ui words:
\ IUP on Linux and Windows, Haiku, the browser), against the computer: the
\ engine of draughts.fs, the game of draughts_play.fs.
\   lugforth examples/games/draughts/ui_draughts.fs
\ Needs a ui library (make -C ports/iup, docs/en/UI.md).
\ Click a piece, then the square where it ends. The menus choose the side and
\ the level. Keys: n new, u undo, f sides, t two players, 1 to 8 the level,
\ c the next board (the menu Board, board_themes.fs). The board follows the
\ size of the window.

ui

include draughts.fs
include draughts_play.fs
include ../board_themes.fs

44 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas

0 value w-status   0 value w-info
0 value thinking

( ---- Drawing on the canvas ---- )
: layout ( -- )   \ the largest board in the canvas, at its middle
   ui-canvas-size  2dup min 10 / 1 max to sq-size
   sq-size 10 * - 2/ to board-y  sq-size 10 * - 2/ to board-x ;
: tint ( n -- rgb true | false )   \ the piece taken and the last move
   dup selected = if drop chosen-color theme-color true exit then
   dup last-square? 0= if drop false exit then
   last-move m-from over = last-move m-to rot = or
   if last-dark-color else taken-color then theme-color true ;
: part ( n -- r )   sq-size 16 * * 72 / ;   \ n 72nds of a square, in sixteenths
: draw-piece {: p x y | cx cy rim body ring :}
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   p 0> if $6a6a6a $f4efe2 $c8c0b0 else $9a9a9a $2a2a2a $606060 then
   to ring to body to rim
   cx cy 28 part rim board-disc    cx cy 24 part body board-disc
   cx cy 16 part ring board-disc   cx cy 13 part body board-disc
   p abs 2 = if cx cy 9 part $e0b020 board-disc then ;   \ a king: a crown
: draw-square {: n | x y :}
   n sq-size num>screen  board-y + to y  board-x + to x
   n tint if x y sq-size sq-size 4 roll board-rect
   else x y sq-size 0 board-square then
   n square@ ?dup if x y draw-piece then
   n target? if
     x 16 * 36 part +  y 16 * 36 part +  8 part  dot-color theme-color board-disc
   then ;
: draw-board ( -- )
   10 0 do 10 0 do
     i j + 1 and 0= if
       i sq-size * board-x +  j sq-size * board-y +  sq-size -1 board-square
     then
   loop loop
   51 1 do i draw-square loop ;

( ---- What the labels say ---- )
create text 80 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   80 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: show ( w -- )   >r text text# r> ui-text! ;
: color+ ( color -- )   0> if s" White" else s" Black" then text+ ;
: status-line ( -- )   \ who plays, or the end of the game
   text0
   outcome case
     1 of side negate color+ s"  wins: " text+ side color+ s"  cannot move." text+ endof
     2 of s" Draw: 25 moves of each side with kings only." text+ endof
     3 of s" Draw: a king against a king." text+ endof
     drop
     thinking if s" The computer thinks..." text+
     else side color+ s"  to play." text+ then
     0
   endcase ;
: status ( -- )
   status-line w-status show
   text0
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  [char] 0 level + text text# + c!  text# 1+ to text#
   last? if s" . Last move: " text+ last-move move>s text+ then
   w-info show ;
: refresh ( -- )   layout ui-erase draw-board status ;

( ---- The computer: after the window has shown the last move ---- )
defer next-think
: think-step ( -- )
   computer-turn? if computer-plays then
   0 to thinking  refresh ;
' think-step is next-think
: ui-changed ( -- )
   computer-turn? thinking 0= and if -1 to thinking  100 ['] next-think ui-after then
   refresh ;
' ui-changed is changed
: ui-moved ( count -- )
   drop  outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     ui-mouse board-y - swap board-x - swap  sq-size screen> click
   then ;
: level! ( n -- )   to level status ;
: level-2 2 level! ;   : level-4 4 level! ;   : level-6 6 level! ;   : level-8 8 level! ;
: theme! ( n -- )   to board-theme refresh ;
: next-theme ( -- )   board-theme 1+ board-themes mod theme! ;
: classic-board 0 theme! ;   : green-board 1 theme! ;   : blue-board 2 theme! ;
: slate-board 3 theme! ;   : walnut-board 4 theme! ;   : marble-board 5 theme! ;
: play-white 1 play-as ;   : play-black -1 play-as ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then ;
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] c of next-theme endof
     dup [char] 1 [char] 9 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
   s" Click a piece, then the square where it ends: the dots show the moves. Taking is compulsory, and so is the capture that takes the most pieces; it is played whole, and the pieces taken leave at its end. A man moves forward and takes in all directions; on the last row it becomes a king, which flies along the diagonals. A side that cannot move loses."
   ui-message ;

: build ( -- )
   s" Draughts" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 10 * dup ['] on-mouse ui-canvas
     ['] refresh ui-onresize
     ui-row[
       s" New game" ['] new-game! ui-button
       s" Undo" ['] undo! ui-button
       s" Change sides" ['] sides! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Play white" ['] play-white ui-item
     s" Play black" ['] play-black ui-item
     s" Two players" ['] two! ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
     s" 2 (quick)" ['] level-2 ui-item   s" 4" ['] level-4 ui-item
     s" 6" ['] level-6 ui-item   s" 8 (slow)" ['] level-8 ui-item
   ]ui-menu
   s" Board" ui-menu[
     s" Classic" ['] classic-board ui-item   s" Green" ['] green-board ui-item
     s" Blue" ['] blue-board ui-item   s" Slate" ['] slate-board ui-item
     s" Walnut" ['] walnut-board ui-item   s" Marble" ['] marble-board ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
   ]ui-menu
   ['] on-key ui-onkey ;

[defined] draughts-no-run [if] [else]
ms-ticks draughts-seed !
build
restart
ui-run
bye
[then]

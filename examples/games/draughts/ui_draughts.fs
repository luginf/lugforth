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
\ the level. Keys: n new, u undo, f sides, t two players, 1 to 8 the level.

ui

include draughts.fs
include draughts_play.fs

36 constant sq-size
$f0d9b5 constant light   $b58863 constant dark
$f6f669 constant chosen  $aaa23a constant last-dark   $d07050 constant taken-dark

0 value w-status   0 value w-info
0 value thinking

( ---- Drawing on the canvas ---- )
: fill-square {: x y rgb :}
   rgb ui-ink  1 ui-pen
   sq-size 0 do  x y i +  x sq-size + 1-  y i +  ui-line  loop ;
: square-color ( n -- rgb )
   dup selected = if drop chosen exit then
   dup last-square? if
     last-move m-from over = last-move m-to rot = or if last-dark else taken-dark then exit
   then drop dark ;
: draw-piece {: p x y | cx cy :}
   x sq-size 2/ + to cx  y sq-size 2/ + to cy
   p 0> if $6a6a6a else $9a9a9a then ui-ink  28 ui-pen  cx cy ui-dot
   p 0> if $f4efe2 else $2a2a2a then ui-ink  24 ui-pen  cx cy ui-dot
   p 0> if $c8c0b0 else $505050 then ui-ink  2 ui-pen  cx cy 7 ui-circle
   p abs 2 = if $e0b020 ui-ink 8 ui-pen cx cy ui-dot then ;   \ a king: a crown
: draw-square {: n | x y :}
   n sq-size num>screen to y to x
   x y n square-color fill-square
   n square@ ?dup if x y draw-piece then
   n target? if $405040 ui-ink 8 ui-pen  x sq-size 2/ +  y sq-size 2/ +  ui-dot then ;
: draw-board ( -- )
   10 0 do 10 0 do
     i j + 1 and 0= if i sq-size * j sq-size * light fill-square then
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
: refresh ( -- )   ui-erase draw-board status ;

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
     ui-mouse sq-size screen> click
   then ;
: level! ( n -- )   to level status ;
: level-2 2 level! ;   : level-4 4 level! ;   : level-6 6 level! ;   : level-8 8 level! ;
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
     dup [char] 1 [char] 9 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
   s" Click a piece, then the square where it ends: the dots show the moves. Taking is compulsory, and so is the capture that takes the most pieces; it is played whole, and the pieces taken leave at its end. A man moves forward and takes in all directions; on the last row it becomes a king, which flies along the diagonals. A side that cannot move loses."
   ui-message ;

: build ( -- )
   s" Draughts" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 10 * dup ['] on-mouse ui-canvas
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

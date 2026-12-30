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

\ Ataxx and Hexxagon (hexxataxx) in a native window (the ui words: IUP on
\ Linux and Windows, Haiku, the browser), against the computer: the engine of
\ hexxataxx.fs, the game of hexxataxx_play.fs.
\   lugforth examples/games/hexxataxx/ui_hexxataxx.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click one of your pieces, then the cell to go to: a dot shows a clone (the
\ piece stays), a ring a jump (it leaves its cell). At the right: the score,
\ the side and the level, the board (squares or hexagons) and the list of
\ the moves. Keys: n new, u undo, f sides, t two players, b the other board,
\ h the lights, 1 to 6 the level. The board follows the size of the window.

ui

include hexxataxx.fs
include hexxataxx_play.fs
include ../board_themes.fs
include ../ui_panel.fs

40 value cell-w       \ the distance between two neighbors, in pixels
0 value board-x   0 value board-y   \ the middle of the board on the canvas
$2f4a8a constant felt   $27427a constant felt2   $3a5a9a constant felt3
$141a3a constant hole-col   $202848 constant frame-col
$e8e04a constant last-col   $d09040 constant turned-col
$d8f0d8 constant light-col
$d03a2c constant red-col   $e46a58 constant red-edge   $f08c7a constant red-core
$2e68c8 constant blue-col  $5c92e8 constant blue-edge  $86b0f4 constant blue-core

0 value w-status   0 value w-info   0 value w-dark
0 value thinking
-1 value hints         \ the lights of the cells that can be reached
0 value w-red   0 value w-blue   0 value w-bar         \ the score
0 value w-opt-r   0 value w-opt-b   0 value w-opt-2    \ the radio buttons
0 value w-spin    0 value w-hints   0 value w-moves    \ the level, the lights, the table
0 value syncing        \ true while the widgets are set from the game: no action then
0 value shown          \ the moves the table shows
36 constant rows       \ rows of the table: two moves each
\ the ticked lines of the menus: see ticked?
12 constant #ticks
create w-ticks #ticks cells allot   w-ticks #ticks cells 0 fill
: tick-at ( i -- a )   cells w-ticks + ;

( ---- Cells on the canvas ---- )
: layout {: | cw ch :}   \ the largest board in the canvas, at its middle
   ui-canvas-size to ch to cw
   cw 2/ to board-x   ch 2/ to board-y
   hexagon? if  cw 10 * 95 /  ch 10 * 81 /  min  else  cw ch min 7 /  then
   12 max to cell-w ;
: hex-center ( n -- x y )   \ rows are 0.866 of the width apart
   dup cell-col@ 2* over cell-row@ + cell-w * 2/ board-x +
   swap cell-row@ cell-w 866 * 1000 / * board-y + ;
: sq-center ( n -- x y )   \ col and row go from 0 to 6, the middle is 3
   dup cell-col@ 3 - cell-w * board-x +  swap cell-row@ 3 - cell-w * board-y + ;
: center ( n -- x y )   \ the middle of a cell, in pixels
   hexagon? if hex-center else sq-center then ;
' center is cell-xy
: center16 ( n -- x y )   center 16 * swap 16 * swap ;

: hexagon-cell {: x y rgb | hw rr :}   \ x y in sixteenths
   cell-w 8 * 8 - to hw   hw 1155 * 1000 / to rr
   rgb ui-ink  0 to board-count
   x y rr - board-point   x hw + y rr 2/ - board-point
   x hw + y rr 2/ + board-point   x y rr + board-point
   x hw - y rr 2/ + board-point   x hw - y rr 2/ - board-point
   board-fill ;
: draw-cell {: n | x y :}
   n center16 to y to x
   n square@ wall = if
     hexagon? if x y hole-col hexagon-cell then exit
   then
   hexagon? if
     x y n dup cell-col@ swap cell-row@ - 3 mod abs
       dup 0 = if drop felt else 1 = if felt2 else felt3 then then hexagon-cell
   else
     n center  cell-w 2/ - swap cell-w 2/ - swap  cell-w 1- dup
       n dup cell-col@ swap cell-row@ + 1 and if felt2 else felt then board-rect
   then ;
: draw-piece {: p x y | r :}   \ x y in sixteenths
   hexagon? if cell-w 8 * 64 / 40 * else cell-w 8 * 64 / 52 * then to r
   x y r      p 0> if red-edge else blue-edge then board-disc
   x y r 8 -  p 0> if red-col else blue-col then board-disc
   x y r 3 * 4 /  p 0> if red-core else blue-core then board-disc ;
: lit-kind ( n -- 0|1|2 )
   hints computer-turn? 0= and thinking 0= and outcome 0= and
   if target-kind else drop 0 then ;
: draw-mark {: n | x y :}   \ what stands on the cell, and the marks
   n square@ wall = if exit then
   n center16 to y to x
   n square@ ?dup if x y draw-piece then
   n selected = if x y cell-w 8 * 64 / 50 * $ffffff board-disc
      x y cell-w 8 * 64 / 48 * n square@ 0> if red-edge else blue-edge then board-disc
      n square@ ?dup if x y draw-piece then then
   n last-cell? if x 40 - y 40 - 80 80 last-col board-rect exit then
   n turned? if x 40 - y 40 - 80 80 turned-col board-rect exit then
   n last-from = if x y cell-w 8 * 64 / 12 * last-col board-disc exit then
   n lit-kind case
     1 of x y cell-w 8 * 64 / 14 * light-col board-disc endof
     2 of x y cell-w 8 * 64 / 24 * light-col board-disc
        x y cell-w 8 * 64 / 18 * n 2 mod if felt else felt2 then board-disc endof
     drop 0
   endcase ;
: draw-board ( -- )
   hexagon? 0= if
     board-x cell-w 7 * 2/ - 1-  board-y cell-w 7 * 2/ - 1-  cell-w 7 * 2 +  dup  frame-col board-rect
   then
   cells# 0 do i draw-cell loop
   cells# 0 do i draw-mark loop ;

( ---- What the labels say ---- )
create text 80 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   80 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: text-n ( n -- )   s>d <# #s #> text+ ;
: show ( w -- )   >r text text# r> ui-text! ;
: color+ ( color -- )   0> if s" Red" else s" Blue" then text+ ;
: status-line ( -- )   \ who plays, or the end of the game
   text0
   outcome case
     1 of s" Red wins, " text+ 1 discs text-n s"  to " text+ -1 discs text-n endof
     2 of s" Blue wins, " text+ -1 discs text-n s"  to " text+ 1 discs text-n endof
     3 of s" A draw, " text+ 1 discs text-n s"  pieces each." text+ endof
     drop
     passed if passed color+ s"  passed. " text+ then
     thinking if s" The computer thinks..." text+
     else side color+ s"  to play." text+ then
     0
   endcase ;
: ticked? ( i -- f )   \ 0-2 play as, 3 lights, 4-9 level 1-6, 10 squares, 11 hexagon
   dup 3 < if
     case 0 of computer -1 = endof   1 of computer 1 = endof   2 of computer 0= endof  drop 0 0 endcase exit
   then
   dup 3 = if drop hints 0<> exit then
   dup 10 < if 3 - level = exit then
   10 = if hexagon? 0= else hexagon? then ;
: ticks ( -- )   \ the menu and the widgets follow the game; they do not act meanwhile
   -1 to syncing
   #ticks 0 do i ticked? i tick-at @ ui-value! loop
   computer -1 = if -1 w-opt-r ui-value! then
   computer 1 = if -1 w-opt-b ui-value! then
   computer 0= if -1 w-opt-2 ui-value! then
   level w-spin ui-value!   hints 0<> w-hints ui-value!
   0 to syncing ;
: score ( -- )   \ the share of red in the bar
   text0 s" Red  " text+ 1 discs text-n  w-red show
   text0 s" Blue  " text+ -1 discs text-n  w-blue show
   1 discs dup -1 discs +  ?dup if 100 swap */ else drop 50 then  w-bar ui-value! ;
: ply-text ( i -- a n )   \ the move i of the game: c3, a1c3 or pass
   /undo * cells history + @  dup 0< if drop s" pass" else move>s then ;
: moves-table ( -- )   \ two moves a row: only what changed is written
   hexagon? if exit then
   hp shown <> 0= if exit then
   shown hp max rows 2* min 0 ?do
     i hp < if i ply-text else s" " then
     i 2/ 1+  i 1 and 2 +  w-moves ui-table-cell!
   loop
   hp to shown
   hp 0> if hp 1- 2/ 1+ rows min w-moves ui-value! then ;
: status ( -- )
   status-line w-status show
   text0
   hexagon? if s" Hexagon board. " else s" Square board. " then text+
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  level text-n
   s" . Red " text+ 1 discs text-n  s" , Blue " text+ -1 discs text-n
   w-info show   ticks ;
: redraw ( -- )   layout ui-erase board-backdrop draw-board ;
: refresh ( -- )   redraw status score moves-table ;

( ---- The computer: after the window has shown the last move ---- )
defer next-think
: think-step ( -- )
   0 to thinking   \ before the move: when you must pass, ui-changed calls the computer again
   computer-turn? if computer-plays then
   refresh ;
' think-step is next-think
: ui-changed ( -- )
   computer-turn? thinking 0= and if
     -1 to thinking  100 ['] next-think ui-after
   then
   refresh ;
' ui-changed is changed
: ui-moved ( count -- )   \ a move was made
   drop  outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     ui-mouse  cell-w 2/  nearest-cell click
   then ;
: level! ( n -- )   dup to level  status ;
: lvl: ( n "name" -- )   create ,  does> @ level! ;
1 lvl: level-1   2 lvl: level-2   3 lvl: level-3
4 lvl: level-4   5 lvl: level-5   6 lvl: level-6
: hints! ( -- )   hints 0= to hints  refresh ;
: spin-changed ( -- )   syncing if exit then
   w-spin ui-value@ dup 1 7 within if level! else drop then ;
: hints-changed ( -- )   syncing if exit then
   w-hints ui-value@ 0<> to hints  refresh ;
: play-red 1 play-as ;   : play-blue -1 play-as ;
: board! ( f -- )   thinking if drop exit then
   dup hexagon? = if drop ticks exit then
   if use-hexxagon else use-ataxx then   restart ;
: squares-board   0 board! ;
: hexagon-board   -1 board! ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then status ;
: opt-on? ( w -- f )   \ the option was just chosen by the user (the one left is told too)
   syncing if drop 0 exit then  ui-value@ 0<> ;
: opt-red ( -- )   w-opt-r opt-on? if
     thinking if status else computer -1 <> if play-red then then then ;
: opt-blue ( -- )   w-opt-b opt-on? if
     thinking if status else computer 1 <> if play-blue then then then ;
: opt-two ( -- )   w-opt-2 opt-on? if
     thinking if status else computer if two-players then then then ;
: other-board ( -- )   hexagon? 0= board! ;
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] h of hints! endof
     [char] b of other-board endof
     dup [char] 1 [char] 7 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
r| Ataxx and Hexxagon.

Click one of your pieces, then a cell
next to it (a clone: the piece stays) or
two cells away (a jump: it leaves its
cell). The pieces of the other color
around the cell you reach turn over.

A side that cannot move passes. When the
board is full, or a side has no piece
left, the side with more pieces wins.| ui-message ;
: details ( -- )
r| HEXXATAXX: ATAXX AND HEXXAGON
  Two sides, red and blue. Red begins.
  Square board: 7x7, two pieces each in
  the corners. Hexagon board: 61 cells,
  3 of them blocked, three pieces each.

PLAYING
  Choose one of your pieces, then a free
  cell at distance 1 (a clone: a new
  piece, the first stays) or at distance
  2 (a jump: the piece moves). Every
  piece of the other color next to the
  cell you reach becomes yours.

PASSING
  A side that cannot move passes.

END OF THE GAME
  The board is full, or a side has lost
  all its pieces: more pieces wins.

TIPS
  A clone gains a piece, a jump does
  not: jump only to turn many pieces or
  to avoid being turned.

KEYS
  n new game      u undo
  f change sides  t two players
  b the other board
  h the lights    1-7 level| ui-message ;
: website ( -- )   s" https://luginf.github.io/lugforth/" ui-browse ;
: dark-changed ( -- )   ui-dark@ w-dark ui-value!  refresh ;

: fill-table ( -- )   \ the header, the numbers, and rows to write the moves in
   s" #" 0 1 w-moves ui-table-cell!
   s" Red" 0 2 w-moves ui-table-cell!
   s" Blue" 0 3 w-moves ui-table-cell!
   rows 0 do
     w-moves ui-table-add
     text0 i 1+ text-n  text text#  i 1+ 1 w-moves ui-table-cell!
   loop ;
: panel ( -- )   \ the right side of the window
   s" Score" ui-frame[
     ui-row[
       s" Red  00" ui-label   ui-last to w-red   ui-last ui-bold!
       s" Blue  00" ui-label   ui-last to w-blue   ui-last ui-bold!
     ]ui-row
     ui-progress to w-bar   50 w-bar ui-value!
   ]ui-frame
   ui-row[
     s" Play" ui-frame[
       ui-radio[
         s" As Red" ui-option to w-opt-r   ['] opt-red ui-onchange
         s" As Blue" ui-option to w-opt-b   ['] opt-blue ui-onchange
         s" Two players" ui-option to w-opt-2   ['] opt-two ui-onchange
       ]ui-radio
     ]ui-frame
     s" Level" ui-frame[
       ui-spin to w-spin   1 6 w-spin ui-spin-range!   level w-spin ui-value!
       ['] spin-changed ui-onchange
       ui-row[
         ui-switch to w-hints   ['] hints-changed ui-onchange
         s" Moves" ui-label
       ]ui-row
     ]ui-frame
   ]ui-row
   ui-tabs[
     s" Moves" ui-tab[
       3 ui-table to w-moves   fill-table   230 w-moves ui-width!
     ]ui-tab
     s" Help" ui-tab[
       s" Click one of your pieces," ui-label
       s" then a lit cell: a dot is" ui-label
       s" a clone, a ring a jump." ui-label
       s" The pieces next to the" ui-label
       s" cell you reach turn over." ui-label
       s" Keys: n u f t h b, 1 to 6" ui-label
     ]ui-tab
   ]ui-tabs   270 ui-last ui-width! ;

: build ( -- )
   s" Hexxataxx" ui-window
     s" " ui-label   ui-last to w-status
     ui-split[
       ui-col[ 440 dup ['] on-mouse ui-canvas   ['] refresh ui-onresize ]ui-col
       ui-col[ panel-cross panel ]ui-col  ui-last panel-is
     ]ui-split
     ui-row[
       s" New game" ['] new-game! ui-button
       s" Undo" ['] undo! ui-button
       s" Change sides" ['] sides! ui-button
       s" Other board" ['] other-board ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Play as" ui-menu[
       s" Red" ['] play-red ui-check-item 0 tick-at !
       s" Blue" ['] play-blue ui-check-item 1 tick-at !
       s" Two players" ['] two! ui-check-item 2 tick-at !
     ]ui-menu
     s" Level" ui-menu[
       s" 1 (quick)" ['] level-1 ui-check-item 4 tick-at !
       s" 2" ['] level-2 ui-check-item 5 tick-at !
       s" 3" ['] level-3 ui-check-item 6 tick-at !
       s" 4" ['] level-4 ui-check-item 7 tick-at !
       s" 5" ['] level-5 ui-check-item 8 tick-at !
       s" 6 (slow)" ['] level-6 ui-check-item 9 tick-at !
     ]ui-menu
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" View" ui-menu[
     s" Show the moves" ['] hints! ui-check-item 3 tick-at !
     s" Board" ui-menu[
       s" Squares (Ataxx)" ['] squares-board ui-check-item 10 tick-at !
       s" Hexagons (Hexxagon)" ['] hexagon-board ui-check-item 11 tick-at !
     ]ui-menu
     s" Side panel" ['] side-panel! ui-check-item to panel-tick
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Details" ['] details ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!
   s" hexxataxx" prefs-app  panel-load ;

[defined] hexxataxx-no-run [if] [else]
ms-ticks hexxataxx-seed !
build
restart
ui-run
bye
[then]

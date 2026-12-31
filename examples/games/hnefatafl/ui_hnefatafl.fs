#! /usr/bin/env lugforth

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

\ Hnefatafl (11x11, the rules of Fetlar) in a native window (the ui words:
\ IUP on Linux and Windows, Haiku, the browser), against the computer: the
\ engine of hnefatafl.fs, the game of hnefatafl_play.fs.
\   lugforth examples/games/hnefatafl/ui_hnefatafl.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click a piece, then the square where it goes. Keys: n new, u undo, f sides,
\ t two players, 1 to 5 the level, c the next board, the arrows and space.

ui

include hnefatafl.fs
include hnefatafl_play.fs
include hnefatafl_rules.fs
include ../board_themes.fs
include ../ui_prefs.fs

40 value sq-size
0 value board-x   0 value board-y
0 value w-status   0 value w-info   0 value w-dark
0 value thinking
\ the ticked lines of the menus: 0 to 4 the levels, 5 to 11 the boards, 12
\ wobbly, 13 the attackers, 14 the defenders, 15 two players
16 constant #ticks
create w-ticks #ticks cells allot   w-ticks #ticks cells 0 fill
: tick-at ( i -- a )   cells w-ticks + ;

( ---- Drawing on the canvas ---- )
: layout ( -- )
   ui-canvas-size  2dup min 11 board-fit to sq-size
   sq-size 11 * - 2/ to board-y  sq-size 11 * - 2/ to board-x ;
: corner ( n -- x y )   11 /mod swap sq-size * board-x + swap sq-size * board-y + ;
: tint ( n -- rgb true | false )   \ the piece in hand, the last move, the men taken
   dup selected = if drop chosen-color theme-color true exit then
   dup taken-square? if drop taken-color theme-color true exit then
   last-square? if last-dark-color theme-color true else false then ;
: part ( n -- r )   sq-size 16 * * 72 / ;   \ n 72nds of a square, in sixteenths
: draw-empty {: n | x y :}
   n corner to y to x
   n tint if x y sq-size board-cell dup 4 roll board-rect
   else x y sq-size  n 11 /mod + 1 and 0=  n num>sq restricted? if drop 0 then  board-square then
   n num>sq restricted? if   \ a knot on the throne and the corners
      x 16 * 36 part + y 16 * 36 part + 2dup 22 part $e8c890 board-disc
      2dup 17 part $7a4a20 board-disc  8 part $e8c890 board-disc
   then ;
: draw-piece {: p x y | cx cy rim body ring :}
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   p 1 = if $7a6a5a $2a2420 $5a4c40 else $8a7a60 $f4efe2 $c8c0b0 then
   to ring to body to rim
   p 3 = if $6a4a10 to rim  $e8b020 to body  then
   cx cy  p 3 = if 31 else 27 then part  rim board-disc
   cx cy  p 3 = if 28 else 24 then part  body board-disc
   p 3 = if
      x sq-size 2/ + 1 -  y sq-size 4 / +  3  sq-size 2/  $fff4d0 board-rect
      x sq-size 4 / +  y sq-size 2/ + 1 -  sq-size 2/  3  $fff4d0 board-rect
   else cx cy 14 part ring board-disc  cx cy 11 part body board-disc then ;
: draw-square {: n | x y :}
   n corner to y to x
   n square@ ?dup if x y draw-piece then
   n target? if x 16 * 36 part +  y 16 * 36 part +  9 part  dot-color theme-color board-disc then ;
: draw-cursor ( -- )
   cursor? 0= if exit then
   kbd-num corner  sq-size 14 / 2 max {: x y t :}
   x y sq-size t $ffc818 board-rect   x  y sq-size + t -  sq-size t $ffc818 board-rect
   x y t sq-size $ffc818 board-rect   x sq-size + t -  y  t sq-size $ffc818 board-rect ;
: draw-board ( -- )
   board-x board-y sq-size 11 0 0 board-frame
   121 0 do i draw-empty loop
   board-theme wobbly-board = if board-x board-y sq-size 11 board-wobble then
   121 0 do i draw-square loop
   draw-cursor ;

( ---- What the labels say ---- )
create text 2000 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   2000 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: show ( w -- )   >r text text# r> ui-text! ;
: side+ ( side -- )   0> if s" Attackers" else s" Defenders" then text+ ;
: status-line ( -- )
   text0
   result case
      1 of s" The attackers win." text+ endof
      2 of s" The king escapes: the defenders win." text+ endof
      3 of s" Draw." text+ endof
      drop
      thinking if s" The computer thinks..." text+
      else side side+ s"  to play." text+ then
      0
   endcase ;
: ticked? ( i -- f )
   dup 5 < if 1+ level = exit then
   dup 12 < if 5 - board-theme = exit then
   case
      12 of board-theme wobbly-board = endof
      13 of computer -1 = endof
      14 of computer 1 = endof
      15 of computer 0= endof
      drop 0 0
   endcase ;
: ticks ( -- )   #ticks 0 do i ticked? i tick-at @ ui-value! loop ;
: status ( -- )
   status-line w-status show
   text0
   computer if s" You play the " text+ computer negate side+ else s" Two players" text+ then
   s" , level " text+  [char] 0 level + text text# + c!  text# 1+ to text#
   moves# if s" . Last move: " text+ moves# 1- undo-slot @ move>s text+ then
   w-info show   ticks ;
: refresh ( -- )   layout ui-erase board-backdrop draw-board status ;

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
   drop  result if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: square-at {: x y :}   ( x y -- n )
   x board-x < y board-y < or  x board-x - sq-size 11 * < 0= or
   y board-y - sq-size 11 * < 0= or if -1 exit then
   y board-y - sq-size / 11 *  x board-x - sq-size / + ;
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
      thinking if exit then
      kbd-off  ui-mouse square-at click
   then ;
: level! ( n -- )   dup to level  s" level" pref!  status ;
: level-1 1 level! ;   : level-2 2 level! ;   : level-3 3 level! ;
: level-4 4 level! ;   : level-5 5 level! ;
: theme! ( n -- )   dup to board-theme  s" board" pref!  refresh ;
: next-theme ( -- )   board-theme 1+ wobbly-board 1+ mod theme! ;
: classic-board 0 theme! ;   : green-board 1 theme! ;   : blue-board 2 theme! ;
: slate-board 3 theme! ;   : walnut-board 4 theme! ;   : marble-board 5 theme! ;
: original-theme original-board theme! ;
: wobbly-theme wobbly-board theme! ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then status ;
: play-attack thinking 0= if -1 to computer  -1 to selected  changed then ;
: play-defend thinking 0= if 1 to computer  -1 to selected  changed then ;
: on-key ( -- )
   ui-key case
      32 of thinking 0= if kbd-play then endof
      ui-k-left of -1 0 cursor-move endof
      ui-k-right of 1 0 cursor-move endof
      ui-k-up of 0 -1 cursor-move endof
      ui-k-down of 0 1 cursor-move endof
      [char] n of new-game! endof
      [char] u of undo! endof
      [char] f of sides! endof
      [char] t of two! endof
      [char] c of next-theme endof
      dup [char] 1 [char] 6 within if dup [char] 0 - level! then
   endcase ;
: rules-line ( a n -- )   text+  s\" \n" text+ ;
: rules ( -- )   \ the whole of them, from hnefatafl_rules.fs
   text0  ['] rules-line tafl-rules  text text# ui-message  status ;

: website ( -- )   s" https://luginf.github.io/lugforth/" ui-browse ;
: dark-01 ( -- n )   ui-dark@ if 1 else 0 then ;
: dark-changed ( -- )   ui-dark@ w-dark ui-value!  dark-01 s" dark" pref!  refresh ;
: load-prefs ( -- )   \ what the last run kept; checked, the file may say anything
   s" hnefatafl" prefs-app
   board-theme s" board" pref@  dup 0 wobbly-board 1+ within if to board-theme else drop then
   level s" level" pref@  dup 1 6 within if to level else drop then
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then ;

: build ( -- )
   s" Hnefatafl" ui-window
      s" " ui-label   ui-last to w-status
      sq-size 11 * sq-size + dup ['] on-mouse ui-canvas
      ['] refresh ui-onresize
      ui-row[
         s" New game" ['] new-game! ui-button
         s" Undo" ['] undo! ui-button
         s" Change sides" ['] sides! ui-button
         s" Rules" ['] rules ui-button
      ]ui-row
      s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
      s" New game" ['] new-game! ui-item
      s" Undo" ['] undo! ui-item
      s" Play the attackers" ['] play-attack ui-check-item 13 tick-at !
      s" Play the king" ['] play-defend ui-check-item 14 tick-at !
      s" Two players" ['] two! ui-check-item 15 tick-at !
      s" Dark mode" ['] toggle-dark ui-check-item to w-dark
      s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
      s" 1 (quick)" ['] level-1 ui-check-item 0 tick-at !   s" 2" ['] level-2 ui-check-item 1 tick-at !
      s" 3" ['] level-3 ui-check-item 2 tick-at !   s" 4" ['] level-4 ui-check-item 3 tick-at !
      s" 5 (slow)" ['] level-5 ui-check-item 4 tick-at !
   ]ui-menu
   s" Board" ui-menu[
      s" Classic" ['] classic-board ui-check-item 5 tick-at !   s" Green" ['] green-board ui-check-item 6 tick-at !
      s" Blue" ['] blue-board ui-check-item 7 tick-at !   s" Slate" ['] slate-board ui-check-item 8 tick-at !
      s" Walnut" ['] walnut-board ui-check-item 9 tick-at !   s" Marble" ['] marble-board ui-check-item 10 tick-at !
      s" Original" ['] original-theme ui-check-item 11 tick-at !
      s" Wobbly" ['] wobbly-theme ui-check-item 12 tick-at !
   ]ui-menu
   s" Help" ui-menu[
      s" Rules" ['] rules ui-item
      s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!   load-prefs ;

[defined] hnefatafl-no-run [if] [else]
ms-ticks tafl-seed !
build
restart
ui-run
bye
[then]

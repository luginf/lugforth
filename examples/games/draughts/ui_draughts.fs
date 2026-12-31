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

\ Draughts on 10x10 (the French rules) in a native window (the ui words:
\ IUP on Linux and Windows, Haiku, the browser), against the computer: the
\ engine of draughts.fs, the game of draughts_play.fs.
\   lugforth examples/games/draughts/ui_draughts.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click a piece, then the square where it ends. The menus choose the side and
\ the level. Keys: n new, u undo, f sides, t two players, v face to face (a king wears
\ a crown, turned for the top side), 1 to 8 the level, c the next board (the menu Board, board_themes.fs, and "Wobbly", an illusion). The board follows the
\ size of the window. The rules are those of international draughts.

ui

include draughts.fs
include draughts_play.fs
include ../board_themes.fs
include ../ui_prefs.fs

44 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas

0 value w-status   0 value w-info   0 value w-dark   \ w-dark: the tick of Dark mode
0 value thinking
0 value face2face      \ two players face to face: the crown of a king is turned for the top side
\ the ticked lines of the menus: 0 to 3 the levels, 4 to 10 the boards, 11 play
\ white, 12 black, 13 two players, 14 face to face
16 constant #ticks
create w-ticks #ticks cells allot   w-ticks #ticks cells 0 fill
: tick-at ( i -- a )   cells w-ticks + ;

( ---- Drawing on the canvas ---- )
: layout ( -- )   \ the largest board in the canvas, at its middle
   ui-canvas-size  2dup min 10 board-fit to sq-size
   sq-size 10 * - 2/ to board-y  sq-size 10 * - 2/ to board-x ;
: tint ( n -- rgb true | false )   \ the piece taken and the last move
   dup selected = if drop chosen-color theme-color true exit then
   dup last-square? 0= if drop false exit then
   last-move m-from over = last-move m-to rot = or
   if last-dark-color else taken-color then theme-color true ;
: part ( n -- r )   sq-size 16 * * 72 / ;   \ n 72nds of a square, in sixteenths
: top-side? ( p -- f )   0> flipped 0<> = ;   \ white is at the top when the board is turned
: top-side? ( p -- f )   0> flipped 0<> = ;   \ white is at the top when the board is turned
0 value kx   0 value ky   0 value ks
: kpt ( dx dy -- )   ks * part ky + swap ks * part kx + swap board-point ;   \ in 72nds of a square
: crown ( cx cy p -- )   \ a king: a gold disc, or in face to face a crown, turned for the top side
   face2face 0= if drop 9 part $e0b020 board-disc exit then
   top-side? if -1 else 1 then to ks   to ky to kx
   $e0b020 ui-ink  0 to board-count
   -12 7 kpt  -12 -6 kpt  -6 0 kpt  0 -11 kpt  6 0 kpt  12 -6 kpt  12 7 kpt
   board-fill ;
: draw-piece {: p x y | cx cy rim body ring :}
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   p 0> if $6a6a6a $f4efe2 $c8c0b0 else $9a9a9a $2a2a2a $606060 then
   to ring to body to rim
   cx cy 28 part rim board-disc    cx cy 24 part body board-disc
   cx cy 16 part ring board-disc   cx cy 13 part body board-disc
   p abs 2 = if cx cy p crown then ;   \ a king: a crown
: draw-empty {: n | x y :}
   n sq-size num>screen  board-y + to y  board-x + to x
   n tint if x y sq-size board-cell dup 4 roll board-rect
   else x y sq-size 0 board-square then ;
: draw-square {: n | x y :}   \ what stands on the square
   n sq-size num>screen  board-y + to y  board-x + to x
   n square@ ?dup if x y draw-piece then
   n target? if
     x 16 * 36 part +  y 16 * 36 part +  8 part  dot-color theme-color board-disc
   then ;
: draw-cursor ( -- )   \ a gold frame round the square of the keyboard
   cursor? 0= if exit then
   kbd-x sq-size * board-x +  kbd-y sq-size * board-y +  sq-size 14 / 2 max {: x y t :}
   x y sq-size t $ffc818 board-rect   x  y sq-size + t -  sq-size t $ffc818 board-rect
   x y t sq-size $ffc818 board-rect   x sq-size + t -  y  t sq-size $ffc818 board-rect ;
: draw-board ( -- )
   board-x board-y sq-size 10 flipped 0 board-frame   \ no letters: squares have numbers
   10 0 do 10 0 do
     i j + 1 and 0= if
       i sq-size * board-x +  j sq-size * board-y +  sq-size -1 board-square
     then
   loop loop
   51 1 do i draw-empty loop
   board-theme wobbly-board = if board-x board-y sq-size 10 board-wobble then
   51 1 do i draw-square loop
   draw-cursor ;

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
: ticked? ( i -- f )   \ the line of the menu that says what is chosen
   dup 4 < if 1+ 2* level = exit then
   dup 11 < if 4 - board-theme = exit then
   dup 15 = if drop board-theme wobbly-board = exit then
   case
     11 of computer -1 = endof   12 of computer 1 = endof
     13 of computer 0= endof     14 of face2face 0<> endof
     drop 0 0
   endcase ;
: ticks ( -- )   #ticks 0 do i ticked? i tick-at @ ui-value! loop ;
: status ( -- )
   status-line w-status show
   text0
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  [char] 0 level + text text# + c!  text# 1+ to text#
   last? if s" . Last move: " text+ last-move move>s text+ then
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
   drop  outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     kbd-off
     ui-mouse board-y - swap board-x - swap  sq-size screen> click
   then ;
: keep ( n a n -- )   pref! ;
: level! ( n -- )   dup to level  s" level" keep  status ;
: face! ( f -- )   dup to face2face  s" face" keep  refresh ;
: face-to-face ( -- )   face2face 0= face! ;
: level-2 2 level! ;   : level-4 4 level! ;   : level-6 6 level! ;   : level-8 8 level! ;
: theme! ( n -- )   dup to board-theme  s" board" keep  refresh ;
: next-theme ( -- )   board-theme 1+ wobbly-board 1+ mod theme! ;
: classic-board 0 theme! ;   : green-board 1 theme! ;   : blue-board 2 theme! ;
: slate-board 3 theme! ;   : walnut-board 4 theme! ;   : marble-board 5 theme! ;
: original-theme original-board theme! ;
: wobbly-theme wobbly-board theme! ;
: play-white 1 play-as ;   : play-black -1 play-as ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then status ;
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
     [char] v of face-to-face endof
     dup [char] 1 [char] 9 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
r| International draughts, on 10x10.

Click a piece, then the square where
it ends: the dots show the moves.

Taking is compulsory, and so is the
capture that takes the most pieces.

A side that cannot move loses.| ui-message ;
: details ( -- )
r| INTERNATIONAL DRAUGHTS (10x10)
  20 men each. White begins.

MOVING
  A man: one square forward, diagonally.
  A king: as far as it likes along a
    diagonal.

TAKING
  Compulsory. Forward and backward.
  The longest sequence must be played
    (a king counts as a man).
  A king takes from a distance and lands
    on any free square beyond.
  The pieces taken leave at the end,
    and cannot be jumped twice.

KING
  A man that ends its move on the last
  row. Passing through is not enough.

END OF THE GAME
  A side that cannot move loses.
  Draw: 25 moves of each side with
    kings only, nothing taken.
  Draw: a king against a king.

NOT DONE
  The draw by repeating a position,
  the endings of 16 and 5 moves, clock.

KEYS
  arrows          a cursor on the board
  space           click its square
  n new game      u undo
  f change sides  t two players
  1-8 level       c next board| ui-message ;

: website ( -- )   s" https://luginf.github.io/lugforth/" ui-browse ;

: dark-01 ( -- n )   ui-dark@ if 1 else 0 then ;
: dark-changed ( -- )   ui-dark@ w-dark ui-value!  dark-01 s" dark" keep  refresh ;
: load-prefs ( -- )   \ what the last run kept; checked, the file may say anything
   s" draughts" prefs-app
   board-theme s" board" pref@  dup 0 wobbly-board 1+ within if to board-theme else drop then
   0 s" face" pref@  0<> to face2face
   level s" level" pref@  dup 1 10 within if to level else drop then
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then ;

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
     s" Play white" ['] play-white ui-check-item 11 tick-at !
     s" Play black" ['] play-black ui-check-item 12 tick-at !
     s" Two players" ['] two! ui-check-item 13 tick-at !
     s" Face to face" ['] face-to-face ui-check-item 14 tick-at !
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
     s" 2 (quick)" ['] level-2 ui-check-item 0 tick-at !   s" 4" ['] level-4 ui-check-item 1 tick-at !
     s" 6" ['] level-6 ui-check-item 2 tick-at !   s" 8 (slow)" ['] level-8 ui-check-item 3 tick-at !
   ]ui-menu
   s" Board" ui-menu[
     s" Classic" ['] classic-board ui-check-item 4 tick-at !   s" Green" ['] green-board ui-check-item 5 tick-at !
     s" Blue" ['] blue-board ui-check-item 6 tick-at !   s" Slate" ['] slate-board ui-check-item 7 tick-at !
     s" Walnut" ['] walnut-board ui-check-item 8 tick-at !   s" Marble" ['] marble-board ui-check-item 9 tick-at !
     s" Original" ['] original-theme ui-check-item 10 tick-at !
     s" Wobbly" ['] wobbly-theme ui-check-item 15 tick-at !
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Details" ['] details ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!   load-prefs ;

[defined] draughts-no-run [if] [else]
ms-ticks draughts-seed !
build
restart
ui-run
bye
[then]

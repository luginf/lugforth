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

\ Reversi (Othello) in a native window (the ui words: IUP on Linux and
\ Windows, Haiku, the browser), against the computer: the engine of
\ reversi.fs, the game of reversi_play.fs.
\   lugforth examples/games/reversi/ui_reversi.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click a square where you can play (the dots show them). The menus choose
\ the side and the level. Keys: n new, u undo, f sides, t two players, h the
\ dots, 1 to 8 the level. The board follows the size of the window.

ui

include reversi.fs
include reversi_play.fs
include ../board_themes.fs
include ../ui_prefs.fs

44 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas
$2f8a4d constant felt   $277a42 constant felt2   $144a28 constant line-col
$e8e04a constant last-col   $d06a40 constant turned-col

0 value w-status   0 value w-info   0 value w-dark   \ w-dark: the tick of Dark mode
0 value thinking
-1 value hints         \ the dots of the legal moves
\ the ticked lines of the menus: 0 to 3 the levels, 4 play black, 5 white, 6 two players, 7 dots
8 constant #ticks
create w-ticks #ticks cells allot   w-ticks #ticks cells 0 fill
: tick-at ( i -- a )   cells w-ticks + ;

( ---- Drawing on the canvas ---- )
: layout ( -- )   \ the largest board in the canvas, at its middle
   ui-canvas-size  2dup min 8 board-fit to sq-size
   sq-size 8 * - 2/ to board-y  sq-size 8 * - 2/ to board-x ;
: part ( n -- r )   sq-size 16 * * 72 / ;   \ n 72nds of a square, in sixteenths
: corner ( n -- x y )   sq-size n>screen  board-y + swap board-x + swap ;
: draw-square {: n | x y :}
   n corner to y to x
   x y sq-size 1+ dup n 8 /mod + 1 and if felt2 else felt then board-rect ;
: draw-disc {: p x y | cx cy :}
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   cx cy 31 part  p 0> if $303030 else $b8b0a0 then board-disc
   cx cy 28 part  p 0> if $141414 else $f6f2e8 then board-disc
   cx cy 20 part  p 0> if $242424 else $e8e2d4 then board-disc ;
: draw-mark {: n | x y :}   \ what stands on the square, and the marks
   n corner to y to x
   n square@ ?dup if x y draw-disc then
   n last-square? if x 3 + y 3 + 5 5 last-col board-rect exit then
   n turned? if x 3 + y 3 + 4 4 turned-col board-rect exit then
   hints computer-turn? 0= and thinking 0= and outcome 0= and n legal? and if
     x 16 * 36 part +  y 16 * 36 part +  6 part  $d8f0d8 board-disc
   then ;
: draw-board ( -- )
   board-x 1- board-y 1-  sq-size 8 * 2 +  dup  line-col board-rect
   64 0 do i draw-square loop
   64 0 do i draw-mark loop ;

( ---- What the labels say ---- )
create text 80 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   80 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: text-n ( n -- )   s>d <# #s #> text+ ;
: show ( w -- )   >r text text# r> ui-text! ;
: color+ ( color -- )   0> if s" Black" else s" White" then text+ ;
: status-line ( -- )   \ who plays, or the end of the game
   text0
   outcome case
     1 of s" Black wins, " text+ 1 discs text-n s"  to " text+ -1 discs text-n endof
     2 of s" White wins, " text+ -1 discs text-n s"  to " text+ 1 discs text-n endof
     3 of s" A draw, " text+ 1 discs text-n s"  discs each." text+ endof
     drop
     passed if passed color+ s"  passed. " text+ then
     thinking if s" The computer thinks..." text+
     else side color+ s"  to play." text+ then
     0
   endcase ;
: ticked? ( i -- f )
   dup 4 < if 1+ 2* level = exit then
   case
     4 of computer -1 = endof   5 of computer 1 = endof
     6 of computer 0= endof     7 of hints 0<> endof
     drop 0 0
   endcase ;
: ticks ( -- )   #ticks 0 do i ticked? i tick-at @ ui-value! loop ;
: status ( -- )
   status-line w-status show
   text0
   s" Black " text+ 1 discs text-n s"   White " text+ -1 discs text-n
   s"   ---   " text+
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  level text-n
   last-n 0< 0= if s" . Last move: " text+ last-n move>s text+ then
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
     ui-mouse board-y - swap board-x - swap  sq-size screen> click
   then ;
: keep ( n a n -- )   pref! ;
: level! ( n -- )   dup to level  s" level" keep  status ;
: level-2 2 level! ;   : level-4 4 level! ;   : level-6 6 level! ;   : level-8 8 level! ;
: hints! ( -- )   hints 0= to hints  hints 1 and s" hints" keep  refresh ;
: play-black 1 play-as ;   : play-white -1 play-as ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then status ;
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] h of hints! endof
     dup [char] 1 [char] 9 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
r| Reversi (Othello), on 8x8.

Click a square where you can play: the
dots show them. The discs of the other
color between your new disc and one of
yours turn over.

A side that cannot move passes. When
nobody can, the side with more discs
wins.| ui-message ;
: details ( -- )
r| REVERSI (OTHELLO), 8x8
  2 discs each in the middle. Black begins.

PLAYING
  Put a disc on an empty square so that,
  in at least one of the 8 directions, a
  run of discs of the other color ends on
  a disc of yours: they all turn over.
  A move must turn at least one disc.

PASSING
  A side that cannot move passes, and the
  other plays again.

END OF THE GAME
  When neither side can move (the board
  is often full). More discs wins; the
  same number is a draw.

TIPS
  The corners cannot be taken back. The
  squares next to a corner are risky.

KEYS
  n new game      u undo
  f change sides  t two players
  h the dots      1-8 level| ui-message ;

: website ( -- )   s" https://luginf.github.io/lugforth/" ui-browse ;

: dark-01 ( -- n )   ui-dark@ if 1 else 0 then ;
: dark-changed ( -- )   ui-dark@ w-dark ui-value!  dark-01 s" dark" keep  refresh ;
: load-prefs ( -- )   \ what the last run kept; checked, the file may say anything
   s" reversi" prefs-app
   level s" level" pref@  dup 1 10 within if to level else drop then
   1 s" hints" pref@  0<> to hints
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then ;

: build ( -- )
   s" Reversi" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 8 * dup ['] on-mouse ui-canvas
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
     s" Play black" ['] play-black ui-check-item 4 tick-at !
     s" Play white" ['] play-white ui-check-item 5 tick-at !
     s" Two players" ['] two! ui-check-item 6 tick-at !
     s" Show the moves" ['] hints! ui-check-item 7 tick-at !
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
     s" 2 (quick)" ['] level-2 ui-check-item 0 tick-at !   s" 4" ['] level-4 ui-check-item 1 tick-at !
     s" 6" ['] level-6 ui-check-item 2 tick-at !   s" 8 (slow)" ['] level-8 ui-check-item 3 tick-at !
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Details" ['] details ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!   load-prefs ;

[defined] reversi-no-run [if] [else]
ms-ticks reversi-seed !
build
restart
ui-run
bye
[then]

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

\ Reversi (Othello) in a native window (the ui words: IUP on Linux and
\ Windows, Haiku, the browser), against the computer: the engine of
\ reversi.fs, the game of reversi_play.fs.
\   lugforth examples/games/reversi/ui_reversi.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click a square where you can play (the dots show them). At the right: the
\ score (a frame and a progress bar), radio buttons for the side, a spin box
\ for the level, a switch for the dots, and tabs with the list of the moves
\ (a table) and a short help. The discs turn over with a quick flip. Keys: n
\ new, u undo, f sides, t two players, h the dots, 1 to 8 the level. The board
\ follows the size of the window. The menus: Game (new game, undo, play as,
\ level), View (the right panel, the flip, the dots, 4 boards, 3 sets of
\ discs, dark mode) and Help.

ui

include reversi.fs
include reversi_play.fs
include ../board_themes.fs
include ../ui_prefs.fs

44 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas
$2f8a4d constant felt   $277a42 constant felt2   $144a28 constant line-col
$e8e04a constant last-col   $d06a40 constant turned-col
\ the board: 0 green felt (drawn here), 1 walnut, 2 marble, 3 blue (board_themes.fs)
0 value board-style
create style-theme 0 , 4 , 5 , 2 ,
\ the discs: three rings of colors for black, then for white; sets: classic, red and yellow, wood
0 value piece-set
create piece-table
  $303030 , $141414 , $242424 ,   $b8b0a0 , $f6f2e8 , $e8e2d4 ,
  $5a0e0e , $b01c1c , $d03030 ,   $a88410 , $f2cc3a , $fadc66 ,
  $2c1a0c , $4a2e16 , $5c3a1c ,   $b8935a , $e2c58e , $efd8a8 ,
: disc-col ( p ring -- rgb )   \ p > 0 is black
   swap 0> if 0 else 3 then +  piece-set 6 * +  cells piece-table + @ ;
-1 value anim-on?   -1 value panel-on?   0 value w-panel

0 value w-status   0 value w-info   0 value w-dark   \ w-dark: the tick of Dark mode
0 value thinking
-1 value hints         \ the dots of the legal moves
0 value w-black   0 value w-white   0 value w-bar      \ the score
0 value w-opt-b   0 value w-opt-w   0 value w-opt-2    \ the radio buttons
0 value w-spin    0 value w-hints   0 value w-moves    \ the level, the dots, the table
0 value syncing        \ true while the widgets are set from the game: no action then
0 value shown          \ the moves the table shows
36 constant rows       \ rows of the table: two moves each
\ the ticked lines of the menus: see ticked?
21 constant #ticks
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
   board-style 0= if
     x y sq-size 1+ dup n 8 /mod + 1 and if felt2 else felt then board-rect
   else x y sq-size n 8 /mod + 1 and 0= board-square then ;
: draw-disc {: p x y | cx cy :}
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   cx cy 31 part  p 0 disc-col board-disc
   cx cy 28 part  p 1 disc-col board-disc
   cx cy 20 part  p 2 disc-col board-disc ;
( ---- The flip: a turned disc gets thin, then wide again in the other color ---- )
5 constant flip-steps   25 constant flip-ms
0 value flip-step      \ 0 when nothing turns, else 1 to 4
create flip-width 0 , 10 , 4 , 4 , 10 ,   \ sixteenths of the width, by step
: flat-disc {: x y r rx rgb :}   \ an ellipse rx wide and r high
   rgb ui-ink  0 to board-count
   32 0 do
     rx i board-cosine 16384 */ x +  r i 24 + board-cosine 16384 */ y +  board-point
   loop board-fill ;
: flip-disc {: p x y | cx cy k :}   \ p is the new color: the old one shows at first
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   flip-step 3 < if p negate to p then
   flip-step cells flip-width + @ to k
   cx cy 31 part  31 part k 16 */  p 0 disc-col flat-disc
   cx cy 28 part  28 part k 16 */  p 1 disc-col flat-disc
   cx cy 20 part  20 part k 16 */  p 2 disc-col flat-disc ;
: draw-mark {: n | x y :}   \ what stands on the square, and the marks
   n corner to y to x
   n square@ ?dup if
     flip-step 0<> n turned? and if x y flip-disc else x y draw-disc then
   then
   n last-square? if x 3 + y 3 + 5 5 last-col board-rect exit then
   n turned? if x 3 + y 3 + 4 4 turned-col board-rect exit then
   hints computer-turn? 0= and thinking 0= and outcome 0= and n legal? and if
     x 16 * 36 part +  y 16 * 36 part +  6 part  board-style if dot-color theme-color else $d8f0d8 then board-disc
   then ;
: draw-board ( -- )
   board-x 1- board-y 1-  sq-size 8 * 2 +  dup  board-style if $202020 else line-col then board-rect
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
: ticked? ( i -- f )   \ 0-2 play as, 3 dots, 4-11 level 1-8, 12 panel, 13 flip, 14-17 board, 18-20 discs
   dup 3 < if
     case 0 of computer -1 = endof   1 of computer 1 = endof   2 of computer 0= endof  drop 0 0 endcase exit
   then
   dup 3 = if drop hints 0<> exit then
   dup 12 < if 3 - level = exit then
   dup 12 = if drop panel-on? 0<> exit then
   dup 13 = if drop anim-on? 0<> exit then
   dup 18 < if 14 - board-style = exit then
   18 - piece-set = ;
: ticks ( -- )   \ the menu and the widgets follow the game; they do not act meanwhile
   -1 to syncing
   #ticks 0 do i ticked? i tick-at @ ui-value! loop
   computer -1 = if -1 w-opt-b ui-value! then
   computer 1 = if -1 w-opt-w ui-value! then
   computer 0= if -1 w-opt-2 ui-value! then
   level w-spin ui-value!   hints 0<> w-hints ui-value!
   0 to syncing ;
: score ( -- )   \ the frame of the discs, and the share of black in the bar
   text0 s" Black  " text+ 1 discs text-n  w-black show
   text0 s" White  " text+ -1 discs text-n  w-white show
   1 discs dup -1 discs +  ?dup if 100 swap */ else drop 50 then  w-bar ui-value! ;
: ply-text ( i -- a n )   \ the move i of the game: d3, or pass
   /undo * cells history + @  dup 0< if drop s" pass" else move>s then ;
: moves-table ( -- )   \ two moves a row: only what changed is written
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
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  level text-n
   last-n 0< 0= if s" . Last move: " text+ last-n move>s text+ then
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
defer anim-again   \ the timer of the flip: anim-step is not known inside itself
: anim-step ( -- )
   flip-step 1+ to flip-step
   flip-step flip-steps < 0= if 0 to flip-step then
   redraw
   flip-step if flip-ms ['] anim-again ui-after then ;
' anim-step is anim-again
: ui-changed ( -- )
   flip-step if flip-ms ['] anim-again ui-after then
   computer-turn? thinking 0= and if
     -1 to thinking  flip-step if 160 else 100 then ['] next-think ui-after
   then
   refresh ;
' ui-changed is changed
: ui-moved ( count -- )   \ a move was made: the discs it turned flip
   0> anim-on? and if 1 to flip-step then
   outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     ui-mouse board-y - swap board-x - swap  sq-size screen> click
   then ;
: keep ( n a n -- )   pref! ;
: level! ( n -- )   dup to level  s" level" keep  status ;
: panel! ( -- )   panel-on? 0= to panel-on?  panel-on? 1 and s" panel" keep
   panel-on? w-panel ui-visible!  refresh ;
: anim! ( -- )   anim-on? 0= to anim-on?  anim-on? 1 and s" anim" keep  0 to flip-step  refresh ;
: style! ( n -- )   dup to board-style  dup cells style-theme + @ to board-theme
   s" board" keep  refresh ;
: pieces! ( n -- )   dup to piece-set  s" pieces" keep  refresh ;
: lvl: ( n "name" -- )   create ,  does> @ level! ;
: sty: ( n "name" -- )   create ,  does> @ style! ;
: pcs: ( n "name" -- )   create ,  does> @ pieces! ;
1 lvl: level-1   2 lvl: level-2   3 lvl: level-3   4 lvl: level-4
5 lvl: level-5   6 lvl: level-6   7 lvl: level-7   8 lvl: level-8
0 sty: felt-board   1 sty: walnut-board   2 sty: marble-board   3 sty: blue-board
0 pcs: classic-discs   1 pcs: red-discs   2 pcs: wood-discs
: hints! ( -- )   hints 0= to hints  hints 1 and s" hints" keep  refresh  ticks ;
: spin-changed ( -- )   syncing if exit then
   w-spin ui-value@ dup 1 9 within if level! else drop then ;
: hints-changed ( -- )   syncing if exit then
   w-hints ui-value@ 0<> to hints  hints 1 and s" hints" keep  refresh  ticks ;
: play-black 1 play-as ;   : play-white -1 play-as ;
: new-game! thinking 0= if 0 to flip-step restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then status ;
: opt-on? ( w -- f )   \ the option was just chosen by the user (the one left is told too)
   syncing if drop 0 exit then  ui-value@ 0<> ;
: opt-black ( -- )   w-opt-b opt-on? if
     thinking if status else computer -1 <> if play-black then then then ;
: opt-white ( -- )   w-opt-w opt-on? if
     thinking if status else computer 1 <> if play-white then then then ;
: opt-two ( -- )   w-opt-2 opt-on? if
     thinking if status else computer if two-players then then then ;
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
   level s" level" pref@  dup 1 9 within if to level else drop then
   1 s" hints" pref@  0<> to hints
   -1 s" anim" pref@  0<> to anim-on?   -1 s" panel" pref@  0<> to panel-on?
   0 s" board" pref@  dup 0 4 within if dup to board-style  cells style-theme + @ to board-theme else drop then
   0 s" pieces" pref@  dup 0 3 within if to piece-set else drop then
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then ;

: fill-table ( -- )   \ the header, the numbers, and rows to write the moves in
   s" #" 0 1 w-moves ui-table-cell!
   s" Black" 0 2 w-moves ui-table-cell!
   s" White" 0 3 w-moves ui-table-cell!
   rows 0 do
     w-moves ui-table-add
     text0 i 1+ text-n  text text#  i 1+ 1 w-moves ui-table-cell!
   loop ;
: panel ( -- )   \ the right side of the window
   s" Score" ui-frame[
     ui-row[
       s" Black  00" ui-label   ui-last to w-black   ui-last ui-bold!
       s" White  00" ui-label   ui-last to w-white   ui-last ui-bold!
     ]ui-row
     ui-progress to w-bar   50 w-bar ui-value!
   ]ui-frame
   ui-row[
     s" Play" ui-frame[
       ui-radio[
         s" As Black" ui-option to w-opt-b   ['] opt-black ui-onchange
         s" As White" ui-option to w-opt-w   ['] opt-white ui-onchange
         s" Two players" ui-option to w-opt-2   ['] opt-two ui-onchange
       ]ui-radio
     ]ui-frame
     s" Level" ui-frame[
       ui-spin to w-spin   1 8 w-spin ui-spin-range!   level w-spin ui-value!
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
       s" Click a lit square." ui-label
       s" The dots show where" ui-label
       s" you can play. Your new" ui-label
       s" disc turns the discs" ui-label
       s" it traps between itself" ui-label
       s" and one of yours." ui-label
       s" Keys: n u f t h, 1 to 8" ui-label
     ]ui-tab
   ]ui-tabs   270 ui-last ui-width! ;

: build ( -- )
   s" Reversi" ui-window
     s" " ui-label   ui-last to w-status
     ui-split[
       ui-col[ 440 dup ['] on-mouse ui-canvas   ['] refresh ui-onresize ]ui-col
       ui-col[ panel ]ui-col   ui-last to w-panel
     ]ui-split
     ui-row[
       s" New game" ['] new-game! ui-button
       s" Undo" ['] undo! ui-button
       s" Change sides" ['] sides! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Play as" ui-menu[
       s" Black" ['] play-black ui-check-item 0 tick-at !
       s" White" ['] play-white ui-check-item 1 tick-at !
       s" Two players" ['] two! ui-check-item 2 tick-at !
     ]ui-menu
     s" Level" ui-menu[
       s" 1 (quick)" ['] level-1 ui-check-item 4 tick-at !
       s" 2" ['] level-2 ui-check-item 5 tick-at !
       s" 3" ['] level-3 ui-check-item 6 tick-at !
       s" 4" ['] level-4 ui-check-item 7 tick-at !
       s" 5" ['] level-5 ui-check-item 8 tick-at !
       s" 6" ['] level-6 ui-check-item 9 tick-at !
       s" 7" ['] level-7 ui-check-item 10 tick-at !
       s" 8 (slow)" ['] level-8 ui-check-item 11 tick-at !
     ]ui-menu
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" View" ui-menu[
     s" Show right panel" ['] panel! ui-check-item 12 tick-at !
     s" Show animation" ['] anim! ui-check-item 13 tick-at !
     s" Show the moves" ['] hints! ui-check-item 3 tick-at !
     s" Board" ui-menu[
       s" Green felt" ['] felt-board ui-check-item 14 tick-at !
       s" Walnut" ['] walnut-board ui-check-item 15 tick-at !
       s" Marble" ['] marble-board ui-check-item 16 tick-at !
       s" Blue" ['] blue-board ui-check-item 17 tick-at !
     ]ui-menu
     s" Discs" ui-menu[
       s" Black and white" ['] classic-discs ui-check-item 18 tick-at !
       s" Red and yellow" ['] red-discs ui-check-item 19 tick-at !
       s" Wood" ['] wood-discs ui-check-item 20 tick-at !
     ]ui-menu
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Details" ['] details ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!   load-prefs
   panel-on? w-panel ui-visible! ;

[defined] reversi-no-run [if] [else]
ms-ticks reversi-seed !
build
restart
ui-run
bye
[then]

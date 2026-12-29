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
\ The Royal Game of Ur in a native window (the ui words: IUP on Linux and
\ Windows, Haiku, the browser), against the computer: the engine of ur.fs, the
\ game of ur_play.fs.
\   lugforth examples/games/ur/ui_ur.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Roll (the button, space, or a click on the dice), then click a lit piece, or
\ the square with a dot where it goes. A new piece enters from the start box of
\ your row (the pale one), a piece leaves by the out box (beside it). Keys:
\ n new, u undo, f sides, t two players, h the lights, 1 to 4 the level. The
\ rules are in README.md; the drawings of the squares are ours.

ui

include ur.fs
include ur_play.fs
include ../board_themes.fs

40 value cell-w
0 value board-x   0 value board-y     \ the top left of the board on the canvas
$7a5230 constant wood-col     $5a3a20 constant edge-col
$e0c890 constant cell-col     $d4b878 constant cell2-col
$2c4a8c constant lapis-col    $a83c28 constant red-col
$f4efe0 constant white-col    $181410 constant black-col
$28b848 constant lit-col      $f08020 constant last-col
$b0a088 constant box-col      $d8ccb0 constant start-box-col

600 constant pause-ms
-1 value hints
0 value due                \ an auto step is waiting on a timer
0 value syncing
0 value w-status   0 value w-info   0 value w-dark   0 value w-roll
0 value w-opt-w    0 value w-opt-b  0 value w-opt-2
0 value w-spin     0 value w-hints  0 value w-moves

( ---- Cells on the canvas: the board, and the dice under it ---- )
: layout {: | cw ch :}
   ui-canvas-size to ch to cw
   cw 8 /  ch 4 /  min 4 - 20 max to cell-w
   cw cell-w 8 * - 2/ to board-x   ch cell-w 4 * - 2/ to board-y ;
: cell-x ( col -- x )   cell-w * board-x + ;
: cell-y ( row -- y )   cell-w * board-y + ;
: unit ( n -- px )   cell-w * 32 / ;       \ a cell is 32 units
: disc-at {: x y r rgb :}   \ x y in pixels, r in units
   x 16 *  y 16 *  r cell-w * 2/  rgb board-disc ;

( ---- The squares ---- )
0 value mx   0 value my                    \ the middle of the square drawn
: sdisc {: dx dy r rgb :}   mx dx unit +  my dy unit +  r rgb disc-at ;
: rosette
   0 -9 3 lapis-col sdisc   0 9 3 lapis-col sdisc   -9 0 3 lapis-col sdisc   9 0 3 lapis-col sdisc
   -6 -6 3 red-col sdisc   6 -6 3 red-col sdisc   -6 6 3 red-col sdisc   6 6 3 red-col sdisc
   0 0 6 lapis-col sdisc   0 0 3 white-col sdisc ;
: eyes
   -7 -7 4 lapis-col sdisc   7 -7 4 lapis-col sdisc   -7 7 4 lapis-col sdisc   7 7 4 lapis-col sdisc
   -7 -7 2 red-col sdisc   7 -7 2 red-col sdisc   -7 7 2 red-col sdisc   7 7 2 red-col sdisc
   0 0 2 red-col sdisc ;
: dots5
   0 0 5 red-col sdisc   -8 -8 2 lapis-col sdisc   8 -8 2 lapis-col sdisc
   -8 8 2 lapis-col sdisc   8 8 2 lapis-col sdisc ;
: stripes
   5 0 do  mx 10 unit -  my 10 unit - i 5 * unit +  21 unit  2 unit 1 max  lapis-col board-rect  loop
   0 0 4 red-col sdisc ;
: rosette-at? {: col row :}   ( col row -- f )
   row 1 = if col 3 = else col 0=  col 6 = or then ;
: draw-square {: col row | x y :}
   col cell-x to x   row cell-y to y
   x y cell-w cell-w edge-col board-rect
   x 1+ y 1+ cell-w 2 - cell-w 2 -  col row + 1 and if cell2-col else cell-col then board-rect
   x cell-w 2/ + to mx   y cell-w 2/ + to my
   col row rosette-at? if rosette exit then
   col row 2* + 3 mod case
     0 of eyes endof
     1 of dots5 endof
     drop stripes 0
   endcase ;

( ---- The pieces ---- )
: mark-dot {: x y dx dy rgb :}   x dx unit +  y dy unit +  2 rgb disc-at ;
: piece {: x y p | main mark :}
   p 0> if white-col to main black-col to mark else black-col to main white-col to mark then
   x y 11 mark disc-at   x y 10 main disc-at
   x y 0 0 mark mark-dot   x y -5 0 mark mark-dot   x y 5 0 mark mark-dot
   x y 0 -5 mark mark-dot   x y 0 5 mark mark-dot ;
: centre-x ( col -- x )   cell-x cell-w 2/ + ;
: centre-y ( row -- y )   cell-y cell-w 2/ + ;
: small {: x y p :}   \ a piece waiting or out, with its outline
   x y 5 p 0> if black-col else white-col then disc-at
   x y 4 p 0> if white-col else black-col then disc-at ;
: draw-boxes {: p | row y n x :}   \ the pieces waiting and out, as small discs
   p own-row to row   row cell-y to y
   start-col cell-x 2 + y 2 + cell-w 4 - cell-w 4 -  start-box-col board-rect
   out-col cell-x 2 + y 2 + cell-w 4 - cell-w 4 -  box-col board-rect
   p 0 at@ to n
   n 0 ?do
      start-col cell-x i 4 mod 7 * 5 + unit +  y i 4 / 10 * 9 + unit +  p small
   loop
   p 15 at@ to n
   n 0 ?do
      out-col cell-x i 4 mod 7 * 5 + unit +  y i 4 / 10 * 9 + unit +  p small
   loop ;
: draw-pieces {: p :}
   15 1 do
      p i at@ if p i place-col centre-x  p i place-row centre-y  p piece then
   loop ;

( ---- The lights and the dice ---- )
: corners {: x y :}   \ a frame just inside the square at x y
   x 1+ y 1+ cell-w 2 - 3 lit-col board-rect
   x 1+ y cell-w + 4 - cell-w 2 - 3 lit-col board-rect
   x 1+ y 1+ 3 cell-w 2 - lit-col board-rect
   x cell-w + 4 - y 1+ 3 cell-w 2 - lit-col board-rect ;
: draw-light {: col row :}
   col row target case
     1 of col cell-x row cell-y corners endof
     2 of col centre-x row centre-y 4 lit-col disc-at endof
   endcase ;
: draw-lights
   hints 0= if exit then
   3 0 do 8 0 do i j draw-light loop loop ;
: draw-last
   last-to 0< last-to 15 = or if exit then
   last-side last-to place-col cell-x cell-w + 7 unit -
   last-side last-to place-row cell-y 3 +  4 unit 3 max dup last-col board-rect ;
: triangle {: x y | n :}   \ its tip at x y
   17 unit to n
   n 0 ?do  x i 2/ 1+ -  y i +  i 2/ 1+ 2* 1+  1  lapis-col board-rect  loop ;
: draw-die {: i | x y :}
   board-x i 28 * unit + 14 unit + to x   3 cell-y 8 unit + to y
   x y triangle
   dice-mask i rshift 1 and if x y 8 unit + 3 white-col disc-at then ;
: draw-dice   4 0 do i draw-die loop ;

: draw-all
   layout ui-erase board-backdrop
   0 cell-x 3 -  0 cell-y 3 -  4 cell-w * 6 +  cell-w 3 * 6 +  wood-col board-rect
   6 cell-x 3 -  0 cell-y 3 -  2 cell-w * 6 +  cell-w 3 * 6 +  wood-col board-rect
   0 cell-x 3 -  1 cell-y 3 -  8 cell-w * 6 +  cell-w 6 +  wood-col board-rect
   3 0 do
      8 0 do  j 1 =  i 4 < or  i 5 > or  if i j draw-square then  loop
   loop
   1 draw-boxes  -1 draw-boxes
   1 draw-pieces  -1 draw-pieces  draw-last  draw-lights  draw-dice ;

( ---- What the labels say ---- )
create text 96 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   96 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: text-n ( n -- )   s>d <# #s #> text+ ;
: show ( w -- )   >r text text# r> ui-text! ;
: side+ ( p -- )   0> if s" White" else s" Black" then text+ ;
: status-line
   text0
   last-lost if last-lost side+ s"  lost the turn. " text+ then
   outcome if outcome 1 = if 1 else -1 then side+ s"  wins!" text+ exit then
   side side+
   computer-turn? if s"  plays..." text+ exit then
   die 0< if s"  to roll." text+ exit then
   s"  rolled " text+ die text-n
   stuck? if s" : no move." text+ else s" , choose a piece." text+ then ;
: info-line
   text0
   computer if s" You play " text+ computer negate side+ else s" Two players" text+ then
   s" , level " text+ level text-n
   die 0< dice-mask 0<> and if
     s" . " text+ dice-side side+ s"  rolled " text+ dice-mask mask>die text-n then ;
40 constant rows           \ the last turns in the table
-1 value shown
: turns-table {: | first k :}
   moves# shown = if exit then
   moves# rows - 0 max to first
   rows 0 do
      first i + to k
      k moves# < if
         text0 k 1+ text-n  text text#  i 1+ 1 w-moves ui-table-cell!
         text0 k ply-side side+  text text#  i 1+ 2 w-moves ui-table-cell!
         k ply>s  i 1+ 3 w-moves ui-table-cell!
      else
         s" " i 1+ 1 w-moves ui-table-cell!
         s" " i 1+ 2 w-moves ui-table-cell!
         s" " i 1+ 3 w-moves ui-table-cell!
      then
   loop
   moves# to shown
   moves# if moves# rows min w-moves ui-value! then ;
: ticks   \ the widgets follow the game; they do not act meanwhile
   -1 to syncing
   computer -1 = if -1 w-opt-w ui-value! then
   computer 1 = if -1 w-opt-b ui-value! then
   computer 0= if -1 w-opt-2 ui-value! then
   level w-spin ui-value!   hints 0<> w-hints ui-value!
   0 to syncing ;
: refresh ( -- )
   draw-all  status-line w-status show  info-line w-info show  turns-table  ticks ;

( ---- The turns that need nobody, after a pause ---- )
defer next-step
: schedule-auto   auto? due 0= and if -1 to due  pause-ms ['] next-step ui-after then ;
: auto-now   0 to due  auto-step  refresh  schedule-auto ;
' auto-now is next-step
: ui-changed   refresh  schedule-auto ;
' ui-changed is changed
: ui-moved ( kind -- )
   drop  outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: human-roll   computer-turn? 0= if roll-it then ;
: click-at {: x y | col row :}
   y board-y < x board-x < or if exit then
   x board-x - cell-w / to col   y board-y - cell-w / to row
   col 8 < 0= if exit then
   row 3 < if col row click-cell exit then
   row 3 = col 4 < and if human-roll then ;
: on-mouse   ui-mouse-kind ui-down = if ui-mouse click-at then ;
: undo!   take-back ;
: new-game!   restart ;
: sides!   change-sides ;
: two!   two-players ;
: level! ( n -- )   to level  refresh ;
: hints!   hints 0= to hints  refresh ;
: spin-changed   syncing if exit then
   w-spin ui-value@ dup 1 5 within if level! else drop then ;
: hints-changed   syncing if exit then   w-hints ui-value@ 0<> to hints  refresh ;
: opt-on? ( w -- f )   syncing if drop 0 exit then  ui-value@ 0<> ;
: opt-white   w-opt-w opt-on? if computer -1 <> if 1 play-as then then ;
: opt-black   w-opt-b opt-on? if computer 1 <> if -1 play-as then then ;
: opt-two   w-opt-2 opt-on? if computer if two-players then then ;
: on-key
   ui-key case
     32 of human-roll endof
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] h of hints! endof
     dup [char] 1 [char] 5 within if dup [char] 0 - level! then
   endcase ;
: details
r| THE ROYAL GAME OF UR
  A race of two sides, some 4500 years old.
  Its rules are lost in part: these are the
  reconstruction of Irving Finkel (British
  Museum).

  Each side has 7 pieces and a path of 14
  squares: 4 in its own row, the 8 of the
  middle row, then the 2 last squares of its
  own row.
  Four dice give 0 to 4. Move one piece that
  far: a new one from the start, or one on
  the board, never onto one of your own. You
  must move if you can.
  A piece of the other side you land on, in
  the middle row, goes back to the start.
  Rosettes: roll again. A piece on the middle
  rosette cannot be taken.
  A piece leaves with the exact roll. The
  first to bring its 7 pieces out wins.

KEYS
  space roll      n new game    u undo
  f change sides  t two players
  h the lights    1 to 4 level| ui-message ;
: website   s" https://luginf.github.io/lugforth/" ui-browse ;
: wikipedia   s" https://en.wikipedia.org/wiki/Royal_Game_of_Ur" ui-browse ;
: dark-changed   ui-dark@ w-dark ui-value!  refresh ;

: fill-table
   s" #" 0 1 w-moves ui-table-cell!
   s" Side" 0 2 w-moves ui-table-cell!
   s" Turn" 0 3 w-moves ui-table-cell!
   rows 0 do w-moves ui-table-add loop ;
: panel
   s" Play" ui-frame[
     ui-radio[
       s" As White" ui-option to w-opt-w   ['] opt-white ui-onchange
       s" As Black" ui-option to w-opt-b   ['] opt-black ui-onchange
       s" Two players" ui-option to w-opt-2   ['] opt-two ui-onchange
     ]ui-radio
   ]ui-frame
   s" Level" ui-frame[
     ui-spin to w-spin   1 4 w-spin ui-spin-range!   level w-spin ui-value!
     ['] spin-changed ui-onchange
     ui-row[
       ui-switch to w-hints   ['] hints-changed ui-onchange
       s" Lights" ui-label
     ]ui-row
   ]ui-frame
   3 ui-table to w-moves   fill-table   210 w-moves ui-width! ;

: build
   s" Royal Game of Ur" ui-window
     s" " ui-label   ui-last to w-status
     ui-split[
       ui-col[ 480 260 ['] on-mouse ui-canvas   ['] refresh ui-onresize ]ui-col
       ui-col[ panel ]ui-col
     ]ui-split
     ui-row[
       s" Roll" ['] human-roll ui-button
       s" Undo" ['] undo! ui-button
       s" New game" ['] new-game! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Change sides" ['] sides! ui-item
     s" Two players" ['] two! ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" View" ui-menu[
     s" Lights" ['] hints! ui-item
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
   ]ui-menu
   s" Help" ui-menu[
     s" Rules" ['] details ui-item
     s" History (Wikipedia)" ['] wikipedia ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value! ;

[defined] ur-no-run [if] [else]
ms-ticks ur-seed !
build
restart
ui-run
bye
[then]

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
\ the square with a dot where it goes (one colour for each move). A new piece enters from the start box of
\ your row (the pieces waiting stand there), a piece leaves by the out box
\ (beside it). Keys: n new, u undo, f sides, t two players, h the lights, 1 to
\ 4 the level, b another board, p the board upright or flat. The rules are in
\ README.md; the drawings (ur_art.fs) are redrawn after the board of the
\ British Museum.

ui

include ur.fs
include ur_play.fs
include ur_art.fs
include ../board_themes.fs
include ../ui_panel.fs

\ a phone held upright: the canvas that fits it (0: not a phone, a window)
0 value phone-w   0 value phone-h
[defined] web [if]
also web
JSWORD: ur-page-w { -- n }
  return window.innerWidth;
~
JSWORD: ur-page-h { -- n }
  return window.innerHeight;
~
previous
: phone-size ( -- )
   ur-page-w 700 >=  ur-page-w ur-page-h >= or if exit then
   ur-page-w 40 - to phone-w
   phone-w 404 260 */  ur-page-h 210 - min  240 max to phone-h
   -1 to tall ;
phone-size
[then]
\ native widgets (ports/android/iup/start.fs defines android?): the canvas takes
\ what the rest leaves
[defined] android? [if]  360 to phone-w  520 to phone-h  -1 to tall  [then]

40 value cell-w
0 value board-x   0 value board-y     \ the top left of the board on the canvas
$f08020 constant last-col

600 constant pause-ms
-1 value hints
0 value due                \ an auto step is waiting on a timer
0 value syncing
0 value w-status   0 value w-info   0 value w-dark   0 value w-roll
0 value w-opt-w    0 value w-opt-b  0 value w-opt-2
0 value w-spin     0 value w-hints  0 value w-moves
0 value w-tall     0 value w-mirror
create w-levels 4 cells allot
create w-sets 3 cells allot

( ---- The board on the canvas, the dice under it or beside it ---- )
: fill-ink ( a n rgb -- )   ui-ink ui-polygon ;
' fill-ink is art-poly
' board-disc is art-circle
: layout {: | cw ch :}
   ui-canvas-size to ch to cw
   tall if
      cw 48 * 260 /  ch 48 * 404 /  min 20 max to cell-w     \ 3 cells and the dice beside
      cw cell-w 3 * - 2/ to board-x
      ch cell-w 8 * - 2/ to board-y
   else
      cw 48 * 408 /  ch 48 * 260 /  min 20 max to cell-w     \ 8 cells, 3 rows and the dice
      cw cell-w 8 * - 2/ to board-x
      ch cell-w 3 * - 2/ to board-y
   then ;
: cell-centre ( col row -- x y )
   screen-cell  cell-w * board-y + cell-w 2/ +  swap cell-w * board-x + cell-w 2/ +  swap ;
: at-cell ( col row -- )   cell-centre cell-w art-at ;
: draw-boxes {: p :}   \ the pieces waiting and out, on the bare canvas
   start-col p own-row at-cell  p p 0 at@ -10 art-pile
   out-col p own-row at-cell  p p out-place at@ -10 art-pile ;
: draw-pieces {: p :}
   out-place 1 do
      p i at@ if p i place-col  p i place-row at-cell  p art-piece then
   loop ;

( ---- The lights and the dice ---- )
: draw-light {: col row :}
   col row target case
     1 of col row at-cell col row move-rank move-colour art-corners endof
     2 of col row at-cell col row move-rank move-colour art-spot endof
   endcase ;
: draw-lights
   hints 0= if exit then
   3 0 do 8 0 do i j draw-light loop loop ;
: draw-last
   last-to 0< last-to out-place = or if exit then
   last-side last-to place-col  last-side last-to place-row  at-cell
   last-col art-mark ;
: draw-cursor ( -- )   cursor? if kbd-col kbd-row at-cell art-cursor then ;
: ch-mid ( -- y )   board-y cell-w 4 * + ;       \ the middle of an upright board
: die-place {: i p :}   ( i p -- x y )   \ by the side p
   tall if
      p on-left? if board-x cell-w 2 3 */ - else board-x cell-w 3 * + cell-w 2 3 */ + then
      ch-mid cell-w 3 2 */ - i cell-w * +
   else
      board-x cell-w 2/ + i cell-w * +
      p on-top? if board-y cell-w 27 48 */ - else board-y cell-w 3 * + cell-w 35 48 */ + then
   then ;
: draw-die {: i :}
   i dice-owner die-place cell-w art-at
   hints to die-dot  dice-mask i rshift 1 and  i art-die ;
: draw-dice   dice# 0 do i draw-die loop ;
: on-dice? {: x y | hit :}   ( x y -- f )
   0 to hit
   dice# 0 do
     i dice-owner die-place y - abs cell-w 2/ <=  swap x - abs cell-w 2/ <= and if -1 to hit then
     i side die-place y - abs cell-w 2/ <=  swap x - abs cell-w 2/ <= and if -1 to hit then
   loop
   hit ;

: draw-board
   layout ui-erase board-backdrop
   ui-dark@ if $6c645c else 0 then to art-rim
   board-x board-y cell-w art-frame
   3 0 do
      8 0 do  j 1 =  i 4 < or  i 5 > or  if i j at-cell i j art-square then  loop
   loop
   1 draw-boxes  -1 draw-boxes
   1 draw-pieces  -1 draw-pieces  draw-last  draw-lights  draw-cursor  draw-dice ;
: draw-all   draw-board ;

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
   stuck? if s"  rolled " text+ die text-n s" : no move. Click to go on." text+ exit then
   computer-turn? if s"  plays..." text+ exit then
   die 0< if s"  to roll." text+ exit then
   s"  rolled " text+ die text-n
   s" , choose a piece." text+ ;
: info-line
   text0
   computer if s" You play " text+ computer negate side+ else s" Two players" text+ then
   s" , level " text+ level text-n
   s" , " text+ rules-name text+ s"  rules" text+
   die 0< dice-side 0<> and if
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
   4 0 do level i 1+ =  w-levels i cells + @  ui-value! loop
   rule-sets 0 do rules# i =  w-sets i cells + @  ui-value! loop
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
: human-roll
   stuck? if pass-turn exit then
   computer-turn? 0= if roll-it then ;
: click-at {: x y | sx sy col row :}
   kbd-off
   stuck? if pass-turn exit then
   x y on-dice? if human-roll exit then
   y board-y < x board-x < or if exit then
   x board-x - cell-w / to sx   y board-y - cell-w / to sy
   sx sy cell-at to row to col
   col 8 <  row 3 < and  if col row click-cell then ;
: on-mouse   ui-mouse-kind ui-down = if ui-mouse click-at then ;
: undo!   take-back ;
: sure? ( a n -- f )   \ true when no game is being played
   underway? if ui-ask else 2drop -1 then ;
: new-game!   s" Start a new game? This one is lost." sure? if restart then ;
: sides!   s" Change sides? This starts a new game." sure? if change-sides else refresh then ;
: two!
   computer if s" Go on with two players?" else s" Let the computer take a side?" then
   sure? if two-players else refresh then ;
: level! ( n -- )   to level  refresh ;
: hints!   hints 0= to hints  refresh ;
: spin-changed   syncing if exit then
   w-spin ui-value@ dup 1 5 within if level! else drop then ;
: level-1!   1 level! ;
: level-2!   2 level! ;
: level-3!   3 level! ;
: level-4!   4 level! ;
: set! ( k -- )   \ other rules: a new game
   dup rules# = syncing or if drop refresh exit then
   s" Other rules start a new game. Go on?" sure? if play-rules else drop refresh then ;
: next-set!   rules# 1+ rule-sets mod set! ;
: side! ( color -- )
   s" Change sides? This starts a new game." sure? if play-as else drop refresh then ;
: finkel!    finkel-rules set! ;
: masters!   masters-rules set! ;
: blitz!     blitz-rules set! ;
: hints-changed   syncing if exit then   w-hints ui-value@ 0<> to hints  refresh ;
: opt-on? ( w -- f )   syncing if drop 0 exit then  ui-value@ 0<> ;
: opt-white   w-opt-w opt-on? if computer -1 <> if 1 side! then then ;
: opt-black   w-opt-b opt-on? if computer 1 <> if -1 side! then then ;
: opt-two   w-opt-2 opt-on? if computer if two! then then ;
: other-board   next-style refresh ;
: turn-board   tall 0= to tall  syncing 0= if tall w-tall ui-value! then  refresh ;
: mirror-changed   syncing if exit then  w-mirror ui-value@ 0<> to mirrored  refresh ;
: flip-mirror   mirrored 0= to mirrored  mirrored w-mirror ui-value!  refresh ;
: tall-changed   syncing if exit then  w-tall ui-value@ 0<> to tall  refresh ;
: no-mouse ;
: title-line ( a n -- )   ui-label  ui-last ui-bold! ;
: draw-diagram   \ the board and the two ways, on the canvas of the rules
   ui-erase board-backdrop
   ui-canvas-size drop dup 8 -  8 /  32 min 16 max  1 diagram ;
: rules-window
   s" Ur: how to play" ui-window
     336 128 ['] no-mouse ui-canvas   ['] draw-diagram ui-onresize
     rules# masters-rules = if s" Masters rules" else
       rules# blitz-rules = if s" Blitz rules" else s" Finkel rules" then
     then title-line
     s" The way of a piece" title-line
     long-path? if
        s" 4 squares of your row, 7 of the middle, 2 of the" ui-label
        s" other row, 1 of the middle, 2 of yours. White (blue)" ui-label
        s" and black (red) cross twice." ui-label
     else
        s" 4 squares of your row, the 8 of the middle," ui-label
        s" then 2 of your row. White (blue) below, black" ui-label
        s" (red) above." ui-label
     then
     s" 1. Roll" title-line
     dice# 3 = if
        s" Three dice: count the marked tips on top, none" ui-label
        s" counts 4. 1 or 2: 37.5% each, 3 or 4: 12.5%." ui-label
        s" Move one piece, never onto one of your own." ui-label
     else
        s" Count the marked tips on top: 0 to 4. Move one" ui-label
        s" piece that far, never onto one of your own." ui-label
        s" 0, 4: 6.25%.  1, 3: 25%.  2: 37.5%." ui-label
     then
     s" 2. Capture" title-line
     long-path? if
        s" Land on an enemy: it goes back to the start." ui-label
        rules# blitz-rules = if s" Then roll again." ui-label then
     else
        s" Land on an enemy in the middle row: it goes" ui-label
        s" back to the start." ui-label
     then
     s" 3. Rosettes" title-line
     long-path? if s" Roll again. No rosette is safe." ui-label
     else s" Roll again. On the middle one, a piece is safe." ui-label then
     s" 4. The way out" title-line
     s" A piece leaves with the exact roll. The first" ui-label
     pieces# 5 = if s" with its 5 pieces out wins. No move possible:" ui-label
     else s" with its 7 pieces out wins. No move possible:" ui-label then
     s" the turn is lost." ui-label
     s" Play" ['] ui-quit ui-button
   draw-diagram
   ui-run ;
: to-rules   ui-this  rules-window  ui-close ;
: details
   s" The Royal Game of Ur" ui-window
     s" A game some 4500 years old" title-line
     s" Its board was found at Ur, in Iraq, by Leonard" ui-label
     s" Woolley in the 1920s. It is kept at the British" ui-label
     s" Museum." ui-label
     s" A race" title-line
     s" It is one of the oldest board games known. Each" ui-label
     s" side brings its pieces along the board: the dice" ui-label
     s" give the luck, your choices the rest." ui-label
     s" Lost rules, found again" title-line
     s" Irving Finkel, of the Museum, rebuilt them with" ui-label
     s" a Babylonian clay tablet, 2000 years younger" ui-label
     s" than the board. Masters and Blitz: in the menu" ui-label
     s" Game, Rule set." ui-label
     text0 s" Played now: " text+ rules-name text+ s"  rules." text+  text text#  ui-label
     s" How to play" ['] to-rules ui-button
   ui-run ;
: on-key
   ui-key case
     32 of kbd-play 0= if human-roll then endof
     ui-k-left of -1 0 cursor-move endof
     ui-k-right of 1 0 cursor-move endof
     ui-k-up of 0 -1 cursor-move endof
     ui-k-down of 0 1 cursor-move endof
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] h of hints! endof
     [char] b of other-board endof
     [char] g of next-set! endof
     [char] p of turn-board endof
     [char] m of flip-mirror endof
     [char] r of details endof
     dup [char] 1 [char] 5 within if dup [char] 0 - level! then
   endcase ;
: keys-help
r| KEYS
  arrows          a cursor on the board
  space           roll, or play the cursor's cell
  n new game      u undo
  f change sides  t two players
  h the lights    1 to 4 level
  b other board   p upright or flat
  g rules of play (Finkel, Masters, Blitz)
  m mirrored
  r the rules| ui-message ;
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
     phone-w if   \ the panel under the game, not beside it
       phone-w phone-h ['] on-mouse ui-canvas   ['] refresh ui-onresize
     else
       ui-split[
         ui-col[ 440 360 ['] on-mouse ui-canvas   ['] refresh ui-onresize ]ui-col
         ui-col[ panel-cross panel ]ui-col  ui-last panel-is
       ]ui-split
     then
     ui-row[
       s" Roll" ['] human-roll ui-button
       s" Undo" ['] undo! ui-button
       s" New game" ['] new-game! ui-button
       s" Board" ['] other-board ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
     phone-w if   ui-col[ panel-cross panel ]ui-col  ui-last panel-is   then
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Change sides" ['] sides! ui-item
     s" Two players" ['] two! ui-item
     s" Rule set" ui-menu[
       s" Finkel" ['] finkel! ui-check-item  w-sets !
       s" Masters" ['] masters! ui-check-item  w-sets cell+ !
       s" Blitz" ['] blitz! ui-check-item  w-sets 2 cells + !
     ]ui-menu
     s" Level" ui-menu[
       s" 1 (quick)" ['] level-1! ui-check-item  w-levels !
       s" 2" ['] level-2! ui-check-item  w-levels cell+ !
       s" 3" ['] level-3! ui-check-item  w-levels 2 cells + !
       s" 4 (slow)" ['] level-4! ui-check-item  w-levels 3 cells + !
     ]ui-menu
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" View" ui-menu[
     s" Lights" ['] hints! ui-item
     s" Other board" ['] other-board ui-item
     s" Upright board" ['] tall-changed ui-check-item to w-tall
     s" Mirror" ['] mirror-changed ui-check-item to w-mirror
     s" Side panel" ['] side-panel! ui-check-item to panel-tick
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
   ]ui-menu
   s" Help" ui-menu[
     s" Rules" ['] details ui-item
     s" Keys" ['] keys-help ui-item
     s" History (Wikipedia)" ['] wikipedia ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!
   tall 0<> w-tall ui-value!   mirrored 0<> w-mirror ui-value!
   ticks   s" ur" prefs-app  panel-load ;

[defined] ur-no-run [if] [else]
ms-ticks ur-seed !
build
restart
ui-run
bye
[then]

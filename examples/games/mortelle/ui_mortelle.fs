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

\ Mortelle in a native window (the ui words: IUP on Linux and Windows, Haiku,
\ the browser), against the computer: the engine of mortelle.fs, the game of
\ mortelle_play.fs.
\   lugforth examples/games/mortelle/ui_mortelle.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click one of your pieces: the cells it can go to light up (a dot: a step, a red
\ ring: a piece taken, an orange ring: a Structure destroyed). A Mason beside its
\ Monarch can build: the Build button, the key b or a second click on the Mason
\ light the cells where it can build (a square). At the right: the Structures of
\ each side, who plays, the level, and the list of the moves. Keys: n new, u undo,
\ f sides, t two players, b build, h the lights, 1 to 6 the level. The board
\ follows the size of the window. The rules are in README.md.

ui

include mortelle.fs
include mortelle_play.fs
include ../board_themes.fs
include ../ui_panel.fs

40 value cell-w       \ the distance between two neighbors, in pixels
0 value board-x   0 value board-y   \ the middle of the board on the canvas
0 value felt   0 value felt2   0 value frame-col   0 value last-col   0 value light-col
0 value take-col   0 value destroy-col   0 value brick-col   0 value mortar-col   0 value sel-col
0 value red-col   0 value red-dark   0 value red-light
0 value blue-col  0 value blue-dark  0 value blue-light
0 value mono      \ black and white with outlines, or colors (View menu)
: apply-style ( -- )
   mono if
      $b4b4b4 to felt  $9c9c9c to felt2  $000000 to frame-col
      $000000 to last-col  $000000 to light-col  $000000 to take-col  $000000 to destroy-col
      $d8d8d8 to brick-col  $000000 to mortar-col  $000000 to sel-col
      $f8f8f8 to red-col  $000000 to red-dark  $808080 to red-light
      $000000 to blue-col  $f8f8f8 to blue-dark  $808080 to blue-light
   else
      $2a3a4a to felt  $243342 to felt2  $141c26 to frame-col
      $e8e04a to last-col  $d8f0d8 to light-col  $ff6050 to take-col  $ffa030 to destroy-col
      $c08848 to brick-col  $805830 to mortar-col  $ffffff to sel-col
      $d03a2c to red-col  $8c2014 to red-dark  $f8b0a0 to red-light
      $2e68c8 to blue-col  $184090 to blue-dark  $a8c8ff to blue-light
   then ;
apply-style

0 value w-status   0 value w-info   0 value w-dark
0 value thinking
-1 value hints         \ the lights of the cells that can be reached
0 value w-red   0 value w-blue   0 value w-bar         \ the Structures
0 value w-opt-r   0 value w-opt-b   0 value w-opt-2    \ the radio buttons
0 value w-spin    0 value w-hints   0 value w-moves    \ the level, the lights, the table
0 value w-build                                        \ the Build button
0 value syncing        \ true while the widgets are set from the game: no action then
0 value shown          \ the moves the table shows
36 constant rows       \ rows of the table: two moves each
\ the ticked lines of the menus: see ticked?
11 constant #ticks
create w-ticks #ticks cells allot   w-ticks #ticks cells 0 fill
: tick-at ( i -- a )   cells w-ticks + @ ;
: tick-at! ( a i -- )   cells w-ticks + ! ;

( ---- Cells on the canvas ---- )
: layout {: | cw ch :}   \ the largest board in the canvas, at its middle
   ui-canvas-size to ch to cw
   cw 2/ to board-x   ch 2/ to board-y
   cw ch min 9 / 18 max to cell-w ;
: center ( n -- x y )   \ the middle of a cell, in pixels
   dup cell-col@ cell-w * board-x +  swap cell-row@ cell-w * board-y + ;
' center is cell-xy
: center16 ( n -- x y )   center 16 * swap 16 * swap ;

( ---- Drawing in units of 1/18 of a cell, from the middle of a cell ---- )
0 value ux   0 value uy   0 value o-col   0 value s-main
: unit ( n -- px )   cell-w * 18 / ;
: ubox ( dx dy w h rgb -- )   \ a box, in units from the middle ux uy
   {: dx dy bw bh rgb :}
   ux dx unit +  uy dy unit +   bw unit 1 max  bh unit 1 max  rgb board-rect ;
: udisc ( dx dy r rgb -- )   \ a disc, in units
   {: dx dy r rgb :}
   ux 16 * dx cell-w * 16 * 18 / +   uy 16 * dy cell-w * 16 * 18 / +   r cell-w * 16 * 18 /   rgb board-disc ;

: draw-monarch {: main dark light :}   \ a crown
   -5 1 11 4 main ubox   -5 -4 2 5 main ubox   -1 -5 3 6 main ubox   4 -4 2 5 main ubox
   -5 5 11 1 dark ubox
   0 2 1 1 light ubox   -5 -4 2 1 light ubox   0 -5 1 1 light ubox   4 -4 2 1 light ubox ;
: draw-monster {: main dark light :}   \ a round head with horns
   0 1 5 main udisc   -5 -5 2 3 main ubox   4 -5 2 3 main ubox
   -3 -1 2 2 light ubox   2 -1 2 2 light ubox
   -2 3 5 1 dark ubox ;
: draw-mason {: main dark light :}   \ a builder: a hard hat over a body with a trowel
   0 -1 5 main udisc   -6 1 13 2 main ubox   -4 3 9 3 main ubox
   -2 -3 2 2 light ubox
   -6 1 13 1 dark ubox   0 3 1 3 dark ubox   5 3 1 6 dark ubox   4 3 3 1 dark ubox ;
: draw-minister {: main dark light :}   \ a pointed hat on a robe
   6 0 do  i negate -5 i + i 2* 1+ 1 main ubox  loop
   -3 1 7 4 main ubox
   -3 5 7 1 dark ubox
   0 -3 1 1 light ubox ;
: draw-structure ( p -- )   \ a wall of bricks, in the frame of its builder's color
   mono if
      0> if red-col red-dark else blue-col blue-dark then to o-col to s-main
      -7 -7 15 15 o-col ubox   -6 -6 13 13 s-main ubox
      -6 -2 13 1 o-col ubox   -6 2 13 1 o-col ubox   -6 4 13 1 o-col ubox
      0 -6 1 4 o-col ubox   -3 -2 1 4 o-col ubox   3 2 1 4 o-col ubox   0 4 1 3 o-col ubox
      exit
   then
   0> if red-col else blue-col then >r
   -7 -7 15 15 r> ubox   -6 -6 13 13 brick-col ubox
   -6 -2 13 1 mortar-col ubox   -6 2 13 1 mortar-col ubox   -6 4 13 1 mortar-col ubox
   0 -6 1 4 mortar-col ubox   -3 -2 1 4 mortar-col ubox   3 2 1 4 mortar-col ubox   0 4 1 3 mortar-col ubox ;
: shades ( v -- main dark light )
   0> if red-col red-dark red-light else blue-col blue-dark blue-light then ;
: draw-body {: v main dark light :}
   main dark light
   v abs case
     1 of draw-monarch endof
     2 of draw-monster endof
     3 of draw-mason endof
     4 of draw-minister endof
     >r 2drop drop r>
   endcase ;
: opx ( -- n )   cell-w 36 / 1 max ;
: outlined {: dx dy v | sx sy :}   \ the body once, shifted, all in the dark color of the side
   ux to sx   uy to sy
   sx dx + to ux   sy dy + to uy
   v o-col dup dup draw-body
   sx to ux   sy to uy ;
: draw-piece {: v px py :}   \ px py in pixels
   px to ux   py to uy
   v abs 5 = if v draw-structure exit then
   mono if   \ an outline: the body around, in one color
      v shades drop to o-col drop
      opx 0 v outlined   opx negate 0 v outlined   0 opx v outlined   0 opx negate v outlined
   then
   v v shades draw-body ;

( ---- The board ---- )
: cell-color ( n -- rgb )   dup cell-col@ swap cell-row@ + 1 and if felt2 else felt then ;
: draw-cell {: n | px py :}
   n center to py to px
   px cell-w 2/ -  py cell-w 2/ -  cell-w 1- dup  n cell-color board-rect ;
: lit-kind ( n -- k )
   hints computer-turn? 0= and thinking 0= and outcome 0= and
   if target-kind else drop 0 then ;
: ring16 {: x y r rgb n :}   \ a ring of that color, on the cell n; x y r in sixteenths
   x y r rgb board-disc   x y r 4 * 5 / n cell-color board-disc ;
: draw-mark {: n | px py x y u :}   \ what stands on the cell, and the marks
   n center to py to px   px 16 * to x   py 16 * to y   cell-w 16 * 18 / to u   \ u: one unit
   n selected = if x y u 10 * sel-col n ring16 then
   n square@ ?dup if px py draw-piece then
   n last-cell? if px 8 unit - py 8 unit - 3 unit dup last-col board-rect then
   n last-from = if x y u 3 * last-col board-disc then
   n lit-kind case
     1 of x y u 3 * light-col board-disc endof
     2 of x y u 8 * take-col n ring16 endof
     3 of x y u 8 * destroy-col n ring16
          mono if x y u 2 * destroy-col board-disc then endof
     4 of px 6 unit - py 6 unit - 13 unit dup light-col board-rect
          px 5 unit - py 5 unit - 11 unit dup n cell-color board-rect endof
     drop 0
   endcase ;
: draw-board ( -- )
   board-x cell-w 9 * 2/ - 1-  board-y cell-w 9 * 2/ - 1-  cell-w 9 * 2 +  dup  frame-col board-rect
   cells# 0 do i draw-cell loop
   cells# 0 do i draw-mark loop ;

( ---- What the labels say ---- )
create text 80 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   80 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: text-n ( n -- )   s>d <# #s #> text+ ;
: show ( w -- )   >r text text# r> ui-text! ;
: color+ ( color -- )   0> mono if if s" White" else s" Black" then text+ exit then
   if s" Red" else s" Blue" then text+ ;
: status-line ( -- )   \ who plays, or the end of the game
   text0
   outcome case
     1 of 1 color+ s"  wins, " text+ 1 structs@ text-n s"  Structures to " text+ -1 structs@ text-n endof
     2 of -1 color+ s"  wins, " text+ -1 structs@ text-n s"  Structures to " text+ 1 structs@ text-n endof
     3 of s" A draw, " text+ 1 structs@ text-n s"  Structures each." text+ endof
     drop
     passed if passed color+ s"  passed. " text+ then
     thinking if s" The computer thinks..." text+
     else side color+ s"  to play." text+ then
     0
   endcase ;
: ticked? ( i -- f )   \ 0-2 play as, 3 lights, 4-9 level 1-6
   dup 3 < if
     case 0 of computer -1 = endof   1 of computer 1 = endof   2 of computer 0= endof  drop 0 0 endcase exit
   then
   dup 3 = if drop hints 0<> exit then
   dup 10 = if drop mono 0<> exit then
   3 - level = ;
: ticks ( -- )   \ the menu and the widgets follow the game; they do not act meanwhile
   -1 to syncing
   #ticks 0 do i ticked? i tick-at ui-value! loop
   computer -1 = if -1 w-opt-r ui-value! then
   computer 1 = if -1 w-opt-b ui-value! then
   computer 0= if -1 w-opt-2 ui-value! then
   level w-spin ui-value!   hints 0<> w-hints ui-value!
   0 to syncing ;
: score ( -- )   \ the share of red in the bar
   text0 1 color+ s"   " text+ 1 structs@ text-n  w-red show
   text0 -1 color+ s"   " text+ -1 structs@ text-n  w-blue show
   1 structs@ dup -1 structs@ +  ?dup if 100 swap */ else drop 50 then  w-bar ui-value! ;
: moves-table ( -- )   \ two moves a row: only what changed is written
   hp shown <> 0= if exit then
   shown hp max rows 2* min 0 ?do
     i hp < if i ply>s else s" " then
     i 2/ 1+  i 1 and 2 +  w-moves ui-table-cell!
   loop
   hp to shown
   hp 0> if hp 1- 2/ 1+ rows min w-moves ui-value! then ;
: status ( -- )
   status-line w-status show
   text0
   building if s" Building: click a lit square. " text+ then
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  level text-n
   s" . Structures: Red " text+ 1 structs@ text-n  s" , Blue " text+ -1 structs@ text-n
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
: ui-moved ( kind -- )   \ a move was made
   drop  outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     ui-mouse  cell-w 2/ 1+  nearest-cell click
   then ;
: level! ( n -- )   dup to level  status ;
: lvl: ( n "name" -- )   create ,  does> @ level! ;
1 lvl: level-1   2 lvl: level-2   3 lvl: level-3
4 lvl: level-4   5 lvl: level-5   6 lvl: level-6
: hints! ( -- )   hints 0= to hints  refresh ;
: mono! ( -- )   mono 0= to mono  apply-style  refresh ;
: build! ( -- )   thinking 0= if toggle-build then ;
: spin-changed ( -- )   syncing if exit then
   w-spin ui-value@ dup 1 7 within if level! else drop then ;
: hints-changed ( -- )   syncing if exit then
   w-hints ui-value@ 0<> to hints  refresh ;
: play-red 1 play-as ;   : play-blue -1 play-as ;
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
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] h of hints! endof
     [char] b of build! endof
     dup [char] 1 [char] 7 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
r| Mortelle.

Click one of your pieces, then a lit cell.
A Mason next to its own Monarch can build
a Structure (Build, or the key b). A
Monster destroys Structures and takes
pieces. When a Monarch falls, the side with
more Structures wins.| ui-message ;
: details ( -- )
r| MORTELLE
  Two sides of nine pieces on a diamond of
  41 cells. Red begins, at the bottom. The
  rules are the ones of alephnetarchive.org
  /mortelle ("Mortelle (1958), Hecate
  Software, Doorway OS 2.0": abandonware, a
  fiction; see NOTICE).

PIECES
  Monarch: one step in any direction;
    it takes nothing.
  Monster: one step diagonally; takes a
    piece or destroys a Structure (any)
    by going onto it.
  Mason: one step diagonally, or takes a
    piece that way; or builds a Structure
    on a free cell next to it, when its
    own Monarch is in one of its 8
    neighbors.
  Minister: one or two cells in a straight
    line (8 directions), jumping over
    anything; takes a piece it lands on,
    never lands on a Structure.

END OF THE GAME
  A Monarch taken ends the game: more
  Structures wins (equal: the side that
  took the Monarch). Taking it while behind
  loses! The game also ends after 200
  plies or when nobody can move (equal:
  a draw).

KEYS
  n new game      u undo
  f change sides  t two players
  b build         h the lights   1-6 level| ui-message ;
: website ( -- )   s" https://luginf.github.io/lugforth/" ui-browse ;
: original ( -- )   s" https://alephnetarchive.org/mortelle" ui-browse ;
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
   s" Structures" ui-frame[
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
       s" a step, a red ring a piece" ui-label
       s" taken, an orange one a" ui-label
       s" Structure destroyed, a" ui-label
       s" square a building (Build)." ui-label
       s" Keys: n u f t h b, 1 to 6" ui-label
     ]ui-tab
   ]ui-tabs   270 ui-last ui-width! ;

: build ( -- )
   s" Mortelle" ui-window
     s" " ui-label   ui-last to w-status
     ui-split[
       ui-col[ 440 dup ['] on-mouse ui-canvas   ['] refresh ui-onresize ]ui-col
       ui-col[ panel-cross panel ]ui-col  ui-last panel-is
     ]ui-split
     ui-row[
       s" New game" ['] new-game! ui-button
       s" Undo" ['] undo! ui-button
       s" Change sides" ['] sides! ui-button
       s" Build" ['] build! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Build" ['] build! ui-item
     s" Play as" ui-menu[
       s" Red" ['] play-red ui-check-item 0 tick-at!
       s" Blue" ['] play-blue ui-check-item 1 tick-at!
       s" Two players" ['] two! ui-check-item 2 tick-at!
     ]ui-menu
     s" Level" ui-menu[
       s" 1 (quick)" ['] level-1 ui-check-item 4 tick-at!
       s" 2" ['] level-2 ui-check-item 5 tick-at!
       s" 3" ['] level-3 ui-check-item 6 tick-at!
       s" 4" ['] level-4 ui-check-item 7 tick-at!
       s" 5" ['] level-5 ui-check-item 8 tick-at!
       s" 6 (slow)" ['] level-6 ui-check-item 9 tick-at!
     ]ui-menu
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" View" ui-menu[
     s" Show the moves" ['] hints! ui-check-item 3 tick-at!
     s" Black and white" ['] mono! ui-check-item 10 tick-at!
     s" Side panel" ['] side-panel! ui-check-item to panel-tick
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Details" ['] details ui-item
     s" Website" ['] website ui-item
     s" Original Mortelle page" ['] original ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!
   s" mortelle" prefs-app  panel-load ;

[defined] mortelle-no-run [if] [else]
ms-ticks mortelle-seed !
build
restart
ui-run
bye
[then]

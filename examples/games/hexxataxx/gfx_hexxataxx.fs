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

\ Ataxx and Hexxagon (hexxataxx) with SDL2, against the computer: the engine of
\ hexxataxx.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/hexxataxx/gfx_hexxataxx.fs
\ Click one of your pieces (the cells it can reach light up: a dot for a clone,
\ a ring for a jump), then the cell to go to. The pieces turned are tinted for
\ a moment; a side that cannot move passes.
\   n  a new game        u  take back your move     f  change sides
\   1 to 6  the level    t  two players, or against the computer again
\   b  the other board: squares (Ataxx) or hexagons (Hexxagon)
\   h  show or hide the lights of the cells you can reach
\   o  the options (arrows, space or enter, esc)    p  the panel below or beside
\   esc  quit
\ The panel has NEW, UNDO and OPTIONS (board_menu.fs).

include hexxataxx.fs
include hexxataxx_play.fs
gfx
include ../board_menu.fs

330 212 212 150 bm-layout   \ flat window, where its panel starts, and its height when below
101 constant board-cx   106 constant board-cy      \ the middle of the board
$2f4a8a constant felt   $27427a constant felt2   $141a3a constant hole-col
$e8e04a constant last-col   $d09040 constant turned-col
$e04838 constant red-col   $3c7cd8 constant blue-col

-1 value dirty         \ something to draw again
0 value thinking       \ the computer is about to think: the screen says so first
-1 value hints         \ the lights of the cells that can be reached
0 value hex-board      \ -1 when the board is the hexagon

( ---- Text: a font of 3x5 pixels, the capitals, digits and a few signs ---- )
create font35 0 , 9346 , 0 , 0 , 0 , 0 , 0 , 0 , 5265 , 17556 , 0 , 0 ,
  0 , 448 , 2 , 4772 , 31599 , 11415 , 29671 , 29391 , 23497 , 31183 ,
  31215 , 29266 , 31727 , 31695 , 1040 , 0 , 0 , 0 , 0 , 29378 , 0 , 31725 ,
  27566 , 31015 , 27502 , 31143 , 31140 , 31087 , 23533 , 29847 , 4719 ,
  23469 , 18727 , 24557 , 27501 , 31599 , 31716 , 31609 , 31661 , 31183 ,
  29842 , 23407 , 23402 , 23549 , 23213 , 23186 , 29351 ,
: glyph ( c -- bits )
   dup [char] a [char] z 1+ within if 32 - then
   dup 32 91 within if 32 - cells font35 + @ else drop 0 then ;
0 value tx   0 value ty   2 value tscale
: glyph-at {: bits x y :}
   5 0 do 3 0 do
     bits 14 j 3 * - i - rshift 1 and if
       x i tscale * +  y j tscale * +  tscale tscale box
     then
   loop loop ;
: say ( a n x y -- )   to ty to tx
   0 ?do dup i + c@ glyph tx ty glyph-at  tscale 4 * +to tx loop drop ;
0 value text-y
: pline ( a n -- )   panel-x text-y say  tscale 6 * 2 + +to text-y ;
: gap ( -- )   tscale 4 * +to text-y ;

( ---- Cells on the screen: the middle of a cell, and the cell under a point ---- )
24 constant sq-size
: square-center ( n -- x y )
   dup cell-col@ 3 - sq-size * board-cx +   swap cell-row@ 3 - sq-size * board-cy + ;
: hex-center ( n -- x y )   \ pointy hexagons 21 wide, rows 18 apart
   dup cell-col@ 2* over cell-row@ + 21 * 2/ board-cx +   swap cell-row@ 18 * board-cy + ;
: gfx-center ( n -- x y )   hexagon? if hex-center else square-center then ;
' gfx-center is cell-xy
: cell-at ( x y -- n )   hexagon? if 10 else 12 then nearest-cell ;

( ---- The board ---- )
: hex-fill ( cx cy r hw -- )   \ a hexagon with a pointy top: rows of one pixel
   {: cx cy r hw | half :}
   r 2/ to half
   r negate r 1+ swap do
      i abs half <= if hw else hw  r i abs -  *  half / then
      dup cx swap - cy i + rot 2* 1+ 1 box
   loop ;
create hex-tones $2f4a8a , $27427a , $3a5a9a ,
: draw-cell ( n -- )
   dup square@ wall = if
      hexagon? if hole-col color gfx-center 11 9 hex-fill else drop then exit
   then
   hexagon? if
      dup cell-col@ over cell-row@ - 3 mod abs cells hex-tones + @ color  gfx-center 11 9 hex-fill
   else
      dup dup cell-col@ swap cell-row@ + 1 and if felt2 else felt then color
      gfx-center swap sq-size 2/ - swap sq-size 2/ - sq-size 1- sq-size 1- box
   then ;
: draw-piece {: p x y | r :}
   hexagon? if 8 else 9 then to r
   p 0> if red-col else blue-col then color  x y r disc
   p 0> if $ffb0a0 else $a8c8ff then color  x y r circle ;
: lit-kind ( n -- 0|1|2 )   \ the cell the chosen piece can reach, when the lights are on
   hints computer-turn? 0= and outcome 0= and if target-kind else drop 0 then ;
: draw-mark ( n -- )   \ what stands on the cell, and the marks
   dup square@ wall = if drop exit then
   dup square@ ?dup if over gfx-center draw-piece then
   dup selected = if $ffffff color  dup gfx-center hexagon? if 11 else 12 then circle then
   dup last-cell? if last-col color  gfx-center swap 2 - swap 2 - 4 4 box exit then
   dup turned? if turned-col color  gfx-center swap 2 - swap 2 - 4 4 box exit then
   dup last-from = if last-col color  gfx-center 4 circle exit then
   dup lit-kind case
      1 of $c8f0c8 color  gfx-center 3 disc endof
      2 of $c8f0c8 color  gfx-center 5 circle endof
      drop 0
   endcase ;

( ---- The panel ---- )
: .color ( color -- )   0> if s" RED" else s" BLUE" then ;
create level-text 8 allot
: .status ( -- )
   outcome case
     1 of s" RED" pline s" WINS" pline endof
     2 of s" BLUE" pline s" WINS" pline endof
     3 of s" A DRAW" pline endof
     drop
     thinking if s" THINKING" pline else side .color pline s" TO PLAY" pline then
     0
   endcase ;
create count-text 16 allot   0 value count#
: ct+ ( a n -- )   dup >r  count-text count# + swap move  r> count# + to count# ;
: ct-n ( n -- )   s>d <# #s #> ct+ ;
: counts ( -- )   \ the pieces of each side, on one line
   0 to count#  s" RED " ct+ 1 discs ct-n  s"  BLU " ct+ -1 discs ct-n
   count-text count# pline ;
: draw-panel ( -- )
   $303040 bm-background
   white color  12 bm-text-y to text-y
   hexagon? if s" HEXXAGON" else s" ATAXX" then pline
   computer if s" YOU:" pline computer negate .color pline else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  gap
   $f0e070 color .status
   white color counts
   passed if gap $ff9080 color passed .color pline s" PASSES" pline then
   bm-buttons ;
: draw-all ( -- )
   $202028 color cls
   cells# 0 do i draw-cell loop
   cells# 0 do i draw-mark loop
   draw-panel bm-draw flip  0 to dirty ;

( ---- Sounds ---- )
: end-sound ( -- )
   outcome 3 = if s" t120 o4 l8 e d c4" play exit then
   outcome 1 = computer -1 = and  outcome 2 = computer 1 = and or if s" t150 o4 l8 c e g >c4" play exit then   \ you won
   outcome 1 = outcome 2 = or computer 0= and if s" t150 o4 l8 c e g >c4" play exit then
   s" t90 o3 l4 g e c2" play ;
: gfx-moved ( count -- )   \ a clone is higher than a jump, each piece turned lasts a little more
   3 wave  last-m clone? if 320 else 220 then  swap 20 * 60 + 400 min drum-hit
   outcome if end-sound then ;
' gfx-moved is moved
: gfx-changed ( -- )   -1 to dirty ;
' gfx-changed is changed
: think-now ( -- )   computer-plays  0 to thinking  -1 to dirty ;
: other-board ( -- )
   hex-board 0= to hex-board
   hex-board if use-hexxagon else use-ataxx then
   restart ;


( ---- What board_menu.fs asks ---- )
' say is bm-say
: game-computer? ( -- f )   computer 0<> ;
' game-computer? is bm-computer?
' two-players is bm-players
' change-sides is bm-sides
' restart is bm-new
' take-back is bm-undo
: game-level@ ( -- n )   level ;
: game-level! ( n -- )   to level ;
' game-level@ is bm-level@   ' game-level! is bm-level!
6 to bm-levels
: game-under-way? ( -- f )   last-m 0< 0= outcome 0= and ;
' game-under-way? is bm-under-way?
: game-redraw ( -- )   -1 to dirty ;
' game-redraw is bm-redraw
: open-window ( -- )   bm-zoom to zoom  w h screen  s" Hexxataxx" title  -1 to dirty ;
' open-window is bm-open-window
defer next-board
: game-extra-label ( i -- a n )
   0= if
   s" LIGHTS: " hints if s" ON" else s" OFF" then bm-join
   else bm-asking 4 = if s" SURE?" exit then
      s" BOARD: " hexagon? if s" HEXXAGON" else s" ATAXX" then bm-join then ;
' game-extra-label is bm-extra-label
: game-extra ( i -- )   0= if hints 0= to hints else 4 bm-item-ask then ;
' game-extra is bm-extra
2 to bm-extras

' other-board is next-board
' other-board is bm-own-end

( ---- Keys and the mouse ---- )
: handle-keys ( -- )
   [char] h just if hints 0= to hints -1 to dirty then
   bm-keys
   [char] b just if 4 bm-ask drop then
   LEFT-BUTTON just if bm-button-click 0= if mouse-x mouse-y cell-at click then then ;

: step ( -- )
   events
   bm-open if bm-menu-keys  dirty if draw-all else 20 delay then exit then
   key-esc just if quit! then
   handle-keys
   thinking if think-now exit then   \ the screen says THINKING meanwhile
   computer-turn? if -1 to thinking -1 to dirty then
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] hexxataxx-no-run [if] [else]
ms-ticks hexxataxx-seed !
restart
open-window
run
script-bye
[then]

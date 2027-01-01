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

\ Reversi (Othello) with SDL2, against the computer: the engine of reversi.fs,
\ sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/reversi/gfx_reversi.fs
\ Click a square where you can play (the dots show them). The discs turned
\ are tinted for a moment; a side that cannot move passes.
\   n  a new game        u  take back your move     f  change sides
\   1 to 8  the level    t  two players, or against the computer again
\   h  show or hide the dots of the legal moves
\   o  the options (arrows, space or enter, esc)    p  the panel below or beside
\   esc  quit
\ The panel has NEW, UNDO and OPTIONS (board_menu.fs).

include reversi.fs
include reversi_play.fs
gfx
include ../board_menu.fs

24 constant sq-size
10 constant board-x   10 constant board-y
330 212 212 150 bm-layout   \ flat window, where its panel starts, and its height when below
$2f8a4d constant felt   $277a42 constant felt2   $144a28 constant line-col
$e8e04a constant last-col   $c05030 constant turned-col

-1 value dirty         \ something to draw again
0 value thinking       \ the computer is about to think: the screen says so first
-1 value hints         \ the dots of the legal moves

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

( ---- The board ---- )
: corner ( n -- x y )   sq-size n>screen  board-y + swap board-x + swap ;
: draw-square ( n -- )
   dup 8 /mod + 1 and if felt2 else felt then color
   corner sq-size sq-size box ;
: draw-disc {: p x y | cx cy :}
   x sq-size 2/ + to cx  y sq-size 2/ + to cy
   p 0> if $1c1c1c else $f4f0e6 then color  cx cy 10 disc
   p 0> if $606060 else $a0a0a0 then color  cx cy 10 circle ;
: draw-mark ( n -- )   \ what stands on the square, and the marks
   dup square@ ?dup if over corner draw-disc then
   dup last-square? if last-col color  corner swap 3 + swap 3 + 4 4 box exit then
   dup turned? if turned-col color  corner swap 3 + swap 3 + 3 3 box exit then
   hints computer-turn? 0= and outcome 0= and over legal? and if
     $c8e8c8 color  corner swap sq-size 2/ + swap sq-size 2/ + 2 disc
   else drop then ;
: draw-grid ( -- )
   line-col color
   9 0 do
     board-x i sq-size * + board-y 1 sq-size 8 * 1+ box
     board-x board-y i sq-size * + sq-size 8 * 1+ 1 box
   loop ;
: draw-labels ( -- )
   1 to tscale  $c0c0c0 color
   8 0 do
     s" A" drop c@ i + pad c!  pad 1 board-x i sq-size * + 10 + 1 say
     [char] 1 i + pad c!  pad 1 1 board-y i sq-size * + 10 + 1 - 3 - say
   loop
   2 to tscale ;

( ---- The panel ---- )
: .color ( color -- )   0> if s" BLACK" else s" WHITE" then ;
create level-text 8 allot
: .status ( -- )
   outcome case
     1 of s" BLACK" pline s" WINS" pline endof
     2 of s" WHITE" pline s" WINS" pline endof
     3 of s" A DRAW" pline endof
     drop
     thinking if s" THINKING" pline else side .color pline s" TO PLAY" pline then
     0
   endcase ;
create count-text 16 allot   0 value count#
: ct+ ( a n -- )   dup >r  count-text count# + swap move  r> count# + to count# ;
: ct-n ( n -- )   s>d <# #s #> ct+ ;
: counts ( -- )   \ the discs of each side, on one line
   0 to count#  s" BLK " ct+ 1 discs ct-n  s"  WHT " ct+ -1 discs ct-n
   count-text count# pline ;
: draw-panel ( -- )
   $303040 bm-background
   white color  12 bm-text-y to text-y
   computer if s" YOU:" pline computer negate .color pline else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  gap
   $f0e070 color .status
   white color counts
   passed if gap $ff9080 color passed .color pline s" PASSES" pline then
   bm-buttons ;
: draw-all ( -- )
   $202028 color cls
   64 0 do i draw-square loop
   draw-grid
   64 0 do i draw-mark loop
   draw-labels draw-panel bm-draw flip  0 to dirty ;

( ---- Sounds ---- )
: end-sound ( -- )
   outcome 3 = if s" t120 o4 l8 e d c4" play exit then
   outcome 1 = computer -1 = and  outcome 2 = computer 1 = and or if s" t150 o4 l8 c e g >c4" play exit then   \ you won
   outcome 1 = outcome 2 = or computer 0= and if s" t150 o4 l8 c e g >c4" play exit then
   s" t90 o3 l4 g e c2" play ;
: gfx-moved ( count -- )
   3 wave 260 swap 20 * 60 + 400 min drum-hit
   outcome if end-sound then ;
' gfx-moved is moved
: gfx-changed ( -- )   -1 to dirty ;
' gfx-changed is changed
: think-now ( -- )   computer-plays  0 to thinking  -1 to dirty ;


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
8 to bm-levels
: game-under-way? ( -- f )   last-n 0< 0= outcome 0= and ;
' game-under-way? is bm-under-way?
: game-redraw ( -- )   -1 to dirty ;
' game-redraw is bm-redraw
: open-window ( -- )   bm-zoom to zoom  w h screen  s" Reversi" title  -1 to dirty ;
' open-window is bm-open-window
: game-extra-label ( i -- a n )   drop
   s" LIGHTS: " hints if s" ON" else s" OFF" then bm-join ;
' game-extra-label is bm-extra-label
: game-extra ( i -- )   drop hints 0= to hints ;
' game-extra is bm-extra
1 to bm-extras

( ---- Keys and the mouse ---- )
: handle-keys ( -- )
   [char] h just if hints 0= to hints -1 to dirty then
   bm-keys
   LEFT-BUTTON just if bm-button-click 0= if mouse-x board-x - mouse-y board-y - sq-size screen> click then then ;

: step ( -- )
   events
   bm-open if bm-menu-keys  dirty if draw-all else 20 delay then exit then
   key-esc just if quit! then
   handle-keys
   thinking if think-now exit then   \ the screen says THINKING meanwhile
   computer-turn? if -1 to thinking -1 to dirty then
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] reversi-no-run [if] [else]
ms-ticks reversi-seed !
restart
open-window
run
script-bye
[then]

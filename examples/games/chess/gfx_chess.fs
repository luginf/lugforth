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

\ Chess with SDL2, against the computer: the engine of chess.fs, the
\ pictures of chess_art.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/chess/gfx_chess.fs
\ Click a piece, then the square where it goes (the dots show them). A pawn
\ that reaches the last rank becomes a queen, or the piece chosen before
\ with q r b k (k for a knight).
\   n  a new game        u  take back your move     f  change sides
\   1 to 6  the level    t  two players, or against the computer again
\   w  the board "wobbly" (an illusion: it seems to ripple)
\   o  the options (arrows, space or enter, esc)    p  the panel below or beside
\   esc  quit
\ The panel has NEW, UNDO and OPTIONS (board_menu.fs).

include chess.fs
include chess_art.fs
include chess_play.fs
gfx
include ../board_menu.fs

24 constant sq-size              \ a square: a piece of 12 pixels, twice as large
12 constant board-x   12 constant board-y
330 216 222 150 bm-layout   \ flat window, where its panel starts, and its height when below
$f0d9b5 constant light   $b58863 constant dark
$f6f669 constant chosen  $cdd26a constant last-light   $aaa23a constant last-dark

-1 value dirty         \ something to draw again
0 value wobbly         \ the board of wood with crosses, which seems to ripple
0 value thinking       \ the computer is about to think: the screen says so first

( ---- Text: the font of 3x5 of chess_art.fs ---- )
0 value tx   0 value ty   2 value tscale
: glyph-at {: bits x y :}   \ one character, its top left at x y
   5 0 do 3 0 do
     bits 14 j 3 * - i - rshift 1 and if
       x i tscale * +  y j tscale * +  tscale tscale box
     then
   loop loop ;
: say ( a n x y -- )   to ty to tx
   0 ?do dup i + c@ glyph tx ty glyph-at  tscale 4 * +to tx loop drop ;
0 value text-y
: pline ( a n -- )   \ the next line of the panel
   panel-x text-y say  tscale 6 * 2 + +to text-y ;
: gap ( -- )   tscale 4 * +to text-y ;

( ---- The board ---- )
: corner ( file rank -- x y )   \ the top left of a square on the screen
   sq-size >screen  board-y + swap board-x + swap ;
: sq-corner ( sq -- x y )   dup sq-file swap sq-rank corner ;
: last? ( sq -- f )
   last-move 0= if drop 0 exit then
   dup last-move m-from =  swap last-move m-to =  or ;
: square-color ( sq -- rgb )
   dup selected = if drop chosen exit then
   dup sq-file over sq-rank + 1 and   ( sq light? )
   swap last? if if last-light else last-dark then exit then
   wobbly if if $deac73 else $7d4b2d then else if light else dark then then ;
: draw-piece {: p x y | kind a c :}   \ 12x12, each pixel drawn as 2x2
   p abs to kind
   12 0 do
     kind i art-row to a
     12 0 do
       a i + c@ to c
       c [char] . <> if
         c [char] x = if p 0> if $202020 else $000000 then
         else p 0> if $f8f8f8 else $3a3a3a then then color
         x i 2* +  y j 2* +  2 2 box
       then
     loop
   loop ;
: draw-empty ( sq -- )   dup square-color color  sq-corner sq-size sq-size box ;
: draw-square ( sq -- )   \ what stands on the square
   dup sq@ ?dup if over sq-corner draw-piece then
   dup target? if $505050 color  sq-corner swap sq-size 2/ + swap sq-size 2/ + 3 disc
   else drop then ;
: draw-check ( sq -- )   \ a red frame around the square of the king in check
   $e02020 color  sq-corner
   2dup sq-size 2 box   2dup sq-size 2 - + sq-size 2 box
   2dup 2 sq-size box   swap sq-size 2 - + swap 2 sq-size box ;
\ Wobbly: an illusion of Kitaoka's kind. The lines are straight; a small cross on
\ each corner, dark or white by the diagonal (round every 8), makes them ripple.
: draw-crosses {: | x y :}
   8 1 do 8 1 do
     board-x i sq-size * + to x   board-y j sq-size * + to y
     i j - 7 and $2d swap rshift 1 and if $100804 else $fff0d0 then color
     x 5 - y 1-  10 2 box   x 1- y 5 -  2 10 box
   loop loop ;
: draw-labels ( -- )
   1 to tscale  $c0c0c0 color
   8 0 do
     s" abcdefgh" drop i + 1  i 0 corner drop 10 + board-y 8 sq-size * + 2 + say
     s" 12345678" drop i + 1  4  0 i corner nip 10 + say
   loop
   2 to tscale ;

( ---- The panel ---- )
: .color ( color -- )   0> if s" WHITE" else s" BLACK" then ;
: .status ( -- )
   outcome case
     1 of s" CHECKMATE" pline  side negate .color pline  s" WINS" pline endof
     2 of s" STALEMATE" pline endof
     3 of s" DRAW: 50" pline s" MOVES" pline endof
     4 of s" DRAW" pline endof
     drop
     thinking if s" THINKING" pline else side .color pline s" TO PLAY" pline then
     in-check? if s" CHECK!" pline then
     0
   endcase ;
create level-text 8 allot
: draw-panel ( -- )
   $303040 bm-background
   white color  14 bm-text-y to text-y
   computer if s" YOU:" pline computer negate .color pline else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  gap
   $f0e070 color .status
   last-move if gap $a0c0ff color last-move move>s pline then
   bm-buttons ;
: frame {: x y s t :}   ( x y size thickness -- )
   x y s t box   x  y s + t -  s t box   x y t s box   x s + t -  y  t s box ;
: draw-cursor ( -- )   \ a gold frame round the square of the keyboard
   cursor? 0= if exit then
   kbd-x sq-size * board-x +  kbd-y sq-size * board-y +  {: x y :}
   $181008 color  x y sq-size 4 frame
   $ffc818 color  x 1+ y 1+ sq-size 2 - 2 frame ;
: draw-all ( -- )
   $202028 color cls
   99 21 do i sq@ off-board <> if i draw-empty then loop
   wobbly if draw-crosses then
   99 21 do i sq@ off-board <> if i draw-square then loop
   in-check? if side king-sq draw-check then
   draw-cursor
   draw-labels draw-panel bm-draw flip  0 to dirty ;

( ---- Sounds ---- )
: move-sound ( capture? -- )
   if 3 wave 300 90 drum-hit else 4 wave 520 60 beep then ;
: check-sound ( -- )   1 wave 880 70 beep 1175 110 beep ;
: end-sound ( -- )
   outcome 1 = side computer = and if s" t150 o4 l8 c e g >c4" play exit then   \ you won
   outcome 1 = if s" t90 o3 l4 g e c2" play exit then
   s" t120 o4 l8 e d c4" play ;

( ---- Playing ---- )
: gfx-moved ( capture? -- )
   move-sound
   outcome if end-sound else in-check? if check-sound then then ;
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
6 to bm-levels
: game-under-way? ( -- f )   last-move 0<> outcome 0= and ;
' game-under-way? is bm-under-way?
: game-redraw ( -- )   -1 to dirty ;
' game-redraw is bm-redraw
: open-window ( -- )   bm-zoom to zoom  w h screen  s" Chess" title  -1 to dirty ;
' open-window is bm-open-window
create promotions queen , rook , bishop , knight ,
: promotion-name ( -- a n )
   promote-to queen = if s" QUEEN" exit then  promote-to rook = if s" ROOK" exit then
   promote-to bishop = if s" BISHOP" else s" KNIGHT" then ;
: next-promotion ( -- )
   promote-to queen = if rook to promote-to exit then
   promote-to rook = if bishop to promote-to exit then
   promote-to bishop = if knight else queen then to promote-to ;
: game-extra-label ( i -- a n )
   0= if s" WOBBLY: " wobbly if s" ON" else s" OFF" then bm-join
   else s" PAWN: " promotion-name bm-join then ;
' game-extra-label is bm-extra-label
: game-extra ( i -- )   0= if wobbly 0= to wobbly else next-promotion then ;
' game-extra is bm-extra
2 to bm-extras

( ---- Keys and the mouse ---- )
: handle-keys ( -- )
   [char] w just if wobbly 0= to wobbly -1 to dirty then
   bm-keys
   [char] q just if queen to promote-to then  [char] r just if rook to promote-to then
   [char] b just if bishop to promote-to then [char] k just if knight to promote-to then
   key-left just if -1 0 cursor-move then
   key-right just if 1 0 cursor-move then
   key-up just if 0 -1 cursor-move then
   key-down just if 0 1 cursor-move then
   32 just if kbd-play then
   LEFT-BUTTON just if
      kbd-off  bm-button-click 0= if mouse-x board-x - mouse-y board-y - sq-size screen> if click then then
   then ;

: step ( -- )
   events
   bm-open if bm-menu-keys  dirty if draw-all else 20 delay then exit then
   key-esc just if quit! then
   handle-keys
   thinking if think-now exit then   \ the screen says THINKING meanwhile
   computer-turn? if -1 to thinking -1 to dirty then
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] chess-no-run [if] [else]
ms-ticks chess-seed !
restart
open-window
run
script-bye
[then]

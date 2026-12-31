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

\ Draughts on 10x10 (the French rules) with SDL2, against the computer: the
\ engine of draughts.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/draughts/gfx_draughts.fs
\ Click a piece, then the square where it ends (the dots show them; a
\ capture is played whole, the pieces taken leave at the end).
\   n  a new game        u  take back your move     f  change sides
\   1 to 8  the level    t  two players, or against the computer again
\   w  the board "wobbly" (an illusion: it seems to ripple)
\   esc  quit

include draughts.fs
include draughts_play.fs
gfx

20 constant sq-size
10 constant board-x   10 constant board-y
340 constant w   220 constant h
222 constant panel-x
$f0d9b5 constant light   $b58863 constant dark
$f6f669 constant chosen  $aaa23a constant last-dark   $d07050 constant taken-dark

-1 value dirty         \ something to draw again
0 value thinking       \ the computer is about to think: the screen says so first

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
0 value wobbly   \ the board of wood with crosses, which seems to ripple
: corner ( row col -- x y )   sq-size >screen  board-y + swap board-x + swap ;
: n-corner ( n -- x y )   num>sq dup sq-row swap sq-col corner ;
: square-color ( n -- rgb )
   dup selected = if drop chosen exit then
   dup last-square? if
     last-move m-from over = last-move m-to rot = or if last-dark else taken-dark then exit
   then drop wobbly if $7d4b2d else dark then ;
: draw-piece {: p x y | cx cy :}
   x sq-size 2/ + to cx  y sq-size 2/ + to cy
   p 0> if $f4efe2 else $2a2a2a then color  cx cy 8 disc
   p 0> if $6a6a6a else $9a9a9a then color  cx cy 8 circle  cx cy 5 circle
   p abs 2 = if $e0b020 color cx cy 3 disc then ;   \ a king: a crown in the middle
: draw-empty ( n -- )   dup square-color color  n-corner sq-size sq-size box ;
: draw-square ( n -- )   \ what stands on the square
   dup square@ ?dup if over n-corner draw-piece then
   dup target? if $405040 color  n-corner swap sq-size 2/ + swap sq-size 2/ + 3 disc
   else drop then ;
: draw-light ( -- )   \ the light squares, once under the dark ones
   wobbly if $deac73 else light then color  board-x board-y 10 sq-size * dup box ;
\ Wobbly: an illusion of Kitaoka's kind. The lines are straight; a small cross on
\ each corner, dark or white by the diagonal (round every 8), makes them ripple.
: draw-crosses {: | x y :}
   10 1 do 10 1 do
     board-x i sq-size * + to x   board-y j sq-size * + to y
     i j - 7 and $2d swap rshift 1 and if $100804 else $fff0d0 then color
     x 4 - y 1-  8 2 box   x 1- y 4 -  2 8 box
   loop loop ;
: draw-labels ( -- )   \ the numbers 1 to 5 at the top, 46 to 50 at the bottom
   1 to tscale  $c0c0c0 color
   flipped 0= if
     s" 1" 0 1 corner drop 8 + 3 say   s" 46" 9 0 corner drop 6 + board-y 10 sq-size * + 2 + say
   else
     s" 1" 0 1 corner drop 8 + board-y 10 sq-size * + 2 + say   s" 46" 9 0 corner drop 6 + 3 say
   then
   2 to tscale ;

( ---- The panel ---- )
: .color ( color -- )   0> if s" WHITE" else s" BLACK" then ;
create level-text 8 allot
: .status ( -- )
   outcome case
     1 of side negate .color pline s" WINS" pline endof
     2 of s" DRAW: 25" pline s" KING MOVES" pline endof
     3 of s" DRAW" pline endof
     drop
     thinking if s" THINKING" pline else side .color pline s" TO PLAY" pline then
     0
   endcase ;
: draw-panel ( -- )
   $303040 color panel-x 4 - 0 w panel-x - 4 + h box
   white color  12 to text-y
   computer if s" YOU:" pline computer negate .color pline else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  gap
   $f0e070 color .status
   last? if gap $a0c0ff color last-move move>s pline then
   1 to tscale  $9090a0 color
   s" N NEW  U UNDO" panel-x 180 say  s" F SIDES  T TWO" panel-x 188 say
   s" 1-8 LEVEL" panel-x 196 say  s" W WOBBLY  ESC QUIT" panel-x 204 say
   2 to tscale ;
: frame {: x y s t :}   ( x y size thickness -- )
   x y s t box   x  y s + t -  s t box   x y t s box   x s + t -  y  t s box ;
: draw-cursor ( -- )   \ a gold frame round the square of the keyboard
   cursor? 0= if exit then
   kbd-x sq-size * board-x +  kbd-y sq-size * board-y +  {: x y :}
   $181008 color  x y sq-size 4 frame
   $ffc818 color  x 1+ y 1+ sq-size 2 - 2 frame ;
: draw-all ( -- )
   $202028 color cls  draw-light
   51 1 do i draw-empty loop
   wobbly if draw-crosses then
   51 1 do i draw-square loop
   draw-cursor
   draw-labels draw-panel flip  0 to dirty ;

( ---- Sounds ---- )
: end-sound ( -- )
   outcome 1 = side computer = and if s" t150 o4 l8 c e g >c4" play exit then   \ you won
   outcome 1 = if s" t90 o3 l4 g e c2" play exit then
   s" t120 o4 l8 e d c4" play ;
: gfx-moved ( count -- )
   ?dup if 3 wave 260 swap 30 * 50 + 400 min drum-hit else 4 wave 600 40 beep then
   last-move m-promo if 1 wave 660 60 beep 990 90 beep then
   outcome if end-sound then ;
' gfx-moved is moved
: gfx-changed ( -- )   -1 to dirty ;
' gfx-changed is changed
: think-now ( -- )   computer-plays  0 to thinking  -1 to dirty ;

( ---- Keys and the mouse ---- )
create was 256 allot   was 256 erase
: just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
: handle-keys ( -- )
   [char] w just if wobbly 0= to wobbly -1 to dirty then
   [char] n just if restart then
   [char] u just if take-back then
   [char] f just if change-sides then
   [char] t just if two-players then
   9 1 do [char] 0 i + just if i to level -1 to dirty then loop
   key-left just if -1 0 cursor-move then
   key-right just if 1 0 cursor-move then
   key-up just if 0 -1 cursor-move then
   key-down just if 0 1 cursor-move then
   32 just if kbd-play then
   LEFT-BUTTON just if
     kbd-off
     mouse-x board-x - mouse-y board-y - sq-size screen> click
   then ;

: step ( -- )
   events
   key-esc pressed? if quit! then
   handle-keys
   thinking if think-now exit then   \ the screen says THINKING meanwhile
   computer-turn? if -1 to thinking -1 to dirty then
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] draughts-no-run [if] [else]
ms-ticks draughts-seed !
3 to zoom
w h screen
s" Draughts" title
restart
run
script-bye
[then]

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

\ Hnefatafl on 11x11 (the rules of Fetlar) with SDL2, against the computer:
\ the engine of hnefatafl.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/hnefatafl/gfx_hnefatafl.fs
\ Click a piece, then the square where it goes (the dots show them). You
\ have the king at first: the attackers, the computer, begin.
\   n  a new game        u  take back your move     f  change sides
\   o  the options       (arrows, space or enter, esc)
\   1 to 5  the level    t  two players, or against the computer again
\   arrows  a cursor on the board, space clicks its square
\   r  the rules         esc  quit
\   p  the panel under the board (a phone held upright) or beside it
\ The panel has buttons for these; new game, sides and players ask twice.

include hnefatafl.fs
include hnefatafl_play.fs
include hnefatafl_rules.fs
gfx
include ../board_menu.fs

19 constant sq-size
5 constant board-x   5 constant board-y
340 220 222 116 bm-layout   \ flat window, where its panel starts, and its height when below
$d9b77e constant light   $cfa96c constant alt   $8a5a2b constant line-color
$a5662f constant royal   $f6f669 constant chosen  $b8a83a constant last-color
$c8553d constant taken-color

-1 value dirty
0 value thinking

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

39 32 - cells font35 + 9216 swap !   \ the apostrophe and the comma, for the rules
44 32 - cells font35 + 20 swap !
0 value showing      \ the rules are on the screen
: rules-line ( a n -- )   tall if 10 else 20 then text-y say  7 +to text-y ;
: draw-rules ( -- )
   $202028 color cls  1 to tscale  $f4f1de color  10 to text-y
   ['] rules-line tafl-rules
   $8890b0 color  s" R, ESC OR A CLICK: BACK TO THE GAME" tall if 10 else 20 then 208 say
   2 to tscale  flip  0 to dirty ;

( ---- The board ---- )
: corner ( n -- x y )   11 /mod swap sq-size * board-x + swap sq-size * board-y + ;
: square-color ( n -- rgb )
   dup selected = if drop chosen exit then
   dup taken-square? if drop taken-color exit then
   dup last-square? if drop last-color exit then
   dup num>sq restricted? if drop royal exit then
   1 and if alt else light then ;
: frame {: x y s t :}   ( x y size thickness -- )
   x y s t box   x  y s + t -  s t box   x y t s box   x s + t -  y  t s box ;
: draw-piece {: p x y | cx cy :}
   x sq-size 2/ + to cx  y sq-size 2/ + to cy
   $5a3a18 color  cx 1+ cy 1+ 7 disc
   p 1 = if $2a2420 color cx cy 7 disc  $7a6a5a color cx cy 7 circle  cx cy 3 circle exit then
   p 2 = if $f4efe2 color cx cy 7 disc  $8a7a60 color cx cy 7 circle  cx cy 3 circle exit then
   $e8b020 color cx cy 8 disc   $6a4a10 color cx cy 8 circle   \ the king: gold, a cross
   $fff4d0 color  cx 1- cy 5 - 3 11 box   cx 5 - cy 1- 11 3 box ;
: draw-square ( n -- )
   dup square-color color  dup corner sq-size sq-size box
   line-color color  dup corner sq-size 1+ 1 frame
   dup num>sq restricted? if   \ a knot on the throne and the corners
      $e8c890 color  dup corner 9 + swap 9 + swap 7 circle  dup corner 9 + swap 9 + swap 3 circle
   then
   dup square@ ?dup if over corner draw-piece then
   dup target? if $405030 color  dup corner sq-size 2/ + swap sq-size 2/ + swap 3 disc then
   drop ;
: draw-cursor ( -- )
   cursor? 0= if exit then
   kbd-num corner {: x y :}
   $181008 color  x y sq-size 1+ 4 frame
   $ffc818 color  x 1+ y 1+ sq-size 1- 2 frame ;

( ---- The panel ---- )
: .side ( side -- )   0> if s" ATTACKERS" else s" DEFENDERS" then pline ;
create level-text 12 allot
: .status ( -- )
   result case
      1 of s" ATTACKERS" pline s" WIN" pline endof
      2 of s" THE KING" pline s" ESCAPES" pline endof
      3 of s" DRAW" pline endof
      drop
      thinking if s" THINKING" pline else side .side s" TO PLAY" pline then
      0
   endcase ;
: draw-panel ( -- )
   $303040 bm-background  8 bm-text-y to text-y
   white color
   computer if s" YOU:" pline computer negate .side else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  tall 0= if gap then
   $f0e070 color .status
   moves# if $a0c0ff color moves# 1- undo-slot @ move>s pline then
   bm-buttons ;

: draw-all ( -- )
   $202028 color cls
   121 0 do i draw-square loop
   draw-cursor  draw-panel  bm-draw  flip  0 to dirty ;

( ---- Sounds ---- )
: end-sound ( -- )
   result 3 = if s" t120 o4 l8 e d c4" play exit then
   computer if  result 1 = computer 1 = = if s" t90 o3 l4 g e c2" play exit then then
   s" t150 o4 l8 c e g >c4" play ;
: gfx-moved ( count -- )
   ?dup if 3 wave 200 swap 40 * 60 + drum-hit else 4 wave 420 40 beep then
   result if end-sound then ;
' gfx-moved is moved
: gfx-changed ( -- )   -1 to dirty ;
' gfx-changed is changed
: think-now ( -- )   computer-plays  0 to thinking  -1 to dirty ;

( ---- Keys and the mouse ---- )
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
5 to bm-levels
: game-under-way? ( -- f )   moves# 0<> result 0= and ;
' game-under-way? is bm-under-way?
: game-redraw ( -- )   -1 to dirty ;
' game-redraw is bm-redraw
: open-window ( -- )   bm-zoom to zoom  w h screen  s" Hnefatafl" title  -1 to dirty ;
' open-window is bm-open-window
: game-extra-label ( i -- a n )   drop s" RULES" ;
' game-extra-label is bm-extra-label
: game-extra ( i -- )   drop bm-hide -1 to showing ;
' game-extra is bm-extra
1 to bm-extras
: mouse-square ( -- n )
   mouse-x board-x - mouse-y board-y -  {: x y :}
   x 0< y 0< or  x sq-size 11 * < 0= or  y sq-size 11 * < 0= or if -1 exit then
   y sq-size / 11 *  x sq-size / + ;
: handle-keys ( -- )
   bm-keys
   key-left just if -1 0 cursor-move then
   key-right just if 1 0 cursor-move then
   key-up just if 0 -1 cursor-move then
   key-down just if 0 1 cursor-move then
   32 just if kbd-play then
   LEFT-BUTTON just if
      kbd-off  bm-button-click 0= if mouse-square click then
   then ;

: rules-keys ( -- )   \ all three are looked at, so that none stays pending
   [char] r just  key-esc just or  32 just or  LEFT-BUTTON just or
   if 0 to showing -1 to dirty then ;
: step ( -- )
   events
   showing if rules-keys  dirty showing and if draw-rules else 20 delay then exit then
   bm-open if bm-menu-keys  dirty showing 0= and if draw-all else 20 delay then exit then
   key-esc just if quit! then
   [char] r just if -1 to showing -1 to dirty exit then
   handle-keys
   thinking if think-now exit then
   computer-turn? if -1 to thinking -1 to dirty then
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] hnefatafl-no-run [if] [else]
ms-ticks tafl-seed !
restart
open-window
run
script-bye
[then]

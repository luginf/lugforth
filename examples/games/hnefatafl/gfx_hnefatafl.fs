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
\   1 to 5  the level    t  two players, or against the computer again
\   arrows  a cursor on the board, space clicks its square
\   r  the rules         esc  quit
\   p  the panel under the board (a phone held upright) or beside it
\ The panel has buttons for these; new game, sides and players ask twice.

include hnefatafl.fs
include hnefatafl_play.fs
include hnefatafl_rules.fs
gfx

19 constant sq-size
5 constant board-x   5 constant board-y
\ flat: the panel right of the board; upright (a phone): under it
0 value tall
[defined] hnefatafl-tall? [if] hnefatafl-tall? to tall [then]   \ hnefatafl.html
: w ( -- n )   tall if 219 else 340 then ;
: h ( -- n )   tall if 376 else 220 then ;
: panel-x ( -- x )   tall if 6 else 222 then ;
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
create level-text 8 allot
: .status ( -- )
   result case
      1 of s" ATTACKERS" pline s" WIN" pline endof
      2 of s" THE KING" pline s" ESCAPES" pline endof
      3 of s" DRAW" pline endof
      drop
      thinking if s" THINKING" pline else side .side s" TO PLAY" pline then
      0
   endcase ;
( ---- The buttons of the panel, for a mouse or a finger ---- )
0 value asking   ( the button that wants a second press, 1 to 3, 0 for none )
7 constant #buttons
: columns ( -- n )   tall if 3 else 2 then ;
: button-w ( -- n )   tall if 68 else 57 then ;
19 constant button-h
: button-x ( i -- x )   columns mod button-w 2 + * panel-x +  tall 0= if 2 - then ;
: button-y ( i -- y )   columns / button-h 3 + * tall if 308 else 126 then + ;
: button-label ( i -- a n )
   dup asking 1- = if drop s" SURE?" exit then
   case
      0 of s" NEW" endof
      1 of s" SIDES" endof
      2 of computer if s" TWO" else s" ONE" then endof
      3 of s" UNDO" endof
      4 of s" LEVEL" endof
      5 of s" RULES" endof
      6 of tall if s" BESIDE" else s" BELOW" then endof
      s" " rot
   endcase ;
: draw-button ( i -- )
   $50506a color  dup button-x over button-y button-w button-h box
   white color  dup button-label  rot dup button-x 4 + swap button-y 5 + say ;
: draw-buttons ( -- )   #buttons 0 do i draw-button loop ;
: draw-panel ( -- )
   tall if $303040 color 0 218 w h 218 - box  222 to text-y
   else $303040 color panel-x 4 - 0 w panel-x - 4 + h box  8 to text-y then
   white color
   computer if s" YOU:" pline computer negate .side else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  tall 0= if gap then
   $f0e070 color .status
   moves# if $a0c0ff color moves# 1- undo-slot @ move>s pline then
   draw-buttons ;

: draw-all ( -- )
   $202028 color cls
   121 0 do i draw-square loop
   draw-cursor  draw-panel flip  0 to dirty ;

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
\ upright, the window of a PC must fit its screen; a browser (hnefatafl.html) scales it down anyway
[defined] hnefatafl-tall? [if]
: window-size ( -- n )   3 ;
[else]
: window-size ( -- n )   tall if 2 else 3 then ;
[then]
: open-window ( -- )   window-size to zoom  w h screen  s" Hnefatafl" title  -1 to dirty ;
: turn-panel ( -- )   tall 0= to tall  0 to asking  open-window ;
: do-button ( b -- )   \ the three that end or change the game
   0 to asking
   dup 1 = if drop restart exit then
   dup 2 = if drop change-sides exit then
   drop two-players ;
: ask-button ( b -- )   \ a game under way is not lost on one press
   moves# 0= result 0<> or  over asking = or if do-button exit then
   to asking  -1 to dirty ;
: next-level ( -- )   level 5 mod 1+ to level  -1 to dirty ;
: press-button ( i -- )
   dup 3 < if 1+ ask-button exit then
   0 to asking  -1 to dirty
   dup 3 = if drop take-back exit then
   dup 4 = if drop next-level exit then
   dup 5 = if drop -1 to showing exit then
   drop turn-panel ;
: inside? ( x y i -- f )
   {: x y i :}
   x i button-x >=  x i button-x button-w + < and  y i button-y >= and  y i button-y button-h + < and ;
: mouse-button ( -- i | -1 )
   #buttons 0 do mouse-x mouse-y i inside? if i unloop exit then loop -1 ;
create was 256 allot   was 256 erase
: just ( k -- f )
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
: mouse-square ( -- n )
   mouse-x board-x - mouse-y board-y -  {: x y :}
   x 0< y 0< or  x sq-size 11 * < 0= or  y sq-size 11 * < 0= or if -1 exit then
   y sq-size / 11 *  x sq-size / + ;
: handle-keys ( -- )
   [char] n just if 1 ask-button then
   [char] u just if 0 to asking take-back then
   [char] f just if 2 ask-button then
   [char] t just if 3 ask-button then
   [char] p just if turn-panel then
   6 1 do [char] 0 i + just if i to level -1 to dirty then loop
   key-left just if -1 0 cursor-move then
   key-right just if 1 0 cursor-move then
   key-up just if 0 -1 cursor-move then
   key-down just if 0 1 cursor-move then
   32 just if kbd-play then
   LEFT-BUTTON just if
      kbd-off  mouse-button dup 0< if drop 0 to asking mouse-square click else press-button then
   then ;

: rules-keys ( -- )   \ all three are looked at, so that none stays pending
   [char] r just  key-esc just or  32 just or  LEFT-BUTTON just or
   if 0 to showing -1 to dirty then ;
: step ( -- )
   events
   showing if rules-keys  dirty showing and if draw-rules else 20 delay then exit then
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

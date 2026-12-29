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
\ The Royal Game of Ur with SDL2, against the computer: the engine of ur.fs,
\ the game of ur_play.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/ur/gfx_ur.fs
\ Space (or a click on the dice) rolls; then click a lit piece, or the square
\ with a dot where it goes. A new piece enters from the start box (left of the
\ pair of boxes of your row), a piece leaves by the out box (right of it).
\   space  roll          n  a new game        u  take back your choice
\   f  change sides      t  two players, or against the computer again
\   1 to 4  the level    h  show or hide the lights
\   r  the rules (r, space, esc or a click closes them)      esc  quit
\ The keys of the panel can be clicked too (no keyboard on a phone).
\ The drawings of the squares are ours, not those of an ancient board.

include ur.fs
include ur_play.fs
gfx

340 constant w   200 constant h
32 constant sq-size
8 constant board-x   48 constant board-y
272 constant panel-x
8 constant dice-x    150 constant dice-y
600 constant pause-ms      \ between two steps of the computer

$2a1f18 constant bg-col      $7a5230 constant wood-col    $5a3a20 constant edge-col
$e0c890 constant cell-col    $d4b878 constant cell2-col   $2c4a8c constant lapis-col
$a83c28 constant red-col     $f4efe0 constant white-col   $181410 constant black-col
$ffffff constant txt-col     $f0d870 constant head-col    $a89c88 constant dim-col
$40d060 constant lit-col     $ff6040 constant warn-col

-1 value dirty
-1 value hints
0 value showing        \ the rules are on the screen
0 value due            \ when the next auto step, 0 when none is waiting

( ---- Text: a font of 3x5 pixels, the capitals, digits and a few signs ---- )
create font35 0 , 9346 , 0 , 0 , 0 , 0 , 0 , 0 , 5265 , 17556 , 0 , 0 ,
  20 , 448 , 2 , 4772 , 31599 , 11415 , 29671 , 29391 , 23497 , 31183 ,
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

( ---- Where things are ---- )
: cell-x ( col -- x )   sq-size * board-x + ;
: cell-y ( row -- y )   sq-size * board-y + ;
: on-board? ( col row -- f )   1 = if drop -1 exit then  dup 4 < swap 5 > or ;

( ---- The squares ---- )
: dot ( x y -- )   2 disc ;
: rosette {: x y :}   \ eight petals around a heart
   lapis-col color   x y 9 - 3 disc  x y 9 + 3 disc  x 9 - y 3 disc  x 9 + y 3 disc
   red-col color   x 6 - y 6 - 3 disc  x 6 + y 6 - 3 disc  x 6 - y 6 + 3 disc  x 6 + y 6 + 3 disc
   lapis-col color  x y 6 disc   white-col color  x y 3 disc ;
: eyes {: x y :}
   lapis-col color
   x 7 - y 7 - 4 circle  x 7 + y 7 - 4 circle  x 7 - y 7 + 4 circle  x 7 + y 7 + 4 circle
   red-col color  x 7 - y 7 - dot  x 7 + y 7 - dot  x 7 - y 7 + dot  x 7 + y 7 + dot
   x y dot ;
: dots5 {: x y :}
   red-col color  x y 4 disc
   lapis-col color  x 8 - y 8 - dot  x 8 + y 8 - dot  x 8 - y 8 + dot  x 8 + y 8 + dot
   x y 11 circle ;
: stripes {: x y :}
   lapis-col color   5 0 do  x 10 -  y 10 - i 5 * +  21 2 box  loop
   red-col color  x y 4 disc ;
: rosette-at? {: col row :}   ( col row -- f )
   row 1 = if col 3 = else col 0=  col 6 = or then ;
: draw-square {: col row | x y :}
   col cell-x to x   row cell-y to y
   edge-col color  x y sq-size sq-size box
   col row + 1 and if cell2-col else cell-col then color
   x 1+ y 1+ sq-size 2 - sq-size 2 - box
   x sq-size 2/ + to x   y sq-size 2/ + to y
   col row rosette-at? if x y rosette exit then
   col row 2* + 3 mod case
     0 of x y eyes endof
     1 of x y dots5 endof
     drop x y stripes 0
   endcase ;

( ---- The pieces: white with five black dots, black with five white dots ---- )
: piece {: x y p | main mark :}
   p 0> if white-col to main black-col to mark else black-col to main white-col to mark then
   mark color  x y 11 disc   main color  x y 10 disc
   mark color  x y dot  x 5 - y dot  x 5 + y dot  x y 5 - dot  x y 5 + dot ;
: pile {: x y p n :}   \ n pieces waiting or out, small, and their number
   n 0 ?do
      p 0> if black-col else white-col then color  x 9 - i 3 * +  y 9 +  5 disc
      p 0> if white-col else black-col then color  x 9 - i 3 * +  y 9 +  4 disc
   loop
   txt-col color  2 to tscale
   n [char] 0 + pad c!  pad 1  x 3 - y 6 - say ;
: cell-centre ( col row -- x y )   cell-y sq-size 2/ +  swap cell-x sq-size 2/ +  swap ;
: draw-boxes {: p | row x y :}   \ the start and out boxes of side p
   p own-row to row
   start-col cell-x to x   row cell-y to y
   dim-col color  1 to tscale  s" IN" x 12 + y 3 + say  s" OUT" x sq-size + 10 + y 3 + say
   start-col row cell-centre p p 0 at@ pile
   out-col row cell-centre p p 15 at@ pile ;
: draw-pieces ( p -- )
   {: p :}
   15 1 do
      p i at@ if p i place-col p i place-row cell-centre p piece then
   loop ;

( ---- The lights ---- )
: corners {: x y :}   \ a frame of the square around x y, two pixels thick
   x 15 - y 15 - 30 2 box   x 15 - y 13 + 30 2 box
   x 15 - y 15 - 2 30 box   x 13 + y 15 - 2 30 box ;
: draw-light {: col row :}   ( col row -- )
   hints if
      col row target case
        1 of lit-col color  col row cell-centre corners endof
        2 of lit-col color  col row cell-centre 4 disc endof
      endcase
   then ;
: draw-lights ( -- )   3 0 do 8 0 do i j draw-light loop loop ;
: draw-last ( -- )   \ where the last piece came
   last-to 0< last-to 15 = or if exit then
   warn-col color
   last-side last-to place-col  last-side last-to place-row  cell-centre
   swap 12 + swap 12 - 4 4 box ;

: .side ( p x y -- )
   rot 0> if s" WHITE" else s" BLACK" then  2swap say ;

( ---- The dice: four tetrahedra, a marked corner up counts one ---- )
: triangle {: x y :}   \ its tip at x y, 17 rows
   17 0 do  x i 2/ 1+ -  y i +  i 2/ 1+ 2* 1+  hline  loop ;
: draw-die {: i | x :}
   dice-x i 26 * + 12 + to x
   lapis-col color  x dice-y triangle
   dice-mask i rshift 1 and if white-col color  x dice-y 4 + 3 disc then ;
create num 4 allot
: draw-dice ( -- )
   4 0 do i draw-die loop
   2 to tscale  head-col color
   die 0< dice-mask 0= and if
      need-roll? computer-turn? 0= and if s" CLICK TO ROLL" dice-x 112 + dice-y 4 + say then
   else
      dice-mask mask>die [char] 0 + num c!
      num 1 dice-x 112 + dice-y 4 + say
      1 to tscale  dim-col color
      dice-side dice-x dice-y 24 + .side  s" ROLLED" dice-x 24 + dice-y 24 + say
   then ;

( ---- The words around ---- )
: draw-status ( -- )
   2 to tscale
   outcome if
      head-col color  outcome 1 = if 1 else -1 then 8 8 .side  s" WINS!" 56 8 say exit
   then
   head-col color  side 8 8 .side
   computer-turn? if s" THINKS" 56 8 say exit then
   die 0< if s" TO ROLL" 56 8 say
   else stuck? if warn-col color s" CANNOT MOVE" 56 8 say else s" TO MOVE" 56 8 say then then ;
: draw-lost ( -- )
   last-lost 0= if exit then
   1 to tscale  warn-col color
   last-lost 8 30 .side  s" LOST THE TURN" 32 30 say ;
create lvl-text 2 allot
: draw-panel ( -- )
   2 to tscale  head-col color  s" UR" panel-x 8 say
   1 to tscale  txt-col color
   computer if s" YOU:" panel-x 30 say  computer negate panel-x 38 .side
   else s" TWO" panel-x 30 say  s" PLAYERS" panel-x 38 say then
   s" LEVEL" panel-x 52 say   level [char] 0 + lvl-text c!  lvl-text 1 panel-x 24 + 52 say
   dim-col color
   s" SPACE ROLL" panel-x 72 say   s" N NEW" panel-x 82 say   s" U UNDO" panel-x 92 say
   s" F SIDES" panel-x 102 say  s" T TWO" panel-x 112 say  s" 1-4 LEVEL" panel-x 122 say
   s" H LIGHTS" panel-x 132 say  s" R RULES" panel-x 142 say  s" ESC QUIT" panel-x 152 say ;

: rl ( a n y -- )   8 swap say ;
: draw-rules ( -- )
   bg-col color cls  1 to tscale  head-col color s" THE ROYAL GAME OF UR (RULES OF I. FINKEL)" 8 rl
   txt-col color
   s" EACH SIDE HAS 7 PIECES AND A PATH OF 14 SQUARES:" 22 rl
   s" 4 IN ITS OWN ROW, THE 8 OF THE MIDDLE ROW, THEN" 30 rl
   s" THE 2 LAST SQUARES OF ITS OWN ROW." 38 rl
   s" FOUR DICE GIVE 0 TO 4. MOVE ONE PIECE THAT FAR:" 52 rl
   s" A NEW ONE FROM THE START, OR ONE ON THE BOARD." 60 rl
   s" NEVER ONTO YOUR OWN PIECE. YOU MUST MOVE IF YOU CAN." 68 rl
   s" LAND ON THE OTHER SIDE IN THE MIDDLE ROW AND" 82 rl
   s" IT GOES BACK TO THE START." 90 rl
   s" ROSETTES: ROLL AGAIN. A PIECE ON THE MIDDLE" 104 rl
   s" ROSETTE CANNOT BE TAKEN." 112 rl
   s" LEAVE THE BOARD WITH THE EXACT ROLL." 126 rl
   s" THE FIRST TO BRING ITS 7 PIECES OUT WINS." 134 rl
   dim-col color  s" R  BACK TO THE GAME" 154 rl
   flip ;

: draw-board ( -- )
   edge-col color  board-x 3 - board-y 3 - 4 sq-size * 6 + 3 sq-size * 6 + box
   board-x 6 cell-x board-x - + 3 - board-y 3 - 2 sq-size * 6 + 3 sq-size * 6 + box
   board-x 3 - 1 cell-y 3 - 8 sq-size * 6 + sq-size 6 + box
   3 0 do 8 0 do i j on-board? if i j draw-square then loop loop ;
: draw-all ( -- )
   0 to dirty
   showing if draw-rules exit then
   bg-col color cls
   draw-board  1 draw-boxes  -1 draw-boxes
   1 draw-pieces  -1 draw-pieces  draw-last  draw-lights
   draw-dice  draw-status  draw-lost  draw-panel  flip ;

( ---- Sounds ---- )
: end-sound ( -- )
   computer 0=  outcome 1 = computer -1 = and or  outcome 2 = computer 1 = and or
   if s" t150 o4 l8 c e g >c4" play else s" t90 o3 l4 g e c2" play then ;
: gfx-moved ( kind -- )
   3 wave
   case
      0 of 700 40 drum-hit endof
      1 of 320 60 drum-hit endof
      2 of 180 250 drum-hit endof
      3 of 520 150 drum-hit endof
      4 of 660 200 drum-hit endof
      5 of 110 150 drum-hit endof
   endcase
   outcome if end-sound then ;
' gfx-moved is moved
: gfx-changed ( -- )   -1 to dirty  0 to due ;
' gfx-changed is changed

( ---- Keys and the mouse ---- )
create was 256 allot   was 256 erase
: just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
: human-roll ( -- )   computer-turn? 0= if roll-it then ;
: show-rules ( -- )   -1 to showing -1 to dirty ;
: flip-hints ( -- )   hints 0= to hints -1 to dirty ;
: next-level ( -- )   level 4 mod 1+ to level -1 to dirty ;
: panel-click {: y :}   \ the words of the panel: the level, then a line every ten pixels
   y 70 < if y 48 < 0= if next-level then exit then
   y 70 - 10 / case
     0 of human-roll endof
     1 of restart endof
     2 of take-back endof
     3 of change-sides endof
     4 of two-players endof
     5 of next-level endof
     6 of flip-hints endof
     7 of show-rules endof
   endcase ;
: click-at {: x y | col row :}
   x panel-x < 0= if y panel-click exit then
   x board-x < if exit then
   x board-x - sq-size /  to col   y board-y - sq-size /  to row
   y board-y < 0=  row 3 < and  col 8 < and if col row click-cell exit then
   y dice-y 6 - >  x 270 < and if human-roll then ;
: handle-keys ( -- )
   showing if
      [char] r just  32 just or  LEFT-BUTTON just or
      if 0 to showing -1 to dirty then exit
   then
   [char] r just if show-rules then
   [char] h just if flip-hints then
   [char] n just if restart then
   [char] u just if take-back then
   [char] f just if change-sides then
   [char] t just if two-players then
   5 1 do [char] 0 i + just if i to level -1 to dirty then loop
   32 just if human-roll then
   LEFT-BUTTON just if mouse-x mouse-y click-at then ;
: ur-tick ( -- )   \ the turns that need nobody, one step at a time
   auto? 0= showing or if 0 to due exit then
   due 0= if ms-ticks pause-ms + to due exit then
   ms-ticks due < if exit then
   0 to due  auto-step ;
: ur-frame ( -- )
   events
   key-esc pressed? if showing if 0 to showing -1 to dirty 300 delay else quit! then then
   handle-keys  ur-tick
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin ur-frame quit? until close-screen ;

[defined] ur-no-run [if] [else]
ms-ticks ur-seed !
3 to zoom
w h screen
s" Royal Game of Ur" title
restart
run
script-bye
[then]

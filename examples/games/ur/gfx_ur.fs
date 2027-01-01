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
\ with a dot where it goes (one colour for each move). A new piece enters from the start box (left of the
\ pair of boxes of your row), a piece leaves by the out box (right of it).
\   arrows a cursor on the board, the space bar clicks its cell
\   space  roll          n  a new game        u  take back your choice
\   f  change sides      t  two players, or against the computer again
\   1 to 4  the level    h  show or hide the lights
\   r  the rules (r, space, esc or a click closes them)      esc  quit
\ The keys of the panel can be clicked too (no keyboard on a phone).
\   o  the options (arrows, space or enter, esc): players, sides, level,
\      lights, mirror, board, panel below or beside, rules played
\   b  another board     p  the board upright or flat     m  mirrored
\ The drawings (ur_art.fs) are redrawn after the board of the British Museum.

include ur.fs
include ur_play.fs
include ur_art.fs
gfx

[defined] ur-tall? [if] ur-tall? to tall [then]   \ ur.html: upright on a phone

48 constant sq-size
\ flat: the dice over the board (black) or under it (white), the panel at the right;
\ upright: the dice left or right of the board, the panel under it
: board-x ( -- x )   tall if 58 else 12 then ;
: board-y ( -- y )   tall if 42 else 100 then ;
: scr-w ( -- n )   tall if 260 else 510 then ;
: scr-h ( -- n )   tall if 524 else 304 then ;
414 constant panel-x       \ flat
: panel-y ( -- y )   tall if 442 else 96 then ;    \ the first key line of the panel
16 constant panel-step
88 constant panel-col      \ upright: the key lines in three columns
44 constant dice-step
0 value die-owner          \ whose place die-place gives
: die-place ( i -- x y )
   tall if
      die-owner on-left? if 28 else 232 then
      swap dice-step * board-y 126 + +
   else
      dice-step * 34 +
      die-owner on-top? if 74 else 282 then
   then ;
600 constant pause-ms      \ between two steps of the computer

$4c3a2c constant bg-col    $ffffff constant txt-col   $f0d870 constant head-col
$c8bca8 constant dim-col   $ff6040 constant warn-col
$ff8020 constant last-col

-1 value dirty
-1 value hints
0 value showing        \ 1 the presentation on the screen, 2 the rules
0 value due            \ when the next auto step, 0 when none is waiting

( ---- Text: a font of 3x5 pixels, the capitals, digits and a few signs ---- )
create font35 0 , 9346 , 0 , 0 , 0 , 21157 , 0 , 0 , 5265 , 17556 , 0 , 0 ,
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
       x i tscale * +  2*  y j tscale * +  2*  tscale 2*  tscale 2*  box
     then
   loop loop ;
: say ( a n x y -- )   to ty to tx
   0 ?do dup i + c@ glyph tx ty glyph-at  tscale 4 * +to tx loop drop ;

( ---- The drawings of ur_art.fs: convex polygons filled line by line ---- )
0 value poly   0 value poly-n
0 value x-min  0 value x-max
: poly-x ( i -- x )   2* cells poly + @ ;
: poly-y ( i -- y )   2* 1+ cells poly + @ ;
: edge-at {: i j y | x0 y0 x1 y1 x :}   \ widens x-min x-max where the edge crosses y
   i poly-x to x0  i poly-y to y0  j poly-x to x1  j poly-y to y1
   y y0 y1 min <  y y0 y1 max >  or  y0 y1 =  or if exit then
   y y0 -  x1 x0 -  y1 y0 -  */  x0 + to x
   x x-min min to x-min   x x-max max to x-max ;
: fill-poly {: a n rgb | top bottom y x0 x1 :}
   a to poly  n to poly-n  rgb color
   0 poly-y to top  top to bottom
   n 0 ?do  i poly-y top min to top   i poly-y bottom max to bottom  loop
   top 8 + 16 / to y
   begin y 16 * 8 + bottom <= while
     1000000 to x-min  -1000000 to x-max
     n 0 ?do  i  i 1+ n mod  y 16 * 8 +  edge-at  loop
     x-min 8 + 16 / to x0   x-max 8 + 16 / to x1
     x1 x0 > if x0 y x1 x0 - hline then
     y 1+ to y
   repeat ;
' fill-poly is art-poly
[defined] ur-poly [if]   \ ur.html: the canvas fills them, much faster
   :noname ( a n rgb -- )   color ur-poly ; is art-poly
[then]
: fill-circle {: x y r rgb :}
   rgb color  x 16 /  y 16 /  r 8 + 16 / 1 max  disc ;
' fill-circle is art-circle

( ---- The board ---- )
: cell-centre ( col row -- x y )
   screen-cell  sq-size * board-y + 24 +  swap sq-size * board-x + 24 +  swap ;
: on-board? ( col row -- f )   1 = if drop -1 exit then  dup 4 < swap 5 > or ;
: art-here ( x y -- )   2* swap 2* swap  sq-size 2* art-at ;   \ x y in points
: at-cell ( col row -- )   cell-centre art-here ;
: draw-square ( col row -- )   2dup at-cell art-square ;
: draw-box {: p col n a u label pile | x y :}   \ label, pile: down from the middle
   col p own-row at-cell  p n pile art-pile
   col p own-row cell-centre to y to x
   dim-col color  tall if 1 else 2 then to tscale
   a u  x  u tscale * 2* -  y label +  say ;
: draw-boxes {: p :}   \ the start and out boxes of side p, clear of the frame
   tall if
      p start-col p 0 at@ s" IN" -16 -5 draw-box
      p out-col p out-place at@ s" OUT" 11 -17 draw-box
   else
      p start-col p 0 at@ s" IN"  p on-top? if -37 -14 else 27 -12 then draw-box
      p out-col p out-place at@ s" OUT"  p on-top? if -37 -14 else 27 -12 then draw-box
   then ;
: draw-pieces ( p -- )
   {: p :}
   out-place 1 do
      p i at@ if p i place-col p i place-row at-cell p art-piece then
   loop ;

( ---- The lights ---- )
: draw-light {: col row :}   ( col row -- )
   hints if
      col row target case
        1 of col row at-cell col row move-rank move-colour art-corners endof
        2 of col row at-cell col row move-rank move-colour art-spot endof
      endcase
   then ;
: draw-lights ( -- )   3 0 do 8 0 do i j draw-light loop loop ;
: draw-cursor ( -- )   cursor? if kbd-col kbd-row at-cell art-cursor then ;
: draw-last ( -- )   \ where the last piece came
   last-to 0< last-to out-place = or if exit then
   last-side last-to place-col  last-side last-to place-row  at-cell
   last-col art-mark ;

: .side ( p x y -- )
   rot 0> if s" WHITE" else s" BLACK" then  2swap say ;

( ---- The dice ---- )
create num 4 allot
: draw-die {: i :}
   i die-place art-here
   hints to die-dot  dice-mask i rshift 1 and  i art-die ;
: beside-dice ( -- x y )   \ after the last die, or under it
   dice# 1- die-place  tall if 24 + else swap 30 + swap 12 - then ;
: draw-value {: | x y :}
   beside-dice to y to x
   dice-mask mask>die [char] 0 + num c!
   3 to tscale  head-col color  num 1  x tall if 5 - then  y say
   tall 0= if
      die-owner on-top? if y 8 - to y then   \ clear of "IN"
      2 to tscale  dim-col color
      dice-owner x 18 + y .side  s" ROLLED" x 18 + y 14 + say
   then ;
: ask? ( -- f )   need-roll?  computer-turn? 0=  and ;
: draw-ask {: | x y :}   \ ROLL: at the empty place when the dice are across
   side to die-owner
   tall if 0 die-place drop 16 - to x  board-y 187 + to y
   else 34 to x  die-owner on-top? if 70 else 278 then to y then
   2 to tscale  head-col color  s" ROLL" x y say ;
: draw-mine {: | x y :}   \ ROLL beside the dice already there
   beside-dice to y to x
   2 to tscale  head-col color
   s" ROLL"  x tall if 16 - y else y 8 + then  say ;
: draw-dice
   dice-owner to die-owner
   dice# 0 do i draw-die loop
   ask? dice-owner side = and if draw-mine exit then
   dice-side if draw-value then
   ask? if draw-ask then ;
: on-dice-of? {: x y p | hit :}   ( x y p -- f )
   p to die-owner  0 to hit
   dice# 0 do
     i die-place y - abs 24 <=  swap x - abs 22 <= and if -1 to hit then
   loop
   hit ;
: on-dice? ( x y -- f )   \ the dice shown, or the place of the side to play
   2dup dice-owner on-dice-of? if 2drop -1 exit then  side on-dice-of? ;

( ---- The words around ---- )
: draw-status ( -- )
   2 to tscale
   outcome if
      head-col color  outcome 1 = if 1 else -1 then 8 6 .side  s" WINS!" 56 6 say exit
   then
   head-col color  side 8 6 .side
   stuck? if   \ why the turn is lost: it stays until a click
      warn-col color  s" CANNOT MOVE" 56 6 say
      die [char] 0 + num c!
      s" ROLLED" 8 20 say  num 1 64 20 say  s" - CLICK" 80 20 say  exit
   then
   computer-turn? if s" THINKS" 56 6 say exit then
   die 0< if s" TO ROLL" 56 6 say
   else s" TO MOVE" 56 6 say then ;
: draw-lost ( -- )
   last-lost 0= if exit then
   2 to tscale
   warn-col color
   last-lost 8 20 .side  s" LOST THE TURN" 56 20 say ;
create level-text 8 allot
: level-line ( -- a n )
   s" LEVEL " level-text swap move  level [char] 0 + level-text 6 + c!  level-text 7 ;
create game-text 16 chars allot
: game-line ( -- a n )
   s" G " game-text swap move  rules-name >r game-text 2 + r@ move  game-text r> 2 + ;
0 value key#
: key-line ( a n -- )   \ the next line of the panel
   tall if key# 3 mod panel-col * 4 +  key# 3 / panel-step * panel-y +
   else panel-x  key# panel-step * panel-y + then
   say  key# 1+ to key# ;
: draw-panel ( -- )
   2 to tscale
   tall 0= if
      head-col color  s" UR" panel-x 40 say
      txt-col color
      computer if s" YOU:" panel-x 56 say  computer negate panel-x 68 .side
      else s" TWO" panel-x 56 say  s" PLAYERS" panel-x 68 say then
      level-line panel-x 82 say
   then
   dim-col color  0 to key#
   s" SPACE ROLL" key-line   s" N NEW" key-line   s" U UNDO" key-line
   s" R RULES" key-line   s" O OPTIONS" key-line
   tall 0= if game-line key-line  s" ESC QUIT" key-line then
   tall if txt-col color level-line key-line then ;


:noname ( a n x y rgb -- )   color  2 to tscale  say ; is art-text
: footer ( a n -- )   dim-col color  2 to tscale  8 scr-h 14 -  say ;
: draw-rules ( -- )
   bg-col color cls
   showing 1 = if
      scr-w txt-col 2 intro-page  s" CLICK FOR THE RULES" footer
   else
      scr-w  scr-h 14 -  txt-col 2 rules-page  rules-footer$ footer
   then
   flip ;

: draw-board ( -- )
   board-x 2*  board-y 2*  sq-size 2*  art-frame
   3 0 do 8 0 do i j on-board? if i j draw-square then loop loop ;
: centred ( a n x y -- )   >r over 4 * - r> say ;
: pbox ( x y w h -- )   2* >r 2* >r 2* swap 2* swap r> r> box ;
: ask-x ( -- n )   scr-w 2/ ;
: ask-y ( -- n )   scr-h 2/ ;
: draw-question ( -- )   \ over the board: yes or no
   asking 0= if exit then
   head-col color  ask-x 114 -  ask-y 42 -  228 84 pbox
   bg-col color    ask-x 112 -  ask-y 40 -  224 80 pbox
   head-col color  2 to tscale  question ask-x ask-y 28 - centred
   ask-pick if
      gold-col color  ask-pick 1 = if ask-x 96 - else ask-x 12 + then  ask-y 4 -  84 36 pbox
   then
   dim-col color   ask-x 92 -  ask-y 76 28 pbox   ask-x 16 +  ask-y 76 28 pbox
   bg-col color    s" YES" ask-x 54 -  ask-y 9 +  centred   s" NO" ask-x 54 +  ask-y 9 +  centred ;
: question-click {: x y :}   ( x y -- )   \ elsewhere: the question stays
   y ask-y < y ask-y 28 + > or if exit then
   x ask-x 92 - < 0=  x ask-x 16 - > 0=  and if -1 answer exit then
   x ask-x 16 + < 0=  x ask-x 92 + > 0=  and if 0 answer then ;
( ---- The options, over the board: what the panel leaves out ---- )
0 value menu-open   0 value menu-sel
10 constant menu-rows   18 constant menu-step   184 constant menu-w
: menu-x ( -- x )   scr-w menu-w - 2/ ;
: menu-y ( -- y )   scr-h menu-rows menu-step * - 24 - 2/ ;
: menu-row-y ( i -- y )   menu-step * menu-y 22 + + ;
create menu-text 24 allot   0 value menu-len
: menu+ ( a n -- )   menu-text menu-len + swap dup +to menu-len cmove ;
: menu-join ( a n b m -- a' n' )   0 to menu-len  2swap menu+ menu+  menu-text menu-len ;
: on-off ( f -- a n )   if s" ON" else s" OFF" then ;
: menu-label ( i -- a n )
   case
      0 of s" PLAYERS: " computer if s" ONE" else s" TWO" then menu-join endof
      1 of s" CHANGE SIDES" endof
      2 of level-line endof
      3 of s" LIGHTS: " hints on-off menu-join endof
      4 of s" MIRROR: " mirrored on-off menu-join endof
      5 of s" OTHER BOARD" endof
      6 of s" PANEL: " tall if s" BELOW" else s" BESIDE" then menu-join endof
      7 of s" RULES: " rules-name menu-join endof
      8 of s" HOW TO PLAY" endof
      9 of s" CLOSE" endof
      s" " rot
   endcase ;
: menu-line {: i :}
   i menu-sel = if
      gold-col color  menu-x 4 +  i menu-row-y 4 -  menu-w 8 -  menu-step  pbox
      bg-col color
   else txt-col color then
   i menu-label  menu-x 12 +  i menu-row-y  say ;
: draw-menu ( -- )
   menu-open 0= if exit then
   2 to tscale
   head-col color  menu-x 2 -  menu-y 2 -  menu-w 4 +  menu-rows menu-step * 28 +  pbox
   bg-col color    menu-x  menu-y  menu-w  menu-rows menu-step * 24 +  pbox
   head-col color  s" OPTIONS"  menu-x 12 +  menu-y 6 +  say
   menu-rows 0 do i menu-line loop ;

: draw-all ( -- )
   0 to dirty
   showing if draw-rules exit then
   bg-col color cls
   draw-board  1 draw-boxes  -1 draw-boxes
   1 draw-pieces  -1 draw-pieces  draw-last  draw-lights  draw-cursor
   draw-dice  draw-status  draw-lost  draw-panel  draw-menu  draw-question  flip ;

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
: gfx-changed ( -- )   asking if 0 to showing then  -1 to dirty  0 to due ;
' gfx-changed is changed

( ---- Keys and the mouse ---- )
create was 256 allot   was 256 erase
: just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
: human-roll ( -- )
   stuck? if pass-turn exit then
   computer-turn? 0= if roll-it then ;
: show-rules ( -- )   1 to showing -1 to dirty ;
: next-page ( -- )   showing 1 = if 2 else 0 then to showing  -1 to dirty ;
: flip-hints ( -- )   hints 0= to hints -1 to dirty ;
: next-level ( -- )   level 4 mod 1+ to level -1 to dirty ;
: open-board ( -- )
   1 to zoom  scr-w 2*  scr-h 2*  screen  s" Royal Game of Ur" title  -1 to dirty ;
: held? ( -- f )   LEFT-BUTTON pressed?  [char] p pressed? or  32 pressed? or  key-enter pressed? or ;
: released ( -- )   \ a screen opened anew never sees the release
   begin events held? while 10 delay repeat ;
: mirror-board ( -- )   mirrored 0= to mirrored  -1 to dirty ;
: turn-board ( -- )   released  tall 0= to tall  open-board ;
: other-board ( -- )   next-style  -1 to dirty ;
: menu-show ( -- )   -1 to menu-open  0 to menu-sel  -1 to dirty ;
: menu-hide ( -- )   0 to menu-open  -1 to dirty ;
: menu-take ( i -- )   \ the questions and the pages come after the menu has gone
   -1 to dirty
   case
      0 of menu-hide ask-two endof
      1 of menu-hide ask-sides endof
      2 of next-level endof
      3 of flip-hints endof
      4 of mirror-board endof
      5 of other-board endof
      6 of menu-hide turn-board endof
      7 of menu-hide ask-next-rules endof
      8 of menu-hide show-rules endof
      9 of menu-hide endof
   endcase ;
: menu-move ( step -- )   menu-sel + menu-rows + menu-rows mod to menu-sel  -1 to dirty ;
: menu-click {: x y :}   ( x y -- )   \ outside the menu, it closes
   x menu-x < x menu-x menu-w + >= or  y menu-y < or
   y menu-rows menu-row-y 4 - >= or if menu-hide exit then
   menu-rows 0 do
      y i menu-row-y 4 - >=  y i menu-row-y 4 - menu-step + < and
      if i to menu-sel  i menu-take  unloop exit then
   loop ;
: menu-keys ( -- )
   key-up just if -1 menu-move then
   key-down just if 1 menu-move then
   32 just  key-enter just or if menu-sel menu-take then
   [char] o just if menu-hide then
   LEFT-BUTTON just if mouse-x 2/ mouse-y 2/ menu-click then ;
: panel-key ( k -- )   \ the key line k of the panel
   case
     0 of human-roll endof
     1 of ask-new endof
     2 of take-back endof
     3 of show-rules endof
     4 of menu-show endof
     5 of tall if next-level else ask-next-rules then endof   \ upright: the level
   endcase ;
: panel-click {: x y | row :}
   y panel-y 4 - < if
      tall 0= y 76 >= and if next-level then exit
   then
   y panel-y 4 - - panel-step / to row
   tall if x panel-col / 2 min  row 3 * +
   else row then
   panel-key ;
: click-at {: x y | sx sy col row :}
   kbd-off
   x y on-dice? if human-roll exit then
   tall if y panel-y 4 - >= else x panel-x 4 - >= then
   if x y panel-click exit then
   stuck? if pass-turn exit then   \ a click anywhere else
   x board-x < y board-y < or if exit then
   x board-x - sq-size /  to sx   y board-y - sq-size /  to sy
   sx sy cell-at to row to col
   col 8 <  row 3 < and  if col row click-cell then ;
: space-play ( -- )   kbd-play 0= if human-roll then ;
: arrow-keys ( -- )
   key-left just if -1 0 cursor-move then
   key-right just if 1 0 cursor-move then
   key-up just if 0 -1 cursor-move then
   key-down just if 0 1 cursor-move then ;
: handle-keys ( -- )
   asking if   \ only the answer is heard
      [char] y just if -1 answer exit then
      [char] n just if 0 answer exit then
      key-left just if -1 ask-arrow then
      key-right just if 0 ask-arrow then
      32 just if ask-space exit then
      LEFT-BUTTON just if mouse-x 2/ mouse-y 2/ question-click then
      exit
   then
   menu-open if menu-keys exit then
   showing if
      [char] r just  32 just or  LEFT-BUTTON just or
      if next-page then exit
   then
   [char] o just if menu-show then
   [char] r just if show-rules then
   [char] h just if flip-hints then
   [char] b just if other-board then
   [char] g just if ask-next-rules then
   [char] p just if turn-board then
   [char] m just if mirror-board then
   [char] n just if ask-new then
   [char] u just if take-back then
   [char] f just if ask-sides then
   [char] t just if ask-two then
   5 1 do [char] 0 i + just if i to level -1 to dirty then loop
   arrow-keys
   32 just if space-play then
   LEFT-BUTTON just if mouse-x 2/ mouse-y 2/ click-at then ;
: ur-tick ( -- )   \ the turns that need nobody, one step at a time
   auto? 0= showing or if 0 to due exit then
   due 0= if ms-ticks pause-ms + to due exit then
   ms-ticks due < if exit then
   0 to due  auto-step ;
0 value drawn-at
: ur-frame ( -- )
   events
   key-esc pressed? if
      asking if 0 answer 300 delay else
      menu-open if menu-hide 300 delay else
      showing if 0 to showing -1 to dirty 300 delay else quit! then then then
   then
   handle-keys  ur-tick
   dirty  ms-ticks drawn-at - 1000 >=  or   \ each second too: a window resized
   if draw-all  ms-ticks to drawn-at else 20 delay then ;
: run ( -- )   begin ur-frame quit? until close-screen ;

[defined] ur-no-run [if] [else]
ms-ticks ur-seed !
open-board
restart
run
script-bye
[then]

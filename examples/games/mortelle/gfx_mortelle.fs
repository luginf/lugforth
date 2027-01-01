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

\ Mortelle (https://alephnetarchive.org/mortelle, "COPYRIGHT (C) 1958 HECATE SOFTWARE",
\ listed there as abandonware: see NOTICE) with SDL2, against the computer: the engine of mortelle.fs, the
\ game of mortelle_play.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/mortelle/gfx_mortelle.fs
\ Click one of your pieces: the cells it can go to light up (a dot: a step, a
\ red ring: a piece taken, an orange ring: a Structure destroyed). A Mason beside
\ its Monarch can also build: press b, right-click, or click the Mason again, and
\ the cells where it can build light up (a square). Whoever has more Structures
\ when a Monarch falls wins. The rules are in README.md.
\   n  a new game        u  take back your move     f  change sides
\   1 to 6  the level    t  two players, or against the computer again
\   b  walk or build (the chosen Mason)    h  show or hide the lights
\   c  black and white (the default) or colors
\   r  the rules (r, space, esc or a click closes them)
\   o  the options (arrows, space or enter, esc)    p  the panel below or beside
\   esc  quit
\ The panel has NEW, UNDO and OPTIONS (board_menu.fs).

include mortelle.fs
include mortelle_play.fs
gfx
include ../board_menu.fs

330 212 212 160 bm-layout   \ flat window, where its panel starts, and its height when below
232 to bm-bw   \ upright: wide enough for the rules
101 constant board-cx   106 constant board-cy      \ the middle of the board
0 value felt   0 value felt2   0 value last-col   0 value struct-col
0 value red-col   0 value red-dark   0 value red-light
0 value blue-col  0 value blue-dark  0 value blue-light
0 value bg-col   0 value panel-col   0 value txt-col   0 value head-col
0 value dim-col  0 value hint-col    0 value take-col  0 value kill-col
0 value sel-col  0 value warn-col    0 value brick-col
-1 value mono          \ black and white, outlined (the look of the 1958 original), or colors
: apply-style ( -- )
   mono if
      $b4b4b4 to felt  $9c9c9c to felt2  $000000 to last-col  $d8d8d8 to struct-col
      $f8f8f8 to red-col  $000000 to red-dark  $808080 to red-light
      $000000 to blue-col  $f8f8f8 to blue-dark  $808080 to blue-light
      $000000 to bg-col  $000000 to panel-col  $ffffff to txt-col  $ffffff to head-col
      $a0a0a0 to dim-col  $000000 to hint-col  $000000 to take-col  $000000 to kill-col
      $ffffff to sel-col  $ffffff to warn-col  $000000 to brick-col
   else
      $2a3a4a to felt  $243342 to felt2  $e8e04a to last-col  $d09040 to struct-col
      $e04838 to red-col  $a02818 to red-dark  $ffb0a0 to red-light
      $3c7cd8 to blue-col  $1c4c98 to blue-dark  $a8c8ff to blue-light
      $202028 to bg-col  $303040 to panel-col  $ffffff to txt-col  $f0e070 to head-col
      $9090a0 to dim-col  $c8f0c8 to hint-col  $ff6050 to take-col  $ffa030 to kill-col
      $ffffff to sel-col  $ff9080 to warn-col  $705840 to brick-col
   then ;
apply-style
22 constant sq-size

-1 value dirty         \ something to draw again
0 value thinking       \ the computer is about to think: the screen says so first
0 value showing       \ the rules are on the screen
-1 value hints         \ the lights of the cells that can be reached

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
: gfx-center ( n -- x y )
   dup cell-col@ sq-size * board-cx +   swap cell-row@ sq-size * board-cy + ;
' gfx-center is cell-xy
: cell-at-xy ( x y -- n )   11 nearest-cell ;

( ---- The pieces: drawn with boxes and discs, in the color of the side ---- )
: shades ( p -- main dark light )
   0> if red-col red-dark red-light else blue-col blue-dark blue-light then ;
: draw-monarch {: x y main dark light :}   \ a crown
   main color  x 5 - y 1 + 11 4 box   x 5 - y 4 - 2 5 box   x 1 - y 5 - 3 6 box   x 4 + y 4 - 2 5 box
   dark color  x 5 - y 5 + 11 1 box
   light color  x y 2 + 1 1 box   x 5 - y 4 - 2 1 box   x y 5 - 1 1 box   x 4 + y 4 - 2 1 box ;
: draw-monster {: x y main dark light :}   \ a round head with horns
   main color  x y 1 + 5 disc   x 5 - y 5 - 2 3 box   x 4 + y 5 - 2 3 box
   light color  x 3 - y 1 - 2 2 box   x 2 + y 1 - 2 2 box
   dark color  x 2 - y 3 + 5 hline ;
: draw-mason {: x y main dark light :}   \ a builder: a hard hat over a body with a trowel
   main color  x y 1 - 5 disc   x 6 - y 1 + 13 2 box   x 4 - y 3 + 9 3 box
   light color  x 2 - y 3 - 2 2 box
   dark color  x 6 - y 1 + 13 hline   x y 3 + 1 3 box   x 5 + y 3 - 1 6 box   x 4 + y 3 - 3 1 box ;
: draw-minister {: x y main dark light :}   \ a pointed hat on a robe
   main color  6 0 do  x i - y 5 - i + i 2* 1+ 1 box  loop
   x 3 - y 1 + 7 4 box
   dark color  x 3 - y 5 + 7 1 box
   light color  x y 3 - 1 1 box ;
0 value sm   0 value sd
: draw-structure {: x y p :}   \ a wall of bricks, with the color of its builder as a frame
   mono if
      p shades drop to sd to sm
      sd color  x 7 - y 7 - 15 15 box
      sm color  x 6 - y 6 - 13 13 box
      sd color  x 6 - y 2 - 13 hline  x 6 - y 2 + 13 hline  x 6 - y 4 + 13 hline
      x y 6 - 1 4 box  x 3 - y 2 - 1 4 box  x 3 + y 2 + 1 4 box  x y 4 + 1 3 box
      exit
   then
   p shades drop drop  color  x 7 - y 7 - 15 15 box
   struct-col color  x 6 - y 6 - 13 13 box
   brick-col color  x 6 - y 2 - 13 hline  x 6 - y 2 + 13 hline  x 6 - y 4 + 13 hline
   x y 6 - 1 4 box  x 3 - y 2 - 1 4 box  x 3 + y 2 + 1 4 box  x y 4 + 1 3 box ;
: draw-body {: x y v main dark light :}
   x y main dark light
   v abs case
     1 of draw-monarch endof
     2 of draw-monster endof
     3 of draw-mason endof
     4 of draw-minister endof
     >r 2drop 2drop 2drop r>
   endcase ;
: draw-piece ( v x y -- )
   rot {: x y v :}
   v abs 5 = if x y v 0> if 1 else -1 then draw-structure exit then
   mono if   \ an outline in the dark color of the side: the body drawn around, in one color
      v shades drop to sd drop
      x 1 - y v sd dup dup draw-body   x 1 + y v sd dup dup draw-body
      x y 1 - v sd dup dup draw-body   x y 1 + v sd dup dup draw-body
   then
   x y v v shades draw-body ;

( ---- The board ---- )
: draw-cell ( n -- )
   dup dup cell-col@ swap cell-row@ + 1 and if felt2 else felt then color
   gfx-center swap sq-size 2/ - swap sq-size 2/ - sq-size 1- sq-size 1- box ;
: lit-kind ( n -- k )   \ the cell the chosen piece can go to, when the lights are on
   hints computer-turn? 0= and outcome 0= and if target-kind else drop 0 then ;
: frame ( x y -- )   \ the outline of a square of 13 pixels
   {: x y :}
   x 6 - y 6 - 13 hline   x 6 - y 6 + 13 hline   x 6 - y 6 - 1 13 box   x 6 + y 6 - 1 13 box ;
: draw-mark ( n -- )   \ what stands on the cell, and the marks
   dup square@ ?dup if over gfx-center draw-piece then
   dup selected = if sel-col color  dup gfx-center 10 circle
      mono if $000000 color  dup gfx-center 9 circle  dup gfx-center 11 circle then then
   dup last-cell? if last-col color  dup gfx-center swap 8 - swap 8 - 3 3 box then
   dup last-from = if last-col color  dup gfx-center 3 circle then
   dup lit-kind case
      1 of hint-col color  dup gfx-center 3 disc endof
      2 of take-col color  dup gfx-center 8 circle  dup gfx-center 7 circle endof
      3 of kill-col color  dup gfx-center 8 circle  dup gfx-center 5 circle endof
      4 of hint-col color  dup gfx-center frame endof
      drop 0
   endcase  drop ;

( ---- The panel ---- )
: .color ( color -- )   0> mono if if s" WHITE" else s" BLACK" then exit then
   if s" RED" else s" BLUE" then ;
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
create count-text 24 allot   0 value count#
: ct+ ( a n -- )   dup >r  count-text count# + swap move  r> count# + to count# ;
: ct-n ( n -- )   s>d <# #s #> ct+ ;
: counts ( -- )   \ the Structures of each side
   0 to count#  mono if s" WHT " else s" RED " then ct+ 1 structs@ ct-n  mono if s"  BLK " else s"  BLU " then ct+ -1 structs@ ct-n
   count-text count# pline ;
: draw-panel ( -- )
   panel-col bm-background
   txt-col color  12 bm-text-y to text-y
   s" MORTELLE" pline
   computer if s" YOU:" pline computer negate .color pline else s" TWO PLAYERS" pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  gap
   head-col color .status
   txt-col color s" STRUCTURES" pline counts
   building if gap head-col color s" BUILDING" pline then
   passed if gap warn-col color passed .color pline s" PASSES" pline then
   bm-buttons ;
: rl ( a n -- )   8 text-y say  8 +to text-y ;
: rl2 ( a n -- )   txt-col color  28 text-y say  8 +to text-y ;     \ beside a drawing
0 value icon-y
: icon ( v -- )   text-y to icon-y  14 text-y 7 + draw-piece ;
: after ( -- )   icon-y 17 + text-y max 3 + to text-y ;   \ room for the drawing
: draw-rules ( -- )   \ the rules on a plain screen, in the font of the panel
   bg-col color cls  1 to tscale  6 to text-y
   head-col color s" RULES OF MORTELLE" rl  2 +to text-y
   txt-col color
   s" BOARD OF 41 CELLS. THE PIECES OF THE BOTTOM PLAY FIRST." rl  4 +to text-y
   1 icon  s" MONARCH: 1 STEP IN ANY DIRECTION." rl2
   s" TAKES NOTHING. IF IT IS TAKEN THE GAME ENDS." rl2  after
   2 icon  s" MONSTER: 1 STEP DIAGONALLY. TAKES A PIECE" rl2
   s" OR DESTROYS ANY STRUCTURE (EVEN ITS OWN)." rl2  after
   3 icon  s" MASON: 1 STEP OR TAKES DIAGONALLY. BUILDS ON" rl2
   s" AN EMPTY NEIGHBOR IF ITS MONARCH IS NEXT TO IT." rl2  after
   4 icon  s" MINISTER: 1 OR 2 CELLS IN ANY DIRECTION." rl2
   s" JUMPS OVER ANYTHING. LANDS ON AN EMPTY CELL OR" rl2
   s" AN ENEMY. NEVER ON A STRUCTURE." rl2  after
   5 icon  s" STRUCTURE: A WALL. WHEN A MONARCH FALLS" rl2
   s" THE SIDE WITH MORE STRUCTURES WINS. A TIE:" rl2
   s" THE ONE WHO TOOK THE MONARCH WINS." rl2  after
   s" NO MOVE: THE SIDE PASSES. IF NEITHER CAN MOVE OR AFTER" rl
   s" 200 PLIES THE STRUCTURES DECIDE. A TIE IS A DRAW." rl
   dim-col color  4 +to text-y  s" R  BACK TO THE GAME" rl
   2 to tscale  flip ;
: draw-all ( -- )
   showing if draw-rules 0 to dirty exit then
   bg-col color cls
   cells# 0 do i draw-cell loop
   cells# 0 do i draw-mark loop
   draw-panel bm-draw flip  0 to dirty ;

( ---- Sounds ---- )
: end-sound ( -- )
   outcome 3 = if s" t120 o4 l8 e d c4" play exit then
   outcome 1 = computer -1 = and  outcome 2 = computer 1 = and or if s" t150 o4 l8 c e g >c4" play exit then   \ you won
   computer 0= if s" t150 o4 l8 c e g >c4" play exit then
   s" t90 o3 l4 g e c2" play ;
: gfx-moved ( kind -- )   \ a step, a piece taken, a Structure destroyed, a building, a Monarch taken
   3 wave
   case
      1 of 320 60 drum-hit endof
      2 of 180 200 drum-hit endof
      3 of 130 300 drum-hit endof
      4 of 520 120 drum-hit endof
      5 of 90 400 drum-hit endof
   endcase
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
6 to bm-levels
: game-under-way? ( -- f )   last-m 0< 0= outcome 0= and ;
' game-under-way? is bm-under-way?
: game-redraw ( -- )   -1 to dirty ;
' game-redraw is bm-redraw
: open-window ( -- )   bm-zoom to zoom  w h screen  s" Mortelle" title  -1 to dirty ;
' open-window is bm-open-window
: game-extra-label ( i -- a n )
   case
      0 of s" RULES" endof
      1 of
   s" LIGHTS: " hints if s" ON" else s" OFF" then bm-join endof
      2 of s" BUILD: " building if s" ON" else s" OFF" then bm-join endof
      3 of s" STYLE: " mono if s" MONO" else s" COLOUR" then bm-join endof
      s" " rot
   endcase ;
' game-extra-label is bm-extra-label
: change-style ( -- )   mono 0= to mono apply-style  -1 to dirty ;
: game-extra ( i -- )
   case
      0 of bm-hide -1 to showing endof
      1 of hints 0= to hints endof
      2 of bm-hide toggle-build endof
      3 of change-style endof
   endcase ;
' game-extra is bm-extra
4 to bm-extras

( ---- Keys and the mouse ---- )
: handle-keys ( -- )
   showing if
      [char] r just  32 just or  LEFT-BUTTON just or  RIGHT-BUTTON just or
      if 0 to showing -1 to dirty then exit
   then
   [char] r just if -1 to showing -1 to dirty then
   [char] h just if hints 0= to hints -1 to dirty then
   bm-keys
   [char] b just if toggle-build then
   [char] c just if change-style then
   RIGHT-BUTTON just if toggle-build then
   LEFT-BUTTON just if bm-button-click 0= if mouse-x mouse-y cell-at-xy click then then ;

: step ( -- )
   events
   bm-open if bm-menu-keys  dirty showing 0= and if draw-all else 20 delay then exit then
   key-esc just if showing if 0 to showing -1 to dirty else quit! then then
   handle-keys
   thinking if think-now exit then   \ the screen says THINKING meanwhile
   computer-turn? if -1 to thinking -1 to dirty then
   dirty if draw-all else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] mortelle-no-run [if] [else]
ms-ticks mortelle-seed !
restart
open-window
run
script-bye
[then]

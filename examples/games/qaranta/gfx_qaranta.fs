#! /usr/bin/env lugforth

\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ QARANTA, its rules and its pieces: (c) 2026 Steve Gardner (explaya),
\ https://qarantagame.itch.io/qaranta. This port (the whole folder
\ examples/games/qaranta) is under the same licence as the rules, the
\ Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC
\ 4.0): https://creativecommons.org/licenses/by-nc/4.0/
\ Share and adapt it with attribution, never for a commercial purpose.

\ QARANTA with SDL2, against the computer: the engine of qaranta.fs, the game of
\ qaranta_play.fs, sounds made by gfx (only libSDL2 is needed).
\   lugforth examples/games/qaranta/gfx_qaranta.fs
\ Click a piece, then the square where it goes (the dots show them). The dots under
\ a piece are the moves it has left; a square it leaves collapses for good.
\   n  a new game        u  take back your move     f  change sides
\   1 to 5  the level    t  two players, or against the computer again
\   o  the options (arrows, space or enter, esc)    p  the panel below or beside
\   esc  quit
\ The panel has NEW, UNDO and OPTIONS (board_menu.fs).

include qaranta.fs
include qaranta_play.fs
gfx
include ../board_menu.fs

28 constant sq-size
8 constant board-x   8 constant board-y
372 240 244 150 bm-layout   \ flat window, where its panel starts, and its height when below
$f0d9b5 constant light   $b58863 constant dark
$f6f669 constant chosen  $aaa23a constant last-dark   $d8c860 constant last-light
$1e1e22 constant void-color   $5a4a30 constant void-last   $101012 constant void-hole
$f0a818 constant last-frame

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
   dup [char] + = if drop 1488 exit then
   dup 32 91 within if 32 - cells font35 + @ else drop 0 then ;
0 value tx   0 value ty   2 value tscale   0 value gx   0 value gy
: glyph-at ( bits x y -- )
   to gy to gx
   5 0 do 3 0 do
     dup 14 j 3 * - i - rshift 1 and if
       gx i tscale * +  gy j tscale * +  tscale tscale box
     then
   loop loop drop ;
: say ( a n x y -- )   to ty to tx
   0 ?do dup i + c@ glyph tx ty glyph-at  tscale 4 * +to tx loop drop ;
0 value text-y
: pline ( a n -- )   panel-x text-y say  tscale 6 * 2 + +to text-y ;
: gap ( -- )   tscale 4 * +to text-y ;

( ---- The pieces ---- )
: ink-of ( p -- rgb )   piece-side if $78b4ff else $c02828 then ;
: body-of ( p -- rgb )   piece-side if $26262e else $f4efe2 then ;
: rim-of ( p -- rgb )   piece-side if $9a9a9a else $6a6a6a then ;
: fat-line {: a b c d :}   \ a stroke 2 pixels thick
   a b c d line  a 1+ b c 1+ d line ;
0 value tcx   0 value tcy   0 value tup
: tri ( cx cy up -- )   \ a filled triangle of 9 rows, centred on cx cy
   to tup  to tcy to tcx
   9 0 do
      tup if i else 8 i - then 2/
      tcx over -  tcy 4 - i +  rot 2* 1+ hline
   loop ;
: symbol {: k up cx cy :}   \ the shape of a piece, in the ink already chosen
   k case
     0 of cx 6 - cy 1- 13 3 box  cx 1- cy 6 - 3 13 box endof          \ Diamond: +
     1 of cx cy up tri endof                                          \ Triangle
     2 of cx 5 - cy 5 - cx 5 + cy 5 + fat-line                        \ Square: x
          cx 5 - cy 5 + cx 5 + cy 5 - fat-line endof
     3 of cx cy 6 circle  cx cy 5 circle endof                        \ Circle: o
   endcase ;
: pips {: p x y :}   \ the moves left, a dot each, under the piece
   p stamina-left  7 0 do
      dup i > if p ink-of else $808088 then color
      x 3 + i 3 * +  y sq-size 5 - + 2 2 box
   loop drop ;
: draw-piece {: p x y | cx cy up :}
   x sq-size 2/ + to cx   y sq-size 2/ 2 - + to cy
   p piece-side 0= flipped 0= = to up   \ forward: up the screen for the side below
   p rim-of color cx cy 11 disc
   p body-of color cx cy 10 disc
   p ink-of color  p piece-kind up cx cy symbol
   p x y pips ;

( ---- The board ---- )
: corner ( sq -- x y )   sq-size >screen  board-y + swap board-x + swap ;
: light? ( sq -- f )   8 /mod + 1 and 0= ;
: square-color ( sq -- rgb )
   dup piece-at dup 0< 0= swap selected = and if drop chosen exit then   \ selected: a piece, not a square
   dup last-square? if light? if last-light else last-dark then exit then
   light? if light else dark then ;
: draw-void ( sq -- )
   dup corner  rot last-square? if void-last else void-color then color
   2dup sq-size sq-size box
   void-hole color  swap sq-size 8 / + swap sq-size 8 / + sq-size 3 4 */ dup box ;
: draw-square ( sq -- )
   dup void? if draw-void exit then
   dup square-color color  dup corner sq-size sq-size box
   dup piece-at dup 0< if drop else over corner draw-piece then
   dup target? if $405040 color  corner swap sq-size 2/ + swap sq-size 2/ + 3 disc
   else drop then ;
: draw-frame ( sq -- )   \ where the last move left and arrived
   corner  last-frame color  2dup sq-size 1 box  2dup sq-size 1- + sq-size 1 box
   2dup 1 sq-size box  swap sq-size 1- + swap 1 sq-size box ;
: draw-board ( -- )
   light color  board-x board-y sq-size 8 * dup box
   64 0 do i draw-square loop
   last-move if last-move m-from draw-frame  last-move m-to draw-frame then ;

( ---- The panel ---- )
: .side ( s -- )   if s" BLACK" else s" WHITE" then ;
create level-text 8 allot
: .status ( -- )
   outcome if
     side 1 xor .side pline s" WINS" pline
   else
     thinking if s" THINKING" pline else side .side pline s" TO PLAY" pline then
   then ;
: draw-panel ( -- )
   $303040 bm-background
   white color  12 bm-text-y to text-y
   computer 0< if s" TWO PLAYERS" pline else s" YOU:" pline computer 1 xor .side pline then
   s" LEVEL " level-text swap move  [char] 0 level + level-text 6 + c!
   level-text 7 pline  gap
   $f0e070 color .status
   last-move if gap $a0c0ff color last-move move>s pline then
   1 to tscale  $9090a0 color
   s" RULES (C) STEVE GARDNER" panel-x  tall if h 44 - else h 90 - then  say
   s" CC BY-NC 4.0" panel-x  tall if h 36 - else h 82 - then  say
   2 to tscale
   bm-buttons ;
: draw-all ( -- )
   $202028 color cls  draw-board draw-panel bm-draw flip  0 to dirty ;

( ---- Sounds ---- )
: end-sound ( -- )
   side 1 xor computer = if s" t90 o3 l4 g e c2" play exit then   \ the computer won
   s" t150 o4 l8 c e g >c4" play ;
: gfx-moved ( -- )
   4 wave 520 40 beep
   outcome if end-sound then ;
' gfx-moved is moved
: gfx-changed ( -- )   -1 to dirty ;
' gfx-changed is changed
: think-now ( -- )   computer-plays  0 to thinking  -1 to dirty ;


( ---- What board_menu.fs asks ---- )
' say is bm-say
: game-computer? ( -- f )   computer 0< 0= ;
' game-computer? is bm-computer?
' two-players is bm-players
' change-sides is bm-sides
' restart is bm-new
' take-back is bm-undo
: game-level@ ( -- n )   level ;
: game-level! ( n -- )   to level ;
' game-level@ is bm-level@   ' game-level! is bm-level!
5 to bm-levels
: game-under-way? ( -- f )   last-move 0<> outcome 0= and ;
' game-under-way? is bm-under-way?
: game-redraw ( -- )   -1 to dirty ;
' game-redraw is bm-redraw
: open-window ( -- )   bm-zoom to zoom  w h screen  s" QARANTA" title  -1 to dirty ;
' open-window is bm-open-window

( ---- Keys and the mouse ---- )
: handle-keys ( -- )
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

[defined] qaranta-no-run [if] [else]
ms-ticks qaranta-seed !
restart
open-window
run
script-bye
[then]

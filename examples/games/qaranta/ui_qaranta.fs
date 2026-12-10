\ Copyright 2026 Luginfo10
\
\ QARANTA, its rules and its pieces: (c) 2026 Steve Gardner (explaya),
\ https://qarantagame.itch.io/qaranta. This port (the whole folder
\ examples/games/qaranta) is under the same licence as the rules, the
\ Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC
\ 4.0): https://creativecommons.org/licenses/by-nc/4.0/
\ Share and adapt it with attribution, never for a commercial purpose.

\ QARANTA in a window of the ui words (the browser, IUP on Linux and
\ Windows, Haiku), against the computer: the engine of qaranta.fs, the game
\ of qaranta_play.fs. This file only draws and listens.
\   lugforth examples/games/qaranta/ui_qaranta.fs
\   terminal.html?run=ui_qaranta.fs   (the web build)
\ Click a piece, then the square where it goes. The dots under a piece are
\ the moves it has left. Keys: n new, u undo, f sides, t two players,
\ 1 to 4 the level, c the next board (the menu Board, board_themes.fs).

ui

include qaranta.fs
include qaranta_play.fs
include ../board_themes.fs

56 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas

0 value w-status   0 value w-info   0 value w-stamina
0 value thinking

( ---- Drawing on the canvas ---- )
: layout ( -- )   \ the largest board in the canvas, at its middle
   ui-canvas-size  2dup min 8 / 1 max to sq-size
   sq-size 8 * - 2/ to board-y  sq-size 8 * - 2/ to board-x ;
: part ( n -- r )   sq-size 16 * * 72 / ;   \ n 72nds of a square, in sixteenths
0 value cx   0 value cy   \ the middle of the piece drawn, in sixteenths
: pt ( dx dy -- )   cy + swap cx + swap board-point ;
: bar {: x0 y0 x1 y1 ex ey -- :}   \ a stroke from x0 y0 to x1 y1, ex ey half its width
   0 to board-count
   x0 ex - y0 ey - pt  x0 ex + y0 ey + pt  x1 ex + y1 ey + pt  x1 ex - y1 ey - pt
   board-fill ;
: hbar ( h t -- )   \ a flat stroke
   0 to board-count  >r
   dup negate r@ negate pt  dup r@ negate pt  dup r@ pt  negate r> pt  board-fill ;
: vbar ( h t -- )   \ an upright one
   0 to board-count  >r
   r@ negate over negate pt  r@ over negate pt  r@ over pt  r> negate swap pt  board-fill ;
: triangle {: h up :}   \ pointing up, or down, centred on its middle
   0 to board-count
   up if 0 h negate pt  h h 3 4 */ pt  h negate h 3 4 */ pt
   else 0 h pt  h negate h -3 4 */ pt  h h -3 4 */ pt then
   board-fill ;
: symbol {: k up ink paper | h t :}   \ the shape of a piece, in the ink
   16 part to h   5 part to t   ink ui-ink
   k case
     0 of h t 2/ hbar  h t 2/ vbar endof                        \ Diamond: +
     1 of h 5 4 */ up triangle  paper ui-ink  h 9 16 */ up triangle endof
     2 of h 3 4 */ to h  t 3 8 */ to t                              \ Square: x
          h negate h negate h h t negate t bar  h negate h h h negate t t bar endof
     3 of cx cy h ink board-disc  cx cy h t - paper board-disc endof \ Circle: o
   endcase ;
: piece-colours ( p -- rim body ink )   \ white in red, black in blue
   piece-side if $9a9a9a $26262e $78b4ff else $6a6a6a $f4efe2 $c02828 then ;
: pips {: p x y | n ink :}   \ the moves left: a dot each, under the piece
   p stamina-left to n   p piece-colours to ink 2drop
   7 0 do
     x 16 * 15 i 7 * + part +  y 16 * 66 part +
     i n < if 3 part ink else 2 part $909090 then board-disc
   loop ;
: draw-piece {: p x y | rim body ink up :}
   p piece-colours to ink to body to rim
   x 16 * 36 part + to cx   y 16 * 32 part + to cy
   cx cy 28 part rim board-disc   cx cy 26 part body board-disc
   p piece-side 0= flipped 0= = to up   \ forward: up the screen for the side below
   p piece-kind up ink body symbol
   p x y pips ;
: draw-void {: sq x y :}   \ a square that has collapsed
   x y sq-size sq-size  sq last-square? if $5a4a30 else $1e1e22 then board-rect
   x sq-size 8 / +  y sq-size 8 / +  sq-size 3 4 */ dup $101012 board-rect ;
: draw-square {: sq | x y p :}
   sq sq-size >screen  board-y + to y  board-x + to x
   sq void? if sq x y draw-void exit then
   sq 8 /mod + 1 and 0= to p
   x y sq-size p board-square
   sq piece-at to p
   p 0< 0= if
     p selected = if x y sq-size sq-size chosen-color theme-color board-rect
     else sq last-square? if x y sq-size sq-size last-dark-color theme-color board-rect then
     then
     p x y draw-piece
   then
   sq target? if
     x 16 * 36 part +  y 16 * 36 part +  8 part  dot-color theme-color board-disc
   then ;
: draw-board ( -- )   64 0 do i draw-square loop ;

( ---- What the labels say ---- )
create text 100 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   100 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: char+text ( c -- )   text# 100 < if text text# + c!  text# 1+ to text# else drop then ;
: show ( w -- )   >r text text# r> ui-text! ;
: side+ ( s -- )   if s" Black" else s" White" then text+ ;
: status-line ( -- )   \ who plays, or the end of the game
   text0
   outcome if
     side 1 xor side+ s"  wins: " text+ side side+ s"  cannot move." text+
   else thinking if s" The computer thinks..." text+
   else side side+ s"  to play." text+ then then ;
: stamina-of ( s -- )   \ the moves left of each piece of a side
   dup side+ s" :" text+
   4 * dup 4 + swap do
     bl char+text  s" +^xo" drop i piece-kind + c@
     dup [char] ^ = i piece-side and if drop [char] v then char+text
     [char] 0 i stamina-left + char+text
   loop ;
: status ( -- )
   status-line w-status show
   text0
   computer 0< if s" Two players" text+ else s" You play " text+ computer 1 xor side+ then
   s" , level " text+  [char] 0 level + char+text
   last-move if s" . Last move: " text+ last-move move>s text+ then
   w-info show
   text0  0 stamina-of s"    " text+ 1 stamina-of  w-stamina show ;
: refresh ( -- )   layout ui-erase draw-board status ;

( ---- The computer: after the window has shown the last move ---- )
defer next-think
: think-step ( -- )
   computer-turn? if computer-plays then
   0 to thinking  refresh ;
' think-step is next-think
: ui-changed ( -- )
   computer-turn? thinking 0= and if -1 to thinking  100 ['] next-think ui-after then
   refresh ;
' ui-changed is changed
: ui-moved ( -- )   outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     ui-mouse board-y - swap board-x - swap  sq-size screen> click
   then ;
: level! ( n -- )   to level status ;
: level-1 1 level! ;   : level-2 2 level! ;   : level-3 3 level! ;   : level-4 4 level! ;
: theme! ( n -- )   to board-theme refresh ;
: next-theme ( -- )   board-theme 1+ board-themes mod theme! ;
: classic-board 0 theme! ;   : green-board 1 theme! ;   : blue-board 2 theme! ;
: slate-board 3 theme! ;   : walnut-board 4 theme! ;   : marble-board 5 theme! ;
: play-white thinking 0= if 0 play-as then ;
: play-black thinking 0= if 1 play-as then ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then ;
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] c of next-theme endof
     dup [char] 1 [char] 5 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
   s" Click a piece, then the square where it goes. A piece slides any number of free squares: the Diamond (+) orthogonally, the Square (x) diagonally, the Circle (o) in all eight directions, the Triangle forward, left and right, never backward. It cannot jump. The square it leaves collapses for good: nothing enters or crosses it again. Each piece has 7 moves (the dots under it). No captures: the side that cannot move on its turn loses."
   ui-message ;
: credits ( -- )
   s" QARANTA was invented by Steve Gardner (explaya): qarantagame.itch.io/qaranta. Its rules are under CC BY-NC 4.0; this is a non-commercial port to Lugforth."
   ui-message ;

: build ( -- )
   s" QARANTA" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 8 * dup ['] on-mouse ui-canvas
     ['] refresh ui-onresize
     s" " ui-label   ui-last to w-stamina
     ui-row[
       s" New game" ['] new-game! ui-button
       s" Undo" ['] undo! ui-button
       s" Change sides" ['] sides! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Play white" ['] play-white ui-item
     s" Play black" ['] play-black ui-item
     s" Two players" ['] two! ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
     s" 1 (easy)" ['] level-1 ui-item   s" 2" ['] level-2 ui-item
     s" 3" ['] level-3 ui-item   s" 4 (slow)" ['] level-4 ui-item
   ]ui-menu
   s" Board" ui-menu[
     s" Classic" ['] classic-board ui-item   s" Green" ['] green-board ui-item
     s" Blue" ['] blue-board ui-item   s" Slate" ['] slate-board ui-item
     s" Walnut" ['] walnut-board ui-item   s" Marble" ['] marble-board ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Credits" ['] credits ui-item
   ]ui-menu
   ['] on-key ui-onkey ;

[defined] qaranta-no-run [if] [else]
ms-ticks qaranta-seed !
build
restart
ui-run
bye
[then]

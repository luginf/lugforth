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
\ 1 to 5 the level, c the next board (the menu Board: board_themes.fs, and
\ Original, the look of the game of the author), p the next pieces (the menu
\ Pieces: colour, black and white, ink, original).

ui

include qaranta.fs
include qaranta_play.fs
include ../board_themes.fs

56 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas

0 value w-status   0 value w-info   0 value w-stamina   0 value w-two
create w-ticks 18 cells allot   w-ticks 18 cells 0 fill
\ the ticked lines of the menus: 0 to 4 the levels, 5 to 10 the boards, 11 to 13 the
\ pieces, 14 play white, 15 play black, 16 and 17 the original board and pieces
: tick-at ( i -- a )   cells w-ticks + ;
0 value thinking

( ---- The boards: those of board_themes.fs, and the original one ---- )
\ drawn here after the game of Steve Gardner: its colours, a dark frame with
\ the names of the files and ranks, the collapsed squares in orange
board-themes constant original-board
: original? ( -- f )   board-theme original-board = ;
\ in the order of the colours of a theme (the two last move ones are not used)
create original-colors $d6d0c0 , $748094 , $e8d478 , $d6d0c0 , $748094 , $c98518 , $283048 ,
: look-color ( i -- rgb )
   original? if cells original-colors + @ else theme-color then ;

( ---- Drawing on the canvas ---- )
: layout ( -- )   \ the largest board in the canvas, at its middle
   ui-canvas-size  2dup min
   original? if 5 44 */ else 8 / then   \ 44/5 = 8.8: 8 squares and the frame
   1 max to sq-size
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
\ The pieces, menu Pieces: 0 tokens in colour (white in red, black in blue), 1 tokens in
\ black and white, 2 ink: the bare shapes, larger, white or black with an edge of the other
0 value piece-style
: symbol {: k up ink paper o | h t :}   \ the shape of a piece, o thicker all round
   piece-style 2 = if 21 part to h  6 part to t else 16 part to h  5 part to t then
   ink ui-ink
   k case
     0 of h o + t 2/ o + hbar  h o + t 2/ o + vbar endof                \ Diamond: +
     1 of h 5 4 */ o 2* + up triangle                                     \ Triangle
          paper ui-ink  h 9 16 */ o 2* - up triangle endof
     2 of h 3 4 */ o 7 10 */ + to h  t 3 8 */ o 7 10 */ + to t            \ Square: x
          h negate h negate h h t negate t bar  h negate h h h negate t t bar endof
     3 of cx cy h o + ink board-disc  cx cy h t - o - paper board-disc endof   \ Circle: o
   endcase ;

: piece-colours ( p -- rim body ink )
   piece-style if
     piece-side if $f0f0f0 $141414 $ffffff else $141414 $ffffff $000000 then exit
   then
   piece-side if $9a9a9a $26262e $78b4ff else $6a6a6a $f4efe2 $c02828 then ;
: pips {: p x y | n rim body ink :}   \ the moves left: a dot each, under the piece
   p stamina-left to n   p piece-colours to ink to body to rim
   7 0 do
     x 16 * 15 i 7 * + part +  y 16 * 66 part +
     i n < if
       piece-style if
         2dup 3 part rim board-disc  2 part body board-disc
       else 3 part ink board-disc then
     else 2 part $909090 board-disc then
   loop ;
\ The original pieces: flat shapes with a shadow, and the moves left as a figure,
\ at the top right for white, at the bottom right for black
: flat-shape {: k up h rgb :}   \ centred on cx cy, h in sixteenths
   rgb ui-ink  0 to board-count
   k case
     0 of 0 h negate pt  h 0 pt  0 h pt  h negate 0 pt  board-fill endof
     1 of h up triangle endof
     2 of h 13 16 */ to h  h negate h negate pt  h h negate pt  h h pt  h negate h pt  board-fill endof
     3 of cx cy h 15 16 */ rgb board-disc endof
   endcase ;
create figure 1 allot
: print-char {: c x y scale rgb :}
   c figure c!  rgb ui-ink  scale ui-print-scale  figure 1 x y ui-print  1 ui-print-scale ;
: original-piece {: p x y paper up | scale k :}
   p piece-kind to k   sq-size 32 / 1 max to scale
   cx 2 part + to cx   cy 2 part + to cy
   k up 23 part paper -40 shade flat-shape
   cx 2 part - to cx   cy 2 part - to cy
   k up 23 part  p piece-side if $50525e else $8890a0 then  flat-shape
   k up 21 part  p piece-side if $1c1c22 else $eef2f8 then  flat-shape
   p stamina-left [char] 0 +
   x sq-size + scale 9 * -
   p piece-side if y sq-size + scale 9 * - else y scale 2* + then
   scale   paper $748094 = if $ffffff else $20242c then   print-char ;
: draw-piece {: p x y paper | rim body ink up :}   \ paper: the colour of the square
   p piece-colours to ink to body to rim
   x 16 * 36 part + to cx   y 16 * 32 part + to cy
   p piece-side 0= flipped 0= = to up   \ forward: up the screen for the side below
   piece-style 3 = if
     cy 4 part + to cy   \ no dots under it: in the middle of the square
     p x y paper up original-piece
   else
     piece-style 2 = if   \ ink: the shape in the colour of its side, edged with the other
       p piece-kind up rim paper 2 part symbol
       p piece-kind up body paper 0 symbol
     else
       cx cy 28 part rim board-disc   cx cy 26 part body board-disc
       p piece-kind up ink body 0 symbol
     then
     p x y pips
   then ;
: draw-void {: sq x y :}   \ a square that has collapsed
   x y sq-size sq-size  sq last-square? if $5a4a30 else $1e1e22 then board-rect
   x sq-size 8 / +  y sq-size 8 / +  sq-size 3 4 */ dup $101012 board-rect ;
$f0a818 constant last-frame-color   \ amber: seen on light, dark and void squares
: frame {: x y rgb | b :}   \ a thick border inside a square
   sq-size 12 / 2 max to b
   x y sq-size b rgb board-rect   x y sq-size + b - sq-size b rgb board-rect
   x y b sq-size rgb board-rect   x sq-size + b - y b sq-size rgb board-rect ;
: ghost {: p x y :}   \ the shape of the piece that has just left that square
   x 16 * 36 part + to cx   y 16 * 36 part + to cy
   p piece-kind  p piece-side 0= flipped 0= =  21 part  $d89c34  flat-shape ;
: original-void {: sq x y :}
   x y sq-size 1- sq-size 1-  5 look-color  board-rect
   last-move if
     sq last-move m-from = if last-move m-to piece-at x y ghost then
   then ;
: letter ( c x y -- )   sq-size 40 / 1 max  $8c96ac print-char ;
: draw-frame {: | m s :}   \ around the original board, with a-h and 1-8
   sq-size 2 5 */ to m   sq-size 40 / 1 max 4 * to s   \ half a letter
   board-x m -  board-y m -  sq-size 8 * m 2* +  dup  $121214 board-rect
   8 0 do
     flipped if 7 i - else i then [char] a +
     board-x i sq-size * +  sq-size 2/ + s -   board-y sq-size 8 * +  m 2/ + s -  letter
     flipped if i 1+ else 8 i - then [char] 0 +
     board-x m 2/ - s -   board-y i sq-size * +  sq-size 2/ + s -  letter
   loop ;
: draw-square {: sq | x y p paper :}
   sq sq-size >screen  board-y + to y  board-x + to x
   sq void? if
     original? if sq x y original-void else sq x y draw-void then
   else
     sq 8 /mod + 1 and 0= to p
     p if light-color else dark-color then look-color to paper
     original? if x y sq-size 1- sq-size 1- paper board-rect else x y sq-size p board-square then
     sq piece-at to p
     p 0< 0= if
       p selected = if chosen-color look-color to paper  x y sq-size sq-size paper board-rect
       else sq last-square? original? 0= and if
         last-dark-color look-color to paper  x y sq-size sq-size paper board-rect
       then then
       p x y paper draw-piece
     then
     sq target? if
       x 16 * 36 part +  y 16 * 36 part +  8 part  dot-color look-color board-disc
     then
   then
   sq last-square? original? 0= and if x y last-frame-color frame then ;   \ where the last move left and arrived
: draw-board ( -- )
   original? if draw-frame then   64 0 do i draw-square loop ;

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
: ticked? ( i -- f )   \ the line of the menu that says what is chosen
   dup 16 = if drop original? exit then
   dup 17 = if drop piece-style 3 = exit then
   dup 5 < if 1+ level = exit then
   dup 11 < if 5 - board-theme = exit then
   dup 14 < if 11 - piece-style = exit then
   14 = if computer 1 = else computer 0= then ;
: ticks ( -- )   18 0 do i ticked? i tick-at @ ui-value! loop ;
: status ( -- )
   status-line w-status show
   text0
   computer 0< if s" Two players" text+ else s" You play " text+ computer 1 xor side+ then
   s" , level " text+  [char] 0 level + char+text
   last-move if s" . Last move: " text+ last-move move>s text+ then
   w-info show
   computer 0< w-two ui-value!   ticks   \ the ticks of the menus
   text0  0 stamina-of s"    " text+ 1 stamina-of  w-stamina show ;
\ a hand over what a click would use: a piece that can move, a square it can go to
-1 value over-sq      \ the square under the mouse, -1 for none
: pointable? ( sq -- f )
   outcome computer-turn? or thinking or if drop 0 exit then
   dup 0< if drop 0 exit then
   dup movable? if drop -1 exit then   target? ;
: point ( -- )   over-sq pointable? ui-hand ;
: mouse-over ( -- )   ui-mouse board-y - swap board-x - swap  sq-size screen> to over-sq ;
: refresh ( -- )   layout ui-erase draw-board status point ;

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
: on-hover ( -- )   mouse-over point ;
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     mouse-over
     ui-mouse board-y - swap board-x - swap  sq-size screen> click
   then ;
: level! ( n -- )   to level status ;
: level-1 1 level! ;   : level-2 2 level! ;   : level-3 3 level! ;   : level-4 4 level! ;
: level-5 5 level! ;
: theme! ( n -- )   to board-theme refresh ;
: next-theme ( -- )   board-theme 1+ original-board 1+ mod theme! ;
: pieces! ( n -- )   to piece-style refresh ;
: colour-pieces 0 pieces! ;   : bw-pieces 1 pieces! ;   : ink-pieces 2 pieces! ;
: original-pieces 3 pieces! ;
: original-theme original-board theme! ;
: next-pieces ( -- )   piece-style 1+ 4 mod pieces! ;
: classic-board 0 theme! ;   : green-board 1 theme! ;   : blue-board 2 theme! ;
: slate-board 3 theme! ;   : walnut-board 4 theme! ;   : marble-board 5 theme! ;
: play-white thinking 0= if 0 play-as then status ;   \ status puts the ticks right
: play-black thinking 0= if 1 play-as then status ;
: new-game! thinking 0= if restart then ;
: undo! thinking 0= if take-back then ;
: sides! thinking 0= if change-sides then ;
: two! thinking 0= if two-players then status ;   \ status puts the tick right
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] c of next-theme endof
     [char] p of next-pieces endof
     dup [char] 1 [char] 6 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
r| Click a piece, then the square where it goes.

A piece slides any number of free squares:
  Diamond (+): orthogonally
  Square (x): diagonally
  Circle (o): in all eight directions
  Triangle: forward, left and right,
    never backward
It cannot jump.

The square it leaves collapses for good:
nothing enters or crosses it again.

Each piece has 7 moves (the dots under it).

No captures: the side that cannot move
on its turn loses.| ui-message ;
: credits ( -- )
r| QARANTA was invented by Steve Gardner (explaya):
https://qarantagame.itch.io/qaranta

Its rules are under CC BY-NC 4.0:
https://creativecommons.org/licenses/by-nc/4.0/

This is a non-commercial port to Lugforth.| ui-message ;

: build ( -- )
   s" QARANTA" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 8 * dup ['] on-mouse ui-canvas
     ['] on-hover ui-onhover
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
     s" Play white" ['] play-white ui-check-item 14 tick-at !
     s" Play black" ['] play-black ui-check-item 15 tick-at !
     s" Two players" ['] two! ui-check-item to w-two
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
     s" 1 (easy)" ['] level-1 ui-check-item 0 tick-at !   s" 2" ['] level-2 ui-check-item 1 tick-at !
     s" 3" ['] level-3 ui-check-item 2 tick-at !   s" 4" ['] level-4 ui-check-item 3 tick-at !
     s" 5 (slow)" ['] level-5 ui-check-item 4 tick-at !
   ]ui-menu
   s" Board" ui-menu[
     s" Classic" ['] classic-board ui-check-item 5 tick-at !   s" Green" ['] green-board ui-check-item 6 tick-at !
     s" Blue" ['] blue-board ui-check-item 7 tick-at !   s" Slate" ['] slate-board ui-check-item 8 tick-at !
     s" Walnut" ['] walnut-board ui-check-item 9 tick-at !   s" Marble" ['] marble-board ui-check-item 10 tick-at !
     s" Original" ['] original-theme ui-check-item 16 tick-at !
   ]ui-menu
   s" Pieces" ui-menu[
     s" Colour" ['] colour-pieces ui-check-item 11 tick-at !
     s" Black and white" ['] bw-pieces ui-check-item 12 tick-at !
     s" Ink" ['] ink-pieces ui-check-item 13 tick-at !
     s" Original" ['] original-pieces ui-check-item 17 tick-at !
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

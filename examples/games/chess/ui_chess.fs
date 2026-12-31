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

\ Chess in a native window (the ui words: IUP on Linux and Windows, Haiku,
\ the browser), against the computer: the engine of chess.fs, the pictures
\ of chess_art.fs, the game of chess_play.fs.
\   lugforth examples/games/chess/ui_chess.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md).
\ Click a piece, then the square where it goes. The menus choose the side,
\ the level, the piece a pawn becomes and the pictures of the pieces: vector
\ (shapes drawn at the size of the square, chess_art_vec.fs) or pixels
\ (the 12x12 of chess_art.fs, a whole number of times as large). The board
\ follows the size of the window; a red frame shows a king in check.
\ Keys: n new, u undo,
\ f sides, t two players, v face to face (the pieces of the top side upside down),
\ 1 to 6 the level, q r b k the promotion, s the
\ other pictures, c the next board (the menu Board, board_themes.fs).

ui

include chess.fs
include chess_art.fs
include chess_art_vec.fs
include chess_play.fs
include ../board_themes.fs
include ../ui_prefs.fs

56 value sq-size      \ a square: it follows the size of the window
0 value board-x   0 value board-y   \ the top left of the board on the canvas
$e02020 constant check-red

0 value w-status   0 value w-info   0 value w-dark   \ w-dark: the tick of Dark mode
0 value thinking
0 value skin           \ the pictures of the pieces: 0 vector, 1 pixels
0 value face2face      \ two players face to face: the pieces of the top side are upside down
0 value turned         \ the piece being drawn is upside down
\ the ticked lines of the menus: 0 to 5 the levels, 6 to 12 the boards, 13 and 14
\ the pictures, 15 to 18 the promotion, 19 play white, 20 black, 21 two players, 22 face to face
24 constant #ticks
create w-ticks #ticks cells allot   w-ticks #ticks cells 0 fill
: tick-at ( i -- a )   cells w-ticks + ;

( ---- Drawing on the canvas ---- )
: layout ( -- )   \ the largest board in the canvas, at its middle
   ui-canvas-size  2dup min 8 board-fit to sq-size
   sq-size 8 * - 2/ to board-y  sq-size 8 * - 2/ to board-x ;
: sq-corner ( sq -- x y )
   dup sq-file swap sq-rank sq-size >screen  board-y + swap board-x + swap ;
: last? ( sq -- f )
   last-move 0= if drop 0 exit then
   dup last-move m-from =  swap last-move m-to =  or ;
: light-square? ( sq -- f )   dup sq-file swap sq-rank + 1 and 0<> ;
: tint ( sq -- rgb true | false )   \ the piece taken and the last move
   dup selected = if drop chosen-color theme-color true exit then
   dup last? 0= if drop false exit then
   light-square? if last-light-color else last-dark-color then theme-color true ;
: draw-ground {: s x y :}
   s tint if x y sq-size board-cell dup 4 roll board-rect
   else x y sq-size s light-square? board-square then ;
: outline-of ( p -- rgb )   0> if $202020 else $000000 then ;
: fill-of ( p -- rgb )   0> if $f8f8f8 else $3a3a3a then ;
: line-of ( p -- rgb )   0> if $202020 else $b0b0b0 then ;
create turned-row 12 allot
: piece-row ( kind row -- a )   \ a row of the picture, from the other side when it is upside down
   turned 0= if art-row exit then
   11 swap - art-row   12 0 do dup 11 i - + c@ turned-row i + c! loop drop   turned-row ;
: pixel-piece {: p x y | a start ox oy scale :}   \ a rectangle for each run of a row
   sq-size 14 / 1 max to scale
   x sq-size 12 scale * - 2/ + to ox  y sq-size 12 scale * - 2/ + to oy
   12 0 do
     p abs i piece-row to a  0 to start
     13 1 do
       i 12 = if -1 else a i + c@ a start + c@ <> then if
         a start + c@ dup [char] . <> if
           [char] x = if p outline-of else p fill-of then
           ox start scale * +  oy j scale * +  i start - scale *  scale
           4 roll board-rect
         else drop then
         i to start
       then
     loop
   loop ;
0 value v-piece
: ui-vink ( class -- )
   case 0 of v-piece outline-of endof  1 of v-piece fill-of endof
        2 of v-piece line-of endof  0 swap endcase ui-ink ;
: turn-polygon {: a n | mx my :}   \ a half turn round the middle of the piece
   v-x v-size 8 * + 2* to mx   v-y v-size 8 * + 2* to my
   n 0 do
     a i 2* cells + dup @ mx swap - swap !
     a i 2* 1+ cells + dup @ my swap - swap !
   loop ;
: polygon ( a n -- )   turned if 2dup turn-polygon then ui-polygon ;
' polygon is vpolygon   ' ui-vink is vink
: top-side? ( p -- f )   0> flipped 0<> = ;   \ white is at the top when the board is turned
: draw-piece ( p x y -- )
   2 pick top-side? face2face and to turned
   skin if pixel-piece exit then
   rot dup to v-piece abs -rot
   sq-size 16 / + swap sq-size 16 / + swap  sq-size dup 16 / 2* -  vector-piece ;
: draw-empty {: s | x y :}
   s sq-corner to y to x   s x y draw-ground ;
: draw-square {: s | x y :}   \ what stands on the square
   s sq-corner to y to x
   s sq@ ?dup if x y draw-piece then
   s target? if
     x 16 * sq-size 8 * +  y 16 * sq-size 8 * +  sq-size 16 * 12 /
     dot-color theme-color board-disc
   then ;
: draw-check {: s | x y t :}   \ a red frame around the square of the king in check
   s sq-corner to y to x   sq-size 14 / 2 max to t
   x y sq-size t check-red board-rect
   x  y sq-size + t -  sq-size t check-red board-rect
   x y t sq-size check-red board-rect
   x sq-size + t -  y t sq-size check-red board-rect ;
: draw-cursor ( -- )   \ a gold frame round the square of the keyboard
   cursor? 0= if exit then
   kbd-x sq-size * board-x +  kbd-y sq-size * board-y +  sq-size 14 / 2 max {: x y t :}
   x y sq-size t $ffc818 board-rect   x  y sq-size + t -  sq-size t $ffc818 board-rect
   x y t sq-size $ffc818 board-rect   x sq-size + t -  y  t sq-size $ffc818 board-rect ;
: draw-board ( -- )
   board-x board-y sq-size 8 flipped -1 board-frame
   99 21 do i sq@ off-board <> if i draw-empty then loop
   board-theme wobbly-board = if board-x board-y sq-size 8 board-wobble then
   99 21 do i sq@ off-board <> if i draw-square then loop
   in-check? if side king-sq draw-check then
   draw-cursor ;

( ---- What the labels say ---- )
create text 80 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   80 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: show ( w -- )   >r text text# r> ui-text! ;
: color+ ( color -- )   0> if s" White" else s" Black" then text+ ;
: status-line ( -- )   \ who plays, check, or the end of the game
   text0
   outcome case
     1 of s" Checkmate: " text+  side negate color+  s"  wins." text+ endof
     2 of s" Stalemate: a draw." text+ endof
     3 of s" Draw: fifty moves without a capture or a pawn move." text+ endof
     4 of s" Draw: no material to mate." text+ endof
     drop
     thinking if s" The computer thinks..." text+
     else side color+ s"  to play." text+ then
     in-check? if s"  Check!" text+ then
     0
   endcase ;
: ticked? ( i -- f )   \ the line of the menu that says what is chosen
   dup 6 < if 1+ level = exit then
   dup 13 < if 6 - board-theme = exit then
   dup 23 = if drop board-theme wobbly-board = exit then
   dup 15 < if 13 - skin = exit then
   case
     15 of promote-to queen = endof    16 of promote-to rook = endof
     17 of promote-to bishop = endof   18 of promote-to knight = endof
     19 of computer -1 = endof         20 of computer 1 = endof
     21 of computer 0= endof           22 of face2face 0<> endof
     drop 0 0
   endcase ;
: ticks ( -- )   #ticks 0 do i ticked? i tick-at @ ui-value! loop ;
: status ( -- )
   status-line w-status show
   text0
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  [char] 0 level + text text# + c!  text# 1+ to text#
   last-move if s" . Last move: " text+ last-move move>s text+ then
   w-info show   ticks ;
: refresh ( -- )   layout ui-erase board-backdrop draw-board status ;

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
: ui-moved ( capture? -- )
   drop  outcome if refresh status-line text text# ui-message then ;
' ui-moved is moved

( ---- The mouse, the keys, the menus ---- )
: on-mouse ( -- )
   ui-mouse-kind ui-down = if
     thinking if exit then
     kbd-off
     ui-mouse board-y - swap board-x - swap  sq-size screen> if click then
   then ;
: keep ( n a n -- )   pref! ;
: level! ( n -- )   dup to level  s" level" keep  status ;
: level-1 1 level! ;   : level-2 2 level! ;   : level-3 3 level! ;
: level-4 4 level! ;   : level-5 5 level! ;   : level-6 6 level! ;
: promote! ( kind -- )   dup to promote-to  s" promotion" keep  status ;
: skin! ( n -- )   dup to skin  s" pieces" keep  refresh ;
: face! ( f -- )   dup to face2face  s" face" keep  refresh ;
: face-to-face ( -- )   face2face 0= face! ;
: vector-skin 0 skin! ;   : pixel-skin 1 skin! ;
: theme! ( n -- )   dup to board-theme  s" board" keep  refresh ;
: next-theme ( -- )   board-theme 1+ wobbly-board 1+ mod theme! ;
: classic-board 0 theme! ;   : green-board 1 theme! ;   : blue-board 2 theme! ;
: slate-board 3 theme! ;   : walnut-board 4 theme! ;   : marble-board 5 theme! ;
: original-theme original-board theme! ;
: wobbly-theme wobbly-board theme! ;
: to-queen queen promote! ;   : to-rook rook promote! ;
: to-bishop bishop promote! ;   : to-knight knight promote! ;
: play-white 1 play-as ;   : play-black -1 play-as ;   \ status puts the ticks right
: busy? ( -- f )   thinking ;
: new-game! busy? 0= if restart then ;
: undo! busy? 0= if take-back then ;
: sides! busy? 0= if change-sides then ;
: two! busy? 0= if two-players then status ;
: on-key ( -- )
   ui-key case
     32 of thinking 0= if kbd-play then endof
     ui-k-left of -1 0 cursor-move endof
     ui-k-right of 1 0 cursor-move endof
     ui-k-up of 0 -1 cursor-move endof
     ui-k-down of 0 1 cursor-move endof
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] q of to-queen endof   [char] r of to-rook endof
     [char] b of to-bishop endof  [char] k of to-knight endof
     [char] s of 1 skin - skin! endof
     [char] c of next-theme endof
     [char] v of face-to-face endof
     dup [char] 1 [char] 7 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
r| Click a piece, then the square where
it goes: the dots show the moves.

Castle by moving the king two squares.

A pawn on the last rank becomes a queen,
or the piece of the menu Promotion.

The computer looks further at a higher
level, and takes longer.| ui-message ;
: details ( -- )
r| RULES
All the usual moves:
  castling, en passant, promotion
  to queen, rook, bishop or knight.

END OF THE GAME
  Checkmate
  Stalemate: a draw
  50 moves without a capture or a
    pawn move: a draw
  Not enough material to mate: a draw

NOT DONE
  The draw by repeating a position.
  No clock.

THE COMPUTER
  Levels 1 to 6: how many half moves
  it looks ahead (captures further).

KEYS
  arrows          a cursor on the board
  space           click its square
  n new game      u undo
  f change sides  t two players
  1-6 level       c next board
  s other pieces  q r b k promotion| ui-message ;

: website ( -- )   s" https://luginf.github.io/lugforth/" ui-browse ;

: dark-01 ( -- n )   ui-dark@ if 1 else 0 then ;
: dark-changed ( -- )   ui-dark@ w-dark ui-value!  dark-01 s" dark" keep  refresh ;
: load-prefs ( -- )   \ what the last run kept; checked, the file may say anything
   s" chess" prefs-app
   board-theme s" board" pref@  dup 0 wobbly-board 1+ within if to board-theme else drop then
   skin s" pieces" pref@  dup 0 2 within if to skin else drop then
   0 s" face" pref@  0<> to face2face
   level s" level" pref@  dup 1 7 within if to level else drop then
   promote-to s" promotion" pref@  dup queen = over rook = or over bishop = or over knight = or
   if to promote-to else drop then
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then ;

: build ( -- )
   s" Chess" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 8 * dup ['] on-mouse ui-canvas
     ['] refresh ui-onresize
     ui-row[
       s" New game" ['] new-game! ui-button
       s" Undo" ['] undo! ui-button
       s" Change sides" ['] sides! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Game" ui-menu[
     s" New game" ['] new-game! ui-item
     s" Undo" ['] undo! ui-item
     s" Play white" ['] play-white ui-check-item 19 tick-at !
     s" Play black" ['] play-black ui-check-item 20 tick-at !
     s" Two players" ['] two! ui-check-item 21 tick-at !
     s" Face to face" ['] face-to-face ui-check-item 22 tick-at !
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Level" ui-menu[
     s" 1 (quick)" ['] level-1 ui-check-item 0 tick-at !   s" 2" ['] level-2 ui-check-item 1 tick-at !
     s" 3" ['] level-3 ui-check-item 2 tick-at !   s" 4" ['] level-4 ui-check-item 3 tick-at !
     s" 5" ['] level-5 ui-check-item 4 tick-at !   s" 6 (slow)" ['] level-6 ui-check-item 5 tick-at !
   ]ui-menu
   s" Promotion" ui-menu[
     s" Queen" ['] to-queen ui-check-item 15 tick-at !   s" Rook" ['] to-rook ui-check-item 16 tick-at !
     s" Bishop" ['] to-bishop ui-check-item 17 tick-at !   s" Knight" ['] to-knight ui-check-item 18 tick-at !
   ]ui-menu
   s" Pieces" ui-menu[
     s" Vector" ['] vector-skin ui-check-item 13 tick-at !   s" Pixels" ['] pixel-skin ui-check-item 14 tick-at !
   ]ui-menu
   s" Board" ui-menu[
     s" Classic" ['] classic-board ui-check-item 6 tick-at !   s" Green" ['] green-board ui-check-item 7 tick-at !
     s" Blue" ['] blue-board ui-check-item 8 tick-at !   s" Slate" ['] slate-board ui-check-item 9 tick-at !
     s" Walnut" ['] walnut-board ui-check-item 10 tick-at !   s" Marble" ['] marble-board ui-check-item 11 tick-at !
     s" Original" ['] original-theme ui-check-item 12 tick-at !
     s" Wobbly" ['] wobbly-theme ui-check-item 23 tick-at !
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
     s" Details" ['] details ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] dark-changed ui-ondark  ui-dark@ w-dark ui-value!   load-prefs ;

[defined] chess-no-run [if] [else]
ms-ticks chess-seed !
build
restart
ui-run
bye
[then]

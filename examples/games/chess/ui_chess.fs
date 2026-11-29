\ Copyright 2026 Luginfo10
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
\ Needs a ui library (make -C ports/iup, docs/en/UI.md).
\ Click a piece, then the square where it goes. The menus choose the side,
\ the level, the piece a pawn becomes and the pictures of the pieces: vector
\ (shapes drawn at the size of the square, chess_art_vec.fs) or pixels
\ (the 12x12 of chess_art.fs, 4 times as large). Keys: n new, u undo,
\ f sides, t two players, 1 to 6 the level, q r b k the promotion, s the
\ other pictures.

ui

include chess.fs
include chess_art.fs
include chess_art_vec.fs
include chess_play.fs

56 constant sq-size   \ a square: the pieces are drawn in it, with a margin
$f0d9b5 constant light   $b58863 constant dark
$f6f669 constant chosen  $cdd26a constant last-light   $aaa23a constant last-dark

0 value w-status   0 value w-info
0 value thinking
0 value skin           \ the pictures of the pieces: 0 vector, 1 pixels

( ---- Drawing on the canvas ---- )
: fill-square {: x y rgb :}
   rgb ui-ink  1 ui-pen
   sq-size 0 do  x y i +  x sq-size + 1-  y i +  ui-line  loop ;
: last? ( sq -- f )
   last-move 0= if drop 0 exit then
   dup last-move m-from =  swap last-move m-to =  or ;
: square-color ( sq -- rgb )
   dup selected = if drop chosen exit then
   dup sq-file over sq-rank + 1 and
   swap last? if if last-light else last-dark then exit then
   if light else dark then ;
: outline-of ( p -- rgb )   0> if $202020 else $000000 then ;
: fill-of ( p -- rgb )   0> if $f8f8f8 else $3a3a3a then ;
: line-of ( p -- rgb )   0> if $202020 else $b0b0b0 then ;
4 constant px-scale   \ the pixel skin: each pixel of 12x12 is a square of 4
: pixel-piece {: p x y | a start ox oy :}   \ a line for each run of a row
   1 ui-pen
   x sq-size 12 px-scale * - 2/ + to ox  y sq-size 12 px-scale * - 2/ + to oy
   12 0 do
     p abs i art-row to a  0 to start
     13 1 do
       i 12 = if -1 else a i + c@ a start + c@ <> then if
         a start + c@ dup [char] . <> if
           [char] x = if p outline-of else p fill-of then ui-ink
           px-scale 0 do
             ox start px-scale * +  oy k px-scale * + i +
             ox j px-scale * + 1-  oy k px-scale * + i +  ui-line
           loop
         else drop then
         i to start
       then
     loop
   loop ;
0 value v-piece
: ui-vspan ( x0 x1 y -- )   1 ui-pen  tuck ui-line ;
: ui-vstroke ( x0 y0 x1 y1 w -- )   ui-pen ui-line ;
: ui-vink ( class -- )
   case 0 of v-piece outline-of endof  1 of v-piece fill-of endof
        2 of v-piece line-of endof  0 swap endcase ui-ink ;
' ui-vspan is vspan   ' ui-vstroke is vstroke   ' ui-vink is vink
: draw-piece ( p x y -- )
   skin if pixel-piece exit then
   rot dup to v-piece abs -rot  3 + swap 3 + swap  sq-size 6 - vector-piece ;
: draw-square {: s | x y bg :}
   s sq-file s sq-rank sq-size >screen to y to x
   s square-color to bg
   x y bg fill-square
   s sq@ ?dup if x y draw-piece then
   s target? if $505050 ui-ink 9 ui-pen  x sq-size 2/ +  y sq-size 2/ +  ui-dot then ;
: draw-board ( -- )
   99 21 do i sq@ off-board <> if i draw-square then loop ;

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
: status ( -- )
   status-line w-status show
   text0
   computer if s" You play " text+ computer negate color+ else s" Two players" text+ then
   s" , level " text+  [char] 0 level + text text# + c!  text# 1+ to text#
   last-move if s" . Last move: " text+ last-move move>s text+ then
   w-info show ;
: refresh ( -- )   ui-erase draw-board status ;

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
     ui-mouse sq-size screen> if click then
   then ;
: level! ( n -- )   to level status ;
: level-1 1 level! ;   : level-2 2 level! ;   : level-3 3 level! ;
: level-4 4 level! ;   : level-5 5 level! ;   : level-6 6 level! ;
: promote! ( kind -- )   to promote-to ;
: skin! ( n -- )   to skin refresh ;
: vector-skin 0 skin! ;   : pixel-skin 1 skin! ;
: to-queen queen promote! ;   : to-rook rook promote! ;
: to-bishop bishop promote! ;   : to-knight knight promote! ;
: play-white 1 play-as ;   : play-black -1 play-as ;
: busy? ( -- f )   thinking ;
: new-game! busy? 0= if restart then ;
: undo! busy? 0= if take-back then ;
: sides! busy? 0= if change-sides then ;
: two! busy? 0= if two-players then ;
: on-key ( -- )
   ui-key case
     [char] n of new-game! endof
     [char] u of undo! endof
     [char] f of sides! endof
     [char] t of two! endof
     [char] q of to-queen endof   [char] r of to-rook endof
     [char] b of to-bishop endof  [char] k of to-knight endof
     [char] s of 1 skin - skin! endof
     dup [char] 1 [char] 7 within if dup [char] 0 - level! then
   endcase ;
: rules ( -- )
   s" Click a piece, then the square where it goes: the dots show the moves. Castle by moving the king two squares. A pawn on the last rank becomes a queen, or the piece of the Promotion menu. The computer looks further at a higher level, and takes longer."
   ui-message ;

: build ( -- )
   s" Chess" ui-window
     s" " ui-label   ui-last to w-status
     sq-size 8 * dup ['] on-mouse ui-canvas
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
     s" 1 (quick)" ['] level-1 ui-item   s" 2" ['] level-2 ui-item
     s" 3" ['] level-3 ui-item   s" 4" ['] level-4 ui-item
     s" 5" ['] level-5 ui-item   s" 6 (slow)" ['] level-6 ui-item
   ]ui-menu
   s" Promotion" ui-menu[
     s" Queen" ['] to-queen ui-item   s" Rook" ['] to-rook ui-item
     s" Bishop" ['] to-bishop ui-item   s" Knight" ['] to-knight ui-item
   ]ui-menu
   s" Pieces" ui-menu[
     s" Vector" ['] vector-skin ui-item   s" Pixels" ['] pixel-skin ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" How to play" ['] rules ui-item
   ]ui-menu
   ['] on-key ui-onkey ;

[defined] chess-no-run [if] [else]
ms-ticks chess-seed !
build
restart
ui-run
bye
[then]

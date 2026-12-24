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

\ Tests of the Ataxx and Hexxagon engine hexxataxx.fs and of the mouse game
\ hexxataxx_play.fs:
\   lugforth examples/games/hexxataxx/hexxataxx_tests.fs   (the output ends with PASS)
\ The engine and the mouse game are read line by line and each line evaluated
\ with the layers of Lugforth off (layers-base): they use the words of the Forth
\ 2012 standard only.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/hexxataxx/" path-buf swap move  path-buf 25 + r@ move
   path-buf r@ 25 + r/o open-file 0= if r> drop exit then drop
   path-buf 25 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
s" hexxataxx.fs" ' load-standard catch
s" hexxataxx_play.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=  0 t=   \ 1, 2: the engine and the mouse game loaded with the standard words only

( ---- The rules: positions counted by perft, as by another program ---- )
use-ataxx
1 perft 16 t=   2 perft 256 t=   3 perft 6460 t=   4 perft 155888 t=
( ---- The board ---- )
cells# 49 t=   0 square@ 1 t=   48 square@ 1 t=   6 square@ -1 t=   42 square@ -1 t=
1 discs 2 t=   -1 discs 2 t=   empties 45 t=   side 1 t=   outcome 0 t=
0 near@ @ 3 t=   0 far@ @ 5 t=   24 near@ @ 8 t=   24 far@ @ 16 t=   6 near@ @ 3 t=
0 near@ cell+ @ 1 t=   0 near@ 2 cells + @ 7 t=   0 near@ 3 cells + @ 8 t=
24 cell-col@ 3 t=   24 cell-row@ 3 t=   48 cell-col@ 6 t=   48 cell-row@ 6 t=

( ---- Clone, jump, step-kind ---- )
0 1 step-kind 1 t=   0 8 step-kind 1 t=   0 2 step-kind 2 t=   0 16 step-kind 2 t=
0 3 step-kind 0 t=   0 0 step-kind 0 t=   6 5 step-kind 0 t=   1 2 step-kind 0 t=
-1 2 step-kind 0 t=   0 -1 step-kind 0 t=   0 49 step-kind 0 t=
0 1 move-for 1 mk-clone t=   0 2 move-for 0 2 mk-jump t=   0 3 move-for -1 t=
new-game  legal 16 t=
0 1 move-for make-move   1 square@ 1 t=   0 square@ 1 t=   1 discs 3 t=   side -1 t=
moves# 1 t=   flipped# 0 t=   last-move 1 mk-clone t=
unmake-move   1 square@ 0 t=   0 square@ 1 t=   1 discs 2 t=   side 1 t=   moves# 0 t=
0 2 move-for make-move   2 square@ 1 t=   0 square@ 0 t=   1 discs 2 t=
unmake-move   2 square@ 0 t=   0 square@ 1 t=
new-game

( ---- Turning pieces ---- )
\ a clone next to two blue pieces turns both, and blue has none left: the game is over
s" x.o.... ..o.... ....... ....... ....... ....... ......." setup
1 to side   0 1 move-for make-move
1 square@ 1 t=   2 square@ 1 t=   9 square@ 1 t=   1 discs 4 t=   -1 discs 0 t=
flipped# 2 t=   0 flipped@ 2 t=   1 flipped@ 9 t=   outcome 1 t=
unmake-move   2 square@ -1 t=   9 square@ -1 t=   1 square@ 0 t=   1 discs 1 t=   -1 discs 2 t=
\ a jump turns the neighbors of where it lands, and leaves its cell
s" x...... ....... ....... ...o... ....... ....... ......." setup
1 to side   0 16 move-for make-move
16 square@ 1 t=   0 square@ 0 t=   24 square@ 1 t=   1 discs 2 t=   -1 discs 0 t=
flipped# 1 t=   0 flipped@ 24 t=
unmake-move   0 square@ 1 t=   24 square@ -1 t=   16 square@ 0 t=
s" x...... ..o.... ....... ....... ....... ....... ......o" setup
1 to side   0 16 move-for make-move
16 square@ 1 t=   0 square@ 0 t=   9 square@ 1 t=   flipped# 1 t=   1 discs 2 t=   -1 discs 1 t=
unmake-move   0 square@ 1 t=   9 square@ -1 t=   16 square@ 0 t=
\ what is no move: an occupied cell, a piece of the other side, three steps
s" x...... ....... ..xo... ...o... ....... ....... .....oo" setup
1 to side   0 16 move-for -1 t=   17 2 move-for -1 t=   0 10 move-for -1 t=   0 24 move-for -1 t=

( ---- Passing and the end ---- )
\ blue has one piece, shut in by red: blue passes
s" oxx.... xxx.... xxx.... ....... ....... ....... ......." setup
-1 can-move? 0 t=   1 can-move? -1 t=
-1 to side   settle   passed -1 t=   side 1 t=   moves# 1 t=   outcome 0 t=
unmake-move   side -1 t=   moves# 0 t=
\ the end: a full board, more pieces wins
s" xxxxxxx xxxxxxx xxxxxxx xxxxxxx ooooooo ooooooo ooooooo" setup
outcome 1 t=
s" xxxxxxx xxxxxxx xxxxxxx ooooooo ooooooo ooooooo ooooooo" setup
outcome 2 t=
\ a blocked cell: 48 cells left, 24 each is a draw
s" #xxxxxx xxxxxxx xxxxxxx xxxxooo ooooooo ooooooo ooooooo" setup
outcome 3 t=   empties 0 t=   1 discs 24 t=   -1 discs 24 t=
s" #xxxxxx xxxxxxx xxxxxxx xxxxxoo ooooooo ooooooo ooooooo" setup
outcome 1 t=
new-game outcome 0 t=

( ---- Moves typed ---- )
: move! ( a n -- f )   >move if make-move true else false then ;
new-game  s" b7" move! -1 t=   side -1 t=   s" b7" move! 0 t=   s" d4" move! 0 t=
unmake-move  moves# 0 t=
s" a7c7" >move -1 t=   move>s s" a7c7" compare 0 t=
s" A7C7" >move -1 t=   drop
s" b7" >move -1 t=   move>s s" b7" compare 0 t=
s" z9" >move 0 t=   s" a" >move 0 t=   s" g7" >move 0 t=   s" a7d7" >move 0 t=   s" a7a7" >move 0 t=

( ---- The computer ---- )
new-game  think dup 0< 0= -1 t=   dup mv>to 49 < -1 t=   drop
\ a move that turns pieces is preferred at once (level 1)
s" x...... ....... ..o.... ....... ....... ....... ......o" setup
1 to side  1 to level  think  dup mv>to 8 t=   clone? -1 t=
s" ....... ....... ....... ....... ....... ....... ......." setup   think -1 t=
\ the computer plays itself to the end
: self-play ( level -- plies )
   to level  new-game  0
   begin outcome 0= while  think dup 0< if drop settle else make-move settle then  1+ dup 400 > if exit then repeat ;
1 self-play 400 < -1 t=   outcome 0<> -1 t=   1 discs -1 discs + empties + 49 t=
2 self-play 400 < -1 t=   outcome 0<> -1 t=   1 discs -1 discs + empties + 49 t=
3 to level

( ---- The mouse game ---- )
0 value heard   0 value changes
: heard! ( n -- )   to heard ;
: changes+ ( -- )   changes 1+ to changes ;
' heard! is moved   ' changes+ is changed
new-game  0 to computer  -1 to last-m  -1 to selected  0 to changes
0 click   selected 0 t=   changes 1 t=   0 target-kind 0 t=   1 target-kind 1 t=   2 target-kind 2 t=   3 target-kind 0 t=
1 click   side -1 t=   1 square@ 1 t=   last-to 1 t=   last-from -1 t=   selected -1 t=   heard 0 t=
\ blue chooses, then a jump
6 click   selected 6 t=   4 target-kind 2 t=   5 target-kind 1 t=
4 click   side 1 t=   4 square@ -1 t=   6 square@ 0 t=   last-from 6 t=   last-to 4 t=
\ a click on a cell that is no move lets go of the piece
0 click   selected 0 t=   3 click   selected -1 t=   side 1 t=
0 click   0 click   selected -1 t=
-1 click   selected -1 t=   0 click   -1 click   selected -1 t=
\ another piece of yours takes its place; a piece with nowhere to go is not chosen
48 click   selected 48 t=   0 click   selected 0 t=
\ the pieces turned
s" x.o.... ..o.... ....... ....... ....... ....... ......x" setup
0 to computer  -1 to last-m  -1 to selected  1 to side   0 click   1 click   heard 2 t=   2 turned? -1 t=   9 turned? -1 t=   1 turned? 0 t=
last-count 2 t=   outcome 1 t=   0 click   selected -1 t=
take-back   moves# 0 t=   side 1 t=   last-m -1 t=   2 square@ -1 t=
\ against the computer
new-game  -1 to computer  -1 to last-m  -1 to selected
computer-turn? 0 t=   0 click   1 click   computer-turn? -1 t=   computer-plays   side 1 t=   moves# 2 t=
take-back   moves# 0 t=   side 1 t=   last-m -1 t=
1 play-as   computer -1 t=   change-sides   computer 1 t=   change-sides   computer -1 t=
two-players computer 0 t=   two-players computer -1 t=
\ the cells on the screen
: test-xy ( n -- x y )   7 /mod 10 * 5 + >r 10 * 5 + r> ;
' test-xy is cell-xy
5 5 4 nearest-cell 0 t=   35 15 4 nearest-cell 10 t=   100 100 4 nearest-cell -1 t=   12 5 6 nearest-cell 1 t=

( ---- The hexagon ---- )
use-hexxagon
cells# 61 t=   1 discs 3 t=   -1 discs 3 t=   empties 52 t=   hexagon? -1 t=
1 perft 24 t=   2 perft 570 t=   3 perft 16548 t=   4 perft 476262 t=
30 cell-col@ 0 t=   30 cell-row@ 0 t=   30 near@ @ 3 t=   30 far@ @ 12 t=
0 cell-col@ 0 t=   0 cell-row@ -4 t=   0 square@ 1 t=
s" x" >move 0 t=
\ a cell at the end of a row has fewer neighbors
60 near@ @ 3 t=   60 far@ @ 5 t=
use-ataxx
cells# 49 t=   hexagon? 0 t=   1 discs 2 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

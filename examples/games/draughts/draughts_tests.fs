\ Tests of the draughts engine draughts.fs:
\   lugforth examples/games/draughts/draughts_tests.fs   (the output ends with PASS)
\ The engine, the console and the mouse game are read line by line and each
\ line evaluated with the layers of Lugforth off (layers-base): they use the
\ words of the Forth 2012 standard only.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/draughts/" path-buf swap move  path-buf 24 + r@ move
   path-buf r@ 24 + r/o open-file 0= if r> drop exit then drop
   path-buf 24 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
: draughts-no-run ;   \ draughts_console.fs loads without playing
: draughts-cursor-no-run ;   \ so does draughts_cursor.fs
[defined] layers-base [if] layers-base [then]
s" draughts.fs" ' load-standard catch [   \ [: a line that failed may have left a definition open
s" draughts_console.fs" ' load-standard catch [
s" draughts_cursor.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=  0 t=  0 t=   \ 1, 2, 3: the engine, the console and the cursor console loaded with the standard words only

( ---- The rules: positions counted by perft, known numbers ---- )
new-game  1 perft 9 t=   2 perft 81 t=   3 perft 658 t=   4 perft 4265 t=
( ---- Squares ---- )
1 num>sq sq-row 0 t=   1 num>sq sq-col 1 t=   6 num>sq sq-col 0 t=   50 num>sq sq-col 8 t=
37 num>sq sq>num 37 t=   32 square@ 1 t=   18 square@ -1 t=   23 square@ 0 t=

( ---- Captures ---- )
: first-move ( -- m )   legal drop 0 legal-move ;
\ the longest capture is compulsory: 2 pieces rather than 1
s" W:W32:B27,18,28" setup   legal 1 t=   first-move m-count 2 t=   first-move m-to 12 t=
\ a king flies, takes from a distance and lands on any free square beyond
s" W:WK46:B23" setup   legal 4 t=   first-move m-count 1 t=   first-move 0 m-taken 23 t=
\ a man takes backward too
s" W:W28:B33" setup   legal 1 t=   first-move m-to 39 t=
\ a man that passes the last row during a capture stays a man
s" W:W13:B9,10" setup   legal 1 t=   first-move m-to 15 t=  first-move m-promo 0 t=
first-move make-move   15 square@ 1 t=   9 square@ 0 t=   10 square@ 0 t=
unmake-move   13 square@ 1 t=   9 square@ -1 t=   10 square@ -1 t=
\ the same piece is not jumped twice: the king takes 4 along one diagonal
s" W:WK1:B7,18,29,40" setup   legal 1 t=   first-move m-count 4 t=   first-move m-to 45 t=
\ a man that ends on the last row becomes a king
s" W:W6:B20" setup   s" 6-1" >move -1 t= dup m-promo -1 t= make-move  1 square@ 2 t=
\ taking is compulsory: a quiet move is refused
s" W:W32,40:B27" setup   s" 40-35" >move 0 t=   s" 32x21" >move -1 t= drop

( ---- Moves typed and taken back ---- )
: move! ( a n -- f )   >move if make-move true else false then ;
new-game  s" 32-28" move! -1 t=   side -1 t=   28 square@ 1 t=
s" 19-23" move! -1 t=   s" 31-26" move! 0 t=   s" 28x19" move! -1 t=
23 square@ 0 t=   19 square@ 1 t=   s" 14x23" move! -1 t=
unmake-move unmake-move unmake-move unmake-move   moves# 0 t=   32 square@ 1 t=
s" 32-28" >move -1 t= move>s s" 32-28" compare 0 t=
s" W:W28:B23,1" setup s" 28x19" >move -1 t= move>s s" 28x19" compare 0 t=

( ---- The end of a game ---- )
s" W:W46:B41,37" setup   outcome 1 t=          \ white cannot move: it has lost
s" W:WK46:BK5" setup   outcome 3 t=             \ a king against a king
new-game outcome 0 t=

( ---- The computer ---- )
4 to level
s" W:W28:B23,1" setup   think move>s s" 28x19" compare 0 t=     \ forced
s" W:W46:B41,37" setup   think 0 t=                              \ no move
s" W:W32,K50:B28,1" setup   think dup 0<> -1 t= m-count 1 t=       \ it takes
new-game  think 0<> -1 t=

( ---- The console ---- )
: cmd ( a n -- )   command ;
s" two" cmd  computer 0 t=   s" new" cmd  s" 32-28" cmd  28 square@ 1 t=  side -1 t=
s" 19-23" cmd  s" undo" cmd  side -1 t=  19 square@ -1 t=
s" level 3" cmd  level 3 t=   s" level 0" cmd  level 3 t=
s" black" cmd  computer 1 t=  flipped -1 t=   s" white" cmd  computer -1 t=
s" fen W:WK46:B23" cmd  s" 46x19" cmd  19 square@ 2 t=   23 square@ 0 t=
s" quit" cmd  quitting -1 t=

( ---- The cursor console: the piece taken, its squares, the compulsory capture ---- )
s" two" cmd  s" new" cmd  home-cursor   cur-c cur-r scr>n 31 t=
31 enter-n   sel 31 t=   27 target? -1 t=   26 target? -1 t=   28 target? 0 t=
28 enter-n   msg 1 t=   sel 31 t=                   \ a square it cannot reach
27 enter-n   27 square@ 1 t=   sel 0 t=   side -1 t=
27 enter-n   msg 4 t=   sel 0 t=                    \ not a piece of black
1 0 scr>n 1 t=   1 to flipped   1 0 scr>n 50 t=   0 0 scr>n 0 t=   0 to flipped
s" fen W:W28,33:B23" cmd   33 enter-n   msg 6 t=   sel 0 t=
28 enter-n   sel 28 t=   19 target? -1 t=   6 to cur-c  3 to cur-r
23 taken? -1 t=   1 taken? 0 t=   19 move-to m-count 1 t=   0 to sel

( ---- The game played with the mouse, draughts_play.fs ---- )
\ loaded after the tests of the console: both have computer and flipped
[defined] layers-base [if] layers-base [then]
s" draughts_play.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=   \ the mouse game: standard words only too
variable taken-heard   variable redraws
: heard ( count -- )   taken-heard ! ;   ' heard is moved
: redrawn ( -- )   1 redraws +! ;   ' redrawn is changed
2 to level  restart  -1 to computer  0 to flipped
22 click   selected 0 t=               \ an empty square: nothing
37 click   selected 0 t=               \ a man that cannot move: nothing
32 click   selected 32 t=   28 target? -1 t=   23 target? 0 t=
28 click   28 square@ 1 t=   selected 0 t=   last-move m-to 28 t=
computer-turn? -1 t=   computer-plays   side 1 t=
take-back   moves# 0 t=   side 1 t=
-1 play-as   computer 1 t=   flipped -1 t=   change-sides   computer -1 t=   flipped 0 t=
two-players computer 0 t=
\ the squares on the screen, seen from white then from black
1 20 num>screen 0 t= 20 t=   25 5 20 screen> 1 t=   5 5 20 screen> 0 t=
-1 to flipped   1 20 num>screen 180 t= 160 t=   175 195 20 screen> 1 t=   0 to flipped
s" W:W28:B23,1" setup  0 to last?  28 click 19 click  taken-heard @ 1 t=  23 last-square? -1 t=

\ the keyboard cursor: dark squares only
0 to computer  0 to flipped  restart  0 to kbd
1 0 cursor-move  kbd -1 t=  kbd-num movable? -1 t=
kbd-y  kbd-x 0 -1 cursor-move  kbd-x 1 xor t=  1- kbd-y t=   kbd-num 0= 0 t=
-1 0 cursor-move  -9 0 cursor-move  kbd-num 0= 0 t=
kbd-off  kbd 0 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

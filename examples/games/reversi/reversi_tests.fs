\ Tests of the Reversi engine reversi.fs:
\   lugforth examples/games/reversi/reversi_tests.fs   (the output ends with PASS)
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
   >r  s" examples/games/reversi/" path-buf swap move  path-buf 23 + r@ move
   path-buf r@ 23 + r/o open-file 0= if r> drop exit then drop
   path-buf 23 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
: reversi-no-run ;   \ reversi_console.fs loads without playing
: reversi-cursor-no-run ;   \ so does reversi_cursor.fs
[defined] layers-base [if] layers-base [then]
s" reversi.fs" ' load-standard catch
s" reversi_console.fs" ' load-standard catch
s" reversi_cursor.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=  0 t=  0 t=   \ 1, 2, 3: the engine, the console and the cursor console loaded with the standard words only

( ---- The rules: positions counted by perft, known numbers ---- )
new-game  1 perft 4 t=   2 perft 12 t=   3 perft 56 t=   4 perft 244 t=
5 perft 1396 t=   6 perft 8200 t=
( ---- Squares ---- )
0 n>sq 11 t=   63 n>sq 88 t=   27 n>sq sq>n 27 t=
27 square@ -1 t=   28 square@ 1 t=   35 square@ 1 t=   36 square@ -1 t=   0 square@ 0 t=
1 discs 2 t=   -1 discs 2 t=   empties 60 t=

( ---- Flips and legal moves ---- )
new-game  legal 4 t=   19 legal? -1 t=   20 legal? 0 t=   26 legal? -1 t=   0 legal? 0 t=
19 make-move   19 square@ 1 t=   27 square@ 1 t=   1 discs 4 t=   -1 discs 1 t=
side -1 t=   flipped# 1 t=   0 flipped@ 27 t=
unmake-move   19 square@ 0 t=   27 square@ -1 t=   side 1 t=   moves# 0 t=
\ a move that turns in two directions
s" ........ ........ ........ ..xxo... ..xox... ...x.... ........ ........" setup
1 to side   21 legal? 0 t=
\ a corner, a long run
s" xooooooo ........ ........ ........ ........ ........ ........ ........" setup
1 to side   8 legal? 0 t=
s" .ooooooo ........ ........ ........ ........ ........ ........ ........" setup
1 to side   0 legal? 0 t=
s" .ooooooo ........ ........ ........ ........ ........ ........ ........" setup
-1 to side   0 legal? 0 t=

( ---- Passing and the end ---- )
\ white has no move: black plays, then white passes, black plays again
s" xo...... ........ ........ ........ xoo..... ........ ........ ........" setup
1 to side   2 legal? -1 t=   2 make-move   1 square@ 1 t=   -1 discs 2 t=
side -1 t=   settle   passed -1 t=   side 1 t=   moves# 2 t=   outcome 0 t=
unmake-move   side -1 t=   unmake-move   side 1 t=   1 square@ -1 t=   2 square@ 0 t=
\ nobody can move: the game is over, the passes are not played
s" xo...... ........ ........ ........ ........ ........ ........ ........" setup
1 to side   2 make-move   settle   passed 0 t=   outcome 1 t=
\ the end: more discs wins, equal is a draw
s" xxxxxxxx xxxxxxxx xxxxxxxx xxxxxxxx oooooooo oooooooo oooooooo oooooooo" setup
1 to side  outcome 3 t=
s" xxxxxxxx xxxxxxxx xxxxxxxx xxxxxxxx xxxxxxxx oooooooo oooooooo oooooooo" setup
1 to side  outcome 1 t=   -1 to side  outcome 1 t=
s" oooooooo oooooooo oooooooo oooooooo oooooooo oooooooo oooooooo xxxxxxxx" setup
outcome 2 t=
new-game outcome 0 t=

( ---- Moves typed ---- )
: move! ( a n -- f )   >move if make-move true else false then ;
new-game  s" d3" move! -1 t=   side -1 t=   s" d3" move! 0 t=   s" c5" move! -1 t=
unmake-move unmake-move   moves# 0 t=
s" D3" >move -1 t= move>s s" d3" compare 0 t=
s" z9" >move 0 t=   s" d" >move 0 t=   s" a1" >move 0 t=   s" e6" >move -1 t= 44 t=

( ---- The computer ---- )
2 to level
\ the corner is taken: h8 turns the row
s" ........ ........ ........ ........ ........ ........ ........ oxxxxxx." setup
-1 to side   think 63 t=
s" ........ ........ ........ ........ ........ ........ ........ ........" setup
1 to side   think -1 t=
new-game  think dup 0< 0 t=  legal? -1 t=
\ a whole game between two computers ends
new-game  3 to level
: selfplay ( -- n )
   0 begin outcome 0= over 70 < and while
     think dup 0< if drop else make-move then settle 1+
   repeat ;
selfplay drop   outcome 0<> -1 t=   1 discs -1 discs + empties + 64 t=

( ---- The console ---- )
: cmd ( a n -- )   command ;
s" two" cmd  computer 0 t=   s" new" cmd  s" d3" cmd  19 square@ 1 t=  side -1 t=
s" a1" cmd  side -1 t=                                  \ not a move for white: refused
s" c5" cmd  side 1 t=  s" undo" cmd  side -1 t=   s" undo" cmd  side 1 t=  19 square@ 0 t=
s" level 3" cmd  level 3 t=   s" level 0" cmd  level 3 t=
s" black" cmd  computer -1 t=   s" white" cmd  computer 1 t=
s" hints" cmd  hints -1 t=   s" hints" cmd  hints 0 t=
s" quit" cmd  quitting -1 t=

( ---- The cursor console: the squares, the moves, the edges ---- )
s" two" cmd  s" new" cmd  home-cursor   cur-c 3 t=   cur-r 2 t=   cur-c cur-r scr>n 19 t=
19 enter-n   19 square@ 1 t=   msg 0 t=   last-n 19 t=   side -1 t=
19 enter-n   msg 1 t=   side -1 t=                  \ a square that is taken
0 enter-n    msg 1 t=                              \ not a move
-9 0 cursor-move   cur-c 0 t=   9 0 cursor-move   cur-c 7 t=
0 -9 cursor-move   cur-r 0 t=   0 9 cursor-move   cur-r 7 t=
take-back   19 square@ 0 t=   side 1 t=   last-n -1 t=
s" xo...... ........ ........ ........ xoo..... ........ ........ ........" setup
1 to side  2 enter-n   passed -1 t=   msg 6 t=   side 1 t=

( ---- The game played with the mouse, reversi_play.fs ---- )
\ loaded after the tests of the console: both have computer
[defined] layers-base [if] layers-base [then]
s" reversi_play.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=   \ the mouse game: standard words only too
variable flips-heard   variable redraws
: heard ( count -- )   flips-heard ! ;   ' heard is moved
: redrawn ( -- )   1 redraws +! ;   ' redrawn is changed
2 to level  restart  -1 to computer
0 click   moves# 0 t=                   \ not a move: nothing
19 click   19 square@ 1 t=   last-n 19 t=   flips-heard @ 1 t=   27 turned? -1 t=   19 turned? 0 t=
computer-turn? -1 t=   computer-plays   side 1 t=
take-back   moves# 0 t=   side 1 t=   last-n -1 t=
1 play-as   computer -1 t=   change-sides   computer 1 t=   change-sides   computer -1 t=
two-players computer 0 t=
\ the squares on the screen
1 20 n>screen 0 t= 20 t=   9 20 n>screen 20 t= 20 t=   63 20 n>screen 140 t= 140 t=
5 25 20 screen> 8 t=   159 159 20 screen> 63 t=   160 5 20 screen> -1 t=   -1 5 20 screen> -1 t=
\ a pass, kept in the history: the turned discs stay known
s" xo...... ........ ........ ........ xoo..... ........ ........ ........" setup
1 to side  0 to computer  -1 to last-n  2 click   flips-heard @ 1 t=   side 1 t=   1 turned? -1 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

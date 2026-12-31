\ Tests of the Hnefatafl engine and of the game played with the mouse:
\   lugforth examples/games/hnefatafl/hnefatafl_tests.fs   (the output ends with PASS)

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

include hnefatafl.fs
include hnefatafl_play.fs
: quiet-moved ( n -- )   drop ;   ' quiet-moved is moved
: quiet-changed ( -- ) ;          ' quiet-changed is changed

( ---- Squares: row 0 at the top, 0 to 10 from the left ---- )
: n ( row col -- n )   swap 11 * + ;
: at? ( row col -- p )   n square@ ;
: mv ( r0 c0 r1 c1 -- f )   \ plays it if it is legal
   n >r n r>  find-move dup -1 = if drop 0 else make-move -1 then ;

( ---- The start ---- )
1 perft 116 t=   2 perft 6788 t=
5 5 at? 3 t=   0 3 at? 1 t=   3 5 at? 2 t=   side 1 t=

( ---- Taking between two pieces, and moving in between ---- )
clear-board  2 9 9 put  3 8 8 put  2 2 3 put  1 2 2 put  1 4 4 put
4 4 2 4 mv -1 t=   2 3 at? 0 t=   taken 1 t=   0 taken-sq 2 3 n t=
unmake-move   2 3 at? 2 t=   4 4 at? 1 t=
clear-board  3 8 8 put  1 2 2 put  1 2 4 put  2 6 3 put  -1 to side
6 3 2 3 mv -1 t=   2 3 at? 2 t=   taken 0 t=   \ between two enemies: safe

( ---- A corner and the empty throne take too ---- )
clear-board  3 8 8 put  2 0 1 put  1 4 2 put
4 2 0 2 mv -1 t=   0 1 at? 0 t=
clear-board  3 8 8 put  2 5 4 put  1 8 3 put
8 3 5 3 mv -1 t=   5 4 at? 0 t=

( ---- Only the king stops on the throne or a corner ---- )
clear-board  3 8 8 put  1 5 1 put
5 1 5 5 mv 0 t=   5 1 5 8 mv -1 t=
clear-board  3 8 8 put  1 0 3 put   0 3 0 0 mv 0 t=

( ---- The king taken: four sides, or three and the throne; never on the edge ---- )
clear-board  3 2 2 put  1 1 2 put  1 3 2 put  1 2 1 put  1 2 6 put
2 6 2 3 mv -1 t=   winner 1 t=   outcome 1 t=
unmake-move   winner 0 t=   2 2 at? 3 t=
clear-board  3 4 5 put  1 3 5 put  1 4 4 put  1 4 9 put
4 9 4 6 mv -1 t=   winner 1 t=
clear-board  3 0 5 put  1 0 4 put  1 1 5 put  1 0 9 put
0 9 0 6 mv -1 t=   winner 0 t=

( ---- The king on a corner ---- )
clear-board  3 0 5 put  1 5 1 put  -1 to side
0 5 0 0 mv -1 t=   winner -1 t=   outcome 2 t=   legal 0 t=

( ---- All the defenders surrounded ---- )
clear-board  3 5 5 put  1 4 5 put  1 6 5 put  1 5 4 put  1 5 6 put  -1 to side   outcome 1 t=
clear-board  3 5 5 put  1 4 5 put  1 6 5 put  1 5 7 put  1 0 0 put
9 9 at? 0 t=  -1 to side   outcome 0 t=
clear-board  3 5 5 put  1 4 5 put  1 6 5 put  1 5 4 put  1 0 6 put  -1 to side   outcome 0 t=

( ---- Written and read ---- )
new-game
s" d11-d9" >move -1 t=  dup m-from 3 t=  dup m-to 25 t=  move>s s" d11-d9" compare 0 t=

( ---- The computer ---- )
2 to level
clear-board  3 0 5 put  1 5 1 put  -1 to side   think m-to dup 0 = swap 10 = or -1 t=
clear-board  3 2 2 put  1 1 2 put  1 3 2 put  1 2 1 put  1 2 6 put  think m-to 2 3 n t=
clear-board  3 8 8 put  2 2 3 put  1 2 2 put  1 4 4 put  1 6 6 put  think drop   2 3 at? 2 t=

( ---- A whole game ends, and every move can be taken back ---- )
1 to level  new-game
: self-play ( -- )   begin outcome 0=  moves# 400 < and while think make-move repeat ;
self-play   outcome 0<> -1 t=
: all-back ( -- )   begin moves# while unmake-move repeat ;
all-back   1 perft 116 t=   winner 0 t=

( ---- Played with the mouse: the computer has the attackers ---- )
3 to level  restart
computer 1 t=   computer-turn? -1 t=
1 to level  computer-plays   side -1 t=   moves# 1 t=
: a-defender ( -- n )   121 0 do i movable? if i unloop exit then loop -1 ;
a-defender click   selected a-defender t=
take-back   moves# 1 t=   selected a-defender t=   \ the opening move is not taken back

( ---- The console and the rules, with the words of the standard alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )
   >r  s" examples/games/hnefatafl/" path-buf swap move  path-buf 25 + r@ move
   path-buf r@ 25 + r/o open-file 0= if r> drop exit then drop
   path-buf 25 + r> r/o open-file throw ;
: load-standard ( a n -- )
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
: hnefatafl-no-run ;
[defined] layers-base [if] layers-base [then]
s" hnefatafl.fs" ' load-standard catch [
s" hnefatafl_rules.fs" ' load-standard catch [
s" hnefatafl_console.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=  0 t=  0 t=
variable lines#
: count-line ( a n -- )   nip 48 > if 1000 lines# +! then  1 lines# +! ;
' count-line tafl-rules   lines# @ 20 30 within -1 t=
: cmd ( a n -- )   command ;
new-game  s" two" cmd  computer 0 t=   s" d11-d9" cmd  side -1 t=   25 square@ 1 t=
s" undo" cmd  side 1 t=   3 square@ 1 t=
s" level 2" cmd  level 2 t=   s" level 9" cmd  level 2 t=
s" attack" cmd  computer -1 t=   s" defend" cmd  computer 1 t=
s" quit" cmd  quitting -1 t=

depth 0 t=
tfail @ [if] ." FAIL " tfail @ . [else] ." PASS " tn @ . [then] cr
bye

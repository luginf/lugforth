\ You have no move, so you pass: the computer must play again by itself, several
\ times if need be, in the windows of Hexxataxx and Reversi (needs a ui library):
\   make -C ports/iup test, make -C ports/termux test-games

: hexxataxx-no-run ;   : reversi-no-run ;
needs ../../common/testing.fs
ui

0 value turn-left   0 value plies   0 value end
defer look
: watch ( xt -- )   \ runs the window for a while, xt looks at the game at the end
   is look   1500 ['] look ui-after   ui-run ;

include hexxataxx/ui_hexxataxx.fs
: no-message ( count -- )   drop ;
' no-message is moved
build restart
s" oxxxxxx xxxxxxx xxxxxxx xxxxxxx xxxxxxx xxxxxxx xxxx..." setup
1 to computer   1 to level   changed
: hexxataxx-look ( -- )
   computer-turn? to turn-left   moves# to plies   outcome to end   ui-quit ;
' hexxataxx-look watch
e: test-hexxataxx-pass   \ three moves of red, blue passes twice
   turn-left 0 =assert   plies 5 =assert   end 1 =assert ;e

include reversi/ui_reversi.fs
: no-message ( count -- )   drop ;
' no-message is moved
build restart
s" .oxxxxxx ........ ........ ........ ........ ........ ........ .oxxxxxx" setup
1 to side   1 to computer   1 to level   changed
0 value r-turn   0 value r-plies   0 value r-end
: reversi-look ( -- )
   computer-turn? to r-turn   moves# to r-plies   outcome to r-end   ui-quit ;
' reversi-look watch
e: test-reversi-pass   \ two moves of black, white passes once
   r-turn 0 =assert   r-plies 3 =assert   r-end 1 =assert ;e

run-tests
0 terminate

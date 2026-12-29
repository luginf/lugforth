\ Opens and closes every game of ui_games.fs, twice (needs a ui library and a display):
\   make -C ports/iup test, make -C ports/termux test-games
\ The settings of the user are neither read nor written when LUGFORTH_HOME is elsewhere.

: ui-games-no-run ;
needs ../../common/testing.fs
include ui_games.fs

create g-games  ' chess , ' draughts , ' reversi , ' qaranta , ' hexxataxx , ' halebarde , ' pig , ' mortelle , ' ur ,
9 constant #g
0 value g-i   0 value g-good   0 value g-refused   0 value g-most   0 value g-depth
0 value g-other   \ Halebarde in its other language: the window is another one, still open
defer g-next
: g-close ( -- )
   games-open? if 1 +to g-good then
   \ a second game is refused while the first is open: no new window
   ui-newest  chess  ui-newest = if 1 +to g-refused then
   here games-here - g-most max to g-most
   g-i 5 = if
     ui-newest ui-use  s" lang 1 = if french else english then" evaluate
     games-open? if 1 +to g-other then
   then
   ui-newest ui-close
   games-open? if ." still open" cr then
   1 +to g-i
   g-i #g 2* = if depth to g-depth  ui-quit exit then
   games-win ui-use   10 ['] g-next ui-after ;
: g-open ( -- )
   g-i #g mod cells g-games + @ execute
   games-win ui-use   400 ['] g-close ui-after ;   \ the timers of the list
' g-open is g-next

games-keep
games-build   10 ' g-next ui-after   ui-run
games-forget

e: test-every-game-twice
   g-good 18 =assert   g-refused 18 =assert   g-other 1 =assert   g-depth 0 =assert ;e
e: test-memory   \ one game at a time in the dictionary, not the eighteen
   g-most 100000 1000000 within -1 =assert ;e

." largest game: " g-most . cr
run-tests
0 terminate

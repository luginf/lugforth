\ Opens and closes every program of the first window of the IUP version (start.fs),
\ twice, on a PC: needs a ui library and a display, and the files where the APK has them
\ (start.fs beside examples/).
\   make -C ports/iup test

: start-no-run ;
needs common/testing.fs
include start.fs

create s-programs  ' qaranta , ' chess , ' draughts , ' reversi , ' hexxataxx , ' halebarde ,
   ' pig , ' draw , ' convert , ' rpn , ' live , ' desktop , ' ur , ' mortelle ,
14 constant #programs
0 value s-i   0 value s-good   0 value s-most   0 value s-left   0 value s-depth
defer s-next
: s-close ( -- )
   games-open? if 1 +to s-good else ." not open: " games-title count type cr then
   here games-here - s-most max to s-most
   games-open? if ui-newest ui-close then
   games-open? if 1 +to s-left  ." still open: " games-title count type cr then
   1 +to s-i
   s-i #programs 2* = if depth to s-depth  ui-quit exit then
   games-win ui-use   10 ['] s-next ui-after ;
: s-open ( -- )
   s-i #programs mod cells s-programs + @ execute
   games-win ui-use   500 ['] s-close ui-after ;
' s-open is s-next

games-keep
build   10 ' s-next ui-after   ui-run
games-forget

e: test-every-program-twice
   s-good 28 =assert   s-left 0 =assert   s-depth 0 =assert ;e
e: test-memory   \ one program at a time in the dictionary of 10 MB
   s-most 100000 2000000 within -1 =assert ;e
." largest program: " s-most . cr
run-tests
0 terminate

\ Tests of the ui words on liblugtermux.so with a false Termux:GUI (mock_plugin.fs):
\ make -C ports/termux test. First those of every library (ports/iup/tests.fs, without the desktop),
\ then here what the user does: MOCK_PLAY=1 makes the false plugin click, type and touch.

needs ../../common/testing.fs

ui

0 value u-hits   0 value u-entry   0 value u-w   0 value u-kinds
: u-hit   1 +to u-hits ;
0 value u-seen   0 value u-same
: u-read   u-w ui-value@ to u-seen  ui-quit ;   \ a widget goes with its window: read before
: u-late   2000 ['] ui-quit ui-after ;   \ when nothing comes: the asserts then fail

: test-click
  0 to u-hits   s" Click" ui-window   s" !go" ['] u-hit ui-button
  s" plain" ['] u-hit ui-button   100 ['] ui-quit ui-after   ui-run
  u-hits 1 =assert ;

: u-typed   u-entry ui-text@ s" typed é<" compare 0= to u-same  ui-quit ;
: test-typing
  0 to u-same
  s" Type" ui-window   ui-entry to u-entry   ['] u-typed ui-onchange
  s" !" u-entry ui-text!   u-late   ui-run
  u-same -1 =assert ;

: u-mouse   u-kinds 10 * ui-mouse-kind + to u-kinds   ui-mouse-kind ui-up = if ui-quit then ;
: test-finger
  0 to u-kinds   s" Finger" ui-window   40 40 ['] u-mouse ui-canvas   u-late   ui-run
  u-kinds 123 =assert   ui-mouse 22 =assert 12 =assert ;

: test-slider   \ the view of the false plugin is 100 wide
  s" Slide" ui-window   ui-slider to u-w   100 ['] u-read ui-after   ui-run
  u-seen 12 =assert ;

: test-list-tap   \ and 200 high: 22 of 200 with 20 lines is the third
  0 to u-hits   s" List" ui-window   ui-list to u-w   ['] u-hit ui-onchange
  20 0 do s" line" u-w ui-add loop   100 ['] u-read ui-after   ui-run
  u-seen 3 =assert   u-hits 1 =assert ;

: test-choice   \ its button is clicked, the list opens in a dialog, the finger takes its first line
  s" Menu" ui-window   ui-choice to u-w   s" !a" u-w ui-add   s" b" u-w ui-add   s" c" u-w ui-add
  100 ['] u-read ui-after   ui-run
  u-seen 1 =assert ;

: test-table-tap   \ 22 of 200 with 10 rows under the header is the second
  0 to u-hits   s" Table" ui-window   2 ui-table to u-w   ['] u-hit ui-onchange
  s" A" 0 1 u-w ui-table-cell!   10 0 do u-w ui-table-add  s" cell" i 1+ 2 u-w ui-table-cell! loop
  100 ['] u-read ui-after   ui-run   u-seen 2 =assert   u-hits 1 =assert ;

\ the false plugin clicks the menu button, then each line that begins with !
: test-menu
  0 to u-hits   s" Bar" ui-window   s" File" ui-menu[  s" Not" ['] u-hit ui-item  s" !Open" ['] u-hit ui-item  ]ui-menu
  100 ['] ui-quit ui-after   ui-run   u-hits 1 =assert ;

0 value u-tick
: u-ticked   u-tick ui-value@ to u-seen  ui-quit ;
: test-menu-deeper   \ two menus, one inside the first, a ticked line in it
  0 to u-hits   s" Deeper" ui-window
  s" !File" ui-menu[  s" !Level" ui-menu[  s" !Hard" ['] u-hit ui-check-item to u-tick  ]ui-menu  ]ui-menu
  s" Help" ui-menu[  s" About" ['] u-hit ui-item  ]ui-menu
  u-late   200 ['] u-ticked ui-after   ui-run
  u-hits 1 =assert   u-seen -1 =assert ;

e: test-missing-area   \ says so, the program can go on
  ui  ' ui-area[ catch -1 =assert
  out: ui: the library has no lug_area, it is older than lugforth: build it again (docs/en/10_UI.md)
;e

run-tests
bye

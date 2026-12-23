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

\ Tests of ports/gforth/ui.fs, a part of those of ports/iup/tests.fs (needs a display):
\   xvfb-run -a gforth ports/gforth/ui_tests.fs      (make -C ports/gforth test)

require ui.fs

variable fails   0 fails !
: =assert ( n expected -- )   2dup <> if ." FAIL: got " swap . ." expected " . cr 1 fails +! else 2drop then ;
: str=assert ( a n a n -- )   compare 0 =assert ;

0 value t-entry   0 value t-check   0 value t-list   0 value t-choice
0 value t-slider  0 value t-label   0 value t-b1      0 value t-b2   0 value t-b3
0 value hits
: t-hit   1 +to hits ;
: t-boom   -5 throw ;

: t-build
  s" Tests" ui-window
    s" avant" ui-label   ui-last to t-label
    ui-entry to t-entry
    ui-row[
      s" un" ['] t-hit ui-button   ui-last to t-b1
      s" faux" ['] t-boom ui-button   ui-last to t-b2
      s" fin" ['] ui-quit ui-button   ui-last to t-b3
    ]ui-row
    s" case" ui-check to t-check
    ui-list to t-list   s" a" t-list ui-add   s" b" t-list ui-add
    ui-choice to t-choice   s" rouge" t-choice ui-add   s" vert" t-choice ui-add
    ui-slider to t-slider ;

: test-text
  t-build
  t-label ui-text@ s" avant" str=assert
  s" hello" t-entry ui-text!   t-entry ui-text@ s" hello" str=assert
  s" apres" t-label ui-text!   t-label ui-text@ s" apres" str=assert ;

: test-values
  t-build
  t-check ui-value@ 0 =assert   -1 t-check ui-value!   t-check ui-value@ -1 =assert
  t-list ui-value@ 0 =assert   2 t-list ui-value!   t-list ui-value@ 2 =assert
  42 t-slider ui-value!   t-slider ui-value@ 42 =assert ;

\ the presses are queued, then ui-run obeys them: the one that fails must not stop it
: test-run
  t-build   0 to hits
  t-b1 ui-test-press   t-b2 ui-test-press   t-b1 ui-test-press   t-b3 ui-test-press
  ui-run
  hits 2 =assert ;

: test-after-run   \ shown, then another window
  t-build   0 to hits
  t-b1 ui-test-press   t-b3 ui-test-press   ui-run
  t-build   t-b1 ui-test-press   t-b3 ui-test-press   ui-run
  hits 2 =assert ;

0 value ticks
defer t-tick
:noname   1 +to ticks  ticks 3 < if 20 ['] t-tick ui-after else ui-quit then ; is t-tick
: test-after
  t-build   0 to ticks   20 ['] t-tick ui-after   ui-run
  ticks 3 =assert ;

: t-canvas   s" Dessin" ui-window   100 80 ['] noop ui-canvas ;
: test-drawing
  t-canvas
  10 10 ui-pixel@ $ffffff =assert
  $ff0000 ui-ink   1 ui-pen   0 0 20 20 ui-line
  10 10 ui-pixel@ $ff0000 =assert   10 12 ui-pixel@ $ffffff =assert
  $00ff00 ui-ink   30 10 60 40 ui-rect
  30 25 ui-pixel@ $00ff00 =assert   45 25 ui-pixel@ $ffffff =assert
  ui-keep   ui-erase   10 10 ui-pixel@ $ffffff =assert
  ui-restore   10 10 ui-pixel@ $ff0000 =assert ;

: test-mouse   \ the sign extension of the position
  t-canvas   -1 0 ui-pixel@ -1 =assert ;

: run-test ( xt -- )   catch ?dup if ." FAIL: error " . cr 1 fails +! then ;
' test-text run-test   ' test-values run-test   ' test-run run-test
' test-after-run run-test   ' test-after run-test   ' test-drawing run-test   ' test-mouse run-test
fails @ 0= [if] .( ALL TESTS PASSED) cr [else] .( TESTS FAILED: ) fails @ . cr [then]
bye

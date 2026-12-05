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

\ The ui desktop driven by timers, without a mouse: Lugforth live and the settings open
\ in it with their buttons in the bar, the Forth terminal obeys typed keys, a screen of
\ gfx shows in a window of the desktop, a question opens in the desktop, a closed window
\ loses its button. Needs a display (xvfb-run on Linux).
\   LUGFORTH_UI=out/iup/liblugiup.so xvfb-run -a out/posix/lugforth examples/utils/ui_desktop_tests.fs

: desk-test ;
include ui_desktop.fs
also desk-ui also ui
0 value passed   0 value failed
: check ( f a n -- )
   rot if 1 +to passed ." ok   " else 1 +to failed ." FAIL " then type cr ;
: task-named? ( a n -- f )   \ a button of the bar has that name (after its emoji)
   { a n }  0  ntask 0 ?do  i task-name a n search nip nip or  loop ;
: row-text ( y -- a n )   \ the characters of a row of the terminal, as text
   { y }  pad 120 erase
   t-cols 0 ?do  i y t-i 4 * t-chars + ul@ dup 32 < if drop 32 then  pad i + c!  loop
   pad t-cols -trailing ;
: has? ( a n b m -- f )   search nip nip ;

: typed ( a n -- )   \ keys in the terminal window, as the user would type them
   term-win ui-use  0 ?do  dup i + c@ lug-test-key drop  loop drop  13 lug-test-key drop ;
: keys ( -- )   s" 6 7 * ." typed  s" bye" typed ;
0 value seen
: terminal ( -- )
   300 ['] keys ui-after
   forth-terminal
   0 3 0 ?do  i row-text s" 42" has? or  loop to seen ;
desk-gfx [if]   \ a screen of gfx shown in a window of the desktop
also-gfx
: gfx-test ( -- )
   s" Tiny" gfx-name place  gfx-hooks
   40 30 screen  $ff0000 color  0 0 40 30 box  flip
   s" Tiny" task-named? s" a screen of gfx has a window and a button" check
   gfx-win ui-use  5 5 ui-pixel@ $ff0000 =  s" its frame is copied to that window" check
   close-screen  0 gfx-name c!
   s" Tiny" task-named? 0= s" close-screen takes them away" check ;
previous
[else]
: gfx-test ( -- ) ;
[then]
: answer ( -- )   dlg-ok ;   \ Yes, as the user would press it
: dialog-test ( -- )   \ a question of a program, in a window of the desktop
   200 ['] answer ui-after
   s" Sure?" ui-ask  s" ui-ask is answered in a window of the desktop" check
   s" #00ff00" hex@ $ff00 =  s" bad" hex@ -1 =  and  s" a colour typed in hex" check ;
: finish ( -- )
   seen s" the Forth terminal printed 6 7 * ." check
   s" Forth" task-named? 0= s" its button went with it" check
   cr passed . ." passed, " failed . ." failed" cr
   failed if ." SOME TESTS FAILED" else ." ALL TESTS PASSED" then cr
   w-desk ui-close ;
: start ( -- )
   live
   s" Live" task-named? s" Lugforth live has a button" check
   ntask 1 = s" one window beside the desktop" check
   open-settings
   s" Settings" task-named? s" the settings have a button" check
   settings-win ui-close
   s" Settings" task-named? 0= s" closed, no button" check
   live
   ntask 1 = s" Live again: the same window, put above" check
   terminal  gfx-test  dialog-test
   100 ['] finish ui-after ;
desk-build execute
100 ' start ui-after
ui-run
bye

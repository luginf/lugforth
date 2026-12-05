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
   0 10 0 ?do  i row-text s" 42" has? or  loop to seen
   0 row-text s" Lugforth v" has? 0= if 0 to seen then ;   \ the usual banner first
desk-gfx [if]   \ a screen of gfx shown in a window of the desktop
also-gfx
: gfx-test ( -- )
   s" Tiny" gfx-name place  gfx-hooks
   40 30 screen  $ff0000 color  0 0 40 30 box  flip
   s" Tiny" task-named? s" a screen of gfx has a window and a button" check
   gfx-win ui-use  ui-canvas-size 2/ swap 2/ swap ui-pixel@ $ff0000 =  s" its frame is copied to that window" check
   80 30 ui-test-resize  gfx-show   \ wider: the frame in the middle, black at the sides
   40 15 ui-pixel@ $ff0000 =  2 15 ui-pixel@ 0= and  s" a bigger window: the frame scaled, its proportions kept" check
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
: icon-named ( a n -- i )   \ the icon of that command
   { a n }  -1  nicon 0 ?do  i icon-cmd a n compare 0= if drop i then  loop ;
: options-test ( -- )
   s" ed" icon-named dup 0< 0= swap icon-shown? 0= and
   s" writhdeck" icon-named icon-shown? and  s" no ed on this desktop, writhdeck stays" check
   s" repl" icon-named dup 0< 0= swap icon-shown? 0= and  s" no Forth icon: Console stays" check
   2 to dk-click  3 clicked? 0=  3 clicked? and  4 clicked? 0= and  s" a double click starts an icon" check
   1 to dk-click
   640 480 to dk-area-h to dk-area-w  1200 900 fit-size  450 <= swap 600 <= and
   300 200 fit-size 200 = swap 300 = and  and  s" a screen of gfx fits a small desktop" check
   0 0 to dk-area-h to dk-area-w
   2 to dk-term-font  t-cw-px 16 = t-ch-px 24 = and  s" larger letters in the terminal" check
   1 to dk-term-font ;
: hide-line# ( ic -- k )   \ its line in the list of the settings, from 1
   { ic }  0  nhide 0 ?do  hide-map i cells + @ ic = if drop i 1+ then  loop ;
: hide-test ( -- )   \ in the settings: writhdeck hidden, kept in lugforth.ini, shown again
   s" writhdeck" icon-named { i }
   i hide-line# hide-list ui-value!  toggle-hide
   i icon-hidden?  s" Hide takes writhdeck off the desktop" check
   [defined] ini-fetch [if]
   ini-fetch  old-buf old-n s" desk-hide=Writhdeck" has?  s" lugforth.ini keeps it hidden" check
   0 i icon-hidden!  0 to nicon  ini-load  s" writhdeck" icon-named icon-hidden?
   s" hidden again when lugforth.ini is read" check
   s" writhdeck" icon-named to i
   [then]
   i hide-line# hide-list ui-value!  toggle-hide
   i icon-hidden? 0=  s" Show puts it back" check ;
[defined] delete-picked [if]
: tmp-name ( -- a n )   s" desk_delete_test.tmp" ;
: delete-test ( -- )   \ Delete in the files, its question answered Yes by a timer
   tmp-name w/o create-file throw close-file throw
   open-files  -1  nnames 0 ?do  i name tmp-name compare 0= if drop i then  loop
   dup 0< if drop s" the file is in the list" 0 check exit then
   1+ w-files ui-value!
   200 ['] answer ui-after  delete-picked
   tmp-name r/o open-file nip 0<>  s" Delete takes the file away, after its question" check
   files-closed ;
[else]
: delete-test ( -- ) ;
[then]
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
   hide-test
   settings-win ui-close
   s" Settings" task-named? 0= s" closed, no button" check
   live
   ntask 1 = s" Live again: the same window, put above" check
   terminal  gfx-test  dialog-test  options-test  delete-test
   100 ['] finish ui-after ;
desk-build execute
100 ' start ui-after
ui-run
bye

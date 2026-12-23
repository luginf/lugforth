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

\ The first window of the IUP version for Android (ports/android/build_iup_apk.sh):
\ a list of the programs made with the `ui` words, in native Android widgets. A program
\ chosen opens its window above the list (a window made while ui-run runs), which stays:
\ when the last window goes, IUP sends the app to the background, and a window opened
\ then would stay behind. Back on the program comes back to the list, Back on the list
\ ends the app.

ui

\ the programs end with `ui-run bye`: here bye goes back to the list, not out of the app
: bye ( -- ) ;

\ the programs that look at it (Lugforth live) fold what takes room on a phone
: android? ( -- f )   true ;

create failed 256 allot   0 value failed#   \ what went wrong last, shown on the list
0 value why   \ the label of the list that shows it
: failed+ ( a n -- )   255 failed# - min 0 max >r  failed failed# + r@ cmove  r> +to failed# ;
\ a program runs inside the action of its button; its words stay
: choose ( a n -- )
   0 to failed#   get-order n>r  get-current >r
   2dup ['] included catch ?dup if
     >r 2drop  s" Error " failed+  r> s>d tuck dabs <# #s rot sign #> failed+
     s"  in " failed+  2dup failed+
   then 2drop
   r> set-current  nr> set-order
   why if failed failed# why ui-text! then ;

\ a program of the list: its name runs it, it holds the path of its file
: program: ( "name" "path" -- )   create parse-name dup c, here over allot swap move
   does> count choose ;
program: qaranta examples/games/qaranta/ui_qaranta.fs
program: chess examples/games/chess/ui_chess.fs
program: draughts examples/games/draughts/ui_draughts.fs
program: pig examples/games/pig/ui_pig.fs
program: draw examples/graphics/ui_draw.fs
program: convert examples/utils/ui_convert.fs
program: live examples/utils/ui_live.fs
program: desktop examples/utils/ui_desktop.fs
: programs ( -- )
   s" QARANTA" ['] qaranta ui-button
   s" Chess" ['] chess ui-button
   s" Draughts" ['] draughts ui-button
   s" Pig (dice)" ['] pig ui-button
   s" Draw" ['] draw ui-button
   s" Converter" ['] convert ui-button
   s" Lugforth live (code)" ['] live ui-button
   s" Desktop" ['] desktop ui-button ;

: start ( -- )
   s" Lugforth" ui-window
   s" Lugforth: programs in native windows (IUP)" ui-label
   s"  " ui-label  ui-last to why
   ui-col[ programs ]ui-col
   ui-run ;
start

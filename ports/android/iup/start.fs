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
\ games-run (examples/games/ui_games.fs, the list of the games of the other systems) runs
\ them: `bye` does nothing there, one program at a time, the next one takes its place in
\ the dictionary, and an error is shown under the list.

: ui-games-no-run ;
include examples/games/ui_games.fs

\ the programs that look at it (Lugforth live) fold what takes room on a phone
: android? ( -- f )   true ;

\ a program of the list: its title is given, it holds the path of its file
: program: ( "name" "path" -- )   create parse-name dup c, here over allot swap cmove
   does> ( title n a -- ) count 2swap games-run ;
program: run-qaranta examples/games/qaranta/ui_qaranta.fs
program: run-chess examples/games/chess/ui_chess.fs
program: run-draughts examples/games/draughts/ui_draughts.fs
program: run-reversi examples/games/reversi/ui_reversi.fs
program: run-hexxataxx examples/games/hexxataxx/ui_hexxataxx.fs
program: run-halebarde examples/games/halebarde/ui_halebarde.fs
program: run-pig examples/games/pig/ui_pig.fs
program: run-ur examples/games/ur/ui_ur.fs
program: run-mortelle examples/games/mortelle/ui_mortelle.fs
program: run-draw examples/graphics/ui_draw.fs
program: run-convert examples/utils/ui_convert.fs
program: run-rpn examples/utils/rpn/ui_rpn.fs
program: run-live examples/utils/ui_live.fs
program: run-desktop examples/utils/ui_desktop.fs
: qaranta ( -- )   s" QARANTA" run-qaranta ;
: chess ( -- )   s" Chess" run-chess ;
: draughts ( -- )   s" Draughts" run-draughts ;
: reversi ( -- )   s" Reversi" run-reversi ;
: hexxataxx ( -- )   s" Hexxataxx" run-hexxataxx ;
: halebarde ( -- )   s" Halebarde" run-halebarde ;
: pig ( -- )   s" Pig" run-pig ;
: ur ( -- )   s" Royal Game of Ur" run-ur ;
: mortelle ( -- )   s" Mortelle" run-mortelle ;
: draw ( -- )   s" Draw" run-draw ;
: convert ( -- )   s" Converter" run-convert ;
: rpn ( -- )   s" Calculator" run-rpn ;
: live ( -- )   s" Lugforth live" run-live ;

\ The desktop keeps a list of its windows (it takes ui-newest and ui-onclosed) and gives
\ ui-message and the other dialogs its own words: its words stay in the dictionary
\ (games-keep), and the end of its window gives the list its own actions back.
0 value desk-window   0 value desk-closed
: desktop-closed ( win -- )
   dup desk-window = if
     drop  games-win to ui-newest
     ['] games-closed ui-onclosed   ['] games-tick ui-ondark
   else desk-closed execute then ;
: desktop ( -- )
   games-open? if s" Desktop" run-desktop exit then   \ it says which one is open
   s" Desktop" run-desktop   games-keep
   games-open? if
     ui-newest to desk-window   ui-closed-xt to desk-closed   ['] desktop-closed ui-onclosed
   then ;

: build ( -- )   \ two buttons a row: one column is too high for a phone
   s" Lugforth" ui-window   ui-this to games-win
   s" Lugforth: programs in native windows (IUP)" ui-label
   s"  " ui-label   ui-last to games-say
   150 ui-button-width
   ui-row[ s" QARANTA" ['] qaranta ui-button   s" Chess" ['] chess ui-button ]ui-row
   ui-row[ s" Draughts" ['] draughts ui-button   s" Reversi" ['] reversi ui-button ]ui-row
   ui-row[ s" Hexxataxx" ['] hexxataxx ui-button   s" Halebarde" ['] halebarde ui-button ]ui-row
   ui-row[ s" Pig (dice)" ['] pig ui-button   s" Draw" ['] draw ui-button ]ui-row
   ui-row[ s" Converter" ['] convert ui-button   s" Calculator" ['] rpn ui-button ]ui-row
   ui-row[ s" Lugforth live" ['] live ui-button   s" Desktop" ['] desktop ui-button ]ui-row
   ui-row[ s" Royal Game of Ur" ['] ur ui-button   s" Mortelle" ['] mortelle ui-button ]ui-row
   0 ui-button-width
   s" View" ui-menu[
     s" Dark mode" ['] games-dark! ui-check-item to games-dark
   ]ui-menu
   games-tick   ['] games-tick ui-ondark   ['] games-closed ui-onclosed ;

[defined] start-no-run [if] [else]
games-keep
build
ui-run
[then]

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

\ The list of the games made with the ui words: a button for each.
\   lugforth examples/games/ui_games.fs      (in Termux: lugforth-games)
\ Needs a ui library (docs/en/10_UI.md). A game opens in a window of its own above the
\ list, which stays; closing it (Back on Android) comes back to the list. One game at a
\ time: they share one Forth, so the settings (ui_prefs.fs) are those of the last loaded.
\ The files of the games are run as they are: a window made while ui-run runs is shown
\ beside the first one, and their own ui-run returns at once.

ui

\ the games end with `ui-run bye`: here bye comes back to the list
: bye ( -- ) ;

0 value games-win    \ the window of the list
0 value games-say    \ its last line
0 value games-dark   \ the tick of Dark mode
create games-title 32 allot   \ the game that is open, or was
create games-line 80 allot   0 value games-line#
: games-line+ ( a n -- )
   80 games-line# - min 0 max >r  games-line games-line# + r@ cmove  r> +to games-line# ;
: games-line! ( a n -- )   \ shown under the list
   games-line+  games-line games-line# games-say ui-text!  0 to games-line# ;
\ the window made last, when it is still there: a game may close its window and make
\ another one (Halebarde, for its other language)
: games-open? ( -- f )   ui-newest games-win <> ;
: games-tick ( -- )   ui-dark@ games-dark ui-value! ;
: games-closed ( win -- )
   ui-newest = if games-win to ui-newest then
   ['] games-tick ui-ondark ;   \ the word of the game went with its window

\ Each game takes some 200 KB of the dictionary: the next one takes its place. Its words
\ can go then: its window is closed, with its actions and its timers, and none of them runs.
0 value games-here   0 value games-last   0 value games-voc
: games-keep ( -- )   get-current to games-voc  games-voc @ to games-last  here to games-here ;
: games-forget ( -- )   games-last games-voc !  games-here here - allot ;

: games-run ( file n title n -- )
   games-open? if
     2drop 2drop  ui-newest ui-front
     games-title count games-line+  s"  is open: close it first" games-line!  exit
   then
   31 min games-title place
   s" " games-line!  games-forget
   get-order n>r  get-current >r
   ['] included catch ?dup if
     >r 2drop  games-title count games-line+  s" : error " games-line+
     r> dup abs 0 <# #s rot sign #> games-line!
   then
   r> set-current  nr> set-order ;

: game: ( "name" "file" -- )   \ name ( title n -- ) runs that file, beside this one
   create  parse-name  dup c,  here over allot  swap cmove
   does> count 2swap games-run ;
game: play-chess chess/ui_chess.fs
game: play-draughts draughts/ui_draughts.fs
game: play-reversi reversi/ui_reversi.fs
game: play-qaranta qaranta/ui_qaranta.fs
game: play-hexxataxx hexxataxx/ui_hexxataxx.fs
game: play-halebarde halebarde/ui_halebarde.fs
game: play-pig pig/ui_pig.fs
game: play-mortelle mortelle/ui_mortelle.fs
game: play-ur ur/ui_ur.fs

: chess ( -- )   s" Chess" play-chess ;
: draughts ( -- )   s" Draughts" play-draughts ;
: reversi ( -- )   s" Reversi" play-reversi ;
: qaranta ( -- )   s" QARANTA" play-qaranta ;
: hexxataxx ( -- )   s" Hexxataxx" play-hexxataxx ;
: halebarde ( -- )   s" Halebarde" play-halebarde ;
: pig ( -- )   s" Pig" play-pig ;
: mortelle ( -- )   s" Mortelle" play-mortelle ;
: ur ( -- )   s" Royal Game of Ur" play-ur ;

: games-dark! ( -- )   games-dark ui-value@ ui-dark! ;
: games-build ( -- )
   s" Games" ui-window   ui-this to games-win
   s" Choose a game:" ui-label
   180 ui-button-width
   s" Chess" ['] chess ui-button
   s" Draughts" ['] draughts ui-button
   s" Reversi" ['] reversi ui-button
   s" QARANTA" ['] qaranta ui-button
   s" Hexxataxx" ['] hexxataxx ui-button
   s" Halebarde et Gonfanon" ['] halebarde ui-button
   s" Pig (dice)" ['] pig ui-button
   s" Mortelle" ['] mortelle ui-button
   s" Royal Game of Ur" ['] ur ui-button
   0 ui-button-width
   s"  " ui-label   ui-last to games-say
   s" View" ui-menu[
     s" Dark mode" ['] games-dark! ui-check-item to games-dark
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   games-tick   ['] games-tick ui-ondark   ['] games-closed ui-onclosed ;

[defined] ui-games-no-run [if] [else]
games-keep
games-build
ui-run
0 terminate
[then]

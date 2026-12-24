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

\ Tests of the window words: make -C ports/iup test (needs a display).

needs ../../common/testing.fs

ui

0 value t-entry   0 value t-check   0 value t-list   0 value t-choice
0 value t-slider  0 value t-text    0 value t-label
0 value t-b1      0 value t-b2      0 value t-b3
0 value t-tick
0 value hits

: t-hit   1 +to hits ;
: t-hit10   10 +to hits ;
: t-boom   -5 throw ;

: t-build
  s" Tests" ui-window
    s" avant" ui-label   ui-last to t-label
    ui-entry to t-entry
    ui-row[
      $c04020 $ffffff ui-button-color   \ coloured buttons: must still work
      s" un" ['] t-hit ui-button   ui-last to t-b1
      -1 -1 ui-button-color
      s" faux" ['] t-boom ui-button   ui-last to t-b2
      s" fin" ['] ui-quit ui-button   ui-last to t-b3
    ]ui-row
    s" case" ui-check to t-check
    ui-list to t-list   s" a" t-list ui-add   s" b" t-list ui-add
    ui-choice to t-choice   s" rouge" t-choice ui-add   s" vert" t-choice ui-add
    ui-slider to t-slider
    ui-textarea to t-text
  s" Fichier" ui-menu[   s" Dix" ['] t-hit10 ui-item
    s" Coche" ['] t-hit ui-check-item to t-tick   ]ui-menu ;

: test-text
  t-build
  t-label ui-text@ s" avant" compare 0 =assert
  s" héllo" t-entry ui-text!   t-entry ui-text@ s" héllo" compare 0 =assert
  s" après" t-label ui-text!   t-label ui-text@ s" après" compare 0 =assert
  t-entry ui-text@ nip 6 =assert ;

: test-values
  t-build
  t-check ui-value@ 0 =assert   -1 t-check ui-value!   t-check ui-value@ -1 =assert
  t-list ui-value@ 0 =assert   2 t-list ui-value!   t-list ui-value@ 2 =assert
  t-choice ui-value@ 1 =assert
  42 t-slider ui-value!   t-slider ui-value@ 42 =assert
  t-tick 0<> -1 =assert
  t-tick ui-value@ 0 =assert   -1 t-tick ui-value!   t-tick ui-value@ -1 =assert
  0 t-tick ui-value!   t-tick ui-value@ 0 =assert ;

( A tick set before the window is shown is still there once it is. )
0 value tick-seen
: t-read-tick   t-tick ui-value@ to tick-seen   ui-quit ;
: test-tick-shown
  t-build   -1 t-tick ui-value!   0 to tick-seen
  s" lire" ['] t-read-tick ui-button   ui-last ui-test-press
  ui-run   tick-seen -1 =assert ;

( The presses are queued, then ui-run obeys them: the one that fails must not stop it. )
e: test-run   ( evaluated at run time, after only forth: ui again )
  ui
  t-build   0 to hits
  t-b1 ui-test-press   t-b2 ui-test-press   t-b1 ui-test-press   t-b3 ui-test-press
  ui-run
  hits 2 =assert
  out: ui: error -5 in an action
;e

: test-after-run   ( shown, then another window )
  t-build   0 to hits
  t-b1 ui-test-press   t-b3 ui-test-press   ui-run
  t-build   t-b1 ui-test-press   t-b3 ui-test-press   ui-run
  hits 2 =assert ;

0 value kinds   0 value last-x   0 value last-y
: t-mouse   kinds 10 * ui-mouse-kind + to kinds   ui-mouse to last-y to last-x ;

: t-canvas   s" Dessin" ui-window   100 80 ['] t-mouse ui-canvas ;

: test-drawing
  t-canvas
  10 10 ui-pixel@ $ffffff =assert
  -1 0 ui-pixel@ -1 =assert
  $ff0000 ui-ink   1 ui-pen   0 0 20 20 ui-line
  10 10 ui-pixel@ $ff0000 =assert   10 12 ui-pixel@ $ffffff =assert
  $00ff00 ui-ink   30 10 60 40 ui-rect
  30 25 ui-pixel@ $00ff00 =assert   60 40 ui-pixel@ $00ff00 =assert   45 25 ui-pixel@ $ffffff =assert
  $0000ff ui-ink   50 55 15 ui-circle
  65 55 ui-pixel@ $0000ff =assert   50 40 ui-pixel@ $0000ff =assert   50 55 ui-pixel@ $ffffff =assert
  ui-keep   ui-erase   10 10 ui-pixel@ $ffffff =assert
  ui-restore   10 10 ui-pixel@ $ff0000 =assert
  $123456 ui-ink   9 ui-pen   80 20 ui-dot
  84 20 ui-pixel@ $123456 =assert   86 20 ui-pixel@ $ffffff =assert
  ( far outside: cut, not a long loop )
  -5 -5 1000000000 5 ui-line ;

create t-points 32 cells allot
: t-point! ( x y i -- )   2* cells t-points + >r  r@ cell+ !  r> ! ;
: test-polygon   ( sixteenths of a pixel; an edge in the middle of a pixel mixes )
  t-canvas   $000000 ui-ink
  160 160 0 t-point!  488 160 1 t-point!  488 320 2 t-point!  160 320 3 t-point!
  t-points 4 ui-polygon
  10 10 ui-pixel@ 0 =assert   29 19 ui-pixel@ 0 =assert
  9 10 ui-pixel@ $ffffff =assert   10 20 ui-pixel@ $ffffff =assert
  30 10 ui-pixel@ $808080 =assert
  ( far outside, and too few points: cut or nothing )
  -100000 -100000 0 t-point!  100000000 0 1 t-point!  0 100000000 2 t-point!
  t-points 3 ui-polygon   t-points 2 ui-polygon ;

0 value t-w   0 value t-h
: t-resized   t-w 0= if ui-canvas-size to t-h to t-w ui-quit then ;
: t-grow   140 90 ui-test-resize ;
: test-resize
  t-canvas   ['] t-resized ui-onresize
  ui-canvas-size 80 =assert 100 =assert
  $ff0000 ui-ink  1 ui-pen  50 50 ui-dot
  120 60 ui-test-resize   ui-canvas-size 60 =assert 120 =assert
  50 50 ui-pixel@ $ff0000 =assert   110 10 ui-pixel@ $ffffff =assert
  100 70 ui-pixel@ -1 =assert
  ( shown: the action of ui-onresize runs )
  s" fin" ['] ui-quit ui-button
  0 to t-w   100 ['] t-grow ui-after   3000 ['] ui-quit ui-after
  ui-run
  t-w 0> -1 =assert ;

: test-png
  t-canvas   1 ui-pen   ( the pen stays from a window to the next )
  $ff0000 ui-ink  5 5 ui-dot   $00ff00 ui-ink  6 5 ui-dot   $0000ff ui-ink  7 5 ui-dot
  s" ../../out/iup/test.png" ui-picture-save -1 =assert
  ui-erase
  s" ../../out/iup/test.png" ui-picture-load -1 =assert
  5 5 ui-pixel@ $ff0000 =assert   6 5 ui-pixel@ $00ff00 =assert
  7 5 ui-pixel@ $0000ff =assert   8 5 ui-pixel@ $ffffff =assert
  s" no/such/file.png" ui-picture-load 0 =assert ;

: test-mouse
  t-canvas   0 to kinds
  3 4 ui-down ui-test-mouse   5 6 ui-drag ui-test-mouse   -2 90 ui-up ui-test-mouse
  ( the close box is not there to press: a button after the events )
  s" fin" ['] ui-quit ui-button   ui-last ui-test-press
  ui-run
  kinds 123 =assert   last-x -2 =assert   last-y 90 =assert ;

( A button with a picture: pressed like the others. )
0 value hovers
: t-hover   hovers 10 * ui-mouse-kind + to hovers   ui-mouse to last-y to last-x ;
: test-hover
  t-canvas   ['] t-hover ui-onhover   0 to hovers   -1 ui-hand   0 ui-hand
  \ two moves in a row: only the last one is told
  1 2 ui-hover ui-test-mouse   8 9 ui-hover ui-test-mouse
  s" fin" ['] ui-quit ui-button   ui-last ui-test-press
  ui-run
  hovers ui-hover =assert   last-x 8 =assert   last-y 9 =assert ;

( A button with a picture: pressed like the others. )
create t-pixels 8 8 * 4 * allot
: test-picture-button
  t-pixels 8 8 * 4 * 200 fill
  s" Image" ui-window
    t-pixels 8 8 ['] t-hit ui-picture-button   ui-last to t-b1
    s" fin" ['] ui-quit ui-button   ui-last to t-b3
  0 to hits   t-b1 ui-test-press   t-b3 ui-test-press   ui-run
  hits 1 =assert ;

( Keys and the timer: the last one, 30 ms later, ends the run. )
0 value keys
: t-key   keys 1000 * ui-key + to keys ;
: test-key-timer
  s" Temps" ui-window   s" x" ui-label   ['] t-key ui-onkey
  0 to keys  97 ui-test-key  98 ui-test-key
  30 ['] ui-quit ui-after
  ui-run
  keys 97098 =assert ;

( Two windows: one made by an action of the first, while ui-run runs. )
0 value w2-hit   0 value w2-quit   0 value seen-win   0 value closed-win   0 value n-after
: t-in-2   ui-this to seen-win ;
: t-closed ( win -- )   to closed-win ;
: t-second
  s" Second" ui-window
    s" deux" ['] t-in-2 ui-button   ui-last to w2-hit
    s" fermer" ['] ui-quit ui-button   ui-last to w2-quit
  ui-run ;   \ shown, and back at once
: t-open
  t-second
  w2-hit ui-test-press   w2-quit ui-test-press   t-b1 ui-test-press ;
: t-check-closed   t-second  ui-n to n-after  w2-quit ui-test-press  t-b2 ui-test-press ;
: test-two-windows
  -1 to seen-win  -1 to closed-win
  ['] t-closed ui-onclosed
  s" Premier" ui-window
    s" ouvrir" ['] t-open ui-button   ui-last to t-b3
    s" encore" ['] t-check-closed ui-button   ui-last to t-b1
    s" fin" ['] ui-quit ui-button   ui-last to t-b2
  t-b3 ui-test-press
  ui-run
  0 ui-onclosed
  seen-win 1 =assert   closed-win 1 =assert   ui-n 0 =assert
  n-after 5 =assert ;   \ the actions of the closed window were given again

( Text on the canvas, and a widget hidden )
: test-print
  s" Texte" ui-window   64 16 0 ui-canvas   s" x" ui-label   ui-last to t-label
  $ff0000 ui-ink   s" A" 0 0 ui-print
  3 0 ui-pixel@ $ff0000 =assert   0 0 ui-pixel@ $ffffff =assert
  2 ui-print-scale   s" é" 16 0 ui-print   1 ui-print-scale
  0 0 ui-pixel@ $ffffff =assert
  0 t-label ui-visible!   -1 t-label ui-visible!
  ui-this 0 =assert ;

[defined] skip-desktop 0= [if]   \ Termux:GUI has no windows inside a window
( A desktop: the windows made after ui-area[ are frames inside it )
create t-pic 16 16 * 4 * allot   t-pic 16 16 * 4 * $80 fill
0 value t-icon   0 value inner-win   0 value after-close
: t-inner
  s" Inside" ui-window
    s" deux" ['] t-in-2 ui-button   ui-last to w2-hit
    s" fermer" ['] ui-quit ui-button   ui-last to w2-quit
    s" Menu" ui-menu[ s" item" ['] t-hit ui-item ]ui-menu
  ui-this to inner-win
  ui-run
  inner-win ui-front   ui-maximize   inner-win ui-front ;
: t-late   ui-this to after-close  ui-quit ;
: t-desk-steps   t-inner  w2-hit ui-test-press   w2-quit ui-test-press ;
: t-desk-closed ( win -- )   \ the inner window closed: a timer made now belongs to the desktop
  to closed-win  10 ['] t-late ui-after ;
: test-desktop
  -1 to seen-win  -1 to closed-win  -1 to after-close
  ['] t-desk-closed ui-onclosed
  s" Desk" ui-window
    ui-row[
      t-pic 16 16 ui-picture-menu[ s" un" ['] t-hit ui-item ]ui-picture-menu
      s" task" ['] t-hit ui-button
    ]ui-row
    ui-area[
      t-pic 16 16 s" icon" ['] t-desk-steps ui-icon  ui-last to t-icon
      40 30 t-icon ui-move
    ]ui-area
    $305070 ui-area-colour!
  t-icon ui-test-press
  3000 ['] ui-quit ui-after
  ui-run
  0 ui-onclosed
  seen-win inner-win =assert   closed-win inner-win =assert   after-close 0 =assert ;
[then]

( The widgets of the second batch: frame, radio group, tabs, spin box, progress bar, switch,
  tree, table. Tree lines wait for the window to be shown, then are made in order. )
0 value m-r1   0 value m-r2   0 value m-tabs   0 value m-spin   0 value m-prog   0 value m-sw
0 value m-tree   0 value m-table   0 value m-lab   0 value m-ran   0 value m-split
: m-build
  s" Plus" ui-window
    s" Cadre" ui-frame[
      s" etiquette" ui-label   ui-last to m-lab
      ui-radio[ s" A" ui-option to m-r1   s" B" ui-option to m-r2 ]ui-radio
    ]ui-frame
    ui-tabs[
      s" Un" ui-tab[ s" page un" ui-label ]ui-tab
      s" Deux" ui-tab[ s" page deux" ui-label ]ui-tab
    ]ui-tabs   ui-last to m-tabs
    ui-split[
      ui-col[ s" gauche" ui-label ]ui-col
      ui-col[ s" droite" ui-label ]ui-col
    ]ui-split   ui-last to m-split
    ui-spin to m-spin   5 50 m-spin ui-spin-range!   32 m-spin ui-value!
    ui-progress to m-prog   70 m-prog ui-value!
    ui-switch to m-sw
    ui-tree to m-tree
    s" Figures" 0 -1 m-tree ui-tree-add   s" Autre" 1 0 m-tree ui-tree-add
    s" triangle" 1 -1 m-tree ui-tree-add  s" isocele" 2 0 m-tree ui-tree-add
    s" Haut" 0 0 m-tree ui-tree-add
    3 ui-table to m-table
    s" ID" 0 1 m-table ui-table-cell!   s" Nom" 0 2 m-table ui-table-cell!
    m-table ui-table-add   s" 1" 1 1 m-table ui-table-cell!   s" Alice" 1 2 m-table ui-table-cell!
    m-table ui-table-add   s" 2" 2 1 m-table ui-table-cell!   s" Bob" 2 2 m-table ui-table-cell!
    s" fin" ['] ui-quit ui-button   ui-last to t-b3 ;

: m-act   ( runs with the window shown: the tree lines are there now )
  -1 to m-ran
  m-spin ui-value@ 32 =assert   m-prog ui-value@ 70 =assert
  m-sw ui-value@ 0 =assert   -1 m-sw ui-value!   m-sw ui-value@ -1 =assert
  m-r1 ui-value@ -1 =assert   m-r2 ui-value@ 0 =assert
  -1 m-r2 ui-value!   m-r1 ui-value@ 0 =assert   m-r2 ui-value@ -1 =assert
  m-tabs ui-value@ 1 =assert   2 m-tabs ui-value!   m-tabs ui-value@ 2 =assert
  m-tree ui-value@ 1 =assert   4 m-tree ui-value!   m-tree ui-value@ 4 =assert
  s" Nouveau" 1 -1 m-tree ui-tree-add   ( added while shown )
  1 m-table ui-value!   m-table ui-value@ 1 =assert
  2 m-table ui-value!   m-table ui-value@ 2 =assert
  80 m-prog ui-value!   m-prog ui-value@ 80 =assert
  10 m-spin ui-value!   m-spin ui-value@ 10 =assert
  m-split ui-value@ 1 1000 within -1 =assert   400 m-split ui-value!   m-split ui-value@ 1 1000 within -1 =assert
  $c00000 m-lab ui-label-colour!   m-lab ui-bold!
  ui-quit ;

: test-more
  0 to m-ran   m-build   20 ['] m-act ui-after
  ui-run   m-ran -1 =assert ;

run-tests
bye

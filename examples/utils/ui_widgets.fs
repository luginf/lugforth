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

\ A sample of every widget of the ui words, in one window: buttons, labels, ticks, a
\ switch, radio buttons, text boxes, a number box, lists, a table, tabs, a slider, a
\ progress bar, a canvas and a tree. The layout follows the "Sample" window of the
\ iup-go project (https://github.com/gen2brain/iup-go, MIT license), drawn again here:
\ the pictures are our own.
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md), or the web build:
\   lugforth examples/utils/ui_widgets.fs
\   terminal.html?run=ui_widgets.fs

ui

( ---- Two small pictures of our own, made in memory: a ring and a disc ---- )
24 constant icon-size
create ring-pic icon-size dup * 4 * allot
create disc-pic icon-size dup * 4 * allot

: pixel-at ( pic x y -- a )   icon-size * + 4 * + ;
: put-pixel ( r g b o a -- )   >r  r@ 3 + c!  r@ 2 + c!  r@ 1+ c!  r> c! ;

0 value dist
: paint-icons ( -- )
   icon-size 0 do icon-size 0 do
      i 12 - dup * j 12 - dup * + to dist   ( squared distance to the centre )
      dist 100 < dist 49 > and if  60 90 190 255   else 0 0 0 0  then   ring-pic i j pixel-at put-pixel
      dist 121 < if  230 120 60 255   else 0 0 0 0  then   disc-pic i j pixel-at put-pixel
   loop loop ;

( ---- The widgets we read or change later ---- )
0 value w-slider   0 value w-progress   0 value w-tree   0 value w-table
0 value w-tabs     0 value w-spin       0 value w-note   0 value w-entry
0 value w-list     0 value w-choice

: say ( a n -- )   w-note ui-text! ;
: on-button     s" Button pressed" say ;
: on-picture    s" Picture button pressed" say ;
: on-slider     w-slider ui-value@ w-progress ui-value! ;
: on-spin       s" Number changed" say ;
: on-tabs       s" Tab changed" say ;
: on-tree       s" Tree line chosen" say ;
: on-table      s" Table row chosen" say ;
: on-tick       s" Tick or radio changed" say ;
: about         s" ui_widgets.fs: one of each widget of the ui words." ui-message ;

( ---- The canvas: a small scene drawn with the canvas words ---- )
: scene ( -- )
   $cfe5ff ui-ink   0 0 299 119 ui-fill
   $3a7d44 ui-ink   0 92 299 119 ui-fill
   $ffd23f ui-ink   2 ui-pen   16 0 do  252 26 i ui-circle  loop
   $2a2a6a ui-ink   2 ui-print-scale
   s" Hello, Lugforth!" 22 52 ui-print ;
: canvas-event ( -- ) ;

( ---- The window ---- )
: tree-lines
   s" Figures"     0 -1 w-tree ui-tree-add
   s" Other"       1  0 w-tree ui-tree-add
   s" triangle"    1 -1 w-tree ui-tree-add
   s" equilateral" 2  0 w-tree ui-tree-add
   s" isoceles"    2  0 w-tree ui-tree-add
   s" scalene"     2  0 w-tree ui-tree-add ;

: cell ( a n row col -- )   w-table ui-table-cell! ;
: fill-table
   s" ID" 0 1 cell   s" Name" 0 2 cell   s" Age" 0 3 cell   s" City" 0 4 cell
   5 0 do w-table ui-table-add loop
   s" 1" 1 1 cell  s" Alice"   1 2 cell  s" 25" 1 3 cell  s" NYC"     1 4 cell
   s" 2" 2 1 cell  s" Bob"     2 2 cell  s" 30" 2 3 cell  s" LA"      2 4 cell
   s" 3" 3 1 cell  s" Charlie" 3 2 cell  s" 35" 3 3 cell  s" Chicago" 3 4 cell
   s" 4" 4 1 cell  s" Diana"   4 2 cell  s" 28" 4 3 cell  s" Boston"  4 4 cell
   s" 5" 5 1 cell  s" Eve"     5 2 cell  s" 32" 5 3 cell  s" Seattle" 5 4 cell ;

: build
   paint-icons
   s" Sample" ui-window
   s" Submenu 1" ui-menu[
      s" About" ['] about ui-item
      s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Item 3" ui-menu[ s" Item 3a" ['] on-button ui-item ]ui-menu
   s" Item 4" ui-menu[ s" Item 4a" ['] on-button ui-item ]ui-menu

   ui-row[
      s" Button" ui-frame[
         s" Button Text" ['] on-button ui-button
         ring-pic icon-size icon-size ['] on-picture ui-picture-button
         ui-row[
            disc-pic icon-size icon-size ['] on-picture ui-picture-button
            ring-pic icon-size icon-size ['] on-picture ui-picture-button
         ]ui-row
      ]ui-frame
      s" Label" ui-frame[
         s" Label text" ui-label
         s" Bold Label" ui-label   ui-last ui-bold!
         s" Colored Label" ui-label   $2030e0 ui-last ui-label-colour!
         s" Highlighted" ui-label   $b06000 ui-last ui-label-colour!
      ]ui-frame
      s" Toggle" ui-frame[
         s" Toggle Text" ui-check   -1 swap ui-value!
         ui-switch drop
         ui-radio[
            s" Toggle Text" ui-option   -1 swap ui-value!
            s" Toggle Text" ui-option drop
         ]ui-radio
      ]ui-frame
      s" Text" ui-frame[
         ui-entry to w-entry   s" Single Line Text" w-entry ui-text!
         ui-textarea   s\" Multiline Text\nSecond Line\nThird Line" rot ui-text!
         ui-spin to w-spin   0 100 w-spin ui-spin-range!   32 w-spin ui-value!
         ['] on-spin ui-onchange
      ]ui-frame
      s" List" ui-frame[
         ui-list to w-list
         s" Item 1 Text" w-list ui-add   s" Item 2 Text" w-list ui-add   s" Item 3 Text" w-list ui-add
         1 w-list ui-value!
         ui-choice to w-choice
         s" Item 1 Text" w-choice ui-add   s" Item 2 Text" w-choice ui-add   s" Item 3 Text" w-choice ui-add
         3 w-choice ui-value!
      ]ui-frame
   ]ui-row

   ui-row[
      s" Table" ui-frame[
         4 ui-table to w-table   fill-table   2 w-table ui-value!
         ['] on-table ui-onchange
      ]ui-frame
      ui-col[
         s" Tabs" ui-frame[
            ui-tabs[
               s" Tab Title 0" ui-tab[ s" The first page." ui-label ]ui-tab
               s" Tab Title 1" ui-tab[ s" The second page." ui-label ]ui-tab
               s" Tab Title 2" ui-tab[ s" The third page." ui-label ]ui-tab
            ]ui-tabs   ui-last to w-tabs   ['] on-tabs ui-onchange
         ]ui-frame
         ui-row[
            s" Val" ui-frame[
               ui-slider to w-slider   35 w-slider ui-value!   ['] on-slider ui-onchange
            ]ui-frame
            s" ProgressBar" ui-frame[
               ui-progress to w-progress   35 w-progress ui-value!
            ]ui-frame
         ]ui-row
      ]ui-col
   ]ui-row

   ui-row[
      s" Canvas" ui-frame[
         300 120 ['] canvas-event ui-canvas   scene
      ]ui-frame
      s" Tree" ui-frame[
         ui-tree to w-tree   tree-lines   ['] on-tree ui-onchange
      ]ui-frame
   ]ui-row
   s" Ready" ui-label   ui-last to w-note ;

build
ui-run
bye

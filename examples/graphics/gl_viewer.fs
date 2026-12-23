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

\ A viewer of OBJ models: a window of buttons (the ui words) and a 3D window
\ (the opengl words). Open... asks for a file with the selector of the system;
\ its MTL file (the mtllib line) is read from the same folder.
\   lugforth examples/graphics/gl_viewer.fs
\ In the 3D window: drag to turn, the wheel zooms, Esc leaves. Linux only
\ (it needs the two windows at once); see docs/en/11_GL.md.

opengl also ui
include gl_scene.fs
include gl_obj.fs

( ---- Where the 3D window goes, so that the buttons do not cover it ---- )
also posix
z" SDL_SetWindowPosition" 3 sdl SDL_SetWindowPosition ( a x y -- n )
previous

( ---- What is shown ---- )
0 value model-buffer   0 value model-count
0 value yaw   0 value pitch   0 value tilt
500 value far           ( the eye, in hundredths: the model is 2 across )
-1 value spinning
create backdrop 4 sfloats allot
0.20e backdrop sf!  0.23e backdrop 4 + sf!  0.30e backdrop 8 + sf!  1e backdrop 12 + sf!
create file-name 1024 allot   0 value file-name#
0 value w-name   0 value w-info

( ---- Texts ---- )
create said 1100 allot   0 value said#
: text0 ( -- )   0 to said# ;
: text+ {: a n :}   n 1100 said# - min to n   a said said# + n move   said# n + to said# ;
: number+ ( n -- )   0 <# #s #> text+ ;
: show ( w -- )   >r said said# r> ui-text! ;
: tell ( a n -- )   text0 text+  w-info show ;
( ---- Fitting a model: its middle at 0, its largest side 2 ---- )
create low 3 sfloats allot   create high 3 sfloats allot
fvariable widest
: corner-at ( start i axis -- a )   4 * swap corner-size * + + ;
: bounds {: start n | v k :}   ( start n -- )
  3 0 do 1e30 low i 4 * + sf!  -1e30 high i 4 * + sf! loop
  0 to v
  begin v n < while
    0 to k
    begin k 3 < while
      start v k corner-at sf@
      fdup low k 4 * + sf@ fmin low k 4 * + sf!
      high k 4 * + sf@ fmax high k 4 * + sf!
      k 1+ to k
    repeat
    v 1+ to v
  repeat ;
: fit {: start n | v k :}   ( start n -- )   ( n corners from start )
  start n bounds
  0e  3 0 do high i 4 * + sf@ low i 4 * + sf@ f- fmax loop  widest sf!
  widest sf@ f0= if 1e widest sf! then
  0 to v
  begin v n < while
    0 to k
    begin k 3 < while
      start v k corner-at dup sf@
      low k 4 * + sf@ high k 4 * + sf@ f+ 2e f/ f-   2e f* widest sf@ f/
      sf!
      k 1+ to k
    repeat
    v 1+ to v
  repeat ;

( ---- Loading ---- )
: exists? ( a n -- f )   r/o open-file if drop 0 else close-file drop -1 then ;
: size-of ( a n -- bytes )
  r/o open-file if drop -1 else dup file-size throw d>s  swap close-file drop then ;
: trim-end {: a n :}   ( a n -- a n' )
  begin n 0> if a n 1- + c@ 33 < else 0 then while n 1- to n repeat  a n ;
: mtllib {: a n | found found# :}   ( a n -- name-a name-n )   ( of an OBJ text; 0 0 for none )
  a n obj-text
  begin obj-line while
    obj-word s" mtllib" compare 0= if
      obj-word drop to found   obj-ln-end found - to found#
    then
  repeat
  found found# trim-end ;
also internals
: folder-of ( a n -- a n' )   dirname ;
: join ( dir n name n -- a n )   path-join ;
previous
: colors-for {: obj obj# path path# | name name# :}   ( obj n path n -- )
  0 0 obj-colors
  obj obj# mtllib to name# to name
  name# 0= if exit then
  path path# folder-of  name name#  join
  2dup exists? if gl-file obj-colors else 2drop then ;
: read-model {: path path# | obj obj# mesh bytes :}   ( a n -- )
  path path# gl-file to obj# to obj
  obj obj# path path# colors-for
  1e obj-scale sf!  0e obj-dx sf!  0e obj-dy sf!  0e obj-dz sf!
  obj obj# obj-mesh to bytes to mesh
  bytes 0= if ." viewer: no face in this file" cr -24 throw then
  mesh bytes corner-size / fit
  model-buffer if model-buffer gl-delete-buffer then
  mesh bytes gl-buffer to model-buffer
  bytes corner-size / to model-count ;
: reset-view ( -- )   30 to yaw  20 to pitch  0 to tilt  500 to far ;
: describe ( -- )
  text0 file-name file-name# base-name text+  w-name show
  text0 model-count 3 / number+ s"  triangles" text+  w-info show ;
: show-model {: a n | size mark ior :}   ( a n -- )
  a n size-of to size
  size 0< if s" No such file." tell exit then
  size 8 * remaining > if s" This model is too large for the memory." tell exit then
  align here to mark
  a n ['] read-model catch to ior
  mark here - allot     ( the card has the corners: the texts and tables go )
  ior if 2drop s" This file could not be read as an OBJ model." tell exit then
  n 1024 min to file-name#   a file-name file-name# move
  reset-view describe ;

( ---- The 3D window ---- )
0 value held   0 value drag-x   0 value drag-y
: control ( -- )
  LEFT-BUTTON pressed? if
    held if mouse-x drag-x - 2/ yaw + to yaw   mouse-y drag-y - 2/ pitch + to pitch then
    mouse-x to drag-x   mouse-y to drag-y   -1 to held
  else
    0 to held
    spinning if yaw 1+ to yaw then
  then
  pitch -89 max 89 min to pitch
  far wheel 40 * - 150 max 2000 min to far ;
: camera {: | w h :}
  gl-size to h to w
  projection w h m-perspective
  yaw view-turn m-turn-y   tilt seen m-turn-x   view-turn seen model m*
  pitch view-turn m-turn-x
  0 0 far negate view-move m-move
  view-move view-turn view m*
  view model seen m*
  projection seen mvp m* ;
: draw ( -- )
  camera
  backdrop gl-clear
  model-count if scene-use  model-buffer model-count corners-of then ;
defer next-frame
: frame ( -- )
  events
  quit? key-esc pressed? or if ui-quit exit then
  control draw gl-flip
  15 ['] next-frame ui-after ;
' frame is next-frame

( ---- The buttons ---- )
: open-file... ( -- )
  ui-file-open dup if show-model else 2drop then ;
: spin ( -- )   spinning 0= to spinning ;
: nearer ( -- )   far 4 * 5 / 150 max to far ;
: farther ( -- )   far 5 * 4 / 2000 min to far ;
: upright ( -- )   tilt 90 - -360 mod to tilt ;   ( many models have z up )
: build ( -- )
  s" OBJ viewer" ui-window
    s" No model" ui-label   ui-last to w-name
    s" " ui-label   ui-last to w-info
    s" Open..." ['] open-file... ui-button
    ui-row[
      s" Zoom +" ['] nearer ui-button
      s" Zoom -" ['] farther ui-button
    ]ui-row
    ui-row[
      s" Spin" ['] spin ui-button
      s" Turn upright" ['] upright ui-button
    ]ui-row
    ui-row[
      s" Reset view" ['] reset-view ui-button
      s" Quit" ['] ui-quit ui-button
    ]ui-row ;

also internals
sourcedirname 2constant viewer-folder
: first-model ( -- )   ( the house of the demo, to begin with )
  viewer-folder s" gl_house.obj" path-join show-model ;
previous

: viewer ( -- )
  720 540 gl-screen   s" OBJ viewer: the model" title
  window-handle 40 80 SDL_SetWindowPosition drop
  scene-program   reset-view   build   first-model
  0 ['] next-frame ui-after
  ui-run
  gl-close ;

[defined] gl-viewer-no-run [if] [else]
viewer bye
[then]

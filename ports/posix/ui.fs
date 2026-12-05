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

\ Native windows, for Linux (GTK3), Haiku and Windows: `ui` loads the words, see
\ docs/en/UI.md. The work is done in a library opened when `ui` is typed, nothing of it
\ is in lugforth: liblugiup.so or liblugiup.dll (IUP, ports/iup) or, on Haiku,
\ liblughaiku.so (ports/haiku). The Windows boot includes this file too.

: ui r|

forth also posix also structures also internals
[DEFINED] windows [IF] also windows [ELSE] also internals [THEN]

( ---- Finding the library; nothing runs before `ui`: the static binary has no readlink ---- )
definitions   ( into internals, the top of the search order )
z" getenv" 1 sysfunc ui-getenv
DEFINED? GetProcAddress [IF]   \ Windows
: ui-open? ( z -- f )   LoadLibraryA 0<> ;
: ui-has? ( h z -- f )   GetProcAddress 0<> ;   \ the library h has the function z
: ui-find ( -- z )   \ LUGFORTH_UI, then where Windows looks: beside lugforth.exe first
   z" LUGFORTH_UI" ui-getenv ?dup if
     dup c@ if
       dup ui-open? if exit then
       ." ui: cannot open LUGFORTH_UI: " z>s type cr -1 throw
     then drop then
   z" liblugiup.dll" dup ui-open? if exit then drop
   ." ui: liblugiup.dll is missing, it goes beside lugforth.exe (docs: UI.md)" cr
   -1 throw ;
[ELSE]
z" readlink" 3 sysfunc ui-readlink
create ui-path 1024 allot   variable ui-path#
create ui-exe 800 allot
: ui+ ( a n -- )   \ adds to the path being made, always zero terminated
   1000 ui-path# @ - min 0 max
   >r ui-path ui-path# @ + r@ cmove r> ui-path# +!
   0 ui-path ui-path# @ + c! ;
: ui-exe-dir ( -- a n )   \ the folder of the running lugforth, with its last /
   z" /proc/self/exe" ui-exe 799 ui-readlink sign-extend
   dup 0> if ui-exe swap else drop 0 argv then
   begin dup if 2dup + 1- c@ [char] / <> else 0 then while 1- repeat ;
: ui-open? ( -- f )   ui-path RTLD_NOW dlopen 0<> ;
: ui-has? ( h z -- f )   dlsym 0<> ;   \ the library h has the function z
: ui-beside? ( a n -- f )   \ that name in the folder of lugforth, when it is known
   ui-exe-dir nip 0= if 2drop 0 exit then
   0 ui-path# !  ui-exe-dir ui+  ui+  ui-open? ;
: ui-system? ( a n -- f )   0 ui-path# !  ui+  ui-open? ;
: ui-find ( -- z )   \ LUGFORTH_UI, then beside lugforth, then where the system looks
   z" LUGFORTH_UI" ui-getenv ?dup if
     dup c@ if
       dup RTLD_NOW dlopen if exit then
       ." ui: cannot open LUGFORTH_UI: " z>s type cr -1 throw
     then drop then
   \ the native library of Haiku (ports/haiku), where it was built, before IUP
   s" ../haiku/liblughaiku.so" ui-beside? if ui-path exit then
   s" ../iup/liblugiup.so" ui-beside? if ui-path exit then
   s" liblughaiku.so" ui-beside? if ui-path exit then
   s" liblugiup.so" ui-beside? if ui-path exit then
   s" liblughaiku.so" ui-system? if ui-path exit then
   s" liblugiup.so" ui-system? if ui-path exit then
   ." ui: no library. Build it: make -C ports/iup, or ports/haiku (docs/en/UI.md)" cr
   -1 throw ;
[THEN]
also forth definitions previous

ui-find   ( the name of the library: the load stops here when there is none )
vocabulary ui
[defined] apps [if]   also forth  also apps definitions previous  transfer ui  previous   [then]
also ui definitions
shared-library lugiup
\ a function the library lacks (a library older than lugforth, as the one of an older
\ package): the word says so when it runs, the others still work
: ui-missing ( z "name" -- )
   create ,  does> @ ." ui: the library has no " z>s type
   ." , it is older than lugforth: build it again (docs/en/UI.md)" cr  -1 throw ;
: ui-fn ( z n "name" -- )   over ['] lugiup >body @ swap ui-has? if lugiup else drop ui-missing then ;

( ---- The functions of the library; each returns a value, dropped when it has none ---- )
z" lug_window" 2 ui-fn  lug-window         z" lug_done" 0 ui-fn  lug-done
z" lug_label" 2 ui-fn  lug-label           z" lug_button" 3 ui-fn  lug-button
z" lug_entry" 0 ui-fn  ui-entry            z" lug_textarea" 0 ui-fn  ui-textarea
z" lug_code" 0 ui-fn  ui-code
z" lug_check" 2 ui-fn  ui-check            z" lug_list" 0 ui-fn  ui-list
z" lug_choice" 0 ui-fn  ui-choice          z" lug_slider" 0 ui-fn  ui-slider
z" lug_last" 0 ui-fn  ui-last              z" lug_add" 3 ui-fn  lug-add
z" lug_clear" 1 ui-fn  lug-clear           z" lug_on_change" 2 ui-fn  lug-on-change
z" lug_row" 0 ui-fn  lug-row               z" lug_col" 0 ui-fn  lug-col
z" lug_end" 0 ui-fn  lug-end               z" lug_menu" 2 ui-fn  lug-menu
z" lug_menu_end" 0 ui-fn  lug-menu-end     z" lug_item" 3 ui-fn  lug-item
z" lug_set_text" 3 ui-fn  lug-set-text     z" lug_text" 1 ui-fn  lug-text
z" lug_value" 1 ui-fn  ui-value@           z" lug_set_value" 2 ui-fn  lug-set-value
z" lug_message" 2 ui-fn  lug-message       z" lug_file" 1 ui-fn  lug-file
z" lug_show" 0 ui-fn  lug-show             z" lug_wait" 0 ui-fn  lug-wait
z" lug_press" 1 ui-fn  lug-press           z" lug_test_mouse" 3 ui-fn  lug-test-mouse
z" lug_ask" 2 ui-fn  lug-ask               z" lug_set_title" 2 ui-fn  lug-set-title
z" lug_canvas" 3 ui-fn  lug-canvas         z" lug_ink" 1 ui-fn  lug-ink
z" lug_pen" 1 ui-fn  lug-pen               z" lug_dot" 2 ui-fn  lug-dot
z" lug_line" 4 ui-fn  lug-line             z" lug_rect" 4 ui-fn  lug-rect
z" lug_circle" 3 ui-fn  lug-circle         z" lug_erase" 0 ui-fn  lug-erase
z" lug_keep" 0 ui-fn  lug-keep             z" lug_restore" 0 ui-fn  lug-restore
z" lug_pixel" 2 ui-fn  lug-pixel           z" lug_save" 2 ui-fn  lug-save
z" lug_load" 2 ui-fn  lug-load             z" lug_mouse_kind" 0 ui-fn  ui-mouse-kind
z" lug_mouse_x" 0 ui-fn  lug-mouse-x       z" lug_mouse_y" 0 ui-fn  lug-mouse-y
z" lug_on_key" 1 ui-fn  lug-on-key         z" lug_key" 0 ui-fn  ui-key
z" lug_after" 2 ui-fn  lug-after           z" lug_test_key" 1 ui-fn  lug-test-key
z" lug_picture_button" 4 ui-fn  lug-picture-button   z" lug_colour" 1 ui-fn  lug-colour
z" lug_polygon" 2 ui-fn  lug-polygon       z" lug_on_resize" 1 ui-fn  lug-on-resize
z" lug_canvas_width" 0 ui-fn  lug-canvas-width
z" lug_canvas_height" 0 ui-fn  lug-canvas-height
z" lug_test_resize" 2 ui-fn  lug-test-resize
\ without lug_code: a plain box of text, the code not in colours
' lugiup >body @ z" lug_code" ui-has? 0= [IF] : ui-code ( -- w )   ui-textarea ; [THEN]

( ---- The actions: the library knows them by their number ---- )
256 constant ui-max
create ui-xts ui-max cells allot
0 value ui-n
0 value ui-running
0 value ui-quitting
0 value ui-close-xt   \ what the close box does, 0: it quits
: ui-id ( xt -- n )
   ui-n ui-max >= if ." ui: too many actions" cr -1 throw then
   ui-n cells ui-xts + !   ui-n 1+ dup to ui-n ;
: ui-do ( n -- )
   1- cells ui-xts + @ catch ?dup if ." ui: error " . ." in an action" cr then ;

( ---- The window and what it holds, from top to bottom ---- )
: ui-window ( a n -- )   \ a new window, with this title
   ui-running if ." ui: one window at a time" cr -1 throw then
   0 to ui-n  0 to ui-close-xt  lug-window 0= if ." ui: no display" cr -1 throw then ;
: ui-label ( a n -- )   lug-label drop ;
: ui-button ( a n xt -- )   ui-id lug-button drop ;
\ a button that shows a picture of w by h pixels, 4 bytes each: red, green, blue, opacity
: ui-picture-button ( a w h xt -- )   ui-id lug-picture-button drop ;
: ui-row[ ( -- )   lug-row drop ;   \ side by side, up to ]ui-row
: ]ui-row ( -- )   lug-end drop ;
: ui-col[ ( -- )   lug-col drop ;
: ]ui-col ( -- )   lug-end drop ;
: ui-menu[ ( a n -- )   lug-menu drop ;
: ]ui-menu ( -- )   lug-menu-end drop ;
: ui-item ( a n xt -- )   ui-id lug-item drop ;
: ui-onchange ( xt -- )   ui-id ui-last swap lug-on-change drop ;

( ---- Keys and time ---- )
: ui-onkey ( xt -- )   ui-id lug-on-key drop ;   \ xt runs on a key, ui-key is its code
\ xt runs once, ms milliseconds later; the same action keeps its number
: ui-after ( ms xt -- )
   ui-n 0 ?do  dup ui-xts i cells + @ = if drop i 1+ lug-after drop unloop exit then  loop
   ui-id lug-after drop ;

( ---- A canvas to draw on, one per window, white; colours are $RRGGBB ---- )
: ui-canvas ( w h xt -- )   \ xt runs on each mouse event: see ui-mouse
   ui-id lug-canvas drop ;
1 constant ui-down   2 constant ui-drag   3 constant ui-up   \ ui-mouse-kind
: ui-mouse ( -- x y )   lug-mouse-x sign-extend lug-mouse-y sign-extend ;
: ui-ink ( rgb -- )   lug-ink drop ;
: ui-pen ( n -- )   lug-pen drop ;   \ thickness in pixels
: ui-dot ( x y -- )   lug-dot drop ;
: ui-line ( x0 y0 x1 y1 -- )   lug-line drop ;
: ui-rect ( x0 y0 x1 y1 -- )   lug-rect drop ;   \ two opposite corners
: ui-circle ( x y r -- )   lug-circle drop ;
\ filled, smooth edges: n points at a, x y in cells, in sixteenths of a pixel
: ui-polygon ( a n -- )   lug-polygon drop ;
\ the canvas follows the size of the window, and xt runs when its size changed
: ui-onresize ( xt -- )   ui-id lug-on-resize drop ;
: ui-canvas-size ( -- w h )   lug-canvas-width lug-canvas-height ;
: ui-erase ( -- )   lug-erase drop ;
: ui-keep ( -- )   lug-keep drop ;         \ keeps the picture,
: ui-restore ( -- )   lug-restore drop ;   \ and brings it back: for a shape being drawn
: ui-pixel@ ( x y -- rgb )   lug-pixel ;
: ui-picture-save ( a n -- f )   lug-save ;   \ PNG
: ui-picture-load ( a n -- f )   lug-load ;

( ---- Reading and changing ---- )
: ui-add ( a n w -- )   -rot lug-add drop ;
: ui-clear ( w -- )   lug-clear drop ;
: ui-text@ ( w -- a n )   lug-text z>s ;
: ui-text! ( a n w -- )   -rot lug-set-text drop ;
: ui-value! ( n w -- )   swap lug-set-value drop ;

( ---- Dialogs ---- )
: ui-message ( a n -- )   lug-message drop ;
: ui-ask ( a n -- f )   lug-ask ;   \ a question, true for yes
: ui-title! ( a n -- )   lug-set-title drop ;
: ui-file-open ( -- a n )   0 lug-file z>s ;   \ n is 0 when cancelled
: ui-file-save ( -- a n )   1 lug-file z>s ;
0 value ui-tf-buf   0 value ui-tf-fid
: ui-tf-read ( a n -- a' n' )   \ the whole file into ui-tf-buf, 0 0 when it cannot be read
   r/o open-file if drop 0 0 exit then to ui-tf-fid
   ui-tf-fid file-size if 2drop ui-tf-fid close-file drop 0 0 exit then drop
   ui-tf-buf ?dup if free drop then
   dup 1 max allocate if 2drop ui-tf-fid close-file drop 0 0 exit then to ui-tf-buf
   ui-tf-buf swap ui-tf-fid read-file if drop 0 then
   ui-tf-fid close-file drop  ui-tf-buf swap ;
\ the text of a file the user chooses (it stays until the next one), n 0 when cancelled
: ui-text-open ( -- a n )   ui-file-open dup if ui-tf-read then ;
\ asks a name and writes the text a n under it; false when cancelled or not written
: ui-text-save ( a n -- f )
   ui-file-save dup 0= if 2drop 2drop 0 exit then
   w/o create-file if drop 2drop 0 exit then to ui-tf-fid
   ui-tf-fid write-file 0=  ui-tf-fid close-file drop ;
\ in the browser, screen then opens in a window of the page; here SDL gives a window already
: ui-screen-window ( f -- )   drop ;
\ the browser only: the next screen takes the whole screen; here fullscreen does it once open
: ui-screen-fullscreen ( f -- )   drop ;
\ the browser only: a click on the last button also ends the screen that runs (quit? is true)
: ui-screen-stop ( -- )   ;
: ui-colour-ask ( rgb -- rgb' )   lug-colour sign-extend ;   \ $RRGGBB, -1 when cancelled

( ---- Running ---- )
: ui-quit ( -- )   -1 to ui-quitting ;
: ui-onclose ( xt -- )   to ui-close-xt ;   \ xt then calls ui-quit, or not
: ui-run ( -- )   \ shows the window and obeys it until ui-quit or its close box
   ui-running if exit then
   lug-show 0= if exit then
   -1 to ui-running  0 to ui-quitting
   begin
     lug-wait
     dup -1 = if
       drop ui-close-xt if
         ui-close-xt catch ?dup if ." ui: error " . ." on closing" cr ui-quit then
       else ui-quit then
     else ?dup if ui-do then then
   ui-quitting until
   0 to ui-running   lug-done drop  0 to ui-n ;

: ui-test-press ( w -- )   lug-press drop ;                  \ as a click on that button
: ui-test-key ( c -- )   lug-test-key drop ;
: ui-test-resize ( w h -- )   lug-test-resize drop ;        \ as a window made that size
: ui-test-mouse ( x y kind -- )   -rot lug-test-mouse drop ;   \ a mouse event on the canvas

previous previous previous previous previous forth definitions
ui
| ['] evaluate with-layers ;

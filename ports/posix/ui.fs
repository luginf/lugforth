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

\ Native windows, for Linux (GTK3), Haiku and Windows: `ui` loads the words, see
\ docs/en/10_UI.md. The work is done in a library opened when `ui` is typed, nothing of it
\ is in lugforth: liblugiup.so or liblugiup.dll (IUP, ports/iup), on Haiku
\ liblughaiku.so (ports/haiku), in Termux liblugtermux.so (ports/termux). The Windows boot includes this file too.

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
   ." ui: liblugiup.dll is missing, it goes beside lugforth.exe (docs: 10_UI.md)" cr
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
   \ the native library of Haiku (ports/haiku), where it was built, before IUP; the one of
   \ Termux not there: its tests build it on Linux too, where it has nothing to talk to
   s" ../haiku/liblughaiku.so" ui-beside? if ui-path exit then
   s" ../iup/liblugiup.so" ui-beside? if ui-path exit then
   s" liblughaiku.so" ui-beside? if ui-path exit then
   s" liblugtermux.so" ui-beside? if ui-path exit then
   s" liblugiup.so" ui-beside? if ui-path exit then
   s" ../lib/liblugiup.so" ui-beside? if ui-path exit then   \ make install
   s" liblughaiku.so" ui-system? if ui-path exit then
   s" liblugtermux.so" ui-system? if ui-path exit then
   s" liblugiup.so" ui-system? if ui-path exit then
   ." ui: no library: liblugiup.so (liblughaiku.so on Haiku, liblugtermux.so in Termux)" cr
   ."   was looked for in" cr
   ."   LUGFORTH_UI (not set), in the folder of lugforth" ui-exe-dir dup if ."  (" type ." )" else 2drop then cr
   ."   and its ../iup and ../haiku, then in the folders of the system." cr
   ."   Build it with make -C ports/iup (or ports/haiku), then put it beside lugforth" cr
   ."   (in Termux: sh ports/termux/install.sh)," cr
   ."   or give its path: LUGFORTH_UI=/path/to/liblugiup.so (docs/en/10_UI.md)" cr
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
   ." , it is older than lugforth: build it again (docs/en/10_UI.md)" cr  -1 throw ;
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
z" lug_on_double" 2 ui-fn  lug-on-double
z" lug_row" 0 ui-fn  lug-row               z" lug_col" 0 ui-fn  lug-col
z" lug_end" 0 ui-fn  lug-end               z" lug_menu" 2 ui-fn  lug-menu
z" lug_menu_end" 0 ui-fn  lug-menu-end     z" lug_item" 3 ui-fn  lug-item
z" lug_check_item" 3 ui-fn  lug-check-item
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
z" lug_this" 0 ui-fn  lug-this               z" lug_close" 1 ui-fn  lug-close
z" lug_front" 1 ui-fn  lug-front             z" lug_maximize" 0 ui-fn  lug-maximize
z" lug_font" 2 ui-fn  lug-font   z" lug_recolor" 3 ui-fn  lug-recolor   z" lug_width" 2 ui-fn  lug-width   z" lug_stretch" 1 ui-fn  lug-stretch   z" lug_zoom" 0 ui-fn  lug-zoom   z" lug_right" 1 ui-fn  lug-right   z" lug_button_width" 1 ui-fn  lug-button-width   z" lug_visible" 2 ui-fn  lug-visible         z" lug_use" 1 ui-fn  lug-use
z" lug_print" 4 ui-fn  lug-print             z" lug_print_scale" 1 ui-fn  lug-print-scale
z" lug_fill" 4 ui-fn  lug-fill
z" lug_on_hover" 1 ui-fn  lug-on-hover    z" lug_hand" 1 ui-fn  lug-hand
z" lug_button_focus" 1 ui-fn  lug-button-focus   z" lug_button_color" 2 ui-fn  lug-button-color
z" lug_browse" 2 ui-fn  lug-browse   z" lug_code_theme" 1 ui-fn  lug-code-theme   z" lug_code_size" 1 ui-fn  lug-code-size
z" lug_code_wrap" 1 ui-fn  lug-code-wrap
z" lug_area" 0 ui-fn  lug-area               z" lug_move" 3 ui-fn  lug-move
z" lug_area_colour" 1 ui-fn  lug-area-colour
z" lug_area_size" 2 ui-fn  lug-area-size   z" lug_title_colour" 1 ui-fn  lug-title-colour
z" lug_poll" 0 ui-fn  lug-poll               z" lug_pixels" 0 ui-fn  ui-pixels
z" lug_on_keys" 1 ui-fn  lug-on-keys          z" lug_pixels_from" 3 ui-fn  lug-pixels-from
z" lug_icon" 6 ui-fn  lug-icon               z" lug_picture_menu" 3 ui-fn  lug-picture-menu
\ more widgets (a library without them says so when the word runs)
z" lug_frame" 2 ui-fn  lug-frame           z" lug_radio" 0 ui-fn  lug-radio
z" lug_split" 0 ui-fn  lug-split           z" lug_split_end" 0 ui-fn  lug-split-end
z" lug_option" 2 ui-fn  ui-option
z" lug_tabs" 0 ui-fn  lug-tabs             z" lug_tab" 2 ui-fn  lug-tab
z" lug_spin" 0 ui-fn  ui-spin              z" lug_spin_range" 3 ui-fn  lug-spin-range
z" lug_progress" 0 ui-fn  ui-progress      z" lug_switch" 0 ui-fn  ui-switch
z" lug_tree" 0 ui-fn  ui-tree              z" lug_tree_add" 5 ui-fn  lug-tree-add
z" lug_table" 1 ui-fn  ui-table            z" lug_table_cell" 5 ui-fn  lug-table-cell
z" lug_table_add" 1 ui-fn  lug-table-add   z" lug_label_colour" 2 ui-fn  lug-label-colour
z" lug_bold" 1 ui-fn  lug-bold
\ without lug_code: a plain box of text, the code not in colours
' lugiup >body @ z" lug_code" ui-has? 0= [IF] : ui-code ( -- w )   ui-textarea ; [THEN]
\ without lug_hand (nor lug_on_hover): the pointer does not change, the program runs
' lugiup >body @ z" lug_hand" ui-has? 0= [IF]
: lug-on-hover ( n -- x )   drop 0 ;   : lug-hand ( f -- x )   drop 0 ;
[THEN]
\ without lug_button_width: the buttons keep the width of their text
' lugiup >body @ z" lug_button_width" ui-has? 0= [IF]
: lug-button-width ( n -- x )   drop 0 ;
[THEN]
\ without lug_button_color: the buttons keep the colours of the system
' lugiup >body @ z" lug_button_color" ui-has? 0= [IF]
: lug-button-color ( bg fg -- x )   2drop 0 ;
[THEN]
\ without lug_stretch, lug_zoom: the widgets keep their size
' lugiup >body @ z" lug_stretch" ui-has? 0= [IF]
: lug-stretch ( w -- x )   drop 0 ;
[THEN]
' lugiup >body @ z" lug_zoom" ui-has? 0= [IF]
: lug-zoom ( -- x )   0 ;
[THEN]
\ without lug_width: the widgets keep the width of their content
' lugiup >body @ z" lug_width" ui-has? 0= [IF]
: lug-width ( w n -- x )   2drop 0 ;
[THEN]
\ without lug_recolor: the buttons keep their colours
' lugiup >body @ z" lug_recolor" ui-has? 0= [IF]
: lug-recolor ( w bg fg -- x )   2drop drop 0 ;
[THEN]
\ without lug_font: the text keeps its size
' lugiup >body @ z" lug_font" ui-has? 0= [IF]
: lug-font ( w pt -- x )   2drop 0 ;
[THEN]
\ without lug_right: the text stays on the left
' lugiup >body @ z" lug_right" ui-has? 0= [IF]
: lug-right ( w -- x )   drop 0 ;
[THEN]
\ without lug_button_focus: the buttons keep the focus, the program runs
' lugiup >body @ z" lug_button_focus" ui-has? 0= [IF]
: lug-button-focus ( f -- x )   drop 0 ;
[THEN]
\ without lug_on_double: no double click, the program has its buttons
' lugiup >body @ z" lug_on_double" ui-has? 0= [IF]
: lug-on-double ( id w -- x )   2drop 0 ;
[THEN]
\ without lug_code_theme: the colours of the code box stay as they are
' lugiup >body @ z" lug_code_theme" ui-has? 0= [IF]
: lug-code-theme ( n -- x )   drop 0 ;
[THEN]
\ without lug_code_wrap (Haiku): the lines of the code box stay as they are
' lugiup >body @ z" lug_code_wrap" ui-has? 0= [IF]
: lug-code-wrap ( f -- x )   drop 0 ;
[THEN]
\ without lug_code_size (Haiku): the size of the text of the code box stays
' lugiup >body @ z" lug_code_size" ui-has? 0= [IF]
: lug-code-size ( n -- x )   drop 0 ;
[THEN]
\ without lug_browse: ui-browse shows the address instead
' lugiup >body @ z" lug_browse" ui-has? 0= [IF]
: lug-browse ( a n -- f )   2drop 0 ;
[THEN]
\ without lug_this: one window, the number 0
' lugiup >body @ z" lug_this" ui-has? 0= [IF]
: lug-this ( -- n )   0 ;   : lug-close ( n -- x )   drop 0 ;
[THEN]

( ---- The actions: the library knows them by their number; each belongs to a window ---- )
1024 constant ui-max
create ui-xts ui-max cells allot
create ui-owners ui-max cells allot   \ the window of each action
0 value ui-n
0 value ui-running
0 value ui-quitting
0 value ui-main   \ the window shown by ui-run: closing it ends ui-run
16 constant ui-windows
create ui-close-xts ui-windows cells allot   \ what the close box of each window does, 0: it closes
0 value ui-closed-xt   \ ( win -- ) after any window closed, 0 for none
-1 value ui-newest   \ the window made last
: ui-this ( -- win )   lug-this ;   \ the window being built, or whose action runs
: ui-close-xt ( -- a )   ui-this ui-windows 1- and cells ui-close-xts + ;
: ui-id ( xt -- n )   \ a number left free by a closed window, or a new one
   ui-n 0 ?do  i cells ui-xts + @ 0= if  i cells ui-xts + !  ui-this i cells ui-owners + !  i 1+ unloop exit then  loop
   ui-n ui-max >= if ." ui: too many actions" cr -1 throw then
   ui-n cells ui-xts + !   ui-this ui-n cells ui-owners + !   ui-n 1+ dup to ui-n ;
: ui-do ( n -- )
   1- cells ui-xts + @ ?dup if catch ?dup if ." ui: error " . ." in an action" cr then then ;
: ui-forget ( -- )   \ no window, no action
   0 to ui-n  ui-close-xts ui-windows cells erase ;

( ---- Several windows: a window made while ui-run runs is shown by ui-run beside the others ---- )
: ui-close ( win -- )   \ that window goes; the one of ui-run ends ui-run
   ui-running 0= if drop exit then
   dup ui-main = if drop -1 to ui-quitting exit then
   ui-n 0 ?do  dup i cells ui-owners + @ = if 0 i cells ui-xts + ! then  loop
   0 over ui-windows 1- and cells ui-close-xts + !
   dup lug-close drop
   ui-closed-xt if ui-closed-xt catch ?dup if ." ui: error " . ." after closing" cr then else drop then ;
: ui-onclosed ( xt -- )   to ui-closed-xt ;   \ xt ( win -- ) runs after any window closed
: ui-front ( win -- )   lug-front drop ;   \ above the others, no longer minimized
\ the drawing words and the widgets made next go to that window, until the next event
: ui-use ( win -- )   lug-use drop ;
: ui-maximize ( -- )   lug-maximize drop ;   \ the window being built takes the whole screen
: ui-button-width ( n -- )   lug-button-width drop ;   \ the buttons made after it are n pixels wide; 0: the width of their text
: ui-button-color ( bg fg -- )   lug-button-color drop ;   \ the buttons made after it: background and letters as $rrggbb; a negative bg: the colours of the system
: ui-stretch ( w -- )   lug-stretch drop ;   \ the widget takes the room the window gives it (its own size is the least)
: ui-zoom ( -- )   lug-zoom drop ;   \ the window shown next: its texts grow with it, it is never smaller than at first
: ui-width! ( n w -- )   swap lug-width drop ;   \ a width in pixels (a list); 0: the width of its content
: ui-recolor! ( bg fg w -- )   -rot lug-recolor drop ;   \ the colours of a button that exists ($rrggbb; a negative bg: those of the system)
: ui-font! ( pt w -- )   swap lug-font drop ;   \ the text of a label or button in pt points, bold (the result of a calculator)
: ui-right! ( w -- )   lug-right drop ;   \ the text of a label on the right
: ui-visible! ( f w -- )   swap lug-visible drop ;   \ hidden, a widget takes no room

( ---- The window and what it holds, from top to bottom ---- )
: ui-window ( a n -- )   \ a new window, with this title
   ui-running 0= if lug-done drop  ui-forget then
   lug-window 0= if ." ui: no display, or too many windows" cr -1 throw then
   0 ui-close-xt !  ui-this to ui-newest ;
: ui-label ( a n -- )   lug-label drop ;
: ui-button ( a n xt -- )   ui-id lug-button drop ;
\ a button that shows a picture of w by h pixels, 4 bytes each: red, green, blue, opacity
: ui-picture-button ( a w h xt -- )   ui-id lug-picture-button drop ;
: ui-row[ ( -- )   lug-row drop ;   \ side by side, up to ]ui-row
: ]ui-row ( -- )   lug-end drop ;
: ui-col[ ( -- )   lug-col drop ;
: ]ui-col ( -- )   lug-end drop ;
: ui-frame[ ( a n -- )   lug-frame drop ;   \ a titled frame round what follows, up to ]ui-frame
: ]ui-frame ( -- )   lug-end drop ;
: ui-split[ ( -- )   lug-split drop ;   \ a bar to drag between the two boxes that follow, up to ]ui-split
: ]ui-split ( -- )   lug-split-end drop ;
: ui-radio[ ( -- )   lug-radio drop ;   \ one of the ui-option inside is ticked at a time, up to ]ui-radio
: ]ui-radio ( -- )   lug-end drop ;
: ui-tabs[ ( -- )   lug-tabs drop ;   \ tabs: each ui-tab[ ... ]ui-tab is one page, up to ]ui-tabs
: ]ui-tabs ( -- )   lug-end drop ;
: ui-tab[ ( a n -- )   lug-tab drop ;
: ]ui-tab ( -- )   lug-end drop ;
: ui-spin-range! ( lo hi w -- )   lug-spin-range drop ;   \ the range of a ui-spin
: ui-tree-add ( a n depth folder w -- )   lug-tree-add drop ;   \ a line of a tree: depth 0 is the top, folder true for a branch
: ui-table-add ( w -- )   lug-table-add drop ;   \ a row more at the end
: ui-table-cell! ( a n row col w -- )   lug-table-cell drop ;   \ row 0 is the header; rows and columns from 1
: ui-label-colour! ( rgb w -- )   lug-label-colour drop ;   \ the colour of the text of a label, $RRGGBB
: ui-bold! ( w -- )   lug-bold drop ;   \ the text of a label or button in bold
: ui-menu[ ( a n -- )   lug-menu drop ;
: ]ui-menu ( -- )   lug-menu-end drop ;
\ a picture button that opens a menu: its ui-item and ui-menu[ follow, up to ]ui-picture-menu
: ui-picture-menu[ ( a w h -- )   lug-picture-menu drop ;
: ]ui-picture-menu ( -- )   lug-menu-end drop ;
\ a desktop: the windows made after ui-area[ are inside it, framed by the widgets of
\ ui (title, buttons, a grip), not windows of the system; what is declared up to
\ ]ui-area goes in it too, at the place ui-move gives
: ui-area[ ( -- )   lug-area drop ;
: ]ui-area ( -- )   lug-end drop ;
: ui-area-size! ( w h -- )   lug-area-size drop ;   \ a fixed size of the area; 0 0: it fills its window
: ui-area-colour! ( rgb -- )   lug-area-colour drop ;
: ui-title-colour! ( rgb -- )   lug-title-colour drop ;   \ the title bars of the windows of the area; -1: the system's   \ the background of the area, $RRGGBB
: ui-move ( x y w -- )   -rot lug-move drop ;
\ a flat button with a picture above its text, an icon: a w h as ui-picture-button
: ui-icon ( a w h ta tn xt -- )   ui-id lug-icon drop ;
: ui-item ( a n xt -- )   ui-id lug-item drop ;
\ a line of the menu with a tick: a click ticks or unticks it, then runs xt; ui-value@ ui-value!
: ui-check-item ( a n xt -- w )   ui-id lug-check-item ;
: ui-onchange ( xt -- )   ui-id ui-last swap lug-on-change drop ;
: ui-ondouble ( xt -- )   ui-id ui-last swap lug-on-double drop ;   \ xt runs on a double click on a line of the last list

( ---- Keys and time ---- )
: ui-onkey ( xt -- )   ui-id lug-on-key drop ;   \ xt runs on a key, ui-key is its code
\ xt runs once, ms milliseconds later; the same action keeps its number
: ui-after ( ms xt -- )
   ui-n 0 ?do  dup ui-xts i cells + @ = if drop i 1+ lug-after drop unloop exit then  loop
   ui-id lug-after drop ;

( ---- The codes of ui-key beside the characters: those of IUP, the same everywhere ---- )
$ff51 constant ui-k-left   $ff52 constant ui-k-up     $ff53 constant ui-k-right
$ff54 constant ui-k-down   $ff50 constant ui-k-home   $ff57 constant ui-k-end
$ff55 constant ui-k-pgup   $ff56 constant ui-k-pgdn   $ffff constant ui-k-del
$20000000 constant ui-k-ctrl   \ or-ed with the letter, in capitals: Ctrl+Q is ui-k-ctrl [char] Q or
$10000000 constant ui-k-shift   \ with a key that is not a character

( ---- A canvas to draw on, one per window, white; colours are $RRGGBB ---- )
: ui-canvas ( w h xt -- )   \ xt runs on each mouse event: see ui-mouse
   ui-id lug-canvas drop ;
1 constant ui-down   2 constant ui-drag   3 constant ui-up   \ ui-mouse-kind
4 constant ui-key-down   5 constant ui-key-up   6 constant ui-icon-moved   \ ui-mouse-kind: keys of ui-onkeys; an icon dragged (ui-mouse: its place)
7 constant ui-hover   \ ui-mouse-kind: the mouse over the canvas, no button held (ui-onhover)
: ui-onhover ( xt -- )   ui-id lug-on-hover drop ;   \ xt runs when it moves there: see ui-mouse
: ui-hand ( f -- )   lug-hand drop ;
: ui-button-focus ( f -- )   lug-button-focus drop ;
: ui-code-size! ( n -- )   lug-code-size drop ;   \ the size of the text of ui-code, in points (10 at first)
: ui-code-wrap! ( f -- )   lug-code-wrap drop ;   \ long lines of ui-code go on under
: ui-code-theme! ( n -- )   lug-code-theme drop ;   \ the colours of ui-code: 0 default, 1 colorforth, 2 light, 3 solarized (the schemes of writhdeck)
\ Dark mode: here only a state the program reads, the windows keep the colours of the system (a dark
\ GTK or Windows theme does it); on the web the windows follow it too, with a button in each title bar.
\ (Android, native: ui-dark! also sets IUP's APPEARANCE, so the menu and the windows turn dark too)
0 value ui-dark   0 value ui-dark-xt
\ a library without lug_appearance (older): the windows keep the theme of the phone
' lugiup >body @ z" lug_appearance" ui-has? [IF] z" lug_appearance" 1 ui-fn  lug-appearance
[ELSE] : lug-appearance ( f -- x )   drop 0 ; [THEN]
: ui-dark@ ( -- f )   ui-dark ;
: ui-ondark ( xt -- )   to ui-dark-xt ;   \ xt runs when dark mode changes
: ui-dark! ( f -- )   0<> dup to ui-dark  lug-appearance drop  ui-dark-xt ?dup if execute then ;   \ true: the pointer over the canvas is a hand, as on a link
: ui-onkeys ( xt -- )   ui-id lug-on-keys drop ;   \ xt runs when a key goes down and up on the canvas: ui-key
\ an image of w by h pixels (4 bytes each, as ui-pixels) shown in the canvas, as big as it
\ fits with its proportions, black around it
: ui-pixels-from ( a w h -- )   lug-pixels-from drop ;
: ui-mouse ( -- x y )   lug-mouse-x sign-extend lug-mouse-y sign-extend ;
: ui-ink ( rgb -- )   lug-ink drop ;
: ui-pen ( n -- )   lug-pen drop ;   \ thickness in pixels
: ui-dot ( x y -- )   lug-dot drop ;
: ui-line ( x0 y0 x1 y1 -- )   lug-line drop ;
: ui-rect ( x0 y0 x1 y1 -- )   lug-rect drop ;   \ two opposite corners
: ui-circle ( x y r -- )   lug-circle drop ;
: ui-fill ( x0 y0 x1 y1 -- )   lug-fill drop ;   \ a filled rectangle, two opposite corners
\ text in the ink, its top left at x y: 8 by 8 pixels a letter, times ui-print-scale
: ui-print ( a n x y -- )   lug-print drop ;
: ui-print-scale ( n -- )   lug-print-scale drop ;   \ 1 to 8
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
\ deferred: a desktop (ui_desktop.fs) shows them in windows of its own; ui-native-... stay
: ui-native-message ( a n -- )   lug-message drop ;
: ui-native-ask ( a n -- f )   lug-ask ;
defer ui-message   ' ui-native-message is ui-message
defer ui-ask   ' ui-native-ask is ui-ask   \ a question, true for yes
\ a web address (http, https) in the browser; shown in a message when it cannot be
: ui-browse ( a n -- )   2dup lug-browse if 2drop else ui-message then ;
: ui-title! ( a n -- )   lug-set-title drop ;
: ui-native-file-open ( -- a n )   0 lug-file z>s ;
: ui-native-file-save ( -- a n )   1 lug-file z>s ;
defer ui-file-open   ' ui-native-file-open is ui-file-open   \ n is 0 when cancelled
defer ui-file-save   ' ui-native-file-save is ui-file-save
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
: ui-native-colour-ask ( rgb -- rgb' )   lug-colour sign-extend ;
defer ui-colour-ask   ' ui-native-colour-ask is ui-colour-ask   \ $RRGGBB, -1 when cancelled

( ---- Running ---- )
\ ends ui-run; in an action of another window, closes that window only
: ui-quit ( -- )   ui-running if ui-this ui-close else -1 to ui-quitting then ;
: ui-onclose ( xt -- )   ui-close-xt ! ;   \ xt then calls ui-quit, or not
: ui-closing ( -- )   \ the close box of the window of the event
   ui-close-xt @ ?dup if
     catch ?dup if ." ui: error " . ." on closing" cr ui-quit then
   else ui-quit then ;
\ one event, its action run: for a loop of its own inside an action (a terminal waiting
\ for a key), that keeps the other windows alive
: ui-step ( -- )   lug-wait  dup -1 = if drop ui-closing else ?dup if ui-do then then ;
: ui-poll ( -- )   \ what is waiting, without waiting: for a loop that draws
   begin lug-poll ?dup while  dup -1 = if drop ui-closing else ui-do then  repeat ;
: ui-run ( -- )   \ shows the window and obeys it until ui-quit or its close box
   ui-running if lug-show drop exit then   \ another window: shown, ui-run goes on
   lug-show 0= if exit then
   ui-this to ui-main  -1 to ui-running  0 to ui-quitting
   begin ui-step ui-quitting until
   0 to ui-running   lug-done drop  ui-forget ;

: ui-test-press ( w -- )   lug-press drop ;                  \ as a click on that button
: ui-test-key ( c -- )   lug-test-key drop ;
: ui-test-resize ( w h -- )   lug-test-resize drop ;        \ as a window made that size
: ui-test-mouse ( x y kind -- )   -rot lug-test-mouse drop ;   \ a mouse event on the canvas

previous previous previous previous previous forth definitions
ui
| ['] evaluate with-layers ;

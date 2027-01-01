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

\ The `ui` window words (docs/en/10_UI.md) for gforth 1.0 or later: the same words as
\ ports/posix/ui.fs, over the same library, liblugiup.so (IUP, ports/iup: make -C ports/iup).
\ The library never calls Forth (a click puts the number of its action in a queue), so gforth
\ only needs to call its functions: gforth's C interface (libcc) does that, and it needs a C
\ compiler (gcc) at run time, to build a small bridge the first time (it is kept).
\   gforth ports/gforth/ui.fs your_program.fs
\ or `require` it. The library is looked for in $LUGFORTH_UI (the file), then in out/iup beside
\ the checkout (this file is in ports/gforth), then in ./out/iup. A display is needed.
\ Not here: what a lugforth boot adds (layers, `ui` as a word that loads them: `ui` does nothing),
\ the web build, and the sound and the timer of SDL2 (use ui-after for time).
\ Keep it in step with ports/posix/ui.fs: the list of functions below is its list of `ui-fn`,
\ and everything after it is a copy of it.

[undefined] c-library [if] .( ui.fs needs gforth 1.0 or later (c-library) ) cr abort [then]
forth-wordlist set-current
: ui ;

( ---- Finding the library ---- )
: ui-abs ( a n -- a n )   \ a path made absolute with the current directory
   over c@ [char] / = if exit then
   pad 512 get-dir s" /" s+ 2swap s+ ;
: ui-lib? ( a n -- f )   s" /liblugiup.so" s+ file-status nip 0= ;
: ui-here ( -- a n )   \ the folder of this file (of the layer, that may have it as a section)
   [defined] lug-dir [if] lug-dir [else] sourcefilename dirname [then]  dup 0= if 2drop s" ./" then ;
: ui-find-dir ( -- a n )
   s" LUGFORTH_UI" getenv dup if dirname ui-abs exit then 2drop
   ui-here s" ../../out/iup" s+ 2dup ui-lib? if ui-abs exit then 2drop
   ui-here 2dup ui-lib? if ui-abs exit then 2drop   \ beside it: the one file of tools/pack_gforth.fs
   s" out/iup" 2dup ui-lib? if ui-abs exit then
   ." ui: liblugiup.so not found: make -C ports/iup, or set LUGFORTH_UI to the file" cr -1 throw ;

( ---- The functions of the library: cells in, one cell out ---- )
c-library lugiup
ui-find-dir 2dup add-libpath s" -Wl,-rpath," 2swap s+ add-ldflags
s" lugiup" add-lib
\c #include <stdint.h>
\c intptr_t lug_window(intptr_t, intptr_t);
\c intptr_t lug_done(void);
\c intptr_t lug_label(intptr_t, intptr_t);
\c intptr_t lug_button(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_entry(void);
\c intptr_t lug_textarea(void);
\c intptr_t lug_code(void);
\c intptr_t lug_check(intptr_t, intptr_t);
\c intptr_t lug_list(void);
\c intptr_t lug_choice(void);
\c intptr_t lug_slider(void);
\c intptr_t lug_last(void);
\c intptr_t lug_add(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_clear(intptr_t);
\c intptr_t lug_on_change(intptr_t, intptr_t);
\c intptr_t lug_on_double(intptr_t, intptr_t);
\c intptr_t lug_row(void);
\c intptr_t lug_col(void);
\c intptr_t lug_end(void);
\c intptr_t lug_menu(intptr_t, intptr_t);
\c intptr_t lug_menu_end(void);
\c intptr_t lug_item(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_check_item(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_set_text(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_text(intptr_t);
\c intptr_t lug_value(intptr_t);
\c intptr_t lug_set_value(intptr_t, intptr_t);
\c intptr_t lug_message(intptr_t, intptr_t);
\c intptr_t lug_file(intptr_t);
\c intptr_t lug_show(void);
\c intptr_t lug_wait(void);
\c intptr_t lug_press(intptr_t);
\c intptr_t lug_test_mouse(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_ask(intptr_t, intptr_t);
\c intptr_t lug_set_title(intptr_t, intptr_t);
\c intptr_t lug_canvas(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_ink(intptr_t);
\c intptr_t lug_pen(intptr_t);
\c intptr_t lug_dot(intptr_t, intptr_t);
\c intptr_t lug_line(intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_rect(intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_circle(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_erase(void);
\c intptr_t lug_keep(void);
\c intptr_t lug_restore(void);
\c intptr_t lug_pixel(intptr_t, intptr_t);
\c intptr_t lug_save(intptr_t, intptr_t);
\c intptr_t lug_load(intptr_t, intptr_t);
\c intptr_t lug_mouse_kind(void);
\c intptr_t lug_mouse_x(void);
\c intptr_t lug_mouse_y(void);
\c intptr_t lug_on_key(intptr_t);
\c intptr_t lug_key(void);
\c intptr_t lug_after(intptr_t, intptr_t);
\c intptr_t lug_test_key(intptr_t);
\c intptr_t lug_picture_button(intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_colour(intptr_t);
\c intptr_t lug_polygon(intptr_t, intptr_t);
\c intptr_t lug_on_resize(intptr_t);
\c intptr_t lug_canvas_width(void);
\c intptr_t lug_canvas_height(void);
\c intptr_t lug_test_resize(intptr_t, intptr_t);
\c intptr_t lug_this(void);
\c intptr_t lug_close(intptr_t);
\c intptr_t lug_front(intptr_t);
\c intptr_t lug_maximize(void);
\c intptr_t lug_font(intptr_t, intptr_t);
\c intptr_t lug_recolor(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_width(intptr_t, intptr_t);
\c intptr_t lug_stretch(intptr_t);
\c intptr_t lug_zoom(void);
\c intptr_t lug_right(intptr_t);
\c intptr_t lug_button_width(intptr_t);
\c intptr_t lug_visible(intptr_t, intptr_t);
\c intptr_t lug_use(intptr_t);
\c intptr_t lug_print(intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_print_scale(intptr_t);
\c intptr_t lug_fill(intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_on_hover(intptr_t);
\c intptr_t lug_hand(intptr_t);
\c intptr_t lug_button_focus(intptr_t);
\c intptr_t lug_button_color(intptr_t, intptr_t);
\c intptr_t lug_browse(intptr_t, intptr_t);
\c intptr_t lug_code_theme(intptr_t);
\c intptr_t lug_code_wrap(intptr_t);
\c intptr_t lug_code_size(intptr_t);
\c intptr_t lug_area(void);
\c intptr_t lug_move(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_area_colour(intptr_t);
\c intptr_t lug_area_size(intptr_t, intptr_t);
\c intptr_t lug_title_colour(intptr_t);
\c intptr_t lug_poll(void);
\c intptr_t lug_pixels(void);
\c intptr_t lug_on_keys(intptr_t);
\c intptr_t lug_pixels_from(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_icon(intptr_t, intptr_t, intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_picture_menu(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_frame(intptr_t, intptr_t);
\c intptr_t lug_radio(void);
\c intptr_t lug_split(void);
\c intptr_t lug_split_end(void);
\c intptr_t lug_option(intptr_t, intptr_t);
\c intptr_t lug_tabs(void);
\c intptr_t lug_tab(intptr_t, intptr_t);
\c intptr_t lug_spin(void);
\c intptr_t lug_spin_range(intptr_t, intptr_t, intptr_t);
\c intptr_t lug_progress(void);
\c intptr_t lug_switch(void);
\c intptr_t lug_tree(void);
\c intptr_t lug_tree_add(intptr_t, intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_table(intptr_t);
\c intptr_t lug_table_cell(intptr_t, intptr_t, intptr_t, intptr_t, intptr_t);
\c intptr_t lug_table_add(intptr_t);
\c intptr_t lug_label_colour(intptr_t, intptr_t);
\c intptr_t lug_bold(intptr_t);
\c intptr_t lug_appearance(intptr_t);
c-function lug-window lug_window n n -- n
c-function lug-done lug_done -- n
c-function lug-label lug_label n n -- n
c-function lug-button lug_button n n n -- n
c-function ui-entry lug_entry -- n
c-function ui-textarea lug_textarea -- n
c-function ui-code lug_code -- n
c-function ui-check lug_check n n -- n
c-function ui-list lug_list -- n
c-function ui-choice lug_choice -- n
c-function ui-slider lug_slider -- n
c-function ui-last lug_last -- n
c-function lug-add lug_add n n n -- n
c-function lug-clear lug_clear n -- n
c-function lug-on-change lug_on_change n n -- n
c-function lug-on-double lug_on_double n n -- n
c-function lug-row lug_row -- n
c-function lug-col lug_col -- n
c-function lug-end lug_end -- n
c-function lug-menu lug_menu n n -- n
c-function lug-menu-end lug_menu_end -- n
c-function lug-item lug_item n n n -- n
c-function lug-check-item lug_check_item n n n -- n
c-function lug-set-text lug_set_text n n n -- n
c-function lug-text lug_text n -- n
c-function ui-value@ lug_value n -- n
c-function lug-set-value lug_set_value n n -- n
c-function lug-message lug_message n n -- n
c-function lug-file lug_file n -- n
c-function lug-show lug_show -- n
c-function lug-wait lug_wait -- n
c-function lug-press lug_press n -- n
c-function lug-test-mouse lug_test_mouse n n n -- n
c-function lug-ask lug_ask n n -- n
c-function lug-set-title lug_set_title n n -- n
c-function lug-canvas lug_canvas n n n -- n
c-function lug-ink lug_ink n -- n
c-function lug-pen lug_pen n -- n
c-function lug-dot lug_dot n n -- n
c-function lug-line lug_line n n n n -- n
c-function lug-rect lug_rect n n n n -- n
c-function lug-circle lug_circle n n n -- n
c-function lug-erase lug_erase -- n
c-function lug-keep lug_keep -- n
c-function lug-restore lug_restore -- n
c-function lug-pixel lug_pixel n n -- n
c-function lug-save lug_save n n -- n
c-function lug-load lug_load n n -- n
c-function ui-mouse-kind lug_mouse_kind -- n
c-function lug-mouse-x lug_mouse_x -- n
c-function lug-mouse-y lug_mouse_y -- n
c-function lug-on-key lug_on_key n -- n
c-function ui-key lug_key -- n
c-function lug-after lug_after n n -- n
c-function lug-test-key lug_test_key n -- n
c-function lug-picture-button lug_picture_button n n n n -- n
c-function lug-colour lug_colour n -- n
c-function lug-polygon lug_polygon n n -- n
c-function lug-on-resize lug_on_resize n -- n
c-function lug-canvas-width lug_canvas_width -- n
c-function lug-canvas-height lug_canvas_height -- n
c-function lug-test-resize lug_test_resize n n -- n
c-function lug-this lug_this -- n
c-function lug-close lug_close n -- n
c-function lug-front lug_front n -- n
c-function lug-maximize lug_maximize -- n
c-function lug-font lug_font n n -- n
c-function lug-recolor lug_recolor n n n -- n
c-function lug-width lug_width n n -- n
c-function lug-stretch lug_stretch n -- n
c-function lug-zoom lug_zoom -- n
c-function lug-right lug_right n -- n
c-function lug-button-width lug_button_width n -- n
c-function lug-visible lug_visible n n -- n
c-function lug-use lug_use n -- n
c-function lug-print lug_print n n n n -- n
c-function lug-print-scale lug_print_scale n -- n
c-function lug-fill lug_fill n n n n -- n
c-function lug-on-hover lug_on_hover n -- n
c-function lug-hand lug_hand n -- n
c-function lug-button-focus lug_button_focus n -- n
c-function lug-button-color lug_button_color n n -- n
c-function lug-browse lug_browse n n -- n
c-function lug-code-theme lug_code_theme n -- n
c-function lug-code-wrap lug_code_wrap n -- n
c-function lug-code-size lug_code_size n -- n
c-function lug-area lug_area -- n
c-function lug-move lug_move n n n -- n
c-function lug-area-colour lug_area_colour n -- n
c-function lug-area-size lug_area_size n n -- n
c-function lug-title-colour lug_title_colour n -- n
c-function lug-poll lug_poll -- n
c-function ui-pixels lug_pixels -- n
c-function lug-on-keys lug_on_keys n -- n
c-function lug-pixels-from lug_pixels_from n n n -- n
c-function lug-icon lug_icon n n n n n n -- n
c-function lug-picture-menu lug_picture_menu n n n -- n
c-function lug-frame lug_frame n n -- n
c-function lug-radio lug_radio -- n
c-function lug-split lug_split -- n
c-function lug-split-end lug_split_end -- n
c-function ui-option lug_option n n -- n
c-function lug-tabs lug_tabs -- n
c-function lug-tab lug_tab n n -- n
c-function ui-spin lug_spin -- n
c-function lug-spin-range lug_spin_range n n n -- n
c-function ui-progress lug_progress -- n
c-function ui-switch lug_switch -- n
c-function ui-tree lug_tree -- n
c-function lug-tree-add lug_tree_add n n n n n -- n
c-function ui-table lug_table n -- n
c-function lug-table-cell lug_table_cell n n n n n -- n
c-function lug-table-add lug_table_add n -- n
c-function lug-label-colour lug_label_colour n n -- n
c-function lug-bold lug_bold n -- n
c-function lug-appearance lug_appearance n -- n
end-c-library

( ---- What lugforth has and gforth has not ---- )
: z>s ( z -- a n )   cstring>sstring ;
: sign-extend ( n -- n )   $ffffffff and dup $80000000 and if -4294967296 or then ;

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

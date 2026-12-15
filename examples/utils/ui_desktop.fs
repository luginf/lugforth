#! /usr/bin/env lugforth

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

\ A desktop made of ui windows (docs/en/UI.md): a window that takes the whole screen,
\ a bar at its top, the icons of desktop.fs below (the same desk- lines of lugforth.ini),
\ all made of the widgets of the toolkit; what it starts opens in windows inside it.
\   lugforth examples/utils/ui_desktop.fs        (needs a ui library)
\   terminal.html?run=ui_desktop.fs              (the web build)
\   the logo          at the top left: the menu of the desktop (Lugforth live, a Forth
\                     terminal, the files, the settings, the programs of the icons, Quit)
\   the bar           a button for each window the desktop opened: a click puts it above
\   icons             a click (or a double click, in the settings) starts them: Lugforth
\                     live and the other ui programs, the files, the settings, writhdeck
\                     and the Forth terminal in windows of the desktop (ed: typed in the
\                     terminal); a Forth program of gfx in a window of the desktop, that
\                     can be made bigger or smaller; Console, the console of SDL
\                     (lugforth --gui) in a window of its own (in the browser, the
\                     Forth terminal)
\ A window of the desktop moves by its title, grows by its corner, and its buttons hide
\ it (its button of the bar brings it back), make it as big as the desktop, or close it.
\ While a program of gfx runs, the windows of ui wait (in the browser they go on).

\ gfx loaded first, from the order of forth (loaded from the words of the desktop, a
\ second gfx of a program lost forth): its vocabulary is kept for the words that host it
0 value desk-gfx   \ the vocabulary gfx, 0 without SDL and in the browser
[defined] web [if] [else] [defined] gfx [if]
' gfx catch 0= [if]  get-order over to desk-gfx  0 ?do drop loop  [then]
only forth definitions
[then] [then]
ui
vocabulary desk-ui   also desk-ui definitions   \ the words of the desktop, out of the programs' way

\ what desk_icons.fs needs: the size and color of desktop.fs (kept), its taskbar
800 value dk-w   600 value dk-h   $2a5070 value dk-bg   28 constant bar-h
0 value dk-area-w   0 value dk-area-h   \ a fixed size of the desktop, 0 0: it fills its window
-1 value dk-title   \ the colour of the title bars of its windows, -1: that of the system
800 value dk-term-w   480 value dk-term-h   \ the size of the terminal window, the last one
1 value dk-term-font   \ the size of the letters of the terminal: 1, 2 or 3 times 8 pixels
1 value dk-click   \ the clicks that start an icon: 1 or 2
include desk_icons.fs
include term_grid.fs

0 value w-desk

( ---- The logo: the name and the sign of the site header ---- )
0 value logo-rows
: hex-row ( "hex" -- )   \ the next word, in hex, two digits a byte
   parse-name  base @ >r hex
   0 ?do  dup i + 2 0 0 2swap >number 2drop drop c,  2 +loop drop
   r> base !  1 +to logo-rows ;
create logo-bits
( logo: tools/make_logos.fs writes these rows from docs/images/lugforth_logo.png, 56 by 40 )
hex-row E0000000000030
hex-row 00000000012038
hex-row 00F4BFFFFC901C
hex-row 0000000000480E
hex-row 00F4BFFFFC9007
hex-row 00010000012003
hex-row 00000000000001
hex-row 00000000000000
hex-row 00000000000000
hex-row 00FE0000000000
hex-row 007C0000000000
hex-row 00380000000000
hex-row 0038000007E000
hex-row 003807CF8CF800
hex-row 00380387187000
hex-row 00380187187000
hex-row 00380187187000
hex-row 003809870CE000
hex-row 003819870FC000
hex-row 007C718F180000
hex-row 00FFF0FB9FE000
hex-row 00000000183000
hex-row 00000000301000
hex-row 00000000383000
hex-row 00000000387000
hex-row 7FF000001FC000
hex-row 3C380000000000
hex-row 1C180000043C00
hex-row 1C0000000C1C00
hex-row 1C40F07B3F9C00
hex-row 1CC39C3F9C1DC0
hex-row 1FC70E389C1EE0
hex-row 1C4E07381C1C70
hex-row 1C0E07381C1C70
hex-row 1C0E07381C1C70
hex-row 1C070E381CDC70
hex-row 3C039C381F9CF0
hex-row 7E00F07E0F3EF8
hex-row 00000000000000
hex-row 00000000000000
( end of the logo )
7 constant logo-row-bytes   \ 56 pixels a row
: logo-bit? ( x y -- f )   logo-row-bytes * over 3 rshift + logo-bits + c@  swap 7 and 7 swap - rshift 1 and ;
: box ( x0 y0 x1 y1 rgb -- )   ui-ink ui-fill ;   \ for the terminal
: words-at ( a n x y rgb -- )   ui-ink ui-print ;

( ---- Pictures: the logo of the menu button, a tile for each kind of icon ---- )
create logo-rgba 56 40 * 4 * allot
: rgba! ( rgb a -- )   \ an opaque pixel
   >r  dup 16 rshift $ff and r@ c!  dup 8 rshift $ff and r@ 1+ c!  $ff and r@ 2 + c!  $ff r> 3 + c! ;
: make-logo ( -- )
   logo-rgba 56 40 * 4 * erase   \ transparent where the logo has no ink
   40 0 ?do  56 0 ?do  i j logo-bit? if $202030 j 56 * i + 4 * logo-rgba + rgba! then  loop  loop ;
48 constant tile-w   36 constant tile-h
create kind-colours $e0c050 , $60c0a0 , $d07060 , $a090d0 , $50b0e0 , $70b070 ,   \ by kind
create tiles tile-w tile-h * 4 * 6 * allot
: tile ( kind -- a )   0 max 5 min  tile-w tile-h * 4 * * tiles + ;
: make-tile ( kind -- )
   dup cells kind-colours + @  swap tile  { rgb a }
   tile-h 0 ?do  tile-w 0 ?do
     i 2 < j 2 < or  i tile-w 2 - >= or  j tile-h 2 - >= or if $303040 else
       j 9 < if rgb 2/ $7f7f7f and else rgb then
     then  j tile-w * i + 4 * a + rgba!
   loop  loop ;
: make-pictures ( -- )   make-logo  6 0 ?do i make-tile loop ;

\ the windows the desktop opened: their number, title, and the icon they came from
16 constant max-task
create task-win max-task cells allot   create task-icon max-task cells allot
create task-names max-task 32 * allot   0 value ntask
create task-buttons max-task cells allot   \ the buttons of the bar, hidden when not used
: task-name ( k -- a n )   32 * task-names + count ;
: show-tasks ( -- )   \ a button of the bar for each window, in their order
   max-task 0 ?do
     i ntask < if  i task-name i cells task-buttons + @ ui-text!  then
     i ntask < i cells task-buttons + @ ui-visible!
   loop ;
: task-add ( win icon a n -- )
   ntask max-task >= if 2drop 2drop exit then
   31 min ntask 32 * task-names + place
   ntask cells task-icon + !   ntask cells task-win + !   1 +to ntask  show-tasks ;
: task-of-icon ( icon -- k | -1 )
   -1 swap ntask 0 ?do  dup i cells task-icon + @ = if nip i swap then  loop drop ;
: task-remove ( win -- )
   0 { win k }
   ntask 0 ?do
     i cells task-win + @ win <> if
       i cells task-win + @  k cells task-win + !
       i cells task-icon + @  k cells task-icon + !
       i task-name  k 32 * task-names + place
       1 +to k
     then
   loop  k to ntask  show-tasks ;
: task-click ( k -- )   dup ntask < if cells task-win + @ ui-front else drop then ;
: action-of ( n xt -- xt' )   \ a new word: n then xt ( n -- ), for a button or an item
   :noname -rot swap postpone literal compile, postpone ; ;

\ An emoji before the names the desktop shows (icons, menu, task bar, titles); lugforth.ini
\ keeps the names as they are, the SDL desktop draws them without.
create deco-bufs 4 64 * allot   0 value deco#   0 value deco-n
: deco-b ( -- a )   deco# 64 * deco-bufs + ;
: with-emoji ( a n ea en -- a' n' )   \ "ea en a n", in one of four buffers in turn
   deco# 1+ 3 and to deco#
   { a n ea en }   \ no >r here: the locals are on the return stack
   ea deco-b en cmove   bl deco-b en + c!
   n 62 en - min 0 max to deco-n
   a  deco-b en + 1+  deco-n cmove
   deco-b  en 1+ deco-n + ;
: cmd-has? ( i a n -- f )   rot icon-cmd 2swap search nip nip ;
: game-emoji ( i -- ea en )   \ a program of gfx, by the name of its file
   dup s" snake" cmd-has? if drop s" 🐍" exit then
   dup s" tetris" cmd-has? if drop s" 🧱" exit then
   dup s" 2048" cmd-has? if drop s" 🔢" exit then
   dup s" mine" cmd-has? if drop s" 💣" exit then
   dup s" demo" cmd-has? if drop s" ✨" exit then
   dup s" rpn" cmd-has? if drop s" 🧮" exit then
   dup s" pinball" cmd-has? if drop s" 🎯" exit then
   dup s" invader" cmd-has? if drop s" 👾" exit then
   dup s" pacman" cmd-has? if drop s" 👻" exit then
   dup s" chess" cmd-has? if drop s" ♟️" exit then
   dup s" music" cmd-has? if drop s" 🎵" exit then
   drop s" 🎮" ;
: icon-emoji ( i -- ea en )
   dup icon-kind
   dup 0 = if 2drop s" 📁" exit then
   dup 1 = if drop  dup s" repl" cmd-has? if drop s" 💻" exit then
                    s" ed" cmd-has? if s" ✏️" else s" 📝" then exit then
   dup 3 = if 2drop s" ⚙️" exit then
   dup 4 = if 2drop s" 🖥️" exit then
   dup 5 = if drop  dup s" ui_live" cmd-has? if drop s" ⚡" exit then
                    s" ui_rpn" cmd-has? if s" 🧮" else s" 🪟" then exit then
   drop game-emoji ;
: icon-title ( i -- a n )   dup icon-label rot icon-emoji with-emoji ;
: icon-shown? ( i -- f )   \ not ed here (lugforth.ini keeps it for desktop.fs): writhdeck
   dup icon-kind 1 <> if drop -1 exit then   \ does more, and the Forth terminal starts ed
   icon-cmd 2dup s" ed" compare 0= if 2drop 0 exit then
   2dup s" repl" compare 0= if 2drop 0 exit then   \ nor Forth: Console is the same prompt
   3 min s" ed " compare 0<> ;

create icon-w max-icon cells allot   \ the widget of each icon on the desktop, 0 when none

\ the menu of the logo: the icons, Lugforth live, the Forth terminal, Files and Settings
\ when no icon gives them, Quit. An entry is an icon, or one of these:
-1 constant e-live   -2 constant e-term   -3 constant e-files   -4 constant e-settings   -5 constant e-quit
-6 constant e-calc
create menu-list max-icon 6 + cells allot   0 value entries
: entry+ ( n -- )   menu-list entries cells + !  1 +to entries ;
: icon-is? ( a n kind -- f )   \ an icon of that kind, whose command holds a n
   { a n k }  0  nicon 0 ?do  i icon-kind k = if  i icon-cmd a n search nip nip or  then  loop ;
: make-entries ( -- )
   0 to entries  nicon 0 ?do i icon-shown? if i entry+ then loop
   s" ui_live" 5 icon-is? 0= if e-live entry+ then
   0  nicon 0 ?do  i icon-cmd s" rpn/" search nip nip or  loop   \ an icon of the calculator, of any kind
   0= if e-calc entry+ then
   s" repl" 1 icon-is?  s" " 4 icon-is? or 0= if e-term entry+ then
   [defined] open-dir [if] s" " 0 icon-is? 0= if e-files entry+ then [then]   \ none in the browser
   s" " 3 icon-is? 0= if e-settings entry+ then
   e-quit entry+ ;
: entry ( k -- n )   cells menu-list + @ ;
: entry-name ( k -- a n )
   entry
   dup e-live = if drop s" Lugforth live" s" ⚡" with-emoji exit then
   dup e-calc = if drop s" Calculator" s" 🧮" with-emoji exit then
   dup e-term = if drop s" Forth terminal" s" 💻" with-emoji exit then
   dup e-files = if drop s" Files" s" 📁" with-emoji exit then
   dup e-settings = if drop s" Settings" s" ⚙️" with-emoji exit then
   dup e-quit = if drop s" Quit" s" 🚪" with-emoji exit then
   icon-title ;

( ---- Running a program: the search order of forth, and bye comes back here ---- )
create home 300 allot   0 value home#   \ the folder of the project, with its last /
create path 400 allot   0 value path#
: path+ ( a n -- )   399 path# - min 0 max >r  path path# + r@ cmove  r> +to path# ;
-2011 constant desk-bye   \ what bye throws while a program of the desktop runs
create msg 100 allot   0 value msg#
: msg+ ( a n -- )   99 msg# - min 0 max >r  msg msg# + r@ cmove  r> +to msg# ;
: say-error ( n -- )
   0 to msg#  s" The program ended with the error " msg+
   base @ >r decimal  dup abs 0 <# #s rot sign #> msg+  r> base !
   msg msg# ui-message ;
0 value bye-asked   \ bye was called: no error to show
: desk-terminate ( n -- )   drop -1 to bye-asked  desk-bye throw ;
0 value saved-terminate
create order-buf 20 cells allot   0 value saved-current
: order-keep ( -- )
   get-order dup order-buf !  0 ?do  order-buf i 1+ cells + !  loop
   get-current to saved-current ;
: order-back ( -- )
   order-buf @ dup 0 ?do  order-buf over i - cells + @ swap  loop drop
   order-buf @ set-order  saved-current set-current ;
[defined] web [if]
: file-path ( a n -- a' n' )   \ the pages serve the files beside them: the last name only
   2dup  begin dup while 2dup + 1- c@ [char] / <> while 1- repeat then
   dup if nip /string else 2drop then ;
[else]
: file-path ( a n -- a' n' )   \ from the folder of the project, unless it starts with /
   0 to path#
   dup if over c@ [char] / <> if home home# path+ then then
   path+  path path# ;
[then]
\ a word that runs the program: included, or a text for the terminal
0 value last-error   \ the error that ended the last program, 0 for none
also internals
[defined] sourcefilename! [if]   \ not in the browser: no folders, no command line
: file-name@ ( -- a n )   sourcefilename ;   \ the file being included, for relative includes
: file-name! ( a n -- )   sourcefilename! ;
[else]
: file-name@ ( -- a n )   0 0 ;   : file-name! ( a n -- )   2drop ;
[then]
\ argc 1 as at a prompt: script-bye at the end of a program does not leave
[defined] 'argc [if]
: argc! ( n -- )   'argc ! ;
[else]
: argc! ( n -- )   drop ;
[then]
previous
: run-guarded ( a n xt -- )   \ xt ( a n -- ) with the order of forth; bye or an error comes back
   file-name@ { xt fa fn }  0 to last-error
   s" ./-" file-name!   \ an include typed at a prompt: from the folder, not from this file's
   order-keep  ['] terminate defer@ to saved-terminate  ['] desk-terminate ['] terminate defer!
   only forth definitions  0 to bye-asked
   xt catch  bye-asked if drop 0 then
   fa fn file-name!
   saved-terminate ['] terminate defer!  order-back
   ?dup if  nip nip  dup desk-bye = if drop else dup to last-error say-error then  then ;

[defined] web [if]
: cwd-keep ( -- ) ;   : cwd-back ( -- ) ;
[else]
also posix
z" getcwd" 2 sysfunc dk-getcwd
z" chdir" 1 sysfunc dk-chdir
previous
\ SDL on Haiku goes to the folder of lugforth when a screen opens: back to this one
create desk-cwd 400 allot   0 desk-cwd c!
: cwd-keep ( -- )   desk-cwd 390 dk-getcwd drop ;
: cwd-back ( -- )   desk-cwd c@ if desk-cwd dk-chdir drop then ;
[then]

( ---- The terminal: ed, writhdeck, a Forth prompt, in a window with a canvas ---- )
: area-fit ( w h -- w' h' )   \ no bigger than a desktop of a fixed size
   dk-area-w if  swap dk-area-w 40 - 160 max min  swap dk-area-h 90 - 120 max min  then ;
: t-cw-px ( -- n )   8 dk-term-font * ;   : t-ch-px ( -- n )   12 dk-term-font * ;   \ a cell
0 value term-win   0 value term-closing   0 value term-dirty   0 value term-busy
: t-type ( a n -- )   -1 to term-dirty  0 ?do dup i + c@ t-putc loop drop ;
: t-cell-rgb ( idx9 default -- rgb )   over 0= if nip exit then drop 1- xterm>rgb ;
create cell-buf 8 allot   0 value cell#
: cp-utf8 ( cp -- a n )   \ one character in UTF-8
   0 to cell#
   dup $80 < if cell-buf c! cell-buf 1 exit then
   dup $800 < if dup 6 rshift $c0 or cell-buf c!  $3f and $80 or cell-buf 1+ c!  cell-buf 2 exit then
   drop [char] ? cell-buf c!  cell-buf 1 ;
: t-cell ( x y -- )
   { x y }
   x y t-i 4 * t-attrs + ul@ { at }
   at $1ff and t-fg t-cell-rgb  at 9 rshift $1ff and t-bg t-cell-rgb { fg bg }
   at $40000 and if fg bg to fg to bg then
   x t-cw-px * y t-ch-px *  2dup  t-ch-px + 1- swap t-cw-px + 1- swap  bg box
   x y t-i 4 * t-chars + ul@ dup 32 > if
     cp-utf8  x t-cw-px *  y t-ch-px * 2 dk-term-font * +  fg words-at
   else drop then ;
: term-draw ( -- )
   0 to term-dirty  dk-term-font ui-print-scale
   t-rows 0 ?do  t-cols 0 ?do  i j t-cell  loop  loop  1 ui-print-scale
   t-curvis if
     t-x t-cw-px *  t-y 1+ t-ch-px * 2 -  over t-cw-px + 1-  over 1+  t-fg box
   then ;
: term-key ( -- )   \ the key of the window, as the bytes a terminal sends
   ui-key { k }
   k ui-k-ctrl and  k $ffff and $100 < and if  k $ff and 31 and tq-push exit then   \ Ctrl+letter
   k ui-k-ctrl invert and ui-k-shift invert and to k   \ Ctrl or Shift with an arrow: the arrow
   k ui-k-up = if [char] A tq-csi exit then
   k ui-k-down = if [char] B tq-csi exit then
   k ui-k-right = if [char] C tq-csi exit then
   k ui-k-left = if [char] D tq-csi exit then
   k ui-k-home = if [char] H tq-csi exit then
   k ui-k-end = if [char] F tq-csi exit then
   k ui-k-pgup = if 5 tq-tilde exit then
   k ui-k-pgdn = if 6 tq-tilde exit then
   k ui-k-del = if 3 tq-tilde exit then
   k $ff00 >= if exit then   \ Shift, Ctrl alone and the other keys that are no character
   k cp-utf8 0 ?do dup i + c@ tq-push loop drop ;
: term-close ( -- )   -1 to term-closing ;   \ the program is asked to end, then the window goes
: term-size ( -- )   \ the grid that fits the canvas
   ui-canvas-size  2dup * if 2dup to dk-term-h to dk-term-w then   \ kept for the next one
   t-ch-px / t-max-r min 1 max to t-rows  t-cw-px / t-max-c min 1 max to t-cols
   -1 to term-dirty ;
: term-wait ( -- )   \ until a key, the window drawn again, the other windows alive
   begin
     term-dirty if  ui-this >r  term-win ui-use  term-draw  r> ui-use  then
     ui-step
     tq-any? term-closing or ui-quitting or
   until ;
0 value q-flip
: t-key? ( -- f )   \ writhdeck polls it: the windows drawn and obeyed meanwhile
   tq-any? if -1 exit then
   term-dirty if  ui-this >r  term-win ui-use  term-draw  r> ui-use  then
   ui-poll  tq-any? term-closing or ui-quitting or ;
: t-key ( -- c )
   tq-any? 0= if term-wait then
   tq-any? if tq-pop exit then
   repl-active if bye-keys tq-pop exit then
   q-flip 1 xor to q-flip  q-flip if 17 else [char] q then ;   \ Ctrl+Q for an editor, q for a browser
: t-form ( -- rows cols )   t-rows t-cols ;
0 value saved-type   0 value saved-key   0 value saved-key?
[defined] termios [if] also termios [then]
[defined] form-hook [if]
0 value saved-form
: form-swap ( -- )   form-hook  saved-form to form-hook  to saved-form ;
: form-start ( -- )   ['] t-form to saved-form ;
[else]
: form-swap ( -- ) ;   : form-start ( -- ) ;
[then]
[defined] termios [if] previous [then]
: io-swap ( -- )   \ the terminal takes type, key and key?, then gives them back
   ['] type defer@  saved-type ['] type defer!  to saved-type
   ['] key defer@  saved-key ['] key defer!  to saved-key
   ['] key? defer@  saved-key? ['] key? defer!  to saved-key?
   form-swap ;

( a Forth prompt: the line editor of the console, with history, then evaluate )
256 constant repl-max
create repl-buf repl-max allot   0 value repl-n
: crlf ( -- ) 13 emit 10 emit ;
also internals
[defined] edit-accept [if]
: edit-line ( a n -- n )   edit-accept ;
: line-editor ( -- )   -1 le-force !  -1 echo ! ;   \ history, arrows, Tab, even here
[else]
: edit-line ( a n -- n )   accept ;
: line-editor ( -- ) ;
[then]
previous
\ the first line of info, up to its revision: Lugforth and its version, as at the start
create ver-buf 120 allot   0 value ver-n
: ver-type ( a n -- )   120 ver-n - min 0 max  >r ver-buf ver-n + r@ cmove  r> +to ver-n ;
: lugforth-version ( -- a n )
   0 to ver-n  ['] type defer@ >r  ['] ver-type ['] type defer!
   ['] info catch drop  r> ['] type defer!
   ver-buf ver-n s"  - rev" search if drop ver-buf - ver-buf swap else 2drop ver-buf 0 then ;
: hello ( -- )   \ the usual banner of lugforth
   lugforth-version type crlf  s" =:;============>>" type crlf  s" type 'info' for help" type crlf ;
: repl ( -- )
   -1 to repl-active  line-editor
   hello
   begin
     repl-buf repl-max edit-line to repl-n
     repl-buf repl-n s" bye" compare 0= if 0 else
       repl-n if
         repl-buf repl-n ['] evaluate catch
         ?dup if ." error " . else ."  ok" then crlf
       then -1
     then
   0= until
   0 to repl-active ;
: term-eval ( a n -- )   \ the text of the command; repl is the prompt above
   2dup s" repl" compare 0= if 2drop repl exit then
   evaluate ;
: run-terminal ( a n ta tn -- )   \ the command a n, in a window titled ta tn
   { ca cn ta tn }
   term-busy if s" One terminal at a time" ui-message exit then
   ta tn ui-window
     dk-term-w dk-term-h area-fit  ['] noop ui-canvas  ['] term-size ui-onresize
     ['] term-key ui-onkey  ['] term-close ui-onclose
   ui-this to term-win
   term-win -1 ta tn task-add
   ui-run  term-size
   -1 to term-busy  0 to term-closing  0 to t-sgr  -1 to t-curvis  0 to t-esc  0 to t-uneed
   0 to tq-h  0 to tq-t  t-clear
   ['] t-type to saved-type  ['] t-key to saved-key  ['] t-key? to saved-key?
   form-start  io-swap
   ca cn ['] term-eval run-guarded
   io-swap
   0 to term-busy
   term-win ui-close  ini-save ;   \ its size kept

defer desk-run-file   ( a n -- )   \ run-file, below
( ---- The files: a list of the folder, Open runs a .fs, opens a folder, edits the rest ---- )
[defined] open-dir [if]
0 value w-files   0 value w-place   0 value files-win
create here-dir 400 allot   0 value here#
\ the names of the list, one after the other, and where each starts
create names 16384 allot   0 value names#   512 constant max-names
create name-at max-names 1+ cells allot   0 value nnames
: name+ ( a n -- )
   nnames max-names >= if 2drop exit then
   dup names# + 16384 > if 2drop exit then
   2dup w-files ui-add
   names# nnames cells name-at + !
   tuck names names# + swap cmove  +to names#  1 +to nnames
   names# nnames cells name-at + ! ;
: name ( k -- a n )   cells name-at + 2@ swap  over -  swap names + swap ;
: files-from ( dh -- )
   { dh }
   begin dh read-dir dup while
     2dup s" ." compare 0= if 2drop else name+ then
   repeat 2drop  dh close-dir drop ;
: fill-files ( -- )
   w-files ui-clear  0 to names#  0 to nnames
   here-dir here# w-place ui-text!
   here-dir here# open-dir if drop exit then  files-from ;
: picked-name ( -- a n )   \ the line chosen in the list
   w-files ui-value@ dup 0= if 0 exit then  1- name ;
: dir+ ( a n -- a' n' )   \ the folder, a /, the name
   0 to path#  here-dir here# path+  s" /" path+  path+  path path# ;
: folder? ( a n -- f )   open-dir if drop 0 else close-dir drop -1 then ;
: ends-fs? ( a n -- f )   dup 3 < if 2drop 0 exit then + 3 - 3 s" .fs" compare 0= ;
: go-up ( -- )
   here# 1 > if
     begin here# 1 > if here-dir here# + 1- c@ [char] / <> else 0 then while -1 +to here# repeat
     here# 1 > if -1 +to here# then
   then fill-files ;
create edit-cmd 420 allot
: open-path ( a n -- )   \ a folder is shown, a .fs runs, the rest is edited
   { a n }
   a n folder? if  a here-dir n cmove  n to here#  fill-files exit then
   a n ends-fs? if a n desk-run-file exit then
   0 to msg#  s" writhdeck " msg+  a n msg+
   msg msg# edit-cmd swap dup >r cmove
   edit-cmd r> s" Writhdeck" s" 📝" with-emoji run-terminal ;
: open-picked ( -- )
   picked-name dup 0= if 2drop exit then
   2dup s" .." compare 0= if 2drop go-up exit then
   dir+ open-path ;
also posix z" rmdir" 1 sysfunc dk-rmdir previous
create del-path 420 allot   0 value del#
: delete-picked ( -- )   \ the line chosen, after a question; a folder only when empty
   picked-name dup 0= if 2drop exit then
   2dup s" .." compare 0= if 2drop exit then
   2dup  0 to msg#  s" Delete " msg+  msg+  s" ?" msg+
   dir+ 410 min dup to del#  del-path swap cmove  0 del-path del# + c!
   msg msg# ui-ask 0= if exit then
   del-path del# folder? if  del-path dk-rmdir  else  del-path del# delete-file  then
   if s" It could not be deleted (a folder must be empty)" ui-message then
   fill-files ;
: files-closed ( -- )   files-win ui-close  0 to w-files ;
: open-files ( -- )
   w-files if files-win ui-front exit then
   here-dir 390 dk-getcwd drop  here-dir z>s nip to here#
   s" Files" s" 📁" with-emoji ui-window
     s" " ui-label  ui-last to w-place
     ui-list to w-files
     ui-row[
       s" Open" ['] open-picked ui-button
       s" Up" ['] go-up ui-button
       s" Delete" ['] delete-picked ui-button
     ]ui-row
     ['] files-closed ui-onclose
   ui-this to files-win
   files-win -1 s" Files" s" 📁" with-emoji task-add
   fill-files  ui-run ;
[else]
: open-files ( -- )   s" The browser has no folders to show" ui-message ;
[then]

( ---- Dialogs in windows of the desktop: ui-message, ui-ask, ui-colour-ask, and the files
     outside the browser. They wait as the terminal does, the other windows alive. ---- )
0 value dlg-win   0 value dlg-done   0 value dlg-answer   0 value dlg-none
: dlg-end ( answer -- )   to dlg-answer  -1 to dlg-done ;
: dlg-ok ( -- )   -1 dlg-end ;
: dlg-cancel ( -- )   dlg-none dlg-end ;   \ its close box, or the desktop closed
: dlg-open ( a n -- )   ui-window  ['] dlg-cancel ui-onclose  0 to dlg-none ;
: dlg-run ( -- answer )   \ shows the window being built, waits for its answer
   dlg-win dlg-done dlg-none { win done none }   \ a dialog asked from inside another one
   ui-this to dlg-win  0 to dlg-done  ui-run
   begin dlg-done 0= while ui-step repeat
   dlg-win ?dup if ui-close then
   dlg-answer  win to dlg-win  done to dlg-done  none to dlg-none ;
: desk-message ( a n -- )
   ui-running 0= if ui-native-message exit then
   s" Message" s" 💬" with-emoji dlg-open  ui-label  s" OK" ['] dlg-ok ui-button  dlg-run drop ;
: desk-ask ( a n -- f )
   ui-running 0= if ui-native-ask exit then
   s" Question" s" ❓" with-emoji dlg-open  ui-label
   ui-row[  s" Yes" ['] dlg-ok ui-button  s" No" ['] dlg-cancel ui-button  ]ui-row
   dlg-run ;

\ the colour chooser: 12 hues from pale to dark, a row of greys, the colour chosen below
20 constant sw   12 constant ncols   8 constant nrows
create hues  $ff0000 , $ff8000 , $ffff00 , $80ff00 , $00ff00 , $00ff80 ,
             $00ffff , $0080ff , $0000ff , $8000ff , $ff00ff , $ff0080 ,
0 value dlg-rgb   0 value dlg-entry
: chan ( c t k sh -- v )   \ one channel, k quarters of the way from c to t
   { c t k sh }  c sh rshift 255 and  t sh rshift 255 and  over -  k * 4 /  +  sh lshift ;
: mix ( rgb to k -- rgb' )   \ k quarters of the way from rgb to the colour to
   { c t k }  c t k 0 chan  c t k 8 chan or  c t k 16 chan or ;
: swatch ( col row -- rgb )
   { col row }
   row 7 = if  255 col 255 * 11 / -  dup 8 lshift or dup 8 lshift or $ffffff and exit  then
   col cells hues + @
   row 3 < if  $ffffff  3 row -  mix exit  then
   row 3 > if  0  row 3 -  mix exit  then ;
: hex6 ( rgb -- a n )   base @ >r hex  0 <# # # # # # # [char] # hold #>  r> base ! ;
: draw-chooser ( -- )
   nrows 0 ?do  ncols 0 ?do
     i j swatch ui-ink  i sw * j sw *  i 1+ sw * 2 -  j 1+ sw * 2 -  ui-fill
   loop loop
   dlg-rgb ui-ink  0 nrows sw *  ncols sw * 1-  nrows sw * 23 +  ui-fill ;
: chooser-mouse ( -- )
   ui-mouse-kind ui-down = 0= if exit then
   ui-mouse sw / swap sw / swap  2dup nrows < swap ncols < and 0= if 2drop exit then
   swatch to dlg-rgb  draw-chooser  dlg-rgb hex6 dlg-entry ui-text! ;
: hex@ ( a n -- rgb | -1 )   \ #RRGGBB or RRGGBB
   dup if over c@ [char] # = if 1 /string then then
   dup 6 <> if 2drop -1 exit then
   0 -rot  over + swap ?do
     4 lshift  i c@ dup [char] a [char] z 1+ within if 32 - then
     dup [char] 0 [char] 9 1+ within if [char] 0 - else
     dup [char] A [char] F 1+ within if [char] A - 10 + else drop drop -1 unloop exit then then
     or
   loop ;
: chooser-ok ( -- )
   dlg-entry ui-text@ hex@ dup 0< if drop dlg-rgb then  dlg-end ;

: desk-colour-ask ( rgb -- rgb' )
   ui-running 0= if ui-native-colour-ask exit then
   $ffffff and to dlg-rgb
   s" Colour" s" 🎨" with-emoji dlg-open  -1 to dlg-none
     ncols sw *  nrows sw * 24 +  ['] chooser-mouse ui-canvas
     ui-row[  ui-entry to dlg-entry
       s" OK" ['] chooser-ok ui-button  s" Cancel" ['] dlg-cancel ui-button
     ]ui-row
   dlg-rgb hex6 dlg-entry ui-text!  draw-chooser
   dlg-run ;

[defined] web [if] [else]
\ the files: a folder, its list, a name; Open or Save gives the path
create chosen 420 allot   0 value chosen#   create cdir 400 allot   0 value cdir#
create cnames 16384 allot   0 value cnames#   create cname-at 513 cells allot   0 value ncnames
0 value c-list   0 value c-place   0 value c-name
: cname+ ( a n -- )
   ncnames 512 >= if 2drop exit then
   dup cnames# + 16384 > if 2drop exit then
   2dup c-list ui-add
   cnames# ncnames cells cname-at + !
   tuck cnames cnames# + swap cmove  +to cnames#  1 +to ncnames
   cnames# ncnames cells cname-at + ! ;
: cname ( k -- a n )   cells cname-at + 2@ swap  over -  swap cnames + swap ;
: c-fill ( -- )
   c-list ui-clear  0 to cnames#  0 to ncnames
   cdir cdir# c-place ui-text!
   cdir cdir# open-dir if drop exit then
   { dh }
   begin dh read-dir dup while  2dup s" ." compare 0= if 2drop else cname+ then  repeat 2drop
   dh close-dir drop ;
: c-path ( a n -- a' n' )   \ the folder, a /, the name; a name from / stays
   dup if over c@ [char] / = if  399 min tuck chosen swap cmove  chosen swap exit  then then
   0 to chosen#
   cdir chosen cdir# cmove  cdir# to chosen#
   s" /" chosen chosen# + swap cmove  1 +to chosen#
   399 chosen# - min 0 max  tuck chosen chosen# + swap cmove  chosen# +  chosen swap ;
: c-up ( -- )
   cdir# 1 > if
     begin cdir# 1 > if cdir cdir# + 1- c@ [char] / <> else 0 then while -1 +to cdir# repeat
     cdir# 1 > if -1 +to cdir# then
   then c-fill ;
: c-enter ( a n -- )   \ a folder: shown
   399 min dup to cdir#  cdir swap cmove  c-fill  s" " c-name ui-text! ;
: c-picked ( -- )   \ a line of the list: a folder opens, a file gives its name
   c-list ui-value@ dup 0= if drop exit then  1- cname
   2dup s" .." compare 0= if 2drop c-up exit then
   2dup c-path folder? if c-path c-enter exit then  2drop
   c-list ui-value@ 1- cname c-name ui-text! ;
: c-ok ( -- )
   c-name ui-text@ dup 0= if 2drop exit then
   c-path 2dup folder? if c-enter exit then
   to chosen#  drop  -1 dlg-end ;
: desk-file ( a n -- a' n' )   \ the title; the path, n 0 when cancelled
   cdir 390 dk-getcwd drop  cdir z>s nip to cdir#
   dlg-open
     s" " ui-label  ui-last to c-place
     ui-list to c-list  ['] c-picked ui-onchange
     ui-row[  s" Name" ui-label  ui-entry to c-name  ]ui-row
     ui-row[
       s" OK" ['] c-ok ui-button  s" Up" ['] c-up ui-button  s" Cancel" ['] dlg-cancel ui-button
     ]ui-row
   c-fill
   dlg-run if chosen chosen# else chosen 0 then ;
: desk-file-open ( -- a n )
   ui-running 0= if ui-native-file-open exit then  s" Open a file" s" 📂" with-emoji desk-file ;
: desk-file-save ( -- a n )
   ui-running 0= if ui-native-file-save exit then  s" Save a file" s" 💾" with-emoji desk-file ;
[then]
: desk-dialogs ( -- )   \ the dialogs of the programs too open in the desktop
   ['] desk-message is ui-message   ['] desk-ask is ui-ask   ['] desk-colour-ask is ui-colour-ask
   [defined] desk-file-open [if]
   ['] desk-file-open is ui-file-open   ['] desk-file-save is ui-file-save
   [then] ;

( ---- The settings: the color of the background and the size, kept in lugforth.ini ---- )
0 value settings-win   0 value settings-open   0 value size-choice
create area-sizes   0 , 0 ,  800 , 600 ,  1024 , 768 ,  1280 , 800 ,  1600 , 900 ,  1920 , 1080 ,
6 constant #area-sizes
: area-size ( k -- w h )   2* cells area-sizes + 2@ swap ;
: size-text ( k -- a n )   \ its line in the list
   dup 0= if drop s" Fill the window" exit then
   area-size  <# 0 #s 2drop  bl hold [char] x hold bl hold  0 #s #> ;
: size-now ( -- k )   \ the line of the size kept, from 1
   #area-sizes 0 ?do  i area-size dk-area-h = swap dk-area-w = and if i 1+ unloop exit then  loop 1 ;
: pick-size ( -- )
   size-choice ui-value@ 1- dup 0< if drop exit then
   area-size  2dup to dk-area-h to dk-area-w  ini-save  ui-area-size! ;
: pick-colour ( -- )
   dk-bg ui-colour-ask dup 0< if drop exit then
   dup dk-bg! ini-save  ui-area-colour! ;
: pick-title ( -- )
   dk-title 0< if $3a6ea5 else dk-title then  ui-colour-ask dup 0< if drop exit then
   dup to dk-title  ini-save  ui-title-colour! ;
: plain-title ( -- )   -1 to dk-title  ini-save  -1 ui-title-colour! ;
0 value font-choice   0 value click-choice
: pick-font ( -- )   \ the letters of the terminal; one open now takes them
   font-choice ui-value@ 1 max 3 min to dk-term-font  ini-save
   term-busy if  ui-this >r  term-win ui-use  term-size  r> ui-use  then ;
: pick-click ( -- )   click-choice ui-value@ 1 max 2 min to dk-click  ini-save ;
\ the icons: a hidden one is not on the desktop, but still in the menu of the logo
0 value hide-list   create hide-map max-icon cells allot   0 value nhide
create hide-buf 80 allot
: hidden-title ( i -- a n )   \ its name in the list, with (hidden)
   icon-title 60 min { a n }
   a hide-buf n cmove  s"  (hidden)" hide-buf n + swap cmove  hide-buf n 9 + ;
: fill-hides ( -- )
   hide-list ui-clear  0 to nhide
   nicon 0 ?do  i icon-shown? if
     i icon-hidden? if i hidden-title else i icon-title then  hide-list ui-add
     i hide-map nhide cells + !  1 +to nhide
   then loop ;
: toggle-hide ( -- )
   hide-list ui-value@ 1-  dup hide-map over cells + @ { k i }
   k 0< k nhide >= or if exit then
   i icon-hidden? 0= i icon-hidden!  ini-save
   i cells icon-w + @ ?dup if  i icon-hidden? 0= swap ui-visible!  then
   fill-hides  k 1+ hide-list ui-value! ;
: settings-closed ( -- )   settings-win ui-close  0 to settings-open ;
: open-settings ( -- )
   settings-open if settings-win ui-front exit then
   s" Settings" s" ⚙️" with-emoji ui-window
     s" The desktop" ui-label
     s" Background colour..." ['] pick-colour ui-button
     ui-row[
       s" Title bar colour..." ['] pick-title ui-button
       s" Default title colour" ['] plain-title ui-button
     ]ui-row
     ui-row[
       ui-col[
         s" Size of the desktop" ui-label
         ui-choice to size-choice
         #area-sizes 0 ?do  i size-text size-choice ui-add  loop
         size-now size-choice ui-value!  ['] pick-size ui-onchange
       ]ui-col
       ui-col[
         s" Terminal letters" ui-label
         ui-choice to font-choice
         s" Small" font-choice ui-add  s" Large" font-choice ui-add  s" Very large" font-choice ui-add
         dk-term-font font-choice ui-value!  ['] pick-font ui-onchange
       ]ui-col
       ui-col[
         s" Start an icon with" ui-label
         ui-choice to click-choice
         s" One click" click-choice ui-add  s" A double click" click-choice ui-add
         dk-click click-choice ui-value!  ['] pick-click ui-onchange
       ]ui-col
     ]ui-row
     s" Icons on the desktop" ui-label
     ui-list to hide-list  fill-hides
     ui-row[
       s" Hide or show the icon" ['] toggle-hide ui-button
       s" Close" ['] settings-closed ui-button
     ]ui-row
     ['] settings-closed ui-onclose
   ui-this to settings-win  -1 to settings-open
   settings-win -1 s" Settings" s" ⚙️" with-emoji task-add
   ui-run ;

( ---- A program of gfx in a window of the desktop: SDL draws in a hidden window, each
  flip copies the frame to the canvas of that window, its keys and mouse go to gfx ---- )
0 value gfx-host   \ -1 when the screen of gfx shows in the desktop
create gfx-name 32 allot   0 gfx-name c!   \ the title of its window: the name of the icon
: also-gfx ( -- )   get-order desk-gfx swap 1+ set-order ;
desk-gfx [if]
also-gfx
-1 to gfx-host
0 value gfx-win   0 value gfx-running
0 value gfx-buf   0 value gfx-w   0 value gfx-h   \ the last frame of SDL, its size with the zoom
0 value gfx-cap   \ the bytes of gfx-buf
z" SDL_GetRendererOutputSize" 3 sdl SDL_GetRendererOutputSize ( a a a -- n )
create out-wh 8 allot
: gfx-room ( w h -- )   \ gfx-buf holds a frame of w by h, cleared when it grows
   2dup to gfx-h to gfx-w  * 4 * { n }
   n gfx-cap <= if exit then
   gfx-buf if gfx-buf free drop 0 to gfx-buf 0 to gfx-cap then
   n allocate if drop exit then  dup n erase  to gfx-buf  n to gfx-cap ;
: gfx-key-index ( code -- n | -1 )   \ the index of keys and pressed?
   ui-k-ctrl invert and  ui-k-shift invert and
   dup ui-k-left = if drop key-left exit then
   dup ui-k-right = if drop key-right exit then
   dup ui-k-up = if drop key-up exit then
   dup ui-k-down = if drop key-down exit then
   dup 256 < if fold-case exit then
   drop -1 ;
: gfx-key ( -- )   \ a key down or up, as SDL would give it
   ui-key  ui-mouse-kind ui-key-down =  over gfx-key-index  { code f k }
   k 0< if exit then
   f k keys + c!
   f if  k to last-key  k special-key  code 32 127 within if code tq-push then  then ;
0 value fit-w   0 value fit-h   0 value fit-x   0 value fit-y
: gfx-fit ( -- )   \ where the frame shows in the canvas: as ui-pixels-from puts it
   ui-canvas-size { cw ch }  cw to fit-w  ch to fit-h
   cw gfx-h * ch gfx-w * <= if  gfx-h cw * gfx-w 1 max / to fit-h  else  gfx-w ch * gfx-h 1 max / to fit-w  then
   cw fit-w - 2/ to fit-x  ch fit-h - 2/ to fit-y ;
: gfx-mouse ( -- )   \ as SDL gives them: in the pixels of the program, without the zoom
   gfx-fit  ui-mouse { mx my }
   mx fit-x - width * fit-w 1 max / 0 max width 1- min to mouse-x
   my fit-y - height * fit-h 1 max / 0 max height 1- min to mouse-y
   ui-mouse-kind ui-down = if 1 LEFT-BUTTON keys + c! then
   ui-mouse-kind ui-up = if 0 LEFT-BUTTON keys + c! then ;
: gfx-close-box ( -- )   \ the program is asked to end (quit? and Esc), or its last frame goes
   gfx-running if  quit!  1 key-esc keys + c!  else  close-screen  then ;
: gfx-show ( -- )   \ the last frame, as big as the canvas allows
   gfx-buf if  ui-pixels if gfx-buf gfx-w gfx-h ui-pixels-from then  then ;
: gfx-resized ( -- )   ui-this >r  gfx-win ui-use  gfx-show  r> ui-use ;
: fit-size ( w h -- w' h' )   \ smaller, its proportions kept, inside a desktop of a fixed size
   dk-area-w 0= if exit then
   dk-area-w 40 - 160 max  dk-area-h 90 - 120 max { w h aw ah }
   w aw > if  aw  h aw * w /  to h to w  then
   h ah > if  w ah * h /  ah  to h to w  then
   w h ;
: gfx-open ( w h -- )
   { w h }   cwd-back
   w h gfx-room
   gfx-name count ui-window
     w h fit-size ['] gfx-mouse ui-canvas  ['] gfx-key ui-onkeys  ['] gfx-close-box ui-onclose
     ['] gfx-resized ui-onresize
   ui-this to gfx-win
   gfx-win -1 gfx-name count task-add
   ui-run ;
: gfx-flip ( -- )
   gfx-win 0= if exit then
   ui-this >r  gfx-win ui-use
   renderer out-wh out-wh 4 + SDL_GetRendererOutputSize drop   \ the size SDL really has
   out-wh sl@ out-wh 4 + sl@ gfx-room
   gfx-buf if  renderer 0 $16762004 gfx-buf gfx-w 4 * SDL_RenderReadPixels drop  then   \ ABGR8888: bytes R G B A
   gfx-show  r> ui-use ;
: gfx-close ( -- )   gfx-win if  gfx-win  0 to gfx-win  ui-close  then ;
: gfx-hooks ( -- )
   ['] gfx-open to host-open   ['] gfx-flip to host-flip
   ['] ui-poll to host-events   ['] gfx-close to host-close ;
: gfx-ended ( -- )   \ the Esc of the close box forgotten; after bye or an error, the screen goes
   0 key-esc keys + c!  bye-asked last-error or if screen-open? if close-screen then then ;
previous
[then]
: base-name ( a n -- a' n' )   \ after the last /
   2dup  begin dup while 2dup + 1- c@ [char] / <> while 1- repeat then
   dup if nip /string else 2drop then ;

( ---- The console of SDL, as lugforth --gui, in a window of the desktop: it draws in a hidden
  window of SDL as a program of gfx does; the keys and the mouse of its window become
  SDL events, by SDL_PushEvent, for the console and for the programs started in it ---- )
[defined] gfx-hooks [if]
also-gfx
z" SDL_GetWindowID" 1 sdl SDL_GetWindowID ( a -- n )
z" SDL_SetWindowSize" 3 sdl SDL_SetWindowSize ( a n n -- void )
z" SDL_HideWindow" 1 sdl SDL_HideWindow ( a -- void )
0 value con-loaded   0 value con-running
create sev 64 allot
: sev-new ( type -- )   sev 64 erase  sev l!  window-handle ?dup if SDL_GetWindowID sev 8 + l! then ;
: sev-push ( -- )   sev SDL_PushEvent drop ;
: sdl-sym ( k -- sym | 0 )   \ the key code SDL gives for a key of ui
   ui-k-ctrl invert and  ui-k-shift invert and
   dup ui-k-up = if drop $40000052 exit then
   dup ui-k-down = if drop $40000051 exit then
   dup ui-k-right = if drop $4000004f exit then
   dup ui-k-left = if drop $40000050 exit then
   dup ui-k-home = if drop $4000004a exit then
   dup ui-k-end = if drop $4000004d exit then
   dup ui-k-pgup = if drop $4000004b exit then
   dup ui-k-pgdn = if drop $4000004e exit then
   dup ui-k-del = if drop $7f exit then
   dup $ff00 >= if drop 0 exit then
   fold-case ;
: sdl-scan ( sym -- n )   \ the place on the keyboard SDL gives with it (keys reads it)
   dup $40000000 and if $1ff and exit then
   dup [char] a [char] z 1+ within if [char] a - 4 + exit then
   dup [char] 1 [char] 9 1+ within if [char] 1 - 30 + exit then
   dup [char] 0 = if drop 39 exit then
   dup 13 = if drop 40 exit then   dup 27 = if drop 41 exit then
   dup 8 = if drop 42 exit then   dup 9 = if drop 43 exit then
   dup 32 = if drop 44 exit then   $7f = if 76 else 0 then ;
: con-text ( k -- )   \ a character typed: SDL_TEXTINPUT
   SDL_TEXTINPUT sev-new  cp-utf8 sev 12 + swap cmove  sev-push ;
: con-key-ui ( -- )
   ui-key  ui-mouse-kind ui-key-down =  over sdl-sym  { k down sym }
   sym 0= if exit then
   down if SDL_KEYDOWN else SDL_KEYUP then sev-new
   down sev 12 + c!  sym sdl-scan sev 16 + l!  sym sev 20 + l!  k ui-k-ctrl and if $40 sev 24 + w! then  sev-push
   down 0= k ui-k-ctrl and or if exit then
   k 32 < k 127 = or k $ff00 >= or if exit then
   k con-text ;
: con-xy ( mx my -- x y )   \ in the pixels of the hidden window
   gfx-fit  swap fit-x - gfx-w * fit-w 1 max /  swap fit-y - gfx-h * fit-h 1 max / ;
: con-mouse-ui ( -- )
   ui-mouse-kind { kind }
   kind ui-down = if $401 else kind ui-up = if $402 else kind ui-drag = if $400 else exit then then then
   sev-new  ui-mouse con-xy  sev 24 + l!  sev 20 + l!
   1 sev 16 + c!   \ the left button
   kind ui-down = if 1 sev 17 + c! then
   kind ui-drag <> if 1 sev 18 + c! then
   sev-push ;
: con-close-ui ( -- )   SDL_QUIT sev-new sev-push ;   \ as the close box of its window
: con-sync ( -- )   \ the hidden window of SDL takes the size of the canvas
   ui-canvas-size { cw ch }
   cw ch * 0= if exit then
   cw gfx-w = ch gfx-h = and if gfx-show exit then
   cw ch gfx-room
   window-handle cw ch SDL_SetWindowSize drop
   window-handle SDL_HideWindow drop   \ Haiku showed it on the screen
   $200 sev-new  6 sev 12 + c!  cw sev 16 + l!  ch sev 20 + l!  sev-push ;   \ SIZE_CHANGED
: con-sync-in ( -- )   ui-this >r  gfx-win ui-use  con-sync  r> ui-use ;
: con-host-open ( w h -- )   \ host-open: its window, the canvas fitted to the desktop
   { w h }   cwd-back
   0 to gfx-w  0 to gfx-h
   gfx-name count ui-window
     w h fit-size ['] con-mouse-ui ui-canvas  ['] con-key-ui ui-onkeys
     ['] con-close-ui ui-onclose  ['] con-sync ui-onresize
   ui-this to gfx-win
   gfx-win -1 gfx-name count task-add
   ui-run  con-sync-in ;
: con-hooks ( -- )
   ['] con-host-open to host-open   ['] gfx-flip to host-flip
   ['] ui-poll to host-events   ['] gfx-close to host-close ;
\ what the console takes and gives back: type, key, key?, the size of the terminal, the
\ line editor's place
create io-kept 8 cells allot
also internals [defined] termios [if] also termios [then]
: io-keep ( -- )
   ['] type defer@ io-kept !  ['] key defer@ io-kept cell+ !  ['] key? defer@ io-kept 2 cells + !
   le-place @ io-kept 3 cells + !  le-force @ io-kept 4 cells + !  echo @ io-kept 5 cells + !
   [defined] form-hook [if] form-hook io-kept 6 cells + ! [then] ;
: io-back ( -- )
   io-kept @ ['] type defer!  io-kept cell+ @ ['] key defer!  io-kept 2 cells + @ ['] key? defer!
   io-kept 3 cells + @ le-place !  io-kept 4 cells + @ le-force !  io-kept 5 cells + @ echo !
   [defined] form-hook [if] io-kept 6 cells + @ to form-hook [then] ;
[defined] termios [if] previous [then] previous
: console-run ( a n -- )   \ loaded once, as lugforth --gui does, then a Forth prompt
   2drop
   con-loaded 0= if   \ as gui-load, with the sdl2 of now: its first one loads gfx again
     s" sdl2 gui-src eval-copy" evaluate  -1 to con-loaded
   then
   s" sdl2 desktop console  also sdl2 definitions" evaluate
   repl ;
: sdl-console ( -- )
   gfx-running term-busy or if s" One program of gfx or terminal at a time" ui-message exit then
   s" Console" s" 🖥️" with-emoji 31 min gfx-name place
   con-hooks  -1 to gfx-running  -1 to con-running  io-keep  argc >r  1 argc!
   0 0 ['] console-run run-guarded
   r> argc!  io-back  screen-open? if close-screen then
   0 to gfx-running  0 to con-running  0 gfx-name c! ;
previous
[else]
: sdl-console ( -- )   s" repl" s" Console" s" 🖥️" with-emoji run-terminal ;   \ no SDL, the browser
[then]

( ---- Starting what an icon says ---- )
[defined] gfx-hooks [if]
: run-file ( a n -- )   \ a Forth program: its screen in a window of the desktop
   gfx-running if 2drop s" One program of gfx at a time" ui-message exit then
   file-path  gfx-name c@ 0= if 2dup base-name 31 min gfx-name place then
   gfx-hooks  -1 to gfx-running
   ['] quiet-included run-guarded
   0 to gfx-running  gfx-ended  0 gfx-name c! ;
[else]
: run-file ( a n -- )   \ a Forth program: in its own window (the browser: a window of the page)
   file-path  -1 ui-screen-window
   ['] quiet-included run-guarded
   0 ui-screen-window ;
[then]
' run-file is desk-run-file
: run-ui-program ( i -- )   \ a program of ui words: its windows beside the desktop
   { i }
   i task-of-icon dup 0< 0= if cells task-win + @ ui-front exit then drop
   -1 to ui-newest
   i icon-cmd file-path ['] quiet-included run-guarded
   ui-newest dup 0< if drop exit then
   dup w-desk = if drop exit then
   i i icon-title task-add ;
: launch ( i -- )
   { i }
   i icon-kind 0 = if open-files exit then
   i icon-kind 1 = if i icon-cmd i icon-title run-terminal exit then
   i icon-kind 3 = if open-settings exit then
   i icon-kind 4 = if sdl-console exit then
   i icon-kind 5 = if i run-ui-program exit then
   i icon-title 31 min gfx-name place  i icon-cmd run-file ;
: program-5 ( a n ca cn la ln -- )   \ a ui program: the icon that runs file a n, else a new icon (command ca cn)
   { a n ca cn la ln }
   nicon 0 ?do  i icon-kind 5 = if i icon-cmd a n search nip nip if i launch unloop exit then then  loop
   5 la ln ca cn icon  nicon 1- launch ;
: live ( -- )   s" ui_live.fs" s" examples/utils/ui_live.fs" s" Live" program-5 ;   \ Lugforth live
: calculator ( -- )   s" ui_rpn.fs" s" examples/utils/rpn/ui_rpn.fs" s" RPN" program-5 ;

( ---- The menu of the logo ---- )
: forth-terminal ( -- )   s" repl" s" Forth" s" 💻" with-emoji run-terminal ;
: desk-quit ( -- )   w-desk ui-close ;
: run-entry ( k -- )
   entry
   dup e-live = if drop live exit then
   dup e-calc = if drop calculator exit then
   dup e-term = if drop forth-terminal exit then
   dup e-files = if drop open-files exit then
   dup e-settings = if drop open-settings exit then
   dup e-quit = if drop desk-quit exit then
   launch ;
: window-gone ( win -- )   \ a window of the desktop closed: its button goes
   dup dlg-win = if  0 to dlg-win  dlg-done 0= if dlg-cancel then  then
   task-remove ;   \ a window of the desktop closed: its button goes

( ---- Start ---- )
\ the folder of the project: two above this file, known while it loads
[defined] dk-getcwd [if]
: cwd-first ( -- )   home 200 dk-getcwd drop  home z>s nip to home#  s" /" home home# + swap cmove  1 +to home# ;
[else]
: cwd-first ( -- ) ;
[then]
: set-home ( a n -- )   \ made absolute: the programs are included from elsewhere
   dup 0= if 2drop s" ." then
   0 to home#
   over c@ [char] / <> if cwd-first then
   190 min  tuck home home# + swap cmove  +to home#
   s" /../../" home home# + swap cmove  7 +to home# ;
[defined] web [if] [else] also internals sourcedirname previous set-home [then]
: find-home ( -- ) ;

[defined] web [if]
create word-name 40 allot
: command-here? ( i -- f )   \ the first word of its command is known (no ed in the browser)
   icon-cmd  2dup s" repl" compare 0= if 2drop -1 exit then
   2dup bl scan nip -  31 min word-name place  word-name find nip ;
: no-files ( -- )   \ the browser has no folders, no editor: no icon for them
   0 nicon 0 ?do
     i icon-kind 0<>  i icon-kind 1 <> i command-here? or  and if
       i icon-at over icon-at icon-size cmove  1+
     then
   loop to nicon
   nicon 0 ?do  i 6 / 90 * 20 +  i 6 mod 88 * 16 +  i icon-xy!  loop ;   \ in columns again
[else]
: no-files ( -- ) ;
[then]
: desk-bar ( -- )   \ the logo opens the menu, then a button for each window
   ui-row[
     logo-rgba 56 40 ui-picture-menu[
       entries 0 ?do  i entry-name  i ['] run-entry action-of  ui-item  loop
     ]ui-picture-menu
     max-task 0 ?do
       s" -" i ['] task-click action-of ui-button
       ui-last dup i cells task-buttons + !  0 swap ui-visible!
     loop
   ]ui-row ;
-1 value last-icon   0 value last-time
: clicked? ( i -- f )   \ it starts: at one click, or a second one within half a second
   dk-click 1 = if drop -1 exit then
   ms-ticks { i t }
   i last-icon =  t last-time - 500 <  and if  -1 to last-icon  -1 exit  then
   i to last-icon  t to last-time  0 ;
: icon-act ( i -- )   \ a click starts it; a drag left it at a new place, kept
   { i }
   ui-mouse-kind ui-icon-moved = if   \ the area may be bigger than the SDL desktop: as it is
     ui-mouse  i icon-at 98 + w!  i icon-at 96 + w!  ini-save  -1 to last-icon exit
   then
   i clicked? if i launch then ;
: desk-icons ( -- )   \ in the area, where lugforth.ini puts them
   icon-w max-icon cells erase
   nicon 0 ?do  i icon-shown? if
     i icon-kind tile tile-w tile-h  i icon-title  i ['] icon-act action-of  ui-icon
     i icon-x i icon-y ui-last ui-move
     ui-last i cells icon-w + !
     i icon-hidden? if 0 ui-last ui-visible! then
   then loop ;
: build ( -- )
   find-home  cwd-keep  0 to nicon
   ini-load  nicon 0= if default-icons then  no-files
   make-pictures  make-entries
   ['] window-gone ui-onclosed
   desk-dialogs
   s" Lugforth desktop" ui-window  ui-maximize
     desk-bar
     ui-area[ desk-icons ]ui-area
     dk-bg ui-area-colour!  dk-area-w dk-area-h ui-area-size!  dk-title ui-title-colour!
   ui-this to w-desk ;

previous  also forth definitions previous
also desk-ui ' build previous
[defined] desk-test [if] constant desk-build [else]
execute  ui-run  bye
[then]

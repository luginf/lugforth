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

\ The icons of the desktops (desktop.fs with SDL, ui_desktop.fs with the ui words) and
\ their settings, the desk- lines of lugforth.ini: both desktops show the same icons.
\ The including file defines first dk-w dk-h (the size of the desktop of desktop.fs,
\ kept in desk-size), dk-bg (its color) and bar-h (the height of its taskbar).
\ Kind 5, a program of the ui words, runs in a window of ui_desktop.fs beside the
\ others; desktop.fs runs it as a program (kind 2).

( ---- Icons: kind 0 the file manager, 1 a command in a terminal window, 2 a Forth program, 3 the settings, 4 the SDL console, 5 a ui program ---- )
16 constant max-icon
104 constant icon-size    ( byte 0 kind, 1 to 20 label, 21 to 94 command, 95 hidden, 96 and 98 the place )
create icons max-icon icon-size * allot   0 value nicon
: icon ( kind la ln ca cn -- )   \ label and command, the command of a program is a path from the folder where desk was started
  { kind la ln ca cn }
  icons nicon icon-size * + { p }
  nicon max-icon >= if exit then
  p icon-size erase  kind p c!
  la p 1+ ln 19 min cmove
  ca p 21 + cn 72 min cmove
  nicon 6 / 90 * 20 + p 96 + w!   nicon 6 mod 88 * 16 + p 98 + w!
  1 +to nicon ;
: icon-at ( i -- a ) icon-size * icons + ;
: icon-label ( i -- a n ) icon-at 1+ z>s ;
: icon-cmd ( i -- a n ) icon-at 21 + z>s ;
: icon-kind ( i -- n ) icon-at c@ ;
: icon-x ( i -- n ) icon-at 96 + uw@ ;
: icon-y ( i -- n ) icon-at 98 + uw@ ;
: icon-hidden? ( i -- f ) icon-at 95 + c@ 0<> ;   \ the ui desktop does not show it
: icon-hidden! ( f i -- ) swap 0<> 1 and swap icon-at 95 + c! ;
: icon-xy! ( x y i -- )   \ kept inside the desktop
  { x y i }
  x 0 max dk-w 74 - min  i icon-at 96 + w!
  y 0 max dk-h bar-h - 80 - min  i icon-at 98 + w! ;
: icon@ ( kind la ln ca cn x y -- )   \ one icon of the settings file, with its place
  { kind la ln ca cn x y }
  nicon max-icon >= if exit then
  kind la ln ca cn icon  x y nicon 1- icon-xy! ;
: icon-place ( la ln x y -- )   \ from the settings file: the icon with this label goes there
  { la ln x y }
  nicon 0 ?do i icon-label la ln compare 0= if x y i icon-xy! then loop ;
: icon-hit ( x y -- i )
  { px py }
  -1 { r }
  nicon 0 ?do
    px i icon-x >=  px i icon-x 70 + < and
    py i icon-y >=  py i icon-y 76 + < and and if i to r then
  loop r ;
-1 value icon-sel   0 value icon-time

( ---- Running a program: included without its message, so that a bye turned into a
  throw by the desktop comes back quietly; the error itself is still thrown ---- )
also internals
[defined] raw-included [defined] path-join and [defined] include+ and [if]
: quiet-included ( a n -- )
   sourcefilename >r >r
   >r >r sourcedirname r> r> path-join 2dup sourcefilename!
   ['] raw-included ['] with-layers catch
   dup 0= if sourcefilename& include+ then
   r> r> sourcefilename!  throw ;
[else]
: quiet-included ( a n -- )   included ;
[then]
previous

[defined] posix [if]
( ---- Settings: the desk- lines of lugforth.ini, the file of the console window ---- )
\ desk-bg=0B3D4D   desk-size=1024x768   desk-icon=kind|x|y|label|command
\ desk-area=1024x768 (the ui desktop: its fixed size, 0x0 when it fills its window)
\ desk-title=3A6EA5 (the ui desktop: the title bars of its windows; none: the system's)
\ desk-term=800x480 desk-term-font=1 desk-click=1 (the ui desktop: its terminal window,
\ the size of its letters, one or two clicks to start an icon)
\ desk-hide=label (the ui desktop: an icon it does not show, one line each)
also posix z" getenv" 1 sysfunc dk-getenv
z" mkdir" 2 sysfunc dk-mkdir previous
create ini-path 400 allot   0 value ip-n
: ip+ ( a n -- ) { a n } a ini-path ip-n + n cmove  n +to ip-n  0 ini-path ip-n + c! ;
: env+ ( z -- f )   \ appends the variable, false when it is not set or empty
  dk-getenv ?dup if dup c@ if z>s 200 min ip+ -1 exit then drop then 0 ;
: ini-dir ( -- )   \ the same folder as the console window and the editors
  0 to ip-n
  z" LUGFORTH_HOME" env+ if exit then
  z" XDG_CONFIG_HOME" env+ if s" /lugforth" ip+ exit then
  z" HOME" env+ if s" /.config/lugforth" ip+ exit then
  z" APPDATA" env+ if s" /lugforth" ip+ exit then
  s" ." ip+ ;
: ini-mkdirs ( -- )   \ the folder of ini-path, and its parents
  ip-n 1 ?do
    ini-path i + c@ 47 = if 0 ini-path i + c!  ini-path 493 dk-mkdir drop  47 ini-path i + c! then
  loop
  ini-path 493 dk-mkdir drop ;
: ini-name ( -- a n )   ini-dir s" /lugforth.ini" ip+ ini-path ip-n ;
: ini-in-home ( a n -- a' n' )   \ $HOME and then a n, or an empty name with LUGFORTH_HOME or no HOME
  { a n }  0 to ip-n
  z" LUGFORTH_HOME" dk-getenv if s" " exit then
  z" HOME" env+ 0= if s" " exit then
  a n ip+  ini-path ip-n ;
create ini-buf 4000 allot   0 value ini-n
create old-buf 4000 allot   0 value old-n
create nl-str 10 c,
: ib+ ( a n -- ) { a n }  ini-n n + 4000 > if exit then  a ini-buf ini-n + n cmove  n +to ini-n ;
: ib-nl ( -- )   nl-str 1 ib+ ;
: ib-num ( n -- ) base @ >r decimal  0 <# #s #> ib+  r> base ! ;
: ib-hex ( n -- ) base @ >r 16 base !  0 <# # # # # # # #> ib+  r> base ! ;
: dk-bg! ( n -- ) to dk-bg ;
: dk-size! ( w h -- ) 480 max to dk-h  640 max to dk-w ;
: file>old ( a n -- f )
  0 to old-n  dup 0= if 2drop 0 exit then
  r/o open-file if drop 0 exit then { fid }
  old-buf 3990 fid read-file if drop 0 then to old-n
  fid close-file drop -1 ;
: ini-fetch ( -- )   \ lugforth.ini, or the one of ~/.local/share as long as there is no new one
  ini-name file>old if exit then
  s" /.local/share/lugforth/lugforth.ini" ini-in-home file>old drop ;
defer ini-each   ( a n -- )
0 value ls
: ini-lines ( -- )
  0 to ls
  old-n 0 ?do
    old-buf i + c@ 10 = if old-buf ls + i ls - ini-each  i 1+ to ls then
  loop
  old-n ls > if old-buf ls + old-n ls - ini-each then ;
: desk-line? ( a n -- f )   5 min s" desk-" compare 0= ;
: starts? { a n b m -- f }   n m >= if a m b m compare 0= else 0 then ;
: own-line? ( a n -- f )   \ a line that ini-save writes again
  [defined] dk-area-w [if] desk-line? [else]   \ desktop.fs keeps those of the ui desktop
  2dup s" desk-bg=" starts? >r  2dup s" desk-size=" starts? >r  s" desk-icon=" starts?  r> or r> or
  [then] ;
: keep-other ( a n -- )   2dup own-line? if 2drop else ib+ ib-nl then ;
: ini-save ( -- )
  0 to ini-n
  ini-fetch  ['] keep-other is ini-each  ini-lines
  s" desk-bg=" ib+ dk-bg ib-hex ib-nl
  s" desk-size=" ib+ dk-w ib-num s" x" ib+ dk-h ib-num ib-nl
  [defined] dk-area-w [if]   \ the ui desktop: its fixed size, 0x0 when it fills its window
  s" desk-area=" ib+ dk-area-w ib-num s" x" ib+ dk-area-h ib-num ib-nl
  dk-title 0< 0= if s" desk-title=" ib+ dk-title ib-hex ib-nl then
  s" desk-term=" ib+ dk-term-w ib-num s" x" ib+ dk-term-h ib-num ib-nl
  s" desk-term-font=" ib+ dk-term-font ib-num ib-nl
  s" desk-click=" ib+ dk-click ib-num ib-nl
  [then]
  nicon 0 ?do
    s" desk-icon=" ib+  i icon-kind ib-num  s" |" ib+  i icon-x ib-num  s" |" ib+  i icon-y ib-num
    s" |" ib+  i icon-label ib+  s" |" ib+  i icon-cmd ib+ ib-nl
  loop
  [defined] dk-area-w [if]
  nicon 0 ?do  i icon-hidden? if s" desk-hide=" ib+ i icon-label ib+ ib-nl then  loop
  [then]
  ini-dir ini-mkdirs
  ini-name w/o create-file if drop exit then
  { fid }
  ini-buf ini-n fid write-file drop
  fid close-file drop ;
: number-of ( a n base -- u )   base @ >r base !  0 0 2swap >number 2drop drop  r> base ! ;
: cut { a n c } ( -- rest restn head headn )   \ at the first c
  n 0 ?do a i + c@ c = if a i + 1+  n i - 1-  a i  unloop exit then loop
  a n + 0  a n ;
: key-is { a n k kn -- rest restn f }   \ does the line start with this key
  n kn >= if a kn k kn compare 0= else 0 then
  if a kn +  n kn -  -1 else a n 0 then ;
0 value ik   0 value ix   0 value iy   0 value la   0 value ln
: icon-line ( a n -- )
  124 cut 10 number-of to ik
  124 cut 10 number-of to ix
  124 cut 10 number-of to iy
  124 cut to ln to la   ( what is left is the command )
  { ca cn }  ik la ln ca cn ix iy icon@ ;
: hide-line ( a n -- )   \ the icons of that label are hidden
  dup if 2dup + 1- c@ 13 = if 1- then then
  nicon 0 ?do  2dup i icon-label compare 0= if -1 i icon-hidden! then  loop 2drop ;
: size-line ( a n -- )   \ WIDTHxHEIGHT
  120 cut 10 number-of >r  10 number-of  r> swap dk-size! ;
: desk-line ( a n -- )
  s" desk-bg=" key-is if 16 number-of dk-bg! exit then
  s" desk-size=" key-is if size-line exit then
  s" desk-icon=" key-is if icon-line exit then
  [defined] dk-area-w [if]
  s" desk-area=" key-is if 120 cut 10 number-of >r 10 number-of r> to dk-area-w to dk-area-h exit then
  s" desk-title=" key-is if 16 number-of to dk-title exit then
  s" desk-term=" key-is if 120 cut 10 number-of >r 10 number-of r> 160 max to dk-term-w 96 max to dk-term-h exit then
  s" desk-term-font=" key-is if 10 number-of 1 max 3 min to dk-term-font exit then
  s" desk-click=" key-is if 10 number-of 1 max 2 min to dk-click exit then
  s" desk-hide=" key-is if hide-line exit then
  [then]
  2drop ;
: ini-load ( -- )
  ini-fetch  ['] desk-line is ini-each  ini-lines ;
[else]   \ the browser: the icons of default-icons, nothing kept
: ini-load ( -- ) ;   : ini-save ( -- ) ;
: dk-bg! ( n -- ) to dk-bg ;
[then]

: default-icons ( -- )
  nicon if exit then
  0 s" Files" s" " icon
  1 s" Forth" s" repl" icon
  4 s" Console" s" " icon
  1 s" Writhdeck" s" writhdeck" icon
  1 s" Ed" s" ed" icon
  3 s" Settings" s" " icon
  2 s" Snake" s" examples/games/gfx_snake.fs" icon
  2 s" 2048" s" examples/games/gfx_2048.fs" icon
  2 s" Tetris" s" examples/games/gfx_tetris.fs" icon
  2 s" Minesweeper" s" examples/games/gfx_minesweeper.fs" icon
  2 s" Demo" s" examples/graphics/gfx_demo.fs" icon
  2 s" RPN" s" examples/utils/rpn/gfx_rpn.fs" icon
  5 s" Live" s" examples/utils/ui_live.fs" icon ;

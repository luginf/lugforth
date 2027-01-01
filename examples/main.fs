#! /usr/bin/env lugforth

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

\ The launcher of the examples: a menu of the programs named in catalogue.txt, each
\ started in a lugforth of its own (Linux and Windows; macOS untried). The menu is drawn
\ with SDL2 (menu_gfx.fs), else in the terminal. --text asks for the terminal, --edit
\ changes the list there (catalogue_edit.fs).
\   lugforth examples/main.fs          from the source tree
\   lugforth lugforth.lug              the bundle (tools/make_examples_lug.sh), or lugforth alone beside it
\ With LUGFORTH_LAUNCHER_LIST set, prints the command of each program and leaves.

banner-off
vocabulary launcher   also launcher definitions   also internals

\ this folder, taken while the file is being included
create here-dir 1024 allot   variable here-len
sourcedirname dup here-len !  here-dir swap cmove
: here$ ( -- a n )   here-dir here-len @ ;

include catalogue.fs

\ ---- the command: 'lugforth' 'file', or -e words for a program with start words
[defined] vfs-backslash [if] vfs-backslash [else] 0 [then] constant on-windows
create cmd 4096 allot   variable cmd#
: cmd+ ( a n -- )   4000 cmd# @ - min 0 max  dup >r cmd cmd# @ + swap cmove r> cmd# +! ;
: cmdc ( c -- )   cmd cmd# @ + c!  1 cmd# +! ;
: quoted ( a n -- )   \ the text inside '...' for the shell, "..." for cmd.exe
   on-windows if cmd+ exit then
   over + swap ?do i c@ dup 39 = if drop s" '\''" cmd+ else cmdc then loop ;
: q ( -- )   on-windows if 34 else 39 then cmdc ;
: lugforth$ ( -- a n )   lib-exe-dir 2drop  lib-self 2@ ;
: file$ ( i -- )   here$ quoted  1 field@ quoted ;
: -e ( -- )   s"  -e " cmd+ q ;
: includes ( i -- )   \ -e 's" file" included' for each file of the path field
   1 field@ begin dup while
      bl cut  -e
      on-windows if s" r| " cmd+ else s\" s\" " cmd+ then
      here$ quoted quoted
      on-windows if s" | included" cmd+ else s\" \" included" cmd+ then  q
   repeat 2drop ;
: plain? ( i -- f )   \ one file and no start word: lugforth 'file' ['argument']
   dup 3 field@ nip if drop 0 exit then
   1 field@ bl cut 2drop nip 0= ;
: gui? ( i -- f )   0 field@ s" gui" compare 0= ;
: in-window? ( -- f )   \ the menu itself runs in the SDL console (lugforth --gui)
   argc 1 > if 1 argv s" --gui" compare 0= else 0 then ;
0 value gfx-menu   \ true while the SDL menu runs (menu_gfx.fs)
: term? ( i -- f )   0 field@ s" term" compare 0= ;
: one-file? ( i -- f )   dup plain? swap 4 field@ nip 0= and ;
: windowed? ( i -- f )   \ a terminal program to open in a console window of its own
   dup term? 0= if drop 0 exit then
   in-window? if drop -1 exit then
   gfx-menu swap one-file? and ;
: possible? ( i -- f )   \ --gui takes one file, no start word and no argument
   dup windowed? 0= if drop -1 exit then  one-file? ;
: command-end ( -- a n )   on-windows if q then  cmd cmd# @ ;
: command ( i -- a n )
   0 cmd# !   on-windows if q then   \ cmd /c takes away the first and the last quote of the line
   q lugforth$ quoted q
   dup gui? if drop s"  --gui" cmd+  [defined] own-lug-check [if] s"  --no-lug" cmd+ [then]  command-end exit then
   dup windowed? if s"  --gui" cmd+ then
   dup plain? if
      s"  " cmd+ q dup file$ q
      dup 4 field@ nip if s"  " cmd+ q here$ quoted dup 4 field@ quoted q then drop
   else
      dup includes  -e 3 field@ quoted s"  bye" cmd+ q
   then  command-end ;

: list-commands ( -- )
   #entries @ 0 ?do  i 0 field@ type ." |" i 1 field@ type ." |" i command type cr  loop ;

\ ---- the menu in the terminal
create answer 80 allot   variable answer-len
: ask ( -- n )   \ a number typed, 0 for Enter alone, -1 for q
   ." > " answer 79 accept  dup answer-len !  cr
   dup 0= if drop 0 exit then
   answer c@ 32 or [char] q = if drop -1 exit then
   0 swap 0 ?do answer i + c@ [char] 0 - dup 0 10 within if swap 10 * + else drop then loop ;
: .num ( n -- )   dup 10 < if space then . ;
include catalogue_edit.fs

: run-entry ( i -- )
   page dup 2 field@ type  dup 1 field@ dup if ."  (" type ." )" else 2drop then  cr
   dup possible? 0= if
      drop ." Start this one from a menu in a terminal: not from lugforth --gui." cr
   else
      dup 3 field@ nip 0= if ." bye comes back to the menu." cr then
      command system
   then
   cr ." Enter for the menu " answer 79 accept drop ;
: group-menu ( g -- )
   begin
      page dup group 2@ type cr cr
      dup group-end over group 2 cells + @ ?do
         i over group 2 cells + @ - 1+ .num  i 2 field@ type cr
      loop
      cr ." A number to start, Enter to go back." cr
      ask dup 0> while
      over group 2 cells + @ + 1-  over group-end over > if run-entry else drop then
   repeat
   0< if bye then  drop ;
: menu ( -- )
   begin
      page ." Lugforth examples" cr cr
      #groups @ 0 ?do  i 1+ .num  i group 2@ type cr  loop
      cr ." A number, e to edit the list, or q to leave." cr
      ask
      answer c@ 32 or [char] e = answer-len @ 0> and if drop edit-list 0 then
      dup 0< if drop bye then
      dup 0> over #groups @ <= and if 1- group-menu else drop then
   again ;

\ ---- which menu
\ on-mac? and on-haiku? are words of the posix vocabulary (Windows has none)
[defined] posix [if] also posix [then]
[defined] on-mac? [if] on-mac? [else] 0 [then]
[defined] on-haiku? [if] on-haiku? or [then]   constant own-display
[defined] posix [if] previous [then]
: option? { a n }   argc 2 max 2 ?do i argv a n compare 0= if unloop -1 exit then loop 0 ;
: set? ( z -- f )   lib-env nip 0<> ;
: display? ( -- f )   \ without a display SDL may take the tty: not tried then
   on-windows if -1 exit then
   own-display if -1 exit then   \ macOS, Haiku: no DISPLAY to look for
   z" DISPLAY" set?  z" WAYLAND_DISPLAY" set? or ;
: gfx-menu? ( -- f )   \ the SDL menu ran; false: nothing to show it with
   display? 0= if 0 exit then
   depth >r
   s" menu_gfx.fs" ['] included catch
   if begin depth r@ > while drop repeat r> drop
      gfx-menu if bye then  0 exit then   \ once the window was shown, an error (Ctrl+C) leaves
   r> drop -1 ;

: start ( -- )
   z" LUGFORTH_LAUNCHER_LIST" set? if read-catalogue list-commands bye then
   s" --edit" option? if edit-list bye then
   read-catalogue
   s" --text" option? in-window? or 0= if gfx-menu? drop then
   only forth also internals also launcher definitions
   menu bye ;
start

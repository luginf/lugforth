\ Copyright 2021 Bradley D. Nelson
\ Modifications Copyright 2026 Luginfo10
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

( Include first argument if any )
internals definitions
( lugforth --gui [file.fs]: the console window with a menu; a terminal if it cannot open )
create lug-main 4200 allot
: lug? ( a n -- f )   \ the name ends with .lug
   dup 4 < if 2drop 0 exit then  + 4 - 4 s" .lug" compare 0= ;
: lug-included ( a n -- )   \ a project container: its main.fs runs, the other files are name.lug/x.fs
   4190 min dup >r  lug-main swap cmove
   s" /main.fs" drop lug-main r@ + 8 cmove
   lug-main r> 8 + included ;
DEFINED? gui-load [IF]
\ SDL on Haiku moves to the folder of lugforth when it opens: come back, or the relative
\ names of the user (lugforth --gui prog.fs, include, cat...) are not found
DEFINED? posix [IF] also posix [ELSE] also forth [THEN]
DEFINED? getcwd [IF]
create gui-folder 4096 allot
: gui-folder@ ( -- f )   gui-folder 4096 getcwd 0<> ;
: gui-folder! ( f -- )   if gui-folder chdir drop then ;
[ELSE]   \ Windows, which boots with this file too (its posix vocabulary is only for SDL2)
: gui-folder@ ( -- f )   0 ;
: gui-folder! ( f -- )   drop ;
[THEN]
previous
: gui-open ( -- )
   gui-folder@  gui-load s" sdl2 desktop console" eval-copy  gui-folder! ;
: gui-restore ( -- )
   only forth also internals 1 'argc ! previous
   \ as in a terminal where `sdl2` loaded the words: what a program defines goes in sdl2, over the
   \ words of sdl2.fs and of the console that it reuses by name (px, cols, margin, grid...)
   s" also sdl2 definitions" evaluate ;
: gui-start ( -- )
   ['] gui-open catch if
      only forth definitions
      s" --gui: cannot open a window (SDL2 or a display is missing)" type cr
      gui-tty? 0= if 1 terminate then exit
   then
   argc 3 >= if
      2 argv 2dup lug? if ['] lug-included else ['] included then  catch if 2drop then
   then
   gui-restore ;
[ELSE]
: gui-start ( -- )   s" --gui: this build has no window (lugforth-mini)" type cr 1 terminate ;
[THEN]
: e-add { buf n i -- buf n' }   \ the argument i and a blank, after the n bytes already there
   i argv 4000 n - 0 max min { a l }
   a buf n + l cmove  32 buf n l + + c!  buf n l + 1+ ;
: e-is-e? ( i -- f )   dup argc < if argv s" -e" compare 0= else drop 0 then ;
: e-line ( from -- a n next )   \ the arguments from there up to the next -e, one line of Forth
   { i }  4096 allocate throw 0
   begin i argc < if i e-is-e? 0= else 0 then while  i e-add  1 +to i  repeat
   i ;
: e-run ( -- )   \ lugforth -e words... [-e words...]: each -e starts a line, run in order
   1 begin dup argc < while
      1+ e-line >r  ['] evaluate catch ?dup if
         ."  ERROR" explain-throw cr 1 terminate
      then  r>
   repeat drop ;
DEFINED? lay-bare [IF]
: mark-bare ( f -- )   to lay-bare ;
[ELSE]
: mark-bare ( f -- )   drop ;   \ a boot with no layers
[THEN]
DEFINED? tic80-loader [IF] also tic80-loader [ELSE] also forth [THEN]
: script-included ( a n -- )   ( the file given to lugforth; a TIC-80 cart runs as one, common/tic80.fs )
2dup lug? if lug-included exit then
[ DEFINED? tic80-cart? ] [IF] 2dup tic80-cart? if tic80-included exit then [THEN]
   included ;
previous
: autoexec
   [ DEFINED? lib-env ] [IF] z" LUGFORTH_NO_BANNER" lib-env nip if banner-off then [THEN]   ( --no-banner, -q; not on Windows )
   ( lugforth or lugforth --gui, with no program: the prompt starts with forth, shell and apps, common/layers.fs )
   argc 1 =  argc 2 = if 1 argv s" --gui" compare 0= else 0 then  or mark-bare
   ( Open passed file if any. )
   argc 2 >= if
      1 argv s" -e" compare 0= if
         argc 3 < if s" -e needs Forth words: lugforth -e writhdeck notes.txt" type cr 1 terminate then
         e-run exit
      then
      1 argv s" --gui" compare 0= if gui-start exit then
      1 argv ['] script-included catch if 1 terminate then exit
   then
   ( Open remembered file if any. )
   ['] revive catch drop
;
' autoexec ( leave on dstack for fini.fs )
forth definitions

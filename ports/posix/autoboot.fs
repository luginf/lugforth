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
: lug? ( a n -- f )   vfs-lug? ;   \ the name ends with .lug or .zip
: lug-included ( a n -- )   \ a project container: its main.fs runs, the other files are name.lug/x.fs
   4190 min dup >r  lug-main swap cmove
   s" /main.fs" drop lug-main r@ + 8 cmove
   lug-main r> 8 + included ;
\ A program given with the binary: mon_jeu (mon_jeu.exe) beside mon_jeu.lug runs that container as if
\ it were the first argument, the arguments of the command after it. The binary still named lugforth
\ only does it with no argument, so that lugforth prog.fs stays what it is. Never with -e, with
\ --no-lug, nor when the argument names the container (a program that starts itself again).
DEFINED? lib-exe-dir [IF]
create own-lug 4200 allot   variable own-lug#   variable own-dir#
: own-lower ( c -- c )   dup [char] A [char] Z 1+ within if 32 + then ;
: own-same? { a b n }   ( n characters, ignoring case )
   n 0 ?do a i + c@ own-lower b i + c@ own-lower <> if 0 unloop exit then loop -1 ;
: own-exe ( a n -- a n2 )   ( without its .exe )
   dup 4 > if 2dup + 4 - s" .exe" drop 4 own-same? if 4 - then then ;
: own-path! ( -- f )   ( own-lug gets the folder and the name of the binary, with .lug )
   lib-exe-dir own-dir# ! drop   lib-self 2@ own-exe
   dup 0= over 4190 > or if 2drop 0 exit then
   dup >r own-lug swap cmove  s" .lug" drop own-lug r@ + 4 cmove  r> 4 + own-lug# !  -1 ;
: own-base ( -- a n )   own-lug own-dir# @ +  own-lug# @ own-dir# @ - ;   ( mon_jeu.lug )
: own-plain? ( -- f )   own-base 4 - dup 8 = if drop s" lugforth" drop 8 own-same? else 2drop 0 then ;
: own-at ( -- i )   argc 1 > if 1 argv s" --gui" compare 0= if 2 else 1 then else 1 then ;
: own-arg? ( i a n -- f )   rot dup argc < if argv compare 0= else drop 2drop 0 then ;
: own-arg-remove { i }   argc 1- i ?do 'argv @ i 1+ cells + @ 'argv @ i cells + ! loop  -1 'argc +! ;
: own-arg-insert { z i }
   align here argc 1+ cells allot { v }
   'argv @ v i cells cmove   z v i cells + !
   'argv @ i cells + v i 1+ cells + argc i - cells cmove
   v 'argv !  1 'argc +! ;
: own-load? ( i -- f )   ( the container goes in at the argument i )
   own-path! 0= if drop 0 exit then
   dup argc < if
      own-plain? if drop 0 exit then
      dup s" -e" own-arg? if drop 0 exit then
      dup argv own-base search nip nip if drop 0 exit then
   then drop
   own-lug own-lug# @ r/o open-file if drop 0 else close-file drop -1 then ;
: own-lug-check ( -- )
   own-at s" --no-lug" own-arg? if own-at own-arg-remove exit then
   own-at own-load? if own-lug own-lug# @ s>z own-at own-arg-insert then ;
[ELSE]
: own-lug-check ( -- ) ;
[THEN]
\ the container the program comes from, x.lug or x.lug/prog.fs, kept as a whole path: the
\ libraries are looked for in its lib/ too (ports/posix/lib_path.fs, ports/windows/windows_sdl2.fs)
: prog-lug! ( a n -- )
   2dup lug? 0= if vfs-split 0= if exit then 2drop then
   2dup vfs-absolute? 0= if vfs-here vfs-join then
   dup 4190 > if 2drop exit then
   dup >r vfs-prog swap cmove  [char] / vfs-prog r@ + c!  r> 1+ vfs-prog# ! ;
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
   argc 3 >= if 2 argv prog-lug! then   \ before the console: its files of lib/ may be there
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
2dup prog-lug!
2dup lug? if lug-included exit then
[ DEFINED? tic80-cart? ] [IF] 2dup tic80-cart? if tic80-included exit then [THEN]
   included ;
previous
: autoexec
   own-lug-check
   [ DEFINED? lib-env ] [IF] z" LUGFORTH_NO_BANNER" lib-env nip if banner-off then [THEN]   ( --no-banner, -q )
   ( lugforth or lugforth --gui, with no program: the prompt starts with forth, shell and apps, common/layers.fs )
   argc 1 =  argc 2 = if 1 argv s" --gui" compare 0= else 0 then  or mark-bare
   ( Open passed file if any. )
   argc 2 >= if
      1 argv s" -e" compare 0= if
         argc 3 < if s" -e needs Forth words: lugforth -e writhdeck notes.txt" type cr 1 terminate then
         e-run exit
      then
      1 argv s" --gui" compare 0= if gui-start exit then
      [ DEFINED? lib-pkg-root ] [IF]   ( the packages, lib/pkg.fs: it ends with the status of the command )
      1 argv s" --pkg" compare 0= if 
         s" pkg.fs" ['] lib-include catch if 1 terminate then  s" also internals pkg-main" evaluate 1 terminate then
      [THEN]
      1 argv ['] script-included catch if 1 terminate then exit
   then
   ( Open remembered file if any. )
   ['] revive catch drop
;
' autoexec ( leave on dstack for fini.fs )
forth definitions

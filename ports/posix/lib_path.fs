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

( lib/: the libraries that are not built in, found from any folder )
\   lib-path ( a n -- a2 n2 )   the whole path of the file a n of lib/
\   lib-needs ( "name" -- )      includes it once, as needs does: lib-needs httpd.fs
\   lib-include ( a n -- )       the same for a name on the stack (from a file or a zip)
\ The folder lib/ is looked for, in this order: $LUGFORTH_LIB; beside lugforth (a
\ release); ../../lib from it (the source tree: out/posix/lugforth); ../share/lugforth/lib
\ (the AppImage, an install in /usr/local); ../data/lugforth/lib (Haiku); then
\ $LUGFORTH_EXAMPLES/../lib, the lib/ inside the .lug of the program started, and the data
\ folders of Haiku. The folder of lugforth comes
\ from /proc/self/exe, else from the command, else from PATH for a bare name (Haiku and
\ macOS have no /proc).
\ The packages of the user (lib/pkg.fs) come last, after the zips: they cannot take the place of a
\ library of lugforth.
\ When no folder holds the file, a zip is read (flat names, entries stored, not deflated) and
\ the text of the entry is evaluated: the zip glued to the end of lugforth (lugforth-full:
\ tools/pack_lib.fs), else lugforth-lib.zip in the folder of lugforth.

needs ../../common/lug.fs   \ the zip: inflate, zp-get, lug-get, lug-put

also posix also internals definitions

create lib-buf 1024 allot   variable lib-buf#
create lib-exe 800 allot   2variable lib-self   \ the whole name of lugforth: a n
z" getenv" 1 sysfunc lib-getenv
z" system" 1 sysfunc lib-system
: lib+ ( a n -- )   \ adds to the path being made, always zero terminated
   1000 lib-buf# @ - min 0 max
   >r lib-buf lib-buf# @ + r@ cmove r> lib-buf# +!
   0 lib-buf lib-buf# @ + c! ;
: lib-env ( z -- a n )   \ a variable of the environment, 0 0 when it is not set
   lib-getenv ?dup if z>s else 0 0 then ;
0 value lp-a   0 value lp-n   0 value lp-p   0 value lp-p#
: lp-cut ( -- k )   \ the length of the first folder of what is left of PATH
   0 begin dup lp-p# < if lp-p over + c@ [char] : <> else 0 then while 1+ repeat ;
: lib-on-path ( a n -- a2 n2 )   \ the folder of PATH that holds the command a n, or 0 0
   to lp-n to lp-a  z" PATH" lib-env to lp-p# to lp-p
   begin lp-p# 0> while
     lp-cut >r
     0 lib-buf# !  lp-p r@ lib+ s" /" lib+ lp-a lp-n lib+
     lib-buf lib-buf# @ r/o open-file 0= if
       close-file drop  lib-buf lib-exe r@ 1+ cmove
       lp-a lp-n lib-exe r@ 1+ + swap cmove  lib-exe r@ 1+ lp-n + lib-self 2!
       lib-exe r> 1+ exit
     then drop
     r> 1+ dup +to lp-p negate +to lp-p#
   repeat 0 0 ;
: lib-exe-dir ( -- a n )   \ the folder of the running lugforth, with its last /, or 0 0
   0 z" readlink" dlsym ?dup if >r z" /proc/self/exe" lib-exe 799 r> call3 sign-extend
   else -1 then
   dup 0> if lib-exe swap else drop 0 argv then
   2dup lib-self 2!
   2dup begin dup if 2dup + 1- c@ [char] / <> else 0 then while 1- repeat
   dup if 2swap 2drop exit then  2drop lib-on-path ;   \ a bare name: found by PATH
: lib-at? ( a n b m -- f )   \ the name in the folder a n followed by b m: does it open?
   0 lib-buf# !  2swap lib+ lib+  lib-wanted 2@ lib+
   lib-buf lib-buf# @ r/o open-file if drop 0 else close-file drop -1 then ;
: lib-find ( -- f )   \ the name in each folder, in the order above, until one opens
   z" LUGFORTH_LIB" lib-env dup if s" /" lib-at? if -1 exit then else 2drop then
   lib-exe-dir dup if
     2dup s" lib/" lib-at? if 2drop -1 exit then
     2dup s" ../../lib/" lib-at? if 2drop -1 exit then
     2dup s" ../share/lugforth/lib/" lib-at? if 2drop -1 exit then
     2dup s" ../data/lugforth/lib/" lib-at? if 2drop -1 exit then
   then 2drop
   z" LUGFORTH_EXAMPLES" lib-env dup if s" /../lib/" lib-at? if -1 exit then else 2drop then
   z" HOME" lib-env dup if s" /config/data/lugforth/lib/" lib-at? if -1 exit then else 2drop then
   vfs-prog$ dup if s" lib/" lib-at? if -1 exit then else 2drop then   \ in the program's .lug
   s" /boot/system/data/lugforth/lib/" s" " lib-at? ;

z" chmod" 2 sysfunc lib-chmod
:noname ( a n -- ) s>zt 384 lib-chmod drop ; is vfs-private   \ 0600: the copy lug.fs keeps while it writes
z" realpath" 2 sysfunc lib-realpath
create lib-abs 4200 allot
: lib-found ( -- a n )   \ the file lib-find opened, as an absolute path: a relative one would be read from the folder of the including file
   lib-buf c@ [char] / = if lib-buf lib-buf# @ exit then
   lib-buf lib-abs lib-realpath ?dup if z>s else lib-buf lib-buf# @ then ;

\ ---- a zip glued to lugforth (lugforth-full) or lugforth-lib.zip beside it (common/lug.fs)
: lib-zip ( -- a n )   \ lib-wanted from the zip glued to lugforth, else from lugforth-lib.zip
   lib-exe-dir 2drop   lib-self 2@ zp-get dup if exit then  2drop
   lib-exe-dir 0 lib-buf# !  lib+ s" lugforth-lib.zip" lib+
   lib-buf lib-buf# @ zp-get ;
\ the names already run from a zip (a file goes through required)
create lib-seen 1500 allot   variable lib-seen#
: lib-seen? ( -- f )
   0 begin dup lib-seen# @ < while
     dup lib-seen + count lib-wanted 2@ compare 0= if drop -1 exit then
     dup lib-seen + c@ + 1+
   repeat drop 0 ;
: lib-seen+ ( -- )
   lib-wanted 2@ dup lib-seen# @ + 1+ 1500 > if 2drop exit then
   dup lib-seen lib-seen# @ + c!  lib-seen lib-seen# @ + 1+ swap dup 1+ lib-seen# +!  cmove ;
: lib-missing ( -- )
   ." lib: no " lib-wanted 2@ type ."  in lib/, in lugforth-lib.zip or glued to lugforth (LUGFORTH_LIB can name the folder)" cr
   -38 throw ;

\ ---- the packages of the user (lib/pkg.fs): packages/NAME/NAME.fs in lib-pkg-root
create lib-root 1000 allot
: lib-pkg-root ( -- a n )   \ $LUGFORTH_PKG, else the folder of data of the user; 0 characters with no HOME
   z" LUGFORTH_PKG" lib-env dup if exit then 2drop
   0 lib-buf# !  z" XDG_DATA_HOME" lib-env dup if lib+ else
      2drop z" HOME" lib-env dup 0= if exit then  lib+ s" /.local/share" lib+ then
   s" /lugforth" lib+   lib-buf lib-root lib-buf# @ cmove  lib-root lib-buf# @ ;
: lib-pkg? ( -- f )   \ lib-wanted is NAME.fs, and the package NAME is there: its path is in lib-buf
   lib-wanted 2@ { a n }   n 4 < if 0 exit then   a n + 3 - 3 s" .fs" compare if 0 exit then
   a n s" /" search nip nip if 0 exit then
   lib-pkg-root dup 0= if 2drop 0 exit then
   0 lib-buf# !  lib+ s" /packages/" lib+ a n 3 - lib+ s" /" lib+ a n lib+
   lib-buf lib-buf# @ r/o open-file if drop 0 else close-file drop -1 then ;

: lib-load ( -- )
   lib-find if lib-found required exit then
   lib-seen? if exit then
   lib-zip dup 0= if 2drop  lib-pkg? if lib-found required exit then  lib-missing then
   lib-seen+  ['] evaluate with-layers ;
create lib-order 17 cells allot
variable lib-current
create lib-name 80 allot
: lib-dot? ( a n -- f )   { a n }  0 n 0 ?do a i + c@ [char] . = if drop -1 then loop ;

also forth definitions previous   ( internals stays in the order )
: lib-path ( a n -- a2 n2 )   \ the file a n of lib/, from any folder
   lib-wanted 2!  lib-find if lib-found exit then  lib-pkg? if lib-found exit then  lib-missing ;
: lib-include ( a n -- )   \ once: the file of lib/, else the entry of the zip; forth definitions while it loads; the search order and the current vocabulary are kept
   lib-wanted 2!
   get-current lib-current !   \ lib/ is written for forth definitions (--gui has gfx)
   [ also forth context @ previous ] literal set-current
   get-order dup lib-order !  0 ?do lib-order i 1+ cells + ! loop
   lib-load
   lib-order @ 0 ?do lib-order lib-order @ i - cells + @ loop  lib-order @ set-order
   lib-current @ set-current ;
: lib-needs ( "name" -- )   \ lib-needs httpd or lib-needs httpd.fs
   bl parse { a n }
   a n lib-dot? 0=  n 70 < and if
      a lib-name n cmove  s" .fs" lib-name n + swap cmove
      lib-name n 3 + lib-include exit
   then  a n lib-include ;
: lib-again ( a n -- )   \ the library redefined the word a n: run the new one, which parses the line itself
   (find) dup 0= if drop lib-missing then execute ;
: system ( a n -- )   \ runs a shell command: the SYSTEM of Forth 2012 (its status is lost)
   s>zt lib-system drop ;
previous previous forth definitions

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

( lib/: the libraries that are not built in, found from any folder )
\   lib-path ( a n -- a2 n2 )   the whole path of the file a n of lib/
\   lib-needs ( "name" -- )      includes it once, as needs does: lib-needs httpd.fs
\ The folder lib/ is looked for, in this order: $LUGFORTH_LIB; beside lugforth (a
\ release); ../../lib from it (the source tree: out/posix/lugforth); ../share/lugforth/lib
\ (the AppImage, an install in /usr/local); ../data/lugforth/lib (Haiku); then
\ $LUGFORTH_EXAMPLES/../lib and the data folders of Haiku. The folder of lugforth comes
\ from /proc/self/exe, else from the command, else from PATH for a bare name (Haiku and
\ macOS have no /proc).

also posix also internals definitions
create lib-buf 1024 allot   variable lib-buf#
2variable lib-wanted
create lib-exe 800 allot
z" getenv" 1 sysfunc lib-getenv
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
       close-file drop  lib-buf lib-exe r@ 1+ cmove  lib-exe r> 1+ exit
     then drop
     r> 1+ dup +to lp-p negate +to lp-p#
   repeat 0 0 ;
: lib-exe-dir ( -- a n )   \ the folder of the running lugforth, with its last /, or 0 0
   0 z" readlink" dlsym ?dup if >r z" /proc/self/exe" lib-exe 799 r> call3 sign-extend
   else -1 then
   dup 0> if lib-exe swap else drop 0 argv then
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
   s" /boot/system/data/lugforth/lib/" s" " lib-at? ;

also forth definitions previous   ( internals stays in the order )
: lib-path ( a n -- a2 n2 )   \ the file a n of lib/, from any folder
   lib-wanted 2!  lib-find if lib-buf lib-buf# @ exit then
   ." lib-path: no " lib-wanted 2@ type ."  in lib/ (LUGFORTH_LIB can name the folder)" cr
   -38 throw ;
: lib-needs ( "name" -- ) bl parse lib-path required ;
previous previous forth definitions

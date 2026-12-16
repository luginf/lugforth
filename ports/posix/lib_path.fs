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
\   lib-include ( a n -- )       the same for a name on the stack (from a file or a zip)
\ The folder lib/ is looked for, in this order: $LUGFORTH_LIB; beside lugforth (a
\ release); ../../lib from it (the source tree: out/posix/lugforth); ../share/lugforth/lib
\ (the AppImage, an install in /usr/local); ../data/lugforth/lib (Haiku); then
\ $LUGFORTH_EXAMPLES/../lib and the data folders of Haiku. The folder of lugforth comes
\ from /proc/self/exe, else from the command, else from PATH for a bare name (Haiku and
\ macOS have no /proc).
\ When no folder holds the file, a zip is read (flat names, entries stored, not deflated) and
\ the text of the entry is evaluated: the zip glued to the end of lugforth (lugforth-full:
\ tools/pack_lib.fs), else lugforth-lib.zip in the folder of lugforth.

also posix also internals definitions
create lib-buf 1024 allot   variable lib-buf#
2variable lib-wanted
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
   s" /boot/system/data/lugforth/lib/" s" " lib-at? ;

z" realpath" 2 sysfunc lib-realpath
create lib-abs 4200 allot
: lib-found ( -- a n )   \ the file lib-find opened, as an absolute path: a relative one would be read from the folder of the including file
   lib-buf c@ [char] / = if lib-buf lib-buf# @ exit then
   lib-buf lib-abs lib-realpath ?dup if z>s else lib-buf lib-buf# @ then ;

\ ---- inflate (RFC 1951, after puff.c by Mark Adler): a zip made by zip(1) is deflated
create iz-lenc 304 cells allot   create iz-distc 46 cells allot   create iz-hcl 35 cells allot
create iz-lens 320 cells allot   create iz-offs 16 cells allot
variable iz-in   variable iz-out   variable iz-bb   variable iz-bc   variable iz-len
variable iz-code   variable iz-first   variable iz-idx   variable iz-h   variable iz-ls
variable iz-n   variable iz-lc   variable iz-dc   variable iz-nl   variable iz-nd   variable iz-i
variable iz-nc
create iz-lbase 3 , 4 , 5 , 6 , 7 , 8 , 9 , 10 , 11 , 13 , 15 , 17 , 19 , 23 , 27 , 31 ,
   35 , 43 , 51 , 59 , 67 , 83 , 99 , 115 , 131 , 163 , 195 , 227 , 258 ,
create iz-lext 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 1 , 1 , 1 , 1 , 2 , 2 , 2 , 2 ,
   3 , 3 , 3 , 3 , 4 , 4 , 4 , 4 , 5 , 5 , 5 , 5 , 0 ,
create iz-dbase 1 , 2 , 3 , 4 , 5 , 7 , 9 , 13 , 17 , 25 , 33 , 49 , 65 , 97 , 129 , 193 ,
   257 , 385 , 513 , 769 , 1025 , 1537 , 2049 , 3073 , 4097 , 6145 , 8193 , 12289 , 16385 , 24577 ,
create iz-dext 0 , 0 , 0 , 0 , 1 , 1 , 2 , 2 , 3 , 3 , 4 , 4 , 5 , 5 , 6 , 6 ,
   7 , 7 , 8 , 8 , 9 , 9 , 10 , 10 , 11 , 11 , 12 , 12 , 13 , 13 ,
create iz-order 16 , 17 , 18 , 0 , 8 , 7 , 9 , 6 , 10 , 5 , 11 , 4 , 12 , 3 , 13 , 2 , 14 , 1 , 15 ,
: iz-bits ( n -- v )   \ n bits, the first one is the lowest
   >r begin iz-bc @ r@ < while
     iz-in @ c@ iz-bc @ lshift iz-bb @ or iz-bb !  1 iz-in +!  8 iz-bc +!
   repeat
   iz-bb @ 1 r@ lshift 1- and   iz-bb @ r@ rshift iz-bb !   iz-bc @ r> - iz-bc ! ;
: iz-decode ( h -- sym )   \ a table: 16 counts, then the symbols in code order
   0 iz-code !  0 iz-first !  0 iz-idx !
   16 1 do
     iz-code @ 1 iz-bits or iz-code !
     dup i cells + @
     iz-code @ over - iz-first @ < if
       drop iz-code @ iz-first @ - iz-idx @ + 16 + cells + @ unloop exit
     then
     dup iz-idx +!  iz-first +!
     iz-first @ 2* iz-first !  iz-code @ 2* iz-code !
   loop drop -1 ;
: iz-construct ( h lens n -- )   \ the table h of the n code lengths (cells) at lens
   iz-n !  iz-ls !  iz-h !
   16 0 do 0 iz-h @ i cells + ! loop
   iz-n @ 0 do 1 iz-h @ iz-ls @ i cells + @ cells + +! loop
   0 iz-offs 1 cells + !
   15 1 do iz-offs i cells + @  iz-h @ i cells + @ +  iz-offs i 1+ cells + ! loop
   iz-n @ 0 do
     iz-ls @ i cells + @ ?dup if
       cells iz-offs + dup @ >r 1 swap +! r> 16 + cells iz-h @ + i swap !
     then
   loop ;
: iz-codes ( -- )   \ the symbols of a block, with the tables iz-lc and iz-dc
   begin iz-lc @ iz-decode dup 0< -38 and throw dup 256 = 0= while
     dup 256 < if iz-out @ c! 1 iz-out +!
     else
       257 - cells dup iz-lbase + @ swap iz-lext + @ iz-bits +  dup iz-len !
       iz-dc @ iz-decode dup 0< -38 and throw
       cells dup iz-dbase + @ swap iz-dext + @ iz-bits +   ( len dist )
       iz-out @ swap - iz-out @ rot 0 do over i + c@ over i + c! loop 2drop
       iz-len @ iz-out +!
     then
   repeat drop ;
: iz-fill ( v a b -- ) swap ?do dup iz-lens i cells + ! loop drop ;
: iz-tables ( n m -- )   \ the lengths are in iz-lens: n for the symbols, then m for the distances
   iz-nd !  iz-nl !
   iz-lenc iz-lens iz-nl @ iz-construct
   iz-distc iz-lens iz-nl @ cells + iz-nd @ iz-construct
   iz-lenc iz-lc !  iz-distc iz-dc !  iz-codes ;
: iz-stored ( -- )
   0 iz-bb !  0 iz-bc !
   iz-in @ dup c@ over 1+ c@ 8 lshift or iz-len !
   4 + iz-out @ iz-len @ cmove
   iz-len @ iz-out +!  iz-len @ 4 + iz-in +! ;
: iz-fixed ( -- )
   8 0 144 iz-fill  9 144 256 iz-fill  7 256 280 iz-fill  8 280 288 iz-fill  5 288 318 iz-fill
   288 30 iz-tables ;
: iz-rep ( len rep -- ) 0 do dup iz-lens iz-i @ cells + ! 1 iz-i +! loop drop ;
: iz-dynamic ( -- )
   5 iz-bits 257 + iz-nl !  5 iz-bits 1+ iz-nd !  4 iz-bits 4 + iz-nc !
   0 0 19 iz-fill
   iz-nc @ 0 do 3 iz-bits iz-order i cells + @ cells iz-lens + ! loop
   iz-hcl iz-lens 19 iz-construct
   0 iz-i !
   begin iz-i @ iz-nl @ iz-nd @ + < while
     iz-hcl iz-decode dup 0< -38 and throw
     dup 16 < if iz-lens iz-i @ cells + ! 1 iz-i +!
     else
       dup 16 = if drop iz-lens iz-i @ 1- cells + @ 2 iz-bits 3 +
       else 17 = if 0 3 iz-bits 3 + else 0 7 iz-bits 11 + then then
       iz-rep
     then
   repeat
   iz-nl @ iz-nd @ iz-tables ;
: iz-run ( src dst -- )   \ inflates the deflate data at src to dst
   iz-out !  iz-in !  0 iz-bb !  0 iz-bc !
   begin 1 iz-bits  2 iz-bits dup 0= if drop iz-stored else 1 = if iz-fixed else iz-dynamic then then
   until ;

\ ---- a zip: glued to lugforth (lugforth-full) or lugforth-lib.zip beside it
variable zp-fid   variable zp-size   variable zp-k   variable zp-cd   variable zp-cd#
variable zp-meth   variable zp-clen   variable zp-off   variable zp-base   variable zp-ent   variable zp-len   variable zp-lh
create zp-tail 600 allot
: zp-u16 ( a -- n ) dup c@ swap 1+ c@ 8 lshift or ;
: zp-u32 ( a -- n ) dup zp-u16 swap 2 + zp-u16 16 lshift or ;
: zp-seek ( n -- ) s>d zp-fid @ reposition-file throw ;
: zp-read ( a n -- ) zp-fid @ read-file throw drop ;
: zp-eocd ( -- i )   \ where the end record sits in zp-tail, -1 when there is none
   zp-size @ 600 min zp-k !
   zp-size @ zp-k @ - zp-seek   zp-tail zp-k @ zp-read
   zp-k @ 22 - begin dup -1 > if zp-tail over + zp-u32 $06054b50 <> else 0 then while 1- repeat ;
: zp-load ( -- f )   \ reads the central directory of the open file; true when it is a zip
   zp-eocd dup 0< if drop 0 exit then
   zp-tail + dup 12 + zp-u32 zp-cd# !  dup 16 + zp-u32 zp-off !
   zp-tail - zp-size @ + zp-k @ - zp-cd# @ -   ( where the directory really is )
   dup 0< zp-cd# @ zp-size @ > or if drop 0 exit then
   dup zp-off @ - zp-base !   \ what is glued before the zip: nothing for a zip alone
   zp-seek  zp-cd# @ 1+ allocate throw zp-cd !  zp-cd @ zp-cd# @ zp-read -1 ;
: zp-open ( a n -- f )
   r/o open-file if drop 0 exit then  zp-fid !
   zp-fid @ file-size throw d>s zp-size !
   zp-load dup 0= if zp-fid @ close-file drop then ;
: zp-close ( -- ) zp-cd @ free drop  zp-fid @ close-file drop ;
: zp-name? ( e -- f )   \ the entry is lib-wanted, with or without a folder before it (lib/x.fs)
   dup 46 + over 28 + zp-u16 lib-wanted 2@ nip -   ( e name k: the extra characters )
   dup 0< if drop 2drop 0 exit then
   >r r@ + lib-wanted 2@ tuck compare 0=   ( e flag )
   if r> ?dup if swap 45 + + c@ [char] / = else drop -1 then else r> drop drop 0 then ;
: zp-find ( -- f )   \ the entry named lib-wanted: zp-ent holds it
   zp-cd @ begin dup zp-cd @ zp-cd# @ + < while
     dup zp-u32 $02014b50 <> if drop 0 exit then
     dup zp-name? if zp-ent ! -1 exit then
     dup 28 + zp-u16 over 30 + zp-u16 + over 32 + zp-u16 + + 46 +
   repeat drop 0 ;
: zp-data ( -- a n )   \ the text of the entry (stored or deflated), 0 0 for another method
   zp-ent @ dup 10 + zp-u16 zp-meth !
   dup 20 + zp-u32 zp-clen !  dup 24 + zp-u32 zp-len !
   zp-meth @ dup 0<> swap 8 <> and if drop 0 0 exit then
   42 + zp-u32 zp-base @ + dup zp-lh ! zp-seek
   zp-tail 30 zp-read
   zp-lh @ zp-tail 26 + zp-u16 + zp-tail 28 + zp-u16 + 30 + zp-seek
   zp-clen @ 1+ allocate throw dup zp-clen @ zp-read
   zp-meth @ if   ( deflated: the text goes to a new buffer, this one is freed )
     zp-len @ 1+ allocate throw  2dup iz-run  swap free drop
   then
   0 over zp-len @ + c!  zp-len @ ;   \ never freed: r| strings point into it
: zp-get ( a n -- a2 n2 )   \ the entry lib-wanted of the zip file a n, 0 0 when it is not there
   zp-open 0= if 0 0 exit then
   zp-find if zp-data else 0 0 then  zp-close ;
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

: lib-load ( -- )
   lib-find if lib-found required exit then
   lib-seen? if exit then
   lib-zip dup 0= if 2drop lib-missing then
   lib-seen+  ['] evaluate with-layers ;
create lib-order 17 cells allot
variable lib-current
create lib-name 80 allot
: lib-dot? ( a n -- f )   { a n }  0 n 0 ?do a i + c@ [char] . = if drop -1 then loop ;

also forth definitions previous   ( internals stays in the order )
: lib-path ( a n -- a2 n2 )   \ the file a n of lib/, from any folder
   lib-wanted 2!  lib-find if lib-found exit then  lib-missing ;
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

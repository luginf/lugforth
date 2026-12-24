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

\ Checks that lib-needs reads lib/ from a zip: lugforth-lib.zip beside a copy of lugforth,
\ a zip glued to it (lugforth-full), a zip made by zip(1) (deflated, with lib/ in the names),
\ and that a name found nowhere is said so. Also that tools/pack_lib.fs gives the same bytes
\ under gforth, and that lib/MANIFEST names every library of lib/ (but the tests).
\ Standard Forth with SYSTEM (lugforth, gforth), run from the root of the source tree:
\
\   lugforth -e include tools/lib_zip_test.fs -e lib-zip-test out/posix/lugforth bye
\   gforth tools/lib_zip_test.fs -e "lib-zip-test out/posix/lugforth bye"
\
\ It ends with "lib_zip_test: all ok", or lines that start with FAIL.

decimal
include ../ports/posix/tmp_path.fs
create zcmd 1500 allot   variable zcmd#
create zexe 300 allot    variable zexe#
create zres 8192 allot
create zmani 8192 allot  variable zmani#
create zlib 300 allot
variable zfail

: +c ( a n -- )   zcmd zcmd# @ + swap dup zcmd# +! cmove ;
: +exe ( -- )   zexe zexe# @ +c ;
: +t ( -- )   tmp" /tmp/lugforth-zip-test" +c ;
: run ( -- )   zcmd zcmd# @ system  0 zcmd# ! ;
: fail ( a n -- )   ." FAIL " type cr  1 zfail +! ;

: save ( a n fa fn -- )   w/o create-file throw >r  r@ write-file throw  r> close-file throw ;
: slurp ( fa fn buf max -- n )   \ up to max bytes of a file
   2>r  r/o open-file throw  dup 2r> rot read-file throw  swap close-file throw ;
: has? ( fa fn ka kn -- f )   \ is the key in the file?
   2>r  zres 8000 slurp  zres swap 2r> search nip nip ;
: exists? ( a n -- f )   file-status nip 0= ;

2variable zscript   2variable zwho
: try ( a n -- )   \ runs the copy of lugforth T/a n on the script, far from any lib/
   \ timeout is of GNU: macOS has none (MacPorts and Homebrew call theirs gtimeout)
   tmp" cd /tmp && T=; command -v timeout > /dev/null && T='timeout 30'; " +c
   s" env -u LUGFORTH_LIB -u LUGFORTH_EXAMPLES $T " +c  +t s" /" +c  +c
   s"  " +c  +t s" /" +c  zscript 2@ +c  s"  </dev/null > " +c  +t s" /out.txt 2>&1" +c  run ;
: check ( sa sn ka kn -- )   \ the copy ran: its output has the key
   2>r  2dup zwho 2!  try
   tmp" /tmp/lugforth-zip-test/out.txt" 2r> has? if ." ok " zwho 2@ type cr else zwho 2@ fail then ;

: setup ( -- )
   s" rm -rf " +c +t run
   s" mkdir -p " +c +t s" /a " +c +t s" /b " +c +t s" /c" +c run
   s\" lib-needs httpd.fs\nlib-needs httpd.fs\n[defined] httpd [if] .( zip-ok ) [then] cr\n"
      tmp" /tmp/lugforth-zip-test/t.fs" save
   s\" lib-needs nothere.fs\nbye\n" tmp" /tmp/lugforth-zip-test/n.fs" save
   \ a: lugforth-lib.zip beside lugforth, packed by the lugforth under test
   s" cp " +c +exe s"  " +c +t s" /a/lugforth" +c run
   +exe s"  -e include tools/pack_lib.fs -e pack-lib " +c +t s" /a/lugforth-lib.zip bye </dev/null > " +c
      +t s" /pack.txt 2>&1" +c run
   \ b: the zip glued to a copy (cp keeps the executable bit)
   s" cp " +c +exe s"  " +c +t s" /b/lugforth-full" +c run
   +exe s"  -e include tools/pack_lib.fs -e pack-append " +c +t s" /b/lugforth-full bye </dev/null >> " +c
      +t s" /pack.txt 2>&1" +c run
   \ c: a zip made by zip(1), when there is one
   s" command -v zip > /dev/null && cp " +c +exe s"  " +c +t s" /c/lugforth && zip -q -r " +c
      +t s" /c/lugforth-lib.zip lib && echo yes > " +c +t s" /c.have" +c run
   \ the same bytes under gforth, when there is one
   s" command -v gforth > /dev/null && gforth tools/pack_lib.fs -e " +c
      s\" \"pack-lib " +c +t s\" /g.zip bye\" > /dev/null 2>&1" +c run ;
: manifest-key? ( a n -- f )   \ the name is a line of lib/MANIFEST
   dup >r  zlib 100 + 1+ swap cmove  10 zlib 100 + c!  10 zlib 100 + r@ 1+ + c!
   zmani zmani# @ zlib 100 + r> 2 + search nip nip ;
: tests? ( a n -- f )   dup 9 < if 2drop 0 exit then  + 9 -  9 s" _tests.fs" compare 0= ;
: listed ( a n -- )
   2dup tests? if 2drop exit then
   2dup manifest-key? if 2drop else ." FAIL " type ."  is not in lib/MANIFEST" cr 1 zfail +! then ;
: manifest-check ( -- )
   s" ls lib/*.fs > " +c +t s" /libs.txt" +c run
   10 zmani c!
   s" lib/MANIFEST" r/o open-file throw >r
   zmani 1+ 7000 r@ read-file throw 1+ zmani# !  r> close-file throw
   tmp" /tmp/lugforth-zip-test/libs.txt" r/o open-file throw >r
   begin zlib 90 r@ read-line throw while  zlib swap 4 /string listed  repeat drop
   r> close-file throw
   zfail @ 0= if ." ok MANIFEST" cr then ;

: lib-zip-test ( "lugforth" -- )
   parse-name dup zexe# !  zexe swap cmove
   0 zfail !
   setup
   s" t.fs" zscript 2!
   s" a/lugforth" s" zip-ok" check
   s" b/lugforth-full" s" zip-ok" check
   tmp" /tmp/lugforth-zip-test/c.have" exists? if s" c/lugforth" s" zip-ok" check
   else ." skipped: no zip(1)" cr then
   tmp" /tmp/lugforth-zip-test/g.zip" exists? if
      s" cmp -s " +c +t s" /g.zip " +c +t s" /a/lugforth-lib.zip && echo same > " +c +t s" /g.same" +c run
      tmp" /tmp/lugforth-zip-test/g.same" exists? if ." ok same bytes under gforth" cr
      else s" gforth and the lugforth under test make different zips" fail then
   else ." skipped: no gforth" cr then
   s" n.fs" zscript 2!
   s" a/lugforth" s" lib: no nothere.fs" check
   manifest-check
   s" rm -rf " +c +t run
   zfail @ if ." lib_zip_test: FAILED" else ." lib_zip_test: all ok" then cr ;

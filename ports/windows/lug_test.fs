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

\ Run by ninja windows-mingw under wine, from the root of the source tree: name.lug containers
\ (common/vfs.fs, common/lug.fs) with / and \. The container is made in out/windows-mingw/.
\ A failure ends the run with an error, so that ninja stops.
also internals
variable lt-fail
: lt-say ( f a n -- )   rot if ." PASS " else ." FAIL " 1 lt-fail +! then type cr ;
: lt-c ( -- a n )   s" out/windows-mingw/lug-test.lug" ;
lt-c delete-file drop
: lt-put ( d dn e en -- )   lt-c lug-put ;
s" : lt-a 11 ;" s" lib.fs" lt-put
s" include y.fs include ../lib.fs : lt-b 22 ;" s" sub/x.fs" lt-put
s" : lt-d 44 ;" s" sub/y.fs" lt-put
s" include sub\x.fs" s" main.fs" lt-put
include ../../out/windows-mingw/lug-test.lug/main.fs
lt-a 11 = lt-b 22 = and lt-d 44 = and s" include inside a container: neighbours, folders, .. and \" lt-say

create lt-buf 200 allot
: lt-note ( -- a n )   s" out\windows-mingw\lug-test.lug\dir\note.txt" ;
: lt-moved ( -- a n )   s" out\windows-mingw\lug-test.lug\dir\moved.txt" ;
: lt-write ( -- )
   lt-note w/o create-file throw >r
   s" first line" r@ write-line throw  r> close-file throw ;
: lt-read ( a n -- f )
   r/o open-file throw >r
   lt-buf 100 r@ read-line throw drop  lt-buf swap s" first line" str=  r> close-file throw ;
lt-write
lt-note lt-read s" create-file, write-line, read-line with \ paths" lt-say
s" out/windows-mingw/lug-test.lug/dir/note.txt" lt-read s" the entry is named with /" lt-say
lt-note lt-moved rename-file 0= s" rename-file with two \ paths" lt-say
lt-moved lt-read s" the new name holds the text" lt-say
lt-note file-status nip 0<> s" the old name is gone" lt-say
lt-moved delete-file 0= s" delete-file" lt-say
s" out/windows-mingw/lug-test.lug/nope.fs" file-status nip 0<> s" a missing entry" lt-say

lt-c delete-file drop
lt-fail @ [IF] 1 terminate [THEN]
bye

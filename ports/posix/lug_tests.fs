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

\ Project containers (common/vfs.fs, common/lug.fs): lug-put writes files into a .lug (a zip), then
\ a copy of lugforth runs it: lugforth name.lug includes name.lug/main.fs, which includes its
\ neighbours by their short names, in folders too. Run from the root of the source tree:
\
\   lugforth ports/posix/lug_tests.fs
\
\ It ends with "lug_tests: all ok", or lines that start with FAIL.

include tmp_path.fs
also internals also posix
create lt-cmd 600 allot   variable lt-cmd#
variable lt-fail
: lt+ ( a n -- )   lt-cmd lt-cmd# @ + swap dup lt-cmd# +! cmove ;
: lt-run ( -- )   lt-cmd lt-cmd# @ system  0 lt-cmd# ! ;
: lt-put ( d dn e en -- )   tmp" /tmp/lugforth-lug-test.lug" lug-put ;
: lt-out ( -- a n )   \ the output of the container run by a copy of lugforth
   tmp" rm -f /tmp/lugforth-lug-test.out; " lt+
   \ macOS has no timeout(1) (coreutils gives gtimeout): run without it there
   s" T=$(command -v timeout || command -v gtimeout); ${T:+$T -s KILL 20} " lt+  0 argv lt+
   tmp"  /tmp/lugforth-lug-test.lug </dev/null > /tmp/lugforth-lug-test.out 2>&1" lt+ lt-run
   tmp" /tmp/lugforth-lug-test.out" r/o open-file throw >r
   here 4000 r@ read-file throw  r> close-file throw  here swap ;
: lt-has? ( a n key kn -- f )   search nip nip ;
: lt-check ( key kn what wn -- )
   2>r  lt-out 2swap lt-has? if ." ok " 2r> type cr else 2r> ." FAIL " type cr 1 lt-fail +! then ;

tmp" rm -f /tmp/lugforth-lug-test.lug" lt+ lt-run
s" : lt-a 11 . ;" s" lib.fs" lt-put
s" : lt-b 22 . ; include y.fs" s" sub/x.fs" lt-put
s" : lt-c 33 . ;" s" sub/y.fs" lt-put
s" include lib.fs include sub/x.fs .( start ) lt-a lt-b lt-c cr" s" main.fs" lt-put
s" start 11 22 33" s" runs main.fs, its neighbours and the folder" lt-check
s" : lt-a 44 . ;" s" lib.fs" lt-put
s" start 44 22 33" s" an entry written again replaces the old one" lt-check
\ the file words, in this very lugforth, on a path inside the container
create lt-buf 300 allot   variable lt-h
: lt-say ( f what wn -- )   rot if ." ok " type cr else ." FAIL " type cr 1 lt-fail +! then ;
: lt-f ( -- ) tmp" /tmp/lugforth-lug-test.lug/dir/note.txt" ;
: lt-write ( -- )
   lt-f w/o create-file throw >r
   s" first line" r@ write-line throw  s" second line" r@ write-line throw
   r> close-file throw ;
: lt-read-back ( -- f )
   lt-f r/o open-file throw >r
   lt-buf 100 r@ read-line throw drop  lt-buf swap s" first line" compare 0=
   lt-buf 100 r@ read-line throw drop  lt-buf swap s" second line" compare 0= and
   lt-buf 100 r@ read-line throw nip 0= and
   r> close-file throw ;
lt-write
lt-read-back s" create-file, write-line, then open-file and read-line" lt-say
lt-f r/o open-file throw dup file-size throw d>s 23 = swap close-file throw s" file-size of a file in the container" lt-say
lt-f r/w open-file throw dup 6 0 rot reposition-file throw  s" LINE!" 2 pick write-file throw  close-file throw
lt-f r/o open-file throw dup lt-buf 11 rot read-file throw drop  close-file throw  lt-buf 11 s" first LINE!" compare 0= s" overwriting in the middle, after reposition-file" lt-say
lt-f file-status nip 0= s" file-status of an entry" lt-say
tmp" /tmp/lugforth-lug-test.lug/dir/none.txt" file-status nip 0<> s" file-status of a missing entry" lt-say
lt-f tmp" /tmp/lugforth-lug-test.lug/dir/moved.txt" rename-file 0= s" rename-file inside the container" lt-say
lt-f file-status nip 0<> s" the old name is gone" lt-say
tmp" /tmp/lugforth-lug-test.lug/dir/moved.txt" file-status nip 0= s" the new name is there" lt-say
tmp" /tmp/lugforth-lug-test.lug/dir/moved.txt" delete-file 0= s" delete-file" lt-say
tmp" /tmp/lugforth-lug-test.lug/dir/moved.txt" file-status nip 0<> s" a deleted entry is gone" lt-say
\ a long file (the buffer grows), then a copy to and from the disk
: lt-long ( -- )   \ the handle waits in a variable: r@ in a do loop is the index
   tmp" /tmp/lugforth-lug-test.lug/long.txt" w/o create-file throw lt-h !
   100 0 do s" 0123456789012345678901234567890123456789" lt-h @ write-file throw loop  lt-h @ close-file throw ;
lt-long
tmp" /tmp/lugforth-lug-test.lug/long.txt" r/o open-file throw dup file-size throw d>s 4000 = swap close-file throw s" a file of 4000 bytes grown by writes" lt-say
tmp" /tmp/lugforth-lug-test.lug/long.txt" tmp" /tmp/lugforth-lug-test.disk" rename-file 0= s" rename-file from the container to the disk" lt-say
tmp" /tmp/lugforth-lug-test.disk" r/o open-file throw dup file-size throw d>s 4000 = swap close-file throw s" the copy on the disk has 4000 bytes" lt-say
tmp" /tmp/lugforth-lug-test.lug/long.txt" file-status nip 0<> s" it left the container" lt-say
\ folders: open-dir and read-dir (what ls, the file manager and the editors use)
create lt-names 600 allot   variable lt-names#
: lt-list ( a n -- ior )   \ the names of the folder, each followed by a space, in lt-names
   0 lt-names# !  open-dir ?dup if nip exit then
   begin dup read-dir dup while
      lt-names lt-names# @ + swap dup >r cmove  r> lt-names# +!  32 lt-names lt-names# @ + c!  1 lt-names# +!
   repeat 2drop close-dir ;
: lt-in? ( a n -- f )   lt-names lt-names# @ 2swap search nip nip ;
tmp" /tmp/lugforth-lug-test.lug" lt-list 0=  s" lib.fs " lt-in? and  s" sub " lt-in? and  s" main.fs " lt-in? and  s" x.fs" lt-in? 0= and
s" the root of the container lists its files and folders, one level" lt-say
tmp" /tmp/lugforth-lug-test.lug/sub" lt-list 0=  s" x.fs " lt-in? and  s" y.fs " lt-in? and  s" lib.fs" lt-in? 0= and
s" a folder lists what is in it" lt-say
tmp" /tmp/lugforth-lug-test.lug/nope" lt-list 0<> s" a folder that is not there cannot be opened" lt-say
tmp" /tmp/lugforth-lug-test.lug/lib.fs" lt-list 0<> s" a file is not a folder" lt-say
\ cd into the container: relative names, mkdir, cd .. back out
create lt-home 300 allot   variable lt-home#
vfs-here dup lt-home# !  lt-home swap cmove
tmp" cd /tmp/lugforth-lug-test.lug/sub" evaluate
vfs-cwd vfs-cwd# @ tmp" /tmp/lugforth-lug-test.lug/sub" compare 0= s" cd into a folder of the container" lt-say
s" x.fs" file-status nip 0= s" a relative name is looked for in the current folder of the container" lt-say
s" newfile.txt" w/o create-file throw dup s" hi" rot write-file throw close-file throw
tmp" /tmp/lugforth-lug-test.lug/sub/newfile.txt" file-status nip 0= s" a file made with a relative name is in the container" lt-say
s" deeper" vfs-mkdir   \ (the word mkdir: the vocabulary posix, first here, has the system call of that name)
s" ." lt-list 0=  s" deeper " lt-in? and  s" newfile.txt " lt-in? and  s" x.fs " lt-in? and s" ls of . lists the current folder of the container" lt-say
s" cd deeper" evaluate  s" cd .." evaluate  s" cd .." evaluate  s" cd .." evaluate
vfs-cwd# @ 0= s" cd .. out of the container root leaves it" lt-say
tmp" /tmp/lugforth-lug-test.lug/sub/newfile.txt" delete-file drop
tmp" /tmp/lugforth-lug-test.lug/sub/deeper/" delete-file drop
lt-home lt-home# @ vfs-sys-chdir
\ no dead space: a file seen by a reader that goes through the entries one after the other (a file manager) must show each entry once
create lt-raw 20000 allot
: lt-locals ( -- n )   \ the local headers (PK 3 4) in the container file
   tmp" /tmp/lugforth-lug-test.lug" r/o open-file throw >r
   lt-raw 20000 r@ read-file throw  r> close-file throw
   0 swap 0 ?do lt-raw i + dup c@ $50 = over 1+ c@ $4b = and over 2 + c@ 3 = and swap 3 + c@ 4 = and if 1+ then loop ;
lt-locals 4 = s" every entry is in the file once (4 files: lib.fs, main.fs, sub/x.fs, sub/y.fs, no dead space)" lt-say
tmp" rm -f /tmp/lugforth-lug-test.disk" lt+ lt-run
tmp" unzip -tq /tmp/lugforth-lug-test.lug > /tmp/lugforth-lug-test.chk 2>&1; grep -q 'No errors' /tmp/lugforth-lug-test.chk || echo FAIL unzip finds errors" lt+ lt-run
\ a binary with its container: mon_jeu beside mon_jeu.lug runs it (ports/posix/autoboot.fs)
: lt-sh ( a n -- )   lt+ lt-run ;
tmp" rm -rf /tmp/lugforth-own-test; mkdir -p /tmp/lugforth-own-test/away" lt-sh
s" cp " lt+  0 argv lt+  tmp"  /tmp/lugforth-own-test/mygame" lt+ lt-run
s" cp " lt+  0 argv lt+  tmp"  /tmp/lugforth-own-test/lugforth" lt+ lt-run
s" .( game) argc . 1 argv 10 - + 10 type space argc 2 > [IF] 2 argv type [THEN] cr bye" s" main.fs" tmp" /tmp/lugforth-own-test/mygame.lug" lug-put
s" .( own) cr bye" s" main.fs" tmp" /tmp/lugforth-own-test/lugforth.lug" lug-put
: lt-file { fh }   fh write-file throw  fh close-file throw ;
s" .( other) cr bye" tmp" /tmp/lugforth-own-test/away/p.fs" w/o create-file throw lt-file
: lt-own ( line ln key kn what wn -- )   \ what the command line, run in the folder away, prints
   2>r 2>r
   tmp" cd /tmp/lugforth-own-test/away && { " lt+ lt+
   tmp"  ; } </dev/null >../out 2>&1" lt-sh
   tmp" /tmp/lugforth-own-test/out" r/o open-file throw >r
   here 4000 r@ read-file throw  r> close-file throw  here swap
   2r> lt-has?  2r> lt-say ;
s" ../mygame" s" game2 mygame.lug" s" a renamed binary runs the container of its name" lt-own
s" ../mygame abc" s" game3 mygame.lug abc" s" its arguments follow the container" lt-own
s" PATH=..:$PATH mygame" s" game2 mygame.lug" s" also when found by PATH" lt-own
s" ../mygame --no-lug p.fs" s" other" s" --no-lug: a plain lugforth" lt-own
s" ../mygame -e '.( said) cr bye'" s" said" s" -e: a plain lugforth" lt-own
s" ../lugforth" s" own" s" lugforth alone runs lugforth.lug beside it" lt-own
s" ../lugforth p.fs" s" other" s" lugforth with a file runs the file" lt-own
s" 55 constant lt-own-lib" s" lib/zz_own.fs" tmp" /tmp/lugforth-own-test/mygame.lug" lug-put
s" lib-needs zz_own .( lib) lt-own-lib . cr bye" s" main.fs" tmp" /tmp/lugforth-own-test/mygame.lug" lug-put
s" ../mygame" s" lib55" s" lib/ inside the container of the program" lt-own
s" cd .. && ./lugforth mygame.lug" s" lib55" s" also with the container given by a relative name" lt-own
tmp" rm -rf /tmp/lugforth-own-test" lt-sh
\ lug-turnkey (lib/turnkey.fs): a small project packed with the program of the test, its sources
\ removed, then run from another folder
tmp" rm -rf /tmp/lugforth-tk-test; mkdir -p /tmp/lugforth-tk-test/src/game /tmp/lugforth-tk-test/src/shared /tmp/lugforth-tk-test/run" lt-sh
: lt-src ( text tn name nn -- )   w/o create-file throw lt-file ;
s" : lt-hi .( shared ) ;" tmp" /tmp/lugforth-tk-test/src/shared/hi.fs" lt-src
r| include ../shared/hi.fs lt-hi s" level.txt" r/o open-file throw pad 9 rot read-file throw pad swap type cr bye| tmp" /tmp/lugforth-tk-test/src/game/game.fs" lt-src
s" level-one" tmp" /tmp/lugforth-tk-test/src/game/level.txt" lt-src
s" L=" lt+  0 argv lt+  s" ; case $L in /*) ;; *) L=$PWD/$L ;; esac; " lt+
tmp" cd /tmp/lugforth-tk-test/src/game && $L -e lug-turnkey game.fs ../../run/mygame --bin </dev/null >/dev/null 2>&1; rm -rf /tmp/lugforth-tk-test/src" lt-sh
: lt-tk ( -- a n )   \ what the packed program prints
   tmp" cd /tmp/lugforth-tk-test && run/mygame </dev/null >out 2>&1" lt-sh
   tmp" /tmp/lugforth-tk-test/out" r/o open-file throw >r
   here 4000 r@ read-file throw  r> close-file throw  here swap ;
lt-tk s" shared level-one" lt-has? s" lug-turnkey packs the includes and the data files" lt-say
tmp" rm -rf /tmp/lugforth-tk-test" lt-sh
\ a program named main.fs that includes app.fs, run from the folder above, its data named from there
tmp" mkdir -p /tmp/lugforth-tk-test/src/code /tmp/lugforth-tk-test/src/data /tmp/lugforth-tk-test/run" lt-sh
r| include app.fs lt-app s" data/level.txt" r/o open-file throw pad 9 rot read-file throw pad swap type cr bye| tmp" /tmp/lugforth-tk-test/src/code/main.fs" lt-src
s" : lt-app .( app ) ;" tmp" /tmp/lugforth-tk-test/src/code/app.fs" lt-src
s" level-two" tmp" /tmp/lugforth-tk-test/src/data/level.txt" lt-src
s" L=" lt+  0 argv lt+  s" ; case $L in /*) ;; *) L=$PWD/$L ;; esac; " lt+
tmp" cd /tmp/lugforth-tk-test/src && $L -e lug-turnkey code/main.fs ../run/mygame --bin -e bye </dev/null >/dev/null 2>&1; rm -rf /tmp/lugforth-tk-test/src" lt-sh
lt-tk s" app level-two" lt-has? s" lug-turnkey: main.fs and app.fs, data named from the current folder" lt-say
tmp" rm -rf /tmp/lugforth-tk-test" lt-sh
\ --icon: a PNG from another folder becomes icon.png, and stays where the program names it
tmp" mkdir -p /tmp/lugforth-tk-test/src /tmp/lugforth-tk-test/run; printf '\211PNG-test' > /tmp/lugforth-tk-test/src/logo.png" lt-sh
r| s" logo.png" r/o open-file throw pad 8 rot read-file throw pad 1+ swap 1- type cr bye| tmp" /tmp/lugforth-tk-test/src/game.fs" lt-src
s" L=" lt+  0 argv lt+  s" ; case $L in /*) ;; *) L=$PWD/$L ;; esac; " lt+
tmp" cd /tmp/lugforth-tk-test/src && $L -e lug-turnkey game.fs ../run/mygame --icon logo.png --bin -e bye </dev/null >/dev/null 2>&1; rm -rf /tmp/lugforth-tk-test/src" lt-sh
lt-tk s" PNG-tes" lt-has? s" lug-turnkey --icon: the program still has its picture" lt-say
tmp" unzip -l /tmp/lugforth-tk-test/run/mygame.lug | grep -q ' icon.png$' && echo there > /tmp/lugforth-tk-test/out" lt-sh
tmp" /tmp/lugforth-tk-test/out" r/o open-file throw dup pad 5 rot read-file throw swap close-file throw pad swap s" there" compare 0= s" lug-turnkey --icon: icon.png is at the root" lt-say
tmp" rm -rf /tmp/lugforth-tk-test" lt-sh
lt-fail @ 0= [IF] .( lug_tests: all ok) cr [THEN]
tmp" rm -f /tmp/lugforth-lug-test.lug /tmp/lugforth-lug-test.out /tmp/lugforth-lug-test.chk" lt+ lt-run
bye

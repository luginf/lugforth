\ Copyright 2027 Luginfo10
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

\ The tests of pkg.fs, with git repositories made in a temporary folder (no network):
\   lugforth lib/pkg_tests.fs          run by ninja posix
\ Each line after ok: is a shell command that must go well. $L is this lugforth, $T the folder,
\ p runs lugforth --pkg -y, n the same without -y and "n" as the answer, g is git with a name.

also internals
variable pt-bad   variable pt-n
create pt-buf 6000 allot   variable pt-#
: pt+ ( a n -- )   >r pt-buf pt-# @ + r@ cmove r> pt-# +! ;
: pt-run ( a n -- f )
   0 pt-# !  s" T=${TMPDIR:-/tmp}/lugforth-pkg-test; export LUGFORTH_PKG=$T/home LUGFORTH_NO_BANNER=1; L='" pt+
   lib-exe-dir 2drop lib-self 2@ pt+
   s" '; p() { $L --pkg -y $* </dev/null; }; n() { echo n | $L --pkg $*; }; " pt+
   s" g() { git -c user.name=t -c user.email=t@t -c commit.gpgsign=false $*; }; " pt+
   s" list() { printf 'Package: %s\nVersion: %s\nRepo: %s\nCommit: %s\nDescription: a test\n\n' $*; }; " pt+
   s" publish() { cd $T/list && g add packages && g commit -q -m x; }; " pt+
   pt+  0 pt-buf pt-# @ + c!  pt-buf lib-system $ffffffff and 0= ;
: ok: ( "command" -- )
   nl parse 1 pt-n +!  2dup pt-run if 2drop else 1 pt-bad +! ." FAILED: " type cr then ;

ok: rm -rf $T; mkdir -p $T/hello $T/list
ok: cd $T/hello && g init -q && echo ': hello ." hello one " argc . ;  [defined] quiet [if] [else] hello bye [then]' > hello.fs && g add . && g commit -q -m x && git rev-parse HEAD > ../c1
ok: cd $T/hello && sed -i.old s/one/two/ hello.fs && rm hello.fs.old && g commit -q -a -m x && git rev-parse HEAD > ../c2
ok: cd $T/list && g init -q && list hello 1.0 $T/hello $(cat $T/c1) > packages && publish

\ the sources
ok: p sources | grep -q 'no source'
ok: ! n add-source me $T/list && ! grep -q . $T/home/sources
ok: p add-source me $T/list && p sources | grep -q "^me $T/list"
ok: ! p add-source me $T/list
ok: ! p add-source two $T/hello && ! test -d $T/home/sources.d/two
ok: ! p add-source ../x $T/list
ok: ! p add-source x ext::sh && ! p add-source x --upload-pack=x && ! p add-source x git://h/x
ok: p list | grep -q '^hello 1.0  *- a test'

\ install: nothing without a yes, then the commit of the list and not the last one
ok: ! n install hello && ! test -d $T/home/packages/hello
ok: p install hello && p installed | grep -q "^hello 1.0 from me at $(cat $T/c1)"
ok: ! p install hello
ok: p list | grep -q '^hello 1.0 .installed.'
ok: p run hello a b | grep -q 'hello one 4'
ok: cd / && $L -e ': quiet ;' -e lib-needs hello -e hello bye </dev/null | grep -q 'hello one'
ok: cd / && $L -e ': quiet ;' -e 's" hello.fs" lib-path type bye' </dev/null | grep -q "$T/home/packages/hello/hello.fs"

\ the list moves: nothing installed does, until upgrade; then back
ok: list hello 2.0 $T/hello $(cat $T/c2) > $T/list/packages && publish && p refresh && p run hello | grep -q one
ok: p list | grep -q 'another version'
ok: ! n upgrade hello ; p run hello | grep -q one
ok: p upgrade && p run hello | grep -q two && p installed | grep -q '^hello 2.0'
ok: p upgrade hello | grep -q 'up to date'
ok: p rollback hello && p run hello | grep -q one
ok: p rollback hello && p run hello | grep -q two

\ files changed by hand are kept
ok: echo mine > $T/home/packages/hello/score && ! p remove hello && test -f $T/home/packages/hello/score
ok: rm $T/home/packages/hello/score && p remove hello && ! test -d $T/home/packages/hello && p installed | grep -q 'no package'
ok: ! p remove hello && ! p rollback hello && ! p upgrade hello

\ lists that are wrong, or bad: nothing is installed, nothing is run
ok: list hello 1 $T/hello 0123456789012345678901234567890123456789 > $T/list/packages && publish && p refresh && ! p install hello && ! ls $T/home/packages | grep -q .
ok: list hello 1 $T/hello main > $T/list/packages && publish && p refresh && p list | grep -q 'skipped' && ! p install hello
ok: list '../../x' 1 $T/hello $(cat $T/c1) > $T/list/packages && publish && p refresh && p list | grep -q 'skipped'
ok: list "x;touch\$IFS$T/owned" 1 $T/hello $(cat $T/c1) > $T/list/packages && publish && p refresh && p list | grep -q 'skipped' && ! test -e $T/owned
ok: list hello 1 "$T/hello';touch\$IFS$T/owned;'" $(cat $T/c1) > $T/list/packages && publish && p refresh && ! p install hello && ! test -e $T/owned
ok: list other 1 $T/hello $(cat $T/c1) > $T/list/packages && publish && p refresh && ! p install other && ! ls $T/home/packages | grep -q .
ok: { list hello 1 $T/hello $(cat $T/c1); printf 'Package: z\nVersion: 1\nRepo: /z\nCommit: %s\nDescription: a\033[2Jb\n' $(cat $T/c1); } > $T/list/packages && publish && p refresh && p list | grep -q 'a?.2Jb'

\ a package cannot take the place of a library of lugforth
ok: mkdir -p $T/home/packages/httpd && echo '.( taken)' > $T/home/packages/httpd/httpd.fs && ! $L -e lib-needs httpd -e bye </dev/null | grep -q taken && rm -r $T/home/packages/httpd

\ two sources with the same package: the source must be said
ok: p add-source you $T/list && ! p install hello && p install you/hello && p installed | grep -q 'from you'
ok: p remove-source you && p run hello | grep -q one && ! p sources | grep -q you
ok: rm -rf $T

pt-bad @ [if] .( pkg_tests: ) pt-bad @ . .( FAILED of ) pt-n @ . cr 1 posix sysexit [then]
.( pkg_tests: all ok, ) pt-n @ . cr
bye

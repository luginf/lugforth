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

\ The tests of help.fs: lugforth lib/help_tests.fs, from the root of the sources (run by ninja posix).
\ A line after ok: is a shell command that must go well; $L is this lugforth, h NAME runs help NAME.
also internals
variable ht-bad   variable ht-n   create ht-buf 2000 allot   variable ht-#
: ht+ ( a n -- )   >r ht-buf ht-# @ + r@ cmove r> ht-# +! ;
: ht-run ( a n -- f )
   0 ht-# !  s" T=${TMPDIR:-/tmp}/lugforth-help-test; L='" ht+  lib-exe-dir 2drop lib-self 2@ ht+
   s" '; export LC_ALL=C; h() { ${H:-$L} -e help $* -e bye </dev/null; }; " ht+
   ht+  0 ht-buf ht-# @ + c!  ht-buf lib-system $ffffffff and 0= ;
: ok: ( "command" -- )   nl parse 1 ht-n +!  2dup ht-run if 2drop else 1 ht-bad +! ." FAILED: " type cr then ;

ok: h | grep -q 'help topics'
ok: h dup | grep -qi 'copies the top cell'
ok: h DUP | grep -q 'help The stack'
ok: h '"@"' | grep -q 'does not have'
ok: h @ | grep -q 'Reads the cell at a'
ok: h '\' | grep -q 'up to the end of the line'
ok: h gfx | grep -q 'Lazy loaded'
ok: h The stack | grep -q '<3> 1 2 2'
ok: h the STACK | grep -q '<3> 1 2 2'
ok: ! h The stack | grep -q 'Arithmetic and comparisons'
ok: h loops | grep -q 'Several sections'
ok: h topics | grep -q 'help 4. Decisions'
ok: h zorglub | grep -q 'does not have zorglub'
ok: $L -e help-fr -e help dup -e bye </dev/null | grep -q 'Copie la cellule du sommet'
ok: $L -e help-fr -e help dup -e help-en -e help dup -e bye </dev/null | grep -q 'Copies the top cell'
ok: LC_ALL=fr_FR.UTF-8 $L -e help-en -e help dup -e bye </dev/null | grep -q 'Read more'
ok: $L -e help-fr -e help zorglub -e bye </dev/null | grep -q "n'a pas zorglub"
\ colors on a terminal (script(1) makes one), none in a pipe
ok: ! h dup | grep -q "$(printf '\033')"
ok: command -v script >/dev/null || exit 0; TERM=xterm script -qec "$L -e help dup -e bye" /dev/null </dev/null | grep -q "$(printf '\033')\[1;31mdup"
ok: command -v script >/dev/null || exit 0; ! NO_COLOR=1 TERM=xterm script -qec "$L -e help dup -e bye" /dev/null </dev/null | grep -q "$(printf '\033')\[1;31m"
\ every standard word has a line that says something
ok: ! grep -qE '[|] ANS[.]( Primitive defined in C[.])? [|]' docs/en/12_WORDS.md
\ in French, and where the manual is looked for
ok: LC_ALL=fr_FR.UTF-8 $L -e help topics -e bye </dev/null | grep -q 'Démarrage rapide'
ok: rm -rf $T; mkdir -p $T/bin $T/share/doc/lugforth $T/share/lugforth/lib $T/one/docs && cp $L $T/bin/lugforth && cp $L $T/one/lugforth && cp lib/help.fs $T/share/lugforth/lib && mkdir $T/one/lib && cp lib/help.fs $T/one/lib
ok: cd / && test -e /usr/share/doc/lugforth -o -e /usr/local/share/doc/lugforth || H=$T/bin/lugforth h dup | grep -q 'MANUAL.md is not found'
ok: cp docs/en/MANUAL.md $T/share/doc/lugforth && cd / && H=$T/bin/lugforth h dup | grep -q 'top cell'
ok: cp docs/en/MANUAL.md $T/one/docs && cd $T/one && zip -q lugforth.lug docs/MANUAL.md && rm -r docs && cd / && H=$T/one/lugforth h dup | grep -q 'top cell'
ok: rm $T/one/lugforth.lug && cp docs/en/MANUAL.md $T/one && cd / && H=$T/one/lugforth h dup | grep -q 'top cell'
ok: rm -rf $T

ht-bad @ [if] .( help_tests: ) ht-bad @ . .( FAILED of ) ht-n @ . cr 1 posix sysexit [then]
.( help_tests: all ok, ) ht-n @ . cr
bye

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

( Packages: programs and libraries of other people, fetched with git )
\   lib-needs pkg                                the words, at the prompt
\   lugforth --pkg install name                  the same from a shell (pkg-main, below)
\ A source is a git repository that holds a file named "packages": a list, read as data and never
\ run. Each entry names the git repository of a package and the whole commit (40 digits) to take;
\ git checks that the files are those of that commit. A package NAME has a file NAME.fs at its
\ root: a library for lib-needs NAME, or a program for lugforth --pkg run NAME.
\ Nothing moves by itself: pkg-refresh reads the lists again, pkg-upgrade changes what is installed.
\ Where: $LUGFORTH_PKG, else $XDG_DATA_HOME/lugforth, else ~/.local/share/lugforth, in
\   sources         a line for each source: name address       sources.d/NAME/   its clone
\   installed       a line for each package:                   packages/NAME/    its clone
\                   name version commit commit-before (or -) source
\ Needs git and a shell: Linux, macOS, Haiku, Termux. lib-pkg-root is in ports/posix/lib_path.fs.

also posix also internals definitions

0 value pkg-yes      ( -1: yes to every question )
0 value pk-failed    ( a word failed: the status of the command )
-4444 constant pk-stop
: pk-fail ( a n -- )   ." pkg: " type cr pk-stop throw ;
: pk-do ( xt -- )   \ xt ( -- ). A failure was said already: no more noise at the prompt
   catch dup pk-stop = if drop -1 to pk-failed else throw then ;

\ ---- text
: pk-keep ( a n -- a2 n )   \ a copy that stays
   dup 1+ allocate throw {: a n b :}  a b n cmove  b n ;
: pk-same? ( a n b m -- f )   compare 0= ;
: pk-to {: a n c -- k :}   \ how many characters before c, n when there is none
   n 0 ?do a i + c@ c = if i unloop exit then loop n ;
: pk-trim ( a n -- a2 n2 )
   begin dup if over c@ 33 < else 0 then while 1 /string repeat
   begin dup if 2dup + 1- c@ 33 < else 0 then while 1- repeat ;
: pk-line {: a n | k -- a2 n2 a k :}   \ the first line, over what follows it
   a n 10 pk-to to k   a n k 1+ n min /string  a k ;
: pk-field ( a n k -- a2 n2 )   \ the field k of a line, from 0
   >r pk-trim r> 0 ?do 2dup bl pk-to /string pk-trim loop  2dup bl pk-to nip ;
: pk-type ( a n -- )   \ text of a list: no control character reaches the terminal
   0 ?do dup i + c@ dup 32 < over 127 = or if drop [char] ? then emit loop drop ;

\ ---- what a name, a commit and an address may be: they go into file names and commands
: pk-alnum? ( c -- f )
   dup [char] 0 [char] 9 1+ within  over [char] a [char] z 1+ within or  swap [char] A [char] Z 1+ within or ;
: pk-all? {: a n b m -- f :}   \ only letters, digits and the characters b m
   n 0 ?do a i + c@ dup pk-alnum? 0= if b m rot pk-to m = if 0 unloop exit then else drop then loop -1 ;
: pk-name? {: a n -- f :}
   n 1 41 within 0= if 0 exit then  a c@ pk-alnum? 0= if 0 exit then  a n s" -_" pk-all? ;
: pk-commit? {: a n -- f :}
   n 40 <> if 0 exit then
   40 0 do a i + c@ dup [char] 0 [char] 9 1+ within  swap [char] a [char] f 1+ within or 0= if 0 unloop exit then loop -1 ;
: pk-starts? {: a n b m -- f :}   n m < if 0 exit then  a m b m pk-same? ;
: pk-address? {: a n -- f :}   \ https, ssh, or a folder of this computer
   n 1 400 within 0= if 0 exit then
   a n s" ._-/:@~+%" pk-all? 0= if 0 exit then
   a n s" https://" pk-starts?  a n s" ssh://" pk-starts? or  a n s" file:///" pk-starts? or  a c@ [char] / = or ;

\ ---- file names and commands
create pk-cmd 8192 allot   variable pk-cmd#
: c+ ( a n -- )   dup pk-cmd# @ + 8190 > if s" a command is too long" pk-fail then
   >r pk-cmd pk-cmd# @ + r@ cmove  r> pk-cmd# +! ;
: cq ( a n -- )   \ one argument of the shell, whatever it holds
   s" '" c+  0 ?do dup i + dup c@ 39 = if drop s" '\''" c+ else 1 c+ then loop drop  s" '" c+ ;
: pk-sh ( -- f )   \ runs the command; -1 when it went well
   0 pk-cmd pk-cmd# @ + c!  0 pk-cmd# !  pk-cmd lib-system $ffffffff and 0= ;
: pk-path {: a n b m | p -- p k :}   \ a whole name in the folder of the packages: root/a b
   lib-pkg-root nip 0= if s" HOME is not set" pk-fail then
   lib-pkg-root nip n + m + 2 + allocate throw to p
   lib-pkg-root p swap cmove   lib-pkg-root nip p + [char] / over c! 1+
   a over n cmove  n +  b swap m cmove   p  lib-pkg-root nip 1+ n + m + ;
: pk-root/ ( a n -- a2 n2 )   s" " pk-path ;
: pk-dir ( name n -- a n )   s" packages/" 2swap pk-path ;
: pk-src ( name n -- a n )   s" sources.d/" 2swap pk-path ;
: pk-list ( name n -- a n )   \ the list of a source
   pk-src {: a n | p :}  n 9 + allocate throw to p  a p n cmove  s" /packages" p n + swap cmove  p n 9 + ;
: pk-there? ( a n -- f )   r/o open-file if drop 0 else close-file drop -1 then ;
\ git asks nothing, runs no hook, and speaks only the protocols of pk-address?
: git+ ( -- )   s" GIT_TERMINAL_PROMPT=0 GIT_ALLOW_PROTOCOL=https:ssh:file git -c core.hooksPath=/dev/null " c+ ;
: git-in ( folder n -- )   git+ s" -C " c+ cq s"  " c+ ;
: pk-git? ( -- )   s" command -v git >/dev/null 2>&1" c+ pk-sh 0= if s" git is missing" pk-fail then ;
: pk-rm ( folder n -- )   \ only what pk-path made
   s" rm -rf -- " c+ cq pk-sh drop ;
: pk-mkdirs ( -- )
   s" mkdir -p -- " c+ s" packages" pk-root/ cq s"  " c+ s" sources.d" pk-root/ cq
   pk-sh 0= if s" cannot make the folder of the packages" pk-fail then ;
: pk-at? {: d dn c cn -- f :}   \ is the clone d at the commit c?
   s" test " c+ 34 pad c! pad 1 c+ s" $(" c+ d dn git-in s" rev-parse HEAD)" c+ pad 1 c+ s"  = " c+ c cn cq pk-sh ;
: pk-clean? {: d dn -- f :}   \ nothing changed or added in the clone
   s" test -z " c+ 34 pad c! pad 1 c+ s" $(" c+ d dn git-in s" status --porcelain)" c+ pad 1 c+ pk-sh ;
: pk-move-to {: d dn c cn -- f :}   \ the clone d goes to the commit c, which it has
   d dn git-in s" checkout -q --detach " c+ c cn cq pk-sh  if d dn c cn pk-at? else 0 then ;

\ ---- the two files of lines, sources and installed: the first field is the key
: pk-slurp {: a n | h p -- p k :}   \ a whole file, 0 0 when it is not there
   a n r/o open-file if drop 0 0 exit then to h
   h file-size throw drop  dup 1+ allocate throw to p
   p swap h read-file throw  h close-file drop  p swap ;
: pk-find {: k kn a n -- a2 n2 :}   \ the line of the key k in the text a n, or 0 0
   begin n while
      a n pk-line 2dup 0 pk-field k kn pk-same? if 2swap 2drop exit then
      2drop to n to a
   repeat 0 0 ;
: pk-sources ( -- a n )   s" sources" pk-root/ pk-slurp ;
: pk-installed ( -- a n )   s" installed" pk-root/ pk-slurp ;
: pk-set {: f fn k kn l ln | a n h -- :}   \ in the file f, the line l (none if empty) takes the place of the one of k
   f fn pk-root/ pk-slurp to n to a
   f fn s" .new" pk-path 2dup w/o create-file throw to h
   begin n while
      a n pk-line 2swap to n to a
      2dup 0 pk-field  2dup k kn pk-same? >r nip 0= r> or if 2drop else h write-line throw then
   repeat
   ln if l ln h write-line throw then
   h close-file throw
   f fn pk-root/ rename-file throw ;

\ ---- an entry of a list
: pk-slot ( "name" -- )   create 0 , 0 , ;
pk-slot e-name   pk-slot e-version   pk-slot e-repo   pk-slot e-commit   pk-slot e-about   pk-slot e-license
2variable e-source
: e-clear ( -- )   s" " e-name 2!  s" -" e-version 2!  s" " e-repo 2!  s" " e-commit 2!  s" " e-about 2!  s" -" e-license 2! ;
: e-key? ( a n key kn -- a2 n2 -1 | a n 0 )   \ "Key: value" gives the value
   {: a n k kn :}  a n k kn pk-starts? if a n kn /string pk-trim -1 else a n 0 then ;
: e-read ( line n -- )
   s" Version:" e-key? if e-version 2! exit then      s" Repo:" e-key? if e-repo 2! exit then
   s" Commit:" e-key? if e-commit 2! exit then        s" Description:" e-key? if e-about 2! exit then
   s" License:" e-key? if e-license 2! exit then      2drop ;
: e-good? ( -- f )
   e-name 2@ pk-name?  e-commit 2@ pk-commit? and  e-repo 2@ pk-address? and
   e-version 2@ dup 1 31 within >r s" .-_+" pk-all? r> and and ;
: e-end ( xt -- )   \ the entry is whole: xt ( -- ) sees it, unless it is not right
   e-name 2@ nip 0= if drop exit then
   e-good? if execute else drop ." pkg: entry skipped in " e-source 2@ type ." , not valid: " e-name 2@ pk-type cr then ;
: e-walk {: src sn xt | a n -- :}   \ every entry of a source
   src sn e-source 2!  e-clear
   src sn pk-list pk-slurp to n to a
   begin n while
      a n pk-line 2swap to n to a  pk-trim
      s" Package:" e-key? if xt e-end e-clear e-name 2! else
      dup if over c@ [char] # <> else 0 then if e-read else 2drop then then
   repeat xt e-end ;
: e-walk-all {: xt | a n -- :}
   pk-sources to n to a
   begin n while a n pk-line 2swap to n to a  0 pk-field dup if xt e-walk else 2drop then repeat ;
2variable w-name   2variable w-source   variable w-n
create w-entry 7 2* cells allot
: w-copy ( from to -- )   >r 2@ r> 2! ;
: w-see ( -- )   \ keeps the entry when it is the one wanted
   e-name 2@ w-name 2@ pk-same? 0= if exit then
   w-source 2@ dup if e-source 2@ pk-same? 0= if exit then else 2drop then
   1 w-n +!
   e-name w-entry w-copy  e-version w-entry 2 cells + w-copy  e-repo w-entry 4 cells + w-copy
   e-commit w-entry 6 cells + w-copy  e-about w-entry 8 cells + w-copy  e-license w-entry 10 cells + w-copy
   e-source w-entry 12 cells + w-copy ;
: w-back ( -- )
   w-entry e-name w-copy  w-entry 2 cells + e-version w-copy  w-entry 4 cells + e-repo w-copy
   w-entry 6 cells + e-commit w-copy  w-entry 8 cells + e-about w-copy  w-entry 10 cells + e-license w-copy
   w-entry 12 cells + e-source w-copy ;
: pk-look ( name n -- k )   \ name or source/name: how many lists have it; the entry is that of the last
   2dup [char] / pk-to {: a n k :}
   k n = if s" " w-source 2!  a n w-name 2! else a k w-source 2!  a n k 1+ /string w-name 2! then
   0 w-n !  ['] w-see e-walk-all  w-n @ if w-back then  w-n @ ;

\ ---- questions
: pk-ask ( -- )   \ goes on, or stops
   ."  [y/N] " pkg-yes if ." y" cr exit then
   pad 80 accept cr  0= if s" nothing done" pk-fail then
   pad c@ dup [char] y = swap [char] Y = or 0= if s" nothing done" pk-fail then ;
: e-show ( -- )
   ."   " e-name 2@ type space e-version 2@ type ."  (source " e-source 2@ type ." , license " e-license 2@ pk-type ." )" cr
   ."   " e-about 2@ pk-type cr
   ."   " e-repo 2@ type cr  ."   commit " e-commit 2@ type cr ;
2variable pk-arg   2variable pk-arg2
: pk-name! ( -- )   pk-arg 2@ pk-name? 0= if s" a name: letters, digits, - and _, 40 at most" pk-fail then ;
: pk-line-of ( -- a n )   \ the line of the installed package pk-arg
   pk-name!  pk-arg 2@ pk-installed pk-find dup 0= if s" this package is not installed" pk-fail then ;

\ ---- the sources
: (add-source) ( -- )
   pk-name!  pk-arg2 2@ pk-address? 0= if s" an address starts with https:// ssh:// file:/// or /" pk-fail then
   pk-arg 2@ pk-sources pk-find nip if s" there is a source of that name" pk-fail then
   pk-git?
   ." The packages of " pk-arg2 2@ type ."  run with all your rights." cr  ." Trust this list?" pk-ask
   pk-mkdirs  pk-arg 2@ pk-src pk-rm
   git+ s" clone -q -- " c+ pk-arg2 2@ cq s"  " c+ pk-arg 2@ pk-src cq
   pk-sh 0= if pk-arg 2@ pk-src pk-rm  s" the clone failed" pk-fail then
   pk-arg 2@ pk-list pk-there? 0= if pk-arg 2@ pk-src pk-rm  s" this repository has no file named packages" pk-fail then
   0 pk-cmd# ! pk-arg 2@ c+ s"  " c+ pk-arg2 2@ c+   pk-cmd pk-cmd# @ pk-keep 0 pk-cmd# !
   s" sources" pk-arg 2@ 2rot pk-set
   ." source " pk-arg 2@ type ."  added" cr ;
: (remove-source) ( -- )
   pk-name!  pk-arg 2@ pk-sources pk-find nip 0= if s" no source of that name" pk-fail then
   s" sources" pk-arg 2@ s" " pk-set  pk-arg 2@ pk-src pk-rm
   ." source " pk-arg 2@ type ."  removed (what it installed stays)" cr ;
: (sources) ( -- )
   pk-sources dup 0= if 2drop ." no source: pkg-add-source name address" cr exit then
   begin dup while pk-line type cr repeat 2drop ;
: (refresh) {: | a n d dn -- :}
   pk-git?  pk-sources to n to a
   begin n while
      a n pk-line 2swap to n to a  0 pk-field 2dup type ." : " pk-src to dn to d
      d dn git-in s" fetch -q origin HEAD && " c+ d dn git-in s" reset -q --hard FETCH_HEAD" c+
      pk-sh if ." list read again" else ." not reached, the list it had stays" -1 to pk-failed then cr
   repeat ;

\ ---- the packages
: e-list ( -- )
   e-name 2@ type space e-version 2@ type
   e-name 2@ pk-installed pk-find dup if 2 pk-field e-commit 2@ pk-same? if ."  [installed]" else ."  [another version is installed]" then
   else 2drop then  ."  - " e-about 2@ pk-type cr ;
: (list) ( -- )   \ what the sources offer
   pk-sources nip 0= if (sources) exit then  ['] e-list e-walk-all ;
: (installed) {: | a n -- :}
   pk-installed to n to a  n 0= if ." no package" cr exit then
   begin n while a n pk-line 2swap to n to a  2dup 0 pk-field type space  2dup 1 pk-field type
      ."  from " 2dup 4 pk-field type ."  at " 2 pk-field type cr repeat ;
: pk-record {: old on -- :}   \ the line of the package just put at the commit of the entry
   0 pk-cmd# !  e-name 2@ c+ s"  " c+ e-version 2@ c+ s"  " c+ e-commit 2@ c+ s"  " c+ old on c+ s"  " c+ e-source 2@ c+
   pk-cmd pk-cmd# @ pk-keep 0 pk-cmd# !  {: l ln :}  s" installed" e-name 2@ l ln pk-set ;
: pk-main-of {: d dn m mn | p -- a n :}   \ d/m.fs
   dn mn + 4 + allocate throw to p   d p dn cmove  [char] / p dn + c!  m p dn + 1+ mn cmove
   s" .fs" p dn + 1+ mn + swap cmove   p dn mn + 4 + ;
: pk-one ( -- )   \ the entry of pk-arg, in one list only
   pk-arg 2@ pk-look dup 0= if s" no source has this package (pkg-list)" pk-fail then
   1 > if s" several sources have it: say source/name" pk-fail then ;
: (install) {: | d dn -- :}
   pk-git?  pk-one
   e-name 2@ pk-installed pk-find nip if s" it is installed already (pkg-upgrade moves it)" pk-fail then
   e-show ." Install it?" pk-ask
   pk-mkdirs  s" packages/.new-" e-name 2@ pk-path to dn to d   d dn pk-rm
   git+ s" clone -q --no-checkout -- " c+ e-repo 2@ cq s"  " c+ d dn cq
   pk-sh 0= if d dn pk-rm  s" the clone failed" pk-fail then
   d dn e-commit 2@ pk-move-to 0= if d dn pk-rm  s" the repository does not give this commit" pk-fail then
   d dn e-name 2@ pk-main-of pk-there? 0= if d dn pk-rm  s" there is no NAME.fs at the root of this package" pk-fail then
   e-name 2@ pk-dir pk-rm
   s" mv -- " c+ d dn cq s"  " c+ e-name 2@ pk-dir cq pk-sh 0= if d dn pk-rm s" cannot put it in its place" pk-fail then
   s" -" pk-record
   ." installed: lib-needs " e-name 2@ type ." , or lugforth --pkg run " e-name 2@ type cr ;
: pk-unchanged ( d dn -- )   \ changes made by hand are not thrown away
   pk-clean? 0= if s" files were changed or added in the folder of this package: move them first" pk-fail then ;
: (remove) ( -- )
   pk-line-of 2drop  pk-arg 2@ pk-dir pk-unchanged
   ." Remove " pk-arg 2@ type ."  (" pk-arg 2@ pk-dir type ." )?" pk-ask
   s" installed" pk-arg 2@ s" " pk-set  pk-arg 2@ pk-dir pk-rm  ." removed" cr ;
: (upgrade) {: | l ln d dn -- :}   \ pk-arg goes to the commit its source names now
   pk-line-of to ln to l  pk-arg 2@ type ." : "
   l ln 4 pk-field w-source 2!  pk-arg 2@ w-name 2!  0 w-n !  ['] w-see e-walk-all
   w-n @ 0= if ." its source does not have it any more" cr exit then  w-back
   l ln 2 pk-field e-commit 2@ pk-same? if ." up to date" cr exit then
   cr e-show ."   now at " l ln 1 pk-field type space l ln 2 pk-field type cr  ." Upgrade it?" pk-ask
   pk-git?  pk-arg 2@ pk-dir to dn to d  d dn pk-unchanged
   d dn git-in s" remote set-url origin " c+ e-repo 2@ cq  s"  && " c+ d dn git-in s" fetch -q origin" c+
   pk-sh 0= if s" the repository is not reached" pk-fail then
   d dn e-commit 2@ pk-move-to  if d dn e-name 2@ pk-main-of pk-there? else 0 then
   0= if d dn l ln 2 pk-field pk-move-to drop  s" this commit cannot be taken: the package stays as it was" pk-fail then
   l ln 2 pk-field pk-record  ." upgraded" cr ;
: (upgrade-all) {: | a n -- :}
   pk-installed to n to a
   begin n while a n pk-line 2swap to n to a  0 pk-field pk-arg 2!  ['] (upgrade) pk-do repeat ;
: (rollback) {: | l ln -- :}   \ back to the commit before the last upgrade, without the network
   pk-line-of to ln to l
   l ln 3 pk-field s" -" pk-same? if s" no version before this one is known" pk-fail then
   pk-arg 2@ pk-dir pk-unchanged
   pk-arg 2@ pk-dir l ln 3 pk-field pk-move-to 0= if s" the commit before is not there any more" pk-fail then
   pk-arg 2@ e-name 2!  s" before" e-version 2!  l ln 3 pk-field e-commit 2!  l ln 4 pk-field e-source 2!
   l ln 2 pk-field pk-record  ." back to " e-commit 2@ type cr ;
: pk-name-arg ( "name" -- )   parse-name pk-keep pk-arg 2! ;

also forth definitions previous
: pkg-add-source ( "name" "address" -- )   pk-name-arg parse-name pk-keep pk-arg2 2!  ['] (add-source) pk-do ;
: pkg-remove-source ( "name" -- )   pk-name-arg ['] (remove-source) pk-do ;
: pkg-sources ( -- )   ['] (sources) pk-do ;
: pkg-refresh ( -- )   ['] (refresh) pk-do ;
: pkg-list ( -- )   ['] (list) pk-do ;                  \ what the sources offer
: pkg-installed ( -- )   ['] (installed) pk-do ;
: pkg-install ( "name" -- )   pk-name-arg ['] (install) pk-do ;
: pkg-remove ( "name" -- )   pk-name-arg ['] (remove) pk-do ;
: pkg-upgrade ( "name" -- )   pk-name-arg pk-arg 2@ nip if ['] (upgrade) else ['] (upgrade-all) then pk-do ;   \ all, without a name
: pkg-rollback ( "name" -- )   pk-name-arg ['] (rollback) pk-do ;
also internals definitions

\ ---- lugforth --pkg command ...: the arguments from the third
: pk-argv ( i -- a n )   dup argc < if argv else drop s" " then ;
: pk-usage ( -- )
   ." lugforth --pkg [-y] command" cr
   ."   add-source NAME ADDRESS   a list of packages: https://, ssh://, file:/// or a folder" cr
   ."   remove-source NAME" cr
   ."   sources                   the lists you have" cr
   ."   refresh                   read them again" cr
   ."   list                      what they offer" cr
   ."   install NAME              (or SOURCE/NAME)" cr
   ."   installed                 what you have" cr
   ."   run NAME [arguments]      start a program" cr
   ."   upgrade [NAME]            to the commit the list names now" cr
   ."   rollback NAME             to the commit before the last upgrade" cr
   ."   remove NAME" cr
   ." -y answers yes. The packages are in " lib-pkg-root type cr ;
variable pk-i
: (run) ( -- )   \ in a lugforth of its own, with the arguments after the name
   pk-line-of 2drop   lib-exe-dir 2drop  lib-self 2@ cq s"  " c+
   pk-arg 2@ pk-dir pk-arg 2@ pk-main-of cq
   argc pk-i @ 2 + ?do s"  " c+ i argv cq loop  pk-sh 0= if -1 to pk-failed then ;
2variable pk-verb
: pk-is ( a n xt -- )   \ runs xt when the command is a n, then leaves
   >r pk-verb 2@ pk-same? if r> pk-do  pk-failed if 1 else 0 then terminate then rdrop ;
: pkg-main ( -- )
   2 pk-i !  2 pk-argv 2dup s" -y" pk-same? -rot s" --yes" pk-same? or if -1 to pkg-yes 1 pk-i +! then
   pk-i @ pk-argv pk-verb 2!  pk-i @ 1+ pk-argv pk-arg 2!  pk-i @ 2 + pk-argv pk-arg2 2!
   s" add-source" ['] (add-source) pk-is   s" remove-source" ['] (remove-source) pk-is
   s" sources" ['] (sources) pk-is         s" refresh" ['] (refresh) pk-is
   s" list" ['] (list) pk-is               s" install" ['] (install) pk-is
   s" installed" ['] (installed) pk-is     s" remove" ['] (remove) pk-is
   s" rollback" ['] (rollback) pk-is       s" run" ['] (run) pk-is
   s" upgrade" pk-arg 2@ nip if ['] (upgrade) else ['] (upgrade-all) then pk-is
   pk-usage  pk-verb 2@ dup 0= -rot s" help" pk-same? or if 0 else 1 then terminate ;
previous previous previous definitions

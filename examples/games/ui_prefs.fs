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

\ The settings of the programs made with the ui words (the board and the pieces of the
\ games, the colours and the size of Lugforth live...), kept from one run to the next:
\   s" chess" prefs-app          \ the name of the program, once
\   2 s" board" pref@            ( default key -- n )  the number kept, or the default
\   board-theme s" board" pref!  ( n key -- )          keeps it now
\ Where: in a file ui-settings.ini on the PC and on Android (the folder of lugforth.ini:
\ LUGFORTH_HOME, or $XDG_CONFIG_HOME/lugforth, or ~/.config/lugforth; on Android the
\ app sets LUGFORTH_HOME), in localStorage of the browser on the web. Lines `program.key=n`.
\ A file that cannot be read or written is no error: the defaults stay.

[defined] pf-off 0= [if]   \ read once, even when a program and a library both include it

0 value pf-off   \ true: nothing is read or written (the tests set it before the program loads)
create pf-app 24 allot   0 value pf-app#
create pf-key$ 64 allot
4000 constant pf-max
create pf-buf pf-max allot   0 value pf-n   0 value pf-loaded

: prefs-app ( a n -- )   24 min dup to pf-app#  pf-app swap cmove   0 to pf-loaded ;
: pf-key ( a n -- a' n' )   \ "program.key=", the start of a line
   pf-app pf-key$ pf-app# cmove
   [char] . pf-key$ pf-app# + c!
   >r pf-key$ pf-app# 1+ + r@ cmove
   [char] = pf-key$ pf-app# 1+ + r@ + c!
   pf-key$ pf-app# 2 + r> + ;

[defined] web [if]
also web
JSWORD: pf-js-load { a max -- n }
  var s = '';
  try { s = localStorage.getItem('lugui-prefs') || ''; } catch (e) {}
  var b = new TextEncoder().encode(s).subarray(0, max);
  u8.set(b, a);
  return b.length;
~
JSWORD: pf-js-save { a n }
  try { localStorage.setItem('lugui-prefs', new TextDecoder().decode(u8.slice(a, a + n))); } catch (e) {}
~
previous
: pf-read ( -- )   pf-buf pf-max pf-js-load to pf-n ;
: pf-write ( -- )   pf-buf pf-n pf-js-save ;
[else]
also posix
z" getenv" 1 sysfunc pf-getenv
z" mkdir" 2 sysfunc pf-mkdir
previous
create pf-path 400 allot   0 value pf-path#
: pf-path+ ( a n -- )   dup >r  pf-path pf-path# + swap cmove  r> +to pf-path# ;
: pf-env ( z -- f )   \ the text of the variable added to the path, false when it is empty
   pf-getenv ?dup 0= if 0 exit then
   dup c@ 0= if drop 0 exit then
   dup >r  begin dup c@ while 1+ repeat  r> tuck - pf-path+  -1 ;
: pf-dir ( -- )
   0 to pf-path#
   z" LUGFORTH_HOME" pf-env if exit then
   z" XDG_CONFIG_HOME" pf-env if s" /lugforth" pf-path+ exit then
   z" HOME" pf-env if s" /.config/lugforth" pf-path+ exit then
   s" ." pf-path+ ;
: pf-mkdirs ( -- )   \ the folder, and its parents
   0 pf-path pf-path# + c!
   pf-path# 1 ?do
     pf-path i + c@ [char] / = if
       0 pf-path i + c!  pf-path 493 pf-mkdir drop  [char] / pf-path i + c!
     then
   loop
   pf-path 493 pf-mkdir drop ;
: pf-file ( -- a n )   pf-dir pf-mkdirs  s" /ui-settings.ini" pf-path+  pf-path pf-path# ;
: pf-read ( -- )
   0 to pf-n
   pf-dir s" /ui-settings.ini" pf-path+
   pf-path pf-path# r/o open-file if drop exit then
   >r pf-buf pf-max r@ read-file if drop 0 then to pf-n
   r> close-file drop ;
: pf-write ( -- )
   pf-file w/o create-file if drop exit then
   >r pf-buf pf-n r@ write-file drop
   r> close-file drop ;
[then]

: pf-load ( -- )   pf-loaded 0= if pf-read -1 to pf-loaded then ;
: pf-line-end ( i -- j )   \ the start of the next line
   begin dup pf-n < if pf-buf over + c@ 10 <> else 0 then while 1+ repeat  1+ pf-n min ;
: pf-find {: ka kn | i :}   \ ( a n -- i | -1 ) the line that starts with that text
   0 to i
   begin i pf-n < while
     i kn + pf-n <= if
       pf-buf i + kn ka kn compare 0= if i exit then
     then
     i pf-line-end to i
   repeat -1 ;
: pf-number ( a n -- x )   \ decimal, a minus sign allowed
   0 0 2swap
   dup if over c@ [char] - = else 0 then dup >r if 1 /string then
   >number 2drop drop  r> if negate then ;
: pref@ ( default a n -- n )
   pf-off if 2drop exit then
   pf-load  pf-key  dup >r pf-find r>   ( default i klen )
   over 0< if 2drop exit then
   rot drop   ( i klen )
   over pf-line-end >r   + dup pf-buf +  swap r> swap -
   pf-number ;
: pf-set {: v ka kn | i e :}   ( n key-line -- ) \ replaces the line, or adds it
   ka kn pf-find to i
   i 0< 0= if
     i pf-line-end to e
     pf-buf e +  pf-buf i +  pf-n e - cmove
     pf-n e i - - to pf-n
   then
   pf-n kn + 14 + pf-max < if
     ka pf-buf pf-n + kn cmove  kn +to pf-n
     v dup abs 0 <# #s rot sign #>
     dup >r  pf-buf pf-n + swap cmove  r> +to pf-n
     10 pf-buf pf-n + c!  1 +to pf-n
   then
   pf-write ;
: pref! ( n a n -- )   pf-off if drop 2drop exit then  pf-load pf-key pf-set ;
[then]

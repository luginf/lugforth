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

\ Part of the gforth layer (read by ports/gforth/lugforth.fs when there is no gcc, or LUGFORTH_NO_CC
\ is set): sysfunc knows only the C functions that the editors call, said with gforth's own words.

require mkdir.fs
: sf-getenv ( z -- z|0 )   z>s getenv dup 0= if 2drop 0 else drop then ;
: sf-mkdir ( z mode -- n )   >r z>s r> mkdir-parents 0<> ;
: sf-chdir ( z -- n )   z>s set-dir 0<> ;
: sf-getcwd ( buf n -- buf|0 )   over swap 1- get-dir + 0 swap c! ;
: sf-remove ( z -- n )   z>s delete-file 0<> ;
: sf-rename ( z1 z2 -- n )   >r z>s r> z>s rename-file 0<> ;
: sf-time ( z -- secs )   drop unix-time ;
: sysfunc ( z n "name" -- )   \ the word is the C function of that name, by the sf- words above
  drop z>s { a n }
  3 n + allocate throw { p }
  s" sf-" p swap cmove   a p 3 + n cmove
  p 3 n + find-name dup 0= if ." sysfunc: no C calls without gcc (" a n type ." )" cr -38 throw then
  name>interpret parse-name nextname alias  p free throw ;
: shared-library ( z "name" -- )   ." shared-library: no C calls without gcc" cr -38 throw ;

\ ---- Directories: readdir gives an entry, .d_name its zero ended name, .d_type 4 for a directory ----
\ Shape of an entry: the type (a cell), then the name (256 bytes).
create dent 264 allot
: is-dir? ( a n -- f )   open-dir if drop 0 else close-dir drop -1 then ;
: readdir ( dh -- ent|0 )
  >r dent cell+ 255 r> read-dir throw   ( n flag )
  0= if drop 0 exit then
  dent cell+ + 0 swap c!
  dent cell+ z>s is-dir? if 4 else 8 then dent !
  dent ;
: opendir ( z -- dh|0 )   z>s open-dir if drop 0 then ;
: .d_name ( ent -- z )   cell+ ;
: .d_type ( ent -- n )   @ ;
: closedir ( dh -- n )   close-dir ;

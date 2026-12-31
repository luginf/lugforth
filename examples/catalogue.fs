#! /usr/bin/env lugforth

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

\ The list of the launcher (main.fs): catalogue.txt, read and changed. A line turned off
\ starts with '#' stuck to its kind (#gfx|...), a comment has a space after '#'.
\ Removing an entry takes its line out and, inside a .lug only, the files it names that
\ no other entry and no other source uses.

150 constant most   24 constant groups-most
create entries most 12 * cells allot    \ 5 fields (address, length), turned off, start of the line
variable #entries
create groups groups-most 3 * cells allot   \ name (a n), first entry
variable #groups
0 value with-off   \ true: the entries turned off are in the list too (the editors)

: entry ( i -- a )   12 * cells entries + ;
: field@ ( i k -- a n )   2* cells swap entry + 2@ ;
: off? ( i -- f )   entry 10 cells + @ ;
: line-at ( i -- n )   entry 11 cells + @ ;
: group ( i -- a )   3 * cells groups + ;
: group-first ( g -- i )   group 2 cells + @ ;
: group-end ( g -- n )   dup 1+ #groups @ < if 1+ group-first else drop #entries @ then ;

: cut ( a n c -- rest n2 head n3 )   \ head: what is before the first c
   >r 2dup begin dup while over c@ r@ <> while 1 /string repeat then r> drop
   2swap 2 pick -                                   ( tail t head h )
   2>r dup if 1 /string then 2r> ;

: kind? ( a n -- f )   \ the line starts with a kind and a '|'
   [char] | cut  2swap 2drop
   2dup s" term" compare 0= if 2drop -1 exit then   2dup s" gfx" compare 0= if 2drop -1 exit then
   2dup s" gl" compare 0= if 2drop -1 exit then     2dup s" ui" compare 0= if 2drop -1 exit then
   s" gui" compare 0= ;

: add-group ( a n -- )
   #groups @ groups-most >= if 2drop exit then
   #groups @ group 2!   #entries @ #groups @ group 2 cells + !   1 #groups +! ;
: add-entry { a n off at-line }
   #entries @ most >= if ." the catalogue is too long" cr exit then
   off #entries @ entry 10 cells + !   at-line #entries @ entry 11 cells + !
   a n  5 0 do  [char] | cut  #entries @ i 2* cells swap entry + 2!  loop 2drop
   1 #entries +! ;
: add-line { a n at-line }
   n 0= if exit then
   a c@ [char] # = if
      with-off 0= n 2 < or if exit then
      a 1+ n 1- kind? if a 1+ n 1- -1 at-line add-entry then exit
   then
   a c@ [char] [ = if a 1+ n 2 - 0 max add-group exit then
   a n 0 at-line add-entry ;

: drop-empty-groups ( -- )
   0  #groups @ 0 ?do
      i group-end i group-first > if
         dup i <> if i group over group 3 cells cmove then 1+
      then
   loop #groups ! ;

create name-buf 1100 allot   variable name-len
: name+ ( a n -- )   dup >r name-buf name-len @ + swap cmove r> name-len +! ;
: in-bundle ( a n -- a2 n2 )   \ the file a n beside the launcher
   0 name-len !  here$ name+  name+  name-buf name-len @ ;
: cat-name ( -- a n )   s" catalogue.txt" in-bundle ;

0 value cat-buf   0 value cat-len
: slurp ( a n -- buf len )
   r/o open-file throw >r
   r@ file-size throw drop  dup allocate throw swap       ( buf len )
   2dup r@ read-file throw nip  r> close-file throw ;
: eol ( from -- next )   \ just after the end of the line that starts there
   begin dup cat-len < while dup cat-buf + c@ 10 = if 1+ exit then 1+ repeat ;
: read-catalogue ( -- )
   cat-buf if cat-buf free drop 0 to cat-buf then
   cat-name slurp to cat-len to cat-buf
   0 #entries !  0 #groups !
   0 begin dup cat-len < while
      dup eol                                            ( start next )
      2dup over - swap cat-buf + swap                    ( start next a n )
      begin dup if 2dup + 1- c@ 33 < else 0 then while 1- repeat
      3 pick add-line  nip
   repeat drop
   drop-empty-groups ;

\ ---- changing the list: the whole file is written again, the rest of it byte for byte
: put ( fid a n -- fid )   2 pick write-file throw ;
: rewrite { at-byte skip ins-a ins-n }   \ skip bytes go away at at-byte, ins comes there
   cat-name w/o create-file throw
   cat-buf at-byte put   ins-a ins-n put
   cat-buf at-byte skip + +  cat-len at-byte skip + -  put
   close-file throw  read-catalogue ;
: toggle-entry ( i -- )
   dup off? if line-at 1 s" " rewrite  else line-at 0 s" #" rewrite then ;

\ ---- removing: which files go with the entry
: packed? ( -- f )   here$ s" .lug/" search nip nip ;
: name-char? ( c -- f )
   dup [char] a [char] z 1+ within  over [char] A [char] Z 1+ within or
   over [char] 0 [char] 9 1+ within or  over [char] _ = or  swap [char] - = or ;
: names? { a n f fn }   \ the text a n names the file f: not a piece of a longer name
   a n begin f fn search while                           ( a2 n2 )
      over a = if 2drop -1 exit then
      over 1- c@ name-char? 0= if 2drop -1 exit then
      1 /string
   repeat 2drop 0 ;
: leaf ( a n -- a2 n2 )   begin 2dup s" /" search while 1 /string 2swap 2drop repeat 2drop ;
: ends? { a n e en }   n en >= if a n + en - en e en compare 0= else 0 then ;
: source? ( a n -- f )   2dup s" .fs" ends? if 2drop -1 exit then  s" .fth" ends? ;

create user-buf 300 allot   variable user-len   \ the source found that names the file
create wanted 300 allot     variable wanted-len
create skip-name 300 allot  variable skip-len
: wanted$ ( -- a n )   wanted wanted-len @ ;
: code-names? { a n }   \ a line of the source that is not a comment names wanted$
   begin n 0> while
      a n 10 cut  2swap to n to a                        ( line len )
      dup if over c@ [char] \ <> else 0 then
      if 2dup wanted$ names? if 2drop -1 exit then then 2drop
   repeat 0 ;
: file-uses? ( a n -- f )   \ the source a n (from the root of the bundle) names wanted$
   2dup skip-name skip-len @ compare 0= if 2drop 0 exit then
   2dup s" _tests.fs" ends? if 2drop 0 exit then   \ a test alone does not keep a file
   2dup dup user-len ! user-buf swap cmove
   in-bundle slurp  over >r  code-names?  r> free drop ;

[defined] vfs-list [if]
defer dir-uses?   ( d dn -- f )   \ a source in that folder of the bundle ("" or "games/") names wanted$
: child-uses? { d dn a n path -- f }   \ the name a n of the folder d, joined in path
   a n s" ./" compare 0=  a n s" ../" compare 0= or if 0 exit then
   d path dn cmove   a path dn + n cmove
   path dn n +
   a n s" /" ends? if dir-uses? exit then
   2dup source? if file-uses? else 2drop 0 then ;
: name-uses? ( d dn a n -- f )
   300 allocate throw dup >r child-uses?  r> free drop ;
: (dir-uses?) { d dn list len }   \ len names of the folder, one per line
   list len
   begin dup while
      10 cut  d dn 2swap name-uses? if 2drop list free drop -1 exit then
   repeat 2drop  list free drop 0 ;
: list-uses? ( d dn -- f )
   2dup here$ 1- 2swap vfs-list 0= if 2drop 2drop 0 exit then  (dir-uses?) ;
' list-uses? is dir-uses?
[else]
: dir-uses? ( d dn -- f )   2drop -1 ;   \ no listing: keep every file
[then]

: listed? { f fn }   \ an entry of the file as it now is names f (field 2 or 5)
   with-off  -1 to with-off  read-catalogue
   0  #entries @ 0 ?do
      i 1 field@ begin dup while bl cut f fn compare 0= if rot drop -1 -rot then repeat 2drop
      i 4 field@ f fn compare 0= or
   loop
   swap to with-off  read-catalogue ;

0 value files-kept   \ how many files the last removal left in place
: remove-file { f fn }
   fn 0= if exit then
   f fn in-bundle r/o open-file if drop exit then close-file drop
   f fn listed? if  1 +to files-kept  ." kept    " f fn type ."  (another entry)" cr exit then
   f fn dup skip-len ! skip-name swap cmove
   f fn leaf  dup wanted-len ! wanted swap cmove
   s" " dir-uses? if  1 +to files-kept  ." kept    " f fn type ."  (named in " user-buf user-len @ type ." )" cr exit then
   f fn in-bundle delete-file if ." cannot remove " else ." removed " then f fn type cr ;

create doomed 600 allot   variable doomed-len
: doomed+ ( a n -- )   dup doomed-len @ + 598 > if 2drop exit then
   dup >r doomed doomed-len @ + swap cmove  bl doomed doomed-len @ r@ + + c!  r> 1+ doomed-len +! ;
: remove-entry ( i -- )   \ its line, and inside a .lug the files only it uses
   0 doomed-len !  0 to files-kept  dup 1 field@ doomed+  dup 4 field@ doomed+
   line-at  dup eol over - s" " rewrite
   packed? 0= if ." Line removed. The files stay: this is not inside a .lug." cr exit then
   doomed doomed-len @ begin dup while bl cut remove-file repeat 2drop ;

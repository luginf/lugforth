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

\ Puts the gforth layer (ports/gforth/lugforth.fs and the files it reads) in one file to give away.
\ Standard Forth only: the same file runs under lugforth, lugforth-mini and gforth. Run it from the
\ root of the source tree.
\
\   lugforth -e include tools/pack_gforth.fs -e pack-gforth out/gforth/lugforth-gforth.fs bye
\   gforth tools/pack_gforth.fs -e "pack-gforth out/gforth/lugforth-gforth.fs bye"
\
\ In lugforth.fs: the line `false constant lug-packed` becomes `true constant lug-packed`; a line
\ `s" NAME" lug-include` becomes the text of ports/gforth/NAME; every `s" NAME" lug-load` met in it
\ adds the file NAME (relative to ports/gforth) after the end, as a section:
\   \ ==== lug-section NAME
\   ...the file...
\   lug-end
\ lug-load of the one file finds the section and reads it from there (lugforth.fs says how).

decimal
4096 constant pg-max
create pg-line pg-max allot
create pg-nl 10 c,
create pg-names 2048 allot   variable pg-names#    \ the sections: names one after the other, counted
create pg-path 300 allot     variable pg-path#
variable pg-out   variable pg-in   variable pg-k

: pg-dir ( -- a n )   s" ports/gforth/" ;
: pg-file ( a n -- a' n' )   \ ports/gforth/ then the name, in pg-path
   pg-dir pg-path swap move  pg-dir nip pg-path# !
   dup >r  pg-path pg-path# @ + swap move  r> pg-path# +!  pg-path pg-path# @ ;
: pg-put ( a n -- )   pg-out @ write-file throw ;
: pg-putl ( a n -- )   pg-put  pg-nl 1 pg-put ;

: pg-copy ( a n -- )   \ the whole file a n, as it is (a line longer than pg-max goes on unbroken)
   r/o open-file throw >r
   begin pg-line pg-max r@ read-line throw while
      dup >r pg-line swap pg-put  r> pg-max < if pg-nl 1 pg-put then
   repeat drop
   r> close-file throw ;

\ ---- The sections asked for by lug-load ----
: pg-known? ( a n -- f )   \ is the name already in the list
   pg-names  begin dup pg-names pg-names# @ + < while
      >r 2dup r@ count compare 0= if 2drop r> drop true exit then
      r> count +
   repeat drop 2drop false ;
: pg-add ( a n -- )
   2dup pg-known? if 2drop exit then
   dup pg-names pg-names# @ + c!  pg-names pg-names# @ + 1+ swap dup >r move
   r> 1+ pg-names# +! ;
: pg-after ( a n c -- a' n' )   \ the text after the first c, or nothing
   >r begin dup while over c@ r@ <> while 1 /string repeat 1 /string then r> drop ;
: pg-upto ( a n c -- a n' )   \ the text before the first c
   >r 2dup begin dup while over c@ r@ <> while 1 /string repeat then r> drop nip - ;
: pg-scan ( a n -- )   \ each s" NAME" lug-load of a line
   begin dup 3 > while
      over 3 s\" s\" " compare 0= if
         3 /string  2dup [char] " pg-upto  2>r                  ( rest ) ( R: name )
         2dup [char] " pg-after  dup 9 >= if drop 9 s"  lug-load" compare 0= else 2drop 0 then
         if 2r> pg-add else 2r> 2drop then
      else 1 /string then
   repeat 2drop ;

\ ---- lugforth.fs, line by line ----
: pg-starts? ( a n a2 n2 -- f )   \ does the text a n start with a2 n2
   rot over < if 2drop drop false exit then  tuck compare 0= ;
: pg-include? ( a n -- a' n' f )   \ a line `s" NAME" lug-include`: the name
   2dup s\" s\" " pg-starts? 0= if 0 0 0 exit then
   3 /string  2dup [char] " pg-upto  2swap        ( name rest )
   [char] " pg-after  s"  lug-include" compare 0= ;
: pg-main ( -- )
   s" lugforth.fs" pg-file r/o open-file throw pg-in !
   begin pg-line pg-max pg-in @ read-line throw while
      pg-line swap
      2dup s" false constant lug-packed" pg-starts? if
         2drop s" true constant lug-packed   \ the one file of tools/pack_gforth.fs" pg-putl
      else 2dup pg-include? if
         2swap 2drop  pg-file pg-copy
      else 2drop
         2dup pg-scan  pg-putl
      then then
   repeat drop
   pg-in @ close-file throw ;
: pg-sections ( -- )
   pg-names  begin dup pg-names pg-names# @ + < while
      dup count  s" \ ==== lug-section " pg-put  2dup pg-putl
      pg-file pg-copy  s" lug-end" pg-putl
      count +
   repeat drop ;

: pack-gforth ( "file" -- )
   0 pg-names# !
   parse-name w/o create-file throw pg-out !
   s" \ The gforth layer of Lugforth in one file, made by tools/pack_gforth.fs from ports/gforth:" pg-putl
   s" \ edit the parts there, not this file.   gforth lugforth-gforth.fs program.fs" pg-putl
   pg-main  pg-sections
   pg-out @ close-file throw ;

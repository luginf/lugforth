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

\ Makes out/tiny/core.fs, the words of lugforth-tiny above its kernel:
\     prelude.fs + words of lib/didactic.fs, common/io.fs,
\       common/ansi_compat.fs + the loops of common/boot.fs + rest.fs
\ so the Forth is the one of common/primitives.h and boot.fs, not a copy.
\ ANS Forth:  lugforth ports/tiny/gen.fs   (from the root of the repository)

create text 65536 allot   variable #text
create line 512 allot   variable #line
variable out

: slurp  ( a n -- )
   r/o open-file throw >r  text 65536 r@ read-file throw #text !  r> close-file throw ;
: emit-line  ( a n -- )   out @ write-line throw ;
: next-line  ( pos -- pos' )  \ line, #line
   0 #line !
   begin dup #text @ < if dup text + c@ 10 <> else false then while
      dup text + c@  line #line @ + c!  1 #line +!  1+
   repeat 1+ ;
: line$   line #line @ ;
: starts?  ( a n -- f )   dup line$ nip > if 2drop false exit then
   >r line r@ rot r> compare 0= ;
: copy-file  ( a n -- )
   slurp  0 begin dup #text @ < while next-line line$ emit-line repeat drop ;

\ a definition of didactic.fs: from ": name " to the line with its " ;"
create head 80 allot   variable #head
: heading  ( a n -- )   2 #head !  s" : " head swap move
   dup >r head 2 + swap move  r> #head +!  32 head #head @ + c!  1 #head +! ;
: ends?  ( -- f )
   line$ s"  ;" search nip nip ;
2variable from-file
: word:  ( "name" -- )  \ from the file of from-file
   bl word count heading  from-file 2@ slurp
   0 begin dup #text @ < while
      next-line  head #head @ starts? if
         begin line$ emit-line  ends? 0= while next-line repeat  drop exit
      then
   repeat  drop head #head @ type ." : not found in " from-file 2@ type cr abort ;

\ the section ( DO..LOOP ) of boot.fs, but I J K (they read the return stack of C)
variable inside
: loops  ( -- )
   s" common/boot.fs" slurp  false inside !
   0 begin dup #text @ < while
      next-line
      s" ( Exceptions" starts? if false inside ! then
      inside @ if
         s" create I " starts? s" : J " starts? or s" : K " starts? or s" : opcode-as " starts? or 0= if line$ emit-line then
      then
      s" ( DO..LOOP" starts? if true inside ! then
   repeat drop ;

s" out/tiny/core.fs" w/o create-file throw out !
s" ports/tiny/prelude.fs" copy-file
s" lib/didactic.fs" from-file 2!
word: nip      word: rdrop    word: -rot     word: ?dup     word: >
word: <=       word: >=       word: <>       word: 0<>      word: bl
word: nl       word: 2*       word: 2/       word: 4*       word: 4/
word: cells    word: 3dup     word: 2@       word: 2!
word: /mod     word: /        word: cell/    word: mod      word: */       word: min
word: max      word: abs
s" common/ansi_compat.fs" from-file 2!
word: 0>       word: chars    word: char+    word: 2swap    word: 2over
word: s>d      word: count
s" common/io.fs" from-file 2!
word: space    word: pad      word: digit    word: <#       word: hold
word: #        word: #s       word: sign     word: #>       word: str
word: hex      word: decimal  word: u.       word: .
loops
s" lib/didactic.fs" from-file 2!
word: cmove    word: cmove>   word: fill     word: erase    word: blank
s" common/ansi_compat.fs" from-file 2!
word: move
s" ports/tiny/rest.fs" copy-file
out @ close-file throw

\ out/tiny/ans.fs: what lugforth says in Forth, then ans.fs
s" out/tiny/ans.fs" w/o create-file throw out !
s" common/ansi_compat.fs" from-file 2!
word: not      word: noop     word: 2+       word: 2-       word: cell-
word: u>       word: within   word: tuck     word: 2>r      word: 2r>
word: 2r@      word: .r       word: u.r      word: -trailing
word: buffer:  word: holds    word: compile, word: [compile]
word: defer@   word: defer!   word: action-of
s" common/io.fs" from-file 2!
word: ?
s" ports/tiny/ans.fs" copy-file
out @ close-file throw
bye

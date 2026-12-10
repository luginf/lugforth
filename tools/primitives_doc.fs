\ Copyright 2026 Luginfo10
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

\ Writes docs/en/PRIMITIVES.md: every primitive with its C code and its Forth version
\ side by side. Sources: common/tier*_opcodes.h (C), common/primitives.fs (the Forth
\ versions, with the files it includes) and common/boot.fs (DO and the loops).
\ From the root of the sources: lugforth tools/primitives_doc.fs   (or lugforth-mini, gforth)

decimal

( ---- Reading a whole file ---- )
65536 constant file-max
: slurp-text ( a n -- a' n' )
   r/o open-file abort" cannot open a source file"  >r
   file-max allocate abort" no memory"
   dup file-max r@ read-file abort" cannot read a source file"
   r> close-file drop ;

( ---- Writing ---- )
0 value out
create lf 10 c,
: w ( a n -- )   out write-file abort" cannot write" ;
: nl-w ( -- )   lf 1 w ;
: wl ( a n -- )   w nl-w ;

( ---- Strings ---- )
: starts? ( a n b m -- f )   {: a n b m :}  n m < if 0 else a m b m compare 0= then ;
: upper ( c -- c' )   dup [char] a >= over [char] z <= and if 32 - then ;
: same-name? ( a n b m -- f )   {: a n b m :}
   n m <> if 0 exit then
   n 0 ?do a i + c@ upper  b i + c@ upper <> if 0 unloop exit then loop  -1 ;
: blank-char? ( c -- f )   33 < ;
: trim ( a n -- a' n' )
   begin dup if over c@ blank-char? else 0 then while 1- swap 1+ swap repeat
   begin dup if 2dup + 1- c@ blank-char? else 0 then while 1- repeat ;
: index-of ( a n c -- i )   {: a n c :}   \ n when not there
   n 0 ?do a i + c@ c = if i unloop exit then loop  n ;
: word-split ( a n -- rest-a rest-n word-a word-n )   {: a n :}
   a n trim to n to a
   0 begin dup n < if dup a + c@ blank-char? 0= else 0 then while 1+ repeat
   {: k :}  a k +  n k -  a k ;
: line-split ( a n -- rest-a rest-n line-a line-n )   {: a n :}
   a n 10 index-of {: k :}
   k n < if a k 1+ +  n k 1+ - else a n + 0 then
   a k  dup if 2dup + 1- c@ 13 = if 1- then then ;

( ---- The Forth definitions ---- )
256 constant forth-max
create f-name forth-max 2* cells allot
create f-stack forth-max 2* cells allot
create f-text forth-max 2* cells allot
create f-section forth-max 2* cells allot
variable #forth
: pair! ( a n i table -- )   swap 2* cells +  2! ;
: pair@ ( i table -- a n )   swap 2* cells +  2@ ;

\ `( n -- n )` right after the name, or nothing
: stack-comment ( a n -- a' n' )
   trim 2dup s" ( " starts? 0= if drop 0 exit then
   2dup [char] ) index-of  1+ min ;

: has-semicolon? ( a n -- f )
   begin dup while
      word-split  2dup s" \" compare 0= if 2drop 2drop 0 exit then
      s" ;" compare 0= if 2drop -1 exit then
   repeat 2drop 0 ;

: definition ( start-a end-a section-a section-n -- )
   {: d0 d1 sa sn :}
   #forth @ forth-max < 0= abort" too many definitions"
   d0 d1 d0 - word-split 2drop   word-split   {: ra rn na nn :}
   na nn #forth @ f-name pair!
   ra rn stack-comment #forth @ f-stack pair!
   d0 d1 d0 - #forth @ f-text pair!
   sa sn #forth @ f-section pair!
   1 #forth +! ;

variable section-a   variable section-n
variable def-start
: forth-line ( a n -- )   {: a n :}
   def-start @ 0= if
      a n s" : " starts? if a def-start ! else
         a n s" ( " starts? if
            a 2 +  a 2 +  n 2 -  [char] ) index-of  trim
            dup if section-n ! section-a ! else 2drop then
         then
      then
   then
   def-start @ if
      a n has-semicolon? if
         def-start @  a n +  section-a @ section-n @ definition  0 def-start !
      then
   then ;
: forth-file ( a n -- )
   slurp-text  0 def-start !
   begin dup while line-split forth-line repeat 2drop ;

: find-forth ( a n -- i )   \ -1 when there is no Forth version
   {: a n :}  #forth @ 0 ?do i f-name pair@ a n same-name? if i unloop exit then loop  -1 ;

( ---- The C primitives ---- )
512 constant c-max
create c-name c-max 2* cells allot
create c-code c-max 2* cells allot
create c-file c-max 2* cells allot
create c-list c-max cells allot
create c-shown c-max cells allot   \ one entry for each: the first Forth version met
variable #c
2variable this-file   variable this-list

: c-add ( name-a name-n code-a code-n -- )
   #c @ c-max < 0= abort" too many primitives"
   #c @ c-code pair!   #c @ c-name pair!
   this-file 2@ #c @ c-file pair!
   this-list @ #c @ cells c-list + !
   0 #c @ cells c-shown + !
   1 #c +! ;

\ From the character after a quote: the index of the closing one.
: quote-end ( a n i q -- i' )   {: a n i q :}
   begin i n < if a i + c@ q <> else 0 then while
      a i + c@ [char] \ = if i 1+ to i then  i 1+ to i
   repeat i ;
\ The first `,` or the closing paren at this depth, from i. (No locals declared inside a
\ loop: Lugforth does not take them.)
variable depth   variable char-here
: arg-end ( a n i -- i' )   {: a n i :}
   0 depth !
   begin i n < while
      a i + c@ char-here !
      char-here @ 34 = char-here @ 39 = or if a n i 1+ char-here @ quote-end to i else
         char-here @ [char] ( = char-here @ [char] { = or if 1 depth +! then
         char-here @ [char] ) = char-here @ [char] } = or if
            depth @ 0= if i exit then  -1 depth +! then
         char-here @ [char] , = depth @ 0= and if i exit then
      then
      i 1+ to i
   repeat n ;
\ The closing paren of the entry, from i: commas do not stop here.
: entry-end ( a n i -- i' )   {: a n i :}
   begin  a n i arg-end to i
      i n < if a i + c@ [char] , = else 0 then
   while i 1+ to i repeat i ;

: unquote ( a n -- a' n' )
   trim over c@ 34 = if 2 - swap 1+ swap then ;

\ one `X("name", NAME, code)`: kind is XV XL X YV YL or Y, a n what the parens hold
: c-entry ( a n kind-a kind-n -- )   {: a n ka kn :}
   0 {: i :}
   ka kn s" XV" compare 0= ka kn s" YV" compare 0= or if
      a n 0 arg-end 1+ to i  then
   a n i arg-end {: e :}
   a i +  e i -  unquote {: na nn :}
   e 1+ to i
   ka c@ [char] X = if a n i arg-end 1+ to i then
   na nn  a i +  n i - 0 max  trim c-add ;

: ident? ( c -- f )
   dup [char] A >= over [char] Z <= and  over [char] _ = or
   over [char] 0 >= rot [char] 9 <= and or ;
variable ident-start   variable entry-stop
: c-block ( a n -- )   {: a n :}
   0 {: i :}
   begin i n < while
      a i + c@ ident? if
         i ident-start !
         begin i n < if a i + c@ ident? else 0 then while i 1+ to i repeat
         i n < if a i + c@ [char] ( = else 0 then if
            a n i 1+ entry-end entry-stop !
            a i 1+ +   entry-stop @ i 1+ -
            a ident-start @ +   i ident-start @ -   c-entry
            entry-stop @ 1+ to i
         then
      else i 1+ to i then
   repeat ;

\ The lines of `#define NAME`: all those that end with `\`, and one more.
: c-list-of ( file-a file-n define-a define-n list -- )
   this-list !
   {: fa fn da dn :}
   fa fn this-file 2!
   s" common/" {: pa pn :}
   pad pa pn rot swap cmove   fa pad pn + fn cmove
   pad pn fn + slurp-text
   da dn search 0= abort" list not found"
   line-split 2drop
   over {: d0 :}  d0 {: d1 :}
   begin dup while
      line-split  2dup + to d1
      dup if 2dup + 1- c@ [char] \ = else 0 then nip nip
      0= if drop 0 then
   repeat 2drop
   d0 d1 d0 - c-block ;

( ---- C code, one statement per line ---- )
create code-line 400 allot   variable code-len
: code-c ( c -- )   code-len @ 400 < if code-line code-len @ + c!  1 code-len +! else drop then ;
: code-flush ( -- )   code-line code-len @ trim dup if wl else 2drop then  0 code-len ! ;
: write-code ( a n -- )   {: a n :}
   0 code-len !  0 depth !  -1 {: space :}
   n 0 ?do
      a i + c@ char-here !
      char-here @ blank-char?  char-here @ [char] \ = or if
         space 0= if bl code-c -1 to space then
      else
         char-here @ code-c  0 to space
         char-here @ [char] ( = if 1 depth +! then
         char-here @ [char] ) = if -1 depth +! then
         char-here @ [char] ; = char-here @ [char] { = or char-here @ [char] } = or  depth @ 0= and if code-flush -1 to space then
      then
   loop code-flush ;

( ---- The document ---- )
: title ( i table -- )   {: i t :}
   s" ### `" w  i t pair@ w  s" `" w ;
: forth-block ( j -- )
   s" ```forth" wl   f-text pair@ wl   s" ```" wl ;
: c-word ( i j -- )   {: i j :}
   i c-name title
   j 0 < 0= if
      j f-stack pair@ dup if s"  `" w w s" `" w else 2drop then
   then nl-w nl-w
   s" C, `common/" w  i c-file pair@ w  s" `:" wl nl-w
   s" ```c" wl  i c-code pair@ dup if write-code else 2drop s" /* nothing */" wl then
   s" ```" wl nl-w
   j 0 < 0= if
      s" Forth:" wl nl-w  j forth-block nl-w
   then ;

\ The C word of a Forth definition: same name, or (name) for DO and the loops.
create paren-name 40 allot
: parens ( a n -- a' n' )   {: a n :}
   [char] ( paren-name c!  a paren-name 1+ n cmove  [char] ) paren-name n 1+ + c!
   paren-name n 2 + ;
: find-c ( a n -- i )   {: a n :}
   #c @ 0 ?do i c-name pair@ a n same-name? if i unloop exit then loop
   a n parens {: pa pn :}
   #c @ 0 ?do i c-name pair@ pa pn compare 0= if i unloop exit then loop  -1 ;

variable found   \ no locals declared inside the loops below
2variable last-section
: section ( a n -- )
   2dup last-section 2@ compare if
      2dup last-section 2!  s" ## " w wl nl-w
   else 2drop then ;
: both-versions ( limit first -- )
   ?do
      i f-name pair@ find-c found !
      found @ 0 < if 0 else found @ cells c-shown + @ 0= then if
         i f-section pair@ section
         found @ i c-word   -1 found @ cells c-shown + !
      then
   loop ;
: wanted? ( i -- f )   \ a C primitive with no Forth version, but not (DO) and the loops
   dup cells c-list + @ 3 = if drop 0 else c-name pair@ find-forth 0 < then ;
: c-only ( list-lo list-hi -- )   {: lo hi :}
   #c @ 0 ?do
      i cells c-list + @ lo >=  i cells c-list + @ hi <= and if
         i wanted? if i -1 c-word then
      then
   loop ;

: intro ( -- )
   s" # The primitives, in C and in Forth" wl nl-w
   s" A primitive is a word the processor runs as machine code, compiled from" wl
   s" C. For most of them Lugforth also has a version written in Forth, which" wl
   s" says what the word does with simpler words. Both give the same results" wl
   s" (`common/primitives_tests.fs`). Lugforth runs the C one." wl nl-w
   s" In the C code, `tos` is the top of the data stack, `sp` points to the" wl
   s" cell below it, `rp` to the top of the return stack, `ip` to the next" wl
   s" word to run. `DUP` pushes a copy of `tos`, `DROP` pops it, `NIP` removes" wl
   s" the cell under it." wl nl-w
   s" This file is made by `tools/primitives_doc.fs`: do not edit it." wl nl-w ;

: collect ( -- )
   s" common/primitives.fs" forth-file
   s" common/tier2a_forth.fs" forth-file
   s" common/tier2b_forth.fs" forth-file ;
: collect-c ( -- )
   s" tier0_opcodes.h" s" #define TIER0_OPCODE_LIST" 0 c-list-of
   s" tier1_opcodes.h" s" #define TIER1_OPCODE_LIST" 1 c-list-of
   s" tier2_opcodes.h" s" #define TIER2_OPCODE_LIST" 2 c-list-of
   s" tier2_opcodes.h" s" #define DO_LOOP_OPCODE_LIST" 3 c-list-of ;

variable first-loop
: loops ( -- )   \ DO ?DO LOOP +LOOP: the Forth ones are those of boot.fs
   #forth @ first-loop !
   s" common/boot.fs" forth-file
   s" Loops" section
   #forth @ first-loop @ ?do
      i f-name pair@ find-c found !
      found @ 0 < 0= if
         found @ cells c-list + @ 3 = if found @ i c-word then
      then
   loop ;

: document ( -- )
   0 #forth !  0 #c !  0 0 last-section 2!
   s" " section-n ! section-a !
   collect collect-c
   s" docs/en/PRIMITIVES.md" w/o create-file abort" cannot create docs/en/PRIMITIVES.md" to out
   intro
   #forth @ 0 both-versions
   loops
   s" The kernel: only in C" section
   0 0 c-only
   s" Other primitives, only in C" section
   1 2 c-only
   out close-file drop
   ." wrote docs/en/PRIMITIVES.md: " #c @ . ." primitives in C" cr ;

document bye

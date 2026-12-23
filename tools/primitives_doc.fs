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

\ From common/primitives.h, the one source of the primitives, writes:
\   lib/didactic.fs          its FORTH("...") lines (and the Forth of the header words):
\                            lib-needs didactic, and common/primitives_tests.fs
\   docs/en/PRIMITIVES.md    every primitive, its C code and its Forth version side by side
\   docs/fr/PRIMITIVES_fr.md its French twin (the second title of each GROUP)
\ The Forth of the tier 2 words and of DO and the loops runs on the web: it is read from
\ common/tier2a_forth.fs, tier2b_forth.fs and boot.fs.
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
variable #forth
: pair! ( a n i table -- )   swap 2* cells +  2! ;
: pair@ ( i table -- a n )   swap 2* cells +  2@ ;

\ `( n -- n )` right after the name, or nothing; `( F: a -- ) ( -- f )` for floats
: stack-comment ( a n -- a' n' )
   trim 2dup s" ( " starts? 0= if drop 0 exit then
   2dup [char] ) index-of  1+ min ;

: has-semicolon? ( a n -- f )
   begin dup while
      word-split  2dup s" \" compare 0= if 2drop 2drop 0 exit then
      s" ;" compare 0= if 2drop -1 exit then
   repeat 2drop 0 ;

: definition ( start-a end-a -- )
   {: d0 d1 :}
   #forth @ forth-max < 0= abort" too many definitions"
   d0 d1 d0 - word-split 2drop   word-split   {: ra rn na nn :}
   na nn #forth @ f-name pair!
   ra rn stack-comment #forth @ f-stack pair!
   d0 d1 d0 - #forth @ f-text pair!
   1 #forth +! ;

variable def-start
: forth-line ( a n -- )   {: a n :}   \ the lines of one definition follow each other
   def-start @ 0= if a n s" : " starts? if a def-start ! then then
   def-start @ if
      a n has-semicolon? if def-start @  a n +  definition  0 def-start ! then
   then ;
: forth-file ( a n -- )
   slurp-text  0 def-start !
   begin dup while line-split forth-line repeat 2drop ;

( ---- common/primitives.fs: the FORTH lines of the .h, one after the other ---- )
create gen 16384 allot   variable #gen
: gen-add ( a n -- )   \ one line, kept for forth-line too
   dup #gen @ + 1+ 16384 < 0= abort" the Forth definitions are too long"
   dup >r  gen #gen @ +  dup >r  swap cmove  r> r>
   2dup + 10 swap c!   dup 1+ #gen +!   forth-line ;

( ---- The C primitives ---- )
512 constant c-max
create c-name c-max 2* cells allot
create c-code c-max 2* cells allot
create c-group c-max 2* cells allot
create c-list c-max cells allot
variable #c
variable this-list   2variable this-group   2variable this-group-fr
create c-group-fr c-max 2* cells allot
variable french   \ which of the two documents is written

: c-add ( name-a name-n code-a code-n -- )
   #c @ c-max < 0= abort" too many primitives"
   #c @ c-code pair!   #c @ c-name pair!
   this-group 2@ #c @ c-group pair!
   this-group-fr 2@ #c @ c-group-fr pair!
   this-list @ #c @ cells c-list + !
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
: string-arg ( a n -- a' n' )   \ from the first quote to the last one
   trim 2 - 0 max  swap 1+ swap ;
variable ident-start   variable entry-stop
: two-strings ( a n -- a1 n1 a2 n2 )   {: a n :}   \ "one", "two"
   a n trim to n to a
   a 1+ n 1- [char] " index-of {: k :}
   a 1+ k
   a k + 3 +  n k - 3 -  trim string-arg ;   \ after the quote and the comma
: c-item ( a n kind-a kind-n -- )   {: a n ka kn :}
   ka kn s" FORTH" compare 0= if a n string-arg gen-add exit then
   ka kn s" GROUP" compare 0= if
      a n two-strings this-group-fr 2! this-group 2!  exit then
   a n ka kn c-entry ;
: c-block ( a n -- )   {: a n :}
   0 {: i :}
   begin i n < while
      a i + c@ ident? if
         i ident-start !
         begin i n < if a i + c@ ident? else 0 then while i 1+ to i repeat
         i n < if a i + c@ [char] ( = else 0 then if
            a n i 1+ entry-end entry-stop !
            a i 1+ +   entry-stop @ i 1+ -
            a ident-start @ +   i ident-start @ -   c-item
            entry-stop @ 1+ to i
         then
      else i 1+ to i then
   repeat ;

\ The lines of `#define NAME` in the source: all those that end with `\`, and one more.
2variable source
: c-list-of ( define-a define-n list -- )
   this-list !
   {: da dn :}
   source 2@ da dn search 0= abort" list not found"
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
: title ( a n -- )   s" ### `" w  w  s" `" w ;
: group@ ( i -- a n )   french @ if c-group-fr else c-group then pair@ ;
: forth-block ( j -- )
   s" ```forth" wl   f-text pair@ wl   s" ```" wl ;
: c-word ( i j -- )   {: i j :}
   i c-name pair@ title
   j 0 < 0= if
      j f-stack pair@ dup if s"  `" w w s" `" w else 2drop then
   then nl-w nl-w
   s" ```c" wl  i c-code pair@ dup if write-code else 2drop s" /* nothing */" wl then
   s" ```" wl nl-w
   j 0 < 0= if
      french @ if s" Forth :" else s" Forth:" then wl nl-w  j forth-block nl-w
   then ;

\ The Forth of a C primitive: the same name; for (DO) and the loops, the word of boot.fs
\ written in capitals, and only it.
variable first-boot   variable found
create paren-name 40 allot
: parens ( a n -- a' n' )   {: a n :}
   [char] ( paren-name c!  a paren-name 1+ n cmove  [char] ) paren-name n 1+ + c!
   paren-name n 2 + ;
: find-forth ( k -- j )   \ -1 when there is no Forth version
   {: k :}  -1 found !
   k cells c-list + @ 3 = if
      #forth @ first-boot @ ?do
         k c-name pair@  i f-name pair@ parens  compare 0= if i found ! then
      loop
   else
      first-boot @ 0 ?do
         k c-name pair@  i f-name pair@ same-name? if i found ! then
      loop
   then found @ ;

: intro ( -- )
   s" # The primitives, in C and in Forth" wl nl-w
   s" A primitive is a word the processor runs as machine code, compiled from" wl
   s" C. For many of them there is also a version written in Forth, which says" wl
   s" what the word does with simpler words. Both give the same results" wl
   s" (`common/primitives_tests.fs`). Lugforth runs the C one (the web runs" wl
   s" the Forth one of the words about headers and of `DO` and the loops)." wl nl-w
   s" In the C code, `tos` is the top of the data stack, `sp` points to the" wl
   s" cell below it, `rp` to the top of the return stack, `fp` to the top of" wl
   s" the float stack, `ip` to the next word to run. `DUP` pushes a copy of" wl
   s" `tos`, `DROP` pops it, `NIP` removes the cell under it." wl nl-w
   s" `lib-needs didactic` then `primitives-forth` runs the Forth ones (see" wl
   s" the manual)." wl nl-w
   s" This file is made by `tools/primitives_doc.fs` from" wl
   s" `common/primitives.h` and the web's Forth files: do not edit it." wl nl-w ;

2variable last-group
: all-words ( -- )
   0 0 last-group 2!
   #c @ 0 ?do
      i group@ 2dup last-group 2@ compare if
         2dup last-group 2!  s" ## " w wl nl-w
      else 2drop then
      i  i find-forth  c-word
   loop ;

: intro-fr ( -- )
   s" # Les primitives, en C et en Forth" wl nl-w
   s" Une primitive est un mot que le processeur exécute en code machine," wl
   s" compilé depuis du C. Pour beaucoup d'entre elles il y a aussi une" wl
   s" version écrite en Forth, qui dit ce que fait le mot avec des mots plus" wl
   s" simples. Les deux donnent les mêmes résultats" wl
   s" (`common/primitives_tests.fs`). Lugforth exécute celle en C (le web" wl
   s" celle en Forth pour les mots des en-têtes, `DO` et les boucles)." wl nl-w
   s" Dans le code C, `tos` est le sommet de la pile de données, `sp` pointe" wl
   s" sur la cellule en dessous, `rp` sur le sommet de la pile de retour," wl
   s" `fp` sur celui de la pile flottante, `ip` sur le prochain mot à" wl
   s" exécuter. `DUP` empile une copie de `tos`, `DROP` le dépile, `NIP`" wl
   s" retire la cellule qui est dessous." wl nl-w
   s" `lib-needs didactic` puis `primitives-forth` exécute celles en Forth" wl
   s" (voir le manuel)." wl nl-w
   s" Ce fichier est produit par `tools/primitives_doc.fs` à partir de" wl
   s" `common/primitives.h` et des fichiers Forth du web : ne pas le modifier." wl nl-w ;

( ---- lib/didactic.fs: what surrounds the definitions ---- )
create library-text 4096 allot   variable #library
: line, ( "text~" -- )   \ one line of the library, the text up to a ~
   [char] ~ parse  dup >r  library-text #library @ +  swap cmove
   r> #library +!   10 library-text #library @ + c!   1 #library +! ;
line, \ Made by tools/primitives_doc.fs from common/primitives.h: do not edit.~
line, \ The primitives written in Forth, to read them and to run them:~
line, \   lib-needs didactic     then~
line, \   primitives-forth       what is compiled from now on calls the Forth versions~
line, \   see *                  shows one~
line, \   primitives-c           back to the C primitives~
line, \ Words compiled before stay as they were, and DO and the loops stay in C. A Forth~
line, \ version may call the C one of a word that comes after it here. They are much~
line, \ slower than the C: for learning.~
line, ~
line, also lugforth also internals also forth definitions~
line, vocabulary primitives-in-forth~
line, also primitives-in-forth definitions~
line, ~
#library @ constant head-length
line, ~
line, previous definitions~
line, \ The word list of the vocabulary above, to take it out of the search order.~
line, also primitives-in-forth   context @ constant primitives-wid   previous~
line, ~
line, : primitives-forth ( -- )   also  ['] primitives-in-forth execute ;~
line, create order-kept 32 cells allot   variable #order-kept~
line, : primitives-c ( -- )~
line,    get-order  0 #order-kept !~
line,    0 ?do  dup primitives-wid = if drop else~
line,              order-kept #order-kept @ cells + !  1 #order-kept +!  then  loop~
line,    #order-kept @ 0 ?do  order-kept  #order-kept @ 1- i - cells + @  loop~
line,    #order-kept @ set-order ;~
line, previous previous previous~
: copy-file ( a n -- )   slurp-text w ;
: write-library ( -- )
   library-text head-length w
   gen #gen @ w
   nl-w  s" common/tier2a_forth.fs" copy-file  nl-w  s" common/tier2b_forth.fs" copy-file
   library-text head-length +  #library @ head-length -  w ;

: create-out ( a n -- )   w/o create-file abort" cannot create a file" to out ;

: document ( -- )
   0 #forth !  0 #c !  0 #gen !  0 def-start !
   s" common/primitives.h" slurp-text source 2!
   s" #define TIER0_OPCODE_LIST" 0 c-list-of
   s" #define TIER1_OPCODE_LIST" 1 c-list-of
   s" #define TIER2_OPCODE_LIST" 2 c-list-of
   s" #define DO_LOOP_OPCODE_LIST" 3 c-list-of
   s" #define FLOATING_POINT_LIST" 4 c-list-of
   s" common/tier2a_forth.fs" forth-file
   s" common/tier2b_forth.fs" forth-file
   #forth @ first-boot !
   s" common/boot.fs" forth-file
   s" lib/didactic.fs" create-out  write-library  out close-file drop
   0 french !  s" docs/en/PRIMITIVES.md" create-out
   intro all-words
   out close-file drop
   -1 french !  s" docs/fr/PRIMITIVES_fr.md" create-out
   intro-fr all-words
   out close-file drop
   ." wrote lib/didactic.fs, docs/en/PRIMITIVES.md and its French twin: " #c @ . ." primitives" cr ;

document bye

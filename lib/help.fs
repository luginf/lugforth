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

( help NAME, help topics, help TITLE: what the manual says )
\ The manual is one file, MANUAL.md (MANUAL_fr.md when the system speaks French): every chapter,
\ and the table of all the words. It is looked for in $LUGFORTH_DOC; beside lugforth, and in docs/
\ there (a release); in docs/ of the source tree; in ../share/doc/lugforth (make install); in
\ /usr/local/share and /usr/share; in docs/ of the lugforth.lug beside lugforth or installed.
\   help dup            the lines of the tables where dup is the word, and the sections that use it
\   help The stack      a section, by its title; several titles: their list
\   help topics         the chapters
\   help-fr  help-en    the language, until the end of the session (ports/posix/help.fs)

also termios also posix also internals definitions

0 value hp-a   0 value hp-n     ( the manual in memory )
create hp-path 1200 allot   variable hp-path#
: hp+ ( a n -- )   1190 hp-path# @ - min 0 max >r  hp-path hp-path# @ + r@ cmove  r> hp-path# +! ;
: hp-french? ( -- f )   \ what help-fr or help-en chose, else LC_ALL, else LC_MESSAGES, else LANG
   help-lang if help-lang 1 = exit then
   z" LC_ALL" lib-env dup 0= if 2drop z" LC_MESSAGES" lib-env dup 0= if 2drop z" LANG" lib-env then then
   1 > if dup c@ [char] f = swap 1+ c@ [char] r = and else drop 0 then ;
: hp-read ( -- f )   \ the file hp-path in memory
   hp-path hp-path# @ r/o open-file if drop 0 exit then {: h :}
   h file-size throw drop to hp-n   hp-n 1+ allocate throw to hp-a
   hp-a hp-n h read-file throw to hp-n   h close-file drop  hp-n 0> ;
: hp-in? {: a n fr -- f :}   \ in this folder, or its en/ or fr/
   2 0 do
      0 hp-path# !  a n hp+  i if fr if s" fr/" else s" en/" then hp+ then
      fr if s" MANUAL_fr.md" else s" MANUAL.md" then hp+  hp-read if -1 unloop exit then
   loop 0 ;
create hp-dir 1200 allot
: hp-beside? {: b m fr | n -- f :}   \ in the folder b m from that of lugforth
   lib-exe-dir to n  hp-dir n 1000 min cmove   n 0= if 0 exit then
   b hp-dir n + m cmove  hp-dir n m + fr hp-in? ;
: hp-find {: fr -- f :}
   z" LUGFORTH_DOC" lib-env dup if
      dup >r hp-dir swap 1000 min cmove  [char] / hp-dir r@ + c!  hp-dir r> 1+ fr hp-in? if -1 exit then
   else 2drop then
   s" " fr hp-beside? if -1 exit then             s" docs/" fr hp-beside? if -1 exit then
   s" ../../docs/" fr hp-beside? if -1 exit then   s" ../share/doc/lugforth/" fr hp-beside? if -1 exit then
   s" /usr/local/share/doc/lugforth/" fr hp-in? if -1 exit then
   s" /usr/share/doc/lugforth/" fr hp-in? if -1 exit then
   s" lugforth.lug/docs/" fr hp-beside? if -1 exit then
   s" ../lugforth.lug/docs/" fr hp-beside? if -1 exit then   \ the source tree: out/
   s" ../share/lugforth/lugforth.lug/docs/" fr hp-beside? ;
0 value hp-fr      ( true when the manual in memory is the French one )
0 value hp-asked   ( the help-lang it was read for )
: hp-manual? ( -- f )
   hp-n if hp-asked help-lang = if -1 exit then  hp-a free drop  0 to hp-n then
   help-lang to hp-asked
   hp-french? dup to hp-fr  hp-find if -1 exit then
   hp-fr 0= dup to hp-fr  hp-find if -1 exit then   \ the other one rather than nothing
   ." help: MANUAL.md is not found (LUGFORTH_DOC can name its folder): luginf.github.io/lugforth" cr 0 ;

\ ---- colors: the word asked in red (as the words being defined in colorForth), on a terminal or in the
\ console window only: never in a file or a pipe, nor with NO_COLOR or TERM=dumb
: hp-color? ( -- f )
   z" NO_COLOR" lib-env nip if 0 exit then
   form-hook if -1 exit then
   stdout isatty 0= if 0 exit then  z" TERM" lib-env s" dumb" compare 0<> ;
: hp-sgr ( a n -- )   hp-color? if 27 emit [char] [ emit type [char] m emit else 2drop then ;
: hp-red ( -- )   s" 1;31" hp-sgr ;     : hp-bold ( -- )   s" 1" hp-sgr ;
: hp-inverse ( -- )   s" 7" hp-sgr ;    : hp-italic ( -- )   s" 3" hp-sgr ;
: hp-plain ( -- )   s" 0" hp-sgr ;

\ ---- lines
0 value hl-a   0 value hl-n     ( what is left to read )
0 value hc-a   0 value hc-n     ( the current line )
0 value hp-code                 ( between two ``` )
: hp-start ( -- )   hp-a to hl-a hp-n to hl-n  0 to hp-code ;
: hp-line ( -- f )   \ the next line in hc-a hc-n
   hl-n 0= if 0 exit then
   hl-a to hc-a  hl-a hl-n s\" \n" search if drop hl-a - to hc-n else 2drop hl-n to hc-n then
   hc-n 1+ hl-n min dup +to hl-a negate +to hl-n
   hc-n 3 >= if hc-a 3 s" ```" compare 0= if hp-code 0= to hp-code then then  -1 ;
: hp-level ( -- k )   \ the depth of the title in the current line, 0 when it is not one
   hp-code if 0 exit then
   0 begin dup hc-n < if dup hc-a + c@ [char] # = else 0 then while 1+ repeat
   dup if dup hc-n < if dup hc-a + c@ bl <> else -1 then if drop 0 then then ;
: hp-title ( -- a n )   hc-a hc-n hp-level 1+ /string ;
: hp-low ( c -- c )   dup [char] A [char] Z 1+ within if 32 + then ;
: hp-same? {: a n b m -- f :}   \ the same text, capitals or not
   n m <> if 0 exit then  n 0 ?do a i + c@ hp-low b i + c@ hp-low <> if 0 unloop exit then loop -1 ;
: hp-holds? {: a n b m -- f :}
   n m - 1+ 0 max 0 ?do a i + m b m hp-same? if -1 unloop exit then loop 0 ;
variable hp-col   variable hp-ticks   \ hp-ticks: true to leave the ` around the code
: hp-out {: a n | k -- :}   \ text wrapped at 72, without the ` of Markdown, \| as |
   begin n while
      0 to k  begin k n < if a k + c@ bl <> else 0 then while 1 +to k repeat
      hp-col @ k + 72 > if cr 4 spaces 4 hp-col ! then
      k 0 ?do a i + c@ dup [char] ` =  hp-ticks @ 0= and if drop else
         dup [char] \ = i 1+ k < and if a i 1+ + c@ [char] | = if drop else emit then else emit then then loop
      k if space then  k 1+ hp-col +!  k 1+ n min dup +to a negate +to n
   repeat ;

\ ---- the tables: | `name` | ( stack ) | what it does | ...
: hp-cell {: a n | k -- a2 n2 a k :}   \ the first cell of a row, over what follows it; \| is a character
   begin k n < if a k + c@ [char] | = if k if a k + 1- c@ [char] \ <> else -1 then else 0 then 0= else 0 then while 1 +to k repeat
   a n k 1+ n min /string  a k ;
: hp-trim ( a n -- a2 n2 )
   begin dup if over c@ bl = else 0 then while 1 /string repeat
   begin dup if 2dup + 1- c@ bl = else 0 then while 1- repeat ;
: hp-bare {: a n | b k -- b k :}   \ a name as the tables write it: | is \|
   n 2* allocate throw to b
   n 0 ?do a i + c@ dup [char] | = if [char] \ b k + c! 1 +to k then b k + c! 1 +to k loop  b k ;
: hp-to-blank ( a n -- a n2 )   2dup s"  " search if nip - else 2drop then ;
: hp-names? {: a n b m | s -- f :}   \ is b m one of the `names` of the cell a n ?
   begin a n s" `" search 0= if 2drop 0 exit then  1 /string to n to a
      a n s" `" search 0= if 2drop 0 exit then  drop a - to s
      a s b m hp-same? if -1 exit then
      \ a word with a stack effect or a name after it, in one pair of ` `
      a s hp-to-blank b m hp-same? if -1 exit then
      a n s 1+ /string to n to a
   again ;
2variable hp-word   2variable hp-key   2variable hp-head   variable hp-hits
: hp-row ( -- )   \ shows the current line of a table
   1 hp-hits +!  0 hp-col !  0 hp-ticks !
   hc-a hc-n 1 /string hp-cell hp-trim hp-red hp-out hp-plain
   hp-cell hp-trim 2dup s" `" hp-holds? 0= over 0<> and if cr 4 spaces 4 hp-col ! then hp-out  cr 4 spaces 4 hp-col !
   -1 hp-ticks !
   begin dup while hp-cell hp-trim
      2dup s" P W" hp-same? >r 2dup s" P -" hp-same? r> or >r 2dup s" - W" hp-same? r> or if 2drop else hp-out then
   repeat 2drop
   ." (" hp-head 2@ type ." )" cr ;
: hp-tables ( -- )
   hp-start  s" " hp-head 2!
   begin hp-line while
      hp-level if hp-title hp-head 2! then
      hc-n 3 > if hc-a 3 s" | `" compare 0= if
         hc-a hc-n 1 /string hp-cell 2swap 2drop hp-key 2@ hp-names? if hp-row then
      then then
   repeat ;
\ ---- the sections that use the word, out of the tables
variable hp-told   variable hp-seen
: hp-tell ( -- )   \ the title of a section, once
   hp-seen @ if exit then  -1 hp-seen !
   hp-told @ 0= if
      hp-inverse hp-fr if ." À lire :" 9 else ." Read more:" 11 then hp-col !  hp-plain space hp-italic
   else ." ; " 2 hp-col +! then  1 hp-told +!
   hp-told @ 1 > hp-col @ hp-head 2@ nip + 72 > and if cr 4 spaces 4 hp-col ! then
   ." help " hp-head 2@ type  hp-head 2@ nip 5 + hp-col +! ;
: hp-more ( -- )
   hp-start  0 hp-told !  -1 hp-seen !
   s" `" pad swap cmove  hp-word 2@ pad 1+ swap cmove  [char] ` pad hp-word 2@ nip 1+ + c!
   s" \ " pad 100 + swap cmove  hp-word 2@ pad 102 + swap cmove  bl pad hp-word 2@ nip 102 + + c!
   pad 200 over + swap do i c@ hp-low i c! loop   \ the manual writes the words in small letters
   begin hp-line  hp-told @ 8 < and while
      hp-level if hp-title hp-head 2!  hp-level 1 = hp-seen ! else
         hc-n 0> if hc-a c@ [char] | <> if
            \ `name` in the text, or an example with the comment: \ name ...
            hc-a hc-n pad hp-word 2@ nip 2 + search nip nip
            hc-a hc-n pad 100 + hp-word 2@ nip 3 + search nip nip or if hp-tell then
         then then
      then
   repeat
   hp-told @ if hp-plain cr then ;

\ ---- the sections
: hp-show ( -- )   \ the section whose title is the current line, up to the next title as high
   hp-level {: lv :}  hp-bold hp-title type hp-plain cr
   begin hp-line while
      hp-level dup 0<> swap lv > 0= and if exit then
      hc-a hc-n 3 min s" ```" compare 0=  hc-a hc-n 2 min s" ![" compare 0= or 0= if hc-a hc-n type cr then
   repeat ;
: hp-titles ( a n xt -- k )   \ xt ( a n title n -- f ) chooses; how many, and hp-head the last one
   {: a n xt | k -- k :}  hp-start
   begin hp-line while
      hp-level if a n hp-title xt execute if 1 +to k  hc-a hc-n hp-head 2! then then
   repeat k ;
: hp-list {: a n -- :}   \ the titles that hold a n
   hp-start begin hp-line while
      hp-level if hp-title a n hp-holds? if ."   help " hp-title type cr then then
   repeat ;
: hp-go ( -- )   \ to the title kept by hp-titles
   hp-start begin hp-line while hc-a hp-head 2@ drop = if hp-show exit then repeat ;
: hp-in-title? ( a n title n -- f )   2swap hp-holds? ;
: hp-section? {: a n -- f :}   \ shows the section of that title, or the titles that hold it
   a n ['] hp-same? hp-titles if hp-go -1 exit then
   a n ['] hp-in-title? hp-titles dup 0= if exit then
   1 = if hp-go else hp-fr if ." Plusieurs sections :" else ." Several sections:" then cr a n hp-list then -1 ;
: hp-topics ( -- )
   hp-start begin hp-line while
      hp-level dup 1 = if hp-title cr hp-bold type hp-plain cr then
      2 = if hp-title s" vocabulary" hp-holds?  hp-title s" vocabulaire `" hp-holds? or 0= if ."   help " hp-title type cr then then
   repeat ;
: hp-rest {: a n -- a n2 :}   \ the name and what follows it on the line: a title has blanks
   source + {: e :}  a source drop e 1+ within if a e a - hp-trim else a n then ;
: hp-used ( -- )   source nip >in ! ;   \ the whole line was a title
: help-show ( a n -- )
   hp-manual? 0= if 2drop exit then
   2dup s" topics" hp-same? if 2drop hp-topics exit then
   2dup hp-rest {: a n b m :}   n 60 > if exit then
   m n > if b m ['] hp-same? hp-titles if hp-go hp-used exit then then
   a n hp-word 2!  hp-word 2@ hp-bare hp-key 2!  0 hp-hits !  hp-tables
   hp-hits @ if hp-more exit then
   b m hp-section? if hp-used exit then
   a n hp-section? 0= if
      hp-fr if ." Le manuel n'a pas " hp-word 2@ type ."  (help topics : ses chapitres)"
      else ." The manual does not have " hp-word 2@ type ."  (help topics: its chapters)" then cr then ;
' help-show is help-for
previous previous previous definitions

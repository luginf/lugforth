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

\ Tests of the RPN calculator engine rpn.fs and of the terminal front end:
\   lugforth examples/utils/rpn/rpn_tests.fs   (the output ends with PASS)
\ Both files are read line by line and each line evaluated with the layers of
\ Lugforth off (layers-base): they use the words of the Forth 2012 standard
\ only, so any front end can reuse them, and so does gforth.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;
: t$ ( a n a n -- )   \ two strings the same
  1 tn +!  2over 2over compare if
    ." FAIL test " tn @ . ." got [" 2over type ." ] expected [" 2dup type ." ]" cr  1 tfail +!
  then 2drop 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/utils/rpn/" path-buf swap move  path-buf 19 + r@ move
   path-buf r@ 19 + r/o open-file 0= if r> drop exit then drop
   path-buf 19 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
: rpn-no-run ;   \ rpn_console.fs loads without running
s" rpn.fs" ' load-standard catch
s" rpn_font.fs" ' load-standard catch
s" rpn_pad.fs" ' load-standard catch
s" rpn_console.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=  0 t=  0 t=  0 t=   \ 1 to 4: the engine, the font, the keys and the console loaded with the standard words only

: ev ( a n -- )   rpn-eval ;
: top$ ( -- a n )   1 level$ ;
: msg? ( a n -- )   msg$ t$ ;

( ---- Numbers as text ---- )
rpn-reset
s" 7" ev   top$ s" 7" t$
s" 0.5" ev  top$ s" 0.5" t$
s" -2.25" ev  top$ s" -2.25" t$
s" 0" ev  top$ s" 0" t$
s" 123456" ev  top$ s" 123456" t$
s" 0.0001" ev  top$ s" 0.0001" t$
s" 0.00001" ev  top$ s" 1e-5" t$
s" 1000000" ev  top$ s" 1e6" t$
s" 1.5e10" ev  top$ s" 1.5e10" t$
s" 0.333333333" ev  top$ s" 0.333333" t$
rpn-depth @ 10 t=   2 level$ s" 1.5e10" t$   100 level$ s" " t$   0 level$ s" " t$

( ---- Stack words ---- )
rpn-clear  rpn-depth @ 0 t=
s" 1 2 3" ev  rpn-depth @ 3 t=
s" swap" ev  top$ s" 2" t$  2 level$ s" 3" t$
s" drop" ev  rpn-depth @ 2 t=  top$ s" 3" t$
s" dup" ev  rpn-depth @ 3 t=
s" over" ev  rpn-depth @ 4 t=  top$ s" 3" t$
s" clear 1 2 3" ev  s" rot" ev  rpn-depth @ 3 t=  top$ s" 1" t$   1 level$ s" 1" t$   2 level$ s" 3" t$   3 level$ s" 2" t$
s" clear 1 2" ev  s" rot" ev  rpn-depth @ 2 t=
s" clear" ev  rpn-depth @ 0 t=
s" drop" ev  s" empty" msg?  rpn-depth @ 0 t=
s" 1 swap" ev  s" not enough numbers" msg?  rpn-depth @ 1 t=

( ---- The operations ---- )
rpn-clear
s" 3 4 +" ev  top$ s" 7" t$   s" 2 *" ev  top$ s" 14" t$
s" 4 -" ev  top$ s" 10" t$   s" 4 /" ev  top$ s" 2.5" t$
s" 2 3 ^" ev  top$ s" 8" t$
s" 9 sqrt" ev  top$ s" 3" t$   s" neg" ev  top$ s" -3" t$   s" abs" ev  top$ s" 3" t$
s" sqr" ev  top$ s" 9" t$   s" 4 inv" ev  top$ s" 0.25" t$
s" 7 3 min" ev  top$ s" 3" t$   s" 7 3 max" ev  top$ s" 7" t$
s" 2.5 floor" ev  top$ s" 2" t$   s" 2.5 round" ev  top$ s" 3" t$
\ round is the calculator's (a half away from zero), not FROUND (a tie to the even)
rpn-clear  s" 3.5 round" ev  top$ s" 4" t$   s" 2.5 neg round" ev  top$ s" -3" t$   s" 2.4 round" ev  top$ s" 2" t$  rpn-clear
s" pi" ev  top$ s" 3.14159" t$
s" 0 sin" ev  top$ s" 0" t$   s" 0 cos" ev  top$ s" 1" t$
s" 1 exp ln" ev  top$ s" 1" t$   s" 100 log" ev  top$ s" 2" t$   s" 2 10^" ev  top$ s" 100" t$
s" SQRT" ev  top$ s" 10" t$       \ the case of a name does not matter

( ---- Errors leave the stack as it was ---- )
rpn-clear
s" 5 0 /" ev  s" math error" msg?  rpn-depth @ 2 t=  top$ s" 0" t$  2 level$ s" 5" t$
rpn-clear  s" -4 sqrt" ev  s" math error" msg?  rpn-depth @ 1 t=  top$ s" -4" t$
s" foo" ev  s" unknown word" msg?  rpn-depth @ 1 t=
s" 1 2 frob 3" ev  rpn-depth @ 3 t=     \ it stops at the first word it cannot do
rpn-clear  s" +" ev  s" not enough numbers" msg?  s" 1 +" ev  rpn-depth @ 1 t=
rpn-clear  16 0 do s" 1" ev loop  rpn-depth @ 16 t=  s" 2" ev  s" stack full" msg?  rpn-depth @ 16 t=

( ---- Typing, as on the keys ---- )
rpn-clear
char 1 rpn-key char 2 rpn-key  entry$ s" 12" t$
char . rpn-key char 5 rpn-key char . rpn-key  entry$ s" 12.5" t$   \ a second point does nothing
rpn-back  entry$ s" 12." t$   rpn-back rpn-back rpn-back  entry$ s" _" t$   rpn-back
char . rpn-key  entry$ s" 0." t$   char 5 rpn-key  rpn-enter  rpn-depth @ 1 t=  top$ s" 0.5" t$
char 3 rpn-key char * rpn-key  top$ s" 1.5" t$   \ an operation pushes what is typed first
char 4 rpn-key bl rpn-key  char 2 rpn-key char + rpn-key  top$ s" 6" t$
char s rpn-key  top$ s" 1.5" t$   char n rpn-key  top$ s" -1.5" t$
char u rpn-key  rpn-depth @ 3 t=   char d rpn-key  char c rpn-key  rpn-depth @ 0 t=
rpn-enter  rpn-depth @ 0 t=      \ nothing typed, nothing pushed
rpn-return  s" empty" msg?  rpn-depth @ 0 t=
char 5 rpn-key  rpn-return  rpn-depth @ 1 t=  top$ s" 5" t$   \ typed: it pushes
rpn-return  rpn-depth @ 2 t=  top$ s" 5" t$  2 level$ s" 5" t$   \ nothing typed: it duplicates
char 7 rpn-key  bl rpn-key  rpn-depth @ 3 t=  top$ s" 7" t$   \ the space is Enter too
rpn-clear
20 0 do [char] 1 rpn-key loop 5 0 do [char] 2 rpn-key loop  elen @ 20 t=   \ the entry stops at 20

( ---- The history ---- )
rpn-reset  hist# @ 0 t=
s" 3 4 + 2 *" ev  hist# @ 2 t=
0 hist@ s" 3 4 + = 7" t$   1 hist@ s" 7 2 * = 14" t$   2 hist@ s" " t$
s" 9 sqrt pi" ev  hist# @ 4 t=  2 hist@ s" 9 sqrt = 3" t$  3 hist@ s" pi = 3.14159" t$
s" swap dup" ev  hist# @ 4 t=      \ the words of the stack leave no line
rpn-clear  s" 5 0 /" ev  hist# @ 4 t=    \ nor does an error
hist-clear  hist# @ 0 t=
hist-max 5 + 0 do rpn-clear s" 1 1 +" ev loop  hist# @ hist-max t=   \ the oldest lines go
0 hist@ s" 1 1 + = 2" t$

( ---- A new function ---- )
: f-cube ( f: x -- x^3 )   fdup fdup f* f* ;
ops @ 
s" cube" ' f-cube 1 rpn-op!  ops @ swap - 1 t=
rpn-reset  s" 3 cube" ev  top$ s" 27" t$  0 hist@ s" 3 cube = 27" t$
ops @ 1- op-name s" cube" t$
s" CUBE" op-find -1 t=  ops @ 1- t=

( ---- The keys of the pad ---- )
rpn-reset  layout-main
nbtn @ 24 t=   0 b-label s" ENTER" t$   1 b-label s" NEG" t$   2 b-label s" SWP" t$   3 b-label s" <-" t$
10 28 hit b-label s" 7" t$     \ the pointer at x 10 y 28 of the pad
44 28 hit -1 t=   200 28 hit -1 t=   10 200 hit -1 t=    \ between two keys, off the pad
s" sqrt" base? -1 t=   s" sin" base? 0 t=   s" SWAP" base? -1 t=
s" 7" btn-of pad-press  entry$ s" 7" t$
s" ENTER" btn-of pad-press  rpn-depth @ 1 t=
s" ENTER" btn-of pad-press  rpn-depth @ 2 t=   top$ s" 7" t$     \ nothing typed: a copy
s" +" btn-of pad-press  top$ s" 14" t$
s" NEG" btn-of pad-press  top$ s" -14" t$
s" 2" btn-of pad-press  s" ENTER" btn-of pad-press  s" SWP" btn-of pad-press  top$ s" -14" t$
s" <-" btn-of pad-press  s" 3" btn-of pad-press  s" <-" btn-of pad-press  entry$ s" _" t$
s" FN" btn-of pad-press
fn-count 17 t=   pages 2 t=             \ the 16 functions of the table with no key, and cube: cube is on the second page
s" C" btn-of 0< 0= -1 t=   s" DRP" btn-of 0< 0= -1 t=   s" ROT" btn-of 0< 0= -1 t=   s" CUBE" btn-of -1 t=   s" HIST" btn-of 2 t=   s" SWP" btn-of -1 t=   \ HIST takes the place of SWP
s" SIN" btn-of 0< 0= -1 t=   s" SQRT" btn-of -1 t=   s" FN" btn-of -1 t=   \ no key of the main pad again
s" C" btn-of b-y@ 20 t=   s" C" btn-of b-x@ 92 t=      \ C under SWP
s" DRP" btn-of b-x@ 138 t=                              \ DRP under <-
s" DRP" btn-of pad-press  rpn-depth @ 1 t=
s" C" btn-of pad-press  rpn-depth @ 0 t=
s" NEXT" btn-of pad-press  fn-page 1 t=   s" CUBE" btn-of 0< 0= -1 t=   s" NEXT" btn-of pad-press  fn-page 0 t=   \ two pages: it comes back
s" HIST" btn-of pad-press  hist-open -1 t=   s" HIST" btn-of pad-press  hist-open 0 t=
s" MAIN" btn-of pad-press  s" FN" btn-of 0< 0= -1 t=   nbtn @ 24 t=   on-fn 0 t=

( ---- The terminal ---- )
rpn-reset
s" 2 3 +" show-line   \ prints; nothing to check but that it runs

tfail @ 0= [if] ." PASS " tn @ . ." tests" cr [else] ." FAILED " tfail @ . cr [then]
bye

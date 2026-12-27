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

\ An RPN calculator: the engine. It draws nothing and prints nothing: the
\ terminal (rpn_console.fs), SDL2 (gfx_rpn.fs) and the ui words (ui_rpn.fs) only
\ show it. Standard words of Forth 2012 (core and floating point) only.
\ The idea and the layout of the keys come from rpn_minos.fs (MINOS2, gforth 1.0)
\ of forth-is-fun (Eric Forgeot, MIT); the code is new.
\
\ How it works, as on a classic RPN calculator: type a number, ENTER (or a
\ space) pushes it. An operation first pushes the number being typed, if any,
\ then works on the stack: 3 ENTER 4 +  gives 7.
\
\ The functions are a table, to be extended with rpn-op!:
\     : cube ( f: x -- x^3 )  fdup fdup f* f* ;
\     s" cube" ' cube 1 rpn-op!
\ the kind is 0 for a constant, 1 for a function of one number, 2 for two
\ numbers (a b -- r), 3 for a word that works on the calculator's own stack
\ (swap, dup...). Every front end then shows the new function (the buttons
\ of the windows, the list of the console).
\ Floats are those of the system: about 15 digits on gforth and on a 64-bit
\ Lugforth, 7 where its floats are single (the web, the boards). Six are shown.

16 constant levels#        \ the depth of the stack
200 constant hist-max      \ the operations remembered: raise it for a longer history
64 constant hist-width     \ the longest line of the history
64 constant ops#           \ the functions the table can hold
12 constant opname#        \ the longest name of a function

create stk levels# floats allot
variable rpn-depth
create ebuf 24 allot       \ the number being typed
variable elen

( ---- Messages ---- )
create mbuf 48 allot   variable mlen
: msg! ( a n -- )   48 min dup mlen !  mbuf swap move ;
: msg$ ( -- a n )   mbuf mlen @ ;
: msg-clear ( -- )   0 mlen ! ;

( ---- Numbers as text: six digits, no useless zeros ---- )
\ the round of a calculator: a half goes away from zero (2.5 gives 3, -2.5 -3), as the RND of HP
\ calculators; FROUND, the standard word, gives the even integer of a tie (2.5 gives 2)
: f-round ( f: a -- b )
   fdup f0< dup if fnegate then >r
   fdup floor fswap fover f-  0.5e f< 0= if 1e f+ then
   r> if fnegate then ;
create fbuf 40 allot   variable flen
: fc+ ( c -- )   fbuf flen @ + c!  1 flen +! ;
create dg 8 allot
variable fe
fvariable fx
: p10 ( k -- ) ( f: -- 10 to the 2^k )
   case 0 of 10e endof 1 of 100e endof 2 of 1e4 endof 3 of 1e8 endof
        4 of 1e16 endof 5 of 1e32 endof endcase ;
: norm ( f: a -- )   \ fx = a scaled into 1 to 10, fe its power of ten
   fx f!  0 fe !
   fx f@ 10e f< 0= if
      6 0 do  5 i - dup p10  fx f@ fover f< 0= if
            fx f@ fswap f/ fx f!  1 swap lshift fe +!
         else fdrop drop then
      loop
   else  fx f@ 1e f< if
      6 0 do  5 i - dup p10  fx f@ fover f*  10e f< if
            fx f@ fswap f* fx f!  1 swap lshift negate fe +!
         else fdrop drop then
      loop
   then then ;
: mantissa ( -- )   \ the six digits in dg, the power in fe
   fx f@ 1e5 f* f-round f>d drop
   dup 999999 > if drop 100000 1 fe +! then
   dup 100000 < if drop 100000 then
   0 <# # # # # # # #> dg swap move ;
: kept ( -- k )   6 begin dup 1 > if dg over 1- + c@ [char] 0 = else 0 then while 1- repeat ;
: dgc+ ( j -- )   dg + c@ fc+ ;
: zeros ( n -- )   0 ?do [char] 0 fc+ loop ;
: digs ( to from -- )   ?do i dgc+ loop ;
variable kk
: plain ( -- )
   fe @ 0< if
      [char] 0 fc+ [char] . fc+  fe @ negate 1- zeros  kk @ 0 digs
   else
      fe @ 1+ kk @ over > if   \ more digits than the integer part: a point inside
         dup 0 digs [char] . fc+  kk @ swap digs
      else
         kk @ 0 digs  kk @ - zeros
      then
   then ;
: scientific ( -- )
   0 dgc+  kk @ 1 > if [char] . fc+ kk @ 1 digs then
   [char] e fc+  fe @ 0< if [char] - fc+ then
   fe @ abs s>d <# #s #> 0 ?do dup i + c@ fc+ loop drop ;
: fnum$ ( f: r -- a n )
   0 flen !
   fdup f0< if [char] - fc+ then  fabs
   fdup 1e-30 f< if fdrop [char] 0 fc+ fbuf flen @ exit then
   norm mantissa kept kk !
   fe @ -5 > fe @ 6 < and if plain else scientific then
   fbuf flen @ ;

( ---- The stack ---- )
: >stk ( f: r -- f )   \ false, and the message, when the stack is full
   rpn-depth @ levels# = if fdrop s" stack full" msg! 0 exit then
   stk rpn-depth @ floats + f!  1 rpn-depth +!  -1 ;
: stk> ( f: -- r )   -1 rpn-depth +!  stk rpn-depth @ floats + f@ ;
: level ( n -- ) ( f: -- r )   \ the nth value from the top, 1 = the top
   negate rpn-depth @ + stk swap floats + f@ ;
: level$ ( n -- a n )   \ as text: nothing when the stack is not that deep
   dup rpn-depth @ > over 1 < or if drop s" " exit then  level fnum$ ;

( ---- History: one line per operation, the oldest dropped at hist-max ---- )
create hist hist-max hist-width * allot
create hlens hist-max cells allot
variable hist#
create hl hist-width allot   variable hll   \ the line being built
: hl-clear ( -- )   0 hll ! ;
: hl+ ( a n -- )   hist-width hll @ - min dup >r  hl hll @ + swap move  r> hll +! ;
: hist-clear ( -- )   0 hist# ! ;
: hist@ ( i -- a n )   \ 0 is the oldest
   dup hist# @ 1- > if drop s" " exit then
   dup hist-width * hist + swap cells hlens + @ ;
: hist-add ( -- )   \ the line built
   hist# @ hist-max = if
      hist hist-width + hist hist-max 1- hist-width * move
      hlens cell+ hlens hist-max 1- cells move
      -1 hist# +!
   then
   hl hist hist# @ hist-width * + hll @ move
   hll @ hlens hist# @ cells + !  1 hist# +! ;

( ---- The table of the functions ---- )
create op-names ops# opname# 1+ * allot   \ a length byte, then the name
create op-xts ops# cells allot
create op-kinds ops# cells allot
variable ops
: op-name ( i -- a n )   opname# 1+ * op-names + count ;
: rpn-op! ( a n xt kind -- )
   ops @ ops# = if 2drop 2drop exit then
   ops @ cells op-kinds + !   ops @ cells op-xts + !
   opname# min ops @ opname# 1+ * op-names + 2dup c! 1+ swap move
   1 ops +! ;
: lower ( c -- c' )   dup [char] A [char] Z 1+ within if 32 + then ;
: same? ( a n b m -- f )   \ the same name, whatever the case
   rot over <> if drop 2drop 0 exit then
   0 ?do over i + c@ lower  over i + c@ lower <> if 2drop 0 unloop exit then loop
   2drop -1 ;
: op-find ( a n -- i true | false )
   ops @ 0 ?do 2dup i op-name same? if 2drop i -1 unloop exit then loop
   2drop 0 ;

( ---- Typing a number ---- )
: type-char ( c -- )   elen @ 19 > if drop exit then   ebuf elen @ + c!  1 elen +! ;
: rpn-digit ( n -- )   [char] 0 + type-char ;
: rpn-point ( -- )
   ebuf elen @ 0 ?do dup i + c@ [char] . = if drop unloop exit then loop drop
   elen @ 0= if [char] 0 type-char then  [char] . type-char ;
: rpn-back ( -- )   elen @ if -1 elen +! then ;
: entry$ ( -- a n )   elen @ if ebuf elen @ else s" _" then ;
: rpn-enter ( -- )   \ pushes what is typed; nothing typed, nothing done
   msg-clear  elen @ 0= if exit then
   ebuf elen @ >float if >stk drop else s" not a number" msg! then  0 elen ! ;
: rpn-return ( -- )   \ the Enter key: pushes what is typed; nothing typed, it duplicates the top (as an HP 48)
   elen @ if rpn-enter exit then
   msg-clear  rpn-depth @ 0= if s" empty" msg! exit then
   1 level >stk drop ;
: rpn-clear ( -- )   0 rpn-depth !  0 elen !  msg-clear ;
: rpn-reset ( -- )   rpn-clear  hist-clear ;

( ---- Applying a function ---- )
fvariable xa   fvariable xb
variable kd                 \ the kind of the function running
: finite? ( f: r -- r ) ( -- f )   fdup fabs 3e38 f< ;
: back-in ( -- )   \ the operands put back after a failure
   kd @ 0> if xa f@ >stk drop then  kd @ 2 = if xb f@ >stk drop then ;
: fn-op ( a n xt kind -- f )
   dup rpn-depth @ > if 2drop 2drop s" not enough numbers" msg! 0 exit then
   kd !  >r
   kd @ 2 = if stk> xb f! stk> xa f! else kd @ 1 = if stk> xa f! then then
   kd @ 0> if xa f@ then  kd @ 2 = if xb f@ then
   r> execute
   finite? 0= if fdrop 2drop back-in s" math error" msg! 0 exit then
   >stk 0= if 2drop back-in 0 exit then
   hl-clear
   kd @ 0> if xa f@ fnum$ hl+ s"  " hl+ then
   kd @ 2 = if xb f@ fnum$ hl+ s"  " hl+ then
   hl+  s"  = " hl+  1 level fnum$ hl+  hist-add -1 ;
: rpn-do ( a n -- f )   \ runs the function of that name
   rpn-enter  msg-clear  2dup op-find 0= if 2drop s" unknown function" msg! 0 exit then
   >r  r@ cells op-kinds + @  r> cells op-xts + @ swap   ( a n xt kind )
   dup 3 = if drop execute 2drop -1 exit then
   fn-op ;

( ---- Stack words ---- )
: w-swap ( -- )   rpn-depth @ 2 < if s" not enough numbers" msg! exit then
   stk> stk> fswap >stk drop >stk drop ;
: w-drop ( -- )   rpn-depth @ 0= if s" empty" msg! exit then   stk> fdrop ;
: w-dup ( -- )   rpn-depth @ 0= if s" empty" msg! exit then   stk> fdup >stk drop >stk drop ;
: w-rot ( -- )   \ ( a b c -- b c a ), as in Forth
   rpn-depth @ 3 < if s" not enough numbers" msg! exit then
   stk> stk> stk> fswap >stk drop fswap >stk drop >stk drop ;
: w-over ( -- )   rpn-depth @ 2 < if s" not enough numbers" msg! exit then
   2 level >stk drop ;

( ---- The functions to start with ---- )
: f-neg ( f: a -- -a )   fnegate ;
: f-inv ( f: a -- 1/a )   1e fswap f/ ;
: f-sqr ( f: a -- a*a )   fdup f* ;
: f-pi ( f: -- pi )   1e fatan 4e f* ;
: f-10^ ( f: a -- 10^a )   10e fswap f** ;

: w-clear ( -- )   rpn-clear ;
: init-ops ( -- )
   0 ops !
   s" +" ['] f+ 2 rpn-op!        s" -" ['] f- 2 rpn-op!
   s" *" ['] f* 2 rpn-op!        s" /" ['] f/ 2 rpn-op!
   s" ^" ['] f** 2 rpn-op!       s" min" ['] fmin 2 rpn-op!
   s" max" ['] fmax 2 rpn-op!
   s" neg" ['] f-neg 1 rpn-op!   s" inv" ['] f-inv 1 rpn-op!
   s" sqr" ['] f-sqr 1 rpn-op!   s" sqrt" ['] fsqrt 1 rpn-op!
   s" abs" ['] fabs 1 rpn-op!    s" floor" ['] floor 1 rpn-op!
   s" round" ['] f-round 1 rpn-op!
   s" sin" ['] fsin 1 rpn-op!    s" cos" ['] fcos 1 rpn-op!
   s" tan" ['] ftan 1 rpn-op!
   s" ln" ['] fln 1 rpn-op!      s" exp" ['] fexp 1 rpn-op!
   s" log" ['] flog 1 rpn-op!    s" 10^" ['] f-10^ 1 rpn-op!
   s" pi" ['] f-pi 0 rpn-op!
   s" swap" ['] w-swap 3 rpn-op! s" drop" ['] w-drop 3 rpn-op!
   s" dup" ['] w-dup 3 rpn-op!   s" over" ['] w-over 3 rpn-op!
   s" rot" ['] w-rot 3 rpn-op!
   s" clear" ['] w-clear 3 rpn-op! ;
init-ops

( ---- Keys: the same for every front end ---- )
create kbuf 1 allot
: rpn-key ( c -- )   \ a character typed; Enter and Backspace are for the front end
   dup [char] 0 [char] 9 1+ within if [char] 0 - rpn-digit exit then
   dup [char] . = over [char] , = or if drop rpn-point exit then
   dup bl = if drop rpn-return exit then
   dup [char] s = if drop s" swap" rpn-do drop exit then
   dup [char] d = if drop s" drop" rpn-do drop exit then
   dup [char] u = if drop s" dup" rpn-do drop exit then
   dup [char] c = if drop s" clear" rpn-do drop exit then
   dup [char] n = if drop s" neg" rpn-do drop exit then
   dup [char] + = over [char] - = or over [char] * = or over [char] / = or
   over [char] ^ = or if kbuf c! kbuf 1 rpn-do drop exit then
   drop ;

( ---- A line of words: numbers and names of functions ---- )
: skip-blanks ( a n -- a' n' )   begin dup while over c@ bl = while 1 /string repeat then ;
: wlen ( a n -- m )   dup 0 ?do over i + c@ bl = if drop drop i unloop exit then loop nip ;
: next-word ( a n -- a' n' b m )   \ the first word of the text, and the rest
   skip-blanks 2dup wlen >r  over r@  2swap r@ /string 2swap  r> drop ;
: eval-word ( b m -- f )   \ a function, or a number to push
   2dup op-find if drop rpn-do exit then
   rpn-enter  2dup >float if >stk nip nip exit then
   2drop s" unknown word" msg! 0 ;
: rpn-eval ( a n -- )   \ "3 4 + 2 *": stops at the first word it cannot do
   msg-clear
   begin  next-word dup 0= if 2drop 2drop exit then
          eval-word 0= if 2drop exit then  again ;

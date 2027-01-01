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

\ The JIT compiles hot words by itself, with the same results:
\   out/posix/lugforth-jit examples/utils/forth2c/jit_tests.fs     (needs cc)
\ A word that forth2c refuses (it prints) stays threaded code and still works.

: sq ( n -- n*n ) dup * ;
: sum-sq ( n -- s ) 0 swap 0 do i sq + loop ;
: shout ( n -- n ) dup 0< if ." negative" cr then ;
: loc ( a b -- n ) {: a b :} a b + a * ;
: qd ( acc x -- acc' ) ?dup if + then ;
: go ( -- n ) 0 3000 0 do 100 sum-sq + loop ;
: use ( -- n ) 0 3000 0 do i shout drop 3 4 loc + 5 i 3 and qd + loop ;

\ a CASE with no default leaves one cell less when nothing matches: refused, and it runs threaded
: kind ( k -- a b ) dup case 0 of drop 10 20 endof 1 of drop 30 40 endof endcase ;
: kinds ( -- n ) 0 3000 0 do i 1 and kind + + loop ;

\ loops count: a word called three times only, its loop does the work
variable turns
: long ( -- ) 100000 0 do i turns +! loop ;
: nested ( -- n ) 0 200 0 do 30 0 ?do i j + 2 pick 1 and + + loop loop ;   \ n pick
also forth2c  -1 jit-sync !  0 jit-delay !  previous    \ a short program: no waiting

variable bad
: check ( got want -- ) <> if 1 bad +! then ;
kinds 150000 check                       \ the CASE with no default, run hot
go 985050000 check                       \ the loop of sum-sq runs 3000 times: hot
use  0 3000 0 do 3 4 loc + 5 i 3 and qd + loop  check   \ same through the compiled words
0 turns !  long long long  turns @ 14999850000 check
nested nested check
\ loops typed outside a definition still work, and do not count for a word
variable out  0 out !  10 0 do i out +! loop  3 3 ?do 1000 out +! loop  out @ 45 check
\ was it compiled? the code field of a colon word changes
also forth2c
: threaded? ( xt -- f ) @ c-colon = ;
' sum-sq threaded? 0 check   ' long threaded? 0 check   ' shout threaded? -1 check
\ cc in the background: the program goes on, and the word is replaced when the library is there
0 jit-sync !
previous
: later ( n -- n ) 3 * 1+ ;
: wait ( -- n ) 0  ms-ticks 10000 + begin  swap 5 later + swap  dup ms-ticks <
   [ also forth2c ] ['] later threaded? 0= [ previous ] or until drop ;
wait 16 mod 0 check
\ the jit works in the middle of a word: here, pad, base and a number being written stay as they were
also forth2c  -1 jit-sync !  previous
: busy ( -- ) 1100 0 do i drop loop ;   : busier ( -- ) 1100 0 do busy loop ;
: apart ( -- f )   \ busy gets hot, and is compiled, between <# and #>
  hex  here >r  s" mark" pad swap cmove   $12ab 0 <# # #   busier   # # #>
  s" 12AB" compare 0=   here r> = and   base @ 16 = and   pad 4 s" mark" compare 0= and  decimal ;
apart -1 check
also forth2c  ' busy threaded? 0 check  previous
also forth2c  ' later threaded? 0 check  previous
\ two ways out with two depths are right Forth: the word must stay threaded (it became a fault once)
: small? ( n -- n true | false ) dup 5 < if drop 0 exit then -1 ;
: smalls ( -- n ) 0 3000 0 do i 7 and small? if + then loop ;
smalls 6750 check   smalls 6750 check
also forth2c  ' small? threaded? -1 check  previous
\ floats, a constant of floats (a DOES> word) and the locals between braces
1.5e fconstant gain   fvariable level
: mix { n } ( F: x -- y ) n s>f gain f* f+ fdup f0< if fnegate then ;
: mixes ( F: -- r ) 0e 3000 0 do i mix 0.5e f* loop ;
mixes level f!  mixes level f@ f= -1 check  fdepth 0 check
also forth2c  ' mix threaded? 0 check  previous
also forth2c jit-count-compiled @ previous
.( words compiled by the JIT: ) dup . cr
0> 0= bad +!
bad @ [if] .( jit tests: FAILED) cr 1 posix sysexit [else] .( PASS jit) cr [then]
bye

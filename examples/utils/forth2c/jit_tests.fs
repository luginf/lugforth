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

\ a CASE with no default leaves one cell less when nothing matches (a path that never runs here)
: kind ( k -- a b ) dup case 0 of drop 10 20 endof 1 of drop 30 40 endof endcase ;
: kinds ( -- n ) 0 3000 0 do i 1 and kind + + loop ;

variable bad
: check ( got want -- ) <> if 1 bad +! then ;
kinds 150000 check                       \ the CASE with no default, run hot
go 985050000 check                       \ the loop of sum-sq runs 3000 times: hot
use  0 3000 0 do 3 4 loc + 5 i 3 and qd + loop  check   \ same through the compiled words
also forth2c jit-count-compiled @ previous
.( words compiled by the JIT: ) dup . cr
0> 0= bad +!
bad @ [if] .( jit tests: FAILED) cr 1 posix sysexit [else] .( PASS jit) cr [then]
bye

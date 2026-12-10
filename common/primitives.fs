\ Copyright 2026 Luginfo10
\ Most definitions come from the common/tier*_forth.fs of µEforth, Copyright 2021 Bradley D. Nelson.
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

\ The primitives written in Forth: what each one of common/tier1_opcodes.h and
\ tier2_opcodes.h does, from the words of the kernel (tier0_opcodes.h) and from those above.
\ Lugforth runs the C ones; this file is the reference (docs/en/PRIMITIVES.md is made from it
\ and from the C by tools/primitives_doc.fs), and common/primitives_tests.fs checks that both
\ give the same results. Loaded over a running Lugforth, in a vocabulary of its own:
\   also lugforth also internals
\   vocabulary primitives-forth   also primitives-forth definitions
\   include common/primitives.fs
\ A definition is `: name ( stack ) ... ;`: the doc tool reads them that way.

( The stacks )
: nip ( a b -- b )   swap drop ;
: rdrop ( r: n -- )   r> r> drop >r ;
: rot ( a b c -- b c a )   >r swap r> swap ;
: -rot ( a b c -- c a b )   swap >r swap r> ;
: ?dup ( n -- n n | 0 )   dup if dup then ;
: 2drop ( a b -- )   drop drop ;
: 2dup ( a b -- a b a b )   over over ;
: 3dup ( a b c -- a b c a b c )   >r 2dup r@ -rot r> ;

( Arithmetic )
: */ ( a b c -- a*b/c )   */mod nip ;
: * ( a b -- a*b )   \ shift and add: the low cell of the product, on overflow too
   0 -rot begin dup while
      dup 1 and if >r swap over + swap r> then
      1 rshift >r dup + r>
   repeat 2drop ;
: /mod ( n d -- rem quot )   1 swap */mod ;
: / ( n d -- quot )   /mod nip ;
: mod ( n d -- rem )   /mod drop ;
: invert ( n -- ~n )   -1 xor ;
: negate ( n -- -n )   invert 1 + ;
: - ( a b -- a-b )   negate + ;
: 1+ ( n -- n+1 )   1 + ;
: 1- ( n -- n-1 )   -1 + ;
: 2* ( n -- n*2 )   dup + ;
: 2/ ( n -- n/2 )   1 arshift ;
: 4* ( n -- n*4 )   2* 2* ;
: 4/ ( n -- n/4 )   2/ 2/ ;

( Comparisons: -1 is true, 0 false )
: < ( a b -- f )   2dup xor 0< if drop 0< else - 0< then ;   \ other signs: a - b may overflow
: > ( a b -- f )   swap < ;
: <= ( a b -- f )   > 0= ;
: >= ( a b -- f )   < 0= ;
: = ( a b -- f )   - 0= ;
: <> ( a b -- f )   = 0= ;
: 0<> ( n -- f )   0= 0= ;
: min ( a b -- n )   2dup < if drop else nip then ;
: max ( a b -- n )   2dup < if nip else drop then ;
: abs ( n -- +n )   dup 0< if negate then ;

( Characters )
: bl ( -- 32 )   32 ;
: nl ( -- 10 )   10 ;

( Memory )
: +! ( n a -- )   swap over @ + swap ! ;
: cell+ ( a -- a' )   cell + ;
: cells ( n -- bytes )   cell * ;
: cell/ ( bytes -- n )   cell / ;
: 2@ ( a -- x1 x2 )   dup cell+ @ swap @ ;
: 2! ( x1 x2 a -- )   swap over ! cell+ ! ;
: cmove ( from to n -- )   0 max 0 ?do over i + c@ over i + c! loop 2drop ;
: cmove> ( from to n -- )   begin dup 0 > while 1- >r over r@ + c@ over r@ + c! r> repeat drop 2drop ;
: fill ( a n ch -- )   swap 0 max 0 ?do 2dup swap i + c! loop 2drop ;
: erase ( a n -- )   0 fill ;
: blank ( a n -- )   bl fill ;

( The system area: 'sys is its address, one cell for each variable )
: 'heap ( -- a )   'sys ;
: current ( -- a )   'sys cell+ ;
: 'context ( -- a )   'sys 2 cells + ;
: 'latestxt ( -- a )   'sys 3 cells + ;
: 'notfound ( -- a )   'sys 4 cells + ;
: 'heap-start ( -- a )   'sys 5 cells + ;
: 'heap-size ( -- a )   'sys 6 cells + ;
: 'stack-cells ( -- a )   'sys 7 cells + ;
: 'boot ( -- a )   'sys 8 cells + ;
: 'boot-size ( -- a )   'sys 9 cells + ;
: 'tib ( -- a )   'sys 10 cells + ;
: #tib ( -- a )   'sys 11 cells + ;
: >in ( -- a )   'sys 12 cells + ;
: state ( -- a )   'sys 13 cells + ;
: base ( -- a )   'sys 14 cells + ;
: 'argc ( -- a )   'sys 15 cells + ;
: 'argv ( -- a )   'sys 16 cells + ;
: 'runner ( -- a )   'sys 17 cells + ;
: 'throw-handler ( -- a )   'sys 18 cells + ;
: context ( -- a )   'context @ cell+ ;
: latestxt ( -- xt )   'latestxt @ ;

( The dictionary and the compiler )
: here ( -- a )   'heap @ ;
: allot ( n -- )   'heap +! ;
: , ( n -- )   here ! cell allot ;
: c, ( ch -- )   here c! 1 allot ;
: [ ( -- )   0 state ! ; immediate
: ] ( -- )   -1 state ! ; immediate
: literal ( n -- )   aliteral ; immediate

\ The words about the headers (>flags, >name...) and aligned, align: the files of µEforth that
\ the web build still compiles.
include tier2a_forth.fs
include tier2b_forth.fs
: fill32 ( a n v -- )   swap >r swap r> 0 ?do 2dup l! 4 + loop 2drop ;   \ 4 bytes each: l!, not !

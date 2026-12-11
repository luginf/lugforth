\ Made by tools/primitives_doc.fs from common/primitives.h: do not edit.
\ The primitives written in Forth, loaded over a running Lugforth in a
\ vocabulary of their own (see common/primitives_tests.fs). The Forth of the
\ words about headers is the one the web runs:

: nip ( a b -- b )   swap drop ;
: rdrop ( r: n -- )   r> r> drop >r ;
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
: rot ( a b c -- b c a )   >r swap r> swap ;
: -rot ( a b c -- c a b )   swap >r swap r> ;
: ?dup ( n -- n n | 0 )   dup if dup then ;
: < ( a b -- f )   2dup xor 0< if drop 0< else - 0< then ;   \ other signs: a - b may overflow
: > ( a b -- f )   swap < ;
: <= ( a b -- f )   > 0= ;
: >= ( a b -- f )   < 0= ;
: = ( a b -- f )   - 0= ;
: <> ( a b -- f )   = 0= ;
: 0<> ( n -- f )   0= 0= ;
: bl ( -- 32 )   32 ;
: nl ( -- 10 )   10 ;
: 1+ ( n -- n+1 )   1 + ;
: 1- ( n -- n-1 )   -1 + ;
: 2* ( n -- n*2 )   dup + ;
: 2/ ( n -- n/2 )   1 arshift ;
: 4* ( n -- n*4 )   2* 2* ;
: 4/ ( n -- n/4 )   2/ 2/ ;
: +! ( n a -- )   swap over @ + swap ! ;
: cell+ ( a -- a' )   cell + ;
: cells ( n -- bytes )   cell * ;
: cell/ ( bytes -- n )   cell / ;
: 2drop ( a b -- )   drop drop ;
: 2dup ( a b -- a b a b )   over over ;
: 3dup ( a b c -- a b c a b c )   >r 2dup r@ -rot r> ;
: 2@ ( a -- x1 x2 )   dup cell+ @ swap @ ;
: 2! ( x1 x2 a -- )   swap over ! cell+ ! ;
: cmove ( from to n -- )   0 max 0 ?do over i + c@ over i + c! loop 2drop ;
: cmove> ( from to n -- )   begin dup 0 > while 1- >r over r@ + c@ over r@ + c! r> repeat drop 2drop ;
: fill ( a n ch -- )   swap 0 max 0 ?do 2dup swap i + c! loop 2drop ;
: erase ( a n -- )   0 fill ;
: blank ( a n -- )   bl fill ;
: min ( a b -- n )   2dup < if drop else nip then ;
: max ( a b -- n )   2dup < if nip else drop then ;
: abs ( n -- +n )   dup 0< if negate then ;
: here ( -- a )   'heap @ ;
: allot ( n -- )   'heap +! ;
: , ( n -- )   here ! cell allot ;
: c, ( ch -- )   here c! 1 allot ;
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
: [ ( -- )   0 state ! ; immediate
: ] ( -- )   -1 state ! ; immediate
: literal ( n -- )   aliteral ; immediate
: FNIP ( F: a b -- b )   fswap fdrop ;
: F> ( F: a b -- ) ( -- f )   fswap f< ;
: F<> ( F: a b -- ) ( -- f )   f= 0= ;
: F<= ( F: a b -- ) ( -- f )   f> 0= ;
: F>= ( F: a b -- ) ( -- f )   f< 0= ;
: F- ( F: a b -- a-b )   fnegate f+ ;
: 1/F ( F: a -- 1/a )   1e fswap f/ ;
: SFLOATS ( n -- bytes )   sfloat * ;
: SFLOAT+ ( a -- a' )   sfloat + ;
: PI ( F: -- pi )   3.14159265359e ;
: FSQRT ( F: r -- sqrt )   \ Newton, 20 steps
   1e 20 0 do fover fover f/ f+ 0.5e f* loop fnip ;

include tier2a_forth.fs
include tier2b_forth.fs

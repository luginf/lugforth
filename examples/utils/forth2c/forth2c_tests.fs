\ forth2c: each word is run as threaded code, compiled, then run again: the same results.
\   out/posix/lugforth examples/utils/forth2c/forth2c_tests.fs        (needs cc)
include forth2c.fs
variable v   create tab 80 allot
: t-arith ( a b -- ... ) 2dup + -rot 2dup - -rot 2dup * -rot 2dup / -rot 2dup mod -rot /mod ;
: t-logic ( a b -- ... ) 2dup and -rot 2dup or -rot 2dup xor -rot 2dup < -rot 2dup u< -rot 2dup max -rot min ;
: t-unary ( a -- ... ) dup negate over abs over invert over 1- rot 2/ -rot swap cells swap 0= ;
: t-stack ( a b c -- ... ) rot over swap -rot nip dup 2dup 2drop ;
: t-if ( n -- m ) dup 0< if negate else 1+ then ;
: t-while ( n -- s ) 0 swap begin dup 0> while tuck + swap 1- repeat drop ;
: t-until ( n -- k ) 0 begin 1+ swap 2/ swap over 0= until nip ;
: t-do ( n -- s ) 0 swap 0 ?do i + loop ;
: t-nest ( n -- s ) 0 swap 0 ?do 5 0 do j i * + loop loop ;
: t-ploop ( -- s ) 0 0 10 do i + -3 +loop ;
: t-leave ( -- s ) 0 100 0 do i + i 10 = if leave then loop ;
: t-unloop ( n -- m ) 100 0 do dup i = if unloop exit then loop negate ;
: t-for ( n -- s ) 0 swap for r@ + next ;
: t-r ( a b -- b a ) >r >r r> r> swap ;
: t-mem ( n -- a b c ) v ! 3 v +! v @ tab c! tab c@ tab ! tab cell+ @ drop tab @ v @ ;
create blk 32 allot
: t-shift ( a n -- ) 2dup lshift -rot 2dup rshift -rot arshift ;
: t-cmp ( a b -- ) 2dup = -rot 2dup <> -rot 2dup <= -rot >= ;
: t-scale ( a -- ) dup 4* swap dup 4/ swap cell/ ;
: t-3dup ( a b c -- ) 3dup + + >r - - r> blk 32 blank blk @ ;
: t-half ( n -- ) blk 16 0 fill dup blk l! dup blk 8 + w! drop blk sl@ blk ul@ blk 8 + sw@ blk 8 + uw@ ;
: t-block ( -- a b c d ) blk 32 erase blk 16 65 fill blk 3 + 4 erase blk blk 20 + 8 cmove blk blk 1+ 6 cmove>
  blk @ blk cell+ @ blk 2 cells + @ blk 3 cells + @ ;
: t-fib ( n -- m ) dup 2 < if drop 1 exit then dup 1- recurse swap 2 - recurse + ;
: square dup * ;
: t-call ( a b -- n ) square swap square + ;
100 value vv   7 constant kk
: t-value ( -- a b ) vv kk * dup to vv vv ;
: t-muldiv ( a b c -- q ) */ ;
: t-?do ( a b -- n ) 0 -rot ?do 1+ loop ;
: t-case ( n -- m ) case 1 of 10 endof 2 of 20 endof dup negate swap endcase ;

: t-loc ( a b -- n ) {: a b :} a b + a * ;
: t-loc2 ( n -- s ) {: n | s :} 0 to s n 0 ?do s i + to s loop s ;
: t-loc3 ( n -- m n ) {: n :} n 1+ +to n n ;
: t-locrec ( n -- m ) {: n :} n 2 < if n exit then n 1- recurse n 2 - recurse + ;
: t-qd ( acc x -- acc' ) ?dup if + then ;
: t-qdloop ( n -- s ) 0 swap 0 ?do i 3 and ?dup if i swap t-qd + then loop ;

\ A case is run when it is read (threaded code) and again once everything is compiled.
create cases 200 cells allot   variable #cases
: results ( i*x d0 -- addr )   \ count, then the cells, kept in the dictionary
  depth 1- swap - here >r dup , 0 ?do , loop r> ;
: run ( a n -- addr ) depth 2 - >r evaluate r> results ;
: t: ( "line" -- )
  nl parse here >r dup , here over allot swap cmove align r>
  dup dup cell+ swap @ run   swap cases #cases @ 2* cells + !  cases #cases @ 2* cells + cell+ !  1 #cases +! ;
variable failures
: same? ( a b -- f )
  over @ over @ <> if 2drop 0 exit then
  dup @ 0 ?do over i 1+ cells + @ over i 1+ cells + @ <> if 2drop unloop 0 exit then loop 2drop -1 ;
: verify ( -- )
  #cases @ 0 ?do
    cases i 2* cells + dup @ dup cell+ swap @ run   swap cell+ @ same? 0= if
      1 failures +!  cases i 2* cells + @ dup cell+ swap @ cr ." differs: " type then
  loop ;

t: 7 2 t-arith
t: -7 2 t-arith
t: 7 -2 t-arith
t: -9223372036854775807 3 t-arith
t: 12 10 t-logic
t: -1 1 t-logic
t: 5 t-unary
t: -9 t-unary
t: 0 t-unary
t: 1 2 3 t-stack
t: -4 t-if
t: 4 t-if
t: 100 t-while
t: 1000000 t-until
t: 100 t-do
t: 0 t-do
t: 6 t-nest
t: t-ploop
t: t-leave
t: 7 t-unloop
t: 700 t-unloop
t: 10 t-for
t: 1 2 t-r
t: 500 t-mem
t: t-block
t: 5 3 t-shift
t: -40 3 t-shift
t: -2 -1 t-cmp
t: 7 7 t-cmp
t: -41 t-scale
t: 9 4 2 t-3dup
t: -2 t-half
t: 100000 t-half
t: 20 t-fib
t: 3 4 t-call
t: 100 to vv t-value
t: 9223372036854775807 3 7 t-muldiv
t: -7 3 2 t-muldiv
t: 10 0 t-?do
t: 5 5 t-?do
t: 1 t-case
t: 2 t-case
t: 3 t-case
t: 3 4 t-loc
t: 100 t-loc2
t: 0 t-loc2
t: 5 t-loc3
t: 15 t-locrec
t: 10 3 t-qd
t: 10 0 t-qd
t: 50 t-qdloop

' 0> @ constant before-0>
compile-c t-arith    compile-c t-logic    compile-c t-unary    compile-c t-stack
compile-c t-if       compile-c t-while    compile-c t-until    compile-c t-do
compile-c t-nest     compile-c t-ploop    compile-c t-leave    compile-c t-unloop
compile-c t-for      compile-c t-r        compile-c t-mem      compile-c t-fib
compile-c t-call     compile-c t-value    compile-c t-muldiv   compile-c t-?do
compile-c t-case     compile-c t-block     compile-c t-shift    compile-c t-cmp
compile-c t-scale    compile-c t-3dup     compile-c t-half     compile-c square     compile-c t-fib
compile-c t-loc      compile-c t-loc2     compile-c t-loc3     compile-c t-locrec
compile-c t-qd       compile-c t-qdloop
verify

\ a fault in compiled code is still a throw
: t-div ( a b -- q ) / ;   compile-c t-div
: t-div0 1 0 t-div drop ;
' t-div0 catch -10 <> [if] 1 failures +! cr ." no throw on a division by zero" [then]

' 0> @ before-0> <> [if] 1 failures +! cr ." a word of the system was replaced" [then]
: t-peek ( a -- x ) @ ;   compile-c t-peek
: t-peek0 0 t-peek drop ;
' t-peek0 catch -9 <> [if] 1 failures +! cr ." no throw on a bad address" [then]

\ what cannot be translated is refused, and the word stays
: t-print ( n -- n ) dup . ;
: t-qdup ( n -- n ) ?dup drop ;
: refused ( "name" -- ) >in @ ' swap >in ! dup @ >r
  ['] compile-c catch 0= if 1 failures +! ." was accepted" then  @ r> <> if 1 failures +! then ;
refused t-print
refused t-qdup
\ a CASE with no default leaves another depth on the path of no match: refused
: t-nodefault ( p -- a n ) dup 3 and case 0 of drop 10 4 endof 1 of drop 20 3 endof endcase ;
refused t-nodefault

cr
failures @ [if] .( forth2c tests: ) failures @ . .( FAILED) cr 1 posix sysexit
[else] .( PASS forth2c, ) #cases @ . .( cases) cr [then]
bye

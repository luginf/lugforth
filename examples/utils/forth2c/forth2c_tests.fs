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
create pair 2 cells allot
: t-2mem ( a b -- c d ) 2dup pair 2! pair @ >r pair cell+ @ >r 2drop pair 2@ r> r> ;
: t-pick ( a b c -- a b c a c ) 2 pick 1 pick ;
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
t: 11 22 t-2mem
t: 1 2 3 t-pick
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
compile-c t-scale    compile-c t-3dup     compile-c t-2mem     compile-c t-pick
compile-c t-half     compile-c square     compile-c t-fib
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

\ ---- the floats: each line is compiled twice, threaded and C, and must give the same bits for
\ every pair of these values (left on the float stack) and the same cells

create fv 1e f, -1e f, 0e f, -0e f, 0.5e f, 3.7e f, -2.25e f, 1e-9 f, 12345.678e f, 1e 0e f/ f, 0e 0e f/ f,
11 constant #fv
: fv@ ( i -- F: r ) floats fv + f@ ;
fvariable f-bits   variable f-sum   variable f-depth   variable f-xt
: f-note ( u -- ) f-sum @ 31 * + f-sum ! ;
: bits ( F: r -- ) ( -- u )   \ one value for all the NaN
  0 f-bits !  fdup fdup f= if f-bits f! f-bits @ else fdrop -77 then ;
: over-all ( xt -- u )   \ the sum of all it leaves, the two depths too
  f-xt !  0 f-sum !  #fv 0 do #fv 0 do
    j fv@ i fv@  depth f-depth !  f-xt @ execute
    depth f-depth @ - dup f-note 0 ?do f-note loop  fdepth f-note
    begin fdepth while bits f-note repeat
  loop loop  f-sum @ ;
create f-line 300 allot
create f-pairs 128 cells allot   variable f-n     \ the threaded twin, then the one for the C
: f: ( "text" -- )
  f-line 300 blank  nl parse >r  f-line 7 + r@ cmove
  s" : ft-a " f-line swap cmove  bl f-line 6 + c!
  f-line r@ 7 + evaluate  latestxt f-pairs f-n @ 2* cells + !
  f-line r> 7 + evaluate  latestxt f-pairs f-n @ 2* 1+ cells + !  1 f-n +! ;
also forth2c also internals
: f-compile ( -- )   \ all of them in one library: one cc
  0 emitting !  f-n @ 0 do 0 rec !  f-pairs i 2* 1+ cells + @ translate drop loop
  1 serial +!  base-path write-c run-cc  -1 install-all !  0 load-c  0 install-all !  clean ;
previous previous
: f-verify ( -- )
  f-compile  f-n @ 0 do
    f-pairs i 2* cells + 2@   ( first second )   1 #cases +!
    2dup @ swap @ = if 1 failures +! cr ." not compiled: case " i . then
    over-all swap over-all <> if 1 failures +! cr ." floats differ: case " i . then
  loop ;

fvariable fcell
create fa 12 sfloats allot   create fb 12 sfloats allot   create fc 12 sfloats allot   create fi 12 cells allot
: f-arrays ( F: a b -- a b )   \ twelve singles in fa and fb, made of the two values, and places in fi
  12 0 do fover i s>f f* fover f+ fa i sfloats + sf!  fdup i 3 - s>f f+ fb i sfloats + sf!
    0e fc i sfloats + sf!  i 5 * 12 mod fi i cells + ! loop ;
: f-sumc ( -- F: r ) 0e 12 0 do 2e f* fc i sfloats + sf@ f+ loop ;
5e fconstant five   5e fvalue fval
f: f+ ;
f: f- ;
f: f* ;
f: f/ ;
f: fdup f+ fnegate ;
f: fnip ;
f: fdrop ;
f: fover ;
f: fswap ;
f: five frot ;
f: 1/f ;
f: f< ;
f: f> ;
f: f= ;
f: f<> ;
f: f<= ;
f: f>= ;
f: f0< f0= ;
f: f>s ;
f: fabs f>s s>f ;
f: fsin fswap fcos ;
f: fsincos ;
f: fatan2 ;
f: fabs f** ;
f: floor fswap fexp ;
f: fabs fln fswap fabs fsqrt ;
f: fmin ;
f: fmax ;
f: pi f* ftan fswap fatan ;
f: fcell f! fcell f@ five f* ;
f: fcell sf! fcell sf@ ;
f: 3 sfloats sfloat+ sfloat + ;
f: 1.5e f* -0.1e f+ five f/ fval f- ;
f: f-arrays fa fb fc 12 v+ f-sumc fa fb fc 12 v- f-sumc ;
f: f-arrays fa fb fc 12 v* f-sumc fa fb fc 12 v/ f-sumc ;
f: f-arrays fa fc 12 fover fover vscale f-sumc fa fb fc 12 fover vaxpy f-sumc ;
f: f-arrays fa fc 12 vsqrt f-sumc fa fc 12 fmin fdup five f+ vclamp f-sumc fc 7 five vfill f-sumc ;
f: f-arrays fa fb 12 vdot fa fi fc 12 vgather f-sumc fb fi fc 12 vscatter+ f-sumc ;
f: f-arrays fa fb fa 12 v+ fa fa fc 12 v* f-sumc fa fc -3 vsqrt f-sumc ;
f: fover fover f< if fswap then f- ;
f: 10 0 do fover i s>f f* f+ loop ;
f: fdup f>s 7 and { k } k 0 ?do five f* loop k s>f f+ ;
f: fdup f0< if fdrop five exit then f+ five ;
\ a word that calls itself with floats, and words that call words
: f-pow ( n F: x -- x^n ) dup 0= if drop fdrop 1e exit then fdup 1- recurse f* ;
: f-len ( F: x y -- r ) fdup f* fswap fdup f* f+ fsqrt ;
f: 5 f-pow fswap 3 f-pow f-len ;
\ create ... does>
: f-table ( "name" -- ) create does> ( i a -- F: r ) swap sfloats + sf@ ;
f-table f-tab  1.5e here sf! 4 allot  2.5e here sf! 4 allot
f: 0 f-tab f* 1 f-tab f+ ;
f-verify
: counter ( "name" -- ) create 0 , does> ( -- n ) dup @ 1+ tuck swap ! ;
counter c1   : t-c1 ( -- a b ) c1 c1 ;   compile-c t-c1
t-c1 2 <> swap 1 <> or c1 3 <> or [if] 1 failures +! cr .( DOES> differs) [then]
\ the locals between braces
: t-brace { a b -- r } a b > if a exit then b 0 ?do i +to a loop a ;
: t-brace2 ( n -- m ) 2* { a } a 1+ { b } a b * ;
9 4 t-brace 3 5 t-brace 7 t-brace2   compile-c t-brace  compile-c t-brace2
7 t-brace2 <> -rot 3 5 t-brace <> swap 9 4 t-brace <> or or [if] 1 failures +! cr .( locals differ) [then]

\ what cannot be translated is refused, and the word stays
: t-print ( n -- n ) dup . ;
: t-qdup ( n -- n ) ?dup drop ;
: refused ( "name" -- ) >in @ ' swap >in ! dup @ >r
  ['] compile-c catch 0= if 1 failures +! ." was accepted" then  @ r> <> if 1 failures +! then ;
: t-fpath ( F: r -- ) fdup f0< if fdrop then ;
refused t-print
refused t-fpath
refused t-qdup
\ a CASE with no default leaves another depth on the path of no match: refused
: t-nodefault ( p -- a n ) dup 3 and case 0 of drop 10 4 endof 1 of drop 20 3 endof endcase ;
refused t-nodefault

cr
failures @ [if] .( forth2c tests: ) failures @ . .( FAILED) cr 1 posix sysexit
[else] .( PASS forth2c, ) #cases @ . .( cases) cr [then]
bye

\ forth2c: the same words timed as threaded code, then compiled.
\   out/posix/lugforth examples/utils/forth2c/bench.fs                (needs cc)
include forth2c.fs
: b-loop ( -- ) 0 300000000 0 do i + loop drop ;
: fib ( n -- m ) dup 2 < if drop 1 exit then dup 1- recurse swap 2 - recurse + ;
: b-fib ( -- ) 32 fib drop ;
variable bv create bc 8 allot
: b-mem ( -- ) 3000000 0 do i bv ! bv @ 3 * 7 / bc c! loop ;
32768 constant size   create flags size allot
: sieve ( -- n )
  flags size erase  0
  size 2 do
    flags i + c@ 0= if
      1+  i dup * size < if  size i dup * do 1 flags i + c! j +loop  then
    then
  loop ;
: b-sieve ( -- ) 200 0 do sieve drop loop ;
: t ( xt -- ) ms-ticks >r execute ms-ticks r> - . ;
: all ( -- ) ['] b-loop t ['] b-fib t ['] b-sieve t ['] b-mem t cr ;
.( primes: ) sieve . cr
.( ms, for DO, fib, sieve, memory. Compiled, gcc removes the loops whose result is not used: DO and memory say nothing) cr
.( threaded: ) all
compile-c b-loop compile-c b-fib compile-c b-sieve compile-c b-mem
.( compiled: ) all
.( primes: ) sieve . cr
bye

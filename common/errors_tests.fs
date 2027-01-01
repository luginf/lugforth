\ Copyright 2026 Luginfo10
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

\ What an error says, and where (common/errors.fs)

e: test-error-where
  internals
  : err-a -9 throw ;
  : err-b 3 0 do err-a loop ;
  : err-c err-b 1 ;
  ' err-c catch explain-throw cr
  out: : invalid memory address (-9) in err-a < err-b < err-c
;e

e: test-error-rethrown   ( evaluate passes an error on: the first place is the one told )
  internals
  : err-a -10 throw ;
  : err-b s" err-a" evaluate 1 ;
  ' err-b catch explain-throw cr
  out: : division by zero (-10) in err-a
;e

e: test-error-recursion   ( a word that calls itself is named once )
  internals
  : err-r ( n -- ) dup 0= if -24 throw then 1- recurse 1 drop ;
  : err-s 5 err-r 1 ;
  ' err-s catch explain-throw cr
  out: : invalid numeric argument (-24) in err-r < err-s
;e

e: test-error-other   ( a throw caught and forgotten is not the place of the next error )
  internals
  : err-a -9 throw ;
  ' err-a catch drop
  777 explain-throw cr
  out: : exception 777
;e

e: test-error-base
  internals
  hex -9 explain-throw cr base @ decimal 16 =assert
  out: : invalid memory address (-9)
;e

e: test-error-abort   ( abort says nothing, abort" has spoken )
  internals
  : err-m -1 abort" no luck" ;
  ' abort catch explain-throw cr
  ' err-m catch explain-throw cr
  out: 
  out: no luck
  out:  in err-m
;e

\ A fault does not run throw: the signal handler notes the place, on Linux (ports/posix/faults.h).
\ Elsewhere, or if the compiler keeps ip out of the registers, it notes nothing.
DEFINED? esp 0= [IF]   \ on an ESP32 a read at 0 is not caught: it stops the program
e: test-error-fault
  internals
  : err-a 0 @ 1 ;
  : err-b err-a 1 ;
  0 fault-trace !
  ' err-b catch drop
  fault-trace @ 0= fault-trace 2 cells + @ return-word ' err-a = or assert
;e
[THEN]

\ The file and its line. The path printed depends on the folder of the tests: only the line is looked at.
DEFINED? included [IF]
e: test-error-line
  internals
  result-used @
  s" including_tests/fails.fs" ' included catch -38 =assert 2drop
  result-used !
  error-line @ 5 =assert
;e
[THEN]

\ A stack that fills up is a throw, not a crash, and Lugforth goes on (ports/posix/faults.h)
\ fault-trace is a primitive only in the kernels that have these guards: elsewhere this would hang.
also internals  ' fault-trace >flags BUILTIN_MARK and  previous [IF]
e: test-endless-recursion
  : err-r recurse 1 ;
  ' err-r catch -5 =assert
  : err-i begin 1 again ;
  ' err-i catch -3 =assert
  : err-f begin 1e again ;
  ' err-f catch -44 =assert
  : err-a dup if 1- recurse 1 drop then ;   \ deep, but it ends
  5000 err-a 0 =assert
;e
[THEN]

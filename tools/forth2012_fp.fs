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

\ The floating point tests of the Forth 2012 suite (src/fp/), left out by
\ tools/forth2012_test.py. Give the folder first, ending with a slash:
\
\   lugforth -e ': fp-dir s" SUITE/src/fp/" ;' -e 'include tools/forth2012_fp.fs'
\
\ Each file must give the number of errors written below: 0, but for three
\ cases that single floats cannot pass (the 32-bit builds, the web). The last line says
\ "forth2012 fp: all pass" or "forth2012 fp: FAILED". The floats of a 64-bit Lugforth on
\ Linux are doubles, as those of gforth: no error is expected there.
\ paranoia.4th is not run: with single floats it hunts for the overflow
\ threshold for minutes.

create fp-name 512 allot
variable fp-len
: fp-file ( a n -- a' n' )   \ the name in the folder fp-dir
   fp-dir dup fp-len ! fp-name swap move
   dup >r fp-name fp-len @ + swap move  r> fp-len +!  fp-name fp-len @ ;

s" ttester.fs" fp-file included

\ Every error goes through ERROR1: the test files set ERROR-XT to their own
\ counter, which calls ERROR1, compiled after this one.
variable fp-errors
: error1 ( a n -- ) 1 fp-errors +! error1 ;
' error1 error-xt !

variable fp-bad
: single-floats? ( -- f )   1 floats 4 = ;
: fp-run ( known a n -- )
   0 fp-errors !  cr ." === " 2dup type cr
   fp-file ['] included catch decimal
   if 2drop drop ." === stopped by an error" cr 1 fp-bad +! exit then
   cr ." === " fp-errors @ dup . ." errors"
   over <> if ."  (expected " . ." )" 1 fp-bad +! else drop then cr ;

0 s" fatan2-test.fs" fp-run
0 s" ieee-arith-test.fs" fp-run
0 s" ieee-fprox-test.fs" fp-run
0 s" fpzero-test.4th" fp-run
0 s" to-float-test.4th" fp-run
\ 1.00000005960464477550e0 lies 1e-19 above a tie between two singles:
\ the double the text is read into rounds it onto the tie, then to even.
single-floats? 1 and s" fpio-test.4th" fp-run
\ d>f f>d of 52 bits, and 1.00005E read as 1.0000499 (a 5e-5 tolerance).
single-floats? 2 and s" ak-fp-test.fth" fp-run

cr fp-bad @ [if] .( forth2012 fp: FAILED) [else] .( forth2012 fp: all pass) [then] cr
bye

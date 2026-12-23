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

( Tests of the threads and their messages, pthreads.fs )

needs ../common/testing.fs
needs pthreads.fs

only forth definitions
vocabulary threads-tests
only forth also threads also threads-tests definitions

variable result
: count-up   0 100000 0 do 1+ loop result ! ;
: test-thread-join
  0 result !  ['] count-up thread join  result @ 100000 =assert ;

: doubler   recv 2* main-thread send ;
: test-send-recv
  ['] doubler thread  21 over send  recv 42 =assert  join ;

: test-me
  me main-thread =assert ;
: who   me main-thread send ;
: test-me-in-thread
  ['] who thread  recv over =assert  join ;

: test-recv?
  recv? 0 =assert
  7 main-thread send  recv? assert 7 =assert  recv? 0 =assert ;

\ more messages than the mailbox holds: the sender waits for the reader
: reader   0 200 0 do recv + loop main-thread send ;
: test-full-mailbox
  ['] reader thread  200 0 do i over send loop  recv 19900 =assert  join ;

\ four threads add a quarter each, at the same time
create workers 4 cells allot
: worker   recv recv 0 -rot do i + loop main-thread send ;
: test-parallel
  4 0 do ['] worker thread workers i cells + ! loop
  4 0 do i 250000 * dup 250000 + workers i cells + @ tuck send send loop
  0 4 0 do recv + loop  499999500000 =assert
  4 0 do workers i cells + @ join loop ;

\ a thread has a float stack of its own and may wait with ms
: floats   1e 2e f+ 10e f* f>s  1 ms  main-thread send ;
: test-floats-ms
  3e  ['] floats thread  recv 30 =assert  join  f>s 3 =assert ;

\ two threads printing between lock and unlock: whole lines
: liner   10 0 do lock ." line" cr unlock loop ;
: test-lock
  20 0 do s" line" expect-type out:cr loop
  ['] liner thread ['] liner thread  join join ;

run-tests

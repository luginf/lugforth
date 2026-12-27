\ Copyright 2021 Bradley D. Nelson
\ Modifications Copyright 2026 Luginfo10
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

( Threads: words running at the same time on several cores, and messages )
\ After the multitasking of the eForth of chochain (github.com/chochain/eforth).
\   thread ( xt -- t )   a new thread runs xt ( -- ), with stacks of its own
\   join ( t -- )        waits for the end of t and frees it
\   me ( -- t )          the thread running, main-thread for the first one
\   send ( x t -- )      puts x in the mailbox of t (waits if it is full)
\   recv ( -- x )        the oldest x of my mailbox (waits for one)
\   recv? ( -- x -1 | 0 )   the same, without waiting
\   lock unlock          one lock for every thread: around a . or a type
\ The threads share the dictionary and the memory. A thread must not compile,
\ change base, nor throw: catch and throw keep their handler in one variable
\ for every thread, so an error in a thread (a division by zero too) ends
\ Lugforth. The words of a thread do not use here; numbers printed by two
\ threads at once mix their digits (the buffer of <# #> is shared): lock.

vocabulary threads   threads definitions
vocabulary thread-parts   \ the words of the inside
only forth also posix also internals also threads also thread-parts
thread-parts definitions

\ Before glibc 2.34 these are in libpthread, which the program need not be linked
\ with: load it for everyone (2 256 or: RTLD_NOW RTLD_GLOBAL). Elsewhere the
\ library has no such name, and the C library has the words.
z" libpthread.so.0" 2 256 or dlopen drop

z" pthread_create" 4 sysfunc pthread_create
z" pthread_join" 2 sysfunc pthread_join
z" pthread_mutex_init" 2 sysfunc pthread_mutex_init
z" pthread_mutex_destroy" 1 sysfunc pthread_mutex_destroy
z" pthread_mutex_lock" 1 sysfunc pthread_mutex_lock
z" pthread_mutex_unlock" 1 sysfunc pthread_mutex_unlock
z" pthread_cond_init" 2 sysfunc pthread_cond_init
z" pthread_cond_destroy" 1 sysfunc pthread_cond_destroy
z" pthread_cond_wait" 2 sysfunc pthread_cond_wait
z" pthread_cond_broadcast" 1 sysfunc pthread_cond_broadcast

also threads definitions previous
1024 value thread-cells   \ the data stack and the return stack of a new thread, in cells
256 value thread-floats   \ its float stack
64 constant mailbox-size  \ the messages waiting for a thread

also thread-parts definitions previous

( C returns an int: sign-extend it before testing it )
: ?pt ( n -- )   sign-extend throw ;

( A thread: its fields, then its mailbox )
: t-field ( n "name" -- n+1 )   create dup cells , 1+ does> @ + ;
0 t-field t.tid  t-field t.xt  t-field t.sp-lo  t-field t.sp-hi  t-field t.next
  t-field t.rs  t-field t.fs  t-field t.code  t-field t.mutex  t-field t.cond
  t-field t.head  t-field t.count  t-field t.box
mailbox-size + cells constant /thread
128 constant /pthread-obj   \ more than a pthread_mutex_t or a pthread_cond_t

: zalloc ( n -- a )   dup malloc dup 0= -59 and throw  tuck swap 0 fill ;
: new-mutex ( -- a )   /pthread-obj zalloc dup 0 pthread_mutex_init ?pt ;
: new-cond ( -- a )   /pthread-obj zalloc dup 0 pthread_cond_init ?pt ;
: new-mailbox ( t -- )   new-mutex over t.mutex !  new-cond swap t.cond ! ;

new-mutex constant list-mutex   \ guards the list of threads
new-mutex constant io-mutex     \ lock unlock

( The list of the threads, to find me by my data stack )
also threads definitions previous
/thread zalloc constant main-thread
also thread-parts definitions previous
main-thread new-mailbox
sp0 main-thread t.sp-lo !   sp0 'stack-cells @ cells + main-thread t.sp-hi !
main-thread main-thread t.next !
: list{ ( -- )   list-mutex pthread_mutex_lock ?pt ;
: }list ( -- )   list-mutex pthread_mutex_unlock ?pt ;
also threads definitions previous
: me ( -- t )
   sp@ >r main-thread list{
   begin dup t.sp-lo @ r@ u> 0= over t.sp-hi @ r@ u> and 0= while
     t.next @ dup main-thread = if }list rdrop exit then
   repeat }list rdrop ;
also thread-parts definitions previous
: link-thread ( t -- )   list{ main-thread t.next @ over t.next !  main-thread t.next ! }list ;
: unlink-thread ( t -- )
   list{ main-thread begin 2dup t.next @ <> while t.next @ repeat
   swap t.next @ swap t.next ! }list ;

( Messages )
: box{ ( t -- t )   dup t.mutex @ pthread_mutex_lock ?pt ;
: }box ( t -- )   dup t.cond @ pthread_cond_broadcast ?pt  t.mutex @ pthread_mutex_unlock ?pt ;
: box-wait ( t -- t )   dup t.cond @ over t.mutex @ pthread_cond_wait ?pt ;
: slot ( t i -- a )   mailbox-size mod cells swap t.box + ;
also threads definitions previous
: send ( x t -- )
   box{ begin dup t.count @ mailbox-size = while box-wait repeat
   tuck dup t.head @ over t.count @ + slot !
   1 over t.count +!  }box ;
also thread-parts definitions previous
: take ( t -- x )   \ the mailbox is locked and holds a message
   dup dup t.head @ slot @ swap
   dup t.head @ 1+ mailbox-size mod over t.head !  -1 swap t.count +! ;
also threads definitions previous
: recv ( -- x )
   me box{ begin dup t.count @ 0= while box-wait repeat
   dup take swap }box ;
: recv? ( -- x -1 | 0 )
   me box{ dup t.count @ if dup take -1 rot else 0 swap then }box ;
: lock ( -- )   io-mutex pthread_mutex_lock ?pt ;
: unlock ( -- )   io-mutex pthread_mutex_unlock ?pt ;

( Starting a thread: forth_run takes a return stack holding ip, fp and sp )
also thread-parts definitions previous
: thread-run ( t -- )   t.xt @ execute ;
also threads definitions previous
: thread ( xt -- t )
   /thread zalloc  tuck t.xt !  dup new-mailbox
   thread-cells cells zalloc over t.sp-lo !
   dup t.sp-lo @ thread-cells cells + over t.sp-hi !
   thread-cells cells zalloc over t.rs !
   thread-floats /float * zalloc over t.fs !
   2 cells zalloc over t.code !
   ['] thread-run over t.code @ !  ['] yield over t.code @ cell+ !
   dup dup t.sp-lo @ cell+ !                   \ the data stack: t, for thread-run
   dup t.rs @ >r
   dup t.code @ r@ cell+ !  dup t.fs @ r@ 2 cells + !  dup t.sp-lo @ cell+ r@ 3 cells + !
   dup link-thread
   dup t.tid 0 'runner @ r> 3 cells + pthread_create sign-extend
   ?dup if >r dup unlink-thread r> throw then ;
: join ( t -- )
   dup t.tid @ 0 pthread_join ?pt
   dup unlink-thread
   dup t.mutex @ dup pthread_mutex_destroy drop sysfree drop
   dup t.cond @ dup pthread_cond_destroy drop sysfree drop
   dup t.sp-lo @ sysfree drop  dup t.rs @ sysfree drop  dup t.fs @ sysfree drop
   dup t.code @ sysfree drop
   sysfree drop ;

only forth definitions

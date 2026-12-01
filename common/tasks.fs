\ Copyright 2021 Bradley D. Nelson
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

( Cooperative Tasks )

vocabulary tasks   tasks definitions also internals

variable task-list

: .tasks   task-list @ begin dup 2 cells - see. @ dup task-list @ = until drop ;

forth definitions tasks also internals

( With main-task alone nothing to switch: a thread of pthreads.fs may wait with ms )
: pause
  task-list @ dup if dup @ <> then 0= if exit then
  rp@ sp@ task-list @ cell+ !
  task-list @ @ task-list !
  task-list @ cell+ @ sp! rp!
;

( Check if there are other tasks. )
: pause? ( -- f ) task-list @ dup @ <> ;

: task ( xt dsz rsz "name" )
   create here >r 0 , 0 , ( link, sp )
   swap here cell+ r@ cell+ ! cells allot
   here r@ cell+ @ ! cells allot
   dup 0= if drop else
     here r@ cell+ @ @ ! ( set rp to point here )
     , postpone pause ['] branch , here 3 cells - ,
   then rdrop ;

: start-task ( t -- )
   task-list @ if
     task-list @ @ over !
     task-list @ !
   else
     dup task-list !
     dup !
   then
;

DEFINED? ms-ticks [IF]
  DEFINED? posix [IF]
    ( POSIX: sleep 1 ms between two pauses, a plain busy wait uses 100% of a CPU )
    also posix
    : ms ( n -- ) ms-ticks >r begin pause 1000 usleep drop ms-ticks r@ - over >= until rdrop drop ;
    previous
  [ELSE]
    DEFINED? pc [IF] also pc [THEN]
    DEFINED? sleep-us [IF]
      ( bare-metal PC: sleep up to 1 ms between two pauses, a busy wait heats the machine )
      : ms ( n -- ) ms-ticks >r begin pause 1000 sleep-us ms-ticks r@ - over >= until rdrop drop ;
    [ELSE]
      : ms ( n -- ) ms-ticks >r begin pause ms-ticks r@ - over >= until rdrop drop ;
    [THEN]
    DEFINED? pc [IF] previous [THEN]
  [THEN]
[THEN]

tasks definitions
0 0 0 task main-task   main-task start-task
only forth definitions

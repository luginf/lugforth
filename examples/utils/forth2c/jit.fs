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

\ jit: compiles the hot words of a program by itself (prototype, Linux 64 bits, needs cc).
\   lugforth examples/utils/forth2c/jit.fs program.fs [arguments]
\ runs program.fs unchanged. Environment: JIT_LIMIT=n calls before a word is compiled (1000),
\ JIT_VERBOSE=1 says what is compiled or refused. See README.md ("The JIT").
\ forth2c.fs is read first. The program is not changed:
\ each colon word defined after this file gets a 5 cell prologue (dolit counter dolit xt jit-tick)
\ that counts its calls. At jit-limit calls the word, and the words it calls, go through forth2c
\ (C, cc -O2, dlopen) and are replaced in place. What forth2c refuses stays threaded code, and
\ is not tried again.

DEFINED? compile-c 0= [if] include forth2c.fs [then]   \ already there in lugforth-jit

also internals also posix also forth2c definitions

8192 constant jit-max
create jit-counts jit-max cells allot   jit-counts jit-max cells erase
variable jit-n
variable jit-limit   1000 jit-limit !
variable jit-count-compiled   0 jit-count-compiled !
variable jit-verbose   0 jit-verbose !
-1 install-all !   \ a callee need not get hot by itself
-1 tolerant !      \ a CASE with no default: the paths that leave the usual depth become a trap

: jit-compile ( xt -- )
  jit-verbose @ 0= quiet !  0 emitting !  records @ >r  ordered @ >r
  dup ['] (compile-c) catch
  if   drop  r> ordered !  r> forget-new  0 emitting !
       jit-verbose @ if ." jit: refused " >name type cr then
  else r> drop r> drop  1 jit-count-compiled +!
       jit-verbose @ if ." jit: compiled " >name type cr else drop then
  then  0 quiet ! ;

: (flush-c) ( -- )
  1 serial +!  base-path  write-c run-cc  0 load-c  clean ;
: done? ( xt -- f ) find-record ?dup if >done + @ 0<> else 0 then ;

\ a word that gets hot waits a while: its callers get hot a little later, and one library for
\ the whole group costs one cc (about 0.3 s) instead of one each. The latest hot word first:
\ a caller is hot after its callees, and it brings them along.
64 constant jit-pend-max
create jit-pend jit-pend-max cells allot   variable jit-pending
variable jit-ticks   variable jit-first   variable jit-window   100000 jit-window !
: jit-try ( xt -- )   \ translates one word (and its callees); a refusal leaves no trace
  0 rec !  records @ >r  ordered @ >r
  ['] translate catch
  if   drop  r> ordered !  r> forget-new  jit-verbose @ if ." jit: refused " cr then
  else drop  r> drop r> drop  then ;
: jit-flush ( -- )   \ all the pending words in one library: one cc
  jit-verbose @ 0= quiet !  0 emitting !  ordered @ >r
  begin jit-pending @ while
    -1 jit-pending +!  jit-pend jit-pending @ cells + @
    dup done? if drop else jit-try then
  repeat
  ordered @ r@ > if
    ['] (flush-c) catch if jit-verbose @ if ." jit: cc failed" cr then else 1 jit-count-compiled +! then
    jit-verbose @ if ordered @ r@ - . ." words compiled" cr then
  then  r> drop  0 quiet ! ;

: jit-tick ( counter xt -- )
  1 jit-ticks +!
  swap dup @ 1+ 2dup swap ! jit-limit @ = if
    drop jit-pending @ jit-pend-max < if
      jit-pending @ 0= if jit-ticks @ jit-first ! then
      jit-pend jit-pending @ cells + !  1 jit-pending +!
    else drop then
  else 2drop then
  jit-pending @ if jit-ticks @ jit-first @ - jit-window @ > if jit-flush then then ;
' jit-tick jit-tick-xt !

: jit-prologue ( -- )   \ at compile time, right after the name is read
  jit-n @ jit-max >= if exit then
  here 1 cells -                          ( xt )
  jit-counts jit-n @ cells + aliteral
  aliteral
  ['] jit-tick ,
  1 jit-n +! ;

also forth definitions also forth2c
: : ( "name" -- ) : jit-prologue ;


\ the environment, then the program named on the command line
: env-n ( z -- n | -1 )   \ a number in the environment, -1 when absent
  lib-getenv ?dup 0= if -1 exit then  z>s 0 0 2swap >number 2drop drop ;
z" JIT_LIMIT" env-n dup 0> [if] jit-limit ! [else] drop [then]
z" JIT_VERBOSE" lib-getenv [if] -1 jit-verbose ! [then]

previous previous previous previous previous definitions

\ the file of the command line is read from the folder where lugforth was started (a relative
\ name given to included would be taken from the folder of this file)

\ run as a script (lugforth jit.fs program.fs): lugforth-jit has the JIT in its boot and runs its program itself
DEFINED? jit-boot 0= [if]
z" getcwd" 2 sysfunc c-getcwd
create jit-prog-path 4200 allot   variable jit-prog#
: jit-prog ( a n -- )
  over c@ [char] / = if included exit then
  jit-prog-path 4000 c-getcwd drop  jit-prog-path z>s nip jit-prog# !
  [char] / jit-prog-path jit-prog# @ + c!  1 jit-prog# +!
  swap jit-prog-path jit-prog# @ + rot  dup >r cmove  r> jit-prog# +!
  jit-prog-path jit-prog# @ included ;
also forth2c
argc 2 > [if] 2 argv jit-prog [then]
previous
[then]

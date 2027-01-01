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
\ JIT_VERBOSE=1 says what is compiled or refused, JIT_SYNC=1 waits for cc instead of running it
\ in the background. See README.md ("The JIT").
\ forth2c.fs is read first. The program is not changed:
\ each colon word defined after this file gets a 5 cell prologue (dolit counter dolit xt jit-tick)
\ that counts its calls, and its loops count too. At jit-limit the word, and the words it calls, go through forth2c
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
0 tolerant !       \ a word whose depth depends on the path ( -- x true | false ) is right Forth: it is refused, never guessed

: jit-compile ( xt -- )
  jit-verbose @ 0= quiet !  0 emitting !  records @ >r  ordered @ >r
  dup ['] (compile-c) catch
  if   drop  r> ordered !  r> forget-new  0 emitting !
       jit-verbose @ if ." jit: refused " >name type cr then
  else r> drop r> drop  1 jit-count-compiled +!
       jit-verbose @ if ." jit: compiled " >name type cr else drop then
  then  0 quiet ! ;

: done? ( xt -- f ) find-record ?dup if >done + @ 0<> else 0 then ;

\ a word that gets hot waits a little (jit-delay, in ms): its callers get hot a little later, and one
\ library for the whole group costs one cc (0.1 to 0.5 s) instead of one each. The latest hot word
\ first: a caller is hot after its callees, and it brings them along.
64 constant jit-pend-max
create jit-pend jit-pend-max cells allot   variable jit-pending   0 jit-pending !
variable jit-delay   20 jit-delay !
variable jit-ticks   0 jit-ticks !
variable jit-first                      \ when the oldest pending word got hot
variable jit-last    0 jit-last !       \ when the clock was last read
variable jit-mask    0 jit-mask !       \ the clock is read when jit-ticks and jit-mask is 0
variable jit-sync    0 jit-sync !       \ -1: the program waits for cc
variable jit-off     0 jit-off !        \ -1: cc failed, nothing more is compiled
variable jit-busy    0 jit-busy !       \ a cc runs in the background
variable jit-serial                     \ the number of its files
variable jit-words                      \ how many words of done-list are in its library

: jit-say ( n a n -- ) jit-verbose @ if ." jit: " rot . type cr else 2drop drop then ;
: jit-fail ( -- ) -1 jit-off !  0 jit-pending !  0 s" (cc failed: nothing more is compiled)" jit-say ;

\ the words refused: their callers are refused at once, without reading them again
1024 constant jit-no-max
create jit-no jit-no-max cells allot   variable jit-no#   0 jit-no# !
: jit-no? ( xt -- f ) jit-no# @ 0 ?do dup jit-no i cells + @ = if drop -1 unloop exit then loop drop 0 ;
: jit-translate ( xt -- rec )
  dup jit-no? if drop s" a word refused before is called" refuse then
  dup >r ['] (translate) catch if
    drop  jit-no# @ jit-no-max < if r@ jit-no jit-no# @ cells + !  1 jit-no# +! then
    rdrop -1 throw
  then rdrop ;
: jit-try ( xt -- )   \ translates one word (and its callees); a refusal leaves no trace
  0 rec !  records @ >r  ordered @ >r
  ['] jit-translate catch
  if   drop  r> ordered !  r> forget-new  jit-verbose @ if ." jit: refused " cr then
  else drop  r> drop r> drop  then ;

: jit-base ( -- )   \ the path of the files of the jit: compile-c may have used another number since
  serial @  jit-serial @ serial !  base-path  serial ! ;
: jit-load ( -- )   \ the library is there: its words replace the threaded ones
  s" .so" path+ s>z RTLD_NOW dlopen  clean  dup 0= throw  lib !
  jit-words @ 0 ?do done-list i cells + @ install loop ;
: jit-install ( -- )
  ['] jit-load catch if jit-fail exit then
  1 jit-count-compiled +!  jit-words @ s" words compiled" jit-say ;

\ cc in the background. The library gets its name once it is whole; the shell then waits for it to be
\ loaded, or for the end of this program, and removes what is left. Its input and outputs are closed:
\ a pipe after this program must not wait for it.
: file, ( a n -- ) path+ cmd,  s" ' " cmd, ;
: run-cc& ( -- )
  0 cmd# !
  s" (" cmd,  cc-flags cmd,  s" .tmp" file,  s" '" cmd,  s" .c" file,  s" -lm" cmd,
  s"  && mv '" cmd,  s" .tmp" file,  s" '" cmd,  s" .so" file,
  s" || : > '" cmd,  s" .bad" file,
  s" ; while kill -0 " cmd,  c-getpid 0 <# #s #> cmd,
  s"  && [ -e '" cmd,  s" .so" file,  s" -o -e '" cmd,  s" .bad" file,  s" ]; do sleep 1; done; rm -f '" cmd,
  s" .c" file,  s" '" cmd,  s" .tmp" file,  s" '" cmd,  s" .so" file,  s" '" cmd,  s" .bad" file,
  s" ) </dev/null >/dev/null 2>&1 &" cmd,
  cmd cmd# @ system ;

: jit-build ( -- )
  1 serial +!  serial @ jit-serial !  ordered @ jit-words !  base-path  write-c
  jit-sync @ if run-cc else run-cc& -1 jit-busy ! then ;
: jit-flush ( -- )   \ all the pending words in one library: one cc
  jit-verbose @ 0= quiet !  0 emitting !  ordered @ >r  ['] jit-translate is translate
  begin jit-pending @ while
    -1 jit-pending +!  jit-pend jit-pending @ cells + @
    dup done? if drop else jit-try then
  repeat  ['] (translate) is translate
  ordered @ r> > if
    ['] jit-build catch if 0 jit-busy !  0 emitting !  jit-fail
    else jit-sync @ if jit-install then then
  then  0 quiet ! ;
: jit-finish ( -- )   \ has the cc of the background ended?
  jit-base
  s" .so" path+ file-exists? if 0 jit-busy !  jit-install exit then
  s" .bad" path+ file-exists? if 0 jit-busy !  s" .bad" path+ delete-file drop  jit-fail then ;

\ The jit works in the middle of any word of the program, which may be filling the dictionary, using
\ pad or writing a number: here (and so pad) goes to a buffer of its own, hld and base are put back.
create jit-room 8192 allot
: jit-apart ( xt -- )
  'heap @ >r  hld @ >r  base @ >r   jit-room 'heap !  decimal
  catch   r> base !  r> hld !  r> 'heap !
  if 0 jit-busy !  0 emitting !  0 quiet !  jit-fail then ;

: jit-poll ( -- )   \ the clock is read at each tick when the ticks are rare, else now and then
  jit-ticks @ jit-mask @ and if exit then
  ms-ticks  dup jit-last @ -  swap jit-last !
  dup 0= if jit-mask @ 2* 1+ 1023 min jit-mask ! then   2 > if 0 jit-mask ! then
  jit-busy @ if ['] jit-finish jit-apart exit then
  jit-pending @ if jit-last @ jit-first @ - jit-delay @ >= if ['] jit-flush jit-apart then then ;

1 62 lshift negate constant jit-queued   \ in a counter: the word was hot, it is not counted any more
: jit-hot ( counter xt -- )
  jit-pending @ jit-pend-max = if 2drop exit then
  swap jit-queued swap !
  jit-off @ if drop exit then
  jit-pending @ 0= if ms-ticks jit-first !  0 jit-mask ! then
  jit-pend jit-pending @ cells + !  1 jit-pending +! ;
: jit-active? ( -- f ) jit-pending @ jit-busy @ or ;
: jit-watch ( -- ) jit-active? if 1 jit-ticks +!  jit-poll then ;

\ Counted enough: the cells that count become a jump over themselves, so that a word that was refused
\ costs no more than that. Not while something waits for the clock: the ticks are what reads it.
: jit-skip ( a -- )   \ a: after the 5 cells
  dup dup 4 cells - !  ['] branch swap 5 cells - ! ;

: jit-tick ( counter xt -- )
  over @ dup 0< if
    drop nip  jit-active? if drop jit-watch exit then
    @ c-colon = if r@ jit-skip then exit then       \ not in a word just replaced by its C
  1+ dup jit-limit @ >= if drop jit-hot else nip swap ! then
  jit-watch ;
' jit-tick jit-tick-xt !

\ A loop counts too, for the word it is in: a word called a few times may do all the work. Five cells
\ before DO (dolit counter dolit xt jit-loop) add 1, and 1 more every 64 turns. Once the word is
\ hot they become a jump too. The run going on stays threaded, the next call is compiled.
: jit-loop ( limit start counter xt -- limit start )
  over @ 0< if 2drop  jit-active? if jit-watch else r@ jit-skip then exit then
  2over - abs 6 rshift 1+ jit-limit @ min  2 pick +!
  over @ jit-limit @ >= if jit-hot else 2drop then
  jit-watch ;
' jit-loop jit-loop-xt !

variable jit-cur   0 jit-cur !   variable jit-counter   \ the word being compiled, and its counter
: jit-prologue ( -- )   \ at compile time, right after the name is read
  0 jit-cur !
  jit-n @ jit-max >= if exit then
  here 1 cells - jit-cur !
  jit-counts jit-n @ cells + jit-counter !
  jit-counter @ aliteral
  jit-cur @ aliteral
  ['] jit-tick ,
  1 jit-n +! ;
: jit-do ( -- )   \ compiles the count of a loop, not in the unnamed word of a loop typed outside a definition
  state @ 0= if exit then   jit-cur @ 0= if exit then
  here jit-cur @ - 0 max-cells cells within 0= if exit then
  jit-counter @ aliteral  jit-cur @ aliteral  ['] jit-loop , ;

\ common/interpret_control.fs knows do and ?do by their address: the new ones take their place there
: jit-ctl ( old new -- )
  ctl-n @ 0 ?do over ctl-table i 2* cells + dup @ rot = if over swap ! else drop then loop 2drop ;

' do constant old-do   ' ?do constant old-?do
also forth definitions also forth2c
: : ( "name" -- ) : jit-prologue ;
: do ( limit start -- ) jit-do postpone do ; immediate
: ?do ( limit start -- ) jit-do postpone ?do ; immediate
old-do ' do jit-ctl   old-?do ' ?do jit-ctl

\ the environment, then the program named on the command line
: env-n ( z -- n | -1 )   \ a number in the environment, -1 when absent
  lib-getenv ?dup 0= if -1 exit then  z>s 0 0 2swap >number 2drop drop ;
z" JIT_LIMIT" env-n dup 0> [if] jit-limit ! [else] drop [then]
z" JIT_VERBOSE" lib-getenv [if] -1 jit-verbose ! [then]
z" JIT_SYNC" lib-getenv [if] -1 jit-sync ! [then]

previous previous previous previous previous definitions

\ the file of the command line is read from the folder where lugforth was started (a relative
\ name given to included would be taken from the folder of this file)

\ run as a script (lugforth jit.fs program.fs): lugforth-jit has the JIT in its boot and runs its program itself
DEFINED? jit-boot 0= [if]
also internals also posix
z" getcwd" 2 sysfunc c-getcwd
create jit-prog-path 4200 allot   variable jit-prog#
: jit-prog ( a n -- )
  over c@ [char] / = if included exit then
  jit-prog-path 4000 c-getcwd drop  jit-prog-path z>s nip jit-prog# !
  [char] / jit-prog-path jit-prog# @ + c!  1 jit-prog# +!
  swap jit-prog-path jit-prog# @ + rot  dup >r cmove  r> jit-prog# +!
  jit-prog-path jit-prog# @ included ;
previous previous
also forth2c
argc 2 > [if] 2 argv jit-prog [then]
previous
[then]

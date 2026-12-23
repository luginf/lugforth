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

\ The rest of the core words of ANS Forth.
: char     parse-name drop c@ ;
: [char]   char lit, , ; immediate
: recurse  latest @ xt-of , ; immediate

\ create: [0] [lit] [data] [branch] [offset] [exit] data; does> changes the offset
: create    parse-name header 0 ,  ['] lit , here 32 + ,  ['] branch , 8 ,  ['] exit , ;
: (does)    r> latest @ xt-of 32 + dup >r - r> ! ;
: does>     ['] (does) , ; immediate
: >body     48 + ;
: constant  parse-name header 0 ,  ['] lit , ,  ['] exit , ;

: depth    s0 @ sp@ - 8 - 8 / ;

\ strings
: (s")     r> dup 1+ swap c@  2dup + aligned >r ;
: s,       dup c,  begin dup while over c@ c, 1 /string repeat 2drop  align ;
create spad 512 allot            \ two strings typed at the prompt, in turn
variable sturn
: spad+     256 sturn @ - sturn !  spad sturn @ + ;
variable skept
: (s-keep)  ( a n -- a' n )   spad+ skept !  >r  skept @ r@ cmove  skept @ r> ;
: s"       34 parse  state @ if ['] (s") , s, else (s-keep) then ; immediate
: ."       postpone s"  state @ if ['] type , else type then ; immediate

: spaces   begin dup 0> while space 1- repeat drop ;

\ numbers in
variable n0   variable n1
: >number  ( lo hi a n -- lo' hi' a' n' )
   begin dup while
      over c@ digit? dup base @ u< 0= if drop exit then
      >r 2swap  base @ um* drop >r  base @ um*  r> +  n1 !  n0 !
      r> n0 @ + dup n0 @ u< if 1 n1 +! then
      n1 @ 2swap  1 /string
   repeat ;

\ the input
: evaluate
   src @ >r  #src @ >r  >in @ >r   #src !  src !  0 >in !  interpret
   r> >in !  r> #src !  r> src ! ;
: word     ( c -- counted )
   begin more? if char@ over = else 0 then while 1 >in +! repeat
   parse  dup here c!  here 1+ swap cmove  here ;
: find     ( counted -- counted 0 | xt 1 | xt -1 )
   dup count (find) dup if rot drop else nip nip then ;
: accept   ( a n -- n' )
   >r 0 begin key dup 10 = 0= while
      over r@ < if >r 2dup + r> swap c! 1+ else drop then
   repeat drop nip r> drop ;
: environment?   2drop 0 ;
: bye      0 >r ;   \ exit goes to 0: the inner interpreter stops there
: abort    s0 @ 8 !  0 state !  1048568 16 !  quit ;
: (abort")   rot if type cr abort else 2drop then ;
: abort"   postpone s"  ['] (abort") , ; immediate
: .(   41 parse type ; immediate
: false   0 ;
: true    -1 ;

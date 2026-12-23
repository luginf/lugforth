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

\ The RPN calculator in a terminal: type numbers and functions, a line at a time:
\   3 4 +         gives 7        (a number pushes itself)
\   2 *  sqrt     works on the stack as it is
\ help lists the commands, ops the functions, hist the operations so far.
\   lugforth examples/utils/rpn/rpn_console.fs
\ Standard words of Forth 2012 only (the engine is rpn.fs).

[defined] rpn-depth 0= [if] include rpn.fs [then]   \ the tests load the engine first

variable shown   \ the levels shown above the prompt
4 shown !
: .level ( n -- )   dup 1 .r ." : " level$ type cr ;
: show-stack ( -- )
   rpn-depth @ 0= if ." (empty)" cr exit then
   rpn-depth @ shown @ min 0 ?do rpn-depth @ shown @ min i - dup 1 .r ." : " level$ type cr loop ;
: show-msg ( -- )   mlen @ if ." ! " msg$ type cr then ;
: show-line ( a n -- )   rpn-eval show-msg show-stack ;
: .hist ( -- )
   hist# @ 0= if ." No operation yet." cr exit then
   hist# @ 0 ?do i 1+ 3 .r ."   " i hist@ type cr loop ;
: .ops ( -- )   ops @ 0 ?do i op-name type space loop cr ;
: .help ( -- )
   cr ." RPN calculator: a number pushes itself, a function works on the stack."
   cr ."   3 4 +         gives 7 (several words on a line are fine)"
   cr ."   swap drop dup over clear   the stack words"
   cr ."   ops    the functions         hist   the operations so far"
   cr ."   quit   leave" cr
   .ops ;
: is? ( a n a2 n2 -- f )   compare 0= ;
: command ( a n -- quit? )
   2dup s" quit" is? if 2drop -1 exit then
   2dup s" help" is? if 2drop .help 0 exit then
   2dup s" ops" is? if 2drop .ops 0 exit then
   2dup s" hist" is? if 2drop .hist 0 exit then
   show-line 0 ;
create input 120 chars allot
: rpn-console ( -- )
   rpn-reset
   ." RPN calculator. Type help for the commands, quit to leave." cr
   begin ." > " input 120 accept cr input swap command until ;

[defined] rpn-no-run 0= [if] rpn-console bye [then]

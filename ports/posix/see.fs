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

\ What see says of the words only this port has: the C functions bound with
\ sofunc and sysfunc, and the primitives, with their C code (see_source.h).

only forth also posix also internals definitions

' close cell+ @ constant sofunc-code   \ where the does> of sofunc starts: close is such a word
\ The data of such a word: the address of the function, then call0 to call15.
: see-cfunction ( xt -- f )
   dup cell+ @ sofunc-code <> if drop 0 exit then
   ." C function " dup see.
   >body cell+ @ >name 4 - swap 4 + swap   \ the digits of callN
   2dup s" 1" str= >r  type ."  argument" r> 0= if ." s" then
   ." , called with C types through dlsym" cr -1 ;
' see-cfunction 'see-does !

: see-primitive ( xt -- )
   dup opcode-source ?dup if
     ." Primitive " swap see. ." written in C:" cr 2 spaces z>s type cr
   else ." Built-in: " see. cr then ;
' see-primitive 'see-builtin !

only forth definitions

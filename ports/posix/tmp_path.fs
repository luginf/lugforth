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

\ The folder of temporary files, for the tests: $TMPDIR when it is set (Termux: Android lets
\ nobody write in /tmp), else /tmp.
\   tmp" /tmp/name"   is s" /tmp/name" with every /tmp replaced by that folder

also posix also internals
create tmp-buf 1000 allot   variable tmp-n
: tmp-dir ( -- a n )   z" TMPDIR" lib-getenv ?dup if z>s dup if exit then 2drop then s" /tmp" ;
: tmp+ ( a n -- )   tmp-n @ over + 1000 > throw  tuck tmp-buf tmp-n @ + swap cmove  tmp-n +! ;
: tmp-path ( a n -- a' n' )   \ in a buffer, until the next one
   0 tmp-n !
   begin 2dup s" /tmp" search while   ( a n a1 n1 )
     2swap 2 pick - tmp+  tmp-dir tmp+  4 /string
   repeat 2drop tmp+  tmp-buf tmp-n @ ;
: tmp" ( "text" -- a n )   \ interpreted, the text is copied: several live at once
   [char] " parse tmp-path  state @ if postpone sliteral else here over allot swap 2dup 2>r cmove 2r> then ; immediate
previous previous

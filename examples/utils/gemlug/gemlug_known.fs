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

\ The known hosts of Gemlug kept in a file (one line "host fingerprint" each):
\ standard file words; the web build has none, and keeps them for the session.

: save-known ( -- )   tofu-path @ 0= if exit then
   tofu-path s@ w/o create-file if drop exit then
   {: f :}   known-n 0 ?do i known-slot s@ f write-line drop loop   f close-file drop ;
' save-known is tofu-save
: tofu-load ( a n -- )   tofu-path s!   0 to known-n
   tofu-path s@ r/o open-file if drop exit then
   {: f | go :}   -1 to go
   begin  go known-n max-known < and  while
     known-n known-slot cell+ 400 f read-line  ( n flag ior )
     if 2drop 0 to go else
       0= if drop 0 to go else  known-n known-slot !  known-n 1+ to known-n then
     then
   repeat
   f close-file drop ;

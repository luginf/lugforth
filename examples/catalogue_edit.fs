#! /usr/bin/env lugforth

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

\ The list of the launcher changed in a terminal (the graphical menu has its own way):
\   lugforth lugforth.lug --edit
\ or e in the menu of a terminal.

: .state ( i -- )   off? if ." [ ] " else ." [x] " then ;
: confirm-remove ( i -- )
   cr ." Remove " dup 2 field@ type ." ?"
   packed? if ."  Its files leave the .lug: this cannot be undone." then cr
   ." y to remove > " answer 79 accept cr
   1 = answer c@ 32 or [char] y = and if remove-entry else drop then
   cr ." Enter " answer 79 accept drop ;
: change ( i remove? -- )
   ['] confirm-remove ['] toggle-entry rot if drop else nip then
   catch if drop ." The catalogue cannot be written (read only?). Enter " answer 79 accept drop then ;
: edit-group ( g -- )
   begin
      dup #groups @ < while
      page dup group 2@ type cr cr
      dup group-end over group-first ?do
         i over group-first - 1+ .num  i .state  i 2 field@ type cr
      loop
      cr ." A number: on or off.  d and a number: remove.  Enter: back." cr
      ask dup 0> while
      answer c@ 32 or [char] d = >r
      over group-first + 1-  over group-end over > if r> change else drop r> drop then
   repeat drop then drop ;
: edit-list ( -- )
   -1 to with-off  read-catalogue
   begin
      page ." Edit the list of the menu" cr cr
      #groups @ 0 ?do  i 1+ .num  i group 2@ type cr  loop
      cr ." A number, or q when done." cr
      ask dup 0< 0= while
      dup 0> over #groups @ <= and if 1- edit-group else drop then
   repeat drop
   0 to with-off  read-catalogue ;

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

( The terminal for ed and writhdeck: the console is raw already, with VT input and output )
( A termios vocabulary for the editors: size of the window, a key that is really there, )
( UTF-8, Ctrl+C given to the program. )

windows definitions
z" PeekConsoleInputA" 4 Kernel32 PeekConsoleInputA
z" ReadConsoleInputA" 4 Kernel32 ReadConsoleInputA
z" GetConsoleScreenBufferInfo" 2 Kernel32 GetConsoleScreenBufferInfo
z" SetConsoleOutputCP" 1 Kernel32 SetConsoleOutputCP
z" SetConsoleCP" 1 Kernel32 SetConsoleCP
forth definitions also windows

create inrec 24 allot   variable inrn
( A console without VT input gives the arrows, PageUp, etc. as key codes, no character: )
( their sequences are made here. With VT input no such record arrives. )
create vk-seq 8 allot   0 value vk-n   0 value vk-i
: vk-put ( c -- )   vk-seq vk-n + c!  1 +to vk-n ;
: vk-csi ( c -- )   27 vk-put [char] [ vk-put vk-put ;
: vk-tilde ( c -- )   vk-csi [char] ~ vk-put ;
: vk-translate ( vk -- f )
   0 to vk-n  0 to vk-i
   dup 33 = if drop [char] 5 vk-tilde -1 exit then   \ PageUp
   dup 34 = if drop [char] 6 vk-tilde -1 exit then   \ PageDown
   dup 35 = if drop [char] F vk-csi -1 exit then
   dup 36 = if drop [char] H vk-csi -1 exit then
   dup 37 = if drop [char] D vk-csi -1 exit then
   dup 38 = if drop [char] A vk-csi -1 exit then
   dup 39 = if drop [char] C vk-csi -1 exit then
   dup 40 = if drop [char] B vk-csi -1 exit then
   46 = if [char] 3 vk-tilde -1 exit then   \ Delete
   0 ;
: input-key? ( -- f )   \ a key press waits: the other records (key up, focus) are dropped
   vk-i vk-n < if -1 exit then
   init-console
   begin
     stdin inrec 1 inrn PeekConsoleInputA $ffffffff and 0= if win-key? exit then
     inrn @ 0= if 0 exit then
     inrec sw@ 1 =  inrec 4 + sl@ 0<> and  inrec 14 + sw@ 0<> and if -1 exit then
     stdin inrec 1 inrn ReadConsoleInputA drop
     inrec sw@ 1 =  inrec 4 + sl@ 0<> and if inrec 10 + sw@ vk-translate if -1 exit then then
   again ;
: term-key ( -- c )   \ waits, then the next byte of a made sequence or of the console
   init-console
   stdin console-mode GetConsoleMode $ffffffff and 0= if win-key exit then
   begin input-key? 0= while stdin 100 WaitForSingleObject drop repeat
   vk-i vk-n < if vk-seq vk-i + c@  1 +to vk-i exit then
   win-key ;
' input-key? is key?
' term-key is key

create csbi 24 allot
variable in-mode
also posix termios definitions also windows
64 constant sizeof(termios)
create new-termios 64 allot
: .c_lflag ( a -- a ) 12 + ;
: termios@ ( a -- ) drop ;
: termios! ( a -- ) drop ;
: raw-mode ( -- )
   65001 SetConsoleOutputCP drop  65001 SetConsoleCP drop
   stdin in-mode GetConsoleMode drop
   stdin in-mode @ ENABLE_PROCESSED_INPUT invert and SetConsoleMode drop ;
: delay-mode ( -- )   in-mode @ ?dup if stdin swap SetConsoleMode drop 0 in-mode ! then ;
: normal-mode ( -- ) delay-mode ;
0 value form-hook   ( a console that is not the tty gives its own size here )
: form ( -- h w )
   form-hook ?dup if execute exit then
   init-console
   stdout csbi GetConsoleScreenBufferInfo $ffffffff and 0= if 24 80 exit then
   csbi 16 + sw@ csbi 12 + sw@ - 1+   csbi 14 + sw@ csbi 10 + sw@ - 1+ ;
previous previous previous forth definitions

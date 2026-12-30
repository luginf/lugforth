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

( What a program that starts others needs, under the names of ports/posix/lib_path.fs: system,
  lib-env, lib-exe-dir and lib-self. The launcher of the examples, examples/main.fs, uses them. )

windows definitions
z" GetModuleFileNameA" 3 Kernel32 GetModuleFileNameA
z" msvcrt.dll" dll msvcrt-run
z" getenv" 1 msvcrt-run c-getenv
z" system" 1 msvcrt-run c-system
forth definitions also windows

also internals definitions
: lib-env ( z -- a n )   c-getenv ?dup if z>s else 0 0 then ;   ( 0 0 when it is not set )
create lib-exe 800 allot   2variable lib-self   ( the whole name of lugforth: a n )
: lib-exe-dir ( -- a n )   ( the folder of the running lugforth, with its last \ )
   0 lib-exe 799 GetModuleFileNameA $ffffffff and lib-exe swap  2dup lib-self 2!
   begin dup if 2dup + 1- c@ 92 <> else 0 then while 1- repeat ;
forth definitions
: system ( a n -- )   s>zt c-system drop ;   ( a line of cmd.exe )
previous previous forth definitions

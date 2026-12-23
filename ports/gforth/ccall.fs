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

\ Part of the gforth layer (read by ports/gforth/lugforth.fs when gcc is there): calling a C function
\ by name, through one bridge built by gforth's libcc, for integer arguments, up to 6 (snprintf works).
\ Without gcc, nocc.fs gives a few of them instead.

c-library lugbridge
\c #include <stdint.h>
\c #include <dlfcn.h>
\c intptr_t lug_call(intptr_t a, intptr_t b, intptr_t c, intptr_t d, intptr_t e, intptr_t g, void *f)
\c { return ((intptr_t (*)(intptr_t, intptr_t, intptr_t, intptr_t, intptr_t, intptr_t)) f)(a, b, c, d, e, g); }
\c void *lug_dlopen(const char *n, intptr_t flags) { return dlopen(n, (int) flags); }
\c void *lug_dlsym(void *h, const char *n) { return dlsym(h, n); }
s" dl" add-lib
c-function call6 lug_call n n n n n n a -- n
c-function dlopen lug_dlopen a n -- a
c-function dlsym lug_dlsym a a -- a
end-c-library

1 constant RTLD_LAZY   2 constant RTLD_NOW
: sf-call ( a1..an f n -- r )   swap >r  6 swap - 0 ?do 0 loop  r> call6 ;
: sf-sym ( h z -- f )   2dup dlsym dup if nip nip exit then
   drop ." Cannot find the C function " dup z>s type cr -38 throw ;
: sofunc ( z n h "name" -- )   rot sf-sym create , , does> dup @ swap cell+ @ sf-call ;
: sysfunc ( z n "name" -- )   0 sofunc ;
: library-missing ( z -- )   cr ." Cannot load the shared library " z>s type
   ." : it is not installed (or not found)." cr ;
: shared-library ( z "name" -- )   dup RTLD_NOW dlopen dup 0= if drop library-missing -38 throw then
   nip create , does> @ sofunc ;

\ ---- The files of a folder: opendir, readdir (a pointer to a dirent) ----
z" opendir" 1 sysfunc opendir   z" readdir" 1 sysfunc readdir   z" closedir" 1 sysfunc closedir
: .d_type ( ent -- n )   18 + c@ ;   \ 64-bit Linux: d_ino 8, d_off 8, d_reclen 2, d_type 1, then the name
: .d_name ( ent -- z )   19 + ;

\ ---- Functions of the C library that programs use ----
z" open" 3 sysfunc open   z" close" 1 sysfunc close   z" read" 3 sysfunc read   z" write" 3 sysfunc write

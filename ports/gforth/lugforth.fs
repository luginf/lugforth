\ Copyright 2026 Luginfo10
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

\ A layer that lets a lugforth program run under gforth 1.0 or later (Linux, amd64):
\   gforth ports/gforth/lugforth.fs examples/utils/ui_widgets.fs
\ It gives the words of lugforth that a program meets and gforth lacks: the calls of C functions
\ by name (z" name" n sysfunc, shared-library: through a small bridge built by gforth's libcc, so gcc
\ is needed the first time), z" and r| strings, the vocabularies (posix, internals...), ms-ticks and
\ the like; `ui` loads ports/gforth/ui.fs (the window words), `gfx` the SDL2 words of ports/posix/sdl2.fs.
\ Words of the kernel of lugforth that are not here (its dictionary, `see`, layers...) make a program fail
\ with "Undefined word": docs/en/dev/FEATURES.md says what was tried.

[undefined] c-library [if] .( lugforth.fs needs gforth 1.0 or later (c-library) ) cr abort [then]
decimal   warnings off
forth-wordlist set-current   \ whatever a personal startup file left current, the words go in forth

( ---- Where this file is, to load the others ---- )
: keep ( a n -- a' n )   dup >r dup 1+ allocate throw dup >r swap cmove  r> r> ;
sourcefilename dirname dup 0= [if] 2drop s" ./" [then]
over c@ 47 <> [if] pad 512 get-dir s" /" s+ 2swap s+ [then]   \ absolute: included looks beside the file being read
keep 2constant lug-dir
: lug-load ( a n -- )   lug-dir 2swap s+ included ;   \ a file beside this one

( ---- Calling a C function by name: one bridge for integer arguments, up to 6 ---- )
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
   drop ." Cannot find the C function " dup cstring>sstring type cr -38 throw ;
: sofunc ( z n h "name" -- )   rot sf-sym create , , does> dup @ swap cell+ @ sf-call ;
: sysfunc ( z n "name" -- )   0 sofunc ;
: library-missing ( z -- )   cr ." Cannot load the shared library " cstring>sstring type
   ." : it is not installed (or not found)." cr ;
: shared-library ( z "name" -- )   dup RTLD_NOW dlopen dup 0= if drop library-missing -38 throw then
   nip create , does> @ sofunc ;
: on-mac? ( -- f )   0 ;   : on-haiku? ( -- f )   0 ;   : on-windows? ( -- f )   0 ;
: lib-name ( z a n -- z )   2drop ;
: z>s ( z -- a n )   cstring>sstring ;
: zlen ( z -- n )   z>s nip ;
: zcopy ( a n z -- )   2dup + >r swap cmove  0 r> c! ;
: s>z ( a n -- z )   dup 1+ allocate throw >r  r@ zcopy  r> ;
: z" ( "text" -- z )   [char] " parse s>z   state @ if postpone literal then ; immediate
z" libSDL2-2.0.so.0" constant sdl2-lib-z   : sdl2-lib ( -- z )   sdl2-lib-z ;
: sdl2-ttf-lib ( -- z )   z" libSDL2_ttf-2.0.so.0" ;
: sdl2-image-lib ( -- z )   z" libSDL2_image-2.0.so.0" ;
: sdl2-mixer-lib ( -- z )   z" libSDL2_mixer-2.0.so.0" ;
: sign-extend ( n -- n )   $ffffffff and dup $80000000 and if -4294967296 or then ;

( ---- Strings: r| text | and the other raw forms; the text goes on over lines ---- )
0 value rb   0 value rb#   0 value rb-max
: rb+ ( a n -- )   {: a n :}
   rb# n + rb-max > if  rb-max 2* n + to rb-max  rb rb-max resize throw to rb  then
   a rb rb# + n cmove  n +to rb# ;

: raw-until ( c -- a n )   \ the text up to the next c, over the lines; a copy that stays
   rb 0= if 4096 to rb-max  rb-max allocate throw to rb then
   0 to rb#  {: c :}
   begin
      source >in @ /string  2dup c scan ( a n a2 n2 )
      dup if
         nip - ( a len )  dup 1+ >in +!  rb+
         rb# dup allocate throw dup >r rb swap rot cmove  r> rb# exit
      else
         2drop rb+  s\" \n" rb+
         refill 0= if ." raw string not closed" cr -1 throw then
      then
   again ;
: raw-text ( c -- )   raw-until  state @ if  swap postpone literal postpone literal  then ;
: r| ( "text|" -- a n )   [char] | raw-text ; immediate
: r" ( "text"" -- a n )   [char] " raw-text ; immediate
: r~ ( "text~" -- a n )   [char] ~ raw-text ; immediate

( ---- Vocabularies and the small words of the base layer ---- )
vocabulary posix   vocabulary internals   vocabulary ansi   vocabulary structures   vocabulary termios
vocabulary lugforth
: with-layers ( xt -- )   execute ;
: transfer ( "name" -- )   ;
: noop ;
: ms-ticks ( -- n )   utime 1000 um/mod nip ;
: unix-time ( -- secs )   utime 1000000 um/mod nip ;
: usleep ( us -- n )   1000 / 1 max ms 0 ;
: bytes ( n -- a )   allocate throw ;
: lower ( c -- c' )   dup 65 91 within if 32 + then ;
: n. ( n -- )   dup abs 0 <# #s rot sign #> type ;

( ---- The words that load a library of lugforth ---- )
: ui ( -- )   s" ui.fs" lug-load ;
: sdl2 ( -- )   s" ../../common/flood.fs" lug-load  s" ../posix/sdl2.fs" lug-load s" sdl2" evaluate ;
: gfx ( -- )   sdl2 ;
: gfx-image ( -- )   s" ../posix/sdl2_image.fs" lug-load s" sdl2-image" evaluate ;
: gfx-sound ( -- )   s" ../posix/sdl2_mixer.fs" lug-load s" sdl2-mixer" evaluate ;
: gfx-font ( -- )   s" ../posix/sdl2_ttf.fs" lug-load s" sdl2-ttf" evaluate ;

( ---- More small words of lugforth ---- )
\ the pseudo random numbers of common/ansi_compat.fs (a linear congruential generator): the same sequence
variable rand-seed   1 rand-seed !
: random ( n -- r )   rand-seed @ 1103515245 * 12345 + dup rand-seed !  16 rshift 32767 and swap mod ;
: defined? ( "name" -- xt|0 )   parse-name find-name dup if name>interpret then  state @ if postpone literal then ; immediate
: esc   27 emit ;   : bel   7 emit ;
: fg ( n -- )   esc ." [38;5;" n. ." m" ;
: bg ( n -- )   esc ." [48;5;" n. ." m" ;
: normal   esc ." [0m" ;
: clear-to-eol   esc ." [0K" ;
: hide   esc ." [?25l" ;   : show   esc ." [?25h" ;
: terminal-save   esc ." [?1049h" ;   : terminal-restore   esc ." [?1049l" ;
: set-title ( a n -- )   esc ." ]0;" type bel ;
: extend-line ( -- f )   refill ;
: file-exists? ( a n -- f )   file-status nip 0= ;

\ ---- The files of a folder: opendir, readdir (a pointer to a dirent) ----
z" opendir" 1 sysfunc opendir   z" readdir" 1 sysfunc readdir   z" closedir" 1 sysfunc closedir
: .d_type ( ent -- n )   18 + c@ ;   \ x86-64 Linux: d_ino 8, d_off 8, d_reclen 2, d_type 1, then the name
: .d_name ( ent -- z )   19 + ;

\ ---- Constants of the C library that programs use ----
0 constant O_RDONLY   1 constant O_WRONLY   2 constant O_RDWR   $40 constant O_CREAT   $200 constant O_TRUNC
$800 constant O_NONBLOCK   0 constant SEEK_SET   1 constant SEEK_CUR   2 constant SEEK_END
z" open" 3 sysfunc open   z" close" 1 sysfunc close   z" read" 3 sysfunc read   z" write" 3 sysfunc write
: $place ( a n dst -- )   2dup c! 1+ swap cmove ;   \ a counted string

\ the input buffer words (their value is not kept in step; a program that saves and restores it works)
variable 'tib   variable #tib
\ argc and argv as lugforth has them: 0 the interpreter, 1 the program, then its arguments
\ (gforth lugforth.fs program.fs args: gforth's own list has this layer one place before the program)
: argc-n ( -- n )   argc @ ;
: argc ( -- n )   argc-n 1- ;
: argv ( i -- a n )   dup 0<> negate + arg ;
: option? ( a n -- f )   {: a n :}   \ is the word among the arguments of the program
   argc 2 max 2 ?do  a n i argv compare 0= if true unloop exit then  loop  false ;
: gfx-abc ( -- )   s" ../../lib/sdl2_abc.fs" lug-load s" sdl2-abc" evaluate ;
: sdl2-abc ( -- )   gfx-abc ;

\ `to` on a setting of sdl2.fs (`3000 setting beep-volume`: a word made with create ... does> !): executing it
\ stores; gforth's own `to` only knows values and is kept for them (and for the locals)
: to-c ( -- )   postpone to ; immediate
: to-i ( "name" -- )   ['] to execute ;
: setting-code ( -- a|0 )   \ the does> code of the settings of sdl2.fs, once it is loaded (wave is one)
   s" wave" find-name dup if name>interpret >does-code then ;
: setting? ( nt -- f )   name>interpret >does-code  setting-code  dup 0<> >r  =  r> and ;
: to ( "name" -- )
   >in @ >r  parse-name find-name dup if dup setting? if
      name>interpret  r> drop  state @ if compile, else execute then exit
   then then
   drop  r> >in !  state @ if postpone to-c else to-i then ; immediate

\ ---- if, do, begin... outside a definition, as lugforth allows (common/interpret_control.fs) ----
\ An opener typed while interpreting starts a nameless definition; the closer that ends the outermost
\ structure ends it and runs it. The values on the stack before stay there for it.
0 value ic-on   0 value ic-depth
: ic-semi ( -- )   postpone ; ;
: ic-open ( -- )   state @ 0= if  :noname  -1 to ic-on  0 to ic-depth  then  ic-on if 1 +to ic-depth then ;
: ic-close ( -- )   ic-on if  -1 +to ic-depth  ic-depth 0= if  0 to ic-on  ic-semi execute  then then ;
: if   ic-open postpone if ; immediate
: do   ic-open postpone do ; immediate
: ?do   ic-open postpone ?do ; immediate
: begin   ic-open postpone begin ; immediate
: case   ic-open postpone case ; immediate
: then   postpone then ic-close ; immediate
: loop   postpone loop ic-close ; immediate
: +loop   postpone +loop ic-close ; immediate
: repeat   postpone repeat ic-close ; immediate
: until   postpone until ic-close ; immediate
: again   postpone again ic-close ; immediate
: endcase   postpone endcase ic-close ; immediate

\ ---- Words of the same name that lugforth defines its own way ----
: >name ( xt -- a n )   >name dup if name>string else 0 then ;
' read-dir constant std-read-dir
create rd-buf 256 allot
: read-dir ( dh -- a n )   \ the next name of the folder, 0 at the end
   >r rd-buf 256 r> std-read-dir execute throw  if rd-buf swap else drop rd-buf 0 then ;
' key  defer key  is key   \ a defer as in lugforth (key? type emit are already deferred in gforth)
defer terminate ( n -- )   ' (bye) is terminate   \ a defer, as common/io.fs: a program may take it over
: sf, ( r -- )   here 1 sfloats allot sf! ;
: info ( -- )   cr ." gforth " version-string type ."  with the lugforth layer (ports/gforth/lugforth.fs)" cr ;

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

\ Part of the gforth layer (read by ports/gforth/lugforth.fs): the words of lugforth that need no C,
\ for the editors (ed, writhdeck) as for the programs. gforth 0.7.9 or later; no gcc.

( ---- Strings and memory ---- )
: z>s ( z -- a n )   dup begin dup c@ while 1+ repeat over - ;
: zlen ( z -- n )   z>s nip ;
: zcopy ( a n z -- )   2dup + >r swap cmove  0 r> c! ;   \ the text a n as a zero ended string at z
: s>z ( a n -- z )   dup 1+ allocate throw >r  r@ zcopy  r> ;
: z" ( "text" -- z )   [char] " parse s>z   state @ if postpone literal then ; immediate   \ kept in the heap
: bytes ( n -- a )   allocate throw ;
: n. ( n -- )   dup abs 0 <# #s rot sign #> type ;
: lower ( c -- c' )   dup 65 91 within if 32 + then ;
: noop ;
: sign-extend ( n -- n )   $ffffffff and dup $80000000 and if -4294967296 or then ;
: $place ( a n dst -- )   2dup c! 1+ swap cmove ;   \ a counted string

( ---- Strings: r| text | and the other raw forms; the text goes on over lines ---- )
0 value rb   0 value rb#   0 value rb-max
: rb+ ( a n -- )   { a n }
   rb# n + rb-max > if  rb-max 2* n + to rb-max  rb rb-max resize throw to rb  then
   a rb rb# + n cmove  rb# n + to rb# ;
: raw-until ( c -- a n )   \ the text up to the next c, over the lines; a copy that stays
   rb 0= if 4096 to rb-max  rb-max allocate throw to rb then
   0 to rb#  { c }
   begin
      source >in @ /string  2dup c scan ( a n a2 n2 )
      dup if
         nip - ( a len )  dup 1+ >in +!  rb+
         rb# dup allocate throw dup >r rb swap rot cmove  r> rb# exit
      else
         2drop rb+  10 pad c!  pad 1 rb+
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
: on-mac? ( -- f )   0 ;   : on-haiku? ( -- f )   0 ;   : on-windows? ( -- f )   0 ;
: lib-name ( z a n -- z )   2drop ;
: sdl2-lib ( -- z )   z" libSDL2-2.0.so.0" ;
: sdl2-ttf-lib ( -- z )   z" libSDL2_ttf-2.0.so.0" ;
: sdl2-image-lib ( -- z )   z" libSDL2_image-2.0.so.0" ;
: sdl2-mixer-lib ( -- z )   z" libSDL2_mixer-2.0.so.0" ;

( ---- Time ---- )
: ms-ticks ( -- n )   utime 1000 um/mod nip ;
: unix-time ( -- secs )   utime 1000000 um/mod nip ;
: usleep ( us -- n )   1000 / 1 max ms 0 ;

( ---- The ANSI terminal: common/ansi.fs of lugforth ---- )
: esc   27 emit ;   : bel   7 emit ;
: fg ( n -- )   esc ." [38;5;" n. ." m" ;
: bg ( n -- )   esc ." [48;5;" n. ." m" ;
: normal   esc ." [0m" ;
: clear-to-eol   esc ." [0K" ;
: hide   esc ." [?25l" ;   : show   esc ." [?25h" ;
: terminal-save   esc ." [?1049h" ;   : terminal-restore   esc ." [?1049l" ;
: page   esc ." [2J" esc ." [H" ;
: set-title ( a n -- )   esc ." ]0;" type bel ;

( ---- The terminal modes: gforth reads the keys itself; the modes are set through stty ---- )
create termios-buf 64 allot
: stdin-tty? ( -- f )   0 0 ;
: isatty ( fd -- f )   drop 0 ;
: raw-mode ( -- )   s" stty raw -echo" system ;
: delay-mode ( -- )   s" stty sane" system ;
: normal-mode ( -- )   delay-mode ;
: sizeof(termios) ( -- n )   64 ;
: new-termios ( -- a )   termios-buf ;
: .c_lflag ( a -- a' )   12 + ;
: termios@ ( a -- )   drop ;
: termios! ( a -- )   drop ;

( ---- More small words of lugforth ---- )
\ the pseudo random numbers of common/ansi_compat.fs (a linear congruential generator): the same sequence
variable rand-seed   1 rand-seed !
: random ( n -- r )   rand-seed @ 1103515245 * 12345 + dup rand-seed !  16 rshift 32767 and swap mod ;
: defined? ( "name" -- xt|0 )   parse-name find-name dup if name>interpret then  state @ if postpone literal then ; immediate
: extend-line ( -- f )   refill ;
: file-exists? ( a n -- f )   file-status nip 0= ;
0 constant O_RDONLY   1 constant O_WRONLY   2 constant O_RDWR   $40 constant O_CREAT   $200 constant O_TRUNC
$800 constant O_NONBLOCK   0 constant SEEK_SET   1 constant SEEK_CUR   2 constant SEEK_END
\ the input buffer words (their value is not kept in step; a program that saves and restores it works)
variable 'tib   variable #tib
\ argc and argv as lugforth has them: 0 the interpreter, 1 the program, then its arguments
\ (gforth lugforth.fs program.fs args: gforth's own list has this layer one place before the program)
: argc-n ( -- n )   argc @ ;
: argc ( -- n )   argc-n 1- ;
: argv ( i -- a n )   dup 0<> negate + arg ;
: option? ( a n -- f )   { a n }   \ is the word among the arguments of the program
   argc 2 max 2 ?do  a n i argv compare 0= if true unloop exit then  loop  false ;
: sf, ( r -- )   here 1 sfloats allot sf! ;
: info ( -- )   cr ." gforth " version-string type ."  with the lugforth layer (ports/gforth)" cr ;

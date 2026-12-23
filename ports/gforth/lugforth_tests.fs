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

\ Tests of ports/gforth/lugforth.fs:  gforth ports/gforth/lugforth.fs ports/gforth/lugforth_tests.fs
\ (the SDL2 part needs libSDL2; it runs with SDL_VIDEODRIVER=dummy, no display)

variable fails   0 fails !
: =assert ( n expected -- )   2dup <> if ." FAIL: got " swap . ." expected " . cr 1 fails +! else 2drop then ;
: str=assert ( a n a n -- )   compare 0 =assert ;

\ calling C by name
z" strlen" 1 sysfunc c-strlen
z" abcd" c-strlen 4 =assert
z" labs" 1 sysfunc c-labs
-7 c-labs 7 =assert
z" getenv" 1 sysfunc c-getenv
z" LUG_SURELY_NOT_SET" c-getenv 0 =assert
z" PATH" c-getenv 0<> -1 =assert
z" snprintf" 3 sysfunc c-snprintf   \ a variadic function with integer arguments works too
create nb 32 allot
nb 32 z" n=%d" c-snprintf drop

\ strings: z" and r| over lines
z" hello" z>s s" hello" str=assert
: t-raw   r| in a word| ;
t-raw s" in a word" str=assert
r| line one
line two| s\" line one\nline two" str=assert
r" quote | bar" s" quote | bar" str=assert

\ the pseudo random numbers are those of lugforth
1 rand-seed !   100 random 38 =assert   \ (1 * 1103515245 + 12345) >> 16 & 32767, mod 100

\ SDL2: the words of ports/posix/sdl2.fs, through the same bridge
gfx
64 48 screen
$ff0000 color  4 4 20 10 box
4 4 pixel@ $ff0000 =assert
10 30 pixel@ $000000 =assert
flip

fails @ 0= [if] .( ALL TESTS PASSED) cr [else] .( TESTS FAILED: ) fails @ . cr [then]
bye

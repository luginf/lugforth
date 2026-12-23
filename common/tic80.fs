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

( The loader of the TIC-80 words, shared by the POSIX and Web builds )
\ The words themselves (the API of ports/tic80/api.h on the SDL2 window and the web page)
\ are in lib/tic80.fs, read the first time gfx-tic80 runs:
\   gfx-tic80
\   include game.fth
\   tic80-run            \ BOOT once, then TIC 60 times a second; Esc ends it
\ What stays built in: gfx-tic80 and the words that know a cartridge (lugforth game.fth,
\ Lugforth live), so that a cart is found before the words are loaded.

forth definitions
\ tic80-loader: what finds and loads the words and the carts of TIC-80 (gfx-tic80, lugforth
\ cart.fth), apart from internals; the words of TIC-80 themselves go into tic80
vocabulary tic80-loader   also tic80-loader definitions

[defined] with-layers [if]
: tic80-eval ( a n -- ) ['] evaluate with-layers ;
[else]
: tic80-eval ( a n -- ) evaluate ;
[then]
0 value tic80-loaded
[defined] lib-path [if]
: tic80-lib ( -- ) s" tic80.fs" lib-include ;   ( lib/ beside lugforth: ports/posix/lib_path.fs )
[else]
: tic80-lib ( -- ) s" include lib/tic80.fs" tic80-eval ;   ( the web page: lib/ beside it )
[then]

previous forth definitions also tic80-loader
: gfx-tic80 ( -- )   ( the words of TIC-80 in the vocabulary tic80: include game.fth tic80-run )
  s" sdl2" tic80-eval
  tic80-loaded if s" also tic80 definitions tic-init" tic80-eval exit then
  -1 to tic80-loaded  tic80-lib
  [defined] lib-path [if] s" also tic80 definitions" tic80-eval [then] ;   ( lib-include restores the order: say it again )

( lugforth game.fth: a cartridge of TIC-80, which carries script: forth in its header, runs as one )
tic80-loader definitions
0 value ts-a   0 value ts-b   0 value ts-m
: tic80-at? ( i -- f ) 0 ts-m 0 ?do over i + ts-a + c@ ts-b i + c@ <> if drop -1 then loop nip 0= ;
: tic80-find ( a n b m -- i )   ( where the text a n holds b m, or -1 )
  to ts-m to ts-b swap to ts-a
  ts-m - 1+ 0 max 0 ?do i tic80-at? if i unloop exit then loop -1 ;
: tic80-has? ( a n b m -- f ) tic80-find 0< 0= ;   ( does the text a n hold b m )
: tic80-forth? ( a n -- f )   ( script: then spaces then forth )
  2dup s" script:" tic80-find dup 0< if drop 2drop 0 exit then
  7 + /string  begin dup if over c@ 33 < else 0 then while 1 /string repeat
  5 min s" forth" tic80-has? ;
[defined] r/o [if]   \ not on the web page: it has no files
: tic80-file ( a n -- a2 n2 )   ( the whole file in allocated memory, 0 0 when it cannot be read )
  r/o open-file if drop 0 0 exit then >r
  r@ file-size if 2drop r> close-file drop 0 0 exit then drop
  dup allocate if 2drop r> close-file drop 0 0 exit then
  dup rot r@ read-file if drop 0 then
  r> close-file drop ;
: tic80-cart? ( a n -- f )
  tic80-file over >r  1024 min tic80-forth?  r> ?dup if free drop then ;
: tic80-included ( a n -- )   ( its words, the file, then the game, unless the file runs it itself )
  2dup tic80-file over >r  s" tic80-run" tic80-has?  r> ?dup if free drop then  >r
  s" gfx-tic80" tic80-eval  included
  r> 0= if s" tic80-run" tic80-eval then ;
[then]
forth definitions previous

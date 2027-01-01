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

\ floe_make.fs: draws levels for Floe by chance, keeps those that are worth playing.
\   lugforth examples/games/floe_make.fs > levels.txt
\ The blocks are mirrored (left and right, or turned round) so that a level looks drawn by
\ hand. A level is kept when the solver finds a solution, of the length asked for, with enough moves
\ of the seal in it (from the fourth level on). The output is
\ floe_levels.fs; another seed gives other levels.
include floe_solve.fs
variable fm-seed   20270101 fm-seed !
: fm-random ( n -- 0..n-1 )
  fm-seed @ 1103515245 * 12345 + $7fffffff and dup fm-seed !  16 rshift swap mod ;
create fm-map fl-cells allot
: fm-at ( x y -- a )   fl-w * + fm-map + ;
: fm-clear ( -- )
  fm-map fl-cells [char] # fill   fl-h 1- 1 do 1 i fm-at fl-w 2 - [char] . fill loop ;
0 value fm-sym
: fm-block ( x y -- )   \ a block and its image
  2dup 1 fl-h 1- within swap 1 fl-w 1- within and 0= if 2drop exit then
  2dup fm-at [char] # swap c!
  fm-sym if fl-h 1- swap - then  swap fl-w 1- swap - swap fm-at [char] # swap c! ;
: fm-shape ( -- )   \ one to three blocks in a row or in a corner
  fl-w 2 - fm-random 1+ fl-h 2 - fm-random 1+  2dup fm-block
  5 fm-random
  dup 1 = if >r 2dup swap 1+ swap fm-block r> then
  dup 2 = if >r 2dup 1+ fm-block r> then
  dup 3 = if >r 2dup 1+ fm-block 2dup swap 1+ swap fm-block r> then
  drop 2drop ;
: fm-put ( ch -- )   \ on a free cell
  begin fl-cells fm-random fm-map + dup c@ [char] . <> while drop repeat c! ;

\ all the ice in one piece: nothing is walled in
create fm-flood fl-cells allot
: fm-spread ( c -- )
  dup fm-map + c@ [char] # = over fm-flood + c@ or if drop exit then
  1 over fm-flood + c!   4 0 do dup i fl-dir@ + recurse loop drop ;
: fm-whole? ( -- f )
  fm-flood fl-cells 0 fill   fl-w 1+
  begin dup fm-map + c@ [char] # = while 1+ repeat fm-spread
  -1 fl-cells 0 do fm-map i + c@ [char] # <> fm-flood i + c@ 0= and if drop 0 leave then loop ;

: fm-capitals ( a n -- k )   \ the moves of the seal in a solution
  0 -rot over + swap ?do i c@ 97 < if 1+ then loop ;
: fm-changes ( a n -- k )   \ how many times the other piece is taken
  0 -rot 1 ?do ( k a ) dup i + c@ 97 < over i + 1- c@ 97 < <> if swap 1+ swap then loop drop ;
0 value fm-lo   0 value fm-hi   0 value fm-seals   0 value fm-fish   0 value fm-shapes   0 value fm-tries
: fm-try ( -- f )
  fm-tries 1+ to fm-tries
  fm-clear   2 fm-random to fm-sym   fm-shapes 0 do fm-shape loop
  fm-whole? 0= if 0 exit then
  [char] P fm-put  [char] S fm-put   fm-fish 0 do [char] o fm-put loop
  fm-map fl-read   fl-solve  fm-lo fm-hi 1+ within 0= if 0 exit then
  fl-answer fm-capitals fm-seals < if 0 exit then
  fm-seals 1 > if fl-answer fm-changes 2 < if 0 exit then then  -1 ;
: fm-quote ( -- )   34 emit ;
: fm-print ( -- )
  fl-h 0 do ." s" fm-quote space i fl-w * fm-map + fl-w type fm-quote ."  fl-row" cr loop
  ." s" fm-quote space fl-answer type fm-quote ."  fl-solution   \ " fs-len . ." moves" cr cr ;
: fm-level ( shapes fish seals lo hi -- )
  to fm-hi to fm-lo to fm-seals to fm-fish to fm-shapes
  begin fm-try until fm-print ;
12000 to fs-cap      \ a level that needs more positions is dropped: the search stays short

." \ Levels of Floe, drawn by floe_make.fs: see floe.fs for the letters. The line after a level is" cr
." \ its shortest solution: the game counts your moves against it, and can play it (h)." cr cr
\ blocks fish seal shortest longest
 7 3 0  4  5 fm-level    7 3 0  6  7 fm-level    8 4 0  7  8 fm-level
 7 3 1  6  7 fm-level    7 4 1  7  8 fm-level    6 4 1  8  9 fm-level
 8 4 2  8  9 fm-level    6 5 2  9 10 fm-level    9 5 2 10 11 fm-level
 7 5 2 11 12 fm-level    5 4 3 11 12 fm-level    8 6 2 12 13 fm-level
 6 5 3 12 13 fm-level    9 6 3 13 14 fm-level    7 6 3 13 14 fm-level
 4 5 4 13 14 fm-level    8 7 3 14 15 fm-level    6 6 4 14 15 fm-level
 9 7 4 15 16 fm-level    5 6 4 15 16 fm-level    7 7 4 16 17 fm-level
 8 8 4 17 18 fm-level    6 7 5 17 18 fm-level    5 7 5 18 20 fm-level
bye

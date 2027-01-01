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

\ floe_solve.fs: finds the shortest solution of a level of Floe, by a search in breadth.
\ For the tests and for the maker of levels; the game does not need it.
\   fl-solve ( -- n )   from the board as it is: the number of moves, -1 none, -2 too many positions
\   fl-answer ( -- a n )   its letters
[undefined] fl-load [if] include floe.fs [then]

300000 constant fs-max   1048576 constant fs-hsize      \ positions, and a hash table (a power of 2)
fs-max cells allocate throw constant fs-key      \ penguin, seal and fish left in one cell
fs-max cells allocate throw constant fs-from     \ the position before * 8 + the move
fs-hsize cells allocate throw constant fs-hash   \ number of the position + 1
0 value fs-n   0 value fs-head   0 value fs-len   0 value fs-cap
create fs-text 256 allot

: fs-pack ( -- key )   fl-mask 14 lshift  fl-seal 7 lshift or  fl-peng or ;
: fs-unpack ( key -- )   dup 127 and to fl-peng  dup 7 rshift 127 and to fl-seal  14 rshift to fl-mask ;
: fs-slot ( key -- a )   \ where the key is, or the free place for it
  dup 40503 * dup 15 rshift xor  fs-hsize 1- and
  begin dup cells fs-hash + @ dup if 1- cells fs-key + @ 2 pick <> then
  while 1+ fs-hsize 1- and repeat nip cells fs-hash + ;
: fs-add ( from -- )   \ the board, reached from there: kept if it is new
  fs-pack dup fs-slot dup @ if 2drop drop exit then
  fs-n 1+ swap !   fs-n cells fs-key + !   fs-n cells fs-from + !   fs-n 1+ to fs-n ;
: fs-trace ( i -- )   \ the moves that led to the position i
  0 to fs-len
  begin dup cells fs-from + @ dup 0< 0= while
    dup 7 and dup 2 rshift swap 3 and fl-letter  fs-text 255 + fs-len - c!  fs-len 1+ to fs-len
    nip 3 rshift
  repeat 2drop ;
: fl-answer ( -- a n )   fs-text 256 + fs-len - fs-len ;
: fs-expand ( i -- f )   \ its moves; true when one of them ends the level
  8 0 do
    dup cells fs-key + @ fs-unpack
    i 2 rshift i 3 and fl-slide if
      dup 8 * i + fs-add
      fl-done? if fs-n 1- fs-trace drop -1 unloop exit then
    then
  loop drop 0 ;
fs-max 16 - to fs-cap
: fl-solve ( -- n )
  fl-done? if 0 to fs-len 0 exit then
  fs-pack >r
  fs-hash fs-hsize cells 0 fill   0 to fs-n  0 to fs-head   -1 fs-add
  begin fs-head fs-n < while
    fs-n fs-cap > if r> fs-unpack -2 exit then
    fs-head fs-expand if r> fs-unpack fs-len exit then
    fs-head 1+ to fs-head
  repeat r> fs-unpack -1 ;

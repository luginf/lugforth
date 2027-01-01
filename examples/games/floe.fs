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

\ floe.fs: the rules of Floe (gfx_floe.fs draws it), in standard Forth.
\ On the ice nothing stops by itself. A penguin and a seal slide in a straight line:
\   the penguin  eats the fish it passes over; a block of ice or the seal stops it
\   the seal     is not hungry: blocks, the penguin and the fish stop it
\ The level is done when no fish is left. The mechanics are those of The Tinies (Macintosh,
\ 1991) and of the calculator games after it (STAR, by Mathieu Guilmineau, HP-48, 1995); the
\ idea of a Forth version comes from Dark Star for BasicForth (Brandon Blodget). Nothing was
\ taken from them: the code, the levels and the pictures are our own.
\
\   fl-load ( n -- )         starts the level n, from 0
\   fl-can? ( who d -- f )   can the piece (0 penguin, 1 seal) move a cell in the direction d?
\   fl-step ( who d -- )     moves it by a cell, and the penguin eats
\   fl-slide ( who d -- n )  the whole move: the cells gone over, 0 if it cannot move
\ directions: 0 right, 1 down, 2 left, 3 up

14 constant fl-w   10 constant fl-h   fl-w fl-h * constant fl-cells
create fl-wall fl-cells allot       \ 1: a block of ice
create fl-fish fl-cells allot       \ 0, or the number of a fish from 1: its bit in fl-mask
create fl-dirs 1 , fl-w , -1 , fl-w negate ,
0 value fl-peng   0 value fl-seal   \ the cells they are on
0 value fl-mask   0 value fl-nfish  \ a bit for each fish not eaten yet

: fl-dir@ ( d -- n )   cells fl-dirs + @ ;
: fl-bit ( c -- mask )   fl-fish + c@ dup if 1- 1 swap lshift then ;
: fl-fish? ( c -- f )   fl-bit fl-mask and 0<> ;
: fl-at ( who -- c )   if fl-seal else fl-peng then ;

: fl-can? ( who d -- f )
  over fl-at swap fl-dir@ +                      ( who c )
  dup fl-wall + c@ if 2drop 0 exit then
  over if dup fl-fish? if 2drop 0 exit then then \ the seal stops in front of a fish
  swap 0= fl-at <> ;
: fl-step ( who d -- )
  fl-dir@ over fl-at + swap if to fl-seal exit then
  dup to fl-peng   fl-bit invert fl-mask and to fl-mask ;
: fl-slide ( who d -- n )
  0 >r begin 2dup fl-can? while 2dup fl-step r> 1+ >r repeat 2drop r> ;
: fl-done? ( -- f )   fl-mask 0= ;

( ---- The levels: ten rows each, and the shortest solution ---- )
\ # ice block, . ice, P penguin, S seal, o fish. In a solution r d l u are moves of the penguin
\ and R D L U those of the seal.
32 constant fl-maxlev   64 constant fl-maxsol
fl-cells fl-maxsol + constant fl-size
create fl-levels fl-maxlev fl-size * allot
0 value fl-nlev   0 value fl-row#
: fl-level ( n -- a )   fl-size * fl-levels + ;
: fl-row ( a n -- )   \ the next row of the level being read
  fl-w min  fl-nlev fl-level fl-row# fl-w * + swap cmove   fl-row# 1+ to fl-row# ;
: fl-sol ( n -- a n )   fl-level fl-cells + count ;
: fl-solution ( a n -- )   \ ends the level
  fl-maxsol 1- min  fl-nlev fl-level fl-cells + 2dup c!  1+ swap cmove
  0 to fl-row#  fl-nlev 1+ to fl-nlev ;

: fl-read ( a -- )   \ a level as it is written, to the board
  fl-wall fl-cells 0 fill   fl-fish fl-cells 0 fill   0 to fl-nfish
  fl-cells 0 do
    dup i + c@
    dup [char] # = if 1 fl-wall i + c! then
    dup [char] P = if i to fl-peng then
    dup [char] S = if i to fl-seal then
    [char] o = if fl-nfish 1+ dup to fl-nfish  fl-fish i + c! then
  loop drop
  1 fl-nfish lshift 1- to fl-mask ;
: fl-load ( n -- )   fl-level fl-read ;

: fl-move ( ch -- who d )   \ a letter of a solution
  dup 97 < 1 and swap 32 or
  dup [char] r = if drop 0 exit then   dup [char] d = if drop 1 exit then
  [char] l = if 2 else 3 then ;
: fl-letter ( who d -- ch )   s" rdlu" drop + c@ swap if 32 - then ;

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

\ Tests of Floe:  lugforth examples/games/floe_tests.fs   (the output ends with PASS)
\ The rules (floe.fs), the levels (each solution is played, and looked for again by the
\ solver) and the game without its loop (gfx_floe.fs). Needs libSDL2, but opens no window.
variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;
include floe_solve.fs

( ---- The rules, on a level of our own ---- )
s" ##############" fl-row
s" #P...o...S.o.#" fl-row
s" #............#" fl-row
s" #....#.......#" fl-row
s" #............#" fl-row
s" #............#" fl-row
s" #............#" fl-row
s" #............#" fl-row
s" #o...........#" fl-row
s" ##############" fl-row
s" rRrldLu" fl-solution
0 fl-load
: at ( x y -- c )   fl-w * + ;
fl-nfish 3 t=   fl-mask 7 t=   fl-peng 1 1 at t=   fl-seal 9 1 at t=
0 2 fl-can? 0 t=   0 3 fl-can? 0 t=   0 0 fl-can? -1 t=         \ walls
0 0 fl-slide 7 t=   fl-peng 8 1 at t=   fl-mask 6 t=            \ it eats, and stops against the seal
0 0 fl-slide 0 t=   1 2 fl-can? 0 t=
1 0 fl-slide 1 t=   fl-seal 10 1 at t=   fl-mask 6 t=           \ the seal stops in front of a fish
1 1 fl-slide 7 t=   fl-seal 10 8 at t=
0 0 fl-slide 4 t=   fl-peng 12 1 at t=   fl-mask 4 t=           \ nothing in the way any more
1 2 fl-slide 8 t=   fl-seal 2 8 at t=                           \ next to the fish: it does not go on it
fl-done? 0 t=
char r fl-move 0 t= 0 t=   char U fl-move 3 t= 1 t=   1 2 fl-letter char L t=   0 1 fl-letter char d t=
\ a level that cannot be done: the fish is never on the way of a stop
0 fl-load   4 to fl-mask   fl-wall 1 2 at + 1 swap c!   fl-wall 1 7 at + 1 swap c!  fl-wall 2 8 at + 1 swap c!
fl-solve -1 t=   fl-peng 1 1 at t=   fl-mask 4 t=

( ---- The levels ---- )
0 to fl-nlev
include floe_levels.fs
fl-nlev 24 t=
: play ( a n -- )   0 ?do dup i + c@ fl-move fl-slide 0> -1 t= loop drop ;
: border? ( -- f )   \ the board is closed: nothing can slide out
  -1  fl-cells 0 do
    i fl-w / dup 0= swap fl-h 1- = or   i fl-w mod dup 0= swap fl-w 1- = or  or
    if fl-wall i + c@ and then
  loop 0<> ;
: check-level ( n -- )
  dup fl-load   border? -1 t=   fl-nfish 2 > -1 t=   fl-mask 0<> -1 t=
  fl-solve over fl-sol nip t=                 \ no shorter way
  fl-sol play   fl-done? -1 t= ;
: check-levels   fl-nlev 0 do i check-level loop ;   check-levels

( ---- The game, without its loop ---- )
: floe-no-run ;
include gfx_floe.fs
: settle ( -- )   begin fg-who -1 > while fg-slide repeat ;
depth 0 t=
0 fg-start   fg-state 1 t=   fg-moves 0 t=
0 value p0   fl-peng to p0
0 fg-push  settle   fg-moves 1 t=   fl-peng p0 <> -1 t=
0 fg-push  settle   fg-moves 1 t=                    \ against the block: not a move
fg-back   fg-moves 0 t=   fl-peng p0 t=   fl-mask 7 t=   fg-back   fg-moves 0 t=
fg-swap  fg-sel 1 t=   2 fg-push settle   fg-moves 1 t=   fl-peng p0 t=   fg-back  fg-sel 1 t=
\ a direction asked for during a slide waits for its end
0 fg-start   0 fg-push  fg-slide  3 fg-push  settle   fg-moves 2 t=
\ a level won in the best number of moves, then the next one
: solve-by-hand ( n -- )   dup fg-start  fl-sol 0 ?do dup i + c@ fl-move swap to fg-sel fg-push settle loop drop ;
0 to fg-helped   6 solve-by-hand   fg-state 2 t=   fg-perfect -1 t=   fg-after   fg-state 1 t=   fg-lev 7 t=
\ the solution shown: it ends, is not counted as a success, and the level is yours again
: watch ( -- )   fg-show  4000 0 do fg-state 3 = if fg-slide fg-solve then loop ;
watch   fg-state 2 t=   fg-perfect 0 t=   fg-after   fg-state 1 t=   fg-lev 7 t=   fg-moves 0 t=   fg-helped 0 t=
\ more moves than the game remembers
0 fg-start   : back-and-forth   150 0 do 0 fg-push settle 2 fg-push settle loop ;   back-and-forth   fg-moves 300 t=
: back-all   400 0 do fg-back loop ;   back-all   fg-moves 44 t=
23 solve-by-hand   fg-after   fg-state 4 t=
depth 0 t=

: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

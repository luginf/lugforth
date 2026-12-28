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

\ Tests of the Mortelle engine mortelle.fs and of the mouse game
\ mortelle_play.fs:
\   lugforth examples/games/mortelle/mortelle_tests.fs   (the output ends with PASS)
\ The engine and the mouse game are read line by line and each line evaluated
\ with the layers of Lugforth off (layers-base): they use the words of the Forth
\ 2012 standard only. The rules are the ones of the page of the AlephNet
\ Archive (https://alephnetarchive.org/mortelle): the positions below are
\ worked out by hand from them, not compared with another program.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/mortelle/" path-buf swap move  path-buf 24 + r@ move
   path-buf r@ 24 + r/o open-file 0= if r> drop exit then drop
   path-buf 24 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
s" mortelle.fs" ' load-standard catch
s" mortelle_play.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=  0 t=   \ 1, 2: the engine and the mouse game loaded with the standard words only

: put ( v x y -- )   cell-at place ;
: fresh ( side -- )   clear-board  to side ;
: count-move ( m -- n )   \ how many times m is in the legal moves of side
   legal drop  0  #legal 0 ?do i legal-move 2 pick = if 1+ then loop  nip ;
: count-from ( c -- n )   \ the legal moves of side that start from the cell c
   legal drop  0  #legal 0 ?do i legal-move mv>from 2 pick = if 1+ then loop  nip ;
: kind-count ( kind p -- n )   \ the pieces of that kind and color
   {: k p | c :}  ncells 0 do i sq@ p k * = if c 1+ to c then loop  c ;

( ---- The diamond: 41 cells in rows of 1, 3, 5, 7, 9, 7, 5, 3, 1 ---- )
cells# 41 t=   0 cell-col@ 0 t=   0 cell-row@ -4 t=   40 cell-row@ 4 t=   40 cell-col@ 0 t=
20 cell-col@ 0 t=   20 cell-row@ 0 t=   0 0 cell-at 20 t=   0 -4 cell-at 0 t=   0 4 cell-at 40 t=
-4 0 cell-at 16 t=   4 0 cell-at 24 t=   1 1 cell-at 29 t=   3 3 cell-at -1 t=   0 5 cell-at -1 t=   -5 0 cell-at -1 t=
2 -3 cell-at -1 t=
\ the neighbors: the middle has 8, the tip 3, an end of the middle row 5
20 0 nbr 12 t=   20 1 nbr 21 t=   20 2 nbr 28 t=   20 3 nbr 19 t=   20 4 nbr 13 t=
0 0 nbr -1 t=   0 2 nbr 2 t=   0 4 nbr -1 t=   0 5 nbr 3 t=   20 1 nbr2 22 t=   20 0 nbr2 6 t=   0 2 nbr2 6 t=
16 3 nbr -1 t=   16 1 nbr 17 t=

( ---- The starting position: the one of the page ---- )
new-game
side 1 t=   moves# 0 t=   outcome 0 t=   passed 0 t=
1 kings@ 1 t=   -1 kings@ 1 t=   1 structs@ 0 t=   -1 structs@ 0 t=
1 1 kind-count 1 t=   2 1 kind-count 3 t=   3 1 kind-count 3 t=   4 1 kind-count 2 t=
1 -1 kind-count 1 t=  2 -1 kind-count 3 t=  3 -1 kind-count 3 t=  4 -1 kind-count 2 t=
0 -4 cell-at sq@ -1 t=   0 4 cell-at sq@ 1 t=   0 3 cell-at sq@ 3 t=   0 -3 cell-at sq@ -3 t=
-2 2 cell-at sq@ 4 t=   2 -2 cell-at sq@ -4 t=   -1 2 cell-at sq@ 2 t=   1 -2 cell-at sq@ -2 t=
0 0 cell-at sq@ 0 t=
\ the Monarch and the Masons are shut in; 3 Monsters with 2 steps each, 2 Ministers with 6
legal 18 t=
1 perft 18 t=
\ regression only: no other program counts these
2 perft 324 t=   3 perft 7506 t=

( ---- The Monarch: one step in 8 directions, takes nothing ---- )
1 fresh  1 0 4 put  -1 0 -4 put
legal 3 t=
1 fresh  1 0 0 put  -1 0 -4 put
legal 8 t=
1 fresh  1 0 0 put  -1 0 -4 put  -2 1 0 put
legal 7 t=   \ the Monster next to it is not taken
-1 fresh  1 0 4 put  -1 0 -4 put   legal 3 t=   \ blue to move: the other tip

( ---- The Monster: diagonal; takes a piece, destroys any Structure ---- )
1 fresh  1 0 4 put  -1 0 -4 put
2 0 0 put   -3 -1 -1 put   -5 1 -1 put   3 1 1 put   5 -1 1 put
legal 9 t=       \ the Monarch 3, the Monster 3, the Mason 3
0 0 cell-at  1 -1 cell-at 0 mk-move  dup move-kind 3 t=
make-move   1 -1 cell-at sq@ 2 t=   0 0 cell-at sq@ 0 t=   -1 structs@ 0 t=   1 structs@ 1 t=
last-taken -5 t=   side -1 t=   moves# 1 t=
unmake-move   1 -1 cell-at sq@ -5 t=   0 0 cell-at sq@ 2 t=   -1 structs@ 1 t=   1 structs@ 1 t=   side 1 t=
0 0 cell-at  -1 -1 cell-at 0 mk-move  dup move-kind 2 t=
make-move   -1 -1 cell-at sq@ 2 t=   0 0 cell-at sq@ 0 t=   3 -1 kind-count 0 t=
unmake-move   -1 -1 cell-at sq@ -3 t=   0 0 cell-at sq@ 2 t=   3 -1 kind-count 1 t=
\ it destroys its own Structure too, but never goes onto its own Mason, nor straight
0 0 cell-at  -1 1 cell-at 0 mk-move  dup move-kind 3 t=   make-move   1 structs@ 0 t=   unmake-move
0 0 cell-at  1 1 cell-at 0 mk-move count-move 0 t=   0 0 cell-at  0 -1 cell-at 0 mk-move count-move 0 t=

( ---- The Minister: one or two cells, jumps, never lands on a Structure ---- )
1 fresh  1 0 4 put  -1 0 -4 put
4 0 0 put   -2 0 -1 put   5 1 0 put   -5 0 1 put
legal 17 t=
0 0 cell-at  0 -1 cell-at 0 mk-move  move-kind 2 t=
0 0 cell-at  0 -2 cell-at 0 mk-move  move-kind 1 t=       \ over the Monster
0 0 cell-at  2 0 cell-at 0 mk-move  move-kind 1 t=        \ over a Structure
0 0 cell-at  1 0 cell-at 0 mk-move count-move 0 t=      \ not onto a Structure of its own side
0 0 cell-at  0 1 cell-at 0 mk-move count-move 0 t=      \ nor onto one of the other
\ 8 directions, the diagonals too
0 0 cell-at  2 2 cell-at 0 mk-move count-move 1 t=
0 0 cell-at  -2 -1 cell-at 0 mk-move count-move 0 t=   \ not a straight line

( ---- The Mason: diagonal steps and takes, builds on any neighbor beside its own Monarch ---- )
1 fresh  1 0 4 put  -1 0 -4 put   3 0 0 put
legal 7 t=                                       \ 4 steps and the 3 steps of the Monarch
1 fresh  1 0 4 put  -1 0 -4 put   3 0 3 put
legal 9 t=                                       \ the Monarch 2 cells, the Mason 2 steps and 5 buildings
0 3 cell-at  0 2 cell-at -1 mk-move  dup build? -1 t=   dup move-kind 4 t=
make-move   0 2 cell-at sq@ 5 t=   1 structs@ 1 t=   0 3 cell-at sq@ 3 t=   side -1 t=   last-taken 0 t=
unmake-move   0 2 cell-at sq@ 0 t=   1 structs@ 0 t=   side 1 t=
0 3 cell-at  0 2 cell-at 0 mk-move count-move 0 t=      \ not straight
\ the Monarch of the other side does not count
1 fresh  1 0 -4 put  -1 0 4 put   3 0 3 put
legal 5 t=
\ a diagonal neighbor is enough
1 fresh  1 1 3 put  -1 0 -4 put   3 0 2 put
legal 14 t=                                      \ the Monarch 4 cells, the Mason 3 steps and 7 buildings
\ a Mason takes a piece diagonally
1 fresh  1 0 4 put  -1 0 -4 put   3 0 0 put  -2 1 -1 put
legal 7 t=   0 0 cell-at  1 -1 cell-at 0 mk-move  dup move-kind 2 t=   make-move   2 -1 kind-count 0 t=   unmake-move
\ no room: nothing to build on, and the Structures block it
1 fresh  1 0 4 put  -1 0 -4 put   3 0 3 put  5 0 2 put  5 1 3 put  5 -1 3 put  5 1 2 put  5 -1 2 put
0 3 cell-at count-from 0 t=

( ---- A Structure blocks the Monarch and the Mason, a Monster destroys it ---- )
1 fresh  1 0 4 put  -1 0 -4 put   5 0 3 put  5 1 3 put  5 -1 3 put
legal 0 t=   1 can-move? 0 t=
\ the same Structures built by blue: the Monster of red destroys one, the Monarch still cannot
1 fresh  1 0 4 put  -1 0 -4 put   -5 0 3 put  -5 1 3 put  -5 -1 3 put  2 0 2 put
legal 4 t=   0 2 cell-at -1 3 cell-at 0 mk-move  dup move-kind 3 t=   make-move   -1 structs@ 2 t=

( ---- The moves written down: columns a to i, rows 1 to 9 from the bottom ---- )
1 fresh  1 0 3 put  -1 0 -4 put
0 3 cell-at  0 2 cell-at -1 mk-move make-move   0 ply>s s" e2+e3" compare 0 t=
1 fresh  1 0 4 put  -1 0 -4 put   2 0 0 put   -3 1 -1 put
0 0 cell-at  1 -1 cell-at 0 mk-move make-move   0 ply>s s" e5xf6" compare 0 t=
1 fresh  1 0 4 put  -1 0 -4 put   2 0 0 put
0 0 cell-at  1 -1 cell-at 0 mk-move make-move   0 ply>s s" e5-f6" compare 0 t=
1 fresh  1 0 4 put  -1 0 -4 put   4 -4 0 put
-4 0 cell-at  -2 0 cell-at 0 mk-move make-move   0 ply>s s" a5-c5" compare 0 t=
-1 fresh  1 0 4 put  -1 0 -4 put   5 0 -3 put  5 1 -3 put  5 -1 -3 put
settle  0 ply>s s" pass" compare 0 t=

( ---- A Monarch taken ends the game: the Structures decide, a tie goes to the taker ---- )
\ red takes the Monarch with one Structure more: red wins
1 fresh  1 0 4 put  -1 1 -1 put   2 0 0 put   5 3 0 put
0 0 cell-at  1 -1 cell-at 0 mk-move  dup move-kind 5 t=
outcome 0 t=   make-move   -1 kings@ 0 t=   outcome 1 t=   settle  passed 0 t=
unmake-move   -1 kings@ 1 t=   outcome 0 t=
\ taking it when behind loses: blue has the Structure
1 fresh  1 0 4 put  -1 1 -1 put   2 0 0 put   -5 3 0 put
0 0 cell-at  1 -1 cell-at 0 mk-move  make-move   outcome 2 t=   unmake-move
\ equal: the taker wins
1 fresh  1 0 4 put  -1 1 -1 put   2 0 0 put
0 0 cell-at  1 -1 cell-at 0 mk-move  make-move   outcome 1 t=   unmake-move
\ a Minister takes a Monarch too
1 fresh  1 0 4 put  -1 0 -1 put   4 0 1 put  5 3 0 put
0 1 cell-at  0 -1 cell-at 0 mk-move  dup move-kind 5 t=   make-move   outcome 1 t=   unmake-move
\ blue takes the Monarch of red: it wins on a tie too
-1 fresh  1 1 1 put  -1 0 -4 put  -2 0 0 put
0 0 cell-at  1 1 cell-at 0 mk-move  make-move   outcome 2 t=   1 kings@ 0 t=   unmake-move
-1 fresh  1 1 1 put  -1 0 -4 put  -2 0 0 put  -5 3 0 put
0 0 cell-at  1 1 cell-at 0 mk-move  make-move   outcome 2 t=   unmake-move
-1 fresh  1 1 1 put  -1 0 -4 put  -2 0 0 put  5 3 0 put
0 0 cell-at  1 1 cell-at 0 mk-move  make-move   outcome 1 t=   unmake-move

( ---- Passing, and the end by lack of moves ---- )
\ blue has only a Monarch, shut in by Structures of red: blue passes
-1 fresh  1 0 4 put  -1 0 -4 put   5 0 -3 put  5 1 -3 put  5 -1 -3 put
side -1 t=   -1 can-move? 0 t=   1 can-move? -1 t=
settle   passed -1 t=   side 1 t=   moves# 1 t=   outcome 0 t=
unmake-move   side -1 t=   moves# 0 t=
\ neither side can move: the Structures decide (6 against 0 here)
1 fresh  1 0 4 put  -1 0 -4 put   5 0 -3 put  5 1 -3 put  5 -1 -3 put  5 0 3 put  5 1 3 put  5 -1 3 put
outcome 1 t=
1 fresh  1 0 4 put  -1 0 -4 put   -5 0 -3 put  -5 1 -3 put  -5 -1 -3 put  5 0 3 put  5 1 3 put  5 -1 3 put
outcome 3 t=
1 fresh  1 0 4 put  -1 0 -4 put   -5 0 -3 put  -5 1 -3 put  -5 -1 -3 put  -5 0 3 put  -5 1 3 put  -5 -1 3 put
outcome 2 t=
\ after plies-limit plies the game ends (200 on the page)
plies-limit 200 t=
4 to plies-limit  new-game  outcome 0 t=
legal drop  0 legal-move make-move   legal drop  0 legal-move make-move
legal drop  0 legal-move make-move   outcome 0 t=
legal drop  0 legal-move make-move   ended? -1 t=   moves# 4 t=
200 to plies-limit

( ---- Setup ---- )
s" k ....... ....... ....... ....... ....... .... S" setup
1 kings@ 0 t=   -1 kings@ 1 t=   1 structs@ 1 t=   40 sq@ 5 t=   0 sq@ -1 t=
s" K" setup  0 sq@ 1 t=   1 kings@ 1 t=
new-game  legal 18 t=

( ---- The computer ---- )
1 fresh  1 0 4 put  -1 1 -1 put   2 0 0 put   5 3 0 put
1 to level  think  dup mv>to 1 -1 cell-at t=   move-kind 5 t=      \ it takes the Monarch: it wins
1 fresh  1 0 4 put  -1 1 -1 put   2 0 0 put   -5 3 0 put
1 to level  think  mv>to 1 -1 cell-at <> -1 t=                      \ it does not: it would lose
\ a Monster takes a Mason for nothing at level 1
1 fresh  1 0 4 put  -1 0 -4 put   2 0 0 put   -3 1 1 put
1 to level  think  dup mv>to 1 1 cell-at t=   move-kind 2 t=
\ a Mason beside its Monarch builds when nothing else matters
1 fresh  1 0 4 put  -1 0 -4 put   3 0 3 put
1 to level  think  build? -1 t=
new-game  think dup 0< 0= -1 t=   drop
1 fresh  1 0 4 put  -1 0 -4 put  5 0 3 put  5 1 3 put  5 -1 3 put  -1 to side  -5 0 -3 put  -5 1 -3 put  -5 -1 -3 put
think -1 t=   \ shut in: no move
\ the computer plays itself to the end
: self-play ( level -- plies )
   to level  new-game  0
   begin outcome 0= while  think dup 0< if drop settle else make-move settle then  1+ dup 400 > if exit then repeat ;
1 self-play 400 < -1 t=   outcome 0<> -1 t=
2 self-play 400 < -1 t=   outcome 0<> -1 t=
3 to level

( ---- The mouse game ---- )
0 value heard   0 value changes
: heard! ( n -- )   to heard ;
: changes+ ( -- )   changes 1+ to changes ;
' heard! is moved   ' changes+ is changed
: cell ( x y -- n )   cell-at ;
new-game  0 to computer  -1 to last-m  -1 to selected  0 to changes   legal drop
0 0 cell click   selected -1 t=   changes 1 t=   \ an empty cell
0 4 cell click   selected -1 t=                   \ a Monarch with no move
-2 2 cell click   selected -2 2 cell t=   -2 1 cell target-kind 1 t=   -2 0 cell target-kind 1 t=   0 0 cell target-kind 1 t=
-3 1 cell target-kind 1 t=   -4 0 cell target-kind 1 t=   -1 2 cell target-kind 0 t=   0 1 cell target-kind 0 t=
\ the Minister walks two cells
0 0 cell click   side -1 t=   0 0 cell sq@ 4 t=   -2 2 cell sq@ 0 t=   last-kind 1 t=   heard 1 t=
selected -1 t=   last-from -2 2 cell t=   last-to 0 0 cell t=   0 0 cell last-cell? -1 t=
\ blue: a click on the Minister of red chooses nothing
0 0 cell click   selected -1 t=
\ blue chooses a Monster, then another piece of its own takes its place
0 -2 cell click   selected 0 -2 cell t=   -1 -1 cell target-kind 1 t=   1 -1 cell target-kind 1 t=   0 -1 cell target-kind 0 t=
1 -2 cell click   selected 1 -2 cell t=
1 -2 cell click   selected -1 t=
\ a Monster of blue walks
-1 -2 cell click   -2 -1 cell target-kind 1 t=   -2 -1 cell click   -2 -1 cell sq@ -2 t=   side 1 t=
\ a Mason: walks, or builds (the second click on it)
new-game  1 fresh  1 0 4 put  -1 0 -4 put   3 0 3 put   -1 to last-m  -1 to selected  legal drop
0 3 cell click   selected 0 3 cell t=   building 0 t=   -1 2 cell target-kind 1 t=   1 2 cell target-kind 1 t=   0 2 cell target-kind 0 t=
0 3 cell click   selected 0 3 cell t=   building -1 t=   0 2 cell target-kind 4 t=   1 3 cell target-kind 4 t=   0 4 cell target-kind 0 t=
0 3 cell click   building 0 t=   -1 2 cell target-kind 1 t=
0 3 cell click   0 2 cell click   0 2 cell sq@ 5 t=   0 3 cell sq@ 3 t=   last-kind 4 t=   1 structs@ 1 t=   side -1 t=
last-from -1 t=   last-to 0 2 cell t=   selected -1 t=   building 0 t=
\ a Mason that cannot build (no Monarch near) is let go by a second click
1 fresh  1 0 4 put  -1 0 -4 put   3 0 2 put   -1 to last-m  -1 to selected  legal drop
0 2 cell click   selected 0 2 cell t=   0 2 cell click   selected -1 t=
\ taking back, against the computer
new-game  -1 to computer  -1 to last-m  -1 to selected  legal drop
computer-turn? 0 t=   -2 2 cell click   -2 0 cell click   computer-turn? -1 t=   computer-plays   side 1 t=   moves# 2 t=
take-back   moves# 0 t=   side 1 t=   last-m -1 t=
1 play-as   computer -1 t=   change-sides   computer 1 t=   change-sides   computer -1 t=
two-players computer 0 t=   two-players computer -1 t=
\ the cells on the screen
: test-xy ( n -- x y )   dup cell-col@ 4 + 10 * 5 +  swap cell-row@ 4 + 10 * 5 + ;
' test-xy is cell-xy
45 45 4 nearest-cell 20 t=   45 55 4 nearest-cell 28 t=   200 200 4 nearest-cell -1 t=   45 15 4 nearest-cell 2 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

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

\ An engine for Ataxx and Hexxagon, in standard Forth: only words of Forth
\ 2012 (CORE, CORE EXT, LOCALS), so it loads at the layers-base prompt of
\ Lugforth and in other Forths. Used by hexxataxx_play.fs, gfx_hexxataxx.fs and
\ ui_hexxataxx.fs.
\
\ The rules (Ataxx, Leland 1990, after Infection by Dave Crummack and Craig
\ Galley, 1988): two sides, red begins. A move takes one of your pieces one or
\ two cells away, in any direction (the diagonals count as the orthogonals).
\ One cell away, a new piece appears and the first stays (a clone); two cells
\ away, the piece leaves its cell (a jump). Then every opposing piece next to
\ the cell it reached turns to your color. A side must move when it can, and
\ passes when it cannot. The game ends when the board is full, when a side has
\ no piece left, or when neither side can move; more pieces wins.
\
\ Two boards share the engine, whose rules only ask which cells are at one
\ and at two steps from each other: use-ataxx, 7x7 squares with a piece in
\ each corner, and use-hexxagon, a hexagon of 61 cells (9 rows) where three
\ cells are blocked and each side starts with three pieces in alternate
\ corners (the layout as we remember it from the 1993 game: the real one has
\ several).
\
\ The cells are numbered from 0, row by row from the top left. A move is a
\ number (to + 64 * from, from = 63 for a clone, which has no origin).
\
\ The words for a front end:
\   use-ataxx  use-hexxagon   the board, then a new game; cells# its cells
\   new-game                  the starting position, red to move
\   setup ( a n -- )          a position: x red, o blue, . empty, # blocked,
\                             blanks and / ignored; then `1 to side` or `-1 to side`
\   side ( -- 1|-1 )          who is to move: 1 red, -1 blue
\   square@ ( n -- p )        0 empty, 1 red, -1 blue, 9 blocked (wall)
\   cell-col@ ( n -- x )  cell-row@ ( n -- y )   the coordinates of a cell
\   near@ ( n -- a )          the cells one step away: the count, then the cells
\   far@ ( n -- a )           the same for two steps
\   movable? ( n -- f )       a piece of side with somewhere to go
\   step-kind ( from to -- 0|1|2 )   not a move, a clone, a jump (for side)
\   move-for ( from to -- m|-1 )     the move that goes from from to to
\   legal ( -- n )            the legal moves of side; legal-move ( i -- m )
\   make-move ( m -- )        plays it; unmake-move takes back the last move
\   settle ( -- )             after a move: a side with no move passes
\                             (passed: the color that passed, 0 for none)
\   discs ( p -- n )          the pieces of a color    empties ( -- n )
\   flipped# ( -- n )         the pieces turned by the last move, flipped@ ( i -- n )
\   mv>to mv>from clone?      what is in a move
\   level ( -- n )            depth of the search, 1 to 6 (value, 3 at first)
\   think ( -- m )            the move of the computer, -1 when there is none
\   outcome ( -- n )          0 the game goes on, 1 red wins, 2 blue wins, 3 draw
\   moves# ( -- n )           moves and passes played   hexxataxx-seed ( -- a )
\ For the 7x7 board only: >move ( a n -- m true | false ) reads "c3" (a clone)
\ or "a1c3" (a jump), move>s ( m -- a n ) writes it; columns a to g, rows 1 to 7
\ from the bottom, as in the notation of the Ataxx engines.

decimal

( ---- The cells and the board ---- )
64 constant max-cells
9 constant wall
create board max-cells cells allot
create col-tab max-cells cells allot
create row-tab max-cells cells allot
0 value ncells
0 value hexagon?          \ 0 squares, -1 hexagon
: cells# ( -- n )   ncells ;
: sq@ ( n -- p )   cells board + @ ;
: sq! ( p n -- )   cells board + ! ;
: square@ ( n -- p )   sq@ ;
: cell-col@ ( n -- x )   cells col-tab + @ ;
: cell-row@ ( n -- y )   cells row-tab + @ ;
: cell! ( col row n -- )   >r  r@ cells row-tab + !  r> cells col-tab + ! ;

( ---- The distance between two cells, and the lists of neighbors ---- )
: dist ( a b -- d )   \ steps: a king's move on squares, the axial distance on hexagons
   {: a b | dx dy :}
   a cell-col@ b cell-col@ - to dx   a cell-row@ b cell-row@ - to dy
   hexagon? if dx abs dy abs max dx dy + abs max else dx abs dy abs max then ;
9 constant /near   17 constant /far     \ a count, then up to 8 or 16 cells
create near-tab max-cells /near * cells allot
create far-tab max-cells /far * cells allot
: near@ ( n -- a )   /near * cells near-tab + ;
: far@ ( n -- a )   /far * cells far-tab + ;
: add-to ( cell a -- )   dup @ 1+ dup >r  over !  r> cells + ! ;
: link-cells ( -- )
   max-cells 0 do  0 i near@ !  0 i far@ !  loop
   ncells 0 do
      i sq@ wall <> if
         ncells 0 do
            i sq@ wall <> i j <> and if
               i j dist  dup 1 = if drop  i j near@ add-to
               else 2 = if  i j far@ add-to  then then
            then
         loop
      then
   loop ;

( ---- The two boards ---- )
0 value hex-row
: use-squares ( -- )
   49 to ncells  0 to hexagon?
   49 0 do  i 7 mod  i 7 /  i cell!  0 i sq!  loop ;
: build-hexagon ( -- )   \ cells in the order of the rows, r from -4 to 4
   0 to ncells  -1 to hexagon?
   9 0 do
      i 4 - to hex-row
      -4 -4 hex-row - max   4 4 hex-row - min  1+  swap  ?do
         i hex-row ncells cell!  0 ncells sq!  ncells 1+ to ncells
      loop
   loop ;
: hex-cell ( q r -- n )   \ the cell at axial q r, -1 outside the hexagon
   {: q r | k :}
   -1 to k
   ncells 0 do  i cell-col@ q = i cell-row@ r = and if i to k then  loop  k ;

( ---- The state ---- )
1 value side          \ 1 red to move, -1 blue
0 value passed        \ the color that has just passed, 0 for none
: other ( -- p )   side negate ;

( ---- A move is  to + 64 * from, from = 63 for a clone ---- )
: mv>to ( m -- to )   63 and ;
: mv>from ( m -- from )   6 rshift ;
: clone? ( m -- f )   6 rshift 63 = ;
: mk-clone ( to -- m )   63 6 lshift or ;
: mk-jump ( from to -- m )   swap 6 lshift or ;

( ---- Who is near whom ---- )
: near-own? ( c me -- f )   \ a piece of me next to the cell c
   {: c me | a :}
   c near@ to a
   a @ 0 ?do a i 1+ cells + @ sq@ me = if -1 unloop exit then loop 0 ;
: has-room? ( c -- f )   \ an empty cell one or two steps from c
   {: c | a :}
   c near@ to a
   a @ 0 ?do a i 1+ cells + @ sq@ 0= if -1 unloop exit then loop
   c far@ to a
   a @ 0 ?do a i 1+ cells + @ sq@ 0= if -1 unloop exit then loop 0 ;
: movable? ( n -- f )   dup sq@ side = if has-room? else drop 0 then ;
: adjacent? ( a b -- f )   \ b is one step from a
   {: a b | p :}
   a near@ to p
   p @ 0 ?do p i 1+ cells + @ b = if -1 unloop exit then loop 0 ;
: reach? ( a b -- f )   \ b is two steps from a
   {: a b | p :}
   a far@ to p
   p @ 0 ?do p i 1+ cells + @ b = if -1 unloop exit then loop 0 ;
: step-kind ( from to -- 0|1|2 )   \ not a move for side, a clone, a jump
   {: f t :}
   f 0< t 0< or if 0 exit then
   f ncells < t ncells < and 0= if 0 exit then
   f sq@ side <> t sq@ 0<> or if 0 exit then
   f t adjacent? if 1 exit then
   f t reach? if 2 exit then  0 ;
: move-for ( from to -- m|-1 )
   {: f t :}
   f t step-kind  dup 1 = if drop t mk-clone exit then
   2 = if f t mk-jump else -1 then ;
: can-move? ( me -- f )
   {: me :}
   ncells 0 do
      i sq@ 0= if i me near-own? if -1 unloop exit then then
   loop
   ncells 0 do
      i sq@ me = if i has-room? if -1 unloop exit then then
   loop 0 ;

( ---- Move lists, for the search and the front ends ---- )
3000 constant max-moves
create mlist max-moves cells allot
0 value mtop
: mpush ( m -- )   mtop max-moves 1- min cells mlist + !  mtop 1+ to mtop ;
: gen-moves ( me -- )   \ the legal moves of me, from mtop on: the clones, then the jumps
   {: me | a :}
   ncells 0 do
      i sq@ 0= if i me near-own? if i mk-clone mpush then then
   loop
   ncells 0 do
      i sq@ me = if
         i far@ to a
         a @ 0 ?do
            a i 1+ cells + @  dup sq@ 0= if j swap mk-jump mpush else drop then
         loop
      then
   loop ;

( ---- Making and taking back a move ---- )
1000 constant max-history
12 constant /undo               \ the move (-1 for a pass), the count, the pieces turned
create history max-history /undo * cells allot
0 value hp
: moves# ( -- n )   hp ;
: undo-slot ( -- a )   hp max-history 1- min /undo * cells history + ;
: flipped# ( -- n )   hp 0= if 0 exit then  history hp 1- /undo * cells + cell+ @ ;
: flipped@ ( i -- n )   history hp 1- /undo * cells + 2 cells + swap cells + @ ;
: last-move ( -- m )   hp 0= if -1 else history hp 1- /undo * cells + @ then ;
: make-move {: m | u dest a me cnt :}
   undo-slot to u  m u !  side to me
   m mv>to to dest
   me dest sq!
   m clone? 0= if 0 m mv>from sq! then
   dest near@ to a
   0 to cnt
   a @ 0 ?do
      a i 1+ cells + @ dup sq@ me negate = if
         me over sq!  u 2 cnt + cells + !  cnt 1+ to cnt
      else drop then
   loop
   cnt u cell+ !
   hp 1+ to hp  me negate to side ;
: make-pass ( -- )   undo-slot  -1 over !  0 swap cell+ !  hp 1+ to hp  side negate to side ;
: unmake-move {: | u m me :}
   hp 1- to hp  side negate to side  side to me
   undo-slot to u  u @ to m
   m -1 = if exit then
   0 m mv>to sq!
   m clone? 0= if me m mv>from sq! then
   u cell+ @ 0 ?do  me negate  u 2 i + cells + @ sq!  loop ;
: was-pass? ( -- f )   \ the entry just taken back was a pass
   undo-slot @ -1 = ;

( ---- The legal moves, for the front ends ---- )
1024 constant max-legal
create legal-list max-legal cells allot
0 value #legal
: legal ( -- n )
   mtop {: base :}
   side gen-moves
   mtop base - max-legal min to #legal
   #legal 0 ?do base i + cells mlist + @  legal-list i cells + !  loop
   base to mtop  #legal ;
: legal-move ( i -- m )   cells legal-list + @ ;
: settle ( -- )   \ a side that cannot move passes, if the other can
   0 to passed
   side can-move? if exit then
   side negate can-move? if side to passed  make-pass then ;
: discs ( p -- n )   {: p | c :}  ncells 0 do i sq@ p = if c 1+ to c then loop  c ;
: empties ( -- n )   0 discs ;
: outcome ( -- n )
   1 discs 0> -1 discs 0> and  empties 0> and
   if side can-move? side negate can-move? or if 0 exit then then
   1 discs -1 discs - dup 0> if drop 1 exit then
   0< if 2 else 3 then ;

( ---- Evaluation, from the side to move: the difference of pieces ---- )
100000 constant win-score
: evaluate-board ( -- n )
   side discs  side negate discs
   over 0= if 2drop win-score negate 1000 + exit then
   dup 0= if 2drop win-score 1000 - exit then
   - ;

( ---- The search ---- )
3 value level        \ depth of think, in plies
0 value nodes
: final-score ( -- n )   \ the game is over: the pieces, for side
   side discs  side negate discs  -  1000 * ;
: alpha-beta {: alpha beta depth | base s :}
   nodes 1+ to nodes
   mtop to base  side gen-moves
   mtop base = if
      side negate gen-moves
      mtop base = if base to mtop  final-score exit then   \ nobody can move
      base to mtop
      make-pass  beta negate alpha negate depth recurse negate to s  unmake-move
      s exit
   then
   depth 0= if base to mtop  evaluate-board exit then
   mtop base ?do
      i cells mlist + @ make-move
      beta negate alpha negate depth 1- recurse negate to s
      unmake-move
      s beta < 0= if base to mtop  beta unloop exit then
      s alpha > if s to alpha then
   loop
   base to mtop  alpha ;

variable hexxataxx-seed   20261224 hexxataxx-seed !
: hexxataxx-random ( n -- 0..n-1 )
   hexxataxx-seed @ 1103515245 * 12345 + dup hexxataxx-seed !  16 rshift 32767 and  swap mod ;
: swap-legal ( i j -- )   \ swaps two moves of the legal list
   cells legal-list + swap cells legal-list +  over @ over @ rot ! swap ! ;
: shuffle-legal ( -- )
   #legal 1 > if #legal 1 do i  i 1+ hexxataxx-random swap-legal loop then ;
: think ( -- m )   \ the move of the computer for side, -1 when there is none
   {: | best alpha s :}
   legal 0= if -1 exit then
   shuffle-legal  0 legal-move to best
   #legal 1 = if best exit then
   win-score negate 1- to alpha  0 to nodes
   #legal 0 do
      i legal-move make-move
      win-score 1+ negate  alpha negate
      level 1- 0 max  alpha-beta negate to s     \ no exact end: jumps change nothing on the board
      unmake-move
      s alpha > if s to alpha  i legal-move to best then
   loop
   best ;

( ---- Positions: x red, o blue, . empty, # blocked, in the order of the cells ---- )
: clear-board ( -- )   ncells 0 do 0 i sq! loop  0 to hp  0 to mtop  0 to passed  1 to side ;
: setup {: a n | k c :}
   clear-board
   n 0 ?do
      k ncells < if
         a i + c@ to c
         c [char] x = c [char] X = or if 1 k sq!  k 1+ to k
         else c [char] o = c [char] O = or if -1 k sq!  k 1+ to k
         else c [char] # = if wall k sq!  k 1+ to k
         else c [char] . = c [char] - = or if k 1+ to k
         then then then then
      then
   loop ;
: hex-walls ( -- )   \ three blocked cells around the middle (the same turn by a third as the corners)
   wall  1  0 hex-cell sq!   wall -1  1 hex-cell sq!   wall  0 -1 hex-cell sq! ;
: hex-set ( -- )   \ red in three alternate corners, blue in the others
   hex-walls
   1   0 -4 hex-cell sq!   1  4  0 hex-cell sq!   1 -4  4 hex-cell sq!
   -1  4 -4 hex-cell sq!  -1  0  4 hex-cell sq!  -1 -4  0 hex-cell sq! ;
: new-game ( -- )
   clear-board
   hexagon? if
      hex-set
   else
      1 0 sq!  1 48 sq!  -1 6 sq!  -1 42 sq!
   then ;
: use-ataxx ( -- )   use-squares  link-cells  new-game ;
: use-hexxagon ( -- )   build-hexagon  hex-walls  link-cells  new-game ;

( ---- Moves typed, for the 7x7 board: c3 is a clone, a1c3 a jump ---- )
create move-text 4 chars allot
: sq>chars ( n addr -- )   \ two characters: the column a to g, the row 1 to 7 from the bottom
   >r  7 /mod  6 swap - [char] 1 +  r@ 1+ c!  [char] a + r> c! ;
: move>s ( m -- a n )
   dup clone? if
      mv>to move-text sq>chars  move-text 2
   else
      dup mv>from move-text sq>chars  mv>to move-text 2 + sq>chars  move-text 4
   then ;
: name>sq ( a -- n|-1 )
   dup c@ dup [char] A [char] G 1+ within if 32 + then  [char] a -
   swap 1+ c@ [char] 1 -
   2dup 0 7 within swap 0 7 within and 0= if 2drop -1 exit then
   6 swap - 7 * + ;
: >move {: a n | f t :}   \ a legal move of side: ( m true ) or ( false )
   hexagon? if false exit then
   n 2 = if
      a name>sq to t
      t 0< if false exit then
      t sq@ 0<>  t side near-own? 0=  or if false exit then
      t mk-clone true exit
   then
   n 4 = if
      a name>sq to f   a 2 + name>sq to t
      f t move-for dup 0< if drop false else true then exit
   then
   false ;

( ---- Counting the positions, to test the rules ---- )
: perft {: depth | base n :}
   depth 0= if 1 exit then
   mtop to base  side gen-moves  0 to n
   mtop base = if base to mtop  1 exit then   \ nobody counts passes here: a position of the end
   mtop base ?do i cells mlist + @ make-move  depth 1- recurse n + to n  unmake-move loop
   base to mtop  n ;

use-ataxx

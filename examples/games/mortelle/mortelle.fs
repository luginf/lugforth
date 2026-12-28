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

\ An engine for Mortelle, in standard Forth: only words of Forth 2012 (CORE,
\ CORE EXT, LOCALS), so it loads at the layers-base prompt of Lugforth and in
\ other Forths. Used by mortelle_play.fs, gfx_mortelle.fs and ui_mortelle.fs.
\
\ Mortelle is a strategy game that the AlephNet Archive
\ (https://alephnetarchive.org/mortelle) presents as an abandonware of 1958
\ (Hecate Software, Doorway OS 2.0): a fiction, played by a small emulator
\ written in JavaScript. The page carries its own rules engine, read for
\ this file, so the rules below are the ones of the page:
\
\  * the board: a diamond of 41 cells in 9 rows of 1, 3, 5, 7, 9, 7, 5, 3, 1
\    (the cells with |x| + |y| <= 4, y grows downwards); blue at the top, red
\    at the bottom; red begins. Each side: the Monarch on its tip, behind 3
\    Masons; then a row of Minister, 3 Monsters, Minister;
\  * Monarch: one step in the 8 directions to an empty cell; it takes nothing;
\  * Monster: one step in the 4 diagonal directions, to an empty cell, onto a
\    piece of the other side (it is taken) or onto a Structure (destroyed);
\    the Monster takes the cell;
\  * Mason: one step in the 4 diagonal directions to an empty cell or onto a
\    piece of the other side (taken); or,
\    staying where it is, it builds a Structure on any empty neighbor (8
\    directions) when its own Monarch stands in one of its 8 neighbors;
\  * Minister: one or two cells in any of the 8 directions, jumping over
\    anything, onto an empty cell or a piece of the other side (taken); never
\    onto a Structure;
\  * a Structure belongs to the side that built it, and blocks every piece but
\    a Minister's jump (and a Monster, which destroys it);
\  * a Monarch taken ends the game: the side with more Structures wins, and a
\    tie goes to the side that took the Monarch (so taking it while behind
\    loses). A side that cannot move passes; the game also ends when neither
\    side can move, or after plies-limit plies (moves and passes), with the
\    same count and a draw on a tie.
\
\ Not on the page, and ours: the search of the computer (alpha-beta, where the
\ page has a neural network that learns from the player).
\
\ The squares hold: 0 empty, else the kind times the side (+ red, - blue): 1
\ Monarch, 2 Monster, 3 Mason, 4 Minister, 5 Structure. The cells are numbered
\ from 0, row by row from the top left. A move is  to + 64 * from  (+ 4096
\ for a building: then from is the Mason and to the cell of the Structure).
\
\ The words for a front end:
\   new-game                  the starting position, red to move
\   setup ( a n -- )          a position, letters in the order of the cells: K Monarch,
\                             M Monster, B Mason (builder), V Minister (vizier), S Structure,
\                             capitals red, lower case blue, . empty; blanks and / ignored;
\                             then `1 to side` or `-1 to side`
\   side ( -- 1|-1 )          who is to move: 1 red, -1 blue
\   square@ ( n -- v )        the square, signed as above   cells# ( -- 41 )
\   cell-col@ ( n -- x )  cell-row@ ( n -- y )   the coordinates of a cell, -4 to 4
\   cell-at ( x y -- n )      the cell at x y, -1 outside the diamond
\   legal ( -- n )            the legal moves of side; legal-move ( i -- m )
\   make-move ( m -- )        plays it; unmake-move takes back the last move
\   settle ( -- )             after a move: a side with no move passes (passed: the color
\                             that passed, 0 for none)
\   move-kind ( m -- k )      1 a step, 2 a piece taken, 3 a Structure destroyed, 4 a
\                             building, 5 a Monarch taken (call it before make-move)
\   mv>to mv>from build?      what is in a move
\   ply>s ( i -- a n )        the move i of the game as text: d1-d2 a step, d1xd2 takes, d2+d3 builds, pass
\   structs@ ( p -- n )  kings@ ( p -- n )   the Structures and Monarchs of a color
\   level ( -- n )            depth of the search, 1 to 6 (value, 3 at first)
\   think ( -- m )            the move of the computer, -1 when there is none
\   outcome ( -- n )          0 the game goes on, 1 red wins, 2 blue wins, 3 draw
\   moves# ( -- n )           moves and passes played   mortelle-seed ( -- a )
\   plies-limit               the length of a game, a value (200)

decimal

( ---- The cells of the diamond ---- )
41 constant ncells
64 constant max-cells
9 constant span
create grid span span * cells allot          \ the cell at x y, -1 outside
create col-tab max-cells cells allot
create row-tab max-cells cells allot
: cells# ( -- n )   ncells ;
: cell-col@ ( n -- x )   cells col-tab + @ ;
: cell-row@ ( n -- y )   cells row-tab + @ ;
: cell-at ( x y -- n )
   {: x y :}
   x abs 4 > y abs 4 > or if -1 exit then
   y 4 + span * x 4 + +  cells grid + @ ;
0 value kcell
: build-board ( -- )   \ y from -4 to 4, then x: the order of the cells
   span span * 0 do -1 i cells grid + ! loop
   0 to kcell
   5 -4 do
      5 -4 do
         i abs j abs + 5 < if
            kcell  i 4 + j 4 + span * +  cells grid + !
            i kcell cells col-tab + !   j kcell cells row-tab + !
            kcell 1+ to kcell
         then
      loop
   loop ;
\ the 8 directions: the 4 orthogonal ones first, then the diagonals
create dx-tab  0 , 1 , 0 , -1 , 1 , 1 , -1 , -1 ,
create dy-tab -1 , 0 , 1 , 0 , -1 , 1 , 1 , -1 ,
create nb-tab  max-cells 8 * cells allot      \ the cell one step away, per cell and direction
create nb2-tab max-cells 8 * cells allot      \ two steps away
: dir-cell ( n d k -- m )   \ the cell k steps from n in direction d, -1 outside
   {: n d k :}
   n cell-col@ d cells dx-tab + @ k * +
   n cell-row@ d cells dy-tab + @ k * +  cell-at ;
: link-cells ( -- )
   ncells 0 do 8 0 do
      j i 1 dir-cell  j 8 * i + cells nb-tab + !
      j i 2 dir-cell  j 8 * i + cells nb2-tab + !
   loop loop ;
: nbr ( n d -- m )    swap 8 * + cells nb-tab + @ ;
: nbr2 ( n d -- m )   swap 8 * + cells nb2-tab + @ ;
build-board  link-cells

( ---- The state ---- )
create board max-cells cells allot
: sq@ ( n -- v )   cells board + @ ;
: sq! ( v n -- )   cells board + ! ;
: square@ ( n -- v )   sq@ ;
1 value side          \ 1 red to move, -1 blue
0 value passed        \ the color that has just passed, 0 for none
: other ( -- p )   side negate ;
200 value plies-limit
create kings 2 cells allot                    \ the Monarchs of red, blue
create structs 2 cells allot                  \ the Structures of red, blue
: oi ( p -- 0|1 )   0< 1 and ;
: kings@ ( p -- n )    oi cells kings + @ ;
: structs@ ( p -- n )   oi cells structs + @ ;
: tally ( v d -- )   \ the piece v appears (d = 1) or goes away (d = -1)
   {: v d :}
   v abs 1 = if d v oi cells kings + +! then
   v abs 5 = if d v oi cells structs + +! then ;
: place ( v n -- )   over 0<> if over 1 tally then sq! ;

( ---- A move is  to + 64 * from, plus 4096 for a building ---- )
: mv>to ( m -- to )   63 and ;
: mv>from ( m -- from )   6 rshift 63 and ;
: build? ( m -- f )   12 rshift 0<> ;
: mk-move ( from to build -- m )   {: f t b :}  t  f 6 lshift or  b 4096 and or ;

( ---- Making and taking back a move ---- )
400 constant max-history
2 constant /undo               \ the move (-1 for a pass), the piece that was on the cell reached
create history max-history /undo * cells allot
0 value hp
: moves# ( -- n )   hp ;
: undo-slot ( -- a )   hp max-history 1- min /undo * cells history + ;
: last-move ( -- m )   hp 0= if -1 else history hp 1- /undo * cells + @ then ;
: last-taken ( -- v )   \ what the last move took or destroyed
   hp 0= if 0 else history hp 1- /undo * cells + cell+ @ then ;
: make-move {: m | u f t cap :}
   undo-slot to u   m u !   0 u cell+ !
   m mv>from to f   m mv>to to t
   m build? if
      side 5 *  dup 1 tally  t sq!
   else
      t sq@ to cap   cap u cell+ !
      cap if cap -1 tally then
      f sq@ t sq!   0 f sq!
   then
   hp 1+ to hp   side negate to side ;
: make-pass ( -- )   undo-slot  -1 over !  0 swap cell+ !  hp 1+ to hp  side negate to side ;
: unmake-move {: | u m f t cap :}
   hp 1- to hp  side negate to side
   undo-slot to u   u @ to m
   m -1 = if exit then
   m mv>from to f   m mv>to to t   u cell+ @ to cap
   m build? if
      t sq@ -1 tally  0 t sq!
   else
      t sq@ f sq!   cap t sq!   cap if cap 1 tally then
   then ;
: was-pass? ( -- f )   \ the entry just taken back was a pass
   undo-slot @ -1 = ;

( ---- Which cells a piece can go to ---- )
: monarch-near? ( c me -- f )   \ the Monarch of me in one of the 8 neighbors of c
   {: c me :}
   8 0 do
      c i nbr dup 0< if drop else sq@ me = if -1 unloop exit then then
   loop 0 ;
: reachable? ( x me -- f )   \ empty, a piece of the other side, or a Structure: a Monster goes there
   {: x me :}
   x 0< if 0 exit then
   x sq@ dup 0=  over me * 0< or  swap abs 5 = or ;
: takable? ( x me -- f )   \ empty, or a piece (not a Structure) of the other side: a Minister lands there
   {: x me | v :}
   x 0< if 0 exit then
   x sq@ to v
   v 0= if -1 exit then
   v me * 0<  v abs 5 <>  and ;

( ---- Move lists, for the search and the front ends ---- )
1000 constant max-moves
create mlist max-moves cells allot
0 value mtop
: mpush ( m -- )   mtop max-moves 1- min cells mlist + !  mtop 1+ to mtop ;
0 value gpass          \ -1 only the moves that take, destroy or build, 0 the others
: push-if ( from to build -- )   \ build is -1 or 0
   {: f t b :}
   b if -1 else t sq@ 0<> then  gpass = if f t b mk-move mpush then ;
: gen-king ( c me -- )
   {: c me | x :}
   8 0 do
      c i nbr to x
      x 0< 0= if x sq@ 0= if c x 0 push-if then then
   loop ;
: gen-monster ( c me -- )
   {: c me | x :}
   8 4 do
      c i nbr to x
      x me reachable? if c x 0 push-if then
   loop ;
: gen-mason ( c me -- )
   {: c me | x near :}
   c me monarch-near? to near
   8 4 do
      c i nbr to x
      x me takable? if c x 0 push-if then
   loop
   near if
      8 0 do
         c i nbr to x
         x 0< 0= if x sq@ 0= if c x -1 push-if then then
      loop
   then ;
: gen-minister ( c me -- )
   {: c me | x :}
   8 0 do
      c i nbr to x    x me takable? if c x 0 push-if then
      c i nbr2 to x   x me takable? if c x 0 push-if then
   loop ;
: gen-cell ( c me -- )
   over sq@ abs
   case
      1 of gen-king endof
      2 of gen-monster endof
      3 of gen-mason endof
      4 of gen-minister endof
      >r 2drop r>
   endcase ;
: gen-pass ( me -- )
   ncells 0 do
      i sq@ over * 0> if i over gen-cell then
   loop drop ;
: gen-moves ( me -- )   \ the legal moves of me, from mtop on: the ones that act first
   -1 to gpass  dup gen-pass   0 to gpass  gen-pass ;
: can-move? ( me -- f )
   {: me | base :}
   mtop to base   me gen-moves   mtop base <>   base to mtop ;
: move-kind ( m -- k )   \ before make-move
   dup build? if drop 4 exit then
   mv>to sq@ abs  case
      0 of 1 endof
      5 of 3 endof
      1 of 5 endof
      >r 2 r>
   endcase ;

( ---- The legal moves, for the front ends ---- )
256 constant max-legal
create legal-list max-legal cells allot
0 value #legal
: legal ( -- n )
   mtop {: base :}
   side gen-moves
   mtop base - max-legal min to #legal
   #legal 0 ?do base i + cells mlist + @  legal-list i cells + !  loop
   base to mtop  #legal ;
: legal-move ( i -- m )   cells legal-list + @ ;
: ended? ( -- f )   \ a Monarch is gone, or the game is long enough
   side kings@ 0=  other kings@ 0=  or   hp plies-limit < 0=  or ;
: settle ( -- )   \ a side that cannot move passes, if the other can
   0 to passed
   ended? if exit then
   side can-move? if exit then
   other can-move? if side to passed  make-pass then ;
: over? ( -- f )   ended?  side can-move? 0=  other can-move? 0=  and  or ;
: outcome ( -- n )   \ 0 the game goes on, 1 red wins, 2 blue wins, 3 draw: by the Structures
   over? 0= if 0 exit then
   1 structs@  -1 structs@ -  dup 0> if drop 1 exit then
   dup 0< if drop 2 exit then
   drop  -1 kings@ 0= if 1 exit then      \ a tie: the taker of the Monarch
   1 kings@ 0= if 2 exit then
   3 ;

( ---- Evaluation, from the side to move ---- )
1000000 constant win-score
create worth-tab 0 , 0 , 40 , 30 , 40 , 100 ,       \ per kind: Monster, Mason, Minister, Structure
: worth ( v -- n )   abs cells worth-tab + @ ;
: owner ( v -- p )   0< if -1 else 1 then ;
: evaluate-board ( -- n )
   {: | s v :}
   0 to s
   ncells 0 do
      i sq@ to v
      v 0<> if
         v side * 0> if s v worth + to s else s v worth - to s then
         v abs 3 = if      \ a Mason beside its Monarch can build
            i v owner monarch-near? if
               v side * 0> if s 8 + to s else s 8 - to s then
            then
         then
      then
   loop  s ;
: final-score ( -- n )   \ the game is over: the Structures, for side; a tie goes to the taker
   side structs@  other structs@ -  dup 0> if drop 100000 exit then
   dup 0< if drop -100000 exit then
   drop  other kings@ 0= if 100000 exit then
   side kings@ 0= if -100000 exit then
   0 ;

( ---- The search ---- )
3 value level        \ depth of think, in plies
0 value nodes
: alpha-beta {: alpha beta depth | base s :}
   nodes 1+ to nodes
   ended? if final-score exit then
   mtop to base  side gen-moves
   mtop base = if
      other gen-moves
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

variable mortelle-seed   20261227 mortelle-seed !
: mortelle-random ( n -- 0..n-1 )
   mortelle-seed @ 1103515245 * 12345 + dup mortelle-seed !  16 rshift 32767 and  swap mod ;
: swap-legal ( i j -- )   \ swaps two moves of the legal list
   cells legal-list + swap cells legal-list +  over @ over @ rot ! swap ! ;
: shuffle-legal ( -- )   \ the moves that act first stay first: a shuffle by halves
   #legal 1 > if #legal 1 do i  i 1+ mortelle-random swap-legal loop then ;
: think ( -- m )   \ the move of the computer for side, -1 when there is none
   {: | best alpha s :}
   legal 0= if -1 exit then
   shuffle-legal  0 legal-move to best
   #legal 1 = if best exit then
   win-score negate 1- to alpha  0 to nodes
   #legal 0 do
      i legal-move make-move
      win-score 1+ negate  alpha negate
      level 1- 0 max  alpha-beta negate to s
      unmake-move
      s alpha > if s to alpha  i legal-move to best then
   loop
   best ;

( ---- Positions ---- )
: clear-board ( -- )
   ncells 0 do 0 i sq! loop
   0 kings !  0 kings cell+ !  0 structs !  0 structs cell+ !
   0 to hp  0 to mtop  0 to passed  1 to side ;
: kind-of-char ( c -- 0..5 )
   32 or case
      [char] k of 1 endof
      [char] m of 2 endof
      [char] b of 3 endof
      [char] v of 4 endof
      [char] s of 5 endof
      0 swap
   endcase ;
: setup {: a n | k c t :}
   clear-board
   n 0 ?do
      k ncells < if
         a i + c@ to c
         c [char] . = c [char] - = or if k 1+ to k
         else
            c kind-of-char to t
            t if  t  c 97 < if 1 else -1 then *  k place  k 1+ to k then
         then
      then
   loop ;
: new-game ( -- )
   s" k bbb vmmmv ....... ......... ....... VMMMV BBB K" setup ;
new-game

( ---- Moves written down: d1-d2 a step, d1xd2 takes or destroys, d2+d3 builds ---- )
\ columns a to i (x from -4 to 4), rows 1 to 9 from the bottom (y from 4 to -4)
create ply-text 12 chars allot
0 value ptn
: p+c ( c -- )   ply-text ptn + c!  ptn 1+ to ptn ;
: p+sq ( n -- )   \ a cell: e1, i9
   dup cell-col@ 4 + [char] a + p+c
   cell-row@ negate 5 +  [char] 0 + p+c ;
: ply>s ( i -- a n )   \ the move number i of the game (0 first), pass for a pass
   /undo * cells history +  {: u | m :}
   u @ to m
   m 0< if s" pass" exit then
   0 to ptn   m mv>from p+sq
   m build? if [char] + else u cell+ @ if [char] x else [char] - then then p+c
   m mv>to p+sq   ply-text ptn ;

( ---- Counting the positions, to test the rules ---- )
: perft {: depth | base n :}
   depth 0= if 1 exit then
   ended? if 1 exit then
   mtop to base  side gen-moves  0 to n
   mtop base = if base to mtop  1 exit then   \ nobody counts passes here: a position of the end
   mtop base ?do i cells mlist + @ make-move  depth 1- recurse n + to n  unmake-move loop
   base to mtop  n ;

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

\ An engine for Reversi (Othello) on 8x8, in standard Forth: only words of
\ Forth 2012 (CORE, CORE EXT, LOCALS), so it loads at the layers-base prompt
\ of Lugforth and in other Forths. Used by reversi_console.fs (the terminal),
\ gfx_reversi.fs (SDL2) and ui_reversi.fs (a native window).
\
\ The rules: black begins. A move puts a disc on an empty square so that, in
\ at least one of the 8 directions, a run of discs of the other color ends on
\ a disc of yours: those discs turn over. A side that cannot move passes; the
\ game ends when neither can, and the side with more discs wins.
\
\ The squares are numbered 0 to 63, row by row from the top left (a1 is 0,
\ h1 is 7, h8 is 63). A move is written d3: the column a to h, the row 1 to 8
\ from the top.
\
\ The words for a front end:
\   new-game                  the starting position, black to move
\   setup ( a n -- )          a position: 64 letters, row by row, x black,
\                             o white, . empty (blanks are ignored); then
\                             `1 to side` or `-1 to side` says who plays
\   side ( -- 1|-1 )          who is to move: 1 black, -1 white
\   square@ ( n -- p )        0 empty, 1 black, -1 white
\   legal ( -- n )            the legal moves of side; legal-move ( i -- n )
\   legal? ( n -- f )         a move of side
\   make-move ( n -- )        plays it; unmake-move takes back the last move
\   settle ( -- )             after a move: a side with no move passes
\                             (passed: the color that passed, 0 for none)
\   discs ( p -- n )          the discs of a color, 1 black, -1 white
\   flipped# ( -- n )         the discs turned by the last move, flipped@ ( i -- n )
\   >move ( a n -- n true | false )   reads "d3", a legal move
\   move>s ( n -- a n )       writes it
\   level ( -- n )            depth of the search, 1 to 8 (value, 4 at first)
\   think ( -- n )            the move of the computer, -1 when there is none
\   outcome ( -- n )          0 the game goes on, 1 black wins, 2 white wins, 3 draw
\   moves# ( -- n )           moves and passes played   reversi-seed ( -- a )

decimal

( ---- The board: 10x10, a border around the 8x8 ---- )
9 constant off-board
create board 100 cells allot
: sq@ ( sq -- p )   cells board + @ ;
: sq! ( p sq -- )   cells board + ! ;
: n>sq ( n -- sq )   8 /mod 1+ 10 * swap 1+ + ;
: sq>n ( sq -- n )   10 /mod 1- 8 * swap 1- + ;
: square@ ( n -- p )   n>sq sq@ ;

1 value side          \ 1 black to move, -1 white
0 value passed        \ the color that has just passed, 0 for none
create dirs -11 , -10 , -9 , -1 , 1 , 9 , 10 , 11 ,
: dir@ ( i -- d )   cells dirs + @ ;

( ---- Flips: the run of discs that a move turns in one direction ---- )
: run-len {: sq d me | t k :}
   sq d + to t
   begin t sq@ me negate = while k 1+ to k  t d + to t repeat
   t sq@ me =  k 0> and if k else 0 then ;
: flips ( sq me -- n )   \ the discs that me turns by playing on sq, 0 when it is no move
   {: sq me | n :}
   sq sq@ if 0 exit then
   8 0 do sq i dir@ me run-len n + to n loop  n ;
: can-move? ( me -- f )
   {: me :}
   89 11 do i sq@ 0= if i me flips if -1 unloop exit then then loop 0 ;
: mobility ( me -- n )
   {: me | n :}
   89 11 do i sq@ 0= if i me flips if n 1+ to n then then loop n ;

( ---- Move lists, for the search and the front ends ---- )
1500 constant max-moves
create mlist max-moves cells allot
0 value mtop
: mpush ( n -- )   mtop max-moves 1- min cells mlist + !  mtop 1+ to mtop ;
: gen-moves ( me -- )   \ the legal moves of me, from mtop on
   {: me :}   89 11 do i sq@ 0= if i me flips if i sq>n mpush then then loop ;

( ---- Making and taking back a move ---- )
200 constant max-history
24 constant /undo               \ the square (-1 for a pass), the count, the discs turned
create history max-history /undo * cells allot
0 value hp
: moves# ( -- n )   hp ;
: undo-slot ( -- a )   hp max-history 1- min /undo * cells history + ;
: flipped# ( -- n )   hp 0= if 0 exit then  history hp 1- /undo * cells + cell+ @ ;
: flipped@ ( i -- n )   history hp 1- /undo * cells + 2 cells + swap cells + @ sq>n ;
: make-move {: n | u sq cnt d k t :}
   undo-slot to u  n u !  n n>sq to sq
   8 0 do
     i dir@ to d  sq d side run-len to k
     k 0 ?do
       sq d i 1+ * + to t  side t sq!  t u 2 cnt + cells + !  cnt 1+ to cnt
     loop
   loop
   side sq sq!  cnt u cell+ !
   hp 1+ to hp  side negate to side ;
: make-pass ( -- )   undo-slot  -1 over !  0 swap cell+ !  hp 1+ to hp  side negate to side ;
: unmake-move {: | u :}
   hp 1- to hp  side negate to side
   undo-slot to u
   u @ -1 = if exit then
   0 u @ n>sq sq!
   u cell+ @ 0 ?do side negate  u 2 i + cells + @ sq! loop ;
: was-pass? ( -- f )   \ the entry just taken back was a pass
   undo-slot @ -1 = ;

( ---- The legal moves, for the front ends ---- )
create legal-list 64 cells allot
0 value #legal
: legal ( -- n )
   mtop {: base :}
   side gen-moves
   mtop base - 64 min to #legal
   #legal 0 ?do base i + cells mlist + @  legal-list i cells + ! loop
   base to mtop  #legal ;
: legal-move ( i -- n )   cells legal-list + @ ;
: legal? ( n -- f )   n>sq side flips 0> ;
: settle ( -- )   \ a side that cannot move passes, if the other can
   0 to passed
   side can-move? if exit then
   side negate can-move? if side to passed  make-pass then ;
: discs ( p -- n )   {: p | c :}  89 11 do i sq@ p = if c 1+ to c then loop  c ;
: empties ( -- n )   0 discs ;
: outcome ( -- n )
   side can-move? side negate can-move? or if 0 exit then
   1 discs -1 discs - dup 0> if drop 1 exit then
   0< if 2 else 3 then ;

( ---- Evaluation, from the side to move ---- )
create weights
   100 , -20 , 10 ,  5 ,  5 , 10 , -20 , 100 ,
   -20 , -50 , -2 , -2 , -2 , -2 , -50 , -20 ,
    10 ,  -2 , -1 , -1 , -1 , -1 ,  -2 ,  10 ,
     5 ,  -2 , -1 , -1 , -1 , -1 ,  -2 ,   5 ,
     5 ,  -2 , -1 , -1 , -1 , -1 ,  -2 ,   5 ,
    10 ,  -2 , -1 , -1 , -1 , -1 ,  -2 ,  10 ,
   -20 , -50 , -2 , -2 , -2 , -2 , -50 , -20 ,
   100 , -20 , 10 ,  5 ,  5 , 10 , -20 , 100 ,
: evaluate-board ( -- n )
   0  64 0 do i square@ i cells weights + @ * + loop
   side *   side mobility side negate mobility - 8 * + ;

( ---- The search ---- )
100000 constant win-score
4 value level        \ depth of think, in plies
0 value nodes
: final-score ( -- n )   \ the game is over: the discs, for side
   1 discs -1 discs - side * 1000 * ;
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

variable reversi-seed   20261219 reversi-seed !
: reversi-random ( n -- 0..n-1 )
   reversi-seed @ 1103515245 * 12345 + dup reversi-seed !  16 rshift 32767 and  swap mod ;
: swap-legal ( i j -- )   \ swaps two moves of the legal list
   cells legal-list + swap cells legal-list +  over @ over @ rot ! swap ! ;
: shuffle-legal ( -- )
   #legal 1 > if #legal 1 do i  i 1+ reversi-random swap-legal loop then ;
: think ( -- n )   \ the move of the computer for side, -1 when there is none
   {: | best alpha s :}
   legal 0= if -1 exit then
   shuffle-legal  0 legal-move to best
   #legal 1 = if best exit then
   win-score negate 1- to alpha  0 to nodes
   #legal 0 do
     i legal-move make-move
     win-score 1+ negate  alpha negate
     empties 7 < if 99 else level 1- 0 max then  alpha-beta negate to s
     unmake-move
     s alpha > if s to alpha  i legal-move to best then
   loop
   best ;

( ---- Reading and writing moves: d3 ---- )
: >move {: a n :}   \ a legal move of side
   n 2 <> if false exit then
   a c@ dup [char] A [char] H 1+ within if 32 + then  [char] a -
   a 1+ c@ [char] 1 -
   2dup 0 8 within swap 0 8 within and 0= if 2drop false exit then
   8 * +  dup legal? if true else drop false then ;
create move-text 2 chars allot
: move>s ( n -- a n )
   8 /mod [char] 1 + move-text 1+ c!  [char] a + move-text c!  move-text 2 ;

( ---- Positions: 64 letters, x black, o white, . empty ---- )
: clear-board ( -- )
   100 0 do off-board i sq! loop
   64 0 do 0 i n>sq sq! loop
   0 to hp  0 to mtop  0 to passed ;
: setup {: a n | k c :}
   clear-board  1 to side
   n 0 ?do
     k 64 < if
       a i + c@ to c
       c [char] x = c [char] X = or if 1 k n>sq sq!  k 1+ to k
       else c [char] o = c [char] O = or if -1 k n>sq sq!  k 1+ to k
       else c [char] . = c [char] - = or if k 1+ to k then then then
     then
   loop ;
: new-game ( -- )
   s" ........ ........ ........ ...ox... ...xo... ........ ........ ........" setup ;
new-game

( ---- Counting the positions, to test the rules ---- )
: perft {: depth | base n :}
   depth 0= if 1 exit then
   mtop to base  side gen-moves  0 to n
   mtop base = if
      base to mtop  1 exit   \ nobody counts passes here: a position of the end
   then
   mtop base ?do i cells mlist + @ make-move  depth 1- recurse n + to n  unmake-move loop
   base to mtop  n ;

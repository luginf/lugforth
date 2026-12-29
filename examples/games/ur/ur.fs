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
\ An engine for the Royal Game of Ur, in standard Forth (CORE, CORE EXT,
\ LOCALS), so it loads at the layers-base prompt of Lugforth and in other
\ Forths. Used by ur_play.fs, gfx_ur.fs and ui_ur.fs.
\
\ The game is some 4500 years old; its rules are lost in part. These are the
\ reconstruction of Irving Finkel (British Museum), as played today:
\
\  * two sides of 7 pieces; four tetrahedral dice with two marked corners out
\    of four: the pieces move 0 to 4 squares (1, 4, 6, 4, 1 chances in 16);
\  * each side has a path of 14 squares: 4 of its own (squares 1 to 4), the 8
\    of the middle row, shared (5 to 12), then 2 of its own (13 and 14). A
\    piece leaves the board only with the exact number (to 15);
\  * one roll moves one piece: a new one in, or one on the board. One must move
\    when one can. A roll of 0, or no move: the turn is lost;
\  * a piece never lands on a piece of its own; landing on the other side in
\    the middle row sends that piece back to the start;
\  * squares 4, 8 and 14 are rosettes: land on one, roll again. A piece on the
\    rosette of the middle (8) cannot be taken;
\  * the first side with its 7 pieces out wins.
\
\ Since the pieces of a side are alike, the state is how many stand at each
\ place of its path (0 waiting, 1 to 14 the board, 15 out), and a move is the
\ place a piece leaves (0 to 14), -1 for a turn lost. Sides are 1 (white, the
\ first to play) and -1 (black).
\
\ The words for a front end:
\   new-game                  all pieces waiting, white to roll
\   side ( -- 1|-1 )          who is to play
\   at@ ( p n -- count )      the pieces of side p at place n of its path
\   die ( -- n )              the roll to play, -1 before it
\   roll-dice ( -- )          rolls: die, dice-mask (which of the 4 dice count)
\   set-die ( n -- )          the roll given (tests)
\   can? ( from -- f )        may a piece of side leave that place, with die
\   moves-left ( -- n )       the number of places a piece may leave
\   make-move ( from -- )     plays it, -1 loses the turn; unmake-move takes it back
\   move-kind ( from -- k )   1 a step, 2 takes, 3 to a rosette, 4 out (before make-move)
\   outcome ( -- n )          0 the game goes on, 1 white wins, 2 black wins
\   moves# ( -- n )           turns played (rolls used)
\   ply>s ( i -- a n )        the turn i as text: 3 in-3, 2 5x7, 4 4-8*, 0 pass
\   ply-side ( i -- 1|-1 )    who played it
\   level ( -- n )            depth of the search, 1 to 4 (value, 3 at first)
\   think ( -- from )         the move of the computer for side, -1 when none
\   ur-seed ( -- a )          the seed of the dice

decimal

7 constant pieces#
15 constant out-place
8 constant safe-place

( ---- The state ---- )
create places 32 cells allot              \ 16 per side: white, then black
: slot ( p n -- a )   swap 0< 16 and + cells places + ;
: at@ ( p n -- count )   slot @ ;
: at+! ( d p n -- )   slot +! ;
1 value side
-1 value die
0 value dice-mask          \ bit i: the die i shows a marked corner
: shared? ( n -- f )   5 13 within ;
: rosette? ( n -- f )   dup 4 = over 8 = or swap 14 = or ;

( ---- The history ---- )
2048 constant max-history             \ a ring: older turns are forgotten
4 constant /turn                      \ side, die, from, taken
create history max-history /turn * cells allot
0 value hp
: moves# ( -- n )   hp ;
: turn-slot ( i -- a )   max-history 1- and /turn * cells history + ;
: ply-side ( i -- p )   turn-slot @ ;
: ply-die ( i -- n )    turn-slot cell+ @ ;
: ply-from ( i -- n )   turn-slot 2 cells + @ ;
: ply-taken ( i -- f )  turn-slot 3 cells + @ ;

( ---- The moves ---- )
: can? {: from | dst :}   ( from -- f )
   die 1 <  from 0< or  from 14 > or if 0 exit then
   side from at@ 0= if 0 exit then
   from die + to dst
   dst out-place > if 0 exit then
   dst out-place = if -1 exit then
   side dst at@ if 0 exit then
   dst safe-place =  side negate safe-place at@ 0<>  and 0= ;
: moves-left ( -- n )   0  15 0 do i can? if 1+ then loop ;
: takes? {: n :}   ( n -- f )
   n shared?  n safe-place <>  and  side negate n at@ 0<>  and ;
: move-kind ( from -- k )
   die +  dup out-place = if drop 4 exit then
   dup takes? if drop 2 exit then
   rosette? if 3 else 1 then ;
: make-move {: from | u dst cap :}   ( from -- )
   0 to cap
   hp turn-slot to u
   side u !  die u cell+ !  from u 2 cells + !
   from 0< if
      side negate to side
   else
      from die + to dst
      dst takes? if
         -1 to cap   -1 side negate dst at+!   1 side negate 0 at+!
      then
      -1 side from at+!   1 side dst at+!
      dst rosette? 0= if side negate to side then
   then
   cap u 3 cells + !
   -1 to die   hp 1+ to hp ;
: unmake-move {: | u from dst :}   ( -- )
   hp 1- to hp   hp turn-slot to u
   u @ to side   u cell+ @ to die   u 2 cells + @ to from
   from 0< if exit then
   from die + to dst
   -1 side dst at+!   1 side from at+!
   u 3 cells + @ if 1 side negate dst at+!   -1 side negate 0 at+! then ;

: outcome ( -- n )
   1 out-place at@ pieces# = if 1 exit then
   -1 out-place at@ pieces# = if 2 exit then
   0 ;

( ---- The dice ---- )
variable ur-seed   20261229 ur-seed !
: ur-bit ( -- 0|1 )   ur-seed @ 1103515245 * 12345 + dup ur-seed !  16 rshift 1 and ;
: mask>die ( mask -- n )   0  4 0 do  over i rshift 1 and +  loop  nip ;
: set-mask ( mask -- )   dup to dice-mask  mask>die to die ;
\ the rolls are kept, one per turn: a turn taken back gets the same roll again,
\ so undo is not a way to try another one
create tape max-history cells allot
0 value taped
: tape-slot ( i -- a )   max-history 1- and cells tape + ;
: roll-dice ( -- )
   hp taped < 0= if
      0  4 0 do  ur-bit i lshift or  loop  hp tape-slot !
      hp 1+ to taped
   then
   hp tape-slot @ set-mask ;
: set-die ( n -- )   1 over lshift 1- to dice-mask  to die ;

: clear-board ( -- )
   places 32 cells erase   1 to side  -1 to die  0 to hp  0 to taped  0 to dice-mask ;
: new-game ( -- )
   clear-board   pieces# 1 0 slot !   pieces# -1 0 slot ! ;
new-game

( ---- Turns written down ---- )
create ply-text 16 chars allot
0 value ptn
: p+c ( c -- )   ply-text ptn + c!  ptn 1+ to ptn ;
: p+n ( n -- )   dup 9 > if dup 10 / [char] 0 + p+c then  10 mod [char] 0 + p+c ;
: p+in ( -- )   [char] i p+c [char] n p+c ;
: p+out ( -- )   [char] o p+c [char] u p+c [char] t p+c ;
: ply>s {: i | from dst :}   ( i -- a n )
   0 to ptn   i ply-die p+n  bl p+c
   i ply-from to from
   from 0< if s" pass" ply-text ptn + swap move  ptn 4 + to ptn  ply-text ptn exit then
   from i ply-die + to dst
   from if from p+n else p+in then
   i ply-taken if [char] x else [char] - then p+c
   dst out-place = if p+out else dst p+n then
   dst rosette? if [char] * p+c then
   ply-text ptn ;

( ---- Evaluation, for the side p ---- )
create ways 1 , 4 , 6 , 4 , 1 ,          \ out of 16
: ways@ ( k -- n )   cells ways + @ ;
: risk {: p n | r :}   \ chances in 16 that the other side reaches the place n
   0 to r
   n shared? 0=  n safe-place = or if 0 exit then
   5 1 do  n i - 0< 0= if p negate n i - at@ if r i ways@ + to r then then  loop
   r ;
: place-value {: p n :}   ( p n -- v )
   n out-place = if 200 exit then
   n 10 *
   n safe-place = if 30 + then
   n 12 > if 15 + then
   p n risk  n 10 * 20 +  * 24 /  - ;
: side-value {: p | v :}
   0 to v
   16 1 do  p i at@ if p i place-value p i at@ * v + to v then  loop  v ;
100000 constant win-score
: evaluate-for {: p :}   ( p -- v )
   outcome ?dup if 1 = p 1 = = if win-score else win-score negate then exit then
   p side-value  p negate side-value - ;

( ---- The search: expectiminimax on the dice ---- )
3 value level        \ the depth of think, in turns
0 value me                 \ the side the values are for
defer expect               ( depth -- v ) \ before a roll
: best-for-roll {: depth | best v any mine :}   ( depth -- v ) \ die is set
   side me = to mine
   mine if win-score negate 2* else win-score 2* then to best
   15 0 do
      i can? if
         -1 to any
         i make-move   depth 1- expect to v   unmake-move
         mine if v best > else v best < then if v to best then
      then
   loop
   any if best exit then
   -1 make-move   depth 1- expect to v   unmake-move   v ;
: expect-roll {: depth | sum k old :}   ( depth -- v )
   depth 1 <  outcome 0<>  or if me evaluate-for exit then
   die to old
   0 to sum  0 to k
   begin k 5 < while
      k to die   depth best-for-roll  k ways@ *  sum + to sum
      k 1+ to k
   repeat
   old to die
   sum 16 / ;
' expect-roll is expect

: think {: | best v from :}   ( -- from )
   side to me   -1 to from   win-score negate 2* to best
   15 0 do
      i can? if
         i make-move   level 1- expect to v   unmake-move
         v best > if v to best  i to from then
      then
   loop
   from ;

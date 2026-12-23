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

\ An engine for the game of draughts on a board of 10x10 (the French rules,
\ which are the international ones), in standard Forth: only words of Forth
\ 2012 (CORE, CORE EXT, LOCALS), so it loads at the layers-base prompt of
\ Lugforth and in other Forths. Used by draughts_console.fs (the terminal),
\ gfx_draughts.fs (SDL2) and ui_draughts.fs (a native window).
\
\ The rules: white begins; a man moves one square forward on a diagonal and
\ takes forward and backward; a king flies along a diagonal, takes from a
\ distance and lands on any free square beyond. Taking is compulsory, and
\ the sequence that takes the most pieces must be played (a king counts as a
\ man). Pieces taken leave the board at the end of the sequence, and cannot
\ be jumped twice. A man becomes a king when it ends its move on the last
\ row. A side that cannot move loses. Draws: 25 moves of each side with
\ kings only, without a capture or a man moved; a king against a king. Not
\ the repetition of a position, nor the endings of 16 moves.
\
\ The squares are numbered 1 to 50 (Manoury): 1 to 5 the top row, black's
\ side, from the left. Moves are written 32-28, and 28x19 for a capture
\ (only the first and the last squares).
\
\ The words for a front end:
\   new-game                  the starting position, white to move
\   setup ( a n -- )          a position in the FEN of PDN: W:W31,32,K45:B1,2
\   side ( -- 1|-1 )          who is to move: 1 white, -1 black
\   square@ ( n -- p )        the square n (1..50): 0 empty, 1 man, 2 king,
\                             positive for white, negative for black
\   legal ( -- n )            the legal moves; legal-move ( i -- m )
\   make-move ( m -- )        plays a move; unmake-move takes back the last one
\   m-from m-to ( m -- n )    the squares of a move, 1..50; m-count ( m -- n )
\   m-taken ( m k -- n )      the square of its k-th piece taken
\   >move ( a n -- m true | false )   reads "32-28", "28x19", "28x17x39"
\   move>s ( m -- a n )       writes it
\   level ( -- n )            depth of the search, 1 to 10 (value, 6 at first)
\   think ( -- m )            the move of the computer, 0 when there is none
\   outcome ( -- n )          0 the game goes on, 1 the side to move has lost,
\                             2 draw by the 25 moves rule, 3 king against king
\   moves# ( -- n ) half moves played   draughts-seed ( -- a )

decimal

( ---- The board: 12x12, a border around the 10x10 ---- )
9 constant off-board
create board 144 cells allot
: sq@ ( sq -- p )   cells board + @ ;
: sq! ( p sq -- )   cells board + ! ;
: rc>sq ( row col -- sq )   1+ swap 1+ 12 * + ;
: sq-row ( sq -- row )   12 / 1- ;
: sq-col ( sq -- col )   12 mod 1- ;
: num>sq ( n -- sq )   \ 1..50: row 0 at the top, the dark squares only
   1- 5 /mod  swap 2*  over 1 and 0= if 1+ then  rc>sq ;
: sq>num ( sq -- n )   dup sq-row 5 *  swap sq-col 2/ +  1+ ;
: square@ ( n -- p )   num>sq sq@ ;

1 value side          \ 1 white to move, -1 black
0 value quiet         \ half moves with kings only, no capture: 50 is a draw
create dirs -13 , -11 , 11 , 13 ,   \ up-left, up-right, down-left, down-right
: dir@ ( i -- d )   cells dirs + @ ;
: enemy? ( p -- f )   dup off-board <> swap side * 0< and ;
: last-row ( -- row )   side 0> if 0 else 9 then ;

( ---- Moves: records of from, to, count, promotion, the squares taken ---- )
20 constant max-taken
24 constant /move
1500 constant max-moves
create mlist max-moves /move * cells allot
0 value mtop                          \ the records in use
: rec ( i -- m )   /move * cells mlist + ;
: m-from-sq ( m -- sq )   @ ;
: m-to-sq ( m -- sq )   cell+ @ ;
: m-count ( m -- n )   2 cells + @ ;
: m-promo ( m -- f )   3 cells + @ ;
: m-taken-sq ( m k -- sq )   4 + cells + @ ;
: m-from ( m -- n )   m-from-sq sq>num ;
: m-to ( m -- n )   m-to-sq sq>num ;
: m-taken ( m k -- n )   m-taken-sq sq>num ;
: new-rec ( from to count -- m )   \ a record at the top of the list
   mtop max-moves 1- min rec >r
   r@ 2 cells + !  r@ cell+ !  r@ !  0 r@ 3 cells + !
   mtop 1+ max-moves 1- min to mtop  r> ;

( ---- Captures: every sequence, only the longest ones kept ---- )
create marks 144 cells allot          \ the pieces taken by the sequence in hand
: marked? ( sq -- f )   cells marks + @ ;
: mark ( sq -- )   -1 swap cells marks + ! ;
: unmark ( sq -- )   0 swap cells marks + ! ;
create path max-taken cells allot     \ the squares taken so far
0 value cap-from   0 value cap-man   0 value cap-best   0 value gen-base
: path@ ( k -- sq )   cells path + @ ;
: taken-by? ( m sq -- f )   \ the record m takes the piece of sq
   over m-count 0 ?do over i m-taken-sq over = if 2drop -1 unloop exit then loop 2drop 0 ;
: same-capture? ( m to n -- f )   \ m has the same squares as the sequence in hand
   {: m t n :}
   m m-from-sq cap-from <>  m m-to-sq t <> or  m m-count n <> or if 0 exit then
   n 0 ?do m i path@ taken-by? 0= if 0 unloop exit then loop -1 ;
: known? ( to n -- f )   \ the same capture is already in the list
   mtop gen-base ?do i rec 2 pick 2 pick same-capture? if 2drop -1 unloop exit then loop 2drop 0 ;
: emit-capture {: t n | m :}
   n cap-best < if exit then
   n cap-best > if gen-base to mtop  n to cap-best then
   t n known? if exit then
   cap-from t n new-rec to m
   cap-man  t sq-row last-row =  and m 3 cells + !
   n 0 ?do i path@ m i 4 + cells + ! loop ;
: man-jumps {: s depth | d n l found :}
   0 to found
   4 0 do
     i dir@ to d  s d + to n  n d + to l
     n sq@ enemy?  n marked? 0= and  l sq@ 0= and if
       n depth cells path + !  n mark  -1 to found
       l depth 1+ recurse
       n unmark
     then
   loop
   found 0= depth 0> and if s depth emit-capture then ;
: king-jumps {: s depth | d t l found :}
   0 to found
   4 0 do
     i dir@ to d  s d + to t
     begin t sq@ 0= while t d + to t repeat     \ the first piece on the diagonal
     t sq@ enemy?  t marked? 0= and if
       t d + to l
       begin l sq@ 0= while                       \ every free square beyond
         t depth cells path + !  t mark  -1 to found
         l depth 1+ recurse
         t unmark
         l d + to l
       repeat
     then
   loop
   found 0= depth 0> and if s depth emit-capture then ;
: piece-jumps ( sq -- )   \ the piece is lifted from its square meanwhile
   dup to cap-from  dup sq@ >r  0 over sq!
   r@ abs 1 = dup to cap-man if 0 man-jumps else 0 king-jumps then
   r> cap-from sq! ;

( ---- Moves without capture ---- )
: man-steps {: s | t m :}
   2 0 do
     side 0> if i else i 2 + then dir@ s + to t
     t sq@ 0= if s t 0 new-rec to m  t sq-row last-row = m 3 cells + ! then
   loop ;
: king-steps {: s | d t :}
   4 0 do
     i dir@ to d  s d + to t
     begin t sq@ 0= while s t 0 new-rec drop  t d + to t repeat
   loop ;
: own? ( p -- f )   dup off-board <> swap side * 0> and ;
: gen-moves ( -- )   \ the legal moves of side, from mtop on
   mtop to gen-base  0 to cap-best
   132 13 do i sq@ own? if i piece-jumps then loop
   cap-best 0= if
     132 13 do
       i sq@ own? if i sq@ abs 1 = if i man-steps else i king-steps then then
     loop
   then ;

( ---- Making and taking back a move ---- )
600 constant max-history
/move max-taken + 3 + constant /undo  \ the move, the pieces taken, piece, quiet, spare
create history max-history /undo * cells allot
0 value hp
: moves# ( -- n )   hp ;
: undo-slot ( -- a )   hp /undo * cells history + ;
: make-move {: m | u f t p :}
   undo-slot to u  m u /move cells move
   m m-from-sq to f  m m-to-sq to t  f sq@ to p
   p u /move max-taken + cells + !  quiet u /move max-taken + 1+ cells + !
   m m-count 0 ?do
     m i m-taken-sq dup sq@ u /move i + cells + !  0 swap sq!
   loop
   0 f sq!  m m-promo if p 2* else p then t sq!
   p abs 2 =  m m-count 0= and if quiet 1+ else 0 then to quiet
   hp 1+ to hp  side negate to side ;
: unmake-move {: | u :}
   hp 1- to hp  side negate to side
   undo-slot to u
   0 u m-to-sq sq!  u /move max-taken + cells + @ u m-from-sq sq!
   u m-count 0 ?do u /move i + cells + @  u i m-taken-sq sq! loop
   u /move max-taken + 1+ cells + @ to quiet ;

( ---- The legal moves, for the front ends ---- )
create legal-list 128 /move * cells allot
0 value #legal
: legal ( -- n )
   mtop {: base :}
   gen-moves
   mtop base - 128 min to #legal
   base rec legal-list #legal /move * cells move
   base to mtop  #legal ;
: legal-move ( i -- m )   /move * cells legal-list + ;

( ---- Evaluation, from the side to move ---- )
: piece-value ( sq -- n )   \ for white; a man is worth more as it goes up
   dup sq@ case
     1 of sq-row 9 swap - 3 * 100 + endof
     -1 of sq-row 3 * 100 + negate endof
     2 of drop 320 endof
     -2 of drop -320 endof
     nip 0 swap
   endcase ;
: center ( sq -- n )   \ a little for the pieces in the middle
   dup sq-col 2 8 within swap sq-row 3 7 within and if 4 else 0 then ;
: evaluate-board ( -- n )
   0 132 13 do
     i sq@ dup 0<> swap off-board <> and if
       i piece-value +  i center i sq@ 0> if + else - then
     then
   loop side * ;

( ---- The search ---- )
30000 constant win-score
6 value level        \ depth of think, in half moves
0 value nodes   0 value ply
create best-move /move cells allot
: copy-move ( m a -- )   /move cells move ;
: alpha-beta {: alpha beta depth | base s found :}
   nodes 1+ to nodes
   quiet 49 > if 0 exit then
   mtop to base  gen-moves
   mtop base = if base to mtop  win-score negate ply + exit then   \ no move: lost
   depth 0> cap-best 0> or 0= if base to mtop  evaluate-board exit then
   mtop base ?do
     i rec make-move  ply 1+ to ply
     beta negate alpha negate depth 1- 0 max recurse negate to s
     ply 1- to ply  unmake-move
     s beta < 0= if base to mtop  beta unloop exit then
     s alpha > if s to alpha then
   loop
   base to mtop  alpha ;

variable draughts-seed   20261129 draughts-seed !
: draughts-random ( n -- 0..n-1 )
   draughts-seed @ 1103515245 * 12345 + dup draughts-seed !  16 rshift 32767 and  swap mod ;
create swap-buf /move cells allot
: swap-legal ( i j -- )   \ swaps two moves of the legal list
   legal-move swap legal-move
   2dup swap-buf copy-move  over swap copy-move drop  swap-buf swap copy-move ;
: shuffle-legal ( -- )
   #legal 1 > if #legal 1 do i  i 1+ draughts-random swap-legal loop then ;
: same-move? ( m1 m2 -- f )   /move cells tuck compare 0= ;
: best-first ( -- )
   #legal 0 do i legal-move best-move same-move? if 0 i swap-legal unloop exit then loop ;
: root {: depth | alpha s :}
   win-score negate 1- to alpha
   #legal 0 do
     i legal-move make-move  1 to ply
     win-score 1+ negate  alpha negate  depth 1- alpha-beta negate to s
     0 to ply  unmake-move
     s alpha > if s to alpha  i legal-move best-move copy-move then
   loop ;
: think ( -- m )   \ the move of the computer for side, 0 when there is none
   legal 0= if 0 exit then
   shuffle-legal  0 legal-move best-move copy-move  0 to nodes
   #legal 1 = if best-move exit then
   level 1 max 1+ 1 do i root best-first loop
   best-move ;

( ---- The end of a game ---- )
: lone-kings? {: | w b men :}   \ a king against a king
   132 13 do
     i sq@ dup 0<> over off-board <> and if
       dup abs 1 = if men 1+ to men then
       0> if w 1+ to w else b 1+ to b then
     else drop then
   loop
   w 1 = b 1 = and men 0= and ;
: outcome ( -- n )
   legal 0= if 1 exit then
   quiet 49 > if 2 exit then
   lone-kings? if 3 exit then 0 ;

( ---- Reading and writing moves: 32-28, 28x19, 28x17x39 ---- )
0 value pa   0 value pn                 \ the text being read
: rd-c ( -- c | 0 )   pn if pa c@ else 0 then ;
: rd-next ( -- )   pa char+ to pa  pn 1- to pn ;
: digit? ( c -- f )   [char] 0 [char] 9 1+ within ;
: rd-num ( -- n true | false )
   rd-c digit? 0= if false exit then
   0 begin rd-c digit? while 10 * rd-c [char] 0 - + rd-next repeat true ;
: >move {: a n | f t :}   \ a legal move of side: its first and last squares
   a to pa  n to pn  0 to t
   rd-num 0= if false exit then to f
   begin pn 0> while
     rd-c dup [char] - = over [char] x = or over [char] X = or swap bl = or
     0= if false exit then
     rd-next  rd-num 0= if false exit then to t
   repeat
   f 1 51 within t 1 51 within and 0= if false exit then
   legal 0 ?do
     i legal-move dup m-from f = over m-to t = and if true unloop exit then drop
   loop false ;
create move-text 12 chars allot   0 value mt#
: mt-c ( c -- )   move-text mt# chars + c!  mt# 1+ to mt# ;
: mt-n ( n -- )   dup 9 > if dup 10 / [char] 0 + mt-c then 10 mod [char] 0 + mt-c ;
: move>s ( m -- a n )
   0 to mt#  dup m-from mt-n  dup m-count if [char] x else [char] - then mt-c
   m-to mt-n  move-text mt# ;

( ---- Positions in the FEN of PDN: W:W31-50:B1-20, K for a king ---- )
: clear-board ( -- )
   144 0 do off-board i sq!  0 i cells marks + ! loop
   10 0 do 10 0 do 0 j i rc>sq sq! loop loop ;
: setup {: a n | color king f t :}
   a to pa  n to pn  clear-board  0 to hp  0 to quiet  0 to mtop  1 to color
   rd-c [char] B = if -1 else 1 then to side  rd-next
   begin pn 0> while
     rd-c [char] : = if rd-next then
     rd-c [char] W = if 1 to color rd-next then
     rd-c [char] B = if -1 to color rd-next then
     begin pn 0> rd-c [char] : <> and while
       rd-c [char] , = if rd-next then
       0 to king  rd-c [char] K = if -1 to king rd-next then
       rd-num if
         dup to f to t
         rd-c [char] - = if rd-next rd-num if to t then then
         t 1+ f ?do i 1 51 within if color king if 2* then i num>sq sq! then loop
       else rd-c if rd-next then then
     repeat
   repeat ;
: new-game ( -- )   s" W:W31-50:B1-20" setup ;
new-game

( ---- Counting the positions, to test the rules ---- )
: perft {: depth | base n :}
   depth 0= if 1 exit then
   mtop to base  gen-moves  0 to n
   mtop base ?do i rec make-move  depth 1- recurse n + to n  unmake-move loop
   base to mtop  n ;

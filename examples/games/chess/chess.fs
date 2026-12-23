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

\ A chess engine in standard Forth: only words of Forth 2012 (CORE, CORE EXT,
\ LOCALS), so it loads at a minimal prompt of Lugforth
\ and in other Forths. Used by chess_console.fs (the terminal), gfx_chess.fs
\ (SDL2) and ui_chess.fs (a native window).
\
\ The board is a 10x12 mailbox: a1 is 21, h1 28, a8 91, h8 98, and the border
\ holds off-board. Pieces: 1 pawn, 2 knight, 3 bishop, 4 rook, 5 queen,
\ 6 king, positive for white, negative for black, 0 an empty square.
\ The search is an alpha-beta with iterative deepening and a search of the
\ captures at the leaves; the evaluation is the material and the tables of
\ the "simplified evaluation function" of the chess programming wiki, kept up
\ to date at each move. All the rules are there: castling, en passant,
\ promotion, checkmate, stalemate, the 50 moves rule and insufficient
\ material; not the repetition of a position.
\
\ The words for a front end:
\   new-game                  the starting position, white to move
\   fen! ( a n -- )           a position written in FEN
\   side ( -- 1|-1 )          who is to move: 1 white, -1 black
\   piece@ ( file rank -- p ) file and rank from 0 (a1 is 0 0)
\   legal ( -- n )            the legal moves; legal-move ( i -- m )
\   make-move ( m -- )        plays a move; unmake-move takes back the last one
\   >move ( a n -- m true | false )   reads "e2e4", "e7e8n": a legal move
\   move>s ( m -- a n )       writes it; m-from m-to ( m -- sq ) its squares
\   level ( -- n )            depth of the search, 1 to 6 (value, 3 at first)
\   think ( -- m )            the move of the computer, 0 when there is none
\   outcome ( -- n )          0 the game goes on, 1 checkmate, 2 stalemate,
\                             3 draw by the 50 moves rule, 4 by material
\   in-check? ( -- f )   moves# ( -- n ) half moves played   chess-seed ( -- a )

decimal

( ---- Pieces and the board ---- )
1 constant pawn   2 constant knight   3 constant bishop
4 constant rook   5 constant queen    6 constant king
7 constant off-board

create board 120 cells allot
: sq@ ( sq -- p )   cells board + @ ;
: sq! ( p sq -- )   cells board + ! ;
: >sq ( file rank -- sq )   10 * + 21 + ;
: sq-file ( sq -- n )   21 - 10 mod ;
: sq-rank ( sq -- n )   21 - 10 / ;
: >64 ( sq -- i )   dup sq-rank 8 * swap sq-file + ;   \ a1 0 ... h8 63
: piece@ ( file rank -- p )   >sq sq@ ;

1 value side          \ 1 white to move, -1 black
0 value castling      \ 1 white O-O, 2 white O-O-O, 4 black O-O, 8 black O-O-O
0 value ep-sq         \ the square a pawn can take en passant, 0 for none
0 value halfmove      \ half moves since the last capture or pawn move
0 value eval-score    \ material and tables, from white's side
25 value wk-sq   95 value bk-sq   \ where the kings are
: king-sq ( color -- sq )   0> if wk-sq else bk-sq then ;

\ The castling rights that stay after a move from or to a square.
create cmask 120 cells allot
: cmask! ( mask sq -- )   cells cmask + ! ;
: init-cmask ( -- )
   120 0 do 15 i cmask! loop
   12 25 cmask!  14 28 cmask!  13 21 cmask!   \ e1 h1 a1
   3 95 cmask!   11 98 cmask!  7 91 cmask! ;  \ e8 h8 a8
init-cmask

( ---- Evaluation: values and tables, from white's side, rank 8 first ---- )
create pvalue 0 , 100 , 320 , 330 , 500 , 900 , 20000 ,
create pst
\ pawn
  0   0   0   0   0   0   0   0 ,  ,  ,  ,  ,  ,  ,  ,
 50  50  50  50  50  50  50  50 ,  ,  ,  ,  ,  ,  ,  ,
 10  10  20  30  30  20  10  10 ,  ,  ,  ,  ,  ,  ,  ,
  5   5  10  25  25  10   5   5 ,  ,  ,  ,  ,  ,  ,  ,
  0   0   0  20  20   0   0   0 ,  ,  ,  ,  ,  ,  ,  ,
  5  -5 -10   0   0 -10  -5   5 ,  ,  ,  ,  ,  ,  ,  ,
  5  10  10 -20 -20  10  10   5 ,  ,  ,  ,  ,  ,  ,  ,
  0   0   0   0   0   0   0   0 ,  ,  ,  ,  ,  ,  ,  ,
\ knight
-50 -40 -30 -30 -30 -30 -40 -50 ,  ,  ,  ,  ,  ,  ,  ,
-40 -20   0   0   0   0 -20 -40 ,  ,  ,  ,  ,  ,  ,  ,
-30   0  10  15  15  10   0 -30 ,  ,  ,  ,  ,  ,  ,  ,
-30   5  15  20  20  15   5 -30 ,  ,  ,  ,  ,  ,  ,  ,
-30   0  15  20  20  15   0 -30 ,  ,  ,  ,  ,  ,  ,  ,
-30   5  10  15  15  10   5 -30 ,  ,  ,  ,  ,  ,  ,  ,
-40 -20   0   5   5   0 -20 -40 ,  ,  ,  ,  ,  ,  ,  ,
-50 -40 -30 -30 -30 -30 -40 -50 ,  ,  ,  ,  ,  ,  ,  ,
\ bishop
-20 -10 -10 -10 -10 -10 -10 -20 ,  ,  ,  ,  ,  ,  ,  ,
-10   0   0   0   0   0   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10   0   5  10  10   5   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10   5   5  10  10   5   5 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10   0  10  10  10  10   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10  10  10  10  10  10  10 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10   5   0   0   0   0   5 -10 ,  ,  ,  ,  ,  ,  ,  ,
-20 -10 -10 -10 -10 -10 -10 -20 ,  ,  ,  ,  ,  ,  ,  ,
\ rook
  0   0   0   0   0   0   0   0 ,  ,  ,  ,  ,  ,  ,  ,
  5  10  10  10  10  10  10   5 ,  ,  ,  ,  ,  ,  ,  ,
 -5   0   0   0   0   0   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
 -5   0   0   0   0   0   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
 -5   0   0   0   0   0   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
 -5   0   0   0   0   0   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
 -5   0   0   0   0   0   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
  0   0   0   5   5   0   0   0 ,  ,  ,  ,  ,  ,  ,  ,
\ queen
-20 -10 -10  -5  -5 -10 -10 -20 ,  ,  ,  ,  ,  ,  ,  ,
-10   0   0   0   0   0   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10   0   5   5   5   5   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
 -5   0   5   5   5   5   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
  0   0   5   5   5   5   0  -5 ,  ,  ,  ,  ,  ,  ,  ,
-10   5   5   5   5   5   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
-10   0   5   0   0   0   0 -10 ,  ,  ,  ,  ,  ,  ,  ,
-20 -10 -10  -5  -5 -10 -10 -20 ,  ,  ,  ,  ,  ,  ,  ,
\ king
-30 -40 -40 -50 -50 -40 -40 -30 ,  ,  ,  ,  ,  ,  ,  ,
-30 -40 -40 -50 -50 -40 -40 -30 ,  ,  ,  ,  ,  ,  ,  ,
-30 -40 -40 -50 -50 -40 -40 -30 ,  ,  ,  ,  ,  ,  ,  ,
-30 -40 -40 -50 -50 -40 -40 -30 ,  ,  ,  ,  ,  ,  ,  ,
-20 -30 -30 -40 -40 -30 -30 -20 ,  ,  ,  ,  ,  ,  ,  ,
-10 -20 -20 -20 -20 -20 -20 -10 ,  ,  ,  ,  ,  ,  ,  ,
 20  20   0   0   0   0  20  20 ,  ,  ,  ,  ,  ,  ,  ,
 20  30  10   0   0  10  30  20 ,  ,  ,  ,  ,  ,  ,  ,

\ A row of the source pushes 8 numbers, and the commas store them from the
\ last: each row is reversed in memory. pst@ reads it back the right way.
: pst@ ( kind i -- n )   \ i: 0 is a8 ... 63 h1, as written above
   dup 7 and 7 swap - swap 7 invert and +   \ the column, reversed
   swap 1- 64 * + cells pst + @ ;
\ What the piece p on the square sq adds to the score of white.
: pval ( p sq -- n )
   >64 swap dup 0= if 2drop 0 exit then
   dup 0> if  dup >r swap 56 xor pst@  r> cells pvalue + @ +
   else  negate dup >r swap pst@  r> cells pvalue + @ +  negate  then ;

( ---- Moves: from + to * 128 + promotion * 16384 + flag * 131072 ---- )
\ flag: 0 a plain move, 1 en passant, 2 castling, 3 a pawn two squares ahead
: pack-move ( from to promo flag -- m )   17 lshift swap 14 lshift or swap 7 lshift or or ;
: m-from ( m -- sq )   127 and ;
: m-to ( m -- sq )   7 rshift 127 and ;
: m-promo ( m -- kind )   14 rshift 7 and ;
: m-flag ( m -- n )   17 rshift 3 and ;

create knight-dirs -21 , -19 , -12 , -8 , 8 , 12 , 19 , 21 ,
create king-dirs   -11 , -10 , -9 , -1 , 1 , 9 , 10 , 11 ,
create bishop-dirs -11 , -9 , 9 , 11 ,
create rook-dirs   -10 , -1 , 1 , 10 ,
: dir@ ( table i -- d )   cells + @ ;

( ---- Attacks ---- )
\ The first piece met from sq in the direction d (off-board at the border).
: first-piece ( sq d -- p )
   swap begin over + dup sq@ 0= while repeat  sq@ nip ;
: slider-at? {: p kind color -- f :}   \ p is that slider or a queen of that color
   kind color * p =  queen color * p =  or ;
: attacked? {: s by -- f :}   \ is the square s attacked by the color by?
   by 0> if  s 9 - sq@ pawn =  s 11 - sq@ pawn =  or
   else  s 9 + sq@ pawn negate =  s 11 + sq@ pawn negate =  or  then
   if true exit then
   8 0 do s knight-dirs i dir@ + sq@ knight by * = if true unloop exit then loop
   8 0 do s king-dirs i dir@ + sq@ king by * = if true unloop exit then loop
   4 0 do
     s bishop-dirs i dir@ first-piece bishop by slider-at? if true unloop exit then
     s rook-dirs i dir@ first-piece rook by slider-at? if true unloop exit then
   loop false ;
: in-check? ( -- f )   side king-sq side negate attacked? ;
: left-in-check? ( -- f )   side negate king-sq side attacked? ;   \ after a move

( ---- The list of moves, shared by every level of the search ---- )
4096 constant max-moves
create mlist max-moves cells allot
create mscore max-moves cells allot   \ to try the best looking moves first
0 value mtop
0 value captures-only                 \ true at the leaves: captures, promotions
: order-score ( m -- n )   \ promotions, then captures by the value taken
   dup m-promo if drop 9000 exit then
   dup m-flag 1 = if drop 1599 exit then
   dup m-to sq@ abs dup 0= if 2drop 0 exit then
   cells pvalue + @ 16 *  swap m-from sq@ abs - ;
: add-move ( from to promo flag -- )
   pack-move dup mtop cells mlist + !
   order-score mtop cells mscore + !
   mtop 1+ to mtop ;
: enemy? ( p -- f )   dup off-board <> swap side * 0< and ;
: last-rank? ( sq -- f )   sq-rank side 0> if 7 else 0 then = ;
: add-pawn ( from to -- )   \ on the last rank: the four promotions
   dup last-rank? if
     2dup queen 0 add-move
     captures-only 0= if
       2dup rook 0 add-move  2dup bishop 0 add-move  2dup knight 0 add-move
     then 2drop
   else 0 0 add-move then ;
: gen-pawn {: f | t :}
   f side 10 * + to t
   t sq@ 0= if
     t last-rank? captures-only 0= or if f t add-pawn then
     captures-only 0= if
       f sq-rank side 0> if 1 else 6 then =  t side 10 * + sq@ 0=  and if
         f t side 10 * + 0 3 add-move
       then
     then
   then
   t 1- sq@ enemy? if f t 1- add-pawn then
   t 1+ sq@ enemy? if f t 1+ add-pawn then
   ep-sq if
     t 1- ep-sq = if f t 1- 0 1 add-move then
     t 1+ ep-sq = if f t 1+ 0 1 add-move then
   then ;
: gen-leaper {: f table | t p :}
   8 0 do
     f table i dir@ + to t  t sq@ to p
     p 0= if captures-only 0= if f t 0 0 add-move then
     else p enemy? if f t 0 0 add-move then then
   loop ;
: gen-slider {: f table n | d t p :}
   n 0 do
     table i dir@ to d  f to t
     begin t d + to t  t sq@ to p  p 0= while
       captures-only 0= if f t 0 0 add-move then
     repeat
     p enemy? if f t 0 0 add-move then
   loop ;
: free? ( sq -- f )   sq@ 0= ;
: safe? ( sq -- f )   side negate attacked? 0= ;
: gen-castle ( -- )
   captures-only if exit then
   side 0> if
     castling 1 and  26 free? and  27 free? and if
       25 safe? 26 safe? and 27 safe? and if 25 27 0 2 add-move then then
     castling 2 and  24 free? and  23 free? and  22 free? and if
       25 safe? 24 safe? and 23 safe? and if 25 23 0 2 add-move then then
   else
     castling 4 and  96 free? and  97 free? and if
       95 safe? 96 safe? and 97 safe? and if 95 97 0 2 add-move then then
     castling 8 and  94 free? and  93 free? and  92 free? and if
       95 safe? 94 safe? and 93 safe? and if 95 93 0 2 add-move then then
   then ;
: gen-moves ( -- )   \ the moves of side, legal or leaving the king in check
   99 21 do
     i sq@ dup off-board <>  over side * 0>  and if
       abs case
         pawn of i gen-pawn endof
         knight of i knight-dirs gen-leaper endof
         bishop of i bishop-dirs 4 gen-slider endof
         rook of i rook-dirs 4 gen-slider endof
         queen of i king-dirs 8 gen-slider endof
         king of i king-dirs gen-leaper endof
       endcase
     else drop then
   loop
   gen-castle ;

( ---- Making and taking back a move ---- )
1024 constant max-history
6 constant /undo
create undo max-history /undo * cells allot
0 value hp                           \ half moves on the undo stack
: moves# ( -- n )   hp ;
: u! ( n k -- )   hp /undo * + cells undo + ! ;
: u@ ( k -- n )   hp /undo * + cells undo + @ ;
: rook-jump {: rf rt | r :}           \ the rook of a castling, with its score
   rf sq@ to r
   eval-score  r rf pval -  r rt pval +  to eval-score
   0 rf sq!  r rt sq! ;
: make-move {: m | f t p cap capsq :}
   m m-from to f  m m-to to t  f sq@ to p
   m m-flag 1 = if t side 10 * - else t then to capsq
   capsq sq@ to cap
   m 0 u!  cap 1 u!  castling 2 u!  ep-sq 3 u!  halfmove 4 u!  eval-score 5 u!
   hp 1+ to hp
   eval-score  p f pval -  cap capsq pval -  to eval-score
   0 capsq sq!  0 f sq!
   m m-promo if m m-promo side * to p then
   p t sq!  eval-score p t pval + to eval-score
   m m-flag 2 = if t f - 0> if t 1+ t 1- else t 2 - t 1+ then rook-jump then
   p abs king = if side 0> if t to wk-sq else t to bk-sq then then
   castling  f cells cmask + @ and  t cells cmask + @ and  to castling
   m m-flag 3 = if f t + 2/ else 0 then to ep-sq
   p abs pawn =  cap 0<>  or if 0 else halfmove 1+ then to halfmove
   side negate to side ;
: rook-back ( from to -- )   over sq@ swap sq!  0 swap sq! ;
: unmake-move {: | m f t p cap capsq :}
   hp 1- to hp
   0 u@ to m  1 u@ to cap
   side negate to side
   m m-from to f  m m-to to t  t sq@ to p
   m m-promo if pawn side * to p then
   0 t sq!  p f sq!
   m m-flag 1 = if t side 10 * - else t then to capsq
   cap capsq sq!
   m m-flag 2 = if t f - 0> if t 1- t 1+ else t 1+ t 2 - then rook-back then
   p abs king = if side 0> if f to wk-sq else f to bk-sq then then
   2 u@ to castling  3 u@ to ep-sq  4 u@ to halfmove  5 u@ to eval-score ;

( ---- The legal moves, for the front ends ---- )
create legal-list 256 cells allot
0 value #legal
: legal ( -- n )
   mtop {: base :}
   0 to captures-only  gen-moves  0 to #legal
   mtop base ?do
     i cells mlist + @ dup make-move
     left-in-check? 0= if dup #legal cells legal-list + !  #legal 1+ to #legal then
     drop unmake-move
   loop
   base to mtop  #legal ;
: legal-move ( i -- m )   cells legal-list + @ ;

( ---- The search ---- )
30000 constant mate-score
3 value level        \ depth of think, in half moves
0 value nodes   0 value ply   0 value best-move
: xchg ( a1 a2 -- )   2dup @ swap @ rot ! swap ! ;   \ swaps two cells
: pick-best {: k | best b :}   \ brings the best looking move of k.. to k
   k to b  k cells mscore + @ to best
   mtop k 1+ ?do
     i cells mscore + @ best > if i to b  i cells mscore + @ to best then
   loop
   b k <> if
     k cells mlist + b cells mlist + xchg
     k cells mscore + b cells mscore + xchg
   then ;
: quiesce {: alpha beta | base stand m s :}   \ the captures only
   nodes 1+ to nodes
   eval-score side * to stand
   stand beta < 0= if beta exit then
   stand alpha > if stand to alpha then
   mtop to base  -1 to captures-only  gen-moves  0 to captures-only
   mtop base ?do
     i pick-best  i cells mlist + @ to m
     m make-move
     left-in-check? if unmake-move else
       beta negate alpha negate recurse negate to s  unmake-move
       s beta < 0= if base to mtop  beta unloop exit then
       s alpha > if s to alpha then
     then
   loop
   base to mtop  alpha ;
: alpha-beta {: alpha beta depth | base m s found :}
   depth 0= if alpha beta quiesce exit then
   halfmove 99 > if 0 exit then
   nodes 1+ to nodes
   mtop to base  gen-moves  0 to found
   mtop base ?do
     i pick-best  i cells mlist + @ to m
     m make-move
     left-in-check? if unmake-move else
       found 1+ to found  ply 1+ to ply
       beta negate alpha negate depth 1- recurse negate to s
       ply 1- to ply  unmake-move
       s beta < 0= if base to mtop  beta unloop exit then
       s alpha > if s to alpha then
     then
   loop
   base to mtop
   found 0= if in-check? if mate-score negate ply + else 0 then exit then
   alpha ;

variable chess-seed   20261129 chess-seed !
: chess-random ( n -- 0..n-1 )   \ a linear congruential generator
   chess-seed @ 1103515245 * 12345 + dup chess-seed !  16 rshift 32767 and  swap mod ;
: shuffle-legal ( -- )   \ so that equal moves are not always played the same way
   #legal 1 > if #legal 1 do
     i cells legal-list +  i 1+ chess-random cells legal-list +  xchg
   loop then ;
: best-first ( -- )   \ the best move found so far is tried first at the next depth
   #legal 0 do
     i legal-move best-move = if
       legal-list i cells legal-list + xchg  unloop exit
     then
   loop ;
: root {: depth | alpha m s :}
   mate-score negate 1- to alpha
   #legal 0 do
     i legal-move to m
     m make-move  1 to ply
     mate-score 1+ negate  alpha negate  depth 1- alpha-beta negate to s
     0 to ply  unmake-move
     s alpha > if s to alpha  m to best-move then
   loop ;
: think ( -- m )   \ the move of the computer for side, 0 when there is none
   legal 0= if 0 exit then
   shuffle-legal  0 legal-move to best-move  0 to nodes
   level 1 max 1+ 1 do i root best-first loop
   best-move ;

( ---- The end of a game ---- )
: insufficient? ( -- f )   \ kings alone, or a king and one minor piece
   0 99 21 do
     i sq@ dup off-board <> if
       abs dup pawn = over rook = or swap queen = or if drop false unloop exit then
       i sq@ abs dup knight = swap bishop = or if 1+ then
     else drop then
   loop 2 < ;
: outcome ( -- n )
   legal 0= if in-check? if 1 else 2 then exit then
   halfmove 99 > if 3 exit then
   insufficient? if 4 exit then 0 ;

( ---- Reading and writing moves: e2e4, e7e8q ---- )
: lower ( c -- c )   dup [char] A [char] Z 1+ within if 32 + then ;
: coord ( a -- sq true | false )
   dup c@ lower [char] a -  swap char+ c@ [char] 1 -
   2dup 0 8 within swap 0 8 within and if >sq true else 2drop false then ;
: promo-of ( c -- kind | 0 )
   lower case
     [char] q of queen endof  [char] r of rook endof
     [char] b of bishop endof [char] n of knight endof
     0 swap
   endcase ;
: >move {: a n | f t pr :}   \ a legal move of side
   n 4 < n 5 > or if false exit then
   a coord 0= if false exit then to f
   a 2 chars + coord 0= if false exit then to t
   0 to pr  n 5 = if a 4 chars + c@ promo-of to pr  pr 0= if false exit then then
   legal 0 ?do
     i legal-move dup m-from f =  over m-to t = and if
       dup m-promo pr =  over m-promo queen = pr 0= and  or if true unloop exit then
     then drop
   loop false ;
create move-text 6 chars allot
: sq>chars ( sq a -- )   \ two characters: file letter, rank digit
   over sq-file [char] a + over c!  swap sq-rank [char] 1 + swap char+ c! ;
: move>s ( m -- a n )
   dup m-from move-text sq>chars
   dup m-to move-text 2 chars + sq>chars
   m-promo dup if s" .pnbrqk" drop + c@ move-text 4 chars + c!  move-text 5
   else drop move-text 4 then ;
: piece>char ( p -- c )   \ PNBRQK white, pnbrqk black, . empty
   dup abs s" .PNBRQK" drop + c@  swap 0< if lower then ;

( ---- Positions in FEN ---- )
0 value fen-a   0 value fen-n   0 value fen-i
: fen-c ( -- c | 0 )   fen-i fen-n < if fen-a fen-i chars + c@ else 0 then ;
: fen-next ( -- )   fen-i 1+ to fen-i ;
: fen-blank ( -- )   begin fen-c bl = while fen-next repeat ;
: kind-of ( c -- kind | 0 )   \ p n b r q k, either case
   lower 0 7 1 do over s" .pnbrqk" drop i + c@ = if drop i then loop nip ;
: clear-board ( -- )
   120 0 do off-board i sq! loop
   8 0 do 8 0 do 0 i j >sq sq! loop loop ;
: recount ( -- )   \ the score and the kings, from the board
   0 99 21 do
     i sq@ dup off-board <> if
       dup king = if i to wk-sq then  dup king negate = if i to bk-sq then
       i pval +
     else drop then
   loop to eval-score ;
: fen-placement ( -- )
   0 7 {: file rank :}
   begin fen-c dup bl <> over 0<> and while
     dup [char] / = if drop 0 to file  rank 1- to rank
     else dup [char] 1 [char] 9 within if [char] 0 - file + to file
     else dup kind-of ?dup if
       swap dup lower = if negate then  file rank >sq sq!  file 1+ to file
     else drop then then then
     fen-next
   repeat drop ;
: fen-castling ( -- )
   0 to castling
   begin fen-c dup bl <> over 0<> and while
     case
       [char] K of castling 1 or to castling endof
       [char] Q of castling 2 or to castling endof
       [char] k of castling 4 or to castling endof
       [char] q of castling 8 or to castling endof
     endcase fen-next
   repeat drop ;
: fen-number ( -- n )
   0 begin fen-c dup [char] 0 [char] 9 1+ within while
     [char] 0 - swap 10 * + fen-next
   repeat drop ;
: fen! ( a n -- )   \ placement, side, castling, en passant, half moves
   to fen-n to fen-a 0 to fen-i
   clear-board  fen-placement fen-blank
   fen-c [char] b = if -1 else 1 then to side  fen-next fen-blank
   fen-castling fen-blank
   0 to ep-sq  fen-c [char] - = if fen-next
   else fen-a fen-i chars + coord if to ep-sq then fen-next fen-next then
   fen-blank fen-number to halfmove
   0 to hp  0 to mtop  recount ;
: new-game ( -- )
   s" rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1" fen! ;
new-game

( ---- Counting the positions, to test the rules ---- )
: perft {: depth | base n :}   \ the leaves of the tree of legal moves
   depth 0= if 1 exit then
   mtop to base  0 to captures-only  gen-moves  0 to n
   mtop base ?do
     i cells mlist + @ make-move
     left-in-check? 0= if depth 1- recurse n + to n then
     unmake-move
   loop
   base to mtop  n ;

\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ QARANTA, its rules and its pieces: (c) 2026 Steve Gardner (explaya),
\ https://qarantagame.itch.io/qaranta. This port (the whole folder
\ examples/games/qaranta) is under the same licence as the rules, the
\ Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC
\ 4.0): https://creativecommons.org/licenses/by-nc/4.0/
\ Share and adapt it with attribution, never for a commercial purpose.

\ An engine for QARANTA, in standard Forth: only words of Forth 2012 (CORE,
\ CORE EXT, LOCALS), so it loads at the layers-base prompt of Lugforth and
\ in other Forths. It draws nothing: ui_qaranta.fs (a window of the ui words,
\ in the browser too) is one front end, a terminal or SDL2 can be others.
\
\ The rules: two players, an 8x8 board, four pieces each, no captures.
\ A piece slides any number of free squares in its directions, without
\ jumping over a piece or a void:
\   Diamond (+)   orthogonally         Square (x)   diagonally
\   Circle (o)    in all eight         Triangle     forward, left and right
\                 directions                        (never backward)
\ The square a piece leaves becomes a void for good: nothing enters it or
\ crosses it again. Each piece moves 7 times at most (its stamina). White
\ moves first; the side that has no legal move on its turn loses. A game
\ lasts 56 half moves at most and cannot be drawn.
\ Start: white Diamond a1, Triangle c2, Square e3, Circle g4; black
\ Diamond h8, Triangle f7, Square d6, Circle b5 (the board turned round).
\
\ Squares are numbered 0 to 63: row*8+col, row 0 at the top (rank 8),
\ col 0 on the left (file a). Pieces are 0 to 7: 0-3 white, 4-7 black, in
\ the order Diamond, Triangle, Square, Circle. Moves are written e3-g5.
\
\ The words for a front end:
\   new-game                  the starting position, white to move
\   side ( -- 0|1 )           who is to move: 0 white, 1 black
\   piece-at ( sq -- p|-1 )   the piece on a square, -1 for none
\   void? ( sq -- f )         a square that has collapsed
\   piece-sq ( p -- sq )      where a piece stands
\   piece-kind ( p -- k )     0 Diamond, 1 Triangle, 2 Square, 3 Circle
\   piece-side ( p -- 0|1 )   its owner
\   stamina-left ( p -- n )   the moves it has left, 7 to 0
\   legal ( -- n )            the legal moves; legal-move ( i -- m )
\   make-move ( m -- )        plays a move; unmake-move takes back the last one
\   m-piece m-from m-to ( m -- p | sq | sq )   the parts of a move
\   >move ( a n -- m true | false )   reads "e3-g5"
\   move>s ( m -- a n )       writes it;  sq>s ( sq -- a n ) writes "e3"
\   level ( -- n )            the strength, 1 to 5 (value, 3 at first; strengths)
\   think ( -- m )            the move of the computer, 0 when there is none
\   outcome ( -- n )          0 the game goes on, 1 the side to move has lost
\   moves# ( -- n ) half moves played   qaranta-seed ( -- a )
\   clear-board  place ( p sq used -- )  void! ( sq -- )  to set a position
\                             (a piece not placed is off the board and never moves)

decimal

( ---- The board: a 10x10 grid, a border around the 8x8 ---- )
\ a cell: 0 free, 1..8 the piece 0..7 plus one, -1 off the board, -2 a void
-1 constant off-board   -2 constant collapsed
7 constant stamina
create grid 100 cells allot
: g@ ( g -- c )   cells grid + @ ;
: g! ( c g -- )   cells grid + ! ;
: rc>g ( row col -- g )   1+ swap 1+ 10 * + ;
: sq>g ( sq -- g )   8 /mod swap rc>g ;
: g>sq ( g -- sq )   10 /mod 1- 8 *  swap 1- + ;

create where 8 cells allot     \ the grid cell of each piece
create used 8 cells allot      \ the moves each piece has made
: where@ ( p -- g )   cells where + @ ;
: used@ ( p -- n )   cells used + @ ;
0 value side
: piece-kind ( p -- k )   3 and ;
: piece-side ( p -- 0|1 )   2 rshift ;
: piece-sq ( p -- sq )   where@ g>sq ;
: stamina-left ( p -- n )   stamina swap used@ - ;
: piece-at ( sq -- p|-1 )   sq>g g@ dup 0> if 1- else drop -1 then ;
: void? ( sq -- f )   sq>g g@ collapsed = ;

: clear-board ( -- )
   100 0 do off-board i g! loop
   8 0 do 8 0 do 0 j i rc>g g! loop loop
   8 0 do stamina i cells used + !  0 i cells where + ! loop ;   \ absent: tired
: place {: p sq n -- :}   \ the piece p on the square sq, n moves made
   sq sq>g  dup p cells where + !  p 1+ swap g!  n p cells used + ! ;
: void! ( sq -- )   collapsed swap sq>g g! ;

( ---- Directions: steps on the grid ---- )
create all-dirs -10 , 10 , 1 , -1 , -9 , -11 , 9 , 11 ,  \ orthogonal, then diagonal
create up-dirs -10 , 1 , -1 ,      \ the white Triangle: forward, right, left
create down-dirs 10 , 1 , -1 ,     \ the black one
: dirs ( p -- a n )   \ no CASE: its default leaves another depth, which forth2c refuses
   dup piece-kind
   dup 1 = if drop piece-side if down-dirs else up-dirs then 3 exit then
   dup 0 = if 2drop all-dirs 4 exit then
   2 = if drop all-dirs 4 cells + 4 exit then
   drop all-dirs 8 ;

( ---- Moves: piece * 16384 + from * 128 + to, on the grid ---- )
: m-piece ( m -- p )   14 rshift ;
: m-from-g ( m -- g )   7 rshift 127 and ;
: m-to-g ( m -- g )   127 and ;
: m-from ( m -- sq )   m-from-g g>sq ;
: m-to ( m -- sq )   m-to-g g>sq ;
: >m ( p from to -- m )   swap 7 lshift or  swap 14 lshift or ;

2000 constant max-moves
create mlist max-moves cells allot
0 value mtop
: push-move ( m -- )   mtop max-moves < if mtop cells mlist + !  mtop 1+ to mtop else drop then ;
: gen-piece {: p | a n from g d :}   \ pushes the moves of the piece p
   p used@ stamina < 0= if exit then
   p dirs to n to a   p where@ to from
   n 0 ?do
     a i cells + @ to d  from to g
     begin g d + to g  g g@ 0= while p from g >m push-move repeat
   loop ;
: gen ( -- n )   \ pushes the moves of the side to move, gives their number
   mtop  side 4 * dup 4 + swap do i gen-piece loop  mtop swap - ;
: legal ( -- n )   0 to mtop gen ;
: legal-move ( i -- m )   cells mlist + @ ;

: piece-moves? {: p | a n from d :}   \ has the piece p a move now?
   p used@ stamina < 0= if 0 exit then
   p dirs to n to a   p where@ to from
   n 0 ?do a i cells + @ to d  from d + g@ 0= if -1 unloop exit then loop 0 ;
: can-move? ( s -- f )   4 * dup 4 + swap do i piece-moves? if -1 unloop exit then loop 0 ;
: outcome ( -- n )   side can-move? 0= 1 and ;

create history 64 cells allot
0 value moves#
: make-move {: m | p :}
   m moves# cells history + !  moves# 1+ to moves#
   m m-piece to p
   collapsed m m-from-g g!   p 1+ m m-to-g g!
   m m-to-g p cells where + !   1 p cells used + +!
   side 1 xor to side ;
: unmake-move {: | m p :}
   moves# 0= if exit then
   moves# 1- to moves#  moves# cells history + @ to m
   m m-piece to p
   0 m m-to-g g!   p 1+ m m-from-g g!
   m m-from-g p cells where + !   -1 p cells used + +!
   side 1 xor to side ;

: new-game ( -- )
   clear-board  0 to side  0 to moves#  0 to mtop
   0 7 0 rc>g g>sq 0 place   1 6 2 rc>g g>sq 0 place
   2 5 4 rc>g g>sq 0 place   3 4 6 rc>g g>sq 0 place
   4 0 7 rc>g g>sq 0 place   5 1 5 rc>g g>sq 0 place
   6 2 3 rc>g g>sq 0 place   7 3 1 rc>g g>sq 0 place ;

( ---- Writing and reading moves ---- )
create mtext 8 allot
: sq>chars ( sq a -- )   \ the two characters of a square at a
   >r 8 /mod  8 swap - [char] 0 + r@ char+ c!  [char] a + r> c! ;
: sq>s ( sq -- a n )   mtext sq>chars  mtext 2 ;
: move>s ( m -- a n )
   dup m-from mtext sq>chars  [char] - mtext 2 + c!  m-to mtext 3 + sq>chars
   mtext 5 ;
: s>sq ( a -- sq true | false )   \ two characters: a file a-h, a rank 1-8
   dup c@ 32 or [char] a -  swap char+ c@ [char] 1 -  ( col rank )
   2dup 8 u< swap 8 u< and 0= if 2drop 0 exit then
   7 swap - 8 * + -1 ;
: >move {: a n | f t :}   \ "e3-g5": a legal move from e3 to g5
   n 5 < if 0 exit then
   a s>sq 0= if 0 exit then to f
   a 3 + s>sq 0= if 0 exit then to t
   legal 0 ?do
     i legal-move dup m-from f =  over m-to t = and if -1 unloop exit then drop
   loop 0 ;

( ---- The search ---- )
\ A piece that cannot move now never will: its neighbours are voids, the
\ border, or pieces that leave voids behind. So a side has at most, for
\ each piece, the smaller of its stamina and the free squares it can reach
\ in several moves: the evaluation compares these counts, the moves left.
create seen 100 cells allot   0 value stamp
create queue 64 cells allot   0 value qhead   0 value qtail
: reach {: p limit | a n g d h :}   \ free squares p can reach, up to limit
   stamp 1+ to stamp  stamp p where@ cells seen + !
   p dirs to n to a
   p where@ queue !  0 to qhead  1 to qtail
   begin qhead qtail < qtail limit 1+ < and while
     qhead cells queue + @ to g  qhead 1+ to qhead
     n 0 ?do
       a i cells + @ to d  g to h
       begin h d + to h  h g@ 0= while
         h cells seen + @ stamp <> if
           stamp h cells seen + !  qtail 64 < if h qtail cells queue + !  qtail 1+ to qtail then
         then
       repeat
     loop
   repeat
   qtail 1- limit min ;
: moves-left ( s -- n )   \ the moves a side may still make
   0 swap 4 * dup 4 + swap do
     i stamina-left ?dup if i swap reach + then
   loop ;
: mobility ( s -- n )   \ the moves of a side now
   side >r to side  mtop gen swap to mtop  r> to side ;
10000 constant win-score
: evaluate-side ( -- n )   \ for the side to move
   side moves-left  side 1 xor moves-left -  16 *
   side mobility +  side 1 xor mobility - ;

3 value level        \ the strength of think, 1 to 5 (strengths below); 0: as set
0 value ply
variable nodes
\ the history of the moves that cut the search, by piece and square: they
\ are tried first, so that alpha-beta cuts sooner
create cuts 800 cells allot
: cut-cell ( m -- a )   dup m-piece 100 * swap m-to-g + cells cuts + ;
: clear-cuts ( -- )   800 0 do 0 i cells cuts + ! loop ;
: best-first {: k n | b bv :}   \ the move with the best history from k to n, to k
   k to b  k cells mlist + @ cut-cell @ to bv
   n k 1+ ?do
     i cells mlist + @ cut-cell @ dup bv > if to bv i to b else drop then
   loop
   b k <> if
     b cells mlist + @  k cells mlist + @  b cells mlist + !  k cells mlist + !
   then ;
: alpha-beta {: alpha beta depth | base s found :}
   1 nodes +!
   depth 0= if
     side can-move? if evaluate-side else win-score ply - negate then exit
   then
   mtop to base  gen 0= if base to mtop  win-score ply - negate exit then
   mtop base ?do
     depth 1 > if i mtop best-first then
     i cells mlist + @ make-move  ply 1+ to ply
     i base = if beta negate alpha negate depth 1- recurse negate to s
     else   \ the others with a null window: are they better at all?
       alpha 1+ negate alpha negate depth 1- recurse negate to s
       s alpha > s beta < and if beta negate s 1- negate depth 1- recurse negate to s then
     then
     ply 1- to ply  unmake-move
     s alpha > if s to alpha then
     alpha beta < 0= if depth depth * i cells mlist + @ cut-cell +!  leave then
   loop
   base to mtop  alpha ;

variable qaranta-seed   20261210 qaranta-seed !
: qaranta-random ( n -- 0..n-1 )
   qaranta-seed @ 1103515245 * 12345 + dup qaranta-seed !  16 rshift 32767 and  swap mod ;
0 value #legal
: swap-legal ( i j -- )   cells mlist + >r  cells mlist +  dup @ r@ @ rot ! r> ! ;
: shuffle ( -- )   \ the computer does not play the same game twice
   #legal 1 > if #legal 1 do i  i 1+ qaranta-random swap-legal loop then ;
create scores max-moves cells allot
: score@ ( i -- s )   cells scores + @ ;
: swap-both ( i j -- )   \ two moves of mlist and their scores
   2dup swap-legal
   cells scores + swap cells scores +  2dup @ swap @ rot ! swap ! ;
: sort-root ( -- )   \ the best scores first, for the next depth
   #legal 1 > if #legal 1 do
     i begin
       dup 0> if dup 1- score@ over score@ < else 0 then
     while dup dup 1- swap-both 1- repeat drop
   loop then ;
: root {: depth full | alpha s :}   \ scores the moves of mlist; full: each one exactly
   win-score negate 1- to alpha
   #legal 0 do
     i legal-move make-move  1 to ply
     i 0= full or if win-score 1+ negate  alpha full if drop win-score 1+ negate then negate
                     depth 1- alpha-beta negate to s
     else
       alpha 1+ negate  alpha negate  depth 1- alpha-beta negate to s
       s alpha > if win-score 1+ negate  s 1- negate  depth 1- alpha-beta negate to s then
     then
     0 to ply  unmake-move
     s i cells scores + !   s alpha > if s to alpha then
   loop ;

\ The strength of the computer: how deep it looks (half moves), and how much
\ it blurs its choice (noise, in 16ths of a move left: a move within about
\ that much of the best may be played instead). level 1 to 5 takes a line of
\ the table; level 0 keeps the values as they are set. The table comes from
\ matches between them (README, "The levels").
2 value search-depth   0 value noise
create strengths   \ depth, noise
   1 , 40 ,     \ 1
   1 ,  0 ,     \ 2
   2 ,  0 ,     \ 3
   3 ,  0 ,     \ 4
   4 ,  0 ,     \ 5
5 constant levels
: strength! ( -- )   \ the values of level
   level 1 levels 1+ within 0= if exit then
   level 1- 2* cells strengths +  dup @ to search-depth  cell+ @ to noise ;
: choose-move ( -- m )   \ the best move, or one near it with noise
   noise 0=  0 score@ abs win-score 100 - >  or if 0 legal-move exit then   \ a won game: no blur
   0  win-score negate 2*   ( best-i best-score )
   #legal 0 do
     i score@ noise 1+ qaranta-random +  2dup < if nip nip i swap else drop then
   loop drop legal-move ;
: think ( -- m )   \ the move of the computer for side, 0 when there is none
   strength!
   0 nodes !  clear-cuts  legal to #legal  #legal 0= if 0 exit then
   #legal 1 = if 0 legal-move exit then
   shuffle
   search-depth 1 max 1+ 1 do   \ deeper and deeper: the best move of one depth first
     i  noise 0<> i search-depth 1 max = and  root sort-root
     0 score@ abs  win-score 100 - > if leave then
   loop
   choose-move ;

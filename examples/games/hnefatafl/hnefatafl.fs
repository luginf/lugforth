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

\ An engine for Hnefatafl, the board game of the Norse, on 11x11 with the
\ rules of Fetlar, in standard Forth (CORE, CORE EXT, LOCALS). Used by
\ gfx_hnefatafl.fs (SDL2) and gl_hnefatafl.fs (3D).
\
\ The rules: 24 attackers round the edges against a king and 12 defenders
\ in the middle; the attackers begin. Every piece moves like the rook of
\ chess. Only the king may stop on the throne (the centre) or a corner;
\ the others may cross the empty throne. A piece is taken when the other
\ side closes it between two of its pieces, or between one and a corner or
\ the empty throne; moving between two enemies is safe. The king takes
\ too. The king is taken when four attackers surround it, or three and the
\ empty throne; on the edge it cannot be taken. The king wins on a corner;
\ the attackers win by taking it, or by surrounding all the defenders. A
\ side that cannot move loses. Draws: the same position three times, or
\ 100 half moves without a capture.
\
\ The words for a front end:
\   new-game
\   side ( -- 1|-1 )          who is to move: 1 attackers, -1 defenders
\   square@ ( n -- p )        the square n (0..120, row by row from the top):
\                             0 empty, 1 attacker, 2 defender, 3 king
\   legal ( -- n )            the legal moves; legal-move ( i -- m )
\   make-move ( m -- )        plays a move; unmake-move takes back the last one
\   m-from m-to ( m -- n )    the squares of a move, 0..120
\   taken ( -- n )            the pieces the last move took; taken-sq ( k -- n )
\   >move ( a n -- m true | false )   reads "f2-f5"
\   move>s ( m -- a n )       writes it
\   level ( -- n )            depth of the search, 1 to 5 (value, 3 at first)
\   think ( -- m )            the move of the computer, 0 when there is none
\   outcome ( -- n )          0 the game goes on, 1 the attackers have won,
\                             2 the defenders, 3 draw
\   moves# ( -- n ) half moves played   tafl-seed ( -- a )

decimal

( ---- The board: 13x13, a border around the 11x11 ---- )
9 constant off-board
create board 169 cells allot
: sq@ ( sq -- p )   cells board + @ ;
: sq! ( p sq -- )   cells board + ! ;
: rc>sq ( row col -- sq )   1+ swap 1+ 13 * + ;
: sq-row ( sq -- row )   13 / 1- ;
: sq-col ( sq -- col )   13 mod 1- ;
: num>sq ( n -- sq )   11 /mod swap rc>sq ;
: sq>num ( sq -- n )   dup sq-row 11 *  swap sq-col + ;
: square@ ( n -- p )   num>sq sq@ ;

84 constant throne
: corner? ( sq -- f )   dup 14 = over 24 = or over 144 = or swap 154 = or ;
: restricted? ( sq -- f )   dup throne = swap corner? or ;

1 value side          \ 1 attackers to move, -1 defenders
0 value winner        \ 1 attackers, -1 defenders: set by make-move
0 value quiet         \ half moves without a capture
84 value king-sq
create dirs -13 , -1 , 1 , 13 ,
: dir@ ( i -- d )   cells dirs + @ ;
: side-of ( p -- 1|-1|0 )
   dup 1 = if drop 1 exit then  dup 2 = swap 3 = or if -1 else 0 then ;

( ---- Moves: from + 169 * to ---- )
: move-of ( from to -- m )   169 * + ;
: m-from-sq ( m -- sq )   169 mod ;
: m-to-sq ( m -- sq )   169 / ;
: m-from ( m -- n )   m-from-sq sq>num ;
: m-to ( m -- n )   m-to-sq sq>num ;

( ---- Taking ---- )
: hostile? ( sq -- f )   \ an empty corner or throne counts as an enemy
   dup restricted? swap sq@ 0= and ;
: holds? {: sq mover -- f :}   \ closes a piece for the side mover
   sq sq@ side-of mover = if -1 exit then  sq hostile? ;
: takes? {: t d mover | n :}   ( t d mover -- f )   \ the man at t+d, not the king
   t d + to n
   n sq@ dup 3 = if drop 0 exit then  side-of mover negate <> if 0 exit then
   n d + mover holds? ;
: walled? ( sq -- f )   dup sq@ 1 = swap dup throne = swap sq@ 0= and or ;
: king-taken? {: k -- f :}
   k sq-row 0= k sq-row 10 = or  k sq-col 0= or  k sq-col 10 = or if 0 exit then
   4 0 do k i dir@ + walled? 0= if 0 unloop exit then loop -1 ;

( ---- Making and taking back a move ---- )
600 constant max-history
10 constant /undo     \ move, count, 3 squares, 3 pieces, quiet, key
create history max-history /undo * cells allot
0 value hp
: moves# ( -- n )   hp ;
: undo-slot ( i -- a )   /undo * cells history + ;
: u@ ( a k -- x )   cells + @ ;
: u! ( x a k -- )   cells + ! ;
create zobrist 169 4 * cells allot
variable zseed   12345 zseed !
: zrandom ( -- x )
   zseed @ 1103515245 * 12345 + dup zseed !  16 rshift 32767 and
   zseed @ 1103515245 * 12345 + dup zseed !  16 rshift 32767 and  15 lshift or ;
: zfill   169 4 * 0 do zrandom zobrist i cells + ! loop ;
zfill
: z@ ( p sq -- x )   4 * + cells zobrist + @ ;
0 value key           \ of the position, the side to move aside
0 value #att   0 value #def   \ the men on the board, kept up to date
: count+ ( p d -- )   over 1 = if #att + to #att drop exit then  swap 2 = if #def + to #def else drop then ;
: lift ( sq -- p )   dup sq@ 2dup swap z@ key xor to key  dup -1 count+  0 rot sq! ;
: drop-on ( p sq -- )   2dup z@ key xor to key  over 1 count+  sq! ;
: take {: u n | c :}   ( u n -- )   \ the piece of the square n
   u 1 u@ to c
   n u c 2 + u!   n lift u c 5 + u!
   c 1+ u 1 u! ;
: make-move {: m | u f t p n :}
   hp max-history 1- min undo-slot to u
   m m-from-sq to f  m m-to-sq to t  f sq@ to p
   m u 0 u!   0 u 1 u!   quiet u 8 u!   key u 9 u!
   f lift drop   p t drop-on
   p 3 = if t to king-sq then
   4 0 do
      t i dir@ side takes? if u t i dir@ + take then
   loop
   u 1 u@ if 0 to quiet else quiet 1+ to quiet then
   p 3 = t corner? and if -1 to winner then
   side 1 = king-sq sq@ 3 = and if
      4 0 do
         t i dir@ + king-sq = if king-sq king-taken? if 1 to winner then then
      loop
   then
   hp 1+ to hp  side negate to side ;
: unmake-move {: | u m p :}
   hp 1- to hp  side negate to side  0 to winner
   hp max-history 1- min undo-slot to u
   u 0 u@ to m
   u 1 u@ 0 ?do u i 5 + u@ dup 1 count+  u i 2 + u@ sq! loop
   m m-to-sq sq@ to p
   0 m m-to-sq sq!  p m m-from-sq sq!
   p 3 = if m m-from-sq to king-sq then
   u 8 u@ to quiet   u 9 u@ to key ;
: taken ( -- n )   hp 0= if 0 exit then  hp 1- undo-slot 1 u@ ;
: taken-sq ( k -- n )   hp 1- undo-slot swap 2 + u@ sq>num ;

( ---- The moves of a side ---- )
16384 constant max-moves
create mlist max-moves cells allot
0 value mtop
: m@ ( i -- m )   cells mlist + @ ;
: m, ( m -- )   mtop max-moves < if mtop cells mlist + !  mtop 1+ to mtop else drop then ;
: ray {: f d king | t :}   ( f d king -- )
   f d + to t
   begin t sq@ 0= while
      king t restricted? 0= or if f t move-of m, then
      t d + to t
   repeat ;
: piece-moves {: f | king :}
   f sq@ 3 = to king
   4 0 do f i dir@ king ray loop ;
: gen-moves ( -- )   \ all the moves of side, at mtop
   155 14 do i sq@ side-of side = if i piece-moves then loop ;

create legal-list 512 cells allot
0 value #legal
: legal ( -- n )
   winner if 0 to #legal 0 exit then
   mtop {: base :}
   gen-moves
   mtop base - 512 min to #legal
   base cells mlist + legal-list #legal cells move
   base to mtop  #legal ;
: legal-move ( i -- m )   cells legal-list + @ ;

( ---- The end of a game ---- )
create seen 169 allot
create todo 169 cells allot   0 value #todo
: visit ( sq -- )
   dup sq@ dup off-board = swap 1 = or if drop exit then
   dup seen + c@ if drop exit then
   1 over seen + c!  todo #todo cells + !  #todo 1+ to #todo ;
: surrounded? {: | s :}   \ no defender can be reached from the edge
   seen 169 0 fill  0 to #todo
   11 0 do  0 i rc>sq visit  10 i rc>sq visit  i 0 rc>sq visit  i 10 rc>sq visit  loop
   begin #todo while
      #todo 1- to #todo  todo #todo cells + @ to s
      s sq@ side-of -1 = if 0 exit then
      4 0 do s i dir@ + visit loop
   repeat -1 ;
: repeated? ( -- f )   \ the position has been there twice before, the same side to move
   0  hp 2 - begin dup 0< 0= while
      dup undo-slot 9 u@ key = if swap 1+ swap then  2 -
   repeat drop  2 < 0= ;
: stuck? ( -- f )   mtop {: base :}  gen-moves  mtop base =  base to mtop ;
: outcome ( -- n )
   winner 1 = if 1 exit then  winner -1 = if 2 exit then
   side -1 = surrounded? and if 1 exit then
   stuck? if side 1 = if 2 else 1 then exit then
   quiet 99 > if 3 exit then
   repeated? if 3 exit then
   0 ;

( ---- Evaluation, for the attackers ---- )
: open-line? {: s d :}   ( s d -- f )   \ nothing between s and the edge that way
   begin s d + to s  s sq@ 0= while repeat
   s sq@ off-board = ;
: to-corner? {: s d :}   ( s d -- f )   \ nothing between s and a corner that way
   begin s d + to s  s sq@ 0=  s corner? 0= and while repeat
   s corner?  s sq@ 0= and ;
: corner-distance ( sq -- n )
   dup sq-row dup 10 swap - min  swap sq-col dup 10 swap - min + ;
: evaluate-board {: | lines exits near :}   ( -- v ) \ for the attackers
   4 0 do
      king-sq i dir@ to-corner? if exits 1+ to exits then
      king-sq i dir@ open-line? if lines 1+ to lines then
      king-sq i dir@ + sq@ 1 = if near 1+ to near then
   loop
   #att 100 *  #def 190 * -  near 45 * +  lines 35 * -  king-sq corner-distance 9 * +
   15 sq@ 1 = if 8 + then  23 sq@ 1 = if 8 + then
   27 sq@ 1 = if 8 + then  37 sq@ 1 = if 8 + then
   131 sq@ 1 = if 8 + then  141 sq@ 1 = if 8 + then
   145 sq@ 1 = if 8 + then  153 sq@ 1 = if 8 + then
   exits if                  \ a way to a corner: at once if the king is to move
      side -1 = exits 1 > or if 6000 - else 150 - then
   then ;

( ---- The search ---- )
30000 constant win-score
3 value level
0 value nodes   0 value ply
: captures? {: m | t f :}   \ a move to look at first
   m m-to-sq to t
   m m-from-sq sq@ 3 = if -1 exit then
   4 0 do
      t i dir@ + sq@ side-of side negate = if
         t i dir@ 2* + sq@ side-of side = if -1 unloop exit then
         t i dir@ + sq@ 3 = if -1 unloop exit then
      then
   loop 0 ;
create killers 32 cells allot   \ by ply: the last two quiet moves that cut
: killer@ ( k -- m )   ply 15 and 2* + cells killers + @ ;
: killer! ( m -- )   dup 0 killer@ = if drop exit then
   0 killer@  ply 15 and 2* 1+ cells killers + !   ply 15 and 2* cells killers + ! ;
: class {: m :}   ( m -- 0|1|2 )   \ captures and the king, then the killers, then the rest
   m captures? if 0 exit then  m 0 killer@ =  m 1 killer@ =  or if 1 else 2 then ;
: alpha-beta {: alpha beta depth | base s pass m c :}
   nodes 1+ to nodes
   winner if win-score negate ply + exit then
   depth 1 < if evaluate-board side * exit then
   mtop to base  gen-moves
   mtop base = if win-score negate ply + exit then
   mtop {: top :}
   3 0 do
      i to pass
      top base ?do
         i m@ to m
         m class to c
         c pass = if
            m make-move  ply 1+ to ply
            beta negate alpha negate depth 1- recurse negate to s
            ply 1- to ply  unmake-move
            s beta < 0= if c 0<> if m killer! then  base to mtop  beta unloop unloop exit then
            s alpha > if s to alpha then
         then
      loop
   loop
   base to mtop  alpha ;

variable tafl-seed   20261231 tafl-seed !
: tafl-random ( n -- 0..n-1 )
   tafl-seed @ 1103515245 * 12345 + dup tafl-seed !  16 rshift 32767 and  swap mod ;
: swap-legal {: i j | x :}
   i legal-move to x
   j legal-move legal-list i cells + !   x legal-list j cells + ! ;
: shuffle-legal ( -- )
   #legal 1 > if #legal 1 do i  i 1+ tafl-random swap-legal loop then ;
: best-first {: best :}
   #legal 0 ?do i legal-move best = if 0 i swap-legal leave then loop ;
0 value best-move
: root {: depth | alpha s :}
   win-score negate 1- to alpha
   #legal 0 ?do
      i legal-move make-move  1 to ply
      win-score 1+ negate  alpha negate  depth 1- alpha-beta negate to s
      \ a third repetition is a draw, whatever the board says
      repeated? winner 0= and if 0 to s then
      0 to ply  unmake-move
      s alpha > if s to alpha  i legal-move to best-move then
   loop ;
: think ( -- m )
   legal 0= if 0 exit then
   shuffle-legal  0 legal-move to best-move  0 to nodes  killers 32 cells erase
   level 1 max 1+ 1 do i root  best-move best-first loop
   best-move ;

( ---- Reading and writing moves: f2-f5, a to k from the left, 1 at the bottom ---- )
create move-text 12 chars allot   0 value mt#
: mt-c ( c -- )   move-text mt# chars + c!  mt# 1+ to mt# ;
: mt-sq ( sq -- )
   dup sq-col [char] a + mt-c
   11 swap sq-row -  dup 9 > if [char] 1 mt-c 10 - then  [char] 0 + mt-c ;
: move>s ( m -- a n )
   0 to mt#  dup m-from-sq mt-sq  [char] - mt-c  m-to-sq mt-sq  move-text mt# ;
: >move {: a n | m t :}   ( a n -- m true | false )
   legal 0 ?do
      i legal-move to m
      m move>s a n compare 0= if m true unloop exit then
   loop false ;

( ---- Positions ---- )
: clear-board ( -- )
   169 0 do off-board i sq! loop
   11 0 do 11 0 do 0 j i rc>sq sq! loop loop
   0 to hp  0 to quiet  0 to winner  0 to mtop  0 to key  1 to side  0 to #att  0 to #def ;
: put ( p row col -- )   rc>sq  over 3 = if dup to king-sq then  drop-on ;
: row! {: a n r :}   \ a row of text: . empty, a attacker, d defender, K king
   n 0 ?do
      a i + c@ case
         [char] a of 1 r i put endof
         [char] d of 2 r i put endof
         [char] K of 3 r i put endof
      endcase
   loop ;
: new-game ( -- )
   clear-board
   s" ...aaaaa..."  0 row!
   s" .....a....."  1 row!
   s" ..........."  2 row!
   s" a....d....a"  3 row!
   s" a...ddd...a"  4 row!
   s" aa.ddKdd.aa"  5 row!
   s" a...ddd...a"  6 row!
   s" a....d....a"  7 row!
   s" ..........."  8 row!
   s" .....a....."  9 row!
   s" ...aaaaa..."  10 row! ;
new-game

( ---- Counting the positions, to test the rules ---- )
: perft {: depth | base n :}
   depth 0= if 1 exit then
   winner if 0 exit then
   mtop to base  gen-moves  0 to n
   mtop base ?do i m@ make-move  depth 1- recurse n + to n  unmake-move loop
   base to mtop  n ;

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

\ HALEBARDE ET GONFANON, after the board game of Eric Forgeot: the rules and
\ the computer player, in standard Forth (CORE, CORE EXT, LOCALS). It draws
\ nothing: ui_halebarde.fs is a front end, halebarde_selfplay.fs another.
\
\ The field is 15 columns (A to O) by 6 rows. Each side has 4 soldiers,
\ 2 archers and 4 watchmen (guetteurs), first in reserve. White (side 0)
\ enters on column A and goes to column O, black (side 1) the other way.
\ The first turn of a side: up to 6 actions (in fact, entries). Then what
\ turn-rule says, a piece acting once a turn at most:
\   0  two pieces of two kinds (of one kind too, once a side has lost
\      all the pieces of a kind)
\   1  three pieces, one of each kind (same exception)
\   2  every piece of one kind, a whole corps
\   3  every piece of two kinds (the rules as first written)
\ An action: a piece enters on a free square of its own column, or moves,
\ or attacks. The turn may end before all are used.
\   Soldier   3 points of movement in the 8 directions; a step from the plain
\             onto a hill costs 2. Through friends, not through enemies.
\             Attacks by moving onto a soldier or an archer (removed for good),
\             or onto a watchman when another piece of its side, of any kind,
\             stands next to it (the watchman goes back to reserve).
\   Archer    2 squares straight (not through an enemy) or 1 diagonally.
\             From a hill, shoots at the same squares, over anything, without
\             moving: a fighter is removed, a watchman goes back to reserve.
\   Watchman  2 steps in the 8 directions, on the plain only. No attack. On
\             the last column it enters the enemy camp. 4 of them win.
\
\ The words for a front end:
\   new-game
\   side ( -- 0|1 )          who is to play
\   piece-at ( sq -- p )     0 none; else p-side p-kind (1 soldier 2 archer
\                            3 watchman) p-done? ; squares 0 to 89, row*15+col
\   reserve@ ( s kind -- n ) entered ( s -- n )  watchmen in the enemy camp
\   legal ( -- n )           the legal actions; legal-action ( i -- m )
\   m-from m-to ( m -- sq )  m-from is -kind for an entry from the reserve
\   play-action ( m -- )     end-turn ( -- )
\   actions-left ( -- n )    winner ( -- s | -1 )
\   turn-rule ( -- n )       0 to 3, above; set with `to`, before new-game
\   think-turn ( -- n )      the computer's turn: n actions in turn-buf
\   level ( -- n )           1 to 5

decimal

( ---- The state: one block of bytes, copied to look ahead and to take back ---- )
17 constant gw            \ the grid has a border around the 15 by 6 field
136 constant cells#
160 constant state#
create st state# allot
st 136 + constant st-reserve   \ side*3 + kind-1
st 142 + constant st-alive
st 148 + constant st-entered   \ by side
st 150 + constant st-side
st 151 + constant st-done      \ actions done this turn
st 152 + constant st-kinds     \ kinds that have acted, bits
st 153 + constant st-turns     \ turns ended
255 constant off
16 constant done-bit
1 constant soldier   2 constant archer   3 constant watchman

: >g ( x y -- g )   1+ gw * + 1+ ;
: sq>g ( sq -- g )   15 /mod >g ;
: g>x ( g -- x )   gw mod 1- ;
: g>y ( g -- y )   gw / 1- ;
: g>sq ( g -- sq )   dup g>y 15 * swap g>x + ;
: g@ ( g -- c )   st + c@ ;
: g! ( c g -- )   st + c! ;
: p-kind ( p -- k )   7 and ;
: p-side ( p -- s )   3 rshift 1 and ;
: p-done? ( p -- f )   done-bit and 0<> ;
: >piece ( s kind -- p )   swap 8 * + ;
: side ( -- s )   st-side c@ ;
: r-cell ( s kind -- i )   1- swap 3 * + ;
: reserve@ ( s kind -- n )   r-cell st-reserve + c@ ;
: alive@ ( s kind -- n )   r-cell st-alive + c@ ;
: entered ( s -- n )   st-entered + c@ ;
: piece-at ( sq -- p )   sq>g g@ ;
\ the rows where the watchmen entered, bits by side: for the drawing only
154 constant arrivals
: arrived? ( s y -- f )   1 swap lshift  swap st + arrivals + c@ and 0<> ;
: arrive-on {: s y -- f :}   \ marks the row if it is free
   y 0< y 5 > or if 0 exit then
   s y arrived? if 0 exit then
   1 y lshift  s st + arrivals + c@ or  s st + arrivals + c!  -1 ;
: arrive {: s y -- :}   \ on that row, or the nearest free one
   6 0 do
     s y i - arrive-on if unloop exit then
     s y i + arrive-on if unloop exit then
   loop ;
: winner ( -- s | -1 )   0 entered 4 < 0= if 0 exit then  1 entered 4 < 0= if 1 exit then -1 ;
: goal-x ( s -- x )   if 0 else 14 then ;    \ the enemy camp
: home-x ( s -- x )   if 14 else 0 then ;

\ the hills, the same from both ends
create hill-flags cells# allot   hill-flags cells# 0 fill
: hill! ( x y -- )   >g hill-flags + 1 swap c! ;
: init-hills ( -- )
   6 0 do
     i 0= i 5 = or if 0 i hill! 2 i hill! 5 i hill! 9 i hill! 12 i hill! 14 i hill! then
     i 2 = i 3 = or if 3 i hill! 4 i hill! 7 i hill! 10 i hill! 11 i hill! then
   loop ;
init-hills
: hill? ( g -- f )   hill-flags + c@ 0<> ;
: hill-sq? ( sq -- f )   sq>g hill? ;

: new-game ( -- )
   st state# 0 fill
   cells# 0 do off i g! loop
   6 0 do 15 0 do 0 i j >g g! loop loop
   2 0 do
     4 i soldier r-cell st-reserve + c!   2 i archer r-cell st-reserve + c!
     4 i watchman r-cell st-reserve + c!
     4 i soldier r-cell st-alive + c!     2 i archer r-cell st-alive + c!
     4 i watchman r-cell st-alive + c!
   loop ;

( ---- Actions: from * 256 + to; from over 200 is an entry ---- )
200 constant entry
: >m ( from to -- m )   swap 8 lshift or ;
: m-from-g ( m -- g )   8 rshift ;
: m-to-g ( m -- g )   255 and ;
: m-to ( m -- sq )   m-to-g g>sq ;
: m-from ( m -- sq|-kind )   m-from-g dup entry > if entry swap - else g>sq then ;

6000 constant max-actions
create mlist max-actions cells allot
0 value mtop
: push-action ( m -- )   mtop max-actions < if mtop cells mlist + !  mtop 1+ to mtop else drop then ;

create around -18 , -17 , -16 , -1 , 1 , 16 , 17 , 18 ,
: dir@ ( i -- d )   cells around + @ ;

: first-turn? ( -- f )   st-turns c@ 2 < ;
2 value turn-rule
: turn-limit ( -- n )
   first-turn? if 6 exit then
   turn-rule case 0 of 2 endof  1 of 3 endof  8 swap endcase ;
: actions-left ( -- n )   turn-limit st-done c@ - 0 max ;
0 value twin-rule       \ true: two pieces of the same kind may always act
: lost-a-kind? ( s -- f )   dup soldier alive@ 0=  swap archer alive@ 0= or ;
: kind-used? ( kind -- f )   1 swap lshift st-kinds c@ and 0<> ;
: kinds-used ( -- n )   0  4 1 do i kind-used? if 1+ then loop ;
: kind-free? {: kind -- f :}
   first-turn? if -1 exit then
   turn-rule 2 = if kind kind-used? st-kinds c@ 0= or exit then
   turn-rule 3 = if kind kind-used? kinds-used 2 < or exit then
   twin-rule side lost-a-kind? or if -1 exit then
   kind kind-used? 0= ;

: piece-of? ( g s -- f )   \ a piece of side s there
   >r g@ dup 0= over off = or if drop r> drop 0 exit then
   p-side r> = ;
: helped? {: target from s -- f :}   \ another piece of s next to the target
   8 0 do
     target i dir@ + dup from <> if s piece-of? if -1 unloop exit then else drop then
   loop 0 ;

create cost cells# allot      \ the points spent to reach a square
create reached 90 cells allot   0 value reached#
0 value walk-limit   0 value walk-side   0 value walk-hills
\ fills reached with the squares within walk-limit of g
: walk {: g d -- :}
   8 0 do
     g i dir@ +   ( n )
     dup g@ off = if drop else
       dup hill? walk-hills 0= and if drop else
         d  over hill? g hill? 0= and walk-hills and if 2 else 1 then +   ( n d' )
         dup walk-limit > if 2drop else
           over cost + c@ over > 0= if 2drop else
             over cost + c@ 255 = if over reached# cells reached + !  reached# 1+ to reached# then
             2dup swap cost + c!
             over g@ dup 0= swap p-side walk-side = or if recurse else 2drop then
           then
         then
       then
     then
   loop ;
: reach ( g limit side hills? -- )
   to walk-hills  to walk-side  to walk-limit  0 to reached#
   cost cells# 255 fill   0 over cost + c!   0 walk ;

: gen-soldier {: g s | n c -- :}
   g 3 s -1 reach
   reached# 0 ?do
     i cells reached + @ to n   n g@ to c
     c 0= if g n >m push-action else
       c p-side s <> if
         c p-kind watchman <> if g n >m push-action else
           n g s helped? if g n >m push-action then
         then
       then
     then
   loop ;

\ the 12 squares of an archer: the step, then the square between (0: none)
create bow -17 , 0 ,  17 , 0 ,  -1 , 0 ,  1 , 0 ,  -34 , -17 ,  34 , 17 ,  -2 , -1 ,  2 , 1 ,
   -18 , 0 ,  -16 , 0 ,  16 , 0 ,  18 , 0 ,
: enemy? ( g s -- f )   >r g@ dup 0= if r> drop exit then dup off = if drop r> drop 0 exit then p-side r> <> ;
: gen-archer {: g s | d mid n c -- :}
   12 0 do
     i 2* cells bow + dup @ to d  cell+ @ to mid
     g d + to n
     n 0< n cells# < 0= or 0= if
       n g@ to c
       c off <> if
         c 0= if
           mid 0= if g n >m push-action else g mid + s enemy? 0= if g n >m push-action then then
         else
           g hill? c p-side s <> and if g n >m push-action then
         then
       then
     then
   loop ;

: gen-watchman {: g s | n -- :}
   g 2 s 0 reach
   reached# 0 ?do
     i cells reached + @ to n   n g@ 0= if g n >m push-action then
   loop ;

: gen-entries {: s | x n -- :}
   s home-x to x
   4 1 do
     s i reserve@ 0> i kind-free? and if
       6 0 do
         x i >g to n
         n g@ 0=  j watchman = n hill? and 0= and if entry j + n >m push-action then
       loop
     then
   loop ;

: gen ( -- n )   \ pushes the actions of the side to play, gives their number
   mtop >r
   actions-left 0> winner 0< and if
     side gen-entries
     6 0 do 15 0 do
       i j >g dup g@   ( g c )
       dup 0<> over p-done? 0= and over p-side side = and
       if dup p-kind kind-free? if
         p-kind case
           soldier of side gen-soldier endof
           archer of side gen-archer endof
           watchman of side gen-watchman endof
           nip
         endcase
       else 2drop then else 2drop then
     loop loop
   then
   mtop r> - ;
: legal ( -- n )   0 to mtop gen ;
: legal-action ( i -- m )   cells mlist + @ ;

: count+ ( n a -- )   dup c@ rot + swap c! ;
: play-action {: m | from dst p c s kind -- :}
   m m-from-g to from   m m-to-g to dst   side to s
   from entry > if
     from entry - to kind
     -1 s kind r-cell st-reserve + count+
     s kind >piece done-bit or dst g!
   else
     from g@ to p   dst g@ to c   p p-kind to kind
     c if
       c p-kind watchman = if 1 c p-side watchman r-cell st-reserve + count+
       else -1 c p-side c p-kind r-cell st-alive + count+ then
     then
     kind archer = c 0<> and if
       0 dst g!   p done-bit or from g!
     else
       0 from g!
       kind watchman = dst g>x s goal-x = and if 1 s st-entered + count+  s dst g>y arrive  0 dst g!
       else p done-bit or dst g! then
     then
   then
   1 st-done count+
   st-kinds c@ 1 kind lshift or st-kinds c! ;
: end-turn ( -- )
   6 0 do 15 0 do
     i j >g dup g@ dup if done-bit invert and swap g! else 2drop then
   loop loop
   side 1 xor st-side c!   0 st-done c!   0 st-kinds c!
   st-turns c@ 1+ 255 min st-turns c! ;

( ---- Writing an action: e2-e4, G-a3 for an entry, e2xf4 for an attack ---- )
create atext 8 allot   0 value atext#
: a+ ( c -- )   atext atext# + c!  atext# 1+ to atext# ;
: sq+ ( sq -- )   15 /mod  swap [char] a + a+  6 swap - [char] 0 + a+ ;
: kind-char ( kind -- c )   1- s" SAG" drop + c@ ;
: action>s ( m -- a n )   \ before the action is played
   0 to atext#
   dup m-from 0< if dup m-from negate kind-char a+  [char] - a+  m-to sq+
   else dup m-from sq+  dup m-to-g g@ if [char] x else [char] - then a+  m-to sq+ then
   atext atext# ;

( ---- The computer: how good is a position for a side ---- )
\ the steps of a watchman from a square to the enemy camp, plains only
create far0 cells# allot   create far1 cells# allot
: far ( s -- a )   if far1 else far0 then ;
: init-far {: s | a more -- :}
   s far to a   a cells# 99 fill
   6 0 do s goal-x i >g dup hill? if drop else a + 0 swap c! then loop
   20 1 do
     i to more
     6 0 do 15 0 do
       i j >g dup hill? 0= over a + c@ 99 = and if
         8 0 do
           dup i dir@ + a + c@ more 1- = if more over a + c! leave then
         loop
       then drop
     loop loop
   loop ;
0 init-far  1 init-far
: entry-far ( s -- n )   \ from the reserve: the best entry square, one turn more
   99 6 0 do over home-x i >g 2 pick far + c@ min loop nip 2 + ;

create wx 8 cells allot   create wy 8 cells allot   create wd 8 cells allot   \ watchmen on the field
create near 8 cells allot   \ the distance of the nearest enemy fighter to each
create fx 16 cells allot  create fy 16 cells allot   \ fighters on the field, by side*8
create fn 2 cells allot   create wn 2 cells allot
create fk 16 cells allot   \ their kinds
0 value mover
: worth ( d s -- n )   \ a watchman at d steps from the enemy camp
   >r  16 over - 0 max 25 *   swap 3 > 0= if 150 +  r@ mover = if 500 + then then  r> drop ;
100000 constant win-score
: archer-shoots? {: g s | n -- f :}   \ an archer of side s, on a hill, has g in its range
   12 0 do
     g i 2* cells bow + @ + to n
     n 0< n cells# < 0= or 0= if
       n g@ s archer >piece = n g@ s archer >piece done-bit or = or n hill? and
       if -1 unloop exit then
     then
   loop 0 ;
\ can the other side hurt the watchman of side s at x y next turn? An estimate:
\ an archer on a hill in range, or a soldier near enough (3 squares) with a
\ piece already next to the watchman or a second fighter able to come there
: threatened? {: x y s | e d k far-x soldiers helpers -- f :}
   s 1 xor to e
   x y >g e archer-shoots? if -1 exit then
   0 to soldiers  0 to helpers
   e cells fn + @ 0 ?do
     e 8 * i + to d
     d cells fx + @ x - abs  d cells fy + @ y - abs max to far-x
     d cells fk + @ to k
     k soldier = far-x 4 < and if soldiers 1+ to soldiers then
     k archer = far-x 4 < and turn-rule 2 <> and if helpers 1+ to helpers then
   loop
   soldiers 0= if 0 exit then
   soldiers helpers + 1 > if -1 exit then
   8 0 do x y >g i dir@ + e piece-of? if -1 unloop exit then loop 0 ;
: score-of {: s | total g c k sd d n -- n :}   \ the value of what side s has
   0 to total
   s entered 2500 * to total
   s soldier alive@ 320 *  s archer alive@ 340 * +  total + to total
   s soldier reserve@ s archer reserve@ +  -40 * total + to total
   s watchman reserve@ 0 ?do s entry-far s worth total + to total loop
   total ;
: judge {: s who | total g c k sd d best dx dy e w -- n :}   \ for side s, who plays next
   who to mover
   winner dup 0< 0= if s = if win-score else win-score negate then exit then drop
   s score-of  s 1 xor score-of - to total
   0 wn !  0 1 cells wn + !   0 fn !  0 1 cells fn + !
   6 0 do 15 0 do
     i j >g to g   g g@ to c
     c if
       c p-kind to k  c p-side to sd
       k watchman = if
         sd cells wn + @ sd 4 * + to d
         i d cells wx + !  j d cells wy + !  g sd far + c@ d cells wd + !
         1 sd cells wn + +!
       else
         sd cells fn + @ sd 8 * + to d
         i d cells fx + !  j d cells fy + !  k d cells fk + !
         1 sd cells fn + +!
         k archer = g hill? and if sd s = if 45 else -45 then total + to total then
         \ a small wish to go forward, or the fighters sleep at home
         i sd if 14 swap - then 7 min 3 *  sd s <> if negate then total + to total
       then
     then
   loop loop
   2 0 do
     i to sd
     sd cells wn + @ 0 ?do
       sd 4 * i + to d
       d cells wd + @ sd worth to w
       sd mover <> if
         d cells wx + @  d cells wy + @  sd threatened? if   \ nearly as good as back in reserve
           w  sd entry-far sd worth  - 3 4 */  w swap - to w
         then
       then
       w
       99 to best
       sd 1 xor cells fn + @ 0 ?do
         sd 1 xor 8 * i + to e  e cells dup fx + @ d cells wx + @ - abs to dx  fy + @ d cells wy + @ - abs to dy
         dx dy max best min to best
       loop
       \ defence: fighters near the enemy watchmen, the more the further they are
       16 d cells wd + @ - 0 max  7 best min 7 swap -  *   ( w guard )
       -                                                    ( what the watchman is worth )
       sd s <> if negate then total + to total
     loop
   loop
   total ;

( ---- The computer: a turn at a time ---- )
create states 8 state# * allot   0 value sp
: keep-state ( -- )   st states sp state# * + state# move  sp 1+ to sp ;
: back-state ( -- )   sp 1- to sp  states sp state# * + st state# move ;

variable halebarde-seed   20261216 halebarde-seed !
: halebarde-random ( n -- 0..n-1 )
   halebarde-seed @ 1103515245 * 12345 + 2147483647 and dup halebarde-seed !
   65536 / swap mod ;
: position-hash ( -- h )   0  142 0 do 31 * i g@ done-bit invert and + 2147483647 and loop ;

3 value level
0 value noise   0 value keep#   0 value reply#
\ level: noise, turns kept, first actions of the reply tried (0: no reply looked at)
create strengths
   250 ,  1 ,  0 ,
    20 ,  1 ,  0 ,
     4 , 32 , 40 ,
     2 , 48 , 56 ,
     0 , 64 , 64 ,
5 constant levels
: strength! ( -- )
   level 1 max levels min 1- 3 * cells strengths +
   dup @ to noise  cell+ dup @ to keep#  cell+ @ to reply# ;

\ the best turns found, the best first
64 constant keep-max
create k-score keep-max cells allot   create k-a keep-max cells allot
create k-b keep-max cells allot       create k-hash keep-max cells allot
0 value k-n
: k@ ( i a -- x )   swap cells + @ ;
: k! ( x i a -- )   swap cells + ! ;
: keep-copy ( from to -- )
   over k-score k@ over k-score k!   over k-a k@ over k-a k!
   over k-b k@ over k-b k!   swap k-hash k@ swap k-hash k! ;
: keep-turn {: sc a b limit | h i -- :}
   k-n limit < 0= if sc limit 1- k-score k@ > 0= if exit then then
   position-hash to h
   k-n 0 ?do h i k-hash k@ = if unloop exit then loop   \ the same position by another order
   k-n limit < if k-n 1+ to k-n then
   k-n 1- to i
   begin i 0> if sc i 1- k-score k@ > else 0 then while i 1- i keep-copy  i 1- to i repeat
   sc i k-score k!  a i k-a k!  b i k-b k!  h i k-hash k! ;

: action-at ( i base n -- m|0 )   \ the action i of a list of n, 0 past its end
   >r over r> = if 2drop 0 else + legal-action then ;
: ?play ( m -- )   ?dup if play-action then ;
: scored ( s -- n )   dup 1 xor judge noise 1+ halebarde-random + ;

: turns {: me limit | b1 n1 b2 n2 a b -- :}   \ every turn of 2 actions, the best kept
   0 to k-n   mtop to b1   gen to n1
   n1 1+ 0 ?do
     i b1 n1 action-at to a
     keep-state  a ?play
     mtop to b2   a if gen else 0 then to n2
     n2 1+ 0 ?do
       i b2 n2 action-at to b
       keep-state  b ?play
       me scored a b limit keep-turn
       back-state
     loop
     b2 to mtop   back-state
   loop
   b1 to mtop ;

create b-score keep-max cells allot   create b-a keep-max cells allot
0 value b-n
: beam-add {: sc a limit | i -- :}
   b-n limit < 0= if sc limit 1- b-score k@ > 0= if exit then then
   b-n limit < if b-n 1+ to b-n then
   b-n 1- to i
   begin i 0> if sc i 1- b-score k@ > else 0 then while
     i 1- b-score k@ i b-score k!  i 1- b-a k@ i b-a k!  i 1- to i repeat
   sc i b-score k!  a i b-a k! ;

\ the best the side to play can get with one turn; stops as soon as it reaches stop
: best-reply {: stop | me b1 n1 b2 n2 best v a -- best :}
   side to me   win-score negate 2* to best
   0 to b-n   mtop to b1   gen to n1
   n1 1+ 0 ?do
     i b1 n1 action-at to a
     keep-state  a ?play  me me 1 xor judge a reply# beam-add  back-state
   loop
   b-n 0 ?do
     i b-a k@ to a
     keep-state  a ?play
     mtop to b2   a if gen else 0 then to n2
     n2 1+ 0 ?do
       i b2 n2 action-at ?dup if
         keep-state play-action  me me 1 xor judge to v  back-state
       else me me 1 xor judge to v then
       v best > if v to best then
       best stop < 0= if leave then
     loop
     b2 to mtop   back-state
     best stop < 0= if leave then
   loop
   b1 to mtop  best ;

create turn-buf 8 cells allot   0 value turn-n
: turn+ ( m -- )   turn-buf turn-n cells + !  turn-n 1+ to turn-n ;
: turn@ ( i -- m )   cells turn-buf + @ ;

( ---- The first turn: openings drawn at random, the best liked kept ---- )
create mixes   \ soldiers, archers, watchmen: never more than 2 watchmen out at once
   4 c, 2 c, 0 c,   3 c, 2 c, 1 c,   4 c, 1 c, 1 c,
   2 c, 2 c, 2 c,   3 c, 1 c, 2 c,   4 c, 0 c, 2 c,
6 constant mix-count
32 constant openings-tried
200 constant opening-noise
create rows 6 allot           \ the rows in a random order, 255 once taken
: rows-swap {: a b | t -- :}   rows a + c@ to t  rows b + c@ rows a + c!  t rows b + c! ;
: shuffle-rows ( -- )
   6 0 do i rows i + c! loop
   5 0 do i  i 6 i - halebarde-random +  rows-swap loop ;
create cand 8 cells allot   0 value cand-n
: enter-one {: kind | y -- :}   \ on the first free row that suits the kind
   6 0 do
     rows i + c@ to y
     y 255 <>  kind watchman = y 0= y 5 = or and 0=  and if
       255 rows i + c!
       entry kind +  side home-x y >g  >m
       dup cand cand-n cells + !  cand-n 1+ to cand-n  play-action
       unloop exit
     then
   loop ;
: enter-some ( n kind -- )   swap 0 ?do dup enter-one loop drop ;
: opening {: | me mix best v -- :}
   side to me   win-score negate to best
   openings-tried 0 do
     shuffle-rows  0 to cand-n
     mix-count halebarde-random 3 * mixes + to mix
     keep-state
     mix 2 + c@ watchman enter-some
     mix c@ soldier enter-some
     mix 1+ c@ archer enter-some
     me me 1 xor judge  opening-noise halebarde-random + to v
     back-state
     v best > if v to best  cand turn-buf 8 cells move  cand-n to turn-n then
   loop ;

: greedy {: | me b n a best bm -- :}   \ one action after the other: the first turn
   side to me
   begin
     actions-left 0> winner 0< and if
       me scored to best  0 to bm
       mtop to b  gen to n
       n 0 ?do
         b i + legal-action to a
         keep-state a play-action  me scored  back-state
         dup best > if to best  a to bm else drop then
       loop
       b to mtop  bm
     else 0 then
     dup
   while dup turn+ play-action repeat drop ;

: choose {: | me i best bi v -- i :}   \ the kept turn that stands the reply best
   side to me   win-score negate 2* to best   0 to bi
   k-n 0 ?do
     keep-state  i k-a k@ ?play  i k-b k@ ?play
     winner me = if back-state i unloop exit then
     end-turn
     best negate best-reply negate to v
     v best > if v to best  i to bi then
     back-state
   loop bi ;

( ---- Long turns: built action by action, the best beginnings kept ---- )
\ A node: score, position hash, length, 8 actions, state. A bank keeps the
\ best nodes, the best first: its count, its size, their order, the nodes.
160 constant bank-max
11 cells state# + constant node#
2 cells bank-max cells + bank-max node# * + constant bank#
: bank-n ( b -- a ) ;
: bank-cap ( b -- a )   cell+ ;
: bank-slot ( i b -- a )   2 cells + swap cells + ;   \ the order: slot numbers
: slot>node ( slot b -- node )   2 cells + bank-max cells + swap node# * + ;
: bank-node ( i b -- node )   dup >r bank-slot @ r> slot>node ;
: n-score ( node -- a ) ;            : n-hash ( node -- a )   cell+ ;
: n-len ( node -- a )   2 cells + ;  : n-acts ( node -- a )   3 cells + ;
: n-state ( node -- a )   11 cells + ;
: bank-clear ( cap b -- )   0 over bank-n !  bank-cap ! ;
: bank-add {: sc h b | n cap i slot node -- node|0 :}
   b bank-n @ to n  b bank-cap @ to cap
   n cap = if sc cap 1- b bank-node n-score @ > 0= if 0 exit then then
   n 0 ?do i b bank-node n-hash @ h = if 0 unloop exit then loop
   n cap < if n to slot  n to i  n 1+ b bank-n !
   else cap 1- b bank-slot @ to slot  cap 1- to i then
   begin i 0> if sc i 1- b bank-node n-score @ > else 0 then while
     i 1- b bank-slot @ i b bank-slot !  i 1- to i repeat
   slot i b bank-slot !
   slot b slot>node to node   sc node n-score !  h node n-hash !  node ;

create bank-a bank# allot   create bank-b bank# allot
create bank-best1 bank# allot   create bank-best2 bank# allot
bank-best1 value best-bank   \ where `beam` keeps the whole turns: the second bank is for the level 4 and 5 look at a third turn
: bank-best ( -- a )   best-bank ;
bank-a value from-bank   bank-b value to-bank
: full-hash ( -- h )   0  153 0 do i 151 <> if 31 * i g@ + 2147483647 and then loop ;
: node! {: m parent node | len -- :}   \ the node: its parent's actions, then m
   parent n-len @ to len
   parent n-acts node n-acts 8 cells move
   m if m node n-acts len cells + !  len 1+ to len then
   len node n-len !   st node n-state state# move ;
create root-node node# allot
0 value search-me   0 value best?   0 value top-score
: beam-try {: m parent | sc node -- :}
   search-me scored to sc
   sc top-score > if sc to top-score then
   sc full-hash to-bank bank-add to node   node if m parent node node! then
   best? if sc position-hash bank-best bank-add to node   node if m parent node node! then then ;
\ the turns of the side to play; best?: keep the whole turns in bank-best.
\ Stops once one of them reaches stop. The state is left as it was.
: beam {: width keep stop | parent base n more -- best :}
   side to search-me   keep to best?   win-score negate 2* to top-score
   st root-node n-state state# move   0 root-node n-len !
   keep if keep bank-best bank-clear   0 root-node beam-try   then
   search-me scored to top-score
   1 from-bank bank-clear
   0 0 from-bank bank-add drop   st 0 from-bank bank-node n-state state# move
   0 0 from-bank bank-node n-len !
   begin from-bank bank-n @ 0>  top-score stop < and while
     width to-bank bank-clear
     from-bank bank-n @ 0 ?do
       i from-bank bank-node to parent
       parent n-state st state# move
       mtop to base  gen to n
       n 0 ?do
         base i + legal-action to more
         parent n-state st state# move   more play-action   more parent beam-try
       loop
       base to mtop
     loop
     from-bank to-bank to from-bank to to-bank
   repeat
   root-node n-state st state# move   top-score ;

0 value width#   0 value long-keep#   0 value long-reply#   0 value long-k2#   0 value long-w3#
0 value beam-always   \ for measures: the long search for the rule 0 too
\ level: width of the beam, turns kept, width of the reply (0: none), then for the levels 4 and 5
\ only: the turns of the reply kept, and the width of the beam of my turn after each (0: stop at the reply)
create long-strengths
    3 ,  1 , 0 , 0 , 0 ,
   12 ,  1 , 0 , 0 , 0 ,
   24 , 12 , 4 , 0 , 0 ,
   24 ,  8 , 6 , 3 , 6 ,
   24 , 12 , 8 , 5 , 10 ,
create chosen node# allot
: take-node ( node -- )   \ its actions are the turn
   chosen node# move
   chosen n-len @ 0 ?do chosen n-acts i cells + @ turn+ loop ;
: deeper {: w2 k2 w3 | opp best v node -- v :}
   \ the side to play, looking at its k2 best turns and at my best turn after each: what it gets
   side to opp   win-score negate 2* to best
   keep-state
   bank-best2 to best-bank   w2 k2 win-score 4 * beam drop
   best-bank bank-n @ 0 ?do
     i best-bank bank-node to node   node n-state st state# move
     winner opp = if win-score to v
     else end-turn  w3 0 win-score 4 * beam negate to v then
     v best > if v to best then
   loop
   bank-best1 to best-bank
   back-state
   best win-score negate 2* = if opp opp 1 xor judge else best then ;
: long-turn {: | me best bi v node -- :}
   level 1 max levels min 1- 5 * cells long-strengths +
   dup @ to width#  cell+ dup @ to long-keep#  cell+ dup @ to long-reply#
   cell+ dup @ to long-k2#  cell+ @ to long-w3#
   side to me
   width# long-keep# win-score 4 * beam drop
   long-reply# 0> st-turns c@ 1 > and if
     win-score negate 2* to best   0 to bi
     st chosen n-state state# move
     bank-best bank-n @ 0 ?do
       i bank-best bank-node to node   node n-state st state# move
       winner me = if i to bi leave then
       end-turn
       long-k2# 0> if   long-reply# long-k2# long-w3# deeper negate
       else long-reply# 0 best negate beam negate then to v
       v best > if v to best  i to bi then
     loop
     chosen n-state st state# move
     bi bank-best bank-node take-node
   else 0 bank-best bank-node take-node then ;

: think-turn ( -- n )   \ the computer's turn for the side to play, in turn-buf
   strength!   0 to turn-n  0 to mtop  0 to sp
   keep-state
   first-turn? st-done c@ 0= and if opening
   else first-turn? st-done c@ 0<> or if greedy
   else turn-rule beam-always or if long-turn else
     side keep# turns
     k-n if
       reply# 0> st-turns c@ 1 > and if choose else 0 then
       dup k-a k@ ?dup if turn+ then   k-b k@ ?dup if turn+ then
     then
   then then then
   back-state  turn-n ;

new-game

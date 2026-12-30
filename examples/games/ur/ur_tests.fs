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
\ Tests of the engine ur.fs and of the mouse game ur_play.fs:
\   lugforth examples/games/ur/ur_tests.fs   (the output ends with PASS)
\ Both files are read line by line with the layers of Lugforth off
\ (layers-base): they use the words of the Forth 2012 standard only.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/ur/" path-buf swap move  path-buf 18 + r@ move
   path-buf r@ 18 + r/o open-file 0= if r> drop exit then drop
   path-buf 18 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
s" ur.fs" ' load-standard catch
s" ur_play.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=  0 t=   \ 1, 2: loaded with the standard words only

: put ( count p n -- )   slot ! ;
: empty ( side -- )   clear-board  to side ;   \ no piece at all
: total ( p -- n )   0  16 0 do over i at@ + loop  nip ;
: snapshot ( -- n )   \ the whole state in one number
   side 7 * die +   32 0 do 31 *  places i cells + @ + loop ;

( ---- The start ---- )
new-game
side 1 t=   die -1 t=   moves# 0 t=   outcome 0 t=
1 0 at@ 7 t=   -1 0 at@ 7 t=   1 total 7 t=
1 set-die   moves-left 1 t=   0 can? -1 t=   1 can? 0 t=
0 set-die   moves-left 0 t=
  4 shared? 0 t=   5 shared? -1 t=   12 shared? -1 t=   13 shared? 0 t=
4 rosette? -1 t=   8 rosette? -1 t=   14 rosette? -1 t=   5 rosette? 0 t=

( ---- A step, a rosette, the turn ---- )
new-game  2 set-die   0 move-kind 1 t=   0 make-move
1 2 at@ 1 t=   1 0 at@ 6 t=   side -1 t=   die -1 t=   moves# 1 t=
unmake-move   side 1 t=   die 2 t=   1 0 at@ 7 t=   1 2 at@ 0 t=
new-game  4 set-die   0 move-kind 3 t=   0 make-move   side 1 t=   \ a rosette: again

( ---- Taking in the middle, not on the middle rosette, not on the own rows ---- )
1 empty  6 1 0 put  1 1 5 put   1 -1 7 put  6 -1 0 put   2 set-die
5 move-kind 2 t=   5 make-move   -1 7 at@ 0 t=   -1 0 at@ 7 t=   1 7 at@ 1 t=   side -1 t=
unmake-move   -1 7 at@ 1 t=   -1 0 at@ 6 t=   1 5 at@ 1 t=   1 7 at@ 0 t=
1 empty  6 1 0 put  1 1 6 put   1 -1 8 put  6 -1 0 put   2 set-die
6 can? 0 t=   \ the rosette 8 is safe
1 empty  6 1 0 put  1 1 0 put   6 -1 0 put  1 -1 2 put   2 set-die
0 move-kind 1 t=   0 make-move   -1 2 at@ 1 t=   \ own rows do not meet
1 empty  2 1 5 put  5 1 0 put   7 -1 0 put   0 set-die  moves-left 0 t=
1 empty  1 1 5 put  1 1 7 put  5 1 0 put   2 set-die   5 can? 0 t=   7 can? -1 t=

( ---- Out: the exact number ---- )
1 empty  1 1 14 put  6 1 15 put   7 -1 0 put
2 set-die   14 can? 0 t=
1 set-die   14 move-kind 4 t=   outcome 0 t=   14 make-move   1 15 at@ 7 t=   outcome 1 t=
unmake-move   outcome 0 t=
-1 empty  1 -1 13 put  6 -1 15 put  2 set-die  13 make-move   outcome 2 t=

( ---- A turn lost ---- )
new-game  0 set-die  -1 make-move   side -1 t=   moves# 1 t=   unmake-move   side 1 t=   die 0 t=

( ---- Written down ---- )
: s= ( a n a2 n2 -- f )   compare 0= ;
new-game  4 set-die 0 make-move   0 ply>s s" 4 in-4*" s= -1 t=
2 set-die 0 make-move   1 ply>s s" 2 in-2" s= -1 t=
0 set-die -1 make-move   2 ply>s s" 0 pass" s= -1 t=
1 empty  6 1 0 put  1 1 5 put   1 -1 7 put  6 -1 0 put   2 set-die  5 make-move
0 ply>s s" 2 5x7" s= -1 t=
1 empty  1 1 14 put  7 -1 0 put  1 set-die 14 make-move   0 ply>s s" 1 14-out" s= -1 t=

( ---- The dice ---- )
: tally-dice {: | counts0 counts2 counts4 :}
   0 to counts0  0 to counts2  0 to counts4
   1600 0 do
      new-game  i 1+ ur-seed !  roll-dice
      die 0= if counts0 1+ to counts0 then
      die 2 = if counts2 1+ to counts2 then
      die 4 = if counts4 1+ to counts4 then
   loop
   counts0 50 150 within -1 t=   counts2 500 700 within -1 t=   counts4 50 150 within -1 t= ;
tally-dice

( ---- Random games: every turn can be taken back, no piece is lost ---- )
0 value bad
: nth-move {: k | n from :}   ( k -- from ) \ the k-th place that may move, -1 when none
   -1 to from  0 to n
   15 0 do i can? if n k = if i to from then n 1+ to n then loop  from ;
: fuzz {: | before n :}
   50 0 do
      new-game  i 977 * 1+ ur-seed !   0 to n
      begin outcome 0=  n 2000 < and while
         roll-dice  snapshot to before
         moves-left if ur-bit ur-bit 2* + ur-bit 4 * + moves-left mod nth-move else -1 then
         dup make-move unmake-move  snapshot before <> if bad 1+ to bad then
         make-move   1 total 7 <>  -1 total 7 <>  or if bad 1+ to bad then
         n 1+ to n
      repeat
      outcome 0= if bad 1+ to bad then
   loop ;
fuzz   bad 0 t=

( ---- The computer ---- )
1 to level
1 empty  1 1 14 put  6 1 15 put  7 -1 0 put  1 set-die   think 14 t=
3 to level   new-game 1 set-die  snapshot  think drop  snapshot swap t=
: self-play ( level -- f )   to level  new-game  0
   begin outcome 0= while
     roll-dice  think make-move  1+ dup 3000 > if drop 0 exit then
   repeat drop -1 ;
1 self-play -1 t=   2 self-play -1 t=
3 to level

( ---- The mouse game ---- )
0 value heard
: heard! ( n -- )   to heard ;
: no-change ( -- ) ;
' heard! is moved   ' no-change is changed
\ the cells: every place of the path has one, back and forth
: cells-back {: p | n :}   ( p -- f )
   -1
   16 0 do p i place-col p i place-row cell-place i <> if drop 0 then loop ;
1 cells-back -1 t=   -1 cells-back -1 t=
4 place-col 0 t=   5 place-col 0 t=   12 place-col 7 t=   13 place-col 7 t=   14 place-col 6 t=

\ several moves: one colour each, the same for the piece and its square, out too
: seat ( p n -- )   2dup 1 -rot at+!  drop -1 swap 0 at+! ;   \ from the start box
new-game  1 2 seat  1 14 seat  1 set-die   \ three moves: in, 2 to 3, 14 out
4 2 move-rank 0 t=   3 2 move-rank 0 t=
2 2 move-rank 1 t=   1 2 move-rank 1 t=
6 2 move-rank 2 t=   5 2 move-rank 2 t=
5 2 target 2 t=
\ the board on the screen: flat, upright (white at the left), mirrored
include ur_art.fs
: screen-back ( -- f )   -1  3 0 do 8 0 do
   i j screen-cell cell-at  j <> swap i <> or if drop 0 then loop loop ;
: turned {: t m :}   t to tall  m to mirrored ;
0 0 turned  0 2 screen-cell 2 t= 0 t=   screen-back -1 t=
-1 0 turned  0 2 screen-cell 0 t= 0 t=   screen-back -1 t=   1 on-left? -1 t=
-1 -1 turned  0 2 screen-cell 0 t= 2 t=   screen-back -1 t=   1 on-left? 0 t=
0 -1 turned  0 2 screen-cell 0 t= 0 t=   screen-back -1 t=   1 on-top? -1 t=
0 0 turned

-1 to computer  restart
need-roll? -1 t=   choosing? 0 t=   roll-it   heard 0 t=   die 0< 0 t=
new-game  1 set-die
4 2 target 1 t=   3 2 target 2 t=   4 0 target 0 t=   0 1 target 0 t=
4 2 move-rank 0 t=   3 2 move-rank 0 t=   \ a piece and its spot: one colour
3 2 click-cell   \ the square it goes to
1 1 at@ 1 t=   side -1 t=   last-from 0 t=   last-to 1 t=
computer-turn? -1 t=   auto? -1 t=   auto-step   die 0< 0 t=   auto-step   moves# 2 t=
new-game  2 set-die  4 2 click-cell   1 2 at@ 1 t=   \ the start box
\ a turn with no move waits for a click, then is lost
new-game  0 set-die   stuck? -1 t=   auto? 0 t=   auto-step   moves# 0 t=
pass-turn   heard 5 t=   side -1 t=   last-lost 1 t=
\ the computer too: it waits
-1 to computer  restart  side negate to side  0 set-die
computer-turn? -1 t=   auto? 0 t=   auto-step   die 0 t=   pass-turn   side 1 t=
pass-turn   moves# 1 t=   \ nothing to pass before a roll
\ taking back: the same roll again
0 to computer  restart  777 ur-seed !
: take-test {: | d m :}
   begin roll-it  stuck? while pass-turn repeat
   die to d  moves# to m
   15 0 do i can? if i ur-move leave then loop
   roll-it
   take-back   moves# m t=   die d t=
   15 0 do i can? if i ur-move leave then loop
   moves# m 1+ t= ;
-1 to computer  restart  777 ur-seed !
0 to computer  take-test
1 play-as   computer -1 t=   change-sides   computer 1 t=   change-sides   computer -1 t=
two-players computer 0 t=   two-players computer -1 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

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

\ Tests of the engine halebarde.fs and of the game halebarde_play.fs:
\   lugforth examples/games/halebarde/halebarde_tests.fs   (the output ends with PASS)
\ Both are read line by line with the layers of Lugforth off (layers-base):
\ they use standard words only.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/halebarde/" path-buf swap move  path-buf 25 + r@ move
   path-buf r@ 25 + r/o open-file 0= if r> drop exit then drop
   path-buf 25 + r> r/o open-file throw ;
: load-standard ( a n -- )
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
s" halebarde.fs" ' load-standard catch [
s" halebarde_play.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=  0 t=

( ---- Setting positions ---- )
: sq ( col row -- sq )   6 swap - 15 * + ;   \ column 0 is A, rows 1 to 6 as written
char a constant 'a
: on ( sq s kind -- )   >piece swap sq>g g! ;
: empty-field ( -- )   new-game  2 st-turns c!  ;   \ past the first turns
: can? ( from to -- f )   2>r legal drop 2r> find-action 0<> ;
: from-count {: src :}   0 legal 0 ?do i legal-action m-from src = if 1+ then loop ;

( ---- The start ---- )
0 to turn-rule
new-game
side 0 t=   actions-left 6 t=
0 soldier reserve@ 4 t=   1 archer reserve@ 2 t=   0 watchman reserve@ 4 t=
soldier negate from-count 6 t=   \ the 6 squares of column A
watchman negate from-count 4 t=  \ not on the two hills
watchman negate 0 1 sq can? 0 t=
watchman negate 0 2 sq can? -1 t=
soldier negate 14 3 sq can? 0 t=   \ not on the column of the other side

( ---- The soldier: 3 points, a hill costs 2 from the plain ---- )
empty-field   1 3 sq 0 soldier on        \ B3
1 3 sq 3 3 sq can? -1 t=                 \ D3, a hill: 1 + 2
1 3 sq 4 3 sq can? 0 t=                  \ E3: 1 + 2 + 1
empty-field   3 3 sq 0 soldier on        \ on a hill: hill to hill, hill to plain: 1
3 3 sq 6 3 sq can? -1 t=                 \ D3 to G3
empty-field   5 3 sq 0 soldier on        \ F3
5 3 sq 5 5 sq can? -1 t=   5 3 sq 5 6 sq can? 0 t=   \ F6 is a hill: 1 + 1 + 2
empty-field   1 2 sq 0 soldier on        \ B2 to D2, behind a column of friends, of enemies
2 1 sq 0 archer on  2 2 sq 0 archer on  2 3 sq 0 watchman on
1 2 sq 3 2 sq can? -1 t=
2 1 sq 1 archer on  2 2 sq 1 archer on  2 3 sq 1 watchman on
1 2 sq 3 2 sq can? 0 t=

( ---- The soldier attacks ---- )
empty-field   1 2 sq 0 soldier on   2 2 sq 1 soldier on
1 2 sq 2 2 sq find-action dup 0<> -1 t=  play-action
2 2 sq piece-at p-side 0 t=   1 2 sq piece-at 0 t=   1 soldier alive@ 3 t=
empty-field   1 2 sq 0 soldier on   2 2 sq 1 watchman on   -1 1 watchman r-cell st-reserve + count+
1 2 sq 2 2 sq can? 0 t=                  \ a watchman alone: 1 against 1 is not enough
3 2 sq 0 archer on
1 2 sq 2 2 sq can? -1 t=
1 2 sq 2 2 sq find-action play-action
1 watchman reserve@ 4 t=   1 watchman alive@ 4 t=
empty-field   1 2 sq 0 soldier on   2 2 sq 1 watchman on   -1 1 watchman r-cell st-reserve + count+
3 2 sq 0 watchman on
1 2 sq 2 2 sq can? -1 t=                 \ any piece of the side helps

( ---- The archer: 2 straight, 1 diagonal; shoots from a hill ---- )
empty-field   1 2 sq 0 archer on   2 2 sq 1 soldier on   \ on the plain
1 2 sq 2 2 sq can? 0 t=                  \ no shot
1 2 sq 3 2 sq can? 0 t=                  \ not through an enemy
1 2 sq 2 3 sq can? -1 t=                 \ diagonally
empty-field   3 3 sq 0 archer on   5 3 sq 1 soldier on  4 3 sq 1 watchman on  2 4 sq 1 archer on
3 3 sq 5 3 sq can? -1 t=   3 3 sq 4 3 sq can? -1 t=   3 3 sq 2 4 sq can? -1 t=
3 3 sq 5 3 sq find-action play-action
3 3 sq piece-at p-kind archer t=   5 3 sq piece-at 0 t=   1 soldier alive@ 3 t=

( ---- The watchman: 2 steps on the plain ---- )
empty-field   2 3 sq 0 watchman on       \ C3, D3 and E3 are hills
2 3 sq 3 3 sq can? 0 t=   2 3 sq 4 3 sq can? 0 t=   2 3 sq 2 5 sq can? -1 t=
empty-field   13 2 sq 0 watchman on      \ N2: column O is the camp
13 2 sq 14 2 sq find-action play-action
0 entered 1 t=   14 2 sq piece-at 0 t=   winner -1 t=
0 4 arrived? -1 t=   1 4 arrived? 0 t=       \ row 2 is y 4, kept for the drawing
0 4 arrive   0 3 arrived? -1 t=              \ the same row again: the next one
3 0 st-entered + count+   winner 0 t=

( ---- A turn ---- )
empty-field   1 2 sq 0 soldier on   1 5 sq 0 soldier on   1 3 sq 0 archer on
1 2 sq 1 1 sq find-action play-action
actions-left 1 t=
1 5 sq 2 5 sq can? 0 t=                  \ another soldier: no
1 3 sq 1 4 sq can? -1 t=                 \ an archer: yes
0 archer r-cell st-alive + 0 swap c!
1 5 sq 2 5 sq can? -1 t=                 \ no archer left: a second soldier
1 archer r-cell st-alive + drop
end-turn   side 1 t=   actions-left 2 t=   1 1 sq piece-at p-done? 0 t=

( ---- The computer ---- )
empty-field   13 2 sq 0 watchman on   3 0 st-entered + c!
3 to level   think-turn 0> -1 t=
: play-turn ( -- )   turn-n 0 ?do i turn@ play-action loop ;
play-turn   winner 0 t=
0 value legal?
: check-turn ( -- )   \ the actions found are legal, one after the other
   turn-n 0 ?do
     i turn@ 0 legal 0 ?do over i legal-action = or loop nip 0= if 0 to legal? then
     i turn@ play-action
   loop ;
: self-play ( level -- )
   to level  new-game  -1 to legal?
   40 0 do winner 0< 0= if leave then think-turn drop check-turn end-turn loop ;
1 self-play  legal? -1 t=   2 self-play  legal? -1 t=

( ---- Both sides are the same: a position and its mirror ---- )
create pos state# allot
: other ( p -- p' )   dup if 8 xor then ;
: swap-bytes {: a b | x :}   a c@ to x  b c@ a c!  x b c! ;
: mirror-row {: y | l r :}   \ columns reversed, sides exchanged
   8 0 do
     i y >g to l   14 i - y >g to r
     l g@  r g@ other l g!  other r g!
   loop ;
: mirror ( -- )
   6 0 do i mirror-row loop
   3 0 do st-reserve i +  st-reserve 3 + i +  swap-bytes
          st-alive i +  st-alive 3 + i +  swap-bytes loop
   st-entered st-entered 1+ swap-bytes
   side 1 xor st-side c! ;
0 value n0   0 value j0   0 value j1   0 value bad   0 value compared
: same-both ( -- )
   st pos state# move
   legal to n0   0 1 judge to j0   1 0 judge to j1
   mirror
   legal n0 <>   1 0 judge j0 <> or   0 1 judge j1 <> or   if bad 1+ to bad then
   compared 1+ to compared
   pos st state# move ;
: mirror-game ( -- )
   new-game
   60 0 do
     winner 0< 0= if leave then  same-both
     think-turn drop check-turn end-turn
   loop ;
1 to level   mirror-game  mirror-game  mirror-game
compared 100 > -1 t=   bad 0 t=

( ---- The four rules of a turn ---- )
: two-each ( -- )
   empty-field   1 2 sq 0 soldier on   1 5 sq 0 soldier on   1 3 sq 0 archer on
   1 4 sq 0 archer on   1 1 sq 0 watchman on ;
: act ( from to -- )   find-action play-action ;
1 to turn-rule  two-each
1 2 sq 2 2 sq act   1 3 sq 2 3 sq act
1 5 sq 2 5 sq can? 0 t=   1 1 sq 1 2 sq can? -1 t=   actions-left 1 t=
2 to turn-rule  two-each
1 2 sq 2 2 sq act
1 5 sq 2 5 sq can? -1 t=   1 3 sq 2 3 sq can? 0 t=   1 1 sq 1 2 sq can? 0 t=
2 2 sq 3 2 sq can? 0 t=                  \ a piece acts once
3 to turn-rule  two-each
1 2 sq 2 2 sq act   1 3 sq 2 3 sq act
1 5 sq 2 5 sq can? -1 t=   1 4 sq 2 4 sq can? -1 t=   1 1 sq 1 2 sq can? 0 t=
: all-legal ( rule -- )
   to turn-rule   1 self-play  legal? -1 t=   2 self-play  legal? -1 t= ;
1 all-legal   2 all-legal   3 all-legal
3 to level   3 self-play  legal? -1 t=
two-each  13 2 sq 0 watchman on   3 0 st-entered + c!
think-turn drop play-turn   winner 0 t=   \ a long turn finds the win
4 to level   new-game   two-each  13 2 sq 0 watchman on   3 0 st-entered + c!
think-turn drop play-turn   winner 0 t=   \ level 4 too
5 to level   new-game   two-each  13 2 sq 0 watchman on   3 0 st-entered + c!
think-turn drop play-turn   winner 0 t=   \ and level 5
3 to level
1 to level   mirror-game   bad 0 t=
2 to level   mirror-game   bad 0 t=
0 to turn-rule

( ---- Openings: legal, at most 2 watchmen, not always the same ---- )
create seen 40 cells allot   0 value seen-n
: opening-hash ( -- h )   position-hash ;
0 value too-many   0 value different
: one-opening ( -- )
   new-game  think-turn drop  check-turn
   4 0 watchman reserve@ - 2 > if too-many 1+ to too-many then
   opening-hash seen seen-n cells + !  seen-n 1+ to seen-n ;
: count-different ( -- )
   0 to different
   seen-n 0 do
     -1 i 0 ?do seen i cells + @ seen j cells + @ = if drop 0 then loop
     if different 1+ to different then
   loop ;
-1 to legal?
: many ( -- )   40 0 do one-opening loop ;
many count-different   legal? -1 t=   too-many 0 t=   different 20 > -1 t=

( ---- The game: clicks and taking back ---- )
: unseen ;   ' unseen is changed
-1 to computer   restart
soldier click-reserve   0 3 sq click-square
0 3 sq piece-at p-kind soldier t=   0 soldier reserve@ 3 t=
take-back   0 3 sq piece-at 0 t=   0 soldier reserve@ 4 t=
1 to computer   restart
pass   side 1 t=
computer-thinks   : run-steps begin computer-step 0= until ; run-steps
side 0 t=
2 players!   restart   computer-turn? -1 t=   computer-thinks run-steps
side 1 t=   computer-turn? -1 t=   computer-thinks run-steps   side 0 t=

0 4 arrive  new-game  0 4 arrived? 0 t=     \ a new game forgets the watchmen entered
: report   tfail @ 0= if ." PASS " tn @ . ." tests" else ." FAILED " tfail @ . then cr ;
report
bye

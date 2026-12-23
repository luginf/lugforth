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

\ A game of Halebarde et Gonfanon played by pointing, for any front end:
\ the piece taken, who the computer is, taking back. Standard Forth, on top
\ of halebarde.fs; it draws nothing. A front end gives the deferred word
\ changed ( -- ), run when the field is to be drawn again. A source of an
\ action is a square 0 to 89, or -kind for the reserve; -100 for none.

1 value computer        \ the side of the computer, 0 white, 1 black, -1 nobody, 2 both
2 constant both-sides
create side-levels 3 , 3 ,   \ the level of the computer playing white, black
: side-level@ ( s -- n )   cells side-levels + @ ;
: side-level! ( n s -- )   cells side-levels + ! ;
-100 constant nothing
nothing value selected
0 value last-n          \ the actions of the last turn of the computer:
create last-from 8 cells allot   create last-to 8 cells allot
defer changed ( -- )

: over? ( -- f )   winner 0< 0= ;
: computer-turn? ( -- f )   side computer =  computer both-sides = or  over? 0= and ;
: forget-last ( -- )   0 to last-n ;
: note-last ( m -- )   \ before it is played
   last-n 8 < if
     dup m-from last-from last-n cells + !   m-to last-to last-n cells + !
     last-n 1+ to last-n
   else drop then ;

400 constant history-max
create history history-max state# * allot   0 value history-n
: remember ( -- )   \ the position, to come back to it
   history-n history-max = if
     history state# + history history-max 1- state# * move  history-n 1- to history-n
   then
   st history history-n state# * + state# move   history-n 1+ to history-n ;
: take-back ( -- )   \ to the last position where you had to play
   begin history-n 0> while
     history-n 1- to history-n
     history history-n state# * + st state# move
     computer 0< side computer <> or if
       nothing to selected  forget-last  changed exit
     then
   repeat  nothing to selected  forget-last  changed ;

: find-action {: src sq -- m :}   \ the legal action from src to sq, 0 for none
   legal 0 ?do
     i legal-action dup m-from src =  over m-to sq = and if unloop exit then drop
   loop 0 ;
: target? ( sq -- f )   selected nothing = if drop 0 exit then  selected swap find-action 0<> ;
: movable? {: src :}   \ has the side to play a legal action from there
   legal 0 ?do i legal-action m-from src = if -1 unloop exit then loop 0 ;

: finish-turn ( -- )
   over? if exit then
   end-turn  nothing to selected  changed ;
: play ( m -- )   \ your action; the turn ends with its last one
   remember  play-action  nothing to selected
   over? 0= if legal 0= if end-turn then then  changed ;
: pass ( -- )   computer-turn? over? or if exit then  remember finish-turn ;

: pick-source {: src :}   \ take that piece, or let it go
   src movable? if
     src selected = if nothing else src then to selected
   else nothing to selected then
   changed ;
: click-square {: sq | p :}
   computer-turn? over? or if exit then
   selected nothing <> if
     selected sq find-action ?dup if forget-last play exit then
   then
   sq pick-source ;
: click-reserve ( kind -- )
   computer-turn? over? or if drop exit then  negate pick-source ;

( ---- The turn of the computer, one action at a time, to be seen ---- )
0 value plan-n   0 value plan-i
: computer-thinks ( -- )   \ then computer-step until it says false
   side side-level@ to level
   remember  think-turn to plan-n  0 to plan-i  forget-last ;
: computer-step ( -- f )   \ true: more to play
   plan-i plan-n < over? 0= and if
     plan-i turn@ dup note-last play-action  plan-i 1+ to plan-i
   then
   plan-i plan-n < over? 0= and if -1 changed exit then
   over? 0= if end-turn then  changed 0 ;

: restart ( -- )
   new-game  nothing to selected  0 to history-n  forget-last  changed ;
: drop-plan ( -- )   0 to plan-n  0 to plan-i ;   \ the computer's turn is given up
: players! ( n -- )   \ who the computer is: 0, 1, -1 nobody, 2 both
   to computer  drop-plan  nothing to selected  changed ;
: play-as ( s -- )   1 xor players! ;   \ you play the side s, the computer the other one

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

\ A game played with the mouse, for gfx_chess.fs and ui_chess.fs: the piece
\ taken, the last move, who the computer is, taking back, changing sides.
\ Standard Forth, on top of chess.fs. A front end gives the two deferred
\ words: moved ( capture? -- ) after each move (a sound), and changed ( -- )
\ when the board is to be drawn again.

-1 value computer      \ the color of the computer, 0 for two players
0 value flipped        \ the board seen from black
0 value selected       \ the square of the piece taken, 0 for none
0 value last-move
queen value promote-to \ the piece a pawn becomes on the last rank
defer moved ( capture? -- )
defer changed ( -- )

: computer-turn? ( -- f )   side computer =  outcome 0= and ;
: capture? ( m -- f )   dup m-to sq@ 0<>  swap m-flag 1 = or ;
: play-move ( m -- )
   dup capture? swap  dup to last-move  make-move
   0 to selected  moved changed ;
: find-move {: f t -- m :}   \ the legal move from f to t, with the promotion asked for
   legal 0 ?do
     i legal-move  dup m-from f =  over m-to t = and  if
       dup m-promo dup 0= swap promote-to = or if unloop exit then
     then drop
   loop 0 ;
: target? {: s -- f :}   \ a square where the piece taken can go
   selected 0= if 0 exit then
   legal 0 ?do
     i legal-move dup m-from selected =  swap m-to s =  and if -1 unloop exit then
   loop 0 ;
: click ( sq -- )   \ a click on a square: take a piece, or move it there
   outcome computer-turn? or if drop exit then
   dup sq@ dup off-board <> swap side * 0> and if to selected changed exit then   \ yours
   selected 0= if drop exit then
   selected swap find-move ?dup if play-move else 0 to selected changed then ;
: computer-plays ( -- )   think ?dup if play-move then ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   unmake-move
   computer if side computer = moves# 0> and if unmake-move then then
   0 to last-move  0 to selected  changed ;
: restart ( -- )   new-game  0 to last-move  0 to selected  changed ;
: play-as ( color -- )   negate to computer  computer 0> to flipped  0 to selected  changed ;
: change-sides ( -- )   computer if computer else side negate then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer if 0 else side negate then to computer  changed ;

( ---- Squares on the screen: size is the side of a square, in pixels ---- )
: >screen {: file rank size -- x y :}   \ the top left of a square
   flipped if 7 file - rank else file 7 rank - then  size * swap size * swap ;
: screen> {: x y size -- sq true | false :}   \ the square at x y, from the top left
   x 0< y 0< or if false exit then
   x size / y size /  2dup 8 < swap 8 < and 0= if 2drop false exit then
   flipped if swap 7 swap - swap else 7 swap - then >sq true ;

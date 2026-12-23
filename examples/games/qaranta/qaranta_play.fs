\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ QARANTA, its rules and its pieces: (c) 2026 Steve Gardner (explaya),
\ https://qarantagame.itch.io/qaranta. This port (the whole folder
\ examples/games/qaranta) is under the same licence as the rules, the
\ Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC
\ 4.0): https://creativecommons.org/licenses/by-nc/4.0/
\ Share and adapt it with attribution, never for a commercial purpose.

\ A game of QARANTA played by pointing at squares, for any front end that
\ draws a board (ui_qaranta.fs now; SDL2 or a terminal with a cursor later):
\ the piece taken, the last move, who the computer is, taking back,
\ changing sides. Standard Forth, on top of qaranta.fs; it draws nothing.
\ A front end gives the two deferred words: moved ( -- ) after each move
\ (a sound, the end of the game), and changed ( -- ) when the board is to be
\ drawn again. Squares are 0 to 63 (qaranta.fs), -1 for none.

1 value computer       \ the side of the computer, 0 white 1 black, -1 nobody
0 value flipped        \ the board seen from black
-1 value selected      \ the piece taken, -1 for none
0 value last-move      \ the last move played, 0 for none
defer moved ( -- )
defer changed ( -- )

: computer-turn? ( -- f )   side computer =  outcome 0= and ;
: play-move ( m -- )
   dup to last-move  make-move  -1 to selected  moved changed ;
: find-move {: f t -- m :}   \ the legal move from f to t, 0 for none
   legal 0 ?do
     i legal-move dup m-from f =  over m-to t = and if unloop exit then drop
   loop 0 ;
: target? {: sq -- f :}   \ a square where the piece taken can go
   selected 0< if 0 exit then
   legal 0 ?do
     i legal-move dup m-piece selected =  swap m-to sq =  and if -1 unloop exit then
   loop 0 ;
: movable? {: sq | p :}   \ a piece of the side to move with a legal move
   sq piece-at to p
   p 0< if 0 exit then
   p piece-side side <> if 0 exit then
   legal 0 ?do i legal-move m-piece p = if -1 unloop exit then loop 0 ;
: last-square? ( sq -- f )   \ the square the last move left, or reached
   last-move 0= if drop 0 exit then
   dup last-move m-from =  swap last-move m-to = or ;
: click ( sq -- )   \ a square pointed at: take a piece, or move it there
   outcome computer-turn? or if drop exit then
   dup 0< if drop exit then
   dup movable? if
     piece-at dup selected = if drop -1 then to selected  changed exit
   then
   selected 0< if drop exit then
   selected piece-sq swap find-move ?dup if play-move else -1 to selected changed then ;
: computer-plays ( -- )   think ?dup if play-move then ;
: last-from-history ( -- )   \ the move before, after a take back
   moves# if moves# 1- cells history + @ else 0 then to last-move ;
: take-back ( -- )   \ to the last position where it was your turn
   moves# 0= if exit then
   unmake-move
   computer 0< 0= if side computer = moves# 0> and if unmake-move then then
   last-from-history  -1 to selected  changed ;
: restart ( -- )   new-game  0 to last-move  -1 to selected  changed ;
: play-as ( s -- )   \ you play the side s, the computer the other one
   dup to flipped  1 xor to computer  -1 to selected  changed ;
: change-sides ( -- )   computer 0< if side else computer then play-as ;
: two-players ( -- )   \ or against the computer again, which takes the other side
   computer 0< if side 1 xor else -1 then to computer  changed ;

( ---- Squares on the screen: size is the side of a square, in pixels ---- )
: >screen ( sq size -- x y )   \ the top left of a square
   >r 8 /mod  flipped if 7 swap - swap 7 swap - swap then
   r@ * swap r> * swap ;
: screen> {: x y size -- sq :}   \ the square at x y from the top left, -1 for none
   x 0< y 0< or if -1 exit then
   x size / y size /  2dup 8 < swap 8 < and 0= if 2drop -1 exit then
   flipped if 7 swap - swap 7 swap - swap then
   8 * + ;

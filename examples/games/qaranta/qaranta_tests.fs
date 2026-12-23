\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ QARANTA, its rules and its pieces: (c) 2026 Steve Gardner (explaya),
\ https://qarantagame.itch.io/qaranta. This port (the whole folder
\ examples/games/qaranta) is under the same licence as the rules, the
\ Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC
\ 4.0): https://creativecommons.org/licenses/by-nc/4.0/
\ Share and adapt it with attribution, never for a commercial purpose.

\ Tests of the QARANTA engine qaranta.fs and of the game qaranta_play.fs:
\   lugforth examples/games/qaranta/qaranta_tests.fs   (the output ends with PASS)
\ The engine and the game are read line by line and each line evaluated
\ with the layers of Lugforth off (layers-base): they use the words of the
\ Forth 2012 standard only, so a terminal or an SDL2 front end can reuse
\ them anywhere.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/qaranta/" path-buf swap move  path-buf 23 + r@ move
   path-buf r@ 23 + r/o open-file 0= if r> drop exit then drop
   path-buf 23 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
s" qaranta.fs" ' load-standard catch [   \ [: a line that failed may have left a definition open
s" qaranta_play.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=  0 t=   \ 1, 2: the engine and the game loaded with the standard words only

( ---- Squares and names ---- )
: sq ( a n -- sq )   drop s>sq 0= if -1 then ;
s" a1" sq 56 t=   s" h8" sq 7 t=   s" e3" sq 44 t=   s" i1" sq -1 t=   s" a9" sq -1 t=
44 sq>s s" e3" compare 0 t=

( ---- The start ---- )
new-game   side 0 t=   moves# 0 t=   outcome 0 t=
s" a1" sq piece-at 0 t=   s" c2" sq piece-at 1 t=   s" e3" sq piece-at 2 t=
s" g4" sq piece-at 3 t=   s" h8" sq piece-at 4 t=   s" f7" sq piece-at 5 t=
s" d6" sq piece-at 6 t=   s" b5" sq piece-at 7 t=   s" d4" sq piece-at -1 t=
3 piece-kind 3 t=   5 piece-side 1 t=   0 stamina-left 7 t=
legal 61 t=        \ Diamond 14, Triangle 13, Square 11, Circle 23
: count-of ( p -- n )   0 legal 0 ?do i legal-move m-piece 2 pick = if 1+ then loop nip ;
0 count-of 14 t=   1 count-of 13 t=   2 count-of 11 t=   3 count-of 23 t=

( ---- Moves, voids, stamina ---- )
: move! ( a n -- f )   >move if make-move -1 else 0 then ;
s" e3-g5" move! -1 t=   side 1 t=   s" e3" sq void? -1 t=   s" g5" sq piece-at 2 t=
2 stamina-left 6 t=
s" b5-b4" move! -1 t=   s" b5" sq void? -1 t=
\ nothing enters a void, nothing crosses one
s" a1-b2" >move 0 t=          \ not the way of a Diamond
s" a1-a8" >move -1 t= drop    \ the Diamond slides up the file
s" c2-c1" >move 0 t=          \ the white Triangle never goes back
s" c2-a2" >move -1 t= drop    \ but sideways
s" g5-e3" >move 0 t=          \ the void e3 cannot be entered
s" g5-d2" >move 0 t=          \ nor crossed
s" g4-g5" >move 0 t=          \ nor a piece
s" a1-a8" >move -1 t=  move>s s" a1-a8" compare 0 t=
unmake-move unmake-move   moves# 0 t=   side 0 t=
s" e3" sq piece-at 2 t=   s" e3" sq void? 0 t=   2 stamina-left 7 t=   legal 61 t=

( ---- The black Triangle goes down the board ---- )
clear-board  1 to side  0 to moves#
5 s" d5" sq 0 place   0 s" h1" sq 7 place
s" d5-d4" >move -1 t= drop   s" d5-d6" >move 0 t=   s" d5-a5" >move -1 t= drop

( ---- Stamina: a piece moves 7 times ---- )
clear-board  0 to side  0 to moves#
3 s" d4" sq 7 place   4 s" h8" sq 0 place
legal 0 t=   outcome 1 t=          \ the Circle is tired: white has lost
3 s" d4" sq 6 place   legal 0 > -1 t=   outcome 0 t=

( ---- The end: walled in ---- )
clear-board  0 to side  0 to moves#
0 s" a1" sq 0 place   s" a2" sq void!   s" b1" sq void!   4 s" h8" sq 0 place
outcome 1 t=   think 0 t=
s" b1" sq piece-at -1 t=   s" a2" sq void? -1 t=

( ---- The computer ---- )
2 to level
\ the only move
clear-board  0 to side  0 to moves#
0 s" a1" sq 0 place  s" b1" sq void!  s" a3" sq void!  4 s" h8" sq 0 place
think move>s s" a1-a2" compare 0 t=
\ a win at once: the white Triangle shuts the only way out of black
clear-board  0 to side  0 to moves#
4 s" a8" sq 0 place  s" b8" sq void!       \ black: the Diamond can only go down, to a7
0 s" h1" sq 0 place  s" h2" sq void!       \ white: the Diamond, along the first row
1 s" c7" sq 0 place                         \ the Triangle slides left to a7
think move>s s" c7-a7" compare 0 t=
new-game  think 0<> -1 t=   moves# 0 t=
\ a whole game ends, in 56 half moves at most, with no move left
1 to level  new-game
: play-out ( -- )   begin outcome 0= while think make-move repeat ;
play-out  moves# 57 < -1 t=   legal 0 t=

( ---- The game played by pointing ---- )
variable redraws   variable plays
variable dummy  : count-moved 1 plays +! ;  ' count-moved is moved
: count-changed 1 redraws +! ;  ' count-changed is changed
-1 to computer  restart  0 plays !
s" e3" sq click   selected 2 t=   s" g5" sq target? -1 t=   s" e2" sq target? 0 t=
s" e3" sq click   selected -1 t=        \ again: put it down
s" h8" sq click   selected -1 t=        \ not the side to move
s" e3" sq click   s" g5" sq click   plays @ 1 t=  side 1 t=  last-move move>s s" e3-g5" compare 0 t=
s" e3" sq last-square? -1 t=   s" g5" sq last-square? -1 t=   s" a1" sq last-square? 0 t=
s" f7" sq click   s" f6" sq click   moves# 2 t=
take-back  moves# 1 t=  last-move move>s s" e3-g5" compare 0 t=
take-back  moves# 0 t=  last-move 0 t=
\ against the computer: taking back goes to your last turn
1 to computer  restart
s" e3" sq click  s" g5" sq click  computer-turn? -1 t=  computer-plays  moves# 2 t=
take-back  moves# 0 t=  side 0 t=
1 play-as  computer 0 t=  flipped 1 t=  computer-turn? -1 t=
two-players  computer -1 t=   two-players  computer 1 t=   \ it takes the side not to move
\ the screen, seen from white and from black
0 to flipped   s" a8" sq 50 >screen  0 t= 0 t=   s" h1" sq 50 >screen  350 t= 350 t=
10 360 50 screen> s" a1" sq t=   -1 5 50 screen> -1 t=   400 5 50 screen> -1 t=
1 to flipped   s" a8" sq 50 >screen  350 t= 350 t=   10 360 50 screen> s" h8" sq t=
0 to flipped

tfail @ 0= [if] ." PASS " tn @ . ." tests" cr [else] ." FAILED " tfail @ . cr [then]
bye

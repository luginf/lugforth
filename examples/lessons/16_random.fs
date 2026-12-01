\ 16. Random numbers, and a game: guess a number
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

variable seed   here seed !

: random ( -- n )   \ from 0 to 65535
   seed @ 31421 * 6927 + 65535 and dup seed ! ;
: choose ( n1 -- n2 )   \ from 0 to n1-1
   random * 65536 / ;

variable my-number
: limit ( n -- )
   choose my-number !
   cr ." Now type your guess as:  1234 guess" ;
: guess ( n -- )
   my-number @ 2dup = if 2drop cr ." correct!!!" exit then
   > if cr ." too high! " else cr ." too low. " then
   ." guess again?" ;
: greet ( -- )
   cr ." guess a number"
   cr ." this is a number guessing game.  i'll think"
   cr ." of a number between 0 and any limit you want."
   cr ." then you have to guess what it is."
   cr ." Set up the limit by typing:  100 limit" cr ;

cr .( 100 choose . => ) 100 choose .
cr .( 100 choose . => ) 100 choose .
cr .( 100 choose . => ) 100 choose . cr
greet

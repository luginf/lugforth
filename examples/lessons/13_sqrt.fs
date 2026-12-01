\ 13. Square root: add odd numbers
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: isqrt ( n -- root )   \ the largest root whose square is at most n
   >r 1 1                  ( square root )
   begin over r@ > 0= while
     dup 2* 1+ rot + swap 1+
   repeat
   nip 1- r> drop ;

cr .( 16 isqrt . => ) 16 isqrt .
cr .( 625 isqrt . => ) 625 isqrt .
cr .( 10000 isqrt . => ) 10000 isqrt .
cr .( 99 isqrt . => ) 99 isqrt . cr

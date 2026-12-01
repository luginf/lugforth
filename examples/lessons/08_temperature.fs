\ 8. Temperature conversion
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: f>c ( fahrenheit -- celsius )   32 - 10 18 */ ;
: c>f ( celsius -- fahrenheit )   18 10 */ 32 + ;

cr .( 90 f>c . => ) 90 f>c .
cr .( 0 c>f . => ) 0 c>f . cr

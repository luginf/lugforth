\ 18. CREATE DOES>: words that make words
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: const ( n "name" -- )
   create , ." created "
   does> @ ." fetched " ;

cr .( 123 const x => ) 123 const x
cr .( x . => ) x . cr

\ CREATE DOES> for a data structure: a vector of three numbers
: vec3 ( x y z "name" -- )
   create rot , swap , ,
   does> dup @ swap cell+ dup @ swap cell+ @ ;
: 3. ( x y z -- )   rot . swap . . ;
cr .( 111 222 333 vec3 xyz  xyz 3. => ) 111 222 333 vec3 xyz  xyz 3. cr

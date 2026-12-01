\ 2. The big F, drawn with words
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: bar    cr ." *****" ;
: post   cr ." *    " ;
: f      bar post bar post post post ;

cr .( type f and Enter: )
f cr

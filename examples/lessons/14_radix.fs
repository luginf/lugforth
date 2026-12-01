\ 14. Radix: numbers in other bases
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: octal-base    8 base ! ;
: binary-base   2 base ! ;

cr .( decimal 12345 hex . => ) decimal 12345 hex . decimal
cr .( hex abcd decimal . => ) hex abcd decimal .
cr .( decimal 100 binary-base . => ) decimal 100 binary-base . decimal
cr .( binary-base 101010101010 decimal . => ) binary-base 101010101010 decimal . cr

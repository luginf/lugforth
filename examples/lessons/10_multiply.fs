\ 10. The multiplication table
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: onerow ( row -- )
   cr dup 3 .r 4 spaces
   11 1 do dup i * 4 .r loop drop ;
: multiply ( -- )
   cr cr 7 spaces  11 1 do i 4 .r loop
   11 1 do i onerow loop cr ;

cr .( type multiply and Enter: )
multiply

\ 15. The ASCII table: each character in hexadecimal, octal and decimal
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: .base ( n width base -- )   base @ >r base ! .r r> base ! ;
: character ( n -- )
   dup dup 127 = if drop bl then emit  dup 3 16 .base  dup 4 8 .base  4 10 .base  2 spaces ;
: line ( n -- )   cr 6 0 do dup character 16 + loop drop ;
: table ( -- )   48 32 do i line loop cr ;

cr .( type table and Enter: )
table

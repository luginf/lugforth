\ 4. Repeated patterns: loops
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

variable width   \ the number of asterisks on a line

: asterisks ( -- )   width @ 0 ?do ." *" loop ;
: rectangle ( height width -- )
   width !  0 ?do cr asterisks loop ;
: parallelogram ( height width -- )   \ each line shifted to the right
   width !  dup 0 ?do cr dup i - spaces asterisks loop drop ;
: triangle ( width -- )   \ one more asterisk on each line
   1+ 1 ?do cr i width ! asterisks loop ;

cr .( 3 10 rectangle) 3 10 rectangle
cr .( 5 18 parallelogram) 5 18 parallelogram
cr .( 12 triangle) 12 triangle cr

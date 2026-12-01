\ 9. The weather report: IF ELSE THEN
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: weather ( fahrenheit -- )
   dup 55 < if ." too cold!" drop
   else 85 < if ." about right." else ." too hot!" then
   then ;

cr .( 90 weather => ) 90 weather
cr .( 70 weather => ) 70 weather
cr .( 32 weather => ) 32 weather cr

\ 7. Money exchange (the rates of 2021: change them)
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: nt      ( nt -- $ )      100 3355 */ ;
: $nt     ( $ -- nt )      3355 100 */ ;
: rmb     ( rmb -- $ )     100 947 */ ;
: $rmb    ( $ -- rmb )     947 100 */ ;
: hk      ( hk -- $ )      100 773 */ ;
: $hk     ( $ -- hk )      773 100 */ ;
: gold    ( ounces -- $ )  285 * ;
: $gold   ( $ -- ounces )  285 / ;
: silver  ( ounces -- $ )  495 100 */ ;
: $silver ( $ -- ounces )  100 495 */ ;
: ounce ( n -- n ) ;   \ nothing: it makes the sentence read well
: dollars ( n -- )   . ;

cr .( 5 ounce gold . => ) 5 ounce gold .
cr .( 10 ounce silver . => ) 10 ounce silver .
cr .( 100 $nt . => ) 100 $nt .
cr .( 20 $rmb . => ) 20 $rmb .
cr .( add bills of several kinds, then all of it in dollars: )
cr .( 1000 nt 500 hk + 320 rmb + dollars => ) 1000 nt 500 hk + 320 rmb + dollars cr

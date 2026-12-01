\ 17. Arrays: CELLS and +
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

\ (the eForth of chochain has a word th; here it is written in Forth)
: th ( a n -- a' )   cells + ;
: st th ;   : nd th ;   : rd th ;
create arr 5 cells allot

999 arr !   111 arr 1 st !   222 arr 2 nd !   333 arr 3 rd !   444 arr 4 th !
cr .( arr @ . => ) arr @ .
cr .( arr 1 st @ . => ) arr 1 st @ .
cr .( arr 2 nd @ . => ) arr 2 nd @ .
cr .( arr 3 rd @ . => ) arr 3 rd @ .
cr .( arr 4 th @ . => ) arr 4 th @ . cr

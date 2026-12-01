\ 11. Calendars: the weeks of any month from 1950 to 2099
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

\ (the original took 2000 for a common year: it is a leap year, fixed here)
variable julian   \ the day of 1/1 of the year, 0 for 1/1/1950
variable leap     \ 1 for a leap year, else 0

: year ( year -- )
   1949 - 1461 4 */mod   ( rest days-since-1/1/1949 )
   365 - julian !
   3 = if 1 else 0 then leap ! ;
: first ( month -- day )   \ the day of the year of the 1st of the month, from 0
   dup 1 = if drop 0 exit then
   dup 2 = if drop 31 exit then
   dup 3 = if drop 59 leap @ + exit then
   4 - 30624 1000 */ 90 + leap @ + ;
: stars ( -- )   60 0 do [char] * emit loop ;
: header ( -- )
   cr stars cr
   ."      sun     mon     tue     wed     thu     fri     sat"
   cr stars cr ;
: blanks ( month -- )   \ skip the days of the week before the 1st
   first julian @ + 7 mod 8 * spaces ;
: days ( month -- )
   dup first  swap 1+ first  over - 1+ 1 ?do   ( first )
     dup i + 1- julian @ + 7 mod 0= if i 1 > if cr then then
     i 8 u.r
   loop drop ;
: month ( n -- )   header dup blanks days cr stars cr ;
: january   year 1 month ;    : february  year 2 month ;
: march     year 3 month ;    : april     year 4 month ;
: may       year 5 month ;    : june      year 6 month ;
: july      year 7 month ;    : august    year 8 month ;
: september year 9 month ;    : october   year 10 month ;
: november  year 11 month ;   : december  year 12 month ;

cr .( 2024 may => )
2024 may

\ 12. Sines and cosines with integers (times 10000)
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

31416 constant pi*10k
10000 constant 10k
variable xs   \ the square of the angle

: kn ( n1 n2 -- n3 )   \ n3 = 10000 - n1*x*x/n2
   xs @ swap / negate 10k */ 10k + ;
: (sin) ( x -- sine*10k )   \ x in radians times 10000
   dup dup 10k */ xs !
   10k 72 kn 42 kn 20 kn 6 kn 10k */ ;
: (cos) ( x -- cosine*10k )
   dup 10k */ xs !
   10k 56 kn 30 kn 12 kn 2 kn ;
: sin_ ( degrees -- sine*10k )     pi*10k 180 */ (sin) ;
: cos_ ( degrees -- cosine*10k )   pi*10k 180 */ (cos) ;
: sin10k ( degrees -- sine*10k )
   360 mod dup 0< if 360 + then
   dup  46 < if sin_ exit then
   dup 136 < if 90 - cos_ exit then
   dup 226 < if 180 - sin_ negate exit then
   dup 316 < if 270 - cos_ negate exit then
   360 - sin_ ;
: cos10k ( degrees -- cosine*10k )   90 + sin10k ;

cr .( 90 sin10k . => ) 90 sin10k .
cr .( 45 sin10k . => ) 45 sin10k .
cr .( 30 sin10k . => ) 30 sin10k .
cr .( 0 sin10k . => ) 0 sin10k .
cr .( 90 cos10k . => ) 90 cos10k .
cr .( 45 cos10k . => ) 45 cos10k .
cr .( 0 cos10k . => ) 0 cos10k . cr

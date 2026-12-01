\ 3. FIG, the Forth Interest Group, in big letters
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: bar    cr ." *****" ;
: post   cr ." *    " ;
: f      bar post bar post post post ;
: center cr ."   *  " ;
: sides  cr ." *   *" ;
: triad1 cr ." * * *" ;
: triad2 cr ." **  *" ;
: triad3 cr ." *  **" ;
: triad4 cr ."  *** " ;
: quart  cr ." ** **" ;
: right  cr ." * ***" ;
: bigt   bar center center center center center center ;
: bigi   center center center center center center center ;
: bign   sides triad2 triad2 triad1 triad3 triad2 sides ;
: bigg   triad4 sides post right triad1 sides triad4 ;
: fig    f bigi bigg cr ;

cr .( type fig and Enter: )
fig


\ port of 
\ https://github.com/tabemann/zeptoforth/blob/master/test/rp2350/picocalc_christmas.fs
\ Copyright (c) 2026 Travis Bemann
\ MIT license


: turtle-no-run ;          \ charge la tortue sans lancer son invite
include gfx_turtle.fs

15 value level
fvariable length   60e length sf!
: length*  ( F: k -- )  length sf@ f* length sf! ;    \ length = length * k

: step ( -- )
  level 0> if
    length sf@ f>s forward
    -1 +to level
    0.8e length*
    recurse
    -2 +to level
    0.625e length*          \ / 0.8 puis * 0.5
    120 left
    recurse
    240 right
    recurse
    120 left
    3 +to level
    2e length*              \ / 0.5
    penup
    length sf@ f>s backward
    pendown
  then ;

: (draw-tree) ( -- )
  $00ff00 setpencolor  penup clearscreen  140 backward  pendown  step ;

: draw-tree ( -- )
  length sf@  level                  \ gardés, même si le dessin échoue
  ['] (draw-tree) catch
  $ffffff setpencolor
  swap to level  length sf!
  throw ;

draw-tree
watch          \ montre le dessin, Échap pour quitter
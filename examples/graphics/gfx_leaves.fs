
\ Feuilles / particules - port LugForth + SDL2
\ port of Leaves by Rostok
\ https://www.lexaloffle.com/bbs/?pid=157099#p


 gfx 
\ sdl2

\ ---------- reglages ----------
300 constant N
260 constant XMAX
 20 constant YMIN
100 constant YSPAN
  0 constant DEBUG

variable spd
50 spd !

variable acc
variable nact
100 nact !

6.283185307e0 fconstant tau

\ ---------- palette TIC-80 ----------
\ Couleurs RGB en hexadecimal
create pal
  $49333b ,  \ 0
  $742f29 ,  \ 1
  $ab5236 ,  \ 2
  $ff6c24 ,  \ 3
  $ffa300 ,  \ 4
  $ffec27 ,  \ 5
  $38b764 ,  \ 6
  $257179 ,  \ 7
  $29366f ,  \ 8
  $3b5dc9 ,  \ 9
  $41a6f6 ,  \ 10
  $73eff7 ,  \ 11
  $f4f4f4 ,  \ 12
  $94b0c2 ,  \ 13
  $ff77a8 ,  \ 14
  $ffccaa ,  \ 15

: set-col ( n -- )
  cells pal + @ color ;

\ ---------- etat ----------
create xs N floats allot
create ys N floats allot
create rj 11 floats allot

fvariable fx
fvariable fy
fvariable fp
fvariable fq
fvariable fu
fvariable fv
fvariable fb
fvariable fa
fvariable ft

variable col
variable idx
variable rr
variable t0

\ ---------- trigo ----------
: tsin ( -- )
  tau f* fsin ;

: psin ( -- )
  tsin fnegate ;

\ ---------- initialisation ----------
: init-rj
  11 0 do
    i s>f 2e0 f/
    4e0 f+
    9e0 f/
    psin
    3e0 f*
    rj i floats + f!
  loop ;

: rndy ( -- )
  1000 random s>f
  1000e0 f/
  YSPAN s>f f*
  YMIN s>f f+ ;

: init
  ticks 1 or rand-seed !

  N 0 do
    1000 random s>f
    1000e0 f/
    XMAX s>f f*
    fnegate
    xs i floats + f!

    rndy
    ys i floats + f!
  loop

  init-rj ;

\ ---------- coordonnees ----------
: ipx ( -- n )
  fx f@ floor f>s ;

: ipy ( -- n )
  fy f@ floor f>s ;

: respawn
  0e0 fx f!
  rndy fy f! ;

\ ---------- calcul position ----------
: next-pos
  fx f@ 1e0 f+
  fy f@ 99e0 f/
  tau f*
  fcos 3e0 f*
  f+
  fp f!

  fy f@
  fx f@ 99e0 f/
  ft f@ 8e0 f/
  psin
  2e0 f/
  f-
  psin
  f+
  fq f! ;

\ ---------- direction ----------
: dir
  fx f@ fp f@ f-
  fy f@ fq f@ f-
  fnegate fswap fatan2
  fa f!

  fa f@ fcos fu f!
  fa f@ fsin fnegate fv f! ;

\ ---------- luminosite ----------
: bval
  fa f@
  ft f@ 8e0 f/
  idx @ s>f 99e0 f/
  f-
  tau f*
  f+
  fsin
  fdup f*
  fb f! ;

: bcol
  fb f@ 4e0 f/
  0.1e0 f-
  tsin
  5e0 f*
  1e0 f+
  floor f>s
  15 and
  col ! ;

\ ---------- trainnee ----------
: trail
  col @ set-col

  11 0 do
    rj i floats + f@
    fb f@ f*
    fround f>s

    dup 0> if
      rr !
      ipx ipy rr @ disc
    else
      drop
    then

    ipx ipy dot

    fx f@ fu f@ f+ fx f!
    fy f@ fv f@ f+ fy f!
  loop ;

\ ---------- informations ----------
: bars ( ms -- )
  4 * 240 min
  15 ink
  0 0 swap 2 box

  14 ink
  67 0 1 4 box

  3 ink
  0 129 nact @ 240 N */ 3 box

  15 ink
  0 133 spd @ 2 * 3 box ;

\ ---------- frame ----------
: frame
  ticks t0 !

  black color cls

  ticks s>f 1000e0 f/ ft f!

  nact @ 0 do
    i 8 * idx !

    xs i floats + f@ fx f!
    ys i floats + f@ fy f!

    XMAX s>f fx f@ f< if
      respawn
    then

    next-pos
    dir
    bval
    bcol
    trail

    fp f@ xs i floats + f!
    fq f@ ys i floats + f!
  loop

  DEBUG if
    ticks t0 @ - bars
  then ;

\ ---------- commandes ----------
: keys
  key-left pressed? if
    spd @ 1- 5 max spd !
  then

  key-right pressed? if
    spd @ 1+ 100 min spd !
  then

  key-up pressed? if
    nact @ 2 + N min nact !
  then

  key-down pressed? if
    nact @ 2 - 5 max nact !
  then ;

\ ---------- boucle principale ----------
: run
  begin
    events
    keys

    spd @ acc +!

    acc @ 100 >= if
      -100 acc +!
      frame
    then

    flip

    quit?
  until

  close-screen ;

\ ---------- lancement ----------
: main
\ sdl2
\ gfx
  3 to zoom
  240 136 screen

  s" Leaves - LugForth" title

  init
  run ;

main

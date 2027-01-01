#! /usr/bin/env lugforth

\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ QARANTA, its rules and its pieces: (c) 2026 Steve Gardner (explaya),
\ https://qarantagame.itch.io/qaranta. This port (the whole folder
\ examples/games/qaranta) is under the same licence as the rules, the
\ Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC
\ 4.0): https://creativecommons.org/licenses/by-nc/4.0/
\ Share and adapt it with attribution, never for a commercial purpose.

\ QARANTA in 3D with the opengl words (OpenGL ES 3.0 through SDL2), against the
\ computer: the engine of qaranta.fs and the game of qaranta_play.fs, a board of
\ cuboids, the pieces as little solids, and a square that collapses sinks for good.
\   lugforth examples/games/qaranta/gl_qaranta.fs
\ Click a piece, then the square where it goes (the green discs show them); the
\ small cubes before a piece are the moves it has left. Drag to turn the board.
\   n  a new game        u  take back your move     f  change sides
\   1 to 5  the level    t  two players, or against the computer again
\   arrows  turn the board        v  the first view        esc  quit
\ The mesh is made again at each frame (the board is small): the squares, the
\ pieces and the dots go to one buffer of corners (place, normal, color) that
\ gl_scene.fs draws. A click is found by projecting the centre of each square.

opengl
include qaranta.fs
include qaranta_play.fs
include ../../graphics/gl_scene.fs
include ../../graphics/tiny_font.fs

720 constant qa3-win-w   540 constant qa3-win-h
0.3e fconstant qa3-sq-size                  \ the side of a square
fvariable qa3-yaw   fvariable qa3-pitch         \ how the board is seen, in radians
0 value qa3-thinking                        \ the computer is about to think: the screen says so first

$f0d9b5 constant qa3-light   $b58863 constant qa3-dark
$f6f669 constant qa3-chosen  $d8c860 constant qa3-last-light   $aaa23a constant qa3-last-dark
$1e1e22 constant qa3-void-color   $5a4a30 constant qa3-void-last   $5a3b24 constant qa3-wood
$3fa05a constant qa3-target-color

( ---- Writing corners: place, normal, color, 9 floats as in gl_scene.fs ---- )
0 value qa3-pen
: qa3-f>pen ( F: r -- ) qa3-pen sf!  sfloat +to qa3-pen ;
0 value qa3-tint   ( $rrggbb of the next corners )
: qa3-tint>pen ( -- )
   qa3-tint 16 rshift 255 and s>f 255e f/ qa3-f>pen
   qa3-tint 8 rshift 255 and s>f 255e f/ qa3-f>pen   qa3-tint 255 and s>f 255e f/ qa3-f>pen ;
fvariable qa3-cx   fvariable qa3-cy   fvariable qa3-cz   fvariable qa3-cnx   fvariable qa3-cny   fvariable qa3-cnz
: qa3-corner! ( -- )   ( the corner held in cx cy cz cnx cny cnz )
   qa3-cx sf@ qa3-f>pen qa3-cy sf@ qa3-f>pen qa3-cz sf@ qa3-f>pen  qa3-cnx sf@ qa3-f>pen qa3-cny sf@ qa3-f>pen qa3-cnz sf@ qa3-f>pen  qa3-tint>pen ;

20000 corner-size * constant qa3-mesh-bytes
create qa3-mesh-corners qa3-mesh-bytes allot

( ---- A local frame: a turn about the vertical, then a move ---- )
fvariable qa3-ox   fvariable qa3-oy   fvariable qa3-oz   fvariable qa3-rs   fvariable qa3-rc
: qa3-frame! ( F: x y z angle -- )   fsincos qa3-rc sf! qa3-rs sf!  qa3-oz sf! qa3-oy sf! qa3-ox sf! ;
fvariable qa3-lx   fvariable qa3-ly   fvariable qa3-lz
: qa3->world ( F: x y z -- )   \ into cx cy cz
   qa3-lz sf! qa3-ly sf! qa3-lx sf!
   qa3-lx sf@ qa3-rc sf@ f*  qa3-lz sf@ qa3-rs sf@ f* f+  qa3-ox sf@ f+  qa3-cx sf!
   qa3-ly sf@ qa3-oy sf@ f+  qa3-cy sf!
   qa3-lz sf@ qa3-rc sf@ f*  qa3-lx sf@ qa3-rs sf@ f* f-  qa3-oz sf@ f+  qa3-cz sf! ;
: qa3->normal ( F: nx ny nz -- )   \ turned as the frame, not moved
   qa3-lz sf! qa3-ly sf! qa3-lx sf!
   qa3-lx sf@ qa3-rc sf@ f*  qa3-lz sf@ qa3-rs sf@ f* f+  qa3-cnx sf!
   qa3-ly sf@ qa3-cny sf!
   qa3-lz sf@ qa3-rc sf@ f*  qa3-lx sf@ qa3-rs sf@ f* f-  qa3-cnz sf! ;

( ---- Points and triangles ---- )
create qa3-pts 80 3 * sfloats allot
: qa3-p! ( i F: x y z -- )   3 * sfloats qa3-pts + >r  r@ 2 sfloats + sf!  r@ sfloat+ sf!  r> sf! ;
: qa3-p@ ( i c -- F: r )   swap 3 * + sfloats qa3-pts + sf@ ;
fvariable qa3-ux   fvariable qa3-uy   fvariable qa3-uz   fvariable qa3-vx   fvariable qa3-vy   fvariable qa3-vz
fvariable qa3-nx   fvariable qa3-ny   fvariable qa3-nz   fvariable qa3-len
: qa3-pt-out ( i -- )   >r  r@ 0 qa3-p@  r@ 1 qa3-p@  r> 2 qa3-p@  qa3->world qa3-corner! ;
: qa3-tri-out {: a b c :}   \ a triangle of the points a b c, counter-clockwise seen from outside
   qa3-pen qa3-mesh-corners - qa3-mesh-bytes 3 corner-size * - > if exit then
   b 0 qa3-p@ a 0 qa3-p@ f- qa3-ux sf!   b 1 qa3-p@ a 1 qa3-p@ f- qa3-uy sf!   b 2 qa3-p@ a 2 qa3-p@ f- qa3-uz sf!
   c 0 qa3-p@ a 0 qa3-p@ f- qa3-vx sf!   c 1 qa3-p@ a 1 qa3-p@ f- qa3-vy sf!   c 2 qa3-p@ a 2 qa3-p@ f- qa3-vz sf!
   qa3-uy sf@ qa3-vz sf@ f*  qa3-uz sf@ qa3-vy sf@ f* f-  qa3-nx sf!
   qa3-uz sf@ qa3-vx sf@ f*  qa3-ux sf@ qa3-vz sf@ f* f-  qa3-ny sf!
   qa3-ux sf@ qa3-vy sf@ f*  qa3-uy sf@ qa3-vx sf@ f* f-  qa3-nz sf!
   qa3-nx sf@ fdup f*  qa3-ny sf@ fdup f* f+  qa3-nz sf@ fdup f* f+  fsqrt 1e-9 fmax qa3-len sf!
   qa3-nx sf@ qa3-len sf@ f/  qa3-ny sf@ qa3-len sf@ f/  qa3-nz sf@ qa3-len sf@ f/  qa3->normal
   a qa3-pt-out b qa3-pt-out c qa3-pt-out ;
: qa3-quad4 {: a b c d :}   a b c qa3-tri-out  a c d qa3-tri-out ;

( ---- Solids ---- )
fvariable qa3-bcx   fvariable qa3-bcy   fvariable qa3-bcz   fvariable qa3-bhx   fvariable qa3-bhy   fvariable qa3-bhz
: qa3-cuboid ( F: cx cy cz hx hy hz -- )   \ a box, its sides along the frame
   qa3-bhz sf! qa3-bhy sf! qa3-bhx sf!  qa3-bcz sf! qa3-bcy sf! qa3-bcx sf!
   8 0 do
      qa3-bcx sf@ qa3-bhx sf@ i 1 and if f+ else f- then
      qa3-bcy sf@ qa3-bhy sf@ i 2 and if f+ else f- then
      qa3-bcz sf@ qa3-bhz sf@ i 4 and if f+ else f- then
      i qa3-p!
   loop
   2 6 7 3 qa3-quad4   0 1 5 4 qa3-quad4   1 3 7 5 qa3-quad4
   0 4 6 2 qa3-quad4   4 5 7 6 qa3-quad4   0 2 3 1 qa3-quad4 ;
16 constant qa3-ns
fvariable qa3-ccx   fvariable qa3-ccy   fvariable qa3-ccz   fvariable qa3-cr   fvariable qa3-ch   fvariable qa3-cr2
fvariable qa3-sx   fvariable qa3-sz   fvariable qa3-cs   fvariable qa3-sn
: qa3-circle-xz ( i -- )   ( F: r -- )   \ the point i of the circle of radius r round ccx ccz, into sx sz
   s>f qa3-ns s>f f/ 6.2831853e f* fsincos   ( F: r sin cos )
   qa3-cs sf! qa3-sn sf!
   fdup qa3-cs sf@ f* qa3-ccx sf@ f+ qa3-sx sf!   qa3-sn sf@ f* qa3-ccz sf@ f+ qa3-sz sf! ;
: qa3-cylinder ( F: cx cy cz r h -- )   \ up from cy, no bottom
   qa3-ch sf! qa3-cr sf! qa3-ccz sf! qa3-ccy sf! qa3-ccx sf!
   qa3-ns 0 do
      qa3-cr sf@ i qa3-circle-xz
      qa3-sx sf@ qa3-ccy sf@ qa3-sz sf@ i qa3-p!
      qa3-sx sf@ qa3-ccy sf@ qa3-ch sf@ f+ qa3-sz sf@ qa3-ns i + qa3-p!
   loop
   qa3-ccx sf@ qa3-ccy sf@ qa3-ch sf@ f+ qa3-ccz sf@ 2 qa3-ns * qa3-p!
   qa3-ns 0 do
      i  i qa3-ns +  i 1+ qa3-ns mod qa3-ns +  i 1+ qa3-ns mod  qa3-quad4
      2 qa3-ns *  i 1+ qa3-ns mod qa3-ns +  i qa3-ns +  qa3-tri-out
   loop ;
: qa3-next ( i -- j )   1+ qa3-ns mod ;
: qa3-annulus ( F: cx cy cz r1 r2 h -- )   \ a ring, up from cy: r1 outside, r2 inside
   qa3-ch sf! qa3-cr2 sf! qa3-cr sf! qa3-ccz sf! qa3-ccy sf! qa3-ccx sf!
   qa3-ns 0 do
      qa3-cr sf@ i qa3-circle-xz
      qa3-sx sf@ qa3-ccy sf@ qa3-ch sf@ f+ qa3-sz sf@ i qa3-p!
      qa3-sx sf@ qa3-ccy sf@ qa3-sz sf@ qa3-ns i + qa3-p!
      qa3-cr2 sf@ i qa3-circle-xz
      qa3-sx sf@ qa3-ccy sf@ qa3-ch sf@ f+ qa3-sz sf@ qa3-ns 2* i + qa3-p!
      qa3-sx sf@ qa3-ccy sf@ qa3-sz sf@ qa3-ns 3 * i + qa3-p!
   loop
   qa3-ns 0 do
      i qa3-ns +  i  i qa3-next  i qa3-next qa3-ns +  qa3-quad4                          \ outside
      i qa3-next qa3-ns 3 * +  i qa3-next qa3-ns 2* +  i qa3-ns 2* +  i qa3-ns 3 * +  qa3-quad4   \ inside
      i qa3-next  i  i qa3-ns 2* +  i qa3-next qa3-ns 2* +  qa3-quad4                    \ the top
   loop ;
fvariable qa3-tcx   fvariable qa3-tcy   fvariable qa3-tcz   fvariable qa3-tl   fvariable qa3-tw   fvariable qa3-th
: qa3-prism ( F: cx cy cz l w h -- )   \ a triangle pointing to -z, l long, w half wide, h high
   qa3-th sf! qa3-tw sf! qa3-tl sf!  qa3-tcz sf! qa3-tcy sf! qa3-tcx sf!
   qa3-tcx sf@ qa3-tcy sf@ qa3-tcz sf@ qa3-tl sf@ f-  0 qa3-p!
   qa3-tcx sf@ qa3-tw sf@ f-  qa3-tcy sf@  qa3-tcz sf@ qa3-tl sf@ 0.6e f* f+  1 qa3-p!
   qa3-tcx sf@ qa3-tw sf@ f+  qa3-tcy sf@  qa3-tcz sf@ qa3-tl sf@ 0.6e f* f+  2 qa3-p!
   qa3-tcx sf@ qa3-tcy sf@ qa3-th sf@ f+ qa3-tcz sf@ qa3-tl sf@ f-  3 qa3-p!
   qa3-tcx sf@ qa3-tw sf@ f-  qa3-tcy sf@ qa3-th sf@ f+  qa3-tcz sf@ qa3-tl sf@ 0.6e f* f+  4 qa3-p!
   qa3-tcx sf@ qa3-tw sf@ f+  qa3-tcy sf@ qa3-th sf@ f+  qa3-tcz sf@ qa3-tl sf@ 0.6e f* f+  5 qa3-p!
   3 4 5 qa3-tri-out   0 2 1 qa3-tri-out
   0 1 4 3 qa3-quad4   0 3 5 2 qa3-quad4   1 2 5 4 qa3-quad4 ;

( ---- The pieces ---- )
: qa3-body-of ( p -- rgb )   piece-side if $26262e else $f4efe2 then ;
: qa3-ink-of ( p -- rgb )   piece-side if $78b4ff else $c02828 then ;
: qa3-sq-xz ( sq -- )  ( F: -- x z )   \ where a square is, the board seen from the side of the player
   1 >screen s>f 3.5e f- qa3-sq-size f*  s>f 3.5e f- qa3-sq-size f*  fswap ;
fvariable qa3-pxx   fvariable qa3-pzz   fvariable qa3-lift
0.12e fconstant qa3-body-high
: qa3-cross-bars ( F: -- )   \ + in the frame
   0e qa3-body-high 0.025e f+ 0e  0.10e 0.025e 0.028e qa3-cuboid
   0e qa3-body-high 0.025e f+ 0e  0.028e 0.025e 0.10e qa3-cuboid ;
: qa3-symbol {: p up :}
   p qa3-ink-of to qa3-tint
   qa3-pxx sf@ qa3-lift sf@ qa3-pzz sf@
   p piece-kind case
      0 of 0e qa3-frame! qa3-cross-bars endof                                     \ Diamond: +
      1 of up if 0e else 3.14159265e then qa3-frame!
           0e qa3-body-high 0e  0.11e 0.09e 0.05e qa3-prism endof                 \ Triangle: points ahead
      2 of 0.78539816e qa3-frame! qa3-cross-bars endof                           \ Square: x
      3 of 0e qa3-frame!
           0e qa3-body-high 0e  0.095e 0.062e 0.05e qa3-annulus endof             \ Circle: o
   endcase ;
: qa3-draw-piece {: p sq :}
   sq qa3-sq-xz qa3-pzz sf! qa3-pxx sf!
   p selected = if 0.07e else 0e then qa3-lift sf!
   p qa3-body-of to qa3-tint
   qa3-pxx sf@ qa3-lift sf@ qa3-pzz sf@ 0e qa3-frame!
   0e 0e 0e 0.115e qa3-body-high qa3-cylinder
   p  p piece-side 0= flipped 0= =  qa3-symbol ;
: qa3-draw-pips {: p sq :}   \ the moves left, a cube each, before the piece
   sq qa3-sq-xz qa3-pzz sf! qa3-pxx sf!
   p stamina-left
   7 0 do
      dup i > if p qa3-ink-of else $808088 then to qa3-tint
      qa3-pxx sf@ 0e qa3-pzz sf@ 0e qa3-frame!
      i 3 - s>f 0.036e f*  0.012e  0.125e  0.012e 0.012e 0.012e  qa3-cuboid
   loop drop ;

( ---- The board ---- )
: qa3-light? ( sq -- f )   8 /mod + 1 and 0= ;
: qa3-square-color ( sq -- rgb )
   dup piece-at dup 0< 0= swap selected = and if drop qa3-chosen exit then
   dup last-square? if qa3-light? if qa3-last-light else qa3-last-dark then exit then
   qa3-light? if qa3-light else qa3-dark then ;
fvariable qa3-fx   fvariable qa3-fz
: qa3-draw-squares ( -- )
   0e 0e 0e 0e qa3-frame!
   64 0 do
      i qa3-sq-xz qa3-fz sf! qa3-fx sf!
      i void? if
         i last-square? if qa3-void-last else qa3-void-color then to qa3-tint
         qa3-fx sf@ -0.085e qa3-fz sf@  0.148e 0.015e 0.148e qa3-cuboid
      else
         i qa3-square-color to qa3-tint
         qa3-fx sf@ -0.05e qa3-fz sf@  0.148e 0.05e 0.148e qa3-cuboid
      then
   loop ;
: qa3-draw-targets ( -- )
   0e 0e 0e 0e qa3-frame!   qa3-target-color to qa3-tint
   64 0 do
      i target? if i qa3-sq-xz qa3-fz sf! qa3-fx sf!  qa3-fx sf@ 0e qa3-fz sf@ 0.045e 0.012e qa3-cylinder then
   loop ;
: qa3-draw-pieces ( -- )
   64 0 do
      i piece-at dup 0< if drop else i qa3-draw-piece then
   loop ;
: qa3-draw-all-pips ( -- )
   64 0 do
      i piece-at dup 0< if drop else i qa3-draw-pips then
   loop ;
: qa3-board-mesh ( -- bytes )
   qa3-mesh-corners to qa3-pen
   0e 0e 0e 0e qa3-frame!   qa3-wood to qa3-tint
   0e -0.12e 0e  1.3e 0.02e 1.3e qa3-cuboid
   qa3-draw-squares qa3-draw-targets qa3-draw-pieces qa3-draw-all-pips
   qa3-pen qa3-mesh-corners - ;

( ---- Text over the board: the squares of tiny_font.fs, straight on the screen ---- )
8000 corner-size * constant qa3-text-bytes
create qa3-text-corners qa3-text-bytes allot
fvariable qa3-layer
: qa3-screen-corner ( x y -- )
   s>f qa3-win-h s>f f/ 2e f* 1e f- fnegate qa3-cy sf!   s>f qa3-win-w s>f f/ 2e f* 1e f- qa3-cx sf!
   qa3-layer sf@ qa3-cz sf! qa3-corner! ;
: qa3-text-box {: x y bw bh :}
   qa3-pen qa3-text-corners - qa3-text-bytes 6 corner-size * - > if exit then
   qa3-layer sf@ 0.00002e f- qa3-layer sf!
   x y qa3-screen-corner  x y bh + qa3-screen-corner  x bw + y bh + qa3-screen-corner
   x y qa3-screen-corner  x bw + y bh + qa3-screen-corner  x bw + y qa3-screen-corner ;
' qa3-text-box is tiny-box
: qa3-paint ( $rrggbb -- ) to qa3-tint ;
2 value qa3-tsz
: qa3-say {: x y a n :}   x y a n qa3-tsz tiny-type   x n qa3-tsz tiny-width +  y ;
: qa3-.side ( s -- a n )   if s" BLACK" else s" WHITE" then ;
: qa3-say# ( x y n -- x' y )   0 <# #s #> qa3-say ;
: qa3-status ( -- )
   3 to qa3-tsz  $f0e070 qa3-paint
   outcome if side 1 xor qa3-.side 12 12 2swap qa3-say s"  WINS" qa3-say 2drop exit then
   qa3-thinking if 12 12 s" THINKING" qa3-say 2drop exit then
   side qa3-.side 12 12 2swap qa3-say s"  TO PLAY" qa3-say 2drop ;
: qa3-players ( -- )
   2 to qa3-tsz  $f4f1de qa3-paint
   computer 0< if 12 44 s" TWO PLAYERS" qa3-say
   else 12 44 s" YOU: " qa3-say computer 1 xor qa3-.side qa3-say then
   s"   LEVEL " qa3-say level qa3-say# 2drop
   last-move if $a0c0ff qa3-paint 12 64 last-move move>s qa3-say 2drop then ;
: qa3-legend ( -- )
   2 to qa3-tsz  $8890b0 qa3-paint
   12 qa3-win-h 44 - s" DRAG TURNS  N NEW  U UNDO  F SIDES  T TWO  1-5 LEVEL  ESC QUIT" qa3-say 2drop
   12 qa3-win-h 24 - s" RULES (C) STEVE GARDNER, CC BY-NC 4.0" qa3-say 2drop ;
: qa3-text-mesh ( -- bytes )
   qa3-text-corners to qa3-pen  -0.9e qa3-layer sf!
   0.4e qa3-cnx sf!  0.7e qa3-cny sf!  0.6e qa3-cnz sf!
   qa3-status qa3-players qa3-legend
   qa3-pen qa3-text-corners - ;

( ---- The camera ---- )
: qa3-turn-y {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 0 m!  a 10 m!  fdup fnegate a 2 m!  a 8 m! ;
: qa3-turn-x {: a :} ( F: radians -- )
   fsincos a m-identity
   fdup a 5 m!  a 10 m!  fdup a 6 m!  fnegate a 9 m! ;
4.3e fconstant qa3-eye
: qa3-cameras ( -- )
   gl-size {: pw ph :}
   projection pw ph m-perspective
   qa3-yaw sf@ model qa3-turn-y
   qa3-pitch sf@ view-turn qa3-turn-x
   view-move m-identity  qa3-eye fnegate view-move 14 m!
   view-move view-turn view m*
   view model seen m*
   projection seen mvp m* ;

create qa3-night 4 sfloats allot
0.063e qa3-night sf!  0.094e qa3-night 4 + sf!  0.19e qa3-night 8 + sf!  1e qa3-night 12 + sf!
: qa3-card ( a bytes -- buffer count )   dup corner-size / >r gl-buffer r> ;
: qa3-free ( buffer -- )   ?dup if gl-delete-buffer then ;
matrix qa3-flat   matrix qa3-fit
: qa3-fitting ( -- )   \ the letters keep their shape whatever the window: they fill its narrow side (as gl_chess.fs)
   gl-size {: pw ph :}
   qa3-fit m-identity
   pw qa3-win-h * ph qa3-win-w * > if
      ph qa3-win-w * s>f pw qa3-win-h * s>f f/ qa3-fit 0 m!
   else
      pw qa3-win-h * s>f ph qa3-win-w * s>f f/ qa3-fit 5 m!
   then ;
\ The meshes stay on the card between two changes of the position (a turn of the
\ board is only the matrices): they are made again when qa3-dirty is set.
0 value qa3-board-buf   0 value qa3-board-n   0 value qa3-text-buf   0 value qa3-text-n
-1 value qa3-dirty
: qa3-rebuild ( -- )
   qa3-board-buf qa3-free   qa3-text-buf qa3-free
   qa3-mesh-corners qa3-board-mesh qa3-card to qa3-board-n to qa3-board-buf
   qa3-text-corners qa3-text-mesh qa3-card to qa3-text-n to qa3-text-buf
   0 to qa3-dirty ;
: qa3-draw ( -- )
   qa3-cameras  qa3-night gl-clear
   scene-use
   qa3-dirty if qa3-rebuild then
   qa3-board-buf qa3-board-n corners-of
   qa3-flat m-identity  qa3-fitting  u-mvp qa3-fit gl-matrix  u-model qa3-flat gl-matrix
   qa3-text-buf qa3-text-n corners-of ;

( ---- Finding the square under the pointer ---- )
fvariable qa3-vx0   fvariable qa3-vy0   fvariable qa3-vz0
: qa3-m@ ( a i -- F: r )   sfloats + sf@ ;
: qa3-clip ( i -- F: c )   \ a row of mvp times (vx0 vy0 vz0 1)
   >r  qa3-vx0 sf@ mvp r@ qa3-m@ f*  qa3-vy0 sf@ mvp r@ 4 + qa3-m@ f* f+
   qa3-vz0 sf@ mvp r@ 8 + qa3-m@ f* f+  mvp r> 12 + qa3-m@ f+ ;
: qa3-pick-square ( x y -- sq )   \ the nearest square centre, within 50 pixels, or -1
   gl-size {: mx my pw ph | best bd :}
   -1 to best  2500 to bd
   64 0 do
      i qa3-sq-xz qa3-vz0 sf! qa3-vx0 sf!  0.03e qa3-vy0 sf!
      0 qa3-clip 3 qa3-clip f/ 1e f+ 2e f/ pw s>f f* f>s  mx -  dup *
      1 qa3-clip 3 qa3-clip f/ fnegate 1e f+ 2e f/ ph s>f f* f>s  my -  dup *  +
      dup bd < if to bd i to best else drop then
   loop best ;

( ---- Keys and the mouse ---- )
create qa3-was 256 allot   qa3-was 256 erase
: qa3-just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and qa3-was + 2dup c@ 0= and >r c! r> ;
0 value qa3-held   0 value qa3-dragged   0 value qa3-press-x   0 value qa3-press-y   0 value qa3-last-x   0 value qa3-last-y
: qa3-mouse-control ( -- )
   LEFT-BUTTON pressed? if
      qa3-held 0= if mouse-x dup to qa3-press-x to qa3-last-x  mouse-y dup to qa3-press-y to qa3-last-y  0 to qa3-dragged  -1 to qa3-held then
      mouse-x qa3-press-x - abs mouse-y qa3-press-y - abs + 8 > if -1 to qa3-dragged then
      qa3-dragged if
         mouse-x qa3-last-x - s>f 0.01e f* qa3-yaw sf@ f+ qa3-yaw sf!
         mouse-y qa3-last-y - s>f 0.01e f* qa3-pitch sf@ f+  1.5e fmin  0.2e fmax  qa3-pitch sf!
      then
      mouse-x to qa3-last-x  mouse-y to qa3-last-y
   else
      qa3-held qa3-dragged 0= and if qa3-press-x qa3-press-y qa3-pick-square click then
      0 to qa3-held
   then ;
: qa3-first-view ( -- )   0e qa3-yaw sf!  0.9e qa3-pitch sf! ;
: qa3-handle-keys ( -- )
   [char] n qa3-just if restart then
   [char] u qa3-just if take-back then
   [char] f qa3-just if change-sides then
   [char] t qa3-just if two-players then
   [char] v qa3-just if qa3-first-view then
   6 1 do [char] 0 i + qa3-just if i to level then loop
   key-left pressed? if qa3-yaw sf@ 0.03e f- qa3-yaw sf! then
   key-right pressed? if qa3-yaw sf@ 0.03e f+ qa3-yaw sf! then
   key-up pressed? if qa3-pitch sf@ 0.02e f- 0.2e fmax qa3-pitch sf! then
   key-down pressed? if qa3-pitch sf@ 0.02e f+ 1.5e fmin qa3-pitch sf! then ;

: qa3-nothing ( -- ) ;
: qa3-changed ( -- )   -1 to qa3-dirty ;
' qa3-nothing is moved   ' qa3-changed is changed   \ the two words of qaranta_play.fs
: qa3-think-now ( -- )   computer-plays  0 to qa3-thinking  -1 to qa3-dirty ;
: qa3-step ( -- )
   events
   qa3-mouse-control qa3-handle-keys
   qa3-thinking if qa3-think-now else computer-turn? if -1 to qa3-thinking  -1 to qa3-dirty then then
   qa3-draw gl-flip ;
: qaranta-3d ( -- )
   qa3-win-w qa3-win-h gl-screen  s" QARANTA in 3D" title
   scene-program
   qa3-first-view  restart
   begin qa3-step key-esc pressed? quit? or until
   gl-close ;

[defined] qaranta-no-run [if] [else]
ticks qaranta-seed !
qaranta-3d bye
[then]

\ title:   Hello TIC-80
\ author:  Luginfo10
\ desc:    the words of TIC-80 in Lugforth: move the ball with the arrows
\ license: Apache License 2.0
\ script: forth
\
\ In TIC-80 (with the Forth of Lugforth), or in Lugforth itself:
\   lugforth examples/graphics/tic80_hello.fth
\ or at the prompt:  include examples/graphics/tic80_hello.fth
\ Esc ends it in Lugforth. Z changes the color (with a beep: SFX 0), X paints the
\ background.

\ Outside TIC-80: load its words (TIC-80 has no gfx-tic80, and skips this)
[DEFINED] gfx-tic80 [IF] gfx-tic80 [THEN]

VARIABLE px    VARIABLE py    VARIABLE col    VARIABLE t

: BOOT   120 px !  68 py !  2 col !  0 t !
  7 0 DO  I 0 2 MSET  LOOP ;   \ a row of bricks (tile 2) in the map

: MOVE
  0 BTN IF  py @ 1- 8 MAX py ! THEN
  1 BTN IF  py @ 1+ 127 MIN py ! THEN
  2 BTN IF  px @ 1- 8 MAX px ! THEN
  3 BTN IF  px @ 1+ 231 MIN px ! THEN
  4 60 6 BTNP IF  col @ 1+ 15 AND 1 MAX col !
    0 col @ 4 20 0 15 0 SFX  THEN ;   \ effect 0, the note of the color, octave 4

: SCENE
  0 CLS
  0 0 240 9 8 RECT
  S" Hello Forth!" 2 2 12 FALSE 1 FALSE PRINT DROP
  0 9 239 9 9 LINE
  20 30 40 20 14 RECTB
  200 40 12 6 13 ELLIB
  180 110 230 110 205 80 6 TRI
  0 0 7 1 176 112 -1 1 MAP
  1 60 70 0 2 0 t @ 30 / 3 AND 1 1 SPR   \ the star of tile 1, turning
  5 BTN IF  1 10 col @ 9 PAINT  THEN
  px @ py @ 8 col @ CIRC
  px @ py @ 8 12 CIRCB
  S" TIME" 2 128 13 FALSE 1 FALSE PRINT
  TIME 1000 / 0 <# #S #> ROT 4 + 128 13 TRUE 1 FALSE PRINT DROP ;

: TIC   MOVE SCENE  t @ 1+ t ! ;

\ <TILES>
\ 001:0004400000044000444444440444444000444400044004404400004400000000
\ 002:33333d3333333d33dddddddd3d3333333d333333dddddddd33333d3333333d33
\ </TILES>

\ <WAVES>
\ 000:00000000ffffffff00000000ffffffff
\ </WAVES>

\ <SFX>
\ 000:00000000100010002000200030003000400040005000500060006000700070008000800090009000a000a000b000b000c000c000d000d000e000e000400000000000
\ </SFX>

\ Outside TIC-80: run it (TIC-80 calls BOOT and TIC itself). It stays the
\ last line: the sections above are read as the file is included.
[DEFINED] tic80-run [IF] tic80-run [THEN]

\ Copyright 2026 Luginfo10
\
\ Licensed under the Apache License, Version 2.0 (the "License");
\ you may not use this file except in compliance with the License.
\ You may obtain a copy of the License at
\
\     http://www.apache.org/licenses/LICENSE-2.0
\
\ Unless required by applicable law or agreed to in writing, software
\ distributed under the License is distributed on an "AS IS" BASIS,
\ WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
\ See the License for the specific language governing permissions and
\ limitations under the License.

( The words of TIC-80 on the SDL2 window and the web page, shared by the POSIX and Web builds )
\
\ gfx-tic80 loads them into the vocabulary tic80 (after sdl2), then a cartridge written
\ for Lugforth inside TIC-80 (ports/tic80) runs here too:
\   gfx-tic80
\   include game.fth
\   tic80-run            \ BOOT once, then TIC 60 times a second; Esc ends it
\ The names and stack effects are those of ports/tic80/api.h (the pForth binding of TIC-80),
\ so CLS takes a color here: sdl2's cls is hidden while tic80 is in the search order.
\ The screen is 240x136, shown 3 times its size, in the 16 colors of SWEETIE-16 (0 to 15).
\ All the words of the API are here (ports/tic80/api.h), with the memory of TIC-80 at its
\ addresses (PEEK POKE MEMCPY MEMSET: screen, palette, palette map, offset, tiles, map, input,
\ sound registers, waves, sfx, music, pmem, flags, font) and the sections of a cartridge
\ (tiles, sprites, map, flags, palette, waves, sfx, patterns, tracks, screen).
\ Not portable: TSTAMP is POSIX only, FFT and FFTS give 0 (no sound input), SYNC knows the
\ bank 0 only, the blit segment of $3ffc and the alternate font are not read, PMEM is kept
\ in memory, not in a file. The sound is mono.
\ Buttons of player 1: arrows, Z X A S (by their place on a QWERTY keyboard, as TIC-80).
\ The font is the one of TIC-80 (src/core/font.inl, MIT License, Copyright (c) 2017 Vadim
\ Grigoruk, see NOTICE); the ellipses follow its drawEllipse. NOTE: the block below is a
\ string, so it must not contain a vertical bar, not even in a comment.

forth definitions
\ tic80-loader: what finds and loads the words and the carts of TIC-80 (gfx-tic80, lugforth
\ cart.fth), apart from internals; the words of TIC-80 themselves go into tic80
vocabulary tic80-loader   also tic80-loader definitions
: tic80-source r|
sdl2 definitions  vocabulary tic80  also tic80 definitions

240 constant tic-w   136 constant tic-h
create tic-palette   ( SWEETIE-16, the default palette of TIC-80 )
  $1a1c2c , $5d275d , $b13e53 , $ef7d57 , $ffcd75 , $a7f070 , $38b764 , $257179 ,
  $29366f , $3b5dc9 , $41a6f6 , $73eff7 , $f4f4f4 , $94b0c2 , $566c86 , $333c57 ,
( The memory of TIC-80, 96K, at the addresses of TIC-80: PEEK, POKE and MEMCPY reach it.
  The screen and the tiles keep one byte a pixel, in fb-0 and tic-tiles, for speed: their
  addresses are translated by ram-c@ and nib@. Everything else is in tic-ram as is. )
$18000 constant ram-size
create tic-ram ram-size allot   tic-ram ram-size erase
: ram ( offset -- a ) tic-ram + ;
$3fc0 constant r-pal     $3ff0 constant r-pmap     $3ff8 constant r-border
$8000 constant r-map     $ff80 constant r-input    $ff8c constant r-sfxpos   $ff9c constant r-regs
$ffe4 constant r-waves   $100e4 constant r-sfx     $11164 constant r-patterns
$13e64 constant r-tracks $13ffc constant r-mstate  $14000 constant r-stereo
$14004 constant r-pmem   $14404 constant r-flags   $14604 constant r-font
create fb-0 tic-w tic-h * allot   create fb-1 tic-w tic-h * allot   ( the screens of VBANK 0 and 1 )
fb-0 value tic-fb   fb-1 value fb-other   ( the color of each pixel: PIX reads it, PAINT fills it )
0 value clip-l   0 value clip-t   tic-w value clip-r   tic-h value clip-b   ( r and b excluded )

( ---- Pixels: everything is drawn by rows, clipped, into tic-fb; flip shows it ---- )
: pal-map ( c -- c' )   \ the palette map of $3ff0: a color drawn becomes another one
  15 and dup 2/ r-pmap ram + c@ swap 1 and if 4 rshift then 15 and ;
: tic-span-raw { x y w c -- }   \ w pixels from x y to the right
  y clip-t < y clip-b >= or if exit then
  x clip-l max  x w + clip-r min  over -   ( start count )
  dup 0> if  swap y tic-w * + tic-fb +  swap c fill  else 2drop then ;
: tic-span ( x y w c -- ) pal-map tic-span-raw ;
: tic-dot ( x y c -- ) >r 1 r> tic-span ;
: tic-in? ( x y -- f ) 0 tic-h within swap 0 tic-w within and ;

( Rows of a filled shape: the leftmost and rightmost pixel of each row, as in TIC-80 )
create sides-l tic-h cells allot   create sides-r tic-h cells allot
: sides-init ( -- ) tic-h 0 do tic-w sides-l i cells + !  -1 sides-r i cells + ! loop ;
: side ( x y -- )
  dup 0 tic-h within 0= if 2drop exit then
  cells >r
  dup sides-l r@ + @ < if dup sides-l r@ + ! then
  dup sides-r r@ + @ > if dup sides-r r@ + ! then
  drop r> drop ;
: sides-draw { y0 y1 c -- }   \ fills the rows y0 to y1
  y1 1+ y0 max y0 ?do
    i 0 tic-h within if
      sides-l i cells + @  i  sides-r i cells + @ sides-l i cells + @ - 1+  c tic-span
    then
  loop ;
0 value tic-sides   0 value tic-ink   \ pixels go to the sides (-1), are drawn in tic-ink (0), or both (1)
: e-pix ( x y -- )
  tic-sides 0< if side exit then
  tic-sides if 2dup side then tic-ink tic-dot ;

( Lines: Bresenham )
0 value ldx   0 value ldy   0 value lsx   0 value lsy   0 value lerr
: tic-line { x0 y0 x1 y1 -- }
  x1 x0 - abs to ldx   y1 y0 - abs negate to ldy
  x0 x1 < if 1 else -1 then to lsx   y0 y1 < if 1 else -1 then to lsy
  ldx ldy + to lerr
  begin
    x0 y0 e-pix
    x0 x1 = y0 y1 = and 0=
  while
    lerr 2* dup ldy >= if ldy lerr + to lerr  x0 lsx + to x0 then
    ldx <= if ldx lerr + to lerr  y0 lsy + to y0 then
  repeat ;

( Ellipses: the algorithm of Alois Zingl, as drawEllipse of TIC-80 )
0 value ex0  0 value ey0  0 value ex1  0 value ey1  0 value ea  0 value eb  0 value eb1
0 value edx  0 value edy  0 value eerr  0 value ee2
: tic-ellipse ( x0 y0 x1 y1 -- )
  to ey1 to ex1 to ey0 to ex0
  ex0 ex1 > ey0 ey1 > or if exit then
  ex1 ex0 - to ea   ey1 ey0 - to eb   eb 1 and to eb1
  1 ea - 4 * eb * eb * to edx
  eb1 1+ 4 * ea * ea * to edy
  edx edy + eb1 ea * ea * + to eerr
  ey0 eb 1+ 2/ + to ey0   ey0 eb1 - to ey1
  ea 8 * ea * to ea   eb 8 * eb * to eb1
  begin
    ex1 ey0 e-pix  ex0 ey0 e-pix  ex0 ey1 e-pix  ex1 ey1 e-pix
    eerr 2* to ee2
    ee2 edy <= if ey0 1+ to ey0  ey1 1- to ey1  edy ea + to edy  eerr edy + to eerr then
    ee2 edx >=  eerr 2* edy >  or if
      ex0 1+ to ex0  ex1 1- to ex1  edx eb1 + to edx  eerr edx + to eerr then
    ex0 ex1 >
  until
  begin ey0 ey1 - eb < while   \ the tips of a flat ellipse
    ex0 1- ey0 e-pix  ex1 1+ ey0 e-pix  ey0 1+ to ey0
    ex0 1- ey1 e-pix  ex1 1+ ey1 e-pix  ey1 1- to ey1
  repeat ;

( ---- Drawing ---- )
create zbuf tic-w tic-h * cells allot   0 value z-used   ( the depth of TTRI, cleared by CLS )
: CLS ( color -- )
  { c }  clip-b clip-t max clip-t ?do clip-l i clip-r clip-l - c tic-span loop
  z-used clip-l clip-t or 0= and clip-r tic-w = and clip-b tic-h = and if
    zbuf tic-w tic-h * cells erase  0 to z-used then ;
: PIX ( x y -- color )   2dup tic-in? if tic-w * + tic-fb + c@ else 2drop 0 then ;
: PIX! ( x y color -- )   tic-dot ;
: LINE ( x0 y0 x1 y1 color -- )   to tic-ink 0 to tic-sides tic-line ;
: RECT ( x y w h color -- )   { x y w h c }  h 0 max 0 ?do x y i + w c tic-span loop ;
: RECTB ( x y w h color -- )
  { x y w h c }
  w 0> h 0> and if
    x y w c tic-span   x y h + 1- w c tic-span
    h 0 ?do  x y i + c tic-dot  x w + 1- y i + c tic-dot  loop
  then ;
: CIRC ( x y r color -- )
  { x y r c }  sides-init -1 to tic-sides
  x r - y r - x r + y r + tic-ellipse  y r - y r + c sides-draw ;
: CIRCB ( x y r color -- )
  to tic-ink 0 to tic-sides  { x y r }  x r - y r - x r + y r + tic-ellipse ;
: ELLI ( x y a b color -- )
  { x y a b c }  sides-init -1 to tic-sides
  x a - y b - x a + y b + tic-ellipse  y b - y b + c sides-draw ;
: ELLIB ( x y a b color -- )
  to tic-ink 0 to tic-sides  { x y a b }  x a - y b - x a + y b + tic-ellipse ;
: TRI ( x1 y1 x2 y2 x3 y3 color -- )
  { x1 y1 x2 y2 x3 y3 c }  sides-init -1 to tic-sides
  x1 y1 x2 y2 tic-line  x2 y2 x3 y3 tic-line  x3 y3 x1 y1 tic-line
  y1 y2 min y3 min  y1 y2 max y3 max  c sides-draw ;
: TRIB ( x1 y1 x2 y2 x3 y3 color -- )
  to tic-ink 0 to tic-sides  { x1 y1 x2 y2 x3 y3 }
  x1 y1 x2 y2 tic-line  x2 y2 x3 y3 tic-line  x3 y3 x1 y1 tic-line ;
: CLIP ( x y w h -- )
  { x y w h }  x 0 max to clip-l  y 0 max to clip-t
  x w + tic-w min to clip-r  y h + tic-h min to clip-b ;
: CLIP0 ( -- ) 0 0 tic-w tic-h CLIP ;

( PAINT: from x y, the pixels of the same color, or up to the border color when it is not -1 )
create p-stack tic-w tic-h * cells allot   0 value psp
0 value p-old   0 value p-new   0 value p-bor
: p-match? ( x y -- f )
  over clip-l clip-r within over clip-t clip-b within and 0= if 2drop 0 exit then
  PIX  p-bor 0< if p-old = else dup p-bor <> swap p-new <> and then ;
: p-try ( x y -- )   \ painted as soon as it is pushed, so pushed once
  2dup p-match? if
    2dup 1 p-new tic-span-raw  tic-w * +  p-stack psp cells + !  psp 1+ to psp
  else 2drop then ;
: PAINT ( x y color border -- )
  to p-bor  pal-map to p-new
  2dup tic-in? 0= if 2drop exit then
  2dup PIX to p-old
  p-bor 0< p-old p-new = and if 2drop exit then
  0 to psp  p-try
  begin psp while
    psp 1- to psp  p-stack psp cells + @ tic-w /mod   ( x y )
    2dup 1- p-try  2dup 1+ p-try  over 1- over p-try  swap 1+ swap p-try
  repeat ;

( ---- Text: the font of TIC-80, 6 pixels high, glyphs of 8 bytes, bit 0 the left pixel ---- )
create tic-font
  $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $0c c, $0c c, $0c c, $00 c, $0c c, $00 c, $00 c, $00 c,   \ 32 33
  $0a c, $0a c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $0a c, $1f c, $0a c, $1f c, $0a c, $00 c, $00 c, $00 c,   \ 34 35
  $1e c, $05 c, $0e c, $14 c, $0f c, $00 c, $00 c, $00 c, $11 c, $08 c, $04 c, $02 c, $11 c, $00 c, $00 c, $00 c,   \ 36 37
  $02 c, $05 c, $16 c, $09 c, $16 c, $00 c, $00 c, $00 c, $04 c, $02 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c,   \ 38 39
  $08 c, $04 c, $04 c, $04 c, $08 c, $00 c, $00 c, $00 c, $02 c, $04 c, $04 c, $04 c, $02 c, $00 c, $00 c, $00 c,   \ 40 41
  $04 c, $15 c, $0e c, $15 c, $04 c, $00 c, $00 c, $00 c, $00 c, $04 c, $0e c, $04 c, $00 c, $00 c, $00 c, $00 c,   \ 42 43
  $00 c, $00 c, $00 c, $06 c, $04 c, $02 c, $00 c, $00 c, $00 c, $00 c, $0e c, $00 c, $00 c, $00 c, $00 c, $00 c,   \ 44 45
  $00 c, $00 c, $00 c, $06 c, $06 c, $00 c, $00 c, $00 c, $10 c, $08 c, $04 c, $02 c, $01 c, $00 c, $00 c, $00 c,   \ 46 47
  $0e c, $1b c, $17 c, $13 c, $0e c, $00 c, $00 c, $00 c, $0c c, $0e c, $0c c, $0c c, $1e c, $00 c, $00 c, $00 c,   \ 48 49
  $0f c, $18 c, $0e c, $03 c, $1f c, $00 c, $00 c, $00 c, $1f c, $18 c, $0c c, $19 c, $0e c, $00 c, $00 c, $00 c,   \ 50 51
  $0c c, $0e c, $0b c, $1f c, $08 c, $00 c, $00 c, $00 c, $1f c, $03 c, $0f c, $18 c, $0f c, $00 c, $00 c, $00 c,   \ 52 53
  $0e c, $03 c, $0f c, $13 c, $0e c, $00 c, $00 c, $00 c, $1f c, $18 c, $0c c, $06 c, $03 c, $00 c, $00 c, $00 c,   \ 54 55
  $0e c, $13 c, $0e c, $13 c, $0e c, $00 c, $00 c, $00 c, $0e c, $13 c, $1e c, $10 c, $0e c, $00 c, $00 c, $00 c,   \ 56 57
  $06 c, $06 c, $00 c, $06 c, $06 c, $00 c, $00 c, $00 c, $06 c, $06 c, $00 c, $06 c, $04 c, $02 c, $00 c, $00 c,   \ 58 59
  $08 c, $04 c, $02 c, $04 c, $08 c, $00 c, $00 c, $00 c, $00 c, $0e c, $00 c, $0e c, $00 c, $00 c, $00 c, $00 c,   \ 60 61
  $02 c, $04 c, $08 c, $04 c, $02 c, $00 c, $00 c, $00 c, $1e c, $18 c, $0c c, $00 c, $0c c, $00 c, $00 c, $00 c,   \ 62 63
  $0e c, $15 c, $1d c, $01 c, $0e c, $00 c, $00 c, $00 c, $0e c, $13 c, $13 c, $1f c, $13 c, $00 c, $00 c, $00 c,   \ 64 65
  $0f c, $13 c, $0f c, $13 c, $0f c, $00 c, $00 c, $00 c, $0e c, $13 c, $03 c, $13 c, $0e c, $00 c, $00 c, $00 c,   \ 66 67
  $0f c, $13 c, $13 c, $13 c, $0f c, $00 c, $00 c, $00 c, $1f c, $03 c, $0f c, $03 c, $1f c, $00 c, $00 c, $00 c,   \ 68 69
  $1f c, $03 c, $0f c, $03 c, $03 c, $00 c, $00 c, $00 c, $1e c, $03 c, $1b c, $13 c, $1e c, $00 c, $00 c, $00 c,   \ 70 71
  $13 c, $13 c, $1f c, $13 c, $13 c, $00 c, $00 c, $00 c, $1e c, $0c c, $0c c, $0c c, $1e c, $00 c, $00 c, $00 c,   \ 72 73
  $1f c, $18 c, $18 c, $1b c, $0e c, $00 c, $00 c, $00 c, $13 c, $0b c, $07 c, $0b c, $13 c, $00 c, $00 c, $00 c,   \ 74 75
  $03 c, $03 c, $03 c, $03 c, $1f c, $00 c, $00 c, $00 c, $1b c, $1f c, $1f c, $15 c, $11 c, $00 c, $00 c, $00 c,   \ 76 77
  $13 c, $17 c, $1f c, $1b c, $13 c, $00 c, $00 c, $00 c, $0e c, $13 c, $13 c, $13 c, $0e c, $00 c, $00 c, $00 c,   \ 78 79
  $0f c, $13 c, $13 c, $0f c, $03 c, $00 c, $00 c, $00 c, $0e c, $13 c, $13 c, $13 c, $0e c, $10 c, $00 c, $00 c,   \ 80 81
  $0f c, $13 c, $13 c, $0f c, $13 c, $00 c, $00 c, $00 c, $1e c, $07 c, $0e c, $1c c, $0f c, $00 c, $00 c, $00 c,   \ 82 83
  $1e c, $0c c, $0c c, $0c c, $0c c, $00 c, $00 c, $00 c, $13 c, $13 c, $13 c, $13 c, $0e c, $00 c, $00 c, $00 c,   \ 84 85
  $13 c, $13 c, $13 c, $0e c, $04 c, $00 c, $00 c, $00 c, $11 c, $15 c, $1f c, $1f c, $1b c, $00 c, $00 c, $00 c,   \ 86 87
  $13 c, $13 c, $0e c, $13 c, $13 c, $00 c, $00 c, $00 c, $16 c, $16 c, $1e c, $0c c, $0c c, $00 c, $00 c, $00 c,   \ 88 89
  $1f c, $0c c, $06 c, $03 c, $1f c, $00 c, $00 c, $00 c, $0c c, $04 c, $04 c, $04 c, $0c c, $00 c, $00 c, $00 c,   \ 90 91
  $01 c, $02 c, $04 c, $08 c, $10 c, $00 c, $00 c, $00 c, $06 c, $04 c, $04 c, $04 c, $06 c, $00 c, $00 c, $00 c,   \ 92 93
  $04 c, $0a c, $11 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $1e c, $00 c, $00 c, $00 c,   \ 94 95
  $02 c, $04 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $00 c, $1e c, $19 c, $19 c, $1e c, $00 c, $00 c, $00 c,   \ 96 97
  $03 c, $0f c, $13 c, $13 c, $0f c, $00 c, $00 c, $00 c, $00 c, $1e c, $07 c, $07 c, $1e c, $00 c, $00 c, $00 c,   \ 98 99
  $18 c, $1e c, $19 c, $19 c, $1e c, $00 c, $00 c, $00 c, $00 c, $0e c, $1b c, $07 c, $0e c, $00 c, $00 c, $00 c,   \ 100 101
  $1c c, $06 c, $1f c, $06 c, $06 c, $00 c, $00 c, $00 c, $00 c, $0e c, $19 c, $1f c, $18 c, $0e c, $00 c, $00 c,   \ 102 103
  $03 c, $0f c, $13 c, $13 c, $13 c, $00 c, $00 c, $00 c, $0c c, $00 c, $0c c, $0c c, $0c c, $00 c, $00 c, $00 c,   \ 104 105
  $18 c, $00 c, $18 c, $18 c, $19 c, $0e c, $00 c, $00 c, $03 c, $13 c, $0f c, $13 c, $13 c, $00 c, $00 c, $00 c,   \ 106 107
  $06 c, $06 c, $06 c, $06 c, $1c c, $00 c, $00 c, $00 c, $00 c, $0b c, $1f c, $15 c, $15 c, $00 c, $00 c, $00 c,   \ 108 109
  $00 c, $0f c, $13 c, $13 c, $13 c, $00 c, $00 c, $00 c, $00 c, $0e c, $13 c, $13 c, $0e c, $00 c, $00 c, $00 c,   \ 110 111
  $00 c, $0f c, $13 c, $13 c, $0f c, $03 c, $00 c, $00 c, $00 c, $1e c, $19 c, $19 c, $1e c, $18 c, $00 c, $00 c,   \ 112 113
  $00 c, $0f c, $13 c, $03 c, $03 c, $00 c, $00 c, $00 c, $00 c, $1e c, $07 c, $1c c, $0f c, $00 c, $00 c, $00 c,   \ 114 115
  $06 c, $1f c, $06 c, $06 c, $1c c, $00 c, $00 c, $00 c, $00 c, $13 c, $13 c, $13 c, $0e c, $00 c, $00 c, $00 c,   \ 116 117
  $00 c, $13 c, $13 c, $0e c, $04 c, $00 c, $00 c, $00 c, $00 c, $11 c, $15 c, $1f c, $1b c, $00 c, $00 c, $00 c,   \ 118 119
  $00 c, $1b c, $0e c, $0e c, $1b c, $00 c, $00 c, $00 c, $00 c, $19 c, $19 c, $1e c, $18 c, $0e c, $00 c, $00 c,   \ 120 121
  $00 c, $1f c, $0c c, $06 c, $1f c, $00 c, $00 c, $00 c, $0c c, $04 c, $06 c, $04 c, $0c c, $00 c, $00 c, $00 c,   \ 122 123
  $04 c, $04 c, $04 c, $04 c, $04 c, $00 c, $00 c, $00 c, $06 c, $04 c, $0c c, $04 c, $06 c, $00 c, $00 c, $00 c,   \ 124 125
  $00 c, $14 c, $0a c, $00 c, $00 c, $00 c, $00 c, $00 c,   \ 126
: glyph ( ch -- a ) dup 32 127 within 0= if drop 32 then 8 * r-font + ram ;   ( the font in memory, as POKE left it )
: glyph-mask ( a -- m ) 0 8 0 do over i + c@ or loop nip ;
: glyph-start ( m -- n ) 0 begin over 1 and 0= over 8 < and while 1+ swap 2/ swap repeat nip ;
: glyph-end ( m -- n ) 0 begin over while 1+ swap 2/ swap repeat nip ;
0 value pr-x   0 value pr-x0   0 value pr-y   0 value pr-max   0 value pr-c   0 value pr-fix   1 value pr-sc
: glyph-draw { a s e -- }   \ the columns s to e-1 of the glyph at a, at pr-x pr-y
  e s max s ?do
    8 0 do
      a i + c@ j rshift 1 and if
        pr-x j s - pr-sc * +  pr-y i pr-sc * +  pr-sc pr-sc pr-c RECT
      then
    loop
  loop ;
: tic-char ( ch -- )
  dup 10 = if drop  pr-x pr-max max to pr-max  pr-x0 to pr-x  pr-sc 6 * pr-y + to pr-y exit then
  glyph dup glyph-mask   ( a m )
  pr-fix if drop 0 8 else dup glyph-start swap glyph-end then   ( a s e )
  2dup swap - 0 max >r  glyph-draw  r>   ( width )
  dup pr-fix 0= and if 1+ else drop pr-fix if 6 else 4 then then
  pr-sc * pr-x + to pr-x ;
: PRINT ( a n x y color fixed scale alt -- width )
  drop 1 max to pr-sc  to pr-fix  to pr-c  to pr-y  dup to pr-x  dup to pr-x0  to pr-max
  0 ?do dup i + c@ tic-char loop drop
  pr-x pr-max max pr-x0 - ;
: TRACE ( a n color -- ) drop type cr ;

( ---- Tiles, sprites, map and flags, as the memory of TIC-80 has them ---- )
( tiles 0 to 255, sprites 256 to 511, one byte a pixel; the map has 240x136 cells )
create tic-tiles 512 64 * allot   tic-tiles 512 64 * erase
240 constant map-w   136 constant map-h
r-map ram constant tic-map   r-flags ram constant tic-flags
create tic-keys 16 allot   ( 1 for a color the sprite leaves transparent )
0 value key-on   ( a color is transparent )
0 value pm-id    ( the palette map is the identity: tiles are copied as they are )
: pmap-id? ( -- f ) -1 8 0 do r-pmap i + ram c@  i 2* dup 1+ 4 lshift or <> if drop 0 then loop ;
: set-key ( colorkey -- )
  tic-keys 16 erase  dup 0 16 within dup to key-on if tic-keys + 1 swap c! else drop then ;
create row-buf 8 allot
0 value t-t   0 value t-o
: t-pix ( px py -- c )   \ as drawTile of TIC-80: bit 1 flips x, bit 2 flips y, bit 4 swaps them
  t-o 2 and if 7 swap - then swap
  t-o 1 and if 7 swap - then swap
  t-o 4 and if swap then
  8 * + t-t 64 * + tic-tiles + c@ ;
0 value rr-s   0 value rr-e   0 value rr-c
: run-end ( -- ) rr-s begin 1+ dup 8 < if dup row-buf + c@ rr-c = else 0 then 0= until to rr-e ;
: row-runs { x y sc -- }   \ row-buf drawn by runs of one color, sc rows high
  0 to rr-s
  begin rr-s 8 < while
    row-buf rr-s + c@ to rr-c  run-end
    rr-c tic-keys + c@ 0= if
      sc 0 ?do  x rr-s sc * +  y i +  rr-e rr-s - sc *  rr-c tic-span  loop
    then
    rr-e to rr-s
  repeat ;
: tile-fast { t x y -- }   \ the usual case: size 1, straight, all inside the clip
  t 511 and 64 * tic-tiles +  y tic-w * x + tic-fb +   ( src dst )
  8 0 do
    key-on pm-id 0= or if
      8 0 do  over i + c@ dup tic-keys + c@ if drop else pal-map over i + c! then  loop
    else 2dup 8 move then
    swap 8 + swap tic-w +
  loop 2drop ;
: tic-tile { t x y sc o -- }   \ tile t at x y, sc times its size, in the orientation o
  x clip-r >=  y clip-b >= or  x sc 8 * + clip-l <= or  y sc 8 * + clip-t <= or if exit then
  sc 1 = o 0= and  x clip-l >= and  y clip-t >= and  x 8 + clip-r <= and  y 8 + clip-b <= and
  if t x y tile-fast exit then
  t 511 and to t-t  o to t-o
  8 0 do
    8 0 do  i j t-pix  row-buf i + c!  loop
    x  y i sc * +  sc row-runs
  loop ;
: tile-orient ( flip rotate -- o )
  dup 1 = if swap 1 xor swap then
  dup 2 = if swap 3 xor swap then
  dup 3 = if swap 2 xor swap then
  dup 1 = swap 3 = or if 4 or then ;
0 value s-id  0 value s-x  0 value s-y  0 value s-sc  0 value s-f  0 value s-r  0 value s-w  0 value s-h
0 value s-o   0 value s-step  0 value s-i  0 value s-j  0 value s-mx  0 value s-my
: spr-cell ( i j -- )   \ the tile of column i, row j of a sprite, as drawSprite of TIC-80
  to s-j to s-i  s-i to s-mx  s-j to s-my
  s-f 1 = s-f 3 = or if s-w 1- s-i - to s-mx then
  s-f 2 = s-f 3 = or if s-h 1- s-j - to s-my then
  s-r 2 = if s-w 1- s-mx - to s-mx  s-h 1- s-my - to s-my then
  s-r 1 = if s-f 0= s-f 3 = or if s-h 1- s-my - to s-my else s-w 1- s-mx - to s-mx then then
  s-r 3 = if s-f 0= s-f 3 = or if s-w 1- s-mx - to s-mx else s-h 1- s-my - to s-my then then
  s-id s-mx + s-my 16 * +
  s-r 1 and 0= if s-x s-i s-step * +  s-y s-j s-step * +
  else s-x s-j s-step * +  s-y s-i s-step * + then
  s-sc s-o tic-tile ;
: SPR ( id x y colorkey scale flip rotate w h -- )
  to s-h to s-w  3 and to s-r  3 and to s-f  1 max to s-sc  set-key  to s-y to s-x to s-id
  pmap-id? to pm-id
  s-id 0< if exit then
  s-f s-r tile-orient to s-o   s-sc 8 * to s-step
  s-w 0 ?do s-h 0 ?do j i spr-cell loop loop ;
: wrap ( n m -- r ) tuck mod over + swap mod ;
: map-cell ( x y -- a ) map-h wrap map-w * swap map-w wrap + tic-map + ;
: MAP { cx cy cw ch sx sy ck sc -- }   ( cells cx cy, cw x ch of them, drawn at sx sy )
  ck set-key  sc 1 max to sc  pmap-id? to pm-id
  ch 0 ?do cw 0 ?do
    cx i +  cy j +  map-cell c@
    sx i sc 8 * * +  sy j sc 8 * * +  sc 0 tic-tile
  loop loop ;
: map-in? ( x y -- f ) 0 map-h within swap 0 map-w within and ;
: MGET ( x y -- tile ) 2dup map-in? if map-cell c@ else 2drop 0 then ;
: MSET ( x y tile -- ) >r 2dup map-in? if map-cell r> swap c! else 2drop r> drop then ;
: flag-bit ( id flag -- a mask ) 1 swap 7 and lshift swap 511 and tic-flags + swap ;
: FGET ( id flag -- f ) flag-bit swap c@ and 0<> ;
: FSET ( id flag f -- ) >r flag-bit r> if over c@ or else invert over c@ and then swap c! ;

( ---- Memory: PEEK POKE MEMCPY MEMSET, by bytes, nibbles, pairs or bits ---- )
0 value snd-on   ( the sound runs: SFX, MUSIC or a POKE to the sound registers started it )
: sbyte ( b -- n ) dup 127 > if 256 - then ;
: snd-touch ( addr -- ) r-regs r-waves within if -1 to snd-on then ;
: nib-a ( n -- a or 0 )   \ the pixel of nibble n, when it is on the screen or in the tiles
  dup 32640 < if tic-fb + exit then
  dup $8000 $10000 within if $8000 - tic-tiles + exit then drop 0 ;
: nib@ ( n -- v )
  dup 0 ram-size 2* within 0= if drop 0 exit then
  dup nib-a ?dup if nip c@ 15 and exit then
  dup 2/ ram c@ swap 1 and if 4 rshift then 15 and ;
: nib! ( v n -- )
  dup 0 ram-size 2* within 0= if 2drop exit then
  dup nib-a ?dup if nip swap 15 and swap c! exit then
  dup 2/ snd-touch
  dup 2/ ram dup c@ rot 1 and if $0f and rot 15 and 4 lshift or else $f0 and rot 15 and or then
  swap c! ;
: ram-c@ ( addr -- b )
  dup 0 ram-size within 0= if drop 0 exit then
  dup 2* nib-a ?dup if nip dup c@ 15 and swap 1+ c@ 15 and 4 lshift or exit then
  ram c@ ;
: ram-c! ( b addr -- )
  dup 0 ram-size within 0= if 2drop exit then
  dup 2* nib-a ?dup if nip over 15 and over c! swap 4 rshift 15 and swap 1+ c! exit then
  dup snd-touch ram c! ;
: PEEK ( addr bits -- n )
  over 0< if 2drop 0 exit then
  dup 8 = if drop ram-c@ exit then
  dup 4 = if drop nib@ exit then
  dup 2 = if drop dup 2/ nib@ swap 1 and 2* rshift 3 and exit then
  1 = if dup 2/ 2/ nib@ swap 3 and rshift 1 and exit then
  drop 0 ;
: POKE ( addr n bits -- )
  2 pick 0< if drop 2drop exit then
  dup 8 = if drop swap ram-c! exit then
  dup 4 = if drop swap nib! exit then
  dup 2 = if drop swap dup 2/ >r  1 and 2*  3 over lshift invert r@ nib@ and
    -rot swap 3 and swap lshift or r> nib! exit then
  1 = if swap dup 2/ 2/ >r  3 and  1 over lshift invert r@ nib@ and
    -rot swap 1 and swap lshift or r> nib! exit then
  2drop ;
: PEEK1 ( addr -- n ) 1 PEEK ;   : PEEK2 ( addr -- n ) 2 PEEK ;   : PEEK4 ( addr -- n ) 4 PEEK ;
: POKE1 ( addr n -- ) 1 POKE ;   : POKE2 ( addr n -- ) 2 POKE ;   : POKE4 ( addr n -- ) 4 POKE ;
: ram-in? ( a n -- f ) over 0< over 0< or if 2drop 0 exit then + ram-size <= ;
: win? ( a n -- f )   \ the bytes a to a+n touch the screen or the tiles
  over + swap  dup $3fc0 < if 2drop -1 exit then  $8000 < swap $4000 > and ;
: snd-range ( a n -- ) over + r-regs > swap r-waves < and if -1 to snd-on then ;
: MEMCPY ( dst src size -- )
  { d s n }
  d n ram-in? s n ram-in? and 0= if exit then
  d n win? s n win? or 0= if s ram d ram n move  d n snd-range exit then
  d s > if n 0 ?do s n 1- i - + ram-c@  d n 1- i - + ram-c! loop
  else n 0 ?do s i + ram-c@  d i + ram-c! loop then ;
: MEMSET ( dst value size -- )
  { d v n }
  d n ram-in? 0= if exit then
  d n win? 0= if d ram n v fill  d n snd-range exit then
  n 0 ?do v d i + ram-c! loop ;

( ---- The palette: 16 colors of 3 bytes at $3fc0; VBANK 1 is drawn over VBANK 0 ---- )
: rgb@ ( a -- rgb ) dup c@ 16 lshift over 1+ c@ 8 lshift or swap 2 + c@ or ;
: rgb! ( rgb a -- ) over 16 rshift 255 and over c!  over 8 rshift 255 and over 1+ c!  swap 255 and swap 2 + c! ;
: pal-rgb ( i -- rgb ) 15 and 3 * r-pal + ram rgb@ ;
create vb-save 64 allot   create vb-tmp 64 allot   ( $3fc0 to $3fff of the other bank )
0 value vb-id   0 value vb1-used
: VBANK ( bank -- previous )
  vb-id swap dup 0 2 within 0= if drop exit then
  dup vb-id = if drop exit then
  to vb-id  vb-id if -1 to vb1-used then
  tic-fb fb-other to tic-fb to fb-other
  r-pal ram vb-tmp 64 move  vb-save r-pal ram 64 move  vb-tmp vb-save 64 move ;
: bank-vars ( bank -- a ) vb-id = if r-pal ram else vb-save then ;   ( its palette, map, border, offset )
: bank-fb ( bank -- a ) vb-id = if tic-fb else fb-other then ;
: pal>cells ( a -- ) 16 0 do dup i 3 * + rgb@ tic-palette i cells + ! loop drop ;
: show-at ( fb key x y -- )
  { fb key x y }  key 0< if fb tic-w tic-h tic-palette x y tic-w tic-h draw-indexed
  else fb tic-w tic-h tic-palette key x y tic-w tic-h draw-indexed-key then ;
: wrap-x ( ox -- x ) dup 0> if negate tic-w + else negate tic-w - then ;
: wrap-y ( oy -- y ) dup 0> if negate tic-h + else negate tic-h - then ;
0 value sh-ox  0 value sh-oy
: show ( fb key vars -- )   \ the screen offset of $3ff9 scrolls it round
  dup $39 + c@ sbyte to sh-ox  $3a + c@ sbyte to sh-oy
  { fb key }
  fb key sh-ox negate sh-oy negate show-at
  sh-ox if fb key sh-ox wrap-x sh-oy negate show-at then
  sh-oy if fb key sh-ox negate sh-oy wrap-y show-at then
  sh-ox sh-oy and if fb key sh-ox wrap-x sh-oy wrap-y show-at then ;
: tic-present ( -- )
  0 bank-vars pal>cells  0 bank-fb -1 0 bank-vars show
  vb1-used if 1 bank-vars pal>cells  1 bank-fb 1 bank-vars $38 + c@ 15 and 1 bank-vars show then ;
: flip ( -- ) tic-present flip ;   ( the flip of sdl2, once the screen is drawn )

( ---- FONT: text drawn with the sprites 256 to 511, one a character ---- )
0 value f-ck  0 value f-sc  0 value f-fix  0 value f-alt  0 value f-cw  0 value f-ch
0 value f-x  0 value f-x0  0 value f-y  0 value f-max  0 value f-t  0 value f-s  0 value f-e
: f-pix ( col row -- c ) 8 * + f-t 64 * + tic-tiles + c@ ;
: f-empty? ( col -- f ) -1 8 0 do over i f-pix f-ck <> if drop 0 leave then loop nip ;
: font-char ( c -- w )   \ at f-x f-y; the width, its empty columns cut unless fixed
  127 and f-alt if 128 + then 256 + to f-t
  0 to f-s  8 to f-e
  f-fix 0= if
    begin f-s 8 < if f-s f-empty? else 0 then while f-s 1+ to f-s repeat
    begin f-e f-s > if f-e 1- f-empty? else 0 then while f-e 1- to f-e repeat
  then
  f-e f-s ?do 8 0 do
    j i f-pix dup f-ck = if drop else
      f-x j f-s - f-sc * +  f-y i f-sc * +  rot >r f-sc f-sc r> RECT then
  loop loop
  f-e f-s - ;
: font-step ( c -- )
  dup 10 = if drop f-x f-max max to f-max f-x0 to f-x f-ch f-sc * f-y + to f-y exit then
  font-char dup f-fix 0= and if 1+ else drop f-cw then f-sc * f-x + to f-x ;
: FONT ( a n x y chromakey cw ch fixed scale alt -- width )
  to f-alt 1 max to f-sc to f-fix to f-ch to f-cw to f-ck to f-y dup to f-x dup to f-x0 to f-max
  0 ?do dup i + c@ font-step loop drop
  f-x f-max max f-x0 - ;

( ---- RRECT RRECTB: rounded rectangles, as drawSuperEllipseCapsule of TIC-80 ---- )
0 value rr-x  0 value rr-y  fvariable rr-rn  fvariable rr-ex
: rr-pow ( n -- r ) s>f rr-ex f@ f** ;
: rr-8 ( x0 y0 x1 y1 -- )   \ the eight points of rr-x rr-y around the corners
  { x0 y0 x1 y1 }
  x0 rr-x - y0 rr-y - e-pix  x0 rr-x - y1 rr-y + e-pix
  x1 rr-x + y0 rr-y - e-pix  x1 rr-x + y1 rr-y + e-pix
  rr-x rr-y <> if
    x0 rr-y - y0 rr-x - e-pix  x0 rr-y - y1 rr-x + e-pix
    x1 rr-y + y0 rr-x - e-pix  x1 rr-y + y1 rr-x + e-pix
  then ;
fvariable rr-eh  fvariable rr-ed  fvariable rr-ev
: rr-err ( dx dy -- r ) rr-y + rr-pow  rr-x + rr-pow f+  rr-rn f@ f- fabs ;
: rr-le ( a b -- f ) f@ f@ f< 0= ;   ( the float at b <= the one at a )
: rr-step ( -- )   \ the next point of the corner: across, down or both, whichever is nearest
  1 0 rr-err rr-eh f!  1 -1 rr-err rr-ed f!  0 -1 rr-err rr-ev f!
  rr-x rr-y 1- < if
    rr-ed rr-eh rr-le rr-ev rr-eh rr-le and if rr-x 1+ to rr-x exit then
    rr-ed rr-ev rr-le if rr-y 1- to rr-y exit then
  then
  rr-x 1+ to rr-x  rr-y 1- to rr-y ;
0 value rr-m
: rr-capsule ( x0 y0 x1 y1 radius exponent -- )
  { x0 y0 x1 y1 r ex }
  x0 x1 > y0 y1 > or if exit then
  x1 x0 - y1 y0 - min 2/ to rr-m
  r 0 <= r rr-m > or if rr-m to r then
  y1 r - y0 r + ?do x0 i e-pix  x1 i e-pix loop
  ex 0 <= if 2 to ex then  ex 8 min s>f rr-ex f!
  r rr-pow rr-rn f!  0 to rr-x  r to rr-y
  x0 r + to x0  x1 r - to x1  y0 r + to y0  y1 r - to y1
  begin rr-x rr-y <= while  x0 y0 x1 y1 rr-8  rr-step  repeat ;
: RRECT ( x y w h color radius exponent -- )
  { x y w h c r ex }
  r 0= if x y w h c RECT exit then
  sides-init -1 to tic-sides
  x y x w + y h + r ex rr-capsule  y y h + 1+ c sides-draw ;
: RRECTB ( x y w h color radius exponent -- )
  { x y w h c r ex }
  r 0= if x y w h c RECTB exit then
  sides-init 1 to tic-sides  c to tic-ink
  x y x w + y h + r ex rr-capsule
  y y c sides-draw  y h + y h + c sides-draw ;

( ---- TTRI: a triangle textured by the tiles: 0, the map: 1, or the other bank: 2 ---- )
( In 16.16 fixed point, so that it gives the same on the 32-bit cells of the web )
create tt 18 cells allot
: tt@ ( i -- n ) cells tt + @ ;
create t-x 3 cells allot  create t-y 3 cells allot  create t-u 3 cells allot  create t-v 3 cells allot
create t-z 3 cells allot  create t-w 3 cells allot  create t-dx 3 cells allot  create t-dy 3 cells allot
: t@ ( arr k -- n ) cells + @ ;
: t-swap12 ( arr -- ) dup cell+ @ over 2 cells + @ 2 pick cell+ ! swap 2 cells + ! ;
0 value t-area  0 value t-src  0 value t-ck  0 value t-depth
0 value t-a  0 value t-b  0 value t-q  0 value t-da  0 value t-db  0 value t-dq
0 value t-ay  0 value t-by  0 value t-qy  0 value t-day  0 value t-dby  0 value t-dqy
0 value t-x0  0 value t-x1  0 value t-y0  0 value t-y1
0 value t-c  0 value t-n  0 value t-w0  0 value t-w1  0 value t-w2
: edge2 ( c n px2 py2 -- e )   \ twice the edge function of vertices c n at the point px2/2 py2/2
  { c n px py }
  t-x n t@ t-x c t@ - py t-y c t@ 2* - *
  t-y n t@ t-y c t@ - px t-x c t@ 2* - * - ;
: fdiv ( a b -- q ) dup 0< if negate swap negate swap then >r dup 0< if r@ 1- - then r> / ;   ( floored )
: t-sum ( arr wts -- n ) 0 3 0 do 2 pick i t@ 2 pick i t@ 65536 */ + loop nip nip ;
: t-tex ( u v -- c )   \ the color of the texture at u v, 255 when transparent
  t-src 0= if 255 and swap 127 and  ( v u )
    over 3 rshift 16 * over 3 rshift + 64 *  rot 7 and 8 * + swap 7 and + tic-tiles + c@
  else t-src 1 = if
    swap 1920 wrap swap 1088 wrap
    over 3 rshift over 3 rshift map-w * + tic-map + c@ 64 *
    swap 7 and 8 * + swap 7 and + tic-tiles + c@
  else swap tic-w wrap swap tic-h wrap tic-w * + fb-other + c@ then then
  dup t-ck = if drop 255 else pal-map then ;
: t-pixel ( x y -- )
  t-depth if
    t-q 0 <= if 2drop exit then
    2dup tic-w * + cells zbuf + @ t-q >= if 2drop exit then
    t-a t-q fdiv t-b t-q fdiv
  else t-a 16 arshift t-b 16 arshift then
  t-tex dup 255 = if drop 2drop exit then
  t-depth if >r 2dup tic-w * + cells zbuf + t-q swap ! -1 to z-used r> then
  >r 1 r> tic-span-raw ;
: t-setup { i -- }   \ weight i at the first pixel center, and its steps in x and y
  i 1+ 3 mod to t-c  i 2 + 3 mod to t-n
  t-y t-c t@ t-y t-n t@ - 65536 t-area */  t-dx i cells + !
  t-x t-n t@ t-x t-c t@ - 65536 t-area */  t-dy i cells + !
  t-c t-n t-x0 2* 1+ t-y0 2* 1+ edge2  32768 t-area */  t-w i cells + ! ;
: t-vert { i -- }   \ the attributes of vertex i in 16.16: u v and 1, over z with depth
  t-depth if
    t-u i t@ 65536 t-z i t@ */ t-u i cells + !  t-v i t@ 65536 t-z i t@ */ t-v i cells + !
    65536 t-z i t@ / t-z i cells + !
  else t-u i t@ 65536 * t-u i cells + !  t-v i t@ 65536 * t-v i cells + !  65536 t-z i cells + ! then ;
: TTRI ( x1 y1 x2 y2 x3 y3 u1 v1 u2 v2 u3 v3 texsrc colorkey z1 z2 z3 depth -- )
  18 0 do 17 i - cells tt + ! loop
  3 0 do  i 2* tt@ t-x i cells + !  i 2* 1+ tt@ t-y i cells + !
    i 2* 6 + tt@ t-u i cells + !  i 2* 7 + tt@ t-v i cells + !  i 14 + tt@ t-z i cells + !  loop
  12 tt@ to t-src  13 tt@ to t-ck  17 tt@ 0<> to t-depth
  t-src 0 3 within 0= if exit then
  3 0 do t-z i t@ 1 < if 0 to t-depth then loop
  t-x 0 t@ t-x 1 t@ min t-x 2 t@ min clip-l max to t-x0
  t-x 0 t@ t-x 1 t@ max t-x 2 t@ max clip-r min to t-x1
  t-y 0 t@ t-y 1 t@ min t-y 2 t@ min clip-t max to t-y0
  t-y 0 t@ t-y 1 t@ max t-y 2 t@ max clip-b min to t-y1
  t-x0 t-x1 >= t-y0 t-y1 >= or if exit then
  t-x 1 t@ t-x 0 t@ - t-y 2 t@ t-y 0 t@ - *  t-y 1 t@ t-y 0 t@ - t-x 2 t@ t-x 0 t@ - * -  to t-area
  t-area 0= if exit then
  t-area 0< if t-x t-swap12 t-y t-swap12 t-u t-swap12 t-v t-swap12 t-z t-swap12  t-area negate to t-area then
  3 0 do i t-setup loop   3 0 do i t-vert loop
  t-u t-w t-sum to t-ay   t-v t-w t-sum to t-by   t-z t-w t-sum to t-qy
  t-u t-dx t-sum to t-da  t-v t-dx t-sum to t-db  t-z t-dx t-sum to t-dq
  t-u t-dy t-sum to t-day t-v t-dy t-sum to t-dby t-z t-dy t-sum to t-dqy
  t-y1 t-y0 ?do
    t-w @ to t-w0  t-w cell+ @ to t-w1  t-w 2 cells + @ to t-w2
    t-ay to t-a  t-by to t-b  t-qy to t-q
    t-x1 t-x0 ?do
      t-w0 t-w1 or t-w2 or 0< 0= if i j t-pixel then
      t-dx @ +to t-w0  t-dx cell+ @ +to t-w1  t-dx 2 cells + @ +to t-w2
      t-da +to t-a  t-db +to t-b  t-dq +to t-q
    loop
    3 0 do t-dy i cells + @ t-w i cells + +! loop
    t-day +to t-ay  t-dby +to t-by  t-dqy +to t-qy
  loop ;

( ---- Sound: SFX and MUSIC, as src/core/sound.c of TIC-80, MIT License, see NOTICE ---- )
( Each frame the sequencer fills the 4 sound registers of $ff9c, then they are played: 735
  samples at 44100 Hz, a wave of 32 steps of 4 bits, or noise, for each channel. )
create note-freqs   ( Hz of the notes, C0 first )
  16 , 17 , 18 , 19 , 21 , 22 , 23 , 24 , 26 , 28 , 29 , 31 , 33 , 35 , 37 , 39 ,
  41 , 44 , 46 , 49 , 52 , 55 , 58 , 62 , 65 , 69 , 73 , 78 , 82 , 87 , 92 , 98 ,
  104 , 110 , 117 , 123 , 131 , 139 , 147 , 156 , 165 , 175 , 185 , 196 , 208 , 220 , 233 , 247 ,
  262 , 277 , 294 , 311 , 330 , 349 , 370 , 392 , 415 , 440 , 466 , 494 , 523 , 554 , 587 , 622 ,
  659 , 698 , 740 , 784 , 831 , 880 , 932 , 988 , 1047 , 1109 , 1175 , 1245 , 1319 , 1397 , 1480 , 1568 ,
  1661 , 1760 , 1865 , 1976 , 2093 , 2217 , 2349 , 2489 , 2637 , 2794 , 2960 , 3136 , 3322 , 3520 , 3729 , 3951 ,
  4186 , 4435 , 4699 , 4978 , 5274 , 5588 , 5920 , 6272 ,
: note-hz ( n -- hz ) 0 max 103 min cells note-freqs + @ ;
create vib-data
  0 , 12785 , 25080 , 36410 , 46341 , 54491 , 60547 , 64277 , 65536 , 64277 , 60547 , 54491 ,
  46341 , 36410 , 25080 , 12785 , 0 , -12785 , -25080 , -36410 , -46341 , -54491 , -60547 ,
  -64277 , -65536 , -64277 , -60547 , -54491 , -46341 , -36410 , -25080 , -12785 ,
( Channels 0 to 3 for SFX, 4 to 7 for the music: sfx, note, duration, tick, speed, left, right )
7 cells constant chan-size
create chans 8 chan-size * allot
: chan ( i -- a ) chan-size * chans + ;
: c-note ( a -- a ) cell+ ;   : c-dur 2 cells + ;   : c-tick 3 cells + ;
: c-speed 4 cells + ;   : c-vl 5 cells + ;   : c-vr 6 cells + ;
create mpos 16 allot   ( the positions of the music channels; those of SFX are in memory, $ff8c )
: chan-pos ( i -- a ) dup 4 < if 4 * r-sfxpos + ram else 4 - 4 * mpos + then ;
: pos-reset ( i -- ) dup chan-pos 4 255 fill  -1 swap chan c-tick ! ;
: sfx-a ( id -- a ) 63 and 66 * r-sfx + ram ;   ( an effect: 30 ticks of 2 bytes, then its settings )
: s-vol ( a p -- v ) 2* + c@ 15 and ;     : s-wave ( a p -- w ) 2* + c@ 4 rshift ;
: s-chord ( a p -- n ) 2* + 1+ c@ 15 and ;   : s-pitch ( a p -- n ) 2* + 1+ c@ 4 rshift dup 7 > if 16 - then ;
: s-speed ( a -- n ) 60 + c@ 4 rshift 7 and dup 3 > if 8 - then ;
: s-oct ( a -- n ) 60 + c@ 7 and ;   : s-16x ( a -- f ) 60 + c@ 8 and ;   : s-rev ( a -- f ) 60 + c@ 128 and ;
: s-note ( a -- n ) 61 + c@ 15 and ;   : s-sl ( a -- f ) 61 + c@ 16 and ;   : s-sr ( a -- f ) 61 + c@ 32 and ;
: loop-pos ( a k pos -- p )   \ the tick of loop k (wave volume chord pitch) at pos
  >r 62 + + c@ dup 15 and swap 4 rshift r>   ( start size pos )
  over 0> if
    2 pick 2 pick + over > if nip nip else rot dup >r - swap mod r> + then
  else nip nip then 0 max 29 min ;
: sfx-pos ( speed tick -- p ) over 0> if swap 1+ * else swap 1 swap - / then ;
: reg ( i -- a ) 18 * r-regs + ram ;
: stereo! ( v nibble -- ) r-stereo 2* + nib! ;
0 value c-a  0 value s-a  0 value s-n
: snd-sfx ( ci note pitch r -- )   \ one tick of the effect of channel ci into register r
  { ci note pitch r }
  ci chan to c-a
  c-a c-dur @ 0> if -1 c-a c-dur +! then
  c-a @ 0< c-a c-dur @ 0= or if ci pos-reset exit then
  c-a @ sfx-a to s-a
  1 c-a c-tick +!  c-a c-speed @ c-a c-tick @ sfx-pos   ( pos )
  4 0 do s-a i 2 pick loop-pos ci chan-pos i + c! loop drop
  15 s-a ci chan-pos 1+ c@ s-vol -  ( volume )
  dup 0> if
    s-a ci chan-pos 2 + c@ s-chord s-a s-rev if negate then note + 0 max 103 min to s-n
    s-n note-hz  s-a ci chan-pos 3 + c@ s-pitch s-a s-16x if 16 * then +  pitch +  0 max 4095 min
    dup 255 and r reg c!   8 rshift over 4 lshift or r reg 1+ c!
    s-a ci chan-pos c@ s-wave 16 * r-waves + ram  r reg 2 + 16 move
    c-a c-vl @ s-a s-sl if drop 0 then r 2* stereo!
    c-a c-vr @ s-a s-sr if drop 0 then r 2* 1+ stereo!
  then drop ;
: set-chan ( idx note octave dur ci left right speed -- )
  { idx nt oc du ci vl vr sp }
  ci chan to c-a  vl c-a c-vl !  vr c-a c-vr !
  idx 0< 0= if sp -4 4 within if sp else idx sfx-a s-speed then c-a c-speed ! then
  nt oc 12 * + c-a c-note !  du c-a c-dur !  idx c-a !  ci pos-reset ;
: SFX ( id note octave duration channel volume speed -- )   ( note -1: the one of the effect )
  { id nt oc du chn vol sp }
  chn 0 4 within 0= id 63 > or if exit then
  id 0< 0= nt 0< and if id sfx-a dup s-note to nt s-oct to oc then
  id nt oc du chn vol 15 min vol 15 min sp set-chan  -1 to snd-on ;

( The music: 8 tracks of 16 frames, a pattern of 64 rows for each channel )
0 value m-ticks  -1 value m-tempo  -1 value m-speed  0 value m-ta  0 value m-row
0 value j-on  0 value j-frame  0 value j-beat
10 cells constant cmd-size   ( chord tick n1 n2, vibrato tick period depth, slide tick note dur, finepitch )
create cmds 4 cmd-size * allot   create delays 8 cells allot   ( the delayed row and its ticks )
: cmd ( c -- a ) cmd-size * cmds + ;
: ms ( -- a ) r-mstate ram ;   ( track frame row flags )
: m-status ( -- n ) ms 3 + c@ 2/ 3 and ;   ( 0 stop, 1 one frame, 2 play )
: m-status! ( n -- ) 3 and 2* ms 3 + c@ 6 invert and or ms 3 + c! ;
: track-a ( t -- a ) 7 and 51 * r-tracks + ram ;
: tr-tempo ( ta -- n ) m-tempo 0< if 48 + c@ sbyte 150 + else drop m-tempo then ;
: tr-speed ( ta -- n ) m-speed 0< if 50 + c@ sbyte 6 + else drop m-speed then ;
: tr-rows ( ta -- n ) 49 + c@ 64 swap - ;
: tick>row ( ta tick -- row ) over tr-speed dup if >r swap tr-tempo * 6 * r> / 900 / else nip nip then ;
: row>tick ( ta row -- tick ) over tr-tempo dup if >r swap tr-speed * 900 * r> / 6 / else nip nip then ;
: pat-id ( ta frame c -- id ) >r 3 * + dup c@ over 1+ c@ 8 lshift or swap 2 + c@ 16 lshift or r> 6 * rshift 63 and ;
: pat-row ( id row -- a ) swap 1- 192 * r-patterns + swap 3 * + ram ;
: r-note ( a -- n ) c@ 15 and ;   : r-p1 ( a -- n ) c@ 4 rshift ;   : r-p2 ( a -- n ) 1+ c@ 15 and ;
: r-cmd ( a -- n ) 1+ c@ 4 rshift 7 and ;   : r-oct ( a -- n ) 2 + c@ 5 rshift ;
: row-sfx ( a -- n ) dup 1+ c@ 7 rshift 5 lshift swap 2 + c@ 31 and or ;
: r-param ( a -- n ) dup r-p1 4 lshift swap r-p2 or ;
: m-chan ( idx note octave left right c -- ) { idx nt oc vl vr c }  idx nt oc -1 c 4 + vl vr 8 set-chan ;
: music-reset ( -- )   \ the channels quiet, the commands forgotten
  4 0 do -1 0 0 0 0 i m-chan loop  cmds 4 cmd-size * erase  delays 8 cells erase  0 to j-on ;
: music-stop ( -- ) -1 ms c!  0 m-status!  music-reset ;
: MUSIC ( track frame row loop sustain tempo speed -- )
  { tr fr rw lp su te sp }
  tr 7 > if exit then
  tr ms c!
  tr 0< if 0 m-status! music-reset exit then
  4 0 do -1 0 0 15 15 i m-chan loop
  -1 ms 2 + c!  fr 0 max ms 1+ c!
  lp 0<> 1 and su 0<> 8 and or ms 3 + c!  2 m-status!
  te to m-tempo  sp to m-speed
  rw 0< 0= if tr track-a rw row>tick else 0 then to m-ticks  -1 to snd-on ;
0 value tr-a  0 value cd
: music-row ( c -- )   \ the row of the pattern of channel c starts
  { c }
  m-ta ms 1+ c@ c pat-id ?dup 0= if exit then
  m-row pat-row to tr-a  c cmd to cd
  tr-a r-cmd 7 = if tr-a delays c 2* cells + !  tr-a r-param delays c 2* 1+ cells + !  0 to tr-a then
  delays c 2* cells + @ delays c 2* 1+ cells + @ 0= and if
    delays c 2* cells + @ to tr-a  0 delays c 2* cells + ! then
  tr-a 0= if exit then
  c 4 + chan to c-a
  tr-a r-note if 0 cd 6 cells + !  c-a c-note @ cd 7 cells + ! then
  tr-a r-note 1 = if -1 0 0 c-a c-vl @ c-a c-vr @ c m-chan then
  tr-a r-note 4 >= if tr-a row-sfx tr-a r-note 4 - tr-a r-oct c-a c-vl @ c-a c-vr @ c m-chan then
  tr-a r-cmd
  dup 1 = if tr-a r-p1 c-a c-vl !  tr-a r-p2 c-a c-vr ! then
  dup 2 = if 0 cd !  tr-a r-p1 cd cell+ !  tr-a r-p2 cd 2 cells + ! then
  dup 3 = if -1 to j-on  tr-a r-p1 to j-frame  tr-a r-p2 to j-beat then
  dup 4 = if tr-a r-param cd 8 cells + ! then
  dup 5 = if tr-a r-param 128 - cd 9 cells + ! then
  6 = if 0 cd 3 cells + !  tr-a r-p1 cd 4 cells + !  tr-a r-p2 cd 5 cells + ! then ;
0 value mn  0 value mp
: music-chan ( c -- )   \ one tick of music channel c: chord, vibrato, slide, fine pitch
  { c }
  c 4 + chan to c-a  c cmd to cd
  c-a @ 0< 0= if
    c-a c-note @ to mn  0 to mp
    cd @  cd 2 cells + @ if 3 else 2 then mod
    dup 1 = if drop cd cell+ @ else 2 = if cd 2 cells + @ else 0 then then mn + to mn
    cd 4 cells + @ cd 5 cells + @ and if
      cd 4 cells + @ 2*  cd 3 cells + @ over mod 32 rot */ cells vib-data + @
      cd 5 cells + @ * 16 arshift +to mp then
    cd 6 cells + @ cd 8 cells + @ < if
      c-a c-note @ note-hz  cd 7 cells + @ dup to mn note-hz -
      cd 6 cells + @ * cd 8 cells + @ / +to mp then
    cd 9 cells + @ +to mp
    c 4 + mn mp c snd-sfx
  then
  1 cd +!  1 cd 3 cells + +!  1 cd 6 cells + +!
  delays c 2* 1+ cells + @ if -1 delays c 2* 1+ cells + +! then ;
: music-next-frame ( -- f )   \ the next frame, false when the music stops
  m-status 2 = if
    ms 1+ c@ 1+ dup ms 1+ c!
    16 >= if ms 3 + c@ 1 and if 0 ms 1+ c! else music-stop 0 exit then
    else 0 4 0 do m-ta ms 1+ c@ i pat-id + loop
      0= if ms 3 + c@ 1 and if 0 ms 1+ c! else music-stop 0 exit then then then
  else m-status 1 = if ms 3 + c@ 1 and 0= if music-stop 0 exit then then then -1 ;
: music-tick ( -- )
  m-status 0= if exit then
  ms c@ track-a to m-ta
  m-ta m-ticks tick>row to m-row
  m-row ms 2 + c@ sbyte <> j-on and if
    j-frame ms 1+ c!  j-beat 4 * to m-row  m-ta m-row row>tick to m-ticks  0 to j-on then
  m-row m-ta tr-rows >= if
    0 to m-row  0 to m-ticks
    ms 3 + c@ 8 and 0= if music-reset  4 0 do -1 0 0 15 15 i m-chan loop then
    music-next-frame 0= if exit then
  then
  m-row ms 2 + c@ sbyte <> if m-row ms 2 + c!  4 0 do i music-row loop then
  4 0 do i music-chan loop
  1 +to m-ticks ;
: snd-start ( -- )   \ before TIC, as tic_core_sound_tick_start
  r-regs ram 72 erase  r-stereo ram 4 255 fill
  music-tick
  4 0 do i chan @ 0< 0= if i  i chan c-note @  0  i snd-sfx then loop ;

735 constant spf   ( samples a frame )
create snd-buf spf 2* allot   create snd-mix spf cells allot   create s-amps 16 cells allot
create s-ph 4 cells allot   create s-tm 4 cells allot   create s-am 4 cells allot
0 value s-c  0 value sy-r  0 value s-p  0 value s-t  0 value s-per  0 value s-noise  0 value s-fb  0 value s-amp
: noise? ( a -- f )   \ a flat wave of 0 or 15 is noise
  2 + dup c@ dup 0= over 255 = or 0= if 2drop 0 exit then
  -1 16 1 do 2 pick i + c@ 2 pick <> if drop 0 then loop nip nip ;
: freq>period ( f -- p ) ?dup if 130560 swap / 1- 10 max 4096 min else 4096 then ;
: wave-step ( -- amp )
  s-noise if
    s-p 1 and dup if 15 else 0 then  swap if s-fb else 0 then s-p 2/ xor to s-p
  else s-p 31 and dup 1+ 31 and to s-p  dup 2/ sy-r 2 + + c@ swap 1 and if 4 rshift then 15 and then
  cells s-amps + @ ;
: synth-chan ( c -- )
  to s-c  s-c reg to sy-r
  sy-r 1+ c@ 4 rshift  s-c 2* r-stereo 2* + nib@  s-c 2* 1+ r-stereo 2* + nib@ + 2/   ( vol stereo )
  2dup * 0= if 2drop 0 s-tm s-c cells + ! exit then
  16 0 do 2dup * i 2* 15 - * 2184 * 2250 / s-amps i cells + ! loop 2drop
  sy-r noise? to s-noise
  sy-r c@ sy-r 1+ c@ 15 and 8 lshift or  s-noise 0= if 2* then freq>period to s-per
  s-ph s-c cells + @ to s-p  s-tm s-c cells + @ to s-t  s-am s-c cells + @ to s-amp
  s-noise if s-p 0= if 1 to s-p then  sy-r 2 + c@ if $14 else $12000 then to s-fb then
  spf 0 do
    i 34816 spf */
    begin s-t over <= while wave-step to s-amp  s-per +to s-t repeat drop
    s-amp snd-mix i cells + +!
  loop
  s-t 34816 - s-tm s-c cells + !  s-p s-ph s-c cells + !  s-amp s-am s-c cells + ! ;
: snd-end ( -- )   \ after TIC: the registers played for a frame
  snd-on 0= if exit then
  snd-mix spf cells erase  4 0 do i synth-chan loop
  spf 0 do snd-mix i cells + @ -32768 max 32767 min  dup snd-buf i 2* + c!  8 rshift snd-buf i 2* + 1+ c! loop
  audio-queued spf 4 * > if exit then
  snd-buf spf audio-queue
  audio-queued spf < if snd-buf spf audio-queue then ;
: snd-init ( -- )
  4 0 do -1 i chan !  0 i chan c-dur !  i pos-reset loop
  -1 to m-tempo  -1 to m-speed  music-stop  0 to snd-on
  s-ph 4 cells erase  s-tm 4 cells erase  s-am 4 cells erase ;
: FFT ( start end -- n ) 2drop 0 ;    ( no sound input here: always 0 )
: FFTS ( start end -- n ) 2drop 0 ;

( ---- Buttons and keys: 0 to 31 the buttons, 8 a player; 32 + code the keys 1 to 94 ---- )
create btn-scans   82 , 81 , 80 , 79 , 29 , 27 , 4 , 22 ,   ( player 1: up down left right, Z X A S )
create key-scans   ( SDL scancodes of the TIC-80 key codes 0 to 94 )
  0 , 4 , 5 , 6 , 7 , 8 , 9 , 10 , 11 , 12 , 13 , 14 , 15 , 16 , 17 , 18 , 19 ,
  20 , 21 , 22 , 23 , 24 , 25 , 26 , 27 , 28 , 29 ,   ( A to Z )
  39 , 30 , 31 , 32 , 33 , 34 , 35 , 36 , 37 , 38 ,   ( 0 to 9 )
  45 , 46 , 47 , 48 , 49 , 51 , 52 , 53 , 54 , 55 , 56 , 44 , 43 , 40 , 42 , 76 ,
  73 , 75 , 78 , 74 , 77 , 82 , 81 , 80 , 79 , 57 , 224 , 225 , 226 , 41 ,   ( to ESC )
  58 , 59 , 60 , 61 , 62 , 63 , 64 , 65 , 66 , 67 , 68 , 69 ,   ( F1 to F12 )
  98 , 89 , 90 , 91 , 92 , 93 , 94 , 95 , 96 , 97 , 87 , 86 , 85 , 84 , 88 , 99 ,   ( keypad )
128 constant tic-n
create in-now tic-n allot   create in-was tic-n allot   create in-hold tic-n cells allot
[defined] pad-button? [if]
: pad-read ( i -- f ) 8 /mod swap pad-button? ;   ( the gamepads of SDL or of the browser, player 1 to 4 )
[else]
: pad-read ( i -- f ) drop 0 ;
[then]
: in-read ( i -- f )
  dup 8 < if dup cells btn-scans + @ scan? if drop -1 exit then then
  dup 32 < if pad-read exit then
  32 - dup 1 95 within if cells key-scans + @ scan? else drop 0 then ;
: tic-input ( -- )   \ once a frame, before TIC
  in-now in-was tic-n cmove
  tic-n 0 do
    i in-read 0<> in-now i + c!
    in-was i + c@ in-now i + c@ and if 1 in-hold i cells + +! else 0 in-hold i cells + ! then
  loop ;
: in? ( i -- f ) in-now + c@ 0<> ;
: in-was? ( i -- f ) in-was + c@ 0<> ;
: in-hold@ ( i -- n ) cells in-hold + @ ;
: prev-down? { i h p -- f }   \ as TIC-80: after hold frames, down again every period frames
  h 0< p 0< or i in-hold@ h < or if i in-was?
  else p if i in-hold@ p mod if i in-was? else 0 then else 0 then then ;
: in-p? ( i hold period -- f ) 2 pick >r prev-down? 0= r> in? and ;
: in-r? ( i -- f ) dup in-was? swap in? 0= and ;
: in-mask ( -- m ) 0 32 0 do i in? if 1 i lshift or then loop ;
: in-new-mask ( -- m ) 0 32 0 do i in? i in-was? 0= and if 1 i lshift or then loop ;
: BTN ( id -- f ) dup 0< if drop in-mask else 31 and in? then ;
: BTNP ( id hold period -- f ) rot dup 0< if drop 2drop in-new-mask else 31 and -rot in-p? then ;
: BTNR ( id -- f ) 31 and in-r? ;
: any-key ( -- f ) 0 tic-n 33 do i in? or loop ;
: any-new-key ( -- f ) 0 tic-n 33 do i in? i in-was? 0= and or loop ;
: KEYPRESSED ( code -- f ) dup 1 95 within if 32 + in? else drop any-key then ;
: KEYP ( code hold period -- f )
  rot dup 1 95 within if 32 + -rot in-p? else drop 2drop any-new-key then ;
: KEYR ( code -- f ) dup 1 95 within if 32 + in-r? else drop 0 then ;
: MOUSE ( -- x y left middle right scrollx scrolly )
  mouse-x mouse-y  255 pressed? 254 pressed? 253 pressed?  0 wheel ;
: input>ram ( -- )   \ the gamepads, the mouse and 4 keys down, at $ff80 as in TIC-80
  in-mask  4 0 do dup 255 and r-input i + ram c! 8 rshift loop drop
  mouse-x 0 max 255 min r-input 4 + ram c!  mouse-y 0 max 255 min r-input 5 + ram c!
  255 pressed? 1 and  254 pressed? 2 and or  253 pressed? 4 and or  wheel 63 and 9 lshift or
  dup r-input 6 + ram c!  8 rshift r-input 7 + ram c!
  r-input 8 + ram 4 erase
  0 95 1 do i 32 + in? if dup 4 < if i over r-input 8 + + ram c! 1+ then then loop drop ;

( ---- Time, memory, the run ---- )
0 value tic-t0   0 value tic-exit   0 value tic-reset
: TIME ( -- ms ) ticks tic-t0 - ;
: EXITGAME ( -- ) -1 to tic-exit ;
: RESET ( -- ) -1 to tic-reset ;   ( the cartridge starts again from its memory, BOOT included )
: pmem-a ( index -- a ) 255 and 4 * r-pmem + ram ;   ( 256 numbers of 32 bits )
: PMEM ( index -- n )
  pmem-a dup c@ over 1+ c@ 8 lshift or over 2 + c@ 16 lshift or swap 3 + c@ 24 lshift or
  dup $80000000 and if -1 $ffffffff xor or then ;
: PMEM! ( n index -- ) pmem-a 4 0 do over 255 and over i + c! swap 8 rshift swap loop 2drop ;
[defined] posix [if]   also posix
: TSTAMP ( -- s ) 0 >r 0 >r 0 rp@ cell - clock_gettime drop r> drop r> ;   ( CLOCK_REALTIME )
previous [then]
: tic-screen ( -- ) zoom >r 3 to zoom  tic-w tic-h screen  r> to zoom ;
[defined] scr-typed [if]   \ typed in the console window, the game keeps its own window
: tic-screen ( -- ) tic-screen 0 to scr-typed ;
[then]
[defined] with-layers [if]   \ defined? is in the layer lugforth, which a bare prompt may not show
: tic-find ( a n -- xt or 0 ) ['] evaluate with-layers ;
[else]
: tic-find ( a n -- xt or 0 ) evaluate ;
[then]

( ---- The cartridge as loaded: RESET goes back to it, SYNC copies to or from it ---- )
ram-size 512 64 * + tic-w tic-h * + constant snap-size
create snap snap-size allot   ( tic-ram, then the tiles, then the screen )
: snap-take ( -- )
  tic-ram snap ram-size move  tic-tiles snap ram-size + 512 64 * move
  tic-fb snap ram-size + 512 64 * + tic-w tic-h * move ;
: sync-part ( bit -- a-mem a-snap n )   \ the parts of SYNC: tiles sprites map sfx music palette flags screen
  dup 0 = if drop tic-tiles  snap ram-size +  256 64 * exit then
  dup 1 = if drop tic-tiles 256 64 * +  snap ram-size + 256 64 * +  256 64 * exit then
  dup 5 = if drop r-pal ram  snap r-pal +  48 exit then
  dup 7 = if drop tic-fb  snap ram-size + 512 64 * +  tic-w tic-h * exit then
  dup 2 = if drop r-map ram  snap r-map +  map-w map-h * exit then
  dup 3 = if drop r-waves ram  snap r-waves +  4480 exit then
  dup 4 = if drop r-patterns ram  snap r-patterns +  11928 exit then
  drop r-flags ram  snap r-flags +  512 ;
: SYNC ( mask bank tocart -- )   ( bank 0 only: the others are not kept )
  { m b to-cart }
  b if exit then
  m 0= if 255 to m then
  8 0 do m 1 i lshift and if i sync-part to-cart if >r swap r> then move then loop ;

( ---- The sections of a cartridge: the comments \ <TILES> ... \ </TILES> fill the memory ---- )
create tic-sweetie   ( SWEETIE-16 in bytes, as the memory has it )
  $1a c, $1c c, $2c c, $5d c, $27 c, $5d c, $b1 c, $3e c, $53 c, $ef c, $7d c, $57 c,
  $ff c, $cd c, $75 c, $a7 c, $f0 c, $70 c, $38 c, $b7 c, $64 c, $25 c, $71 c, $79 c,
  $29 c, $36 c, $6f c, $3b c, $5d c, $c9 c, $41 c, $a6 c, $f6 c, $73 c, $ef c, $f7 c,
  $f4 c, $f4 c, $f4 c, $94 c, $b0 c, $c2 c, $56 c, $6c c, $86 c, $33 c, $3c c, $57 c,
0 value sect   ( 0 none, 1 tiles, 2 sprites, 3 map, 4 flags, 5 palette, 6 waves, 7 sfx, 8 patterns, 9 tracks, 10 screen, -1 another )
: hex1 ( c -- n ) 32 or dup [char] a >= if 87 - else 48 - then 15 and ;
: hex2 ( a -- n ) dup 1+ c@ hex1 4 lshift swap c@ hex1 + ;   ( two digits, the low one first )
: same? ( a n b m -- f ) rot over <> if drop 2drop 0 exit then
  0 ?do over i + c@ over i + c@ <> if 2drop 0 unloop exit then loop 2drop -1 ;
: sect-name ( a n -- n )
  2dup s" TILES" same? if 2drop 1 exit then
  2dup s" SPRITES" same? if 2drop 2 exit then
  2dup s" MAP" same? if 2drop 3 exit then
  2dup s" FLAGS" same? if 2drop 4 exit then
  2dup s" PALETTE" same? if 2drop 5 exit then
  2dup s" WAVES" same? if 2drop 6 exit then
  2dup s" SFX" same? if 2drop 7 exit then
  2dup s" PATTERNS" same? if 2drop 8 exit then
  2dup s" TRACKS" same? if 2drop 9 exit then
  s" SCREEN" same? if 10 else -1 then ;
: sect-area ( n -- offset row rows )   \ the memory of the sections read by bytes
  dup 6 = if drop r-waves 16 16 exit then
  dup 7 = if drop r-sfx 66 64 exit then
  dup 8 = if drop r-patterns 192 60 exit then
  dup 9 = if drop r-tracks 51 8 exit then
  dup 10 = if drop 0 120 tic-h exit then
  dup 3 = if drop r-map map-w map-h exit then
  drop r-flags 256 2 ;
: sect-start ( n -- )
  dup to sect
  dup 1 = if tic-tiles 256 64 * erase then
  dup 2 = if tic-tiles 256 64 * + 256 64 * erase then
  dup 3 >= over 5 <> and if dup sect-area * 0 swap MEMSET then
  5 = if tic-sweetie r-pal ram 48 move  tic-sweetie vb-save 48 move then ;
0 value d-a   0 value d-n   0 value d-i
: nibbles ( dst max -- )   \ one hex digit a byte: the pixels of tiles
  d-n min 0 ?do d-a i + c@ hex1 over i + c! loop drop ;
: ram-bytes ( addr max -- )   \ two hex digits a byte, low one first: map, flags, sounds, screen
  d-n 2/ min 0 ?do d-a i 2* + hex2 over i + ram-c! loop drop ;
: palette-line ( a -- )   \ rrggbb 16 times, into the palette at a
  d-n 2/ 48 min 0 ?do d-a i 2* + dup c@ hex1 4 lshift swap 1+ c@ hex1 or over i + c! loop drop ;
: sect-line ( a n -- )   \ NNN:digits
  dup 4 < if 2drop exit then
  over 3 + c@ [char] : <> if 2drop exit then
  over c@ 48 - 100 *  2 pick 1+ c@ 48 - 10 * +  2 pick 2 + c@ 48 - + to d-i
  4 /string to d-n to d-a
  sect 1 = if d-i 256 < if d-i 64 * tic-tiles + 64 nibbles then exit then
  sect 2 = if d-i 256 < if d-i 256 + 64 * tic-tiles + 64 nibbles then exit then
  sect 5 = if
    d-i 0= if 1 bank-vars palette-line  0 bank-vars palette-line then   ( bank 1 takes it too, unless 001 follows )
    d-i 1 = if 1 bank-vars palette-line then exit then
  sect 3 >= if sect sect-area ( offset row rows ) d-i > if d-i over * rot + swap ram-bytes else 2drop then then ;
: trim ( a n -- a n )
  begin dup if over c@ 33 < else 0 then while 1 /string repeat
  begin dup if 2dup + 1- c@ 33 < else 0 then while 1- repeat ;
0 value el-a
: tag-len ( a n -- k ) swap to el-a  -1 swap 0 ?do el-a i + c@ [char] > = if drop i leave then loop ;
: cart-line ( a n -- )
  trim dup 0= if 2drop exit then
  over c@ [char] < = if
    1 /string  dup if over c@ [char] / = if 2drop 0 to sect exit then then
    2dup tag-len dup 0< if drop 2drop -1 to sect exit then
    nip sect-name sect-start exit
  then
  sect 0> if sect-line else 2drop then ;
: \ ( -- )   ( a comment, as ever; in a cartridge it also reads the sections )
  10 parse cart-line ; immediate

( ---- The memory as TIC-80 starts: SWEETIE-16, the palette map, the font; gfx-tic80 runs it ---- )
: pmap-reset ( a -- ) 8 0 do i 2* dup 1+ 4 lshift or over i + c! loop drop ;
: tic-init ( -- )
  tic-ram ram-size erase  fb-0 tic-w tic-h * erase  fb-1 tic-w tic-h * erase
  tic-tiles 512 64 * erase  zbuf tic-w tic-h * cells erase  0 to z-used
  fb-0 to tic-fb  fb-1 to fb-other  0 to vb-id  0 to vb1-used
  tic-sweetie r-pal ram 48 move  r-pmap ram pmap-reset
  vb-save 64 erase  tic-sweetie vb-save 48 move  vb-save 48 + pmap-reset
  tic-font r-font 32 8 * + ram 95 8 * move
  0 to sect  snd-init  CLIP0 ;
tic-init

0 value tic-xt   create pm-save 1024 allot
: tic-boot ( -- ) s" defined? BOOT" tic-find ?dup if execute then ;
: tic-restart ( -- )   \ RESET: the memory as loaded, the persistent memory kept
  0 to tic-reset  vb-id if 0 VBANK drop then  0 to vb1-used
  r-pmem ram pm-save 1024 move  snap tic-ram ram-size move  pm-save r-pmem ram 1024 move
  snap ram-size + tic-tiles 512 64 * move  snap ram-size + 512 64 * + tic-fb tic-w tic-h * move
  snd-init  CLIP0  tic-boot ;
: tic80-run ( -- )   ( BOOT once, then TIC 60 times a second, until Esc, EXITGAME or the window is closed )
  s" defined? TIC" tic-find to tic-xt
  tic-xt 0= if s" tic80-run: no word TIC" type cr exit then
  tic-screen  0 to tic-exit  0 to tic-reset  CLIP0
  in-now tic-n erase   in-hold tic-n cells erase
  vb-id if 0 VBANK drop then
  snap-take  snd-init
  ticks to tic-t0
  tic-boot
  0 begin
    events tic-input input>ram
    snd-start
    tic-xt execute
    snd-end
    flip
    tic-reset if tic-restart then
    1+ dup 1000 60 */ tic-t0 +  begin dup ticks > while 1 delay repeat drop
    tic-exit quit? or 98 in? or
  until drop
  silence  close-screen ;
| ;

[defined] with-layers [if]
: tic80-eval ( a n -- ) ['] evaluate with-layers ;
[else]
: tic80-eval ( a n -- ) evaluate ;
[then]
0 value tic80-loaded

previous forth definitions also tic80-loader
: gfx-tic80 ( -- )   ( the words of TIC-80 in the vocabulary tic80: include game.fth tic80-run )
  s" sdl2" tic80-eval
  tic80-loaded if s" also tic80 definitions tic-init" tic80-eval exit then
  -1 to tic80-loaded  tic80-source tic80-eval ;

( lugforth game.fth: a cartridge of TIC-80, which carries script: forth in its header, runs as one )
tic80-loader definitions
0 value ts-a   0 value ts-b   0 value ts-m
: tic80-at? ( i -- f ) 0 ts-m 0 ?do over i + ts-a + c@ ts-b i + c@ <> if drop -1 then loop nip 0= ;
: tic80-find ( a n b m -- i )   ( where the text a n holds b m, or -1 )
  to ts-m to ts-b swap to ts-a
  ts-m - 1+ 0 max 0 ?do i tic80-at? if i unloop exit then loop -1 ;
: tic80-has? ( a n b m -- f ) tic80-find 0< 0= ;   ( does the text a n hold b m )
: tic80-forth? ( a n -- f )   ( script: then spaces then forth )
  2dup s" script:" tic80-find dup 0< if drop 2drop 0 exit then
  7 + /string  begin dup if over c@ 33 < else 0 then while 1 /string repeat
  5 min s" forth" tic80-has? ;
[defined] r/o [if]   \ not on the web page: it has no files
: tic80-file ( a n -- a2 n2 )   ( the whole file in allocated memory, 0 0 when it cannot be read )
  r/o open-file if drop 0 0 exit then >r
  r@ file-size if 2drop r> close-file drop 0 0 exit then drop
  dup allocate if 2drop r> close-file drop 0 0 exit then
  dup rot r@ read-file if drop 0 then
  r> close-file drop ;
: tic80-cart? ( a n -- f )
  tic80-file over >r  1024 min tic80-forth?  r> ?dup if free drop then ;
: tic80-included ( a n -- )   ( its words, the file, then the game, unless the file runs it itself )
  2dup tic80-file over >r  s" tic80-run" tic80-has?  r> ?dup if free drop then  >r
  s" gfx-tic80" tic80-eval  included
  r> 0= if s" tic80-run" tic80-eval then ;
[then]
forth definitions previous

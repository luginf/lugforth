\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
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

( Tests of the TIC-80 words, lib/tic80.fs, loaded by gfx-tic80 of common/tic80.fs )
\
\ Needs libSDL2. Run with:
\   SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy lugforth lib/tic80_tests.fs

needs ../common/testing.fs

gfx-tic80
( pixel@ reads the window, 3 times as big, on POSIX; the canvas of the page is 240x136 )
[defined] web [if]
: lpix@ ( x y -- rgb ) pixel@ ;
[else]
: lpix@ ( x y -- rgb ) 3 * swap 3 * swap pixel@ ;
[then]

: test-cls-pix
  tic-screen  5 CLS
  0 0 PIX 5 =assert   239 135 PIX 5 =assert   -1 0 PIX 0 =assert
  tic-present  0 0 lpix@ $a7f070 =assert
  3 4 12 PIX!   3 4 PIX 12 =assert
  tic-present  3 4 lpix@ $f4f4f4 =assert ;

: test-rect
  0 CLS  10 10 4 3 2 RECT
  10 10 PIX 2 =assert   13 12 PIX 2 =assert   14 10 PIX 0 =assert   10 13 PIX 0 =assert
  0 CLS  20 20 5 4 3 RECTB
  20 20 PIX 3 =assert   24 23 PIX 3 =assert   22 21 PIX 0 =assert   24 21 PIX 3 =assert ;

: test-line
  0 CLS  0 0 9 3 4 LINE
  0 0 PIX 4 =assert   9 3 PIX 4 =assert   9 0 PIX 0 =assert
  0 CLS  -50 5 300 5 6 LINE   0 5 PIX 6 =assert   239 5 PIX 6 =assert ;

: test-circ
  0 CLS  50 50 3 9 CIRC
  50 47 PIX 9 =assert   50 46 PIX 0 =assert   53 50 PIX 9 =assert   54 50 PIX 0 =assert
  50 50 PIX 9 =assert
  0 CLS  50 50 3 9 CIRCB
  50 47 PIX 9 =assert   50 50 PIX 0 =assert   47 50 PIX 9 =assert
  0 CLS  60 60 5 2 10 ELLI
  55 60 PIX 10 =assert   65 60 PIX 10 =assert   60 58 PIX 10 =assert   60 57 PIX 0 =assert ;

: test-tri
  0 CLS  10 10 20 10 10 20 11 TRI
  10 10 PIX 11 =assert   12 12 PIX 11 =assert   19 19 PIX 0 =assert   10 20 PIX 11 =assert ;

: test-paint
  0 CLS  20 20 10 10 7 RECTB
  25 25 9 -1 PAINT
  25 25 PIX 9 =assert   21 21 PIX 9 =assert   20 20 PIX 7 =assert   19 19 PIX 0 =assert
  0 0 8 7 PAINT   0 0 PIX 8 =assert   239 135 PIX 8 =assert   25 25 PIX 9 =assert ;

: test-clip
  0 CLS  0 0 10 10 CLIP  3 CLS  CLIP0
  5 5 PIX 3 =assert   15 15 PIX 0 =assert   10 0 PIX 0 =assert
  4 4 5 5 CLIP  0 0 20 20 6 RECT  CLIP0
  3 3 PIX 3 =assert   4 4 PIX 6 =assert   8 8 PIX 6 =assert   9 9 PIX 3 =assert   12 12 PIX 0 =assert ;

: test-print
  0 CLS
  s" Hello" 0 0 15 0 1 0 PRINT 28 =assert
  s" Hello" 0 10 15 -1 1 0 PRINT 30 =assert
  s" Hi" 0 20 15 0 2 0 PRINT 18 =assert   ( H 5+1, i 2+1, twice )
  s" " 0 0 15 0 1 0 PRINT 0 =assert
  s" a b" 0 30 15 0 1 0 PRINT 16 =assert   ( a 5+1, space 4, b 6 )
  0 0 PIX 15 =assert   ( H: its first column is lit at the top )
  0 CLS  s" ab
c" 0 0 15 -1 1 0 PRINT 12 =assert
  1 7 PIX 15 =assert   1 6 PIX 0 =assert ;   ( c on the second line: its top row is empty )

: test-input
  tic-input  0 BTN 0 =assert   0 -1 -1 BTNP 0 =assert   1 KEYPRESSED 0 =assert
  -1 BTN 0 =assert   0 KEYPRESSED 0 =assert
  4 BTNR 0 =assert   MOUSE 2drop 2drop drop 2drop ;

: test-btnp-hold
  in-now tic-n erase  in-was tic-n erase  in-hold tic-n cells erase
  -1 in-now 4 + c!                 0 in-was 4 + c!    4 60 6 BTNP assert   ( just pressed )
  -1 in-was 4 + c!  30 in-hold 4 cells + !            4 60 6 BTNP 0 =assert
  60 in-hold 4 cells + !                              4 60 6 BTNP assert   ( repeat at 60 )
  61 in-hold 4 cells + !                              4 60 6 BTNP 0 =assert
  66 in-hold 4 cells + !                              4 60 6 BTNP assert
  4 -1 -1 BTNP 0 =assert   4 BTN 0<> assert
  0 in-now 4 + c!  4 BTNR assert ;

: test-pmem-time
  42 3 PMEM!  3 PMEM 42 =assert   259 PMEM 42 =assert
  TIME 0 >= assert
  [defined] TSTAMP [if] TSTAMP 1700000000 > assert [then] ;

( The sections of a cartridge, read by the \ of tic80 as the file is included )
: cart ( a n -- ) also tic80 evaluate previous ;   ( the order of a cartridge being included )
: cart-lines ( -- )
  s" \ <TILES>" cart
  s" \ 001:1234567800000000000000000000000000000000000000000000000000000000" cart
  s" \ 002:9000000000000000000000000000000000000000000000000000000000000000" cart
  s" \ </TILES>" cart
  s" \ <MAP>" cart   s" \ 000:1020" cart   s" \ </MAP>" cart
  s" \ <FLAGS>" cart   s" \ 000:0300" cart   s" \ </FLAGS>" cart
  s" \ <WAVES>" cart   s" \ 000:ffff" cart   s" \ </WAVES>" cart ;
: test-sections
  cart-lines
  tic-tiles 64 + c@ 1 =assert   tic-tiles 64 + 7 + c@ 8 =assert   tic-tiles 128 + c@ 9 =assert
  0 0 MGET 1 =assert   1 0 MGET 2 =assert   2 0 MGET 0 =assert   -1 0 MGET 0 =assert
  0 4 FGET -1 =assert   0 5 FGET -1 =assert   0 0 FGET 0 =assert
  s" \ <PALETTE>" cart
  s" \ 000:ff0000" cart
  s" \ </PALETTE>" cart
  0 pal-rgb $ff0000 =assert
  s" \ <PALETTE>" cart   s" \ </PALETTE>" cart   ( back to SWEETIE-16 )
  0 pal-rgb $1a1c2c =assert   sect 0 =assert ;
: test-spr
  cart-lines  9 CLS
  1 10 10 0 1 0 0 1 1 SPR
  10 10 PIX 1 =assert   17 10 PIX 8 =assert   10 11 PIX 9 =assert   ( 0 is the colorkey )
  9 CLS  1 10 10 0 1 1 0 1 1 SPR   10 10 PIX 8 =assert   17 10 PIX 1 =assert   ( flipped )
  9 CLS  1 10 10 0 1 0 1 1 1 SPR   17 10 PIX 1 =assert   17 13 PIX 4 =assert   ( 90 degrees )
  9 CLS  1 10 10 -1 2 0 0 1 1 SPR  11 11 PIX 1 =assert   12 10 PIX 2 =assert   10 12 PIX 0 =assert
  9 CLS  1 10 10 0 1 0 0 2 1 SPR   18 10 PIX 9 =assert   ( tile 2 beside tile 1 )
  9 CLS  1 10 10 0 1 1 0 2 1 SPR   10 10 PIX 9 =assert   18 10 PIX 8 =assert ;
: test-map
  cart-lines  9 CLS
  0 0 1 1 50 50 -1 1 MAP   50 50 PIX 1 =assert   51 50 PIX 2 =assert   50 51 PIX 0 =assert
  9 CLS  0 0 2 1 50 50 0 1 MAP   58 50 PIX 9 =assert   50 50 PIX 1 =assert
  3 4 7 MSET  3 4 MGET 7 =assert   999 0 7 MSET   ( out of the map: nothing )
  9 CLS  240 0 1 1 0 0 -1 1 MAP  0 0 PIX 1 =assert   ( cells wrap around )
  5 3 -1 FSET  5 3 FGET -1 =assert  5 3 0 FSET  5 3 FGET 0 =assert ;

( The memory of TIC-80: PEEK POKE MEMCPY MEMSET at its addresses )
: test-peek-poke
  0 CLS  3 0 12 PIX!   1 8 PEEK $c0 =assert   3 4 PEEK 12 =assert   ( pixel 3: high nibble of byte 1 )
  0 $ab 8 POKE   0 0 PIX $b =assert   1 0 PIX $a =assert
  5 7 4 POKE   5 0 PIX 7 =assert
  0 2 PEEK 3 =assert   1 2 PEEK 2 =assert   0 1 PEEK 1 =assert   2 1 PEEK 0 =assert
  2 1 1 POKE   0 8 PEEK $af =assert   1 0 2 POKE   0 8 PEEK $a3 =assert
  0 PEEK4 3 =assert   0 9 POKE4   0 PEEK4 9 =assert   0 0 PIX 9 =assert
  -1 8 PEEK 0 =assert   $18000 8 PEEK 0 =assert   0 3 PEEK 0 =assert
  $8000 241 + 5 8 POKE   1 1 MGET 5 =assert   ( the map )
  $4000 96 + $21 8 POKE   tic-tiles 192 + c@ 1 =assert   tic-tiles 193 + c@ 2 =assert   ( tile 3 )
  9 CLS  3 0 0 -1 1 0 0 1 1 SPR   0 0 PIX 1 =assert   1 0 PIX 2 =assert
  42 3 PMEM!   $14004 12 + 8 PEEK 42 =assert   -1 0 PMEM!  0 PMEM -1 =assert   0 0 PMEM!
  $14404 2 + 14 8 POKE   2 1 FGET -1 =assert   2 0 FGET 0 =assert   $14404 2 + 0 8 POKE ;
: test-memcpy
  0 CLS  0 $55 10 MEMSET   19 0 PIX 5 =assert   20 0 PIX 0 =assert
  120 0 10 MEMCPY   19 1 PIX 5 =assert   20 1 PIX 0 =assert   ( row 0 onto row 1 )
  $14e24 1 8 POKE  $14e25 2 8 POKE  $14e26 3 8 POKE
  $14e25 $14e24 3 MEMCPY   $14e26 8 PEEK 2 =assert   $14e27 8 PEEK 3 =assert   ( overlapping )
  $14e24 0 8 MEMSET   $14e27 8 PEEK 0 =assert
  $17fff 0 2 MEMSET   ( past the end: nothing ) ;
: test-palette-map
  $3fc0 $ff 8 POKE   0 pal-rgb $ff1c2c =assert   $3fc0 $1a 8 POKE
  $3ff0 $11 8 POKE   0 CLS   0 0 PIX 1 =assert   ( color 0 drawn as 1 )
  tic-tiles 64 + dup 64 erase 1+ 2 swap c!
  9 CLS  1 10 10 -1 1 0 0 1 1 SPR   10 10 PIX 1 =assert   11 10 PIX 2 =assert   ( pixel of 0 drawn as 1 )
  $3ff0 $10 8 POKE   0 CLS   0 0 PIX 0 =assert ;
: test-vbank
  tic-screen  0 CLS  1 VBANK 0 =assert
  0 CLS  5 5 12 PIX!   5 5 PIX 12 =assert
  0 VBANK 1 =assert   5 5 PIX 0 =assert   6 6 3 PIX!
  tic-present  5 5 lpix@ $f4f4f4 =assert   ( bank 1 over bank 0 )
  tic-present  6 6 lpix@ $ef7d57 =assert   tic-present  0 0 lpix@ $1a1c2c =assert
  1 VBANK drop 0 CLS 0 VBANK drop  0 to vb1-used ;
: test-font
  tic-tiles 256 65 + 64 * +  dup 64 erase  3 over c!  3 swap 2 + c!   ( sprite 256+65: A )
  0 CLS  s" AA" 0 0 0 8 8 0 1 0 FONT 8 =assert   ( 3 columns + 1, twice )
  0 0 PIX 3 =assert   2 0 PIX 3 =assert   4 0 PIX 3 =assert
  s" A" 0 0 0 8 8 -1 1 0 FONT 8 =assert ;
: test-ttri
  tic-tiles 64 7 fill  0 CLS
  0 0 20 0 0 20  0 0 8 0 0 8  0 -1  0 0 0 0 TTRI
  2 2 PIX 7 =assert   19 19 PIX 0 =assert   0 0 PIX 7 =assert
  0 CLS  0 0 20 0 0 20  0 0 8 0 0 8  0 7  0 0 0 0 TTRI   2 2 PIX 0 =assert   ( colorkey )
  0 CLS  0 0 20 0 0 20  0 0 8 0 0 8  0 -1  1 1 1 -1 TTRI   2 2 PIX 7 =assert   ( depth )
  tic-tiles 64 erase ;
: test-rrect
  0 CLS  10 10 20 10 6 3 2 RRECT
  20 15 PIX 6 =assert   10 10 PIX 0 =assert   20 10 PIX 6 =assert   10 15 PIX 6 =assert
  0 CLS  10 10 20 10 6 3 2 RRECTB
  20 15 PIX 0 =assert   20 10 PIX 6 =assert   10 15 PIX 6 =assert   10 10 PIX 0 =assert
  0 CLS  10 10 20 10 6 0 2 RRECT   10 10 PIX 6 =assert ;
: test-sfx
  snd-init  0 9 4 -1 0 15 0 SFX   snd-on assert   ( A4 )
  snd-start  $ff9c 8 PEEK 184 =assert   $ff9d 8 PEEK $f1 =assert   ( 440 Hz, volume 15 )
  snd-end   0 spf 0 do snd-mix i cells + @ abs max loop 0> assert
  -1 0 0 0 0 0 0 SFX   snd-start   $ff9d 8 PEEK 0 =assert
  snd-init ;
: test-music
  snd-init
  $11164 $0d 8 POKE  $11165 0 8 POKE  $11166 $80 8 POKE   ( pattern 1, row 0: A4, sfx 0 )
  $13e64 1 8 POKE   ( track 0, frame 0: pattern 1 on channel 0 )
  0 0 -1 0 0 -1 -1 MUSIC   m-status 2 =assert
  snd-start  $ff9c 8 PEEK 184 =assert   $13ffc 8 PEEK 0 =assert
  -1 0 0 0 0 0 0 MUSIC   m-status 0 =assert
  $11164 0 3 MEMSET  $13e64 0 8 POKE  snd-init ;

( lugforth game.fth: a cart is known by script: forth in its header )
: test-cart-detect
  [ also tic80-loader ]
  s" \ title: x\n\ script: forth\n" s" script: forth" tic80-has? -1 =assert
  s" : t 1 ;" s" script: forth" tic80-has? 0 =assert
  s" ab" s" abc" tic80-has? 0 =assert
  s" xx tic80-run" s" tic80-run" tic80-has? -1 =assert
  s" \ script:  forth" tic80-forth? -1 =assert   s" \ script: lua" tic80-forth? 0 =assert
  s" script:" tic80-forth? 0 =assert
  [ previous ] ;

( what a game defines after gfx-tic80 is found: lib-include keeps the order, gfx-tic80 puts tic80 back )
s" : zz-cart 1 ;" evaluate  s" zz-cart" (find) 0<> constant cart-found   ( at load time, as a game file does )
: test-cart-words-found   cart-found assert ;

run-tests
close-screen
bye

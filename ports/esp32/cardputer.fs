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

( The screen of the M5Stack Cardputer: ST7789, 240 x 135, as a text console )
\
\ Usage, at the prompt:   also cardputer  lcd-init  lcd-console
\ From then on everything typed and printed is also drawn on the screen
\ (30 columns, 16 lines of 8 x 8 pixels). Not tried on a board yet: the pins and
\ the offsets of the 240 x 135 window are the ones of the public M5CardForth and
\ of TFT_eSPI; change them with `to` before lcd-init if the picture is shifted
\ (lcd-x0, lcd-y0). The font is font8x8 by Daniel Hepper, public domain (NOTICE).
\ The words are in the vocabulary cardputer, which is not in the search order at
\ the start: `also cardputer`.

vocabulary cardputer
also cardputer definitions also SPI

35 value lcd-mosi   36 value lcd-sck   34 value lcd-dc   37 value lcd-cs
33 value lcd-rst    38 value lcd-bl
40 value lcd-x0   53 value lcd-y0   ( the corner of the picture in the memory of the controller )
240 constant lcd-w   135 constant lcd-h
30 constant lcd-cols   16 constant lcd-rows

( The bytes go through lcd-send, so that a test can put a pretend screen there )
defer lcd-send ( a n -- )
' SPI.writeBytes is lcd-send
variable lcd-dcv   ( what lcd-mode said last: 0 command, 1 data )
create lcd-b 4 allot
: lcd-mode ( f -- ) dup lcd-dcv !  lcd-dc pin ;
: lcd-cmd ( c -- ) 0 lcd-mode  lcd-b c!  lcd-b 1 lcd-send ;
: lcd-data ( c -- ) 1 lcd-mode  lcd-b c!  lcd-b 1 lcd-send ;
: lcd-data16 ( n -- ) dup 8 rshift lcd-data  255 and lcd-data ;
: lcd-rgb ( r g b -- n )   ( RGB565 from three bytes )
  3 rshift  swap 2 rshift 5 lshift or  swap 3 rshift 11 lshift or ;

variable lcd-wx0   variable lcd-wy0   variable lcd-wx1   variable lcd-wy1
: lcd-window ( x0 y0 x1 y1 -- )   ( lcd-pixels then fills it, left to right, then down )
  lcd-wy1 !  lcd-wx1 !  lcd-wy0 !  lcd-wx0 !
  42 lcd-cmd  lcd-wx0 @ lcd-x0 + lcd-data16  lcd-wx1 @ lcd-x0 + lcd-data16
  43 lcd-cmd  lcd-wy0 @ lcd-y0 + lcd-data16  lcd-wy1 @ lcd-y0 + lcd-data16
  44 lcd-cmd ;
: lcd-pixels ( a n -- ) 1 lcd-mode  lcd-send ;   ( n bytes, two per pixel, high byte first )

create lcd-line 480 allot   ( one line of 240 pixels )
variable lcd-p   variable lcd-fw   variable lcd-fh   variable lcd-fc
: lcd-px! ( color addr -- )   ( two bytes, the high one first )
  over 8 rshift over c!  1+ swap 255 and swap c! ;
: lcd-fill ( x y w h color -- )   ( a rectangle of one color )
  lcd-fc !  lcd-fh !  lcd-fw !
  lcd-line lcd-p !
  lcd-fw @ 0 ?do lcd-fc @ lcd-p @ lcd-px!  2 lcd-p +! loop
  2dup lcd-fh @ + 1-  swap lcd-fw @ + 1-  swap lcd-window
  lcd-fh @ 0 ?do lcd-line lcd-fw @ 2* lcd-pixels loop ;

( The font: 96 characters, from the space, 8 bytes each, one per line, bit 0 on the left )
hex
create lcd-font8
  00 c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c,   (   )
  18 c, 3c c, 3c c, 18 c, 18 c, 00 c, 18 c, 00 c,   ( ! )
  36 c, 36 c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c,   ( " )
  36 c, 36 c, 7f c, 36 c, 7f c, 36 c, 36 c, 00 c,   ( # )
  0c c, 3e c, 03 c, 1e c, 30 c, 1f c, 0c c, 00 c,   ( $ )
  00 c, 63 c, 33 c, 18 c, 0c c, 66 c, 63 c, 00 c,   ( % )
  1c c, 36 c, 1c c, 6e c, 3b c, 33 c, 6e c, 00 c,   ( & )
  06 c, 06 c, 03 c, 00 c, 00 c, 00 c, 00 c, 00 c,   ( ' )
  18 c, 0c c, 06 c, 06 c, 06 c, 0c c, 18 c, 00 c,   ( lparen )
  06 c, 0c c, 18 c, 18 c, 18 c, 0c c, 06 c, 00 c,   ( rparen )
  00 c, 66 c, 3c c, ff c, 3c c, 66 c, 00 c, 00 c,   ( * )
  00 c, 0c c, 0c c, 3f c, 0c c, 0c c, 00 c, 00 c,   ( + )
  00 c, 00 c, 00 c, 00 c, 00 c, 0c c, 0c c, 06 c,   ( , )
  00 c, 00 c, 00 c, 3f c, 00 c, 00 c, 00 c, 00 c,   ( - )
  00 c, 00 c, 00 c, 00 c, 00 c, 0c c, 0c c, 00 c,   ( . )
  60 c, 30 c, 18 c, 0c c, 06 c, 03 c, 01 c, 00 c,   ( / )
  3e c, 63 c, 73 c, 7b c, 6f c, 67 c, 3e c, 00 c,   ( 0 )
  0c c, 0e c, 0c c, 0c c, 0c c, 0c c, 3f c, 00 c,   ( 1 )
  1e c, 33 c, 30 c, 1c c, 06 c, 33 c, 3f c, 00 c,   ( 2 )
  1e c, 33 c, 30 c, 1c c, 30 c, 33 c, 1e c, 00 c,   ( 3 )
  38 c, 3c c, 36 c, 33 c, 7f c, 30 c, 78 c, 00 c,   ( 4 )
  3f c, 03 c, 1f c, 30 c, 30 c, 33 c, 1e c, 00 c,   ( 5 )
  1c c, 06 c, 03 c, 1f c, 33 c, 33 c, 1e c, 00 c,   ( 6 )
  3f c, 33 c, 30 c, 18 c, 0c c, 0c c, 0c c, 00 c,   ( 7 )
  1e c, 33 c, 33 c, 1e c, 33 c, 33 c, 1e c, 00 c,   ( 8 )
  1e c, 33 c, 33 c, 3e c, 30 c, 18 c, 0e c, 00 c,   ( 9 )
  00 c, 0c c, 0c c, 00 c, 00 c, 0c c, 0c c, 00 c,   ( : )
  00 c, 0c c, 0c c, 00 c, 00 c, 0c c, 0c c, 06 c,   ( ; )
  18 c, 0c c, 06 c, 03 c, 06 c, 0c c, 18 c, 00 c,   ( < )
  00 c, 00 c, 3f c, 00 c, 00 c, 3f c, 00 c, 00 c,   ( = )
  06 c, 0c c, 18 c, 30 c, 18 c, 0c c, 06 c, 00 c,   ( > )
  1e c, 33 c, 30 c, 18 c, 0c c, 00 c, 0c c, 00 c,   ( ? )
  3e c, 63 c, 7b c, 7b c, 7b c, 03 c, 1e c, 00 c,   ( @ )
  0c c, 1e c, 33 c, 33 c, 3f c, 33 c, 33 c, 00 c,   ( A )
  3f c, 66 c, 66 c, 3e c, 66 c, 66 c, 3f c, 00 c,   ( B )
  3c c, 66 c, 03 c, 03 c, 03 c, 66 c, 3c c, 00 c,   ( C )
  1f c, 36 c, 66 c, 66 c, 66 c, 36 c, 1f c, 00 c,   ( D )
  7f c, 46 c, 16 c, 1e c, 16 c, 46 c, 7f c, 00 c,   ( E )
  7f c, 46 c, 16 c, 1e c, 16 c, 06 c, 0f c, 00 c,   ( F )
  3c c, 66 c, 03 c, 03 c, 73 c, 66 c, 7c c, 00 c,   ( G )
  33 c, 33 c, 33 c, 3f c, 33 c, 33 c, 33 c, 00 c,   ( H )
  1e c, 0c c, 0c c, 0c c, 0c c, 0c c, 1e c, 00 c,   ( I )
  78 c, 30 c, 30 c, 30 c, 33 c, 33 c, 1e c, 00 c,   ( J )
  67 c, 66 c, 36 c, 1e c, 36 c, 66 c, 67 c, 00 c,   ( K )
  0f c, 06 c, 06 c, 06 c, 46 c, 66 c, 7f c, 00 c,   ( L )
  63 c, 77 c, 7f c, 7f c, 6b c, 63 c, 63 c, 00 c,   ( M )
  63 c, 67 c, 6f c, 7b c, 73 c, 63 c, 63 c, 00 c,   ( N )
  1c c, 36 c, 63 c, 63 c, 63 c, 36 c, 1c c, 00 c,   ( O )
  3f c, 66 c, 66 c, 3e c, 06 c, 06 c, 0f c, 00 c,   ( P )
  1e c, 33 c, 33 c, 33 c, 3b c, 1e c, 38 c, 00 c,   ( Q )
  3f c, 66 c, 66 c, 3e c, 36 c, 66 c, 67 c, 00 c,   ( R )
  1e c, 33 c, 07 c, 0e c, 38 c, 33 c, 1e c, 00 c,   ( S )
  3f c, 2d c, 0c c, 0c c, 0c c, 0c c, 1e c, 00 c,   ( T )
  33 c, 33 c, 33 c, 33 c, 33 c, 33 c, 3f c, 00 c,   ( U )
  33 c, 33 c, 33 c, 33 c, 33 c, 1e c, 0c c, 00 c,   ( V )
  63 c, 63 c, 63 c, 6b c, 7f c, 77 c, 63 c, 00 c,   ( W )
  63 c, 63 c, 36 c, 1c c, 1c c, 36 c, 63 c, 00 c,   ( X )
  33 c, 33 c, 33 c, 1e c, 0c c, 0c c, 1e c, 00 c,   ( Y )
  7f c, 63 c, 31 c, 18 c, 4c c, 66 c, 7f c, 00 c,   ( Z )
  1e c, 06 c, 06 c, 06 c, 06 c, 06 c, 1e c, 00 c,   ( [ )
  03 c, 06 c, 0c c, 18 c, 30 c, 60 c, 40 c, 00 c,   ( bslash )
  1e c, 18 c, 18 c, 18 c, 18 c, 18 c, 1e c, 00 c,   ( ] )
  08 c, 1c c, 36 c, 63 c, 00 c, 00 c, 00 c, 00 c,   ( ^ )
  00 c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c, ff c,   ( _ )
  0c c, 0c c, 18 c, 00 c, 00 c, 00 c, 00 c, 00 c,   ( ` )
  00 c, 00 c, 1e c, 30 c, 3e c, 33 c, 6e c, 00 c,   ( a )
  07 c, 06 c, 06 c, 3e c, 66 c, 66 c, 3b c, 00 c,   ( b )
  00 c, 00 c, 1e c, 33 c, 03 c, 33 c, 1e c, 00 c,   ( c )
  38 c, 30 c, 30 c, 3e c, 33 c, 33 c, 6e c, 00 c,   ( d )
  00 c, 00 c, 1e c, 33 c, 3f c, 03 c, 1e c, 00 c,   ( e )
  1c c, 36 c, 06 c, 0f c, 06 c, 06 c, 0f c, 00 c,   ( f )
  00 c, 00 c, 6e c, 33 c, 33 c, 3e c, 30 c, 1f c,   ( g )
  07 c, 06 c, 36 c, 6e c, 66 c, 66 c, 67 c, 00 c,   ( h )
  0c c, 00 c, 0e c, 0c c, 0c c, 0c c, 1e c, 00 c,   ( i )
  30 c, 00 c, 30 c, 30 c, 30 c, 33 c, 33 c, 1e c,   ( j )
  07 c, 06 c, 66 c, 36 c, 1e c, 36 c, 67 c, 00 c,   ( k )
  0e c, 0c c, 0c c, 0c c, 0c c, 0c c, 1e c, 00 c,   ( l )
  00 c, 00 c, 33 c, 7f c, 7f c, 6b c, 63 c, 00 c,   ( m )
  00 c, 00 c, 1f c, 33 c, 33 c, 33 c, 33 c, 00 c,   ( n )
  00 c, 00 c, 1e c, 33 c, 33 c, 33 c, 1e c, 00 c,   ( o )
  00 c, 00 c, 3b c, 66 c, 66 c, 3e c, 06 c, 0f c,   ( p )
  00 c, 00 c, 6e c, 33 c, 33 c, 3e c, 30 c, 78 c,   ( q )
  00 c, 00 c, 3b c, 6e c, 66 c, 06 c, 0f c, 00 c,   ( r )
  00 c, 00 c, 3e c, 03 c, 1e c, 30 c, 1f c, 00 c,   ( s )
  08 c, 0c c, 3e c, 0c c, 0c c, 2c c, 18 c, 00 c,   ( t )
  00 c, 00 c, 33 c, 33 c, 33 c, 33 c, 6e c, 00 c,   ( u )
  00 c, 00 c, 33 c, 33 c, 33 c, 1e c, 0c c, 00 c,   ( v )
  00 c, 00 c, 63 c, 6b c, 7f c, 7f c, 36 c, 00 c,   ( w )
  00 c, 00 c, 63 c, 36 c, 1c c, 36 c, 63 c, 00 c,   ( x )
  00 c, 00 c, 33 c, 33 c, 33 c, 3e c, 30 c, 1f c,   ( y )
  00 c, 00 c, 3f c, 19 c, 0c c, 26 c, 3f c, 00 c,   ( z )
  38 c, 0c c, 0c c, 07 c, 0c c, 0c c, 38 c, 00 c,   ( { )
  18 c, 18 c, 18 c, 00 c, 18 c, 18 c, 18 c, 00 c,   ( | )
  07 c, 0c c, 0c c, 38 c, 0c c, 0c c, 07 c, 00 c,   ( } )
  6e c, 3b c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c,   ( ~ )
  00 c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c, 00 c,   ( del )
decimal

variable lcd-fg   variable lcd-bg   65535 lcd-fg !   0 lcd-bg !
variable lcd-cache   ( 96 characters of 8 x 8 pixels, already in the two colors: 12288 bytes )
: lcd-expand-line ( bits -- )
  8 0 do dup 1 i lshift and if lcd-fg @ else lcd-bg @ then  lcd-p @ lcd-px!  2 lcd-p +! loop drop ;
: lcd-expand ( -- )
  lcd-cache @ lcd-p !
  96 0 do 8 0 do lcd-font8 j 8 * + i + c@ lcd-expand-line loop loop ;

variable lcd-cx0   variable lcd-cy0   variable lcd-ca
: lcd-put ( ch col row -- )   ( draws the character in a cell of the grid )
  8 * lcd-cy0 !  8 * lcd-cx0 !
  32 -  dup 0 96 within 0= if drop 0 then
  128 * lcd-cache @ + lcd-ca !
  lcd-cx0 @ lcd-cy0 @  lcd-cx0 @ 7 +  lcd-cy0 @ 7 +  lcd-window
  lcd-ca @ 128 lcd-pixels ;

( The text, and what is drawn of it: only the cells that differ are sent )
create lcd-text 480 allot   create lcd-shadow 480 allot
variable lcd-cx   variable lcd-cy
: lcd-flush-cell ( i -- )
  >r  r@ lcd-text + c@  r@ lcd-shadow + c@  over = if drop rdrop exit then
  dup r@ lcd-shadow + c!
  r> lcd-cols /mod  lcd-put ;
: lcd-flush ( -- ) lcd-cols lcd-rows * 0 do i lcd-flush-cell loop ;
: lcd-cls ( -- )
  0 0 lcd-w lcd-h lcd-bg @ lcd-fill
  lcd-text 480 32 fill  lcd-shadow 480 32 fill  0 lcd-cx !  0 lcd-cy ! ;
: lcd-redraw ( -- )   ( all the cells again, e.g. after new colors )
  0 0 lcd-w lcd-h lcd-bg @ lcd-fill  lcd-shadow 480 0 fill  lcd-flush ;
: lcd-colors ( fg bg -- )   ( two RGB565 colors, see lcd-rgb )
  lcd-bg !  lcd-fg !  lcd-expand  lcd-shadow 480 0 fill  lcd-redraw ;

: lcd-scroll ( -- )
  lcd-text lcd-cols + lcd-text lcd-cols lcd-rows 1- * cmove
  lcd-text lcd-cols lcd-rows 1- * + lcd-cols 32 fill  lcd-flush ;
: lcd-newline ( -- )
  0 lcd-cx !  lcd-cy @ 1+ dup lcd-rows < if lcd-cy ! else drop lcd-scroll then ;
: lcd-emit ( c -- )
  dup 10 = if drop lcd-newline exit then
  dup 13 = if drop 0 lcd-cx ! exit then
  dup 8 = if drop lcd-cx @ if -1 lcd-cx +! then exit then
  lcd-cx @ lcd-cols = if lcd-newline then
  lcd-cy @ lcd-cols * lcd-cx @ +  dup >r  lcd-text + c!  r> lcd-flush-cell
  1 lcd-cx +! ;
: lcd-type ( a n -- ) 0 ?do dup i + c@ lcd-emit loop drop ;

: lcd-backlight ( f -- ) lcd-bl pin ;
: lcd-init ( -- )   ( the SPI bus, the controller, a black screen; the backlight on )
  lcd-cache @ 0= if 12288 allocate throw lcd-cache ! then
  lcd-expand
  lcd-dc OUTPUT pinMode  lcd-cs OUTPUT pinMode  lcd-rst OUTPUT pinMode  lcd-bl OUTPUT pinMode
  LOW lcd-cs pin
  lcd-sck -1 lcd-mosi -1 SPI.begin   40000000 0 SPI.beginTransaction
  HIGH lcd-rst pin  10 ms  LOW lcd-rst pin  10 ms  HIGH lcd-rst pin  120 ms
  1 lcd-cmd  150 ms   ( software reset )
  17 lcd-cmd  120 ms   ( sleep out )
  58 lcd-cmd  85 lcd-data   ( 16 bits per pixel )
  54 lcd-cmd  96 lcd-data   ( landscape: MV and MX )
  33 lcd-cmd   ( inversion on, as the panels of this kind need )
  19 lcd-cmd   ( normal mode )
  41 lcd-cmd  20 ms   ( display on )
  lcd-cls  HIGH lcd-backlight ;

: lcd-tee ( a n -- ) 2dup default-type lcd-type ;
: lcd-console ( -- )   ( the typing and the output go to the serial line and to the screen )
  ['] lcd-tee is type ;
: lcd-console-off ( -- ) ['] default-type is type ;

previous previous forth definitions

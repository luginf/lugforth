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
20000000 value lcd-hz
: lcd-hw ( a n -- )   ( one transaction per transfer: a second lcd-init must not wait for the first )
  lcd-hz 0 SPI.beginTransaction  SPI.writeBytes  SPI.endTransaction ;
' lcd-hw is lcd-send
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
  lcd-sck -1 lcd-mosi -1 SPI.begin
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

( The keyboard of the original Cardputer: 56 keys in a matrix of 4 lines of 14 )
( Three select pins give 8 states; in each, 7 input lines read low for a key down. )
( The Cardputer Adv has another chip on I2C, not driven yet. Layout and pins as in M5Cardputer. )
8 value kbd-s0   9 value kbd-s1   11 value kbd-s2
create kbd-in-pins 13 c, 15 c, 3 c, 4 c, 5 c, 6 c, 7 c,
5 constant kbd-pullup
create kbd-raw 56 allot   create kbd-now 56 allot   create kbd-prev 56 allot
create kbd-q 16 allot   variable kbd-n   ( the bytes waiting to be read )

: kbd-select-pins ( i -- )
  dup 1 and kbd-s0 pin  dup 2/ 1 and kbd-s1 pin  2/ 2/ 1 and kbd-s2 pin ;
: kbd-read-pins ( -- bits )   ( bit j set: line j is low, a key is down )
  0  7 0 do kbd-in-pins i + c@ digitalRead 0= if 1 i lshift or then loop ;
defer kbd-select ( i -- )   ( a test puts a pretend matrix behind these two )
defer kbd-inputs ( -- bits )
' kbd-select-pins is kbd-select   ' kbd-read-pins is kbd-inputs
: kbd-init ( -- )
  kbd-s0 OUTPUT pinMode  kbd-s1 OUTPUT pinMode  kbd-s2 OUTPUT pinMode
  7 0 do kbd-in-pins i + c@ kbd-pullup pinMode loop
  kbd-raw 56 0 fill  kbd-now 56 0 fill  kbd-prev 56 0 fill  0 kbd-n ! ;

: kbd-scan ( -- )   ( kbd-now: 1 for every key down; a key is line * 14 + column )
  kbd-now 56 0 fill
  8 0 do
    i kbd-select  kbd-inputs
    7 0 do
      dup 1 i lshift and if
        j 4 < if 1 else 0 then  i 2* +   ( the column )
        3 j 3 and -  14 *  +             ( the key )
        1 swap kbd-now + c!
      then
    loop drop
  loop ;

( What every key says, 0 for the modifiers: backspace 8, tab 9, enter 13 )
create kbd-normal 56 allot   create kbd-shifted 56 allot
variable kbd-t
: t, ( a n -- ) kbd-t @ swap dup >r cmove  r> kbd-t +! ;
: t1, ( c -- ) kbd-t @ c!  1 kbd-t +! ;
: kbd-tables ( -- )
  kbd-normal kbd-t !
  s" `1234567890-=" t,  8 t1,
  9 t1,  s" qwertyuiop[]\" t,
  0 t1,  0 t1,  s" asdfghjkl;'" t,  13 t1,
  0 t1,  0 t1,  0 t1,  s" zxcvbnm,./" t,  32 t1,
  kbd-shifted kbd-t !
  s" ~!@#$%^&*()_+" t,  8 t1,
  9 t1,  s" QWERTYUIOP{}|" t,
  0 t1,  0 t1,  s" ASDFGHJKL:" t,  34 t1,  13 t1,
  0 t1,  0 t1,  0 t1,  s" ZXCVBNM<>?" t,  32 t1, ;
kbd-tables

28 constant kbd-fn   29 constant kbd-shift   42 constant kbd-ctrl
: kbd-down? ( key -- f ) kbd-now + c@ 0<> ;
: kbd-modifier? ( key -- f )   ( Fn, Shift, Ctrl, Opt, Alt )
  dup kbd-fn = over kbd-shift = or over kbd-ctrl = or over 43 = or swap 44 = or ;
( With Fn: ` is Escape, backspace is Delete, and ; , . / are the arrows, as in an ANSI )
( terminal; the codes 129 to 132 become Esc [ A to D )
: kbd-code ( key -- c )
  kbd-fn kbd-down? if
    case
      0 of 27 endof
      13 of 127 endof
      39 of 129 endof   53 of 130 endof   54 of 131 endof   52 of 132 endof
      0 swap
    endcase exit
  then
  kbd-shift kbd-down? if kbd-shifted else kbd-normal then + c@
  kbd-ctrl kbd-down? if dup 32 or 97 123 within if 31 and then then ;
: kbd-push1 ( c -- ) kbd-n @ 16 < if kbd-q kbd-n @ + c!  1 kbd-n +! else drop then ;
: kbd-push ( c -- )
  dup 0= if drop exit then
  dup 129 < if kbd-push1 exit then
  27 kbd-push1  91 kbd-push1  129 - s" ABCD" drop + c@ kbd-push1 ;
: kbd-pop ( -- c ) kbd-q c@  kbd-q 1+ kbd-q kbd-n @ 1- cmove  -1 kbd-n +! ;

( A change counts when two scans in a row agree; each new key down adds its character )
: kbd-poll ( -- )
  kbd-scan
  kbd-now 56 kbd-raw 56 compare if kbd-now kbd-raw 56 cmove exit then
  56 0 do
    i kbd-now + c@  i kbd-prev + c@ 0=  and
    if i kbd-modifier? 0= if i kbd-code kbd-push then then
  loop
  kbd-now kbd-prev 56 cmove ;
: kbd-in? ( -- n ) kbd-poll  kbd-n @ if 1 exit then  default-key? ;
: kbd-in ( -- c ) begin kbd-in? until  kbd-n @ if kbd-pop else default-key then ;
: kbd-console ( -- )   ( the keys of the Cardputer and the USB line both type )
  kbd-init  ['] kbd-in is key  ['] kbd-in? is key? ;
: kbd-console-off ( -- ) ['] default-key is key  ['] default-key? is key? ;

( The SD card, on a second SPI bus: it appears as /sd, so  include /sd/file.fs  works )
also SD
40 value sd-sck   39 value sd-miso   14 value sd-mosi   12 value sd-cs
20000000 value sd-hz
: sd-init ( -- f )   ( mounts the card: true when it worked )
  sd-sck sd-miso sd-mosi sd-cs SPI2.begin
  sd-cs SPI2 sd-hz z" /sd" 5 0 SD.beginFull  0<> ;

( The speaker, an NS4168 amplifier fed by I2S: 16 bit frames, the same on both sides )
also I2S
41 value spk-bclk   43 value spk-ws   42 value spk-dout   16000 value spk-rate
variable spk-vol   6000 spk-vol !   ( the height of the square wave, up to 32767 )
variable spk-ph   variable spk-per   ( the position in the wave, its length in frames )
create spk-buf 512 allot   ( 128 frames )
defer spk-send ( a n -- )   ( a test catches what goes to the amplifier )
: spk-write ( a n -- ) I2S.write drop ;
' spk-write is spk-send
: speaker-init ( -- ) spk-bclk spk-ws spk-dout spk-rate I2S.begin drop ;
: speaker-off ( -- ) I2S.end ;
: speaker-volume ( 0..100 -- ) 300 * 32767 min spk-vol ! ;
: spk-s! ( s addr -- )   ( 16 bits, low byte first )
  over 255 and over c!  1+ swap 8 rshift 255 and swap c! ;
: spk-frame ( -- s )
  spk-per @ 0= if 0 exit then
  spk-ph @ spk-per @ mod  spk-per @ 2/ < if spk-vol @ else spk-vol @ negate then
  1 spk-ph +! ;
: spk-frames ( n -- )   ( n frames of the wave into spk-buf )
  0 ?do spk-frame dup i 4 * spk-buf + spk-s!  i 4 * 2 + spk-buf + spk-s! loop ;
: beep ( hz ms -- )   ( a square wave; 0 hz is silence; waits as long as it plays )
  swap dup 0= if drop 0 spk-per ! else spk-rate swap / spk-per ! then
  0 spk-ph !
  spk-rate * 1000 /
  begin dup 0> while
    dup 128 min dup spk-frames  4 * spk-buf swap spk-send
    128 -
  repeat drop ;

: cardputer-start ( -- )   ( what the Cardputer build runs at power on: screen, keyboard )
  lcd-init lcd-console kbd-console
  s" Lugforth" lcd-type 10 lcd-emit ;

previous previous previous previous forth definitions

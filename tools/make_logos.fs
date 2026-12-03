#! /usr/bin/env lugforth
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

\ The icons of Lugforth, made from docs/images/lugforth_logo.png (96x96, 1 bit).
\ Run it from the top of the sources, with SDL2 and SDL2_image (no window opens):
\     SDL_VIDEODRIVER=dummy out/posix/lugforth tools/make_logos.fs
\ The logo is read with the image words (load-image, draw, then the pixels read
\ back). It is enlarged by whole numbers only (each pixel becomes 2x2), so that it
\ stays sharp; the white around the circle becomes transparent, the white inside
\ stays (the logo reads on a dark page too). Writes:
\   docs/images/lugforth_256.png    the AppImage icon: 192x192 in the middle of 256x256
\   docs/pages/logo.png             the website (favicon, pages): 192x192
\   docs/pages/logo_name.png        the website header: the name and the sign, on white
\   docs/images/eforth.ico          the Windows icon: 16, 32, 48 (reduced), 96
\   ports/android/app/res/drawable-xhdpi/ic_launcher.png     96x96
\   ports/android/app/res/drawable-xxxhdpi/ic_launcher.png   192x192
\   ports/posix/sdl2_console.fs     the bits of `info` in the console window, between
\                                   the lines `( logo: ...` and `( end of the logo )`
\   ports/web/platform.fs           the logo of `info` in the web terminal (the PNG of
\                                   96 in base 64), between `// logo: ...` and
\                                   `// end of the logo`
\ The PNG files are written by hand (CRC-32, Adler-32, "stored" zlib blocks, as in
\ examples/games/make_gfx_tiles.fs): not compressed, so the 3 colors are kept in a
\ palette of 2 bits a pixel. The older Python version is attic/tools/make_logos.py.

gfx-image
sdl2 definitions

( ---- Reading the logo ---- )
256 constant side-max
0 value w   0 value h
create pix side-max dup * 4 * allot       ( the pixels read back, ARGB )
create blacks side-max dup * allot        ( 1 for a black pixel )
create outs side-max dup * allot          ( 1 for the white around the circle )
: black? ( x y -- f ) w * + blacks + c@ 0<> ;
: out? ( x y -- f ) w * + outs + c@ 0<> ;

: logo-name ( -- a n ) s" docs/images/lugforth_logo.png" ;
: read-logo ( -- )
  side-max dup screen   $808080 color cls
  logo-name load-image
  dup image-size to h to w
  w side-max > h side-max > or abort" the logo is bigger than 256 pixels"
  dup 0 0 draw   free-image
  0 0 w h rect!  renderer rect SDL_PIXELFORMAT_ARGB8888 pix w 4 * SDL_RenderReadPixels ?sdl
  w h * 0 do  pix i 4 * + ul@ 8 rshift $ff and 128 < 1 and  blacks i + c!  loop ;

( ---- The circle, and the white outside it ---- )
\ Coordinates are doubled, so that the center of the circle is a whole number.
0 value x0   0 value x1   0 value y0   0 value y1
0 value cx2   0 value cy2   0 value lim
: bbox ( -- )   \ the black pixels farthest out
  w to x0  -1 to x1  h to y0  -1 to y1
  h 0 do w 0 do
    i j black? if  i x0 min to x0  i x1 max to x1  j y0 min to y0  j y1 max to y1  then
  loop loop
  x0 x1 + to cx2   y0 y1 + to cy2
  x1 x0 -  y1 y0 -  max 1+  3 - to lim ;   ( twice the radius, less 3: a pixel and a half inside )
: floor/ ( a b -- q ) >r s>d r> fm/mod nip ;
: round/ ( a b -- q )   \ a / b to the nearest, a half to the even one (as Python's round)
  { a b }  a b floor/ { q }  a q b * - 2* { r2 }
  r2 b > if q 1+ exit then
  r2 b = if q dup 1 and + exit then
  q ;
\ True when a black pixel of the circle lies farther out on the ray from the center:
\ the line of the circle has gaps of one pixel, through which a fill would leak inside.
0 value rx   0 value ry   0 value rdx   0 value rdy   0 value rn
: ring-out? ( x y -- f )
  to ry to rx
  rx 2* cx2 - to rdx   ry 2* cy2 - to rdy
  rdx abs rdy abs max 2 + to rn
  60 1 do
    rn 2* rx * rdx i * + rn 2* round/
    rn 2* ry * rdy i * + rn 2* round/   ( px py )
    over 0 w within over 0 h within and 0= if 2drop 0 unloop exit then
    black? if -1 unloop exit then
  loop 0 ;
: far? ( x y -- f ) cy2 swap 2* - dup * swap cx2 swap 2* - dup * + lim dup * > ;
\ The line of the circle: the black pixels near its edge (pieces of it are not joined).
: ring? ( x y -- f )
  2dup black? 0= if 2drop 0 exit then
  cy2 swap 2* - dup *  swap cx2 swap 2* - dup * +   lim 8 - dup * > ;
: mark-outside ( -- )
  bbox
  h 0 do w 0 do
    i j black? 0=  i j far? and  if i j ring-out? 0= else 0 then
    1 and  outs j w * + i + c!
  loop loop ;

( ---- Bytes, CRC-32, Adler-32 ---- )
600000 constant out-max
create outb out-max allot   0 value out-n
: b, ( byte -- ) out-n out-max >= abort" out of room" outb out-n + c!  1 +to out-n ;
: be32, ( n -- ) dup 24 rshift $ff and b,  dup 16 rshift $ff and b,  dup 8 rshift $ff and b,  $ff and b, ;
: le16, ( n -- ) dup $ff and b,  8 rshift $ff and b, ;
: le32, ( n -- ) dup le16,  16 rshift $ffff and le16, ;
: le32! ( n i -- ) outb + >r  dup r@ c!  dup 8 rshift r@ 1+ c!  dup 16 rshift r@ 2 + c!  24 rshift r> 3 + c! ;
: bytes, ( a n -- ) 0 ?do dup i + c@ b, loop drop ;
0 value crc
: crc32 ( a n -- crc )
  $ffffffff to crc
  0 ?do
    dup i + c@ crc xor to crc
    8 0 do crc 1 and if crc 1 rshift $edb88320 xor else crc 1 rshift then to crc loop
  loop drop  crc $ffffffff xor $ffffffff and ;
0 value ada   0 value adb
: adler32 ( a n -- x )
  1 to ada  0 to adb
  0 ?do  dup i + c@ ada + 65521 mod to ada   adb ada + 65521 mod to adb  loop drop
  adb 16 lshift ada or ;

( ---- PNG ---- )
\ The rows (a filter byte, then the pixels) are built in raw, then wrapped in zlib
\ "stored" blocks of at most 65535 bytes.
create raw side-max 4 * 1+ side-max * allot   0 value raw-n
: r, ( byte -- ) raw raw-n + c!  1 +to raw-n ;
0 value chunk-at
: chunk-open ( len a -- ) swap be32,  out-n to chunk-at  4 bytes, ;
: chunk-close ( -- ) outb chunk-at +  out-n chunk-at -  crc32 be32, ;
0 value st-at   0 value st-len
: stored, ( -- )   \ raw as zlib stored blocks
  $78 b, $01 b,
  0 to st-at
  begin
    raw-n st-at - 65535 min to st-len
    st-at st-len + raw-n = 1 and b,  st-len le16,  st-len invert $ffff and le16,
    raw st-at + st-len bytes,
    st-len +to st-at
    st-at raw-n =
  until
  raw raw-n adler32 be32, ;
: idat-size ( -- n ) raw-n 65534 + 65535 / 1 max 5 * raw-n + 6 + ;
: png-head ( width height depth type -- )
  $89 b, [char] P b, [char] N b, [char] G b, $0d b, $0a b, $1a b, $0a b,
  13 s" IHDR" drop chunk-open
  2swap swap be32, be32,  swap b, b,  0 b, 0 b, 0 b,
  chunk-close ;
: png-tail ( -- )
  idat-size s" IDAT" drop chunk-open  stored,  chunk-close
  0 s" IEND" drop chunk-open chunk-close ;

( ---- The pictures: 0 transparent, 1 black, 2 white ---- )
: logo-color ( x y -- c )   \ a pixel of the logo, or transparent outside it
  over 0 w within over 0 h within and 0= if 2drop 0 exit then
  2dup out? if 2drop 0 exit then
  black? if 1 else 2 then ;
\ The logo k times its size, in the middle of a square of side pixels; or a
\ rectangle of it, k times its size, on white (the name and the sign above it).
0 value k   0 value side   0 value off   0 value row-y
0 value pw   0 value ph   0 value crop-x   0 value crop-y
defer color@ ( x -- c )   \ the pixel x of the row row-y of the picture
: square-color ( x -- c ) off - k floor/  row-y off - k floor/  logo-color ;
: crop-color ( x -- c )   \ the line of the circle left out
  k / crop-x +  row-y k / crop-y +  2dup ring? if 2drop 2 exit then  black? if 1 else 2 then ;
: rows-2bit ( -- )   \ 4 pixels a byte, the first one in the high bits
  0 to raw-n
  ph 0 do
    i to row-y  0 r,
    pw 3 + 4 / 0 do
      0  4 0 do  2 lshift  j 4 * i +  dup pw < if color@ or else drop then  loop  r,
    loop
  loop ;
: png-2bit, ( -- )   \ a palette of 3 colors, the first one transparent
  pw ph 2 3 png-head
  9 s" PLTE" drop chunk-open  0 b, 0 b, 0 b,  0 b, 0 b, 0 b,  255 b, 255 b, 255 b,  chunk-close
  1 s" tRNS" drop chunk-open  0 b,  chunk-close
  rows-2bit  png-tail ;

\ The logo reduced to side pixels (w a whole number of times side), in RGBA: each
\ pixel the average of a square of f x f pixels, the white weighted by its alpha.
0 value f   0 value sa   0 value sv   0 value tx
: small-px ( x -- )   \ the pixel x of the row row-y, 4 bytes
  to tx  0 to sa  0 to sv
  f 0 do f 0 do
    tx f * i +  row-y f * j +  logo-color
    dup if 255 +to sa  2 = if 255 +to sv then else drop then
  loop loop
  sa if sv 255 * sa / else 0 then  dup r, dup r, r,
  sa f f * / r, ;
: rows-rgba ( -- )
  w side / to f
  0 to raw-n
  side 0 do  i to row-y  0 r,  side 0 do i small-px loop  loop ;
: png-rgba, ( -- ) side side 8 6 png-head  rows-rgba  png-tail ;

( ---- The files ---- )
: wrote ( a n -- ) ." wrote " type ."  (" out-n . ." bytes)" cr ;
: png-file ( k side a n -- )   \ side 0: k times the logo, with no margin
  2>r  to side to k
  side 0= if k w * to side then
  side k w * - 2/ to off
  side to pw  side to ph  ['] square-color is color@
  0 to out-n  png-2bit,
  outb out-n 2r@ dump-file  2r> wrote ;
: crop-file ( k x y width height a n -- )   \ a rectangle of the logo, k times its size
  2>r  to ph to pw to crop-y to crop-x to k
  pw k * to pw  ph k * to ph  ['] crop-color is color@
  0 to out-n  png-2bit,
  outb out-n 2r@ dump-file  2r> wrote ;

create ico-sizes 16 , 32 , 48 , 96 ,
0 value ico-at   0 value ico-e
4 constant ico-count
: ico-file ( a n -- )   \ an entry of PNG for each size: Windows Vista and later
  2>r  0 to out-n
  0 le16, 1 le16, ico-count le16,
  ico-count 16 * 0 do 0 b, loop
  ico-count 0 do
    ico-sizes i cells + @ to side
    out-n to ico-at   6 i 16 * + outb + to ico-e
    side ico-e c!  side ico-e 1+ c!  0 ico-e 2 + c!  0 ico-e 3 + c!   ( size, no palette )
    1 ico-e 4 + c!  0 ico-e 5 + c!  32 ico-e 6 + c!  0 ico-e 7 + c!   ( 1 plane, 32 bits )
    png-rgba,
    out-n ico-at -  ico-e outb - 8 + le32!   ico-at  ico-e outb - 12 + le32!
  loop
  outb out-n 2r@ dump-file  2r> wrote ;

( ---- The bits of the console window ---- )
: slurp ( a n -- a' n' )
  r/o open-file throw >r
  r@ file-size throw d>s  dup allocate throw  swap
  2dup r@ read-file throw drop
  r> close-file throw ;
: hex, ( n -- ) dup 10 < if [char] 0 + else 55 + then b, ;
: bits-rows, ( -- )   \ one line a row: hex-row and the row in hex, 1 for black
  h 0 do
    i to row-y  s" hex-row " bytes,
    w 4 / 0 do
      0  4 0 do  2*  j 4 * i +  row-y black? 1 and or  loop  hex,
    loop
    10 b,
  loop ;
\ A file is written again with new lines between the line of a first mark and a
\ second mark; xt adds these lines to outb.
create mark1 64 allot   create mark2 64 allot
: marks ( a1 n1 a2 n2 -- ) mark2 place  mark1 place ;
: section-file { na nn xt -- }
  na nn slurp { a n }
  a n mark1 count search 0= abort" no first mark in the file"
  10 pad c!  pad 1 search 0= abort" no end of line after the mark"
  1 /string  { a2 n2 }
  a2 n2 mark2 count search 0= abort" no second mark in the file"
  { a3 n3 }
  0 to out-n
  a a2 a - bytes,  xt execute  a3 n3 bytes,
  a free throw
  outb out-n na nn dump-file  na nn wrote ;
: console-bits ( -- )
  s" ( logo: tools/make_logos" s" ( end of the logo )" marks
  s" ports/posix/sdl2_console.fs" ['] bits-rows, section-file ;

( ---- The logo of the web terminal: the PNG of 96 in base 64 ---- )
create png96 20000 allot   0 value png96-n
: b64-char ( n -- c ) s" ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/" drop + c@ ;
: b64-byte ( i -- n ) dup png96-n < if png96 + c@ else drop 0 then ;
: b64, ( -- )   \ png96 in base 64, between quotes, then ;
  [char] ' b,
  png96-n 0 ?do
    i b64-byte 16 lshift  i 1+ b64-byte 8 lshift or  i 2 + b64-byte or
    4 0 do  dup 18 i 6 * - rshift 63 and b64-char swap  loop  drop   ( c1 c2 c3 c4 )
    i 2 + png96-n < 0= if drop [char] = then
    i 1+ png96-n < 0= if swap drop [char] = swap then
    >r >r >r b, r> b, r> b, r> b,
  3 +loop
  [char] ' b,  [char] ; b,  10 b, ;
: web-logo-file ( -- )
  1 0 to side to k  k w * to side  0 to off
  side to pw  side to ph  ['] square-color is color@
  0 to out-n  png-2bit,
  out-n 20000 > abort" the PNG is too big for png96"
  outb png96 out-n cmove  out-n to png96-n
  s" // logo: tools/make_logos" s" // end of the logo" marks
  s" ports/web/platform.fs" ['] b64, section-file ;

( ---- Everything ---- )
: make-logos ( -- )
  read-logo  mark-outside
  2 256 s" docs/images/lugforth_256.png" png-file
  2 0 s" docs/pages/logo.png" png-file
  2 22 13 55 40 s" docs/pages/logo_name.png" crop-file   ( the name and the sign: the site header )
  1 0 s" ports/android/app/res/drawable-xhdpi/ic_launcher.png" png-file
  2 0 s" ports/android/app/res/drawable-xxxhdpi/ic_launcher.png" png-file
  s" docs/images/eforth.ico" ico-file
  console-bits
  web-logo-file
  close-screen ;
make-logos
bye

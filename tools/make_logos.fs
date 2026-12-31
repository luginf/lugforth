#! /usr/bin/env lugforth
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

\ The icons of Lugforth, made from docs/images/lugforth_logo.png (96x96, 1 bit).
\ Run it from the top of the sources, with SDL2 and SDL2_image (no window opens):
\     SDL_VIDEODRIVER=dummy out/posix/lugforth tools/make_logos.fs
\ The logo is read with the image words (load-image, draw, then the pixels read
\ back). It is enlarged by whole numbers only (each pixel becomes 2x2), so that it
\ stays sharp; the transparent pixels of the file stay so (in a file without
\ any, the white around the circle is found and made transparent), the white
\ inside stays (the logo reads on a dark page too). Writes:
\   docs/images/lugforth_256.png    the AppImage icon: 192x192 in the middle of 256x256
\   docs/pages/logo.png             the website (favicon, pages): 192x192
\   docs/pages/logo_name.png        the website header: the name and the sign, on white
\   docs/images/eforth.ico          the Windows icon: 16, 32, 48 (reduced), 96
\   ports/android/app/res/drawable-xhdpi/ic_launcher.png     96x96
\   ports/android/app/res/drawable-xxxhdpi/ic_launcher.png   192x192
\   ports/android/app/res/drawable-xxxhdpi/ic_launcher_foreground.png and
\     ic_launcher_monochrome.png: the adaptive icon (drawable-anydpi-v26), the logo
\     3 times in 432x432, on white; the monochrome one has the black pixels only
\   ports/posix/sdl2_console.fs     the bits of `info` in the console window, between
\                                   the lines `( logo: ...` and `( end of the logo )`
\   examples/utils/ui_desktop.fs    the logo of the bar (56x40, the same as logo_name.png),
\                                   between `( logo: ...` and `( end of the logo )`
\   examples/menu_gfx.fs            the same rows, for the menu of the examples
\   ports/web/platform.fs           the logo of `info` in the web terminal (the PNG of
\                                   96 in base 64), between `// logo: ...` and
\                                   `// end of the logo`
\   ports/haiku/lugforth.hvif       the Haiku icon, in vectors: the outlines of the
\                                   pixels (the drawing of the old logo, in Python with
\                                   fontTools, is attic/tools/haiku_icon.py)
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
\ The logo is drawn on black then on white: a pixel that follows the background is
\ transparent in the file (the white around the circle, when the file says so).
create trans side-max dup * allot         ( 1 for a transparent pixel of the file )
0 value any-trans
: green@ ( i -- g ) pix swap 4 * + ul@ 8 rshift $ff and ;
: read-on ( img color -- )   \ the logo drawn on that color, read back into pix
  color cls  0 0 draw
  0 0 w h rect!  renderer rect SDL_PIXELFORMAT_ARGB8888 pix w 4 * SDL_RenderReadPixels ?sdl ;
: read-logo ( -- )
  side-max dup screen
  logo-name load-image
  dup image-size to h to w
  w side-max > h side-max > or abort" the logo is bigger than 256 pixels"
  dup $000000 read-on
  w h * 0 do  i green@ 128 < 1 and  trans i + c!  loop
  dup $ffffff read-on   free-image
  0 to any-trans
  w h * 0 do
    i green@ 128 < 1 and  blacks i + c!
    trans i + c@  i green@ 128 >= and 1 and  dup trans i + c!  if -1 to any-trans then
  loop ;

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
  any-trans if  trans outs w h * cmove  exit then   ( the file says it )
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
0 value mono   \ -1: the black pixels only, the white made transparent too
: square-color ( x -- c )
  off - k floor/  row-y off - k floor/  logo-color
  mono if dup 2 = if drop 0 then then ;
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
: mono-file ( k side a n -- ) -1 to mono  png-file  0 to mono ;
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
: rows-of, ( xt -- )   \ one line a row: hex-row and the row in hex, 1 where xt ( x y -- f ) is true
  h 0 do
    i to row-y  s" hex-row " bytes,
    w 4 / 0 do
      0  4 0 do  2*  j 4 * i +  row-y  3 pick execute 1 and or  loop  hex,
    loop
    10 b,
  loop drop ;
: bits-rows, ( -- )   \ the black pixels, then the transparent ones, around the circle
  ['] black? rows-of,
  s" create logo-outs" bytes, 10 b,
  ['] out? rows-of, ;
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
\ what the circle leaves in the corners of the crop is left out, as in logo_name.png
: stray? ( x y -- f )   over 47 >= over 9 < and >r  2 < swap 5 < and  r> or ;
: crop-black? ( x y -- f )   \ the logo of the site header: 56 by 40 from 22, 13
  2dup stray? if 2drop 0 exit then
  13 + swap 22 + swap  over w < if black? else 2drop 0 then ;
: crop-rows, ( -- )   \ one line a row: hex-row and the row in hex, 1 for black
  40 0 do
    i to row-y  s" hex-row " bytes,
    14 0 do
      0  4 0 do  2*  j 4 * i +  row-y  crop-black? 1 and or  loop  hex,
    loop
    10 b,
  loop ;
: desktop-bits ( -- )
  s" ( logo: tools/make_logos" s" ( end of the logo )" marks
  s" examples/utils/ui_desktop.fs" ['] crop-rows, section-file ;
: launcher-bits ( -- )
  s" ( logo: tools/make_logos" s" ( end of the logo )" marks
  s" examples/menu_gfx.fs" ['] crop-rows, section-file ;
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
( ---- The Haiku icon: the logo in vectors, HVIF ---- )
\ Haiku draws its icons from paths: each black part of the logo becomes the
\ outline of its pixels (holes included), over a white one, the inside of the
\ circle. The edges between a pixel of the mask and one outside it go one way
\ round (the mask on their right); each corner keeps the edges leaving it in 4
\ bits: 1 right, 2 down, 4 left, 8 up.
defer in-mask? ( x y -- f )
: black-mask? ( x y -- f ) black? ;
: disc-mask? ( x y -- f ) out? 0= ;
: mask? ( x y -- f ) over 0 w within over 0 h within and if in-mask? else 2drop 0 then ;
side-max 1+ constant gw
create edges gw dup * allot
: edge@ ( x y -- bits ) gw * + edges + c@ ;
: edge+ ( bit x y -- ) gw * + edges + dup c@ rot or swap c! ;
: edge- ( d x y -- ) gw * + edges + dup c@ rot 1 swap lshift invert and swap c! ;
: make-edges ( -- )
  edges gw dup * erase
  h 0 do w 0 do  i j mask? if
    i j 1- mask? 0= if 1 i j edge+ then
    i 1+ j mask? 0= if 2 i 1+ j edge+ then
    i j 1+ mask? 0= if 4 i 1+ j 1+ edge+ then
    i 1- j mask? 0= if 8 i j 1+ edge+ then
  then loop loop ;
: dx ( d -- n ) dup 0 = if drop 1 exit then 2 = if -1 else 0 then ;
: dy ( d -- n ) dup 1 = if drop 1 exit then 3 = if -1 else 0 then ;

\ The outlines: their corners in pts, the number of corners of each in polys.
16000 constant pts-max
create pts pts-max 2* cells allot   0 value pts-n
create polys 256 cells allot   0 value polys-n
: pt, ( x y -- )
  pts-n pts-max >= abort" too many points for the Haiku icon"
  pts pts-n 2* cells + tuck cell+ ! !  1 +to pts-n ;
: pt@ ( i -- x y ) pts swap 2* cells + dup @ swap cell+ @ ;
0 value tx   0 value ty   0 value td   0 value sx   0 value sy   0 value d0   0 value t0
: try-dir ( bits d -- bits d f ) 2dup 1 swap lshift and 0<> ;
: first-dir ( bits -- d ) 0 begin try-dir 0= while 1+ repeat nip ;
: next-dir ( -- d )   \ the way on from tx ty: right first (two pixels touching by a corner stay apart)
  tx ty edge@
  td 1+ 3 and try-dir if nip exit then drop
  td try-dir if nip exit then drop
  td 3 + 3 and try-dir if nip exit then drop
  true abort" an outline of the Haiku icon does not close" ;
: trace ( x y -- )   \ one outline from the corner x y, its corners into pts
  2dup to sy to sx  to ty to tx
  tx ty edge@ first-dir dup to td to d0
  pts-n to t0
  begin
    td tx ty edge-
    td dx +to tx  td dy +to ty
    tx sx = ty sy = and 0=
  while
    next-dir dup td <> if tx ty pt, then to td
  repeat
  td d0 <> if sx sy pt, then   ( the start, when it is a corner )
  pts-n t0 -  dup 255 > abort" an outline of the Haiku icon has too many corners"
  polys-n 255 >= abort" too many outlines for the Haiku icon"
  polys polys-n cells + !  1 +to polys-n ;
: trace-layer ( xt -- ) is in-mask?  make-edges
  h 1+ 0 do w 1+ 0 do  begin i j edge@ while i j trace repeat  loop loop ;

\ Haiku's icons are 64 units wide: a pixel of the logo is 2/3 of a unit, written in
\ 2 bytes as (v + 128) * 102 with the high bit set, so 68 x + 13056.
: coord, ( x -- ) 68 * 13056 + dup 8 rshift $80 or b, $ff and b, ;
0 value white-n
: hvif-name ( -- a n ) s" ports/haiku/lugforth.hvif" ;
: hvif-file ( -- )
  0 to pts-n  0 to polys-n
  ['] disc-mask? trace-layer  polys-n to white-n
  ['] black-mask? trace-layer
  0 to out-n
  [char] n b, [char] c b, [char] i b, [char] f b,
  2 b,  3 b, $ff b, $ff b, $ff b,  3 b, 0 b, 0 b, 0 b,   ( styles: white, black )
  polys-n b,                                          ( paths: closed, no curves )
  0 polys-n 0 ?do
    $0a b,  polys i cells + @ dup b,
    0 ?do  dup pt@ swap coord, coord,  1+  loop
  loop drop
  2 b,                                                ( shapes: a style and its paths )
  10 b, 0 b, white-n b,  white-n 0 ?do i b, loop  0 b,
  10 b, 1 b, polys-n white-n - b,  polys-n white-n ?do i b, loop  0 b,
  outb out-n hvif-name dump-file  hvif-name wrote ;

: make-logos ( -- )
  read-logo  mark-outside
  2 256 s" docs/images/lugforth_256.png" png-file
  2 0 s" docs/pages/logo.png" png-file
  2 22 13 55 40 s" docs/pages/logo_name.png" crop-file   ( the name and the sign: the site header )
  1 0 s" ports/android/app/res/drawable-xhdpi/ic_launcher.png" png-file
  2 0 s" ports/android/app/res/drawable-xxxhdpi/ic_launcher.png" png-file
  ( the adaptive icon of Android 8 and later: 108 dp, 432 pixels at xxxhdpi, the )
  ( launcher shows the middle 72 dp in its own shape: the logo 3 times, 288 pixels )
  3 432 s" ports/android/app/res/drawable-xxxhdpi/ic_launcher_foreground.png" png-file
  3 432 s" ports/android/app/res/drawable-xxxhdpi/ic_launcher_monochrome.png" mono-file
  s" docs/images/eforth.ico" ico-file
  console-bits
  desktop-bits  launcher-bits
  web-logo-file
  hvif-file
  close-screen ;
make-logos
bye

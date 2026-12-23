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

( Tests of the settings of the console window: lugforth.ini, colors )
\
\ Needs libSDL2, so this is not part of the default build. Run with:
\   SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy lugforth ports/posix/sdl2_console_tests.fs

needs ../../common/testing.fs

gui-load
sdl2 definitions

: test-ini-line
  s" size=17" ini-line   ini-size 17 =assert
  s" fg=ff8800" ini-line   fg-col $ff8800 =assert
  s" bg=00102A" ini-line   bg-col $00102a =assert
  s" font=/a/b.ttf" ini-line   fpath z>s s" /a/b.ttf" compare 0 =assert
  s" # fg=123456" ini-line   fg-col $ff8800 =assert
  s" nothing" ini-line   fg-col $ff8800 =assert ;

: test-accents
  80 to con-cols  0 to cx  0 to cy  0 to u-need
  s" aé€’z中😀" con-type
  0 0 grid sl@ 97 =assert   1 0 grid sl@ 233 =assert   2 0 grid sl@ $20ac =assert
  3 0 grid sl@ $2019 =assert   4 0 grid sl@ 122 =assert   5 0 grid sl@ $4e2d =assert
  6 0 grid sl@ $1f600 =assert   cx 7 =assert
  s" ÿ" con-type   7 0 grid sl@ 255 =assert
  233 bm-base 101 32 - =assert   $20ac bm-base 69 32 - =assert   $4e2d bm-base 63 32 - =assert   97 bm-base 65 =assert
  0 to sl  1 0 grid sl@ sel-cell  2 0 grid sl@ sel-cell  5 0 grid sl@ sel-cell  6 0 grid sl@ sel-cell
  sl 12 =assert   selbuf c@ $c3 =assert   selbuf 1+ c@ $a9 =assert   selbuf 2 + c@ $e2 =assert
  selbuf 5 + c@ $e4 =assert   selbuf 8 + c@ $f0 =assert   selbuf 11 + c@ $80 =assert
  con-clear ;

: test-hex6
  $ff hex6 s" 0000FF" compare 0 =assert
  $d2d2d2 hex6 s" D2D2D2" compare 0 =assert ;

: test-ini-parse
  s" size=9" ibuf swap cmove   s" size=9" nip to ibn
  ini-parse   ini-size 9 =assert
  s" size=11
fg=ffffff
" ibuf swap cmove   18 to ibn  ini-parse   ini-size 11 =assert   fg-col $ffffff =assert ;

: test-theme
  1 theme-set   fg-col $202020 =assert   bg-col $f4f4f0 =assert
  0 theme-set   fg-col $d2d2d2 =assert   bg-col 0 =assert
  1 pick-open   pick-on 1 =assert
  0 pick-open ;

: test-picker-colors
  255 255 255 rgb>hsv  255 =assert  0 =assert  drop
  255 0 0 rgb>hsv  255 =assert  255 =assert  0 =assert
  0 255 0 rgb>hsv  255 =assert  255 =assert  120 =assert
  0 0 255 rgb>hsv  255 =assert  255 =assert  240 =assert
  0 255 255 hsv>rgb  0 =assert  0 =assert  255 =assert
  120 255 255 hsv>rgb  0 =assert  255 =assert  0 =assert
  240 255 255 hsv>rgb  255 =assert  0 =assert  0 =assert
  $10 $20 $30 rgb-pack $102030 =assert ;

: test-fullscreen-key
  s" F11" fs-set   fs-sym $40000044 =assert   fs-mod 0 =assert
  s" Ctrl+Shift+x" fs-set   fs-sym [char] x =assert   fs-mod 6 =assert
  s" alt+enter" fs-set   fs-sym 13 =assert   fs-mod 1 =assert
  $100 to kmod   13 fs-key? assert   0 to kmod   13 fs-key? 0 =assert ;

: test-rgb-split   $336699 rgb-split $99 =assert $66 =assert $33 =assert ;

forth definitions
sdl2
z" SDL_SetWindowSize" 3 sdl SDL_SetWindowSize ( a n n -- n )
: gfx-resized ( w h -- )   window-handle -rot SDL_SetWindowSize drop  con-pump relayout ;
: test-graphic-resize
  con-open  graphic-on
  1030 650 gfx-resized
  ow 1030 =assert   oh 650 =assert                 ( the window, not the 640x480 drawing )
  gfx-show  rect 8 + sl@ 640 =assert   rect 12 + sl@ 480 =assert
  1400 1000 gfx-resized  gfx-show  rect 8 + sl@ 1280 =assert
  3 graphic-zoom  gfx-show  rect 8 + sl@ 1920 =assert
  0 graphic-zoom  400 300 gfx-resized  gfx-show   ( smaller than the drawing: shrunk )
  rect 8 + sl@ 640 < assert   rect 8 + sl@ 0> assert
  gfx-release  renderer SDL_GetRenderTarget 0 =assert
  gfx-take  renderer SDL_GetRenderTarget gfx-tex =assert
  gfx-off ;

\ The logo of info: the bits, the texture drawn from them, the lines it takes in the text
: logo-drawn ( tex -- )   \ at 0 0, its size
  0 0 96 96 rect!  renderer swap 0 rect SDL_RenderCopy drop ;
: test-logo-bitmap
  39 5 logo-bit? assert   0 0 logo-bit? 0= assert   39 4 logo-bit? 0= assert
  0 0 logo-out? assert   39 4 logo-out? assert   48 10 logo-out? 0= assert
  con-open  $203040 color cls
  logo-bitmap  dup 0<> assert  dup logo-drawn
  39 5 pixel@ 0 =assert   48 10 pixel@ $ffffff =assert
  0 0 pixel@ $203040 =assert   ( transparent around the circle )
  SDL_DestroyTexture drop ;
: test-logo-place
  con-open  con-clear  ['] con-type is type
  pic-place  pic-on assert  pic-row 0 =assert  cy pic-rows =assert
  pic-rows con-ch * pic-scale 96 * >= assert
  con-scroll  pic-row -1 =assert
  con-clear  pic-on 0= assert
  ['] default-type is type ;

: test-console-colors
  fg-col bg-col { f b }
  7 4 console-colors   fg-col $ffffff =assert   bg-col $0000ff =assert
  -1 $112233 console-colors   fg-col $ffffff =assert   bg-col $112233 =assert
  2 -1 console-colors   fg-col $00c000 =assert   bg-col $112233 =assert
  con-open  con-clear  con-draw0  0 0 pixel@ $112233 =assert
  f b console-colors ;
: test-graphic-paper
  con-open  graphic-on
  2 graphic-paper  cls  5 5 pixel@ $00c000 =assert
  $123456 graphic-paper  cls  5 5 pixel@ $123456 =assert
  -1 graphic-paper  gpaper -1 =assert
  gfx-off ;

\ The built-in font, Spleen: every letter has its glyph, a size takes the base that fills it
: test-spleen-index
  32 sp-index 0 =assert   [char] A sp-index 33 =assert   126 sp-index 94 =assert
  160 sp-index 95 =assert   233 sp-index 168 =assert   255 sp-index 190 =assert
  $20ac sp-index 191 =assert   $2260 sp-index 210 =assert
  $4e2d sp-index [char] ? 32 - =assert   127 sp-index [char] ? 32 - =assert ;
: test-spleen-fit
  2 sp-fit 1 =assert 0 =assert   3 sp-fit 1 =assert 1 =assert   4 sp-fit 1 =assert 2 =assert
  6 sp-fit 2 =assert 1 =assert   8 sp-fit 2 =assert 2 =assert   10 sp-fit 3 =assert 1 =assert
  5 bm-w 16 =assert   7 bm-w 24 =assert   24 bm-w 96 =assert
  3 bm-cell 24 =assert 12 =assert ;
: test-spleen-data
  sp-decode   bout 27008 =assert
  0 sp-off 33 16 * +  0  16 0 ?do over i + c@ or loop  nip 0<> assert   \ A has pixels
  0 sp-off 16 0 ?do dup i + c@ 0 =assert loop drop                       \ space has none
  1 sp-off 0 sp-off - 211 16 * =assert   2 sp-off 1 sp-off - 211 48 * =assert ;

run-tests
bye

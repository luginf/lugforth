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

( A text console drawn in an SDL window, with its own bitmap font )
\
\ Usage (the code is part of the lugforth binary, `lugforth --gui` does all this):
\   gui-load           \ loads sdl2 and this console
\   desktop console    \ type, key and key? now go to the SDL window (with sdl2 on top)
\
\ Needs only libSDL2. Keys come from SDL text input, so the native keyboard of
\ Android shows up. When a program opens its own screen (screen), the console
\ window is replaced; it comes back at the next key.
\ The built-in font is Spleen (Frederic Cambus, BSD license, spleen_font.fs) in
\ 8x16, 12x24 and 16x32, drawn at a whole multiple: the biggest that fits the size.
\
\ `smooth-font` before `console` uses a TrueType font if SDL_ttf and a font file are
\ found (LUGFORTH_FONT, or DejaVu Sans Mono of the system).
\ On a desktop, `desktop` before `console` adds a menu bar (examples, text size,
\ help), mouse selection that is copied, paste, scrolling back, and a smooth
\ TrueType font when SDL_ttf and a font are found (LUGFORTH_FONT, or DejaVu Sans
\ Mono of the system). Text size: Ctrl+wheel, Ctrl +, Ctrl -, Ctrl 0.

( The code is a string, evaluated when asked: SDL2 is only loaded then. )
needs eval_copy.fs
needs sdl2.fs

\ The source of the console window (lugforth --gui), a string compiled when the window is first opened.
: gui-src r|
sdl2
sdl2 definitions also posix

z" SDL_GetRendererOutputSize" 3 sdl SDL_GetRendererOutputSize ( a a a -- n )
z" SDL_StartTextInput" 0 sdl SDL_StartTextInput ( -- void )
z" SDL_StopTextInput" 0 sdl SDL_StopTextInput ( -- void )
z" SDL_IsScreenKeyboardShown" 1 sdl SDL_IsScreenKeyboardShown ( a -- n )
z" SDL_GetModState" 0 sdl SDL_GetModState ( -- n )
z" SDL_SetClipboardText" 1 sdl SDL_SetClipboardText ( z -- n )
z" SDL_GetClipboardText" 0 sdl SDL_GetClipboardText ( -- z )
z" SDL_free" 1 sdl SDL_free ( a -- void )
\ The X11 primary selection (the text just selected, pasted with the middle click) came with SDL 2.26:
\ looked up by hand, so that an older SDL2 still gives the console, without the primary selection.
' sdl >body @ constant sdl-lib
: primary-get-fn ( -- a )   z" SDL_GetPrimarySelectionText" sdl-lib swap dlsym ;
: primary-set-fn ( -- a )   z" SDL_SetPrimarySelectionText" sdl-lib swap dlsym ;
also internals ' call0 constant ccall0   ' call1 constant ccall1 previous
: primary-get ( -- z or 0 ) primary-get-fn dup 0= if exit then ccall0 execute ;
: primary-set ( z -- ) primary-set-fn dup 0= if 2drop exit then ccall1 execute drop ;
z" SDL_SetRenderTarget" 2 sdl SDL_SetRenderTarget ( a a -- n )
z" SDL_GetRenderTarget" 1 sdl SDL_GetRenderTarget ( a -- a )
z" getenv" 1 sysfunc c-getenv ( z -- z )
: win? ( -- f )   \ Windows sets OS=Windows_NT
  z" OS" c-getenv ?dup if z>s s" Windows_NT" compare 0= else 0 then ;
$0303 constant SDL_TEXTINPUT

( ---- The text grid: 1000 lines of up to 300 columns, a cell holds a Unicode code point of 4 bytes ---- )
1000 constant con-lines
300 constant max-cols
create con-buf max-cols con-lines * 4 * allot
create con-attr max-cols con-lines * 4 * allot   ( the colors of each cell, see sgr below )
0 value cur-sgr   ( the attributes new characters get: 9 bits of foreground, 9 of background, flags )
0 value con-cols   0 value con-rows   0 value con-cw   0 value con-ch
0 value cx   0 value cy
0 value dirty
0 value menu-on     ( a desktop: menu bar, mouse, TrueType font )
0 value bar-open    ( the menu bar shows when the button at the top right is clicked )
$d2d2d2 value fg-col   $000000 value bg-col
$e6e6e6 value menu-fg   $202124 value menu-bg   $3f51b5 value accent   ( the menus: apart from the text colors )
: menu-defaults ( -- ) $e6e6e6 to menu-fg   $202124 to menu-bg   $3f51b5 to accent ;
0 value inverted   ( View, Invert colors: the whole picture, menu and logo too, on top of the colors chosen )
: rgb-split ( $rrggbb -- r g b ) dup 16 rshift 255 and swap dup 8 rshift 255 and swap 255 and ;
defer save-ini      ( keeps the settings of a desktop in lugforth.ini )
: no-save ( -- ) ;   ' no-save is save-ini
defer pick-open ( n -- )   ( the color picker, further down )
0 value top-px      ( height of the menu bar )
0 value margin      ( blank pixels between the text and the edge of the window )
0 value back        ( lines scrolled back )
0 value sel-on
0 value pic-on   0 value pic-row   0 value pic-rows   ( a picture in the text, the logo of info )

: grid ( x y -- a ) max-cols * + 4 * con-buf + ;
: gfill ( a n -- )   0 ?do 32 over l! 4 + loop drop ;   ( n blank cells )
: attr-addr ( x y -- a ) max-cols * + 4 * con-attr + ;
: con-clear ( -- )
  con-buf max-cols con-lines * gfill  con-attr max-cols con-lines * 4 * erase
  0 to cx 0 to cy  0 to back  0 to sel-on  0 to pic-on  -1 to dirty ;
: con-scroll ( -- )
  -1 +to pic-row
  con-buf max-cols 4 * + con-buf max-cols 4 * con-lines 1- * cmove
  0 con-lines 1- grid max-cols gfill  0 to sel-on
  con-attr max-cols 4 * + con-attr max-cols 4 * con-lines 1- * cmove
  con-attr max-cols 4 * con-lines 1- * + max-cols 4 * erase ;
: con-nl ( -- )
  0 to cx  1 +to cy  -1 to dirty
  back if 1 +to back then
  cy con-lines >= if con-scroll con-lines 1- to cy then ;
: put-char ( c -- )
  cx con-cols >= if con-nl then
  cx cy grid l!  cur-sgr cx cy attr-addr l!  1 +to cx  -1 to dirty ;

: kbd-shown ( -- f ) window-handle SDL_IsScreenKeyboardShown $ffffffff and 0<> ;
: vis ( -- n ) kbd-shown if con-rows 2/ 3 max else con-rows then ;
: win-top ( -- n ) cy vis - 1+ 0 max ;
: view-top ( -- n ) win-top back - 0 max ;
: scroll-by ( n -- ) back + 0 max win-top min to back  -1 to dirty ;

( ANSI: page, at-xy, clear-to-eol, cursor moves, and colors: the sequences of m. Others are ignored )
0 value esc-state   0 value p1   0 value p2
0 value acc   0 value np   0 value pdig   0 value si   0 value sv
create prm 8 cells allot
: prm-reset ( -- )   0 to acc  0 to np  0 to pdig  0 to p1  0 to p2  prm 8 cells erase ;
: prm-push ( -- )   np 8 < if acc prm np cells + !  1 +to np then  0 to acc ;

( Colors as in xterm: 0 to 15 the ANSI ones, 16 to 231 a cube, 232 to 255 grays )
: ansi16 ( i -- $rrggbb )
  { i }
  i 7 = if $e5e5e5 exit then   i 8 = if $7f7f7f exit then
  i 12 = if $5c5cff exit then   i 4 = if $0000ee exit then
  i 8 < if 205 else 255 then { v }
  i 1 and if v 16 lshift else 0 then
  i 2 and if v 8 lshift or then
  i 4 and if v or then ;
: cube-comp ( c -- v ) dup 0= if exit then 40 * 55 + ;
: xterm>rgb ( i -- $rrggbb )
  dup 16 < if ansi16 exit then
  dup 232 >= if 232 - 10 * 8 + dup 16 lshift over 8 lshift or or exit then
  16 - { n }
  n 36 / cube-comp 16 lshift  n 6 / 6 mod cube-comp 8 lshift or  n 6 mod cube-comp or ;
: mix1 ( a b pct -- v ) { a b pc } a 100 pc - * b pc * + 100 / ;
: mix ( c1 c2 pct -- c )
  { c1 c2 pc }
  c1 16 rshift 255 and  c2 16 rshift 255 and  pc mix1 16 lshift
  c1 8 rshift 255 and  c2 8 rshift 255 and  pc mix1 8 lshift or
  c1 255 and  c2 255 and  pc mix1 or ;

: sgr-fg ( n -- )   cur-sgr $1ff invert and  swap 1+ or to cur-sgr ;      ( n is 0 to 255, or -1 )
: sgr-bg ( n -- )   cur-sgr $3fe00 invert and  swap 1+ 9 lshift or to cur-sgr ;
: sgr-flag ( mask f -- )   if cur-sgr or else invert cur-sgr and then to cur-sgr ;
: sgr-one ( v -- )
  dup 0 = if drop 0 to cur-sgr exit then
  dup 1 = if drop $80000 -1 sgr-flag exit then
  dup 2 = if drop $100000 -1 sgr-flag exit then
  dup 4 = if drop $200000 -1 sgr-flag exit then
  dup 7 = if drop $40000 -1 sgr-flag exit then
  dup 22 = if drop $180000 0 sgr-flag exit then
  dup 24 = if drop $200000 0 sgr-flag exit then
  dup 27 = if drop $40000 0 sgr-flag exit then
  dup 39 = if drop -1 sgr-fg exit then
  dup 49 = if drop -1 sgr-bg exit then
  dup 30 >= over 37 <= and if 30 - sgr-fg exit then
  dup 40 >= over 47 <= and if 40 - sgr-bg exit then
  dup 90 >= over 97 <= and if 82 - sgr-fg exit then
  dup 100 >= over 107 <= and if 92 - sgr-bg exit then
  drop ;
: sgr-apply ( -- )
  np 0= if 0 to cur-sgr exit then
  0 to si
  begin si np < while
    prm si cells + @ to sv
    sv 38 = sv 48 = or if
      prm si 1+ cells + @ 5 = if
        prm si 2 + cells + @ 255 and  sv 38 = if sgr-fg else sgr-bg then
        2 +to si
      else prm si 1+ cells + @ 2 = if 4 +to si then then
    else sv sgr-one then
    1 +to si
  repeat ;

: csi-done ( c -- )
  dup [char] H = if
    drop  p2 1- 0 max con-cols 1- min to cx
    win-top p1 1- 0 max + con-lines 1- min to cy  -1 to dirty exit then
  dup [char] J = if
    drop p1 2 = if con-clear exit then
    p1 0= if   ( from the cursor to the end: the rest of the line, the lines below )
      cx cy grid con-cols cx - 0 max gfill
      cx cy attr-addr con-cols cx - 0 max 4 * erase
      cy 1+ con-lines < if
        0 cy 1+ grid  con-lines cy 1+ - max-cols * gfill
        0 cy 1+ attr-addr  con-lines cy 1+ - max-cols * 4 * erase
      then  -1 to dirty
    then exit then
  dup [char] A = if
    drop cy p1 1 max - 0 max to cy  -1 to dirty exit then
  dup [char] B = if
    drop cy p1 1 max + con-lines 1- min to cy  -1 to dirty exit then
  dup [char] C = if
    drop p1 1 max cx + con-cols 1- min to cx  -1 to dirty exit then
  dup [char] D = if
    drop cx p1 1 max - 0 max to cx  -1 to dirty exit then
  dup [char] K = if
    drop cx cy grid con-cols cx - 0 max gfill
    cx cy attr-addr con-cols cx - 0 max 4 * erase  -1 to dirty exit then
  dup [char] m = if drop sgr-apply -1 to dirty exit then
  drop ;
: csi-char ( c -- )
  dup [char] 0 >= over [char] 9 <= and if
    [char] 0 - acc 10 * + to acc  -1 to pdig exit then
  dup [char] ; = if drop prm-push -1 to pdig exit then
  dup 64 >= over 126 <= and if
    0 to esc-state
    pdig np 0> or if prm-push then
    prm @ to p1   prm cell+ @ to p2
    csi-done exit then
  drop ;
( ---- Unicode: UTF-8 in, a code point a cell. The bitmap font has only ASCII: it draws the plain letter ---- )
create extra-cp
  $20ac , $152 , $153 , $178 , $2018 , $2019 , $201c , $201d , $2013 , $2014 , $2026 , $2022 , $2192 , $2190 , $160 , $161 , $17d , $17e , $2122 , $2260 ,
20 constant extras
create base-map   ( the plain letter for each byte 128 to 255, for the bitmap font which has no accents )
  69 c, 79 c, 111 c, 89 c, 39 c, 39 c, 39 c, 39 c, 45 c, 45 c, 46 c, 42 c, 62 c, 60 c, 83 c, 115 c,
  90 c, 122 c, 84 c, 61 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c, 63 c,
  32 c, 33 c, 99 c, 76 c, 111 c, 89 c, 124 c, 83 c, 39 c, 99 c, 97 c, 60 c, 45 c, 45 c, 82 c, 45 c,
  111 c, 43 c, 50 c, 51 c, 39 c, 117 c, 80 c, 46 c, 44 c, 49 c, 111 c, 62 c, 49 c, 49 c, 51 c, 63 c,
  65 c, 65 c, 65 c, 65 c, 65 c, 65 c, 65 c, 67 c, 69 c, 69 c, 69 c, 69 c, 73 c, 73 c, 73 c, 73 c,
  68 c, 78 c, 79 c, 79 c, 79 c, 79 c, 79 c, 120 c, 79 c, 85 c, 85 c, 85 c, 85 c, 89 c, 80 c, 115 c,
  97 c, 97 c, 97 c, 97 c, 97 c, 97 c, 97 c, 99 c, 101 c, 101 c, 101 c, 101 c, 105 c, 105 c, 105 c, 105 c,
  100 c, 110 c, 111 c, 111 c, 111 c, 111 c, 111 c, 47 c, 111 c, 117 c, 117 c, 117 c, 117 c, 121 c, 112 c, 121 c,
: extras-find ( cp -- k )   \ the place of that sign in extra-cp, 31 when it is not there
  extras 0 ?do dup i cells extra-cp + @ = if drop i unloop exit then loop
  drop 31 ;
: bm-base ( cp -- g )   \ the glyph of the bitmap font for any code point
  dup 127 < if 32 - exit then
  dup 160 >= over 255 <= and if 128 - else extras-find then
  base-map + c@ 32 - ;
0 value u-need   0 value u-cp
: u-byte ( c -- )   \ a byte of UTF-8 text: the first one of a letter, or one that follows
  dup 192 >= if
    dup 224 < if 31 and 1 else dup 240 < if 15 and 2 else 7 and 3 then then
    to u-need to u-cp exit then
  u-need 0= if drop exit then
  63 and u-cp 6 lshift or to u-cp  -1 +to u-need
  u-need 0= if
    u-cp $110000 >= u-cp $d800 >= u-cp $e000 < and or if 63 else u-cp then  put-char
  then ;
: con-putc ( c -- )
  esc-state 2 = if csi-char exit then
  esc-state 3 = if 7 = if 0 to esc-state then exit then   ( title, ends with bell )
  esc-state 1 = if
    dup [char] [ = if drop 2 to esc-state prm-reset exit then
    [char] ] = if 3 to esc-state else 0 to esc-state then
    exit then
  dup 128 < if 0 to u-need then
  dup 27 = if drop 1 to esc-state exit then
  dup 10 = if drop con-nl exit then
  dup 13 = if drop 0 to cx exit then
  dup 8 = if drop cx 1- 0 max to cx -1 to dirty exit then
  dup 9 = if drop begin 32 put-char cx 7 and 0= until exit then
  dup 128 >= if u-byte exit then
  dup 32 < if drop exit then
  put-char ;
: con-type ( a n -- ) 0 ?do dup i + c@ con-putc loop drop ;

( ---- The font: Spleen built in, or TrueType when a desktop finds one ---- )
0 value con-gen   ( counts the windows, a texture belongs to one )
0 value hsize     ( the size of the text: half scales of 8x16, or points with TrueType )
( The glyphs of spleen_font.fs, decoded once: base b 0 1 2 is 8x16, 12x24, 16x32 )
211 constant sp-glyphs
create sp-bits 27008 allot   0 value sp-ready
0 value bacc   0 value bbits   0 value bout
: b64v ( c -- n )   \ the value of a base64 letter, -1 for the others (the ends of lines)
  dup [char] A [char] Z 1+ within if [char] A - exit then
  dup [char] a [char] z 1+ within if [char] a - 26 + exit then
  dup [char] 0 [char] 9 1+ within if [char] 0 - 52 + exit then
  dup [char] + = if drop 62 exit then
  [char] / = if 63 else -1 then ;
: sp-decode ( -- )
  sp-ready if exit then
  0 to bacc   0 to bbits   0 to bout
  spleen-b64 0 ?do
    dup i + c@ b64v dup 0< if drop else
      bacc 6 lshift or $ffffff and to bacc   6 +to bbits
      bbits 8 >= if
        -8 +to bbits   bout 27008 < if bacc bbits rshift 255 and sp-bits bout + c! then   1 +to bout
      then
    then
  loop drop  -1 to sp-ready ;
: sp-w ( b -- w ) 4 * 8 + ;
: sp-bpr ( b -- n ) if 2 else 1 then ;   ( bytes in a row )
: sp-gsize ( b -- n ) dup sp-w 2* swap sp-bpr * ;
: sp-off ( b -- a ) sp-bits swap 0 ?do i sp-gsize sp-glyphs * + loop ;
: sp-index ( cp -- k )   \ the glyph of any code point: else the plain letter, or ?
  dup 32 127 within if 32 - exit then
  dup 160 256 within if 65 - exit then
  dup extras-find dup extras < if nip 191 + exit then drop
  bm-base ;
( The texture of a base: 32 glyphs a row, 7 rows, white where the bit is set )
0 value sp-px   0 value sb   0 value sw   0 value sh   0 value sbpr   0 value stw
0 value sga   0 value sgx   0 value sgy
: sp-row ( y -- )
  sw 0 do
    dup sbpr * sga + i 3 rshift + c@  7 i 7 and - rshift 1 and if
      $ffffffff  over sgy + stw * sgx + i + 4 * sp-px + l!
    then
  loop drop ;
: sp-glyph ( k -- )
  dup 31 and sw * to sgx   dup 5 rshift sh * to sgy
  sb sp-gsize * sb sp-off + to sga
  sh 0 do i sp-row loop ;
: sp-make ( b -- texture )
  dup to sb  sp-w dup to sw  2* to sh   sb sp-bpr to sbpr   sw 32 * to stw
  sp-px 0= if 16 32 * 32 * 7 * 4 * allocate throw to sp-px then
  sp-px stw sh 7 * * 4 * erase
  sp-glyphs 0 do i sp-glyph loop
  renderer SDL_PIXELFORMAT_ARGB8888 0 stw sh 7 * SDL_CreateTexture
  dup 0 sp-px stw 4 * SDL_UpdateTexture drop
  dup SDL_BLENDMODE_BLEND SDL_SetTextureBlendMode drop ;
create sp-tex 3 cells allot   -1 value sp-gen
: sp-tex@ ( b -- texture )   \ made once for each window
  sp-gen con-gen <> if sp-tex 3 cells erase  con-gen to sp-gen then
  dup cells sp-tex + @ ?dup if nip exit then
  sp-decode  dup sp-make  dup rot cells sp-tex + ! ;
( A size n is a cell of about 4n x 8n: the base and whole scale that fill most of it, )
( a bigger base when it loses no more than 4 pixels )
0 value fpx   0 value fbest
: sp-span ( b -- px ) sp-w fpx over / * ;
: sp-fit ( n -- b k )
  4 * to fpx
  0  3 0 do i sp-span max loop  4 - to fbest
  0  3 0 do i sp-span fbest >= if drop i then loop
  dup sp-w fpx swap / 1 max ;
: bm-w ( n -- px ) sp-fit swap sp-w * ;   ( the width of a cell at that size )
0 value atlas   0 value cur-b   1 value cur-k
create gsrc 16 allot
create gdst 16 allot
: bm-cell ( size -- cw ch ) sp-fit swap sp-w * dup 2* ;
: bm-build ( -- ) hsize sp-fit to cur-k dup to cur-b sp-tex@ to atlas ;
: bm-glyph ( cp x y -- )
  { g x y }
  g sp-index to g
  g 31 and cur-b sp-w *  g 5 rshift cur-b sp-w 2* *  cur-b sp-w  dup 2*  gsrc rect-at!
  x y con-cw con-ch gdst rect-at!
  renderer atlas gsrc gdst SDL_RenderCopy drop ;
: bm-tint ( r g b -- ) { r g b } atlas r g b SDL_SetTextureColorMod drop ;

defer font-cell ( size -- cw ch )   ' bm-cell is font-cell
defer atlas-build ( -- )            ' bm-build is atlas-build
defer glyph-at ( code-point x y -- )         ' bm-glyph is glyph-at
defer glyph-tint ( r g b -- )       ' bm-tint is glyph-tint
2 value hmin   24 value hmax   1 value hstep   180 value hdiv   0 value hrel
: bm-use ( -- )   ( back to the built-in font, as the console starts )
  ['] bm-cell is font-cell   ['] bm-build is atlas-build
  ['] bm-glyph is glyph-at   ['] bm-tint is glyph-tint
  2 to hmin   24 to hmax   1 to hstep   180 to hdiv   0 to hrel ;
( the size is counted in half scales of 8x16, in points with TrueType, where a step is hrel percent )


: draw-text ( a n x y -- )
  { a n x y }
  n 0 ?do
    a i + c@ dup 32 > over 127 < and if
      x i con-cw * + y glyph-at
    else drop then
  loop ;

( ---- The window ---- )
0 value con-renderer
0 value user-size   0 value ow   0 value oh   0 value cols
0 value last-built
0 value auto-size   ( the automatic size, fixed when the window opens: resizing or full screen adds columns, not a bigger font )
create osize 8 allot
: con-layout ( -- )
  renderer SDL_GetRenderTarget   ( with a target set, the size asked would be its own )
  renderer 0 SDL_SetRenderTarget drop
  renderer osize osize 4 + SDL_GetRendererOutputSize drop
  renderer swap SDL_SetRenderTarget drop
  osize sl@ to ow   osize 4 + sl@ to oh
  user-size dup 0= if drop auto-size dup 0= if drop ow oh min hdiv / dup to auto-size then then
  hmin max hmax min to hsize
  hsize font-cell to con-ch to con-cw
  menu-on bar-open and if con-ch 3 * 2/ else 0 then to top-px
  hsize last-built <> if atlas-build hsize to last-built then
  ow margin 2* - con-cw / 1 max max-cols min to cols
  oh top-px - margin 2* - con-ch / 1 max to con-rows
  cols to con-cols
  -1 to dirty ;
: relayout ( -- )   renderer con-renderer = if con-layout then ;
: font-size ( n -- )   ( 1 small, 2, 3, 4... ; 0 is automatic )
  2* to user-size relayout ;
: bm-next ( d -- n )   ( the next size of the built-in font whose cell is not the same )
  hsize begin over + dup hmin hmax 1+ within 0= over bm-w hsize bm-w <> or until nip ;
: font-step ( d -- )   ( one step bigger or smaller, as a pinch or the wheel does )
  hrel if dup hsize hrel * 100 / 1 max * hsize + else bm-next then
  hmin max hmax min to user-size relayout save-ini ;
: font-auto ( -- )   0 to user-size 0 to auto-size relayout save-ini ;

( ---- Selection, with the mouse ---- )
0 value sel-a   0 value sel-b   0 value dragging
: sel-lo ( -- n ) sel-a sel-b min ;
: sel-hi ( -- n ) sel-a sel-b max ;
create selbuf 20000 allot
0 value sl
0 value sr   0 value sc1   0 value sc2   0 value lastc
0 value r1   0 value c1   0 value r2   0 value c2
: sel-put ( c -- ) sl 19990 < if selbuf sl + c! 1 +to sl else drop then ;
: sel-cell ( code-point -- )   \ copied as UTF-8
  dup 128 < if sel-put exit then
  dup $800 < if dup 6 rshift $c0 or sel-put $3f and $80 or sel-put exit then
  dup $10000 < if
    dup 12 rshift $e0 or sel-put  dup 6 rshift $3f and $80 or sel-put  $3f and $80 or sel-put exit then
  dup 18 rshift $f0 or sel-put  dup 12 rshift $3f and $80 or sel-put
  dup 6 rshift $3f and $80 or sel-put  $3f and $80 or sel-put ;
: sel-row ( r c1 c2 -- )   \ the cells c1 to c2 of a row, trailing spaces dropped
  to sc2 to sc1 to sr
  sc2 begin dup sc1 >= if dup sr grid sl@ 32 = else 0 then while 1- repeat to lastc
  lastc 1+ sc1 ?do  i sr grid sl@ dup 32 < if drop 32 then sel-cell  loop ;
: sel-copy ( -- )
  sel-on 0= if exit then
  0 to sl
  sel-lo max-cols /mod to r1 to c1   sel-hi max-cols /mod to r2 to c2
  r2 1+ r1 ?do
    i  i r1 = if c1 else 0 then  i r2 = if c2 else con-cols 1- then  sel-row
    i r2 < if 10 sel-put then
  loop
  0 sel-put  selbuf SDL_SetClipboardText drop  selbuf primary-set ;
0 value dr   0 value rb   0 value bc1   0 value bc2
: draw-sel ( top v -- )
  sel-on 0= if 2drop exit then
  70 110 190 130 rgba
  0 ?do
    dup i + to dr   dr max-cols * to rb
    sel-lo rb max   sel-hi rb max-cols + 1- min
    2dup <= if
      rb - con-cols 1- min to bc2   rb - to bc1
      bc1 bc2 <= if
        bc1 con-cw * margin +  top-px margin + i con-ch * +  bc2 bc1 - 1+ con-cw *  con-ch box
      then
    else 2drop then
  loop drop ;

( ---- Input ---- )
4096 constant q-size
create text-queue q-size allot
0 value qh   0 value qt
: q-push ( c -- ) qt qh - q-size < if text-queue qt q-size 1- and + c! 1 +to qt else drop then ;
: q-pop ( -- c ) text-queue qh q-size 1- and + c@ 1 +to qh ;
: q-any? ( -- f ) qh qt <> ;
: q-str ( a n -- ) 0 ?do dup i + c@ q-push loop drop ;

: paste-char ( c -- )
  dup 10 = if drop 13 q-push exit then
  dup 13 = if drop exit then
  dup 9 = over 31 > or if q-push else drop then ;
: paste-text ( z -- )   ( a string of SDL, freed here )
  dup begin dup c@ dup while paste-char 1+ repeat 2drop
  SDL_free drop ;
: paste ( -- )   SDL_GetClipboardText dup 0= if drop exit then paste-text ;
: paste-primary ( -- )   ( middle click: the X11 selection, made in this window or in another program, not the clipboard )
  primary-get-fn 0= if paste exit then   ( an SDL2 without it: the clipboard )
  primary-get dup 0= if drop exit then
  paste-text ;

0 value kmod
: ctrl? ( -- f ) kmod $c0 and 0<> ;
: shift? ( -- f ) kmod 3 and 0<> ;

( ---- Settings, kept in lugforth.ini ---- )
: mkdir-z ( -- z ) win? if z" _mkdir" else z" mkdir" then ;
mkdir-z 2 sysfunc c-mkdir
create fpath 300 allot      ( the TrueType font file, empty or builtin for the built-in font )
: builtin? ( -- f ) fpath z>s s" builtin" compare 0= ;   ( the built-in font was chosen in the Font menu )
create inipath 400 allot   0 value inin
create ibuf 4000 allot   0 value ibn
create obuf 4000 allot   0 value obn
0 value ini-size
0 value ka   0 value kn   0 value va   0 value vn   0 value lstart
: ini+ ( a n -- ) dup >r inipath inin + swap cmove r> +to inin ;
: ini-dir ( -- )   \ LUGFORTH_HOME, or $XDG_CONFIG_HOME/lugforth, or ~/.config/lugforth
  0 to inin
  z" LUGFORTH_HOME" c-getenv ?dup if z>s ini+ exit then
  z" XDG_CONFIG_HOME" c-getenv ?dup if dup c@ if z>s ini+ s" /lugforth" ini+ exit then drop then
  z" HOME" c-getenv ?dup if z>s ini+ s" /.config/lugforth" ini+ exit then
  z" APPDATA" c-getenv ?dup if z>s ini+ s" /lugforth" ini+ exit then
  s" ." ini+ ;
: mkdirs ( -- )   \ the directory of inipath, and its parents
  0 inipath inin + c!
  inin 1 ?do
    inipath i + c@ [char] / = if
      0 inipath i + c!   inipath 493 c-mkdir drop   [char] / inipath i + c!
    then
  loop
  inipath 493 c-mkdir drop ;
: ini-file ( -- a n ) ini-dir s" /lugforth.ini" ini+ inipath inin ;
: ini-old-file ( -- a n )   \ where it was before ~/.config, or an empty name
  0 to inin
  z" LUGFORTH_HOME" c-getenv 0= if
    z" HOME" c-getenv ?dup if z>s ini+ s" /.local/share/lugforth/lugforth.ini" ini+ then then
  inipath inin ;
: ini-open ( -- fid ior )   \ the old file as long as there is no new one
  ini-file r/o open-file dup 0= if exit then
  2drop ini-old-file dup 0= if 2drop 0 -1 exit then  r/o open-file ;
: ini-read ( -- )
  0 to ibn
  ini-open if drop exit then
  >r ibuf 3990 r@ read-file if drop 0 then to ibn
  r> close-file drop ;
: key= ( a n -- f ) ka kn 2swap compare 0= ;
: num ( a n base -- u )
  base @ >r base !  0 0 2swap >number 2drop drop  r> base ! ;
: hexnum ( a n -- u ) 16 num ;
: decnum ( a n -- u ) 10 num ;

( Full screen: the key is a word of lugforth.ini, like Alt+Enter or F11 )
1 value fs-mod   $0d value fs-sym   0 value fs-on   0 value ts   0 value kl
create fsname 32 allot
create kbuf 32 allot
create lbuf 60 allot
: lower ( c -- c ) dup 65 >= over 90 <= and if 32 + then ;
: key-token ( a n -- )
  2dup s" alt" compare 0= if 2drop fs-mod 1 or to fs-mod exit then
  2dup s" ctrl" compare 0= if 2drop fs-mod 2 or to fs-mod exit then
  2dup s" shift" compare 0= if 2drop fs-mod 4 or to fs-mod exit then
  2dup s" enter" compare 0= if 2drop $0d to fs-sym exit then
  2dup s" return" compare 0= if 2drop $0d to fs-sym exit then
  2dup s" esc" compare 0= if 2drop 27 to fs-sym exit then
  2dup s" space" compare 0= if 2drop 32 to fs-sym exit then
  2dup s" tab" compare 0= if 2drop 9 to fs-sym exit then
  dup 1 = if drop c@ to fs-sym exit then
  over c@ 102 = over 1 > and if   ( f1 to f12 )
    over 1+ over 1- decnum dup 1 13 within if $40000039 + to fs-sym 2drop exit then drop
  then
  2drop ;
: parse-key ( a n -- )
  0 to fs-mod   0 to fs-sym
  31 min dup to kl   kbuf swap cmove
  kl 0 ?do kbuf i + dup c@ lower swap c! loop
  0 to ts
  kl 0 ?do kbuf i + c@ [char] + = if kbuf ts + i ts - key-token  i 1+ to ts then loop
  kbuf ts + kl ts - key-token ;
: fs-set ( a n -- )
  31 min { a n }
  a fsname n cmove   0 fsname n + c!
  fsname n parse-key ;
: mods ( -- n )   kmod $300 and 0<> 1 and   kmod $c0 and 0<> 2 and or   kmod 3 and 0<> 4 and or ;
: fs-key? ( sym -- f )   fs-sym = mods fs-mod = and ;
: fs-toggle ( -- )   fs-on 0= to fs-on   fs-on fullscreen   relayout ;
: fs-label ( -- a n )
  s" Full screen   " lbuf swap cmove   fsname z>s 40 min lbuf 14 + swap cmove
  lbuf  14 fsname z>s nip 40 min + ;
s" Alt+Enter" fs-set
: ini-kv ( -- )
  s" size" key= if va vn decnum to ini-size exit then
  s" margin" key= if va vn decnum 64 min to margin exit then
  s" fg" key= if va vn hexnum to fg-col exit then
  s" bg" key= if va vn hexnum to bg-col exit then
  s" menufg" key= if va vn hexnum to menu-fg exit then
  s" menubg" key= if va vn hexnum to menu-bg exit then
  s" accent" key= if va vn hexnum to accent exit then
  s" invert" key= if va vn decnum 0<> to inverted exit then
  s" fullscreen" key= if va vn fs-set exit then
  s" font" key= if
    va fpath vn 299 min dup >r cmove   0 fpath r> + c!  exit then ;
: eq-pos ( a n -- k )   0 ?do dup i + c@ [char] = = if drop i unloop exit then loop drop -1 ;
: ini-line ( a n -- )
  2dup eq-pos dup 0< if drop 2drop exit then
  to kn   over to ka   kn - 1- to vn   kn + 1+ to va
  ini-kv ;
defer each-ini   ( a n -- )   \ one line of the file
: ini-lines ( -- )
  0 to lstart
  ibn 0 ?do
    ibuf i + c@ 10 = if ibuf lstart + i lstart - each-ini  i 1+ to lstart then
  loop
  ibn lstart > if ibuf lstart + ibn lstart - each-ini then ;
: ini-parse ( -- )   ['] ini-line is each-ini  ini-lines ;
: ini-load ( -- )   ini-read ini-parse ;
: ob+ ( a n -- ) dup >r obuf obn + swap cmove r> +to obn ;
: ob-nl ( -- ) 10 obuf obn + c!  1 +to obn ;
: hex6 ( u -- a n )   base @ >r 16 base !  0 <# # # # # # # #> r> base ! ;
: keep-desk ( a n -- )   \ the settings of desk, kept in the same file, stay as they are
  2dup 5 min s" desk-" compare 0= if ob+ ob-nl else 2drop then ;
: ini-keep ( -- )   ini-read  ['] keep-desk is each-ini  ini-lines ;
: env-font? ( -- f )   \ the font comes from LUGFORTH_FONT (the AppImage), whose path changes at each run
  z" LUGFORTH_FONT" c-getenv ?dup if z>s fpath z>s compare 0= else 0 then ;
: ini-save ( -- )
  menu-on 0= if exit then
  0 to obn
  s" # Lugforth window. Colors are hexadecimal RRGGBB, font is a TrueType file or builtin." ob+ ob-nl
  hrel builtin? or if user-size to ini-size then
  s" size=" ob+  ini-size str ob+ ob-nl
  s" fg=" ob+  fg-col hex6 ob+ ob-nl
  s" bg=" ob+  bg-col hex6 ob+ ob-nl
  s" margin=" ob+  margin str ob+ ob-nl
  s" menufg=" ob+  menu-fg hex6 ob+ ob-nl
  s" menubg=" ob+  menu-bg hex6 ob+ ob-nl
  s" accent=" ob+  accent hex6 ob+ ob-nl
  s" invert=" ob+  inverted 0<> 1 and str ob+ ob-nl
  s" fullscreen=" ob+  fsname z>s ob+ ob-nl
  fpath c@ env-font? 0= and if s" font=" ob+  fpath z>s ob+ ob-nl then
  ini-keep
  ini-dir mkdirs ini-file w/o create-file if drop exit then
  >r obuf obn r@ write-file drop r> close-file drop ;
' ini-save is save-ini

( Colors )
create theme-fg $d2d2d2 , $202020 , $33ff66 , $ffb000 , $93a1a1 , $e0e8ff ,
create theme-bg $000000 , $f4f4f0 , $001a08 , $1a1000 , $002b36 , $10205a ,
: theme-set ( i -- )
  dup cells theme-fg + @ to fg-col   cells theme-bg + @ to bg-col   -1 to dirty save-ini ;

( System fonts to choose from: their names are kept here, TrueType loads them )
create fcand 32 cells allot
: c+ ( a z -- a' ) over ! cell+ ;
: cands ( -- )
  fcand
  z" C:/Windows/Fonts/consola.ttf" c+
  z" /boot/system/data/fonts/ttfonts/NotoSansMono-Regular.ttf" c+   ( Haiku )
  z" /System/Library/Fonts/Menlo.ttc" c+   ( macOS; SDL_ttf opens the first face of a .ttc )
  z" /System/Library/Fonts/SFNSMono.ttf" c+
  z" /System/Library/Fonts/Monaco.ttf" c+
  z" /opt/local/share/fonts/dejavu-fonts/DejaVuSansMono.ttf" c+   ( MacPorts )
  z" /usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf" c+
  z" /usr/share/fonts/dejavu/DejaVuSansMono.ttf" c+
  z" /usr/share/fonts/TTF/DejaVuSansMono.ttf" c+
  z" /usr/share/fonts/truetype/liberation/LiberationMono-Regular.ttf" c+
  z" /usr/share/fonts/liberation-mono/LiberationMono-Regular.ttf" c+
  z" /usr/share/fonts/liberation/LiberationMono-Regular.ttf" c+
  z" /usr/share/fonts/truetype/ubuntu/UbuntuMono-R.ttf" c+
  z" /usr/share/fonts/truetype/noto/NotoSansMono-Regular.ttf" c+
  z" /usr/share/fonts/noto/NotoSansMono-Regular.ttf" c+
  z" /usr/share/fonts/truetype/freefont/FreeMono.ttf" c+
  z" /usr/share/fonts/truetype/hack/Hack-Regular.ttf" c+
  z" /usr/share/fonts/TTF/Hack-Regular.ttf" c+
  z" /usr/share/fonts/truetype/firacode/FiraCode-Regular.ttf" c+
  z" /usr/share/fonts/truetype/jetbrains-mono/JetBrainsMono-Regular.ttf" c+
  z" /usr/share/fonts/truetype/source-code-pro/SourceCodePro-Regular.ttf" c+
  z" /usr/share/fonts/truetype/cascadia-code/CascadiaMono-Regular.ttf" c+
  0 swap ! ;
cands
( Fixed width fonts found on the system, by the Font menu )
120 constant fl-max   24000 constant fpool-size
create flist fl-max cells allot
create fpool fpool-size allot
create spath 520 allot
0 value fcount   0 value fused   0 value fscanned   0 value splen   0 value sdepth

( ---- The menu bar of a desktop ---- )
-1 value menu-open   -1 value hover   0 value help-open   0 value menu-clicked
0 value drop-off    ( first entry shown, the wheel scrolls a long menu )
5 constant menus
: bar-h ( -- n ) top-px ;
: m-name ( i -- a n )
  dup 0= if drop s" Examples" exit then
  dup 1 = if drop s" View" exit then
  dup 2 = if drop s" Colors" exit then
  3 = if s" Font" exit then
  s" Help" ;
0 value ex-have   \ a .fs file in the examples folder: else the Examples menu is not shown
: m-w ( i -- px )
  dup 0= ex-have 0= and if drop 0 exit then
  m-name nip 2 + con-cw * ;
defer bar-lw ( -- n )   \ width of the name logo at the left of the bar (0 without it)
: m-x ( i -- px ) con-cw bar-lw + swap 0 ?do i m-w + loop ;
: m-at ( x -- i )   \ the menu under x, or -1
  -1 swap
  menus 0 ?do
    dup i m-x >= over i m-x i m-w + < and if nip i swap then
  loop drop ;

256 constant ent-max
create ent-a ent-max cells allot
create ent-n ent-max cells allot
create ent-id ent-max cells allot
16384 constant pool-size
create ent-pool pool-size allot
0 value ent-count   0 value ent-used
0 value xa   0 value xn   0 value xid
: ent-add ( a n id -- )
  to xid to xn to xa
  ent-count ent-max >= xn 60 > or ent-used xn 1+ + pool-size > or if exit then
  ent-pool ent-used + >r
  xa r@ xn cmove   0 r@ xn + c!
  r@ ent-count cells ent-a + !
  xn ent-count cells ent-n + !
  xid ent-count cells ent-id + !
  rdrop xn 1+ +to ent-used  1 +to ent-count ;
: ent-str ( k -- a n ) dup cells ent-a + @ swap cells ent-n + @ ;
: ent< ( i j -- f )   \ name i comes before name j
  swap ent-str rot ent-str compare 0< ;
: cell-swap ( arr i j -- )
  { arr i j }
  arr i cells + @  arr j cells + @  arr i cells + !  arr j cells + ! ;
: ent-xchg ( i j -- )
  2dup ent-a -rot cell-swap   2dup ent-n -rot cell-swap   ent-id -rot cell-swap ;
: ent-sort ( -- )
  ent-count 2 < if exit then   \ ?do with start > limit runs away
  ent-count 1 ?do
    i begin dup 0> if dup dup 1- ent< else 0 then while
      dup dup 1- ent-xchg  1-
    repeat drop
  loop ;

: ex-dir ( -- a n )   \ LUGFORTH_EXAMPLES, else the folder examples of the current one, else the current one
  z" LUGFORTH_EXAMPLES" c-getenv ?dup if z>s exit then
  s" examples" open-dir if drop s" ." exit then closedir drop s" examples" ;
create ex-pbuf 1200 allot   ( the folder path of each depth )
create ex-fbuf 300 allot    ( the name shown, folder/name.fs )
create ex-sbuf 900 allot    ( the prefix of each depth )
: path+ { a n b m dst -- dst k }   \ a n / b m, ended by a 0
  a dst n cmove   47 dst n + c!   b dst n 1+ + m cmove   0 dst n 1+ m + + c!
  dst n 1+ m + ;
: pref+ { a n b m dst -- dst k }   \ a n b m /, ended by a 0
  a dst n cmove   b dst n + m cmove   47 dst n m + + c!   0 dst n m + 1+ + c!
  dst n m + 1+ ;
: fs-name? ( a n -- f )   \ ends with .fs but not _tests.fs
  dup 4 < if 2drop 0 exit then
  2dup + 3 - 3 s" .fs" compare if 2drop 0 exit then
  dup 9 < if 2drop -1 exit then
  + 9 - 9 s" _tests.fs" compare 0<> ;
: ex-file { pa pn na nn }   \ shows prefix + name
  na nn fs-name? 0= if exit then
  pa ex-fbuf pn cmove   na ex-fbuf pn + nn cmove
  ex-fbuf pn nn + -1 ent-add ;
defer ex-walk ( dpa dpn pa pn depth -- )
: ex-ent { ent dpa dpn pa pn depth }
  ent .d_name z>s { na nn }
  na c@ 46 = if exit then
  ent .d_type 4 = if
    depth 2 < if
      dpa dpn na nn depth 1+ 400 * ex-pbuf + path+
      pa pn na nn depth 1+ 100 * ex-sbuf + pref+
      depth 1+ ex-walk
    then
    exit
  then
  pa pn na nn ex-file ;
: ex-walk1 { dpa dpn pa pn depth }
  dpa dpn open-dir if drop exit then { dh }
  begin dh readdir dup while dpa dpn pa pn depth ex-ent repeat drop
  dh closedir drop ;
' ex-walk1 is ex-walk
: ex-list ( -- )   ex-dir s" " 0 ex-walk ;
( The window menu of the examples, examples/main.fs: what the Examples title opens when
  the examples folder holds it, or lugforth.lug lies beside lugforth or in ../share/lugforth. )
also internals   ( lib-exe-dir, lib-self, lib-system )
create ex-main 1200 allot   create ex-cmd 4096 allot   0 value ex-cmd#
[defined] vfs-backslash [if] vfs-backslash [else] 0 [then] constant ex-windows
create ex-dq 34 c,
0 value ex-window   ( true when there is such a menu )
: ex-there? ( a n -- f )   r/o open-file if drop 0 else close-file drop -1 then ;
: ex-holds? ( a n -- f )   ex-dir 2swap ex-main path+ ex-there? ;
: ex-launcher ( -- a n )   \ the file that starts it, 0 0 when there is none
  s" menu_gfx.fs" ex-holds?  s" catalogue.txt" ex-holds? and if
    ex-dir s" main.fs" ex-main path+  2dup ex-there? if exit then 2drop
  then
  lib-exe-dir dup 0= if exit then
  2dup s" lugforth.lug" ex-main path+ 2dup ex-there? if 2swap 2drop exit then 2drop
  s" ../share/lugforth/lugforth.lug" ex-main path+ 2dup ex-there? if exit then 2drop 0 0 ;   \ make install
: ex+ ( a n -- )   4090 ex-cmd# - min 0 max  dup >r ex-cmd ex-cmd# + swap cmove  r> +to ex-cmd# ;
: ex-q ( -- )   ex-windows if ex-dq 1 ex+ else s" '" ex+ then ;
: ex-quoted ( a n -- )   ex-q
  ex-windows if ex+ else over + swap ?do i c@ 39 = if s" '\''" ex+ else i 1 ex+ then loop then ex-q ;
[defined] lib-system [if] : ex-system ( a n -- )   s>zt lib-system drop ;
[else] : ex-system ( a n -- )   system ; [then]
: ex-open ( a n -- )   \ in a lugforth of its own, not waited for: the console stays usable
  0 to ex-cmd#   lib-exe-dir 2drop   ( it sets lib-self )
  ex-windows if s" start " ex+ ex-dq 1 ex+ ex-dq 1 ex+ s"  " ex+ then
  lib-self 2@ ex-quoted   ex-windows 0= if s"  --no-lug" ex+ then
  s"  " ex+ ex-quoted   ex-windows 0= if s"  &" ex+ then
  ex-cmd ex-cmd# ex-system ;
: ex-check ( -- )   \ looked at again each time the bar opens: the folder may have changed
  0 to ent-count   0 to ent-used   ex-list   ex-launcher nip 0<> to ex-window
  ent-count 0<> ex-window or to ex-have   0 to ent-count   0 to ent-used ;
previous

create mk 64 allot
: spaced ( a n -- a' n' )   ( two spaces before a name: room for the mark of the font in use )
  56 min { a n }  bl mk c!  bl mk 1+ c!  a mk 2 + n cmove   mk n 2 + ;
: builtin-now? ( -- f ) fpath c@ 0= builtin? or ;   ( the built-in font is the one in use )
: font-now? ( id -- f )   ( the entry of the Font menu is the font in use )
  dup 99 = if drop builtin-now? exit then
  dup 100 < if drop 0 exit then
  builtin-now? if drop 0 exit then
  100 - cells flist + @ z>s fpath z>s compare 0= ;
: mark-font ( -- )   ( a "*" before the font in use, in the Font menu )
  ent-count 0 ?do
    i cells ent-id + @ font-now? if [char] * i ent-str drop c! then
  loop ;
: builtin-entry ( -- ) s" Spleen (built in)" spaced 99 ent-add ;
: builtin-first ( -- )   ( the built-in font at the top of the Font menu )
  builtin-entry  ent-count 1- begin dup 0> while dup dup 1- ent-xchg 1- repeat drop ;
: no-fonts ( -- ) builtin-entry  s" (no system font found)" spaced 0 ent-add  mark-font ;
: builtin-pick ( -- )   ( the Font menu: the built-in font, at about the same size )
  s" builtin" fpath swap cmove   0 fpath 7 + c!
  hrel if
    user-size if con-ch 4 + 8 / to user-size then
    0 to auto-size  bm-use
  then
  0 to last-built   con-layout   save-ini ;
defer font-fill ( -- )   ' no-fonts is font-fill
defer font-pick ( k -- )   ' drop is font-pick
: theme-now? ( i -- f )
  dup cells theme-fg + @ fg-col = swap cells theme-bg + @ bg-col = and ;
: mark-theme ( -- )   \ a "*" before the theme in use, in the Colors menu
  ent-count 0 ?do
    i cells ent-id + @ dup 20 26 within if 20 - theme-now? if [char] * i ent-str drop c! then else drop then
  loop ;
: menu-fill ( i -- )
  0 to ent-count   0 to ent-used
  dup 0= if
    drop ex-list ent-sort
    ent-count 0= if s" (no example here)" 0 ent-add then
    exit then
  dup 1 = if
    drop
    s" Bigger        Ctrl +" 1 ent-add
    s" Smaller       Ctrl -" 2 ent-add
    s" Default size  Ctrl 0" 3 ent-add
    s" Clear screen  Ctrl L" 6 ent-add
    s" Hide menu     F10" 7 ent-add
    fs-label 8 ent-add
    s" More margin" 9 ent-add
    s" Less margin" 10 ent-add
    inverted if s" Invert colors  (on)" else s" Invert colors" then 11 ent-add
    exit then
  dup 2 = if
    drop
    s" Foreground    " 40 ent-add   s" Background    " 41 ent-add
    s" Menu text" 42 ent-add   s" Menu background" 43 ent-add   s" Accent" 44 ent-add
    s" Default menu colors" 45 ent-add
    s" Dark" spaced 20 ent-add   s" Light" spaced 21 ent-add   s" Green" spaced 22 ent-add
    s" Amber" spaced 23 ent-add   s" Solarized" spaced 24 ent-add   s" Blue" spaced 25 ent-add
    mark-theme
    exit then
  3 = if font-fill exit then
  s" Keys and tips" 4 ent-add
  s" List the words" 5 ent-add ;

: close-menu ( -- )  -1 to menu-open  -1 to hover  -1 to dirty ;
: margin-step ( n -- )   margin + 0 max 64 min to margin  relayout save-ini ;
: bar-toggle ( -- )   bar-open 0= to bar-open  close-menu  bar-open if ex-check then  relayout ;
: open-menu ( i -- ) dup to menu-open menu-fill  0 to drop-off  -1 to hover  -1 to dirty ;
: drop-x ( -- px ) menu-open m-x ;
: drop-w ( -- px )
  0 ent-count 0 ?do i ent-str nip max loop 2 + con-cw * ;
: drop-rows ( -- n ) ent-count con-rows 2 - min ;
: drop-scroll ( n -- )   drop-off + ent-count drop-rows - min 0 max to drop-off  -1 to dirty ;
: drop-hit ( x y -- k )   \ the entry under the pointer, or -1
  bar-h - dup 0< if 2drop -1 exit then   con-ch /
  dup drop-rows >= if 2drop -1 exit then
  swap drop-x - dup 0< if 2drop -1 exit then
  drop-w >= if drop -1 exit then
  drop-off + ;

: ex-prefix ( -- )   \ the examples folder, when it is not the current one
  ex-dir s" ." compare if ex-dir q-str s" /" q-str then ;
: button-wait ( -- )   \ SDL holds the pointer until it sees the button go up: a ui window would freeze the desktop
  begin SDL_PumpEvents drop 0 0 SDL_GetMouseState while 10 SDL_Delay drop repeat ;
: run-entry ( k -- )
  dup cells ent-id + @
  dup -1 = if drop button-wait s" include " q-str ex-prefix ent-str q-str 13 q-push exit then
  nip
  dup 1 = if drop 1 font-step exit then
  dup 2 = if drop -1 font-step exit then
  dup 3 = if drop font-auto exit then
  dup 4 = if drop -1 to help-open -1 to dirty exit then
  dup 5 = if drop s" words" q-str 13 q-push exit then
  dup 6 = if drop 12 q-push exit then
  dup 7 = if drop bar-toggle exit then
  dup 20 >= over 25 <= and if 20 - theme-set exit then
  dup 40 = if drop 1 pick-open exit then
  dup 41 = if drop 2 pick-open exit then
  dup 42 45 within if 39 - pick-open exit then
  dup 45 = if drop menu-defaults -1 to dirty save-ini exit then
  dup 8 = if drop fs-toggle exit then
  dup 9 = if drop 4 margin-step exit then
  dup 10 = if drop -4 margin-step exit then
  dup 11 = if drop inverted 0= to inverted  -1 to dirty  save-ini exit then
  dup 99 = if drop builtin-pick exit then
  dup 100 >= if 100 - font-pick exit then
  drop ;

: help-line ( k -- a n )
  dup 0 = if drop s" Lugforth" exit then
  dup 1 = if drop s" " exit then
  dup 2 = if drop s" Menu: the button at the top right, or F10. Right click on the button hides it, and on its place shows it again." exit then
  dup 3 = if drop s" Examples: the menu of the examples, or the files of your examples folder." exit then
  dup 4 = if drop s" View: text size (Ctrl+wheel, Ctrl + and Ctrl - too)." exit then
  dup 5 = if drop s" Colors (with a picker) and Font: kept with the size in" exit then
  dup 6 = if drop s" ~/.config/lugforth/lugforth.ini" exit then
  dup 7 = if drop s" Mouse: drag to select and copy, middle click pastes the selection (of this window or of another program)." exit then
  dup 8 = if drop s" Wheel, PageUp and PageDown scroll back." exit then
  dup 9 = if drop s" Tab completes words and file names, Up and Down" exit then
  dup 10 = if drop s" give back the history. Type  words  for the list" exit then
  dup 11 = if drop s" of words and  bye  to quit." exit then
  dup 12 = if drop s" Full screen: Alt+Enter, or the View menu." exit then
  dup 13 = if drop s" " exit then
  drop s" Click or press a key to close." ;
15 constant help-lines

: swatch-col ( n -- $rrggbb )   \ the color of a picker: 1 text, 2 background, 3 menu text, 4 menu, 5 accent
  dup 1 = if drop fg-col exit then   dup 2 = if drop bg-col exit then
  dup 3 = if drop menu-fg exit then  4 = if menu-bg else accent then ;
: swatch-put ( $rrggbb n -- )
  dup 1 = if drop to fg-col exit then   dup 2 = if drop to bg-col exit then
  dup 3 = if drop to menu-fg exit then  4 = if to menu-bg else to accent then ;
: pick-title ( n -- a n )
  dup 1 = if drop s" Foreground" exit then   dup 2 = if drop s" Background" exit then
  dup 3 = if drop s" Menu text" exit then    4 = if s" Menu background" else s" Accent" then ;
: fbox ( x y w h r g b -- ) rgb box ;
: cbox ( x y w h $rrggbb -- ) rgb-split fbox ;
: menu-tint ( -- ) menu-fg rgb-split glyph-tint ;
: menu-lift ( pct -- $rrggbb ) { pc } menu-bg menu-fg pc mix ;   \ the menu ground, lighter toward the text color
: hb-size ( -- n ) con-ch 3 * 2/ ;
: hb-x ( -- n ) ow hb-size - ;
: hb-hit ( x y -- f ) hb-size < swap hb-x >= and ;
0 value ht
0 value hb-hidden   \ right click on the button hides it, right click on its place shows it again
: hb-toggle ( -- )
  hb-hidden 0= to hb-hidden
  hb-hidden if bar-open if bar-toggle then then
  close-menu  -1 to dirty ;
: draw-hb ( -- )
  bar-open if 14 menu-lift color else menu-bg rgb-split 200 rgba then
  hb-x 0 hb-size hb-size box
  menu-fg rgb-split rgb
  hb-size 12 / 2 max to ht
  3 0 do
    hb-x hb-size 4 / +   hb-size i 1+ * 4 / ht 2/ -   hb-size 2/ ht box
  loop ;
defer bar-logo ( -- )   \ the name logo at the right end of the bar: set where the image words are
: draw-bar ( -- )
  0 0 ow bar-h menu-bg cbox
  bar-logo
  menu-tint
  menus 0 ?do
    i m-w if
      i menu-open = if i m-x 0 i m-w bar-h 14 menu-lift cbox then
      i m-name  i m-x con-cw +  bar-h con-ch - 2/  draw-text
    then
  loop ;
: draw-drop ( -- )
  menu-open 0< if exit then
  drop-x bar-h drop-w drop-rows con-ch * 7 menu-lift cbox
  menu-tint
  drop-rows 0 ?do
    i drop-off + hover = if drop-x bar-h i con-ch * +  drop-w con-ch  accent cbox then
    i drop-off + ent-str  drop-x con-cw +  bar-h i con-ch * +  draw-text
    i drop-off + cells ent-id + @ 40 45 within if
      i drop-off + cells ent-id + @ 39 - swatch-col  color
      drop-x drop-w + con-cw 3 * -  bar-h i con-ch * + 3 +  con-cw 2*  con-ch 6 -  box
    then
  loop ;
0 value hw   0 value hx   0 value hy
: draw-help ( -- )
  help-open 0= if exit then
  con-cols 2 - 58 min to hw
  ow hw con-cw * - 2/ to hx
  bar-h con-ch + to hy
  hx hy hw con-cw *  help-lines 2 + con-ch *  4 menu-lift cbox
  menu-tint
  help-lines 0 ?do
    i help-line  hx con-cw +  hy i 1+ con-ch * +  draw-text
  loop ;

: ev-x ( -- n ) ev 20 + sl@ ;
: ev-y ( -- n ) ev 24 + sl@ ;
( ---- Color picker: a square of saturation and brightness, a strip of hues ---- )
0 value pick-on   0 value pick-drag   0 value ph   0 value ps   0 value pv
0 value qx   0 value qy   0 value qs   0 value qc   0 value qg
: hsv>rgb ( h s v -- r g b )
  { h s v }
  h 60 / { reg }
  h 60 mod 255 * 60 / { f }
  v 255 s - * 255 / { p }
  v 255 s f * 255 / - * 255 / { q }
  v 255 s 255 f - * 255 / - * 255 / { t }
  reg 0 = if v t p exit then
  reg 1 = if q v p exit then
  reg 2 = if p v t exit then
  reg 3 = if p q v exit then
  reg 4 = if t p v exit then
  v p q ;
: rgb>hsv ( r g b -- h s v )
  { r g b }
  r g max b max { mx }
  r g min b min { mn }
  mx mn - { d }
  0 { h }
  d 0<> if
    mx r = if g b - 60 * d / to h
    else mx g = if b r - 60 * d / 120 + to h
    else r g - 60 * d / 240 + to h then then
    h 0< if h 360 + to h then
  then
  h   mx 0= if 0 else d 255 * mx / then   mx ;
: rgb-pack ( r g b -- $rrggbb ) { r g b } r 16 lshift g 8 lshift or b or ;
: pick-cur ( -- $rrggbb ) pick-on swatch-col ;
: pick-apply ( -- )
  ph ps pv hsv>rgb rgb-pack
  pick-on swatch-put   -1 to dirty ;
: pick-start ( n -- )   ( 1 text color, 2 background )
  to pick-on   pick-cur rgb-split rgb>hsv to pv to ps to ph   -1 to dirty ;
' pick-start is pick-open
: pick-close ( -- )   0 to pick-on  0 to pick-drag  -1 to dirty  save-ini ;
( geometry, in pixels: qs side of the square, qc size of one of its 24 cells )
: pick-geom ( -- )
  con-ch 9 * 24 / 2 max to qc   qc 24 * to qs   con-ch 2/ to qg
  2 m-x  ow qs qg 2* + - min  0 max to qx   bar-h to qy ;
: pick-w ( -- n ) qs qg 2* + ;
: pick-h ( -- n ) qg 5 * con-ch 3 * + qs + ;
: sq-x ( -- n ) qx qg + ;
: sq-y ( -- n ) qy qg 2* + con-ch + ;
: hue-y ( -- n ) sq-y qs + qg + ;
: pick-inside ( x y -- f )   qy - swap qx - swap   pick-h u< swap pick-w u< and ;
: pick-sv ( x y -- )
  sq-y - 0 max qs 1- min   255 qs 1- */ 255 swap - to pv
  sq-x - 0 max qs 1- min   255 qs 1- */ to ps   pick-apply ;
: pick-hue ( x -- )   sq-x - 0 max qs 1- min   359 qs 1- */ to ph   pick-apply ;
: pick-click ( -- )
  pick-geom
  ev-x ev-y pick-inside 0= if pick-close exit then
  ev-x sq-x >= ev-x sq-x qs + < and ev-y sq-y >= and ev-y sq-y qs + < and if
    1 to pick-drag ev-x ev-y pick-sv exit then
  ev-x sq-x >= ev-x sq-x qs + < and ev-y hue-y >= and ev-y hue-y con-ch + < and if
    2 to pick-drag ev-x pick-hue then ;
: pick-move ( -- )
  pick-geom
  pick-drag 1 = if ev-x ev-y pick-sv exit then
  ev-x pick-hue ;
: draw-picker ( -- )
  pick-on 0= if exit then
  pick-geom
  qx qy pick-w pick-h 4 menu-lift cbox
  menu-tint
  pick-on pick-title  sq-x qy qg + draw-text
  24 0 do
    24 0 do
      ph  i 255 * 23 /  255 j 255 * 23 / -  hsv>rgb rgb
      sq-x i qc * +  sq-y j qc * +  qc qc box
    loop
  loop
  48 0 do
    i 359 * 47 /  255 255 hsv>rgb rgb
    sq-x i qs * 48 / +  hue-y  qs 48 / 1+  con-ch box
  loop
  255 255 255 rgb   sq-x ps qs 1- * 255 / + 4 -   sq-y 255 pv - qs 1- * 255 / + 4 -   9 9 frame
  0 0 0 rgb   sq-x ps qs 1- * 255 / + 3 -   sq-y 255 pv - qs 1- * 255 / + 3 -   7 7 frame
  255 255 255 rgb   sq-x ph qs 1- * 359 / + 1-   hue-y 1-   3 con-ch 2 + box
  pick-cur color   sq-x  hue-y con-ch + qg +  con-cw 3 *  con-ch box
  menu-tint
  [char] # lbuf c!  pick-cur hex6 lbuf 1+ swap cmove   lbuf 7
  sq-x con-cw 4 * +  hue-y con-ch + qg +  draw-text ;

( ---- Drawing ---- )
0 value blink
: attr@ ( x y -- a )   attr-addr sl@ ;
: idx-color ( field default -- $rrggbb )   over 0= if nip exit then  drop 1- xterm>rgb ;
: attr-colors ( a -- fg bg )   \ the colors of a cell: foreground and background
  { a }
  a $1ff and fg-col idx-color { f }
  a 9 rshift $1ff and bg-col idx-color { b }
  a $80000 and if
    a $1ff and
    dup 0= if drop $ffffff to f else dup 8 <= if 1- 8 + xterm>rgb to f else drop then then
  then
  a $100000 and if f b 50 mix to f then
  a $40000 and if f b to f to b then
  f b ;
0 value view-t   0 value cc   0 value ca   0 value cell-f   0 value cell-b   -1 value tint-a
: draw-cell ( col row -- )
  { col row }
  col row view-t + grid sl@ to cc
  col row view-t + attr@ to ca
  col con-cw * margin +  row con-ch * top-px + margin + { px py }
  ca tint-a <> if
    ca attr-colors to cell-b to cell-f
    ca to tint-a  cell-f rgb-split glyph-tint
  then
  cell-b bg-col <> if cell-b color px py con-cw con-ch box then
  ca $200000 and if cell-f color px py con-ch + 2 - con-cw 1 box then
  cc 32 > if cc px py glyph-at then ;
( ---- Graphics under the text: after `graphic`, the drawing words work at the prompt ---- )
\ A texture of 640x480 receives the drawing (the renderer targets it while the program runs);
\ the console draws it first, a whole number of times its size, then the text over it: the
\ cells with the default background let it show. cls clears it, flip draws the window at once.
\ The renderer targets the window again while the console reads events: with a target set
\ SDL_GetRendererOutputSize gives the size of the texture, and on Haiku a resize (handled
\ in another thread) would use OpenGL from there and stop the program.
0 value gfx-tex
0 value gfx-idle   \ -1 while the console reads events, the target given back to the window
0 value gzoom      \ what graphic-zoom asked for, 0 is automatic
create gp 4 cells allot
: pen-save ( -- ) pen-r gp !  pen-g gp 8 + !  pen-b gp 16 + !  pen-a gp 24 + ! ;
: pen-back ( -- ) gp @ gp 8 + @ gp 16 + @ gp 24 + @ rgba ;
: gfx-bind ( -- ) renderer gfx-tex SDL_SetRenderTarget drop ;
-1 value gpaper   \ the color cls gives the drawing (graphic-paper), -1 for transparent
: gfx-clear ( -- )
  pen-save  gpaper 0< if 0 0 0 0 rgba else gpaper color then
  renderer SDL_RenderClear drop  pen-back ;
: gfx-off ( -- )
  gfx-tex if
    renderer 0 SDL_SetRenderTarget drop
    gfx-tex SDL_DestroyTexture drop  0 to gfx-tex
  then ;
: gfx-release ( -- )
  gfx-tex if pen-save  renderer 0 SDL_SetRenderTarget drop  -1 to gfx-idle then ;
: gfx-take ( -- )
  gfx-idle if 0 to gfx-idle  gfx-tex if gfx-bind then  pen-back then ;
0 value gw   0 value gh   0 value av   640 value gtw   480 value gth
: gfx-show ( -- )   ( the layer, under the text: its 0 0 is the top left of the text area )
  gfx-tex if
    oh top-px - margin 2* - to av   ow margin 2* - to gw
    gzoom dup 0= if drop gw gtw / av gth / min then
    dup 0> if dup gth * to gh  gtw * to gw   ( sharp: a whole number of times )
    else drop   ( the window is smaller than the drawing: shrunk, in proportion )
      gw gth * gtw / to gh
      gh av > if av to gh  av gtw * gth / to gw then
    then
    margin top-px margin +  gw gh rect rect-at!
    renderer gfx-tex 0 rect SDL_RenderCopy drop
  then ;

( ---- A picture in the text: the logo that info shows ---- )
\ The logo of Lugforth, 96x96, 1 for black: from the PNG with the image words (sdl2-image)
\ when SDL2_image and the file are there, else from these bits. It is drawn at a line of
\ the grid, which scrolls with the text: pic-row is its line (con-scroll moves it up).
: logo-nib ( c -- n ) dup [char] 9 > if 7 - then [char] 0 - ;
: hex-row ( "hex" -- )   \ the next word, in hex, as bytes
  parse-name 2/ 0 ?do dup i 2* + c@ logo-nib 4 lshift  over i 2* + 1+ c@ logo-nib or c, loop drop ;
create logo-bits
( logo: tools/make_logos.fs writes these rows from docs/images/lugforth_logo.png: black, then transparent )
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 0000000001FFFF0000000000
hex-row 000000000F8000F000000000
hex-row 000000007800000F00000000
hex-row 00000003C000000080000000
hex-row 0000001E0000000000000000
hex-row 0000007E0000000010000000
hex-row 000000F00000000000000000
hex-row 000003C00000000003000000
hex-row 00000F800000000000C00000
hex-row 00001C000000000480E00000
hex-row 00003C03D2FFFFF240700000
hex-row 000070000000000120380000
hex-row 0000F003D2FFFFF2401C0000
hex-row 0001C00004000004800E0000
hex-row 0003C0000000000000070000
hex-row 000700000000000000038000
hex-row 000E0000000000000003C000
hex-row 000C0003F80000000000C000
hex-row 001C0001F000000000006000
hex-row 00380000E000000000003000
hex-row 00700000E000001F80003000
hex-row 00600000E01F3E33E0001800
hex-row 00E00000E00E1C61C0001800
hex-row 00C00000E0061C61C0000C00
hex-row 01800000E0061C61C0000C00
hex-row 01800000E0261C3380000600
hex-row 01800000E0661C3F00000600
hex-row 03000001F1C63C6000000300
hex-row 03000003FFC3EE7F80000300
hex-row 0200000000000060C0000300
hex-row 06000000000000C040000180
hex-row 06000000000000E0C0000180
hex-row 04000000000000E1C0000180
hex-row 040001FFC000007F000000C0
hex-row 0C0000F0E0000000000000C0
hex-row 0C00007060000010F00000C0
hex-row 080000700000003070000040
hex-row 0800007103C1ECFE70000060
hex-row 080000730E70FE7077000060
hex-row 0800007F1C38E2707B800060
hex-row 08000071381CE07071C00060
hex-row 18000070381CE07071C00060
hex-row 18000070381CE07071C00020
hex-row 180000701C38E07371C00020
hex-row 180000F00E70E07E73C00020
hex-row 180001F803C1F83CFBE00020
hex-row 180000000000000000000020
hex-row 180000000000000000000060
hex-row 080000000000000000000060
hex-row 0800000000000000C0000060
hex-row 0C000000000000073C000060
hex-row 0C00003F0000003C03E00060
hex-row 040001E1E00001C0003800C0
hex-row 060006001C000380007800C0
hex-row 06003C000780027C07F800C0
hex-row 02007000078002070FF00180
hex-row 03004F001F800181FF980180
hex-row 010041C0FF0003F03C380380
hex-row 0180307FF100027E39F00300
hex-row 00C07C07C7800207E3980700
hex-row 00C047879F8001C0FF380600
hex-row 006041F63F0003F83C780E00
hex-row 0060701CF100023FA1F01C00
hex-row 00703C07E3800201EF981C00
hex-row 00304F878F8001E03C383800
hex-row 003840F63E00027E39F83000
hex-row 001C701CFC00021FE7E07000
hex-row 000C1807F00003C1FF806000
hex-row 00060F07E00000303E00C000
hex-row 000700F70000000FB8018000
hex-row 0003801E00000000F0038000
hex-row 0001C0000000000000070000
hex-row 0000E00000000000000E0000
hex-row 0000700000000000001C0000
hex-row 000038000000000000380000
hex-row 00001C000000000000700000
hex-row 00000E000000000001E00000
hex-row 000003800000000003800000
hex-row 000000C0000000001F000000
hex-row 00000030000000007C000000
hex-row 0000000800000000E0000000
hex-row 0000000700000003C0000000
hex-row 000000006000001E00000000
hex-row 000000000F0003F000000000
hex-row 0000000000FFFF0000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
hex-row 000000000000000000000000
create logo-outs
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFE0000FFFFFFFFFF
hex-row FFFFFFFFF000000FFFFFFFFF
hex-row FFFFFFFF80000000FFFFFFFF
hex-row FFFFFFFC000000007FFFFFFF
hex-row FFFFFFE0000000003FFFFFFF
hex-row FFFFFF80000000000FFFFFFF
hex-row FFFFFF000000000007FFFFFF
hex-row FFFFFC000000000000FFFFFF
hex-row FFFFF00000000000003FFFFF
hex-row FFFFE00000000000001FFFFF
hex-row FFFFC00000000000000FFFFF
hex-row FFFF8000000000000007FFFF
hex-row FFFF0000000000000003FFFF
hex-row FFFE0000000000000001FFFF
hex-row FFFC0000000000000000FFFF
hex-row FFF800000000000000007FFF
hex-row FFF000000000000000003FFF
hex-row FFF000000000000000003FFF
hex-row FFE000000000000000001FFF
hex-row FFC000000000000000000FFF
hex-row FF8000000000000000000FFF
hex-row FF80000000000000000007FF
hex-row FF00000000000000000007FF
hex-row FF00000000000000000003FF
hex-row FE00000000000000000003FF
hex-row FE00000000000000000001FF
hex-row FE00000000000000000001FF
hex-row FC00000000000000000000FF
hex-row FC00000000000000000000FF
hex-row FC00000000000000000000FF
hex-row F8000000000000000000007F
hex-row F8000000000000000000007F
hex-row F8000000000000000000007F
hex-row F8000000000000000000003F
hex-row F0000000000000000000003F
hex-row F0000000000000000000003F
hex-row F0000000000000000000003F
hex-row F0000000000000000000001F
hex-row F0000000000000000000001F
hex-row F0000000000000000000001F
hex-row F0000000000000000000001F
hex-row E0000000000000000000001F
hex-row E0000000000000000000001F
hex-row E0000000000000000000001F
hex-row E0000000000000000000001F
hex-row E0000000000000000000001F
hex-row E0000000000000000000001F
hex-row E0000000000000000000001F
hex-row F0000000000000000000001F
hex-row F0000000000000000000001F
hex-row F0000000000000000000001F
hex-row F0000000000000000000001F
hex-row F8000000000000000000003F
hex-row F8000000000000000000003F
hex-row F8000000000000000000003F
hex-row FC000000000000000000007F
hex-row FC000000000000000000007F
hex-row FE000000000000000000007F
hex-row FE00000000000000000000FF
hex-row FF00000000000000000000FF
hex-row FF00000000000000000001FF
hex-row FF80000000000000000001FF
hex-row FF80000000000000000003FF
hex-row FF80000000000000000003FF
hex-row FFC0000000000000000007FF
hex-row FFC000000000000000000FFF
hex-row FFE000000000000000000FFF
hex-row FFF000000000000000001FFF
hex-row FFF800000000000000003FFF
hex-row FFF800000000000000007FFF
hex-row FFFC00000000000000007FFF
hex-row FFFE0000000000000000FFFF
hex-row FFFF0000000000000001FFFF
hex-row FFFF8000000000000003FFFF
hex-row FFFFC000000000000007FFFF
hex-row FFFFE00000000000000FFFFF
hex-row FFFFF00000000000001FFFFF
hex-row FFFFFC0000000000007FFFFF
hex-row FFFFFF000000000000FFFFFF
hex-row FFFFFFC00000000003FFFFFF
hex-row FFFFFFF0000000001FFFFFFF
hex-row FFFFFFF8000000003FFFFFFF
hex-row FFFFFFFF80000001FFFFFFFF
hex-row FFFFFFFFF000000FFFFFFFFF
hex-row FFFFFFFFFF0000FFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
hex-row FFFFFFFFFFFFFFFFFFFFFFFF
( end of the logo )
: bit-in? ( x y a -- f ) >r 12 * over 3 rshift + r> + c@  128 rot 7 and rshift and 0<> ;
: logo-bit? ( x y -- f ) logo-bits bit-in? ;   ( black )
: logo-out? ( x y -- f ) logo-outs bit-in? ;   ( transparent, around the circle )
: logo-pixels { buf -- }
  96 0 do 96 0 do
    i j logo-bit? if $ff000000 else i j logo-out? if 0 else $ffffffff then then
    buf j 96 * i + 4 * + l!
  loop loop ;
: logo-bitmap ( -- tex or 0 )
  renderer SDL_PIXELFORMAT_ARGB8888 0 96 96 SDL_CreateTexture
  dup if dup SDL_BLENDMODE_BLEND SDL_SetTextureBlendMode drop
     96 96 * 4 * allocate throw  dup logo-pixels
     over 0 2 pick 384 SDL_UpdateTexture drop  free drop then ;
: logo-try ( a n -- tex or 0 ) s" also gfx try-image" evaluate ;
: logo-try-all ( a n -- tex or 0 ) ['] logo-try with-layers ;
: logo-file ( a n -- tex or 0 ) ['] logo-try-all order-keep ;
: logo-image-words ( -- ) s" sdl2-image" ['] evaluate with-layers ;
: logo-image-words? ( -- f ) s" DEFINED? sdl2-image" ['] evaluate with-layers ;   ( not on Windows )
: logo-png0 ( -- tex or 0 )   \ $LUGFORTH_LOGO, the current folder, the top of the sources
  logo-image-words? 0= if 0 exit then
  ['] logo-image-words order-keep
  z" LUGFORTH_LOGO" c-getenv ?dup if z>s logo-file ?dup if exit then then
  s" lugforth_logo.png" logo-file ?dup if exit then
  s" docs/images/lugforth_logo.png" logo-file ;
: logo-png ( -- tex or 0 ) ['] logo-png0 catch if 0 then ;
0 value pic-tex   -1 value pic-gen
: logo-tex ( -- tex or 0 )   \ loaded once for each window
  pic-gen con-gen <> if 0 to pic-tex then
  pic-tex 0= if logo-png ?dup 0= if logo-bitmap then to pic-tex  con-gen to pic-gen then
  pic-tex ;
create name-bits 1120 allot
: name-feed ( a n -- )   \ base64 into name-bits
  0 ?do
    dup i + c@ b64v dup 0< if drop else
      bacc 6 lshift or $ffffff and to bacc   6 +to bbits
      bbits 8 >= if
        -8 +to bbits   bout 1120 < if bacc bbits rshift 255 and name-bits bout + c! then   1 +to bout
      then
    then
  loop drop ;
( logo_name.png, 110x80, 1 bit a pixel, 14 bytes a row, white letters on a transparent ground: no file, no SDL2_image )
: name-decode ( -- )
  0 to bacc   0 to bbits   0 to bout
  s" AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAMMAAAAAAAAAAAAAAAAAwwA" name-feed
  s" AAAAAP8wz//////wwwAAAAAA/zDP//////DDAAAAAAAAAAAAAAAAADDAAAAAAAAAAAAAAAAA" name-feed
  s" MMAAAAAA/zDP//////DDAAAAAAD/MM//////8MMAAAAAAAADAAAAAAADDAAAAAAAAAMAAAAA" name-feed
  s" AAMMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" name-feed
  s" AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD//AAAAAAAAAAAAAAAAP/8" name-feed
  s" AAAAAAAAAAAAAAAAP/AAAAAAAAAAAAAAAAA/8AAAAAAAAAAAAAAAAA/AAAAAAAAAAAAAAAAA" name-feed
  s" D8AAAAAAAAAAAAAAAAAPwAAAAAAAP/wAAAAAAA/AAAAAAAA//AAAAAAAD8AAP/D/wPD/wAAA" name-feed
  s" AAAPwAA/8P/A8P/AAAAAAA/AAA/APwPAPwAAAAAAD8AAD8A/A8A/AAAAAAAPwAADwD8DwD8A" name-feed
  s" AAAAAA/AAAPAPwPAPwAAAAAAD8AAA8A/A8A/AAAAAAAPwAADwD8DwD8AAAAAAA/AAMPAPwDw" name-feed
  s" /AAAAAAAD8AAw8A/APD8AAAAAAAPwAPDwD8A//AAAAAAAA/AA8PAPwD/8AAAAAAAP/A/A8D/" name-feed
  s" A8AAAAAAAAA/8D8DwP8DwAAAAAAAAP///wD/z8P//AAAAAAA////AP/Pw//8AAAAAAAAAAAA" name-feed
  s" AAADwA8AAAAAAAAAAAAAAAPADwAAAAAAAAAAAAAADwADAAAAAAAAAAAAAAAPAAMAAAAAAAAA" name-feed
  s" AAAAAA/ADwAAAAAAAAAAAAAAD8APAAAAAAAAAAAAAAAPwD8AAAAAAAAAAAAAAA/APwAAAD//" name-feed
  s" /wAAAAAAA//wAAAAP///AAAAAAAD//AAAAAP8A/AAAAAAAAAAAAAAA/wD8AAAAAAAAAAAAAA" name-feed
  s" A/ADwAAAAAAAMA/wAAAD8APAAAAAAAAwD/AAAAPwAAAAAAAAAPAD8AAAA/AAAAAAAAAA8APw" name-feed
  s" AAAD8DAA/wA/zw//w/AAAAPwMAD/AD/PD//D8AAAA/DwD8PwD//D8APz8AAD8PAPw/AP/8Pw" name-feed
  s" A/PwAAP/8D8A/A/Aw/AD/PwAA//wPwD8D8DD8AP8/AAD8DD8AD8PwAPwA/A/AAPwMPwAPw/A" name-feed
  s" A/AD8D8AA/AA/AA/D8AD8APwPwAD8AD8AD8PwAPwA/A/AAPwAPwAPw/AA/AD8D8AA/AA/AA/" name-feed
  s" D8AD8APwPwAD8AA/APwPwAPw8/A/AAPwAD8A/A/AA/Dz8D8AD/AAD8PwD8AD/8Pw/wAP8AAP" name-feed
  s" w/APwAP/w/D/AD/8AAD/AD/8AP8P/P/AP/wAAP8AP/wA/w/8/8AAAAAAAAAAAAAAAAAAAAAA" name-feed
  s" AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==" name-feed
  ;
: name-pixels { buf -- }
  80 0 do 110 0 do
    name-bits j 14 * + i 3 rshift + c@  128 i 7 and rshift and if $ffffffff else 0 then
    buf j 110 * i + 4 * + l!
  loop loop ;
: name-png0 ( -- tex )
  renderer SDL_PIXELFORMAT_ARGB8888 0 110 80 SDL_CreateTexture
  dup if
    dup SDL_BLENDMODE_BLEND SDL_SetTextureBlendMode drop
    name-decode
    110 80 * 4 * allocate throw  dup name-pixels
    over 0 2 pick 440 SDL_UpdateTexture drop  free drop then ;
0 value name-tex   -1 value name-gen
: name-tex? ( -- tex or 0 )   \ made once for each window
  name-gen con-gen <> if 0 to name-tex then
  name-tex 0= name-gen con-gen <> and if name-png0 to name-tex  con-gen to name-gen then
  name-tex ;
: logo-w ( -- n ) name-tex? if bar-h 110 * 80 / else 0 then ;
: draw-bar-logo ( -- )
  name-tex? ?dup 0= if exit then { t }
  0 0 bar-h 110 * 80 / bar-h rect rect-at!
  renderer t 0 rect SDL_RenderCopy drop ;
' logo-w is bar-lw
' draw-bar-logo is bar-logo
: pic-scale ( -- n ) con-ch 6 * 48 + 96 / 1 max ;   ( the logo about 6 lines high, a whole number of times )
: pic-place ( -- )   \ the logo at the start of the next line, and blank lines for it
  action-of type ['] con-type <> if exit then
  logo-tex 0= if exit then
  cx if con-nl then  cy to pic-row  -1 to pic-on
  pic-scale 96 * con-ch 1- + con-ch / to pic-rows
  pic-rows 0 ?do con-nl loop ;
: pic-draw { top v -- }
  pic-on pic-tex and 0= if exit then
  pic-row top - dup v < over pic-rows + 0> and if
    con-ch * top-px + margin +  margin swap  pic-scale 96 * dup  rect rect-at!
    renderer pic-tex 0 rect SDL_RenderCopy drop
  else drop then ;

: invert-mode ( -- n )   \ dst = 1 - dst when a white box is drawn with it
  8 4 1 2 1 1 SDL_ComposeCustomBlendMode ;
: invert-frame ( -- )
  renderer invert-mode SDL_SetRenderDrawBlendMode if exit then   \ a renderer without custom modes: left as it is
  255 255 255 255 rgba  0 0 ow oh box
  renderer SDL_BLENDMODE_BLEND SDL_SetRenderDrawBlendMode drop ;
: con-draw0 ( -- )
  bg-col color cls  gfx-show
  fg-col rgb-split glyph-tint
  vis view-top { v top }
  top to view-t   -1 to tint-a
  top v draw-sel
  v 0 ?do
    con-cols 0 ?do  i j draw-cell  loop
  loop
  top v pic-draw
  blink back 0= and if
    fg-col rgb-split 150 rgba
    cx con-cw * margin +  cy top - con-ch * top-px + margin + con-ch 3 / 2* +  con-cw  con-ch 3 /  box
  then
  menu-on if bar-open if draw-bar then hb-hidden 0= if draw-hb then draw-drop draw-picker draw-help then
  inverted if invert-frame then
  host-flip if host-flip execute else renderer SDL_RenderPresent drop then   ( a host shows it: ui_desktop.fs )
  0 to dirty ;

: con-draw ( -- )
  gfx-tex gfx-idle 0= and if
    pen-save  renderer 0 SDL_SetRenderTarget drop
    con-draw0
    gfx-bind  pen-back
  else con-draw0 then ;

: graphic-on ( -- )   ( 0 0 100 100 line, drawn at once in the console window )
  con-renderer 0= renderer con-renderer <> or if
    s" graphic needs the console window: lugforth --gui" type cr exit then
  gfx-tex 0= if
    renderer SDL_PIXELFORMAT_ARGB8888 2 gtw gth SDL_CreateTexture to gfx-tex
    gfx-tex 0= if sdl-error type cr exit then
    gfx-tex SDL_BLENDMODE_BLEND SDL_SetTextureBlendMode drop
    gfx-bind  gfx-clear
  then
  gtw to width  gth to height  fg-col color  -1 to dirty ;
: graphic-size ( w h -- )   ( the drawing area, in pixels: 640 480 by default, up to 4096 )
  4096 min 16 max to gth  4096 min 16 max to gtw
  gfx-off  graphic-on ;
: graphic-zoom ( n -- )   ( shows the drawing n times its size, 0 for as many times as fits )
  0 max 16 min to gzoom  -1 to dirty ;
\ Colors as in the BASIC of the Thomson TO7 (SCREEN 7,4: white on blue): a number from 0
\ to 15 is a color of ink (0 black 1 red 2 green 3 yellow 4 blue 5 magenta 6 cyan 7 white),
\ any other is $rrggbb, and -1 keeps the color as it is.
: ink-color ( n -- $rrggbb ) dup 0 16 within if cells ink-table + @ then ;
: graphic-paper ( color -- )   ( the color cls gives the drawing, -1 for transparent: the default )
  dup 0< if drop -1 else ink-color then to gpaper ;
: console-colors ( fg bg -- )   ( text and background of the console window: 7 4 console-colors )
  dup 0< if drop else ink-color to bg-col then
  dup 0< if drop else ink-color to fg-col then
  -1 to dirty  save-ini ;
: cls ( -- ) gfx-tex if gfx-clear else cls then ;
: flip ( -- ) gfx-tex if con-draw else flip then ;

( ---- Keys and mouse ---- )
: q-csi ( c -- )   27 q-push [char] [ q-push q-push ;
: ctrl-key ( sym -- f )   \ Ctrl and a key: text size, paste, and the control codes
  dup [char] + = over [char] = = or over $40000057 = or if drop 1 font-step -1 exit then
  dup [char] - = over $40000056 = or if drop -1 font-step -1 exit then
  dup [char] 0 = over $40000062 = or if drop font-auto -1 exit then
  dup [char] v = if drop paste -1 exit then
  dup [char] c = shift? and if drop sel-copy -1 exit then
  dup [char] a >= over [char] z <= and shift? 0= and if 96 - q-push -1 exit then
  drop 0 ;
0 value ctrl-cmd   \ a Ctrl key was taken as a command: the text event that follows is dropped
also internals
: at-prompt? ( -- f ) le-reading @ ;
previous
: con-key-event ( sym -- )
  help-open if drop 0 to help-open -1 to dirty exit then
  pick-on if drop pick-close exit then
  dup fs-key? if drop fs-toggle exit then
  ctrl? if dup ctrl-key if drop -1 to ctrl-cmd exit then then
  dup $0d = over $40000058 = or if drop 13 q-push exit then
  dup 8 = over 9 = or over 27 = or if q-push exit then
  dup $7f = if drop 27 q-push [char] [ q-push [char] 3 q-push [char] ~ q-push exit then
  dup $40000052 = if drop [char] A q-csi exit then
  dup $40000051 = if drop [char] B q-csi exit then
  dup $4000004f = if drop [char] C q-csi exit then
  dup $40000050 = if drop [char] D q-csi exit then
  dup $4000004a = if drop [char] H q-csi exit then
  dup $4000004d = if drop [char] F q-csi exit then
  ( PageUp and PageDown scroll back at the prompt; a program reading keys, such as ed, gets them )
  dup $4000004b = if drop at-prompt? if con-rows 1- scroll-by else [char] 5 q-csi [char] ~ q-push then exit then
  dup $4000004e = if drop at-prompt? if con-rows 1- negate scroll-by else [char] 6 q-csi [char] ~ q-push then exit then
  dup $40000043 = if drop menu-on if bar-toggle then exit then   ( F10 )
  dup $40000044 = if drop -1 font-step exit then   ( F11 )
  dup $40000045 = if drop 1 font-step exit then    ( F12 )
  drop ;

: mouse>cell ( x y -- idx )
  top-px - margin - con-ch / 0 max view-top +
  swap margin - con-cw / 0 max con-cols 1- min
  swap max-cols * + ;
: mouse-down ( -- )
  help-open if 0 to help-open -1 to dirty exit then
  pick-on if pick-click exit then
  ev 16 + c@ 3 = if   ( right click: on the button, hide it or show it again; on the open bar, close it )
    ev-x ev-y hb-hit if hb-toggle exit then
    bar-open if ev-y bar-h < if bar-toggle then then exit then
  ev-x ev-y hb-hit hb-hidden 0= and if bar-toggle exit then
  ev-y bar-h < if
    ev-x m-at to menu-clicked
    menu-clicked menu-open = if close-menu exit then
    menu-clicked 0= ex-window and if close-menu ex-launcher dup if ex-open exit then 2drop then
    menu-clicked 0< 0= if menu-clicked open-menu else close-menu then exit
  then
  menu-open 0< 0= if
    ev-x ev-y drop-hit dup 0< 0= if run-entry close-menu exit then drop
    close-menu exit
  then
  ev 16 + c@ 2 = if paste-primary exit then
  ev 16 + c@ 1 <> if exit then
  ev-x ev-y mouse>cell dup to sel-a to sel-b  0 to sel-on  -1 to dragging  -1 to dirty ;
: mouse-up ( -- )
  pick-drag if 0 to pick-drag save-ini exit then
  dragging if 0 to dragging  sel-on if sel-copy then  -1 to dirty then ;
: mouse-move ( -- )
  pick-drag if pick-move exit then
  menu-open 0< 0= if
    ev-x ev-y drop-hit to hover  -1 to dirty
    ev-y bar-h < if
      ev-x m-at dup 0< 0= over menu-open <> and  over 0= ex-window and 0= and
      if open-menu else drop then
    then
    exit then
  dragging if ev-x ev-y mouse>cell to sel-b  sel-a sel-b <> to sel-on  -1 to dirty then ;
: wheel-event ( -- )
  ev 20 + sl@ dup 0= if drop exit then
  menu-open 0< 0= if negate 3 * drop-scroll exit then
  SDL_GetModState to kmod
  ctrl? if font-step exit then
  3 * scroll-by ;
: mouse-event ( type -- )
  dup $401 = if drop mouse-down exit then
  dup $402 = if drop mouse-up exit then
  dup $400 = if drop mouse-move exit then
  drop wheel-event ;

0 value ctrl-next   \ set by the Ctrl button of the Android app (F9): the next letter is a control code
: con-event ( -- )
  ev-type
  dup SDL_QUIT = if drop bye exit then
  dup SDL_TEXTINPUT = if
    drop help-open if 0 to help-open -1 to dirty then
    pick-on if pick-close exit then
    ctrl-next if
      ev 12 + c@ 32 or dup [char] a >= over [char] z <= and
      if 96 - q-push 0 to ctrl-next exit then drop 0 to ctrl-next then
    ctrl-cmd if exit then   ( Ctrl and a key that was a command, such as + or -: no text )
    ev 12 + begin dup c@ dup while q-push 1+ repeat 2drop exit then
  dup SDL_KEYDOWN = if
    drop ev 24 + sl@ to kmod  ev 20 + sl@
    dup $40000042 = if drop ctrl-next 0= to ctrl-next exit then
    ctrl-next if 0 to ctrl-next dup [char] a >= over [char] z <= and
      if 96 - q-push exit then then
    con-key-event exit then
  dup $400 >= over $403 <= and if
    menu-on if mouse-event exit then
    $401 = if SDL_StartTextInput drop -1 to dirty then exit then
  dup $200 = if   ( window resized or turned )
    drop ev 12 + c@ dup 5 = swap 6 = or if relayout then exit then
  drop ;
: con-pump ( -- )   ( a host gives its keys and mouse as SDL events first )
  host-events if host-events execute then
  begin ev SDL_PollEvent sign-extend while con-event repeat  0 to ctrl-cmd ;

: con-form ( -- rows cols )   con-rows con-cols ;
also termios
: set-form-hook ( -- )   ['] con-form to form-hook ;
previous
: con-open ( -- )
  1 to zoom   0 to auto-size   ( a program that ran before may have left zoom at 3 )
  menu-on if 1024 640 else 960 540 then screen
  renderer 0= if -1 throw then
  menu-on if s" Lugforth" title then
  window-handle SDL_RestoreWindow drop   ( lugforth-gui.bat starts minimized on Windows )
  renderer 0 0 SDL_RenderSetLogicalSize drop
  renderer osize osize 4 + SDL_GetRendererOutputSize drop
  con-cols 0= if con-clear then
  1 +to con-gen   0 to last-built
  con-layout
  renderer to con-renderer
  set-form-hook
  SDL_StartTextInput drop
  -1 to dirty ;
\ A screen typed at the prompt (not by a program loaded with include or from the
\ menu) is still open when the console wants the keyboard back: its window would be
\ covered by the text at once, so it becomes the drawing layer of the console, at
\ its size (graphic-size), and the drawing words typed next show under the text.
0 value scr-typed   \ -1 after a screen typed at the prompt
: con-ensure ( -- )
  renderer con-renderer = renderer 0<> and if exit then
  renderer 0<> scr-typed and  width height  0 to scr-typed
  con-open
  rot if graphic-size else 2drop then ;

0 value last-blink
: blink-tick ( -- )   ticks 500 / 1 and blink <> if blink 1 xor to blink -1 to dirty then ;
: con-key ( -- c )
  con-ensure
  gfx-tex if -1 to dirty then
  gfx-release
  begin
    con-pump
    q-any? if 0 to back gfx-take q-pop exit then
    blink-tick
    dirty if con-draw then
    10 SDL_Delay drop
  again ;
: con-key? ( -- f )   ( a program that polls, as writhdeck does, still sees its output )
  renderer con-renderer = renderer 0<> and if
    gfx-release  con-pump blink-tick dirty if con-draw then  gfx-take  q-any? else 0 then ;

also internals
: con-place ( -- cols col ) con-cols cx con-cols min ;
: le-on ( -- )   ( line editing even though stdin is no terminal; it knows where the rows wrap )
  -1 le-force !  ['] con-place le-place ! ;
previous

: console ( -- )
  con-ensure   le-on
  ['] con-type is type   ['] con-key is key   ['] con-key? is key? ;

( A program opening its own screen does not want the keyboard )
: keys-clear ( -- )   \ a game that quits on a key leaves it down: its key up went to the console window
  keys 256 erase   scans 512 erase   0 to tq-r   0 to tq-w   0 to last-key ;
: screen ( w h -- )   ( the console window goes: a new renderer may have the same address )
  gfx-off SDL_StopTextInput drop keys-clear  source-id 0= to scr-typed  0 to con-renderer  screen ;

( ---- The desktop: menu bar, and a TrueType font when there is one ---- )
( The font code is loaded when asked: it needs SDL_ttf, which a machine may lack. )
: ttf-code ( -- ) gui-ttf-src eval-copy ;

: smooth-font ( -- )   ( TrueType if SDL_ttf and a font are there, else the bitmap stays )
  ['] ttf-code catch if sdl-error 2drop then ;
: ini-apply ( -- )   hrel builtin? or if ini-size to user-size then ;
: desktop ( -- )   -1 to menu-on  0 to bar-open  ini-load  smooth-font  ini-apply ;
\ info and help show the logo above their text, in the console window
: info ( -- ) pic-place info ;
: help ( -- ) pic-place help ;

also forth definitions
[defined] apps [if]   also apps definitions previous   [then]
: graphic ( -- )   \ the drawing words at the prompt, in the console window (sdl2 is loaded too)
  sdl2  s" graphic-on" ['] evaluate with-layers ;
: gfx ( -- )   \ typed at the prompt, the drawing layer too: else the console hides what is drawn
  gfx  source-id 0= if s" graphic-on" ['] evaluate with-layers then ;
: console-colors ( fg bg -- )   \ text and background of the console window: 7 4 console-colors
  console-colors ;
: sound ( -- )   \ the sound words at the prompt: 440 300 beep, s" c d e" play (sdl2 is loaded too)
  sdl2  s" audio-open" ['] evaluate with-layers ;
previous sdl2 definitions

previous
| ;

\ Compiles the console window code (gui-src) if it is not yet.
: gui-load ( -- )   sdl2 gui-src eval-copy ;

also posix
\ True when standard input is a terminal (then the console window is not needed).
: gui-tty? ( -- f )   stdin isatty ;
previous

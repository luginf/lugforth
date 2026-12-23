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

( Tests of cardputer.fs: a pretend ST7789 reads the bytes that lcd-send gets, and keeps )
( the picture in memory, as the controller would with the window of lcd-window )

also cardputer

65000 allocate throw constant mk-fb
variable mk-cmd   variable mk-n   create mk-args 8 allot
variable mk-x   variable mk-y   variable mk-x0   variable mk-x1   variable mk-y0   variable mk-y1
variable mk-hi   variable mk-half
: mk-pair ( i -- n ) 2* mk-args + dup c@ 8 lshift swap 1+ c@ or ;
: mk-pixel ( b -- )
  mk-half @ 0= if mk-hi !  -1 mk-half ! exit then
  0 mk-half !
  mk-hi @ 8 lshift or   ( the pixel )
  mk-y @ 240 * mk-x @ + 2* mk-fb +  over 8 rshift over c!  1+ swap 255 and swap c!
  1 mk-x +!  mk-x @ mk-x1 @ > if mk-x0 @ mk-x !  1 mk-y +! then ;
: mk-byte ( b -- )
  lcd-dcv @ 0= if mk-cmd !  0 mk-n !  mk-cmd @ 44 = if mk-x0 @ mk-x !  mk-y0 @ mk-y !  0 mk-half ! then exit then
  mk-cmd @ 42 = mk-cmd @ 43 = or if
    mk-args mk-n @ + c!  1 mk-n +!
    mk-n @ 4 = if
      mk-cmd @ 42 = if  0 mk-pair lcd-x0 - mk-x0 !  1 mk-pair lcd-x0 - mk-x1 !
                   else 0 mk-pair lcd-y0 - mk-y0 !  1 mk-pair lcd-y0 - mk-y1 ! then
    then exit then
  mk-cmd @ 44 = if mk-pixel exit then
  drop ;
: mk-send ( a n -- ) 0 ?do dup i + c@ mk-byte loop drop ;
' mk-send is lcd-send

variable mc-x   variable mc-y   variable mc-w   variable mc-h   variable mc-c   variable mc-n
: mk-clear ( color -- ) mc-c !  32400 0 do mc-c @ i 2* mk-fb + lcd-px! loop ;
: mk@ ( x y -- n ) 240 * + 2* mk-fb + dup c@ 8 lshift swap 1+ c@ or ;
: mk-count ( x y w h color -- n )   ( the pixels of that color in a rectangle )
  mc-c !  mc-h !  mc-w !  mc-y !  mc-x !  0 mc-n !
  mc-h @ 0 ?do mc-w @ 0 ?do  mc-x @ i + mc-y @ j + mk@ mc-c @ = if 1 mc-n +! then loop loop
  mc-n @ ;
: pop8 ( b -- n ) 0 swap 8 0 do dup 1 and rot + swap 1 rshift loop drop ;
: glyph-bits ( ch -- n )   ( the lit pixels of a character in the font )
  32 - 8 * lcd-font8 + 0 swap 8 0 do dup i + c@ pop8 rot + swap loop drop ;
: cell-lit ( col row -- n ) 8 * swap 8 * swap 8 8 lcd-fg @ mk-count ;

65535 mk-clear  lcd-init
0 0 240 135 0 mk-count constant init-black
: mk-setup ( -- ) 65535 mk-clear lcd-cls ;

: test-lcd-rgb
  255 255 255 lcd-rgb 65535 =assert   255 0 0 lcd-rgb 63488 =assert
  0 255 0 lcd-rgb 2016 =assert   0 0 255 lcd-rgb 31 =assert   0 0 0 lcd-rgb 0 =assert ;
: test-lcd-init-black init-black 32400 =assert ;
: test-lcd-emit
  mk-setup  65 lcd-emit
  0 0 cell-lit  65 glyph-bits =assert
  1 0 cell-lit 0 =assert
  lcd-cx @ 1 =assert   lcd-text c@ 65 =assert ;
: test-lcd-font-visible   65 glyph-bits 28 =assert   32 glyph-bits 0 =assert ;
: test-lcd-wrap
  mk-setup  31 0 do 66 lcd-emit loop
  lcd-cy @ 1 =assert   lcd-cx @ 1 =assert
  0 1 cell-lit  66 glyph-bits =assert ;
: test-lcd-backspace
  mk-setup  65 lcd-emit 8 lcd-emit  lcd-cx @ 0 =assert
  32 lcd-emit 8 lcd-emit   0 0 cell-lit 0 =assert ;
: test-lcd-newline  mk-setup  65 lcd-emit 10 lcd-emit  lcd-cx @ 0 =assert  lcd-cy @ 1 =assert ;
: test-lcd-scroll
  mk-setup
  17 0 do 65 i + lcd-emit  i 16 < if 10 lcd-emit then loop
  lcd-cy @ 15 =assert
  lcd-text c@ 66 =assert   lcd-text lcd-cols 15 * + c@ 81 =assert
  0 0 cell-lit  66 glyph-bits =assert
  0 15 cell-lit  81 glyph-bits =assert
  0 14 cell-lit  80 glyph-bits =assert ;
: test-lcd-type  mk-setup  s" AB" lcd-type  lcd-cx @ 2 =assert  1 0 cell-lit  66 glyph-bits =assert ;
: test-lcd-colors
  mk-setup  255 0 0 lcd-rgb  0 0 255 lcd-rgb  lcd-colors
  100 100 mk@ 31 =assert
  65 lcd-emit  0 0 8 8 63488 mk-count  65 glyph-bits =assert
  65535 0 lcd-colors  100 100 mk@ 0 =assert ;
: test-lcd-console  lcd-console lcd-console-off ;
: test-start   ( power on: the screen is cleared and the title written )
  cardputer-start  lcd-console-off kbd-console-off
  lcd-text c@ [char] L =assert ;
also internals cardputer? previous 0= constant no-cardputer
: test-cardputer? no-cardputer -1 =assert ;

( The keyboard: a pretend matrix behind kbd-select and kbd-inputs )
create mk-mat 8 allot   variable mk-sel   variable mk-bit   variable mk-addr
: mk-select ( i -- ) mk-sel ! ;
: mk-inputs ( -- bits ) mk-mat mk-sel @ + c@ ;
' mk-select is kbd-select   ' mk-inputs is kbd-inputs
: mk-line ( x y -- state ) 3 swap -  swap 1 and 0= if 4 + then ;
: mk-key ( x y f -- )   ( a key down or up )
  >r  over 2/ 1 swap lshift mk-bit !  mk-line mk-mat + mk-addr !
  r> if mk-addr @ c@ mk-bit @ or else mk-addr @ c@ mk-bit @ invert and then  mk-addr @ c! ;
: kdown ( x y -- ) -1 mk-key ;   : kup ( x y -- ) 0 mk-key ;
: mk-keys-up ( -- ) mk-mat 8 0 fill  kbd-raw 56 0 fill  kbd-now 56 0 fill  kbd-prev 56 0 fill  0 kbd-n ! ;
: settle ( -- ) kbd-poll kbd-poll ;
: kbd-typed ( -- c ) kbd-n @ 1 =assert  kbd-pop ;

: test-kbd-tables
  kbd-normal 1 + c@ 49 =assert  kbd-shifted 1 + c@ 33 =assert  kbd-normal 55 + c@ 32 =assert
  kbd-shifted 55 + c@ 32 =assert  kbd-normal 29 + c@ 0 =assert  kbd-shifted 40 + c@ 34 =assert ;
: test-kbd-scan
  mk-keys-up  2 2 kdown  kbd-scan  kbd-now 30 + c@ 1 =assert
  0 56 0 do kbd-now i + c@ + loop 1 =assert  mk-keys-up ;
: test-kbd-corners
  mk-keys-up  0 0 kdown  13 0 kdown  0 3 kdown  13 3 kdown  kbd-scan
  kbd-now c@  kbd-now 13 + c@  kbd-now 42 + c@  kbd-now 55 + c@
  1 =assert 1 =assert 1 =assert 1 =assert  mk-keys-up ;
: test-kbd-letter  mk-keys-up  2 2 kdown settle  kbd-typed 97 =assert  mk-keys-up ;
: test-kbd-debounce
  mk-keys-up  2 2 kdown  kbd-poll  kbd-n @ 0 =assert  kbd-poll  kbd-n @ 1 =assert  mk-keys-up ;
: test-kbd-no-repeat  mk-keys-up  2 2 kdown settle settle settle  kbd-n @ 1 =assert  mk-keys-up ;
: test-kbd-repress
  mk-keys-up  2 2 kdown settle  kbd-typed 97 =assert
  2 2 kup settle  kbd-n @ 0 =assert   2 2 kdown settle  kbd-typed 97 =assert  mk-keys-up ;
: test-kbd-shift  mk-keys-up  1 2 kdown  2 2 kdown settle  kbd-typed 65 =assert  mk-keys-up ;
: test-kbd-shift-symbol  mk-keys-up  1 2 kdown  1 0 kdown settle  kbd-typed 33 =assert  mk-keys-up ;
: test-kbd-ctrl  mk-keys-up  0 3 kdown  2 2 kdown settle  kbd-typed 1 =assert  mk-keys-up ;
: test-kbd-enter  mk-keys-up  13 2 kdown settle  kbd-typed 13 =assert  mk-keys-up ;
: test-kbd-space  mk-keys-up  13 3 kdown settle  kbd-typed 32 =assert  mk-keys-up ;
: test-kbd-backspace  mk-keys-up  13 0 kdown settle  kbd-typed 8 =assert  mk-keys-up ;
: test-kbd-tab  mk-keys-up  0 1 kdown settle  kbd-typed 9 =assert  mk-keys-up ;
: test-kbd-fn-delete  mk-keys-up  0 2 kdown  13 0 kdown settle  kbd-typed 127 =assert  mk-keys-up ;
: test-kbd-fn-escape  mk-keys-up  0 2 kdown  0 0 kdown settle  kbd-typed 27 =assert  mk-keys-up ;
: test-kbd-arrows
  mk-keys-up  0 2 kdown  11 2 kdown settle
  kbd-n @ 3 =assert  kbd-pop 27 =assert  kbd-pop 91 =assert  kbd-pop 65 =assert
  11 2 kup settle  10 3 kdown settle
  kbd-pop drop  kbd-pop drop  kbd-pop 68 =assert  mk-keys-up ;
: test-kbd-modifiers-alone  mk-keys-up  1 2 kdown  0 3 kdown  1 3 kdown  2 3 kdown settle  kbd-n @ 0 =assert  mk-keys-up ;
: test-kbd-in  mk-keys-up  3 3 kdown settle  kbd-in? 0<> assert  kbd-in 122 =assert  mk-keys-up ;
: test-kbd-console  kbd-console kbd-console-off  mk-keys-up ;

( The SD card and the speaker: the C words are stubs in the simulator )
: test-sd-init  sd-init -1 =assert ;
create sp-cap 2000 allot   variable sp-n
: sp-catch ( a n -- ) >r  sp-cap sp-n @ + r@ cmove  r> sp-n +! ;
: sp-s@ ( i -- s ) 2* sp-cap + dup c@ swap 1+ c@ 8 lshift or ;   ( one 16 bit word )
' sp-catch is spk-send
: test-beep-length   0 sp-n !  1000 10 beep   sp-n @ 640 =assert ;
: test-beep-wave
  0 sp-n !  6000 spk-vol !  1000 10 beep
  0 sp-s@ 6000 =assert   1 sp-s@ 6000 =assert   14 sp-s@ 6000 =assert
  16 sp-s@ 65536 6000 - =assert   17 sp-s@ 65536 6000 - =assert
  32 sp-s@ 6000 =assert ;
: test-beep-silence  0 sp-n !  0 10 beep  sp-n @ 640 =assert  0 sp-s@ 0 =assert  100 sp-s@ 0 =assert ;
: test-beep-frames-multiple  0 sp-n !  440 25 beep  sp-n @ 1600 =assert ;
: test-speaker-volume  50 speaker-volume spk-vol @ 15000 =assert  200 speaker-volume spk-vol @ 32767 =assert  6000 spk-vol ! ;
: test-speaker-init  speaker-init speaker-off ;

previous

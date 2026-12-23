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

\ Halebarde et Gonfanon with SDL2 (only libSDL2 is needed):
\   lugforth examples/games/halebarde/gfx_halebarde.fs
\ The same game as ui_halebarde.fs, which this file loads: the same board,
\ menus, buttons, keys and settings. It only says with gfx the few ui words
\ that file and ../board_themes.fs are built on: a menu bar, buttons, two
\ lines of text, a canvas. Esc closes a menu or the help, then quits.

include ../../utils/rpn/rpn_font.fs   \ glyph: a font of 3 by 5 pixels

1 constant halebarde-gfx
also gfx
also forth definitions previous   \ the words of ui are defined in forth, gfx only searched

1092 constant hb-win-w   462 constant hb-win-h
44 constant canvas-y                      \ under the menus and the status line
-1 value dirty

( ---- Text: 8 pixels a character at scale 1, the accents dropped ---- )
create folds   \ the letters of the UTF-8 codes C3 80 to C3 BF, by rows of 16
  char A c, char A c, char A c, char A c, char A c, char A c, char A c, char C c,
  char E c, char E c, char E c, char E c, char I c, char I c, char I c, char I c,
  char D c, char N c, char O c, char O c, char O c, char O c, char O c, char X c,
  char O c, char U c, char U c, char U c, char U c, char Y c, char P c, char S c,
: fold ( byte-after-C3 -- c )   31 and folds + c@ ;
: letter-bits ( c -- bits )
   dup 39 = if drop 9216 exit then        \ apostrophe
   dup [char] , = if drop 20 exit then
   glyph ;
0 value gx   0 value gy   0 value gs
: dots ( bits -- )   \ the 15 pixels of a character at gx gy, gs by gs each
   15 0 do
     dup 14 i - rshift 1 and if
       gx i 3 mod gs * +  gy i 3 / gs * +  gs gs box
     then
   loop drop ;
0 value sa   0 value sn   0 value si
: next-code ( -- c )   \ c 0: nothing to draw, the rest of a code
   sa si + c@   si 1+ to si
   dup 128 < if exit then
   dup 195 = if drop si sn < if sa si + c@ fold  si 1+ to si else 0 then exit then
   dup 226 = if drop si 2 + to si  [char] - exit then   \ the lines of the menus
   drop 0 ;
: say {: a n x y scale rgb :}
   rgb color  a to sa  n to sn  0 to si  scale 2* to gs
   x scale + to gx   y scale - to gy
   begin si sn < while
     next-code ?dup if letter-bits dots  gx scale 8 * + to gx then
   repeat ;
: text-width {: a n | w :}   0 to w
   n 0 ?do a i + c@ 192 and 128 <> if w 8 + to w then loop  w ;

( ---- The ui drawing words, on the canvas ---- )
0 value ink-rgb   1 value print-size
: ui-ink ( rgb -- )   to ink-rgb ;
: ui-print-scale ( n -- )   to print-size ;
: ui-print ( a n x y -- )   canvas-y +  print-size ink-rgb say ;
: ui-fill ( x y w h -- )   ink-rgb color  >r >r canvas-y + r> r> box ;
: ui-dark@ ( -- f ) 0 ;
: ui-dark! ( f -- ) drop ;
0 value points   0 value #points
create crossings 64 cells allot   0 value #crossings
: point-x ( i -- x )   2* cells points + @ ;
: point-y ( i -- y )   2* 1+ cells points + @ ;
: cross-edge {: i yc | j y0 y1 :}   \ where the edge after point i crosses the line yc
   i 1+ #points mod to j   i point-y to y0   j point-y to y1
   y0 yc > 0=  y1 yc > and   y1 yc > 0=  y0 yc > and   or if
     j point-x i point-x -  yc y0 -  y1 y0 - */  i point-x +
     crossings #crossings cells + !   #crossings 1+ to #crossings
   then ;
: sort-crossings {: | v j :}
   #crossings 2 < if exit then
   #crossings 1 ?do
     crossings i cells + @ to v   i to j
     begin
       j 0> if crossings j 1- cells + @ v > else 0 then
     while
       crossings j 1- cells + @  crossings j cells + !   j 1- to j
     repeat
     v crossings j cells + !
   loop ;
: fill-row {: y | x0 x1 :}
   0 to #crossings
   #points 0 ?do i y 16 * 8 + cross-edge loop
   sort-crossings
   #crossings 2/ 0 ?do
     crossings i 2* cells + @ 8 + 16 / to x0
     crossings i 2* 1+ cells + @ 8 + 16 / to x1
     x1 x0 > if x0  y canvas-y +  x1 x0 -  hline then
   loop ;
: ui-polygon {: a n | low high :}   \ points x y in 16ths, filled with the ink
   a to points  n 32 min to #points  ink-rgb color
   0 point-y to low  low to high
   #points 1 ?do i point-y low min to low  i point-y high max to high loop
   high 16 / 1+  low 16 /  ?do i fill-row loop ;

( ---- The window: two lines of text, the canvas, buttons, menus ---- )
0 value canvas-w   0 value canvas-h   0 value mouse-xt   0 value key-xt
0 value screen-open
: ui-window ( a n -- )   \ the second time (another language), the same window
   screen-open 0= if hb-win-w hb-win-h screen  -1 to screen-open then  title ;
create label-text 3 128 * allot   create label-len 3 cells allot
label-len 3 cells erase   0 value #labels
: ui-text! ( a n w -- )
   >r 127 min  dup r@ cells label-len + !  label-text r> 128 * + swap move  -1 to dirty ;
: label$ ( w -- a n )   dup 128 * label-text +  swap cells label-len + @ ;
: ui-label ( a n -- )   #labels 1+ to #labels  #labels ui-text! ;
: ui-last ( -- w )   #labels ;
: ui-canvas ( w h xt -- )   to mouse-xt  to canvas-h  to canvas-w ;
: ui-canvas-size ( -- w h )   canvas-w canvas-h ;
: ui-onresize ( xt -- )   drop ;
: ui-onkey ( xt -- )   to key-xt ;
: ui-row[ ( -- ) ;
: ]ui-row ( -- ) ;
8 constant #buttons-max
create button-a #buttons-max cells allot   create button-n #buttons-max cells allot
create button-xt #buttons-max cells allot   0 value #buttons
: ui-button ( a n xt -- )
   #buttons #buttons-max < 0= if drop 2drop exit then
   #buttons cells button-xt + !   #buttons cells button-n + !
   #buttons cells button-a + !   #buttons 1+ to #buttons ;

8 constant #menus-max   64 constant #items-max
create menu-a #menus-max cells allot   create menu-n #menus-max cells allot
create menu-first #menus-max cells allot   create menu-count #menus-max cells allot
create item-a #items-max cells allot   create item-n #items-max cells allot
create item-xt #items-max cells allot   create item-on #items-max cells allot
item-on #items-max cells erase
0 value #menus   0 value #items
: ui-menu[ ( a n -- )
   #menus cells menu-n + !   #menus cells menu-a + !
   #items #menus cells menu-first + !   0 #menus cells menu-count + ! ;
: ]ui-menu ( -- )   #menus 1+ to #menus ;
: ui-item ( a n xt -- )
   #items cells item-xt + !   #items cells item-n + !   #items cells item-a + !
   1 #menus cells menu-count + +!   #items 1+ to #items ;
: ui-check-item ( a n xt -- w )   ui-item  #items 99 + ;   \ widgets from 100: ticks
: ui-value! ( f w -- )   100 - cells item-on + !  -1 to dirty ;

-1 value open-menu
0 value help-a   0 value help-n
: ui-message ( a n -- )   to help-n  to help-a  -1 to dirty ;
: ui-quit ( -- )   quit! ;
0 value the-key   0 value the-x   0 value the-y
: ui-key ( -- c )   the-key ;
: ui-mouse ( -- x y )   the-x the-y ;
1 constant ui-down
: ui-mouse-kind ( -- n )   ui-down ;
0 value timer-xt   0 value timer-due
: ui-after ( ms xt -- )   to timer-xt  ticks + to timer-due ;
: ui-erase ( -- )   $ffffff color  0 canvas-y canvas-w canvas-h box ;

( ---- Where things are ---- )
22 constant bar-h   22 constant item-h
: menu-width ( m -- w )   dup cells menu-a + @  swap cells menu-n + @ text-width 20 + ;
: menu-x ( m -- x )   4  swap 0 ?do i menu-width + loop ;
: drop-width ( m -- w )   \ the longest line, and the tick
   {: m | w first :}  40 to w   m cells menu-first + @ to first
   m cells menu-count + @ 0 ?do
     first i + cells item-a + @  first i + cells item-n + @ text-width 40 +  w max to w
   loop w ;
: button-width ( i -- w )   dup cells button-a + @  swap cells button-n + @ text-width 28 + ;
: button-x ( i -- x )   8  swap 0 ?do i button-width 8 + + loop ;
: buttons-y ( -- y )   canvas-y canvas-h + 6 + ;
: inside? {: x y w h -- f :}
   the-x x < 0=  the-x x w + < and  the-y y < 0= and  the-y y h + < and ;

( ---- Drawing the window round the canvas ---- )
: draw-bar ( -- )
   $e8e8e6 color  0 0 hb-win-w bar-h box
   #menus 0 ?do
     i open-menu = if $cfdcf0 color  i menu-x 0 i menu-width bar-h box then
     i cells menu-a + @  i cells menu-n + @  i menu-x 10 +  7  1 $202020 say
   loop ;
: draw-drop {: m | x w first y :}
   m menu-x to x   m drop-width to w   m cells menu-first + @ to first
   $808080 color  x bar-h w 2 + m cells menu-count + @ item-h * 2 + box
   $ffffff color  x 1+ bar-h w m cells menu-count + @ item-h * 1+ box
   m cells menu-count + @ 0 ?do
     bar-h i item-h * + to y
     first i + cells item-on + @ if
       x 8 + y 7 + 9 9  $2060c0 color box
     then
     first i + cells item-a + @  first i + cells item-n + @  x 28 +  y 7 +  1 $202020 say
   loop ;
: draw-buttons ( -- )
   #buttons 0 ?do
     $a0a0a0 color  i button-x buttons-y i button-width 26 box
     $f0f0ee color  i button-x 1+ buttons-y 1+ i button-width 2 - 24 box
     i cells button-a + @  i cells button-n + @  i button-x 14 +  buttons-y 9 +  1 $202020 say
   loop ;
: draw-help {: | x y start :}
   $606060 color  200 40 640 390 box   $fffff4 color  202 42 636 386 box
   220 to x   60 to y   0 to start
   help-n 1+ 0 do
     i help-n = if -1 else help-a i + c@ 10 = then if
       help-a start +  i start -  x y 1 $202020 say
       y 16 + to y   i 1+ to start
     then
   loop ;
: draw-window ( -- )
   $f4f4f2 color  0 0 hb-win-w canvas-y box
   $f4f4f2 color  0 canvas-y canvas-h +  hb-win-w  hb-win-h canvas-y - canvas-h -  box
   1 label$  8 30 1 $202020 say
   2 label$  8 buttons-y 40 +  1 $404040 say
   draw-bar draw-buttons ;

\ The canvas is drawn by the game when something changes, on the renderer
\ itself: it is kept in mind that each frame is drawn whole.
0 value paint-xt
: present ( -- )
   $f4f4f2 color cls
   paint-xt execute
   draw-window
   open-menu 0< 0= if open-menu draw-drop then
   help-n if draw-help then
   flip  0 to dirty ;

( ---- The mouse, the keys and the timer ---- )
: run-item ( m i -- )
   swap cells menu-first + @ + cells item-xt + @  -1 to open-menu  execute ;
: click-bar ( -- )
   #menus 0 ?do
     i menu-x 0 i menu-width bar-h inside? if
       i open-menu = if -1 else i then to open-menu  unloop exit
     then
   loop  -1 to open-menu ;
: click-drop {: m | x w :}
   m menu-x to x   m drop-width to w   -1 to open-menu
   m cells menu-count + @ 0 ?do
     x  bar-h i item-h * +  w item-h inside? if m i run-item unloop exit then
   loop ;
: click-window ( -- )
   help-n if 0 to help-n exit then
   the-y bar-h < if click-bar exit then
   open-menu 0< 0= if open-menu click-drop exit then
   #buttons 0 ?do
     i button-x buttons-y i button-width 26 inside? if
       i cells button-xt + @ execute  unloop exit
     then
   loop
   0 canvas-y canvas-w canvas-h inside? if
     the-y canvas-y - to the-y  mouse-xt execute
   then ;
0 value was-down
: mouse-step ( -- )
   LEFT-BUTTON pressed?
   dup was-down 0= and if
     mouse-x to the-x  mouse-y to the-y  click-window  -1 to dirty
   then to was-down ;
0 value was-esc
: key-step ( -- )
   key-esc pressed?  dup was-esc 0= and if
     help-n open-menu 0< 0= or if 0 to help-n  -1 to open-menu  -1 to dirty
     else quit! then
   then to was-esc
   begin typed ?dup while
     to the-key
     help-n if 0 to help-n else key-xt execute then  -1 to dirty
   repeat ;
: timer-step ( -- )
   timer-xt 0= if exit then
   ticks timer-due < if exit then
   timer-xt  0 to timer-xt  execute ;
: ui-run ( -- )
   present
   begin
     events  mouse-step  key-step  timer-step
     dirty if present else 10 delay then
   quit? until
   close-screen ;

previous

[defined] halebarde-no-run [if] 1 [else] 0 [then] constant halebarde-gfx-test
[defined] halebarde-no-run [if] [else] 1 constant halebarde-no-run [then]
include ui_halebarde.fs
' refresh to paint-xt
\ another language: the labels, buttons and menus made again, in this window
: relabel-here ( -- )
   0 to #labels  0 to #buttons  0 to #menus  0 to #items  item-on #items-max cells erase
   -1 to open-menu  0 to help-n
   build ticks  -1 to dirty ;   \ its one timer goes on
' relabel-here is relabel

halebarde-gfx-test [if] [else]
ms-ticks halebarde-seed !
load-prefs
build
restart
ticks
tick
ui-run
script-bye
[then]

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

\ A small drawing program in a native window: freehand, lines, rectangles,
\ circles; tools and colours as pictures, a colour chooser, PNG opened and saved.
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md), or the web build:
\   lugforth examples/graphics/ui_draw.fs
\   terminal.html?run=ui_draw.fs

ui

640 constant wide   480 constant high

0 constant freehand   1 constant lines   2 constant rects
3 constant circles    4 constant eraser

freehand value tool
0 value colour   3 value thickness
0 value x0   0 value y0   0 value last-x   0 value last-y
0 value changed
0 value w-status

( ---- The name of the file ---- )
create pic-name 4096 allot   0 value name#
: name$ ( -- a n )   pic-name name# ;
: name! ( a n -- )   4090 min  dup to name#  pic-name swap cmove ;
: lower ( c -- c )   dup [char] A >= over [char] Z <= and if 32 + then ;
: png-name? ( -- f )
   name# 4 < if 0 exit then
   pic-name name# + 4 -
   dup c@ [char] . =
   over 1+ c@ lower [char] p = and
   over 2 + c@ lower [char] n = and
   swap 3 + c@ lower [char] g = and ;
: add-png
   png-name? if exit then
   s" .png" pic-name name# + swap cmove  4 +to name# ;

( ---- What the status line and the title say ---- )
create text 128 allot   0 value text#
: text+ ( a n -- )   128 text# - min 0 max  >r text text# + r@ cmove  r> +to text# ;
: tool-name ( -- a n )
   tool case
     freehand of s" Freehand" endof   lines of s" Line" endof
     rects of s" Rectangle" endof     circles of s" Circle" endof
     >r s" Eraser" r>
   endcase ;
: hex-colour ( -- a n )   \ #rrggbb
   base @ >r hex
   colour 0 <# # # # # # # [char] # hold #>
   r> base ! ;
: colour-name ( -- a n )
   colour case
     $000000 of s" black" endof   $d02020 of s" red" endof
     $208030 of s" green" endof   $2050d0 of s" blue" endof
     $f0c000 of s" yellow" endof  $ffffff of s" white" endof
     >r hex-colour r>
   endcase ;
: status
   0 to text#
   tool-name text+  s" , " text+  colour-name text+  s" , " text+
   thickness case 1 of s" thin" endof 3 of s" medium" endof >r s" thick" r> endcase text+
   text text# w-status ui-text! ;
: base-name ( -- a n )   \ the file without its folders
   name$
   begin dup if 2dup + 1- c@ [char] / <> else 0 then while 1- repeat
   dup >r  name$ drop + swap drop   name# r> - ;
: titled
   name# 0= if s" Draw" ui-title! exit then
   0 to text#  s" Draw - " text+  base-name text+
   text text# ui-title! ;

( ---- Drawing ---- )
0 value radicand
: isqrt ( n -- r )   \ Newton
   dup 2 < if exit then
   to radicand  radicand
   begin dup radicand over / + 2/ 2dup > while nip repeat drop ;

0 value mx   0 value my
: distance ( -- r )
   mx x0 - dup *  my y0 - dup *  + isqrt ;

: pen-ready
   tool eraser = if $ffffff ui-ink  thickness 4 * 4 + ui-pen
   else colour ui-ink  thickness ui-pen then ;

: shape
   tool case
     lines of x0 y0 mx my ui-line endof
     rects of x0 y0 mx my ui-rect endof
     circles of x0 y0 distance ui-circle endof
   endcase ;
: freehand? ( -- f )   tool freehand = tool eraser = or ;

: follow   \ the mouse moved or left, the button down
   freehand? if last-x last-y mx my ui-line
   else ui-restore shape then ;

: on-mouse
   ui-mouse to my  to mx
   ui-mouse-kind case
     ui-down of
       pen-ready  ui-keep  mx to x0  my to y0
       freehand? if mx my ui-dot else shape then
       -1 to changed
     endof
     ui-drag of follow endof
     ui-up of follow endof
   endcase
   mx to last-x  my to last-y ;

( ---- Files ---- )
: save-to-name
   name$ ui-picture-save if 0 to changed titled
   else s" The picture could not be saved." ui-message then ;
: save-as
   ui-file-save dup 0= if 2drop exit then
   name!  add-png  save-to-name ;
: save-picture   name# 0= if save-as else save-to-name then ;

: discard? ( -- f )   \ may the drawing be lost?
   changed 0= if -1 exit then
   s" The drawing is not saved. Lose it?" ui-ask ;

: new-picture
   discard? 0= if exit then
   ui-erase  0 to name#  0 to changed  titled ;
: open-picture
   discard? 0= if exit then
   ui-file-open dup 0= if 2drop exit then
   2dup ui-picture-load if
     name!  add-png  0 to changed  titled
   else 2drop s" This file is not a picture that can be read." ui-message then ;
: quit-draw   discard? if ui-quit then ;

( ---- Menus ---- )
: use-freehand   freehand to tool status ;
: use-lines      lines to tool status ;
: use-rects      rects to tool status ;
: use-circles    circles to tool status ;
: use-eraser     eraser to tool status ;
: black    $000000 to colour status ;
: red      $d02020 to colour status ;
: green    $208030 to colour status ;
: blue     $2050d0 to colour status ;
: yellow   $f0c000 to colour status ;
: white    $ffffff to colour status ;
: thin     1 to thickness status ;
: medium   3 to thickness status ;
: thick    8 to thickness status ;
: other-colour
   colour ui-colour-ask  dup 0< if drop exit then  to colour status ;

( ---- The pictures of the buttons, drawn here: 20 by 20 pixels ---- )
20 constant side
create art-pixels side side * 4 * allot
0 value art-y
: art-new   art-pixels side side * 4 * 0 fill   0 to art-y ;
: art-dot ( rgb x y -- )
   side * + 4 * art-pixels +
   over 16 rshift over c!   over 8 rshift 255 and over 1+ c!
   swap 255 and over 2 + c!   255 swap 3 + c! ;
: art ( a n -- )   \ one row: # dark, p pink, anything else nothing
   side min 0 ?do
     dup i + c@ case
       [char] # of $303030 i art-y art-dot endof
       [char] p of $f08090 i art-y art-dot endof
     endcase
   loop drop   1 +to art-y ;

: art-freehand   art-new
   s" ...................." art   s" ..............##...." art
   s" .............####..." art   s" ............######.." art
   s" ...........######..." art   s" ..........######...." art
   s" .........######....." art   s" ........######......" art
   s" .......######......." art   s" ......######........" art
   s" .....######........." art   s" ....######.........." art
   s" ....#####..........." art   s" ...#####............" art
   s" ...###.............." art   s" ..##................" art
   s" ..#....####....##..." art   s" ......##..##..##...." art
   s" .....##....####....." art   s" ...................." art ;
: art-line   art-new
   s" ...................." art   s" .................##." art
   s" ................###." art   s" ...............###.." art
   s" ..............###..." art   s" .............###...." art
   s" ............###....." art   s" ...........###......" art
   s" ..........###......." art   s" .........###........" art
   s" ........###........." art   s" .......###.........." art
   s" ......###..........." art   s" .....###............" art
   s" ....###............." art   s" ...###.............." art
   s" ..###..............." art   s" .###................" art
   s" .##................." art   s" ...................." art ;
: art-rect   art-new
   s" ...................." art   s" ...................." art
   s" ...................." art   s" .##################." art
   s" .##################." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##################." art
   s" .##################." art   s" ...................." art
   s" ...................." art   s" ...................." art ;
: art-circle   art-new
   s" ...................." art   s" .......######......." art
   s" .....##########....." art   s" ....###......###...." art
   s" ...##..........##..." art   s" ..##............##.." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" .##..............##." art   s" .##..............##." art
   s" ..##............##.." art   s" ...##..........##..." art
   s" ....###......###...." art   s" .....##########....." art
   s" .......######......." art   s" ...................." art ;
: art-eraser   art-new
   s" ...................." art   s" ...................." art
   s" ...........###......" art   s" ..........#ppp#....." art
   s" .........#ppppp#...." art   s" ........#ppppppp#..." art
   s" .......#ppppppppp#.." art   s" ......##ppppppppp#.." art
   s" .....#..#ppppppp#..." art   s" ....#....#ppppp#...." art
   s" ...#......#ppp#....." art   s" ..#........#p#......" art
   s" ..#.........#......." art   s" ...#.......#........" art
   s" ....#.....#........." art   s" .....#####.........." art
   s" ...................." art   s" ..################.." art
   s" ...................." art   s" ...................." art ;

: art-swatch ( rgb -- )   \ a square of that colour, with an edge
   art-new
   side 0 do side 0 do
     i 1 < i side 2 - > or  j 1 < or  j side 2 - > or
     if $606060 else dup then   i j art-dot
   loop loop drop ;
: art-rainbow   \ for the colour chooser
   art-new
   side 0 do side 0 do
     i 255 * side /  16 lshift   j 255 * side /  8 lshift or
     255 i j + 255 * side 2* / - or   i j art-dot
   loop loop ;

: swatch-button ( rgb xt -- )   >r art-swatch art-pixels side side r> ui-picture-button ;
: tool-button ( xt -- )   >r art-pixels side side r> ui-picture-button ;
: pick0    $000000 to colour status ;   : pick1    $ffffff to colour status ;
: pick2    $808080 to colour status ;   : pick3    $c0c0c0 to colour status ;
: pick4    $d02020 to colour status ;   : pick5    $ff8000 to colour status ;
: pick6    $f0c000 to colour status ;   : pick7    $208030 to colour status ;
: pick8    $40c0c0 to colour status ;   : pick9    $2050d0 to colour status ;
: pick10   $8030a0 to colour status ;   : pick11   $804020 to colour status ;
: palette
   ui-col[
     ui-row[  $000000 ['] pick0 swatch-button    $ffffff ['] pick1 swatch-button  ]ui-row
     ui-row[  $808080 ['] pick2 swatch-button    $c0c0c0 ['] pick3 swatch-button  ]ui-row
     ui-row[  $d02020 ['] pick4 swatch-button    $ff8000 ['] pick5 swatch-button  ]ui-row
     ui-row[  $f0c000 ['] pick6 swatch-button    $208030 ['] pick7 swatch-button  ]ui-row
     ui-row[  $40c0c0 ['] pick8 swatch-button    $2050d0 ['] pick9 swatch-button  ]ui-row
     ui-row[  $8030a0 ['] pick10 swatch-button   $804020 ['] pick11 swatch-button ]ui-row
     ui-row[  art-rainbow  art-pixels side side ['] other-colour ui-picture-button  ]ui-row
   ]ui-col ;

: build
   s" Draw" ui-window
     ui-row[
       art-freehand ['] use-freehand tool-button
       art-line ['] use-lines tool-button
       art-rect ['] use-rects tool-button
       art-circle ['] use-circles tool-button
       art-eraser ['] use-eraser tool-button
     ]ui-row
     ui-row[
       wide high ['] on-mouse ui-canvas
       palette
     ]ui-row
     s" " ui-label   ui-last to w-status
   s" File" ui-menu[
     s" New" ['] new-picture ui-item
     s" Open..." ['] open-picture ui-item
     s" Save" ['] save-picture ui-item
     s" Save as..." ['] save-as ui-item
     s" Quit" ['] quit-draw ui-item
   ]ui-menu
   s" Tool" ui-menu[
     s" Freehand" ['] use-freehand ui-item
     s" Line" ['] use-lines ui-item
     s" Rectangle" ['] use-rects ui-item
     s" Circle" ['] use-circles ui-item
     s" Eraser" ['] use-eraser ui-item
   ]ui-menu
   s" Colour" ui-menu[
     s" Black" ['] black ui-item
     s" Red" ['] red ui-item
     s" Green" ['] green ui-item
     s" Blue" ['] blue ui-item
     s" Yellow" ['] yellow ui-item
     s" White" ['] white ui-item
     s" Other..." ['] other-colour ui-item
   ]ui-menu
   s" Width" ui-menu[
     s" Thin" ['] thin ui-item
     s" Medium" ['] medium ui-item
     s" Thick" ['] thick ui-item
   ]ui-menu
   ['] quit-draw ui-onclose
   status ;

build
ui-run
bye

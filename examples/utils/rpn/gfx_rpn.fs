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

\ An RPN calculator with SDL2: the engine of rpn.fs, the buttons by the mouse, the
\ keys of the keyboard, the history of the operations on the right.
\   lugforth examples/utils/rpn/gfx_rpn.fs
\ Digits and . type a number, space or Enter pushes it, + - * / ^ work on the stack,
\ s swap, d drop, u dup, n neg, c clear, Backspace erases, the mouse wheel or the
\ Up and Down keys scroll the history, Esc quits. The button fn shows every function
\ of the table (a function added with rpn-op! gets its button), next turns the pages.

include rpn.fs
gfx

340 constant w   208 constant h
8 constant bx0   86 constant by0       \ the first button; the next is 46 by 20 away
$202028 constant paper   $101018 constant screen-bg   $303040 constant panel

( ---- Text: a font of 3x5 pixels, the capitals, digits and a few signs ---- )
create font35 0 , 9346 , 0 , 0 , 0 , 0 , 0 , 0 , 5265 , 17556 , 0 , 0 ,
  0 , 448 , 2 , 4772 , 31599 , 11415 , 29671 , 29391 , 23497 , 31183 ,
  31215 , 29266 , 31727 , 31695 , 1040 , 0 , 0 , 0 , 0 , 29378 , 0 , 31725 ,
  27566 , 31015 , 27502 , 31143 , 31140 , 31087 , 23533 , 29847 , 4719 ,
  23469 , 18727 , 24557 , 27501 , 31599 , 31716 , 31609 , 31661 , 31183 ,
  29842 , 23407 , 23402 , 23549 , 23213 , 23186 , 29351 ,
: glyph ( c -- bits )
   dup [char] a [char] z 1+ within if 32 - then
   dup [char] + = if drop 1488 exit then   dup [char] * = if drop 21941 exit then
   dup [char] ^ = if drop 10752 exit then  dup [char] = = if drop 3640 exit then
   dup [char] < = if drop 5393 exit then   dup [char] _ = if drop 7 exit then
   dup 32 91 within if 32 - cells font35 + @ else drop 0 then ;
0 value tx   0 value ty   2 value tscale   0 value gx   0 value gy
: glyph-at ( bits x y -- )
   to gy to gx
   5 0 do 3 0 do
     dup 14 j 3 * - i - rshift 1 and if
       gx i tscale * +  gy j tscale * +  tscale tscale box
     then
   loop loop drop ;
: say ( a n x y -- )   to ty to tx
   0 ?do dup i + c@ glyph tx ty glyph-at  tscale 4 * +to tx loop drop ;
: text-w ( n -- px )   tscale 4 * * ;
: say-right ( a n x y -- )   \ the text ends at x
   >r over text-w - r> say ;

( ---- The buttons: layout-main or layout-fn lists a page of them ---- )
40 constant btns#
create b-x btns# cells allot   create b-y btns# cells allot   create b-w btns# cells allot
create b-lab btns# cells allot   create b-len btns# cells allot
variable nbtn
0 value fn-page       \ the page of the functions
: b-x@ ( i -- x )   cells b-x + @ ;
: b-y@ ( i -- y )   cells b-y + @ ;
: b-w@ ( i -- w )   cells b-w + @ ;
: b-label ( i -- a n )   dup cells b-lab + @ swap cells b-len + @ ;
: btn ( a n col row span -- )   \ a button of the grid, span columns wide
   nbtn @ btns# = if drop 2drop 2drop exit then
   nbtn @ >r
   46 * 4 - r@ cells b-w + !
   20 * by0 + r@ cells b-y + !
   46 * bx0 + r@ cells b-x + !
   r@ cells b-len + !  r@ cells b-lab + !
   r> drop  1 nbtn +! ;
: layout-main ( -- )
   0 nbtn !
   s" clear" 0 0 1 btn   s" <-" 1 0 1 btn   s" swap" 2 0 1 btn   s" drop" 3 0 1 btn
   s" 7" 0 1 1 btn   s" 8" 1 1 1 btn   s" 9" 2 1 1 btn   s" /" 3 1 1 btn
   s" 4" 0 2 1 btn   s" 5" 1 2 1 btn   s" 6" 2 2 1 btn   s" *" 3 2 1 btn
   s" 1" 0 3 1 btn   s" 2" 1 3 1 btn   s" 3" 2 3 1 btn   s" -" 3 3 1 btn
   s" 0" 0 4 1 btn   s" ." 1 4 1 btn   s" dup" 2 4 1 btn   s" +" 3 4 1 btn
   s" enter" 0 5 2 btn   s" neg" 2 5 1 btn   s" fn" 3 5 1 btn ;
20 constant per-page
: layout-fn ( -- )   \ every function of the table, 20 to a page
   0 nbtn !
   per-page 0 do
      fn-page per-page * i + dup ops @ < if
         op-name i 4 mod i 4 / 1 btn
      else drop then
   loop
   s" enter" 0 5 2 btn   s" next" 2 5 1 btn   s" main" 3 5 1 btn ;
: pages ( -- n )   ops @ per-page + 1- per-page / ;
: is? ( a n a2 n2 -- f )   compare 0= ;
: digit-label? ( a n -- f )   1 = swap c@ dup [char] 0 [char] 9 1+ within swap [char] . = or and ;
: cmd-label? ( a n -- f )
   2dup s" clear" is? if 2drop -1 exit then   2dup s" <-" is? if 2drop -1 exit then
   2dup s" enter" is? if 2drop -1 exit then   2dup s" fn" is? if 2drop -1 exit then
   2dup s" main" is? if 2drop -1 exit then    s" next" is? ;
: press ( i -- )   \ the button i was pressed
   b-label
   2dup s" enter" is? if 2drop rpn-return exit then
   2dup s" <-" is? if 2drop rpn-back exit then
   2dup s" fn" is? if 2drop 0 to fn-page layout-fn exit then
   2dup s" main" is? if 2drop layout-main exit then
   2dup s" next" is? if 2drop fn-page 1+ dup pages = if drop 0 then to fn-page layout-fn exit then
   2dup digit-label? if drop c@ rpn-key exit then
   rpn-do drop ;
0 value mx   0 value my
: inside? ( i -- f )
   >r
   mx r@ b-x@ -  dup 0< 0=  swap r@ b-w@ <  and
   my r@ b-y@ -  dup 0< 0=  swap 16 <  and  and
   r> drop ;
: hit ( x y -- i | -1 )
   to my to mx
   nbtn @ 0 ?do i inside? if i unloop exit then loop -1 ;

( ---- Drawing ---- )
0 value bc            \ the colour of the button being drawn
: draw-button ( i -- )
   >r  r@ b-label
   2dup digit-label? if $304c70 to bc else
   2dup cmd-label? if $704040 to bc else $306040 to bc then then
   r@ inside? if $282828 +to bc then
   bc color  r@ b-x@ r@ b-y@ r@ b-w@ 16 box
   $f0f0f0 color
   dup 5 > if 1 else 2 then to tscale
   dup text-w r@ b-w@ swap - 2/ r@ b-x@ +
   16 tscale 5 * - 2/ r@ b-y@ +
   say  r> drop ;
: draw-display ( -- )
   screen-bg color  bx0 4 4 46 * 4 - 78 box
   2 to tscale  $e0e0e0 color
   4 1 do
      i level$  bx0 4 46 * + 8 - 3 i - 16 * 8 +  say-right
   loop
   1 to tscale  $808090 color
   4 1 do  [char] 0 i + here c!  here 1 bx0 4 + 3 i - 16 * 12 + say
           [char] : here c!  here 1 bx0 12 + 3 i - 16 * 12 + say  loop
   3 to tscale  $f0e070 color
   entry$  bx0 4 46 * + 8 -  58  say-right
   1 to tscale  $ff8080 color
   msg$ bx0 4 + 76 say ;
0 value hscroll       \ lines hidden at the bottom of the history
26 constant hlines
: clamp-scroll ( -- )
   hscroll hist# @ hlines - 0 max min  0 max to hscroll ;
: draw-history ( -- )
   panel color  198 4 138 200 box
   1 to tscale  $a0a0c0 color  s" HISTORY" 202 8 say
   $e0e0e0 color
   hist# @ hscroll - hlines - 0 max    ( first )
   dup hlines + hist# @ hscroll - min  ( first last+1 )
   over ?do
      i hist@ 33 min  202  i 4 pick - 7 * 20 +  say
   loop drop ;
: draw-all ( -- )
   paper color cls
   draw-display
   nbtn @ 0 ?do i draw-button loop
   draw-history  flip ;

( ---- Keys and the mouse ---- )
create was 256 allot   was 256 erase
: just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
: handle-typed ( c -- )
   dup 13 = if drop rpn-return exit then
   dup 8 = if drop rpn-back exit then
   dup 1 = if drop exit then
   rpn-key ;
-1 value dirty
0 value last-mx   0 value last-my   0 value last-hist
: step ( -- )
   events
   key-esc pressed? if quit! then
   begin typed ?dup while handle-typed -1 to dirty repeat
   key-up just if 1 +to hscroll -1 to dirty then
   key-down just if -1 +to hscroll -1 to dirty then
   wheel if wheel +to hscroll -1 to dirty then
   LEFT-BUTTON just if
      mouse-x mouse-y hit dup 0< if drop else press -1 to dirty then
   then
   hist# @ last-hist <> if hist# @ to last-hist 0 to hscroll -1 to dirty then
   mouse-x last-mx <> mouse-y last-my <> or if
      mouse-x to last-mx  mouse-y to last-my  -1 to dirty
   then
   clamp-scroll
   dirty if draw-all 0 to dirty else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] rpn-no-run 0= [if]
3 to zoom
w h screen
s" RPN calculator" title
rpn-reset layout-main
run
script-bye
[then]

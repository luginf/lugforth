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

\ An RPN calculator with SDL2: the engine of rpn.fs, the buttons by the mouse, the
\ keys of the keyboard, the history of the operations on the right.
\   lugforth examples/utils/rpn/gfx_rpn.fs
\ Digits and . type a number, space or Enter pushes it, + - * / ^ work on the stack,
\ s swap, d drop, u dup, n neg, c clear, Backspace erases, the mouse wheel or the
\ Up and Down keys scroll the history, h or the yellow key HIST (on the pages of FN)
\ unfolds the history, Esc quits. The button fn shows every function
\ of the table that have no key (a function added with rpn-op! gets its button), next
\ turns the pages. ENTER with nothing typed duplicates the top of the stack.

include rpn_font.fs
include rpn_pad.fs
gfx

240 constant h
0 value w            \ 196 with the history folded, 340 unfolded
0 value shown-hist   \ what the window shows of the history panel
8 constant bx0   118 constant by0       \ the first button; the next is 46 by 20 away
$202028 constant paper   $101018 constant screen-bg   $303040 constant panel

( ---- Text: the font of rpn_font.fs, 3 by 5 pixels ---- )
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

( ---- Drawing ---- )
: draw-button ( i -- )
   >r  r@ b-label 2dup key-rgb
   r@ inside? if lighter then
   color  r@ b-x@ bx0 +  r@ b-y@ by0 +  r@ b-w@ 16 box
   2dup key-ink color
   dup 5 > if 1 else 2 then to tscale
   dup text-w r@ b-w@ swap - 2/ r@ b-x@ + bx0 +
   16 tscale 5 * - 2/ r@ b-y@ + by0 +
   say  r> drop ;
: draw-display ( -- )
   screen-bg color  bx0 4 4 46 * 4 - 110 box
   2 to tscale  $e0e0e0 color
   6 1 do
      i level$  bx0 4 46 * + 8 - 5 i - 16 * 8 +  say-right
   loop
   1 to tscale  $808090 color
   6 1 do  [char] 0 i + here c!  here 1 bx0 4 + 5 i - 16 * 12 + say
           [char] : here c!  here 1 bx0 12 + 5 i - 16 * 12 + say  loop
   3 to tscale  $f0e070 color
   entry$  bx0 4 46 * + 8 -  90  say-right
   1 to tscale  $ff8080 color
   msg$ bx0 4 + 108 say ;
0 value hscroll       \ lines hidden at the bottom of the history
30 constant hlines
: clamp-scroll ( -- )
   hscroll hist# @ hlines - 0 max min  0 max to hscroll ;
: draw-history ( -- )
   panel color  198 4 138 232 box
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
   mouse-x bx0 - mouse-y by0 - pad-at!
   nbtn @ 0 ?do i draw-button loop
   hist-open if draw-history then  flip ;

( ---- Keys and the mouse ---- )
create was 256 allot   was 256 erase
: just ( k -- f )   \ pressed now, not at the last look
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
: handle-typed ( c -- )
   dup 13 = if drop rpn-return exit then
   dup 8 = if drop rpn-back exit then
   dup [char] h = if drop hist-open 0= to hist-open exit then
   dup 1 = if drop exit then
   rpn-key ;
-1 value dirty
0 value last-mx   0 value last-my   0 value last-hist
[defined] SDL_SetWindowSize 0= [if] [defined] sdl [if]
z" SDL_SetWindowSize" 3 sdl SDL_SetWindowSize ( a n n -- n )
[then] [then]
: reopen ( -- )   \ the window is 196 wide, or 340 with the history unfolded
   hist-open to shown-hist
   hist-open if 340 else 196 then to w
   [defined] SDL_SetWindowSize [if]
      window-handle if   \ the same window grows: nothing is closed, nothing flashes
         w to width
         window-handle w zoom * h zoom * SDL_SetWindowSize drop
         renderer w h SDL_RenderSetLogicalSize drop  -1 to dirty exit
      then
   [then]
   3 to zoom  w h screen  s" RPN calculator" title  -1 to dirty ;
: check-window ( -- )   hist-open shown-hist <> if reopen then ;
: step ( -- )
   events
   key-esc pressed? if quit! then
   begin typed ?dup while handle-typed -1 to dirty repeat
   key-up just if 1 +to hscroll -1 to dirty then
   key-down just if -1 +to hscroll -1 to dirty then
   wheel if wheel +to hscroll -1 to dirty then
   LEFT-BUTTON just if
      mouse-x bx0 - mouse-y by0 - hit dup 0< if drop else pad-press -1 to dirty then
   then
   hist# @ last-hist <> if hist# @ to last-hist 0 to hscroll -1 to dirty then
   mouse-x last-mx <> mouse-y last-my <> or if
      mouse-x to last-mx  mouse-y to last-my  -1 to dirty
   then
   clamp-scroll  check-window
   dirty if draw-all 0 to dirty else 20 delay then ;
: run ( -- )   begin step quit? until close-screen ;

[defined] rpn-no-run 0= [if]
reopen
rpn-reset layout-main
run
script-bye
[then]

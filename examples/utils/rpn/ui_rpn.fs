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

\ An RPN calculator in a native window (the ui words: IUP on Linux and Windows,
\ Haiku, the browser): the engine of rpn.fs and the keys of rpn_pad.fs, as in the SDL2
\ window (gfx_rpn.fs), but real buttons. The keys are buttons of the system (its font,
\ its look), their texts padded to one width; the pages (the keys, the functions) are sets of buttons,
\ one shown at a time. The history is a panel that unfolds, folded at first.
\   lugforth examples/utils/rpn/ui_rpn.fs
\ Needs a ui library (make -C ports/iup, docs/en/UI.md).
\ Keys: digits and . type a number, space or Enter pushes it (with nothing typed,
\ Enter duplicates the top), + - * / ^ work on the stack, s swap, d drop, u dup, n neg,
\ c clear, Backspace erases, h the history, Esc quits (the numeric keypad too). FN shows the other functions;
\ there the yellow key HIST unfolds the history, NEXT turns the pages, MAIN comes back.

ui

include rpn_pad.fs

( ---- The actions: one word for each button, made when the window is built ---- )
0 value w-l5   0 value w-l4   0 value w-l3   0 value w-l2   0 value w-l1   0 value w-entry   0 value w-msg
0 value w-hist   0 value w-hist-title   0 value last-hist
-1 value shown-page   -1 value shown-hist
4 constant max-pages   24 constant per-grid
create hnd max-pages per-grid * cells allot   hnd max-pages per-grid * cells 0 fill
create rowh max-pages 6 * cells allot   rowh max-pages 6 * cells 0 fill   \ the rows too: hidden, they take no room
: layout-for ( p -- )   dup 0= if drop layout-main else 1- to fn-page layout-fn then ;
: current-page ( -- p )   on-fn if fn-page 1+ else 0 then ;
: filled ( a n -- a' n' )   \ never an empty text: on Haiku an empty label has no height, and the keys move down when it is filled
   dup 0= if 2drop s"  " then ;
: show-levels ( -- )
   5 level$ filled w-l5 ui-text!   4 level$ filled w-l4 ui-text!   3 level$ filled w-l3 ui-text!
   2 level$ filled w-l2 ui-text!   1 level$ filled w-l1 ui-text!
   entry$ w-entry ui-text!   msg$ filled w-msg ui-text! ;
: show-history ( -- )
   hist# @ last-hist = if exit then
   hist# @ to last-hist
   w-hist ui-clear
   hist# @ 0 ?do i hist@ w-hist ui-add loop
   hist# @ w-hist ui-value! ;
: show-page ( p -- )   \ only the buttons of that page
   dup shown-page = if drop exit then
   dup to shown-page
   max-pages 0 do
      per-grid 0 do
         j per-grid * i + cells hnd + @ ?dup if over j = swap ui-visible! then
      loop
      6 0 do   j 6 * i + cells rowh + @ ?dup if over j = swap ui-visible! then   loop
   loop drop ;
: show-hist-panel ( -- )
   hist-open shown-hist = if exit then
   hist-open to shown-hist
   hist-open w-hist ui-visible!  hist-open w-hist-title ui-visible! ;
: refresh ( -- )   show-levels show-history  current-page show-page  show-hist-panel ;
: key-act ( code -- )   \ page * 100 + the key
   100 /mod layout-for  pad-press  refresh ;
: key-word ( n "name" -- )   create ,  does> @ key-act ;
create sb 100 allot   variable sl
: s+ ( a n -- )   dup >r sb sl @ + swap move  r> sl +! ;
: n+ ( n -- )   s>d <# #s #> s+ ;
: action-for ( code -- xt )   \ a word of its own, k<code>, that runs key-act with the code
   0 sl !  dup n+ s"  key-word k" s+ dup n+ s"  ' k" s+ n+
   sb sl @ evaluate ;
: nokey ( -- )   ;

( ---- The window ---- )
: key-at ( col row -- i | -1 )   \ the key of the pad at that cell
   nbtn @ 0 ?do
      2dup 20 * i b-y@ =  swap 46 * i b-x@ =  and if 2drop i unloop exit then
   loop 2drop -1 ;
: key-button ( page i -- )   \ a button with the system font, the colours of the SDL2 window; its handle is kept by the caller
   2dup swap 100 * + action-for >r  nip b-label
   2dup key-rgb >r  2dup key-ink r> swap ui-button-color
   r> ui-button ;
: blank-button ( -- )   -1 -1 ui-button-color  s"  " ['] nokey ui-button ;
: grid ( page -- )   \ the six rows of the page, each button hidden or shown later
   dup layout-for
   6 0 do
      ui-row[
         4 0 do
            i j key-at dup 0< if drop blank-button else over swap key-button then
            ui-last  over per-grid * j 4 * + i + cells hnd + !
         loop
      ]ui-row
      ui-last  over 6 * i + cells rowh + !
   loop drop ;
: help ( -- )
r| RPN calculator

A number is typed, then pushed on the
stack with ENTER (or a space); with nothing
typed, ENTER duplicates the top.
A function works on the stack: 3 ENTER 4 +
gives 7. An operation pushes the number
being typed first.

Keys: digits . + - * / ^   Backspace
 s swap  d drop  u dup  n neg  c clear
 h the history   Esc quits.

FN shows the other functions (C and DRP
too). There HIST (yellow) unfolds the
history, NEXT turns the pages, MAIN comes
back.| ui-message ;
: on-key ( -- )
   ui-key case
      13 of rpn-return endof   8 of rpn-back endof   27 of ui-quit endof
      [char] h of hist-open 0= to hist-open endof
      dup 32 127 within if dup rpn-key then
   endcase refresh ;
: clear-stack ( -- )   rpn-clear refresh ;
: clear-history ( -- )   hist-clear  0 to last-hist  refresh ;
: toggle-history ( -- )   hist-open 0= to hist-open  refresh ;
: build ( -- )
   s" RPN calculator" ui-window
     ui-row[
       ui-col[
         s" 0" ui-label ui-last dup to w-l5 ui-right!
         s" 0" ui-label ui-last dup to w-l4 ui-right!
         s" 0" ui-label ui-last dup to w-l3 ui-right!
         s" 0" ui-label ui-last dup to w-l2 ui-right!
         s" 0" ui-label ui-last dup to w-l1 ui-right!
         s" _" ui-label ui-last dup to w-entry ui-right!
         \ the texts have their size before the window is made: it is as high as they need
         14 w-l5 ui-font!  14 w-l4 ui-font!  16 w-l3 ui-font!  18 w-l2 ui-font!  20 w-l1 ui-font!  22 w-entry ui-font!
         s" 0" ui-label ui-last to w-msg   \ not empty: the window takes its height from the texts (Haiku)
         78 ui-button-width   0 ui-button-focus      \ a click or Tab leaves the focus: Enter is not pressed on a button too
         1 pages + 0 do i grid loop
       ]ui-col
       ui-col[
         s" History" ui-label ui-last to w-hist-title
         ui-list to w-hist
       ]ui-col
     ]ui-row
   s" Calculator" ui-menu[
     s" Clear the stack" ['] clear-stack ui-item
     s" Clear the history" ['] clear-history ui-item
     s" Show or hide the history" ['] toggle-history ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" How to use" ['] help ui-item
   ]ui-menu
   ['] on-key ui-onkey ;

[defined] rpn-no-run 0= [if]
rpn-reset
build
layout-main
refresh
ui-run
bye
[then]

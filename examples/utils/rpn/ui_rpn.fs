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
\ Haiku, the browser): the engine of rpn.fs, buttons, a list of the operations so
\ far, and a drop down list of every function of the table (a function added with
\ rpn-op! is in it).
\   lugforth examples/utils/rpn/ui_rpn.fs
\ Needs a ui library (make -C ports/iup, docs/en/UI.md).
\ Keys: digits and . type a number, space or Enter pushes it, + - * / ^ work on the
\ stack, s swap, d drop, u dup, n neg, c clear, Backspace erases, Esc quits.

ui

include rpn.fs

0 value w-l3   0 value w-l2   0 value w-l1   0 value w-entry   0 value w-msg
0 value w-hist   0 value w-fn
0 value last-hist

: show-levels ( -- )
   3 level$ w-l3 ui-text!   2 level$ w-l2 ui-text!   1 level$ w-l1 ui-text!
   entry$ w-entry ui-text!   msg$ w-msg ui-text! ;
: show-history ( -- )
   hist# @ last-hist = if exit then
   hist# @ to last-hist
   w-hist ui-clear
   hist# @ 0 ?do i hist@ w-hist ui-add loop
   hist# @ w-hist ui-value! ;
: refresh ( -- )   show-levels show-history ;

( ---- The buttons: one word each, made by kb ---- )
: kb ( c "name" -- )   create c,  does> c@ rpn-key refresh ;
char 0 kb k0   char 1 kb k1   char 2 kb k2   char 3 kb k3   char 4 kb k4
char 5 kb k5   char 6 kb k6   char 7 kb k7   char 8 kb k8   char 9 kb k9
char . kb kdot   char + kb kadd   char - kb ksub   char * kb kmul   char / kb kdiv
char ^ kb kpow   char s kb kswap   char d kb kdrop   char u kb kdup   char n kb kneg
char c kb kclear
: kenter ( -- )   rpn-return refresh ;
: kback ( -- )   rpn-back refresh ;
: apply-fn ( -- )   \ the function chosen in the list
   w-fn ui-value@ dup 2 < if drop exit then   \ line 1 is the title of the list
   2 - op-name rpn-do drop refresh ;
: clear-history ( -- )   hist-clear  0 to last-hist  refresh ;

: on-key ( -- )
   ui-key case
      13 of kenter endof   8 of kback endof   27 of ui-quit endof
      dup 32 127 within if dup rpn-key refresh then   \ a space too: rpn-return
   endcase ;

: help ( -- )
r| RPN calculator

A number is typed, then pushed on the
stack with ENTER (or a space). A function
works on the stack: 3 ENTER 4 + gives 7.

An operation pushes the number being typed
first, so 3 ENTER 4 + needs no second ENTER.

Keys: digits . + - * / ^   Backspace
 s swap  d drop  u dup  n neg  c clear
 Esc quits.

The list under the buttons has every
function of the table (rpn-op! adds one).
The list on the right is the history.| ui-message ;

: build ( -- )
   s" RPN calculator" ui-window
     0 ui-button-focus   \ no button nor list takes the focus: Enter would press it too, or open the list
     ui-row[
       ui-col[
         s" " ui-label ui-last to w-l3
         s" " ui-label ui-last to w-l2
         s" " ui-label ui-last to w-l1
         s" _" ui-label ui-last to w-entry
         s" " ui-label ui-last to w-msg
         ui-row[
           s" clear" ['] kclear ui-button   s" <-" ['] kback ui-button
           s" swap" ['] kswap ui-button   s" drop" ['] kdrop ui-button
         ]ui-row
         ui-row[
           s" 7" ['] k7 ui-button   s" 8" ['] k8 ui-button
           s" 9" ['] k9 ui-button   s" /" ['] kdiv ui-button
         ]ui-row
         ui-row[
           s" 4" ['] k4 ui-button   s" 5" ['] k5 ui-button
           s" 6" ['] k6 ui-button   s" *" ['] kmul ui-button
         ]ui-row
         ui-row[
           s" 1" ['] k1 ui-button   s" 2" ['] k2 ui-button
           s" 3" ['] k3 ui-button   s" -" ['] ksub ui-button
         ]ui-row
         ui-row[
           s" 0" ['] k0 ui-button   s" ." ['] kdot ui-button
           s" dup" ['] kdup ui-button   s" +" ['] kadd ui-button
         ]ui-row
         ui-row[
           s" ENTER" ['] kenter ui-button   s" neg" ['] kneg ui-button
           s" ^" ['] kpow ui-button
         ]ui-row
         ui-row[
           ui-choice to w-fn
           s" Apply" ['] apply-fn ui-button
         ]ui-row
       ]ui-col
       ui-col[
         s" History" ui-label
         ui-list to w-hist
       ]ui-col
     ]ui-row
   s" Calculator" ui-menu[
     s" Clear the stack" ['] kclear ui-item
     s" Clear the history" ['] clear-history ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" How to use" ['] help ui-item
   ]ui-menu
   ['] on-key ui-onkey
   s" functions" w-fn ui-add
   ops @ 0 ?do i op-name w-fn ui-add loop ;

[defined] rpn-no-run 0= [if]
rpn-reset
build
refresh
ui-run
bye
[then]

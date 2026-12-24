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

\ A native Android window from Lugforth in Termux: Termux:GUI for the window, Termux:API for
\ the battery and the vibration (ports/termux/README.md says what to install).
\   lugforth examples/system/termux_demo.fs

lib-needs termux_gui

0 value td-title   0 value td-name   0 value td-out   0 value td-bar   \ the views
0 value td-buzz?

: td-say ( a n -- )   td-out tg-text! ;
: td-hello ( -- )
   td-buzz? if 60 termux-vibrate then
   s" Hello " pad swap cmove  td-name tg-text@ 200 min tuck pad 6 + swap cmove  pad swap 6 + td-say ;
: td-battery ( -- )
   termux-battery% dup td-bar tg-progress!
   0 <# [char] % hold #s #> td-say ;
: td-ticked ( -- )   s" set" tg-value json-true? to td-buzz? ;
\ the title and the message take the colour; it also runs once when the list is filled
: td-colour ( a n -- rgb )
   2dup s" red" compare 0= if 2drop $ff5050 exit then
   s" green" compare 0= if $50d050 else $4080e0 then ;
: td-chosen ( -- )
   s" selected" tg-value json-text td-colour  dup td-title tg-colour!  td-out tg-colour! ;

defer td-page
: td-dark ( -- )   \ the switch: the page is made again in the other theme, with the same name
   td-name tg-text@  s" set" tg-value json-true? tg-dark!  td-page ;

:noname ( name n -- )
   tg-page[
     s" Lugforth" tg-label to td-title  28 td-title tg-size!
     s" Your name?" tg-label drop
     tg-entry to td-name
     tg-row[
       s" Hello" tg-button ['] td-hello swap tg-on
       s" Battery" tg-button ['] td-battery swap tg-on
       s" Quit" tg-button ['] tg-quit swap tg-on
     ]tg-row
     s" Vibrate" td-buzz? tg-check ['] td-ticked swap tg-on
     s" Dark" tg-dark@ tg-switch ['] td-dark swap tg-on
     tg-progress to td-bar
     s" " tg-label to td-out  20 td-out tg-size!
     s" Colour" tg-label drop
     tg-spinner dup tg-list[ s" blue" tg-item s" red" tg-item s" green" tg-item ]tg-list  ['] td-chosen swap tg-on
   ]tg-page ; is td-page

: termux-demo ( -- )
   tg-open tg-activity  tg-phone-dark? tg-dark!   \ as the phone
   s" " td-page  tg-run ;

termux-demo bye

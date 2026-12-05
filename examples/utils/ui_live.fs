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


\ A live environment in a window: paste or type Forth in the upper box, Run
\ evaluates it and shows in the box below what it printed, then ok and what
\ it left on the stack, or the error. The code is in colours, with the list of the
\ words it defines beside it (a click goes to one). Clear window empties both boxes,
\ after a question. Load reads a text file into the box,
\ Save writes it (in the browser: downloads it). A TIC-80 cartridge (script: forth in its header) runs as one:
\ the words of gfx-tic80, the text, then tic80-run unless the text calls it.
\ A screen the code opens (gfx, TIC-80) is a window of the size asked. In the
\ browser, the box "Run windowed" says so (ui-screen-window); untick it and the
\ screen takes the whole page.
\   lugforth examples/utils/ui_live.fs     (needs a ui library: docs/en/UI.md)
\   terminal.html?run=ui_live.fs           (the web build)
\ Each Run keeps the words it defined, as the prompt does.

ui

0 value w-code   0 value w-out

( ---- What the code prints: kept here, and still sent where it went before ---- )
16384 constant out-max
create out-buf out-max allot   0 value out#
0 value old-type
: out+ ( a n -- )   out-max out# - min 0 max  >r out-buf out# + r@ cmove  r> +to out# ;
: live-type ( a n -- )   2dup old-type execute  out+ ;

( ---- Running ---- )
\ the text is copied for good, into the dictionary (the web build has no allocate):
\ a string the code made with s" can point into it
: keep-text { a n -- a' n' }   here { b }  n allot  a b n cmove  b n ;
[defined] tic80-loader [if] also tic80-loader
: cart? ( a n -- f )   1024 min tic80-forth? ;
: run-cart ( a n -- )   \ the words of TIC-80, the cart, then its loop unless it runs it
   2dup s" tic80-run" tic80-has? >r
   s" gfx-tic80" tic80-eval  tic80-eval
   r> 0= if s" tic80-run" tic80-eval then ;
previous [else]
: cart? ( a n -- f )   2drop 0 ;
: run-cart ( a n -- )   2drop ;
[then]
: live-eval ( a n -- )
   2dup cart? if run-cart exit then
   ['] evaluate with-layers ;
: num+ ( n -- )   dup abs 0 <# #s rot sign #> out+ ;
: say-error ( n -- )   s" error " out+  base @ >r decimal num+  r> base ! ;
: new-line ( -- )   \ the status goes on a line of its own
   out# if out-buf out# + 1- c@ 10 <> if 10 out-buf out# + c! 1 +to out# then then ;
0 value depth0
: show-stack ( ... -- )   \ what the code left on the stack, shown then dropped
   depth depth0 - 0> if
     s"   stack:" out+
     depth depth0 - 0 ?do  s"  " out+  depth depth0 - 1- i - pick num+  loop
     begin depth depth0 > while drop repeat
   then ;
: run-code ( -- )   \ each Run starts with an empty stack of its own
   0 to out#
   w-code ui-text@ keep-text
   depth 2 - to depth0
   ['] type defer@ to old-type   ['] live-type ['] type defer!
   ['] live-eval catch
   0 ui-screen-window  0 ui-screen-fullscreen
   old-type ['] type defer!
   new-line
   ?dup if  nip nip  say-error  else  s" ok" out+  show-stack  then
   out-buf out# w-out ui-text! ;
\ a screen opened by the code: a window of its size, beside the editor, while the box
\ Run windowed is ticked; the whole page when it is not (in the browser; elsewhere SDL
\ opens a window of its own and there is no box)
0 value w-windowed
: windowed? ( -- f )   w-windowed if w-windowed ui-value@ else -1 then ;
: run ( -- )   windowed? ui-screen-window  run-code ;

( ---- Files ---- )
: load ( -- )   ui-text-open dup if w-code ui-text! else 2drop then ;
: save ( -- )   w-code ui-text@ ui-text-save drop ;

\ empties the code and the output, once the user said yes (the sample does not come back)
: clear-window ( -- )
   s" Clear the code and the output?" ui-ask if
     0 0 w-code ui-text!  0 0 w-out ui-text!
   then ;

( ---- The window ---- )
[defined] web [if]   \ elsewhere SDL gives the screen a window of its own, with its buttons
: windowed-box ( -- )   s" Run windowed" ui-check to w-windowed  -1 w-windowed ui-value! ;
[else]
: windowed-box ( -- )   ;
[then]
create sample 512 allot   0 value sample#
: line ( a n -- )   \ one more line of the first text
   tuck sample sample# + swap cmove +to sample#  10 sample sample# + c!  1 +to sample# ;
s" \ Paste or type Forth here, then Run." line
s" : square ( n -- n*n )   dup * ;" line
s" 7 square . cr" line
s" 10 0 do i square . loop" line

: build
   s" Lugforth live" ui-window
     s" Forth code" ui-label
     ui-code to w-code
     ui-row[
       s" Load" ['] load ui-button
       s" Save" ['] save ui-button
       s" Clear window" ['] clear-window ui-button
       \ a click on Run while a program runs ends it, and the queued Run starts it again,
       \ with the code as it is now
       s" Run" ['] run ui-button  ui-screen-stop
       windowed-box
     ]ui-row
     s" Output" ui-label
     ui-textarea to w-out
   sample sample# w-code ui-text! ;

[defined] live-test [if] [else]   \ ui_live_tests.fs builds the window itself
build
ui-run
bye
[then]

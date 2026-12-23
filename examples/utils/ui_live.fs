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
\   lugforth examples/utils/ui_live.fs     (needs a ui library: docs/en/10_UI.md)
\   terminal.html?run=ui_live.fs           (the web build)
\ Each Run keeps the words it defined, as the prompt does.
\ Menus: File (Load, Save, Clear window, Run, Quit), Settings (Color syntax: default,
\ Color Forth, Solarized: the schemes of writhdeck, each on a dark or a light paper following Dark mode; Dark mode) and Help (the manual:
\ docs/en/MANUAL.md read from the repository in a window when it is found, else its page on
\ GitHub; the words list).

ui

include ../games/ui_prefs.fs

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

( ---- Settings: the colours of the code ---- )
\ Three schemes, each with a dark and a light paper (the numbers of ui-code-theme!: 0 default,
\ 1 colorforth, 2 default on a light paper, 3 solarized dark, 4 colorforth light, 5 solarized
\ light). Dark mode picks the paper.
3 constant #themes
create w-themes #themes cells allot   w-themes #themes cells 0 fill
0 value theme   \ 0 Default, 1 Color Forth, 2 Solarized
: theme-box ( n -- a )   cells w-themes + ;
: scheme ( n -- n' )
   ui-dark@ if  dup 0= if drop 0 exit then  1 = if 1 else 3 then
   else  dup 0= if drop 2 exit then  1 = if 4 else 5 then then ;
: set-theme ( n -- )
   dup to theme  dup s" theme" pref!  dup scheme ui-code-theme!
   #themes 0 do  i over = i theme-box @ ui-value!  loop drop ;
: theme-default ( -- )   0 set-theme ;
: theme-colorforth ( -- )   1 set-theme ;
: theme-solarized ( -- )   2 set-theme ;
0 value w-dark
: dark-01 ( -- n )   ui-dark@ if 1 else 0 then ;
: dark-changed ( -- )   ui-dark@ w-dark ui-value!  dark-01 s" dark" pref!  theme set-theme ;
: toggle-dark ( -- )   ui-dark@ 0= ui-dark! ;

( ---- Settings: the word list and the size of the code ---- )
\ The list of the words ui-code shows beside the code can be folded (ui-visible! on the box):
\ more room for the code on a small screen. The Android app (ports/android/iup/start.fs
\ defines android?) starts with it folded and the text bigger.
0 value w-words
-1 value words-shown
10 value code-size
: show-words ( f -- )   dup to words-shown  dup 1 and s" words" pref!  w-code ui-visible!
   w-words if words-shown w-words ui-value! then ;
: toggle-words ( -- )   words-shown 0= show-words ;
: size! ( n -- )   6 max 40 min dup to code-size  dup s" size" pref!  ui-code-size! ;
\ on the phone: once the window is shown (the colours and the list are made by then)
[defined] android? [if] 0 14 [else] -1 10 [then] 2constant view-defaults
: apply-view ( -- )   \ the list and the size kept by the last run, else the defaults of the system
   view-defaults swap s" words" pref@ 0<> show-words  s" size" pref@ size! ;
: bigger ( -- )   code-size 2 + size! ;
: smaller ( -- )   code-size 2 - size! ;

( ---- Help: the manual ---- )
\ In the browser, the page of the manual on GitHub (the build carries no copy). Elsewhere the
\ file of the repository, when it is near enough, in a window of its own: it is read once.
: manual-url ( -- a n )   s" https://github.com/luginf/lugforth/blob/main/docs/en/MANUAL.md" ;
: words-url ( -- a n )   s" https://github.com/luginf/lugforth/blob/main/docs/en/12_WORDS.md" ;
: site-url ( -- a n )   s" https://luginf.github.io/lugforth/" ;
0 value manual-a   0 value manual-n
[defined] web [if]
: find-manual ( -- f )   0 ;
[else]
: read-manual ( a n -- f )   \ the file into the dictionary
   r/o open-file if drop 0 exit then { fid }
   fid file-size throw drop { size }
   here to manual-a  size allot
   manual-a size fid read-file throw to manual-n
   fid close-file drop  manual-n 0> ;
: find-manual ( -- f )
   manual-n if -1 exit then
   s" docs/en/MANUAL.md" read-manual if -1 exit then
   s" ../docs/en/MANUAL.md" read-manual if -1 exit then
   s" ../../docs/en/MANUAL.md" read-manual if -1 exit then
   s" ../../../docs/en/MANUAL.md" read-manual if -1 exit then
   s" MANUAL.md" read-manual ;
[then]
: manual ( -- )
   find-manual if
     s" Lugforth manual" ui-window
       ui-textarea { w }  manual-a manual-n w ui-text!
   else manual-url ui-browse then ;
: words-page ( -- )   words-url ui-browse ;
: website ( -- )   site-url ui-browse ;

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
   s" File" ui-menu[
     s" Load" ['] load ui-item
     s" Save" ['] save ui-item
     s" Clear window" ['] clear-window ui-item
     s" Run" ['] run ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Settings" ui-menu[
     s" Color syntax" ui-menu[
       s" Default" ['] theme-default ui-check-item 0 theme-box !
       s" Color Forth" ['] theme-colorforth ui-check-item 1 theme-box !
       s" Solarized" ['] theme-solarized ui-check-item 2 theme-box !
     ]ui-menu
     s" Dark mode" ['] toggle-dark ui-check-item to w-dark
     s" Word list" ['] toggle-words ui-check-item to w-words
     s" Bigger text" ['] bigger ui-item
     s" Smaller text" ['] smaller ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" Manual" ['] manual ui-item
     s" Forth words" ['] words-page ui-item
     s" Website" ['] website ui-item
   ]ui-menu
   s" live" prefs-app   \ what the last run kept (the file may say anything: checked)
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then
   0 s" theme" pref@  dup 0 #themes within if to theme else drop then
   ['] dark-changed ui-ondark  dark-changed
   sample sample# w-code ui-text!
   [defined] android? [if]  300 ['] apply-view ui-after  [else]  apply-view  [then] ;

[defined] live-test [if] [else]   \ ui_live_tests.fs builds the window itself
build
ui-run
bye
[then]

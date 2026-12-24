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

\ Gemlug in a native window (the ui words: IUP on Linux and Windows, Haiku):
\ a browser for the Gemini protocol, the engine of gemlug.fs.
\   lugforth examples/utils/gemlug/ui_gemlug.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md) and, for the
\ network, Linux with libssl.so.3 (gemlug_tls.fs). Type an address and Go
\ (or Enter), double-click a link of the list at the right to follow it.
\ Back and Reload are buttons; a page that asks a question (status 1x) is
\ answered in the line under the address. File: save the page, quit.
\ The page is read while the window waits (up to 10 seconds a request).

ui

include gemlug.fs
[defined] open-file [if] include gemlug_known.fs [then]
[defined] sockets [if] include gemlug_tls.fs [then]

0 value w-addr   0 value w-status   0 value w-text   0 value w-links
0 value w-answer   0 value w-prompt

( ---- The text of the page, written in a buffer ---- )
131072 constant pt-max
create pt-buf pt-max allot
0 value pt-n
create one-c 2 allot
: pt+ ( a n -- )   pt-max pt-n - min dup >r  pt-buf pt-n + swap move  pt-n r> + to pt-n ;
: pt-c ( c -- )   one-c c!  one-c 1 pt+ ;
: pt-cr ( -- )   10 pt-c ;
: pt-spaces ( n -- )   0 max 0 ?do 32 pt-c loop ;
90 value pt-width
\ appends the text a n in lines of at most pt-width columns, the next ones indented
: pt-wrap ( a n indent -- )   {: a n indent | col wl :}
   indent to col
   begin  a n skip-blanks to n to a  n 0> while
     a n word-len to wl
     col indent > if
       col 1+ wl + pt-width > if pt-cr indent pt-spaces indent to col else 32 pt-c col 1+ to col then
     then
     a wl pt+   col wl + to col
     a wl + to a   n wl - to n
   repeat ;
: pt-line ( i -- )   {: i :}
   i ln-type@ case
     t-text of  i ln-text@ nip 0= if pt-cr else i ln-text@ 0 pt-wrap pt-cr then endof
     t-h1 of    s" # " pt+ i ln-text@ 2 pt-wrap pt-cr endof
     t-h2 of    s" ## " pt+ i ln-text@ 3 pt-wrap pt-cr endof
     t-h3 of    s" ### " pt+ i ln-text@ 4 pt-wrap pt-cr endof
     t-list of  s"   * " pt+ i ln-text@ 4 pt-wrap pt-cr endof
     t-quote of s"   | " pt+ i ln-text@ 4 pt-wrap pt-cr endof
     t-pre of   s"   " pt+ i ln-text@ pt+ pt-cr endof
   endcase ;
: pt-link ( i n -- )   {: i n :}
   s" [" pt+  n 0 <# #s #> pt+  s" ] " pt+   i ln-text@ 6 pt-wrap pt-cr ;
: render ( -- )   \ the lines of the page, into the text box
   {: | n :}   0 to n   0 to pt-n
   line-count 0 ?do
     i ln-type@ t-link = if n 1+ to n  i n pt-link else i pt-line then
   loop
   pt-buf pt-n w-text ui-text! ;
s-buffer item
: fill-links ( -- )   {: | n :}  0 to n   w-links ui-clear
   line-count 0 ?do
     i ln-type@ t-link = if
       n 1+ to n
       n 0 <# #s #> item s!   s"   " item s+   i ln-text@ item s+
       i ln-url@ has-scheme? i ln-url@ gemini-url? 0= and if s"   <" item s+  i ln-url@ item s+  s" >" item s+ then
       item s@ w-links ui-add
     then
   loop ;

( ---- The status line, and asking for pages ---- )
: status! ( a n -- )   w-status ui-text! ;
s-buffer msg
: .ior ( ior -- a n )   {: ior :}
   ior -2 = if s" The address is longer than 1024 bytes." exit then
   ior -3 = if s" Not a gemini:// address." exit then
   ior -4 = if s" Too many redirections." exit then
   ior -5 = if s" No page to go back to." exit then
   ior -10 = if s" Cannot connect (name or port)." exit then
   ior -11 = if s" TLS handshake failed." exit then
   ior -12 = if s" The server sent no certificate." exit then
   ior -13 = if s" Cannot send the request." exit then
   ior -20 = if s" The certificate changed: the host is not trusted." exit then
   ior -21 = if s" No answer." exit then
   ior -30 = if s" No network on this system (gemlug_tls.fs)." exit then
   s" The answer is malformed." ;
: ui-trust ( ha hn fa fn -- f )
   s" The certificate of " msg s!  2swap msg s+  s"  is not the one seen before.\nNew fingerprint:\n" msg s+
   msg s+   s" \n\nSomebody may be listening, or the site changed it. Trust the new one?" msg s+
   msg s@ ui-ask ;
[defined] cert-changed [if] ' ui-trust is cert-changed [then]

0 value asking          \ the page asked a question (status 1x)
: show-body ( -- )
   gemtext? if body-a body-n parse-gemtext render fill-links exit then
   text? if  0 to pt-n  body-a body-n pt+  pt-buf pt-n w-text ui-text!  w-links ui-clear exit then
   s" " w-text ui-text!  w-links ui-clear
   page-meta s@ msg s!  s"  (" msg s+  body-n 0 <# #s #> msg s+  s"  bytes): not shown, File > Save page keeps it." msg s+
   msg s@ ui-message ;
: shown ( -- )   shown-url s@ w-addr ui-text! ;
: answer-page ( -- )   \ what navigate brought
   0 to asking
   page-status 10 20 within if
     -1 to asking  page-meta s@ w-prompt ui-text!  page-meta s@ status!  exit then
   page-status 20 30 within if
     show-body shown  s" " w-prompt ui-text!  s" " w-answer ui-text!
     shown-url s@ status!  exit then
   page-status 60 70 within if s" A client certificate is asked: not supported." status! exit then
   page-meta s@ msg s!  s"  (status " msg s+  page-status 0 <# #s #> msg s+  s" )" msg s+  msg s@ status! ;
s-buffer pending
: do-load ( -- )
   pending s@ navigate ?dup if .ior status! exit then
   answer-page ;
: start-load ( a n -- )   pending s!   s" Loading..." status!   30 ['] do-load ui-after ;
: with-scheme ( a n -- a' n' )   skip-blanks 2dup has-scheme? 0= if  s" gemini://" rb s!  rb s+  rb s@  then ;
: go! ( -- )   w-addr ui-text@ with-scheme start-load ;
: reload! ( -- )   shown-url @ if shown-url s@ start-load then ;
: do-back ( -- )   go-back ?dup if .ior status! exit then
   show-body shown  shown-url s@ status! ;
: back! ( -- )   s" Loading..." status!   30 ['] do-back ui-after ;
: send! ( -- )   asking 0= if exit then
   w-answer ui-text@ cur-url s@ with-query start-load ;
: link-picked ( -- )   w-links ui-value@ ?dup 0= if exit then
   link-line dup 0< if drop exit then
   ln-url@ shown-url s@ resolve start-load ;

( ---- Keys and menus ---- )
: on-key ( -- )   ui-key 13 = if asking if send! else go! then then ;
: save-page ( -- )   page-status 20 30 within 0= if exit then
   body-a body-n ui-text-save drop ;
: about ( -- )
r| Gemlug: a browser for the Gemini protocol
(gemini://, TLS on port 1965), in Forth.

Pages are gemtext. A certificate is trusted
at the first visit and remembered, as SSH
does (about this host the next times).| ui-message ;

: build ( -- )
   s" Gemlug" ui-window
     ui-row[
       s" Back" ['] back! ui-button
       s" Reload" ['] reload! ui-button
       ui-entry to w-addr
       s" Go" ['] go! ui-button
     ]ui-row
     ui-row[
       s" " ui-label  ui-last to w-prompt
       ui-entry to w-answer
       s" Send" ['] send! ui-button
     ]ui-row
     ui-split[
       ui-col[ ui-textarea to w-text ]ui-col
       ui-col[ ui-list to w-links  ['] link-picked ui-ondouble  280 ui-last ui-width! ]ui-col
     ]ui-split
     s" " ui-label   ui-last to w-status
   s" File" ui-menu[
     s" Go" ['] go! ui-item
     s" Back" ['] back! ui-item
     s" Reload" ['] reload! ui-item
     s" Save page..." ['] save-page ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" About" ['] about ui-item
   ]ui-menu
   ['] on-key ui-onkey
   s" gemini://geminiprotocol.net/" w-addr ui-text!
   s" Type an address and press Go." status!
   [defined] known-hosts-file [if] known-hosts-file tofu-load [then] ;

[defined] gemlug-no-run [if] [else]
forget-history
build
ui-run
bye
[then]

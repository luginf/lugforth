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

\ Gemlug in a terminal: a browser for the Gemini protocol.
\   lugforth examples/utils/gemlug/gemlug_console.fs
\ Type  g gemini://geminiprotocol.net/  to go to a page, the number of a link
\ to follow it, b to go back, ? for the other commands. The page is shown
\ whole (the terminal scrolls). Linux with libssl.so.3 (gemlug_tls.fs).
\ The display words (page, wrap, the commands) are standard Forth.

include gemlug.fs
[defined] open-file [if] include gemlug_known.fs [then]
[defined] sockets [if] include gemlug_tls.fs [then]

78 value width
-1 value ansi?
0 value quitting
create input 200 allot

( ---- Showing a page ---- )
: bold ( -- )   ansi? if 27 emit ." [1m" then ;
: plain ( -- )   ansi? if 27 emit ." [0m" then ;
: dim ( -- )   ansi? if 27 emit ." [2m" then ;
: spaces* ( n -- )   0 max 0 ?do space loop ;
\ prints the text a n in lines of at most width columns, the cursor being at the column indent
: wrap ( a n indent -- )   {: a n indent | col wl :}
   indent to col
   begin  a n skip-blanks to n to a  n 0> while
     a n word-len to wl
     col indent > if
       col 1+ wl + width > if cr indent spaces* indent to col else space col 1+ to col then
     then
     a wl type   col wl + to col
     a wl + to a   n wl - to n
   repeat ;
: show-link ( i number -- )   {: i number :}
   ." [" number 0 .r ." ] "
   number 10 < if 4 else number 100 < if 5 else 6 then then
   i ln-text@ rot wrap
   i ln-url@ has-scheme? if
     i ln-url@ gemini-url? 0= if dim ."  <" i ln-url@ type ." >" plain then
   then ;
: show-line ( i -- )   {: i :}
   i ln-type@ case
     t-text of  i ln-text@ nip 0= if cr else i ln-text@ 0 wrap cr then endof
     t-h1 of    bold i ln-text@ 0 wrap plain cr endof
     t-h2 of    bold ." ## " i ln-text@ 3 wrap plain cr endof
     t-h3 of    bold ." ### " i ln-text@ 4 wrap plain cr endof
     t-list of  ."   * " i ln-text@ 4 wrap cr endof
     t-quote of dim ."   | " i ln-text@ 4 wrap plain cr endof
     t-pre of   ."   " i ln-text@ type cr endof
   endcase ;
: show-page ( -- )   {: | n :}   0 to n
   cr line-count 0 ?do
     i ln-type@ t-link = if n 1+ to n  i n show-link cr else i show-line then
   loop ;

( ---- Asking for a page ---- )
: .error ( ior -- )   cr ." Error: " case
     -2 of ." the address is longer than 1024 bytes" endof
     -3 of ." not a gemini:// address" endof
     -4 of ." too many redirections" endof
     -5 of ." no page to go back to" endof
     -10 of ." cannot connect (name or port)" endof
     -11 of ." TLS handshake failed" endof
     -12 of ." the server sent no certificate" endof
     -13 of ." cannot send the request" endof
     -20 of ." the certificate changed: the host is not trusted" endof
     -21 of ." no answer" endof
     -30 of ." no network on this build (gemlug_tls.fs)" endof
     dup . ." (malformed answer?)"
   endcase cr ;
: yes? ( -- f )   input 20 accept  input swap 1 min s" y" compare 0= ;
: ask-trust ( ha hn fa fn -- f )
   cr ." WARNING: the certificate of " 2swap type ."  is not the one seen before." cr
   ."   new fingerprint: " type cr
   ." Somebody may be listening, or the site changed it. Trust the new one (y/n)? " yes? ;
[defined] cert-changed [if] ' ask-trust is cert-changed [then]
: save-body ( a n -- )   \ the page on the screen, in the file a n
   w/o create-file if drop ." cannot write the file" cr exit then
   {: f :}   body-a body-n f write-file drop  f close-file drop
   ." saved " body-n . ." bytes" cr ;
: show-answer ( -- )
   gemtext? if body-a body-n parse-gemtext show-page exit then
   text? if cr body-a body-n type cr exit then
   cr ." [" page-meta s@ type ." , " body-n . ." bytes: not shown; s file saves it]" cr ;
: input-prompt ( -- )   cr page-meta s@ type ."  > " ;
: fetch ( a n -- )   {: a n :}
   a n navigate ?dup if .error exit then
   page-status 10 20 within if
     input-prompt  input 200 accept   input swap cur-url s@ with-query recurse exit
   then
   page-status 20 30 within if show-answer exit then
   page-status 60 70 within if cr ." A client certificate is asked (status " page-status . ." ): not supported." cr exit then
   cr ." Server says " page-status . page-meta s@ type cr ;

( ---- The commands ---- )
: with-scheme ( a n -- a' n' )   2dup has-scheme? 0= if  s" gemini://" rb s!  rb s+  rb s@  then ;
: go ( a n -- )   skip-blanks with-scheme fetch ;
: follow ( j -- )   link-line dup 0< if drop ." no such link" cr exit then
   ln-url@ shown-url s@ resolve fetch ;
: help ( -- )
   cr ." number     follow that link            g url   go to a page"
   cr ." b          back                        r       reload"
   cr ." l          show the page again         u n     the address of link n"
   cr ." s file     save the page (any type)    a       colors on/off"
   cr ." q          quit" cr ;
: command ( a n -- )   {: a n | c :}
   a n skip-blanks to n to a   n 0= if exit then
   a c@ digit? if a n number-of follow exit then
   a n s" gemini://" prefix? if a n go exit then
   a c@ to c   a 1+ n 1- skip-blanks  ( rest-a rest-n )
   c [char] g = if go exit then
   c [char] b = if 2drop go-back ?dup if .error else show-answer then exit then
   c [char] r = if 2drop shown-url s@ fetch exit then
   c [char] l = if 2drop show-page exit then
   c [char] u = if number-of link-line dup 0< if drop ." no such link" cr
                   else ln-url@ shown-url s@ resolve type cr then exit then
   c [char] s = if save-body exit then
   c [char] a = if 2drop ansi? 0= to ansi? exit then
   c [char] q = if 2drop -1 to quitting exit then
   2drop help ;
: gemlug ( -- )   0 to quitting   forget-history
   [defined] known-hosts-file [if] known-hosts-file tofu-load [then]
   cr ." Gemlug, a Gemini browser. ? for help, q to quit." cr
   ." Try: g gemini://geminiprotocol.net/" cr
   begin quitting 0= while
     cr shown-url @ if shown-url s@ type else ." (no page)" then ."  > "
     input 200 accept cr input swap command
   repeat ;

[defined] gemlug-no-run 0= [if] gemlug bye [then]

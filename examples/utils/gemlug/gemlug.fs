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

\ Gemlug: a browser for the Gemini protocol (gemini://, port 1965, TLS).
\ This file is the engine, in standard Forth: URLs (parsing, relative
\ links), the response line, the gemtext lines, the history, the trust of
\ the certificates (TOFU). It does not talk to the network: that is the
\ word TRANSPORT, set by gemlug_tls.fs (libssl) or by a test.
\ The pages are gemtext: lines of text, links "=> url label", headings
\ "#", lists "* ", quotes ">" and blocks between lines of three backquotes.

decimal

( ---- Strings kept in buffers: a cell for the length, then the characters ---- )
1100 constant s-max
: s-buffer ( "name" -- )   create  s-max cell+ allot ;
: s! ( a n dst -- )   >r  s-max min  r>  2dup ! cell+ swap move ;
: s@ ( src -- a n )   dup cell+ swap @ ;
: s+ ( a n dst -- )   {: a n d | l :}
   d @ to l   n s-max l - min to n
   a d cell+ l + n move   l n + d ! ;
: s-clear ( dst -- )   0 swap ! ;

( ---- Little helpers on text ---- )
: index ( a n c -- i|-1 )   {: a n c :}   -1 n 0 ?do a i + c@ c = if drop i leave then loop ;
: alpha? ( c -- f )   dup [char] a [char] z 1+ within  swap [char] A [char] Z 1+ within  or ;
: digit? ( c -- f )   [char] 0 [char] 9 1+ within ;
: blank? ( c -- f )   dup 32 = swap 9 = or ;
: skip-blanks ( a n -- a' n' )   begin dup if over c@ blank? else 0 then while 1 /string repeat ;
: word-len ( a n -- k )   {: a n :}  n n 0 ?do a i + c@ blank? if drop i leave then loop ;
: prefix? ( a n pa pn -- f )   {: a n pa pn :}   n pn < if 0 exit then   a pn pa pn compare 0= ;
: number-of ( a n -- u )   0 0 2swap >number 2drop drop ;

( ---- URLs: gemini://host[:port]/path?query#fragment ---- )
: scheme-char? ( c -- f )   dup alpha? over digit? or over [char] + = or over [char] - = or swap [char] . = or ;
: has-scheme? ( a n -- f )   {: a n :}
   n 0 ?do
     a i + c@ [char] : = if i 0> unloop exit then
     a i + c@ scheme-char? 0= if 0 unloop exit then
   loop 0 ;
: gemini-url? ( a n -- f )   s" gemini://" prefix? ;
: after-scheme ( a n -- a' n' )   9 /string ;
: auth-end ( a n -- k )   {: a n :}
   n n 0 ?do
     a i + c@ dup [char] / = over [char] ? = or swap [char] # = or if drop i leave then
   loop ;
: url-authority ( a n -- a' n' )   after-scheme 2dup auth-end nip ;
: url-rest ( a n -- a' n' )   after-scheme 2dup auth-end /string ;
: last-colon ( a n -- i|-1 )   {: a n :}
   -1 n 0 ?do  a n 1- i - + c@ [char] : = if drop n 1- i - leave then  loop ;
: auth-host ( a n -- a' n' )   {: a n | k :}
   n 0> if a c@ [char] [ = if
     a n [char] ] index to k  k 0> if a 1+ k 1- exit then
   then then
   a n last-colon to k   k 0< if a n else a k then ;
: port-after ( a n -- port )   number-of dup 0= if drop 1965 then ;
: auth-port ( a n -- port )   {: a n | k :}
   n 0> if a c@ [char] [ = if
     a n [char] ] index to k
     k 0> if
       a k 1+ + n k 1+ - dup 1 > if
         over c@ [char] : = if 1 /string port-after exit then
       then 2drop
     then
     1965 exit
   then then
   a n last-colon to k
   k 0< if 1965 else a k 1+ + n k 1+ - port-after then ;

s-buffer rb      \ the result of resolve
s-buffer pb      \ a path being made
s-buffer np      \ the same path, without the . and .. segments
: seg= ( a n b m -- f )   compare 0= ;
: pop-seg ( -- )   \ takes the last segment off np
   np @ 0 ?do  np cell+ np @ 1- i - + c@ [char] / = if np @ 1- i - np ! unloop exit then  loop
   0 np ! ;
: norm-path ( -- )   \ pb, a path that starts with /, goes to np with the . and .. done
   {: | p r k n last? trail :}
   np s-clear
   pb @ 1 < if s" /" np s+ exit then
   pb s@ 1 /string to r to p   0 to trail
   begin
     p r [char] / index to k
     k 0< if r else k then to n
     k 0< to last?
     p n s" " seg= if
       last? if -1 to trail then
     else p n s" ." seg= if
       last? if -1 to trail then
     else p n s" .." seg= if
       pop-seg  last? if -1 to trail then
     else
       s" /" np s+  p n np s+  0 to trail
     then then then
     last? 0=
   while
     p n 1+ + to p   r n 1+ - to r
   repeat
   np @ 0= if s" /" np s+ else trail if s" /" np s+ then then ;

\ the path of a url and its query, apart (the query keeps its ?)
: split-query ( a n -- pa pn qa qn )   {: a n | k :}
   a n [char] ? index to k   k 0< if a n  a n + 0 else a k  a k + n k - then ;
: drop-fragment ( a n -- a' n' )   2dup [char] # index dup 0< if drop else nip then ;

\ the last slash of a text, -1 when there is none
: last-slash ( a n -- i|-1 )   {: a n :}   -1 n 0 ?do  a n 1- i - + c@ [char] / = if drop n 1- i - leave then  loop ;

\ the url that the reference ra rn means, read in the page ba bn
: resolve ( ra rn ba bn -- a n )   {: ra rn ba bn | pa pn ca cn lc :}
   ra rn drop-fragment to rn to ra
   rn 0= if ba bn drop-fragment rb s! rb s@ exit then
   ra rn has-scheme? if ra rn rb s! rb s@ exit then
   ra rn s" //" prefix? if s" gemini:" rb s!  ra rn rb s+  rb s@ exit then
   ba bn url-rest drop-fragment split-query 2drop to pn to pa    \ the path of the base
   ra rn split-query to cn to ca to rn to ra                     \ the reference: path ra rn, query ca cn
   rn 0= if
     pa pn pb s!                                                  \ only a query: the path of the base
   else ra c@ [char] / = if
     ra rn pb s!
   else
     pa pn last-slash to lc
     lc 0< if s" /" pb s! else pa lc 1+ pb s! then               \ the folder of the base
     ra rn pb s+
   then then
   s" gemini://" rb s!   ba bn url-authority rb s+
   norm-path  np s@ rb s+
   cn 0> if ca cn rb s+ then
   rb s@ ;

( ---- Percent-encoding of what the user types, for an input prompt ---- )
: hex-digit ( n -- c )   dup 10 < if [char] 0 + else 10 - [char] A + then ;
create enc 4 allot
: unreserved? ( c -- f )   dup alpha? over digit? or over [char] - = or over [char] . = or over [char] _ = or swap [char] ~ = or ;
: encode+ ( c dst -- )   {: c d :}
   c unreserved? if
     c enc c!  enc 1 d s+
   else
     [char] % enc c!  c 4 rshift hex-digit enc 1+ c!  c 15 and hex-digit enc 2 + c!  enc 3 d s+
   then ;
: encode ( a n dst -- )   {: a n d :}   n 0 ?do a i + c@ d encode+ loop ;
\ the url ba bn with the text a n as its query (what an input prompt answers)
: with-query ( a n ba bn -- a' n' )   {: a n ba bn :}
   ba bn drop-fragment split-query 2drop  rb s!
   s" ?" rb s+  a n rb encode   rb s@ ;

( ---- The response: STATUS META, a line ended by CR LF, then the body ---- )
0 value page-status
s-buffer page-meta
0 value body-a   0 value body-n
: digit-of ( c -- n )   [char] 0 - ;
: parse-response ( a n -- ior )   {: a n | k ma mn :}
   a n 10 index to k
   k 2 < if -1 exit then
   a c@ digit? a 1+ c@ digit? and 0= if -1 exit then
   a c@ digit-of 10 * a 1+ c@ digit-of + to page-status
   page-status 10 70 within 0= if -1 exit then
   a 3 + to ma   k 3 - to mn
   k 3 < if a to ma 0 to mn then
   mn 0> if ma mn 1- + c@ 13 = if mn 1- to mn then then
   ma mn page-meta s!
   a k 1+ + to body-a   n k 1+ - to body-n
   0 ;
: meta-prefix? ( a n -- f )   page-meta s@ 2swap prefix? ;
: gemtext? ( -- f )   page-meta @ 0= if -1 exit then   s" text/gemini" meta-prefix? ;
: text? ( -- f )   gemtext? s" text/" meta-prefix? or ;

( ---- Gemtext: the lines of a page ---- )
0 constant t-text   1 constant t-link   2 constant t-h1   3 constant t-h2   4 constant t-h3
5 constant t-list   6 constant t-quote  7 constant t-pre
5000 constant max-lines
create lines max-lines 5 * cells allot      \ type, text a n, url a n
0 value line-count   0 value pre?
: line-rec ( i -- a )   5 cells * lines + ;
: ln-type@ ( i -- t )   line-rec @ ;
: ln-text@ ( i -- a n )   line-rec cell+ dup @ swap cell+ @ ;
: ln-url@ ( i -- a n )   line-rec 3 cells + dup @ swap cell+ @ ;
: add-line ( type a n ua un -- )
   line-count max-lines < if
     line-count line-rec >r
     r@ 4 cells + !  r@ 3 cells + !  r@ 2 cells + !  r@ cell+ !  r> !
     line-count 1+ to line-count
   else 2drop 2drop drop then ;
: add-text ( type a n -- )   0 0 add-line ;
: parse-link ( a n -- )   {: a n | k ua un :}
   a n 2 /string skip-blanks to n to a
   a n word-len to k   a to ua  k to un
   a k + n k - skip-blanks  dup 0= if 2drop ua un then
   2>r t-link 2r> ua un add-line ;
: hash-run ( a n -- k )   {: a n :}   n n 0 ?do a i + c@ [char] # <> if drop i leave then loop ;
: parse-line ( a n -- )   {: a n | k :}
   a n s" ```" prefix? if pre? 0= to pre? exit then
   pre? if t-pre a n add-text exit then
   n 0= if t-text a n add-text exit then
   a n s" =>" prefix? if a n parse-link exit then
   a n hash-run to k
   k 1 4 within if  t-h1 k 1- +  a n k /string skip-blanks add-text exit then
   a n s" * " prefix? if t-list  a n 2 /string skip-blanks add-text exit then
   a c@ [char] > = if t-quote  a n 1 /string skip-blanks add-text exit then
   t-text a n add-text ;
: trim-cr ( a n -- a n' )   dup if 2dup 1- + c@ 13 = if 1- then then ;
: parse-gemtext ( a n -- )   {: a n | k :}
   0 to line-count   0 to pre?
   begin n 0> while
     a n 10 index to k
     k 0< if a n n else a k k 1+ then
     >r trim-cr parse-line r> to k
     a k + to a   n k - to n
   repeat ;
: link-line ( j -- i|-1 )   \ the line of the link number j (1 for the first)
   {: j | c :}   0 to c
   line-count 0 ?do
     i ln-type@ t-link = if c 1+ to c  c j = if i unloop exit then then
   loop -1 ;
: link-count ( -- n )   0  line-count 0 ?do i ln-type@ t-link = if 1+ then loop ;

( ---- Asking for a page ---- )
\ TRANSPORT sends the request line and brings back all the answer:
\ ( host-a host-n port request-a request-n -- answer-a answer-n ior )
defer transport
: no-transport ( ha hn port qa qn -- ra rn ior )   2drop 2drop drop 0 0 -30 ;
' no-transport is transport
s-buffer req   create crlf 13 c, 10 c,
s-buffer cur-url      \ the address being asked for
s-buffer shown-url    \ the address of the page on the screen
: fetch-once ( ua un -- ior )   {: ua un :}
   ua un gemini-url? 0= if -3 exit then
   un 1024 > if -2 exit then
   ua un req s!   crlf 2 req s+
   ua un url-authority  2dup auth-port >r  auth-host  r>
   req s@ transport  ( ra rn ior )
   ?dup if nip nip exit then
   parse-response ;
: redirect? ( -- f )   page-status 30 40 within ;
5 constant max-redirects
: gem-get ( ua un -- ior )   {: | hops :}   cur-url s!   0 to hops
   begin
     cur-url s@ fetch-once ?dup if exit then
     redirect?
   while
     hops max-redirects < 0= if -4 exit then   hops 1+ to hops
     page-meta s@ cur-url s@ resolve cur-url s!
   repeat 0 ;

( ---- The history: the pages left, to go back ---- )
32 constant max-back
create back-tab max-back s-max cell+ * allot
0 value back-n
: back-slot ( i -- a )   s-max cell+ * back-tab + ;
: push-back ( a n -- )
   back-n max-back = if
     max-back 1 do i back-slot s@ i 1- back-slot s! loop   back-n 1- to back-n
   then
   back-n back-slot s!   back-n 1+ to back-n ;
\ asks for a page and, when it comes, shows it: the old one goes to the history
: navigate ( ua un -- ior )   gem-get dup if exit then
   page-status 20 30 within if
     shown-url @ if shown-url s@ cur-url s@ compare if shown-url s@ push-back then then
     cur-url s@ shown-url s!
   then ;
: go-back ( -- ior )   back-n 0= if -5 exit then
   back-n 1- to back-n   back-n back-slot s@ gem-get dup if exit then
   drop  cur-url s@ shown-url s!  0 ;
: forget-history ( -- )   0 to back-n  shown-url s-clear ;

( ---- Trust on first use: the fingerprint of the certificate of each host ---- )
128 constant max-known
create known-tab max-known s-max cell+ * allot
0 value known-n
s-buffer tofu-path
: known-slot ( i -- a )   s-max cell+ * known-tab + ;
: known-find ( ha hn -- i|-1 )   {: ha hn :}
   known-n 0 ?do
     i known-slot s@ ha hn prefix? if
       i known-slot s@ drop hn + c@ 32 = if i unloop exit then
     then
   loop -1 ;
: known-fp ( i -- a n )   known-slot s@ 2dup 32 index 1+ /string ;
: tofu-save ( -- )   tofu-path @ 0= if exit then
   tofu-path s@ w/o create-file if drop exit then
   {: f :}   known-n 0 ?do i known-slot s@ f write-line drop loop   f close-file drop ;
: tofu-load ( a n -- )   tofu-path s!   0 to known-n
   tofu-path s@ r/o open-file if drop exit then
   {: f | go :}   -1 to go
   begin  go known-n max-known < and  while
     known-n known-slot cell+ 400 f read-line  ( n flag ior )
     if 2drop 0 to go else
       0= if drop 0 to go else  known-n known-slot !  known-n 1+ to known-n then
     then
   repeat
   f close-file drop ;
: tofu-trust ( ha hn fa fn -- )   {: ha hn fa fn | i :}
   ha hn known-find to i
   i 0< if known-n to i  known-n max-known < if known-n 1+ to known-n else exit then then
   ha hn i known-slot s!   s"  " i known-slot s+   fa fn i known-slot s+
   tofu-save ;
\ 0 new host (now trusted), 1 the certificate is the known one, 2 it changed
: cert-check ( ha hn fa fn -- 0|1|2 )   {: ha hn fa fn | i :}
   ha hn known-find to i
   i 0< if ha hn fa fn tofu-trust 0 exit then
   i known-fp fa fn compare 0= if 1 else 2 then ;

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

\ Tests of the engine gemlug.fs, without network (a mock TRANSPORT):
\   lugforth examples/utils/gemlug/gemlug_tests.fs   (the output ends with PASS)
\ The engine is read line by line and evaluated with the layers of Lugforth
\ off (layers-base): it uses the words of the Forth 2012 standard only.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;
: ts= ( a n b m -- )   1 tn +!  2over 2over compare if
    ." FAIL test " tn @ . ." got [" 2over type ." ] expected [" 2dup type ." ]" cr  1 tfail +!
  then 2drop 2drop ;

( ---- Loading with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/utils/gemlug/" path-buf swap move  path-buf 22 + r@ move
   path-buf r@ 22 + r/o open-file 0= if r> drop exit then drop
   path-buf 22 + r> r/o open-file throw ;
: load-standard ( a n -- )
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
[defined] layers-base [if] layers-base [then]
s" gemlug.fs" ' load-standard catch
s" gemlug_known.fs" ' load-standard catch
[defined] layers-all [if] layers-all [then]
0 t=  0 t=   \ 1, 2: the engine and the known hosts loaded with the standard words alone

( ---- URLs ---- )
s" gemini://h.org:1966/a?b" url-authority s" h.org:1966" ts=
s" gemini://h.org:1966/a?b" url-authority auth-host s" h.org" ts=
s" gemini://h.org:1966/a?b" url-authority auth-port 1966 t=
s" gemini://h.org/a" url-authority auth-port 1965 t=
s" gemini://h.org" url-authority s" h.org" ts=
s" gemini://[::1]:7000/x" url-authority auth-host s" ::1" ts=
s" gemini://[::1]:7000/x" url-authority auth-port 7000 t=
s" gemini://[::1]/x" url-authority auth-port 1965 t=
s" gemini://h.org/a?b" url-rest s" /a?b" ts=
s" gemini://h.org?b" url-rest s" ?b" ts=
s" gemini://h.org/" gemini-url? -1 t=   s" http://h.org/" gemini-url? 0 t=
s" gemini:/h" gemini-url? 0 t=   s" gem" gemini-url? 0 t=
s" mailto:a@b" has-scheme? -1 t=   s" a/b:c" has-scheme? 0 t=   s" a.gmi" has-scheme? 0 t=   s" :x" has-scheme? 0 t=

( ---- Relative links ---- )
s" ../c/d.gmi" s" gemini://h.org/a/b/e.gmi" resolve s" gemini://h.org/a/c/d.gmi" ts=
s" d.gmi" s" gemini://h.org/a/b/e.gmi" resolve s" gemini://h.org/a/b/d.gmi" ts=
s" /x?y=1" s" gemini://h.org:1966/a/b" resolve s" gemini://h.org:1966/x?y=1" ts=
s" ?q" s" gemini://h.org/a/b?old" resolve s" gemini://h.org/a/b?q" ts=
s" //o.net/z" s" gemini://h.org/a" resolve s" gemini://o.net/z" ts=
s" gopher://g/" s" gemini://h.org/a" resolve s" gopher://g/" ts=
s" .." s" gemini://h.org/a/b/c" resolve s" gemini://h.org/a/" ts=
s" f" s" gemini://h.org" resolve s" gemini://h.org/f" ts=
s" ./g/./h/../i" s" gemini://h.org/a/" resolve s" gemini://h.org/a/g/i" ts=
s" ../../../up" s" gemini://h.org/a/b" resolve s" gemini://h.org/up" ts=
s" " s" gemini://h.org/a#frag" resolve s" gemini://h.org/a" ts=
s" /a/b/" s" gemini://h.org/" resolve s" gemini://h.org/a/b/" ts=
s" dir/" s" gemini://h.org/a/b" resolve s" gemini://h.org/a/dir/" ts=
s" x#frag" s" gemini://h.org/a/b" resolve s" gemini://h.org/a/x" ts=
s" a//b" s" gemini://h.org/" resolve s" gemini://h.org/a/b" ts=

( ---- What the user types, for an input prompt ---- )
s" hello world/?" s" gemini://h.org/ask?old#f" with-query s" gemini://h.org/ask?hello%20world%2F%3F" ts=

( ---- The response ---- )
s\" 20 text/gemini; lang=fr\r\n# Hi" parse-response 0 t=   page-status 20 t=
page-meta s@ s" text/gemini; lang=fr" ts=
body-n 4 t=   body-a body-n s" # Hi" ts=   gemtext? -1 t=   text? -1 t=
s\" 51 Not found\n" parse-response 0 t=   page-status 51 t=   page-meta s@ s" Not found" ts=
s\" 20\n" parse-response 0 t=   page-meta @ 0 t=   gemtext? -1 t=
s\" 99 x\n" parse-response -1 t=
s\" 2x y\n" parse-response -1 t=
s\" 20 image/png\r\n" parse-response 0 t=   gemtext? 0 t=   text? 0 t=
s" no newline" parse-response -1 t=
s\" 5\n" parse-response -1 t=

( ---- Gemtext ---- )
s\" # Title\nSome text\n\n=> /a  A link\n=>gemini://x.org/\n=> rel\n## Two\n#### four\n###Three\n* one\n> quote\n```alt\n=> not a link\n# not a title\n```\nend\n"
parse-gemtext
line-count 14 t=
0 ln-type@ t-h1 t=   0 ln-text@ s" Title" ts=
1 ln-type@ t-text t=   1 ln-text@ s" Some text" ts=
2 ln-type@ t-text t=   2 ln-text@ nip 0 t=
3 ln-type@ t-link t=   3 ln-text@ s" A link" ts=   3 ln-url@ s" /a" ts=
4 ln-type@ t-link t=   4 ln-text@ s" gemini://x.org/" ts=   4 ln-url@ s" gemini://x.org/" ts=
5 ln-type@ t-link t=   5 ln-url@ s" rel" ts=
6 ln-type@ t-h2 t=   6 ln-text@ s" Two" ts=
7 ln-type@ t-text t=   7 ln-text@ s" #### four" ts=
8 ln-type@ t-h3 t=   8 ln-text@ s" Three" ts=
9 ln-type@ t-list t=   9 ln-text@ s" one" ts=
10 ln-type@ t-quote t=   10 ln-text@ s" quote" ts=
11 ln-type@ t-pre t=   11 ln-text@ s" => not a link" ts=
12 ln-type@ t-pre t=   13 ln-type@ t-text t=   13 ln-text@ s" end" ts=
link-count 3 t=   1 link-line 3 t=   3 link-line 5 t=   4 link-line -1 t=
\ a last line without a newline, CR LF, nothing at all
s" a" parse-gemtext line-count 1 t=
s" " parse-gemtext line-count 0 t=
s\" a\r\nb" parse-gemtext line-count 2 t=   0 ln-text@ s" a" ts=   1 ln-text@ s" b" ts=

( ---- Asking for a page: a mock transport ---- )
0 value calls   0 value last-port
s-buffer last-req   s-buffer last-host   create canned 200 allot   0 value canned#
: canned! ( a n -- ra rn ior )   dup to canned#  canned swap move  canned canned# 0 ;
: mock ( ha hn port qa qn -- ra rn ior )
   calls 1+ to calls   last-req s!  to last-port  last-host s!
   last-req s@ s\" gemini://h.org/old\r\n" compare 0= if s\" 31 /new\r\n" canned! exit then
   last-req s@ s\" gemini://h.org/new\r\n" compare 0= if s\" 20 text/gemini\r\n# New\r\n" canned! exit then
   last-req s@ s\" gemini://h.org/loop\r\n" compare 0= if s\" 31 /loop\r\n" canned! exit then
   last-req s@ s\" gemini://h.org:77/ask\r\n" compare 0= if s\" 10 Name?\r\n" canned! exit then
   last-req s@ s\" gemini://h.org/gone\r\n" compare 0= if s\" 20 text/gemini\r\nGone\r\n" canned! exit then
   s\" 51 nope\r\n" canned! ;
' mock is transport
s" gemini://h.org/new" gem-get 0 t=   page-status 20 t=   body-a 5 s" # New" ts=
last-host s@ s" h.org" ts=   last-port 1965 t=   last-req s@ s\" gemini://h.org/new\r\n" ts=
s" gemini://h.org/old" gem-get 0 t=   page-status 20 t=   cur-url s@ s" gemini://h.org/new" ts=   calls 3 t=
s" gemini://h.org/loop" gem-get -4 t=
s" gemini://h.org/zzz" gem-get 0 t=   page-status 51 t=   page-meta s@ s" nope" ts=
s" gemini://h.org:77/ask" gem-get 0 t=   page-status 10 t=   page-meta s@ s" Name?" ts=   last-port 77 t=
s" http://h.org/" gem-get -3 t=
create long 1100 allot   long 1100 97 fill   s" gemini://h.org/" long swap move
long 1100 gem-get -2 t=   long 20 gem-get 0 t=

( ---- The history ---- )
forget-history
s" gemini://h.org/new" navigate 0 t=   back-n 0 t=   shown-url s@ s" gemini://h.org/new" ts=
s" gemini://h.org/gone" navigate 0 t=   back-n 1 t=   shown-url s@ s" gemini://h.org/gone" ts=
s" gemini://h.org/gone" navigate 0 t=   back-n 1 t=
s" gemini://h.org/zzz" navigate 0 t=   back-n 1 t=   shown-url s@ s" gemini://h.org/gone" ts=
go-back 0 t=   back-n 0 t=   shown-url s@ s" gemini://h.org/new" ts=
go-back -5 t=

( ---- Trust on first use ---- )
0 to known-n
s" h.org" s" aa:bb" cert-check 0 t=   known-n 1 t=
s" h.org" s" aa:bb" cert-check 1 t=
s" h.org" s" cc:dd" cert-check 2 t=
s" h.org" s" cc:dd" cert-check 2 t=
s" other.org" s" cc:dd" cert-check 0 t=   known-n 2 t=
s" h.org" s" cc:dd" tofu-trust   s" h.org" s" cc:dd" cert-check 1 t=   known-n 2 t=
s" h.o" s" cc:dd" cert-check 0 t=   \ a host that starts the same is another host
s" /tmp/gemlug_known_test" delete-file drop
s" /tmp/gemlug_known_test" tofu-load   known-n 0 t=
s" h.org" s" 11:22" cert-check 0 t=   s" h.org" s" 11:22" cert-check 1 t=
s" /tmp/gemlug_known_test" tofu-load   known-n 1 t=   s" h.org" s" 11:22" cert-check 1 t=
s" h.org" s" 33:44" cert-check 2 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

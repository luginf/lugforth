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


\ Tests of ui_live.fs, in a window that is never shown (needs a ui library):
\   LUGFORTH_UI=$PWD/out/iup/liblugiup.so xvfb-run -a out/posix/lugforth examples/utils/ui_live_tests.fs
\ In the browser: terminal.html?run=ui_live.fs, driven over CDP (docs/en/dev/FEATURES.md).

0 value live-test
include ../games/ui_prefs.fs   -1 to pf-off   \ the tests keep nothing
include ui_live.fs
build

0 value passed   0 value failed
: check ( f a n -- )
   rot if 2drop 1 +to passed else ." FAIL: " type cr 1 +to failed then ;
: out$ ( -- a n )   w-out ui-text@ ;
: has? ( a n b m -- f )   search nip nip ;
: run-text ( a n -- )   w-code ui-text!  run ;

s" 2 3 + ." run-text   out$ s" 5" has?  s" printed text comes out" check
s" 2 3 +" run-text   out$ s" ok  stack: 5" str=  s" what is left on the stack" check
s" " run-text   out$ s" ok" str=  s" nothing: ok" check
s" 1 -2 3" run-text   out$ s" ok  stack: 1 -2 3" str=  s" three values, in order" check
depth 0= s" the stack is left empty" check
s" : sq dup * ; 9 sq ." run-text   out$ s" 81" has?  s" a definition" check
s" 4 sq ." run-text   out$ s" 16" has?  s" kept for the next Run" check
s" no-such-word" run-text   out$ s" error -13" has?  s" an unknown word" check
s" 1 0 /" run-text   out$ s" error" has?  s" a division by zero" check
s" 7 ." run-text   out$ s" 7" has?  s" type is back after an error" check
' type defer@ ' live-type <> s" type is restored" check
windowed? s" Run windowed: ticked at first" check
[defined] web [if] 0 w-windowed ui-value! [then]
s" 3 4 + ." run-text   out$ s" 7" has?  s" Run without a window of its own" check
[defined] web [if] -1 w-windowed ui-value! [then]
s" ui_live_test.tmp" w/o create-file throw value tmp
s" : x 1 ;" tmp write-file throw  tmp close-file throw
s" ui_live_test.tmp" ui-tf-read  s" : x 1 ;" str=  s" a file is read" check
s" ui_live_test.tmp" delete-file drop
words-shown s" the word list is shown at first" check
toggle-words  words-shown 0= s" the word list folded" check
toggle-words  words-shown s" and shown again" check
10 size! bigger code-size 12 = s" bigger text" check
smaller smaller code-size 8 = s" smaller text" check
2 size! code-size 6 = s" the size stops at 6" check
10 size!
sample sample# s" square" has?  s" the first text" check

passed . ." passed, " failed . ." failed" cr
failed 0= if ." PASS " passed . cr then
bye

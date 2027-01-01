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


\ Tests of ui_edit.fs, in a window that is never shown (needs a ui library).
\ It writes ui_edit_*.tmp files in the current folder and deletes them:
\   LUGFORTH_UI=$PWD/out/iup/liblugiup.so xvfb-run -a out/posix/lugforth examples/utils/ui_edit_tests.fs

0 value edit-test
include ../games/ui_prefs.fs   -1 to pf-off
include ui_edit.fs

0 value asked   0 value answer   0 value told
: fake-ask ( a n -- f )   2drop 1 +to asked answer ;
: fake-message ( a n -- )   2drop 1 +to told ;
' fake-ask is ui-ask   ' fake-message is ui-message

build  first-tab

0 value passed   0 value failed
: check ( f a n -- )
   rot if 2drop 1 +to passed else ." FAIL: " type cr 1 +to failed then ;
: put ( a n name m -- )   write-all 0= if ." cannot write a test file" cr then ;
create got 70000 allot
: same? ( a n name m -- f )   \ the file holds exactly a n
   read-all 0= if 2drop 0 exit then
   {: a n buf len :}  a n buf len str=  buf free drop ;

: a$ s" ui_edit_a.tmp" ;   : b$ s" ui_edit_b.tmp" ;   : c$ s" ui_edit_c.tmp" ;
create one 64 allot   0 value one#
: one+ ( c -- )   one one# + c!  1 +to one# ;
\ ": x 1 ;" with a UTF-8 letter and two ends of line
: make-one   s" \ caf" dup >r one swap cmove r> to one#  195 one+ 169 one+  10 one+ ;
make-one
create big 60000 allot
: make-big   60000 0 do i 60 mod 59 = if 10 else [char] a then big i + c! loop ;
make-big
one one# a$ put   big 60000 b$ put

tabs# 1 =  0 pristine? and  s" one empty tab at first" check
a$ open-path
tabs# 1 = s" a file takes the place of the empty tab" check
0 dirty? 0=  s" as on the disk: not marked" check
b$ open-path
tabs# 2 =  cur 1 = and  s" a second file, a second tab" check
w-code ui-text@ big 60000 str=  s" a large file whole in the box" check
a$ open-path   tabs# 2 =  cur 0= and  s" already open: its tab is shown" check
s" changed" w-code ui-text!
0 dirty?  s" typed: marked" check
1 switch  0 dirty?  s" still marked from another tab" check
1 dirty? 0=  s" the other is not" check
0 switch  w-code ui-text@ s" changed" str=  s" the text is still there" check
one one# w-code ui-text!  0 dirty? 0=  s" put back: not marked" check
s" changed" w-code ui-text!  save
s" changed" a$ same?  s" saved" check
big 60000 b$ same?  s" the other file untouched" check
1 switch  save  big 60000 b$ same?  s" saved again byte for byte" check
new-file   tabs# 3 =  s" a new tab" check
s" new text" w-code ui-text!
: fake-name c$ ;   ' fake-name is ui-file-save
save   s" new text" c$ same?  s" saved under the name asked" check
cur tab-name c$ str=  s" the tab takes the name" check
\ a file that the box would change is not opened
create bad 3 allot   char a bad c!  0 bad 1+ c!  char b bad 2 + c!
bad 3 s" ui_edit_d.tmp" put
0 to told   cur value before
s" ui_edit_d.tmp" open-path
told 1 =  tabs# 3 = and  cur before = and  s" a zero byte: refused" check
w-code ui-text@ s" new text" str=  s" the tab shown is as it was" check
\ closing
0 switch  s" lost" w-code ui-text!
0 to answer  0 to asked  close-file!
asked 1 =  tabs# 3 = and  s" not saved: asked, and kept" check
-1 to answer  close-file!
tabs# 2 =  s" closed after a yes" check
s" changed" a$ same?  s" closing writes nothing" check
0 path-of b$ str=  1 path-of c$ str= and  s" the tabs moved up" check
1 switch  s" typed" w-code ui-text!  0 to answer  0 to asked  quit-editor
asked 1 =  s" quitting with a file not saved: asked" check
s" new text" w-code ui-text!  0 switch
0 to asked  close-file!  close-file!
asked 0=  tabs# 1 = and  0 pristine? and  s" the last one closed leaves an empty tab" check
toggle-wrap  wrapped  s" word wrap on" check
toggle-wrap  wrapped 0= s" and off" check
8 0 do new-file loop
tabs# 8 =  s" eight tabs at most" check

a$ delete-file drop  b$ delete-file drop  c$ delete-file drop  s" ui_edit_d.tmp" delete-file drop
passed . ." passed, " failed . ." failed" cr
failed 0= if ." PASS " passed . cr then
bye

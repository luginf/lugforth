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


\ A text editor in a window, in the manner of SciTE: several files in tabs,
\ Forth in colours with the list of its words beside it.
\   lugforth examples/utils/ui_edit.fs     (needs a ui library: docs/en/10_UI.md)
\ Ctrl+N new, Ctrl+O open, Ctrl+S save, Ctrl+W close the tab, Ctrl+PgUp and
\ Ctrl+PgDn the tab before and after. A star marks a file not saved.
\ A file that the box cannot give back byte for byte (not UTF-8, a zero byte)
\ is not opened: saving it would change it.
\ Limits of the ui words it is made with: the tabs are buttons (8 at most); a
\ change of tab puts the cursor back at the top; every file gets the colours
\ of Forth.

ui

include ../games/ui_prefs.fs

0 value w-code   0 value w-status

( ---- The tabs: a path, the text as it is, the text as on the disk ---- )
8 constant max-tabs
256 constant path-max
create t-path max-tabs path-max * allot
create t-path# max-tabs cells allot
create t-text max-tabs cells allot   create t-len max-tabs cells allot
create t-saved max-tabs cells allot  create t-saved# max-tabs cells allot
create t-new max-tabs cells allot    \ the number of a file with no name yet
create t-button max-tabs cells allot
create t-shown max-tabs cells allot   \ is the button shown
0 value tabs#   0 value cur   0 value news

: t[] ( i array -- a )   swap cells + ;
: path-of ( i -- a n )   dup path-max * t-path +  swap t-path# t[] @ ;
: path! ( a n i -- )   {: a n i :}
   n path-max min to n  a  i path-max * t-path +  n cmove  n i t-path# t[] ! ;
: text-of ( i -- a n )   dup t-text t[] @  swap t-len t[] @ ;
: saved-of ( i -- a n )   dup t-saved t[] @  swap t-saved# t[] @ ;
\ a copy of a n in place of the block kept at pa pn
: keep! {: a n pa pn :}
   n 1 max allocate throw {: b :}
   a b n cmove   pa @ ?dup if free throw then   b pa !  n pn ! ;
: text! ( a n i -- )   dup t-text t[] swap t-len t[] keep! ;
: saved! ( a n i -- )   dup t-saved t[] swap t-saved# t[] keep! ;

\ what the box holds is the text of the tab shown
: stash ( -- )   tabs# if w-code ui-text@ cur text! then ;
: dirty? ( i -- f )   dup cur = if stash then  dup text-of rot saved-of str= 0= ;
: any-dirty? ( -- f )   0 tabs# 0 ?do i dirty? or loop ;

( ---- Names ---- )
: base-name ( a n -- a' n' )
   begin 2dup s" /" search while 1 /string 2swap 2drop repeat 2drop ;
create name$ 280 allot   0 value name#
: name0 ( -- )   0 to name# ;
: name+ ( a n -- )   280 name# - min  tuck name$ name# + swap cmove  +to name# ;
: num$ ( u -- a n )   0 <# #s #> ;
: new-name ( k -- a n )   name0 s" new " name+  num$ name+  name$ name# ;
: tab-name ( i -- a n )
   dup path-of nip if path-of base-name exit then
   t-new t[] @ new-name ;
: ends? ( a n b m -- f )   {: a n b m :}
   n m < if 0 exit then  a n m - + m b m str= ;
: forth-name? {: a n :}   ( a n -- f )
   a n s" .fs" ends?  a n s" .fth" ends? or  a n s" .4th" ends? or
   a n s" .forth" ends? or  a n s" .f" ends? or ;
: forth-file? ( i -- f )   path-of dup if forth-name? else 2drop -1 then ;

( ---- What the window shows of the tabs ---- )
: mark ( a n f -- a' n' )   \ the name, with a star when not saved
   >r  over name$ <> if name0 name+ else to name# drop then
   r> if s"  *" name+ then  name$ name# ;
: tab-label ( i -- a n )   dup tab-name  rot dirty? mark ;
create label$ 300 allot
: bracket {: a n :}   ( a n -- a' n' )
   [char] [ label$ c!  a label$ 1+ n cmove  [char] ] label$ 1+ n + c!  label$ n 2 + ;
: shown-label ( i -- a n )   dup tab-label  rot cur = if bracket then ;
: relabel {: a n w :}   ( a n w -- )   w ui-text@ a n str= 0= if a n w ui-text! then ;
: button-of ( i -- w )   t-button t[] @ ;
: show-button {: f i :}   ( f i -- )   \ only a change: asked again, the box loses the focus
   f  i t-shown t[] @  <> if f i button-of ui-visible!  f i t-shown t[] ! then ;
: refresh-tab ( i -- )
   dup tabs# < if dup shown-label 2 pick button-of relabel then
   dup tabs# < swap show-button ;
: refresh-tabs ( -- )   max-tabs 0 do i refresh-tab loop ;
create status$ 300 allot   0 value status#
: status+ ( a n -- )   300 status# - min  tuck status$ status# + swap cmove  +to status# ;
: refresh-status ( -- )
   0 to status#
   cur path-of dup if status+ else 2drop s" (no name yet)" status+ then
   cur forth-file? if s"    Forth" else s"    text" then status+
   status$ status# w-status ui-text!
   cur tab-name ui-title! ;

: show ( i -- )   \ the tab i in the box
   to cur  cur text-of w-code ui-text!
   cur forth-file? w-code ui-visible!
   refresh-tabs  refresh-status ;
: switch ( i -- )   dup tabs# >= over cur = or if drop exit then  stash show ;
: next-tab ( -- )   tabs# 1 > if cur 1+ tabs# mod switch then ;
: prev-tab ( -- )   tabs# 1 > if cur 1- tabs# + tabs# mod switch then ;

( ---- New, close ---- )
: full? ( -- f )   tabs# max-tabs = dup if s" Eight files are open already: close one." ui-message then ;
: add-tab ( -- i )   \ an empty tab at the end, not shown yet
   tabs#  dup t-path# t[] 0 swap !  s" " 2 pick text!  s" " 2 pick saved!
   0 over t-new t[] !  1 +to tabs# ;
: new-file ( -- )
   full? if exit then  stash
   add-tab  1 +to news  news over t-new t[] !  show ;
: move-tab {: from to :}   \ the fields of from over those of to
   from path-of to path!
   from text-of to text!   from saved-of to saved!
   from t-new t[] @ to t-new t[] ! ;
: drop-tab {: k :}
   tabs# 1- k ?do i 1+ i move-tab loop  -1 +to tabs#
   tabs# 0= if 0 to cur  add-tab drop  1 +to news  news 0 t-new t[] !  0 show exit then
   k tabs# 1- min show ;
: close-file! ( -- )
   cur dirty? if s" This file is not saved. Close it anyway?" ui-ask 0= if exit then then
   stash  cur drop-tab ;

( ---- Reading and writing ---- )
0 value rd-fid   0 value rd-size   0 value rd-buf
: rd-close ( -- )   rd-fid close-file drop ;
: rd-give-up ( -- false )   rd-buf free drop  0 ;
: read-open ( -- buf len true | false )   \ rd-fid is open
   rd-fid file-size if 2drop rd-close 0 exit then  drop to rd-size
   rd-size 1 max allocate if drop rd-close 0 exit then  to rd-buf
   rd-buf rd-size rd-fid read-file   ( got ior )
   rd-close  swap rd-size <> or if rd-give-up exit then
   rd-buf rd-size -1 ;
: read-all ( a n -- buf len true | false )
   r/o bin open-file if drop 0 exit then to rd-fid  read-open ;
: write-open ( a n -- f )   rd-fid write-file 0=  rd-fid close-file 0=  and ;
: write-all ( text path -- f )
   w/o bin create-file if drop 2drop 0 exit then to rd-fid  write-open ;

: find-open ( a n -- i | -1 )
   tabs# 0 ?do  2dup i path-of str= if 2drop i unloop exit then  loop  2drop -1 ;
: pristine? ( i -- f )   \ no name, nothing typed: a file opened takes its place
   dup path-of nip 0= over dirty? 0= and  swap text-of nip 0= and ;

create new-path path-max allot   0 value new-path#
0 value in-buf   0 value in-len
: in-drop ( -- )   in-buf free drop ;
: back-to-cur ( -- )   cur text-of w-code ui-text! ;
: kept? ( -- f )   \ the box must give back what it is given
   in-buf in-len w-code ui-text!  w-code ui-text@ in-buf in-len str= ;
0 value reuse   \ asked before the box is given the file: it no longer holds the tab then
: take-tab ( -- f )   \ the tab the file goes in
   reuse if -1 exit then
   full? if 0 exit then  add-tab to cur  -1 ;
: fill-tab ( -- )
   new-path new-path# cur path!  in-buf in-len cur text!  in-buf in-len cur saved!
   0 cur t-new t[] ! ;
: place ( -- )   \ in-buf, read from new-path, in a tab
   kept? 0= if
      back-to-cur
      s" Not opened: this file is not UTF-8 text, saving it here would change it." ui-message exit
   then
   take-tab 0= if back-to-cur exit then
   fill-tab  cur show ;
: open-new ( -- )
   new-path new-path# read-all 0= if s" This file cannot be read." ui-message exit then
   to in-len to in-buf
   stash  cur pristine? to reuse  place  in-drop ;
: open-path ( a n -- )
   path-max min  dup to new-path#  new-path swap cmove
   new-path new-path# find-open  dup 0< if drop open-new else switch then ;
: open-file! ( -- )   ui-file-open dup if open-path else 2drop then ;

create as-path path-max allot   0 value as-path#
: save-to ( a n -- f )   \ the tab shown, under that path
   path-max min  dup to as-path#  as-path swap cmove
   stash  cur text-of as-path as-path# write-all 0= if
      s" The file could not be written." ui-message  0 exit then
   cur text-of cur saved!
   as-path as-path# cur path!
   cur forth-file? w-code ui-visible!  refresh-tabs  refresh-status  -1 ;
: save-as ( -- )   ui-file-save dup if save-to drop else 2drop then ;
: save ( -- )   cur path-of dup if save-to drop else 2drop save-as then ;

: quit-editor ( -- )
   any-dirty? if s" Some files are not saved. Quit anyway?" ui-ask 0= if exit then then
   ui-quit ;

( ---- The buttons of the tabs, the keys ---- )
: tab0 0 switch ;   : tab1 1 switch ;   : tab2 2 switch ;   : tab3 3 switch ;
: tab4 4 switch ;   : tab5 5 switch ;   : tab6 6 switch ;   : tab7 7 switch ;
create tab-acts ' tab0 , ' tab1 , ' tab2 , ' tab3 , ' tab4 , ' tab5 , ' tab6 , ' tab7 ,

: ctrl ( c -- k )   ui-k-ctrl or ;
: on-key ( -- )
   ui-key
   dup [char] N ctrl = if drop new-file exit then
   dup [char] O ctrl = if drop open-file! exit then
   dup [char] S ctrl = if drop save exit then
   dup [char] W ctrl = if drop close-file! exit then
   dup ui-k-pgdn ctrl = if drop next-tab exit then
   dup ui-k-pgup ctrl = if drop prev-tab exit then
   drop ;

( ---- The colours and the size, as in ui_live.fs ---- )
0 value theme   \ 0 Default, 1 Color Forth, 2 Solarized
: scheme ( n -- n' )
   ui-dark@ if  dup 0= if drop 0 exit then  1 = if 1 else 3 then
   else  dup 0= if drop 2 exit then  1 = if 4 else 5 then then ;
: set-theme ( n -- )   dup to theme  dup s" theme" pref!  scheme ui-code-theme! ;
: theme-default ( -- )   0 set-theme ;
: theme-colorforth ( -- )   1 set-theme ;
: theme-solarized ( -- )   2 set-theme ;
0 value wrapped   0 value w-wrap
: set-wrap ( f -- )   dup to wrapped  dup 1 and s" wrap" pref!  dup ui-code-wrap!
   w-wrap if w-wrap ui-value! else drop then ;
: toggle-wrap ( -- )   wrapped 0= set-wrap ;
: dark-01 ( -- n )   ui-dark@ if 1 else 0 then ;
: dark-changed ( -- )   dark-01 s" dark" pref!  theme set-theme ;
: toggle-dark ( -- )   ui-dark@ 0= ui-dark! ;
10 value code-size
: size! ( n -- )   6 max 40 min dup to code-size  dup s" size" pref!  ui-code-size! ;
: bigger ( -- )   code-size 2 + size! ;
: smaller ( -- )   code-size 2 - size! ;

( ---- The window ---- )
defer again
: tick ( -- )   refresh-tabs  300 ['] again ui-after ;   \ the stars follow what is typed
' tick is again

: build ( -- )
   s" Lugforth editor" ui-window
     ui-row[
       max-tabs 0 do  s" new" tab-acts i cells + @ ui-button  ui-last i t-button t[] !  -1 i t-shown t[] !  loop
     ]ui-row
     ui-code to w-code
     s" " ui-label  ui-last to w-status
   s" File" ui-menu[
     s" New   Ctrl+N" ['] new-file ui-item
     s" Open   Ctrl+O" ['] open-file! ui-item
     s" Save   Ctrl+S" ['] save ui-item
     s" Save as" ['] save-as ui-item
     s" Close   Ctrl+W" ['] close-file! ui-item
     s" Quit" ['] quit-editor ui-item
   ]ui-menu
   s" View" ui-menu[
     s" Next tab" ['] next-tab ui-item
     s" Previous tab" ['] prev-tab ui-item
     s" Default colours" ['] theme-default ui-item
     s" Color Forth" ['] theme-colorforth ui-item
     s" Solarized" ['] theme-solarized ui-item
     s" Dark mode" ['] toggle-dark ui-item
     s" Word wrap" ['] toggle-wrap ui-check-item to w-wrap
     s" Bigger text" ['] bigger ui-item
     s" Smaller text" ['] smaller ui-item
   ]ui-menu
   ['] on-key ui-onkey
   ['] quit-editor ui-onclose ;

: keep-view ( -- )   \ what the last run kept (the file may say anything: checked)
   s" edit" prefs-app
   dark-01 s" dark" pref@  dup dark-01 <> if 0<> ui-dark! else drop then
   0 s" theme" pref@  dup 0 3 within if to theme else drop then
   ['] dark-changed ui-ondark  dark-changed
   10 s" size" pref@ size!
   0 s" wrap" pref@ 0<> set-wrap ;
: first-tab ( -- )
   t-text max-tabs cells erase  t-saved max-tabs cells erase
   1 to news  add-tab drop  news 0 t-new t[] !  0 show ;

[defined] edit-test [if] [else]   \ ui_edit_tests.fs builds the window itself
build  keep-view  first-tab
\ the files named after the program
: open-arguments ( -- )   argc 2 ?do i argv open-path loop ;
open-arguments  tick
ui-run
bye
[then]

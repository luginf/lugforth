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

\ A file manager with two panels, after Midnight Commander and xfe, in a window of the
\ ui words (docs/en/10_UI.md). The last panel you clicked is the active one: Copy and Move
\ send the chosen line to the folder of the other panel.
\   lugforth examples/utils/ui_filer.fs
\ A folder is shown [in brackets], a line ".." goes up. A double click (or Open, or Enter)
\ goes into a folder, or opens a file: a text (its content is looked at, not its name)
\ in writhdeck, in a window of the desktop, or in a terminal of its own outside it; anything else asks
\ with what ("Open with": writhdeck, a Forth program to run, the default application
\ of the system, or a command typed). Up goes up (or Backspace). The box beside the
\ buttons holds a name for New folder and Rename, or a path for Go. Delete asks first
\ and takes a folder with everything in it. What it does to the files is in filer_ops.fs.
\ A name.lug or name.zip is shown and entered as a folder; "Open with" still takes it as a file.
\ The desktop gives the hooks fx-open-text and fx-open-forth ( a n -- ) before this file.

ui

[defined] fo-copy 0= [if] include filer_ops.fs [then]

\ what opens a text, and what runs a Forth file: the desktop has its own (before this file),
\ else the system's default application, and nothing for Forth
also posix z" system" 1 sysfunc fx-system previous
create fx-cmd 1700 allot   0 value fx-cmd#
: fx-cmd+ ( a n -- )   1690 fx-cmd# - min dup >r fx-cmd fx-cmd# + swap cmove r> +to fx-cmd# ;
: fx-quoted ( a n -- )   \ in single quotes for the shell
   s" '" fx-cmd+
   0 ?do
     dup i + c@ [char] ' = if s" '\''" fx-cmd+ else dup i + 1 fx-cmd+ then
   loop drop
   s" '" fx-cmd+ ;
: fx-shell ( cmd n path n -- )   \ cmd 'path' in the background, out of the way of the window
   2>r 0 to fx-cmd#  fx-cmd+  s"  " fx-cmd+  2r> fx-quoted  s"  >/dev/null 2>&1 &" fx-cmd+
   0 fx-cmd fx-cmd# + c!  fx-cmd fx-system drop ;
[defined] fx-open-text 0= [if]
defer fx-open-text   defer fx-open-forth
: fx-system-open ( a n -- )   s" xdg-open" 2swap fx-shell ;
[defined] internals [if] also internals [then]
[defined] lib-self [if]
: fx-self ( -- a n )   lib-exe-dir 2drop lib-self 2@ dup 0= if 2drop s" lugforth" then ;
[else] : fx-self ( -- a n )   s" lugforth" ; [then]
[defined] internals [if] previous [then]
: fx-terminal-edit ( a n -- )   \ writhdeck in a terminal of its own (a path with a space or a quote is not handled)
   0 to fx-cmd#
   s" T=x-terminal-emulator; command -v $T >/dev/null || T=xterm; $T -e " fx-cmd+
   fx-self fx-cmd+   \ this very lugforth: another one in the PATH may not find lib/
   s"  -e 'writhdeck " fx-cmd+
   fx-cmd+  s"  bye' >/dev/null 2>&1 &" fx-cmd+
   0 fx-cmd fx-cmd# + c!  fx-cmd fx-system drop ;
: fx-no-forth ( a n -- )   2drop ;
' fx-terminal-edit is fx-open-text   ' fx-no-forth is fx-open-forth
[then]

\ the words of the manager are in a vocabulary of their own: the desktop includes this file
\ and the programs it starts after must still find line, load, show... as they were
[defined] filer-ui 0= [if] vocabulary filer-ui [then]
also filer-ui definitions
[defined] filer-built 0= [if]   \ made once, however many times the window is opened
-1 constant filer-built

( ---- Two panels, each with its folder, its entries and its list ---- )
0 value cur      \ the panel being worked on, 0 left, 1 right
0 value active   \ the panel of the last click
512 constant max-entries
29696 constant psize
create panels psize 2 * allot
: pf ( off -- a )   cur psize * panels + + ;
: p-dir ( -- a )   0 pf ;          : p-dir# ( -- a )   400 pf ;
: p-n ( -- a )   408 pf ;          : p-names# ( -- a )   416 pf ;
: p-list ( -- a )   424 pf ;       : p-label ( -- a )   432 pf ;
: p-isdir ( i -- a )   440 pf + ;                \ a byte each
: p-size ( i -- a )   cells 960 pf + ;
: p-at ( i -- a )   cells 5064 pf + ;            \ where each name ends in the names
: p-order ( i -- a )   cells 9176 pf + ;         \ the line k shows the entry p-order k
: p-names ( -- a )   13272 pf ;                  \ 16384 bytes
0 value w-status   0 value w-name

: pname ( k -- a n )   dup p-at @ swap 1+ p-at @ over - swap p-names + swap ;
: entry+ {: a n d sz | k :}
   p-n @ to k
   k max-entries >= p-names# @ n + 16300 > or if exit then
   d k p-isdir c!   sz k p-size !
   a p-names p-names# @ + n cmove   n p-names# +!
   p-names# @ k 1+ p-at !   k 1+ p-n ! ;
\ In an archive the listing knows the folders; asking the size reads the archive's
\ directory once a file, so only the first 200 lines say it.
: add-entry {: a n dh | d sz :}
   p-n @ max-entries >= if exit then
   dh fo-virtual? if
      dh fo-last-dir? to d
      -1 to sz   d 0= p-n @ 200 < and if p-dir p-dir# @ a n fo-join fo-size to sz then
   else
      p-dir p-dir# @ a n fo-join 2dup fo-folder? dup to d
      if 2drop 0 else fo-size then to sz
   then
   a n d sz entry+ ;
: scan-from {: dh :}
   begin dh read-dir dup while
     2dup fo-dots? if 2drop else dh add-entry then
   repeat 2drop  dh close-dir drop ;
: up? ( -- f )   p-dir# @ 1 > ;
: scan ( -- )
   0 p-names# !  0 p-n !  0 0 p-at !
   up? if s" .." -1 0 entry+ then
   p-dir p-dir# @ open-dir if drop exit then  scan-from ;

( ---- Sorted: folders first, then by name without regard to case ---- )
: fold ( c -- c' )   dup [char] A [char] Z 1+ within if 32 + then ;
: icompare {: a n b m :}   \ -1, 0 or 1
   n m min 0 ?do
     a i + c@ fold  b i + c@ fold  2dup <> if < if -1 else 1 then unloop exit then  2drop
   loop
   n m < if -1 else n m > if 1 else 0 then then ;
: before? {: i j :}
   i p-isdir c@ 0<>  j p-isdir c@ 0<>  <> if i p-isdir c@ 0<> exit then
   i pname j pname icompare 0< ;
: sort-entries {: first | j v :}
   p-n @ first 1+ < if exit then
   p-n @ first 1+ ?do
     i p-order @ to v   i to j
     begin  j first > if v j 1- p-order @ before? else 0 then  while
       j 1- p-order @  j p-order !   j 1- to j
     repeat
     v j p-order !
   loop ;

( ---- The lines ---- )
create ltext 700 allot   0 value lt#
: lt0 ( -- )   0 to lt# ;
: lt+ ( a n -- )   700 lt# - min dup >r ltext lt# + swap cmove r> +to lt# ;
: n+ ( u -- )   s>d <# #s #> lt+ ;
: size+ ( u -- )
   dup 1024 < if n+ s"  B" lt+ exit then
   dup 1048576 < if 1024 / n+ s"  K" lt+ exit then
   1048576 / n+ s"  M" lt+ ;
: line ( k -- a n )   \ the text of the entry k
   lt0  dup p-isdir c@ if s" [" lt+ pname lt+ s" ]" lt+
   else dup pname lt+  p-size @ dup 0< if drop else s"   " lt+ size+ then then
   ltext lt# ;
: marks ( -- )   \ the path above each list, a > on the active one
   2 0 do
     i to cur   lt0  i active = if s" > " else s"   " then lt+  p-dir p-dir# @ lt+
     ltext lt# p-label @ ui-text!
   loop ;
: show ( -- )   \ the list of the panel cur
   p-list @ ui-clear
   p-n @ 0 ?do i p-order @ line p-list @ ui-add loop ;
: load ( -- )   \ the folder of the panel cur, read again
   scan  p-n @ 0 ?do i i p-order ! loop
   up? if 1 else 0 then sort-entries  show ;
: load-all ( -- )   active >r  1 to cur load  0 to cur load  r> to cur  marks ;
: status ( a n -- )   w-status ui-text! ;

( ---- What is chosen, and where it goes ---- )
: picked ( -- k )   \ the entry chosen in the active panel, -1 for none
   active to cur  p-list @ ui-value@ dup 0= if drop -1 else 1- p-order @ then ;
: pick-name ( -- a n f )   \ its name; false for none or for ..
   picked dup 0< if drop 0 0 0 exit then
   pname 2dup s" .." compare 0= if 2drop 0 0 0 exit then  -1 ;
: here-dir ( n -- a n )   to cur  p-dir p-dir# @ ;   \ the folder of panel n
create srcp 800 allot   0 value srcp#   create dstp 800 allot   0 value dstp#
: both-paths ( -- f )   \ srcp: the chosen one, dstp: its name in the other panel
   pick-name 0= if s" Choose a file or a folder first" status 0 exit then
   2>r
   active here-dir 2r@ fo-join dup to srcp# srcp swap cmove
   active 1 xor here-dir 2r> fo-join dup to dstp# dstp swap cmove
   active here-dir  active 1 xor here-dir  compare 0= if
     s" Both panels show the same folder" status 0 exit then
   -1 ;
: src ( -- a n )   srcp srcp# ;   : dst ( -- a n )   dstp dstp# ;
: failed ( a n -- )   ui-message  load-all ;

create msg 300 allot   0 value msg#
: msg+ ( a n -- )   300 msg# - min dup >r msg msg# + swap cmove r> +to msg# ;
: replace? ( -- f )   \ the name is there already: replace it?
   0 to msg#  pick-name drop msg+  s"  is there already. Replace it?" msg+
   msg msg# ui-ask ;
: copy! ( -- )
   both-paths 0= if exit then
   dst src fo-inside? if s" A folder cannot go into itself" status exit then
   dst fo-exists? if replace? 0= if exit then then
   src dst fo-copy if s" Copied" status else s" The copy failed (all of it, or part)" failed exit then
   load-all ;
: move! ( -- )
   both-paths 0= if exit then
   dst src fo-inside? if s" A folder cannot go into itself" status exit then
   dst fo-exists? if replace? 0= if exit then then
   src dst fo-move if s" Moved" status else s" The move failed (part of it may be done)" failed exit then
   load-all ;
: delete! ( -- )
   both-paths 0= if exit then
   0 to msg#  s" Delete " msg+  pick-name drop msg+
   src fo-folder? if s"  and all it holds?" else s" ?" then msg+
   msg msg# ui-ask 0= if exit then
   src fo-delete if s" Deleted" status else s" It could not be deleted all" failed exit then
   load-all ;

: name-box ( -- a n )   w-name ui-text@ ;
: new-folder! ( -- )
   name-box nip 0= if s" Type a name in the box first" status exit then
   active here-dir name-box fo-join 2dup fo-exists? if 2drop s" It exists" status exit then
   fo-mkdir if s" Folder made" status else s" The folder could not be made" failed exit then
   load-all ;
: rename! ( -- )
   name-box nip 0= if s" Type the new name in the box first" status exit then
   both-paths 0= if exit then
   active here-dir name-box fo-join dup 790 > if 2drop exit then
   dstp swap dup to dstp# cmove
   dst fo-exists? if s" That name is taken" status exit then
   src dst fo-move if s" Renamed" status else s" It could not be renamed" failed exit then
   load-all ;

: go-up ( -- )
   active to cur
   begin p-dir# @ 1 > if p-dir p-dir# @ 1- + c@ [char] / <> else 0 then while -1 p-dir# +! repeat
   p-dir# @ 1 > if -1 p-dir# +! then
   load  marks ;
: enter ( a n -- )   \ into that folder of the panel cur
   p-dir p-dir# @ 2swap fo-join dup >r p-dir swap cmove  r> p-dir# !
   load  marks ;
create sniff 512 allot
: odd? ( c -- f )   \ a byte that a text has not
   dup 9 < if drop -1 exit then   dup 13 > over 27 <> and swap 32 < and ;
: text-file? ( a n -- f )   \ the first 512 bytes: no zero, no control characters
   r/o open-file if drop 0 exit then
   dup >r sniff 512 rot read-file r> close-file drop
   if drop 0 exit then
   -1 swap 0 ?do sniff i + c@ odd? if drop 0 leave then loop ;

( ---- "Open with": a window, its buttons close it ---- )
create ow-path 800 allot   0 value ow-path#   0 value ow-entry
: ow-text ( -- )   ow-path ow-path# fx-open-text  ui-quit ;
: ow-forth ( -- )   \ a .lug runs its main.fs
   ow-path ow-path# 2dup fo-lug? if s" main.fs" fo-join then  fx-open-forth  ui-quit ;
: ow-inside? ( -- f )   \ another program cannot see into a .lug
   ow-path ow-path# fo-in-lug? dup if s" It is inside an archive: copy it out first" status ui-quit then ;
: ow-system ( -- )   ow-inside? if exit then  ow-path ow-path# s" xdg-open" 2swap fx-shell  ui-quit ;
: ow-command ( -- )
   ow-entry ui-text@ dup 0= if 2drop s" Type a command in the box first" status exit then
   ow-inside? if 2drop exit then
   ow-path ow-path# fx-shell  ui-quit ;
: ask-open ( a n -- )   \ with what?
   800 min dup to ow-path# ow-path swap cmove
   s" Open with" ui-window
     ow-path ow-path# ui-label
     ui-row[
       s" Writhdeck" ['] ow-text ui-button   s" Run (Forth)" ['] ow-forth ui-button
       s" Default application" ['] ow-system ui-button
     ]ui-row
     ui-row[
       s" Command:" ui-label  ui-entry to ow-entry
       s" Run" ['] ow-command ui-button   s" Cancel" ['] ui-quit ui-button
     ]ui-row
   ui-run ;
: open-file ( a n -- )   \ a text goes to the editor, the rest asks
   2dup text-file? if fx-open-text s" Opened" status else ask-open then ;
: open! ( -- )
   active to cur  picked dup 0< if drop exit then
   dup p-isdir c@ if
     pname 2dup s" .." compare 0= if 2drop go-up else enter then exit
   then
   pname p-dir p-dir# @ 2swap fo-join open-file ;
: open-with! ( -- )   \ the "Open with" choice, whatever the file is
   picked dup 0< if drop s" Choose a file first" status exit then
   dup p-isdir c@ >r  pname p-dir p-dir# @ 2swap fo-join
   r> if 2dup fo-lug? 0= if 2drop s" Open with is for a file, not a folder" status exit then then
   ask-open ;
: left-double ( -- )   0 to active  open! ;
: right-double ( -- )   1 to active  open! ;
: go! ( -- )
   name-box 2dup fo-folder? 0= if 2drop s" Type a folder path in the box first" status exit then
   active to cur  dup 790 > if 2drop exit then
   p-dir swap dup p-dir# ! cmove  load  marks ;

: left-changed ( -- )   0 to cur  p-list @ ui-value@ 0= if exit then
   active 0<> if 1 to cur 0 p-list @ ui-value! 0 to cur then  0 to active  marks ;
: right-changed ( -- )   1 to cur  p-list @ ui-value@ 0= if exit then
   active 1 <> if 0 to cur 0 p-list @ ui-value! 1 to cur then  1 to active  marks ;
: on-key ( -- )
   ui-key case
     13 of name-box nip 0= if open! then endof
     8 of name-box nip 0= if go-up then endof
   endcase ;

: build ( -- )
   s" Files" ui-window
     ui-row[
       ui-col[ 0 to cur  s" " ui-label  ui-last p-label !   ui-list p-list !  ['] left-changed ui-onchange  ['] left-double ui-ondouble  380 p-list @ ui-width!  p-list @ ui-stretch  ]ui-col
       ui-col[ 1 to cur  s" " ui-label  ui-last p-label !   ui-list p-list !  ['] right-changed ui-onchange  ['] right-double ui-ondouble  380 p-list @ ui-width!  p-list @ ui-stretch  ]ui-col
     ]ui-row
     ui-row[
       s" Open" ['] open! ui-button   s" Open with" ['] open-with! ui-button   s" Up" ['] go-up ui-button
       s" Copy" ['] copy! ui-button   s" Move" ['] move! ui-button   s" Delete" ['] delete! ui-button
     ]ui-row
     ui-row[
       s" Name or path:" ui-label  ui-entry to w-name
       s" New folder" ['] new-folder! ui-button   s" Rename" ['] rename! ui-button
       s" Go" ['] go! ui-button   s" Refresh" ['] load-all ui-button
     ]ui-row
     s" " ui-label  ui-last to w-status
     ['] on-key ui-onkey ;

( ---- Start ---- )
also posix
z" getcwd" 2 sysfunc fx-getcwd
z" getenv" 1 sysfunc fx-getenv
previous
create cwdbuf 400 allot
: set-dir ( a n panel -- )   to cur  dup p-dir# !  p-dir swap cmove ;
: start-dirs ( -- )
   cwdbuf 390 fx-getcwd drop
   cwdbuf z>s 0 set-dir
   z" HOME" fx-getenv ?dup if z>s else cwdbuf z>s then 1 set-dir ;

[then]   \ filer-built

[defined] filer-no-run [if] [else]
start-dirs  build  0 to active  load-all
s" Click a line, then Copy, Move or Delete; the other panel is where it goes" status
ui-run
bye
[then]
previous forth definitions

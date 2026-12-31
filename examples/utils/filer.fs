#! /usr/bin/env lugforth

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

\ A small file manager in an SDL2 window: `filer` at the prompt.
\   click / up / down   select          wheel   scroll
\   double click, Enter open a folder, or a text (its content is looked at, not its name) in
\                       writhdeck; any other file asks with what to open it
\   O                   "open with" for the selected file: W writhdeck, R run as Forth,
\                       A the default application of the system, E ed, other key cancels
\   Backspace           parent folder   D then Y   delete the selected file or folder
\   Tab, click          the other panel (alone in its window there are two panels)
\   C, M                copy, move the selected one into the folder of the other panel
\   Esc                 quit
\ A name.lug or name.zip is a folder here; O on it takes it as a file (R runs its main.fs).
\ Needs libSDL2 and libSDL2_ttf, and a TrueType font (see font-file below).

gfx
gfx-font

vocabulary fm   also fm definitions   ( the words of the file manager and of the desktop, out of the way of the programs they start )

\ The first TrueType file that exists among the usual places (Linux, Haiku, Windows, macOS); the
\ first one asked for when none is there, so that the error names a file.
create font-found 300 allot   variable font-n
: font-try ( a n -- )   \ keeps the first file that exists
   font-n @ if 2drop exit then
   2dup file-status nip if 2drop exit then
   dup font-n !  font-found swap move ;
: font-file ( -- a n )
   0 font-n !
   s" /usr/share/fonts/truetype/dejavu/DejaVuSans.ttf" font-try
   s" /usr/share/fonts/dejavu/DejaVuSans.ttf" font-try
   s" /usr/share/fonts/TTF/DejaVuSans.ttf" font-try
   s" /boot/system/data/fonts/ttfonts/NotoSans-Regular.ttf" font-try      \ Haiku
   s" /system/data/fonts/ttfonts/NotoSans-Regular.ttf" font-try
   s" /usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf" font-try
   s" /usr/share/fonts/truetype/noto/NotoSans-Regular.ttf" font-try
   s" /usr/share/fonts/noto/NotoSans-Regular.ttf" font-try
   s" C:/Windows/Fonts/segoeui.ttf" font-try
   s" C:/Windows/Fonts/arial.ttf" font-try
   s" /System/Library/Fonts/Supplemental/Arial.ttf" font-try      \ macOS
   s" /Library/Fonts/Arial.ttf" font-try
   s" /System/Library/Fonts/Geneva.ttf" font-try
   s" /opt/local/share/fonts/dejavu-fonts/DejaVuSans.ttf" font-try      \ MacPorts
   font-n @ if font-found font-n @ else s" /usr/share/fonts/truetype/dejavu/DejaVuSans.ttf" then ;

[defined] fo-copy 0= [if] include filer_ops.fs [then]

also posix
z" getcwd" 2 sysfunc fl-getcwd   ( the desktop finds its folder with these two )
z" chdir" 1 sysfunc fl-chdir
z" remove" 1 sysfunc fl-remove
z" system" 1 sysfunc fl-system

( ---- The picture of a container: its icon.png, shown for the selected .lug or .zip ---- )
defer fm-load ( a n -- img or 0 )
:noname ( a n -- img ) 2drop 0 ; is fm-load
: fm-load-images ( -- )   \ with SDL2_image; without it the file manager goes without pictures
   get-current >r get-order
   s" gfx-image" ['] evaluate catch if 2drop then
   set-order r> set-current ;
fm-load-images
[defined] try-image [if] ' try-image is fm-load [then]

( ---- The list: records of 64 bytes, byte 0 = 1 for a folder, then the name, zero-ended ---- )
512 constant max-ent
64 constant ent-size
create ents max-ent ent-size * allot
create swap-buf ent-size allot
0 value nent
: ent ( i -- a ) ent-size * ents + ;
: ent-name ( i -- a ) ent 1+ ;
: ent-dir? ( i -- f ) ent c@ 0<> ;
: ent-add ( a n dir? -- )
  nent max-ent >= if 2drop drop exit then
  nent ent { e }
  e ent-size erase
  if 1 e c! then
  62 min e 1+ swap cmove
  1 +to nent ;

: ent-before? ( i j -- f )   \ folders first, then by name
  { i j }
  i ent-dir? j ent-dir? <> if i ent-dir? exit then
  i ent-name z>s j ent-name z>s compare 0< ;
: ent-swap ( i j -- )
  { i j }
  i ent swap-buf ent-size cmove
  j ent i ent ent-size cmove
  swap-buf j ent ent-size cmove ;
: ent-sort ( -- )
  0 { j }
  nent 1 <= if exit then
  nent 1 do
    i 1- to j
    begin j 0 >= if j 1+ j ent-before? else 0 then while  j 1+ j ent-swap  j 1- to j  repeat
  loop ;

create cwd 300 allot
: get-cwd ( -- )   fo-here 290 min  dup >r cwd swap cmove  0 cwd r> + c! ;   \ in a .lug too
: go-cwd ( -- )   cwd z>s fo-cd drop ;

[defined] internals [if] also internals [then]
: scan-lug ( dh -- )   \ the folders of a .lug have no entry of the system
  { dh }
  begin dh read-dir dup while
    2dup fo-dots? if 2drop else dh vfs-last-dir?  >r 2dup fo-lug? r> or  ent-add then
  repeat 2drop  dh close-dir drop ;
: fl-scan ( -- )
  0 { dh }  0 { e }  0 { na }  0 { nn }
  0 to nent
  s" .." -1 ent-add
  s" ." open-dir if drop ent-sort exit then
  to dh
  dh vfs-dir? if dh scan-lug ent-sort exit then
  begin dh readdir dup while
    to e
    e .d_name z>s to nn to na
    na c@ [char] . <> if na nn e .d_type 4 =  dup 0= if drop na nn fo-lug? then  ent-add then
  repeat drop
  dh closedir drop
  ent-sort ;
[defined] internals [if] previous [then]

0 value panels   ( 1 one panel, 2 two: the host that places the list in its own window keeps one )
0 value px   0 value pw   ( the left edge and the width of the panel being drawn )
0 value side-on   ( the panel being drawn is the one with the keyboard )
0 value side   ( 0 left, 1 right: the panel the globals describe )
0 value fl-top     ( first row shown )
0 value fl-sel

\ The other panel: the words above work on the panel of the globals; the other one sleeps in o-ents,
\ o-cwd... and exch swaps them (a switch is a swap and a chdir)
create o-ents max-ent ent-size * allot   create tmp-ents max-ent ent-size * allot
create o-cwd 300 allot   create tmp-cwd 300 allot
0 value o-nent   0 value o-top   0 value o-sel
: exch ( -- )
  ents tmp-ents max-ent ent-size * cmove   o-ents ents max-ent ent-size * cmove   tmp-ents o-ents max-ent ent-size * cmove
  cwd tmp-cwd 300 cmove   o-cwd cwd 300 cmove   tmp-cwd o-cwd 300 cmove
  nent o-nent to nent to o-nent   fl-top o-top to fl-top to o-top   fl-sel o-sel to fl-sel to o-sel
  side 1 xor to side ;
: switch ( -- )   panels 2 = if exch go-cwd then ;

( ---- The list in a rectangle: the origin is the corner of the area, so a desktop can place it in a window ---- )
640 value fl-w   480 value fl-h
24 constant row-h
44 constant top-h
0 value pending     ( 0 nothing, 1 asks to delete )
0 value last-click   0 value last-sel
0 value fl-quit     ( Esc was pressed )
create picked 300 allot   0 value picked?   0 value picked-how
create msg 80 allot   0 value msg-n
defer fl-open ( a n -- )   ( a file was opened: its name )
defer fl-launch ( a n how -- )   ( how: 0 text in writhdeck, 1 run as Forth, 2 default application, 3 ed )
:noname ( a n how -- ) drop fl-open ; is fl-launch   ( a host that only knows fl-open gets every file there )
0 value ow-on     ( the "open with" choice is shown )
create ow-name 80 allot   0 value ow-n

create sniff 512 allot
: odd? ( c -- f )   dup 9 < if drop -1 exit then   dup 13 > over 27 <> and swap 32 < and ;
: text-file? ( a n -- f )   \ the first 512 bytes: no zero, no control character
  r/o open-file if drop 0 exit then
  dup >r sniff 512 rot read-file r> close-file drop
  if drop 0 exit then
  -1 swap 0 ?do sniff i + c@ odd? if drop 0 leave then loop ;

: rows-shown ( -- n ) fl-h top-h - row-h 2* - row-h / ;
: say ( a n -- ) 79 min dup to msg-n msg swap cmove ;
create fl-cmd 200 allot   0 value cmd-n
: cmd+ ( a n -- )   fl-cmd cmd-n + swap dup +to cmd-n cmove ;
: default-open ( a n -- )   \ xdg-open in the background; a name with a quote is refused
  2dup [char] ' scan nip if 2drop s" No quote in the name" say exit then
  0 to cmd-n  s" xdg-open '" cmd+  cmd+  s" ' >/dev/null 2>&1 &" cmd+
  0 fl-cmd cmd-n + c!  fl-cmd fl-system drop
  s" Opened by the system" say ;
: launch-sel ( how -- )   \ the selected file, opened that way
  0 to ow-on
  dup 2 = if drop
    ow-name ow-n fo-in-lug? if s" It is inside an archive: copy it out first" say exit then
    ow-name ow-n default-open exit then
  dup 1 = ow-name ow-n fo-lug? and if >r ow-name ow-n s" main.fs" fo-join r> fl-launch exit then   \ a .lug runs its main.fs
  >r ow-name ow-n r> fl-launch ;
: ask-with ( -- )   \ the file is remembered, the choice shown
  fl-sel ent-name z>s 79 min dup to ow-n ow-name swap cmove  -1 to ow-on ;
: go-dir ( z -- ) z>s fo-cd drop get-cwd 0 to fl-top 0 to fl-sel fl-scan ;
: fl-clamp ( -- )
  fl-sel 0 max nent 1- min to fl-sel
  fl-sel fl-top < if fl-sel to fl-top then
  fl-sel fl-top rows-shown + >= if fl-sel rows-shown - 1+ to fl-top then
  fl-top 0 max to fl-top ;
: fl-init ( -- )
  get-cwd fl-scan 0 to fl-top 0 to fl-sel 0 to msg-n 0 to pending 0 to fl-quit  0 to side
  panels 2 = if   \ the other panel starts in the same folder
    ents o-ents max-ent ent-size * cmove   cwd o-cwd 300 cmove   nent to o-nent  0 to o-top  0 to o-sel
  then ;

: draw-row ( i y -- )
  { i y }
  i fl-top - 0< if exit then
  i fl-sel = if side-on if $3060a0 else $404860 then color px y pw row-h box then
  i ent-dir? if $ffd060 color else white color then
  px 8 + y 2 + i ent-name z>s text ;
: draw-panel ( active? -- )   \ the panel of the globals, at px, pw wide
  to side-on  fl-clamp
  side-on if white else gray then color  px 8 + 6 cwd z>s text
  nent fl-top - rows-shown min 0 max 0 ?do
    fl-top i + top-h i row-h * + draw-row
  loop ;
create icon-of 400 allot   0 value icon-of-n   0 value icon-img   0 value icon-ren
: icon-drop ( -- )
  icon-img icon-ren renderer = and if icon-img SDL_DestroyTexture drop then  0 to icon-img ;
: icon-for ( a n -- )   \ the picture of the container a n, read once while it stays selected
  2dup icon-of icon-of-n compare 0=  icon-ren renderer = and if 2drop exit then
  icon-drop  renderer to icon-ren
  399 min dup to icon-of-n  icon-of swap cmove
  icon-of icon-of-n s" icon.png" fo-join fm-load to icon-img ;
: icon-at ( x y -- )
   $101020 color  over 4 - over 4 - 72 72 box
   64 64 rect rect-at!  renderer icon-img 0 rect SDL_RenderCopy drop ;
: draw-icon ( -- )   \ bottom right of the panel with the keyboard
  nent 0= if exit then
  fl-sel ent-name z>s fo-lug? 0= if exit then
  cwd z>s fl-sel ent-name z>s fo-join icon-for
  icon-img 0= if exit then
  panels 2 = side 0= and if fl-w 2/ else fl-w then 72 -
  fl-h row-h 2* - 72 -  icon-at ;
: fl-draw ( -- )
  panels 2 = if fl-w 2/ else fl-w then to pw
  $202030 color 0 0 fl-w fl-h box
  $303050 color 0 0 fl-w top-h box
  gray color   8 26 panels 2 = if
    s" Tab: other panel  C: copy  M: move  D: delete  O: open with  BackSpace: up" else
    s" click: select, twice: open   O: open with   BackSpace: up   D: delete" then text
  panels 2 = if
    side 0= if
      0 to px -1 draw-panel   exch pw to px 0 draw-panel exch
    else
      exch 0 to px 0 draw-panel exch  pw to px -1 draw-panel
    then
    $101020 color pw 1- 0 2 fl-h row-h 2* - box
  else 0 to px -1 draw-panel then
  ow-on if
    $101020 color 20 top-h 20 + fl-w 40 - row-h 5 * box
    white color 30 top-h 26 + ow-name ow-n text
    $ffd060 color 30 top-h 26 + row-h + s" W  writhdeck        R  run as Forth" text
    30 top-h 26 + row-h 2* + s" A  default application of the system" text
    30 top-h 26 + row-h 3 * + s" E  ed          any other key: cancel" text
  then
  $303050 color 0 fl-h row-h 2* - fl-w row-h 2* box
  pending if red color 8 fl-h row-h 2* - 4 + s" Delete the selected one (a folder with all it holds)? Y to confirm, any other key cancels" text
  else
    white color 8 fl-h row-h 2* - 4 + msg msg-n text
  then
  draw-icon ;

: open-sel ( -- )
  fl-sel ent-dir? if fl-sel ent-name go-dir exit then
  fl-sel ent-name z>s 80 min dup to ow-n ow-name swap cmove
  ow-name ow-n text-file? if 0 launch-sel else ask-with then ;
: open-with ( -- )
  fl-sel ent-dir? fl-sel ent-name z>s fo-lug? 0= and
  if s" Open with is for a file, not a folder" say else ask-with then ;

create src-buf 800 allot   0 value src-n   create dst-buf 800 allot   0 value dst-n
: sel-name ( -- a n )   fl-sel ent-name z>s ;
: set-paths ( -- )   \ the selected one, and the same name in the folder of the other panel
  cwd z>s sel-name fo-join 799 min dup to src-n src-buf swap cmove
  panels 2 = if o-cwd z>s sel-name fo-join 799 min dup to dst-n dst-buf swap cmove then ;
: rescan-both ( -- )
  0 to icon-of-n  fl-scan fl-clamp
  panels 2 = if exch go-cwd fl-scan fl-clamp exch go-cwd then ;
: op-ok? ( -- f )   \ something chosen, and for a copy or a move the other panel
  fl-sel 0> 0= if s" Choose a file or a folder first" say 0 exit then -1 ;
: pair-ok? ( -- f )
  op-ok? 0= if 0 exit then
  panels 2 = 0= if s" Copy and move need the two panels" say 0 exit then
  cwd z>s o-cwd z>s compare 0= if s" Both panels show the same folder" say 0 exit then
  set-paths
  dst-buf dst-n fo-exists? if s" It is there already in the other folder" say 0 exit then
  dst-buf dst-n src-buf src-n fo-inside? if s" A folder cannot go inside itself" say 0 exit then
  -1 ;
: copy-sel ( -- )
  pair-ok? 0= if exit then
  src-buf src-n dst-buf dst-n fo-copy if s" Copied" else s" Copy failed" then say  rescan-both ;
: move-sel ( -- )
  pair-ok? 0= if exit then
  src-buf src-n dst-buf dst-n fo-move if s" Moved" else s" Move failed" then say  rescan-both ;
: delete-sel ( -- )
  set-paths
  src-buf src-n fo-delete if s" Deleted" else s" Delete failed" then say  rescan-both ;

: fl-key ( k -- )   \ k as key-index gives it: letters in lower case, key-up, key-enter...
  ow-on if
    dup [char] w = if drop 0 launch-sel exit then
    dup [char] r = if drop 1 launch-sel exit then
    dup [char] a = if drop 2 launch-sel exit then
    dup [char] e = if drop 3 launch-sel exit then
    drop 0 to ow-on exit then
  pending if
    0 to pending
    dup [char] y = swap [char] Y = or if delete-sel else s" Cancelled" say then
    exit then
  dup [char] o = if drop open-with exit then
  dup key-esc = if drop -1 to fl-quit exit then
  dup key-enter = if drop open-sel exit then
  dup key-backspace = if drop z" .." go-dir exit then
  dup key-up = if drop -1 +to fl-sel exit then
  dup key-down = if drop 1 +to fl-sel exit then
  dup [char] d = if drop  op-ok? if 1 to pending then exit then
  dup [char] c = if drop copy-sel exit then
  dup [char] m = if drop move-sel exit then
  dup key-tab = if drop switch exit then
  drop ;

: fl-click ( x y -- )   \ a press at x y of the area
  ow-on if 2drop 0 to ow-on exit then
  panels 2 = if over fl-w 2/ >= 1 and side <> if switch then then
  nip top-h - dup 0< if drop exit then
  row-h / fl-top + dup nent >= if drop exit then
  dup fl-sel = ticks last-click - 600 < and if drop open-sel 0 to last-click exit then
  to fl-sel  ticks to last-click ;
: fl-wheel ( n -- )   \ n lines of the wheel, positive = up
  negate 3 * +to fl-top  fl-top 0 max nent rows-shown - 0 max min to fl-top ;

( ---- Alone in its window ---- )
0 value was-down
: (pick-file) ( a n how -- )   \ the window ends, then file-open-now does it
  { na nn how }
  na picked nn cmove  0 picked nn + c!
  how to picked-how  -1 to picked?  quit! ;
: fl-step ( -- )
  events
  last-key ?dup if 0 to last-key fl-key then
  wheel ?dup if fl-wheel then
  LEFT-BUTTON pressed? dup was-down <> if
    dup to was-down  if mouse-x mouse-y fl-click then
  else drop then
  fl-quit if quit! then
  fl-draw  flip
  30 delay ;

: filer-run ( -- )
  1 to zoom  2 to panels
  900 to fl-w  480 to fl-h
  fl-w fl-h screen
  s" Lugforth files" title
  font-file 15 load-font font
  fl-init
  begin fl-step quit? until
  close-screen ;

create edit-line 320 allot   \ not pad: reading writhdeck uses it before the name is parsed
: file-open-now ( a n how -- )   \ 0 writhdeck, 1 run as Forth, 3 ed
  { na nn how }
  how 1 = if cwd z>s na nn fo-join included exit then   \ whole: included looks beside the file that runs
  how 3 = if s" ed " else s" writhdeck " then
  { ca cn }
  ca edit-line cn cmove  na edit-line cn + nn cmove
  edit-line cn nn + evaluate ;

: filer-go ( -- )
  0 to picked?
  ['] (pick-file) is fl-launch
  filer-run
  picked? 0= if exit then
  picked z>s picked-how file-open-now ;

previous also forth definitions previous
also fm ' filer-go previous constant filer-xt
: filer ( -- ) also fm filer-xt execute previous ;

[defined] filer-no-run [if] [else]
filer
script-bye
[then]

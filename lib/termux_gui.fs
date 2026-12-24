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

( Termux:GUI: native Android windows from Lugforth in Termux. lib/, read by lib-needs termux_gui )
\
\   lib-needs termux_gui
\   0 value name
\   : hello ( -- )   name tg-text@ tg-toast ;
\   : demo   tg-open tg-activity
\      tg-page[  s" Your name" tg-label drop   s" " tg-entry to name
\        s" Hello" tg-button ['] hello swap tg-on  ]tg-page
\      tg-run ;
\   demo
\
\ Needs the Termux:GUI app (from the same shop as Termux). Written from its Protocol.md, the
\ JSON protocol: a call is a method and its parameters, tg-method tg-int tg-text tg-bool then
\ tg-send (no answer) or tg-call (an answer), so the methods without a word here work too.
\ docs: ports/termux/README.md. Tests: make -C ports/termux test

\ the reader and writer of JSON, termux-run; lib-include has one state: kept round this
also internals lib-current @ previous
[defined] termux-run 0= [if] lib-needs termux_api [then]
also internals lib-current ! previous

vocabulary termux-gui-internals
also posix also sockets also termux-internals also termux-gui-internals definitions

( ---- The two sockets, in the abstract names of Linux ---- )
1 constant AF_UNIX   17 constant SO_PEERCRED   2 constant F_SETFD
z" getpid" 0 sysfunc c-getpid   z" getuid" 0 sysfunc c-getuid
z" getsockopt" 5 sysfunc c-getsockopt
-1 value tg-main   -1 value tg-events   \ calls and their answers; what the user does
-1 value tl-main   -1 value tl-events   \ the same, while waiting for the plugin
create tg-addr 110 allot   variable tg-addr#
create tg-names 128 allot   \ two counted names
create tg-cred 12 allot   variable tg-cred#
: tg-name ( i -- a n )   64 * tg-names + count ;
: tg-name+ ( a n i -- )   \ adds to a name
   64 * tg-names + >r  dup r@ c@ + r@ c@ swap r@ c!  r> 1+ + swap cmove ;
: tg-name# ( n i -- )   >r 0 <# #s [char] - hold #> r> tg-name+ ;
: tg-name! ( i -- )   \ lugforth-PID-TIME-I
   >r  0 r@ 64 * tg-names + c!  s" lugforth" r@ tg-name+
   c-getpid sign-extend r@ tg-name#  ms-ticks r@ tg-name#  r@ r> tg-name# ;
: tg-cloexec ( fd -- )   F_SETFD 1 fcntl drop ;   \ not for the commands we start
: tg-listen ( i -- fd )
   dup tg-name!  tg-name dup 3 + tg-addr# !
   tg-addr 110 erase  AF_UNIX tg-addr c!  tg-addr 3 + swap cmove
   AF_UNIX SOCK_STREAM 0 socket sign-extend dup 0< throw
   dup tg-cloexec
   dup tg-addr tg-addr# @ bind sign-extend throw
   dup 1 listen sign-extend throw ;
: tg-shut ( fd -- -1 )   dup 0< 0= if close then drop -1 ;
: tl-shut ( -- )   tl-main tg-shut to tl-main  tl-events tg-shut to tl-events ;
: tg-ours? ( fd -- f )   \ the other end runs under our own user id: it is the plugin
   12 tg-cred# !  SOL_SOCKET SO_PEERCRED tg-cred tg-cred# c-getsockopt sign-extend 0=
   tg-cred 4 + ul@  c-getuid $ffffffff and = and ;
: tg-accept ( fd -- fd' )   \ -1 when nobody comes
   dup 8000 tx-poll? 0= if drop -1 exit then
   0 0 sockaccept dup 0< if exit then
   dup tg-cloexec  dup tg-ours? 0= if tg-shut then ;

also forth definitions

0 value tg-done?   \ the window was closed, or the plugin left
0 value tg-aid   \ the activity (the window) the words work on
10000 value tg-ms   \ how long an answer may take, in milliseconds
: tg-close ( -- )   \ ends the connection: the plugin closes our windows
   tg-main tg-shut to tg-main  tg-events tg-shut to tg-events  -1 to tg-done? ;

previous definitions

( ---- Messages: a length, 4 bytes, the high one first, then JSON ---- )
create tg-len 4 allot
\ an answer and an event each have a buffer, so a handler may ask and still read its event
0 value tr-a   0 value tr-n   0 value te-a   0 value te-n
: tg-lost ( -- )   tg-close  ." termux-gui: no answer, the connection is closed" cr -1 throw ;
: tg-fill ( a n fd -- f )   \ exactly n bytes; false when they do not come
   >r begin dup while
     r@ tg-ms tx-poll? 0= if 2drop rdrop 0 exit then
     2dup r@ -rot read dup 1 < if drop 2drop rdrop 0 exit then /string
   repeat 2drop rdrop -1 ;
: tg-size ( -- n )   0 4 0 do 8 lshift tg-len i + c@ or loop ;
variable tf-fd   variable tf-n
: tg-frame ( a fd -- a' n f )   \ one message, in the buffer a made as big as it needs
   tf-fd !  0 tf-n !
   tg-len 4 tf-fd @ tg-fill 0= if 0 0 exit then
   tg-size tf-n !  tf-n @ 1 max resize throw
   dup tf-n @ tf-fd @ tg-fill  tf-n @ swap ;
: tg-write ( a n -- )
   begin dup while 2dup tg-main -rot write dup 1 < if tg-lost then /string repeat 2drop ;

( ---- Building a call ---- )
variable tg-first
: tg-key ( key kn -- )   tg-first @ if 0 tg-first ! else [char] , jw-c, then  jw-text [char] : jw-c, ;

also forth definitions

: tg-method ( a n -- )   \ begins a call
   0 to jw-n  s\" {\"method\":" jw+ jw-text  s\" ,\"params\":{" jw+  -1 tg-first ! ;
: tg-int ( n key kn -- )   tg-key jw-num ;
: tg-text ( a n key kn -- )   tg-key jw-text ;
: tg-bool ( f key kn -- )   tg-key if s" true" else s" false" then jw+ ;
: tg-json ( a n key kn -- )   tg-key jw+ ;   \ a value already in JSON
: tg-send ( -- )   \ sends it: for the methods that answer nothing
   tg-main 0< if ." termux-gui: not connected (tg-open)" cr -1 throw then
   s" }}" jw+  jw-n 4 0 do dup 24 i 8 * - rshift tg-len i + c! loop drop
   tg-len 4 tg-write  jw-a jw-n tg-write ;
: tg-call ( -- a n )   \ sends it, gives the answer (JSON), there until the next tg-call
   tg-send  tr-a tg-main tg-frame 0= if 2drop tg-lost then  to tr-n to tr-a  tr-a tr-n ;

( ---- The connection ---- )
: tg-open ( -- )
   tg-close
   0 tg-listen to tl-main  1 tg-listen to tl-events
   s" am" termux-exec  s" broadcast" termux-arg  s" --user" termux-arg s" 0" termux-arg
   s" -n" termux-arg s" com.termux.gui/.GUIReceiver" termux-arg
   s" --es" termux-arg s" mainSocket" termux-arg 0 tg-name termux-arg
   s" --es" termux-arg s" eventSocket" termux-arg 1 tg-name termux-arg
   ['] termux-do catch ?dup if tl-shut throw then
   tl-main tg-accept to tg-main
   tg-main 0< 0= if tl-events tg-accept to tg-events then  tl-shut
   tg-events 0< if tg-close
     ." termux-gui: no connection. Is the app Termux:GUI installed?" cr -1 throw then
   1 tg-len c!  tg-len 1 tg-write   \ the protocol: 1 is JSON, version 0
   tg-len 1 tg-main tg-fill 0= if tg-lost then
   tg-len c@ if tg-close ." termux-gui: the plugin refuses the protocol" cr -1 throw then
   0 to tg-done? ;

( ---- Events ---- )
: tg-type ( -- a n )   te-a te-n s" type" json-get json-text ;   \ click, text, itemselected, back...
: tg-type? ( a n -- f )   tg-type compare 0= ;
: tg-value ( key kn -- a n )   2>r te-a te-n s" value" json-get 2r> json-get ;   \ JSON: json-text, json-number, json-true?
: tg-id ( -- id )   s" id" tg-value json-number ;   \ the view it comes from
previous definitions
64 constant tg-face-max
create tg-faces tg-face-max 2* cells allot   variable tg-face#   \ spinners of a light page, their labels
: tg-face+ ( label spinner -- )
   tg-face# @ tg-face-max >= if ." termux-gui: too many spinners" cr -1 throw then
   tg-face# @ 2* cells tg-faces + tuck !  cell+ !  1 tg-face# +! ;
: tg-face ( -- )   \ after an event: the label of its spinner says the line chosen
   s" itemselected" tg-type? 0= if exit then
   tg-id  tg-face# @ 0 ?do
     dup i 2* cells tg-faces + @ = if
       drop s" selected" tg-value json-text  i 2* cells tg-faces + cell+ @
       s" setText" tg-method  tg-aid s" aid" tg-int  s" id" tg-int  s" text" tg-text tg-send
       unloop exit then
   loop drop ;
also forth definitions
: tg-wait ( ms -- f )   \ waits for an event, -1 without limit; false when none came
   tg-events 0< if drop 0 exit then
   tg-events swap tx-poll? 0= if 0 exit then
   te-a tg-events tg-frame 0= if to te-n to te-a tg-close 0 exit then  to te-n to te-a
   s" destroy" tg-type? if
     s" aid" tg-value json-number tg-aid =  s" finishing" tg-value json-true? and if -1 to tg-done? then
   then tg-face -1 ;

( ---- The window ---- )
previous definitions
64 constant tg-depth-max
create tg-parents tg-depth-max 2* cells allot   variable tg-depth   \ id and kind of the layouts being filled
0 constant tk-col   1 constant tk-row   2 constant tk-scroll
256 constant tg-on-max
create tg-on-ids tg-on-max cells allot   create tg-on-xts tg-on-max cells allot   variable tg-on#
: tg-parent ( -- a )   tg-depth @ 1- 2* cells tg-parents + ;
: tg-push ( id kind -- )
   tg-depth @ tg-depth-max >= if ." termux-gui: too many layouts" cr -1 throw then
   1 tg-depth +!  tg-parent cell+ !  tg-parent ! ;
: tg-pop ( -- )   tg-depth @ 0= if ." termux-gui: a layout is closed twice" cr -1 throw then  -1 tg-depth +! ;

also forth definitions
: tg-for ( id a n -- )   \ begins a call about that view
   tg-method  tg-aid s" aid" tg-int  s" id" tg-int ;
: tg-new ( a n -- )   \ begins the making of a view, in the layout being filled
   \ a view outside any layout replaces the whole page: its actions go too
   tg-depth @ 0= if 0 tg-on# !  0 tg-face# ! then
   tg-method  tg-aid s" aid" tg-int  tg-depth @ if tg-parent @ s" parent" tg-int then ;
: tg-made ( -- id )   \ makes it
   tg-call json-number dup -1 = if ." termux-gui: the view was not made" cr -1 throw then
   \ the plugin shares the height between the views of a column: here each has its own
   tg-depth @ if tg-parent cell+ @ tk-col = if
     dup s" setLinearLayoutParams" tg-for 0 s" weight" tg-int tg-send then then ;
: tg-rgb ( rgb -- n )   \ $RRGGBB made opaque, 32 bits with a sign (Protocol.md says blue first: it is not so)
   $ffffff and $1000000 - ;
: tg-colour! ( rgb id -- )   s" setTextColor" tg-for tg-rgb s" color" tg-int tg-send ;
: tg-background! ( rgb id -- )   s" setBackgroundColor" tg-for tg-rgb s" color" tg-int tg-send ;
-1 value tg-dark@   \ is the page dark? The plugin begins so
\ dark or light, for the views made after it: to change a page that shows, make it again
: tg-dark! ( f -- )
   0<> to tg-dark@
   s" setTheme" tg-method  tg-aid s" aid" tg-int
   \ the signs of the status bar are always white: the bar stays dark
   tg-dark@ if 0 else $404040 then tg-rgb  dup s" statusBarColor" tg-int  s" colorPrimary" tg-int
   tg-dark@ if 0 else $ffffff then tg-rgb s" windowBackground" tg-int
   tg-dark@ if $ffffff else $202020 then tg-rgb s" textColor" tg-int
   $009688 tg-rgb s" colorAccent" tg-int  tg-send ;
: tg-phone-dark? ( -- f )   \ the choice made in the settings of Android
   s" getConfiguration" tg-method tg-aid s" aid" tg-int tg-call s" dark_mode" json-get json-true? ;
\ the plugin tints what a view draws; in a dark page it is left as it is
: tg-shade ( id rgb -- id )   tg-dark@ if drop else over tg-background! then ;
: tg-activity ( -- )   \ a new window, shown
   -1 to tg-dark@  0 tg-depth !  0 tg-on# !
   s" newActivity" tg-method tg-call 0 json-nth dup if json-number else 2drop -1 then to tg-aid
   tg-aid -1 = if ." termux-gui: the window was not made" cr -1 throw then
   0 to tg-done?   \ a view cannot be made before the window shows
   begin tg-ms tg-wait 0= if tg-lost then  s" resume" tg-type? until ;
: tg-quit ( -- )   \ closes the window: tg-run ends
   s" finishActivity" tg-method tg-aid s" aid" tg-int tg-send  -1 to tg-done? ;

( ---- Layouts: what is made up to the closing word goes inside ---- )
: tg-col[ ( -- )   s" createLinearLayout" tg-new -1 s" vertical" tg-bool tg-made tk-col tg-push ;
: ]tg-col ( -- )   tg-pop ;
: tg-row[ ( -- )   s" createLinearLayout" tg-new 0 s" vertical" tg-bool tg-made tk-row tg-push ;   \ equal widths
: ]tg-row ( -- )   tg-pop ;
: tg-scroll[ ( -- )   s" createNestedScrollView" tg-new tg-made tk-scroll tg-push ;   \ holds one view
: ]tg-scroll ( -- )   tg-pop ;
: tg-page[ ( -- )   tg-scroll[ tg-col[ ;   \ the usual window: a column that scrolls
: ]tg-page ( -- )   ]tg-col ]tg-scroll ;

( ---- Views: each gives its id ---- )
: tg-label ( a n -- id )   s" createTextView" tg-new s" text" tg-text tg-made ;
: tg-button ( a n -- id )   s" createButton" tg-new s" text" tg-text tg-made $e0e0e0 tg-shade ;
: tg-entry ( a n -- id )   s" createEditText" tg-new s" text" tg-text -1 s" singleline" tg-bool tg-made $606060 tg-shade ;
: tg-textarea ( a n -- id )   s" createEditText" tg-new s" text" tg-text s" textMultiLine" s" type" tg-text tg-made $606060 tg-shade ;
: tg-switch ( a n f -- id )   s" createSwitch" tg-new s" checked" tg-bool s" text" tg-text tg-made ;
: tg-check ( a n f -- id )   \ an empty box is white: a switch in a light page
   tg-dark@ 0= if tg-switch exit then
   s" createCheckbox" tg-new s" checked" tg-bool s" text" tg-text tg-made ;
\ a list that opens: tg-list[ gives its lines. The plugin writes the line chosen in white: in
\ a light page a label over it says it again, changed by tg-wait
: tg-spinner ( -- id )
   tg-dark@ if s" createSpinner" tg-new tg-made exit then
   s" createFrameLayout" tg-new tg-made tk-scroll tg-push
   s" createSpinner" tg-new tg-made $606060 tg-shade
   s" " tg-label over tg-face+  tg-pop ;
: tg-progress ( -- id )   s" createProgressBar" tg-new tg-made ;

( ---- Reading and changing them ---- )
: tg-text@ ( id -- a n )   s" getText" tg-for tg-call json-text ;
: tg-text! ( a n id -- )   s" setText" tg-for s" text" tg-text tg-send ;
: tg-checked! ( f id -- )   s" setChecked" tg-for s" checked" tg-bool tg-send ;   \ its state: s" set" tg-value in a click
: tg-progress! ( n id -- )   s" setProgress" tg-for s" progress" tg-int tg-send ;   \ 0 to 100
: tg-visible! ( f id -- )   s" setVisibility" tg-for 0<> 2 and s" vis" tg-int tg-send ;   \ hidden, it takes no room
: tg-size! ( sp id -- )   s" setTextSize" tg-for s" size" tg-int tg-send ;
: tg-margin! ( dp id -- )   s" setMargin" tg-for s" margin" tg-int tg-send ;
: tg-focus ( id -- )   s" requestFocus" tg-for -1 s" forcesoft" tg-bool tg-send ;
: tg-delete ( id -- )   s" deleteView" tg-for tg-send ;
\ the lines of a spinner:  id tg-list[ s" one" tg-item s" two" tg-item ]tg-list
: tg-list[ ( id -- )   s" setList" tg-for s" list" tg-key [char] [ jw-c, -1 tg-first ! ;
: tg-item ( a n -- )   tg-first @ if 0 tg-first ! else [char] , jw-c, then jw-text ;
: ]tg-list ( -- )   [char] ] jw-c, tg-send ;
: tg-select ( i id -- )   s" selectItem" tg-for s" item" tg-int tg-send ;
\ more events of a view:  -1 id s" Text" tg-notice  (Text, LongClick, FocusChange, Touch)
: tg-notice ( f id a n -- )   s" send" pad swap cmove  2dup pad 4 + swap cmove
   nip s" Event" pad 4 + 3 pick + swap cmove  pad swap 9 +  tg-for s" send" tg-bool tg-send ;
: tg-toast ( a n -- )   s" toast" tg-method s" text" tg-text 0 s" long" tg-bool tg-send ;

( ---- The loop: tg-on gives an action to a view, tg-run waits and runs them ---- )
: tg-on ( xt id -- )   \ xt runs at each event of that view (tg-type says which)
   tg-on# @ tg-on-max >= if ." termux-gui: too many actions" cr -1 throw then
   tg-on# @ cells tg-on-ids + !  tg-on# @ cells tg-on-xts + !  1 tg-on# +! ;
: tg-dispatch ( -- )   \ runs the action of the last event
   tg-id  tg-on# @ 0 ?do
     dup i cells tg-on-ids + @ = if drop i cells tg-on-xts + @ unloop execute exit then
   loop drop ;
previous definitions
: tg-loop ( -- )   begin tg-done? 0= while -1 tg-wait if tg-dispatch then repeat ;
also forth definitions
: tg-run ( -- )   \ until the window closes (Back, or tg-quit); then ends the connection
   ['] tg-loop catch  tg-close throw ;

only forth definitions

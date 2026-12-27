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

\ A false Termux:GUI, for the tests without a phone: started by ports/termux/fake/am, it
\ connects to the two sockets named by MOCK_MAIN and MOCK_EVENTS, answers the calls as the
\ plugin 0.1.6 did on a phone, and prints them (MOCK_LOG).
\ Three methods of its own: mockEvent (sends its event), mockSilent (no answer), mockLeave.

lib-needs termux_gui
also posix also sockets also internals also termux-internals also termux-gui-internals definitions

variable mk-id   100 mk-id !
variable mk-line   0 mk-line !   \ the last text that begins with !, a line of a menu
variable mk-aid   0 mk-aid !   \ the next window: 0, 1...
\ MOCK_PLAY=1, for the ui words: it plays the user. A button "!..." is clicked when it is
\ made, an entry "!" gets the text typed, a view that asks for touches gets a finger
z" MOCK_PLAY" lib-getenv constant mk-play
: mk-connect ( a n -- fd )
   dup 3 + tg-addr# !  tg-addr 110 erase  AF_UNIX tg-addr c!  tg-addr 3 + swap cmove
   AF_UNIX SOCK_STREAM 0 socket sign-extend dup tg-addr tg-addr# @ connect sign-extend throw ;
: mk-send ( a n fd -- )   >r
   4 0 do dup 24 i 8 * - rshift tg-len i + c! loop  r@ tg-len 4 write drop  r> -rot write drop ;
: mk-answer ( a n -- )   tg-main mk-send ;
: mk-answer# ( n -- )   dup abs 0 <# #s rot sign #> mk-answer ;
: mk-event ( a n -- )   tg-events mk-send ;
: mk-is? ( a n -- f )   te-a te-n s" method" json-get json-text compare 0= ;
: mk-param ( key kn -- a n )   te-a te-n s" params" json-get 2swap json-get ;
: mk-aid# ( n -- )   s>d <# #s #> jw+ ;
: mk-life ( aid a n -- )   \ create, resume, destroy: "finishing" is true for the last
   0 to jw-n  s\" {\"type\":" jw+ 2dup jw-text  s\" ,\"value\":{\"finishing\":" jw+
   s" destroy" compare if s" false" else s" true" then jw+  s\" ,\"aid\":" jw+  mk-aid#  s" }}" jw+
   jw-a jw-n mk-event ;
: mk-does ( id a n -- )   \ an event of that view of the window of the call: the end of its JSON follows its id
   0 to jw-n  s\" {\"type\":" jw+ jw-text  s\" ,\"value\":{\"aid\":" jw+  s" aid" mk-param jw+
   s\" ,\"id\":" jw+  mk-aid# ;
: mk-end ( a n -- )   jw+  jw-a jw-n mk-event ;
: mk-finger ( -- )   \ down at 10 20, a move, up
   s" id" mk-param json-number
   dup s" touch" mk-does s\" ,\"action\":\"down\",\"pointers\":[{\"x\":10,\"y\":20,\"id\":0}]}}" mk-end
   dup s" touch" mk-does s\" ,\"action\":\"move\",\"pointers\":[[{\"x\":12,\"y\":22,\"id\":0}]]}}" mk-end
   s" touch" mk-does s\" ,\"action\":\"up\",\"pointers\":[{\"x\":12,\"y\":22,\"id\":0}]}}" mk-end ;
: mk-user ( -- )   \ after the answer to a call
   s" sendTouchEvent" mk-is? if mk-finger exit then
   s" sendClickEvent" mk-is? if s" id" mk-param json-number dup mk-line @ = if
     s" click" mk-does s" }}" mk-end else drop then exit then
   s" text" mk-param dup if json-text else 2drop s" " then  dup 0= if 2drop exit then
   2dup s" ☰" compare 0= if 2drop mk-id @ s" click" mk-does s" }}" mk-end exit then
   drop c@ [char] ! <> if exit then
   s" createTextView" mk-is? if mk-id @ mk-line ! exit then
   s" createButton" mk-is? if mk-id @ s" click" mk-does s" }}" mk-end exit then
   s" createEditText" mk-is? if mk-id @ s" text" mk-does s\" ,\"text\":\"typed \\u00e9\\u003c\"}}" mk-end then ;
: mk-one ( -- )
   te-a te-n type cr
   s" newActivity" mk-is? if   \ in the task of another window, its number alone
     s" tid" mk-param nip if mk-aid @ mk-answer# else
       0 to jw-n s" [" jw+ mk-aid @ mk-aid# s" ,26720]" jw+ jw-a jw-n mk-answer then
     mk-aid @ s" create" mk-life  mk-aid @ s" resume" mk-life  1 mk-aid +! exit then
   s" finishActivity" mk-is? if s" aid" mk-param json-number s" destroy" mk-life exit then
   s" getDimensions" mk-is? if s" [100,200]" mk-answer exit then
   s" getScrollPosition" mk-is? if s" [0,55]" mk-answer exit then
   s" addBuffer" mk-is? if -1 mk-answer# exit then   \ no shared memory here
   s" getVersion" mk-is? if s" 7" mk-answer
     s\" {\"type\":\"invalidMethod\",\"value\":\"invalid method\"}" mk-event exit then
   s" getText" mk-is? if s\" \"q \\\" \\\\ \\u00e9 \\ud83d\\ude00\\n\\u003c\"" mk-answer exit then
   s" getConfiguration" mk-is? if s\" {\"country\":\"FR\",\"dark_mode\":true,\"density\":2.75}" mk-answer exit then
   s" createSpace" mk-is? if -1 mk-answer# exit then
   s" mockEvent" mk-is? if s" event" mk-param mk-event exit then
   s" mockLeave" mk-is? if bye then
   te-a te-n s" method" json-get json-text 6 min s" create" compare 0= if
     1 mk-id +!  mk-id @ mk-answer# then
   mk-play if mk-user then ;
: mk-run ( -- )
   z" MOCK_MAIN" lib-getenv z>s mk-connect to tg-main
   z" MOCK_EVENTS" lib-getenv z>s mk-connect to tg-events
   tg-main tg-len 1 read drop  tg-len c@ 1 <> if ." bad protocol" cr bye then
   0 tg-len c!  tg-main tg-len 1 write drop
   -1 to tg-ms
   begin te-a tg-main tg-frame while to te-n to te-a mk-one repeat ;
mk-run bye

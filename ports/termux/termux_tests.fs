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

\ Tests of lib/termux_api.fs and lib/termux_gui.fs without a phone: make -C ports/termux test
\ (it puts ports/termux/fake first in PATH: false termux-* commands, a false am, which starts
\ mock_plugin.fs).

needs ../../common/testing.fs
lib-needs termux_gui

only forth definitions
vocabulary termux-tests
also internals also posix also termux-tests definitions

create log-buf 20000 allot
: slurp ( z -- a n )
   lib-getenv z>s r/o open-file throw >r  log-buf 20000 r@ read-file throw  r> close-file throw  log-buf swap ;
: called ( -- a n )   z" FAKE_LOG" slurp ;
: str=assert ( a n b m -- )   2over 2over compare if }confirm 2swap ." ACTUAL: " type cr ." EXPECTED: " type cr 0 assert then 2drop 2drop ;
: js ( -- a n )   r~ {"a": {"id": 9, "s":"x\"}"}, "id":-42, "t":"q\" \\ \u00e9 \ud83d\ude00\n<", "l":[1,"b]",{"k":[2]},true], "e":""}~ ;

: test-json-get
   js s" id" json-get json-number -42 =assert
   js s" a" json-get s" s" json-get json-text s\" x\"}" str=assert
   js s" none" json-get nip 0 =assert
   js s" e" json-get json-text nip 0 =assert
   s\" \"text\"" s" id" json-get nip 0 =assert ;
: test-json-text   js s" t" json-get json-text s\" q\" \\ \xc3\xa9 \xf0\x9f\x98\x80\n<" str=assert ;
: test-json-nth
   js s" l" json-get 2 json-nth s\" {\"k\":[2]}" str=assert
   js s" l" json-get 3 json-nth json-true? assert
   js s" l" json-get 4 json-nth nip 0 =assert
   s" [ ]" 0 json-nth nip 0 =assert ;
: test-json-truncated
   s\" {\"a\":\"b" s" c" json-get nip 0 =assert   s" {" s" c" json-get nip 0 =assert
   s\" {\"a\":[1,{" s" c" json-get nip 0 =assert   s" " s" c" json-get nip 0 =assert ;

: test-run
   s" cat" termux-exec s" text" termux-in termux-run s" text" str=assert  termux-status 0 =assert
   s" sh" termux-exec s" -c" termux-arg s" exit 3" termux-arg termux-do  termux-status 3 =assert
   s" seq" termux-exec 100000 termux-arg# termux-run nip 588895 =assert ;
: test-run-time-limit
   300 to termux-ms  s" slow" termux-cmd ms-ticks termux-do ms-ticks swap - 3000 <assert
   10000 to termux-ms  termux-status -1 =assert ;
: test-toast   s" -s $(id) 'x'" termux-toast  called s" termux-toast [-s] <-s $(id) 'x'>" str=assert ;
: test-text-in-pad   \ the text of the caller may be in pad, or in the buffer of <# #>
   s" from pad" pad swap cmove  pad 8 termux-toast  called s" termux-toast [-s] <from pad>" str=assert ;
: test-text-in-hold
   57 0 <# [char] % hold #s #> s" t" 1234567 termux-notify
   called s" termux-notification [-i] [1234567] [-t] [t] <57%>" str=assert
   -20 termux-vibrate  called s" termux-vibrate [-d] [-20]" str=assert ;
: test-vibrate   300 termux-vibrate  called s" termux-vibrate [-d] [300]" str=assert ;
: test-battery   termux-battery% 55 =assert  termux-battery s" current" json-get json-number -287597 =assert ;
: test-clipboard
   termux-clipboard@ s\" l\xc3\xa9 \"x\"" str=assert
   s" a b" termux-clipboard!  called s" termux-clipboard-set <a b>" str=assert ;
: test-notify
   s" text" s" the title" 7 termux-notify
   called s" termux-notification [-i] [7] [-t] [the title] <text>" str=assert
   7 termux-notify-remove  called s" termux-notification-remove [7]" str=assert ;
: test-speak   s" hello" termux-speak  called s" termux-tts-speak <hello>" str=assert ;
: test-torch   0 termux-torch  called s" termux-torch [off]" str=assert ;
: test-volume
   s" music" termux-volume@ 4 =assert   s" none" termux-volume@ -1 =assert
   3 s" ring" termux-volume!  called s" termux-volume [ring] [3]" str=assert ;
: test-dialogs
   s" Name" termux-ask s\" a \"b\"" str=assert   called s" termux-dialog [text] [-t] [Name]" str=assert
   s" Sure?" termux-confirm assert ;

0 value w1   0 value w2   0 value got
: clicked   1 +to got  w1 tg-text@ nip 15 =assert  tg-id w2 =assert  got 2 = if tg-quit then ;
: fire ( id -- )   \ the false plugin sends a click of that view
   >r s" mockEvent" tg-method
   s\" {\"type\":\"click\",\"value\":{\"id\":" pad swap cmove  r> 0 <# #s #> tuck pad 30 + swap cmove
   s" }}" pad 30 + 3 pick + swap cmove  pad swap 32 + s" event" tg-json tg-send ;
: test-gui
   0 to got  tg-open tg-activity
   tg-page[ s\" a \"q\" \\" tg-label to w1  tg-row[ s" ok" tg-button to w2 ]tg-row ]tg-page
   ['] clicked w2 tg-on
   $ff8000 w1 tg-colour!   w1 tg-list[ s" 1" tg-item s" 2" tg-item ]tg-list   -1 w1 s" Text" tg-notice
   57 0 <# [char] % hold #s #> w1 tg-text!   \ a text in the buffer of <# #>
   w1 fire  w2 fire  w2 fire   tg-run
   got 2 =assert  tg-done? assert
   z" MOCK_LOG" slurp
   2dup s\" {\"method\":\"createTextView\",\"params\":{\"aid\":0,\"parent\":102,\"text\":\"a \\\"q\\\" \\\\\"}}" search nip nip assert
   2dup s\" \"params\":{\"aid\":0,\"id\":103,\"weight\":0}}" search nip nip assert
   2dup s\" \"createButton\",\"params\":{\"aid\":0,\"parent\":104," search nip nip assert
   2dup s\" \"id\":105,\"weight\"" search nip nip 0= assert   \ in a row, equal widths
   2dup s\" \"text\":\"57%\"}" search nip nip assert
   2dup s\" \"color\":-32768}" search nip nip assert
   2dup s\" \"list\":[\"1\",\"2\"]}" search nip nip assert
   s\" {\"method\":\"sendTextEvent\"" search nip nip assert ;
: logged? ( a n -- f )   z" MOCK_LOG" slurp 2swap search nip nip ;
: test-gui-theme   \ dark at first; light, the views get colours of their own; a new page forgets the actions
   tg-open tg-activity  tg-dark@ assert
   tg-page[ s" d" tg-button to w1 ]tg-page   ['] clicked w1 tg-on
   tg-phone-dark? assert   0 tg-dark!  tg-dark@ 0 =assert
   0 to got  tg-page[ s" l" tg-button drop  tg-spinner to w2 ]tg-page
   w1 fire   begin 1000 tg-wait assert  s" click" tg-type? until  tg-dispatch
   s\" \"windowBackground\":-1," logged? assert
   s\" \"id\":103,\"color\"" logged? 0= assert   \ dark: as the plugin made it
   s\" \"id\":106,\"color\":-2039584}" logged? assert
   s" mockEvent" tg-method
   s\" {\"type\":\"itemselected\",\"value\":{\"id\":108,\"selected\":\"two\"}}" s" event" tg-json tg-send
   w2 108 =assert  1000 tg-wait assert
   s" getVersion" tg-method tg-call 2drop   \ the call before it was read
   s\" \"id\":109,\"text\":\"two\"}" logged? assert
   got 0 =assert  tg-close ;
: test-gui-odd-event   \ the value of an event is not always an object
   tg-open  s" getVersion" tg-method tg-call json-number 7 =assert
   1000 tg-wait assert  s" invalidMethod" tg-type? assert  s" id" tg-value nip 0 =assert
   50 tg-wait 0 =assert  tg-close ;
: silent   s" mockSilent" tg-method tg-call 2drop ;
: test-gui-no-answer
   s" termux-gui: no answer, the connection is closed" expect-type out:cr
   tg-open 300 to tg-ms  ['] silent catch  10000 to tg-ms  -1 =assert  tg-done? assert ;
: test-gui-plugin-leaves
   tg-open tg-activity  s" mockLeave" tg-method tg-send  tg-run  tg-done? assert ;
: no-view   s" createSpace" tg-new tg-made ;
: test-gui-view-refused
   s" termux-gui: the view was not made" expect-type out:cr
   tg-open tg-activity  ['] no-view catch -1 =assert  tg-close ;
: test-gui-not-open
   s" termux-gui: not connected (tg-open)" expect-type out:cr
   ['] tg-quit catch -1 =assert ;

run-tests

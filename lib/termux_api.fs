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

( Termux:API: the phone through the termux-* commands of Android's Termux. lib/, read by lib-needs termux_api )
\
\   lib-needs termux_api
\   s" Hello" termux-toast      300 termux-vibrate      termux-battery% .
\   s" wifi-connectioninfo" termux-cmd  termux-run  s" ssid" json-get json-text type
\
\ Needs `pkg install termux-api` and the Termux:API app (from the same shop as Termux).
\ Each command is a process: about 0.3 s. Android asks for the permissions itself.
\ docs: ports/termux/README.md. Tests: make -C ports/termux test

vocabulary termux-internals
also posix also sockets also termux-internals definitions

( ---- Reading JSON: json-get and json-nth give the text of a value, as it is written ---- )
variable js-a   variable js-e   \ where the reader is, and the end
: js-c ( -- c )   js-a @ js-e @ < if js-a @ c@ else 0 then ;
: js+ ( -- )   1 js-a +! ;
: js-ws ( -- )   begin js-c dup 0<> swap 33 < and while js+ repeat ;
: js-string ( -- )   \ past a string, from its first quote
   js+  begin js-c dup 0<> swap [char] " <> and while
     js-c [char] \ = if js+ then js+
   repeat js+ ;
: js-open? ( c -- f )   dup [char] { = swap [char] [ = or ;
: js-close? ( c -- f )   dup [char] } = swap [char] ] = or ;
: js-nest ( -- )   \ past an object or an array, and all it holds
   0 begin
     js-c [char] " = if js-string else
       js-c js-open? if 1+ then  js-c js-close? if 1- then  js+
     then
     dup 0=  js-c 0= or
   until drop ;
: js-atom ( -- )   \ past a number, true, false, null; always goes on
   begin js+ js-c dup 33 < over [char] , = or swap js-close? or until ;
: js-value ( -- a n )
   js-ws js-a @
   js-c [char] " = if js-string else js-c js-open? if js-nest else js-atom then then
   js-a @ js-e @ min over - 0 max ;
: js-start ( a n c -- f )   \ reads a n; is c its first character?
   >r over + js-e ! js-a !  js-ws js-c r> = dup if js+ then ;
: js-comma ( -- )   js-ws js-c [char] , = if js+ then ;

( ---- The text of a JSON string, decoded: four buffers in turn, so four texts live at once ---- )
create jt-bufs 4 cells allot   jt-bufs 4 cells erase
variable jt-turn   variable jt-a   variable jt-n
: jt-c, ( c -- )   jt-a @ jt-n @ + c!  1 jt-n +! ;
: jt-room ( n -- )   \ a buffer of n bytes
   jt-turn @ 1+ 3 and dup jt-turn !  cells jt-bufs +
   dup @ rot 1 max resize throw  dup rot !  jt-a !  0 jt-n ! ;
: jt-utf8, ( u -- )
   dup $80 < if jt-c, exit then
   dup $800 < if dup 6 rshift $c0 or jt-c, else
     dup $10000 < if dup 12 rshift $e0 or jt-c, else
       dup 18 rshift $f0 or jt-c,  dup 12 rshift $3f and $80 or jt-c, then
     dup 6 rshift $3f and $80 or jt-c, then
   $3f and $80 or jt-c, ;
: js-digit ( -- n )   js-c js+
   dup [char] 9 <= if [char] 0 - else $20 or [char] a - 10 + then 15 and ;
: js-hex4 ( -- u )   0 4 0 do 4 lshift js-digit + loop ;
: js-unicode ( -- )   \ after \u; two halves (a surrogate pair) make one character
   js-hex4 dup $fc00 and $d800 = if
     js-c [char] \ = if js+ js+ js-hex4 $3ff and swap $3ff and 10 lshift + $10000 + then
   then jt-utf8, ;
: js-escape ( -- )
   js-c js+ case
     [char] n of 10 jt-c, endof   [char] t of 9 jt-c, endof
     [char] r of 13 jt-c, endof   [char] b of 8 jt-c, endof
     [char] f of 12 jt-c, endof   [char] u of js-unicode endof
     dup jt-c,
   endcase ;

( ---- The text of a JSON string being written: also used by termux_gui.fs ---- )
0 value jw-a   0 value jw-n   0 value jw-max
: jw-room ( n -- )
   jw-n + dup jw-max > if 2* 256 max  jw-a over resize throw to jw-a  to jw-max else drop then ;
: jw-c, ( c -- )   1 jw-room  jw-a jw-n + c!  jw-n 1+ to jw-n ;
: jw+ ( a n -- )   dup jw-room  tuck jw-a jw-n + swap cmove  jw-n + to jw-n ;
: jw-hex ( n -- )   15 and dup 9 > if 10 - [char] a + else [char] 0 + then jw-c, ;
: jw-char ( c -- )
   dup [char] " = over [char] \ = or if [char] \ jw-c, jw-c, exit then
   dup 32 < if s" \u00" jw+  dup 4 rshift jw-hex jw-hex exit then
   jw-c, ;
: jw-text ( a n -- )   [char] " jw-c,  0 ?do dup i + c@ jw-char loop drop  [char] " jw-c, ;
\ not with <# #>: the text of the caller may be there
: jw-digits ( n -- )   10 /mod ?dup if recurse then [char] 0 + jw-c, ;
: jw-num ( n -- )   dup 0< if [char] - jw-c, negate then jw-digits ;

( ---- Running a command: arguments, text for its input, its output, a time limit ---- )
z" kill" 2 sysfunc c-kill      z" setpgid" 2 sysfunc c-setpgid   z" _exit" 1 sysfunc c-exit
8192 constant tx-max
create tx-args tx-max allot   variable tx-args#
64 constant tx-argc-max
create tx-argv tx-argc-max 1+ cells allot   variable tx-argc
2variable tx-in
0 value tx-buf   0 value tx-n   0 value tx-size
create tx-fd-in 8 allot   create tx-fd-out 8 allot   \ two pipes: read end, write end
create tx-poll 8 allot   variable tx-wstat   variable tx-pid   variable tx-end
: tx-add ( a n -- )   \ one argument more, zero terminated
   tx-args# @ over + 1+ tx-max >  tx-argc @ tx-argc-max >= or
     if ." termux: the arguments are too long" cr -1 throw then
   tx-args tx-args# @ +  dup tx-argv tx-argc @ cells + !  1 tx-argc +!
   0 tx-argv tx-argc @ cells + !
   2dup + 0 swap c!  over 1+ tx-args# +!  swap cmove ;
\ neither pad nor <# #> in what follows: the text of the caller may be there
: tx-more-text ( a n -- )   \ goes on with the argument whose final zero was taken back
   tx-args# @ over + 1+ tx-max > if ." termux: the arguments are too long" cr -1 throw then
   tx-args tx-args# @ +  2dup + 0 swap c!  over 1+ tx-args# +!  swap cmove ;
create tx-digits 24 allot   variable tx-digit
: tx-digit, ( c -- )   -1 tx-digit +!  tx-digit @ c! ;
: tx-number ( n -- a n )
   tx-digits 24 + tx-digit !  dup abs
   begin 10 /mod swap [char] 0 + tx-digit, dup 0= until drop
   0< if [char] - tx-digit, then  tx-digit @ tx-digits 24 + over - ;
: tx-child ( -- )   \ in the new process: never comes back
   0 0 c-setpgid drop
   SIGPIPE SIG_DFL signal drop   \ lugforth ignores it, a command must not
   tx-fd-in sl@ 0 dup2 drop   tx-fd-out 4 + sl@ 1 dup2 drop
   tx-fd-in sl@ close drop   tx-fd-in 4 + sl@ close drop
   tx-fd-out sl@ close drop   tx-fd-out 4 + sl@ close drop
   tx-argv @ tx-argv execvp drop  127 c-exit drop ;
: tx-poll? ( fd ms -- f )   \ something to read (or the end) within ms; ms < 0: no limit
   swap tx-poll l!  1 tx-poll 4 + l!  tx-poll 1 rot poll sign-extend 0> ;
: tx-left ( -- ms )   tx-end @ dup 0< 0= if ms-ticks - 0 max then ;
: tx-more ( -- f )   \ reads what came; false at the end of the output
   tx-n 4096 + tx-size > if tx-size 2* 16384 max dup to tx-size  tx-buf swap resize throw to tx-buf then
   tx-fd-out sl@ tx-buf tx-n + 4096 read dup 0> if tx-n + to tx-n -1 else drop 0 then ;
: tx-read ( -- f )   \ the whole output; false when the time is over
   begin tx-fd-out sl@ tx-left tx-poll? while tx-more 0= if -1 exit then repeat 0 ;
: tx-write ( -- )   \ the input, then its end
   tx-in 2@ begin dup while
     2dup tx-fd-in 4 + sl@ -rot write dup 1 < if drop dup then /string
   repeat 2drop  tx-fd-in 4 + sl@ close drop ;

also forth definitions

( ---- JSON ---- )
: json-get ( a n key kn -- a' n' )   \ the value of a key of an object, 0 0 when there is none
   2>r  [char] { js-start 0= if 2r> 2drop 0 0 exit then
   begin js-ws js-c [char] " = while
     js-value 1 /string 1- 2r@ compare 0=  js-ws js+
     js-value rot if 2r> 2drop exit then
     2drop js-comma
   repeat 2r> 2drop 0 0 ;
: json-nth ( a n i -- a' n' )   \ the i-th value of an array, from 0; 0 0 after the last
   -rot [char] [ js-start 0= if drop 0 0 exit then
   begin js-ws js-c dup 0<> swap js-close? 0= and while
     js-value rot dup 0= if drop exit then
     1- -rot 2drop js-comma
   repeat drop 0 0 ;
: json-text ( a n -- a' n' )   \ a string without its quotes and escapes; other values as they are
   dup 0= if exit then   over c@ [char] " <> if exit then
   dup jt-room  over + js-e ! js-a !  js+
   begin js-c dup 0<> over [char] " <> and while
     js+ dup [char] \ = if drop js-escape else jt-c, then
   repeat drop  jt-a @ jt-n @ ;
: json-number ( a n -- n )   \ the whole part of a number
   over >r  dup 0> if over c@ [char] - = if 1 /string then then
   0 0 2swap >number 2drop drop
   r> dup if c@ [char] - = if negate then else drop then ;
: json-true? ( a n -- f )   s" true" compare 0= ;

( ---- Any command: name it, add its arguments, run it ---- )
10000 value termux-ms   \ the time limit of a command in milliseconds, -1 for none
0 value termux-status   \ after termux-run: 0 fine, 127 not found, -1 out of time
: termux-exec ( a n -- )   \ a program, by its whole name
   0 tx-args# !  0 tx-argc !  0 0 tx-in 2!  tx-add ;
: termux-arg ( a n -- )   tx-add ;
: termux-arg# ( n -- )   tx-number tx-add ;
: termux-cmd ( a n -- )   \ s" toast" termux-cmd is the program termux-toast
   s" termux-" termux-exec  -1 tx-args# +!  tx-more-text ;
: termux-in ( a n -- )   tx-in 2! ;   \ the text the command reads; it must live until termux-run
: termux-run ( -- a n )   \ what the command wrote, there until the next termux-run
   0 to tx-n  tx-fd-in pipe sign-extend throw  tx-fd-out pipe sign-extend throw
   termux-ms dup 0< 0= if ms-ticks + then tx-end !
   fork sign-extend dup 0= if drop tx-child then
   dup 0< if drop ." termux: no process" cr -1 throw then  tx-pid !
   tx-fd-in sl@ close drop   tx-fd-out 4 + sl@ close drop
   tx-write  tx-read
   tx-fd-out sl@ close drop
   dup 0= if tx-pid @ negate SIGKILL c-kill drop then
   tx-pid @ tx-wstat 0 waitpid drop
   if tx-wstat sl@ 8 rshift 255 and else -1 then to termux-status
   termux-status 127 = if
     tx-argv @ z>s type ." : not found. In Termux: pkg install termux-api" cr -1 throw then
   tx-buf tx-n ;
: termux-do ( -- )   termux-run 2drop ;   \ runs it, for what it does

( ---- The usual ones ---- )
: termux-toast ( a n -- )   s" toast" termux-cmd  s" -s" termux-arg  termux-in termux-do ;
: termux-vibrate ( ms -- )   s" vibrate" termux-cmd  s" -d" termux-arg  termux-arg# termux-do ;
: termux-battery ( -- a n )   s" battery-status" termux-cmd termux-run ;   \ JSON: percentage, status, temperature...
: termux-battery% ( -- n )   termux-battery s" percentage" json-get json-number ;
: termux-clipboard@ ( -- a n )   s" clipboard-get" termux-cmd termux-run ;
: termux-clipboard! ( a n -- )   s" clipboard-set" termux-cmd termux-in termux-do ;
: termux-speak ( a n -- )   \ says it, and waits for the end
   termux-ms >r -1 to termux-ms  s" tts-speak" termux-cmd termux-in  ['] termux-do catch
   r> to termux-ms throw ;
\ a notification; the same id replaces it
: termux-notify ( text n title n id -- )
   s" notification" termux-cmd  s" -i" termux-arg termux-arg#
   s" -t" termux-arg termux-arg  termux-in termux-do ;
: termux-notify-remove ( id -- )   s" notification-remove" termux-cmd termux-arg# termux-do ;
: termux-torch ( f -- )   s" torch" termux-cmd  if s" on" else s" off" then termux-arg termux-do ;
: termux-volume@ ( stream n -- n )   \ s" music" s" ring" s" alarm" s" notification" s" system" s" call"; -1: no such stream
   2>r  s" volume" termux-cmd termux-run
   0 begin >r 2dup r@ json-nth dup while   ( a n item in )
     2dup s" stream" json-get 1 /string 1- 0 max  r> 2r@ rot >r compare 0=
     if s" volume" json-get json-number nip nip  r> drop 2r> 2drop exit then
     2drop r> 1+
   repeat 2drop 2drop  r> drop 2r> 2drop -1 ;
: termux-volume! ( n stream n -- )   s" volume" termux-cmd termux-arg termux-arg# termux-do ;

( ---- Dialogs of Android: they wait for the user, without a time limit ---- )
: termux-dialog ( title n widget n -- )   \ then termux-arg for its options, and termux-answer
   s" dialog" termux-cmd termux-arg  s" -t" termux-arg termux-arg ;
: termux-answer ( -- a n )   \ the JSON answer: code, text, index...
   termux-ms >r -1 to termux-ms  ['] termux-run catch  r> to termux-ms throw ;
: termux-ask ( title n -- a n )   \ asks for a line; n is 0 when cancelled
   s" text" termux-dialog termux-answer
   2dup s" code" json-get json-number -1 = if s" text" json-get json-text else drop 0 then ;
: termux-confirm ( title n -- f )   \ yes or no
   s" confirm" termux-dialog termux-answer s" text" json-get json-text s" yes" compare 0= ;

only forth definitions

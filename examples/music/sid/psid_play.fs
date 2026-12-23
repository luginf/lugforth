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

\ Plays a PSID file straight to the sound card (SDL2 audio queue, mono 44100 Hz), no WAV.
\   lugforth -e "include examples/music/sid/psid_play.fs" -e "psid-play song.sid" -e bye
\ or, once loaded, at the prompt:  psid-play song.sid      (any key stops, Space pauses)
\ `n psid-song !` chooses a song (from 0), `n psid-limit !` the length in seconds (default 60).
\ Needs the SDL2 build of lugforth (the words of gfx: audio-open, audio-queue, audio-queued).
\ About 2 times faster than real time on lugforth, so it plays without gaps.

include psid.fs
also gfx
also forth definitions previous

create pp-buf 8192 allot            \ up to 4096 samples of 16 bits (a frame of 50 Hz needs 882)
variable pp-n

: pp-sample ( l r -- )   drop pp-buf pp-n @ 2* + w!  1 pp-n +! ;
: pp-wait ( -- )   begin audio-queued 4410 > while 10 ms repeat ;
: pp-key ( -- f )   \ true when the playing must stop
   key? 0= if 0 exit then
   key bl = if
      begin key? 0= while 50 ms repeat key drop  0 exit
   then -1 ;
: pp-mm ( n -- )   60 /mod 2 .r ." :" 0 <# # # #> type ;

: psid-play ( "in.sid" -- )
   parse-name dup 0= if 2drop ." usage: psid-play song.sid" cr exit then
   dup ps-inn !  ps-inb swap move
   ps-inb ps-inn @ psid-load  .( ) $16 pstr ."  - " $36 pstr cr
   audio-open audio-open? 0= if ." no sound device" cr exit then
   psid-song @ 0< if ps-first @ 1- 0 max else psid-song @ then  psid-start
   0 psid-limit @ ps-rate @ * 0 { tot dn }
   drop
   begin  dn tot < pp-key 0= and  while
      0 pp-n !  psid-run ['] pp-sample psid-render
      pp-wait  pp-buf pp-n @ audio-queue
      pp-n @ +to dn
      dn ps-rate @ / 4 mod 0= if 13 emit dn ps-rate @ / pp-mm then
   repeat
   begin audio-queued while 20 ms repeat
   cr ." done" cr ;

.( At this prompt you can type:  psid-play song.sid ) cr

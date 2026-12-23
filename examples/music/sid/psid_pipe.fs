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

\ Plays a PSID file with gforth, with no WAV: the samples go through a pipe to a player of raw sound
\ (aplay of ALSA by default). A gforth file (open-pipe is gforth's), the SDL2 words of lugforth are not used.
\   gforth examples/music/sid/psid_pipe.fs -e "psid-pipe-play song.sid" -e bye
\ `n psid-song !` chooses a song (from 0), `n psid-limit !` the length in seconds (60 by default), and
\ `s" command" psid-cmd!` another player, which must read raw signed 16 bit little endian, mono, 44100 Hz
\ on its input, for instance  s" paplay --raw --format=s16le --rate=44100 --channels=1" psid-cmd!
\ or  s" ffplay -nodisp -autoexit -loglevel quiet -f s16le -ar 44100 -ac 1 -" psid-cmd!
\ The player's buffer paces the program (it is 0.7 s ahead); Ctrl-C stops it.

include psid.fs

create pcmd 256 allot   variable pcmd-n
: psid-cmd! ( a n -- )   255 min dup pcmd-n !  pcmd swap move ;
s" aplay -q -t raw -f S16_LE -r 44100 -c 1" psid-cmd!

create pbuf 8192 allot   variable pn   variable pfid
: pp-sample ( l r -- )   drop pbuf pn @ 2* + w!  1 pn +! ;

: psid-pipe-play ( "in.sid" -- )
   parse-name dup 0= if 2drop ." usage: psid-pipe-play song.sid" cr exit then
   dup ps-inn !  ps-inb swap move
   ps-inb ps-inn @ psid-load   $16 pstr ."  - " $36 pstr cr
   psid-song @ 0< if ps-first @ 1- 0 max else psid-song @ then  psid-start
   pcmd pcmd-n @ w/o open-pipe throw pfid !
   psid-limit @ ps-rate @ * 0 { tot dn }
   begin  dn tot <  while
      0 pn !  psid-run ['] pp-sample psid-render
      pbuf pn @ 2* pfid @ write-file throw
      pn @ +to dn
   repeat
   pfid @ close-pipe 2drop
   ." done" cr ;

.( At this prompt you can type:  psid-pipe-play song.sid ) cr

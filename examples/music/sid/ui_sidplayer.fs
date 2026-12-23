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

\ A player of SID files (Commodore 64 music, .sid) in a native window, like ../ym2149/ui_ayplayer.fs:
\ Open (file selector), Play / Pause, Stop, Next (the next song of the file), a progress bar with the time,
\ title, author and release, an Info menu. The program of the file runs on the 6502 of mos6502.fs and
\ the sound is the chip of sid.fs (see psid.fs for what is and is not played).
\   lugforth examples/music/sid/ui_sidplayer.fs
\   gforth examples/music/sid/ui_sidplayer.fs     (gforth 1.0, gcc and aplay: see ports/gforth/ui.fs)
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md) and the sound of the SDL2 build (the samples
\ are queued to the sound card every 20 ms, 0.1 s ahead). Mono. A SID file does not say how long it
\ lasts: the bar runs over `psid-limit` seconds (3 minutes here), then the song stops.

[undefined] psid-load [if] include psid.fs [then]
[defined] c-library [if]   \ gforth: the window words and a sound through a pipe (ports/gforth)
   [defined] lug-packed [if]   ui audio-pipe   \ through the layer, lugforth.fs or its one file
   [else]  require ../../../ports/gforth/ui.fs  require ../../../ports/gforth/audio_pipe.fs  [then]
[else]
ui
also gfx
also forth definitions previous   \ the words of ui are in forth, those of gfx are only searched
[then]

180 psid-limit !
0 value w-info   0 value w-title   0 value w-author   0 value w-comment   0 value w-time   0 value w-bar   0 value w-play-pause
0 value loaded   0 value playing   0 value paused
variable sid-n                   \ the song playing, from 0
variable done                    \ the samples played
create fbuf 8192 allot   variable fn
create yname 512 allot   0 value yname#
create tbuf 64 allot
create ibuf 1024 allot   variable in
create tmp 40 allot

: say ( a n w -- )   ui-text! ;
: ps-str ( off -- a n )          \ a text of the header, up to 32 bytes
   tmp 33 0 fill  32 0 do dup i + pb dup tmp i + c! 0= if leave then loop drop
   tmp dup begin dup c@ while 1+ repeat over - ;

: total ( -- n )   psid-limit @ ps-rate @ * ;
\ the time as text, built by hand in tbuf
variable tn
: t+ ( c -- )   tbuf tn @ + c!  1 tn +! ;
: t2 ( n -- )   10 /mod [char] 0 + t+ [char] 0 + t+ ;
: tmin ( s -- )   60 /mod t2 [char] : t+ t2 ;
: show-time ( -- )
   0 tn !  done @ ps-rate @ / tmin
   s"  / " 0 do dup i + c@ t+ loop drop
   psid-limit @ tmin
   tbuf tn @ w-time say
   done @ 100 total */  w-bar ui-value! ;

: show-tags ( -- )
   $16 ps-str dup 0= if 2drop s" (no title)" then w-title say
   $36 ps-str w-author say
   $56 ps-str w-comment say ;

: rewind ( -- )   0 done !  sid-n @ psid-start ;
: stop-song ( -- )   0 to playing  0 to paused  silence  s" Play" w-play-pause say  loaded if rewind show-time then ;

: open-song ( a n -- )
   0 to playing  silence
   ['] psid-load catch if  2drop  s" not a PSID file this player reads" w-title say  exit  then
   ps-first @ 1- 0 max sid-n !
   -1 to loaded  rewind  show-tags  show-time ;
: choose ( -- )
   ui-file-open dup 0= if 2drop exit then
   511 min dup to yname#  yname swap cmove
   yname yname# open-song ;
: next-song ( -- )
   loaded 0= if exit then
   ps-songs @ 2 < if exit then
   0 to playing  0 to paused  silence  s" Play" w-play-pause say
   sid-n @ 1+ ps-songs @ mod sid-n !
   rewind show-time ;

: play-pause ( -- )
   loaded 0= if choose then
   loaded 0= if exit then
   audio-open
   playing 0= if
      done @ total >= if rewind then
      -1 to playing  0 to paused  s" Pause" w-play-pause say
   else
      paused if 0 to paused s" Pause" w-play-pause say
      else -1 to paused s" Resume" w-play-pause say  silence then
   then ;

: sample ( l r -- )   drop fbuf fn @ 2* + w!  1 fn +! ;
: feed-frame ( -- )
   done @ total >= if  stop-song exit  then
   0 fn !  psid-run ['] sample psid-render
   fbuf fn @ audio-queue  fn @ done +! ;

defer next-feed
: tick ( -- )
   playing paused 0= and if
      3 0 do  playing if audio-queued 4410 < if feed-frame then then  loop
      show-time
   then
   20 ['] next-feed ui-after ;
' tick is next-feed

\ the Info menu: the figures of the song in a label under the time (a message box would stop the music)
: i+ ( a n -- )   dup in @ + 1000 > if 2drop exit then  ibuf in @ + swap dup in +! cmove ;
: i-nl ( -- )   10 ibuf in @ + c!  1 in +! ;
: i-num ( n -- )   s>d <# #s #> i+ ;
: i-hex ( n -- )   hex s>d <# # # # # #> decimal s" $" i+ i+ ;
: info-sid ( -- )
   0 pb [char] R = if s" Format: RSID (needs a whole C64: may not play)" else s" Format: PSID" then i+
   s"  v" i+  4 pb16 i-num  i-nl
   s" Title: " i+  $16 ps-str i+  i-nl
   s" Author: " i+  $36 ps-str i+  i-nl
   s" Released: " i+  $56 ps-str i+  i-nl
   s" File: " i+  yname yname# i+  i-nl
   s" Song " i+  sid-n @ 1+ i-num  s"  of " i+  ps-songs @ i-num  i-nl
   s" init " i+  ps-init @ i-hex  s"  play " i+  ps-play @ i-hex
   ps-clock @ 1022730 = if s"  (NTSC)" else s"  (PAL)" then i+
   s" , chip " i+ sid-model @ 2 = if s" 8580" else s" 6581" then i+ ;
: show-info ( a n -- )   w-info ui-text!  -1 w-info ui-visible! ;
: hide-info ( -- )   0 w-info ui-visible! ;
: song-info ( -- )
   loaded 0= if s" No song loaded: open a .sid file first." ui-message exit then
   0 in !  info-sid  ibuf in @ show-info ;
: about ( -- )
   0 in !
   s" SID player (examples/music/sid)" i+  i-nl
   s" PSID files: a 6502 program and the SID chip, both emulated" i+  i-nl
   s" Not done: RSID, digis, the exact filter. Mono." i+
   ibuf in @ show-info ;

: build ( -- )
   s" SID player" ui-window
   s" File" ui-menu[
      s" Open..." ['] choose ui-item
      s" Next song" ['] next-song ui-item
      s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Info" ui-menu[
      s" Song info" ['] song-info ui-item
      s" About" ['] about ui-item
      s" Hide info" ['] hide-info ui-item
   ]ui-menu
   ui-row[
      s" Open..." ['] choose ui-button
      s" Play" ['] play-pause ui-button  ui-last to w-play-pause
      s" Stop" ['] stop-song ui-button
      s" Next" ['] next-song ui-button
   ]ui-row
   s" Open a .sid file" ui-label  ui-last to w-title
   s" " ui-label  ui-last to w-author
   s" " ui-label  ui-last to w-comment
   ui-progress  to w-bar
   s" 00:00 / 03:00" ui-label  ui-last to w-time
   s" " ui-label  ui-last to w-info  0 w-info ui-visible! ;

build
20 ' next-feed ui-after
ui-run
bye

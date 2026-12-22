\ Copyright 2026 Luginfo10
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

\ A player of YM files in a native window: Open (file selector), Play / Pause, Stop, a progress bar
\ with the time, the title, the author and the comment of the song.
\   lugforth examples/music/ym2149/ui_ymplayer.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md) and the sound of the SDL2 build (the
\ samples are queued to the sound card every 20 ms, 0.1 s ahead). Mono. The YM5/YM6 effects are not
\ played (see ymf.fs).

include ymf.fs
ui
also gfx
also forth definitions previous   \ the words of ui are in forth, those of gfx are only searched

0 value w-title   0 value w-author   0 value w-comment   0 value w-time   0 value w-bar   0 value w-play-pause
0 value loaded   0 value playing   0 value paused
create fbuf 4096 allot
create yname 512 allot   0 value yname#
create tbuf 64 allot
create ibuf 1024 allot   variable in

: say ( a n w -- )   ui-text! ;
: two ( n -- )   0 <# # # #> ;

\ the time as text, built by hand in tbuf
variable tn
: t+ ( c -- )   tbuf tn @ + c!  1 tn +! ;
: t2 ( n -- )   10 /mod [char] 0 + t+ [char] 0 + t+ ;
: tmin ( s -- )   60 /mod t2 [char] : t+ t2 ;
: show-time ( -- )
   0 tn !  ymf-done @ ay-rate @ / tmin
   s"  / " 0 do dup i + c@ t+ loop drop
   ymf-frames @ ymf-freq @ / tmin
   tbuf tn @ w-time say
   ymf-frames @ if  ymf-f @ 100 ymf-frames @ */  w-bar ui-value!  then ;

: str-of ( a -- a n )   dup begin dup c@ while 1+ repeat over - ;
: show-tags ( -- )
   ymf-name @ str-of dup 0= if 2drop s" (no title)" then w-title say
   ymf-author @ str-of w-author say
   ymf-comment @ str-of w-comment say ;

: status ( a n -- )   w-comment say ;

: silence-now ( -- )   silence ;
: rewind ( -- )   0 ymf-f !  0 ymf-done !  0 ymf-acc !  ymf-clock @ ay-clock !  0 ay-model !  ay-reset ;
: stop-song ( -- )   0 to playing  0 to paused  silence-now  s" Play" w-play-pause say  loaded if rewind show-time then ;
: finish ( -- )   stop-song ;

: open-song ( a n -- )
   0 to playing
   silence-now
   ['] ymf-load catch if  2drop  s" not a YM file this player reads" w-title say  exit  then
   -1 to loaded  rewind  show-tags  show-time ;
: choose ( -- )
   ui-file-open dup 0= if 2drop exit then
   511 min dup to yname#  yname swap cmove
   yname yname# open-song ;

: play-pause ( -- )
   loaded 0= if choose then
   loaded 0= if exit then
   audio-open
   playing 0= if
      ymf-f @ ymf-frames @ >= if rewind then
      -1 to playing  0 to paused  s" Pause" w-play-pause say
   else
      paused if 0 to paused s" Pause" w-play-pause say
      else -1 to paused s" Resume" w-play-pause say  silence-now then
   then ;

: feed-frame ( -- )
   ymf-f @ ymf-frames @ >= if  finish exit  then
   ymf-f @ ymf-set-frame  ymf-samples dup ymf-done +!
   dup 0 ?do  ay-step + 2/ fbuf i 2* + w!  loop
   fbuf swap audio-queue   1 ymf-f +! ;

defer next-feed
: tick ( -- )
   playing paused 0= and if
      3 0 do  playing if audio-queued 4410 < if feed-frame then then  loop
      show-time
   then
   20 ['] next-feed ui-after ;
' tick is next-feed

\ the Info menu: the tags and the figures of the song in a message box, and a short About
: i+ ( a n -- )   dup in @ + 1000 > if 2drop exit then  ibuf in @ + swap dup in +! cmove ;
: i-nl ( -- )   10 ibuf in @ + c!  1 in +! ;
: i-num ( n -- )   s>d <# #s #> i+ ;
: song-info ( -- )
   loaded 0= if s" No song loaded: open a .ym file first." ui-message exit then
   0 in !
   s" Format: " i+  ymf-fmt i+
   ymf-v56? if  s"  - support incomplete, effects not played" i+
      ymf-fx? if s" ; this song seems to use some" else s" ; none detected here" then i+  then  i-nl
   s" Title: " i+  ymf-name @ str-of i+  i-nl
   s" Author: " i+  ymf-author @ str-of i+  i-nl
   s" Comment: " i+  ymf-comment @ str-of i+  i-nl
   s" File: " i+  yname yname# i+  i-nl
   ymf-frames @ i-num s"  frames at " i+  ymf-freq @ i-num s"  Hz (" i+
   ymf-frames @ ymf-freq @ / i-num s"  s)" i+  i-nl
   s" Chip clock: " i+  ymf-clock @ i-num s"  Hz" i+  i-nl
   s" Loop at frame " i+  ymf-loopf @ i-num
   ibuf in @ ui-message ;
: about ( -- )
   s" YM player: YM2! to YM6! files, LHA packed or not, played by the YM2149 emulator of examples/music/ym2149. The effects of YM5/YM6 (SID voices, sync buzzer, digidrums) are not played. Mono." ui-message ;

: build ( -- )
   s" YM player" ui-window
   s" File" ui-menu[
      s" Open..." ['] choose ui-item
      s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Info" ui-menu[
      s" Song info" ['] song-info ui-item
      s" About" ['] about ui-item
   ]ui-menu
   ui-row[
      s" Open..." ['] choose ui-button
      s" Play" ['] play-pause ui-button  ui-last to w-play-pause
      s" Stop" ['] stop-song ui-button
   ]ui-row
   s" Open a .ym file (LHA packed or not)" ui-label  ui-last to w-title
   s" " ui-label  ui-last to w-author
   s" " ui-label  ui-last to w-comment
   ui-progress  to w-bar
   s" 00:00 / 00:00" ui-label  ui-last to w-time ;

build
20 ' next-feed ui-after
ui-run
bye

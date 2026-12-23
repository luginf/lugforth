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

\ A player of YM and AY files in a native window: Open (file selector), Play / Pause, Stop, a
\ progress bar with the time, the title, the author and a comment, an Info menu. It reads the
\ files of ymf.fs (.ym, the registers of the chip, LHA packed or not) and of ayf.fs (.ay, ZX
\ Spectrum music: a Z80 program, run by the Z80 of z80.fs); it looks at the start of the file,
\ not at its name.
\   lugforth examples/music/ym2149/ui_ayplayer.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md) and the sound of the SDL2 build (the
\ samples are queued to the sound card every 20 ms, 0.1 s ahead). Mono. The YM5/YM6 effects are not
\ played (see ymf.fs); the .ay limits are those of ayf.fs (Amstrad files; the beeper has no contention).

[undefined] ymf-load [if] include ymf.fs [then]
[undefined] ayf-load [if] include ayf.fs [then]
ui
also gfx
also forth definitions previous   \ the words of ui are in forth, those of gfx are only searched

0 value w-info   0 value w-title   0 value w-author   0 value w-comment   0 value w-time   0 value w-bar   0 value w-play-pause
0 value loaded   0 value playing   0 value paused
0 value kind                      \ 0 a YM file, 1 an AY file
variable ay-pos                   \ the frames played of an AY file
create fbuf 4096 allot
create yname 512 allot   0 value yname#
create tbuf 64 allot
create ibuf 1024 allot   variable in
create magic 8 allot

: say ( a n w -- )   ui-text! ;
: str-of ( a -- a n )   dup begin dup c@ while 1+ repeat over - ;
: ay-str ( off -- a n )   ayf-a @ + str-of ;

\ what the two kinds of file have in common: the position, the length and the speed in frames
: cur-song ( -- n )   ayf-song-n @ 0< if ayf-first @ else ayf-song-n @ then  dup ayf-nsongs @ >= if drop 0 then ;
: total ( -- n )   kind if ayf-frames dup 250 < ayf-free @ and if drop 0 then dup 0= if drop 9000 then else ymf-frames @ then ;
: pos ( -- n )   kind if ay-pos @ else ymf-f @ then ;
: fps ( -- n )   kind if 50 else ymf-freq @ dup 0= if drop 50 then then ;

\ the time as text, built by hand in tbuf
variable tn
: t+ ( c -- )   tbuf tn @ + c!  1 tn +! ;
: t2 ( n -- )   10 /mod [char] 0 + t+ [char] 0 + t+ ;
: tmin ( s -- )   60 /mod t2 [char] : t+ t2 ;
: show-time ( -- )
   0 tn !  ymf-done @ ay-rate @ / tmin
   s"  / " 0 do dup i + c@ t+ loop drop
   total fps / tmin
   tbuf tn @ w-time say
   total if  pos 100 total */  w-bar ui-value!  then ;

: show-tags ( -- )
   kind if
      cur-song ayf-song-name ay-str dup 0= if 2drop s" (no title)" then w-title say
      12 arel ay-str w-author say
      14 arel ay-str w-comment say
   else
      ymf-name @ str-of dup 0= if 2drop s" (no title)" then w-title say
      ymf-author @ str-of w-author say
      ymf-comment @ str-of w-comment say
   then ;

: rewind ( -- )
   0 ymf-done !
   kind if
      0 ay-pos !  ayf-start
   else
      0 ymf-f !  0 ymf-acc !  ymf-clock @ ay-clock !  0 ay-model !  ay-reset
   then ;
: stop-song ( -- )   0 to playing  0 to paused  silence  s" Play" w-play-pause say  loaded if rewind show-time then ;

: ay-file? ( a n -- f )
   r/o open-file if drop 0 exit then  >r
   magic 4 r@ read-file 2drop  r> close-file drop
   magic 4 s" ZXAY" compare 0= ;
: open-song ( a n -- )
   0 to playing  silence
   2dup ay-file? if
      -1 ayf-song-n !
      ['] ayf-load catch if  2drop  s" not an .ay file this player reads" w-title say  exit  then
      1 to kind
   else
      ['] ymf-load catch if  2drop  s" not a YM file this player reads" w-title say  exit  then
      0 to kind
   then
   -1 to loaded  rewind  show-tags  show-time ;
: choose ( -- )
   ui-file-open dup 0= if 2drop exit then
   511 min dup to yname#  yname swap cmove
   yname yname# open-song ;
: next-song ( -- )                   \ an .ay file can hold several songs
   loaded 0= kind 0= or if exit then
   ayf-nsongs @ 2 < if exit then
   0 to playing  0 to paused  silence  s" Play" w-play-pause say
   cur-song 1+ ayf-nsongs @ mod ayf-song-n !
   rewind show-tags show-time ;

: can-play? ( -- f )   loaded  kind if ayf-alive @ and then ;
: play-pause ( -- )
   loaded 0= if choose then
   can-play? 0= if exit then
   audio-open
   playing 0= if
      pos total >= if rewind then
      -1 to playing  0 to paused  s" Pause" w-play-pause say
   else
      paused if 0 to paused s" Pause" w-play-pause say
      else -1 to paused s" Resume" w-play-pause say  silence then
   then ;

: put-samples ( n -- )               \ n samples of the chip, mixed to mono, queued
   dup ymf-done +!
   dup 0 ?do  ay-step + 2/ fbuf i 2* + w!  loop
   fbuf swap audio-queue ;
: put-ay-samples ( n -- )            \ the n samples of an .ay frame (chip and beeper), mixed to mono, queued
   dup ymf-done +!
   dup 0 ?do  i ayf-sample + 2/ fbuf i 2* + w!  loop
   fbuf swap audio-queue ;
: feed-frame ( -- )
   pos total >= if  stop-song exit  then
   kind if
      ayf-run-frame  ay-rate @ 50 / put-ay-samples  ayf-end-frame  1 ay-pos +!
   else
      ymf-f @ ymf-set-frame  ymf-samples put-samples  1 ymf-f +!
   then ;

defer next-feed
: tick ( -- )
   playing paused 0= and if
      3 0 do  playing if audio-queued 4410 < if feed-frame then then  loop
      show-time
   then
   20 ['] next-feed ui-after ;
' tick is next-feed

\ the Info menu: the tags and the figures of the song in a label under the time (not a message box: it would stop the music), and a short About
: i+ ( a n -- )   dup in @ + 1000 > if 2drop exit then  ibuf in @ + swap dup in +! cmove ;
: i-nl ( -- )   10 ibuf in @ + c!  1 in +! ;
: i-num ( n -- )   s>d <# #s #> i+ ;
: info-ym ( -- )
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
   s" Loop at frame " i+  ymf-loopf @ i-num ;
: info-ay ( -- )
   s" Format: .ay, " i+  ayf-cpc @ if s" Amstrad CPC (not verified)" else s" ZX Spectrum" then i+  i-nl
   s" Title: " i+  cur-song ayf-song-name ay-str i+  i-nl
   s" Author: " i+  12 arel ay-str i+  i-nl
   s" Misc: " i+  14 arel ay-str i+  i-nl
   s" File: " i+  yname yname# i+  i-nl
   s" Song " i+  cur-song 1+ i-num s"  of " i+  ayf-nsongs @ i-num
   s"  (" i+  ayf-frames 50 / i-num s"  s)" i+  i-nl
   s" Chip clock: " i+  ay-clock @ i-num s"  Hz" i+  i-nl
   s" A Z80 program, with its beeper" i+ ;
: show-info ( a n -- )                      \ the text goes in a label of the window, so the timer, hence the music, goes on
   w-info ui-text!  -1 w-info ui-visible! ;
: hide-info ( -- )   0 w-info ui-visible! ;
: song-info ( -- )
   loaded 0= if s" No song loaded: open a .ym or .ay file first." ui-message exit then
   0 in !
   kind if info-ay else info-ym then
   ibuf in @ show-info ;
: about ( -- )
   0 in !
   s" AY / YM player (examples/music/ym2149)" i+  i-nl
   s" .ym files (YM2! to YM6!, LHA packed or not)" i+  i-nl
   s" .ay files (ZX Spectrum: a Z80 program, with its beeper)" i+  i-nl
   s" Not played: the YM5/YM6 effects. No memory contention. Mono." i+
   ibuf in @ show-info ;

: build ( -- )
   s" AY / YM player" ui-window
   s" File" ui-menu[
      s" Open..." ['] choose ui-item
      s" Next song (.ay)" ['] next-song ui-item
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
   s" Open a .ym or .ay file" ui-label  ui-last to w-title
   s" " ui-label  ui-last to w-author
   s" " ui-label  ui-last to w-comment
   ui-progress  to w-bar
   s" 00:00 / 00:00" ui-label  ui-last to w-time
   s" " ui-label  ui-last to w-info  0 w-info ui-visible! ;

build
20 ' next-feed ui-after
ui-run
bye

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

\ Plays a YM file straight to the sound card (SDL2 audio queue, mono 44100 Hz), no WAV.
\   lugforth -e "include examples/music/ym2149/ymf_play.fs" -e "ymf-play song.ym" -e bye
\ or, once loaded, at the prompt:  ymf-play song.ym      (any key stops, Space pauses)
\ `n ymf-loops !` repeats the loop n more times (-1: until a key is pressed).
\ Needs the SDL2 build of lugforth (the words of gfx: audio-open, audio-queue, audio-queued).
\ The two channels of the emulator are mixed to one: the pan is lost here, not in ymf-wav.
\ The effects of YM5/YM6 are not played (see ymf.fs).

include ymf.fs
also gfx
also forth definitions previous

create yp-buf 4096 allot            \ up to 2048 samples of 16 bits, more than a frame of 50 Hz needs (882)
variable yp-paused

: yp-mm ( n -- )   \ MM:SS
   60 /mod 2 .r ." :" 0 <# # # #> type ;
: yp-status ( -- )
   13 emit  ymf-done @ ay-rate @ / yp-mm  ." /" ymf-frames @ ymf-freq @ / yp-mm
   ."   (Space: pause, any other key: stop)   " ;

: yp-render ( n -- )   \ n samples into yp-buf, mono
   0 ?do  ay-step + 2/ yp-buf i 2* + w!  loop ;
: yp-wait ( -- )   \ until the queue has room (0.1 s ahead)
   begin audio-queued 4410 > while 10 ms repeat ;

: yp-key ( -- f )   \ true when the playing must stop
   key? 0= if 0 exit then
   key bl = if
      -1 yp-paused !
      begin key? 0= while 50 ms repeat key drop      \ waits for a key
      0 yp-paused !  0 exit
   then -1 ;

: yp-frame ( f -- )
   ymf-set-frame  ymf-samples dup ymf-done +!
   yp-wait  dup yp-render  yp-buf swap audio-queue ;

: ymf-run-play ( -- )
   ymf-loops @ ymf-left !  0 ymf-f !  0 ymf-done !  0 ymf-acc !
   begin
      yp-key 0= while
      ymf-f @ ymf-frames @ >= if
         ymf-left @ 0= if exit then
         ymf-left @ 0> if -1 ymf-left +! then      \ -1 loops forever
         ymf-loopf @ ymf-f !
      else
         ymf-f @ yp-frame  1 ymf-f +!
         ymf-f @ 25 mod 0= if yp-status then
      then
   repeat ;

: ymf-play ( "in.ym" -- )
   parse-name dup 0= if 2drop ymf-usage exit then
   dup y-in-n !  y-in swap move
   y-in y-in-n @ ymf-load  ymf-print
   audio-open audio-open? 0= if ." no sound device" cr exit then
   ymf-clock @ ay-clock !  0 ay-model !  ay-reset
   ymf-run-play
   begin audio-queued while 20 ms repeat       \ lets the last of the sound out
   cr ." done" cr ;

\ loaded on its own (no -e after it), it says what to type
ymf-usage
.( At this prompt you can type:  ymf-play song.ym ) cr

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

\ The sound words of the SDL2 build that the music players use (audio-open, audio-queue,
\ audio-queued, silence), for gforth: the samples go through a pipe to a player of raw sound
\ (aplay by default: signed 16 bit, mono, 44100 Hz). The queue is the pipe and the buffer of the
\ player; `audio-queued` is worked out from the clock (what was sent minus what 44100 Hz has
\ played), so a program that feeds 0.1 s ahead every 20 ms, as the players do, keeps the pace.
\ `silence` ends the player (the next audio-queue starts it again). Another player:
\   s" paplay --raw --format=s16le --rate=44100 --channels=1" audio-cmd!

create ap-cmd 256 allot   variable ap-cmd#
: audio-cmd! ( a n -- )   255 min dup ap-cmd# !  ap-cmd swap move ;
s" aplay -q -t raw -f S16_LE -r 44100 -c 1" audio-cmd!

0 value ap-fid   0 value ap-t0   0 value ap-sent
: ap-us ( -- us )   utime drop ;
: audio-open ( -- )   ;
: ap-start ( -- )
   ap-cmd ap-cmd# @ w/o open-pipe throw to ap-fid   ap-us to ap-t0   0 to ap-sent ;
: silence ( -- )   ap-fid if ap-fid close-pipe 2drop 0 to ap-fid then ;
: audio-queued ( -- n )   \ samples sent and not yet played
   ap-fid 0= if 0 exit then
   ap-sent  ap-us ap-t0 - 44100 1000000 */ -  0 max ;
: audio-queue ( a n -- )   \ n samples of 16 bits
   ap-fid 0= if ap-start then
   dup >r  2* ap-fid write-file throw  r> +to ap-sent ;

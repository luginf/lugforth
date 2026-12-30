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

\ A Raspberry Pi Pico as a USB MIDI synthesizer: six voices of the YM2612, the sound on
\ GP18 (left) and GP19 (right), the audio jack of the Cytron Maker Pi Pico. Paste it in the
\ console of the Pico. On the computer (Linux): aconnect -l, then aplaymidi -p Pico file.mid,
\ or aconnect <keyboard> Pico. A key in the console stops.

pico-ym
18 19 24000 ym-start

create bell        \ the patch of ym2612_wav.fs
   0 c, 1 c, 30 c, 0 c, 31 c, 0 c, 10 c, 4 c, 8 c, 6 c, 0 c,
   3 c, 1 c,  0 c, 0 c, 31 c, 0 c,  8 c, 4 c, 6 c, 6 c, 0 c,
   0 c, 7 c, 28 c, 0 c, 31 c, 0 c, 14 c, 6 c, 8 c, 7 c, 0 c,
   0 c, 1 c,  0 c, 0 c, 31 c, 0 c,  6 c, 3 c, 7 c, 6 c, 0 c,
   4 c, 3 c, 0 c, 0 c,

: bells ( -- )   6 0 do  bell i ym-patch  loop ;
bells
ym-midi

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

\ Plays a few notes with the YM2612 emulator into a WAV file you can listen to:
\   lugforth examples/music/ym2612/ym2612_wav.fs            writes ym2612_demo.wav here
\ The sounds are patches of 48 bytes (see ym-patch in ym2612.fs); change them, or the notes
\ of `tune`, and run it again. Standard Forth: also under lugforth-mini and gforth.

include ym2612.fs
include wav.fs

\ dt mul tl rs ar am d1r d2r sl rr ssg, four times (operators 1 2 3 4), then algorithm feedback ams fms
create bass
   0 c, 1 c, 24 c, 0 c, 31 c, 0 c, 12 c, 6 c, 4 c, 8 c, 0 c,
   0 c, 1 c, 20 c, 0 c, 31 c, 0 c, 14 c, 7 c, 5 c, 8 c, 0 c,
   0 c, 1 c, 18 c, 0 c, 31 c, 0 c, 10 c, 5 c, 4 c, 8 c, 0 c,
   0 c, 1 c,  0 c, 0 c, 31 c, 0 c,  6 c, 3 c, 3 c, 7 c, 0 c,
   0 c, 5 c, 0 c, 0 c,
create bell        \ algorithm 4: two pairs, the second modulator at a high ratio
   0 c, 1 c, 30 c, 0 c, 31 c, 0 c, 10 c, 4 c, 8 c, 6 c, 0 c,
   3 c, 1 c,  0 c, 0 c, 31 c, 0 c,  8 c, 4 c, 6 c, 6 c, 0 c,
   0 c, 7 c, 28 c, 0 c, 31 c, 0 c, 14 c, 6 c, 8 c, 7 c, 0 c,
   0 c, 1 c,  0 c, 0 c, 31 c, 0 c,  6 c, 3 c, 7 c, 6 c, 0 c,
   4 c, 3 c, 0 c, 0 c,

variable total
: emit-frames ( n -- )   \ n frames of the chip, to the file
   0 ?do  ym-step wav-frame  loop ;
: seconds ( n/10 -- frames )   ym-rate 10 */ ;

: note ( ch midi tenths-on tenths-off -- )   \ a note: on for a while, then released
   >r >r  ym-note!  0 ym-on  r> seconds emit-frames  0 ym-off  r> seconds emit-frames ;
: tune ( -- )
   bass 0 ym-patch
   0 36 8 2 note   0 36 4 1 note   0 43 4 1 note   0 41 8 2 note
   bell 0 ym-patch
   0 72 15 15 note   0 67 15 25 note ;

: write-wav ( a n -- )
   ym-rate wav-open  ym-reset  tune  wav-close ;
: ym-demo ( -- )   s" ym2612_demo.wav" write-wav  ." wrote ym2612_demo.wav" cr ;
ym-demo
bye

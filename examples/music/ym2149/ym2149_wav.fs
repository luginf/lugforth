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

\ Plays a short tune with the YM2149 emulator into a WAV file you can listen to:
\   lugforth examples/music/ym2149/ym2149_wav.fs            writes ym2149_demo.wav here
\ Three voices: an arpeggio on channel A, a bass on B, drums on C (the noise, shaped by the
\ envelope of the chip: shape 9, one decay). Change `chords` or the sounds and run it again.
\ Standard Forth: also under lugforth-mini and gforth.

include ym2149.fs
include ../ym2612/wav.fs

: ms>frames ( ms -- n )   ay-rate @ 1000 */ ;
: emit-ms ( ms -- )   ms>frames 0 ?do  ay-step wav-frame  loop ;

\ a chord: the bass, then the three notes of the arpeggio (midi numbers)
create chords
   45 , 57 , 60 , 64 ,     \ A minor
   41 , 53 , 57 , 60 ,     \ F
   48 , 60 , 64 , 67 ,     \ C
   43 , 55 , 59 , 62 ,     \ G
: chord@ ( chord i -- midi )   swap 4 * + cells chords + @ ;

: arp-note ( chord step -- midi )   3 mod 1+  chord@ ;
: slice ( vol -- )   0 swap ay-vol!  30 emit-ms ;                \ a quarter of a step of 120 ms
: lead ( chord step -- )                                         \ a note that fades out
   arp-note 0 swap ay-note!  13 slice  11 slice  8 slice  5 slice ;
: drum ( step -- )                                               \ a low hit on even steps, a hat on odd ones
   1 and if  4 6 ay!  300 9 ay-envelope!  else  22 6 ay!  2500 9 ay-envelope!  then ;

: play-chord ( chord -- )
   1 over 0 chord@ ay-note!  1 11 ay-vol!
   8 0 do
      i drum
      dup i lead
      0 0 ay-vol!                                                \ (the lead is re-struck below)
   loop drop ;

: tune ( -- )
   ay-reset  $1c ay-mixer!  2 16 ay-vol!
   2 0 do  4 0 do  i play-chord  loop  loop ;

: write-wav ( a n -- )   ay-rate @ wav-open  tune  wav-close ;
: ay-demo ( -- )   s" ym2149_demo.wav" write-wav  ." wrote ym2149_demo.wav" cr ;
ay-demo
bye

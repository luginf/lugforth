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

( A 2 operator FM synthesizer on bare metal: Raspberry Pi, UEFI PC )
\
\ The same words as engine_posix.fs and engine_web.fs; the voices are computed in C
\ by the mixer (ports/baremetal/mixer.h). Include it (gfx_fm.fs does), then type
\ sdl2-fm. There is no MIDI input there: midi-feed still plays the bytes given to it.
\ NOTE: the block below is a string, so it must not contain a vertical bar.

[undefined] fm-midi-parser [if] include midi_parser.fs [then]

also internals
: sdl2-fm
  s" gfx" evaluate
  r|
gfx definitions also rpi

200 value fm-ratio     ( modulator frequency / carrier frequency, times 100 )
30 value fm-index      ( modulation index, times 10: 30 is 3.0 radians )
5 value fm-attack      ( milliseconds )
400 value fm-decay     ( milliseconds to settle at the sustain level )
30 value fm-sustain    ( percent of the peak level )
250 value fm-release   ( milliseconds )
300 value fm-mdecay    ( milliseconds for the modulation to fall to fm-msus )
20 value fm-msus       ( percent of the index kept while the note is held )
70 value fm-volume     ( percent )

create fm-patch 8 cells allot
: fm-on ( note vel -- )
  fm-ratio fm-patch !              fm-index fm-patch 1 cells + !
  fm-attack fm-patch 2 cells + !   fm-decay fm-patch 3 cells + !
  fm-sustain fm-patch 4 cells + !  fm-mdecay fm-patch 5 cells + !
  fm-msus fm-patch 6 cells + !     fm-volume fm-patch 7 cells + !
  fm-patch snd-fm-on ;
: fm-off ( note -- ) fm-release snd-fm-off ;
: fm-all-off ( -- ) 100 snd-fm-all-off ;
: fm-reset ( -- ) snd-fm-reset ;
: fm-bend ( -8192..8191 -- ) snd-fm-bend ;
: fm-active ( -- n ) snd-fm-active ;

( ---- No MIDI port here ---- )
: midi-open ( -- f ) 0 ;
: midi-close ( -- ) ;
: midi-in? ( -- f ) 0 ;
: midi-connect-all ( -- n ) 0 ;
: midi-client ( -- n ) -1 ;
: midi-raw ( a n -- f ) 2drop 0 ;
: midi-poll ( -- ) ;

previous
| ['] evaluate with-layers
  fm-midi-parser ['] evaluate with-layers ;
previous

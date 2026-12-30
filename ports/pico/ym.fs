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

( The YM2612 and the SN76489 of the Sega Mega Drive on the Pico )
\ The words of examples/music/ym2612/ym2612.fs and sn76489.fs, with the same names and the
\ same stack effects, but the chip is the C of ports/pico/ym.h (about 40 times faster than the
\ Forth emulator, which is far too slow for a Pico): a program written for the emulator on
\ the PC (ym! ym-patch ym-note! ym-on...) runs here unchanged, and plays in real time.
\
\   pico-ym                  once: loads the words below (they are not in the image until then)
\   18 19 24000 ym-start     the sound: stereo PWM on GP18 (left) and GP19 (right: the audio jack of
\                            the Cytron Maker Pi Pico), 24000 samples a second (a Pico at 125 MHz;
\                            the interrupt takes 65 to 85 % of the CPU with six channels)
\   ym-stop                  silence, the interrupt is off
\   ym-load ( -- n )         the share of the CPU taken by the interrupt since the last call, in 1/10 %
\   ( value reg ) ym! ( value reg ) ym2!      a register of the first / second part of the YM2612
\   ( addr channel ) ym-patch      48 bytes, see examples/music/ym2612/ym2612.fs
\   ( channel midi-note ) ym-note!   ( channel fnum block ) ym-freq!   ( channel ) ym-on  ym-off
\   ( byte ) psg-write       the SN76489 (a VGM file sends 0x50 bytes there)
\   ym-reset   ( clock ) psg-reset   the chips at rest
\   ( addr n ) ym-render     n frames, left then right, 16 bits little endian, at the rate of the chip
\                            (53267 a second, or the rate of ym-start)
\
\ USB MIDI (the Pico is a MIDI device of the computer it is plugged into):
\   midi-read ( -- status d1 d2 -1 | 0 )   the next channel message
\   ym-midi                                plays the notes on the six channels until a key is typed
\ After 0 ym-hz ! ym-reset the samples are the very ones of ym2612.fs (tested against it).

variable ym-loaded
: pico-ym ( -- )
  ym-loaded @ if exit then  -1 ym-loaded !
  current @  forth definitions
  r~
also pico
variable ym-clock   7670453 ym-clock !
variable ym-hz      0 ym-hz !           \ output rate: 0 = the native rate of the chip, else the one of ym-start
create ym-pins   -1 , -1 ,
: ym-rate ( -- hz )   ym-clock @ 144 / ;
: ym-reset ( -- )   ym-clock @ ym-hz @ 3579545 ym_init ;
: psg-reset ( clock -- )   ym_psg_init ;
: ym-start ( pin-l pin-r hz -- )
   >r  ym-pins cell+ !  ym-pins !
   1000000 r> /  dup 1000000 swap / ym-hz !      ( us )
   ym-reset  ym-pins @ ym-pins cell+ @ rot ym_start ;
: ym-stop ( -- )   ym_stop   0 ym-hz ! ;
: ym-load ( -- n )   ym_load ;
: ym-reg! ( val reg part -- )   ym_reg ;
: ym!  ( val reg -- )   0 ym_reg ;
: ym2! ( val reg -- )   1 ym_reg ;
: ym-patch ( addr ch -- )   ym_patch ;
: ym-note! ( ch note -- )   ym_note ;
: ym-freq! ( ch fnum block -- )   ym_freq ;
: ym-on ( ch -- )   ym_on ;
: ym-off ( ch -- )   ym_off ;
: psg-write ( byte -- )   ym_psg ;
: ym-render ( addr n -- )   ym_render ;
\ USB MIDI: the computer sends the notes, six voices play them (load a patch in the six channels first)
: midi-read ( -- status d1 d2 -1 | 0 )
   midi_packet_read dup 0= if exit then
   dup 255 and  over 8 rshift 255 and  rot 16 rshift 255 and  -1 ;
create ym-voice  0 , 0 , 0 , 0 , 0 , 0 ,   \ the note + 1 a channel plays, 0 when free
create ym-stamp  0 , 0 , 0 , 0 , 0 , 0 ,   \ when it last changed
variable ym-count
: ym-touch ( ch -- )   1 ym-count +!  ym-count @ swap cells ym-stamp + ! ;
: ym-rank ( ch -- n )   dup cells ym-voice + @ 0<> 1073741824 and  swap cells ym-stamp + @ + ;
: ym-pick ( -- ch )   0  6 1 do  i ym-rank over ym-rank < if drop i then  loop ;   \ free the longest, else the oldest
: ym-release ( note -- )
   6 0 do  dup 1+ i cells ym-voice + @ = if  i ym-off  0 i cells ym-voice + !  i ym-touch  then  loop drop ;
: ym-press ( note -- )
   dup ym-release  ym-pick  dup ym-off  2dup swap ym-note!  dup ym-on  dup ym-touch
   swap 1+ swap cells ym-voice + ! ;
: ym-all-off ( -- )   6 0 do  i ym-off  0 i cells ym-voice + !  loop ;
: ym-midi-event ( status d1 d2 -- )   \ note on and off, all notes off; channel 10 (drums) is ignored
   rot  dup 15 and 9 = if drop 2drop exit then  240 and
   dup 144 = if  drop ?dup if drop ym-press else ym-release then  exit then
   dup 128 = if  drop drop ym-release  exit then
   176 = if  drop dup 120 = swap 123 = or if ym-all-off then  exit then
   2drop ;
: ym-midi ( -- )   \ plays what comes by USB until a key is typed
   begin key? while key drop repeat   \ the LF after the CR of the line typed
   begin midi-read while 2drop drop repeat
   begin  midi-read if ym-midi-event then  key? until
   key drop  ym-all-off ;
previous
~ evaluate
  current ! ;

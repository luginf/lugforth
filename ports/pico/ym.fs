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
previous
~ evaluate
  current ! ;

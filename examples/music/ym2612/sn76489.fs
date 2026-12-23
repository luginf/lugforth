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

\ The SN76489 (the sound chip of the Master System, and the PSG of the Mega Drive beside the
\ YM2612): three square waves and a noise, 4 bits of attenuation each. Written from the public
\ description of the chip, plain standard Forth, small. It is made to follow ym2612.fs: the clock
\ of the chip is given, and one call of psg-step makes one sample at the rate of the YM2612.
\   ( clock ) psg-reset     the chip at rest, its clock in Hz (3579545 on the Mega Drive)
\   ( byte ) psg-write      what the CPU writes to the chip
\   psg-step ( -- v )       one sample, signed, a channel peaks at 1300

decimal
\ the attenuation, 0 to 15 (2 dB each, 15 is silence): 2600 * 10^(-att / 10), and half of it is the peak
create psg-vol
  2600 , 2065 , 1640 , 1303 , 1035 , 822 , 653 , 519 , 412 , 327 , 260 , 207 , 164 , 130 , 104 , 0 ,

: psg-array ( n -- ) create cells allot  does> ( i -- a ) swap cells + ;
4 psg-array psg-tone   4 psg-array psg-att   4 psg-array psg-cnt   4 psg-array psg-out
variable psg-lfsr   variable psg-latch   variable psg-lt   variable psg-acc   variable psg-inc
variable psg-tmp

: psg-reset ( clock -- )
   4 0 do  1 i psg-tone !  15 i psg-att !  1 i psg-cnt !  1 i psg-out !  loop
   0 3 psg-tone !  $8000 psg-lfsr !  0 psg-latch !  0 psg-lt !  0 psg-acc !
   4096 ym-rate */ psg-inc ! ;            \ ticks of 16 clocks per sample, 16 bits of fraction

: psg-noise-set ( v -- )   7 and 3 psg-tone !  $8000 psg-lfsr ! ;
: psg-data ( v -- )                                \ the four low bits of a latch byte
   psg-lt @ if  15 and psg-latch @ psg-att !  exit  then
   psg-latch @ 3 = if  psg-noise-set exit  then
   15 and  psg-latch @ psg-tone @ $3f0 and or  psg-latch @ psg-tone ! ;
: psg-write ( v -- )
   dup $80 and if
      dup 5 rshift 3 and psg-latch !   dup 4 rshift 1 and psg-lt !
      psg-data
   else
      psg-lt @ if  15 and psg-latch @ psg-att !  exit  then
      psg-latch @ 3 = if  psg-noise-set exit  then
      $3f and 4 lshift  psg-latch @ psg-tone @ 15 and or  psg-latch @ psg-tone !
   then ;

: psg-shift ( -- )                                 \ the shift register of the noise
   3 psg-tone @ 4 and if
      psg-lfsr @ dup 1 and swap 3 rshift 1 and xor        \ white noise: bits 0 and 3
   else  psg-lfsr @ 1 and  then
   15 lshift  psg-lfsr @ 1 rshift or  psg-lfsr ! ;
: psg-noise-period ( -- n )
   3 psg-tone @ 3 and dup 3 = if drop 2 psg-tone @ ?dup 0= if 1 then else 16 swap lshift then ;
: psg-tick ( -- )                                  \ one tick: 16 clocks of the chip
   3 0 do
      i psg-cnt @ 1-  dup 0> 0= if
         drop  i psg-tone @ ?dup 0= if 1 then
         i psg-out @ 1 xor i psg-out !
      then  i psg-cnt !
   loop
   3 psg-cnt @ 1-  dup 0> 0= if
      drop  psg-noise-period
      3 psg-out @ 1 xor dup 3 psg-out !  if psg-shift then
   then  3 psg-cnt ! ;
: psg-level ( -- v )                               \ the four channels, square waves around zero
   0
   3 0 do  i psg-att @ cells psg-vol + @  2/  i psg-out @ if else negate then +  loop
   3 psg-att @ cells psg-vol + @  2/  psg-lfsr @ 1 and if else negate then + ;
: psg-step ( -- v )
   psg-acc @ psg-inc @ +  dup 16 rshift  swap $ffff and psg-acc !     ( n )
   dup 0= if drop psg-level exit then
   0 psg-tmp !
   dup 0 do  psg-tick  psg-level psg-tmp +!  loop
   psg-tmp @ swap / ;

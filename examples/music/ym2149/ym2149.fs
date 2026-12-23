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

\ An emulator of the Yamaha YM2149 (SSG), the sound chip of the Atari ST, and of the General
\ Instrument AY-3-8910 it is compatible with (ZX Spectrum 128, MSX, Amstrad CPC): three square
\ waves, a noise, a mixer, and an envelope generator shared by the three channels. Written from the
\ public descriptions of the chip (register map, the structure of the counters, the shapes of the
\ envelope), not from the code of another emulator. It is close to the chip, it is not claimed to
\ be bit for bit: nothing was compared with a real chip. Standard Forth only: it runs under
\ lugforth, lugforth-mini and gforth. Every word begins with ay-.
\
\   ay-reset                              the chip at rest (clock 2000000 Hz, the Atari ST)
\   ( value reg ) ay!                     write a register (0 to 15; 14 and 15, the ports, do nothing)
\   ay-step ( -- left right )             one sample, signed 16 bits, at the rate ay-rate (44100)
\   ay-render ( addr n -- )               n frames, left then right, 16 bits little endian
\   ( ch midi ) ay-note!   ( ch vol ) ay-vol!   ( v ) ay-mixer!     the usual registers, ch 0 to 2
\   ay-clock ( -- a )  ay-rate ( -- a )   variables: the clock of the chip, the rate of the samples
\   ay-model ( -- a )     0: YM2149 (envelope of 32 steps, the default), 1: AY-3-8910 (16 steps)
\ The mix is the sum of the three channels, A mostly left, C mostly right (ay-pan sets the
\ percentage of each one sent to the left). A high-pass filter takes the constant level away,
\ as the amplifier of a real machine does.

decimal

( ---- The levels: 32 steps of 1.5 dB ---- )
\ ay-lvl[i] = round(8191 * 2^((i-31)/4)),  i = 1..31, and 0 for i = 0 (a channel peaks at 8191).
\ A fixed volume v of 4 bits uses the step 2v+1 (3 dB apart); the envelope of the YM2149 walks the
\ 32 steps, the one of the AY-3-8910 only the odd ones.
create ay-lvl
  0 , 45 , 54 , 64 , 76 , 90 , 108 , 128 , 152 , 181 , 215 , 256 , 304 , 362 , 430 , 512 ,
  609 , 724 , 861 , 1024 , 1218 , 1448 , 1722 , 2048 , 2435 , 2896 , 3444 , 4096 , 4870 , 5792 , 6888 , 8191 ,
create ay-reg 16 allot
create ay-masks   255 c, 15 c, 255 c, 15 c, 255 c, 15 c, 31 c, 255 c, 31 c, 31 c, 31 c, 255 c, 255 c, 15 c, 255 c, 255 c,
variable ay-clock   2000000 ay-clock !
variable ay-rate    44100 ay-rate !
variable ay-model   0 ay-model !

: ay-array ( n -- )   create cells allot  does> ( i -- a ) swap cells + ;
3 ay-array ay-tc   3 ay-array ay-to   3 ay-array ay-pan       \ the counters and outputs of the tones
variable ay-nc   variable ay-lfsr   variable ay-no            \ the noise
variable ay-ec   variable ay-epos   variable ay-edir   variable ay-ehold   variable ay-eval
variable ay-acc   variable ay-sl   variable ay-sr   variable ay-ll   variable ay-lr   variable ay-a
variable ay-xl   variable ay-xr   variable ay-yl   variable ay-yr    \ the high-pass filter

: ay-r ( i -- v )   ay-reg + c@ ;
: ay-tp ( ch -- p )   dup 2* ay-r  swap 2* 1+ ay-r 15 and 8 lshift or  ?dup 0= if 1 then ;
: ay-np ( -- n )   6 ay-r ?dup 0= if 1 then ;
: ay-ep ( -- n )   11 ay-r 12 ay-r 8 lshift or  ?dup 0= if 1 then ;

( ---- The envelope: bits of the shape are Continue, Attack, Alternate, Hold ---- )
: ay-evalue! ( -- )   ay-edir @ if ay-epos @ else 31 ay-epos @ - then ay-eval ! ;
: ay-env-restart ( -- )
   0 ay-ec !  0 ay-epos !  13 ay-r 4 and 0<> ay-edir !  0 ay-ehold !  ay-evalue! ;
: ay-env-step ( -- )
   ay-ehold @ if exit then
   1 ay-epos +!
   ay-epos @ 32 < if ay-evalue! exit then
   13 ay-r 8 and 0= if  -1 ay-ehold !  0 ay-eval !  exit then       \ one ramp, then silence
   13 ay-r 1 and if                                                  \ hold: at the end of the ramp, or the opposite
      -1 ay-ehold !
      ay-edir @ if 31 else 0 then
      13 ay-r 2 and if 31 swap - then  ay-eval !
   else
      13 ay-r 2 and if ay-edir @ 0= ay-edir ! then                  \ alternate: the ramp turns round
      0 ay-epos !  ay-evalue!
   then ;

: ay! ( value reg -- )
   15 and >r   r@ ay-masks + c@ and   r@ ay-reg + c!
   r> 13 = if ay-env-restart then ;

: ay-reset ( -- )
   ay-reg 16 0 fill   255 7 ay-reg + c!
   3 0 do 0 i ay-tc !  0 i ay-to !  loop
   80 0 ay-pan !  50 1 ay-pan !  20 2 ay-pan !
   0 ay-nc !  1 ay-lfsr !  0 ay-no !
   0 ay-acc !  0 ay-ll !  0 ay-lr !  0 ay-xl !  0 ay-xr !  0 ay-yl !  0 ay-yr !
   ay-env-restart ;

( ---- One tick of the chip: 8 clocks ---- )
: ay-shift ( -- )                                    \ the 17-bit shift register of the noise
   ay-lfsr @ dup 3 rshift xor 1 and 16 lshift  ay-lfsr @ 1 rshift or  ay-lfsr !
   ay-lfsr @ 1 and 0<> ay-no ! ;
: ay-tick ( -- )
   3 0 do
      i ay-tc @ 1+
      dup i ay-tp < 0= if  drop 0  i ay-to @ 0= i ay-to !  then
      i ay-tc !
   loop
   ay-nc @ 1+  dup ay-np 2* < 0= if drop 0 ay-shift then  ay-nc !
   ay-ec @ 1+  dup ay-ep < 0= if drop 0 ay-env-step then  ay-ec ! ;

: ay-idx16 ( s -- idx )   dup if 2* 1+ then ;
: ay-amp ( ch -- v )
   8 + ay-r  dup 16 and if
      drop ay-eval @  ay-model @ if 2/ ay-idx16 then
   else 15 and ay-idx16 then
   cells ay-lvl + @ ;
: ay-open? ( ch -- f )                               \ a bit of the mixer set means: that source is off
   >r 7 ay-r
   dup r@ rshift 1 and 0<>  r@ ay-to @ or
   swap r@ 3 + rshift 1 and 0<>  ay-no @ or  and
   r> drop ;
: ay-mix ( -- left right )
   0 0
   3 0 do
      i ay-open? if
         i ay-amp ay-a !
         swap ay-a @ i ay-pan @ 100 */ +
         swap ay-a @ 100 i ay-pan @ - 100 */ +
      then
   loop ;

: ay-clamp16 ( n -- n )   32767 min -32768 max ;
: ay-hp ( x xa ya -- y )                            \ y = x - xprev + 255/256 yprev
   { x xa ya }
   x xa @ -  ya @ 255 * 256 / +  dup ya !  x xa ! ;
: ay-step ( -- left right )
   ay-acc @ ay-clock @ +  ay-rate @ 8 * /mod  swap ay-acc !       ( n ticks )
   ?dup 0= if ay-ll @ ay-lr @ exit then
   0 ay-sl !  0 ay-sr !
   dup 0 do  ay-tick ay-mix ay-sr +!  ay-sl +!  loop
   ay-sl @ over /   ay-sr @ rot /                                  ( left right )
   swap ay-xl ay-yl ay-hp ay-clamp16 ay-ll !
   ay-xr ay-yr ay-hp ay-clamp16 ay-lr !
   ay-ll @ ay-lr @ ;

: ay-w16! ( v addr -- )   over $ff and over c!  swap 8 rshift $ff and swap 1+ c! ;
: ay-render ( addr n -- )
   0 ?do
      ay-step >r  over ay-w16!  r> over 2 + ay-w16!  4 +
   loop drop ;

( ---- The usual registers ---- )
create ay-base   8176 , 8662 , 9177 , 9723 , 10301 , 10913 , 11562 , 12250 , 12978 , 13750 , 14568 , 15434 ,
: ay-period ( midi -- p )                            \ the period of a note at the present clock, 12 bits
   dup 12 / swap 12 mod cells ay-base + @ swap lshift       ( frequency * 1000 )
   16 * dup 2/  ay-clock @ 1000 * +  swap /  1 max 4095 min ;
: ay-note! ( ch midi -- )
   ay-period swap 2*                                  ( period reg )
   2dup swap 255 and swap ay!   swap 8 rshift swap 1+ ay! ;
: ay-vol! ( ch v -- )   swap 8 + ay! ;                \ v 0 to 15, or 16 for the envelope
: ay-mixer! ( v -- )   7 ay! ;                        \ a bit set turns that source off: bits 0-2 tones, 3-5 noise
: ay-envelope! ( period shape -- )                    \ the period of the envelope and its shape, 0 to 15
   >r dup 255 and 11 ay!  8 rshift 12 ay!  r> 13 ay! ;

ay-reset

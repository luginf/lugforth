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

\ A MOS 6581 / 8580 SID in plain standard Forth: three voices (triangle, saw, pulse, noise; a combined
\ waveform is the AND of its parts, not the analog tables), sync, ring modulation, the ADSR with its
\ exponential decay, the state-variable filter (cutoff linear in frequency) and the master volume.
\ The chip is advanced by some CPU cycles at a time and read once per output sample.
\   sid-reset  ( -- )
\   sid-w ( b reg -- )        a write to register reg ($00-$1f)
\   sid-run ( n -- )          advance by n cycles of the CPU clock
\   sid-out ( -- s )          one sample, signed 16 bits (mono)
\ Per voice (v = 0 1 2, registers $00 $07 $0e): frequency (2 bytes), pulse width (12 bits), control
\ (gate $01 sync $02 ring $04 test $08 triangle $10 saw $20 pulse $40 noise $80), attack/decay, sustain/release.
\ $15 $16: filter cutoff (3 + 8 bits), $17: resonance and routing, $18: modes and volume.

variable sid-model   1 sid-model !       \ 1 6581 (the cutoff curve is quadratic here), 2 8580 (linear)
create fc-tab 2048 cells allot            \ the 6581 cutoff: 200 Hz * 60^(c/2047), in Hz * 1024
: fc-init ( -- )   204800  2048 0 do  dup fc-tab i cells + !  1050684 * 20 rshift  loop drop ;
fc-init
create sid-r 32 allot
create v-acc 3 cells allot       \ the 24-bit phase accumulators
create v-noi 3 cells allot       \ the 23-bit noise registers
create v-env 3 cells allot       \ the 8-bit envelope counters
create v-st 3 cells allot        \ 0 release, 1 attack, 2 decay then sustain
create v-rc 3 cells allot        \ the rate counters
create v-ec 3 cells allot        \ the exponential counters
create v-cy 3 cells allot        \ 1 when the accumulator carried out in this step
variable f-lp  variable f-bp

\ the periods of the envelope rate counter, in CPU cycles, for the 16 settings
create rate-tab 9 , 32 , 63 , 95 , 149 , 220 , 267 , 313 , 392 , 977 , 1954 , 3126 , 3907 , 11720 , 19532 , 31251 ,

: [v] ( a v -- a' )   cells + ;
: vr@ ( v r -- b )   swap 7 * + sid-r + c@ ;
: freq@ ( v -- n )   dup 0 vr@  swap 1 vr@ 8 lshift or ;
: pw@ ( v -- n )   dup 2 vr@  swap 3 vr@ $f and 8 lshift or ;
: ctl@ ( v -- b )   4 vr@ ;

: sid-reset ( -- )
   sid-r 32 0 fill
   3 0 do  0 v-acc i [v] !  $7ffff8 v-noi i [v] !  0 v-env i [v] !  0 v-st i [v] !
           0 v-rc i [v] !  0 v-ec i [v] !  0 v-cy i [v] !  loop
   0 f-lp !  0 f-bp ! ;

: rate-of ( v -- period )
   0 { v n }
   v-st v [v] @ 1 = if  v 5 vr@ 4 rshift to n
   else  v-st v [v] @ 2 = if  v 5 vr@ $f and to n  else  v 6 vr@ $f and to n  then  then
   rate-tab n cells + @ ;

: sid-w ( b reg -- )
   0 0 { b reg v old }
   reg 7 / to v
   sid-r reg + c@ to old
   b sid-r reg + c!
   reg 21 < if
      reg v 7 * - 4 = if                                       \ the control register of voice v
         b 1 and  old 1 and  <> if
            b 1 and if 1 v-st v [v] ! else 0 v-st v [v] ! then
         then
         b 8 and if  0 v-acc v [v] !  $7ffff8 v-noi v [v] !  then
      then
   then ;

\ the exponential period for the decay: slower and slower as the level goes down
: exp-period ( env -- n )
   dup $5d > if drop 1 exit then   dup $36 > if drop 2 exit then   dup $1a > if drop 4 exit then
   dup $0e > if drop 8 exit then   dup $06 > if drop 16 exit then   0> if 30 else 1 then ;

: env-step ( v -- )              \ one rate-counter overflow
   0 { v e }
   v-env v [v] @ to e
   v-st v [v] @ case
      1 of  e 1+ to e   e 255 >= if  255 to e  2 v-st v [v] !  then  endof
      2 of  1 v-ec v [v] +!
            v-ec v [v] @  e exp-period >= if
               0 v-ec v [v] !
               v 6 vr@ 4 rshift 17 *  e < if  e 1- to e  then
            then  endof
      0 of  1 v-ec v [v] +!
            v-ec v [v] @  e exp-period >= if
               0 v-ec v [v] !
               e 0> if  e 1- to e  then
            then  endof
   endcase
   e v-env v [v] ! ;

: env-run ( n v -- )
   0 0 { n v rc p }
   v-rc v [v] @ n + to rc
   v rate-of to p
   begin  rc p >=  while  rc p - to rc  v env-step  v rate-of to p  repeat
   rc v-rc v [v] ! ;

: noise-clk ( v -- )
   v-noi swap [v] dup @ ( a sr )
   dup 22 rshift  over 17 rshift xor 1 and  swap 1 lshift $7fffff and or swap ! ;

: sid-run ( n -- )
   0 0 0 { n v acc nacc }
   3 0 do
      i to v
      v-acc v [v] @ to acc
      v ctl@ 8 and if  0 to nacc  0 v-cy v [v] !  else
         acc  v freq@ n * +  to nacc
         nacc $1000000 >= 1 and  v-cy v [v] !
         nacc $80000 + 20 rshift  acc $80000 + 20 rshift -
            dup 3 > if drop 3 then  0 ?do  v noise-clk  loop
      then
      nacc $ffffff and v-acc v [v] !
   loop
   3 0 do
      i ctl@ 2 and if  i 2 + 3 mod v-cy swap [v] @ if  0 v-acc i [v] !  then  then
      n i env-run
   loop ;

: tri-wave ( v -- w )
   0 0 { v acc msb }
   v-acc v [v] @ to acc
   acc $800000 and  v ctl@ 4 and if  v 2 + 3 mod v-acc swap [v] @ $800000 and xor  then  to msb
   msb if  acc invert  else  acc  then  11 rshift $fff and ;

: noise-wave ( v -- w )
   v-noi swap [v] @ >r
   r@ $400000 and 11 rshift   r@ $100000 and 10 rshift or   r@ $010000 and 7 rshift or
   r@ $002000 and 5 rshift or   r@ $000800 and 4 rshift or   r@ $000080 and 1 rshift or
   r@ $000010 and 2* or   r@ $000004 and 2 lshift or  r> drop  4 lshift ;

: wave ( v -- w )                \ the 12-bit waveform, $fff for none selected (then the voice is silent)
   0 0 { v c w }
   v ctl@ to c
   c $f0 and 0= if $800 exit then
   $fff to w
   c $10 and if  v tri-wave w and to w  then
   c $20 and if  v-acc v [v] @ 4096 / w and to w  then
   c $40 and if  v-acc v [v] @ 4096 /  v pw@ >=  c 8 and 0<> or  if w else 0 then  to w  then
   c $80 and if  v noise-wave w and to w  then
   w ;

: voice-out ( v -- n )           \ -2^19 to 2^19
   dup wave $800 -  swap v-env swap [v] @ * ;

create v-sum 3 cells allot   variable s-cnt   variable sid-os   4 sid-os !
: sid-tap ( -- )                  \ the voices at this instant, added to the mean of the sample
   3 0 do  i voice-out  v-sum i [v] +!  loop  1 s-cnt +! ;
: sid-step ( n -- )               \ n CPU cycles for one sample, looked at sid-os times (the mean keeps the aliasing down)
   sid-os @ { n os }
   os 0 ?do
      i 1+ n * os /  i n * os /  -  sid-run  sid-tap
   loop ;
: sid-out ( -- s )
   0 0 0 0 0 0 0 { fin dir mode q f x route }
   sid-r $17 + c@ to route
   3 0 do
      v-sum i [v] @  s-cnt @ 1 max /  to x  0 v-sum i [v] !
      route 1 i lshift and if  fin x + to fin
      else  i 2 = sid-r $18 + c@ $80 and 0<> and 0= if  dir x + to dir  then  then
   loop
   sid-r $18 + c@ to mode
   mode $70 and if
      sid-r $15 + c@ 7 and  sid-r $16 + c@ 3 lshift or  to f
      sid-model @ 2 = if  f 6 * 30 max  else  fc-tab f cells + @ 10 rshift  then   \ the cutoff in Hz
      3 * 10 / 2300 min to f                                                       \ half a step, twice
      4096000  707 route 4 rshift 1000 * 15 / +  /  to q                         \ 1 / Q, as in reSID
      2 0 do
         fin  f-lp @ -  q f-bp @ * 4096 / -  to x                  \ the high-pass part
         f-bp @  f x * 4096 / + f-bp !
         f-lp @  f f-bp @ * 4096 / + f-lp !
      loop
      mode $10 and if  dir f-lp @ + to dir  then
      mode $20 and if  dir f-bp @ + to dir  then
      mode $40 and if  dir x + to dir  then
   else  dir fin + to dir  then
   0 s-cnt !
   dir  mode $f and *  1700 /
   $7fff min -32768 max ;

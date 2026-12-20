\ Copyright 2026 Luginfo10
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

\ A random drone with glitches, made by the YM2612 emulator: the engine, with no window (the
\ window is ui_glitch.fs). Plain standard Forth, so it also runs under gforth to make a WAV:
\   lugforth -e "include examples/music/ym2612/glitch.fs" -e "gl-new 20 gl-wav out.wav" -e bye
\ gl-new makes a random sound on the voices (the channels 1 to 5; the 6th is the DAC, for the
\ bursts of noise), the parameters below (0 to 100) are changed at any time, and gl-render fills
\ a buffer of 16 bit samples, mono, 44100 Hz, with the sound of the next moments.
\
\   gl-density   how often something happens: from nothing (a pure drone) to thirty times a second
\   gl-chaos     how far a glitch goes: a semitone, or the whole range; wilder registers
\   gl-pitch     the root note of the drone (36 to 72)
\   gl-bright    the depth of the modulation: soft, or metallic
\   gl-drift     the slow wandering of the pitch of every voice
\   gl-volume    the level out
\   gl-voices    1 to 5 voices

include ym2612.fs
include wav.fs

decimal

( ---- A random generator of its own, so that a sound can be made again ---- )
variable gl-seed   123456789 gl-seed !
: gl-rand ( -- u )   gl-seed @  dup 13 lshift xor $ffffffff and  dup 17 rshift xor  dup 5 lshift xor $ffffffff and
   dup gl-seed ! ;
: gl-rnd ( n -- r )   gl-rand 8 rshift swap mod ;                 \ 0 to n-1
: gl-between ( lo hi -- r )   over - 1+ gl-rnd + ;                \ lo to hi
: gl-chance ( percent -- f )   100 gl-rnd > ;

( ---- The parameters ---- )
variable gl-density   variable gl-chaos   variable gl-pitch   variable gl-bright
variable gl-drift     variable gl-volume  variable gl-voices
50 gl-density !   30 gl-chaos !   30 gl-pitch !   50 gl-bright !   30 gl-drift !   60 gl-volume !   4 gl-voices !

variable gl-acc   variable gl-prev   variable gl-cur   variable gl-step   variable gl-block   variable gl-dac-left

( ---- A voice: a random sound on one channel ---- )
create gl-carriers   8 , 8 , 8 , 8 , 10 , 14 , 14 , 15 ,          \ by algorithm: bits 0 to 3 are the operators 1 to 4
create gl-muls   0 , 1 , 1 , 1 , 2 , 2 , 3 , 4 , 5 , 6 , 7 , 8 , 12 , 15 ,
create gl-intervals   0 , 0 , 7 , 12 , 12 , -12 , 5 , 3 , 10 , -5 , 0 , 7 ,
variable gl-ch   variable gl-ch2   variable gl-alg   variable gl-note   variable gl-lim
6 ym-array gl-fn    6 ym-array gl-blk    6 ym-array gl-wob
: gl-carrier? ( alg k -- f )   swap cells gl-carriers + @  swap rshift 1 and 0<> ;
: gl-mul ( -- n )   14 gl-rnd cells gl-muls + @ ;
: gl-op ( val base k -- )   gl-ch @ ym-opw ;
: gl-chreg ( val base -- )   gl-ch @ ym-chw ;
: gl-tl-mod ( -- tl )   100 gl-bright @ - 11 * 10 /  20 gl-rnd +  127 min ;
: gl-fb ( -- n )   gl-bright @ 8 * 100 /  1+ gl-rnd ;
: gl-operator ( k -- )
   >r
   8 gl-rnd 4 lshift  gl-mul or                                    $30 r@ gl-op
   gl-alg @ r@ gl-carrier? if 12 gl-rnd else gl-tl-mod then        $40 r@ gl-op
   50 gl-chance if 31 else 8 gl-rnd 16 + then                      $50 r@ gl-op
   6 gl-rnd                                                        $60 r@ gl-op
   4 gl-rnd 3 = if 1 else 0 then                                   $70 r@ gl-op
   3 gl-rnd 4 lshift  4 gl-rnd 4 + or                              $80 r@ gl-op
   10 gl-chance 0= if 0 else 8 gl-rnd 8 + then                     $90 r@ gl-op
   r> drop ;
: gl-pan ( -- v )   10 gl-chance if $80 else 10 gl-chance if $40 else $c0 then then ;
: gl-set-note ( ch note -- )   \ the root of a voice, kept: the drift moves around it
   swap gl-ch2 !  ym-milli ym-fnum-block
   gl-ch2 @ gl-blk !  gl-ch2 @ gl-fn !  0 gl-ch2 @ gl-wob ! ;
: gl-apply-pitch ( ch -- )   \ the root plus the wandering
   dup gl-fn @ over gl-wob @ + 1 max 2047 min  over gl-blk @  ym-freq! ;
: gl-voice ( ch -- )
   gl-ch !
   gl-ch @ ym-off
   8 gl-rnd gl-alg !
   4 0 do i gl-operator loop
   gl-fb 3 lshift gl-alg @ or  $b0 gl-chreg
   gl-pan  4 gl-rnd 3 = if 2 gl-rnd 4 lshift  4 gl-rnd or or then  $b4 gl-chreg
   gl-pitch @ 36 * 100 / 36 +   12 gl-rnd cells gl-intervals + @ +  gl-note !
   gl-ch @ gl-note @ gl-set-note   gl-ch @ gl-apply-pitch
   gl-ch @ ym-on ;
: gl-new ( -- )   \ a new drone: every voice made again
   0 gl-acc !  0 gl-prev !  0 gl-cur !  0 gl-block !  0 gl-dac-left !
   ym-reset  $0b $22 ym!
   6 0 do  i gl-voices @ < if i gl-voice else i ym-off then  loop ;

( ---- The glitches: one thing changes ---- )
: gl-voice-pick ( -- ch )   gl-voices @ gl-rnd ;
: gl-span ( -- n )   gl-chaos @ 12 * 100 / 2 +  ;                  \ 2 to 14 semitones
: gl-event-jump ( -- )   \ a voice goes elsewhere
   gl-voice-pick >r
   r@  gl-pitch @ 36 * 100 / 36 +  gl-span 2* 1+ gl-rnd gl-span - +
       12 gl-rnd cells gl-intervals + @ 2/ +  gl-set-note
   r> gl-apply-pitch ;
: gl-event-tl ( -- )   \ the modulation of a voice moves
   gl-voice-pick gl-ch !  gl-tl-mod  $40 4 gl-rnd gl-op ;
: gl-event-alg ( -- )   gl-voice-pick gl-ch !  8 gl-rnd gl-alg !  gl-fb 3 lshift gl-alg @ or  $b0 gl-chreg ;
: gl-event-fb ( -- )   gl-voice-pick gl-ch !  8 gl-rnd 3 lshift  gl-ch @ ym-alg @ or  $b0 gl-chreg ;
: gl-event-stutter ( -- )   \ the key goes off and on
   gl-voice-pick dup ym-off ym-on ;
: gl-event-regs ( -- )   \ garbage in the registers of an operator
   gl-chaos @ 12 / 1+ 0 do
      gl-voice-pick gl-ch !
      gl-mul  8 gl-rnd 4 lshift or  $30 4 gl-rnd gl-op
      32 gl-rnd  $50 4 gl-rnd gl-op
   loop ;
: gl-event-pan ( -- )   gl-voice-pick gl-ch !  gl-pan  $b4 gl-chreg ;
: gl-event-lfo ( -- )   8 gl-rnd 8 or $22 ym!  gl-voice-pick gl-ch !  $c0 4 gl-rnd 4 lshift or  8 gl-rnd or  $b4 gl-chreg ;

: gl-event-dac ( -- )   gl-chaos @ 40 * 8 + gl-dac-left !  $80 $2b ym! ;
: gl-glitch ( -- )   \ one event, chosen at random
   10 gl-rnd case
      0 of gl-event-jump endof   1 of gl-event-tl endof     2 of gl-event-alg endof
      3 of gl-event-fb endof     4 of gl-event-stutter endof 5 of gl-event-regs endof
      6 of gl-event-pan endof    7 of gl-event-lfo endof     8 of gl-event-jump endof
      9 of gl-event-dac endof
   endcase ;

( ---- Time: the wandering of the pitch, the events, the samples ---- )
: gl-wander ( -- )
   gl-drift @ 4 * gl-lim !
   gl-voices @ 0 do
      i gl-wob @ 3 gl-rnd + 1-   gl-lim @ min  gl-lim @ negate max
      i gl-wob !  i gl-apply-pitch
   loop ;
: gl-events ( -- )   \ called every 256 samples
   10000 gl-rnd  gl-density @ 17 *  < if gl-glitch then
   1 gl-block +!  gl-block @ 4 mod 0= gl-drift @ 0<> and if gl-wander then ;

: gl-mono ( -- v )   ym-step + 2/ ;
: gl-dac ( -- )   gl-dac-left @ if
      gl-dac-left @ 1- dup gl-dac-left !
      256 gl-rnd $2a ym!  0= if 0 $2b ym! then
   then ;
: gl-sample ( -- v )
   begin gl-acc @ 65536 >= while
      -65536 gl-acc +!  gl-cur @ gl-prev !  gl-dac gl-mono gl-cur !
   repeat
   gl-cur @ gl-prev @ -  gl-acc @ 65536 */  gl-prev @ +
   gl-acc @ gl-step @ + gl-acc !   ;
: gl-gain ( v -- v' )   gl-volume @ 80 */  ym-clamp16 ;
: gl-render ( addr n -- )   \ n samples of 16 bits, mono, 44100 Hz
   gl-step @ 0= if  ym-rate 65536 44100 */ gl-step !  then
   0 ?do
      i 255 and 0= if gl-events then
      gl-sample gl-gain  over i 2* + ym-w16!
   loop drop ;

( ---- A file ---- )
create gl-buf 8192 allot
: gl-s16 ( addr -- n )   dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: gl-wav-chunk ( n -- )   \ n samples (4096 at most) to the file
   gl-buf over gl-render   0 ?do  gl-buf i 2* + gl-s16 dup wav-frame  loop ;
: gl-wav ( seconds a n -- )   \ the next seconds of the sound, in a WAV file
   44100 wav-open
   44100 *  begin dup 0> while  dup 4096 min dup gl-wav-chunk -  repeat drop
   wav-close ;

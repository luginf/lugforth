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

\ A random drone with glitches, made by the YM2612 emulator: the engine, with no window (the
\ window is ui_glitch.fs). Plain standard Forth, so it also runs under gforth to make a WAV:
\   lugforth -e "include examples/music/ym2612/glitch.fs" -e "gl-new 20 s\" out.wav\" gl-wav" -e bye
\ The five FM channels are shared by two kinds of voice, which are kept apart:
\   the DRONE voices (the first channels): low notes, carriers at the ratios 0.5 to 2, the key
\     down for good; they only move slowly (the drift of the pitch, the modulators breathing);
\   the GLITCH voices (the last channels): silent until an event fires them, a short high note
\     with a random patch, or garbage in their registers, or a burst of noise through the DAC
\     (the 6th channel).
\ Each kind has its number of voices and its own volume (the level of the carriers). The
\ parameters (0 to 100 unless said) are changed at any time; the numbers of voices take effect
\ at the next gl-new. gl-render fills a buffer of 16 bit samples, mono, 44100 Hz.
\
\   gl-drones     0 to 5 drone voices            gl-dvol     the level of the drone
\   gl-glitchers  0 to 5 glitch voices (drones first: 5 in all)  gl-gvol    the level of the glitches
\   gl-density    how often a glitch happens: from never to thirty times a second
\   gl-chaos      how far a glitch goes: a few semitones, or the whole range; wilder registers
\   gl-pitch      the root note of the drone (the bass, notes 28 to 52); the glitches sit above
\   gl-bright     the depth of the modulation: soft, or metallic
\   gl-drift      the slow wandering of the pitch and of the modulators of the drone
\   gl-volume     the level out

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
variable gl-drift     variable gl-volume  variable gl-drones  variable gl-glitchers
variable gl-dvol      variable gl-gvol
50 gl-density !   30 gl-chaos !   30 gl-pitch !   50 gl-bright !   30 gl-drift !   60 gl-volume !
3 gl-drones !   2 gl-glitchers !   70 gl-dvol !   60 gl-gvol !

create gl-tbuf 8 allot   create gl-nbuf 40 allot   variable gl-n#
variable gl-acc   variable gl-prev   variable gl-cur   variable gl-step   variable gl-block   variable gl-dac-left

( ---- The channels: the drones first, the glitches last, 5 in all ---- )
: gl-nd ( -- n )   gl-drones @ 0 max 5 min ;
: gl-ng ( -- n )   gl-glitchers @ 0 max  5 gl-nd - min ;
: gl-g0 ( -- ch )   5 gl-ng - ;                                   \ the first glitch channel
: gl-glitchy? ( ch -- f )   gl-g0 >= ;

( ---- A voice: a random sound on one channel ---- )
create gl-carriers   8 , 8 , 8 , 8 , 10 , 14 , 14 , 15 ,          \ by algorithm: bits 0 to 3 are the operators 1 to 4
create gl-muls   0 , 1 , 1 , 1 , 2 , 2 , 3 , 4 , 5 , 6 , 7 , 8 , 12 , 15 ,
create gl-low-muls   0 , 1 , 1 , 2 ,                              \ the carriers of a drone
create gl-drone-notes   0 , 0 , 7 , 12 , 5 , 0 , 7 , -5 ,         \ added to the root
create gl-glitch-notes   0 , 0 , 7 , 12 , 12 , 5 , 3 , 10 , -5 , 19 , 24 , 7 ,
variable gl-ch   variable gl-ch2   variable gl-alg   variable gl-note   variable gl-lim
6 ym-array gl-fn    6 ym-array gl-blk    6 ym-array gl-wob    6 ym-array gl-gate
6 ym-array gl-nt    24 ym-array gl-btl                                                \ the level asked of each operator
: gl-carrier? ( alg k -- f )   swap cells gl-carriers + @  swap rshift 1 and 0<> ;
: gl-op ( val base k -- )   gl-ch @ ym-opw ;
: gl-chreg ( val base -- )   gl-ch @ ym-chw ;
: gl-tl-mod ( -- tl )   100 gl-bright @ - 11 * 10 /  20 gl-rnd +  127 min ;
: gl-fb ( -- n )   gl-bright @ 8 * 100 /  1+ gl-rnd ;
: gl-mul ( k -- n )   \ a ratio: a drone keeps its carriers low
   gl-alg @ swap gl-carrier? gl-ch @ gl-glitchy? 0= and
   if 4 gl-rnd cells gl-low-muls + @ else 14 gl-rnd cells gl-muls + @ then ;
: gl-att ( -- att )   \ the attenuation of the carriers: the volume of the kind of voice
   gl-ch @ gl-glitchy? if gl-gvol @ else gl-dvol @ then
   dup 0= if drop 127 else 100 swap - 4 * 10 / then ;
: gl-tl! ( k -- )   \ the level of the operator k, from what was asked and the volume
   >r  gl-ch @ 4 * r@ + gl-btl @
   gl-alg @ r@ gl-carrier? if gl-att + 127 min then
   $40 r> gl-op ;
: gl-levels ( -- )   4 0 do i gl-tl! loop ;                       \ after a change of the volume
: gl-ask-tl ( k -- )   \ a new level at random, by the role of the operator
   dup gl-alg @ swap gl-carrier? if 12 gl-rnd else gl-tl-mod then
   swap gl-ch @ 4 * + gl-btl ! ;
: gl-operator ( k -- )
   >r
   8 gl-rnd 4 lshift  r@ gl-mul or                                 $30 r@ gl-op
   r@ gl-ask-tl  r@ gl-tl!
   50 gl-chance if 31 else 8 gl-rnd 16 + then                      $50 r@ gl-op
   6 gl-rnd                                                        $60 r@ gl-op
   4 gl-rnd 3 = if 1 else 0 then                                   $70 r@ gl-op
   3 gl-rnd 4 lshift  4 gl-rnd 4 + or                              $80 r@ gl-op
   10 gl-chance 0= if 0 else 8 gl-rnd 8 + then                     $90 r@ gl-op
   r> drop ;
: gl-pan ( -- v )   10 gl-chance if $80 else 10 gl-chance if $40 else $c0 then then ;
: gl-set-note ( ch note -- )   \ the root of a voice, kept: the drift moves around it
   swap gl-ch2 !  dup gl-ch2 @ gl-nt !  ym-milli ym-fnum-block
   gl-ch2 @ gl-blk !  gl-ch2 @ gl-fn !  0 gl-ch2 @ gl-wob ! ;
: gl-apply-pitch ( ch -- )   \ the root plus the wandering
   dup gl-fn @ over gl-wob @ + 1 max 2047 min  over gl-blk @  ym-freq! ;
: gl-note-name ( n -- a u )   \ a MIDI note as text: C2, F#3 (60 is C4)
   dup 12 mod 2* s" C C#D D#E F F#G G#A A#B " drop + ( n addr )
   gl-tbuf 2 cmove
   gl-tbuf 1+ c@ bl = if 1 else 2 then >r
   12 / 1- 0 max 9 min [char] 0 + gl-tbuf r@ + c!
   gl-tbuf r> 1+ ;
: gl-drone-notes-text ( -- a u )   \ "C2 G2 C3": the root notes of the drone voices
   0 gl-n# !
   gl-nd 0 ?do
      i gl-nt @ gl-note-name  ( a u )  dup >r  gl-nbuf gl-n# @ + swap cmove
      r> gl-n# +!  bl gl-nbuf gl-n# @ + c!  1 gl-n# +!
   loop
   gl-nbuf gl-n# @ 1- 0 max ;
: gl-root ( -- n )   gl-pitch @ 24 * 100 / 28 + ;               \ the root note of the drone
: gl-span ( -- n )   gl-chaos @ 12 * 100 / 2 +  ;                  \ 2 to 14 semitones
: gl-drone-note ( -- n )   gl-root  8 gl-rnd cells gl-drone-notes + @ + ;
: gl-glitch-note ( -- n )
   gl-pitch @ 24 * 100 / 52 +  12 gl-rnd cells gl-glitch-notes + @ +
   gl-span 2* 1+ gl-rnd + gl-span - ;
: gl-retune ( delta -- )   \ every drone voice moves by delta semitones, as it sounds
   gl-nd 0 ?do  i dup gl-nt @ 2 pick + gl-set-note  i gl-apply-pitch  loop drop ;
: gl-voice ( ch -- )   \ a new patch and a note; the drones start, the glitches wait for an event
   gl-ch !
   gl-ch @ ym-off
   8 gl-rnd gl-alg !
   4 0 do i gl-operator loop
   gl-fb 3 lshift gl-alg @ or  $b0 gl-chreg
   gl-pan  4 gl-rnd 3 = if 2 gl-rnd 4 lshift  4 gl-rnd or or then  $b4 gl-chreg
   gl-ch @  gl-ch @ gl-glitchy? if gl-glitch-note else gl-drone-note then  gl-set-note
   gl-ch @ gl-apply-pitch
   0 gl-ch @ gl-gate !
   gl-ch @ gl-glitchy? 0= if gl-ch @ ym-on then ;
: gl-new ( -- )   \ a new drone: every voice made again
   0 gl-acc !  0 gl-prev !  0 gl-cur !  0 gl-block !  0 gl-dac-left !
   ym-reset  $0b $22 ym!
   5 0 do
      i gl-nd < i gl-glitchy? gl-ng 0> and or
      if i gl-voice else i ym-off then
   loop ;

( ---- The glitches: they touch the glitch voices only ---- )
: gl-voice-pick ( -- ch )   gl-ng gl-rnd gl-g0 + ;
: gl-event-note ( -- )   \ a glitch voice plays a short high note with a new patch
   gl-voice-pick dup gl-voice
   2 gl-chaos @ 3 / + gl-rnd 2 + swap gl-gate !
   gl-ch @ ym-on ;
: gl-event-jump ( -- )   gl-voice-pick >r
   r@ gl-glitch-note gl-set-note  r> gl-apply-pitch ;
: gl-event-tl ( -- )   \ the level of a modulator moves
   gl-voice-pick gl-ch !  gl-ch @ ym-alg @ gl-alg !
   4 gl-rnd dup gl-alg @ swap gl-carrier? if drop else dup gl-ask-tl gl-tl! then ;
: gl-event-alg ( -- )   gl-voice-pick gl-ch !  8 gl-rnd gl-alg !
   gl-fb 3 lshift gl-alg @ or  $b0 gl-chreg
   4 0 do i gl-ask-tl loop  gl-levels ;
: gl-event-fb ( -- )   gl-voice-pick gl-ch !  8 gl-rnd 3 lshift  gl-ch @ ym-alg @ or  $b0 gl-chreg ;
: gl-event-regs ( -- )   \ garbage in the registers of an operator
   gl-chaos @ 12 / 1+ 0 do
      gl-voice-pick gl-ch !  gl-ch @ ym-alg @ gl-alg !
      4 gl-rnd gl-mul  8 gl-rnd 4 lshift or  $30 4 gl-rnd gl-op
      32 gl-rnd  $50 4 gl-rnd gl-op
   loop ;
: gl-event-pan ( -- )   gl-voice-pick gl-ch !  gl-pan  $b4 gl-chreg ;
: gl-event-lfo ( -- )   8 gl-rnd 8 or $22 ym!  gl-voice-pick gl-ch !  $c0 4 gl-rnd 4 lshift or  8 gl-rnd or  $b4 gl-chreg ;
: gl-event-dac ( -- )   gl-gvol @ if gl-chaos @ 40 * 8 + gl-dac-left !  $80 $2b ym! then ;
: gl-glitch ( -- )   \ one event, chosen at random
   gl-ng 0= if exit then
   10 gl-rnd case
      0 of gl-event-note endof   1 of gl-event-tl endof     2 of gl-event-alg endof
      3 of gl-event-fb endof     4 of gl-event-note endof   5 of gl-event-regs endof
      6 of gl-event-pan endof    7 of gl-event-lfo endof     8 of gl-event-jump endof
      9 of gl-event-dac endof
   endcase ;

( ---- Time: the drone moves, the glitches end, the samples ---- )
: gl-breathe ( -- )   \ the level of a modulator of a drone moves a little
   gl-nd 0= if exit then
   gl-nd gl-rnd gl-ch !  gl-ch @ ym-alg @ gl-alg !
   4 gl-rnd >r
   gl-alg @ r@ gl-carrier? 0= if
      gl-ch @ 4 * r@ + gl-btl dup @  5 gl-rnd + 2 -  0 max 127 min  swap !  r@ gl-tl!
   then r> drop ;
: gl-wander ( -- )   \ the pitch of the drones wanders, and a modulator breathes
   gl-drift @ 4 * gl-lim !
   gl-nd 0 ?do
      i gl-wob @ 3 gl-rnd + 1-   gl-lim @ min  gl-lim @ negate max
      i gl-wob !  i gl-apply-pitch
   loop
   gl-breathe ;
: gl-gates ( -- )   \ a glitch note ends when its time is up
   5 gl-g0 ?do
      i gl-gate @ dup if  1- dup i gl-gate !  0= if i ym-off then  else drop then
   loop ;
: gl-events ( -- )   \ called every 256 samples
   10000 gl-rnd  gl-density @ 17 *  < if gl-glitch then
   gl-gates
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
: gl-gain ( v -- v' )   gl-volume @ 150 */  ym-clamp16 ;
: gl-volumes ( -- )   \ the volumes of the drone and of the glitches, at once
   5 0 do  i gl-ch !  i ym-alg @ gl-alg !  gl-levels  loop ;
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

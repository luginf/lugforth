#! /usr/bin/env lugforth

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

\ A synthesizer in stereo, with a chorus and a reverb: sliders, a keyboard, MIDI in.
\   lugforth examples/music/synth/gfx_synth.fs          (headphones show the effects best)
\ Two oscillators and a filter for each of the 8 voices (engine.fs, all in Forth). Drag the
\ sliders or turn the wheel on them, click a sound at the top.
\ Play with the mouse, with a MIDI keyboard (pitch is not bent; CC 1 opens the filter, CC 7 is
\ the volume, CC 64 the pedal, CC 91 the reverb, CC 93 the chorus, a program change picks a sound), or with the computer keys, read by their place, so AZERTY and
\ QWERTY are the same: Z X C V B N M , . / is a C major scale with its black keys on the row
\ above, Q W E R T Y U I O P with the digits 2 3 5 6 7 9 0 is the octave above.
\   up / down   octave          left / right   sound          space   all notes off
\   tab         effects on/off, to compare     enter          play the piece of tune.fs
\   esc         quit
\ The picture at the right of the two waves shows the width: a vertical line is a sound in the
\ middle, a cloud is a sound all around.

gfx
include engine.fs
include tune.fs
\ MIDI comes from the FM synthesizer, on a system with ALSA; else the other keys do all.
[defined] posix [if] also posix  z" libasound.so.2" RTLD_NOW dlopen  previous [else] 0 [then]
[if]
  include ../fm/engine_posix.fs   sdl2-fm   0 to render-hook
  z" Lugforth synth" to midi-name
[else]
  0 value midi-hook
  : midi-open ( -- f ) 0 ;   : midi-poll ( -- ) ;   : midi-in? ( -- f ) 0 ;   : midi-connect-all ( -- n ) 0 ;
[then]

\ ---- The sound goes to the two channels of gfx ----
256 constant scope-n
create scope-l scope-n cells allot   scope-l scope-n cells erase
create scope-r scope-n cells allot   scope-r scope-n cells erase
0 value scope-at
: synth-mix ( n -- )   \ the stereo-hook
  0 ?do
    synth-sample
    2dup scope-r scope-at cells + !  scope-l scope-at cells + !   scope-at 1+ scope-n 1- and to scope-at
    mix-right i cells + +!  mix i cells + +!
  loop ;

\ ---- Text: 3 by 5 points, each a square of tscale pixels ----
include ../../utils/rpn/rpn_font.fs
3 value tscale
: put-glyph { c x y }
  c [char] % = if 21157 else c glyph then { bits }
  5 0 do 3 0 do
    bits 14 j 3 * i + - rshift 1 and if  x i tscale * +  y j tscale * +  tscale tscale box  then
  loop loop ;
: say { a n x y }   n 0 ?do  a i + c@  x i 4 * tscale * +  y  put-glyph  loop ;
: say-right { a n x y }   a n  x n 4 * tscale * - tscale +  y say ;
: num$ ( n -- a n )   dup abs 0 <# #s rot sign #> ;
: tenth$ ( n -- a n )   0 <# # [char] . hold #s #> ;

960 constant win-width   600 constant win-height
$12201a constant c-back   $1b3027 constant c-panel  $2c4a3d constant c-track  $46b07c constant c-fill
$cfe3d8 constant c-text   $7f9c8e constant c-dim    $f0a040 constant c-lit    $d07818 constant c-blit

\ ---- The patch in use and its sliders, four panels of five ----
create patch /patch cells allot
create pmin  0 ,  0 ,  0 ,   0 ,   0 ,    0 ,   0 ,  0 ,   10 ,  0 ,     1 ,   10 ,   0 ,   10 ,   0 ,    0 ,  1 ,   0 ,   1 ,   0 ,
create pmax  3 , 24 , 50 , 100 , 100 ,  100 , 100 , 60 , 3000 , 60 ,  2000 , 3000 , 100 , 4000 , 100 ,  100 , 80 , 100 , 100 , 100 ,
\ how a value is written: 0 a wave, 1 semitones, 2 cents, 3 percent, 4 hertz of the filter,
\ 5 octaves, 6 ms, 7 tenths of a hertz, 8 tenths of a second. 6 and 8 are finer at the left.
create punit 0 ,  1 ,  2 ,   3 ,   3 ,    4 ,   3 ,  5 ,    6 ,  2 ,     6 ,    6 ,   3 ,    6 ,   3 ,    3 ,  7 ,   3 ,   8 ,   3 ,
: pv ( p -- a )   cells patch + ;
: pname ( p -- a n )
  case
    0 of s" WAVE" endof       1 of s" INTERVAL" endof  2 of s" DETUNE" endof
    3 of s" SUB" endof        4 of s" NOISE" endof     5 of s" CUTOFF" endof
    6 of s" RESONANCE" endof  7 of s" SWEEP" endof     8 of s" SWEEP TIME" endof
    9 of s" VIBRATO" endof   10 of s" ATTACK" endof   11 of s" DECAY" endof
   12 of s" SUSTAIN" endof   13 of s" RELEASE" endof  14 of s" VOLUME" endof
   15 of s" CHORUS" endof    16 of s" SPEED" endof    17 of s" REVERB" endof
   18 of s" LENGTH" endof    19 of s" CLARITY" endof
    >r s" " r>
  endcase ;
: wave-name ( n -- a n )
  case 0 of s" SAW" endof 1 of s" SQUARE" endof 2 of s" TRIANGLE" endof >r s" SINE" r> endcase ;
create label 32 allot   0 value label-n
: label! ( a n -- )   dup to label-n  label swap move ;
: label+ ( a n -- a n )   2dup label label-n + swap move  nip label-n +  label swap ;
: value$ ( p -- a n )
  dup pv @ swap cells punit + @
  case
    0 of wave-name endof
    1 of num$ endof
    2 of num$ label! s"  CT" label+ endof
    3 of num$ label! s"  %" label+ endof
    4 of s>f 12.5e f/ 0.6931472e f* fexp 40e f* f>s num$ label! s"  HZ" label+ endof
    5 of tenth$ label! s"  OCT" label+ endof
    6 of num$ label! s"  MS" label+ endof
    7 of tenth$ label! s"  HZ" label+ endof
    8 of tenth$ label! s"  S" label+ endof
  endcase ;

216 constant sl-w   50 constant sl-h   86 constant sl-y
: sl-x ( p -- x )   5 / 238 * 20 + ;
: sl-top ( p -- y )   5 mod sl-h * sl-y + ;
: curved? ( p -- f )   cells punit + @ dup 6 = swap 8 = or ;
: span ( p -- n )   cells dup pmax + @ swap pmin + @ - ;
: place ( p -- x )   \ where the slider of p is, 0 to sl-w
  dup pv @ over cells pmin + @ - s>f  dup span s>f f/  curved? if fsqrt then  sl-w s>f f* fround f>s ;
: place! ( x p -- )
  swap 0 max sl-w min s>f sl-w s>f f/   dup curved? if fdup f* then
  dup span s>f f* fround f>s  over cells pmin + @ +  swap pv ! ;

create presets pad-patch , strings-patch , bell-patch , bass-patch , organ-patch , pluck-patch , lead-patch , wind-patch ,
8 constant #presets
0 value preset
: preset-name ( i -- a n )
  case 0 of s" PAD" endof 1 of s" STRINGS" endof 2 of s" BELL" endof 3 of s" BASS" endof
       4 of s" ORGAN" endof 5 of s" PLUCK" endof 6 of s" LEAD" endof  >r s" WIND" r> endcase ;
: apply ( -- )   tune-playing? if tune-stop then  patch synth-all ;
: load-preset ( i -- )   dup to preset  cells presets + @ patch /patch cells move  apply ;

\ ---- Notes ----
create lit 128 allot   lit 128 erase
48 value base-note
: in-range? ( note -- f )   0 128 within ;
: play-on { note vel }
  note in-range? 0= if exit then
  tune-playing? if apply then
  1 note lit + c!  note vel synth-on ;
: play-off { note }   note in-range? if  0 note lit + c!  note synth-off  then ;
: all-off ( -- )   lit 128 erase  tune-playing? if apply else synth-all-off then ;
: midi-in { st a b }
  st $f0 and { cmd }
  st $0f and 9 = if exit then                        \ the drums of channel 10
  cmd $90 = b 0<> and if a b play-on then
  cmd $80 =  cmd $90 = b 0= and or if a play-off then
  cmd $c0 = if a #presets mod load-preset then
  cmd $b0 = if
    a 1 = if b 100 * 127 / p-cutoff pv !  apply then
    a 7 = if b 100 * 127 / p-volume pv !  apply then
    a 91 = if b 100 * 127 / p-reverb pv !  apply then
    a 93 = if b 100 * 127 / p-chorus pv !  apply then
    a 64 = if b 63 > synth-pedal then
    a 120 = a 123 = or if all-off then
  then ;

\ ---- The keyboard of the screen ----
29 constant kb-n   54 constant wk-w   126 constant wk-h   32 constant bk-w   78 constant bk-h
21 constant kb-x   442 constant kb-y
: white? ( semitone -- f )   12 mod 1 swap lshift 2741 and 0<> ;   \ bits 0 2 4 5 7 9 11
: whites ( semitone -- n )   \ white keys before it
  0 swap 0 ?do i white? if 1+ then loop ;
: wkey-x ( s -- x )   whites wk-w * kb-x + ;
: bkey-x ( s -- x )   wkey-x bk-w 2/ - ;
: key-at { x y }   ( -- semitone | -1 )
  y kb-y < y kb-y wk-h + >= or  x kb-x < or if -1 exit then
  y kb-y bk-h + < if
    kb-n 0 do  i white? 0= if x i bkey-x - 0 bk-w within if i unloop exit then then  loop
  then
  kb-n 0 do  i white? if x i wkey-x - 0 wk-w within if i unloop exit then then  loop
  -1 ;
: lit? ( semitone -- f )   base-note + dup in-range? if lit + c@ else drop 0 then ;
: draw-keys ( -- )
  kb-n 0 do i white? if
    i lit? if c-lit else $e8efe9 then color   i wkey-x 1+ kb-y wk-w 2 - wk-h box
    i 12 mod 0= if
      c-dim color  2 to tscale  s" C" i wkey-x 18 + kb-y wk-h + 16 - say
      i base-note + 12 / 1- num$  i wkey-x 27 + kb-y wk-h + 16 - say
    then
  then loop
  kb-n 0 do i white? 0= if
    i lit? if c-blit else $16241d then color   i bkey-x kb-y bk-w bk-h box
  then loop ;

\ ---- The picture ----
: draw-slider { p }
  p sl-x p sl-top { x y }
  3 to tscale
  c-dim color   p pname x y say
  c-text color  p value$ x sl-w + y say-right
  c-track color  x y 22 + sl-w 10 box
  p place { w }
  c-fill color   x y 22 + w 10 box
  c-text color   x w + 3 - y 19 + 6 16 box ;
: panel-name ( i -- a n )
  case 0 of s" OSCILLATORS" endof 1 of s" FILTER" endof 2 of s" ENVELOPE" endof >r s" EFFECTS" r> endcase ;
: draw-panels ( -- )
  4 0 do
    c-panel color  i 238 * 10 + 50 232 284 box
    c-fill color   3 to tscale  i panel-name i 238 * 20 + 60 say
  loop
  synth-effects 0= if c-lit color s" OFF" 3 238 * 236 + 60 say-right then
  /patch 0 do i draw-slider loop ;
: draw-presets ( -- )
  #presets 0 do
    i preset = tune-playing? 0= and if c-fill else c-track then color   i 119 * 10 + 10 113 30 box
    c-text color  3 to tscale
    i preset-name  i 119 * 67 + over 12 * 3 - 2/ - 18 say
  loop ;
: scope-y ( n -- dy )   34 * 16000 / -40 max 40 min ;
: draw-wave { buf x y }
  c-track color  x y 380 hline   c-fill color
  buf scope-at cells + @ scope-y y swap -  0 { last now }
  scope-n 1- 1 do
    buf scope-at i + scope-n 1- and cells + @ scope-y y swap - to now
    x i 1- 3 2 */ + last x i 3 2 */ + now line   now to last
  loop ;
: draw-scope ( -- )
  c-panel color  10 342 946 92 box
  c-dim color  2 to tscale  s" LEFT" 20 350 say  s" RIGHT" 426 350 say
  scope-l 20 388 draw-wave   scope-r 426 388 draw-wave
  c-track color  866 348 1 80 box  826 388 80 hline
  c-lit color
  scope-n 0 do
    scope-l i cells + @ scope-r i cells + @ 2dup
    - scope-y negate 866 +  -rot + 2/ scope-y 388 swap -  2 2 box
  loop ;
: draw-help ( -- )
  c-dim color  2 to tscale
  s" TAB: EFFECTS   ENTER: A PIECE   ARROWS: OCTAVE/SOUND   SPACE: OFF   ESC: QUIT" 21 578 say
  midi-in? if s" MIDI IN   " else s" NO MIDI   " then label!  synth-voices num$ label+ label!
  s"  VOICES" label+  win-width 16 - 578 say-right ;
: draw-all ( -- )
  c-back color cls   draw-presets draw-panels draw-scope draw-keys draw-help  flip ;

\ ---- Input ----
create was 256 allot   was 256 erase
: just ( k -- f )   \ pressed now, not at the last look
  dup pressed? 1 and swap was + 2dup c@ 0= and >r c! r> ;
34 constant #pk   17 constant lower-keys
\ SDL scancodes of Z S X D C V G B H N J M , L . ; /  then Q 2 W 3 E R 5 T 6 Y 7 U I 9 O 0 P
create pk-scan
  29 , 22 , 27 , 7 , 6 , 25 , 10 , 5 , 11 , 17 , 13 , 16 , 54 , 15 , 55 , 51 , 56 ,
  20 , 31 , 26 , 32 , 8 , 21 , 34 , 23 , 35 , 28 , 36 , 24 , 12 , 38 , 18 , 39 , 19 ,
create pk-note #pk cells allot   pk-note #pk cells erase    \ the note it plays plus 1, or 0
: piano-key { k }
  k cells pk-note + { a }
  k cells pk-scan + @ scan? 0<>  a @ 0<> = if exit then
  a @ if  a @ 1- play-off  0 a !
  else  k lower-keys < 0= if 5 else 0 then k swap - base-note +  dup 1+ a !  96 play-on  then ;
: handle-keys ( -- )
  key-esc just if quit! then
  key-up just if base-note 12 + 84 min to base-note then
  key-down just if base-note 12 - 24 max to base-note then
  key-right just if preset 1+ #presets mod load-preset then
  key-left just if preset #presets + 1- #presets mod load-preset then
  key-space just if all-off then
  key-tab just if synth-effects 0= to synth-effects then
  key-enter just if tune-playing? if apply else lit 128 erase tune-start then then
  #pk 0 do i piano-key loop ;
-1 value drag   -1 value mouse-note   0 value on-piano   0 value was-down
: slider-at ( -- p | -1 )
  /patch 0 do
    mouse-x i sl-x - -6 sl-w 7 + within  mouse-y i sl-top - 12 40 within and if i unloop exit then
  loop -1 ;
: preset-at ( -- i | -1 )
  mouse-y 10 40 within 0= if -1 exit then
  mouse-x 10 - dup 0< if drop -1 exit then
  119 /mod swap 113 < over #presets < and 0= if drop -1 then ;
: mouse-plays ( -- )
  on-piano if mouse-x mouse-y key-at else -1 then { s }
  s 0< if -1 else s base-note + then { note }
  note mouse-note = if exit then
  mouse-note 0< 0= if mouse-note play-off then
  note to mouse-note
  note 0< 0= if note  mouse-y kb-y - 80 * wk-h / 40 + play-on then ;
: turn-slider { p }   \ a notch of the wheel moves it by 4 pixels, or by one at least
  p pv @ { old }
  p place wheel 4 * + p place!
  p pv @ old = if  old wheel +  p cells pmax + @ min  p cells pmin + @ max  p pv !  then
  apply ;
: handle-mouse ( -- )
  LEFT-BUTTON pressed? { down }
  down was-down 0= and if
    slider-at to drag   preset-at dup 0< if drop else load-preset then
    mouse-x mouse-y key-at 0< 0= to on-piano
  then
  down 0= if -1 to drag  0 to on-piano then
  drag 0< 0= if mouse-x drag sl-x - drag place!  apply then
  wheel if slider-at dup 0< if drop else turn-slider then then
  mouse-plays   down to was-down ;

0 value frames
: frame-step ( -- )
  events midi-poll handle-keys handle-mouse draw-all
  1 +to frames   frames 120 mod 0= if midi-connect-all drop then
  dt 8 < if 8 dt - delay then ;
: setup ( -- )
  0 load-preset
  ['] midi-in to midi-hook   midi-open drop  midi-connect-all drop
  ['] synth-mix to stereo-hook   ['] synth-active? to active-hook   1800 to latency
  audio-stereo ;
: run ( -- )   begin frame-step quit? until  synth-all-off  close-screen ;

[undefined] synth-testing [if]
win-width win-height screen
s" Synthesizer" title
setup
run
script-bye
[then]

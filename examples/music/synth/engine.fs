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

\ A subtractive synthesizer in stereo: 8 voices, a chorus and a reverb, in Forth and whole
\ numbers (64-bit cells). No window and no library here: gfx_synth.fs is the instrument,
\ synth_wav.fs writes a file.
\   include engine.fs
\   pad-patch synth-all   60 100 synth-on   ...   60 synth-off
\   synth-block           computes the next 64 samples into out-l and out-r
\   synth-sample          or one sample at a time ( -- left right ), 16 bits each
\ The chorus and the reverb are in effects.fs.

decimal
[undefined] fx-block [if] include effects.fs [then]
fx-size constant blk       \ samples between two steps of the envelopes
8 constant #synth
: percent ( n -- fix )   65536 * 100 / ;
: blocks ( ms -- n )   synth-rate * 1000 / blk / ;

\ ---- A patch: 20 numbers, in the units of the sliders ----
20 constant /patch
0 constant p-wave      \ 0 saw, 1 square, 2 triangle, 3 sine
1 constant p-interval  \ the second oscillator: semitones above the first
2 constant p-detune    \ and hundredths of a semitone
3 constant p-sub       \ percent of a sine an octave below
4 constant p-noise     \ percent
5 constant p-cutoff    \ of the low-pass filter: 0 is 40 Hz, 100 is 10 kHz, 12.5 an octave
6 constant p-reson     \ percent
7 constant p-sweep     \ the filter opens by so many tenths of an octave when a note starts
8 constant p-swtime    \ and closes in so many milliseconds
9 constant p-vibrato   \ hundredths of a semitone, 5.5 times a second
10 constant p-attack   11 constant p-decay     \ milliseconds
12 constant p-sustain  13 constant p-release   \ percent, milliseconds
14 constant p-volume   \ percent
15 constant p-chorus   \ percent of the voice sent to the chorus
16 constant p-speed    \ of the chorus, in tenths of a hertz
17 constant p-reverb   \ percent of the voice sent to the reverb
18 constant p-length   \ of the reverb, in tenths of a second
19 constant p-clarity  \ percent: 0 curtains, 100 tiles
\ wave int det sub noi  cut res swp time vib    att  dec sus  rel vol  cho spd rev len cla
create pad-patch
  0 ,  0 ,  9 ,  0 , 0 ,  40 , 25 , 20 , 1400 , 4 ,  350 , 600 , 80 , 1100 , 70 ,  80 , 5 , 50 , 25 , 50 ,
create strings-patch
  0 , 12 ,  8 ,  0 , 0 ,  62 , 5 , 8 , 800 , 9 ,     180 , 500 , 85 , 500 , 50 ,  100 , 7 , 40 , 20 , 60 ,
create bell-patch
  3 , 18 , 20 ,  0 , 0 , 100 , 0 , 0 , 10 , 0 ,      1 , 2200 , 0 , 1800 , 70 ,   40 , 5 , 70 , 35 , 80 ,
create bass-patch
  0 ,  0 ,  7 , 70 , 0 ,  26 , 40 , 30 , 300 , 0 ,   3 , 500 , 40 , 150 , 100 ,   0 , 5 , 8 , 15 , 50 ,
create organ-patch
  3 , 12 ,  0 , 80 , 0 , 100 , 0 , 0 , 10 , 0 ,      4 , 10 , 100 , 60 , 70 ,     70 , 60 , 45 , 40 , 40 ,
create pluck-patch
  0 ,  0 , 10 ,  0 , 0 ,  45 , 20 , 30 , 180 , 0 ,   2 , 450 , 0 , 300 , 90 ,     30 , 5 , 60 , 20 , 70 ,
create lead-patch
  1 ,  0 , 12 ,  0 , 0 ,  55 , 35 , 15 , 400 , 14 ,  8 , 300 , 70 , 200 , 45 ,    35 , 6 , 35 , 15 , 60 ,
create wind-patch
  3 ,  7 ,  0 ,  0 , 90 , 45 , 80 , 15 , 2500 , 10 , 700 , 900 , 60 , 1800 , 80 , 70 , 3 , 70 , 60 , 30 ,

\ ---- A voice ----
variable synth-v      \ the voice the fields below belong to
: field: ( n "name" -- n+1 )   create dup cells , 1+ does> @ synth-v @ + ;
0
field: v-stage      \ 0 free, 1 attack, 2 decay and sustain, 3 release
field: v-note   field: v-age   field: v-held     \ v-held: released under the pedal
field: v-ph1    field: v-ph2   field: v-ph3      \ phases: two oscillators and the sub
field: v-inc    field: v-ratio                   \ step of the first, the second compared to it
field: v-env    field: v-sweep                   \ the two envelopes, 0 to one
field: v-low    field: v-band                    \ the state of the filter
field: v-vel    field: v-pan                     \ 0 to one; -one left to one right
field: v-wave   field: v-sub   field: v-noise   field: v-cut   field: v-damp   field: v-octaves
field: v-ksweep field: v-vib   field: v-katt    field: v-kdec  field: v-sus    field: v-krel
field: v-vol    field: v-cho   field: v-rev
constant voice-cells
create voice-mem #synth voice-cells * cells allot
: voice! ( i -- )   voice-cells * cells voice-mem + synth-v ! ;

: semitones>ratio ( F: n -- r )   12e f/ 0.69314718056e f* fexp ;
: note>step ( note -- n )
  69 - s>f semitones>ratio 440e f* 4294967296e f* synth-rate s>f f/ f>s ;
: ms>k ( ms -- k )   \ the part of the way done in a block, to have done 95% of it in ms
  1 max s>f synth-rate s>f f* blk s>f f/ 1000e f/  3e fswap f/ fnegate fexp 1e fswap f- f>fix ;

: synth-load ( patch i -- )   \ gives a sound to voice i, even while it plays
  voice!
  dup p-wave cells + @ v-wave !
  dup p-interval cells + @ s>f  dup p-detune cells + @ s>f 100e f/ f+ semitones>ratio f>fix v-ratio !
  dup p-sub cells + @ percent v-sub !
  dup p-noise cells + @ percent v-noise !
  dup p-cutoff cells + @ s>f 12.5e f/ 0.69314718056e f* fexp 40e f* f>fix v-cut !
  dup p-reson cells + @ s>f 100e f/ 1e fswap f- 1.4e f* 0.1e fmax f>fix v-damp !
  dup p-sweep cells + @ 65536 * 10 / v-octaves !
  dup p-swtime cells + @ ms>k v-ksweep !
  dup p-vibrato cells + @ s>f 100e f/ semitones>ratio 1e f- f>fix v-vib !
  dup p-attack cells + @ ms>k v-katt !
  dup p-decay cells + @ ms>k v-kdec !
  dup p-sustain cells + @ percent v-sus !
  dup p-release cells + @ ms>k v-krel !
  dup p-volume cells + @ percent 2/ v-vol !
  dup p-chorus cells + @ percent v-cho !
  p-reverb cells + @ percent v-rev ! ;

: toward ( target k a -- )   >r swap r@ @ - * 16 arshift r> +! ;
: envelopes ( -- )
  v-stage @ 1 = if
    74000 v-katt @ v-env toward                  \ aims above one, to get there in time
    v-env @ one < 0= if one v-env ! 2 v-stage ! then
  else v-stage @ 2 = if v-sus @ v-kdec @ v-env toward
  else v-stage @ 3 = if
    -200 v-krel @ v-env toward
    v-env @ 1 < if 0 v-env ! 0 v-stage ! then
  then then then
  0 v-ksweep @ v-sweep toward ;

\ ---- The oscillators ----
\ A saw that jumps in one sample has harmonics above what 44100 samples can hold: they come
\ back as false notes. The jump is rounded over the sample before and the one after (polyBLEP).
: saw ( phase step -- n )
  over 15 rshift one - >r                        \ ( phase step ) ( R: naive, -65536 to 65535 )
  2dup < if
    swap 16 lshift swap /                        \ t, 0 to 1 since the jump
    one swap - dup * 16 rshift  r> + exit        \ + (1-t)^2
  then
  swap wrap 1+ swap -                            \ ( step left )
  2dup > if
    16 lshift swap /  one swap - dup * 16 rshift  r> swap - exit
  then 2drop r> ;
: osc ( phase step wave -- n )
  dup 0= if drop saw exit then
  dup 3 = if 2drop sine exit then
  1 = if 2dup saw >r  swap $80000000 + wrap and swap saw r> swap - exit then
  drop dup $80000000 and if wrap swap - then 14 rshift one - ;
variable seed   12345 seed !
: noise ( -- n )   seed @ 1103515245 * 12345 + $7fffffff and dup seed !  14 rshift one - ;

0 value vibrato-phase
5.5e 4294967296e f* synth-rate s>f f/ blk s>f f* f>s constant vib-step
0 value p1  0 value p2  0 value p3   0 value s1  0 value s2  0 value s3
0 value low  0 value band  0 value cut  0 value damp
0 value gain  0 value dgain  0 value gl  0 value gr  0 value gc  0 value gv
0 value wv  0 value sb  0 value nz
: fix>f ( n -- ) ( F: -- r )   s>f 65536e f/ ;
: filter-step ( -- n )   \ 2 sin( pi f / rate ), the filter runs twice a sample
  v-octaves @ fix>f v-sweep @ fix>f f* 0.69314718056e f* fexp  v-cut @ fix>f f*  10000e fmin
  3.14159265e f*  synth-rate 2* s>f f/ fsin 2e f* f>fix ;
: fetch-voice ( -- )
  v-env @ to gain   envelopes   v-env @ gain - to dgain
  v-ph1 @ to p1  v-ph2 @ to p2  v-ph3 @ to p3
  v-inc @  vibrato-phase sine v-vib @ * 16 arshift one +  * 16 arshift
  dup to s1  dup v-ratio @ * 16 rshift to s2  2/ to s3
  v-low @ to low  v-band @ to band  filter-step to cut  v-damp @ to damp
  v-wave @ to wv  v-sub @ to sb  v-noise @ to nz
  v-vol @ v-vel @ * 16 rshift
  one v-pan @ - one min over * 16 rshift to gl
  one v-pan @ + one min over * 16 rshift to gr
  dup v-cho @ * 16 rshift to gc   v-rev @ * 16 rshift to gv ;
: store-voice ( -- )
  p1 v-ph1 !  p2 v-ph2 !  p3 v-ph3 !  low v-low !  band v-band ! ;
: filter ( n -- n' )   \ a state variable filter, low-pass
  dup low - band damp * 16 arshift -  cut * 16 arshift +to band   band cut * 16 arshift +to low
      low - band damp * 16 arshift -  cut * 16 arshift +to band   band cut * 16 arshift +to low
  low ;
: voice-block ( -- )
  fetch-voice
  blk 0 do
    p1 s1 wv osc  p2 s2 wv osc +  2 arshift
    sb if p3 sine sb * 17 arshift + then
    nz if noise nz * 17 arshift + then
    filter  dgain i * blk / gain + * 16 arshift
    dup gl * 16 arshift out-l i cells + +!
    dup gr * 16 arshift out-r i cells + +!
    dup gc * 16 arshift to-chorus i cells + +!
    gv * 16 arshift to-reverb i cells + +!
    p1 s1 + wrap and to p1   p2 s2 + wrap and to p2   p3 s3 + wrap and to p3
  loop
  store-voice ;

: synth-room ( patch -- )   \ the settings that all the voices share
  dup p-speed cells + @ s>f 10e f/
  dup p-speed cells + @ 20 > if 0.5e else 2e then chorus-lfo     \ fast: a smaller drift, or it wails
  dup p-length cells + @ s>f 10e f/  p-clarity cells + @ s>f 100e f/ reverb-room ;
: synth-all ( patch -- )   dup synth-room  #synth 0 do dup i synth-load loop drop ;

\ ---- A block ----
-1 value synth-effects        \ 0: dry, to compare
0 value synth-tick            \ optional xt run before each block: a tune, see tune.fs
0 value quiet                 \ blocks since the last voice stopped
: synth-voices ( -- n )   0  #synth 0 do i voice! v-stage @ if 1+ then loop ;
: synth-active? ( -- f )   synth-tick 0<>  quiet rv-tail 2* 100 + < or ;
: synth-block ( -- )
  synth-tick if synth-tick execute then
  fx-clear
  vib-step +to vibrato-phase  vibrato-phase wrap and to vibrato-phase
  synth-voices if 0 to quiet else 1 +to quiet then
  #synth 0 do i voice! v-stage @ if voice-block then loop
  synth-effects if fx-block then ;
blk value out-at              \ samples of the block already given
: synth-sample ( -- left right )
  out-at blk = if synth-block 0 to out-at then
  out-l out-at cells + @ 2/ knee  out-r out-at cells + @ 2/ knee   1 +to out-at ;

\ ---- Notes ----
0 value clock   0 value pedal
: start-voice-note ( note vel i -- )
  voice!  127 min 0 max  dup * 65536 * 16129 /  v-vel !
  dup v-note !  note>step v-inc !
  1 +to clock  clock v-age !   0 v-held !   one v-sweep !   1 v-stage !   0 to quiet ;
: release-voice ( i -- )   voice! v-stage @ if 3 v-stage ! 0 v-held ! then ;
: rank ( note -- n )   \ of the voice in synth-v, the lowest is taken: the same note, a free one...
  v-note @ = v-stage @ 0<> and if -2 exit then
  v-stage @ 0= if -1 exit then
  v-stage @ 3 = if v-env @ exit then
  v-age @ one + ;
: pick-voice ( note -- i )
  0 { note best }   0 voice! note rank
  #synth 1 do
    i voice! note rank  2dup > if nip i to best else drop then
  loop drop best ;
: synth-on ( note vel -- )   over pick-voice start-voice-note ;
: synth-off ( note -- )
  #synth 0 do
    i voice!  dup v-note @ =  v-stage @ 1 3 within and if
      pedal if 1 v-held ! else i release-voice then
    then
  loop drop ;
: synth-pedal ( f -- )   dup to pedal  0= if #synth 0 do i voice! v-held @ if i release-voice then loop then ;
: synth-all-off ( -- )   0 to pedal  #synth 0 do i release-voice loop ;
: synth-pan ( percent i -- )   voice! percent v-pan ! ;
: synth-reset ( -- )   \ silence at once, the echoes included
  voice-mem #synth voice-cells * cells erase   0 to pedal   0 to synth-tick
  fx-reset
  blk to out-at   1000000 to quiet
  pad-patch synth-all ;
synth-reset

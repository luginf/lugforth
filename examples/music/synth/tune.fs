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

\ A short piece for the synthesizer: a pad, a bell and a bass, each with its own sound and its
\ own place. What makes the depth is the contrast: the pad is wide, the bell far, the bass near
\ and dry. Needs engine.fs. `tune-start` begins, tune-playing? tells when it is over: the notes
\ are counted in blocks, so they fall at the same place in a window and in a file.

\ a bar: the four notes of the pad, the bass, the bell (midi numbers)
create bars
  50 , 57 , 62 , 65 ,  38 , 81 ,     \ D minor
  46 , 53 , 62 , 65 ,  34 , 77 ,     \ B flat
  48 , 55 , 60 , 64 ,  36 , 79 ,     \ C
  45 , 52 , 57 , 61 ,  33 , 76 ,     \ A
4 constant #bars   6 cells constant /bar
6 constant bell    7 constant bass      \ the voices; 0 to 3 are the pad

0 value tune-at    \ steps of 260 ms, 8 to a bar
0 value tune-wait  \ blocks before the next one
: bar@ ( n bar -- note )   /bar * swap cells + bars + @ ;
: tune-sounds ( -- )
  pad-patch synth-room
  4 0 do pad-patch i synth-load   i 40 * 60 - i synth-pan  loop
  bell-patch bell synth-load  30 bell synth-pan
  bass-patch bass synth-load   0 bass synth-pan ;
: tune-bar ( bar -- )
  4 0 do  i over bar@ 90 i start-voice-note  loop
  4 swap bar@ 100 bass start-voice-note ;
: tune-step ( -- )
  tune-at 8 /mod { step bar }
  bar #bars < if
    step 0= if bar tune-bar then
    step 2 mod 0= step 6 < and if 5 bar bar@ step 4 = if 12 + then 80 step 8 * - bell start-voice-note then
    step 7 = if bass release-voice then
  else
    step 0= if 4 0 do i release-voice loop  bell release-voice then
    step 7 = if 0 to synth-tick then
  then ;
: tune-tick ( -- )
  tune-wait 0= if  tune-step  1 +to tune-at  260 blocks to tune-wait  then  -1 +to tune-wait ;
: tune-start ( -- )
  synth-all-off  tune-sounds   0 to tune-at  0 to tune-wait  ['] tune-tick to synth-tick ;
: tune-stop ( -- )
  0 to synth-tick  synth-all-off  #synth 0 do 0 i synth-pan loop ;
: tune-playing? ( -- f )   synth-tick 0<> ;

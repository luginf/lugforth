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

\ A chorus and a reverb in stereo, in Forth and whole numbers (64-bit cells), shared by the
\ synthesizer of this folder (engine.fs) and the FM one (../fm/engine_posix.fs). One block of
\ fx-size samples at a time:
\   fx-clear      then add the voices to out-l and out-r, and what each of them sends to the
\                 effects to to-chorus and to-reverb
\   fx-block      adds the effects to out-l and out-r
\ The ideas (an amount for each voice, one room for all, the lows kept out of the chorus) come
\ from https://esp32.arduino-forth.com/article/synth_donnerRelief . The code is ours.

decimal
44100 constant synth-rate
64 constant fx-size        \ samples in a block
65536 constant one         \ 1.0: levels and factors have 16 bits after the point
$ffffffff constant wrap    \ a phase is 32 bits, a whole turn

: f>fix ( F: r -- ) ( -- n )   65536e f* f>s ;
: samples>fix ( F: seconds -- ) ( -- n )   synth-rate s>f f* f>fix ;

4096 constant sine-size
create sines sine-size cells allot
: make-sines ( -- )
  sine-size 0 do  i s>f sine-size s>f f/ 6.283185307e f* fsin 65535e f* f>s  sines i cells + !  loop ;
make-sines
: sine ( phase -- n )   20 rshift $fff and cells sines + @ ;   \ -65535 to 65535

\ ---- The sums of a block: what is heard as it is, what goes to the chorus and the reverb ----
create out-l fx-size cells allot   create out-r fx-size cells allot
create to-chorus fx-size cells allot   create to-reverb fx-size cells allot

\ ---- The chorus: four late copies, two for each ear, whose delay drifts ----
4096 constant ch-size
create ch-line ch-size cells allot
0 value ch-at   0 value ch-phase   0 value ch-step   0 value ch-depth   0 value ch-low
0.009e samples>fix constant ch-delay     \ 9 ms in the middle of the drift
: chorus-lfo ( F: hertz ms -- )
  1000e f/ samples>fix to ch-depth   4294967296e f* synth-rate s>f f/ f>s to ch-step ;
: ch-read ( delay -- n )   \ between two samples of the line
  ch-at 16 lshift swap -  dup $ffff and swap 16 arshift
  dup ch-size 1- and cells ch-line + @  swap 1+ ch-size 1- and cells ch-line + @
  over - rot * 16 arshift + ;
: copy ( k -- n )   30 lshift ch-phase + sine ch-depth * 16 arshift ch-delay + ch-read ;
: chorus-block ( -- )
  fx-size 0 do
    to-chorus i cells + @
    dup ch-low - 1400 * 16 arshift +to ch-low    \ below 150 Hz: left in the middle
    ch-low -  ch-at cells ch-line + !
    0 copy 2 copy + 11 * 5 arshift  out-l i cells + +!
    1 copy 3 copy + 11 * 5 arshift  out-r i cells + +!
    ch-at 1+ ch-size 1- and to ch-at   ch-phase ch-step + wrap and to ch-phase
  loop ;

\ ---- The reverb: a wait, a few reflections, then four lines that feed each other ----
8192 constant rv-size
: rv-line: ( "name" -- )   create rv-size cells allot ;
rv-line: rv-in   rv-line: rv-a   rv-line: rv-b
create rv-lines 4 rv-size * cells allot
create rv-len 1557 , 2137 , 2953 , 4099 ,        \ no common divisor: the echoes do not pile up
create rv-gain 4 cells allot   create rv-damp 4 cells allot
0 value rv-at   0 value rv-clear   0 value rv-tail   0 value rv-level
0 value r0  0 value r1  0 value r2  0 value r3  0 value rv-sum  0 value rv-new
: reverb-room ( F: seconds clarity -- )   \ seconds: until the tail is 60 dB below
  0.8e f* 0.15e f+ f>fix to rv-clear
  fdup synth-rate s>f f* fx-size s>f f/ f>s to rv-tail
  2.5e fover f/ fsqrt 1.3e fmin 0.5e f* f>fix to rv-level     \ a long tail piles up: let less in
  4 0 do
    fdup -6.907755e fswap f/  rv-len i cells + @ s>f f* synth-rate s>f f/ fexp f>fix  rv-gain i cells + !
  loop fdrop ;
: back ( line n -- a )   rv-at swap - rv-size 1- and cells + ;   \ what it got n samples ago
: here! ( n line -- )   rv-at cells + ! ;
: blur ( n line len -- n' )   \ an all-pass filter: one echo becomes many, no note stands out
  over >r back @  swap over 39322 * 16 arshift -  dup r> here!  39322 * 16 arshift + ;
: reflect ( a b c -- n )   rv-in swap back @  swap rv-in swap back @ +  swap rv-in swap back @ + 2 arshift ;
: line-out ( k -- n )   \ the end of line k, weaker and duller at each turn
  dup rv-size * cells rv-lines +  over cells rv-len + @ back @
  over cells rv-damp + >r  r@ @ - rv-clear * 16 arshift r@ +!  r> @
  swap cells rv-gain + @ * 16 arshift ;
: line-in ( n k -- )   rv-size * cells rv-lines + here! ;
: reverb-block ( -- )
  fx-size 0 do
    to-reverb i cells + @ rv-in here!
    rv-in 1100 back @  rv-a 347 blur  rv-b 113 blur  rv-level * 16 arshift to rv-new
    0 line-out to r0  1 line-out to r1  2 line-out to r2  3 line-out to r3
    r0 r1 + r2 + r3 + 2/ to rv-sum               \ a mirror: as much comes back as went in
    rv-sum r0 - rv-new + 0 line-in   rv-sum r1 - rv-new - 1 line-in
    rv-sum r2 - rv-new + 2 line-in   rv-sum r3 - rv-new - 3 line-in
    r0 r2 +  700 1327 1933 reflect +  out-l i cells + +!
    r1 r3 +  857 1481 2203 reflect +  out-r i cells + +!
    rv-at 1+ rv-size 1- and to rv-at
  loop ;

: fx-clear ( -- )
  out-l fx-size cells erase  out-r fx-size cells erase
  to-chorus fx-size cells erase  to-reverb fx-size cells erase ;
: fx-block ( -- )   chorus-block reverb-block ;
: fx-reset ( -- )   \ no echo left
  ch-line ch-size cells erase   0 to ch-low
  rv-in rv-size cells erase  rv-a rv-size cells erase  rv-b rv-size cells erase
  rv-lines 4 rv-size * cells erase   rv-damp 4 cells erase ;
fx-reset   0.6e 2e chorus-lfo   2e 0.6e reverb-room
: knee ( n -- n )   \ 16 bits at most: rounded above 16384 instead of cut
  dup abs 16384 > 0= if exit then
  dup abs 16384 -  dup 16384 * swap 16384 + /  16384 +  swap 0< if negate then ;

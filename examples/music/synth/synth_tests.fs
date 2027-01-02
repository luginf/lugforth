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

\ Tests of the synthesizer (no window, no sound card):
\   lugforth examples/music/synth/synth_tests.fs

needs ../../../common/testing.fs
include engine.fs
include tune.fs

\ ---- What is measured: n samples, kept as left and right ----
16384 constant rec-max
create rec-l rec-max cells allot   create rec-r rec-max cells allot
: record ( n -- )   0 ?do synth-sample rec-r i cells + !  rec-l i cells + ! loop ;
: skip ( n -- )   0 ?do synth-sample 2drop loop ;
: peak ( buf n -- max )   0 -rot 0 ?do dup i cells + @ abs rot max swap loop drop ;
: differ ( n -- max )   0 swap 0 ?do rec-l i cells + @ rec-r i cells + @ - abs max loop ;
\ the strength of a frequency in rec-l, in the units of the samples (Goertzel, over 8192)
fvariable g-k   fvariable g-1   fvariable g-2
: tone ( F: hertz -- ) ( -- n )
  6.283185307e f* synth-rate s>f f/ fcos 2e f* g-k f!   0e g-1 f!  0e g-2 f!
  8192 0 do
    g-1 f@ g-k f@ f* g-2 f@ f-  rec-l i cells + @ s>f f+   g-1 f@ g-2 f!  g-1 f!
  loop
  g-1 f@ fdup f*  g-2 f@ fdup f* f+  g-1 f@ g-2 f@ f* g-k f@ f* f-  fsqrt 4096e f/ f>s ;

create plain /patch cells allot
: plain! ( -- )   \ a sine, no filter to speak of, no effect
  synth-reset  0 to synth-tick  -1 to synth-effects   plain /patch cells erase
  3 plain p-wave cells + !   100 plain p-cutoff cells + !   100 plain p-sustain cells + !
  1 plain p-attack cells + !   100 plain p-release cells + !   100 plain p-volume cells + !
  10 plain p-decay cells + !   10 plain p-swtime cells + !
  5 plain p-speed cells + !   10 plain p-length cells + !   50 plain p-clarity cells + !
  plain synth-all ;
: set ( n p -- )   cells plain + !  plain synth-all ;

: test-silent   plain!  4096 record   rec-l 4096 peak 0 =assert   synth-voices 0 =assert
  synth-active? 0 =assert ;
: test-pitch   plain!  69 127 synth-on  4096 skip  8192 record
  440e tone dup 5000 >assert  12 /  466.16e tone over <assert   415.3e tone swap <assert   synth-voices 1 =assert ;
: test-octave   plain!  81 127 synth-on  4096 skip  8192 record   880e tone 1500 >assert   440e tone 100 <assert ;
: test-middle   plain!  60 127 synth-on  8192 record   8192 differ 0 =assert ;
: test-pan   plain!  -100 0 synth-pan  60 127 synth-on  8192 record
  rec-l 8192 peak 1000 >assert   rec-r 8192 peak 2 <assert ;
: test-release   plain!  60 127 synth-on 4096 skip  60 synth-off  synth-voices 1 =assert
  22050 skip  synth-voices 0 =assert   4096 record  rec-l 4096 peak 3 <assert ;
: test-velocity   plain!  60 127 synth-on 4096 skip 8192 record rec-l 8192 peak
  plain!  60 64 synth-on 4096 skip 8192 record rec-l 8192 peak  3 * >assert ;
: test-filter   plain!  0 p-wave set  57 127 synth-on 4096 skip 8192 record  2200e tone
  plain!  0 p-wave set  30 p-cutoff set  57 127 synth-on 4096 skip 8192 record  2200e tone 10 * >assert
  220e tone 300 >assert ;
\ C8 is 4186 Hz: the sixth harmonic, past 22050 Hz, comes back at 18984 Hz in a plain saw
: test-no-false-notes   plain!  0 p-wave set  108 127 synth-on 4096 skip 8192 record
  4186e tone 1000 >assert   18984e tone 4186e tone 10 / <assert ;
: test-waves-stay-in-range
  4 0 do  4096 0 do  i 20 lshift 400000000 j osc abs 66000 <assert  loop loop ;
: test-chorus-widens   plain!  0 p-wave set  100 p-chorus set  69 127 synth-on 8192 skip 8192 record
  8192 differ 500 >assert ;
: test-chorus-leaves-lows   plain!  100 p-chorus set  81 127 synth-on 8192 skip 8192 record  8192 differ
  plain!  100 p-chorus set  24 127 synth-on 8192 skip 8192 record  8192 differ 3 * >assert ;
: test-reverb-tail   plain!  100 p-reverb set  20 p-length set   60 127 synth-on 8192 skip  60 synth-off
  22050 skip  4096 record  rec-l 4096 peak 20 >assert   8192 differ 20 >assert   synth-active? 0<> -1 =assert ;
: test-reverb-ends   plain!  100 p-reverb set  60 127 synth-on 8192 skip  60 synth-off
  synth-rate 3 * skip  4096 record  rec-l 4096 peak 12 <assert   synth-active? 0 =assert ;
: test-long-reverb-holds   plain!  100 p-reverb set  100 p-length set  100 p-clarity set
  8 0 do 48 i 3 * + 127 synth-on loop   synth-rate 4 * skip  8192 record  rec-l 8192 peak 32768 <assert ;
: held ( tenths -- peak )   \ a chord held 3 seconds in a room of that length
  plain!  100 p-reverb set  p-length set
  3 0 do 48 i 5 * + 70 synth-on loop   synth-rate 3 * skip  8192 record  rec-l 8192 peak ;
: test-long-reverb-not-louder   100 held  25 held 3 * 2/ <assert ;
: test-knee   16000 knee 16000 =assert   1000000 knee 32768 <assert   -1000000 knee -32768 >assert
  20000 knee 19000 >assert ;
: test-dry-switch   plain!  100 p-reverb set 100 p-chorus set  0 to synth-effects
  60 127 synth-on  8192 record  8192 differ 0 =assert   -1 to synth-effects ;
: test-eight-voices   plain!  10 0 do 50 i + 100 synth-on loop   synth-voices 8 =assert ;
: test-same-note-once   plain!  60 100 synth-on 60 100 synth-on   synth-voices 1 =assert ;
: test-pedal   plain!  -1 synth-pedal  60 100 synth-on 1024 skip  60 synth-off 22050 skip  synth-voices 1 =assert
  0 synth-pedal  22050 skip  synth-voices 0 =assert ;
: test-resonance-holds   plain!  0 p-wave set 100 p-reson set 100 p-cutoff set 60 p-sweep set
  96 127 synth-on  8192 skip 8192 record  rec-l 8192 peak 32768 <assert ;
: tune-peak ( -- max )   0  begin tune-playing? while  4096 record  rec-l 4096 peak max  rec-r 4096 peak max  repeat ;
: test-tune   synth-reset  tune-start  tune-peak dup 3000 >assert 32767 <assert   tune-stop ;

\ run-tests would leave without the last line that `make test-ports` reads
reset-test-counters  ' count-test for-tests  ' run-test for-tests  show-test-results
tests-passed @ tests-found @ = [if] .( PASS synth) cr [else] .( FAIL synth) cr [then]
bye

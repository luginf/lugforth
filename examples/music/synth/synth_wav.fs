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

\ Writes the piece of tune.fs into two files you can compare, with headphones:
\   lugforth examples/music/synth/synth_wav.fs
\ synth_dry.wav without the effects, synth_wide.wav with the chorus and the reverb.

include engine.fs
include tune.fs
include ../ym2612/wav.fs

: clip ( n -- n )   32767 min -32768 max ;
: write-tune ( a n -- )
  synth-rate wav-open  synth-reset  tune-start
  begin tune-playing? while  blk 0 do synth-sample clip swap clip swap wav-frame loop  repeat
  wav-close ;
: both ( -- )
  0 to synth-effects   s" synth_dry.wav" write-tune   ." synth_dry.wav" cr
  -1 to synth-effects  s" synth_wide.wav" write-tune  ." synth_wide.wav" cr ;
both bye

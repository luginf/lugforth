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

\ The same register script, run by the Forth emulator (ym2612.fs, on the PC) and by the C chip of
\ the Pico (ports/pico/ym.h, words of ports/pico/ym.fs, in the simulator out/pico-sim): the
\ lines printed ("hash ...") must be the same. Run by tools/ym_pico_test.sh.
\   lugforth examples/music/ym2612/ym2612.fs examples/music/ym2612/ym_pico_tests.fs -e bye
\   out/pico-sim/lugforth_pico_sim < ym_pico_stdin.fs       (the script ends with the same hashes)
\ On the Pico, pico-ym is said first, and the rate is the native one of the chip (0 ym-hz !) so that the samples can be compared.

decimal
create p48
  0 c, 1 c, 20 c, 0 c, 31 c, 0 c, 4 c, 2 c, 3 c, 4 c, 0 c,
  3 c, 2 c, 30 c, 1 c, 25 c, 1 c, 6 c, 3 c, 5 c, 6 c, 0 c,
  0 c, 1 c, 12 c, 0 c, 28 c, 0 c, 8 c, 4 c, 4 c, 5 c, 8 c,
  0 c, 1 c,  2 c, 0 c, 31 c, 1 c, 5 c, 2 c, 2 c, 7 c, 0 c,
  4 c, 5 c, 2 c, 3 c,
create fbuf  4000 4 * allot
variable hh
: step ( n tag -- )   swap 2000 min dup >r  fbuf swap ym-render
   0 hh !   fbuf r> 4 * over + swap do  i c@  hh @ 31 * + $ffffff and hh !  loop
   ." hash " . hh @ . cr ;
: go
   ym-reset
   6 0 do  p48 i ym-patch  i 40 i 5 * + ym-note!  loop
   0 ym-on  1 ym-on  2 ym-on
   2000 1 step
   3 ym-on  4 ym-on  5 ym-on
   2000 2 step
   15 $22 ym! 0 ym-off 2000 3 step
   1 ym-off  $c0 $b4 ym!  2000 4 step
   $80 $2b ym!  $55 $2a ym!  2000 5 step
   0 $2b ym!  3 ym-off  4 ym-off  5 ym-off  2000 6 step ;
go

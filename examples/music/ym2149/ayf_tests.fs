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

\ Tests of the .ay player (ayf.fs): two small .ay files made here (Z80 code that sets a tone on
\ channel A, the second with an INTERRUPT routine that counts frames into register 2), played, and
\ the registers and the pitch checked. The real files were compared register by register with the
\ YM files of the same songs (0 differences in 3120, 8320 and 5920 frames), see FEATURES.md.
\   lugforth examples/music/ym2149/ayf_tests.fs      (the last line says PASS or FAIL)

include ayf.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;

: hexval ( c -- n ) dup [char] A >= if $20 or [char] a - 10 + else [char] 0 - then ;
create buf 512 allot   variable bn   variable hn
: poke ( a n -- )   \ hex bytes into buf
   -1 hn !
   0 ?do
      dup i + c@ dup bl = if drop else
         hexval hn @ 0< if hn ! else hn @ 4 lshift or buf bn @ + c!  1 bn +!  -1 hn ! then
      then
   loop drop ;
: put-file ( a n -- )   s" /tmp/claude/ayf_test.ay" w/o create-file throw >r  r@ write-file throw  r> close-file throw ;
: make-ay ( a n -- )   poke  buf bn @ put-file ;

: a-file   0 bn !
   s" 5A 58 41 59 45 4D 55 4C 00 00 00 00 00 0C 00 0C 00 00 00 02 00 07 00 08 54 00 00 6E 00 00" poke
   s" 00 01 02 03 00 64 00 00 00 00 00 06 00 0A 00 00 C0 00 80 00 00 00 80 00 00 39 00 04 00 00" poke
   s" 01 FD FF 3E 00 ED 79 01 FD BF 3E 1C ED 79 01 FD FF 3E 01 ED 79 01 FD BF 3E 01 ED 79 01 FD" poke
   s" FF 3E 07 ED 79 01 FD BF 3E 3E ED 79 01 FD FF 3E 08 ED 79 01 FD BF 3E 0F ED 79 C9" poke
   buf bn @ put-file ;
: b-file   0 bn !
   s" 5A 58 41 59 45 4D 55 4C 00 00 00 00 00 0C 00 0C 00 00 00 02 00 07 00 08 54 00 00 6E 00 00" poke
   s" 00 01 02 03 00 64 00 00 00 00 00 06 00 0A 00 00 C0 00 80 00 80 39 80 00 00 4D 00 04 00 00" poke
   s" 01 FD FF 3E 00 ED 79 01 FD BF 3E 1C ED 79 01 FD FF 3E 01 ED 79 01 FD BF 3E 01 ED 79 01 FD" poke
   s" FF 3E 07 ED 79 01 FD BF 3E 3E ED 79 01 FD FF 3E 08 ED 79 01 FD BF 3E 0F ED 79 C9 01 FD FF" poke
   s" 3E 02 ED 79 01 FD BF 3A 00 81 3C 32 00 81 ED 79 C9" poke
   buf bn @ put-file ;

create wavbuf 200000 allot   variable wlen
: s16 ( addr -- n )   dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: left@ ( i -- n )   4 * 44 + wavbuf + s16 ;
variable cfrom
: crossings ( from frames -- c )   swap cfrom !  0 swap 0 ?do  cfrom @ i + 1- left@ 0<  cfrom @ i + left@ 0< <> if 1+ then  loop ;

: load-test ( -- )   s" /tmp/claude/ayf_test.ay" ayf-load ;
: t-tone
   a-file load-test ayf-start
   0 ay-reg + c@ $1c =  1 ay-reg + c@ 1 = and  8 ay-reg + c@ 15 = and  7 ay-reg + c@ $3e = and
                                                  s" INIT wrote the registers through OUT (C),A" check
   ayf-nsongs @ 1 =  ayf-frames 100 = and          s" one song of 100 frames" check
   s" ayf-wav /tmp/claude/ayf_test.ay /tmp/claude/ayf_test.wav" evaluate
   s" /tmp/claude/ayf_test.wav" r/o open-file throw >r
   wavbuf 200000 r@ read-file throw wlen !  r> close-file throw
   wlen @ 170000 >                                s" two seconds of sound" check
   22050 22050 crossings 385 396 within           s" the tone is 1773400 / 16 / 284 = 390 Hz" check ;
: t-int
   b-file load-test ayf-start
   2 ay-reg + c@ 0=                                s" register 2 is 0 after INIT" check
   5 0 do z-int drop 200000 ayf-run loop
   2 ay-reg + c@ 5 =                               s" five interrupts: the INTERRUPT routine counted 5" check
   z-pc@ 6 =                                       s" and the CPU is back at the HALT" check ;
: t-bad
   s" /tmp/claude/ayf_test.ay" w/o create-file throw >r s" not an ay file" r@ write-file throw r> close-file throw
   ['] load-test catch 0<>                         s" a file that is not .ay is refused" check ;

: c-file   0 bn !
   s" 5A 58 41 59 45 4D 55 4C 00 00 00 00 00 0C 00 0C 00 00 00 02 00 07 00 08 54 00 00 6E 00 00" poke
   s" 00 01 02 03 00 03 00 00 00 00 00 06 00 0A 00 00 C0 00 80 00 00 00 80 00 00 11 00 04 00 00" poke
   s" 3E 10 D3 FE 06 64 10 FE AF D3 FE 06 64 10 FE 18 EF" poke
   buf bn @ put-file ;
: t-beeper
   c-file load-test  3000000 0 drop
   2 ayf-limit !
   s" ayf-wav /tmp/claude/ayf_test.ay /tmp/claude/ayf_test.wav" evaluate  0 ayf-limit !
   ayf-free @                                      s" INIT does not return: the program runs as it is" check
   s" /tmp/claude/ayf_test.wav" r/o open-file throw >r
   wavbuf 200000 r@ read-file throw wlen !  r> close-file throw
   wlen @ 170000 >                                 s" two seconds of sound" check
   22050 22050 crossings 1305 1337 within          s" a loop of 2649 T-states: 3500000 / 2649 = 1321 Hz" check ;

s" mkdir -p /tmp/claude" system
t-tone t-int t-bad t-beeper
fails @ 0= [if] .( PASS ayf) cr [else] .( FAIL ayf) cr [then]
bye

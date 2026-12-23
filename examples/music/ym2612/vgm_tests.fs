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

\ Tests of the VGM player and of the SN76489: a VGM file is made here, played into a WAV file,
\ and the pitch of the WAV is counted. Plain standard Forth.
\   lugforth -e "include examples/music/ym2612/vgm_tests.fs"
\ The last line says PASS or FAIL. The files go to /tmp/claude/.

include vgm.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;

create vf 4096 allot   variable vn
: b, ( b -- )   vf vn @ + c!  1 vn +! ;
: w16, ( n -- )   dup $ff and b,  8 rshift $ff and b, ;
: w32, ( n -- )   dup $ffff and w16,  16 rshift w16, ;
: vgm-start ( -- )
   0 vn !
   $206d6756 w32,  0 w32,  $150 w32,  3579545 w32,                       \ Vgm, eof, version, SN76489
   0 w32,  0 w32,  22050 w32,                                             \ YM2413, GD3, total samples at $18
   0 w32,  0 w32,  0 w32,  0 w32,                                         \ loop, loop length, rate, flags
   7670454 w32,  0 w32,  $0c w32,                                         \ YM2612 at $2c, YM2151, data at $34 + $0c
   0 w32,  0 w32,                                                         \ up to $40
   ;
: ymw, ( reg val -- )   swap $52 b, b, b, ;
: pw, ( v -- )   $50 b, b, ;
: vgm-end ( -- )   $61 b, 22050 w16, $66 b, ;
: vgm-save ( a n -- )
   w/o create-file throw >r  vf vn @ r@ write-file throw  r> close-file throw ;

\ the YM2612: A4 on channel 1 with algorithm 7, only operator 4 heard
: vgm-ym ( -- )
   vgm-start
   $b0 $07 ymw,   $b4 $c0 ymw,
   $40 127 ymw,  $48 127 ymw,  $44 127 ymw,  $4c 0 ymw,
   $5c 31 ymw,   $8c 15 ymw,   $3c 1 ymw,
   440000 ym-fnum-block                       ( fnum block )
   3 lshift over 8 rshift or  $a4 swap ymw,   $ff and $a0 swap ymw,
   $28 $f0 ymw,
   vgm-end ;
\ the PSG: 440 Hz on channel 0 (the divider is 3579545 / 32 / 440 = 254)
: vgm-psg ( -- )
   vgm-start
   $8e pw,  $0f pw,  $90 pw,
   vgm-end ;

create wavbuf 600000 allot   variable wlen
: wav-read ( a n -- )
   r/o open-file throw >r  wavbuf 600000 r@ read-file throw wlen !  r> close-file throw ;
: wsample ( i -- n )   4 * 44 + wavbuf + dup c@ swap 1+ c@ 8 lshift or  dup 32767 > if 65536 - then ;
: wcrossings ( -- n )   wlen @ 44 - 4 /  0 swap 1 ?do  i 1- wsample 0< i wsample 0< <> if 1+ then  loop ;
: wpeak ( -- n )   0  wlen @ 44 - 4 / 0 do i wsample abs max loop ;

: play ( -- )   s" vgm-wav /tmp/claude/ym_test.vgm /tmp/claude/ym_test.wav" evaluate  s" /tmp/claude/ym_test.wav" wav-read ;

: t-ym
   s" /tmp/claude" 2drop
   vgm-ym  s" /tmp/claude/ym_test.vgm" vgm-save
   play
   wcrossings 428 452 within   s" a VGM with the YM2612: A4 (half a second = 440 crossings)" check
   wpeak 4000 >   s" the YM2612 is heard" check ;
: t-psg
   vgm-psg  s" /tmp/claude/ym_test.vgm" vgm-save
   play
   wcrossings 420 460 within   s" a VGM with the SN76489: 440 Hz" check
   wpeak 500 > wpeak 2000 < and   s" the PSG is heard, quieter than the FM" check ;

: run-tests ( -- )
   0 fails !  t-ym  t-psg
   fails @ 0= if ." PASS vgm" else ." FAIL vgm: " fails @ . then cr ;
run-tests
bye

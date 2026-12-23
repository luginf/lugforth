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

\ A player of PSID / RSID files (Commodore 64 music): the file is a 6502 program, loaded where it says,
\ INIT is called with the song number in A, then PLAY once a frame (or the IRQ vector when PLAY is 0).
\ The 6502 is mos6502.fs, the chip sid.fs; the writes to the chip are stamped in cycles and rendered
\ in step with the program (so the fast tricks of the players, the vibrato and the arpeggios, are kept).
\   lugforth -e "include examples/music/sid/psid.fs" -e "psid-info song.sid" -e bye
\   lugforth -e "include examples/music/sid/psid.fs" -e "psid-wav song.sid song.wav" -e bye
\ (n psid-song ! chooses a song, n psid-limit ! the length in seconds, default 60.)
\ Not done: the real RSID files (they need a whole C64: CIA, VIC), the digis that play samples through the
\ volume register, the analog waveform tables and the 6581 filter curve (the cutoff is linear here).

[undefined] mm-mem [if] include mos6502.fs [then]
[undefined] sid-reset [if] include sid.fs [then]
[undefined] wav-open [if] include ../ym2612/wav.fs [then]

variable ps-a   variable ps-len
variable ps-load   variable ps-init   variable ps-play   variable ps-songs   variable ps-first
variable ps-speed   variable ps-flags   variable ps-clock   variable ps-fps
variable psid-song   -1 psid-song !
variable psid-limit   60 psid-limit !
variable ps-latch      \ the CIA 1 timer A latch the INIT wrote (a play rate), 0 if none
variable ps-rate   44100 ps-rate !
variable ps-rem

: pb ( off -- b )   dup ps-len @ < over 0 >= and if ps-a @ + c@ else drop 0 then ;
: pb16 ( off -- n )   dup pb 8 lshift swap 1+ pb or ;
: pstr ( off -- )   32 0 do dup i + pb dup 0= if drop leave then emit loop drop ;

: ps-slurp ( a n -- addr len )
   r/o open-file throw >r
   r@ file-size throw drop dup allocate throw swap 2dup r@ read-file throw drop
   r> close-file throw ;

: psid-load ( a n -- )
   ps-slurp ps-len ! ps-a !
   0 pb [char] P = 1 pb [char] S = and 2 pb [char] I = and 3 pb [char] D = and
   0 pb [char] R = 1 pb [char] S = and 2 pb [char] I = and 3 pb [char] D = and or
   0= if ." not a PSID or RSID file" cr -1 throw then
   8 pb16 ps-load !  10 pb16 ps-init !  12 pb16 ps-play !
   14 pb16 ps-songs !  16 pb16 ps-first !
   18 pb16 16 lshift 20 pb16 or ps-speed !
   4 pb16 2 >= if $76 pb16 else 0 then ps-flags !
   ps-flags @ 2 rshift 3 and 2 = if 1022730 else 985248 then ps-clock !   \ NTSC or PAL (PAL by default)
   ps-flags @ 2 rshift 3 and 2 = if 60 else 50 then ps-fps !
   ps-flags @ 4 rshift 3 and 2 = if 2 else 1 then sid-model ! ;

: psid-info ( "in.sid" -- )
   parse-name dup 0= if 2drop ." usage: psid-info song.sid    psid-wav song.sid song.wav" cr exit then
   psid-load
   0 pb [char] R = if ." RSID (a whole C64 is needed: may not play)" else ." PSID" then
   ."  v" 4 pb16 . ." , " ps-songs @ . ." song(s), the first to play is " ps-first @ . cr
   ." Title: " $16 pstr cr   ." Author: " $36 pstr cr   ." Released: " $56 pstr cr
   ." load $" ps-load @ hex . decimal ." init $" ps-init @ hex . decimal ." play $" ps-play @ hex . decimal
   ps-clock @ 1022730 = if ." (NTSC)" else ." (PAL)" then
   ." , sid model " ps-flags @ 4 rshift 3 and . cr ;

\ ---- the memory of the 6502 ----
: ps-data ( -- addr len )                  \ the program: what follows the header
   6 pb16 dup ps-len @ swap - swap ps-a @ + swap ;
: ps-place ( -- )
   mm-mem 65536 0 fill
   ps-data  ps-load @ 0= if
      over c@ 2 pick 1+ c@ 8 lshift or ps-load !  2 - swap 2 + swap     \ the load address is the first two bytes
      ps-load @ over + 65536 > if 65536 ps-load @ - nip then
   then
   ps-load @ mm-mem + swap move
   $37 1 mm!  $2f 0 mm!
   $40 $ea31 mm!  $40 $ea81 mm!  $40 $ea7e mm!   $40 $ff48 mm! ;      \ RTI where a KERNAL return would be

\ ---- the stamped writes to the chip ----
2048 constant ev-max
create ev-t ev-max cells allot   create ev-r ev-max cells allot   create ev-b ev-max cells allot
variable ev-n   variable ev-live   variable ev-k
: ev-add ( b reg -- )
   ev-n @ ev-max >= if 2drop exit then
   ev-n @ cells >r  ev-r r@ + !  ev-b r@ + !  m6t @ ev-t r> + !  1 ev-n +! ;
: ps-out ( b addr -- )
   dup $d400 $d800 within if
      $1f and  ev-live @ if ev-add else sid-w then
   else
      dup $dc04 = if over ps-latch @ $ff00 and or ps-latch ! then
      dup $dc05 = if over 8 lshift ps-latch @ $ff and or ps-latch ! then
      2drop
   then ;
' ps-out is m6-out

\ ---- one song ----
variable ps-target   variable ps-irq   variable ps-vec   variable ps-cyc   variable ps-cia
: psid-start ( n -- )                  \ song n, from 0
   ps-place  sid-reset  m6-reset  0 ps-latch !  0 ev-live !  0 ev-n !  0 ps-rem !
   dup m6a !
   ps-speed @ over 32 < if over rshift 1 and else drop 0 then ps-cia !  drop
   ps-init @ 0= if ps-load @ ps-init ! then
   3000000 m6-limit !  ps-init @ m6-call drop  120000 m6-limit !
   ps-play @ 0= dup ps-irq !
   if  mm-mem 1 + c@ 3 and 3 = if $0314 mm-mem + dup c@ swap 1+ c@ 8 lshift or
                              else $fffe mm-mem + dup c@ swap 1+ c@ 8 lshift or then ps-vec !
   else  ps-play @ ps-vec !  then
   ps-cia @ if  ps-latch @ ?dup 0= if ps-clock @ 60 / then
   else ps-clock @ ps-fps @ / then  ps-cyc ! ;

: ps-osc3 ( -- )     \ what a program can read of voice 3 ($d41b $d41c)
   2 wave 4 rshift  $d41b mm-mem + c!   v-env 2 [v] @  $d41c mm-mem + c! ;

: psid-run ( -- cycles )          \ the program for one frame: the writes to the chip are stamped
   1 ev-live !  0 ev-n !  0 m6t !  ps-osc3
   ps-irq @ if ps-vec @ m6-call-irq else ps-vec @ m6-call then drop
   m6t @ ps-cyc @ max ;

: psid-render ( cycles xt -- )        \ the samples of that frame, each one to xt ( left right -- )
   ps-rem @ 2 pick ps-rate @ * + ps-clock @ /mod  swap ps-rem !       ( cycles xt n )
   0 { cyc xt n cur }  0 ev-k !
   n 0 ?do
      i 1+ cyc * n /  ps-target !
      begin  ev-k @ ev-n @ <  if ev-k @ cells ev-t + @ ps-target @ < else 0 then  while
         ev-k @ dup ev-b swap cells + @ swap ev-r swap cells + @ sid-w  1 ev-k +!
      repeat
      ps-target @ cur - sid-step  ps-target @ to cur
      sid-out dup xt execute
   loop
   begin ev-k @ ev-n @ < while                                   \ the writes at the very end of the frame
      ev-k @ dup ev-b swap cells + @ swap ev-r swap cells + @ sid-w  1 ev-k +!
   repeat ;

variable ps-in   variable ps-inn   variable ps-out-n   create ps-inb 256 allot   create ps-outb 256 allot
: psid-wav ( "in.sid" "out.wav" -- )
   parse-name dup 0= if 2drop ." usage: psid-wav song.sid song.wav    (n psid-song ! for another song, n psid-limit ! seconds)" cr exit then
   dup ps-inn !  ps-inb swap move
   parse-name dup 0= if 2drop ." usage: psid-wav song.sid song.wav" cr exit then
   dup ps-out-n !  ps-outb swap move
   ps-inb ps-inn @ psid-load
   psid-song @ 0< if ps-first @ 1- 0 max else psid-song @ then  psid-start
   ps-outb ps-out-n @ ps-rate @ wav-open
   psid-limit @ ps-rate @ * 0 { tot dn }
   begin  dn tot <  while
      psid-run ['] wav-frame psid-render
      ps-cyc @ ps-rate @ * ps-clock @ / dn + to dn
   repeat
   wav-close
   ." wrote " ps-outb ps-out-n @ type cr ;

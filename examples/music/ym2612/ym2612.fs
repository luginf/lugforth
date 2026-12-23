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

\ An emulator of the Yamaha YM2612 (OPN2, the FM chip of the Sega Mega Drive): six channels of
\ four operators, the LFO, the SSG-EG, the two timers, the DAC of channel 6. Written from the
\ public descriptions of the chip (register map, structure of the phase and envelope
\ generators, the usual tables), not from the code of another emulator; the two tables of
\ sines and exponentials come from their formulas, given below. It is close to the chip, it is
\ not claimed to be bit for bit: the vibrato and tremolo of the LFO follow the documented
\ depths, not the table of the chip, and nothing was compared with a real chip. Standard
\ Forth only: it runs under lugforth, lugforth-mini and gforth. Every word begins with ym-.
\
\   ym-reset                              the chip at rest (clock 7670453 Hz, NTSC Mega Drive)
\   ( value reg ) ym!    ( value reg ) ym2!    write a register of the first / second part
\   ym-step ( -- left right )             one sample, signed 16 bits (53267 a second)
\   ym-render ( addr n -- )               n frames, left then right, 16 bits little endian
\   ym-patch ( addr channel -- )          a whole sound, see below
\   ym-note! ( channel midi-note -- )     the pitch;   ym-on ym-off ( channel -- )  the key
\ The mix is the sum of the six channels; the DAC takes the place of channel 6 when enabled.

decimal

( ---- A quarter of a sine as an attenuation, and the exponential ---- )
\ ym-logsin[i] = round(-log2(sin((2i+1) pi / 1024)) * 256),     i = 0..255
\ ym-exp[i]    = round((2^((255-i)/256) - 1) * 1024)
create ym-logsin
  2137 , 1731 , 1543 , 1419 , 1326 , 1252 , 1190 , 1137 , 1091 , 1050 , 1013 , 979 , 949 , 920 , 894 , 869 ,
  846 , 825 , 804 , 785 , 767 , 749 , 732 , 717 , 701 , 687 , 672 , 659 , 646 , 633 , 621 , 609 ,
  598 , 587 , 576 , 566 , 556 , 546 , 536 , 527 , 518 , 509 , 501 , 492 , 484 , 476 , 468 , 461 ,
  453 , 446 , 439 , 432 , 425 , 418 , 411 , 405 , 399 , 392 , 386 , 380 , 375 , 369 , 363 , 358 ,
  352 , 347 , 341 , 336 , 331 , 326 , 321 , 316 , 311 , 307 , 302 , 297 , 293 , 289 , 284 , 280 ,
  276 , 271 , 267 , 263 , 259 , 255 , 251 , 248 , 244 , 240 , 236 , 233 , 229 , 226 , 222 , 219 ,
  215 , 212 , 209 , 205 , 202 , 199 , 196 , 193 , 190 , 187 , 184 , 181 , 178 , 175 , 172 , 169 ,
  167 , 164 , 161 , 159 , 156 , 153 , 151 , 148 , 146 , 143 , 141 , 138 , 136 , 134 , 131 , 129 ,
  127 , 125 , 122 , 120 , 118 , 116 , 114 , 112 , 110 , 108 , 106 , 104 , 102 , 100 , 98 , 96 ,
  94 , 92 , 91 , 89 , 87 , 85 , 83 , 82 , 80 , 78 , 77 , 75 , 74 , 72 , 70 , 69 ,
  67 , 66 , 64 , 63 , 62 , 60 , 59 , 57 , 56 , 55 , 53 , 52 , 51 , 49 , 48 , 47 ,
  46 , 45 , 43 , 42 , 41 , 40 , 39 , 38 , 37 , 36 , 35 , 34 , 33 , 32 , 31 , 30 ,
  29 , 28 , 27 , 26 , 25 , 24 , 23 , 23 , 22 , 21 , 20 , 20 , 19 , 18 , 17 , 17 ,
  16 , 15 , 15 , 14 , 13 , 13 , 12 , 12 , 11 , 10 , 10 , 9 , 9 , 8 , 8 , 7 ,
  7 , 7 , 6 , 6 , 5 , 5 , 5 , 4 , 4 , 4 , 3 , 3 , 3 , 2 , 2 , 2 ,
  2 , 1 , 1 , 1 , 1 , 1 , 1 , 1 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 ,
create ym-exp
  1018 , 1013 , 1007 , 1002 , 996 , 991 , 986 , 980 , 975 , 969 , 964 , 959 , 953 , 948 , 942 , 937 ,
  932 , 927 , 921 , 916 , 911 , 906 , 900 , 895 , 890 , 885 , 880 , 874 , 869 , 864 , 859 , 854 ,
  849 , 844 , 839 , 834 , 829 , 824 , 819 , 814 , 809 , 804 , 799 , 794 , 789 , 784 , 779 , 774 ,
  770 , 765 , 760 , 755 , 750 , 745 , 741 , 736 , 731 , 726 , 722 , 717 , 712 , 708 , 703 , 698 ,
  693 , 689 , 684 , 680 , 675 , 670 , 666 , 661 , 657 , 652 , 648 , 643 , 639 , 634 , 630 , 625 ,
  621 , 616 , 612 , 607 , 603 , 599 , 594 , 590 , 585 , 581 , 577 , 572 , 568 , 564 , 560 , 555 ,
  551 , 547 , 542 , 538 , 534 , 530 , 526 , 521 , 517 , 513 , 509 , 505 , 501 , 496 , 492 , 488 ,
  484 , 480 , 476 , 472 , 468 , 464 , 460 , 456 , 452 , 448 , 444 , 440 , 436 , 432 , 428 , 424 ,
  420 , 416 , 412 , 409 , 405 , 401 , 397 , 393 , 389 , 385 , 382 , 378 , 374 , 370 , 367 , 363 ,
  359 , 355 , 352 , 348 , 344 , 340 , 337 , 333 , 329 , 326 , 322 , 318 , 315 , 311 , 308 , 304 ,
  300 , 297 , 293 , 290 , 286 , 283 , 279 , 276 , 272 , 268 , 265 , 262 , 258 , 255 , 251 , 248 ,
  244 , 241 , 237 , 234 , 231 , 227 , 224 , 220 , 217 , 214 , 210 , 207 , 204 , 200 , 197 , 194 ,
  190 , 187 , 184 , 181 , 177 , 174 , 171 , 168 , 164 , 161 , 158 , 155 , 152 , 148 , 145 , 142 ,
  139 , 136 , 133 , 130 , 126 , 123 , 120 , 117 , 114 , 111 , 108 , 105 , 102 , 99 , 96 , 93 ,
  90 , 87 , 84 , 81 , 78 , 75 , 72 , 69 , 66 , 63 , 60 , 57 , 54 , 51 , 48 , 45 ,
  42 , 40 , 37 , 34 , 31 , 28 , 25 , 22 , 20 , 17 , 14 , 11 , 8 , 6 , 3 , 0 ,

\ the increments of the envelope: 17 rows of 8 steps (the rate gives the row, and how often)
create ym-inc-table
  0 , 1 , 0 , 1 , 0 , 1 , 0 , 1 ,    0 , 1 , 0 , 1 , 1 , 1 , 0 , 1 ,
  0 , 1 , 1 , 1 , 0 , 1 , 1 , 1 ,    0 , 1 , 1 , 1 , 1 , 1 , 1 , 1 ,
  1 , 1 , 1 , 1 , 1 , 1 , 1 , 1 ,    1 , 1 , 1 , 2 , 1 , 1 , 1 , 2 ,
  1 , 2 , 1 , 2 , 1 , 2 , 1 , 2 ,    1 , 2 , 2 , 2 , 1 , 2 , 2 , 2 ,
  2 , 2 , 2 , 2 , 2 , 2 , 2 , 2 ,    2 , 2 , 2 , 4 , 2 , 2 , 2 , 4 ,
  2 , 4 , 2 , 4 , 2 , 4 , 2 , 4 ,    2 , 4 , 4 , 4 , 2 , 4 , 4 , 4 ,
  4 , 4 , 4 , 4 , 4 , 4 , 4 , 4 ,    4 , 4 , 4 , 8 , 4 , 4 , 4 , 8 ,
  4 , 8 , 4 , 8 , 4 , 8 , 4 , 8 ,    4 , 8 , 8 , 8 , 4 , 8 , 8 , 8 ,
  8 , 8 , 8 , 8 , 8 , 8 , 8 , 8 ,
\ the detune: 4 lines of 32 (by key code), in steps of the phase
create ym-dt-table
  0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 ,
  0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 ,
  0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 1 , 1 , 1 , 1 , 2 , 2 , 2 , 2 ,
  2 , 3 , 3 , 3 , 4 , 4 , 4 , 5 , 5 , 6 , 6 , 7 , 8 , 8 , 8 , 8 ,
  1 , 1 , 1 , 1 , 2 , 2 , 2 , 2 , 2 , 3 , 3 , 3 , 4 , 4 , 4 , 5 ,
  5 , 6 , 6 , 7 , 8 , 8 , 9 , 10 , 11 , 12 , 13 , 14 , 16 , 16 , 16 , 16 ,
  2 , 2 , 2 , 2 , 2 , 3 , 3 , 3 , 4 , 4 , 4 , 5 , 5 , 6 , 6 , 7 ,
  8 , 8 , 9 , 10 , 11 , 12 , 13 , 14 , 16 , 17 , 19 , 20 , 22 , 22 , 22 , 22 ,
\ the LFO: samples for one of its 128 steps; the depth of the vibrato (2^(cents/1200) - 1) * 65536
create ym-lfo-period   105 , 75 , 69 , 65 , 60 , 43 , 9 , 6 ,
create ym-pm-depth     0 , 129 , 254 , 380 , 532 , 762 , 1532 , 3099 ,
create ym-am-shift     8 , 3 , 1 , 0 ,                \ the tremolo: 0, 1.4, 5.9, 11.8 dB
create ym-slot-of      0 , 2 , 1 , 3 ,                \ the registers go by operators 1, 3, 2, 4
create ym-k3           1 , 2 , 0 ,                    \ channel 3 mode: operator 1, 2, 3 -> registers A9 AA A8

( ---- The state: arrays of cells, o = channel * 4 + operator, c = channel ---- )
: ym-array ( n -- ) create cells allot  does> ( i -- a ) swap cells + ;
24 ym-array ym-dt     24 ym-array ym-mul    24 ym-array ym-tl     24 ym-array ym-rs
24 ym-array ym-ar     24 ym-array ym-am     24 ym-array ym-d1r    24 ym-array ym-d2r
24 ym-array ym-sl     24 ym-array ym-rr     24 ym-array ym-ssg
24 ym-array ym-phase  24 ym-array ym-pinc   24 ym-array ym-env    24 ym-array ym-state
24 ym-array ym-kon    24 ym-array ym-inv    24 ym-array ym-kc     24 ym-array ym-out
 6 ym-array ym-fnum    6 ym-array ym-block   6 ym-array ym-fb      6 ym-array ym-alg
 6 ym-array ym-ams     6 ym-array ym-fms     6 ym-array ym-left    6 ym-array ym-right
 6 ym-array ym-fb0     6 ym-array ym-fb1
 3 ym-array ym-fnum3   3 ym-array ym-block3
variable ym-clock   7670453 ym-clock !
variable ym-lfo-on   variable ym-lfo-freq   variable ym-lfo-cnt   variable ym-lfo-sub
variable ym-pmv      variable ym-amb
variable ym-eg-cnt   variable ym-eg-sub
variable ym-mode     variable ym-dac-on   variable ym-dac
variable ym-ta   variable ym-tb   variable ym-ta-cnt   variable ym-tb-cnt   variable ym-tb-sub
variable ym-tctl     variable ym-status   variable ym-csm-off
variable ym-lat      variable ym-lat3
: ym-rate ( -- hz )   ym-clock @ 144 / ;
\ the states of an operator: 0 attack, 1 decay, 2 sustain, 3 release, 4 held (SSG-EG)

( ---- The frequency: the step of the phase of an operator, made when something changes ---- )
variable ym-fn   variable ym-bl   variable ym-o   variable ym-v   variable ym-kb   variable ym-kn4
: ym-bit ( n i -- b )   rshift 1 and ;
: ym-key-code ( fnum block -- kc )
   2 lshift ym-kb !   dup 10 ym-bit ym-kn4 !
   dup 9 ym-bit  over 8 ym-bit  rot 7 ym-bit       ( b9 b8 b7 )
   ym-kn4 @ if or or else and and then
   ym-kn4 @ 1 lshift or  ym-kb @ or ;
: ym-vibrato ( fnum c -- delta )                   \ the LFO bends the frequency number
   ym-fms @ cells ym-pm-depth + @ *  ym-pmv @ *
   dup 0< >r abs 2097152 / r> if negate then ;
: ym-inc! ( o -- )
   ym-o !
   ym-o @ 2 rshift  dup 2 =  ym-mode @ $c0 and 0<> and  ym-o @ 3 and 3 <> and if
      drop ym-o @ 3 and cells ym-k3 + @  dup ym-fnum3 @  swap ym-block3 @
   else  dup ym-fnum @  swap ym-block @  then
   ym-bl !  ym-fn !
   ym-fn @ ym-bl @ ym-key-code  dup ym-o @ ym-kc !   ( kc )
   ym-fn @
   ym-lfo-on @ if
      ym-o @ 2 rshift dup ym-fms @ if  ym-fn @ swap ym-vibrato +  else drop then
   then
   ym-bl @ lshift 1 rshift                          ( kc inc )
   swap 31 min  ym-o @ ym-dt @ 3 and 32 * +  cells ym-dt-table + @
   ym-o @ ym-dt @ 4 and if negate then
   + $1ffff and
   ym-o @ ym-mul @ ?dup if * else 1 rshift then
   ym-o @ ym-pinc ! ;
: ym-incs ( c -- )   4 * 4 0 do dup i + ym-inc! loop drop ;
: ym-all-incs ( -- )   6 0 do i ym-incs loop ;

( ---- The envelope ---- )
: ym-rate6 ( o -- rate )   \ the rate of the present state, with the scaling by the key
   >r r@ ym-state @
   dup 0 = if drop r@ ym-ar @ else
   dup 1 = if drop r@ ym-d1r @ else
   dup 2 = if drop r@ ym-d2r @ else
   drop r@ ym-rr @ 2* 1+ then then then
   ?dup 0= if r> drop 0 exit then
   2*  r@ ym-kc @  3 r@ ym-rs @ -  rshift +  63 min  r> drop ;
: ym-shift ( rate -- s )   2 rshift 11 swap - 0 max ;
: ym-row ( rate -- row )
   dup 2 rshift dup 12 < if drop 3 and exit then
   dup 15 = if 2drop 16 exit then
   4 * -44 + swap 3 and + ;
: ym-eg-inc ( rate -- inc )   \ what to add at this tick of the envelope
   dup 0= if exit then
   dup ym-shift                                      ( r s )
   1 over lshift 1- ym-eg-cnt @ and if 2drop 0 exit then
   ym-eg-cnt @ swap rshift 7 and                     ( r idx )
   swap ym-row 8 * + cells ym-inc-table + @ ;
: ym-sl-env ( sl -- n )   dup 15 = if drop 992 else 5 lshift then ;
: ym-attack ( o -- )
   dup ym-rate6 dup 62 < if
      ym-eg-inc  over ym-env @  dup invert rot * 2/ 2/ 2/ 2/ +
      0 max  over ym-env !
   else drop 0 over ym-env ! then
   dup ym-env @ 0= if 1 swap ym-state ! else drop then ;
: ym-down ( o -- )   \ decay, sustain, release: the attenuation grows
   dup ym-rate6 ym-eg-inc  over ym-env @ +  1023 min  swap ym-env ! ;
: ym-ssg-check ( o -- )   \ the SSG-EG: at the bottom, loop or hold
   dup ym-ssg @ 8 and 0= if drop exit then
   dup ym-state @ 3 >= if drop exit then
   dup ym-env @ $200 < if drop exit then
   dup ym-ssg @ 1 and if                              \ hold: loud when the attack bit and the alternate bit differ
      dup ym-ssg @ dup 2 and 1 rshift swap 4 and 2 rshift xor
      if 0 else 1023 then  over ym-env !   4 swap ym-state !
   else
      dup ym-ssg @ 2 and if  dup ym-inv @ 1 xor over ym-inv !  else  0 over ym-phase !  then
      0 over ym-env !   1 swap ym-state !
   then ;
: ym-eg-op ( o -- )
   dup ym-state @ case
      0 of dup ym-attack endof
      1 of dup ym-down  dup ym-env @ over ym-sl @ ym-sl-env >= if 2 over ym-state ! then endof
      2 of dup ym-down endof
      3 of dup ym-down endof
   endcase
   ym-ssg-check ;
: ym-eg-tick ( -- )
   1 ym-eg-sub +!  ym-eg-sub @ 3 < if exit then
   0 ym-eg-sub !   ym-eg-cnt @ 1+ $fff and ym-eg-cnt !
   24 0 do i ym-eg-op loop ;

( ---- The keys ---- )
: ym-key-on ( o -- )
   dup ym-kon @ if drop exit then
   1 over ym-kon !  0 over ym-phase !  0 over ym-state !
   dup ym-ssg @ 2 rshift 1 and  swap ym-inv ! ;
: ym-key-off ( o -- )
   dup ym-kon @ 0= if drop exit then
   0 over ym-kon !
   dup ym-state @ 3 < if
      dup ym-ssg @ 8 and if
         dup ym-inv @ if  $200 over ym-env @ - $3ff and over ym-env !  0 over ym-inv !  then
      then
   then
   dup ym-state @ 3 <> if 3 swap ym-state ! else drop then ;
: ym-key! ( mask c -- )   \ bits 0..3: operators 1..4
   4 * 4 0 do
      over 1 i lshift and if dup i + ym-key-on else dup i + ym-key-off then
   loop 2drop ;

( ---- The LFO ---- )
: ym-lfo-step ( -- )
   ym-lfo-cnt @ dup 64 and if 63 and else 63 swap 63 and - then 2* ym-amb !
   ym-lfo-cnt @ dup 32 < if else dup 96 < if 64 swap - else 128 - then then ym-pmv !
   ym-all-incs ;
: ym-lfo-tick ( -- )
   ym-lfo-on @ 0= if exit then
   1 ym-lfo-sub +!
   ym-lfo-sub @ ym-lfo-freq @ cells ym-lfo-period + @ < if exit then
   0 ym-lfo-sub !  ym-lfo-cnt @ 1+ 127 and ym-lfo-cnt !  ym-lfo-step ;
: ym-lfo-set ( val -- )
   dup 8 and 0<> ym-lfo-on !  7 and ym-lfo-freq !
   ym-lfo-on @ 0= if 0 ym-lfo-cnt !  0 ym-lfo-sub !  0 ym-pmv !  0 ym-amb !  ym-all-incs then ;

( ---- One operator, one channel ---- )
: ym-att ( o -- att )     \ the total attenuation, 0 = the loudest, 1023 = silent
   >r r@ ym-env @
   r@ ym-ssg @ 8 and if r@ ym-state @ 3 < if r@ ym-inv @ if $200 swap - $3ff and then then then
   r@ ym-tl @ 3 lshift +
   r@ ym-am @ if  ym-amb @  r@ 2 rshift ym-ams @ cells ym-am-shift + @ rshift +  then
   1023 min  r> drop ;
: ym-opv ( o mod -- v )   \ the operator: the phase moved by mod, in 1/1024 turn; v is 14 bits and a sign
   over ym-phase @ 10 rshift + $3ff and             ( o idx )
   dup $200 and >r  $1ff and dup $100 and if invert then $ff and
   cells ym-logsin + @
   swap ym-att 2 lshift +                            ( attenuation, 8 bits of fraction )
   dup $ff and cells ym-exp + @ $400 or 2 lshift  swap 8 rshift rshift
   r> if negate then ;
variable ym-base
: ym-opn ( k mod -- v )   \ operator k of the channel, its output kept for the next sample
   swap ym-base @ + swap  over >r ym-opv  dup r> ym-out ! ;
: ym-opm ( mod k -- v )   swap ym-opn ;
: ym-asr ( n k -- n )   0 ?do 2/ loop ;
variable ym-fb-shift   0 ym-fb-shift !                   \ more feedback when positive
variable ym-mod-shift   1 ym-mod-shift !      \ the modulation is the output of the operator divided by 2^this
: ym-m ( v -- v' )   ym-mod-shift @ ym-asr ;
: ym-alg0 ( o1 -- v )   ym-m 1 ym-opm  ym-m 2 ym-opm  ym-m 3 ym-opm ;
: ym-alg1 ( o1 -- v )   0 1 ym-opm +  ym-m 2 ym-opm  ym-m 3 ym-opm ;
: ym-alg2 ( o1 -- v )   0 1 ym-opm  ym-m 2 ym-opm +  ym-m 3 ym-opm ;
: ym-alg3 ( o1 -- v )   ym-m 1 ym-opm  0 2 ym-opm +  ym-m 3 ym-opm ;
: ym-alg4 ( o1 -- v )   ym-m 1 ym-opm  0 2 ym-opm ym-m 3 ym-opm + ;
: ym-alg5 ( o1 -- v )   dup ym-m 1 ym-opm swap dup ym-m 2 ym-opm swap ym-m 3 ym-opm + + ;
: ym-alg6 ( o1 -- v )   ym-m 1 ym-opm  0 2 ym-opm  0 3 ym-opm + + ;
: ym-alg7 ( o1 -- v )   0 1 ym-opm  0 2 ym-opm  0 3 ym-opm + + + ;
: ym-fm ( c -- v )   \ the channel: operator 1 with its feedback, then the others as the algorithm says
   dup 2 lshift ym-base !  >r
   r@ ym-fb @ ?dup if  10 swap - ym-fb-shift @ -  r@ ym-fb0 @ r@ ym-fb1 @ +  swap ym-asr  else 0 then
   0 swap ym-opn                                     ( o1 )
   r@ ym-fb1 @ r@ ym-fb0 !   dup r@ ym-fb1 !
   r> ym-alg @ case
      0 of ym-alg0 endof   1 of ym-alg1 endof   2 of ym-alg2 endof   3 of ym-alg3 endof
      4 of ym-alg4 endof   5 of ym-alg5 endof   6 of ym-alg6 endof   7 of ym-alg7 endof
   endcase ;
variable ym-silent-flag
: ym-silent? ( c -- f )   \ all four operators released to the end
   4 * 1 ym-silent-flag !
   4 0 do  dup i + dup ym-state @ 3 = swap ym-env @ 1023 >= and 0= if 0 ym-silent-flag ! then  loop
   drop ym-silent-flag @ ;
: ym-advance ( c -- )   \ the phases of its operators, one sample
   4 * 4 0 do dup i + dup ym-pinc @ over ym-phase @ + $fffff and swap ym-phase ! loop drop ;
variable ym-dac-bits   14 ym-dac-bits !        \ 14: ideal; 9: the DAC of the chip
variable ym-ladder     0 ym-ladder !              \ the crossover step of the DAC round zero, in 14 bit units
: ym-dac-out ( v -- v' )
   ym-dac-bits @ 14 < if  14 ym-dac-bits @ -  dup >r ym-asr  r> lshift  then
   ym-ladder @ ?dup if  over 0< if negate then +  then ;
: ym-chan ( c -- v )
   dup 5 = ym-dac-on @ and if drop ym-dac @ 128 - 6 lshift exit then
   dup ym-silent? if drop 0 exit then
   dup ym-fm  swap ym-advance  8191 min -8192 max  ym-dac-out ;

( ---- The timers ---- )
: ym-timers ( -- )
   ym-tctl @ 1 and if
      1 ym-ta-cnt +!
      ym-ta-cnt @ 1024 >= if
         ym-ta @ ym-ta-cnt !
         ym-tctl @ 4 and if ym-status @ 1 or ym-status ! then
         ym-mode @ $c0 and $80 = if $f 2 ym-key!  1 ym-csm-off ! then
      then
   then
   ym-tctl @ 2 and if
      1 ym-tb-sub +!
      ym-tb-sub @ 16 >= if
         0 ym-tb-sub !  1 ym-tb-cnt +!
         ym-tb-cnt @ 256 >= if
            ym-tb @ ym-tb-cnt !
            ym-tctl @ 8 and if ym-status @ 2 or ym-status ! then
         then
      then
   then ;
: ym-incs3 ( -- )   3 0 do 8 i + ym-inc! loop ;
: ym-tctl! ( val -- )
   dup 1 and  ym-tctl @ 1 and 0=  and if ym-ta @ ym-ta-cnt ! then
   dup 2 and  ym-tctl @ 2 and 0=  and if ym-tb @ ym-tb-cnt !  0 ym-tb-sub ! then
   dup $10 and if ym-status @ 2 and ym-status ! then
   dup $20 and if ym-status @ 1 and ym-status ! then
   dup $c0 and ym-mode @ <> if dup $c0 and ym-mode !  ym-incs3 then
   ym-tctl ! ;


( ---- One sample ---- )
variable ym-l   variable ym-r
: ym-clamp16 ( n -- n )   32767 min -32768 max ;
: ym-step ( -- left right )
   ym-csm-off @ if 0 ym-csm-off !  0 2 ym-key! then
   ym-lfo-tick  ym-eg-tick  ym-timers
   0 ym-l !  0 ym-r !
   6 0 do
      i ym-chan
      dup i ym-left @ if ym-l @ + ym-l ! else drop then
      i ym-right @ if ym-r @ + ym-r ! else drop then
   loop
   ym-l @ ym-clamp16  ym-r @ ym-clamp16 ;
: ym-w16! ( v addr -- )   over $ff and over c!  swap 8 rshift $ff and swap 1+ c! ;
variable ym-ol   variable ym-or
: ym-render ( addr n -- )
   0 ?do  ym-step ym-or ! ym-ol !  ym-ol @ over ym-w16!  ym-or @ over 2 + ym-w16!  4 +  loop drop ;

( ---- The registers ---- )
: ym-global ( val reg -- )
   case
      $22 of ym-lfo-set endof
      $24 of ym-ta @ 3 and  swap 2 lshift or ym-ta ! endof
      $25 of 3 and  ym-ta @ $3fc and or ym-ta ! endof
      $26 of ym-tb ! endof
      $27 of ym-tctl! endof
      $28 of dup 7 and dup 3 = if 2drop else
                dup 4 and if 1- then  swap 4 rshift swap ym-key!  then endof
      $2a of ym-dac ! endof
      $2b of 7 rshift 1 and 0<> ym-dac-on ! endof
      nip
   endcase ;
: ym-op-reg ( val reg part -- )   \ 30..9f: the registers of an operator
   >r  dup 3 and dup 3 = if 2drop drop r> drop exit then   ( val reg c )
   r> 3 * +                                                ( val reg ch )
   over 2 rshift 3 and cells ym-slot-of + @  swap 4 * +  ym-o !   ( val reg )
   4 rshift 3 -  swap ym-v !
   case
      0 of ym-v @ 4 rshift 7 and ym-o @ ym-dt !   ym-v @ 15 and ym-o @ ym-mul !   ym-o @ ym-inc! endof
      1 of ym-v @ 127 and ym-o @ ym-tl ! endof
      2 of ym-v @ 6 rshift ym-o @ ym-rs !   ym-v @ 31 and ym-o @ ym-ar ! endof
      3 of ym-v @ 7 rshift ym-o @ ym-am !   ym-v @ 31 and ym-o @ ym-d1r ! endof
      4 of ym-v @ 31 and ym-o @ ym-d2r ! endof
      5 of ym-v @ 4 rshift ym-o @ ym-sl !   ym-v @ 15 and ym-o @ ym-rr ! endof
      6 of ym-v @ 15 and ym-o @ ym-ssg ! endof
   endcase ;
: ym-ch-reg ( val reg part -- )   \ a0..bf: the registers of a channel
   >r  dup 3 and dup 3 = if 2drop drop r> drop exit then   ( val reg c )
   r> 3 * +  ym-o !                                        ( val reg )  \ ym-o is the channel here
   $a0 - 2 rshift  swap ym-v !
   case
      0 of ym-v @  ym-lat @ 7 and 8 lshift or  ym-o @ ym-fnum !
           ym-lat @ 3 rshift 7 and  ym-o @ ym-block !   ym-o @ ym-incs endof
      1 of ym-v @ ym-lat ! endof
      2 of ym-o @ 3 < if ym-v @  ym-lat3 @ 7 and 8 lshift or  ym-o @ ym-fnum3 !
              ym-lat3 @ 3 rshift 7 and  ym-o @ ym-block3 !  ym-incs3 then endof
      3 of ym-v @ ym-lat3 ! endof
      4 of ym-v @ 7 and ym-o @ ym-alg !   ym-v @ 3 rshift 7 and ym-o @ ym-fb ! endof
      5 of ym-v @ 7 and ym-o @ ym-fms !   ym-v @ 4 rshift 3 and ym-o @ ym-ams !
           ym-v @ 7 rshift 1 and ym-o @ ym-left !   ym-v @ 6 rshift 1 and ym-o @ ym-right !
           ym-o @ ym-incs endof
   endcase ;
: ym-reg! ( val reg part -- )   \ a register of the chip: part 0 or 1
   over $30 < if  0= if ym-global else 2drop then exit  then
   over $a0 < if ym-op-reg else  ym-ch-reg then ;
: ym!  ( val reg -- )   0 ym-reg! ;
: ym2! ( val reg -- )   1 ym-reg! ;

variable ym-fill-xt
: ym-fill ( n val xt -- )   \ every cell of an array of ym-array
   ym-fill-xt !  swap 0 ?do dup i ym-fill-xt @ execute ! loop drop ;
: ym-reset ( -- )
   24 0 ['] ym-dt ym-fill     24 0 ['] ym-mul ym-fill    24 127 ['] ym-tl ym-fill   24 0 ['] ym-rs ym-fill
   24 0 ['] ym-ar ym-fill     24 0 ['] ym-am ym-fill     24 0 ['] ym-d1r ym-fill   24 0 ['] ym-d2r ym-fill
   24 0 ['] ym-sl ym-fill     24 0 ['] ym-rr ym-fill    24 0 ['] ym-ssg ym-fill
   24 0 ['] ym-phase ym-fill  24 0 ['] ym-pinc ym-fill   24 1023 ['] ym-env ym-fill  24 3 ['] ym-state ym-fill
   24 0 ['] ym-kon ym-fill    24 0 ['] ym-inv ym-fill    24 0 ['] ym-kc ym-fill    24 0 ['] ym-out ym-fill
   6 0 ['] ym-fnum ym-fill    6 0 ['] ym-block ym-fill   6 0 ['] ym-fb ym-fill     6 0 ['] ym-alg ym-fill
   6 0 ['] ym-ams ym-fill     6 0 ['] ym-fms ym-fill     6 1 ['] ym-left ym-fill   6 1 ['] ym-right ym-fill
   6 0 ['] ym-fb0 ym-fill     6 0 ['] ym-fb1 ym-fill
   3 0 ['] ym-fnum3 ym-fill   3 0 ['] ym-block3 ym-fill
   0 ym-lfo-on !  0 ym-lfo-freq !  0 ym-lfo-cnt !  0 ym-lfo-sub !  0 ym-pmv !  0 ym-amb !
   0 ym-eg-cnt !  0 ym-eg-sub !  0 ym-mode !  0 ym-dac-on !  128 ym-dac !
   0 ym-ta !  0 ym-tb !  0 ym-ta-cnt !  0 ym-tb-cnt !  0 ym-tb-sub !  0 ym-tctl !  0 ym-status !
   0 ym-csm-off !  0 ym-lat !  0 ym-lat3 ! ;

( ---- Sounds and notes ---- )
\ A patch is 48 bytes: the 4 operators, in the order 1 2 3 4 of the manuals, of 11 bytes each
\ (dt mul tl rs ar am d1r d2r sl rr ssg: the fields of the registers), then algorithm,
\ feedback, ams, fms. Left and right are both on.
: ym-opw ( val base k ch -- )    \ the register of operator k (0..3) of channel ch
   dup 3 / >r  3 mod >r                               ( val base k )
   cells ym-slot-of + @ 4 * +  r> +  r> ym-reg! ;
: ym-chw ( val base ch -- )   dup 3 / >r  3 mod +  r> ym-reg! ;
variable ym-pa   variable ym-pc   variable ym-pq
: ym-pb ( i -- b )   ym-pa @ + c@ ;
: ym-patch ( addr ch -- )
   ym-pc !  ym-pa !
   4 0 do
      i 11 * ym-pq !
      ym-pq @ ym-pb 4 lshift  ym-pq @ 1+ ym-pb or   $30 i ym-pc @ ym-opw
      ym-pq @ 2 + ym-pb                              $40 i ym-pc @ ym-opw
      ym-pq @ 3 + ym-pb 6 lshift  ym-pq @ 4 + ym-pb or   $50 i ym-pc @ ym-opw
      ym-pq @ 5 + ym-pb 7 lshift  ym-pq @ 6 + ym-pb or   $60 i ym-pc @ ym-opw
      ym-pq @ 7 + ym-pb                              $70 i ym-pc @ ym-opw
      ym-pq @ 8 + ym-pb 4 lshift  ym-pq @ 9 + ym-pb or   $80 i ym-pc @ ym-opw
      ym-pq @ 10 + ym-pb                             $90 i ym-pc @ ym-opw
   loop
   44 ym-pb  45 ym-pb 3 lshift or   $b0 ym-pc @ ym-chw
   $c0  46 ym-pb 4 lshift or  47 ym-pb or   $b4 ym-pc @ ym-chw ;

: ym-freq! ( ch fnum block -- )
   rot >r  3 lshift over 8 rshift or  $a4 r@ ym-chw
   $ff and $a0 r> ym-chw ;
\ the notes of the octave 0 (MIDI note 12), in millihertz
create ym-c0   16352 , 17324 , 18354 , 19445 , 20602 , 21827 , 23125 , 24500 , 25957 , 27500 , 29135 , 30868 ,
: ym-milli ( note -- millihertz )   12 - 0 max  dup 12 /  swap 12 mod cells ym-c0 + @  swap lshift ;
: ym-fnum-block ( millihertz -- fnum block )   \ the lowest block that keeps the number under 2048
   8 0 do
      dup  1 21 i - lshift  ym-rate 1000 *  */   dup 2048 < if nip i unloop exit then  drop
   loop  drop 2047 7 ;
: ym-note! ( ch note -- )   ym-milli ym-fnum-block ym-freq! ;
: ym-chcode ( ch -- code )   dup 3 >= if 1+ then ;
: ym-on ( ch -- )    ym-chcode $f0 or $28 ym! ;
: ym-off ( ch -- )   ym-chcode $28 ym! ;

ym-reset

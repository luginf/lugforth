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

\ Tests of mos6502.fs: small programs and what they must leave (registers, flags, cycles).
\   lugforth examples/music/sid/mos6502_tests.fs      (the last line says PASS or FAIL)

include mos6502.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;

variable hn   variable ha
: hexval ( c -- n ) dup [char] A >= if $20 or [char] a - 10 + else [char] 0 - then ;
: poke ( a n -- )
   -1 hn !
   0 ?do
      dup i + c@ dup bl = if drop else
         hexval hn @ 0< if hn ! else hn @ 4 lshift or ha @ mm!  1 ha +! -1 hn ! then
      then
   loop drop ;
variable wrote   variable wrote-a
:noname ( b a -- ) wrote-a ! wrote ! ; is m6-out
: prog ( a n -- )                \ the code at $0600, run as a subroutine (it ends with RTS)
   m6-reset  0 m6t !  $0600 ha !  poke  $0600 m6-call drop ;
: flags= ( f -- flag )   m6p @ $cf and = ;

: t-basic
   s" A9 05 69 03 60" prog     m6a @ 8 = m6t @ 10 = and   s" LDA #5, ADC #3 = 8, 2+2+6 cycles" check
   s" A9 80 60" prog           m6p @ $80 and 0<>          s" LDA #$80 sets N" check
   s" A9 00 60" prog           m6p @ 2 and 0<>            s" LDA #0 sets Z" check
   s" A9 FF 18 69 01 60" prog  m6a @ 0= m6p @ 3 and 3 = and  s" $FF + 1: A = 0, Z and C" check
   s" A9 50 69 50 60" prog     m6a @ $a0 =  m6p @ $c0 and $c0 = and  s" $50 + $50: overflow, N" check
   s" A9 AA 8D 00 02 A9 00 AD 00 02 60" prog   m6a @ $aa =   s" STA abs, LDA abs" check
   s" A2 03 CA D0 FD 60" prog  m6x @ 0= m6t @ 22 = and    s" a DEX / BNE loop: 22 cycles" check ;

: t-modes
   $c000 mm@ drop
   $11 $0010 mm!  $03 $0011 mm!  $77 $0312 mm!
   s" A2 04 B5 0C 60" prog     m6a @ $11 =                s" LDA zp,X" check
   s" A0 01 B1 10 60" prog     m6a @ $77 =                s" LDA (zp),Y, pointer $0311 + 1" check
   s" A2 FF A0 00 A1 11 60" prog   m6a @ $00 = m6t @ 2 2 + 6 + 6 + =   s" LDA (zp,X) wraps in page 0" check ;
: t-cycles
   $55 $06f0 mm!
   s" A2 F0 BD 00 06 60" prog  m6a @ $55 = m6t @ 2 4 + 6 + = and   s" LDA abs,X without a page cross: 4" check
   s" A2 FF BD F1 06 60" prog  m6t @ 2 5 + 6 + =          s" LDA abs,X across a page: 5" check
   s" A2 00 F0 01 EA 60" prog  m6t @ 2 3 + 6 + =          s" BEQ taken: 3" check
   s" A9 01 D0 02 EA EA 60" prog   m6t @ 2 3 + 6 + =  s" BNE taken over a NOP" check
   s" A9 07 8D 00 02 EE 00 02 60" prog   $200 mm@ 8 =  m6t @ 2 4 + 6 + 6 + =   s" INC abs: 6" check ;
: t-dec
   s" F8 A9 15 18 69 27 60" prog   m6a @ $42 =            s" decimal 15 + 27 = 42" check
   s" F8 38 A9 42 E9 15 60" prog   m6a @ $27 =            s" decimal 42 - 15 = 27" check
   s" F8 A9 99 18 69 01 60" prog   m6a @ 0= m6p @ 1 and and  s" decimal 99 + 1 = 00, C" check ;
: t-stack
   s" A9 12 48 A9 00 68 60" prog   m6a @ $12 =            s" PHA / PLA" check
   s" 20 09 06 A9 01 60 00 00 00 A9 77 60" prog  m6a @ 1 =    s" JSR / RTS returns after the call" check
   s" 20 08 06 60 00 00 00 00 A2 09 60" prog  m6x @ 9 =   s" JSR runs the subroutine" check ;
: t-sid
   0 wrote !  0 wrote-a !
   s" A9 0F 8D 18 D4 60" prog   wrote @ $0f =  wrote-a @ $d418 = and   s" a write to $D418 calls m6-out" check ;
: t-ill
   $5a $0030 mm!
   s" A7 30 60" prog    m6a @ $5a = m6x @ $5a = and        s" LAX zp" check
   s" A9 F0 A2 3C 87 40 A5 40 60" prog   m6a @ $30 =        s" SAX zp: A and X stored" check ;

t-basic t-modes t-cycles t-dec t-stack t-sid t-ill
fails @ 0= [if] .( PASS 6502) cr [else] .( FAIL 6502) cr [then]
bye

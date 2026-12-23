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

\ Tests of the Z80 of z80.fs: small programs (assembled by hand, checked with pasmo) and the
\ registers and flags they must leave. Plain standard Forth.
\   lugforth examples/music/ym2149/z80_tests.fs      (the last line says PASS or FAIL)

include z80.fs

variable fails
: check ( flag a n -- )   rot if 2drop else ." FAIL: " type cr 1 fails +! then ;

\ hex bytes in a string go to memory at $8000; a fresh CPU, PC at $8000
: hexval ( c -- n ) dup [char] A >= if $20 or [char] a - 10 + else [char] 0 - then ;
variable zh-n   variable zh-addr
: z-poke ( a n -- )
   -1 zh-n !
   0 ?do
      dup i + c@ dup bl = if drop else
         hexval zh-n @ 0< if zh-n ! else zh-n @ 4 lshift or zh-addr @ zm!  1 zh-addr +!  -1 zh-n ! then
      then
   loop drop ;
: z-asm ( a n -- )   z-reset  $8000 z-pc!  $8000 zh-addr !  z-poke ;
: z-run ( -- )   100000 0 do  z-halted? if leave then  z-step  loop ;
: prog ( a n -- )   z-asm z-run ;
: flags= ( f -- flag )   z-f@ = ;

: t-arith
   s" AF 3E 15 C6 27 27 76" prog  z-a@ $42 =     s" ADD then DAA: 15+27 = 42 (BCD)" check
   s" AF 3E 99 C6 01 27 76" prog  z-a@ 0= z-f@ 1 and 0<> and   s" DAA: 99+01 gives 00 and carry" check
   s" AF 3E 7F C6 01 76" prog  z-a@ $80 = $94 flags= and      s" ADD 7F+1: overflow, S, H" check
   s" AF 3E 00 D6 01 76" prog  z-a@ $ff = $bb flags= and      s" SUB 0-1: FF, S H N C and the bits of the result" check
   s" AF 3E 10 FE 10 76" prog  z-a@ $10 = $42 flags= and      s" CP equal: Z and N" check
   s" AF 3E 42 D6 15 27 76" prog  z-a@ $27 =                  s" DAA after SUB: 42-15 = 27" check
   s" AF 06 FF 04 76" prog  $50 flags=                        s" INC B from FF: Z and H, C kept" check
   s" AF 06 80 05 76" prog  $3e flags= z-bc@ $7f00 = and      s" DEC B from 80: overflow" check
   s" 37 3F 76" prog  z-f@ $10 and 0<>                        s" SCF then CCF: H holds the old carry" check
   s" AF 3E 81 CB 07 76" prog  z-a@ 3 = z-f@ 1 and and        s" RLC A" check
   s" AF 3E 03 CB 3F 76" prog  z-a@ 1 = z-f@ 1 and and        s" SRL A: carry out" check
   s" AF 3E F0 E6 3C 76" prog  z-a@ $30 = z-f@ $10 and and    s" AND sets H" check
   s" AF 3E 01 ED 44 76" prog  z-a@ $ff = z-f@ $13 and $13 = and   s" NEG 1" check ;

: t-bit
   s" AF 06 80 CB 78 76" prog  z-f@ $90 =    s" BIT 7,B with the bit set: S and H" check
   s" AF 06 01 CB 78 76" prog  z-f@ $54 =    s" BIT 7,B with the bit clear: Z, H and P" check
   s" AF 06 28 CB 40 76" prog  z-f@ $7c =    s" BIT 0,B: Z, H, P and X Y of the register" check ;
: t-16
   s" AF 21 FF 7F 11 01 00 ED 5A 76" prog  z-hl@ $8000 = $94 flags= and    s" ADC HL,DE 7FFF+1" check
   s" AF 21 00 00 01 FF FF 09 76" prog  z-hl@ $ffff = z-f@ 1 and 0= and   s" ADD HL,BC" check
   s" AF 21 00 80 11 00 80 ED 52 76" prog  z-hl@ 0= z-f@ $40 and and      s" SBC HL,DE to zero" check
   s" 21 FF FF 23 76" prog  z-hl@ 0=                          s" INC HL wraps" check
   s" 31 00 90 01 34 12 C5 D1 76" prog  z-de@ $1234 = z-sp@ $9000 = and   s" PUSH BC, POP DE" check
   s" DD 21 00 90 DD 36 05 AB DD 7E 05 76" prog  z-a@ $ab = $9005 zm@ $ab = and z-ix@ $9000 = and
                                                              s" IX with a displacement" check
   s" FD 21 00 90 FD 36 FE 77 FD 7E FE 76" prog  z-a@ $77 = $8ffe zm@ $77 = and    s" IY with a negative displacement" check
   s" DD 21 00 12 DD 7C 76" prog  z-a@ $12 =                  s" LD A,IXH" check ;

: t-flow
   s" 31 00 90 CD 08 80 76 00 3E 55 C9" prog  z-a@ $55 = z-pc@ $8007 = and z-sp@ $9000 = and   s" CALL and RET" check
   s" 06 05 3E 00 3C 10 FD 76" prog  z-a@ 5 =                s" DJNZ loop" check
   s" AF 3E 03 B7 28 02 3E 09 76" prog  z-a@ 9 =              s" JR Z not taken" check
   s" AF B7 28 02 3E 09 3E 07 76" prog  z-a@ 7 =              s" JR Z taken" check
   s" 21 00 82 E9 76" z-asm  $8200 zh-addr !  s" 3E 66 76" z-poke  z-run  z-a@ $66 =   s" JP (HL)" check
   s" 3E 07 CF 76" z-asm  $8 zh-addr !  s" 3E 44 76" z-poke  z-run  z-a@ $44 =       s" RST 8" check ;

variable out-n   variable out-p   variable out-b
:noname ( b p -- ) out-p ! out-b ! 1 out-n +! ; is z-out
:noname ( p -- b ) drop $55 ; is z-in
: t-ports
   0 out-n !
   s" 3E 07 D3 FD 76" prog  out-n @ 1 = out-b @ 7 = and out-p @ $07fd = and   s" OUT (n),A: port and byte" check
   s" 01 FD FF 3E 09 ED 79 76" prog  out-b @ 9 = out-p @ $fffd = and          s" OUT (C),A" check
   s" DB FE 76" prog  z-a@ $55 =                              s" IN A,(n)" check ;

: t-block
   z-reset  $8100 zh-addr !  s" 01 02 03 04" z-poke
   s" 21 00 81 11 00 82 01 04 00 ED B0 76" z-asm  $8000 z-pc!  z-run
   $8200 zm@ 1 = $8203 zm@ 4 = and z-bc@ 0= and z-hl@ $8104 = and   s" LDIR copies 4 bytes" check
   s" 21 00 81 01 04 00 3E 03 ED B1 76" z-asm  $8100 zh-addr !  s" 01 02 03 04" z-poke  $8000 z-pc!
   z-run   z-hl@ $8103 = z-bc@ 1 = and z-f@ $40 and and       s" CPIR stops on the match" check
   s" 21 00 81 3E 34 36 12 ED 67 76" prog  $8100 zm@ $41 = z-a@ $32 = and   s" RRD" check ;

: t-int
   s" ED 56 FB 76" z-asm  $38 zh-addr !  s" FB C9" z-poke  $8000 z-pc!  z-run
   z-halted? z-iff@ and                                       s" IM 1, EI, HALT: waiting" check
   z-int                                                      s" an interrupt is taken" check
   z-pc@ $38 =  z-sp@ $fffd = and                             s" it goes to 0038 and pushes PC" check
   z-run   z-halted? z-sp@ $ffff = and                        s" EI RET returns to the HALT" check
   s" F3 76" prog  z-int 0=                                   s" no interrupt after DI" check ;

: t-ex
   s" 01 34 12 D9 01 78 56 D9 76" prog  z-bc@ $1234 =        s" EXX swaps BC" check
   s" 3E 11 08 3E 22 08 76" prog  z-a@ $11 =                  s" EX AF,AF'" check
   s" 21 34 12 11 78 56 EB 76" prog  z-hl@ $5678 = z-de@ $1234 = and   s" EX DE,HL" check
   s" 31 00 90 21 CD AB E5 21 34 12 E3 76" prog  z-hl@ $abcd = $8ffe zm16@ $1234 = and   s" EX (SP),HL" check ;


\ T-states: the sum of the table of the Z80 manual for a short program, the last HALT (4) included
: cyc ( a n expected -- )   >r prog z-t@ r> =  ;
: t-cycles
   s" 00 76" 8 cyc                                                 s" NOP, HALT: 8" check
   s" 06 03 10 FE 76" 45 cyc                                       s" LD B,n; DJNZ taken twice, then not: 7+13+13+8+4" check
   s" DD 21 34 12 DD 7E 05 DD 36 05 AB DD 34 05 76" 79 cyc         s" LD IX,nn 14; LD A,(IX+d) 19; LD (IX+d),n 19; INC (IX+d) 23" check
   s" CB 47 CB 46 CB C6 76" 39 cyc                                 s" BIT r 8; BIT (HL) 12; SET (HL) 15" check
   s" DD CB 05 46 DD CB 05 C6 76" 47 cyc                           s" BIT (IX+d) 20; SET (IX+d) 23" check
   s" 01 03 00 21 00 81 11 00 82 ED B0 76" 92 cyc                  s" LDIR of 3 bytes: 21+21+16" check
   s" ED 44 ED 56 ED 4A ED 43 00 90 76" 55 cyc                     s" NEG 8; IM 1 8; ADC HL,BC 15; LD (nn),BC 20" check
   s" CD 06 80 76 00 00 C9" 31 cyc                                 s" CALL 17; RET 10" check
   s" AF 28 00 76" 20 cyc                                          s" JR Z taken 12" check
   s" 3E 01 B7 28 00 76" 22 cyc                                    s" JR Z not taken 7" check
   s" 3E 01 B7 C8 76" 20 cyc                                       s" RET Z not taken 5" check
   s" 3E 01 B7 CC 00 90 76" 25 cyc                                 s" CALL Z not taken 10" check
   s" AF CC 06 80 76 00 C9" 35 cyc                                 s" CALL Z taken 17; RET 10" check
   s" 3A 00 90 32 00 90 2A 00 90 22 00 90 76" 62 cyc               s" LD A,(nn) 13; LD (nn),A 13; LD HL,(nn) 16; LD (nn),HL 16" check
   s" 21 00 90 31 00 A0 E3 76" 43 cyc                              s" LD rr,nn 10 twice; EX (SP),HL 19" check
   s" D3 FE DB FE 76" 26 cyc                                       s" OUT (n),A 11; IN A,(n) 11" check
   s" EB 09 23 34 36 05 F9 C5 C1 76" 73 cyc                        s" EX DE,HL 4; ADD HL 11; INC rr 6; INC (HL) 11; LD (HL),n 10; LD SP,HL 6; PUSH 11; POP 10" check ;

t-arith t-bit t-16 t-flow t-ports t-block t-int t-ex t-cycles
fails @ 0= [if] .( PASS z80) cr [else] .( FAIL z80) cr [then]
bye

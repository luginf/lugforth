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

\ A MOS 6502 in plain standard Forth (lugforth, lugforth-mini, gforth): the documented opcodes, the
\ usual undocumented ones (LAX SAX SLO RLA SRE RRA DCP ISC ANC ALR ARR AXS, the NOPs), decimal mode,
\ and the cycle count (page crossings and taken branches included).
\ Memory: 64 KB in mm-mem. A write to $D400-$D7FF also calls the hook m6-out (the SID).
\   m6-reset  m6-step  m6-irq  m6-call ( addr -- ok )      registers: m6a m6x m6y m6s m6p m6pc  cycles: m6t

variable m6a  variable m6x  variable m6y  variable m6s  variable m6p  variable m6pc
variable m6t                    \ the cycles since m6-reset
variable m6jam                  \ true after an opcode that stops a real 6502
variable rpen                   \ true when the last indexed address crossed a page
variable m6-limit   3000000 m6-limit !      \ the most cycles m6-call lets a routine run
create mm-mem 65536 allot   mm-mem 65536 erase

defer m6-out ( b addr -- )
:noname ( b addr -- ) 2drop ; is m6-out

: mm@ ( a -- b )   mm-mem + c@ ;
: mm! ( b a -- )   dup $d400 $dd00 within if 2dup m6-out then  mm-mem + c! ;
: mm16 ( a -- w )   dup mm@ swap 1+ $ffff and mm@ 8 lshift or ;
: mm16z ( a -- w )   dup mm@ swap 1+ $ff and mm@ 8 lshift or ;        \ the pointer wraps in page 0
: mm16p ( a -- w )   dup mm@ over $ff00 and rot 1+ $ff and or mm@ 8 lshift or ;   \ JMP (a): wraps in the page

: m6-reset ( -- )   0 m6a !  0 m6x !  0 m6y !  $ff m6s !  $24 m6p !  0 m6t !  0 m6jam !
   $fffc mm16 m6pc ! ;

: m6-f8 ( -- b )   m6pc @ mm@  m6pc @ 1+ $ffff and m6pc ! ;
: m6-f16 ( -- w )   m6-f8 m6-f8 8 lshift or ;

\ ---- the flags: N $80 V $40 D $08 I $04 Z $02 C $01 (bit 5 is always 1, B only on the stack) ----
: m6-fl! ( f mask -- )   swap if m6p @ or else invert m6p @ and then m6p ! ;
: p-c! ( f -- )   1 m6-fl! ;
: fc@ ( -- 0|1 )   m6p @ 1 and ;
: setnz ( b -- )   m6p @ $7d and  over 0= if 2 or then  over $80 and or  m6p !  drop ;
: ra! ( b -- )   dup m6a !  setnz ;
: rx! ( b -- )   dup m6x !  setnz ;
: ry! ( b -- )   dup m6y !  setnz ;

: m6-push ( b -- )   m6s @ $100 + mm!  m6s @ 1- $ff and m6s ! ;
: m6-pull ( -- b )   m6s @ 1+ $ff and dup m6s !  $100 + mm@ ;
: m6-push16 ( w -- )   dup 8 rshift m6-push  $ff and m6-push ;
: m6-pull16 ( -- w )   m6-pull m6-pull 8 lshift or ;

\ ---- the addressing modes: an effective address, rpen set by the indexed ones ----
: m6-idx ( base i -- ea )   over $ff00 and >r + $ffff and  dup $ff00 and r> <> rpen ! ;
: a-imm ( -- a )   m6pc @  dup 1+ $ffff and m6pc ! ;
: a-zpx ( -- a )   m6-f8 m6x @ + $ff and ;
: a-zpy ( -- a )   m6-f8 m6y @ + $ff and ;
: a-absx ( -- a )   m6-f16 m6x @ m6-idx ;
: a-absy ( -- a )   m6-f16 m6y @ m6-idx ;
: a-indx ( -- a )   a-zpx mm16z ;
: a-indy ( -- a )   m6-f8 mm16z m6y @ m6-idx ;

\ ---- the operations ----
: m6-asl ( v -- r )   dup $80 and 0<> p-c!  2* $ff and dup setnz ;
: m6-lsr ( v -- r )   dup 1 and p-c!  1 rshift dup setnz ;
: m6-rol ( v -- r )   dup $80 and 0<> fc@ >r p-c!  2* $ff and r> or dup setnz ;
: m6-ror ( v -- r )   dup 1 and 0<> fc@ 7 lshift >r p-c!  1 rshift r> or dup setnz ;
: m6-cmp ( reg v -- )   2dup >= p-c!  - $ff and setnz ;
: m6-adc ( v -- )
   0 0 { v tmp a }   m6a @ to a
   m6p @ $08 and if
      a $f and v $f and + fc@ + to tmp
      tmp 9 > if tmp 6 + to tmp then
      tmp $0f <= if tmp $f and a $f0 and + v $f0 and + to tmp
      else tmp $f and a $f0 and + v $f0 and + $10 + to tmp then
      a v + fc@ + $ff and 0= 2 m6-fl!
      tmp $80 and 0<> $80 m6-fl!
      a tmp xor $80 and 0<>  a v xor $80 and 0= and $40 m6-fl!
      tmp $1f0 and $90 > if tmp $60 + to tmp then
      tmp $ff0 and $f0 > p-c!
      tmp $ff and m6a !
   else
      a v + fc@ + to tmp
      tmp $ff and setnz
      tmp $100 and 0<> p-c!
      a tmp xor  v tmp xor and $80 and 0<> $40 m6-fl!
      tmp $ff and m6a !
   then ;
: m6-sbc ( v -- )
   0 0 0 0 { v tmp a lo c }   m6a @ to a  fc@ to c
   a v - 1 c - - to tmp
   tmp $100 and 0= p-c!
   tmp $ff and setnz
   a tmp xor  a v xor and $80 and 0<> $40 m6-fl!
   m6p @ $08 and if
      a $f and v $f and - 1 c - - to lo
      lo $10 and if  lo 6 - $f and  a $f0 and v $f0 and - $10 - +  to lo
      else  lo $f and  a $f0 and v $f0 and - +  to lo then
      lo $100 and if lo $60 - to lo then
      lo $ff and m6a !
   else tmp $ff and m6a ! then ;
: m6-bit ( v -- )   dup $c0 and m6p @ $3f and or m6p !  m6a @ and 0= 2 m6-fl! ;
: m6-dec ( v -- r )   1- $ff and dup setnz ;
: m6-inc ( v -- r )   1+ $ff and dup setnz ;
: and-a ( v -- )   m6a @ and ra! ;
: ora-a ( v -- )   m6a @ or ra! ;
: eor-a ( v -- )   m6a @ xor ra! ;

: cyc+ ( n -- )   m6t +! ;
: m6-br ( f -- )                          \ a branch: the offset is always read
   m6-f8 swap if
      dup $80 and if $100 - then  m6pc @ + $ffff and
      dup $ff00 and m6pc @ $ff00 and <> if 1 cyc+ then
      1 cyc+  m6pc !
   else drop then ;

\ ---- cc = 01: ORA AND EOR ADC STA LDA CMP SBC ----
create cyc1 6 c, 3 c, 2 c, 4 c, 5 c, 4 c, 4 c, 4 c,
: ea1 ( bbb -- a )
   case 0 of a-indx endof  1 of m6-f8 endof  2 of a-imm endof  3 of m6-f16 endof
        4 of a-indy endof  5 of a-zpx endof  6 of a-absy endof  7 of a-absx endof
        0 swap endcase ;
: m6-alu ( aaa v -- )                      \ the seven operations that read a value
   swap case 0 of ora-a endof  1 of and-a endof  2 of eor-a endof  3 of m6-adc endof
        5 of ra! endof  6 of m6a @ swap m6-cmp endof  7 of m6-sbc endof  drop endcase ;
: do-cc1 ( aaa bbb -- )
   0 rpen !  0 { aaa bbb ea }
   bbb ea1 to ea
   cyc1 bbb + c@ cyc+
   aaa 4 = if
      bbb 4 = if 1 cyc+ then   bbb 6 = bbb 7 = or if 1 cyc+ then
      bbb 2 <> if m6a @ ea mm! then
   else
      rpen @ if 1 cyc+ then
      aaa ea mm@ m6-alu
   then ;

\ ---- cc = 10: shifts, INC DEC, LDX STX, transfers ----
: m6-shift ( aaa v -- r )   swap case 0 of m6-asl endof 1 of m6-rol endof 2 of m6-lsr endof 3 of m6-ror endof
      6 of m6-dec endof 7 of m6-inc endof endcase ;
: do-cc2 ( aaa bbb -- )
   0 rpen !  0 { aaa bbb ea }
   bbb 2 = if
      aaa 4 < if  aaa m6a @ m6-shift m6a !  else
         aaa case 4 of m6x @ ra! endof  5 of m6a @ rx! endof  6 of m6x @ m6-dec m6x ! endof  7 of endof endcase
      then  2 cyc+ exit
   then
   bbb 6 = if
      aaa 4 = if m6x @ m6s ! then   aaa 5 = if m6s @ rx! then   2 cyc+ exit
   then
   bbb 0 = if  m6-f8 aaa 5 = if rx! else drop then  2 cyc+ exit  then
   bbb case 1 of m6-f8 endof  3 of m6-f16 endof
        5 of aaa 4 = aaa 5 = or if a-zpy else a-zpx then endof
        7 of aaa 5 = if a-absy else a-absx then endof  0 swap endcase to ea
   aaa 4 = if  m6x @ ea mm!  bbb 1 = if 3 else 4 then cyc+ exit  then
   aaa 5 = if  ea mm@ rx!  bbb 1 = if 3 else 4 then cyc+  rpen @ if 1 cyc+ then exit  then
   aaa ea mm@ m6-shift ea mm!
   bbb case 1 of 5 endof  7 of 7 endof  6 swap endcase cyc+ ;

\ ---- cc = 00: branches, flags, stack, jumps, BIT, CPY CPX LDY STY ----
: do-cc0 ( aaa bbb -- )
   0 rpen !  0 { aaa bbb ea }
   bbb 4 = if                                    \ the branches: xx = N V C Z, yy the value wanted
      aaa 1 rshift case 0 of m6p @ $80 and endof 1 of m6p @ $40 and endof
         2 of m6p @ 1 and endof 3 of m6p @ 2 and endof 0 swap endcase
      0<> aaa 1 and 0<> = m6-br  2 cyc+ exit
   then
   bbb 0 = if
      aaa case
         0 of  m6-f8 drop  m6pc @ m6-push16  m6p @ $30 or m6-push  m6p @ 4 or m6p !  $fffe mm16 m6pc !  7 cyc+ endof
         1 of  m6-f16 m6pc @ 1- $ffff and m6-push16  m6pc !  6 cyc+ endof
         2 of  m6-pull $ef and $20 or m6p !  m6-pull16 m6pc !  6 cyc+ endof
         3 of  m6-pull16 1+ $ffff and m6pc !  6 cyc+ endof
         4 of  m6-f8 drop  2 cyc+ endof
         5 of  m6-f8 ry!  2 cyc+ endof
         6 of  m6y @ m6-f8 m6-cmp  2 cyc+ endof
         7 of  m6x @ m6-f8 m6-cmp  2 cyc+ endof
      endcase exit
   then
   bbb 2 = if
      aaa case
         0 of  m6p @ $30 or m6-push  3 cyc+ endof
         1 of  m6-pull $ef and $20 or m6p !  4 cyc+ endof
         2 of  m6a @ m6-push  3 cyc+ endof
         3 of  m6-pull ra!  4 cyc+ endof
         4 of  m6y @ m6-dec m6y !  2 cyc+ endof
         5 of  m6a @ ry!  2 cyc+ endof
         6 of  m6y @ m6-inc m6y !  2 cyc+ endof
         7 of  m6x @ m6-inc m6x !  2 cyc+ endof
      endcase exit
   then
   bbb 6 = if
      aaa case
         0 of m6p @ $fe and m6p ! endof  1 of m6p @ 1 or m6p ! endof
         2 of m6p @ $fb and m6p ! endof  3 of m6p @ 4 or m6p ! endof
         4 of m6y @ ra! endof            5 of m6p @ $bf and m6p ! endof
         6 of m6p @ $f7 and m6p ! endof  7 of m6p @ 8 or m6p ! endof
      endcase  2 cyc+ exit
   then
   bbb case 1 of m6-f8 endof  3 of m6-f16 endof  5 of a-zpx endof  7 of a-absx endof  0 swap endcase to ea
   aaa 2 = bbb 3 = and if  ea m6pc !  3 cyc+ exit  then          \ JMP abs
   aaa 3 = bbb 3 = and if  ea mm16p m6pc !  5 cyc+ exit  then    \ JMP (ind)
   bbb 1 = if 3 else 4 then cyc+
   rpen @ if 1 cyc+ then
   aaa case
      1 of bbb 1 = bbb 3 = or if ea mm@ m6-bit then endof
      4 of bbb 7 <> if m6y @ ea mm! then endof
      5 of ea mm@ ry! endof
      6 of bbb 1 = bbb 3 = or if m6y @ ea mm@ m6-cmp then endof
      7 of bbb 1 = bbb 3 = or if m6x @ ea mm@ m6-cmp then endof
   endcase ;

\ ---- cc = 11: the undocumented combinations (the stable ones) ----
create cyc3 8 c, 5 c, 2 c, 6 c, 8 c, 6 c, 7 c, 7 c,
: do-cc3 ( aaa bbb -- )
   0 rpen !  0 0 { aaa bbb ea v }
   bbb 2 = if                                     \ the immediate ones
      m6-f8 to v
      aaa case
         0 of v m6a @ and ra!  m6a @ $80 and 0<> p-c! endof          \ ANC
         1 of v m6a @ and ra!  m6a @ $80 and 0<> p-c! endof
         2 of v m6a @ and  m6-lsr m6a ! endof                           \ ALR
         3 of v m6a @ and 1 rshift  fc@ 7 lshift or  dup ra!                \ ARR (binary)
              dup $40 and 0<> p-c!  dup 1 rshift xor $20 and 0<> $40 m6-fl! endof
         5 of v ra!  m6a @ rx! endof                                 \ LAX #
         6 of m6a @ m6x @ and v m6-cmp  m6a @ m6x @ and v - $ff and m6x ! endof   \ AXS
         7 of v m6-sbc endof
         v drop
      endcase  2 cyc+ exit
   then
   bbb case 0 of a-indx endof 1 of m6-f8 endof 3 of m6-f16 endof 4 of a-indy endof
        5 of aaa 4 = aaa 5 = or if a-zpy else a-zpx then endof
        6 of a-absy endof
        7 of aaa 5 = if a-absy else a-absx then endof  0 swap endcase to ea
   aaa 4 = if  m6a @ m6x @ and ea mm! cyc1 bbb + c@ cyc+  exit  then      \ SAX
   aaa 5 = if  ea mm@ dup ra! rx!  cyc1 bbb + c@ cyc+ rpen @ if 1 cyc+ then exit  then
   cyc3 bbb + c@ cyc+
   ea mm@
   aaa case
      0 of m6-asl dup ea mm! ora-a endof
      1 of m6-rol dup ea mm! and-a endof
      2 of m6-lsr dup ea mm! eor-a endof
      3 of m6-ror dup ea mm! m6-adc endof
      6 of m6-dec dup ea mm! m6a @ swap m6-cmp endof
      7 of m6-inc dup ea mm! m6-sbc endof
   endcase ;

: m6-step ( -- )
   m6-f8 dup 5 rshift  over 2 rshift 7 and  rot 3 and
   case 0 of do-cc0 endof  1 of do-cc1 endof  2 of do-cc2 endof  3 of do-cc3 endof endcase ;
: m6-irq ( -- )   m6pc @ m6-push16  m6p @ $20 or $ef and m6-push  m6p @ 4 or m6p !  $fffe mm16 m6pc !  7 cyc+ ;

\ call a subroutine at addr and run until it returns (or 3 million cycles): true when it did
$fff0 constant m6-ret
: m6-run ( -- ok )                    \ run until the program returns to m6-ret (or m6-limit cycles, or a jam)
   m6t @ m6-limit @ +
   begin  m6pc @ m6-ret <>  over m6t @ >  and  m6jam @ 0= and  while  m6-step  repeat
   drop  m6pc @ m6-ret = ;
: m6-call ( addr -- ok )   m6-ret 1- $ffff and m6-push16  m6pc !  m6-run ;
: m6-call-irq ( addr -- ok )   m6-ret m6-push16  m6p @ m6-push  m6pc !  m6-run ;    \ ends with RTI

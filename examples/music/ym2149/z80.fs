\ Copyright 2026 Luginfo10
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

\ A Zilog Z80 processor in plain standard Forth (lugforth, lugforth-mini, gforth), for the .ay
\ files (ayf.fs). 64 KiB of memory in z-mem, the documented instructions and the prefixes
\ CB, DD, ED, FD (DDCB and FDCB too), the flags Y and X (bits 5 and 3) in the usual cases.
\ No cycle counting: z-step runs one instruction. The ports go through z-in ( port -- byte )
\ and z-out ( byte port -- ), set with `is`. Written from the documentation of the chip.
\ Words: z-reset, z-step, z-int (a maskable interrupt), z-pc!, z-sp!, z-halted?, and the
\ registers z-a@ z-f@ z-bc@ z-de@ z-hl@ z-ix@ z-iy@ z-sp@ z-pc@, z-iff@.

create z-mem 65536 allot
create zr 8 cells allot          \ B C D E H L F A (the numbers of the opcodes; 6 is F here)
create zr2 8 cells allot         \ the shadow set, swapped by EXX and EX AF,AF'
variable zpc   variable zsp   variable zix   variable ziy
variable zi    variable zrr   variable ziff1 variable ziff2   variable zim   variable zhalt
variable zpre                    \ 0 none, 1 after DD (IX), 2 after FD (IY)
variable zy    variable zz    variable zp    variable zq
create zpar 256 allot
variable zt                      \ T-states (clock cycles) since z-reset
create zcyc 256 allot            \ the T-states of each opcode, without prefix, a conditional not taken

defer z-out ( byte port -- )   defer z-in ( port -- byte )
:noname ( b p -- ) 2drop ; is z-out
:noname ( p -- b ) drop 255 ; is z-in

: zm@ ( a -- b ) $ffff and z-mem + c@ ;
: zm! ( b a -- ) $ffff and z-mem + c! ;
: zm16@ ( a -- w ) dup zm@ swap 1+ zm@ 8 lshift or ;
: zm16! ( w a -- ) over $ff and over zm!  1+ swap 8 rshift swap zm! ;

: zr@ ( i -- v ) cells zr + @ ;
: zr! ( v i -- ) cells zr + ! ;
: za@ 7 zr@ ;   : za! 7 zr! ;   : zf@ 6 zr@ ;   : zf! 6 zr! ;
: zpair@ ( i -- v ) dup zr@ 8 lshift swap 1+ zr@ or ;      \ i = 0 BC, 2 DE, 4 HL
: zpair! ( v i -- ) over $ff and over 1+ zr!  swap 8 rshift $ff and swap zr! ;
: zaf@ ( -- v ) za@ 8 lshift zf@ or ;
: zaf! ( v -- ) dup $ff and zf!  8 rshift $ff and za! ;

: z-a@ za@ ;  : z-f@ zf@ ;  : z-bc@ 0 zpair@ ;  : z-de@ 2 zpair@ ;  : z-hl@ 4 zpair@ ;
: z-sp@ zsp @ ;  : z-pc@ zpc @ ;  : z-ix@ zix @ ;  : z-iy@ ziy @ ;  : z-iff@ ziff1 @ ;
: z-halted? zhalt @ 0<> ;
: z-t@ ( -- n ) zt @ ;   : z-t! ( n -- ) zt ! ;   : zt+ ( n -- ) zt +! ;
: z-pc! ( a -- ) $ffff and zpc ! ;   : z-sp! ( a -- ) $ffff and zsp ! ;

: z-parity-table ( -- )
   256 0 do
      0  8 0 do  j 1 i lshift and if 1+ then  loop
      1 and 0= if 4 else 0 then  zpar i + c!
   loop ;
z-parity-table

: zf8 ( -- b ) zpc @ zm@  zpc @ 1+ $ffff and zpc ! ;
: zf16 ( -- w ) zf8 zf8 8 lshift or ;
: zpush ( w -- ) zsp @ 2 - $ffff and dup zsp !  zm16! ;
: zpop ( -- w ) zsp @ zm16@  zsp @ 2 + $ffff and zsp ! ;
: zsext ( b -- n ) dup $80 and if $100 - then ;

: z-reset ( -- )
   zr 8 cells erase  zr2 8 cells erase
   $ffff zsp !  0 zpc !  $ffff zix !  $ffff ziy !  0 zi !  0 zrr !  0 ziff1 !  0 ziff2 !  0 zim !  0 zhalt !  0 zpre !  0 zt !
   $ff za!  $ff zf! ;

\ ---- HL, IX and IY, (HL) and (IX+d) ----
: zxy@ ( -- v ) zpre @ 1 = if zix @ else ziy @ then ;
: zxy! ( v -- ) $ffff and zpre @ 1 = if zix ! else ziy ! then ;
: zea ( -- a )                       \ the address of (HL), (IX+d) or (IY+d); reads d after a prefix
   zpre @ 0= if 4 zpair@ exit then
   8 zt+  zxy@ zf8 zsext + $ffff and ;
: zhl@ ( -- v )  zpre @ if zxy@ else 4 zpair@ then ;
: zhl! ( v -- )  zpre @ if zxy! else 4 zpair! then ;
: zrp@ ( p -- v ) dup 3 = if drop zsp @ exit then  dup 2 = if drop zhl@ exit then  2* zpair@ ;
: zrp! ( v p -- ) dup 3 = if drop $ffff and zsp ! exit then  dup 2 = if drop zhl! exit then  2* zpair! ;
: zrp2@ ( p -- v ) dup 3 = if drop zaf@ exit then zrp@ ;
: zrp2! ( v p -- ) dup 3 = if drop zaf! exit then zrp! ;

\ an 8 bit register by its code (not 6); H and L are IXH IXL IYH IYL after a prefix
: zget ( c -- v )
   zpre @ if
      dup 4 = if drop zxy@ 8 rshift $ff and exit then
      dup 5 = if drop zxy@ $ff and exit then
   then zr@ ;
: zput ( v c -- )
   zpre @ if
      dup 4 = if drop zxy@ $ff and swap 8 lshift or zxy! exit then
      dup 5 = if drop zxy@ $ff00 and swap or zxy! exit then
   then zr! ;

\ ---- flags and the ALU ----
: zszp ( v -- f )   dup $a8 and over 0= if $40 or then  swap zpar + c@ or ;
: zszxy ( v -- f )  dup $a8 and swap 0= if $40 or then ;

: z-add ( v c -- )                       \ A + v + c
   za@ 0 { v c a r }
   a v + c + to r
   r $ff and
   r $ff and zszxy
   a v xor r xor $10 and or
   a r xor v r xor and $80 and if $04 or then
   r $100 and if 1 or then
   zf! za! ;
: z-sub ( v c st -- )                    \ A - v - c; the result goes to A when st is not 0 (else CP)
   za@ 0 { v c st a r }
   a v - c - to r
   r $ff and zszxy
   a v xor r xor $10 and or
   a v xor a r xor and $80 and if $04 or then
   $02 or
   r $100 and if 1 or then
   st if r $ff and za! zf! else $28 invert and v $28 and or zf! then ;
: z-logic ( r h -- )                     \ r is the result of AND, XOR or OR, h the flag H
   swap dup za!  zszp  swap if $10 or then zf! ;
: zalu ( y v -- )
   swap case
      0 of 0 z-add endof
      1 of zf@ 1 and z-add endof
      2 of 0 -1 z-sub endof
      3 of zf@ 1 and -1 z-sub endof
      4 of za@ and 1 z-logic endof
      5 of za@ xor 0 z-logic endof
      6 of za@ or 0 z-logic endof
      7 of 0 0 z-sub endof
   endcase ;
: zinc ( v -- v' )
   dup 1+ $ff and  swap $7f = >r
   dup zszxy  zf@ 1 and or  over $0f and 0= if $10 or then  r> if $04 or then  zf! ;
: zdec ( v -- v' )
   dup 1- $ff and  swap
   dup $0f and 0= >r  $80 = >r
   dup zszxy  zf@ 1 and or  $02 or  r> if $04 or then  r> if $10 or then  zf! ;

: zrot ( y v -- v' )                     \ the rotates and shifts of the CB prefix, all the flags
   swap 0 0 { v y r c }
   y case
      0 of v 7 rshift 1 and to c  v 1 lshift c or $ff and to r endof                 \ RLC
      1 of v 1 and to c  v 1 rshift c 7 lshift or to r endof                         \ RRC
      2 of v 7 rshift 1 and to c  v 1 lshift zf@ 1 and or $ff and to r endof         \ RL
      3 of v 1 and to c  v 1 rshift zf@ 1 and 7 lshift or to r endof                 \ RR
      4 of v 7 rshift 1 and to c  v 1 lshift $ff and to r endof                      \ SLA
      5 of v 1 and to c  v 1 rshift v $80 and or to r endof                          \ SRA
      6 of v 7 rshift 1 and to c  v 1 lshift 1 or $ff and to r endof                 \ SLL
      7 of v 1 and to c  v 1 rshift to r endof                                       \ SRL
   endcase
   r zszp c or zf!  r ;

: zdaa ( -- )
   za@ zf@ 0 0 { a f adj c }
   f 1 and to c
   f $10 and  a $0f and 9 > or  if 6 to adj then
   c  a $99 > or if adj $60 or to adj  1 to c then
   f $02 and if a adj - else a adj + then $ff and
   dup za!  zszp
   f $02 and or
   f $02 and if f $10 and  a $0f and 6 < and  else a $0f and 9 > then
   if $10 or then
   c or zf! ;

: zadd16 ( v -- )                        \ ADD HL,v (or IX, IY)
   zhl@ 0 { v h r }
   h v + to r
   zf@ $c4 and
   h v xor r xor 8 rshift $10 and or
   r 8 rshift $28 and or
   r $10000 and if 1 or then
   zf! r zhl! ;
: zadc16 ( v c sub -- )                  \ ADC HL,v and SBC HL,v
   4 zpair@ 0 { v c sub h r }
   sub if h v - c - to r else h v + c + to r then
   r $ffff and 8 rshift $a8 and
   r $ffff and 0= if $40 or then
   h v xor r xor 8 rshift $10 and or
   sub if
      h v xor h r xor and $8000 and if $04 or then  $02 or
   else
      h r xor v r xor and $8000 and if $04 or then
   then
   r $10000 and if 1 or then
   zf!  r 4 zpair! ;

: zcc ( y -- f )
   zf@ swap case
      0 of $40 and 0= endof   1 of $40 and 0<> endof
      2 of 1 and 0= endof     3 of 1 and 0<> endof
      4 of $04 and 0= endof   5 of $04 and 0<> endof
      6 of $80 and 0= endof   7 of $80 and 0<> endof
   endcase ;
: zjr ( f -- )   zf8 zsext swap if 5 zt+ zpc @ + $ffff and zpc ! else drop then ;

\ ---- the CB prefix: op is the opcode, ea the address or -1 for the register z of op ----
: zcb-run ( op ea -- )
   0 0 0 0 0 { op ea x y z v r }
   op 6 rshift to x   op 3 rshift 7 and to y   op 7 and to z
   ea 0< if z zr@ else ea zm@ then to v
   x 0 = if y v zrot to r then
   x 1 = if
      v 1 y lshift and 0=
      zf@ 1 and $10 or  v $28 and or
      over if $44 or then
      y 7 = if v $80 and  else 0 then  swap 0= if or else drop then
      zf!  v to r
   then
   x 2 = if v 1 y lshift invert and to r then
   x 3 = if v 1 y lshift or to r then
   x 1 <> if
      ea 0< if r z zr! else  r ea zm!  z 6 <> if r z zr! then  then
   then ;
: zcb ( -- )
   zpre @ if  zea zf8 swap  over 6 rshift 1 = if 8 else 11 then zt+  zcb-run exit then
   zf8 dup 7 and 6 = if
      dup 6 rshift 1 = if 12 else 15 then zt+  4 zpair@
   else 8 zt+ -1 then
   zcb-run ;

\ ---- the ED prefix ----
: zdir ( -- n ) zy @ 1 and if -1 else 1 then ;
: zhl+ ( n -- ) 4 zpair@ + $ffff and 4 zpair! ;
: zde+ ( n -- ) 2 zpair@ + $ffff and 2 zpair! ;
: zbc-1 ( -- f ) 0 zpair@ 1- $ffff and dup 0 zpair! 0<> ;
: zldi ( -- f )                          \ f: BC is not 0 afterwards
   4 zpair@ zm@ 0 0 { v n nz }
   v 2 zpair@ zm!  zdir zhl+  zdir zde+
   v za@ + to n
   zbc-1 to nz
   zf@ $c1 and  n 2 and if $20 or then  n 8 and or  nz if $04 or then  zf!
   nz ;
: zcpi ( -- f )                          \ f: BC is not 0 and no match
   za@ 4 zpair@ zm@ 0 0 0 0 { a v r h n nz }
   a v - $ff and to r   a v xor r xor $10 and to h
   zdir zhl+
   r h if 1 else 0 then - to n
   zbc-1 to nz
   zf@ 1 and $02 or  r $80 and or  r 0= if $40 or then  h or
   n 2 and if $20 or then  n 8 and or  nz if $04 or then  zf!
   nz r 0<> and ;
: zbflags ( b -- )                       \ flags after INI, IND, OUTI, OUTD: B is the new B
   dup 0= if $40 else dup $80 and then  $02 or  swap $28 and or zf! ;
: zini ( -- f )                          \ f: B is not 0
   0 zpair@ z-in  4 zpair@ zm!
   zdir zhl+  0 zr@ 1- $ff and dup 0 zr!  zbflags  0 zr@ 0<> ;
: zouti ( -- f )
   4 zpair@ zm@  0 zr@ 1- $ff and dup 0 zr!  zbflags
   0 zpair@ z-out  zdir zhl+  0 zr@ 0<> ;
: zblock ( -- )                          \ y 4 to 7 = I, D, IR, DR; z 0 to 3 = LD, CP, IN, OUT
   zz @ case
      0 of zldi endof
      1 of zcpi endof
      2 of zini endof
      3 of zouti endof
      0 swap
   endcase
   zy @ 6 >= and if 5 zt+ -2 zpc +!  zpc @ $ffff and zpc ! then ;
: zim! ( -- )  zy @ 3 and  case  0 of 0 endof  1 of 0 endof  2 of 1 endof  3 of 2 endof  endcase  zim ! ;
: zrdld ( -- )                           \ RRD (y 4) and RLD (y 5)
   4 zpair@ zm@ za@ 0 { m a n }
   zy @ 4 = if
      m 4 rshift  a $0f and 4 lshift or $ff and  4 zpair@ zm!
      a $f0 and  m $0f and or to n
   else
      m 4 lshift  a $0f and or $ff and  4 zpair@ zm!
      a $f0 and  m 4 rshift or to n
   then
   n za!  n zszp  zf@ 1 and or zf! ;
: zld-ir ( v -- )                        \ LD A,I and LD A,R flags
   dup za!  zszxy  zf@ 1 and or  ziff2 @ if $04 or then  zf! ;
\ the T-states of the ED opcodes (a repeating block instruction adds 5 in zblock)
: zed-cyc ( x -- )
   case
      1 of
         zz @ case
            0 of 12 endof  1 of 12 endof  2 of 15 endof  3 of 20 endof
            4 of 8 endof  5 of 14 endof  6 of 8 endof
            7 of zy @ 4 < if 9 else zy @ 6 < if 18 else 8 then then endof
         endcase
      endof
      2 of zy @ 4 >= zz @ 4 < and if 16 else 8 then endof
      8 swap
   endcase zt+ ;
: zed ( -- )
   0 zpre !
   zf8 dup 3 rshift 7 and zy !  dup 7 and zz !
   zy @ 1 rshift zp !  zy @ 1 and zq !
   dup 6 rshift zed-cyc
   6 rshift case
      1 of
         zz @ case
            0 of 0 zpair@ z-in
                 zy @ 6 <> if dup zy @ zr! then
                 zszp zf@ 1 and or zf! endof
            1 of zy @ 6 = if 0 else zy @ zr@ then  0 zpair@ z-out endof
            2 of zp @ zrp@  zf@ 1 and  zq @ 0= if -1 else 0 then  zadc16 endof
            3 of zf16 zq @ if zm16@ zp @ zrp! else zp @ zrp@ swap zm16! then endof
            4 of za@ 0 za! 0 -1 z-sub endof
            5 of zpop z-pc!  ziff2 @ ziff1 ! endof
            6 of zim! endof
            7 of
               zy @ case
                  0 of za@ zi ! endof
                  1 of za@ zrr ! endof
                  2 of zi @ zld-ir endof
                  3 of zrr @ $ff and zld-ir endof
                  4 of zrdld endof
                  5 of zrdld endof
               endcase
            endof
         endcase
      endof
      2 of  zy @ 4 >= zz @ 4 < and if zblock then  endof
   endcase ;

\ ---- the main table ----
: zexs ( i -- )                          \ swaps a register with its shadow
   dup cells zr + @  over cells zr2 + @  2 pick cells zr + !  swap cells zr2 + ! ;
: zrota ( y -- )                         \ RLCA RRCA RLA RRA
   za@ zf@ 0 0 { y a f r c }
   y case
      0 of a 7 rshift to c  a 1 lshift c or $ff and to r endof
      1 of a 1 and to c  a 1 rshift c 7 lshift or to r endof
      2 of a 7 rshift to c  a 1 lshift f 1 and or $ff and to r endof
      3 of a 1 and to c  a 1 rshift f 1 and 7 lshift or to r endof
   endcase
   r za!  f $c4 and  r $28 and or  c or zf! ;

: zx0-7 ( -- )                           \ the opcodes 07 0F 17 1F 27 2F 37 3F
   zy @ 4 < if zy @ zrota exit then
   zy @ case
      4 of zdaa endof
      5 of za@ invert $ff and dup za!  zf@ $c5 and  $12 or  swap $28 and or zf! endof
      6 of zf@ $c4 and  1 or  za@ $28 and or zf! endof
      7 of zf@ 1 and  zf@ $c4 and  over if $10 or else 1 or then  za@ $28 and or  nip zf! endof
   endcase ;
: zx0 ( -- )
   zz @ case
      0 of
         zy @ case
            0 of endof
            1 of 6 zexs 7 zexs endof
            2 of 0 zr@ 1- $ff and dup 0 zr!  0<> zjr endof
            3 of -1 zjr endof
            4 of zy @ 4 - zcc zjr endof
            5 of zy @ 4 - zcc zjr endof
            6 of zy @ 4 - zcc zjr endof
            7 of zy @ 4 - zcc zjr endof
         endcase
      endof
      1 of
         zq @ if zp @ zrp@ zadd16 else zf16 zp @ zrp! then
      endof
      2 of
         zq @ 0= if
            zp @ case
               0 of za@ 0 zpair@ zm! endof
               1 of za@ 2 zpair@ zm! endof
               2 of zhl@ zf16 zm16! endof
               3 of za@ zf16 zm! endof
            endcase
         else
            zp @ case
               0 of 0 zpair@ zm@ za! endof
               1 of 2 zpair@ zm@ za! endof
               2 of zf16 zm16@ zhl! endof
               3 of zf16 zm@ za! endof
            endcase
         then
      endof
      3 of zp @ zrp@  zq @ if 1- else 1+ then  zp @ zrp! endof
      4 of zy @ 6 = if zea dup zm@ zinc swap zm! else zy @ zget zinc zy @ zput then endof
      5 of zy @ 6 = if zea dup zm@ zdec swap zm! else zy @ zget zdec zy @ zput then endof
      6 of zy @ 6 = if zea zf8 swap zm!  zpre @ if -3 zt+ then else zf8 zy @ zput then endof
      7 of zx0-7 endof
   endcase ;
: zx1 ( -- )                             \ LD r,r' and HALT
   zy @ 6 = zz @ 6 = and if 1 zhalt ! exit then
   zz @ 6 = if zea zm@ zy @ zr! exit then
   zy @ 6 = if zz @ zr@ zea zm! exit then
   zz @ zget zy @ zput ;
: zx2 ( -- )
   zz @ 6 = if zea zm@ else zz @ zget then  zy @ swap zalu ;
: zx3 ( -- )
   zz @ case
      0 of zy @ zcc if 6 zt+ zpop z-pc! then endof
      1 of
         zq @ 0= if zpop zp @ zrp2!
         else zp @ case
            0 of zpop z-pc! endof
            1 of 0 zexs 1 zexs 2 zexs 3 zexs 4 zexs 5 zexs endof
            2 of zhl@ z-pc! endof
            3 of zhl@ z-sp! endof
         endcase then
      endof
      2 of zf16 zy @ zcc if z-pc! else drop then endof
      3 of
         zy @ case
            0 of zf16 z-pc! endof
            1 of zcb endof
            2 of za@ zf8 za@ 8 lshift or z-out endof
            3 of zf8 za@ 8 lshift or z-in za! endof
            4 of zsp @ zm16@ zhl@ zsp @ zm16! zhl! endof
            5 of 2 zpair@ 4 zpair@ 2 zpair! 4 zpair! endof
            6 of 0 ziff1 ! 0 ziff2 ! endof
            7 of 1 ziff1 ! 1 ziff2 ! endof
         endcase
      endof
      4 of zf16 zy @ zcc if 7 zt+ zpc @ zpush z-pc! else drop then endof
      5 of
         zq @ 0= if zp @ zrp2@ zpush
         else zp @ 0= if zf16 zpc @ zpush z-pc! then
              zp @ 2 = if zed then
         then
      endof
      6 of zf8 zy @ swap zalu endof
      7 of zpc @ zpush  zy @ 8 * z-pc! endof
   endcase ;


\ the table of T-states of the main opcodes (a prefix adds 4, (IX+d) 8 more, see zea)
: zcyc-calc ( op -- n )
   dup 6 rshift over 3 rshift 7 and rot 7 and 0 { x y z n }
   x 0 = if
      z case
         0 of y 4 < if y 2 = if 8 else y 3 = if 7 else 4 then then else 7 then to n endof
         1 of y 1 and if 11 else 10 then to n endof
         2 of y 1 rshift case 0 of 7 endof 1 of 7 endof 2 of 16 endof 3 of 13 endof endcase to n endof
         3 of 6 to n endof
         4 of y 6 = if 11 else 4 then to n endof
         5 of y 6 = if 11 else 4 then to n endof
         6 of y 6 = if 10 else 7 then to n endof
         7 of 4 to n endof
      endcase
   then
   x 1 = if
      y 6 = z 6 = and if 4 else y 6 = z 6 = or if 7 else 4 then then to n
   then
   x 2 = if z 6 = if 7 else 4 then to n then
   x 3 = if
      z case
         0 of 5 to n endof
         1 of y 1 and if y 1 rshift case 0 of 10 endof 1 of 4 endof 2 of 4 endof 3 of 6 endof endcase else 10 then to n endof
         2 of 10 to n endof
         3 of y case 0 of 10 endof 1 of 0 endof 2 of 11 endof 3 of 11 endof 4 of 19 endof 5 of 4 endof 6 of 4 endof 7 of 4 endof endcase to n endof
         4 of 10 to n endof
         5 of y 1 and if y 1 rshift case 0 of 17 endof 1 of 4 endof 2 of 0 endof 3 of 4 endof endcase else 11 then to n endof
         6 of 7 to n endof
         7 of 11 to n endof
      endcase
   then
   n ;
: z-cycle-table ( -- )   256 0 do  i zcyc-calc  zcyc i + c!  loop ;
z-cycle-table

: z-step ( -- )                          \ one instruction (nothing when halted)
   zhalt @ if exit then
   0 zpre !  zf8  zrr @ 1+ zrr !
   begin dup $dd = over $fd = or while
      $dd = if 1 else 2 then zpre !  zf8  zrr @ 1+ zrr !  4 zt+
   repeat
   dup zcyc + c@ zt+
   dup 3 rshift 7 and zy !  dup 7 and zz !
   zy @ 1 rshift zp !  zy @ 1 and zq !
   6 rshift case
      0 of zx0 endof
      1 of zx1 endof
      2 of zx2 endof
      3 of zx3 endof
   endcase ;

: z-int ( -- f )                         \ a maskable interrupt; f is true when it was taken
   ziff1 @ 0= if 0 exit then
   0 zhalt !  0 ziff1 !  0 ziff2 !
   zpc @ zpush
   zim @ 2 = if  19 zt+  zi @ 8 lshift $ff or zm16@ z-pc!  else  13 zt+  $38 z-pc!  then
   -1 ;

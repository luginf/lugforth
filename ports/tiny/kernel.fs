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

\ The kernel of lugforth-tiny: what must exist before a Forth source can be read.
\ meta.fs makes the image from this file; it knows : ; immediate, if else then,
\ begin while repeat until again, ['] [char], variable, constant, buffer, code
\ (a primitive) and (slot), the hole of execute.

code exit 1   code @ 2    code ! 3    code sp@ 4   code rp@ 5
code 0= 6     code + 7    code nand 8
code key 9    code emit 10

\ ---- without literals: lit does not exist yet ----
: dup     sp@ @ ;
: k-1     sp@ dup dup nand nand ;   \ x and not x is never true
: k1      k-1 k-1 + dup nand ;
: k8      k1 dup + dup + dup + ;
: cell+   k8 + ;
: drop    sp@ cell+ k8 ! ;          \ the data stack pointer is at 8
: over    sp@ cell+ @ ;
: swap    over over sp@ cell+ cell+ cell+ ! sp@ cell+ ! ;
: branch  rp@ @ dup @ + rp@ ! ;     \ the offset follows the call
: lit     rp@ @ dup cell+ rp@ ! @ ; \ so does the number

\ ---- numbers can be written from here ----
: invert  dup nand ;
: and     nand invert ;
: or      invert swap invert nand ;
: negate  invert 1 + ;
: -       negate + ;
: =       - 0= ;
: 0branch   0= rp@ @ @ 8 - and rp@ @ + 8 + rp@ ! ;

\ the return stack pointer is at 16
: r>      rp@ 8 + @   rp@ @ rp@ 8 + !   rp@ 8 + 16 ! ;
: >r      rp@ 8 - 16 !   rp@ 8 + @ rp@ !   rp@ 8 + ! ;
: r@      rp@ 8 + @ ;

: 1+      1 + ;
: 1-      -1 + ;
: 2dup    over over ;
: 2drop   drop drop ;
: rot     >r swap r> swap ;
: nip     swap drop ;
: xor     over over nand dup >r nand swap r> nand nand ;
: 0<      $8000000000000000 and 0= 0= ;
: <       2dup xor 0< if drop 0< else - 0< then ;
: u<      2dup xor 0< if nip 0< else - 0< then ;
: +!      dup @ rot + swap ! ;

\ bytes, from cells: the processor reads a cell anywhere
: c@      @ 255 and ;
: c!      dup @ -256 and rot 255 and or swap ! ;

variable state
variable base
variable latest
variable dp
variable >in
variable src
variable #src
1024 buffer tib

: here    dp @ ;
: allot   dp +! ;
: ,       here ! 8 allot ;
: c,      here c! 1 allot ;
: aligned   7 + -8 and ;
: align   here aligned dp ! ;
: /string   dup >r - swap r> + swap ;
: type    begin dup while over c@ emit 1 /string repeat 2drop ;

\ ---- the input ----
: refill  0 begin key dup 10 = 0= while over tib + c! 1+ repeat drop
          #src ! tib src ! 0 >in ! ;
: source  src @ #src @ ;
: more?   >in @ #src @ = 0= ;
: char@   src @ >in @ + c@ ;
: blank?  dup 32 = swap 224 and 0= or ;
: skip-blanks   begin more? if char@ blank? else 0 then while 1 >in +! repeat ;
: parse-name  ( -- a n )
   skip-blanks >in @
   begin more? if char@ blank? 0= else 0 then while 1 >in +! repeat
   >in @ over - swap src @ + swap
   more? if 1 >in +! then ;

\ ---- the dictionary: link, length with the flags, name, code field ----
\ 128 in the length: immediate; 64: hidden (no name is that long, so it never matches)
: fold    dup 65 - 26 u< if 32 or then ;
variable fa   variable fn   variable fh
: name=   fh @ 8 + c@ 127 and fn @ = if
             fn @ begin dup while
                1- dup fa @ + c@ fold  over fh @ 9 + + c@ = 0= if drop 0 exit then
             repeat drop -1
          else 0 then ;
: xt-of   dup 8 + c@ 63 and + 16 + -8 and ;
: (find)  ( a n -- a n 0 | xt 1 | xt -1 )
   fn ! fa !  latest @
   begin dup while
      fh !
      name= if fh @ xt-of  fh @ 8 + c@ 128 and if 1 else -1 then exit then
      fh @ @
   repeat drop fa @ fn @ 0 ;

\ ---- numbers: * by shifts and additions ----
variable mm
: *       0 >r 1 mm !
          begin dup while
             dup mm @ and if over r> + >r mm @ invert and then
             swap dup + swap  mm @ dup + mm !
          repeat 2drop r> ;
: digit?   fold dup 48 - 10 u< if 48 - else dup 97 - 26 u< if 87 - else drop -1 then then ;
variable na   variable nn   variable nv   variable ng   variable nb
: first   na @ c@ ;
: step    1 na +!  -1 nn +! ;
: number  ( a n -- x -1 | 0 )
   nn ! na !  base @ nb !
   nn @ 3 = if first 39 = if na @ 2 + c@ 39 = if na @ 1+ c@ -1 exit then then then
   nn @ if first 35 = if 10 nb ! step else
           first 36 = if 16 nb ! step else
           first 37 = if 2 nb ! step then then then then
   0 ng !  nn @ if first 45 = if -1 ng ! step then then
   nn @ 0= if 0 exit then
   0 nv !
   begin nn @ while
      first digit?  dup nb @ u< 0= if drop 0 exit then
      nv @ nb @ * + nv !  step
   repeat
   nv @ ng @ if negate then -1 ;

\ ---- the compiler ----
: noop ;
: execute   (slot) ;
: header  ( a n -- )
   align here >r latest @ ,  dup c,
   begin dup while over c@ fold c, 1 /string repeat 2drop
   align r> latest ! ;
: :       parse-name header 0 ,  latest @ 8 + dup c@ 64 or swap c!  -1 state ! ;
: ;       ['] exit ,  latest @ 8 + dup c@ 191 and swap c!  0 state ! ; immediate
: literal   ['] lit , , ; immediate

\ ---- the interpreter ----
variable s0
: immediate   latest @ 8 + dup c@ 128 or swap c! ;
: \           #src @ >in ! ; immediate
: (           begin more? if char@ 41 = 0= else 0 then while 1 >in +! repeat  1 >in +! ; immediate
: ?type       type 63 emit 10 emit ;
: unknown     ?type  s0 @ 8 !  0 state !  #src @ >in ! ;   \ empty the stack, drop the line
: handle  ( a n -- )
   (find) dup if
      1 = state @ 0= or if execute else , then
   else drop 2dup number if
      nip nip state @ if literal then
   else unknown then then ;
: interpret   begin parse-name dup while handle repeat 2drop ;
\ cell 0 is set by main.c when someone types: then say ok after each line
: quit        begin refill interpret  0 @ if 111 emit 107 emit 10 emit then  again ;

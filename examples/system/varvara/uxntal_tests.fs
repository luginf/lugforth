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

( Tests of the assembler uxntal.fs )
\
\   lugforth examples/system/varvara/uxntal_tests.fs        (from the root of the repository)
\
\ Small sources with the bytes they give, the errors, and the .tal files of this folder
\ against the .rom that uxnasm made of them. A bigger check was done by hand:
\ writhdeck.tal and writhdeck-cli.tal (4573 lines, ROMs of 16 KB) give the very same
\ bytes, symbols and messages as uxnasm of 2025-01-15.

: tal-library ;
needs uxntal.fs
also uxntal

variable passed  variable failed
: ok ( f a n -- )   rot if 2drop 1 passed +! else ." FAILED: " type cr 1 failed +! then ;

create want 300 allot  variable wn
: parse-want ( a n -- )   \ hexadecimal bytes
   0 wn !  sn @ >r  sa @ >r  sn !  sa !
   begin next-token dup while hexval want wn @ + c! 1 wn +! repeat 2drop
   r> sa !  r> sn ! ;
variable ts-a  variable ts-n
: asm= ( a n "hex bytes" -- )   \ the source gives these bytes
   ts-n !  ts-a !  10 parse parse-want
   ts-a @ ts-n @ ['] assemble-text catch if ." (error) " 0 else
     rom-bytes want wn @ compare 0= then
   ts-a @ ts-n @ ok ;
: asm-fails ( a n -- )   \ the source is refused
   2dup ." (an error is expected) " ['] assemble-text catch 0<> -rot ok ;

\ literals, and every kind of byte
s" #12"                         asm= 80 12
s" #1234"                       asm= a0 12 34
s" 12 3456 ab"                  asm= 12 34 56 ab
s" BRK INC"                     asm= 00 01
s\" \"abc \"d"                  asm= 61 62 63 64
\ the opcodes and their modes
s" ADD ADD2 ADDr ADD2k ADDkr"   asm= 18 38 58 b8 d8
s" LIT LIT2 LITr LIT2r"         asm= 80 a0 c0 e0
s" INC POP NIP SWP ROT DUP OVR EQU"  asm= 01 02 03 04 05 06 07 08
s" NEQ GTH LTH JMP JCN JSR STH LDZ"  asm= 09 0a 0b 0c 0d 0e 0f 10
s" STZ LDR STR LDA STA DEI DEO ADD"  asm= 11 12 13 14 15 16 17 18
s" SUB MUL DIV AND ORA EOR SFT"      asm= 19 1a 1b 1c 1d 1e 1f
s" JCI 0001 JMI 0002 JSI 0003"       asm= 20 00 01 40 00 02 60 00 03
\ labels: backwards and forwards, the ways to name an address
s" |0100 @here ;here ;there @there"           asm= a0 01 00 a0 01 06
s" |00 @zp |0100 @here .zp ,here -zp _here =here"  asm= 80 00 80 fb 00 f9 01 00
s" |00 @zp |0110 @here .zp ,here"             asm= 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 80 00 80 fb
s" |0100 !here ?here here @here"              asm= 40 00 06 20 00 03 60 00 00
\ padding: the bytes skipped are zero, trailing zeros are not written
s" |0100 01 |0104 02"          asm= 01 00 00 00 02
s" |0100 01 $3 02"             asm= 01 00 00 00 02
s" |0100 01 |0108 00 00"       asm= 01
\ a reference counts whole in the length, zeros included
s" |00 @zp |0100 01 -zp"        asm= 01 00
s" |0100 @here =here 00 00"     asm= 01 00
\ sublabels and scope
s" |0100 @here &x 01 @there &x 02 ,here/x ,&x"  asm= 01 02 80 fb 80 fa
\ macros, comments, brackets
s" %dbl { DUP ADD } #01 dbl"                    asm= 80 01 06 18
s" %m ( n -- n ) { #01 } ( a comment ( nested ) ) m [ m ]"  asm= 80 01 80 01
s" %one { #01 } %two { one one } two"           asm= 80 01 80 01
\ lambdas
s" |0100 ?{ 01 } 02"            asm= 20 00 01 01 02
s" |0100 !{ ?{ 01 } 02 } 03"   asm= 40 00 05 20 00 01 01 02 03

\ what Drifblim (the new assembler written in Uxntal) has: modes repeated, a label as a pad,
\ a macro named scope/name and called /name, ?{ inside a macro body
s" INCkkrr ADDrrkk"                     asm= c1 d8
s" |0108 @tgt |0100 01 |tgt 02"         asm= 01 00 00 00 00 00 00 00 02
s" @sc %sc/dbl { DUP ADD } #01 /dbl"    asm= 80 01 06 18
s" %m { #00 ?{ #01 } } m"               asm= 80 00 20 00 02 80 01

\ the errors
s" ;nowhere"          asm-fails
s" @here @here"       asm-fails
s" @ab"               asm-fails
s" |00 01"            asm-fails
s" #123"              asm-fails
s" %m { #01"          asm-fails
s" ?{ 01"             asm-fails
s" |0100 @here $200 ,here"  asm-fails
s" %add2 { ADD }"     asm-fails
s" @-1234"            asm-fails
s" %here { ADD } @here"  asm-fails
s" @here %here { ADD }"  asm-fails
s\" @here \""        asm-fails

\ the .tal files of this folder, against the .rom that uxnasm built from them
create rbuf $2000 allot   create fname 200 allot   variable fn#
: fn+ ( a n -- )   dup >r  fname fn# @ + swap cmove  r> fn# +! ;
: path ( name-a name-n ext-a ext-n -- a n )   2>r  0 fn# !  s" examples/system/varvara/" fn+ fn+  2r> fn+  fname fn# @ ;
: file-bytes ( a n -- a2 n2 )   \ the file, or 0 0 when it is not there
   r/o open-file if drop 0 0 exit then
   >r rbuf $2000 r@ read-file throw  r> close-file throw  rbuf swap ;
variable nm-a  variable nm-n
: check-rom ( "name" -- )
   parse-name nm-n ! nm-a !
   nm-a @ nm-n @ s" .rom" path file-bytes dup 0= if 2drop ." (no .rom here: run from the root of the repository) " exit then
   2>r  nm-a @ nm-n @ s" .tal" path assemble-file  2r>
   rom-bytes compare 0=  nm-a @ nm-n @ ok ;
check-rom boot
check-rom devtest
check-rom tone

\ acid.tal (the Uxntal conformance test of Drifblim, see NOTICE): 1005 bytes as Drifblim makes
\ them, then it runs in the Uxn CPU of uxn.fs and each of its 20 sections prints "pass"
needs uxn.fs
also uxn
create cout $400 allot   variable cout#
: capture-deo ( p -- )   $0f and 8 = if $18 dev@ cout cout# @ + c! 1 cout# +! then ;
: count-pass ( -- n )   0  cout# @ 5 - 0 max 0 ?do cout i + 5 s"  pass" compare 0= if 1+ then loop ;
: check-acid ( -- )
   s" examples/system/varvara/acid.tal" ['] assemble-file catch if
     ." (no acid.tal here: run from the root of the repository) " exit then
   rom-bytes nip 1005 = s" acid.tal gives 1005 bytes" ok
   rom-bytes load-bytes  ['] plain-dei ['] capture-deo 1 device!  0 cout# !  $100 eval
   count-pass 20 = s" acid.tal: 20 sections pass" ok ;
check-acid
previous

failed @ 0= if ." PASS: " passed @ . ." tests" else ." FAIL: " failed @ . ." of " passed @ failed @ + . then cr
failed @ 0<> terminate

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

\ The Forth versions of lib/didactic.fs against the primitives in C: the same
\ results for the same values.   lugforth common/primitives_tests.fs

needs testing.fs

include ../lib/didactic.fs
also lugforth also internals

vocabulary primitives-tests
also primitives-tests definitions

( ---- Running a word on arguments, keeping all it leaves ---- )
create args 4 cells allot   0 value #args
create got-c 8 cells allot  create got-f 8 cells allot
0 value base-depth   0 value running   0 value out-buf
: run ( xt buf -- n )   \ n cells left by xt, kept in buf
   swap to running  to out-buf
   depth to base-depth
   #args 0 ?do args i cells + @ loop
   running execute
   depth base-depth -  dup 0 < if drop -1 exit then
   dup 0 ?do swap out-buf i cells + ! loop ;
: same-run? ( xt-c xt-f -- f )
   got-f run >r  got-c run r> over <> if drop 0 exit then
   -1 swap 0 ?do got-c i cells + @ got-f i cells + @ = and loop ;

( ---- The values ---- )
-1 1 rshift constant max-n   max-n invert constant min-n
create values 0 , 1 , -1 , 2 , -2 , 7 , -13 , 100 , 65535 , max-n , min-n ,
11 constant #values
: value@ ( i -- n )   values swap cells + @ ;

variable checked   variable wrong
: report ( xt-c f -- )
   1 checked +!
   if drop exit then
   1 wrong +!  ." differs: " >name type ."  for "
   #args 0 ?do args i cells + @ . loop cr ;
: check1 {: c f :}   1 to #args
   #values 0 do i value@ args !  c f same-run? c swap report loop ;
: check2 {: c f skip0 :}   2 to #args
   #values 0 do #values 0 do
     j value@ args !  i value@ args cell+ !
     skip0 if i value@ 0=  j value@ min-n = i value@ -1 = and or else 0 then
     0= if c f same-run? c swap report then
   loop loop ;
: check3 {: c f skip0 :}   3 to #args
   8 0 do 8 0 do 8 0 do
     k value@ args !  j value@ args cell+ !  i value@ args 2 cells + !
     skip0 i value@ 0= and 0= if c f same-run? c swap report then
   loop loop loop ;

\ xt of the C word and of the Forth one, for the name that follows. testing.fs has its
\ own >in: the one of the input is read in the system area.
: input-offset ( -- a )   'sys 12 cells + ;
: both ( "name" -- xt-c xt-f )   \ evaluate: a vocabulary is immediate
   input-offset @ >r  '  r> input-offset !
   s" also primitives-in-forth" evaluate  '  previous ;
\ In a definition: the two xts as literals. The tests are compiled, because run-tests
\ does `only forth` before each one.
: both: ( "name" )   postpone [  both  postpone ]  swap aliteral aliteral ; immediate

: test-primitives-one-argument
   0 wrong !
   both: invert check1   both: negate check1   both: 1+ check1   both: 1- check1
   both: 2* check1   both: 2/ check1   both: 4* check1   both: 4/ check1
   both: 0<> check1   both: abs check1   both: ?dup check1   both: cells check1
   both: cell+ check1   both: cell/ check1
   wrong @ 0 =assert ;

: test-primitives-two-arguments
   0 wrong !
   both: nip 0 check2   both: 2dup 0 check2   both: 2drop 0 check2
   both: * 0 check2   both: - 0 check2   both: = 0 check2   both: <> 0 check2
   both: < 0 check2   both: > 0 check2   both: <= 0 check2   both: >= 0 check2
   both: min 0 check2   both: max 0 check2
   both: / -1 check2   both: mod -1 check2   both: /mod -1 check2
   wrong @ 0 =assert ;

: test-primitives-three-arguments
   0 wrong !
   both: rot 0 check3   both: -rot 0 check3   both: 3dup 0 check3
   both: */ -1 check3
   wrong @ 0 =assert ;

: constant? ( xt-c xt-f -- )   2dup same-run? nip report ;
: test-primitives-constants
   0 wrong !   0 to #args
   both: bl constant?   both: nl constant?
   wrong @ 0 =assert ;

: test-primitives-system-area   \ not >in: testing.fs has its own; see input-offset
   0 wrong !   0 to #args
   both: 'heap constant?   both: current constant?   both: 'context constant?
   both: 'latestxt constant?   both: 'notfound constant?
   both: 'heap-start constant?   both: 'heap-size constant?
   both: 'stack-cells constant?   both: 'boot constant?   both: 'boot-size constant?
   both: 'tib constant?   both: #tib constant?   both: state constant?
   both: base constant?   both: 'argc constant?   both: 'argv constant?
   both: 'runner constant?   both: 'throw-handler constant?
   both: context constant?   both: latestxt constant?   both: here constant?
   wrong @ 0 =assert ;

( ---- Memory: the same writes on two buffers ---- )
create mem-c 64 allot   create mem-f 64 allot
: mem-reset   64 0 do i mem-c i + c!  i mem-f i + c! loop ;
: mem-same? ( -- f )   mem-c 64 mem-f 64 compare 0= ;

also primitives-in-forth
: f-fill fill ;   : f-cmove cmove ;   : f-cmove> cmove> ;   : f-erase erase ;   : f-blank blank ;
: f-+! +! ;   : f-2! 2! ;   : f-2@ 2@ ;   : f-fill32 fill32 ;   : f-, , ;   : f-c, c, ;
: f-here here ;   : f-allot allot ;   : f-aligned aligned ;   : f-align align ;
: f->name >name ;   : f->size >size ;   : f->link >link ;   : f->flags >flags ;   : f->params >params ;
previous

: test-primitives-memory
   mem-reset   mem-c 8 + 16 65 fill   mem-f 8 + 16 65 f-fill   mem-same? assert
   mem-reset   mem-c 3 + 0 65 fill   mem-f 3 + 0 65 f-fill   mem-same? assert
   mem-reset   mem-c mem-c 4 + 20 cmove   mem-f mem-f 4 + 20 f-cmove   mem-same? assert
   mem-reset   mem-c mem-c 4 + 20 cmove>   mem-f mem-f 4 + 20 f-cmove>   mem-same? assert
   mem-reset   mem-c 5 erase   mem-f 5 f-erase   mem-same? assert
   mem-reset   mem-c 5 + 7 blank   mem-f 5 + 7 f-blank   mem-same? assert
   mem-reset   -5 mem-c +!   -5 mem-f f-+!   mem-same? assert
   mem-reset   11 22 mem-c 2!   11 22 mem-f f-2!   mem-same? assert
   mem-c 2@ mem-c f-2@  rot =assert  =assert
   mem-reset   mem-c 4 $01020304 fill32   mem-f 4 $01020304 f-fill32   mem-same? assert ;

: test-primitives-dictionary
   here f-here =assert
   here  dup 7 ,    here swap - cell =assert   @ 7 =assert
   here  dup 8 f-,  here swap - cell =assert   @ 8 =assert
   here 3 c,   here swap - 1 =assert   here 3 f-c,   here swap - 1 =assert
   align here f-aligned here =assert
   13 aligned 13 f-aligned =assert ;

\ words made by the Forth versions of the defining words
also primitives-in-forth
variable f-var   37 constant f-con
previous
: test-primitives-defining
   f-var @ 0 =assert   5 f-var !  f-var @ 5 =assert   f-con 37 =assert ;

: same-header? {: xt :}
   xt >name  xt f->name  rot =assert  =assert
   xt >size   xt f->size   =assert
   xt >link   xt f->link   =assert
   xt >flags  xt f->flags  =assert
   xt >params xt f->params =assert ;
: test-primitives-headers
   ['] nip same-header?   ['] mem-reset same-header?   ['] e: same-header? ;

( ---- Floats: single precision ---- )
also primitives-in-forth
: f-fnip FNIP ;   : f-f- F- ;   : f-f> F> ;   : f-f<= F<= ;   : f-f>= F>= ;   : f-f<> F<> ;
: f-1/f 1/F ;   : f-sfloats SFLOATS ;   : f-sfloat+ SFLOAT+ ;   : f-pi PI ;   : f-fsqrt FSQRT ;
previous

create floats 0e sf, 1e sf, -1.5e sf, 2.5e sf, 100e sf, -1000e sf,
6 constant #floats
: float@ ( i -- ) ( F: -- r )   sfloats floats + sf@ ;
: check-floats {: a b :}
   a float@ b float@ fnip   a float@ b float@ f-fnip   f= assert
   a float@ b float@ f-     a float@ b float@ f-f-     f= assert
   a float@ b float@ f>     a float@ b float@ f-f>     =assert
   a float@ b float@ f<=    a float@ b float@ f-f<=    =assert
   a float@ b float@ f>=    a float@ b float@ f-f>=    =assert
   a float@ b float@ f<>    a float@ b float@ f-f<>    =assert ;
: close? ( F: a b -- ) ( -- f )   f- fabs 1e-4 f< ;
: test-primitives-floats
   #floats 0 do #floats 0 do j i check-floats loop loop
   3 float@ 1/f   3 float@ f-1/f   f= assert
   7 sfloats 7 f-sfloats =assert   100 sfloat+ 100 f-sfloat+ =assert
   pi f-pi close? assert   \ the literal and the C round apart
   2e fsqrt 2e f-fsqrt close? assert
   100e fsqrt 100e f-fsqrt close? assert ;

( ---- Floats: arrays, the same work on two sets of buffers ---- )
also primitives-in-forth
: f-vfill VFILL ;   : f-v+ V+ ;   : f-v- V- ;   : f-v* V* ;   : f-v/ V/ ;
: f-vscale VSCALE ;   : f-vaxpy VAXPY ;   : f-vsqrt VSQRT ;   : f-vclamp VCLAMP ;
: f-vdot VDOT ;   : f-vgather VGATHER ;   : f-vscatter+ VSCATTER+ ;
previous

8 constant vn
create va vn sfloats allot   create vb vn sfloats allot
create vc vn sfloats allot   create vd vn sfloats allot
create vidx 3 , 0 , 7 , 7 , 1 , 2 , 5 , 4 ,
: v-reset ( -- )   \ va and vb: values of floats, vc and vd: the same
   vn 0 do  i 1+ float@ va i sfloats + sf!  i 2 + #floats mod float@ fabs 0.5e f+ vb i sfloats + sf!
            i s>f vc i sfloats + sf!  i s>f vd i sfloats + sf!  loop ;
: v-same? ( -- f )   vc vn sfloats vd vn sfloats compare 0= ;
: v-close? ( -- f )   -1 vn 0 do vc i sfloats + sf@ vd i sfloats + sf@ close? and loop ;
: test-primitives-float-arrays
   v-reset  vc 5 3e vfill  vd 5 3e f-vfill  v-same? assert
   v-reset  va vb vc vn v+  va vb vd vn f-v+  v-same? assert
   v-reset  va vb vc vn v-  va vb vd vn f-v-  v-same? assert
   v-reset  va vb vc vn v*  va vb vd vn f-v*  v-same? assert
   v-reset  va vb vc vn v/  va vb vd vn f-v/  v-same? assert
   v-reset  va vc vn 2e -1e vscale  va vd vn 2e -1e f-vscale  v-same? assert
   v-reset  va vb vc vn 0.5e vaxpy  va vb vd vn 0.5e f-vaxpy  v-same? assert
   v-reset  vb vc vn vsqrt  vb vd vn f-vsqrt  v-close? assert
   v-reset  va vc vn -1e 2e vclamp  va vd vn -1e 2e f-vclamp  v-same? assert
   v-reset  va vb vn vdot  va vb vn f-vdot  close? assert
   v-reset  va vidx vc vn vgather  va vidx vd vn f-vgather  v-same? assert
   v-reset  va vidx vc vn vscatter+  va vidx vd vn f-vscatter+  v-same? assert
   v-reset  vc 0 7e vfill  vd 0 7e f-vfill  v-same? assert ;   \ nothing for n = 0

( ---- lib/didactic.fs is made from primitives.h: every FORTH line of it is there ---- )
\ From the root of the sources, as ninja runs this file.
65536 constant text-max
create h-text text-max allot   create fs-text text-max allot
: slurp {: a n buf -- u :}
   a n r/o open-file throw  buf text-max 2 pick read-file throw  swap close-file throw ;
: line-end ( a n -- i )   0 begin 2 pick over + c@ 10 <> while 1+ repeat nip nip ;
: forth-lines-missing ( -- n )
   s" common/primitives.h" h-text slurp   s" lib/didactic.fs" fs-text slurp
   {: hn fn :}
   0 0 {: seen missing :}
   h-text hn
   begin s\"   FORTH(\"" search while
      2dup line-end   ( a rest i )
      2 pick 9 +  over 9 - 4 -   \ the line without its macro call, 9 chars, and 4 at the end
      fs-text fn 2swap search 0= if missing 1+ to missing then 2drop
      seen 1+ to seen
      /string
   repeat 2drop
   seen 80 > assert   missing ;
: test-primitives-generated-file   forth-lines-missing 0 =assert ;

( ---- Turning the Forth versions on and off ---- )
: order-depth ( -- n )   get-order dup >r 0 ?do drop loop r> ;
: test-primitives-on-and-off
   order-depth >r
   s" forth definitions  primitives-forth  : sq-forth dup * ;  primitives-c  : sq-c dup * ;" evaluate
   order-depth r> =assert
   s" -7 sq-forth 49 =assert   -7 sq-c 49 =assert" evaluate
   \ the second cell of their bodies: the * each one calls
   s" ' sq-forth >body cell+ @  ' sq-c >body cell+ @  <> assert" evaluate ;

run-tests

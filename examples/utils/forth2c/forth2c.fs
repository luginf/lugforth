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

\ forth2c: a prototype translator of compiled words to C, for Lugforth on Linux (64 bits, needs cc).
\   include examples/utils/forth2c/forth2c.fs
\   : somme ( n -- s ) 0 swap 0 do i + loop ;
\   compile-c somme          \ somme now runs machine code; its callers too
\ The thread of the word (and of the words it calls) is walked, the depth of the stacks (data,
\ return, floats) is worked out at every instruction, and each stack cell becomes a C variable. The word is then
\ replaced in place. What cannot be translated is refused, and nothing changes. See README.md.

vocabulary forth2c
also internals also posix also forth2c definitions   \ searched first: our names win

\ ---- the code fields that say what an instruction is

create p-create
variable p-var
0 constant p-con
: p-maker create does> ;   p-maker p-does
: p-colon ;
: p-leave do leave loop ;
' p-create @ constant c-create
' p-var @ constant c-var
' p-con @ constant c-con
' p-colon @ constant c-colon
' p-does @ constant c-does
' p-does cell+ @ cell - @ constant x-does   \ compiled by DOES>, just before the part it starts
' p-leave cell+ cell+ @ constant x-leave    \ the run time LEAVE, hidden by the immediate one

: >code ( "name" -- code ) ' @ ;
>code dolit constant c-lit        >code doset constant c-set
>code branch constant c-branch    >code 0branch constant c-0branch
>code donext constant c-donext    ' p-colon cell+ @ @ constant c-exit   \ not ' exit: the one of the locals hides it
>code (do) constant c-do          >code (?do) constant c-?do
>code (loop) constant c-loop      >code (+loop) constant c-+loop
>code >r constant c->r            >code r> constant c-r>
>code r@ constant c-r@            >code rdrop constant c-rdrop
>code doflit constant c-flit
>code nop constant c-nop          \ then and begin leave a marker in the thread
' execute constant x-execute
' unloop constant x-unloop
' j constant x-j
' ?dup constant x-?dup
' pick constant x-pick
' local@ constant x-local@   ' local! constant x-local!   ' local+! constant x-local+!

\ ---- the words written as a line of C: $0 $1... are the cells taken, the deepest first,
\ and %0 %1... the floats taken

variable ops   0 ops !
: fop: ( pops pushes fpops fpushes "name" "C to the end of the line" -- )
  here >r  ops @ ,  >code ,  2swap swap , ,  swap , ,
  nl parse  dup ,  here swap dup allot cmove  align
  r> ops ! ;
: op: ( pops pushes "name" "C to the end of the line" -- ) 0 0 fop: ;
: op.next ( op -- op' ) @ ;            : op.code ( op -- n ) cell+ @ ;
: op.pops ( op -- n ) 2 cells + @ ;    : op.pushes ( op -- n ) 3 cells + @ ;
: op.fpops ( op -- n ) 4 cells + @ ;   : op.fpushes ( op -- n ) 5 cells + @ ;
: op.text ( op -- a n ) dup 7 cells + swap 6 cells + @ ;
: find-op ( code -- op | 0 )
  ops @ begin dup while 2dup op.code = if nip exit then op.next repeat nip ;

2 1 op: +        $0 += $1;
2 1 op: -        $0 -= $1;
2 1 op: *        $0 *= $1;
2 1 op: /        $0 = fl_div($0, $1);
2 1 op: mod      $0 = fl_mod($0, $1);
2 2 op: /mod     { c q = fl_div($0, $1); $0 = $0 - q * $1; $1 = q; }
3 1 op: */       $0 = fl_muldiv($0, $1, $2);
2 1 op: and      $0 &= $1;
2 1 op: or       $0 |= $1;
2 1 op: xor      $0 ^= $1;
2 1 op: lshift   $0 = $0 << ($1 & 63);
2 1 op: rshift   $0 = (u)$0 >> ($1 & 63);
2 1 op: arshift  $0 = $0 >> ($1 & 63);
2 1 op: =        $0 = -($0 == $1);
2 1 op: <>       $0 = -($0 != $1);
2 1 op: <        $0 = -($0 < $1);
2 1 op: >        $0 = -($0 > $1);
2 1 op: <=       $0 = -($0 <= $1);
2 1 op: >=       $0 = -($0 >= $1);
2 1 op: u<       $0 = -((u)$0 < (u)$1);
2 1 op: min      $0 = $0 < $1 ? $0 : $1;
2 1 op: max      $0 = $0 > $1 ? $0 : $1;
1 1 op: 0=       $0 = -($0 == 0);
1 1 op: 0<       $0 = -($0 < 0);
1 1 op: 0<>      $0 = -($0 != 0);
1 1 op: invert   $0 = ~$0;
1 1 op: negate   $0 = -$0;
1 1 op: abs      $0 = $0 < 0 ? -$0 : $0;
1 1 op: 1+       $0 += 1;
1 1 op: 1-       $0 -= 1;
1 1 op: 2*       $0 = (u)$0 << 1;
1 1 op: 2/       $0 >>= 1;
1 1 op: 4*       $0 = (u)$0 << 2;
1 1 op: 4/       $0 >>= 2;
1 1 op: cells    $0 *= 8;
1 1 op: cell+    $0 += 8;
1 1 op: aligned  $0 = ($0 + 7) & -8;
1 1 op: cell/    $0 >>= 3;
0 1 op: cell     $0 = 8;
0 1 op: 0        $0 = 0;
0 1 op: 1        $0 = 1;
0 1 op: -1       $0 = -1;
0 1 op: bl       $0 = 32;
1 2 op: dup      $1 = $0;
1 0 op: drop     ;
2 2 op: swap     { c t = $0; $0 = $1; $1 = t; }
2 3 op: over     $2 = $0;
3 3 op: rot      { c t = $0; $0 = $1; $1 = $2; $2 = t; }
3 3 op: -rot     { c t = $2; $2 = $1; $1 = $0; $0 = t; }
2 1 op: nip      $0 = $1;
2 4 op: 2dup     $2 = $0; $3 = $1;
2 0 op: 2drop    ;
3 6 op: 3dup     $3 = $0; $4 = $1; $5 = $2;
1 1 op: @        $0 = *(c *)$0;
2 0 op: !        *(c *)$1 = $0;
2 0 op: +!       *(c *)$1 += $0;
1 2 op: 2@       { c *a = (c *)$0; $0 = a[1]; $1 = a[0]; }
3 0 op: 2!       { c *a = (c *)$2; a[0] = $1; a[1] = $0; }
1 1 op: c@       $0 = *(uint8_t *)$0;
2 0 op: c!       *(uint8_t *)$1 = $0;
1 1 op: sl@      $0 = *(int32_t *)$0;
1 1 op: ul@      $0 = *(uint32_t *)$0;
2 0 op: l!       *(int32_t *)$1 = $0;
1 1 op: sw@      $0 = *(int16_t *)$0;
1 1 op: uw@      $0 = *(uint16_t *)$0;
2 0 op: w!       *(int16_t *)$1 = $0;
2 0 op: erase    if ($1 > 0) memset((void *)$0, 0, $1);
2 0 op: blank    if ($1 > 0) memset((void *)$0, 32, $1);
3 0 op: fill     if ($1 > 0) memset((void *)$0, $2, $1);
3 0 op: cmove    for (c k = 0; k < $2; ++k) ((char *)$1)[k] = ((char *)$0)[k];
3 0 op: cmove>   for (c k = $2 - 1; k >= 0; --k) ((char *)$1)[k] = ((char *)$0)[k];

\ The floats: each line computes what the kernel does (common/primitives.h), in the type of its
\ stack (fl: double, or float where the kernel has singles). An array is always of singles.
1 0 0 1 fop: f@        %0 = *(fl *)$0;
1 0 1 0 fop: f!        *(fl *)$0 = %0;
1 0 0 1 fop: sf@       %0 = *(float *)$0;
1 0 1 0 fop: sf!       *(float *)$0 = %0;
0 0 1 2 fop: fdup      %1 = %0;
0 0 2 1 fop: fnip      %0 = %1;
0 0 1 0 fop: fdrop     ;
0 0 2 3 fop: fover     %2 = %0;
0 0 2 2 fop: fswap     { fl t = %0; %0 = %1; %1 = t; }
0 0 3 3 fop: frot      { fl t = %0; %0 = %1; %1 = %2; %2 = t; }
0 0 1 1 fop: fnegate   %0 = -%0;
0 1 1 0 fop: f0<       $0 = -(%0 < 0);
0 1 1 0 fop: f0=       $0 = -(%0 == 0);
0 1 2 0 fop: f=        $0 = -(%0 == %1);
0 1 2 0 fop: f<        $0 = -(%0 < %1);
0 1 2 0 fop: f>        $0 = -(%0 > %1);
0 1 2 0 fop: f<>       $0 = -(%0 != %1);
0 1 2 0 fop: f<=       $0 = -(%0 <= %1);
0 1 2 0 fop: f>=       $0 = -(%0 >= %1);
0 0 2 1 fop: f+        %0 = %0 + %1;
0 0 2 1 fop: f-        %0 = %0 - %1;
0 0 2 1 fop: f*        %0 = %0 * %1;
0 0 2 1 fop: f/        %0 = %0 / %1;
0 0 1 1 fop: 1/f       %0 = 1.0f / %0;
1 0 0 1 fop: s>f       %0 = (fl)$0;
0 1 1 0 fop: f>s       $0 = (c)%0;
0 1 0 0 fop: sfloat    $0 = 4;
1 1 0 0 fop: sfloats   $0 *= 4;
1 1 0 0 fop: sfloat+   $0 += 4;
0 0 0 1 fop: pi        %0 = (fl)3.14159265358979323846;
0 0 1 1 fop: fsin      %0 = sin(%0);
0 0 1 1 fop: fcos      %0 = cos(%0);
0 0 1 2 fop: fsincos   { fl t = %0; %1 = cos(t); %0 = sin(t); }
0 0 2 1 fop: fatan2    %0 = atan2(%0, %1);
0 0 2 1 fop: f**       %0 = pow(%0, %1);
0 0 1 1 fop: floor     %0 = floor(%0);
0 0 1 1 fop: fexp      %0 = exp(%0);
0 0 1 1 fop: fln       %0 = log(%0);
0 0 1 1 fop: fabs      %0 = fabs(%0);
0 0 2 1 fop: fmin      %0 = fmin(%0, %1);
0 0 2 1 fop: fmax      %0 = fmax(%0, %1);
0 0 1 1 fop: fsqrt     %0 = sqrt(%0);
2 0 1 0 fop: vfill     { float *a = (float *)$0; for (c i = 0; i < $1; ++i) a[i] = %0; }
4 0 0 0 fop: v+        V3($0, $1, $2, $3, x[i] + y[i])
4 0 0 0 fop: v-        V3($0, $1, $2, $3, x[i] - y[i])
4 0 0 0 fop: v*        V3($0, $1, $2, $3, x[i] * y[i])
4 0 0 0 fop: v/        V3($0, $1, $2, $3, x[i] / y[i])
3 0 2 0 fop: vscale    V3($0, $0, $1, $2, x[i] * %0 + %1)
4 0 1 0 fop: vaxpy     V3($0, $1, $2, $3, x[i] + %0 * y[i])
3 0 0 0 fop: vsqrt     V3($0, $0, $1, $2, sqrt(x[i]))
3 0 2 0 fop: vclamp    { float s; V3($0, $0, $1, $2, (s = x[i] < %0 ? %0 : x[i], s > %1 ? %1 : s)) }
3 0 0 1 fop: vdot      { float *x = (float *)$0, *y = (float *)$1; fl s = 0; for (c i = 0; i < $2; ++i) s += (fl)x[i] * y[i]; %0 = s; }
4 0 0 0 fop: vgather   { float *x = (float *)$0, *z = (float *)$2; c *k = (c *)$1; for (c i = 0; i < $3; ++i) z[i] = x[k[i]]; }
4 0 0 0 fop: vscatter+ { float *x = (float *)$0, *z = (float *)$2; c *k = (c *)$1; for (c i = 0; i < $3; ++i) z[k[i]] += x[i]; }

\ ---- the words already met: one record each

1024 constant max-cells       \ the longest thread
32 constant max-slots         \ the deepest stack a word may use
0 cells constant >next        1 cells constant >xt        2 cells constant >first
3 cells constant >id          4 cells constant >in#       5 cells constant >out#
6 cells constant >high        7 cells constant >rhigh     8 cells constant >known
9 cells constant >busy        10 cells constant >done     11 cells constant >canon
12 cells constant >depths
>depths max-cells cells + constant >rdepths
>rdepths max-cells cells + constant >seen
>seen max-cells + constant >xc
>xc 64 + constant >joins
>joins 33 cells + constant >fin#       \ >joins: a count, then 16 pairs (offset, depth)
>fin# cell+ constant >fout#            \ the floats taken and left, and how high their stack goes
>fout# cell+ constant >fhigh
>fhigh cell+ constant >fdepths
>fdepths max-cells cells + constant /record

variable records   0 records !      \ newest first
variable ids   0 ids !
variable rec                        \ the word being walked
: r.@ ( field -- n ) rec @ + @ ;
: r.! ( n field -- ) rec @ + ! ;
: find-record ( xt -- rec | 0 )
  records @ begin dup while 2dup >xt + @ = if nip exit then >next + @ repeat nip ;

variable quiet   0 quiet !           \ the jit sets it: a refusal is not an error there
: does-part? ( xt -- f ) @ x-does = ;   \ not a word: the part after DOES>, one cell before its start
: word-name ( xt -- a n ) dup does-part? if drop s" a DOES> part" else >name then ;
: refuse ( a n -- )
  quiet @ if 2drop else cr ." forth2c: " type ."  in " rec @ if >xt r.@ word-name type then cr then  -1 throw ;

\ ---- writing the C

0 value out-file
variable emitting
: >c ( a n -- ) emitting @ if out-file write-file throw else 2drop then ;
: >cr ( -- ) s\" \n" >c ;
: >n ( n -- ) dup >r abs 0 <# #s r> sign #> >c ;
: >hex ( u -- )   base @ >r hex   s" (c)0x" >c  0 <# #s #> >c  s" UL" >c   r> base ! ;
: >fn ( rec -- ) s" w" >c >id + @ >n ;

\ ---- the depths at the current instruction

variable at#   variable dd   variable rr        \ offset in cells, data depth, return depth
variable low   variable high   variable rhigh
variable exit-seen   variable exit-depth   variable exit-f
variable fd   variable flow   variable fhigh    \ the same for the floats: depth, lowest, highest
variable tolerant   0 tolerant !   \ -1: a minority of exits that leave another depth become trap() (the jit)
variable canon   -999 canon !          \ the depth most paths leave (set after the first pass)

: need ( n -- ) dd @ swap - low @ min low ! ;
: moved ( pops pushes -- ) swap negate dd +!  dd +!  dd @ high @ max high ! ;
: fneed ( n -- ) fd @ swap - flow @ min flow ! ;
: fmoved ( pops pushes -- ) swap negate fd +!  fd +!  fd @ fhigh @ max fhigh ! ;
: rneed ( n -- ) rr @ > if s" the return stack of the caller is used" refuse then ;
: rmoved ( n -- ) rr +!  rr @ rhigh @ max rhigh ! ;
: >s ( depth -- ) s" s" >c  >in# r.@ + >n ;      \ the C variable of the cell at this depth
: >top ( below -- ) dd @ swap - 1- >s ;          \ 0 the top, 1 under it
: >f ( depth -- ) s" f" >c  >fin# r.@ + >n ;     \ the C variable of a float
: >ftop ( below -- ) fd @ swap - 1- >f ;
: >r# ( below -- ) s" r" >c  rr @ swap - 1- >n ;

: thread@ ( off -- x )   \ the first cell of a translated word was overwritten: the record keeps it
  dup 0= if drop >first r.@ else 1+ cells >xt r.@ + @ then ;
: arg ( -- x ) at# @ 1+ thread@ ;
: target ( -- off ) arg >xt r.@ cell+ - cell/ ;
: >label ( off -- ) s" L" >c >n ;
: >goto ( off -- ) s"  goto " >c >label s" ;" >c ;

: template ( a n pops fpops -- )   \ $k is the cell k of those taken, %k the float k
  fd @ swap - >r  dd @ swap - >r
  begin dup while
    over c@ [char] $ = if over 1+ c@ [char] 0 - r@ + >s  2 /string
    else over c@ [char] % = if 2r@ drop >r over 1+ c@ [char] 0 - r> + >f  2 /string
    else over 1 >c  1 /string then then
  repeat 2drop 2r> 2drop >cr ;

: push-hex ( x -- ) 0 1 moved  0 >top s"  = " >c >hex s" ;" >c >cr ;

variable callee
: callee# ( field -- n ) callee @ + @ ;
: call-code ( callee -- )   \ the cells go through the array t, the floats through g
  callee !  >in# callee# need  >fin# callee# fneed
  emitting @ if
    s" { c t[" >c  >in# callee# >out# callee# max 1 max >n
    s" ]; fl g[" >c  >fin# callee# >fout# callee# max 1 max >n  s" ];" >c
    >in# callee# 0 ?do s"  t[" >c i >n s" ] = " >c  >in# callee# i - 1- >top s" ;" >c loop
    >fin# callee# 0 ?do s"  g[" >c i >n s" ] = " >c  >fin# callee# i - 1- >ftop s" ;" >c loop
    s"  " >c callee @ >fn s" (t, g);" >c
  then
  >in# callee# >out# callee# moved  >fin# callee# >fout# callee# fmoved
  emitting @ if
    >out# callee# 0 ?do s"  " >c  >out# callee# i - 1- >top s"  = t[" >c i >n s" ];" >c loop
    >fout# callee# 0 ?do s"  " >c  >fout# callee# i - 1- >ftop s"  = g[" >c i >n s" ];" >c loop
    s"  }" >c >cr
  then ;

variable jit-loop-xt   0 jit-loop-xt !       \ set by jit.fs: the word that ends the 5 cells before a DO
: loop-count? ( -- f )   \ is the literal at at# the start of these cells (dolit counter dolit xt jit-loop)?
  jit-loop-xt @ 0= if 0 exit then
  at# @ 2 + thread@ @ c-lit <> if 0 exit then
  at# @ 4 + thread@ jit-loop-xt @ = ;

\ ---- one instruction: leaves the places where the run goes on, ( off d r f )... n

defer translate ( xt -- rec )
: place ( off -- off d r f ) dd @  rr @  fd @ ;
: here-and ( cells -- off d r f 1 ) at# @ + place 1 ;

: do-call ( xt cells -- succ n )
  >r
  dup >xt r.@ = if   \ recursion: its effect is that of the last pass, unknown in the first
    drop >known r.@ 0= if r> drop 0 exit then
    rec @ call-code
  else
    translate call-code
  then
  r> here-and ;

: local-j ( off -- j ) negate cell/ dup 1+ rneed ;     \ the j-th cell under the top of the return stack
: >lv ( j -- ) s" r" >c rr @ swap - 1- >n ;
: local-get ( off -- ) local-j >r  0 1 moved  0 >top s"  = " >c r> >lv s" ;" >c >cr ;
: local-put ( off -- ) local-j >r  1 need  r> >lv s"  = " >c 0 >top s" ;" >c >cr  1 0 moved ;
: local-add ( off -- ) local-j >r  1 need  r> >lv s"  += " >c 0 >top s" ;" >c >cr  1 0 moved ;

: step ( -- succ... n )
  at# @ thread@
  dup x-leave = if drop  2 rneed -2 rmoved  target >goto >cr  target place 1 exit then
  dup x-unloop = if drop 2 rneed -2 rmoved  1 here-and exit then
  dup x-j = if drop  3 rneed  0 1 moved  0 >top s"  = " >c  2 >r# s" ;" >c >cr  1 here-and exit then
  dup x-?dup = if drop     \ ?dup if ... then: the zero path drops the cell, the other keeps it
    at# @ 1+ thread@ @ c-0branch <> if s" ?dup is only handled before IF" refuse then
    1 need  s" if (!" >c 0 >top s" )" >c
    1 at# +!  target dup >goto >cr  -1 at# +!
    dd @ 1- rr @ fd @   3 at# @ + place  2 exit then
  dup find-record if 1 do-call exit then
  dup @                                              ( xt code )
  dup c-lit = if 2drop
    loop-count? if 5 here-and exit then
    at# @ 2 + thread@
    dup x-execute = if drop arg 3 do-call exit then
    dup x-pick = arg 0 max-slots within and if drop   \ n pick, n known
      arg 1+ need  0 1 moved  0 >top s"  = " >c arg 1+ >top s" ;" >c >cr  3 here-and exit then
    dup x-local@ = if drop arg local-get 3 here-and exit then
    dup x-local! = if drop arg local-put 3 here-and exit then
    dup x-local+! = if drop arg local-add 3 here-and exit then
    drop arg push-hex 2 here-and exit then
  dup c-exit = if 2drop
    rr @ if s" exit with cells left on the return stack" refuse then
    dd @ 32 + 0 max 63 min  rec @ >xc + + dup c@ 1+ swap c!
    tolerant @ if
      canon @ -999 <> if canon @ dd @ <> if s" trap();" >c >cr 0 exit then then   \ a path that leaves another depth: a CASE with no default
    else exit-seen @ if exit-depth @ dd @ <> if s" the depth of the stack depends on the path" refuse then then then
    exit-f @ -999 <>  tolerant @ 0= canon @ -999 <> or and
    if exit-f @ fd @ <> if s" the depth of the floats depends on the path" refuse then then
    -1 exit-seen !  dd @ exit-depth !  fd @ exit-f !  s" goto done;" >c >cr  0 exit then
  dup c-nop = if 2drop 1 here-and exit then
  dup c-branch = if 2drop  target >goto >cr  target place 1 exit then
  dup c-0branch = if 2drop
    1 need  s" if (!" >c 0 >top s" )" >c target >goto >cr  1 0 moved
    target place  2 at# @ + place  2 exit then
  dup c-do = if 2drop
    2 need  s" r" >c rr @ >n s"  = " >c 1 >top s" ; r" >c rr @ 1+ >n s"  = " >c 0 >top s" ;" >c >cr
    2 0 moved  2 rmoved  1 here-and exit then
  dup c-?do = if 2drop
    2 need  s" if (" >c 1 >top s"  == " >c 0 >top s" )" >c target >goto
    s"  r" >c rr @ >n s"  = " >c 1 >top s" ; r" >c rr @ 1+ >n s"  = " >c 0 >top s" ;" >c >cr
    2 0 moved  target place  2 rr +! rr @ rhigh @ max rhigh !  2 at# @ + place  2 exit then
  dup c-loop = if 2drop
    2 rneed  s" if ((u)" >c 0 >r# s"  + 1 != (u)" >c 1 >r# s" ) { " >c
    0 >r# s"  = (u)" >c 0 >r# s"  + 1;" >c target >goto s"  }" >c >cr
    target place  -2 rr +!  2 at# @ + place  2 exit then
  dup c-+loop = if 2drop
    1 need  2 rneed
    s" if (!loop_ends(" >c 0 >r# s" , " >c 1 >r# s" , " >c 0 >top s" )) { " >c
    0 >r# s"  = (u)" >c 0 >r# s"  + (u)" >c 0 >top s" ;" >c target >goto s"  }" >c >cr
    1 0 moved  target place  -2 rr +!  2 at# @ + place  2 exit then
  dup c-donext = if 2drop
    1 rneed  s" if (--" >c 0 >r# s"  != -1)" >c target >goto >cr
    target place  -1 rr +!  2 at# @ + place  2 exit then
  dup c->r = if 2drop
    1 need  s" r" >c rr @ >n s"  = " >c 0 >top s" ;" >c >cr  1 0 moved  1 rmoved  1 here-and exit then
  dup c-r> = over c-r@ = or if nip
    1 rneed  0 1 moved  0 >top s"  = " >c 0 >r# s" ;" >c >cr
    c-r> = if -1 rr +! then  1 here-and exit then
  dup c-rdrop = if 2drop  1 rneed  -1 rr +!  1 here-and exit then
  dup c-con = if drop cell+  0 1 moved  0 >top s"  = *(c *)" >c >hex s" ;" >c >cr  1 here-and exit then
  dup c-var = if drop cell+ push-hex 1 here-and exit then
  dup c-create = if drop 2 cells + push-hex 1 here-and exit then
  dup c-flit = if 2drop
    0 1 fmoved  0 >ftop s"  = fl_bits(" >c arg >hex s" );" >c >cr  2 here-and exit then
  dup c-does = if drop    \ the address of its data, then the part after DOES>
    dup 2 cells + push-hex  cell+ @ cell - 1 do-call exit then
  dup c-set = if 2drop
    1 need  s" *(c *)" >c arg >hex s"  = " >c 0 >top s" ;" >c >cr  1 0 moved  2 here-and exit then
  dup find-op ?dup if nip nip
    dup op.pops need  dup op.fpops fneed
    dup op.text  2 pick op.pops  3 pick op.fpops  template
    dup op.pops over op.pushes moved  dup op.fpops swap op.fpushes fmoved  1 here-and exit then
  dup c-colon = if drop 1 do-call exit then
  drop  quiet @ 0= if cr ." forth2c: no translation for " word-name type then  s" " refuse ;

\ ---- the walk of a thread

: seen ( off -- a ) rec @ >seen + + ;
: depth-of ( off -- a ) cells rec @ >depths + + ;
: fdepth-of ( off -- a ) cells rec @ >fdepths + + ;
: rdepth-of ( off -- a ) cells rec @ >rdepths + + ;

\ Where paths meet with different depths (a CASE with no default: the paths that match leave one cell
\ more than the path that does not), the jit keeps the depth most paths bring and does not follow the
\ others: if one ever ran, the stack would be as wrong as in threaded code. Every arrival is counted
\ (the table hist), and the depth of each such join goes in the record, for the next pass and the C.
\ Paths meet in pairs, so the counts of an inner join tie: the deeper wins (the path that went
\ through the extra DROP of the missing default is the one with less).
512 constant hist-max
create hist hist-max 3 * cells allot   variable hn   variable hbase   \ the entries of the walk going on from hbase: a callee translated meanwhile adds its own after them
: hist@ ( i k -- x ) swap 3 * + cells hist + @ ;    \ k: 0 offset, 1 depth, 2 count
: hist-note ( off d -- )
  hn @ hbase @ ?do
    over i 0 hist@ =  dup if drop dup i 1 hist@ = then
    if 1 hist i 3 * 2 + cells + +!  2drop unloop exit then
  loop
  hn @ hist-max = if 2drop exit then
  hist hn @ 3 * cells + >r  swap r@ ! r@ cell+ !  1 r> 2 cells + !  1 hn +! ;
: join-of ( off -- depth | -999 )
  rec @ >joins +  dup @ 0 ?do
    cell+ 2dup @ = if nip cell+ @ unloop exit then  cell+
  loop 2drop -999 ;
variable jf-off  variable jf-n  variable jf-bc  variable jf-best
: join-for ( off -- )
  jf-off !  0 jf-n !  0 jf-bc !  -999 jf-best !
  hn @ hbase @ ?do
    i 0 hist@ jf-off @ = if
      1 jf-n +!
      i 2 hist@ jf-bc @ > if i 2 hist@ jf-bc !  i 1 hist@ jf-best !
      else i 2 hist@ jf-bc @ = if i 1 hist@ jf-best @ max jf-best ! then then   \ a tie: the deeper
    then
  loop
  jf-n @ 2 < if exit then
  rec @ >joins +  dup @ 16 = if s" too many joins" refuse then
  dup dup @ 2* 1+ cells +  jf-off @ over !  cell+ jf-best @ swap !
  1 swap +! ;
: make-joins ( -- )
  0 rec @ >joins + !
  hn @ hbase @ ?do
    -1  i hbase @ ?do j 0 hist@ i 0 hist@ = if drop 0 then loop
    if i 0 hist@ join-for then
  loop ;

: walk ( off d r f -- )
  fd ! rr ! dd ! at# !
  at# @ 0 max-cells within 0= if s" the word is too long" refuse then
  tolerant @ if
    at# @ dd @ hist-note
    at# @ join-of dup -999 <> if dd @ <> if exit then else drop then
  then
  at# @ seen c@ if
    at# @ rdepth-of @ rr @ <> if s" the depth of the stack depends on the path" refuse then
    at# @ depth-of @ dd @ <> if
      tolerant @ if exit then  s" the depth of the stack depends on the path" refuse
    then
    at# @ fdepth-of @ fd @ <> if s" the depth of the floats depends on the path" refuse then exit
  then
  1 at# @ seen c!   dd @ at# @ depth-of !   rr @ at# @ rdepth-of !   fd @ at# @ fdepth-of !
  step 0 ?do recurse loop ;

variable jit-tick-xt   0 jit-tick-xt !       \ set by jit.fs: the word that ends the 5 cell prologue
: prologue ( -- n )   \ the cells to skip at the start of the word being walked
  jit-tick-xt @ 0= if 0 exit then
  4 thread@ jit-tick-xt @ = if 5 else 0 then ;
: analyze-once ( -- )
  rec @ >seen + max-cells 0 fill
  0 low !  0 high !  0 rhigh !  0 flow !  0 fhigh !  -999 exit-f !  0 exit-seen !  rec @ >xc + 64 0 fill  hn @ hbase @ >r hbase !
  prologue 0 0 0 walk
  tolerant @ if make-joins then
  hbase @ hn !  r> hbase !
  \ the depth that most exits leave
  exit-seen @ if
    0 -1  64 0 do rec @ >xc + i + c@ over > if 2drop i 32 - rec @ >xc + i + c@ then loop
    drop canon !  canon @ exit-depth !
  then ;

: analyze ( -- )   \ again until the effect is stable: a recursive call needs it
  -999 canon !
  6 0 do
    analyze-once
    exit-seen @ 0= if s" no way out is found" refuse then
    low @ negate   dup exit-depth @ +           ( in out )
    >known r.@ if
      over >in# r.@ =  over >out# r.@ = and
      flow @ negate >fin# r.@ = and  exit-f @ flow @ - >fout# r.@ = and
      if 2drop  high @ >high r.!  fhigh @ >fhigh r.!  rhigh @ >rhigh r.!  canon @ >canon r.!  unloop exit then
    then
    >out# r.!  >in# r.!  flow @ negate >fin# r.!  exit-f @ flow @ - >fout# r.!  -1 >known r.!
  loop s" the stack grows with the recursion" refuse ;

: check-size ( -- )
  >in# r.@ >high r.@ + max-slots >  >out# r.@ max-slots > or  >rhigh r.@ max-slots > or
  >fin# r.@ >fhigh r.@ + max-slots > or  >fout# r.@ max-slots > or
  if s" the stack is too deep" refuse then ;

: new-record ( xt -- rec )
  /record allocate throw  dup /record 0 fill
  tuck >xt + !
  dup >xt + @ cell+ @ over >first + !
  ids @ over >id + !   1 ids +!
  -1 over >busy + !
  records @ over >next + !   dup records ! ;

\ the words whose translation is complete, a callee before its callers (the order of the C)
256 constant max-words
create done-list max-words cells allot   variable ordered

: (translate) ( xt -- rec )
  dup find-record ?dup if
    nip dup >busy + @ if s" two words call each other" refuse then exit then
  dup @ c-colon <> over does-part? 0= and if >name type s"  is not a colon definition," refuse then
  rec @ 0= if 0 hn !  0 hbase ! then
  rec @ >r  at# @ >r  dd @ >r  rr @ >r  low @ >r  high @ >r  rhigh @ >r
  exit-seen @ >r  exit-depth @ >r  canon @ >r
  fd @ >r  flow @ >r  fhigh @ >r  exit-f @ >r
  new-record rec !
  analyze check-size
  0 >busy r.!
  ordered @ max-words = if s" too many words" refuse then
  rec @ done-list ordered @ cells + !  1 ordered +!
  rec @
  r> exit-f !  r> fhigh !  r> flow !  r> fd !
  r> canon !  r> exit-depth !  r> exit-seen !
  r> rhigh !  r> high !  r> low !  r> rr !  r> dd !  r> at# !  r> rec ! ;
' (translate) is translate

\ ---- the C file

: header ( -- )
  s\" #include <stdint.h>\n#include <signal.h>\n#include <string.h>\n#include <math.h>\ntypedef intptr_t c; typedef uintptr_t u;\n" >c
  /float cell = if s\" typedef double fl;\n" else s\" typedef float fl;\n" then >c
  s\" static inline fl fl_bits(u x) { fl r; memcpy(&r, &x, sizeof r); return r; }\n" >c
  s\" #define V3(A, B, C, N, E) { float *x = (float *)A, *y = (float *)B, *z = (float *)C; " >c
  s\" for (c i = 0; i < N; ++i) z[i] = E; }\n" >c
  s\" static inline c fl_div(c a, c b) { if (!b) raise(SIGFPE); c q = a / b;\n" >c
  s\"   return q * b == a ? q : q - ((a < 0) ^ (b < 0)); }\n" >c
  s\" static void trap(void) { raise(SIGSEGV); }\n" >c
  s\" static inline c fl_mod(c a, c b) { return a - fl_div(a, b) * b; }\n" >c
  s\" static inline c fl_muldiv(c a, c b, c n) { if (!n) raise(SIGFPE);\n" >c
  s\"   __int128 d = (__int128)a * b; c q = (c)(d / n);\n" >c
  s\"   return (c)((u)q * (u)n) == d ? q : q - ((d < 0) ^ (n < 0)); }\n" >c
  s\" static inline int loop_ends(c i, c l, c n) { u x = (u)i - (u)l + ((u)1 << 63);\n" >c
  s\"   return (c)((x ^ (x + (u)n)) & ((u)n ^ (x + (u)n))) < 0; }\n" >c ;

: declare ( count letter -- )   \ c s0 = 0; fl f0 = 0;
  swap 0 ?do dup [char] f = if s"   fl " else s"   c " then >c dup >r pad c! pad 1 >c r> i >n s"  = 0;" >c >cr loop drop ;

: emit-word ( r -- )
  rec !  >canon r.@ canon !  analyze-once          \ the depths again (with emitting off)
  -1 emitting !
  s" static void " >c rec @ >fn s" (c *io, fl *fio) {   /* " >c
  >xt r.@ word-name  2dup s" */" search nip nip if 2drop else >c then  s"  */" >c >cr
  >in# r.@ >high r.@ +  [char] s declare
  >rhigh r.@  [char] r declare
  >fin# r.@ >fhigh r.@ +  [char] f declare
  >in# r.@ 0 ?do s"   s" >c i >n s"  = io[" >c i >n s" ];" >c >cr loop
  >fin# r.@ 0 ?do s"   f" >c i >n s"  = fio[" >c i >n s" ];" >c >cr loop
  max-cells 0 do
    i seen c@ if
      i at# !  i depth-of @ dd !  i rdepth-of @ rr !  i fdepth-of @ fd !
      i >label s" : ;" >c >cr  s"   " >c
      step 0 ?do 2drop 2drop loop
    then
  loop
  s" done:" >c >cr
  >out# r.@ 0 ?do s"   io[" >c i >n s" ] = s" >c i >n s" ;" >c >cr loop
  >fout# r.@ 0 ?do s"   fio[" >c i >n s" ] = f" >c i >n s" ;" >c >cr loop
  s" }" >c >cr
  0 emitting ! ;

: emit-entry ( r -- )   \ what CALLCODE calls: sp points to the top, gives the new sp; *fp to the top float
  dup >xt + @ does-part? if drop exit then
  rec !  -1 emitting !
  s" c *lug" >c >id r.@ >n s" (c *sp, fl **fp) {" >c >cr
  s"   c t[" >c >in# r.@ >out# r.@ max 1 max >n  s" ]; c *b = sp - " >c >in# r.@ >n s"  + 1;" >c >cr
  s"   fl g[" >c >fin# r.@ >fout# r.@ max 1 max >n  s" ]; fl *q = *fp - " >c >fin# r.@ >n s"  + 1;" >c >cr
  >in# r.@ 0 ?do s"   t[" >c i >n s" ] = b[" >c i >n s" ];" >c >cr loop
  >fin# r.@ 0 ?do s"   g[" >c i >n s" ] = q[" >c i >n s" ];" >c >cr loop
  s"   " >c rec @ >fn s" (t, g);" >c >cr
  >out# r.@ 0 ?do s"   b[" >c i >n s" ] = t[" >c i >n s" ];" >c >cr loop
  >fout# r.@ 0 ?do s"   q[" >c i >n s" ] = g[" >c i >n s" ];" >c >cr loop
  s"   *fp = q + " >c >fout# r.@ >n s"  - 1;" >c >cr
  s"   return b + " >c >out# r.@ >n s"  - 1;" >c >cr  s" }" >c >cr
  0 emitting ! ;

\ ---- compiling and installing

z" getpid" 0 sysfunc c-getpid
variable serial
create path-buf 512 allot   variable path#
: path, ( a n -- ) path# @ over + 500 > throw  tuck path-buf path# @ + swap cmove  path# +! ;
: base-path ( -- )
  0 path# !
  z" TMPDIR" lib-getenv ?dup if z>s else s" /tmp" then path,
  s" /forth2c-" path,  c-getpid 0 <# #s #> path,  s" -" path,  serial @ 0 <# #s #> path, ;
: path+ ( a n -- a' n' )   \ base path and a suffix, without moving the base
  path# @ >r path,  path-buf path# @  r> path# ! ;

create cmd 2048 allot   variable cmd#
: cmd, ( a n -- ) cmd# @ over + 2000 > throw  tuck cmd cmd# @ + swap cmove  cmd# +! ;

: write-c ( -- )
  s" .c" path+ w/o create-file throw to out-file
  -1 emitting !  header  0 emitting !
  ordered @ 0 ?do done-list i cells + @ emit-word loop
  ordered @ 0 ?do done-list i cells + @ emit-entry loop
  out-file close-file throw ;

: cc-flags ( -- a n ) s" cc -O2 -fwrapv -fno-strict-aliasing -fno-math-errno -ffp-contract=off -shared -fPIC -o '" ;
: run-cc ( -- )
  0 cmd# !
  cc-flags cmd,  s" .so" path+ cmd,
  s" ' '" cmd,  s" .c" path+ cmd,  s" ' -lm" cmd,
  cmd cmd# @ system ;

: clean ( -- ) s" .c" path+ delete-file drop  s" .so" path+ delete-file drop ;
variable lib
create name-buf 32 allot
: entry-of ( r -- a )
  >id + @ 0 <# #s [char] g hold [char] u hold [char] l hold #>
  tuck name-buf swap cmove  0 swap name-buf + c!
  lib @ name-buf dlsym dup 0= if s" the entry point is missing" refuse then ;

: install ( r -- )   \ the word now calls the C
  dup >done + @ if drop exit then
  dup >xt + @ does-part? if -1 swap >done + ! exit then   \ nothing calls it but the C
  dup entry-of  over >xt + @          ( r entry xt )
  tuck cell+ !   ['] callcode @ swap !
  -1 swap >done + ! ;

variable install-all   0 install-all !   \ the jit sets it: all the words of the library are replaced
: load-c ( r -- )   \ only the word named is replaced (unless install-all): its callees are C functions of the library
  s" .so" path+ s>z RTLD_NOW dlopen dup 0= if clean s" the C did not compile (see above)" refuse then lib !
  install-all @ if drop  ordered @ 0 ?do done-list i cells + @ install loop else install then ;


: forget-new ( records -- )   \ a failure: drop the records made since
  begin records @ over <> while records @ dup >next + @ records ! free throw repeat drop ;

: (compile-c) ( xt -- )
  0 rec !  translate >r
  1 serial +!  base-path  write-c run-cc  r> load-c  clean ;

forth definitions also forth2c

: compile-c ( "name" -- )
  '  0 emitting !  records @ >r  ordered @ >r
  ['] (compile-c) catch ?dup if
    nip  r> ordered !  r> forget-new  0 emitting !  throw then
  r> drop r> drop ;

\ The C written for the word, kept on screen instead of compiled.
: show-c ( "name" -- )
  '  0 rec !  records @ >r  ordered @ >r  0 emitting !
  translate >r
  s" /dev/stdout" w/o open-file throw to out-file
  -1 emitting !  header  0 emitting !
  ordered @ 0 ?do done-list i cells + @ emit-word loop
  r> emit-entry
  out-file close-file drop
  r> ordered !  r> forget-new ;

previous previous previous previous definitions

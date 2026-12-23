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

\ Before the words of the common source: what they need and that lugforth has in C.
: '   parse-name (find) drop ;
: [   0 state ! ; immediate
: ]   -1 state ! ;
: lit,   [ ' lit ] literal , ;
: [']   ' lit, , ; immediate
: aliteral   lit, , ;
: if       ['] 0branch , here 0 , ; immediate
: then     here over - swap ! ; immediate
: else     ['] branch , here 0 , swap  here over - swap ! ; immediate
: begin    here ; immediate
: while    ['] 0branch , here 0 , swap ; immediate
: until    ['] 0branch , here - , ; immediate
: again    ['] branch , here - , ; immediate
: repeat   ['] branch , here - ,  here over - swap ! ; immediate
: parse  ( c -- a n )  >r  src @ >in @ +  0
   begin more? if char@ r@ = 0= else 0 then while 1+ 1 >in +! repeat
   r> drop  more? if 1 >in +! then ;
: postpone   parse-name (find) 0< if lit, , ['] , , else , then ; immediate

: variable   parse-name header 0 ,  ['] lit ,  here 16 + ,  ['] exit ,  0 , ;
\ shifts: no primitive for them
: lshift  ( x n -- x' )   begin dup while 1- >r dup + r> repeat drop ;
variable rx   variable rin   variable rout
: rshift  ( x n -- x' )   1 swap lshift rin !  rx !  1 rout !  0
   begin rin @ while
      rx @ rin @ and if rout @ or then
      rin @ dup + rin !  rout @ dup + rout !
   repeat ;
: arshift  ( n c -- n' )   over 0< if swap invert swap rshift invert else rshift then ;

\ double cells: one bit at a time
variable ma   variable mb   variable mlo   variable mhi   variable mc
: um*  ( u1 u2 -- lo hi )
   mb !  ma !  0 mlo !  0 mhi !  64 mc !
   begin mc @ while
      mhi @ dup +  mlo @ 0< if 1+ then  mhi !   mlo @ dup + mlo !
      ma @ 0< if  mlo @ mb @ + dup mlo !  mb @ u< if 1 mhi +! then  then
      ma @ dup + ma !   mc @ 1- mc !
   repeat  mlo @ mhi @ ;
: um/mod  ( lo hi u -- rem quot )
   mb !  mhi !  mlo !  64 mc !
   begin mc @ while
      mhi @ 0<  ( carry )
      mhi @ dup +  mlo @ 0< if 1+ then  mhi !   mlo @ dup + mlo !
      mhi @ mb @ u< 0= or if  mhi @ mb @ - mhi !  mlo @ 1 or mlo !  then
      mc @ 1- mc !
   repeat  mhi @ mlo @ ;
variable sa   variable sb
: m*  ( n1 n2 -- d )
   sb !  sa !  sa @ sb @ um*
   sa @ 0< if sb @ - then  sb @ 0< if sa @ - then ;
: dnegate  ( d -- -d )   invert >r negate dup if r> else r> 1+ then ;
variable dv   variable dsign   variable rsign
: sm/rem  ( d n -- rem quot )
   dv !  dup rsign !  dup dv @ xor dsign !
   dup 0< if dnegate then   dv @ 0< if dv @ negate else dv @ then  um/mod
   dsign @ 0< if negate then   swap rsign @ 0< if negate then swap ;
: fm/mod  ( d n -- rem quot )
   dup >r sm/rem   over if over r@ xor 0< if 1- swap r@ + swap then then   r> drop ;
: */mod  ( a b c -- rem quot )   >r m* r> fm/mod ;
: u/mod  ( u1 u2 -- rem quot )   0 swap um/mod ;
variable hld                     \ for the numbers of common/io.fs

\ for the loops of boot.fs
: cell   8 ;
: i      rp@ 8 + @ ;
: j      rp@ 24 + @ ;
variable nest-depth
: opcode-as   parse-name 2drop  parse-name 2drop ;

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

\ The keys of the RPN calculator, shared by the SDL2 window (gfx_rpn.fs) and the ui
\ window (ui_rpn.fs): which keys there are, where they sit, what a press does. It draws
\ nothing: a front end draws the keys at b-x@ b-y@ b-w@ (and 16 high) from the top left
\ of its pad, and calls pad-press with the key hit. Standard words only (the engine is rpn.fs).
\
\ A key is a column and a row, 46 by 20 units apart, 42 by 16 big; a wide key spans
\ columns. layout-main is the pad of the keys, layout-fn the pages of the functions:
\ the keys of the first rows stay, C and DRP (clear, drop) sit under SWP and <-, then
\ come the functions that have no key on the main pad (a function added with rpn-op!
\ is among them), 14 to a page; next turns the pages, main goes back.

[defined] rpn-depth 0= [if] include rpn.fs [then]   \ the tests load the engine first

40 constant btns#
create b-x btns# cells allot   create b-y btns# cells allot   create b-w btns# cells allot
create b-lab btns# cells allot   create b-len btns# cells allot
variable nbtn
0 value fn-page       \ the page of the functions
0 value mx   0 value my   \ where the pointer is, from the top left of the pad
0 value on-fn         \ the pad is a page of the functions
0 value hist-open     \ the panel of the history is unfolded (the key HIST, on the pages of FN)
: b-x@ ( i -- x )   cells b-x + @ ;
: b-y@ ( i -- y )   cells b-y + @ ;
: b-w@ ( i -- w )   cells b-w + @ ;
: b-label ( i -- a n )   dup cells b-lab + @ swap cells b-len + @ ;   \ in capitals

create pool 600 allot   variable ptop
: upper ( c -- c' )   dup [char] a [char] z 1+ within if 32 - then ;
: >pool ( a n -- a' n )   \ a copy in capitals
   pool ptop @ + swap  dup >r
   0 ?do over i + c@ upper over i + c! loop
   nip  r@ ptop +!  r> ;
: btn ( a n col row span -- )   \ a key of the grid, span columns wide
   nbtn @ btns# = if drop 2drop 2drop exit then
   nbtn @ >r
   46 * 4 - r@ cells b-w + !
   20 * r@ cells b-y + !
   46 * r@ cells b-x + !
   >pool  r@ cells b-len + !  r@ cells b-lab + !
   r> drop  1 nbtn +! ;
: top-row ( third -- )   \ the third key is SWP, or HIST on the pages of FN
   >r  s" enter" 0 0 1 btn   s" neg" 1 0 1 btn   r> 2 0 1 btn   s" <-" 3 0 1 btn ;
: layout-main ( -- )
   0 nbtn !  0 ptop !  0 to on-fn  s" swp" top-row
   s" 7" 0 1 1 btn   s" 8" 1 1 1 btn   s" 9" 2 1 1 btn   s" /" 3 1 1 btn
   s" 4" 0 2 1 btn   s" 5" 1 2 1 btn   s" 6" 2 2 1 btn   s" *" 3 2 1 btn
   s" 1" 0 3 1 btn   s" 2" 1 3 1 btn   s" 3" 2 3 1 btn   s" -" 3 3 1 btn
   s" 0" 0 4 1 btn   s" ." 1 4 1 btn   s" dup" 2 4 1 btn   s" +" 3 4 1 btn
   s" fn" 0 5 1 btn   s" ^" 1 5 1 btn   s" sqrt" 2 5 1 btn   s" inv" 3 5 1 btn ;

( ---- The functions that have no key on the main pad ---- )
: is? ( a n a2 n2 -- f )   compare 0= ;
: base? ( a n -- f )   \ a function with a key on the main pad
   s" + - * / neg swap drop dup clear ^ sqrt inv"
   begin dup while
      next-word 2>r  2over 2r> same? if 2drop 2drop -1 exit then
   repeat 2drop 2drop 0 ;
: nth-fn ( k -- i | -1 )   \ the kth function without a key, its place in the table
   ops @ 0 ?do
      i op-name base? 0= if dup 0= if drop i unloop exit then 1- then
   loop drop -1 ;
: fn-count ( -- n )   0 ops @ 0 ?do i op-name base? 0= if 1+ then loop ;
16 constant per-page
: pages ( -- n )   fn-count per-page + 1- per-page / 1 max ;
: slot ( k -- col row )   \ row 1 from the second key, rows 2 to 4, row 5 from the third
   dup 2 < if 1 exit then
   dup 14 < if 2 - 4 /mod 2 + exit then
   12 - 5 ;
: layout-fn ( -- )
   0 nbtn !  0 ptop !  -1 to on-fn  s" hist" top-row
   s" c" 2 1 1 btn   s" drp" 3 1 1 btn
   per-page 0 do
      fn-page per-page * i + nth-fn dup 0< if drop else op-name i slot 1 btn then
   loop
   s" main" 0 5 1 btn   s" next" 1 5 1 btn ;

( ---- Pressing ---- )
: digit-label? ( a n -- f )   1 = swap c@ dup [char] 0 [char] 9 1+ within swap [char] . = or and ;
: cmd-label? ( a n -- f )   \ the keys that are not digits nor functions
   2dup s" ENTER" is? if 2drop -1 exit then   2dup s" <-" is? if 2drop -1 exit then
   2dup s" FN" is? if 2drop -1 exit then      2dup s" MAIN" is? if 2drop -1 exit then
   2dup s" NEXT" is? if 2drop -1 exit then    2dup s" C" is? if 2drop -1 exit then
   s" DRP" is? ;
: pad-press ( i -- )   \ the key i was pressed
   b-label
   2dup s" ENTER" is? if 2drop rpn-return exit then
   2dup s" <-" is? if 2drop rpn-back exit then
   2dup s" HIST" is? if 2drop hist-open 0= to hist-open exit then
   2dup s" FN" is? if 2drop 0 to fn-page layout-fn exit then
   2dup s" MAIN" is? if 2drop layout-main exit then
   2dup s" NEXT" is? if 2drop fn-page 1+ dup pages = if drop 0 then to fn-page layout-fn exit then
   2dup s" C" is? if 2drop s" clear" rpn-do drop exit then
   2dup s" SWP" is? if 2drop s" swap" rpn-do drop exit then
   2dup s" DRP" is? if 2drop s" drop" rpn-do drop exit then
   2dup digit-label? if drop c@ rpn-key exit then
   rpn-do drop ;
: pad-at! ( x y -- )   to my to mx ;
: inside? ( i -- f )   \ the pointer is on the key i
   >r
   mx r@ b-x@ -  dup 0< 0=  swap r@ b-w@ <  and
   my r@ b-y@ -  dup 0< 0=  swap 16 <  and  and
   r> drop ;
: hit ( x y -- i | -1 )   \ the key at x y from the top left of the pad
   pad-at!  nbtn @ 0 ?do i inside? if i unloop exit then loop -1 ;
: btn-of ( a n -- i | -1 )   \ the key of that label (in capitals)
   nbtn @ 0 ?do 2dup i b-label is? if 2drop i unloop exit then loop 2drop -1 ;

( ---- Colours: the same in the windows ---- )
: key-rgb ( a n -- rgb )
   2dup s" ENTER" is? if 2drop $d07818 exit then       \ orange
   2dup s" HIST" is? if 2drop hist-open if $f0d020 else $c8a810 then exit then   \ yellow
   2dup digit-label? if 2drop $304c70 exit then
   cmd-label? if $704040 else $306040 then ;
: key-ink ( a n -- rgb )   \ the colour of the letters on it
   2dup s" ENTER" is? >r  s" HIST" is? r> or if $101010 else $f0f0f0 then ;
: ch+ ( c -- c' )   $24 + $ff min ;
: lighter ( rgb -- rgb' )   \ under the pointer
   dup 16 rshift $ff and ch+ 16 lshift
   over 8 rshift $ff and ch+ 8 lshift or
   swap $ff and ch+ or ;

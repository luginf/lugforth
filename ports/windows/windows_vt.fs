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

( A console that does not obey the ANSI sequences, such as the old Windows console: )
( the line editor and the editors would print their ESC [ K as text. At start a )
( sequence is written and the cursor is looked at: if it moved, type reads the )
( sequences itself and calls the console functions. Only those that lugforth )
( writes: cursor, clear, colors, title. )

windows definitions
z" SetConsoleCursorPosition" 2 Kernel32 SetConsoleCursorPosition
z" FillConsoleOutputCharacterA" 5 Kernel32 FillConsoleOutputCharacterA
z" FillConsoleOutputAttribute" 5 Kernel32 FillConsoleOutputAttribute
z" SetConsoleTextAttribute" 2 Kernel32 SetConsoleTextAttribute
z" SetConsoleTitleA" 1 Kernel32 SetConsoleTitleA
z" SetConsoleCursorInfo" 2 Kernel32 SetConsoleCursorInfo

( ---- What the screen says ---- )
: vt-info ( -- f )   stdout csbi GetConsoleScreenBufferInfo $ffffffff and 0<> ;
: vt-wide ( -- n ) csbi sw@ ;
: vt-x ( -- n ) csbi 4 + sw@ ;
: vt-y ( -- n ) csbi 6 + sw@ ;
: vt-attr ( -- n ) csbi 8 + sw@ $ffff and ;
: vt-left ( -- n ) csbi 10 + sw@ ;
: vt-top ( -- n ) csbi 12 + sw@ ;
: vt-right ( -- n ) csbi 14 + sw@ ;
: vt-bottom ( -- n ) csbi 16 + sw@ ;
: vt-coord ( x y -- n )   16 lshift swap $ffff and or ;
: vt-goto ( x y -- )   \ kept inside the buffer
   0 max swap 0 max vt-wide 1- min swap  vt-coord  stdout swap SetConsoleCursorPosition drop ;
create vt-done 8 allot
: vt-blank ( x y n -- )   \ n cells from there: spaces with the current color
   dup 0> 0= if drop 2drop exit then
   >r vt-coord
   stdout 32 r@ 3 pick vt-done FillConsoleOutputCharacterA drop
   stdout vt-attr r> 3 pick vt-done FillConsoleOutputAttribute drop  drop ;

( ---- Colors ---- )
7 value vt-default   7 value vt-fg   0 value vt-bg
0 value vt-rev   0 value vt-bold
: ansi>win ( n -- n' )   \ 0..15: the bits of red and blue are the other way round
   dup 1 and 4 *  over 2 and or  over 4 and 4 / or  swap 8 and or ;
: cube ( n -- n' )   \ a color of the 256 of xterm, as one of the 16
   dup 16 < if ansi>win exit then
   dup 232 >= if 232 -  dup 6 < if drop 0 exit then  dup 12 < if drop 8 exit then
      18 < if 7 else 15 then exit then
   16 -  dup 36 / { r }  dup 6 / 6 mod { g }  6 mod { b }
   r 3 >= 4 and  g 3 >= 2 and or  b 3 >= 1 and or
   r 4 >= g 4 >= or b 4 >= or 8 and or ;
: vt-color! ( -- )
   vt-fg vt-bold or  vt-bg  vt-rev if swap then  16 * or  stdout swap SetConsoleTextAttribute drop ;
: vt-reset ( -- )
   vt-default 15 and to vt-fg  vt-default 4 rshift 15 and to vt-bg  0 to vt-rev  0 to vt-bold ;

( ---- The parameters of a sequence ---- )
create vt-p 8 cells allot
0 value vt-np   0 value vt-private   0 value vt-state
: vt-arg ( i -- n )   vt-np over < if drop 0 else cells vt-p + @ then ;
: vt-arg1 ( i -- n )   vt-arg 1 max ;
: vt-digit ( d -- )   vt-np 0= if 1 to vt-np then
   vt-np 1- cells vt-p + dup @ 10 * rot + swap ! ;
: vt-next ( -- )   vt-np 0= if 1 to vt-np then
   vt-np 8 < if 0 vt-np cells vt-p + !  1 +to vt-np then ;

: vt-one { i }   ( i -- i' )   \ one parameter of ESC [ ... m, three for 38;5;n
   i vt-arg { n }
   n 0= if vt-reset then
   n 1 = if 8 to vt-bold then
   n 7 = if -1 to vt-rev then
   n 30 >= n 37 <= and if n 30 - ansi>win to vt-fg then
   n 40 >= n 47 <= and if n 40 - ansi>win to vt-bg then
   n 90 >= n 97 <= and if n 82 - ansi>win to vt-fg then
   n 100 >= n 107 <= and if n 92 - ansi>win to vt-bg then
   n 39 = if vt-default 15 and to vt-fg then
   n 49 = if vt-default 4 rshift 15 and to vt-bg then
   n 38 = n 48 = or i 1+ vt-arg 5 = and if
      i 2 + vt-arg cube  n 38 = if to vt-fg else to vt-bg then
      i 3 + exit
   then
   i 1+ ;
: vt-sgr ( -- )
   vt-np 0= if vt-reset vt-color! exit then
   0 begin dup vt-np < while vt-one repeat drop  vt-color! ;

: vt-erase-screen ( n -- )   \ 2: the whole window, else from the cursor
   2 = if
      vt-bottom 1+ vt-top ?do 0 i vt-wide vt-blank loop
   else
      vt-x vt-y vt-wide vt-x - vt-blank
      vt-bottom 1+ vt-y 1+ ?do 0 i vt-wide vt-blank loop
   then ;
create vt-cursor 8 allot
: vt-show ( f -- )
   25 vt-cursor l!  if 1 else 0 then vt-cursor 4 + l!
   stdout vt-cursor SetConsoleCursorInfo drop ;
: vt-mode ( on -- )   \ ?25 the cursor, ?1049 the other screen: the window is cleared
   0 vt-arg 25 = if vt-show exit then
   drop 0 vt-arg 1049 = if 2 vt-erase-screen  vt-left vt-top vt-goto then ;

: vt-csi ( c -- )
   vt-info 0= if drop exit then
   vt-private if
      dup [char] h = if drop -1 vt-mode exit then
      [char] l = if 0 vt-mode then exit
   then
   dup [char] m = if drop vt-sgr exit then
   dup [char] H = if drop vt-left 1 vt-arg1 1- +  vt-top 0 vt-arg1 1- + vt-goto exit then
   dup [char] J = if drop 0 vt-arg vt-erase-screen exit then
   dup [char] K = if drop vt-x vt-y vt-wide vt-x - vt-blank exit then
   dup [char] A = if drop vt-x  vt-y 0 vt-arg1 - vt-top max  vt-goto exit then
   dup [char] B = if drop vt-x  vt-y 0 vt-arg1 + vt-goto exit then
   dup [char] C = if drop vt-x 0 vt-arg1 +  vt-y vt-goto exit then
   dup [char] D = if drop vt-x 0 vt-arg1 -  vt-y vt-goto exit then
   drop ;

( ---- The text: plain runs are written, sequences are read, also across calls ---- )
create vt-title 256 allot   0 value vt-title#
: vt-osc ( c -- )   \ ]0;title BEL
   dup 7 = if drop 0 vt-title vt-title# + c!  0 to vt-state
      vt-title c@ [char] 0 = vt-title 1+ c@ [char] ; = and if vt-title 2 + SetConsoleTitleA drop then exit then
   vt-title# 254 < if vt-title vt-title# + c!  1 +to vt-title# else drop then ;
: vt-char ( c -- )
   vt-state 1 = if
      dup [char] [ = if drop 2 to vt-state  0 to vt-np  0 to vt-private  0 vt-p ! exit then
      [char] ] = if 3 to vt-state  0 to vt-title# else 0 to vt-state then exit then
   vt-state 2 = if
      dup [char] 0 >= over [char] 9 <= and if [char] 0 - vt-digit exit then
      dup [char] ; = if drop vt-next exit then
      dup [char] ? = if drop -1 to vt-private exit then
      0 to vt-state  vt-csi exit then
   vt-osc ;
: vt-plain ( a n -- n' )   \ how many characters come before the next ESC
   0 begin 2dup > if >r over r@ + c@ 27 <> r> swap else 0 then while 1+ repeat nip nip ;
: vt-run { a n }   ( a n -- a' n' )   \ writes up to the next ESC, which is taken
   a n vt-plain { k }
   k if a k win-type  a k +  n k -
   else 1 to vt-state  a 1+  n 1- then ;
: vt-type ( a n -- )
   begin dup 0> while
      vt-state 0= if vt-run
      else over c@ vt-char  1- swap 1+ swap then
   repeat 2drop ;

( ---- At start: does the console obey the sequences ---- )
create vt-probe-text 27 c, char [ c, char m c,
0 value vt-px   0 value vt-py
: vt-works? ( -- f )   \ true also when the output is no console: nothing to change
   init-console
   stdout console-mode GetConsoleMode $ffffffff and 0= if -1 exit then
   vt-info 0= if -1 exit then
   vt-x to vt-px  vt-y to vt-py
   vt-probe-text 3 win-type
   vt-info drop  vt-x vt-px = vt-y vt-py = and if -1 exit then
   vt-px vt-py vt-goto  vt-px vt-py 3 vt-blank  0 ;
: vt-start ( -- )
   vt-info drop  vt-attr to vt-default  vt-reset
   ['] vt-type is type ;
vt-works? 0= [if] vt-start [then]

only forth definitions

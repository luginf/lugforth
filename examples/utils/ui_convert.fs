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

\ Unit converter in a native window: temperatures, lengths, weights.
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md), or the web build:
\   lugforth examples/utils/ui_convert.fs
\   terminal.html?run=ui_convert.fs

ui

( ---- Numbers in millionths, as double cells: exact, and the same on 32 and 64 bits ---- )
create num 2 cells allot
0 value places   0 value digits   0 value negative   0 value good

: cv-ten ( -- )   num 2@ 10 1 m*/ num 2! ;
: cv-digit ( n -- )
   places 6 >= if drop exit then   \ more decimals than kept
   places 0< digits 12 >= and if drop 0 to good exit then
   cv-ten  s>d num 2@ d+ num 2!
   places 0< 0= if 1 +to places else
     num 2@ or 0<> if 1 +to digits then then ;
0 value seen
: cv-char ( c -- )
   dup [char] 0 >=  over [char] 9 <= and if [char] 0 - -1 to seen cv-digit exit then
   dup [char] . =  over [char] , = or if
     drop  places 0< if 0 to places else 0 to good then  exit then
   dup [char] - =  seen 0= and  negative 0= and  places 0< and if
     drop -1 to negative  exit then
   bl <> if 0 to good then ;
: cv-parse ( a n -- d f )   \ "12.5" or "-3,25" to millionths
   0 0 num 2!  -1 to places  0 to digits  0 to negative  -1 to good  0 to seen
   over + swap ?do i c@ cv-char loop
   places 0 max 6 swap ?do cv-ten loop
   num 2@ negative if dnegate then
   good seen and ;

( ---- Text being made ---- )
create out 128 allot   0 value out#
: out0   0 to out# ;
: out+ ( a n -- )   128 out# - min 0 max  >r out out# + r@ cmove  r> +to out# ;
: out$ ( -- a n )   out out# ;

0 value frac   0 value kept
create whole 2 cells allot
: cv-number ( d -- )   \ adds d to the text, without trailing zeros
   dup 0< if s" -" out+ dnegate then
   2dup 1 1000000 m*/ whole 2!
   whole 2@ 1000000 1 m*/ d- drop to frac
   whole 2@ <# #s #> out+
   frac 0= if exit then
   6 to kept
   begin frac 10 mod 0= while frac 10 / to frac  -1 +to kept repeat
   s" ." out+
   frac s>d <# kept 0 ?do # loop #> out+ ;

( ---- The units: each is n / d x 10^e metres, or grams. All fit 32 bits ---- )
: unit: ( n d e -- )   >r swap , , r> , ;
create lengths-f
   1 1 -3 unit:   1 1 -2 unit:   1 1 0 unit:   1 1 3 unit:     \ mm cm m km
   254 1 -4 unit:   3048 1 -4 unit:   9144 1 -4 unit:          \ inch foot yard
   1609344 1 -3 unit:   1852 1 0 unit:                         \ mile, nautical mile
create weights-f
   1 1 -3 unit:   1 1 0 unit:   1 1 3 unit:   1 1 6 unit:      \ mg g kg t
   45359237 16 -5 unit:   45359237 1 -5 unit:                  \ ounce pound

0 value quantity   \ 0 temperature, 1 length, 2 weight
: units# ( -- n )   quantity case 0 of 3 endof 1 of 9 endof 6 swap endcase ;
: unit-name ( i -- a n )
   quantity case
     0 of case 0 of s" Celsius (°C)" endof 1 of s" Fahrenheit (°F)" endof
               >r s" Kelvin (K)" r> endcase endof
     1 of case 0 of s" millimetre (mm)" endof  1 of s" centimetre (cm)" endof
               2 of s" metre (m)" endof        3 of s" kilometre (km)" endof
               4 of s" inch (in)" endof        5 of s" foot (ft)" endof
               6 of s" yard (yd)" endof        7 of s" mile (mi)" endof
               >r s" nautical mile (nmi)" r> endcase endof
     >r
     case 0 of s" milligram (mg)" endof  1 of s" gram (g)" endof
          2 of s" kilogram (kg)" endof   3 of s" tonne (t)" endof
          4 of s" ounce (oz)" endof      >r s" pound (lb)" r> endcase
     r>
   endcase ;
: unit-short ( i -- a n )   \ what is between the parentheses
   unit-name
   begin over c@ [char] ( <> while 1- swap 1+ swap repeat
   1- swap 1+ swap 1- ;

: unit-short ( i -- a n )   \ what is between the parentheses
   unit-name
   begin over c@ [char] ( <> while 1- swap 1+ swap repeat
   1- swap 1+ swap 1- ;

( ---- Converting ---- )
0 value minus
: d*/ ( d n1 n2 -- d' )   \ d x n1 / n2, towards zero; n1 and n2 positive
   >r >r  dup 0< to minus  dabs  r> r> m*/  minus if dnegate then ;
: to-celsius ( d unit -- c )
   case 1 of 32000000 s>d d- 5 9 d*/ endof  2 of 273150000 s>d d- endof endcase ;
: from-celsius ( c unit -- d )
   case 1 of 9 5 d*/ 32000000 s>d d+ endof  2 of 273150000 s>d d+ endof endcase ;

: gcd ( a b -- c )   begin dup while tuck mod repeat drop ;
: unit-cells ( i -- a )   3 cells *  quantity 1 = if lengths-f else weights-f then + ;
0 value from-n   0 value from-d   0 value from-e   0 value to-n   0 value to-d   0 value to-e
0 value times   0 value over-by   0 value shift   \ the result: v x times / over-by x 10^shift
: unit! ( from to -- )
   unit-cells  dup @ to to-n  dup cell+ @ to to-d  2 cells + @ to to-e
   unit-cells  dup @ to from-n  dup cell+ @ to from-d  2 cells + @ to from-e
   from-n to-d * to times   to-n from-d * to over-by   from-e to-e - to shift
   times over-by gcd  times over / to times  over-by swap / to over-by ;
: tens ( n -- 10^n )   1 swap 0 ?do 10 * loop ;
: figures ( d -- n )   dabs <# #s #> nip ;
0 value v-too-big
\ With cells of 32 bits a double has 64: no step may go past the result.
create part 2 cells allot
0 value rest   0 value s1   0 value s2
: divided ( w -- w' )   \ w x times / over-by / 10^-shift
   shift negate dup 9 > if >r times 9 tens m*/  1 r> 9 - tens m*/
   else tens times swap m*/ then
   1 over-by m*/ ;
: multiplied ( w -- w' )   \ w x times / over-by x 10^shift, from quotient and remainder
   shift 9 min to s1   shift s1 - to s2
   2dup 1 over-by m*/ part 2!
   part 2@ over-by 1 m*/ d- drop to rest
   rest s>d times 1 m*/  s2 tens 1 m*/  s1 tens over-by m*/
   part 2@ times 1 m*/  s1 tens 1 m*/  s2 tens 1 m*/  d+ ;
: scale ( d -- d' )   \ x times / over-by x 10^shift, exact, then to the nearest
   2dup figures  times s>d figures +  over-by s>d figures -  shift +  17 > if
     -1 to v-too-big 2drop 0 0 exit then
   dup 0< >r  dabs  2 1 m*/   \ twice, to round
   shift 0< if divided else multiplied then
   1 0 d+  1 2 m*/  r> if dnegate then ;
: cv-convert ( d from to -- d' )
   0 to v-too-big
   quantity 0= if >r to-celsius r> from-celsius exit then
   unit! scale ;

( ---- The window ---- )
0 value w-title   0 value w-value   0 value w-from   0 value w-to   0 value w-result

: unit-of ( choice -- i )   ui-value@ 1- 0 max ;

create cv-v 2 cells allot
: cv-update
   w-value ui-text@  dup 0= if 2drop s" " w-result ui-text! exit then
   cv-parse 0= if 2drop s" Not a number" w-result ui-text! exit then
   cv-v 2!
   out0  cv-v 2@ cv-number  s"  " out+  w-from unit-of unit-short out+  s"  = " out+
   cv-v 2@  w-from unit-of  w-to unit-of  cv-convert
   v-too-big if 2drop s" too large" out+ else
     cv-number  s"  " out+  w-to unit-of unit-short out+ then
   out$ w-result ui-text! ;

: fill-units ( choice -- )
   dup ui-clear  units# 0 ?do  i unit-name 2 pick ui-add  loop drop ;

: quantity-name ( -- a n )
   quantity case 0 of s" Temperature" endof 1 of s" Length" endof >r s" Weight" r> endcase ;

: show-quantity ( q -- )
   to quantity
   quantity-name w-title ui-text!
   w-from fill-units   w-to fill-units
   1 w-from ui-value!   2 w-to ui-value!
   cv-update ;

: pick-temperature   0 show-quantity ;
: pick-length        1 show-quantity ;
: pick-weight        2 show-quantity ;

0 value kept-from
: swap-units
   w-from ui-value@ to kept-from
   w-to ui-value@ w-from ui-value!
   kept-from w-to ui-value!
   cv-update ;

: about
   s" Unit converter, in Forth: Lugforth and IUP." ui-message ;

: build
   s" Converter" ui-window
     s" Temperature" ui-label   ui-last to w-title
     ui-entry to w-value        ['] cv-update ui-onchange
     ui-row[
       s" from" ui-label
       ui-choice to w-from      ['] cv-update ui-onchange
       s" to" ui-label
       ui-choice to w-to        ['] cv-update ui-onchange
     ]ui-row
     s" Swap units" ['] swap-units ui-button
     s" " ui-label              ui-last to w-result
   s" File" ui-menu[
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Quantity" ui-menu[
     s" Temperature" ['] pick-temperature ui-item
     s" Length" ['] pick-length ui-item
     s" Weight" ['] pick-weight ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" About" ['] about ui-item
   ]ui-menu
   \ the longest names first, so that the choices are wide enough
   1 to quantity   w-from fill-units   w-to fill-units
   0 to quantity   w-from fill-units   w-to fill-units
   1 w-from ui-value!   2 w-to ui-value! ;

build
ui-run
bye

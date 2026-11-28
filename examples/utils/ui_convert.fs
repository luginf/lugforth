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

\ Unit converter in a native window: temperatures, lengths, weights.
\ Needs liblugiup.so (make -C ports/iup, docs/en/UI.md):
\   lugforth examples/utils/ui_convert.fs

ui

( ---- Numbers in millionths: exact for the factors used, no floating point ---- )
1000000 constant one
0 value num   0 value places   0 value digits   0 value negative   0 value good

: cv-digit ( n -- )
   places 6 >= if drop exit then   \ more decimals than kept
   num 999999999999 > places 0< and if drop 0 to good exit then
   num 10 * + to num
   1 +to digits
   places 0< 0= if 1 +to places then ;
: cv-char ( c -- )
   dup [char] 0 >=  over [char] 9 <= and if [char] 0 - cv-digit exit then
   dup [char] . =  over [char] , = or if
     drop  places 0< if 0 to places else 0 to good then  exit then
   dup [char] - =  digits 0= and  negative 0= and  places 0< and if
     drop -1 to negative  exit then
   bl <> if 0 to good then ;
: cv-parse ( a n -- v f )   \ "12.5" or "-3,25" to millionths
   0 to num  -1 to places  0 to digits  0 to negative  -1 to good
   over + swap ?do i c@ cv-char loop
   places 0 max 6 swap ?do num 10 * to num loop
   negative if num negate else num then
   good digits 0> and ;

( ---- Text being made ---- )
create out 128 allot   0 value out#
: out0   0 to out# ;
: out+ ( a n -- )   128 out# - min 0 max  >r out out# + r@ cmove  r> +to out# ;
: out$ ( -- a n )   out out# ;

0 value frac   0 value whole   0 value kept
: cv-number ( v -- )   \ adds v to the text, without trailing zeros
   dup 0< if s" -" out+ negate then
   one /mod to whole  to frac
   whole 0 <# #s #> out+
   frac 0= if exit then
   6 to kept
   begin frac 10 mod 0= while frac 10 / to frac  -1 +to kept repeat
   s" ." out+
   frac 0 <# kept 0 ?do # loop #> out+ ;

( ---- The units: a name and a factor, in the smallest unit of the quantity ---- )
create lengths-f
   1000 ,  10000 ,  1000000 ,  1000000000 ,                  \ mm cm m km, in micrometres
   25400 ,  304800 ,  914400 ,  1609344000 ,  1852000000 ,   \ inch foot yard mile nautical
create weights-f
   1000000 ,  1000000000 ,  1000000000000 ,  1000000000000000 ,   \ mg g kg t, in nanograms
   28349523125 ,  453592370000 ,                                  \ ounce pound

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

: to-celsius ( v unit -- c )
   case 1 of 32000000 - 5 9 */ endof  2 of 273150000 - endof endcase ;
: from-celsius ( c unit -- v )
   case 1 of 9 5 */ 32000000 + endof  2 of 273150000 + endof endcase ;
: factor ( i -- n )
   cells quantity 1 = if lengths-f else weights-f then + @ ;
: round-half ( twice -- v )   dup 0< if 1- else 1+ then 2 / ;

0 value v-from   0 value v-to   0 value v-too-big
: cv-convert ( v from to -- v' )
   to v-to  to v-from   0 to v-too-big
   quantity 0= if v-from to-celsius v-to from-celsius exit then
   \ the result must fit in a cell
   v-from factor v-to factor > if
     dup abs  4000000000000000000 v-to factor v-from factor */ > if
       drop -1 to v-too-big 0 exit then
   then
   v-from factor 2 *  v-to factor */  round-half ;

( ---- The window ---- )
0 value w-title   0 value w-value   0 value w-from   0 value w-to   0 value w-result

: unit-of ( choice -- i )   ui-value@ 1- 0 max ;

0 value cv-v
: cv-update
   w-value ui-text@  dup 0= if 2drop s" " w-result ui-text! exit then
   cv-parse 0= if drop s" Not a number" w-result ui-text! exit then
   to cv-v
   out0  cv-v cv-number  s"  " out+  w-from unit-of unit-short out+  s"  = " out+
   cv-v  w-from unit-of  w-to unit-of  cv-convert
   v-too-big if drop s" too large" out+ else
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

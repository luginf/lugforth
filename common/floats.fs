\ Copyright 2021 Bradley D. Nelson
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

forth definitions internals

: sf, ( r -- ) here sf! sfloat allot ;

: f, ( r -- ) here f! /float allot ;
: afliteral ( r -- ) ['] DOFLIT , f, align ;
: fliteral   afliteral ; immediate

: fconstant ( r "name" ) create f, align does> f@ ;
: fvariable ( "name" ) create /float allot align ;

6 value precision
: set-precision ( n -- ) to precision ;

( Add recognizer for floats. )
also recognizers definitions
: REC-FNUM ( c-addr len -- f addr1 | addr2 )
  s>float? if
    ['] afliteral RECTYPE-NUM
  else
    RECTYPE-NONE
  then
;
' REC-FNUM +RECOGNIZER
previous definitions

internals definitions
: f>s-near ( r -- n )   ( to the nearest integer )
  fdup f>s dup s>f f- 0.5e f< 0= if 1+ then ;
cell 8 = [IF] 18 [ELSE] 9 [THEN] constant places-max   ( the powers of ten that a cell holds )
: places ( -- n ) precision 0 max places-max min ;
: 10^places ( -- u ) 1 places for aft 10 * then next ;
( the largest value that goes through one integer: past 2^30 a single is too coarse for its last digits )
: int-max ( -- r ) 1 /float 8 * 2 - lshift s>f ;
: #places ( u -- u' )   ( the digits after the point, and the point: u' is what is left )
  precision places - 0 max for aft [char] 0 hold then next
  places for aft 10 /mod swap [char] 0 + hold then next  [char] . hold ;
( r is rounded to the last digit shown. All the digits go through one integer when it fits; )
( past that, the integer part is apart from the others. )
: #f+s ( r -- ) fdup 10^places s>f f* fdup int-max f< if
    fnip f>s-near #places
  else
    fdrop fdup f>s dup s>f f- 10^places s>f f* f>s-near
    dup 10^places = if drop 1+ 0 then  #places drop
  then 0 #s ;
forth definitions internals
: #fs ( r -- ) fdup f0< if fnegate #f+s [char] - hold else #f+s then ;
: f. ( r -- ) <# #fs #> type space ;
internals definitions
: rawf.s   fdepth 0 max for aft fp@ r@ /float * - f@ f. then next ;
: default-fprompt default-prompt fdepth if ."  F: " rawf.s then ;
' default-fprompt is prompt
forth definitions internals
: f.s   ." <" fdepth n. ." > " rawf.s ;
forth definitions

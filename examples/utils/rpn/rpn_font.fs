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

\ A font of 3 by 5 pixels (the capitals, the digits and a few signs), shared by the
\ windows of the RPN calculator. glyph gives the 15 bits of a character, row after row,
\ the top left pixel in bit 14. Standard words only.

create font35 0 , 9346 , 0 , 0 , 0 , 0 , 0 , 0 , 5265 , 17556 , 0 , 0 ,
  0 , 448 , 2 , 4772 , 31599 , 11415 , 29671 , 29391 , 23497 , 31183 ,
  31215 , 29266 , 31727 , 31695 , 1040 , 0 , 0 , 0 , 0 , 29378 , 0 , 31725 ,
  27566 , 31015 , 27502 , 31143 , 31140 , 31087 , 23533 , 29847 , 4719 ,
  23469 , 18727 , 24557 , 27501 , 31599 , 31716 , 31609 , 31661 , 31183 ,
  29842 , 23407 , 23402 , 23549 , 23213 , 23186 , 29351 ,
: glyph ( c -- bits )
   dup [char] a [char] z 1+ within if 32 - then
   dup [char] + = if drop 1488 exit then   dup [char] * = if drop 680 exit then
   dup [char] ^ = if drop 10752 exit then  dup [char] = = if drop 3640 exit then
   dup [char] < = if drop 5393 exit then   dup [char] _ = if drop 7 exit then
   dup 32 91 within if 32 - cells font35 + @ else drop 0 then ;

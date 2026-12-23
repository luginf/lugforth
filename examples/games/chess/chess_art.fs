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

\ The pictures of the pieces, 12 by 12 (x the outline, o the inside), and a
\ font of 3 by 5 pixels for the capitals, the digits and a few signs: shared
\ by gfx_chess.fs (SDL2) and ui_chess.fs (a native window). Standard Forth.
\   art-row ( kind row -- a )   the 12 characters of a row of a piece, kind 1..6
\   glyph ( c -- bits )         15 bits, the top left pixel is bit 14

\ The table is allotted first: a string typed at the top level may sit at here.
create piece-art 6 12 * 12 * allot
0 value art-at
: art, ( a n -- )   piece-art art-at + swap move  art-at 12 + to art-at ;
\ pawn
s" ............" art,   s" .....xx....." art,   s" ....xoox...." art,
s" ....xoox...." art,   s" .....xx....." art,   s" ....xoox...." art,
s" ...xoooox..." art,   s" ....xoox...." art,   s" ...xoooox..." art,
s" ..xoooooox.." art,   s" ..xxxxxxxx.." art,   s" ............" art,
\ knight
s" ............" art,   s" ....xx......" art,   s" ...xooxx...." art,
s" ..xoooooxx.." art,   s" ..xooxooox.." art,   s" .xoooooooox." art,
s" .xxxxxoooox." art,   s" .....xoooox." art,   s" ....xoooox.." art,
s" ...xooooox.." art,   s" ..xxxxxxxxx." art,   s" ............" art,
\ bishop
s" ............" art,   s" .....xx....." art,   s" ....xoox...." art,
s" ...xooxox..." art,   s" ...xoxoox..." art,   s" ...xoooox..." art,
s" ....xoox...." art,   s" .....xx....." art,   s" ....xoox...." art,
s" ...xoooox..." art,   s" ..xxxxxxxx.." art,   s" ............" art,
\ rook
s" ............" art,   s" ..xx.xx.xx.." art,   s" ..xoxooxox.." art,
s" ..xoooooox.." art,   s" ...xxxxxx..." art,   s" ...xoooox..." art,
s" ...xoooox..." art,   s" ...xoooox..." art,   s" ..xxxxxxxx.." art,
s" ..xoooooox.." art,   s" ..xxxxxxxx.." art,   s" ............" art,
\ queen
s" .....xx....." art,   s" ..x..xx..x.." art,   s" .xox.xx.xox." art,
s" .xooxooxoox." art,   s" ..xoooooox.." art,   s" ..xoooooox.." art,
s" ...xoooox..." art,   s" ...xoooox..." art,   s" ..xxxxxxxx.." art,
s" ..xoooooox.." art,   s" ..xxxxxxxx.." art,   s" ............" art,
\ king
s" .....xx....." art,   s" ....xxxx...." art,   s" .....xx....." art,
s" ..xx.xx.xx.." art,   s" .xooxooxoox." art,   s" .xoooooooox." art,
s" ..xoooooox.." art,   s" ...xoooox..." art,   s" ...xoooox..." art,
s" ..xxxxxxxx.." art,   s" ..xoooooox.." art,   s" ..xxxxxxxx.." art,
: art-row ( kind row -- a )   swap 1- 12 * + 12 * piece-art + ;

\ The characters from the space (32) to Z (90); a lower case letter is shown
\ as its capital.
create font35 0 , 9346 , 0 , 0 , 0 , 0 , 0 , 0 , 5265 , 17556 , 0 , 0 ,
  0 , 448 , 2 , 4772 , 31599 , 11415 , 29671 , 29391 , 23497 , 31183 ,
  31215 , 29266 , 31727 , 31695 , 1040 , 0 , 0 , 0 , 0 , 29378 , 0 , 31725 ,
  27566 , 31015 , 27502 , 31143 , 31140 , 31087 , 23533 , 29847 , 4719 ,
  23469 , 18727 , 24557 , 27501 , 31599 , 31716 , 31609 , 31661 , 31183 ,
  29842 , 23407 , 23402 , 23549 , 23213 , 23186 , 29351 ,
: glyph ( c -- bits )
   dup [char] a [char] z 1+ within if 32 - then
   dup 32 91 within if 32 - cells font35 + @ else drop 0 then ;

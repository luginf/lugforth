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

\ Round dials for the ui windows, drawn on the canvas (the ui library has no dial widget): a ring,
\ a blue needle over 270 degrees, the name above and the value below. A drag up or down turns the
\ dial under the mouse (one pixel, one unit; values 0 to 100). Say `ui` before including it, and
\ see ui_dials_demo.fs, or ../music/ym2612/ui_glitch.fs which has nine of them.
\
\   dials-init    ( n cols name-xt text-xt change-xt -- )   n dials in cols columns:
\                   name-xt ( i -- a u )   the name above a dial
\                   text-xt ( i -- a u )   the text under it (dial@ gives the number)
\                   change-xt ( i -- )     runs after a drag has turned dial i
\   dials-canvas  ( -- )    the canvas of the dials, the first one drawn (put it where it goes in the window)
\   dials-draw    ( -- )    draws them again: after dial! or a change of the texts
\   dial@  dial!  ( i -- v ) ( v i -- )   the value, 0 to 100
\   dial-steps!   ( steps i -- )   the dial i takes only steps + 1 positions (5: 0 20 40 60 80 100); 0 for all
\ Text is the 8 by 8 font of ui-print, so the names are in capitals; a name up to 15 letters fits.

130 constant dial-cell   32 constant dial-r
16 constant dial-max
create dial-v      dial-max cells allot
create dial-steps  dial-max cells allot
0 value dial-n   3 value dial-cols
0 value dial-name-xt   0 value dial-text-xt   0 value dial-change-xt
-1 value dial-drag   0 value dial-y0   0 value dial-v0
variable dial-cx   variable dial-cy   variable dial-deg   variable dial-sc   variable dial-ty

: dial@ ( i -- v )   cells dial-v + @ ;
: dial! ( v i -- )   cells dial-v + ! ;
: dial-steps! ( steps i -- )   cells dial-steps + ! ;
: dials-init ( n cols name-xt text-xt change-xt -- )
   to dial-change-xt  to dial-text-xt  to dial-name-xt  to dial-cols  to dial-n
   dial-max 0 do  50 i dial!  0 i dial-steps!  loop  -1 to dial-drag ;

: dial-sin ( deg -- n )   \ 1000 times the sine (Bhaskara's approximation, 0.2 percent)
   360 mod dup 0< if 360 + then
   dup 180 >= if 180 - true else false then >r
   dup 180 swap - *
   dup 4000 * swap 40500 swap - /
   r> if negate then ;
: dial-angle ( v -- deg )   270 100 */ 225 swap - ;        \ 225 degrees at 0, -45 at 100
: dial-snap ( v i -- v' )   cells dial-steps + @ ?dup if  >r r@ * 50 + 100 / 100 r> */  then ;

: dial-center ( i -- x y )   dial-cols /mod  dial-cell * dial-r + 30 +  swap dial-cell * dial-cell 2/ +  swap ;
: dial-text ( a u scale y -- )   \ text centred on the column of the dial, in the ink
   dial-ty !  dup ui-print-scale  dial-sc !
   dup 4 * dial-sc @ *  dial-cx @ swap -  dial-ty @ ui-print ;

\ A disc, filled with the ink: a polygon of 40 points (sixteenths of a pixel).
create dial-pts   80 cells allot
create dial-cos   40 cells allot   create dial-sn   40 cells allot
: dial-table ( -- )   40 0 do  i 9 *  dup 90 + dial-sin i cells dial-cos + !  dial-sin i cells dial-sn + !  loop ;
dial-table
variable dial-dx   variable dial-dy   variable dial-dr
: dial-disc ( x y r rgb -- )
   ui-ink  dial-dr !  dial-dy !  dial-dx !
   40 0 do
      dial-dx @  i cells dial-cos + @ dial-dr @ 1000 */ +  16 *   i 2* cells dial-pts + !
      dial-dy @  i cells dial-sn + @  dial-dr @ 1000 */ -  16 *   i 2* 1+ cells dial-pts + !
   loop
   dial-pts 40 ui-polygon ;
: dial-grey ( v -- rgb )   dup 8 lshift  over 16 lshift or  swap 3 + 255 min or ;   \ a neutral grey

12 constant dial-steps#
: dial-body ( -- )   \ a soft shadow, a thin rim, then light discs shrinking towards the top left
   dial-cx @ 2 +  dial-cy @ 4 +  dial-r 2 +  $e4e4e6 dial-disc
   dial-cx @ 1 +  dial-cy @ 2 +  dial-r 1 +  $cfcfd3 dial-disc
   dial-cx @  dial-cy @  dial-r 1+  $b4b4ba dial-disc
   dial-steps# 0 do
      dial-cx @ i dial-r * 60 / -   dial-cy @ i dial-r * 60 / -
      dial-r i dial-r * dial-steps# 1+ / -
      200 i 55 * dial-steps# 1- / +  dial-grey  dial-disc
   loop ;
: dial-ticks ( v -- )   \ dashes round the dial, darker up to the value
   21 0 do
      i 5 * dial-angle dial-deg !
      dup i 5 * >= if $383840 else $c4c4ca then ui-ink  2 ui-pen
      dial-cx @ dial-deg @ 90 + dial-sin dial-r 6 + 1000 */ +
      dial-cy @ dial-deg @ dial-sin dial-r 6 + 1000 */ -
      dial-cx @ dial-deg @ 90 + dial-sin dial-r 11 + 1000 */ +
      dial-cy @ dial-deg @ dial-sin dial-r 11 + 1000 */ -   ui-line
   loop drop ;
: dial-draw ( i -- )
   dup dial-center dial-cy ! dial-cx !
   dial-body
   dup dial@  dup dial-ticks
   dial-angle dial-deg !
   $34343c ui-ink  4 ui-pen
   dial-cx @ dial-deg @ 90 + dial-sin dial-r 55 * 100 / 1000 */ +   dial-cy @ dial-deg @ dial-sin dial-r 55 * 100 / 1000 */ -
   dial-cx @ dial-deg @ 90 + dial-sin dial-r 85 * 100 / 1000 */ +  dial-cy @ dial-deg @ dial-sin dial-r 85 * 100 / 1000 */ -
   ui-line
   $202020 ui-ink
   dup dial-name-xt execute  1 dial-cy @ dial-r - 26 - dial-text
   dial-text-xt execute      2 dial-cy @ dial-r + 12 + dial-text ;
: dials-draw ( -- )   ui-erase  dial-n 0 ?do i dial-draw loop ;

: dials-mouse ( -- )   \ the mouse on the canvas: a drag up or down turns the dial under it
   ui-mouse-kind ui-down = if
      ui-mouse  dial-cell / swap dial-cell / swap  dial-cols * +   ( the dial under it )
      dup dial-n < if
         to dial-drag  ui-mouse nip to dial-y0  dial-drag dial@ to dial-v0
      else drop -1 to dial-drag then
      exit
   then
   ui-mouse-kind ui-drag = dial-drag -1 > and if
      dial-v0  dial-y0 ui-mouse nip -  +  0 max 100 min  dial-drag dial-snap
      dial-drag dial!  dial-drag dial-change-xt execute  dials-draw
      exit
   then
   ui-mouse-kind ui-up = if -1 to dial-drag then ;

: dials-canvas ( -- )
   dial-cols dial-cell *   dial-n dial-cols + 1- dial-cols / dial-cell *   ['] dials-mouse ui-canvas
   dials-draw ;

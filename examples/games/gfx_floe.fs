#! /usr/bin/env lugforth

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

\ Floe: a puzzle on the ice, with SDL2. A penguin and a seal slide until something stops them.
\ The penguin eats the fish on its way; the seal eats nothing, but it stops the penguin where you
\ need it. Eat all the fish of 24 levels, in as few moves as you can. The rules are in floe.fs (with
\ where the idea comes from), the levels in floe_levels.fs (drawn by floe_make.fs, each
\ with its shortest solution), the pictures in gfx_floe_sprites.fs. Only libSDL2 is needed; the same file runs
\ on the web (gfx_floe.html).
\   arrows or wasd       slide            space, enter or tab   the other animal
\   u or backspace       take back        r                     start the level again
\   n  b                 next level, the one before              h   show the solution
\   mouse: click on an animal to take it, elsewhere to slide that way       esc   quit

gfx
\ on the web the page has loaded these files first
[undefined] spr-draw [if] include ../graphics/gfx_spr.fs [then]
[undefined] penguin-r [if] include gfx_floe_sprites.fs [then]
[undefined] fl-load [if] include floe.fs [then]
fl-nlev 0= [if] include floe_levels.fs [then]

16 constant fg-t                                  \ a cell, in pixels
fl-w fg-t * constant fg-w
fl-h fg-t * constant fg-fh                        \ the height of the field
fg-fh 32 + constant fg-h

0 value fg-state       \ 0 title, 1 playing, 2 level done, 3 the solution is shown, 4 the end
0 value fg-lev   0 value fg-sel   0 value fg-moves   0 value fg-frame
0 value fg-timer   0 value fg-dirty   0 value fg-perfect   0 value fg-helped
create fg-face 0 , 0 ,                            \ where the animals look: a direction
\ the slide going on: who, where to, pixels done in this cell, cells done
-1 value fg-who   0 value fg-dir   0 value fg-off   0 value fg-gone
-1 value fg-next                                  \ a direction asked for during a slide
0 value fg-sol   0 value fg-soln

( ---- Taking back ---- )
256 constant fg-umax
create fg-undo fg-umax 4 * cells allot
0 value fg-un   0 value fg-kept                    \ the next place, and how many are remembered
: fg-uat ( i -- a )   fg-umax mod 4 * cells fg-undo + ;
: fg-keep ( -- )
  fg-un fg-uat  fl-peng over !  cell+ fl-seal over !  cell+ fl-mask over !  cell+ fg-sel swap !
  1 +to fg-un   fg-kept 1+ fg-umax min to fg-kept ;
: fg-back ( -- )
  fg-kept 0= if exit then
  -1 +to fg-un   -1 +to fg-kept
  fg-un fg-uat  dup @ to fl-peng  cell+ dup @ to fl-seal  cell+ dup @ to fl-mask  cell+ @ to fg-sel
  -1 to fg-who  -1 to fg-next  -1 +to fg-moves  1 to fg-dirty ;

( ---- The moves ---- )
: fg-start ( n -- )   \ the level n
  dup to fg-lev fl-load
  0 to fg-un  0 to fg-kept  0 to fg-moves  0 to fg-sel  -1 to fg-who  -1 to fg-next
  1 fg-face !  0 fg-face cell+ !  1 to fg-state  1 to fg-dirty ;
: fg-go ( who d -- )   \ the animal sets off, if it can
  2dup fl-can? 0= if 2drop 110 25 beep exit then
  fg-keep   1 +to fg-moves
  2dup swap cells fg-face + !
  to fg-dir to fg-who   0 to fg-off  0 to fg-gone ;
: fg-won ( -- )
  fg-state 3 = if 1 to fg-helped then
  fg-moves fg-lev fl-sol nip <= fg-state 1 = and fg-helped 0= and to fg-perfect
  2 to fg-state   0 to fg-timer
  523 70 beep 659 70 beep 784 70 beep 1046 180 beep   fg-perfect if 1318 90 beep 1568 240 beep then ;
: fg-arrive ( -- )   \ against something
  1 fg-face fg-who cells + !   -1 to fg-who
  fl-done? if fg-won exit then
  165 30 beep
  fg-next -1 > if fg-sel fg-next  -1 to fg-next  fg-go then ;
: fg-slide ( -- )   \ 4 pixels a step, 60 steps a second
  fg-who 0< if exit then
  1 to fg-dirty   4 +to fg-off
  fg-off fg-t < if exit then
  0 to fg-off   1 +to fg-gone
  fl-mask  fg-who fg-dir fl-step  fl-mask <> if 988 25 beep 1318 35 beep then
  fg-who fg-dir fl-can? 0= if fg-arrive then ;
: fg-push ( d -- )   \ a direction asked for by the player
  fg-who 0< if fg-sel swap fg-go else to fg-next then ;
: fg-swap ( -- )   fg-who 0< if 1 fg-sel - to fg-sel  660 20 beep  1 to fg-dirty then ;

( ---- The solution, move after move ---- )
: fg-show ( -- )
  fg-lev fg-start   1 to fg-helped   3 to fg-state   0 to fg-sol  30 to fg-timer ;
: fg-solve ( -- )
  fg-who -1 > if exit then
  -1 +to fg-timer  fg-timer 0> if exit then
  fg-lev fl-sol to fg-soln  fg-sol + c@ fl-move   over to fg-sel  fg-go
  1 +to fg-sol  16 to fg-timer ;
: fg-again ( -- )   0 to fg-helped  fg-lev fg-start ;
: fg-after ( -- )   \ after a level
  fg-state 2 = fg-helped and if fg-again exit then       \ it was shown: now you
  fg-lev 1+ fl-nlev = if 4 to fg-state  1 to fg-dirty exit then
  0 to fg-helped  fg-lev 1+ fg-start ;

( ---- Keys and mouse ---- )
create fg-was 256 allot   fg-was 256 erase
: fg-just ( k -- f )   ( pressed now, not at the last look )
  dup pressed? swap 255 and fg-was + 2dup c@ 0= and >r c! r> ;
: fg-either ( k k -- f )   fg-just swap fg-just or ;
: fg-key-dir ( -- d )   ( or -1 )
  -1
  key-right [char] d fg-either if drop 0 then
  key-down [char] s fg-either if drop 1 then
  key-left [char] a fg-either if drop 2 then
  key-up [char] w fg-either if drop 3 then ;
: fg-ok? ( -- f )   key-space key-enter fg-either  key-tab fg-just or ;
0 value fg-mx   0 value fg-my
: fg-click ( -- )   \ an animal: take it; elsewhere: slide that way
  mouse-x fg-t / to fg-mx   mouse-y fg-t / to fg-my
  fg-mx 0 fl-w within fg-my 0 fl-h within and 0= if exit then
  fg-my fl-w * fg-mx +
  dup fl-peng = if drop 0 to fg-sel 1 to fg-dirty exit then
  fl-seal = if 1 to fg-sel 1 to fg-dirty exit then
  fg-sel fl-at fl-w /mod  fg-my swap - to fg-my  fg-mx swap - to fg-mx
  fg-mx abs fg-my abs > if fg-mx 0< if 2 else 0 then else fg-my 0< if 3 else 1 then then
  fg-push ;
: fg-play-keys ( ok click -- )
  if fg-click then   if fg-swap then
  fg-key-dir dup -1 > if fg-push else drop then
  [char] u key-backspace fg-either if fg-back then
  [char] r fg-just if fg-again then
  [char] h fg-just if fg-show then
  [char] n fg-just if 0 to fg-helped  fg-lev 1+ fl-nlev mod fg-start then
  [char] b fg-just if 0 to fg-helped  fg-lev fl-nlev + 1- fl-nlev mod fg-start then ;
: fg-keys ( -- )
  fg-ok?  LEFT-BUTTON fg-just
  fg-state 1 = if fg-play-keys exit then
  or
  fg-state case
    0 of if 0 fg-start then endof
    2 of fg-timer 20 > and if fg-after then endof
    3 of [char] r fg-just or [char] h fg-just or if fg-again then endof
    4 of if 0 to fg-state 1 to fg-dirty then endof
    nip
  endcase ;
: fg-step ( -- )
  1 +to fg-frame
  fg-keys fg-slide
  fg-state 3 = if fg-solve then
  fg-state 2 = if 1 +to fg-timer then
  fg-frame 24 mod 0= if 1 to fg-dirty then ;       \ the fish move

( ---- Drawing: a tiny 3x5 pixel font ---- )
create fg-digits
  $7b6f , $2c97 , $73e7 , $73cf , $5bc9 , $79cf , $79ef , $7249 , $7bef , $7bcf ,
create fg-font   ( A to Z )
  $2bed , $6bae , $3923 , $6b6e , $79a7 , $79a4 , $396b , $5bed , $7497 , $126a , $5bad , $4927 , $5fed ,
  $6b6d , $2b6a , $6ba4 , $2b7b , $6bad , $388e , $7492 , $5b6f , $5b6a , $5bfd , $5aad , $5a92 , $72a7 ,
: fg-bits { bits x y s }
  15 0 do  bits 14 i - rshift 1 and if  x i 3 mod s * +  y i 3 / s * +  s s box then  loop ;
: fg-number { n digits x y s }   ( right aligned in digits places )
  digits 0 do
    i 0= n 0<> or if n 10 mod cells fg-digits + @  x digits 1- i - s 4 * * +  y s fg-bits then
    n 10 / to n
  loop ;
: fg-glyph ( c -- bits )
  32 or dup 97 < over 122 > or if drop 0 exit then  97 - cells fg-font + @ ;
: fg-text { a n x y s }   n 0 ?do  a i + c@ fg-glyph  x i 4 s * * +  y s fg-bits  loop ;
: fg-center { a n y s }   a n  fg-w n 4 * 1- s * - 2 /  y s fg-text ;

( ---- Drawing: the ordered dither ---- )
\ sixteen thresholds: a level of 0 to 16 lights as many pixels of each square of 4 by 4
create fg-bayer  0 c, 8 c, 2 c, 10 c,  12 c, 4 c, 14 c, 6 c,  3 c, 11 c, 1 c, 9 c,  15 c, 7 c, 13 c, 5 c,
: fg-lit? ( x y level -- f )   >r 3 and 4 * swap 3 and + fg-bayer + c@ r> < ;
: fg-dither { x y w h lv s }   \ the color over what is there, in dots of s pixels
  h s / 0 ?do w s / 0 ?do
    i j lv fg-lit? if  x i s * +  y j s * +  s s box then
  loop loop ;
\ a whole row of the screen in dots of 2 pixels: only the dots that are lit are looked at
: fg-row { y lv }
  4 0 do i y 2 / lv fg-lit? if  fg-w i 2* ?do  i y 2 2 box  8 +loop then loop ;

( ---- Drawing: the field ---- )
: fg-wall? ( c -- f )   dup 0< if drop 1 else fl-wall + c@ then ;
: fg-xy ( c -- x y )   fl-w /mod fg-t * swap fg-t * swap ;
: fg-floor { c x y }   \ scratches, and the shade of the block above
  c fl-w - fg-wall? if  $5090c8 color  x y 16 4 8 1 fg-dither  x y 4 + 16 4 3 1 fg-dither then
  c 1- fg-wall? if  $8cc4e8 color  x y 4 + 3 12 7 1 fg-dither then
  c 37 * 11 + 7 mod  dup 3 < if
    $ffffff color   4 0 do  dup 3 * 3 + x + i 2* +  y 12 + i 2* -  2 1 box  loop
  then drop ;
: fg-field ( -- )
  $d0ecf8 color  0 0 fg-w fg-fh box
  fl-cells 0 do
    i fl-wall + c@ if
      i fl-w - fg-wall? if ice-block else ice-snow then  i fg-xy spr-draw
    else i i fg-xy fg-floor then
  loop ;
: fg-fishes ( -- )
  fl-cells 0 do
    i fl-fish? if
      $8cc4e8 color  i fg-xy 12 + swap 3 + swap 10 2 8 1 fg-dither
      herring  i fg-xy  fg-frame 24 / i + 1 and -  spr-draw
    then
  loop ;
: fg-pos ( who -- x y )   \ in pixels, the slide counted
  dup fl-at fg-xy  rot fg-who = if
    fg-dir 1 and if fg-dir 2 - negate fg-off * + else swap 1 fg-dir - fg-off * + swap then
  then ;
: fg-shade { x y }   $5090c8 color  x 2 + y 13 + 12 3 8 1 fg-dither ;
: fg-trail { x y }   \ the ice dust behind a slide
  $ffffff color
  fg-dir case
    0 of x 14 - y 10 + 14 4 endof
    1 of x 4 + y 14 - 8 14 endof
    2 of x 16 + y 10 + 14 4 endof
    x 4 + y 16 + 8 14 4 roll
  endcase  6 1 fg-dither ;
: fg-mark { x y }   \ the animal you hold: four corners
  $f0603c color   fg-frame 24 / 1 and { k }
  x k - y k - 4 1 box  x k - y k - 1 4 box
  x 12 + k + y k - 4 1 box  x 15 + k + y k - 1 4 box
  x k - y 15 + k + 4 1 box  x k - y 12 + k + 1 4 box
  x 12 + k + y 15 + k + 4 1 box  x 15 + k + y 12 + k + 1 4 box ;
: fg-penguin ( -- spr )
  fg-who 0= 0= if penguin exit then
  fg-dir case 0 of penguin-r endof 1 of penguin-d endof 2 of penguin-l endof penguin-u swap endcase ;
0 value fg-seal-left
: fg-sealpic ( -- spr )
  fg-who 1 = if fg-dir 0= if 0 to fg-seal-left then  fg-dir 2 = if 1 to fg-seal-left then then
  fg-seal-left if seal-l else seal-r then ;
: fg-animal { spr who }
  who fg-pos { x y }
  who fg-who = if x y fg-trail then
  x y fg-shade   spr x y spr-draw
  who fg-sel = fg-who 0< and fg-state 1 = and if x y fg-mark then ;

( ---- Drawing: the bar under the field, the messages ---- )
: fg-eaten ( -- n )   0 fl-nfish 0 ?do fl-mask i rshift 1 and 0= if 1+ then loop ;
: fg-bar ( -- )
  $1c3866 color  0 fg-fh fg-w 32 box
  $2c5c98 color  0 fg-fh fg-w 4 12 1 fg-dither  0 fg-fh 4 + fg-w 4 6 1 fg-dither  0 fg-fh 8 + fg-w 4 2 1 fg-dither
  $8cc4e8 color  s" LEVEL" 6 fg-fh 8 + 2 fg-text   s" MOVES" 84 fg-fh 8 + 2 fg-text  s" BEST" 162 fg-fh 8 + 2 fg-text
  $f4faff color  fg-lev 1+ 2 50 fg-fh 8 + 2 fg-number   fg-moves 3 126 fg-fh 8 + 2 fg-number
  $f8d048 color  fg-lev fl-sol nip 2 200 fg-fh 8 + 2 fg-number
  fl-nfish 0 ?do   \ a light for each fish
    i fg-eaten < if $f0603c else $0c1c38 then color  6 i 9 * +  fg-fh 22 +  7 5 box
  loop
  $5090c8 color  s" U BACK  R AGAIN  H HELP" 124 fg-fh 23 + 1 fg-text ;
: fg-veil ( -- )   \ a dark band across the field, its edges dithered
  $101828 color  0 56 fg-w 44 box
  0 48 fg-w 4 5 1 fg-dither  0 52 fg-w 4 11 1 fg-dither
  0 100 fg-w 4 11 1 fg-dither  0 104 fg-w 4 5 1 fg-dither ;
: fg-done-box ( -- )
  fg-veil
  fg-perfect if $f8d048 color s" PERFECT" 62 4 fg-center else
    $c8e8f8 color  fg-helped if s" YOUR TURN" else s" WELL DONE" then 62 4 fg-center then
  $5090c8 color  s" PRESS SPACE" 88 2 fg-center ;

( ---- Drawing: the title, a night with an aurora ---- )
: fg-hill { x y w rgb }   \ a mountain of ice: steps of 2 pixels, its right side in the shade
  w 2 / 0 do
    rgb color  x i - y i +  i 2* 2 + 2 box
    $f4faff color  i 12 < if x i - y i + i 2* 2 + 2 box then
    $1c3866 color  i 2 / 0 ?do  x i 2* + y j + i j + 2 and +  2 2 box loop
  2 +loop ;
0 value fg-base
: fg-aurora ( -- )   \ curtains of light: columns of dots, thinner upward
  fg-w 0 do
    i 7 * 32 mod 16 - abs  i 3 / 23 mod 11 - abs + 2 * 14 + to fg-base
    26 0 do
      j 2 / i 26 i - 2 / fg-lit? if
        i 9 < if $60e0a8 else i 17 < if $38a890 else $306898 then then color
        j fg-base 26 + i 2* -  2 2 box
      then
    loop
  2 +loop ;
\ FLOE in big letters (the O is the digit 0: the one of the font is a diamond)
create fg-big  $79a4 , $4927 , $7b6f , $79a7 ,
: fg-logo { y }   4 0 do  i cells fg-big + @  i 48 * 22 + y 12 fg-bits  loop ;
: fg-logo-shade { y }   \ the foot of the letters, darker and darker, in dots of 2 pixels
  4 0 do 15 0 do
    j cells fg-big + @  14 i - rshift 1 and if
      j 48 * 22 + i 3 mod 12 * +   y i 3 / 12 * +   12 12  i 3 / 1- 0 max 3 *  2 fg-dither
    then
  loop loop ;
: fg-title ( -- )
  $0c1030 color  0 0 fg-w fg-h box
  $1c3866 color  56 0 do  i 2* 24 +  i 16 * 56 /  fg-row loop
  $2c5c98 color  24 0 do  i 2* 88 +  i 16 * 30 /  fg-row loop
  $f4faff color  30 0 do  i 71 * 13 + fg-w mod  i 37 * 5 + 90 mod  1 1 box loop
  fg-aurora
  44 92 48 $8cc4e8 fg-hill   176 84 60 $5090c8 fg-hill   112 104 40 $8cc4e8 fg-hill
  $d0ecf8 color  0 136 fg-w 56 box
  $8cc4e8 color  12 0 do  136 i 2* +  13 i - fg-row loop
  $101828 color  30 fg-logo   $c8e8f8 color  27 fg-logo
  $8cc4e8 color  27 fg-logo-shade
  penguin-r 62 146 2 spr-drawn   herring 104 146 2 spr-drawn   seal-l 138 144 2 spr-drawn
  fg-frame 48 / 1 and if $1c3866 color  s" PRESS SPACE" 180 2 fg-center then ;
: fg-end ( -- )
  fg-title fg-veil
  $f8d048 color  s" THE SEA IS FREE" 62 3 fg-center
  $c8e8f8 color  s" ALL THE FISH ARE EATEN" 86 2 fg-center ;

: fg-draw ( -- )
  fg-state 0= if fg-title flip exit then
  fg-state 4 = if fg-end flip exit then
  fg-field fg-fishes
  fg-sealpic 1 fg-animal   fg-penguin 0 fg-animal
  fg-bar
  fg-state 3 = if $f0603c color  s" SOLUTION" 4 2 fg-center then
  fg-state 2 = if fg-done-box then
  flip ;

( ---- The loop: a picture is only drawn when something moved ---- )
0 value fg-last
: fg-steps ( -- )
  ticks fg-last - 160 > if ticks 16 - to fg-last then
  begin ticks fg-last - 16 >= while  16 +to fg-last  fg-step  repeat ;
: fg-frame-once ( -- )
  events   key-esc pressed? if quit! then
  fg-steps
  fg-dirty if 0 to fg-dirty fg-draw then
  8 delay ;
: fg-run ( -- )   begin fg-frame-once quit? until close-screen ;

[defined] floe-no-run [if] [else]
3 to zoom
fg-w fg-h screen
s" Floe" title
1 to fg-dirty   ticks to fg-last
fg-run
script-bye
[then]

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

\ The terminal of the desktops (desktop.fs with SDL, ui_desktop.fs with the ui words): a
\ grid of characters with their colors, the ANSI codes the editors send (t-putc), and
\ the ring of keys typed for the program (tq-). Each desktop draws the grid its way,
\ and has its own t-type (it also asks for the window to be drawn again).

( ---- The terminal: a grid of characters with colors, and the ANSI codes the editors use ---- )
120 constant t-max-c   50 constant t-max-r
create t-chars t-max-c t-max-r * 4 * allot     ( code points )
create t-attrs t-max-c t-max-r * 4 * allot     ( as in the console: 9 bits of foreground, 9 of background, flags )
0 value t-cols   0 value t-rows   0 value t-cw   0 value t-ch
0 value t-x   0 value t-y   0 value t-sx   0 value t-sy
0 value t-sgr   0 value t-curvis
0 value t-esc   0 value t-p1   0 value t-p2   0 value t-acc   0 value t-np   0 value t-priv
0 value t-ucp   0 value t-uneed
create t-prm 8 cells allot
$d2d2d2 value t-fg   $101018 value t-bg
: t-i ( x y -- i ) t-max-c * + ;
: t-set ( c x y -- )   t-i dup >r 4 * t-chars + l!  t-sgr r> 4 * t-attrs + l! ;
: t-blank ( x y n -- )   \ n cells from x y emptied
  0 { x y n i }
  begin i n < while
    32 x i + y t-i 4 * t-chars + l!   0 x i + y t-i 4 * t-attrs + l!
    1 +to i
  repeat ;
: t-clear ( -- ) 0 0 t-max-c t-max-r * t-blank  0 to t-x 0 to t-y ;
: t-scroll ( -- )
  t-chars t-max-c 4 * + t-chars t-max-c t-max-r 1- * 4 * cmove
  t-attrs t-max-c 4 * + t-attrs t-max-c t-max-r 1- * 4 * cmove
  0 t-max-r 1- t-max-c t-blank ;
: t-nl ( -- )
  0 to t-x  1 +to t-y
  t-y t-rows >= if
    t-scroll t-rows 1- to t-y
    0 t-rows t-max-r t-rows - t-max-c * t-blank then ;
: t-put ( cp -- )
  t-x t-cols >= if t-nl then
  t-x t-y t-set  1 +to t-x ;

( colors as in xterm: 0 to 15 the ANSI ones, 16 to 231 a cube, 232 to 255 grays )
: ansi16 ( i -- $rrggbb )
  { i }
  i 7 = if $e5e5e5 exit then   i 8 = if $7f7f7f exit then
  i 12 = if $5c5cff exit then   i 4 = if $0000ee exit then
  i 8 < if 205 else 255 then { v }
  i 1 and if v 16 lshift else 0 then
  i 2 and if v 8 lshift or then
  i 4 and if v or then ;
: cube-comp ( c -- v ) dup 0= if exit then 40 * 55 + ;
: xterm>rgb ( i -- $rrggbb )
  dup 16 < if ansi16 exit then
  dup 232 >= if 232 - 10 * 8 + dup 16 lshift over 8 lshift or or exit then
  16 - { n }
  n 36 / cube-comp 16 lshift  n 6 / 6 mod cube-comp 8 lshift or  n 6 mod cube-comp or ;

: t-fg! ( n -- )   t-sgr $1ff invert and  swap 1+ or to t-sgr ;       ( n is 0 to 255, or -1 for the default )
: t-bg! ( n -- )   t-sgr $3fe00 invert and  swap 1+ 9 lshift or to t-sgr ;
: t-flag ( mask f -- )   if t-sgr or else invert t-sgr and then to t-sgr ;
: t-sgr1 ( v -- )
  dup 0 = if drop 0 to t-sgr exit then
  dup 1 = if drop $80000 -1 t-flag exit then
  dup 4 = if drop $200000 -1 t-flag exit then
  dup 7 = if drop $40000 -1 t-flag exit then
  dup 22 = if drop $80000 0 t-flag exit then
  dup 24 = if drop $200000 0 t-flag exit then
  dup 27 = if drop $40000 0 t-flag exit then
  dup 39 = if drop -1 t-fg! exit then
  dup 49 = if drop -1 t-bg! exit then
  dup 30 >= over 37 <= and if 30 - t-fg! exit then
  dup 40 >= over 47 <= and if 40 - t-bg! exit then
  dup 90 >= over 97 <= and if 82 - t-fg! exit then
  dup 100 >= over 107 <= and if 92 - t-bg! exit then
  drop ;
: t-sgr-apply ( -- )
  0 0 { si sv }
  t-np 0= if 0 to t-sgr exit then
  begin si t-np < while
    t-prm si cells + @ to sv
    sv 38 = sv 48 = or if
      t-prm si 1+ cells + @ 5 = if
        t-prm si 2 + cells + @ 255 and  sv 38 = if t-fg! else t-bg! then
        2 +to si
      else t-prm si 1+ cells + @ 2 = if 4 +to si then then
    else sv t-sgr1 then
    1 +to si
  repeat ;

: t-csi ( c -- )
  dup [char] H = over [char] f = or if
    drop  t-p2 1- 0 max t-cols 1- min to t-x   t-p1 1- 0 max t-rows 1- min to t-y exit then
  dup [char] J = if
    drop t-p1 2 = if t-clear exit then
    t-p1 0 = if t-x t-y t-cols t-x - t-blank  0 t-y 1+ t-max-c t-max-r t-y 1+ - * t-blank then exit then
  dup [char] K = if
    drop t-p1 0 = if t-x t-y t-cols t-x - 0 max t-blank exit then
    t-p1 1 = if 0 t-y t-x 1+ t-blank exit then
    0 t-y t-cols t-blank exit then
  dup [char] A = if drop t-y t-p1 1 max - 0 max to t-y exit then
  dup [char] B = if drop t-p1 1 max t-y + t-rows 1- min to t-y exit then
  dup [char] C = if drop t-p1 1 max t-x + t-cols 1- min to t-x exit then
  dup [char] D = if drop t-x t-p1 1 max - 0 max to t-x exit then
  dup [char] G = if drop t-p1 1- 0 max t-cols 1- min to t-x exit then
  dup [char] s = if drop t-x to t-sx t-y to t-sy exit then
  dup [char] u = if drop t-sx to t-x t-sy to t-y exit then
  dup [char] m = if drop t-sgr-apply exit then
  dup [char] l = if drop t-priv t-p1 25 = and if 0 to t-curvis then exit then
  dup [char] h = if drop t-priv t-p1 25 = and if -1 to t-curvis then exit then
  drop ;
: t-csi-char ( c -- )
  dup [char] 0 >= over [char] 9 <= and if
    [char] 0 - t-acc 10 * + to t-acc exit then
  dup [char] ; = if drop t-np 8 < if t-acc t-prm t-np cells + ! 1 +to t-np then 0 to t-acc exit then
  dup [char] ? = if drop -1 to t-priv exit then
  dup 64 >= over 126 <= and if
    0 to t-esc
    t-np 8 < if t-acc t-prm t-np cells + ! 1 +to t-np then
    t-prm @ to t-p1   t-prm cell+ @ to t-p2
    t-csi exit then
  drop ;
: t-putc ( c -- )
  t-esc 2 = if t-csi-char exit then
  t-esc 3 = if 7 = if 0 to t-esc then exit then
  t-esc 1 = if
    dup [char] [ = if drop 2 to t-esc  0 to t-acc  0 to t-np  0 to t-priv  t-prm 8 cells erase exit then
    [char] ] = if 3 to t-esc else 0 to t-esc then exit then
  t-uneed 0> if   \ the rest of a UTF-8 character
    $3f and  t-ucp 6 lshift or to t-ucp  -1 +to t-uneed
    t-uneed 0= if t-ucp t-put then exit then
  dup 27 = if drop 1 to t-esc exit then
  dup 10 = if drop t-nl exit then
  dup 13 = if drop 0 to t-x exit then
  dup 8 = if drop t-x 1- 0 max to t-x exit then
  dup 9 = if drop begin 32 t-put t-x 7 and 0= until exit then
  dup 32 < if drop exit then
  dup $c0 >= if
    dup $e0 >= if
      dup $f0 >= if $07 and 3 else $0f and 2 then
    else $1f and 1 then
    to t-uneed to t-ucp exit then
  dup $80 >= if drop exit then
  t-put ;

( keys for the program: a ring of bytes )
256 constant tq-size
create tq tq-size allot
0 value tq-h   0 value tq-t
: tq-push ( c -- ) tq-t tq-h - tq-size < if tq tq-t tq-size 1- and + c! 1 +to tq-t else drop then ;
: tq-pop ( -- c ) tq tq-h tq-size 1- and + c@ 1 +to tq-h ;
: tq-any? ( -- f ) tq-h tq-t <> ;
0 value repl-active   ( the terminal runs the Forth line editor: closing it types bye )
: bye-keys ( -- ) 21 tq-push [char] b tq-push [char] y tq-push [char] e tq-push 13 tq-push ;
: tq-csi ( c -- ) 27 tq-push [char] [ tq-push tq-push ;
: tq-tilde ( n -- ) 27 tq-push [char] [ tq-push [char] 0 + tq-push [char] ~ tq-push ;

: t-form ( -- rows cols ) t-rows t-cols ;

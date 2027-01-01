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

\ What the board games in a window share: the window and where its panel goes (right of
\ the board, or under it for a phone held upright), the buttons NEW, UNDO and OPTIONS,
\ the options menu over the board, the second press before a game under way is lost,
\ and the keys that go with them.
\ Include it after gfx, before the drawing of the game. The game then says:
\    flat-width flat-height panel-x below-height bm-layout
\ and gives the words bm-say, bm-computer?, bm-players, bm-sides, bm-new, bm-undo,
\ bm-level@, bm-level!, bm-under-way?, bm-redraw and bm-open-window, the number
\ bm-levels, and for settings of its own bm-extras, bm-extra-label and bm-extra.
\ Keys: o the menu (arrows, Space or Enter, Escape), p the panel, n new, u undo,
\ f sides, t one or two players, 1.. the level.

0 value tall   ( the panel under the board )
[defined] board-tall? [if] board-tall? to tall [then]   \ set by the web page

\ The window of a PC has to fit its screen; a browser scales it down anyway.
[defined] board-tall? [if]
: bm-zoom ( -- n )   3 ;
[else]
: bm-zoom ( -- n )   tall if 2 else 3 then ;
[then]

defer bm-say ( a n x y -- )    ( the letters of the game )
defer bm-computer? ( -- f )    ( against the computer )
defer bm-players ( -- )        ( one player or two )
defer bm-sides ( -- )
defer bm-new ( -- )
defer bm-undo ( -- )
defer bm-level@ ( -- n )
defer bm-level! ( n -- )
defer bm-under-way? ( -- f )   ( a game that a new one would lose )
defer bm-redraw ( -- )
defer bm-open-window ( -- )
defer bm-extra-label ( i -- a n )
defer bm-extra ( i -- )
defer bm-own-end ( -- )        ( a setting of the game that starts a new one: code 4 )
0 value bm-extras
5 value bm-levels

( ---- The window ---- )
0 value bm-fw   0 value bm-fh   0 value bm-px   0 value bm-bw   0 value bm-th
: bm-layout ( flat-w flat-h panel-x below -- )
   to bm-th  dup to bm-px  4 - to bm-bw  to bm-fh  to bm-fw ;
: w ( -- n )   tall if bm-bw else bm-fw then ;
: h ( -- n )   tall if bm-fh bm-th + else bm-fh then ;
: panel-x ( -- x )   tall if 6 else bm-px then ;
: bm-text-y ( y -- y' )   tall if drop bm-fh 4 + then ;   \ where the panel begins
: bm-background ( rgb -- )
   color  tall if 0 bm-fh w bm-th box else bm-px 4 - 0  bm-fw bm-px - 4 +  bm-fh box then ;

$50506a constant bm-face   $3a3a4c constant bm-back   $f0d870 constant bm-mark

\ ---- a button: x y width height, and its words
: bm-button {: a n x y w h :}
   bm-face color  x y w h box   $ffffff color  a n x 4 + y 5 + bm-say ;
: bm-inside? {: px py x y w h :}   ( px py x y w h -- f )
   px x >=  px x w + < and  py y >= and  py y h + < and ;

\ ---- keys: pressed now, not at the last look
create was 256 allot   was 256 erase
: just ( k -- f )
   dup pressed? swap 255 and was + 2dup c@ 0= and >r c! r> ;
\ a window opened anew never sees the release: wait for it before
: bm-held? ( -- f )   [char] p pressed?  32 pressed? or  key-enter pressed? or  LEFT-BUTTON pressed? or ;
: bm-released ( -- )   begin events bm-held? while 10 delay repeat ;

( ---- A game under way is not lost on one press ---- )
0 value bm-asking   ( what wants a second press: 1 new game, 2 sides, 3 players, 4 the game's own, 0 none )
: bm-do ( b -- )
   0 to bm-asking
   dup 1 = if drop bm-new exit then
   dup 2 = if drop bm-sides exit then
   3 = if bm-players else bm-own-end then ;
: bm-ask ( b -- f )   \ true when it was done
   bm-under-way? 0=  over bm-asking = or if bm-do -1 exit then
   to bm-asking  bm-redraw  0 ;
: bm-take-back ( -- )   0 to bm-asking  bm-undo ;

( ---- The menu, in the middle of the window; its last line closes it ---- )
0 value bm-open   0 value bm-sel
150 constant bm-mw
: bm-items ( -- n )   bm-extras 6 + ;
: bm-rows ( -- n )   bm-items 1+ ;
: bm-row ( -- n )   h 26 - bm-rows /  17 min ;
: bm-x ( -- x )   w bm-mw - 2/ ;
: bm-y ( -- y )   h bm-rows bm-row * - 22 - 2/ ;
: bm-row-y ( i -- y )   bm-row * bm-y 18 + + ;
: bm-show ( -- )   0 to bm-asking  -1 to bm-open  0 to bm-sel  bm-redraw ;
: bm-hide ( -- )   0 to bm-asking  0 to bm-open  bm-redraw ;
: bm-turn ( -- )   bm-released  tall 0= to tall  bm-hide  bm-open-window ;
: bm-next-level ( -- )   bm-level@ bm-levels mod 1+ bm-level!  bm-redraw ;

create bm-text 24 allot   0 value bm-len
: bm-text+ ( a n -- )   bm-text bm-len + swap dup +to bm-len cmove ;
: bm-join ( a n b m -- a' n' )   0 to bm-len  2swap bm-text+ bm-text+  bm-text bm-len ;
: bm-own? ( i -- f )   4 bm-extras 4 + within ;
: bm-label ( i -- a n )
   dup bm-items >= if drop s" CLOSE" exit then
   dup bm-own? if 4 - bm-extra-label exit then
   dup 4 >= if bm-extras - then
   case
      0 of bm-asking 3 = if s" SURE?" else
           s" PLAYERS: " bm-computer? if s" ONE" else s" TWO" then bm-join then endof
      1 of bm-asking 2 = if s" SURE?" else s" CHANGE SIDES" then endof
      2 of s" LEVEL: "  bm-level@ 0 <# #s #>  bm-join endof
      3 of s" PANEL: " tall if s" BELOW" else s" BESIDE" then bm-join endof
      4 of bm-asking 1 = if s" SURE?" else s" NEW GAME" then endof
      5 of s" UNDO" endof
      s" " rot
   endcase ;
: bm-item-ask ( b -- )   bm-ask if bm-hide then ;   \ once done, the menu closes
: bm-take ( i -- )
   bm-redraw
   dup bm-items >= if drop bm-hide exit then
   dup bm-own? if 4 - bm-extra exit then   \ it may be asking twice
   dup 4 >= if bm-extras - then
   case
      0 of 3 bm-item-ask endof
      1 of 2 bm-item-ask endof
      2 of 0 to bm-asking  bm-next-level endof
      3 of bm-turn endof
      4 of 1 bm-item-ask endof
      5 of bm-hide bm-take-back endof
   endcase ;

: bm-line {: i :}
   i bm-sel = if bm-face color  bm-x 4 +  i bm-row-y  bm-mw 8 -  bm-row 2 -  box then
   i bm-sel = if bm-mark else $ffffff then color
   i bm-label  bm-x 10 +  i bm-row-y 3 +  bm-say ;
: bm-draw ( -- )   \ last, over everything
   bm-open 0= if exit then
   $101018 color  bm-x 2 -  bm-y 2 -  bm-mw 4 +  bm-rows bm-row * 24 +  box
   bm-back color  bm-x  bm-y  bm-mw  bm-rows bm-row * 20 +  box
   bm-mark color  s" OPTIONS"  bm-x 10 +  bm-y 5 +  bm-say
   bm-rows 0 do i bm-line loop ;
: bm-move ( step -- )   bm-sel + bm-rows + bm-rows mod to bm-sel  0 to bm-asking  bm-redraw ;
: bm-choose ( i -- )   \ another line than the one asking: forget the question
   dup bm-sel <> if 0 to bm-asking then  dup to bm-sel  bm-take ;
: bm-click {: x y :}   ( a press while the menu is open: outside it, it closes )
   x y bm-x bm-y bm-mw bm-rows bm-row * 20 + bm-inside? 0= if bm-hide exit then
   bm-rows 0 do
      x y bm-x i bm-row-y bm-mw bm-row bm-inside? if i bm-choose unloop exit then
   loop ;
: bm-menu-keys ( -- )   \ the menu has the keyboard and the mouse while it is open
   key-up just if -1 bm-move then
   key-down just if 1 bm-move then
   32 just  key-enter just or if bm-sel bm-take then
   key-esc just  [char] o just or if bm-hide then
   LEFT-BUTTON just if mouse-x mouse-y bm-click then ;

( ---- The buttons of the panel: NEW, UNDO, OPTIONS ---- )
19 constant bm-bh
: bm-button-w ( -- n )   tall if w 16 - 3 / else w bm-px - 3 - then ;
: bm-button-x ( i -- x )   tall if bm-button-w 2 + * 6 + else drop bm-px 1- then ;
: bm-button-y ( i -- y )   tall if drop h 26 - else bm-bh 3 + * h 72 - + then ;
: bm-button-label ( i -- a n )
   case
      0 of bm-asking 1 = if s" SURE?" else s" NEW" then endof
      1 of s" UNDO" endof
      2 of s" OPTIONS" endof
      s" " rot
   endcase ;
: bm-one-button {: i :}
   i bm-button-label  i bm-button-x  i bm-button-y  bm-button-w bm-bh bm-button ;
: bm-buttons ( -- )   3 0 do i bm-one-button loop ;
: bm-under-mouse ( -- i | -1 )
   3 0 do
      mouse-x mouse-y  i bm-button-x  i bm-button-y  bm-button-w bm-bh bm-inside?
      if i unloop exit then
   loop -1 ;
: bm-button-click ( -- f )   \ a press on a button is taken here: true
   bm-under-mouse
   dup 0< if drop 0 to bm-asking  bm-redraw  0 exit then
   dup 0= if drop 1 bm-ask drop -1 exit then
   0 to bm-asking  bm-redraw
   1 = if bm-undo else bm-show then  -1 ;

: bm-keys ( -- )
   [char] o just if bm-show then
   [char] n just if 1 bm-ask drop then
   [char] u just if bm-take-back then
   [char] f just if 2 bm-ask drop then
   [char] t just if 3 bm-ask drop then
   [char] p just if bm-turn then
   bm-levels 1+ 1 do [char] 0 i + just if i bm-level!  bm-redraw then loop ;

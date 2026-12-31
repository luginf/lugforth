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

\ The menu of the launcher (main.fs) in an SDL2 window: the groups at the left, their
\ programs at the right. Mouse and wheel, or arrows, Enter, Esc. E turns the list into
\ an editor: a click or space turns a program off and on, "remove" or Del takes it out.
\ main.fs loads this file under catch: without SDL2 or a window, the menu of the
\ terminal is used.

gfx
also launcher definitions

include graphics/small_font.fs
' box is small-box

940 constant mw   600 constant mh
24 constant row-h   72 constant list-y   19 constant rows   388 constant left-w
0 value cur-g   0 value cur-e   0 value top-e   \ group, program in it, first one shown
0 value editing   0 value asking   0 value leaving   \ asking: the program to remove, plus 1
create note 80 allot   variable note-len
: note! ( a n -- )   80 min dup note-len ! note swap cmove ;
: no-note ( -- )   0 note-len ! ;

: in-group ( -- n )   cur-g group-end cur-g group-first - ;
: cur-i ( -- i )   cur-g group-first cur-e + ;
: clamp ( -- )
   cur-g #groups @ 1- min 0 max to cur-g
   cur-e in-group 1- min 0 max to cur-e
   cur-e top-e < if cur-e to top-e then
   cur-e top-e rows + >= if cur-e rows - 1+ to top-e then
   top-e in-group rows - 0 max min to top-e ;

: say ( x y a n rgb -- )   color 2 small-type ;

( ---- The logo, the name and the sign, as in the menu bar of lugforth --gui ---- )
: hex-row ( "hex" -- )   \ the next word, in hex, two digits a byte
   parse-name  base @ >r hex
   0 ?do  dup i + 2 0 0 2swap >number 2drop drop c,  2 +loop drop  r> base ! ;
create logo-bits
( logo: tools/make_logos.fs writes these rows from docs/images/lugforth_logo.png, 56 by 40 )
hex-row 00000000000000
hex-row 00000000012000
hex-row 00F4BFFFFC9000
hex-row 00000000004800
hex-row 00F4BFFFFC9000
hex-row 00010000012000
hex-row 00000000000000
hex-row 00000000000000
hex-row 00000000000000
hex-row 00FE0000000000
hex-row 007C0000000000
hex-row 00380000000000
hex-row 0038000007E000
hex-row 003807CF8CF800
hex-row 00380387187000
hex-row 00380187187000
hex-row 00380187187000
hex-row 003809870CE000
hex-row 003819870FC000
hex-row 007C718F180000
hex-row 00FFF0FB9FE000
hex-row 00000000183000
hex-row 00000000301000
hex-row 00000000383000
hex-row 00000000387000
hex-row 7FF000001FC000
hex-row 3C380000000000
hex-row 1C180000043C00
hex-row 1C0000000C1C00
hex-row 1C40F07B3F9C00
hex-row 1CC39C3F9C1DC0
hex-row 1FC70E389C1EE0
hex-row 1C4E07381C1C70
hex-row 1C0E07381C1C70
hex-row 1C0E07381C1C70
hex-row 1C070E381CDC70
hex-row 3C039C381F9CF0
hex-row 7E00F07E0F3EF8
hex-row 00000000000000
hex-row 00000000000000
( end of the logo )
: logo-bit? ( x y -- f )   7 * over 3 rshift + logo-bits + c@  swap 7 and 7 swap - rshift 1 and ;
: draw-logo ( x y -- )   \ 56 by 40, a square of 1 for each black pixel
   $ffffff color
   40 0 do  56 0 do
      i j logo-bit? if over i + over j + 1 1 box then
   loop loop 2drop ;
: button ( x a n -- )   2>r  dup $2d4a6a color 14 108 36 box  12 + 25 2r> $ffffff say ;
: draw-head ( -- )
   $1b2b3c color 0 0 mw 62 box
   18 11 draw-logo
   92 25 editing if s" EDIT THE LIST" else s" EXAMPLES" then $ffd060 say
   700 editing if s"  DONE" else s"  EDIT" then button   820 s"  QUIT" button ;
: draw-groups ( -- )
   #groups @ rows min 0 ?do
      i row-h * list-y +
      i cur-g = if $35608c color 8 over 4 - left-w 16 - row-h box then
      20 swap 3 +  i group 2@  i cur-g = if $ffffff else $a8bccf then say
   loop ;
: draw-entry ( i y -- )
   over cur-i = if $35608c color left-w over 4 - mw left-w - 8 - row-h box then
   3 + { i y }
   editing if
      left-w 8 + y i off? if s" OFF" else s" ON" then $ffd060 say
      left-w 60 + y i 2 field@ 32 min i off? if $6f7f8f else $ffffff then say
      mw 100 - y s" REMOVE" $ff8070 say
   else
      left-w 8 + y i 2 field@ i cur-i = if $ffffff else $d0dbe6 then say
   then ;
: draw-list ( -- )
   rows 0 do
      top-e i + in-group < if
         cur-g group-first top-e + i +  i row-h * list-y +  draw-entry
      then
   loop
   top-e if mw 24 - list-y 20 - s" +" $ffd060 say then
   top-e rows + in-group < if mw 24 - list-y rows row-h * + s" +" $ffd060 say then ;
: draw-foot ( -- )
   $1b2b3c color 0 538 mw 62 box
   asking if
      20 548 s" REMOVE " $ff8070 say
      104 548 asking 1- 2 field@ 40 min $ffffff say
      20 574 packed? if s" ITS FILES LEAVE THE .LUG, FOR GOOD." else s" THE LINE ONLY, THE FILES STAY." then $a8bccf say
      700 s"   YES" button  820 s"   NO" button
      exit
   then
   20 548 note note-len @ $ff8070 say
   20 574 editing if s" CLICK OR SPACE: ON/OFF  DEL: REMOVE  E: DONE"
                  else s" ARROWS, ENTER, MOUSE   E: EDIT   ESC: QUIT" then $7f94a8 say ;
: draw ( -- )
   clamp  $101820 color cls
   draw-head draw-groups draw-list draw-foot  flip ;

\ ---- the list changed
: edit-mode ( f -- )
   to editing  editing to with-off  read-catalogue  no-note  0 to asking ;
: cannot ( -- )   s" THE CATALOGUE CANNOT BE WRITTEN" note! ;
: toggle-cur ( -- )
   in-group 0= if exit then
   no-note  cur-i ['] toggle-entry catch if drop cannot then ;
: ask-remove ( -- )   in-group if cur-i 1+ to asking then ;
: answer-remove ( f -- )
   asking 1- swap  0 to asking
   0= if drop exit then
   ['] remove-entry catch if drop cannot exit then
   packed? 0= if s" LINE REMOVED" note! exit then
   files-kept if s" LINE REMOVED, FILE KEPT (USED ELSEWHERE)" else s" REMOVED, WITH ITS FILES" then note! ;

\ ---- starting a program: the window closes, and comes back after it
[defined] lib-system [if]
: run-line ( a n -- status )   s>zt lib-system $ffffffff and ;
[else] [defined] c-system [if]
: run-line ( a n -- status )   s>zt c-system $ffffffff and ;
[else]
: run-line ( a n -- status )   system 0 ;
[then] [then]
[defined] gui-tty? [if]
: a-terminal? ( -- f )   on-windows if -1 else gui-tty? then ;
[else]
: a-terminal? ( -- f )   -1 ;
[then]

: open-window ( -- )   mw mh screen ;
: drain ( -- )   200 delay  begin ev SDL_PollEvent sign-extend 0= until ;
: in-terminal? ( i -- f )   dup term? swap one-file? 0= and ;
: launch ( -- )
   in-group 0= if exit then
   cur-i  dup in-terminal? a-terminal? 0= and if drop s" START THIS ONE FROM A TERMINAL" note! exit then
   close-screen
   dup in-terminal? if cr dup 2 field@ type ."  (bye comes back to the menu)" cr then
   command run-line
   open-window drain
   if s" IT STOPPED WITH AN ERROR (SEE THE TERMINAL)" note! else no-note then ;

\ ---- keys and mouse
: group-step ( n -- )   #groups @ 0= if drop exit then  cur-g + #groups @ tuck + swap mod to cur-g  0 to cur-e  0 to top-e ;
: move ( n -- )   cur-e + to cur-e ;
: on-key { k again }
   asking if again 0= if k [char] y = answer-remove then exit then
   k $40000052 = if -1 move exit then
   k $40000051 = if 1 move exit then
   k $4000004B = if rows negate move exit then
   k $4000004E = if rows move exit then
   k $40000050 = if -1 group-step exit then
   k $4000004F = k 9 = or if 1 group-step exit then
   again if exit then
   k 13 = k $40000058 = or if editing if toggle-cur else launch then exit then
   k 32 = if editing if toggle-cur then exit then
   k 127 = if editing if ask-remove then exit then
   k [char] e = if editing 0= edit-mode exit then
   k 27 = if editing if 0 edit-mode else -1 to leaving then exit then
   k [char] q = if -1 to leaving then ;
: on-click { x y }
   asking if
      y 14 >= y 50 < and if
         x 700 >= x 808 < and if -1 answer-remove exit then
         x 820 >= x 928 < and if 0 answer-remove then
      then exit
   then
   y 14 >= y 50 < and if
      x 700 >= x 808 < and if editing 0= edit-mode exit then
      x 820 >= x 928 < and if -1 to leaving then exit
   then
   y list-y 4 - < if exit then
   y list-y 4 - - row-h / { r }
   r rows >= if exit then
   x left-w < if r #groups @ < if r to cur-g 0 to cur-e 0 to top-e then exit then
   top-e r + in-group >= if exit then
   top-e r + to cur-e
   editing 0= if launch exit then
   x mw 108 - >= if ask-remove else toggle-cur then ;
: on-event ( -- )
   ev-type
   dup SDL_QUIT = if drop -1 to leaving exit then
   dup SDL_KEYDOWN = if drop ev 20 + ul@  ev 13 + c@  on-key exit then
   dup SDL_MOUSEBUTTONDOWN = if drop ev 16 + c@ 1 = if ev 20 + sl@ ev 24 + sl@ on-click then exit then
   SDL_MOUSEWHEEL = if ev 20 + sl@ negate move then ;
: gfx-run ( -- )   \ drawn again after each event, and twice a second (a window resized)
   begin leaving 0= while
      draw
      ev 500 SDL_WaitEventTimeout sign-extend if
         on-event
         begin leaving 0= if ev SDL_PollEvent sign-extend else 0 then while on-event repeat
      then
   repeat ;

: unseen? ( -- f )   \ SDL falls back on a driver that shows nothing when the display does not answer
   SDL_GetCurrentVideoDriver dup 0= if drop -1 exit then  z>s
   2dup s" offscreen" compare 0= if 2drop -1 exit then
   2dup s" dummy" compare 0= if 2drop -1 exit then
   2dup s" evdev" compare 0= if 2drop -1 exit then
   s" KMSDRM" compare 0= ;

open-window
unseen? [if] close-screen  -1 throw [then]
-1 to gfx-menu
' gfx-run catch close-screen throw
bye

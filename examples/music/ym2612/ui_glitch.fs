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

\ A random drone with glitches, played by the YM2612 emulator, in a native window: sliders for the
\ parameters and buttons to make a new drone, to glitch at once, to roll the dice on all the
\ parameters, and to save ten seconds as a WAV file.
\   lugforth examples/music/ym2612/ui_glitch.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md) and the sound of the SDL2 build (the
\ samples are queued to the sound card every 20 ms). The engine is glitch.fs.

include glitch.fs
ui
also gfx
also forth definitions previous   \ the words of ui are in forth, those of gfx are only searched

\ ---- The dials: drawn on the canvas, turned by dragging up or down; the same code as examples/utils/ui_dials.fs, copied here ----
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

0 constant d-density   1 constant d-chaos   2 constant d-pitch   3 constant d-bright
4 constant d-drift     5 constant d-mix     6 constant d-dvol    7 constant d-gvol    8 constant d-master

0 value w-status   0 value w-notes   0 value running

: n-drones ( -- n )   d-mix dial@ 5 * 50 + 100 / ;            \ drones: 0 to 5, the glitches have the rest
create mixbuf 8 allot
: mix$ ( -- a u )
   [char] D mixbuf c!  n-drones [char] 0 + mixbuf 1+ c!  bl mixbuf 2 + c!
   [char] G mixbuf 3 + c!  5 n-drones - [char] 0 + mixbuf 4 + c!  mixbuf 5 ;
: value$ ( i -- a u )
   dup d-pitch = if drop gl-root gl-note-name exit then
   dup d-mix = if drop mix$ exit then
   dial@ 0 max 0 <# #s #> ;
: name$ ( i -- a u )
   dup d-density = if drop s" DENSITY" exit then
   dup d-chaos = if drop s" CHAOS" exit then
   dup d-pitch = if drop s" DRONE PITCH" exit then
   dup d-bright = if drop s" BRIGHTNESS" exit then
   dup d-drift = if drop s" DRIFT" exit then
   dup d-mix = if drop s" DRONES / GLITCH" exit then
   dup d-dvol = if drop s" DRONE VOLUME" exit then
   dup d-gvol = if drop s" GLITCH VOLUME" exit then
   drop s" MASTER" ;

( ---- The dials into the engine ---- )
create msg 128 allot   variable msg#
: notes-text ( -- )   \ the notes of the drones, and what the glitches are
   s" Drones: " msg swap cmove  8 msg# !
   gl-drone-notes-text  dup >r  msg msg# @ + swap cmove  r> msg# +!
   gl-drone-notes-text nip 0= if s" none" msg msg# @ + swap cmove 4 msg# +! then
   s"    Glitch voices: " msg msg# @ + swap dup >r cmove  r> msg# +!
   [char] 0 5 n-drones - + msg msg# @ + c!  1 msg# +!
   msg msg# @ w-notes ui-text! ;
: apply-dials ( -- )
   d-density dial@ gl-density !   d-chaos dial@ gl-chaos !
   gl-root  d-pitch dial@ gl-pitch !  gl-root swap - gl-retune          \ the drones follow the pitch dial
   d-bright dial@ gl-bright !     d-drift dial@ gl-drift !   d-master dial@ gl-volume !
   d-dvol dial@ gl-dvol !         d-gvol dial@ gl-gvol !     gl-volumes
   n-drones  gl-drones @ <>  if  n-drones gl-drones !  5 n-drones - gl-glitchers !  gl-new  then
   notes-text ;
: set-dials ( -- )   \ the engine into the dials
   gl-density @ d-density dial!   gl-chaos @ d-chaos dial!   gl-pitch @ d-pitch dial!
   gl-bright @ d-bright dial!     gl-drift @ d-drift dial!   gl-volume @ d-master dial!
   gl-dvol @ d-dvol dial!         gl-gvol @ d-gvol dial!     gl-drones @ 20 * d-mix dial! ;
: status ( a n -- )   w-status ui-text! ;

: dial-changed ( i -- )   drop apply-dials ;

( ---- The sound: every 20 ms the queue is topped up ---- )
create feed-buf 2048 allot
defer next-feed
: feed ( -- )
   running if
      3 0 do
         audio-queued 4410 < if  feed-buf 1024 gl-render  feed-buf 1024 audio-queue  then
      loop
   then ;
: tick ( -- )   feed  20 ['] next-feed ui-after ;
' tick is next-feed

: start ( -- )   audio-open  -1 to running  s" playing" status ;
: stop ( -- )   0 to running  silence  s" stopped" status ;
: toggle ( -- )   running if stop else start then ;
: new-drone ( -- )   apply-dials gl-new notes-text ;
: glitch-now ( -- )   apply-dials  gl-chaos @ 15 / 1+ 0 do gl-glitch loop ;
: dice ( -- )   \ the first six dials at random, a new drone
   6 0 do 101 gl-rnd i dial! loop
   n-drones 20 * d-mix dial!
   apply-dials gl-new notes-text dials-draw ;
create wav-name 512 allot   0 value wav-name#
: save-wav ( -- )
   ui-file-save dup 0= if 2drop exit then
   511 min dup to wav-name#  wav-name swap cmove
   running >r  0 to running  silence
   s" rendering 10 s..." status
   10 wav-name wav-name# gl-wav
   s" saved" status
   r> to running ;

( ---- The window ---- )
: build ( -- )
   s" YM2612 drone and glitches" ui-window
   s" File" ui-menu[
      s" Save 10 s as WAV" ['] save-wav ui-item
      s" Quit" ['] ui-quit ui-item
   ]ui-menu
   ui-row[
      s" Start / Stop" ['] toggle ui-button
      s" New drone" ['] new-drone ui-button
      s" Glitch!" ['] glitch-now ui-button
      s" Dice" ['] dice ui-button
   ]ui-row
   9 3 ['] name$ ['] value$ ['] dial-changed dials-init   5 d-mix dial-steps!
   dials-canvas
   s" Drones: " ui-label  ui-last to w-notes
   s" stopped" ui-label  ui-last to w-status
   set-dials dials-draw ;

build
gl-new
notes-text
20 ' next-feed ui-after
ui-run
bye

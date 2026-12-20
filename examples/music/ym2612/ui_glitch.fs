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

( ---- The dials: drawn on the canvas, turned by dragging up or down ---- )
130 constant cell   32 constant dial-r   9 constant dials
create dial-v   dials cells allot            \ each 0 to 100
: dial@ ( i -- v )   cells dial-v + @ ;
: dial! ( v i -- )   cells dial-v + ! ;
0 constant d-density   1 constant d-chaos   2 constant d-pitch   3 constant d-bright
4 constant d-drift     5 constant d-mix     6 constant d-dvol    7 constant d-gvol    8 constant d-master

0 value w-status   0 value w-notes   0 value running
-1 value drag-i   0 value drag-y   0 value drag-v
variable cx   variable cy   variable deg   variable sc   variable ty

: sin1000 ( deg -- n )   \ 1000 times the sine (Bhaskara's approximation, 0.2 percent)
   360 mod dup 0< if 360 + then
   dup 180 >= if 180 - true else false then >r
   dup 180 swap - *
   dup 4000 * swap 40500 swap - /
   r> if negate then ;
: dial-deg ( v -- deg )   270 100 */ 225 swap - ;          \ 225 degrees at 0, -45 at 100

: n-drones ( -- n )   d-mix dial@ 5 * 50 + 100 / ;            \ drones: 0 to 5, the glitches have the rest
: num$ ( n -- a u )   0 max 0 <# #s #> ;
create mixbuf 8 allot
: mix$ ( -- a u )
   [char] D mixbuf c!  n-drones [char] 0 + mixbuf 1+ c!  bl mixbuf 2 + c!
   [char] G mixbuf 3 + c!  5 n-drones - [char] 0 + mixbuf 4 + c!  mixbuf 5 ;
: value$ ( i -- a u )
   dup d-pitch = if drop gl-root gl-note-name exit then
   dup d-mix = if drop mix$ exit then
   dial@ num$ ;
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

: dial-center ( i -- x y )   3 /mod  cell * 56 +  swap cell * cell 2/ +  swap ;
: centered ( a u scale y -- )   \ text centred on the column of the dial, in the ink
   ty !  dup ui-print-scale  sc !
   dup 4 * sc @ *  cx @ swap -  ty @ ui-print ;
: draw-dial ( i -- )
   dup dial-center cy ! cx !
   $a8a8a8 ui-ink  3 ui-pen  cx @ cy @ dial-r ui-circle
   dup dial@ dial-deg deg !
   $2060d0 ui-ink  4 ui-pen
   cx @ deg @ 90 + sin1000 dial-r 2 / 1000 */ +      cy @ deg @ sin1000 dial-r 2 / 1000 */ -
   cx @ deg @ 90 + sin1000 dial-r 1000 */ +          cy @ deg @ sin1000 dial-r 1000 */ -
   ui-line
   $202020 ui-ink
   dup name$ 1 cy @ dial-r - 14 - centered
   value$ 2 cy @ dial-r + 8 + centered ;
: draw-all ( -- )   ui-erase  dials 0 do i draw-dial loop ;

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

: mouse-dial ( -- )   \ the mouse on the canvas: a drag up or down turns the dial under it
   ui-mouse-kind ui-down = if
      ui-mouse  cell / swap cell / swap  3 * +                 ( the dial under it )
      dup dials < if
         to drag-i  ui-mouse nip to drag-y  drag-i dial@ to drag-v
      else drop -1 to drag-i then
      exit
   then
   ui-mouse-kind ui-drag = drag-i -1 > and if
      drag-v  drag-y ui-mouse nip -  +  0 max 100 min
      drag-i d-mix = if  5 * 50 + 100 / 20 *  then
      drag-i dial!  apply-dials draw-all
      exit
   then
   ui-mouse-kind ui-up = if -1 to drag-i then ;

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
   apply-dials gl-new notes-text draw-all ;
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
   390 390 ['] mouse-dial ui-canvas
   s" Drones: " ui-label  ui-last to w-notes
   s" stopped" ui-label  ui-last to w-status
   set-dials draw-all ;

build
gl-new
notes-text
20 ' next-feed ui-after
ui-run
bye

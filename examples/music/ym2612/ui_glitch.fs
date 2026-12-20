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

( ---- The widgets ---- )
0 value s-density   0 value s-chaos   0 value s-pitch   0 value s-bright
0 value s-drift     0 value s-drones  0 value s-glitchers  0 value s-volume
0 value s-dvol      0 value s-gvol    0 value w-status
0 value running   0 value building

: voices@ ( slider -- n )   ui-value@ 5 * 100 / ;           \ 0 to 5
: voices! ( n slider -- )   >r 100 * 5 / 1+ 100 min r> ui-value! ;
: read-params ( -- )   \ the sliders into the engine
   building if exit then
   s-density ui-value@ gl-density !   s-chaos ui-value@ gl-chaos !
   s-pitch ui-value@ gl-pitch !       s-bright ui-value@ gl-bright !
   s-drift ui-value@ gl-drift !       s-volume ui-value@ gl-volume !
   s-dvol ui-value@ gl-dvol !         s-gvol ui-value@ gl-gvol !
   gl-volumes
   s-drones voices@ s-glitchers voices@     \ the numbers of voices: a new drone if they changed
   over gl-drones @ <>  over gl-glitchers @ <> or
   >r gl-glitchers ! gl-drones !  r> if gl-new then ;
: set-sliders ( -- )   \ the engine into the sliders
   gl-density @ s-density ui-value!   gl-chaos @ s-chaos ui-value!
   gl-pitch @ s-pitch ui-value!       gl-bright @ s-bright ui-value!
   gl-drift @ s-drift ui-value!       gl-volume @ s-volume ui-value!
   gl-dvol @ s-dvol ui-value!         gl-gvol @ s-gvol ui-value!
   gl-drones @ s-drones voices!       gl-glitchers @ s-glitchers voices! ;
: status ( a n -- )   w-status ui-text! ;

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
: new-drone ( -- )   read-params gl-new ;
: glitch-now ( -- )   read-params  gl-chaos @ 15 / 1+ 0 do gl-glitch loop ;
: dice ( -- )   \ every parameter at random, a new drone
   101 gl-rnd s-density ui-value!   101 gl-rnd s-chaos ui-value!   101 gl-rnd s-pitch ui-value!
   101 gl-rnd s-bright ui-value!    101 gl-rnd s-drift ui-value!
   6 gl-rnd s-drones voices!   6 gl-rnd s-glitchers voices!
   new-drone ;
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
: slider ( a n -- w )   \ a label and a slider of 0 to 100
   ui-label  ui-slider  ['] read-params ui-onchange  ui-last ;
: build ( -- )
   -1 to building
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
   s" Density: how often a glitch happens" slider to s-density
   s" Chaos: how far a glitch goes" slider to s-chaos
   s" Pitch: the root note of the drone" slider to s-pitch
   s" Brightness: depth of the modulation" slider to s-bright
   s" Drift: the drone wanders" slider to s-drift
   s" Drone voices: 0 to 5" slider to s-drones
   s" Drone volume" slider to s-dvol
   s" Glitch voices: 0 to 5 (5 in all with the drone)" slider to s-glitchers
   s" Glitch volume" slider to s-gvol
   s" Master volume" slider to s-volume
   s" stopped" ui-label  ui-last to w-status
   set-sliders
   0 to building ;

build
gl-new
20 ' next-feed ui-after
ui-run
bye

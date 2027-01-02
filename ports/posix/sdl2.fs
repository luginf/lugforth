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

( Lazy load bindings for SDL2: window, drawing, input, timing, beeps )
\
\ Usage:
\   gfx                      \ load; gfx becomes the vocabulary on top and the
\                            \ one your own words are defined in (sdl2 is
\                            \ the same word, its first name)
\   320 240 screen           \ open a window
\   red color  10 10 50 50 box  flip
\
\ The vocabulary holds the raw C names (SDL_Init, SDL_RenderFillRect, ...)
\ and short words on top of them (screen, color, box, line, flip, ...).
\ Only libSDL2 is needed here. See sdl2_image.fs, sdl2_ttf.fs, sdl2_mixer.fs.
\ NOTE: the block below is a string, so it must not contain a vertical bar.

: sdl2 r|

forth also posix also structures
vocabulary gfx
( With layers, the name gfx goes to apps: forth stays the standard. )
[defined] apps [if]   also forth  also apps definitions previous  transfer gfx  previous   [then]
also gfx definitions

sdl2-lib shared-library sdl

( Raw bindings, same names and argument order as the C API )
z" SDL_Init" 1 sdl SDL_Init ( n -- n )
z" SDL_InitSubSystem" 1 sdl SDL_InitSubSystem ( n -- n )
z" SDL_Quit" 0 sdl sdl-shutdown ( -- void )   \ not SDL_Quit: same name as the SDL_QUIT event, case is ignored
z" SDL_GetError" 0 sdl SDL_GetError ( -- z )
z" SDL_SetHint" 2 sdl SDL_SetHint ( z z -- n )
z" SDL_GetTicks" 0 sdl SDL_GetTicks ( -- n )
z" SDL_Delay" 1 sdl SDL_Delay ( n -- void )
z" SDL_PumpEvents" 0 sdl SDL_PumpEvents ( -- void )
z" SDL_RestoreWindow" 1 sdl SDL_RestoreWindow ( w -- void )
z" SDL_CreateWindow" 6 sdl SDL_CreateWindow ( z x y w h flags -- a )
z" SDL_DestroyWindow" 1 sdl SDL_DestroyWindow ( a -- void )
z" SDL_SetWindowTitle" 2 sdl SDL_SetWindowTitle ( a z -- void )
z" SDL_SetWindowFullscreen" 2 sdl SDL_SetWindowFullscreen ( a n -- n )
z" SDL_ShowCursor" 1 sdl SDL_ShowCursor ( n -- n )
z" SDL_StartTextInput" 0 sdl SDL_StartTextInput ( -- void )
z" SDL_GetCurrentVideoDriver" 0 sdl SDL_GetCurrentVideoDriver ( -- z )
z" SDL_CreateRenderer" 3 sdl SDL_CreateRenderer ( a n n -- a )
z" SDL_DestroyRenderer" 1 sdl SDL_DestroyRenderer ( a -- void )
z" SDL_RenderSetLogicalSize" 3 sdl SDL_RenderSetLogicalSize ( a n n -- n )
z" SDL_SetRenderDrawColor" 5 sdl SDL_SetRenderDrawColor ( a r g b a -- n )
z" SDL_SetRenderDrawBlendMode" 2 sdl SDL_SetRenderDrawBlendMode ( a n -- n )
z" SDL_ComposeCustomBlendMode" 6 sdl SDL_ComposeCustomBlendMode ( 6 factors and operations -- mode )
z" SDL_RenderClear" 1 sdl SDL_RenderClear ( a -- n )
z" SDL_RenderPresent" 1 sdl SDL_RenderPresent ( a -- void )
z" SDL_RenderDrawPoint" 3 sdl SDL_RenderDrawPoint ( a x y -- n )
z" SDL_RenderDrawLine" 5 sdl SDL_RenderDrawLine ( a x y x y -- n )
z" SDL_RenderDrawRect" 2 sdl SDL_RenderDrawRect ( a a -- n )
z" SDL_RenderFillRect" 2 sdl SDL_RenderFillRect ( a a -- n )
z" SDL_RenderCopy" 4 sdl SDL_RenderCopy ( a a a a -- n )
z" SDL_RWFromFile" 2 sdl SDL_RWFromFile ( z z -- a )
z" SDL_RenderReadPixels" 5 sdl SDL_RenderReadPixels ( a a n a n -- n )
z" SDL_CreateTexture" 5 sdl SDL_CreateTexture ( a n n n n -- a )
z" SDL_CreateTextureFromSurface" 2 sdl SDL_CreateTextureFromSurface ( a a -- a )
z" SDL_UpdateTexture" 4 sdl SDL_UpdateTexture ( a a a n -- n )
z" SDL_QueryTexture" 5 sdl SDL_QueryTexture ( a a a a a -- n )
z" SDL_SetTextureColorMod" 4 sdl SDL_SetTextureColorMod ( a r g b -- n )
z" SDL_SetTextureAlphaMod" 2 sdl SDL_SetTextureAlphaMod ( a n -- n )
z" SDL_SetTextureBlendMode" 2 sdl SDL_SetTextureBlendMode ( a n -- n )
z" SDL_DestroyTexture" 1 sdl SDL_DestroyTexture ( a -- void )
z" SDL_FreeSurface" 1 sdl SDL_FreeSurface ( a -- void )
z" SDL_PollEvent" 1 sdl SDL_PollEvent ( a -- n )
z" SDL_WaitEvent" 1 sdl SDL_WaitEvent ( a -- n )
z" SDL_WaitEventTimeout" 2 sdl SDL_WaitEventTimeout ( a ms -- n )
z" SDL_PushEvent" 1 sdl SDL_PushEvent ( a -- n )
z" SDL_GetMouseState" 2 sdl SDL_GetMouseState ( a a -- n )
z" SDL_GetKeyboardState" 1 sdl SDL_GetKeyboardState ( a -- a )
z" SDL_OpenAudioDevice" 5 sdl SDL_OpenAudioDevice ( z n a a n -- n )
z" SDL_CloseAudioDevice" 1 sdl SDL_CloseAudioDevice ( n -- void )
z" SDL_PauseAudioDevice" 2 sdl SDL_PauseAudioDevice ( n n -- void )
z" SDL_QueueAudio" 3 sdl SDL_QueueAudio ( n a n -- n )
z" SDL_GetQueuedAudioSize" 1 sdl SDL_GetQueuedAudioSize ( n -- n )
z" SDL_ClearQueuedAudio" 1 sdl SDL_ClearQueuedAudio ( n -- void )
z" SDL_NumJoysticks" 0 sdl SDL_NumJoysticks ( -- n )
z" SDL_IsGameController" 1 sdl SDL_IsGameController ( n -- n )
z" SDL_GameControllerOpen" 1 sdl SDL_GameControllerOpen ( n -- a )
z" SDL_GameControllerClose" 1 sdl SDL_GameControllerClose ( a -- void )
z" SDL_GameControllerGetButton" 2 sdl SDL_GameControllerGetButton ( a n -- n )
z" SDL_GameControllerGetAxis" 2 sdl SDL_GameControllerGetAxis ( a n -- n )

( Constants )
$00000010 constant SDL_INIT_AUDIO
$00000020 constant SDL_INIT_VIDEO
$00004000 constant SDL_INIT_EVENTS
$00002000 constant SDL_INIT_GAMECONTROLLER
$00000004 constant SDL_WINDOW_SHOWN
$00000020 constant SDL_WINDOW_RESIZABLE
$00000008 constant SDL_WINDOW_HIDDEN
$00001001 constant SDL_WINDOW_FULLSCREEN_DESKTOP
$2FFF0000 constant SDL_WINDOWPOS_CENTERED
$00000001 constant SDL_RENDERER_SOFTWARE
$00000002 constant SDL_RENDERER_ACCELERATED
$00000004 constant SDL_RENDERER_PRESENTVSYNC
0 constant SDL_BLENDMODE_NONE
1 constant SDL_BLENDMODE_BLEND
2 constant SDL_BLENDMODE_ADD
$16362004 constant SDL_PIXELFORMAT_ARGB8888
$0100 constant SDL_QUIT
$0300 constant SDL_KEYDOWN
$0301 constant SDL_KEYUP
$0400 constant SDL_MOUSEMOTION
$0401 constant SDL_MOUSEBUTTONDOWN
$0402 constant SDL_MOUSEBUTTONUP
$0403 constant SDL_MOUSEWHEEL
$8010 constant AUDIO_S16SYS

( Field offsets inside an SDL_Event, a 56 byte union )
create ev 64 allot
: ev-type ( -- n ) ev ul@ ;

( Small helpers )
: sdl-error ( -- a n ) SDL_GetError z>s ;
: ?sdl ( n -- ) sign-extend 0< if sdl-error type cr -1 throw then ;
: 8bit ( n -- n ) $ff and ;

( ---- Window and renderer ---- )
0 value window-handle
0 value renderer
0 value width
0 value height
1 value zoom
z" getenv" 1 sysfunc zoom-getenv ( z -- z )
100 value window-zoom   ( the zoom of all the windows, in percent: LUGFORTH_ZOOM or --zoom, on top of `zoom` )
: zoom-env ( -- )   \ LUGFORTH_ZOOM, a number from 50 to 400
  z" LUGFORTH_ZOOM" zoom-getenv ?dup 0= if exit then
  z>s 0 { a n v }
  n 0 ?do a i + c@ dup 48 58 within if 48 - v 10 * + to v else drop leave then loop
  v 50 401 within if v to window-zoom then ;
zoom-env
: win-w ( -- px ) width zoom * window-zoom * 100 / ;
: win-h ( -- px ) height zoom * window-zoom * 100 / ;
0 value quitting
0 value last-flip   ( the ticks at the last flip; screen sets it again, SDL_Quit and SDL_Init start the ticks from 0 )
0 value audio-dev
1 value audio-channels   ( 1, or 2 after audio-stereo )
0 value close-hook   ( optional xt run by close-screen, used by the mixer )

\ A host shows the screen in a window of its own, such as the desktop of ui_desktop.fs:
\ SDL then draws in a hidden window, host-flip copies each frame, host-events gives the keys.
0 value host-open     ( xt: w h -- , or 0; the size with the zoom )
0 value host-flip     ( xt: -- , the frame is drawn, before it is presented )
0 value host-events   ( xt: -- , the keys and the mouse of the host to keys, typed... )
0 value host-close    ( xt: -- )
: screen-open? ( -- f ) renderer 0<> ;

: close-screen ( -- )
  renderer if renderer SDL_DestroyRenderer drop 0 to renderer then
  window-handle if window-handle SDL_DestroyWindow drop 0 to window-handle then
  host-close if host-close execute then
  close-hook if close-hook execute then
  audio-dev if audio-dev SDL_CloseAudioDevice drop 0 to audio-dev then   1 to audio-channels
  sdl-shutdown drop
;

: make-renderer ( -- a )   ( hosted: no vsync, the hidden window is never presented )
  window-handle -1 SDL_RENDERER_ACCELERATED host-open 0= if SDL_RENDERER_PRESENTVSYNC or then
    SDL_CreateRenderer dup if exit then drop
  window-handle -1 SDL_RENDERER_SOFTWARE SDL_CreateRenderer
;

-1 value cursor-shown   \ what `cursor` asked for
0 value soft-cursor     \ -1 when the video driver shows no mouse cursor (KMSDRM, seen on a tty): flip draws an arrow
: kmsdrm? ( -- f )   \ SDL names it "KMSDRM", upper case
  SDL_GetCurrentVideoDriver dup if dup c@ $df and [char] K = swap 1+ c@ $df and [char] M = and then ;

: screen ( w h -- )
  screen-open? if close-screen then
  to height to width
  SDL_INIT_VIDEO SDL_INIT_EVENTS or SDL_Init ?sdl
  z" Lugforth" SDL_WINDOWPOS_CENTERED SDL_WINDOWPOS_CENTERED
  win-w win-h  host-open if SDL_WINDOW_HIDDEN else SDL_WINDOW_SHOWN SDL_WINDOW_RESIZABLE or then
    SDL_CreateWindow dup 0= if sdl-error type cr -1 throw then
  to window-handle
  make-renderer dup 0= if sdl-error type cr -1 throw then to renderer
  renderer width height SDL_RenderSetLogicalSize drop
  renderer SDL_BLENDMODE_BLEND SDL_SetRenderDrawBlendMode drop
  kmsdrm? to soft-cursor
  SDL_GetTicks $ffffffff and to last-flip
  SDL_StartTextInput drop
  0 to quitting
  host-open if win-w win-h host-open execute then
;

: title ( a n -- ) s>z window-handle swap SDL_SetWindowTitle drop ;
: fullscreen ( f -- )
  window-handle swap if SDL_WINDOW_FULLSCREEN_DESKTOP else 0 then
  SDL_SetWindowFullscreen drop
;
: cursor ( f -- ) dup to cursor-shown SDL_ShowCursor drop ;

( ---- Colors and drawing ---- )
0 value pen-r   0 value pen-g   0 value pen-b   255 value pen-a
0 value pen   ( packed for SDL_Color: r + g<<8 + b<<16 + a<<24 )

: rgba ( r g b a -- )
  8bit to pen-a   8bit to pen-b   8bit to pen-g   8bit to pen-r
  pen-r pen-g 8 lshift or pen-b 16 lshift or pen-a 24 lshift or to pen
  renderer pen-r pen-g pen-b pen-a SDL_SetRenderDrawColor drop
;
: rgb ( r g b -- ) 255 rgba ;
: color ( $rrggbb -- )
  dup 16 rshift 8bit   over 8 rshift 8bit   rot 8bit   rgb
;
: alpha ( a -- ) { a } pen-r pen-g pen-b a rgba ;

$000000 constant black    $ffffff constant white
$ff0000 constant red      $00c000 constant green
$0000ff constant blue     $ffff00 constant yellow
$00ffff constant cyan     $ff00ff constant magenta
$ff8000 constant orange   $800080 constant purple
$ff80c0 constant pink     $804000 constant brown
$808080 constant gray

create ink-table
  $000000 , $ff0000 , $00c000 , $ffff00 , $0000ff , $ff00ff , $00ffff , $ffffff ,
  $808080 , $ff8000 , $ff80c0 , $804000 , $800080 , $80ff80 , $8080ff , $c0c0c0 ,
: ink ( n -- )   ( a color by number: 0 black 1 red 2 green 3 yellow 4 blue 5 magenta 6 cyan 7 white )
  15 and cells ink-table + @ color ;

: cls ( -- ) renderer SDL_RenderClear drop ;
: dot ( x y -- ) renderer -rot SDL_RenderDrawPoint drop ;
0 value line-x   0 value line-y   ( where lineto starts: the end of the last line or plot )
: plot ( x y -- ) 2dup to line-y to line-x dot ;   \ dot, and lineto starts there
: line ( x1 y1 x2 y2 -- )
  { x1 y1 x2 y2 } renderer x1 y1 x2 y2 SDL_RenderDrawLine drop ;
: line ( x1 y1 x2 y2 -- ) 2dup to line-y to line-x line ;
: lineto ( x y -- )   ( a line from the end of the last line, or the last plot )
  line-x line-y 2swap line ;

create rect 4 cells allot   ( SDL_Rect: int x, y, w, h )
: rect-at! ( x y w h a -- ) { a } a 12 + l!  a 8 + l!  a 4 + l!  a l! ;
: rect! ( x y w h -- ) rect rect-at! ;
: box ( x y w h -- ) rect! renderer rect SDL_RenderFillRect drop ;
: frame ( x y w h -- ) rect! renderer rect SDL_RenderDrawRect drop ;

: hline ( x y w -- ) 1 rect! renderer rect SDL_RenderFillRect drop ;

0 value span-x
: span-step ( i r -- )
  dup * { r2 }  ( i on stack )
  begin span-x dup * over dup * + r2 > while -1 +to span-x repeat drop
;
: disc ( cx cy r -- )
  { cx cy r }
  r to span-x
  r 1+ 0 ?do
    i r span-step
    cx span-x - cy i + span-x 2* 1+ hline
    i if cx span-x - cy i - span-x 2* 1+ hline then
  loop
;
: dots4 { cx cy a b }
  cx a + cy b + dot   cx a - cy b + dot
  cx a + cy b - dot   cx a - cy b - dot
;
: circle ( cx cy r -- )
  { cx cy r }
  r to span-x
  r 1+ 0 ?do
    i r span-step
    cx cy span-x i dots4
    cx cy i span-x dots4
  loop
;

\ draw-pixels: w*h pixels of 32 bits ($rrggbb, as l! writes them) from memory, stretched to
\ dw dh at x y. The texture lives for one call: none is left behind by close-screen.
: draw-pixels { a w h x y dw dh -- }
  renderer SDL_PIXELFORMAT_ARGB8888 1 w h SDL_CreateTexture { tex }
  tex 0= if exit then
  tex 0 a w 4 * SDL_UpdateTexture drop
  x y dw dh rect!  renderer tex 0 rect SDL_RenderCopy drop
  tex SDL_DestroyTexture drop ;
\ draw-indexed: w*h bytes, each the number of a color in pal (cells of $rrggbb), as draw-pixels.
: draw-indexed { a w h pal x y dw dh -- }
  w h * 4 * allocate throw { buf }
  w h * 0 ?do  a i + c@ cells pal + @  buf i 4 * + l!  loop
  buf w h x y dw dh draw-pixels  buf free throw ;
\ draw-pixels-blend: as draw-pixels, the alpha byte of each pixel ($aarrggbb) kept.
: draw-pixels-blend { a w h x y dw dh -- }
  renderer SDL_PIXELFORMAT_ARGB8888 1 w h SDL_CreateTexture { tex }
  tex 0= if exit then
  tex SDL_BLENDMODE_BLEND SDL_SetTextureBlendMode drop
  tex 0 a w 4 * SDL_UpdateTexture drop
  x y dw dh rect!  renderer tex 0 rect SDL_RenderCopy drop
  tex SDL_DestroyTexture drop ;
\ draw-indexed-key: as draw-indexed, the color number key left transparent (drawn over what is there).
0 value ik-buf  0 value ik-w  0 value ik-h
: ik-fill { a w h pal key -- }   \ ik-buf: the pixels with alpha, transparent where key
  w to ik-w  h to ik-h  w h * 4 * allocate throw to ik-buf
  w h * 0 ?do  a i + c@ dup key = if drop 0 else cells pal + @ $ff000000 or then  ik-buf i 4 * + l!  loop ;
: draw-indexed-key ( a w h pal key x y dw dh -- )
  >r >r >r >r  ik-fill  ik-buf ik-w ik-h r> r> r> r> draw-pixels-blend  ik-buf free throw ;
create px 4 allot
: pixel@ ( x y -- $rrggbb ) ( read back one pixel of the screen )
  1 1 rect!  renderer rect SDL_PIXELFORMAT_ARGB8888 px 4 SDL_RenderReadPixels ?sdl
  px ul@ $ffffff and ;
\ paint reads the screen once (as pixel@: one pixel of the window for one of
\ the screen, so not under zoom or in a window resized), then fills it by runs.
0 value paint-buf
: paint-get ( x y -- $rrggbb ) width * + 4 * paint-buf + ul@ $ffffff and ;
also internals
: paint ( x y -- )   ( fills with the pen the area of the color found at x y )
  width height * 4 * allocate throw to paint-buf
  0 0 width height rect!
  renderer rect SDL_PIXELFORMAT_ARGB8888 paint-buf width 4 * SDL_RenderReadPixels ?sdl
  ['] paint-get is flood-get  ['] hline is flood-span
  width height ['] flood-fill catch  paint-buf free drop  throw ;
previous

( ---- Files: a name is also looked for beside the program ---- )
: base-name ( a n -- a' n' )   ( a file name without its directories )
  { a n }  0 { cut }
  n 0 ?do a i + c@ [char] / = if i 1+ to cut then loop
  a cut +  n cut - ;

( ---- Timing ---- )
: ticks ( -- ms ) SDL_GetTicks $ffffffff and ;
0 value audio-hook   ( optional xt run by flip and delay to keep hits playing )
: run-audio-hook ( -- ) audio-hook if audio-hook execute then ;
: delay ( ms -- )   ( waits, and keeps hits playing meanwhile )
  ticks + { end }
  begin
    run-audio-hook
    end ticks -  dup 0 >
  while  10 min SDL_Delay drop  repeat
  drop
;
0 value dt   ( milliseconds taken by the last frame )

0 value mouse-x   0 value mouse-y

( The arrow of a KMSDRM tty, where SDL shows no cursor: black triangle, white inside, at the mouse position )
: draw-cursor ( -- )
  mouse-x mouse-y { cx cy }
  renderer 0 0 0 255 SDL_SetRenderDrawColor drop
  16 0 do renderer cx cy i + cx i 2/ 1+ + cy i + SDL_RenderDrawLine drop loop
  renderer 255 255 255 255 SDL_SetRenderDrawColor drop
  14 2 do renderer cx 1+ cy i + cx i 2/ + cy i + SDL_RenderDrawLine drop loop
  renderer pen-r pen-g pen-b pen-a SDL_SetRenderDrawColor drop ;

: flip ( -- )
  soft-cursor cursor-shown and if draw-cursor then
  host-flip if  host-flip execute  host-events if host-events execute then
  else  renderer SDL_RenderPresent drop  then
  run-audio-hook
  ticks { now }
  now last-flip - to dt   now to last-flip
;

( ---- Input ---- )
255 constant LEFT-BUTTON
254 constant MIDDLE-BUTTON
253 constant RIGHT-BUTTON
208 constant key-left    207 constant key-right
210 constant key-up      209 constant key-down
32 constant key-space    13 constant key-enter    27 constant key-esc
9 constant key-tab       8 constant key-backspace

0 value last-key
0 value wheel
create keys 256 allot   keys 256 erase
create scans 512 allot   scans 512 erase   ( keys by SDL scancode, whatever the layout )

: key-index ( sym scancode -- n )
  swap dup $40000000 and if drop $7f and 128 + else nip $ff and then ;
( ---- Typed characters: `typed` gives the next one, or 0. Printable characters come
  from the text input events so shift, accents and AltGr are right; plus 13 enter,
  8 backspace and 1 for the up arrow. Not read by the program: the oldest are dropped. )
create tq 64 allot   0 value tq-r   0 value tq-w
$303 constant SDL_TEXTINPUT
: tq-push ( c -- )
  tq-w tq-r - 64 < if tq-w 63 and tq + c!  1 +to tq-w else drop then ;
: typed ( -- c )
  tq-r tq-w = if 0 exit then
  tq-r 63 and tq + c@  1 +to tq-r ;
: special-key ( k -- )
  dup 13 = over 8 = or if tq-push exit then
  210 = if 1 tq-push then ;
: key-event ( f -- )
  ev 20 + sl@ ev 16 + sl@ key-index { f k }
  f k keys + c!
  f ev 16 + sl@ $1ff and scans + c!
  f if k to last-key  k special-key then
;
: button-event ( f -- )
  256 ev 16 + c@ - keys + c!
  ev 20 + sl@ to mouse-x   ev 24 + sl@ to mouse-y
;
: handle-event ( -- )
  ev-type
  dup SDL_QUIT = if drop -1 to quitting exit then
  dup SDL_KEYDOWN = if drop 1 key-event exit then
  dup SDL_KEYUP = if drop 0 key-event exit then
  dup SDL_TEXTINPUT = if drop ev 12 + begin dup c@ dup while tq-push 1+ repeat 2drop exit then
  dup SDL_MOUSEMOTION = if drop
    ev 20 + sl@ to mouse-x   ev 24 + sl@ to mouse-y exit then
  dup SDL_MOUSEBUTTONDOWN = if drop 1 button-event exit then
  dup SDL_MOUSEBUTTONUP = if drop 0 button-event exit then
  SDL_MOUSEWHEEL = if ev 20 + sl@ +to wheel then
;
: events ( -- )
  0 to wheel
  begin ev SDL_PollEvent sign-extend while handle-event repeat
  host-events if host-events execute then
;
: wait ( -- )
  host-events if  host-events execute  ev 10 SDL_WaitEventTimeout sign-extend if handle-event then  exit then
  ev SDL_WaitEvent sign-extend if handle-event then ;
: quit? ( -- f ) quitting 0<> ;
: quit! ( -- ) -1 to quitting ;
: fold-case ( k -- k ) dup 65 >= over 90 <= and if 32 + then ;
: pressed? ( k -- f ) fold-case $ff and keys + c@ 0<> ;
: unpress ( k -- )   ( forget a key that is down, so pressed? says no until it is pressed again )
  fold-case $ff and keys + 0 swap c! ;
: scan? ( scancode -- f ) $1ff and scans + c@ 0<> ;   ( by place on the keyboard: 4 is the key A of a QWERTY )

( ---- Gamepads: 4 at most, their buttons numbered as TIC-80 does: up down left right A B X Y ---- )
create pads 4 cells allot   pads 4 cells erase
0 value pads-ok   -1 value pads-n   ( pads-ok: 0 not tried yet, 1 no gamepads here, -1 ready )
: pads-scan ( -- )   \ opens the game controllers plugged in, again when their number changes
  pads-ok 0= if SDL_INIT_GAMECONTROLLER SDL_InitSubSystem sign-extend 0< if 1 else -1 then to pads-ok then
  pads-ok 0< 0= if exit then
  SDL_NumJoysticks sign-extend dup pads-n = if drop exit then to pads-n
  4 0 do pads i cells + @ ?dup if SDL_GameControllerClose then 0 pads i cells + ! loop
  0 pads-n 0 max 0 ?do
    i SDL_IsGameController $ffffffff and if
      dup 4 < if i SDL_GameControllerOpen over cells pads + ! 1+ then
    then
  loop drop ;
create pad-sdl 11 , 12 , 13 , 14 , 0 , 1 , 2 , 3 ,   ( the SDL buttons of up down left right A B X Y )
: axis@ ( gc n -- v ) SDL_GameControllerGetAxis $ffff and dup $8000 and if $10000 - then ;
: pad-button? ( player button -- f )   ( button 0 to 7 of gamepad 0 to 3; the left stick counts as the arrows )
  pads-scan
  swap dup 0 4 within 0= if 2drop 0 exit then cells pads + @ ?dup 0= if drop 0 exit then
  swap 7 and >r
  dup r@ cells pad-sdl + @ SDL_GameControllerGetButton $ff and if drop r> drop -1 exit then
  r> dup 4 < if
    dup 2 < if 1 else 0 then >r swap r> axis@ swap 1 and if 16384 > else -16384 < then
  else 2drop 0 then ;

( ---- Beeps: square, triangle, saw and noise waves through a queue ---- )
44100 constant sample-rate
: setting ( n "name" -- )   ( a setting: `3000 beep-volume` sets it, `to beep-volume` too; name@ reads it )
  create , does> ! ;
0 setting wave       ( 0 square, 1 triangle, 2 saw, 3 noise, 4 sine: `1 wave`, or the words square triangle saw noise sine )
3000 setting beep-volume  ( 0 to 32767 )
: wave@ ( -- n ) [ ' wave >body ] literal @ ;
: beep-volume@ ( -- n ) [ ' beep-volume >body ] literal @ ;
create audio-spec 32 allot

( Voices of the hits, see below. Fields, in cells: phase, frequency, samples left,
  samples in all, wave, pitch drop, volume, place from left to right )
8 constant #voices
8 cells constant voice-size
create voices #voices voice-size * allot
: voice ( i -- a ) voice-size * voices + ;
: clear-voices ( -- ) voices #voices voice-size * erase ;

: audio-open? ( -- f ) audio-dev 0<> ;
: audio-open ( -- )
  audio-open? if exit then
  SDL_INIT_AUDIO SDL_InitSubSystem sign-extend 0< if exit then
  audio-spec 32 erase
  sample-rate audio-spec l!
  AUDIO_S16SYS audio-spec 4 + w!
  audio-channels audio-spec 6 + c!
  1024 audio-spec 8 + w!
  0 0 audio-spec 0 0 SDL_OpenAudioDevice $ffffffff and to audio-dev
  audio-open? if clear-voices audio-dev 0 SDL_PauseAudioDevice drop then
;
\ Two channels: after audio-stereo (until close-screen or audio-mono) the sound has a left and
\ a right. Beeps and play stay in the middle, hit-pan places the hits, audio-queue2 plays pairs.
: audio-channels! ( n -- )   ( opens the output again, what was queued is lost )
  dup audio-channels = if drop exit then
  audio-dev if audio-dev SDL_CloseAudioDevice drop 0 to audio-dev then
  to audio-channels  audio-open ;
: audio-stereo ( -- ) 2 audio-channels! ;
: audio-mono ( -- ) 1 audio-channels! ;
: audio-waiting ( -- n )   ( samples, or pairs of samples, still queued )
  audio-dev SDL_GetQueuedAudioSize $ffffffff and 2/ audio-channels / ;
create pairs 1024 4 * allot
: >pairs ( a n -- )   ( n samples, 1024 at most, each one twice )
  0 ?do dup i 2* + uw@ dup 16 lshift or pairs i 4 * + l! loop drop ;
: audio-send ( a n -- )   ( queues n samples of one channel, whatever the output )
  audio-channels 1 = if audio-dev -rot 2* SDL_QueueAudio drop exit then
  begin dup 0 > while
    2dup 1024 min >pairs
    audio-dev pairs 2 pick 1024 min 4 * SDL_QueueAudio drop
    1024 - swap 2048 + swap
  repeat 2drop ;

0 value seed
: noise-sample ( -- n ) seed 1103515245 * 12345 + $7fffffff and to seed
                        seed 16 rshift 32767 and ;

create sine-tab 256 cells allot
: make-sine ( -- )
  256 0 do i s>f 256e f/ 2e f* 3.14159265e f* fsin 32767e f* f>s  sine-tab i cells + ! loop ;
make-sine
: wave-sample ( phase -- n )    ( phase is 0 to 65535, result -32768 to 32767 )
  wave@ 1 = if dup 32768 < if 2* else 65535 swap - 2* then 32768 - exit then
  wave@ 2 = if 32768 - exit then
  wave@ 3 = if drop noise-sample 16384 - 2* exit then
  wave@ 4 = if 8 rshift cells sine-tab + @ exit then
  32768 < if 32767 else -32767 then
;

: ms>smp ( ms -- n ) sample-rate * 1000 / ;
\ ADSR envelope of the beeps (and of play): attack, decay in ms, sustain in percent, release in ms
\ (the release is the end of the note, not added to it). Off by default: the old short fade.
0 value env-on   0 value env-a   0 value env-d   100 value env-s   0 value env-r
: adsr ( a d s r -- ) 0 max to env-r  0 max 100 min to env-s  0 max to env-d  0 max to env-a  -1 to env-on ;
: adsr@ ( -- a d s r ) env-a env-d env-s env-r ;
: adsr-off ( -- ) 0 to env-on ;
0 value e-a   0 value e-d   0 value e-rs   0 value e-rl   0 value e-n   0 value e-lv
: env-ad ( i -- g )   ( the level in thousandths at sample i, before the release )
  dup e-a < if 1000 * e-a / exit then
  dup e-a e-d + < if e-a - 1000 env-s 10 * - * e-d / 1000 swap - exit then
  drop env-s 10 * ;
: env-gain ( i -- g )
  dup e-rs < if env-ad exit then
  e-n swap - e-lv * e-rl / ;
: env-start ( n -- )   ( the samples of a note )
  dup to e-n  env-a ms>smp to e-a  env-d ms>smp to e-d
  env-r ms>smp - 0 max to e-rs  e-n e-rs - to e-rl  e-rs env-ad to e-lv ;

: fill-beep { freq n buf }
  0 { phase }
  env-on if n env-start then
  n 0 ?do
    phase wave-sample beep-volume@ * 15 arshift
    env-on if i env-gain * 1000 / else i n 441 - > if n i - * 441 / then then
    buf i 2* + w!
    freq 65536 * sample-rate / +to phase   phase $ffff and to phase
  loop
;
: beep ( freq ms -- )
  audio-open
  audio-open? 0= if 2drop exit then
  sample-rate * 1000 / { n }  { freq }
  n 2* allocate throw { buf }
  freq 0= if buf n 2* erase else freq n buf fill-beep then
  buf n audio-send
  buf free drop
;

( ---- Waves by name, and play: notes typed fast ---- )
: square 0 wave ;   : triangle 1 wave ;   : saw 2 wave ;   : noise 3 wave ;   : sine 4 wave ;
\ s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play     queues the notes, like beep. Letters c d e f g a b,
\ # or + sharp, - flat, then a length (4 is a quarter, 8 an eighth, a dot lengthens by half);
\ r rest; o4 octave, < and > one down or up; l8 default length; t120 tempo (quarters a minute);
\ w1 the wave; p a rest too; n49 a note by number (n0 a rest, n49 is the middle C); c4&c8 ties two notes of
\ the same pitch; v8 the volume 0 to 15. Spaces are free. The settings stay from one play to the next.
create semis 262 , 277 , 294 , 311 , 330 , 349 , 370 , 392 , 415 , 440 , 466 , 494 ,   ( octave 4 )
create letters 9 c, 11 c, 0 c, 2 c, 4 c, 5 c, 7 c,                                      ( a b c d e f g )
4 value p-oct   4 value p-len   120 value p-tempo   0 value p-a   0 value p-n
defer p-out   ' beep is p-out
: p-peek ( -- c ) p-n 0> if p-a c@ else 0 then ;
: p-next ( -- ) 1 +to p-a  -1 +to p-n ;
: p-num ( -- n f )   ( the digits at the cursor, and whether there were any )
  0 0 { n any }
  begin p-peek dup [char] 0 >= swap [char] 9 <= and while
    n 10 * p-peek [char] 0 - + to n  -1 to any  p-next
  repeat n any ;
: p-acc ( -- n )   ( # + sharps and - flats after a letter )
  0 begin
    p-peek dup [char] # = over [char] + = or if drop 1+ p-next 0
    else [char] - = if 1- p-next 0 else -1 then then
  until ;
: p-dur ( -- ms )   ( a length and its dots )
  p-num 0= if drop p-len then
  240000 p-tempo / swap /
  begin p-peek [char] . = while 3 2 */ p-next repeat ;
: p-freq ( semitones from c4 -- hz )
  120 + 12 /mod 10 - swap cells semis + @ swap
  dup 0< if negate rshift else lshift then ;
0 value p-pf   0 value p-pm   0 value p-tie   ( the note waiting, and a & before the next one )
: p-flush ( -- ) p-pm if p-pf p-pm p-out 0 to p-pm then ;
: p-emit ( freq ms -- )   ( a note tied with & to one of the same pitch is made longer )
  { f m }
  p-tie p-pm 0<> and  f p-pf = and if m +to p-pm 0 to p-tie exit then
  0 to p-tie  p-flush  m to p-pm  f to p-pf ;
: p-note ( c -- )
  [char] a - letters + c@  p-acc +  p-oct 4 - 12 * +  p-freq  p-dur p-emit ;
: p-rest ( -- ) 0 p-dur p-emit ;
: p-number ( -- )   ( n<k>: the note k semitones above the C of octave 0, n0 is a rest )
  p-num 0= if drop exit then
  dup 0= if drop p-rest exit then
  49 - p-freq p-dur p-emit ;
: p-step ( -- )
  p-peek p-next 32 or
  dup [char] a >= over [char] g <= and if p-note exit then
  dup [char] r = over [char] p = or if drop p-rest exit then
  dup [char] n = if drop p-number exit then
  dup [char] & = if drop -1 to p-tie exit then
  dup [char] v = if drop p-flush p-num if 0 max 15 min 400 * beep-volume else drop then exit then
  dup [char] o = if drop p-num if 0 max 8 min to p-oct else drop then exit then
  dup [char] l = if drop p-num if 1 max to p-len else drop then exit then
  dup [char] t = if drop p-num if 20 max to p-tempo else drop then exit then
  dup [char] w = if drop p-flush p-num if wave else drop then exit then
  dup [char] < = if drop p-oct 0> if -1 +to p-oct then exit then
  dup [char] > = if drop p-oct 8 < if 1 +to p-oct then exit then
  drop ;
( ---- Several voices: s" o4 c d e, o3 c2 g2" play ---- )
\ The voices are separated by commas (4 at most, 512 notes each) and start together. Each one
\ begins with the octave, length, tempo, wave and volume the play started with.
4 constant p-voices   512 constant p-max
create p-evs p-voices p-max * 4 * cells allot      ( by note: frequency, ms, wave, volume )
create p-cnt p-voices cells allot                  ( notes of each voice )
0 value p-v   0 value p-nv   0 value p-k
: p-slot ( v k -- a ) swap p-max * + 4 * cells p-evs + ;
: p-rec ( freq ms -- )
  p-v dup cells p-cnt + @ { f m v k }
  k p-max < if
    f  m  wave@  beep-volume@  v k p-slot
    >r r@ 3 cells + ! r@ 2 cells + ! r@ cell+ ! r> !
    1 v cells p-cnt + +!
  then ;
: p-comma ( a n -- i )   ( the index of the first comma, or n )
  { a n } n 0 ?do a i + c@ [char] , = if i unloop exit then loop n ;
: p-run ( a n -- ) to p-n to p-a  begin p-n 0> while p-step repeat p-flush ;
: p-parse ( a n -- )   ( fills p-evs and p-cnt, one voice for each part between commas )
  p-oct p-len p-tempo wave@ beep-volume@ { a n o l t w vol }
  p-cnt p-voices cells erase   0 to p-v
  ['] p-rec is p-out
  begin n 0> p-v p-voices < and while
    o to p-oct  l to p-len  t to p-tempo  w wave  vol beep-volume
    a n p-comma to p-k
    a p-k p-run
    p-k 1+ n min to p-k   p-k +to a   p-k negate +to n
    1 +to p-v
  repeat
  p-v to p-nv   ['] beep is p-out ;
: w@s ( a -- n )   ( a signed 16-bit sample, little endian )
  dup c@ swap 1+ c@ 8 lshift or 32768 xor 32768 - ;
: mix-add { src dst n }
  n 0 ?do
    src i 2* + w@s  dst i 2* + w@s +  -32767 max 32767 min  dst i 2* + w!
  loop ;
0 value m-off
: p-vsamples ( v -- n )
  0 { v n }  v cells p-cnt + @ 0 ?do v i p-slot cell+ @ ms>smp +to n loop n ;
: p-longest ( -- n ) 0 p-nv 0 ?do i p-vsamples max loop ;
: p-event { e mixb tmp }
  e cell+ @ ms>smp { cnt }
  e 2 cells + @ wave  e 3 cells + @ beep-volume
  e @ 0= if tmp cnt 2* erase else e @ cnt tmp fill-beep then
  tmp mixb m-off 2* + cnt mix-add
  cnt +to m-off ;
: p-mix ( -- )   ( renders the voices of p-evs into one buffer and queues it )
  audio-open  audio-open? 0= if exit then
  p-longest dup 0= if drop exit then { n }
  n 2* allocate throw { mixb }   n 2* allocate throw { tmp }
  mixb n 2* erase
  wave@ beep-volume@ { w0 v0 }
  p-nv 0 ?do
    0 to m-off
    i cells p-cnt + @ 0 ?do j i p-slot mixb tmp p-event loop
  loop
  w0 wave  v0 beep-volume
  mixb n audio-send
  mixb free drop  tmp free drop ;
: play ( a n -- )
  2dup p-comma over = if p-run exit then
  p-parse p-mix ;

( ---- Hits: percussive sounds that overlap, mixed by software ---- )
\ A beep waits for the ones before it. A hit starts at once and plays over the
\ others (8 at a time, the oldest is cut), fading out linearly, and its pitch can
\ fall while it plays. The mix is queued a few milliseconds ahead by flip, delay
\ and drum-hit itself, so call flip or delay regularly.
0 setting pitch-drop   ( percent the pitch falls during a hit, 0 to 100 )
: pitch-drop@ ( -- n ) [ ' pitch-drop >body ] literal @ ;
0 setting hit-pan      ( where the next hits are after audio-stereo: -100 left, 0 middle, 100 right )
: hit-pan@ ( -- n ) [ ' hit-pan >body ] literal @ ;
2205 value latency   ( samples kept queued, 50 ms; a synth can lower it )
0 value render-hook   ( optional xt, n -- : adds n more samples to mix )
0 value active-hook   ( optional xt, -- f : true while render-hook has sound to give )
0 value stereo-hook   ( optional xt, n -- : after audio-stereo, adds n samples to mix, the left, and to mix-right )
create mix 4096 cells allot
create mix-right 4096 cells allot
create mixed 4096 4 * allot

: left@ ( i -- n ) voice 2 cells + @ ;
: voices-active ( -- n ) 0 #voices 0 ?do i left@ 0<> if 1+ then loop ;
: voice-free ( -- i )   ( an idle voice, or else the one closest to its end )
  0 { best }
  #voices 1 ?do i left@ best left@ < if i to best then loop
  best
;
: pitch-at ( freq drop elapsed total -- hz )   ( frequency part way through a hit )
  */ 100 swap - swap 100 */
;

: pan-gains ( pan -- left right )   ( in hundredths: the far side fades, the near one stays )
  dup 100 swap - 100 min 0 max  swap 100 + 100 min 0 max ;
: mix-voice { v n }   ( adds up to n samples of a voice to mix )
  v 7 cells + @ pan-gains { gl gr }   audio-channels 2 = { two }
  v @ { phase }   v 1 cells + @ { freq }   v 2 cells + @ { left }
  v 3 cells + @ { total }   v 5 cells + @ { drop% }   v 6 cells + @ { vol }
  left n min { m }
  wave@ { keep }   v 4 cells + @ wave
  m 0 ?do
    phase wave-sample vol * 15 arshift
    left i - 256 * total / *  8 arshift
    two if dup gr * 100 / mix-right i cells + +!  gl * 100 / then
    mix i cells + +!
    freq drop% total left - i + total pitch-at  65536 * sample-rate / +to phase
    phase $ffff and to phase
  loop
  keep wave
  phase v !   left m - v 2 cells + !
;
: render { n buf }   ( mixes the voices into n samples of buf )
  mix n cells erase
  #voices 0 ?do i voice n mix-voice loop
  render-hook if n render-hook execute then
  n 0 ?do mix i cells + @ 32767 min -32768 max buf i 2* + w! loop
;
: sat ( n -- n ) 32767 min -32768 max $ffff and ;
: render2 { n buf }   ( the same on two channels: n pairs )
  mix n cells erase
  render-hook if n render-hook execute then
  mix mix-right n cells move
  #voices 0 ?do i voice n mix-voice loop
  stereo-hook if n stereo-hook execute then
  n 0 ?do mix i cells + @ sat  mix-right i cells + @ sat 16 lshift or  buf i 4 * + l! loop
;
: pump ( -- )   ( tops the queue up with the mix of the voices )
  audio-open? 0= if exit then
  voices-active 0=  active-hook if active-hook execute 0= and then  if exit then
  latency 4096 min audio-waiting - { n }
  n 1 < if exit then
  audio-channels 2 = if
    n mixed render2   audio-dev mixed n 4 * SDL_QueueAudio drop  exit
  then
  n mixed render
  audio-dev mixed n 2* SDL_QueueAudio drop
;
' pump to audio-hook

: start-voice ( freq ms -- )
  sample-rate * 1000 / { n }  { freq }
  voice-free voice { v }
  0 v !   freq v 1 cells + !   n v 2 cells + !   n v 3 cells + !
  wave@ v 4 cells + !   pitch-drop@ v 5 cells + !   beep-volume@ v 6 cells + !
  hit-pan@ v 7 cells + !
;
: drum-hit ( freq ms -- )
  audio-open
  audio-open? 0= if 2drop exit then
  start-voice pump
;

: silence ( -- )
  audio-open? if audio-dev SDL_ClearQueuedAudio drop clear-voices then ;
\ audio-queue: n samples of 16 bits, mono at 44100 Hz, played after those queued before.
: audio-queue ( a n -- ) audio-open audio-open? if audio-send else 2drop then ;
\ audio-queue2: n pairs of samples, left then right; the first one turns the stereo on.
: audio-queue2 ( a n -- ) audio-stereo audio-open audio-open? if audio-dev -rot 4 * SDL_QueueAudio drop else 2drop then ;
: audio-queued ( -- n ) audio-open? if audio-waiting else 0 then ;
: beeping? ( -- f )
  audio-open? if
    audio-dev SDL_GetQueuedAudioSize 0<>  voices-active 0<>  or
  else 0 then
;

previous previous
forth definitions
[defined] apps [if]   also apps definitions previous   [then]
: sdl2 ( -- ) gfx definitions ;   \ the first name of gfx: sdl2 definitions, also sdl2 still work
\ called again (a second program), gfx is where the words go, as the first time: not
\ only on top, or the words of a program went to forth behind those of gfx (px...)
: gfx ( -- ) sdl2 ;
gfx definitions
| ['] evaluate with-layers ;
: gfx ( -- ) sdl2 ;   \ loads the drawing, keys and sound words (the vocabulary gfx)

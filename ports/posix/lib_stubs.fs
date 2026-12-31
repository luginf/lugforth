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

( The words that load a library of lib/ the first time they are used )
\ opengl, sdl2-abc and gfx-abc are names of the language, but their code is in lib/gl.fs,
\ lib/abc.fs and lib/sdl2_abc.fs (lib-include: a folder, lugforth-lib.zip or the zip glued to
\ lugforth). Each file redefines the word, so the next use goes straight to the real one. The
\ files of gl, abc and sdl2_abc run when they are read; the others only define the word again
\ (a lazy loader), so the stub runs it with lib-again.
\ sdl2-abc is asked again by name: written directly it would be this loader.

: opengl ( -- ) s" gl.fs" lib-include  s" opengl" lib-again ;   \ loads the 3D words (OpenGL ES 3.0, WebGL 2) and gfx
: sdl2-abc ( -- )   \ loads the reader of ABC notation and the player, over SDL2_mixer
   s" abc.fs" lib-include  s" sdl2_abc.fs" lib-include
   s" sdl2-abc" ['] evaluate with-layers ;
: gfx-abc ( -- ) sdl2-abc ;   \ the same, under the name of gfx

\ A program and its files into one container: lug-turnkey game.fs my_game
: lug-turnkey ( "program" "name" [ "file" ... ] -- )
   s" turnkey.fs" lib-include  s" lug-turnkey" lib-again ;

\ The X11 words and the window of the generic graphics interface (vocabulary graphics)
: x11 ( -- )   \ the bindings of Xlib (vocabulary x11)
   s" x11.fs" lib-include  s" x11" lib-again ;
graphics definitions
: window ( w h -- )   \ a window on X11: graphics -1 -1 window
   s" x11_graphics.fs" lib-include  s" window" lib-again ;
forth definitions
\ The text editor for writing, over ed (which stays built in)
: writhdeck ( "file" -- )   \ edit a text for writing
   s" writhdeck.fs" lib-include  s" writhdeck" lib-again ;

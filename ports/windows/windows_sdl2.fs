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

( SDL2 on Windows: the bindings of the POSIX port are loaded as they are from lib/sdl2.fs )
( and lib/sdl2_ttf.fs, beside the SDL2.dll and SDL2_ttf.dll of the package. They ask for )
( a few words of the posix vocabulary: this one gives them with the Windows DLL calls. )

vocabulary posix
posix definitions also windows

: shared-library ( z "name" -- ) dll ;
: sign-extend ( n -- n ) >r rp@ sl@ rdrop ;
: sdl2-lib ( -- z ) z" SDL2.dll" ;
: sdl2-ttf-lib ( -- z ) z" SDL2_ttf.dll" ;
: sdl2-image-lib ( -- z ) z" SDL2_image.dll" ;
: sdl2-mixer-lib ( -- z ) z" SDL2_mixer.dll" ;
0 constant on-haiku?
: calls ( -- a ) calls ;   \ the table of the C calls (windows_core.fs): lib/gl.fs reads it here


( What the console window asks for: the C library, directories, no terminal )
z" msvcrt.dll" dll msvcrt
: c-name { z -- z }   \ the POSIX names that msvcrt has with an underscore
   z z>s s" mkdir" compare 0= if z" _mkdir" exit then
   z z>s s" chdir" compare 0= if z" _chdir" exit then
   z z>s s" getcwd" compare 0= if z" _getcwd" exit then
   z ;
: sysfunc ( z n "name" -- ) >r c-name r> msvcrt ;
: usleep ( us -- n ) 1000 / 1 max ms 0 ;
: dlsym ( h z -- a ) GetProcAddress ;
: isatty ( n -- f ) drop 0 ;
0 constant stdin
also internals   \ a folder of a .lug has no entry of the system, as on posix (common/vfs_dirs.fs)
: readdir ( dh -- ent|0 ) dup vfs-dir? if drop 0 else find-next then ;
previous
: .d_name ( ent -- z ) 44 + ;
: .d_type ( ent -- n ) @ $10 and if 4 else 8 then ;
: closedir ( dh -- ior ) close-dir ;
vocabulary termios
previous forth definitions

( The files of lib/ are loaded once, when a command first asks for them, then the command )
( runs again and finds the word of the file, newer than the loader. They are compiled in )
( forth (in apps with the layers, common/layers.fs, where the loaders are), whatever the )
( vocabulary of the caller: in the console window it is sdl2, which the code of ed or of )
( the window drops from the search order. The search order and current are kept. )
: lib-place ( -- )
   s" only forth definitions [defined] apps [if] also apps definitions previous [then]" evaluate ;
also internals
create lib-abs 1100 allot
: lib-join { a n d m -- a2 n2 }   \ the file a n in the folder d m when it is there, else a n as given
   m 0= m n + 1090 > or if a n exit then
   d lib-abs m cmove  a lib-abs m + n cmove
   lib-abs m n + r/o open-file if drop a n exit then  close-file drop  lib-abs m n + ;
: lib-included ( a n -- )   \ lib/ is beside lugforth.exe, in the current folder or in the program's .lug
   lib-exe-dir lib-join
   2dup r/o open-file if drop vfs-prog$ lib-join else close-file drop then
   lib-place  sourcefilename >r >r  0 0 sourcefilename!
   ['] required catch  r> r> sourcefilename!  throw ;
previous
\ Includes the file a n of lib/ if it is not yet; the search order and current of the caller stay.
: lib-include ( a n -- )   ['] lib-included order-keep ;
\ Runs the line a n, with every layer.
: lib-run ( a n -- )   ['] evaluate with-layers ;
create lazy-buf 320 allot
: lazy-run { na nn la ln ca cn }   \ includes the file la ln, then runs the command ca cn with the name na nn
   la ln lib-include
   ca lazy-buf cn cmove   32 lazy-buf cn + c!   na lazy-buf cn 1+ + nn cmove
   lazy-buf cn 1+ nn + lib-run ;
: ed ( "file" -- ) bl parse 255 min s" lib/editor.fs" s" ed" lazy-run ;
: writhdeck ( "file" -- ) bl parse 255 min s" lib/writhdeck.fs" s" writhdeck" lazy-run ;

: sdl2 ( -- ) s" lib/sdl2.fs" lib-include s" sdl2" lib-run ;
: gfx ( -- ) sdl2 ;   \ the same: gfx is the name of the drawing words, sdl2 their first one
: sdl2-ttf ( -- ) s" lib/sdl2_ttf.fs" lib-include s" sdl2-ttf" lib-run ;
: gfx-font ( -- ) sdl2-ttf ;   \ the same, under the name of gfx
: sdl2-mixer ( -- ) s" lib/sdl2_mixer.fs" lib-include s" sdl2-mixer" lib-run ;
: gfx-sound ( -- ) sdl2-mixer ;
: opengl ( -- ) s" sdl2" lib-run  s" lib/gl.fs" lib-include s" opengl" lib-run ;   \ OpenGL ES 3.0, through SDL2
: sdl2-abc ( -- )   \ the reader of ABC notation and the player, over SDL2_mixer
   s" lib/abc.fs" lib-include  s" lib/sdl2_abc.fs" lib-include  s" sdl2-abc" lib-run ;
: gfx-abc ( -- ) sdl2-abc ;
: gui-tty? ( -- f ) 0 ;
\ lugforth --gui, or gui at the prompt: the console window (lib/sdl2_console.fs). The body
\ of its gui-load, not the name: layers.fs puts this gui-load in lugforth, found before apps.
: gui-load ( -- )
   s" lib/spleen_font.fs" lib-include  s" lib/sdl2_console_ttf.fs" lib-include  s" lib/sdl2_console.fs" lib-include
   s" sdl2 gui-src eval-copy" lib-run ;
: gui ( -- ) s" gui-load sdl2 desktop console" eval-copy ;

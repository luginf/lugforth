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

\ A layer that lets a lugforth program run under gforth (Linux, 64 bits):
\   gforth ports/gforth/lugforth.fs examples/utils/ui_widgets.fs
\ It gives the words of lugforth that a program meets and gforth lacks: the calls of C functions
\ by name (z" name" n sysfunc, shared-library: through a small bridge built by gforth's libcc, so gcc
\ is needed the first time), z" and r| strings, the vocabularies (posix, internals...), ms-ticks and
\ the like; `ui` loads ports/gforth/ui.fs (the window words), `gfx` the SDL2 words of ports/posix/sdl2.fs.
\ Without gcc (or with LUGFORTH_NO_CC set) the rest is there, and sysfunc knows only what ed and
\ writhdeck call (ports/gforth/writhdeck-gforth.fs reads this file too; gforth 0.7.9 is enough there).
\ Words of the kernel of lugforth that are not here (its dictionary, `see`, layers...) make a program fail
\ with "Undefined word": docs/en/dev/FEATURES.md says what was tried.
\
\ The source is in parts (base.fs, ccall.fs or nocc.fs, redefine.fs: read here by lug-include) and the
\ libraries read when a word asks for them (ui.fs, the SDL2 files...: lug-load). tools/pack_gforth.fs
\ puts all of it in one file to give away, out/gforth/lugforth-gforth.fs: the parts in the place of
\ their line, the libraries as sections at its end, found again by lug-load.

decimal   warnings off
forth-wordlist set-current   \ whatever a personal startup file left current, the words go in forth
false constant lug-packed   \ tools/pack_gforth.fs writes true here, in the one file

( ---- Where this file is, to load the others ---- )
: lug-keep ( a n -- a' n )   dup >r dup 1+ allocate throw dup >r swap cmove  r> r> ;
: lug+ ( a1 n1 a2 n2 -- a n )   \ the two texts joined, in the heap
   { a1 n1 a2 n2 }  n1 n2 + allocate throw { p }  a1 p n1 cmove  a2 p n1 + n2 cmove  p n1 n2 + ;
: lug-folder ( a n -- a n' )   \ up to the last slash, kept; nothing when there is none
   begin dup while 2dup 1- + c@ 47 <> while 1- repeat then ;
sourcefilename over c@ 47 <> [if] pad 512 get-dir s" /" lug+ 2swap lug+ [then]   \ absolute: included
lug-keep 2constant lug-self                                                      \ looks beside the reader
lug-self lug-folder 2constant lug-dir

( ---- Reading a part or a library: a file beside this one, or a section of the one file ---- )
\ A section is copied to a file of its own, then included: read straight from the one file, it went
\ wrong once libcc ran gcc in the middle (ui.fs).
4096 constant lug-max
create lug-line lug-max allot   create lug-nl 10 c,
: lug-skip-rest ( -- )   begin refill 0= until ;   \ the sections are read only when asked for
: lug-marker ( -- a n )   s" \ ==== lug-section " ;
: lug-tmp ( -- a n )   \ a file name of its own, in $TMPDIR or /tmp
   s" TMPDIR" getenv dup 0= if 2drop s" /tmp" then  s" /lugforth-gforth-" lug+
   utime drop 0 <# #s #> lug+  s" .fs" lug+ ;
: lug-section ( a n -- )   \ the section of that name of this very file
   { a n }  lug-self r/o open-file throw { fid }
   begin
      lug-line lug-max fid read-line throw 0= if fid close-file drop ." no section " a n type cr -38 throw then
      lug-line swap  lug-marker 2over 2over string-prefix? if nip /string a n compare 0= else 2drop 2drop 0 then
   until
   lug-tmp { t tn }  t tn w/o create-file throw { out }
   begin
      lug-line lug-max fid read-line throw 0= if drop true else
      lug-line over s" lug-end" compare 0= if drop true else
         dup >r lug-line swap out write-file throw  r> lug-max < if lug-nl 1 out write-file throw then  false
      then then
   until
   fid close-file drop  out close-file throw
   t tn ['] included catch  t tn delete-file drop  throw ;
: lug-load ( a n -- )   lug-packed if lug-section else lug-dir 2swap lug+ included then ;
: lug-include ( a n -- )   lug-load ;

( ---- The parts ---- )
[defined] c-library constant lug-libcc
: lug-cc? ( -- f )   \ C calls: libcc, gcc to build the bridge, and no LUGFORTH_NO_CC
   lug-libcc 0= if 0 exit then
   s" LUGFORTH_NO_CC" getenv nip if 0 exit then
   s" command -v gcc >/dev/null 2>&1" system  $? 0= ;
s" base.fs" lug-include
lug-cc? [if]
s" ccall.fs" lug-include
[else]
s" nocc.fs" lug-include
[then]
s" redefine.fs" lug-include

( ---- The words that load a library of lugforth ---- )
: ui ( -- )   s" ui.fs" lug-load ;
: sdl2 ( -- )   s" ../../common/flood.fs" lug-load  s" ../posix/sdl2.fs" lug-load s" sdl2" evaluate ;
: gfx ( -- )   sdl2 ;
: gfx-image ( -- )   s" ../posix/sdl2_image.fs" lug-load s" sdl2-image" evaluate ;
: gfx-sound ( -- )   s" ../posix/sdl2_mixer.fs" lug-load s" sdl2-mixer" evaluate ;
: gfx-font ( -- )   s" ../posix/sdl2_ttf.fs" lug-load s" sdl2-ttf" evaluate ;
: gfx-abc ( -- )   s" ../../lib/sdl2_abc.fs" lug-load s" sdl2-abc" evaluate ;
: sdl2-abc ( -- )   gfx-abc ;
: audio-pipe ( -- )   s" audio_pipe.fs" lug-load ;   \ a sound through a pipe to aplay
lug-skip-rest

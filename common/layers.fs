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

\ Layers. Loaded at the end of the boot, once every word is defined: forth keeps the
\ words of the Forth 2012 standard, the others move to three vocabularies:
\ lugforth  the extensions of Lugforth and ueForth, and the other vocabularies
\ shell     ls cd pwd cat cp mv rm mkdir rmdir touch dump-file
\ apps      the programs loaded when called: ed writhdeck gfx x11 httpd...
\ They are sealed: alone in the search order they hold only their own words. With the
\ layers on (full), the list of forth goes on into lugforth, then shell, then apps: the
\ search order stays FORTH (ONLY, ORDER and GET-ORDER are those of the standard), and
\ forth finds every word. Off (minimal), the lists are cut: forth is the standard alone,
\ and `also shell` adds one layer. A file (include, needs, the command line) and a loader
\ (gfx, ed...) run with the layers on: with-layers. A bare `lugforth` starts minimal.
\ The non-standard primitives are in lugforth-builtins: LUGFORTH_VOC in the C.
\ Moving a word changes no compiled code: only the names found by the interpreter.


only forth definitions
vocabulary lugforth   sealed
vocabulary shell   sealed
vocabulary apps   sealed
\ the flag 2 (SMUDGE) on their head: ORDER does not show them as chained to forth
2 ' lugforth >body cell+ !   2 ' shell >body cell+ !   2 ' apps >body cell+ !

internals definitions also internals

( ---- Moving the words out of forth, by name ---- )
: lay-upper ( c -- c ) dup [char] a [char] z 1+ within if 32 - then ;
: lay-name= { a n b m -- f }
   n m <> if 0 exit then
   n 0 ?do a i + c@ lay-upper b i + c@ lay-upper <> if 0 unloop exit then loop -1 ;
: lay-find ( a n -- xt | 0 )   \ the newest word named a n in the list of forth itself
   { a n }  [ ' forth >body ] literal @
   begin dup while dup >name a n lay-name= if exit then >link repeat ;
: lay-unlink ( xt -- )   \ takes xt out of the list of forth
   [ ' forth >body ] literal begin 2dup @ <> while @ >link& repeat nip
   dup @ >link swap ! ;
: lay-move ( a n -- )   \ every word a n of forth goes to the current vocabulary,
   { a n }  0                \ the oldest first: a newer one still hides an older one
   begin a n lay-find ?dup while dup lay-unlink swap 1+ repeat
   0 ?do  current @ @ over >link& !  current @ !  loop ;
: layer{ ( "name..." "}layer" -- )   \ a name absent from this build is skipped
   begin parse-name dup 0= if 2drop exit then
     2dup s" }layer" lay-name= if 2drop exit then
     lay-move
   again ;

' info constant lay-info0

internals definitions
layer{
  refill-file src-fid file-end refill-keys pm-start line-end (evaluate)
  (defined?) open-blocks info help
}layer

shell definitions
layer{
  ls cat touch rm mv cp dump-file pwd rmdir mkdir cd
}layer

apps definitions
layer{
  writhdeck ed gfx sdl2 sdl2-image gfx-image sdl2-ttf gfx-font sdl2-mixer
  gfx-sound sdl2-abc gfx-abc x11 httpd telnetd web-interface blocks-editor
  visual asm graphics
}layer

lugforth definitions
layer{
  lugforth-builtins
  sockets wd-src wd-go wd-loaded ed-src ed-go ed-arg-n ed-arg ed-loaded
  gui-tty? gui-load gui-src eval-copy gui-ttf-src pager-on pager-off form
  termios argv argc set-title normal bg fg ansi copy default-use use block-id
  block-fid file-exists? included? reset revive startup: remember restore
  save streams start-task task pause? pause tasks random rand-seed anew skip
  scan place ud. d> cell- 2- 2+ noop not +to { vlist startswith? str= assert
  ok ms-ticks READ-DIR CLOSE-DIR OPEN-DIR NON-BLOCK default-key default-type
  posix structures f.s #fs afliteral sf, recognizers internals sealed
  vocabulary DEFINED? tib echo z>s s>zt s>z r~
  r| r" z" parse-name-more parse-more extend-line n. binary octal str extract
  hld script-bye prompt terminate K used remaining next for postpone, aft fp0
  rp0 sp0 #! with-layers transfer{ }transfer
}layer
s" transfer" lay-move
also lugforth   \ for the words below: { } cell/ >flags 'builtins...

( ---- The search order ---- )
internals definitions
\ 0: off (minimal); -1: on (full); 1: on for a file or a loader, off again after it
-1 value layers-on
: lay-forth ( -- wid ) [ ' forth >body ] literal ;
: lay-lugforth ( -- wid ) [ ' lugforth >body ] literal ;
: lay-shell ( -- wid ) [ ' shell >body ] literal ;
: lay-apps ( -- wid ) [ ' apps >body ] literal ;
: lay-in-order? ( wid -- f )
   context begin dup @ while 2dup @ = if 2drop -1 exit then cell+ repeat 2drop 0 ;
: lay-tail ( wid -- a )   \ the link that ends the list of this vocabulary
   begin dup @ dup nonvoc? while nip >link& repeat drop ;
: lay-link ( f -- )   \ true: forth goes on into lugforth, shell, apps; false: cut
   if lay-lugforth 2 cells +  lay-shell 2 cells +  lay-apps 2 cells + else 0 0 0 then
   lay-shell lay-tail !  lay-lugforth lay-tail !  lay-forth lay-tail ! ;
: lay-with ( i*x xt -- j*x )
   layers-on if execute exit then
   1 to layers-on  -1 lay-link
   catch
   \ still 1: the file did not say full or minimal; the layers off again
   layers-on 1 = if 0 to layers-on  0 lay-link then
   throw ;
' lay-with 'with-layers !
: lay-builtins# { v -- n }
   0 'builtins begin dup >link while dup >params v = if swap 1+ swap then 3 cells + repeat drop ;
: lay-size ( wid -- n )   \ the words of this vocabulary, not those of the one it chains to
   0 swap @ begin dup nonvoc? while
     dup >flags BUILTIN_FORK and if dup cell+ @ lay-builtins# rot + swap
     else swap 1+ swap then
     >link
   repeat drop ;
: lay. ( wid a n -- )
   2 spaces  2 pick dup lay-forth = swap lay-in-order? or layers-on 0<> or if ." + " else ." - " then
   dup >r type 10 r> - spaces  lay-size 4 .r 2 spaces ;
\ true when lugforth starts with no program (no file, no -e): set by the autoboot of the port
0 value lay-bare
\ then the prompt starts with forth alone, minimal
boot-prompt @ value lay-boot0
: lay-boot ( -- )
   lay-bare if 0 to layers-on  0 lay-link then
   lay-boot0 ?dup if execute then ;
' lay-boot boot-prompt !

forth definitions
\ Turns the layers on: forth finds every word (lugforth, shell, apps) until minimal.
: full ( -- )   -1 to layers-on  -1 lay-link ;
\ Turns the layers off: forth holds the standard words only; also NAME adds one layer.
: minimal ( -- )   0 to layers-on  0 lay-link ;
\ Lists the layers, their number of words, and those in the search order (+).
: layers ( -- )
   cr [ ' forth >body ] literal s" forth" lay. ." the Forth 2012 standard" cr
   lay-lugforth s" lugforth" lay. ." extensions: r| z-strings str= { locals } posix..." cr
   lay-shell s" shell" lay. ." ls cd pwd cat cp mv rm mkdir rmdir touch" cr
   lay-apps s" apps" lay. ." ed writhdeck gfx x11 visual asm httpd telnetd" cr
   ." +: found.  also NAME: add one   full: all   minimal: the standard alone" cr ;
: info ( -- )   lay-info0 execute
   ." layers: the vocabularies   full: every word   minimal: standard words only" cr ;
: help ( -- )   info ;

internals definitions
\ the newest word of forth at the end of the boot: the tests look at forth from there
' forth >body @ value lay-boot-head
forth definitions
-1 lay-link   \ on for the rest of the boot
only forth definitions

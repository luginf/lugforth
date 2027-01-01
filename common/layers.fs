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

\ Layers. Loaded at the end of the boot, once every word is defined: forth keeps the
\ words of the Forth 2012 standard, the others move to three vocabularies:
\ lugforth  the extensions of Lugforth and ueForth, and the other vocabularies
\ shell     ls cd pwd cat cp mv rm mkdir rmdir touch dump-file
\ apps      the programs loaded when called: ed writhdeck gfx x11 httpd...
\ They are sealed: alone in the search order they hold only their own words. With the
\ layers on (layers-all), the list of forth goes on into lugforth, then shell, then apps: the
\ search order stays FORTH (ONLY, ORDER and GET-ORDER are those of the standard), and
\ forth finds every word. Off (layers-base), the lists are cut: forth is the standard alone,
\ and 'also shell' adds one layer. A file (include, needs, the command line) and a loader
\ (gfx, ed...) run with the layers on: with-layers. A bare 'lugforth' starts with forth,
\ shell and apps (lay-start-mask); 'without NAME' takes one away.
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
  gfx-sound sdl2-abc gfx-abc gfx-tic80 x11 blocks-editor
  visual asm graphics ui opengl lib-needs lib-include lib-path lib-again lug-turnkey
}layer

lugforth definitions
layer{
  lugforth-builtins
  sockets wd-src wd-go wd-loaded ed-src ed-go ed-arg-n ed-arg ed-loaded
  gui-tty? gui-load gui-src eval-copy gui-ttf-src spleen-b64 pager-on pager-off form
  termios argv argc set-title normal bg fg ansi copy default-use use block-id
  block-fid file-exists? included? reset revive startup: remember restore
  save streams start-task task pause? pause tasks random rand-seed anew skip
  scan place ud. d> cell- 2- 2+ noop not +to { vlist startswith? str= assert
  ok banner-off ms-ticks READ-DIR CLOSE-DIR OPEN-DIR NON-BLOCK default-key default-type
  posix structures f.s #fs afliteral f, sf, recognizers internals sealed
  vocabulary DEFINED? tib echo z>s s>zt s>z r~
  r| r" z" parse-name-more parse-more extend-line n. binary octal str extract
  hld script-bye prompt terminate K used remaining next for postpone, aft fp0
  rp0 sp0 #! with-layers transfer{ }transfer
  order-save order-restore order-keep tic80-loader
}layer
s" transfer" lay-move
also lugforth   \ for the words below: { } cell/ >flags 'builtins...

( ---- The search order ---- )
internals definitions
\ -1: every layer (layers-all); 0: the layers of lay-mask; 1: every layer, for a file or a loader
-1 value layers-on
\ the layers of a state that is not layers-all: 1 lugforth, 2 shell, 4 apps
0 value lay-mask
6 constant lay-start-mask   \ a bare lugforth: forth, shell and apps
: lay-forth ( -- wid ) [ ' forth >body ] literal ;
: lay-lugforth ( -- wid ) [ ' lugforth >body ] literal ;
: lay-shell ( -- wid ) [ ' shell >body ] literal ;
: lay-apps ( -- wid ) [ ' apps >body ] literal ;
: lay-in-order? ( wid -- f )
   context begin dup @ while 2dup @ = if 2drop -1 exit then cell+ repeat 2drop 0 ;
: lay-tail ( wid -- a )   \ the link that ends the list of this vocabulary
   begin dup @ dup nonvoc? while nip >link& repeat drop ;
: lay-link ( mask -- )   \ forth goes on into the layers of the mask, in this order
   >r  lay-shell lay-tail  lay-lugforth lay-tail  lay-forth lay-tail   ( a-shell a-lug a-forth )
   >r >r
   r> r> rot  r>                                          ( a-lug a-forth a-shell mask )
   >r
   r@ 4 and if lay-apps 2 cells + else 0 then            ( a-lug a-forth a-shell next )
   dup rot !                                              ( a-lug a-forth next )
   r@ 2 and if drop lay-shell 2 cells + then             ( a-lug a-forth next )
   rot over swap !                                        ( a-forth next )
   r> 1 and if drop lay-lugforth 2 cells + then swap ! ;
: lay-now ( -- mask )   layers-on if 7 else lay-mask then ;
: lay-set ( mask -- )   dup to lay-mask  0 to layers-on  lay-link ;
: lay-with ( i*x xt -- j*x )
   layers-on if execute exit then
   1 to layers-on  7 lay-link
   catch
   \ still 1: the file did not choose; back to the layers it started with
   layers-on 1 = if 0 to layers-on  lay-mask lay-link then
   rethrow ;
' lay-with 'with-layers !
: lay. { wid a n bit -- count }   \ one line of layers
   2 spaces  wid lay-forth =  wid lay-in-order? or  lay-now bit and 0<> or if ." + " else ." - " then
   a n type  14 n - spaces  wid 2 cells - voc-size  dup 5 .r  2 spaces ;
: lay-layer? ( xt -- f )
   >body  dup lay-forth =  over lay-lugforth = or  over lay-shell = or  swap lay-apps = or ;
: lay-parent ( xt -- wid | 0 )   \ the vocabulary its list goes on into, 0 if sealed
   >body lay-tail @ dup if 2 cells - then ;
: lay-root? ( wid -- f )   \ no parent of its own: sealed, or going on into forth or a layer
   dup 0= over lay-forth = or over lay-lugforth = or over lay-shell = or swap lay-apps = or ;
: lay-child? ( xt wid -- f )   \ wid 0: a root
   over lay-layer? if 2drop 0 exit then
   swap lay-parent swap ?dup if = else lay-root? then ;
: lay-kid ( xt wid -- xt | 0 )   \ from xt on, the first vocabulary that is a child of wid
   swap begin dup while 2dup swap lay-child? if nip exit then >body 2 cells + @ repeat nip ;
create lay-more 8 cells allot   \ for each depth: does another child follow
0 value lay-count   0 value lay-total
: lay-row { xt d -- }   \ one line of the tree: + |   |-- name   count
   2 spaces  xt >body lay-in-order? if ." + " else ." - " then
   d 1 max 1 ?do  lay-more i cells + @ if ." |   " else ."     " then  loop
   d if  lay-more d cells + @ if ." |-- " else 96 emit ." -- " then  then
   xt >name tuck type  19 d 4 * - swap - 2 max   ( the numbers end in one column )
   xt voc-size dup rot .r cr  +to lay-total  1 +to lay-count ;
: lay-tree { wid d -- }   \ the children of wid, each followed by its own
   last-vocabulary @ wid lay-kid
   begin dup while
     dup >body 2 cells + @ wid lay-kid          ( xt next )
     dup 0<> d cells lay-more + !
     over d lay-row
     swap d 6 < if >body d 1+ recurse else drop then
   repeat drop ;
: lay-others ( -- count total )   \ the vocabularies that are not layers, as a tree
   0 to lay-count  0 to lay-total  0 0 lay-tree  lay-count lay-total ;
\ true when lugforth starts with no program (no file, no -e): set by the autoboot of the port
0 value lay-bare
boot-prompt @ value lay-boot0
: lay-boot ( -- )
   lay-bare if lay-start-mask lay-set then
   lay-boot0 ?dup if execute then ;
' lay-boot boot-prompt !

forth definitions
\ Every layer: forth finds every word.
: layers-all ( -- )   -1 to layers-on  7 lay-link ;
\ No layer: forth holds the standard words only; also NAME adds one vocabulary.
: layers-base ( -- )   0 lay-set ;
\ Takes one layer away: without shell. also NAME or layers-all brings it back.
: without ( "name" -- )
   parse-name
   2dup s" lugforth" lay-name= if 2drop 1 else
   2dup s" shell" lay-name= if 2drop 2 else
   2dup s" apps" lay-name= if 2drop 4 else
   ." not a layer (lugforth shell apps): " type cr -1 throw then then then
   lay-now swap invert and lay-set ;
internals definitions
: wh-prim? { a n v -- f }   \ a primitive of C of the vocabulary number v
   0 'builtins begin dup >link while
     dup >params v = if dup >name a n lay-name= if swap drop -1 swap then then
     3 cells +
   repeat drop ;
: wh-in? { a n wid -- f }   \ the vocabulary holds this name
   0  wid @ begin dup nonvoc? while
     dup >flags BUILTIN_FORK and if
       a n  2 pick cell+ @  wh-prim? if swap drop -1 swap then
     else
       dup >name a n lay-name= if swap drop -1 swap then
     then
     >link
   repeat drop ;
variable lay-column   \ width used on a line of 'layers'
: lay-token { a n } ( -- len )   n 0 ?do a i + c@ bl = if i unloop exit then loop n ;
\ names the word if this build has it; a full line goes on below, under the first name
: lay-say { a m wid -- }
   a m wid wh-in? 0= if exit then
   lay-column @ m + 52 > if cr 25 spaces 0 lay-column ! then
   a m type space  m 1+ lay-column +! ;
0 value lay-length   \ length of the word being named
: lay-names { a n wid -- }
   0 lay-column !
   begin n 0> while
     a n lay-token to lay-length
     a lay-length wid lay-say
     n lay-length 1+ - to n   a lay-length 1+ + to a
   repeat ;
: layers-of { n others }
   cr ." layers" cr
   [ ' forth >body ] literal s" forth" 0 lay.  ." the Forth 2012 standard" cr  to n
   lay-lugforth s" lugforth" 1 lay.  ." extensions: r| z-strings str= { locals } posix" cr
   25 spaces ." all of them: words-of lugforth" cr  +to n
   lay-shell s" shell" 2 lay.  s" ls cd pwd cat cp mv rm mkdir rmdir touch" lay-shell lay-names cr  +to n
   lay-apps s" apps" 4 lay.  s" ed writhdeck gfx gfx-tic80 ui opengl x11 visual asm graphics blocks-editor" lay-apps lay-names cr  +to n
   ." other vocabularies (a program such as gfx adds its own when it is loaded;" cr
   ."   |-- a vocabulary that goes on into the one above it)" cr
   lay-others  to others
   ." total: " n others + . ." words in " 4 + . ." vocabularies" cr
   ." words-all: the words of every + vocabulary   which NAME: where a word is" cr
   ." words-of NAME: the words of one layer or vocabulary" cr
   ." +: found.   also NAME: add one   previous: take the last also away" cr
   ." layers-all: every one   without NAME: all but it   layers-base: forth alone" cr ;
forth definitions also internals
\ Every vocabulary with its number of words; + : in the search order, or a layer that is on.
: layers ( -- )   0 0 layers-of ;
previous

internals definitions
\ words-all: the vocabularies where forth looks, the search order first, then the layers on
create wa-vocs 24 cells allot   variable wa-n
: wa-add ( wid -- )   \ once, the first place wins
   wa-n @ 0 ?do dup wa-vocs i cells + @ = if drop unloop exit then loop
   wa-n @ 24 < if wa-vocs wa-n @ cells + !  1 wa-n +! else drop then ;
: wa-collect ( -- )
   0 wa-n !
   context begin dup @ while dup @ wa-add cell+ repeat drop
   lay-forth lay-in-order? if
     lay-now 1 and if lay-lugforth wa-add then
     lay-now 2 and if lay-shell wa-add then
     lay-now 4 and if lay-apps wa-add then
   then ;
: wh-bit ( wid -- bit | 0 )
   dup lay-lugforth = if drop 1 exit then  dup lay-shell = if drop 2 exit then
   lay-apps = if 4 else 0 then ;
: wh-say { wid -- }
   2 spaces  wid 2 cells - >name type
   wid lay-in-order?  wid wh-bit lay-now and 0<> or if exit then
   wid wh-bit if ."  (off: also " else ."  (not searched: also " then
   wid 2 cells - >name type ." )" ;
: which-of { a n count -- count }
   last-vocabulary @ begin dup while
     a n  2 pick >body  wh-in? if dup >body wh-say cr  1 +to count then
     >body 2 cells + @
   repeat drop  count ;
: wa-list ( wid -- )
   cr ." -- " dup 2 cells - dup >name type  ."  (" voc-size . ." words)" cr
   context @ >r  context !  vlist  r> context ! ;
forth definitions also internals
: words-all ( -- )   \ as words, for every vocabulary where forth looks, each under its name
   wa-collect  wa-n @ 0 ?do wa-vocs i cells + @ wa-list loop ;
: words-of ( "name" -- )   \ as words, for the layer or vocabulary of this name (each one so named)
   parse-name dup 0= if 2drop exit then  0 >r
   last-vocabulary @ begin dup while
     dup >name 4 pick 4 pick lay-name= if dup >body wa-list  r> 1+ >r then
     >body 2 cells + @
   repeat drop
   r> if 2drop exit then
   ." no vocabulary named " type ." : see layers" cr ;
: which ( "name" -- )   \ the vocabularies that hold a word of this name
   parse-name dup 0= if 2drop exit then
   2dup type ." :" cr  0 which-of
   0= if 2 spaces ." in no vocabulary (a program such as gfx adds its words when it is loaded)" cr then ;
previous
internals definitions
defer help-for ( a n -- )   \ what help shows for a name: the manual, where there is one (ports/posix/help.fs)
:noname ( a n -- )   2drop lay-info0 execute ;
dup constant lay-help0   is help-for
forth definitions also internals also forth   \ forth first: internals leads to the older info
: info ( -- )   lay-info0 execute
   ." layers: the vocabularies   layers-all: every word   layers-base: standard words only" cr
   ['] help-for defer@ lay-help0 <> if ." help NAME: what the manual says of a word   help topics: its chapters" cr then ;
: help ( "name" -- )   parse-name dup if help-for else 2drop info then ;
previous previous

internals definitions
\ the newest word of forth at the end of the boot: the tests look at forth from there
' forth >body @ value lay-boot-head
forth definitions
7 lay-link   \ on for the rest of the boot
only forth definitions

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

( Tests of the layers, common/layers.fs: forth holds the Forth 2012 standard and a few )
( more words, the rest is in lugforth, shell and apps. Loaded where layers is defined. )

also internals
\ The names, counted strings one after the other, up to }names (they may span lines).
create lt-std 6000 allot   variable lt-std#   0 lt-std# !
: lt-names{ ( "name..." "}names" -- )
   begin parse-name dup 0= if 2drop refill 0= if exit then else
     2dup s" }names" str= if 2drop exit then
     dup lt-std lt-std# @ + c!  lt-std lt-std# @ + 1+ swap cmove
     lt-std lt-std# @ + c@ 1+ lt-std# +!
   then again ;

\ The Forth 2012 standard, every word set with its extensions (not all are implemented).
lt-names{
! # #> #s ' ( * */ */mod + +! +loop , - . ." / /mod 0< 0= 1+ 1- 2! 2* 2/ 2@ 2drop 2dup 2over 2swap
: ; < <# = > >body >in >number >r ?dup @ abort abort" abs accept align aligned allot and base begin
bl c! c, c@ cell+ cells char char+ chars constant count cr create decimal depth do does> drop dup
else emit environment? evaluate execute exit fill find fm/mod here hold i if immediate invert j key
leave literal loop lshift m* max min mod move negate or over postpone quit r> r@ recurse repeat rot
rshift s" s>d sign sm/rem source space spaces state swap then type u. u< um* um/mod unloop until
variable while word xor [ ['] [char] ]
.( .r 0<> 0> 2>r 2r> 2r@ :noname <> ?do action-of again buffer: c" case compile, defer defer!
defer@ endcase endof erase false hex holds is marker nip of pad parse parse-name pick refill
restore-input roll s\" save-input source-id to true tuck u.r u> unused value within [compile] \
blk block buffer flush load save-buffers update empty-buffers list scr thru
2constant 2literal 2variable d+ d- d. d.r d0< d0= d2* d2/ d< d= d>s dabs dmax dmin dnegate m*/ m+
2rot 2value du<
catch throw
at-xy key? page +field begin-structure cfield: ekey ekey>char ekey>fkey ekey? emit? end-structure
field: ms time&date
bin close-file create-file delete-file file-position file-size include-file included open-file r/o
r/w read-file read-line reposition-file resize-file w/o write-file write-line file-status flush-file
include rename-file require required system
>float d>f f! f* f+ f- f/ f0< f0= f< f>d f@ falign faligned fconstant fdepth fdrop fdup fliteral
float+ floats floor fmax fmin fnegate fover frot fround fswap fvariable represent df! df@ dfalign
dfaligned dffield: dfloat+ dfloats f** f. f>s fabs facos facosh falog fasin fasinh fatan fatan2
fatanh fcos fcosh fe. fexp fexpm1 ffield: fln flnp1 flog fs. fsin fsincos fsinh fsqrt ftan ftanh
ftrunc fvalue f~ precision s>f set-precision sf! sf@ sfalign sfaligned sffield: sfloat+ sfloats
(local) locals| {:
allocate free resize
.s ? dump see words ;code ahead assembler bye code cs-pick cs-roll editor forget n>r name>compile
name>interpret name>string nr> synonym traverse-wordlist [defined] [else] [if] [then] [undefined]
definitions forth-wordlist get-current get-order search-wordlist set-current set-order wordlist
also forth only order previous
-trailing /string blank cmove cmove> compare search sliteral replaces substitute unescape
}names
lt-std# @ constant lt-std-end
\ The words of forth that are not standard: the help, and the way to the layers.
lt-names{ info help needs layers layers-all layers-base without words-all words-of which lugforth shell apps }names

: lt-upper ( c -- c ) dup [char] a [char] z 1+ within if 32 - then ;
: lt-same? { a n b m -- f }
   n m <> if 0 exit then
   n 0 ?do a i + c@ lt-upper b i + c@ lt-upper <> if 0 unloop exit then loop -1 ;
: lt-listed? { a n -- f }   \ in one of the two lists
   0 begin dup lt-std# @ < while
     dup lt-std + count a n lt-same? if drop -1 exit then
     dup lt-std + c@ 1+ +
   repeat drop 0 ;

\ Every name of forth itself (its words, and the builtins of its fork) is listed.
variable lt-bad
: lt-check ( a n -- ) dup 0= if 2drop exit then   \ a :noname of the boot
   2dup lt-listed? if 2drop exit then ." not standard, in forth: " type cr 1 lt-bad +! ;
: lt-check-builtins ( voc -- )
   >r 'builtins begin dup >link while dup >params r@ = if dup >name lt-check then 3 cells + repeat drop rdrop ;
: lt-check-forth ( -- )
   lay-boot-head begin dup nonvoc? while   \ the words of the boot, not those of the tests
     dup >flags BUILTIN_FORK and if dup cell+ @ lt-check-builtins else dup >name lt-check then
     >link
   repeat drop ;
: test-layers-base-is-standard   0 lt-bad !  lt-check-forth  lt-bad @ 0 =assert ;

\ Every standard word that exists is found with the layers off.
: lt-found ( a n -- f ) (find) 0<> ;
: lt-each-std ( xt -- )   \ xt ( a n -- )
   >r 0 begin dup lt-std-end < while
     dup lt-std + count r@ execute  dup lt-std + c@ 1+ +
   repeat drop rdrop ;
variable lt-off
: lt-std-off ( a n -- )   2dup lt-found if  layers-base  2dup lt-found 0= if ." not found when layers-base: " 2dup type cr 1 lt-off +! then  layers-all  then 2drop ;
: test-layers-standard-when-minimal   0 lt-off !  ['] lt-std-off lt-each-std  lt-off @ 0 =assert ;

: lt-minimal-finds ( a n -- f )   layers-base lt-found layers-all ;
: test-layers-minimal
   s" ls" lt-minimal-finds 0= assert   s\" z\"" lt-minimal-finds 0= assert
   s" ed" lt-minimal-finds 0= assert   s" posix" lt-minimal-finds 0= assert
   s" dup" lt-minimal-finds assert   s" layers-all" lt-minimal-finds assert
   s" ls" lt-found assert   s\" z\"" lt-found assert   s" SP@" lt-found assert ;

: test-layers-ui   \ the loader of the window words is in apps (posix, not on every system)
   s" ui" lt-found if s" ui" lt-minimal-finds 0= assert then ;

: test-layers-also
   layers-base  also shell  s" ls" lt-found  s" posix" lt-found  previous  layers-all
   0= assert  assert ;

: test-layers-order-standard   \ layers-all or not, the search order is that of the standard
   get-order  only forth get-order 1 =assert forth-wordlist =assert
   layers-base get-order 1 =assert forth-wordlist =assert layers-all  set-order ;

\ A file, or a loader, sees every layer; after it, the layers are off again.
: lt-ls? ( -- f ) s" ls" (find) 0<> ;
: lt-in-file ( -- f ) ['] lt-ls? with-layers ;
: test-layers-with-layers
   layers-base  lt-in-file  layers-on  s" ls" lt-found  layers-all
   0= assert  0= assert  assert ;
: lt-says-full ( -- ) s" layers-all" evaluate ;
: test-layers-file-says-full   \ a file that says layers-all keeps them on
   layers-base  ['] lt-says-full with-layers  layers-on  layers-all  -1 =assert ;

: test-layers-sealed   \ alone, a layer holds only its own words
   layers-base  also apps  s" ls" lt-found  previous  layers-all  0= assert ;

: test-layers-without
   layers-all  s" without shell" evaluate  s" ls" lt-found  s" posix" lt-found  layers-all
   -1 =assert  0= assert ;

only forth definitions

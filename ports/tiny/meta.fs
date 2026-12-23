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

\ The metacompiler of lugforth-tiny: makes the memory image from kernel.fs.
\ ANS Forth, 64-bit cells (lugforth, lugforth-mini, gforth):
\     lugforth ports/tiny/meta.fs
\ It reads kernel.fs and writes the image; the names below are set by the caller
\ or default to the paths from the root of the repository.

1048576 constant tsize
create image 65536 allot   image 65536 0 fill
variable there   32 there !          \ 0-31: unused, SP, RP, the start thread
variable tlatest  0 tlatest !
create source-text 65536 allot
variable #text   variable at
variable pending

: t!    ( x a -- ) image +  8 0 do  over 255 and  over i + c!  swap 8 rshift swap  loop  2drop ;
: t@    ( a -- x ) image +  0  8 0 do  8 lshift  over 7 i - + c@ or  loop  nip ;
: tc!   image + c! ;
: tc@   image + c@ ;
: t,    there @ t!  8 there +! ;
: tc,   there @ tc!  1 there +! ;
: talign   there @ 7 + -8 and there ! ;

\ ---- reading the source ----
: more   at @ #text @ < ;
: ch     source-text at @ + c@ ;
: token  ( -- a n )  \ n is 0 at the end
   begin more if ch 33 < else false then while 1 at +! repeat
   source-text at @ +  0
   begin more if ch 32 > else false then while 1+ 1 at +! repeat ;
: skip-line   begin more if ch 10 <> else false then while 1 at +! repeat ;
: skip-paren  begin more if ch [char] ) <> else false then while 1 at +! repeat  1 at +! ;

\ ---- the headers of the image ----
2variable name$
: header  ( a n -- )
   talign  there @ >r  tlatest @ t,  dup tc,
   0 ?do dup i + c@ tc, loop drop
   talign  r> tlatest ! ;
: xt-of   dup 8 + tc@ 63 and + 16 + -8 and ;
: tfind   ( a n -- xt -1 | a n 0 )
   name$ 2!  tlatest @
   begin dup while
      dup 8 + tc@ 63 and  over 9 + image +  swap
      name$ 2@ compare 0= if xt-of -1 exit then
      t@
   repeat  name$ 2@ rot ;
: t'      ( "name" -- ) tfind 0= if type ." ?" cr abort then ;
: [t]     ( a n -- ) t' t, ;

\ ---- numbers: decimal or $hex, with a sign ----
variable neg
: number?  ( a n -- x -1 | 0 )
   base @ >r  decimal
   over c@ [char] $ = if hex 1 /string then
   false neg !  dup if over c@ [char] - = if true neg ! 1 /string then then
   dup 0= if 2drop false r> base ! exit then
   0 0 2swap >number nip if 2drop false else drop neg @ if negate then true then
   r> base ! ;

\ ---- compiling ----
variable compiling
: lit,        s" lit" [t] ;
: tliteral    lit, t, ;
: mark        there @  0 t, ;                    ( -- orig )  \ a hole for an offset
: resolve     there @ over - swap t! ;           ( orig -- )  \ to here, from the hole
: back        there @ - t, ;                     ( dest -- )
: word=       ( a n b m -- a n f )  2over compare 0= ;
: ?immediate  at @ >r  token s" immediate" compare 0= if
                 tlatest @ 8 + dup tc@ 128 or swap tc!  r> drop
              else r> at ! then ;
: data-word   ( bytes -- )   \ [0][lit][address][exit][data]
   token header  0 t,  lit,  there @ 16 + t,  s" exit" [t]
   there @ + 7 + -8 and there ! ;

: compile-token  ( a n -- )
   s" ;" word=      if 2drop s" exit" [t] false compiling ! ?immediate exit then
   s" if" word=     if 2drop s" 0branch" [t] mark exit then
   s" else" word=   if 2drop s" branch" [t] mark swap resolve exit then
   s" then" word=   if 2drop resolve exit then
   s" begin" word=  if 2drop there @ exit then
   s" while" word=  if 2drop s" 0branch" [t] mark swap exit then
   s" repeat" word= if 2drop s" branch" [t] back resolve exit then
   s" until" word=  if 2drop s" 0branch" [t] back exit then
   s" again" word=  if 2drop s" branch" [t] back exit then
   s" [']" word=    if 2drop lit, token t' t, exit then
   s" [char]" word= if 2drop token drop c@ tliteral exit then
   s" (slot)" word= if 2drop lit, there @ 16 + t, s" !" [t] s" noop" [t] exit then
   tfind if t, exit then
   2dup number? if nip nip tliteral exit then
   type ." ?" cr abort ;

: interpret-token  ( a n -- )
   s" \" word=        if 2drop skip-line exit then
   s" (" word=        if 2drop skip-paren exit then
   s" :" word=        if 2drop token header 0 t, true compiling ! exit then
   s" code" word=     if 2drop token header token number? drop t, exit then
   s" variable" word= if 2drop 8 data-word exit then
   s" buffer" word=   if 2drop pending @ data-word exit then
   2dup number? if pending ! 2drop exit then
   type ." ?" cr abort ;

: compile-source
   begin token dup while
      compiling @ if
         s" \" word= if 2drop skip-line else s" (" word= if 2drop skip-paren else compile-token then then
      else interpret-token then
   repeat 2drop ;

\ ---- the image ----
: data-of   t' 32 + ;       ( a n -- a )
: finish
   talign  there @ 24 t!  s" quit" [t]
   tsize 65536 - 8 t!    tsize 8 - 16 t!
   tsize 65536 - s" s0" data-of t!
   10 s" base" data-of t!
   tlatest @ s" latest" data-of t!
   there @ s" dp" data-of t! ;

: read-source  ( a n -- )
   r/o open-file throw >r
   source-text 65536 r@ read-file throw #text !  0 at !
   r> close-file throw ;
: write-image  ( a n -- )
   w/o bin create-file throw >r
   image there @ r@ write-file throw
   r> close-file throw ;

s" ports/tiny/kernel.fs" read-source
compile-source
finish
s" out/tiny/tiny.img" write-image
.( out/tiny/tiny.img: ) there @ . .( bytes) cr
bye

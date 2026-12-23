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

\ Part of the gforth layer (read last by ports/gforth/lugforth.fs): words that gforth has too, made as
\ lugforth has them. Read after the other parts, which use gforth's own.

\ `to` on a setting of sdl2.fs (`3000 setting beep-volume`: a word made with create ... does> !): executing it
\ stores; gforth's own `to` only knows values and is kept for them (and for the locals)
: to-c ( -- )   postpone to ; immediate
: to-i ( "name" -- )   ['] to execute ;
: setting-code ( -- a|0 )   \ the does> code of the settings of sdl2.fs, once it is loaded (wave is one)
   s" wave" find-name dup if name>interpret >does-code then ;
: setting? ( nt -- f )   name>interpret >does-code  setting-code  dup 0<> >r  =  r> and ;
: to ( "name" -- )
   >in @ >r  parse-name find-name dup if dup setting? if
      name>interpret  r> drop  state @ if compile, else execute then exit
   then then
   drop  r> >in !  state @ if postpone to-c else to-i then ; immediate

\ ---- if, do, begin... outside a definition, as lugforth allows (common/interpret_control.fs) ----
\ An opener typed while interpreting starts a nameless definition; the closer that ends the outermost
\ structure ends it and runs it. The values on the stack before stay there for it. A parsing word in it
\ (char) parses when it runs: write [char].
0 value ic-on   0 value ic-depth
: ic-semi ( -- )   postpone ; ;
: ic-open ( -- )   state @ 0= if  :noname  -1 to ic-on  0 to ic-depth  then  ic-on if ic-depth 1+ to ic-depth then ;
: ic-close ( -- )   ic-on if  ic-depth 1- to ic-depth  ic-depth 0= if  0 to ic-on  ic-semi execute  then then ;
: if   ic-open postpone if ; immediate
: do   ic-open postpone do ; immediate
: ?do   ic-open postpone ?do ; immediate
: begin   ic-open postpone begin ; immediate
: case   ic-open postpone case ; immediate
: then   postpone then ic-close ; immediate
: loop   postpone loop ic-close ; immediate
: +loop   postpone +loop ic-close ; immediate
: repeat   postpone repeat ic-close ; immediate
: until   postpone until ic-close ; immediate
: again   postpone again ic-close ; immediate
: endcase   postpone endcase ic-close ; immediate

\ ---- Words of the same name that lugforth defines its own way ----
: >name ( xt -- a n )   >name dup if name>string else 0 then ;
' read-dir constant std-read-dir
create rd-buf 256 allot
: read-dir ( dh -- a n )   \ the next name of the folder, 0 at the end
   >r rd-buf 256 r> std-read-dir execute throw  if rd-buf swap else drop rd-buf 0 then ;
' key  defer key  is key   \ a defer as in lugforth (key? type emit are already deferred in gforth)
defer terminate ( n -- )   ' (bye) is terminate   \ a defer, as common/io.fs: a program may take it over

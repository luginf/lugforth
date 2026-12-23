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

\ The words of ANS beyond core: core ext, exceptions, strings, tools. Read after
\ core.fs. gen.fs makes out/tiny/ans.fs from the words that lugforth already
\ says in Forth and from this file.

\ ---- core ext ----
: pick      1+ cells sp@ + @ ;          \ the data stack grows down here
: roll      dup 0= if drop exit then  swap >r 1- recurse r> swap ;
: case      0 ; immediate
: of        ['] over , ['] = ,  postpone if  ['] drop , ; immediate
: endof     postpone else  swap 1+ ; immediate
: endcase   ['] drop ,  begin dup while 1- swap postpone then repeat drop ; immediate
: value     constant ;
: (value)   ' 16 + ;                    \ [0] [lit] [value] [exit]
: to        (value)  state @ if lit, , ['] ! , else ! then ; immediate
: +to       (value)  state @ if lit, , ['] +! , else +! then ; immediate
: defer     create ['] noop , does> @ execute ;
: is        ' >body  state @ if lit, , ['] ! , else ! then ; immediate
variable anon                           \ the xt of the :noname being compiled, or 0
: :noname   here  dup anon !  0 ,  -1 state ! ;
: :         0 anon !  : ;
: recurse   anon @ dup if , else drop latest @ xt-of , then ; immediate
: marker    here  latest @  create , ,  does> dup @ latest !  cell+ @ dp ! ;
: (c")      r> dup dup c@ + 1+ aligned >r ;
: c"        34 parse  state @ if ['] (c") , s,
            else >r spad 1+ r@ cmove  r> spad c!  spad then ; immediate
: unused    s0 @ here - 4096 - ;

\ ---- exceptions ----
\ ! at 8 sets the data stack pointer, at 16 the return stack pointer
variable handler
: catch     src @ >r  #src @ >r  >in @ >r  sp@ >r  handler @ >r  rp@ handler !
            execute  r> handler !  r> drop  r> drop  r> drop  r> drop  0 ;
: throw     dup 0= if drop exit then
            handler @ 0= if ." throw " . cr abort then
            handler @ 16 !  r> handler !  r> swap >r  8 !  drop r>
            r> >in !  r> #src !  r> src ! ;
: abort     -1 throw ;                  \ what is compiled from now on can be caught
: (abort")  rot if type cr -2 throw else 2drop then ;
: abort"    postpone s"  ['] (abort") , ; immediate

\ ---- strings ----
: sliteral  ['] (s") , s, ; immediate
variable s1   variable n1c   variable s2   variable n2c   variable ix
: compare   ( a1 n1 a2 n2 -- -1|0|1 )
   n2c !  s2 !  n1c !  s1 !  0 ix !
   begin ix @ n1c @ < ix @ n2c @ < and if ix @ s1 @ + c@  ix @ s2 @ + c@ = else 0 then
   while 1 ix +! repeat
   ix @ n1c @ <  ix @ n2c @ <  and
   if ix @ s1 @ + c@  ix @ s2 @ + c@ < if -1 else 1 then
   else n1c @ n2c @ < if -1 else n2c @ n1c @ < if 1 else 0 then then then ;
variable h1   variable hn
: search    ( a1 n1 a2 n2 -- a3 n3 f )
   n2c !  s2 !  hn !  h1 !
   h1 @ hn @
   begin dup n2c @ < 0= while
      over n2c @ s2 @ n2c @ compare 0= if -1 exit then
      1 /string
   repeat
   2drop h1 @ hn @ 0 ;

\ ---- tools ----
variable srcid
: source-id srcid @ ;
: evaluate  srcid @ >r  -1 srcid !  evaluate  r> srcid ! ;
: ahead     ['] branch , here 0 , ; immediate
: cs-pick   pick ;
: cs-roll   roll ;
variable nest
: [then]    ; immediate
variable [if]-xt   variable [else]-xt
: (skip)    ( xt -- )
   dup [if]-xt @ = if 1 nest +! then
   dup ['] [then] = if -1 nest +! then
   [else]-xt @ = nest @ 1 = and if 0 nest ! then ;
: [else]    1 nest !
            begin nest @ while
               parse-name dup if (find) if (skip) else 2drop then else 2drop refill then
            repeat ; immediate
: [if]      0= if postpone [else] then ; immediate
' [if] [if]-xt !   ' [else] [else]-xt !
: [defined]    parse-name (find) dup if nip else drop 2drop 0 then  0= 0= ; immediate
: [undefined]  postpone [defined] 0= ; immediate
: .s        60 emit depth 0 .r 62 emit space
            depth begin dup 0> while dup pick . 1- repeat drop ;
: name-of   ( header -- a n )  8 + dup 1+ swap c@ 63 and ;
: words     latest @  begin dup while
               dup 8 + c@ 64 and 0= if dup name-of type space then  @
            repeat drop cr ;
\ the name of a code field, or 0 0
: >name     ( xt -- a n )  latest @  begin dup while
               2dup xt-of = if nip name-of exit then  @
            repeat nip 0 ;
variable seen
: see.name  ( xt -- )  >name dup if type space else 2drop ." ? " then ;
: see-item  ( a -- a' )
   dup @  dup ['] lit = if drop cell+ dup @ . cell+ exit then
   dup ['] branch = over ['] 0branch = or if
      see.name cell+ dup @ 2dup + seen @ max seen !  . cell+ exit then
   dup ['] (s") = if see.name cell+ dup 1+ over c@ type 34 emit space
      dup c@ 1+ + aligned exit then
   see.name cell+ ;
: see       ' dup @ if ." primitive " @ . cr exit then
   ." : " dup see.name  0 seen !  cell+
   begin dup @ ['] exit = over seen @ < 0= and 0= while see-item repeat
   drop ." ;" cr ;

\ Copyright 2021 Bradley D. Nelson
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

( Words built after boot )

( For tests and asserts )
: assert ( f -- ) 0= throw ;

( Print spaces )
: spaces ( n -- ) 0 max for aft space then next ;

internals definitions

( Temporary for platforms without CALLCODE )
DEFINED? CALLCODE 0= [IF]
  create CALLCODE
[THEN]

( Safe memory access, i.e. aligned )
cell 1- constant cell-mask
: cell-base ( a -- a ) cell-mask invert and ;
: cell-shift ( a -- a ) cell-mask and 8 * ;
: ca@ ( a -- n ) dup cell-base @ swap cell-shift rshift 255 and ;

( Print address line leaving room )
: dump-line ( a -- a ) cr 0 <# #s #> 20 over - >r type r> spaces ;

( Semi-dangerous word to trim down the system heap )
DEFINED? realloc [IF]
: relinquish ( n -- ) negate 'heap-size +! 'heap-start @ 'heap-size @ realloc drop ;
[THEN]

forth definitions internals

( Examine Memory )
: dump ( a n -- )
   over 15 and if over dump-line over 15 and 3 * spaces then
   for aft
     dup 15 and 0= if dup dump-line then
     dup ca@ 0 <# # #s #> type space 1+
   then next drop cr ;

( Remove from Dictionary )
: forget ( "name" ) ' dup >link current @ !  >name drop here - allot ;

internals definitions
1 constant IMMEDIATE_MARK
2 constant SMUDGE
4 constant BUILTIN_FORK
16 constant NONAMED
32 constant +TAB
64 constant -TAB
128 constant ARGS_MARK
: mem= ( a a n -- f)
   for aft 2dup c@ swap c@ <> if 2drop rdrop 0 exit then 1+ swap 1+ then next 2drop -1 ;
forth definitions also internals
: :noname ( -- xt ) 0 , current @ @ , NONAMED SMUDGE or ,
                    here dup current @ ! ['] mem= @ , postpone ] ;
: str= ( a n a n -- f) >r swap r@ <> if rdrop 2drop 0 exit then r> mem= ;
: startswith? ( a n a n -- f ) >r swap r@ < if rdrop 2drop 0 exit then r> mem= ;
: .s   ." <" depth n. ." > " raw.s cr ;
only forth definitions

( Tweak indent on branches )
internals internalized definitions

: flags'or! ( n -- ) ' >flags& dup >r c@ or r> c! ;
+TAB flags'or! BEGIN
-TAB flags'or! AGAIN
-TAB flags'or! UNTIL
+TAB flags'or! AHEAD
-TAB flags'or! THEN
+TAB flags'or! IF
+TAB -TAB or flags'or! ELSE
+TAB -TAB or flags'or! WHILE
-TAB flags'or! REPEAT
+TAB flags'or! AFT
+TAB flags'or! FOR
-TAB flags'or! NEXT
+TAB flags'or! DO
ARGS_MARK +TAB or flags'or! ?DO
ARGS_MARK -TAB or flags'or! +LOOP
ARGS_MARK -TAB or flags'or! LOOP
ARGS_MARK flags'or! LEAVE

forth definitions 

( Definitions building to SEE and ORDER )
internals definitions
variable indent
: see. ( xt -- ) >name type space ;
: icr   cr indent @ 0 max 4* spaces ;
: indent+! ( n -- ) indent +! icr ;
\ True when x is the xt of a word: of a vocabulary, or a builtin of C.
: known-xt? ( x -- f )
   >r last-vocabulary @ begin dup while
     dup >body @ begin dup while dup r@ = if 2drop rdrop -1 exit then >link repeat drop
     >body 2 cells + @
   repeat drop
   'builtins begin dup >link while dup r@ = if drop rdrop -1 exit then 3 cells + repeat drop
   rdrop 0 ;
\ What postpone compiles for a word that is not immediate: the xt as a literal, then ,
: postponed? ( a -- f ) dup cell+ @ ['] , = if @ known-xt? else drop 0 then ;
\ A loader keeps its source as a string and gives it to evaluate: a address, n
\ length, then evaluate or ['] evaluate. a points at the first literal.
: loader-text? ( a -- f )
   dup cell+ @ ['] DOLIT <> if drop 0 exit then
   3 cells + dup @ ['] evaluate = if drop -1 exit then
   dup @ ['] DOLIT <> if drop 0 exit then
   cell+ @ ['] evaluate = ;
12 constant text-lines
: first-lines ( a n -- )   \ the first lines of a text, and how many there are
   0 >r  over + swap ( end a )
   begin 2dup > while
     r@ text-lines < if dup c@ emit then
     dup c@ nl = if r> 1+ >r then
     1+
   repeat 2drop
   r@ text-lines > if ." ... " then r> ." | ( " . ." lines ) " ;
: see-one ( xt -- xt+1 )
   dup cell+ swap @
   dup ['] DOLIT = if drop
                     dup loader-text? if ." r| " dup @ over 2 cells + @ first-lines icr 3 cells + exit then
                     dup postponed? if ." POSTPONE " dup @ see. 2 cells + exit then
                     dup @ known-xt? if ." ['] " dup @ see. cell+ exit then
                      dup @ . cell+ exit then
   dup ['] DOSET = if drop ." TO " dup @ cell - see. cell+ icr exit then
   dup ['] DOFLIT = if drop dup sf@ <# [char] e hold #fs #> type space cell+ exit then
   dup ['] $@ = if drop ['] s" see.
                   dup @ dup >r >r dup cell+ r> type cell+ r> 1+ aligned +
                   [char] " emit space exit then
   dup ['] DOES> = if icr then
   dup >flags -TAB AND if -1 indent+! then
   dup see.
   dup >flags +TAB AND if
     1 indent+!
   else
     dup >flags -TAB AND if icr then
   then
   dup ['] ! = if icr then
   dup ['] +! = if icr then
   dup  @ ['] BRANCH @ =
   over @ ['] 0BRANCH @ = or
   over @ ['] DONEXT @ = or
   over >flags ARGS_MARK and or
       if swap cell+ swap then
   drop
;
: see-loop   dup >body swap >params 1- cells over +
             begin 2dup < while swap see-one swap repeat 2drop ;
: ?see-flags   >flags IMMEDIATE_MARK and if ." IMMEDIATE " then ;
\ The builtin of C whose code field a word of the dictionary has, made by
\ opcode-as as DO from (DO), or by create as BEGIN from NOP: 0 if none.
: opcode-of ( xt -- xt' | 0 )
  @ >r 'builtins begin dup >link while
    dup @ r@ = if rdrop exit then 3 cells +
  repeat drop rdrop 0 ;

: nonvoc? ( xt -- f )
  dup 0= if exit then dup >name nip swap >flags NONAMED BUILTIN_FORK or and or ;
: >vocnext ( xt -- xt ) >body 2 cells + @ ;
( ---- Vocabularies and the other DOES> words ---- )
: voc? ( xt -- f )
   >r last-vocabulary @ begin dup while
     dup r@ = if drop rdrop -1 exit then >body 2 cells + @
   repeat drop rdrop 0 ;
: fork-size ( voc -- n )   \ the primitives of C that are in this vocabulary
   >r 0 'builtins begin dup >link while
     dup >params r@ = if swap 1+ swap then 3 cells +
   repeat drop rdrop ;
: voc-size ( xt -- n )   \ the words of this vocabulary, not those of the one it chains to
   0 swap >body @ begin dup nonvoc? while
     dup >flags BUILTIN_FORK and if dup cell+ @ fork-size rot + swap
     else swap 1+ swap then
     >link
   repeat drop ;
: colon-holding? ( a xt -- f )   \ is a inside the body of this colon definition
   dup @ ['] see-loop @ <> if 2drop 0 exit then
   2dup >body < if 2drop 0 exit then
   dup >body swap >params cells + < ;
: definer ( a -- xt | 0 )   \ the colon definition that holds this address
   last-vocabulary @ begin dup while
     dup >body @ begin dup nonvoc? while
       dup >flags BUILTIN_FORK and 0= if
         >r over r@ colon-holding? if drop drop r> exit then r>
       then >link
     repeat drop
     >body 2 cells + @
   repeat nip ;
variable 'see-does      \ a port: ( xt -- f ) true when it has said what xt is
variable 'see-builtin   \ a port: ( xt -- ) says what a primitive is
: see-code ( a end -- )   begin 2dup < while swap see-one swap repeat 2drop ;
: see-does ( xt -- )
   dup voc? if
     ." Vocabulary " dup see. ." of " dup voc-size . ." words:  also " >name type ."  words" cr exit
   then
   'see-does @ if dup 'see-does @ execute if drop exit then then
   dup cell+ @ definer
   dup 0= if drop ." DOES> word: " see. cr exit then
   over see. ." was made by " dup see. ." and runs the code after its does> :"
   1 indent ! icr
   dup >body swap >params 1- cells +   ( xt end-of-definer )
   swap cell+ @ swap see-code
   0 indent ! cr ;
: say-builtin ( xt -- )
   'see-builtin @ if 'see-builtin @ execute else ." Built-in: " see. cr then ;
: builtin-xt? ( xt -- f )   \ is it a primitive of the table of C
   >r 'builtins begin dup >link while dup r@ = if drop rdrop -1 exit then 3 cells + repeat
   drop rdrop 0 ;
: see-xt ( xt -- )
  dup @ ['] see-loop @ = if
    ['] : see.  dup see.
    1 indent ! icr
    dup see-loop
    -1 indent+! ['] ; see.
    ?see-flags cr
    exit
  then
  dup >flags BUILTIN_FORK and if ." Built-in-fork: " see. exit then
  dup builtin-xt? if say-builtin exit then
  dup @ ['] input-buffer @ = if ." CREATE/VARIABLE: " see. cr exit then
  dup @ ['] SMUDGE @ = if ." Constant or value " dup see. ." = " execute . cr exit then
  dup @ ['] callcode @ = if ." Code: " see. cr exit then
  dup @ ['] forth @ = if see-does exit then   \ before >params: 0 on the latest word
  dup @ ['] DOVAR @ = if ." Variable " dup see. ." = " execute @ . cr exit then
  dup opcode-of ?dup if ." C code: " swap see. ." runs the opcode " see. cr exit then
  dup >params 0= if say-builtin exit then
  ." Unsupported: " see. cr ;

: see-vocabulary ( voc )
  @ begin dup nonvoc? while dup see-xt >link repeat drop cr ;
: see-all
  last-vocabulary @ begin dup while
    ." VOCABULARY " dup see. cr ." ------------------------" cr
    dup >body see-vocabulary
    >vocnext
  repeat drop cr ;
: voclist-from ( voc -- ) begin dup while dup see. cr >vocnext repeat drop ;
: voclist   last-vocabulary @ voclist-from ;
: voc. ( voc -- ) 2 cells - see. ;
: vocs. ( voc -- ) dup voc. @ begin dup while
    dup nonvoc? 0= if dup >flags 2 and 0= if ." >> " dup 2 cells - voc. then then   \ 2: a layer, see layers.fs
    >link
  repeat drop cr ;

( Words to measure size of things )
: size-vocabulary ( voc )
  @ begin dup nonvoc? while
    dup >params . dup >size . dup . dup see. cr >link
  repeat drop ;
: size-all
  last-vocabulary @ begin dup while
    0 . 0 . 0 . dup see. cr
    dup >body size-vocabulary
    >vocnext
  repeat drop cr ;

forth definitions also internals
: see   ' see-xt ;
: order   context begin dup @ while dup @ vocs. cell+ repeat drop ;
only forth definitions

( List words in Dictionary / Vocabulary )
internals definitions
70 value line-width
0 value line-pos
: onlines ( xt -- xt )
   line-pos line-width > if cr 0 to line-pos then
   dup >name nip 1+ line-pos + to line-pos ;
: up-char ( c -- c ) dup [char] a >= over [char] z <= and if 32 - then ;
: iname= ( a n b m -- f )   \ the same name, case ignored
  rot over <> if drop 2drop 0 exit then
  0 ?do over i + c@ up-char over i + c@ up-char <> if 2drop 0 unloop exit then loop 2drop -1 ;
\ True when a word of the list, from head up to stop, is named a n: a newer word hides it.
0 value sh-a   0 value sh-n
: shadowed? ( a n stop head -- f )
  >r >r to sh-n to sh-a r> r>
  begin 2dup <> while
    dup >flags BUILTIN_FORK and 0= if dup >name sh-a sh-n iname= if 2drop -1 exit then then
    >link
  repeat 2drop 0 ;
0 value words-head   0 value words-fork
: vins. ( fork -- )   \ the builtins of the fork, but those that a word of the list hides
  dup to words-fork  cell+ @ >r 'builtins begin dup >link while
    dup >params r@ = if dup >name words-fork words-head shadowed? 0= if dup onlines see. then then
    3 cells +
  repeat drop rdrop ;
: ?ins. ( xt -- xt ) dup >flags BUILTIN_FORK and if dup vins. then ;
forth definitions also internals
: vlist   0 to line-pos context @ @ dup to words-head
          begin dup nonvoc? while
            ?ins. dup >name nip if   \ a :noname has no name to show
              dup dup >r >name r> words-head shadowed? 0= if dup onlines see. then
            then
            >link
          repeat drop cr ;
\ The words of the first vocabulary of the search order, not those of the one it chains to.
: words   vlist ;
only forth definitions

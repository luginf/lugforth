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

\ What went wrong, and where: the text of a throw code and the words that were running.
\ throw unwinds the return stack, so its addresses are copied first, by note-throw (a hook of
\ throw, common/boot.fs). A fault (address 0, division by zero) never runs throw: there the
\ signal handler fills the same table (fault-trace, ports/posix/faults.h). A port with no such
\ table names the words for a throw only, and gives the text alone for a fault.

internals definitions

24 constant trace-max   \ TRACE_MAX of faults.h
\ the table: how many addresses, the code thrown, the addresses (the innermost first)
DEFINED? fault-trace 0= [IF] create fault-trace trace-max 2 + cells allot [THEN]
0 fault-trace !

: trace, ( x -- )   fault-trace @ 2 + cells fault-trace + !  1 fault-trace +! ;
: note-throw ( n -- )
   fault-trace cell+ !  0 fault-trace !
   rp@ begin dup handler @ cell+ > fault-trace @ trace-max < and while
     dup @ trace,  cell -
   repeat drop ;
' note-throw 'throw-hook !

: error-text ( n -- a n | 0 0 )
   case
     -3 of s" stack overflow" endof
     -4 of s" stack underflow" endof
     -5 of s" return stack overflow" endof
     -6 of s" return stack underflow" endof
     -8 of s" dictionary overflow" endof
     -9 of s" invalid memory address" endof
     -10 of s" division by zero" endof
     -11 of s" result out of range" endof
     -12 of s" argument type mismatch" endof
     -13 of s" undefined word" endof
     -14 of s" compile-only word" endof
     -16 of s" a name is missing" endof
     -21 of s" unsupported operation" endof
     -22 of s" control structure mismatch" endof
     -23 of s" address alignment" endof
     -24 of s" invalid numeric argument" endof
     -28 of s" interrupted" endof
     -36 of s" invalid file position" endof
     -37 of s" file error" endof
     -38 of s" file or library not found" endof
     -39 of s" unexpected end of file" endof
     -44 of s" floating-point stack overflow" endof
     -59 of s" out of memory" endof
     >r 0 0 r>
   endcase ;
: error-said? ( n -- f )   \ abort says nothing, abort" ?stack and notfound have already spoken
   dup -1 = over -2 = or over -4 = or swap -13 = or ;
: code. ( n -- )   base @ swap decimal str type base ! ;
DEFINED? posix [IF] also posix [THEN]
: .error ( n -- )
   dup error-said? if drop exit then
   dup error-text dup if type ."  (" code. ." )" exit then 2drop
   ." exception " dup code.
   \ the ior of a file word is the errno of the system
[ DEFINED? strerror ] [IF]
   dup 1 41 within if ."  (" dup strerror z>s type ." )" then
[THEN]
   drop ;
DEFINED? posix [IF] previous [THEN]

: in-voc? ( xt voc -- f )   \ is this word in the list of that vocabulary
   swap >r >body @ begin dup nonvoc? while
     dup r@ = if drop rdrop -1 exit then >link
   repeat drop rdrop 0 ;
: internal? ( xt -- f )   \ the words of the interpreter itself, of no use to the reader
   dup ['] throw =  over ['] catch = or  over ['] abort = or if drop -1 exit then
   dup ['] internals in-voc? swap ['] recognizers in-voc? or ;
: return-word ( x -- xt | 0 )   \ the word that x returns to; the return stack holds loop counters too
   dup cell-mask and over 'heap-start @ here within 0= or if drop 0 exit then
   dup cell - @ known-xt? 0= if drop 0 exit then
   cell - definer dup if dup internal? if drop 0 then then ;
: ?where ( -- )   ."  in ?" ;
: (.where) ( -- )
   0 0   \ a fault whose place was not found, only what called it: the first address is 0
   fault-trace @ if fault-trace 2 cells + @ 0= if ?where 2drop 0 1 then then
   fault-trace @ 0 ?do   ( last shown )
     fault-trace i 2 + cells + @ return-word
     dup 0= over 4 pick = or if drop else   \ a word that calls itself is named once
       over 0= if ."  in " else ."  < " then
       dup >name dup if type else 2drop ." :noname" then
       swap 1+ rot drop
       dup 8 = if ."  < ..." 2drop unloop exit then
     then
   loop 2drop ;
: .where ( n -- )   \ the words that were running at the throw n, the last one called first
   fault-trace cell+ @ = if ['] (.where) catch drop then  0 fault-trace ! ;

variable error-line   \ where the file being read failed, see evaluate-lines
variable error-told   \ include has already explained the -38 it throws
: .why ( n -- )
   dup -38 = error-told @ and if drop 0 error-told ! exit then
   dup error-said? 0= if ." : " then  dup .error  .where ;
' .why is explain-throw

forth definitions

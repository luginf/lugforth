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

( eval-copy: evaluate a string that is kept in the dictionary, safely. )
( The code of the console window, of ed and of writhdeck is a string evaluated when )
( asked. A copy is evaluated: the words compiled would overwrite the string while it )
( is read. The input state is saved and restored, a throw skips the restore. )
( 'tib, #tib and >in are in the internals vocabulary. )

also internals
\ Evaluates the string a n after copying it to the heap, then restores the input source. Used for code kept as a string that evaluating would overwrite (the code of ed, writhdeck and the console window).
: eval-copy ( a n -- )
  { a n }
  'tib @ #tib @ >in @ { t1 t2 t3 }
  n allocate throw { buf }
  a buf n cmove
  buf n ['] evaluate ['] with-layers catch { err }   \ every layer visible (common/layers.fs)
  t3 >in !  t2 #tib !  t1 'tib !
  buf free drop  err throw ;
previous

( The search order and the current vocabulary, kept while code that changes them runs: )
( the string of ed, of writhdeck, a file of lib/ loaded when a command asks for it. )
\ Copies the search order and the current vocabulary to the heap.
: order-save ( -- buf )
  get-order dup 2 + cells allocate throw
  2dup !  get-current over cell+ !
  swap 0 ?do  tuck i 2 + cells + !  loop ;
\ Gives back the search order and the current vocabulary of order-save, and frees its copy.
: order-restore ( buf -- )
  dup @ 0 ?do  dup dup @ i - 1+ cells + @ swap  loop
  dup @ swap  dup cell+ @ set-current  >r set-order  r> free drop ;
\ Runs xt; after it, even after a throw, the search order and current are as before.
: order-keep ( i*x xt -- j*x )   order-save >r  catch  r> order-restore  throw ;

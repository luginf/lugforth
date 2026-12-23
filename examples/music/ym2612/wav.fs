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

\ A writer of WAV files (16 bits, stereo), for the examples of this folder. Standard Forth.
\   ( a n rate ) wav-open       the file called a n, at that rate
\   ( left right ) wav-frame    one frame, 16 bits signed each
\   wav-close                   writes the last frames, then the header with the length

decimal
create wav-hdr 44 allot
variable wav-fid   variable wav-n   variable wav-fill   variable wav-rate
variable wh-frames   variable wh-rate
4096 constant wav-chunk
create wav-buf wav-chunk 4 * allot

: wav-w16! ( v addr -- )   over $ff and over c!  swap 8 rshift $ff and swap 1+ c! ;
: wav-w32! ( n addr -- )   2dup wav-w16!  swap 16 rshift swap 2 + wav-w16! ;
: wav-text! ( a n addr -- )   swap 0 ?do over i + c@ over i + c! loop 2drop ;
: wav-header ( frames rate -- )
   wh-rate !  wh-frames !
   s" RIFF" wav-hdr wav-text!   wh-frames @ 4 * 36 + wav-hdr 4 + wav-w32!
   s" WAVEfmt " wav-hdr 8 + wav-text!
   16 wav-hdr 16 + wav-w32!   1 wav-hdr 20 + wav-w16!   2 wav-hdr 22 + wav-w16!
   wh-rate @ wav-hdr 24 + wav-w32!   wh-rate @ 4 * wav-hdr 28 + wav-w32!
   4 wav-hdr 32 + wav-w16!   16 wav-hdr 34 + wav-w16!
   s" data" wav-hdr 36 + wav-text!   wh-frames @ 4 * wav-hdr 40 + wav-w32! ;
: wav-flush ( -- )
   wav-fill @ if wav-buf wav-fill @ 4 * wav-fid @ write-file throw  0 wav-fill ! then ;
: wav-open ( a n rate -- )
   wav-rate !  w/o create-file throw wav-fid !
   0 wav-n !  0 wav-fill !
   0 wav-rate @ wav-header   wav-hdr 44 wav-fid @ write-file throw ;
: wav-frame ( left right -- )
   wav-fill @ 4 * wav-buf + >r
   r@ 2 + wav-w16!  r> wav-w16!
   1 wav-fill +!  1 wav-n +!
   wav-fill @ wav-chunk = if wav-flush then ;
: wav-close ( -- )
   wav-flush
   wav-n @ wav-rate @ wav-header
   0 0 wav-fid @ reposition-file throw   wav-hdr 44 wav-fid @ write-file throw
   wav-fid @ close-file throw ;

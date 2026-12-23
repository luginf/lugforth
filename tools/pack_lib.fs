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

\ Packs the libraries of lib/ (the files named in lib/MANIFEST) into a zip that lib-needs reads
\ (ports/posix/lib_path.fs). Standard Forth only: the same file runs under lugforth,
\ lugforth-mini and gforth. Run it from the root of the source tree.
\
\   lugforth -e include tools/pack_lib.fs -e pack-lib lugforth-lib.zip bye
\   gforth tools/pack_lib.fs -e "pack-lib lugforth-lib.zip bye"
\
\ pack-lib FILE      writes FILE: the zip alone, to put beside lugforth as lugforth-lib.zip
\ pack-append FILE   adds the zip at the end of the existing FILE (lugforth-full):
\                      cp out/posix/lugforth lugforth-full   (cp keeps the executable bit)
\                      lugforth -e include tools/pack_lib.fs -e pack-append lugforth-full bye
\ The entries are stored (not deflated), dated 1980-01-01, and their offsets start at the
\ first byte of the zip, so the same bytes come out under any Forth. unzip -l reads the
\ appended zip too (it warns about the bytes before it).

decimal
hex 04034B50 constant zlsig   02014B50 constant zcsig   06054B50 constant zesig
EDB88320 constant zpoly   FFFFFFFF constant zmask   decimal
variable zf      \ the file being written
variable zpos    \ the bytes of the zip written so far
variable zn      \ the files in it
variable zcdn    \ the bytes of its central directory so far
variable zcdoff  variable zk   variable zbuf   variable zlen   variable zoff   variable zcrcv
variable zname#
create zhdr 64 allot
create zcd 16384 allot
create zline 256 allot
create zname 256 allot
create zpath 300 allot
create zcrct 256 cells allot

: le! ( n a k -- )   \ the k low bytes of n at a, the lowest first
   0 do over 255 and over c! 1+ swap 8 rshift swap loop 2drop ;
: zput ( a n -- )   dup zpos +!  zf @ write-file throw ;
: zcrc-init ( -- )
   256 0 do  i 8 0 do dup 1 and if 1 rshift zpoly xor else 1 rshift then loop  zcrct i cells + !  loop ;
: zcrc ( a n -- crc )
   zmask rot rot over + swap ?do
      dup i c@ xor 255 and cells zcrct + @  swap 8 rshift xor
   loop zmask xor ;
: zbase ( a n -- a2 n2 )   \ the name after the last /
   0 zk !  dup 0 ?do 2dup drop i + c@ [char] / = if i 1+ zk ! then loop  zk @ /string ;
: zslurp ( a n -- buf len )   \ the whole file in memory
   r/o bin open-file throw >r
   r@ file-size throw drop  dup 1+ allocate throw swap
   2dup r@ read-file throw drop
   r> close-file throw ;
: zlocal ( -- )   \ the header of the entry, with its name
   zlsig zhdr 4 le!   20 zhdr 4 + 2 le!   0 zhdr 6 + 2 le!   0 zhdr 8 + 2 le!   0 zhdr 10 + 2 le!
   33 zhdr 12 + 2 le!   zcrcv @ zhdr 14 + 4 le!   zlen @ zhdr 18 + 4 le!   zlen @ zhdr 22 + 4 le!
   zname# @ zhdr 26 + 2 le!   0 zhdr 28 + 2 le!
   zhdr 30 zput   zname zname# @ zput ;
: zcentral ( -- )   \ its record of the central directory
   zcd zcdn @ + >r
   zcsig r@ 4 le!   20 r@ 4 + 2 le!   20 r@ 6 + 2 le!   0 r@ 8 + 2 le!   0 r@ 10 + 2 le!
   0 r@ 12 + 2 le!   33 r@ 14 + 2 le!   zcrcv @ r@ 16 + 4 le!   zlen @ r@ 20 + 4 le!
   zlen @ r@ 24 + 4 le!   zname# @ r@ 28 + 2 le!   0 r@ 30 + 2 le!   0 r@ 32 + 2 le!
   0 r@ 34 + 2 le!   0 r@ 36 + 2 le!   0 r@ 38 + 4 le!   zoff @ r@ 42 + 4 le!
   zname r@ 46 + zname# @ cmove   zname# @ 46 + zcdn +!   r> drop ;
: zadd ( a n -- )   \ the file a n, stored in the zip under its own name
   2dup zbase dup zname# !  zname swap cmove
   zslurp zlen !  zbuf !
   zbuf @ zlen @ zcrc zcrcv !
   zpos @ zoff !
   zlocal   zbuf @ zlen @ zput   zcentral
   1 zn +!   zbuf @ free throw ;
: zlist ( -- )   \ every name of lib/MANIFEST
   s" lib/MANIFEST" r/o open-file throw >r
   begin zline 200 r@ read-line throw while
      dup 0> if
         zline c@ [char] # <> if
            s" lib/" zpath swap cmove
            zline zpath 4 + 2 pick cmove
            zpath 4 + over + 0 swap c!
            zpath over 4 + zadd
         then
      then drop
   repeat drop
   r> close-file throw ;
: zfinish ( -- )   \ the central directory, then the end record
   zpos @ zcdoff !   zcd zcdn @ zput
   zesig zhdr 4 le!   0 zhdr 4 + 2 le!   0 zhdr 6 + 2 le!   zn @ zhdr 8 + 2 le!   zn @ zhdr 10 + 2 le!
   zcdn @ zhdr 12 + 4 le!   zcdoff @ zhdr 16 + 4 le!   0 zhdr 20 + 2 le!   zhdr 22 zput ;
: zwrite ( fid -- )   \ the zip, from here to the end of the file
   zf !  0 zpos !  0 zn !  0 zcdn !  zcrc-init  zlist  zfinish ;
: zreport ( -- ) ." packed " zn @ . ." files, " zpos @ . ." bytes" cr ;

: pack-lib ( "file" -- )
   parse-name w/o bin create-file throw  dup zwrite  close-file throw  zreport ;
: pack-append ( "file" -- )
   parse-name r/w bin open-file throw
   dup dup file-size throw rot reposition-file throw
   dup zwrite  close-file throw  zreport ;

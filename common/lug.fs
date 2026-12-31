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

( The zip of a .lug container, read and written: stored or deflated entries. lug-get, lug-put,
  lug-del and lug-list are what common/vfs.fs calls. ports/posix/lib_path.fs reads lugforth-lib.zip
  with the same words. Needs vfs.fs and the files words; no call of the system. )

internals definitions

2variable lib-wanted

\ ---- inflate (RFC 1951, after puff.c by Mark Adler): a zip made by zip(1) is deflated
create iz-lenc 304 cells allot   create iz-distc 46 cells allot   create iz-hcl 35 cells allot
create iz-lens 320 cells allot   create iz-offs 16 cells allot
variable iz-in   variable iz-out   variable iz-bb   variable iz-bc   variable iz-len
variable iz-code   variable iz-first   variable iz-idx   variable iz-h   variable iz-ls
variable iz-n   variable iz-lc   variable iz-dc   variable iz-nl   variable iz-nd   variable iz-i
variable iz-nc
create iz-lbase 3 , 4 , 5 , 6 , 7 , 8 , 9 , 10 , 11 , 13 , 15 , 17 , 19 , 23 , 27 , 31 ,
   35 , 43 , 51 , 59 , 67 , 83 , 99 , 115 , 131 , 163 , 195 , 227 , 258 ,
create iz-lext 0 , 0 , 0 , 0 , 0 , 0 , 0 , 0 , 1 , 1 , 1 , 1 , 2 , 2 , 2 , 2 ,
   3 , 3 , 3 , 3 , 4 , 4 , 4 , 4 , 5 , 5 , 5 , 5 , 0 ,
create iz-dbase 1 , 2 , 3 , 4 , 5 , 7 , 9 , 13 , 17 , 25 , 33 , 49 , 65 , 97 , 129 , 193 ,
   257 , 385 , 513 , 769 , 1025 , 1537 , 2049 , 3073 , 4097 , 6145 , 8193 , 12289 , 16385 , 24577 ,
create iz-dext 0 , 0 , 0 , 0 , 1 , 1 , 2 , 2 , 3 , 3 , 4 , 4 , 5 , 5 , 6 , 6 ,
   7 , 7 , 8 , 8 , 9 , 9 , 10 , 10 , 11 , 11 , 12 , 12 , 13 , 13 ,
create iz-order 16 , 17 , 18 , 0 , 8 , 7 , 9 , 6 , 10 , 5 , 11 , 4 , 12 , 3 , 13 , 2 , 14 , 1 , 15 ,
: iz-bits ( n -- v )   \ n bits, the first one is the lowest
   >r begin iz-bc @ r@ < while
     iz-in @ c@ iz-bc @ lshift iz-bb @ or iz-bb !  1 iz-in +!  8 iz-bc +!
   repeat
   iz-bb @ 1 r@ lshift 1- and   iz-bb @ r@ rshift iz-bb !   iz-bc @ r> - iz-bc ! ;
: iz-decode ( h -- sym )   \ a table: 16 counts, then the symbols in code order
   0 iz-code !  0 iz-first !  0 iz-idx !
   16 1 do
     iz-code @ 1 iz-bits or iz-code !
     dup i cells + @
     iz-code @ over - iz-first @ < if
       drop iz-code @ iz-first @ - iz-idx @ + 16 + cells + @ unloop exit
     then
     dup iz-idx +!  iz-first +!
     iz-first @ 2* iz-first !  iz-code @ 2* iz-code !
   loop drop -1 ;
: iz-construct ( h lens n -- )   \ the table h of the n code lengths (cells) at lens
   iz-n !  iz-ls !  iz-h !
   16 0 do 0 iz-h @ i cells + ! loop
   iz-n @ 0 do 1 iz-h @ iz-ls @ i cells + @ cells + +! loop
   0 iz-offs 1 cells + !
   15 1 do iz-offs i cells + @  iz-h @ i cells + @ +  iz-offs i 1+ cells + ! loop
   iz-n @ 0 do
     iz-ls @ i cells + @ ?dup if
       cells iz-offs + dup @ >r 1 swap +! r> 16 + cells iz-h @ + i swap !
     then
   loop ;
: iz-codes ( -- )   \ the symbols of a block, with the tables iz-lc and iz-dc
   begin iz-lc @ iz-decode dup 0< -38 and throw dup 256 = 0= while
     dup 256 < if iz-out @ c! 1 iz-out +!
     else
       257 - cells dup iz-lbase + @ swap iz-lext + @ iz-bits +  dup iz-len !
       iz-dc @ iz-decode dup 0< -38 and throw
       cells dup iz-dbase + @ swap iz-dext + @ iz-bits +   ( len dist )
       iz-out @ swap - iz-out @ rot 0 do over i + c@ over i + c! loop 2drop
       iz-len @ iz-out +!
     then
   repeat drop ;
: iz-fill ( v a b -- ) swap ?do dup iz-lens i cells + ! loop drop ;
: iz-tables ( n m -- )   \ the lengths are in iz-lens: n for the symbols, then m for the distances
   iz-nd !  iz-nl !
   iz-lenc iz-lens iz-nl @ iz-construct
   iz-distc iz-lens iz-nl @ cells + iz-nd @ iz-construct
   iz-lenc iz-lc !  iz-distc iz-dc !  iz-codes ;
: iz-stored ( -- )
   0 iz-bb !  0 iz-bc !
   iz-in @ dup c@ over 1+ c@ 8 lshift or iz-len !
   4 + iz-out @ iz-len @ cmove
   iz-len @ iz-out +!  iz-len @ 4 + iz-in +! ;
: iz-fixed ( -- )
   8 0 144 iz-fill  9 144 256 iz-fill  7 256 280 iz-fill  8 280 288 iz-fill  5 288 318 iz-fill
   288 30 iz-tables ;
: iz-rep ( len rep -- ) 0 do dup iz-lens iz-i @ cells + ! 1 iz-i +! loop drop ;
: iz-dynamic ( -- )
   5 iz-bits 257 + iz-nl !  5 iz-bits 1+ iz-nd !  4 iz-bits 4 + iz-nc !
   0 0 19 iz-fill
   iz-nc @ 0 do 3 iz-bits iz-order i cells + @ cells iz-lens + ! loop
   iz-hcl iz-lens 19 iz-construct
   0 iz-i !
   begin iz-i @ iz-nl @ iz-nd @ + < while
     iz-hcl iz-decode dup 0< -38 and throw
     dup 16 < if iz-lens iz-i @ cells + ! 1 iz-i +!
     else
       dup 16 = if drop iz-lens iz-i @ 1- cells + @ 2 iz-bits 3 +
       else 17 = if 0 3 iz-bits 3 + else 0 7 iz-bits 11 + then then
       iz-rep
     then
   repeat
   iz-nl @ iz-nd @ iz-tables ;
: iz-run ( src dst -- )   \ inflates the deflate data at src to dst
   iz-out !  iz-in !  0 iz-bb !  0 iz-bc !
   begin 1 iz-bits  2 iz-bits dup 0= if drop iz-stored else 1 = if iz-fixed else iz-dynamic then then
   until ;

\ ---- a zip: glued to lugforth (lugforth-full) or lugforth-lib.zip beside it
variable zp-fid   variable zp-size   variable zp-k   variable zp-cd   variable zp-cd#
variable zp-meth   variable zp-clen   variable zp-off   variable zp-base   variable zp-ent   variable zp-len   variable zp-lh
create zp-tail 600 allot
: zp-u16 ( a -- n ) dup c@ swap 1+ c@ 8 lshift or ;
: zp-u32 ( a -- n ) dup zp-u16 swap 2 + zp-u16 16 lshift or ;
: zp-seek ( n -- ) s>d zp-fid @ reposition-file throw ;
: zp-read ( a n -- ) zp-fid @ read-file throw drop ;
: zp-eocd ( -- i )   \ where the end record sits in zp-tail, -1 when there is none
   zp-size @ 600 min zp-k !
   zp-size @ zp-k @ - zp-seek   zp-tail zp-k @ zp-read
   zp-k @ 22 - begin dup -1 > if zp-tail over + zp-u32 $06054b50 <> else 0 then while 1- repeat ;
: zp-load ( -- f )   \ reads the central directory of the open file; true when it is a zip
   zp-eocd dup 0< if drop 0 exit then
   zp-tail + dup 12 + zp-u32 zp-cd# !  dup 16 + zp-u32 zp-off !
   zp-tail - zp-size @ + zp-k @ - zp-cd# @ -   ( where the directory really is )
   dup 0< zp-cd# @ zp-size @ > or if drop 0 exit then
   dup zp-off @ - zp-base !   \ what is glued before the zip: nothing for a zip alone
   zp-seek  zp-cd# @ 1+ allocate throw zp-cd !  zp-cd @ zp-cd# @ zp-read -1 ;
: zp-open ( a n -- f )
   r/o open-file if drop 0 exit then  zp-fid !
   zp-fid @ file-size throw d>s zp-size !
   zp-load dup 0= if zp-fid @ close-file drop then ;
: zp-close ( -- ) zp-cd @ free drop  zp-fid @ close-file drop ;
variable zp-exact   \ true: the entry must be named exactly lib-wanted (a project container), no folder before it allowed
: zp-same? ( e -- f )   \ the entry is named exactly lib-wanted
   dup 28 + zp-u16 lib-wanted 2@ nip <> if drop 0 exit then
   46 + lib-wanted 2@ rot over 2swap compare 0= ;
: zp-name? ( e -- f )   \ the entry is lib-wanted, with or without a folder before it (lib/x.fs)
   zp-exact @ if zp-same? exit then
   dup 46 + over 28 + zp-u16 lib-wanted 2@ nip -   ( e name k: the extra characters )
   dup 0< if drop 2drop 0 exit then
   >r r@ + lib-wanted 2@ tuck compare 0=   ( e flag )
   if r> ?dup if swap 45 + + c@ [char] / = else drop -1 then else r> drop drop 0 then ;
: zp-find ( -- f )   \ the entry named lib-wanted: zp-ent holds it
   zp-cd @ begin dup zp-cd @ zp-cd# @ + < while
     dup zp-u32 $02014b50 <> if drop 0 exit then
     dup zp-name? if zp-ent ! -1 exit then
     dup 28 + zp-u16 over 30 + zp-u16 + over 32 + zp-u16 + + 46 +
   repeat drop 0 ;
: zp-data ( -- a n )   \ the text of the entry (stored or deflated), 0 0 for another method
   zp-ent @ dup 10 + zp-u16 zp-meth !
   dup 20 + zp-u32 zp-clen !  dup 24 + zp-u32 zp-len !
   zp-meth @ dup 0<> swap 8 <> and if drop 0 0 exit then
   dup 8 + zp-u16 1 and if drop 0 0 exit then   \ encrypted
   42 + zp-u32 zp-base @ + dup zp-lh ! zp-seek
   zp-tail 30 zp-read
   zp-lh @ zp-tail 26 + zp-u16 + zp-tail 28 + zp-u16 + 30 + zp-seek
   zp-clen @ 1+ allocate throw dup zp-clen @ zp-read
   zp-meth @ if   ( deflated: the text goes to a new buffer, this one is freed )
     zp-len @ 1+ allocate throw  2dup iz-run  swap free drop
   then
   0 over zp-len @ + c!  zp-len @ ;   \ never freed: r| strings point into it
: zp-get ( a n -- a2 n2 )   \ the entry lib-wanted of the zip file a n, 0 0 when it is not there
   zp-open 0= if 0 0 exit then
   zp-find if zp-data else 0 0 then  zp-close ;
\ ---- a project container: name.lug is a zip, its files are the folder name.lug/ (include name.lug/game.fs)
\ common/vfs.fs makes the files words take these paths. A file inside includes its neighbours by
\ their short names: the path being name.lug/x.fs, a relative include goes to name.lug/y.fs.
\ Stored or deflated entries, flat or in folders. lugforth name.lug runs name.lug/main.fs.
: lug-get ( c cn e en -- a n f )   \ the bytes of the entry in a buffer of its own (one more byte after them), true when it is there
   2swap zp-open 0= if 2drop 0 0 0 exit then
   lib-wanted 2!  -1 zp-exact !  zp-find 0 zp-exact !
   if zp-data over 0<> else 0 0 0 then  zp-close ;
' lug-get is vfs-get
\ lug-put writes a file into a container: the new entry goes where the central directory was (stored,
\ not deflated), the directory is written again after it, the old entry of that name (if any) just
\ drops out of the directory, its bytes stay as dead space. A container that is not there is made.
2variable zw-d   2variable zw-e   2variable zw-c
variable zw-del   \ true: no new entry, the directory is only written again without one
variable zw-old   variable zw-img   variable zw-ip   variable zw-r   variable zw-h   variable zw-t
variable zw-buf   variable zw-cdn   variable zw-n   variable zw-out   variable zw-pos   variable zw-crc
create zw-eocd 22 allot
: zw-outn ( -- n )   zw-del @ if 0 else zw-e 2@ nip zw-d 2@ nip + 30 + then ;
: zw-u16! ( n a -- )   over 255 and over c!  1+ swap 8 rshift 255 and swap c! ;
: zw-u32! ( n a -- )   2dup zw-u16!  swap 16 rshift swap 2 + zw-u16! ;
: zw-crc32 ( a n -- crc )   \ the CRC-32 of a zip, bit by bit
   $ffffffff -rot over + swap ?do
      i c@ xor  8 0 do dup 1 and if 1 rshift $edb88320 xor else 1 rshift then loop
   loop $ffffffff xor ;
: zw-empty ( a n -- )   \ a zip with no entry
   w/o create-file throw >r
   $06054b50 zw-eocd zw-u32!  zw-eocd 4 + 18 0 fill
   zw-eocd 22 r@ write-file throw  r> close-file throw ;
: zw-rec-len ( rec -- n )   dup 28 + zp-u16 over 30 + zp-u16 + swap 32 + zp-u16 + 46 + ;
: zw-copy-cd ( -- )   \ the records of the old directory but the one of the new name
   0 zw-n !  0 zw-cdn !
   zp-cd @ begin dup zp-cd @ zp-cd# @ + < while
      dup zp-u32 $02014b50 <> if drop exit then
      dup zw-rec-len >r
      dup zp-same? 0= if dup zw-buf @ zw-cdn @ + r@ cmove  r@ zw-cdn +!  1 zw-n +! then
      r> +
   repeat drop ;
: zw-local ( -- )   \ the local header, the name and the data, in zw-out
   zw-e 2@ nip zw-d 2@ nip + 30 + allocate throw zw-out !
   zw-d 2@ zw-crc32 zw-crc !
   $04034b50 zw-out @ zw-u32!   20 zw-out @ 4 + zw-u16!   0 zw-out @ 6 + zw-u16!   0 zw-out @ 8 + zw-u16!
   0 zw-out @ 10 + zw-u16!   $21 zw-out @ 12 + zw-u16!
   zw-crc @ zw-out @ 14 + zw-u32!   zw-d 2@ nip dup zw-out @ 18 + zw-u32!  zw-out @ 22 + zw-u32!
   zw-e 2@ nip zw-out @ 26 + zw-u16!   0 zw-out @ 28 + zw-u16!
   zw-e 2@ zw-out @ 30 + swap cmove   zw-d 2@ zw-out @ 30 + zw-e 2@ nip + swap cmove ;
: zw-record ( -- )   \ the directory record of the new entry, after the old ones
   zw-buf @ zw-cdn @ + >r
   $02014b50 r@ zw-u32!   20 r@ 4 + zw-u16!   20 r@ 6 + zw-u16!   0 r@ 8 + zw-u16!   0 r@ 10 + zw-u16!
   0 r@ 12 + zw-u16!   $21 r@ 14 + zw-u16!   zw-crc @ r@ 16 + zw-u32!
   zw-d 2@ nip dup r@ 20 + zw-u32!  r@ 24 + zw-u32!   zw-e 2@ nip r@ 28 + zw-u16!
   0 r@ 30 + zw-u16!  0 r@ 32 + zw-u16!  0 r@ 34 + zw-u16!  0 r@ 36 + zw-u16!  0 r@ 38 + zw-u32!
   zw-pos @ zp-base @ - r@ 42 + zw-u32!   zw-e 2@ r@ 46 + swap cmove
   46 zw-e 2@ nip + zw-cdn +!  1 zw-n +!  r> drop ;
: zw-slurp ( -- )   \ the whole old file, in memory
   zp-size @ 1+ allocate throw zw-old !
   0 0 zp-fid @ reposition-file throw
   zw-old @ zp-size @ zp-fid @ read-file throw drop ;
: zw-unstream ( -- )   \ an entry written as a stream has its crc and sizes after the data, which is
   zw-r @ 8 + zp-u16 8 and 0= if exit then   \ not copied: they go back into the two headers
   zw-r @ 8 + zp-u16 8 invert and  dup zw-r @ 8 + zw-u16!  zw-img @ zw-ip @ + 6 + zw-u16!
   zw-r @ 16 + zp-u32 zw-img @ zw-ip @ + 14 + zw-u32!
   zw-r @ 20 + zp-u32 zw-img @ zw-ip @ + 18 + zw-u32!
   zw-r @ 24 + zp-u32 zw-img @ zw-ip @ + 22 + zw-u32! ;
: zw-copy-entry ( rec -- )   \ the local header, the name and the data of an entry kept, to the new file; its place in the directory follows
   zw-r !
   zw-r @ 42 + zp-u32 zp-base @ + zw-old @ + zw-h !
   zw-h @ 26 + zp-u16 zw-h @ 28 + zp-u16 + 30 +  zw-r @ 20 + zp-u32 +  zw-t !
   zw-h @ zw-img @ zw-ip @ + zw-t @ cmove
   zw-unstream
   zw-ip @ zp-base @ - zw-r @ 42 + zw-u32!
   zw-t @ zw-ip +! ;
: zw-compact ( -- )   \ the new file begins with what lay before the zip, then the entries kept one after the other: no dead space
   zp-size @ zw-outn + zw-cdn @ + 22 + 64 + zw-e 2@ nip + allocate throw zw-img !
   zw-old @ zw-img @ zp-base @ cmove   zp-base @ zw-ip !
   zw-buf @ begin dup zw-buf @ zw-cdn @ + < while
      dup zw-copy-entry  dup zw-rec-len +
   repeat drop ;
\ The archive is rewritten where it is (its permissions and links stay). Its old bytes are first
\ kept beside it, in name.saving, which is removed once the new file is written. The copy is made
\ as name.saving~ and renamed when complete, so that a name.saving is always the whole archive.
\ One already there is what a write that was cut left: it is never written over.
create zw-bak 4200 allot   variable zw-bak#
: zw-bak$ ( -- a n )   zw-bak zw-bak# @ ;
: zw-part$ ( -- a n )   zw-bak zw-bak# @ 1+ ;
create zw-chunk 4096 allot
: zw-pour ( in out -- )   \ all of in, read from the disk: the bytes in memory have been patched
   >r begin
      zw-chunk 4096 2 pick read-file throw ?dup
   while zw-chunk swap r@ write-file throw repeat drop r> drop ;
: zw-copy ( -- )
   zw-part$ w/o create-file throw close-file throw   zw-part$ vfs-private
   zw-c 2@ r/o open-file throw   zw-part$ w/o create-file throw
   2dup ['] zw-pour catch ?dup if >r 2drop close-file drop close-file drop r> throw then
   close-file swap close-file drop throw ;
: zw-keep ( -- )
   zw-c 2@ dup 4180 > if -1 throw then
   dup 7 + zw-bak# !   dup >r zw-bak swap cmove   s" .saving~" zw-bak r> + swap cmove
   zw-bak$ r/o open-file 0= if
      close-file drop  ." lug: " zw-bak$ type ."  is left from a write that was cut: move it away first" cr -1 throw
   else drop then
   ['] zw-copy catch ?dup if zw-part$ delete-file drop throw then
   zw-part$ zw-bak$ rename-file throw ;
: zw-over ( -- )
   zw-c 2@ w/o create-file throw >r
   zw-img @ zw-ip @ r@ write-file throw
   r> close-file throw ;
: zw-write ( -- )   \ the new file: the kept entries, the new one, the directory, the end record
   zw-ip @ zw-pos !
   zw-del @ 0= if zw-local zw-record then
   zw-out @ zw-img @ zw-ip @ + zw-outn cmove   zw-outn zw-ip +!
   zw-buf @ zw-img @ zw-ip @ + zw-cdn @ cmove
   $06054b50 zw-eocd zw-u32!   zw-n @ zw-eocd 8 + zw-u16!  zw-n @ zw-eocd 10 + zw-u16!
   zw-cdn @ zw-eocd 12 + zw-u32!   zw-ip @ zp-base @ - zw-eocd 16 + zw-u32!
   0 zw-eocd 4 + zw-u16!  0 zw-eocd 6 + zw-u16!  0 zw-eocd 20 + zw-u16!
   zw-cdn @ zw-ip +!
   zw-eocd zw-img @ zw-ip @ + 22 cmove   22 zw-ip +!
   zw-c 2@ r/w open-file throw close-file throw   \ a read-only archive: nothing to keep
   zw-keep
   ['] zw-over catch ?dup if ." lug: the archive as it was is in " zw-bak$ type cr throw then
   zw-bak$ delete-file drop ;
: zw-clean ( -- )   zw-old @ free drop  zw-img @ free drop  zw-buf @ free drop ;
: zw-plain? ( rec -- f )   \ not encrypted, not zip64: what a new directory can keep
   dup 8 + zp-u16 1 and 0=
   over 20 + zp-u32 $ffffffff <> and  over 24 + zp-u32 $ffffffff <> and
   swap 42 + zp-u32 $ffffffff <> and ;
: zw-writable? ( -- f )   \ the open zip can be written again without losing anything of its entries
   zp-cd @ begin dup zp-cd @ zp-cd# @ + < while
      dup zp-u32 $02014b50 <> if drop 0 exit then
      dup zw-plain? 0= if drop 0 exit then
      dup zw-rec-len +
   repeat drop -1 ;
: lug-put ( d dn  e en  c cn -- )   \ the text d dn becomes the entry e en of the container c cn
   zw-c 2!  zw-e 2!  zw-d 2!  0 zw-del !
   zw-c 2@ r/o open-file if drop zw-c 2@ zw-empty else close-file drop then
   zw-c 2@ zp-open 0= if -1 throw then
   zw-writable? 0= if zp-close -1 throw then
   zw-e 2@ lib-wanted 2!
   zp-cd# @ 46 + zw-e 2@ nip + allocate throw zw-buf !
   zw-slurp  zw-copy-cd  zw-compact
   zp-close
   zw-write  zw-out @ free drop  zw-clean ;
' lug-put is vfs-put
: lug-del ( e en c cn -- f )   \ takes the entry out of the container: true when it was there
   zw-c 2!  zw-e 2!
   zw-c 2@ zp-open 0= if 0 exit then
   zw-writable? 0= if zp-close 0 exit then
   zw-e 2@ lib-wanted 2!  -1 zp-exact !  zp-find 0 zp-exact !
   0= if zp-close 0 exit then
   zp-cd# @ allocate throw zw-buf !  -1 zw-del !  0 0 zw-d 2!
   zw-slurp  zw-copy-cd  zw-compact
   zp-close
   zw-buf @ zw-out !  ['] zw-write catch 0=  zw-clean ;
' lug-del is vfs-del
\ the names of a folder: one level down, each once, a line each; . and .. first
2variable zl-pre   2variable zl-nm   2variable zl-c
variable zl-buf   variable zl-n   variable zl-found   variable zl-p
create zl-pbuf 300 allot
: zl-eol ( a -- n )   0 begin 2dup + c@ 10 <> while 1+ repeat nip ;
variable zl-tab   variable zl-mask   \ for each name, its place in the buffer + 1
: zl-hash ( a n -- h )   5381 -rot over + swap ?do 33 * i c@ + loop ;
: zl-line? { a n o -- f }   \ the line at o of the buffer is the name a n
   o n + zl-n @ < 0= if 0 exit then
   zl-buf @ o + n + c@ 10 <> if 0 exit then
   zl-buf @ o + n a n compare 0= ;
: zl-add { a n }
   a n zl-hash zl-mask @ and
   begin dup cells zl-tab @ + @ dup while
      1- a n rot zl-line? if drop exit then
      1+ zl-mask @ and
   repeat drop
   zl-n @ 1+ swap cells zl-tab @ + !
   a zl-buf @ zl-n @ + n cmove
   10 zl-buf @ zl-n @ n + + c!  n 1+ zl-n +! ;
: zl-table ( names -- )   \ room for twice as many
   2* 8 + 16 begin 2dup > while 2* repeat nip
   dup 1- zl-mask !  cells dup allocate throw dup zl-tab !  swap 0 fill ;
: zl-child { ra rl -- }   \ the first part of what follows the folder name
   rl 0= if exit then
   0 begin dup rl < if ra over + c@ [char] / <> else 0 then while 1+ repeat
   dup rl < if 1+ then   ( a folder: its name and a slash )
   ra swap zl-add ;
: zl-rec ( rec -- )
   dup 46 + swap 28 + zp-u16 zl-nm 2!
   zl-nm 2@ nip zl-pre 2@ nip < if exit then
   zl-nm 2@ drop zl-pre 2@ nip zl-pre 2@ compare if exit then
   -1 zl-found !
   zl-nm 2@ swap zl-pre 2@ nip + swap zl-pre 2@ nip -  zl-child ;
: lug-list ( c cn d dn -- a n f )
   dup if 2dup 1- + c@ [char] / = if 1- then then
   dup 290 > if drop 290 then
   dup if  >r zl-pbuf r@ cmove  [char] / zl-pbuf r@ + c!  zl-pbuf r> 1+ zl-pre 2!
   else 2drop 0 0 zl-pre 2! then
   zp-open 0= if 0 0 0 exit then
   zp-cd# @ 16 + allocate throw zl-buf !  0 zl-n !  0 zl-found !
   zp-cd# @ 46 / 4 + zl-table
   s" ." zl-add  s" .." zl-add
   zp-cd @ begin dup zp-cd @ zp-cd# @ + < while
      dup zp-u32 $02014b50 <> if drop zp-cd @ zp-cd# @ + else dup zl-rec dup zw-rec-len + then
   repeat drop  zp-close  zl-tab @ free drop
   zl-pre 2@ nip 0= zl-found @ or if zl-buf @ zl-n @ -1
   else zl-buf @ free drop 0 0 0 then ;
' lug-list is vfs-list

forth definitions

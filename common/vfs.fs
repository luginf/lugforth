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

( Project containers as folders. A path with name.lug/ in it is a file inside the zip name.lug:
  open-file, create-file, read-file, write-file, close-file, file-size, file-position,
  reposition-file, resize-file, flush-file, delete-file and rename-file take it like any other
  path, so include, needs, the editors and every program that works with files see the container
  as a folder. A file opened there is a buffer in memory: it goes back into the zip at close-file
  or flush-file, when it was written. The zip itself is read and written by three deferred words
  that ports/posix/lib_path.fs sets; where they are not set, no path is taken for a container.
  This file comes after fileops.fs, before everything that opens a file, so that their code
  calls these words. )

internals definitions

defer vfs-get ( c cn e en -- a n f )   ( the bytes of an entry, in a buffer made by allocate, one more byte than a n: true when it is there )
defer vfs-put ( d dn e en c cn -- )    ( makes the text d dn the entry e en of the container c cn )
defer vfs-del ( e en c cn -- f )       ( takes an entry out of the container: true when it was there )
: vfs-no-get ( c cn e en -- a n f )   2drop 2drop 0 0 0 ;
: vfs-no-put ( d dn e en c cn -- )   2drop 2drop 2drop ;
: vfs-no-del ( e en c cn -- f )   2drop 2drop 0 ;
defer vfs-list ( c cn d dn -- a n f )  ( the names in the folder d of the container, one per line, in a buffer made by allocate: true when the folder is there )
: vfs-no-list ( c cn d dn -- a n f )   2drop 2drop 0 0 0 ;
' vfs-no-list is vfs-list
' vfs-no-get is vfs-get   ' vfs-no-put is vfs-put   ' vfs-no-del is vfs-del

: vfs-split ( a n -- c cn e en true | false )   ( the container and the entry of a path, as name.lug/entry )
   0 { a n k }
   begin k 5 + n <= while
      a k + c@ [char] . = if
         a k + 5 s" .lug/" compare 0= if a k 4 + a k 5 + + n k - 5 - -1 exit then
      then
      1 +to k
   repeat 0 ;
: vfs-path? ( a n -- f )   vfs-split if 2drop 2drop -1 else 0 then ;

\ the files of the system, taken before they are redefined below (the code that comes later binds to the new ones)
: vfs-open-file ( a n fam -- fh ior )   open-file ;
: vfs-create-file ( a n fam -- fh ior )   create-file ;
: vfs-close-file ( fh -- ior )   close-file ;
: vfs-read-file ( a n fh -- n ior )   read-file ;
: vfs-write-file ( a n fh -- ior )   write-file ;
: vfs-file-size ( fh -- ud ior )   file-size ;
: vfs-file-position ( fh -- ud ior )   file-position ;
: vfs-reposition-file ( ud fh -- ior )   reposition-file ;
: vfs-resize-file ( ud fh -- ior )   resize-file ;
: vfs-flush-file ( fh -- ior )   flush-file ;
: vfs-delete-file ( a n -- ior )   delete-file ;
: vfs-rename-file ( a n b m -- ior )   rename-file ;
: vfs-open-dir ( a n -- dh ior )   open-dir ;
: vfs-read-dir ( dh -- a n )   read-dir ;
: vfs-close-dir ( dh -- ior )   close-dir ;
also posix   ( readdir and closedir are the system calls, in the vocabulary posix )
: vfs-readdir ( dh -- ent )   readdir ;
: vfs-closedir ( dh -- n )   closedir ;
previous

\ an open file: a record, which is its handle
\ cells: 0 next, 1 buffer, 2 size, 3 capacity, 4 position, 5 flags (1 may write, 2 changed), 6 names, 7 length of the container name, 8 of the entry name
0 value vfs-head
: vfs-buf ( r -- a )   cell+ ;
: vfs-size ( r -- a )   2 cells + ;
: vfs-cap ( r -- a )   3 cells + ;
: vfs-pos ( r -- a )   4 cells + ;
: vfs-flags ( r -- a )   5 cells + ;
: vfs-names ( r -- a )   6 cells + ;
: vfs-cn ( r -- a )   7 cells + ;
: vfs-en ( r -- a )   8 cells + ;
: vfs-rec ( fh -- r|0 )   vfs-head begin 2dup <> over and while @ repeat nip ;
: vfs? ( fh -- f )   vfs-head if vfs-rec 0<> else drop 0 then ;
: vfs-new { buf size cap flags c cn e en -- r }
   9 cells allocate throw { r }
   cn en + 1+ allocate throw { nm }
   c nm cn cmove   e nm cn + en cmove
   vfs-head r !  r to vfs-head
   buf r vfs-buf !  size r vfs-size !  cap r vfs-cap !  0 r vfs-pos !  flags r vfs-flags !
   nm r vfs-names !  cn r vfs-cn !  en r vfs-en !  r ;
: vfs-put-rec { r -- }   ( the entry goes back into the container )
   r vfs-buf @  r vfs-size @  r vfs-names @ r vfs-cn @ +  r vfs-en @
   r vfs-names @  r vfs-cn @  vfs-put ;
: vfs-flush { r -- ior }
   r vfs-flags @ 2 and 0= if 0 exit then
   r ['] vfs-put-rec catch ?dup if nip exit then
   r vfs-flags @ 2 invert and r vfs-flags !  0 ;
: vfs-open { c cn e en fam -- fh ior }
   en 0= if 0 -37 exit then
   c cn e en vfs-get if
      dup 1+  fam r/o <> 1 and  c cn e en vfs-new 0
   else 2drop 0 -37 then ;
: vfs-create { c cn e en -- fh ior }
   en 0= if 0 -37 exit then
   16 allocate throw 0 16 3 c cn e en vfs-new
   dup vfs-flush ;
: vfs-unlink { r -- }
   vfs-head r = if r @ to vfs-head exit then
   vfs-head begin dup @ r <> while @ repeat
   r @ swap ! ;
: vfs-close ( r -- ior )
   dup vfs-flush >r
   dup vfs-unlink
   dup vfs-buf @ free drop  dup vfs-names @ free drop  free drop  r> ;
: vfs-grow ( want r -- )   ( the buffer gets want bytes )
   >r  r@ vfs-buf @ over resize throw r@ vfs-buf !  r> vfs-cap ! ;
: vfs-room { n r -- }   ( room for n bytes and a zero after them )
   r vfs-cap @ n 1+ < if  n 1+ r vfs-cap @ 2* max r vfs-grow then ;
: vfs-fill { r -- }   ( zeros from the end of the file up to its position, when that is past the end )
   r vfs-pos @ r vfs-size @ > if
      r vfs-buf @ r vfs-size @ +  r vfs-pos @ r vfs-size @ -  0 fill
   then ;
: vfs-read { a n r -- n ior }
   r vfs-size @ r vfs-pos @ -  n min 0 max
   dup r vfs-buf @ r vfs-pos @ + a rot cmove
   dup r vfs-pos +!  0 ;
: vfs-write { a n r -- ior }
   r vfs-flags @ 1 and 0= if -37 exit then
   r vfs-pos @ n + r vfs-room
   r vfs-fill
   a r vfs-buf @ r vfs-pos @ + n cmove
   r vfs-pos @ n +  dup r vfs-pos !  r vfs-size @ max  r vfs-size !
   0 r vfs-buf @ r vfs-size @ + c!
   r vfs-flags @ 2 or r vfs-flags !  0 ;
: vfs-set-size { n r -- }
   n r vfs-room
   n r vfs-size @ > if r vfs-buf @ r vfs-size @ +  n r vfs-size @ -  0 fill then
   n r vfs-size !  0 r vfs-buf @ n + c!
   r vfs-flags @ 2 or r vfs-flags ! ;
\ the current folder inside a container (cd name.lug): a relative path is then made whole before it is used
create vfs-cwd 4200 allot   variable vfs-cwd#
create vfs-tmp-a 4200 allot   create vfs-tmp-b 4200 allot   variable vfs-flip
create vfs-out 4200 allot   variable vfs-out#
create vfs-j 8500 allot   variable vfs-jn
create vfs-bb 4200 allot
create vfs-sl 4200 allot
variable vfs-i   2variable vfs-src
: vfs-push ( a n -- )   ( a component, after a slash, at the end of vfs-out )
   [char] / vfs-out vfs-out# @ + c!  1 vfs-out# +!
   dup >r  vfs-out vfs-out# @ + swap cmove  r> vfs-out# +! ;
: vfs-pop ( -- )   ( the last component of vfs-out goes, with its slash )
   begin vfs-out# @ 0> if -1 vfs-out# +! vfs-out vfs-out# @ + c@ [char] / = else -1 then until ;
: vfs-comp-end ( -- j )   vfs-i @ begin dup vfs-src 2@ nip < if vfs-src 2@ drop over + c@ [char] / <> else 0 then while 1+ repeat ;
: vfs-component ( a n -- )
   2dup s" ." compare 0= if 2drop exit then
   2dup s" .." compare 0= if 2drop vfs-pop exit then
   vfs-push ;
: vfs-normalize ( a n -- a2 n2 )   ( an absolute path without . .. and doubled slashes, in vfs-out )
   vfs-src 2!  0 vfs-i !  0 vfs-out# !
   begin vfs-i @ vfs-src 2@ nip < while
      vfs-src 2@ drop vfs-i @ + c@ [char] / = if 1 vfs-i +! else
         vfs-comp-end  vfs-src 2@ drop vfs-i @ +  over vfs-i @ -  vfs-component  vfs-i !
      then
   repeat
   vfs-out# @ 0= if [char] / vfs-out c! 1 vfs-out# ! then
   vfs-out vfs-out# @ ;
: vfs-keep ( a n -- a2 n2 )   ( a copy that two calls in a row do not overwrite )
   vfs-flip @ 0= dup vfs-flip !  if vfs-tmp-a else vfs-tmp-b then swap 2dup 2>r cmove 2r> ;
: vfs-join ( a n b bn -- a2 n2 )   ( the path a n under the folder b bn, whole and normal )
   dup vfs-jn !  vfs-j swap cmove
   [char] / vfs-j vfs-jn @ + c!  1 vfs-jn +!
   dup >r  vfs-j vfs-jn @ + swap cmove  r> vfs-jn +!
   vfs-j vfs-jn @ vfs-normalize vfs-keep ;
: vfs-abs ( a n -- a2 n2 )   ( a relative path while the current folder is in a container: made whole )
   vfs-cwd# @ 0= if exit then
   dup 0= if exit then  over c@ [char] / = if exit then
   vfs-cwd vfs-cwd# @ vfs-join ;
also posix
: vfs-here ( -- a n )   ( the current folder of the system )
   vfs-bb 4000 getcwd drop vfs-bb z>s ;
: vfs-sys-chdir ( a n -- )   s>z chdir throw ;
: vfs-sys-mkdir ( a n -- )   s>z 0777 mkdir throw ;
previous
: vfs-pwd ( -- )   pwd ;
forth definitions internals

: open-file ( a n fam -- fh ior )
   >r vfs-abs 2dup vfs-split if 2>r 2>r 2drop 2r> 2r> r> vfs-open exit then r> vfs-open-file ;
: create-file ( a n fam -- fh ior )
   >r vfs-abs 2dup vfs-split if 2>r 2>r 2drop 2r> 2r> r> drop vfs-create exit then r> vfs-create-file ;
: close-file ( fh -- ior )   dup vfs? if vfs-close else vfs-close-file then ;
: read-file ( a n fh -- n ior )   dup vfs? if vfs-read else vfs-read-file then ;
: write-file ( a n fh -- ior )   dup vfs? if vfs-write else vfs-write-file then ;
: file-size ( fh -- ud ior )   dup vfs? if vfs-size @ s>d 0 else vfs-file-size then ;
: file-position ( fh -- ud ior )   dup vfs? if vfs-pos @ s>d 0 else vfs-file-position then ;
: reposition-file ( ud fh -- ior )   dup vfs? if >r d>s r> vfs-pos ! 0 else vfs-reposition-file then ;
: resize-file ( ud fh -- ior )   dup vfs? if >r d>s r> vfs-set-size 0 else vfs-resize-file then ;
: flush-file ( fh -- ior )   dup vfs? if vfs-flush else vfs-flush-file then ;
: delete-file ( a n -- ior )
   vfs-abs 2dup vfs-split if 2>r 2>r 2drop 2r> 2r> 2swap vfs-del if 0 else -37 then exit then vfs-delete-file ;
internals definitions

\ folders: open-dir on name.lug or name.lug/folder lists the entries one level down (and . and ..)
\ cells of a folder handle: 0 next, 1 the names (one per line), 2 their size, 3 the place of the next one, 4 the last one was a folder
0 value vfs-dirs
: vfs-dir? ( dh -- f )   vfs-dirs if vfs-dirs begin 2dup <> over and while @ repeat nip 0<> else drop 0 then ;
: vfs-lug? ( a n -- f )   dup 4 < if 2drop 0 exit then  + 4 - 4 s" .lug" compare 0= ;
: vfs-newdir ( a n -- dh )   ( the names a n )
   5 cells allocate throw >r
   vfs-dirs r@ !  r@ to vfs-dirs   r@ 2 cells + !  r@ cell+ !  0 r@ 3 cells + !  0 r@ 4 cells + !  r> ;
: vfs-opendir ( c cn d dn -- dh ior )
   vfs-list if vfs-newdir 0 else 2drop 0 -37 then ;
: vfs-readdir-virtual { r -- a n }
   r 3 cells + @  r 2 cells + @ >= if 0 0 exit then
   r cell+ @ r 3 cells + @ +  dup 0 begin 2dup + c@ 10 <> while 1+ repeat nip
   dup 1+ r 3 cells + +!
   2dup + 1- c@ [char] / = dup r 4 cells + !   ( a folder is listed as name/ inside: the slash goes, the flag stays )
   if 1- then ;
: vfs-last-dir? ( dh -- f )   ( the last name read-dir gave is a folder )
   dup vfs-dir? if 4 cells + @ else drop 0 then ;
: vfs-unlink-dir { r -- }
   vfs-dirs r = if r @ to vfs-dirs exit then
   vfs-dirs begin dup @ r <> while @ repeat  r @ swap ! ;
: vfs-closedir-virtual ( r -- )   dup vfs-unlink-dir  dup cell+ @ free drop  free drop ;

variable vfs-f   variable vfs-t   2variable vfs-old
create vfs-blk 4096 allot
: vfs-copy-fids ( from to -- ior )
   vfs-t !  vfs-f !
   begin
      vfs-blk 4096 vfs-f @ read-file ?dup if nip exit then
      dup while
      vfs-blk swap vfs-t @ write-file ?dup if exit then
   repeat drop 0 ;
: vfs-rename ( a n b m -- ior )   ( copy, then delete the old one: the two paths may be in other places; made after the new words, which it calls )
   2>r 2dup vfs-old 2!  r/o open-file ?dup if nip 2r> 2drop exit then vfs-f !
   2r> w/o create-file ?dup if nip vfs-f @ close-file drop exit then vfs-t !
   vfs-f @ vfs-t @ vfs-copy-fids
   vfs-f @ close-file drop  vfs-t @ close-file drop
   ?dup if exit then  vfs-old 2@ delete-file ;

forth definitions internals
: rename-file ( a n b m -- ior )
   2>r vfs-abs 2r> vfs-abs
   2over vfs-path? >r 2dup vfs-path? r> or if vfs-rename else vfs-rename-file then ;

: open-dir ( a n -- dh ior )
   vfs-abs 2dup vfs-split if 2>r 2>r 2drop 2r> 2r> vfs-opendir exit then
   2dup vfs-open-dir dup 0= if 2swap 2drop exit then
   >r drop  2dup vfs-lug? if 0 0 vfs-opendir r> drop exit then  2drop 0 r> ;
: read-dir ( dh -- a n )   dup vfs-dir? if vfs-readdir-virtual else vfs-read-dir then ;
: close-dir ( dh -- ior )   dup vfs-dir? if vfs-closedir-virtual 0 else vfs-close-dir then ;
also posix definitions
: readdir ( dh -- ent )   dup vfs-dir? if drop 0 else vfs-readdir then ;
: closedir ( dh -- n )   dup vfs-dir? if vfs-closedir-virtual 0 else vfs-closedir then ;
previous forth definitions internals

internals definitions
: vfs-in? ( a n -- f )   2dup vfs-lug? if 2drop -1 exit then vfs-path? ;
: vfs-cd ( a n -- )
   2dup 2>r
   over c@ [char] / = if vfs-normalize vfs-keep
   else vfs-cwd# @ if vfs-cwd vfs-cwd# @ else vfs-here then vfs-join then
   2dup vfs-in? if
      2dup open-dir if drop -37 throw then close-dir drop
      vfs-cwd swap dup vfs-cwd# ! cmove  2r> 2drop
   else
      vfs-cwd# @ if 0 vfs-cwd# !  vfs-sys-chdir 2r> 2drop
      else 2drop 2r> vfs-sys-chdir then
   then ;
: vfs-slash ( a n -- a2 n2 )   ( the folder entry of a zip ends with a slash )
   dup >r vfs-sl swap cmove
   r> dup vfs-sl + 1- c@ [char] / <> if [char] / over vfs-sl + c! 1+ then
   vfs-sl swap ;
: vfs-mkdir ( a n -- )
   vfs-abs 2dup vfs-split 0= if vfs-sys-mkdir exit then
   2>r 2>r 2drop 2r> 2r>
   dup 0= if 2drop 2drop exit then
   vfs-slash 2swap  2>r 0 0 2swap 2r> vfs-put ;
forth definitions internals
: cd ( "path" -- )   bl parse vfs-cd ;
: pwd ( -- )   vfs-cwd# @ if vfs-cwd vfs-cwd# @ type cr else vfs-pwd then ;
: mkdir ( "path" -- )   bl parse vfs-mkdir ;

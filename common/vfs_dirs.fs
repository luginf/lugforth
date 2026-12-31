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

( Project containers as folders: the folders, open-dir, read-dir, cd, pwd, mkdir. After vfs.fs,
  where the system has open-dir, and before the words that list folders, so that they see the
  containers. The words of the system are taken here from the vocabulary posix; without it they are
  to be made before this file: vfs-open-dir vfs-read-dir vfs-close-dir vfs-here vfs-sys-chdir
  vfs-sys-mkdir vfs-pwd, as ports/windows/windows_dirs.fs does. )

internals definitions

DEFINED? posix [IF]
: vfs-open-dir ( a n -- dh ior )   open-dir ;
: vfs-read-dir ( dh -- a n )   read-dir ;
: vfs-close-dir ( dh -- ior )   close-dir ;
also posix   ( readdir and closedir are the system calls, in the vocabulary posix )
: vfs-readdir ( dh -- ent )   readdir ;
: vfs-closedir ( dh -- n )   closedir ;
previous
also posix
: vfs-here ( -- a n )   ( the current folder of the system )
   vfs-bb 4000 getcwd drop vfs-bb z>s ;
: vfs-sys-chdir ( a n -- )   s>z chdir throw ;
: vfs-sys-mkdir ( a n -- )   s>z 0777 mkdir throw ;
previous
: vfs-pwd ( -- )   pwd ;
[THEN]

\ folders: open-dir on name.lug or name.lug/folder lists the entries one level down (and . and ..)
\ cells of a folder handle: 0 next, 1 the names (one per line), 2 their size, 3 the place of the next one, 4 the last one was a folder
0 value vfs-dirs
: vfs-dir? ( dh -- f )   vfs-dirs if vfs-dirs begin 2dup <> over and while @ repeat nip 0<> else drop 0 then ;
: vfs-lug? ( a n -- f )   dup 4 < if 2drop 0 exit then  + 4 - vfs-ext? ;   ( .lug or .zip )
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
   if vfs-dir-slash 0= if 1- then then ;
: vfs-last-dir? ( dh -- f )   ( the last name read-dir gave is a folder )
   dup vfs-dir? if 4 cells + @ else drop 0 then ;
: vfs-unlink-dir { r -- }
   vfs-dirs r = if r @ to vfs-dirs exit then
   vfs-dirs begin dup @ r <> while @ repeat  r @ swap ! ;
: vfs-closedir-virtual ( r -- )   dup vfs-unlink-dir  dup cell+ @ free drop  free drop ;

forth definitions internals
: open-dir ( a n -- dh ior )
   vfs-abs 2dup vfs-split if 2>r 2>r 2drop 2r> 2r> vfs-opendir exit then
   2dup vfs-open-dir dup 0= if 2swap 2drop exit then
   >r drop  2dup vfs-lug? if 0 0 vfs-opendir r> drop exit then  2drop 0 r> ;
: read-dir ( dh -- a n )   dup vfs-dir? if vfs-readdir-virtual else vfs-read-dir then ;
: close-dir ( dh -- ior )   dup vfs-dir? if vfs-closedir-virtual 0 else vfs-close-dir then ;
DEFINED? posix [IF]
also posix definitions
: readdir ( dh -- ent )   dup vfs-dir? if drop 0 else vfs-readdir then ;
: closedir ( dh -- n )   dup vfs-dir? if vfs-closedir-virtual 0 else vfs-closedir then ;
previous forth definitions internals
[THEN]

internals definitions
: vfs-in? ( a n -- f )   2dup vfs-lug? if 2drop -1 exit then vfs-path? ;
: vfs-cd ( a n -- )
   2dup 2>r
   2dup vfs-absolute? if vfs-normalize vfs-keep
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

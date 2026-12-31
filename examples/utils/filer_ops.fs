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

\ What a file manager does to files and folders, with no window (ui_filer.fs is the
\ window, filer_ops_tests.fs the tests). Paths are strings ( a n ); every word that
\ works answers true when it went well.
\   fo-folder? ( a n -- f )      fo-exists? ( a n -- f )
\   fo-join ( dir n name n -- a n )   dir/name, in a buffer that the next call reuses
\   fo-copy ( src n dst n -- f )    a file, or a folder with all it holds; dst is the new
\                                   name itself (not the folder to put it in)
\   fo-move ( src n dst n -- f )    rename, else copy then delete (another disk)
\   fo-delete ( a n -- f )          a file, a link (not what it points to), or a folder with
\                                   all it holds
\   fo-mkdir ( a n -- f )           fo-inside? ( a n dir n -- f )  the path a n is dir or in it
\ Folders go down 14 levels at most, paths up to 790 characters.
\ A name.lug or name.zip is a folder too (common/vfs.fs): its files are read, written, copied and
\ deleted like any other; the file itself is copied as a file, never unpacked. An encrypted
\ or zip64 archive can be listed, not changed.
\   fo-lug? ( a n -- f )         a real file that is a container
\   fo-in-lug? ( a n -- f )      a path inside one (no other program can see it)
\   fo-size ( a n -- u )         the bytes of a file
\   fo-cd ( a n -- f )           the current folder, a container too
\   fo-here ( -- a n )           the current folder

also posix
z" mkdir" 2 sysfunc fo-sys-mkdir
z" rmdir" 1 sysfunc fo-sys-rmdir
previous

790 constant fo-plen   16 constant fo-levels
create fo-sbuf fo-levels fo-plen 10 + * allot   create fo-dbuf fo-levels fo-plen 10 + * allot
create fo-slen fo-levels cells allot   create fo-dlen fo-levels cells allot
fo-plen 10 + constant fo-slot
0 value fo-d                  \ the level the paths of fo-sp and fo-dp are at
create fo-tp 1000 allot   0 value fo-tp#
create fo-nbuf 300 allot
create fo-cbuf 32768 allot
0 value fo-in   0 value fo-out   0 value fo-ok

[defined] internals [if] also internals [then]
[defined] vfs-abs 0= [if]   \ a lugforth older than the containers: folders only
also posix z" chdir" 1 sysfunc vfs-sys-chdir1 previous
: vfs-abs ( a n -- a n ) ;   : vfs-path? ( a n -- f ) 2drop 0 ;   : vfs-lug? ( a n -- f ) 2drop 0 ;
: vfs-dir? ( dh -- f ) drop 0 ;   : vfs-last-dir? ( dh -- f ) drop 0 ;   : vfs-mkdir ( a n -- ) 2drop ;
variable vfs-cwd#   create vfs-cwd 1 allot
: vfs-cd ( a n -- )   s>z vfs-sys-chdir1 throw ;
also posix z" getcwd" 2 sysfunc vfs-sys-getcwd previous
create vfs-here-buf 1000 allot
: vfs-here ( -- a n )   vfs-here-buf 990 vfs-sys-getcwd drop vfs-here-buf z>s ;
[then]
: fo-in-lug? ( a n -- f )   vfs-abs vfs-path? ;
: fo-lug? ( a n -- f )
   2dup vfs-lug? 0= if 2drop 0 exit then
   2dup fo-in-lug? if 2drop 0 exit then
   open-dir if drop 0 exit then
   dup vfs-dir? swap close-dir drop ;
: fo-virtual? ( dh -- f )   vfs-dir? ;   \ the handle of a folder inside an archive
: fo-last-dir? ( dh -- f )   vfs-last-dir? ;
: fo-cd ( a n -- f )   ['] vfs-cd catch if 2drop 0 else -1 then ;
: fo-here ( -- a n )   vfs-cwd# @ if vfs-cwd vfs-cwd# @ else vfs-here then ;
[defined] zp-exact [if]
: fo-entry-size ( c cn e en -- u )   \ from the directory of the zip: nothing is inflated
   2swap zp-open 0= if 2drop 0 exit then
   lib-wanted 2!  -1 zp-exact !  zp-find 0 zp-exact !
   if zp-ent @ 24 + zp-u32 else 0 then  zp-close ;
[then]
: fo-size ( a n -- u )
[defined] fo-entry-size [if]
   2dup vfs-abs vfs-split if fo-entry-size >r 2drop r> exit then
[then]
   r/o open-file if drop 0 exit then
   dup file-size if 2drop 0 else drop then  swap close-file drop ;

: fo-folder? ( a n -- f )   open-dir if drop 0 else close-dir drop -1 then ;
: fo-exists? ( a n -- f )   2dup file-status nip 0= >r  fo-folder? r> or ;
: fo-tp+ ( a n -- )   dup >r  fo-tp fo-tp# + swap cmove  r> +to fo-tp# ;
: fo-join ( dir n name n -- a n )
   0 to fo-tp#  2>r fo-tp+
   fo-tp# 0> if fo-tp fo-tp# 1- + c@ [char] / <> if s" /" fo-tp+ then then
   2r> fo-tp+  fo-tp fo-tp# ;
: fo-inside? {: a n da dn :}   \ a n is dir itself, or something in it
   n dn < if 0 exit then
   a dn da dn compare if 0 exit then
   n dn = if -1 exit then
   da dn + 1- c@ [char] / = if -1 exit then
   a dn + c@ [char] / = ;

\ the paths being worked on, one pair for each level of folder
: fo-s-set {: a n lv :}
   a  lv fo-slot * fo-sbuf +  n cmove   0 lv fo-slot * fo-sbuf + n + c!   n lv cells fo-slen + ! ;
: fo-d-set {: a n lv :}
   a  lv fo-slot * fo-dbuf +  n cmove   0 lv fo-slot * fo-dbuf + n + c!   n lv cells fo-dlen + ! ;
: fo-sp ( -- a n )   fo-d fo-slot * fo-sbuf +  fo-d cells fo-slen + @ ;   \ zero terminated too
: fo-dp ( -- a n )   fo-d fo-slot * fo-dbuf +  fo-d cells fo-dlen + @ ;
: fo-start ( s n d n -- f )   \ the paths of level 0; false when too long
   2dup nip fo-plen > 3 pick fo-plen > or if 2drop 2drop 0 exit then
   0 fo-d-set  0 fo-s-set  0 to fo-d  -1 ;
: fo-child ( name n -- f )   \ the paths one level down: fo-sp/name, fo-dp/name
   fo-d 1+ fo-levels 1- > if 2drop 0 exit then
   dup fo-sp nip + 1+ over fo-dp nip + 1+ max fo-plen > if 2drop 0 exit then
   2dup fo-sp 2swap fo-join fo-d 1+ fo-s-set
   fo-dp 2swap fo-join fo-d 1+ fo-d-set  -1 ;
: fo-dots? ( a n -- f )   2dup s" ." compare 0= >r  s" .." compare 0= r> or ;

: fo-copy-file ( -- f )
   fo-sp r/o open-file if drop 0 exit then to fo-in
   fo-dp w/o create-file if drop fo-in close-file drop 0 exit then to fo-out
   -1 to fo-ok
   begin
     fo-cbuf 32768 fo-in read-file
     if drop 0 to fo-ok 0
     else dup 0> if fo-cbuf swap fo-out write-file if 0 to fo-ok then fo-ok else drop 0 then then
   0= until
   fo-in close-file drop  fo-out close-file if 0 to fo-ok then  fo-ok ;   \ a .lug is written there
: fo-mkdir-dp ( -- f )
   fo-dp fo-in-lug? if fo-dp ['] vfs-mkdir catch if 2drop then
   else fo-dp drop 493 fo-sys-mkdir drop then
   fo-dp fo-folder? ;
: fo-copy-node ( -- f )
   fo-sp fo-lug?  fo-sp fo-folder? 0= or if fo-copy-file exit then
   fo-mkdir-dp 0= if 0 exit then
   fo-sp open-dir if drop 0 exit then
   -1 swap                                     ( ok dh )
   begin dup read-dir dup while                ( ok dh a n )
     2dup fo-dots? if 2drop else
       fo-child if
         1 +to fo-d  recurse  -1 +to fo-d      ( ok dh flag )
         rot and swap
       else swap drop 0 swap then
     then
   repeat 2drop close-dir drop ;
: fo-first-entry ( -- a n )   \ a name of the folder fo-sp but . and .., 0 0 for none
   fo-sp open-dir if drop 0 0 exit then
   begin dup read-dir dup while
     2dup fo-dots? if 2drop else
       255 min >r fo-nbuf r@ cmove  close-dir drop  fo-nbuf r> exit
     then
   repeat 2drop close-dir drop 0 0 ;
: fo-rmdir-sp ( -- f )   \ the emptied folder fo-sp; in a .lug it is an entry name/, when there is one
   fo-sp fo-in-lug? 0= if fo-sp drop fo-sys-rmdir 0= exit then
   fo-sp s" " fo-join delete-file drop  fo-sp fo-folder? 0= ;   \ dir n "" fo-join: dir/
: fo-delete-node ( -- f )
   fo-sp delete-file 0= if -1 exit then          \ a file, or a link: never what it points to
   fo-sp fo-folder? 0= if 0 exit then
   begin fo-first-entry dup while
     fo-child 0= if 0 exit then
     1 +to fo-d  recurse  -1 +to fo-d
     0= if 0 exit then
   repeat 2drop
   fo-rmdir-sp ;

: fo-copy ( src n dst n -- f )   fo-start 0= if 0 exit then  fo-copy-node ;
: fo-delete ( a n -- f )   2dup 2dup fo-start >r 2drop r> 0= if 0 exit then  fo-delete-node ;
: fo-mkdir ( a n -- f )   2dup 2dup fo-start >r 2drop r> 0= if 0 exit then  fo-mkdir-dp ;
: fo-move ( src n dst n -- f )
   2over 2over fo-start 0= if 2drop 2drop 0 exit then
   fo-sp fo-in-lug?  fo-dp fo-in-lug? or   \ in a .lug there is no rename: copy, then delete
   if 2drop 2drop else rename-file 0= if -1 exit then then
   fo-copy-node 0= if 0 exit then
   fo-delete-node ;
[defined] internals [if] previous [then]

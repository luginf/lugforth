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

( lug-turnkey: a program and the files it uses, into one container )
\   lug-turnkey game.fs my_game                  makes my_game.lug
\   lug-turnkey game.fs my_game levels/ a.png    with more files and folders
\   lug-turnkey game.fs my_game --bin            and a copy of lugforth named my_game
\   lug-turnkey game.fs my_game --icon logo.png  the picture of the container, as icon.png
\                                               (without it, the icon.png beside game.fs)
\ The words take the rest of their line. From a shell:
\   lugforth -e lug-turnkey game.fs my_game --bin -e bye
\
\ The sources are read, not run: include, needs, require, lib-needs, s" x" included, the
\ libraries behind opengl, sdl2-abc..., and every s" string that names a file that is there
\ (from the folder of the source, else from the current one). A name built while the program
\ runs cannot be seen: give it after the name of the container.
\ In the container the files keep their places below the folder they all share, the files of
\ lib/ go in lib/, and a main.fs starts the program.

also posix also internals definitions

\ ---- the list of the files: whole name on the disk, name in the container ("" when not yet known)
600 constant tk-max
create tk-from tk-max 2* cells allot
create tk-kind tk-max cells allot   ( 0 a file of the project, 1 a file of lib/, 2 a library of a zip )
create tk-data tk-max 2* cells allot   ( the text of a library of a zip )
variable tk-cwd-used   ( a file was found, or given, from the current folder )
variable tk-n
: tk-name ( i -- a n )   2* cells tk-from + 2@ ;
: tk-copy ( a n -- a2 n2 )   ( a copy that stays )
   dup >r  r@ 1+ allocate throw  dup >r swap cmove  r> r> ;
create tk-abs-buf 4200 allot
: tk-whole ( a n -- a2 n2 )   ( the whole name, without . and .. )
   2dup vfs-absolute? if vfs-normalize else vfs-here vfs-join then ;
: tk-folder? ( a n -- f )   ( a container is a file here )
   2dup vfs-lug? if 2drop 0 exit then  open-dir if drop 0 else close-dir drop -1 then ;
: tk-there? ( a n -- f )   ( a file that can be read, not a folder )
   2dup tk-folder? if 2drop 0 exit then
   r/o open-file if drop 0 else close-file drop -1 then ;
: tk-known? { a n -- f }
   tk-n @ 0 ?do a n i tk-name compare 0= if -1 unloop exit then loop 0 ;
: tk-add { a n kind }   ( a whole name )
   a n tk-known? if exit then
   tk-n @ tk-max >= if ." lug-turnkey: too many files" cr -1 throw then
   a n tk-copy  tk-n @ 2* cells tk-from + 2!
   kind tk-n @ cells tk-kind + !   1 tk-n +! ;

\ ---- what could not be found, or will not work from the container
variable tk-warned
: tk-warn ( -- )   1 tk-warned +!  ."   warning: " ;

\ ---- reading a source
: tk-slurp { a n -- b m }
   a n r/o open-file throw { fh }
   fh file-size throw drop { m }
   m 1+ allocate throw { b }
   b m fh read-file throw  to m
   fh close-file throw  b m ;
variable tk-p   variable tk-end   ( the text being read )
: tk-more? ( -- f )   tk-p @ tk-end @ < ;
: tk-char ( -- c )   tk-p @ c@  1 tk-p +! ;
: tk-blank? ( c -- f )   33 < ;
: tk-word ( -- a n )   ( the next word, n is 0 at the end )
   begin tk-more? if tk-p @ c@ tk-blank? else 0 then while 1 tk-p +! repeat
   tk-p @
   begin tk-more? if tk-p @ c@ tk-blank? 0= else 0 then while 1 tk-p +! repeat
   tk-p @ over - ;
: tk-upto { c -- a n }   ( the text up to the character c, which is passed )
   tk-p @ { s }
   begin tk-more? if tk-p @ c@ c <> else 0 then while 1 tk-p +! repeat
   s tk-p @ s - ( a n )   tk-more? if 1 tk-p +! then ;
: tk-lower ( c -- c )   dup [char] A [char] Z 1+ within if 32 + then ;
: tk-is { a n b m -- f }   ( the same word, case aside )
   n m <> if 0 exit then
   n 0 ?do a i + c@ tk-lower b i + c@ tk-lower <> if 0 unloop exit then loop -1 ;
: tk-ends { a n b m -- f }   n m < if 0 exit then  a n m - + m b m tk-is ;

\ ---- the files of lib/
create tk-short 100 allot
create tk-zipname 110 allot
: tk-zip-add { e en b m }
   e en tk-known? if exit then
   b m tk-n @ 2* cells tk-data + 2!   e en 2 tk-add ;
: tk-zipped { a n b m }   ( the library a n, whose text b m is in a zip: it goes in too )
   s" lib/" tk-zipname swap cmove   a tk-zipname 4 + n cmove   ( a may be tk-short )
   tk-zipname n 4 + b m tk-zip-add ;
: tk-lib-name { a n }   ( a file of lib/ by its name, from a folder or from a zip )
   a n lib-wanted 2!
   lib-find if lib-found tk-whole 1 tk-add exit then
   lib-zip dup if a n 2swap tk-zipped exit then  2drop
   tk-warn ." no " a n type ."  in lib/" cr ;
: tk-lib { a n }   ( lib-needs name, with or without .fs )
   n 90 > if exit then
   a tk-short n cmove
   a n s" .fs" tk-ends 0= if s" .fs" tk-short n + swap cmove  n 3 + to n then
   tk-short n tk-lib-name ;
: tk-implied { a n }   ( the words of the language whose code is in lib/ )
   a n s" opengl" tk-is if s" gl.fs" tk-lib-name then
   a n s" x11" tk-is if s" x11.fs" tk-lib-name then
   a n s" graphics" tk-is if s" x11_graphics.fs" tk-lib-name  s" x11.fs" tk-lib-name then
   a n s" writhdeck" tk-is if s" writhdeck.fs" tk-lib-name then
   a n s" visual" tk-is if s" visual.fs" tk-lib-name then
   a n s" blocks-editor" tk-is if s" blocks_editor.fs" tk-lib-name then
   a n s" gfx-tic80" tk-is if s" tic80.fs" tk-lib-name then
   a n s" sdl2-abc" tk-is a n s" gfx-abc" tk-is or if
      s" abc.fs" tk-lib-name  s" sdl2_abc.fs" tk-lib-name then ;

\ ---- the names a source gives
2variable tk-dir   ( the folder of the source being read )
: tk-in-dir ( a n -- a2 n2 )   ( the whole name of a n, from the folder of the source )
   2dup vfs-absolute? if vfs-normalize else tk-dir 2@ vfs-join then ;
: tk-named { a n must }   ( a file a source names: must, it is included )
   n 0= n 1000 > or if exit then
   a n vfs-absolute? if
      must if tk-warn ." a whole path stays outside the container: " a n type cr then exit then
   a n tk-in-dir 2dup tk-there? if 0 tk-add exit then 2drop
   a n tk-whole 2dup tk-there? if 0 tk-add -1 tk-cwd-used ! exit then 2drop
   must if tk-warn ." not found: " a n type cr then ;
: tk-asset? { a n -- f }   ( looks like the name of a file of data )
   a n s" .png" tk-ends  a n s" .bmp" tk-ends or  a n s" .txt" tk-ends or
   a n s" .wav" tk-ends or  a n s" .mid" tk-ends or  a n s" .sf2" tk-ends or
   a n s" .ttf" tk-ends or  a n s" .abc" tk-ends or  a n s" .fs" tk-ends or ;
: tk-string { a n }   ( a s" string: the word that follows says what it is for )
   tk-p @ { back }
   tk-word { w wn }
   w wn s" included" tk-is  w wn s" required" tk-is or if a n -1 tk-named exit then
   w wn s" lib-include" tk-is  w wn s" lib-path" tk-is or if a n tk-lib-name exit then
   back tk-p !
   a n tk-there? a n vfs-absolute? 0= and  a n tk-in-dir tk-there? a n vfs-absolute? 0= and or
   if a n 0 tk-named exit then
   n 0= if exit then  a c@ [char] . = if exit then   ( ".mid" alone is an ending, not a name )
   a n tk-asset? if tk-warn ." named but not found: " a n type cr then ;
: tk-token { a n }   ( one word of a source )
   a n s" \" tk-is if 10 tk-upto 2drop exit then
   a n s" (" tk-is  a n s" .(" tk-is or if [char] ) tk-upto 2drop exit then
   a n s" char" tk-is  a n s" [char]" tk-is or  a n s" '" tk-is or  a n s" [']" tk-is or
   a n s" :" tk-is or if tk-word 2drop exit then
   a n r| ."| tk-is  a n r| z"| tk-is or  a n r| r"| tk-is or  a n r| abort"| tk-is or
   if [char] " tk-upto 2drop exit then
   a n r| s"| tk-is if 1 tk-p +!  [char] " tk-upto tk-string exit then
   a n s" include" tk-is  a n s" needs" tk-is or  a n s" require" tk-is or
   if tk-word -1 tk-named exit then
   a n s" lib-needs" tk-is if tk-word dup if tk-lib else 2drop then exit then
   a n tk-implied ;
: tk-twin ( a n -- b n )   ( the same text in a buffer of its own )
   dup 1+ allocate throw  swap  2dup >r >r  cmove  r> r> ;
: tk-text ( i -- b m )   ( the text of the file i, in a buffer of its own )
   dup cells tk-kind + @ 2 = if 2* cells tk-data + 2@ tk-twin else tk-name tk-slurp then ;
: tk-scan { i }   ( reads the source i )
   i tk-name dirname tk-dir 2!
   i tk-text { b m }
   b tk-p !  b m + tk-end !
   begin tk-word dup while
      tk-token
   repeat 2drop   b free drop ;
: tk-scan-all ( -- )   ( the list grows while it is read )
   0 begin dup tk-n @ < while
      dup tk-name s" .fs" tk-ends if dup tk-scan then
      1+
   repeat drop ;

\ ---- files and folders given by hand
: tk-add-file { a n }
   a n tk-there? if a n 0 tk-add else tk-warn ." not found: " a n type cr then ;
defer tk-add-path
: tk-add-entry { e en a n }   ( the entry e of the folder a n )
   e c@ [char] . = if exit then   ( no hidden file, nor . and .. )
   e en a n vfs-join tk-copy tk-add-path ;
: tk-add-folder { a n }
   a n open-dir throw { dh }
   begin dh read-dir dup while a n tk-add-entry repeat 2drop
   dh close-dir drop ;
: (tk-add-path) ( a n -- )
   tk-whole tk-copy 2dup tk-folder? if tk-add-folder else tk-add-file then ;
' (tk-add-path) is tk-add-path

\ ---- the places in the container
2variable tk-root
: tk-under? { a n r rn -- f }   n rn > if a rn r rn compare 0= else 0 then ;
create tk-cwd 4200 allot   variable tk-cwd#
: tk-cwd$ ( -- a n )   tk-cwd tk-cwd# @ ;   ( the current folder, with its last / )
: tk-cwd! ( -- )
   vfs-here dup tk-cwd# !  tk-cwd swap cmove
   tk-cwd$ + 1- c@ [char] / <> if [char] / tk-cwd$ + c!  1 tk-cwd# +! then ;
: tk-root! ( -- )   ( the folder that every file of the project shares, with its last / )
   0 tk-name dirname tk-root 2!
   tk-n @ 0 ?do
      i cells tk-kind + @ 0= if
         begin i tk-name tk-root 2@ tk-under? 0= tk-root 2@ nip 1 > and while
            tk-root 2@ dirname tk-root 2!
         repeat
      then
   loop
   tk-cwd-used @ if
      begin tk-cwd$ tk-root 2@ tk-under? tk-cwd$ tk-root 2@ compare 0= or 0= tk-root 2@ nip 1 > and while
         tk-root 2@ dirname tk-root 2!
      repeat
   then ;
create tk-entry 4200 allot   variable tk-entry#
: tk-e+ ( a n -- )   dup >r tk-entry tk-entry# @ + swap cmove  r> tk-entry# +! ;
: tk-base ( a n -- a2 n2 )   2dup dirname nip /string  over c@ [char] / = if 1 /string then ;
: tk-entry! ( i -- a n )   ( the name in the container of the file i )
   0 tk-entry# !
   dup cells tk-kind + @ 2 = if tk-name exit then
   dup cells tk-kind + @ if s" lib/" tk-e+  tk-name tk-base tk-e+
   else tk-name  tk-root 2@ nip /string  tk-e+ then
   tk-entry tk-entry# @ ;

\ ---- the container
create tk-lug 4200 allot   variable tk-lug#
: tk-lug$ ( -- a n )   tk-lug tk-lug# @ ;
create tk-part 4200 allot   variable tk-part#
: tk-part$ ( -- a n )   tk-part tk-part# @ ;
: tk-put ( d dn e en -- )   tk-part$ lug-put ;
create tk-list 30000 allot   variable tk-list#
: tk-l+ ( a n -- )
   dup tk-list# @ + 29999 > if 2drop exit then
   dup >r tk-list tk-list# @ + swap cmove  r> tk-list# +! ;
create tk-nl 10 c,
create tk-main 4400 allot   variable tk-main#
: tk-m+ ( a n -- )   dup >r tk-main tk-main# @ + swap cmove  r> tk-main# +!  ;
2variable tk-start   ( the program, as named in the container )
: tk-data-line ( a n -- )   ( a folder of the container for the data, with or without its last / )
   dup if 2dup + 1- c@ [char] / = if 1- then then
   s\" s\" " tk-m+  tk-m+  s\" \" vfs-data-in\n" tk-m+ ;
: tk-main! ( -- )   ( the main.fs that starts the program )
   0 tk-main# !
   s\" \\ made by lug-turnkey\nalso internals\n[defined] vfs-data-in [if]\n" tk-m+
   tk-start 2@ dirname tk-data-line
   tk-cwd-used @ if
      tk-cwd$ tk-root 2@ nip /string  2dup tk-start 2@ dirname compare if tk-data-line else 2drop then
   then
   s\" [then]\nprevious\ns\" " tk-m+
   tk-start 2@ tk-m+
   s\" \" included\n" tk-m+ ;
: tk-mine? ( -- f )   ( the container of that name was made by lug-turnkey, or there is none )
   tk-lug$ tk-there? 0= if -1 exit then
   tk-lug$ s" turnkey.txt" lug-get >r 2drop r> ;
: tk-sound? { a n -- f }
   a n s" .wav" tk-ends  a n s" .mid" tk-ends or  a n s" .sf2" tk-ends or
   a n s" .mp3" tk-ends or  a n s" .ogg" tk-ends or  a n s" .ttf" tk-ends or ;
: tk-name-in { i -- a n }   ( the name of the file i in the container, main.fs being ours )
   i tk-entry! tk-copy 2dup s" main.fs" compare if exit then
   i 0= if 2drop s" lug-app.fs" exit then   ( the program itself: the new main.fs takes its name )
   2drop ." lug-turnkey: a second main.fs, " i tk-name type cr -1 throw ;
create tk-in tk-max 2* cells allot   ( the names in the container )
: tk-in@ ( i -- a n )   2* cells tk-in + 2@ ;
: tk-twice { i j }
   i tk-in@ j tk-in@ compare if exit then
   ." lug-turnkey: two files would be " i tk-in@ type ." : " j tk-name type ."  and " i tk-name type cr -1 throw ;
: tk-name! { k }
   k tk-name-in k 2* cells tk-in + 2!
   k 0 ?do i k tk-twice loop ;
: tk-names ( -- )   tk-n @ 0 ?do i tk-name! loop ;
: tk-store { b m e en }   ( the text b m goes in as e )
   b m e en tk-put  b free drop
   e en tk-l+  tk-nl 1 tk-l+   ."   " e en type cr ;
: tk-write { i }   ( the file i goes in )
   i tk-in@ { e en }
   i 0= if e en tk-start 2! then
   i tk-text e en tk-store
   e en tk-sound? if
      tk-warn ." sounds and fonts are read by C libraries, not from a container: ship "
      i tk-name tk-base type ."  beside it" cr then ;

\ ---- a copy of lugforth under the name of the container
: tk-magic? ( -- f )   ( the four bytes at pad: ELF or Mach-O )
   pad c@ 127 =  pad 1+ c@ [char] E = and  pad c@ $cf = or  pad c@ $ca = or ;
: tk-head { fh -- f }   pad 4 fh read-file throw 4 =  fh close-file drop  if tk-magic? else 0 then ;
: tk-program? { a n -- f }   ( the file is a program, or not there )
   a n tk-folder? if 0 exit then
   a n r/o open-file if drop -1 else tk-head then ;
: tk-copy-to { a n b m }   ( the text b m is the program a n )
   a n delete-file drop
   a n w/o create-file throw { fh }
   b m fh write-file throw  fh close-file throw  b free drop
   a n s>z 493 lib-chmod drop   ( 0755 )
   ."   and " a n type ." , a copy of lugforth that runs it" cr ;
: tk-binary { a n }
   lib-exe-dir 2drop
   lib-self 2@ tk-whole tk-copy { s sn }
   s sn a n compare 0= if ." lug-turnkey: " a n type ."  is the lugforth that runs" cr exit then
   a n tk-program? 0= if tk-warn a n type ."  is there and is not a program: no copy of lugforth" cr exit then
   a n s sn tk-slurp tk-copy-to ;
\ ---- icon.png at the root of the container: its picture
2variable tk-icon   ( the file it comes from, "" for none )
variable tk-icon-next
: tk-png-head ( b m -- f )   4 < if drop 0 exit then
   dup c@ 137 =  over 1+ c@ [char] P = and  over 2 + c@ [char] N = and  swap 3 + c@ [char] G = and ;
: tk-png? ( a n -- f )   2dup tk-there? 0= if 2drop 0 exit then  tk-slurp tk-png-head ;
: tk-icon! ( a n -- )   tk-whole tk-copy tk-icon 2! ;
: tk-icon-default ( -- )   ( without --icon, the icon.png beside the program )
   tk-icon 2@ nip if exit then
   s" icon.png" 0 tk-name dirname vfs-join tk-copy
   2dup tk-there? if tk-icon 2! else 2drop then ;
: tk-icon-one { k }   ( a file of the project already goes in as icon.png )
   k tk-in@ s" icon.png" compare if exit then
   k tk-name tk-icon 2@ compare if
      ." lug-turnkey: icon.png is already " k tk-name type cr -1 throw then
   0 0 tk-icon 2! ;
: tk-icon-check ( -- )
   tk-icon-next @ if ." lug-turnkey: --icon needs a PNG file" cr -1 throw then
   tk-icon-default
   tk-icon 2@ nip 0= if exit then
   tk-icon 2@ tk-png? 0= if ." lug-turnkey: not a PNG file: " tk-icon 2@ type cr -1 throw then
   tk-n @ 0 ?do i tk-icon-one loop ;
: tk-icon-write ( -- )
   tk-icon 2@ nip 0= if exit then
   tk-icon 2@ tk-slurp s" icon.png" tk-store ;

variable tk-bin
: tk-arg { a n }
   tk-icon-next @ if 0 tk-icon-next !  a n tk-icon! exit then
   a n s" --icon" compare 0= if -1 tk-icon-next ! exit then
   a n s" --bin" compare 0= if -1 tk-bin ! exit then
   -1 tk-cwd-used !  a n tk-add-path ;
: tk-run { p pn o on }
   0 tk-n !  0 tk-warned !  0 tk-cwd-used !  0 tk-list# !  0 tk-icon-next !  0 0 tk-icon 2!
   o on s" .lug" tk-ends if on 4 - to on then
   on 0= if ." lug-turnkey: lug-turnkey program.fs name [files] [--bin]" cr exit then
   o on tk-whole tk-copy to on to o
   o tk-lug on cmove  s" .lug" tk-lug on + swap cmove  on 4 + tk-lug# !
   tk-lug tk-part on 4 + cmove  s" .new" tk-part on 4 + + swap cmove  on 8 + tk-part# !
   p pn tk-whole 2dup tk-there? 0= if ." lug-turnkey: no program " p pn type cr 2drop exit then
   0 tk-add
   begin >in @ #tib @ < while bl parse dup if tk-arg else 2drop then repeat
   tk-mine? 0= if ." lug-turnkey: " tk-lug$ type ."  is there and was not made by lug-turnkey" cr exit then
   tk-scan-all
   tk-cwd!  tk-root!
   tk-names  tk-icon-check
   tk-part$ delete-file drop
   ." lug-turnkey: " tk-lug$ type cr
   tk-n @ 0 ?do i tk-write loop
   tk-icon-write
   tk-main!  tk-main tk-main# @ s" main.fs" tk-put
   tk-list tk-list# @ s" turnkey.txt" tk-put
   tk-part$ tk-lug$ rename-file throw
   tk-n @ 0 u.r ."  files"
   tk-warned @ if ." , " tk-warned @ 0 u.r ."  warnings" then cr
   tk-bin @ if o on tk-binary then ;

also forth definitions previous
: lug-turnkey ( "program" "name" [ "file" ... ] -- )
   0 tk-bin !
   bl parse { p pn }  bl parse { o on }
   p pn o on tk-run ;

only forth definitions

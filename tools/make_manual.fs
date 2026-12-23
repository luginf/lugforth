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

\ Builds docs/en/MANUAL.md and docs/fr/MANUAL_fr.md, the whole manual in one file, from its
\ chapters: the names listed in docs/CHAPTERS, as docs/en/NAME.md and docs/fr/NAME_fr.md, one
\ after the other with a note at the top that the file is generated. The chapters are the files to
\ edit; the manual is rebuilt after each change of one of them. Standard Forth only: the same file
\ runs under lugforth, lugforth-mini and gforth. Run it from the root of the source tree:
\
\   lugforth -e include tools/make_manual.fs -e make-manuals bye
\   gforth tools/make_manual.fs -e "make-manuals bye"
\
\ make-manuals              writes both manuals
\ manual-to  ( a n fr? -- )  writes one: the output path, false for English, true for French
\                            (lugforth -e include tools/make_manual.fs -e "s\" /tmp/m.md\" 0 manual-to" bye)

decimal
create mm-line 200 allot
create mm-path 400 allot   variable mm-path#
variable mm-in   variable mm-out   variable mm-fid   variable mm-buf   variable mm-len   variable mm-first
2variable mm-dir   2variable mm-suf

: mm+ ( a n -- )   \ adds to the path being made
   mm-path mm-path# @ + swap dup mm-path# +! move ;
: mm-write ( a n -- )   mm-out @ write-file throw ;
: mm-nl ( -- )   s\" \n" mm-write ;
: mm-slurp ( a n -- )   \ the whole file, in mm-buf, mm-len bytes
   2dup 2>r r/o open-file if drop ." make_manual: cannot read " 2r> type cr -38 throw then
   2r> 2drop mm-fid !
   mm-fid @ file-size throw drop dup mm-len !  allocate throw mm-buf !
   mm-buf @ mm-len @ mm-fid @ read-file throw drop
   mm-fid @ close-file throw ;
: mm-copy ( a n -- )   \ the text of a file, ending with a line end
   mm-slurp  mm-buf @ mm-len @ mm-write
   mm-len @ 0> if mm-buf @ mm-len @ 1- + c@ 10 <> if mm-nl then then
   mm-buf @ free throw ;
: mm-build ( a n -- a2 n2 )   \ the path of the chapter called a n, in the language set
   0 mm-path# !  mm-dir 2@ mm+  mm+  mm-suf 2@ mm+  s" .md" mm+  mm-path mm-path# @ ;

: mm-header-en ( -- )   \ each string stays short: a string of s\" is cut at 255 characters
   s\" <!-- GENERATED FILE, DO NOT EDIT: built by tools/make_manual.fs from the chapters of docs/CHAPTERS\n" mm-write
   s\" (docs/en/01_INTRO.md, 02_QUICKSTART.md...). Edit a chapter, then run:\n" mm-write
   s\" lugforth -e include tools/make_manual.fs -e make-manuals bye -->\n\n" mm-write
   s\" > **This file is generated.** It is the whole manual in one file, built from the numbered\n" mm-write
   s\" > chapters of [`docs/en/`](.) listed in [`docs/CHAPTERS`](../CHAPTERS) (`01_INTRO.md`,\n" mm-write
   s\" > `02_QUICKSTART.md`, ...). Do not edit it: change a chapter, then run\n" mm-write
   s\" > `lugforth -e include tools/make_manual.fs -e make-manuals bye`.\n\n" mm-write ;
: mm-header-fr ( -- )
   s\" <!-- FICHIER GÉNÉRÉ, NE PAS ÉDITER : construit par tools/make_manual.fs à partir des chapitres\n" mm-write
   s\" de docs/CHAPTERS (docs/fr/01_INTRO_fr.md, 02_QUICKSTART_fr.md...). Modifier un chapitre, puis :\n" mm-write
   s\" lugforth -e include tools/make_manual.fs -e make-manuals bye -->\n\n" mm-write
   s\" > **Ce fichier est généré.** C'est le manuel entier en un seul fichier, construit à partir des\n" mm-write
   s\" > chapitres numérotés de [`docs/fr/`](.) listés dans [`docs/CHAPTERS`](../CHAPTERS)\n" mm-write
   s\" > (`01_INTRO_fr.md`, `02_QUICKSTART_fr.md`, ...). Ne pas l'éditer : modifier un chapitre, puis\n" mm-write
   s\" > lancer `lugforth -e include tools/make_manual.fs -e make-manuals bye`.\n\n" mm-write ;

: mm-chapters ( -- )   \ every name of docs/CHAPTERS, a blank line between two chapters
   -1 mm-first !
   s" docs/CHAPTERS" r/o open-file throw mm-in !
   begin mm-line 190 mm-in @ read-line throw while
      dup 0> if
         mm-line c@ [char] # <> if
            mm-first @ 0= if mm-nl then  0 mm-first !
            mm-line swap mm-build mm-copy
         else drop then
      else drop then
   repeat drop
   mm-in @ close-file throw ;
: manual-to ( a n fr? -- )   \ the manual in the file a n: English, or French when fr? is true
   if s" docs/fr/" mm-dir 2!  s" _fr" mm-suf 2! else s" docs/en/" mm-dir 2!  s" " mm-suf 2! then
   w/o create-file throw mm-out !
   mm-suf 2@ nip if mm-header-fr else mm-header-en then
   mm-chapters
   mm-out @ close-file throw ;
: make-manuals ( -- )
   s" docs/en/MANUAL.md" 0 manual-to
   s" docs/fr/MANUAL_fr.md" -1 manual-to
   ." wrote docs/en/MANUAL.md and docs/fr/MANUAL_fr.md" cr ;

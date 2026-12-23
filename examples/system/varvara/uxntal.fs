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

( An Uxntal assembler, in Forth: the same ROMs as uxnasm )
\
\ Uxntal is the assembly language of Uxn (https://wiki.xxiivv.com/site/uxntal.html).
\ This file reads a .tal file and writes the .rom (and the .rom.sym file of the
\ labels), byte for byte what uxnasm writes: tools/ ROMs of this folder can be
\ built here, with nothing else installed.
\
\   lugforth examples/system/varvara/uxntal.fs input.tal output.rom
\
\ or from Forth:  assemble-file ( a n -- )  then  save-rom ( a n -- ); assemble-text
\ ( a n -- ) takes the source from memory, rom-bytes ( -- a n ) is the result
\
\ Runes: | $ @ & # . , ; = : - _ ! ? " ( ) [ ] { } % ~ and the 32 opcodes with
\ their modes 2 k r. Two passes in one: the references to labels are patched at
\ the end, so a label may be used before it is defined. Macros are stored as
\ slices of the source (the text is never freed). `~file` includes a file, found
\ from the working directory like uxnasm does. Standard words only, but the
\ last lines (argv, terminate) that make the command.

vocabulary uxntal  also uxntal definitions

$10000 constant rom-size
create rom rom-size allot
variable ptr          \ the address where the next byte goes ($100 at the start)
variable rlen         \ the end of what was written
variable n-macros

( ---- the pool of names: every name is copied here, once ---- )

$40000 constant pool-size
create pool pool-size allot
variable pool#
: pool, ( a n -- off )   \ copy, and the offset of the copy
   dup pool# @ + pool-size > abort" uxntal: too many names"
   dup >r  pool pool# @ + swap cmove  pool# @ r> pool# +! ;

( ---- the dictionary: labels, and macros under the name "%macro" ---- )

\ an entry: name offset, name length, value, second value, next in the bucket
4096 constant hsize
create htab hsize cells allot
$4000 constant max-ents
create ents max-ents 5 * cells allot
variable nents
: ent ( i -- e )   1- 5 cells * ents + ;    \ the entry number i, from 1
: e-val ( e -- a )   2 cells + ;
: e-aux ( e -- a )   3 cells + ;
: hash ( a n -- h )   5381 swap 0 ?do over i + c@ swap 33 * + loop nip hsize 1- and ;
: ent= ( a n e -- f )
   >r  dup r@ cell+ @ = if  r@ @ pool + over compare 0=  else 2drop 0 then  r> drop ;
: find-ent ( a n -- e | 0 )
   2dup hash cells htab + @
   begin dup while
     >r 2dup r@ ent ent= if 2drop r> ent exit then
     r> ent 4 cells + @
   repeat nip nip ;
: add-ent ( a n -- e )
   nents @ max-ents = abort" uxntal: too many labels"
   2dup hash >r  dup >r  pool,
   1 nents +!  nents @ ent  swap over !
   r> over cell+ !
   0 over e-val !  0 over e-aux !
   r> cells htab + dup @ 2 pick 4 cells + !
   nents @ swap !  ;

( ---- the source being read: a slice, with the macros and includes nesting ---- )

variable sa   variable sn
: eat ( -- )   1 sa +!  -1 sn +! ;
: skip-blank ( -- )   begin sn @ 0> if sa @ c@ 33 < else 0 then while eat repeat ;
: next-token ( -- a n )   \ n is 0 at the end of the slice
   skip-blank  sa @ 0
   begin sn @ 0> if sa @ c@ 32 > else 0 then while eat 1+ repeat ;

: fail ( msg-a msg-n tok-a tok-n -- )
   cr ." uxntal: " 2swap type ." : " type cr  -1 throw ;

: skip-comment ( -- )   \ after the ( token, up to its matching )
   1 begin
     next-token dup 0= abort" uxntal: a comment is not closed"
     2dup s" (" compare 0= if 2drop 1+
     else s" )" compare 0= if 1- then then
   dup 0= until drop ;

( ---- numbers, names, bytes ---- )

: dig ( c -- n )   dup [char] 9 > if [char] a - 10 + else [char] 0 - then ;
: hexval ( a n -- u )   0 rot rot 0 ?do dup i + c@ dig rot 16 * + swap loop drop ;
: hexchar? ( c -- f )   dup [char] 0 [char] 9 1+ within swap [char] a [char] f 1+ within or ;
: hex? ( a n -- f )
   dup 0= if 2drop 0 exit then
   true rot rot 0 ?do dup i + c@ hexchar? rot and swap loop drop ;

: put ( b -- )
   ptr @ $100 < abort" uxntal: writing in the zero page"
   ptr @ rom-size = abort" uxntal: writing after the end of memory"
   $ff and dup ptr @ rom + c!  1 ptr +!  if ptr @ rlen @ max rlen ! then ;   \ trailing zeros do not count
: put2 ( n -- )   dup 8 rshift put put ;

create scope 128 allot   variable scope#
create nbuf 256 allot    variable nbuf#
: nb-add ( a n -- )   dup >r  nbuf nbuf# @ + swap cmove  r> nbuf# +! ;
: scoped ( a n -- a' n' )   \ the name after & or /, in the scope: scope/name
   0 nbuf# !  scope scope# @ nb-add  s" /" nb-add  nb-add  nbuf nbuf# @ ;
: slash-at ( a n -- k )   \ the place of the first slash, else n
   dup 0 ?do over i + c@ [char] / = if 2drop i unloop exit then loop nip ;
: set-scope ( a n -- )   \ the scope is the name up to a slash
   2dup slash-at nip  128 min  dup scope# !  scope swap cmove ;

variable lam#
create lam-stack 64 cells allot   variable lam-sp
create lbuf 8 allot
: nibble ( n -- c )   $f and dup 10 < if [char] 0 + else 10 - [char] a + then ;
: lam-name ( n -- a n )   \ the label of an anonymous lambda, as uxnasm names it: lambda and two hex digits
   $ce lbuf c!  $bb lbuf 1+ c!
   dup 4 rshift nibble lbuf 2 + c!  nibble lbuf 3 + c!  lbuf 4 ;
: full-name ( a n -- a' n' )   \ a reference or definition name, with &sub, /sub and { resolved
   dup 0= abort" uxntal: a rune without a name"
   over c@ [char] & = if 1 /string scoped exit then
   over c@ [char] / = if 1 /string scoped exit then
   2dup s" {" compare 0= if
     2drop  lam# @ lam-sp @ cells lam-stack + !  1 lam-sp +!  1 lam# +!
     lam# @ 1- lam-name exit then ;
: lam-close ( -- )
   lam-sp @ 0= abort" uxntal: } without {"
   -1 lam-sp +!  lam-sp @ cells lam-stack + @ lam-name  ;

( ---- the references, patched at the end ---- )

$8000 constant max-refs
create refs max-refs 4 * cells allot   variable nrefs
: add-ref ( a n rune -- )   \ the reference is to patch at the address ptr
   nrefs @ max-refs = abort" uxntal: too many references"
   >r  full-name  dup >r pool,
   nrefs @ 4 * cells refs +  swap over !
   r> over cell+ !
   r> over 2 cells + !
   ptr @ swap 3 cells + !
   1 nrefs +! ;

variable r-a  variable r-rune
: patch-at ( v a -- )   \ a byte of a reference: it counts in the length, zero or not
   over $ff and over rom + c!  1+ rlen @ max rlen ! drop ;
: patch1 ( v -- )   r-a @ patch-at ;
: patch2 ( v -- )   dup 8 rshift patch1  $ff and r-a @ 1+ patch-at ;
: rel ( v -- d )   r-a @ - 2 - ;
: patch-ref ( rec -- )
   >r  r@ @ pool +  r@ cell+ @  2dup find-ent
   dup 0= if drop s" unknown label" 2swap fail then
   >r 2drop  1 r@ e-aux !  r@ e-val @  r> drop
   r@ 2 cells + @ r-rune !  r> 3 cells + @ r-a !
   r-rune @ [char] . = r-rune @ [char] - = or if patch1 exit then
   r-rune @ [char] , = r-rune @ [char] _ = or if
     rel dup -128 < over 127 > or abort" uxntal: a relative reference is too far"
     patch1 exit then
   r-rune @ [char] ; = r-rune @ [char] = = or r-rune @ [char] : = or if patch2 exit then
   rel patch2 ;
: resolve ( -- )   nrefs @ 0 ?do i 4 * cells refs + patch-ref loop ;

( ---- the opcodes ---- )

: ops-tab ( -- a )   s" INCPOPNIPSWPROTDUPOVREQUNEQGTHLTHJMPJCNJSRSTHLDZSTZLDRSTRLDASTADEIDEOADDSUBMULDIVANDORAEORSFT" drop ;
variable oa  variable on
: opbase ( a -- n )   \ 1 to 31 for INC to SFT, -1 if a is not one
   oa !  -1  31 0 do ops-tab i 3 * + 3 oa @ 3 compare 0= if drop i 1+ leave then loop ;
: modebit ( c -- bit )
   dup [char] 2 = if drop $20 exit then
   dup [char] r = if drop $40 exit then
   [char] k = if $80 exit then  0 ;
variable mb
: modebits ( a n -- bits | -1 )
   0 mb !
   0 ?do dup i + c@ modebit dup 0= if 2drop -1 unloop exit then mb @ or mb ! loop
   drop mb @ ;
: opcode ( a n -- byte true | false )
   dup 3 < over 16 > or if 2drop false exit then
   on ! oa !
   oa @ 3 s" LIT" compare 0= if
     oa @ 3 + on @ 3 - modebits dup 0< if drop false exit then $80 or true exit then
   on @ 3 = if
     oa @ 3 s" BRK" compare 0= if 0 true exit then
     oa @ 3 s" JCI" compare 0= if $20 true exit then
     oa @ 3 s" JMI" compare 0= if $40 true exit then
     oa @ 3 s" JSI" compare 0= if $60 true exit then
   then
   oa @ opbase dup 0< if drop false exit then
   oa @ 3 + on @ 3 - modebits dup 0< if 2drop false exit then
   or true ;

create kbuf 130 allot
: macro-key ( a n -- a' n' )   [char] % kbuf c!  dup >r kbuf 1+ swap cmove  kbuf r> 1+ ;
: macro? ( a n -- e | 0 )   macro-key find-ent ;
: rune-char? ( c -- f )   \ a character that starts a rune: it cannot start a name
   0 swap  s" |$@&#.,;=:-_!?()[]{}%~" 0 ?do 2dup i + c@ = if rot drop -1 rot rot then loop 2drop ;
: check-name ( a n -- a n )   \ a label or a macro: not a rune, not a number, not an opcode
   2dup drop c@ rune-char? if s" name invalid (starts like a rune)" 2swap fail then
   2dup hex? if s" name invalid (looks like a number)" 2swap fail then
   2dup opcode if drop s" name invalid (an opcode)" 2swap fail then ;
: def-label ( a n -- )
   check-name
   2dup macro? if drop s" duplicate name (a macro)" 2swap fail then
   2dup find-ent if s" duplicate label" 2swap fail then
   add-ent ptr @ swap e-val ! ;

( ---- files ---- )

: slurp ( a n -- a2 n2 )
   2dup r/o open-file if drop s" cannot open" 2swap fail then
   >r 2drop
   r@ file-size throw drop dup allocate throw swap
   2dup r@ read-file throw drop
   r> close-file throw ;

( ---- the tokens ---- )

variable m-start  variable m-depth  variable m-end
: def-macro ( a n -- )   \ %name ( comment ) { body }
   check-name  2dup find-ent if drop s" duplicate name (a label)" 2swap fail then
   macro-key 2dup find-ent if s" duplicate macro" 2swap fail then
   add-ent >r  1 n-macros +!
   begin next-token 2dup s" (" compare 0= while 2drop skip-comment repeat
   s" {" compare abort" uxntal: a macro body starts with {"
   sa @ m-start !  1 m-depth !
   begin
     next-token dup 0= abort" uxntal: a macro is not closed"
     over c@ [char] ( = over 1 = and if 2drop skip-comment
     else
       2dup 1- + c@ [char] { =  2 pick c@ [char] " <> and  if 1 m-depth +! then   \ { and ?{ !{ ;{ open a lambda
       over c@ [char] } = if -1 m-depth +! then
       m-depth @ 0= if sa @ over - m-end ! then
       2drop
     then
     m-depth @ 0=
   until
   m-start @ r@ e-val !   m-end @ m-start @ -  r> e-aux ! ;

defer token ( a n -- )
: eval-text ( a n -- )
   sn @ >r  sa @ >r  sn !  sa !
   begin next-token dup while token repeat 2drop
   r> sa !  r> sn ! ;

: arg-value ( a n -- u )   \ a hex number, or a label defined before
   2dup hex? if hexval exit then
   2dup full-name find-ent dup if e-val @ nip nip exit then drop
   s" not a number or a known label" 2swap fail ;
: lit-hex ( a n -- )   \ after #
   2dup hex? 0= if s" invalid hex literal" 2swap fail then
   dup 2 = if hexval $80 put put exit then
   dup 4 = if hexval $a0 put put2 exit then
   s" a literal has 2 or 4 digits" 2swap fail ;
: ref1 ( a n rune -- )   $80 put  add-ref 0 put ;          \ LIT and a byte
: ref2 ( a n rune -- )   $a0 put  add-ref 0 put 0 put ;     \ LIT2 and a short
: raw1 ( a n rune -- )   add-ref 0 put ;
: raw2 ( a n rune -- )   add-ref 0 put 0 put ;
: jump ( a n op rune -- )   swap put  add-ref 0 put 0 put ;  \ JMI, JCI, JSI and a short

: def-at ( a n -- )   2dup set-scope  def-label ;
variable tc
: do-token ( a n -- )
   over c@ tc !
   tc @ [char] ( = if 2drop skip-comment exit then
   tc @ [char] [ = tc @ [char] ] = or if 2drop exit then
   tc @ [char] ~ = if 1 /string slurp eval-text exit then
   tc @ [char] % = if 1 /string def-macro exit then
   tc @ [char] | = if 1 /string arg-value ptr ! exit then
   tc @ [char] $ = if 1 /string arg-value ptr +! exit then
   tc @ [char] @ = if 1 /string def-at exit then
   tc @ [char] & = if full-name def-label exit then
   tc @ [char] } = if 2drop lam-close def-label exit then
   tc @ [char] # = if 1 /string lit-hex exit then
   tc @ [char] " = if 1 /string dup 0= abort" uxntal: an empty string" over + swap ?do i c@ put loop exit then
   tc @ [char] . = if 1 /string [char] . ref1 exit then
   tc @ [char] , = if 1 /string [char] , ref1 exit then
   tc @ [char] ; = if 1 /string [char] ; ref2 exit then
   tc @ [char] = = if 1 /string [char] = raw2 exit then
   tc @ [char] : = if 1 /string
     ." Deprecated rune :" 2dup type ." , use =" 2dup type cr  [char] : raw2 exit then
   tc @ [char] - = if 1 /string [char] - raw1 exit then
   tc @ [char] _ = if 1 /string [char] _ raw1 exit then
   tc @ [char] ! = if 1 /string $40 [char] ! jump exit then
   tc @ [char] ? = if 1 /string $20 [char] ? jump exit then
   2dup macro? dup if nip nip dup e-val @ swap e-aux @ eval-text exit then drop
   tc @ [char] / = if   \ /name: a macro of the scope, as Drifblim has (%scope/name { ... })
     2dup full-name macro? dup if nip nip dup e-val @ swap e-aux @ eval-text exit then drop
   then
   2dup opcode if nip nip put exit then
   2dup hex? if
     dup 2 = if hexval put exit then
     dup 4 = if hexval put2 exit then
     s" hexadecimal invalid" 2swap fail
   then
   $60 32 jump ;
' do-token is token

( ---- the whole job ---- )

variable n-labels
: reset ( -- )
   rom rom-size erase  htab hsize cells erase
   $100 ptr !  0 rlen !  0 pool# !  0 nents !  0 nrefs !  0 n-macros !
   0 scope# !  0 lam# !  0 lam-sp ! ;
: unused? ( e -- f )   \ a label never used, not a device name (capital letter)
   dup e-aux @ 0= swap @ pool + c@ dup [char] A < swap [char] Z > or and ;
: warn-unused ( -- )
   nents @ 1+ 1 ?do
     i ent dup @ pool + c@ [char] % <> if
       dup unused? if ." -- Unused label: " dup @ pool + over cell+ @ type cr then
     then drop
   loop ;
: assemble-text ( a n -- )   \ a source in memory is assembled into rom
   reset  eval-text
   lam-sp @ if cr ." uxntal: { without }" cr -1 throw then
   resolve ;
: assemble-file ( a n -- )   \ the .tal file a n is assembled into rom
   slurp assemble-text ;
: count-labels ( -- n )
   0 nents @ 1+ 1 ?do i ent @ pool + c@ [char] % <> if 1+ then loop ;
: rom-bytes ( -- a n )   rom $100 +  rlen @ $100 - 0 max ;
: save-rom ( a n -- )
   w/o create-file throw >r  rom-bytes r@ write-file throw  r> close-file throw ;
create w2 2 allot   variable sym-fid
: save-sym ( a n -- )   \ the symbols: address, name and a zero byte, for each label
   w/o create-file throw sym-fid !
   nents @ 1+ 1 ?do
     i ent dup @ pool + c@ [char] % <> if
       dup e-val @ dup 8 rshift w2 c!  w2 1+ c!
       w2 2 sym-fid @ write-file throw
       dup @ pool + over cell+ @ sym-fid @ write-file throw
       0 w2 c!  w2 1 sym-fid @ write-file throw
     then drop
   loop  sym-fid @ close-file throw ;
: .percent ( n -- )   \ n in hundredths
   100 /mod 0 .r [char] . emit  dup 10 < if [char] 0 emit then 0 .r ;
: summary ( a n -- )
   ." Assembled " type ."  in " rlen @ $100 - 0 max dup 0 .r ."  bytes("
   10000 * rom-size $100 - 2/ + rom-size $100 - / .percent ." % used), "
   count-labels 0 .r ."  labels, " n-macros @ 0 .r ."  macros." cr ;
create obuf 300 allot
: sym-path ( a n -- a' n' )   dup >r  obuf swap cmove  s" .sym" obuf r@ + swap cmove  obuf r> 4 + ;
: uxntal-files ( in-a in-n out-a out-n -- )
   2>r  assemble-file warn-unused
   2r@ save-rom  2r@ sym-path save-sym  2r> summary ;

[defined] terminate [if]   \ lugforth: the command
: uxntal-main ( -- )
   argc 4 < if ." usage: lugforth uxntal.fs input.tal output.rom" cr 1 terminate then
   2 argv 3 argv uxntal-files  0 terminate ;
[undefined] tal-library [if] uxntal-main [then]
[then]

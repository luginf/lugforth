\ Tests of filer_ops.fs, in a folder of /tmp/claude/ made and removed here:
\   lugforth examples/utils/filer_ops_tests.fs
include filer_ops.fs

0 value tn   0 value tfail
: t= ( got expected -- )   1 +to tn  2dup <> if 1 +to tfail ." FAIL test " tn . ." got " over . ." expected " dup . cr then 2drop ;
: str= ( a n b m -- )   compare 0= -1 t= ;

create root 200 allot   0 value root#
create pbuf 800 allot   0 value pflip   \ two buffers: a command often takes two paths
: path ( a n -- a' n' )
   root root# 2swap fo-join  dup >r  pflip 400 * pbuf + dup >r  swap cmove  r> r>  pflip 1 xor to pflip ;
s" /tmp/claude/filer_ops_test" root swap dup to root# cmove
: put ( text n file n -- )   path w/o create-file drop >r r@ write-file drop r> close-file drop ;
: slurp ( file n -- a n )   path r/o open-file drop >r  here 200 r@ read-file drop  r> close-file drop  here swap ;
s" /tmp/claude" fo-mkdir drop
root root# fo-delete drop
root root# fo-mkdir -1 t=

\ paths
s" /a/b" s" /a" fo-inside? -1 t=     s" /a" s" /a" fo-inside? -1 t=
s" /ab" s" /a" fo-inside? 0 t=       s" /a" s" /a/b" fo-inside? 0 t=
s" /etc" s" /" fo-inside? -1 t=
s" /x" s" y" fo-join s" /x/y" str=   s" /" s" y" fo-join s" /y" str=

\ a file: copy, move, delete
s" hello" s" a.txt" put
s" a.txt" path s" b.txt" path fo-copy -1 t=
s" b.txt" slurp s" hello" str=
s" b.txt" path s" c.txt" path fo-move -1 t=
s" b.txt" path fo-exists? 0 t=
s" c.txt" slurp s" hello" str=
s" c.txt" path fo-delete -1 t=   s" c.txt" path fo-exists? 0 t=
s" nothing" path fo-delete 0 t=

\ a big file, over the 32 K buffer
0 value bigf
: big ( -- )   s" big.bin" path w/o create-file drop to bigf
   100000 0 do s" 0123456789" bigf write-file drop loop  bigf close-file drop ;
big
s" big.bin" path s" big2.bin" path fo-copy -1 t=
s" big2.bin" path r/o open-file drop dup file-size drop drop swap close-file drop  1000000 t=

\ a tree: copy, move, delete
s" d" path fo-mkdir -1 t=   s" d/e" path fo-mkdir -1 t=   s" d/e/f" path fo-mkdir -1 t=
s" deep" s" d/e/f/x.txt" put   s" top" s" d/t.txt" put
s" d" path s" d2" path fo-copy -1 t=
s" d2/e/f/x.txt" slurp s" deep" str=   s" d2/t.txt" slurp s" top" str=
s" d2" path s" d3" path fo-move -1 t=
s" d2" path fo-exists? 0 t=   s" d3/e/f/x.txt" slurp s" deep" str=
s" d3" path fo-delete -1 t=   s" d3" path fo-exists? 0 t=
s" d" path fo-delete -1 t=    s" d" path fo-exists? 0 t=

\ a folder into itself is the window's to refuse; the depth limit stops a loop
root root# fo-delete -1 t=

\ .lug containers: a zip is a folder; the .lug file itself stays a file
also posix z" chmod" 2 sysfunc t-chmod previous
root root# fo-mkdir -1 t=
s" one" s" p.lug/a.txt" put   s" two" s" p.lug/imp/b.txt" put
s" p.lug" path fo-lug? -1 t=   s" p.lug" path fo-folder? -1 t=   s" p.lug/a.txt" path fo-lug? 0 t=
s" p.lug/a.txt" path fo-in-lug? -1 t=   s" p.lug" path fo-in-lug? 0 t=
s" p.lug/a.txt" path fo-size 3 t=   s" p.lug/imp" path fo-folder? -1 t=
s" p.lug" path s" q.lug" path fo-copy -1 t=
s" q.lug" path fo-lug? -1 t=   s" q.lug/imp/b.txt" slurp s" two" str=
s" p.lug" path fo-size  s" q.lug" path fo-size t=
s" q.lug" path fo-delete -1 t=   s" q.lug" path fo-exists? 0 t=
\ a folder without an entry of its own
s" p.lug/imp" path fo-delete -1 t=   s" p.lug/imp" path fo-exists? 0 t=
s" p.lug/a.txt" slurp s" one" str=
\ a folder of the disk into the container and back
s" d" path fo-mkdir -1 t=   s" d/e" path fo-mkdir -1 t=   s" deep" s" d/e/x.txt" put
s" d" path s" p.lug/d" path fo-move -1 t=
s" d" path fo-exists? 0 t=   s" p.lug/d/e/x.txt" slurp s" deep" str=
s" p.lug/d" path s" p.lug/d2" path fo-move -1 t=   s" p.lug/d" path fo-exists? 0 t=
s" p.lug/d2" path s" back" path fo-move -1 t=   s" back/e/x.txt" slurp s" deep" str=
s" p.lug/d2" path fo-exists? 0 t=
\ an empty folder made in the container, then deleted
s" p.lug/new" path fo-mkdir -1 t=   s" p.lug/new" path fo-folder? -1 t=
s" p.lug/new" path fo-delete -1 t=   s" p.lug/new" path fo-exists? 0 t=
\ a container that cannot be written: the source of a move stays (not tried as root)
s" keep" s" k.txt" put
s" p.lug" path drop 256 t-chmod drop
s" p.lug/probe" path w/o create-file nip [if]
s" k.txt" path s" p.lug/k.txt" path fo-move 0 t=   s" k.txt" slurp s" keep" str=
s" back" path s" p.lug/back" path fo-move 0 t=     s" back/e/x.txt" slurp s" deep" str=
[then]
s" p.lug" path drop 420 t-chmod drop
\ the current folder
s" p.lug" path fo-cd -1 t=   s" a.txt" fo-size 3 t=   s" .." fo-cd -1 t=   fo-here root root# str=
root root# fo-delete -1 t=

\ ordinary zips: written as a stream (sizes after the data), and encrypted
also posix z" system" 1 sysfunc t-system previous
create zcmd 400 allot   0 value zcmd#
: z+ ( a n -- )   dup >r zcmd zcmd# + swap cmove r> +to zcmd# ;
: sh ( a n -- )   0 to zcmd#  s" cd /tmp/claude/filer_ops_test && " z+ z+  0 zcmd zcmd# + c!  zcmd t-system drop ;
root root# fo-mkdir -1 t=
s" one" s" a.txt" put   s" two" s" b.txt" put
s" command -v zip >/dev/null && zip -q - a.txt b.txt | cat > S.ZIP; zip -q -P x enc.zip a.txt" sh
s" S.ZIP" path fo-exists? [if]
s" S.ZIP" path fo-lug? -1 t=   s" S.ZIP/a.txt" slurp s" one" str=
s" S.ZIP/a.txt" path fo-delete -1 t=   s" S.ZIP/b.txt" slurp s" two" str=
s" three" s" S.ZIP/c.txt" put   s" S.ZIP/c.txt" slurp s" three" str=
s" unzip -tqq S.ZIP >/dev/null 2>&1 && touch ok" sh   s" ok" path fo-exists? -1 t=
s" enc.zip" path fo-size   s" enc.zip/a.txt" path fo-delete 0 t=
s" enc.zip/a.txt" path r/o open-file nip 0<> -1 t=
s" b.txt" path s" enc.zip/b.txt" path fo-move 0 t=   s" b.txt" slurp s" two" str=
s" enc.zip" path fo-size t=
[then]
root root# fo-delete -1 t=

\ only where an archive can be written: an older lugforth has no containers
s" /tmp/claude/filer_ops_test" fo-mkdir drop
s" probe.zip/a" path w/o create-file 0= [if] close-file drop
\ the copy kept while an archive is rewritten
root root# fo-mkdir -1 t=
s" one" s" s.zip/a.txt" put   s" two" s" s.zip/b.txt" put
s" s.zip.saving" path fo-exists? 0 t=
s" left" s" s.zip.saving" put
s" s.zip/a.txt" path fo-delete 0 t=   s" s.zip/a.txt" slurp s" one" str=
s" s.zip.saving" slurp s" left" str=
s" s.zip.saving" path fo-delete -1 t=
s" s.zip/a.txt" path fo-delete -1 t=   s" s.zip/b.txt" slurp s" two" str=
s" s.zip.saving" path fo-exists? 0 t=
root root# fo-delete -1 t=

\ a read-only archive: refused, nothing left beside it, a move into it keeps the source
root root# fo-mkdir -1 t=
s" one" s" r.zip/a.txt" put   s" keep" s" src.txt" put
s" chmod 400 r.zip" sh
s" src.txt" path s" r.zip/in.txt" path rename-file 0<> -1 t=
s" src.txt" path fo-exists? -1 t=
s" r.zip.saving" path fo-exists? 0 t=   s" r.zip.saving~" path fo-exists? 0 t=
root root# fo-delete -1 t=
[else] drop [then]
s" /tmp/claude/filer_ops_test" fo-delete drop
: report   tfail 0= if ." PASS " tn . ." tests" else ." FAILED " tfail . then cr ;
report
bye

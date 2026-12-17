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
: report   tfail 0= if ." PASS " tn . ." tests" else ." FAILED " tfail . then cr ;
report
bye

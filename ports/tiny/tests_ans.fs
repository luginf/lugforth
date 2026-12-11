\ Read after core.fs and ans.fs. A failed check prints its line.
variable fails
: check   = 0= if source type cr  1 fails +! then ;
1 2 3 2 pick 1 check 2drop drop
1 2 3 2 roll 1 check 2drop
: c1   case 4 of 1 endof 5 of 2 endof 0 swap endcase ;   4 c1 1 check  5 c1 2 check  9 c1 0 check
10 value v   1 +to v   v 11 check
: t7   7 throw ;   ' t7 catch 7 check
: t0   5 ;   ' t0 catch 0 check 5 check
defer d   ' t0 is d   d 5 check
s" abc" s" abd" compare -1 check
s" hello world" s" o w" search -1 check nip 7 check
s" ab  " -trailing nip 2 check
0 [if] 1 [else] 2 [then] 2 check
1 [if] 3 [else] 4 [then] 3 check
:noname 40 2 + ; execute 42 check
:noname dup if 1- recurse then ; 5 swap execute 0 check
depth 0 check
: end  depth 0= fails @ 0= and if ." ANS TESTS PASSED" else ." ANS TESTS FAILED" then cr ;
end

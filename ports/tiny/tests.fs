\ A few checks that need no test suite. A failed one prints its line.
variable fails
: check   = 0= if source type cr  1 fails +! then ;
3 4 + 7 check
100 7 /mod 14 check 2 check
-7 2 / -4 check
123456789 987654321 * 121932631112635269 check
1 63 lshift 63 rshift 1 check
: s5   0 5 0 do i + loop ;              s5 10 check
: nest 0 3 0 do 3 0 do i j * + loop loop ;   nest 9 check
: lv   10 0 do i 3 = if i unloop exit then loop -1 ;   lv 3 check
: k    create , does> @ ;   5 k five    five 5 check
: f    dup 2 < if else dup 1- recurse swap 2 - recurse + then ;   10 f 55 check
s" abc" nip 3 check
depth 0 check
: end  depth 0= fails @ 0= and if ." TINY TESTS PASSED" else ." TINY TESTS FAILED" then cr ;
end

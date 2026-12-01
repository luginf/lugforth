\ Tests of the lessons:  lugforth examples/lessons/lessons_tests.fs  (ends with PASS)
\ Each lesson is read line by line and each line evaluated with the layers of
\ Lugforth off (layers-base): they use the words of the Forth 2012 standard only.
\ 06_help.fs waits for a key in help-me: it is loaded, not run.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/lessons/" path-buf swap move  path-buf 17 + r@ move
   path-buf r@ 17 + r/o open-file 0= if r> drop exit then drop
   path-buf 17 + r> r/o open-file throw ;
: load-standard ( a n -- )
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
: lesson ( a n -- )   \ loads a lesson with the standard words alone; 0 t= if it loaded
   [defined] layers-base [if] layers-base [then]
   ['] load-standard catch
   [defined] layers-all [if] layers-all [then]
   dup if nip nip then 0 t= ;

s" 01_hello.fs" lesson        s" 02_f.fs" lesson         s" 03_fig.fs" lesson
s" 04_loops.fs" lesson        s" 05_text.fs" lesson      s" 06_help.fs" lesson
s" 07_money.fs" lesson        s" 08_temperature.fs" lesson
90 f>c 32 t=   212 c>f 413 t=   100 c>f 212 t=
s" 09_weather.fs" lesson      s" 10_multiply.fs" lesson
s" 11_calendar.fs" lesson
2024 year leap @ 1 t=   2000 year leap @ 1 t=   2023 year leap @ 0 t=
1950 year julian @ 0 t=   3 first 59 t=   12 first 334 t=
2024 year 5 first julian @ + 7 mod 3 t=   \ 1 May 2024 was a Wednesday
s" 12_trig.fs" lesson
90 sin10k 10000 t=   30 sin10k 5000 t=   0 cos10k 10000 t=   270 sin10k -10000 t=
s" 13_sqrt.fs" lesson
16 isqrt 4 t=   99 isqrt 9 t=   0 isqrt 0 t=   1000000 isqrt 1000 t=
s" 14_radix.fs" lesson        base @ 10 t=
s" 15_ascii.fs" lesson
s" 16_random.fs" lesson
1 seed !  random 38348 t=   100 choose 100 < -1 t=
s" 17_array.fs" lesson        arr 3 rd @ 333 t=
s" 18_does.fs" lesson         xyz 333 t= 222 t= 111 t=

depth 0 t=
cr tfail @ 0= [if] .( PASS ) tn @ . cr [else] .( FAILED ) tfail @ . cr [then]
bye

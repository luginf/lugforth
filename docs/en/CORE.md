# The core words by example

Forth is learned by trying. Each example below is one line: type it
after the prompt `>` and Lugforth answers on the next line (the answers
shown here come from a real run). The part after `\` is only a comment
for you. Change a number, swap two words, break it: the stack never
bites.

## The stack

Every word takes its arguments from the stack and leaves its results on
it. `.s` shows the whole stack without changing it: the number between
`<>` is how many items it holds, the top is on the right.

```
> 1 2 3 .s                                \ three numbers pushed
<3> 1 2 3

> 1 2 dup .s                              \ dup copies the top
<3> 1 2 2

> 1 2 drop .s                             \ drop throws the top away
<1> 1

> 1 2 swap .s                             \ swap exchanges the top two
<2> 2 1

> 1 2 over .s                             \ over copies the second one on top
<3> 1 2 1

\ rot brings the third one to the top
> 1 2 3 rot .s
<3> 2 3 1

> 1 2 3 -rot .s                           \ -rot does the opposite
<3> 3 1 2

> 1 2 nip .s                              \ nip removes the second one
<1> 2

\ tuck copies the top under the second
> 1 2 tuck .s
<3> 2 1 2

> 1 2 3 4 2swap .s                        \ 2swap exchanges two pairs
<4> 3 4 1 2

> 1 2 2dup .s                             \ 2dup copies the top pair
<4> 1 2 1 2

> 0 ?dup .s                               \ ?dup copies only when not zero
<1> 0

> 5 ?dup .s                               \ here it is not zero
<2> 5 5

> 7 8 9 depth .                           \ depth counts the items
3

\ pick copies the item n deep (0 is the top)
> 10 20 30 2 pick .
10

\ >r and r> park a number on the return stack
> : t 1 2 >r 3 r> .s ; t
<3> 1 3 2
```

## Arithmetic and comparisons

Numbers are whole by default. A comparison leaves `-1` for true and `0`
for false, which is why `if` and `and` work on them.

```
> 7 3 + .                                 \ addition
10

> 7 3 - .                                 \ subtraction
4

> 7 3 * .                                 \ multiplication
21

> 7 3 / .                                 \ whole division
2

> 7 3 mod .                               \ the remainder
1

> 7 3 /mod .s                             \ remainder and quotient together
<2> 1 2

\ */ multiplies then divides, without overflow: 10 x 3 / 4
> 10 3 4 */ .
7

> 5 negate .                              \ change the sign
-5

> -5 abs .                                \ absolute value
5

> 3 9 min 3 9 max .s                      \ the smaller and the larger
<2> 3 9

> 5 1+ 5 1- .s                            \ add or take away one
<2> 6 4

> 5 2* 20 2/ .s                           \ double and halve
<2> 10 10

> 3 4 < .                                 \ 3 is less than 4: true
-1

> 3 4 > .                                 \ false
0

> 3 3 = .                                 \ equal
-1

> 3 4 <> .                                \ different
-1

> 0 0= .                                  \ 0= tests for zero
-1

> -3 0< .                                 \ 0< tests for negative
-1

> 12 10 and .                             \ bit by bit: 1100 and 1010 is 1000
8

> 12 10 or .                              \ 1100 or 1010 is 1110
14

> 12 10 xor .                             \ 1100 xor 1010 is 0110
6

> 0 invert .                              \ all the bits flipped
-1

> 1 4 lshift .                            \ shift left: 1 x 2 four times
16

> 256 2 rshift .                          \ shift right: 256 / 4
64

> : t hex 255 . decimal ; t               \ print in hexadecimal
FF
```

## Memory: variables, constants, tables

A variable gives the address of a cell; `@` reads it, `!` writes it. A
constant or a value gives the number itself. `create` makes a name for
the next free memory, and `,` stores a number there.

```
> variable v  5 v !  v @ .                \ ! stores, @ fetches
5

> variable v  5 v !  3 v +!  v @ .        \ +! adds to the cell
8

\ a constant: the name gives the number
> 10 constant ten  ten 2 * .
20

> 5 value n  n .  8 to n  n .             \ a value can be changed with to
5 8

\ a table of three cells; cells converts to bytes
> create tab 10 , 20 , 30 ,  tab 2 cells + @ .
30

\ allot reserves bytes, c! and c@ work on one byte
> create buf 4 allot  65 buf c!  buf c@ .
65

\ fill sets every byte
> create b 4 allot  b 4 42 fill  b 3 + c@ .
42

\ your own kind of word with create ... does>: here an array
> : array create cells allot does> swap cells + ; 5 array a  9 2 a !  2 a @ .
9
```

## Decisions and loops

These words work inside a definition. `if` consumes a flag; `do` takes
the limit and the start; `i` is the loop counter.

```
\ if ... else ... then, nested
> : sign dup 0< if drop ." negative" else 0= if ." zero" else ." positive" then then ; -5 sign cr 0 sign cr 3 sign
negative
zero
positive

> : t 5 0 do i . loop ; t                 \ do ... loop counts from 0 to 4
0 1 2 3 4

> : t 10 0 do i . 3 +loop ; t             \ +loop steps by 3
0 3 6 9

\ j is the counter of the outer loop
> : t 3 1 do 3 1 do j . i . space loop loop ; t
1 1  1 2  2 1  2 2

\ leave leaves the loop early
> : t 10 0 do i 5 = if leave then i . loop ; t
0 1 2 3 4

\ begin ... until repeats until the flag is true
> : t 5 begin dup . 1- dup 0= until drop ; t
5 4 3 2 1

\ begin ... while ... repeat tests in the middle
> : t 1 begin dup 100 < while dup . 2* repeat drop ; t
1 2 4 8 16 32 64

\ case chooses between values
> : name case 1 of ." one" endof 2 of ." two" endof ." other" endcase ; 2 name cr 9 name
two
other
```

## Text

A string is an address and a length. `s"` makes one, `type` prints it,
`."` prints a text directly.

```
\ ." prints a text, inside a definition
> : t ." Hello" ; t
Hello

> s" Forth" type                          \ s" then type
Forth

> s" Forth" nip .                         \ the length of a string
5

\ emit prints one character by its code
> 65 emit 66 emit
AB

> char A .                                \ the code of a character
65

> 3 spaces ." x"                          \ spaces prints blanks
   x

> 42 6 .r                                 \ .r prints a number in a field of 6
    42

> s" hello" 1 /string type                \ /string skips the first characters
ello

> s" abc" s" abd" compare .               \ compare gives -1, 0 or 1
-1

\ walk a string character by character
> : t s" abc" 0 do dup i + c@ emit loop drop ; t
abc
```

## Floating point numbers

Real numbers have their own stack. A number is real when it has an `e`:
`2e`, `1.5e`. `s>f` converts a whole number, `f>s` goes back, and `f.`
prints.

```
> 2e 3e f+ f.                             \ real addition
5.000000

> 1e 3e f/ f.                             \ real division
0.333333

> 2e fsqrt f.                             \ square root
1.414213

> 10 s>f 4 s>f f/ f.                      \ convert whole numbers, then divide
2.500000

> 7.9e f>s .                              \ f>s drops the decimals
7
```

## Making your own words

A definition is only the beginning: Forth lets you create new kinds of
words, choose a behavior later, or write words that write code.

```
> : sq dup * ; 5 sq .                     \ a plain definition
25

\ recurse lets a word call itself: 5 x 4 x 3 x 2 x 1
> : fact dup 1 > if dup 1- recurse * then ; 5 fact .
120

\ create ... does>: each word made keeps its own count
> : counter create 0 , does> dup @ 1+ dup rot ! ; counter n  n . n . n .
1 2 3

\ :noname makes a word without a name; execute runs it
> :noname 3 3 + . ; execute
6

\ ' finds a word, execute runs it: here +
> 2 3 ' + execute .
5

\ defer makes a word whose action is chosen later with is
> defer greet  : hello ." Hello" ; ' hello is greet  greet
Hello

\ immediate and postpone: your own name for if
> : si postpone if ; immediate  : t 1 si ." yes" then ; t
yes

\ local variables, named instead of juggled on the stack
> : area { w h -- a } w h * ; 3 4 area .
12

\ evaluate interprets a string as if typed
> s" 2 3 +" evaluate .
5
```

## Looking inside

Forth is open: you can ask how a word is made and look at memory.

```
> : sq dup * ; see sq                     \ see shows how a word is defined
: sq 
    DUP * 
;

\ dump shows the bytes: the left number is the address, it varies
> create d 65 c, 66 c, 67 c,  d 3 dump
134682232 65 66 67
```

## Going on

Every word of the system, with its stack effect, is listed in the
chapter *Words of Lugforth*. `see name` shows how a word is defined, and
`words` lists the words you can use. More examples, in the same spirit,
are in *Forth is Fun*: <https://gitlab.com/garvalf/forth-is-fun/>.

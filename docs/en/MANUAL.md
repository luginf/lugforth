# Lugforth manual

![](../images/lugforth_logo.png)

## What is Lugforth?

Forth is a small language with a big idea: you build a program by
defining your own words, one on top of the other, and you try each one
at once, at a prompt. Lugforth is a modern Forth made for learning and
for playing: you type `2 3 + .` and get the answer, you type
`graphic` and draw, you type `440 300 beep` and hear a note.

It runs the same way everywhere: on a PC (Linux, Windows, macOS), in a
web browser, on an Android phone, and on boards such as the Raspberry
Pi, the Raspberry Pi Pico and the ESP32. What you learn on one carries
to the others, and a program written on the PC usually runs unchanged
on the rest.

Lugforth is free software (Apache 2.0). It is a fork of ueForth by Brad
Nelson, with 64-bit cells, and it ignores case: `DUP`, `dup` and `Dup`
are the same word.

## How to read this manual

* **Quick start** gets Lugforth running on your machine.
* **Learn** (chapters 1 to 10) is a tutorial. Start at chapter 1 and
  type every example; it needs no other knowledge of Forth.
* **Lugforth at work** (chapters 11 to 15) shows what the system does
  beyond the language: the prompt and the editors, drawing and sound,
  windows and 3D, and the boards. Each chapter stands alone: pick the
  one you want.
* **Reference** lists every word, with a pointer to the files that
  describe them.

**Quick start** [Install](#quick-start) - **Learn** [1 First
steps](#1-first-steps) - [2 The stack](#2-the-stack) - [3 New
words](#3-new-words) - [4 Decisions](#4-decisions) - [5
Loops](#5-loops) - [6 Memory](#6-memory-variables-constants-arrays) -
[7 Text and numbers](#7-text-and-numbers) - [8 Files and
editors](#8-files-and-editors) - [9 When it goes
wrong](#9-when-it-goes-wrong) - [10 Three small
programs](#10-three-small-programs) -
[Answers](#answers-to-the-exercises) - **Lugforth at work** [11 The
prompt](#11-the-prompt-and-its-comforts) - [12 Editors](#12-editors) -
[13 Drawing, sound and games](#13-drawing-sound-and-games) - [14
Windows and 3D](#14-windows-and-3d) - [15 Beyond the
PC](#15-beyond-the-pc)

# Quick start

Everything is on the releases page of the project,
<https://github.com/luginf/lugforth/releases>. The web version needs
nothing at all: open <https://luginf.github.io/lugforth/> and use the
terminal page.

| You have | Do this |
|---|---|
| Linux | Download the AppImage, make it executable (`chmod +x`) and run it: from a terminal you get the prompt, a double click opens the console window. Or take the tarball and run `lugforth`. |
| Windows | Unzip the `windows-x64` archive and run `lugforth.exe`, or double click `lugforth-gui.bat` for the console window. Run it from its own folder. |
| macOS | Unzip the `macos` archive; the first time, right click and Open. The graphics need `brew install sdl2 sdl2_ttf`. |
| Android | Install the APK. Its start screen offers three versions: the terminal (web), the SDL2 games and the native windows. |
| Any browser | Open the site above: no installation, the same prompt and the games run in the page. |
| a Raspberry Pi, a PC, a Pico, an ESP32, DOS | See [chapter 15](#15-beyond-the-pc). |
| the sources | `git clone https://github.com/luginf/lugforth`, then `python3 configure.py && ninja posix`; the program is `out/posix/lugforth`. |

Start `lugforth`. A banner, then the prompt `>`. Type this and press
Enter:

```
> 2 3 + .
5  ok
> : hello ." Hello, Forth!" cr ;
> hello
Hello, Forth!
```

If that works, you are ready for chapter 1. The `examples` folder next
to the program holds games and demos to read and run later:
`lugforth examples/games/gfx_snake.fs` plays Snake.

# Learn

Conventions: what you type follows the prompt `>`; what Lugforth answers
is on the next line or after your input. Case does not matter: `DUP`,
`dup` and `Dup` are the same word. Words are separated by spaces, and
almost anything that is not a space can be part of a word name.

## 1. First steps

Start `lugforth` (see the [Quick start](#quick-start)). You get a banner
and the prompt:

```
Lugforth v2026.12.19.15
=:;============>>
type 'info' for help
 ok
>
```

Type a line and press Enter. Lugforth reads each word, executes it, and
says ` ok` when the line is done.

```
> 2 3 + .
5  ok
```

Forth writes **postfix**: the operands come first, then the operator.
`2 3 +` means "put 2, put 3, add". The `.` word prints the result.
Without it, the result stays unseen:

```
> 2 3 +
 ok
> .
5  ok
```

The 5 waited between the two lines. Where? On the **stack**, the subject
of the next chapter. Arithmetic first:

```
> 10 3 - .
7  ok
> 7 6 * .
42  ok
> 17 5 / .
3  ok
> 17 5 mod .
2  ok
> -7 abs .
7  ok
> 3 9 max .
9  ok
```

All numbers are whole numbers (64 bits). `/` drops the fraction,
rounding toward minus infinity: `-7 2 /` gives `-4`.

A line can hold many words: `1 2 + 3 * .` prints 9, that is
`(1 + 2) * 3`. There are no parentheses and no precedence rules: the
order of the words is the order of the work.

`info` (or `help`) shows the revision and the memory (and the logo, in
the window of `lugforth --gui`), and `bye` leaves.

This tutorial only needs the words of the Forth 2012 standard. The
prompt also finds the editors, the graphics, `ls` and `cd`...; the other
extensions of Lugforth are one layer away: `layers` lists them and
`layers-all` turns them all on (see [Layers in
brief](#layers-in-brief)).

## 2. The stack

Numbers wait on the **stack**. A number you type is pushed; a word like
`+` pops what it needs and pushes its result. `.s` shows the stack
without changing it. The count is in angle brackets, the top of the
stack is on the right:

```
> 1 2 3 .s
<3> 1 2 3  ok
> + .s
<2> 1 5  ok
> . .
5 1  ok
```

Each `.` pops the top number and prints it, so the numbers come out in
reverse order.

Words that rearrange the stack. The comment in parentheses is a **stack
effect**: what is taken before `--`, and what is left after.
`( a b -- b a )` for `swap` means "a below b becomes b below a".

| Word | Stack effect | Action |
|---|---|---|
| `dup` | `( a -- a a )` | copy the top |
| `drop` | `( a -- )` | throw the top away |
| `swap` | `( a b -- b a )` | exchange the two on top |
| `over` | `( a b -- a b a )` | copy the second one to the top |
| `rot` | `( a b c -- b c a )` | bring the third one to the top |
| `nip` | `( a b -- b )` | drop the second |
| `tuck` | `( a b -- b a b )` | copy the top under the second |
| `2dup` | `( a b -- a b a b )` | copy the top pair |
| `2drop` | `( a b -- )` | drop the top pair |

Try each one with `.s`:

```
> 1 2 swap .s
<2> 2 1  ok
> 2drop 5 dup * .
25  ok
```

`dup *` squares a number. Here is the whole idea of Forth: small words
that work on the stack, glued together. Keep a pencil handy, and write
the stack down after each word until it becomes natural.

To empty the stack, use `drop` until `.s` shows `<0>`. `depth` gives the
number of items.

**Exercises**

1. What does `3 4 swap - .` print?
2. What is on the stack after `1 2 3 rot`?
3. Using only the words above, compute `(5 + 3) * (5 - 3)` while typing
   5 only once.

## 3. New words

A **definition** starts with `:` (colon), the name, the body, and ends
with `;` (semicolon). From then on the new word is part of the language.

```
> : square  dup * ;
 ok
> 5 square .
25  ok
```

Always write the stack effect right after the name; the compiler ignores
it, but you will not:

```
: square ( n -- n*n )  dup * ;
: cube ( n -- n*n*n )  dup square * ;
```

A word can use words defined before it. This is **factoring**: when a
phrase appears twice, give it a name. Words are tiny and testable one by
one:

```
> 3 cube .
27  ok
: celsius>f ( c -- f )  9 * 5 / 32 + ;
> 100 celsius>f .
212  ok
```

Two tools to look around:

```
> see square
: square 
    DUP * 
; 
 ok
> words
```

`see` decompiles a word. For a word of C it shows the C code (not in
`lugforth-mini`), for a vocabulary its number of words, for a C library
function its number of arguments; a loader such as `sdl2` shows the
first lines of its source. `words` lists every word of the current
vocabulary, most recent first (your `square` comes first). `\` starts a
comment to the end of the line, and `( ... )` is a comment inside a
line.

Typing a definition at the prompt is fine, but nothing is kept after
`bye`. Chapter 8 shows how to keep your words in a file.

**Exercises**

1. Define `double-sum ( a b -- n )` that gives twice `a + b`.
2. Define `area ( w h -- a )` and use it to define
   `volume ( w h d -- v )`.
3. Define `fahrenheit>c ( f -- c )`, the reverse of `celsius>f`.

## 4. Decisions

A comparison leaves a **flag**: `-1` for true, `0` for false.

```
> 3 4 < .
-1  ok
> 4 3 < .
0  ok
> 3 3 = .
-1  ok
> 5 0= .
0  ok
```

The comparisons are `=`, `<>`, `<`, `>`, `<=`, `>=`, and `0=`, `0<`,
`0>` for a comparison with zero. `and`, `or`, `xor` and `invert` combine
flags.

`if ... then` runs its body when the flag is true. `else` adds the other
case:

```
: sign ( n -- )
  dup 0< if drop ." negative" else
  0= if ." zero" else ." positive" then then ;
> -5 sign
negative ok
> 0 sign
zero ok
> 8 sign
positive ok
```

`if` takes its flag from the stack and consumes it, hence `dup` before
the first test and `drop` in the branch that does not need the number.

For several values of one number, `case`:

```
: kind ( n -- )
  case
    1 of ." one" endof
    2 of ." two" endof
    ." many"
  endcase ;
> 2 kind
two ok
```

> **Control words outside a definition.** `if`, `do`, `begin`, `case`, >
`for` (with `layers-all`: it is in the layer lugforth) and their
partners > also work typed at the prompt, at the top > level of a file
or in an `evaluate`d string: `3 0 do i . loop` prints > `0 1 2`, `1 if
." yes" then` prints `yes`. The structure is compiled > into a temporary
anonymous word, run as soon as it is closed (`loop`, > `then`,
`until`...), then forgotten. It may span several lines, and > stack
items left before it stay available. A structure still open when > an
error occurs is dropped; the next one starts afresh. >
(`common/interpret_control.fs`.)

**Exercises**

1. Define `abs2 ( n -- |n| )` with `if` and `negate`.
2. Define `between? ( n lo hi -- flag )` true when `lo <= n <= hi`.

## 5. Loops

`do ... loop` repeats with a limit and a start:
`limit start do ... loop`. Inside, `i` is the counter.

```
: stars ( n -- )  0 ?do 42 emit loop ;
> 5 stars
***** ok
: table ( n -- )  11 1 do dup i * . loop drop ;
> 7 table
7 14 21 28 35 42 49 56 63 70  ok
```

`42 emit` prints the character with code 42 (`*`). `?do` skips the loop
when the limit equals the start; `do` would run it a whole turn around
the number line. Do not give `?do` a start above the limit either.

* `+loop` adds a step instead of 1: `: t 10 0 do i . 3 +loop ;` prints
  `0 3 6 9`. A negative step counts down: `: t 0 5 do i . -1 +loop ;`
  prints `5 4 3 2 1 0`.
* `leave` leaves the loop at once.
* `j` is the counter of the enclosing loop in nested loops.

When the number of turns is not known in advance, `begin ... until`
loops until the flag is true, and `begin ... while ... repeat` tests at
the start:

```
: countdown ( n -- )  begin dup . 1- dup 0= until drop ;
> 5 countdown
5 4 3 2 1  ok
: gcd ( a b -- g )  begin dup while tuck mod repeat drop ;
> 48 18 gcd .
6  ok
```

A word can call itself with `recurse`:

```
: fact ( n -- n! )  dup 1 > if dup 1- recurse * then ;
> 10 fact .
3628800  ok
```

**Two words named `do`.** `do`, `loop`, `if`, `begin` and the other
control words work at two moments. While a definition is compiled, the
**compiling word** `do` runs at once (it is immediate): it writes a call
to the **runtime word** `DO` into the definition and remembers where the
loop starts, for `loop`. Each time the definition runs, the runtime `DO`
puts the limit and the counter on the return stack. Only the runtime
words stay in the compiled code, and `see` shows them:

```
: compte  5 0 do i . loop ;
> see compte
: compte
    5 0 DO
        I .
    LOOP
;
```

Both have the same name (the case is ignored), as in uEforth: the
compiling word, defined last, is the one found when you type `do`, and
the runtime word is moved to the vocabulary `internalized`. So `see do`
and `see DO` show the compiling word; to see the runtime one, put
`internalized` in the search order (`internals` is in the layer
lugforth: `layers-all` first):

```
> see do
: do
    leaving( POSTPONE DO here
; IMMEDIATE
> layers-all internals internalized see DO forth
C code: DO runs the opcode (DO)
```

`DO ?DO LOOP +LOOP` are written in C on most builds; on the web build
they are Forth words, and the same line shows their definition
(`: DO SWAP R> -rot >R >R >R ;`). gforth does the same with other names:
its runtime word is `(do)`, and its `see` writes it back as `DO`.

**Exercises**

1. Define `sum-to ( n -- sum )` giving `1 + 2 + ... + n`, with a loop.
2. Define `triangle ( n -- )` that prints a triangle of `#` signs of n
   lines (`[char] #` gives the code of `#` inside a definition).
3. Print the multiplication table of 1 to 9 as a grid, using two nested
   loops.

## 6. Memory: variables, constants, arrays

A **variable** is a named cell of memory. Its name pushes its *address*;
`!` stores and `@` fetches.

```
> variable score
> 10 score !
> score @ .
10  ok
> 5 score +!
> score @ .
15  ok
```

`?` is the shortcut for `@ .`. A **constant** is a name for a value that
does not change:

```
> 42 constant answer
> answer .
42  ok
```

A **value** is read like a constant and changed with `to`; handy for a
counter you read often:

```
> 0 value lives
> 3 to lives
> lives .
3  ok
```

An **array** is a `create`d block of memory. A cell is 8 bytes, so use
`cells` to index:

```
create primes  2 , 3 , 5 , 7 , 11 ,      \ , stores a number and moves on
> primes 3 cells + @ .
7  ok
create buf 10 allot                       \ 10 bytes, filled with whatever was there
```

Bytes are fetched with `c@` and stored with `c!`. Memory is not cleared
for you: use `buf 10 erase` or `buf 10 1 fill`.

**Locals** give names to the stack items inside a definition:

```
: hyp2 { a b -- r }  a a *  b b * + ;
> 3 4 hyp2 .
25  ok
```

Declare them at the very top of the word, never inside an `if` or a loop
body.

**Exercises**

1. Make a variable `count` and a word `tick` that adds 1 to it, and
   `.count` that prints it.
2. Fill an array of 5 cells with the squares `0 1 4 9 16` in a loop,
   then print them in another.

## 7. Text and numbers

```
> : hello ." Hello, world!" ;
> hello
Hello, world! ok
```

`."` prints the text up to the closing quote; use it inside definitions.
`s"` gives a string as an address and a length, to be used with `type`:

```
> : greet ( a n -- )  ." Hello, " type ." !" ;
> s" Forth" greet
Hello, Forth! ok
```

Output words: `cr` (new line), `space`, `n spaces`, `n emit` (a
character code), `type`, and `.r` to right-align a number in a field:
`5 3 .r 7 3 .r` prints `  5  7`.

Numbers use the current **base**. `hex` and `decimal` switch it:

```
> 255 hex . decimal
FF  ok
```

More operators: `1+ 1- 2* 2/ negate`, `and or xor`, `lshift rshift`,
`/mod` (remainder and quotient), `*/` (multiply, then divide, without
losing precision: `2 3 4 */` is `2 * 3 / 4`). `u.` prints an unsigned
number: `-1 u.` prints `18446744073709551615`.

Floating point exists too, with its own stack and a trailing `e` on
literals:

```
> 1.5e 2.5e f+ f.
4.000000  ok
```

Arrays of floats (4 bytes each, `sfloats` to index) have words in C
that run over a whole array at once, much faster than a loop in Forth:
`vfill v+ v- v* v/ vscale vaxpy vsqrt vclamp vdot vgather vscatter+`
(the list is in [PRIMITIVES.md](PRIMITIVES.md)). The address of each
array comes first, the count last:

```
create a 3 sfloats allot   create b 3 sfloats allot
> a 3 2e vfill   b 3 0.5e vfill
> a b 3 vdot f.
3.000000  ok
> a b a 3 v+   a sf@ f.                  \ a = a + b
2.500000  ok
```

The cloth of `examples/graphics/cloth.fs` is computed with them.

Random numbers: `n random` gives a number from 0 to n-1. Seed it first,
or you get the same sequence each run: `ms-ticks 1 or rand-seed !`.

## 8. Files and editors

Write your words in a file with any editor, or with Lugforth's own:
`ed mygame.fs` (details in [ed](#ed)). Save with Ctrl+S, quit with
Ctrl+Q. A file is just the text you would type:

```
\ squares.fs
: square ( n -- n*n )  dup * ;
: squares ( n -- )  1+ 1 ?do i square . loop ;
```

Load it, then use the words:

```
> include squares.fs
> 5 squares
1 4 9 16 25  ok
```

`include` is relative to the file that contains it. `needs name` loads a
library once. To run a program directly: `lugforth squares.fs`. Add
`bye` as the last line to exit afterward.

The older way of Forth, source kept in numbered blocks of 1024
characters and edited with `blocks-editor`, works too: see
[Blocks](#blocks).

If a file produces `Error including: file` and nothing else, an error
was thrown while loading: bisect by putting `.` or `.s` lines in the
file to find where it stops.

### Project containers (.lug)

A file whose name ends in `.lug` is a zip that Lugforth treats as a
folder: every file word works inside it, and nothing else is needed
(no `zip` command). It is made by the first write.

```
: save-line ( a n path n -- )
   w/o create-file throw >r  r@ write-line throw  r> close-file throw ;

s" : hello  .( hello from the container ) cr ;"  s" demo.lug/lib/hello.fs" save-line
s" include lib/hello.fs  hello"                  s" demo.lug/main.fs" save-line

ls demo.lug              \ . .. lib main.fs
ls demo.lug/lib          \ . .. hello.fs
include demo.lug/main.fs
```

`lugforth demo.lug` runs `main.fs` of the container, and a relative
`include` inside it stays in the container. After a program started this
way Lugforth prints its banner and gives the prompt; `banner-off` in the
program (or `lugforth -e banner-off -e "include x.fs"`), the option
`--no-banner` (`-q`) or the variable `LUGFORTH_NO_BANNER=1` leaves it
out. `cd demo.lug` enters it: then `ls`, `include`, `ed` and `mkdir` work
on its files with short names, and `cd ..` comes back out. Tab completes
its names. The whole project is one
file to copy or send; `unzip -l demo.lug` reads it too. Files are read
and written with `open-file`, `read-line`, `write-file`, `delete-file`,
`rename-file` (also to or from the disk) and the folders with
`open-dir`. Details and limits: `docs/en/dev/FEATURES.md`.

## 9. When it goes wrong

| Message | Meaning |
|---|---|
| `ERROR: foo NOT FOUND!` | the word `foo` is not defined (typo, or not loaded yet) |
| `STACK UNDERFLOW` | a word wanted more numbers than the stack held |
| `Error including: file` | an error stopped the loading of that file |

After an error Lugforth empties the stack and gives the prompt back. A
few habits save hours:

* Write the stack effect first and check it with `.s` after each test.
* Test every word alone before using it in another.
* `see word` shows what was really compiled.
* A word that leaves the stack changed, or takes more than it should, is
  the cause of most bugs.

## 10. Three small programs

**FizzBuzz.** Numbers 1 to 15; multiples of 3 give Fizz, of 5 give Buzz,
of both FizzBuzz.

```
: fizzbuzz ( -- )
  16 1 do
    i 15 mod 0= if ." FizzBuzz " else
    i 3 mod 0= if ." Fizz " else
    i 5 mod 0= if ." Buzz " else
    i . then then then
  loop ;
> fizzbuzz
1 2 Fizz 4 Buzz Fizz 7 8 Fizz Buzz 11 Fizz 13 14 FizzBuzz  ok
```

**A sieve of Eratosthenes.** An array of flags, one byte per number;
striking out the multiples of each prime found. Note the test before
`?do`: for `i * i` above the limit, there is nothing to strike and `?do`
must not be entered.

```
50 constant limit
create flags limit allot
: sieve ( -- )
  flags limit 1 fill
  limit 2 do
    flags i + c@ if
      i .
      i i * limit < if
        limit i i * do 0 flags i + c! j +loop
      then
    then
  loop ;
> sieve
2 3 5 7 11 13 17 19 23 29 31 37 41 43 47  ok
```

**A word that takes a word.** `'` (tick) gives the address of a word,
`execute` runs it. This is how Forth passes behavior around:

```
: .name ( -- ) ." Lugforth" ;
: rep ( n xt -- )  swap 0 ?do dup execute space loop drop ;
> 3 ' .name rep
Lugforth Lugforth Lugforth  ok
```

**Where next.** Chapters 11 to 15 show the rest of Lugforth: the
editors, drawing and sound, games, windows and 3D, and the small boards.
Read `examples/games/gfx_snake.fs`, the shortest game, then
`gfx_tetris.fs` and `gfx_breakout.fs`. `ed` and `writhdeck` are written
in Forth too, in `ports/posix/`: reading them shows the same words at a
larger scale. The last part of this manual lists every word. To go
deeper, the classic books are *Starting Forth* and *Thinking Forth* by
Leo Brodie, both free online.

## Answers to the exercises

**2.** (1) `3 4 swap -` gives `4 3 -`, that is 1. (2) `2 3 1`. (3)
`5 dup 3 + swap 3 - * .` prints 16. Check with `.s`.

**3.** (1) `: double-sum ( a b -- n ) + 2* ;` (2)
`: area ( w h -- a ) * ;` then `: volume ( w h d -- v ) >r area r> * ;`,
or with `rot`: `: volume ( w h d -- v ) -rot * * ;` (3)
`: fahrenheit>c ( f -- c ) 32 - 5 * 9 / ;`

**4.** (1) `: abs2 ( n -- |n| ) dup 0< if negate then ;` (2)
`: between? ( n lo hi -- flag ) rot tuck >= -rot <= and ;`

**5.** (1) `: sum-to ( n -- sum ) 0 swap 1+ 1 do i + loop ;`,
`100 sum-to .` prints 5050. (2)
`: triangle ( n -- ) 1+ 1 ?do i 0 ?do [char] # emit loop cr loop ;` (3)
`: grid ( -- ) 10 1 do 10 1 do i j * 3 .r loop cr loop ;`

**6.** (1) `variable count`, `: tick 1 count +! ;`,
`: .count count @ . ;` (2) `create sq 5 cells allot`,
`: fill5 5 0 do i i * sq i cells + ! loop ;`,
`: show5 5 0 do sq i cells + @ . loop ;`

# Lugforth at work

The tutorial taught the language. These chapters show what Lugforth
adds around it. They are independent: read the one you need.

## 11. The prompt and its comforts

**Editing a line.** In a terminal, in the console window and on the
boards, the line you type can be edited: arrows, Home and End move the
cursor, Up and Down bring back the last 64 lines, Ctrl+A and Ctrl+E go
to the start and the end of the line. **Tab
completes** a word, and after `include` it completes a file name.

**Long output.** A command that prints a lot stops at each screenful
with `-- more --`: space shows the next page, Enter one line, `q` stops.
`pager-off` turns this off.

**Running a file.** `lugforth game.fs` loads a file and leaves you at
the prompt; `lugforth -e "1 2 + . cr bye"` runs one line and leaves.
Inside the prompt, `include game.fs` loads a file, and `needs game.fs`
loads it only once.

**The console window.** `lugforth --gui` opens the prompt in a window,
with a TrueType font, the mouse, copy and paste, and a menu behind the
button at the top right (or F10): the examples, the text size, the
colors, the fonts. Ctrl+ and Ctrl- change the size, Alt+Enter goes full
screen. On Android and in the browser the console is already a window.

**Command line.** `lugforth --help` lists the options: `lugforth file.fs`
runs a file, `lugforth -e words...` runs words, `lugforth --gui [file.fs]`
opens the console window. `--zoom 150` (first on the line, or the
variable `LUGFORTH_ZOOM=150`) shows every SDL2 window 150 percent of its
size (50 to 400): the window of the console too, whose text then grows
with it unless a size was chosen in the menu View. `window-zoom` holds
that percentage.

**Finding your way.** `info` shows the banner and a short help,
`words` lists the words, `see name` shows how a word is written. The
reference of every word is the last part of this manual.

### Layers in brief

Lugforth keeps the words of the Forth 2012 standard apart from its own.
A bare prompt knows the standard words (`forth`), the file commands
(`shell`: `ls`, `cd`, `cat`...) and the programs (`apps`: `ed`,
`writhdeck`, `gfx`, `ui`...). The extensions for programs
(`{ locals }`, `r|` strings, tasks...) are one command away:

```
> layers          \ the layers and the other vocabularies
> layers-all      \ turn every layer on
> layers-base     \ the standard words only
```

A file loaded with `include` always sees every layer, so a program
never has to think about it.

### Libraries

A few big libraries are not built in: they are files of the `lib`
folder, read when needed. Most load by themselves when you call their
word (`writhdeck`, `opengl`, `gfx-tic80`). For the others:
`lib-needs httpd.fs` loads a small web server, `lib-needs telnetd.fs`
a Telnet server, `lib-needs pthreads.fs` threads on several cores.

## 12. Editors

Lugforth carries two text editors, for the terminal and the console
window.

### ed

`ed file.fs` opens or creates a file. Code is shown in colors.

| Keys | Action |
|---|---|
| arrows, Home, End, PageUp, PageDown | move |
| Ctrl+arrows | by word |
| Shift+arrows | select |
| Ctrl+C, Ctrl+X, Ctrl+V | copy, cut, paste |
| Ctrl+Z, Ctrl+Y | undo, redo |
| Ctrl+F, F3 | find, find next |
| Ctrl+G | go to a line |
| Ctrl+S, Ctrl+Q | save, quit |
| Ctrl+T | next color theme |

### writhdeck

`writhdeck notes.md` is the same editor turned to writing: the text is
wrapped in a centered column, Markdown and txt2tags are colored, and the
status bar counts your words and your progress toward a daily goal. The
Esc key opens its menu: focus mode (only the current paragraph is
bright), Hemingway mode (no going back), a timer, an outline of the
headings, statistics, replace, autosave. `writhdeck` alone shows a file
browser.

### Blocks

The oldest way of keeping Forth source is the **block**: 1024 characters
in a numbered slot of a file. `use squares.fb` picks the file, `1 list`
shows block 1, `1 load` runs it, and `blocks-editor` edits it with a
screen editor. Files are simpler, but blocks work on every board and
are what the first Forths used.

## 13. Drawing, sound and games

Three families of words, from the simplest to the richest: draw and play
straight from the prompt, write a small program with its own window, or
run one of the games that come with Lugforth. They all use the `gfx`
words, so what you learn at the prompt is what the games use.

### Drawing at the prompt

Type `graphic` once, then draw as on an 8-bit micro: the drawing shows
at once, under the text. `gfx` typed at the prompt does it too.

    graphic
    red color 200 100 50 30 box
    green color 320 240 60 disc
    cyan color 100 300 70 circle
    yellow color 20 20 300 200 line

![A drawing made at the prompt](../images/manual_graphic.png)

The drawing area is 640 by 480 points. The words:

| Word | Effect |
|---|---|
| `red color` | choose the pen color (`black white red green blue yellow cyan magenta orange purple pink brown gray`) |
| `$ff8800 color`, `r g b rgb` | any other color |
| `5 ink` | a color by number, 0 to 15 |
| `x y dot` | one point |
| `x1 y1 x2 y2 line` | a line; `lineto` goes on from the last point |
| `x y w h box`, `x y w h frame` | a filled, an empty rectangle |
| `x y r disc`, `x y r circle` | a filled, an empty circle |
| `x y paint` | fill the area around that point |
| `cls`, `page` | clear the drawing, clear the text |
| `n graphic-zoom` | show the drawing n times bigger |

Nothing stops you from putting these in a word and calling it: that is
how a program is born. A drawing is just a colour and a few numbers.

### Sound at the prompt

Type `sound` in the console window (or `gfx` anywhere else), then:

    440 300 beep                       \ a note: frequency in Hz, length in ms
    s" t140 o4 l8 c d e c e4 g4 r4 >c2" play

`play` reads a melody written in *MML*, the notation of the music
commands of the old BASICs: the letters `c d e f g a b` are the notes,
`#` and `-` sharpen and flatten, a number after a note is its length (4
a quarter, 8 an eighth), `r` is a rest, `o4` chooses the octave (`<` and
`>` go down and up), `t140` the tempo, `v8` the volume and `w1` the
wave. A comma starts another voice, and all the voices play together:

    s" t120 o4 l8 e d c d e e e4, o3 l4 c g c g c2" play

The shape of the sound is chosen with `square triangle saw noise sine`,
and `adsr ( attack decay sustain release -- )` gives each note an
envelope: `10 80 60 120 adsr` is a plucked string, `300 0 100 300 adsr`
a slow swell. `adsr-off` goes back to the plain note and `silence`
stops everything.

### A first program with a window

At the prompt, drawing happens immediately. A program does the same
thing again and again, many times a second: that is the *frame loop*.
Here a red square follows the arrow keys:

```forth
gfx
3 to zoom  320 240 screen        \ 320 x 240 points, shown 3 times bigger
variable x  variable y   100 x !  100 y !

: move ( -- )
  key-left  pressed? if -2 x +! then
  key-right pressed? if  2 x +! then
  key-up    pressed? if -2 y +! then
  key-down  pressed? if  2 y +! then ;

: draw ( -- )  black color cls  red color x @ y @ 20 20 box  flip ;

: run ( -- )  begin events move draw quit? until close-screen ;
run
```

Four ideas are enough: `screen` opens the window, `events` reads the
keyboard and the mouse once per frame, the drawing words paint a hidden
image, and `flip` shows it. `pressed?` asks whether a key is down
(`[char] a pressed?` for a letter), `mouse-x` and `mouse-y` give the
pointer, and `quit?` becomes true when the window is closed.

Going further needs only more words of the same kind: `gfx-image` loads
pictures, `gfx-font` draws text in a TrueType font, `gfx-sound` plays
samples and `gfx-abc` plays tunes written in ABC notation. The complete
list, with the stack effect of every word, is in the chapter *gfx word
reference*.

### Games to read and play

The `examples/games` folder holds complete programs, short enough to
read. Run one with `lugforth examples/games/gfx_breakout.fs`.

![Breakout, 200 lines of Forth](../images/manual_breakout.png)

| Program | What |
|---|---|
| `gfx_snake.fs` | Snake, the shortest: the best one to read first |
| `gfx_breakout.fs`, `gfx_tetris.fs`, `gfx_2048.fs` | the classics |
| `gfx_pacman.fs`, `gfx_digger.fs`, `gfx_loderunner.fs` | arcade games with sprites |
| `gfx_corridor.fs`, `gfx_dungeon.fs`, `gfx_raycaster.fs` | 3D views drawn by the program itself |
| `chess/`, `draughts/`, `qaranta/` | board games against the computer |
| `zmachine.fs` | plays text adventures (Infocom, Inform) |
| `fm/gfx_fm.fs` | a synthesizer you play with a MIDI keyboard |

Most of them also run in the web browser, with touch buttons on a phone:
look for them on the site.

## 14. Windows and 3D

### Native windows

The `ui` words build real windows with buttons, menus, lists, text
boxes and a drawing canvas, using the widgets of the system. A window is
described from top to bottom, then `ui-run` shows it:

```forth
ui
0 value name   0 value answer
: greet   name ui-text@ answer ui-text! ;
: build
  s" Hello" ui-window
    s" Your name:" ui-label
    ui-entry to name
    s" Greet" ['] greet ui-button
    s" " ui-label   ui-last to answer
  s" File" ui-menu[
    s" Quit" ['] ui-quit ui-item
  ]ui-menu ;
build
ui-run
```

The words given to buttons and menus (here `greet`) run when the user
clicks. The same words work in the browser, on Windows and on Android
without any installation; on Linux they need a small library, built once
with `make -C ports/iup`. The chess game of the examples is written this
way: a board drawn on a canvas, menus, buttons, and a Forth engine
behind.

![Chess in a ui window (examples/games/chess/ui_chess.fs)](../images/manual_chess.png)

The other widgets, the dialogs, the canvas and the saving of settings
are in the chapter *Native windows*. Run `lugforth
examples/utils/ui_live.fs` for a small editor where you can type Forth
and see the result in a window.

### 3D

`opengl` draws with the graphics card, on Linux and in the web version.
A program gives a small *shader* (the code that colors each point) and a
list of vertices. This one draws an orange triangle:

```forth
opengl

: vs r|
layout(location = 0) in vec2 place;
void main() { gl_Position = vec4(place, 0.0, 1.0); }
| ;
: fs r|
out vec4 color;
void main() { color = vec4(1.0, 0.6, 0.1, 1.0); }
| ;

create triangle  -0.8e sf, -0.8e sf,  0.8e sf, -0.8e sf,  0e sf, 0.8e sf,
create black  0e sf, 0e sf, 0e sf, 1e sf,

: demo ( -- )
  400 400 gl-screen
  vs fs gl-program gl-use
  triangle 24 gl-buffer drop
  0 2 8 0 gl-pointer
  begin events  black gl-clear  0 3 gl-triangles  gl-flip
  key-esc pressed? quit? or until
  gl-close ;
demo
```

![The triangle](../images/manual_triangle.png)

Loading `.obj` models, matrices and textures are described in the
chapter *3D: the opengl words*.

## 15. Beyond the PC

The same Forth runs on small machines. Each of these has a README in the
`ports` folder of the sources with the exact steps; here is what to
expect.

**Android.** The APK has a start screen with three versions: the
terminal (the web version), the SDL2 games, and the native `ui`
windows. The examples are copied to a folder you can edit. A phone
keyboard bar gives Tab, the arrows and Ctrl.

**In a web page.** The whole system, prompt included, runs in the
browser, and so do the games, with touch controls on a phone. Cells are
32 bits there instead of 64, which only matters for large numbers.

**Raspberry Pi, with no Linux.** Lugforth can start by itself on a
Raspberry Pi 3 (the Pi 4 is supported but less tested): it draws on the
screen, reads the keyboard and the mouse, plays sound, and keeps its
files on the SD card. `make -C ports/rpi run` tries it under QEMU on a
PC first. Alt+F1 to Alt+F4 open four independent terminals.

**PC, with no operating system.** A UEFI program on a FAT USB stick:
start the PC from the stick (F12 on many machines) and you have the
prompt, the `gfx` words, `include` and the editors. `make -C ports/efi
usb` builds the stick image.

**DOS.** `lugforth.exe` for a 386 or better, with graphics, mouse and
Sound Blaster sound: the games run. Tried in DOSBox.

**ESP32.** The ESP32 build, compiled and sent with the Arduino IDE,
gives a prompt on the serial line at 115200 baud, a small file system in
flash (`/spiffs`), an editor, and tunes in ABC notation on a buzzer.

**Raspberry Pi Pico and Pico 2.** The release has a zip with a `.uf2`
file: hold BOOTSEL while plugging the board and copy the file to the
drive that appears. The prompt is on the USB serial port. Files survive
a reset, and tunes play on a pin.

**Other targets.** A Game Boy Advance cartridge with a roguelike, a
module for the TIC-80 fantasy console, `lugforth-mini` (the smallest
Linux build, 110 KB) and a static build with no library are also made:
see the notes in the repository.

# Reference

The chapters that follow list every word, with its stack effect and a
short description.

* **The core words by example**: the fundamental words (stack,
  arithmetic, memory, loops, text, floats), each with an example you can
  type and its real answer.
* **Words of Lugforth**: every word of every vocabulary.
* **gfx word reference**: drawing, keys, sound, images and text.
* **Native windows** and **3D**: the `ui` and `opengl` words.
* **Under the hood**: a short summary of how Lugforth is built, how fast
  it is and where it runs. The detailed notes of the maintainers are in
  the `docs/en/dev` folder of the repository.

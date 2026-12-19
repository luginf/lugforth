# The full manual before the rewrite (kept for the maintainers)

The published manual keeps only what a reader needs; this is the
previous
version with every detail (binaries, ports, build, libraries, layers,
threads...). Lines may be moved back into the manual when useful.

# Lugforth manual (old)

![](../images/lugforth_logo.png)

## Goal

Lugforth is a playground to learn and experiment with Forth, and to
build applications with it: virtual ones, on the PC (Linux, Windows, the
web browser) and on Android, and real ones, on boards such as the
Raspberry Pi Pico and the ESP32 (and on bare Raspberry Pi and PC
hardware). The same language and the same words run everywhere: you try
an idea at the prompt, keep it in a file, and carry it to another
target.

Two parts. **Learn** is a tutorial: start at chapter 1 and type every
example. **Reference** has the details of Lugforth itself (binaries,
editors, examples, ports, building). Word reference:
[docs/en/WORDS.md](WORDS.md); the primitives, in C and in Forth:
[docs/en/PRIMITIVES.md](PRIMITIVES.md). Pitfalls:
[docs/en/dev/PITFALLS.md](dev/PITFALLS.md).

**Learn** [1 First steps](#1-first-steps) - [2 The
stack](#2-the-stack) - [3 New words](#3-new-words) - [4
Decisions](#4-decisions) - [5 Loops](#5-loops) - [6
Memory](#6-memory-variables-constants-arrays) - [7 Text and
numbers](#7-text-and-numbers) - [8 Files and
editors](#8-files-and-editors) - [9 When it goes
wrong](#9-when-it-goes-wrong) - [10 Three small
programs](#10-three-small-programs) -
[Answers](#answers-to-the-exercises)

**Reference** [Layout](#layout) - [Binaries](#binaries) -
[Layers](#layers) - [Console window](#console-window) - [Mini
build](#mini-build) - [Line editing](#line-editing) - [Pager](#pager) -
[ed](#ed) - [writhdeck](#writhdeck) - [Blocks](#blocks) -
[Examples](#examples) - [Varvara](#varvara-running-uxn-roms) - [Bare
metal](#bare-metal) - [DOS](#dos) - [ESP32](#esp32) -
[Building](#building)

# Learn

Conventions: what you type follows the prompt `>`; what Lugforth answers
is on the next line or after your input. Case does not matter: `DUP`,
`dup` and `Dup` are the same word. Words are separated by spaces, and
almost anything that is not a space can be part of a word name.

## 1. First steps

Start `lugforth` (see [Binaries](#binaries) or build it with
`ninja posix`). You get a banner and the prompt:

```
Lugforth v2026.12.19.14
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
`layers-all` turns them all on (see [Layers](#layers)).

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

> **Control words outside a definition.** `if`, `do`, `begin`, `case`,
> `for` (with `layers-all`: it is in the layer lugforth) and their partners
> also work typed at the prompt, at the top
> level of a file or in an `evaluate`d string: `3 0 do i . loop` prints
> `0 1 2`, `1 if ." yes" then` prints `yes`. The structure is compiled
> into a temporary anonymous word, run as soon as it is closed (`loop`,
> `then`, `until`...), then forgotten. It may span several lines, and
> stack items left before it stay available. A structure still open when
> an error occurs is dropped; the next one starts afresh.
> (`common/interpret_control.fs`.)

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
* More traps in [docs/en/dev/PITFALLS.md](dev/PITFALLS.md).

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

**Windows.** `ui` gives buttons, menus, lists, a canvas and a file
selector: in the web version, in the Windows releases, and on Linux and
Haiku once its library is built (`make -C ports/iup`, or on Haiku `make
-C ports/haiku`). See [UI.md](UI.md).

**3D.** `opengl` draws with the graphics card, on Linux and in the web
version. See [GL.md](GL.md).

**Where next.** Games with graphics and sound use the SDL2 words
([GFX.md](GFX.md) is the tour, [GFX-words.md](GFX-words.md) the list
of every word, [GFX-web.md](GFX-web.md) the web build): read
`examples/games/gfx_snake.fs`, the shortest, then `gfx_tetris.fs` and
`gfx_breakout.fs` ([Examples](#examples)). `ed` and `writhdeck` are
written in Forth too, in `ports/posix/`: reading them shows the same
words at a larger scale. For the rest of the language,
[docs/en/WORDS.md](WORDS.md) lists every word with a short description.
To go deeper, the classic books are *Starting Forth* and *Thinking
Forth* by Leo Brodie, both free online.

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

# Reference

## Layout

```
common/      shared core (Forth sources and C headers)
ports/       one directory per platform: posix, web, windows, esp32, pico,
             pico-ice, gba, android, termux, rpi (bare metal: QEMU, Raspberry Pi 3/4), efi (bare x86-64 PC)
examples/    example programs and benchmarks
tools/       build and conversion scripts
docs/        MANUAL.md, WORDS.md, dev/ (notes for developers), pages/ (website), site/ (uEforth pages), images/
lib/         shared Forth libraries (hashing)
attic/       old experiments
```

## Binaries

Pushing a tag such as `v7.0.8.1` (or running
`.github/workflows/release.yml` by hand) builds and publishes them.
In each archive the licenses and notices are in a folder `licenses/`:
those of Lugforth (`LICENSE`, `NOTICE`) and, on Windows, those of SDL2,
SDL2_ttf, SDL2_mixer and IUP.

| Platform | Notes |
|---|---|
| Linux | Tarball and AppImage, built on Debian 10 (glibc 2.27 or newer). The AppImage carries the SDL2 libraries, the examples and a font. From a console it gives the terminal interface; a click on the desktop opens the window of `lugforth --gui` (a terminal if it cannot open). Examples are copied on first run to `~/.local/share/lugforth/examples` (`LUGFORTH_HOME` changes the directory), never overwritten. |
| Android | `lugforth-VERSION-android.apk` (arm64), built by hand with `ports/android/build_apk.sh` and attached to the release. Signed with a debug key kept in `out/android/debug.keystore`: keep that file to be able to update an installed copy. |
| Termux (Android) | No binary: `sh ports/termux/install.sh` builds the terminal Lugforth inside Termux from a git clone and puts it in `$PREFIX/bin` (see `ports/termux/README.md`). `restore` refuses an image saved by another run: Android loads the binary at another address each time. |
| Windows x64 | `lugforth-<version>-windows-x64.zip`: `lugforth.exe`, `SDL2.dll` and `SDL2_ttf.dll` (zlib and FreeType licenses), the Forth bindings in `lib/` and `examples/`. `gfx` and `gfx-font` load them, and `lugforth.exe --gui`, the `lugforth-gui.bat` of the zip (a double click) or `gui` at the prompt open the same console window as on Linux, with its menu, colors, fonts (Consolas) and the Examples menu; its settings are in `%APPDATA%\lugforth`. Tested in CI with the dummy video driver, not yet by the maintainer on a real screen. Run lugforth from its folder. `ls`, `dir`, `cd`, `pwd`, the line editor and `/` or `\` in paths work. `ed`, `writhdeck` and the sound (`play`) are POSIX only. |
| macOS | `lugforth-<version>-macos-universal.zip` (Apple silicon and Intel, macOS 11 or later). Not signed: right click, Open, or `xattr -d com.apple.quarantine lugforth`. Tested in CI on Apple silicon: the prompt, the tests, Tab completion and the SDL2 words (38 tests, headless) after `brew install sdl2 sdl2_ttf` (the libraries are looked up in the system and in `/opt/homebrew/lib`, `/usr/local/lib`, and `/opt/local/lib` for MacPorts). The console window has been used on Intel with MacPorts. `smooth-font` takes Menlo, SF Mono or Monaco from `/System/Library/Fonts`. The editors and sockets have not been tried. |
| Haiku, RenkuOS | No binary: build from a git clone with `./configure.py && ninja posix` (`pkgman install python3.12 ninja`, and a `python3` command; 64 bits only). Tested on RenkuOS only, a fork of Haiku: the prompt, the tests, the editors and most SDL2 examples. MIDI files and ABC tunes are refused there; sockets are not tested (see `docs/en/dev/PORTS.md`). |

Static binaries are not possible: Lugforth reaches libc, SDL2 and X11
through `dlopen`/`dlsym`.

## Layers

The words of the Forth 2012 standard are in `forth`; the other words of
Lugforth are in three layers, vocabularies that can be added or taken
away. A bare `lugforth` (or `lugforth --gui` with no file) starts with
`forth`, `shell` and `apps`, without `lugforth`.

| layer | holds |
|---|---|
| `forth` | the Forth 2012 standard (every word set), and `info help needs layers layers-all layers-base without words-all words-of which` |
| `lugforth` | the extensions of Lugforth and uEforth: `r\|` `z"` `s>z` `str=` `{ locals }` `+to` `for next`, `vocabulary`, `DEFINED?`, `argc argv`, tasks, images (`save restore remember`), primitives such as `sp@ -rot >link`, and the other vocabularies (`posix internals structures sockets ansi`...) |
| `shell` | `ls cat cd pwd mkdir rmdir cp mv rm touch dump-file` |
| `apps` | the programs and big libraries, loaded when called: `ed writhdeck gfx gfx-tic80 ui opengl sdl2 sdl2-image sdl2-ttf sdl2-mixer x11 visual asm blocks-editor graphics lib-needs lib-path` |

```
> gfx-tic80 layers
layers
  + forth           404  the Forth 2012 standard
  - lugforth        169  extensions: r| z-strings str= { locals } posix
                         all of them: words-of lugforth
  + shell            11  ls cd pwd cat cp mv rm mkdir rmdir touch
  + apps             25  ed writhdeck gfx gfx-tic80 ui opengl x11 visual asm
                         graphics blocks-editor
other vocabularies (a program such as gfx adds its own when it is loaded;
  |-- a vocabulary that goes on into the one above it)
  + gfx             318
  + `-- tic80       441
  - sockets          33
  ...
total: 1456 words in 17 vocabularies
> without shell        \ all the layers on but this one
> layers-all           \ every layer
> layers-base         \ the standard words only
```

- `layers` lists every vocabulary with its number of words (the figures
  depend on the version and on what is loaded). `+` marks a layer that is
  on, or a vocabulary in the search order. Two vocabularies are named
  `internals`. The other vocabularies are drawn as a tree, as the
  command `tree` of Linux draws folders: under `gfx`, `tic80` (loaded by
  `gfx-tic80`) is a vocabulary whose list goes on into `gfx`, so it
  finds the words of `gfx` too.
- `without NAME` takes a layer away (`lugforth`, `shell` or `apps`);
  `layers-all` or `also NAME` brings it back.
- `also NAME` puts one vocabulary on the search order, `previous` takes
  it away: this is how a layer that is off is added alone. A layer alone
  holds only its own words: write `also shell`, not `shell`, which
  replaces `forth` on the top of the order. `previous` does not turn off
  a layer that is on: use `without`.
- `layers-all` turns every layer on: the list of `forth` goes on into
  `lugforth`, `shell` and `apps`, so every word is found. The search
  order stays `FORTH`: `order`, `only forth` and `get-order` are those
  of the standard. `layers-base` turns every layer off.
- A file sees every layer. `include`, `needs`, `lugforth file.fs` and
  `lugforth -e ...` load with the layers on. After an `include` typed at
  a prompt that is not `layers-all` the layers are as before, unless the
  file said `layers-all` or `layers-base` itself. A loader works the
  same way: `gfx` loads the drawing words and leaves the vocabulary
  `gfx` on the search order, over the layers that are on.
- After `lugforth file.fs` or `lugforth -e ...`, the prompt keeps every
  layer: `lugforth -e layers-all` starts with all of them.
- `words` lists the first vocabulary of the search order only, as the
  standard says (a layer that is on is found, not listed), without the
  words that a newer word of the same name hides:
  `words-of lugforth` lists the layer lugforth.
- `words-all` lists the words of every vocabulary where `forth` looks,
  each under its name: the search order first, then the layers that are
  on. `which NAME` says which vocabularies hold a word of that name, and
  how to reach those that are not searched. `words-of NAME` lists the
  words of one layer or vocabulary, searched or not (`words-of apps`,
  `words-of tic80`; both `internals`).
- The POSIX builds (`lugforth`, `lugforth-mini`, the static ones),
  Windows, DOS, the Raspberry Pi and the web page have layers. On the
  microcontroller boards and the EFI PC, `forth` holds every word, as
  before.

### What each vocabulary is for

The four layers sort the words by who needs them: `forth` what every
Forth has, `lugforth` what Lugforth and uEforth add for a program,
`shell` the commands typed at the prompt, `apps` the programs. The
other vocabularies each hold one tool, apart so that their names do
not crowd `forth`; `also NAME` brings one in, `words-of NAME` lists
it.

| vocabulary | what it holds | there |
|---|---|---|
| `forth` | the Forth 2012 standard, and the words of the layers | always |
| `lugforth` | extensions for programs: `r\|` `{ locals }` `str=` tasks, images... | always |
| `shell` | `ls cd cat cp mv rm`...: files, typed at the prompt | with files |
| `apps` | the programs and libraries, loaded when called: `ed gfx gfx-tic80`... | always |
| `internals` | the machinery: the helpers the system is built with | always |
| `internalized` | the inner versions of `if do begin`... that the words of the standard replaced | always |
| `recognizers` | how the interpreter reads a word or a number | always |
| `structures` | `struct` and fields, for C structures | always |
| `tasks` | the list of tasks (`.tasks main-task`); `task start-task pause` are in `lugforth` | always |
| `streams` | byte queues between tasks | always |
| `ansi` | escape codes of the terminal: colors, cursor | always |
| `editor` | the block editor (`l n p`) | always |
| `graphics` | the generic graphics words of uEforth; its own `internals` under it | always |
| `posix` | calls of the system: `open read getenv`... (Windows has its own) | POSIX, Windows |
| `termios` | raw mode of the terminal (keys one by one) | POSIX |
| `sockets` | the network | POSIX |
| `threads` | threads on several cores; `thread-parts` under it, their inside | POSIX |
| `web` | the JavaScript of the page | web |
| `gfx` | the short graphics words (`gfx`, `sdl2`) | once loaded |
| `tic80` | the words of TIC-80, under `gfx` (`gfx-tic80`) | once loaded |
| `tic80-loader` | what finds and loads the words and the carts of TIC-80 (`lugforth game.fth`) | with SDL2 or the web |
| `asm`, `visual`, `ui`... | the assembler, the visual editor, native windows: their own words | once loaded |

`internals` is the place for what a program does not call: one
vocabulary for all of the machinery, not a family of words. It has
two parts. uEforth's own (the boot, `see`, the input). And the
helpers of Lugforth: `lay-` for the layers, `wa-` for `words-all`,
`abc-parser` and the text of the loaders compiled on demand. A tool
for one program gets a vocabulary of its own instead (`tic80-loader`).
A word to use is never only in `internals`.

## Libraries in lib/

A few libraries are not built into `lugforth`: they are files of the
folder `lib/`, read when a program asks for them. `lib-needs NAME`
includes one, once, from any folder, as `needs` does; `lib-path ( a n --
a2 n2 )` gives the whole path of a file of `lib/`.

| file | what | how |
|---|---|---|
| `lib/tic80.fs` | the words of TIC-80 | `gfx-tic80` reads it the first time |
| `lib/pthreads.fs` | threads (below) | `lib-needs pthreads.fs also threads` |
| `lib/gl.fs` | the 3D words (`opengl`) | `opengl` reads it the first time |
| `lib/abc.fs`, `lib/sdl2_abc.fs` | tunes in ABC notation | `sdl2-abc` reads them the first time |
| `lib/writhdeck.fs` | the writing editor (`ed` stays built in) | `writhdeck` reads it the first time |
| `lib/visual.fs`, `lib/blocks_editor.fs` | the visual editor, the blocks editor | `visual`, `blocks-editor` read them the first time (the mini too) |
| `lib/x11.fs`, `lib/x11_graphics.fs` | the Xlib bindings, the window of `graphics` | `x11`, `graphics -1 -1 window` read them the first time |
| `lib/httpd.fs` | a small HTTP server | `lib-needs httpd.fs` then `httpd` |
| `lib/telnetd.fs` | a Telnet server | `lib-needs telnetd.fs` then `telnetd` |
| `lib/web_interface.fs` | a Forth prompt in a web page | `lib-needs httpd.fs lib-needs web_interface.fs` then `web-interface` |

`lib/` is looked for in `$LUGFORTH_LIB`, beside `lugforth` (a release
archive), in `../../lib` from it (the source tree:
`out/posix/lugforth`), in `../share/lugforth/lib` (the AppImage, an
install in `/usr/local`), in `../data/lugforth/lib` (Haiku), then in
`$LUGFORTH_EXAMPLES/../lib`. So `examples/system/httpd_sample.fs` runs
from any folder. The web page has `lib/tic80.fs` beside it. Windows, the
boards and the bare-metal disks have no `lib-needs`: the ESP32 keeps
httpd, telnetd and web-interface built in.

No `lib/` folder at hand? Then `lib-needs` reads a zip, made by `zip`
(deflated or not, with or without the folder name in front of the
names): the one glued to the end of `lugforth` itself (`lugforth-full`),
else `lugforth-lib.zip` in the folder of `lugforth`. Make them with `zip
lugforth-lib.zip lib/*.fs`, or with the Forth script `tools/pack_lib.fs`
(standard Forth, so `lugforth`, `lugforth-mini` and `gforth` all run it,
from the root of the sources): `lugforth -e include tools/pack_lib.fs -e
pack-lib lugforth-lib.zip bye`; for `lugforth-full`, `cp lugforth
lugforth-full` then the same with `pack-append lugforth-full` (the
system ignores what follows the program, and `unzip -l` still reads it).
`ninja posix` makes both in `out/posix/`. The libraries it packs are the
lines of `lib/MANIFEST`. Your own files can be added the same way:
`lib-needs mine.fs` finds `mine.fs` in the zip. A file of a folder wins
over the zip.



## Threads

On POSIX (`lugforth`, not `lugforth-mini`), the vocabulary `threads`
runs words at the same time on several cores, and lets them send
messages to each other (after the multitasking of [the eForth of
chochain](https://github.com/chochain/eforth)). It is in
`lib/pthreads.fs`: `lib-needs pthreads.fs`, then `also threads`.

| word | stack | what |
|---|---|---|
| `thread` | `( xt -- t )` | a new thread runs `xt ( -- )`, with stacks of its own |
| `join` | `( t -- )` | waits for the end of `t`, then frees it |
| `me` | `( -- t )` | the thread running; `main-thread` for the first one |
| `send` | `( x t -- )` | puts `x` in the mailbox of `t` (64 messages; waits when full) |
| `recv` | `( -- x )` | the oldest message for me (waits for one) |
| `recv?` | `( -- x -1 \| 0 )` | the same, without waiting |
| `lock` `unlock` | `( -- )` | one lock for every thread, around a `.` or a `type` |

```forth
lib-needs pthreads.fs also threads
: part ( -- )   recv recv 0 -rot do i + loop main-thread send ;
create ws 4 cells allot
: sum ( -- n )   \ 0 + 1 + ... + 99999999 on four cores
   4 0 do ['] part thread ws i cells + ! loop
   4 0 do i 25000000 * dup 25000000 + ws i cells + @ tuck send send loop
   0 4 0 do recv + loop  4 0 do ws i cells + @ join loop ;
sum .
```

On a PC with four cores this sum takes 110 ms against 355 ms on a single
thread. The threads share the dictionary and the memory: a thread must
not compile, change `base`, nor throw. `catch` and `throw` keep their
handler in a single variable, so an error in a thread (a division by
zero too) ends Lugforth. Two threads printing numbers at once mix their
digits: put `lock` and `unlock` around. `ms` may be used in a thread as
long as no cooperative task (`task`, `start-task`) is running. Tests:
`lib/pthreads_tests.fs`.

## Console window

`lugforth -e words...` (POSIX) runs the rest of the command line as one
line of Forth, like `gforth -e`: `lugforth -e writhdeck notes.txt` opens
the editor, `lugforth -e "1 2 + . cr bye"` computes and leaves (without
`bye` the interpreter stays open). `-e` must be the first argument; each
further `-e` starts a new line, run in order
(`lugforth -e ": t 7 . ;" -e "t cr bye"`).

`lugforth --gui [file.fs]` (any Linux build with SDL2) opens a console
window with a TrueType font, mouse selection and paste, and scrolling
back. The menu is hidden until the button at the top right (or F10) is
used: examples, text size, colors (with a picker), system fonts, help.
The Examples menu is there only when the current folder (or
`LUGFORTH_EXAMPLES`) holds `.fs` files. A right click on the button
hides it, a right click on its place shows it again; F10 still opens the
menu. A middle click pastes the X11 selection, as in other Linux
programs: the text just selected in this window or in another program
(not the clipboard, which Ctrl+V pastes; SDL2 2.26 or newer, with an
older one the middle click pastes the clipboard). Text selected here
with the mouse is offered to the other programs the same way. Ctrl + and
Ctrl - change the text size, Ctrl 0 resets it. Alt+Enter is full screen.

Settings are kept in `~/.config/lugforth/lugforth.ini`
(`$XDG_CONFIG_HOME/lugforth` when set, `%APPDATA%\lugforth` on Windows;
`LUGFORTH_HOME` changes the directory). The desktop `desk` keeps its
settings in the same file (`desk-bg=`, `desk-size=`, `desk-icon=`), and
the editors keep `editor.ini` and `writhdeck.ini` beside it. Older
versions kept the console and editor settings in
`~/.local/share/lugforth`: those files are read as long as the new ones
do not exist, and left as they are.

| Key | Value |
|---|---|
| `size=` | text size |
| `margin=` | margin |
| `fg=`, `bg=` | colors, hexadecimal RRGGBB |
| `font=` | a TrueType file |
| `fullscreen=` | the key, `Alt+Enter` by default |

## Drawing at the prompt

The words of this section and the sound one below are the short words
of `gfx`, described one by one in [GFX-words.md](GFX-words.md) (tour:
[GFX.md](GFX.md), web build: [GFX-web.md](GFX-web.md)); other names
for the same word, such as `plot` for `dot`, are listed under Aliases
there. They load with `gfx` (in the layer apps, on at the start, see
[Layers](#layers); SDL2 on Linux, Windows and
macOS, the framebuffer on the boards and DOS, the canvas on the web),
and the extras with `gfx-image`, `gfx-font`, `gfx-sound` and `gfx-abc`.
Their first names, `sdl2`, `sdl2-image`, `sdl2-ttf`, `sdl2-mixer` and
`sdl2-abc`, still work; the table "Names" of GFX.md says what each one
does on each platform.

Type `graphic` once, then draw as in BASIC on an 8 bit micro: the
drawing shows at once, under the text, with no `screen` and no `flip`.

    graphic
    0 0 100 100 line
    red color 200 100 50 30 box
    5 ink 320 240 60 circle \ a color by number
    cls \ clears the drawing, `page` clears the text
    10 10 plot 100 10 lineto 100 80 lineto \ lineto goes on from the last point
    white color 300 300 80 60 frame  green color 320 320 paint \ fills inside

The drawing area is 640x480 by default, whatever the console size;
`n graphic-zoom` shows it n times bigger (0, the default, takes as
many whole times as the window holds); `w h graphic-size` changes the
area (the bigger, the finer:
`1280 960 graphic-size` on a console of 1280x960 gives one drawing pixel
per screen pixel, and on the desktop `1024 640 graphic-size` fills a
window of that size); `dot`, `line`, `lineto`, `box`, `frame`, `disc`,
`circle`, `paint` (and `text` on the boards) are those of the `gfx`
words. `ink` takes 0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta,
6 cyan, 7 white, 8 to 15 gray, orange, pink, brown, purple and light
colors; `$rrggbb color` and `r g b rgb` give any other. Works in the
console window (`lugforth --gui`, and the Android app) and on the Pi and
the PC screens. A program that opens its own `screen` replaces the
layer. In a terminal there is no window: `graphic` says so.

## Sound at the prompt

In the console window (`lugforth --gui`) type `sound` once; elsewhere
type `gfx` (nothing to open, no window needed on Linux, the
sound comes out of the speakers):

    440 300 beep                          \ a note: frequency in Hz, length in ms
    sine \ the shape: square triangle saw noise sine
    s" t140 o4 l8 c d e c e4 g4 r4 >c2" play

`play` takes notes written in MML (Music Macro Language, the `PLAY` of
MSX and GW-BASIC): letters `c d e f g a b`, `#` sharp, `-` flat, a
length after the note (4 quarter, 8 eighth, a dot lengthens by half),
`r` or `p` a rest, `o4` the octave (`<` and `>` go down and up; `o4 c`
is the middle C), `l8` the default length, `t120` the tempo, `n49` a
note by number (n49 is the middle C, n0 a rest), `&` ties two notes of
the same pitch (`c4&c8`), `v8` the volume (0 to 15), `w1` the wave. The
full table is in [GFX.md](GFX.md).

**Several voices.** A comma in the string starts another voice, and all
the voices start together (4 at most, 512 notes each; the sound lasts as
long as the longest):

    s" t120 o4 l8 e d c d e e e4, o3 l4 c g c g c2" play

Examples (each one is a single line to type after `gfx`):

    \ a melody over a bass: the bass has its own octave, wave and volume
    s" t140 o4 l8 w2 v10 c d e f g4 g4, w0 v6 o3 l4 c g c g, w1 v8 o2 l2
    c c" play

    \ a canon: the second voice waits a whole note (r1) and plays the same four notes
    s" t120 o4 l4 c d e c, r1 c d e c" play

    \ a chord of three voices, one note each: C, E and G
    s" l1 o4 c, o4 e, o4 g" play

    \ a note held while another moves: the sound lasts as long as the longest voice
    s" t120 l8 o4 v12 w4 e g b >e4 <b4, v7 w1 o3 l1 e" play

Each voice begins with the octave, length, tempo, wave and volume that
the `play` started with, so repeat `t` or `w` in the voices that need
them. After the `play` the settings are those of the last voice. On the
web, on the Pi and on the PC the notes of all the voices are queued at
once; with `gfx-sound`, `play` is a different word (see
[GFX.md](GFX.md)).

**Envelope.** `adsr ( attack decay sustain release -- )` shapes every
note of `beep` and `play`: the attack and the decay are in ms, the
sustain is a level in percent of the peak, the release in ms is the end
of the note (it does not make it longer). `10 80 60 120 adsr` is a
plucked sound, `300 0 100 300 adsr` a slow swell. Examples:

    10 80 60 120 adsr                      \ pluck: quick attack, falls to 60 %
    s" t160 o4 l8 c e g >c4" play

    300 0 100 300 adsr                     \ swell: slow attack, slow release
    s" t80 o3 l2 c g" play

    5 0 100 40 adsr  sine                  \ soft organ: no click, short release
    s" t120 o4 l4 e g e c2" play

    20 150 40 400 adsr                     \ bell-like, with voices together
    s" t90 o5 l2 e c, o3 l2 c g" play

    adsr-off                               \ back to the plain note

`adsr@` reads the four values back and `adsr-off` returns to the plain
note (the default: a flat note with a very short fade at its end). Hits
(`drum-hit`) and ABC tunes are not touched.

`wave`, `beep-volume` and `pitch-drop` take their value from the stack,
as `color` does: `1 wave`, `5000 beep-volume` (read them back with
`wave@`, `beep-volume@`, `pitch-drop@`; `to wave` still works).
`silence` stops. Tunes in ABC notation: `gfx-abc`, `abc-play`.

## Mini build

`lugforth-mini` (in the tarball, also alone) is the POSIX build without
the editors, SDL2, X11, the console window and the web and telnet
servers: about 110 KB against 260 KB. `ninja posix` builds both
(`out/posix/lugforth-mini`); `--gui` says there is no window. A part can
still be loaded from a source checkout: `needs ports/posix/sdl2.fs`,
then `gfx` (SDL2 itself must be installed).

## Line editing

Available in a terminal, in the web terminal, in the SDL console of the
Android app and on the bare-metal Pi and PC (`common/lineedit.fs`).

* Cursor keys, Home, End, Delete, Ctrl-A/E/B/F/D/K/U/L.
* History of 64 lines (up, down), not kept between sessions.
* Tab completes words. After `include`, `needs`, `required`, `included`,
  `s"`, `z"`, `r|` and `r~` it completes file names instead (not on the
  web).
* Piped input and the other ports use the plain `accept`. On POSIX the
  end of piped input (or of a file given with `<`) ends the session as
  `bye` does, after the last line, even one without a newline.

## Pager

On a POSIX terminal and on the bare-metal consoles (`common/pager.fs`),
the output of a line typed at the prompt stops at each screenful with
`-- more --`: space for the next page, Enter for one line, `q` or Esc to
stop.

* On by default. `pager-off` and `pager-on` switch it; put `pager-off`
  in `autoexec.fs` to keep it off.
* Not active on a pipe, while a file is included, in a program that
  reads keys, or in the SDL console.
* Lines wider than the screen count as one. A telnet session ending puts
  the plain `type` back.

## ed

`ed file.fs` (POSIX build, in a terminal or in the `--gui` window) opens
or creates a text file. `ed` is in the layer apps, on at the start (see
[Layers](#layers)). Code:
`editors/editor.fs`, compiled on first use; tests:
`editors/editor_tests.fs`.

| Keys | Action |
|---|---|
| arrows, Home, End, PageUp, PageDown, Delete | movement and deletion |
| Ctrl+arrows, Ctrl+Home/End | by word, start/end of text |
| Tab, Enter | two spaces; newline keeping the indentation |
| Shift+arrows, Ctrl+K | select (Ctrl+K starts and stops a selection) |
| Ctrl+C, Ctrl+X, Ctrl+V | copy, cut, paste |
| Ctrl+Z, Ctrl+Y | undo, redo |
| Ctrl+F, Ctrl+N or F3 | find, next |
| Ctrl+G | go to line |
| Ctrl+S, Ctrl+Q | save, quit (twice if the text changed) |
| Ctrl+T | next color theme |

`.fs`, `.fth` and `.4th` files are highlighted (comments, strings, words
of the language, numbers, the name after `:`) in a terminal with colors.
Themes: `default`, `colorforth` (red definitions, green words), `light`,
`solarized`, `mono`. The theme is kept in `editor.ini` beside
`lugforth.ini`, in the format of WrithDeck's ini files (see
[writhdeck.ini](#writhdeckini)); the keys it also holds (`limit_width`,
`word_goal`, `wrap`) are those of `writhdeck`, which reads them once if
it has no `writhdeck.ini` yet. On the boards (Pi, PC) it is in the root
of the disk.

## writhdeck

`writhdeck file.t2t` (layer apps, like `ed`) is the same editor for
writing, after [WrithDeck](https://github.com/luginf/writhdeck)
(`lib/writhdeck.fs`, built on `editor.fs`, which is built in).
Lines are wrapped in a centered column; txt2tags and Markdown are
highlighted (headings, lists, `**bold**`, `//italic//`, `__underline__`,
`%` comments). The status bar shows the words, the words of the session
and the progress to the daily goal.

Esc menu:

| Key | Action |
|---|---|
| `w` | wrap |
| `f` | focus: dims all paragraphs but the current one, the line stays in the middle |
| `h` | Hemingway: no deleting or moving back |
| `t` | timer, stopwatch or countdown |
| `o` | outline (TOC, table of contents) of the headings |
| `v` | word occurrences, most used first |
| `s` | statistics |
| `r` | replace all |
| `g` | daily goal |
| `a` | autosave |
| `+` `-` | width |
| `c` | color theme |
| `q` | quit |
| `?` | help |

Ctrl+Y redoes. Ctrl+O saves and goes back to the file browser, where
`writhdeck` alone starts: Enter opens, `n` new, `/` filter, `r` rename,
`d` delete, `b` backup.

### writhdeck.ini

The settings are in `writhdeck.ini`, in the format of
[WrithDeck](https://github.com/luginf/writhdeck) (the Tcl program):
`key = value` lines, `[editor]`, `[behaviour]` and `[misc]` headings
(ignored when reading), `#` or `%` for comments (alone on a line, or
after a blank), `yes`/`no` for booleans. Only the keys this editor uses
are written. The file is read each time a text is opened and rewritten
when a setting changes in the Esc menu. It is **not** the Tcl program's
file (`~/Documents/writhdeck/writhdeck.ini`): it lives beside
`lugforth.ini` (`~/.config/lugforth`, or `LUGFORTH_HOME`), and in
the root of the disk on the Pi and PC. As in WrithDeck, a file named
`writhdec.ini`, `writhd.ini`, `wrid.ini` or `writhdeck.ini` in the
current folder wins (first found, in that order). Without any, the
`editor.ini` of older versions is read once.

| Key | Default | Meaning |
|---|---|---|
| `scheme` | `default` | `default`, `colorforth`, `light`, `solarized`, `mono` (this editor's own, not the Tcl ones) |
| `limit_width` | `72` | columns of the centered text column (30 to 300) |
| `wrap` | `yes` | soft wrapped lines in that column (this editor only) |
| `hemingway_mode` | `no` | start in Hemingway mode |
| `word_goal` | `500` | daily goal in words, `0` for none |
| `bar` | `yes` | status bar; `no` hides it, a message still shows there |
| `help_bar` | `Esc: menu` | text of the `help_bar` token when there is no message |
| `status_left`, `status_center`, `status_right` | see below | the tokens of each zone of the status bar |
| `autosave_enabled` | `no` | autosave (the Tcl default is `yes`) |
| `autosave_interval` | `1` | minutes between two autosaves (1 to 60) |

The status bar has three zones, each a list of tokens separated by
blanks. The default is
`status_left = filename dirty words session goal timer modes help_bar`,
the two others empty. `filename` `dirty` `words` `goal` `timer`
`help_bar` and `space` are WrithDeck's tokens. `session` (words written
since the text was opened) and `modes` (`[focus]`, `[hem]`, `[auto]`)
are this editor's; other tokens of WrithDeck (`ln`, `col`, `chars`,
`clock`...) are not implemented, and any unknown word is shown as it is.
To hide the goal, take `goal` out of the list, or set `word_goal = 0`. A
message (`Wrap on`, `Autosaved`...) shows in the place of `help_bar`, or
after the right zone if there is none. Example, name on the left, words
in the middle, the goal on the right:

```
status_left   = filename dirty
status_center = words
status_right  = goal help_bar
```

## Primitives in Forth

Lugforth's primitives are written in C. Most of them can also be read,
and run, as Forth, to see what they are made of:

    lib-needs didactic
    primitives-forth
    see *
    : square dup * ;
    7 square .
    primitives-c

After `primitives-forth`, what you type and compile uses the Forth
versions: `see *` shows a multiplication made of shifts and additions,
and `square` calls it. `primitives-c` comes back to the C ones. Words
compiled before stay as they were, `DO` and the loops stay in C, and a
Forth version may still call the C one of a word defined after it in the
library. It is much slower: for learning. All of them, with their C code,
are in [PRIMITIVES.md](PRIMITIVES.md).

The same words before and after (`ok` lines left out):

    > : square dup * ;
    > see *
    Primitive * written in C:
      tos *= *sp--
    > see nip
    Primitive nip written in C:
      NIP

    > primitives-forth
    > see *
    : *
        0 -rot BEGIN
            DUP
        WHILE
            DUP 1 AND IF
                >R SWAP OVER + SWAP R>
            THEN
            1 RSHIFT >R DUP + R>
        REPEAT
        2drop
    ;
    > see nip
    : nip
        SWAP DROP
    ;
    > : square2 dup * ;
    > see square
    : square
        DUP *
    ;
    > see square2
    : square2
        DUP *
    ;
    > 7 square . 7 square2 .
    49 49  ok

    > primitives-c
    > see *
    Primitive * written in C:
      tos *= *sp--

`see square` and `see square2` both show `DUP *`, but they are not the
same: `square` calls the C `*`, `square2` the Forth one. Both give 49
for 7; a word keeps what it was compiled with.

Of the 222 words in C of `lugforth`, 96 are redefined this way. These
98 have no Forth version and stay in C:

| group | words |
|---|---|
| Nothing | `NOP` |
| Tests and arithmetic | `0= 0< U< + U/MOD */MOD` |
| Bits | `AND OR XOR LSHIFT RSHIFT ARSHIFT` |
| Data stack | `DUP SWAP OVER DROP` |
| Memory | `@ ! C@ C! W! L! SW@ UW@ SL@ UL@` |
| Return stack | `SP@ SP! RP@ RP! >R R> R@` |
| Running code | `EXECUTE BRANCH 0BRANCH DONEXT DOLIT DOSET DOCOL DOCON DOVAR DOCREATE DODOES ALITERAL` |
| Dictionary | `CELL LONG-SIZE (FIND)` |
| Interpreter, defining words | `PARSE S>NUMBER? CREATE DOES> IMMEDIATE >BODY 'SYS YIELD : ; EXIT EVALUATE1 'builtins` |
| Small numbers | `0 1 -1` |
| Floats: stack and memory | `DOFLIT FP@ FP! SF@ SF! FDUP FDROP FOVER FSWAP FROT` |
| Floats: arithmetic and tests | `FNEGATE F0< F0= F= F< F+ F* F/ S>F F>S S>FLOAT? SFLOAT` |
| Floats: functions | `FSIN FCOS FSINCOS FATAN2 F** FLOOR FEXP FLN FABS FMIN FMAX` |

28 more stay in C: 24 that belong to the system (17 to call C
functions, 5 constants of the host, `DLSYM`, `errno`), and `(do)`
`(?do)` `(loop)` `(+loop)`, whose Forth version only the web build
runs. Not having a Forth version does not mean one cannot be written:
`ports/tiny` writes `dup`, `swap`, `drop`, `and`, `or`, `c@` and `c!`
in Forth from 8 primitives, and is much slower (see
[dev/PERFORMANCE.md](dev/PERFORMANCE.md)).

## Blocks

Before files, Forth kept its source in **blocks**: 1024 characters,
shown as 16 lines of 64. Lugforth has them on every build with files
(PC, Windows, Raspberry Pi, UEFI PC, ESP32; code `common/blocks.fs`,
from uEforth). A block file is a plain file of 1024-byte blocks
numbered from 0. In Lugforth the 64th character of each line is a
newline, so the file also reads as text, 63 characters per line. The
block words are standard; `use` is in the layer lugforth and
`blocks-editor` in apps: `layers-all` first at a prompt without them.

| Word | Action |
|---|---|
| `use name` | choose the block file (created if missing); without it, the first block word opens `blocks.fb` in the current directory |
| `block ( n -- a )` | address of the 1024 characters of block n, read from the file |
| `buffer ( n -- a )` | the same without reading, to fill it whole |
| `update` | the block in memory changed: it is written before another one is read |
| `save-buffers`, `flush` | write it now; `flush` also forgets it |
| `empty-buffers` | forget it without writing |
| `load ( n -- )`, `thru ( a b -- )` | interpret block n, or blocks a to b, as if typed |
| `copy ( from to -- )` | copy a block onto another |
| `list ( n -- )` | show a block; `scr` keeps its number |

Only one block is in memory: an address given by `block` is good until
another block is read. So a block cannot `load` another one (the text
being read is replaced): run `thru` at the prompt or from a file.
Reading a block past the end makes the file longer.

The line editor of uEforth works on the block last listed, after
`editor` (`forth` leaves it): `l` lists it again, `n` / `p` go to the
next / previous one, `3 r text` replaces line 3, `3 a text` inserts a
line there, `3 d` deletes it, `3 e` empties it, `wipe` empties the
block.

```
> use squares.fb  1 list
> editor
> 0 r : square ( n -- n*n )  dup * ;
> 1 r : squares ( n -- )  1+ 1 ?do i square . loop ;
> flush forth
> 1 load  5 squares
1 4 9 16 25  ok
```

### blocks-editor

`blocks-editor` edits the block last listed, `blocks-editor 5` block 5
of the file chosen with `use`, full screen: a title line (block
number, blocks in the file, insert or overwrite, `modified`), the 16
numbered lines, a message line and a reminder of the keys. Code:
`lib/blocks_editor.fs`, read on first use; test:
`python3 tools/blocks_editor_pty_test.py out/posix/lugforth`.

| Keys | Action |
|---|---|
| arrows, Home, End (Ctrl+A, Ctrl+E), Tab | move; End goes after the last character of the line, Tab four places right |
| Enter | start of the next line |
| Backspace, Delete (Ctrl+D) | delete before or under the cursor, the rest of the line comes left |
| Insert, Ctrl+T | insert or overwrite (the default); inserting pushes the line right, its last character is lost |
| PageUp, PageDown | previous, next block |
| Ctrl+G | go to a block: type its number, Enter (Esc cancels) |
| Ctrl+X, Ctrl+C, Ctrl+V | cut, copy the line; paste it above the cursor |
| Ctrl+N | insert an empty line (the last line of the block is lost) |
| Ctrl+U | undo the changes since the block was last written |
| Ctrl+S | save |
| Ctrl+L | save and `load` the block, show what it printed until a key |
| Ctrl+Q | save and quit |

Changes are written by Ctrl+S, Ctrl+L, Ctrl+Q, or when another block
is shown. Words defined by Ctrl+L stay after quitting. Characters
below space show as spaces, those above `~` as dots; only plain ASCII
can be typed. Tested in a terminal (pty test) and on the UEFI PC under
QEMU (`make -C ports/efi test`); not tried in the `--gui` window, on
the Raspberry Pi, Windows or the ESP32.

## Examples

`examples/` has games, benchmarks and demos; see
[examples/README.md](../../examples/README.md).

| Program | What |
|---|---|
| `gfx_breakout.fs` | breakout |
| `gfx_roguelike.fs` | roguelike |
| `gfx_pacman.fs` | pac-man: four ghosts with their own targets, scatter and chase, power pellets, tunnel, 3 lives; arrows or wasd, `p` pauses; also on the web and in DOS |
| `gfx_digger.fs` | digger: tunnel through the earth for emeralds and gold, bags that fall, nobbins and hobbins, fire ball, cherry; arrows or wasd, space or `f` fires, `p` pauses; also on the web |
| `gfx_corridor.fs` | wireframe rail shooter in 3D: a canyon of towers toward a red sun, pillars and bars to dodge, fighters to shoot; arrows or wasd, space or `f` fires, `p` pauses; also on the web, with touch controls on a phone: drag to fly (`gfx_corridor.html`) |
| `gfx_loderunner.fs` | a Lode Runner: gold, ladders, ropes, guards that hunt you, holes dug in the bricks (five levels of our own, sprites in `gfx_loderunner_sprites.fs`); arrows or wasd, `z`/`x` dig left/right, `p` pauses, `m` the menu (skill easy, medium or hard; the six keys can be changed), `k` gives up a life; also on the web, with touch buttons on a phone (`gfx_loderunner.html`, or `terminal.html?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`) |
| `gfx_dungeon.fs` | a first-person dungeon crawler (Dungeon Master, Captive, Bard's Tale): perspective view square by square, three levels of 20x20 (data in `dungeon_levels.fs`, made by `dungeon_gen.py`), keys and doors, stairs, rats to liches hunting you in real time, hunger, potions, the Amulet; wasd move, qe turn, space strikes, `h` potion, `m` map, `v` switches to a roguelike view from above, `k` changes the keys (QWERTY or AZERTY presets); also on the web (`?run=dungeon_levels.fs,gfx_dungeon.fs`); `gfx_dungeon_edit.fs` is its level editor (mouse and keys, check, test, save; POSIX only) |
| `gfx_tetris.fs`, `gfx_snake.fs`, `gfx_minesweeper.fs` | rewritten after the games of r3forth |
| `gfx_mastermind.fs` | mastermind: four colors out of six in ten tries, keyboard or mouse |
| `chess/` | chess against the computer, three times on one engine written in standard Forth: `chess_console.fs` in the terminal (moves typed as `e2e4`, standard words only), `gfx_chess.fs` with SDL2 (mouse, sounds), `ui_chess.fs` in a native window (`ui`, two sets of pieces: vector or pixels); levels 1 to 6, all the rules but repetition (README in the folder) |
| `draughts/` | draughts on 10x10 with the French (international) rules against the computer, the same three ways on one standard Forth engine: `draughts_console.fs` (moves typed as `32-28`), `gfx_draughts.fs`, `ui_draughts.fs`; compulsory and longest captures, flying kings (README in the folder) |
| `qaranta/` | QARANTA, the game of Steve Gardner (rules CC BY-NC 4.0): four pieces each that slide by the shape of their corners, every square left collapses, 7 moves a piece, the side that cannot move loses; a standard Forth engine, the window `ui_qaranta.fs` (in the browser too) against the computer (README in the folder) |
| `gfx_3d.fs` | turning wireframes |
| `gfx_sprited.fs` | sprite editor (with `gfx_spr.fs`, the sprite words; POSIX): draws the sprites of `gfx_digger_sprites.fs` (or of any file of sprites, `o` opens another) and saves them |
| `gfx_2048.fs` | sliding tiles; `--no-anim` turns the animation off |
| `2048.fs` | 2048 in the terminal |
| `zmachine.fs` | Z-machine interpreter in one file: plays Infocom and Inform stories (`.z3 .z4 .z5 .z8`), `zplay story.z5` (try `lugforth examples/games/zmachine.fs examples/games/zmachine/cave.z5`, or `cave_fr.z5` in French); also under gforth (`ports/gforth/zmachine-gforth.fs`) |
| `fm/gfx_fm.fs` | FM synthesizer, MIDI keyboard on Linux and in the browser |
| `inference/` | small rule based inference engine, README in English and French, Makefile with scenarios |
| `lessons/` | the 18 lessons of Dr. C. H. Ting (hello, the big F, loops, a poem, money, temperatures, a calendar, sines, square roots, bases, the ASCII table, random numbers, arrays, `create does>`), in standard Forth |

Licenses: 2048, 3d and the inference engine are ports of projects of
Marc Petremann ([eForth
Windows](https://github.com/MPETREMANN11/eForth-Windows), GPL); tetris,
snake and minesweeper follow [r3forth](https://github.com/phreda4/r3) by
Pablo Hugo Reda (MIT, the Lugforth code is rewritten). The rest of the
repository is Apache 2.0. See [NOTICE](../../NOTICE).

Tests: `make -C examples test-ports` runs the logic tests,
`make -C examples smoke` loads every SDL2 example headless.

## Varvara: running Uxn ROMs

`examples/system/varvara/` is a
[Uxn/Varvara](https://100r.co/site/uxn.html) virtual machine written in
Lugforth.

* `lugforth examples/system/varvara/varvara.fs program.rom` runs a ROM
  in an SDL2 window, like `uxnemu` (Screen, Controller, Mouse, Datetime,
  Audio, File, Console input). F1 zoom, F3 screenshot, F4 reboot; a ROM
  can be dropped on the window. Without a ROM it shows a usage screen.
* `uxncli.fs` runs a ROM in the terminal, like `uxncli`.
* `launch.fs` is a launcher with options: `-c` terminal, `-z` zoom,
  `-s WxH` screen size, `--no-mouse`, `-q`, and tokens for
  writhdeck-uxn.
* `uxntal.fs` is an Uxntal assembler, like `uxnasm`: `lugforth
  examples/system/varvara/uxntal.fs in.tal out.rom` gives the same ROM
  byte for byte.

The upstream opcode test (`opctest.rom`) passes. It is about 60 times
slower than the C uxn, so it suits ROMs that mostly wait for events. See
`examples/system/varvara/README.md`.

## Several terminals (Alt+F1 to Alt+F4)

On the bare-metal ports (rpi and efi, not the desktop) `Alt+F2` opens a
second terminal: another Forth, with its own dictionary, stacks and
screen, while the first one goes on running. `Alt+F1` is back in the
first, `Alt+F3` and `Alt+F4` open a third and a fourth. `n term` does
the same from the keyboard (Alt+Fn may be taken by the host or the
firmware), `terminal` tells the number of this one and `terminals` how
many are open. `bye` in a terminal other than the first closes it (in
the first it powers off).

So a program can run in one terminal while the manual (`cat MANUAL.md`)
or an editor is open in another. The terminals take turns at each
`pause` (waiting for a key, `ms` and the frame wait of the games do it):
a computation that never pauses holds the others. A program that has the
screen keeps it while another terminal is shown and gets it back, drawn
again, on return. The keyboard, the mouse and the serial line are those
of the terminal shown; files and sound are shared. A terminal after the
first has a heap of 32 MB, and does not run `autoexec.fs`.

## Bare metal

### Raspberry Pi and QEMU (`ports/rpi`)

Lugforth runs with no operating system on 64-bit ARM: QEMU `virt` and
`raspi3b` (which run on a Linux x86_64 PC), a Raspberry Pi 3, and a Pi 4
(written blind). The console is the serial line. The `gfx` words are
there: screen, text, images, keyboard and mouse, beeps and ABC tunes.
Files are on the SD card (FAT12/16/32): `include`, `ls`, and an
`autoexec.fs` run at boot. `examples/games/gfx_breakout.fs` and
`gfx_roguelike.fs` run unchanged.

```
sudo apt install gcc-aarch64-linux-gnu picolibc-aarch64-linux-gnu qemu-system-arm
make -C ports/rpi run                   # the prompt, under QEMU virt
make -C ports/rpi roguelike BOARD=virt  # a QEMU window, with sound
make -C ports/rpi test                  # boots both machines and checks 121 things
```

What works where, what is tested, what needs a real board:
[ports/rpi/README.md](../../ports/rpi/README.md).

### x86-64 PC, UEFI (`ports/efi`)

A UEFI application, `EFI/BOOT/BOOTX64.EFI` on a FAT32 USB stick, started
by the firmware (Secure Boot off, then the one-time boot menu of the
firmware, F12 on many PCs). It uses the firmware's screen, keyboard and
files: console on the screen, the `gfx` words, `include` and the
editors from the stick. Sound through Intel HD Audio (tried under QEMU
only), no mouse.

```
sudo apt install gnu-efi ovmf qemu-system-x86 dosfstools mtools
make -C ports/efi usb     # out/efi/usb.img, to dd onto a stick
make -C ports/efi run     # the same image under QEMU with OVMF
make -C ports/efi test    # 129 checks under QEMU
```

Several sticks: `volumes` lists the FAT volumes (`*` marks the one in
use), `n mount` makes one the disk of `include`, `ls`, `cd`; a stick
plugged after the start is found. See the README of the port.

Other file systems (exFAT, ext2/3/4, NTFS...): the firmware only reads
FAT, but UEFI file system drivers can be loaded from the stick. Copy the
x64 drivers of [EfiFs](https://github.com/pbatard/efifs/releases) (GPL,
not part of lugforth) to `EFI/drivers/` on the stick: `exfat_x64.efi`
for exFAT, `ext2_x64.efi` for ext2, ext3 and ext4. Then:

```
include drivers.fs   \ loads every .efi of /EFI/drivers/, then shows the volumes
2 mount ls           \ an ext4 or exFAT volume, now in the list
0 mount              \ back to the stick
```

`drivers.fs` (on the stick made by `make usb`) is not run at boot: add
the line `include drivers.fs` to `autoexec.fs` to have the drivers each
time. They only read: `include`, `cat`, `ls` work on those volumes,
writing a file fails. One driver by hand:
`s" /EFI/drivers/ext2_x64.efi" pc load-driver . forth` (0 loaded, -1
file not read, -2 refused by the firmware: not an x64 UEFI image or
Secure Boot on, -3 its start failed). The stick itself stays FAT32.

See [ports/efi/README.md](../../ports/efi/README.md).

## DOS

`ports/dos` builds `lugforth.exe` for DOS with the DJGPP cross compiler:
a 32-bit protected mode program for a 386 or better, with about 5 MB of
memory and a DPMI host. The prompt in text mode, the files, and the
`gfx` words: graphics in a VESA mode, the keyboard and the mouse, the
sound of a Sound Blaster 16, so the games of `examples/games` run.

```
make -C ports/dos djgpp      # installs the DJGPP cross compiler (no Debian package)
make -C ports/dos            # out/dos/lugforth.exe
make -C ports/dos hdpmi      # out/dos/HDPMI32.EXE, a DPMI host
make -C ports/dos stage      # out/dos/disk: the program, examples, editors
make -C ports/dos run        # in DOSBox, on out/dos/disk
make -C ports/dos test       # 38 checks in DOSBox
```

DOSBox has no DPMI host: start `hdpmi32 -r` once, then `lugforth`. On
a real DOS, `CWSDPMI.EXE` beside `lugforth.exe` is enough. The line
editor, the pager, the blocks and `blocks-editor` work on the text
screen without ANSI.SYS; `cd`, `pwd`, `md`, `rd`, `ls` and the file
words use the disks of DOS (names in 8.3 unless DOS has long names).
`autoexec.fs` in the current directory runs at start.
`lugforth < in.txt > out.txt` runs the lines of a file. Ctrl+Break
stops a running word. `screen` takes the smallest VESA mode of 32 bits
that holds the screen and its zoom; `close-screen` gives the text mode
back. The sound needs a Sound Blaster 16 (the `BLASTER` variable, which
DOSBox sets). Copy the folder `out/dos/disk` to the DOS disk: its names
are cut to 8.3 as DOS cuts them, so `include games/gfx_breakout.fs`
works without long names; `ed` and `writhdeck` come from its LIB.
`lugforth prog.fs` includes the file at start. Tried in DOSBox and
DOSBox-X.
See
[ports/dos/README.md](../../ports/dos/README.md).

## ESP32

The ESP32 build is ESP32forth with the Lugforth additions (ABC tunes, a
small editor). `ninja esp32` makes
`out/esp32/ESP32forth/ESP32forth.ino`: open it in the Arduino IDE, pick
the board and, in Tools, a partition scheme with SPIFFS ("Default 4MB
with spiffs"), compile and upload. The prompt is on the serial line at
115200 baud: the serial monitor of the IDE will do, but minicom, picocom
or screen are needed for `ed`. Notes on the files, the editor and the
music, with the commands to try; written for an ESP32-C3 and tried
there, except where said.

### Files that survive a reset

The flash holds a file system (SPIFFS), mounted on `/spiffs` at each
boot and formatted by the first boot. Uploading a new program from the
IDE keeps it (unless "Erase All Flash Before Sketch Upload" is on, or
the partition scheme changes).

```
> s" /spiffs/t.txt" w/o create-file throw  dup s" hello" rot write-file throw  close-file drop
> ls /spiffs
t.txt
> cat /spiffs/t.txt
hello
> s" /spiffs/t.txt" delete-file drop
> also SPIFFS SPIFFS.totalBytes . SPIFFS.usedBytes . previous
```

`/spiffs/autoexec.fs` is included at each boot (hit a key within 100
ms to skip it). A file is included with its whole path:
`include /spiffs/melody.fs`. The prompt reads at most 200 characters a
line, and `r~ ... ~` does not continue on the next line when typed (it
does in a file): long texts go in a file.

### Sending files from the PC

`tools/esp32_put.py` (a short name for `tools/board_put.py`, which the
Pico uses too, see below) sends files through the serial line, with the
serial monitor closed (`pip install pyserial` once):

```
$ tools/esp32_put.py /dev/ttyACM0 melody.fs canon.abc     # COM3 on Windows
melody.fs [##############################] 100%
melody.fs: 412 bytes sent, the board reads 412
canon.abc: 230 bytes sent, the board reads 230
```

Each file lands in `/spiffs` under its own name, an old one being
replaced; any bytes can be sent (hexadecimal, 90 bytes a line, each
line waited for), the progress bar goes to the terminal, and the last
number is the size the board reads back. `tools/esp32_put.py --print
file` writes the same Forth lines on the standard output, to paste into
a serial monitor. The Arduino filesystem uploader also works but writes
the whole partition.

### The editor ed

The ed of the other ports needs about 140 KB of heap while it loads and
a C3 has about 70 KB: the ESP32 has a small one,
`ports/esp32/miniedit.fs` (about 6 KB compiled), sent once:

```
$ tools/esp32_put.py /dev/ttyACM0 ports/esp32/miniedit.fs
> ed /spiffs/melody.fs
> 40 120 terminal-size        \ rows, columns: 24 x 80 if not said
```

The first `ed` includes the file, which redefines `ed`. Keys: arrows,
Home, End, PageUp, PageDown, Delete, Backspace, Enter, Tab (two
spaces); Ctrl+S (or Ctrl+O) saves; Ctrl+Q (or Ctrl+X) quits, twice if
the text was not saved; Ctrl+A and Ctrl+E go to the start and the end
of the line, Ctrl+K deletes to its end. The file is in memory, plus 8
KB, and saved by writing it again. Run it from minicom, not from the
serial monitor of the IDE (no escape codes there).

### ABC tunes on a buzzer

A passive piezo goes between a GPIO and GND (an active buzzer only
beeps). On the C3 take 0, 1, 3, 4, 5, 6, 7 or 10; avoid 2, 8, 9 (boot
pins), 18, 19 (USB) and 11 to 17 (flash).

```
> esp32-abc               \ once per boot: loads the ABC reader (12 KB)
> 4 buzzer                \ the piezo is on GPIO 4
> r~ X:1 K:C CDEF GABc ~ abc-play
```

`abc-play` mixes up to four notes at once (the voices `V:1`, `V:2`...
and the chords) in software and sends the sum to the pin as a PWM; a
key typed on the serial line stops it. Tempo and key come from the `Q:`
and `K:` lines. A longer tune goes in a file on the PC, `canon.fs`:

```
esp32-abc
4 buzzer
: canon r~ X:1
L:1/4
Q:1/4=100
K:D
V:1
f2 e2|d2 c2|B2 A2|B2 c2|f2 e2|d2 c2|B2 A2|B2 c2|
V:2
z4 z4 f2 e2|d2 c2|B2 A2|B2 c2|f2 e2|d2 c2|
V:3
z4 z4 z4 z4 f2 e2|d2 c2|B2 A2|B2 c2|
V:4
D,2 A,2|B,2 F,2|G,2 D,2|G,2 A,2|D,2 A,2|B,2 F,2|G,2 D,2|G,2 A,2|
~ ;
canon abc-play
```

```
$ tools/esp32_put.py /dev/ttyACM0 canon.fs
> include /spiffs/canon.fs
```

To play a tune stored as plain ABC text (`canon.abc`), read the file
into memory first (this word was tried on a PC Forth, not on a board):

```
variable sf
: slurp ( a n -- a' u )          \ the whole file in memory
  r/o open-file throw sf !
  sf @ file-size throw drop dup allocate throw
  swap 2dup sf @ read-file throw drop
  sf @ close-file drop ;
```
```
> s" /spiffs/canon.abc" slurp abc-play
```

To play a tune at each boot, write the three lines `esp32-abc`, `4
buzzer` and `include /spiffs/canon.fs` in `autoexec.fs` and send it.
`abc-arp` plays the same tune by turns, one note at a time, if the mix
sounds bad. The same file played on a PC (`gfx-abc`, `abc-play`) now
sounds the voices together too. Details:
[dev/PORTS.md](dev/PORTS.md) and
[ports/esp32/README.txt](../../ports/esp32/README.txt).

## Raspberry Pi Pico

The Pico build is a firmware of its own: the releases carry it as
`lugforth-<version>-pico.zip` (and `-pico2.zip` for the Pico 2, RP2350),
and `ninja pico` makes it (`out/pico/lugforth-pico/lugforth-pico.uf2`).
Hold BOOTSEL while plugging the board, copy the UF2 file to the drive
that appears. The prompt is on
the USB serial port (`/dev/ttyACM0`; minicom, picocom or screen). The
dictionary lives in RAM, 180 KB of heap. Written for a Raspberry Pi
Pico (RP2040) on a Cytron Maker Pi Pico V1, where the buzzer and the
audio jack are on GP18; the sound was heard there, the files below have
been tried in the simulator only (`out/pico-sim/lugforth_pico_sim`).

### Files that survive a reset

The last 1 MB of the flash holds a small file system. The usual words
work (`open-file`, `create-file`, `read-file`, `write-file`,
`close-file`, `delete-file`, `rename-file`, `include`), and so do the
commands `ls`, `cat` and `rm`:

```
> s" t.txt" w/o create-file throw  dup s" hello" rot write-file throw  close-file drop
> ls
t.txt
> cat t.txt
hello
> include melody.fs
> rm t.txt
> pico ffs_free_sectors . forth     \ free sectors of 4 KB: 253 when empty
```

What to know before using it:

- Names have 23 characters at most and there are no folders (a leading
  `/` is ignored). 119 files at most, about 1 MB in all. One file is
  open for writing at a time, 4 files open at most.
- A file is written into free sectors and the directory is written by
  `close-file`: a power cut during a write leaves the old file as it
  was, and a file never closed is never kept.
- Writing is slow. Erasing and programming a 4 KB sector takes about 50
  ms with the interrupts off, so the USB console stops for a moment at
  each 4 KB written. Reading is straight from the memory of the chip.
- The flash wears out, about 100 000 erases of a sector. Saving a small
  file erases 2 sectors (its data and the directory, which alternates
  between two sectors): do not save at each key.
- Loading a new firmware with a UF2 file writes only the sectors of the
  program, so the files should stay (not tried on a board). Erasing the
  whole flash (`flash_nuke.uf2`, `picotool erase`) removes them. There
  is no `autoexec.fs`: a broken one could be removed only that way.
- Blocks (`use`, `block`) do not work: `resize-file` only accepts a size
  that is not larger.

### Sending files from the PC

```
$ tools/pico_put.py /dev/ttyACM0 melody.fs canon.abc
```

`tools/pico_put.py` and `tools/esp32_put.py` are two short names that
call the same script, `tools/board_put.py` (it also takes `--pico` or
`--esp32`). Serial monitor closed, `pip install pyserial` once; on the
Pico the names have no `/spiffs/`. Each file is sent as hexadecimal, 90
bytes a line, an old one of the same name being replaced. To run a
program without keeping it, `tools/pico_evaluate.py file.fs` evaluates
it at once (a text over several lines, such as an `r~ ... ~` tune, goes
through the word `paste`). The names tell the two jobs apart: `put`
copies a file into the flash of the board, `evaluate`
(`tools/pico_evaluate.py`, `tools/esp32_evaluate.py`, both calling
`tools/board_evaluate.py`) types a program at the prompt and keeps
nothing, so a later `include` of it fails. The ESP32 one has no `paste`
to use and sends line by line; it was not tried on a board.

### ABC tunes on GP18

```
> pico-abc                  \ once per boot: loads the ABC reader (12 KB)
> 18 buzzer                 \ the output is on GP18
> r~ X:1 K:C CDEF GABc ~ abc-play
> 440 tone  0 tone          \ a plain tone, then silence
```

`abc-play` mixes up to four notes at once (the voices `V:1`, `V:2`...
and the chords) in software and writes the sum as the level of an 8 bit
PWM; a key typed on the serial line stops it. `abc-arp` plays the notes
by turns. A tune goes in a file sent with `pico_put.py`, then `include
canon.fs` (see the ESP32 section for the shape of `canon.fs`; the first
lines are `pico-abc` and `18 buzzer`). On a bare Pico put a passive
piezo, or a small speaker through a resistor, between a GPIO and GND.
Details: [dev/PORTS.md](dev/PORTS.md) and
[ports/pico/README.txt](../../ports/pico/README.txt). On the Pico the
mix is made in C by a timer interrupt at 31250 samples a second and each
note fades while it sounds: `90 abc-decay` sets how much (0 to 256), `0
abc-decay` gives a flat volume.

### Random music, with a button

`examples/music/abc_random.fs` makes a new tune each time: 12 bars in a
random key, the melody (voice 1) an arpeggio of the chord of each bar,
the accompaniment (voice 2) block chords, a bass line or a counterpoint
against the melody. It plays the tune again and again until you ask for
another one. On a Pico with a button between GP20 and ground (the
internal pull-up is used):

```
$ tools/pico_put.py /dev/ttyACM0 examples/music/abc_random.fs
> pico-abc
> 18 buzzer
> include abc_random.fs
> 20 music-button
> random-music
tune 296102114
```

The button starts another tune; a key typed on the serial line ends
`random-music`. The number is the seed of the tune: `296102114
music-seed` plays that tune again (and others after a press of the
button), and `296102114 rand-seed ! new-tune type` writes it as ABC
text, to keep in a file or to play with `abc-play`. Do not set the seed
and then call `random-music`: it mixes the clock into the seed to give a
new tune each time. On an ESP32 it is the same with `esp32-abc`, `4
buzzer` and `5 music-button` (a button on GPIO 5). On a PC (`gfx-abc`
first, then `include examples/music/abc_random.fs`) there is no button:
any key gives another tune and Ctrl-C ends it. The music uses only notes
of the key, in 4/4 and 3 phrases of 4 bars, the last one ending on V
then I. Any other button or sensor can stop a tune: `' my-test
abc-halt-with` gives `abc-play` a word that returns true to stop (the
default is a key on the serial line). To keep a tune in a file:
`296102114 rand-seed ! save-tune t1.abc` (then `cat t1.abc` shows it on
a Pico, and it can be copied from the terminal). In the browser,
`demo/abc_random.html` (the demo of the site) plays it with WebAudio and
draws the score, with the ABC text and a box for the seed; its buttons
(New tune, Play this seed, Stop) are also what lets a phone's browser
start the sound. `terminal.html?run=abc_random.fs,abc_random_web.fs`
gives the plain console version (any key: another tune). `save-tune` is
not there (no files): copy the ABC text from the page.


## Building

```
sudo apt install ninja-build gcc-arm-none-eabi
git clone git@github.com:luginf/lugforth.git
cd lugforth
./configure.py
ninja
```

Output goes to `out/`: `posix`, `web`, `windows`, `esp32`, `pico-ice`,
`pages` (the GitHub Pages site, `tools/make_pages.py`), plus `*-sim`
builds used for tests. One platform: `ninja posix`, `ninja web`,
`ninja win64`...

* `./configure.py -f` skips the slower components (web, windows).
* `ninja install` installs the posix build to `/usr/bin`.
* ESP32: `ninja esp32-flash` (also `esp32s2-flash`, `esp32s3-flash`,
  `esp32c3-flash`, `esp32cam-flash`); set `PORT=com3` etc. to pick the
  port.

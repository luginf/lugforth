<!-- GENERATED FILE, DO NOT EDIT: built by tools/make_manual.fs from the chapters of docs/CHAPTERS
(docs/en/01_INTRO.md, 02_QUICKSTART.md...). Edit a chapter, then run:
lugforth -e include tools/make_manual.fs -e make-manuals bye -->

> **This file is generated.** It is the whole manual in one file, built from the numbered
> chapters of [`docs/en/`](.) listed in [`docs/CHAPTERS`](../CHAPTERS) (`01_INTRO.md`,
> `02_QUICKSTART.md`, ...). Do not edit it: change a chapter, then run
> `lugforth -e include tools/make_manual.fs -e make-manuals bye`.

# Lugforth manual

![](../images/lugforth_logo.png)

## What is Lugforth?

> **LUGFORTH** n. (21st century; from *Lug*, "a deity who practises all
> the arts", and *Forth*, a language). A small Forth in a single
> program.

In Forth you build a program by defining your own words, one from
another, and you try each one at once, at a prompt. Lugforth is a modern
Forth made for learning and for playing: you type `2 3 + .` and get the
answer, you type `graphic` and draw, you type `440 300 beep` and hear a
note.

It runs the same way everywhere: on a PC (Linux, Windows, macOS), in a
web browser, on an Android phone, and on boards such as the Raspberry
Pi, the Raspberry Pi Pico and the ESP32. What you learn on one carries
to the others, and a program written on the PC usually runs unchanged
on the rest.

Lugforth is free software (Apache 2.0). It is a fork of ueForth by Brad
Nelson, with 64-bit cells, and it ignores case: `DUP`, `dup` and `Dup`
are the same word.

## How to read this manual

You can type the examples from the start, or go straight to the chapter
you care about. The reference, at the end, is there to look things up.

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
| the sources | `git clone https://github.com/luginf/lugforth`, then `make && sudo make install` (or `make install PREFIX=~/.local`, for you alone); `make uninstall` takes it away. It needs Python 3, `ninja` and a C++ compiler. |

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

## Installing from the sources

`make` builds, `make install` copies. Nothing is built during the
install, so `sudo` leaves no file of root in the sources.

```
make
sudo make install                 # in /usr/local
make install PREFIX=~/.local      # or for you alone, without sudo
make uninstall                    # with the same PREFIX
```

It installs, under `PREFIX`:

- `bin/`: `lugforth`, `lugforth-mini` and `lugforth-jit`;
- `share/lugforth/`: the libraries, and `lugforth.lug`, which holds the
  examples: `lugforth ~/.local/share/lugforth/lugforth.lug` opens their
  menu (made only if `zip` is there);
- `share/doc/lugforth/`: this manual and the licenses;
- `lib/liblugiup.so`, for the native windows, if you have built it.

`make uninstall` keeps your settings and your packages. `make test` runs
the tests. To make a package for a distribution, `DESTDIR` goes before
`PREFIX`. On Termux, use `sh ports/termux/install.sh`.

# Learn

Conventions: what you type follows the prompt `>`; what Lugforth answers
is on the next line or after your input. Case does not matter: `DUP`,
`dup` and `Dup` are the same word. Words are separated by spaces, and
almost anything that is not a space can be part of a word name.

## 1. First steps

Start `lugforth` (see the [Quick start](#quick-start)). You get a banner
and the prompt:

```
Lugforth v2027.01.02.9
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

`dup *` squares a number. In Forth you write small words that work on
the stack, then put them together. The stack is often confusing at
first: keep a pencil handy and write it down after each word.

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

On a 64-bit Linux, Termux or Android a float has about 16 digits
(double precision); in the browser and on the boards about 7 (single).
`fvariable` with `f!` and `f@` keeps them all; `sf!` and `sf@` keep 7
everywhere. Use one pair or the other on a variable, not both. `17
set-precision` makes `f.` show more digits.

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

If an error stops the loading, Lugforth says which line and why:

    Error including: squares.fs, line 7: division by zero (-10) in half < squares

Here line 7 called `squares`, which called `half`, where the division
is.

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

### A program under its own name

A `.lug` can also be made from a folder with `zip`. Zip what is in the
folder, not the folder itself, so that `main.fs` is at the root:

```
cd myfolder && zip -r ../mygame.lug .
```

To give a program away, rename the binary after its container: `mygame`
(`mygame.exe`) beside `mygame.lug` runs that container's `main.fs` when
it starts, as `lugforth mygame.lug` would, and the arguments of the
command follow. `mygame --no-lug` or `mygame -e ...` gives the plain
Forth. The binary still named `lugforth` does this only with no argument
(or `--gui`), so `lugforth prog.fs` runs `prog.fs` as always. The `.lug`
is looked for beside the binary, never in the current folder. Not
handled: a symbolic link to the binary (Linux sees the file it points
to) and the AppImage.

The libraries the program loads (`lib-needs`, and `sdl2` under Windows)
can go inside the `.lug`, in a folder `lib/`: they are looked for beside
the binary first, then there. For a Windows program take the `lib/` of
the Windows zip, which has `sdl2.fs` (the `lib/` of the sources does
not). Under Windows the SDL2 DLLs cannot go in the `.lug`: put
`SDL2.dll` (and `SDL2_ttf.dll`, `SDL2_mixer.dll` if the program uses
text or sound) beside `mygame.exe`. They are in the Windows zips of the
releases; `SDL2_image.dll` is not distributed. So a Windows program is
`mygame.exe`, `mygame.lug` with `lib/` inside, and `SDL2.dll`.

A container can have a picture: a PNG file named `icon.png` at its root
(`zip mygame.lug icon.png` adds one; a square of 64 to 256 pixels is
best). The SDL file manager (`filer`) shows it for the selected `.lug`
or `.zip`, when SDL2_image is there, and the web page `play.html` shows
it for the container dropped on it. `lug-turnkey` takes it with
`--icon logo.png`, else from an `icon.png` beside the program. The icons
of your desktop's file manager do not come from it.

Lugforth can gather the files of a program itself, on Linux (and in
principle macOS):

```
lugforth -e lug-turnkey game.fs mygame --bin -e bye
```

This makes `mygame.lug` and, with `--bin`, a copy of lugforth named
`mygame`. The sources are read, not run: `include`, `needs`,
`lib-needs`, the libraries behind words such as `opengl`, and each
`s"` string that names a file that is there. A name built while the
program runs (`level` and a number) cannot be seen: add the files or
folders after the name, as in `lug-turnkey game.fs mygame levels/`.

The files keep their places below the folder they share, and a `main.fs`
starts the program. The data is then found inside the container when it
is opened for reading by a relative name and the disk has no such file;
saved games go to the disk as before. Sounds, music, soundfonts and
fonts are read by C libraries that cannot look into a container: ship
them beside the program, as well as the native libraries (SDL2,
`liblugiup.so` for the `ui` words). Read the list and the warnings the
command prints, then try the result from another folder.

The file managers of the examples (`examples/utils/filer.fs`,
`ui_filer.fs`, and the Files window of the desktop) show a `.lug` as a
folder: you can go into it, and copy, move or delete files in and out.

An ordinary `.zip` is treated the same way, by these file managers and by
the words above (`cd photos.zip`, `ed notes.zip/todo.txt`). Writing into
an archive writes the whole file again, and its comment, if it had one,
is lost: keep a copy of an archive you care about. An encrypted or zip64
archive can be listed but not changed, and encrypted files cannot be
read. While an archive is written, its old content is kept beside it in
`name.zip.saving`; if a write is cut, that file is the archive as it was:
put it back under its name, and Lugforth writes nothing there until you
have.

### All the examples in one file

`lugforth.lug`, attached to each release, is such a container: the
examples of Lugforth with a launcher. Put it beside the `lugforth` of the
release and start `lugforth` with no argument, or run

```
lugforth lugforth.lug
```

The menu opens in an SDL2 window: the kinds at the left, their programs
at the right, with the mouse or the arrows, Enter to start, Esc to leave.
Without SDL2 or a display it is drawn in the terminal; `--text` asks for
that one:

```
lugforth lugforth.lug --text
```

`lugforth --gui` (or `lugforth --gui lugforth.lug`) runs the menu of the
terminal in the SDL console. With the file beside it, `lugforth
--no-lug` gives the prompt back.

The programs are listed by kind: games (terminal, SDL2 window, native
window, 3D), graphics, music, stories, tools and the lessons. Closing a
program comes back to the menu. A terminal program opens in a window of
its own; those that take an argument or start words run in the terminal
the menu was started from, and need one. In the terminal menu, a number
starts a program and `q` leaves. From the source tree the same menu is
`lugforth examples/main.fs`, and `ninja` makes the file in `out/`
(`ninja lug` for the file alone). It is made for Linux. Under Windows it was tried
under wine only, with the `-mingw` zip of the release (not the other
one): run `lugforth` beside `lugforth.lug`, with the `lib/` of the
release beside `lugforth.exe`. Eight programs do not start there: the
roguelike, the TIC-80 demo, the random tunes, the piano roll, the FM
keyboard, the two file managers and the desktop. One program alone
starts with `/` or `\`: `lugforth lugforth.lug\lessons\01_hello.fs`.
macOS and Haiku read `.lug` files too but the menu is not tried there.

What a program needs is what it needs anywhere. With the `lugforth`
binary alone, the lessons, the console games and the plain SDL2 games
run. The 3D programs, the roguelike and the random tunes load a library
of Lugforth: use `lugforth-full`, or put `lugforth-lib.zip` beside
`lugforth`. The native windows need `liblugiup.so` (see the chapter on
the `ui` words). The soundfont of the music examples is not in the file.

The list is `catalogue.txt`, one line per program; its header says the
fields. A program added to the examples takes a line there.

To turn programs off and on, or take them out, press E in the window (or
click Edit): a click or space switches a program, Del or "remove" takes
it out after a question. In a terminal, `e` in the menu does the same, or

```
lugforth lugforth.lug --edit
```

A program turned off stays in the file and can be turned on again. A
removed one loses its line and, in a `.lug`, the files that only it uses:
a file that another entry or another source names is kept, and the
terminal says which. This cannot be undone, so keep a copy of the
`.lug`. The files a removed program loaded are not looked for. From the
source tree only the line is removed.

## 9. When it goes wrong

| Message | Meaning |
|---|---|
| `ERROR: foo NOT FOUND!` | the word `foo` is not defined (typo, or not loaded yet) |
| `STACK UNDERFLOW` | a word wanted more numbers than the stack held |
| `ERROR: division by zero (-10) in half < squares` | what happened, its `throw` code, and where: in `half`, called by `squares` |
| `ERROR: return stack overflow (-5) in r` | a word called itself too deep, most often without end: `: r recurse ;` (Linux, Termux) |
| `ERROR: exception 99` | a `throw` with a number that has no text of its own |
| `Error including: file, line 7` | an error stopped the loading of that file at this line |

The words after `in` are only known on some systems for a bad address
or a division by zero (Linux and Termux); for a `throw` they are known
everywhere.

Forth's messages are short. After an error Lugforth empties the stack
and gives the prompt back. A few habits save hours:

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
`help dup` what the manual says of a word (see [Help](#help)), `words`
lists the words, `see name` shows how a word is written. The reference
of every word is the last part of this manual.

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

### Help

`help dup` shows what the manual says of a word: its stack effect, what
it does, and the sections to read. `help The stack` shows a section by
its title, and `help topics` lists the chapters. This reads `MANUAL.md`,
looked for beside `lugforth`, in `share/doc/lugforth` (where
`make install` puts it) and in the `lugforth.lug` beside it. Set
`LUGFORTH_DOC` to the folder if it is elsewhere.

The manual is the French one when the system is in French (`LC_ALL`,
`LC_MESSAGES` or `LANG`). `help-fr` and `help-en` choose the language
until you leave.

### Libraries

A few big libraries are not built in: they are files of the `lib`
folder, read when needed. Most load by themselves when you call their
word (`writhdeck`, `opengl`, `gfx-tic80`). For the others:
`lib-needs httpd.fs` loads a small web server, `lib-needs telnetd.fs`
a Telnet server, `lib-needs pthreads.fs` threads on several cores.

### Packages

A package is a program or a library somebody else wrote, kept in a git
repository. You get it from a *source*: a list of packages that you
chose to trust. This needs `git` (Linux, macOS, Haiku, Termux).

```
lugforth --pkg add-source NAME https://github.com/someone/their-list
lugforth --pkg list
lugforth --pkg install hello
lugforth --pkg run hello
```

An installed library loads with `lib-needs hello`. The other commands
are `installed`, `remove`, `sources`, `remove-source`, and:

- `refresh` reads the lists again. Nothing installed changes;
- `upgrade` moves a package (or all of them) to what the list says now,
  and asks first;
- `rollback` goes back to the version before.

At the prompt, `lib-needs pkg` gives the same as words: `pkg-list`,
`pkg-install hello`, and so on.

A package runs with all your rights, like any program: add only the
sources you trust. A list is read, never run, and it names the exact
commit of each package, so what you get is what its author looked at.

To publish your own, make a git repository with one file named
`packages`, an entry for each package, and a blank line between them:

```
Package: hello
Version: 1.0
Repo: https://github.com/you/hello
Commit: the 40 digits that git rev-parse HEAD gives
License: MIT
Description: says hello
```

The repository of the package `hello` has a file `hello.fs` at its root.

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

The editor takes the block number as `list` and `load` do:

```
use squares.fb
1 blocks-editor         \ edits block 1
blocks-editor           \ the block last listed (with an empty stack)
```

A block is 16 lines of 63 characters. `^S` saves, `^Q` quits, `PgUp` and
`PgDn` change block, `^G` goes to a block by its number, `^L` saves and
loads the block, `^X` cuts a line, `^C` copies it, `^V` pastes it, `^N`
opens a blank line, `^T` turns insertion on or off and `^U` brings back
the block as it was last saved. `blocks-editor 1` works too.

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
| `gfx_floe.fs` | a sliding puzzle, 24 levels found by a solver |
| `gfx_corridor.fs`, `gfx_dungeon.fs`, `gfx_raycaster.fs` | 3D views drawn by the program itself |
| `chess/`, `draughts/`, `reversi/`, `qaranta/`, `hexxataxx/` | board games against the computer |
| `halebarde/`, `mortelle/`, `ur/` | Halebarde et Gonfanon, Mortelle, the Royal Game of Ur (also in 3D, `ur/gl_ur.fs`) |
| `zmachine.fs` | plays text adventures (Infocom, Inform) |
| `fm/gfx_fm.fs` | a synthesizer you play with a MIDI keyboard |
| `synth/gfx_synth.fs` | a synthesizer in stereo, with a chorus and a reverb |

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
windows. The examples are copied to a folder you can edit. A phone keyboard bar gives Tab, the arrows and Ctrl.

**Termux (Android).** `sh ports/termux/install.sh`, in a clone of the
sources, builds Lugforth on the phone. With the app Termux:GUI the `ui`
words work, and `lugforth-games` lists the games in windows, the Royal
Game of Ur and Mortelle included.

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

# gfx: graphics, keys and sound (SDL2 on POSIX)

Windows, drawing, keyboard, mouse, images, text and sound for games,
through the shared libraries of SDL2. Nothing is linked into `lugforth`:
the libraries are opened at run time (`dlopen`) the first time you use
them.

```forth
gfx                          \ load, gfx becomes your vocabulary
3 to zoom  320 240 screen     \ 320x240 logical pixels, shown 3 times bigger
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

Examples: `gfx_demo.fs` (tour of the words), `gfx_breakout.fs` (a
game, about 200 lines), `gfx_drums.fs` (16-step drum machine),
`fm/gfx_fm.fs` (two operator FM synthesizer, MIDI in, kept out of the
interpreter: see `fm/README.md`), `music/synth/gfx_synth.fs` (a
synthesizer in stereo, with a chorus and a reverb), `gfx_pianoroll.fs` (piano roll with
soundfont playback and export to `.mid` and ABC, POSIX only),
`gfx_roguelike.fs` (tile sheet, with music), `gfx_3d.fs` (turning
wireframe cube, pyramid and octahedron), `gfx_2048.fs` (2048 with a
slide and pop animation, `--no-anim` turns it off; digits drawn from a
3x5 bitmap), `pinball/pinball.fs` (a pinball in the style of Night
Mission, fixed point physics). Breakout, drums, the FM synthesizer and
roguelike also run in the browser.

`gfx` was first named `sdl2`; the old names still work (see
[Names](#names)). The same short words run without SDL on the boards,
DOS and the web.

All words: [09_GFX-words.md](09_GFX-words.md). The short words also exist in
the web build, see [08_GFX-web.md](08_GFX-web.md).

## Names

The loaders have neutral names, as the words run with or without SDL.
Each old name still works and does the same:

| Loader | Old name | POSIX, Windows, macOS | Boards (Pi, PC) and DOS | Web |
|---|---|---|---|---|
| `gfx` | `sdl2` | loads SDL2: window, drawing, keys, mouse, beeps | the framebuffer, the same words | the canvas, the same words |
| `gfx-image` | `sdl2-image` | loads SDL2_image: images from files | `gfx`: the images are built into the kernel | `gfx`: images by URL |
| `gfx-font` | `sdl2-ttf` | loads SDL2_ttf: TrueType fonts | `gfx`: `load-font` scales the built-in 8x8 font | not there (no text words) |
| `gfx-sound` | `sdl2-mixer` | loads SDL2_mixer: sound files, music, soundfont | `gfx`: no files, the synthesizer only | `gfx`: no MIDI, no soundfont |
| `gfx-abc` | `sdl2-abc` | tunes in ABC notation, through the mixer | the same, by the synthesizer | the same, by WebAudio |

So a program that says `gfx gfx-font` runs on Linux and on a Pi alike.
The raw names of the C libraries (`SDL_Init`, `TTF_OpenFont`,
`Mix_PlayMusic`...) keep their SDL names, on POSIX only.

## Packages

| Loader        | Library needed       | Debian/Ubuntu package  | Adds                        |
|---------------|----------------------|------------------------|-----------------------------|
| `gfx`        | libSDL2-2.0.so.0     | `libsdl2-2.0-0`        | window, drawing, input, beeps |
| `gfx-image`  | libSDL2_image-2.0.so.0 | `libsdl2-image-2.0-0` | sprites (PNG, JPG, BMP...)  |
| `gfx-font`    | libSDL2_ttf-2.0.so.0 | `libsdl2-ttf-2.0-0`    | text with TrueType fonts    |
| `gfx-sound`  | libSDL2_mixer-2.0.so.0 | `libsdl2-mixer-2.0-0` | sound files, music, mixing, soundfont |
| `gfx-abc`    | (`gfx-sound`, and a soundfont for MIDI) | `fluid-soundfont-gm` or your own `.sf2` | tunes in ABC notation |

Typing a loader again puts `gfx` back on top. All words below live in
the `gfx` vocabulary, with the raw C names (`SDL_Init`, ...) for
anything without a short word. `gfx` is also where your definitions go.

## Short words (`gfx`)

Screen: `screen ( w h -- )`, `close-screen`, `zoom` (value, set before
`screen`), `title ( a n -- )`, `fullscreen ( f -- )`, `cursor ( f -- )`,
`width`, `height`.

On a Linux text console (no X, no Wayland) SDL2 draws with its KMSDRM
driver; the windows, keyboard and mouse work and `flip` draws an arrow
for the mouse. You must be in the `input` group, and `SDL_VIDEODRIVER`
is chosen by SDL (or set `SDL_VIDEODRIVER=kmsdrm`). Details and traps:
`docs/en/dev/PORTS.md`.

Colors: `color ( $rrggbb -- )`, `rgb ( r g b -- )`,
`rgba ( r g b a -- )`, `alpha ( a -- )`, and named colors
`black white red green blue yellow cyan magenta orange purple pink brown gray`
(`red color`), and `ink ( n -- )`, a color by number from 0 to 15 (0
black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6 cyan, 7 white...).

Drawing: `cls`, `dot ( x y -- )`, `line ( x1 y1 x2 y2 -- )`,
`box ( x y w h -- )`, `frame ( x y w h -- )`, `hline ( x y w -- )`,
`disc ( cx cy r -- )`, `circle ( cx cy r -- )`, `flip`,
`pixel@ ( x y -- $rrggbb )`.

Pixels from memory: `draw-pixels ( a w h x y dw dh -- )` draws w x h
pixels of 32 bits (`$rrggbb`, as `l!` writes them) from the address a,
stretched to dw x dh at x y; `draw-indexed ( a w h pal x y dw dh -- )`
takes one byte a pixel, the number of a color in the cells at pal (a
palette of `$rrggbb`). A whole frame drawn in memory is shown at once
(the TIC-80 words below do so). `draw-indexed-key ( a w h pal key x y
dw dh -- )` leaves the color number key transparent, so a second layer
goes over the first; `draw-pixels-blend` (POSIX) keeps the alpha byte
of `$aarrggbb`.

Frame loop: `events` (call once per frame), `quit?`, `quit!`, `wait`,
`ticks ( -- ms )`, `delay ( ms -- )`, `dt` (ms taken by the last frame).

Input: `pressed? ( key -- f )` with `[char] a`, `key-left key-right
key-up key-down key-space key-enter key-esc key-tab key-backspace`,
`LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`, `mouse-x`, `mouse-y`,
`last-key`, `wheel`, `typed` (the next typed character, for a prompt in
the window), `unpress`. Same names and meaning as the generic graphics
interface. `scan? ( scancode -- f )` tells whether a key is held by its
place on the keyboard (SDL scancode: 4 is the key A of a QWERTY, 20 is
Q...), whatever the layout: use it for a piano or WASD style row of keys
that must not move on an AZERTY keyboard. `pad-button? ( player button
-- f )`: button 0 to 7 (up, down, left, right, A, B, X, Y) of gamepad 0
to 3, the left stick counting as the arrows (SDL game controllers, the
Gamepad API of the browser; not in the static build, which has no
joystick support).

Beeps (no library beyond libSDL2): `beep ( freq ms -- )` queues a tone,
so several `beep` in a row play as a melody. `wave` sets the shape (0
square, 1 triangle, 2 saw, 3 noise, 4 sine), as `color` sets the color:
`1 wave`, or the words `square triangle saw noise sine`.
`beep-volume ( n -- )` and `pitch-drop ( n -- )` work the same way; read
a setting back with `wave@`, `beep-volume@`, `pitch-drop@`. `to wave`
still works. Also `silence`, `beeping?`. Samples computed by the
program: `audio-queue ( a n -- )` plays n samples of 16 bits (mono,
44100 Hz) after those queued before, `audio-queued ( -- n )` tells how
many wait (the sound of TIC-80 below uses them).

Stereo: the sound has one channel until `audio-stereo` opens two (until
`close-screen`, or `audio-mono`). Then `hit-pan ( n -- )` places the next
hits (see below), from -100, left, to 100, right, as in
`-60 hit-pan  200 80 drum-hit`; `beep` and `play` stay in the middle.
`audio-queue2 ( a n -- )` plays n pairs of 16-bit samples, left then
right, and turns the stereo on by itself. A program that computes its
sound puts a word ( n -- ) in `stereo-hook`: it adds n samples to the
cells of `mix`, the left, and of `mix-right`, as
`music/synth/gfx_synth.fs` does. Not on the boards, and no `stereo-hook`
on the web.

`play ( a n -- )` queues notes written in MML (Music Macro Language, the
`PLAY` of the BASICs of MSX, GW-BASIC and QBasic):
`s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play`.

| Command | Meaning |
|---|---|
| `c d e f g a b` | a note; `#` or `+` after it sharpens, `-` flattens |
| a number after a note | its length: 4 quarter, 8 eighth, 1 whole; a dot adds half (`c4.`) |
| `r` or `p` | a rest (same length syntax) |
| `o4` | the octave, 0 to 8; `o4 c` is the middle C (262 Hz) |
| `<` `>` | one octave down, up |
| `l8` | the default length |
| `t120` | the tempo, in quarters a minute |
| `n49` | a note by number: n1 is the lowest C (octave 0), n49 is the middle C; n0 is a rest |
| `&` | ties a note to the next one of the same pitch: `c4&c8` |
| `v8` | the volume, 0 to 15 (it sets `beep-volume`) |
| `w1` | the wave, as `1 to wave` (not part of the usual MML) |

Spaces are free; the settings stay from one `play` to the next.
Differences from the dialects: the octave numbering is the MSX one
(`o4 c` is the middle C; check a tune written for another dialect, they
differ); no chords, no `m` modes (legato, staccato) and no `x` (play a
string variable). It works at the prompt after `gfx` (the console
window, the boards, the web page).

Several voices: a comma in the string starts another voice, and the
voices start together (`s" o4 e d c d e e e2, o3 c1 g1" play`). 4 voices
at most, 512 notes each; each voice begins with the octave, length,
tempo, wave and volume the `play` started with. On Linux the voices are
mixed into one buffer and queued whole (so a very long tune takes a
moment to prepare); on the boards each voice has its own queue; on the
web page the notes of every voice are scheduled from the same moment.

Envelope: `adsr ( attack decay sustain release -- )` (ms, ms, percent,
ms) shapes every `beep` and every note of `play`; the release is the end
of the note, not added to it. `adsr@` reads the values, `adsr-off`
removes the envelope (the default). Hits and ABC tunes are not affected.

Hits: `drum-hit ( freq ms -- )` starts at once and plays over other
sounds (8 at a time), fading out; `pitch-drop` (percent) makes the pitch
fall, enough for a kick drum. Call `flip` or `delay` regularly, as a
game loop does. Use `beep` or `drum-hit` in a program, not both.

## Images (`gfx-image`)

`load-image ( a n -- img )`, `free-image`, `image-size ( img -- w h )`,
`draw ( img x y -- )`, `draw-size ( img x y w h -- )`,
`draw-part ( img sx sy sw sh x y w h -- )` for sprite sheets,
`image-alpha`, `image-tint`. Load images after `screen`. A name with
directories that is not found is tried again without them, so
`s" examples/tiles.png" load-image` also works from inside `examples/`.

`load-image` takes the name of a file (PNG, JPG, BMP...) and leaves
a number, the image: keep it in a `constant` or a `value`, and give it
to the words that draw. From the top of the sources:

```forth
gfx-image
400 300 screen
s" docs/images/lugforth_logo.png" load-image constant logo
logo image-size . .                        \ 96 96
$202040 color cls
logo 10 10 draw                            \ its own size, corner at 10 10
logo 150 10 192 192 draw-size              \ twice as big
logo 23 14 49 38  10 150 98 76 draw-part   \ a piece of it: the name, x2
flip
```

Nothing shows before `flip`, like the other drawing words. In a
game, draw the images again at each frame, after `cls`. `free-image`
gives the memory back when the image is no longer needed. A name that
cannot be read stops with the error of SDL; `try-image` leaves 0
instead.

## Text (`gfx-font`)

`load-font ( a n pt -- font )`, `font ( font -- )`, `free-font`,
`text ( x y a n -- )` in the current color, `text-size ( a n -- w h )`.

## Sound (`gfx-sound`)

`load-sound ( a n -- snd )`, `play ( snd -- )`, `free-sound`,
`sound-volume`, `stop-sounds`, `sounds-playing`,
`load-music ( a n -- mus )`, `music ( mus -- )` (loops), `music-once`,
`stop-music`, `music-volume`, `music?`, `free-music`. Overlapping sounds
are mixed.

Music files: OGG, MP3, FLAC, Opus, WAV, MOD and MIDI, as far as your
SDL2_mixer has the decoders. MIDI needs a soundfont:
`soundfont ( a n -- )` sets a `.sf2` or `.sf3` (`soundfont?` returns a
flag instead of throwing). The name is tried as given, then in the
current directory, then in the script's directory, so
`s" mygame.sf2" soundfont` finds a file beside the program. Without one,
FluidSynth uses the system soundfont if there is one.

## Tunes (`gfx-abc`)

Tunes written in [ABC notation](https://abcnotation.com/), a text format
for melodies, can be played with the soundfont. Type `gfx-abc` once (it
loads `gfx-sound` if needed). Since ABC uses the bar character, write
the tune with `r~ ... ~`, a multi-line string that ends at a tilde:

```forth
sdl2-abc
s" gm.sf2" soundfont?  drop        \ optional, a soundfont beside the program
: tune r~ X:1
T:Scale
M:4/4
L:1/4
Q:1/4=120
K:C
%%MIDI program 0
C D E F | [CEG]2 z2 |
~ ;
tune abc-play                      \ once; abc-loop repeats; tune-stop stops
```

`abc ( a n -- )` reads the tune; `tune-play`, `tune-loop`, `tune-stop`
and `tune-playing?` play it; `abc-play` and `abc-loop` do both. After
`abc` you can change `tune-bpm` and `tune-program` (General MIDI
instrument), read `tune-ms` and `tune-notes`, or write a MIDI file with
`tune-save`.

Understood: `K:` `L:` `M:` `Q:` and `%%MIDI program n`; notes,
accidentals, octave marks, lengths, rests, chords, ties, broken rhythm,
tuplets, bar lines. Skipped: chord symbols, decorations, grace notes,
comments, lyrics. Not supported: repeats, several voices, tempo changes.
At most 1024 notes. The web build has the same words with a simple
synthesizer.

## Console window (`sdl2_console.fs`)

In the console window, `graphic` makes the drawing words work at the
prompt (`0 0 100 100 line`): a 640x480 texture receives them, drawn
under the text from its top left corner; `cls` clears it, `flip` redraws
the window. It is shown a whole number of times its size, so that its
pixels stay sharp: as many times as the window holds, or `n
graphic-zoom` (`2 graphic-zoom`, 0 for automatic; what does not fit is
cut). A window smaller than the drawing shrinks it. `w h graphic-size`
sets the size of the texture (16 to 4096).
A program that calls `screen`
ends it. The pen is saved and restored around each redraw.

`w h screen` typed at the prompt of the console window (not run by a
program loaded with `include` or from the menu) does the same as `w h
graphic-size`: its own window would be covered by the text at the next
key, so the console takes the window back and the drawing words typed
next draw under the text, as in the example of the images above. `cls`
clears the layer to transparent there: the text stays readable, and the
color of `cls` is not seen.

`n graphic-paper` gives the drawing a background: the next `cls` fills
it with that color instead of clearing it to transparent (`4
graphic-paper cls`: blue paper; `-1 graphic-paper` goes back to
transparent, the default). It changes nothing until the next `cls`.

`fg bg console-colors` sets the colors of the text and of the background
of the console window, as `SCREEN 7,4` in the BASIC of the Thomson TO7:
`7 4 console-colors` writes white on blue. A number from 0 to 15 is a
color of `ink` (0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6
cyan, 7 white, then 8 gray to 15 light gray), any other is `$rrggbb`
(`$ffb000 0 console-colors`), and -1 keeps a color as it is (`-1 1
console-colors`: red background). It is found at the bare prompt, with
no `graphic` first; the text already written takes the new colors, and
so does what the drawing layer leaves transparent. With the menu
(`desktop`), the colors are kept in `lugforth.ini` like those of the
Colors menu. On Android the same word works (same code, not tried on the
phone), but nothing keeps the colors for the next start.

`lugforth --gui [file.fs]` opens a console window (`type` and `key` go
to an SDL window). The code is part of the binary: `gui-load` loads it,
then `desktop console` starts it (Android uses
`gui-load smooth-font console`). Without SDL2 or a display, `--gui` says
so and keeps the terminal.

The menu is hidden: the button at the top right, or F10, shows it (a
right click on the open menu closes it; a right click on the button
hides the button, and on its place shows it again) (Examples, only when
the folder holds `.fs` files, View, Colors, Font, Help). Examples lists
the `.fs` files of `LUGFORTH_EXAMPLES` (default: the current directory).
Colors has a color picker for the text and for the background (a square
of saturation and brightness, a strip of hues, the hex value) and a few
themes. Alt+Enter, or View, toggles full screen. Font lists the fixed
width TrueType and OpenType fonts found in `/usr/share/fonts`,
`~/.local/share/fonts` and `~/.fonts` (the wheel scrolls a long menu).
View also has More margin and Less margin (`margin=` in the `.ini`, in
pixels). Also: mouse selection (copied), middle click or Ctrl+V to
paste, wheel or PageUp/PageDown to scroll back, Ctrl+wheel, Ctrl +/-,
Ctrl 0 for the text size. ASCII only.

Settings are kept in `lugforth.ini` in `~/.config/lugforth` (or
`LUGFORTH_HOME`):

```
size=15
fg=D2D2D2
bg=000000
font=/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf
margin=12
fullscreen=Alt+Enter
```

`fullscreen=` is the key of full screen: `Alt+Enter`, `F11`,
`Ctrl+Shift+F`...

`font=` wins over `LUGFORTH_FONT`, then DejaVu Sans Mono and other
common fonts of the system. `ports/posix/sdl2_console_tests.fs` tests
the settings (dummy drivers, like the other SDL tests).

## TIC-80 words (`gfx-tic80`)

`gfx-tic80` loads the words of the fantasy console TIC-80 into the
vocabulary `tic80`, over `sdl2`, so that a cartridge written for the
Forth of Lugforth inside TIC-80 (`ports/tic80`) also runs in a window
here. On the web page the words are the same: type a cartridge at
the prompt of `terminal.html`, or `include` a file the page serves
(`ports/web/BUILD` copies the files to `out/web`).

```forth
gfx-tic80
include game.fth  \ a cartridge written for TIC-80
tic80-run          \ BOOT once, then TIC 60 times a second; Esc ends it
```

`lugforth game.fth` does it all for a cartridge of TIC-80, known by the
`script: forth` that TIC-80 writes in its header: `gfx-tic80`, the file,
then `tic80-run`. A cartridge can also do it itself, as
`tic80_hello.fth` does, so that `include` alone runs it: `[DEFINED]
gfx-tic80 [IF] gfx-tic80 [THEN]` at the top, `[DEFINED] tic80-run [IF]
tic80-run [THEN]` at the end (TIC-80 has neither word and skips both);
then `lugforth` does not run it a second time.

The names and stack effects are those of `ports/tic80/api.h` (the pForth
binding TIC-80 had), the last argument on top: `CLS ( color -- )`, `PIX
( x y -- color )`, `PIX! ( x y color -- )`, `LINE ( x0 y0 x1 y1 color --
)`, `RECT` and `RECTB ( x y w h color -- )`, `CIRC` and `CIRCB ( x y r
color -- )`, `ELLI` and `ELLIB ( x y a b color -- )`, `TRI` and `TRIB (
x1 y1 x2 y2 x3 y3 color -- )`, `PAINT ( x y color border -- )` (border
-1: the area of the same color), `CLIP ( x y w h -- )`, `CLIP0`, `PRINT
( a n x y color fixed scale alt -- width )` with the font of TIC-80,
`TRACE ( a n color -- )`, `SPR ( id x y colorkey scale flip rotate w h
-- )` (colorkey -1: none; flip 1 across, 2 upside down; rotate 1 to 3
quarter turns), `MAP ( cellx celly cellw cellh sx sy colorkey scale --
)`, `MGET ( x y -- tile )`, `MSET ( x y tile -- )`, `FGET ( id flag -- f
)`, `FSET ( id flag f -- )`, `BTN ( id -- f )`, `BTNP ( id hold period
-- f )`, `BTNR ( id -- f )`, `KEYPRESSED`, `KEYP` and `KEYR` (key codes
1 to 94 of TIC-80), `MOUSE ( -- x y left middle right scrollx scrolly
)`, `TIME ( -- ms )`, `TSTAMP ( -- s )` (not on the web), `EXITGAME`,
`PMEM ( index -- n )` and `PMEM! ( n index -- )` (in memory only, not
kept in a file).

The other words of the API are here too: `PEEK ( addr bits -- n )`,
`POKE ( addr n bits -- )` (bits 8, 4, 2 or 1), `PEEK1` `PEEK2` `PEEK4 (
addr -- n )`, `POKE1` `POKE2` `POKE4 ( addr n -- )`, `MEMCPY ( dst src
size -- )`, `MEMSET ( dst value size -- )`, `VBANK ( bank -- previous
)`, `SYNC ( mask bank tocart -- )`, `RESET`, `FONT ( a n x y chromakey
cw ch fixed scale alt -- width )` (the characters are the sprites 256
to 511), `TTRI ( x1 y1 x2 y2 x3 y3 u1 v1 u2 v2 u3 v3 texsrc colorkey z1
z2 z3 depth -- )` (texsrc 0 the tiles, 1 the map, 2 the other bank),
`RRECT` and `RRECTB ( x y w h color radius exponent -- )`, `SFX ( id
note octave duration channel volume speed -- )` (note -1: the note of
the effect; duration -1: until stopped; id -1 stops the channel),
`MUSIC ( track frame row loop sustain tempo speed -- )` (track -1
stops), `FFT` and `FFTS ( start end -- n )` (always 0 here: no sound
input).

The memory of TIC-80 is there at its addresses, so the usual pokes
work: the screen from 0 (two pixels a byte, the left one in the low
four bits), the palette at `$3FC0`, the palette map at `$3FF0` (a color
drawn becomes another one), the transparent color of bank 1 at
`$3FF8`, the screen offset at `$3FF9`, the tiles and sprites at
`$4000`, the map at `$8000`, the gamepads, mouse and keys at `$FF80`
(written each frame), the sound registers at `$FF9C`, the waves, sound
effects, patterns and tracks from `$FFE4`, `PMEM` at `$14004`, the
flags at `$14404`, the font at `$14604` (`PRINT` reads it). `VBANK 1`
draws on a second screen shown over the first, its transparent color
left out.

The screen is 240x136, shown 3 times its size, in the 16 colors of
SWEETIE-16; colors are numbers from 0 to 15. The buttons of player 1
are the arrows and Z X A S, by their place on a QWERTY keyboard as in
TIC-80; gamepads 1 to 4 are the players 1 to 4 (buttons 0 to 31).
While `tic80` is in the search order its `CLS` and `LINE` hide those of
`sdl2` (Forth ignores case), and the words of the cartridge go into
`tic80`.

The sections a cartridge carries in its comments (`\ <TILES>` ... `\
</TILES>`) are read as the file is included: `TILES` (tiles 0 to 255),
`SPRITES` (256 to 511), `MAP`, `FLAGS`, `PALETTE` (line 000 for both
banks, 001 for bank 1), `WAVES`, `SFX`, `PATTERNS`, `TRACKS` and
`SCREEN`; the banks 1 to 7 (`<TILES1>`...) are skipped. The `\ ` of
`tic80` reads them, so the cartridge must be included with `tic80` in
the search order (after `gfx-tic80`); a cartridge that runs itself
calls `tic80-run` after its sections.

`tic80-run` keeps a copy of the memory as loaded: `RESET` goes back to
it (`PMEM` kept) and runs `BOOT` again, `SYNC` copies parts of it (bank
0 only). Each frame the sound registers are filled (music, then
effects), `TIC` runs, the four channels are played for a sixtieth of a
second, and the screen drawn in memory is shown whole by `flip`
(`draw-indexed`, and `draw-indexed-key` for bank 1).

Not here: the blit segment of `$3FFC` (`SPR` and `FONT` always use 4
bits a pixel), the alternate font of `PRINT`, the remap of `MAP`, the
border around the screen, stereo (the sound is mono), the callbacks
`SCN`, `BDR`, `OVR`. The demos of TIC-80 in Forth
(`demos/forthdemo.fth`, `demos/bunny/forthmark.fth`) run as they are.

## Limits

* Calls pass integers and pointers only: no floats or structs by value
  (`SDL_RenderCopyEx`, rotation...).
* No callbacks from C into Forth: audio uses queues (`beep`, `drum-hit`)
  or the mixer.
* Mouse positions are in logical pixels, whatever the `zoom`.
* `pressed?` reads the held state once per `events`; a press shorter
  than one frame is missed.
* Names ignore case, so the function `SDL_Quit` is bound as
  `sdl-shutdown`; `SDL_QUIT` is the event constant.

## Tests

They need the libraries, so `ninja posix` does not run them:

```sh
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_tests.fs
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth lib/tic80_tests.fs
```

Same for `sdl2_media_tests.fs` (from the top of the sources: it loads
`docs/images/lugforth_logo.png`) and `sdl2_abc_tests.fs`.

# gfx short words for the Web

The web build has the same `gfx` short words as the Linux build
([07_GFX.md](07_GFX.md)), drawn on an HTML canvas. A game written with them
runs unchanged in both: `examples/games/gfx_breakout.fs` is loaded as is
by `ports/web/gfx_breakout.html`, `examples/music/gfx_drums.fs` by
`ports/web/gfx_drums.html`, `examples/music/fm/gfx_fm.fs` (an FM
synthesizer with MIDI input, see `examples/music/fm/README.md`) by
`examples/music/fm/gfx_fm.html`, `examples/games/gfx_roguelike.fs` (with
its tile sheet `examples/games/gfx_tiles.png`) by
`ports/web/gfx_roguelike.html` and `examples/games/pinball/` by
`ports/web/gfx_pinball.html`, and `examples/games/gfx_raycaster.fs` (a
3D maze, steered with the mouse) by `ports/web/gfx_raycaster.html`. The
cells of the web build are 32 bits: a game that works in 16.16 fixed
point must multiply through `*/` (see the raycaster).

At the prompt of `terminal.html`, as in the console window on Linux,
`graphic` opens a drawing area above the text (640x480; `w h
graphic-size` for another size). Each of its pixels takes a whole number
of screen pixels, in half the height of the page, or up to three
quarters of it for one to one; a narrower page shrinks and smooths it.
`n graphic-zoom` asks for n screen pixels for each (0: automatic as
above); what goes past the page or three quarters of its height is cut.
The drawing words work from the prompt, the terminal staying usable,
also on a phone: `graphic`, then `10 10 150 140 line`,
`red color 200 20 100 60 box`, `cls`. `gfx` alone also gives the sound
words at the prompt (`s" t200 o4 c d e" play`, `440 300 beep`): the
first key press or tap lets the page play sounds.

`n graphic-paper` sets the color the next `cls` fills the drawing area
with (a number from 0 to 15 is a color of `ink`; -1, the default, keeps
the pen color, as before). `fg bg console-colors` sets the colors of the
text and of the page, as `SCREEN 7,4` on a Thomson TO7 (`7 4
console-colors`: white on blue; 0 to 15 are the colors of `ink`, another
number is `$rrggbb`, -1 keeps one as it is); the browser keeps them for
the next visit (localStorage `lugcon-colors`). `gfx-tic80` gives the
words of TIC-80 here too (see [07_GFX.md](07_GFX.md)), with `TSTAMP` missing.

The web build has the layers of Linux (`layers`, `layers-all`,
`layers-base`, `without`, `which`): `terminal.html` starts as a bare
`lugforth`, with forth, shell (empty here) and apps, and a page that
runs a Forth script (a game, `?run=`) keeps every layer.

```forth
gfx                          \ loads on first use, like on Linux
3 to zoom  320 240 screen     \ opens a canvas over the page
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

## Try the games

The page loads its Forth file with an XMLHttpRequest, which browsers
refuse on `file://`, so serve the build directory over http:

```sh
ninja web
cd out/web && python3 -m http.server
# then open http://localhost:8000/gfx_breakout.html
# or            http://localhost:8000/gfx_drums.html
# or            http://localhost:8000/gfx_fm.html
# or            http://localhost:8000/gfx_roguelike.html
# or            http://localhost:8000/gfx_pinball.html
```

Arrows, mouse or touch move the paddle. Space, click or tap launches the
ball. Esc quits, and the page then offers "Play again".

In the drum machine everything can be done with the mouse: click or drag
on the grid, buttons for play/stop, tempo - and + (1 bpm with the left
button, 5 with the right one, hold to repeat), CLR and X (quit), and the
colored pads on the left play the drums. The keyboard works too: space,
up/down (5 bpm), 1 2 3 4, c, Esc.

In the roguelike, arrows or w a s d move, space waits and a click steps
toward the clicked tile.

In the pinball (Night Raid), z and m or the arrows move the flippers,
down held then let go launches the ball, space or n nudges and Enter
starts a game. On a touch screen (or with `?touch` in the address) the
page shows buttons over the game: the two flippers at the bottom,
LAUNCH, START and NUDGE. Each one follows its own finger and sets the
key in `context.sdl.down` (the same codes as the keyboard), so both
flippers can be held at once, which the single pointer of the canvas
cannot do.

The other games (Lode Runner, Corridor, Pac-Man, Digger, Space Invaders,
Snake, Tetris, Dungeon, Raycaster, Floe) show a floating stick at the
bottom left on a touch screen, centered where the finger lands, and the
buttons they need. In Corridor the stick is analog and a drag anywhere
flies the ship too; Minesweeper has a FLAG button that turns the taps
into flags.

## What exists

These words have the same names and stack effects as on Linux, see
[09_GFX-words.md](09_GFX-words.md) for what each one does:

* Screen:
  `screen close-screen screen-open? zoom width height title fullscreen cursor`
* Colors: `color rgb rgba alpha ink` and the named colors
  `black white red green blue yellow cyan magenta orange purple pink brown gray`
* Drawing: `cls dot line box frame hline disc circle flip pixel@`,
  `draw-pixels draw-indexed`
* Timing: `ticks delay dt`
* Input:
  `events quit? quit! pressed? scan? last-key mouse-x mouse-y wheel`,
  the `key-` constants
  (`key-left key-right key-up key-down key-space key-enter key-esc key-tab key-backspace`)
  and `LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`
* Images (the words of `gfx-image`, which is a no-op here):
  `load-image free-image image-size draw draw-size draw-part image-alpha image-tint`
* Beeps and hits:
  `beep drum-hit pitch-drop silence beeping? wave beep-volume audio-open audio-open? latency`

## What is different

* **Not available:** the raw `SDL_` words, `gfx-font`, the sound and
  music files of `gfx-sound` (`load-sound`, `play`, `load-music`,
  `music`...), and a few helpers:
  `wait sdl-error window-handle renderer pen pen-r pen-g pen-b pen-a sample-rate`.
* **`screen`** puts a black layer with its own canvas over the whole
  page, so the terminal is hidden while the game runs. The canvas keeps
  its aspect ratio, shown at `zoom` times its size or smaller if the
  window is too small. `close-screen` removes it.
* **`flip`** waits for the next animation frame, so games run at the
  screen refresh rate, and stop while the tab is hidden.
* **Keys** are taken from the terminal while a screen is open: they do
  not end up typed in it. Combinations with Ctrl, Alt or Meta and the F
  keys are not intercepted (Ctrl combinations are still handled by the
  terminal, as in any page of the web build).
* **`pressed?`** also sees a key or button pressed and released between
  two `events`, which the Linux version misses.
* **Mouse and touch** positions are in logical pixels, as on Linux, and
  a touch counts as `LEFT-BUTTON`.
* **On a phone**, the keyboard of the device does not come up while a
  screen is open: the terminal gives the focus to its hidden text field
  on a tap only when no screen is open, and `screen` takes the focus
  away from it.
* **Images** are loaded by the browser, so any format it reads works.
  `load-image` waits for the file (the interpreter yields meanwhile) and
  throws if it cannot be loaded. As on Linux, a name with directories
  that is not found is tried again without them:
  `s" examples/games/gfx_tiles.png"` finds `gfx_tiles.png` next to the
  page. `image-tint` multiplies the colors, as in SDL, using a copy of
  the image kept for each color.
* **Sound** starts after the first key press or click, because browsers
  refuse to play sound before. Beeps before that are dropped, and a
  queue more than two seconds long is not extended. A `drum-hit` plays
  at once over the other sounds, with at most 24 sounds alive.
* **Tunes** (`gfx-abc`, the reader of ABC notation, see
  [07_GFX.md](07_GFX.md)) have the same words as on Linux:
  `abc abc-play abc-loop tune-play tune-loop tune-stop tune-playing? tune-bpm tune-program tune-ms tune-notes`,
  but there is no MIDI synthesizer or soundfont in a browser. Each note
  is played by an oscillator (the triangle wave, or the one chosen with
  `wave`), so the instrument of `%%MIDI program` is ignored, and
  `tune-midi` and `tune-save` do not exist. `soundfont?` always answers
  false and `soundfont` does nothing, so a program that names a
  soundfont runs unchanged; `gfx-sound` only exists to be typed and
  gives `music-volume`. A looping tune waits for the sound to be allowed
  and starts at its next repeat if it was not yet. Loudness is
  `music-volume` (0 to 128, as on Linux).
* **`scan?`** takes the place of a key (`KeyboardEvent.code`), so a row
  of piano keys does not move on an AZERTY keyboard. Only letters,
  digits, comma, period, slash, semicolon, quote, brackets, minus,
  equal, space, enter, escape, tab, backspace and the arrows have a
  scancode here.
* **`line`** uses Bresenham's algorithm and may differ by a pixel from
  the SDL one.
* **`bye`** stops the web interpreter. A game file that ends with `bye`,
  like the breakout, leaves the page inert after `run` returns (the
  browser console shows an `objects[op] is not a function` error, which
  a plain `bye` in the terminal page gives as well). Reload the page to
  start again.

## Tests

Checked with Chrome 150 without a screen, driven through the DevTools
protocol: the page loads without console errors, the breakout is drawn,
moving the pointer and holding a key move the paddle, a very short tap
on space launches the ball, a bot following the ball with the mouse
breaks bricks and schedules sound, Esc closes the screen. The drum
machine page was checked the same way: a click on the grid switches a
step, the buttons start and stop the sequencer (sounds are scheduled,
several at once), change the tempo, clear the grid and quit, and a pad
click plays its drum. The roguelike page too: the tile sheet loads
(64x8), keys and clicks play a turn without reaching the terminal,
remembered tiles are darker, monsters chase and hurt, Esc closes the
screen. Its music was checked too: the tune is read (37 notes, 21.8 s at
88 bpm), all its notes are scheduled and repeat, `m` stops and restarts
it, and Esc stops it. Firefox and Safari are not tested.

## Games without a page of their own

`terminal.html?run=<file>.fs` runs any game file served next to the page
(several files, loaded in this order: `?run=2048.fs,gfx_2048.fs`).
Tested in headless Chromium on 2026-10-30 (the screen opens and is
drawn): `gfx_2048` (with `2048.fs`), `gfx_snake`, `gfx_pacman`,
`gfx_digger`, `gfx_corridor`, `gfx_loderunner`, `gfx_dungeon` (with
`dungeon_levels.fs`), `gfx_tetris`, `gfx_minesweeper`, `gfx_mastermind`,
`gfx_invaders`, `gfx_magnoquill`, `gfx_demo`, `gfx_3d` (with `3d.fs`),
`gfx_turtle` (commands typed in a prompt under the drawing). They are
copied to `out/web` by `ports/web/BUILD` and linked from the home page.
Do not run on the web: `gfx_mouse_test` (needs `gfx-font`),
`gfx_pianoroll` (a soundfont; not tried). A file that does `include`
needs the guard `[undefined] word [if] include file.fs [then]` and its
included file listed first in `run=`: `gfx_digger` needs
`?run=gfx_spr.fs,gfx_digger_sprites.fs,gfx_digger.fs`, `gfx_loderunner`
`?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`. A library loaded
that way must begin with `gfx`, or its `color` and `box` are the console
graphics ones.

# gfx word reference

Every word of the `gfx` vocabulary, for the POSIX build
(`out/posix/lugforth`). For a tour with examples read [07_GFX.md](07_GFX.md)
first. This page is the complete list. `gfx` was first named `sdl2`,
and each loader has an old name that still works (`sdl2`, `sdl2-image`,
`sdl2-ttf`, `sdl2-mixer`, `sdl2-abc`; `sdl2 definitions` and
`also sdl2` too): see [Names](07_GFX.md#names) for what each one does on
each platform.

The words come from five loaders, each loading its source the first time
it is typed. They all add to the same `gfx` vocabulary:

| Loader | Library | Section |
|--------|---------|---------|
| `gfx` | `libSDL2-2.0.so.0` | [Core](#core-gfx) |
| `gfx-image` | `libSDL2_image-2.0.so.0` | [Images](#images-gfx-image) |
| `gfx-font` | `libSDL2_ttf-2.0.so.0` | [Text](#text-gfx-font) |
| `gfx-sound` | `libSDL2_mixer-2.0.so.0` | [Sound](#sound-gfx-sound) |
| `gfx-abc` | (loads `gfx-sound`) | [Tunes](#tunes-gfx-abc) |

Stack notation: `x y` are pixel coordinates, `w h` sizes, `a n` a Forth
string (address, length), `z` a zero terminated C string, `f` a flag,
`$rrggbb` a color. `img snd mus font` are handles returned by the
`load-` words. Values are read by name and changed with `to`:
`3 to zoom`.

Raw C bindings keep the C name and argument order. Each one pushes
exactly one result. When the table says `void` the C function returns
nothing but a value is still pushed: `drop` it. Int results that can be
negative (`-1` for an error) should go through `sign-extend` from the
`posix` vocabulary.

Word lists: [alphabetical index](#alphabetical-index).

## Core (gfx)


### Screen

| Word | Stack | What it does |
|------|-------|--------------|
| `screen` | `( w h -- )` | Open a window of w*`zoom` by h*`zoom` pixels whose drawing area is w by h logical pixels (scaled, aspect kept). Closes a previous screen first. Uses an accelerated renderer with vsync, or the software one if that fails. Throws with the SDL message on failure. |
| `close-screen` | `( -- )` | Destroy the renderer and window, run `close-hook`, close the audio device and call `sdl-shutdown` (the C function `SDL_Quit`). |
| `screen-open?` | `( -- f )` | True while a screen is open. |
| `zoom` | `( -- n )` | Value, default 1. Window scale factor used by the next `screen`: `3 to zoom`. |
| `width` | `( -- n )` | Value. Logical width given to the last `screen`. |
| `height` | `( -- n )` | Value. Logical height given to the last `screen`. |
| `title` | `( a n -- )` | Set the window title. |
| `fullscreen` | `( f -- )` | Switch desktop fullscreen on (true) or off (false). |
| `cursor` | `( f -- )` | Show (true) or hide (false) the mouse cursor. |
| `window-handle` | `( -- a )` | Value. The `SDL_Window*`, 0 when no screen is open. |
| `renderer` | `( -- a )` | Value. The `SDL_Renderer*`, 0 when no screen is open. Pass it to raw calls. |
| `sdl-error` | `( -- a n )` | Text of the last SDL error. |

### Colors

| Word | Stack | What it does |
|------|-------|--------------|
| `color` | `( $rrggbb -- )` | Set the drawing color, opaque. `red color`, `$102030 color`. |
| `rgb` | `( r g b -- )` | Set the drawing color from components 0 to 255, opaque. |
| `rgba` | `( r g b a -- )` | Set the drawing color and alpha. Alpha below 255 blends with what is already drawn. |
| `alpha` | `( a -- )` | Change only the alpha of the current color. |
| `black` `white` `red` `green` `blue` `yellow` `cyan` `magenta` `orange` `purple` `pink` `brown` `gray` | `( -- $rrggbb )` | Named colors, constants: `$000000 $ffffff $ff0000 $00c000 $0000ff $ffff00 $00ffff $ff00ff $ff8000 $800080 $ff80c0 $804000 $808080`. Use as `red color`. |
| `pen-r` `pen-g` `pen-b` `pen-a` | `( -- n )` | Values. Components of the current color. Read them, set the color with `rgba`. |
| `ink` | `( n -- )` | Set the drawing color by number, as on an 8 bit micro: 0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6 cyan, 7 white, 8 to 15 gray, orange, pink, brown, purple, light green, light blue, light gray. `1 ink` is `red color`. Opaque. |
| `pen` | `( -- n )` | Value. Current color packed as `r + g<<8 + b<<16 + a<<24`, the layout of an `SDL_Color` passed by value (used by `text`). |

### Drawing

| Word | Stack | What it does |
|------|-------|--------------|
| `cls` | `( -- )` | Fill the whole screen with the current color. |
| `dot` | `( x y -- )` | Draw one pixel. `plot` does the same and is where the next `lineto` starts. |
| `line` | `( x1 y1 x2 y2 -- )` | Draw a line, both ends included. |
| `lineto` | `( x y -- )` | A line from the end of the last `line`, `lineto` or `plot` to x y: `10 10 plot 50 10 lineto 50 50 lineto`. The point is in `line-x` and `line-y`. |
| `box` | `( x y w h -- )` | Filled rectangle. |
| `frame` | `( x y w h -- )` | Rectangle outline. |
| `hline` | `( x y w -- )` | Horizontal line of width w starting at x y. |
| `disc` | `( cx cy r -- )` | Filled circle of radius r. |
| `circle` | `( cx cy r -- )` | Circle outline of radius r. |
| `flip` | `( -- )` | Show what was drawn since the last `flip`. Waits for vsync when available, and updates `dt`. Also tops up the sound of `drum-hit`. |
| `pixel@` | `( x y -- $rrggbb )` | Read back one pixel of the screen. Useful for color based collisions. |
| `paint` | `( x y -- )` | Flood fill: the area of the color found at x y, up to any other color, takes the pen color (`common/flood.fs`; on the web in JavaScript). Under SDL2 it reads the screen as `pixel@` does, so not under `zoom` or in a resized window. |

### Timing

| Word | Stack | What it does |
|------|-------|--------------|
| `ticks` | `( -- ms )` | Milliseconds since SDL started. |
| `delay` | `( ms -- )` | Sleep for ms milliseconds, topping up the sound of `drum-hit` meanwhile. |
| `dt` | `( -- ms )` | Value. Milliseconds between the last two `flip`. |

### Input

| Word | Stack | What it does |
|------|-------|--------------|
| `events` | `( -- )` | Handle every pending event: keys, mouse, window close. Call once per frame, before reading input. |
| `wait` | `( -- )` | Block until one event arrives and handle it. |
| `quit?` | `( -- f )` | True once the window was closed or `quit!` was called. |
| `quit!` | `( -- )` | Set the quit flag, as if the window was closed. |
| `pressed?` | `( key -- f )` | True while the key or mouse button is held, as of the last `events`. Key is a character (`[char] a`, case ignored), a `key-` constant, or a `-BUTTON` constant. A press released within the same frame is not seen. |
| `scan?` | `( scancode -- f )` | True while the key at that place of the keyboard is held (SDL scancode: 4 to 29 are A to Z of a QWERTY, 30 to 39 are 1 to 9 and 0, 54 55 56 are comma, period, slash), whatever the layout. |
| `last-key` | `( -- n )` | Value. Code of the last key pressed. |
| `typed` | `( -- c )` | The next character typed, or 0 when there is none. Printable characters come from the text input events (so shift, accents and AltGr are right), plus 13 for Enter, 8 for Backspace and 1 for the up arrow. Read it in a loop after `events` for a prompt inside the window (examples/graphics/gfx_turtle.fs). The oldest characters are dropped if the program does not read them. |
| `unpress` | `( key -- )` | Forget a key that is down, so that `pressed?` says no until it is pressed again (to take an Esc once). |
| `mouse-x` `mouse-y` | `( -- n )` | Values. Last mouse position seen in events, in logical pixels (the `screen` size), whatever the `zoom`. |
| `wheel` | `( -- n )` | Value. Mouse wheel movement handled by the last `events` (up is positive). |
| `key-left` `key-right` `key-up` `key-down` | `( -- n )` | Constants. Arrow keys, for `pressed?`. |
| `key-space` `key-enter` `key-esc` `key-tab` `key-backspace` | `( -- n )` | Constants. `32 13 27 9 8`, for `pressed?`. |
| `LEFT-BUTTON` `MIDDLE-BUTTON` `RIGHT-BUTTON` | `( -- n )` | Constants `255 254 253`, for `pressed?`. Same values as the generic graphics interface. |

### Beeps and hits

| Word | Stack | What it does |
|------|-------|--------------|
| `beep` | `( freq ms -- )` | Queue a tone of freq Hz lasting ms milliseconds. Tones play one after the other, so a series of `beep` is a melody. Silent if no audio device could be opened. |
| `drum-hit` | `( freq ms -- )` | Play a percussive sound now, over whatever else is playing: it fades out linearly and its pitch can fall (`pitch-drop`). Up to 8 at a time, a ninth cuts the oldest. Uses `wave` and `beep-volume`. The mix is queued about 50 ms ahead by `drum-hit`, `flip` and `delay`, so call `flip` or `delay` regularly. A `beep` waits for the queue while a hit does not, so do not expect them to line up. |
| `pitch-drop` | `( n -- )` | Setting (`pitch-drop@` reads it), default 0. Percent by which the pitch of the next hits falls while they play, 0 to 100. Noise has no pitch. |
| `hit-pan` | `( n -- )` | Setting (`hit-pan@` reads it), default 0. After `audio-stereo`, where the next hits are: -100 left, 0 middle, 100 right. |
| `audio-stereo` | `( -- )` | Two channels from now on, until `close-screen` or `audio-mono`. What was queued is lost. |
| `audio-mono` | `( -- )` | Back to one channel, as at the start. |
| `audio-queue2` | `( a n -- )` | Play n pairs of 16-bit samples (left, right, 44100 Hz) after those queued before. Turns the stereo on. |
| `silence` | `( -- )` | Drop all queued beeps and stop all hits. |
| `latency` | `( -- n )` | Value, default 2205. Samples kept queued by `flip`, `delay` and `drum-hit` (50 ms); lower it for a more reactive instrument. |
| `render-hook` `active-hook` | `( -- xt )` | Values, 0 by default. Extra sources for the mix of `pump`: `render-hook` is run as `( n -- )` and adds n samples to the cell array `mix`, `active-hook` as `( -- f )` tells that it has sound to give. `sdl2-fm` uses them. |
| `beeping?` | `( -- f )` | True while queued beeps or hits remain. |
| `wave` | `( n -- )` | Setting. Shape of the next beeps: 0 square, 1 triangle, 2 saw, 3 noise, 4 sine (`wave@` reads it; `to wave` works too). |
| `beep-volume` | `( n -- )` | Setting (`beep-volume@` reads it), default 3000. Beep amplitude, 0 to 32767. |
| `square` `triangle` `saw` `noise` `sine` | `( -- )` | Choose the wave of the next beeps by name: `0 wave`, `1 wave`, `2 wave`, `3 wave`, `4 wave`. |
| `play` | `( a n -- )` | Play a melody written as text (MML, as on the MSX), queued like `beep`: `s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play`. Notes `c d e f g a b`, `#` or `+` sharp, `-` flat, then a length (4 quarter, 8 eighth, a dot lengthens by half); `r` or `p` a rest; `o4` octave, `<` one octave down, `>` one up; `l8` default length; `t120` tempo in quarters a minute; `w1` the wave; `v8` the volume 0 to 15; `n49` a note by number (`n0` a rest, 49 is the middle C); `c4&c8` ties two notes of the same pitch. Spaces are free; the settings stay from one `play` to the next. A comma starts another voice, played together with the others (4 voices, 512 notes each, each begins with the octave, length, tempo, wave and volume the `play` started with). Only in the short words (`gfx`), not in the mixer: with `gfx-sound`, `play` is the word that plays a sound. |
| `adsr` | `( a d s r -- )` | Envelope of the beeps and of `play`: attack and decay in ms, sustain in percent of the peak, release in ms (the end of the note, not added to it). Hits and ABC tunes are not affected. Off by default. |
| `adsr@` | `( -- a d s r )` | The four values of `adsr`. |
| `adsr-off` | `( -- )` | Back to the plain note, without envelope. |
| `setting` | `( n "name" -- )` | Defines a setting, as `wave`, `beep-volume` and `pitch-drop` are: `3000 beep-volume` stores, `to beep-volume` too, and `beep-volume@` reads it. |
| `audio-open` | `( -- )` | Open the beep audio device now instead of at the first `beep`. |
| `audio-open?` | `( -- f )` | True when the beep audio device is open. |
| `sample-rate` | `( -- n )` | Constant 44100. Beep sample rate. |
| `sdl` | `( z n "name" -- )` | Handle of libSDL2 made by `shared-library`. `z" SDL_Init" 1 sdl SDL_Init` defines a word calling that C function with n arguments. |

### Constants (core)

| Constant | Value |
|----------|-------|
| `SDL_INIT_AUDIO` | `$00000010` |
| `SDL_INIT_VIDEO` | `$00000020` |
| `SDL_INIT_EVENTS` | `$00004000` |
| `SDL_WINDOW_SHOWN` | `$00000004` |
| `SDL_WINDOW_RESIZABLE` | `$00000020` |
| `SDL_WINDOW_FULLSCREEN_DESKTOP` | `$00001001` |
| `SDL_WINDOWPOS_CENTERED` | `$2FFF0000` |
| `SDL_RENDERER_SOFTWARE` | `$00000001` |
| `SDL_RENDERER_ACCELERATED` | `$00000002` |
| `SDL_RENDERER_PRESENTVSYNC` | `$00000004` |
| `SDL_BLENDMODE_NONE` | `0` |
| `SDL_BLENDMODE_BLEND` | `1` |
| `SDL_BLENDMODE_ADD` | `2` |
| `SDL_PIXELFORMAT_ARGB8888` | `$16362004` |
| `SDL_QUIT` | `$0100` |
| `SDL_KEYDOWN` | `$0300` |
| `SDL_KEYUP` | `$0301` |
| `SDL_MOUSEMOTION` | `$0400` |
| `SDL_MOUSEBUTTONDOWN` | `$0401` |
| `SDL_MOUSEBUTTONUP` | `$0402` |
| `SDL_MOUSEWHEEL` | `$0403` |
| `AUDIO_S16SYS` | `$8010` |
| `#voices` | `8` |

### Raw C bindings (core)

`sdl-shutdown` is the C function `SDL_Quit`: lugforth ignores case, so
it could not share its name with the `SDL_QUIT` event constant.

| Word | Stack | Args |
|------|-------|------|
| `SDL_Init` | `( n -- n )` | 1 |
| `SDL_InitSubSystem` | `( n -- n )` | 1 |
| `sdl-shutdown` | `( -- void )` | 0 |
| `SDL_GetError` | `( -- z )` | 0 |
| `SDL_SetHint` | `( z z -- n )` | 2 |
| `SDL_GetTicks` | `( -- n )` | 0 |
| `SDL_Delay` | `( n -- void )` | 1 |
| `SDL_CreateWindow` | `( z x y w h flags -- a )` | 6 |
| `SDL_DestroyWindow` | `( a -- void )` | 1 |
| `SDL_SetWindowTitle` | `( a z -- void )` | 2 |
| `SDL_SetWindowFullscreen` | `( a n -- n )` | 2 |
| `SDL_ShowCursor` | `( n -- n )` | 1 |
| `SDL_CreateRenderer` | `( a n n -- a )` | 3 |
| `SDL_DestroyRenderer` | `( a -- void )` | 1 |
| `SDL_RenderSetLogicalSize` | `( a n n -- n )` | 3 |
| `SDL_SetRenderDrawColor` | `( a r g b a -- n )` | 5 |
| `SDL_SetRenderDrawBlendMode` | `( a n -- n )` | 2 |
| `SDL_RenderClear` | `( a -- n )` | 1 |
| `SDL_RenderPresent` | `( a -- void )` | 1 |
| `SDL_RenderDrawPoint` | `( a x y -- n )` | 3 |
| `SDL_RenderDrawLine` | `( a x y x y -- n )` | 5 |
| `SDL_RenderDrawRect` | `( a a -- n )` | 2 |
| `SDL_RenderFillRect` | `( a a -- n )` | 2 |
| `SDL_RenderCopy` | `( a a a a -- n )` | 4 |
| `SDL_RWFromFile` | `( z z -- a )` | 2 |
| `SDL_RenderReadPixels` | `( a a n a n -- n )` | 5 |
| `SDL_CreateTexture` | `( a n n n n -- a )` | 5 |
| `SDL_CreateTextureFromSurface` | `( a a -- a )` | 2 |
| `SDL_UpdateTexture` | `( a a a n -- n )` | 4 |
| `SDL_QueryTexture` | `( a a a a a -- n )` | 5 |
| `SDL_SetTextureColorMod` | `( a r g b -- n )` | 4 |
| `SDL_SetTextureAlphaMod` | `( a n -- n )` | 2 |
| `SDL_SetTextureBlendMode` | `( a n -- n )` | 2 |
| `SDL_DestroyTexture` | `( a -- void )` | 1 |
| `SDL_FreeSurface` | `( a -- void )` | 1 |
| `SDL_PollEvent` | `( a -- n )` | 1 |
| `SDL_WaitEvent` | `( a -- n )` | 1 |
| `SDL_PushEvent` | `( a -- n )` | 1 |
| `SDL_GetMouseState` | `( a a -- n )` | 2 |
| `SDL_GetKeyboardState` | `( a -- a )` | 1 |
| `SDL_OpenAudioDevice` | `( z n a a n -- n )` | 5 |
| `SDL_CloseAudioDevice` | `( n -- void )` | 1 |
| `SDL_PauseAudioDevice` | `( n n -- void )` | 2 |
| `SDL_QueueAudio` | `( n a n -- n )` | 3 |
| `SDL_GetQueuedAudioSize` | `( n -- n )` | 1 |
| `SDL_ClearQueuedAudio` | `( n -- void )` | 1 |

### Internal words (core)

Used by the words above. Listed because they are in the vocabulary and
can hide or be hidden by your own names.

| Word | Stack | What it does |
|------|-------|--------------|
| `8bit` | `( n -- n )` | Keep the low 8 bits. |
| `?sdl` | `( n -- )` | Throw with the SDL error text when an int result is negative. |
| `ev` | `( -- a )` | Buffer holding the current `SDL_Event`, 64 bytes. |
| `ev-type` | `( -- n )` | Type of the event in `ev`. |
| `rect` | `( -- a )` | Shared `SDL_Rect` buffer (four int32: x y w h). |
| `rect-at!` | `( x y w h a -- )` | Fill an `SDL_Rect` at address a. |
| `rect!` | `( x y w h -- )` | Fill `rect`. |
| `px` | `( -- a )` | 4 byte buffer used by `pixel@`. |
| `span-x` | `( -- n )` | Value. Running half width used by `disc` and `circle`. |
| `span-step` | `( i r -- )` | Shrink `span-x` until it fits the circle of radius r at row i. |
| `dots4` | `( cx cy a b -- )` | Plot the four mirrored points cx+-a, cy+-b. |
| `key-index` | `( sym scancode -- n )` | Turn an SDL key into the 0 to 255 code used by `pressed?`: ASCII as is, special keys as 128 plus scancode. |
| `key-event` | `( f -- )` | Store a key press (1) or release (0) from `ev`. |
| `button-event` | `( f -- )` | Store a mouse button press or release from `ev`. |
| `handle-event` | `( -- )` | Dispatch the event in `ev` on its type. |
| `keys` | `( -- a )` | 256 byte table of held keys and buttons. |
| `fold-case` | `( k -- k )` | Lowercase an upper case letter code. |
| `quitting` | `( -- n )` | Value. Quit flag behind `quit?`. |
| `close-hook` | `( -- xt )` | Value. Optional xt run by `close-screen`; the mixer uses it. |
| `last-flip` | `( -- ms )` | Value. Time of the last `flip`. |
| `make-renderer` | `( -- a )` | Create the renderer, accelerated with vsync or else software. |
| `audio-dev` | `( -- n )` | Value. Beep audio device id, 0 when closed. |
| `audio-spec` | `( -- a )` | `SDL_AudioSpec` buffer, 32 bytes. |
| `seed` | `( -- n )` | Value. Noise generator state. |
| `noise-sample` | `( -- n )` | Next noise sample. |
| `wave-sample` | `( phase -- n )` | Sample of the current `wave` at phase 0 to 65535. |
| `fill-beep` | `( freq n buf -- )` | Write n samples of a tone into buf, with a short fade out. |
| `base-name` | `( a n -- a' n' )` | A file name without its directories. |
| `audio-hook` | `( -- xt )` | Value. Optional xt run by `flip` and `delay`; it is set to `pump`. |
| `run-audio-hook` | `( -- )` | Run `audio-hook` if set. |
| `#voices` | `( -- 8 )` | Constant. Number of hits that can play at once. |
| `voice-size` | `( -- n )` | Constant. Bytes of one voice: 7 cells (phase, frequency, samples left, samples in all, wave, pitch drop, volume). |
| `voices` | `( -- a )` | Table of the voices. |
| `voice` | `( i -- a )` | Address of voice i. |
| `clear-voices` | `( -- )` | Stop all hits without touching the audio queue. |
| `left@` | `( i -- n )` | Samples left to play in voice i, 0 when idle. |
| `voices-active` | `( -- n )` | Number of hits playing. |
| `voice-free` | `( -- i )` | An idle voice, or else the one closest to its end. |
| `start-voice` | `( freq ms -- )` | Start a hit in a voice without mixing it yet (`drum-hit` is this plus `pump`). |
| `pitch-at` | `( freq drop elapsed total -- hz )` | Frequency part way through a hit whose pitch falls by drop percent. |
| `mix` | `( -- a )` | 4096 cells where the voices are added up. |
| `mixed` | `( -- a )` | 4096 samples of 16 bits, the mix ready to queue. |
| `latency` | `( -- n )` | Constant 2205. Samples kept queued ahead, 50 ms. |
| `mix-voice` | `( v n -- )` | Add up to n samples of voice v into `mix`. |
| `render` | `( n buf -- )` | Mix the voices into n 16 bit samples of buf, clipped. |
| `pump` | `( -- )` | Top the audio queue up to `latency` samples with the mix of the voices, unless none is playing. |

## Images (gfx-image)

Type `gfx-image` once, then load images after `screen`.

| Word | Stack | What it does |
|------|-------|--------------|
| `load-image` | `( a n -- img )` | Load a PNG, JPG, BMP... file into a texture. A name with directories that is not found is tried again without them, so a program finds its files beside it. Throws with the SDL message on failure. Open the screen first. |
| `free-image` | `( img -- )` | Destroy the texture. |
| `image-size` | `( img -- w h )` | Size of the image in pixels. |
| `draw` | `( img x y -- )` | Draw the image at its natural size, top left at x y. |
| `draw-size` | `( img x y w h -- )` | Draw the image stretched to w by h. |
| `draw-part` | `( img sx sy sw sh x y w h -- )` | Draw the part sx sy sw sh of the image into x y w h. For sprite sheets and tiles. |
| `image-alpha` | `( img a -- )` | Set the image opacity, 0 to 255. |
| `image-tint` | `( img $rrggbb -- )` | Multiply the image colors by a color. |
| `sdlimg` | `( z n "name" -- )` | Handle of libSDL2_image made by `shared-library`. |

### Raw C bindings (image)

| Word | Stack | Args |
|------|-------|------|
| `IMG_LoadTexture` | `( a z -- a )` | 2 |

### Internal words (image)

| Word | Stack | What it does |
|------|-------|--------------|
| `try-image` | `( a n -- img, or 0 )` | Load a texture from a file name, 0 when it fails. |
| `srect` | `( -- a )` | Source `SDL_Rect` buffer used by `draw-part`. |
| `isize` | `( -- a )` | 8 byte buffer used by `image-size`. |

## Text (gfx-font)

Type `gfx-font` once. Text is drawn in the current color.

| Word | Stack | What it does |
|------|-------|--------------|
| `load-font` | `( a n pt -- font )` | Open a TrueType file at pt points, initializing SDL_ttf the first time. Throws on failure. |
| `font` | `( font -- )` | Choose the font used by `text` and `text-size`. |
| `free-font` | `( font -- )` | Close the font. |
| `text` | `( x y a n -- )` | Draw the string with the current font and color, top left at x y. Builds a texture at each call: fine for scores and menus. |
| `text-size` | `( a n -- w h )` | Size the string would take with the current font. |
| `sdlttf` | `( z n "name" -- )` | Handle of libSDL2_ttf made by `shared-library`. |

### Raw C bindings (text)

The `SDL_Color` argument of `TTF_RenderUTF8_Blended` is passed packed,
as `pen`.

| Word | Stack | Args |
|------|-------|------|
| `TTF_Init` | `( -- n )` | 0 |
| `TTF_Quit` | `( -- void )` | 0 |
| `TTF_OpenFont` | `( z n -- a )` | 2 |
| `TTF_CloseFont` | `( a -- void )` | 1 |
| `TTF_SizeUTF8` | `( a z a a -- n )` | 4 |
| `TTF_RenderUTF8_Blended` | `( a z n -- a )` | 3 |

### Internal words (text)

| Word | Stack | What it does |
|------|-------|--------------|
| `current-font` | `( -- font )` | Value. Font chosen by `font`. |
| `tsize` | `( -- a )` | 8 byte buffer used for sizes. |

## Sound (gfx-sound)

Type `gfx-sound` once. Not to be confused with `beep`, which is in the
core.

| Word | Stack | What it does |
|------|-------|--------------|
| `soundfont` | `( a n -- )` | Use a soundfont file (.sf2 or .sf3) for MIDI music. The name is tried as given, then without its directories in the current directory, then in the directory of the script, so a soundfont put beside the program is found from anywhere. Throws if not found. Without it FluidSynth uses the soundfont of the system. |
| `soundfont?` | `( a n -- f )` | Same, but returns a flag instead of throwing: true when the file was found and set. |
| `load-sound` | `( a n -- snd )` | Load a WAV, OGG, MP3 or FLAC effect. Opens the mixer the first time. Throws on failure. |
| `play` | `( snd -- )` | Play the sound on a free channel. Sounds overlap and are mixed. |
| `free-sound` | `( snd -- )` | Free the sound. |
| `sound-volume` | `( n -- )` | Volume of all channels, 0 to 128. |
| `stop-sounds` | `( -- )` | Stop every playing sound. |
| `sounds-playing` | `( -- n )` | Number of channels currently playing. |
| `load-music` | `( a n -- mus )` | Load a music file. Opens the mixer the first time. Throws on failure. |
| `music` | `( mus -- )` | Play the music, looping until `stop-music`. |
| `music-once` | `( mus -- )` | Play the music one time. |
| `stop-music` | `( -- )` | Stop the music. |
| `music-volume` | `( n -- )` | Music volume, 0 to 128. |
| `music?` | `( -- f )` | True while music plays. |
| `free-music` | `( mus -- )` | Free the music. |
| `sdlmix` | `( z n "name" -- )` | Handle of libSDL2_mixer made by `shared-library`. |

### Constants (sound)

| Constant | Value |
|----------|-------|
| `MIX_RATE` | `44100` |
| `MIX_CHANNELS` | `2` |

### Raw C bindings (sound)

| Word | Stack | Args |
|------|-------|------|
| `Mix_OpenAudio` | `( n n n n -- n )` | 4 |
| `Mix_CloseAudio` | `( -- void )` | 0 |
| `Mix_LoadWAV_RW` | `( a n -- a )` | 2 |
| `Mix_FreeChunk` | `( a -- void )` | 1 |
| `Mix_PlayChannelTimed` | `( n a n n -- n )` | 4 |
| `Mix_Volume` | `( n n -- n )` | 2 |
| `Mix_HaltChannel` | `( n -- n )` | 1 |
| `Mix_Playing` | `( n -- n )` | 1 |
| `Mix_LoadMUS` | `( z -- a )` | 1 |
| `Mix_FreeMusic` | `( a -- void )` | 1 |
| `Mix_PlayMusic` | `( a n -- n )` | 2 |
| `Mix_HaltMusic` | `( -- n )` | 0 |
| `Mix_VolumeMusic` | `( n -- n )` | 1 |
| `Mix_PlayingMusic` | `( -- n )` | 0 |
| `Mix_SetSoundFonts` | `( z -- n )` | 1 |

### Internal words (sound)

| Word | Stack | What it does |
|------|-------|--------------|
| `path-buf` | `( -- a )` | 512 byte buffer holding the name found beside the script. |
| `beside-script` | `( a n -- a' n' f )` | The file name in the directory of the running script; f is true when that file exists. |
| `find-file` | `( a n -- a' n' f )` | Look for a file as given, then by its name alone in the current directory, then beside the script. |
| `mixer-init` | `( -- )` | Open the mixer at 44100 Hz, 16 bit, stereo, if not already open. |
| `mixer-open?` | `( -- f )` | True when the mixer is open. |
| `mixer-open` | `( -- n )` | Value. Mixer open flag. |
| `mixer-close` | `( -- )` | Close the mixer. Installed in `close-hook`. |

## Tunes (gfx-abc)

Type `gfx-abc` once (it loads `gfx-sound` if needed). A tune written
in ABC notation (see abcnotation.com) is read, turned into a MIDI file
in a temporary file (deleted once loaded) and played by SDL2_mixer
through FluidSynth, with the soundfont given by `soundfont` or the one
of the system. The same words exist in the web build, where simple
oscillators play the notes.

| Word | Stack | What it does |
|------|-------|--------------|
| `abc` | `( a n -- )` | Read a tune written in ABC notation (a string, several lines). Understood: the fields K: (key and mode), L:, M:, Q:, the line `%%MIDI program n`; notes `A`-`G` and `a`-`g` with `^ _ =` and `, '`, lengths like `2`, `/2`, `3/2`; rests `z x`; chords `[CEG]`; ties `-`; broken rhythm `> <`; tuplets `(3`; bar lines. Words, decorations, grace notes, repeats, voices and other fields are skipped: one voice, a melody line. Sets `tune-bpm` and `tune-program` from the tune. Use `r~ ... ~` for a multi-line string, as ABC uses the bar character. |
| `tune-play` | `( -- )` | Play the tune read by `abc` once, as MIDI through the soundfont. |
| `tune-loop` | `( -- )` | Play it again and again until `tune-stop`. |
| `tune-stop` | `( -- )` | Stop the tune. |
| `tune-playing?` | `( -- f )` | True while the tune plays. |
| `abc-play` | `( a n -- )` | `abc` then `tune-play`. |
| `abc-loop` | `( a n -- )` | `abc` then `tune-loop`. |
| `tune-notes` | `( -- n )` | Number of notes of the tune (each note of a chord counts). At most 1024 are kept. |
| `tune-ms` | `( -- ms )` | Length of the tune in milliseconds at `tune-bpm`. |
| `tune-bpm` | `( -- n )` | Value. Quarter notes per minute, set by `Q:` (default 120). Change it after `abc` to play faster or slower. |
| `tune-program` | `( -- n )` | Value. General MIDI instrument 0 to 127, set by `%%MIDI program` (default 0). Change it after `abc` to choose another. |
| `tune-midi` | `( -- a n )` | The tune as the bytes of a standard MIDI file (format 0, 480 ticks per quarter note). |
| `tune-save` | `( a n -- )` | Write the tune as a `.mid` file with that name. |

### Internal words (tunes)

The reader itself lives in the vocabulary `abc-int`, which is not
searched by default.

| Word | Stack | What it does |
|------|-------|--------------|
| `abc-int` | `( -- )` | Vocabulary holding the reader of ABC notation: about 80 words (`token`, `note`, `chord`, `read-key`, the arrays `nt nd nk` of the notes...). Kept apart so they do not hide your own names; `also abc-int words` lists them. |
| `smf` | `( -- a )` | 32 KB buffer where the MIDI file is built. |
| `smf-n` | `( -- n )` | Value. Bytes written in `smf`. |
| `smf-t` | `( -- n )` | Value. Time of the last event written, in ticks. |
| `smf-len` | `( -- n )` | Value. Where the length of the track is written. |
| `sb,` | `( byte -- )` | Append a byte to the MIDI file. |
| `sbe32,` | `( n -- )` | Append a 32 bit number, most significant byte first. |
| `(vlq)` | `( n flag -- )` | Append a variable length number, high groups first. |
| `vlq,` | `( n -- )` | Append a MIDI variable length number. |
| `emit-group` | `( first -- next )` | Write the notes that start together: all on, then all off. |
| `build-smf` | `( -- )` | Build the MIDI file of the tune in `smf`. |
| `tune-music` | `( -- mus )` | Value. The music being played, 0 for none. |
| `tune-path` | `( -- a n )` | Make a new empty file with a name of its own in `/tmp` (with `mkstemps`, so it cannot clash with another user or run) and give its name. |
| `tune-load` | `( -- )` | Write the MIDI file to a temporary file, load it as music and delete the file. |
| `c-mkstemps` | `( z n -- n )` | C `mkstemps`: makes a unique file from a template ending in XXXXXX. |
| `c-close` | `( n -- n )` | C `close`. |
| `tmpl` | `( -- a )` | 64 byte buffer for the template and name of the temporary file. |
| `tune-code` | `( -- n )` | Value. Error code kept while the temporary file is deleted. |

## Drawing at the prompt, and the boards (rpi, efi, web)

`graphic` makes the drawing words work at the prompt of the bare-metal
console (Raspberry Pi, PC UEFI), of the console window (`--gui`) and of
the web terminal, without `screen`: a drawing area is shown under (web:
above) the text, which stays usable. `0 0 100 100 line`, `red color`,
`cls`. The words below exist in the short words of those builds; they
are listed here with the others.

### Drawing area

| Word | Stack | What it does |
|------|-------|--------------|
| `graphic` | `( -- )` | Puts `gfx` in the search order and opens the drawing area (`gfx-on`), 640 by 480 logical pixels. |
| `gfx-on` | `( -- )` | Opens the drawing area under the text of the console (bare metal) and sets `width`, `height` and `gfx-mode`. |
| `graphic-size` | `( w h -- )` | Opens the drawing area with another size, up to 1920 by 1440. The console screen itself is 640 by 480 times `console-zoom`. Web: `graphic-on` does the same with 640 by 480. |
| `gfx-mode` | `( -- f )` | Value. True (-1) while the drawing words work under the console. |
| `gfx-cls` | `( -- )` | At the prompt: clears the drawing area to black, whatever the pen. `cls` calls it. |
| `graphic-zoom` | `( n -- )` | Web, and the console window of Linux, macOS, Windows, Haiku: shows the drawing area n times its size (1 to 16), what does not fit is cut; 0, the default, takes as many whole times as the window holds. The drawing itself does not change. |
| `graphic-on` | `( -- )` | Web only: `640 480 graphic-size`. |

### Keys on the boards (internal)

The serial line of the boards is read as a stream of characters, without
key releases (a USB keyboard is read by C code, see `pressed?`): a key
counts as held for `key-hold` milliseconds after its last press.

| Word | Stack | What it does |
|------|-------|--------------|
| `key-hold` | `( -- n )` | Value, default 120. How long a key counts as held after its last press, in ms. |
| `key-times` | `( -- a )` | Array of 256 cells: the time (`ticks`) of the last press of each key code. |
| `key-hit` | `( k -- )` | Records the press of key k: sets `last-key` and `key-times`. |
| `forget-keys` | `( -- )` | Marks every key as not pressed. |
| `key-within` | `( ms -- k\|-1 )` | Waits at most ms for a byte from the serial line: the byte, or -1 if none comes in time. |
| `one-key` | `( c -- )` | Records one character c received on the serial line as a key press (`key-hit`): letters become lower case, 10 is `key-enter`, 127 `key-backspace`, ESC starts `escape`. |
| `escape` | `( -- c\|-1 )` | After an ESC: reads what follows, an arrow key or the Esc key. |
| `arrow` | `( c -- )` | Records the arrow key named by the letter that ends an escape sequence: A `key-up`, B `key-down`, C `key-right`, D `key-left`. |
| `ticks>ms` | `( ticks -- ms )` | Converts the duration of a note in ticks to milliseconds, from `tune-bpm` (ABC tunes). |
| `tune-level` | `( -- n )` | Value, default 2500. Amplitude of the notes of a tune, 0 to 32767. |
| `tune-send` | `( loop -- )` | Sends the notes of the current tune to the mixer, once (0) or looping (-1). Used by `tune-play` and `tune-loop`. |

### Sound on the PC (efi)

| Word | Stack | What it does |
|------|-------|--------------|
| `sound-off` | `( -- )` | Stops the sound (the Intel HD Audio controller is reset) and writes `sound = off` in `lugforth.ini` at the root of the stick: read at boot. For a PC whose codec makes noise. |
| `sound` `sound-on` | `( -- )` | Allows the sound again, writes `sound = on`. The controller starts at the next sound word. |
| `snd-ok` | `( -- f )` | Starts the sound if needed and tells whether a controller answered. |

## Aliases

Other names for the same word, as other Forths and BASICs call them. An
alias is a plain colon definition that calls the word, so it works the
same everywhere `gfx` does (Linux, web, rpi, efi). Add new ones here.

Where to change them: an alias is one line, `: plot ( x y -- ) dot ;`,
written right after the word it renames in each of the three sources of
the short words, which must stay equal:

| Build | Source |
|-------|--------|
| Linux (and the console window) | `ports/posix/sdl2.fs` |
| Raspberry Pi and PC (UEFI) | `ports/baremetal/sdl2.fs` |
| Web | `ports/web/sdl2.fs` (the web build also has a stub below, `: plot graphic s" plot" evaluate ;`, so that the word works at the prompt before `graphic`) |

Then add the row to the table above, and the word to the alphabetical
index at the end of this page.

Where the other sections of this page come from: this file is written by
hand, section by section, after the sources: Core, Images, Text, Sound
and Tunes (`ports/posix/sdl2.fs`, `sdl2_image.fs`, `sdl2_ttf.fs`,
`sdl2_mixer.fs`, `sdl2_abc.fs`); the words of the boards and the web
page (`ports/baremetal/sdl2.fs`, `ports/web/sdl2.fs`,
`ports/web/sdl2_abc.fs`); `sound-off` and `snd-ok`
(`ports/efi/sound_ini.fs`, `ports/efi/hda.h`). The generated list of the
other words is `docs/en/12_WORDS.md` (see `docs/en/dev/PITFALLS.md`,
"Adding words").

| Alias | Same as | Why |
|-------|---------|-----|
| `plot` | `dot` `( x y -- )` | Forth and BASIC programs say `plot` for one pixel; it also sets where `lineto` starts. |
| `sdl2` | `gfx` | The first name of the vocabulary, when the words came from SDL2 only. |
| `sdl2-image` | `gfx-image` | First name of the image loader. |
| `sdl2-ttf` | `gfx-font` | First name of the font loader. |
| `sdl2-mixer` | `gfx-sound` | First name of the sound loader. |
| `sdl2-abc` | `gfx-abc` | First name of the tune loader. |

## Alphabetical index

`abc` `abc-loop` `abc-play` `active-hook` `alpha` `arrow` `audio-mono`
`audio-open` `audio-open?` `audio-queue2` `audio-stereo` `beep`
`beep-volume` `beeping?` `black` `blue` `box` `brown` `c-close`
`c-mkstemps` `circle` `close-screen` `cls` `color` `cursor` `cyan`
`delay` `disc` `dot` `draw` `draw-part` `draw-size` `drum-hit` `dt`
`escape` `events` `flip` `font` `forget-keys` `frame` `free-font`
`free-image` `free-music` `free-sound` `fullscreen` `gfx` `gfx-abc`
`gfx-cls` `gfx-font` `gfx-image` `gfx-mode` `gfx-on` `gfx-sound`
`graphic` `graphic-on` `graphic-size` `graphic-zoom` `gray` `green`
`height` `hit-pan` `hline` `image-alpha` `image-size` `image-tint`
`IMG_LoadTexture` `ink` `key-backspace` `key-down` `key-enter` `key-esc`
`key-hit` `key-hold` `key-left` `key-right` `key-space` `key-tab`
`key-times` `key-up` `key-within` `last-key` `latency` `LEFT-BUTTON`
`line` `line-x` `line-y` `lineto` `load-font` `load-image` `load-music`
`load-sound` `magenta` `MIDDLE-BUTTON` `Mix_CloseAudio` `Mix_FreeChunk`
`Mix_FreeMusic` `Mix_HaltChannel` `Mix_HaltMusic` `Mix_LoadMUS`
`Mix_LoadWAV_RW` `Mix_OpenAudio` `Mix_PlayChannelTimed` `Mix_Playing`
`Mix_PlayingMusic` `Mix_PlayMusic` `Mix_SetSoundFonts` `Mix_Volume`
`Mix_VolumeMusic` `mouse-x` `mouse-y` `music` `music-once`
`music-volume` `music?` `noise` `one-key` `orange` `paint` `pen` `pen-a`
`pen-b` `pen-g` `pen-r` `pink` `pitch-drop` `pixel@` `play` `plot`
`pressed?` `purple` `quit!` `quit?` `red` `render-hook` `renderer` `rgb`
`rgba` `RIGHT-BUTTON` `sample-rate` `saw` `scan?` `screen`
`screen-open?` `sdl` `sdl-error` `sdl-shutdown` `SDL_ClearQueuedAudio`
`SDL_CloseAudioDevice` `SDL_CreateRenderer` `SDL_CreateTexture`
`SDL_CreateTextureFromSurface` `SDL_CreateWindow` `SDL_Delay`
`SDL_DestroyRenderer` `SDL_DestroyTexture` `SDL_DestroyWindow`
`SDL_FreeSurface` `SDL_GetError` `SDL_GetKeyboardState`
`SDL_GetMouseState` `SDL_GetQueuedAudioSize` `SDL_GetTicks` `SDL_Init`
`SDL_InitSubSystem` `SDL_OpenAudioDevice` `SDL_PauseAudioDevice`
`SDL_PollEvent` `SDL_PushEvent` `SDL_QueryTexture` `SDL_QueueAudio`
`SDL_RenderClear` `SDL_RenderCopy` `SDL_RenderDrawLine`
`SDL_RenderDrawPoint` `SDL_RenderDrawRect` `SDL_RenderFillRect`
`SDL_RenderPresent` `SDL_RenderReadPixels` `SDL_RenderSetLogicalSize`
`SDL_RWFromFile` `SDL_SetHint` `SDL_SetRenderDrawBlendMode`
`SDL_SetRenderDrawColor` `SDL_SetTextureAlphaMod`
`SDL_SetTextureBlendMode` `SDL_SetTextureColorMod`
`SDL_SetWindowFullscreen` `SDL_SetWindowTitle` `SDL_ShowCursor`
`SDL_UpdateTexture` `SDL_WaitEvent` `sdlimg` `sdlmix` `sdlttf` `setting`
`silence` `sine` `snd-ok` `sound` `sound-off` `sound-on` `sound-volume`
`soundfont` `soundfont?` `sounds-playing` `square` `stop-music`
`stop-sounds` `text` `text-size` `ticks` `ticks>ms` `title` `triangle`
`TTF_CloseFont` `TTF_Init` `TTF_OpenFont` `TTF_Quit`
`TTF_RenderUTF8_Blended` `TTF_SizeUTF8` `tune-bpm` `tune-level`
`tune-loop` `tune-midi` `tune-ms` `tune-notes` `tune-play`
`tune-playing?` `tune-program` `tune-save` `tune-send` `tune-stop`
`typed` `unpress` `wait` `wave` `wheel` `white` `width` `window-handle`
`yellow` `zoom`


# Native windows: the `ui` words

Windows with buttons, menus, lists, a drawing canvas and the file
selector of the system, for small programs. Linux (GTK3), Windows,
Haiku/RenkuOS, and the web version (see "In the browser"). Not in the
static binaries (they cannot open a library).

The work is done by a library, opened when `ui` is typed: nothing of it
is in `lugforth`. There are two, with the same words:

* `out/iup/liblugiup.so`, Linux and Haiku (`liblugiup.dll` on Windows):
  [IUP](https://github.com/gen2brain/iup-go) (the C library of the
  iup-go project, MIT license) and a small relay, `ports/iup/lugiup.c`.
* `out/haiku/liblughaiku.so`, Haiku only: written on the Interface Kit
  (`ports/haiku/lughaiku.cpp`), nothing to fetch.

On Android, `ports/android/build_iup_apk.sh` builds a separate APK
where lugforth, IUP with its Android driver and the relay are one
library: the `ui` programs run in native Android widgets, chosen from
a list (see ports/android/README.md).

In Termux, on Android too, the library is `liblugtermux.so`
(`ports/termux/lugtermux.c`), which `ports/termux/install.sh` builds; it
draws with the app Termux:GUI. What differs there is in
ports/termux/README.md: no `ui-area[` (no desktop), no keys, no bold.

## Building the library

The web version needs nothing: its words are in `lugforth.js`.

```sh
make -C ports/iup         # fetches IUP at a fixed version, once, and builds
make -C ports/iup test    # needs a display (or xvfb-run)
make -C ports/iup windows # on Linux with MinGW: out/iup/liblugiup.dll
make -C ports/haiku       # Haiku: the native library
make -C ports/haiku test
make -C ports/haiku package   # Haiku: a .hpkg with lugforth in it
```

Linux needs `g++`, `git`, `pkg-config` and the headers of GTK3 (Debian,
Ubuntu: `libgtk-3-dev`). Haiku needs nothing more than its compiler and
`git`. macOS needs only the compiler of Xcode (`xcode-select --install`)
and `git`: the windows are those of Cocoa, the driver of IUP that iup-go
builds there (`ports/iup/Makefile`; written for macOS, not built here).
`make -C ports/iup GTK=1` takes GTK3 instead (MacPorts `gtk3` or Homebrew
`gtk+3`, with `pkg-config`), which there wants an X server: XQuartz and
`DISPLAY`, else `ui` says "no display".

On Haiku `ninja posix` builds the native library itself, and `ninja
haiku-iup` the IUP one.

`ui` takes the library named by `LUGFORTH_UI` (the full name of the
file). Without it, it looks in `../haiku/` and `../iup/` beside
`lugforth`, in the folder of `lugforth`, then in the folders of the
system, the native library (Haiku, Termux) before IUP each time.

A library older than `lugforth` (the one of an older package, say)
still loads: a word whose function it lacks says so when it runs
(`ui: the library has no lug_polygon...`), and `ui-code` becomes a
plain `ui-textarea`. Build the library again to get them.

On Windows the releases carry `liblugiup.dll` beside `lugforth.exe`,
and there is nothing to build. `ui` takes `LUGFORTH_UI`, or
`liblugiup.dll` where Windows looks: the folder of `lugforth.exe`
first.

On Linux the release archive and the AppImage (from 2026.12.18.11)
carry `liblugiup.so` beside `lugforth`, built against GTK3 3.24 of
Debian 10. GTK3 itself is not inside: it is the one of the desktop,
present on nearly every Linux desktop.

## A first window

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

A window is described from top to bottom, then `ui-run` shows it and runs
the words given to the buttons, menus and other events, until `ui-quit`
or the close box. These words, the *actions*, take and leave nothing.

Inside a definition write `['] greet`; `' greet` is for the prompt and
the top level of a file.

## Widgets

A *handle* `w` stands for a widget, to read or change it later. Widgets
are stacked in a column; `ui-row[` ... `]ui-row` puts them side by side,
`ui-col[` ... `]ui-col` stacks them again inside a row.

| word | stack | what |
|---|---|---|
| `ui-window` | `( a n -- )` | a new window with this title |
| `ui-label` | `( a n -- )` | a line of text |
| `ui-button` | `( a n xt -- )` | a button that runs xt |
| `ui-picture-button` | `( a w h xt -- )` | a button showing a picture, that runs xt |
| `ui-entry` | `( -- w )` | one line to type in |
| `ui-textarea` | `( -- w )` | several lines, with scroll bars |
| `ui-code` | `( -- w )` | a text box for Forth, in colours, beside the list of the words it defines (`: name`, a click goes to one); one per window |
| `ui-check` | `( a n -- w )` | a box to tick |
| `ui-list` | `( -- w )` | a list, with a scroll bar |
| `ui-choice` | `( -- w )` | a drop down list |
| `ui-slider` | `( -- w )` | a slider from 0 to 100 |
| `ui-menu[` | `( a n -- )` | a menu of the bar, or a submenu |
| `]ui-menu` | `( -- )` | its end |
| `ui-item` | `( a n xt -- )` | a line of the menu, that runs xt |
| `ui-check-item` | `( a n xt -- w )` | a line of the menu with a tick: a click ticks or unticks it, then runs xt; `ui-value@` and `ui-value!` read and set it |
| `ui-last` | `( -- w )` | the widget just added |
| `ui-onchange` | `( xt -- )` | xt runs when the last widget changes |
| `ui-ondouble` | `( xt -- )` | xt runs on a double click on a line of the last list (`ui-value@` is that line). A library older than this word ignores it |

## More widgets

Frames, radio buttons, tabs, a number box, a progress bar, a switch, a
tree and a table. `examples/utils/ui_widgets.fs` shows all of them in one
window (the layout of the "Sample" window of iup-go).

| word | stack | what |
|---|---|---|
| `ui-frame[` | `( a n -- )` | a frame with this title round what follows, up to `]ui-frame` |
| `ui-split[` | `( -- )` | a bar to drag between the two boxes that follow (`ui-col[` ... `]ui-col`), up to `]ui-split`; `ui-last` is the split, `ui-value@` and `ui-value!` give or set the width of the first box in thousandths |
| `ui-radio[` | `( -- )` | a group of radio buttons, up to `]ui-radio`: one of its `ui-option` is on at a time |
| `ui-option` | `( a n -- w )` | a radio button of the group; `ui-value@` is true for the one that is on |
| `ui-tabs[` | `( -- )` | tabs, up to `]ui-tabs`; each page is `ui-tab[` ... `]ui-tab` |
| `ui-tab[` | `( a n -- )` | a page of the tabs with this title; the widgets declared up to `]ui-tab` are on it |
| `ui-spin` | `( -- w )` | a box with a whole number and two arrows; `ui-value@`, `ui-value!` |
| `ui-spin-range!` | `( lo hi w -- )` | the smallest and the largest number of a `ui-spin` (0 and 100 at first) |
| `ui-progress` | `( -- w )` | a progress bar from 0 to 100; `ui-value!` moves it |
| `ui-switch` | `( -- w )` | a switch, on or off like a check box (drawn as one on Windows): `ui-value@`, `ui-value!` |
| `ui-tree` | `( -- w )` | a tree |
| `ui-tree-add` | `( a n depth folder w -- )` | a line of the tree, in the order it is shown: depth 0 is the top, folder true for a line that holds others |
| `ui-table` | `( cols -- w )` | a table of cols columns, with no row yet |
| `ui-table-add` | `( w -- )` | a row more at the end |
| `ui-table-cell!` | `( a n row col w -- )` | the text of a cell; row 0 is the header; rows and columns count from 1 |
| `ui-label-colour!` | `( rgb w -- )` | the colour of the text of a label, `$RRGGBB` |
| `ui-bold!` | `( w -- )` | the text of a label or button in bold |

For the tabs, the tree and the table, `ui-value@` is the page, the line
or the row chosen, from 1 (0 for none) and `ui-value!` chooses one;
`ui-onchange` runs when the user chooses another. In a tree the lines
are numbered in the order they are shown, a folder before what is in it.

```forth
s" Options" ui-frame[
  ui-radio[
    s" Small" ui-option drop   s" Large" ui-option drop
  ]ui-radio
]ui-frame
ui-tree to tree
s" Figures" 0 -1 tree ui-tree-add   s" triangle" 1 0 tree ui-tree-add
```

## Reading and changing

| word | stack | what |
|---|---|---|
| `ui-text@` | `( w -- a n )` | the text: copy it to keep it |
| `ui-text!` | `( a n w -- )` | changes it |
| `ui-value@` | `( w -- n )` | check and check item: true or false; list and choice: the line from 1, 0 for none; slider |
| `ui-value!` | `( n w -- )` | changes it |
| `ui-add` | `( a n w -- )` | a line more in a list or choice |
| `ui-clear` | `( w -- )` | empties it |
| `ui-title!` | `( a n -- )` | the title of the window |

## Dialogs

| word | stack | what |
|---|---|---|
| `ui-message` | `( a n -- )` | shows a message |
| `ui-ask` | `( a n -- f )` | a question, true for Yes |
| `ui-file-open` | `( -- a n )` | the file selector; n is 0 when cancelled |
| `ui-file-save` | `( -- a n )` | the same, to save |
| `ui-text-open` | `( -- a n )` | the text of a file the user chooses; n is 0 when cancelled |
| `ui-text-save` | `( a n -- f )` | asks a name and writes the text under it; false when cancelled |
| `ui-screen-window` | `( f -- )` | in the browser, `screen` opens in a window of the page (see below) |
| `ui-screen-fullscreen` | `( f -- )` | in the browser, `screen` takes the whole page, and the whole screen if the browser lets it |
| `ui-screen-stop` | `( -- )` | in the browser, a click on the last button also ends the screen that runs |
| `ui-colour-ask` | `( rgb -- rgb' )` | a colour chooser, starting at rgb; -1 when cancelled |

`ui-message`, `ui-ask`, `ui-file-open`, `ui-file-save` and
`ui-colour-ask` are deferred: a desktop shows them in windows of its own
(`ui_desktop.fs` does, for its programs too). `ui-native-message` and
the other `ui-native-...` words stay those of the system or the browser.

A message of several lines is written between `r|` and `|` (or with
`s\"` and `\n`, 255 characters at most). In the browser an `https://`
address in a message or a question is a link that opens in another tab;
with IUP or on Haiku it is plain text.

The picture of `ui-picture-button` is w by h pixels from the address a,
4 bytes each: red, green, blue, opacity (0 to 255, up to 256 by 256). It
is copied: the same buffer serves for the next button.

## Running, keys, time

| word | stack | what |
|---|---|---|
| `ui-run` | `( -- )` | shows the window and obeys it |
| `ui-quit` | `( -- )` | ends `ui-run` |
| `ui-onclose` | `( xt -- )` | the close box runs xt, which calls `ui-quit` or not |
| `ui-onkey` | `( xt -- )` | xt runs on a key; the keys of the numeric keypad come as the characters of the main keys (`0`-`9`, `+ - * / . ,`, and Enter as 13) on IUP as in the browser |
| `ui-key` | `( -- c )` | its code |
| `ui-after` | `( ms xt -- )` | xt runs once, ms milliseconds later |
| `ui-step` | `( -- )` | waits for one event and runs its action |
| `ui-poll` | `( -- )` | runs the actions waiting, without waiting |
| `ui-onkeys` | `( xt -- )` | xt runs when a key goes down (`ui-mouse-kind` is `ui-key-down`) and up (`ui-key-up`) on the canvas |

`ui-after` asked again for the same word before it ran puts it off. A
word that asks for itself again needs a `defer`.

`ui-step` is for a loop of its own inside an action, a terminal waiting
for a key for instance: the other windows stay alive meanwhile.
`ui-poll` is for a loop that draws without waiting (a game): it runs
what is waiting and returns at once.

Beside the characters, `ui-key` gives the same codes on every system
(those of IUP): `ui-k-left`, `ui-k-right`, `ui-k-up`, `ui-k-down`,
`ui-k-home`, `ui-k-end`, `ui-k-pgup`, `ui-k-pgdn`, `ui-k-del`; Ctrl with
a letter is `ui-k-ctrl` or-ed with the capital letter (`ui-k-ctrl
[char] Q or`), Shift with one of these keys adds `ui-k-shift`. Enter is
13, Escape 27 (IUP gives `K_ESC`, made 27 by `lugiup.c`), Tab 9,
Backspace 8.

## Several windows

`ui-window` called while `ui-run` runs (in an action) makes another
window; `ui-run` then shows it and returns at once, and the first
`ui-run` obeys both. Each window has its own widgets, canvas, keys and
close box; an action runs with its window current, so the drawing words
and `ui-quit` go to it.

| word | stack | what |
|---|---|---|
| `ui-this` | `( -- win )` | the window being built, or whose action runs |
| `ui-close` | `( win -- )` | that window goes (the first one ends `ui-run`) |
| `ui-onclosed` | `( xt -- )` | xt `( win -- )` runs after any window closed |
| `ui-front` | `( win -- )` | above the others, no longer minimized |
| `ui-use` | `( win -- )` | drawing goes to that window, until the next event |
| `ui-maximize` | `( -- )` | the window being built takes the whole screen |
| `ui-visible!` | `( f w -- )` | shows or hides a widget; hidden, it takes no room, and the window grows or shrinks with what it shows; on the handle of `ui-code`, it shows or hides the list of the words (the box stays) |

`ui-quit` in a second window closes only that one. Up to 16 windows.

## A desktop: windows inside a window

`ui-area[` ... `]ui-area` puts an area in the window being built. The
widgets declared in between go in it at the place `ui-move` gives them
(the icons of a desktop), and every window made after it is a window
inside that area, framed by the widgets of the toolkit: a title bar that
moves it (a double click fills the area), buttons that hide it
(`ui-front` brings it back), fill the area or close it, a corner that
sizes it. It stays on the area, closes with the window of the area, and
its keys and actions are its own, as for the other windows.

| word | stack | what |
|---|---|---|
| `ui-area[` | `( -- )` | an area: the windows made after it are inside |
| `]ui-area` | `( -- )` | the end of what goes in it |
| `ui-move` | `( x y w -- )` | a widget of the area at x, y |
| `ui-icon` | `( a w h ta tn xt -- )` | a flat button, the picture above the text ta tn, that runs xt; dragged, it moves and xt runs with `ui-mouse-kind` = `ui-icon-moved`, `ui-mouse` its new place |
| `ui-area-colour!` | `( rgb -- )` | the colour of the area |
| `ui-area-size!` | `( w h -- )` | a fixed size of the area, in pixels; `0 0`: it fills its window (at first) |
| `ui-title-colour!` | `( rgb -- )` | the colour of the title bars of the windows inside; -1: the usual one |
| `ui-picture-menu[` | `( a w h -- )` | a button with a picture that opens a menu: its `ui-item` follow |
| `]ui-picture-menu` | `( -- )` | its end |

With IUP the windows inside are made of IUP widgets in the area (Linux;
Windows not tried); in the browser they are boxes of the page inside it;
on Haiku they are windows without the border of the system, floating
above the window of the area only, kept on its area and moved with it.

## The canvas

One per window. It starts white; colours are `$RRGGBB`; the origin is at
the top left.

| word | stack | what |
|---|---|---|
| `ui-canvas` | `( w h xt -- )` | a canvas of this size; xt runs on the mouse |
| `ui-mouse` | `( -- x y )` | where the mouse is, in xt |
| `ui-mouse-kind` | `( -- n )` | `ui-down`, `ui-drag` or `ui-up` (left button); `ui-hover` in the action of `ui-onhover` |
| `ui-onhover` | `( xt -- )` | xt runs when the mouse moves over the canvas with no button held: see `ui-mouse` |
| `ui-browse` | `( a n -- )` | opens a web address (`http`, `https`) in the browser; on the web, and when it cannot, shows it in a message |
| `ui-hand` | `( f -- )` | true: the pointer over the canvas is a hand, as on a link; false: the usual one |
| `ui-button-width` | `( n -- )` | the buttons made after it are n pixels wide, to line up keys of different texts; 0: the width of the text. A library older than this word ignores it |
| `ui-button-color` | `( bg fg -- )` | the buttons made after it have the background bg and the letters fg, as `$rrggbb` (`$d07818 $101010 ui-button-color`); a negative bg gives back the colours of the system. The colours do not follow dark mode. A library older than this word ignores it |
| `ui-stretch` | `( w -- )` | the widget w takes the room the window gives it; its own size is the least (the keys of a calculator). In the browser too. A library older than this word ignores it |
| `ui-zoom` | `( -- )` | the window shown next: its texts grow with it (by the ratio of its size to the first one) and it is never smaller than at first. Native libraries only (the browser does nothing) |
| `ui-width!` | `( n w -- )` | a width of n pixels for the widget w (a list); 0 gives back the width of its content. A library older than this word ignores it |
| `ui-recolor!` | `( bg fg w -- )` | the button w that exists takes the background bg and the letters fg (`$rrggbb`); a negative bg gives back the colours of the system. A library older than this word ignores it |
| `ui-font!` | `( pt w -- )` | the text of the label or button w in pt points, bold, same family (the result of a calculator). A library older than this word ignores it |
| `ui-right!` | `( w -- )` | the text of a label on the right (numbers). A library older than this word ignores it |
| `ui-button-focus` | `( f -- )` | false: the buttons and drop down lists made after it cannot take the keyboard focus (a click or Tab leaves it where it was), so a key such as Enter that the program reads with `ui-onkey` does not also press a button; true brings the usual back. A library older than this word ignores it |
| `ui-code-size!` | `( n -- )` | the size of the text of `ui-code`, in points, 6 to 48 (10 at first) |
| `ui-code-theme!` | `( n -- )` | the colours of `ui-code`: 0 default, 1 colorforth, 2 default on a light paper, 3 solarized, 4 colorforth and 5 solarized on a light paper (the schemes of `writhdeck`, with their paper) |
| `ui-code-wrap!` | `( f -- )` | long lines of `ui-code` go on under the line, or not |
| `ui-dark@` | `( -- f )` | true in dark mode. On the web it follows the button of each title bar (kept in the browser, else the system's choice), and the windows turn dark; on the other platforms it is only a state that `ui-dark!` sets, the windows keep the colours of the system |
| `ui-dark!` | `( f -- )` | dark mode on or off; runs the action of `ui-ondark` |
| `ui-ondark` | `( xt -- )` | xt runs when dark mode changes (the button, or `ui-dark!`): the program draws again with its own colours. A canvas and its pictures are never turned dark by the library |
| `ui-ink` | `( rgb -- )` | the colour |
| `ui-pen` | `( n -- )` | the thickness, 1 to 64 |
| `ui-dot` | `( x y -- )` | a dot |
| `ui-line` | `( x0 y0 x1 y1 -- )` | a line |
| `ui-rect` | `( x0 y0 x1 y1 -- )` | a rectangle, from two corners |
| `ui-fill` | `( x0 y0 x1 y1 -- )` | a filled rectangle |
| `ui-circle` | `( x y r -- )` | a circle |
| `ui-polygon` | `( a n -- )` | a filled shape with smooth edges |
| `ui-print` | `( a n x y -- )` | text in the ink, 8 by 8 pixels a character |
| `ui-print-scale` | `( n -- )` | the size of `ui-print`, 1 to 8 times |
| `ui-erase` | `( -- )` | all white |
| `ui-keep` | `( -- )` | keeps the picture, |
| `ui-restore` | `( -- )` | and brings it back: for a shape being drawn |
| `ui-pixel@` | `( x y -- rgb )` | a pixel, -1 outside |
| `ui-picture-save` | `( a n -- f )` | writes a PNG file |
| `ui-picture-load` | `( a n -- f )` | reads a picture at the top left |
| `ui-pixels` | `( -- a )` | the address of the pixels, to write in (not in the browser) |
| `ui-pixels-from` | `( a w h -- )` | an image of w by h pixels, as big as the canvas allows, its proportions kept, black around it |

`ui-polygon` takes n points at the address a, an x cell then a y cell
for each, in sixteenths of a pixel (`16 *` for whole pixels), up to 256
of them. It is filled with the ink, by the even-odd rule.

`ui-pixels` gives the pixels of the canvas, 4 bytes each (red, green,
blue, opacity) from the top left, row after row: a program that writes
them itself sees them at the next wait (`ui-step`, `ui-poll`).
`ui-pixels-from` takes pixels of the same kind, of any size: the
desktop shows the frames of `gfx` with it, so that their window can be
made bigger or smaller.

## A canvas that follows the window

| word | stack | what |
|---|---|---|
| `ui-onresize` | `( xt -- )` | the canvas follows the window; xt runs on a new size |
| `ui-canvas-size` | `( -- w h )` | its size now, in pixels |

Say `ui-onresize` right after `ui-canvas`. The window can then be
resized, by its edges or, in the browser, by the corner at the bottom
right. What was drawn stays at the top left and the rest is white: xt
usually draws everything again.

## Programs

* `examples/utils/ui_convert.fs`: temperatures, lengths and weights,
  chosen by a menu.
* `examples/utils/ui_widgets.fs`: one of each widget in a window
  (buttons, labels, ticks, a switch, radio buttons, text boxes, a number
  box, lists, a table, tabs, a slider, a progress bar, a canvas, a tree).
* `examples/graphics/ui_draw.fs`: freehand, lines, rectangles, circles;
  PNG files opened and saved.
* `examples/games/pig/ui_pig.fs`: the dice game of Pig.
* `examples/games/chess/ui_chess.fs`: chess against the computer, the
  engine of `chess.fs` (see `examples/games/chess/README.md`).
* `examples/games/draughts/ui_draughts.fs`: draughts on 10x10, French
  rules, against the computer (see its README).
* `examples/games/qaranta/ui_qaranta.fs`: QARANTA, the game of Steve
  Gardner, against the computer (see its README).
* `examples/utils/ui_edit.fs`: a text editor in the manner of SciTE:
  up to eight files in tabs, Forth in colours with the list of its
  words, Ctrl+N, O, S, W, Ctrl+PgUp and PgDn, word wrap in the View
  menu (`ui-code-wrap!`). The files to open may be
  named after it. A file that is not UTF-8 text is not opened. Every
  file gets the colours of Forth, and a change of tab puts the cursor
  back at the top.
* `examples/utils/ui_live.fs`: Forth live: paste code, "Run" shows
  what it printed and left on the stack, Load and Save a text file; a
  TIC-80 cartridge runs as one. The code is in colours, with the list
  of the words it defines (`: name`) beside it, a click goes to one;
  "Clear window" empties the code and the output after a question. In
  the browser, the box "Run windowed" (ticked at first) opens the
  screen in a window beside the editor; unticked, the screen takes the
  whole page.
* `examples/utils/ui_desktop.fs`: a desktop made of these windows, in
  the look of the toolkit. The logo at the top left is a button with its
  menu (the programs of the icons, Lugforth live, a Forth terminal, the
  files, the settings, Quit); the bar beside it has a button for each
  window it opened, a click brings that window back above the others.
  Its icons are those of the SDL desktop (`desk` lines of
  `lugforth.ini`), flat buttons with an emoji before their name (kept
  without it in the ini, that the SDL desktop also reads): a click (or a
  double click, chosen in the settings) starts one, a drag moves it (its
  place is kept). What they start opens in a window inside the desktop:
  Lugforth live and the other programs of the `ui` words, the files, the
  settings, writhdeck in a terminal window (ed is typed in the Console,
  it has no icon here, nor has the Forth terminal of the SDL desktop:
  Console is the same prompt), and the screen of a `gfx` program (SDL
  draws in a hidden window, each `flip` copies the frame, the keys and
  the mouse of that window go to `gfx`; one at a time), scaled with its
  proportions kept, so that its window can be made smaller or bigger,
  and smaller than a desktop of a fixed size. Console opens the console
  of SDL (that of `lugforth --gui`) in such a window too, with what it
  starts (a game runs in it, Esc or its close box brings back the
  prompt). The files have a Delete button, after a question (a folder
  must be empty). The settings choose the colour of the desktop, that of
  the title bars, a fixed size of the desktop (or filling the window),
  the size of the letters of the Forth terminal and one or two clicks
  for the icons, and the icons to hide (a hidden one stays in the menu
  of the logo), kept in `lugforth.ini` with the size of the last
  terminal window (`desk-bg`, `desk-title`, `desk-area`, `desk-term`,
  `desk-term-font`, `desk-click`, `desk-hide`; not kept in the browser).
  Messages, questions, the colour chooser and, outside the browser, the
  choice of a file open in windows of the desktop too, those of its
  programs as well. In the browser there are no files and no editors:
  their icons are left out, and the screen of `gfx` opens in a window of
  the page inside the desktop.

```sh
out/posix/lugforth examples/graphics/ui_draw.fs
```

On the web they are `terminal.html?run=ui_convert.fs`, `ui_draw.fs`,
`ui_pig.fs`, `ui_chess.fs`, `ui_draughts.fs`, `ui_live.fs`,
`ui_widgets.fs` and `ui_desktop.fs`.

## In the browser

`terminal.html?run=ui_draw.fs` runs a program: the window is drawn in
the page, above the terminal, with the elements of the browser. The same
words, with these differences:

* The window is moved by its title bar, past the edges of the page
  too (the point taken stays in the page, so that it can be taken
  again). With `ui-onresize` it has a grip at its bottom right corner.
* Its title bar has, as on a desktop, a button to minimize (the window
  becomes its title bar, at the bottom left) and one to maximize (the
  whole page; a double click on the title does the same). Maximized,
  the text boxes grow, and a canvas with `ui-onresize` takes the room
  left.

* There are no file paths. `ui-file-open` asks the user for a picture,
  which `ui-picture-load` then knows by its name. `ui-file-save` asks
  for a name, and `ui-picture-save` downloads the PNG file.
  `ui-text-open` reads the text file the user chooses, `ui-text-save`
  downloads the text under the name given.
* A text given to Forth (`ui-text@`, `ui-text-open`) goes through a
  buffer of 32 KB that grows in the dictionary for a longer one; only
  when the dictionary (4 MB in all) has no room is it cut, with a
  message.
* `-1 ui-screen-window`: `screen` (gfx, TIC-80) then opens in a window
  of the page, of the size asked, moved by its title bar, its close box
  as `quit!`, instead of over the whole page; `0 ui-screen-window` goes
  back. Elsewhere it does nothing: SDL opens a window already. That
  window has the buttons to minimize and maximize too (maximized, the
  picture grows to fit), and leaves the page usable: a text box of the
  `ui` window can be typed in while the program runs (the keys go to the
  program again after a click on its picture).
* `ui-screen-stop`, after a button: a click on it while a screen is
  open ends the program as its close box does, then its action runs.
  `ui_live.fs` uses it so that Run starts the program again with the
  code as it is now, in the same place.
* The dialogs are boxes of the page, with the same buttons.
* `bye` after `ui` does nothing: the programs end with `ui-run bye`, and
  the prompt is there once the window is closed.
* Cells have 32 bits: a program that needs large numbers uses double
  cells, as the converter does.
* `include name` reads a file served beside the page (`include
  media/dice.f`); the other systems have it already.

## In gforth

The same words run under gforth 1.0 or later, over the same library
`liblugiup.so`: `gforth ports/gforth/ui.fs your_program.fs` (or
`require` it from the program). The library never calls Forth, so
gforth only has to call its functions, which its C interface does (gcc
is needed when the program is loaded the first time). The library is
found in `$LUGFORTH_UI`, else in `out/iup`. The file is a copy of
`ports/posix/ui.fs` with the list of the functions in gforth's form;
`make -C ports/gforth test` runs its tests; `gforth ports/gforth/lugforth.fs
program.fs` is the general layer, which loads it at `ui` (a display or `xvfb-run`).
The sound and the timer of SDL2 are not there: `ports/gforth/audio_pipe.fs`
gives `audio-queue` and the others through a pipe to `aplay`, and
`examples/music/sid/ui_sidplayer.fs` runs on it. The layer exists in
one file too, `lugforth-gforth-VERSION.fs` among the files of a
release (or `make -C ports/gforth one`): `gforth lugforth-gforth.fs
program.fs`, with `liblugiup.so` beside it for `ui`.

## Limits

* One canvas in a window. The widgets of a window are all declared
  before its `ui-run`.
* While a `gfx` program runs from the desktop, the other windows answer
  only when it calls `flip` or `events`.
* While an action runs, the window waits: a long computation freezes it.
* With the console window (`--gui`), the console is not redrawn while
  `ui-run` runs.
* With `--gui`, type `ui` before defining words of your own: it changes
  the search order, and what was defined before is no longer found.
* Haiku with IUP: the application does not answer `hey`, and probably
  neither the "Quit" of the Deskbar nor the shutdown of the system,
  while `ui-run` runs. The close box of the window works. The native
  library answers, and a quit request does what the close box does
  (tried from a terminal, not with `--gui`).

# 3D: the `opengl` words

A few words to draw in 3D with the graphics card, the same on Linux
(OpenGL ES 3.0, through SDL2) and in the web page (WebGL 2). They are a
first, small set: shaders, buffers of floats, uniforms and triangles.
No textures yet.

```
lugforth examples/graphics/gl_demo.fs
```

The demo draws the letters `: LugForth ;`, a small house made by the
program, and a house read from an OBJ model. Drag to turn, space or a
click for the next scene, Esc to leave. On the web it
is the page `gl_demo.html`, with the same Forth file.

Needs: on Linux, libSDL2 and a driver with OpenGL ES 3.0; on Windows, a
driver with OpenGL ES 3.0 or OpenGL 3.3 (the SDL2 DLL is in the zip); in
a browser, WebGL 2. Not in the static binaries.
It will not work as it is on macOS, which has no OpenGL ES. Not tried on
Haiku or Termux.

## Window and frames

`opengl` loads the words, and `gfx` with them: `events`, `pressed?`,
`mouse-x`, `mouse-y`, `quit?`, `title`, `dt` work as in
[07_GFX.md](07_GFX.md). The drawing words of `gfx` (`box`, `line`, `text`...)
do not draw in a 3D window.

| word | stack | what it does |
|---|---|---|
| `gl-screen` | `( w h -- )` | opens the window (the canvas), depth test on |
| `gl-close` | `( -- )` | closes it |
| `gl-size` | `( -- w h )` | pixels of the drawing (follows the window) |
| `gl-clear` | `( color -- )` | clears with 4 floats at `color`, and the depth |
| `gl-flip` | `( -- )` | shows what was drawn, waits for the screen |
| `gl-version` | `( -- a n )` | the version text of the driver |

## Shaders and uniforms

| word | stack | what it does |
|---|---|---|
| `gl-program` | `( va vn fa fn -- program )` | compiles the vertex and fragment shaders, links; prints the log and throws -1 on an error |
| `gl-use` | `( program -- )` | the program of the next drawings |
| `gl-delete-program` | `( program -- )` | |
| `gl-uniform` | `( program a n -- location )` | -1 when there is no uniform of that name |
| `gl-vec3`, `gl-vec4` | `( location a -- )` | sets it from 3 or 4 floats |
| `gl-matrix` | `( location a -- )` | sets a 4x4 matrix: 16 floats, column by column |

The shaders are GLSL ES 3.00. Do not write their `#version` line nor a
default precision: `gl-program` adds them.

## Vertices and drawing

| word | stack | what it does |
|---|---|---|
| `gl-buffer` | `( a n -- buffer )` | copies `n` bytes of floats to the card, leaves it bound |
| `gl-bind` | `( buffer -- )` | the buffer that `gl-pointer` reads |
| `gl-delete-buffer` | `( buffer -- )` | |
| `gl-pointer` | `( index size stride offset -- )` | attribute `index` (`layout(location = n)`) takes `size` floats every `stride` bytes |
| `gl-triangles` | `( first count -- )` | draws `count` vertices as triangles |
| `gl-lines` | `( first count -- )` | the same, as lines |
| `gl-cull` | `( f -- )` | drops the back faces when `f` is not 0 |
| `gl-error` | `( -- n )` | 0 when all went well |
| `gl-pixel@` | `( x y -- $rrggbb )` | reads a pixel before `gl-flip` |

Call `gl-pointer` again after each `gl-bind`.

## Files and OBJ models

| word | stack | what it does |
|---|---|---|
| `gl-file` | `( a n -- a' n' )` | reads a whole file into the dictionary (on the web: fetched from beside the page) |

`examples/graphics/gl_obj.fs` reads Wavefront OBJ models with their MTL
colors. It is plain Forth: no window is needed.

```
opengl
include gl_obj.fs
s" model.mtl" gl-file obj-colors
2e obj-scale sf!
s" model.obj" gl-file obj-mesh   ( -- a bytes )
gl-buffer                        ( after gl-screen: the card has them )
```

`obj-mesh` gives three corners for each triangle, each of 9 floats
(place, normal, color; `obj-corner` is its size in bytes). The places
are multiplied by `obj-scale` then moved by `obj-dx`, `obj-dy`,
`obj-dz`. It reads `v`, `vn`, `f` (any number of corners, negative
indices too), `usemtl`, `newmtl` and `Kd`; it leaves textures aside.

Many models take their colors from one picture, a palette.
`tools/obj_bake.py` makes plain `Kd` materials of it (it needs Python
and Pillow). The demo's house and tree were made that way, from "City
Kit Suburban" by [Kenney](https://www.kenney.nl) (CC0).

## A viewer of models

```
lugforth examples/graphics/gl_viewer.fs
```

A window of buttons (the [ui words](10_UI.md)) beside a 3D window.
`Open...` looks for an OBJ file with the selector of the system; the MTL
file it names is read from the same folder, and the model is centered
and scaled to fit. `Zoom +` and `Zoom -` (or the wheel), `Spin`, `Turn
upright` (for models with z up), `Reset view`, `Quit`; drag in the 3D
window to turn.

Needs the ui library (`make -C ports/iup`) as well as OpenGL ES. Not on
the web. Textures are not shown: a model that takes its colors from a
picture comes out plain (see `tools/obj_bake.py` above). A model larger
than about an eighth of the free memory is refused.

## A triangle

```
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

## Floats

Colors, matrices and vertices are read from memory, as 32 bit floats
written by `sf!` and `sf,`. The C calls of Lugforth cannot pass a float
by value, so no GL function taking one is bound (`glClearColor`,
`glUniform1f`...). Matrices are made in Forth: see
`examples/graphics/gl_demo.fs`.

## An illusion: the carousel

`lugforth examples/graphics/spin_illusion/gl_carousel.fs` draws a carousel with no
depth cue: it turns one way or the other, as the eye decides. Left and
Right push the spin that way (through the stop, it turns the other
way), Space reverses it, Up and Down the tilt,
`p` shows the depth.

`lugforth examples/graphics/spin_illusion/gl_arrow.fs` is the same illusion with a 3D
arrow: a glowing outline and a speckle, nothing to say which end comes
to you. Same keys, except `p` (no depth to show).

`lugforth examples/graphics/spin_illusion/gl_bowl.fs` is a speckled ball
cut by a crown of five peaks, with a thin glowing edge: the inside seen
through the opening is drawn like the outside, so it may turn either
way. Same keys as the arrow.

`lugforth examples/graphics/spin_illusion/gl_crescent.fs` is a flat eye,
bent into a regular arc deeper than a half circle (edge on it is a
half moon, face on an eye), speckled, with a glowing violet edge and faint ribs, turning
round the vertical. Nothing says which side is near, so it may turn
either way. A bar at the top has - and + buttons for the arc (degrees), the width
(percent) and the speed. Left and Right change the spin by small steps (a push
against it stops it first), Space stops then starts the other way, Up
and Down tilt, a drag with the mouse turns and tilts it by hand, Esc
leaves. On the web it is the page `gl_crescent.html`. The four illusions
live in `examples/graphics/spin_illusion/`.

`lugforth examples/games/qaranta/gl_qaranta.fs` is the board game
QARANTA in 3D, against the computer: drag to turn the board, click a
piece and a square (the green discs show where it may go).

`lugforth examples/games/chess/gl_chess.fs` is chess in 3D against the
computer, the pieces turned on a lathe; the keys and the mouse are those
of QARANTA.

## A cloth on a shape

`lugforth examples/graphics/gl_cloth.fs` drops a cloth of masses and
springs on a ball, a cube, a cone, a pyramid or a hopper (key `s` or the
button `shp`; the next shape at each fall), computed with the words on
arrays of floats (or one spring at a time in Forth: key `f`), the
triangles made again at each frame (page `gl_cloth.html`). It takes a
finer mesh at each fall while it keeps up, up to 100 x 100; + and -
choose it. The arrows move the shape on the floor, a drag turns the view
all around, every way. `gfx_cloth.fs` draws the same cloth with lines,
without the graphics card.

## Tests

```
xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null
out/posix/lugforth examples/graphics/gl_obj_tests.fs </dev/null
```

# Words of Lugforth

![](../images/lugforth_logo.png)

The words of the Linux build (`out/posix/lugforth`) and of the web build (`out/web/lugforth.js`), as the interpreters themselves list them.

Generated by `tools/words_reference.py`, which asks the interpreters for their
words, so nothing here can be missing (run it again after adding words: see
docs/en/dev/PITFALLS.md). The descriptions come, in this order, from the reference
pages `attic/oldsite/*.html`, from short notes in `tools/words_notes.py`, and
from the stack comments and bindings in the Forth sources. The words of the ANS Forth standard are marked *ANS*: they do
what the standard says (see the links below), told in short by `tools/words_ans.txt`. At the prompt, `help NAME` shows the line of a word.

The columns: **Word**, **Stack** effect, **What it does**, where the word
exists: **P** Linux (POSIX) build, **W** web build, and its **Layer** on Linux:
`forth` (the Forth 2012 standard, found at a bare prompt), `lugforth`, `shell`
or `apps` (found after `layers-all`, or `also lugforth`...; see the Layers section of
the manual). The web build has the same layers; the column gives the layer on Linux.

The primitives, with their code in C and in Forth, are in [PRIMITIVES.md](PRIMITIVES.md).

## Other places to read about the words

* The [Lugforth site](https://luginf.github.io/lugforth/), and the original
  [uEforth](https://github.com/flagxor/ueforth) it comes from (the reference pages of
  `attic/oldsite/` are the source of many descriptions here).
* [ESP32forth glossary](https://esp32forth.forth2020.org/glossary), a spreadsheet
  kept by the community, and the
  [v7.5 list of words](https://esp32forth.wordpress.com/esp32forth-v-7-5-list-of-words/),
  which repeats the reference pages.
* [esp32.arduino-forth.com](https://esp32.arduino-forth.com/index/glossaire), in
  French: a glossary and a lexicon per version
  (for example [v7.0712](https://esp32.arduino-forth.com/article/lexiqueESP32forthV70712)),
  with a help page for each word. It follows ESP32forth, the same language on the
  ESP32, so it also covers hardware words that this build does not have.
* [ANS Forth standard](https://forth-standard.org/standard/words), for the
  standard words.
* The SDL2 words are in [docs/en/09_GFX-words.md](09_GFX-words.md).

## The `forth` vocabulary

656 words. 35 are described by the reference pages, 187 by the notes, 362 are standard words told in short, 66 have only a stack comment or binding, 6 have no description yet.


### Arguments

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `argc` | `( -- n )` | The number of command line arguments. | P - | lugforth |
| `argv` | `( n -- a n )` | Command line argument number n, as a string (0 is the program, 1 the script). | P - | lugforth |

### Assembler

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `asm` | `( -- )` | Vocabulary of the inline assembler for the native CPU. See `common/assembler.fs`. | P W | apps |

### Blocks

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `block` | `( n -- a )` | ANS. The address of block n in memory (1024 characters), read from the block file when it is not there yet. | P - | forth |
| `block-fid` | `( -- n )` | Value. The file handle of the file that holds the blocks, -1 if none. | P - | lugforth |
| `block-id` | `( -- n )` | Value. The number of the block now in the block buffer, -1 if none. | P - | lugforth |
| `buffer` | `( n -- a )` | ANS. As `block`, without reading the file: for a block about to be written whole. | P - | forth |
| `copy` | `( from to -- )` | Copies a block to another block. | P - | lugforth |
| `default-use` | `( -- )` | Deferred word run to open the default block file, `blocks.fb`. | P - | lugforth |
| `editor` | `( -- )` | Vocabulary of the block editor. | P - | forth |
| `empty-buffers` | `( -- )` | ANS. Forgets the blocks in memory without saving their changes. | P - | forth |
| `flush` | `( -- )` | ANS. Saves the changed blocks (`save-buffers`), then forgets them all. | P - | forth |
| `list` | `( n -- )` | ANS. Shows block n as 16 lines of 64 characters, and keeps n in `scr`. | P - | forth |
| `load` | `( n -- )` | ANS. Runs the text of block n. | P - | forth |
| `save-buffers` | `( -- )` | ANS. Writes the blocks marked by `update` to the block file. | P - | forth |
| `scr` | `( -- a )` | ANS. Variable: the block last shown by `list`. | P - | forth |
| `thru` | `( n1 n2 -- )` | ANS. Loads the blocks n1 to n2, one after the other. | P - | forth |
| `update` | `( -- )` | ANS. Marks the block last used as changed, so that `save-buffers` writes it. | P - | forth |
| `use` | `( "name" -- )` | Use "name" as the blockfile, e.g. USE /spiffs/foo | P - | lugforth |

### Boot and system

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `#!` | `( -- )` | Skips the rest of the line, so a script can start with `#! /usr/bin/env lugforth`. Immediate. | P W | lugforth |
| `aft` | `( -- )` | eForth loop word: in `n for A aft B then C next`, A runs only the first time round, B every other time, C every time. | P W | lugforth |
| `binary` | `( -- )` | Sets the number base to 2. | P W | lugforth |
| `echo` | `( -- a )` | Variable. Typed characters are echoed while it is true. | P W | lugforth |
| `extend-line` | `( -- f )` | the input goes on to the end of the next line: false at the end of the file | P W | lugforth |
| `extract` | `( n base -- n2 c )` | Pictured numeric output: splits off the last digit of n. | P W | lugforth |
| `for` | `( n -- )` | eForth counted loop: `n for ... next` runs the body n+1 times, `r@` gives the count from n down to 0. | P W | lugforth |
| `fp0` | `( -- a )` | The float stack pointer at the start. | P W | lugforth |
| `help` | `( "name" -- )` | help NAME: what the manual says of this word, or the section of this title; help topics: its chapters (lib/help.fs). Alone, the same as `info`. | P W | forth |
| `hld` | `( -- a )` | Variable. The position in the pictured numeric output buffer. | P W | lugforth |
| `info` | `( -- )` | Prints the version, the revision and the date of the build, the free dictionary, the stacks and a few hints. | P W | forth |
| `K` | `( -- n )` | The index of the third enclosing `do` loop, after `i` and `j`. | P W | lugforth |
| `n.` | `( n -- )` | Prints a number without a trailing space. | P W | lugforth |
| `next` | `( -- )` | Ends a `for` loop. | P W | lugforth |
| `octal` | `( -- )` | Sets the number base to 8. | P W | lugforth |
| `parse-more` | `( ch -- a n )` | as parse, but over as many lines of a file as it takes to find ch | P W | lugforth |
| `parse-name-more` | `( -- a n )` | the next name, over as many lines of a file as it takes: empty at the end | P W | lugforth |
| `postpone,` | `( xt -- )` | Compiles a word the way `postpone` would. | P W | lugforth |
| `prompt` | `( -- )` | Deferred word that prints the input prompt. | P W | lugforth |
| `rp0` | `( -- a )` | The return stack pointer at the start. | P W | lugforth |
| `r~` | `( "string~" -- a n )` | Raw string ending with `~`, on several lines if needed: `r~ text with \| bars ~`. Like `r"` and `r\|`, it needs no escapes. | P W | lugforth |
| `s>zt` | `( a n -- z )` | a transient s>z: here stays where it was, so a file word does not move pad | P W | lugforth |
| `script-bye` | `( -- )` | Ends a script: leaves the program when it ran from a file, and does nothing at the prompt. | P W | lugforth |
| `sp0` | `( -- a )` | The data stack pointer at the start. | P W | lugforth |
| `str` | `( n -- a u )` | Converts a signed number to a string in the current base. | P W | lugforth |
| `structures` | `( -- )` | Vocabulary for building C-style structures. | P W | lugforth |
| `tib` | `( -- a )` | The address of the terminal input buffer. | P W | lugforth |
| `used` | `( -- n )` | The number of bytes of the dictionary in use. | P W | lugforth |

### Desktop

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `graphics` | `( -- )` | Lazy loaded generic graphics interface (a window and a back buffer, on X11 or the web). See `common/graphics.fs`, `lib/x11_graphics.fs`. | P - | apps |

### Dictionary Images and Startup

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `remember` | `( -- )` | Save a snapshot to the default file (./myforth or /spiffs/myforth on ESP32). | P - | lugforth |
| `reset` | `( -- )` | Delete the default filename. | P - | lugforth |
| `restore` | `( "name" -- )` | Restore a snapshot from a file. | P - | lugforth |
| `revive` | `( -- )` | Restore the default filename. | P - | lugforth |
| `save` | `( "name" -- )` | Saves a snapshot of the current dictionary to a file. | P - | lugforth |
| `startup:` | `( "name" -- )` | Save a snapshot to the default file arranging for "name" to be run on startup. | P - | lugforth |

### Dictionary entries

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `>flags` | `( xt -- n )` | The flag byte of a definition (bit 0 is set for immediate words). | P W | lugforth |
| `>flags&` | `( xt -- a )` | The address of the flag byte of a definition. | P W | lugforth |
| `>link` | `( xt -- xt2 )` | The definition that comes before this one in its vocabulary. | P W | lugforth |
| `>link&` | `( xt -- a )` | The address of the link field of a definition. | P W | lugforth |
| `>name` | `( xt -- a n )` | The name of a definition, as a string. | P W | lugforth |
| `>params` | `( xt -- n )` | The number of parameter cells a definition keeps in its header. | P W | lugforth |
| `>size` | `( xt -- n )` | The size in bytes of a definition header: name, flags, link and its parameter cells. | P W | lugforth |

### Files

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `BIN` | `( fam -- fam' )` | ANS. The same way of opening a file, for bytes and not text: `r/o bin`. | P - | forth |
| `blocks-editor` | `( n -- )` | Full screen editor of block n of the file chosen with use, as in `1 blocks-editor`; with an empty stack, the block last listed. `blocks-editor 1` works too. Compiled on first use. | P - | apps |
| `close-dir` | `( dh -- ior )` | Closes a directory opened with `open-dir`. | P - | lugforth |
| `close-file` | `( fh -- ior )` | ANS. Closes a file; ior is 0 when all went well. | P - | forth |
| `create-file` | `( a n fam -- fh ior )` | ANS. Makes the file named a n, empty, and opens it. | P - | forth |
| `delete-file` | `( a n -- ior )` | ANS. Deletes the file named a n. | P - | forth |
| `file-exists?` | `( a n -- f )` | True if the named file can be opened. | P - | lugforth |
| `file-position` | `( fh -- ud ior )` | ANS. Where the next read or write will be, in characters from the start (a double). | P - | forth |
| `file-size` | `( fh -- ud ior )` | ANS. The size of an open file (a double). | P - | forth |
| `included?` | `( a n -- f )` | True if the file was already included. | P - | lugforth |
| `needs` | `( "name" -- )` | Includes a file unless it was already included. | P - | forth |
| `NON-BLOCK` | `( fh -- ior )` | Puts an open file or socket in non-blocking mode. | P - | lugforth |
| `open-dir` | `( a n -- dh ior )` | Opens a directory by name. | P - | lugforth |
| `open-file` | `( a n fam -- fh ior )` | ANS. Opens the file named a n; fam is `r/o`, `w/o` or `r/w`. ior is 0 when all went well. | P - | forth |
| `R/O` | `( -- fam )` | ANS. To open a file for reading only. | P - | forth |
| `R/W` | `( -- fam )` | ANS. To open a file for reading and writing. | P - | forth |
| `read-dir` | `( dh -- a n )` | The name of the next entry of an open directory, or 0 at the end. | P - | lugforth |
| `read-file` | `( a n fh -- n2 ior )` | ANS. Reads up to n characters to a; n2 is how many came, 0 at the end of the file. | P - | forth |
| `reposition-file` | `( ud fh -- ior )` | ANS. The next read or write will be at the place ud. | P - | forth |
| `require` | `( "name" -- )` |  | P - | forth |
| `streams` | `( -- )` | Vocabulary of byte streams (ring buffers). | P - | lugforth |
| `visual` | `( -- )` | Lazy loaded visual (full screen) editor. | P - | apps |
| `W/O` | `( -- fam )` | ANS. To open a file for writing only. | P - | forth |
| `write-file` | `( a n fh -- ior )` | ANS. Writes the n characters at a. | P - | forth |

### Floating-Point

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `#fs` | `( r -- )` | Pictured numeric output for a float: adds its digits (and a minus sign) to the number being built. Used by `f.`. | P W | lugforth |
| `1/F` | `( r -- r2 )` | The inverse of a float, 1/r. | P W | lugforth |
| `afliteral` | `( r -- )` | Compiles a float as a literal. Immediate. | P W | lugforth |
| `F*` | `( F: r1 r2 -- r3 )` | ANS. Multiplies two floats. | P W | forth |
| `F+` | `( F: r1 r2 -- r3 )` | ANS. Adds two floats. | P W | forth |
| `f,` | `( r -- )` |  | P W | lugforth |
| `F-` | `( F: r1 r2 -- r3 )` | ANS. Subtracts: r1 - r2. | P W | forth |
| `f.s` | `( -- )` | Print float stack. | P W | lugforth |
| `F/` | `( F: r1 r2 -- r3 )` | ANS. Divides: r1 / r2. | P W | forth |
| `F0<` | `( F: r -- ) ( -- f )` | ANS. True when r is below zero. | P W | forth |
| `F0=` | `( F: r -- ) ( -- f )` | ANS. True when r is zero. | P W | forth |
| `F<` | `( F: r1 r2 -- ) ( -- f )` | ANS. True when r1 is smaller than r2. | P W | forth |
| `F<=` | `( r1 r2 -- f )` | True if r1 is less than or equal to r2. | P W | lugforth |
| `F<>` | `( r1 r2 -- f )` | True if r1 and r2 are different. | P W | lugforth |
| `F=` | `( r1 r2 -- f )` | True if r1 and r2 are equal. | P W | lugforth |
| `F>` | `( r1 r2 -- f )` | True if r1 is greater than r2. | P W | lugforth |
| `F>=` | `( r1 r2 -- f )` | True if r1 is greater than or equal to r2. | P W | lugforth |
| `F>S` | `( F: r -- ) ( -- n )` | ANS. The float as an integer; what is after the point is dropped. | P W | forth |
| `fconstant` | `( F: r "name" -- )` | ANS. Makes a constant that holds a float: `3.14e fconstant about-pi`. | P W | forth |
| `FDROP` | `( F: r -- )` | ANS. Drops the top float. | P W | forth |
| `FDUP` | `( F: r -- r r )` | ANS. Copies the top float. | P W | forth |
| `fliteral` | `( F: r -- )` | ANS. Inside a definition: compiles the float on the stack as a number. | P W | forth |
| `FNIP` | `( ra rb -- rb )` | Drops the float below the top of the float stack. | P W | lugforth |
| `FOVER` | `( F: r1 r2 -- r1 r2 r1 )` | ANS. Copies the second float to the top. | P W | forth |
| `FP!` | `( a -- )` | Sets the float stack pointer. | P W | lugforth |
| `FP@` | `( -- a )` | The float stack pointer. | P W | lugforth |
| `FSQRT` | `( F: r1 -- r2 )` | ANS. The square root. | P W | forth |
| `FSWAP` | `( F: r1 r2 -- r2 r1 )` | ANS. Swaps the two top floats. | P W | forth |
| `fvariable` | `( "name" -- )` | ANS. Makes a variable that holds a float, read with `f@` and written with `f!`. | P W | forth |
| `PI` | `( -- r )` | The constant pi. | P W | lugforth |
| `S>F` | `( n -- ) ( F: -- r )` | ANS. The integer as a float. | P W | forth |
| `SF!` | `( a -- ) ( F: r -- )` | ANS. Stores a float in 4 bytes (single precision). | P W | forth |
| `sf,` | `( r -- )` | Compiles a float into the dictionary. | P W | lugforth |
| `SF@` | `( a -- ) ( F: -- r )` | ANS. Reads a float of 4 bytes (single precision). | P W | forth |
| `SFLOAT` | `( -- 4 )` | Constant, the size in bytes of a float (single precision). | P W | lugforth |
| `SFLOAT+` | `( a -- a2 )` | ANS. The next address in an array of 4 byte floats. | P W | forth |
| `SFLOATS` | `( n -- n2 )` | ANS. The size of n floats of 4 bytes. | P W | forth |
| `V*` | `( a b c n -- )` |  | P W | lugforth |
| `V+` | `( a b c n -- )` |  | P W | lugforth |
| `V-` | `( a b c n -- )` |  | P W | lugforth |
| `V/` | `( a b c n -- )` |  | P W | lugforth |
| `VAXPY` | `( a b c n F: r -- )` |  | P W | lugforth |
| `VCLAMP` | `( a c n F: lo hi -- )` |  | P W | lugforth |
| `VDOT` | `( a b n -- F: r )` |  | P W | lugforth |
| `VFILL` | `( a n F: r -- )` |  | P W | lugforth |
| `VGATHER` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSCALE` | `( a c n F: m k -- )` |  | P W | lugforth |
| `VSCATTER+` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSQRT` | `( a c n -- )` |  | P W | lugforth |

### Interpret Time Conditions

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `[ELSE]` | `( -- )` | ANS. The other branch of `[if]`. | P W | forth |
| `[IF]` | `( f -- )` | ANS. Reads what follows only when f is true, else skips to `[else]` or `[then]`. Works outside a definition too, to choose what is compiled. | P W | forth |
| `[THEN]` | `( -- )` | ANS. Ends `[if]`. | P W | forth |
| `banner-off` | `( -- )` | A script run from the command line calls it: no banner (version, logo, hint) is printed after it, the prompt only. | P W | lugforth |
| `DEFINED?` | `( "name" -- xt\|0 )` | Check if a word exists (works at compile time too). | P W | lugforth |

### Linux Opcodes

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `DLSYM` | `( module name-z -- fn )` | C `dlsym`: the address of a symbol in a shared library, or of the main program's symbols when module is 0. | P - | lugforth |

### Locals

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `+to` | `( n "name" -- )` | Adds n to a `value` or a local: `1 +to count`. | P W | lugforth |
| `{` | `( "names" -- )` | Declares locals: `{ a b -- c }`. The values are taken from the stack; what follows `--` is only a comment. | P W | lugforth |

### Null Terminated Strings

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `s>z` | `( a n -- z )` | Conver a counted string string to null terminated (copies string to heap) | P W | lugforth |
| `z"` | `( "string" -- z )` | Creates a null terminated string on the heap | P W | lugforth |
| `z>s` | `( z -- a n )` | Convert a null terminated string to a counted string | P W | lugforth |

### Primitives

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `(FIND)` |  |  | P W | lugforth |
| `-rot` | `( a b c -- c a b )` | The reverse of `rot`. | P W | lugforth |
| `3dup` | `( a b c -- a b c a b c )` | Duplicates the top three cells. | P W | lugforth |
| `4*` | `( n -- n*4 )` | Multiplies by 4. | P W | lugforth |
| `4/` | `( n -- n/4 )` | Divides by 4 with an arithmetic shift. | P W | lugforth |
| `<=` | `( a b -- f )` | True if a is less than or equal to b. | P W | lugforth |
| `>=` | `( a b -- f )` | True if a is greater than or equal to b. | P W | lugforth |
| `ARSHIFT` | `( n u -- n2 )` | Shifts n right by u bits, keeping the sign. | P W | lugforth |
| `CELL` | `( -- n )` | The size of a cell in bytes. | P W | lugforth |
| `cell/` | `( n -- n2 )` | Divides a size in bytes by the size of a cell. | P W | lugforth |
| `context` | `( -- a )` | The address of the top of the search order. | P W | lugforth |
| `current` | `( -- a )` | The address of the variable that says which vocabulary `definitions` go to. | P W | lugforth |
| `L!` | `( n a -- )` | Stores the low 32 bits of n at address a. | P W | lugforth |
| `latestxt` | `( -- xt )` | The execution token of the word defined last. | P W | lugforth |
| `nl` | `( -- n )` | The newline character, 10. | P W | lugforth |
| `rdrop` | `( r: n -- )` |  | P W | lugforth |
| `RP!` | `( a -- )` | Sets the return stack pointer. | P W | lugforth |
| `RP@` | `( -- a )` | The return stack pointer. | P W | lugforth |
| `SL@` | `( a -- n )` | Fetches a signed 32 bit number. | P W | lugforth |
| `SP!` | `( a -- )` | Sets the data stack pointer. | P W | lugforth |
| `SP@` | `( -- a )` | The data stack pointer. | P W | lugforth |
| `SW@` | `( a -- n )` | Fetches a signed 16 bit number. | P W | lugforth |
| `U/MOD` | `( u u2 -- rem quot )` | Unsigned division with the remainder. | P W | lugforth |
| `UL@` | `( a -- u )` | Fetches an unsigned 32 bit number. | P W | lugforth |
| `UW@` | `( a -- u )` | Fetches an unsigned 16 bit number. | P W | lugforth |
| `W!` | `( n a -- )` | Stores the low 16 bits of n at address a. | P W | lugforth |

### Raw Strings

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `r"` | `( "string" -- a n )` | Creates a temporary counted string | P W | lugforth |
| `r\|` | `( string\| -- a n )` | Creates a temporary counted string ending with \| | P W | lugforth |

### Shell Utilities

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `cat` | `( "path" -- )` | Print contents of "path" file. | P - | shell |
| `cd` | `( "path" -- )` | Change director to "path". | P - | shell |
| `cp` | `( "src" "dst" -- )` | Copy "src" file to "dst". | P - | shell |
| `ls` | `( "path" -- )` | List files or directories in "path". | P - | shell |
| `mkdir` | `( "path" -- )` | Create directory "path". | P - | shell |
| `mv` | `( "src" "dst" -- )` | Rename "src" file to "dst". | P - | shell |
| `pwd` | `( -- )` | Print current directory. | P - | shell |
| `rm` | `( "path" -- )` | Remove "path" file. | P - | shell |
| `rmdir` | `( "path" -- )` | Remove directory "path". | P - | shell |
| `touch` | `( "path" -- )` | Create "path" file if it doesn't exist. | P - | shell |

### System

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `ms` | `( n -- )` | ANS. Waits at least n milliseconds. | P W | forth |
| `ms-ticks` | `( -- n )` | Time since start in milliseconds. | P W | lugforth |
| `terminate` | `( n -- )` | Call system exit. | P W | lugforth |

### Tasks

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `pause` | `( -- )` | Yield to other tasks. | P W | lugforth |
| `pause?` | `( -- f )` | True if another task is waiting to run. | P W | lugforth |
| `start-task` | `( task -- )` | Activate a task. | P W | lugforth |
| `task` | `( xt dsz rsz "name" -- )` | Create a new task with dsz size data stack and rsz size return stack running xt. | P W | lugforth |
| `tasks` | `( -- )` | Vocabulary of the cooperative tasks. | P W | lugforth |

### Terminal colors

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `ansi` | `( -- )` | Vocabulary of terminal escape sequences: colors, cursor, screen. | P W | lugforth |
| `bg` | `( n -- )` | Sets the terminal background color, 0 to 255 (ANSI escape sequence). | P W | lugforth |
| `fg` | `( n -- )` | Sets the terminal text color, 0 to 255 (ANSI escape sequence). | P W | lugforth |
| `normal` | `( -- )` | Resets the terminal colors and attributes. | P W | lugforth |
| `set-title` | `( a n -- )` | Sets the title of the terminal window. | P W | lugforth |

### Utilities

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `assert` | `( f -- )` | Testing framework: throws if the flag is false. See `common/testing.fs`. | P W | lugforth |
| `dump` | `( a n -- )` | ANS. Shows n bytes of memory, in hexadecimal and as characters. | P W | forth |
| `dump-file` | `( data data# fn fn# -- )` | Write contents of a file throws on error. | P - | shell |
| `remaining` | `( -- n )` | Bytes remaining in Forth heap. | P W | lugforth |
| `see` | `( "name" -- )` | ANS. Shows the source of a word, rebuilt from what was compiled. | P W | forth |
| `startswith?` | `( a n a2 n2 -- f )` | True if the first string starts with the second. | P W | lugforth |
| `str=` | `( a n a2 n2 -- f )` | True if two strings are equal. | P W | lugforth |

### Vocabularies

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `also` | `( -- )` | ANS. Copies the first vocabulary of the search order, so that the next one named takes the place of the copy: `also gfx`. | P W | forth |
| `definitions` | `( -- )` | ANS. New words go in the vocabulary searched first. | P W | forth |
| `FORTH` | `( -- )` | ANS. Puts the vocabulary `forth` first in the search order. | P W | forth |
| `internals` | `( -- )` | Vocabulary of the inner workings of the system. | P W | lugforth |
| `only` | `( -- )` | ANS. Cuts the search order to its minimum. | P W | forth |
| `order` | `( -- )` | ANS. Shows the vocabularies searched, and the one where new words go. | P W | forth |
| `previous` | `( -- )` | ANS. Takes the first vocabulary off the search order. | P W | forth |
| `recognizers` | `( -- )` | Vocabulary of the recognizers, which decide what to do with a word that is not found. | P W | lugforth |
| `sealed` | `( -- )` | Alter the last vocabulary defined so it doesn't chain | P W | lugforth |
| `transfer` | `( "name" )` | Move a word from its current dictionary to the current vocabulary Useful for "hiding" built-in words | P W | lugforth |
| `transfer{` | `( -- )` | Starts a list of names to copy into the current vocabulary, ended by `}transfer`: `transfer{ dup drop }transfer`. | P W | lugforth |
| `vlist` | `( -- )` | List the words in the context vocabulary (not chains) | P W | lugforth |
| `vocabulary` | `( "name" )` | Create a vocabulary with the current vocabulary as parent | P W | lugforth |
| `with-layers` | `( i*x xt -- j*x )` | Runs xt with every layer on, then off again if they were off and xt did not say `layers-all` or `layers-base`: what `include` and the loaders do. `execute` where there are no layers. | P W | lugforth |
| `words` | `( -- )` | ANS. Lists the words that can be found. | P W | forth |
| `}transfer` | `( -- )` | Ends a `transfer{` list. | P W | lugforth |

### µEforth Internals

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `CREATE` | `( "name" -- )` | ANS. Makes a word that gives the address of the memory that follows it: `create table 1 , 2 , 3 ,`. See `does>`. | P W | forth |
| `find` | `( a -- a 0 / xt 1 / xt -1 )` | ANS. Looks for the word whose counted name is at a: 1 for an immediate word, -1 for another, 0 when there is none. | P W | forth |
| `PARSE` | `( c "text" -- a n )` | ANS. The text of the input up to the character c. | P W | forth |

### Standard words

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `!` | `( x a -- )` | ANS. Stores x in the cell at a: `5 count !`. | P W | forth |
| `#` | `( ud1 -- ud2 )` | ANS. Between `<#` and `#>`: adds the next digit, from the right. | P W | forth |
| `#>` | `( ud -- a n )` | ANS. Ends the writing of a number that `<#` began, and gives its text. | P W | forth |
| `#s` | `( ud -- 0 0 )` | ANS. Between `<#` and `#>`: adds all the digits left, at least one. | P W | forth |
| `#tib` | `( -- a )` | ANS. Variable: the number of characters in the input line (old name, see `source`). | P W | lugforth |
| `'` | `( "name" -- xt )` | ANS. The execution token of a word, which `execute` runs. Inside a definition, use `[']`. | P W | forth |
| `(` | `( "text)" -- )` | ANS. A comment, up to the closing parenthesis. | P W | forth |
| `(local)` | `( a n -- )` | ANS. Makes one local variable; `{:` is the way to write it. | P W | forth |
| `*` | `( n1 n2 -- n3 )` | ANS. Multiplies. | P W | forth |
| `*/` | `( n1 n2 n3 -- n4 )` | ANS. n1 * n2 / n3, with a product twice as wide so that it does not overflow: `200 15 100 */` is 30. | P W | forth |
| `*/MOD` | `( n1 n2 n3 -- rem quot )` | ANS. As `*/`, with the remainder too. | P W | forth |
| `+` | `( n1 n2 -- n3 )` | ANS. Adds. | P W | forth |
| `+!` | `( n a -- )` | ANS. Adds n to the cell at a: `1 count +!`. | P W | forth |
| `+loop` | `( n -- )` | ANS. Ends `do` with a step of n: `10 0 do i . 2 +loop` shows 0 2 4 6 8. | P W | forth |
| `,` | `( x -- )` | ANS. Adds a cell that holds x at the end of the dictionary. | P W | forth |
| `-` | `( n1 n2 -- n3 )` | ANS. Subtracts: n1 - n2. | P W | forth |
| `-trailing` | `( a n -- a n2 )` | ANS. The same text without the spaces at its end. | P W | forth |
| `.` | `( n -- )` | ANS. Shows a number and a space. | P W | forth |
| `."` | `( "text" -- )` | ANS. Inside a definition: shows the text, up to the closing quote, when the word runs. | P W | forth |
| `.(` | `( "text)" -- )` | ANS. Shows the text at once, even while compiling. | P W | forth |
| `.r` | `( n width -- )` | ANS. Shows a number at the right of a field of that width. | P W | forth |
| `.s` | `( -- )` | ANS. Shows the whole stack without changing it, the top at the right. | P W | forth |
| `/` | `( n1 n2 -- n3 )` | ANS. Divides, rounded down: `-7 2 /` is -4. | P W | forth |
| `/mod` | `( n1 n2 -- rem quot )` | ANS. The remainder and the quotient. | P W | forth |
| `/string` | `( a n k -- a2 n2 )` | ANS. The text without its first k characters. | P W | forth |
| `0<` | `( n -- f )` | ANS. True when n is below zero. | P W | forth |
| `0<>` | `( n -- f )` | ANS. True when n is not zero. | P W | forth |
| `0=` | `( n -- f )` | ANS. True when n is zero; turns a flag over. | P W | forth |
| `0>` | `( n -- f )` | ANS. True when n is above zero. | P W | forth |
| `1+` | `( n -- n+1 )` | ANS. Adds one. | P W | forth |
| `1-` | `( n -- n-1 )` | ANS. Takes one away. | P W | forth |
| `2!` | `( x1 x2 a -- )` | ANS. Stores two cells, x2 first. | P W | forth |
| `2*` | `( n -- n2 )` | ANS. Twice n (a shift to the left). | P W | forth |
| `2/` | `( n -- n2 )` | ANS. Half of n, rounded down (a shift to the right that keeps the sign). | P W | forth |
| `2>r` | `( x1 x2 -- ) ( R: -- x1 x2 )` | ANS. Moves two cells to the return stack. | P W | forth |
| `2@` | `( a -- x1 x2 )` | ANS. Reads two cells; x2 is the one at a. | P W | forth |
| `2constant` | `( x1 x2 "name" -- )` | ANS. Makes a constant of two cells. | P W | forth |
| `2drop` | `( x1 x2 -- )` | ANS. Drops two cells. | P W | forth |
| `2dup` | `( x1 x2 -- x1 x2 x1 x2 )` | ANS. Copies the two top cells. | P W | forth |
| `2literal` | `( x1 x2 -- )` | ANS. Inside a definition: compiles the two cells as numbers. | P W | forth |
| `2over` | `( x1 x2 x3 x4 -- x1 x2 x3 x4 x1 x2 )` | ANS. Copies the second pair to the top. | P W | forth |
| `2r>` | `( -- x1 x2 ) ( R: x1 x2 -- )` | ANS. Takes two cells back from the return stack. | P W | forth |
| `2r@` | `( -- x1 x2 ) ( R: x1 x2 -- x1 x2 )` | ANS. Copies two cells of the return stack. | P W | forth |
| `2rot` | `( x1 x2 x3 x4 x5 x6 -- x3 x4 x5 x6 x1 x2 )` | ANS. Brings the third pair to the top. | P W | forth |
| `2swap` | `( x1 x2 x3 x4 -- x3 x4 x1 x2 )` | ANS. Swaps the two top pairs. | P W | forth |
| `2value` | `( x1 x2 "name" -- )` | ANS. A value of two cells, changed with `to`. | P W | forth |
| `2variable` | `( "name" -- )` | ANS. A variable of two cells, for `2@` and `2!`. | P W | forth |
| `:` | `( "name" -- )` | ANS. Starts the definition of a word: `: square dup * ;`. | P W | forth |
| `:noname` | `( -- xt )` | ANS. Starts a word with no name; its execution token is left on the stack. | P W | forth |
| `;` | `( -- )` | ANS. Ends a definition. | P W | forth |
| `<` | `( n1 n2 -- f )` | ANS. True when n1 is smaller than n2. | P W | forth |
| `<#` | `( -- )` | ANS. Begins the writing of a number, digit by digit from the right, ended by `#>`: `0 <# # # #>`. | P W | forth |
| `<>` | `( x1 x2 -- f )` | ANS. True when the two are different. | P W | forth |
| `=` | `( x1 x2 -- f )` | ANS. True when the two are the same. | P W | forth |
| `>` | `( n1 n2 -- f )` | ANS. True when n1 is larger than n2. | P W | forth |
| `>BODY` | `( xt -- a )` | ANS. The address of the data of a word made by `create`. | P W | forth |
| `>in` | `( -- a )` | ANS. Variable: how far the input line has been read. | P W | forth |
| `>number` | `( ud1 a n -- ud2 a2 n2 )` | ANS. Reads digits in the current `base` and adds them to ud1; stops at the first character that is not one. | P W | forth |
| `>R` | `( x -- ) ( R: -- x )` | ANS. Moves the top cell to the return stack. Take it back with `r>` before the word ends. | P W | forth |
| `?` | `( a -- )` | ANS. Shows the cell at a. | P W | forth |
| `?do` | `( limit start -- )` | ANS. As `do`, but the loop does not run at all when limit and start are equal. | P W | forth |
| `?dup` | `( x -- 0 / x x )` | ANS. Copies the top cell only when it is not zero; handy before `if`. | P W | forth |
| `@` | `( a -- x )` | ANS. Reads the cell at a. | P W | forth |
| `[` | `( -- )` | ANS. Inside a definition: what follows runs at once, up to `]`. | P W | forth |
| `[']` | `( "name" -- )` | ANS. Inside a definition: the execution token of the word, as a number. | P W | forth |
| `[char]` | `( "c" -- )` | ANS. Inside a definition: the code of the next character, as a number. | P W | forth |
| `[compile]` | `( "name" -- )` | ANS. Compiles an immediate word instead of running it (old, see `postpone`). | P W | forth |
| `\` | `( "line" -- )` | ANS. A comment, up to the end of the line. | P W | forth |
| `]` | `( -- )` | ANS. Goes back to compiling after `[`. | P W | forth |
| `abort` | `( -- )` | ANS. Empties the stacks and goes back to the prompt. | P W | forth |
| `abort"` | `( f "text" -- )` | ANS. Inside a definition: when f is true, shows the text and aborts. | P W | forth |
| `abs` | `( n -- u )` | ANS. The value without its sign. | P W | forth |
| `accept` | `( a n -- n2 )` | ANS. Reads a line from the keyboard, n characters at most, to a; n2 is how many came. | P W | forth |
| `action-of` | `( "name" -- xt )` | ANS. The word that a `defer` word runs now. | P W | forth |
| `again` | `( -- )` | ANS. Ends a `begin` loop that never stops by itself. | P W | forth |
| `ahead` | `( -- )` | ANS. A jump forward to `then`, always taken; for those who build control words. | P W | forth |
| `align` | `( -- )` | ANS. Moves the end of the dictionary to an address where a cell can be. | P W | forth |
| `aligned` | `( a -- a2 )` | ANS. The first address from a where a cell can be. | P W | forth |
| `allocate` | `( n -- a ior )` | ANS. Asks the system for n bytes of memory; ior is 0 when they are given. See `free`. | P - | forth |
| `allot` | `( n -- )` | ANS. Keeps n bytes at the end of the dictionary: `create buf 100 allot`. | P W | forth |
| `AND` | `( x1 x2 -- x3 )` | ANS. The bits set in both; also "and" between two flags. | P W | forth |
| `at-xy` | `( x y -- )` | ANS. Moves the cursor of the terminal to column x, line y. | P W | forth |
| `base` | `( -- a )` | ANS. Variable: the base in which numbers are read and shown (10 by default). | P W | forth |
| `begin` | `( -- )` | ANS. Starts a loop ended by `until`, `again`, or `while` and `repeat`. | P W | forth |
| `bl` | `( -- c )` | ANS. The code of the space, 32. | P W | forth |
| `blank` | `( a n -- )` | ANS. Fills n characters with spaces. | P W | forth |
| `blk` | `( -- a )` | ANS. Variable: the block being read, 0 when it is not a block. | P W | forth |
| `buffer:` | `( n "name" -- )` | ANS. Makes a word that gives the address of n bytes kept for it. | P W | forth |
| `bye` | `( -- )` | ANS. Leaves Lugforth. | P W | forth |
| `C!` | `( c a -- )` | ANS. Stores one byte at a. | P W | forth |
| `c"` | `( "text" -- a )` | ANS. Inside a definition: the text as a counted string (its length in the first byte). | P W | forth |
| `c,` | `( c -- )` | ANS. Adds one byte at the end of the dictionary. | P W | forth |
| `C@` | `( a -- c )` | ANS. Reads one byte at a. | P W | forth |
| `CASE` | `( -- )` | ANS. Starts a choice on a value: `case 1 of ... endof 2 of ... endof ... endcase`. | P W | forth |
| `catch` | `( i*x xt -- j*x 0 / i*x n )` | ANS. Runs xt. Gives 0 when it ended well, else the number given to `throw`, the stacks back at their depth. | P W | forth |
| `cell+` | `( a -- a2 )` | ANS. The address of the next cell. | P W | forth |
| `cells` | `( n -- n2 )` | ANS. The size of n cells in bytes (8 each on a 64-bit machine). | P W | forth |
| `char` | `( "c" -- c )` | ANS. The code of the next character. Inside a definition, use `[char]`. | P W | forth |
| `char+` | `( a -- a2 )` | ANS. The address of the next character. | P W | forth |
| `chars` | `( n -- n2 )` | ANS. The size of n characters: n. | P W | forth |
| `cmove` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, the lowest first. | P W | forth |
| `cmove>` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, the highest first: for a move upward that overlaps. | P W | forth |
| `compare` | `( a1 n1 a2 n2 -- n )` | ANS. Compares two texts: 0 when they are the same, -1 when the first comes before, 1 after. | P W | forth |
| `compile,` | `( xt -- )` | ANS. Adds the word to the definition being compiled. | P W | forth |
| `CONSTANT` | `( x "name" -- )` | ANS. Makes a word that gives x: `7 constant days`. | P W | forth |
| `count` | `( a -- a+1 n )` | ANS. The text of a counted string (its length is in the first byte). | P W | forth |
| `cr` | `( -- )` | ANS. Goes to the next line. | P W | forth |
| `d+` | `( d1 d2 -- d3 )` | ANS. Adds two doubles (numbers of two cells). | P W | forth |
| `d-` | `( d1 d2 -- d3 )` | ANS. Subtracts two doubles. | P W | forth |
| `d.` | `( d -- )` | ANS. Shows a double and a space. | P W | forth |
| `d.r` | `( d width -- )` | ANS. Shows a double at the right of a field of that width. | P W | forth |
| `d0<` | `( d -- f )` | ANS. True when the double is below zero. | P W | forth |
| `d0=` | `( d -- f )` | ANS. True when the double is zero. | P W | forth |
| `d2*` | `( d -- d2 )` | ANS. Twice a double. | P W | forth |
| `d2/` | `( d -- d2 )` | ANS. Half of a double. | P W | forth |
| `d<` | `( d1 d2 -- f )` | ANS. True when the double d1 is smaller than d2. | P W | forth |
| `d=` | `( d1 d2 -- f )` | ANS. True when the two doubles are the same. | P W | forth |
| `d>f` | `( d -- ) ( F: -- r )` | ANS. The double as a float. | P W | forth |
| `d>s` | `( d -- n )` | ANS. The double as one cell. | P W | forth |
| `dabs` | `( d -- ud )` | ANS. The double without its sign. | P W | forth |
| `decimal` | `( -- )` | ANS. Numbers are read and shown in base 10. | P W | forth |
| `defer` | `( "name" -- )` | ANS. Makes a word whose action is given later with `is`: a name to call before its definition, or to change. | P W | forth |
| `defer!` | `( xt1 xt2 -- )` | ANS. Gives the action xt1 to the deferred word xt2. | P W | forth |
| `defer@` | `( xt1 -- xt2 )` | ANS. The action of the deferred word xt1. | P W | forth |
| `depth` | `( -- n )` | ANS. How many cells were on the stack. | P W | forth |
| `df!` | `( a -- ) ( F: r -- )` | ANS. Stores a float in 8 bytes (double precision). | P W | forth |
| `df@` | `( a -- ) ( F: -- r )` | ANS. Reads a float of 8 bytes (double precision). | P W | forth |
| `dfalign` | `( -- )` | ANS. Moves the end of the dictionary to an address where an 8 byte float can be. | P W | forth |
| `dfaligned` | `( a -- a2 )` | ANS. The first address from a where an 8 byte float can be. | P W | forth |
| `dfloat+` | `( a -- a2 )` | ANS. The next address in an array of 8 byte floats. | P W | forth |
| `dfloats` | `( n -- n2 )` | ANS. The size of n floats of 8 bytes. | P W | forth |
| `dmax` | `( d1 d2 -- d3 )` | ANS. The larger of two doubles. | P W | forth |
| `dmin` | `( d1 d2 -- d3 )` | ANS. The smaller of two doubles. | P W | forth |
| `dnegate` | `( d -- -d )` | ANS. The double with the other sign. | P W | forth |
| `do` | `( limit start -- )` | ANS. Starts a loop that counts from start up to limit, not included; `i` is the count: `5 0 do i . loop` shows 0 1 2 3 4. Runs at least once, see `?do`. | P W | forth |
| `does>` | `( -- )` | ANS. In a word that uses `create`: what follows is what the words it makes will do, with the address of their data on the stack. | P W | forth |
| `DROP` | `( x -- )` | ANS. Drops the top cell. | P W | forth |
| `du<` | `( ud1 ud2 -- f )` | ANS. As `d<`, for doubles without a sign. | P W | forth |
| `DUP` | `( x -- x x )` | ANS. Copies the top cell: `: square dup * ;`. | P W | forth |
| `else` | `( -- )` | ANS. The other branch of `if`. | P W | forth |
| `emit` | `( c -- )` | ANS. Shows the character of code c. | P W | forth |
| `ENDCASE` | `( x -- )` | ANS. Ends `case`; drops the value when no `of` matched. | P W | forth |
| `ENDOF` | `( -- )` | ANS. Ends the branch of an `of`; goes on after `endcase`. | P W | forth |
| `environment?` | `( a n -- i*x -1 / 0 )` | ANS. Asks what this Forth can do, by the name of a feature or a limit of the standard. | P W | forth |
| `erase` | `( a n -- )` | ANS. Fills n bytes with zeros. | P W | forth |
| `evaluate` | `( i*x a n -- j*x )` | ANS. Runs a text as if it were typed. | P W | forth |
| `EXECUTE` | `( i*x xt -- j*x )` | ANS. Runs the word of this execution token (see `'`). | P W | forth |
| `exit` | `( -- )` | ANS. Leaves the word at once. Inside `do`, put `unloop` before. | P W | forth |
| `F!` | `( a -- ) ( F: r -- )` | ANS. Stores a float. | P W | forth |
| `F**` | `( F: r1 r2 -- r3 )` | ANS. r1 to the power r2. | P W | forth |
| `f.` | `( F: r -- )` | ANS. Shows a float, with the number of digits of `precision`. | P W | forth |
| `f>d` | `( F: r -- ) ( -- d )` | ANS. The float as a double integer. | P W | forth |
| `F@` | `( a -- ) ( F: -- r )` | ANS. Reads a float. | P W | forth |
| `FABS` | `( F: r1 -- r2 )` | ANS. The float without its sign. | P W | forth |
| `facos` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose cosine is r1. | P W | forth |
| `facosh` | `( F: r1 -- r2 )` | ANS. The inverse of `fcosh`. | P W | forth |
| `falign` | `( -- )` | ANS. Moves the end of the dictionary to an address where a float can be. | P W | forth |
| `faligned` | `( a -- a2 )` | ANS. The first address from a where a float can be. | P W | forth |
| `falog` | `( F: r1 -- r2 )` | ANS. 10 to the power r1. | P W | forth |
| `false` | `( -- 0 )` | ANS. The false flag, 0. | P W | forth |
| `fasin` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose sine is r1. | P W | forth |
| `fasinh` | `( F: r1 -- r2 )` | ANS. The inverse of `fsinh`. | P W | forth |
| `fatan` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose tangent is r1. | P W | forth |
| `FATAN2` | `( F: y x -- r )` | ANS. The angle of the point x y seen from the origin, in radians. | P W | forth |
| `fatanh` | `( F: r1 -- r2 )` | ANS. The inverse of `ftanh`. | P W | forth |
| `FCOS` | `( F: r1 -- r2 )` | ANS. The cosine of an angle in radians. | P W | forth |
| `fcosh` | `( F: r1 -- r2 )` | ANS. The hyperbolic cosine. | P W | forth |
| `fdepth` | `( -- n )` | ANS. How many floats are on the float stack. | P W | forth |
| `fe.` | `( F: r -- )` | ANS. Shows a float with an exponent that is a multiple of 3. | P W | forth |
| `FEXP` | `( F: r1 -- r2 )` | ANS. e to the power r1. | P W | forth |
| `fexpm1` | `( F: r1 -- r2 )` | ANS. e to the power r1, less 1. | P W | forth |
| `ffield:` | `( n "name" -- n2 )` | ANS. Adds a field for a float to a structure. | P W | forth |
| `file-status` | `( a n -- x ior )` | ANS. ior is 0 when the file named a n is there. | P - | forth |
| `fill` | `( a n c -- )` | ANS. Fills n bytes with c. | P W | forth |
| `FLN` | `( F: r1 -- r2 )` | ANS. The natural logarithm. | P W | forth |
| `flnp1` | `( F: r1 -- r2 )` | ANS. The natural logarithm of r1 + 1. | P W | forth |
| `float+` | `( a -- a2 )` | ANS. The next address in an array of floats. | P W | forth |
| `floats` | `( n -- n2 )` | ANS. The size of n floats in bytes. | P W | forth |
| `flog` | `( F: r1 -- r2 )` | ANS. The logarithm in base 10. | P W | forth |
| `FLOOR` | `( F: r1 -- r2 )` | ANS. The whole number just below r1, or r1. | P W | forth |
| `flush-file` | `( fh -- ior )` | ANS. Makes the system write now what was given to `write-file`. | P - | forth |
| `fm/mod` | `( d n -- rem quot )` | ANS. Divides a double by a cell, rounded down. | P W | forth |
| `FMAX` | `( F: r1 r2 -- r3 )` | ANS. The larger of two floats. | P W | forth |
| `FMIN` | `( F: r1 r2 -- r3 )` | ANS. The smaller of two floats. | P W | forth |
| `FNEGATE` | `( F: r -- -r )` | ANS. The float with the other sign. | P W | forth |
| `forget` | `( "name" -- )` | ANS. Removes the word and all those defined after it. See `marker`. | P W | forth |
| `free` | `( a -- ior )` | ANS. Gives back the memory taken by `allocate`. | P - | forth |
| `FROT` | `( F: r1 r2 r3 -- r2 r3 r1 )` | ANS. Brings the third float to the top. | P W | forth |
| `fround` | `( F: r1 -- r2 )` | ANS. The nearest whole number. | P W | forth |
| `fs.` | `( F: r -- )` | ANS. Shows a float with an exponent: 1.5E3. | P W | forth |
| `FSIN` | `( F: r1 -- r2 )` | ANS. The sine of an angle in radians. | P W | forth |
| `FSINCOS` | `( F: r -- sine cosine )` | ANS. The sine and the cosine of an angle in radians. | P W | forth |
| `fsinh` | `( F: r1 -- r2 )` | ANS. The hyperbolic sine. | P W | forth |
| `ftan` | `( F: r1 -- r2 )` | ANS. The tangent of an angle in radians. | P W | forth |
| `ftanh` | `( F: r1 -- r2 )` | ANS. The hyperbolic tangent. | P W | forth |
| `f~` | `( F: r1 r2 r3 -- ) ( -- f )` | ANS. True when r1 and r2 differ by less than r3; r3 = 0: the same bits; r3 below zero: relative to their size. | P W | forth |
| `get-current` | `( -- wid )` | ANS. The word list where new words go. | P W | forth |
| `get-order` | `( -- widn ... wid1 n )` | ANS. The word lists searched, wid1 first, and how many. | P W | forth |
| `here` | `( -- a )` | ANS. The end of the dictionary, where `,` and `allot` add. | P W | forth |
| `hex` | `( -- )` | ANS. Numbers are read and shown in base 16. | P W | forth |
| `hold` | `( c -- )` | ANS. Between `<#` and `#>`: adds the character c. | P W | forth |
| `holds` | `( a n -- )` | ANS. Between `<#` and `#>`: adds a text. | P W | forth |
| `I` | `( -- n )` | ANS. The count of the `do` loop being run. | P W | forth |
| `if` | `( f -- )` | ANS. Runs what follows when f is not zero, up to `else` or `then`: `if ... else ... then`. | P W | forth |
| `IMMEDIATE` | `( -- )` | ANS. The last word defined runs even inside a definition. | P W | forth |
| `include` | `( "file" -- )` | ANS. Reads a file as if it were typed. | P W | forth |
| `include-file` | `( i*x fh -- j*x )` | ANS. As `include`, for an open file. | P - | forth |
| `included` | `( i*x a n -- j*x )` | ANS. As `include`, for the file named a n. | P W | forth |
| `invert` | `( x -- x2 )` | ANS. Turns every bit over. | P W | forth |
| `is` | `( xt "name" -- )` | ANS. Gives its action to a `defer` word: `' dup is action`. | P W | forth |
| `J` | `( -- n )` | ANS. The count of the `do` loop around the one being run. | P W | forth |
| `key` | `( -- c )` | ANS. Waits for a key and gives its code. | P W | forth |
| `key?` | `( -- f )` | ANS. True when a key was pressed; `key` will not wait. | P W | forth |
| `leave` | `( -- )` | ANS. Leaves the `do` loop at once. | P W | forth |
| `literal` | `( x -- )` | ANS. Inside a definition: compiles x as a number: `[ 60 60 * ] literal`. | P W | forth |
| `locals\|` | `( x1 ... xn "names\|" -- )` | ANS. Local variables, the first name takes the top of the stack (old, see `{:`). | P W | forth |
| `loop` | `( -- )` | ANS. Ends `do`, with a step of 1. | P W | forth |
| `LSHIFT` | `( x u -- x2 )` | ANS. Shifts the bits u places to the left. | P W | forth |
| `m*` | `( n1 n2 -- d )` | ANS. Multiplies two cells, to a double. | P W | forth |
| `m*/` | `( d n1 n2 -- d2 )` | ANS. d * n1 / n2, with a product three cells wide. | P W | forth |
| `m+` | `( d n -- d2 )` | ANS. Adds a cell to a double. | P W | forth |
| `marker` | `( "name" -- )` | ANS. Makes a word that, when run, removes itself and all that was defined after it. | P W | forth |
| `max` | `( n1 n2 -- n3 )` | ANS. The larger of the two. | P W | forth |
| `min` | `( n1 n2 -- n3 )` | ANS. The smaller of the two. | P W | forth |
| `mod` | `( n1 n2 -- n3 )` | ANS. The remainder of n1 / n2, with the sign of n2. | P W | forth |
| `move` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, right even when they overlap. | P W | forth |
| `name>string` | `( nt -- a n )` | ANS. The name of a word. | P W | forth |
| `negate` | `( n -- -n )` | ANS. The number with the other sign. | P W | forth |
| `nip` | `( x1 x2 -- x2 )` | ANS. Drops the second cell. | P W | forth |
| `OF` | `( x1 x2 -- / x1 )` | ANS. In a `case`: runs what follows, up to `endof`, when the two are the same. | P W | forth |
| `OR` | `( x1 x2 -- x3 )` | ANS. The bits set in one or the other; also "or" between two flags. | P W | forth |
| `OVER` | `( x1 x2 -- x1 x2 x1 )` | ANS. Copies the second cell to the top. | P W | forth |
| `pad` | `( -- a )` | ANS. A place for a text of passage; it moves with `here`. | P W | forth |
| `page` | `( -- )` | ANS. Clears the screen. | P W | forth |
| `parse-name` | `( "name" -- a n )` | ANS. The next word of the input, without the spaces around it. | P W | forth |
| `pick` | `( xu ... x0 u -- xu ... x0 xu )` | ANS. Copies the cell u places under the top: `0 pick` is `dup`. | P W | forth |
| `postpone` | `( "name" -- )` | ANS. Inside a definition: the word will be compiled when the definition runs; to write words that compile. | P W | forth |
| `precision` | `( -- n )` | ANS. How many digits `f.` shows after the point. | P W | forth |
| `quit` | `( -- )` | ANS. Goes back to the prompt without a message; the stack is kept. | P W | forth |
| `R>` | `( -- x ) ( R: x -- )` | ANS. Takes a cell back from the return stack. | P W | forth |
| `R@` | `( -- x ) ( R: x -- x )` | ANS. Copies the top of the return stack. | P W | forth |
| `read-line` | `( a n fh -- n2 f ior )` | ANS. Reads a line of n characters at most to a; f is false at the end of the file. | P - | forth |
| `recurse` | `( -- )` | ANS. Calls the word being defined. | P W | forth |
| `refill` | `( -- f )` | ANS. Reads the next line of the input; false when there is none. | P W | forth |
| `rename-file` | `( a1 n1 a2 n2 -- ior )` | ANS. Gives the file a1 n1 the name a2 n2. | P - | forth |
| `repeat` | `( -- )` | ANS. Ends `begin ... while`: goes back to `begin`. | P W | forth |
| `replaces` | `( a1 n1 a2 n2 -- )` | ANS. In the texts given to `substitute`, %name% (a2 n2) becomes a1 n1. | P W | forth |
| `represent` | `( a n -- exp f1 f2 ) ( F: r -- )` | ANS. The first n digits of a float at a, its exponent, its sign, and whether it is a number. | P W | forth |
| `required` | `( i*x a n -- j*x )` | ANS. As `included`, only the first time for a file. | P - | forth |
| `resize` | `( a n -- a2 ior )` | ANS. Changes the size of a memory taken by `allocate`; it may move. | P - | forth |
| `resize-file` | `( ud fh -- ior )` | ANS. Changes the size of an open file. | P - | forth |
| `restore-input` | `( xn ... x1 n -- f )` | ANS. Goes back to the place of the input kept by `save-input`; false when it went well. | P W | forth |
| `roll` | `( xu ... x0 u -- xu-1 ... x0 xu )` | ANS. Brings the cell u places under the top to the top: `2 roll` is `rot`. | P W | forth |
| `rot` | `( x1 x2 x3 -- x2 x3 x1 )` | ANS. Brings the third cell to the top. | P W | forth |
| `RSHIFT` | `( x u -- x2 )` | ANS. Shifts the bits u places to the right; zeros come in. | P W | forth |
| `s"` | `( "text" -- a n )` | ANS. A text: its address and its length: `s" hello" type`. | P W | forth |
| `s>d` | `( n -- d )` | ANS. The cell as a double. | P W | forth |
| `s\"` | `( "text" -- a n )` | ANS. As `s"`, with codes such as `\n` (new line), `\t` (tab) and `\"`. | P W | forth |
| `save-input` | `( -- xn ... x1 n )` | ANS. Describes the place reached in the input, for `restore-input`. | P W | forth |
| `search` | `( a1 n1 a2 n2 -- a3 n3 f )` | ANS. Looks for the text a2 n2 in a1 n1; when found, a3 n3 is what remains from there. | P W | forth |
| `search-wordlist` | `( a n wid -- 0 / xt 1 / xt -1 )` | ANS. Looks for a word in one word list: 1 immediate, -1 not. | P W | forth |
| `set-current` | `( wid -- )` | ANS. New words go in this word list. | P W | forth |
| `set-order` | `( widn ... wid1 n -- )` | ANS. Sets the word lists searched, wid1 first. | P W | forth |
| `set-precision` | `( n -- )` | ANS. How many digits `f.` will show after the point. | P W | forth |
| `sfalign` | `( -- )` | ANS. Moves the end of the dictionary to an address where a 4 byte float can be. | P W | forth |
| `sfaligned` | `( a -- a2 )` | ANS. The first address from a where a 4 byte float can be. | P W | forth |
| `sign` | `( n -- )` | ANS. Between `<#` and `#>`: adds a minus when n is below zero. | P W | forth |
| `sliteral` | `( a n -- )` | ANS. Inside a definition: compiles the text, given again when the word runs. | P W | forth |
| `sm/rem` | `( d n -- rem quot )` | ANS. Divides a double by a cell, rounded toward zero. | P W | forth |
| `source` | `( -- a n )` | ANS. The input being read, a whole line. | P W | forth |
| `source-id` | `( -- x )` | ANS. Where the input comes from: 0 the keyboard, -1 `evaluate`, else a file. | P W | forth |
| `space` | `( -- )` | ANS. Shows a space. | P W | forth |
| `spaces` | `( n -- )` | ANS. Shows n spaces. | P W | forth |
| `state` | `( -- a )` | ANS. Variable: not zero while a definition is being compiled. | P W | forth |
| `substitute` | `( a1 n1 a2 n2 -- a2 n3 n )` | ANS. Copies a1 n1 to a2 with its %names% replaced (see `replaces`); n is how many were. | P W | forth |
| `SWAP` | `( x1 x2 -- x2 x1 )` | ANS. Swaps the two top cells. | P W | forth |
| `synonym` | `( "new" "old" -- )` | ANS. Gives a second name to a word. | P W | forth |
| `then` | `( -- )` | ANS. Ends `if`. | P W | forth |
| `throw` | `( n -- )` | ANS. Does nothing when n is 0; else goes back to the last `catch`, which gives n. | P W | forth |
| `to` | `( x "name" -- )` | ANS. Changes a `value` or a local variable: `5 to speed`. | P W | forth |
| `true` | `( -- -1 )` | ANS. The true flag, -1: every bit set. | P W | forth |
| `tuck` | `( x1 x2 -- x2 x1 x2 )` | ANS. Copies the top cell under the second. | P W | forth |
| `type` | `( a n -- )` | ANS. Shows a text. | P W | forth |
| `u.` | `( u -- )` | ANS. Shows a number without a sign, and a space. | P W | forth |
| `u.r` | `( u width -- )` | ANS. Shows a number without a sign at the right of a field of that width. | P W | forth |
| `U<` | `( u1 u2 -- f )` | ANS. As `<`, for numbers without a sign; also for addresses. | P W | forth |
| `u>` | `( u1 u2 -- f )` | ANS. As `>`, for numbers without a sign. | P W | forth |
| `um*` | `( u1 u2 -- ud )` | ANS. Multiplies two cells without a sign, to a double. | P W | forth |
| `um/mod` | `( ud u -- rem quot )` | ANS. Divides a double by a cell, all without a sign. | P W | forth |
| `unescape` | `( a1 n1 a2 -- a2 n2 )` | ANS. Copies a text with each % doubled, so that `substitute` leaves it as it is. | P W | forth |
| `UNLOOP` | `( -- )` | ANS. Drops the count of the `do` loop, before `exit`. | P W | forth |
| `until` | `( f -- )` | ANS. Ends `begin`: goes back to it until f is true. | P W | forth |
| `unused` | `( -- n )` | ANS. The bytes left in the dictionary. | P W | forth |
| `value` | `( x "name" -- )` | ANS. Makes a word that gives x and can be changed with `to`. | P W | forth |
| `VARIABLE` | `( "name" -- )` | ANS. Makes a word that gives the address of a cell, read with `@` and written with `!`. | P W | forth |
| `while` | `( f -- )` | ANS. In `begin ... while ... repeat`: goes on when f is true, else leaves the loop. | P W | forth |
| `within` | `( n low high -- f )` | ANS. True when low <= n < high. | P W | forth |
| `word` | `( c "text" -- a )` | ANS. The next text of the input up to the character c, as a counted string (see `parse-name`). | P W | forth |
| `wordlist` | `( -- wid )` | ANS. Makes a new, empty word list. | P W | forth |
| `write-line` | `( a n fh -- ior )` | ANS. Writes the text and a new line. | P - | forth |
| `XOR` | `( x1 x2 -- x3 )` | ANS. The bits set in only one of the two. | P W | forth |
| `{:` | `( x1 ... xn "names" -- )` | ANS. Local variables: `{: a b \| c -- :}` takes two cells from the stack, b the top, and c starts at 0. | P W | forth |

### Other

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `+field` | `( n1 n2 "name" -- n3 )` |  | P W | forth |
| `2+` | `( n -- n )` | Adds 2 to a number. | P W | lugforth |
| `2-` | `( n -- n )` | Subtracts 2 from a number. | P W | lugforth |
| `>float` | `( a n -- r true \| false )` | The standard text of a float (12.6.1.0558): [sign] digits [. digits0] or [sign] . digits, then an exponent that may be left out: e E d D, or a sign alone, then digits0. A text of blanks is 0; any other blank makes it no float. | P W | forth |
| `>name-length` | `( xt -- n )` | The length in bytes of the name of a definition. | - W |  |
| `[defined]` | `( "name" -- f )` | True when the next word is found in the dictionary. Mostly used with [if]: [defined] foo [if] ... [then]. As the standard has it, the flag is left on the stack in any state: in a definition it is for a [if] (or [ [defined] foo ] literal). | P W | forth |
| `[undefined]` | `( "name" -- f )` | True when the next word is not found in the dictionary: the reverse of [defined]. | P W | forth |
| `alpha` | `( a -- )` | Sets the opacity of the drawing color, 0 to 255 (after `color`, which resets it). | - W |  |
| `anew` | `( "name" -- )` | Like marker, but first forgets the word of that name and everything after it if it exists, so a file can be loaded again without piling up its words. | P W | lugforth |
| `apps` | `( -- )` | The layer of the programs loaded when called, `ed writhdeck gfx x11 visual asm lib-needs`... (vocabulary): `also apps` adds it. | P W | forth |
| `begin-structure` | `( "name" -- addr 0 )` |  | P W | forth |
| `black` | `( -- $rrggbb )` | The color black, $000000: `black color`. | - W |  |
| `blue` | `( -- $rrggbb )` | The color blue, $0000ff: `blue color`. | - W |  |
| `box` | `( x y w h -- )` | Fills a rectangle. At the web prompt it opens the drawing area first. | - W |  |
| `brown` | `( -- $rrggbb )` | The color brown, $804000: `brown color`. | - W |  |
| `CALL` | `( xt -- )` | Calls a foreign function through the FFI. Used by `sofunc`, `sysfunc` (POSIX) and `JSWORD:` (web). | - W |  |
| `cell-` | `( a -- a )` | The address of the previous cell: a minus the size of a cell (8 bytes). | P W | lugforth |
| `cfield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `circle` | `( cx cy r -- )` | Draws the outline of a circle. | - W |  |
| `cls` | `( -- )` | Clears the drawing area to black. | - W |  |
| `color` | `( $rrggbb -- )` | Sets the drawing color: `red color`, `$ff8000 color`. | - W |  |
| `colors` | `( -- )` | Web build: prints all 256 terminal colors, to see what `fg` and `bg` give. | - W |  |
| `console-colors` | `( fg bg -- )` | Sets the colors of the text and of the background of the console window or web page, as `SCREEN 7,4` on a Thomson TO7: 0 to 15 are colors of `ink`, another number is `$rrggbb`, -1 keeps a color. | - W |  |
| `cs-pick` | `( n -- )` |  | P W | forth |
| `cs-roll` | `( n -- )` |  | P W | forth |
| `cyan` | `( -- $rrggbb )` | The color cyan, $00ffff: `cyan color`. | - W |  |
| `d>` | `( d d -- f )` | True when the signed double d1 is greater than d2. | P W | lugforth |
| `default-key` | `( -- c )` | The standard input `key` of the platform, what `key` does by default. | P - | lugforth |
| `default-type` | `( a n -- )` | The standard output `type` of the platform, what `type` does by default. | P - | lugforth |
| `dffield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `disc` | `( cx cy r -- )` | Fills a disc. | - W |  |
| `dot` | `( x y -- )` | Draws a pixel. At the web prompt it opens the drawing area first. | - W |  |
| `ed` | `( "file" -- )` | The text editor written in Forth. See the manual. | P - | apps |
| `ed-arg` |  |  | P - | lugforth |
| `ed-arg-n` | `( -- n )` | Length of the file name kept in `ed-arg` (the name typed after `ed` or `writhdeck`). | P - | lugforth |
| `ed-go` |  |  | P - | lugforth |
| `ed-loaded` |  |  | P - | lugforth |
| `ed-src` |  |  | P - | lugforth |
| `ekey` | `( -- u )` |  | P W | forth |
| `ekey>char` | `( u -- u false \| ch true )` |  | P W | forth |
| `ekey?` | `( -- f )` |  | P W | forth |
| `emit?` | `( -- f )` |  | P W | forth |
| `end-structure` | `( addr n -- )` |  | P W | forth |
| `eval-copy` | `( a n -- )` | Evaluates the string a n after copying it to the heap, then restores the input source. Used for code kept as a string that evaluating would overwrite (the code of ed, writhdeck and the console window). | P - | lugforth |
| `field:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `fill32` | `( a n v )` | 4 bytes each: l!, not ! | - W |  |
| `form` | `( -- h w )` | The height and width of the terminal, in characters. | P - | lugforth |
| `forth-builtins` | `( -- )` | The vocabulary at the bottom of `forth`, holding the words defined in C. They are moved into `forth` when the system starts. | P W | forth |
| `forth-wordlist` |  |  | P W | forth |
| `frame` | `( x y w h -- )` | Draws the outline of a rectangle. | - W |  |
| `ftrunc` | `( r -- r' )` |  | P W | forth |
| `fvalue` | `( r "name" -- )` |  | P W | forth |
| `gfx` | `( -- )` | Lazy loaded drawing, keys and sound words for games (SDL2 on Linux, Windows and macOS; the framebuffer on the boards and DOS; the canvas on the web); then the vocabulary they are in. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-abc` | `( -- )` | Lazy loaded reader and player of tunes in ABC notation (the same as `sdl2-abc`). See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-font` | `( -- )` | Loads the font words: SDL2_ttf (TrueType) on Linux, Windows and macOS; on the boards and DOS the built-in 8x8 font of `gfx`. Old name `sdl2-ttf`. See `docs/en/07_GFX.md`. | P - | apps |
| `gfx-image` | `( -- )` | Loads the image words: SDL2_image (files) on Linux, Windows and macOS; on the boards, DOS and the web those of `gfx`. Old name `sdl2-image`. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-sound` | `( -- )` | Loads the sound and music file words: SDL2_mixer on Linux, Windows and macOS; on the boards, DOS and the web those of `gfx`. Old name `sdl2-mixer`. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-tic80` | `( -- )` | Lazy loaded words of the fantasy console TIC-80 (`CLS`, `PIX`, `RECT`, `CIRC`, `PRINT`, `BTN`...) in the vocabulary `tic80`, with the names and stack effects of `ports/tic80/api.h`; `tic80-run` calls `BOOT` and `TIC` at 60 frames a second. See `docs/en/07_GFX.md`. | P W | apps |
| `graphic` | `( -- )` | Loads `sdl2` and makes the drawing words (`line`, `box`, `color`, `cls`...) work at the prompt: in the console window under the text, on the web page in a drawing area above it. | - W |  |
| `gray` | `( -- $rrggbb )` | The color gray, $808080: `gray color`. | - W |  |
| `green` | `( -- $rrggbb )` | The color green, $00c000: `green color`. | - W |  |
| `gui-load` | `( -- )` | Compiles the code of the console window (`gui-src`) if it is not yet. | P - | lugforth |
| `gui-src` | `( -- a n )` | The source of the console window (`lugforth --gui`), a string compiled when the window is first opened. | P - | lugforth |
| `gui-ttf-src` | `( -- a n )` | The source of the TrueType font part of the console window, compiled only when a font is asked for. | P - | lugforth |
| `gui-tty?` | `( -- f )` | True when standard input is a terminal (then the window is not needed). | P - | lugforth |
| `help-en` | `( -- )` | `help` from the English manual, until the end of the session. | P - | apps |
| `help-fr` | `( -- )` | `help` from the French manual, until the end of the session. | P - | apps |
| `hline` | `( x y w -- )` | Draws a horizontal line of w pixels. | - W |  |
| `ink` | `( n -- )` | Sets the drawing color by number, 0 to 15 (0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6 cyan, 7 white...). | - W |  |
| `layers` | `( -- )` | Every vocabulary with its number of words; + : in the search order, or a layer that is on. | P W | forth |
| `layers-all` | `( -- )` | Every layer: forth finds every word. | P W | forth |
| `layers-base` | `( -- )` | No layer: forth holds the standard words only; also NAME adds one vocabulary. | P W | forth |
| `lib-again` | `( a n -- )` | the library redefined the word a n: run the new one, which parses the line itself | P - | apps |
| `lib-include` | `( a n -- )` | Includes the file a n of lib/ once (what `lib-needs` does with a parsed name): from a folder, else from the zip glued to lugforth (lugforth-full) or lugforth-lib.zip beside it. | P - | apps |
| `lib-needs` | `( "name" -- )` | Includes the file of lib/ once, as needs does, from any folder: `lib-needs httpd.fs`, `lib-needs pthreads.fs`. | P - | apps |
| `lib-path` | `( a n -- a2 n2 )` | The whole path of the file a n of lib/, the libraries that are not built in, from any folder: $LUGFORTH_LIB, beside lugforth, ../../lib (the source tree), ../share/lugforth/lib, ../data/lugforth/lib (Haiku), $LUGFORTH_EXAMPLES/../lib. Throws when it is nowhere. | P - | apps |
| `line` | `( x1 y1 x2 y2 -- )` | Draws a line in the current color. Typed at the web prompt before `graphic`, it opens the drawing area first. | - W |  |
| `lineto` | `( x y -- )` | A line from the end of the last `line`, `lineto` or `plot` to x y (gfx short words). See docs/en/09_GFX-words.md. | - W |  |
| `lug-turnkey` | `( "program" "name" [ "file" ... ] -- )` | Packs a program and the files its sources name into name.lug, with `--bin` also a copy of lugforth named name (lib/turnkey.fs, Linux): `lug-turnkey game.fs mygame levels/ --bin`. `--icon logo.png` gives the container its icon.png. | P - | apps |
| `lugforth` | `( -- )` | The layer of the extensions of Lugforth and uEforth (vocabulary): `also lugforth` adds it to the search order, `layers-all` turns every layer on. See the Layers section of the manual. | P W | forth |
| `lugforth-builtins` |  | The fork that holds the primitives of C that are not standard (`sp@ -rot >link`...), in the layer lugforth. | P W | lugforth |
| `magenta` | `( -- $rrggbb )` | The color magenta, $ff00ff: `magenta color`. | - W |  |
| `n>r` | `( i*x n -- )` |  | P W | forth |
| `name>compile` | `( nt -- x xt )` |  | P W | forth |
| `name>interpret` | `( nt -- xt )` |  | P W | forth |
| `noop` | `( -- )` | Does nothing. Handy as the default of a defer. | P W | lugforth |
| `not` | `( f -- f )` | Flag inversion (same as 0=): 0 gives -1 (true), any other value gives 0 (false). | P W | lugforth |
| `nr>` | `( -- i*x n )` |  | P W | forth |
| `ok` | `( -- )` | Prints the ` ok` after a line is interpreted. | P W | lugforth |
| `opengl` | `( -- )` | loads the 3D words (OpenGL ES 3.0, WebGL 2) and gfx | P W | apps |
| `orange` | `( -- $rrggbb )` | The color orange, $ff8000: `orange color`. | - W |  |
| `order-keep` | `( i*x xt -- j*x )` | Runs xt; after it, even after a throw, the search order and current are as before. | P - | lugforth |
| `order-restore` | `( buf -- )` | Gives back the search order and the current vocabulary of order-save, and frees its copy. | P - | lugforth |
| `order-save` | `( -- buf )` | Copies the search order and the current vocabulary to the heap. | P - | lugforth |
| `pager-off` | `( -- )` | Turns the pager off. | P - | lugforth |
| `pager-on` | `( -- )` | Stops the output at each screenful at the prompt (space, Enter or q). | P - | lugforth |
| `paint` | `( x y -- )` | Flood fill with the pen: the area of the color found at x y, up to any other color (gfx short words, common/flood.fs). See docs/en/09_GFX-words.md. | - W |  |
| `pink` | `( -- $rrggbb )` | The color pink, $ff80c0: `pink color`. | - W |  |
| `place` | `( a n dst -- )` | Copies the string a n to dst as a counted string: the length in the first byte, then the characters. | P W | lugforth |
| `plot` | `( x y -- )` | Alias of `dot` (gfx short words): draws one pixel, and `lineto` starts there. See docs/en/09_GFX-words.md. | - W |  |
| `posix` | `( -- )` | Vocabulary of the system calls and constants of Linux and macOS. | P - | lugforth |
| `purple` | `( -- $rrggbb )` | The color purple, $800080: `purple color`. | - W |  |
| `rand-seed` |  | The seed of random (a linear congruential generator). Change it to get another sequence: ms-ticks 1 or rand-seed ! | P W | lugforth |
| `random` | `( n -- r )` | JavaScript function of the web page. | P W | lugforth |
| `red` | `( -- $rrggbb )` | The color red, $ff0000: `red color`. | - W |  |
| `rgb` | `( r g b -- )` | Sets the drawing color from its three components, 0 to 255. | - W |  |
| `rgba` | `( r g b a -- )` | Same as `rgb`, with the alpha (opacity). | - W |  |
| `scan` | `( a n ch -- a n )` | Skips characters of the string a n until the first ch. Leaves the rest, starting at that character (n is 0 if ch is not found). | P W | lugforth |
| `sdl2` | `( -- )` | The first name of `gfx`: loads the same words, and once they are loaded selects their vocabulary. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-abc` | `( -- )` | Lazy loaded reader and player of tunes in ABC notation. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-image` | `( -- )` | Lazy loaded SDL2_image sprites. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-mixer` | `( -- )` | Lazy loaded SDL2_mixer sound, music and soundfont. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-ttf` | `( -- )` | Lazy loaded SDL2_ttf text. See `docs/en/07_GFX.md`. | P - | apps |
| `shell` | `( -- )` | The layer of the shell commands, `ls cd pwd cat cp mv rm mkdir rmdir touch dump-file` (vocabulary): `also shell` adds it. | P W | forth |
| `skip` | `( a n ch -- a n )` | Skips the leading characters ch of the string a n. Leaves the rest, starting at the first character that is not ch. | P W | lugforth |
| `sockets` | `( -- )` | Lazy loaded BSD sockets. | P - | lugforth |
| `spleen-b64` | `( -- a n )` | The glyphs of Spleen in base64: 27008 bytes once decoded (8x16, then 12x24, then 16x32). | P - | lugforth |
| `system` | `( a n -- )` | runs a shell command: the SYSTEM of Forth 2012 (its status is lost) | P - | forth |
| `termios` | `( -- )` | Vocabulary of terminal handling. | P - | lugforth |
| `tic80-loader` | `( -- )` | The vocabulary of what finds and loads the words and the cartridges of TIC-80 (`tic80-cart?`, `tic80-included`, `tic80-source`...): `also tic80-loader`. | P W | lugforth |
| `traverse-wordlist` | `( i*x xt wid -- j*x )` | Calls xt ( nt -- f ) on each word of wid, the newest first, while it gives true. The words of the kernel (the builtins of C) and the smudged ones are not in the walk. | P W | forth |
| `ud.` | `( ud -- )` | Prints an unsigned double number followed by a space. | P W | lugforth |
| `ui` | `( -- )` | Lazy loaded words for windows (the web version; Linux and Haiku after `make -C ports/iup`); then the vocabulary they are in. See `docs/en/10_UI.md`. | P W | apps |
| `web` | `( -- )` | Web build: the vocabulary of the words specific to the browser (the JS interpreter, `JSWORD:`...). | - W |  |
| `which` | `( "name" -- )` | The vocabularies that hold a word of this name, and how to reach those not searched. | P W | forth |
| `white` | `( -- $rrggbb )` | The color white, $ffffff: `white color`. | - W |  |
| `without` | `( "name" -- )` | Takes the layer name (lugforth, shell or apps) away from what `forth` finds; `layers-all` or `also name` brings it back. | P W | forth |
| `words-all` | `( -- )` | Like `words`, for every vocabulary where `forth` looks (the search order, then the layers that are on), each under its name. | P W | forth |
| `words-of` | `( "name" -- )` | Like `words`, for the layer or vocabulary of this name (`words-of lugforth`), whether it is searched or not; every vocabulary of that name. | P W | forth |
| `writhdeck` | `( "file" -- )` | The writing editor (port of WrithDeck) built on `ed`, with a file browser when called alone. See the manual. | P - | apps |
| `x11` | `( -- )` | Lazy loaded X11 bindings. | P - | apps |
| `yellow` | `( -- $rrggbb )` | The color yellow, $ffff00: `yellow color`. | - W |  |

## The `internals` vocabulary (Linux)

Words of the inner workings: the interpreter loop, the dictionary, system variables. Use `internals words`, or put `internals` in the search order with `also internals`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `#f+s` | `( r -- )` |  | P |
| `#places` | `( u -- u' )` | the digits after the point, and the point: u' is what is left | P |
| `$@` |  |  | P |
| `$copy` | `( a n -- a' n )` |  | P |
| `$place` | `( a n -- )` |  | P |
| `'argc` | `( -- a )` |  | P |
| `'argv` | `( -- a )` |  | P |
| `'boot` | `( -- a )` |  | P |
| `'boot-size` | `( -- a )` |  | P |
| `'builtins` |  |  | P |
| `'cold` | `( -- a )` | Address of the word that will be run on startup. | P |
| `'context` | `( -- a )` |  | P |
| `'heap` | `( -- a )` |  | P |
| `'heap-size` | `( -- a )` |  | P |
| `'heap-start` | `( -- a )` |  | P |
| `'latestxt` | `( -- a )` |  | P |
| `'ls-why` |  | a port may say why a folder cannot be read (no disk) | P |
| `'notfound` | `( -- a )` |  | P |
| `'runner` | `( -- a )` |  | P |
| `'see-builtin` |  | a port: ( xt -- ) says what a primitive is | P |
| `'see-does` |  | a port: ( xt -- f ) true when it has said what xt is | P |
| `'stack-cells` | `( -- a )` |  | P |
| `'SYS` |  |  | P |
| `'throw-handler` | `( -- a )` |  | P |
| `'throw-hook` |  |  | P |
| `'tib` | `( -- a )` |  | P |
| `'with-layers` |  |  | P |
| `(+LOOP)` |  |  | P |
| `(+to)` | `( xt -- )` |  | P |
| `(.where)` | `( -- )` |  | P |
| `(?DO)` |  |  | P |
| `(defined?)` | `( "name" -- xt\|0 )` | the xt of the next word, in any state | P |
| `(DO)` |  |  | P |
| `(evaluate)` | `( a n -- )` | evaluate, the block being loaded stays: see load | P |
| `(LOOP)` |  |  | P |
| `(search)` | `( a1 n1 a2 n2 a0 n0 -- a n f )` | Helper of `search`: looks for the string a2 n2 in a1 n1, starting at a0 n0. | P |
| `(to)` | `( xt -- )` |  | P |
| `(um*)` | `( a b lo hi ah -- lo hi )` | Helper of `um*`: one step of the unsigned multiplication of two cells into a double. | P |
| `)leaving` |  |  | P |
| `*emit` | `( n -- )` |  | P |
| `*key` | `( -- n )` |  | P |
| `+evaluate1` |  |  | P |
| `+TAB` |  | Constant, 32. | P |
| `--?` | `( a n -- )` |  | P |
| `-1` |  |  | P |
| `-TAB` |  | Constant, 64. | P |
| `.error` | `( n -- )` |  | P |
| `.where` | `( n -- )` | the words that were running at the throw n, the last one called first | P |
| `.why` | `( n -- )` |  | P |
| `/float` |  |  | P |
| `0` |  |  | P |
| `0BRANCH` |  | Primitive defined in C. | P |
| `1` |  |  | P |
| `10^n` | `( k -- u )` |  | P |
| `10^places` | `( -- u )` |  | P |
| `2^cell` | `( -- r )` |  | P |
| `2value-sample` |  |  | P |
| `:}?` | `( a n -- f )` |  | P |
| `<>locals` |  |  | P |
| `>digit` | `( ch -- n\|-1 )` |  | P |
| `>vocnext` | `( xt -- xt )` |  | P |
| `?arrow.` |  |  | P |
| `?echo` | `( n -- )` |  | P |
| `?ins.` | `( xt -- xt )` |  | P |
| `?room` |  |  | P |
| `?see-flags` |  |  | P |
| `?stack` |  |  | P |
| `?where` | `( -- )` |  | P |
| `@line` | `( n -- )` |  | P |
| `[SKIP]` |  |  | P |
| `[SKIP]'` |  |  | P |
| `ALITERAL` |  | Primitive defined in C. | P |
| `ARGS_MARK` |  | Constant, 128. | P |
| `arrow` |  |  | P |
| `autoexec` |  |  | P |
| `banner-hidden` |  |  | P |
| `block-data` |  |  | P |
| `block-dirty` |  |  | P |
| `boot-prompt` |  |  | P |
| `boot-set-title` |  |  | P |
| `BRANCH` |  | Primitive defined in C. | P |
| `builtin-xt?` | `( xt -- f )` | is it a primitive of the table of C | P |
| `BUILTIN_FORK` |  | Constant, 4. | P |
| `BUILTIN_MARK` |  | Constant, 8. | P |
| `c"buf` |  |  | P |
| `ca@` | `( a -- n )` |  | P |
| `CALL0` | `( fn -- n )` |  | P |
| `CALL1` | `( n fn -- n )` |  | P |
| `CALL10` | `( n n n n n n n n n n fn -- n )` |  | P |
| `CALL11` |  |  | P |
| `CALL12` |  |  | P |
| `CALL13` |  |  | P |
| `CALL14` |  |  | P |
| `CALL15` |  |  | P |
| `CALL2` | `( n n fn -- n )` |  | P |
| `CALL3` | `( n n n fn -- n )` |  | P |
| `CALL4` | `( n n n n fn -- n )` |  | P |
| `CALL5` | `( n n n n n fn -- n )` |  | P |
| `CALL6` | `( n n n n n n fn -- n )` |  | P |
| `CALL7` | `( n n n n n n n n fn -- n )` |  | P |
| `CALL8` |  |  | P |
| `CALL9` | `( n n n n n n n n n fn -- n )` |  | P |
| `CALLCODE` |  |  | P |
| `cand` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cases` |  |  | P |
| `cat-loop` | `( fh -- )` | Helper of `cat`: copies the open file fh to the terminal until its end. | P |
| `cb` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cell-base` | `( a -- a )` |  | P |
| `cell-mask` |  |  | P |
| `cell-shift` | `( a -- a )` |  | P |
| `cfirst` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `clobber` | `( a -- )` |  | P |
| `clobber-line` | `( a -- a' )` |  | P |
| `close-throw` | `( n ior -- )` | Throws the first error of the two (n from the work, ior from closing the file), else does nothing. | P |
| `cn` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `code-mark` | `( -- n )` |  | P |
| `code.` | `( n -- )` |  | P |
| `colon-holding?` | `( a xt -- f )` | is a inside the body of this colon definition | P |
| `common-default-use` |  |  | P |
| `count-lines` | `( a a' -- n )` | the number of the line that holds a', in a text that starts at a | P |
| `cremit` | `( ch -- )` |  | P |
| `crtype` | `( a n -- )` |  | P |
| `ctl-abort` | `( -- )` | an error left an unnamed word half built | P |
| `ctl-add` | `( delta xt -- )` |  | P |
| `ctl-buf` |  | the unnamed word is compiled here, so the dictionary is untouched | P |
| `ctl-compile` | `( xt -- )` | in the unnamed word: the structure word runs, and the depth follows | P |
| `ctl-delta` | `( xt -- delta -1 \| 0 )` | 2 starts a temporary word, 1 opens, -1 closes | P |
| `ctl-depth` |  | structures opened and not yet closed | P |
| `ctl-finish` | `( -- )` |  | P |
| `ctl-heap` |  | the real heap pointer, while the unnamed word is built in ctl-buf | P |
| `ctl-install` | `( -- )` | Asked before the others (the stack of recognizers is read from its bottom) | P |
| `ctl-latest` |  | the last dictionary entry before the unnamed word | P |
| `ctl-live?` | `( -- f )` | a temporary word is the one being compiled | P |
| `ctl-n` |  |  | P |
| `ctl-open` | `( xt -- )` | if, do... met outside a definition | P |
| `ctl-restore` | `( -- )` | back to the real dictionary | P |
| `ctl-size` |  | Constant, 8192. | P |
| `ctl-table` |  | pairs: xt, delta | P |
| `ctl-xt` |  | the unnamed word being compiled, 0 when none | P |
| `ctl:` | `( delta "name" -- )` |  | P |
| `cuniq` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `da` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dbuf` | `( -- a )` | Buffer of 80 characters where `ud>s` builds the digits. | P |
| `default-fprompt` |  |  | P |
| `default-prompt` |  |  | P |
| `default-remember-filename` |  |  | P |
| `definer` | `( a -- xt \| 0 )` | the colon definition that holds this address | P |
| `digit` | `( u -- c )` |  | P |
| `digit-at` | `( a n -- d -1 \| 0 )` |  | P |
| `digit-char` | `( n -- ch )` | The character of a digit 0 to 35: 0-9 then A-Z. | P |
| `dirent-type!` | `( dh ent -- ent )` | Internal: on Haiku, writes the type of a directory entry where `.d_type` reads it. | P |
| `dirname` | `( a n -- )` |  | P |
| `dl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dlit` | `( lo hi -- )` |  | P |
| `dn` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dnum?` | `( a n -- lo hi f )` |  | P |
| `do-local` | `( n -- )` | + cell: no return address of a colon word | P |
| `do-notfound` | `( a n -- )` |  | P |
| `DOCOL` |  | Primitive defined in C. | P |
| `DOCON` |  | Primitive defined in C. | P |
| `DOCREATE` |  | Primitive defined in C. | P |
| `DODOES` |  | Primitive defined in C. | P |
| `does-like?` | `( xt xt' -- f )` |  | P |
| `DOFLIT` | `( --- )` | Puts a float from the next cell onto float stack. | P |
| `DOLIT` |  | Primitive defined in C. | P |
| `DONEXT` |  | Primitive defined in C. | P |
| `DOSET` |  | Primitive defined in C. | P |
| `DOVAR` |  | Primitive defined in C. | P |
| `dpath` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dpos` | `( -- a )` | Variable: the position in `dbuf` of the digits being built. | P |
| `dprefix` | `( ch -- base \| 0 )` |  | P |
| `dump-line` | `( a -- a )` |  | P |
| `e'` | `( n -- )` |  | P |
| `e-add` | `( buf n i -- buf n' )` | the argument i and a blank, after the n bytes already there | P |
| `e-is-e?` | `( i -- f )` |  | P |
| `e-line` | `( from -- a n next )` | the arguments from there up to the next -e, one line of Forth | P |
| `e-run` | `( -- )` | lugforth -e words... [-e words...]: each -e starts a line, run in order | P |
| `ea` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `eat-till-cr` |  |  | P |
| `edit-accept` | `( -- )` | Deferred word: the line input used by the prompt. Set to `accept` by default, to the line editor when it is loaded. | P |
| `el` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `en` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `ends/` | `( a n -- f )` |  | P |
| `eol-char` |  |  | P |
| `ep` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `errno` | `( -- err )` | -- ESP32 only as of v7.0.7.2 | P |
| `error-line` |  | where the file being read failed, see evaluate-lines | P |
| `error-said?` | `( n -- f )` | abort says nothing, abort" ?stack and notfound have already spoken | P |
| `error-text` | `( n -- a n \| 0 0 )` |  | P |
| `error-told` |  | include has already explained the -38 it throws | P |
| `evaluate&fill` |  |  | P |
| `evaluate-buffer` |  |  | P |
| `evaluate-lines` | `( a n fh -- )` | the text a n, one line at a time: SOURCE is the line being read | P |
| `EVALUATE1` | `( -- )` | Primitive defined in C. | P |
| `explain-throw` |  |  | P |
| `f*10^` | `( n -- )` | in steps past 10^30, where 10^n alone could overflow | P |
| `f10^` | `( n -- )` | 10 to the power n, read as the text 1En: the nearest float | P |
| `f>s-near` | `( r -- n )` | to the nearest integer | P |
| `fault-trace` |  |  | P |
| `fbuf` |  |  | P |
| `fbuf#` |  |  | P |
| `fbuf-c` | `( i -- c )` |  | P |
| `fdir` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fexp10` | `( r -- r' n )` | r' from 1 up to 10; the power of ten in one step, not one digit at a time | P |
| `fexponent` | `( r -- n )` |  | P |
| `file-end` |  |  | P |
| `fill32` | `( a n v )` | 4 bytes each: l!, not ! | P |
| `first-lines` | `( a n -- )` | the first lines of a text, and how many there are | P |
| `fl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fl-bit` | `( x y -- a mask )` |  | P |
| `fl-fill` | `( lx rx y -- )` | a run of row y, then the rows above and below | P |
| `fl-h` |  |  | P |
| `fl-left` | `( x y -- lx )` |  | P |
| `fl-mark` | `( x y -- )` |  | P |
| `fl-max` |  | Constant, 16384. | P |
| `fl-ok?` | `( x y -- f )` | not filled yet, and of the color found at the start | P |
| `fl-pop` | `( -- x y )` |  | P |
| `fl-push` | `( x y -- )` |  | P |
| `fl-right` | `( x y -- rx )` |  | P |
| `fl-row` | `( lx rx y -- )` | the start of each run to fill on row y, between lx and rx | P |
| `fl-run` | `( x y -- )` | the whole run around x on row y | P |
| `fl-seen` |  |  | P |
| `fl-sp` |  |  | P |
| `fl-stack` |  |  | P |
| `fl-step` | `( x y -- )` |  | P |
| `fl-target` |  |  | P |
| `fl-w` |  |  | P |
| `float-digits` |  |  | P |
| `flood-fill` | `( x y w h -- )` | the area of the color at x y, inside w h, through flood-get and flood-span | P |
| `flood-get` | `( x y -- $rrggbb )` | Deferred: how `flood-fill` reads a pixel (each sdl2.fs points it at its own reading before `paint`). | P |
| `flood-span` | `( x y w -- )` | Deferred: how `flood-fill` fills a run of w pixels (`hline` in each sdl2.fs). | P |
| `fmarker` | `( -- i )` | where the exponent starts (e E d D or a sign past the first char), else the length | P |
| `fmode` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fname` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fork-size` | `( voc -- n )` | the primitives of C that are in this vocabulary | P |
| `free.` | `( nf nu -- )` |  | P |
| `fvalue-sample` |  |  | P |
| `f~a` |  |  | P |
| `f~b` |  |  | P |
| `f~c` |  |  | P |
| `grow-blocks` | `( n -- )` |  | P |
| `gui-folder` |  |  | P |
| `gui-folder!` | `( f -- )` |  | P |
| `gui-folder@` | `( -- f )` |  | P |
| `gui-open` | `( -- )` | Opens the console window (`--gui`): loads its code and runs `console`. | P |
| `gui-restore` | `( -- )` | Puts the search order back as the interpreter had it before the console window. | P |
| `gui-start` | `( -- )` | Starts the console window at boot for `lugforth --gui`; prints a message and ends when the build has no window (lugforth-mini). | P |
| `ha` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `handler` |  |  | P |
| `heap-mark` | `( -- a )` |  | P |
| `help-for` |  | what help shows for a name: the manual, where there is one (ports/posix/help.fs) | P |
| `help-lang` | `( -- n )` | Internal: the language that `help-fr` (1) or `help-en` (2) chose, 0 for that of the system. | P |
| `help-load` | `( a n -- )` | lib/help.fs puts its own word in help-for | P |
| `hist` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-add` | `( a n -- )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-avail` | `( -- n )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-i` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-max` |  | Constant, 64. | P |
| `hist-n` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-save` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-slot` | `( k -- a )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist@` | `( k -- a n )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `host-const` | `( a n -- a \| 0 )` | Internal: the address of the value of that name in the C table of the system (ports/posix/host.h), or 0. | P |
| `host-haiku?` | `( -- f )` | Internal: true when the C program was built for Haiku (read by `on-haiku?`). | P |
| `host-mac?` | `( -- f )` | Internal: true when the C program was built for macOS (read by `on-mac?`). | P |
| `icr` |  |  | P |
| `image-head` |  |  | P |
| `image-ok?` | `( a n -- f )` | the image was saved where the code is now | P |
| `immediate?` | `( xt -- f )` |  | P |
| `IMMEDIATE_MARK` |  | Constant, 1. | P |
| `in-voc?` | `( xt voc -- f )` | is this word in the list of that vocabulary | P |
| `iname=` | `( a n b m -- f )` | the same name, case ignored | P |
| `include+` |  |  | P |
| `include-fid` | `( fh -- )` |  | P |
| `included-files` |  |  | P |
| `indent` |  |  | P |
| `indent+!` | `( n -- )` |  | P |
| `input-buffer` |  |  | P |
| `input-limit` |  | Constant, 200. | P |
| `int-max` | `( -- r )` |  | P |
| `internal?` | `( xt -- f )` | the words of the interpreter itself, of no use to the reader | P |
| `internalized` |  |  | P |
| `internals-builtins` |  |  | P |
| `interpret0` |  |  | P |
| `iz-bb` |  |  | P |
| `iz-bc` |  |  | P |
| `iz-bits` | `( n -- v )` | n bits, the first one is the lowest | P |
| `iz-code` |  |  | P |
| `iz-codes` | `( -- )` | the symbols of a block, with the tables iz-lc and iz-dc | P |
| `iz-construct` | `( h lens n -- )` | the table h of the n code lengths (cells) at lens | P |
| `iz-dbase` |  |  | P |
| `iz-dc` |  |  | P |
| `iz-decode` | `( h -- sym )` | a table: 16 counts, then the symbols in code order | P |
| `iz-dext` |  |  | P |
| `iz-distc` |  |  | P |
| `iz-dynamic` | `( -- )` |  | P |
| `iz-fill` | `( v a b -- )` |  | P |
| `iz-first` |  |  | P |
| `iz-fixed` | `( -- )` |  | P |
| `iz-h` |  |  | P |
| `iz-hcl` |  |  | P |
| `iz-i` |  |  | P |
| `iz-idx` |  |  | P |
| `iz-in` |  |  | P |
| `iz-lbase` |  |  | P |
| `iz-lc` |  |  | P |
| `iz-len` |  |  | P |
| `iz-lenc` |  | ---- inflate (RFC 1951, after puff.c by Mark Adler): a zip made by zip(1) is deflated | P |
| `iz-lens` |  |  | P |
| `iz-lext` |  |  | P |
| `iz-ls` |  |  | P |
| `iz-n` |  |  | P |
| `iz-nc` |  |  | P |
| `iz-nd` |  |  | P |
| `iz-nl` |  |  | P |
| `iz-offs` |  |  | P |
| `iz-order` |  |  | P |
| `iz-out` |  |  | P |
| `iz-rep` | `( len rep -- )` |  | P |
| `iz-run` | `( src dst -- )` | inflates the deflate data at src to dst | P |
| `iz-stored` | `( -- )` |  | P |
| `iz-tables` | `( n m -- )` | the lengths are in iz-lens: n for the symbols, then m for the distances | P |
| `known-xt?` | `( x -- f )` | True when x is the xt of a word: of a vocabulary, or a builtin of C. | P |
| `la` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `last-vocabulary` |  |  | P |
| `lay-apps` | `( -- wid )` |  | P |
| `lay-bare` |  | true when lugforth starts with no program (no file, no -e): set by the autoboot of the port | P |
| `lay-boot` | `( -- )` |  | P |
| `lay-boot-head` |  |  | P |
| `lay-boot0` |  |  | P |
| `lay-child?` | `( xt wid -- f )` | wid 0: a root | P |
| `lay-column` |  | width used on a line of 'layers' | P |
| `lay-count` |  |  | P |
| `lay-find` | `( a n -- xt \| 0 )` | the newest word named a n in the list of forth itself | P |
| `lay-forth` | `( -- wid )` |  | P |
| `lay-help0` |  |  | P |
| `lay-in-order?` | `( wid -- f )` |  | P |
| `lay-info0` |  |  | P |
| `lay-kid` | `( xt wid -- xt \| 0 )` | from xt on, the first vocabulary that is a child of wid | P |
| `lay-layer?` | `( xt -- f )` |  | P |
| `lay-length` |  | length of the word being named | P |
| `lay-link` | `( mask -- )` | forth goes on into the layers of the mask, in this order | P |
| `lay-lugforth` | `( -- wid )` |  | P |
| `lay-mask` |  | the layers of a state that is not layers-all: 1 lugforth, 2 shell, 4 apps | P |
| `lay-more` |  | for each depth: does another child follow | P |
| `lay-move` | `( a n -- )` | every word a n of forth goes to the current vocabulary, | P |
| `lay-name=` | `( a n b m -- f )` |  | P |
| `lay-names` | `( a n wid -- )` |  | P |
| `lay-now` | `( -- mask )` |  | P |
| `lay-others` | `( -- count total )` | the vocabularies that are not layers, as a tree | P |
| `lay-parent` | `( xt -- wid \| 0 )` | the vocabulary its list goes on into, 0 if sealed | P |
| `lay-root?` | `( wid -- f )` | no parent of its own: sealed, or going on into forth or a layer | P |
| `lay-row` | `( xt d -- )` | one line of the tree: + \|   \|-- name   count | P |
| `lay-say` | `( a m wid -- )` | names the word if this build has it; a full line goes on below, under the first name | P |
| `lay-set` | `( mask -- )` |  | P |
| `lay-shell` | `( -- wid )` |  | P |
| `lay-start-mask` |  | a bare lugforth: forth, shell and apps | P |
| `lay-tail` | `( wid -- a )` | the link that ends the list of this vocabulary | P |
| `lay-token` |  |  | P |
| `lay-total` |  |  | P |
| `lay-tree` | `( wid d -- )` | the children of wid, each followed by its own | P |
| `lay-unlink` | `( xt -- )` | takes xt out of the list of forth | P |
| `lay-upper` | `( c -- c )` |  | P |
| `lay-with` | `( i*x xt -- j*x )` |  | P |
| `lay.` | `( wid a n bit -- count )` | one line of layers | P |
| `layers-of` |  |  | P |
| `layers-on` |  | -1: every layer (layers-all); 0: the layers of lay-mask; 1: every layer, for a file or a loader | P |
| `layer{` | `( "name..." "}layer" -- )` | a name absent from this build is skipped | P |
| `lc` | `( ch -- ch' )` |  | P |
| `le-accept` | `( a n -- n )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-back` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-bs` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-c0` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cand` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-end` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-eol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-screen` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cmp` | `( p q -- -1\|0\|1 )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-collect` | `( -- )` | send each candidate to sink | P |
| `le-cols` | `( from to -- n )` | the letters, so the columns, between two positions of the line | P |
| `le-common` | `( a n -- c )` | length in common with cand | P |
| `le-complete` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-complete1` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cont?` | `( p -- f )` | the byte at p goes on a letter of several bytes (UTF-8) | P |
| `le-cr` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-del` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-down` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-dpath` | `( a n -- )` | the directory typed, ~ expanded, "." when empty | P |
| `le-each` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-emit` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-end` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-entry` | `( ent -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-esc[` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-escape` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-filectx?` | `( a n -- f )` | a word that takes a file name | P |
| `le-files` | `( dir-a dir-n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-final` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-fix` | `( cols -- )` | text ending at the end of a row: the cursor goes to the next one | P |
| `le-fold` | `( c -- c' )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-force` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-forward` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-getenv` |  | C function `getenv`, 1 argument. | P |
| `le-goto` | `( p -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-hidden?` | `( a n -- f )` | a dot file, not wanted unless the typed name starts with a dot | P |
| `le-home` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-ieq` | `( a b n -- f )` | same text, ignoring case | P |
| `le-ins` | `( xt -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-insert` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-insert-str` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-is?` | `( a n b m -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-key` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-kill-bol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-kill-eol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-lc` | `( c -- c' )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-left` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-line` | `( -- a n )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-list` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-match?` | `( a n -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-move` | `( from to -- )` | the cursor, from a column of the line to another | P |
| `le-n.` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-name` | `( a n -- )` | a name of the folder, fdir says whether it is a folder itself | P |
| `le-next` | `( -- p )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-pathy?` | `( -- f )` | looks like a path: starts with . or ~, or has a / | P |
| `le-place` |  | Lines longer than a row: a console that knows its width and where the line starts puts the xt of ( -- cols col ) in le-place; the cursor then goes up and down the rows. | P |
| `le-pool` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-prev` | `( -- p )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-prevword` | `( -- a n )` | the word before it | P |
| `le-print` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-quoter?` | `( a n -- f )` | s" z" r\| r~ | P |
| `le-reading` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-redraw` | `( oldcols -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-right` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-rows` | `( n c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-set` | `( a n -- )` | replace the whole line | P |
| `le-sort` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-space` |  | a space after a completed word; if one follows already, step over it | P |
| `le-split` | `( -- dir-a dir-n )` | the word is dir/name: pa pl get the name | P |
| `le-start` | `( -- )` | at the prompt: the width of the rows, the column of the line | P |
| `le-tty?` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-type` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-uc` | `( c -- C )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-up` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-upper?` | `( a n -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-vins` | `( voc -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-virtual` | `( dh -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-virtual?` | `( dh -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-wid` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-word-cb` | `( xt -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-wstart` | `( -- n )` | start of the word before the cursor | P |
| `leaving` |  |  | P |
| `leaving(` |  |  | P |
| `leaving,` |  |  | P |
| `lf` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lib+` | `( a n -- )` | adds to the path being made, always zero terminated | P |
| `lib-abs` |  |  | P |
| `lib-at?` | `( a n b m -- f )` | the name in the folder a n followed by b m: does it open? | P |
| `lib-buf` |  |  | P |
| `lib-buf#` |  |  | P |
| `lib-chmod` |  | C function `chmod`, 2 arguments. | P |
| `lib-current` |  |  | P |
| `lib-dot?` | `( a n -- f )` |  | P |
| `lib-env` | `( z -- a n )` | a variable of the environment, 0 0 when it is not set | P |
| `lib-exe` |  | the whole name of lugforth: a n | P |
| `lib-exe-dir` | `( -- a n )` | the folder of the running lugforth, with its last /, or 0 0 | P |
| `lib-find` | `( -- f )` | the name in each folder, in the order above, until one opens | P |
| `lib-found` | `( -- a n )` | the file lib-find opened, as an absolute path: a relative one would be read from the folder of the including file | P |
| `lib-getenv` |  | C function `getenv`, 1 argument. | P |
| `lib-load` | `( -- )` |  | P |
| `lib-missing` | `( -- )` |  | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | the file name of a shared library on this system | P |
| `lib-on-path` | `( a n -- a2 n2 )` | the folder of PATH that holds the command a n, or 0 0 | P |
| `lib-order` |  |  | P |
| `lib-pkg-root` | `( -- a n )` | $LUGFORTH_PKG, else the folder of data of the user; 0 characters with no HOME | P |
| `lib-pkg?` | `( -- f )` | lib-wanted is NAME.fs, and the package NAME is there: its path is in lib-buf | P |
| `lib-realpath` |  | C function `realpath`, 2 arguments. | P |
| `lib-root` |  | ---- the packages of the user (lib/pkg.fs): packages/NAME/NAME.fs in lib-pkg-root | P |
| `lib-seen` |  | the names already run from a zip (a file goes through required) | P |
| `lib-seen#` |  |  | P |
| `lib-seen+` | `( -- )` |  | P |
| `lib-seen?` | `( -- f )` |  | P |
| `lib-self` |  |  | P |
| `lib-system` |  | C function `system`, 1 argument. | P |
| `lib-wanted` |  |  | P |
| `lib-zip` | `( -- a n )` | lib-wanted from the zip glued to lugforth, else from lugforth-lib.zip | P |
| `line-end` | `( a -- a' )` | after the last character that is not blank | P |
| `line-pos` |  |  | P |
| `line-width` |  |  | P |
| `loader-text?` | `( a -- f )` | A loader keeps its source as a string and gives it to evaluate: a address, n length, then evaluate or ['] evaluate. a points at the first literal. | P |
| `LOCAL!` |  |  | P |
| `LOCAL+!` |  |  | P |
| `local-op` |  |  | P |
| `LOCAL@` |  |  | P |
| `locals-area` |  |  | P |
| `locals-capacity` |  | Constant, 1280. | P |
| `locals-gap` |  |  | P |
| `locals-here` |  |  | P |
| `LONG-SIZE` |  |  | P |
| `lowc` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lp` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lp-a` |  |  | P |
| `lp-cut` | `( -- k )` | the length of the first folder of what is left of PATH | P |
| `lp-n` |  |  | P |
| `lp-p` |  |  | P |
| `lp-p#` |  |  | P |
| `lq` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `ls-loop` | `( dh -- )` | Helper of `ls`: prints the entries of the open directory dh. | P |
| `lug-del` | `( e en c cn -- f )` | takes the entry out of the container: true when it was there | P |
| `lug-get` | `( c cn e en -- a n f )` | the bytes of the entry in a buffer of its own (one more byte after them), true when it is there | P |
| `lug-included` | `( a n -- )` | a project container: its main.fs runs, the other files are name.lug/x.fs | P |
| `lug-list` | `( c cn d dn -- a n f )` |  | P |
| `lug-main` |  |  | P |
| `lug-put` | `( d dn  e en  c cn -- )` | the text d dn becomes the entry e en of the container c cn | P |
| `lug?` | `( a n -- f )` | the name ends with .lug or .zip | P |
| `lup` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `m-neg` |  |  | P |
| `m-rem` |  |  | P |
| `m-t0` |  |  | P |
| `m-t1` |  |  | P |
| `m-t2` |  |  | P |
| `mark-bare` | `( f -- )` | a boot with no layers | P |
| `mem=` | `( a a n -- f )` |  | P |
| `name=` | `( a1 n1 a2 n2 -- f )` | the names of a substitution: the case does not count, as for the words | P |
| `nest-depth` |  |  | P |
| `node-at` |  |  | P |
| `node-name` | `( node -- a n )` |  | P |
| `node-text` | `( node -- a n )` |  | P |
| `NONAMED` |  | Constant, 16. | P |
| `nonvoc?` | `( xt -- f )` |  | P |
| `NOP` |  | Primitive defined in C. | P |
| `note-throw` | `( n -- )` |  | P |
| `notfound` | `( a n n -- )` |  | P |
| `nr-ret` |  |  | P |
| `onlines` | `( xt -- xt )` |  | P |
| `opcode-as` | `( "op" "name" -- )` | A port with tier 2 opcodes has DO ?DO LOOP +LOOP in C: opcode-as (DO) DO gives the Forth DO the code field of the opcode, as BEGIN and IF are made above, so it stays the one word that see and utils.fs mark. Without them, on the web, the Forth versions run. | P |
| `opcode-of` | `( xt -- xt' \| 0 )` | The builtin of C whose code field a word of the dictionary has, made by opcode-as as DO from (DO), or by create as BEGIN from NOP: 0 if none. | P |
| `opcode-source` |  |  | P |
| `open-blocks` | `( a n -- )` | Open a file as the block file | P |
| `own-arg-insert` |  |  | P |
| `own-arg-remove` |  |  | P |
| `own-arg?` | `( i a n -- f )` |  | P |
| `own-at` | `( -- i )` |  | P |
| `own-base` | `( -- a n )` |  | P |
| `own-dir#` |  |  | P |
| `own-exe` | `( a n -- a n2 )` | without its .exe | P |
| `own-load?` | `( i -- f )` | the container goes in at the argument i | P |
| `own-lower` | `( c -- c )` |  | P |
| `own-lug` |  |  | P |
| `own-lug#` |  |  | P |
| `own-lug-check` | `( -- )` |  | P |
| `own-path!` | `( -- f )` | own-lug gets the folder and the name of the binary, with .lug | P |
| `own-plain?` | `( -- f )` |  | P |
| `own-same?` |  |  | P |
| `pa` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `park-code` | `( -- a )` |  | P |
| `park-forth` | `( -- a )` |  | P |
| `park-heap` | `( -- a )` |  | P |
| `parse-quote` | `( -- a n )` |  | P |
| `path-join` | `( a a# b b# -- a n )` |  | P |
| `pg-active?` | `( -- f )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-emit` | `( c -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-enabled` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-esc[` | `( -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-f` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-height` | `( -- rows )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-install` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-k` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-key` | `( -- c )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-key?` | `( -- f )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-limit` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-lines` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-key` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-key?` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-prompt` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-type` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-pause` | `( -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-prompt` | `( -- )` | the screen height, asked once per prompt | P |
| `pg-raw` | `( a n -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-scan` | `( a n -- k f )` | k characters up to and including the first newline, f: found | P |
| `pg-type` | `( a n -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-wait` | `( -- c )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pl` | `( a n -- )` | Prints the text a n on the next row of the outline in writhdeck. | P |
| `places` | `( -- n )` |  | P |
| `places-max` |  |  | P |
| `pm-start` |  |  | P |
| `pool` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-cnt` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-max` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-ptr` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-size` |  | Constant, 8192. | P |
| `pool-used` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool@` | `( p -- a n )` | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `postponed?` | `( a -- f )` | What postpone compiles for a word that is not immediate: the xt as a literal, then , | P |
| `prog-lug!` | `( a n -- )` | the container the program comes from, x.lug or x.lug/prog.fs, kept as a whole path: the libraries are looked for in its lib/ too (ports/posix/lib_path.fs, ports/windows/windows_sdl2.fs) | P |
| `r-copy` | `( -- a )` | Variable: set at the end of the boot, from then `r"`, `r\|` and `r~` copy their text as `s"` does. | P |
| `r-lit` | `( a n -- a n \| )` |  | P |
| `raw-included` | `( a n -- )` |  | P |
| `raw-ok` |  |  | P |
| `raw.s` |  |  | P |
| `rawf.s` |  |  | P |
| `rec-ctl` | `( a n -- xt rectype \| rectype-none )` |  | P |
| `RECTYPE-CTL` |  |  | P |
| `refill-file` | `( -- f )` | the next line of the file is the input: false at the end of the file | P |
| `refill-keys` |  |  | P |
| `remember-filename` | `( -- a n )` | Deferred word specifying the platform specific default snapshot filename. | P |
| `rep-digits` | `( k -- N )` | r rounded to k digits, as an integer; rep-e set right | P |
| `rep-e` |  |  | P |
| `rep-text` | `( a u a' n' -- )` |  | P |
| `restore-name` | `( a n -- )` | Restore a snapshot from a file. | P |
| `rethrow` | `( n -- )` | pass on what catch gave: the words noted by the first throw stay | P |
| `return-word` | `( x -- xt \| 0 )` | the word that x returns to; the return stack holds loop counters too | P |
| `rounds-to-10?` | `( r -- f )` |  | P |
| `run-lines` |  |  | P |
| `S>FLOAT?` |  |  | P |
| `S>NUMBER?` | `( a n -- n f \| 0 )` |  | P |
| `s\buf` |  |  | P |
| `s\c` | `( ch -- )` |  | P |
| `s\esc` | `( ch -- )` |  | P |
| `s\hex` | `( -- n )` |  | P |
| `s\len` |  |  | P |
| `s\next` | `( -- ch \| -1 )` |  | P |
| `s\parse` | `( "ccc<quote>" -- a n )` |  | P |
| `save-name` | `( a n -- )` | Save a snapshot if the current vocabulary to a file. | P |
| `saved-order` |  |  | P |
| `saving-base` |  |  | P |
| `say-builtin` | `( xt -- )` |  | P |
| `scope` |  |  | P |
| `scope-clear` |  |  | P |
| `scope-create` | `( a n -- )` |  | P |
| `scope-depth` |  |  | P |
| `scope-exit` |  |  | P |
| `script-included` | `( a n -- )` | Runs the file given on the command line: `included`, or `tic80-included` for a cartridge of TIC-80. | P |
| `see-all` |  |  | P |
| `see-cfunction` | `( xt -- f )` | The data of such a word: the address of the function, then call0 to call15. | P |
| `see-code` | `( a end -- )` |  | P |
| `see-does` | `( xt -- )` |  | P |
| `see-loop` |  |  | P |
| `see-one` | `( xt -- xt+1 )` |  | P |
| `see-primitive` | `( xt -- )` |  | P |
| `see-vocabulary` | `( voc )` |  | P |
| `see-xt` | `( xt -- )` |  | P |
| `see.` | `( xt -- )` |  | P |
| `setup-saving-base` |  |  | P |
| `sh-a` |  | True when a word of the list, from head up to stop, is named a n: a newer word hides it. | P |
| `sh-n` |  |  | P |
| `shadowed?` | `( a n stop head -- f )` |  | P |
| `sink` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `size-all` |  |  | P |
| `size-vocabulary` | `( voc )` |  | P |
| `sj` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `sk` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `skip-:}` | `( "... :}" -- )` |  | P |
| `SMUDGE` |  | Constant, 2. | P |
| `sofunc-code` |  |  | P |
| `sourcedirname` | `( -- a n )` |  | P |
| `sourcefilename` | `( -- a n )` |  | P |
| `sourcefilename!` | `( a n -- )` |  | P |
| `sourcefilename#` |  |  | P |
| `sourcefilename&` |  |  | P |
| `sp-limit` |  |  | P |
| `src-fid` |  |  | P |
| `src-ref` | `( -- a )` | Variable: set when a string literal points into the text being read (see `include-file`). | P |
| `starts../` | `( a n -- f )` |  | P |
| `starts./` | `( a n -- f )` |  | P |
| `sub-c` | `( ch -- )` |  | P |
| `sub-cap` |  |  | P |
| `sub-count` |  |  | P |
| `sub-dst` |  |  | P |
| `sub-len` |  |  | P |
| `sub-over` |  |  | P |
| `sub-pct` | `( a n -- a' n' )` | a is on a % | P |
| `sub-s` | `( a n -- )` |  | P |
| `subst-find` | `( a n -- node \| 0 )` |  | P |
| `subst-run` | `( a1 n1 a2 n2 -- a2 n3 n4 )` |  | P |
| `substitutions` |  |  | P |
| `text-lines` |  | Constant, 12. | P |
| `thrown` | `( -- a )` | Variable: the last value passed to `throw`, kept for the prompt. | P |
| `tib-setup` |  |  | P |
| `trace,` | `( x -- )` |  | P |
| `trace-max` |  | TRACE_MAX of faults.h | P |
| `u>f` | `( u -- r )` |  | P |
| `ud/base` | `( lo hi -- rem lo hi )` | divide by the current base | P |
| `ud>s` | `( lo hi -- a n )` | Converts an unsigned double to a string in the current base, in a buffer of 80 characters. | P |
| `up-char` | `( c -- c )` |  | P |
| `upc` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `use?!` |  |  | P |
| `value-bind` | `( xt-val xt )` |  | P |
| `vfs-abs` | `( a n -- a2 n2 )` |  | P |
| `vfs-abs-cwd` | `( a n -- a2 n2 )` | a relative path while the current folder is in a container: made whole | P |
| `vfs-absolute?` | `( a n -- f )` |  | P |
| `vfs-backslash` |  | separates too, and C: begins an absolute path ) | P |
| `vfs-bb` |  |  | P |
| `vfs-blk` |  |  | P |
| `vfs-bs-a` |  |  | P |
| `vfs-bs-b` |  |  | P |
| `vfs-bs-flip` |  |  | P |
| `vfs-bs-turn` | `( a n -- )` |  | P |
| `vfs-buf` | `( r -- a )` |  | P |
| `vfs-cap` | `( r -- a )` |  | P |
| `vfs-cd` | `( a n -- )` |  | P |
| `vfs-close` | `( r -- ior )` |  | P |
| `vfs-close-dir` | `( dh -- ior )` |  | P |
| `vfs-close-file` | `( fh -- ior )` |  | P |
| `vfs-closedir` | `( dh -- n )` |  | P |
| `vfs-closedir-virtual` | `( r -- )` |  | P |
| `vfs-cn` | `( r -- a )` |  | P |
| `vfs-comp-end` | `( -- j )` |  | P |
| `vfs-component` | `( a n -- )` |  | P |
| `vfs-copy-fids` | `( from to -- ior )` |  | P |
| `vfs-create` | `( c cn e en -- fh ior )` |  | P |
| `vfs-create-file` | `( a n fam -- fh ior )` |  | P |
| `vfs-cwd` |  | the current folder inside a container (cd name.lug): a relative path is then made whole before it is used | P |
| `vfs-cwd#` |  |  | P |
| `vfs-data` |  | Folders of a container where a file only read is looked for when the disk has none of that relative name: the main.fs that lug-turnkey writes names them (two at most), so that the data of a program packed with it is found. None, the usual case: nothing is looked for. Writes go to the disk as before. | P |
| `vfs-data#` |  |  | P |
| `vfs-data-at` | `( i -- a )` |  | P |
| `vfs-data-in` |  |  | P |
| `vfs-data-n` |  |  | P |
| `vfs-data-set` |  |  | P |
| `vfs-del` |  |  | P |
| `vfs-delete-file` | `( a n -- ior )` |  | P |
| `vfs-dir-slash` |  |  | P |
| `vfs-dir?` | `( dh -- f )` |  | P |
| `vfs-dirs` |  | folders: open-dir on name.lug or name.lug/folder lists the entries one level down (and . and ..) cells of a folder handle: 0 next, 1 the names (one per line), 2 their size, 3 the place of the next one, 4 the last one was a folder | P |
| `vfs-dn` |  |  | P |
| `vfs-drive?` | `( a n -- f )` | C: alone, on Windows | P |
| `vfs-en` | `( r -- a )` |  | P |
| `vfs-ext?` | `( a -- f )` | the four characters at a are .lug or .zip, in any case | P |
| `vfs-f` |  |  | P |
| `vfs-file-position` | `( fh -- ud ior )` |  | P |
| `vfs-file-size` | `( fh -- ud ior )` |  | P |
| `vfs-fill` | `( r -- )` |  | P |
| `vfs-flags` | `( r -- a )` |  | P |
| `vfs-flip` |  |  | P |
| `vfs-flush` | `( r -- ior )` |  | P |
| `vfs-flush-file` | `( fh -- ior )` |  | P |
| `vfs-get` |  |  | P |
| `vfs-grow` | `( want r -- )` | the buffer gets want bytes | P |
| `vfs-has\` | `( a n -- f )` |  | P |
| `vfs-head` |  | an open file: a record, which is its handle cells: 0 next, 1 buffer, 2 size, 3 capacity, 4 position, 5 flags (1 may write, 2 changed), 6 names, 7 length of the container name, 8 of the entry name | P |
| `vfs-here` | `( -- a n )` | the current folder of the system | P |
| `vfs-i` |  |  | P |
| `vfs-in?` | `( a n -- f )` |  | P |
| `vfs-j` |  |  | P |
| `vfs-jn` |  |  | P |
| `vfs-join` | `( a n b bn -- a2 n2 )` | the path a n under the folder b bn, whole and normal | P |
| `vfs-keep` | `( a n -- a2 n2 )` | a copy that two calls in a row do not overwrite | P |
| `vfs-last-dir?` | `( dh -- f )` | the last name read-dir gave is a folder | P |
| `vfs-list` |  |  | P |
| `vfs-lug?` | `( a n -- f )` |  | P |
| `vfs-mkdir` | `( a n -- )` |  | P |
| `vfs-names` | `( r -- a )` |  | P |
| `vfs-new` | `( buf size cap flags c cn e en -- r )` |  | P |
| `vfs-newdir` | `( a n -- dh )` | the names a n | P |
| `vfs-no-del` | `( e en c cn -- f )` |  | P |
| `vfs-no-get` | `( c cn e en -- a n f )` |  | P |
| `vfs-no-list` | `( c cn d dn -- a n f )` |  | P |
| `vfs-no-private` | `( a n -- )` |  | P |
| `vfs-no-put` | `( d dn e en c cn -- )` |  | P |
| `vfs-normalize` | `( a n -- a2 n2 )` | an absolute path without . .. and doubled slashes, in vfs-out | P |
| `vfs-old` |  |  | P |
| `vfs-open` | `( c cn e en fam -- fh ior )` |  | P |
| `vfs-open-dir` | `( a n -- dh ior )` |  | P |
| `vfs-open-file` | `( a n fam -- fh ior )` | the files of the system, taken before they are redefined below (the code that comes later binds to the new ones) | P |
| `vfs-opendir` | `( c cn d dn -- dh ior )` |  | P |
| `vfs-out` |  |  | P |
| `vfs-out#` |  |  | P |
| `vfs-path?` | `( a n -- f )` |  | P |
| `vfs-pop` | `( -- )` | the last component of vfs-out goes, with its slash; a drive stays | P |
| `vfs-pos` | `( r -- a )` |  | P |
| `vfs-private` |  |  | P |
| `vfs-prog` |  |  | P |
| `vfs-prog#` |  |  | P |
| `vfs-prog$` | `( -- a n )` |  | P |
| `vfs-push` | `( a n -- )` | a component, after a slash, at the end of vfs-out | P |
| `vfs-put` |  |  | P |
| `vfs-put-rec` | `( r -- )` |  | P |
| `vfs-pwd` | `( -- )` |  | P |
| `vfs-read` | `( a n r -- n ior )` |  | P |
| `vfs-read-dir` | `( dh -- a n )` |  | P |
| `vfs-read-file` | `( a n fh -- n ior )` |  | P |
| `vfs-readdir` | `( dh -- ent )` |  | P |
| `vfs-readdir-virtual` | `( r -- a n )` |  | P |
| `vfs-rec` | `( fh -- r\|0 )` |  | P |
| `vfs-rename` | `( a n b m -- ior )` | copy, then delete the old one: the two paths may be in other places; made after the new words, which it calls | P |
| `vfs-rename-file` | `( a n b m -- ior )` |  | P |
| `vfs-reposition-file` | `( ud fh -- ior )` |  | P |
| `vfs-resize-file` | `( ud fh -- ior )` |  | P |
| `vfs-room` | `( n r -- )` |  | P |
| `vfs-sep?` | `( c -- f )` |  | P |
| `vfs-set-size` | `( n r -- )` |  | P |
| `vfs-size` | `( r -- a )` |  | P |
| `vfs-sl` |  |  | P |
| `vfs-slash` | `( a n -- a2 n2 )` | the folder entry of a zip ends with a slash | P |
| `vfs-slashes` | `( a n -- a2 n2 )` | Windows: the entries of a zip are named with /. A copy, only when needed | P |
| `vfs-split` | `( a n -- c cn e en true \| false )` | the container and the entry of a path, as name.lug/entry | P |
| `vfs-src` |  |  | P |
| `vfs-sys-chdir` | `( a n -- )` |  | P |
| `vfs-sys-mkdir` | `( a n -- )` |  | P |
| `vfs-t` |  |  | P |
| `vfs-tmp-a` |  |  | P |
| `vfs-tmp-b` |  |  | P |
| `vfs-try-data` | `( a n fam -- fh ior )` |  | P |
| `vfs-try-in` | `( a n fam i -- fh ior )` |  | P |
| `vfs-unlink` | `( r -- )` |  | P |
| `vfs-unlink-dir` | `( r -- )` |  | P |
| `vfs-write` | `( a n r -- ior )` |  | P |
| `vfs-write-file` | `( a n fh -- ior )` |  | P |
| `vfs?` | `( fh -- f )` |  | P |
| `vins.` | `( fork -- )` | the builtins of the fork, but those that a word of the list hides | P |
| `voc-size` | `( xt -- n )` | the words of this vocabulary, not those of the one it chains to | P |
| `voc-stack-end` | `( -- a )` |  | P |
| `voc.` | `( voc -- )` |  | P |
| `voc?` | `( xt -- f )` |  | P |
| `voclist` |  |  | P |
| `voclist-from` | `( voc -- )` |  | P |
| `vocs.` | `( voc -- )` |  | P |
| `wa-add` | `( wid -- )` | once, the first place wins | P |
| `wa-collect` | `( -- )` |  | P |
| `wa-list` | `( wid -- )` |  | P |
| `wa-n` |  |  | P |
| `wa-vocs` |  | words-all: the vocabularies where forth looks, the search order first, then the layers on | P |
| `wascr` |  |  | P |
| `wbuf` | `( -- a )` | Buffer of 256 characters used by `compare` and `search`. | P |
| `wh-bit` | `( wid -- bit \| 0 )` |  | P |
| `wh-in?` | `( a n wid -- f )` | the vocabulary holds this name | P |
| `wh-prim?` | `( a n v -- f )` | a primitive of C of the vocabulary number v | P |
| `wh-say` | `( wid -- )` |  | P |
| `which-of` | `( a n count -- count )` |  | P |
| `wlen` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `words-fork` |  |  | P |
| `words-head` |  |  | P |
| `wsv` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `xt-find&` | `( xt -- xt& )` |  | P |
| `xt-hide` | `( xt -- )` |  | P |
| `xt-transfer` | `( xt -- )` |  | P |
| `YIELD` |  | Primitive defined in C. | P |
| `zl-add` |  |  | P |
| `zl-buf` |  |  | P |
| `zl-c` |  |  | P |
| `zl-child` | `( ra rl -- )` | the first part of what follows the folder name | P |
| `zl-eol` | `( a -- n )` |  | P |
| `zl-found` |  |  | P |
| `zl-hash` | `( a n -- h )` |  | P |
| `zl-line?` | `( a n o -- f )` | the line at o of the buffer is the name a n | P |
| `zl-mask` |  |  | P |
| `zl-n` |  |  | P |
| `zl-nm` |  |  | P |
| `zl-p` |  |  | P |
| `zl-pbuf` |  |  | P |
| `zl-pre` |  | the names of a folder: one level down, each once, a line each; . and .. first | P |
| `zl-rec` | `( rec -- )` |  | P |
| `zl-tab` |  | for each name, its place in the buffer + 1 | P |
| `zl-table` | `( names -- )` | room for twice as many | P |
| `zp-base` |  |  | P |
| `zp-cd` |  |  | P |
| `zp-cd#` |  |  | P |
| `zp-clen` |  |  | P |
| `zp-close` | `( -- )` |  | P |
| `zp-data` | `( -- a n )` | the text of the entry (stored or deflated), 0 0 for another method | P |
| `zp-ent` |  |  | P |
| `zp-eocd` | `( -- i )` | where the end record sits in zp-tail, -1 when there is none | P |
| `zp-exact` |  | true: the entry must be named exactly lib-wanted (a project container), no folder before it allowed | P |
| `zp-fid` |  | ---- a zip: glued to lugforth (lugforth-full) or lugforth-lib.zip beside it | P |
| `zp-find` | `( -- f )` | the entry named lib-wanted: zp-ent holds it | P |
| `zp-get` | `( a n -- a2 n2 )` | the entry lib-wanted of the zip file a n, 0 0 when it is not there | P |
| `zp-k` |  |  | P |
| `zp-len` |  |  | P |
| `zp-lh` |  |  | P |
| `zp-load` | `( -- f )` | reads the central directory of the open file; true when it is a zip | P |
| `zp-meth` |  |  | P |
| `zp-name?` | `( e -- f )` | the entry is lib-wanted, with or without a folder before it (lib/x.fs) | P |
| `zp-off` |  |  | P |
| `zp-open` | `( a n -- f )` |  | P |
| `zp-read` | `( a n -- )` |  | P |
| `zp-same?` | `( e -- f )` | the entry is named exactly lib-wanted | P |
| `zp-seek` | `( n -- )` |  | P |
| `zp-size` |  |  | P |
| `zp-tail` |  |  | P |
| `zp-u16` | `( a -- n )` |  | P |
| `zp-u32` | `( a -- n )` |  | P |
| `zplace` | `( a n -- )` |  | P |
| `zw-bak` |  | The archive is rewritten where it is (its permissions and links stay). Its old bytes are first kept beside it, in name.saving, which is removed once the new file is written. The copy is made as name.saving~ and renamed when complete, so that a name.saving is always the whole archive. One already there is what a write that was cut left: it is never written over. | P |
| `zw-bak#` |  |  | P |
| `zw-bak$` | `( -- a n )` |  | P |
| `zw-buf` |  |  | P |
| `zw-c` |  |  | P |
| `zw-cdn` |  |  | P |
| `zw-chunk` |  |  | P |
| `zw-clean` | `( -- )` |  | P |
| `zw-compact` | `( -- )` | the new file begins with what lay before the zip, then the entries kept one after the other: no dead space | P |
| `zw-copy` | `( -- )` |  | P |
| `zw-copy-cd` | `( -- )` | the records of the old directory but the one of the new name | P |
| `zw-copy-entry` | `( rec -- )` | the local header, the name and the data of an entry kept, to the new file; its place in the directory follows | P |
| `zw-crc` |  |  | P |
| `zw-crc32` | `( a n -- crc )` | the CRC-32 of a zip, bit by bit | P |
| `zw-d` |  | lug-put writes a file into a container: the new entry goes where the central directory was (stored, not deflated), the directory is written again after it, the old entry of that name (if any) just drops out of the directory, its bytes stay as dead space. A container that is not there is made. | P |
| `zw-del` |  | true: no new entry, the directory is only written again without one | P |
| `zw-e` |  |  | P |
| `zw-empty` | `( a n -- )` | a zip with no entry | P |
| `zw-eocd` |  |  | P |
| `zw-h` |  |  | P |
| `zw-img` |  |  | P |
| `zw-ip` |  |  | P |
| `zw-keep` | `( -- )` |  | P |
| `zw-local` | `( -- )` | the local header, the name and the data, in zw-out | P |
| `zw-n` |  |  | P |
| `zw-old` |  |  | P |
| `zw-out` |  |  | P |
| `zw-outn` | `( -- n )` |  | P |
| `zw-over` | `( -- )` |  | P |
| `zw-part$` | `( -- a n )` |  | P |
| `zw-plain?` | `( rec -- f )` | not encrypted, not zip64: what a new directory can keep | P |
| `zw-pos` |  |  | P |
| `zw-pour` | `( in out -- )` | all of in, read from the disk: the bytes in memory have been patched | P |
| `zw-r` |  |  | P |
| `zw-rec-len` | `( rec -- n )` |  | P |
| `zw-record` | `( -- )` | the directory record of the new entry, after the old ones | P |
| `zw-slurp` | `( -- )` | the whole old file, in memory | P |
| `zw-t` |  |  | P |
| `zw-u16!` | `( n a -- )` |  | P |
| `zw-u32!` | `( n a -- )` |  | P |
| `zw-unstream` | `( -- )` | an entry written as a stream has its crc and sizes after the data, which is | P |
| `zw-writable?` | `( -- f )` | the open zip can be written again without losing anything of its entries | P |
| `zw-write` | `( -- )` | the new file: the kept entries, the new one, the directory, the end record | P |
| `{:uninit` | `( "names" -- )` |  | P |
| `}?` | `( a n -- )` |  | P |

## The `posix` vocabulary (Linux)

System calls and constants of Linux and macOS, reached with `sysfunc`. `also posix` puts them in the search order.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `'dlopen` |  |  | P |
| `.d_name` | `( a -- z )` |  | P |
| `.d_type` | `( a -- n )` |  | P |
| `0777` |  |  | P |
| `0<ior` | `( n -- ior )` |  | P |
| `0=ior` | `( n -- ior )` |  | P |
| `calls` |  |  | P |
| `chdir` |  | C function `chdir`, 1 argument. | P |
| `CLOCK_BOOTTIME` |  | Constant, 7. | P |
| `CLOCK_BOOTTIME_ALARM` |  | Constant, 9. | P |
| `clock_gettime` |  | C function `clock_gettime`, 2 arguments. | P |
| `CLOCK_MONOTONIC` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_MONOTONIC_COARSE` |  | Constant, 6. | P |
| `CLOCK_MONOTONIC_RAW` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_PROCESS_CPUTIME_ID` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_REALTIME` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_REALTIME_ALARM` |  | Constant, 8. | P |
| `CLOCK_REALTIME_COARSE` |  | Constant, 5. | P |
| `CLOCK_THREAD_CPUTIME_ID` |  | Constant of the system, as the C compiler gives it. | P |
| `close` |  | C function `close`, 1 argument. | P |
| `closedir` | `( dh -- n )` | C function `closedir`, 1 argument. | P |
| `creat` |  | C function `creat`, 2 arguments. | P |
| `d0<ior` | `( n -- n ior )` |  | P |
| `d0=ior` | `( n -- n ior )` |  | P |
| `dlopen` | `( z n -- a )` |  | P |
| `dup2` |  | C function `dup2`, 2 arguments. | P |
| `EAGAIN` |  | Constant of the system, as the C compiler gives it. | P |
| `EPIPE` |  | Constant of the system, as the C compiler gives it. | P |
| `errno` | `( -- err )` | -- ESP32 only as of v7.0.7.2 | P |
| `execvp` |  | C function `execvp`, 2 arguments. | P |
| `F_SETFL` |  | Constant of the system, as the C compiler gives it. | P |
| `fcntl` |  | C function `fcntl`, 3 arguments. | P |
| `FNDELAY` |  | Constant of the system, as the C compiler gives it. | P |
| `fork` |  | C function `fork`, 0 arguments. | P |
| `fsync` |  | C function `fsync`, 1 argument. | P |
| `ftruncate` |  | C function `ftruncate`, 2 arguments. | P |
| `getcwd` |  | C function `getcwd`, 2 arguments. | P |
| `host:` | `( "name" -- n )` | The value of that constant or structure offset in the C headers of this system; throws if the table does not have it. | P |
| `inode64` | `( z64 z -- z )` | macOS on Intel keeps an old readdir under the plain name, whose dirent is not the one the C compiler describes, d_name and d_type of host.h: its $INODE64 functions agree with it. Apple silicon, Linux and Haiku have only the plain name. | P |
| `isatty` |  | C function `isatty`, 1 argument. | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | the file name of a shared library on this system | P |
| `lib-try` | `( file-a file-n prefix-a prefix-n -- z or 0 )` | the name made at here, when that library opens | P |
| `library-missing` | `( z -- )` | says which library, instead of a silent "Error including" | P |
| `lseek` |  | C function `lseek`, 3 arguments. | P |
| `mac-lib` | `( a n -- z )` | a library of macOS: in the system, else in the Homebrew or MacPorts folders | P |
| `malloc` | `( n -- a \| 0 )` | System malloc | P |
| `MAP_ANONYMOUS` |  | Constant of the system, as the C compiler gives it. | P |
| `MAP_FIXED` |  | Constant of the system, as the C compiler gives it. | P |
| `MAP_PRIVATE` |  | Constant, $2. | P |
| `mmap` |  | C function `mmap`, 6 arguments. | P |
| `mprotect` |  | C function `mprotect`, 3 arguments. | P |
| `munmap` |  | C function `munmap`, 2 arguments. | P |
| `O_APPEND` |  | Constant of the system, as the C compiler gives it. | P |
| `O_CREAT` |  | Constant of the system, as the C compiler gives it. | P |
| `O_EXCL` |  | Constant of the system, as the C compiler gives it. | P |
| `O_NONBLOCK` |  | Constant of the system, as the C compiler gives it. | P |
| `O_RDONLY` |  | Constant, 0. | P |
| `O_RDWR` |  | Constant, 2. | P |
| `O_TRUNC` |  | Constant of the system, as the C compiler gives it. | P |
| `O_WRONLY` |  | Constant, 1. | P |
| `on-haiku?` | `( -- f )` | True when Lugforth runs on Haiku, for its differences of behaviour. | P |
| `on-mac?` | `( -- f )` | True when Lugforth runs on macOS: the library names and some behaviours follow it. | P |
| `open` |  | C function `open`, 3 arguments. | P |
| `opendir` |  |  | P |
| `pipe` |  | C function `pipe`, 1 argument. | P |
| `PROT_EXEC` |  | Constant, 4. | P |
| `PROT_NONE` |  | Constant, 0. | P |
| `PROT_READ` |  | Constant, 1. | P |
| `PROT_WRITE` |  | Constant, 2. | P |
| `read` |  | C function `read`, 3 arguments. | P |
| `readdir` | `( dh -- ent )` |  | P |
| `realloc` | `( a n -- a \| 0 )` | System realloc | P |
| `rename` |  | C function `rename`, 2 arguments. | P |
| `RTLD_LAZY` |  | Constant, 1. | P |
| `RTLD_NOW` |  | Constant, 2. | P |
| `sdl2-image-lib` | `( -- z )` | the file name of libSDL2_image on this system | P |
| `sdl2-lib` | `( -- z )` | the file name of libSDL2 on this system | P |
| `sdl2-mixer-lib` | `( -- z )` | the file name of libSDL2_mixer on this system | P |
| `sdl2-ttf-lib` | `( -- z )` | the file name of libSDL2_ttf on this system | P |
| `SEEK_CUR` |  | Constant, 1. | P |
| `SEEK_END` |  | Constant, 2. | P |
| `SEEK_SET` |  | Constant, 0. | P |
| `shared-library` | `( z "name" -- )` |  | P |
| `SIG_DFL` |  | Constant, 0. | P |
| `SIG_IGN` |  | Constant, 1. | P |
| `SIGBUS` |  | Constant of the system, as the C compiler gives it. | P |
| `SIGHUP` |  | Constant, 1. | P |
| `SIGINT` |  | Constant, 2. | P |
| `SIGKILL` |  | Constant, 9. | P |
| `sign-extend` | `( n -- n )` |  | P |
| `signal` |  | C function `signal`, 2 arguments. | P |
| `SIGPIPE` |  | Constant of the system, as the C compiler gives it. | P |
| `sofunc` | `( z n a "name" -- )` |  | P |
| `stderr` |  | Constant, 2. | P |
| `stdin` |  | Constant, 0. | P |
| `stdin-end` | `( -- n )` | The end of an input that is not a terminal: a newline the first time, then `bye`. | P |
| `stdin-ended` | `( -- a )` | Variable: the end of the input that is not a terminal was met once (see `stdin-end`). | P |
| `stdin-key` | `( -- n )` |  | P |
| `stdout` |  | Constant, 1. | P |
| `stdout-write` | `( a n -- )` |  | P |
| `strerror` |  | C function `strerror`, 1 argument. | P |
| `sysconst` | `( "name" -- )` | Defines a constant of that name with the value of the C headers of this system. | P |
| `sysexit` |  | C function `exit`, 1 argument. | P |
| `sysfree` | `( a -- )` | System free | P |
| `sysfunc` | `( z n "name" -- )` |  | P |
| `timespec` | `( "name" )` |  | P |
| `unlink` |  | C function `unlink`, 1 argument. | P |
| `usleep` | `( us -- n )` | C function `usleep`, 1 argument. | P |
| `wait` |  | C function `wait`, 1 argument. | P |
| `waitpid` |  | C function `waitpid`, 3 arguments. | P |
| `write` |  | C function `write`, 3 arguments. | P |

## The `structures` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `!field` | `( n "name" -- )` |  | P |
| `@field` | `( "name" -- n )` |  | P |
| `align-by` | `( a n -- a )` |  | P |
| `field` | `( n "name" )` | Defines a field of n bytes in the structure being built (see `struct`): `name` adds the offset of the field to an address. | P |
| `field-op` | `( n "name" -- )` |  | P |
| `i16` |  |  | P |
| `i32` |  |  | P |
| `i64` |  |  | P |
| `i8` |  |  | P |
| `last-align` |  |  | P |
| `last-struct` |  |  | P |
| `last-typer` |  |  | P |
| `long` |  |  | P |
| `max!` | `( n a -- )` |  | P |
| `ptr` |  |  | P |
| `sc@` | `( a -- c )` |  | P |
| `struct` | `( "name" )` |  | P |
| `struct-align` | `( n -- )` |  | P |
| `typer` | `( xt@ xt! sz "name" -- )` |  | P |
| `u16` |  |  | P |
| `u32` |  |  | P |
| `u8` |  |  | P |

## The `streams` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `>offset` | `( n st -- a )` |  | P |
| `>read` |  |  | P |
| `>stream` | `( a n st -- )` |  | P |
| `>write` | `( st -- wr )` |  | P |
| `ch>stream` | `( ch st -- )` |  | P |
| `empty?` | `( st -- f )` |  | P |
| `full?` | `( st -- f )` |  | P |
| `stream` | `( n "name" )` |  | P |
| `stream#` | `( sz -- n )` |  | P |
| `stream>` | `( a n st -- )` |  | P |
| `stream>ch` | `( st -- ch )` |  | P |
| `wait-read` | `( st -- )` |  | P |
| `wait-write` | `( st -- )` |  | P |

## The `tasks` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `.tasks` | `( -- )` | List running tasks. | P |
| `main-task` |  |  | P |
| `task-list` |  |  | P |

## The `ansi` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bel` |  |  | P |
| `clear-to-eol` |  |  | P |
| `esc` |  |  | P |
| `hide` |  |  | P |
| `scroll-down` |  |  | P |
| `scroll-up` |  |  | P |
| `show` | `( fb key vars -- )` | the screen offset of $3ff9 scrolls it round | P |
| `terminal-restore` |  |  | P |
| `terminal-save` |  |  | P |

## The `editor` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `a` | `( n "text" -- )` | Add (insert) a line in the current block | P |
| `d` | `( n -- )` | Delete a line in the current block | P |
| `e` | `( n -- )` | Clear a line in the current block | P |
| `l` | `( -- )` | List the current block | P |
| `n` | `( -- )` | Move to the next block | P |
| `p` | `( -- )` | Move to the previous block | P |
| `r` | `( n "text" -- )` | Replace a line in the current block | P |
| `wipe` | `( -- )` | Blank out the current block | P |

## The `sockets` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `->addr!` | `( n a -- )` | set big-endian address in sockaddr | P |
| `->addr@` | `( a -- n )` | get big-endian address from sockaddr | P |
| `->h_addr` | `( hostent -- n )` |  | P |
| `->port!` | `( n a -- )` | set port in sockaddr | P |
| `->port@` | `( a -- n )` | get port from sockaddr | P |
| `AF_INET` |  | Constant of the system, as the C compiler gives it. | P |
| `bind` | `( sock addr addrlen -- 0/err )` | C function `bind`, 3 arguments. | P |
| `bs,` | `( n -- )` |  | P |
| `connect` | `( sock addr addrlen -- 0/err )` | C function `connect`, 3 arguments. | P |
| `gethostbyname` | `( hostnamez -- hostent/0 )` | C function `gethostbyname`, 1 argument. | P |
| `ip#` | `( n -- n )` |  | P |
| `ip.` | `( n -- )` | Print address as x.y.z.w IP address. | P |
| `l,` | `( n -- )` |  | P |
| `listen` | `( sock connections -- 0/err )` | C function `listen`, 2 arguments. | P |
| `poll` | `( pollfds n timeout -- fd/err )` | C function `poll`, 3 arguments. | P |
| `recv` | `( sock a n flags -- n/err )` | C function `recv`, 4 arguments. | P |
| `recvfrom` | `( sock a n flags addr addrlen -- n/err )` | C function `recvfrom`, 6 arguments. | P |
| `recvmsg` | `( sock msg flags -- n/err )` | C function `recvmsg`, 3 arguments. | P |
| `s,` | `( n -- )` |  | P |
| `send` | `( sock a n flags -- n/err )` | C function `send`, 4 arguments. | P |
| `sendmsg` | `( sock msg flags -- n/err )` | C function `sendmsg`, 3 arguments. | P |
| `sendto` | `( sock a n flags addr addrlen -- n/err )` | C function `sendto`, 6 arguments. | P |
| `setsockopt` | `( sock level optname optval optlen -- 0/err )` | C function `setsockopt`, 5 arguments. | P |
| `sizeof(sockaddr_in)` |  | Constant of the system, as the C compiler gives it. | P |
| `SO_REUSEADDR` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_DGRAM` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_RAW` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_STREAM` |  | Constant of the system, as the C compiler gives it. | P |
| `sockaccept` | `( sock addr addrlen -- sock/err )` | -- varies from bsd socks | P |
| `sockaddr` | `( "name" -- )` | creates a sockaddr structure | P |
| `socket` | `( domain type protocol -- sock/err )` | C function `socket`, 3 arguments. | P |
| `SOL_SOCKET` |  | Constant of the system, as the C compiler gives it. | P |

## The `x11` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bool` |  |  | P |
| `Button1MotionMask` |  |  | P |
| `Button2MotionMask` |  |  | P |
| `Button3MotionMask` |  |  | P |
| `Button4MotionMask` |  |  | P |
| `Button5MotionMask` |  |  | P |
| `ButtonMotionMask` |  |  | P |
| `ButtonPress` |  |  | P |
| `ButtonPressMask` |  |  | P |
| `ButtonRelease` |  |  | P |
| `ButtonReleaseMask` |  |  | P |
| `CirculateNotify` |  |  | P |
| `CirculateRequest` |  |  | P |
| `ClientMessage` |  |  | P |
| `ColormapChangeMask` |  |  | P |
| `ColormapNotify` |  |  | P |
| `ConfigureNotify` |  |  | P |
| `ConfigureRequest` |  |  | P |
| `CreateNotify` |  |  | P |
| `DestroyNotify` |  |  | P |
| `EnterNotify` |  |  | P |
| `EnterWindowMask` |  |  | P |
| `Expose` |  |  | P |
| `ExposureMask` |  |  | P |
| `FocusChangeMask` |  |  | P |
| `FocusIn` |  |  | P |
| `FocusOut` |  |  | P |
| `GenericEvent` |  |  | P |
| `GraphicsExpose` |  |  | P |
| `GravityNotify` |  |  | P |
| `KeymapNotify` |  |  | P |
| `KeymapStateMask` |  |  | P |
| `KeyPress` |  |  | P |
| `KeyPressMask` |  |  | P |
| `KeyRelease` |  |  | P |
| `KeyReleaseMask` |  |  | P |
| `LeaveNotify` |  |  | P |
| `LeaveWindowMask` |  |  | P |
| `MapNotify` |  |  | P |
| `MappingNotify` |  |  | P |
| `MapRequest` |  |  | P |
| `MotionNotify` |  |  | P |
| `NoEventMask` |  | Constant, 0. | P |
| `NoExpose` |  |  | P |
| `NULL` |  | Constant, 0. | P |
| `OwnerGrabButtonMask` |  |  | P |
| `PointerMotionHintMask` |  |  | P |
| `PointerMotionMask` |  |  | P |
| `PropertyChangeMask` |  |  | P |
| `PropertyNotify` |  |  | P |
| `ReparentNotify` |  |  | P |
| `ResizeRedirectMask` |  |  | P |
| `ResizeRequest` |  |  | P |
| `SelectionClear` |  |  | P |
| `SelectionNotify` |  |  | P |
| `SelectionRequest` |  |  | P |
| `StructureNotifyMask` |  |  | P |
| `SubstructureNotifyMask` |  |  | P |
| `SubstructureRedirectMask` |  |  | P |
| `time` | `( -- ms )` |  | P |
| `UnmapNotify` |  |  | P |
| `VisibilityChangeMask` |  |  | P |
| `VisibilityNotify` |  |  | P |
| `win` |  |  | P |
| `xany` |  |  | P |
| `XBlackPixel` |  |  | P |
| `xbutton` |  |  | P |
| `XCheckMaskEvent` |  |  | P |
| `xconfigure` |  |  | P |
| `XCreateGC` |  |  | P |
| `XCreateImage` |  |  | P |
| `XCreateSimpleWindow` |  |  | P |
| `XDefaultColormap` |  |  | P |
| `XDefaultDepth` |  |  | P |
| `XDefaultScreen` |  |  | P |
| `XDefaultVisual` |  |  | P |
| `XDestroyImage` |  |  | P |
| `XDisplayOfScreen` |  |  | P |
| `XDrawString` |  |  | P |
| `xevent#` |  |  | P |
| `xevent-size` |  |  | P |
| `xexposure` |  |  | P |
| `XFillRectangle` |  |  | P |
| `XFlush` |  |  | P |
| `xkey` |  |  | P |
| `xlib` |  |  | P |
| `XLookupString` |  |  | P |
| `XMapWindow` |  |  | P |
| `xmask` |  |  | P |
| `xmotion` |  |  | P |
| `XNextEvent` |  |  | P |
| `XOpenDisplay` |  |  | P |
| `XPutImage` |  |  | P |
| `XRootWindow` |  |  | P |
| `XScreenOfDisplay` |  |  | P |
| `XSelectInput` |  |  | P |
| `XSetBackground` |  |  | P |
| `XSetForeground` |  |  | P |
| `XWhitePixel` |  |  | P |
| `XYBitmap` |  | Constant, 0. | P |
| `XYPixmap` |  | Constant, 1. | P |
| `ZPixmap` |  | Constant, 2. | P |

## The `graphics` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `box` | `( x y w h -- )` | Fills a rectangle. At the web prompt it opens the drawing area first. | P |
| `color` | `( $rrggbb -- )` | Sets the drawing color: `red color`, `$ff8000 color`. | P |
| `event` |  |  | P |
| `EXPOSED` |  | Constant, 2. | P |
| `FINISHED` |  | Constant, 7. | P |
| `g{` |  |  | P |
| `heart` |  |  | P |
| `height` |  |  | P |
| `IDLE` |  | Constant, 0. | P |
| `last-char` |  |  | P |
| `last-key` |  |  | P |
| `LEFT-BUTTON` |  | Constant, 255. | P |
| `MIDDLE-BUTTON` |  | Constant, 254. | P |
| `MOTION` |  | Constant, 3. | P |
| `mouse-x` |  |  | P |
| `mouse-y` |  |  | P |
| `pixel` | `( w h -- a )` |  | P |
| `PRESSED` |  | Constant, 4. | P |
| `pressed?` | `( k -- f )` |  | P |
| `RELEASED` |  | Constant, 5. | P |
| `RESIZED` |  | Constant, 1. | P |
| `RIGHT-BUTTON` |  | Constant, 253. | P |
| `scale` | `( nx dx ny dy -- )` | JavaScript function of the web page. | P |
| `screen>g` | `( x y -- x' y' )` |  | P |
| `translate` | `( x y -- )` | JavaScript function of the web page. | P |
| `TYPED` |  | Constant, 6. | P |
| `vertical-flip` |  |  | P |
| `viewport` |  |  | P |
| `width` |  |  | P |
| `window` | `( w h -- )` | a window on X11: graphics -1 -1 window | P |
| `}g` |  |  | P |

## The `httpd` vocabulary (Linux)

A small HTTP server, in `lib/httpd.fs`: `lib-needs httpd.fs` reads it, then `httpd` (or `also httpd`) loads its words. Example: `examples/system/httpd_sample.fs`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bad-response` | `( -- )` | Response with HTTP 400 Bad request. | P |
| `body` | `( -- a n )` | Rquest body. | P |
| `body-1st-read` |  |  | P |
| `body-chunk` |  |  | P |
| `body-chunk-size` |  | Constant, 256. | P |
| `body-read` |  |  | P |
| `chunk` |  |  | P |
| `chunk-filled` |  |  | P |
| `chunk-size` |  | Constant, 2048. | P |
| `client` |  |  | P |
| `client-cr` |  |  | P |
| `client-emit` | `( ch -- )` |  | P |
| `client-len` |  |  | P |
| `client-read` | `( -- n )` |  | P |
| `client-type` | `( a n -- )` |  | P |
| `clientfd` |  |  | P |
| `completed?` | `( -- f )` |  | P |
| `content-length` | `( -- n )` |  | P |
| `crnl=` | `( n -- f )` |  | P |
| `eat` | `( n ch -- n a n )` |  | P |
| `end<` | `( n -- f )` |  | P |
| `goal` |  |  | P |
| `goal#` |  |  | P |
| `handleClient` | `( -- )` | Get next request. | P |
| `hasHeader` | `( a n -- f )` |  | P |
| `header` | `( a n -- a n )` | Contents of header (or empty string). | P |
| `httpd-port` |  |  | P |
| `in@<>` | `( n ch -- f )` |  | P |
| `max-connections` |  | Constant, 1. | P |
| `method` | `( -- a n )` | Request method, e.g. GET | P |
| `notfound-response` | `( -- )` | Response with HTTP 404 Not found. | P |
| `ok-response` | `( mime mime# )` | Response with a HTTP 200. | P |
| `path` | `( -- a n )` | Request path, e.g. /foo | P |
| `read-headers` |  |  | P |
| `response` | `( mime mime# result result# status -- )` | Respond with a particular mime type result and status. | P |
| `send` | `( a n -- )` | C function `send`, 4 arguments. | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `skipover` | `( n ch -- n )` |  | P |
| `skipto` | `( n ch -- n )` |  | P |
| `sockfd` |  |  | P |
| `strcase=` | `( a n a n -- f )` |  | P |
| `upper` | `( ch -- ch )` |  | P |

## The `telnetd` vocabulary (Linux)

A Telnet server, in `lib/telnetd.fs`: `lib-needs telnetd.fs`, then `telnetd`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `broker` |  |  | P |
| `broker-connection` |  |  | P |
| `client` |  |  | P |
| `client-len` |  |  | P |
| `clientfd` |  |  | P |
| `connection` | `( n -- )` |  | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `sockfd` |  |  | P |
| `telnet-emit` | `( ch -- )` |  | P |
| `telnet-key` | `( -- n )` |  | P |
| `telnet-port` |  |  | P |
| `telnet-type` | `( a n -- )` |  | P |
| `wait-for-connection` |  |  | P |

## The `web-interface` vocabulary (Linux)

A Forth prompt in a web page, served by httpd, in `lib/web_interface.fs`: `lib-needs httpd.fs lib-needs web_interface.fs`, then `web-interface`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `do-serve` |  |  | P |
| `handle-index` |  |  | P |
| `handle-input` |  |  | P |
| `handle1` |  |  | P |
| `index-html` |  |  | P |
| `index-html#` |  |  | P |
| `input-stream` |  |  | P |
| `out-size` |  | Constant, 2000. | P |
| `out-string` |  |  | P |
| `output-stream` |  |  | P |
| `serve-key` | `( -- n )` |  | P |
| `serve-type` | `( a n -- )` |  | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `webserver` |  |  | P |
| `webserver-task` |  |  | P |

## The `termios` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `.c_cc[]` |  |  | P |
| `.c_lflag` |  |  | P |
| `_ECHO` |  | Constant of the system, as the C compiler gives it. | P |
| `delay-mode` |  |  | P |
| `form-hook` | `( -- xt\|0 )` | Value: 0, or the xt of a word giving the size ( h w ) of a console that is not the tty (the console window sets it), used by `form`. | P |
| `ICANON` |  | Constant of the system, as the C compiler gives it. | P |
| `ioctl` |  | C function `ioctl`, 3 arguments. | P |
| `new-termios` |  |  | P |
| `nodelay-mode` |  |  | P |
| `normal-mode` |  |  | P |
| `old-termios` |  |  | P |
| `pending` |  |  | P |
| `raw-mode` |  |  | P |
| `sizeof(termios)` |  | Constant of the system, as the C compiler gives it. | P |
| `sizeof(winsize)` |  | Constant of the system, as the C compiler gives it. | P |
| `tcgetattr` |  | C function `tcgetattr`, 2 arguments. | P |
| `TCSAFLUSH` |  | Constant of the system, as the C compiler gives it. | P |
| `tcsetattr` |  | C function `tcsetattr`, 3 arguments. | P |
| `termios!` | `( a -- )` |  | P |
| `termios-key` | `( -- n )` |  | P |
| `termios-key?` | `( -- f )` |  | P |
| `termios-terminate` | `( n -- )` |  | P |
| `termios@` | `( a -- )` |  | P |
| `TIOCGWINSZ` |  | Constant of the system, as the C compiler gives it. | P |
| `VMIN` |  | Constant of the system, as the C compiler gives it. | P |
| `VTIME` |  | Constant of the system, as the C compiler gives it. | P |
| `winsize` |  |  | P |

## The `visual` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `edit` | `( <filename> )` |  | P |
| `insides` |  |  | P |

## The `recognizers` vocabulary (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `+RECOGNIZER` | `( xt -- )` |  | P |
| `-RECOGNIZER` | `( -- )` |  | P |
| `GET-RECOGNIZERS` | `( -- xtn..xt1 n )` |  | P |
| `REC-DNUM` | `( c-addr len -- lo hi xt addr1 \| addr2 )` |  | P |
| `REC-FIND` | `( c-addr len -- xt addr1 \| addr2 )` |  | P |
| `REC-FNUM` | `( c-addr len -- f addr1 \| addr2 )` |  | P |
| `REC-NUM` | `( c-addr len -- n addr1 \| addr2 )` |  | P |
| `RECOGNIZE` | `( c-addr len addr1 -- i*x addr2 )` |  | P |
| `RECSTACK` |  |  | P |
| `RECTYPE-IMM` |  |  | P |
| `RECTYPE-NONE` |  |  | P |
| `RECTYPE-NUM` |  |  | P |
| `RECTYPE-WORD` |  |  | P |
| `RECTYPE:` | `( xt-interpret xt-compile xt-postpone "name" -- )` |  | P |
| `SET-RECOGNIZERS` | `( xtn..xt1 n -- )` |  | P |

## The `threads` vocabulary (Linux)

Words that run at the same time on several cores, and their messages (`lib/pthreads.fs`, read with `lib-needs pthreads.fs`; see the manual, Threads). A thread must not compile nor throw.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `join` | `( t -- )` | Waits for the end of thread t, then frees it. | P |
| `lock` | `( -- )` | Takes the one lock shared by every thread (around a `.` or a `type`); `unlock` gives it back. | P |
| `mailbox-size` | `( -- n )` | The messages a mailbox of a thread holds (64). | P |
| `main-thread` | `( -- t )` | The first thread, the one of the prompt. | P |
| `me` | `( -- t )` | The thread running: `main-thread` for the first one. | P |
| `recv` | `( -- x )` | The oldest message for the thread running; waits for one. | P |
| `recv?` | `( -- x -1 \| 0 )` | The oldest message for the thread running, or 0 at once when there is none. | P |
| `send` | `( x t -- )` | Puts x in the mailbox of thread t; waits while it is full (`mailbox-size` messages). | P |
| `thread` | `( xt -- t )` | A new thread runs xt ( -- ) at the same time, with stacks of its own (`thread-cells`, `thread-floats`). | P |
| `thread-cells` | `( -- n )` | A value: the cells of the data and return stacks of a new thread (1024). | P |
| `thread-floats` | `( -- n )` | A value: the floats of the float stack of a new thread (256). | P |
| `thread-parts` | `( -- )` | Vocabulary of the inside of `threads`. | P |
| `unlock` | `( -- )` | Gives back the lock taken by `lock`. | P |

## The `web` vocabulary (web only)

| Word | Stack | What it does | W |
|------|-------|--------------|---|
| `beginPath` | `(  )` | JavaScript function of the web page. | W |
| `button` | `( -- b )` | JavaScript function of the web page. | W |
| `cat` | `( "path" -- )` | Print contents of "path" file. | W |
| `clearItems` | `( session )` | JavaScript function of the web page. | W |
| `color!` | `( c )` | JavaScript function of the web page. | W |
| `download` | `( "filename" )` |  | W |
| `fillText` | `( a n x y -- )` | JavaScript function of the web page. | W |
| `font` | `( a n x y chromakey cw ch fixed scale alt -- width )` | JavaScript function of the web page. | W |
| `getItem` | `( dst dst_limit key key_len session -- n )` | JavaScript function of the web page. | W |
| `getKey` | `( key key_limit index session -- n )` | JavaScript function of the web page. | W |
| `gpop` | `(  )` | JavaScript function of the web page. | W |
| `gpush` | `(  )` | JavaScript function of the web page. | W |
| `gr` |  |  | W |
| `grmode` | `( mode )` | JavaScript function of the web page. | W |
| `http-download` | `( url url_n name name_n session done -- )` | JavaScript function of the web page. | W |
| `import` |  |  | W |
| `importScripts` | `( dst dst_limit -- n )` | JavaScript function of the web page. | W |
| `include-file` | `( i*x fh -- j*x )` | As `include`, for an open file. | W |
| `js-console-colors` | `( fg bg -- )` | The JavaScript of `console-colors` on the web page. | W |
| `jseval` | `( a n )` | JavaScript function of the web page. | W |
| `jseval!` | `( a n index -- )` |  | W |
| `jsslot` |  |  | W |
| `JSWORD:` | `( "args.." )` |  | W |
| `keyCount` | `( session -- n )` | JavaScript function of the web page. | W |
| `keys-height` | `( -- n )` | JavaScript function of the web page. | W |
| `lineWidth` | `( w -- )` | JavaScript function of the web page. | W |
| `log` | `( a n -- )` | JavaScript function of the web page. | W |
| `ls` | `( "path" -- )` | List files or directories in "path". | W |
| `mobile` | `( -- f )` | JavaScript function of the web page. | W |
| `mouse` | `( -- x y left middle right scrollx scrolly )` | JavaScript function of the web page. | W |
| `moveTo` | `( x y )` | JavaScript function of the web page. | W |
| `pairserial` | `( -- )` | JavaScript function of the web page. | W |
| `raw-download` | `( data data_n mime mime_n filename filename_n -- )` | JavaScript function of the web page. | W |
| `raw-http-upload` | `( data data_n url url_n done -- )` | JavaScript function of the web page. | W |
| `release` | `( handle )` | JavaScript function of the web page. | W |
| `removeItem` | `( key key_len session )` | JavaScript function of the web page. | W |
| `rm` | `( "path" -- )` | Remove "path" file. | W |
| `rotate` | `( angle div )` | JavaScript function of the web page. | W |
| `scale` | `( nx dx ny dy -- )` | JavaScript function of the web page. | W |
| `scripts` |  |  | W |
| `scripts#` |  |  | W |
| `serial` |  |  | W |
| `serial-key-raw` | `( -- n )` | JavaScript function of the web page. | W |
| `serial-type` | `( a n -- )` | JavaScript function of the web page. | W |
| `session?` |  |  | W |
| `setItem` | `( value value_len key key_len session )` | JavaScript function of the web page. | W |
| `shouldEcho?` | `( -- f )` | JavaScript function of the web page. | W |
| `show-text` | `( f -- )` |  | W |
| `silence` |  |  | W |
| `smooth` | `( f )` | JavaScript function of the web page. | W |
| `stroke` | `(  )` | JavaScript function of the web page. | W |
| `text` |  |  | W |
| `text-size!` | `( n -- )` | JavaScript function of the web page. | W |
| `textRatios` | `( tf mp )` | JavaScript function of the web page. | W |
| `textWidth` | `( a n -- w )` | JavaScript function of the web page. | W |
| `tone` | `( pitch volume channel -- )` | JavaScript function of the web page. | W |
| `translate` | `( x y -- )` | JavaScript function of the web page. | W |
| `upload` | `( "filename" )` |  | W |
| `upload-done?` | `( -- f )` | JavaScript function of the web page. | W |
| `upload-file` | `( a n -- )` |  | W |
| `upload-start` | `( filename n )` | JavaScript function of the web page. | W |
| `upload-success?` | `( -- f )` | JavaScript function of the web page. | W |
| `viewport@` | `( -- w h )` | JavaScript function of the web page. | W |
| `web-fetch-end` | `(  )` | JavaScript function of the web page. | W |
| `web-fetch-start` | `( a n )` | JavaScript function of the web page. | W |
| `web-fetched-copy` | `( a )` | JavaScript function of the web page. | W |
| `web-fetched-length` | `( -- n )` | JavaScript function of the web page. | W |
| `web-fetched?` | `( -- f )` | JavaScript function of the web page. | W |
| `web-key` | `( -- n )` |  | W |
| `web-key-raw` | `( -- n )` | JavaScript function of the web page. | W |
| `web-key?` | `( -- f )` |  | W |
| `web-key?-raw` | `( -- f )` | JavaScript function of the web page. | W |
| `web-logo` | `( -- )` | JavaScript function of the web page. | W |
| `web-terminate` | `( retval )` | JavaScript function of the web page. | W |
| `web-type` | `( a n -- )` |  | W |
| `web-type-raw` | `( a n -- yld )` | JavaScript function of the web page. | W |
| `window` | `( w h -- )` | a window on X11: graphics -1 -1 window | W |
| `yielding` |  |  | W |
| `yielding-task` |  |  | W |

## The `internals` vocabulary (web only)

| Word | Stack | What it does | W |
|------|-------|--------------|---|
| `abc-parser` | `( -- )` | The source of the reader of ABC notation (lib/abc.fs), a string compiled when `sdl2-abc` or `abc` is first used. | W |
| `bits-df` | `( u -- )` |  | W |
| `df-bits` | `( F: r -- )` |  | W |
| `df-e` |  |  | W |
| `df-m` |  |  | W |
| `df-round?` | `( m rest half -- f )` | the rest past the kept bits rounds m up: to the nearest, a tie to even | W |
| `df-s` |  |  | W |
| `df-tiny` | `( -- u )` | below the smallest normal single: a subnormal single or zero | W |
| `df-x` |  |  | W |
| `web-boot` | `( -- )` | The boot prompt hook of the web build: a page with no Forth script starts with the layers of a bare lugforth (forth, shell, apps). See `ports/web/layers_start.fs`. | W |

# Under the hood

A short guide for readers who want to know how Lugforth is made, where
it runs, how fast it is and what to avoid. Nothing here is needed to
learn Forth with the manual. The detailed working notes of the
maintainers (build, tests, ports, traps, measurements, ideas) are kept
in the repository, in the folder `docs/en/dev/`, at
<https://github.com/luginf/lugforth>.

## A small kernel, the rest in Forth

Lugforth is a fork of ueForth (Brad Nelson), itself in the family of
eForth: a threaded-code interpreter written in C, with 64-bit cells and
case ignored. The kernel holds 234 words in C (stack, arithmetic,
memory, parser, floats, calls of C functions); every other word is
written in Forth. The list of the C words, each with its Forth
definition when it has one, is in `docs/en/PRIMITIVES.md` in the
repository.

At build time the Forth sources are compiled into the binary as text.
At start the interpreter reads them in a fixed order: the core words,
the words of the platform (files, system calls, sockets), the
higher-level tools (locals, `case`, structures), then the *layers*.
Words that are not in the Forth 2012 standard live in three named
vocabularies, `lugforth`, `shell` and `apps`, which a bare prompt
searches after `forth`: standard programs see a standard system, and
`layers-all` shows everything.

The same sources, with a different C part, make the other targets. The
shared C and Forth are in `common/`, each platform in `ports/<name>/`.

## Building and testing

    python3 configure.py && ninja posix

builds the Linux interpreter in `out/posix/` and runs every test of the
`.fs` files on the way: a build that finishes is a build that passes.
Other targets (`ninja web`, `ninja windows-mingw`...) are listed by
`ninja -t targets`. The system also passes the Forth 2012 test suite of
Gerry Jackson (`ninja forth2012`).

## Where it runs

| platform | in a few words |
|---|---|
| Linux | the reference build, with SDL2 and native windows (`ui`) |
| macOS, Haiku | the same sources, built there |
| Windows | `lugforth.exe`, built with MinGW and tested under wine |
| Web | the interpreter in JavaScript, in a page; the cells are 32 bits |
| Android | one APK: web version, SDL2 version, native `ui` windows |
| Termux | the terminal version, built on the phone |
| Raspberry Pi | bare metal (AArch64), no Linux: screen, keyboard, USB, sound |
| PC | bare metal through UEFI, from a USB stick |
| DOS | `lugforth.exe`, built with DJGPP |
| ESP32, Pico, Pico 2 | microcontrollers, files kept in flash, music on a buzzer |
| TIC-80 | a WebAssembly module for the fantasy console |
| Game Boy Advance | a prototype with a small roguelike |
| Static, Rust | one file with no library; a second kernel written in Rust |

Not every port has been tested on real hardware: the notes in the
repository say which ones were.

## How fast

Measured on one PC, in milliseconds, for a fixed work. The program
`loop` is 100 million turns of `do i + loop`, `fib` is the recursive
Fibonacci of 29 (1.66 million calls).

| mode | loop | fib |
|---|---:|---:|
| C, `gcc -O2` | 36 | 2.2 |
| JavaScript (Node 22) | 69 | 9 |
| Lugforth | 283 | 20 |
| web build (Chrome) | 18750 | 279 |

Lugforth is 7 to 50 times slower than compiled C, which is normal for
threaded code; the web build runs the interpreter itself inside the
browser and is about 15 to 65 times slower than the native one. Local
variables (`{ a b }`) cost more than plain variables: for a hot loop,
prefer the stack. When a word really matters, it can be turned into a
C primitive.

## Traps to know

A few traps catch every newcomer to this system:

* declare the `{ locals }` at the top of a definition, never inside a
  conditional or a loop;
* `[char]` works only inside a definition;
* `?do` with a start above the limit does not skip the loop, it runs
  almost for ever: test the bounds first;
* `if`, `do` and `begin` also work at the prompt (outside a
  definition), except on the smallest microcontroller builds;
* on the web the cells have 32 bits: a fixed-point product goes through
  `*/`;
* an error names the words that were running, the last one called
  first: `throw` copies the return stack before it unwinds it.

## What is left to do

The notes keep a list of open questions and ideas: more of the kernel
written in Forth, translating chosen words to JavaScript or
WebAssembly for the web build, new ports, and more games and
programs. None of it is promised. Suggestions are welcome on the
repository's page.

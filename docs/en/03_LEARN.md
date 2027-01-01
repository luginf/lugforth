# Learn

Conventions: what you type follows the prompt `>`; what Lugforth answers
is on the next line or after your input. Case does not matter: `DUP`,
`dup` and `Dup` are the same word. Words are separated by spaces, and
almost anything that is not a space can be part of a word name.

## 1. First steps

Start `lugforth` (see the [Quick start](#quick-start)). You get a banner
and the prompt:

```
Lugforth v2027.01.01.10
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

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
* an `include` that stops with only "Error including: file" hides an
  exception thrown inside the file: cut the file in two until the
  failing line shows up.

## What is left to do

The notes keep a list of open questions and ideas: more of the kernel
written in Forth, translating chosen words to JavaScript or
WebAssembly for the web build, new ports, and more games and
programs. None of it is promised. Suggestions are welcome on the
repository's page.

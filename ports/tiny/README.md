# lugforth-tiny: a Forth on 8 primitives

A slow Forth to read in full, to see the limits: how little can be in C.
The C (`main.c`, about 110 lines) has the words

    exit  @  !  sp@  rp@  0=  +  nand        and key emit for the terminal

plus the inner interpreter and the loading of the files. This is the
choice of [sectorForth](https://github.com/cesarblum/sectorforth) (no
code of it here), with one difference: sectorForth keeps its outer
interpreter and `:` `;` in assembly, here reading, searching, numbers
and compiling are in Forth.

    ninja tiny                  # build out/tiny
    make -C ports/tiny run      # try it; bye or Ctrl-D leaves
    make -C ports/tiny test     # tests.fs, and the Forth 2012 core tests

By hand, from the root of the repository:

    out/tiny/lugforth-tiny out/tiny/tiny.img out/tiny/core.fs

`tiny.img` alone is the kernel only: `:` `;` and the primitives, without
`.`, `if` or the loops. `core.fs` brings the other words; it is read as a
source at each start.

The other words of ANS are in `out/tiny/ans.fs`, to read after
`core.fs`:

    out/tiny/lugforth-tiny out/tiny/tiny.img out/tiny/core.fs out/tiny/ans.fs

| set | words |
|-----|-------|
| core ext | `pick` `roll` `case` `of` `value` `to` `+to` `defer` `is` `:noname` `marker` `buffer:` `c"` `.r` `u.r` `2>r` `within`... |
| exceptions | `catch` `throw` `abort` `abort"` |
| strings | `compare` `search` `-trailing` `sliteral` |
| tools | `words` `see` `.s` `?` `[if]` `[else]` `[then]` `ahead` `cs-pick` `cs-roll` |

Not there: `s\"`, `save-input` `restore-input`, `substitute` and its
words, the search order, double numbers, locals, `allocate`; files and
floats cannot be, with these primitives. An unknown word does not
`throw`.

The Forth 2012 tests with `ans.fs` (2026-12-11, not in `make test`): core
ext fails only on `s\"` and `save-input`, exceptions only on the unknown
word that should `throw`; string and tools stop at the words listed above
(and `synonym`, `n>r` `nr>`).

## How it is made

| file | what it is |
|------|------------|
| `kernel.fs` | what must exist before a source can be read: stacks, logic, dictionary, numbers, `:` `;`, the interpreter |
| `meta.fs` | ANS Forth: makes the memory image from `kernel.fs` (lugforth, lugforth-mini, gforth) |
| `prelude.fs` | control words, shifts, double cells and division: what the common words need |
| `gen.fs` | ANS Forth: makes `core.fs` from `prelude.fs`, the common words and `rest.fs` |
| `rest.fs` | the rest of the ANS core |
| `ans.fs` | the words beyond core, after those of the common sources (`out/tiny/ans.fs`) |

The words that lugforth already says in Forth are not copied: `gen.fs`
takes them from `lib/didactic.fs` (made from `common/primitives.h`),
`common/io.fs` (the numbers), `common/ansi_compat.fs`, and the loops
from `common/boot.fs`: 68 definitions. 128 are written here (71 in
`kernel.fs`, 31 in `prelude.fs`, 26 in `rest.fs`). The kernel cannot be
shared: it must exist before a source can be read, and it depends on the
memory of this Forth (the stack pointers in cells 8 and 16). Many of the
others (`dup`, `drop`, `>r`...) are only C in lugforth.

The same program runs on both: `out/posix/lugforth` (fast) or

    out/tiny/lugforth-tiny out/tiny/tiny.img out/tiny/core.fs prog.fs

## The image

`meta.fs` makes `tiny.img` (12 KB) because nothing can read `kernel.fs`
before the words that read a source exist. It is a plain copy of the
memory, without header or signature: byte N of the file is address N, in
64-bit little-endian cells. The rest of the 1 MB of memory is zero at the
start.

| address | what |
|---------|------|
| 0 | 1 when the input is a terminal (set by `main.c`) |
| 8 | data stack pointer, starts at `0xF0000`, grows down |
| 16 | return stack pointer, starts at `0xFFFF8`, grows down |
| 24 | where to start: the address of a cell holding `quit` |
| 32 | the dictionary |

A word of the dictionary, each part but the length and the name on a cell
boundary:

    link      8 bytes   address of the previous header (0: the first)
    length    1 byte    + 128 if immediate, + 64 while hidden
    name      n bytes   then zeros up to a multiple of 8
    code      8 bytes   the number of the primitive, 0 for a colon word
    body                a colon word: the addresses of the code fields

The numbers of the primitives are `exit` 1, `@` 2, `!` 3, `sp@` 4, `rp@`
5, `0=` 6, `+` 7, `nand` 8, `key` 9, `emit` 10 (`loop9.fs` adds 11). The
image starts so:

    32: link 0     4 "exit"   code 1
    56: link 32    1 "@"      code 2

So `: dup  sp@ @ ;` is the code 0, then the code field addresses of `sp@`,
`@` and `exit`. In a body a number follows `lit`, and the offset of a jump
follows `branch` or `0branch`: both are colon words, which read it through
the return stack.

## In the browser

`ports/web/tiny.html` runs the same image in the page, with
`ports/tiny/tiny.js`: `main.c` again, the same 8 primitives and
`tiny.img` with its cells of 64 bits, each cell two halves of 32 bits
in a `DataView` (the Forth reads a cell at any byte). `ninja web` writes
`out/web/tiny.html`, `tiny.js`, `tiny.img`, `tiny_core.fs` and
`tiny_ans.fs`; serve that folder (`python3 -m http.server`).

    node ports/tiny/tiny_run.js out/tiny/tiny.img out/tiny/core.fs prog.fs

is `lugforth-tiny` under node. `make -C ports/tiny test` compares its
output with the C one on `tests.fs` and `tests_ans.fs`, and the Forth
2012 core tests give 0 errors on it too (2026-12-20). Speed under node,
on this PC: about 190 million steps a second, so the start (420 million
steps of `core.fs`) takes 2 to 3 s; the C one does it in 1 s. Tried in
headless Chromium, not on a phone. The page reads `core.fs` at each
visit: a memory dumped after the start would be quicker (the input
position and `ip` would have to be saved too), not done.

## The limits (measured 2026-12-11, x86-64 PC)

The Forth 2012 core tests pass, 0 errors.

| | lugforth-tiny | lugforth |
|---|---|---|
| start (reading `core.fs`) | 1.6 s | 0.06 s |
| Forth 2012 core tests | 14 s | 0.15 s |
| `fib` 20, without the start | 0.2 s | too short to time |
| 100000 turns of `DO i + LOOP` | 0.8 s | too short to time |
| 20000 turns of `i 7 * 3 /` | 31 s | too short to time |

`lugforth` times are those of a whole run, 0.06 s each.

### LOOP, the bottleneck

The same 100000 turns, without the start:

| `LOOP` | steps a turn | time |
|--------|--------------|------|
| the former one of `boot.fs` | 82000 | 32 s |
| the one of `boot.fs` now | 2000 | 0.8 s |
| a ninth primitive (`make run9`) | 200 | 0.1 s |

The former `LOOP` computed the smallest integer at each turn with `*` and
`lshift`, both loops of additions here. A step of 1 only needs the test
"index = limit": `boot.fs` has done so since 2026-12-11, which the web
build gains from too (3 million turns: 2.5 s, now 1.4 s, under node).

`make run9` and `make test9` build `lugforth-tiny9` (`-DTINY_LOOP`) and
read `loop9.fs`, which changes `loop` for what is compiled after it.
`+LOOP` is as before, in Forth.

### The others

- `um*` and `um/mod` go one bit at a time: printing numbers and `/` are
  slow.
- Without a right shift primitive, `rshift` builds its result bit by
  bit.
- `key` and `emit` only: no files, no `include` (the sources are given
  on the command line). No floats, no exceptions, no tools words, no
  `see`.
- `ok` is said only when the input is a terminal. An unknown word prints
  `name?`, empties the stack and drops the line. A stack underflow is not
  checked.
- `0=`, `+` and `nand` give all the logic; `exit` `@` `!` `sp@` `rp@`
  give all the stacks and branches. `lit`, `branch`, `variable`,
  `constant`, `create` `does>` need no primitive.

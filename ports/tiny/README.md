# lugforth-tiny: a Forth on 8 primitives

A slow Forth to read in full, to see the limits: how little can be in C.
The C (`main.c`, about 110 lines) has the words

    exit  @  !  sp@  rp@  0=  +  nand        and key emit for the terminal

plus the inner interpreter and the loading of the files. This is the
choice of [sectorForth](https://github.com/cesarblum/sectorforth) (no
code of it here), with one difference: sectorForth keeps its outer
interpreter and `:` `;` in assembly, here reading, searching, numbers
and compiling are in Forth.

    make -C ports/tiny run      # try it; Ctrl-D leaves
    make -C ports/tiny test     # tests.fs, and the Forth 2012 core tests

## How it is made

| file | what it is |
|------|------------|
| `kernel.fs` | what must exist before a source can be read: stacks, logic, dictionary, numbers, `:` `;`, the interpreter |
| `meta.fs` | ANS Forth: makes the memory image from `kernel.fs` (lugforth, lugforth-mini, gforth) |
| `prelude.fs` | control words, shifts, double cells and division: what the common words need |
| `gen.fs` | ANS Forth: makes `core.fs` from `prelude.fs`, the common words and `rest.fs` |
| `rest.fs` | the rest of the ANS core |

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
- No `ok` unless `ok.fs` is read (`make run`). An unknown word prints
  `name?`, empties the stack and drops the line. A stack underflow is
  not checked.
- `0=`, `+` and `nand` give all the logic; `exit` `@` `!` `sp@` `rp@`
  give all the stacks and branches. `lit`, `branch`, `variable`,
  `constant`, `create` `does>` need no primitive.

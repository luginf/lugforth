# Performance: where the time goes, what could be done

Measured on 2026-12-11, x86-64 PC under Linux, clang unless said, load
under 3. They give orders of magnitude: one machine, small programs.

## How much is in C

| lugforth, normal and mini | words in C |
|---|---:|
| arithmetic, logic, stacks, memory (tier 0) | 64 |
| more of the same, strings, dictionary (tier 1) | 76 |
| headers of words, `DO` and the loops (tier 2) | 14 |
| floats | 56 |
| calls of C functions | 17 |
| host and system (`dlsym`, `errno`...) | 7 |
| **total** | **234** |

The other words are in Forth. The primitives and their Forth versions
are listed in [PRIMITIVES.md](../PRIMITIVES.md).

| mode | words in C |
|---|---|
| `lugforth`, `lugforth-mini`, static | 234 |
| `lib-needs didactic` then `primitives-forth` | 234, of which 108 are redefined in Forth for what is compiled after |
| `ports/tiny`, `lugforth-tiny` | 10: `exit @ ! sp@ rp@ 0= + nand`, `key emit` |
| `lugforth-tiny9` | 11: the same and `LOOP` |

The 126 that stay in C with `primitives-forth`: 98 have no Forth
version (`dup swap over drop`, `@ !` and their sizes, `+ and or xor`,
the shifts, the stack pointers, branches and literals, the parser, `:`
and `create`, most of the floats), 24 belong to the system (C calls,
`dlsym`, `errno`, host constants), and 4, `(do) (?do) (loop) (+loop)`,
have one that only the web build runs.

## The same programs in each mode

Milliseconds for a fixed work, the start of the program taken off:

| program | work |
|---|---|
| loop | 100 million turns of `do i + loop` |
| fib | 1.66 million calls (recursive `fib` of 29) |
| arith | 1 million turns of `i x ! x @ 7 * 3 /` and a `c!` |
| sieve | 100 sieves of the numbers below 8192 |

| mode | loop | fib | arith | sieve |
|---|---:|---:|---:|---:|
| C, `gcc -O2` | 36 | 2.2 | 0.35 | 3.1 |
| JavaScript, Node 22 | 69 | 9 | 2.5 | 3.7 |
| `lugforth` | 283 | 20 | 17 | 23 |
| `lugforth-mini` | 285 | 20 | 18 | 23 |
| Rust kernel (`ninja rust`) | 287 | 23 | 16 | 25 |
| static musl (gcc) | 332 | 24 | 24 | 26 |
| g++ build | 337 | 26 | 25 | 25 |
| didactic | 292 | 60 | 85 | 32 |
| web build, Chrome | 18750 | 279 | 352 | 963 |
| `lugforth-tiny9` | 28000 | 17300 | 1700000 | 681000 |
| `lugforth-tiny` | 792000 | 17600 | 1760000 | 701000 |

The same, as multiples of `lugforth`:

| mode | loop | fib | arith | sieve |
|---|---:|---:|---:|---:|
| C | 0.13 | 0.11 | 0.02 | 0.13 |
| JavaScript | 0.24 | 0.45 | 0.15 | 0.16 |
| didactic | 1 | 3 | 5 | 1.4 |
| web build | 66 | 14 | 20 | 42 |
| `lugforth-tiny9` | 100 | 860 | 99000 | 30000 |
| `lugforth-tiny` | 2800 | 870 | 102000 | 31000 |

* The `tiny` figures are scaled from smaller runs (the whole work would
  take half an hour). Starting `tiny` takes 1.8 s (it reads `core.fs`),
  `lugforth` 0.06 s.
* Didactic: `DO` and the loops stay in C, and so does `+`: only the
  programs using redefined words (`*`, `/`...) slow down.
* The C and JavaScript versions are the same algorithms written by
  hand; their compilers may simplify them (a division by a constant).

## A larger program: the search of QARANTA

`examples/games/qaranta`, depth 4 from the start position, 48870 nodes,
the same move and score everywhere:

| engine | time |
|---|---:|
| ported by hand to JavaScript, Chrome | 73 ms |
| `lugforth` | 905 ms |
| web build, Chrome | 12300 ms |

The JavaScript port was a measure only, it is not in the repository.

## Locals

Since 2026-12-22.14 `local@ local! local+!` are C primitives (before:
the figures in the second column).

| native `lugforth` | time |
|---|---:|
| `fib` of 32 | 78 ms (84 now) |
| the same with one local | 168 ms, now 110 ms |
| 100 million `v @ +` (variable) or `w +` (value) | about 300 ms |
| 100 million `s a + to s` (locals) | 1524 ms, now 661 ms |
| 60 million reads of a local (`a b + +`), net of the loop | 244 ms, now 35 ms |

`local@`, `local!` and `local+!` (`common/primitives.h`, 3 entries, also
in `ports/rust/prims.rs`) add the offset to `rp`; they used to be Forth
words (`rp@ + @`) called through a colon word at each use of a name. The
offset compiled by `do-local` is one cell larger, as a primitive pushes
no return address. The SID player (`examples/music/sid`, many locals)
went from 3.8 s to 2.5 s for 10 s of music (gforth: 2.2 s), the same
WAV.

## Words on arrays of floats

Added on 2026-12-19 for the cloth of `examples/graphics/cloth.fs`: 12
words that run over whole arrays of floats, `vfill v+ v- v* v/ vscale
vaxpy vsqrt vclamp vdot vgather vscatter+`, in the manner of NumPy. In
C, one function `farray()` of `common/core.h` holds the loops; the web
has its twin `Farray` in JavaScript (`ports/web/web.template.js`), which
`fuse_web.js` calls in place of `FARRAY(k)`. Each one also has its
Forth version (`lib/didactic.fs`), checked against the C by
`common/primitives_tests.fs`. Not in the Rust kernel: `cloth.fs` then
computes one spring at a time in Forth.

A frame of the cloth (1/60 s), one spring at a time in Forth against
whole arrays at once, same results (`cloth_tests.fs`):

| masses | springs | Forth | arrays | web, Forth | web, arrays |
|---|---:|---:|---:|---:|---:|
| 20 x 20 | 2202 | 18 ms | 1 ms | about 150 ms | |
| 40 x 40 | 9202 | 100 ms | 9 ms | 550 to 650 ms | 30 to 43 ms |
| 64 x 64 | 23938 | | 22 ms | | |
| 100 x 100 | 59002 | | 68 ms | | |

About 10 times faster natively, 15 on the web (headless Chromium):
the arrays are walked several times (some 40 passes a step) but each
pass is a loop of C, not a word of Forth for each value.

## Why

* Native `lugforth` is indirect threaded code: each word is fetched and
  jumped to. On these programs it is 7 to 50 times slower than C.
* C compilers matter: with `setjmp` inside the inner interpreter, gcc
  was 2 to 3 times slower than clang until 2026-12-11 (see
  [PITFALLS.md](PITFALLS.md)).
* The web build is that interpreter written in JavaScript: the browser
  compiles the interpreter, not the Forth words, which are data to it.
  Its `DO` and loops are in Forth, which may explain why its loop is
  the worst (not measured apart).

## Against gforth, PGO, superinstructions (2026-12-23)

Same PC, one run each (start-up included), `lugforth` after the local
primitives against `gforth`:

| program | lugforth | gforth |
|---|---:|---:|
| `do i + loop`, 100 million turns | 0.35 s | 0.37 s |
| `fib` of 32 | 0.16 s | 0.10 s |
| 10 million `x ! x @ 7 * 3 /` | 0.21 s | 0.12 s |
| 30 million turns with one `{ n }` local | 0.32 s | 0.24 s |
| SID player, 10 s of music | 2.5 s | 2.2 s |

Loops are on a par; calls of words and memory words leave gforth about
1.7 times faster, locals 1.3 times, the SID player 1.15 times.

**PGO (profile guided build, clang): no gain, not done.** Built in a
scratch folder with the options of `ninja posix`, trained on the
benchmarks, the locals tests and a SID song: 0 % on the loop, 6 to 30 %
slower elsewhere. The inner interpreter is already computed `goto`s with
`NEXT` in every primitive; the new block layout loses more than it wins.
gcc was not tried (see "Why": it is slower on this kernel).

**Superinstructions: counted, not done (we keep it simple).** An
interpreter copy counted the pairs of words executed one after the
other, over 10 programs (SID, YM2612, cloth, Z-machine, QARANTA and
`chess` tests, raycaster, 3d, rpn, inference). The most frequent pairs,
mean share of the executed words:

| pair | share |
|---|---:|
| `lit local@` | 3.4 % (9 % in SID and chess) |
| `=`, `0=`, `<`, `<>` then `0branch` | 1.6, 1.1, 1.0, 0.8 % |
| `+ c@`, `+ @` | 1.6, 1.5 % |
| `cells +`, `r@ +` | 1.3, 1.2 % |
| `lit =`, `lit and` | 1.0, 0.8 % |
| `>r >r`, `rdrop rdrop` | 0.8 % each |

The tail is long and each program has its own: SID and chess `lit local@
/ local!`, Z-machine `dup lit` and `lit and`, YM2612 `swap cells +`, the
tests of graphics and inference `= 0branch`, `+ c@`. Fusing the best 20
pairs would remove 15 to 30 % of the executed words at most (overlapping
pairs cannot all be fused), about 8 to 15 % of the time: not enough to
reach gforth, whose gap also comes from calls and returns (`docol`, 3 to
10 % of the words) and from its native code. If it is ever done, start
with `lit local@ / local!` (an inline offset, in `common/locals.fs`),
then a comparison fused with `0branch`.

## What could be improved

From the smallest work to the largest; none is started, no gain is
measured.

1. (done) `local@ local! local+!` as C primitives.
2. `DO` and `LOOP` as primitives of the web kernel.
3. The ports with faults of their own (Windows, DOS, EFI, Pi, Android,
   ESP32) still have the `setjmp` inside: measure there.
4. Translate chosen Forth words to JavaScript or WebAssembly, mostly
   for the web: the largest gain, and a compiler to write. This is not
   the same as adding C primitives, written one by one. A first step,
   with C as the output, is made: forth2c, below.
5. For `lugforth-tiny`, only to learn: a right shift primitive would
   help arithmetic (see its [README](../../../ports/tiny/README.md)
   and the middle level of [IDEAS.md](IDEAS.md)).

## forth2c: words translated to C (2026-12-26)

A prototype of idea 4, with C as the output:
[examples/utils/forth2c](../../../examples/utils/forth2c/README.md).
`compile-c name` replaces a compiled word by machine code made by `cc`.
On the i5-4430: `fib` 32 from 89 to 9 ms, a sieve from 194 to 18 ms. The
analysis (thread walk, depth of the stacks) is what a JavaScript or
WebAssembly output would need too.

A JIT without a change to the program, `examples/utils/forth2c/jit.fs`
(2026-12-28): `out/posix/lugforth-jit program.fs` (forth2c and the JIT
are in its boot; `lugforth jit.fs program.fs` does the same) counts
the calls of every colon word and compiles the hot ones, all together, with
one `cc`. `forth2c` learned `{: :}` locals and `?dup if` for it. On
QARANTA at level 5 the search goes from 4.9 s to 1.1 s; gforth-fast
takes 0.95 s. See the README of the folder for the limits.

Since 2027.01.01.11 the JIT counts the loops too and runs `cc` in the
background: a sieve that it never compiled goes from 3.1 to 0.5 s.

Since 2027.01.02.1 the floats and the `create ... does>` words are
translated, with the same results to the last bit: `cloth.fs` in plain
Forth goes 5 times faster, the mesh of `gl_cloth.fs` about 10 times. Its
physics do not change, they are words on arrays, in C already. A word
whose stack depth depends on the path (`( a -- x true | false )`) is now
refused: the JIT used to guess, and could break a right program.

## Against BasicForth (2027-01-01)

[BasicForth](https://github.com/bblodget/BasicForth) (Brandon Blodget,
GPL v2 only: ideas, no code) compiles each word to x86-64 or ARM64
machine code when `;` is read, with the top of the stack, the items of a
block and the loop index in registers. Version 0.32.2 against
gforth-fast 1.0.2, in ms, start taken off:

| program | BasicForth | gforth-fast | `lugforth` |
|---|---:|---:|---:|
| `fib.fs` of gforth | 37 | 77 | 253 |
| `siev.fs` of gforth | 32 | 73 | 186 |
| QARANTA, level 5 | 74 | 153 | 669 |
| Reversi, perft 6 | 7.9 | 17 | 84 |
| chess, perft 4 | 51 | 112 | 595 |

It is faster than `gcc -O0`, not than `gcc -O2` (`fib` of 38: 237 ms,
376 and 96). On a program of more than a second `lugforth-jit` is about
level with it: chess, perft 5, 1.3 s against 1.4 s.

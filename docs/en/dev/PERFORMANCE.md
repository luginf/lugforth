# Performance: where the time goes, what could be done

Measured on 2026-12-11, x86-64 PC under Linux, clang unless said, load
under 3. They give orders of magnitude: one machine, small programs.

## How much is in C

| lugforth, normal and mini | words in C |
|---|---:|
| arithmetic, logic, stacks, memory (tier 0) | 64 |
| more of the same, strings, dictionary (tier 1) | 76 |
| headers of words, `DO` and the loops (tier 2) | 14 |
| floats | 44 |
| calls of C functions | 17 |
| host and system (`dlsym`, `errno`...) | 7 |
| **total** | **222** |

The other words are in Forth. The primitives and their Forth versions
are listed in [PRIMITIVES.md](../PRIMITIVES.md).

| mode | words in C |
|---|---|
| `lugforth`, `lugforth-mini`, static | 222 |
| `lib-needs didactic` then `primitives-forth` | 222, of which 96 are redefined in Forth for what is compiled after |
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

## Locals are slow

| native `lugforth` | time |
|---|---:|
| `fib` of 32 | 78 ms |
| the same with one local | 168 ms |
| 100 million `v @ +` (variable) or `w +` (value) | about 300 ms |
| 100 million `s a + to s` (locals) | 1524 ms |

`local@`, `local!` and `local+!` (`common/locals.fs`) are Forth words
(`rp@ + @`), and each use of a name calls a colon word which calls them.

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

## What could be improved

From the smallest work to the largest; none is started, no gain is
measured.

1. `local@ local! local+!` as C primitives (and in the web kernel).
2. `DO` and `LOOP` as primitives of the web kernel.
3. The ports with faults of their own (Windows, DOS, EFI, Pi, Android,
   ESP32) still have the `setjmp` inside: measure there.
4. Translate chosen Forth words to JavaScript or WebAssembly, mostly
   for the web: the largest gain, and a compiler to write. This is not
   the same as adding C primitives, written one by one.
5. For `lugforth-tiny`, only to learn: a right shift primitive would
   help arithmetic (see its [README](../../../ports/tiny/README.md)
   and the middle level of [IDEAS.md](IDEAS.md)).

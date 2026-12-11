# Lugforth with the kernel in Rust

A second kernel for Linux x86-64, to compare with the C one: the same
Forth boot (`out/gen/posix_boot.h`) and the same memory layout, so the
Forth above it does not change.

    ninja rust                  # from the top of the repository
    make -C ports/rust test

It gives `out/rust/lugforth-rs` (boots as `lugforth`),
`lugforth-rs-mini` and `lugforth-rs-full` (with `lib/` glued to it).

## It needs a nightly Rust

Each primitive is a function that ends by calling the next one, with
`become`: a guaranteed tail call, so that `NEXT` is a jump and `ip`, the
stacks and the top of stack stay in registers. `become` is behind the
feature gate `explicit_tail_calls`, which stable Rust does not accept
(the compiler also calls the feature incomplete). A plain call would not
do: nothing promises that it becomes a jump, and the machine stack would
overflow.

No crate is used. Tested with `rustc 1.102.0-nightly` (2026-12-09); a
later nightly may change the feature. The Makefile calls
`rustup run nightly rustc`. A machine that keeps its toolchain elsewhere
says so in `ports/rust/local.mk` (`export RUSTUP_HOME := ...`).

## Speed, compared with C

Measured on 2026-12-11 on an Intel Core i5-4430 (3 GHz), Ubuntu, best of
3 runs, in milliseconds (less is better). The C kernel is the same one
built by clang 18 (what `ninja posix` does on Linux) and by g++ 14.

| benchmark | C, clang | Rust | C, g++ | C, g++ before |
|-----------|----------|------|--------|---------------|
| `DO i + LOOP`, 300 million turns | 799 | 810 | 882 | 2344 |
| `fib` 32, recursive calls | 76 | 87 | 87 | 186 |
| sieve below 32768, 200 runs | 166 | 187 | 192 | 468 |
| `!` `@` `*` `/` `c!`, 3 million turns | 48 | 45 | 69 | 141 |

- Rust and C built by clang are close: from 7 % faster to 15 % slower,
  according to the benchmark.
- C built by g++ is 10 to 40 % slower than by clang. It was 2 to 3 times
  slower until 2026-12-11: a `setjmp` inside the inner interpreter made
  gcc keep the instruction pointer in memory (`docs/en/dev/PITFALLS.md`).
- The binary is larger: 685 KB against 367 KB for `lugforth` (509 KB
  against 182 KB for the mini).

The sieve is `examples/bench/bench_sieve.fs`.

## How the words are chained: indirect threaded code

A colon word is a list of addresses of code fields, and a code field says
what to run. Both kernels here are such **indirect threaded code** (ITC):

    C     (common/interp.h)     w = *ip++; goto **(void **) w;
    Rust  (ports/rust/prims.rs) w = *ip; become (*w)(ip + 1, ...);

`NEXT` costs two memory reads (the word in the list, then its code field)
and one indirect jump. The other kernels of this repository are ITC too,
with a number in the code field in place of an address, and a `switch` on
it: the web build, TIC-80, and `ports/tiny`.

| model | a word in a list | code field | `NEXT` | what it would ask |
|-------|------------------|------------|--------|-------------------|
| ITC (used: C, Rust) | address | address of the code | 2 reads, 1 jump | nothing |
| ITC with a number (web, TIC-80, tiny) | address | number | 2 reads, a table, 1 jump | nothing |
| direct threaded (DTC) | address | machine code | 1 read, 1 jump, a jump more for a colon word | executable dictionary, code for each CPU |
| subroutine threaded (STC) | machine `call` | machine code | `call`, `ret` | the same, and a compiler to machine code |

DTC and STC are not written here, so they are not measured. They would
tie the kernel to a processor, which ITC in C does not (the same sources
build for x86-64, ARM, Xtensa and WebAssembly), and change what
Forth code reads in a word (`see`, `>body`, saved images). The table of
speeds above shows that the way the compiler keeps `ip` in a register
can count for a factor of 2 to 3, with the same ITC.

## What differs from the C kernel

See the section "Rust core" of `docs/en/dev/PORTS.md`: the table of
builtins is static, there is no `setjmp`, the host constants are written
by hand (x86-64 glibc only), a fault in a second Forth thread is not
handled, `see` shows no source for a primitive, and a new primitive in C
must be added here too. Not in the releases.

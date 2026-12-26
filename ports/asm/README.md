# Lugforth with the kernel in assembly

A third kernel for Linux x86-64, for experiments: the inner interpreter
and the primitives written in assembly (NASM, `kernel.asm`), with the
same Forth boot (`out/gen/posix_boot.h`) and the same memory layout as
the C kernel, so the Forth above it does not change.

    ninja asm                   # from the top of the repository
    make -C ports/asm test

It needs `nasm` and `g++`. It gives `out/asm/lugforth-asm` (boots as
`lugforth`), `lugforth-asm-mini` and `lugforth-asm-full` (with `lib/`
glued to it). It is not part of the default build nor of the releases.

## What is assembly, what stays C

| in `kernel.asm` | in C |
|-----------------|------|
| `NEXT`, `DOCOL`, `DOCON`, `DODOES`... | the start, the heap, the terminal, the faults (`ports/posix/main.c`, unchanged) |
| every primitive: stack, memory, arithmetic, jumps, loops | finding and creating a word, `PARSE`, numbers, `evaluate1`, the float literals (`common/core.h`) |
| the single floats (SSE) | `sin`, `exp`, `pow`... (`libm`), the words on arrays of floats |
| the calls of C functions (`CALL0` to `CALL15`, `CALLCODE`) | `dlsym`, the host constants (`host.h`) |

`common/interp.h` of this folder takes the place of the C one
(`-I ports/asm` comes first). It makes the table of builtins from the
same lists as the C kernel (`common/primitives.h`, `calls.h`), so the
names, their order and their vocabularies cannot differ, and a primitive
that `kernel.asm` lacks is a link error. A primitive whose C code changes
must be changed here by hand.

`see` of a primitive shows no source (the C text would not be what
runs).

## The registers

| register | holds |
|----------|-------|
| `r12` | the instruction pointer of the thread |
| `r13` | the return stack |
| `r14` | the data stack (its second item) |
| `rbx` | the top of the data stack |
| `r15` | the float stack |
| `rbp` | the system area (`'sys`) |
| `rax` | the code field being run, on entry of a primitive |

All but `rax` are kept by a C function, so a call to C saves nothing.
`NEXT` is three instructions: `mov rax,[r12]`, `add r12,8`,
`jmp [rax]`.

## Speed, compared with C

Measured on 2026-12-26 on an Intel Core i5-4430, best of 3 runs, in
milliseconds (less is better), against the C kernel built by clang (what
`ninja posix` does).
The sieve is `examples/bench/bench_sieve.fs`; the three others are
below (not those of the Rust table, so the two tables do not compare).

    : b1 0 300000000 0 do i + loop drop ;
    : fib dup 2 < if drop 1 exit then
      dup 1- recurse swap 2 - recurse + ;
    : b2 32 fib drop ;
    variable bv create bc 8 allot
    : b4 3000000 0 do i bv ! bv @ 3 * 7 / bc c! loop ;

| benchmark | C, clang | assembly |
|-----------|----------|----------|
| `DO i + LOOP`, 300 million turns | 797 | 827 |
| `fib` 32, recursive calls | 89 | 81 |
| sieve below 32768, 200 runs | 142 | 139 |
| `!` `@` `*` `/` `c!`, 3 million turns | 42 | 34 |

As the Rust kernel showed, a good C compiler already gives nearly the
same code for an indirect threaded interpreter. The gains are in the
details. Division is one: the processor is much faster on 32 bits, and
clang tests the two numbers to use it. The first assembly did not (59 ms
on the last line instead of 34).

## Reva, and why its core is not used

The request was the core of [Reva Forth](https://github.com/ronaaron/reva)
(Ron Aaron, public domain) or the like. Its core is 32-bit x86, compiles
machine code (subroutine threading: a word is a list of `call`) and has
its own dictionary and dialect. The boot of Lugforth is written for
indirect threaded code: `boot.fs` copies code fields
(`' nop @ ' begin !`) and reads return addresses as addresses of cells.
So this kernel is written for Lugforth; with Reva it shares the idea of
keeping the top of the stack in a register, and no code.

Trying subroutine threading, where the speed of Reva comes from, would be
another work: a compiler to machine code in place of `,`, another boot,
`see`, `save` and `>body` to redo.

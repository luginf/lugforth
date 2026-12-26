# forth2c: compiled words translated to C (prototype)

    include examples/utils/forth2c/forth2c.fs
    : somme ( n -- s ) 0 swap 0 do i + loop ;
    show-c somme        \ the C, on screen
    compile-c somme     \ somme now runs machine code, and so do its callers

Linux, 64 bits, with a C compiler reachable as `cc`.

    out/posix/lugforth examples/utils/forth2c/forth2c_tests.fs
    out/posix/lugforth examples/utils/forth2c/bench.fs

## How it works

Lugforth compiles the word as usual, so everything done at compile time
is done. The translator then walks the thread (the list of addresses,
as `see` does), works out the depth of both stacks at every instruction,
and writes a C function in which each stack cell is a local variable.
`cc -O2` makes a shared library of it, loaded with `dlopen`, and the word
named is replaced in place (its code field becomes
`CALLCODE`). The words it calls are translated into the same library,
and recopied by the C compiler when short; they stay as they were.

## What is translated

Arithmetic, logic, comparisons, the stack words, `>r r> r@`, memory
(`@ ! c@ c!`, the 16 and 32 bit ones, `fill erase cmove`), `if`, `begin`
loops, `case`, `for next`, `do ?do loop +loop i j leave unloop`, `exit`,
`recurse`, constants, values, `to` a value, variables, `create`d data,
and colon words made of these.

## What is refused (and the word stays as it was)

- what writes or reads (`. emit type key`), strings, `evaluate`;
- `execute` of a computed address, `defer`, `create ... does>` words;
- `{ locals }`, floats, `catch` and `throw`;
- a depth of stack that depends on the path (`?dup`), words that call
  each other, a return stack used as a detour.

## To know

- There is no check of the stack: a compiled word called with too few
  cells reads what is under it, as threaded code does.
- A translation is remembered by the address of the word: after
  `forget` or a `marker`, do not compile a new word in the same session.
- A fault (address, division by zero) is still a `throw`, and Ctrl-C
  still stops a loop.
- `save` cannot keep a compiled word: the library is not in the image.
- `see` shows nothing useful for a compiled word.
- The C and the library are made in `$TMPDIR` or `/tmp`, and removed
  once loaded (the C is left there if `cc` cannot be run).

## Speed

Measured on 2026-12-26 on an Intel Core i5-4430, in milliseconds, best
of 3 runs of `bench.fs`.

| benchmark | threaded | compiled |
|-----------|----------|----------|
| `fib` 32, recursive calls | 89 | 9 |
| sieve below 32768, 200 runs | 194 | 18 |

(The sieve here is written without values or locals, so it is not the
one of `examples/bench`.) `bench.fs` also times a `DO` loop and a memory
loop: gcc removes them, their result being unused, so they say nothing.

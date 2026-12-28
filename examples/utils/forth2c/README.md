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
`{: locals :}` (`to`, `+to` too), `?dup if`, and colon words made of these.

## What is refused (and the word stays as it was)

- what writes or reads (`. emit type key`), strings, `evaluate`;
- `execute` of a computed address, `defer`, `create ... does>` words;
- floats, `catch` and `throw`, `{ locals }` (the old brace form; the
  `{: locals :}` form is translated);
- a depth of stack that depends on the path (`?dup` is accepted only
  right before `if`; a `case` with no default leaves one depth on the
  matching paths and another on the others), a return stack used as a
  detour.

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

## The JIT: no change to the program

    out/posix/lugforth-jit program.fs [arguments]

`lugforth-jit` (made by `ninja posix`, 24 KB more than `lugforth`, 9 ms
more to start; `lugforth-jit-full` has the libraries glued on, as `lugforth-full`)
has forth2c and `jit.fs` in its boot, so every program it
runs, a file, `-e`, or the prompt, gets the JIT. The same with any
lugforth, as a script:

    out/posix/lugforth examples/utils/forth2c/jit.fs program.fs [arguments]

Either one runs `program.fs` as it is, and compiles by itself the words that get
hot (`jit_tests.fs` checks it, run by `make test-ports` in `examples`).
`JIT_LIMIT=n` sets the number of calls (1000), `JIT_VERBOSE=1` says what
is compiled.

`jit.fs` redefines `:` so that every colon word starts with a prologue
of five cells (`dolit counter dolit xt jit-tick`) that counts its calls.
At the limit the word is queued. When the queue has waited a while (100
000 calls of any counted word), the queued words and the words they
call are translated together, one `cc` makes one library, and every
word of it is replaced in place by its C (the prologue is skipped by the
translation). A word that `forth2c` refuses stays threaded code, and
the refusal costs nothing but the time spent. Waiting for the group
matters: each `cc` takes 0.2 to 0.5 s.

Measured on QARANTA (`examples/games/qaranta`), level 5, ten half moves,
`cc` included: 4.9 s threaded, 1.1 s with the JIT (gforth-fast: 0.95 s), with
the same moves and nodes. This needed two things from `forth2c`. Its
`dirs` ended with a `case` that has no default, so the path of "no case
matched" leaves one cell less than the others (a path that never runs):
the translator needs the same depth on every path, and refused `dirs`
and every word that calls it, nearly the whole search. In the JIT
(`tolerant` on, not in `compile-c`) the paths of a join that arrive with
the depth fewer paths bring are not followed: if one ever ran, the stack
would be as wrong as in threaded code. Paths meet in pairs, so an inner
join often ties: the deeper depth wins. And `dirs` itself is now written
without the `case` (an `exit` in each branch), so that `compile-c` accepts
it too.

Limits: Linux, 64 bits, `cc`; calls are counted, not loops, so a long
loop in a word called once is not seen; each library costs a `cc` run,
which a game of a few moves does not pay back (level 4, ten half moves:
1.2 s against 0.9 s); `execute`, `defer`, strings, floats and `catch`
are refused; `save` does not keep the machine code. The file of the
command line is the only one: the arguments after it are passed on
(`argc`, `argv`).

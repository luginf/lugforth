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
as `see` does), works out the depth of the three stacks (data, return,
floats) at every instruction, and writes a C function in which each
stack cell is a local variable.
`cc -O2` makes a shared library of it, loaded with `dlopen`, and the word
named is replaced in place (its code field becomes
`CALLCODE`). The words it calls are translated into the same library,
and recopied by the C compiler when short; they stay as they were.

## What is translated

Arithmetic, logic, comparisons, the stack words, `>r r> r@`, memory
(`@ ! c@ c! 2@ 2!`, the 16 and 32 bit ones, `fill erase cmove`), `if`, `begin`
loops, `case`, `for next`, `do ?do loop +loop i j leave unloop`, `exit`,
`recurse`, constants, values, `to` a value, variables, `create`d data,
`{ locals }` and `{: locals :}` (`to`, `+to` too), `?dup if`, `n pick`
with a literal `n`, and colon words made of these.

Floats (since 2027.01.02.1): literals, `fconstant`, `fvariable`,
`fvalue`, the stack words, arithmetic, comparisons, functions, `f@ f!
sf@ sf!`, and the words on arrays (`v+ ... vscatter+`). The results are the
same to the last bit: same type as the kernel, no fused
multiply-add (`-ffp-contract=off`). The tests compare each word with its
threaded twin on 121 pairs of values, infinities and NaN included.

Words made by `create ... does>`, when the part after `does>` can be
translated itself.

## What is refused (and the word stays as it was)

- what writes or reads (`. emit type key`), strings, `evaluate`;
- `execute` of a computed address, `defer` (so also the words that call
  a deferred one);
- `catch` and `throw`, `fp@ fp! fdepth`;
- a local declared in a loop or in one branch of an `if`;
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

Floats, measured on 2027-01-02 with `lugforth-jit` (another PC):

| program | threaded | JIT |
|---|---:|---:|
| `cloth.fs` in plain Forth, 30 x 30, 100 steps | 249 ms | 50 ms |
| `gl_cloth.fs`, the mesh of a frame, 60 x 60 | 6.2 ms | 0.47 ms |
| `gl_cloth.fs`, a step on arrays (`v+`...), 60 x 60 | 1.0 ms | 0.94 ms |

The words on arrays are loops in C already: nothing to gain there.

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
is compiled, `JIT_SYNC=1` makes the program wait for `cc`.

`jit.fs` redefines `:` so that every colon word starts with a prologue
of five cells (`dolit counter dolit xt jit-tick`) that counts its calls.
`do` and `?do` are redefined too: each entry in a loop adds 1 to the
counter of its word, and 1 more every 64 turns, so a word called a few
times whose loops do the work gets hot as well.
At the limit the word is queued. When the queue has waited 20 ms
(`jit-delay`), the queued words and the words they
call are translated together, one `cc` makes one library, and every
word of it is replaced in place by its C (the prologue is skipped by the
translation). A word that `forth2c` refuses stays threaded code; it is
remembered and not read again, and its prologue becomes a jump over
itself. Waiting for the group matters: each `cc` takes 0.1 to 0.5 s.

`cc` runs in the background: the program goes on in threaded code, and
the words are replaced at the first tick that finds the library. The
shell that runs `cc` removes the files when the program ends first. If
`cc` fails or is missing, the JIT stops and the program runs as it is.

The JIT works in the middle of any word of the program, so it has its
own `here` and `pad` meanwhile, and puts `hld` and `base` back
(`jit-apart`). Without that, a program was broken now and then.

Measured on 2027-01-01, in seconds, `cc` included (the PC was not the
i5 above), before and after the loops count and `cc` is in the
background:

| program | before | after | gforth-fast |
|---|---:|---:|---:|
| sieve below 32768, 2000 runs, one word called 2000 times | 3.06 | 0.53 | 0.84 |
| `siev.fs` of gforth, 8 times | 1.79 | 0.45 | 0.66 |
| `bubble.fs` of gforth, 4 times | 1.26 | 0.72 | 0.52 |
| chess, perft 5 | 1.36 | 1.34 | 3.40 |

Measured on QARANTA (`examples/games/qaranta`), level 5, ten half moves,
`cc` included: 4.9 s threaded, 1.1 s with the JIT (gforth-fast: 0.95 s), with
the same moves and nodes. Its `dirs` ended with a `case` that has no
default, which leaves another depth when nothing matches, so the word
was refused; it is now written without the `case` (an `exit` in each
branch).

Until 2027.01.02.1 the JIT guessed in such a case (`tolerant`): it took
the depth of most paths and made the others a fault. That broke right
programs, as `( a -- x true | false )` is ordinary Forth: with a low
`JIT_LIMIT`, QARANTA, draughts and Reversi failed their tests. Such a
word is now refused, and stays threaded; chess and QARANTA run as fast
as before.

Limits: Linux, 64 bits, `cc`; a word is replaced for its next call, so a
long loop in a word called once stays threaded, and `begin` loops are not
counted; each library costs a `cc` run,
which a game of a few moves does not pay back (level 4, ten half moves:
1.2 s against 0.9 s); `execute`, `defer`, strings and `catch`
are refused; `save` does not keep the machine code. The file of the
command line is the only one: the arguments after it are passed on
(`argc`, `argv`).

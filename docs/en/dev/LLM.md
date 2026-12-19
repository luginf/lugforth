# Forth and Lisp, Smalltalk, and writing Forth with an LLM

Notes from a talk of 2026-12-19, while Claude wrote the 3D games
(QARANTA, chess). Short, for whoever (person or agent) works here.

## Forth against Lisp and Smalltalk

All three are living systems: a REPL, a language that extends itself,
a small core written in the language.

| | Lugforth | Lisp | Smalltalk |
|---|---|---|---|
| data | raw cells, floats apart | lists, symbols, GC | objects, classes |
| syntax | postfix, explicit stack | prefix, parentheses | messages |
| memory | by hand (`allot`) | automatic | automatic |
| environment | modest (`ed`, `writhdeck`, SDL2 console, `ui`) | rich | richest (browser, inspector) |
| saved state | source files (`include`) | source or image | the whole image |

What sets Lugforth apart: it is close to the machine (C calls, SDL2,
OpenGL), a kernel of about ten primitives is enough (`ports/tiny`),
so it goes everywhere (POSIX, Windows, web, GBA, EFI, ESP32). The
price is the abstraction: a tree or a list is written by hand, and a
stack slip is silent where Lisp and Smalltalk raise an error.

## Writing Forth with an LLM

An LLM removes the tedium (tables, profiles, repeated code) and the
short words are easy to test in the REPL. It does not remove the
silent errors, which are the ones it makes most: they look right when
read. Met on 2026-12-19:

- a stray `swap` after `s>f`: the first value was garbage, the later
  ones fine, and the whole mesh was invisible;
- a `value moved` hiding the deferred `moved` of an included file: the
  play layer threw -1 after the first move, with no other message;
- a variable named `cr` hiding `cr`;
- a mesh buffer too small (20000 corners): the black side was cut off
  without an error, the guard of `tri-out` just returns;
- `{: j :}` inside a `do` loop, and a `( ... (x) ... )` comment closed
  at the inner `)`.

Little training data exists for ueForth or Lugforth: the model must
lean on `CLAUDE.md` and `PITFALLS.md`, not on memory. Ten words in a
row are badly simulated "in the head".

What makes it work:

1. tests that run at once (`chess_tests.fs`, perft), they catch what
   reading misses;
2. running and looking: `depth` and `fdepth` after a word, a render
   under Xvfb, screenshots (a blank page would have been shipped
   otherwise);
3. a prefix on every word of an example (`qa3-`, `ch3-`), which ends
   the "hidden word" class of errors (no generic names, subject first);
4. a stack comment `( n -- f )` on each word, compared with the body;
5. short words, tried one by one.

The loop that works: write, run, look. Opinion of the model asked
"another language?": Rust or TypeScript for a new project with no
portability need (the compiler tells the slip), Forth for this one,
whose point is to run Forth everywhere.

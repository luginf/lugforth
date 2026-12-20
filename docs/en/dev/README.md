# Notes for developers (and for Claude)

What a person or an agent working on Lugforth should read before
touching the code. The rules of work (branches, commits, version) are in
[CLAUDE.md](../../../CLAUDE.md) at the root of the repository.

| file | what |
|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | build system (`configure.py`, `ninja`), tests, the C kernel and the Forth boot, platform tree |
| [FEATURES.md](FEATURES.md) | what exists and how it was tested: SDL2 words, editors (`ed`, `writhdeck`), games and ports of examples, `graphic`, `play` |
| [PORTS.md](PORTS.md) | Android, Raspberry Pi, UEFI PC, terminals, the web build and console, GBA, the bare-metal disk |
| [C64.md](C64.md) | study of a C64 port from DurexForth: limits, what it has, how to test in VICE, next steps |
| [PITFALLS.md](PITFALLS.md) | traps met: Forth, loaders, SDL2, web, new platform boot chains, testing tricks |
| [PERFORMANCE.md](PERFORMANCE.md) | words in C, speed of each mode (native, web, `tiny`...), what could be improved |
| [MANUAL-FULL.md](MANUAL-FULL.md) | the whole manual as it was before the rewrite for the public (binaries, layers, threads, ports, build...): details moved out of `MANUAL.md` |
| [LLM.md](LLM.md) | Forth against Lisp and Smalltalk, and writing Forth with an LLM: what goes wrong silently, what makes it work |
| [IDEAS.md](IDEAS.md) | open questions (ideas left), ideas left, other Forths |

The manual carries only a short summary of these notes,
[13_INTERNALS.md](../13_INTERNALS.md) (the PDF too): keep both in step
from time to time.

For users: [MANUAL.md](../MANUAL.md) (tutorial and reference),
[12_WORDS.md](../12_WORDS.md) (every word), [docs/pages](../../pages) (the
website), [attic/oldsite](../../../attic/oldsite/README.md) (the pages
inherited from uEforth).

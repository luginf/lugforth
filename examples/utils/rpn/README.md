# RPN calculator

A calculator with a stack (reverse Polish notation), in three front ends
on one engine. It comes from `rpn_minos.fs`, the calculator written with
MINOS2 (the GUI of gforth 1.0) in the *forth-is-fun* collection of Eric
Forgeot (MIT); the code here is new.

```sh
lugforth examples/utils/rpn/rpn_console.fs   # a terminal: type  3 4 + 2 *
lugforth examples/utils/rpn/gfx_rpn.fs       # an SDL2 window
lugforth examples/utils/rpn/ui_rpn.fs        # a window of the ui words (make -C ports/iup first)
lugforth examples/utils/rpn/rpn_tests.fs     # the tests, PASS at the end
```

| file | what | words |
|---|---|---|
| `rpn.fs` | the engine: stack, number being typed, table of functions, history; prints and draws nothing | standard |
| `rpn_console.fs` | the terminal: a line of numbers and functions, `help`, `ops`, `hist`, `quit` | standard |
| `rpn_font.fs` | the 3x5 font of the two windows | standard |
| `rpn_pad.fs` | the keys of the windows: which, where, what a press does; draws nothing | standard |
| `gfx_rpn.fs` | SDL2: the keys by the mouse, the keyboard, the history on the right | `gfx` |
| `ui_rpn.fs` | a window: buttons of the system (its font, all of one width), the result on the right, the history in a list that unfolds; no key takes the focus: Enter, Tab, space act on the calculator only | `ui` |
| `rpn_tests.fs` | numbers as text, the stack, each function, errors, typing, history, a new function | |

## Using it

Type a number, `ENTER` (or a space) pushes it; with nothing typed,
`ENTER` duplicates the top of the stack, as on an HP 48. A function works on the
stack and first pushes the number being typed: `3 ENTER 4 +` gives 7.
Keys of the windows: digits and `.`, `+ - * / ^`, `s` swap, `d` drop,
`u` dup, `n` neg, `c` clear, Backspace, Esc to quit.

The two windows have the same pad (`rpn_pad.fs`): ENTER, NEG, SWP and
`<-` on the top row, the digits and the four operations, DUP, `^` and
SQRT, INV. FN shows the other functions on a page of their own, with C (clear)
under SWP and DRP (drop) under `<-`; NEXT turns the pages, MAIN comes
back. The history is folded at first: on the pages of FN the yellow key
HIST (in place of SWP; the key `h` anywhere) unfolds it, and the window
grows. In the SDL2 window the mouse wheel or Up and Down scroll it.

Floats are those of the system: single precision on Lugforth, so seven
digits, six of them shown. A result that is not a number (`5 0 /`,
`-4 sqrt`) leaves the stack as it was and says "math error".

## Adding functions

The functions are a table, filled by `rpn-op!` ( name xt kind ): kind 0
is a constant, 1 a function of one number, 2 of two numbers, 3 a word
that works on the calculator's stack (swap, dup...). Once added, a
function is in the console (`ops`), in the pages of FN of both windows, and
its operations are in the history:

```forth
: f-cube ( f: x -- x^3 )   fdup fdup f* f* ;
s" cube" ' f-cube 1 rpn-op!
```

## The history

Each operation leaves a line (`3 4 + = 7`, `9 sqrt = 3`; the stack words
and the errors leave none). `hist-max` at the top of `rpn.fs` (200) is
the number of lines kept: raise it for a longer history, the oldest line
goes when it is full. `hist# hist@ hist-clear` read and empty it; the
windows show it in a list (`ui`) or on the right (SDL2).

`rpn.fs` and `rpn_console.fs` are read with the layers of Lugforth off
(`layers-base`) by the tests: standard Forth 2012 words only.

## To do

- `ui-button-color` for the `ui` window: a word `( bg fg -- )` for the
  buttons made after it, in IUP (`BGCOLOR`/`FGCOLOR`), the web
  (`background`/`color`) and Haiku, with a fallback in `ports/posix/ui.fs`
  for an older library. It would give back the orange ENTER and the yellow
  HIST (and the colours of the keys: digits blue, operations green,
  `<-` FN C DRP red) that the SDL2 window has, now lost in `ui_rpn.fs`
  since the keys are native buttons. The colours are already in
  `key-rgb` / `key-ink` of `rpn_pad.fs`.

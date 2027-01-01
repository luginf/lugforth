# Hexxataxx (Ataxx and Hexxagon)

Two games of one family, against the computer, on one engine: Ataxx on a
board of 7x7 squares and Hexxagon on a hexagon of 61 cells. The engine is
written with the words of the Forth 2012 standard only.

```sh
lugforth examples/games/hexxataxx/gfx_hexxataxx.fs   # SDL2, with sounds
lugforth examples/games/hexxataxx/ui_hexxataxx.fs    # a native window (make -C ports/iup first)
lugforth examples/games/hexxataxx/hexxataxx_tests.fs # the tests, PASS at the end
```

| file | what | words |
|---|---|---|
| `hexxataxx.fs` | the engine: both boards, moves, search | standard |
| `hexxataxx_play.fs` | the game played with the mouse: choose a piece, then a cell; taking back, sides | standard |
| `gfx_hexxataxx.fs` | the SDL2 window, with sounds | `gfx` |
| `ui_hexxataxx.fs` | the native window: a canvas, a score, radio buttons, a spin box, a table of the moves | `ui` |
| `hexxataxx_tests.fs` | perft counts, rules, passes, the end, the computer, the mouse | |

In the browser: `hexxataxx.html` (the SDL2 version) and
`terminal.html?run=ui_hexxataxx.fs`, from `out/web` after `ninja web`.

## The rules

* Red begins. Each side has pieces in the corners (2 each on the square
  board, 3 each on the hexagon, where 3 cells in the middle are blocked).
* A move takes one of your pieces to an empty cell: at distance 1 it is a
  *clone* (a new piece, the first stays), at distance 2 a *jump* (the
  piece leaves its cell). Every piece of the other color next to the
  cell you reach turns to yours.
* A side that cannot move passes. The game ends when the board is full
  or a side has no piece left; more pieces wins.

In the window, click one of your pieces, then a lit cell: a dot is a
clone, a ring a jump. Keys: `n` new, `u` undo, `f` sides, `t` two
players, `b` the other board, `h` the lights, `1` to `6` the level.

## The engine

* The cells are numbered from 0; two tables per cell hold its neighbors at
  distance 1 and at distance 2, built once from the coordinates of the
  cells and a distance (king distance on squares, hexagonal distance on
  the hexagon). Everything else does not know the shape of the board.
* A move is `to + 64 * from`, `from` being 63 for a clone (the same clone
  made from two pieces is one move). Moves are made and taken back from a
  history that remembers the pieces turned.
* The computer: negamax with alpha-beta on the difference of pieces,
  clones tried before jumps. `level` is the depth (3 by default).
* `perft` counts the positions: 16, 256, 6460, 155888 and 4752684 plies 1
  to 5 on the squares, and 24, 570, 16548, 476262 plies 1 to 4 on the
  hexagon; all of them agree with a second program written in Python.

## Names and credits

Ataxx comes from *Infection* (1988, Dave Crummack and Craig Galley) and
the arcade game *Ataxx* (Leland, 1990); Hexxagon is a game of Argo Games
(1993) on a hexagonal board. The rules of a game are not protected, but
the two names may be trademarks: this one is called Hexxataxx. The
layout of the hexagon (which cells are blocked, where the pieces start)
was written from memory and may differ from the original.

In the window version the panel keeps what is used often, and `o` (or
`OPTIONS`) opens a menu over the board for the rest; `p` or the menu puts
the panel under the board, as a phone held upright wants it.

# Mortelle

A strategy game of two sides on a diamond-shaped board, against the
computer. The engine is written with the words of the Forth 2012
standard only.

```sh
lugforth examples/games/mortelle/gfx_mortelle.fs    # SDL2, with sounds
lugforth examples/games/mortelle/ui_mortelle.fs     # a native window (make -C ports/iup first)
lugforth examples/games/mortelle/mortelle_tests.fs  # the tests, PASS at the end
```

| file | what | words |
|---|---|---|
| `mortelle.fs` | the engine: board, moves, search | standard |
| `mortelle_play.fs` | the game played with the mouse: choose a piece, then a cell; building, taking back, sides | standard |
| `gfx_mortelle.fs` | the SDL2 window, with sounds; black and white with outlines by default, `c` for colors, `r` for the rules (also the web page `mortelle.html`) | `gfx` |
| `ui_mortelle.fs` | the native window: a canvas, the Structures, radio buttons, a spin box, a table of the moves | `ui` |
| `mortelle_tests.fs` | cells, every piece, takes, buildings, the end, the computer, the mouse | |

## Where it comes from

The AlephNet Archive (<https://alephnetarchive.org/mortelle>) shows
"Mortelle (1958, Hecate Software, Doorway OS 2.0)", an abandonware
played in a browser emulator called Doorframe v0.62. It is a fiction:
the page is one HTML file in which "Doorframe" is JavaScript drawing a
388x448 canvas with an EGA palette, a rules engine (written as a port of
a Python `rules.py`), a small neural network for the computer player
(with a memory of your habits kept in the browser) and the sounds of a PC
speaker and an AdLib card. No real Doorway OS, no DOS behind it.

**Who and under which license?** The page gives no name of a person,
and no license for the code or the pictures. The only names are made
up: "Hecate Software" (the screen says "COPYRIGHT (C) 1958 HECATE
SOFTWARE") and the archive itself, which calls itself a "Registered
Cascadian Public Service Corporation" and a repository of "public domain
works and abandonware". So nothing here is copied from the page: this
port has its own code, its own drawings, and takes only the rules, which
the help of the page states in words. The names of the pieces are the
ones of the page.

The first version of this port was written from the text of the page
alone, and guessed the board. The page carries its rules engine, read
afterwards: the rules below are its rules, so the starting position, the
moves, the captures and the end of the game are now the real ones. Only
the computer is ours (a search, not a network that learns).

## License and credits

The rules, the names of the pieces and the idea of the game come from
the page <https://alephnetarchive.org/mortelle> ("Mortelle (1958),
Hecate Software, Doorway OS 2.0", collection "Abandonware" of the
AlephNet Archive). The game itself shows "COPYRIGHT (C) 1958 HECATE
SOFTWARE" and the archive says it is "the Globe's biggest repository of
public domain works and abandonware". There is no license text on the
page, and everything above is fiction, but that is the notice it gives,
kept here with the address. The code and the drawings of this folder
are new: Copyright 2026 Luginfo10, Apache License 2.0 (see `NOTICE`).

What the page says (its help text):

* a diamond of 41 cells, two sides, red first;
* nine pieces each: 1 Monarch, 3 Monsters, 3 Masons, 2 Ministers;
* the Masons build Structures, only when their Monarch is next to them,
  on any empty neighboring cell; the Monsters destroy Structures, their
  own too;
* the Ministers move one or two cells in a straight line and jump
  over Structures and pieces; the Monarch moves one cell in any
  direction and cannot take other pieces;
* the aim: more Structures when the Monarch of one side is taken; a
  tie goes to the side that took it;
* keys B build, U undo, N new game, H help.

## The rules

* The board has the cells with `|x| + |y| <= 4`: 41 cells in 9 rows
  (1, 3, 5, 7, 9, 7, 5, 3, 1). Red is at the bottom and begins, blue at
  the top. Each side starts with the Monarch on its tip, the three
  Masons in front of it, then a row of Minister, three Monsters,
  Minister.
* **Monarch**: one step in the 8 directions, to an empty cell. It takes
  nothing.
* **Monster**: one step diagonally, to an empty cell, onto a piece of
  the other side (taken) or onto any Structure (destroyed, its own too).
* **Mason**: one step diagonally, to an empty cell or onto a piece of the
  other side (taken); or, staying where it is, it *builds* a Structure
  on any empty neighbor (8 directions) when **its own** Monarch is in
  one of its 8 neighbors. The Structure belongs to the side that built
  it. As the Mason and the Monster only go diagonally, they stay on
  cells of one color: only the Monarch and the Ministers change it.
* **Minister**: one or two cells in a straight line (8 directions),
  jumping over anything, onto an empty cell or a piece of the other
  side (taken). Never onto a Structure.
* A Structure blocks the pieces, except the jump of a Minister and the
  Monster that destroys it.
* A side that cannot move passes.
* **The end**: a Monarch is taken. The side with more Structures wins,
  and a tie goes to the side that took the Monarch, so taking it while
  behind **loses**. The game also ends when neither side can move, and
  after 200 plies (moves and passes, `plies-limit`): the Structures
  decide, a tie is a draw.

## In the window

Click one of your pieces, then a lit cell: a dot is a step, a ring
a piece taken, a second ring a Structure destroyed. For a Mason, `b`
(or a right click in the SDL2 window, the Build button in the `ui`
window, or a second click on the Mason) lights the cells where it
builds, shown as squares.

Keys: `n` new, `u` undo, `f` sides, `t` two players, `b` build, `h` the
lights, `1` to `6` the level.

## The engine

* A square holds `kind * side`: 1 Monarch, 2 Monster, 3 Mason, 4
  Minister, 5 Structure; red is positive, blue negative. The cells are
  numbered from 0, row by row. The neighbors of every cell, one and two
  steps away in the 8 directions, are tables built once.
* A move is `to + 64 * from`, plus 4096 for a building. A move taken
  back restores what it took or destroyed from a short history.
* The count of Monarchs and Structures of each side is kept up to date
  by `make-move` and `unmake-move`, so the end of the game costs nothing
  in the search.
* The computer: negamax with alpha-beta; the moves that take, destroy or
  build are tried first. The score of a leaf is the material (a
  Structure 100, a Monster or a Minister 40, a Mason 30) and a little
  for a Mason beside its Monarch; the end of the game is exact (the
  count of Structures), so the computer does not take your Monarch when
  that would lose. `level` is the depth (3 by default); level 3 answers
  in about a second at the start of a game.
* `perft` counts the positions: 18, 324 and 7506 plies 1 to 3. The 18
  moves of the start are worked out by hand; there is no other program
  to compare with, so plies 2 and 3 only guard against a change.

In the window version the panel keeps what is used often, and `o` (or
`OPTIONS`) opens a menu over the board for the rest; `p` or the menu puts
the panel under the board, as a phone held upright wants it.

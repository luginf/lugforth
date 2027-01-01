# Reversi (Othello)

Reversi on 8x8, against the computer, three times: in a terminal, in an
SDL2 window, and in a native window. The engine is the same, written
with the words of the Forth 2012 standard only.

```sh
lugforth examples/games/reversi/reversi_console.fs   # the terminal
lugforth examples/games/reversi/reversi_cursor.fs    # the terminal, played with the arrow keys
lugforth examples/games/reversi/gfx_reversi.fs       # SDL2, with sounds
lugforth examples/games/reversi/ui_reversi.fs        # a native window (make -C ports/iup first)
lugforth examples/games/reversi/reversi_tests.fs     # the tests, PASS at the end
```

| file | what | words |
|---|---|---|
| `reversi.fs` | the engine: rules, moves, search | standard |
| `reversi_console.fs` | the game in a terminal, moves typed as `d3` | standard |
| `reversi_cursor.fs` | the terminal again, with a cursor: arrows (or hjkl), Enter plays, the `+` are your moves, `[ ]` the last move (ANSI escapes, `key?`) | standard + ANSI |
| `reversi_play.fs` | the game played with the mouse: the last move, the discs turned, taking back, sides | standard |
| `gfx_reversi.fs` | the SDL2 window, with sounds | `gfx` |
| `ui_reversi.fs` | the native window: a canvas, a score, radio buttons, a spin box, a switch, a table of the moves | `ui` |
| `reversi_tests.fs` | perft counts, rules, passes, the computer, the console, the mouse | |

In the browser: `reversi.html` (the SDL2 version), and
`terminal.html?run=reversi_console.fs` or `?run=ui_reversi.fs`, from
`out/web` after `ninja web` (on the site: Try it, more demos).

## The rules

* Black begins. A move puts a disc on an empty square so that, in at
  least one of the 8 directions, a run of discs of the other color ends
  on a disc of yours: they all turn over. A move must turn a disc.
* A side that cannot move passes. The game ends when neither side can
  (the board is often full); more discs wins, the same number is a draw.

## The engine

* A board of 10x10: the border holds "off board", so a run stops by
  itself. Discs: 1 black, -1 white. The squares are numbered 0 to 63 from
  the top left, row by row; a move is written `d3` (column a to h, row 1
  to 8 from the top).
* The perft counts of the start position are right to depth 7 (4, 12,
  56, 244, 1396, 8200, 55092).
* The search: alpha-beta, a position scored by the weights of the
  squares (corners high, the squares beside them low) and by the
  mobility; a pass inside the search is a move; the last 6 squares are
  played to the end, exactly.
* `level` is the depth, in plies: 1 to 8. Level 4 answers at once; level
  8 takes a few seconds in the middle of a game.
* A pass is played by the engine (`settle`), and kept in the history so
  that taking back works across it.

## Playing

Terminal: type a square, `d3`. `help` lists the commands: `moves`,
`hints` (a `+` on the squares where you can play), `undo`, `new`,
`black`, `white`, `two`, `go`, `level N`, `board`, `quit`.

Windows: click a square where you can play; the dots show them (`h`
hides them). The last move has a yellow mark, the discs it turned a red
one. SDL2: `n` new game, `u` undo, `f` change sides, `t` two players,
`1` to `8` the level, Esc quits. The native window has menus and buttons
for the same, a dark mode, and its board follows the size of the window.
At its right: the score (a frame and a bar), radio buttons for the side, a
spin box for the level, a switch for the dots, and tabs with the table of
the moves (two a row, d3 c5...) and a short help. The discs that turn over
flip in a tenth of a second (`flip-width` in `ui_reversi.fs`). The menu Game
has New game, Undo, Play as (black, white, two players), Level (1 to 8) and
Quit; the menu View has Show right panel, Show animation, Show the moves, Board
(green felt, walnut, marble, blue: `board_themes.fs`), Discs (black and white,
red and yellow, wood) and Dark mode. The choices are kept between runs.

In the window version the panel keeps what is used often, and `o` (or
`OPTIONS`) opens a menu over the board for the rest; `p` or the menu puts
the panel under the board, as a phone held upright wants it.

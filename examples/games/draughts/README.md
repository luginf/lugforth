# Draughts

International draughts, on a board of 10x10 (the French rules are the
same), against the computer, three times: in a terminal,
in an SDL2 window, and in a native window. The engine is the same,
written with the words of the Forth 2012 standard only.

```sh
lugforth examples/games/draughts/draughts_console.fs   # the terminal
lugforth examples/games/draughts/draughts_cursor.fs    # the terminal, played with the arrow keys
lugforth examples/games/draughts/gfx_draughts.fs       # SDL2, with sounds
lugforth examples/games/draughts/ui_draughts.fs        # a native window (make -C ports/iup first)
lugforth examples/games/draughts/draughts_tests.fs     # the tests, PASS at the end
```

In the browser: `draughts.html` (the SDL2 version), and
`terminal.html?run=draughts_console.fs` or `?run=ui_draughts.fs`, from
`out/web` after `ninja web` (on the site: Try it, more demos).

| file | what | words |
|---|---|---|
| `draughts.fs` | the engine: rules, moves, search | standard |
| `draughts_console.fs` | the game in a terminal, moves typed as `32-28` | standard |
| `draughts_cursor.fs` | the terminal again, with a cursor: arrows, Enter takes a piece and shows its squares (and the pieces a capture takes), Enter plays, Tab chooses between two ways to the same square (ANSI escapes, `key?`) | standard + ANSI |
| `draughts_play.fs` | the game played with the mouse: the piece taken, taking back, sides | standard |
| `gfx_draughts.fs` | the SDL2 window, with sounds | `gfx` |
| `ui_draughts.fs` | the native window: menus, buttons, a canvas | `ui` |
| `../board_themes.fs` | the boards of the native window, shared with chess | `ui` |
| `draughts_tests.fs` | perft counts, rules, the computer, the console, the mouse | |

## The rules

* White begins. A man moves one square forward on a diagonal, and takes
  forward and backward. A king flies along a diagonal, takes from a
  distance and lands on any free square beyond.
* Taking is compulsory, and the sequence that takes the most pieces must
  be played (a king counts as a man). The pieces taken leave the board at
  the end of the sequence and cannot be jumped twice.
* A man becomes a king when it ends its move on the last row: passing
  through it during a capture is not enough.
* A side that cannot move, or has no piece left, loses. Draws: 25 moves
  of each side with kings only, without a capture or a man moved; a
  king against a king. Not done: the repetition of a position and the
  endings of 16 moves.

## The engine

* A board of 12x12: the border holds "off board", so a move stops by
  itself. Pieces: 1 a man, 2 a king, positive for white, negative for
  black. The squares are numbered 1 to 50 (Manoury), 1 to 5 the top row,
  black's side.
* Every capture sequence is found by a search of its own, which marks
  the pieces taken; only the longest ones are kept, without twins.
* The perft counts of the start position are right to depth 7 (9, 81,
  658, 4265, 27117, 167140, 1049442).
* The search: alpha-beta with iterative deepening; the captures are
  searched to the end at the leaves, as they are forced. The evaluation
  counts the men (more as they go up), the kings (320) and the middle.
* `level` is the depth, in half moves: 1 to 10. On a PC level 6 answers
  in about a second, level 8 in a few seconds.

Positions are written in the FEN of PDN: `W:W31-50:B1-20`, `K` before
the square of a king (`setup`; the console has `fen`).

## Standard Forth only

`draughts_tests.fs` reads `draughts.fs`, `draughts_console.fs` and
`draughts_play.fs` one line at a time and evaluates each line with the
layers of Lugforth off (`layers-base`): a word that is not in the
standard is not found and the test fails.

## Playing

Terminal: type a move by its squares, `32-28`, or `28x19` for a capture
(`28x17x39` for a longer one: the first and last squares count).
`help` lists the commands: `moves`, `numbers` (the numbers of the
squares), `undo`, `new`, `white`, `black`, `two`, `go`, `level N`,
`board`, `fen TEXT`, `quit`.

Windows: click a piece, then the square where it ends; the dots show
them, and a capture is played whole. The last move is tinted, and the
squares of the pieces it took. SDL2: `n` new game, `u` undo, `f` change
sides, `t` two players, `1` to `8` the level, `w` the board "wobbly", Esc quits; a move, a
capture, a new king and the end of the game have their sounds. The
native window has menus and buttons for the same. Its pieces are drawn
smooth at any size: its board follows the size of the window (in the browser, drag the corner at the bottom
right), and its menu Board chooses among seven boards: Classic, Green,
Blue, Slate, Walnut (with the grain of the wood), Marble and Original
(the colours of QARANTA, a dark frame); `c` takes the next one. An eighth
board, "Wobbly" (also `w` in the SDL2 window), is wood with a small
cross, dark or white, on each corner: every line is straight, yet the
board seems to ripple. The
menus tick what is chosen; Help has the rules in detail and a link to
the website.

Without a mouse (`gfx_draughts.fs` and `ui_draughts.fs`): the first arrow shows a gold cursor, the next
ones move it, and space clicks its square: a piece, then the square where
it goes. A click of the mouse puts the cursor away.
The cursor keeps to the dark squares: left and right go to the next one
of the row, up and down to the neighbour in the next row.

In the window version the panel keeps what is used often, and `o` (or
`OPTIONS`) opens a menu over the board for the rest; `p` or the menu puts
the panel under the board, as a phone held upright wants it.

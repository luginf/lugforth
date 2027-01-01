# Chess

A game of chess against the computer, three times: in a terminal, in
an SDL2 window, and in a native window. The engine is the same, written
with the words of the Forth 2012 standard only.

```sh
lugforth examples/games/chess/chess_console.fs   # the terminal
lugforth examples/games/chess/chess_cursor.fs    # the terminal, played with the arrow keys
lugforth examples/games/chess/gfx_chess.fs       # SDL2: pictures and sounds
lugforth examples/games/chess/ui_chess.fs        # a native window (make -C ports/iup first)
lugforth examples/games/chess/chess_tests.fs     # the tests, PASS at the end
```

In the browser: `chess.html` (the SDL2 version), and
`terminal.html?run=chess_console.fs` or `?run=ui_chess.fs`, from
`out/web` after `ninja web` (on the site: Try it, more demos).

| file | what | words |
|---|---|---|
| `chess.fs` | the engine: rules, moves, search | standard |
| `chess_console.fs` | the game in a terminal, moves typed as `e2e4` | standard |
| `chess_cursor.fs` | the terminal again, with a cursor: arrows, Enter takes a piece and shows its moves, Enter plays (ANSI escapes, `key?` for the arrows) | standard + ANSI |
| `chess_art.fs` | pictures of the pieces (12x12) and a font of 3x5 | standard |
| `chess_art_vec.fs` | the pieces as shapes, drawn at any size: the skin "vector" of `ui_chess.fs` | standard |
| `chess_play.fs` | the game played with the mouse: the piece taken, taking back, sides | standard |
| `gfx_chess.fs` | the SDL2 window, with sounds | `gfx` |
| `ui_chess.fs` | the native window: menus, buttons, a canvas | `ui` |
| `gl_chess.fs` | the board in 3D (OpenGL ES 3.0 through SDL2, WebGL 2 in the browser): pieces turned on a lathe, a drag turns the board; the keys of the SDL2 one | `opengl` |
| `../board_themes.fs` | the boards of the native window, shared with draughts | `ui` |
| `chess_tests.fs` | perft counts, rules, the computer, the console, the mouse | |

## The engine

* A 10x12 mailbox: the border squares hold "off board", so a knight or
  a rook stops by itself. Pieces are 1 to 6 (pawn to king), positive
  for white, negative for black.
* Every rule but the repetition of a position: castling, en passant,
  promotion to any piece, checkmate, stalemate, the 50 moves rule,
  insufficient material.
* The moves are generated, made and taken back on a stack; a move that
  leaves the king in check is dropped. The counts of perft on the
  usual test positions are right (start position, "Kiwipete" and
  three others).
* The search: alpha-beta with iterative deepening, the captures and
  promotions searched to the end at the leaves, the best looking moves
  first (promotions, then the largest piece taken by the smallest one).
  The evaluation is the material and the tables of the "simplified
  evaluation function" of the chess programming wiki, kept up to date
  at each move.
* `level` is the depth, in half moves: 1 to 6. Level 3 answers at once,
  level 4 in about a second, level 5 in a few seconds in the middle of
  a game, on a PC.

Words for another front end: `new-game`, `fen!`, `side`, `piece@`,
`legal`, `legal-move`, `make-move`, `unmake-move`, `>move`, `move>s`,
`think`, `outcome`, `in-check?` (see the top of `chess.fs`).

## Standard Forth only

`chess_tests.fs` reads `chess.fs`, `chess_console.fs`, `chess_art.fs`
and `chess_play.fs` one line at a time and evaluates each line with the
layers of Lugforth off (`layers-base`): a word that is not in the
standard is not found and the test fails. The console therefore runs in
another Forth 2012 too, given `include` (it is in the FILE word set).

## The terminal

Moves are typed as two squares: `e2e4`, `e1g1` to castle, `e7e8n` to
promote to a knight (a queen when nothing is said). `help` lists the
commands: `moves`, `undo`, `new`, `white`, `black`, `two` (two players),
`go`, `level N`, `board`, `fen TEXT`, `quit`.

## The windows

Click a piece, then the square where it goes: dots show the moves, the
last move is tinted. SDL2: `n` new game, `u` undo, `f` change sides,
`t` two players, `1` to `6` the level, `q r b k` the piece a pawn
becomes, `w` the board "wobbly", Esc quits; a move, a capture, a check and the end of the game
have their sounds. A red frame shows a king in check, in both windows.
The native window has the same as menus and buttons (the keys too), and
plays its move just after showing yours. Its board follows the size of
the window (in the browser, drag the corner at the bottom right). Its
menu Pieces chooses the pictures: "Vector", the default, or "Pixels"
(the 12x12 of the SDL2 window, a whole number of times as large); `s`
switches. Its menu Board chooses among seven boards: Classic, Green,
Blue, Slate, Walnut (with the grain of the wood), Marble and Original
(the colours of QARANTA, a dark frame with a-h and 1-8); `c` takes the
next one. An eighth board, "Wobbly" (also `w` in the SDL2 window), is
wood with a small cross, dark or white, on each corner: every line is
straight, yet the board seems to ripple (an illusion of the kind of
Kitaoka's; the colour of a cross goes by the diagonal, round every 8
corners). The menus tick what is chosen; Help has the rules in detail
and a link to the website.

The vector pieces of `chess_art_vec.fs` are lists of circles,
ellipses, rectangles, polygons and lines on a square of 360 units,
drawn at the size of the square in three passes: the shapes a little
larger in the color of the outline, the shapes in the color of the
inside, then the lines of the details. Every shape becomes a polygon,
so the front end only gives two words: fill a polygon (`vpolygon`, in
sixteenths of a pixel) and set the ink (`vink`). In `ui_chess.fs` the
polygon is `ui-polygon`, which smooths the edges.

Without a mouse (`gfx_chess.fs`, `ui_chess.fs` and `gl_chess.fs`): the first arrow shows a gold cursor, the next
ones move it, and space clicks its square: a piece, then the square where
it goes. A click of the mouse puts the cursor away.
In 3D the board is turned by a drag, or by `a` `d` `w` `s` (`z` for `w`
on a French keyboard): the arrows are the cursor's.

In the window version the panel keeps what is used often, and `o` (or
`OPTIONS`) opens a menu over the board for the rest; `p` or the menu puts
the panel under the board, as a phone held upright wants it.

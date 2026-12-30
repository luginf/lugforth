# The Royal Game of Ur

A race of two sides against the computer, on the board of 20 squares found
at Ur (some 4500 years old). The engine is written with the words of the
Forth 2012 standard only.

```sh
lugforth examples/games/ur/gfx_ur.fs    # SDL2, with sounds
lugforth examples/games/ur/ui_ur.fs     # a native window (make -C ports/iup first)
lugforth examples/games/ur/gl_ur.fs     # in 3D (SDL2 and OpenGL ES 3.0)
lugforth examples/games/ur/ur_tests.fs  # the tests, PASS at the end
```

| file | what |
|---|---|
| `ur.fs` | the engine: rules, dice, the computer |
| `ur_play.fs` | the game played with the mouse: rolling, choosing, taking back, sides |
| `ur_art.fs` | the drawings: boards, pieces, dice |
| `gfx_ur.fs` | the SDL2 front end |
| `ui_ur.fs` | the native window |
| `gl_ur.fs` | the 3D board, with the drawings of `ur_art.fs` on the squares |
| `ur_tests.fs` | tests of the engine and of the mouse game |

## Rules

The game is lost in part: these are the reconstruction of Irving Finkel
(British Museum), as it is played today. Other reconstructions exist
(another path, more dice throws); they are not done here. Background:
[Wikipedia](https://en.wikipedia.org/wiki/Royal_Game_of_Ur).

- Each side has 7 pieces and a path of 14 squares: 4 in its own row, the
  8 of the middle row (shared), then the 2 last squares of its own row.
- Four tetrahedral dice, two corners of each marked: the roll is the
  number of marked corners up, 0 to 4 (1, 4, 6, 4, 1 chances in 16).
- One roll moves one piece: a new one in, or one on the board. Never onto
  a piece of your own. You must move when you can; a roll of 0, or no
  possible move, loses the turn.
- Landing on the other side in the middle row sends its piece back.
- The rosettes are the squares 4, 8 and 14 of each path: landing there,
  roll again. A piece on the middle rosette (8) cannot be taken.
- A piece leaves the board with the exact roll. The first side with its 7
  pieces out wins.

## Playing

Roll (space), then click a lit piece, or the square with a dot where it
goes. When several pieces can move, each one and its square have their
own colour (green, blue, magenta...). The two boxes in your row are not squares of the board: a new piece
enters from the first (the start box), a piece leaves by the second (the
out box). With the mouse (or a finger), a click on the dice rolls, and
the lines of the SDL2 panel do what they say (but Esc). On the web:
`ur.html` (SDL2) and `terminal.html?run=ui_ur.fs`. The dice stand by the side that threw them: under the board for white,
over it for black (right and left when the board is upright). They stay
there, with their value, until the other side rolls: click them, or your
side of the board (marked ROLL; in the window, four empty dice). When no piece can move, yours or the computer's, the dice stay on the
screen with their roll until you click (or space): then the turn is lost.
`r` shows a presentation of the game, then the
rules with the two paths drawn (in the window, in the fonts of the system).
`u` takes back your last choice; the dice then give the same
rolls again, so it is not a way to try another one.

The computer looks a few turns ahead over all the rolls (expectiminimax),
level 1 to 4 (3 at first).

`b` changes the board: the one of Ur (its drawings redrawn after the board
kept at the British Museum), a plain ivory one and a wooden one, where only
the rosettes are drawn, and the drawings of Ur in black and white. `p` turns the board upright (8 rows of 3 squares),
for a phone, or flat again; in the window, also the menu View. Upright is
the flat board turned a quarter: white's row, at the bottom, goes to the
left. `m` mirrors the board (white on top, or on the right). In the window
the panel at the right is closed at first: menu View, Side panel; its cross
closes it (the other games with a panel do the same). On the web,
`ur.html` starts upright when the screen is taller than wide, and so does
the window version on a phone, with the panel under the game (in the Android
app, no panel: the level is in the menu Game).

In 3D (`gl_ur.fs`; on the web `gl_ur.html`), a drag or the arrows turn
the board; click anywhere (or space) to roll, then click a piece or a
square. One button, Options, does the
rest (rules, new, undo, players, sides, level, board, mirror, lights,
view, waiting pieces small or piled), so that a phone or a
tablet needs no keyboard; the keys of the SDL2 game work too, but `p`.

# Hnefatafl

The board game of the Norse, on 11x11 with the rules of Fetlar, against
the computer: in a terminal, in an SDL2 window, in a native window or
in 3D. You have the king at first;
the attackers, the computer, begin.

```sh
lugforth examples/games/hnefatafl/hnefatafl_console.fs   # the terminal
lugforth examples/games/hnefatafl/gfx_hnefatafl.fs       # SDL2, with sounds
lugforth examples/games/hnefatafl/ui_hnefatafl.fs        # a native window (make -C ports/iup first)
lugforth examples/games/hnefatafl/gl_hnefatafl.fs        # 3D (OpenGL ES 3.0)
lugforth examples/games/hnefatafl/hnefatafl_tests.fs     # the tests, PASS at the end
```

| file | what | words |
|---|---|---|
| `hnefatafl.fs` | the engine: rules, moves, search | standard |
| `hnefatafl_play.fs` | the game played with the mouse or the arrows | standard |
| `hnefatafl_rules.fs` | the rules in text, shown by the four front ends | standard |
| `hnefatafl_console.fs` | the game in a terminal, moves typed as `d11-d9` | standard |
| `gfx_hnefatafl.fs` | the SDL2 window | `gfx` |
| `ui_hnefatafl.fs` | the native window: menus, buttons, seven boards | `ui` |
| `gl_hnefatafl.fs` | the 3D board | `opengl` |

## The rules

* 24 attackers along the edges, the king and 12 defenders in the middle.
  The attackers begin.
* Every piece moves like the rook of chess. Only the king may stop on the
  throne (the centre) or on a corner; the others may cross the empty
  throne.
* A piece is taken when the other side closes it between two of its
  pieces, or between one and a corner or the empty throne. Moving between
  two enemies is safe. The king takes too.
* The king is taken when four attackers surround it, or three and the
  empty throne. On the edge it cannot be taken.
* The king wins by reaching a corner. The attackers win by taking it, or
  by surrounding all the defenders. A side that cannot move loses.
* Draws: the same position three times, or 100 half moves without a
  capture. (Not done: the exit forts of the Copenhagen rules.)

## Playing

Click a piece, then the square where it goes; the dots (rings in 3D) show
them. The last move is tinted. `n` new game, `u` undo, `f` change sides,
`t` two players, `1` to `5` the level (3 at first), `r` the rules, Esc
quits (in the native window: menus and a Rules button; in the terminal:
`help`, `rules`). Without a
mouse, the arrows show and move a gold cursor, and space clicks. In 3D,
drag to turn the board, or use `a` `d` `w` `s`.

## The engine

Alpha-beta with iterative deepening, the captures and the moves of the
king searched first. The evaluation counts the men, the ways of the king
to the edge and to the corners, and the attackers against the king.
`level` is the depth in half moves. Moves are written `d11-d9`: the files
a to k from the left, the ranks 1 to 11 from the bottom.

In the window version the panel has `NEW`, `UNDO` and `OPTIONS`; the
menu (`o`, then arrows, Space and Escape, or a click) holds the players,
the sides, the level, the panel under the board, and the rules. In the 3D
version the `-` and `+` buttons zoom the board.

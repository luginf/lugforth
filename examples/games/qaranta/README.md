# QARANTA

QARANTA is a game for two players invented by Steve Gardner
(explaya): <https://qarantagame.itch.io/qaranta>. This is a
non-commercial port to Lugforth, against the computer, in a window of
the `ui` words (in the browser, and with IUP or Haiku on the desktop), or
in an SDL2 window.

> Qaranta Game Rules & Pen-and-Paper Sheet (c) 2026 Steve Gardner
> (explaya) - Licensed under CC BY-NC 4.0 (Non-commercial fan ports &
> print sharing permitted with attribution).

The code here is new (no code of the original game is used), and the
whole folder is under the licence of the rules, CC BY-NC 4.0
(<https://creativecommons.org/licenses/by-nc/4.0/>), not the Apache
License 2.0 of the rest of Lugforth: share and adapt it with
attribution, never for a commercial purpose (see `NOTICE`).

```sh
lugforth examples/games/qaranta/ui_qaranta.fs      # a window (make -C ports/iup first)
lugforth examples/games/qaranta/gfx_qaranta.fs     # SDL2: n new, u undo, f sides, t two players, 1-5 level
lugforth examples/games/qaranta/gl_qaranta.fs      # 3D with the opengl words: drag turns the board
lugforth examples/games/qaranta/qaranta_tests.fs   # the tests, PASS at the end
```

In the browser: `terminal.html?run=ui_qaranta.fs` from `out/web`
after `ninja web` (on the site: Try it, more demos).

| file | what | words |
|---|---|---|
| `qaranta.fs` | the engine: rules, moves, search; draws nothing | standard |
| `qaranta_play.fs` | the game played by pointing at squares: the piece taken, the last move, taking back, sides, squares on the screen | standard |
| `ui_qaranta.fs` | the window: menus, buttons, a canvas; only draws and listens | `ui` |
| `gfx_qaranta.fs` | an SDL2 window: tokens in colour, the dots of the moves left under each piece, the voids, the last move framed; keys and mouse | `gfx` |
| `gl_qaranta.fs` | the board in 3D (OpenGL ES 3.0 through SDL2): blocks for the squares, a solid for each piece, a collapsed square sinks; a click is found by projecting the squares; same keys as the SDL2 one, arrows and the mouse turn the board | `opengl` |
| `../board_themes.fs` | the boards, shared with chess and draughts | `ui` |
| `qaranta_tests.fs` | rules, the end of a game, the computer, the pointing game | |

The engine and the pointing game do not know how they are shown: an
SDL2 window (as `gfx_draughts.fs`) or a terminal (as
`draughts_console.fs`, `draughts_cursor.fs`) would be a new front end
on the same two files. `qaranta_tests.fs` reads them with the layers of
Lugforth off (`layers-base`): a word outside the Forth 2012 standard
fails the test.

## The rules

From the pen and paper sheet of the author, and the moves of his game
where the sheet says nothing.

* An 8x8 board. White: Diamond a1, Triangle c2, Square e3, Circle g4;
  black: Diamond h8, Triangle f7, Square d6, Circle b5 (the same turned
  round). White moves first.
* A turn: slide one of your pieces any number of free squares in one of
  its directions. It cannot jump over a piece or a void. No captures.
  * Diamond (+): up, down, left, right.
  * Square (x): the four diagonals.
  * Circle (o): the eight directions.
  * Triangle: forward, left and right, never backward (forward is
    toward the other side).
* The square a piece leaves collapses: a void for the rest of the game,
  that nothing enters or crosses.
* Each piece moves 7 times at most (its stamina).
* The side that has no legal move on its turn loses. A game lasts 56
  half moves at most; there are no draws.

Not done: the options of the original app (the pie rule, wildcards,
puzzles, online play, its six levels of computer).

## Playing

Click one of your pieces: the dots show where it can go; click one of
them. Click the piece again to put it down. The dots under a piece are
the moves it has left, and the line under the board gives them all
(`+7 ^7 x7 o7`, `v` for the black Triangle). The two squares of the
last move, the one it left and the one it reached, are framed in
amber. Keys: `n` new game, `u` undo, `f` change sides, `t` two
players, `1` to `5` the level, `c` the next board, `p` the next
pieces. The menus give the same, with a tick on what is chosen (the
side you play, Two players, the level, the board, the pieces), and
Help the rules and the credits (its addresses are links in the
browser).

The menu Pieces: Colour (tokens, white in red and black in blue),
Black and white (tokens, black shapes on white, white on black), Ink
(the bare shapes, larger, as drawn on the paper sheet: white edged with
black, black edged with white), Original (flat shapes, the moves left as
a figure). The menu Board has, beside the boards of chess and draughts,
Original: the colours of the game of the author, a frame with the files
and ranks, collapsed squares in orange, a ghost of the piece on the
square it has just left. Both are drawn by our own code, after the look
of that game; nothing of its files is used.

## The engine

* A 10x10 grid: the border is "off the board", so a slide stops by
  itself on a border, a void or a piece. Pieces 0 to 7, white 0 to 3,
  in the order Diamond, Triangle, Square, Circle; squares 0 to 63, row
  0 at the top.
* A move is a number: piece, from and to; `make-move` and
  `unmake-move` keep a history, so the search and the undo of the game
  are the same words.
* A piece that cannot move now never will: its neighbours are voids,
  the border, or pieces that leave a void when they go. The evaluation
  counts, for each side, the moves it may still make: for each piece
  the smaller of its stamina and the free squares it can reach in
  several moves (a flood fill along its own directions), plus the moves
  it has now.
* The search: alpha-beta (negamax) with iterative deepening, the root
  moves sorted by the depth before, a history of the moves that cut,
  and a null window for all but the first move.

## The levels

`level` (1 to 5, menu Level, keys `1` to `5`) takes a line of the
table `strengths` in `qaranta.fs`: a depth of search, in half moves,
and a noise. With noise, the last depth scores every root move exactly,
a random number from 0 to the noise is added to each score, and the
highest sum is played: a move within about that much of the best may
be played instead (the unit is 1/16 of a move left, so 40 is about two
and a half moves). The idea comes from the original game, whose
weaker computers blend a shorter search with evaluation noise and a
temperature on the choice of the move.

| level | depth | noise | the next level wins | first reply, PC / Chromium |
|---|---|---|---|---|
| 1 | 1 | 40 | 32 games of 40 | instant |
| 2 | 1 | 0 | 27 of 40 | instant |
| 3 | 2 | 0 | 24 of 40 | 0.02 s / under 0.1 s |
| 4 | 3 | 0 | 26 of 30 | 0.4 s / under 1 s |
| 5 | 4 | 0 | | 1.5 s / 5.5 s |

How it was measured: matches of one setting against another from 20
openings (15 for depth 4), each played twice, once with each colour.
An opening is 4 random half moves, so that the games differ: without
them two settings play the same game again and again, and a match of
ten games is one game counted ten times (the first figures of this
README were of that kind). The script is not kept in the repository: it plays
`think` against `think` with `level` 0 and `search-depth` / `noise` set
by hand.

What the matches showed:

* Depth makes the main steps: depth 2 beats depth 1 in 27 games of 40,
  3 beats 2 in 24 of 40, 4 beats 3 in 26 of 30 (35 of 40 in a first
  run). The step from 2 to 3 is the smallest.
* Noise weakens in proportion: at depth 2 a noise of 24 loses 22 games
  of 40 to the same depth without it (no real change), 60 loses 34 of
  40; at depth 1 a noise of 40 loses 32 of 40. Depth 2 with noise 24 is
  no better than depth 1 (19 of 40), so the levels above 1 have none.
* Searching to the very end once the stamina left is small (tried with
  a horizon of 10 and 12 at depths 2, 3 and 4) changed no move at all:
  by then the evaluation, which counts the moves left, is already
  exact enough. It was taken out.
* The colours: with the same setting on both sides white wins 65 % of
  the openings at depth 1, 45 % at depth 2, 40 % at depth 3, and all
  of them at depth 4 (10 openings). The game itself may favour one side;
  the original app offers the pie rule for that (not done here).
* Depth 5 is too slow for the browser (35 s for the first reply), and
  the matches against depth 4 were not run.

Ideas left: the pie rule; a book of openings for level 5, as the
original has; a noise that shrinks as the game goes on, so that the
weak levels do not throw away won endings.

In the window version the panel keeps what is used often, and `o` (or
`OPTIONS`) opens a menu over the board for the rest; `p` or the menu puts
the panel under the board, as a phone held upright wants it.

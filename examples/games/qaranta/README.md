# QARANTA

QARANTA is a game for two players invented by Steve Gardner
(explaya): <https://qarantagame.itch.io/qaranta>. This is a
non-commercial port to Lugforth, against the computer, in a window of
the `ui` words (in the browser, and with IUP or Haiku on the desktop).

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
lugforth examples/games/qaranta/qaranta_tests.fs   # the tests, PASS at the end
```

In the browser: `terminal.html?run=ui_qaranta.fs` from `out/web`
after `ninja web` (on the site: Try it, more demos).

| file | what | words |
|---|---|---|
| `qaranta.fs` | the engine: rules, moves, search; draws nothing | standard |
| `qaranta_play.fs` | the game played by pointing at squares: the piece taken, the last move, taking back, sides, squares on the screen | standard |
| `ui_qaranta.fs` | the window: menus, buttons, a canvas; only draws and listens | `ui` |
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
players, `1` to `4` the level, `c` the next board, `p` the next
pieces. The menus give the same (Two players has a tick in the
menu Game while it is on), and Help the rules and the credits.

The menu Pieces: Colour (tokens, white in red and black in blue),
Black and white (tokens, black shapes on white, white on black), Ink
(the bare shapes, larger, as drawn on the paper sheet: white edged with
black, black edged with white).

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
  and a null window for all but the first move. When the stamina left
  of the pieces that can move is at most the level plus 8, it searches
  to the very end, so the last moves are played exactly.
* `level` is the depth in half moves, 1 to 4. The first reply of a game
  takes about 0.4 s at level 3 and 1.5 s at level 4 on a PC, about 1 s
  and 6 s in Chromium; later ones are quicker. Level 5 (35 s in the
  browser) is left out of the menus.
* Between computers of these levels black, the second player, wins
  most games (level 3 against level 3: 10 games out of 10); level 4
  beat level 3 in 20 games out of 20, with either colour. The original
  app offers the pie rule against the advantage of a side.

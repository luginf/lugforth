# Try it: more demos

Everything runs in your browser, no install. See also the
[web version](demo/terminal.html) (the Forth console itself), and
[lugforth-tiny](demo/tiny.html), a Forth on 8 primitives (the start
takes a few seconds).

## Your own programs

* [Run a program](demo/play.html): drop a `.fs` file or a `.lug`
  container on the page, it runs in the browser (nothing is uploaded)

## Games and toys

* [Breakout](demo/gfx_breakout.html)
* [Roguelike](demo/gfx_roguelike.html)
* [Pinball](demo/gfx_pinball.html) (touch buttons on phones)
* [3D](demo/gl_demo.html): the letters `: LugForth ;` and two small
  houses (one from an OBJ model by Kenney, CC0), with the graphics card
  (WebGL 2)
* [A cloth on a shape](demo/gl_cloth.html): masses and springs on a
  ball, a cube, a cone, a pyramid or a hopper (button `shp`), with
  words in C on arrays of floats or in plain Forth (button `c`/`fth`),
  a finer mesh at each fall (WebGL 2), also
  [drawn with lines](demo/gfx_cloth.html)
* [Crescent illusion](demo/gl_crescent.html): a speckled crescent that
  turns one way or the other, as you look at it (WebGL 2); a bar sets
  the arc, the width and the speed, a drag turns it by hand
* [Dirac's belt trick](demo/gl_dirac.html): a cube held by six ribbons
  turns for ever and they never tangle; after two turns everything is
  back (WebGL 2); a drag turns the view, a button makes it glass
* [Raycaster](demo/gfx_raycaster.html) (touch controls on phones): a
  3D maze, steered with the mouse
* [Chess](demo/chess.html) against the computer, also
  [in the terminal](demo/terminal.html?run=chess_console.fs) (moves typed
  as e2e4, standard Forth only)
* [Draughts](demo/draughts.html) on 10x10, French rules, also
  [in the terminal](demo/terminal.html?run=draughts_console.fs) (moves
  typed as 32-28)
* [Hnefatafl](demo/hnefatafl.html), the Norse board game, on 11x11, also
  [in the terminal](demo/terminal.html?run=hnefatafl_console.fs)
* [Reversi](demo/reversi.html) (Othello) on 8x8, also
  [in the terminal](demo/terminal.html?run=reversi_console.fs) (moves
  typed as d3)
* [Hexxataxx](demo/hexxataxx.html): Ataxx on squares or Hexxagon on a
  hexagon, against the computer
* [Mortelle](demo/mortelle.html): the strategy game of a (fictional) 1958
  abandonware, in black and white; rules from
  [alephnetarchive.org/mortelle](https://alephnetarchive.org/mortelle)
* [Royal Game of Ur](demo/ur.html): the race of 20 squares, some 4500
  years old, against the computer (upright board on phones)
* [2048](demo/terminal.html?run=2048.fs,gfx_2048.fs)
* [Snake](demo/gfx_snake.html) (touch controls on phones)
* [Tetris](demo/gfx_tetris.html) (touch controls on phones)
* [Minesweeper](demo/gfx_minesweeper.html) (touch controls on phones)
* [Mastermind](demo/terminal.html?run=gfx_mastermind.fs)
* [Space Invaders](demo/gfx_invaders.html) (touch controls on phones)
* [Pac-Man](demo/gfx_pacman.html) (touch controls on phones)
* [Digger](demo/gfx_digger.html) (touch controls on phones)
* [Floe](demo/gfx_floe.html) (touch controls on phones): a puzzle on the
  ice, a penguin and a seal that slide until something stops them
* [Corridor](demo/gfx_corridor.html) (touch controls on phones): a
  wireframe 3D rail shooter
* [Lode Runner](demo/gfx_loderunner.html) (touch controls on phones):
  gold, ladders, ropes and guards, with holes dug in the bricks
* [Dungeon](demo/gfx_dungeon.html) (touch controls on phones): a
  first-person dungeon crawler in the style of Dungeon Master, square by
  square, on three levels

## Graphics

* [A 3D cube](demo/terminal.html?run=3d.fs,gfx_3d.fs)
* [Logo turtle](demo/terminal.html?run=gfx_turtle.fs) (type commands
  under the drawing)
* [Tour of the graphics words](demo/terminal.html?run=gfx_demo.fs)
* [Magnoquill](demo/terminal.html?run=gfx_magnoquill.fs): 4000 points
  drawn from the formulas of a shader
* [Leaves](demo/terminal.html?run=gfx_leaves.fs): falling leaves, after
  *Leaves* by [rostok](https://www.lexaloffle.com/bbs/?pid=157099) (arrows:
  speed and number of leaves)

## Programs in a window

The `ui` words (buttons, menus, a canvas), the same as on Linux and Haiku.

* [Live Forth](demo/terminal.html?run=ui_live.fs): paste code, Run, Load,
  Save
* [Desktop](demo/terminal.html?run=ui_desktop.fs): windows, a menu
  under the logo, Live Forth, a Forth terminal, games
* [Unit converter](demo/terminal.html?run=ui_convert.fs)
* [Drawing](demo/terminal.html?run=ui_draw.fs): pictures saved as PNG
* [All the widgets](demo/terminal.html?run=ui_widgets.fs): frames, radio
  buttons, tabs, a table, a tree, a switch, a spin box
* [The dice game of Pig](demo/terminal.html?run=ui_pig.fs)
* [Chess](demo/terminal.html?run=ui_chess.fs), with menus and buttons
* [Chess in 3D](demo/gl_chess.html) (WebGL 2): a drag turns the board
* [Draughts](demo/terminal.html?run=ui_draughts.fs), with menus and buttons
* [Hnefatafl](demo/terminal.html?run=ui_hnefatafl.fs), with menus and
  buttons
* [Hnefatafl in 3D](demo/gl_hnefatafl.html) (WebGL 2): a drag turns the
  board
* [Reversi](demo/terminal.html?run=ui_reversi.fs), with a score, a table of
  the moves and flipping discs
* [Hexxataxx](demo/terminal.html?run=ui_hexxataxx.fs), Ataxx and Hexxagon,
  with a score and a table of the moves
* [Mortelle](demo/terminal.html?run=ui_mortelle.fs), with a score and a
  table of the moves
* [Royal Game of Ur](demo/terminal.html?run=ui_ur.fs), with a table of
  the turns
* [Royal Game of Ur in 3D](demo/gl_ur.html) (WebGL 2): a drag turns the
  board
* [QARANTA](demo/terminal.html?run=ui_qaranta.fs), the game of Steve
  Gardner: every step leaves a void behind (rules CC BY-NC 4.0)
* [QARANTA in 3D](demo/gl_qaranta.html): the same game on a board of
  blocks (WebGL 2): a drag turns the board
* [Halebarde et Gonfanon](demo/terminal.html?run=ui_halebarde.fs), after
  the board game of Éric Forgeot, against the computer (in English or
  French)
* [RPN calculator](demo/terminal.html?run=ui_rpn.fs): a stack, a list of
  functions and the history of the operations

## Music

* [Drums](demo/gfx_drums.html)
* [FM synthesizer](demo/gfx_fm.html)
* [Random music](demo/abc_random.html): a new tune each time, with its
  score, its ABC text and a box for the seed

## Drawing from HTML

* [A Forth word called by a button](demo/button.html)
* [Vector lettering](demo/vector_logo.html)
* [Outline lettering](demo/vector_logo_outline.html)
* [String art](demo/string_art.html)

Sources: [examples/web](https://github.com/luginf/lugforth/tree/main/examples/web).

## Run your own file

Any game file of the examples also runs in the console page with
`terminal.html?run=gfx_roguelike.fs`. Several files are separated by
commas: `?run=2048.fs,gfx_2048.fs`.

## All the examples

The programs of the repository, folder by folder, those for the desktop
included: [list of the examples](examples.html).

# Examples

## The launcher

`lugforth examples/main.fs` lists the programs in a menu in an SDL2 window (in the terminal without SDL2 or a display,
or with `--text`) and starts each one in a lugforth of its own (Linux and Windows; macOS not tried). `lugforth --gui` in
front runs the terminal menu in the SDL console, and the menu has an entry that opens that console. E in the window, or
`--edit` in a terminal, turns programs off and on and removes them (`catalogue_edit.fs`; removing from a `.lug` also takes
out the files only that program uses).
The list is `catalogue.txt`, one line per program
(`kind|path|title|start words`, `#kind|...` for one turned off): a new program goes there. `sh tools/make_examples_lug.sh` packs the examples and the
launcher into one file, `out/lugforth.lug`, run with `lugforth lugforth.lug`, or by `lugforth` alone when the file is beside it. It holds only the files git
knows, so without the soundfont (the music then uses the plain synthesizer). Each program still needs its library (SDL2,
OpenGL ES, `liblugiup.so` for the native windows). The 3D programs, the roguelike and the random tunes also need the
libraries of Lugforth (`lugforth-full`, or `lugforth-lib.zip` beside `lugforth`).

## The folders

The examples are in folders by kind (SDL2 words, see `docs/en/07_GFX.md`):

| folder | what |
|---|---|
| `games/` | `gfx_breakout.fs`, `gfx_roguelike.fs` (with its tile sheet), `gfx_2048.fs` (and the terminal `2048.fs`), three games after r3forth (below: `gfx_tetris.fs`, `gfx_snake.fs`, `gfx_minesweeper.fs`), `gfx_mastermind.fs`, `gfx_invaders.fs` (Space Invaders in plain Forth: 55 aliens, shields eaten pixel by pixel, flying saucer, waves), `pig/ui_pig.fs` (the dice game of Pig in a native window, `ui` words of `docs/en/10_UI.md`), `chess/` (chess against the computer on one engine in standard Forth: `chess_console.fs` in the terminal, `gfx_chess.fs` with SDL2, `ui_chess.fs` in a native window; see its README), `draughts/` (draughts on 10x10, French rules, the same three ways), `hnefatafl/` (the board game of the Norse on 11x11, rules of Fetlar: terminal, SDL2, native window and 3D), `gfx_corridor.fs` (a wireframe 3D rail shooter: a canyon of towers, pillars and bars to dodge, fighters to shoot; also on the web), `gfx_loderunner.fs` (a Lode Runner: gold, ladders, ropes, guards, holes in the bricks; sprites in `gfx_loderunner_sprites.fs`; also on the web), `gfx_dungeon.fs` (a first-person dungeon crawler in the style of Dungeon Master, square by square, three levels from `dungeon_levels.fs`, made by `dungeon_gen.py`; also on the web; `gfx_dungeon_edit.fs` is its level editor, POSIX only), `gfx_digger.fs` (a Digger-like: tunnel for emeralds and gold, bags that fall, nobbins and hobbins, fire ball; also on the web), `gfx_floe.fs` (a sliding puzzle on the ice, a penguin and a seal, 24 levels; rules in `floe.fs`, levels in `floe_levels.fs`, found by `floe_make.fs` with the solver `floe_solve.fs`, tests in `floe_tests.fs`; also on the web), `gfx_raycaster.fs` (a Doom-like maze by raycasting, steered with the mouse), `heart_game.fs`, `pinball/pinball.fs`; `games_tests.fs`, `raycaster_tests.fs` and `2048_tests.fs` are their tests |
| `graphics/` | `gfx_demo.fs`, `gfx_leaves.fs` (falling leaves, after *Leaves* by rostok; also on the web), `gfx_landscape.fs` (a chaotic landscape written to a PNG file), `gfx_3d.fs` (turning wireframe cube, pyramid and octahedron; `3d.fs` is the math), `gfx_cloth.fs` and `gl_cloth.fs` (a cloth of masses and springs falling on a ball, with lines or in 3D; `cloth.fs` computes it; also on the web), `gfx_turtle.fs` (Logo turtle graphics with a prompt in the window, words of forthtoise from [Forth is Fun](https://gitlab.com/garvalf/forth-is-fun), English and French), `gfx_magnoquill.fs` (Magnoquill Driftflare Quiverbloom: a cloud of 4000 points drawn from a shader's formulas, rainbow colors and additive blending, ported from the gforth + SDL2 version; keys in the header), `gfx_sprited.fs` (a sprite editor: draw sprites with the mouse, save them as Forth text, `gfx_spr.fs` has the words to draw them; the sprites of `gfx_digger.fs` are made with it), `ui_draw.fs` (a drawing program in a native window, PNG files; `ui` words), `boxes.fs`, `heart_graph.fs`, `min_grf.fs`, `bezier_test.fs` |
| `music/` | `gfx_drums.fs`, `gfx_pianoroll.fs`, `fm/gfx_fm.fs` (FM synthesizer with MIDI input, also in the browser; see `music/fm/README.md`), `synth/gfx_synth.fs` (a synthesizer in stereo with a chorus and a reverb, in Forth; see `music/synth/README.md`), `ym2612/ym2612.fs` (an emulator of the YM2612 FM chip of the Mega Drive, plain Forth, with tests, a WAV demo, a VGM player, and `ym2612/ui_glitch.fs`, a random drone with glitches in a native window; see `music/ym2612/README.md`), `ym2149/ym2149.fs` (the same for the YM2149 / AY-3-8910 of the Atari ST, ZX Spectrum, MSX, Amstrad CPC, with a VGM player; see `music/ym2149/README.md`) |
| `utils/` | `ui_convert.fs` (unit converter in a native window, `ui` words), `ui_dials.fs` (round dials on the `ui` canvas, with `ui_dials_demo.fs`), `txt2tags.fs`, `logs.fs`, `into.fs`, `complex.fs`, `infix/`, `inference/` (rules engine), `gemini/` (arrays, JSON) |
| `system/` | networking (`curl.fs`, `udp.fs`, `httpd_sample.fs`, `espnow.fs`), `cpu_load.fs` (on the bare-metal PC: the CPU load of a wait, of a key wait and of a loop that never waits), assemblers (`asm_xtensa.fs`, `code_x64.fs`, `code_xtensa.fs`), `termux_demo.fs` (a native Android window from Termux), `varvara/` (Uxn virtual machine) |
| `lessons/` | the 18 lessons of Dr. C. H. Ting in standard Forth: hello, loops, a poem, a calendar, sines, the ASCII table, random numbers, `create does>` (README in the folder) |
| `bench/` | the benchmarks below, `speed.fs` |
| `web/` | HTML pages that load the web build |

The Turtle: the window shows the drawing, you type lines in the terminal (`100 forward 90 right`, loops allowed), then `go` draws at once, `speed 100` and `play` draw stroke by stroke, `list`, `undo`, `new`, `demo`, `help`.
Run one with `lugforth examples/games/gfx_breakout.fs`, or `include games/gfx_breakout.fs` from the examples folder.
On the bare-metal boards the folders are kept on the disk or the stick (`include games/gfx_snake.fs`, `include system/varvara/varvara_rpi.fs`),
and the website (`ports/web/BUILD`) copies the files that run in the browser by name.

## In the browser

Several examples also run in the browser, from the [website](https://luginf.github.io/lugforth/), with the very same files:

* [Terminal](https://luginf.github.io/lugforth/demo/terminal.html): the Forth prompt, also on a phone. Type `gfx`, then
  `10 10 150 140 line`, `red color 200 20 100 60 box`, `s" t200 o4 c d e f g" play`.
  `terminal.html?run=gfx_roguelike.fs` runs a game file of the demo before the prompt.
* Games: [Breakout](https://luginf.github.io/lugforth/demo/gfx_breakout.html),
  [roguelike](https://luginf.github.io/lugforth/demo/gfx_roguelike.html),
  [raycaster](https://luginf.github.io/lugforth/demo/gfx_raycaster.html) (the 3D maze, steered with the mouse),
  [pinball](https://luginf.github.io/lugforth/demo/gfx_pinball.html).
* Music: [drums](https://luginf.github.io/lugforth/demo/gfx_drums.html),
  [FM synthesizer](https://luginf.github.io/lugforth/demo/gfx_fm.html) (with MIDI input).
* Drawing from HTML (`web/`): [a button calling a Forth word](https://luginf.github.io/lugforth/demo/button.html),
  [string art](https://luginf.github.io/lugforth/demo/string_art.html),
  [vector lettering](https://luginf.github.io/lugforth/demo/vector_logo.html) and
  [its outline](https://luginf.github.io/lugforth/demo/vector_logo_outline.html).

## Benchmarks: lugforth vs C vs uxn

Two benchmarks, each in three files doing the same work (same algorithm, constants
and data): `bench_sieve` and `bench_lines`, as `.fs`, `.c` and `.tal`
([uxn](https://100r.co/site/uxn.html) assembly). `make bench` builds and runs all
six; `make help` lists the targets. The ratios matter, the times depend on the
machine.

| benchmark | what it measures | C | uxn | lugforth |
|---|---|---:|---:|---:|
| `bench_sieve` | sieve up to 32768, 200 runs, no I/O | 0.078 ms | 7.1 ms | 7.8 ms |
| `bench_lines` | 100 Bresenham lines per frame through the real display path | 0.43 ms | 3.7 ms | 3.0 ms |

Pure interpretation is about 100 times slower than C for tight integer loops, for
lugforth and uxn alike. With real work behind a library or device call (the SDL2
renderer, uxn's Screen) the gap shrinks to 7-9 times, which is the case that
matters for drawing games.

`bench_lines.fs` stays open on the last frame (Esc to quit); `BENCH_HEADLESS=1`
exits at once. `make view-lines`, `view-lines-c` and `view-lines-uxn` open a window
to check the drawing by eye.

## pinball/

`lugforth examples/games/pinball/pinball.fs`: a menu (up/down, Enter, or 1 and 2; Esc in a game
comes back to it) with two tables. `common.fs` holds what they share (fixed point helpers,
3x5 font, seven segment digits).
- `raid.fs`, Night Raid: lines on a black screen, the score on a panel, missions from cadet to
  ace, gravity, bounce and number of balls to choose, and a demo where the machine plays until
  Enter. Keys: z/m (or the shifts, or the arrows) for the flippers, down held then let
  go for the plunger, space or n to nudge (TILT if too much).
- `night.fs`, Night Strike: a table laid out after an early 80s coin-op pinball whose screen
  captures and fix mode (38 game variables) were studied: NIGHT lanes, DROP targets, A B C D,
  F L Y, a captive hole, a dive bomb chute that can hold balls (multi-ball), two spinners,
  bonus and multipliers, 1 to 4 players, coins (q) and start (s or Enter), free games, tilt
  (a and l nudge). The rules are in the header of the file.
The physics is in fixed point (4096 units to a pixel, 6 steps a frame): circle against segments,
turning flippers that give their speed to the ball, bumpers and slingshots that kick it. It also
runs in the browser, `ports/web/gfx_pinball.html` (written blind, not run here), with touch
buttons for the Raid keys. Its arithmetic stays within 32-bit cells, which the web build has.
`play_raid.fs` and `play_night.fs` start one table without the menu (used by `make smoke`).

## varvara/

A Uxn/Varvara virtual machine in Forth: `lugforth examples/system/varvara/uxncli.fs
program.rom` runs a ROM in the terminal. See `varvara/README.md`.

## txt2tags.fs

A converter from basic txt2tags syntax to HTML, written in Forth:

```
lugforth examples/utils/txt2tags.fs examples/utils/txt2tags_demo.t2t > demo.html
```

or `include examples/utils/txt2tags.fs` then `s" doc.t2t" t2t-file`. The header
comment lists the supported syntax.

## Games after r3forth

[r3forth](https://github.com/phreda4/r3) by Pablo Reda (MIT license) is a Forth of the ColorForth family
with its own syntax (`:word`, `#var`, conditionals followed by `( )` blocks, fixed point numbers), so its
games are not loaded as they are but written again in lugforth, keeping their ideas. Only libSDL2 is
needed: no font or image files, the digits come from a 3x5 bitmap. They also run on the bare-metal
boards (`ports/rpi`, `ports/efi`: `include gfx_tetris.fs` from the card or the stick).

* `gfx_tetris.fs`: the seven pieces, wall kicks, a ghost piece, the next piece, levels; r3's score table
  (40, 100, 300, 1200 times the level). Left/right, up or x turns, down drops faster, space drops at once,
  p pauses, r after the end.
* `gfx_snake.fs`: through the edges as in r3, one more cell for each fruit and a little faster, and the
  end when it bites itself (r3's has none). Arrows or wasd, p, r after the end.
* `gfx_minesweeper.fs`: r3's three levels (1, 2, 3: 9x9 and 10 mines, 16x16 and 40, 30x16 and 99) and its
  list rather than recursion to open the empty cells; the first cell is never a mine, a click on a number
  opens around it when its flags are all there. Mouse (left opens, right flags) or keyboard (arrows,
  space opens, f flags), so it plays on the PC under UEFI where the mouse may be missing.

Beside them, written for lugforth:

* `gfx_raycaster.fs`: a walk in a maze drawn by raycasting (one ray per screen column, 16.16 fixed point,
  no floats), after the raycasting demo of JS-Forth (Chris Curl, MIT, in NOTICE). The mouse turns (the further
  from the middle of the window, the faster) and looks up or down; w a s d (or z q s d on an AZERTY keyboard,
  by key place) and the arrows walk and turn; m switches the mouse off. A map of the maze, with you in red, is
  at the top left. Checked by screenshots under Xvfb with xdotool (keys and mouse), and in headless Chromium for the web
  page (`ports/web/gfx_raycaster.html`: it draws, a key moves the view; mouse turning not confirmed there). The math is
  32-bit safe (products through `*/`) because the browser has 32-bit cells. The boards have not run it (on them `scan?`
  is 0, so w/s/a/d by letter only, and the mouse is not tried).
* `gfx_mastermind.fs`: find the four hidden colors (out of six, repeats allowed) in ten tries; after each
  row, a black peg per color at its place, a white one per right color elsewhere. Keys 1 to 6 put a color
  in the frame, left/right move it, up/down change its color, backspace takes it away, space or enter
  checks the row; or the mouse (a color below, a hole, the green box). r a new game.

`games_tests.fs` tests the logic of the four without opening a window (`make test-ports`).

## Ports from eForth Windows

[eForth Windows](https://github.com/MPETREMANN11/eForth-Windows) by Marc Petremann is a
ueForth for Windows, so its code loads in lugforth almost as is (`value`/`to`, `{ }` locals,
`vocabulary`, `:noname`, floating point). Three of its projects are here; they are GPL
(derived from his code), unlike the rest of the repository. Each file says what is his and what is new.

* `2048.fs`: the game in a terminal (`include examples/games/2048.fs`, then `2048-play`; arrows or wasd). `gfx_2048.fs` is the same game in an SDL2 window (`lugforth examples/games/gfx_2048.fs`; arrows, wasd or a mouse drag, r restarts; the tiles slide and pop, `--no-anim` after the file name turns that off), digits drawn from a bitmap so no font is needed.
  The original only has the grid and its display; moves, merging, score, keys and end are new.
* `3d.fs` + `gfx_3d.fs`: 3D wireframes (`lugforth examples/graphics/gfx_3d.fs`). `3d.fs` has the points, edges,
  sine table, rotation and perspective (no display); the original draws with the Windows GDI, here SDL2.
* `inference/` (`inference.fs`, `weather.fs`, `lamp_diagnosis.fs`) (explanations in `inference/README.md`, in French in `inference/README.fr.md`): facts (`FACT:`), rules (`:CONDITION`, `:ACTION`, `RULE:`) and the
  engine loop `infer` (new): `include examples/utils/inference/inference.fs`, `include examples/utils/inference/weather.fs`,
  `also facts  -1 to rain  -1 to cold  infer  .facts`.

`make test-ports` runs `2048_tests.fs`, `3d_tests.fs`, `inference/inference_tests.fs`, `inference/lamp_diagnosis_tests.fs` and `games_tests.fs`.

# gfx short words for the Web

The web build has the same `gfx` short words as the Linux build
([07_GFX.md](07_GFX.md)), drawn on an HTML canvas. A game written with them
runs unchanged in both: `examples/games/gfx_breakout.fs` is loaded as is
by `ports/web/gfx_breakout.html`, `examples/music/gfx_drums.fs` by
`ports/web/gfx_drums.html`, `examples/music/fm/gfx_fm.fs` (an FM
synthesizer with MIDI input, see `examples/music/fm/README.md`) by
`examples/music/fm/gfx_fm.html`, `examples/games/gfx_roguelike.fs` (with
its tile sheet `examples/games/gfx_tiles.png`) by
`ports/web/gfx_roguelike.html` and `examples/games/pinball/` by
`ports/web/gfx_pinball.html`, and `examples/games/gfx_raycaster.fs` (a
3D maze, steered with the mouse) by `ports/web/gfx_raycaster.html`. The
cells of the web build are 32 bits: a game that works in 16.16 fixed
point must multiply through `*/` (see the raycaster).

At the prompt of `terminal.html`, as in the console window on Linux,
`graphic` opens a drawing area above the text (640x480; `w h
graphic-size` for another size). Each of its pixels takes a whole number
of screen pixels, in half the height of the page, or up to three
quarters of it for one to one; a narrower page shrinks and smooths it.
`n graphic-zoom` asks for n screen pixels for each (0: automatic as
above); what goes past the page or three quarters of its height is cut.
The drawing words work from the prompt, the terminal staying usable,
also on a phone: `graphic`, then `10 10 150 140 line`,
`red color 200 20 100 60 box`, `cls`. `gfx` alone also gives the sound
words at the prompt (`s" t200 o4 c d e" play`, `440 300 beep`): the
first key press or tap lets the page play sounds.

`n graphic-paper` sets the color the next `cls` fills the drawing area
with (a number from 0 to 15 is a color of `ink`; -1, the default, keeps
the pen color, as before). `fg bg console-colors` sets the colors of the
text and of the page, as `SCREEN 7,4` on a Thomson TO7 (`7 4
console-colors`: white on blue; 0 to 15 are the colors of `ink`, another
number is `$rrggbb`, -1 keeps one as it is); the browser keeps them for
the next visit (localStorage `lugcon-colors`). `gfx-tic80` gives the
words of TIC-80 here too (see [07_GFX.md](07_GFX.md)), with `TSTAMP` missing.

The web build has the layers of Linux (`layers`, `layers-all`,
`layers-base`, `without`, `which`): `terminal.html` starts as a bare
`lugforth`, with forth, shell (empty here) and apps, and a page that
runs a Forth script (a game, `?run=`) keeps every layer.

```forth
gfx                          \ loads on first use, like on Linux
3 to zoom  320 240 screen     \ opens a canvas over the page
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

## Try the games

The page loads its Forth file with an XMLHttpRequest, which browsers
refuse on `file://`, so serve the build directory over http:

```sh
ninja web
cd out/web && python3 -m http.server
# then open http://localhost:8000/gfx_breakout.html
# or            http://localhost:8000/gfx_drums.html
# or            http://localhost:8000/gfx_fm.html
# or            http://localhost:8000/gfx_roguelike.html
# or            http://localhost:8000/gfx_pinball.html
```

Arrows, mouse or touch move the paddle. Space, click or tap launches the
ball. Esc quits, and the page then offers "Play again".

In the drum machine everything can be done with the mouse: click or drag
on the grid, buttons for play/stop, tempo - and + (1 bpm with the left
button, 5 with the right one, hold to repeat), CLR and X (quit), and the
colored pads on the left play the drums. The keyboard works too: space,
up/down (5 bpm), 1 2 3 4, c, Esc.

In the roguelike, arrows or w a s d move, space waits and a click steps
toward the clicked tile.

In the pinball (Night Raid), z and m or the arrows move the flippers,
down held then let go launches the ball, space or n nudges and Enter
starts a game. On a touch screen (or with `?touch` in the address) the
page shows buttons over the game: the two flippers at the bottom,
LAUNCH, START and NUDGE. Each one follows its own finger and sets the
key in `context.sdl.down` (the same codes as the keyboard), so both
flippers can be held at once, which the single pointer of the canvas
cannot do.

The other games (Lode Runner, Corridor, Pac-Man, Digger, Space Invaders,
Snake, Tetris, Dungeon, Raycaster, Floe) show a floating stick at the
bottom left on a touch screen, centered where the finger lands, and the
buttons they need. In Corridor the stick is analog and a drag anywhere
flies the ship too; Minesweeper has a FLAG button that turns the taps
into flags.

## What exists

These words have the same names and stack effects as on Linux, see
[09_GFX-words.md](09_GFX-words.md) for what each one does:

* Screen:
  `screen close-screen screen-open? zoom width height title fullscreen cursor`
* Colors: `color rgb rgba alpha ink` and the named colors
  `black white red green blue yellow cyan magenta orange purple pink brown gray`
* Drawing: `cls dot line box frame hline disc circle flip pixel@`,
  `draw-pixels draw-indexed`
* Timing: `ticks delay dt`
* Input:
  `events quit? quit! pressed? scan? last-key mouse-x mouse-y wheel`,
  the `key-` constants
  (`key-left key-right key-up key-down key-space key-enter key-esc key-tab key-backspace`)
  and `LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`
* Images (the words of `gfx-image`, which is a no-op here):
  `load-image free-image image-size draw draw-size draw-part image-alpha image-tint`
* Beeps and hits:
  `beep drum-hit pitch-drop silence beeping? wave beep-volume audio-open audio-open? latency`

## What is different

* **Not available:** the raw `SDL_` words, `gfx-font`, the sound and
  music files of `gfx-sound` (`load-sound`, `play`, `load-music`,
  `music`...), and a few helpers:
  `wait sdl-error window-handle renderer pen pen-r pen-g pen-b pen-a sample-rate`.
* **`screen`** puts a black layer with its own canvas over the whole
  page, so the terminal is hidden while the game runs. The canvas keeps
  its aspect ratio, shown at `zoom` times its size or smaller if the
  window is too small. `close-screen` removes it.
* **`flip`** waits for the next animation frame, so games run at the
  screen refresh rate, and stop while the tab is hidden.
* **Keys** are taken from the terminal while a screen is open: they do
  not end up typed in it. Combinations with Ctrl, Alt or Meta and the F
  keys are not intercepted (Ctrl combinations are still handled by the
  terminal, as in any page of the web build).
* **`pressed?`** also sees a key or button pressed and released between
  two `events`, which the Linux version misses.
* **Mouse and touch** positions are in logical pixels, as on Linux, and
  a touch counts as `LEFT-BUTTON`.
* **On a phone**, the keyboard of the device does not come up while a
  screen is open: the terminal gives the focus to its hidden text field
  on a tap only when no screen is open, and `screen` takes the focus
  away from it.
* **Images** are loaded by the browser, so any format it reads works.
  `load-image` waits for the file (the interpreter yields meanwhile) and
  throws if it cannot be loaded. As on Linux, a name with directories
  that is not found is tried again without them:
  `s" examples/games/gfx_tiles.png"` finds `gfx_tiles.png` next to the
  page. `image-tint` multiplies the colors, as in SDL, using a copy of
  the image kept for each color.
* **Sound** starts after the first key press or click, because browsers
  refuse to play sound before. Beeps before that are dropped, and a
  queue more than two seconds long is not extended. A `drum-hit` plays
  at once over the other sounds, with at most 24 sounds alive.
* **Tunes** (`gfx-abc`, the reader of ABC notation, see
  [07_GFX.md](07_GFX.md)) have the same words as on Linux:
  `abc abc-play abc-loop tune-play tune-loop tune-stop tune-playing? tune-bpm tune-program tune-ms tune-notes`,
  but there is no MIDI synthesizer or soundfont in a browser. Each note
  is played by an oscillator (the triangle wave, or the one chosen with
  `wave`), so the instrument of `%%MIDI program` is ignored, and
  `tune-midi` and `tune-save` do not exist. `soundfont?` always answers
  false and `soundfont` does nothing, so a program that names a
  soundfont runs unchanged; `gfx-sound` only exists to be typed and
  gives `music-volume`. A looping tune waits for the sound to be allowed
  and starts at its next repeat if it was not yet. Loudness is
  `music-volume` (0 to 128, as on Linux).
* **`scan?`** takes the place of a key (`KeyboardEvent.code`), so a row
  of piano keys does not move on an AZERTY keyboard. Only letters,
  digits, comma, period, slash, semicolon, quote, brackets, minus,
  equal, space, enter, escape, tab, backspace and the arrows have a
  scancode here.
* **`line`** uses Bresenham's algorithm and may differ by a pixel from
  the SDL one.
* **`bye`** stops the web interpreter. A game file that ends with `bye`,
  like the breakout, leaves the page inert after `run` returns (the
  browser console shows an `objects[op] is not a function` error, which
  a plain `bye` in the terminal page gives as well). Reload the page to
  start again.

## Tests

Checked with Chrome 150 without a screen, driven through the DevTools
protocol: the page loads without console errors, the breakout is drawn,
moving the pointer and holding a key move the paddle, a very short tap
on space launches the ball, a bot following the ball with the mouse
breaks bricks and schedules sound, Esc closes the screen. The drum
machine page was checked the same way: a click on the grid switches a
step, the buttons start and stop the sequencer (sounds are scheduled,
several at once), change the tempo, clear the grid and quit, and a pad
click plays its drum. The roguelike page too: the tile sheet loads
(64x8), keys and clicks play a turn without reaching the terminal,
remembered tiles are darker, monsters chase and hurt, Esc closes the
screen. Its music was checked too: the tune is read (37 notes, 21.8 s at
88 bpm), all its notes are scheduled and repeat, `m` stops and restarts
it, and Esc stops it. Firefox and Safari are not tested.

## Games without a page of their own

`terminal.html?run=<file>.fs` runs any game file served next to the page
(several files, loaded in this order: `?run=2048.fs,gfx_2048.fs`).
Tested in headless Chromium on 2026-10-30 (the screen opens and is
drawn): `gfx_2048` (with `2048.fs`), `gfx_snake`, `gfx_pacman`,
`gfx_digger`, `gfx_corridor`, `gfx_loderunner`, `gfx_dungeon` (with
`dungeon_levels.fs`), `gfx_tetris`, `gfx_minesweeper`, `gfx_mastermind`,
`gfx_invaders`, `gfx_magnoquill`, `gfx_demo`, `gfx_3d` (with `3d.fs`),
`gfx_turtle` (commands typed in a prompt under the drawing). They are
copied to `out/web` by `ports/web/BUILD` and linked from the home page.
Do not run on the web: `gfx_mouse_test` (needs `gfx-font`),
`gfx_pianoroll` (a soundfont; not tried). A file that does `include`
needs the guard `[undefined] word [if] include file.fs [then]` and its
included file listed first in `run=`: `gfx_digger` needs
`?run=gfx_spr.fs,gfx_digger_sprites.fs,gfx_digger.fs`, `gfx_loderunner`
`?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`. A library loaded
that way must begin with `gfx`, or its `color` and `box` are the console
graphics ones.
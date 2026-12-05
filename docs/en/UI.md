# Native windows: the `ui` words

Windows with buttons, menus, lists, a drawing canvas and the file
selector of the system, for small programs. Linux (GTK3), Windows,
Haiku/RenkuOS, and the web version (see "In the browser"). Not in the
static binaries (they cannot open a library).

The work is done by a library, opened when `ui` is typed: nothing of it
is in `lugforth`. There are two, with the same words:

* `out/iup/liblugiup.so`, Linux and Haiku (`liblugiup.dll` on Windows):
  [IUP](https://github.com/gen2brain/iup-go) (the C library of the
  iup-go project, MIT license) and a small relay, `ports/iup/lugiup.c`.
* `out/haiku/liblughaiku.so`, Haiku only: written on the Interface Kit
  (`ports/haiku/lughaiku.cpp`), nothing to fetch.

## Building the library

The web version needs nothing: its words are in `lugforth.js`.

```sh
make -C ports/iup         # fetches IUP at a fixed version, once, and builds
make -C ports/iup test    # needs a display (or xvfb-run)
make -C ports/iup windows # on Linux with MinGW: out/iup/liblugiup.dll
make -C ports/haiku       # Haiku: the native library
make -C ports/haiku test
make -C ports/haiku package   # Haiku: a .hpkg with lugforth in it
```

Linux needs `g++`, `git`, `pkg-config` and the headers of GTK3 (Debian,
Ubuntu: `libgtk-3-dev`). Haiku needs nothing more than its compiler and
`git`.

`ui` takes the library named by `LUGFORTH_UI` (the full name of the
file). Without it, it looks in `../haiku/` and `../iup/` beside
`lugforth`, in the folder of `lugforth`, then in the folders of the
system, the native library before IUP each time.

A library older than `lugforth` (the one of an older package, say)
still loads: a word whose function it lacks says so when it runs
(`ui: the library has no lug_polygon...`), and `ui-code` becomes a
plain `ui-textarea`. Build the library again to get them.

On Windows the releases carry `liblugiup.dll` beside `lugforth.exe`,
and there is nothing to build. `ui` takes `LUGFORTH_UI`, or
`liblugiup.dll` where Windows looks: the folder of `lugforth.exe`
first.

## A first window

```forth
ui

0 value name   0 value answer

: greet   name ui-text@ answer ui-text! ;

: build
  s" Hello" ui-window
    s" Your name:" ui-label
    ui-entry to name
    s" Greet" ['] greet ui-button
    s" " ui-label   ui-last to answer
  s" File" ui-menu[
    s" Quit" ['] ui-quit ui-item
  ]ui-menu ;

build
ui-run
```

A window is described from top to bottom, then `ui-run` shows it and runs
the words given to the buttons, menus and other events, until `ui-quit`
or the close box. These words, the *actions*, take and leave nothing.

Inside a definition write `['] greet`; `' greet` is for the prompt and
the top level of a file.

## Widgets

A *handle* `w` stands for a widget, to read or change it later. Widgets
are stacked in a column; `ui-row[` ... `]ui-row` puts them side by side,
`ui-col[` ... `]ui-col` stacks them again inside a row.

| word | stack | what |
|---|---|---|
| `ui-window` | `( a n -- )` | a new window with this title |
| `ui-label` | `( a n -- )` | a line of text |
| `ui-button` | `( a n xt -- )` | a button that runs xt |
| `ui-picture-button` | `( a w h xt -- )` | a button showing a picture, that runs xt |
| `ui-entry` | `( -- w )` | one line to type in |
| `ui-textarea` | `( -- w )` | several lines, with scroll bars |
| `ui-code` | `( -- w )` | a text box for Forth, in colours, beside the list of the words it defines (`: name`, a click goes to one); one per window |
| `ui-check` | `( a n -- w )` | a box to tick |
| `ui-list` | `( -- w )` | a list, with a scroll bar |
| `ui-choice` | `( -- w )` | a drop down list |
| `ui-slider` | `( -- w )` | a slider from 0 to 100 |
| `ui-menu[` | `( a n -- )` | a menu of the bar, or a submenu |
| `]ui-menu` | `( -- )` | its end |
| `ui-item` | `( a n xt -- )` | a line of the menu, that runs xt |
| `ui-last` | `( -- w )` | the widget just added |
| `ui-onchange` | `( xt -- )` | xt runs when the last widget changes |

## Reading and changing

| word | stack | what |
|---|---|---|
| `ui-text@` | `( w -- a n )` | the text: copy it to keep it |
| `ui-text!` | `( a n w -- )` | changes it |
| `ui-value@` | `( w -- n )` | check: true or false; list and choice: the line from 1, 0 for none; slider |
| `ui-value!` | `( n w -- )` | changes it |
| `ui-add` | `( a n w -- )` | a line more in a list or choice |
| `ui-clear` | `( w -- )` | empties it |
| `ui-title!` | `( a n -- )` | the title of the window |

## Dialogs

| word | stack | what |
|---|---|---|
| `ui-message` | `( a n -- )` | shows a message |
| `ui-ask` | `( a n -- f )` | a question, true for Yes |
| `ui-file-open` | `( -- a n )` | the file selector; n is 0 when cancelled |
| `ui-file-save` | `( -- a n )` | the same, to save |
| `ui-text-open` | `( -- a n )` | the text of a file the user chooses; n is 0 when cancelled |
| `ui-text-save` | `( a n -- f )` | asks a name and writes the text under it; false when cancelled |
| `ui-screen-window` | `( f -- )` | in the browser, `screen` opens in a window of the page (see below) |
| `ui-screen-fullscreen` | `( f -- )` | in the browser, `screen` takes the whole page, and the whole screen if the browser lets it |
| `ui-screen-stop` | `( -- )` | in the browser, a click on the last button also ends the screen that runs |
| `ui-colour-ask` | `( rgb -- rgb' )` | a colour chooser, starting at rgb; -1 when cancelled |

The picture of `ui-picture-button` is w by h pixels from the address a,
4 bytes each: red, green, blue, opacity (0 to 255, up to 256 by 256). It
is copied: the same buffer serves for the next button.

## Running, keys, time

| word | stack | what |
|---|---|---|
| `ui-run` | `( -- )` | shows the window and obeys it |
| `ui-quit` | `( -- )` | ends `ui-run` |
| `ui-onclose` | `( xt -- )` | the close box runs xt, which calls `ui-quit` or not |
| `ui-onkey` | `( xt -- )` | xt runs on a key |
| `ui-key` | `( -- c )` | its code |
| `ui-after` | `( ms xt -- )` | xt runs once, ms milliseconds later |

`ui-after` asked again for the same word before it ran puts it off. A
word that asks for itself again needs a `defer`.

## The canvas

One per window. It starts white; colours are `$RRGGBB`; the origin is at
the top left.

| word | stack | what |
|---|---|---|
| `ui-canvas` | `( w h xt -- )` | a canvas of this size; xt runs on the mouse |
| `ui-mouse` | `( -- x y )` | where the mouse is, in xt |
| `ui-mouse-kind` | `( -- n )` | `ui-down`, `ui-drag` or `ui-up` (left button) |
| `ui-ink` | `( rgb -- )` | the colour |
| `ui-pen` | `( n -- )` | the thickness, 1 to 64 |
| `ui-dot` | `( x y -- )` | a dot |
| `ui-line` | `( x0 y0 x1 y1 -- )` | a line |
| `ui-rect` | `( x0 y0 x1 y1 -- )` | a rectangle, from two corners |
| `ui-circle` | `( x y r -- )` | a circle |
| `ui-polygon` | `( a n -- )` | a filled shape with smooth edges |
| `ui-erase` | `( -- )` | all white |
| `ui-keep` | `( -- )` | keeps the picture, |
| `ui-restore` | `( -- )` | and brings it back: for a shape being drawn |
| `ui-pixel@` | `( x y -- rgb )` | a pixel, -1 outside |
| `ui-picture-save` | `( a n -- f )` | writes a PNG file |
| `ui-picture-load` | `( a n -- f )` | reads a picture at the top left |

`ui-polygon` takes n points at the address a, an x cell then a y cell
for each, in sixteenths of a pixel (`16 *` for whole pixels), up to 256
of them. It is filled with the ink, by the even-odd rule.

## A canvas that follows the window

| word | stack | what |
|---|---|---|
| `ui-onresize` | `( xt -- )` | the canvas follows the window; xt runs on a new size |
| `ui-canvas-size` | `( -- w h )` | its size now, in pixels |

Say `ui-onresize` right after `ui-canvas`. The window can then be
resized, by its edges or, in the browser, by the corner at the bottom
right. What was drawn stays at the top left and the rest is white: xt
usually draws everything again.

## Programs

* `examples/utils/ui_convert.fs`: temperatures, lengths and weights,
  chosen by a menu.
* `examples/graphics/ui_draw.fs`: freehand, lines, rectangles, circles;
  PNG files opened and saved.
* `examples/games/pig/ui_pig.fs`: the dice game of Pig.
* `examples/games/chess/ui_chess.fs`: chess against the computer, the
  engine of `chess.fs` (see `examples/games/chess/README.md`).
* `examples/games/draughts/ui_draughts.fs`: draughts on 10x10, French
  rules, against the computer (see its README).
* `examples/utils/ui_live.fs`: Forth live: paste code, "Run" shows
  what it printed and left on the stack, Load and Save a text file; a
  TIC-80 cartridge runs as one. The code is in colours, with the list
  of the words it defines (`: name`) beside it, a click goes to one;
  "Clear window" empties the code and the output after a question. In
  the browser, the box "Run windowed" (ticked at first) opens the
  screen in a window beside the editor; unticked, the screen takes the
  whole page.

```sh
out/posix/lugforth examples/graphics/ui_draw.fs
```

On the web they are `terminal.html?run=ui_convert.fs`, `ui_draw.fs`,
`ui_pig.fs`, `ui_chess.fs`, `ui_draughts.fs` and `ui_live.fs`.

## In the browser

`terminal.html?run=ui_draw.fs` runs a program: the window is drawn in
the page, above the terminal, with the elements of the browser. The same
words, with these differences:

* The window is moved by its title bar, past the edges of the page
  too (the point taken stays in the page, so that it can be taken
  again). With `ui-onresize` it has a grip at its bottom right corner.
* Its title bar has, as on a desktop, a button to minimize (the window
  becomes its title bar, at the bottom left) and one to maximize (the
  whole page; a double click on the title does the same). Maximized,
  the text boxes grow, and a canvas with `ui-onresize` takes the room
  left.

* There are no file paths. `ui-file-open` asks the user for a picture,
  which `ui-picture-load` then knows by its name. `ui-file-save` asks
  for a name, and `ui-picture-save` downloads the PNG file.
  `ui-text-open` reads the text file the user chooses, `ui-text-save`
  downloads the text under the name given.
* A text given to Forth (`ui-text@`, `ui-text-open`) goes through a
  buffer of 32 KB that grows in the dictionary for a longer one; only
  when the dictionary (4 MB in all) has no room is it cut, with a
  message.
* `-1 ui-screen-window`: `screen` (gfx, TIC-80) then opens in a window
  of the page, of the size asked, moved by its title bar, its close box
  as `quit!`, instead of over the whole page; `0 ui-screen-window` goes
  back. Elsewhere it does nothing: SDL opens a window already. That
  window has the buttons to minimize and maximize too (maximized, the
  picture grows to fit), and leaves the page usable: a text box of the
  `ui` window can be typed in while the program runs (the keys go to the
  program again after a click on its picture).
* `ui-screen-stop`, after a button: a click on it while a screen is
  open ends the program as its close box does, then its action runs.
  `ui_live.fs` uses it so that Run starts the program again with the
  code as it is now, in the same place.
* The dialogs are boxes of the page, with the same buttons.
* `bye` after `ui` does nothing: the programs end with `ui-run bye`, and
  the prompt is there once the window is closed.
* Cells have 32 bits: a program that needs large numbers uses double
  cells, as the converter does.
* `include name` reads a file served beside the page (`include
  media/dice.f`); the other systems have it already.

## Limits

* One window at a time, one canvas in it. The widgets are all declared
  before `ui-run`.
* While an action runs, the window waits: a long computation freezes it.
* With the console window (`--gui`), the console is not redrawn while
  `ui-run` runs.
* With `--gui`, type `ui` before defining words of your own: it changes
  the search order, and what was defined before is no longer found.
* Haiku with IUP: the application does not answer `hey`, and probably
  neither the "Quit" of the Deskbar nor the shutdown of the system,
  while `ui-run` runs. The close box of the window works. The native
  library answers, and a quit request does what the close box does
  (tried from a terminal, not with `--gui`).

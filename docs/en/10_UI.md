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

On Android, `ports/android/build_iup_apk.sh` builds a separate APK
where lugforth, IUP with its Android driver and the relay are one
library: the `ui` programs run in native Android widgets, chosen from
a list (see ports/android/README.md).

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
`git`. macOS needs only the compiler of Xcode (`xcode-select --install`)
and `git`: the windows are those of Cocoa, the driver of IUP that iup-go
builds there (`ports/iup/Makefile`; written for macOS, not built here).
`make -C ports/iup GTK=1` takes GTK3 instead (MacPorts `gtk3` or Homebrew
`gtk+3`, with `pkg-config`), which there wants an X server: XQuartz and
`DISPLAY`, else `ui` says "no display".

On Haiku `ninja posix` builds the native library itself, and `ninja
haiku-iup` the IUP one.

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

On Linux the release archive and the AppImage (from 2026.12.18.11)
carry `liblugiup.so` beside `lugforth`, built against GTK3 3.24 of
Debian 10. GTK3 itself is not inside: it is the one of the desktop,
present on nearly every Linux desktop.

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
| `ui-check-item` | `( a n xt -- w )` | a line of the menu with a tick: a click ticks or unticks it, then runs xt; `ui-value@` and `ui-value!` read and set it |
| `ui-last` | `( -- w )` | the widget just added |
| `ui-onchange` | `( xt -- )` | xt runs when the last widget changes |
| `ui-ondouble` | `( xt -- )` | xt runs on a double click on a line of the last list (`ui-value@` is that line). A library older than this word ignores it |

## Reading and changing

| word | stack | what |
|---|---|---|
| `ui-text@` | `( w -- a n )` | the text: copy it to keep it |
| `ui-text!` | `( a n w -- )` | changes it |
| `ui-value@` | `( w -- n )` | check and check item: true or false; list and choice: the line from 1, 0 for none; slider |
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

`ui-message`, `ui-ask`, `ui-file-open`, `ui-file-save` and
`ui-colour-ask` are deferred: a desktop shows them in windows of its own
(`ui_desktop.fs` does, for its programs too). `ui-native-message` and
the other `ui-native-...` words stay those of the system or the browser.

A message of several lines is written between `r|` and `|` (or with
`s\"` and `\n`, 255 characters at most). In the browser an `https://`
address in a message or a question is a link that opens in another tab;
with IUP or on Haiku it is plain text.

The picture of `ui-picture-button` is w by h pixels from the address a,
4 bytes each: red, green, blue, opacity (0 to 255, up to 256 by 256). It
is copied: the same buffer serves for the next button.

## Running, keys, time

| word | stack | what |
|---|---|---|
| `ui-run` | `( -- )` | shows the window and obeys it |
| `ui-quit` | `( -- )` | ends `ui-run` |
| `ui-onclose` | `( xt -- )` | the close box runs xt, which calls `ui-quit` or not |
| `ui-onkey` | `( xt -- )` | xt runs on a key; the keys of the numeric keypad come as the characters of the main keys (`0`-`9`, `+ - * / . ,`, and Enter as 13) on IUP as in the browser |
| `ui-key` | `( -- c )` | its code |
| `ui-after` | `( ms xt -- )` | xt runs once, ms milliseconds later |
| `ui-step` | `( -- )` | waits for one event and runs its action |
| `ui-poll` | `( -- )` | runs the actions waiting, without waiting |
| `ui-onkeys` | `( xt -- )` | xt runs when a key goes down (`ui-mouse-kind` is `ui-key-down`) and up (`ui-key-up`) on the canvas |

`ui-after` asked again for the same word before it ran puts it off. A
word that asks for itself again needs a `defer`.

`ui-step` is for a loop of its own inside an action, a terminal waiting
for a key for instance: the other windows stay alive meanwhile.
`ui-poll` is for a loop that draws without waiting (a game): it runs
what is waiting and returns at once.

Beside the characters, `ui-key` gives the same codes on every system
(those of IUP): `ui-k-left`, `ui-k-right`, `ui-k-up`, `ui-k-down`,
`ui-k-home`, `ui-k-end`, `ui-k-pgup`, `ui-k-pgdn`, `ui-k-del`; Ctrl with
a letter is `ui-k-ctrl` or-ed with the capital letter (`ui-k-ctrl
[char] Q or`), Shift with one of these keys adds `ui-k-shift`. Enter is
13, Escape 27 (IUP gives `K_ESC`, made 27 by `lugiup.c`), Tab 9,
Backspace 8.

## Several windows

`ui-window` called while `ui-run` runs (in an action) makes another
window; `ui-run` then shows it and returns at once, and the first
`ui-run` obeys both. Each window has its own widgets, canvas, keys and
close box; an action runs with its window current, so the drawing words
and `ui-quit` go to it.

| word | stack | what |
|---|---|---|
| `ui-this` | `( -- win )` | the window being built, or whose action runs |
| `ui-close` | `( win -- )` | that window goes (the first one ends `ui-run`) |
| `ui-onclosed` | `( xt -- )` | xt `( win -- )` runs after any window closed |
| `ui-front` | `( win -- )` | above the others, no longer minimized |
| `ui-use` | `( win -- )` | drawing goes to that window, until the next event |
| `ui-maximize` | `( -- )` | the window being built takes the whole screen |
| `ui-visible!` | `( f w -- )` | shows or hides a widget; hidden, it takes no room, and the window grows or shrinks with what it shows; on the handle of `ui-code`, it shows or hides the list of the words (the box stays) |

`ui-quit` in a second window closes only that one. Up to 16 windows.

## A desktop: windows inside a window

`ui-area[` ... `]ui-area` puts an area in the window being built. The
widgets declared in between go in it at the place `ui-move` gives them
(the icons of a desktop), and every window made after it is a window
inside that area, framed by the widgets of the toolkit: a title bar that
moves it (a double click fills the area), buttons that hide it
(`ui-front` brings it back), fill the area or close it, a corner that
sizes it. It stays on the area, closes with the window of the area, and
its keys and actions are its own, as for the other windows.

| word | stack | what |
|---|---|---|
| `ui-area[` | `( -- )` | an area: the windows made after it are inside |
| `]ui-area` | `( -- )` | the end of what goes in it |
| `ui-move` | `( x y w -- )` | a widget of the area at x, y |
| `ui-icon` | `( a w h ta tn xt -- )` | a flat button, the picture above the text ta tn, that runs xt; dragged, it moves and xt runs with `ui-mouse-kind` = `ui-icon-moved`, `ui-mouse` its new place |
| `ui-area-colour!` | `( rgb -- )` | the colour of the area |
| `ui-area-size!` | `( w h -- )` | a fixed size of the area, in pixels; `0 0`: it fills its window (at first) |
| `ui-title-colour!` | `( rgb -- )` | the colour of the title bars of the windows inside; -1: the usual one |
| `ui-picture-menu[` | `( a w h -- )` | a button with a picture that opens a menu: its `ui-item` follow |
| `]ui-picture-menu` | `( -- )` | its end |

With IUP the windows inside are made of IUP widgets in the area (Linux;
Windows not tried); in the browser they are boxes of the page inside it;
on Haiku they are windows without the border of the system, floating
above the window of the area only, kept on its area and moved with it.

## The canvas

One per window. It starts white; colours are `$RRGGBB`; the origin is at
the top left.

| word | stack | what |
|---|---|---|
| `ui-canvas` | `( w h xt -- )` | a canvas of this size; xt runs on the mouse |
| `ui-mouse` | `( -- x y )` | where the mouse is, in xt |
| `ui-mouse-kind` | `( -- n )` | `ui-down`, `ui-drag` or `ui-up` (left button); `ui-hover` in the action of `ui-onhover` |
| `ui-onhover` | `( xt -- )` | xt runs when the mouse moves over the canvas with no button held: see `ui-mouse` |
| `ui-browse` | `( a n -- )` | opens a web address (`http`, `https`) in the browser; on the web, and when it cannot, shows it in a message |
| `ui-hand` | `( f -- )` | true: the pointer over the canvas is a hand, as on a link; false: the usual one |
| `ui-button-width` | `( n -- )` | the buttons made after it are n pixels wide, to line up keys of different texts; 0: the width of the text. A library older than this word ignores it |
| `ui-button-color` | `( bg fg -- )` | the buttons made after it have the background bg and the letters fg, as `$rrggbb` (`$d07818 $101010 ui-button-color`); a negative bg gives back the colours of the system. The colours do not follow dark mode. A library older than this word ignores it |
| `ui-stretch` | `( w -- )` | the widget w takes the room the window gives it; its own size is the least (the keys of a calculator). In the browser too. A library older than this word ignores it |
| `ui-zoom` | `( -- )` | the window shown next: its texts grow with it (by the ratio of its size to the first one) and it is never smaller than at first. Native libraries only (the browser does nothing) |
| `ui-width!` | `( n w -- )` | a width of n pixels for the widget w (a list); 0 gives back the width of its content. A library older than this word ignores it |
| `ui-recolor!` | `( bg fg w -- )` | the button w that exists takes the background bg and the letters fg (`$rrggbb`); a negative bg gives back the colours of the system. A library older than this word ignores it |
| `ui-font!` | `( pt w -- )` | the text of the label or button w in pt points, bold, same family (the result of a calculator). A library older than this word ignores it |
| `ui-right!` | `( w -- )` | the text of a label on the right (numbers). A library older than this word ignores it |
| `ui-button-focus` | `( f -- )` | false: the buttons and drop down lists made after it cannot take the keyboard focus (a click or Tab leaves it where it was), so a key such as Enter that the program reads with `ui-onkey` does not also press a button; true brings the usual back. A library older than this word ignores it |
| `ui-code-size!` | `( n -- )` | the size of the text of `ui-code`, in points, 6 to 48 (10 at first) |
| `ui-code-theme!` | `( n -- )` | the colours of `ui-code`: 0 default, 1 colorforth, 2 default on a light paper, 3 solarized, 4 colorforth and 5 solarized on a light paper (the schemes of `writhdeck`, with their paper) |
| `ui-dark@` | `( -- f )` | true in dark mode. On the web it follows the button of each title bar (kept in the browser, else the system's choice), and the windows turn dark; on the other platforms it is only a state that `ui-dark!` sets, the windows keep the colours of the system |
| `ui-dark!` | `( f -- )` | dark mode on or off; runs the action of `ui-ondark` |
| `ui-ondark` | `( xt -- )` | xt runs when dark mode changes (the button, or `ui-dark!`): the program draws again with its own colours. A canvas and its pictures are never turned dark by the library |
| `ui-ink` | `( rgb -- )` | the colour |
| `ui-pen` | `( n -- )` | the thickness, 1 to 64 |
| `ui-dot` | `( x y -- )` | a dot |
| `ui-line` | `( x0 y0 x1 y1 -- )` | a line |
| `ui-rect` | `( x0 y0 x1 y1 -- )` | a rectangle, from two corners |
| `ui-fill` | `( x0 y0 x1 y1 -- )` | a filled rectangle |
| `ui-circle` | `( x y r -- )` | a circle |
| `ui-polygon` | `( a n -- )` | a filled shape with smooth edges |
| `ui-print` | `( a n x y -- )` | text in the ink, 8 by 8 pixels a character |
| `ui-print-scale` | `( n -- )` | the size of `ui-print`, 1 to 8 times |
| `ui-erase` | `( -- )` | all white |
| `ui-keep` | `( -- )` | keeps the picture, |
| `ui-restore` | `( -- )` | and brings it back: for a shape being drawn |
| `ui-pixel@` | `( x y -- rgb )` | a pixel, -1 outside |
| `ui-picture-save` | `( a n -- f )` | writes a PNG file |
| `ui-picture-load` | `( a n -- f )` | reads a picture at the top left |
| `ui-pixels` | `( -- a )` | the address of the pixels, to write in (not in the browser) |
| `ui-pixels-from` | `( a w h -- )` | an image of w by h pixels, as big as the canvas allows, its proportions kept, black around it |

`ui-polygon` takes n points at the address a, an x cell then a y cell
for each, in sixteenths of a pixel (`16 *` for whole pixels), up to 256
of them. It is filled with the ink, by the even-odd rule.

`ui-pixels` gives the pixels of the canvas, 4 bytes each (red, green,
blue, opacity) from the top left, row after row: a program that writes
them itself sees them at the next wait (`ui-step`, `ui-poll`).
`ui-pixels-from` takes pixels of the same kind, of any size: the
desktop shows the frames of `gfx` with it, so that their window can be
made bigger or smaller.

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
* `examples/games/qaranta/ui_qaranta.fs`: QARANTA, the game of Steve
  Gardner, against the computer (see its README).
* `examples/utils/ui_live.fs`: Forth live: paste code, "Run" shows
  what it printed and left on the stack, Load and Save a text file; a
  TIC-80 cartridge runs as one. The code is in colours, with the list
  of the words it defines (`: name`) beside it, a click goes to one;
  "Clear window" empties the code and the output after a question. In
  the browser, the box "Run windowed" (ticked at first) opens the
  screen in a window beside the editor; unticked, the screen takes the
  whole page.
* `examples/utils/ui_desktop.fs`: a desktop made of these windows, in
  the look of the toolkit. The logo at the top left is a button with its
  menu (the programs of the icons, Lugforth live, a Forth terminal, the
  files, the settings, Quit); the bar beside it has a button for each
  window it opened, a click brings that window back above the others.
  Its icons are those of the SDL desktop (`desk` lines of
  `lugforth.ini`), flat buttons with an emoji before their name (kept
  without it in the ini, that the SDL desktop also reads): a click (or a
  double click, chosen in the settings) starts one, a drag moves it (its
  place is kept). What they start opens in a window inside the desktop:
  Lugforth live and the other programs of the `ui` words, the files, the
  settings, writhdeck in a terminal window (ed is typed in the Console,
  it has no icon here, nor has the Forth terminal of the SDL desktop:
  Console is the same prompt), and the screen of a `gfx` program (SDL
  draws in a hidden window, each `flip` copies the frame, the keys and
  the mouse of that window go to `gfx`; one at a time), scaled with its
  proportions kept, so that its window can be made smaller or bigger,
  and smaller than a desktop of a fixed size. Console opens the console
  of SDL (that of `lugforth --gui`) in such a window too, with what it
  starts (a game runs in it, Esc or its close box brings back the
  prompt). The files have a Delete button, after a question (a folder
  must be empty). The settings choose the colour of the desktop, that of
  the title bars, a fixed size of the desktop (or filling the window),
  the size of the letters of the Forth terminal and one or two clicks
  for the icons, and the icons to hide (a hidden one stays in the menu
  of the logo), kept in `lugforth.ini` with the size of the last
  terminal window (`desk-bg`, `desk-title`, `desk-area`, `desk-term`,
  `desk-term-font`, `desk-click`, `desk-hide`; not kept in the browser).
  Messages, questions, the colour chooser and, outside the browser, the
  choice of a file open in windows of the desktop too, those of its
  programs as well. In the browser there are no files and no editors:
  their icons are left out, and the screen of `gfx` opens in a window of
  the page inside the desktop.

```sh
out/posix/lugforth examples/graphics/ui_draw.fs
```

On the web they are `terminal.html?run=ui_convert.fs`, `ui_draw.fs`,
`ui_pig.fs`, `ui_chess.fs`, `ui_draughts.fs`, `ui_live.fs` and
`ui_desktop.fs`.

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

* One canvas in a window. The widgets of a window are all declared
  before its `ui-run`.
* While a `gfx` program runs from the desktop, the other windows answer
  only when it calls `flip` or `events`.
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

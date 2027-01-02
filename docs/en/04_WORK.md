# Lugforth at work

The tutorial taught the language. These chapters show what Lugforth
adds around it. They are independent: read the one you need.

## 11. The prompt and its comforts

**Editing a line.** In a terminal, in the console window and on the
boards, the line you type can be edited: arrows, Home and End move the
cursor, Up and Down bring back the last 64 lines, Ctrl+A and Ctrl+E go
to the start and the end of the line. **Tab
completes** a word, and after `include` it completes a file name.

**Long output.** A command that prints a lot stops at each screenful
with `-- more --`: space shows the next page, Enter one line, `q` stops.
`pager-off` turns this off.

**Running a file.** `lugforth game.fs` loads a file and leaves you at
the prompt; `lugforth -e "1 2 + . cr bye"` runs one line and leaves.
Inside the prompt, `include game.fs` loads a file, and `needs game.fs`
loads it only once.

**The console window.** `lugforth --gui` opens the prompt in a window,
with a TrueType font, the mouse, copy and paste, and a menu behind the
button at the top right (or F10): the examples, the text size, the
colors, the fonts. Ctrl+ and Ctrl- change the size, Alt+Enter goes full
screen. On Android and in the browser the console is already a window.

**Command line.** `lugforth --help` lists the options: `lugforth file.fs`
runs a file, `lugforth -e words...` runs words, `lugforth --gui [file.fs]`
opens the console window. `--zoom 150` (first on the line, or the
variable `LUGFORTH_ZOOM=150`) shows every SDL2 window 150 percent of its
size (50 to 400): the window of the console too, whose text then grows
with it unless a size was chosen in the menu View. `window-zoom` holds
that percentage.

**Finding your way.** `info` shows the banner and a short help,
`help dup` what the manual says of a word (see [Help](#help)), `words`
lists the words, `see name` shows how a word is written. The reference
of every word is the last part of this manual.

### Layers in brief

Lugforth keeps the words of the Forth 2012 standard apart from its own.
A bare prompt knows the standard words (`forth`), the file commands
(`shell`: `ls`, `cd`, `cat`...) and the programs (`apps`: `ed`,
`writhdeck`, `gfx`, `ui`...). The extensions for programs
(`{ locals }`, `r|` strings, tasks...) are one command away:

```
> layers          \ the layers and the other vocabularies
> layers-all      \ turn every layer on
> layers-base     \ the standard words only
```

A file loaded with `include` always sees every layer, so a program
never has to think about it.

### Help

`help dup` shows what the manual says of a word: its stack effect, what
it does, and the sections to read. `help The stack` shows a section by
its title, and `help topics` lists the chapters. This reads `MANUAL.md`,
looked for beside `lugforth`, in `share/doc/lugforth` (where
`make install` puts it) and in the `lugforth.lug` beside it. Set
`LUGFORTH_DOC` to the folder if it is elsewhere.

The manual is the French one when the system is in French (`LC_ALL`,
`LC_MESSAGES` or `LANG`). `help-fr` and `help-en` choose the language
until you leave.

### Libraries

A few big libraries are not built in: they are files of the `lib`
folder, read when needed. Most load by themselves when you call their
word (`writhdeck`, `opengl`, `gfx-tic80`). For the others:
`lib-needs httpd.fs` loads a small web server, `lib-needs telnetd.fs`
a Telnet server, `lib-needs pthreads.fs` threads on several cores.

### Packages

A package is a program or a library somebody else wrote, kept in a git
repository. You get it from a *source*: a list of packages that you
chose to trust. This needs `git` (Linux, macOS, Haiku, Termux).

```
lugforth --pkg add-source NAME https://github.com/someone/their-list
lugforth --pkg list
lugforth --pkg install hello
lugforth --pkg run hello
```

An installed library loads with `lib-needs hello`. The other commands
are `installed`, `remove`, `sources`, `remove-source`, and:

- `refresh` reads the lists again. Nothing installed changes;
- `upgrade` moves a package (or all of them) to what the list says now,
  and asks first;
- `rollback` goes back to the version before.

At the prompt, `lib-needs pkg` gives the same as words: `pkg-list`,
`pkg-install hello`, and so on.

A package runs with all your rights, like any program: add only the
sources you trust. A list is read, never run, and it names the exact
commit of each package, so what you get is what its author looked at.

To publish your own, make a git repository with one file named
`packages`, an entry for each package, and a blank line between them:

```
Package: hello
Version: 1.0
Repo: https://github.com/you/hello
Commit: the 40 digits that git rev-parse HEAD gives
License: MIT
Description: says hello
```

The repository of the package `hello` has a file `hello.fs` at its root.

## 12. Editors

Lugforth carries two text editors, for the terminal and the console
window.

### ed

`ed file.fs` opens or creates a file. Code is shown in colors.

| Keys | Action |
|---|---|
| arrows, Home, End, PageUp, PageDown | move |
| Ctrl+arrows | by word |
| Shift+arrows | select |
| Ctrl+C, Ctrl+X, Ctrl+V | copy, cut, paste |
| Ctrl+Z, Ctrl+Y | undo, redo |
| Ctrl+F, F3 | find, find next |
| Ctrl+G | go to a line |
| Ctrl+S, Ctrl+Q | save, quit |
| Ctrl+T | next color theme |

### writhdeck

`writhdeck notes.md` is the same editor turned to writing: the text is
wrapped in a centered column, Markdown and txt2tags are colored, and the
status bar counts your words and your progress toward a daily goal. The
Esc key opens its menu: focus mode (only the current paragraph is
bright), Hemingway mode (no going back), a timer, an outline of the
headings, statistics, replace, autosave. `writhdeck` alone shows a file
browser.

### Blocks

The oldest way of keeping Forth source is the **block**: 1024 characters
in a numbered slot of a file. `use squares.fb` picks the file, `1 list`
shows block 1, `1 load` runs it, and `blocks-editor` edits it with a
screen editor. Files are simpler, but blocks work on every board and
are what the first Forths used.

The editor takes the block number as `list` and `load` do:

```
use squares.fb
1 blocks-editor         \ edits block 1
blocks-editor           \ the block last listed (with an empty stack)
```

A block is 16 lines of 63 characters. `^S` saves, `^Q` quits, `PgUp` and
`PgDn` change block, `^G` goes to a block by its number, `^L` saves and
loads the block, `^X` cuts a line, `^C` copies it, `^V` pastes it, `^N`
opens a blank line, `^T` turns insertion on or off and `^U` brings back
the block as it was last saved. `blocks-editor 1` works too.

## 13. Drawing, sound and games

Three families of words, from the simplest to the richest: draw and play
straight from the prompt, write a small program with its own window, or
run one of the games that come with Lugforth. They all use the `gfx`
words, so what you learn at the prompt is what the games use.

### Drawing at the prompt

Type `graphic` once, then draw as on an 8-bit micro: the drawing shows
at once, under the text. `gfx` typed at the prompt does it too.

    graphic
    red color 200 100 50 30 box
    green color 320 240 60 disc
    cyan color 100 300 70 circle
    yellow color 20 20 300 200 line

![A drawing made at the prompt](../images/manual_graphic.png)

The drawing area is 640 by 480 points. The words:

| Word | Effect |
|---|---|
| `red color` | choose the pen color (`black white red green blue yellow cyan magenta orange purple pink brown gray`) |
| `$ff8800 color`, `r g b rgb` | any other color |
| `5 ink` | a color by number, 0 to 15 |
| `x y dot` | one point |
| `x1 y1 x2 y2 line` | a line; `lineto` goes on from the last point |
| `x y w h box`, `x y w h frame` | a filled, an empty rectangle |
| `x y r disc`, `x y r circle` | a filled, an empty circle |
| `x y paint` | fill the area around that point |
| `cls`, `page` | clear the drawing, clear the text |
| `n graphic-zoom` | show the drawing n times bigger |

Nothing stops you from putting these in a word and calling it: that is
how a program is born. A drawing is just a colour and a few numbers.

### Sound at the prompt

Type `sound` in the console window (or `gfx` anywhere else), then:

    440 300 beep                       \ a note: frequency in Hz, length in ms
    s" t140 o4 l8 c d e c e4 g4 r4 >c2" play

`play` reads a melody written in *MML*, the notation of the music
commands of the old BASICs: the letters `c d e f g a b` are the notes,
`#` and `-` sharpen and flatten, a number after a note is its length (4
a quarter, 8 an eighth), `r` is a rest, `o4` chooses the octave (`<` and
`>` go down and up), `t140` the tempo, `v8` the volume and `w1` the
wave. A comma starts another voice, and all the voices play together:

    s" t120 o4 l8 e d c d e e e4, o3 l4 c g c g c2" play

The shape of the sound is chosen with `square triangle saw noise sine`,
and `adsr ( attack decay sustain release -- )` gives each note an
envelope: `10 80 60 120 adsr` is a plucked string, `300 0 100 300 adsr`
a slow swell. `adsr-off` goes back to the plain note and `silence`
stops everything.

### A first program with a window

At the prompt, drawing happens immediately. A program does the same
thing again and again, many times a second: that is the *frame loop*.
Here a red square follows the arrow keys:

```forth
gfx
3 to zoom  320 240 screen        \ 320 x 240 points, shown 3 times bigger
variable x  variable y   100 x !  100 y !

: move ( -- )
  key-left  pressed? if -2 x +! then
  key-right pressed? if  2 x +! then
  key-up    pressed? if -2 y +! then
  key-down  pressed? if  2 y +! then ;

: draw ( -- )  black color cls  red color x @ y @ 20 20 box  flip ;

: run ( -- )  begin events move draw quit? until close-screen ;
run
```

Four ideas are enough: `screen` opens the window, `events` reads the
keyboard and the mouse once per frame, the drawing words paint a hidden
image, and `flip` shows it. `pressed?` asks whether a key is down
(`[char] a pressed?` for a letter), `mouse-x` and `mouse-y` give the
pointer, and `quit?` becomes true when the window is closed.

Going further needs only more words of the same kind: `gfx-image` loads
pictures, `gfx-font` draws text in a TrueType font, `gfx-sound` plays
samples and `gfx-abc` plays tunes written in ABC notation. The complete
list, with the stack effect of every word, is in the chapter *gfx word
reference*.

### Games to read and play

The `examples/games` folder holds complete programs, short enough to
read. Run one with `lugforth examples/games/gfx_breakout.fs`.

![Breakout, 200 lines of Forth](../images/manual_breakout.png)

| Program | What |
|---|---|
| `gfx_snake.fs` | Snake, the shortest: the best one to read first |
| `gfx_breakout.fs`, `gfx_tetris.fs`, `gfx_2048.fs` | the classics |
| `gfx_pacman.fs`, `gfx_digger.fs`, `gfx_loderunner.fs` | arcade games with sprites |
| `gfx_floe.fs` | a sliding puzzle, 24 levels found by a solver |
| `gfx_corridor.fs`, `gfx_dungeon.fs`, `gfx_raycaster.fs` | 3D views drawn by the program itself |
| `chess/`, `draughts/`, `reversi/`, `qaranta/`, `hexxataxx/` | board games against the computer |
| `halebarde/`, `mortelle/`, `ur/` | Halebarde et Gonfanon, Mortelle, the Royal Game of Ur (also in 3D, `ur/gl_ur.fs`) |
| `zmachine.fs` | plays text adventures (Infocom, Inform) |
| `fm/gfx_fm.fs` | a synthesizer you play with a MIDI keyboard |
| `synth/gfx_synth.fs` | a synthesizer in stereo, with a chorus and a reverb |

Most of them also run in the web browser, with touch buttons on a phone:
look for them on the site.

## 14. Windows and 3D

### Native windows

The `ui` words build real windows with buttons, menus, lists, text
boxes and a drawing canvas, using the widgets of the system. A window is
described from top to bottom, then `ui-run` shows it:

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

The words given to buttons and menus (here `greet`) run when the user
clicks. The same words work in the browser, on Windows and on Android
without any installation; on Linux they need a small library, built once
with `make -C ports/iup`. The chess game of the examples is written this
way: a board drawn on a canvas, menus, buttons, and a Forth engine
behind.

![Chess in a ui window (examples/games/chess/ui_chess.fs)](../images/manual_chess.png)

The other widgets, the dialogs, the canvas and the saving of settings
are in the chapter *Native windows*. Run `lugforth
examples/utils/ui_live.fs` for a small editor where you can type Forth
and see the result in a window.

### 3D

`opengl` draws with the graphics card, on Linux and in the web version.
A program gives a small *shader* (the code that colors each point) and a
list of vertices. This one draws an orange triangle:

```forth
opengl

: vs r|
layout(location = 0) in vec2 place;
void main() { gl_Position = vec4(place, 0.0, 1.0); }
| ;
: fs r|
out vec4 color;
void main() { color = vec4(1.0, 0.6, 0.1, 1.0); }
| ;

create triangle  -0.8e sf, -0.8e sf,  0.8e sf, -0.8e sf,  0e sf, 0.8e sf,
create black  0e sf, 0e sf, 0e sf, 1e sf,

: demo ( -- )
  400 400 gl-screen
  vs fs gl-program gl-use
  triangle 24 gl-buffer drop
  0 2 8 0 gl-pointer
  begin events  black gl-clear  0 3 gl-triangles  gl-flip
  key-esc pressed? quit? or until
  gl-close ;
demo
```

![The triangle](../images/manual_triangle.png)

Loading `.obj` models, matrices and textures are described in the
chapter *3D: the opengl words*.

## 15. Beyond the PC

The same Forth runs on small machines. Each of these has a README in the
`ports` folder of the sources with the exact steps; here is what to
expect.

**Android.** The APK has a start screen with three versions: the
terminal (the web version), the SDL2 games, and the native `ui`
windows. The examples are copied to a folder you can edit. A phone keyboard bar gives Tab, the arrows and Ctrl.

**Termux (Android).** `sh ports/termux/install.sh`, in a clone of the
sources, builds Lugforth on the phone. With the app Termux:GUI the `ui`
words work, and `lugforth-games` lists the games in windows, the Royal
Game of Ur and Mortelle included.

**In a web page.** The whole system, prompt included, runs in the
browser, and so do the games, with touch controls on a phone. Cells are
32 bits there instead of 64, which only matters for large numbers.

**Raspberry Pi, with no Linux.** Lugforth can start by itself on a
Raspberry Pi 3 (the Pi 4 is supported but less tested): it draws on the
screen, reads the keyboard and the mouse, plays sound, and keeps its
files on the SD card. `make -C ports/rpi run` tries it under QEMU on a
PC first. Alt+F1 to Alt+F4 open four independent terminals.

**PC, with no operating system.** A UEFI program on a FAT USB stick:
start the PC from the stick (F12 on many machines) and you have the
prompt, the `gfx` words, `include` and the editors. `make -C ports/efi
usb` builds the stick image.

**DOS.** `lugforth.exe` for a 386 or better, with graphics, mouse and
Sound Blaster sound: the games run. Tried in DOSBox.

**ESP32.** The ESP32 build, compiled and sent with the Arduino IDE,
gives a prompt on the serial line at 115200 baud, a small file system in
flash (`/spiffs`), an editor, and tunes in ABC notation on a buzzer.

**Raspberry Pi Pico and Pico 2.** The release has a zip with a `.uf2`
file: hold BOOTSEL while plugging the board and copy the file to the
drive that appears. The prompt is on the USB serial port. Files survive
a reset, and tunes play on a pin.

**Other targets.** A Game Boy Advance cartridge with a roguelike, a
module for the TIC-80 fantasy console, `lugforth-mini` (the smallest
Linux build, 110 KB) and a static build with no library are also made:
see the notes in the repository.

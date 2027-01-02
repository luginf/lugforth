# Features and examples: what exists and how it was tested

Editors, SDL2 words, games and ports of examples, with what was and was
not checked. Part of [README.md](../../../README.md).

## SDL2 multimedia

Short game-oriented words on top of libSDL2, for the POSIX build and
(same source, same words) the web build. Full docs: `docs/en/07_GFX.md`,
`docs/en/09_GFX-words.md` (every word), `docs/en/08_GFX-web.md`. Examples:
`examples/graphics/gfx_demo.fs`, `examples/games/gfx_breakout.fs` and
`examples/music/gfx_drums.fs` (a 16 step drum machine); these two also
run unchanged in the browser through `ports/web/gfx_breakout.html` and
`ports/web/gfx_drums.html`. `examples/games/gfx_roguelike.fs` uses the
tile sheet `examples/games/gfx_tiles.png` (drawn by
`examples/games/make_gfx_tiles.fs`, a lugforth program that writes the
PNG by hand with CRC-32, Adler-32 and a stored zlib block: no outside
assets; `examples/games/make_gfx_tiles.py` is the same program in
Python, kept to compare the two, same pixels) through `sdl2-image`
(`draw-part`, `image-tint`); `ports/web/sdl2.fs` has the same image
words on canvas and `ports/web/gfx_roguelike.html` runs the same file.
`load-image` retries a missing name without its directories on both
platforms. `examples/music/fm/` is a two operator FM synthesizer with a
keyboard on screen and MIDI input, on both platforms, deliberately kept
out of the interpreter (see its README); the interpreter only has the
hooks `render-hook`, `active-hook`, `latency` and `scan?`.
`examples/music/synth/` (2027.01.02.8) is a subtractive synthesizer in
stereo with a chorus and a reverb, in fixed point Forth: 23 tests
without a sound card, the window tried with the dummy drivers only
(pictures looked at, keys and mouse simulated), the sound measured and
not heard. For it `gfx` has two channels: `audio-stereo`, `hit-pan`,
`audio-queue2`, `stereo-hook` and `mix-right`. Every mono path goes
through `audio-send`, which doubles the samples; on the web only the
first three exist (WebAudio).
Since 2027.01.02.9 the FM synthesizer is in stereo too (`fm-spread`,
`fm-chorus`, `fm-reverb`): `music/synth/effects.fs` on Linux, WebAudio
on the web (measured in Firefox, in an `OfflineAudioContext`), nothing
on bare metal. Both are ALSA clients with a name of their own
(`midi-name`), typed as software synthesizers, and take program changes:
the events are tested by hand-written ones, not with a real sequencer.
`examples/music/gfx_pianoroll.fs` is a piano-roll sequencer (4 tracks,
chainable 16-step patterns, MIDI+soundfont playback, `.mid` and ABC
export); POSIX only, not ported to the web build.
`examples/music/abc_random.fs` makes random tunes in ABC (12 bars, voice
1 an arpeggio, voice 2 chords or counterpoint) and loops them on the PC,
the Pico and the ESP32 (see docs/en/dev/PORTS.md); its tests are in
`make -C examples test-ports`.

### Files


- `ports/posix/sdl2.fs` - core, lazy loaded: typing `sdl2` compiles the
  vocabulary. Extras loaded the same way: `sdl2-image`
  (`ports/posix/sdl2_image.fs`), `sdl2-ttf`, `sdl2-mixer`. All are
  pulled in by `ports/posix/posix_boot.fs`.
- `ports/web/sdl2.fs` - same vocabulary name and same words on a canvas
  (JS state in `context.sdl`, `JSWORD:` primitives). Only the short
  words exist there: no raw `SDL_` words, no image/ttf/mixer, no
  `wait sdl-error window-handle renderer pen sample-rate`. Pulled in by
  `ports/web/web_boot.fs`; `ports/web/BUILD` copies the example pages
  and files to `out/web`.
- Tests are NOT in the ninja build. Run by hand:
  `SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_tests.fs`
  (22 tests) `ports/posix/sdl2_media_tests.fs` (8 tests; images: a
  BMP it writes and, since 2026.12.03.3, the PNG of the logo with a
  1-bit palette, `docs/images/lugforth_logo.png`: run it from the top
  of the sources),
  `ports/posix/sdl2_abc_tests.fs` (18 tests) and
  `examples/music/fm/gfx_fm_tests.fs` (30 tests: MIDI parser and ALSA
  events, voices, pitch). `common/forth_namespace_tests.fs` lists the
  new vocabularies.

### Music: soundfont and ABC tunes

- `ports/posix/sdl2_mixer.fs` has `soundfont ( a n -- )` and
  `soundfont?` (`Mix_SetSoundFonts`): a `.sf2` or `.sf3` file, looked
  for as given, then by base name in the current directory, then in the
  directory of the script (`1 argv`). FluidSynth reads only files, so a
  soundfont cannot come from memory. Loading a MIDI from memory
  (`SDL_RWFromConstMem`, `Mix_LoadMUS_RW`) failed with "Unrecognized
  audio format" and was not pursued.
- `sdl2-abc` (`lib/sdl2_abc.fs`, `ports/web/sdl2_abc.fs`) reads
  tunes in ABC notation and plays them. The reader is shared:
  `lib/abc.fs` defines `abc-parser` in `internals`, a word that
  returns the reader's source as a string, which each platform loader
  evaluates (words in vocabulary `abc-int`, public ones in `sdl2`).
  POSIX writes a standard MIDI file to a temporary file made by
  `mkstemps` (a fixed name in `/tmp` failed when another user had made
  it), deletes it once loaded and plays it with the mixer; the web
  loader schedules WebAudio oscillators. Tests:
  `ports/posix/sdl2_abc_tests.fs` (18). A tune is written with
  `r~ ... ~` because ABC uses `|`.

## Editors: `ed` and `writhdeck` (editors/editor.fs, writhdeck.fs, *_tests.fs)

The editors moved from `ports/posix/` to `editors/` (2026-10-25): the
same two files serve the POSIX boot (`ports/posix/posix_boot.fs`),
Windows, the EFI and Raspberry Pi disks (`lib/`), the release packages
and the gforth loader. `editor.fs` loads `eval_copy.fs` (kept in
`ports/posix/`) only when `eval-copy` is not defined yet: the PC boot
has it already, a board has it in `lib/`. Under gforth `type` and `emit`
are defers read with `defer@`, and `emit` does not go through `type`
(the row cache redirects both there).

`ed` is a text editor in Forth; `writhdeck` is a port of WrithDeck
(original in `~/src/writhdeck`, Tcl/C, manual `writhdeck_MANUAL.md`)
built on top of it. Both are strings compiled on first use (`ed-src`,
`wd-src`), so no `|` inside the source.

Done in writhdeck: wrapped lines in a centered column, focus mode,
Hemingway, words and daily goal, stopwatch and countdown, outline (Esc
o), replace all, autosave, txt2tags/Markdown highlighting, themes, Esc
menu (`w f h t o v s r g a + - c x q ?`), word occurrences (Esc v), redo
(Ctrl+Y, also in ed), file browser (`writhdeck` alone or Ctrl+O: Enter,
n new, / filter, r rename, d delete, b backup to `backups/`, f favorite,
v cycles folder / favorites / recent files; both lists are kept in
`writhdeck.rec` beside the ini, lines `F path` and `R path`, 20
favorites and 10 recent files, the files chosen in the browser are noted
as recent; `*` marks a favorite in the folder view). Speed on a big text
(670 KB): Markdown colors are computed for the lines on the screen only
(`md-window`; a mark never leaves its line; `wd-scroll` marks the colors
stale when `top` or the number of rows changes), not for the whole text
at each key (that was 0.56 s); the word count of the status bar is
recounted at most every 20 times its own cost (`word-count`, the exact
`word-count!` serves the statistics). Ini key `highlight` (yes/no) turns
the colors off.

Only changed rows are sent (wrapped view): `wrap-row` draws a row into a
buffer by redirecting `type` (`rc-type`) and sends it only if it differs
from the last row sent to that line (`rc-cache`, `rc-send`); one key
costs about 170 bytes instead of 1400. The cache is emptied (`rc-reset`)
before and after the Esc menu (every overlay is reached from it), when
the size changes and at each load. Plain (not wrapped) view still
redraws everything. A jump far below the top counts the rows up from the
cursor (`wrap-scroll`), not down from the old top. Ini key `open_last`
(yes/no): with no file given, the first start opens the most recent file
of `writhdeck.rec` if it still exists (the Tcl WrithDeck opens its
browser).

No flicker: `tick` (once a second) redraws only when the timer runs, a
message was set, the word count is stale or the size changed (idle = 0
bytes sent to the terminal; it used to redraw the whole screen each
second), and `wrap-row` writes the text first and clears the rest of the
row after (it cleared the row before writing).

Line numbers (Ctrl+L, ini key `line_numbers`, wrapped view only): shown
on the first row of each paragraph, in a 6-column margin; the count of
the first line shown is kept from the last draw (`line-at`,
`cl-pos`/`cl-line`/`cl-len`), so a key costs a few lines, not a scan of
the text (the cache is dropped when the text changes before the cursor,
on load and after replace all). Cursor position: `writhdeck.rec` also
keeps lines `P position path` (byte position, 50 files, the oldest
dropped), so a file opens where it was left (`cp-start` at load,
`cur-mem` follows the cursor, saved by `stats-hook` and by `cp-flush` at
the end of each editing session). The Tcl WrithDeck keeps its own
`.writhdeck.json` (cursors as line/column, favorites, recents); Lugforth
does not read or write it, on purpose, so as not to risk corrupting it.

Daily statistics: the words written in each file each day (never
lowered, today's earlier sessions included) are kept as lines
`S day words path` in `writhdeck.rec` (day = days since 1970, shifted by
the ini key `utc_offset` in hours; only today's entries and those of
favorites are kept). Noted every 10 s while editing and on Ctrl+S,
Ctrl+O, Ctrl+Q. `Esc s` adds "Today, this file / all files"; `s` in the
browser lists the last 14 days. Tested in the unit tests (`dstr`,
`st-put`) and the pty test, natively and under gforth
(`python3 tools/editors_pty_test.py ports/gforth/writhdeck-gforth.fs`:
the editors must keep loading there, run it after each change of
writhdeck.fs or editor.fs). PageUp/PageDown work (checked in a pty, ed
and writhdeck).

Still to do, from the original (priority order):
1. Repetition detection (same word within a range) and spell check
   (Hunspell via `hunspell -a` pipe?).
2. Second workspace (F10) and vertical split view (F3/F4).
3. Ctrl+Q in an edited text returns to the browser (now it quits); modal
   commands `t s w q` of the original.
4. INI profiles/schemes, i18n. Esc followed at once by a letter is read
   as Alt+letter: the pty tests wait 0.5 s between them. Settings: `ed`
   keeps `editor.ini`, `writhdeck` `writhdeck.ini`, both in the ini
   format of WrithDeck (Tcl): `key = value`, `%`/`#` comments,
   `[sections]` ignored, parser `ini-text` in editor.fs, `ini-kv` /
   `ini-body` / `ini-defname` / `ini-load` are deferred and `wd-install`
   / `ed-plain` swap them. Never the Tcl program's own
   `~/Documents/writhdeck/writhdeck.ini` (its `[keys]`, `[schemes]`,
   `[profiles]` would be lost). Status bar zones
   `status_left/center/right` with tokens (`session`, `modes` are ours);
   `dry` makes `stype` only count, to measure a zone. Tests:
   `test-wd-ini` writes to out/tests, not to the user's home. Not run on
   the boards (no aarch64 or gnu-efi toolchain here). Both also run on
   the bare-metal board (ports/rpi, `ed` / `writhdeck` words, files in
   /lib): the POSIX-only parts are under
   `[defined] posix [if] ... [else] ... [then]` inside the source
   strings, keep them that way. The editors end with `only forth ...`: a
   file that is `include`d must save `current @` and put it back
   (`current !`) at its end if the caller may have pushed a vocabulary
   (`sdl2` at the prompt pushes one), as varvara_rpi.fs does:
   `definitions` after `previous` would otherwise leave the caller
   defining in `sdl2`.

## Blocks and `blocks-editor` (common/blocks.fs, blocks_editor.fs) - 2026-10-31

`common/blocks.fs` (uEforth) has the standard block words and a line
editor (`editor` vocabulary: `l n p r a d e wipe`). One buffer only: a
block that loads another breaks (the rest of the first is read from the
second), checked. `block` grows the file to n*1024 bytes only, the write
of `save-buffers` makes it (n+1)*1024: `blocks-editor` shows
`max(file blocks, n+1)`. Before `use`, any block word creates
`blocks.fb` in the current directory (a `1 list` in the repo leaves
one).

`blocks-editor [n]` (`lib/blocks_editor.fs`, loaded by
phase_filetools.fs after visual.fs, so in every boot with files) is a
string compiled on first use, like `visual`: no vertical bar inside
(`124 emit` draws the bars). 63 editable places per line (the 64th is
the newline of blocks.fs, moved with the line by cut/paste). Keys and
use: MANUAL.md, section Blocks. Raw mode as ed's `editor-raw` (IXON and
ISIG off, so Ctrl+S, Ctrl+Q, Ctrl+C reach it). Traps met:
`vocabulary x x definitions` without `also` replaces the top of the
search order (here termios: `[defined] new-termios` became false and
Ctrl+S froze the pty); the editor's words are early bound, so Ctrl+L
loads with the caller's order. Tested: `tools/blocks_editor_pty_test.py`
(17 checks, posix) and `blocks()` in tools/efi_qemu_test.py (3 checks:
typed on the serial line, Ctrl+C/Ctrl+V, saved on the FAT, loaded). Not
tried: the `--gui` window, the Pi, Windows, ESP32 (the string adds about
7 KB to the boot).

## Ports from eForth Windows (Marc Petremann, GPL) - done 2026-10-13

Source: https://github.com/MPETREMANN11/eForth-Windows (clone it into
the scratchpad to read). Its eForth is a ueForth (7.0.7.x), so lugforth
(7.0.11) loads most of it as is: `value/to`, `{ }`, `vocabulary`,
`:noname`, floats. Only the Windows parts (GDI, `Kernel32`, `structures`
with `L,`) had to be replaced. Sibling project `~/src/forks/uf-9` did
the same for a 16-bit Forth (its `PORTS-EFORTH.txt`).

In `examples/` (GPL, listed in NOTICE; `make -C examples test-ports`
runs the logic tests, `make smoke` the SDL2 one):
- `zmachine.fs` (+ `zmachine_tests.fs`, stories in `zmachine/`:
  `test.inf` bare v3/v5, `cave.inf` a small game with the Inform 6
  library, v5, to play:
  `lugforth examples/games/zmachine.fs examples/games/zmachine/cave.z5`;
  `cave_fr.inf` the same game in French, written for the French library
  of Lionel Ange (gitlab.com/auraes/inform6lib_fr, CC BY-SA, on top of
  the English 6.12.x library; NOT in this repository), compiled with
  Inform 6.45 `-Cu`: see the header of the file; the story brings its
  own alphabet and Unicode table, which `zmachine.fs` reads): Z-machine
  interpreter written from the standard 1.1, one file, versions 3, 4, 5
  and 8, `zplay story.z5`. Text only (no upper window: a v5 status line
  is dropped; the v3 one with `-1 zm-status !`), own save format,
  accents in UTF-8. Checked against `dfrotz` on `test.inf` (v3, v5, v8)
  and on a small Inform 6 library game (v5, v8: same text, save,
  restore, restart). About 2 million instructions a second. Also runs
  under gforth 0.7.9 (`gforth ports/gforth/zmachine-gforth.fs story.z5`,
  tests: `gforth examples/games/zmachine_tests.fs`): three
  `[defined] gforth` spots in the file (accept on a terminal or
  read-line, file-size double, ms-ticks); output identical to Lugforth's
  on test.z3, test.z5 and the library game z5/z8. Not done: version 6
  and 7, undo, colours, sound, timed input, Quetzal. Fortz (GPL) was
  only the inspiration, no code of it is used.
- `2048.fs` (+ `2048_tests.fs`): terminal game, `2048-play`. Tested in a
  pty; colors/layout not seen by eye.
- `3d.fs` (+ `3d_tests.fs`) and `gfx_3d.fs`: math, objects, rotation,
  perspective; SDL2 drawing checked only with the dummy video driver
  (pixel counts), not on a real screen.
- `gfx_plants.fs`: 3D wireframe trees and ferns on a grid, grown at random
  (explicit stack of branches, no recursion); arrows turn and tilt, `p`/`o`
  near/far, space new plants; the mouse too (drag with the left button to
  turn and tilt, wheel to zoom). Seen under Xvfb (2026-12-21); SDL2 only,
  no web page yet.
- `gfx_world.fs`: derived from `gfx_plants.fs`, an endless wireframe world
  to walk in: hilly ground (three octaves of value noise, a hash of the
  coordinates) and plants per 100-unit square, grown when the square comes
  within 300 units and kept in a 64-slot cache (one plant grown per frame),
  fading with the distance. Mouse: left-drag looks around, wheel zooms,
  right button walks forward; `i` inverts the camera sense of the mouse
  (look like a head, the default <-> grab the world); keys w a s d, arrows, space to run. Seen under
  Xvfb with xdotool (walk, drag, wheel); 3 ms a frame with the dummy driver
  (no real rasterising); floats of the hash and noise are 64-bit, so not for
  the web build (32-bit cells).
- `inference/` (inference.fs, weather.fs, lamp_diagnosis.fs, tests,
  Makefile, READMEs): facts, rules, `infer`.
- `gfx_2048.fs`: SDL2 front end of 2048.fs (bitmap digits,
  arrows/wasd/mouse swipe, slide+pop animation, `--no-anim`); checked
  with the dummy driver (pixel colors of tiles and digits), not by eye.
  Could be added to the Android Examples list. Ideas left: more
  inference examples from his docs (`INFERENCE/docs/*.odt`),
  `3Dmodelisation`/`dumpTool` extras, other upstream projects (lotto,
  6809, flog, BMP, HTTP). Verified in a real X window (display :0) for
  gfx_2048: see [PITFALLS.md](PITFALLS.md), last bullets. Gotchas met:
  `include` is relative to the including file; `if` at top level does
  not work (wrap in a word); `<# #s #>` takes a double, as in the
  standard (since 2026.10.27.2; before, one cell as in eForth):
  `n 0 <# #s #>`; `.r`, `random` ( n -- r ) are in `ansi_compat.fs`,
  `ms-ticks 1 or rand-seed !` seeds it.

## ANS words added to common/ansi_compat.fs - 2026-10-27

The words of Forth 2012 still missing, checked word set by word set
against the lists of the standard with `[defined]`: CORE EXT, DOUBLE,
LOCALS, SEARCH, STRING, MEMORY and EXCEPTION are now complete; FACILITY
lacks only TIME&DATE (a clock per port), FLOATING only REPRESENT and the
double precision words (the floats were single then, F@ was SF@), TOOLS
only CODE ;CODE ASSEMBLER, FILE five words that belong with the files
(READ-LINE WRITE-LINE INCLUDE-FILE FILE-STATUS REQUIRE). Choices: `TO`
is redefined last, to store in a 2VALUE and an FVALUE too (it recognizes
them by their DOES> code); `C"` is compiled as an `s"` whose text starts
with the count byte, so `see` reads it; SEARCH-WORDLIST puts the
wordlist alone in the search order around FIND; TRAVERSE-WORDLIST skips
the builtins of C (forks) and smudged words; `{: a b | c -- d :}` is
built on `(local)`, `|` locals start at 0. Tests in
`ansi_compat_tests.fs` (posix); on the web build they were checked by
hand (the test framework does not run there). Gerry Jackson's
forth2012-test-suite was first run on 2026-10-28, see the section below.
The pictured numeric output takes a double since 2026.10.27.2 (`#`
divides by the base with three u/mod on half cells, `pad` is 160 bytes
above `here` for the 128 digits of a binary double).

## Forth 2012 test suite (Gerry Jackson's forth2012-test-suite) - 2026-10-28

First run, and what it found. All fixed the same day:

- `FIND` was ueForth's `( a n -- xt | 0 )`. The primitive is now
  `(FIND)`, and `FIND` is the standard
  `( c-addr -- c-addr 0 | xt 1 | xt -1 )` (`ansi_compat.fs`).
- Number prefixes `#` `$` `%` with a sign after them (`$-ff`), and
  character literals `'a'` (`convert` in `common/core.h` and in
  `web.template.js`). `-$ff` still works.
- `+LOOP` ended half a turn early with a large step: the test is now the
  signed overflow of `index - limit + MIN_INT + step`
  (`primitives.h`, and the Forth versions in `boot.fs`).
- `2@` and `2!` had their cells swapped: the standard puts x2 at the
  address, x1 in the next cell. This also fixes the initial value of a
  `2VALUE`. Callers that read two cells written one by one got a `swap`
  (`esp32/optional/interrupts/timers.fs`, `sdl2_tests.fs`).
- A file was evaluated as one single line: `SOURCE` was the whole file,
  so `SOURCE >IN !` (skip the rest of the line, as `TESTING` of the
  suite does) jumped to the end of the file and the rest was silently
  ignored. `include-file` now reads it line by line (`evaluate-lines` in
  `including.fs`), `REFILL` gives the next line, and the words that read
  up to a delimiter (`(`, `.(`, `s"`, `r"`, `r|`, `r~`, `{`, `{:`,
  `locals|`, `e:`) go on to the next lines when they do not find it
  (`parse-more`, `parse-name-more` in `io.fs`). `evaluate` puts the
  input back in place after an error. Not done: the web build has its
  own `include-file` (`ports/web/utils.fs`), still one single line.

Second round (2026-10-28, version .2), all the word sets:

- Files: `READ-LINE`, `WRITE-LINE`, `FILE-STATUS`, `REQUIRE`, public
  `INCLUDE-FILE` (the old internal one is `include-fid`), `SOURCE-ID`
  gives the file id while a file is included. `FILE-SIZE`,
  `FILE-POSITION`, `REPOSITION-FILE` and `RESIZE-FILE` take and give a
  double cell number as the standard has it (`common/fileops.fs`, loaded
  before the first user of them; the ports keep their single cell
  primitives). The callers in the editors, the examples, `blocks.fs` and
  the gforth port were changed (`d>s`, `s>d`).
- The file words no longer move `PAD`: `s>zt` is `s>z` that gives `here`
  back (the suite fills `PAD`, opens a file and compares). `rename-file`
  keeps its first name with `s>z`.
- The POSIX file words give the error of `close`, `fsync`, `unlink`,
  `rename` and `ftruncate` (an `int` is sign extended first: `-1` was
  not negative on 64 bits).
- `ABORT"` was unconditional: it now takes a flag. An undefined word
  throws -13 (it was -1).
- `CMOVE` copies from the low end and `CMOVE>` from the high end, one
  character at a time, so that overlapping regions give the standard
  result (`cmove_up` and `cmove_down` in `core.h`, and in
  `web.template.js`). `RESIZE` leaves the old block as it was when it
  fails.
- `1.` `-$ff.`: a number with a point at the end is a double
  (`REC-DNUM`, ansi_compat.fs). `M*/` rounds as `/` does, down.
- `SUBSTITUTE`: names are compared without the case, as the words are,
  and a source that overlaps the destination gives a negative count.
  `REPLACES` keeps a zero length text.
- Blocks: `BLK`; `LOAD` sets it, `EVALUATE` clears it; `\` in a block
  goes to the end of the 64 character line; `REFILL` goes on to the next
  block; `SAVE-INPUT` gives 4 values and `RESTORE-INPUT` reads the block
  again; `EMPTY-BUFFERS` forgets the update.
- `[DEFINED]` and `[UNDEFINED]` leave the flag in any state, `[IF]`
  works inside a definition, `DOES>` ends the locals of the defining
  part, `#LOCALS` gives 16, the locals area holds 19.
- A regression found by running the web build under node: the Forth
  `LOOP` and `+LOOP` of the web build used `-1 1 rshift`, and the web
  `rshift` is arithmetic, so no loop ended. MIN_INT is now
  `1 cells 8 * 1- 1 swap lshift`. Check `ninja web` and a `do loop`
  after a change there.

`ninja forth2012` runs it (`tools/forth2012_test.py`: the suite is taken
from `$F2012_DIR` or cloned into `out/forth2012-suite`; it fails when a
word set has an error or a file is aborted). By hand, in a checkout of
the suite (the files `include` each other by relative name, and
`core.fr` asks for a line of text: give it one on stdin):

    printf 'hello world\n' | lugforth driver.fth

with a driver that includes, by absolute path and in the order of the
suite's `runtests.fth`, `prelimtest.fth`, `tester.fr`, `core.fr`,
`coreplustest.fth`, `utilities.fth`, `errorreport.fth`, then the
`...test.fth` of the word sets (`coreexttest.fth` before `filetest.fth`:
it defines `SI_INC`), then calls `REPORT-ERRORS`.

Result: all the word sets run by the driver pass (Core, Core extension,
Block, Double, Exception, Facility, File-access, Locals,
Memory-allocation, Programming-tools, Search-order, String): 0 errors.
The floating point sets (`fp/`) were not run.

For the comparison: pforth (upstream, 64 bit) passes Core and Facility,
stops on `BUFFER:`, `{:`, `UNESCAPE`, `CS-PICK`, `BLOCK` and `REQUIRED`,
and crashes on Double, Exception and Search-order. gforth 0.7.9 passes
everything but 2 tests of String (a zero length substitution: the names
of `REPLACES` are case sensitive there), and Search-order needs
`FORTH-WORDLIST SET-CURRENT` first.

## DO LOOP in C - 2026-10-27

`DO ?DO LOOP +LOOP` were Forth words (`common/boot.fs`, about twenty
primitives a turn for `LOOP`). They are opcodes of tier 2 now
(`(DO) (?DO) (LOOP) (+LOOP)` in `internals`, `common/primitives.h`);
`opcode-as (DO) DO` in boot.fs gives the Forth `DO` the code field of
the opcode, as `BEGIN` and `IF` are made, so `see` and the marks of
utils.fs still find one word. The return stack is laid out as before
(limit, then index: `I` is `R@`, `J`, `K`, `LEAVE`, `UNLOOP` unchanged).
The web build has no tier 2 and keeps the Forth versions. `see`
(2026.10.27.3): a word whose code field is a builtin's, as `DO` or `I`,
shows `C code: DO runs the opcode (DO)` instead of `Unsupported`
(`opcode-of` in utils.fs), and the literal xt that `postpone` compiles
before `,` shows as `POSTPONE DO` (`known-xt?` walks the vocabularies
and the builtins). `see DO` finds the compiling word `do` (case is
ignored); the runtime `DO` is in the vocabulary `internalized`:
`internals internalized see DO forth`. 1e7 turns of
`0 10000000 0 do i + loop` on posix: 554 ms before, 71 ms after. Same
results as gforth on `+LOOP` with negative steps and `LEAVE`.

## Games after r3forth (examples/games/gfx_tetris.fs, gfx_snake.fs, gfx_minesweeper.fs) - done 2026-10-19

r3forth (https://github.com/phreda4/r3, Pablo Reda, MIT, credited in
NOTICE) has its own syntax (`cond? ( ... )`, `:word`, fixed point
48.16): its code does not load here, the games are rewritten keeping its
ideas. Digits from the 3x5 bitmap of breakout, no fonts.
`games_tests.fs` (in `make test-ports`) loads them with `tetris-no-run`
etc. defined, which skips the game loop
(`[defined] x [if] [else] ... [then]` at the end of each file).
tools/efi_qemu_test.py plays them from the stick (screendump checks).
Not seen on the Pi under QEMU (same sdl2.fs). `color` resets the alpha
to 255: set `alpha` after `color`. Edges of keys: `just` keeps the last
state per key. `gfx_mastermind.fs` (ours, not from r3) follows the same
pattern: `mastermind-no-run`, tests in games_tests.fs, efi test. Other
r3 candidates: bdash (Boulder Dash, own sprites needed), sokoban (levels
of unclear license), raycaster, term demos (fire, matrix, torus),
util/penner.r3 easing, lib/sdl2poly.r3 polygon fill.

## Digger (examples/games/gfx_digger.fs) - done 2026-11-02

A Digger-like (the 1983 PC game), written from the rules as they are
widely described; the levels are drawn by chance, the pictures are
boxes. POSIX and web
(`terminal.html?run=gfx_spr.fs,gfx_digger_sprites.fs,gfx_digger.fs`);
it also runs on the DOS port (reported by the maintainer, 2026-11-04).

- The field is 15 x 10 cells of 20 x 18 pixels. The earth is kept in
  sub-cells of half a cell (30 x 20), so a tunnel grows by half a cell
  and the monsters can follow it: a link between two cells is open when
  the four sub-cells of both are clear (`link?`). Positions are in
  pixels, 2 a step (3 for a falling bag), a step every 16 ms with the
  fixed-step loop of `gfx_pacman.fs`; a character decides where to go
  only when it is aligned on a cell.
- Nobbins follow a breadth-first distance map to the digger (`bfs`),
  hobbins go straight at the digger and dig. A bag over a cell that
  becomes free wobbles, falls, breaks into gold after more than one
  cell, and can be pushed along a tunnel (not up or down). A digger dug
  in right under a bag who keeps pushing up props it: it shakes but does
  not fall until the digger leaves or lets go, and then it shakes 10
  steps more (`held?`, `bag-wobble`) so that he can get away. Firing
  with up held against a bag sends the shot down.
- The words are prefixed `dg-` or have unusual names (`bag.st`,
  `mon.t`...): a name like an `sdl2` word is shadowed on the web and DOS
  (see PITFALLS). `walk-to ( d -- )` and `fire!` hold the logic so that
  the tests can drive them without keys.
- Tests: the "Digger" section of `examples/games/games_tests.fs`
  (levels, tunnels, eating, streak of eight, bags, crush, push, distance
  map, monster choices, fire ball, bonus meal, spawn, lives, level
  done). Looked at in a real X window (Xvfb + `xdotool` + `import`) and
  in headless Chromium over CDP (the screen draws, the monsters come
  out, the digger digs and dies).
- The pictures are not code: they are in `gfx_digger_sprites.fs`, made
  with `gfx_spr.fs` and drawn by `gfx_sprited.fs` (next section). The
  body of the digger is the character `R`: the game changes its color
  (`spr-pal`) for the flash and the death.
- Left out compared to the original: the bonus-mode music, the second
  player, hand drawn levels (the 8 maps), the "digger gets a free life
  by cherries" detail; the sounds are beeps.

## Help (lib/help.fs) - done 2027-01-02

`help NAME`, `help TITLE`, `help topics`. Nothing of the manual is in
the binary: `ports/posix/help.fs` is a stub that loads `lib/help.fs`,
which reads `MANUAL.md` (or `MANUAL_fr.md`) at the first call.

- The places searched are in `hp-find`: `$LUGFORTH_DOC`, beside
  `lugforth`, the source tree, `../share/doc/lugforth`, `/usr`, then
  `docs/` in `lugforth.lug`.
- A word is found in the first column of the tables of the manual; then
  the sections that name it are listed. Else the name is a title.
- The text of the standard words is in `tools/words_ans.txt`, read by
  `tools/words_reference.py` to make `12_WORDS.md`.
- The language is that of the system, or of `help-fr` / `help-en`. The
  French descriptions are in `tools/words_fr.txt`: the word, the CRC-32
  of the English that was translated, the French. `words_reference.py`
  names the words that have none, or whose English changed since.
- On a terminal or in the console window the word is in red, "Read
  more:" inverted, the sections in italics (`hp-sgr`). Nothing of this
  in a pipe, or with `NO_COLOR` or `TERM=dumb`. The console window has
  no italics.
- Without the stub (Windows, web, boards) `help NAME` shows `info`.
- Tests: `lib/help_tests.fs`, in `ninja posix`.

## Packages (lib/pkg.fs) and make install - done 2027-01-02

`lugforth --pkg command`, or `lib-needs pkg` and the words `pkg-...`.
The idea is that of BasicForth (sources, a commit of 40 digits); the
code is ours. The option is caught in `ports/posix/autoboot.fs`, which
loads the library and runs `pkg-main`.

- `lib-needs NAME` finds `packages/NAME/NAME.fs` (`lib-pkg?`,
  `ports/posix/lib_path.fs`) after `lib/` and the zips: a package cannot
  replace a library of lugforth.
- What a list says goes into shell commands: names, commits and
  addresses are checked character by character (`e-good?`), then quoted
  (`cq`). git runs no hook and asks nothing. Descriptions are printed
  without control characters.
- A package is cloned aside (`packages/.new-NAME`), checked, then moved.
  Files changed by hand stop `remove`, `upgrade` and `rollback`.
- No dependencies between packages: one that needs another says so with
  `lib-needs`, which fails when it is missing.
- No source comes with lugforth: there is no official list yet.
- Tests: `lib/pkg_tests.fs` (40 commands, in `ninja posix`), local
  repositories only. Tried by hand over https. Not tried on macOS, Haiku
  or Termux. Windows has no `--pkg`.

`Makefile` only wraps ninja. `make install` builds nothing, so that
`sudo` leaves no file of root in `out/`. `uninstall` removes files by
name: with `PREFIX=~/.local`, `share/lugforth` also holds the settings
and the packages.

## Floe (examples/games/gfx_floe.fs) - done 2027-01-01

A sliding puzzle on the ice, asked for after a look at Dark Star for
BasicForth (https://github.com/bblodget/basicforth-dark-star, GPL v2;
its levels, story and pictures come from older games with no stated
license). Only the mechanics are kept, those of The Tinies (Macintosh,
1991): the code, the 24 levels and the pictures are ours. A penguin
slides and eats the fish on its way; a seal slides too, stops in front
of a fish, and serves as a stop for the penguin. No clock: the moves are
counted against the shortest solution.

- `floe.fs`: the rules, in standard Forth (`fl-can? fl-step fl-slide`),
  and the reader of levels. A level ends with its shortest solution,
  `rdlu` for the penguin and `RDLU` for the seal; the game plays it
  (`h`).
- `floe_solve.fs`: search in breadth over the positions (penguin, seal,
  fish left, in one cell) with a hash table. It also runs under gforth.
- `floe_make.fs`: draws levels by chance, mirrored so that they look
  made by hand, and keeps those whose solution has the length and the
  moves of the seal asked for. All 24 take about 3 s with
  `lugforth-jit`; another `fm-seed` gives others. Its output, with the
  license on top, is `floe_levels.fs`.
- `gfx_floe_sprites.fs`: 16x16 pictures for `gfx_spr.fs`, with
  dithering. The shades, the trail, the title and its aurora are
  dithered by the program (`fg-dither`, `fg-row`: a 4x4 Bayer table).
- A picture is drawn only when something moved (`fg-dirty`), and every
  24 steps for the fish: dithering costs thousands of small boxes
  (about 4 ms a picture on a PC).
- Tests: `floe_tests.fs` (rules, every level solved again and its
  solution played, taking back beyond the 256 moves remembered, the
  solution shown). Pictures read with `SDL_RenderReadPixels`. The page
  `gfx_floe.html` was played in headless Firefox: level 1 with the
  arrows, SWAP and HELP in a window of 390x780. The stick was not
  tried there, nor the page on a phone.

## Sprites and the sprite editor - done 2026-11-02

`examples/graphics/gfx_spr.fs` (POSIX and web): a sprite is a grid of
characters (up to 63 x 63), one per pixel; `.` is transparent, any other
character is a color of a shared palette (`$rrggbb char spr-pal`, read
at each draw, so a color can change). A file of sprites is plain Forth:

    $b89a58 98 spr-pal              \ the color of 'b'
    16 16 sprite: coin
      s" ....bbbb........" spr-row   ...
    ;sprite
    coin 10 20 spr-draw             \ also spr-drawn ( spr x y scale -- )

`;sprite` cuts the grid into a short list of rectangles (greedy, one
color each, `spr-build`), so a sprite costs a few `box`, not one per
pixel; `spr-source` writes the text again. The sprites are listed in
`spr-all` / `spr-count`. Tested in the "Digger" part of
`examples/games/games_tests.fs` (cutting, source round trip).

`examples/graphics/gfx_sprited.fs` (POSIX, SDL2) is the editor:
`lugforth examples/graphics/gfx_sprited.fs` opens
`examples/games/gfx_digger_sprites.fs` (another file: see the header of
the editor). Mouse: left paints, right erases, middle picks the color, a
click on a color or on a name chooses it. Keys: `s` saves (the comment
lines at the top are kept), `u` undo (one step), `c` clear, `h` `v`
flip, `r` `e` turn a quarter (clockwise, the other way; a sprite that is
not square is turned in the middle of its own size and what does not fit
is cut), arrows shift (wrapping), `y` copies the sprite and `p` pastes
it over another existing one chosen next (from the top left corner, what
is missing is transparent), `d` duplicate the sprite, `n` a new color,
`1 2` `3 4` `5 6` red, green, blue down and up, Tab next sprite, Esc
quit without saving. `o` (or the OPEN button at the top right) opens
another file: a list of the folders and of the files that hold only
sprites (each line of a candidate is read first, because including any
other file would run it), arrows and Enter or a click, Esc cancels, `..`
goes up; with changes not saved, `o` asks twice. If the file cannot be
loaded the old one comes back. The window shows the sprite on the earth
color, at real size and enlarged, with the number of boxes. Tried in a
real X window (Xvfb): the sprites load, a pixel is painted, the file is
written and loads again the same. To import a picture, none yet: a PNG
could be read with `load-image` plus a way to read pixels (not looked
at). Not done: new sprite of a given size from the editor (duplicate
one, or begin the file by hand), a web version of the editor (it needs
file writing).

Traps found on the way (also in PITFALLS): on the web `color` and `box`
are the real ones only after `sdl2`; a library loaded first (`run=`
lists the files in order) got the console graphics versions, which
`evaluate` at each call and died after about fifty calls with
`objects[op] is not a function`. Put `sdl2` at the top of a library. In
a library shared by games, do not use short names that a game can define
(`cell`, `bx`): the tests of the games loaded one that changed `cell` in
the middle of `spr-build`.

## Corridor, a wireframe rail shooter (examples/games/gfx_corridor.fs) - done 2026-11-02

A shooter in the spirit of Star Fox on a vector screen, from a mockup of
the user (cyan lines, red sun, towers on both sides, floor grid, a small
white ship). POSIX and web (`gfx_corridor.html`, or
`terminal.html?run=gfx_corridor.fs`); it also runs on the DOS port
(reported by the maintainer, 2026-11-04). All lines, no hidden-line
removal.

On a phone `gfx_corridor.html` adds the touch layer (below): a drag
anywhere on the game flies the ship as a paddle moves in Breakout
(`cr-touch`: the ship follows the move of the pointer, relative, so the
finger does not hide it), an analog stick at the bottom left does the
same at a speed that follows the push (the page moves the pointer of
the game with the button held, so the Forth file knows nothing of it),
and FIRE, PAUSE and OK buttons. A tap after the end plays again.

- The 3D is one perspective division: a point (x y z) with z the
  distance from the camera goes to column `cx + (x - camx) * f / z` and
  row `hy - (y - camy) * f / z` (f = 120). `cr-wline` first clips the
  segment against the near plane (z = 20, an integer interpolation, so
  it works with 32 bit cells), then draws it with `line`. The camera
  follows 3/4 of the ship's x and half of its y, so the ship sits low
  and the world slides.
- The world comes toward the camera: every thing has a `z` that goes
  down by the speed each step (the same fixed 16 ms loop as the digger).
  Things: towers (two rows, spawned at the far end as the last one
  scrolls), pillars (tall or low) and floating bars to dodge, fighters
  (an octahedron that spins and sways, 12 edges) that shoot a bolt aimed
  at the ship, our lasers (two, from the wings), explosions (eight rays
  that grow). Slots are arrays of flags (`bd.on`, `ob.on`, `en.on`...)
  and `cr-free` finds one.
- Hits: a laser kills a fighter (100) or breaks a pillar or bar (50);
  touching an obstacle, a fighter or a bolt costs one shield out of six
  and gives 50 steps of invulnerability (the ship blinks); no shield,
  game over. Speed and the rate of things grow with the level (one level
  every 12000 units of travel).
- The red bar at the bottom is the shield gauge. The ship leans (its
  wings are skewed by `cr-bank`, one notch a step) when it turns.
- Keys: arrows or wasd, space or `f` fires (held: a burst), `p` pause,
  Esc quit, `r`, space or enter after the end.
- Words are prefixed `cr-` (a shared name like `cell` or `just` clashed
  once with another game in the tests). The sun is a disc of 1 pixel
  rows with two black stripes.
- Tests: the "Corridor" part of `examples/games/games_tests.fs`
  (projection, clipping calls, towers, laser and fighter, pillar and bar
  hits, invulnerability, game over, a flight of 3000 steps that leaves
  the stack clean, aimed bolts). Looked at in a real X window (Xvfb)
  with keys held.

## Lode Runner (examples/games/gfx_loderunner.fs) - done 2026-11-04

A Lode Runner-like (the 1983 platform game), written from the rules as
they are widely described; the five levels are our own, none comes from
the original. POSIX and web
(`terminal.html?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`).
The pictures are 17 sprites of 10x10 pixels
(`gfx_loderunner_sprites.fs`, editable with `gfx_sprited.fs`) drawn with
`gfx_spr.fs`; the suit color is the palette letter `B`, which the game
sets before each body (white runner, red guards).

- The field is 28x16 tiles of 10 pixels on a 320x200 screen (zoom 3),
  kept as a byte per tile in `lr-map`: space, `#` brick (can be dug),
  `@` solid, `H` ladder, `-` rope, `$` gold, `S` a ladder that only
  shows when all the gold is taken, `&` the runner and `0` a guard
  (those two are removed from the map when a level is loaded). Row 0
  is the way out: climb the ladder to it. A level is 16 strings of 28
  characters (`lr-row`).
- Bodies (`le.*` arrays, 0 is the runner, 1 to 6 the guards) have a
  pixel position, not a tile. One step is 16 ms: the runner goes one
  pixel, a guard three steps out of four, a fall is two pixels. `lr-go`
  is the only rule of movement, for everybody: the cell under the center
  of the body decides (`lr-support?`: a ladder or rope here, a wall or
  ladder below, or a guard stuck in a hole below); at the start of a
  climb the body is first moved to the middle of the tile; sideways
  moves only happen at a whole tile row. `lr-moves` gives the same rules
  as a mask (1 left, 2 right, 4 up, 8 down) for a whole cell, for the
  guards and the tests.
- A guard decides only when it is exactly on a tile: `lr-bfs` is a
  breadth first search over `lr-moves` from its cell to the cell of the
  runner and gives the first step. Nobody is told how to climb: the
  search finds the ladders and the ropes. A guard picks up gold it walks
  on and puts it down later (`le.c` is the time left), or at once when
  it falls in a hole. The guards start 100 steps after the level.
- Skill (menu, `lr-diff`): the search sees a hole as a dead end, so a
  guard with another way to the runner takes it and turns back as the
  hole is dug. EASY (as in the original game) hides every hole from the
  search (`lr-hide-holes` turns the hole cells into brick for the length
  of one `lr-bfs`, `lr-show-holes` opens them again): the guard walks on
  and falls in. MEDIUM hides a hole nearer than `lr-near` (4 tiles,
  Manhattan, from the guard) and shows a farther one: dig when the guard
  is close. HARD hides nothing (the behavior before the skills).
  MEDIUM is the default.
- Digging (`z` left, `x` right, by default; `,` and `.` always): the brick under the
  neighbor cell goes, the runner is busy for 12 steps, the hole lasts
  300 steps and its bricks blink for the last 40. A guard that falls in
  is stuck 140 steps (75 points), then climbs out and steps aside toward
  the runner; if the hole closes first, it is crushed and comes back at
  the top. The runner in a hole when it closes dies. A thin floor (one
  brick with air under it) lets everybody fall through, so a hole traps
  only where the floor is two bricks thick or lies on the bottom row.
- Score: 250 a gold, 75 a trapped guard, 1500 a level. Five lives;
  touching a free guard costs one (`k` gives one up when stuck). The
  levels repeat after the fifth.
- Keys: arrows or wasd, `z` `x` dig, `p` pause, `m` the menu, `k` give up
  a life, Esc quit, `r`, space or enter after the end. Words are prefixed
  `lr-`. The menu (states 3 to 5 of `lr-state`, shown first) sets the
  skill and the six keys of `lr-kmap` (left, right, up, down, dig left,
  dig right; wasd and z x by default, `lr-kdef`; a line of KEYS, enter,
  then the next key pressed, Esc cancels; p k m r and the capitals are
  not offered). `lr-kfix` (arrows, `,` `.`) always works too, which the
  touch buttons rely on. The choices live in the session only.
- Touch: `ports/web/gfx_loderunner.html` (the touch layer, below): a
  stick with four arrows (a small dead zone, a bias toward up and down
  so that a ladder is climbed even if the finger drifts sideways), DIG
  left and right, PAUSE, MENU, OK. A tap on a line of the menu (SKILL,
  KEYS, PLAY, or the keys screen) chooses it, a tap after the end plays
  again (`lr-tap-row`). DIG digs at once, whatever the stick does:
  `lr-dig` puts the runner on its tile if it is between two (a climb in
  progress does not dig).
- Tests: the "Lode Runner" part of `examples/games/games_tests.fs`: a
  flood fill with `lr-moves` checks that every level can be finished
  without digging (all the gold and the way out reachable), walking,
  walls, gravity, ladders, gold, the hole (dug, refilled), a guard that
  falls in, is stuck and is crushed, touching a guard, a run of 3000
  steps that leaves the stack clean, the three skills against a hole
  (which way a guard goes), the keys table. Looked at in a real X window
  (Xvfb) and in headless Chromium (the web page runs and plays).

## The touch layer of the game pages (ports/web/gfx_touch.js)

`gfx_loderunner.html`, `gfx_corridor.html`, `gfx_pacman.html`,
`gfx_digger.html`, `gfx_invaders.html`, `gfx_snake.html`,
`gfx_tetris.html`, `gfx_dungeon.html`, `gfx_minesweeper.html`,
`gfx_raycaster.html` (and the pinball page, with its own code) draw controls over the game on a touch
screen or with `?touch`. `gfx_touch.js` holds what they share:
`LugTouch.bind` (a button that holds a key in `context.sdl.down`, the
same codes as the keyboard, so several fingers work at once),
`LugTouch.stick` (a floating stick in a zone at the bottom left: the
finger lands where the stick is centered, a ring and a knob show it, a
faint ring shows the zone; mode `dir` gives the four arrows, mode
`analog` moves the pointer of the game with the mouse button held) and
`LugTouch.run` (the controls only while the game screen is open, and
"Play again" when it closes). The games are the very same files as on
Linux; the controls send the keys that always work (arrows, `,` `.`).
Tried in headless Chromium with an emulated phone and touch events over
the DevTools protocol (the arrows and the analog drift read back from
`context.sdl`), not on a real phone.

Per game: Space Invaders has a left/right stick (`axes: 'h'`, since up
fires), Tetris left, right and down (`'hd'`) and TURN, DROP buttons, the
Dungeon the four arrows (step, turn) and buttons for the side steps,
strike, potion, map, view (the default QWERTY keys, so they do not
follow the AZERTY preset), the Raycaster both axes at once (`diag`: walk
and turn together) and SLIDE buttons, with its mouse look switched off
at the start (`LugTouch.tap`: a finger that left the glass would keep the
last place of the pointer and the view would turn on). Minesweeper has
no stick: FLAG is a toggle; while on, a listener in the capture phase
turns a tap into a right click (`context.sdl.down[253]`) before the game
sees it; 1 2 3 start a new game.

## Dungeon (examples/games/gfx_dungeon.fs) - done 2026-11-05

A first-person dungeon crawler in the style of Dungeon Master, Captive
and Bard's Tale: you stand on a square of a grid, a step is a whole
square, a turn a quarter turn, and the view is drawn in perspective
square by square (the farthest first). POSIX and web
(`terminal.html?run=dungeon_levels.fs,gfx_dungeon.fs`). Words are
prefixed `dg-`.

- Levels are data: `dungeon_levels.fs` holds 20 rows of 20 characters
  per level (`dg-row`), room for 8 levels (`dg-cap`), three to start
  with (`dg-nlev`). `python3 dungeon_gen.py N > dungeon_levels.fs`
  makes N levels (a maze plus rooms, a locked door on the way to the
  stairs with its key on the near side, doors, torches, monsters and
  things; fixed seeds, a checker refuses a level where something cannot
  be reached). A level editor (planned, in Lugforth) is meant to write
  the same file. Legend: `#` wall, `T` wall with a torch, `.` floor,
  `D` door, `L` locked door, `<` `>` stairs (you walk into them),
  `@` the start (level 1), `1`-`5` rat, skeleton, orc, troll, lich,
  and on the floor `k` key, `h` potion, `f` food, `w` weapon, `a` armor,
  `g` gold, `*` the Amulet (last level: taking it wins).
- The view (`dg-draw-3d`): 16 units per square, a point at lateral x
  and distance z is at `cx + 64 x / z`, half the height of a wall is
  `768 / z` pixels. For each distance from 4 down to 0 (and -1 while the
  step forward slides), the squares from the outside to the middle:
  a solid square gives its near face (`dg-face`: bricks, door, stairs,
  torch) and the side face toward the middle (`dg-side`, column by
  column: its height is linear in x), an open one its things and monster
  (`dg-ent`, a sprite scaled by distance). A step forward slides in
  150 ms (`dg-eo`). The sprites are letters in the source
  (`dg-srow`, 16x16 monsters, 8x8 things), so there is no file.
- Real time, 50 ms steps (`dg-step`): the monsters hunt you with a
  breadth first search from the player (`dg-bfs`, within 9 steps), and
  only hit from the next square; you have to face them to strike
  (space). Hunger (food 1000, one rations eaten by itself when low),
  slow healing, potions (+20), experience levels, weapons (dagger,
  sword, axe) and armor (four grades). The monsters of a level wait
  while you are elsewhere.
- Keys (the defaults, QWERTY): wasd or up/down move, a d step aside,
  q e or left/right turn, space strikes, `h` drinks, `m` the map, `p`
  pauses, `v` or Tab switches the view, Esc quits, `r`, space or enter
  after the end. `k` opens the key screen (`dg-cfg-draw`): 11 actions
  (`dg-kb`), up/down choose, Enter then a key changes it, `1` QWERTY
  and `2` AZERTY are presets (`dg-p-qwerty`, `dg-p-azerty`), `k` or Esc
  saves the 11 codes in `dungeon_keys.txt` where the game was started
  (read again at the next start; only where `dump-file` exists, so not
  kept on the web). The arrows always work. `dg-act?` (held) and
  `dg-act-just?` (pressed now) are the only readers of the keys.
- Two views of the same game (`dg-toggle-view`, `dg-rogue?`): the first
  person view above, and a roguelike view (`dg-draw-rogue`: the map from
  above, 8 pixels a square, the same sprites, monsters shown within 7
  steps). There the arrows and the move keys go north, east, south and
  west, and walking into a monster strikes it (`dg-rmove`); the squares
  seen are those along the four directions (`dg-ray`).
- Traps: `dg-keys` once named the key handler as well as the number of
  keys (a colon definition silently replaced the value); a `case`
  default must leave the selector; `[char]` does not work in the test
  file outside a definition; a `box` with five arguments instead of
  four leaked a cell per call and the roguelike view crashed after a few
  moves: after writing a drawing word, print `depth` after it in a
  scratch file under a window (the logic tests do not draw).
- Tests: the "Dungeon" part of `games_tests.fs`: each level has one
  way up, one down (the last the Amulet), a key for each locked door,
  everything reachable with the doors open; moves, bumps, doors, keys,
  things, stairs both ways, fights, hunger, death, the Amulet, a run of
  3000 steps. Looked at in a real X window (Xvfb) with keys from
  `xdotool`; not tried on a phone (keys only for now).

### Level editor (examples/games/gfx_dungeon_edit.fs)

`lugforth examples/games/gfx_dungeon_edit.fs`, POSIX only (it reads and
writes a file; not on the web). It includes the game (with
`dungeon-no-run`), so the pictures and the rules are the game's own.
It finds `dungeon_levels.fs` in the current folder, in
`examples/games` or in `games`, and writes the whole file back (the
format of `dungeon_gen.py`), with a one-time `.bak` copy of the old
one. Up to 32 levels (`de-cap`); the file's `dg-cap` becomes
`max(8, levels)`.

- Screen: the 20x20 grid at 8 pixels a square, the palette of 20 tiles,
  eight buttons (PREV NEXT NEW DEL UNDO SAVE CHECK TEST), a status
  line. Mouse: left paints (drag), right picks, click on a tile or a
  button. Keys: arrows and space, `e` pick, Tab and Backspace the tile,
  `l` and `b` levels, `n` new, `x` delete (twice within 3 s), `u` undo
  (one stroke), `c` check, `t` test, `s` save, Esc quits (twice when
  there are unsaved changes).
- The `@` start exists on level 1 only (painting it moves it); the
  other levels start next to their `<` stairs. A new level is a small
  room with its stairs.
- Check (`de-check`) reuses the game's own words (`dg-bfs`,
  `dg-arrive`): the start, every thing, monster and staircase can be
  reached with the doors open, at least a key per locked door, stairs
  up and down, the Amulet on the last level.
- Test (`t`) copies the level into slot 0 of `dg-levels` and plays it
  with `dg-play` and `dg-embed` set (Esc leaves the loop instead of
  closing the screen), then the editor comes back.
- Traps met: `{ }` locals after `color` in a drawing word, two `to`
  swapped in the palette loop, `dg-text` where `dg-num` was meant (a
  throw inside the draw word), "armed" times compared with `ticks`
  when they start at 0.
- Tests: the "Dungeon editor" part of `games_tests.fs` (check of the
  three levels, paint, unique start, undo, new, delete, build and
  save to a temporary file). Looked at under Xvfb (click, keys,
  check, save, test and back); not tried with a touch screen.

## Ur from the keyboard (2026.12.31.11)

`kbd`, `kbd-col`, `kbd-row` (`ur_play.fs`), `cursor-move` and
`art-cursor` (`ur_art.fs`) serve the three front ends. In 3D the arrows
turned the board: it is `a` `d` `w` `s` (`q` `z`) now. The question
before a new game takes left, right and space.

The same for chess and draughts (2026.12.31.12): `kbd`, `kbd-x`, `kbd-y`
(screen squares), `cursor-move`, `kbd-play` in `chess_play.fs` and
`draughts_play.fs`; chess in 3D turns with `a` `d` `w` `s` (`z`).

Ur's drawings (2026.12.31.13) turn with the board when it is upright; the
eyes, the column between them and the grid follow the museum photo more
closely. Then (2026.12.31.14): each eye is an oval in an oval, two crosses
side by side with a line between them, and smaller petals round a small
heart in the rosettes.
(2026.12.31.15): white between the petals; a column of four crosses
between the eyes, two in each half; the zigzags of the four small squares
are all at 45 degrees, so that the sides' teeth lie on the same lines.
(2026.12.31.16): petals nearer the heart, a thin line to it between two
petals; eyes narrower, a line between the two crosses of a half, and one
upright line only: on the left of the column, on the right for column 3.
(2026.12.31.17): the two toothed squares of the end squares are all at 45
degrees too: the lines run straight across the corners.
(2026.12.31.18): the eyes keep clear of the middle band; the crosses end
on the upright line and are open on the other side, where the line between
two crosses stops short of the eye.
(2026.12.31.19): each eye is a lens from line to line with an open curve on
each side; lines along the top and bottom; thinner crosses. The end squares
have three small teeth a side near the edge and a wider inner square.
(2026.12.31.20): the upright line of the eyes' squares is near the middle,
the eyes are wider and reach the edges, three ribbons run across (top,
middle, bottom).
(2026.12.31.21): a little white at the outer side of the eyes, their
curves drawn after the crosses so that they stay whole; thinner zigzags
on the end squares.
(2026.12.31.22): end squares redrawn after the photo: long teeth out to the
corners, no line across a corner; narrower eyes with thinner lines, ivory
under them so that nothing of the crosses shows inside.
(2026.12.31.23): the upright line of the eye squares moved against the eye
curve, the crosses lengthened to stay on it; a wider ribbon at the corners
of the end squares.
(2026.12.31.24), 3D: each shape of a drawing is lifted by 0.00002 instead
of 0.0002 (with many shapes the last ones floated and slid when the board
turned), the same for the eyes of the sides; the short sides between the
blocks were partly hidden inside them, so their brown bands did not show:
they now run from face to face. The line between two crosses reaches the eye.
(2026.12.31.25): the corner ribbons of the end squares are closed.

## Forth is Fun (turtle)

Forth is Fun (https://gitlab.com/garvalf/forth-is-fun, Eric Forgeot,
MIT/Apache): `examples/graphics/gfx_turtle.fs` is written after its
forthtoise.fs (same word names, English and French; strokes kept in a
list and redrawn each frame), tests in `turtle_tests.fs`
(`make -C examples test-ports`). Running it starts a shell (`logo`):
lines typed in a prompt drawn under the picture (an 8x8 font made of
`box`es, so no font file; `typed` and `unpress` from sdl2.fs read the
keys; `type` is redirected to the log with `['] type >body !`) run at
once and are kept as a program if they work; `go` / `play` draw it again
(compiled as a word `logo-prog`; `safe-eval` restores the source after a
throw, `evaluate` does not). The shell works on POSIX (Xvfb, xdotool
typing) and on the web (headless Chrome, key events over CDP), not
automated. Traps met: a `)` inside a `( ... )` comment ends it (the rest
ran as code: STACK UNDERFLOW at load); two `{ }` in one definition
break; the web build has no `fold-case`. Still to borrow: bresenham, the
CYOA (choose your own adventure, also in French), glitch patterns. Trap
met: `fdup f>s s>f f< if` left a wrong value here; round with
`fdup f0< if 0.5e f- else 0.5e f+ then f>s`. Added 2026-11-06, after
DurexForth: `back`, `moveto ( x y deg -- )`, `turtle@` / `turtle!`
(the three float cells copied as they are, so a branch comes back
exactly) and the drawing `tree`. Trap met in `tree`: after `turtle@`
the three cells are on top, so a `dup` of the length takes the heading
instead: keep the length in a local.

`paint` and `lineto` (2026-11-06): `lineto ( x y -- )` draws from
`line-x line-y`, set by `line`, `lineto` and `plot`, in each sdl2.fs
(posix, web, baremetal). `paint ( x y -- )` is common/flood.fs (loaded
by phase_desktop.fs and the efi, rpi and dos boots): the scanline
algorithm, a bitmap of the filled pixels (so filling with the color
already there ends), a stack of 16384 runs allocated for the call
(past it, a part is left unfilled), the picture read through the
deferred `flood-get` and filled through `flood-span`. POSIX reads the
screen once with `SDL_RenderReadPixels`, the boards read `fb-pixel`,
the web does it all in JavaScript (one `getImageData`). Tested:
`ports/posix/sdl2_tests.fs` (test-paint, test-lineto), the EFI QEMU test
(3 checks), the web console in headless Chromium by hand. Trap met while
testing: `hex` before the coordinates read them in hexadecimal.

## Drawing at the prompt (`graphic`) - done 2026-10-20

`graphic` (loads sdl2 too) makes `0 0 100 100 line`,
`red color ... box`, `n ink`, `cls` work at the console prompt, drawn
under the text, as BASIC on a MO5. Baremetal (ports/baremetal, rpi +
efi): `gfx_ensure` in screen.h makes a 640x480 layer in `fb_back`
(`fb_gfx`), every drawing C function calls it; `con_sync` (console.h)
shows it through cell pixels that are 0 (default background, scaled by
`con_zoom`); `fb_flip` then only syncs; `fb_open` / `fb_close` end it.
Forth: `gfx-on`, `graphic`, `gfx-mode`, `graphic-size` (GFX-SIZE,
`gfx_size` in screen.h; `con_compose` maps screen pixels to layer
pixels) and a `cls` that clears to black in sdl2.fs. Posix console
(sdl2_console.fs): a target texture `gfx-tex`, `con-draw` renders it
between the background and the cells (pen saved around the redraw),
`cls` and `flip` are redefined, `con-key` marks the window dirty so a
drawing made between two keys shows. Tested: efi QEMU test (9 checks),
the posix console by hand under Xvfb (xdotool;
`python3 tools/gui_graphic_test.py out/posix/lugforth` automates it),
not rpi (no aarch64 toolchain), not the Android app. Web console
(ports/web, 2026-10-22): `graphic` puts the drawing area above the text
of terminal.html (fixed canvas + spacer, S.layer in sdl2.fs), checked in
headless Chromium by CDP on desktop and an emulated phone.

## Console colors, drawing paper, TIC-80 words - 2026-12-04

Asked by Alan as the BASIC of the Thomson TO7 had it (`SCREEN 7,4`). `fg
bg console-colors` (sdl2_console.fs, in apps beside `graphic`; web:
platform.fs, `context.SetColors`) sets `fg-col`/`bg-col` (0 to 15
through `ink-table`, -1 keeps), redraws, and `save-ini` keeps them when
the menu is on. On the web the cells keep absolute colors: those equal
to the old default take the new one, `[0m` uses the new default,
localStorage `lugcon-colors` keeps them. `graphic-paper` (sdl2
vocabulary, after `graphic`): `gpaper`, used by `gfx-clear` (SDL) and
the layer `cls` (web); -1, the default, keeps the old behaviour
(transparent in SDL, the pen on the web). The web gfx had no `ink` (the
forth stub called itself for ever): `ink-table`, `ink`, `ink-color`
added. Tested: `sdl2_console_tests.fs` (13), Xvfb screenshot of the
console (white on blue, yellow paper, red line, `lugforth.ini` written),
headless Chrome (colors, reload keeps them, `graphic-paper`). Not tried
on the Android phone, and Android keeps no settings file.

`gfx-tic80` (lib/tic80.fs since 2026.12.05.18, read on first use by
the loader common/tic80.fs of the posix and web boots): every pixel goes into `tic-fb` (one byte a pixel, clipped by
`tic-span`), and `flip` of `tic80` sends the whole frame through
`draw-indexed` (new in sdl2, with `draw-pixels`: a texture made and
destroyed at each call on posix, a canvas and putImageData on the web).
The first version drew each run with `box`: a map of noisy tiles took 35
ms a frame. Now (Xvfb, 30x17 tiles): MAP 0.6 ms (1.7 with a colorkey),
the frame sent 1.5 ms; on the web MAP 3 ms but 25 ms with a colorkey (a
Forth loop per pixel: the limit left), the frame 0.5 ms. Circles and
ellipses fill rows of sides as TIC-80's drawEllipse; `TRI` the same with
Bresenham edges; `PRINT` trims the glyph columns as drawChar (space 4,
fixed 6). SPR and MAP follow drawSprite and drawTile (orientation bits:
1 flips x, 2 flips y, 4 swaps), with a fast path (scale 1, straight,
inside the clip: rows moved into `tic-fb`). The sections of the cart are
read by a `\` defined in `tic80`, immediate: `10 parse` gives the rest
of the line, whether the file comes line by line (posix) or whole (web).
`BTNP`/`KEYP` follow io.c. `tic80-run` finds TIC and BOOT with
`defined?` through `with-layers` (`defined?` is in lugforth: the bare
console prompt did not see it), and in the console window it sets
`scr-typed` back to 0. Tested: lib/tic80_tests.fs (14),
`demos/forthdemo.fth` of TIC-80 unchanged and
`examples/graphics/tic80_hello.fth` under Xvfb (also from `--gui`), in
headless Chrome, and the hello cart in `ports/tic80/test_host.js`. Traps
met: a `|` in a comment inside the string (`( a n -- xt|0 )`) ended it;
on the web a broken boot string shows only `objects[op] is not a
function`; `common/testing.fs` defines its own `>in`, which the `\` of
tic80 took when compiled after it (hence `parse`). `lugforth cart.fth`
runs a cart unchanged (`script-included` in ports/posix/autoboot.fs:
`script: forth` in the first 1024 bytes; no second `tic80-run` when the
file holds one).

The rest of the API (same day): the memory of TIC-80 is `tic-ram`
(96K) at its addresses. The screen stays one byte a pixel in `fb-0` /
`fb-1` and the tiles in `tic-tiles`: `PEEK`/`POKE` with 4 bits (and 2
and 1) see them as the nibbles of RAM, other addresses are plain bytes;
map, flags, palette, palette map, font, sound registers, waves, sfx,
patterns, tracks and PMEM live in `tic-ram` itself. Sound: a port of
TIC-80's sound.c (sfx ticks and loops, music rows and commands), the
four channels synthesized each frame (735 samples, mono) and sent by
`audio-queue`. `VBANK` swaps the fb pointers and the 64 bytes of
palette, map, border and offset; bank 1 is shown over bank 0 with
`draw-indexed-key`. `TTRI` follows ttri in draw.c (16.16, perspective
with a z buffer), `RRECT` its super-ellipse (floats), `FONT` drawChar
with the sprites. `tic80-run` takes a snapshot (RAM, tiles, screen) for
`RESET` and `SYNC`. Gamepads: `pad-button?` in sdl2 (posix
SDL_GameController, web Gamepad API), mapped to buttons 0-31; no real
pad tried. Tested: lib/tic80_tests.fs (24) on posix and in headless
Chrome, forthdemo, landscape and Bunnymark (forthmark.fth, 60 FPS on
both), the hello cart with a beep, and an older cart written for
TIC-80 by Garvalf (dungeon23.fth, 432 lines, not in the repo), run
unchanged by `lugforth dungeon23.fth`. Costs: sound 0.17 ms a frame on
posix, 2.4 ms on the web (3 channels); a half-screen TTRI 8.8 ms on
posix. Left out: stereo, the blit segment, the alternate font, the
border, FFT (0), PMEM kept in memory only, SYNC of bank 0 only (the
list, with what each would take: IDEAS.md). Traps:
`||` in the JS of web sdl2.fs ended its `r|` string (the page said
`| NOT FOUND`); `allocate`, `r/o` and the files do not exist on the web,
so `tic80-file` is behind `[defined] r/o` and the snapshot is static.

## `play` and waves by name - done 2026-10-20

`play ( a n -- )` (MML, MSX octave numbering, with p n & v w; parser
`p-step` and friends, output through the deferred `p-out`, default
`beep`) is written in the three sdl2.fs: ports/posix (tests in
sdl2_tests.fs), ports/baremetal, ports/web: keep the copies equal.
`wave`, `beep-volume`, `pitch-drop` are settings (`: setting` =
`create , does> !`: `1 wave` and `1 to wave` both store; read with
`wave@` etc.), like `color` takes its value;
`square triangle saw noise sine` set `wave`. Sine is wave 4 (table in
sdl2.fs posix, `snd_wave` in ports/rpi/sound.h, 'sine' oscillator on the
web). A rest is a beep of frequency 0 (silent). Not heard on the boards
or in the browser, only the parsing is tested (posix).

## File manager (`filer`) and desktop (`desk`) - first versions 2026-10-24

`examples/utils/filer.fs` (SDL2 + SDL2_ttf, DejaVuSans path in
`font-file`): list of the current folder (folders first, yellow), click
or arrows to select, double click or Enter to open (folder: chdir;
`.fs`: `included` after the window closes; other file: `ed`), Backspace
= parent, `D` then `Y` deletes a file, wheel scrolls. The list draws in
a rectangle (`fl-w` `fl-h`, origin 0 0) and takes events as calls
(`fl-click`, `fl-key`, `fl-wheel`, `fl-open` is a defer), so a desktop
can host it.

`examples/utils/desktop.fs` (`lugforth examples/utils/desktop.fs`, or
`desk`): 800x600, icons in two columns (`icon`: kind 0 file manager
window, 1 a command in a terminal window, 2 a Forth program), double
click starts one; windows with title bar, drag, raise, x; taskbar with
the windows and Quit. A text window is a small terminal emulator (`t-*`
words: grid of code points + attributes, UTF-8, CSI H J K A B C D G s u
m with 16/256 colors, `?25l/h`): `ed` and `writhdeck` run unchanged
inside it. How: `type`, `key`, `key?` and `form-hook` are redirected
while the editor runs (`run-in-terminal`), and `key`/`key?` run one
frame of the desktop (events, draw, flip) whenever the queue of keys is
empty. So one terminal at a time (a second launch says so in the
taskbar), the other windows stay alive. Keys: `on-key` for specials and
Ctrl+letter, SDL_TEXTINPUT for the rest (AZERTY, accents). The x of a
terminal sends Ctrl+Q (an unsaved text asks twice). A Forth program
(`.fs` from an icon or from the file manager) closes the desktop, runs
with `argc` set to 1 (so `script-bye` does not exit) and the desktop
comes back; the program is started with the desktop words out of the
search order (all of them are in the vocabulary `fm`, `desk` and `filer`
are in forth). Tested under Xvfb with xdotool (mousedown/mouseup with a
pause, keydown/keyup): icons, file manager window, drag, writhdeck in a
window (new file, typing with accents, Ctrl+S, x), ed, README.md opened
from the file manager, Snake, 2048 and the demo launched and left with
Esc, Quit. Idle CPU about 5 percent (a frame is drawn only when
something changed). The Forth icon (`repl`) runs the line editor of the
console (`edit-accept` with `le-force`, history, arrows, Tab) and
`evaluate` in a terminal window; the x types `bye`; `screen` or
`graphic` typed there would replace the desktop window (not handled).
Not tested: Windows, the web build, the Android app, a second terminal,
ed/writhdeck mouse use, wide characters (a character is one cell). Traps
met: a word named `scan`, `top`, `step`, `frame` or `key-down` replaces
the system or sdl2 word of the same name, even for the programs that are
loaded later (the games use `key-down`); `{ locals }` in a loop body;
`!` writes 8 bytes (use `l!` and `ul@` for 32-bit cells of an array);
`0 { x }` is the way to add locals after the arguments; `catch` does not
restore locals; a program that touches the real tty (editor-raw) is
stopped when started in a pipeline: use `timeout --foreground` and
`< /dev/null` in tests. Settings (2026-10-24): icons are dragged and
their places, the background color (8 swatches) and the size of the
desktop (4 sizes, the screen is opened again) are saved. Since
2026-11-28 they are the `desk-` lines of `lugforth.ini` in
`~/.config/lugforth` (`desk-bg=0B3D4D`, `desk-size=1024x768`, one
`desk-icon=kind|x|y|label|command` per icon); the console window keeps
those lines when it writes the file, and `desk` keeps the others. The
older `desktop.ini` is not read (nobody used it). Kinds: 0 file manager, 1 command in a terminal window (`ed`,
`writhdeck`, `repl`), 2 Forth program (path from the project folder,
absolute if it starts with `/`), 3 settings, 4 SDL Forth console (the
desktop closes, the console opens as with `--gui`, `desk` brings the
desktop back); the file may be edited by hand. The project folder is
found by looking for `examples/utils/desktop.fs` in `./`, `../`,
`../../`, `../../../`, so `desk` starts from examples/utils as from the
root. Tested under Xvfb (drag, swatch, size, restart from the root,
Snake). Next steps: rename, copy, new folder in the file manager (needs
a text field), mouse selection in terminal windows.

`examples/utils/desktop_bm.fs`: the same idea for the bare-metal PC and
Pi (no libSDL2 there; `desktop.fs` included there, with no `posix`,
loads `desktop_bm.fs` in its place, checked under QEMU on 2026-12-04):
icons, draggable windows (file manager, settings with the mouse speed
saved in lugforth.ini) with the short sdl2 words, runs `.fs`, Z-machine
stories, `writhdeck` and `ed` (they take the screen, a key brings the
desktop back). Tested under QEMU with the keyboard (2026-10-27); the
mouse is the one of the sdl2 words (software arrow), never felt under
OVMF.

`.lug` containers in the file managers (2026.12.31.6): `filer` and
`ui_filer.fs` show a `name.lug` as a folder and go into it; files are
copied, moved, renamed and deleted in and out, "Open with" takes the
`.lug` as a file; in `filer`, running it runs its `main.fs`
(`ui_filer.fs` alone runs no Forth). The words are in
`filer_ops.fs` (`fo-lug?`, `fo-in-lug?`, `fo-size`, `fo-cd`), tests in
`filer_ops_tests.fs`. Traps: `open-dir` answers for a `.lug` file, so a
copy unpacked it into a real folder; a container has no `rename-file`
for folders (copy then delete); a folder made there is an entry `name/`;
the write happens at `close-file`, whose ior has to count. Another
program (xdg-open, a typed command) cannot see inside: a message says
so. Also fixed: `filer` opened a file named `also` in writhdeck (the
command line was in `pad`, which reading writhdeck overwrites), and "Run
as Forth" looked for the file beside `filer.fs`; "a folder cannot go
inside itself" was tested the wrong way round (a move of a `.lug` into
itself would have lost it). Checked on Linux under
Xvfb; not on Haiku.

`.zip` as `.lug` (2026.12.31.8): `vfs-ext?` (common/vfs.fs) is the one
test, any case. Before user archives were opened, `common/lug.fs` got:
entries with a data descriptor (zips written as a stream) have their
sizes put back in both headers when the file is written again; an
encrypted entry is not read; a zip with an encrypted or zip64 entry is
never written (`zw-writable?`). The archive is rewritten in place; since
2026.12.31.10 its old bytes are kept in `name.saving` during the write
(made as `name.saving~`, then renamed), and nothing is written while a
`name.saving` is there. A folder of an archive is listed with a hash
table (8000 entries: 11 s before, 11 ms now); the `ui` file manager shows
sizes for its first 200 lines only. Still true: no `fsync`, an archive in
a folder that cannot be written to cannot be changed, its comment is
dropped, and a comment over about 570 bytes hides the end record, so the
file shows as a plain file.
A real folder named `x.zip` or `x.lug` is taken for a container: its
files cannot be opened by that path. `filer_ops.fs` also loads on a
lugforth without containers.

## Unicode in the console window (`lugforth --gui`)

A grid cell holds a Unicode code point (4 bytes: `grid` has a stride of
4, `gfill` blanks cells, read with `sl@`, written with `l!`). `con-putc`
decodes the UTF-8 that programs `type` (`u-byte`; a bad sequence shows
`?`). The TrueType font (`sdl2_console_ttf.fs`) makes the glyphs 33 to
126 at once and any other letter when it is first shown (`ttf-other`: a
table of 1024 textures keyed by code point mod 1021, a clash replaces);
the color of the text is given to a glyph when it is drawn (`ttf-tint`
only stores it). A letter the font lacks shows the font's empty box
(DejaVu Sans Mono has no CJK or emoji); wide letters still take one
cell. The built-in font is Spleen (Frederic Cambus, BSD, see NOTICE):
`ports/posix/spleen_font.fs` holds 211 glyphs (ASCII, Latin-1 and the 20
signs of `extra-cp`; U+2260 is its = and / over each other) in 8x16,
12x24 and 16x32, in base64, decoded the first time the window opens
(`sp-decode`) into one texture per size and window (`sp-tex@`). A size n
is a cell of about 4n x 8n pixels: `sp-fit` takes the size and whole
scale that fill most of it, a bigger size when it loses at most 4
pixels, so the text stays sharp (`bm-next` skips the sizes that would
give the same cell). Any other letter is drawn as its plain letter
(`bm-base`, `base-map`), else `?`. Spleen is at the top of the Font menu
(`builtin-first`); picking it writes `font=builtin` in `lugforth.ini`,
and the next start keeps it (`builtin?`, read by `ttf-install`). Going
from one font to the other keeps about the same line height. Tested in
`sdl2_console_tests.fs` (`test-spleen-*`) and under Xvfb (the menu, both
ways, Ctrl + and Ctrl -). A selection is copied as UTF-8 (`sel-cell`).
Typed letters arrive as UTF-8 bytes (SDL text input). Tested in
`sdl2_console_tests.fs` (headless) and by screenshot under Xvfb (Latin,
Greek, Cyrillic, symbols; with the former 8x16 bitmap font through
`gui-load sdl2 console`).

Line editor at the prompt (`common/lineedit.fs`): moves, backspace and
delete work on a letter, not a byte (`le-prev`, `le-next`), and the
cursor sequences count columns, that is letters (`le-cols`); this was
also wrong on a real terminal. Tested in `lineedit_tests.fs`.

A line longer than a row of the console window wraps, and the cursor
follows it from row to row (left from the start of a row, Home, a line
recalled with the up arrow, insertion before the end). The console
gives its width and the column after the prompt (`con-place`, put in
`le-place` by `le-on`); `le-move` then goes up or down the rows
(`ESC[nA`, `ESC[nB`, added to the console with `ESC[J` from the cursor
to the end), back to the start of the row and right. A line ending
exactly at the end of a row leaves the cursor past the last column, as
in xterm: `le-fix` writes a space and CR so that it stands on the next
row. Enter in the middle of such a line goes to its end first, so that
the output starts under it. The other consoles leave `le-place` at 0
and keep the old moves within a row: the real terminals of Linux and
Windows, the web terminal (a line there is one block that the browser
wraps), DOS, EFI and the Pi (which know `ESC[A` and `ESC[J` too, a
`le-place` would be enough there). Tested in `lineedit_tests.fs`
(`test-edit-rows`) and in the window under Xvfb.

The console cursor blinks from `blink-tick`, called by `con-key` and by
`con-key?`: a program that polls with `key?` (writhdeck) had a frozen
phase, often the invisible one, hence no cursor.

## The logo (docs/images/lugforth_logo.png) - 2026-12-03

The logo is a PNG of 96x96, black and white, transparent around the
circle (since 2026-12-04). `tools/make_logos.fs`, in Lugforth
(`SDL_VIDEODRIVER=dummy out/posix/lugforth tools/make_logos.fs` from
the top of the sources: it reads the logo with the image words, so it
needs SDL2_image), makes the rest from it, enlarged by whole numbers
only so that it stays sharp. It draws the logo on black, then on white:
a pixel that follows the background is transparent, and stays so in
everything it writes. A logo without transparency (the first one) has
the white around the circle found from the black pixels instead (the
outer edge of the circle: its line has gaps of one pixel, a fill from
the corners leaked inside); that guess differed from the drawn one by
a pixel. It writes the PNG files by hand, as
`examples/games/make_gfx_tiles.fs` does (stored zlib blocks, not
compressed, hence a palette of 3 colors in 2 bits a pixel):
`docs/images/lugforth_256.png` (AppImage, 2x in 256x256),
`docs/pages/logo.png` (site favicon, and the logo under the title of
the home page, of the words page and of the manual, shown at 96: the
docs point at `../images/lugforth_logo.png`, which `make_pages.py`
turns into `logo.png`), `docs/pages/logo_name.png` (the site header:
the name and the sign above it, cut from the logo on white, the line of
the circle left out),
`docs/images/eforth.ico` (Windows: PNG entries of 16, 32, 48, averages
of squares of pixels, and 96), the
Android `ic_launcher.png` in `drawable-xhdpi` (96) and
`drawable-xxxhdpi` (192, the old `drawable-xxhdpi` is gone; Android 7
only, as the launcher of a later Android shrinks such an icon inside
its own shape), the adaptive icon of Android 8 and later
(`drawable-anydpi-v26/ic_launcher.xml`: a white background,
`ic_launcher_foreground.png` with the logo 3 times, 288 of 432 pixels,
the middle 72 dp that the launcher cuts in its shape, so that the
circle almost touches its edge, and `ic_launcher_monochrome.png`, the
black pixels only, for the themed icons of Android 13; done as in
Zettelium; installed on the phone, not yet looked at), and the
bits of the console in `ports/posix/sdl2_console.fs` (between
`( logo: tools/make_logos` and `( end of the logo )`). Run it again
after changing the logo. The first version, in Python with Pillow, is
kept in `attic/tools/make_logos.py`: the Lugforth one gives the same
pixels, except the 16, 32 and 48 of the icon (Lanczos there).

It writes the Haiku icon too, `ports/haiku/lugforth.hvif` (vectors):
the black pixels become their outlines (`trace`: the edges between a
pixel and its neighbours, the black on their right, so that the holes
turn the other way and both fill rules agree; at a corner where two
pixels touch only by a point, the right turn keeps them apart), over
one white outline, the inside of the circle. 61 paths, the longest of
176 corners (HVIF counts paths and corners in a byte); a pixel is 2/3
of a unit of the 64 of an icon. Checked by decoding the file in Python
and drawing it, not yet seen in Haiku. The drawing of the old logo,
in Python with fontTools, is `attic/tools/haiku_icon.py`.

`info` and `help` in the console window (redefined in `sdl2`, so only
while `sdl2` is in the search order, as after `lugforth --gui`) leave
blank lines and draw the logo there (`pic-place`), a whole number of
times its size, about 6 lines high (`pic-scale`). It is a texture
anchored to a line of the grid (`pic-row`, moved up by `con-scroll`,
hidden by `page`), drawn by `pic-draw` after the text, so it scrolls
with it. The texture comes from the PNG through the image words
(`sdl2-image`, `try-image`) when they exist (not on Windows) and the
file is found (`$LUGFORTH_LOGO`, which the AppImage sets,
`lugforth_logo.png` in the current folder,
`docs/images/lugforth_logo.png`), else from the bits (`logo-bitmap`):
two tables written by `make_logos.fs`, the black pixels (`logo-bits`)
and the transparent ones around the circle (`logo-outs`), so that the
circle is cut out on the console background there too (Android, which
has no SDL2_image, showed a white square around it before 2026.12.04.6).
Tested: `sdl2_console_tests.fs` (bits, texture, place, scroll), by
screenshot under Xvfb on Linux (PNG and bits) and with the MinGW exe
under wine (bits, TrueType font). Not tested: Android, Haiku, macOS.

The web terminal shows it too: `info` and `help` of
`ports/web/platform.fs` call `web-logo`, which marks a line of the
terminal; `context.Update` puts an `<img>` of 96 pixels in that line
(the PNG of 96 in base 64, written between `// logo: tools/make_logos`
and `// end of the logo` by `make_logos.fs`). Tested in headless
Chrome (`terminal.html?run=` a file with `info`).

## Inform 6 stories

Stories live in `examples/games/zmachine/` (`.inf` source, `.z3`/`.z5`
compiled, both committed). The compilers and libraries are NOT in the
repository.

### What is installed here (checked 2026-10-26)

- `/usr/bin/inform` = Inform 6.31 (2006), library 6/11 in
  `/usr/share/inform/6.31/module`. Latin-1 sources only, no `-Cu`. OK
  for a quick English test
  (`inform -v5 +/usr/share/inform/6.31/module x.inf x.z5`), but 6/11 has
  no automatic "(first opening the chest)": `cave.inf` was built with
  6.12 and `zmachine_tests.fs` expects its messages.
- Nothing else. Get what you need in a scratch directory (never in the
  repo):
  - compiler:
    `git clone --depth 1 https://github.com/DavidKinder/Inform6.git && make`
    (6.45, has `-Cu`)
  - English 6.12.x library + French files:
    `git clone https://gitlab.com/auraes/inform6lib_fr` and unzip its
    `libI6_Windows.zip` (gives `inform6lib/` = English 6.12.6,
    `inform6lib_fr/` = `french.h`, `frenchg.h`, `translation.h`, and the
    example `cqvdle.inf`, a good second test of the interpreter).

### Compile

    inform6 cave.inf cave.z5 -v5 +/path/inform6lib/ # English, version 5
    (the library does not fit in v3)
    inform6 cave_fr.inf cave_fr.z5 +/path/inform6lib/
    ++/path/inform6lib_fr/ # French (needs 6.35+ for the !% -Cu header)

The French source starts with `!% -Cu`, `!% -~S`,
`!% +Language_name=french` and is UTF-8. French library conventions:
verbs in the infinitive (`prendre`, `ouvrir`, `allumer`, `regarder`, not
`regarde`), accents must be typed, genders by `has male` / `has female`
(the library does elisions and agreements itself, no `articles` needed),
`Include "parser"; Include "verblib";` then `Include "frenchg";` last.
The French library is CC BY-SA 4.0: do not copy it into the repository
(if ever: NOTICE with its text).

### Test

    out/posix/lugforth examples/games/zmachine_tests.fs        # ends with PASS (49 checks)
    gforth examples/games/zmachine_tests.fs -e bye # same, under gforth
    printf 'regarder\ninventaire\n' | out/posix/lugforth
    examples/games/zmachine.fs story.z5 # by hand; stdin EOF prints
    garbage at the end, ignore

`zmachine_tests.fs`: `s" cmd" iline` queues a command, `play` runs,
`has?` searches the capture (`ocap`, 16 KB), the input buffer `icap` is
600 bytes. A check on text that the interpreter wraps at 78 columns can
miss (the line break replaces a space): test a short fragment. The turn
count excludes meta commands such as `score`.

### Traps

- Inform's `-Cu` stories bring their own alphabet table (header word
  $34) and Unicode table (header extension word 3, via $36);
  `zmachine.fs` reads both in `zsetup` (`zuni`, `zun`, `zalpha`,
  `afind`, `ez-char`). Wrong accents ("Apr7s") = that code broke.
- Print-only messages in a `LibraryMessages` `before` routine must end
  with `rtrue`, or the English message is printed after.
- Library constants such as `AND__TX` cannot be redefined without a
  language file: use a real language library instead of patching the
  English one (the first `cave_fr.inf` did, with `BeforeParsing` mapping
  French words to English ones: abandoned).
- Rebuild the EFI/Pi disks after adding a `.z5`: `ports/efi/Makefile`
  takes `examples/games/zmachine/*.z3|*.z5` by wildcard.

## Chess (examples/games/chess) - done 2026-11-29

One engine in standard Forth (`chess.fs`) and three front ends: the
terminal (`chess_console.fs`, standard words too), SDL2
(`gfx_chess.fs`) and the `ui` words (`ui_chess.fs`). `chess_art.fs`
(pieces 12x12, font 3x5) and `chess_play.fs` (the mouse game: piece
taken, take back, sides) are shared by the two windows. Details in
`examples/games/chess/README.md`.

- Tested: `chess_tests.fs` (101 checks, in `make -C examples
  test-ports`): perft of the start position (to 3), Kiwipete (to 2) and
  three other positions, castling, en passant, promotion, the four
  endings, mates in 1 found, the console commands, the mouse game.
  Perft to 4 of the start and to 3 of Kiwipete were checked by hand
  (197281, 97862). The engine, the console, the pictures and the mouse
  game are read line by line with `layers-base`: a word outside the
  standard makes the test fail (checked with a `-rot` added on purpose).
- `gfx_chess.fs` in `make -C examples smoke`, and played under Xvfb
  with xdotool (moves, undo, level, change sides; screenshots).
- `ui_chess.fs` played under Xvfb with IUP (GTK3): moves, the computer's
  answer, the button "Change sides". The keys were not seen under Xvfb
  without a window manager (xdotool cannot give the focus); not tried
  on Windows, Haiku or the web.
- Speed on a PC: level 4 about a second, level 5 a few seconds, level 6
  ten seconds or more in the middle of a game.
- Web (2026-11-29): `chess.html` plays `gfx_chess.fs`; the console and
  the window run with `terminal.html?run=chess_console.fs` and
  `?run=ui_chess.fs` (they include the engine, served beside the page).
  The three played in headless Chromium, a move and the answer of the
  computer each (level 3 answers in about half a second there).
- Arrow-key console (2026-11-30): `chess_cursor.fs`, a fourth front
  end on the same engine. Arrows (or hjkl) move a cursor, Enter on a
  piece of the side to move marks it `[P]` and shows its squares (`*`
  empty, `( )` capture), Enter on one plays it (a question for the
  promotion), Esc lets go; u, n, w, b, t, + -, q as commands. ANSI
  escapes and `key?` to read `ESC [ A`; loads `chess_console.fs` for the
  engine side. Played in a pty (select, play, answer of the computer);
  `chess_tests.fs` loads it with the standard words and checks the
  squares. Not tried on the EFI/Pi console or the web terminal.
- Two skins in `ui_chess.fs` (2026-11-29), chosen in the menu Pieces
  or with `s`: "Vector", the default, the pieces of `chess_art_vec.fs`
  (shapes on 360 units, filled row by row at any size, in standard
  Forth; the window passes `vspan`, `vstroke`, `vink`), and "Pixels",
  the 12x12 of `chess_art.fs` four times as large. The squares grew to
  56 pixels. Tried under Xvfb with IUP (both skins, the menu, a move)
  and in headless Chromium; the tests check that every span of the six
  pieces stays in their square. No anti-aliasing: the canvas of `ui`
  has none, and the edges are clean at that size.
- Left: the repetition of a position (it needs a hash of the
  positions), an opening book.
- Traps met: a word defined at the top of a file with `s"` and
  `here ... allot` copies over its own string (the string sits at
  `here`): allot the table first. A comment `( ... )` holding a
  parenthesis ends early. The engine's names must not hide a word that
  other code finds by name: `search` (STRING) and `mv` (shell) were
  renamed.

## Draughts (examples/games/draughts) - done 2026-11-29

Draughts on 10x10 with the French (international) rules, made as chess
was: one engine in standard Forth (`draughts.fs`), the terminal
(`draughts_console.fs`, standard words too), SDL2 (`gfx_draughts.fs`),
the `ui` words (`ui_draughts.fs`), the mouse game shared by the two
windows (`draughts_play.fs`), and the three on the web (`draughts.html`,
`terminal.html?run=draughts_console.fs`, `?run=ui_draughts.fs`).
Details in `examples/games/draughts/README.md`.

- Rules: compulsory and longest capture, flying kings, pieces taken at
  the end of the sequence and not jumped twice, promotion only at the
  end of a move, loss without a move; draws by 25 king moves and king
  against king. Not done: repetition, the endings of 16 moves.
- Tested: `draughts_tests.fs` (103 checks, in `make -C examples
  test-ports`): perft of the start to 4 (to 7 by hand: 1049442), the
  capture rules one by one, the end of a game, the computer, the
  console, the mouse game; the engine, console and mouse game are read
  with `layers-base` (checked with a `-rot` added on purpose).
- `gfx_draughts.fs` in `make -C examples smoke`, played under Xvfb (a
  move, a capture and the recapture); `ui_draughts.fs` played under
  Xvfb with IUP; the three in headless Chromium (level 6 answers in
  about two seconds there, one on a PC; level 8 takes several seconds).
- Traps met: a `case` whose default leaves a value (`0 swap` before
  `endcase` where nothing should stay) shows only as a stack that grows
  in the tests; `p-num` and `p-next` are words of gfx too, renamed.
- Arrow-key console (2026-11-30): `draughts_cursor.fs`, as
  `chess_cursor.fs`. Enter on a piece marks it `[w]` and shows its
  squares (`*`); with the cursor on one, the pieces that move takes are
  shown `(b)`. Tab chooses between two captures that end on the same
  square (the engine keeps both). The squares are those of the board,
  the number of the one under the cursor is written below. Played in a
  pty; `draughts_tests.fs` loads it with the standard words and checks
  the squares, the compulsory capture and the pieces taken. Not tried on
  the EFI/Pi console or the web terminal.

## Reversi (examples/games/reversi) - done 2026-12-19

Reversi (Othello) on 8x8, made as draughts was: one engine in standard
Forth (`reversi.fs`), the terminal (`reversi_console.fs`, standard words
too), SDL2 (`gfx_reversi.fs`), the `ui` words (`ui_reversi.fs`) and the
mouse game they share (`reversi_play.fs`). Details in
`examples/games/reversi/README.md`.

- Tested: `reversi_tests.fs` (142 checks, in `make -C examples
  test-ports`): perft of the start to 6, the flips, a pass and the end of
  a game, the computer (it takes a corner), a game of two computers, the
  console and the mouse game; the engine, console and mouse game are
  read with `layers-base`.
- `gfx_reversi.fs` in `make -C examples smoke`, played under Xvfb (a
  move and the answer); `ui_reversi.fs` played under Xvfb with IUP.
- `ui_reversi.fs` remade on 2026-12-21 with the new widgets (frames, a
  progress bar for the score, radio buttons, a spin box, a switch, tabs
  and a table of the moves; the table has 36 rows made at the start,
  as rows cannot be taken away, and a move writes its cell) and a flip of
  the turned discs (an ellipse of 10, 4, 4, 10 sixteenths of the width,
  25 ms each, `flip-step`; the computer waits for it). The widgets are
  set from the game with `syncing` true so that their own actions do not
  run; a radio button tells the one that was left too, so a handler acts
  only when its option is on. Tested with IUP under Xvfb (a move, the
  flip frames, the radio buttons, the spin box, the switch) and in
  headless Chrome (a move, the side). Not run on Haiku, macOS or FreeBSD.
- Menus of `ui_reversi.fs` (same day): Game (play as, level in submenus)
  and View (right panel, flip, dots, 4 boards, 3 sets of discs, dark
  mode), all kept as preferences. Submenus (`ui-menu[` inside `ui-menu[`)
  and check items work with IUP (GTK) and in the browser (a ticked item
  reads "✓Name" there: a test finds it by the text after the mark).
  With IUP, `ui-visible!` hides a widget and the window shrinks to the
  natural size of the rest; the canvas of `ui-onresize` had a natural
  size of 160 only (its MINSIZE), so hiding then showing the right panel
  left a tiny board. `lug_visible` now sets the canvas to its size at
  that moment first (version 2026.12.21.16): the board keeps its size
  and the window shrinks around it (805 to 332 pixels wide and back to
  665 under Xvfb). In the browser the window keeps its size and the
  board grows. Afterwards the canvas goes back to a
  natural size of 160, or the window could no longer be made smaller (the
  panel was cut at the right). On Haiku `ui-last` after `]ui-col` or
  `]ui-row` was the last widget inside it, not the box, so the Reversi
  switch hid only the tabs: `lug_end` of `lughaiku.cpp` now sets it to the
  box, as IUP does (not compiled or run since: the VM was closed).
- Web: `reversi.html` plays `gfx_reversi.fs`; the console and the
  window run with `terminal.html?run=reversi_console.fs` and
  `?run=ui_reversi.fs` (screenshots in headless Chrome: the three show
  the board; no move played there).
- Arrow-key console: `reversi_cursor.fs` (ANSI escapes and `key?`, as
  `draughts_cursor.fs`), played in a pty (a move and the answer);
  `reversi_tests.fs` loads it with the standard words and checks the
  squares, a move, the edges and a pass. Not tried on the EFI/Pi console
  or the web terminal.
- Not done: an opening book. Level 8 takes about 3 seconds from the
  start position.

## Hexxataxx (examples/games/hexxataxx) - done 2026-12-24

Ataxx (7x7 squares) and Hexxagon (a hexagon of 61 cells) on one engine,
made as Reversi was: `hexxataxx.fs` (standard Forth), the mouse game
`hexxataxx_play.fs`, SDL2 (`gfx_hexxataxx.fs`) and the `ui` words
(`ui_hexxataxx.fs`). The name is ours: "Ataxx" and "Hexxagon" may be
trademarks (the rules are not protected). Details in
`examples/games/hexxataxx/README.md`.

- The engine knows no shape: neighbors at distance 1 and 2 are tables
  built from the coordinates of the cells (`use-ataxx`, `use-hexxagon`).
  A move is `to + 64 * from`, `from` = 63 for a clone. The hexagon uses
  axial coordinates; the web build has 32-bit cells, so no bitboards.
- Tested: `hexxataxx_tests.fs` (217 checks, in `make -C examples
  test-ports`): perft 16, 256, 6460, 155888 on the squares and 24, 570,
  16548, 476262 on the hexagon, the clone and the jump, the pieces turned
  and taken back, passes, ends (full board, wiped out, a blocked cell),
  notation, the computer (a self-play of two levels ends with every cell
  counted) and the mouse game; the engine and the mouse game are read
  with `layers-base`. Perft 5 of the squares (4752684) and perft 1 to 4
  of the hexagon agree with a second program written in Python; the
  figure I remembered for perft 5 was 4752668, so it was not used as a
  reference.
- An endgame search to the end (exact when 5 cells are empty) made the
  search never end: a jump does not fill a cell, so the game can go on
  for a long time; the search stops at the depth only.
- `gfx_hexxataxx.fs` is in `make -C examples smoke`; played in Xvfb by
  a script that sent the clicks to the game words (not real mouse
  events): the lights (dots for clones, rings for jumps), a clone, the
  hexagon board. `ui_hexxataxx.fs` was played only in headless Chrome
  (`terminal.html?run=ui_hexxataxx.fs`: a clone and the answer, the
  other board); IUP could not be built there (no GTK headers).
- `case` in this Forth: the default branch must leave one value for
  `endcase` (`drop 0`), not `drop` alone; I took one away and the stack
  underflowed into a garbage word of the ui (JS: "objects[op] is not a
  function") while the SDL2 version seemed to work.
- Fixed 2026-12-25: in the `ui` window the game stopped when you had to
  pass ("Blue passed. Red to play.", nobody plays): `think-step` cleared
  `thinking` after the move of the computer, so `ui-changed` did not call
  it again. Reversi had the same fault. `examples/games/ui_pass_tests.fs`
  plays both cases (`make -C ports/termux test-games`, `make -C ports/iup
  test`).
- Not done: the layout of the hexagon is from memory (the original has
  several); no opening book; no flip of the pieces turned in the window.

## Royal Game of Ur (examples/games/ur) - done 2026-12-29

The rules of Irving Finkel (4 dice, 7 pieces, path of 14, rosettes at 4,
8 and 14, the middle one safe), cut as the other board games: `ur.fs`
(standard Forth), the mouse game `ur_play.fs`, SDL2 (`gfx_ur.fs`) and
the `ui` words (`ui_ur.fs`). Rules and layout: its `README.md`.

- The computer is an expectiminimax over the five rolls, depth counted
  in turns, level 1 to 4. In 200 games with both colors, level 2 won 130
  against level 1, and level 3 won 135. Level 4 takes about 0.1 s
  natively, 2 s on the web (level 5 took 30 s there: left out).
- One roll is one history entry, and the rolls are kept on a tape: undo
  plays the same rolls again.
- Tested: `ur_tests.fs` (in `make -C examples test-ports`) under
  lugforth, lugforth-mini and gforth; `gfx_ur.fs` and `ui_ur.fs` played
  in Xvfb.
- Trap met: a local named `to` hides the word `to`.
- Web: `ur.html` plays `gfx_ur.fs`, `terminal.html?run=ui_ur.fs` the
  `ui` one. The words of the panel can be clicked, for phones. A button
  in `ports/android/iup/start.fs` and in `ui_games.fs`.
- Drawings (2026-12-30): `ur_art.fs`, shared by both front ends, in
  units of 48 per cell, on two deferred words (convex polygon and disc in
  sixteenths of a pixel; SDL2 fills the polygons by lines). Redrawn after
  the board of the British Museum; two plainer boards where only the
  rosettes are drawn (`b`); the board upright for phones (`p`, and by
  itself in `ur.html` when the window is taller than wide: a `JSWORD:`
  in the page). The motifs follow close crops of the photograph. The
  dice stay by who threw them until the other side rolls. The rules are
  two pages (a presentation, then the rules); the `ui` one opens windows
  with native labels, its canvas holding no text (`ui-print` is a pixel
  font). They have drawings (`rules-page` in `ur_art.fs`, on a deferred
  `art-text`), after the way royalur.net explains them; the words and
  drawings are ours. In `ur.html` the canvas fills the polygons
  (`ur-poly`): in Forth a redraw took 0.7 s with the CPU slowed 4 times,
  0.11 s now. A turn with no move (either side) waits for a click
  (`pass-turn`), so that its roll is read. `gfx_ur.fs` lays out in points of two
  pixels and draws the motifs at the pixel; a screen opened again (`p`)
  waits for the button to be up first, else the next click is lost. Checked in Xvfb and headless Chrome.
- Not done: no other rule set (Masters, Bell); not tried on a phone (nor
  the reopening of the SDL2 screen by `p` on Android).

- Three rule sets since 2026.12.30.6: `finkel-rules` (at first),
  `masters-rules`, `blitz-rules` (`rules!`; `play-rules` from a front
  end). On the long path the two sides have different numbers on the same
  square: `meet` gives the other one's.

## Mortelle (examples/games/mortelle) - done 2026-12-27

A strategy game found as "abandonware of 1958" on the AlephNet Archive
(<https://alephnetarchive.org/mortelle>; a fiction, for sure), ported as the other board games: `mortelle.fs`
(standard Forth), the mouse game `mortelle_play.fs`, SDL2
(`gfx_mortelle.fs`) and the `ui` words (`ui_mortelle.fs`). The first
version was written from the text of the page alone and guessed the
board; the page also carries its rules engine in JavaScript (the
"Doorframe v0.62" emulator is a canvas of 388x448 pixels with an EGA
palette, no DOS and no WebAssembly; the computer is a small neural
network with a memory of the player kept in `localStorage`). The rules
were then read there and ours follow them: a diamond of 41 cells (rows
of 1, 3, 5, 7, 9, 7, 5, 3, 1), the Monsters and Masons go and take
diagonally, a Mason builds on any of its 8 neighbors beside its Monarch,
a Monster destroys any Structure (its own too), a tie when a Monarch is
taken goes to the taker, 200 plies at most. Only the computer is ours
(an alpha-beta search). No developer's name and no license appear on
the page (only the invented "Hecate Software, 1958"), so no code or
picture is taken from it; the notice it gives ("COPYRIGHT (C) 1958
HECATE SOFTWARE", "public domain works and abandonware") and its address
are kept in `NOTICE` and `examples/games/mortelle/README.md`.

- Taking the Monarch while behind in Structures loses: the search sees
  it at once (the end is exact, no heuristic), checked by a test.
- Tested: `mortelle_tests.fs` (250 checks, in `make -C examples
  test-ports`): the diamond and its neighbors, the 18 moves at the start
  (worked out by hand), each piece (the Monarch takes
  nothing, a Monster takes and destroys, a Minister jumps and never
  lands on a Structure, a Mason builds only beside its own Monarch),
  moves taken back with the counts, the end by a Monarch taken, by lack
  of moves and by `plies-limit`, passes, the moves as text, the computer
  (it takes the Monarch when ahead, not when behind) and the mouse game;
  the engine and the mouse game are read with `layers-base`. Perft 2 and 3
  (324, 7506) are regression figures, no other program counts them.
- `gfx_mortelle.fs` is in `make -C examples smoke`; played in Xvfb with
  `xdotool` (the lights, build mode with `b`, a building) and the same
  for `ui_mortelle.fs` with IUP (a click on a piece, a step, the answer
  of the computer, the table of the moves). It is also in the list of
  `ui_games.fs`.
- `gfx_mortelle.fs` is black and white with outlines by default (a
  white side and a black side, the board in two greys, the lights in
  black); `c` gives the colors back. The web page `mortelle.html` plays
  that file, and `terminal.html?run=ui_mortelle.fs` the `ui` one. The
  `ui` window has the same look under View, "Black and white" (colors
  at first): outlined pieces, the board in grey; checked in Xvfb.
- In the Android list (`ports/android/iup/start.fs`) since 2026-12-29.
- Not done: no
  opening book; the pieces are drawn with boxes and discs, not sprites.
- `{: :}` and `case` in this Forth: `>=` and `<=` are not words here
  (`<` and `0=`); a `(` comment cannot hold a `)`.

## Gemlug (examples/utils/gemlug) - engine and console done 2026-12-24

A browser for the Gemini protocol (gemini://, TLS, port 1965): the
engine in standard Forth (`gemlug.fs`: URLs and relative links, the
status line, gemtext, history, TOFU), the network for Linux
(`gemlug_tls.fs`) and a terminal browser (`gemlug_console.fs`). Details
in `examples/utils/gemlug/README.md`; the plan in IDEAS.md.

- Tested: `gemlug_tests.fs` (147 checks, in `make -C examples
  test-ports`, also under `lugforth-mini`): the pieces of a URL and
  IPv6 hosts, 15 relative links (`..`, `.`, `?q`, `//host`, other
  schemes), percent-encoding, the answer line (status, meta, no meta,
  malformed), every kind of gemtext line, redirections and their
  loop, the history and the trust of fingerprints (a file written and
  read again), all with a mock `transport`. Not tried under gforth (not
  installed here).
- The network: `gemlug_tls.fs` calls `libssl.so.3` and `libcrypto.so.3`
  with `shared-library`, as the SDL2 words do (SNI by `SSL_ctrl` 55,
  minimum TLS 1.2 by `SSL_CTX_ctrl` 123, the fingerprint by
  `X509_digest`). Tried against `openssl s_server -quiet` with a
  self-signed certificate: a page, the fingerprint the same as
  `openssl x509 -fingerprint -sha256`, a second visit, a changed
  certificate (refused, or asked in the console). No real Gemini host
  was reached (the network of the machine allows none).
- A call of a C function leaves its result on the stack even when the
  function returns nothing: `X509_free` and `SSL_free` need a `drop`.
  I forgot it twice: `2 =` then compared a stack leftover and a changed
  certificate was accepted, and `close` got the result of `SSL_free` as
  its file descriptor.
- Standard Forth has no `>=`, `-rot` or `leave` outside a `do` loop, and
  the locals `{: a n :}` take the arguments off the stack at once: I
  used each of them wrongly once in the engine; the tests found them
  and the engine now loads with `layers-base`.
- `ui_gemlug.fs` (2026-12-24): the address, Back, Reload and Go, a
  text box for the page, a list of the links (a double click follows),
  a line to answer a question of the site (status 1x), File > Save page.
  The known hosts moved to `gemlug_known.fs` (file words): the web build
  has no file words, nor `allocate`, so the engine keeps them behind
  `defer tofu-save`. Run only in headless Chrome (`terminal.html`) with
  a mock `transport`: a page, a link followed, the question and its
  answer, Back; not with IUP (no GTK headers here). The page is read
  while the window waits, up to 10 seconds, with "Loading..." shown
  first by `ui-after`.
- Not done: the SDL2 (`gfx`) window (it needs UTF-8: the
  3x5 font of `gfx` is ASCII only, `gfx-font` needs SDL2_ttf), client
  certificates (6x), IPv6 names (`gethostbyname`), no timeout on
  `connect`, the web (a browser opens no TCP socket).

## 3D, the `opengl` words (lib/gl.fs, ports/web/gl.fs) - 2026-11-30

OpenGL ES 3.0 through SDL2 and WebGL 2, same words ([11_GL.md](../11_GL.md)).
Demo: `examples/graphics/gl_demo.fs`. New year card (2027-01-01):
`examples/graphics/gl_newyear.fs`, which loads `gl_demo.fs` without its
demo (`gl-demo-no-run`) for the letters; firs drawn from one mesh, snow
moved by its vertex shader. Web page `gl_newyear.html` (`?en` for the
English wish). Tried under Xvfb and headless Chrome, not on a phone.
OBJ reader
`examples/graphics/gl_obj.fs` (tests in `make -C examples test-ports`),
models baked from Kenney's palette-textured kit by `tools/obj_bake.py`
(CC0, see NOTICE; kenney.nl refuses scripted downloads, the kit was taken
from OpenGameArt).
`gl_viewer.fs` (2026-11-30): a `ui` window of buttons and an SDL GL window
in one process, frames driven by `ui-after`; worked under Xvfb, not tried
under a real window manager. Matrices and shader shared in `gl_scene.fs`. Tested: Linux under Xvfb (Mesa
llvmpipe) and headless Chrome (SwiftShader); no real GPU run, no Windows,
macOS or Haiku. `bye` on any web demo logs `objects[op] is not a function`
in the browser console (seen in gfx_breakout too), not looked into.

## Threads and messages (lib/pthreads.fs) - 2026-12-01

The vocabulary `threads` (in lib/ since 2026.12.05.18: `lib-needs
pthreads.fs`; before, layer `lugforth`, loaded by the POSIX boot): `thread join me send recv recv? lock unlock
main-thread`, after the multitasking of the eForth of chochain (note
`docs/fr/dev/inspirations/eforth_chochain_fr.md`). The file of uEforth
with the same name was not loaded any more and crashed: its return
stack for `forth_run` lacked the float stack pointer (`UNPARK` pops sp,
fp and ip), it took the runner at `'sys 11 cells +` and looked for
`libpthread.so`.

- `thread` allocates with `malloc` (not `here`): a record, data and
  return stacks of `thread-cells`, a float stack of `thread-floats`,
  and two cells of code `[ thread-run ][ yield ]`. The return stack
  holds ip, fp, sp for `UNPARK`; the data stack holds the record, so
  `thread-run` finds the xt. `pthread_create` calls `'runner @`
  (`forth_run`) with that return stack; `yield` returns from it and the
  thread ends.
- `me` walks the list of the threads and finds the one whose data stack
  holds `sp@`. Each mailbox has a mutex and a condition (128 bytes each,
  initialised by `pthread_mutex_init`, `pthread_cond_init`).
- The C functions return an `int`: `sign-extend` before `throw`.
- Limits: `handler` (common/boot.fs) is one variable, so `catch` and
  `throw` are not per thread, and an error in a thread ends Lugforth.
  `<# #>` and `base` are shared too (`lock` around output). `pause`
  (common/tasks.fs) now does nothing when `main-task` is alone, so a
  thread may call `ms`; with cooperative tasks started, it may not.
- Tested: `lib/pthreads_tests.fs` (9 tests, in `ninja posix`,
  passed 30 times in a row), a sum over 4 cores 3.2 times faster than
  on one. Not tried: macOS, Termux, `lugforth-static` (the names are
  in its generated table of symbols).

## Forth live in a window (examples/utils/ui_live.fs) - 2026-12-05

- A `ui` window: a text box for the code, Load, Save and Run, a box for
  the output. On the web: `terminal.html?run=ui_live.fs`; there the
  page loads no code from another site (`?run=` takes only the files
  beside the page): code from elsewhere is pasted or loaded by the user.
- Run copies the text into the dictionary (strings made by `s"` may
  point into it; the web has no `allocate`), points the deferred `type`
  at a word that keeps the output and still prints it, evaluates the
  text `with-layers` under `catch`, then puts `type` back. It shows the
  output, then `ok` and what the code left on the stack (dropped: each
  Run starts with an empty stack), or `error N`. Definitions stay, as at
  the prompt.
- Menus (2026-12-12): File (Load, Save, Clear window, Run, Quit),
  Settings (Color syntax: Default, Color Forth, Solarized, each on a dark or a light
  paper following Dark mode; Dark mode) and Help (Manual, Forth words, Website). The colour schemes
  are those of `writhdeck` (xterm codes turned into RGB, with a paper;
  Color Forth and Solarized light are our own, for a white or cream paper):
  `ui-code-theme!` (`THEMES` in ports/web/ui.fs, `CODE_THEMES` in
  ports/iup/lugiup.c; Haiku keeps the old colours until its library has
  `lug_code_theme`). On the web dark mode turns the elements of a window one by
  one (CSS filter); a canvas and the code box (class `lugkeep`) are never under
  a filter: a filter over the box, turned back on the canvas, lost the vivid
  colours (out of the range of invert + hue-rotate, seen on Color Forth). Help > Manual: in the browser the GitHub page (the
  build carries no copy of the 77 KB manual); elsewhere
  `docs/en/MANUAL.md` is looked for from the current folder up to three
  levels, read once into the dictionary and shown in a window, else the
  GitHub page too.
- A text whose first 1024 bytes say `script: forth` is a TIC-80
  cartridge: `gfx-tic80`, the text, then `tic80-run` unless the text
  calls it (as `tic80-included`). Esc ends it and the window comes back.
- New `ui` words for it, in Forth on top of the file dialogs:
  `ui-text-open ( -- a n )` and `ui-text-save ( a n -- f )`.
  `ports/posix/ui.fs` reads and writes the file (so IUP, Haiku and
  Windows need no change in C); `ports/web/ui.fs` reads the chosen file
  with `File.text()` and saves by a download.
- Web, texts of any length (2026-12-05): `ui-copy` asks the length of
  the reply first and grows `ui-text-buf` (a value) in the dictionary,
  doubling from 32 KB; it cuts, with a message, only what leaves less
  than 64 KB of dictionary (the web build has 4 MB and no `allocate`).
  Before, any text above 32 KB was cut silently, `ui-text@` included.
- Web, `ui-screen-window` (2026-12-05): sets `context.screenHost`;
  `js-screen` (ports/web/sdl2.fs) then puts its canvas in a frame of
  `U.screenFrame` (title bar movable, × sets `quit`), `S.overlay` is
  that frame so `close-screen` removes it, `S.layout` leaves room for
  the border. Run sets it during the code only. Posix: a no-op word.
- Tested: `examples/utils/ui_live_tests.fs` (13, posix with IUP under
  Xvfb: output, stack, errors, `type` restored, a file read), a click
  on Run under Xvfb; in headless Chromium: Run, an unknown word, Load
  of `tic80_hello.fth`, Save (the download equals the file), the cart
  run and Esc. Not tried: Haiku, Windows, a phone.
- Web only (2026-12-05): the button "Run" became
  "Run in a new window", and "Run fullscreen" (`ui-screen-fullscreen`:
  the page overlay, then `requestFullscreen`, refused silently when the
  click is too old or the browser is headless). The frames of
  `movable` (ports/web/ui.fs) are no longer kept inside the page: only
  the point taken is clamped to it. `windowButtons` adds minimize (the
  other children hidden, 220 px wide, `uiPlace` to the bottom left,
  stacked in `U.minimized`) and maximize (fixed, 100vw by 100vh, the
  old `cssText` of each element kept to put back; the children marked
  `uiBody` and those with `uiGrow` grow; a canvas with `ui-onresize`
  is resized by `U.resize` to the room left; the screen frame sets
  `host.big`, and `S.layout` then drops the `S.zoom` cap).
- Web, the run window beside the editor: the screen frame's backdrop
  has `pointer-events:none` and goes inside `U.root` when a `ui`
  window is shown, a click puts either above (`U.front`, z-index). The
  frame remembers where it was left (`U.screenAt`). `ours()` in
  sdl2.fs leaves the keys to a focused TEXTAREA, INPUT or SELECT; a
  click on the picture blurs it. While the program runs, Forth is still
  in `ui-do`: the clicks only queue. `ui-screen-stop` (a JS click
  handler on the last button) sets `quit` when a screen is open, so
  Run ends the program, and the queued Run starts it again with the
  edited code: a restart, not a reload in place.
- Web, `ui-code`: a `pre` behind a textarea with transparent letters
  (same monospace font, padding, `white-space:pre`, `wrap=off`, scroll
  synced, a last line added), spans made with `createTextNode`, no
  `innerHTML`. `U.forthPieces` splits by blanks, with no regular
  expression and no backslash (the code sits in an `r|` string inside
  a JS template string: `String.fromCharCode` for the backslash, bar
  and tilde): `\` and `( )` comments, the strings (`." s" z" c"
  abort" r" s\" .( r| r~`), the name after `:` and after the defining
  words, the control words, the numbers. The names after `:` (not
  `:noname`) make the list "Words" beside it; a click selects the
  name and scrolls its line to the top. `setText` calls `uiRefresh`.
  Posix: `ui-screen-fullscreen` and `ui-screen-stop` do nothing, the
  button "Run fullscreen" is web only (`ui-code`: see below).
- Tested in headless Chrome (1200x800): colours and the list, a click
  on a word, a cart run in a window, "abc" typed in the editor while it
  runs (none reached the cart), the frame dragged past the right edge,
  Run again with `4 CLS` (the new colour, the frame at the same place),
  maximize and minimize of both windows, "Run fullscreen" then Esc;
  `ui_chess.fs` maximized (the board 448 to 813 by 626, then back).
  `ui_live_tests.fs` 14 under Xvfb with IUP. Not tried: a phone, a real
  `requestFullscreen` (headless refuses it).
- Later the same day: `ui-code` everywhere. The rules moved to C in
  `ports/iup/forthcode.h` (`forth_pieces`, byte offsets, the colours),
  shared by `lugiup.c` and `ports/haiku/lughaiku.cpp`; the web keeps
  its JavaScript copy (`U.forthPieces`), same rules.
  - IUP (`lug_code`): an `IupList` beside an `IupText` with
    `FORMATTING=YES`, monospace. A change starts a timer (250 ms) that
    applies one `BULK` + `CLEANOUT` format tag holding a child tag per
    piece (`SELECTIONPOS` in characters: the byte offsets are counted
    over UTF-8), and rebuilds the list only when the names changed. A
    click on a name selects it; the list takes the focus after its
    callback, so a second timer (30 ms) gives it back to the text.
    `ui-onchange` on it keeps the timer (`code_change_id`). One per
    window: a second `ui-code` is a plain `ui-textarea`.
  - Haiku: `LugText` gets `words` (a `LugWords`, a `BListView` whose
    `SelectionChanged` selects the name) and colours itself in
    `InsertText` / `DeleteText` with `SetFontAndColor` (stylable,
    `be_fixed_font`). Compiled and tried in the VM: `make -C
    ports/haiku test` (11) and `ui_live_tests.fs` pass, the colours
    and the list show on screen. Not tried there: a click in the list,
    typing.
  - Web: the list is out of the flow (absolute, under its label), so
    that many words scroll instead of making the window taller.
  - `ui_live.fs`: "Clear window" asks (`ui-ask`) then empties both
    boxes; the sample does not come back.
  - Tested: GTK under Xvfb (60 definitions with accents: colours in
    place, the list scrolls, a click selects and scrolls, typing goes
    to the text and is coloured, Clear window and its question), the
    Windows DLL under wine (colours in place to the last line; wine has
    no Courier New), the web in headless Chrome (80 words: the list 242
    px tall scrolls 1280; maximized 468; Clear window). `make -C
    ports/iup test` passes (once `test-key-timer` got a key too many,
    then three runs in a row passed, as the run without the change).
- Then (2026-12-05): the two run buttons became one, "Run", with a box
  "Run windowed" beside it (web only, ticked at first, `ui-check`):
  ticked, `ui-screen-window` as before; unticked, the screen takes the
  whole page as it did before the windows, without `requestFullscreen`
  (`ui-screen-fullscreen` stays a word, ui_live no longer uses it).
  `ui-screen-stop` follows "Run", the box comes after it. Tested:
  `ui_live_tests.fs` 15 with IUP under Xvfb and on Haiku, headless
  Chrome (ticked: the screen window; unticked: the whole page, no
  fullscreen).
- Then: on Haiku `ui` failed whole ("Error including") with the
  library of the v2026.11.29.1 package, which lacks `lug_code`,
  `lug_polygon`, the resize functions. `ports/posix/ui.fs` binds each
  function through `ui-fn`: a missing one becomes a word that says so
  when it runs (`ui-missing`), and `ui-code` falls back on
  `ui-textarea`. Tried in the VM with the system library: ui_live and
  ui_convert open; under wine the DLL still loads.

## A desktop of ui windows (examples/utils/ui_desktop.fs) - 2026-12-05

Asked: "a new desktop mode with ui, taking the existing desktop, able
to start Lugforth live, a menu and task bar at the top, desktop and
web; the start menu at the left has the logo" (the name and sign of
the site header, `docs/pages/logo_name.png`, not the round one).

- Several windows in `ui`, on IUP (`ports/iup/lugiup.c`), Haiku
  (`ports/haiku/lughaiku.cpp`) and the web (`ports/web/ui.fs`): the
  state of a window lives in globals, swapped with a saved copy
  (`use_window`, `U.use`); every event carries its window, and
  `lug_wait` makes it current. `ui-window` in an action makes a second
  window, whose `ui-run` shows it and returns. Action ids belong to a
  window and are reused when it closes. On IUP the other dialogs have
  the first as PARENTDIALOG; on the web they sit in its root, which
  lets the clicks through. On Haiku each BWindow has its own thread:
  what it needs (key action, resize action, wanted size) is a member
  of `LugWindow`, and a widget is locked through its own window.
- New words: `ui-this`, `ui-close`, `ui-onclosed`, `ui-front`,
  `ui-use`, `ui-maximize`, `ui-visible!`, `ui-step`, `ui-fill`,
  `ui-print` / `ui-print-scale` (the 8x8 font of
  `ports/baremetal/font8x8.h`, UTF-8 up to U+00FF), the key codes
  `ui-k-...` (the IUP values, mapped on the web and Haiku).
- A popup menu (`IupPopup`) asked from a Forth action never showed with
  GTK under Xvfb ("no trigger event for menu popup": the action runs
  after the click). Called inside the C callback of the button's click
  it shows: `ui-picture-menu[` does that (`on_menu_button` in lugiup.c);
  the logo is such a button.
- Shared with `desktop.fs`: `examples/utils/desk_icons.fs` (the icons
  and the `desk-` lines of `lugforth.ini`, a kind 5 for ui programs,
  default icon "Live") and `examples/utils/term_grid.fs` (the
  character grid, CSI/SGR parser and key queue of the terminal).
  `desktop.fs` still loads with them (SDL dummy).
- The terminal window: `type`, `key`, `key?` and `form-hook` swapped
  while ed, writhdeck or the Forth prompt run; `key` waits with
  `ui-step`. A launched program's `bye` throws through the deferred
  `terminate`, and a flag tells it from an error. `included` would
  turn that throw into -38 and print "Error including": both desktops
  include through `quiet-included` (desk_icons.fs), which keeps the
  code and says nothing. In `desktop.fs` too, a program's `bye` now
  comes back to the desktop instead of leaving Lugforth (ui_live.fs
  ends with one; tried with a small ui program under Xvfb).
- The logo: `tools/make_logos.fs` writes its rows (56x40, the crop of
  `logo_name.png` at 1x) between `( logo: ...` and `( end of the logo )`
  in ui_desktop.fs; its other outputs came out unchanged.
- In the browser: no Files icon and no icon whose command is not a
  word (ed, writhdeck); the icons are laid out again.
- Then asked: "what is started from ui_desktop stays in the window of
  the desktop, as a virtual desktop, as in ui_live", everywhere, gfx
  programs too, and "the whole desktop in the look of the ui toolkit".
  Words `ui-area[` `]ui-area` `ui-move` `ui-icon` `ui-area-colour!`
  `ui-picture-menu[` `]ui-picture-menu`, and for the screen of gfx
  `ui-poll`, `ui-onkeys` (key down and up) and `ui-pixels` (not on the
  web).
- IUP: the area is an `IupCbox` in an `IupBackgroundBox` (its colour). A
  window made after it is a frame (`IupBackgroundBox`) in the cbox: a
  title bar and a grip drawn in canvases (an `IupLabel` gets no motion
  while the button is held), flat buttons for hide, fill, close, the
  column, a row of flat buttons for its menus. GTK draws the children of
  a container in the order of its list and gives the clicks by the
  stacking of their GdkWindows: `frame_raise` takes the frame out of the
  GtkFixed and puts it back at the same place, then raises its GdkWindow
  (`ZORDER` alone raised the clicks, not the drawing); `LUG_GTK` in the
  Makefile, elsewhere `ZORDER` only (Windows not tried). Keys come to
  the dialog of the desktop (`K_ANY`) and go to the frame of the widget
  that has the focus, else to the one above the others. Once shown, the
  dialog of the desktop keeps its size (RASTERSIZE set to it, SHRINK):
  without it each layout shrank it to its natural size without a window
  manager. A closed current window makes the desktop current: a timer
  made next belonged to the closed window and never ran.
- Web: the area is a box of the page; windows made after it sit in it
  (position absolute), fill it when maximized, are hidden by their
  minimize button; the screen of `ui-screen-window` opens in it too.
  Keys up are sent to `ui-onkeys` (they were swallowed).
- Haiku: views that overlap inside one window draw into each other
  (tried in the VM), so a window of the desktop is a BWindow with
  `B_NO_BORDER_WINDOW_LOOK` and `B_FLOATING_SUBSET_WINDOW_FEEL`,
  `AddToSubset` of the desktop: a title view (drag kept on the area, its
  marks hide, fill, close), a grip, a frame view. The desktop's
  `FrameMoved` sends `MSG_MOVE_BY` to them; their threads read the place
  of the area on the screen under a `BLocker`. Icons are views of their
  own (picture, white name, lit under the mouse); the logo is a
  `BButton` whose `MouseDown` opens a `BPopUpMenu` asynchronously. SDL
  starts with the `be_app` of the library already there (probe in the
  VM: init, hidden window, `SDL_RenderReadPixels` right).
- gfx in the desktop: `ports/posix/sdl2.fs` has four hooks, `host-open`
  `host-flip` `host-events` `host-close`. With them `screen` makes a
  hidden window of the size with the zoom, a renderer without vsync, and
  `flip` gives the frame to `host-flip` instead of `SDL_RenderPresent`;
  `events` and `wait` call `host-events`. The desktop loads `gfx` first,
  from the order of forth, and keeps its vocabulary (loaded from inside
  the vocabulary of the desktop, a later `gfx` lost forth). Its window's
  canvas gets the frame by `SDL_RenderReadPixels` (ABGR8888, bytes R G B
  A) into `ui-pixels`; keys and mouse go to `keys`, `typed`, `mouse-x` /
  `mouse-y` (divided by the zoom); the close box sets `quit!` and
  Escape, or closes a screen left open; after `bye` or an error the
  screen is closed. One at a time.
- Found on the way: a second `gfx` (another program) only put the
  vocabulary on top, without `definitions`, so the words of the program
  went to forth behind those of gfx (Tetris's `px` hid behind gfx's:
  game over at once). `gfx` is now a word that also sets the
  definitions, on posix and the web (baremetal has its own `gfx`,
  unchanged). It was there before for the second game of desktop.fs too.
- Tested: `ui_desktop_tests.fs` (10: also a screen of gfx with its
  button, its frame in the window, gone after close-screen) with IUP
  under Xvfb and on Haiku in the VM; `make -C ports/iup test` 14 (a
  desktop: icon, inner window, its menu, maximize, a timer after it
  closed) on both; `ui_live_tests.fs` 15; `make -C examples test-ports`.
  By hand under Xvfb, with and without openbox: icons, logo menu, Files,
  Settings, the Forth terminal typed in, Live, drag by the title, grip,
  hide and the task button, close, Snake with the arrows and the close
  box, Tetris (zoom 3); the desktop stays maximized under openbox.
  Headless Chrome: the desktop, the logo menu, Live in the desktop,
  hide, the task button, maximize, Settings, the Forth terminal, Snake
  in the desktop. Haiku (screenshots): the icons, Live and Snake in
  windows of the desktop. Not tried: clicks and drags on Haiku (the VM
  has no pointer to drive), Windows (IUP without the GTK raise), a
  phone. A screen bigger than the desktop (Tetris at zoom 3 on a small
  one) is cut.
- Then: "some programs change the size of the desktop and the desktop is
  lost" (the area shrank to its icons), "a fixed size of the desktop in
  the settings", and "the colour of the title bar, saved, from the
  settings". The cause: an IUP container grows only when one of its
  children may; the area (`IupCbox`) held only icons, so it filled its
  window only while a window inside it (canvases that grow) was open,
  and fell back to its icons when the last one closed. An empty
  `IupLabel` with `EXPAND=YES` in the area keeps it growing. Also: a
  layout of a dialog without a size of its own is made at its natural
  size, not at the one the window manager gave it (maximized, only after
  the show): the dialog of the desktop takes its current size as its own
  at each `RESIZE_CB`. New words `ui-area-size!` (a fixed size, the
  window fits it; `0 0` fills) and `ui-title-colour!` (IUP: the title
  bar is in a background box, the canvas draws in its colour, the text
  black or white by the brightness; web: the head of the windows inside
  and of the gfx screen; Haiku: `TitleView` draws it, paler when not
  active). Settings: buttons for the title colour and the usual one, a
  list of sizes (fill, 800x600 to 1920x1080); ini keys `desk-area=WxH`
  (0x0 fills) and `desk-title=RRGGBB` (left out: the usual one). Tested:
  under Xvfb with and without openbox (fill at start, kept after a
  window closed, 800x600, violet titles), headless Chrome (800x600 from
  the list, violet titles from the colour chooser), Haiku in the VM
  (tests 14 and 10, screenshot at 800x600 with violet titles). Not tried
  with the user's own window manager.
- Then: "the colour picker is the native one of my PC and opens outside
  the desktop: everything should open inside the virtual desktop", "the
  icons should be movable", and "maybe emoji or Unicode to decorate
  them". `ui-message`, `ui-ask`, `ui-file-open`, `ui-file-save`,
  `ui-colour-ask` became `defer`s on posix and the web (`ui-native-...`
  keep the old ones; `ui-text-open` / `ui-text-save` of posix go through
  the file words). ui_desktop.fs sets them (`desk-dialogs`) to windows
  built with the ui words, the same on every port: a message, a
  question, a colour chooser (12 hues from pale to dark and a row of
  greys in a canvas, the colour below, its hex in an entry), and outside
  the browser a file chooser (folder, list, name, OK, Up, Cancel). They
  wait with `ui-step`, as the terminal does; nested calls keep the outer
  one; the desktop closing cancels them (`window-gone`); before `ui-run`
  the native ones serve. Icons: a drag of more than 4 pixels moves one
  instead of starting it; its action then runs with `ui-mouse-kind` =
  `ui-icon-moved` (6) and `ui-mouse` its place, which the desktop writes
  to `lugforth.ini` as it is (not bounded by the SDL desktop's `dk-w`).
  IUP: a button gets no motion, so `BUTTON_CB` starts a 20 ms `IupTimer`
  that follows `CURSORPOS`, and the click after a drag is dropped
  (`LUGMOVED`); web: pointer events with capture; Haiku: `IconView` with
  `SetMouseEventMask`. Also: the title canvas of a window of the desktop
  is as wide as its title (a "Question" window cut it). Emoji: Noto
  Color Emoji is installed here and in the Haiku VM, and IUP/GTK shows
  colour emoji in labels and buttons (tried); nothing was decorated yet,
  the choice is left to the user. Tested: `ui_desktop_tests.fs` 12 (a
  question answered by a timer, hex colours) on IUP under Xvfb and on
  Haiku; under Xvfb with openbox and xdotool: colour chooser (a swatch,
  OK: $00FF00), question, file chooser (a file, OK: its path), message
  closed by its box, Tetris dragged (kept in an ini of a test
  LUGFORTH_HOME, not started); headless Chrome: the chooser in the
  desktop, Snake dragged with mouse events and not started; Haiku
  screenshot: the chooser in the desktop. Not tried: a drag by hand on
  Haiku, the file chooser on Haiku.
- Then the user chose the first emoji option: an emoji before the names
  the desktop shows (icons, the menu of the logo, the task bar, the
  titles of its windows and dialogs). Only shown: `lugforth.ini` keeps
  the names as they are, the SDL desktop draws its labels with a bitmap
  font. `icon-emoji` picks it by kind and command (📁 files, 💻 the Forth
  terminal, 🖥️ the console, ✏️ ed, 📝 writhdeck, ⚙️ settings, ⚡ Lugforth
  live, 🪟 another ui program, and for gfx by the file name: 🐍 snake, 🧱
  tetris, 🔢 2048, 💣 mines, ✨ demo, 🎯 pinball, 👾 invaders, 👻 pacman, ♟️
  chess, 🎵 music, else 🎮); `with-emoji` puts it before a name in one of
  four buffers in turn. Trap met again: `>r` in a word with locals (they
  are on the return stack) gave a wrong length and an error -9 at the
  start, silent as "Error including". The tests find a task by `search`
  now. Tested: tests 12 on IUP and Haiku; screenshots under Xvfb (menu,
  task bar, icons, titles), headless Chrome (menu, icons) and Haiku
  (icons, tasks, titles). Seen on Haiku: the Forth terminal opened
  smaller than its 80x30 characters there (fixed below).
- Then: the settings button "Usual title bar" renamed "Default title
  colour"; "on Haiku, with a small desktop, the window of Minesweeper
  goes past it; it should be made bigger and smaller, its pixels are
  big"; "I did not understand the difference between Console and Forth"
  (in the ui desktop both started the Forth prompt; Console is the SDL
  console of desktop.fs); "a default size of the letters of the Forth
  terminal, in the settings", "the console window is a bit small on
  Haiku, ideally keep the size of the last one", "Ed is of no use on the
  desktop, writhdeck is better", "one or two clicks in the settings",
  and "open the SDL console (lugforth --gui) from the ui desktop". New
  word `ui-pixels-from ( a w h -- )` (`ports/iup/canvas.h`, so IUP and
  Haiku; a JS twin on the web): an image of any size, as big as the
  canvas allows with its proportions, black around it. The gfx window
  keeps the last frame read by `SDL_RenderReadPixels` in a buffer of its
  own and shows it with that word at each `flip` and at each resize
  (`ui-onresize`); `mouse-x` / `mouse-y` come back through the same fit;
  in a desktop of a fixed size the window opens no bigger than it
  (`fit-size`). Console (kind 4) first ran `system("'lugforth' --gui
  </dev/null >/dev/null 2>&1 &")`, the path of lugforth made absolute at
  the start (a gfx program can change the folder on Haiku); in the
  browser it stays the Forth terminal. Ed (kind 1, command `ed`) is not
  shown in the ui desktop (`icon-shown?`) but stays in `lugforth.ini`
  for desktop.fs. Terminal: a cell is 8x12 times `dk-term-font` (1 to 3,
  `ui-print-scale`); the canvas size is kept at each resize and written
  when the terminal closes. Double click: the second click on the same
  icon within 500 ms (`ms-ticks`). New ini keys `desk-term=WxH`,
  `desk-term-font=N`, `desk-click=N`. Haiku: the small terminal came
  from the layout, which gave a canvas that follows its window its least
  size (160) instead of the one asked; `to_preferred` in `lug_show`
  grows the window by what the canvas lacks (the layout's
  `PreferredSize` was 220 high, so not used). Tested:
  `ui_desktop_tests.fs` 17 (also the frame scaled in a wider window, no
  ed, the double click, the fit in a 640x480 desktop, larger letters) on
  IUP under Xvfb and on Haiku in the VM; `make -C ports/iup test` 14 and
  `make -C ports/haiku test`; under Xvfb: Minesweeper in an 800x600
  desktop, then made smaller by its grip (the frame scaled, the mouse on
  the right cell); Console started a `lugforth --gui` process; Haiku
  screenshot: the terminal at 800x480. Not tried: a resize by hand on
  Haiku, the SDL console started on Haiku, the web twin of
  `ui-pixels-from` (no gfx window in the browser desktop).
- Then (v2026.12.05.14): "the console opens outside the window", "a
  Delete button (with a question) in the file manager", "Open on a text
  file (LICENSE) crashes lugforth". Console now runs the SDL console of
  `sdl2_console.fs` inside the desktop, in the same process: the
  `host-open` / `host-flip` / `host-events` hooks of the gfx window, and
  the keys, text and mouse of the ui window turned into SDL events
  (`SDL_PushEvent`: TEXTINPUT, KEYDOWN with its scancode, which
  `key-index` reads for the arrows, mouse buttons and motion,
  SIZE_CHANGED when the window is resized, SDL_QUIT for its close box).
  The console's code is evaluated once (`sdl2 gui-src eval-copy`, not
  `gui-load`, which loaded sdl2 again and lost the hooks); `type`,
  `key`, `key?` and the line editor hooks are kept and put back after.
  `argc` is 1 meanwhile, so that `script-bye` at the end of an included
  game does not `bye` (it gave "Error including ... -38"), and
  `sourcefilename` is `./-` meanwhile, so that `include` reads paths
  from the folder of the desktop. Haiku: SDL showed its hidden window
  again after `SDL_SetWindowSize` (hidden again), and it changes the
  folder to that of lugforth when a screen opens (`cwd-keep` at the
  start, `cwd-back` at each screen). `sdl2_console.fs`: `screen` forgets
  `con-renderer`, a new renderer at the same address made the console
  think it was still shown. `lugiup.c`: Escape gave `K_ESC` (`$FF1B`)
  instead of 27, and the key callback now returns `IUP_IGNORE`,
  otherwise GTK moved the focus away from the canvas on an arrow and
  later keys were lost. The LICENSE "crash" was a freeze: writhdeck
  waits with `key?`, which pumped no ui events; `t-key?` now draws the
  terminal and calls `ui-poll`. Files: Delete asks with `ui-ask`, then
  `delete-file` or `rmdir`. Tested: `ui_desktop_tests.fs` 18 (Delete
  answered by a timer) on IUP under Xvfb and on Haiku; `make -C
  ports/iup test` 14; `sdl2_console_tests.fs` 13; under Xvfb: in the
  console, `words`, a resize (the text laid out again), 2048 with its
  arrows, Esc back to the prompt, the close box back to the desktop,
  LICENSE opened in writhdeck; `lugforth --gui` alone unchanged; Haiku
  screenshots: the console with `6 7 * .` and 2048 inside the desktop.
  Not tried: keys on Haiku (no way to drive them in the VM), the web
  (Console stays the Forth terminal there).
- Then (v2026.12.05.15): "I can no longer type text in Lugforth live
  (but loading from the disk works)" and "hide some icons of the
  desktop". The text of Lugforth live, and every text or list of a
  window inside the desktop, took no keys on IUP/GTK (the committed v.12
  did the same). Causes in `lugiup.c`: a window is raised by taking it
  out of its `GtkFixed` and putting it back, which made its text lose
  the focus; it was done at each action of a window that was not on top
  (a change of the text is one) and during the click on its title, whose
  canvas then lost its window while GTK kept its grab, so that the next
  click went nowhere. Now `frame_raise` leaves a window already on top
  in place, gives the focus back to the widget that had it, and takes
  the focus away from a window that goes under; a click on a frame and
  any click in a window under another one (caught by a
  `GtkGestureMultiPress` in the capture phase of the window of the
  desktop, since a text or a list takes the click before the frame)
  raise it from `g_idle_add`, after the click. Texts and lists keep the
  colour of fields (`TXTBGCOLOR`): they took the grey of the frame,
  inherited through `BGCOLOR`, which looked like a field that cannot be
  typed in. Hidden icons: byte 95 of the icon record, `desk-hide=label`
  lines (written by the ui desktop only); the icon is made and hidden
  with `ui-visible!`, so Hide or show in the settings acts at once; a
  hidden icon stays in the menu of the logo. desktop.fs now keeps, when
  it saves, the `desk-` lines it does not write (`desk-area`,
  `desk-term`, `desk-hide`...): it erased them. The settings put their
  three choices in a row and fit an 800x600 desktop. The web desktop did
  not load after v.14 (`sourcefilename!` and `'argc` do not exist
  there): guarded. Tested: `ui_desktop_tests.fs` 22 (hide, the ini line,
  read again, shown again) on IUP under Xvfb and on Haiku; `make -C
  ports/iup test`; under Xvfb by hand: typing in Lugforth live inside
  the desktop, Files raised by its title then Live raised by a click in
  its text and typed in, Writhdeck hidden from the settings and still
  hidden after a restart, the console still typed in; desktop.fs saving
  keeps the ini as it is; the web desktop loads in headless Chrome. Not
  tried: typing on Haiku (no keys in the VM), the settings in the
  browser, Windows IUP.
- Then (v2026.12.05.16): "for Console, keep the usual prompt of
  lugforth, no need to recall bye or the x closes it", "the same for
  Forth". `repl` of ui_desktop.fs prints the banner of the start
  (`Lugforth vVERSION`, `=:;============>>`, `type 'info' for help`);
  the version is the first line of `info` up to " - rev", caught by
  putting `type` aside a moment (no word of the kernel gives it alone).
  Tested: `ui_desktop_tests.fs` 22 (row 0 of the terminal starts with
  `Lugforth v`), screenshots under Xvfb of Console and Forth. The Forth
  terminal of the SDL desktop (desktop.fs) does the same.
- Then (v2026.12.05.17): "on the web Console starts, but hangs when
  started a second time; in the end keep only Console". Any window
  opened a second time stayed invisible on the web (terminal,
  Settings...): `ports/web/ui.fs` had two JS functions `blank` in the
  same scope since the colours of ui_live (dc4ab92); the second,
  `blank(c)` of the code colouring, replaced the one that resets the
  fields of a window, so `U.shown` stayed true and `U.show` refused the
  new window. Renamed `spaceCode`. The Forth icon (kind 1, command
  `repl`) is not shown in the ui desktop any more (`icon-shown?`, like
  Ed): Console is the same prompt; it stays in `lugforth.ini` for
  desktop.fs. Tested: headless Chrome over CDP, Forth then Console twice
  in a row with `bye`, `6 7 * .` in the last one, Lugforth live with its
  coloured words; `ui_desktop_tests.fs` 23 on IUP under Xvfb (a local
  `i` of the hide test shadowed the loop index, fixed)..

## The folder lib/: libraries outside the binary - 2026-12-05

Alan asked for a survey of the built-in words used by one or two
examples, then: "Sors tic-80 pour voir, on verra ensuite si tout
fonctionne pareillement avec include (web, haiku, linux). Sors également
httpd, web-interface, telnetd et pthreads dans lib dédiée", in one
top-level `lib/`, loadable from any folder. Done in v2026.12.05.18:

- `lib/tic80.fs`: the body of the old `tic80-source` string (58 KB).
  `common/tic80.fs` keeps only the loader (`tic80-loader`, `gfx-tic80`,
  the cartridge detection `tic80-cart?` `tic80-included`
  `tic80-forth?`), so `lugforth cart.fth` and the carts of Lugforth live
  work as before; `tic80-lib` reads the file (`lib-path` on POSIX,
  `include lib/tic80.fs` on the web, copied to `out/web/lib/` and the
  site's `demo/lib/`).
- `lib/httpd.fs`, `lib/telnetd.fs`, `lib/web_interface.fs`: moved
  unchanged from ports/posix, still lazy strings. The ESP32 boot embeds
  them from there (`needs ../../lib/...`: the importer expands a `needs`
  anywhere, checked with tools/importation.py). `lib/pthreads.fs` (and
  its tests): it was compiled at boot, so the vocabulary `threads` is no
  longer in the binary nor in layers.fs.
- `ports/posix/lib_path.fs` (posix and mini boots): `lib-path ( a n --
  a2 n2 )` and `lib-needs ( "name" -- )` (layer apps). Order:
  $LUGFORTH_LIB, beside lugforth, ../../lib, ../share/lugforth/lib,
  ../data/lugforth/lib, $LUGFORTH_EXAMPLES/../lib,
  ~/config/data/lugforth/lib and /boot/system/data/lugforth/lib (Haiku).
  The folder of lugforth: readlink of /proc/self/exe (looked up with
  dlsym at run time), else argv 0, else PATH for a bare name (Haiku,
  macOS). Its first buffer was named `lib-name`, which shadowed the
  `lib-name` of posix.fs (SDL library names): renamed `lib-wanted`.
- Packaging: tools/release_lib.sh (lib/ without the tests) in the Linux
  tarball and the macOS zip (beside lugforth), Haiku
  (data/lugforth/lib); make_appimage.sh `--lib DIR`
  (usr/share/lugforth/lib). tools/static_syms.py scans lib/ too (pthread
  functions of the static binary). Windows gets no lib-needs (its own
  lib/ and lib-include).
- Sizes: out/posix/lugforth 518392 -> 452856 bytes; lugforth-mini 182520
  -> 186616 (lib_path.fs).
- Tested: ninja posix (all tests, pthreads 9 from lib/), tic80_tests 24
  from another folder, `lugforth tic80_hello.fth` from another folder,
  gfx-tic80 at a bare prompt, lib-needs httpd/telnetd/pthreads with
  LUGFORTH_LIB, LUGFORTH_EXAMPLES and the tarball, AppImage and Haiku
  layouts simulated; lugforth-static (threads, lib-path); ui_live_tests
  15 under Xvfb; web gfx-tic80 in headless Chrome over CDP. Haiku VM:
  lib-path by full path and by bare name from PATH, pthreads_tests 9
  (first run of threads on Haiku), tic80_tests 23/24, the same
  test-pmem-time failure as before the change.
- Android (written blind, its toolchain is not on this PC): build_apk.sh
  puts lib/ in the assets (assets/lib, and assets/web/lib/tic80.fs for
  the web page), Files.java copies it to <home>/lib each start,
  SdlActivity sets LUGFORTH_LIB. Termux: install.sh copies lib/ to
  $PREFIX/share/lugforth/lib (../share/lugforth/lib from $PREFIX/bin).
  NOTICE names lib/tic80.fs (the TIC-80 font) and lib/pthreads.fs. Web:
  a cart (`\ script: forth`, `: TIC 2 CLS ... RECT ;`) run from Lugforth
  live in headless Chrome draws in its window (the TIC-80 words now come
  by an asynchronous fetch).

### lib/ from a zip: lugforth-full and lugforth-lib.zip - 2026-12-06

Alan: three versions (mini, plain, "full" with every lib), and could the
libs be a zip or be embedded in the binary? Done in v2026.12.06.1, in
ports/posix/lib_path.fs (about 60 lines of Forth, no inflate):

- When no folder has the file, `lib-include ( a n -- )` (what
  `lib-needs` and `gfx-tic80` now call) reads a zip: first the one glued
  to the end of lugforth itself (`lib-self`, the whole name of the
  running program), then `lugforth-lib.zip` in its folder. The text of
  the entry is evaluated with the layers on (`with-layers`). A name
  already run is remembered (`lib-seen`), since `required` only knows
  files. The text is never freed: r| strings point into it.
- The reader finds the end record in the last 600 bytes, then the
  central directory, and works out how many bytes come before the zip
  (`zp-base`: where the directory really is minus its offset field), so
  a zip alone and a zip glued to an ELF read the same way. Only method 0
  (stored) entries; a deflated entry is "not found". Names are flat.
- tools/pack_lib.fs (first tool in standard Forth, see CLAUDE.md):
  `pack-lib FILE` writes the zip, `pack-append FILE` adds it to the end
  of an existing file (cp makes the copy, so the executable bit stays:
  ANS Forth cannot chmod). The files are the lines of lib/MANIFEST (ANS
  Forth cannot list a folder). Entries are stored, dated 1980-01-01,
  offsets relative to the start of the zip: lugforth, lugforth-mini and
  gforth write the same bytes (`cmp`), `unzip -t` is happy. `unzip -l
  lugforth-full` works with a warning about extra bytes, as for any
  self-extracting archive. It first existed as pack_lib.py (never
  committed).
- release.yml adds `lugforth-lib.zip` and
  `lugforth-full-VERSION-linux-x86_64` to the assets (the tarball keeps
  its lib/ folder). tools/lib_zip_test.fs (a TestCommand of
  ports/posix/BUILD; Forth, its commands go through SYSTEM) checks the
  zip beside a copy of lugforth, the glued one, a zip(1) one, the same
  bytes under gforth, the message for a name that is nowhere, far from
  any lib/, and that lib/MANIFEST names every library.
- Tested: Linux (those three, a symlink to the full binary, a bare name
  found by PATH, gfx-tic80 from the zip with the dummy video driver),
  ninja posix. Not tested: Haiku (the VM was down), Windows (no
  lib-needs there), macOS (appending to a signed binary breaks the
  signature: sign after gluing, or keep the zip beside it).
- Idea left: the same glue makes a one-file program (lugforth plus a
  zip with a main.fs run at start), and adding your own libs to any
  lugforth.

Same day, v2026.12.06.2 (Alan: "I put lib/ in /tmp/lugforth-lib.zip and
it does not detect"; his zip was made by `zip`, so it was deflated):

- ports/posix/lib_path.fs now inflates (RFC 1951 after puff.c, about 90
  lines: stored, fixed and dynamic blocks, tables in `iz-*`), so a zip
  from zip(1) works as it is. An entry is also found with a folder in
  front of its name (`lib/tic80.fs`, from `zip -r x.zip lib`):
  `zp-name?` compares the end of the name and wants a `/` before it.
  lugforth-mini grew by about 4 KB for this (190712 -> 194808).
- gl.fs, abc.fs and sdl2_abc.fs moved to lib/ (Alan agreed; ANS words
  stay built in). Three small stubs in ports/posix/lib_stubs.fs keep the
  names `opengl`, `sdl2-abc`, `gfx-abc`: each calls `lib-include` and
  the file redefines the word, so no example changed. lib/abc.fs is the
  old common/abc.fs: web, pico, esp32, efi, dos and rpi boots read it
  from lib/ (`needs ../../lib/abc.fs`, importer only checked for them).
  Binary 456952 -> 436472 bytes. The test
  examples/music/abc_random_tests runs `lib-needs abc.fs` first, before
  `also internals` (lib-include restores the search order, so an
  `also internals` before it is lost).
  ports/posix/lineedit_tests.fs completes sdl2_co instead of sdl2_a.
- Tested: sdl2_abc_tests 19, abc_random_tests 3, gl_tests 8 under Xvfb,
  `make -C examples smoke` (gfx_pianoroll, gfx_roguelike), ninja posix,
  tools/lib_zip_test.fs with a zip(1) zip, sdl2-abc and opengl read
  from a deflated lib-zip far from lib/. Not run: ninja web, the boards.

Same day (v2026.12.06.3): the new rule of CLAUDE.md, tools in standard
Forth, was applied to these two tools. `system ( a n -- )`, the SYSTEM
of Forth 2012, was missing in lugforth: added in ports/posix/lib_path.fs
(and `system` in the standard list of common/layers_tests.fs). The
status of the command is lost, so lib_zip_test.fs reads the files that
its commands write. Run with lugforth, lugforth-mini and gforth: all
three pass.

Same day (v2026.12.06.8): visual, blocks-editor, x11, graphics (its
window) and writhdeck moved to lib/ too (Alan agreed). git mv:
common/visual.fs and blocks_editor.fs, ports/posix/x11.fs,
ports/posix/graphics.fs (now lib/x11_graphics.fs, the generic part stays
in common/graphics.fs) and editors/writhdeck.fs with its tests. On POSIX
the names stay as stub words: `visual` and `blocks-editor` in
ports/posix/lib_stubs_base.fs (the mini has them too, so the mini lost
12 KB of source and kept the words), `x11`, `graphics ... window` and
`writhdeck` in lib_stubs.fs. A stub calls `lib-include`, then `lib-again
( a n -- )`, which finds the word the file redefined and executes it, so
the word still parses the rest of the line (`writhdeck notes.txt`,
`blocks-editor 5`). Two traps found: `lib-include` now keeps the
caller's search order (an included file used to leave it as it was at
the end, and `graphics -1 -1 window` lost `graphics`), and the stub must
not evaluate the rest of the line (inside an evaluated string it is the
whole string).

2026-12-07 (v2026.12.07.4 and .5): the same trap bit again. `lib-include`
keeps the search order, so a library cannot leave itself in the order any
more: a TIC-80 cartridge (`lugforth leaves.fth`, `script: forth`) ended up
with its words defined in the vocabulary tic80, outside the order
(`bh NOT FOUND`), and `opengl` (gl.fs) did not enter its vocabulary. Now
`lib-include` also keeps the current vocabulary (gl.fs left it in apps),
`gfx-tic80` says `also tic80 definitions` after loading, the `opengl` stub
runs the new word with `lib-again`, and `lib-needs` takes a name with or
without `.fs`. A test at load time in lib/tic80_tests.fs checks that a
word defined after `gfx-tic80` is found.

Web, v2026.12.07.6: a paste into a text box of a window of the ui words
(Live Forth) also went to the console, because `platform.fs` listens to
`paste` on the whole window; the text came out in the console when the
window was closed. The listener now ignores a paste while a ui window is
up (`context.ui.running`). Checked over CDP: a `paste` event on the code
box of ui_live.fs, then the close button, looking for the text in the page.

The boots with no lib-needs (windows, pico, efi, esp32, rpi, dos) keep
visual and blocks-editor built in through the new common/phase_visual.fs
(needs ../lib/visual.fs and blocks_editor.fs), after phase_filetools.fs.
writhdeck.fs does `needs editor.fs` only when ed-src is not defined, so
on POSIX it uses the built-in ed. Disk builders (efi and rpi Makefiles,
efi_qemu_test, baremetal_qemu_test, dos_stage, release.yml) take it from
lib/. Tested: ninja posix (writhdeck_tests from lib/, lib_zip_test with
the new MANIFEST), editors_pty_test on lugforth and on writhdeck-
gforth.fs, blocks_editor_pty_test, `visual` in lugforth and lugforth-
mini, `graphics -1 -1 window` and `x11` under Xvfb, importer of the six
boots, ninja web. Not run: the boards and the Windows build.

### Android checked on a Nexus 7 (2012), LineageOS 14.1 - 2026-12-06

The Android toolchain is now on this PC (NDK 26.1, build-tools 34), so
the code of v2026.12.05.18 (lib/ in the assets, Files.java,
SdlActivity) compiled for the first time, in v2026.12.06.4. The tablet
is armeabi-v7a only (32-bit ARM, API 25; the APK asks for API 24).
Found and fixed:

- faults_android.h read `uc_mcontext.pc`, which only exists on arm64:
  `FAULT_PC` now picks the register of arm, arm64, x86_64 and i386.
- AndroidManifest.xml fixed `versionCode="1"`, and aapt2 only injects
  `--version-code` when the manifest has none, so every APK said 1.
  Removed: the code is now 2026120604 (from BUILD), name 2026.12.06.4.
- build.sh (the command line binary) linked libc++_shared and failed
  on the device: now `-static-libstdc++`, as build_apk.sh does.

Checked on the tablet through `adb shell` (the command line binary):
arithmetic, `1 cells` = 4, floats, threads, `lib-needs` of httpd,
pthreads and web_interface from a zip made by zip(1) (deflated, names
with lib/), so the inflate works on 32-bit cells. The APK installs
(`adb install -r`, primaryCpuAbi armeabi-v7a). Not done: opening the
screens of the app (install only, as for the phone), so the SDL console
on 32 bits (SDL_Surface and other offsets, calls with 64-bit values) is
still untried: sdl2.fs reads the SDL_Event by int offsets, which do not
depend on the pointer size.

Android SDL console colors, v2026.12.06.5 (Alan: change the text and
background colors of the screen; `bg` only colors characters that
exist). `bg` and `fg` (common/ansi.fs) send the ANSI sequences 48;5;n
and 38;5;n, so they set the colors of what is printed next, in a
terminal as in the SDL console. The word for the whole window already
existed: `console-colors ( fg bg -- )` of ports/posix/sdl2_console.fs (0
to 15 or $rrggbb, -1 keeps one, it saves the choice in the ini), as
`graphic-paper` is for the drawing. What was missing was a way to reach
it on a phone: the Android card of the ⋮ button now has "Colors"
(MenuBar.java: presets, or two lists of the eight inks), which types `F
B console-colors` through `Target.command` (SdlActivity.command, the
code of `run`). The web activity has no such entry (`canColor` false).
Compiled and installed on the Nexus 7, not opened from here.

Android web version, all the examples, v2026.12.06.6 (Alan: the web
side had very few examples, it should reach what the SDL side has).
They are the same files: build_apk.sh puts `examples/` once in
`assets/examples`; the SDL activity copies it to the app's files, the
web activity serves `examples/...` from the assets (WebActivity,
shouldInterceptRequest) and lists them in the ⋮ card. A tap runs
`lugrun('include examples/...')`, a new function of platform.fs that
pushes the codes of a line and Enter into `context.inbuffer` (tested in
headless Chrome: `1 2 + .` and `include examples/lessons/01_hello.fs`).
The APK now carries all of out/web (it only had three games), and
index.html lists the games, `ui_desktop` and `ui_live`: the `ui` words
exist on the Android web side through ports/web/ui.fs. Some examples
need SDL-only words (mixer, SDL_image) and stop with an error there.
Compiled and installed on the Nexus 7, not opened from here.

`ninja posix` makes the zip and the full binary too, v2026.12.06.7
(Alan: could ninja make lugforth-full?): two `Command` rules in
ports/posix/BUILD run tools/pack_lib.fs with the lugforth just built
(`out/posix/lugforth-lib.zip`, and `out/posix/lugforth-full`, a `cp` of
lugforth plus `pack-append`). They depend on lib/MANIFEST, on the files
of lib/ and on pack_lib.fs, so a change to a library makes them again.
The release workflow still builds its own binary with gcc and runs the
same two commands.

## An Uxntal assembler (examples/system/varvara/uxntal.fs) - 2026-12-06

Alan asked for an Uxntal compiler (an assembler) in Lugforth, in
examples/system/varvara. uxntal.fs reads a .tal file and writes the .rom
and the .rom.sym, and prints what uxnasm prints. It is the whole
language of uxnasm of 2025-01-15: every rune, the 32 opcodes and their
modes 2 k r, macros, `~file`, sublabels, lambdas, forward references
(patched at the end). Names live in a pool, labels and macros in one
hash table (macros under the key `%name`), the references in a list, the
macros are slices of the source text (never freed).

Checked against the installed uxnasm: the ROM, the .sym and the messages
of boot, devtest, tone, the bench tal files, xo-fixed, a file with every
rune, and writhdeck.tal and writhdeck-cli.tal of writhdeck-uxn (1725
lines, 16 KB, 1019 labels; 0.14 s) are identical. What had to be copied
from it: trailing zero bytes of the ROM are dropped, but a reference
counts whole (`=x` ending in 00 keeps both bytes); a label that is a hex
number or an opcode is refused (`@a` is an error); the lambda label is
named with the Greek lambda and two hex digits in the .sym; `'x` is not
a character literal in this uxnasm; the percentage is rounded; `:` is
deprecated with a warning. uxntal_tests.fs has 49 checks (`make -C
examples test-ports`). Standard words: it also runs under gforth and
lugforth-mini (the command line, argv, is guarded by `[defined]
terminate`). Traps: `r@` inside a `?do` loop is the loop index (the
symbol file keeps its handle in a variable); `bounds` and `scan` do not
exist in lugforth. Not done: file and line numbers in the errors (uxnasm
gives `name.tal:60`), the -v option, `.sym` of a macro.

Compared with Drifblim (the official assembler written in Uxntal,
2026-12-06, source in /tmp/drifblim): drifblim.rom was rebuilt from
etc/drifblim.rom.txt with xh.rom and uxncli, then used on the same
sources as uxnasm and uxntal.fs. The code bytes agree on every program
of the corpus (boot, devtest, tone, bench, xo-fixed, writhdeck and
writhdeck-cli); drifblim writes one more byte (00) and a slightly
different .sym (a Top entry, four-digit lambda names), and different
messages. drifblim.tal, drifloon.tal and acid.tal are not accepted by
uxnasm of 2025-01-15: they use macros named scope/name called /name, ?{
inside a macro body, a label as the operand of | and $, `|/p1`, repeated
modes (INCkkrr) and names that must not look like a number, an opcode or
a rune. uxntal.fs now accepts all that and refuses what tests.sh of
Drifblim refuses (59 cases, all agree; names are one space for labels
and macros). Result: acid.tal gives the same 1005 bytes as drifblim and
passes (20 checks) in the real uxncli and in uxncli.fs; drifblim.tal
gives the 3190 bytes of drifblim.rom; drifblim.rom run by uxncli.fs
rebuilds itself identically, which also checks the Uxn CPU and the File
device of this folder. Drifblim's `:` is refused, ours is deprecated
with a warning (as uxnasm). Not done: the messages of Drifblim, drif.tal
(the GUI one, which Drifblim itself cannot assemble).

## QARANTA (examples/games/qaranta) - 2026-12-10

A port of QARANTA, the game of Steve Gardner (explaya,
qarantagame.itch.io/qaranta), whose rules are under CC BY-NC 4.0:
non-commercial fan ports are welcome with attribution (credit in the
files, the README of the folder, the menu Help and `NOTICE`). The
whole folder is under CC BY-NC 4.0 too, not Apache 2.0. The rules
come from the author's pen and paper sheet (a PDF of the itch.io page);
what it leaves open (forward of the Triangle, who begins, pieces block
a slide) was checked in the JavaScript of his game. No code of it is
used. Details in `examples/games/qaranta/README.md`.

- Made as draughts, but with the front end apart from the start: the
  engine `qaranta.fs` and the pointing game `qaranta_play.fs` are
  standard Forth and draw nothing; `ui_qaranta.fs` only draws and
  listens. An SDL2 or terminal version is a new front end on the same
  two files (not written yet).
- The search: alpha-beta with iterative deepening, history of the
  cuts, null windows; an evaluation by the moves each side may still
  make (a piece that cannot move now never will).
- Levels (2026-12-10): five, a depth of 1 to 4 and a noise on the
  choice of the move for level 1, set from matches with random
  openings, both colours (README, "The levels"). Level 5 takes 6 s for
  the first reply in Chromium. Trap met: matches without random
  openings replay the same game, a "10 out of 10" was one game; and a
  word named `pick` in the engine hid the standard PICK for the tests.
  The exact search near the end changed no move and was removed.
- Tested: `qaranta_tests.fs` (102 checks, in `make -C examples
  test-ports`), read with `layers-base` (checked with a `-rot` added on
  purpose); the window in headless Chromium (Playwright: a click on a
  piece shows its dots, a move, the reply of the computer); the window
  with IUP under Xvfb (it opens and draws, 2026-12-10). Not on Haiku.
- Trap met again (PITFALLS): a local named `i` hid the index of a `do`
  loop; the move ordering did nothing, and no error.
- Pieces left out of a position (`clear-board`) must not move: they
  get no stamina, or the generator reads outside the grid.
- 2026-12-10: the menus tick what is chosen (side, level, board,
  pieces): a click unticks a `ui-check-item`, so every action ends in
  `status`, which sets all the ticks again. Rules and credits on several
  lines (`r|`: `s\"` stops at 255 characters); the web dialogs keep the
  newlines and make `https://` addresses links. Ink pieces: a thinner
  edge, to tell the sides apart.
- 2026-12-10: Two players is a `ui-check-item` (a new word, PORTS.md,
  section ui in the browser), its tick follows `computer`; the menu
  Pieces (key `p`) adds tokens in black and white and bare shapes in
  ink, edged with the other colour; on a phone the built-in keyboard no
  longer comes up over the window. Tried in headless Chromium, desktop
  and Pixel 5 profile.

- QARANTA in 3D (2026-12-19, `gl_qaranta.fs`): the same engine and
  pointing game, drawn with the `opengl` words and the matrices of
  `gl_scene.fs`. The mesh is made again when the position changes (it
  was at each frame at first: far too slow in the browser for chess; a
  turn of the board is only the matrices) (about 6400
  corners: a block a square, a collapsed square a low block that makes a
  step, a cylinder and a symbol a piece - bars for + and x, a ring, a
  prism pointing forward - a cube a move left, a green disc for a target);
  the text is the squares of `tiny_font.fs` straight on the screen, as
  `gl_cloth.fs`. A click: the centre of each square is projected with
  `mvp` and the nearest within 50 pixels is taken; a drag over 8 pixels
  turns the board instead. Traps met: a `value` named `moved` hid the
  deferred `moved` of `qaranta_play.fs` (the play layer kept the old
  one, which was never set: -1 thrown after the first move); a stray
  `swap` after a `s>f` read the data stack below (a first call gave a
  garbage x, the next ones were right, and a mesh with a bad vertex
  drew nothing); a `{: j :}` inside a `do` loop. Tested under Xvfb
  (llvmpipe): the board, the dots of a piece, a move that leaves a
  void, the answer of the computer; the page `gl_qaranta.html` in headless
  Chromium (the board; no click tried). Not on a real graphics card.
- Chess in 3D (2026-12-19, `gl_chess.fs`): the same machinery (the mesh
  made again when the position changes, a click found by projecting the squares),
  every word starting `ch3-` after the `moved` trap. A piece is a profile
  of radius and height turned on a lathe (16 slices, flat quads, 5 to 14
  rings: pawn, rook with a ring and four teeth, bishop, queen, king with
  a cross); the knight is blocks on a round foot. The mesh holds 60000
  corners (a start position needs about 30000): with 20000 the black
  side was cut off without any error, the guard of `tri-out` just
  returns. Checked king: its square in red; targets: green rings, which
  also show on a piece to take. Tested under Xvfb (e2e4, the answer
  b8c6) and in headless Chromium (`gl_chess.html`, the board only). No
  new test: the engine and the play layer are those of `chess_tests.fs`.

## Settings, face to face, figures (ui_qaranta, ui_chess, ui_draughts, ui_live) - 2026-12-13

- `examples/games/ui_prefs.fs`: `s" name" prefs-app`, `default s" key" pref@`, `n s" key" pref!`.
  Numbers only, kept as lines `program.key=n`. PC and Android: the file `ui-settings.ini` in
  the folder of `lugforth.ini` (`LUGFORTH_HOME`, else `$XDG_CONFIG_HOME/lugforth`, else
  `~/.config/lugforth`); the IUP app for Android sets `LUGFORTH_HOME` to `<resources>/../settings`
  (`main_android.cpp`), because IUP copies the resources again at each update. Web:
  `localStorage` key `lugui-prefs` (a JSWORD in the same file, no change to the ui library).
  Tested: PC (lugforth and lugforth-mini), web (headless Chrome: a value kept from one load of the
  page to the next). Not tried: the file on a real Android. A test sets `-1 to pf-off` before
  the program loads: nothing is read or written (`ui_live_tests.fs` does).
- Kept: QARANTA board, pieces, figures or dots, face to face, level, dark mode; Chess board,
  pieces, promotion, face to face, level, dark mode; Draughts board, face to face, level, dark
  mode; Lugforth live colour scheme, dark mode, word list shown, text size.
- Face to face (menu Game, key `v`): two players on both sides of a flat tablet. QARANTA: under
  the pieces of the top side the dots (from the other end) or the figures (drawn from 3 by 5
  squares of our own, ui-print cannot turn) are upside down and at the top of the square. Chess:
  the pieces of the top side are turned by a half turn (the vector polygons round the middle of
  the piece, the pixel rows read backwards). Draughts: the pieces are round; a king shows a
  crown (turned for the top side) instead of the gold disc while it is on.
- QARANTA, menu Pieces: "Moves left as dots" or "as figures" for all four looks of pieces (key `d`);
  the Original pieces start with figures, the others with dots, until the menu says otherwise.
  The figures are small on a small window (one pixel a square under 66 px): made for a tablet.

## An RPN calculator (examples/utils/rpn) - 2026-12-14

Ported from `rpn_minos.fs` (MINOS2, forth-is-fun) as the games were: one
engine in standard Forth (`rpn.fs`) and three front ends, the terminal
(`rpn_console.fs`), SDL2 (`gfx_rpn.fs`) and the `ui` words
(`ui_rpn.fs`). Details in `examples/utils/rpn/README.md`.

- The functions are a table filled by `rpn-op!` (name, xt, kind); a new
  one shows in the console list, in the `fn` pages of the SDL2 window
  and in the drop down list of the `ui` window. The history keeps one
  line per operation (`3 4 + = 7`), `hist-max` lines (200) in `rpn.fs`.
- Numbers: the floats are single on some builds, so six digits are
  shown (`fnum$`, own formatting: no `represent` here); an operation
  that gives an infinity or a NaN is undone, with "math error".
- Tested: `rpn_tests.fs` (99 checks, in `make -C examples test-ports`),
  the engine and the console read with `layers-base`. `gfx_rpn.fs`
  (in `make -C examples smoke`) was played under Xvfb with xdotool
  mouse clicks (a calculation, the `fn` pages, the history); `ui_rpn.fs`
  under Xvfb with IUP (buttons, history list, drop down list). Not
  tried: the keyboard of the two windows (xdotool gives no focus
  without a window manager), the web build (no page yet), gforth for
  the tests (they use `do` loops outside a definition).
- Traps met: `>=` and `<=` are not Forth 2012 words; `f=` is not
  either (a NaN is caught with `fabs 3e38 f<`); a word named `depth`
  hides the standard one (here `rpn-depth`); `[char]` at the prompt
  of a test file does nothing useful: use `char`; a `case` default
  that leaves a value shows up as a stack that grows.
- `ui-button-focus ( f -- )` (2026-12-14, `lugiup.c`, `lughaiku.cpp`,
  `ports/posix/ui.fs`, `ports/web/ui.fs`): in `ui_rpn.fs` Enter pushed
  the number and also pressed the focused first button (`clear`). With
  `0 ui-button-focus` the buttons made next take no focus. Tried with
  IUP under Xvfb (clicks, then Enter once: the stack is kept); the
  Haiku and web versions are written, not run. The drop down list of
  functions still takes the focus.
- Focus and Enter in `ui_rpn.fs` (2026-12-14): `ui-button-focus` also
  covers the drop down lists (IUP, Haiku), the lists of functions took
  the focus and Enter opened them. Enter and the space are read by
  `ui-onkey` only (`rpn-return`: pushes what is typed, else duplicates
  the top, as an HP 48); no widget takes the focus. Tried under Xvfb
  with IUP: 3, Enter, Enter, 4, Enter gives 3 3 4.

- QARANTA with SDL2 (2026-12-15, `gfx_qaranta.fs`): the same engine and
  pointing game as `ui_qaranta.fs`, 28 pixel squares, white tokens in
  red and black in blue, the dots of the moves left under each piece, a
  void drawn as a dark hole, the last move framed in amber, a panel and
  the sounds of `gfx`. Keys n, u, f, t, 1 to 5, Esc. No console version
  (the board is too hard to play there); not the themes, pieces and
  figures of the `ui` window. In `make -C examples smoke`; played under
  Xvfb with xdotool clicks (a move, the answer of the computer, voids).
  The selected piece is a number of piece, not a square (the first
  version lit every empty square: `-1 = -1`).

- RPN pad (2026-12-15): the keys moved to `rpn_pad.fs`, shared by
  `gfx_rpn.fs` and `ui_rpn.fs`, which now draws the same pad on a
  canvas (aligned keys, no widget takes the focus, no more `ui-button-focus`
  needed there). ENTER, NEG, SWP, `<-` on the top row; C and DRP sit
  under SWP and `<-` on the pages of FN, which list only the functions
  without a key on the main pad. The `*` of the 3x5 font lost its extra
  pixel. QARANTA SDL2: the Triangle was drawn with `r@` inside a `do`
  loop (the loop index, not my flag): both sides pointed up, with a bar
  on the first row; now black points down. `rpn_tests.fs`: 147 checks.
  Traps: two files that both `include rpn.fs` under the tests define the
  engine twice, the first one's words keep the first variables; a word
  named `press` is hidden by one of the full layers.

- RPN pad, later the same day: `ui_rpn.fs` is back to real buttons (the
  focus problem is solved by `ui-button-focus`): each key is a
  `ui-picture-button` whose face (84x32, the colour of the key, the 3x5
  font of `rpn_font.fs` shared with gfx) is drawn at start; the pages
  (main, FN pages) are rows of buttons shown or hidden with
  `ui-visible!`. The history is a panel folded at first (HIST, yellow,
  in place of SWP on the pages of FN; `h`): gfx re-makes its window
  196 or 340 wide, ui shows or hides the list, and `lug_visible` of
  `lugiup.c` now lets the dialog grow (it cleared nothing before: the
  window kept its size). ENTER is orange. INV is on the main pad, so
  the FN pages hold 16 keys a page. Web and Haiku not tested.

- RPN pad, same day, third pass: `ui_rpn.fs` uses ordinary `ui-button`s
  in the system font (a picture button could not use it), all 78 pixels
  wide through the new `ui-button-width`; the stack is right aligned with
  the new `ui-right!`; `ui-picture-button` now obeys `ui-button-focus`
  (it did not: Tab moved the focus over the keys). Cost: the colours of
  ENTER (orange) and HIST (yellow) are gone in the ui window: a native
  button has no colour word. New words in IUP, posix, web and Haiku
  (Haiku and web untested).

- `ui-button-color ( bg fg -- )` (2026-12-15, `lugiup.c`, `ports/posix/ui.fs`,
  `ports/web/ui.fs`): the buttons made after it get a background and
  letters, `$rrggbb`; a negative bg gives the system colours back. IUP:
  `BGCOLOR` / `FGCOLOR` on the `IupButton` (GTK3: flat colour, the shape
  of the button stays). Web: `background` / `color` plus a border. posix
  has a fallback for an older library (ignored). Haiku native
  (2026-12-16, `lughaiku.cpp`): `ColourButton`, a `BButton` that draws
  its face and letters itself (`lug_button_color`, `lug_recolor`), black
  or white letters when none are asked; tested in the VM (tests 16/16,
  `ui_rpn.fs` seen). `ui-font!`, `ui-width!`, `ui-stretch`, `ui-zoom` added the same day
  (.7), seen in the VM: the keys and fonts follow the window, which
  shrinks again; the unfolded history (`ui-width!`) and the FN page
  (`ui-recolor!`) are right. A box beside a stretched one gets no share
  of the room (`SetItemWeight` 0 in `lug_end`), else the hidden history
  kept the keys narrow. A VM short of memory makes `g++` crash. `ui-code-theme!` and
  `ui-code-size!` then (.8, `CODE_THEMES` moved to `forthcode.h`).
  `ui-dark!` is only a state on a desktop with IUP too: nothing to add. `ui_rpn.fs` gives each key its
  `key-rgb` / `key-ink` of `rpn_pad.fs`: orange ENTER, blue digits, green
  operations, red `<-` FN C DRP, as in the SDL2 window; HIST stays yellow
  only in SDL2 (colour fixed at the build of the button). Tried under
  Xvfb (screenshot); web untested.

- Desktop and calculator (2026-12-15, `lugiup.c`, `ui_desktop.fs`,
  `desk_icons.fs`):
  - Lugforth live from the ui desktop ended with "error -9": a real
    crash in `code_piece` of `lugiup.c`. `code_size` was declared twice
    (the font of `ui-code-size!`, 10, and the room of the list of names,
    which must start at 0): the first name defined by `:` wrote through a
    null pointer. The list is now `code_cap`. Found with gdb on an
    unstripped lib (a `strip` that does nothing in the PATH).
  - A window with a `ui-area` (the desktop) has no margin and no gap: the
    bar is as high as the logo button, the area touches the window.
  - The keys of the numeric keypad reach `ui-onkey` as the characters of
    the main keys (`same_key`), as in the browser.
  - The calculator: `default-icons` has `RPN` (kind 2, `gfx_rpn.fs`, the
    SDL2 window, in both desktops); the menu of the logo of the ui
    desktop has "Calculator" (`ui_rpn.fs`, kind 5) when no icon runs
    `rpn/`. `program-5` is the code `live` had, for both.

- SDL desktop fonts (2026-12-15, version .10): `desktop.fs` and `filer.fs` asked
  for `/usr/share/fonts/truetype/dejavu/DejaVuSans*.ttf` only ("no such file"
  on Haiku). `font-file` and `term-font-file` now keep the first file that
  exists (`font-try`): DejaVu, then Noto (`/boot/system/data/fonts/ttfonts/`
  on Haiku), Liberation, Windows fonts. Not tried on Haiku.

- Window zoom (2026-12-15, `lugiup.c`, `ui.fs`, `web/ui.fs`; version .9):
  - `ui-stretch ( w -- )` (EXPAND=YES; the own size, e.g. `ui-button-width`,
    stays the least) and `ui-zoom ( -- )` (the window shown next): at each
    RESIZE_CB of the dialog the fonts of the leaf widgets are their first
    size times min(w/w0, h/h0) * 0.94, never below the first size; the
    layout is redone 30 ms later by a timer (RESIZE_CB comes before the
    driver takes the new size; the size given in the callback is used, not
    CLIENTSIZE, which is still the old one). The window may not be smaller
    than at first (MINSIZE). `ui_rpn.fs` stretches its 24 keys and calls
    `ui-zoom`.
  - Trap (GTK): IUP does not apply a new FONT to a button that is mapped
    (a label yes; tried FONTSIZE, FONT, SIZE reset, IupShowXY: nothing).
    `zoom_font` sets the font of the GtkLabel inside the button
    (`gtk_widget_override_font`, `LUG_GTK` only). Windows, Haiku, Android
    untried. The browser: `ui-stretch` works, `ui-zoom` does nothing.

- RPN without flash, `rot` (2026-12-15, `lugiup.c`, `ui.fs`, `web/ui.fs`):
  - `ui-recolor! ( bg fg w -- )`: a button that exists takes other colours
    (`lug_recolor`, `button_colours` shared with `lug_button`, Haiku
    workaround included). `ui-width! ( n w -- )`: a width in pixels
    (`lug_width`, RASTERSIZE `Nx`; web `minWidth`). Both fall back to a
    no-op on an older library (`ui-has?`).
  - `ui_rpn.fs`: FN and MAIN hid and showed 4 sets of buttons, which
    redrew the whole window (flash on Linux and Haiku). Now 24 buttons made
    once; `show-keys` changes their text (`ui-text!`) and colours only when
    the page or the HIST colour changes. The history list is 260 px wide.
  - `gfx_rpn.fs`: unfolding the history closed and opened the SDL window
    (`screen`); now `SDL_SetWindowSize` and `SDL_RenderSetLogicalSize` on
    the same window (falls back to `screen` where `SDL_SetWindowSize` does
    not exist, e.g. the web).
  - `rot` ( a b c -- b c a ) in `rpn.fs`, after `over` on the FN pages: 17
    functions with the test's `cube`, so two pages. `forth-is-fun`
    `gforth/rpn/rpn.fs` is a copy: copied again.

- RPN on Haiku, five levels, `&` (2026-12-15, `lugiup.c`, `main.c`, `ui.fs`):
  - `ui-font! ( pt w -- )`: the text of a label or button in pt points,
    bold, same family (IUP `FONT`, web `fontSize`). `ui_rpn.fs` shows the
    stack in 14 to 20 points, the entry in 22.
  - The IUP button of Haiku draws its text in the colour of the system and
    ignores `FGCOLOR` (`iuphaiku_button.cpp`): white letters on a dark
    ground came out black. Under `__HAIKU__`, `lug_button` lightens the
    ground (60 % toward white) when the letters are lighter than it, and
    leaves `FGCOLOR` alone. Not tried on Haiku.
  - The stack shows 5 levels in `ui_rpn.fs` and `gfx_rpn.fs` (the SDL2
    window is 240 high, the history panel 232).
  - `lugforth file.fs &` : the job was stopped by SIGTTOU (raw mode of the
    terminal) before its window opened. `main.c`: when stdin is a terminal
    and the process is not in its foreground group, stdin is /dev/null (a
    script that ends quits). A try with `tcgetpgrp` through `sysfunc` in
    `termios.fs` crashed the boot (the symbol is not there): in C.
  - `rpn_minos.fs` of forth-is-fun now draws the same calculator with
    MINOS2 (the engine and pad copied in `gforth/rpn/`).

## The list of the games (examples/games/ui_games.fs) - 2026-12-24

A window with a button for each game made with the `ui` words (chess,
draughts, Reversi, QARANTA, Hexxataxx, Halebarde, Pig); in Termux the
command `lugforth-games`. The files of the games are included as they
are, inside the action of the button: their window opens beside the
list, their `ui-run` returns at once, and their `bye` does nothing.

- One game at a time: they share one Forth, and `ui_prefs.fs` keeps the
  name of one program only (two games would mix their settings).
- A game takes 100 to 600 KB of the 10 MB: the next one takes the place
  of the last (`games-forget`), whose window, actions and timers are
  gone. This holds while the games define words only in `forth`.
- `ui_halebarde.fs` changes its language by making its window again
  after its `ui-run`: from the list that had already returned, so it now
  does it at once (`again-here`).
- A new game: a line `game:`, a word, a button, `#g` and `g-games` in
  the tests, and the loop of `ports/termux/install.sh`.
- Tested: `ui_games_tests.fs` opens and closes each game twice, with IUP
  (`make -C ports/iup test`) and the false plugin of Termux
  (`make -C ports/termux test`), and by hand on a phone. Not tried:
  Windows, Haiku, the web.

## Halebarde et Gonfanon (examples/games/halebarde) - 2026-12-16

The board game of Éric Forgeot, rewritten from scratch from the Python
pyhalebarde (rules in its README): engine and computer
in `halebarde.fs` (standard Forth, state in one block of 160 bytes copied
to search and to take back), `halebarde_play.fs`, `ui_halebarde.fs`
(texts in French or English). Rules as played, the choices made where the sources
disagreed, levels and the self play tool: its `README.md`.

- The search works by turns (pairs of actions), not by actions as the
  Python AI did, which never saw the reply.
- Tested: `halebarde_tests.fs` (94 checks, in `make -C examples
  test-ports`), the window under Xvfb with xdotool clicks (IUP, Linux).
  On the site: `terminal.html?run=ui_halebarde.fs`. Not tried: Windows,
  Haiku.
- `gfx_halebarde.fs`: the same game with SDL2. It defines the `ui` words
  that `ui_halebarde.fs` and `board_themes.fs` use (menu bar, buttons,
  labels, canvas, polygon fill, a 3 by 5 font) and then loads that file,
  so a change to the window is a change to both. Trap met: `?do` with a
  start above its limit overwrote memory. Tried under Xvfb (Linux).
- Since the same day: whole corps (rule 2) is the default; any piece
  supports an attack on a watchman; random openings (2 watchmen at most);
  threatened watchmen seen; computer against computer; menu Affichage
  (symbols of the first board, whole board with the camps). Rule 2 then: 44 to
  54 at level 2, 15 to 23 at level 3 (white to black), README.
- Four turn rules (menu Variantes, `turn-rule`): the first written one
  (every piece of two corps) gave white 40 wins of 40 at level 3; one
  whole corps was short, even at level 3 (20 to 18) but not at level 2
  (75 to 24). Table in the README.
  Turns over 2 actions use a beam search (`beam`); on rule 0 it gave the
  same results as trying every pair (100 games each).
- 2026-12-18: an English translation, the default, French chosen at the
  end of the menu View (pref `lang`). `ui` cannot rename a menu item, so
  a change makes the window again: the action calls `ui-quit`, and
  `again`, after `ui-run`, builds it in the other language (`rebuild`);
  the game goes on where it was. `gfx_halebarde.fs` sets the deferred
  `relabel` to make its menus again in the same SDL window. Tested: IUP
  under Xvfb with xdotool (menu clicks, a move kept, the computer
  playing after, Quitter), SDL under Xvfb (English rules fit the box),
  the web page in headless Chromium. Not tried: Haiku, Windows.

## Dirac's belt trick (examples/graphics/spin_illusion/gl_dirac.fs) - 2026-12-30

A cube held by six ribbons that turns for ever without tangling (the
"antitwister"), after a still image from the maintainer. A point at the
distance r is turned by `a b(r) a b(r)^-1`: `a` a quarter of the cube's
angle round the upright axis, `b` going from 1 to a half turn round a
level one between the cube and the held ends. Each sphere turns as one
piece, so the ribbons cannot cross. The vertex shader does it all (the
mesh is made once; the uniforms are the angle and the view). Keep `||`
out of the shaders: a `|` ends an `r|` block. Page `gl_dirac.html`.
Glass look (T, the button): no blending, grains fixed on the surfaces and
the rest discarded, glowing edges, no light, as the other illusions. Also
in glass: a parallel (orthographic) projection - a cavalier one was tried
and dropped, an oblique projection deforms a turning cube - and
`gl_FragDepth` by
kind (edge, halo, grain) so that no line is hidden by a nearer one.

## The carousel illusion (examples/graphics/spin_illusion/gl_carousel.fs) - 2026-12-16

A carousel that seems to turn one way or the other, after a video
("Reverse the spin", FlipSight; seen from its still images only). The
`opengl` words draw it flat: the places are computed on the CPU
(orthographic, seen 18 degrees from above), sent as 2D corners to a
tiny shader, no depth test, no light, white lines over everything. The
speckle is made of real points of the floor, the roof and the balls
(static buffer, `GL_POINTS`, turned by a second shader), so it goes
round with them. Nothing says what is in front, so the eye
chooses. Keys: space reverses, Left/Right push the spin that way (signed speed, it
crosses over to the other direction), Up/Down tilt (36 degrees from
above to 36 from below, through flat), `p` shows
the depth (the back smaller and darker, drawn first). Tried under Xvfb
(Mesa llvmpipe): screenshots, `gl-error` 0; the keys, a real GPU and
the web build not tried (no web page).

### The arrow (examples/graphics/spin_illusion/gl_arrow.fs) - 2026-12-19

The same illusion with a 3D arrow, after a video of the maintainer
(a short on YouTube; the page could not be read from here, only a still
image was given: a glowing cyan outline with a speckle). A flat arrow of 7
corners, thick, turned about the vertical and drawn flat as the carousel
(orthographic, no light, no depth test): the 21 edges in three widths
(dim, middle, bright) for the glow, 16000 points of the speckle (real
points of the arrow, turned by the dot shader) near the edges, pulled in
a little. Same keys as the carousel but `p`. Seen under Xvfb (Mesa):
screenshots at several angles; the way it flips for an eye, a real GPU
and the web build not tried. The video itself was not seen: this is a
guess from the picture.

### The bowl (examples/graphics/spin_illusion/gl_bowl.fs) - 2026-12-20

After a still image from the maintainer: a speckled blue ball cut by a
crown of peaks, a thin yellow line along the cut. The three spin
illusions (carousel, arrow, bowl) now sit in
`examples/graphics/spin_illusion/`. 140000 points drawn uniformly on the
unit ball, kept when under the edge `y = low + (high - low) * (1 -
|sin(2.5 a)|)` (5 peaks, pointed on top, round in the valleys; `a` the
angle round the vertical); the shade of each point (dark to light blue)
comes from a hash of its place in the vertex shader. The edge is a
polyline of 160 segments, three widths of yellow. Same keys as the
arrow. Seen under Xvfb (Mesa): screenshots, no error. A real GPU, the
way it flips for an eye and the web build not tried. Trap: a `( )`
comment holding a `)` ends early (the formula of the edge): the load
failed with a stack underflow.

## The board "wobbly" of chess and draughts - 2026-12-16

After a picture given by the maintainer: straight squares, a cross on
each corner, black or white, the colour set by the diagonal `(i - j)`
mod 8 (read from the pixels of the picture, then inverted because our
top left square is light). `board-wobble` in `games/board_themes.fs`
(board 7, `wobbly-board`, not counted in `board-themes`: draughts,
QARANTA and Halebarde do not cycle into it) for `ui_chess.fs`;
`gfx_chess.fs` has its own few lines and the key `w`. The crosses are
drawn after the squares and before the pieces. Only 7 x 7 corners, and
pieces over the board: the ripple is weaker than on the 13 x 13 picture.
Draughts has it too (`ui_draughts.fs`, `gfx_draughts.fs`, `w`): 9 x 9
corners.
Seen under Xvfb; the web page not tried.

## A file manager with two panels (examples/utils/ui_filer.fs) - 2026-12-17

Midnight Commander in a `ui` window, with the buttons of xfe: two lists,
each under its folder; the last one clicked is the active panel (a `>`
before its path), and Copy and Move send the chosen line to the folder
of the other. Folders are `[in brackets]` and come first, sorted without
regard to case; `[..]` goes up. Buttons: Open (Enter), Up (Backspace),
Copy, Move, Delete (it asks; a folder goes with all it holds), and a box
for the name of New folder and Rename, or the path of Go. A name already
there is asked about before it is replaced; a folder cannot go into
itself. One line is chosen at a time.

- `filer_ops.fs` does the work with no window (`fo-copy`, `fo-move`,
  `fo-delete`, `fo-mkdir`: folders go down 14 levels, a link is taken
  away and never what it points to). `filer_ops_tests.fs` (32 checks, in
  `make -C examples test-ports`) runs in a folder of `/tmp/claude`.
- The desktop's Files icon now opens it (the old one-list window is
  gone). Its words are in the vocabulary `filer-ui`, and it is included
  once however often the window opens.
- Traps met: `fo-join` answers in one buffer, so two paths must be
  copied; `r@` inside a `do` loop is the loop index, not the file kept
  before it.
- The lists show 5 lines until the window is made bigger (the library
  has no height for a list: the maximize button of the desktop does it).
  Tried under Xvfb with IUP: copy, move and delete of files and folders,
  new folder, rename, Enter, Backspace, in the desktop too
  (`ui_desktop_tests.fs`). Not tried: Haiku, Windows, the browser (it
  has no folders: the desktop keeps its message there).

Double click and opening files (2026-12-17): the lists call
`ui-ondouble` (new word of the `ui` library: IUP `DBLCLICK_CB`,
Haiku invocation message, web `dblclick`; a library older than the
word ignores it, so Open and Enter still work). A folder is entered.
A file is looked at (first 512 bytes: no zero, no control character
means text): a text goes to `fx-open-text` (the desktop: writhdeck in
a terminal window; outside it: a terminal of its own, `x-terminal-emulator -e lugforth -e "writhdeck path"`, `lugforth` must be in the PATH), anything else asks "Open
with": Writhdeck, Run (Forth) (`fx-open-forth`, the desktop's
`run-file`), the default application, or a command typed in the box.
`.fs` files are texts, so they open in writhdeck. Tried on IUP/GTK
under Xvfb only; the new Haiku code is not compiled. The terminal
window opened by the desktop may stay under the manager until its
taskbar button is clicked.

The SDL2 `examples/utils/filer.fs` has the same opening (2026-12-17):
a text (looked at by content) goes to writhdeck, a folder is entered,
any other file shows a choice, also given by `O` on the selected file:
W writhdeck, R run as Forth, A default application (`xdg-open`),
E ed. `fl-launch ( a n how -- )` is the new defer; a host that only
sets `fl-open` (the SDL2 desktop) still gets every file there.

The same file now has two panels when it is alone in its window
(`2 to panels`; a host that places the list in its own window, the SDL2
desktop, keeps one): Tab or a click goes to the other panel, `C` copies
and `M` moves the selected file or folder into the folder of the other
panel (refused when the name is there already), `D` then `Y` deletes a
file or a folder with all it holds. The work is done by `filer_ops.fs`.
The other panel sleeps in `o-ents`/`o-cwd` and `exch` swaps it with the
panel of the globals. Tried under Xvfb on a copy, a move, a folder copy
and two deletions.

## A cloth on a ball and other shapes (examples/graphics/cloth.fs) - 2026-12-19

After a post in the Forth2020 group: a cloth of masses and springs
falling on a ball, done in pforth (slow in pure Forth, faster with
NumPy), itself after the example `mass_spring_3d_ggui.py` of
[Taichi](https://github.com/taichi-dev/taichi) (Apache 2.0; nothing
copied, the same model written again). `cloth.fs` computes, without any
drawing: n x n masses of 1 kg on a square of 1 m, each tied to its 12
nearest neighbours (4 beside, 4 on the diagonals, 4 at two steps), a
spring pulling by its strain (`young` 1000) and braking along itself,
gravity, a drag, the ball (radius 0.3: the speed toward its center is
taken off, the rest rubs) and a floor. Semi-implicit Euler; the step
shrinks with the mesh (0.25 over the square root of 4 k) so that it
stays stable, and `cloth-frame` always computes 1/60 s. Each spring is
computed once and pushes both its masses. No self-collision.

`gfx_cloth.fs` draws it with lines (SDL2 and the page `gfx_cloth.html`):
its own perspective, the lines behind the ball drawn before it. Text by
`tiny_font.fs` (3 x 5 squares, since the web has no `gfx-font`).
`gl_cloth.fs` draws it in 3D (`opengl`, page `gl_cloth.html`): the
triangles built again at each frame (a new buffer, drawn, then deleted),
the normal of each mass from its neighbours, light on both faces, the
checker of Taichi; legend and buttons are the squares of `tiny_font.fs`
turned into triangles (`tiny-box` is deferred). Both share
`cloth_controls.fs`: they start at 6 x 6 and take the next size at each
fall (5 s); + and - or the buttons choose by hand.

Two ways to compute a step, giving the same cloth (`cloth_tests.fs`
compares them): one spring at a time in Forth (`cloth-step-forth`), or
whole arrays at once with the words in C `vgather v- v* vsqrt
vscatter+...` (`cloth-step-arrays`, see PERFORMANCE.md). The contacts
with the ball and the floor become masks of 0 and 1 made by `vscale` and
`vclamp`. The arrays are used when the system has the words (not the
Rust kernel); the button `c`/`fth` or the key `f` switches. Up to 100 x
100 masses natively (sizes 6 10 14 20 26 32 40 50 64 80 100), 40 x 40 on
the web (32-bit cells, 4 MB of memory). The legend shows the time of the
cloth and of the whole frame; the mesh grows while a whole frame takes
under 45 ms. Time of a frame of cloth, this PC: 20 x 20 18 ms in Forth,
1 ms with the arrays; 40 x 40 100 ms and 9 ms; 100 x 100 68 ms (59002
springs, 42 steps), the whole frame about 110 ms (drawing in Forth).
Web, headless Chromium, 40 x 40: 550 to 650 ms in Forth, 30 to 43 ms
with the arrays. Taichi runs 128 x 128 on a GPU. Tried: `cloth_tests.fs`
(20 checks), both programs under Xvfb (the keys, clicks on the buttons,
100 x 100, the switch to Forth), both pages in headless Chromium (40 x
40, the switch). Not tried: a phone, a real GPU.

Five shapes (2026-12-19): the ball, a cube, a cone and a pyramid on the
floor, a hopper (a funnel of four sides, open at the bottom: the cloth
falls in and hangs through the hole). Each is told by its distance
(`shape-dist`: `sh-d` how far out, less 1 cm, and the way out): a flat
side is a plane, a solid with flat sides the largest of its planes (a
mask from `vscale vclamp` keeps the larger, plane by plane), the cone a
plane and its round side, the hopper the walls around its inner
pyramid (`shell`: the absolute value with the sign of a mask) and two
caps. The same shape words compute one mass in Forth or all of them on
arrays: six defers (`plane0 plane cone-side ball-dist shell margin`)
take one way or the other. A mass in contact is pushed back to the
surface (the ball was not, before: only its speed), loses its speed
inward and rubs, within a band of 2 mm (else the push lost the contact
at once, and the friction). Only the masses touch: on a coarse mesh
the springs cut through an edge (6 x 6 on the cube), not from 20 x 20.
The drawings take the triangles of `shape-triangles`
(`cloth_controls.fs`, deferred `triangle`): `gl_cloth.fs` puts them on
the card when the shape changes, `gfx_cloth.fs` fills them line by line
(`hline`), the far ones first, without the back of the closed shapes,
lit as the shader does. Key `s`, button `shp`; in auto mode the next
shape at each fall. A frame of 100 x 100 on the arrays: 66 ms on the
ball, 71 the cone, 79 the pyramid, 82 the cube or the hopper (one
plane is about 20 passes over the arrays). Tried: `cloth_tests.fs` (45 checks: points in and
out of each shape, both ways agree on each, falls of 5 s), both
programs under Xvfb on each shape (6 x 6 and 32 x 32), both pages in
headless Chromium (26 x 26, no error).

The shape moves on the floor with the arrows (1 cm a frame, away from
the eye or to its right, within 0.9 m of the middle; a drag now turns
the view all around, every way, over the top and under the floor: the
arrows turned it before and the tilt had bounds; seen upside down, up
still goes toward the top of the screen). It costs two passes a step
(`rx rz`: the places from the center of the shape, which the shape
words read instead of `xs zs`; in Forth `shape-at` takes it off);
`gl_cloth.fs` draws the shape with a matrix moved by the place, the
mesh is not made again, `gfx_cloth.fs` puts its corners there (`at-x
at-z`). The cloth is pushed by the surface only, it does not take the
speed of the shape: a quick move cuts through a coarse mesh. Tried:
`cloth_tests.fs` (49 checks: both ways agree with the cube moved, the
cube 0.9 m away lets the cloth fall, the edge of the floor), both
programs under Xvfb (a cube pushed with the arrows), the directions
checked against `seen` in `gfx_cloth.fs` at three angles.

## Project containers: name.lug as a folder (2026-12-19, prototype)

A `.lug` is a zip (stored or deflated entries, folders allowed) and
its files are a folder named after it: `/path/project.lug/src/game.fs`
is the entry `src/game.fs` of `/path/project.lug`. Every file word
takes such a path like any other: `open-file`, `create-file`,
`read-file`, `write-file`, `write-line`, `read-line`, `close-file`,
`flush-file`, `file-size`, `file-position`, `reposition-file`,
`resize-file`, `delete-file`, `rename-file` (also from or to the disk),
`file-status`, and for folders `open-dir`, `read-dir`, `close-dir`
(`ls project.lug/src` works, so does the file manager's test for a
folder). No zip command is needed: the container is made by the first
write (`create-file` on a path inside it). `include`, `needs` and the
editors therefore work in it with no change, and `lugforth project.lug`
runs its `main.fs`; a relative `include y.fs` inside goes to
`project.lug/y.fs`, because the including file is `project.lug/main.fs`.

How it is built: `common/vfs.fs` (loaded by the two POSIX boots and the
Windows boot between `fileops.fs` and `including.fs`, so that all the
code after it calls the new words) redefines the file words. A path with `.lug/` in it goes to
a record in memory: the whole entry is read into a buffer at open, and
a file written goes back into the zip at `close-file` or `flush-file`.
The zip is read and written by deferred words that `common/lug.fs`
sets: `lug-get` (stored or inflated), `lug-put`, `lug-del` and
`lug-list`. `lib-needs` reads `lugforth-lib.zip` with the same code. A write makes the whole
file again, in memory then on the disk: what lay before the zip, the
entries kept, the new one (stored, CRC-32 made here), the directory, the
end record. No dead space is left: a first version only appended the new
entry and dropped the old one from the directory, and a reader that goes
through the local headers one after the other (a file manager) showed a
file twice, with two sizes. The cost is a pass over the whole container
at each close of a written file, fine for sources. `unzip -t` accepts
the result; entries written with a data descriptor (a zip made on a
pipe) are not handled by the copy. Folders are implicit, as in a zip: one is there while an entry
is inside it. `open-dir` on `name.lug` or `name.lug/folder` lists the
entries one level down, with `.` and `..`.

`cd name.lug` enters the container: `cd`, `pwd` and `mkdir`
(`common/vfs_dirs.fs`) keep a current folder of their own (`vfs-cwd`), and
every file word makes a relative path whole with it before use, so
`ls`, `include x.fs`, `ed lib/x.fs` and `create-file` work from there;
`cd ..` at the root of the container goes back out to the folder that
holds it (the system's `chdir`). The real current folder is not changed
while inside. `mkdir` writes a folder entry (`dir/`, as `zip` does), so
an empty folder stays. Completion with Tab (`lineedit.fs`) lists a
container like a folder (`le-virtual`) and ends a `.lug` name with `/`,
also after `cd`. Not done: `rmdir` in a container (delete the `dir/`
entry with `delete-file`).

Windows (tried under wine with the MinGW binary only, not with MSVC nor
on a real Windows): files are read and written (2026.12.30.15),
`include`, `lugforth x.lug\sub\prog.fs` and
`lugforth Z:\...\x.lug\prog.fs` work, `\` is turned into `/` for the
zip (`vfs-backslash`). Folders too (2026.12.31.1): `open-dir`, `ls`,
`dir`, `cd`, `pwd`, `mkdir` (new there), absolute paths with a drive.
`vfs_dirs.fs` takes the system words from the vocabulary `posix`, or,
without it, from what `windows_dirs.fs` makes before including it
(`vfs-here`, `vfs-sys-chdir`, `vfs-sys-mkdir`, `vfs-pwd`...). A folder
keeps its `/` in what `read-dir` gives (`vfs-dir-slash`), as for the
folders of the disk. Test: `ports/windows/lug_test.fs` (in
`ninja windows-mingw`).

Test: `ports/posix/lug_tests.fs` (in `ninja posix`): a container made
with the file words only, run by a copy of lugforth, entries written
again (and each entry once in the file, no dead space), `rename-file` inside it and to the disk, a file that grows to
4000 bytes, the listing of folders, and `unzip -t` on the result.
Traps met: a word compiled before the new `open-file` keeps the old
one (the copy loop of `rename-file` first ran on the system words and
failed only inside a container), so it comes after them; `r@` in a `do`
loop is the index, not the handle; `/main.fs` is 8 characters, not 9;
`readdir` and `closedir` are in the vocabulary `posix`, which the raw
callers (`lineedit.fs`, the SDL2 console) use: on a container folder
`readdir` gives no entry rather than a wrong handle, so completion with
Tab does not list a container yet.
Not done: `mkdir` of an empty folder,
a reader in the web build (its `included` is its own), Windows and
macOS (untried here), a second open of a file being written (each open
has its own buffer, the last close wins), `ed` and `writhdeck` not
tried inside a container (they only use the words above).

### No banner after a script (2026-12-19)

The banner (version, logo, hint) is printed by `ok`/`raw-ok` once the
program given on the command line has run, so a script cannot keep it
off by printing alone. The word `banner-off` (`common/io.fs`, in the
layer `lugforth`) sets a flag that `raw-ok` and the POSIX `ok` read.
It can be said by the program, or on the command line with
`lugforth -e banner-off ...` (the `-e` lines run before the banner), and
`lugforth --no-banner file`, `-q` and `LUGFORTH_NO_BANNER=1` call it
first (`autoexec` in `ports/posix/autoboot.fs`, the option itself in
`main.c`). The prompt stays. POSIX only: other ports have their own `ok`.

## The manual built from chapters (2026-12-20)

The manual is no longer one hand-written file. `docs/CHAPTERS` lists
the chapters in the order of the final manual, each a file
`docs/en/NN_NAME.md` (French: `docs/fr/NN_NAME_fr.md`): 01_INTRO,
02_QUICKSTART, 03_LEARN, 04_WORK, 05_REFERENCE (the old `MANUAL.md`, cut
at its four top headings), then 06_CORE, 07_GFX, 08_GFX-web,
09_GFX-words, 10_UI, 11_GL, 12_WORDS (generated by
`tools/words_reference.py`, which also writes `12_WORDS_fr.md` now,
where `make_pdf.sh` and `make_pages.py` each made the French frame on
the fly) and 13_INTERNALS. `docs/en/MANUAL.md` and
`docs/fr/MANUAL_fr.md` are **generated** from them, whole, by
`tools/make_manual.fs` (`lugforth -e include tools/make_manual.fs -e
make-manuals bye`; the same bytes come out under `lugforth-mini` and
`gforth`), with a note at the top that the file is generated. They are
what the disks (Raspberry Pi, EFI, DOS) and the packages carry, so that
a release has the complete manual in one Markdown file; the PDF is
built from the same chapters. `ninja posix` runs `posix_manual_test`,
which builds both again and fails when a committed one differs: edit a
chapter, run the tool, commit both. The PDF now holds `07_GFX` and
`08_GFX-web` too (it left them out before): 116 pages instead of
about 105 in English.
Traps met: a string of `s\"` is cut at 255 characters (the header went
missing without an error: it is written in short pieces); a chapter
missing (`12_WORDS_fr.md` was not made yet) stopped the tool silently
under `-e` until it said which file it could not read.

## YM2149 emulator (examples/music/ym2149) - 2026-12-21

The sister of the YM2612 one, asked for by the maintainer: `ym2149.fs`,
the Yamaha YM2149 (Atari ST) and General Instrument AY-3-8910 (ZX 128,
MSX, CPC) in plain Forth (lugforth, lugforth-mini and gforth, the same
result): three tones, the noise (a 17-bit register), the mixer, the
envelope with its sixteen shapes (32 steps for the YM2149, 16 for the
AY), the levels, an `ay-` interface by registers (`ay!`) and by `ay-note!`,
`ay-vol!`, `ay-mixer!`, `ay-envelope!`. Written from the public
descriptions of the chip, not from the code of another emulator; the
level table comes from a formula (1.5 dB steps), given in the header.
- Tests: `ym2149_tests.fs` and `vgm_ay_tests.fs`, in `make -C examples
  test-ports`. `ym2149_wav.fs` writes `ym2149_demo.wav` (7.7 s): the
  bass and the arpeggio were checked by spectrum (110 and 220 Hz).
  `vgm_ay.fs` plays the AY8910 commands of a VGM file into a WAV.
- NOT verified: the sound against a real chip or a reference emulator,
  the quality by ear, a real VGM file (only one made by the test), the
  noise rate (taken as one shift of the register every 16 periods of
  clock), the levels of the AY-3-8910 (3 dB steps by formula), the web.
- Z80 and `.ay` files (`z80.fs`, `ayf.fs`, 2026-12-22): a Z80 in plain
  Forth (about 500 lines, T-states counted) and a player of ZXAYEMUL
  files (the Spectrum 128 ports FFFD and BFFD; the Amstrad PPI ports
  F4xx and F6xx are written but NOT verified). The check that counts:
  the AY register writes of three Vortex Tracker songs (etendard,
  joy in sadness, ghost in the clearing) equal, frame by frame, the
  registers of the YM files made from the same songs: 0 differences in
  3120, 8320 and 5920 frames. `z80_tests.fs` (45 checks) was
  completed by a one-off comparison with ZEsarUX 8.1 (ZRCP, one random
  instruction per opcode, 2767 vectors: registers, flags, a memory
  window and T-states): it found the wrong BIT n,r flags, now fixed.
  What still differs is understood: reads of the ROM, contended
  memory, X/Y of BIT and LDI (ZEsarUX differs), DD EB. No zexdoc here. The beeper (OUT $FE,
  bit 4) is played: its changes are stamped in T-states, a file whose
  INIT never returns runs as it is, 69888 T-states a frame (3.5 MHz),
  and the test checks a loop of 2649 T-states = 1321 Hz. The memory
  contention of the Spectrum is not modelled. Not done: the Amstrad files (the one on the disk,
  View_To_A_Kill.ay, has a header this player reads wrongly). Traps:
  a `( ... )` comment with `(HL)` inside ends at the first `)`, then
  the rest runs as code; `ym2149.fs` included twice (by ymf.fs and
  ayf.fs) makes a second chip and the first player writes into the
  old one: the includes now test `[undefined]`.
- YM format shown (2026-12-22): `ymf-info` and the Info box print YM2!
  to YM6!. For YM5/YM6 they say the support is incomplete, and guess
  whether the song uses effects (bits that plain songs leave at 0 in
  registers 1 3 6 8 9 10 14 15: a guess, checked on a few files only;
  tigre.ym and silkworm.ym are flagged, aha.ym is not). `.ay` (ZX
  Spectrum, ZXAYEMUL) is not read: each file is a Z80 program, so it
  needs a Z80 emulator, which the repository does not have.
- `ui_ayplayer.fs` (2026-12-22): the player of YM and AY files in one
  `ui` window, renamed from ui_ymplayer.fs (a Next button for the songs
  of an .ay file; Info menu: song info box and About; file selector,
  Play/Pause, Stop, progress bar). Tried under Xvfb with the IUP library
  and the dummy audio driver: loading, time counter, pause; the file
  selector dialog itself was not driven, only its result word. Traps: a
  word named `play` or `stop` is the library's; a file given first
  (`lugforth ymf.fs -e ...`) does not run the `-e` after it, use
  `lugforth -e "include ymf.fs" -e ...`.
- SID and 6502 (`examples/music/sid`, 2026-12-22): `mos6502.fs` (a 6502
  with the documented opcodes, decimal mode, the usual undocumented
  ones, cycles), `sid.fs` (three voices, ADSR, sync, ring, filter),
  `psid.fs` (PSID/RSID player to a WAV, writes stamped in cycles inside
  the frame) and `psid_play.fs` (to the sound card). The 6502 was
  compared with py65 on 1800 random instructions (150 documented
  opcodes: same registers, flags, memory and cycles; py65 is wrong on
  the cycles of DEC abs) and on 400 decimal ADC/SBC. The undocumented
  opcodes are not compared (the VICE monitor shows its registers one
  instruction late: that attempt is dropped). The sound against
  sidplayfp on 14 songs: the loudest pitch of each quarter second is the
  same in 74 to 100 percent of the windows for 10 songs, 39 to 61
  percent for three, one reference unusable; the three interpreters give
  the same WAV byte for byte. Not heard by the maintainer yet. The
  filter cutoff curve and the combined waveforms are guesses; RSID, the
  digis through the volume register and a real 6581 level are not done.
  `psid_pipe.fs`: gforth plays a song through a pipe to aplay (the samples
  equal the WAV's; heard to work with aplay by the maintainer). The
  chip model (6581 or 8580, from the header) only changes the filter cutoff curve. `ui_sidplayer.fs`: the same kind of `ui` window as ui_ayplayer.fs (Open,
  Play/Pause, Stop, Next song, Info), tried under Xvfb with the dummy audio
  driver, not heard. Traps: `rshift` is logical, so a negative filter state exploded (use
  `/`); `last` and `0<=` are not what they seem in lugforth (`last` is
  a kernel word, `0<=` does not exist); a `{ }` list needs as many
  values as names, the missing ones pushed as `0`.
- `ymf_play.fs` (2026-12-22): `ymf-play song.ym` plays a YM file
  straight to the SDL2 audio queue (one 50 Hz frame at a time, 0.1 s
  ahead, mono). Space pauses, another key stops. Tried with
  `SDL_AUDIODRIVER=dummy` in a pty (python pty module: do not name the
  script `pty.py`), not heard. `key?` is true at once when stdin is at
  end of file, so it stops straight away there.
- YM files (`ymf.fs`, `lha.fs`, 2026-12-22): the music files of the
  Atari ST scene, packed with LHA `-lh5-`. `lha.fs` unpacks them in
  plain Forth (canonical Huffman codes read bit by bit, 8 KiB window,
  level 0 header, CRC checked): compared byte for byte with `lhasa` on
  two real files (50 and 130 KB); the repo tests use two archives made
  by a small Python encoder of mine, kept out of the repo (lhasa
  unpacks them too). `ymf-wav` plays YM2! to YM6! into a WAV: a 203 s
  song in 21 s with lugforth. NOT played: the effects of YM5/YM6 (SID,
  sync buzzer, digidrums); not heard by ear against another player. The
  value of `NC` is 510, not 509 (the first try failed on it). SNDH is
  not done: it is a 68000 program, so it needs a 68000 emulator and the
  timers of the ST (a project of its own).
- Traps met: Forth ignores case, so a value `cap` clashed with a constant
  `CAP` (also `flip`, the SDL word, in `gfx_world.fs`); `?dup if` leaves
  nothing when the value is 0 (use `dup if` when the 0 is the answer);
  a `case` default branch must not drop the selector, `endcase` does.

## YM2612 emulator (examples/music/ym2612) - 2026-12-20

Asked by the maintainer to test sound generators later: `ym2612.fs`, a
Yamaha YM2612 (OPN2) in plain Forth (lugforth, lugforth-mini and gforth,
the same result). Six channels of four operators, the eight algorithms,
feedback, detune and multiplier, the envelope (rates, key scaling,
sustain level, SSG-EG), the LFO, timers A and B, CSM, the channel 3 mode
and the DAC, driven through the registers of the chip (`ym!`, `ym2!`)
or by `ym-patch` and `ym-note!`. Written from the public descriptions of
the chip, **not** from the code of another emulator. On the licence:
the file `ymfm_opn.cpp` that the maintainer linked, in Furnace (GPL), is
under BSD 3 clauses (Aaron Giles, 2021): borrowing from it would be
allowed with its notice in `NOTICE`; nothing was borrowed, and only its
header and the first lines were read. The two sine tables come from
their formulas (given in the header). The detune and envelope tables
are the public ones of the chip.
- Tests (`ym2612_tests.fs`, 36 checks, in `make -C examples test-ports`):
  pitch by zero crossings (A3, A4, A5), MUL, DT, TL (24 dB), release,
  attack, pan, every algorithm, feedback, LFO, SSG-EG 9 and 11, timer A,
  DAC. `ym2612_wav.fs` writes `ym2612_demo.wav` (10 s in 1.5 s).
- NOT verified: the sound against a real chip or a reference emulator
  (not bit for bit: the LFO uses documented depths, the SSG-EG is the
  least sure part), the quality by ear (only the pitch, the levels and
  the shape of the envelopes were checked), the 32-bit cells of the web
  (not run there), PAL clock.
- Traps met: `r@` inside a `do` loop is the loop index (an array filler
  crashed); a `)` inside a `( )` comment ends it; the flags of a stereo
  mix need an `else drop`.

### VGM player (examples/music/ym2612/vgm.fs) - 2026-12-20

After the maintainer's request ("could you read VGM files?"): `vgm.fs`
reads a VGM file (version 1.x, not gzipped) and plays it into a WAV file
with `ym2612.fs` and a small SN76489 (`sn76489.fs`, three squares and a
noise: the PSG of the Mega Drive, 4 bits of attenuation, the 16 bit
shift register of the noise), because the files of the Mega Drive use
both. The clocks come from the header, the loop offset is followed
`vgm-loops` times, the PCM data blocks and the `8n` commands feed the
DAC, the commands of other chips are skipped by size. The WAV is at the
rate of the YM2612 (53267 Hz), so no resampling. `wav.fs` is the writer.
- Tried on `garvalf_-_seg_-_temple_of_manasa.vgm` (VGM 1.60, 138 s,
  YM2612 + SN76489): played in 68 s (twice real time, 6 channels), no
  clipping, an even level; how it sounds was NOT judged (only the first
  demo was heard by the maintainer). `vgm_tests.fs` (4 checks, made VGM
  files, pitch counted in the WAV) passes under lugforth, lugforth-mini
  and gforth; it writes to `/tmp/claude/` (`make test-ports` makes it).
- Not done: .vgz (gzip), other chips, real time playback, the GD3 tags.
- The SN76489 is untested against a real chip (pitch only); its level
  against the FM is a guess (peak 1300 against 8191).

### Comparing with an mp3 of the same tune - 2026-12-20

The maintainer gave an mp3 of `temple_of_manasa` made by another
renderer (162 s, with a fade; the VGM is 138 s) and asked for
corrections. What was measured (first 30 s of each, mono, Welch spectrum
in 29 log bands, no alignment: the two waveforms do not correlate, so
the arrangement or the timing differs, or the LFO phases):
- The file uses the YM2612 only (4 writes to the PSG, all silence), no
  PCM, the LFO once (`$22` = 8) with FMS 1 and 2 and AMS 1 on a few
  channels, SSG-EG shape 9 once, pan to the right on some channels.
- Level and shape agree within 3 dB (spread, offset -1.5 dB); mine is
  3 to 5 dB weaker between 1.6 and 7.6 kHz and 2 dB stronger below
  200 Hz. Tried, without a clear gain: modulation twice as deep
  (`ym-mod-shift` 0: spread 3.16 dB against 3.08), more or less feedback
  (worse), the 9 bit DAC and the step round zero (`ym-dac-bits`,
  `ym-ladder`: under 0.5 dB). The defaults are kept.
- The partials of the bass are about 1 percent lower in the mp3
  (87.0 against 87.5 Hz, 172.3 against 172.9): the PAL clock (7600489
  Hz) would give 0.9 percent. The header says NTSC (7670454), so the file
  is played at that clock; `vgm-clock` sets another one.
- So no defect was found that these measurements could show: a
  reference emulator or a recording of the real chip would be needed.
  What stays unverified: the envelope times against the chip, the LFO
  table, the SSG-EG.

## The drone and glitch generator (examples/music/ym2612/ui_glitch.fs) - 2026-12-20

Asked by the maintainer after the VGM player: a small random generator
of drones and glitches with parameters changed from a window (IUP).
`glitch.fs` is the engine, with no window: each voice (channels 1 to 5)
is a random FM patch (algorithm, ratios among 0.5 to 15, modulators as
loud as `gl-bright` says, slow envelopes, an SSG-EG once in ten), at a
root note (`gl-pitch`, 36 to 72) plus an interval, and key on for good.
Every 256 samples, an event happens with a chance of `gl-density`
(0 to about 29 a second): a voice jumps in pitch (`gl-chaos` gives the
range), a modulator level moves, a new algorithm, a new feedback, the
key stutters, garbage in the DT/MUL and AR registers, a pan flip, the
LFO, or a burst of random bytes through the DAC. The pitch wanders
(`gl-drift`: a bounded random walk on the frequency number). The
samples are resampled by linear interpolation from the 53267 Hz of the
chip to the 44100 Hz mono queue of SDL (`audio-queue`).
`ui_glitch.fs` is the window: seven sliders and the buttons Start / Stop,
New drone, Glitch!, Dice, and the menu File > Save 10 s as WAV (the next
ten seconds, rendered at once, silent while it does). Every 20 ms
`ui-after` tops the queue up to 100 ms.
- Tried under Xvfb with xdotool (clicks on the buttons) and
  `SDL_AUDIODRIVER=disk`: 15 s of continuous sound, no underrun after
  the start, peak 19800 of 32767. Rendering costs about a third of real
  time with 4 voices. The WAV save through the file selector, the
  sliders by the mouse, Windows, the web, and the sound by ear: not
  tried. `glitch_tests.fs` (6 checks) passes under lugforth, mini and
  gforth.
- Traps met: after `ui`, `gfx` hides the ui words: write `also gfx`
  then `also forth definitions previous`; a state kept in variables
  (the resampler's) must be reset by the word that starts a sound, or
  the same seed does not give the same sound.

### Missing voices: the key-on register - 2026-12-20

The maintainer heard missing voices and wrong repeats in the VGM
render. The first was a real bug: register `$28` codes the channels
0 1 2 as 0 1 2 and the channels 3 4 5 as 4 5 6, and the code took 3 off
instead of 1, so the channels 4 to 6 keyed the wrong ones. Fixed, with
a test (`t-channels`: each channel sounds and only it). After the fix the
render is 2 dB louder from 70 Hz to 1.6 kHz against the mp3, and 5 to
17 dB louder above 3 kHz (the mp3 is low-passed, the chip's output too,
and none of that is modelled). The repeated parts (loops) are not
explained yet: the file loops at 122.88 s, `vgm-loops` and `vgm-limit`
may differ from the player that made the mp3.

### Drone and glitch voices kept apart - 2026-12-20

The first version of the generator drew every voice the same way, so a
"drone" could have carriers at ratio 15 or an octave up and sound high.
Now the five FM channels are split: `gl-drones` voices (the first
channels; root note 28 to 52 plus 0, 5, 7, 12 or -5; carriers only at
ratios 0.5, 1, 2; modulators free; key on for good; the pitch drifts and a
modulator level breathes) and `gl-glitchers` voices (the last channels;
silent until an event; notes from 52 up; the old ratios). The events
touch the glitch voices only; with none, density does nothing. Each
kind has a volume, made by adding attenuation to the TL of the carriers
(0 to 30 dB, 0 = silent; `gl-volumes` applies it live). The numbers of
voices apply with a new drone (the window does it when a slider moves).
Checked: a drone alone has 99 percent of its energy under 500 Hz for
every seed tried (a test runs 20), the window works under Xvfb with
clicks (disk audio driver: continuous sound while the sliders move).
Not tried by ear.

### Dials, note names, one split of the voices - 2026-12-20

The `ui` library has no dial widget (IUP itself has `IupDial`, but a
new widget would mean the four places of `ui`: lugiup.c, the posix and
web `ui.fs`, Haiku), so `ui_glitch.fs` draws its nine dials on the
canvas: a ring and a blue needle (Bhaskara's sine, 0.2 percent), the
name above, the value below in `ui-print` at scale 2. A drag up or down
turns the dial under the mouse (one pixel, one unit). One dial splits
the five voices: n drones and 5 - n glitch voices, so more of one is
less of the other; the label under the canvas lists the notes of the
drones (`gl-drone-notes-text`, `gl-note-name`; MIDI 60 is C4). The pitch dial
retunes the sounding drones (`gl-retune`); a change of the split makes a
new drone. Tried under Xvfb with xdotool drags (split 3/2 to 5/0, pitch
B1 to F2, sound continuous with the disk audio driver); not by ear.

### The dials as a library - 2026-12-20

The dials of the glitch generator exist as a library,
`examples/utils/ui_dials.fs` (words `dials-init`, `dials-canvas`,
`dials-draw`, `dial@`, `dial!`, `dial-steps!`; the names, the texts and
the action of a change are passed as xts), with `ui_dials_demo.fs` (four
dials) beside it. `ui_glitch.fs` holds a copy of that code: the maintainer
prefers a program that needs only the files of its own folder to
one shared file (no fragmentation), at the price of the repeated code,
so a fix goes in both. Tried under Xvfb: the demo, and drags on the
glitch window.

### 3D dials - 2026-12-20

The dials are shaded in one grey, after a picture the maintainer gave
(a light knob, a short mark near the rim, dashes round it, no colour): a
soft shadow, a thin rim, and twelve discs of `ui-polygon` (40 points,
smooth edges) that shrink towards the top left and get lighter, so the
knob looks lit from above left; a short dark mark shows the value, and 21
dashes round the dial are dark up to the value, light grey after. No
image and no new `ui` word, only `ui-polygon` and `ui-line` (about 110
polygons for the nine dials, redrawn at each mouse move: no lag seen
under Xvfb). The same code is in `ui_dials.fs` and in the copy inside
`ui_glitch.fs`.

### Halebarde: levels 4 and 5 - 2026-12-20

The maintainer beat level 3 easily. `halebarde.fs` now has 5 levels
(`levels`, `strengths` and `long-strengths` have 5 rows; the long
tables gained two columns). Widening level 3 (beam 48 to 96, more turns
kept) did not help (level 4 8 of 20 and level 5 4 of 10 against level 3),
so the levels 4 and 5 look deeper: after each of its best turns and the
k2 best replies, `deeper` (new) runs a beam of its own next turn and the
reply is judged by that (a third ply); `bank-best` became `best-bank`,
a pointer, so that the kept turns of the two plies sit in two banks. Level 4:
beam 24, keep 8, reply 6 wide, 3 replies, my turn 6 wide; level 5: 24,
12, 8, 5, 10. Measured with `halebarde_selfplay.fs`, 10 games each colour,
rule 2: 4 against 3: 12 of 20 (+1 draw); 5 against 4: 12 of 20. About 11
points of uncertainty: "a little better". A turn costs a few seconds
(level 5 about 0.8 s a turn in self play on the dev PC). The menu Level has
five lines a side (ticks 24 to 27), the keys 1 to 5 set both sides, the
preferences accept 1 to 5; `halebarde_tests.fs` 96 checks. Not measured
against a human; not tried on the web or with SDL2 (`gfx_halebarde.fs`
shares the menus).

### Halebarde with SDL2: a name clash - 2026-12-20

`gfx_halebarde.fs` opened a window of 1 by 1 pixel (black screen), on Linux
and on PureDarwin. Since 2026-12-19 `sdl2.fs` defines `win-w` and `win-h`
(the size of the window with the global zoom), and the file's own
constants of the same names (1092 and 462), searched after `gfx`, lost:
`screen` got 0 by 0. They are now `hb-win-w` and `hb-win-h`. Also the
SDL2 menu holds 64 items (`#items-max`; the levels 4 and 5 made 4 more).
`make -C examples smoke` only loads the file, so it did not see it: a
window of 1 pixel is a case to check with Xvfb and `xdotool getwindowgeometry`.

### The crescent (examples/graphics/spin_illusion/gl_crescent.fs) - 2026-12-20

After a still image from the maintainer: a speckled crescent with a
violet glow, faint lines across. Read as one orange-segment of the unit
ball between two meridians (longitude 0 to 1.35 rad): seen from the side
its inner edge is a half ellipse, its outer edge a half circle, the tips
are the poles, and the lines across are parallels. 45000 points drawn
uniformly on the strip (y uniform, longitude uniform: the area on a
sphere is uniform in y); the edges are two polylines of 80 segments in
three widths of violet, plus 7 faint parallels. Same keys and code as
the bowl. Seen under Xvfb (Mesa): screenshots at two angles looked like
the picture (even the crossing of the edges at a tip), no error. This is
a guess from one picture; a real GPU, the way it flips for an eye and the
web build not tried. Trap: `span` and `height` are existing words
(`span` is standard), so the constants are `arc-span` and `level-y`.

Crescent, second pass (2026-12-20): the strip was too round for the
maintainer, so the depth (z) is multiplied by `flat` (0.55), edges and
dots alike: a flattened ellipsoid. A push against the spin now stops it
at zero first (`push`), and Space stops, then starts the other way
(`resume`). Checked under Xvfb with xdotool (a held key): Space freezes
the picture, Right starts it again.

Crescent, third pass (2026-12-20): not a piece of a sphere, and not a
bent leaf either: the picture is a flat crescent plate (a lune of two
half ellipses, tips at y = -1 and 1) turned round its vertical middle,
so it passes edge-on (a line) and comes back mirrored. Centre line
`bend * env`, half width `wide * env`, `env = sqrt(1 - y y)`; dots are
kept with probability `env` (uniform on the plate), 45000 of them, edges
and 7 ribs as before. The sphere and cylinder versions (the earlier
passes) are gone. Seen under Xvfb at several angles, like the picture.

Crescent, fourth pass (2026-12-20): the maintainer wanted the first
version (the lune of a sphere) but with a flat surface: "everything that
moves is the outside". So the 45000 dots are fixed points of the unit
disc, never moved, and the vertex shader keeps a dot only where the
strip is: at height y, x between the extremes of `r cos(a)`, `a` from
`spin` to `spin + span` (`r = sqrt(1 - y y)`; the rim `+-r` counts when
the range holds a multiple of pi). The outline is still the two
meridians, plus the rim half circle when it is an edge (`silhouette`).
No tilt any more (Up and Down removed): the flat dots would not follow.
A `||` inside an `r|` shader ends the string: write it with a boolean.
Seen under Xvfb at six angles; the earlier flat, bent and cylinder
versions are gone.

Crescent, fifth pass (2026-12-21): the maintainer drew the shape, a flat
eye (lens of two arcs), "wrapped on a sphere, the shape stays flat". So
the eye is mapped on the unit ball: latitude phi in +-1.30 rad, longitude
`t * half-lon * (1 - (phi / lat-max)^2)` for t across from -1 to 1 (half
width 0.65 rad in the middle, 0 at the tips). 45000 dots, kept with the
probability `cos(phi) * share` (uniform on the ball); edges, 7 ribs, the
tilt, the stop at zero and Space as before. At spin 0 the eye is on the
right rim of the ball: a crescent; elsewhere a lens or a leaf. Seen under
Xvfb at six angles. The earlier four passes (lune, plate, fixed dots,
flat) are gone.

Crescent, sixth pass (2026-12-21): "two points joined on the edges must
make a line, not an arc of a circle". The two edges stay on the ball
(longitude +-half width), but the surface between them is ruled by
straight chords: the point t is `(cos(phi) cos(L), sin(phi), t cos(phi)
sin(L))`, L the half width at phi, so a rib is a straight line. Dots
kept with the probability `cos(phi) sin(L) / sin(half-lon)` (the length
of the chord). Seen under Xvfb at 8 angles: crescents at the rims,
leaves elsewhere, as before.

Crescent, seventh pass (2026-12-21): the profile must be a regular arc
of a circle. The strip is now defined by its side view: at height y
(-1 to 1) the x is a circle arc of radius 1.17 through the tips
(bulging left, centred on the axis), the half depth is `0.5 (1 - y y)`
and across it is the straight rib; edge on (spin 0) it is the arc, face
on an eye. Dots kept with probability `1 - y y`. Also: the start speed
is 0.3 rad/s (was 0.9), the steps are 0.05 rad/s (hundredths, was 0.2),
the tilt starts at 8 degrees, and a drag with the left button turns
(dx * 0.01 rad, right = the near face goes right) and tilts (dy / 2
degrees) by hand; the spin waits while the button is held. Checked under
Xvfb with xdotool: the picture is still while held.

Crescent, eighth pass (2026-12-21): "make the half moon stronger, look at
the drawing": the side arc is deeper than a half circle. It is now the
unit circle over the angle +-`arc-half` (2.0 rad, 115 degrees), the place
`u` along the strip being the angle (so the dots, kept with `1 - u u`,
are uniform on the arc); the tips curl round, as in the drawing. Ribs a
little brighter. `arc-r` is gone. Seen under Xvfb at 8 angles; the
shapes look like the drawing at the same angles.

Crescent, ninth pass (2026-12-21): a bar at the top of the window, with -
and + buttons for the arc (5 degrees, 30 to 175), the width (5 percent,
5 to 150) and the speed (0.05 rad/s). `arc-half`, `half-depth` and `sag`
are now words over two fvariables. The dots no longer hold the 3D place:
they hold (u, t) and the vertex shader builds the point from the
`shape` uniform (arc and depth), so a change reshapes the 45000 dots at
once. The bar is drawn with the batch of triangles (`ui-box`) and
`tiny_font.fs` (`tiny-box` set to `ui-box`); a press on the bar repeats
after 0.4 s, every 0.09 s (`ticks`; `ms-ticks` does not exist here), and
does not start a drag. Checked under Xvfb with xdotool clicks: ARC went
115 to 130 in three clicks, the held SPEED button repeated.

Crescent on the web (2026-12-21): page `gl_crescent.html` (WebGL 2),
same `.fs` as on Linux, in `ports/web/BUILD`, `tools/make_pages.py`,
`pages.yml` and the demo list. The web `opengl` words lack
`glBufferData`, `glDrawArrays` (points), `glEnable`/`glDisable` and
`gl-desktop`, and keep the depth test on, so the file was changed for
both: each batch of triangles is a buffer of its own (`gl-buffer`, then
`gl-delete-buffer`); each batch is a little nearer than the last
(`size` z, 0.0003 a step, the dots at 0.99) instead of switching the
depth test off; the dots are squares of two triangles made by the vertex
shader from `gl_VertexID` (an integer hash gives u, t, the shade and the
rejection with probability `1 - u u`; 68000 candidates, about 45000
kept), so there is no array of dots (an array of 6 corners each, 3 MB in
the dictionary, broke the web build in a way that depended on the size
of the code). Trap: after the buffer of a batch is deleted, the enabled
attribute 0 has no buffer and WebGL refuses every draw ("no buffer is
bound to enabled attribute"): the dots bind a small `dummy` buffer
first. Tested in headless Chrome (SwiftShader): the picture, and clicks
over CDP (ARC 115 to 130, WIDTH 50 to 45).

Crescent, a window of any shape (2026-12-21): on the web the canvas was
a fixed 800 by 600 picture shrunk to the width, small on a phone held
upright. `gl_crescent.html` now sets the size of the canvas (and
`S.w`, `S.h`, then `S.layout()`) to the window, one drawing pixel for
each screen pixel (240 to 1600), at once and at each `resize`; the
file only reads `gl-size` at each frame. Under 700 pixels wide the bar
has two rows (labels above, buttons below, three columns of a third of
the width), `bar-h` and `btn-y` are words, and the crescent is centred
under the bar. On Linux the window already followed its size; the narrow
bar is the same there. Headless Chrome at 390 by 800 and 1000 by 600,
with a click on ARC + in the narrow bar (115 to 120). A `)` inside a
`( ... )` comment again ended it ("bar NOT FOUND").

### ui: frames, radio buttons, tabs, spin, progress, switch, tree, table - 2026-12-21

Twenty words added to the `ui` layer, asked for to port the "Sample"
window of iup-go (`examples/utils/ui_widgets.fs`): `ui-frame[`,
`ui-radio[` and `ui-option`, `ui-tabs[` and `ui-tab[`, `ui-spin` and
`ui-spin-range!`, `ui-progress`, `ui-switch`, `ui-tree` and
`ui-tree-add`, `ui-table`, `ui-table-add` and `ui-table-cell!`,
`ui-label-colour!`, `ui-bold!` (with the closing words). Done in
`ports/iup/lugiup.c` with `ports/posix/ui.fs`, and in `ports/web/ui.fs`.
Also in `ports/haiku/lughaiku.cpp` (BBox, BRadioButton, BTabView,
BSpinner and BColumnListView from the private headers, BStatusBar,
BOutlineListView): the 17 tests of `make -C ports/haiku test` pass on
the RenkuOS VM and `ui_widgets.fs` was seen there. Differences: the
switch is a check box with no text; a tree line shows its own arrow
(the folder flag is ignored); the slider is small in a frame. The
Makefile of ports/haiku now has `-I` for the private headers of the
interface kit and `-lshared -lcolumnlistview` (static libraries of the
system, as the IUP build). IUP makes a radio button by its parent, Haiku
by its class: `ui-option` is its own function (`lug_option`, the same as
`lug_check` in IUP). As IUP, the first radio button of a group, the first
line of a tree and the first row of a table are chosen at first, and
`ui-last` after `]ui-frame` or `]ui-tabs` is the frame or the tabs
(`wrapper` in lughaiku.cpp).

What was found on the way:

* iup-go has a real `IupTable` (core and a driver on every platform):
  no IupMatrix needed. The tree is `IupTree` with `ADDROOT=NO`.
* IUP adds the nodes of a tree only once it is mapped. `lug_tree_add`
  keeps the lines of a window not shown yet and makes them in `lug_show`
  (`IupMap`, then the lines); shown, it makes them at once. A line is
  added as a child of the line before when deeper, else inserted after
  the last line of its depth (`LASTADDNODE` gives the number to keep).
* A frame, a radio group and a tab wrap an empty column that goes on the
  stack of boxes, so `]ui-frame`, `]ui-radio` and `]ui-tab` are all
  `lug_end`. `ui-option` is the same C function as `ui-check` (IUP
  decides by the parent). On the web the tabs keep a stack of their own
  (`]ui-tabs` pops it, `]ui-tab` pops the page).
* `ui-value@` on a tree, tabs or table gives the line, page or row from
  1; the table row is read from `FOCUSCELL` ("line:column").
* The web file `ports/web/ui.fs` is one `r|` string: not a single `|`
  in the JavaScript, so `||` becomes `!(a && b)`. A property named
  `U.frame` already existed (the frame of the canvas): the new one is
  `U.titledFrame`.
* Tests: `ports/iup/tests.fs` (`test-more`, with the window shown, since
  the tree lines are made there); the web page checked in headless
  Chrome by clicking a tab, a tree line, a table row, the switch and a
  radio button.
* Forth, in the example: a word with seven `{ locals }` called from a
  nested `do` loop threw -9 (not found why: the same word outside a loop
  was fine); the pixels are written with plain stack words instead.
  `r@` in a loop is the loop index.

A missing shared library no longer ends a load with only "Error
including": `shared-library` (ports/posix/posix.fs) prints the name of
the library, and for libSDL2... the Debian packages to install.

Splitter (2026-12-21): `ui-split[` and `]ui-split` put a draggable bar
between two boxes (IUP `IupSplit`, a `BSplitView` on Haiku, a flex row with
a bar in the web build). Used by `ui_reversi.fs` between the board and the
panel. Tested on IUP (Xvfb, a drag moves the bar) and in headless Chrome;
the Haiku build compiles and passes `make -C ports/haiku test`, but the
drag itself was not seen there. In IUP the position is `VALUE` in
thousandths.

- `ui` under gforth (2026-12-23, `ports/gforth/ui.fs`): the window words
  of `ports/posix/ui.fs` over `liblugiup.so`, called through gforth's
  libcc (gforth 1.0.2, gcc at run time; the library is found by an
  rpath given to libcc: without it the bridge cannot find it).
  `ui_tests.fs` (a part of the IUP tests: text, values, presses,
  `ui-run`, `ui-after`, drawing) passes under Xvfb. `audio_pipe.fs` gives
  `audio-queue` and the others through a pipe to aplay (the queue is
  worked out from the clock), and `examples/music/sid/ui_sidplayer.fs`
  runs under gforth with it: window and counter seen under Xvfb, the
  samples paced in real time; not heard through a real aplay.
  Not tested: widgets beyond the tests, the other players.

- A general layer for gforth (2026-12-23, `ports/gforth/lugforth.fs`):
  `gforth ports/gforth/lugforth.fs program.fs` runs many lugforth programs
  under gforth 1.0.2. It gives the C calls by name (`z" name" n sysfunc`,
  `shared-library`, through one libcc bridge of up to 6 integer arguments:
  `snprintf` works too), `z"`, the multi-line `r| r" r~`, the vocabularies
  (`posix`, `internals`...), `rand-seed`/`random` (same sequence),
  `defined?`, `ms-ticks` and a few more. `ui` loads `ports/gforth/ui.fs`,
  `gfx` loads `ports/posix/sdl2.fs` itself (its text is evaluated as is)
  after `common/flood.fs`, and `gfx-image gfx-sound gfx-font` the other
  SDL2 files. Tests: `make -C ports/gforth test`.
  The source is in parts (2026.12.23.6): `lugforth.fs` reads `base.fs`
  (no C, gforth 0.7.9 is enough), `ccall.fs` (the libcc bridge) or,
  without gcc or with `LUGFORTH_NO_CC` set, `nocc.fs` (the few C calls
  of the editors, said in gforth), then `redefine.fs` (`to`, `if`...
  outside a definition, `>name`, `read-dir`, `key`, `terminate`);
  `compat.fs`, the layer of `writhdeck-gforth.fs`, is merged into it.
  `tools/pack_gforth.fs` (ANS Forth: lugforth, lugforth-mini, gforth give
  the same bytes) makes `out/gforth/lugforth-gforth.fs`, one file to give
  away (`make -C ports/gforth one`; attached to the release): the parts in
  the place of their `lug-include` line, then `ui.fs`, the SDL2 files,
  `lib/sdl2_abc.fs` and `audio_pipe.fs` as sections after a
  `lug-skip-rest` line. `lug-load` copies a section to a file of
  `$TMPDIR` (or `/tmp`), includes it and deletes it. A trap: reading the
  section straight from the one file with `include-file` went wrong as
  soon as libcc ran gcc inside it (`ui.fs`): the reading went on past
  the end of the section. The likely cause, not checked: child processes
  share the offset of the file. Copied alone into another folder, with
  `liblugiup.so` beside it (`ui` looks there too), it passes the tests
  of the layer and of `ui`.
  A trap: a personal startup file of gforth may leave its own wordlist as
  the current one, so `vocabulary posix` went there and `forth also posix`
  failed: the files start with `forth-wordlist set-current`.
  Tried headless (SDL_VIDEODRIVER=dummy for gfx, Xvfb for ui), 8 to 12
  seconds each, "runs" meaning the main loop is reached with no error
  (no click, no key, nothing seen for most): the `ui_*.fs` programs, 16 of
  17 run (`ui_dials.fs` is a library, not counted; `ui_desktop.fs` gets to
  its line 849 and stops on the line editor of lugforth, `le-place`), the
  `gfx_*.fs` programs, 30 of 39 run (two of the others are sprite data
  files, not programs), and the 29 tests of `make -C examples test-ports`
  all pass. The rest stop on the abc and soundfont files (`abc-parser`,
  `dump-file`: `gfx_roguelike`, `gfx_pianoroll`), `assert` of
  `common/testing.fs` (`gfx_fm_tests`), `edit-sprites` and the cloth demo
  (its floats). The layer also gives `if do ?do begin case` outside a
  definition (a `:noname` compiled up to the matching `then loop` ...,
  then run: a parsing word inside one, `char`, parses when it runs, so
  write `[char]`), the `>name ( xt -- a n )` and `read-dir ( dh -- a n )`
  of lugforth, `key` and `terminate` as defers, `info`.
  `to` on `wave` and `beep-volume` (settings made with
  `create ... does> !`) works through a `to` of the layer that leaves the
  values and the locals to gforth's; `argc`, `argv` and `option?` count as
  in lugforth (0 the interpreter, 1 the program, then its arguments). Not done: anything that
  needs the dictionary of lugforth (`see`, layers, `lib-needs`), floating
  arguments of C calls, and the other files of `common/` as the boot reads
  them.

## Launcher of the examples and their bundle (2026-12-30)

`examples/main.fs` is a two level menu in the terminal (no SDL2 nor ui
library needed to show it) of the programs of `examples/catalogue.txt`.
Each one runs in a lugforth of its own (`system`, the running binary),
because many end with `bye` and their names would collide.
`tools/make_examples_lug.sh` (sh: it needs `zip` and git) makes
`out/lugforth.lug` from the files of `examples/` that git tracks or does
not ignore, with `main.fs` at its root, and fails when the catalogue
names a missing file. Since 2027.01.01.7 `ninja` runs it each time
(target `lug`, in `ports/posix/BUILD`, left out when `zip`, git or `.git`
is missing).
Until 2027.01.01.8 Haiku and macOS always got the terminal menu:
`on-haiku?` and `on-mac?` are in the `posix` vocabulary, which `main.fs`
did not search (checked in the window on RenkuOS; macOS untried).
In `lugforth --gui` the Examples title of the menu bar opens this menu
in a process of its own (2027.01.01.10, `ex-open` in `sdl2_console.fs`)
when the examples folder holds it or `lugforth.lug` lies beside the
binary; else it drops down the list of the files, as before. Clicked
under Xvfb and wine; on Haiku only the window was seen.
`LUGFORTH_LAUNCHER_LIST=1` prints the command of each entry instead of
the menu (lines end in CR LF): that list was used to run every entry from
the bundle, from a folder outside the tree, under Xvfb.

SDL opens real files only, so `try-image` (`ports/posix/sdl2_image.fs`,
under `load-image`), when `IMG_LoadTexture` gives nothing, reads the name
with the file words (which also read inside a `.lug`) and decodes it from
memory: `SDL_RWFromMem`, `IMG_LoadTexture_RW` (2026.12.30.13, test
`test-image-lug` of `sdl2_media_tests.fs`, run by hand). The roguelike
gives the path beside its own file. Sounds and soundfonts still need real
files. A program that writes beside itself writes into the `.lug`; one
that writes in the current folder writes there as usual. The release
v2026.12.30.7 has no such fallback: its roguelike finds no tiles in a
bundle made after it.

With a bare `lugforth` binary and the bundle alone: games, lessons and
console programs run; those that load a library (OpenGL, ABC music: the
3D programs, the roguelike, the random tunes) stop with "no X.fs in
lib/" (use `lugforth-full`, or put `lugforth-lib.zip` beside it); the
native windows need `liblugiup.so`.

Left out of the catalogue: tests (except `bezier_test.fs` and
`gfx_mouse_test.fs`, which are demos), libraries, tools that need a file
of yours (uxncli, uxntal, txt2tags, the YM, VGM and SID players of the
terminal), forth2c (needs cc), `make_gfx_tiles.fs`, `gfx_landscape.fs`
(writes files, needs ImageMagick), the other boards (Pico, ESP32, bare
metal, Termux, web) and the network samples. `boxes.fs`,
`heart_graph.fs`, `min_grf.fs`, `bezier_test.fs` and `heart_game.fs` (the
old `graphics` words) show only a white square under Xvfb;
`heart_game.fs` works on a real screen (the maintainer), the four others
are listed on that ground. The Varvara boot ROM shows a black window
under Xvfb, so the launcher starts it with `breakout.rom` and `xo5.rom`.
Not tried: macOS, Haiku, Termux, sound. Windows (2026.12.31.1): the
menu works, `ports/windows/windows_launch.fs` giving `system` (msvcrt,
so `cmd.exe`), `lib-env`, `lib-exe-dir` and `lib-self`; `main.fs` then
quotes with `"`, adds the pair of quotes `cmd /c` takes away, and writes
the paths of a `-e` with `r|`, with no quote inside. Under wine: a lesson, `gfx_snake`, chess and Halebarde run that way, as does
`--gui` with a `.lug`; the SDL2 DLLs and
`lib/` are beside `lugforth.exe` (`lib/` is found from any current
folder). Every
entry of the catalogue was then started from the `.lug`, 9 seconds each
(start only: not played, not looked at, no sound): 109 of 117 start (a
pass made just before `lib/` was looked for beside the binary). The 8
others fail the same once unzipped: the roguelike (`gfx-image`), the
TIC-80 demo (`mset`), the random tunes (error in `tune-load`), the piano
roll and the FM keyboard (their Linux libraries), and `filer.fs`,
`desktop.fs`, `ui_filer.fs` (calls of the C library in `filer_ops.fs`).
The `ui` programs need the `liblugiup.dll` of the same sources.

In the SDL console (2026.12.30.14): the entry "Lugforth in its own
window" (kind `gui`) opens `lugforth --gui`. `lugforth --gui x.lug` runs
its `main.fs` (it used to read the zip as source, and left two numbers on
the stack after any load error). The menu itself works in that window;
there, a terminal program opens in a console window of its own, except
those with start words or an argument, which `--gui` cannot take: the
menu says to start them from a terminal. The menu's window does not answer
while a program runs. Tried under Xvfb without a window manager (focus had
to be given back by hand after a child window closed).

The release workflow (job `release`) makes
`lugforth.lug` with that script and attaches it (2026.12.31.1; before
that name, `lugforth-VERSION-examples.lug`).

### SDL menu and list editor (2026.12.31.3)

`main.fs` tries `menu_gfx.fs` (under `catch`), then the terminal menu:
no `DISPLAY`/`WAYLAND_DISPLAY` on Linux, no SDL2, or a driver that shows
nothing (SDL takes `offscreen` when the X server does not answer, and
the menu would wait unseen). It draws with `graphics/small_font.fs` (no
SDL_ttf; capitals only) and closes its window while a program runs.
`catalogue.fs` reads and rewrites `catalogue.txt` (a line off is
`#kind|...`; the other bytes are kept); `catalogue_edit.fs` is the
terminal front. Removing deletes, inside a `.lug` only, the files of the
entry (fields 2 and 5) that no other entry and no non-comment line of
another source names (`*_tests.fs` not counted); what they `include` is
left. Tried by hand on Linux (Xvfb) and under wine. Not tried: macOS,
Haiku, a real Windows, a tty.

### A container with the binary's name (2026.12.31.1)

`ports/posix/autoboot.fs` (`own-lug-check`, first thing of `autoexec`, on
the three POSIX boots that have `lib-exe-dir` and on Windows): when
`NAME.lug` is beside the binary `NAME` (`NAME.exe`), it is inserted in
`argv` as the first argument (the second after `--gui`), so that programs
find their arguments where they are with `lugforth NAME.lug`. Not when
the argument is `-e` or contains `NAME.lug` (a program starting itself
again with a path inside the container, as the launcher does), nor, for
the name `lugforth`, when there is any argument. `--no-lug` is taken out
of `argv` and loads nothing: the launcher's "Lugforth in its own window"
passes it. Tests: `ports/posix/lug_tests.fs`; Windows tried by hand under
wine.

Since 2026.12.31.2 `lib-needs` (and the loaders of Windows) also look in
`lib/` inside the container of the program started (`vfs-prog$`, set by
`prog-lug!` in `autoboot.fs` from `x.lug` or `x.lug/prog.fs`, made a
whole path), after the folders of the system. Not for a program started
with `-e`. The DLLs stay outside: Windows loads them from real files.

## Hnefatafl (examples/games/hnefatafl) - 2026.12.31.26

11x11, the rules of Fetlar, written from scratch: `hnefatafl.fs` (engine,
standard Forth), `hnefatafl_play.fs`, `gfx_hnefatafl.fs`,
`gl_hnefatafl.fs` (the solids of `gl_chess.fs`, copied under `tf3-`),
`hnefatafl_tests.fs` (57, in `make -C examples test-ports`). In the
launcher's catalogue. perft of the start: 116, then 6788. First move after
20 half moves: 0.1 s at level 3, 1.7 s at level 4, 15 s at level 5.
(2026.12.31.27): `hnefatafl_rules.fs` (the rules, one text for the four
front ends, key `r`), `hnefatafl_console.fs`, `ui_hnefatafl.fs`; in 3D the
men are blocks of wood with round corners and a domed top, the king a
bigger one, with two bands of gold crossed over its dome like the top of a
helmet (.28), and the 3D text is in the 5x7 letters of `small_font.fs`.
71 tests. (.29): the king has a dark cross on the top of its dome only;
`gl_chess.fs` and `gl_hnefatafl.fs` keep the shape of their picture in any
window (`ch3-fitting`, `tf3-fitting`, as `ur3-fitting`); the chess text
is in the letters of `small_font.fs` too.
(.30 to .36): a wide frame on the 3D board of Hnefatafl (`tf3-ornaments`):
round each corner a plait of four black edged ribbons with closed ends,
mitred at the corner (a billiard path, `tf3-ribbon-at`); in the middle of
each side a plate of wood, straight in plan, its top edges bevelled.
On the web (.37): `hnefatafl.html`, `gl_hnefatafl.html` and `terminal.html`
with `?run=` for the console and the `ui` window; the frame of the 3D board
is its own buffer on the card (`tf3-frame-mesh`), and one buffer of corners
serves every mesh: a browser gives Forth 4 MB in all. The black pieces shine (a glint and a pale edge, the shader
`tf3-program` of the game; a normal twice as long marks a polished corner)
(.35).
Not done: web pages, the exit forts of Copenhagen. Tried under Xvfb only.

### lug-turnkey (2026.12.31.39)

`lug-turnkey program.fs name [files] [--bin]` (`lib/turnkey.fs`, a stub
in `ports/posix/lib_stubs.fs`) packs a program into `name.lug`. It
reads the sources, it does not run them; both branches of an `[if]` are
read. The entries keep their places below the common folder of the
project files, the files of `lib/` go in `lib/`, a generated `main.fs`
starts the program and `turnkey.txt` lists what went in. An existing
`name.lug` without `turnkey.txt` is not replaced; `--bin` does not
overwrite a file that is not an ELF or Mach-O program.

For the data, `common/vfs.fs` has `vfs-data-in`: a file opened `r/o`
by a relative name that the disk does not have is looked for in the
folders of the container named with it, two at most: the folder of the
program and, when data was found or given from the current folder, that
one (the common folder then covers it). None unless the generated
`main.fs` names them, so other containers behave as before. Writes go to
the disk. A library found only in a zip (`lugforth-lib.zip`,
lugforth-full) is copied into `lib/` too. Two files that would take the
same name in the container stop the command; a program named `main.fs`
becomes `lug-app.fs`.

Tested on Linux: `ports/posix/lug_tests.fs` (include from `../`, a data
file, the renamed binary, sources removed), by hand with `lib-needs`, a
relative `.lug` name and Ur 3D and the roguelike under Xvfb. Not
tested: macOS; not for Windows yet (the stub is POSIX only). Sounds and
fonts are read by C and are only warned about.

### icon.png, the picture of a container (2026.12.31.42)

A PNG named `icon.png` at the root of a `.lug` or `.zip`. Read by
`examples/utils/filer.fs` (selected archive, through `try-image`, not
`load-image`, which would fall back to an `icon.png` of the current
folder), by `ports/web/play.html`, written by `lug-turnkey` (`--icon`,
else beside the program) and by `tools/make_examples_lug.sh` (the
logo). Not read by `ui_filer.fs`, by the windows of the programs
(`SDL_SetWindowIcon` is not bound) nor by desktop file managers (that
takes a `.lug` MIME type and a thumbnailer).

### Hnefatafl on a phone (2026.12.31.43)

`gfx_hnefatafl.fs`: the panel can go under the board (`p`, or the
options menu), and `hnefatafl.html` starts it so on a window taller than
wide; new, sides and players ask twice while a game is under way.
`gl_hnefatafl.fs`: zoom of the board alone (100 to 250 %) by the `-` `+`
buttons, keys and wheel; on a tall window a 540 x 960 drawing, zoom 145,
letters at the top. Tested in headless Chrome at 390 x 780 (turn the
browser cache off), not on a phone. The 3D page still has no touch
buttons for new, undo or rules.

### Options menu of the board games (2027.01.01.7)

`examples/games/board_menu.fs`, included after `gfx` by the window
version of chess, draughts, reversi, QARANTA, hexxataxx, Mortelle and
Hnefatafl: window and panel layout (`bm-layout`, `w`, `h`, `panel-x`),
buttons NEW, UNDO, OPTIONS, the menu, the second press before a game
under way is lost, the shared keys and `just`. A game gives the words
listed at the head of the file, and `bm-extras` settings of its own.
Ur keeps its panel of text lines and has its own menu in its colours
(`menu-open` in `gfx_ur.fs`). Halebarde is untouched: it has menus
already. A web page defines `board-tall?` (Ur: `ur-tall?`) to start
upright. Traps: a window opened anew under a held key never sees the
release (`bm-released`); a menu item that shows a page must not leave the
screen marked drawn. Checked by screenshots under Xvfb and in headless
Chrome at 390 x 780, not on a phone.

### The editor with tabs, ui_edit.fs (2027.01.01.7)

`examples/utils/ui_edit.fs`, only `ui` words, the library untouched:
one `ui-code` box, tabs made of 8 buttons, the stars by a timer that
compares the text with the one on the disk. Traps met: `ui-onchange` does
not reach `ui-code` (`ui-last` is its row); `ui-visible!` asked again on a
shown button lays the window out and the box loses the focus; a file is
refused when the box does not give it back byte for byte.
Word wrap: `ui-code-wrap!` (IUP, web, gforth; Haiku keeps its lines),
set on the GTK or Windows box itself once it is shown.
Tests: `ui_edit_tests.fs` (in `make -C ports/iup test`), 28 checks; typing,
the Ctrl keys and the question on close driven by xdotool under Xvfb.
Not tried: Haiku, web, Windows, the close box of a window manager, dark
mode. Missing in the `ui` words for a SciTE: tabs made and closed at run
time, reading and placing the cursor (search, line number), colours of
other languages, undo.

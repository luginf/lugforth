# Ideas, open questions and other Forths

Decisions pending and things not done. Part of
[README.md](../../../README.md). The to-do list of the editors is in
[FEATURES.md](FEATURES.md).

## Control structures outside a definition - done 2026-10-23

`common/interpret_control.fs` (tests in `interpret_control_tests.fs`)
implements option 3 below: a recognizer (`rec-ctl`, first in `RECSTACK`)
catches `if begin do ?do for case aft ahead` in interpret state, opens a
`:noname`, compiles every word up to the matching
`then until again repeat loop +loop next endcase` (depth counted from a
table of deltas), runs it, then reclaims it (kept if the structure
allotted data). Loaded by the posix, web, efi, rpi and windows boots;
NOT by esp32, pico, pico-ice, gba (not built here). Known limit: a
compile error inside the structure leaves the interpreter in compile
state until `[`, as for any definition; the next opener restarts
cleanly.

The standard leaves interpretation semantics of these words undefined.
gforth makes them compile-only (error) and offers
`[DO] [?DO] [LOOP] [BEGIN] [UNTIL]...` brackets instead (point 2). Other
options considered:

1. Error only (`-14 throw`). 2. Bracket loops that re-read the
   source. 3. Temporary anonymous definition (chosen).
4. Quotations (RetroForth, Factor).

## Ideas left, after DurexForth (to decide later)

DurexForth (https://github.com/jkotlinski/durexforth, C64; manual
https://jkotlinski.github.io/durexforth/, read 2026-10-20; MIT license,
checked 2026-12-09, see [C64.md](C64.md)) suggests, for `graphic`
and `play`:
- drawing: `pen` in inverse (XOR) mode. Done 2026-11-06: `paint
  ( x y -- )` flood fill (common/flood.fs, the web in JavaScript),
  `lineto ( x y -- )` the line from the last point; `plot` was already
  an alias of `dot`, and `peek` is our `pixel@`;
- turtle: done 2026-11-06 in examples/graphics/gfx_turtle.fs, `back`,
  `turtle@` / `turtle!` (the state saved and restored exactly, `tree`
  uses them), `moveto ( x y deg -- )`;
- sound: SID-like `voice! note! cutoff! filter!` (the ADSR envelope,
  `adsr`, and the voices of `play`, separated by commas, are done since
  7.0.11.11);
- the other settings (`zoom`, `width`, `height`, `key-hold`) are still
  values with `to`, unlike `color`, `wave`, `beep-volume`.

## Other projects to credit or borrow from

Check a project online before naming it in the README ("Inspiration"),
NOTICE or a list of ideas. Bifurcan, once suggested as a Forth for Uxn,
is a Tal program (a clock), not a Forth.

Other r3forth candidates: bdash (Boulder Dash, own sprites needed),
sokoban (levels of unclear license), term demos (fire, matrix, torus),
util/penner.r3 easing, lib/sdl2poly.r3 polygon fill. From eForth
Windows: more inference examples (`INFERENCE/docs/*.odt`),
`3Dmodelisation` / `dumpTool` extras, other upstream projects (lotto,
6809, flog, BMP, HTTP).

## Other Forths, for comparison (not part of this repo)

- gforth 0.7.9 bundles no SDL. Bindings exist:
  `JeremiahCheatham/Gforth-SDL2-Bindings` (52 files, SDL2 + image +
  mixer + ttf, raw API, event enums suffixed `_ENUM`),
  `foggynight/gforth-sdl2` (SWIG generated, copy in
  `garvalf/forth-is-fun` `gforth/lib` with only SDL, events, render,
  scancode, timer, video, plus a small `sdl_init.fth` helper and the
  `forthtoise.fth` turtle), and the `magnoquill-gforth.fth` cart.
- They use `c-library` (C compiled at load time, needs gcc +
  libsdl2-dev; floats and structs possible) and are 1:1 with the C API;
  gforth needs case-sensitive wordlists (`table >order`) to avoid the
  same `SDL_Quit`/`SDL_QUIT` clash. This branch uses `dlopen` (only the
  `.so` is needed), has a high level vocabulary, and is the only one
  that also runs in a browser.



## Ports to retro platforms (analysis of 2026-10-29)

Made by reading the repository, nothing was compiled. What matters: a
32-bit C compiler for the target, enough RAM, the byte order. The kernel
is C/C++ with pointer-sized cells (32 bits at least); the GBA port fits
in 288 KB of RAM on a 16.8 MHz ARM7; `lugforth-mini` is 150 KB on a PC.
`common/*.h` does not deal with byte order: everything was tested
little-endian.

Realistic, from most to least useful:

1. **Atari ST** (68000, 8 MHz, 512 KB to 4 MB): the best candidate.
   Compiler `m68k-atari-mint-gcc`; files through GEMDOS, console and
   keyboard through BIOS/XBIOS, screen through video memory. Risks: the
   68000 is big-endian (byte access to a cell, `w@`, `l@`, strings, the
   dictionary) and refuses word accesses at odd addresses (`@` and `,`
   if they assume it is allowed). Hatari is installed on this PC; the
   cross compiler is missing.
2. **Amiga** (68000, 512 KB or more): same risks, `m68k-amigaos-gcc`
   toolchain; FS-UAE is installed here.
3. **DOS 386** (DJGPP, 32-bit protected mode): the easiest, 32-bit
   cells, little-endian, VGA mode 13h. Started 2026-10-31: `ports/dos`,
   see [PORTS.md](PORTS.md).
4. **Nintendo DS** (ARM9, 4 MB): very close to the GBA (devkitARM).
5. **PlayStation 1, N64, Dreamcast, PSP** (MIPS, SH4, GCC): possible but
   heavy in drivers for little interest.

Not realistic:

- **C64, Atari 8-bit, ZX Spectrum, Amstrad** (6502, Z80, 64 KB): 32-bit
  cells are too slow, a 150 KB kernel is too big for 64 KB, the C
  toolchains are limited (cc65 is a partial C89, llvm-mos is more
  complete). It would take another Forth with 16-bit cells written in
  assembly, like DurexForth (quoted above): a separate project
  (see [C64.md](C64.md)).
- **Sega Mega Drive**: decent 68000 but 64 KB of RAM, only with a
  reduced kernel.
- **Atari Falcon, TT**: a bigger Atari ST.

Another way for very old machines: the Uxn/Varvara virtual machine that
Lugforth already runs (`examples/system/varvara`); several old platforms
have a Uxn implementation (which ones: to be checked).

For an Atari ST: install the 68k cross compiler; build the kernel as a
POSIX simulator with a fake reversed byte order, or under `qemu-m68k` /
`hatari`, to find the non-portable accesses; write `crt0` and the
input/output and screen words on the model of the GBA port.

## C64

Studied 2026-12-09 (prerequisites, DurexForth): see [C64.md](C64.md).

## Unifying the graphics words, away from the `sdl2` name (2026-10-29)

Decision of principle, renaming later. The short words (`dot`, `box`,
`line`, `flip`, `pressed?`...) already run where there is no SDL: the
bare-metal framebuffer (`ports/baremetal/sdl2.fs`, `screen.h`), the web
canvas (`ports/web/sdl2.fs`), next to the real SDL2 loaded by `dlopen`
on Linux, Windows and macOS. The name `sdl2` and the files `sdl2_*.fs`
are misleading. Only `sdl2-image`, `sdl2-ttf` and `sdl2-mixer` are
really tied to SDL2.

Done on 2026-10-30 for the examples: the programs `examples/*/sdl2_*.fs`
(games, graphics, music, the FM synth, the tile sheets, the web pages)
are now `gfx_*.fs`, with every reference changed; no alias was kept (the
URLs of the web demo pages changed, and the `.ini` file of the desktop
that names an old path must be edited). The `sdl2` vocabulary and the
library files (`ports/posix/sdl2*.fs`, `ports/web/sdl2.fs`) keep their
names. Decided:

- Words directly inspired by SDL2 keep an SDL2-compatible API (names and
  arguments), for people who port C code.
- The rest moves to the `gfx_` prefix: example files `gfx_*.fs` instead
  of `sdl2_*.fs`, and a neutral vocabulary (`gfx`; `gfx-on` already
  exists for `graphic`). `sdl2` stays as an alias that loads the new
  layer, so no example or doc breaks; old file names are kept as aliases
  for a while.
- Sound goes under the same umbrella: `gfx_` everywhere (decision of
  2026-10-29, the `snd` vocabulary idea is dropped).
- `graphic` (drawing at the prompt) is already half of this neutral
  layer; reconcile them.
- The docs (`07_GFX.md`, `09_GFX-words.md`, `08_GFX-web.md`) become graphics
  docs with a section for the SDL2 bindings.

Done on 2026-11-06: the vocabulary is `gfx` (posix, web, the boards and
DOS: `vocabulary gfx` in each sdl2.fs). Before loading, `gfx` and `sdl2`
are both the loader; the loaded source ends with `: sdl2 ( -- ) gfx ;`
so `sdl2`, `sdl2 definitions` and `also sdl2` keep working, and
`gfx-abc` is `sdl2-abc`. The examples, the tests that type commands
(EFI, Pi, DOS) and the user docs say `gfx`; the docs `SDL2*.md` are now
`GFX*.md` (with `_fr`), and say the old name still works. Kept on
purpose: the file names `ports/*/sdl2*.fs` (not seen by users), the
hidden vocabulary `sdl2` of the esp32 and pico ABC players, and the
`also sdl2 definitions` of lib/abc.fs (its test mocks a vocabulary
`sdl2`). The loaders of the extras got neutral names too, as on the
boards and the web they only select `gfx`: `gfx-image`, `gfx-font`,
`gfx-sound` (old names `sdl2-image`, `sdl2-ttf`, `sdl2-mixer` kept; no
`gfx-font` on the web, which has no text words); the table "Names" of
07_GFX.md says what each does where. Still open: `graphic` and `gfx` are
one layer in practice (`graphic` loads `gfx`), the screen size below.

Open, for later: where the screen size is defined. Programs assume a
size (Space Invaders 224x240, magnoquill 800x800), but the GBA is
240x160, the EFI console 640x480 and the web canvas is chosen by the
page. The contract should say how a program asks for the size
(`screen-w`, `screen-h`?) and whether it must adapt (magnoquill already
has a small-screen mode) or the layer scales.

Open, for later (2026-11-30): a retro port to a "16 bit" machine, the
Atari ST first. The kernel needs GCC (computed gotos, `&& OP_...`) and
cells of at least 32 bits, so the 8086/286 (segments, `gcc-ia16`) and
the 8-bit CPUs (6502, Z80, 65816: no usable GCC) are out; the 68000 has
32-bit registers and a flat address space. Candidates: Atari ST
(`m68k-atari-mint-gcc`, TOS/GEMDOS, tested in Hatari; a 1040ST, or a
520ST for the kernel alone) and Amiga (`m68k-amigaos-gcc` of bebbo,
dos.library, sound and graphics; 1 MB). Aim: the Forth 2012 standard
words (the 406 of ANS), not the posix ones. A strict
minimum for the ST: the three tiers of opcodes, `phase1`, `phase2`,
`interpret_control`, files, line editor; no floats (the float primitives are about 3 KB:
the ~50 words of FLOATING would be missing), no layers, `see` without its
C source (`-DLUGFORTH_NO_SEE_SOURCE`), no editors, graphics or sound.
Measure: `lugforth-mini` of posix is 178 KB (64 bit, with symbols); the
source of the C kernel (`common/*.h`) is 36 KB, most of the weight is
the boot Forth compiled into the binary. Not tried: first step is to
install the cross compiler and see whether the mini kernel compiles
without floats (cells of 32 bits as on the web: `*/` for 16.16).

## TIC-80 words: what is left to port (2026-12-04)

`gfx-tic80` (lib/tic80.fs) has the whole API of the Forth of TIC-80
but these, in the order they would matter to a cartridge:

* Stereo: the sound is mixed in mono; the stereo byte (`$14000`) and the
  left and right volumes of `SFX` and of the registers are read as one.
* The blit segment (`$3FFC`): `SPR`, `MAP` and `FONT` always read the
  tiles at 4 bits a pixel, never 2 or 1, and never the other pages.
* The remap callback of `MAP` and the callbacks `SCN`, `BDR`, `OVR`
  (the scanline effects need them).
* The border around the screen (TIC-80 draws 8 pixels of the border
  color around 240x136) and its color per line.
* The alternate font of `PRINT` (`alt` true: TIC-80's altfont.inl,
  smaller characters).
* `PMEM` kept in a file between runs (TIC-80 keeps it per cartridge).
* `SYNC` of the banks 1 to 7 (and the sections `<TILES1>`... that a
  cartridge carries for them, skipped at load now).
* `FFT` and `FFTS` (always 0: no sound input).
* On the web, a full `MAP` with a colorkey costs ~25 ms a frame (a
  Forth loop per pixel): a JS word for it would bring it near 3 ms.
* On the Raspberry Pi and the EFI PC: their boot does not load
  common/tic80.fs. It needs, in ports/baremetal/sdl2.fs, `draw-indexed`
  and `draw-indexed-key` (a copy through the palette to the
  framebuffer), `audio-queue` and `audio-queued` (on mixer.h /
  sound.h), `pad-button?` (always 0 without a USB gamepad driver), then
  `needs ../../common/tic80.fs` in the boot. The frame is computed in
  Forth: fine on a real Pi 3 maybe, slow under QEMU raspi3b.

## Size and complexity (review of 2026-12-05)

A review after the TIC-80 words and the layers as a tree (2026.12.04.15).
No regression found: `ninja posix`, `make -C examples test-ports`, the
TIC-80 and console tests, `editors_pty_test.py`, `ninja forth2012` and
the 15 game pages in headless Chromium all pass. `make -C examples
smoke` fails on 5 examples only where SDL2_image and SDL2_mixer are
missing (the same before the change).

Growth from 2026-11-06 to 2026-12-04 (lines, tests excluded from the
core):

| | 2026-11-06 | 2026-12-04 |
|---|---|---|
| core: `common/`, `ports/posix`, `ports/web` | 12985 | 17292 (+33 %) |
| `examples/` (`.fs`) | 19739 | 25279 (+28 %) |
| `docs/en` (12_WORDS.md excluded) | 5094 | 6768 (+33 %) |

89 commits in November; 1575 words in 20 vocabularies at the prompt.

What keeps it sound: the kernel stays small, the large additions load
on demand (`gfx-tic80` is a source string compiled when asked),
`layers-base` gives the standard alone and Forth 2012 still passes, and
each addition comes with its tests.

What weighs:

- Three files hold most of the risk: `ports/posix/sdl2_console.fs`
  (1565 lines), `ports/web/platform.fs` (1367), `common/tic80.fs`
  (1052). Split them by subject before adding to them.
- A word often exists two or three times (posix, web, Haiku or IUP):
  every change is made and tested more than once.
- The dev notes reach 3600 lines: `FEATURES.md` (1343) and `PORTS.md`
  (1043) are hard to read whole. Split `FEATURES.md` by field (games,
  graphics, sound, editors).
- The layer `apps` mixes very different sets of words (editors, TIC-80,
  httpd, OpenGL).
- Never tested on the real thing: gamepads (`pad-button?`), Android,
  the touch pages on a real phone.
- Small points: `graphics` has a vocabulary of its own named
  `internals`, so the tree of `layers` shows `graphics` and below it
  `internals`, easy to mistake for the other one; `words-of
  tic80-loader` shows helper names (`ts-m`, `ts-b`, `ts-a`).

Advice: consolidate before the next large addition.

## A minimal kernel: how few primitives in C?

Done on 2026-12-11: `ports/tiny` (see its `README.md`) boots on 8
primitives, `exit @ ! sp@ rp@ 0= + nand`, plus `key` and `emit`, with
the interpreter and the compiler in Forth, and passes the Forth 2012
core tests. Its common words come from the sources of `lugforth`.

The price is speed: the core tests take 14 s against 0.15 s. The common
`LOOP` of `boot.fs` took 82000 steps a turn here: written with the test
"index = limit" it takes 2000 (done), and as a ninth primitive 200 (see
the `README.md`).

sectorForth uses the same primitives, but its interpreter and `:` `;`
are in assembly (checked in its source).

What could come next:

- A middle level of about 39 primitives (return stack, `c@ c!`, shifts,
  the parser and `:` in C): small enough to read, far faster. Estimated
  from the list of `common/primitives.h`, not built.
- More words taken from the common source: give a `FORTH()` line to the
  words that are only in C, so that `prelude.fs` and `rest.fs` shrink.

## Ideas from itch-itc-forth-js (2026-12-12)

https://github.com/MrSoderman/itch-itc-forth-js (Jimmy Soderman, October
2026): a teaching Forth in JavaScript, indirect threaded, the core in
about 128 lines, one HTML file with an editor, a `OK>` prompt, Run
(Ctrl+Enter) and a Clear that starts from a fresh core. No licence file
was found: ideas only, no code taken, and not to be named in the README
or NOTICE without the author's word. Read: its README and
`True-ITC/itc-baremetal.html`; the folders `ITCH/` and `Forth-in-stone/`
were not read.

- A step budget around a Run (they stop after 4 million steps and reset
  the stacks and the state): `ui_live` freezes the page on an endless
  loop. Cheapest to do, if the wasm core can count steps cheaply.
- An EXPLORE panel: the `NEXT` loop one step at a time (1 to 1000 a
  second), the current word and the pointer lit, both stacks with the
  changed cells flashing, the dictionary with the new words marked. Fits
  `ports/tiny` and `lib/didactic.fs` better than the ueForth core.
- A Reset in `ui_live` that forgets the words of the earlier Runs (Clear
  window empties the two boxes only).
- Not needed here: a word run at each animation frame (`ui-after`),
  inline JavaScript (`JSWORD:`), a small screen in memory (canvases).

## minos2, the GUI of Gforth 1.0: not worth porting (2026-12-14)

Counted with Gforth 1.0.2 (`require minos2/widgets.fs`, words before
and after): about 1,090 words of its own (vocabularies `minos` 1,076
and `m2c` 12), 190 more in `forth`, and the bindings it pulls in:
`opengl` 2,379 words, `freetype-gl` 215. About 3,870 in all, too big
for Lugforth.

- The bindings are not needed: Lugforth has its own `opengl` words
  (`lib/gl.fs`) and SDL2 text.
- The widgets rest on the object system of Gforth (`objects`/`oof`),
  and Lugforth already has the `ui` words (IUP, web, Haiku).
- If one idea is wanted, take it alone, above `ui`: boxes that stretch
  (`hbox`/`vbox` with glue), in a few dozen words.

## The cloth: a whole step in C, or on the GPU (2026-12-19, not done)

`examples/graphics/cloth.fs` computes a step with the words on arrays
of floats: about fifty passes over the arrays a step, 66 to 82 ms a
frame at 100 x 100. Taichi runs 128 x 128 in real time on a GPU.

- One word in C for the whole step (springs, speeds, contacts): two
  loops instead of fifty passes, maybe 3 to 5 times faster (not
  measured). Left aside by the maintainer: a word for one demo in the
  kernel of every platform, its twin in JS for the web, the shapes
  written in C (or a table of planes passed to it), the demo no longer
  showing Forth. A library of its own (FFI, as `ports/iup`) would not
  run on the web.
- Smaller and general: words on 3D vectors (a length, a
  normalization, a gather of x y z at once) that cut the passes, maybe
  1.5 to 2 times faster, useful elsewhere too.
- The real Taichi way: the step in a shader with the `opengl` words
  (native and WebGL 2), as a demo of its own, without touching the
  kernel.

## A project container: several files in one (2026-12-19, prototype done)

Asked: a "disk image" to work on or run several files inside one
object, as Smalltalk does. Decision of the maintainer: a **file
container**, not a memory image. Reasons for leaving the memory image
(`save-image`): the absolute addresses, the deferred words, and
everything outside the Forth memory (SDL2 window, OpenGL buffers, open
files, threads, sounds) do not survive a reload; the cells are 64 bits
on POSIX and 32 on the web, so an image would not travel between
platforms; and it is a blob with no `git diff`, which is the opposite
of this repository. What it would give (a start without `include`, a
session resumed in the middle) is narrow. The fallback for the state
of a session is a word that writes the words defined since the start
back as source, to be read again by `include`.

What exists to build on: `ports/posix/lib_path.fs` reads a zip (flat
names, stored or deflated, glued to lugforth or beside it) and
`tools/pack_lib.fs` writes one (stored, same bytes under any Forth);
blocks (`blocks.fb`) are the other old container.

Done as a prototype (see FEATURES.md, "Project containers"): no mount
point, the container is a folder named after it, and every file word
and `open-dir` take its paths (`project.lug/main.fs`): files and folders
read and written as on a disk, no zip command. The sketch below was the
plan.

Sketch:
- `lugforth project.lug` (a zip) mounts the container: `include`,
  `needs` and the file words read inside it first, then the disk;
- a word to write an entry back (a stored zip rewritten at the end,
  the old central directory replaced);
- names in folders (`src/game.fs`) to be allowed, not flat ones only;
- the web: the container in memory or in the browser storage;
- to settle first: a mount point (`/` of the container or a prefix),
  what a relative `include` means inside it, and whether the editors
  (`ed`, `writhdeck`) save into it.

## Ataxx and Hexxagon: ported as Hexxataxx (2026-12-24, done)

Studied, then done: `examples/games/hexxataxx/` (see FEATURES.md). Ataxx
(Leland 1990, after *Infection* 1988) is a 7x7 board where a piece
clones to a cell at distance 1 or jumps to distance 2, and turns the
pieces around where it lands; Hexxagon (Argo Games 1993) is the same game
on a hexagon of cells. One engine serves both, because it knows only two
tables per cell (the neighbors at distance 1 and 2) built from the
coordinates; the squares and the hexagon differ in that code only. It
stays in standard Forth with arrays, no bitboards (the web cells are 32
bits).

Open: the layout of the hexagon (blocked cells, starting corners) was
written from memory, and the original has several; a check against the
real game would settle it. Perft 5 of the squares is 4752684 here and in
a second program, not the 4752668 I remembered. A flip of the turned
pieces as in Reversi, and an opening book, were not done. The names
"Ataxx" and "Hexxagon" may be trademarks, hence the name Hexxataxx.

## Gemlug: a Gemini browser, in the terminal, gfx and ui (2026-12-24, console done)

Gemini is a small protocol for text: `gemini://host/path` and a line
sent over TLS on port 1965, one status line and a body back, pages in
gemtext. Gemlug (`examples/utils/gemlug/`) is done as the games were: an
engine in standard Forth, and the front ends. The engine and the
terminal exist (FEATURES.md); the windows do not.

TLS is the one hard part. Options, in the order of what was tried:

1. `libssl.so.3` by `shared-library`, as SDL2 is called: tried, works in
   30 lines (SNI, TLS 1.2 and up, the certificate by `X509_digest`).
   Linux and macOS with OpenSSL; the file name varies (`.so.1.1`).
2. GnuTLS or mbedTLS: the same way, or built into the static binary
   (`posix-static-sdl`): heavier, and a second binding to write.
3. `openssl s_client` as a process: needs a way to start processes,
   which the engine does not have; also not on Windows.
4. The web build cannot: a browser opens no TCP socket. It would need a
   gateway (WebSocket or HTTP to Gemini) that is not ours; the site is
   served from static files. So no web page, or one with the address of
   a gateway to set by hand.

Certificates are self-signed in Gemini and trusted at the first visit
(TOFU, as SSH): `cert-check` keeps the SHA-256 fingerprint of each host
in `$HOME/.gemlug_known_hosts`, and the console asks when it changes.

For the windows: `gfx` has only a 3x5 ASCII font (`gfx-font` needs
SDL2_ttf and a font file), so the `ui` window comes first (a label for
the address bar, `ui-textarea` for the text or a canvas for links that
can be clicked, `ui-list` for the links, the history in a menu). Reading
the network blocks: a short request with a 10 second limit is fine in
the terminal; in a window `NON-BLOCK` with `poll` and `ui-after`, or a
thread (`lib/pthreads`), so that the window does not freeze. Not
planned: client certificates (6x), images, a bookmarks page beyond a
file of addresses.

## The `ui` words on Termux:GUI (2026-12-24, done)

The three steps of this study are written: `lib/termux_api.fs`,
`lib/termux_gui.fs` and `ports/termux/lugtermux.c`, a library in C and
not a backend in Forth, so that `ui.fs` and the drawing of `canvas.h`
serve as they are. See `ports/termux/README.md` and `PORTS.md`,
"Termux". Left: the pictures other than PNG.

## CoSy (Bob Armstrong): APL on Forth, a notebook (2026-12-24, studied, not done)

Read on 2026-12-24: cosy.com/CoSy/Simplicity.html, the pages `alphas`,
`BobA/vita`, "Captain Picard's Log" (the 2006 diary of the start), the
help `Iterators.txt` and the whole of `cosy.com/4thCoSy/CoSy.zip`
(4.7 MB, 2024-10-23: the code, read, not run). No repository on GitHub
was looked for: the code is only that zip.

What it is: "4th.CoSy", an array language in the style of APL and K
(Iverson, Whitney) made of Forth words, and a time-stamped notebook
that is written in itself. It runs on Reva Forth (Ron Aaron, 2006-2007,
Windows 32 bits, a core in FASM assembler; a Linux core exists in the
Reva tree), with the IUP GUI. Not ANS: it uses Reva's `needs`, `with~`,
`context:`, `|` comments, a text file of notes `CoSy.csy` that is read
back and that is saved before each execution (F6 executes the line
under the cursor).

The ideas, from the code (`CoSy/CoSy.f`, 1300 lines, `Furniture.f`,
`util.f`, `sort.f`, `math.f`):

- **Everything is a list.** A header of 3 cells `( Type # Ref# )`: type,
  count, reference count; type 0 is a list of pointers to lists, the
  others are leaves (bytes, integers, floats). A string is a list of
  characters. A dictionary is a list of two lists (names; values), the
  root dictionary `R` holds the whole working environment and is saved.
  Indexing is modulo; on two lists of different length the shorter is
  used cyclically.
- **Verbs of APL/K**: `iota`, `take` (reshape), `reverse`, `#` (count),
  `,/` (disclose), sort, search (`hunt`, `con`, `VM`), arithmetic on
  whole lists (`+ - * max`...), `i( 1 2 3 )i` to write an integer list.
- **Iterators** take the address of a verb (`'`), as in `Iterators.txt`:
  `'m` each (monadic), `'d` each pair, `'L` and `'R` each left or
  right, `./` across (reduce: `i( 1 2 3 )i ' + ./` gives 6), `.\`
  scan (1 3 6), `'..` each pair of neighbours (a difference), `Y./`
  reduce from a start (a series of edits of a text), `aaply` on the
  leaves.
- **Text** by the same words: `R `text v@ "lf VM `cash con` cuts the
  notes on line feeds and keeps the lines that contain "cash".
- **The notebook**: lines starting with a time stamp ("daylines"),
  split by `daylncut`; the files `y2015.txt`... are one year each.

License, the point to settle before reusing anything. No file of the
zip has a license of its own: `README`/`LICENSE` are Reva's (Ron Aaron
dedicates it to the Public Domain, with a grant of unconditional,
non-revocable use for countries that do not accept it; the credit is
asked, not required), and the header of the CoSy files only says
"Reva's license terms also apply to this file". The IUP files carry
the copyright of Tecgraf/PUC-Rio and Petrobras (IUP is MIT). The site
sells "Licensed Supported CoSy" memberships ($1200, with an equity
share) for support, Zoom and a members' directory; its page says
"(public open code)" and it does not say what the license of the code
is. So Reva is free; CoSy's code is probably meant to be free to read,
but nothing says it is free to copy. Rule: take the ideas and the names
of the verbs (the APL/K ones, from Iverson, not from him), write our
own code, and ask Bob Armstrong (his address is on his site) before
copying a line; credit CoSy in the README and NOTICE.

What to take (a library `lib/lists.fs`, `lib-needs lists`, and
`lib/MANIFEST`):

1. Lists with the header of 3 cells, a reference count and the
   modulo indexing, over `allocate`/`free`; for the web build (32-bit
   cells, no `allocate`) a pool in `create`d memory. Only if a count of
   references is needed: otherwise plain vectors `( a n )` as in
   `examples/utils/infix` are simpler and faster.
2. The iterators as words that take an execution token: `each`, `each2`,
   `across` (reduce), `scan`, `pairs`. These are small, standard
   (`execute`) and useful alone, even without lists with headers. For
   floats the words `v+ vdot vscale vscatter+`... exist already (below):
   build on them.
3. The APL/K verbs on integer and float vectors: `iota take reverse
   sort find`, `+ - *` on whole vectors. Pair with the `floating` words.
4. The notebook: our `ed` and `writhdeck` already save; missing is
   "save, then execute the line under the cursor" on one key (F6) and a
   time-stamped log file. A small tool, not a language.
5. Not to take: the root dictionary saved as a whole (a reference
   count and `allocate` everywhere cost a lot for a small gain), and
   Reva's non-ANS syntax.

Primitives and speed: the core of Reva is x86 32-bit assembler (FASM,
`revacore.asm`, 1800 lines; `corelin.asm`, `corewin.asm`), the rest of
Reva is Forth. CoSy itself is almost all Forth: about 370 colon
definitions in `CoSy.f`, and only `code um*` and a few `asm{` blocks
(`FloatsPlus.f`) of assembler. Its speed comes from verbs that work on
whole lists, not from native code.

Lugforth already has words on arrays of floats, the loops in C and
their twin in JavaScript for the web (`farray` in `common/core.h`,
`Farray` in `ports/web/web.template.js`; `examples/graphics/cloth.fs`
uses them): `vfill v+ v- v* v/ vscale vaxpy vsqrt vclamp vdot vgather
vscatter+`, on 32-bit floats (`sfarray`, `sf@`, `sf!`). Checked on
2026-12-24: the mean is `vdot` with a vector of ones, the deviation
`vscale` (x - m) then `vdot d d`, and the histogram is `vscatter+` (add
1 to `h[idx[i]]`: a count with no loop and no 5 x 8 matrix as in K),
giving 5, 2 and `0 1 5 1 1` for `2 4 4 4 5 5 7 9`. What is missing
for the verbs of APL/K: a plain sum (`vsum`), `vmax`, `vmin`, a scan
(`vscan+`), a floor and a conversion of floats to the cells of an index
(`vfloor`, to make the class numbers of a histogram from the data: now
written by hand), integers and doubles (the arrays are only 32-bit
floats), sort and search. So `lib/lists.fs` is not standard Forth
alone: the verbs rest on these primitives, the missing ones are added
in C (`common/primitives.h`, `farray`) and in JS for the web, and
`each`, `across`, `scan` with an execution token stay in Forth for
what has no vector word. Measure before adding a primitive. Loading
is cheap: measured on 2026-12-24, `lugforth` starts in 76 ms and loads
`lib/writhdeck.fs` (47 KB) in 118 ms; the size of the source does not
change the speed of the compiled words.

Tests: `lugforth` and `lugforth-mini` (the new primitives are not in
gforth: the words that use them need a Forth fallback if gforth must
run the file), a file `lib/lists_tests.fs` run by `ninja posix`.
Rules: the version raised, the 72 columns, the French twin of the note.

## A kernel in Rattle: proved, but x86-64 Linux only (2026-12-20, not done)

[Rattle](https://github.com/anthropics/rattle) (Anthropic, a research
preview, "not maintained and not accepting contributions") is a
Rust-like language with dependent types. A function has `requires` and
`ensures` contracts, written in AnTT, its proof assistant, and the
compiler proves that the x86 bytes it emits keep the meaning of the
source. A kernel of Lugforth in it would be the one kernel of this
repository with a proof: no access outside the stacks or the memory,
`+` always pops two cells and pushes their sum.

Why not a supported kernel, next to C and Rust:
- one target, x86-64 Linux (no web, Android, Pi, DOS, EFI, GBA);
- no tail call guarantee or inline assembly found in its guide, which
  is what keeps `ip` and the stacks in registers in `ports/rust`
  (`become`); the speed of `NEXT` is unknown;
- the compiler is bootstrapped from source (no prebuilt binary):
  4 to 6 hours on 12 cores and 32 GiB, with nightly Rust
  `nightly-2026-08-15`; not for the CI;
- its own README says it must not be used in production, and lists
  known holes; the proofs end at a model of x86 and Linux, tested and
  not proved;
- a threaded interpreter that rewrites its own dictionary
  (`create` `does>`) is heavy to specify.

What is worth trying: `ports/tiny` (`main.c`, about 110 lines, 8
primitives) as `ports/rattle/main.rt`, apart from `ninja posix`. The
standard library of Rattle has what it needs (`std::fs`, `std::env`,
streams). One array of memory, two stack pointers kept in it, the loop
of `NEXT` on `ENTER EXIT FETCH STORE SPAT RPAT ZEQ PLUS NAND KEY EMIT`.
First contract to prove: every access `get(a)` `put(a, x)` stays in the
array (it is already masked by `a & (SIZE - 1)` in the C). The images
and `core.fs` stay the same files as for `tiny`.

How to build it here: see the note on the cost of the bootstrap above;
the compiler is not something to rebuild in a session, a binary built
once elsewhere would be needed.

A proof is no guarantee of the wanted behaviour either: on 2026-12-19
[a blog post](https://modulovalue.com/blog/bugs-in-a-verified-parser/)
showed three bugs in the syntax of Rattle, whose parser is proved. The
proof holds, but the specification (a grammar written as a program)
says something else than its authors meant: an `#[allow(...)]` before a
char literal in a `match` makes the file fail, the same hint before a
number does not. The frontend (source to MIR) is the part Rattle's
README already says is trusted. For a Forth kernel it means the same:
a proved "never outside the memory" does not say that `+` is the `+` we
want, only the Forth 2012 tests do. No prebuilt compiler is published
(releases checked by hand on 2026-12-20: none).

## A kernel in Zig: little to gain (2026-12-20, not done)

From what is known of Zig, not tried here (no Zig on this machine,
`ziglang.org` is not in the allowed hosts; the `ziglang` package of
PyPI might do).

What it would give over C and Rust:
- guaranteed tail calls without a nightly: `@call(.always_tail, f,
  args)` is the `NEXT` as a jump, what `become` does in `ports/rust`
  and what C does not promise (the g++ case of `docs/en/dev/PITFALLS.md`);
- one toolchain for many targets (ARM, RISC-V, Windows, wasm32,
  freestanding, small static binaries), where `ports/` now asks for
  MinGW, musl, emsdk and the NDK;
- `comptime` could build the table of primitives without the
  `FORTH("...")` macros of `common/primitives.h`.

What it would not: no speed (LLVM, so close to clang, and C is already
within 15 % of Rust); one more kernel to keep in step with
`common/primitives.h`; a language still at 0.x, whose releases break
code, the same trouble as the nightly Rust.

Better first: `zig cc` as a cross C compiler for the kernel that
exists (ARM, RISC-V, Windows without a separate toolchain). A Zig
kernel only to test `NEXT` with guaranteed tail calls, if the nightly
Rust becomes a burden.

## 64-bit cells on the web, to port applications more easily (2026-12-21, not done)

The web build has 32-bit cells, the others 64. Programs written on
Linux then break there, or must be changed: a 16.16 product goes
through `*/` (`gfx_raycaster.fs`), and `examples/graphics/gfx_world.fs`
(hash and noise of the coordinates) is left out of the web for that
reason. 64-bit cells there would let the same `.fs` run on both.

WebAssembly allows it: `i64` values exist from the start, and 64-bit
memory (memory64, WebAssembly 3.0) is not needed, since a Forth does
not use more than 4 GiB. Not checked online. Not known yet: how the web
kernel codes its stack and cells (no `emcc` or `wasm` in
`ports/web/BUILD`); in JavaScript a 64-bit integer is a `BigInt`, slow
and heavy at the borders with `JSWORD:`. Read the web kernel first
(`ports/web/`, `common/`) and measure before deciding. The cheaper
way, if it is only a few programs: write them with 32-bit hashes and
`*/`.

## Lugforth as a package of Termux (2026-12-26, studied, not done)

Aim: `pkg install lugforth`. Two repositories, read on 2026-12-26 (their
rules: `CONTRIBUTING.md` of termux/termux-packages, and the wiki page
"TUR package policy" of termux-user-repository/tur, dated 2022):

| | main repository | TUR (user repository) |
|---|---|---|
| for the user | `pkg install lugforth` | `pkg install tur-repo` first, once |
| popularity | "active, well-known projects", with a community | "irrespective of how popular" |
| duplicates | must differ from what is there: `gforth` 0.7.3 and `pforth` 2.0.1 are | no rule |
| license | a known open source one | open source |
| help of an AI | must be said, `Assisted-by:` in the commit | no rule found: say it too |

**Advice: TUR first.** Lugforth is young (11 stars, in no Linux
distribution): the main repository would most likely refuse it. It can
be asked later, with users to show; the difference from gforth is easy
to say (editors, windows on Termux:GUI, words for Termux:API).

What was tried: the recipe below, its three steps run outside the real
build system, with NDK 26 (Termux has NDK 30). It builds for the four
processors asked (aarch64, arm, i686, x86_64), about 280 KB each once
compressed, 1.4 MB installed; the checker of Termux
(`scripts/lint-packages.sh`) accepts it (before the license line said
`custom`, not checked again since). i686 is new for Lugforth: built
with g++ and glibc, the primitives, `ed` and `writhdeck` pass, and
328 of the 330 engine tests, the same count as on 32-bit ARM. Not
tried: the real `build-package.sh`, the .deb, a phone.

To do before a request:

1. **Say the license of Qaranta.** Its folder is under CC BY-NC 4.0:
   free to share with credit, but not to sell, so not open source in the
   strict sense. Nothing forbids to ship it beside code under Apache
   2.0. TUR has packages marked `non-free` (zerotier-one, surreal) and
   many `Apache-2.0, custom`: the recipe says the latter and installs
   the README of the game, which holds the terms. Say it in the request
   too; a reviewer may still ask to leave the game out. The main
   repository looks at non-free terms case by case.
2. A release tag that holds `ports/termux/files.sh` (the last one,
   v2026.12.18.11, does not).
3. The build reads the revision with git (`tools/revstamp.py`), so the
   archive of a tag does not build. A `git+https` source avoids it, as
   other recipes of TUR do.
4. Done in 2026.12.26.3: `uninstall.sh`, `install.sh` and the Android
   app leave the files of a package alone (`dpkg -S`, or `pacman -Qo`,
   on `$PREFIX/bin/lugforth`; `ports/termux/package_tests.sh`).
5. Run the recipe in the Docker image of Termux, install the .deb on a
   phone, then open the pull request in TUR (folder `tur/lugforth/`).

After that `TERMUX_PKG_AUTO_UPDATE` should follow the tags: a release is
then a package, so fewer and steadier tags would be kinder. Until then
the APK and `install.sh` do the same work. An apt repository of our own
is possible too, but it asks for a signing key to keep and brings no
visibility.

    TERMUX_PKG_HOMEPAGE=https://luginf.github.io/lugforth/
    TERMUX_PKG_DESCRIPTION="A Forth with editors, games and windows on Termux:GUI"
    TERMUX_PKG_LICENSE="Apache-2.0, custom"
    TERMUX_PKG_LICENSE_FILE="LICENSE, NOTICE, examples/games/qaranta/README.md"
    TERMUX_PKG_MAINTAINER="@luginf"
    TERMUX_PKG_VERSION="2026.12.26.2"
    TERMUX_PKG_SRCURL=git+https://github.com/luginf/lugforth
    TERMUX_PKG_DEPENDS="libc++, zlib"
    TERMUX_PKG_AUTO_UPDATE=true
    TERMUX_PKG_BUILD_IN_SRC=true

    termux_step_configure() {
      termux_setup_ninja
      python3 configure.py -q
      ninja out/gen/posix_boot.h
    }

    termux_step_make() {
      $CXX -x c++ -std=c++11 $CPPFLAGS $CXXFLAGS -O2 -fwrapv -w -DLUGFORTH_MINIMAL \
        -fno-exceptions -fPIE -pie -I. -Iout ports/posix/main.c -x none \
        -o lugforth $LDFLAGS -ldl -lm
      $CC $CPPFLAGS $CFLAGS -shared -fPIC ports/termux/lugtermux.c \
        -o liblugtermux.so $LDFLAGS -lz
    }

    termux_step_make_install() {
      install -Dm700 lugforth "$TERMUX_PREFIX/bin/lugforth"
      install -Dm600 liblugtermux.so "$TERMUX_PREFIX/lib/liblugtermux.so"
      sh ports/termux/files.sh "$TERMUX_PREFIX"
    }

## Choosing and cleaning the examples, then a release (2026-12-26, to do)

The maintainer selects the examples before the next release; the order:
clean `examples/`, try the APK (the Termux card, the native windows, the
32-bit one on the Meebook), release, then the package for TUR (section
above). On 2026-12-26 `examples/` has 311 files in its folders: games
104, music 52, utils 52, graphics 39, system 32, lessons 20, bench 7,
web 5.

An inventory helps to choose, before anything is changed. For each
example: what it does, its size, its license (`NOTICE`), whether it has
a test, who uses it, the likely duplicates (the same program in text,
`gfx`, `gl` and `ui`: keep them on purpose or not). A program that is no
longer wanted but worth keeping can go to `attic/`.

Removing or moving a file breaks what names it. Where to look
(`grep -rn "name" --exclude-dir=out --exclude-dir=.git .`):

- other examples (`include`, `needs`), `examples/Makefile` and
  `examples/README.md`, `examples/games/ui_games.fs` (the list of the
  games in windows);
- Android: `ports/android/iup/start.fs` and `start_tests.fs`, the page
  `ports/android/app/assets/index.html`, `build_apk.sh` and
  `build_iup_apk.sh` (what they leave out);
- Termux: `ports/termux/files.sh` (only the 7 games in windows and three
  shared files go in the package, not all of `examples/`);
- the web: `ports/web/BUILD`, the pages `ports/web/*.html`,
  `tools/make_pages.py`, `.github/workflows/pages.yml`,
  `docs/pages/demos.md` and `docs/fr/demos_fr.md`;
- the releases and the disks: `tools/release_examples.sh`,
  `tools/make_appimage.sh`, `release.yml`, `tools/baremetal_*.py`, the
  Makefiles of `ports/efi`, `ports/rpi`, `ports/dos` and `ports/iup`;
- the other ports that load or copy an example: `ports/gforth`,
  `ports/gba`, `ports/pico`;
- the texts: `README.md`, `README.fr.md`, `NOTICE`, `CLAUDE.md`, the
  chapters of the manual (both languages, then `make_manual.fs`),
  `docs/*/dev/`, `.claude/skills/`.

Then: `ninja posix`, `ninja web`, `make -C examples smoke` and
`test-ports`, `make -C ports/iup test`, `make -C ports/termux test`,
`make -C ports/gforth test`.

## Double precision floats (2026-12-27, done on 64-bit POSIX)

Done for `ports/posix` (Linux, Termux) and the Android app where a cell
has 64 bits: see "Floats" in ARCHITECTURE.md. Left single: the web, the
boards, DOS, 32-bit ARM, Windows, EFI, Raspberry Pi, the assembly and
Rust kernels. To give doubles to another 64-bit port, define
`LUGFORTH_DOUBLE_FLOATS` before `common/primitives.h`; the port needs
`strtod`. With 32-bit cells a literal would take two cells (`DOFLIT`,
`see`, `afliteral`): not written.

## `.lug` containers and the launcher under Windows (study, 2026-12-30)

Not done. What was seen, with the release v2026.12.30.7 and a MinGW
binary rebuilt from the tree, under wine only (no real Windows):

- MinGW: `lugforth x.lug` says "exception 3"; a program run from the
  unzipped folder works (`examples/games/gfx_snake.fs`, a lesson);
  `examples/main.fs` stops at `lib-exe-dir NOT FOUND`; the roguelike
  stops at `gfx-image NOT FOUND`.
- MSVC: prints nothing under wine even for a plain `.fs`, so nothing is
  known about it.

So a Windows user can today unzip the `.lug` into the folder of the
release (it is a zip) and start the programs one by one, from that folder
(`lib/` is found from the current folder there).

Three separate steps would be needed:

1. **Reading `.lug`** (the largest). `common/vfs.fs` is in the two POSIX
   boots only, between `fileops.fs` and `filetools.fs`, so that
   `include` and everything after binds to the new file words. Windows
   takes these two through `common/phase_filetools.fs`, but its folder
   words come much later (`windows_dirs.fs`, in the extra boot). So
   `vfs.fs` must be split: files (`open-file`...) early, folders
   (`open-dir`, `cd`, `pwd`, `mkdir`, which use `getcwd`, `chdir`,
   `readdir` of the `posix` vocabulary) after `windows_dirs.fs`. The zip
   code itself (inflate, reader, writer, `lug-get`, `lug-put`, `lug-del`,
   `lug-list`, about 290 lines of `ports/posix/lib_path.fs`) uses only
   file words and could move to `common/`, leaving `getenv`, `readlink`,
   `realpath` and `system` behind. Paths need work: `vfs-split` looks for
   `.lug/` only (not `.lug\`), and `vfs-abs` knows an absolute path by a
   leading `/`, not by `C:`. `autoboot.fs` already runs `main.fs` of a
   `.lug` on every system that has these words.
2. **The launcher** (small, after 1). It needs `system` (none on
   Windows: `CreateProcessA` of kernel32, or `system` of msvcrt), the path
   of the running binary (`GetModuleFileNameA`), an environment variable,
   and quoting with `"` for `cmd.exe` instead of `'`.
3. **Pictures** (small, separate). Windows names `SDL2_image.dll` but
   loads no `sdl2_image.fs` and the release does not ship the DLL: add
   both for `load-image` (the roguelike). `try-image` then reads inside a
   `.lug` as on POSIX.

A test of each step can run under wine; a real Windows is still needed at
the end.


# Lugforth: notes for Claude

Lugforth is a fork of ueForth (Brad Nelson), 64-bit, ignores case. Read `README.md` and, before touching code, the
notes in `docs/en/dev/` (index: `docs/en/dev/README.md`):

| file | when to read it |
|---|---|
| `docs/en/dev/PITFALLS.md` | before writing Forth, a loader, web code or a new platform: traps learned the hard way |
| `docs/en/dev/ARCHITECTURE.md` | build system, tests, C kernel, boot chain, platform tree |
| `docs/en/dev/PERFORMANCE.md` | before optimising: words in C, measured speed of each mode, ideas |
| `docs/en/dev/FEATURES.md` | SDL2 words, editors `ed` / `writhdeck`, games, `graphic`, `play`: what exists, what was tested |
| `docs/en/dev/PORTS.md` | Android, Raspberry Pi, UEFI PC, terminals, the web build and console, GBA, the bare-metal disk |
| `docs/en/dev/C64.md` | before working on a C64 port (study only, from DurexForth) |
| `docs/en/dev/IDEAS.md` | open questions (control structures outside a definition), ideas left |

This file keeps the rules of work only. Facts about a feature or a port go in `docs/en/dev/`, not here.

## Start from the current main

Several sessions work on this repository at once, and `main` moves while a session runs
(a cloud session clones it once, at its start). Before the first commit of a change, and
again before opening a pull request: `git fetch origin main`, then start from (or merge in)
`origin/main`, and say so if `main` has moved meanwhile. Look for a file (`CLAUDE.md`
included) in `origin/main` too before saying it does not exist.

The global rules of the maintainer apply: no commit, push or amend without their agreement (they read a `git diff` first);
leave changes in the working tree, and do not remind them that they can read the `git diff` (they know). A commit asked for once does not cover the next change.

## Build and test

    python3 configure.py && ninja posix     # out/posix/lugforth (and lugforth-mini, lugforth-lib.zip, lugforth-full); also runs all .fs tests
    ninja lug                               # out/lugforth.lug (examples and launcher, needs zip); plain `ninja` makes it too
    make && make install PREFIX=~/.local    # root Makefile: wraps ninja, installs the binaries, lib/, lugforth.lug (uninstall too)
    .github/workflows/test.yml              # on GitHub, each pull request and push to main: ninja posix, forth2012, the pty test
    python3 tools/editors_pty_test.py out/posix/lugforth   # pty test of ed, writhdeck (save, browser, idle CPU)
    make -C examples smoke                  # headless load of the SDL2 examples (SDL_VIDEODRIVER=dummy)
    make -C examples test-ports             # logic tests of the games, 3d, inference, raycaster, turtle
    ninja posix-static-sdl                  # out/posix/lugforth-static-sdl: static musl binary with SDL2 + X11 inside (builds them first, see docs/en/dev/PORTS.md)
    ninja windows-mingw                     # out/windows-mingw/lugforth.exe with MinGW, tested under wine (see docs/en/dev/PORTS.md)
    ninja web                               # out/web: pages and lugforth.js; serve from there (python3 -m http.server)
    make -C ports/gforth test               # the gforth layer (ports/gforth/lugforth.fs and its parts, ui.fs) and its one file out/gforth/lugforth-gforth.fs (tools/pack_gforth.fs, `make -C ports/gforth one`); needs gcc, out/iup/liblugiup.so and xvfb-run
    make -C ports/iup test                  # out/iup/liblugiup.so (IUP fetched at a fixed commit) and the tests of the `ui` window words; needs a display or xvfb-run
    ANDROID_NDK_HOME=... ports/android/build_iup_apk.sh   # out/android/lugforth-iup.apk: the `ui` words in native Android widgets (IUP's Android driver, NDK and Go only; ports/android/README.md)
    make -C ports/iup windows               # out/iup/liblugiup.dll (MinGW); copy it beside out/windows-mingw/lugforth.exe, or LUGFORTH_UI, to test under wine
    xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null   # the `opengl` words (OpenGL ES 3.0 / WebGL 2): lib/gl.fs and ports/web/gl.fs say the same words
    make -C ports/haiku test package        # Haiku only: the native `ui` library (liblughaiku.so), its tests, the .hpkg
    ninja forth2012                         # the Forth 2012 test suite (Hayes, Gerry Jackson), cloned into out/forth2012-suite or $F2012_DIR; all word sets must pass, then its src/fp/ with tools/forth2012_fp.fs (none fails with doubles; 3 known failures where the floats are single, listed there)
    make -C ports/tic80 test                # out/tic80/lugforth-tic80.wasm, the module for TIC-80, tested under node
    ninja tiny; make -C ports/tiny test     # out/tiny: a Forth on 8 primitives (ports/tiny/README.md), its words taken from lib/didactic.fs and boot.fs: run after changing either
    sh ports/termux/install.sh              # inside Termux only: clang, PIE, into $PREFIX/bin (TERMUX_VERSION=x python3 configure.py imitates it here)
    make -C ports/termux test               # lib/termux_api.fs, termux_gui.fs and liblugtermux.so (lugtermux.c: the ui words on Termux:GUI) with false termux-* commands and a false Termux:GUI plugin (no phone)
    ninja rust                              # out/rust/lugforth-rs[-mini,-full], the kernel in Rust (nightly, see ports/rust/local.mk); make -C ports/rust test
    ninja asm                               # out/asm/lugforth-asm[-mini,-full], primitives in x86-64 NASM (ports/asm/README.md); make -C ports/asm test: run after changing a primitive
    make -C ports/dos test                  # out/dos/lugforth.exe, 47 checks in DOSBox and QEMU; DOSBOX=dosbox-x [DOS_LFN=1] for DOSBox-X; no Debian DJGPP: make -C ports/dos djgpp

Xvfb and `xdotool` are installed: run `Xvfb :99 &`, then the SDL examples with `DISPLAY=:99` and screenshot with `import -window root`
(hold a key with `xdotool keydown`, sleep 0.25, `keyup`: a quick `xdotool key` is missed by the game loop). Headless alone: dummy driver,
`SDL_RenderReadPixels`. The web pages can be tested with headless Chromium over CDP (see `docs/en/dev/PITFALLS.md`).
The Android toolchain is on this PC since 2026-12-06 (`~/Android/Sdk`: NDK 26.1, build-tools 34; SDL2 from the emsdk cache): `bash ports/android/build_apk.sh armeabi-v7a` builds and `adb install -r out/android/lugforth.apk` installs (install only, never launch or tap on a device unless asked).
Write the code carefully and say so in the commit. The web build is tested here (ninja web, Chromium), the efi and rpi tests
need packages that may be missing (see `docs/en/dev/PORTS.md`).

Do not `pkill -f` a pattern that appears in your own command line (it kills your shell): use `ps` and kill by PID.
Editing the version with `replace('.12', ...)` or `sed` on a fragment also hits the month (2026.12.04.12 became 2026.13.04.13): write the whole string.

## Tools: Forth, not Python (standing rule from the maintainer, 2026-12-06)

Every new utility of `tools/` is an ANS Forth script, so that it runs under `lugforth`,
`lugforth-mini` and `gforth` alike (standard words only, the files and strings of the
standard; no Python). A `sh` script is accepted when Forth cannot do it (starting
processes, `zip`); Forth is preferred. The existing Python tools are ported one by one;
a ported tool leaves `tools/` for `attic/tools/` (with a line in its README saying what
replaced it). Until then they stay and keep working: do not rewrite one only to follow
this rule, port it when you touch it for another reason or when asked. Check a new tool
with `lugforth`, `lugforth-mini` and `gforth` when it is installed.

## Version

At each modification of the code, tools or ports, raise the version, even by a fraction (a change that only adds to the docs does not need it): in the root `BUILD`,
`SetVersions(version='YYYY.MM.DD.N', date='YYYY-MM-DD')` (the date of the change, N = 1, 2... for the changes of that day; `info` shows it
under the revision), and the banner of the manual (`Lugforth vYYYY.MM.DD.N`: in the chapters `docs/en/03_LEARN.md` and `docs/fr/03_LEARN_fr.md`, then rebuild `MANUAL.md`, see "The manual is built from chapters" below; also `docs/en/dev/MANUAL-FULL.md`). Now 2027.01.02.9 (2027-01-02). The release tag is
`v` + this version (`v2026.10.23.1`): the release workflow refuses a tag that differs from `BUILD`. Dotted digits on purpose (the release
workflow, the packages and the Android `versionCode` read it). Do it in the same change set. (Before 2026.10.23.1 it was 7.0.11.N, and the
tags v0.5.x.)

## Layout

- `examples/` is split in `games/` (with `pinball/`, the tile sheet, their tests), `graphics/`, `music/` (with `fm/`), `utils/`
  (`inference/`, `infix/`, `gemini/`, txt2tags...), `system/` (network, assemblers, `varvara/`), `bench/`, `web/`. Tests stay
  beside the code they load (`include` is relative to the including file). Write paths as `examples/<folder>/name.fs`.
- `lib/`: libraries left out of the binary (TIC-80, pthreads, httpd, pkg (`lugforth --pkg`, packages from git), help (`help NAME` reads MANUAL.md; the standard words are told in `tools/words_ans.txt`), telnetd, web_interface, termux_api, termux_gui, gl, abc, sdl2_abc, x11, x11_graphics, visual, blocks_editor, writhdeck, turnkey), found from any folder by `lib-needs name`, else from lugforth-lib.zip beside lugforth or a zip glued to it (lugforth-full, `tools/pack_lib.fs`)
  (`ports/posix/lib_path.fs`: beside lugforth, ../../lib, ../share/lugforth/lib...). Shipped by `tools/release_lib.sh`, `make_appimage.sh --lib`, the Haiku package.
  Not the `lib/` of the Windows package or of the EFI/Pi disks (editors, SDL bindings copied there).
  A word that must exist at once in the binary (`writhdeck`, `x11`, `visual`...) is a stub of `ports/posix/lib_stubs.fs` (or `lib_stubs_base.fs`, also in the mini): `lib-include`, then `lib-again` runs the word the file redefined (the boots without `lib-needs` read the files with `needs`, `common/phase_visual.fs`). A new library goes in `lib/MANIFEST` too (one name per line): Forth cannot list a folder, `tools/pack_lib.fs` reads that file, and `tools/lib_zip_test.fs` (run by `ninja posix`) fails with "X is not in lib/MANIFEST" when one is missing. Add it in the same change.
- `editors/`: `editor.fs` (`ed`, built in) and its tests, shared by the POSIX boot, Windows, the EFI and Raspberry Pi disks (`lib/`), the release and gforth (`ports/gforth`). `writhdeck.fs` and its tests are in `lib/` (read by the word `writhdeck` the first time, on every platform that has a `lib/`). After a change run `python3 tools/editors_pty_test.py` on `out/posix/lugforth` and on `ports/gforth/writhdeck-gforth.fs`.
- `examples/games/zmachine.fs` also runs under gforth: after a change run `gforth examples/games/zmachine_tests.fs` as well as the Lugforth one.
  Compiling the Inform 6 stories (`cave.inf`, `cave_fr.inf`: compilers and libraries are not installed or not in the repo) and their traps: `docs/en/dev/FEATURES.md`, section "Inform 6 stories".
- The primitives are all in `common/primitives.h` (the ports' own stay in their `main.c`, the C calls in `calls.h`): a C entry per word,
  and above it, when the word can be said in Forth, `FORTH("...")` lines (no code: the reference). After a change there:
  `lugforth tools/primitives_doc.fs` (writes `lib/didactic.fs` for `lib-needs didactic`, `docs/en/PRIMITIVES.md` and `docs/fr/PRIMITIVES_fr.md`, never edited by hand;
  `GROUP("English", "français")` gives the titles), then
  `common/primitives_tests.fs` (in `ninja posix`) compares both. The Forth of the header words and of `DO`/loops runs on the web:
  `common/tier2a_forth.fs`, `tier2b_forth.fs`, `boot.fs`. The order of the entries in the lists is the order of `words`: do not sort them.
- `docs/en/`: the numbered chapters of the manual (`01_INTRO.md` ... `13_INTERNALS.md`, listed in `docs/CHAPTERS`) and `MANUAL.md`, which is **generated** from them (below); `12_WORDS.md` is itself generated by `tools/words_reference.py` from the built interpreters (run it again after adding words; it also writes `docs/fr/12_WORDS_fr.md`); `dev/` (the notes above),
  `docs/pages/` (our website, Markdown, built by `tools/make_pages.py`, published by `.github/workflows/pages.yml`). The HTML pages
  inherited from uEforth and the tools that read them are archived in `attic/oldsite/` (see its README; `tools/words_reference.py` still reads it for the descriptions).
- `docs/fr/` holds the French twins of `docs/en/`, named `*_fr.md` (`03_LEARN_fr.md`, `MANUAL_fr.md`: the stick keeps them in one flat folder); a few notes
  (`dev/STATUS_fr.md`, `dev/inspirations/`) exist in French only. `docs/images/` and `docs/pages/` belong to no language. Wrap the paragraphs
  of every `docs/**/*.md` at 72 columns (the EFI console has 80, `writhdeck` wraps at 72): tables and code blocks stay as they are.
- The website copies its demo files by name from `out/web` (`ports/web/BUILD`): adding a web page means a line in `ports/web/BUILD`,
  in the demo list of `tools/make_pages.py` and in the `ninja` targets of `.github/workflows/pages.yml`.
- The French site (published under `fr/`) is built from `docs/fr/index_fr.md`, `demos_fr.md`, `ports_fr.md`, `GFX*_fr.md`, and its
  words page from `docs/fr/12_WORDS_fr.md` (`french_words` in make_pages.py gives its head; the French descriptions are in `tools/words_fr.txt`, by word, with the CRC-32 of the English translated: `words_reference.py` names those that are missing or whose English changed, with the number to write): a change to `docs/pages/*.md` goes in its French twin too.
- **The manual is built from chapters: never edit `docs/en/MANUAL.md` or `docs/fr/MANUAL_fr.md`.** They are generated, one file each, by `lugforth -e include tools/make_manual.fs -e make-manuals bye` (also under `lugforth-mini` and `gforth`) from the chapters named in `docs/CHAPTERS`: `docs/en/NN_NAME.md` and `docs/fr/NN_NAME_fr.md`, numbered in the order of the final manual (01_INTRO, 02_QUICKSTART, 03_LEARN, 04_WORK, 05_REFERENCE, 06_CORE, 07_GFX, 08_GFX-web, 09_GFX-words, 10_UI, 11_GL, 12_WORDS, 13_INTERNALS). Edit the chapter (and its French twin), then run the tool again in the same change set; `ninja posix` fails (`posix_manual_test`) when a manual is out of date. A new chapter: its two files, a line in `docs/CHAPTERS`, then the tool. A chapter is renamed with `git mv`, and every mention of the old name (this file, the docs, the tools, the comments of the examples) changed in the same change set. The PDF is built from the same chapters (`make_pdf.sh`), the disks and the packages carry the generated `MANUAL.md` and `MANUAL_fr.md`.
- `sh tools/make_pdf.sh` builds `docs/lugforth_manual.pdf` (pandoc + xelatex, or tectonic; the look is in `tools/pdf_header.tex`, and `tools/pdf_style.lua` writes the cover, the contents, the code and the tables with its commands) from the chapters of `docs/CHAPTERS`, `13_INTERNALS.md` included (a very short "Under the hood" summary for the public; `--fr`: `docs/fr/`, `13_INTERNALS_fr.md`). The working notes of `docs/*/dev/` stay on GitHub and are not in the PDF: keep them detailed there, and keep `13_INTERNALS.md` to the essentials (a reader of a published book, not a maintainer). Run it again after editing the docs.
- The bare-metal disk and the USB stick keep the folders of `examples/` and carry the generated `MANUAL.md` and `MANUAL_fr.md` (the whole manual).
- The game pages `ports/web/gfx_<game>.html` (Lode Runner, Corridor, Pac-Man, Digger, Space Invaders, Snake, Tetris, Dungeon, Minesweeper,
  Raycaster, and the pinball with its own code) draw touch controls through `ports/web/gfx_touch.js` (buttons, a floating stick, "Play again");
  the game stays the very same `.fs` as on Linux. A new page goes in `ports/web/BUILD`, `tools/make_pages.py`, `pages.yml` (`gfx_touch.js` too).
  The site says it in one line, `(touch controls on phones)`: details of a game go in `docs/en/dev/FEATURES.md`, never a tutorial on the site.

## Forth pitfalls hit again and again (more in `docs/en/dev/PITFALLS.md`)

`b@` in the editor takes a *position in the text*, not an address; `{ locals }` inside a conditional or loop body break (declare
them at the top of the word); a `|` inside an `r|` block ends it; `[char]` only inside definitions; `?do` with start > limit runs
away; `if`, `do`, `begin` outside a definition work (common/interpret_control.fs, a temporary word compiled in a scratch buffer) except on the esp32, pico, pico-ice and gba boots. A bare `lugforth` starts with forth, shell and apps, not the layer lugforth (common/layers.fs): a test that types at the prompt sends `layers-all` first, and a new non-standard word goes in a `layer{ }layer` list. On the web build the cells are 32 bits
(`*/` for 16.16 products). An error says its line and the words that were running (common/errors.fs); no word named = a fault on a port without `fault-trace`: bisect with a scratch file using `.` prints. Cleaning up after a `catch`: pass the error on with `rethrow` (internals), `throw` would hide the first place.

## Other projects to credit

Check a project online before naming it in the README ("Inspiration"), NOTICE or a list of ideas. Code borrowed under a license
goes in NOTICE with its text.

## Web page: JS inside ports/web/*.fs

`ports/web/ui.fs` (the `ui` window words) mirrors `ports/posix/ui.fs` and the C relay `ports/iup/lugiup.c`: a new or changed word goes in both (and in `ports/gforth/ui.fs`, a copy for gforth with its own list of functions: `make -C ports/gforth test`), and in the native Haiku library `ports/haiku/lughaiku.cpp` and in `ports/termux/lugtermux.c` (Termux:GUI) (canvas drawing is shared, `ports/iup/canvas.h`; built and tested on Haiku only). The body of a `JSWORD:` starts on its own line.
The JavaScript of `ports/web/platform.fs` and `sdl2.fs` sits in `r~ ... ~` blocks, themselves inside a JS template string of the built
`lugforth.js`: a `~` or a backtick in it breaks every page (use `String.fromCharCode(126, 96)`). On a phone (not the Android app, `; wv)` in the
user agent) platform.fs draws a built-in keyboard (az-/qw- button, Tab on the letters page; arrows and Esc on the numbers page, sticky Ctrl, paste, two symbol pages, "native"
to get the phone's own keyboard back, choices in localStorage `lugkb-*`; down while a `ui` window runs, its small button brings it). Tested in headless Chrome with a mobile user agent driven over
the DevTools protocol (mouse events on the buttons), not on a real phone.

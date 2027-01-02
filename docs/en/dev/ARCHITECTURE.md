# Architecture, build and tests

How the interpreter is built and tested. Part of the notes for
developers (and for Claude): see [README.md](../../../README.md).

## Overview

µEforth is an EForth-inspired Forth implementation bootstrapped from a
minimalist C kernel. It targets multiple platforms: POSIX/Linux, ESP32
(Arduino), pico-ice, Web (WASM/JS), and Windows.

[12_WORDS.md](../12_WORDS.md) is a generated reference of the words of the
`forth` vocabulary and the other Linux/web vocabularies, with stack
effects and descriptions where known (`tools/words_reference.py`, run it
again after adding words). SDL2 words have their own reference,
[docs/en/09_GFX-words.md](../09_GFX-words.md).

## Build System

The build uses a two-step process: `configure.py` generates
`build.ninja`, then `ninja` builds.

```sh
./configure.py        # detect tools, generate build.ninja
ninja                 # build all enabled platforms

./configure.py -f     # fast config, excludes slower components (web, windows)
```

Individual platform targets:
```sh
ninja posix
ninja esp32
ninja pico-ice
ninja win32
ninja win64
ninja web
ninja install         # install posix build to /usr/bin/lugforth
```

ESP32 flash targets: `ninja esp32-flash`, `ninja esp32s2-flash`,
`ninja esp32s3-flash`, `ninja esp32c3-flash`, `ninja esp32cam-flash`.
Set `PORT=com3` etc. to select board.

Required packages: `sudo apt install ninja-build clang
gcc-arm-none-eabi` (arm tools needed for pico-ice; nodejs for web). On
Linux the posix builds use `clang++` when it is there, `g++` otherwise:
the kernel built by g++ runs 10 to 40 % slower (measured with g++ 14 and
clang 18 on x86-64; 2 to 3 times slower before 2026-12-11, see
`PITFALLS.md`). The static builds are still made by `musl-gcc`.

## Making the manuals (Markdown and PDF)

The sources are the chapters, `docs/en/NN_NAME.md` and
`docs/fr/NN_NAME_fr.md`, in the order of `docs/CHAPTERS`. The files of
`docs/en/dev/` and `docs/fr/dev/`, this one included, are not chapters:
they stay on GitHub and are in no manual.

1. The list of the words, after adding or describing one (it asks the
   built interpreters, the web one too, so that needs node):

   ```
   ninja posix web
   python3 tools/words_reference.py
   ```

   It names the words of `tools/words_fr.txt` whose French is missing or
   out of date, with the number to write there.
2. `MANUAL.md` and `MANUAL_fr.md`, after any change of a chapter
   (`ninja posix` fails when they are out of date):

   ```
   out/posix/lugforth -e include tools/make_manual.fs -e make-manuals bye
   ```

3. The two PDF, `docs/lugforth_manual.pdf` and
   `docs/lugforth_manuel.pdf` (git ignores them, each release carries
   them):

   ```
   sh tools/make_pdf.sh
   sh tools/make_pdf.sh --fr
   ```

The PDF needs `pandoc`, the DejaVu fonts and a LaTeX engine:

- [Tectonic](https://tectonic-typesetting.github.io/), one program to
  put in the `PATH`. It fetches the LaTeX packages it needs the first
  time (a few minutes, with the network), then keeps them in its cache.
- or `xelatex`, as the release workflow does: on Debian and Ubuntu,
  `apt install pandoc texlive-xetex texlive-latex-recommended
  texlive-latex-extra lmodern fonts-dejavu`.

`xelatex` is taken when both are there; `PDF_ENGINE=/path/to/tectonic`
chooses. `pdflatex` does not do: the manual uses the fonts of the system
and characters out of its tables.

The look is in two files. `tools/pdf_header.tex` has the colors (the
`\definecolor` lines at the top), the bands, the titles and the code
boxes. `tools/pdf_style.lua` writes the cover, the contents and the
tables with these commands. To see the LaTeX itself, give a name that
ends with `.tex`: `sh tools/make_pdf.sh /tmp/manual.tex`.

## Tests

Tests run as part of the platform build (e.g., `ninja posix` compiles
and runs all POSIX tests). There is no separate test command.

To run tests manually after building:
```sh
out/posix/lugforth common/all_tests.fs   # run all common tests
out/posix/lugforth common/base_tests.fs  # run a single test file
```

Each test file in `common/*_tests.fs` defines words prefixed `test-`.
The testing framework (`common/testing.fs`) discovers and runs all
`test-*` words in the current vocabulary using `run-tests`. Key
assertion words: `=assert`, `assert`, `<assert`, `>assert`.

## Architecture

### C Kernel + Forth Bootstrap

The system is a threaded-code interpreter written in C with
platform-specific extensions, bootstrapped by Forth source files
compiled into the binary as C headers.

**C layer** (`common/`):
- `primitives.h` — the cell types, the C macros (PUSH, DROP, DUP,
  PARK/UNPARK, THROWIT) and every primitive, in five lists: the kernel
  (tier 0), tier 1, tier 2, DO and the loops, the floats. Each word that
  can be said in Forth has `FORTH("...")` lines above its C entry;
  `tools/primitives_doc.fs` makes `lib/didactic.fs` and
  [PRIMITIVES.md](../PRIMITIVES.md) from them
- `common/interp.h` — the interpreter loop using GNU computed-goto
  dispatch (`goto **(void **) w`)
- `core.h` — dictionary lookup, number conversion, word header layout
- `bits.h` — cell size helpers
- `calls.h` — foreign-call opcodes

Each platform defines `PLATFORM_OPCODE_LIST` (its own C macros for
platform-specific opcodes) and `VOCABULARY_LIST`, then `#include`s the
common headers. For example, `ports/posix/main.c` (actually
`ports/posix/interp.h`) adds `DLSYM`, `ERRNO`, and
`CALLING_OPCODE_LIST`.

**Forth bootstrap layer**: Forth source is never loaded at runtime from
files — it is compiled into the binary as a C `const char[]` header
using `tools/importation.py`. For POSIX: `ports/posix/posix_boot.fs` →
`out/gen/posix_boot.h`.

Boot sequence (platform e.g. posix):
1. `common/phase1.fs` — core Forth words (control flow, recognizers,
   vocabularies, floats, structures)
2. Platform-specific `ports/posix/posix.fs` — POSIX syscall bindings
3. `common/phase2.fs` — higher-level utilities, code generation, locals,
   case
4. `common/phase_filetools.fs`, `common/phase_desktop.fs` — file I/O,
   desktop integration
5. `common/layers.fs` (posix and windows, before `autoboot.fs`; rpi and
   dos, after it) -
   moves the
   words that are not in the Forth 2012 standard out of `forth`, into
   the vocabularies `lugforth`, `shell` and `apps`; see "Layers" below
6. `common/fini.fs` — transfers builtins into dictionary, sets up
   save/restore baseline, executes autoboot xt

### Layers (posix, windows, rpi, dos and web)

`common/layers.fs` runs at the end of the posix boots, once every word
is defined. `layer{ names }layer` moves each named word, by name, from
the list of `forth` to the current vocabulary (all the words of that
name, the oldest first, so that a newer one still hides an older one):
compiled code keeps its xts, only the names the interpreter finds
change. The three layers are sealed vocabularies (head 0, flag 2 on
their pseudo-header so that `order` does not show them as chained).
`layers-all` links the end of the list of `forth` to `lugforth`, its end
to `shell`, and that one to `apps`; `layers-base` cuts the three links.
The search order itself does not change (`only forth` is `FORTH`, as the
standard wants), which keeps the Forth 2012 suite and the vocabulary
tests as they were.

The C primitives that are not standard are declared with `XL`/`YL`
(`common/primitives.h`): their vocabulary is `LUGFORTH_VOC`, `forth`
by default. `ports/posix/main.c` sets it to `lugforth` and adds
`V(lugforth)` to its `VOCABULARY_LIST`: the fork `lugforth-builtins` is
moved to `lugforth` like the Forth words. Other ports are unchanged:
their `forth` still holds every word.

`with-layers ( i*x xt -- j*x )` (`common/vocabulary.fs`, `execute`
except where layers.fs sets it) runs xt with the layers on, and turns
them off again after it if they were off and xt did not say `layers-all`
or `layers-base`. `included` and `include-file` use it, and so do the
loaders kept as strings (`| ['] evaluate with-layers ;` in `code.fs`,
`visual.fs`, `x11.fs`, `sdl2*.fs`, `httpd.fs`, `eval-copy`...). A bare
start (`lugforth`, `lugforth --gui`: `lay-bare`, set by `autoexec`)
keeps `shell` and `apps` only (`lay-start-mask`) from the first prompt
on (the `boot-prompt` hook). `lay-mask` is the state that is not
`layers-all` (bit 1 lugforth, 2 shell, 4 apps): `without` takes a bit
away. `ports/posix/autoboot.fs` sets `lay-bare` through `mark-bare`
(which drops the flag in a boot with no layers). The loaders of
`sdl2.fs` move their names to `apps` only where it exists.

`see` (`common/utils.fs`) has two hooks in `internals`, `'see-does` and
`'see-builtin`, set by `ports/posix/see.fs`. The C code of the primitives
is `ports/posix/see_source.h`: the opcode lists expanded again, to
strings, in the order of the table of builtins (`opcode-source`); empty
in `lugforth-mini` or with `-DLUGFORTH_NO_SEE_SOURCE`.
`common/layers_tests.fs` checks that `forth` holds the standard words
and the few listed beside them, and that every standard word is found
with the layers off.

The Pi boot loads it after `ports/baremetal/autoboot.fs` (whose
`boot-prompt` it hooks), then `ports/rpi/layers_start.fs` puts the Pi's
own words in the layers and sets `lay-bare`: every start there is a bare
one. `rpi` and `gfx` are in `apps`, so `also rpi` can be typed at the
prompt. The DOS boot does the same with `ports/dos/layers_start.fs`
(`dos`, `azerty`, `turnkey`... in `apps`, `md` and `rd` in `shell`), but
only a start with no program and no turnkey is bare: `dos-boot` sets
`lay-bare` from `argc` before the boot prompt. `tools/dos_test.py` sends
`layers-all` first.

Windows (since 2026.12.03.1) loads it at the end of
`windows_boot_extra.fs`, once every word is defined and before
`autoboot.fs`, as on posix; `ports/windows/layers_start.fs` puts the
words of the port in the layers (`windows` and `gui` in `apps`, `dir` in
`shell`, the console and `lib/` helpers in `lugforth`), and `main.c`
sets `LUGFORTH_VOC`. A bare start is `lugforth` or `lugforth --gui`, as
on posix. The loaders of `lib/` (`ed`, `writhdeck`, `sdl2`, `sdl2-ttf`,
`gui-load` in `ports/windows/windows_sdl2.fs`) go through `lib-include`:
the file is `required` (once) into `apps`, where the loaders are, so
that its words hide them; `order-keep` (`ports/posix/eval_copy.fs`)
gives the caller its search order and current back, even after a throw.
Before, the file was compiled in the current vocabulary, `sdl2` in the
console window, which the code of `ed` drops from the order: `ed-go not
found`. `gui-load` runs the body of the new `gui-load`, not its name:
`layers.fs` puts the loader in `lugforth`, searched before `apps`.
The web boot (since 2026.12.04.14) loads them from `ports/web/fini.fs`,
after `transfer forth` (`layers.fs` moves `transfer` to `lugforth`, and
the web transfers its builtins there) and before the scripts of the
page; `ports/web/layers_start.fs` puts the web words in the layers
(`web`, `colors` and the non-standard JS primitives in `lugforth`;
`graphic`, `console-colors` and the drawing shortcuts in `apps`) and
sets `lay-bare` when the page has no Forth script (`scripts#` is 0), so
that `terminal.html` starts bare and a game page keeps every layer.
`ports/web/dump_web_opcodes.c` sets `LUGFORTH_VOC` and `V(lugforth)` as
`main.c` does: the `XL`/`YL` primitives (and `CALL`) go to
`lugforth-builtins`. The whole boot text sits in a JavaScript template
string: no backtick in a file the web loads, even in a comment
(`layers.fs` had some). A loader written for posix that tests `[defined]
apps` now takes that branch on the web too (`ports/web/gl.fs` counted
its `previous` without it). The web loaders (`gfx`, `ui`, `sdl2-abc`,
`opengl`) and `included` evaluate through `with-layers`, as on posix:
at the bare prompt `web` and `vocabulary` are hidden. The EFI boot has
no layers.

A comment inside `layer{ ... }layer` is read as names to move: a `\`
there takes `\` itself out of `forth` (the Pi and DOS lists had one
until 2026.12.03.1).

### Error messages (`common/errors.fs`)

`throw` runs a hook (`'throw-hook`) before it unwinds the return stack:
`note-throw` copies the addresses above the frame of `catch` in a table,
`fault-trace`. `quit` and `included` then print the text of the code
and the words that hold these addresses (`definer`, the word of `see`),
without those of `internals`. `rethrow` passes an error on without
noting again: `evaluate`, `included` and `with-layers` use it.

A fault (bad address, division by zero) goes from the signal handler
to `catch` without running `throw`. In `ports/posix/faults.h` the
handler fills the same table: it looks for `ip` and `rp` among the saved
registers, as the compiler chooses which ones hold them. Checked on
x86-64 with clang, gcc (the callers can be missing) and the assembly
kernel, on arm64 and 32-bit arm under qemu; i386 is written, not tried.
ARM does not trap a division by zero: `DIV0_CHECK` of
`ports/posix/main.c` throws it. The Android app has the same code
(`faults_android.h` includes `faults.h` and adds a line to logcat),
tried in an x86-64 emulator: 341 of the 342 tests pass there, the other
asks for the layers of the C primitives, which the app has not. The
other ports and the Rust kernel give the text of a fault, not the words.
On the web a division by zero raises nothing.

A stack that fills up (`: r recurse ;`, `begin 1 again`) used to run
over the next one, then the dictionary, and Lugforth hung. In the POSIX
build and the Android app one page near the end of each stack is now
forbidden (`mprotect`, `forth_guard_stacks` in `ports/posix/faults.h`):
touching it is a fault,
turned into a throw (-5 return, -3 data, -44 floats). Nothing is checked
at each call, so it costs no time. Not guarded: the stacks of the
threads of `lib/pthreads.fs`, the Rust kernel, Windows, the web and the
boards.

### The place of the dictionary, and `restore`

`save` writes the dictionary with its addresses, so `restore` needs it at
the same place. The POSIX build asks `mmap` for 0x70000000 on 64 bits
(0x8000000 on 32). It was 0x8000000 until 2026.12.27.4: Linux puts the
heap of the C library anywhere in the first GB after the program, so the
place was taken in 1 or 2 % of the runs, and `restore` then jumped into
nothing (`ninja posix` failed now and then). The image now holds the
address too (fifth cell), and `restore` refuses one from elsewhere. An
image saved by an older version is refused.

### Floats: doubles or singles (`flt_t`, `common/bits.h`)

A port that defines `LUGFORTH_DOUBLE_FLOATS` has doubles on the float
stack where a cell has 64 bits; the others have singles.
`-DLUGFORTH_SINGLE_FLOATS` gives singles to the POSIX build. It is a
choice of the build, not of a running program. The boot finds the size
by itself (`/float`, 8 or 4), so the same Forth serves both.

- `f@ f! f, floats float+ fvariable fconstant fvalue ffield:` and the
  literals follow the size. `sf@ sf! sf, sfloats` are always 4 bytes in
  memory, `df@ df!` always 8.
- The words on arrays (`v+`, `vdot`...), SDL2 and OpenGL take singles:
  arrays made with `sfloats`, never with `floats`.
- Do not mix `f!` and `sf@` on one variable, nor compare with `f=` a
  value read by `sf@` and a literal: `0.9e x sf!  x sf@ 0.9e f=` is
  false with doubles.
- `f.` rounds to the last digit shown (it used to cut: `100e 1/f f.`
  gave 0.009999).
- With doubles `fconvert` calls `strtod`, without the decimal point,
  which depends on the locale.

Speed, POSIX x86-64, doubles against singles: `f* f+` in a loop about
the same, `sf@ f* sf!` some 25 % slower, `fsin fsqrt` up to 45 %; the
cloth (`cloth-step-forth`) shows no difference beyond the noise.

### The `importation.py` Tool

`tools/importation.py` is the build-time preprocessor. It:
- Resolves `needs filename.fs` directives (like include-once for Forth
  files)
- Resolves `#include "file.h"` in C/C++ files
- Performs `-D` string substitutions (e.g., `VERSION`, `STABLE_VERSION`)
- Performs `-F` file-content substitutions (e.g., `REVISION`)
- Can emit C headers wrapping the assembled content (`--name`,
  `--header` flags)

### BUILD Files

`configure.py` evaluates `BUILD` files (Python DSL) to generate
`build.ninja`. The root `BUILD` calls `Include('ports/posix')`,
`Include('ports/esp32')`, etc. Each platform `BUILD` uses functions like
`Importation()`, `Compile()`, `ForthTest()`, `Alias()`, `Default()`.

`ForthTest(target, forth_binary, test_file)` runs a Forth test by
executing `interp forth test` and capturing output to `target`.

### Platform Structure

- `common/` — shared Forth source and C headers used by all platforms
- `editors/` — `ed` (shared by posix, windows, efi, rpi, gforth);
  `writhdeck` is in `lib/`
- `ports/posix/` — Linux/macOS: C entry point, POSIX bindings, sockets,
  X11
- `lib/` - libraries left out of the binary, read on demand from any
  folder (`lib-needs`, `ports/posix/lib_path.fs`): tic80, pthreads,
  httpd, telnetd, web_interface
- `ports/esp32/` — Arduino `.ino` + C++ builtins; optional extensions in
  `ports/esp32/optional/`
- `ports/pico-ice/` — RP2040-based FPGA board
- `ports/web/` — JavaScript/WASM target
- `ports/tic80/` — wasm32 module for the TIC-80 console (wasm3),
  sandboxed: see PORTS.md
- `ports/windows/` — Win32 build via MSVC cross-compilation from WSL
- `tools/` — build-time Python scripts
- `docs/pages/` — the GitHub Pages site (Markdown, built by
  `tools/make_pages.py`); `attic/oldsite/` — the documentation website
  inherited from uEforth (see its README); `docs/en/dev/` — these notes

# Pitfalls learned the hard way

Read before touching Forth sources, the loaders, the web build or a new
platform. Part of [README.md](../../../README.md).

## C kernel and build

- GCC and `setjmp`: with the `setjmp` of the fault handlers inside
  `forth_run`, gcc stores `ip` to memory at each `NEXT` (2 to 3 times
  slower). `ports/posix/faults.h` does the `setjmp` in a function around
  `forth_run` for gcc; clang keeps it inside, where it is faster. The
  vectorizer of gcc has to be off too (`configure.py`). The ports with a
  `faults` of their own (Windows, DOS, EFI, Pi, Android, ESP32) still
  have the `setjmp` inside.
- `out/gen/static_syms.h` (made by `tools/static_syms.py`) lists the C functions of a
  static binary, from the `.fs` sources: a missing one is a crash at
  boot, in a loop of faults. `ports/posix/BUILD` must name those sources
  as dependencies.

## Forth, loaders and SDL2

- Windows has a `posix` vocabulary too (`windows_sdl2.fs`, for SDL2),
  without most POSIX words, and boots with `autoboot.fs` and `ui.fs`:
  `DEFINED? posix` does not tell the systems apart.

- Haiku: SDL changes the current folder to the one of the executable
  when it opens. `gui-open` (ports/posix/autoboot.fs) comes back; a
  program that loads `sdl2` from a terminal still moves.

- With a render target set (`SDL_SetRenderTarget`),
  `SDL_GetRendererOutputSize` gives the size of the texture, not of the
  window. And on Haiku window events are handled in another thread: a
  resize while a target is set uses OpenGL from there ("UnlockGL is
  called from wrong thread") and stops the program. The console window
  gives the target back while it reads events (`gfx-release`,
  `gfx-take`). SDL's software renderer is no way out on Haiku: the
  window froze at the first resize.
- In a loader (a colon definition compiled at boot), a name such as
  `sdl2` or `sdl2-mixer` written outside the evaluated string is bound
  to the loader that existed then: running it again reloads everything
  and creates a new empty vocabulary. Put such names in a string run by
  `evaluate`.
- A control structure (`if`, `do`, `begin`) outside a definition works
  since 7.0.11.11 (`common/interpret_control.fs`), but not on esp32,
  pico, pico-ice, gba boots. `2swap`, `0>` and `within` do exist
  (`common/ansi_compat.fs`).
- Locals declared with `{ }` inside an `if` branch corrupt the return
  stack when the branch is skipped (a silent -9); declare them at the
  top of the word or use values.
- `dump-file` takes the data first and the file name last.
- A nested `( ... )` inside a stack comment closes the comment at the
  first `)`: `( optional xt ( n -- ): text )` leaves `: text )` to be
  compiled, which started a definition and gave "n NOT FOUND" when
  `sdl2` loaded (found while adding `render-hook`). Write
  `( xt, n -- : text )`. `ninja posix` does not load `sdl2`, so run the
  SDL tests after touching `ports/posix/sdl2.fs`.
- A `render-hook` (see `examples/music/fm`) adds into `mix`, which holds
  4096 cells: never ask it for more samples than that (`latency` is
  2205, and a test that calls `fm-render` directly stays under 4096 or
  it overwrites the memory after `mix` and fails in unrelated tests).

- **r| copies** (changed 2026-10-13). `r"`, `r|` and `r~` used to keep,
  in a definition, the address of the text they were read from, not a
  copy. That is fine while the text stays: the boot text lives in the
  binary. It is wrong for a file read with `include` or `needs` (freed
  after loading: a lazy loader such as `: sdl2 r| ... | evaluate ;`
  found garbage later, seen as "he NOT FOUND" in lugforth-mini), for a
  line typed at the prompt (overwritten by the next line) and for a
  string evaluated then freed. Now `r-copy` (an `internals` variable,
  set to -1 by `common/fini.fs` at the end of the boot) makes them copy
  their text exactly as `s"` does; during the boot they still keep
  addresses, so the boot costs nothing more, and on ESP32 or Pico only
  what the user defines later is copied. `include-file` also keeps the
  text of a file alive when an address was taken (`src-ref`), which only
  happens if `r-copy` is 0. Test: `test-r-copy` in
  `common/ansi_compat_tests.fs`. **To go back** to addresses only:
  delete the line `-1 r-copy !` in `common/fini.fs` (the rest is then
  inert; `include-file` still protects included files). Possible side
  effects to watch: a program that relied on `r|` giving an address
  inside its own source (none in this repository), and the dictionary
  use of the strings defined after the boot (a 60 KB `r|` is copied
  once).
- `ms` (`common/tasks.fs`) used to keep one CPU at 100% (a loop on
  `ms-ticks` with `pause`); on POSIX it now sleeps 1 ms between two
  `pause`. Other ports still busy-wait. In a program that polls (`key?`
  in a loop, a game or editor waiting for a key) sleep with `usleep`
  instead, which is in the `posix` vocabulary: `50000 usleep drop` for
  50 ms (see `wd-wait` in `lib/writhdeck.fs`). Also, the SDL console
  window only redraws in `key` and in `key?`, so a loop that never calls
  either shows nothing.
- lugforth ignores case. `SDL_Quit` (function) and `SDL_QUIT` (event
  constant) are the same name, so the function is bound as
  `sdl-shutdown`. Check new bindings for such collisions.
- FFI (`shared-library` + `sofunc`) passes cells only: no float or
  struct by value, no C to Forth callbacks (audio uses `SDL_QueueAudio`,
  not a callback).
- `beep` queues a whole tone, so beeps never overlap. `drum-hit`
  (percussive, 8 voices, `pitch-drop`) is mixed in Forth by `pump`,
  which `drum-hit`, `flip` and `delay` call through `audio-hook` and
  which keeps about 50 ms queued: a loop that never calls `flip` or
  `delay` gets no sound from hits. Web `drum-hit` is just a WebAudio
  node started at once.
- A `|` anywhere in an `r|` block (even in a stack comment like
  `( -- img | 0 )`, or a JS `||`) ends the string early and hangs the
  boot or the page ("ERROR: | NOT FOUND!").
- Locals declared with `{ }` inside a loop body break (silent "Error
  including"): declare them at the top of the word. `SDL_Color` works
  because it fits in one register.
- Every C call pushes a result, even `void` ones: `drop` it. `int`
  results need `sign-extend`.
- Lazy loaders are `: name r| ...source... | evaluate ;`, so the source
  must not contain `|`. They end with `gfx definitions` so user words
  land in vocabulary `gfx` and are not shadowed by library names
  (`px`...).
- `do` runs ~65k times when the count is 0: use `?do`. `roll`, `0>`,
  `2constant`, `within` do not exist. But `?do` only skips cleanly when
  `start = limit` (a count of 0); `start > limit` is not a safe skip and
  can run away (seen with `limit start dup * ?do`, where `start` is a
  squared value that can exceed `limit`) or corrupt memory instead of
  doing nothing: guard explicitly (`start limit < if ... then`) whenever
  start could legitimately exceed limit, don't rely on `?do` for that
  case.
- A `{ }` local named the same as a builtin word (e.g.
  `{ pat trk anchor from to }`) silently shadows it for the rest of that
  word: `from 1+ to et-c` then just pushes two numbers instead of
  assigning, with no error at all (`et-c` quietly keeps its old value).
  Found in `examples/music/gfx_pianoroll.fs` (a local called `to` broke
  its own `to et-c`, making a drag-to-extend-a-held-note gesture always
  extend back to column 0). Avoid common word names (`to`, `over`, `n`,
  ...) for locals; when a word misbehaves with no error at all, grep its
  own local list against the word list first.
- Web: `JSWORD:` bodies also live inside an `r|` block, so no `||` in
  the JS. `flip` must `yield` (it waits for requestAnimationFrame).
  `bye` on the web build throws `objects[op] is not a function` (already
  true for stock `terminal.html`), so the page is inert afterwards: the
  breakout page shows a "Play again" button that reloads.
- Real mouse events are converted to logical pixels by
  `SDL_RenderSetLogicalSize`; injected ones (`SDL_PushEvent`) are not.
  `pressed?` reads the state once per `events`, so a sub-frame tap is
  missed on POSIX (the web version also catches it).
- A word of your own named like an sdl2 word (`draw`, `text`, `box`,
  `line`, `step`...) hides it for the code defined after, and `sdl2`
  comes first in the search order, so your later calls to the name run
  the sdl2 one: on the bare-metal boots `draw` (images, `img x y --`)
  gave "stack underflow" in gfx_mouse_test.fs while POSIX was fine. Use
  `paint`, `render`... for your own.
- A game word named like an `sdl2` word is shadowed on DOS and on the
  web, though POSIX runs it: `frame` (draws a rectangle) made the
  pac-man loop hang in DOSBox (black screen) and `font` is a risk too.
  Prefix the names of a game (`pm-`) or pick unusual ones, and try the
  game in DOSBox (`make -C ports/dos stage`), not on POSIX only.
- Test tricks: `SDL_RenderReadPixels` to check pixels, `SDL_PushEvent`
  to fake input, Xvfb + `xdotool` for a real pointer, headless Chrome
  over CDP for the web page (needs http, not `file://`:
  `cd out/web && python3 -m http.server`).
- `[char]` is compile-only: fine inside a `:` definition, but used
  directly (e.g. in a top-level `create ... [char] C , ...`) it throws a
  silent stack underflow with no message. Use plain `char` outside a
  definition.
- After `sdl2` (and `sdl2-mixer`, ...) finish loading, `posix` is no
  longer in the search order for the code that follows (the loader's own
  `previous`s remove it): a plain example that wants `sysfunc`/`sofunc`
  directly (e.g. for its own `mkstemps`) needs its own `also posix`
  first, same as `sdl2_abc.fs`'s loader does internally. **Danger**:
  that `also posix` stays in effect for the rest of the file and can
  shift the search order enough that a later word of yours with a common
  name (`remember`, ...) gets shadowed by an unrelated word already
  defined in `forth`/`internals` (e.g. `common/filetools.fs` has its own
  `remember`, for `rm`/`reset`). Calling the wrong word silently
  corrupts state instead of raising a normal error, and the symptom is a
  bare "Error including" with no message, from wherever the corrupted
  stack/memory is next touched, not from the real call site
  (`ports/posix/faults.h` also converts a real
  SIGSEGV/SIGBUS/SIGFPE/SIGINT into the same silent throw, so check with
  `gdb -batch -ex run -ex bt` first: a clean process exit, not a caught
  signal, points at exactly this). Once found in
  `examples/music/gfx_pianoroll.fs` (its own `remember` collided this
  way, only visible when the app was launched with a cwd where
  evaluation order happened to expose it), the fix was to rename the
  word (`key-remember`). Give any word defined after `also posix` a name
  unlikely to already exist (or check with `see`/a fresh vocabulary).
  Better: end the part that needs it with `previous`. `posix` goes on
  into `forth`, so on top of the order it also hides the words of `gfx`
  under any word of the same name in `forth`. Met again on 2026-12-05:
  the piano roll run from `ui_live.fs` found the `run` of ui_live
  instead of its own, and Run ran the whole text again and again (no
  window, a CPU at 100%). The two posix parts of the piano roll now end
  with `previous`.
- Testing with Xvfb + `xdotool`: `xdotool mousemove --window <id> x y`
  is window-relative and immune to the window's on-screen position,
  unlike plain root coordinates with `import -window root` (a window is
  not always at 0,0: check with `xdotool getwindowgeometry`). A `click`
  (down+up in one call) can be faster than a frame and get missed; a
  separate `mousedown`/`sleep 0.2`/`mouseup`, with the pointer already
  settled a moment before, is reliable. A screenshot taken right after a
  click can show the pre-click frame (redraw lag): re-screenshot, or
  check side effects (a growing recorded audio file, a written test
  file) instead of trusting one image.

## More traps and test tricks

- Found while porting eForth Windows and the editors (2026-10): an `if`,
  `begin` or `do` at top level (outside a definition) does not work, no
  error: `s" --x" option? if false to flag then` ran its `then` part
  every time, which silently switched off the animation of
  `gfx_2048.fs`. Put it in a word. `<# #s #>` takes a double, as in ANS
  since 2026.10.27.2 (it took one cell before, as in eForth): write
  `n 0 <# #s #>`, or `s>d` for a signed number. `include` is relative to
  the file that includes, not to the working directory. `b@` and `b!` in
  `ed`/`writhdeck` take a position in the text, not an address.
  `ms-ticks 1 or rand-seed !` seeds `random` ( n -- r ); `rnd` does not
  exist.
- Look at the real thing: this machine can have an X display
  (`echo $DISPLAY`). Run the program, `xdotool windowfocus`, press a key
  with `keydown`, a short `sleep`, `keyup` (`xdotool key` is faster than
  a frame and is missed by `pressed?`), and
  `import -window $(xdotool search --name TITLE | head -1) shot.png`. A
  slowed down copy of an animation (3 s instead of 0.2 s) makes it
  visible in screenshots. Do not `pkill -f` a pattern that appears in
  your own shell command line.
- A Makefile that checks results: `examples/utils/inference/Makefile`
  runs scenarios, prints the facts and greps the expected ones (`-> OK`
  or `-> FAIL`). Strip `\r` from the output of lugforth before grepping.

- Web (ports/web) traps met 2026-10-22, plus the next ones (keyboard of
  a phone): a JSWORD body must not declare a variable named `sp` (it
  shadows the stack pointer: the word runs but does not pop its
  arguments); `[defined] x [if] ... [then]` inside a colon definition
  breaks the web interpreter (wrap whole definitions at top level); a JS
  source with a literal non-ASCII character is read as Windows-1252 when
  the page has no `<meta charset>` and the server sends none (use
  `'\u200b'`); a `keypress` handler that calls preventDefault on a phone
  stops the hidden textarea from getting the character. Test the web
  page with headless Chromium over CDP
  (`chromium --headless=new --remote-debugging-port`, python
  `websockets`, `Input.dispatchKeyEvent`,
  `Emulation.setDeviceMetricsOverride mobile`), after `ninja web` and
  from `out/web`.

- A page without `<meta charset>` served without an encoding reads a JS
  source in Windows-1252: no literal non-ASCII character in the web
  sources.
- On a phone, a keyboard that covers the page leaves the last line
  unreachable if there is nothing below it: add padding below the text
  (`context.KeepInView`).
- Do not `pkill -f` a pattern that appears in your own shell command
  line (it kills the shell); list the processes with `ps` and kill by
  PID.

## New platform ports (ports/gba): boot-chain gotchas

Full detail in `ports/gba/README.md`; short version, since these apply
to any new platform's `builtins.h`/`platform.fs`/boot-chain `.fs` file,
not just GBA:

- A word compiled into `internals` (via
  `also internals definitions ... previous`) instead of `forth` (via
  `forth definitions internals ... forth`, a bare vocabulary word being
  a search-order change, not a compile-target change) disappears once
  `internals` drops out of the search order: `' default-type` (or
  whatever) then silently finds nothing, and the "not found" error is
  itself unprintable at that point, since `type` is the very word not
  yet bound. `ports/pico-ice/platform.fs` gets this right; copy its
  exact idiom for a new platform's I/O setup.
- A `\` comment placed *before* the first `needs` line of a boot-chain
  **entry** file is unsafe: `\` and `(` are themselves defined by
  `phase1.fs`, not available before it is `needs`'d, and (unlike every
  other file's `\ Copyright ...` header) a non-Copyright comment there
  is not stripped by `tools/importation.py`, so it lands in the final
  boot text ahead of comment support existing at all.
- Every platform must define `ok` itself
  (`internals : ok ." <banner>" raw-ok ; forth`, matching
  `ports/posix/posix.fs`/`ports/pico-ice/platform.fs`); there is no
  default anywhere in `common/*.fs`. `common/fini.fs`'s last act is
  `execute` on the xt `autoboot.fs` leaves on the stack, then evaluating
  the bare word `ok` — forgetting to define it means `' ok` in a minimal
  `autoboot.fs` finds nothing, another silent crash.
- All three symptoms above are the *same* silent `SIGSEGV`, no error
  text, because whatever is missing is, transitively, `type`. If a
  from-scratch boot chain crashes with zero output, suspect one of these
  before anything else; `gdb -batch -ex run -ex bt` will just show a
  generic `forth_run`/`TIER0_OPCODE_LIST` frame either way, not the real
  cause.
- **The one that actually broke real hardware** (all four above only hit
  the POSIX simulator): a hand-written `crt0.s` for a new bare-metal
  target must copy `.data` from its ROM/flash image to its RAM runtime
  address, not just zero `.bss`. `.data` is where a C library's own
  internal state can live — with newlib, `_impure_ptr` and everything it
  points at (errno, malloc's bookkeeping) — and skipping the copy leaves
  that pointer pointing at whatever garbage was already in RAM. Nothing
  here calls newlib directly, but something in `forth_init()`'s own
  setup apparently does, and the result was a wild write through that
  garbage pointer, landing in video RAM: a real GBA/mgba screen stayed
  uniformly white with zero error output, reproduced with `forth_init()`
  alone, before any Forth text is ever interpreted. Standard fix,
  missing here until found: add
  `__data_load`/`__data_start`/`__data_end` symbols to the linker script
  and a copy loop in `crt0.s`, ahead of the `.bss` clear.
  `ports/gba/README.md`'s "Fixed, and confirmed booting" section has the
  full bisection trail. Separately: an emulator running much slower than
  real hardware speed (in this case, mgba under a GPU-less,
  shared-machine sandbox) can look exactly like this same bug in a
  screenshot taken too early — give it real wall-clock time before
  concluding the screen is actually stuck.
- **Ported while porting `examples/games/gfx_roguelike.fs` to
  `ports/gba/roguelike.fs`** (this Forth's `{ local }` locals and
  boolean chains have two more sharp edges, neither specific to GBA):
  - A boolean `and`/`or` chain of more than two terms needs one
    combinator *per pair*, not one per extra term: combining four flags
    needs three `and`/`or`s total (e.g. `a b or  c d or  or`), not two.
    Writing it one short leaves a stray flag sitting on the stack
    forever after — no crash at the call site itself, just a slow
    stack-depth leak that overflows later, arbitrarily far away, looking
    unrelated. Caught twice in the same file (two viewport bounds
    checks, each an `and` of two `or`s), the worse of the two called on
    every visible tile of every frame, overflowing within a few dozen
    frames as a bus error.
  - A `{ local }` declared **inside** a `do ... loop` body is unsafe:
    `common/locals.fs` implements locals with `>r` on the return stack,
    unwound only once, at the *enclosing word's* own `;`, not once per
    iteration — so a loop body that declares one leaks a return-stack
    cell every time around, silently corrupting the loop's own
    index/limit living on that same stack.
    `examples/games/gfx_roguelike.fs`'s original `draw-bar` sidesteps
    this by using a stateful `shade` word instead of a per-iteration
    local in its hearts loop; the fix when porting is either the same
    (leave the value on the data stack instead of naming it) or factor
    the loop body into its own word, called once per iteration, so it
    gets its own scope cleaned up at its own `;`.
  - Neither bug produces a repeatable crash on the very first call: both
    need enough iterations to overflow a stack, so they show up as a
    crash after N frames (N varying run to run, since it depends on
    incidental state like map layout) rather than immediately —
    misleading if you expect a deterministic reproduction. Bisecting
    with `." CHECKPOINT" cr` prints between suspect calls (same
    technique as the silent-`SIGSEGV` cases above) still finds them
    quickly once you know to look for this shape of bug, not just a
    missing/misplaced word.
  - **Once correct, it was unplayably slow: ~20s per redraw on real
    mgba**, confirmed by the user. A per-pixel Forth loop
    (`gba-dot`/`tint`/ `tile-pixel`, one interpreted word dispatch per
    pixel) is fine for a handful of static tiles (the boot demo) but not
    for 30000+ pixels a turn (the roguelike's full 30x18-tile viewport).
    Fix: move just the hot inner loop — one tile blit, one rect fill —
    into plain compiled C (`gba_blit_tile`/`gba_fill_rect` in `main.c`,
    two new opcodes), keeping everything above it (what to draw, camera,
    game state) in Forth; `platform.fs`'s `draw-tile-tinted`/`gba-box`
    kept their exact original names and stack effects, so nothing
    calling them had to change. General lesson for any future platform
    port on hardware this modest: budget for the hot
    pixel/byte-shuffling loop needing to be C, not Forth, once it runs
    per-pixel at any real resolution — full detail, with the exact
    numbers, in `ports/gba/README.md`'s "Performance" section.

## Traps met while working on writhdeck, the console and the line editor (2026-10)

- A `|` anywhere in an `r|` block ends it, **a stack comment too**:
  `( cp -- texture|0 )` in `sdl2_console_ttf.fs` made every lugforth
  hang at boot (the tests of every port hung, which is the sign). Write
  `texture or 0`. Same for `)` inside a `( comment )`: the text after it
  is compiled (`ERROR: ---- NOT FOUND!`).
- `>r ... r@` inside a word that has `{ locals }` reads the locals
  frame: results are garbage. Use a local or a `value`.
- `{ locals }` inside an `if` / loop body break (written inside a
  conditional it silently failed: writhdeck did not save). Declare them
  at the top of the word, even when it looks harmless.
- There is no `l@` (use `sl@`, signed, or `l!` to write), no `defer@`
  (the xt of a defer is `' name >body @`), no `bytes` outside
  `editor.fs`. `?do` with start > limit runs away: guard it.
- A word such as `: ttf-one ( i -- )` leaves a value under its work (the
  original used `dup`): replacing its first line must keep the stack
  shape (an underflow -4 only showed as `--gui: cannot open a window`).
- Words in `sdl2_console.fs` are compiled by `eval-copy` when the window
  opens, not by the build: `ninja posix` does not check them. Run
  `SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_console_tests.fs`
  after editing it, and look at a screenshot (Xvfb needs
  `xdotool windowfocus` before it types).
- In the `--gui` window `sdl2` is already loaded, so a program that says
  `sdl2` only selects the vocabulary: its words are defined in `forth`,
  under `sdl2`, and a name it shares with `sdl2.fs` or the console
  (`px`, `cols`, `margin`, `grid`...) finds the library word first (tetris
  was "game over" at once, digger did not start). From a terminal the
  first `sdl2` loads the words and ends with `sdl2 definitions`, so the
  program's words win. `gui-restore` (autoboot.fs) now ends with
  `also sdl2 definitions` to get the same. Also: a game that sets
  `3 to zoom` left it for the console, reopened after the game at
  3072x1920 (`con-open` resets `zoom`), and the automatic font size
  (`auto-size`) is now fixed when the window opens, no longer recomputed
  from the window size at each resize or full screen.
- A game that quits on the key down (Esc) closes its window before the
  key up: the up event goes to the console window, and `keys` kept Esc
  pressed, so the next game started and quit at once. The console
  `screen` now clears `keys`, `scans` and the typed queue (`keys-clear`).
- `SDL_Quit` then `SDL_Init` (every `close-screen` and `screen`) restart
  `ticks` from 0, but `last-flip` kept the old value: the first `dt` of
  the next game was negative, and `dt 16 < if 16 dt - delay` slept as long
  as the previous game had run (30 s after a long game, 2048 looked
  frozen). `screen` now sets `last-flip` itself. Any frame timing kept in
  a variable across two `screen` calls has the same trap.
- The console cursor, a key wait that polls (`key?`) and any state kept
  only in `con-key` freeze when a program polls: keep such state in a
  word that both `con-key` and `con-key?` call (`blink-tick`).
- Python in a heredoc: `\xc3` in a normal string becomes the character
  U+00C3, not a byte; write the real characters in the Forth sources
  (UTF-8), and read and write files with `encoding='utf-8'`.
- `tools/words_reference.py` finds constants with a regex on the source
  line: `11 35 os constant EAGAIN` (Linux and macOS values) has its own
  pattern; a new way to write constants needs one too, or the
  descriptions silently disappear from `docs/en/12_WORDS.md`.

## Adding words

A new C function looked up by `sysfunc` also goes in the table of
`ports/posix/main.c` (static build, see PORTS.md).

After adding words to the interpreter, build (`ninja posix web`) and run
`python3 tools/words_reference.py`: it asks the real interpreters for
their words and rewrites `docs/en/12_WORDS.md` (descriptions from
`attic/oldsite/*.html`, `tools/words_notes.py`, the stack comments of
the sources; add a note in `words_notes.py` for a word it leaves
undescribed).

Write the explanation of a new word in the source:
`: name ( stack ) ( what it does )` or
`: name ( stack )   \ what it does` on the same line, or `\ lines` right
above the definition. `words_reference.py` takes them (not from `*sdl2*`
files nor `_tests.fs`). Helpers with a common prefix (`le-`, `pg-`,
`hist`, `pool`) get a note per family (`PREFIX_NOTES` in
`words_reference.py`). The words of `sdl2` are written by hand in
`docs/en/09_GFX-words.md` (`docs/en/07_GFX.md` is the tour,
`docs/en/08_GFX-web.md` the web build): add a row there when a short word
is added in one of the three `sdl2.fs`.

## Layers (common/layers.fs)

- A bare `lugforth` starts without the layer `lugforth`: a test that
  types at the prompt (pty tests, `echo ... | lugforth` in a BUILD)
  sends `layers-all` first, or `use`, `internals`, `posix`... are not
  found. A file given on the command line and `-e` keep every layer.
- Two programs write `lugforth.ini` (the console window, `desk`): each
  keeps the lines it does not own. A third writer must do the same.
  The `lugforth.ini` of the EFI stick (`ports/efi/sound_ini.fs`) is a
  separate file of another platform.
- Opening a file of empty name fails on Linux, not on DOS: test the
  length before `open-file`.
- `{ }` locals have no `|` form: `{ | a }` takes `|` for a name and eats
  the stack. `common/utils.fs` is loaded before the locals exist.
- A new word that is not standard goes in a layer: add its name to a
  `layer{ ... }layer` list of `common/layers.fs`, or
  `common/layers_tests.fs` fails ("not standard, in forth").
- A loader kept as a string runs its text with
  `['] evaluate with-layers`, not `evaluate`: at a prompt without them its
  `only forth also posix` would find neither `posix` nor `{`.
- A word of `internals` is seen by every source that says
  `also internals` (the editors, the console): a helper named
  `count-words` there hid the one of writhdeck and broke its tests. The
  helpers of layers.fs are named `lay-...`.
- `layer{` moves every word of a name; done newest first, the older
  `+to` ended up on top and hid the newer one. It now moves the oldest
  first.

## Forth pitfalls hit again and again

- `b@` in the editor takes a *position in the text*, not an address.
- `{ locals }` inside a conditional or loop body break: declare them at
  the top of the word.
- A `|` inside an `r|` block ends it. `[char]` only inside definitions.
  `?do` with start > limit runs away.
- "Error including: file, line N: ... in a < b" tells the line and the
  words that were running (`common/errors.fs`). Pass on an error you
  only caught to clean up with `rethrow` (internals), not `throw`:
  `throw` notes the place again and hides the first one. When no word
  is named (a fault on a port without `fault-trace`), bisect with a
  scratch file using `.` prints.

- An opcode used by a shared Forth file must exist in every `main*.c`
  that loads it: the Android app has its own list
  (ports/android/app/native/main_android.cpp). `host-mac?` (used in
  ports/posix/posix.fs) was missing there in v0.5.0 and the SDL2 console
  stayed black, with no message; `host-haiku?` was missing again in
  2026.11.28.1. The opcodes about the system are now shared
  (`HOST_OPCODE_LIST`, ports/posix/host.h): put new ones there. For
  another opcode, add it to both mains, and try the APK on a phone
  (`adb logcat` shows nothing from the Forth side).
- A number or a structure offset of a system header is not written in a
  `.fs` file: `sysconst` / `host:` (posix.fs) and a line in
  ports/posix/host.h. The old hand written offset of `c_cc` was 16 where
  glibc has 17, unnoticed for months.

- A library shared by several games (`examples/graphics/gfx_spr.fs`) must
  not take short names a game may define: `cell` (a word of
  `gfx_tetris.fs`) changed in the middle of the test file and the
  rectangles of a sprite landed on its grid; its helper values are
  prefixed `sp-`. Say `1 cells` and the like, not `cell`.
- On the web, `color`, `box` and the other drawing words are the real
  ones only after `sdl2`. A file loaded first by `?run=a.fs,b.fs` that
  uses them without `sdl2` got the console graphics versions, which call
  `evaluate` each time: the page died after about fifty calls with
  `TypeError: objects[op] is not a function` and the Forth side printed
  nothing. Put `sdl2` at the top of such a library.
- A `( ... )` comment must end on the line where it starts: in an
  included file the next line is read as code (`STACK UNDERFLOW` or
  `NOT FOUND` on a word of the comment). A `)` inside it, even in
  `(tx,ty)`, ends it too.
- In interpret mode `s"` uses the space after `here`, so
  `here r@ cmove ... allot` to store lines of text one after the other
  leaves holes between them: copy to a buffer with a running pointer
  (`lr-row` in `gfx_loderunner.fs`).
## Web words in Forth files (2026-11-28)

* A backtick in a *comment* of any Forth file the web boot loads (a `~`
  in one with `r~` blocks) also breaks every page: the whole boot is a
  JS template string. `common/layers.fs` had some until it went to the
  web (2026.12.04.14). Check with `node --check out/web/lugforth.js`.
* A loader string compiled on demand (`gfx-tic80`, `abc-parser`) is
  compiled after whatever the user loaded: a word the user redefined in
  forth is the one it takes. `common/testing.fs` defines its own `>in`,
  so the `\` of tic80 read the wrong one in the tests (-9). Prefer
  words nobody redefines (`10 parse` rather than `source >in`).
* A `|` in a *Forth comment* inside an `r|` loader string ends it too
  (`( a n -- xt|0 )` in common/tic80.fs): on POSIX the rest is read as
  code, on the web the page stays blank with `objects[op] is not a
  function`. Test that the string holds no `|`.
* A `( ... )` comment ends at the first `)`: a nested `(0)` inside it
  leaves the rest as code (common/tic80.fs stopped with STACK UNDERFLOW
  at load). On the web, an `r|` string cut short shows `ERROR: | NOT
  FOUND!` at the prompt (sdl2.fs: `||` in its JS). The words of the
  web differ: no `allocate`, no files (`r/o`), no `0>=` anywhere.
* The body of a `JSWORD:` starts on the line after its arguments: on the
  same line it is read as an argument and the word does nothing.
* In a lazy loader (`: name r| ... | evaluate ;`) the JavaScript cannot
  contain a `|` either (`||`, `|0`), and one `previous` too many leaves
  an empty search order: the page stops with `objects[op] is not a
  function`.
* `fuse_web.js` rewrites the C of the opcodes with ordered text rules: a
  generic one placed first hides a specific one. `rshift` kept the sign
  that way until 2026.11.28.14 (`-1 u.` stopped the page).
* Cells have 32 bits and `m*/` results 64: what passes on posix (64 and
  128) can overflow. Compare the same inputs on both.

## Web include of a file in another folder (2026-11-29)

The web build copies the programs flat beside the page, and the site
serves them in a subfolder: `include ../name.fs` asked the server for a
folder above it. `included` (ports/web/utils.fs) now looks for such a
name beside the page, by its last part. Testing with `out/web` as the
root of the server hides this (`/../x` becomes `/x`): serve `out/` and
open `/web/terminal.html`.

## C calls and floats (2026-11-30)

`CALL0`..`CALL15` (common/calls.h) pass cells, so integer registers: a C
function that takes a `float` or `double` by value gets garbage. Bind the
pointer form (`glUniform4fv`, `glClearBufferfv`) or write a C relay.
Inside an `r|` loader, locals written `{: a | b :}` end the block at the
bar, and the whole boot then loops.

A local named `i` or `j` hides the index of a `do` loop in the same word:
`3 0 do ... i ... loop` then reads the local, with no error.

BCM2835 DMA (the Pi's sound): a channel copies a control block's
NEXTCONBK when it loads the block; linking the next one in memory while
it plays does nothing, and the chain ends there. Link before the start.

## Floats: the floating-point tests of the Forth 2012 suite (2026-12-23)

`ninja forth2012` now also runs `src/fp/` of the suite, through
`tools/forth2012_fp.fs` (Forth, as `tools/` asks; `paranoia.4th` is
left out, it hunts for minutes with single floats). Running them by
hand found, and 2026.12.23.8 fixed:

- `environment?` did not answer `FLOATING`, `FLOATING-EXT`,
  `FLOATING-STACK` nor `MAX-FLOAT`, so `ttester.fs` believed there were
  no floats and skipped its own float checks: a test file can pass by
  checking nothing.
- A literal with a `+` (`+0e`, `+1.5e`) was not a number.
- `>FLOAT` said true for `.`, `E`, `+`, `-` and `9 ` (a trailing
  blank). Only a text of blanks is 0; a blank anywhere else makes it no
  float. A sign alone may start the exponent (`2-1` is 0.2), and `d D`
  are exponents like `e E`.
- `F~` with 0 compares the bits: `+0` and `-0` differ, a NaN equals
  itself.
- `fconvert` scaled the digits in single floats, one `0.1f` product a
  digit: `3.14159265e` was 2 ulp off, `1e-30` 8. It now gathers and
  scales them in a double and rounds once. The same parser lives three
  times: `fconvert` in `common/core.h`, `fconvert` in
  `ports/rust/dict.rs`, `FConvert` in `ports/web/web.template.js`: change
  all three together.
- `DF@ DF! DFLOAT+ DFLOATS DFALIGN DFALIGNED DFFIELD:` and `REPRESENT`
  were missing. `DF@` and `DF!` are Forth in `common/ansi_compat.fs`,
  built from the bits with 32-bit arithmetic only, so the web build (32-bit
  cells) runs the same code; checked against C on 20 000 values.
  `REPRESENT` gives 7 exact digits, then zeros: the integer of 8 or 9
  digits made in a single float is already wrong.

With doubles (64-bit POSIX, since 2026-12-27) every test passes. With
singles three failures stay, written in `tools/forth2012_fp.fs`: `d>f f>d` of 52 bits, `1.00005E` read as 1.0000499, and
`1.00000005960464477550e0`, 1e-19 above a tie between two singles: the
double it is read into lands on the tie, which goes to even. gforth
(doubles) passes all three.

## C: signed overflow is undefined, Forth wraps (2026-12-23)

`+ - * negate lshift` and `+loop` overflow on purpose (Forth works
modulo 2^cell), and in C that is undefined behaviour: clang and gcc
wrap today, but may drop a test they think cannot fail. The kernel is
built with `-fwrapv` (`configure.py`, the Makefiles of dos, efi, rpi,
tic80, the Android scripts; same speed, measured). The builds of gba,
pico and esp32 come from their SDKs and do not have it yet. UBSan
(`-fsanitize=address,undefined`, then `common/all_tests.fs`) now finds
only what is meant: division by zero (SIGFPE becomes a `throw`), the
misaligned cells of the fault tests, `F>S` of an infinity.

## FROUND: a tie goes to the even integer (2026-12-23)

`FROUND` rounds to nearest, and 12.3.2 of the standard says which of two
integers as near: the one whose last bit is zero, so `2.5e` gives `2e`,
`3.5e` `4e`, `-2.5e` `-2e` (gforth does the same). Until 2026.12.23.5
it was `0.5e f+ floor`: 2.5e gave 3e, and 0.49999997e gave 1e (the sum
rounds up to 1). The Forth 2012 tests did not see it: `ninja forth2012`
did not run `src/fp/` then, and `ak-fp-test.fth` there stopped at `df!`
long before its `FROUND` lines, whose `2.5E` case is commented out
anyway. The calculator of
`examples/utils/rpn` keeps a half going away from zero, as calculators
do, in its own `f-round`.

## AppImage: a bundled library needs its own dependencies (2026-12-01)

The AppImage carried Debian 10's SDL2 libraries but not what they need:
`libSDL2` asks for `libsndio.so.7.0`, absent from Ubuntu, so `dlopen`
failed, `--gui` gave up and the catalog test of appimage.github.io saw
no window. `tools/make_appimage.sh --bundle` now follows the `NEEDED`
entries, leaving to the host what `tools/appimage_excludelist` lists.
The catalog starts the file with no argument, no terminal and no
network. To imitate a missing library on this PC, under Xvfb:

    APPIMAGE_EXTRACT_AND_RUN=1 bwrap --dev-bind / / \
      --ro-bind /dev/null /usr/lib/x86_64-linux-gnu/libsndio.so.7.2 \
      ./name.AppImage </dev/null >log 2>&1

## A word bound at boot must exist on the oldest glibc (2026-12-01)

`pthreads.fs`, loaded at boot, looked up `pthread_create` with `dlsym`.
Before glibc 2.34 it lives in `libpthread`, which the release build
(Debian 10, `-ldl` only) does not link: the boot failed and the tests of
the release workflow hung until their timeout. On a recent PC everything
passed. Load the library first (`dlopen` with `RTLD_GLOBAL`), and run
the release workflow by hand (it publishes nothing without a tag) before
tagging.

## readdir on an Intel Mac: dlsym gives the old one (2026-12-18)

On macOS x86-64, `dlsym("readdir")` gives the readdir of the old 32-bit
inode dirent, while the C compiler (`offsetof` in `ports/posix/host.h`)
describes the 64-bit inode one, read by `readdir$INODE64`: `d_name` was
read at the wrong place, file completion and the menus of the console
found nothing (five `lineedit_tests.fs` failed on an Intel iMac). The CI
runs on Apple silicon, which has only the new one. `posix.fs` takes
`opendir$INODE64` and `readdir$INODE64` when they exist (`inode64`).
Any other function of a structure that changed (`stat`, `fstat`) needs
the same if it is ever bound with `dlsym`.

The other tests of `ninja posix` that failed on that Mac: every binary
of macOS is position independent, so `restore` refuses the image of
another run, as on Termux (`ports/posix/BUILD` expects it there too);
macOS has no `timeout` (GNU), which `tools/lib_zip_test.fs` now uses only
when it is there; and `lugforth` and `lugforth-mini` run
`ansi_compat_tests.fs` at once in the same folder, so its temporary
files are named after `here` (`tmp-name`), which differs between them:
a slow VM made the race show.

## Touch on the web: the pointer stays, a key table goes stale (2026-12-04)

A finger that leaves the glass keeps the last place of the pointer
(`mouse-x`, `mouse-y`): a game that turns by the distance of the mouse
from the middle (the Raycaster) goes on turning. The touch pages switch
that off at the start (`LugTouch.tap`). Other limits met on the way:
a touch has no right button (Minesweeper: a FLAG toggle that turns the
tap into `down[253]` before the game sees it), and a stick must send the
keys that always work (arrows, `,` `.`), not the ones the player may
have remapped. A table of "was down at the last look" for `just` goes
stale if it is only updated where the keys are read: a key released in
another state is then missed at the next press. Take the snapshot of
all the keys at the end of every frame (`lr-snap`), and use a flag read
once a step (`cr-tap`) for a click that may have begun in another state.

## SDL2 keeps the X pointer while a button is down

A menu that runs a program on the button *press* must first pump events
until the button is up (`button-wait` in `sdl2_console.fs`). Else a `ui`
window, whose loop never pumps SDL, leaves the pointer grabbed: the whole
X session stops answering the mouse.

A C call bound with `sysfunc` or `sdl` always leaves a value, even a
`void` one: `SDL_PumpEvents drop`.

- A web page has 4 MB of memory in all (`HEAP_SIZE`, ports/web/web.template.js)
  and no `allocate`. A large `create ... allot` fills it, and the page then
  stops on "NOT FOUND!" for a word that is there. Size the buffers of a
  program to what it writes, share one if each is sent away at once (as
  `gl-buffer` does), and open every page that loads a file you changed.

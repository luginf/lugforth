# Ports and platforms: state, limits, what was tested

Android, Raspberry Pi, UEFI PC, the web console and the Game Boy
Advance. Part of [README.md](../../../README.md).

## Android (ports/android, not buildable here)

`MenuBar.java` is the bar of both consoles: Tab, arrows, Ctrl (sticky:
next letter is a control code; sends F9, which
`ports/posix/sdl2_console.fs` turns into `ctrl-next`; the web page does
the same through `lugkey('Ctrl')` in `ports/web/platform.fs`), a "⋮"
button for Examples/A-/A+/Help, and home. To check once compiled: the
Ctrl button on a real soft keyboard (letters may arrive as key events
rather than text input), and that nothing shows that Ctrl is armed (an
indicator would help).

## Android, IUP version (ports/android/build_iup_apk.sh) - 2026-12-13

A second APK, `org.lugforth.iup`: the `ui` words in native Android
widgets, through the Android driver of IUP (iup-go, the commit of
ports/iup/Makefile). One `libiupapp.so` per ABI holds lugforth
(`main_android.cpp` with `LUG_ANDROID_IUP`, entry `IupEntryPoint`), IUP
and the relay; the Java part comes compiled in iup-go's template APK,
repackaged by `ports/android/iup/pack.go` (NDK and Go only). Forth runs
on the main thread: `lug_wait` pumps the Java messages with
`IupMainLoop` until a callback queues an event. Rows wrap
(`IupMultiBox`, with two traps: EXPAND lost at the map, and RESIZE_CB
before the new width). Details and what was tested:
ports/android/README.md.

## Android, the start screen - 2026-12-26

A fourth card, always shown, leads to Lugforth in Termux: without the
app it says so and opens the F-Droid page; with it, it copies a command
and opens Termux. The APK carries lugforth for Termux (`assets/termux`,
`build_termux.sh`): the command reads it in the APK, installs it when it
is newer than the one of Termux (`ports/termux/install_apk.sh`), runs it.
Nothing is run in Termux from the app (`RUN_COMMAND` needs a permission
and a setting of Termux). The SDL2 version now renews the examples the
user did not change after an update (CRC of each, `Files.java`); the
IUP list runs its programs with `games-run` of `ui_games.fs`, which
gives the dictionary back. The desktop is apart there: it takes
`ui-newest`, `ui-onclosed` and the dialogs, so its words stay. Details:
ports/android/README.md.

## Termux (ports/termux) - 2026-11-03

The terminal Lugforth built inside Termux with `ports/termux/install.sh`
(`configure.py` then `ninja`, see ports/termux/README.md).
`configure.py` sets `TERMUX` (`TERMUX_VERSION`, `PREFIX` in
`com.termux`, or `sys.platform == 'android'`, Python 3.13 and later)
and then uses `clang++ -x c++` with `-Wno-missing-braces
-Wno-deprecated-register` (gcc gives neither), drops `-no-pie` for
`-fPIE -pie` (Android runs only PIE), and `llvm-strip` when `strip` is
missing. Under ASLR a `save` image no longer matches the code:
`filetools.fs` writes the code address of `dup` in the fourth cell of
the image and `restore` refuses an image whose mark differs (the
`posix_save_restore` test checks that refusal when `TERMUX` is set).
Checked on Debian with `TERMUX_VERSION` set (clang, PIE): `ninja
posix`, the editors, `blocks-editor` and pager pty tests. SDL2 under
Termux:X11 not done (unversioned library names).

Run on a phone on 2026-12-24 (arm64, Android 16, Termux 0.118.3):
`install.sh --test` passes, and `tools/editors_pty_test.py`. Android
lets nobody write in `/tmp`: the tests that need a file there take
`$TMPDIR` (`ports/posix/tmp_path.fs`, the word `tmp"`).

`lib/termux_api.fs` and `lib/termux_gui.fs` (Termux:API 0.54.1,
Termux:GUI 0.1.6) are described in `ports/termux/README.md`. What the
phone showed, some of it against `Protocol.md`:

- Connecting takes 0.25 s, a `termux-*` command 0.3 s.
- Colours are `$AARRGGBB`, not blue first as the document says.
- The plugin gives every view of a column the weight 1, so they share
  the height of the screen: `tg-made` puts it back to 0.
- `getVersion` answers, then also sends the event `invalidMethod` (a
  missing `continue` in the plugin); the value of that event is a
  string, not an object. An unknown method sends only that event, no
  answer: `tg-call` gives up after `tg-ms` and closes the connection.
- The lifecycle events have `finishing`, not `finish`. A view can be made
  only after `resume`: `tg-activity` waits for it.
- `setList` sends an `itemselected` nobody asked for, and `setText` a
  `text` event when they are on. `selected` is the text of the line, not
  its number.
- `aid` 0 is a good activity, only -1 is an error.
- `setTheme` colours only the text of the views made after it, and
  `setBackgroundColor` is a tint. The plugin is drawn for a dark page:
  the line chosen in a spinner and the outline of an empty box are always
  white. In a light page (`tg-dark!`) `tg-spinner` lays a label over the
  spinner, which `tg-wait` keeps up to date, and `tg-check` makes a
  switch.
- Ctrl+C in the terminal ends with "Error including": not a crash.
- The JSON writer must not use `<# #>`: the text of the caller may be in
  that buffer (a label showed 720 for 57%).

`ports/termux/lugtermux.c` is a library for the `ui` words, like
`lughaiku.cpp`: the functions of `lugiup.c`, `canvas.h` for the drawing.
`ports/posix/ui.fs` looks for its name beside `lugforth` and in the
system, before IUP, but not in `../termux/`: the tests build it on Linux
too, where it would hide the error "no library". How it works, and what
the phone taught:

- The widgets are kept here, in a tree. A change marks the widget;
  `flush` sends the changes when Forth waits for an event and the window
  is seen. The plugin makes no view in a stopped window (-1), and queues
  only 100 calls: a page is made again whole at its next resume.
- The picture of the canvas is shared memory: `addBuffer` passes its
  descriptor with the first byte of the answer, read with `recvmsg`.
  The false plugin answers -1 there: only the phone shows a canvas.
- The picture shared last must not be deleted: the plugin joins its
  descriptor to all its later answers (`LocalSocket` of Android never
  forgets `setFileDescriptorsForSend`). Once it is closed an answer
  fails ("Bad file descriptor") if its number was not taken again, and
  the connection ends, now and then. `drop_buffer` waits for a newer one.
- The `config` event (the phone turned) names no window.
- `getDimensions` gives 0 before the first layout, and may change after
  it: asked again 0.5 s later.
- A list is one text of many lines, the line found from the height of
  the finger: a view a line costs a call each. Its signs must be in the
  usual font, or the lines have different heights.
- In a light page the empty part of a progress bar cannot be seen: a
  slider is between two buttons.
- A menu is a panel over the page, in the same window, placed under the
  button by its margins (2026-12-27): Android puts a dialog in the
  middle of the screen and the plugin cannot say otherwise. The root of
  a window with a menu bar is a `FrameLayout`: the page, then the menu.
  `setBackgroundColor` only tints a background that exists: a button
  without text is behind the lines. The lists of the choices and the
  questions are still dialogs. Seen in the emulator (Android 11) with
  Termux:GUI built from its sources, light, dark and turned.
- A function missing here (`lug_area`) must not be exported: `ui.fs`
  then says so, or has a fallback.

`make -C ports/termux test` runs all without a phone: `fake/` has false
`termux-*` commands and a false `am`, which starts `mock_plugin.fs`;
`MOCK_PLAY=1` makes it click, type and touch. The tests of
`ports/iup/tests.fs` run there too, but the desktop.

Tried on the phone (2026-12-24):

- Used: the converter, Reversi (a move and its reply), `ui_draw` (a
  drawing by finger, the colours, a PNG saved); menus, questions, dark
  mode, the phone turned, two windows, a timer, away to Home and back,
  the window swept away from the recent apps.
- Only seen to open and show well, not really used: chess, Qaranta, the
  calculator, `ui_filer`, `ui_live`, `ui_widgets`.
- `install.sh` (2026.12.24.7): the library built, the old link removed,
  Reversi opened from the clone.
- `lugforth-games` (2026.12.24.8): the seven games opened from the list
  and closed by Back, a move at chess, the other language of Halebarde;
  Hexxataxx then Halebarde 8 times in a row.
- Not tried: the sound players, the permissions
  (location, camera, SMS).

## Bare-metal AArch64 (ports/rpi) and shared code (ports/baremetal)

`ports/baremetal` holds what the Pi and the PC (ports/efi) share:
screen.h (framebuffer, `sdl2` words in C), console.h, input.h,
font8x8.h, sdl2.fs, files.fs, allocation.fs, autoboot.fs;
tools/baremetal_*.py (disk images, assets, QEMU runner/test) serve both.
Hardware specific files stay in ports/rpi (start.S, usb.h, virtio.h,
sound.h, storage.h, fat.h) and ports/efi.

Mouse speed and desktop (2026-12-04): `input_rel` of input.h scales
relative motion by `in_rel_gain` (percent, 100 by default, the rest
kept), set by `MOUSE-SPEED!` on the Pi; the PC keeps 100 there and
applies its own `ptr_gain` before. The Pi now loads
`ports/efi/sound_ini.fs` too (`mouse-save`, `mouse = n` read at boot;
`snd-enable` is missing on the Pi, so the sound line changes nothing).
`desktop_bm.fs` needed `mouse-speed!`, missing on the Pi until then.
`examples/utils/desktop.fs` included with no `posix` loads
`desktop_bm.fs` instead. Checked under QEMU virt with a USB mouse behind
xHCI (gain 100 and 50, the ini written, the desktop drawn, Esc), not on
a real Pi. Under QEMU virt the disk needs `-global
virtio-mmio.force-legacy=false`, or every file word fails (error 5).

The QEMU targets of ports/rpi (`run`, `run-pi3`, `screen`, `gui`,
`breakout`, `roguelike`) attach `out/rpi/disk.img`, the files that
`make stage` puts on a card, made again when one of them changes;
`DISK=` runs with none. With no disk, `ls` says so instead of a bare
`ERROR` (`'ls-why` in common/filetools.fs).

`make -C ports/rpi test` builds
out/rpi/{virt/lugforth.elf,pi3/kernel8.img,pi4/kernel8.img} and boots
the first two under QEMU (`virt`, `raspi3b`), checking answers over the
serial line (tools/baremetal_qemu_test.py). Needs
`gcc-aarch64-linux-gnu picolibc-aarch64-linux-gnu qemu-system-arm` (apt,
installable in the cloud container). No OS, picolibc, PL011 console, MMU
identity map (needed: unaligned accesses fault with it off), faults
become THROW. Runs on a real 3 B and 4 B (2026-11-30); QEMU 8.2 has no
raspi4b. See ports/rpi/README.md. Graphics: `sdl2` short words on
the mailbox framebuffer (ports/baremetal/sdl2.fs, screen.h), keys from
the UART; `make -C ports/rpi breakout` plays
examples/games/gfx_breakout.fs in a QEMU raspi3b window (`BOARD=virt`:
virt with `-device ramfb`, set up through fw_cfg), `make test` checks
both by screendump. Text (font8x8), images (PNGs built in by
tools/baremetal_assets.py), keyboard/mouse (virtio-input on virt with
`-global virtio-mmio.force-legacy=false`, DWC2 USB HID on pi3; tested
through QMP input-send-event; split transactions for the high speed hub
of a real Pi 3 B/B+ written blind, worked on a 3 B 2026-11-30, QEMU's hub is full speed,
the boot report of usb.h is there to debug them from a photo; pcie.h
and xhci.h for the USB-A ports of a Pi 4, tested on virt with
qemu-xhci, the BCM2711 PCIe start written blind; their rings live in an
uncached 2 MB at __ram_end), sound
(sound.h mixer, virtio-sound on virt checked from a -audiodev wav
file; Pi 3 PWM+DMA, works on a 3 B; Pi 4 PWM1, works;
ABC tunes there play their V: voices together, mixer.h keeping the notes
in order of time), `sd-report` says how the SD card started,
`paste` (a whole file over serial, then Ctrl-D: multi-line strings
work). `make roguelike` runs examples/games/gfx_roguelike.fs. QEMU runs
a whole bcm2835 DMA chain at once: a looping chain hangs it (even
SIGTERM), so never start one blindly. Files: storage.h (Pi SDHCI/EMMC
polled, virt virtio-blk) + fat.h (FAT12/16/32, MBR or not, long names
read and written, mkdir/rmdir/chdir, dates from the clock), the standard
file words, so include/ls/cat work; autoexec.fs runs at boot.
tools/baremetal_mkdisk.py makes images (needs dosfstools mtools); make
test checks them afterwards with mtools and fsck.fat.

## Bare x86-64 PC, UEFI (ports/efi)

Decision (2026-10-18): no x86 port without UEFI (own boot,
VBE/Multiboot2 framebuffer, PS/2, AHCI/NVMe drivers and FAT on them):
too much work for a narrow target. If ever wanted, Multiboot2 through
GRUB is the shortcut. The pointer is kept in real screen pixels
(`in_mouse_rx/ry`) and drawn in `fb_cursor_flip` straight into the
framebuffer after the zoomed flip, so under `3 to zoom` it moves by one
pixel, not three (`mouse-x` still gives logical pixels). Not seen on a
real mouse yet. Known limits: OVMF never polls USB mice (no mouse under
QEMU, only on hardware: `n mouse-speed`, default 20 = 0.20 pixel per
count); no key releases from UEFI, the firmware repeat starts 500 ms
after the press (breakout stutters on the keyboard at first). Video
memory is write-combining: keep the `sfence` in `dcache_clean`
(screen.h). The console syncs at most every 100 ms during output
(console.h), else when waiting for a key: shorter shows editors' redraws
half done. `common/lineedit.fs` (history, Tab on words and files) and
`common/pager.fs` (stops output at each screenful, space/Enter/q,
`pager-off`) are loaded by both bare-metal boots and the posix ones. The
pager wraps `type`, `key`, `key?`, `prompt`; it acts only while `'tib`
is the console buffer (not in an included file), on a tty (posix) or
when `con-rows` is not 0; `q` is `-28 throw`, silent in `quit` (`ls` and
`cat` close their handle on a throw). tools/pager_pty_test.py checks the
posix side. The screen, input, sound and file opcodes are shared in
ports/baremetal/builtins.h (`BM_VOC` = rpi or pc, `input_flush` defined
by each main.c). Duplication left: the common part of the two
platform.fs (azerty, console-zoom, keys).

`make -C ports/efi test` builds out/efi/BOOTX64.EFI (gcc + gnu-efi) and
boots it under QEMU q35 + OVMF from a USB stick image (MBR + FAT32,
tools/baremetal_mkdisk.py), 132 checks (tools/efi_qemu_test.py, which
reuses baremetal_qemu_test.py). Needs
`gnu-efi ovmf qemu-system-x86 dosfstools mtools`. Stays in boot
services: GOP screen, ConIn keyboard (no releases: a key is held 120 ms
after its last press; the test uses `-device usb-kbd`, PS/2 does not
repeat), the stick's FAT through Simple File System (ports/efi/files.h,
same API as fat.h). Reuses ports/baremetal (screen.h, console.h,
input.h, font8x8.h, sdl2.fs, files.fs...), shared with ports/rpi;
vocabulary `pc` aliased `rpi`. Console and `fb_flip` (ports/baremetal)
draw in RAM and write only changed pixels, never read video memory;
mouse polled from the firmware pointers (untestable under OVMF, trackpad
may not be exposed). Speed on real hardware not measured yet. efi_main
is called SysV by gnu-efi's crt0 (NOT EFIAPI: it crashed); own libc in
libc.h (x87 math), setjmp and fault stubs in start.S (patched copy of
the firmware IDT). Sound: minimal Intel HD Audio driver
(ports/efi/hda.h, mixer shared in ports/baremetal/mixer.h with
rpi/sound.h), checked by the test through `-audiodev wav` with QEMU
intel-hda + hda-duplex (`make run` has them too, AUDIODEV=pa);
`sound-off` / `sound` keep the choice in lugforth.ini
(ports/efi/sound_ini.fs); not tried on a real PC. Booted from a real USB
stick (prompt, gfx_3d, roguelike work); ports/efi/README.md has the
steps (Secure Boot off, one-time boot menu). Other file systems:
`load-driver` (pc, files.h: LoadImage from a buffer, StartImage,
connect_all) and ports/efi/disk/drivers.fs (on the stick, NOT run at
boot) load EfiFs drivers from EFI/drivers/ (exfat_x64.efi, ext2_x64.efi:
read only, GPL, not in the repo). EFIFS=dir make test adds 7 checks
(exFAT and ext4 disks made with mkfs.exfat / mkfs.ext4 -d; exfatprogs
installs with apt). `volumes` / `n mount` (files.h, platform.fs) switch
the FAT volume of the file words (refused while a file is open, the old
volume flushed): tested with a second stick and a hot-plugged one under
QEMU, not on hardware. The efi test builds here with gnu-efi and ovmf
unpacked from `apt download` (no root):
`make EFIINC=<root>/usr/include/efi EFILIB=<root>/usr/lib OVMF=<root>/usr/share/OVMF/OVMF_CODE_4M.fd test`.
The dead key test is flaky.

## Terminals (Alt+F1..F4) on rpi and efi - done 2026-10-20

`ports/baremetal/term.h` (early: `term_cur`, `term_foc`,
`TERM_FOCUSED()`) and `term_run.h` (late: the scheduler). Each terminal
is another `forth_init` on its own heap (32 MB after the first; all the
interpreter state is in `g_sys` and that heap) and has its own screen
state, swapped by `term_save`/`term_load` (the `TERM_FIELDS` list:
console cursor/colors/`con_shadow`, `fb_back`, `fb_w`..., `images`).
`forth_run` returns to the main loop at each `pause`, where
`term_next()` picks the next terminal (cooperative: a loop that never
pauses holds the others). Shared and written by the focused terminal
only: `con_front`, `fb_front`, `fb_mem` (`con_sync`, `fb_flip`,
`fb_hw_open` return when not focused), the keyboard
(`getchar_timeout_us`, `console_extra_char`, `input_snapshot`...), the
serial output (`RAW-TYPE`). A focus switch redraws the whole screen
(`term_present`). Alt+Fn is caught in `input_key` (input.h, shared);
`term_poll` (in `RAW-YIELD`) reads the keyboard at each pause so a
program that never reads keys can still be left. Words: `term`,
`terminal`, `terminals` (ports/baremetal/terms.fs, 1-based). `bye`
outside the first closes the terminal (`term_bye`). `autoexec.fs` runs
in the first only. Traps: the opcode macro `X` clashes with an X-macro
list (use `F`); `also rpi` inside a colon definition compiles, it does
not search (use a helper defined after a top level `also rpi`); a word
the interpreter does not find does not abort the rest of the line (`v @`
with an unknown `v` faults on the garbage left). Tested: efi test
`terminals()` (10 checks) and by hand with a game left and found again;
rpi not built (no aarch64 toolchain). Not done: a status indicator of
the terminal number on the screen, sharing `cwd`, closing the first
while others live, F5+ terminals.

## Web (ports/web)

- The cells are 32 bits (the other builds have 64): a 16.16 fixed point
  product must go through `*/` (see `examples/games/gfx_raycaster.fs`).
  Pages are copied to `out/web` by `ports/web/BUILD` and must be served
  from there (`ninja web && cd out/web && python3 -m http.server`);
  `tools/make_pages.py` copies them to `demo/` on the site.
- `tiny.html` (2026-12-20) is not the Forth of `lugforth.js`: it runs
  `ports/tiny` (8 primitives) with `ports/tiny/tiny.js` (cells of 64
  bits, in two halves); the image and `core.fs` are made by
  `out/posix/lugforth`, so `ninja out/web/tiny.img` needs it. See
  `ports/tiny/README.md`.
- Web console, 2026-10-22: `graphic` and the drawing words typed at the
  prompt open a drawing area above the text (`S.layer`, `S.need` in
  `ports/web/sdl2.fs`; a fixed canvas and a spacer); a key press or a
  tap unlocks the sound; on a phone a hidden textarea takes the
  characters (`ports/web/platform.fs`), the prompt is kept above the
  keyboard (`context.KeepInView`), and the cursor is redrawn after every
  escape code. Checked in headless Chromium over CDP, on desktop and
  with an emulated phone; not with a real keyboard.
- Traps are in [PITFALLS.md](PITFALLS.md) (the stack pointer `sp`,
  `[defined]` in a definition, encoding, keypress).

### play.html: drop a program on a page (.38)

`play.html` reads the `.fs` or `.lug` (zip) dropped on it and lists what to
run (`catalogue.txt`, else `main.fs`, else every `.fs`). `run.html`, a
sandboxed frame, runs it: `include` reads from the dropped files
(`window.lugHost`, `web-fetch-start` in ports/web/utils.fs), and asks
`play.html` for what was not dropped (`gl_scene.fs`, `chess.fs`). Not
there: `open-file`, the shell, pictures and fonts from the files.

## TIC-80 (ports/tic80) - started 2026-10-27

A wasm32 module for the TIC-80 fantasy console. TIC-80 dropped its
pForth binding from its releases (nesbox/TIC-80#3133) because pForth
reads and writes the host's memory; here every address is an offset in
the module's linear memory, an access past it traps, and the only ways
out are the imports of the module `tic80` (`api`, `type`, `ticks`, the
math functions), whose addresses the host checks. No CALL, DLSYM, file
or task words.

- Build: `make -C ports/tic80` (clang with the wasm32 target and
  wasm-ld, no sysroot: `include/` and `libc.h` are the bits of a C
  library the kernel needs, with a first-fit `malloc` over
  `memory.grow`). Gives `out/tic80/lugforth-tic80.wasm` (about 75 KiB
  with the boot text). `-mcpu=mvp`; the memory may grow to 16 MiB
  (`--max-memory`), a limit in the module. The boot header is plain C
  (`importation.py --header c`).
- TIC-80 does not interpret the module: `make -C ports/tic80 c`
  translates it to C with wasm2c (package wabt), and TIC-80 compiles
  that with the wasm2c runtime in bounds-check mode (its
  `vendor/lugforth/`). First tried with wasm3, the interpreter TIC-80
  has for its wasm language: an interpreter running an interpreter, 25
  times slower than native Lugforth (1e6 DO LOOP: 1.3 s; boot 90 ms).
  With wasm2c: 13.5 ms (Lua in TIC-80: 10.5 ms), boot 11 ms.
- The inner interpreter switches on the opcode (`ports/tic80/interp.h`,
  as the MSVC build): wasm has no computed goto. A division by zero
  throws -10 (`DIV0_CHECK`); a forged xt or a stack pointer set anywhere
  stays in the module.
- Exports: `lf_init`, `lf_alloc`/`lf_free`, `lf_eval`, `lf_find`,
  `lf_call`, `lf_call1` (SCN, BDR, MENU take the row), `lf_depth`. The
  commands go through `'host`, read by `host-loop`
  (`ports/tic80/platform.fs`), which yields back to the host after each;
  the stack is emptied before each command, so a TIC that leaves cells
  shows in `lf_depth`. After a trap the instance is half way through a
  word: the host drops it.
- `api.h` is the list of the 56 API words, with the names and stack
  effects of TIC-80's pForth binding (`src/api/forth.c` there): EXITGAME
  and KEYPRESSED, not EXIT and KEY. TIC-80 keeps a copy of it.
- Test: `make -C ports/tic80 test` (node: boot, commands, API stack
  effects, traps). With a cartridge as second argument,
  `node ports/tic80/test_host.js out/tic80/lugforth-tic80.wasm cart.fth`
  loads it and calls BOOT and TIC. Checked 2026-10-27 with TIC-80's
  `demos/forthdemo.fth`, `demos/bunny/forthmark.fth` and
  `tests/conformance/probes/forth.fth` (334 API calls, no probe threw;
  in TIC-80, no divergence from Lua).
- Cells are 32 bits, as on the web.
- The same cartridges outside TIC-80 (2026.12.04.14): `gfx-tic80`
  (`lib/tic80.fs`, read on first use, POSIX and web) gives
  the drawing, sprite, map, text, input and time words of `api.h` with
  the same names and stack effects over sdl2, reads the sections TILES,
  SPRITES, MAP, FLAGS and PALETTE of the cart as it is included, and
  `tic80-run` calls BOOT and TIC at 60 frames a second in a 240x136
  window, 3 times its size. No sound or memory of TIC-80 there.
  `demos/forthdemo.fth` of TIC-80 runs unchanged, also as `lugforth
  forthdemo.fth` (a cart is known by `script: forth`);
  `examples/graphics/tic80_hello.fth` runs in both (checked with
  `test_host.js` and under Xvfb); the shapes follow `src/core/draw.c`
  (ellipses of Zingl, rows of sides, drawTile and drawSprite for flips
  and turns), not compared pixel by pixel with TIC-80. See
  `docs/en/07_GFX.md`.

## Game Boy Advance (ports/gba)

A prototype with a roguelike. See `ports/gba/README.md`; the boot-chain
traps met are in [PITFALLS.md](PITFALLS.md).

Since 2026.10.30.7 a second cartridge, `gba_magnoquill_boot.fs`: the
point cloud of `gfx_magnoquill.fs`, its maths in C in fixed point
(`GBA-MAGNO`), at about 20 pictures a second for 400 points under mgba
(checked there, not on a console). The linker script now has an IWRAM
section and aligns the ROM images that `crt0.s` copies; the roguelike
and the tile demo still boot after that (screenshots under mgba).

## ESP32: ABC tunes on a buzzer

`ports/esp32/abc.fs` (loaded after lib/abc.fs): `esp32-abc` evaluates
the reader on demand (its words go into a hidden vocabulary `sdl2` in
internals, which lib/abc.fs expects; only `buzzer`, `tone`,
`abc-play`, `abc-arp` and `tune-play` are put in forth). `N buzzer` sets
a passive piezo or a speaker on GPIO N (Arduino core 3: pin and Hz; core
2: channel 0 and milli-Hz, chosen by `DEFINED? ledcAttach`). A key on
the serial line stops a tune.

Voices: lib/abc.fs reads `V:n` (and `[V:n]`) when `voices?` is -1
(the ESP32 loader and POSIX sdl2_abc.fs set it; the web build skips
them): each voice has its own time, events carry `nv@`, `n-voices`
counts them, and the events are then not in time order. `gather` lists
the notes sounding at a tick (voices and chord members, voice 1 with
`melody-weight`) and when the list changes.

`abc-play` mixes up to 4 of them (voice n has slot n-1, so its wave goes
on from note to note; the volume of a voice is fixed for the tune,
`vol-unit` times its weight, and shared by the notes of its chord; voice
1 is a half-period square wave, the others a quarter-period pulse):
`mix-sample` adds 4 phase accumulators (24 bits, square waves) and
writes 128 + the sum as the duty of an 8 bit LEDC at 78 kHz
(`ledcChangeFrequency`, `ledcSetup` on core 2). The loop has no clock:
`mix-rate!` counts the samples made in 50 ms and the increments are made
from that. It runs blocks of 128 samples, reads `ms-ticks` between them,
and calls `pause` every 16 blocks (the watchdog of the idle task is a
risk on a C3, not tried). `abc-arp` is the first version: one LEDC tone,
the next sounding note every `slice-ms`. Tested in out/esp32-sim with
the `ledc` words stubbed (the simulator has no LEDC opcodes): 439 Hz for
440, four levels for two voices; not on a board. Traps: the namespace
tests of common/forth_namespace_tests.fs list the words of the esp32
boot, so a new word there means a new `out:` line; `abc-parser` is in
internals and its text does `also sdl2`, which has to be reachable when
it is evaluated; a `)` inside a ( comment ) of the text ends it and the
rest is run as code.

### ESP32: files, the editor, sending files

`/spiffs` is mounted by `platform.fs` (`SPIFFS.begin`, format if it
fails); `autoboot.fs` includes `/spiffs/autoexec.fs` (a key within 100
ms skips it) and `remember` keeps `/spiffs/myforth`. The `SPIFFS.`
words live in the vocabulary `SPIFFS` (`also SPIFFS` first). `ls` and
`cat` come from common/filetools.fs. An upload from the IDE keeps the
partition, a change of partition scheme or "Erase All Flash" does not.

`tools/board_put.py PORT file...` (called by the short names
`tools/esp32_put.py`, names under `/spiffs/`, and `tools/pico_put.py`,
names without it; or `--esp32` / `--pico`) sends files: DTR high and RTS
low when opening (a native USB port sends nothing without DTR, RTS high
resets a board with auto-reset: both gave a dead or vanishing port), a
wake-up of empty lines until " ok", then Forth lines: `hx` (parses a
hexadecimal token, writes its bytes with `write-file`), 90 bytes a line,
each line waited for until " ok" and the prompt "> " (a fixed wait after
each line made it 4 times slower). The prompt takes 200 characters a
line (`input-limit`, common/io.fs), which also cuts a long `s" ..."
abc-play` typed by hand; `r~ ... ~` does not continue on the next line
at the prompt, only inside a file. Tested against a pseudo-terminal that
answers like the board and in lugforth POSIX; the transfers of the
user's board work (a 30 KB file in a few seconds).

`ports/esp32/editors.fs` (in the boot): `ed` includes
`/spiffs/miniedit.fs`, which redefines `ed`, then evaluates `ed name`
(`lz-run`); `terminal-size`, `form`. The ed of the other ports
(editors/editor.fs, writhdeck.fs) was tried first: it compiles in the
simulator (it needs a `rpi` vocabulary with `mkdir`) but takes about 80
KB compiled and 140 KB while loading (the file read in memory, its r|
string copied, `eval-copy`'s copy, the code), and an ESP32-C3 had 71 KB
of `unused` left: "Error including" on the board. So
`ports/esp32/miniedit.fs`, a small ed of its own (about 6 KB compiled,
no ANSI vocabulary: it writes the escape codes itself, redraws only
when no key waits, reads the sequences ESC [ A B C D H F and ESC [ n ~).
Its editing is tested in out/esp32-sim by replacing `key` and `key?`
(only inside the word that runs it: the prompt reads with `key`
too); files words are not in the simulator, and were tried in lugforth
POSIX. Running on the board: the user's. Traps: `?do` needs (limit
start): `2dup < if swap ?do` after `a b`; `{ }` locals not in loops;
sending the 200-character limit to the simulator through a pipe cuts the
lines like the board does.

POSIX tunes (`lib/sdl2_abc.fs`) now set `voices?` too: the
MIDI file is made from the events sorted by time (an end before a start
at the same time) instead of groups of notes that start together, and
`tune-ms` is the end of the longest voice (`tune-end` in lib/abc.fs).
`test-voices` is in sdl2_abc_tests.fs. The web build now sets `voices?` too (WebAudio plays each note with its
own oscillator, so the voices sound together).

## M5Stack Cardputer (ports/esp32/cardputer) - started 2026-12-07

The ESP32 port builds for the Cardputer's ESP32-S3 (PlatformIO, board
`m5stack-stamps3`, `-DARDUINO_USB_CDC_ON_BOOT=1` so that `Serial` is the
USB-C port): `sh ports/esp32/cardputer/build.sh` after `ninja esp32`,
1.0 MB of flash, 50 KB of RAM. Never run on a board (none at hand);
testers are asked for. `options.h` repeated the `LUGFORTH_PLATFORM_IS_*`
block of `platform.h` (redefinition warning on every build): removed.
Step 2 (same day): `ports/esp32/cardputer.fs`, an ST7789 text console
(30 x 16, font8x8) over new SPI words (`SPI.begin`, `SPI.writeBytes`...,
vocabulary SPI); `cardputer_tests.fs` checks it against a pretend
controller in the simulator. Step 3: the keyboard of the original model
(`kbd-console`: matrix scan, two scans must agree, Shift, Ctrl, Fn layer
with arrows as Esc [ sequences), tested with a pretend matrix; layout
and pins from the M5Cardputer library (MIT). Step 4: the SD card
(`sd-init`, second SPI bus `SPI2`, mounted on /sd) and the speaker
(vocabulary I2S over the legacy IDF driver, `beep` of square waves,
stereo frames), both checked only in the simulator (the frames are
caught); the C words build against the real SDK. Next: the Adv's
TCA8418, ABC through the speaker. The pins come from the public
M5CardForth (https://github.com/ryu10/M5CardForth: ESP32forth 7.0.7,
LovyanGFX, no LICENSE file: read, nothing copied).

## Pico: ABC tunes on a pin

`ports/pico/builtins.h` now has the PWM words of the pico-sdk in the
vocabulary `pico` (`pwm_gpio_to_slice_num`, `pwm_set_wrap`,
`pwm_set_clkdiv_int_frac`, `pwm_set_gpio_level`, `pwm_set_enabled`;
`hardware_pwm` in CMakeLists.txt), and `ports/pico/abc.fs` is
`ports/esp32/abc.fs` with that hardware layer: `pico-abc` loads the
reader on demand, `18 buzzer` sets the pin, then `abc-play`, `abc-arp`,
`tone`. The mix is the same loop (4 square waves, 24 bit phases, a
calibrated sample rate from `ms-ticks`) written as the level of an 8 bit
PWM (wrap 255, divider 1, about 488 kHz); a plain tone uses a counter at
1 MHz (divider 125) and wrap 1e6/hz - 1. The board of the first tests is
a Raspberry Pi Pico of 2020 (RP2040) on a Cytron Maker Pi Pico V1, the
buzzer and the jack being on GP18. It was built here (the pico-sdk is
the submodule of ports/pico-ice; `ninja pico`) and the Forth part ran in
out/pico-sim with the `pwm_` words stubbed, and the sound was heard on
the board. Trap: a `)` inside a ( comment ) of the text evaluated by
`pico-abc` ends it, as for the ESP32.

`paste` (ports/pico/platform.fs, as in ports/rpi): the text up to Ctrl-D
is kept and evaluated at once, so a string over several lines or a line
of more than 200 characters works; tools/pico_evaluate.py uses it by itself
for such a file (a line by line send gave NOT FOUND on the second line
of an r~ tune). Tested against a fake board and in out/pico-sim, not on
a board.

### Pico: the mixer in C (ports/pico/mixer.h)

The mix of the ABC player is now made in C by an interrupt of a timer
alarm, every 32 microseconds (31250 samples a second), whatever the
Forth does: `mix_start`, `mix_slot` and `mix_stop` in the vocabulary
`pico`. A first version made blocks of 512 samples from a C loop, and
the 1 ms the Forth took between two blocks was heard as a tremolo (60
cuts a second); the interrupt has no gap. The interrupt stops by itself
128 ms after the last `mix_slot` (an error in the middle of a tune). The
pitches are exact (no calibration) and the sample rate is high, so high
notes alias much less. Each note also fades while it sounds
(`abc-decay`, 90/256 by default, 0 for a flat volume), and `0 to c-mix`
(hidden vocabulary) brings back the Forth loop. Tried in out/pico-sim
only (levels of a block compared with a Python copy of the loop; the
envelope values); the interrupt version was heard on a Maker Pi Pico V1: the tremolo of the block version is gone. Details in docs/fr/dev/ABC_fr.md.

### Pico: the YM2612 and the SN76489 in C (ports/pico/ym.h)

The words of `examples/music/ym2612/ym2612.fs` and `sn76489.fs` (`ym!`
`ym2!` `ym-patch` `ym-note!` `ym-freq!` `ym-on` `ym-off` `ym-render`
`psg-write`...) exist on the Pico with the same names and stack effects,
in `ports/pico/ym.fs`, loaded on demand by `pico-ym` (like `pico-abc`: the words are text in the image, defined only when asked, so the other programs do not see a `ym!`, which could be taken for the YM2149 of the AY), made from C primitives of the vocabulary `pico`
(`ym_reg`, `ym_patch`, `ym_start`...). The Forth emulator is 15 to 45
times too slow for a Pico (six channels cost 3.4 times real time on a
PC), so the chip is the same program in C: `ports/pico/ym2612_emu.h` and
`sn76489_emu.h`, copied from the Garvuino project
(github.com/luginf/garvuino, `arduino_sketches/libs/garvuino/`, same
author, Apache-2.0), where `tools/ym_host/` compares it with this Forth
emulator. `ports/pico/ym.h` is the glue, like `mixer.h`: a hardware
alarm of the timer makes one stereo sample every N microseconds
(`18 19 24000 ym-start`: GP18 left, GP19 right, the audio jack of the
Cytron Maker Pi Pico, 24000 samples a second), two PWM levels of 10
bits; the register writes of the Forth go through a queue of 256
entries the interrupt empties between two samples (at most 32). The
interrupt is on from `ym-start` to `ym-stop` and nothing stops it by
itself; `ym-load` gives the share of the CPU it took, in 1/10 %.
Counted for a Cortex-M0+ (Thumb-1 code under qemu-user): about 2750
instructions a sample with six channels and the PSG, 3450 with the LFO,
which is about 1.3 to 1.4 cycles each, so a Pico at 125 MHz does about
24 kHz with 70 to 90 % of the CPU for the interrupt (the Forth gets the
rest), and a Pico 2 does 44.1 kHz. Nothing was run on a board.

In the simulator `ym-start` and `ym-stop` do nothing and the writes are
applied at once; `ym-render` makes the samples. `sh tools/ym_pico_test.sh`
runs one register script (six channels, LFO, key off, pan, DAC) in the
Forth emulator and in `out/pico-sim` (`0 ym-hz !`, the native rate of the
chip): the six hashes of the frames are the same, so `ym!` on the Pico
gives the very samples of `ym2612.fs`. The SN76489 is not the same as
`sn76489.fs`: it follows the same counters but computes the mean of each
square over a sample from the toggle times instead of stepping every 16
clocks (correlation 0.90 to 0.995 with the Forth one on random scripts,
the difference is in the samples where an edge falls).

### Pico: USB MIDI in (ports/pico/midi.h)

The Pico is a USB MIDI **device** of the computer it is plugged into, on
the same cable as the console (a composite CDC + MIDI device, plus the
reset interface of picotool). `ports/pico/usb_descriptors.c` is the
descriptor file of `pico_stdio_usb` with the MIDI interface added; the
build sets `PICO_STDIO_USB_USE_DEFAULT_DESCRIPTORS=0` and
`CFG_TUD_MIDI=1`, and does not link `tinyusb_device` (that would turn off
the console's own `tusb_init` and background task).

`tud_midi_rx_cb` (run inside `tud_task`, in the background) puts the
channel messages in a ring; the Forth never calls TinyUSB itself. After
`pico-ym`: `midi-read ( -- status d1 d2 -1 | 0 )` and `ym-midi`, which
plays the notes on the six channels (a free one, else the oldest is
taken over) until a key is typed; note on and off, velocity 0, CC 120
and 123; channel 10 is ignored, the velocity too (no volume per note).
The patch must be loaded in the six channels first:
`examples/music/ym2612/ym_midi_pico.fs` does all of it. On Linux:
`aconnect -l`, then `aplaymidi -p <port> file.mid` or
`aconnect <keyboard> <port>`.

`sh tools/ym_pico_test.sh` also checks these words in `out/pico-sim`
(`midi_feed` stands for the computer). Built for the Pico and the Pico 2,
**not tried on a board**. A Pico as USB **host** (a keyboard plugged into
it) is not done.

### Pico: files in the flash (ports/pico/flashfs.h)

The file words of the Pico build (`REQUIRED_FILES_SUPPORT` in
`ports/pico/builtins.h`) are a small file system in the last 1 MiB of
the flash (offset from `PICO_FLASH_SIZE_BYTES`; a guard refuses it if
`__flash_binary_end` goes over). 256 sectors of 4 KB: sectors 0 and 1
hold two copies of the directory (magic `LFFS`, a sequence number, a
CRC32), the others hold data, chained like a FAT by a table `next[256]`
(0 free, 255 end of chain). 119 entries of 32 bytes (name 23 characters,
first sector, size). The files 0, 1 and 2 stay the console (`write` and
`read` of newlib: the Forth `type` is `write-file` on the fid 2); the
ones of the flash are numbered 10 to 13.

Writing goes through one 4 KB RAM buffer into sectors the live directory
marks free; `close-file` writes the directory into the unused copy with
a higher sequence number, so replacing a file is atomic and a power cut
leaves the old state (the mount takes the newest copy whose CRC is
good). Reading uses the XIP memory directly. Each sector is erased and
programmed with `flash_range_erase` / `flash_range_program` with the
interrupts off (about 45 ms and 7 ms), which stops the USB for a moment.
`ls`, `cat`, `rm` come from `common/filetools.fs` through `OPEN-DIR` and
`READDIR` (`ports/pico/bindings.fs` gives `read-dir`); `resize-file`
only accepts a size not larger and `flush-file` does nothing (the data
is written at close), so the blocks do not work. The heap of the chip is
180 KB (the boot with `phase_filetools.fs` takes about 17 KB more than
before).

In `out/pico-sim` the flash is an array of 1 MiB with the semantics of a
NOR flash (a write can only clear bits, an erase sets them to 1), kept
in the file named by `LUGFORTH_PICO_FLASH` between runs. Tried there:
create, replace, read, `ls`, `cat`, `rename-file`, `delete-file`,
`include`, the free sector count, 48000 bytes in one file, a name of 24
characters (error 22), a missing file (error 2), a file left open at the
exit (the old one stays), the files after a restart, and 10000 random
bytes sent by `tools/pico_put.py` (compared with the flash
image). Not tried on a board: the real erase and program calls, the USB
stalls, and whether a UF2 reflash keeps the files (it should: it only
erases the sectors it writes, whereas `flash_nuke` and `picotool erase`
wipe everything). A trap met on the way: the first version sent the
console `write-file` to the flash and the simulator crashed at start,
before the banner.
### Random tunes (examples/music/abc_random.fs)

A small generator of ABC text for the PC, the Pico and the ESP32. It
uses only `random` and `rand-seed` of common/ansi_compat.fs, whose low
bits give the same sequence on 32 and 64 bit cells: the seed 1234 makes
the same tune on the PC and in out/pico-sim. A tune is 12 bars in 4/4 of
the notes of one of ten keys (no accidentals to write: the notes are
steps of the scale of C and the K: line puts the sharps and flats),
three phrases of four bars from five progressions of chords (major or
natural minor), the last phrase ending V then I. Voice 1 is an arpeggio
of the chord in eighths and quarters, going up and down the root, third,
fifth and octave; voice 2 is, bar by bar and by a mode chosen for the
tune, a whole or two half chords, a bass of root and fifth, or four
quarters of the chord moving against the melody. The text goes in two
buffers (1600 and 1000 bytes) and the second is appended to the first.

The player is the one of the board. ports/pico/abc.fs and
ports/esp32/abc.fs call `halt?` every 16 blocks of the mix (and in the
arpeggio): the word given to `abc-halt-with` or, by default, a key on
the serial line. `random-music` gives its own word, which looks at the
button (`music-button`: GPIO with the pull-up, pressed when 0) and at
the keys. Written for the Pico and tried in out/pico-sim, where gpio and
pwm words are stubs: the button word returns true and sets the request,
a key ends the loop. On the PC and in the browser the player loops the
tune itself (`abc-loop`) and the keys are polled, any key asking for
another tune; the file loads `sdl2-abc` by itself when there is no
player. The browser page is `abc_random.html` (ports/web): its buttons type
`N web-tune` at the prompt (`abc_random_page.fs`: makes the tune of the
seed N, sends its ABC text to the page, loops it with `abc-loop`), and
the page draws the score in SVG itself (two staves, no beams) and shows
the text and a seed box. The buttons call `ensureAudio` inside the click
or touch: on Firefox for Android the sound did not start from the
`?run=` console, where nothing is touched before the tune starts, the
page loads with `lugNoKeyboard` so that the built-in phone keyboard does
not cover it. The console version stays
`terminal.html?run=abc_random.fs,abc_random_web.fs` (`abc_random_web.fs`
only calls `random-music`); tried in headless Chromium over the DevTools
protocol (the tune is announced, a key gives another one), the sound
itself not heard. `save-tune` is defined only where `w/o` exists, so not
in the browser. examples/music/abc_random_tests.fs reads 200 tunes with
the reader of lib/abc.fs (two voices, 12 bars each) and checks that a
seed gives the same text (`make -C examples test-ports`). Not tried on a
real button, nor on an ESP32 board. Traps met: `defined?` cannot be used
inside a definition (the conditional parts are compiled at the top
level); `?do` with a negative count runs away (`t+note` tests the octave
first); the Pico prompt cuts a line at 200 characters, which also cut a
long test stub.


## Pico 2 (RP2350) - 2026-12-05

`ninja pico` also builds `out/pico2/lugforth-pico2.zip`: the same
`ports/pico` sources, configured with `-DPICO_BOARD=pico2` (platform
`rp2350-arm-s`, the Cortex-M33 cores: single-precision FPU, and
Lugforth's floats are `float`; the Hazard3 RISC-V cores have none). It
needed:

- The pico-sdk submodule (shared with pico-ice) moved from 1.5.1 to
  2.3.1, the first line with the RP2350 being 2.0.0. With 2.x pico-ice
  failed to link: newlib's `unlink` and `rename` want `_unlink` and
  `_link`, which 1.5 stubbed; `ports/pico-ice/main.c` now has stubs that
  fail with ENOSYS.
- `ports/pico/mixer.h`: `TIMER_IRQ_0 + alarm` does not exist on the
  RP2350 (two timers); `hardware_alarm_get_irq_num(alarm)` works on both.
- `ports/pico/main.c`: a heap of 400 KB when `PICO_RP2350` (the link
  leaves 476 KB between the end of bss and the stack), 180 KB on the
  RP2040.

Checked: both `.uf2` and pico-ice build; the Pico 2 file has 664 blocks
of the family `rp2350-arm-s` and the one absolute block the SDK puts
first (erratum E10); `readelf` gives `8-M.MAIN` with `FPv5`. The
simulator boots and its files work. The Pico (RP2040) rebuilt with the
SDK 2.3.1 works on its board (2026-12-05). Pico 2 not tried on a board:
the USB console, the flash file system (4 MB flash, the last megabyte),
the mixer's alarm, ADC and PWM. Erratum E9 (an internal pull-down can
latch an input high) is said in `ports/pico/README.txt`.

## DOS (ports/dos) - started 2026-10-31

`lugforth.exe` built with the DJGPP cross compiler (gcc 12.2, from
github.com/andrewwutw/build-djgpp releases; Debian and Ubuntu have only
`binutils-djgpp`, no gcc nor libc: `ports/dos/install-djgpp.sh`, or
`make -C ports/dos djgpp`, downloads it, checks its SHA-256 and unpacks
it in `/opt/djgpp-x` or `~/.local/djgpp-x`, where the Makefile looks): 32-bit protected mode, cells of 32
bits, 4 MB heap. First step done: the prompt in text mode and the files.
`main.c` interprets the ANSI codes into conio calls (no ANSI.SYS), maps
the BIOS's special keys to terminal sequences, uses `uclock` for
MS-TICKS, signals for faults (`setjmp` in FAULT_ENTRY), stdout in binary
when redirected. `files.h` gives the `fat_*` API of the boards over
DJGPP's libc (errno mapped to the Unix numbers, directories read with
findfirst/findnext), so BM_FILES_SUPPORT of ports/baremetal/builtins.h
and ports/baremetal/files.fs serve unchanged; the vocabulary `dos` is also
named `rpi` for common/pager.fs. DJGPP's libm has no `fmin` / `fmax`
(defined in main.c).

Second step done the same day: the `sdl2` words. `video.h` sets the
smallest VESA mode of 32 bits with a linear framebuffer that holds the
screen (mapped by `__dpmi_physical_address_mapping`, written through a
near pointer: `_CRT0_FLAG_NONMOVE_SBRK` keeps it valid) and lets
ports/baremetal/screen.h draw in it as on the boards; while it is open
the keyboard is read by interrupt (IRQ 1, chained with
`_go32_dpmi_chain_protected_mode_interrupt_vector`, so DJGPP's Ctrl+Break
and the BIOS still run; the BIOS's copy is emptied) and set-1 scan codes
go to input.h as Linux key codes; the mouse through INT 33h.
`close-screen` sets text mode 3 back (and `atexit`). `sb16.h` is a
Sound Blaster 16 output for ports/baremetal/mixer.h, on the model of
hda.h: 44100 Hz 16-bit stereo, auto-init DMA on the high channel of
`BLASTER`, a ring of 8192 frames in conventional memory filled behind
the DMA position at each pause. screen.h now builds on a 32-bit i386:
`line_wide` (int64_t without `__int128`) and no `sfence` without SSE.
In DOSBox 0.74 breakout runs at zoom 2: no 32-bit mode with a linear
framebuffer held its 960x720 at zoom 3, and `screen` lowers the zoom.

Third step: `make stage` (tools/dos_stage.py) makes out/dos/disk with
every name cut to 8.3 as DOS cuts it (base 8, extension 3): DOS without
long names (DOSBox included, checked) cuts the names a program opens the
same way, so the long names in the sources (`include
games/gfx_breakout.fs`, `needs eval_copy.fs` in editor.fs) find the
files; two names that would collide are reported. `ed` and `writhdeck`
are read from LIB beside the program (`home`: the folder of argv 0).
`lugforth prog.fs` (autoboot.fs, as on Linux). The ANSI interpreter of
main.c has a terminal's pending wrap: a character in the last column
does not move to the next line until the next character (ed's status
line on the last row scrolled the screen and hid the text).
editors/editor.fs keeps its theme colors in a byte table now: the 48-bit
literal of before did not fit 32-bit cells (wrong colors of numbers and
names with 32-bit cells).

Fourth step: DOSBox-X (apt) as a second emulator: `DOSBOX=dosbox-x`
runs the same test (all but the recording of the beeps: its shortcuts
are F12 + ..., not Ctrl+F6), `DOS_LFN=1` with DOS 7.1 and long names.
With long names DOS no longer cuts the names, so files.h tries a path
that does not exist again cut to 8.3 (`path_short`, the rule of
dos_stage.py). A 16-bit VESA mode (5-6-5) when no 32-bit mode holds the
screen even at zoom 1 (2048's 484x640: DOSBox's S3 has 1024x768 in 16
bits only): screen.h draws in a copy in RAM, `dos_fb_flip` converts the
rows that changed (memcmp with the copy of the last flip);
`dos_fb_open` refuses 16 bits while a 32-bit mode exists at zoom 1, so
sdl2.fs lowers the zoom instead (breakout stays at zoom 2 in 32 bits:
converting 960x720 at each flip was too slow in DOSBox, the ball did
not move). Both are macros over the functions of screen.h (`#define
fb_flip dos_fb_flip` after screen.h, before builtins.h). Traps met: a
run that never ends with stdin redirected (a game) filled the disk with
its output, run DOSBox under `ulimit -f`; Xvfb killed with SIGKILL
leaves /tmp/.X<n>-lock and the next one on that display does not start
(the test uses `-displayfd` and SIGTERM).

Turnkey: `lugforth --turnkey prog.fs [prog.exe [data...]]` (autoboot.fs
for the list and the writing, files.h `bundle_*` for the reading): the
.exe is lugforth.exe + the files + an index + a 16-byte trailer ("LFTK",
index offset, count, main file); at start main.c looks for it in argv[0]
(DJGPP gives the full path); `ok` (platform.fs) then skips the banner
and autoexec includes the main file and says bye. The files are found by
the name `open-file` gets (lower case, `/`, no `./`), the list is
built by a text scan of the sources, not by running them.

Test: `make -C ports/dos test` (tools/dos_test.py, 47 checks): DOSBox
0.74 without a window, `lugforth < in.txt > out.txt`, then DOSBox in a
window of Xvfb typed into with xdotool, the screen read back by the word
`screen-char`, two beeps recorded by DOSBox itself (Ctrl+F6 writes a wav
in the `captures` folder of its configuration, measured with the
functions of baremetal_qemu_test.py), breakout from screenshots (`import
-window root rgb:`). DOSBox needs `SDL_AUDIODRIVER=dummy` here, or it
stops without a sound device. DOSBox has no DPMI host: `make hdpmi` downloads HDPMI32
(HX DOS extender, freeware) from its GitHub release (delorie.com, the
home of CWSDPMI, is not reachable from the cloud sessions). The files
DOSBox creates have capital names on the Linux side.

Done 2026-11-06: `make image` (tools/dos_image.py: MBR + one FAT16
partition of 32 MB made with mtools, `mformat -i img@@offset`; DOSBox
0.74 needs `imgmount -size 512,63,16,65`, DOSBox-X reads the MBR; the
test runs Lugforth from it). The PC speaker (sb16.h, `spk_*`): used when
no Sound Blaster 16 answers, or after `snd-speaker`; mixer.h got
`snd_skip` (the mixer moved on by n frames without its samples) and
`snd_tone` (the one tone to play); the tone changes only at each
`snd_pump`, and a sound started after a silence counts from the first
pump. DOSBox records the switched-off speaker as a constant level, not
zero: the test finds the sound where the samples move, and measures the
middle of each note with 0.1 s of slack (the speaker is timed by the
emulated CPU, the recording by the mixer). VGA 13h (video.h, `vga13_*`):
when no VESA mode of 32 or 16 bits holds the screen at zoom 1, or after
`-1 vga13`; a copy in RAM of the program's size, shrunk at each flip
into 320x200 (nearest pixel, proportions kept), palette 3-3-2 (dark
blues turn black). `make bootimage` (2026-11-06): our MBR code
(ports/dos/mbr.S, 177 bytes, LBA else CHS), the FreeDOS kernel 2043
(fetched, SHA-256 checked, not in the repo), its FAT16 boot sector made
by its SYS in DOSBox-X
(`sys c:\ d: c:\bs.bin /BOOTONLY /OEM:FD /FORCE:BIOSDRV`: DOSBox 0.74
refuses, "Sector size is not 512 but 0"; sys.com is packed, its boot
sectors cannot be read out of it), a CONFIG.SYS with
`INSTALL=C:\HDPMI32.EXE -r` and `SHELL=C:\LUGFORTH.EXE` (no COMMAND.COM
needed). Tested in QEMU (SeaBIOS): the prompt shows, autoexec.fs runs.
Trap met in the test: `>r` typed outside a definition (in autoexec.fs)
does not keep the value; use a `value`. Not planned (2026-11-06):
`graphic`, which would need a graphical console; the prompt stays in
text mode. The mouse is not tested (DOSBox's moves with the X pointer,
not tried). Not tried on a real PC, FreeDOS or Windows 9x.

## The bare-metal disk and the USB stick

The folders of `examples/` are kept (`include games/gfx_snake.fs`,
`system/varvara/varvara_rpi.fs`), with `lib/` (editors), `MANUAL.md` and
`12_WORDS.md` (docs/), `autoexec.fs`. Built by the Makefiles of ports/rpi
(`disk`) and ports/efi (`usb`, `stage`).

## SDL2 on a Linux text console (KMSDRM, no X)

Reported 2026-10-29, tested by the maintainer on a tty (Ubuntu 24.04,
SDL 2.30.0, proprietary NVIDIA driver 595): `out/posix/lugforth`
started from a tty, with no X server and no Wayland, opens its `sdl2`
windows. The binary is linked to the system libSDL2, which on
Debian/Ubuntu has the KMSDRM video driver (libdrm, libgbm): with no
`DISPLAY` and no `WAYLAND_DISPLAY`, SDL picks it by itself and draws
through DRM/KMS. Keyboard and mouse then come from evdev, so the user
must be in the `input` group (or root). Force it with
`SDL_VIDEODRIVER=kmsdrm`. `lugforth-static-sdl` cannot do this: its SDL
is built for X11 only. Since 2026.10.29.5 `con-open`
(`sdl2_console.fs`) no longer refuses to open the console window when
`DISPLAY`, `WAYLAND_DISPLAY` and `SDL_VIDEODRIVER` are all unset.
Not testable from a graphical session (`kmsdrm not available` while
another client owns the DRM master).

What was found on that tty (2026-10-30):

- `gfx_magnoquill.fs`, `gfx_mouse_test.fs`, `gfx_demo.fs` and
  `desktop.fs` run, with sound, with no `SDL_AUDIODRIVER` and no
  `AUDIODEV` (`alsa`, `pulseaudio` and `pipewire` all work). The first
  runs of the demo and the desktop froze; with `SDL_AUDIODRIVER=dummy`
  they did not, and later runs did not freeze either: the cause was not
  found. Opening and playing sound alone never hung, with any driver.
- SDL shows **no mouse cursor** under KMSDRM (the clicks work). Since
  2026.10.30.6 `flip` (`ports/posix/sdl2.fs`) draws a small arrow at
  `mouse-x mouse-y` when `screen` found the `KMSDRM` driver
  (`soft-cursor`; SDL names the driver in upper case, the first version
  compared with `kmsdrm` and never matched), unless the program asked
  `0 cursor` (as `gfx_mouse_test.fs`, which draws its own cross). The
  desktop also shows its frame five times a second there. Not drawn by
  the SDL console (`sdl2_console.fs`) nor by `varvara.fs`, which
  present the frame themselves.
- `Error including: ...gfx_demo.fs` after Esc is a caught `-9`
  (segfault) in `SDL_DestroyWindow`, and in `SDL_Quit` too (it destroys
  the windows), once frames were shown (a window opened and closed
  without drawing did not crash). Probably a KMSDRM/GBM bug of SDL
  2.30.0 with the NVIDIA driver (not proved). Closing the audio device
  first, waiting 300 ms, or destroying the window before the renderer
  did not help. The message is harmless: the tty stays usable.
- **Do not skip `SDL_DestroyWindow` and `SDL_Quit` on KMSDRM** to avoid
  that message (tried in 2026.10.30.2, reverted): the demo displayed,
  then the tty was dead (no keyboard; the maintainer had to kill
  lightdm), most likely because `SDL_Quit` gives the console and the
  keyboard back. Same after killing a program that holds the screen.
  If the keyboard is dead, from another console `sudo kbd_mode -u -C
  /dev/tty1` may help (not tested).
- Audio card: `AUDIODEV=plughw:0,0`, which `main.c` forces for the
  static build, would be wrong on that PC (card 0 is the NVIDIA HDMI,
  with no device 0; the sound card is card 1, `plughw:1,0`).
- `make -C examples smoke`: `gfx_magnoquill.fs` did not stop under
  `timeout 5` on this PC (dummy drivers, also with the previous
  `sdl2.fs`), where it runs fine by hand. Not understood.

## SDL2 on Windows and macOS

The bindings of `ports/posix/sdl2*.fs` ask for their library by a word
(`sdl2-lib`, `sdl2-ttf-lib`... in `ports/posix/posix.fs`: Linux `.so.0`
names, macOS `.dylib` looked up in the system then in the Homebrew
folders). On Windows `ports/windows/windows_sdl2.fs` makes a small
`posix` vocabulary (`shared-library` = `dll`, `sign-extend`,
`SDL2.dll`...) and `sdl2` / `sdl2-ttf` include `lib/sdl2.fs`,
`lib/sdl2_ttf.fs` (copies of the posix files, put in the zip by the
`windows` job: the sources are too big for the MSVC string of the boot).
That `lib/` is looked for beside `lugforth.exe`, then in the current
folder (2026.12.31.1; the current folder only before).
That job downloads the official SDL2 and SDL2_ttf DLLs and runs
`ports/windows/sdl2_test.fs` (dummy drivers). Tested: Windows (window,
pixel, TTF) and macOS (`sdl2_tests.fs`, 38) in CI on 2026-10-23, version
2026.10.23.2. Not bundled: SDL2_image.
Since 2026.12.16.4 SDL2_mixer.dll is, and `sdl2-mixer`, `sdl2-abc` and
`opengl` are loaders of `windows_sdl2.fs` too. `lib/gl.fs` falls back to
an OpenGL 3.3 core context when there is no ES one (wine, some drivers).
Tried under wine only; the sound of `sdl2-abc` was not heard.
The official SDL2_mixer zip has no FluidSynth: MIDI, so `sdl2-abc`, plays
through the synth of Windows, and `soundfont` should have no effect.

The old console (and wine's) takes the VT flag or refuses it, and prints
the sequences as text: `ports/windows/windows_vt.fs` writes `ESC [ m` at
start, and if the cursor moved, `type` reads the sequences itself. Test
with `wineconsole cmd` on Xvfb, then `lugforth.exe` typed in it. The console window
(`--gui`, `gui`) is the posix `sdl2_console.fs` and
`sdl2_console_ttf.fs`, copied in `lib/`, with more words in the `posix`
shim (`sysfunc` through msvcrt.dll, `dlsym`, `readdir`, `.d_name`,
`.d_type`, `isatty`, a `termios` with `form-hook`) and `win?` in the
console (OS=Windows_NT: no DISPLAY test, `%APPDATA%\lugforth`,
`C:/Windows/Fonts`). The Examples menu walks three levels of folders on
every platform. Windows directories: `ports/windows/windows_dirs.fs`
(FindFirstFile); paths: `/` becomes a backslash in `open-file`, `ends/`
knows both. Traps met testing under wine (`wine lugforth.exe t.fs` with
output written to a file: the console output is not on stdout): `[']`
does not work at the prompt (use `'`), and (before 2026.10.27.2)
`<# #s #>` took a single cell.

## macOS (ports/posix)

Fixed in 7.0.11.16 with no Mac at hand, by running the `macos` job of
`.github/workflows/release.yml` (branch `macos-fix` had a job
`macos-test.yml` with tracing steps: `fs_usage`, `sample`, a pty
session). The start looped because of Apple arm64:
- a call through a `(...)` pointer puts every argument on the stack, so
  `common/calls.h` has, for `__APPLE__` + `__aarch64__`, one cast per
  argument count; `open`, `fcntl` and `ioctl` are variadic, so `DLSYM`
  (ports/posix/main.c) hands out fixed-argument wrappers for them;
- arm64 does not trap an integer division by zero: `DIV0_CHECK`
  (common/primitives.h, defined for aarch64 in main.c) raises SIGFPE;
- the numbers that Darwin changes (open flags, `EAGAIN`, the `termios`
  layout, sockets, `dirent` offsets...) come from the C headers since
  2026.11.28.4 (`sysconst`, ports/posix/host.h). Checked in CI, before
  that change, on
  macos-latest (arm64): all the tests pass (229), and a pty session
  (prompt, `1 2 + .`, Tab completion, `bye`). Not checked: the SDL2
  console, the editors, sockets (sockets.fs has the Linux constants;
  `sockaddr` has a length byte on Darwin), x86_64 (only the arm64 half
  of the universal binary ran), a real terminal size (`form` gave 0 0 in
  the CI pty). The binary is not signed:
  `xattr -d com.apple.quarantine lugforth` or right click, Open. A
  `( ... )` comment must hold no inner `)`: it ended a comment early and
  the boot faulted without a message.

## Haiku and RenkuOS (ports/posix) - 2026-11-28

RenkuOS is a fork of Haiku; its `uname` says Haiku. What follows says
Haiku for both, and was tested on RenkuOS only (R1 beta6+development,
hrev60072+1284, x86_64, in VirtualBox, g++ 15.3). Needs
`pkgman install python3.12 ninja` and a `python3` command
(`ln -s /boot/system/bin/python3.12 ~/config/non-packaged/bin/python3`).
64 bits only: not the `x86_gcc2h` system.
- Linked with `-lnetwork`, no `-ldl` (`configure.py`).
- Programs are loaded at a random address: `main.c` sets `DISABLE_ASLR`
  and runs itself again, so that `restore` accepts the image of another
  run. Child processes inherit the variable.
- Haiku numbers many constants its own way (open and `mmap` flags,
  negative `errno`, signals, clocks, `termios`, sockets). The files of
  ports/posix hold almost none of the numbers that change with the
  system: they ask the C compiler by name, `sysconst O_CREAT` (a
  constant) or `[ host: d_name ] literal` (posix.fs); the table is in
  ports/posix/host.h. `on-mac?` and `on-haiku?` are left for differences
  of behaviour. Still written by hand: `RTLD_LAZY` and `RTLD_NOW`
  (posix.fs; 0 and 1 on Haiku), and the Linux terminal flags of
  editors/editor.fs and lib/blocks_editor.fs (`IEXTEN` is $200 on
  Haiku, not $8000).
- A `dirent` has no `d_type`: `dirent-type!` (main.c) works it out with
  `fstatat`.
- Raw mode sets `VMIN` to 1 (every system): with 0 a blocking read
  returns at once and `key` answers -1 for ever.
- `fcntl` refuses the flags on `/dev/null`: `delay-mode` and
  `nodelay-mode` drop its result.
Checked: `ninja posix` (all the tests), a session in a terminal over ssh
(typing, history, `ms`, `bye`), `ed` and `writhdeck` in
`tools/editors_pty_test.py` (its idle CPU check needs `/proc`, which
Haiku does not have). SDL2: most examples work in a window. Not
checked: sockets. The threads (`lib-needs pthreads.fs`,
`lib/pthreads_tests.fs`: 9 pass, 2026-12-05) work although
`libpthread.so` does not exist there.

Fonts of the console window: looked for in `/boot/system/data/fonts`,
`/boot/system/non-packaged/data/fonts` and the two folders of
`~/config`; Noto Sans Mono is the default. It does not say it is fixed
width, so a font named `Mono` whose `i` is as wide as its `M` counts too.
`desk` still looks for the DejaVu fonts of Linux.

Resizing the console window with `graphic` open: fine at the prompt
(tested with
`hey lugforth set Frame of Window 0 to "BRect(100,100,820,640)"`);
while a Forth program runs with the drawing open, a resize can still
stop Lugforth (see PITFALLS.md, render target). A `screen` window
resized during its loop was fine.

MIDI through SDL2_mixer is refused there (`midi-guard`, sdl2_mixer.fs),
ABC tunes included; sounds (WAV) and `beep` are not concerned. Seen with
a C program, without Lugforth (SDL2_mixer 2.8.1, fluidsynth 2.1.8):
- no soundfont: the MIDI Kit starts `MidiEventThread` (priority 120)
  and `MidiRunThread` (110), real time, about 37 % of a processor each
  for three notes. On a virtual machine with one processor,
  `gfx_roguelike.fs` froze the whole system; with two it stays usable.
- a soundfont in `SDL_SOUNDFONTS`: segmentation fault.
  `new_fluid_synth` of libfluidsynth calls `delete_fluid_synth` of
  `libmidi.so`, which SDL2_mixer links and which exports its own copy of
  FluidSynth.
That the real time threads are what freezes one processor is deduced,
not measured.

## ed and writhdeck under gforth

`gforth ports/gforth/writhdeck-gforth.fs` (then `ed file`,
`writhdeck file` at the prompt; tested with gforth 0.7.9). The files of
`ports/posix` are not changed: the loader cuts the Forth text between
`r|` and the closing bar, writes it to `/tmp/lugforth-gforth-body.fs`
and includes it, on top of the gforth layer `ports/gforth/lugforth.fs`
(since 2026.12.23.6; before, `compat.fs`, now merged into it). Without
gcc, or with `LUGFORTH_NO_CC` set, the layer reads `nocc.fs` in place of
the C calls of `ccall.fs`. It supplies what gforth lacks:
the vocabularies `ansi internals posix termios`, `z"` and `z>s`,
`bytes`, `sysfunc` (mapped to `sf-*` words: getenv, mkdir, chdir,
getcwd, remove, rename, time), `readdir` / `.d_name` / `.d_type` over
`read-dir`, the ANSI words of `common/ansi.fs`, `ms-ticks`, and `<#`
taking one cell as in ueForth (no longer needed since 2026.10.27.2: `<#`
takes a double, as in gforth). Raw mode is `stty raw -echo`. Traps:
gforth compiles into a wordlist outside `forth` at start
(`forth-wordlist set-current` first, or `only forth` loses the
vocabularies); `{ locals }` are refused outside a definition; `included`
paths are relative to the including file.
`python3 tools/editors_pty_test.py ports/gforth/writhdeck-gforth.fs`
runs the same pty test as for the native build (all pass).

## Windows exe built with MinGW (no Visual Studio)

`ninja windows-mingw` (needs `x86_64-w64-mingw32-gcc` and `windres`)
builds `out/windows-mingw/lugforth.exe` on Linux from the same
`ports/windows/main.c`, then runs `ports/windows/mingw_test.fs` under
wine. Differences from the MSVC build, all in `main.c` / `interp.h`:
`*/` uses `__int128` instead of `_mul128/_div128`; MinGW has no `__try`,
so a vectored exception handler `longjmp`s back into `forth_run`
(division by zero gives -10, an invalid address -9, as with MSVC); the
exe is a *console* program (`-DLUGFORTH_CONSOLE`, `main` calls
`WinMain`), so stdout, pipes and wine output work. The CI still builds
with MSVC. With this exe the whole `ports/windows/sdl2_test.fs` of the
CI passes under wine (SDL2.dll and SDL2_ttf.dll of the CI package, any
TTF copied to `drive_c/windows/Fonts/arial.ttf` and `consola.ttf`). The
MSVC exe prints nothing under wine (GUI subsystem).

## Static executable, musl (ports/posix)

`ninja posix-static` -> `out/posix/lugforth-static` (about 400 KB, no
library at all, runs on any Linux whatever its libc). Needs the package
`musl-dev` (`x86_64-linux-musl-gcc`; configure.py says when it is
missing). Same `main.c` and boot as `lugforth`, compiled with
`-DLUGFORTH_STATIC`: the terminal Forth, `ed`, `writhdeck`, files,
sockets, `-e`.

- A static executable has no dynamic symbol table, so
  `dlsym(RTLD_DEFAULT, "open")` finds nothing and the first `sysfunc`
  made the start loop. `main.c` holds a table (`lug_syms`) of the C
  functions that the `.fs` sources look up by name, searched before
  `dlsym`. **A new `z" name" n sysfunc` needs its name in that table**
  (the tests of `posix-static` then fail at load, error -38).
- `lugforth-static` has no SDL2, sound or window: those `dlopen` shared
  libraries, which a static musl executable cannot do. For them see
  `lugforth-static-sdl` below.
- The table of names is generated, not written by hand:
  `tools/static_syms.py` scans the `.fs` of `common/` and `ports/posix/`
  for `z" name" n sysfunc|sdl|sofunc` and `... dlsym` and writes
  `out/gen/static_syms*.h` (extern declarations by asm label, so no
  header clash). A new binding needs nothing more than being written in
  a `.fs`.
- Tested: `common/all_tests.fs`, the editor and writhdeck tests,
  `tools/editors_pty_test.py out/posix/lugforth-static`. Not in the
  release workflow yet (the Debian 10 container has no
  `x86_64-linux-musl-gcc`).

### lugforth-static-sdl (SDL2 inside the static executable)

`ninja posix-static-sdl` -> `out/posix/lugforth-static-sdl` (about 5.2
MB): the same, with SDL2 2.30.0, SDL2_image 2.8.2, SDL2_ttf 2.22.0,
SDL2_mixer 2.8.0, freetype 2.13.2, alsa-lib 1.2.11, libX11, libXext,
libxcb and libXau linked in. `--gui` (SDL console, TrueType font), the
`sdl2` games and graphics examples work on any Linux with an X server,
whatever its libc.

- `tools/build_musl_sdl.sh` (run by ninja, idempotent) downloads the
  sources (sha256 checked) and builds them against musl into
  `out/musl-deps/` (gitignored): needs `curl`, `cmake`, `make`,
  `pkg-config`, the network the first time, a few minutes. X11, freetype
  and alsa-lib are built with autotools (`--enable-static`), the SDL
  libraries with cmake.
- SDL is built for X11 only (linked, no `dlopen`), software renderer
  (`sdl2.fs` already falls back from ACCELERATED), dummy and offscreen
  video drivers (so `SDL_VIDEODRIVER=dummy` and the smoke tests work).
  SDL2_image decodes with stb_image (PNG, JPEG, BMP, GIF...; no SVG,
  TIFF, WEBP). SDL2_mixer: WAV, MP3, FLAC, OGG (stb_vorbis) and MIDI
  with its built-in timidity (needs instrument patches on the host, else
  silent). freetype has no harfbuzz, png, bzip2, brotli or zlib. **Left
  out:** joystick, Wayland, OpenGL, Vulkan, X11 extensions (xcursor,
  xrandr, xinput...), PulseAudio, PipeWire.
- **Sound (alsa-lib):** cost is about 1 MB. alsa-lib is LGPL 2.1 (see
  NOTICE: whoever distributes the binary must allow relinking, the
  object files and the build script are enough). A static alsa-lib
  cannot load plugins (`--with-libdl=no`). On a PipeWire/Pulse desktop
  (Ubuntu 24.04) the `default` device is the pipewire plugin, a shared
  library: it fails ("Cannot open shared library
  libasound_module_pcm_pipewire.so") and SDL finds no audio device.
  `main.c` therefore sets `AUDIODEV=plughw:0,0` (card 0, with format
  conversion) unless the variable is already set; **tested by the
  maintainer on a PipeWire desktop: sound works**. Another card:
  `AUDIODEV=plughw:1,0 ...`. The ALSA lines about the missing plugin are
  silenced; SDL's own "Couldn't open audio device" stays. If PipeWire
  ever holds the card ("busy"), the way out would be SDL's `disk` driver
  piped to `pw-play`. Not heard by me (the test PC session has no access
  to the sound card).
- cmake's own check of Xlib cannot link a static libX11, so two results
  are given by hand (`HAVE_XGENERICEVENT`,
  `SDL_VIDEO_DRIVER_X11_HAS_XKBKEYCODETOKEYSYM`); without them the build
  stops in `SDL_x11events.c` (conflicting `XGenericEventCookie`). The
  `sdl2.pc` of a static build lists the libs as `-l/path/libX11.a`,
  which does not link: the link line is written in `configure.py`.
- `main.c` (`LUGFORTH_STATIC_SDL`): `dlopen("libSDL2...")` (SDL2, image,
  ttf, mixer) returns a handle meaning "this executable", any other
  library returns 0; `dlsym` with such a handle looks in the table only.
  `tools/static_syms.py` writes the `SDL_`, `IMG_`, `TTF_`, `Mix_` names
  of the `sdl`, `sdlimg`, `sdlttf`, `sdlmix` words into the table (only
  for this build).
- Tested here: `all_tests`, `sdl2_console_tests`, `editors_pty_test.py`,
  `--gui` under Xvfb (accent typed with xdotool, drawn with the TrueType
  font), the raycaster, `gfx_roguelike.fs` (image sheet loaded, mixer
  opened) under Xvfb, a C program linked the same way. Not tested: a
  machine without X libraries (it should not need any), Wayland-only
  desktops (XWayland needed), audible sound, other keyboards than
  xdotool's.
- Not in the release workflow (the Debian 10 container has no musl-gcc):
  decision of the maintainer.

## Native windows (ports/iup, ports/posix/ui.fs) - 2026-11-28

The words are in `docs/en/10_UI.md`. `ports/iup/Makefile` fetches the
iup-go repository at a fixed commit and builds its C library (IUP 4.1.0)
with the relay `lugiup.c` into one `out/iup/liblugiup.so`, without cmake
(Haiku has none by default). Linux: the GTK3 driver; Haiku: the Interface
Kit driver. To move to another commit, compare the source lists with
`cmake/IUPDriver*.cmake`.

* Lugforth cannot be called from C: the relay puts clicks, keys, mouse
  and timer events in a queue, `ui-run` reads it after each
  `IupLoopStepWait` and runs the Forth word of the number.
* Strings go to C as address and length. `IupSetAttribute` keeps the
  pointer: the relay uses `IupSetStrAttribute`.
* The canvas is an RGBA buffer of the relay, shown as an IUP image; PNG
  files are written by `IupImageSave` and read by the driver.
* Haiku: `BApplication` only runs inside `IupMainLoop`, which is not
  used: `hey` hangs on the application, and the quit requests of the
  system probably get no answer. The native library below has neither
  problem.
* Tested: `make -C ports/iup test` on Linux and RenkuOS (8 tests). The
  three programs `ui_*` were driven by mouse and keyboard on Linux under
  Xvfb; on RenkuOS they were only shown. Not tested: GTK4, Qt, a file
  chosen in the Haiku file panel.

### In the browser (ports/web/ui.fs) - 2026-11-28

The same words, made of DOM elements, loaded by `ui` (in `lugforth.js`).
The queue of actions and the drawing algorithms are those of `lugiup.c`,
so `ui-pixel@` gives the same values: after a change in one, change the
other. While the window runs, a capturing listener on `window` keeps the
keys away from the terminal, which would take them from the entries. The
dialogs are boxes of the page: Forth waits with `yield`. `include`
(`ports/web/utils.fs`) fetches a file served beside the page. `bye` on
the web starts the interpreter again while it runs and stops the page
(the games that end with it need a reload): `ui` makes `terminate` do
nothing.

Tested in headless Chrome: the checks of `ports/iup/tests.fs` (run by
hand, `testing.fs` does not load there), the three programs with mouse
and keys, a phone user agent. Not tested: Firefox, Safari, a real phone.

On a phone the built-in keyboard of `platform.fs` types into the
console, not into a window: it stays down while a window runs
(`context.ui.running`), and only its small button is shown, which
brings it back until the windows close (2026-12-10, it covered the
board of `ui_qaranta.fs` at the start). A tap no longer gives the
focus to the hidden textarea of the console either while a window
runs: with the built-in keyboard closed ("native"), each tap on the
board brought up the phone's own keyboard (seen on Android). Tried
with the Pixel 5 profile of Playwright, not on a real phone.

`ui-check-item ( a n xt -- w )` (2026-12-10): a line of a menu with a
tick, which a click turns on or off before xt runs; `ui-value@` and
`ui-value!` read and set it. In the browser a `div` with a tick span,
kept in the widgets so that its handle works as one; IUP: an item with
`AUTOTOGGLE` (`lug_set_value` takes "item" as "toggle"); Haiku: a
`BMenuItem` marked by the window when its message comes, its handle
kept in a set as it is not a view (written blind, not built).

The dialogs of the browser keep the newlines of their text
(`pre-wrap`) and turn its `https://` addresses into links to another
tab (2026-12-10). No regex escape nor vertical bar there: the code is
inside a JS template string, in a Forth `r|` block.


### Windows (liblugiup.dll) - 2026-11-28

`make -C ports/iup windows` cross builds IUP's Win32 driver and the
relay with MinGW (gcc and g++), one DLL of 1.3 MB that needs only the
DLLs of Windows. The Windows boot includes `ports/posix/ui.fs`; the
posix vocabulary of `windows_sdl2.fs` gives what it asks. The cells of
the relay are `intptr_t`: `long` has 32 bits on Windows. The DLL carries
a manifest (`windows.rc`) and activates it before `IupOpen`, for the
controls of today (comctl32 6), as `lugforth.exe` has none. In
`release.yml`, `mingw-build` builds the DLL; both Windows jobs run the
tests of `ports/iup/tests.fs` and `ports/windows/ui_test.fs` on the
runner, and put the DLL and the IUP licenses in their zip.

Tested under wine 9: the 8 tests, the three `ui_*` programs shown. Not
tested: a real Windows (the release workflow will be the first),
comctl32 6 (wine answers 5.81 even to a program with a manifest), the
programs driven by hand, file names with accents, a high DPI screen, the
console window (`--gui`) with `ui`.

### Native Haiku library and package (ports/haiku) - 2026-11-28

`lughaiku.cpp` exports the `lug_*` functions of `lugiup.c`, written on
the Interface Kit: `ui.fs` is the same, and `ui-find` takes it before
IUP. The pixels and drawing algorithms are shared
(`ports/iup/pixels.h`, `canvas.h`). BApplication runs in its own thread,
the windows in theirs: every access to a view locks the window, and
messages only put numbers in the queue, which `lug_wait` reads. With
`--gui` the application is the one of SDL, and the windows hang on it.

`make -C ports/haiku package` (`package.sh`) writes
`out/haiku/lugforth-VERSION-1-x86_64.hpkg`: `bin/lugforth`,
`lib/liblughaiku.so`, `data/lugforth/examples`, documentation,
`apps/Lugforth` (a script, `lugforth --gui`) and its Deskbar entry.
`IUP=1` adds `liblugiup.so` with the licenses of IUP. It does not
require SDL2: Lugforth works in the Terminal without, the description
says what to install (packages have no "recommends" field) and the
Deskbar entry shows it in an alert. Nothing publishes it: HaikuPorts is not a target
(it would probably refuse code written with AI tools), and Spritz Depot,
the third-party repository of RenkuOS, builds nothing: the author
provides the `.hpkg` (for instance a release asset) and a small listing
with an identifier that never changes and the sha256,
<https://spritzdepot.desktoponfire.com/publish>.

Tested on RenkuOS: the 8 tests of `ports/iup/tests.fs`; the four dialogs
opened and closed with `hey`; the three `ui_*` programs shown and seen;
the package listed, extracted to a temporary folder and run from there.
Not tested: the programs driven by hand (mouse, keys), a file chosen in
the panel, the package installed, its Deskbar entry.

### The package in CI

`release.yml` has a `haiku` job: GitHub has no Haiku machine, so the
action `vmactions/haiku-vm` (<https://github.com/vmactions/haiku-vm>,
MIT, pinned to a commit, with a token that only reads) starts a Haiku
r1beta6 x86_64 virtual machine, where `ninja posix` and `make -C
ports/haiku test package` run; the `ui` tests pass there. The package
takes the name `lugforth-vX-haiku-x86_64.hpkg`. The release waits for
this job (Spritz Depot follows the latest release and looks for that
file): if it breaks for a reason outside the project, run it again, or
take `haiku` out of the `needs` of `release` and add the package by hand.
Seen once: `lugforth-mini` ended `common/all_tests.fs` with code 255, the
second run passed (25 runs in the RenkuOS VM did not fail); the job now
shows the end of the test outputs.

The launcher `apps/Lugforth` starts `lugforth --gui` (and `alert`) as a
new team, never with `exec`: started from the menu, the script is
registered by the roster under its own file, and a BApplication that
takes its place (SDL's) stays at two threads, waiting to be told it is
ready, with no window. To try it without the Deskbar, call
`BRoster::Launch` on a symbolic link to the script without resolving the
link first: resolved, the problem does not show.

The package carries the icon `ports/haiku/lugforth.hvif` (the vector
format of Haiku, written by `tools/make_logos.fs`) as the `BEOS:ICON`
attribute of `apps/Lugforth` and `bin/lugforth`.

## Rust core (ports/rust) - 2026-12-10

A second kernel in Rust for Linux x86-64, to compare with the C one:
the same Forth boot, the same memory layout.

```sh
make -C ports/rust test RUSTC="rustup run nightly rustc"
```

`ninja rust` builds too, only when something changed. A machine that
keeps its nightly elsewhere says so in `ports/rust/local.mk`
(`export RUSTUP_HOME := ...`, not in the repository).

It gives `out/rust/lugforth-rs` (boots as `lugforth`) and
`lugforth-rs-mini`; `make -C ports/rust full` also makes
`lugforth-rs-full`, with the libraries of `lib/` glued to it. It needs a **nightly** Rust (`become`,
`explicit_tail_calls`, said incomplete by the compiler), no crate.
Built and tested with rustc 1.102.0-nightly of 2026-12-09.

- Each primitive is an `extern "C"` function with six arguments (`ip`,
  the stacks, the top, `w`, `fp`): all in registers, and `become` makes
  `NEXT` a jump.
- `-Z merge-functions=disabled`: identical primitives (`dup` and `DUP`)
  must keep their own address.
- The table of builtins is static: saved images hold addresses of its
  entries.
- No `setjmp`: the fault handler changes the interrupted context, which
  goes on at `fault_resume` with the stack pointer noted by the naked
  function `forth_enter`.
- The host constants of `ports/posix/host.h` are written by hand in
  `sys.rs` (x86-64 glibc only).
- Tested: `common/all_tests.fs` (320, both boots), the Forth 2012 suite,
  the tests of `ed` and `writhdeck`, `save`/`restore`, SDL2
  (`gfx_demo.fs` runs, dummy driver), `lib/pthreads_tests.fs`.
- Known limit: a fault in a second Forth thread is not handled (the
  C keeps the fault state per thread, here it is shared).
- Missing: `see` shows no source for a primitive (as `lugforth-mini`);
  a new primitive in C must be added here too; not in the releases.

### Building IUP with clang only - 2026-12-20

`ports/iup/Makefile` called `gcc` and `g++` by name, so it failed where
only clang exists (the maintainer's PureDarwin; Termux is the same). It
now takes `gcc`/`g++` when they are found and `clang`/`clang++` if not
(`LUGCC`, `LUGCXX`, to be set by hand if needed). Checked on Linux with
both pairs: the `ui` tests pass. Not checked on PureDarwin. Beware that
the Cocoa driver (the `.m` files, the frameworks) needs the AppKit of
macOS, which PureDarwin does not have: there only `make GTK=1`, with GTK3
and an X server, can work.

The Cocoa driver on PureDarwin (2026-12-20, the maintainer's try): the
`.m` files compile as far as `iupcocoa_calendar.m`, which uses names of a
newer AppKit (`NSDatePickerStyleClockAndCalendar`,
`NSDatePickerElementFlagYearMonthDay`). `make` now tries the name on the compiler and, if it fails, sets
`OLD_COCOA` by itself (it can be given by hand); it defines them as
the old names (`NSClockAndCalendarDatePickerStyle`,
`NSYearMonthDayDatePickerElementFlag`); `make -k` lists every file that
fails, `EXTRA_FLAGS='-DNew=Old'` adds more. Not tried there beyond the
first error: other files may need the same.

### macOS, PureDarwin and what runs there - 2026-12-21

The core, the editors and the SDL2 examples run on the Darwin systems.

* **macOS**: `ninja posix` and the `macos` job of the release workflow
  (see "macOS (ports/posix)" above). The change of `ports/iup/Makefile`
  of 2026-12-20 keeps the compilers it chose before (Apple's `gcc` and
  `g++` are clang) and sets `OLD_COCOA` only if the AppKit lacks the
  new names; it was not run again on a real Mac.
* **PureDarwin 26.5** (x86_64, in a quickemu VM; the maintainer's): the
  core builds with `ninja posix` (clang, python3, ninja, make and git are
  there; no gcc, no package manager, no X11). `libSDL2` is installed, and
  the SDL2 examples (`gfx_chess.fs`...) open a window. `libSDL2_image`
  was missing: a program that needs it stops, and since 2026-12-21
  `shared-library` says which library it could not open. Its clang
  cannot compile and link in one command (`-c`, then link): matters for
  a C library built by hand. The `ui` windows do not work there yet,
  but it was close: PureDarwin does ship AppKit, so the Cocoa driver of
  IUP gets far (the `.m` files compile up to the first names of a newer
  AppKit, see "Building IUP with clang only"), but this AppKit is too
  old for the driver. GTK3 needs an X server, which is not there.
* **macOS Tahoe** (26, x86_64, quickemu VM, 2026-12-21): all the tests
  pass, `ninja posix` and the `ui` tests of `ports/iup` (the Cocoa
  driver builds with `make -C ports/iup` and `ui_widgets.fs` opens a
  window with every widget: frames, radio buttons, tabs, spin, table,
  tree, progress bar, switch). The first run of `ninja posix` failed two
  tests of `posix_lug_test` because macOS has no `timeout(1)`; fixed in
  2026.12.21.11 (`gtimeout` or none). The VM itself needed care: its
  session ended at start (menu bar missing, then the window closed)
  while macOS was checking for updates; it started again after the
  NVRAM reset of the OpenCore menu and with the update checks off
  (`AutomaticCheckEnabled` false in `com.apple.SoftwareUpdate`, the
  network cut in the quickemu `.conf`), and the host had its swap full
  (2 GiB): give the VM its RAM and keep Firefox closed.

* **FreeBSD** (GhostBSD 26.3 on FreeBSD 15.1, x86_64, quickemu VM,
  2026-12-21): `ninja posix` passes (all the tests) and `ports/iup`
  builds its GTK3 driver and passes the 17 tests of the `ui` words. It
  took three changes of the build: no `-no-pie` (an unused argument for
  the clang of the base, an error with `-Werror`), no `-ldl` (dlopen is
  in libc) and `-pthread` (`pthread_create` is in libthr, not found by
  `lib/pthreads.fs` otherwise). The tools to install with `pkg`: `ninja`,
  `python3`, `git`, and for IUP `gmake` (the `make` of the base is BSD
  make, which does not read our Makefiles), `gtk3` and `pkgconf`. Not
  tried: the SDL2 examples (`pkg install sdl2 sdl2_image sdl2_ttf
  sdl2_mixer`; the libraries are in `/usr/local/lib`), the editors, the
  web build. Later a plain `ninja` stopped in the ESP32 part: since
  2027.01.01.10 it is left out there (`ninja esp32` asks for it).

## Assembly core (ports/asm) - 2026-12-26

The inner interpreter and the primitives in x86-64 assembly (NASM), for
experiments. Same boot, same memory layout, `ports/posix/main.c`
unchanged. See [ports/asm/README.md](../../../ports/asm/README.md): what
stays C, registers, speed, why Reva's core is not used.

```sh
ninja asm                   # out/asm/lugforth-asm, -mini, -full
make -C ports/asm test
```

Checked on 2026-12-26: the common, primitives, line editor, pthreads,
editor and writhdeck tests, the Forth 2012 suite (the 12 sets and the fp
tests), `make -C examples smoke test-ports`, and a comparison with the C
kernel of the outputs of arithmetic, comparisons, `*/mod` on edge
values, floats with NaN and infinity, and C calls of 10 and 11
arguments. Not tried: the SDL2 console and examples in a real window.

- Built by `g++`: `faults.h` then puts its `setjmp` in a function around
  `forth_run`, so a fault leaves the assembly by `longjmp`.
- `rsp` stays aligned on 16 inside every primitive, ready for a call.
- `common/core.h` has a constant `IMMEDIATE` (1): the C preprocessor
  names the label of the word `IMMEDIATE` `OP_1`, and `kernel.asm` must
  too.
- A new primitive, or a change in the C of one, must be made in
  `kernel.asm` as well (a missing one is a link error).

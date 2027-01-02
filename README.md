# Lugforth

*English - [Français](README.fr.md)*

A small, case-insensitive, 64-bit Forth built on a minimal C kernel. It runs on Linux, in the browser,
on Haiku / RenkuOS, on Android (an app, or built in Termux), on microcontrollers (ESP32, Pico, Pico 2, GBA), on bare metal (Raspberry Pi, x86-64 PC via UEFI) and on
DOS (386 and up, the prompt in text mode for now).

Site: [luginf.github.io/lugforth](https://luginf.github.io/lugforth/) -
[Manual](docs/en/MANUAL.md) - [Word reference](docs/en/12_WORDS.md)

> **Standard conformance:** Lugforth passes the whole
> [Forth 2012 test suite](https://github.com/gerryjackson/forth2012-test-suite)
> (John Hayes, Gerry Jackson) on the POSIX build, with no failure in its 12 word sets: Core
> (with the extra Core tests), Core Extension, Block, Double-Number, Exception, Facility, File-Access,
> Locals, Memory-Allocation, Programming-Tools, Search-Order and String. Its floating-point tests pass
> too (the floats are doubles on 64-bit Linux, Termux and Android, singles elsewhere, where three
> cases that need doubles fail). Check it yourself with `ninja forth2012` (needs the network the first time).

## Quick start

```
sudo apt install ninja-build
./configure.py
ninja posix
out/posix/lugforth
```

To install it: `make && sudo make install` (in `/usr/local`; `make install PREFIX=~/.local` for you alone),
and `make uninstall`. `lugforth --pkg` fetches packages made by others
([how](docs/en/04_WORK.md#packages)).

At the prompt, `info` (or `help`) shows the revision, the memory and a few starting words.
`help dup` shows what the manual says of a word, `help topics` its chapters.

Binaries (Linux tarball and AppImage, Android APK) are attached to each release. Builds for the other
targets are in the [build notes](docs/en/dev/ARCHITECTURE.md#build-system).

Already have gforth? `gforth ports/gforth/lugforth.fs program.fs` runs most text programs of Lugforth
(gforth is as fast or faster; graphics, sound and windows only tried on Linux). The binary is for the
rest: one file with SDL2 and windows, Android apps, the browser, DOS, EFI, boards.

## What is in it

* **Interpreter**: line editing with history and Tab completion, a pager for long output, a console
  window with a TrueType font (`lugforth --gui`).
* **Editors**: `ed`, a text editor in Forth with syntax highlighting, and `writhdeck`, a writing editor
  (focus mode, Hemingway, daily goal, outline or TOC).
* **SDL2 words**: graphics, images, sound, ABC tunes, MIDI and an FM synthesizer.
* **Examples**: breakout, roguelike, tetris, snake, pac-man, digger, a 3D wireframe rail shooter, minesweeper, mastermind, chess and draughts on 10x10 (terminal, SDL2 and a native window), hnefatafl (terminal, SDL2, a native window and 3D), QARANTA (a native window, in the browser too), 2048, 3D wireframes, a Z-machine interpreter
  for interactive fiction (Infocom and Inform stories), an inference
  engine, a Uxn/Varvara virtual machine that runs `.rom` files.
* **Bare metal**: the same prompt, screen, keyboard and files on a Raspberry Pi 3/4 and on a PC booted
  from a USB stick, with no operating system.

Details of each are in the [manual](docs/en/MANUAL.md).

## Documentation

* [docs/en/MANUAL.md](docs/en/MANUAL.md): a tutorial in the spirit of Starting Forth, then usage, editors, examples, ports, building
* [docs/en/12_WORDS.md](docs/en/12_WORDS.md): reference of the words
* [docs/en/dev/](docs/en/dev/README.md): notes for developers (architecture, features, ports, pitfalls, ideas)
* all the examples in one file, with a menu: `lugforth.lug`, attached to each release, put beside `lugforth` (or `lugforth lugforth.lug`)
* giving a program away (Linux): `lugforth -e lug-turnkey game.fs mygame --bin -e bye` packs it with the files its
  sources name into `mygame.lug`, with a `mygame` binary that runs it (see the manual, "Project containers")
* [examples/README.md](examples/README.md), [ports/rpi/README.md](ports/rpi/README.md),
  [ports/efi/README.md](ports/efi/README.md), [ports/dos/README.md](ports/dos/README.md)

## Inspiration

* [uEforth](https://github.com/flagxor/ueforth) by Bradley D. Nelson: Lugforth started as a fork of it.
  It is unofficial and not endorsed by him.
* [eForth Windows](https://github.com/MPETREMANN11/eForth-Windows) by Marc Petremann: 2048, the 3D
  library and the inference engine are ports of his work.
* [Forth is Fun](https://gitlab.com/garvalf/forth-is-fun): forthtoise, the turtle graphics (`examples/graphics/gfx_turtle.fs`)
* [r3forth](https://github.com/phreda4/r3) by Pablo Hugo Reda (phreda): tetris, snake and minesweeper
  are rewritten after his games.
* [eForth](https://github.com/chochain/eforth) of chochain, after Dr. C. H. Ting: the messages between
  threads (`threads`: `send recv`) and the lessons of Dr. Ting (`examples/lessons/`).
* [Taichi](https://github.com/taichi-dev/taichi): the cloth falling on a ball (`examples/graphics/gl_cloth.fs`) follows its
  example `mass_spring_3d_ggui.py`, written again in Forth.
* [WrithDeck](https://github.com/luginf/writhdeck): the model of `writhdeck`.
* [PyForth](https://github.com/dgadams/pyforth), by D. G. Adams: the look of its reference in PDF gave the idea of ours
  (style drawn anew).
* [BasicForth](https://github.com/bblodget/BasicForth), by Brandon Blodget (GPL v2, no code taken): the ideas of packages
  listed in git repositories with the whole commit, and of `make install`.
* [Dark Star](https://github.com/bblodget/basicforth-dark-star) for BasicForth, by Brandon Blodget: the idea of a sliding
  puzzle in Forth, `examples/games/gfx_floe.fs` (rules, levels and pictures are our own). The games
  of this kind go back to The Tinies (Macintosh, 1991).

Credits and licenses of the added code: [NOTICE](NOTICE).

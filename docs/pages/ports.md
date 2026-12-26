# Ports

| Platform | Directory | Notes |
|----------|-----------|-------|
| Linux, macOS | `ports/posix` | main build; macOS universal binary, SDL2 words tested |
| Windows | `ports/windows` | exe built with MSVC (CI) or MinGW (`ninja windows-mingw`); SDL2 console (`--gui`), `ls`, line editor, `ed`, `writhdeck` |
| Haiku, RenkuOS | `ports/posix` | 64-bit; tested on RenkuOS (a Haiku fork, x86_64, in VirtualBox): terminal, editors, most SDL2 examples; MIDI is refused; sockets and threads not tested; package on [Spritz Depot](https://spritzdepot.desktoponfire.com/app/io.github.luginf.lugforth); on Haiku, the `.hpkg` of the [latest release](https://github.com/luginf/lugforth/releases/latest) installs it |
| Termux (Android) | `ports/posix`, `ports/termux` | the terminal Lugforth built on the phone with `sh ports/termux/install.sh`; no SDL2 words (the APK has them); the `ui` windows, and the phone (battery, notifications...) with Termux:GUI and Termux:API; tested on an arm64 phone |
| DOS | `ports/dos` | 386 and up, 32-bit cells, DJGPP; text prompt, files, `ed`, `writhdeck`, `gfx` words (VESA, keyboard, mouse, Sound Blaster 16); tested in DOSBox and QEMU, not on a real PC |
| TIC-80 | `ports/tic80` | a wasm module for the TIC-80 fantasy console, 32-bit cells, with its API words; tested under node |
| Web | `ports/web` | browser, SDL2 words on a canvas |
| Android | `ports/android` | one APK: web version, native SDL2 version, native `ui` windows, or a link to Lugforth in Termux; command line |
| ESP32 | `ports/esp32` | Arduino sketch |
| Raspberry Pi Pico, Pico 2 | `ports/pico` | USB serial, `tools/pico_evaluate.py` loads a program |
| pico-ice | `ports/pico-ice` | RP2040 with an FPGA |
| Game Boy Advance | `ports/gba` | prototype, with a roguelike |
| Raspberry Pi 3/4, QEMU | `ports/rpi` | bare-metal AArch64, UART console, `sdl2` words (screen, text, images, keyboard/mouse, sound); tested under QEMU `virt` and `raspi3b` |
| PC x86-64 (UEFI) | `ports/efi` | bare-metal under UEFI (USB stick), shares the screen, console, input and `sdl2` code of `ports/baremetal` with the Pi; no sound, no mouse under QEMU; tested under QEMU + OVMF |

On Haiku the `ui` window words have two libraries: the native one, the
only one in the package, and IUP (`make -C ports/iup`). The native one is
taken first. From the source folder,
`export LUGFORTH_UI=$PWD/out/iup/liblugiup.so` chooses IUP,
`export LUGFORTH_UI=$PWD/out/haiku/liblughaiku.so` the native one, and
`unset LUGFORTH_UI` goes back to the usual order.

# Portages

| Plateforme | Dossier | Notes |
|----------|-----------|-------|
| Linux, macOS | `ports/posix` | version principale ; binaire universel macOS, mots SDL2 testés |
| Windows | `ports/windows` | exe compilé avec MSVC (CI) ou MinGW (`ninja windows-mingw`) ; console SDL2 (`--gui`), `ls`, éditeur de ligne, `ed`, `writhdeck` |
| Haiku, RenkuOS | `ports/posix` | 64 bits ; testé sous RenkuOS (dérivé de Haiku, x86_64, dans VirtualBox) : terminal, éditeurs, la plupart des exemples SDL2 ; le MIDI est refusé ; sockets et threads non testés ; paquet sur [Spritz Depot](https://spritzdepot.desktoponfire.com/app/io.github.luginf.lugforth) ; sous Haiku, le `.hpkg` de la [dernière release](https://github.com/luginf/lugforth/releases/latest) l'installe |
| Termux (Android) | `ports/posix`, `ports/termux` | le Lugforth du terminal, compilé sur le téléphone avec `sh ports/termux/install.sh` ; pas de mots SDL2 (l'APK les a) ; les fenêtres `ui` et les fonctions du téléphone (batterie, notifications...) avec Termux:GUI et Termux:API ; testé sur un téléphone arm64 |
| DOS | `ports/dos` | 386 et plus, cellules de 32 bits, DJGPP ; invite en mode texte, fichiers, `ed`, `writhdeck`, mots `gfx` (VESA, clavier, souris, Sound Blaster 16) ; testé sous DOSBox et QEMU, pas sur un vrai PC |
| TIC-80 | `ports/tic80` | un module wasm pour la console imaginaire TIC-80, cellules de 32 bits, avec les mots de son API ; testé sous node |
| Web | `ports/web` | navigateur, mots SDL2 sur un canevas |
| Android | `ports/android` | un APK : version web, version native SDL2, fenêtres natives `ui`, ou un lien vers Lugforth dans Termux ; ligne de commande |
| ESP32 | `ports/esp32` | sketch Arduino |
| Raspberry Pi Pico, Pico 2 | `ports/pico` | série USB, `tools/pico_evaluate.py` charge un programme |
| pico-ice | `ports/pico-ice` | RP2040 avec un FPGA |
| Game Boy Advance | `ports/gba` | prototype, avec un roguelike |
| Raspberry Pi 3/4, QEMU | `ports/rpi` | AArch64 en matériel nu, console UART, mots `sdl2` (écran, texte, images, clavier/souris, son) ; testé sous QEMU `virt` et `raspi3b` |
| PC x86-64 (UEFI) | `ports/efi` | matériel nu sous UEFI (clé USB), partage avec le Pi le code d'écran, de console, d'entrées et de `sdl2` de `ports/baremetal` ; pas de son, pas de souris sous QEMU ; testé sous QEMU + OVMF |

Sous Haiku, les mots de fenêtres `ui` ont deux bibliothèques : la native,
la seule du paquet, et IUP (`make -C ports/iup`). La native est prise en
premier. Depuis le dossier des sources,
`export LUGFORTH_UI=$PWD/out/iup/liblugiup.so` choisit IUP,
`export LUGFORTH_UI=$PWD/out/haiku/liblughaiku.so` la native, et
`unset LUGFORTH_UI` revient à l'ordre habituel.

Les notes propres au portage Android et au portage Game Boy Advance sont
sur la [page anglaise](../ports.html).

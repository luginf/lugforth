# lugforth on Android

Run `ninja` and `ninja web` once first (they generate `out/gen/posix_boot.h` and `out/web`).

**APK with both versions** (SDK command line tools and NDK, no gradle)

    SDL_SRC=/path/to/SDL2-2.32.x ports/android/build_apk.sh [arm64-v8a|x86_64|armeabi-v7a]
    adb install -r out/android/lugforth.apk

One package. A start screen offers:

* **Web version**: the web build in a WebView (terminal, Breakout, Drums, Roguelike).
* **SDL2 version**: the native binary inside `SDLActivity`, with an on-screen console.
  The examples are copied on first start to `Android/data/org.lugforth.app/files/examples`
  (never overwritten, so your files stay) and the console runs there.

Both have a hamburger bar at the top: arrows, Tab, Ctrl (tap it, then a letter: Ctrl+S, Ctrl+Q...),
a ⋮ button for the examples, text size (A- A+) and help, and back to the
start screen. Pinch out or in changes the text size. The console has history (up and down),
cursor keys and Tab completion of words and, in the SDL2 version, file names.

The console uses a smooth TrueType font (SDL2_ttf is fetched and built by the script,
DejaVu Sans Mono is bundled). SDL_image and SDL_mixer are not built yet, so the SDL2
version has no sprites or sound files (the roguelike and piano roll run only in the web version or on the desktop).

**Command line binary** (NDK)

    ports/android/build.sh aarch64        # also x86_64 for the emulator
    adb push out/android/lugforth-aarch64 /data/local/tmp/lugforth
    adb shell -t /data/local/tmp/lugforth

No SDL2 words in this mode. In Termux, rather build it there:
`sh ports/termux/install.sh` (see ports/termux/README.md).

**Old 32-bit tablets** (2026-12-06): `build_apk.sh armeabi-v7a` gives an APK for a Nexus 7 (2012)
with LineageOS 14.1 (Android 7.1.2, API 25; the minimum is API 24). Lugforth's cells are then 32
bits, as on the web. The command line binary (`build.sh armv7a`, now with `-static-libstdc++`)
ran on that tablet through `adb shell`: arithmetic, floats, threads, and `lib-needs` from a
deflated `lugforth-lib.zip`. The APK was installed there (`adb install -r`); its screens were not
opened from here. The version code comes from `BUILD` (2026.12.06.10 gives 2026120610), so an
update installs over the older one: the manifest no longer fixes it to 1.

**Colors of the SDL console** (2026-12-06): the ⋮ button has "Colors": seven presets (white on
black, black on white, white on blue, green on black...) or "Choose the two colors...". It types
`7 4 console-colors` in the console (text, background; 0 black 1 red 2 green 3 yellow 4 blue
5 magenta 6 cyan 7 white), which colors the whole window and keeps the choice. `fg` and `bg` are
the ANSI words: they only color what is printed after them. Written for the tablet, not opened
from here.

**Web version, all the examples** (2026-12-06): the APK now carries the whole web build (every game
page, `ui_live`, `ui_desktop`) and the start page lists them. The terminal's ⋮ button lists the same
files as the SDL version (`assets/examples`, one copy for both; the WebView serves `examples/...`
from there) and a tap types `include examples/...` through `lugrun` (platform.fs). The SDL version
copies the folder to its own files, which you can edit; the web one reads the APK's copy. Some
examples use words that only the SDL version has and stop with an error on the web.

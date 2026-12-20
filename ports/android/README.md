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

**IUP version: the `ui` windows in native widgets** (2026-12-13)

    ANDROID_NDK_HOME=... ports/android/build_iup_apk.sh [arm64-v8a x86_64 armeabi-v7a]
    adb install -r out/android/lugforth-iup.apk

A second APK, `org.lugforth.iup` ("Lugforth UI"), beside the one above. The `ui` words
(docs/en/10_UI.md) draw with the Android driver of IUP, in the iup-go tree that
`ports/iup/Makefile` fetches (same commit): real Android buttons, menus, dialogs
and a canvas, not a WebView. The script needs only the NDK and Go (Go 1.26 is
fetched by `go` itself): no SDK, gradle or javac.

* `libiupapp.so`, one per ABI: lugforth (`main_android.cpp` with `LUG_ANDROID_IUP`,
  entry point `IupEntryPoint`), IUP and its driver, the relay `ports/iup/lugiup.c`.
  `ui` finds the relay in that same library (`LUGFORTH_UI=libiupapp.so`).
* The Java part of IUP and AndroidX come compiled in `iup/libs/android/template.apk`
  of iup-go; `ports/android/iup/pack.go` (run inside `cmd/iupkg` of that tree, whose
  packages it uses) renames the package, puts our icon (as an adaptive icon: `-adaptive`, the mdpi entry of the template's `mipmap/ic_launcher` patched in `resources.arsc` into an `anydpi-v26` XML made by `make_adaptive_icon.sh`; a plain PNG is shrunk by the launcher; its foreground replaces the files of an unneeded drawable of the template, `-foreground`), adds the libraries and the
  files under `assets/resources`, and signs (`KEY_PEM=key.pem`, else the debug key
  of iupkg in `~/.cache/iupkg/debug.pem`).
* At start IUP copies `assets/resources` to the files of the app (again after each
  update, so the files there are not to be edited) and lugforth runs `start.fs`
  there (`ports/android/iup/start.fs`): a list of the ui programs (QARANTA, Chess,
  Draughts, Pig, Draw, Converter, Lugforth live, Desktop). The chosen one opens its
  window above the list, which stays (when the last window closes, IUP sends the
  app to the background, and a window opened then stays behind); `bye` does
  nothing there, so `ui-run bye` at the end of a program returns. Back on the
  program comes back to the list, Back on the list ends the app. What Forth prints
  goes to logcat (`adb logcat -s lugforth`).
* A `ui-row[` is an `IupMultiBox` on Android: what does not fit goes to the next
  line. The layout reads the EXPAND of a container in its attributes, which the
  map takes away from a multibox: `rows_expand` writes it again after `IupMap`,
  or the row takes all the height left. The driver calls `RESIZE_CB` before it
  takes the new width, so a second layout follows 30 ms later (a multibox knows
  its height from the previous layout).
* Forth runs on the main thread of Android. To wait for an event, `lug_wait`
  calls `IupMainLoop`, which handles the messages of Java (as a modal `IupPopup`
  does) until a callback puts an event in the queue (`wake` in lugiup.c). A long
  computation without waiting (QARANTA level 5) freezes the screen and can bring
  the "app not responding" dialog after 5 s.
* Tested in the emulator (Android 11 x86_64, without KVM: slow, with its own ANR
  dialogs): the list, Converter (the row wraps), QARANTA (board, buttons on two
  lines), Back to the list. The first build ran on the maintainer's phone (arm64),
  where the rows went past the edge of the screen: the wrapping came from that.

**One APK with the three versions** (2026-12-13)

    SDL_SRC=... ANDROID_NDK_HOME=... ports/android/build_all_apk.sh [abi]
    adb install -r out/android/lugforth-all.apk

`build_all_apk.sh` runs `build_apk.sh` and `build_iup_apk.sh`, then puts them in one package
(`org.lugforth.app`, signed with the key of `out/android/debug.keystore`, so it updates the
classic APK in place). The base is the template APK of iup-go (IUP's Java, AndroidX, resources);
`pack.go` adds the Java of the classic app as `classes2.dex`, its assets (`web`, `examples`,
`lib`, `forth`, `logo.png`) and its libraries (`libSDL2`, `libSDL2_ttf`, `libmain`). The manifest
is `app/AndroidManifest_all.xml`, compiled by `aapt2 link -I template.apk` so that the resource
ids stay those of the template's `resources.arsc`. The start screen has a third card, "Native
windows (UI)", shown when `io.github.gen2brain.iupgo.IupLaunchActivity` is in the package; it
starts the IUP version, whose own launcher entry is removed. The examples exist twice in the
APK (`assets/examples` for web and SDL2, `assets/resources/examples` for IUP): about 8 MB for
armeabi-v7a. The separate IUP APK (`org.lugforth.iup`) stays buildable; uninstall it once this
one is installed. The release workflow publishes this APK (arm64-v8a) since 2026.12.16.2.
Built for armeabi-v7a (Nexus 7); the start screen and the three versions were
not opened from here.

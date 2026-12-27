# Lugforth in Termux (Android)

The terminal Lugforth of `ports/posix`, built inside
[Termux](https://termux.dev) on the phone: the prompt, `ed`,
`writhdeck`, `blocks-editor`, the files, the line editor, the pager,
sockets. For the
graphics and the games on a phone, the APK of `ports/android` is the
better way (touch, a native SDL2 window, no X11).

## Install

From a git clone (the build reads the revision with git):

    pkg install git
    git clone https://github.com/luginf/lugforth
    sh lugforth/ports/termux/install.sh     # --test: also the tests

`install.sh` installs what is missing (`clang`, `python`, `ninja`),
runs `configure.py` and `ninja`, and copies `lugforth` and
`lugforth-mini` into `$PREFIX/bin`. By hand it is the same as on
Debian: `python3 configure.py && ninja posix`.

Without building: the Android app of Lugforth (since 2026.12.26.1)
carries this lugforth; its card "Termux version" copies the command that
installs it (see ports/android/README.md).

To remove it, however it was installed: `sh
lugforth/ports/termux/uninstall.sh`. The settings (`~/.config/lugforth`),
the clone and the packages stay.

A lugforth that belongs to a package (`pkg install lugforth`, not
published yet) is left alone: `install.sh` and `uninstall.sh` stop and
say so, the Android app starts it as it is.

`CANNOT LINK EXECUTABLE "ninja": cannot locate symbol...`: a package just
installed is newer than the libraries of a Termux that was not upgraded
for long (seen on a Meebook M6). `pkg upgrade` cures it; `install.sh`
now does it when one of its tools does not start.

With a 32-bit Android (`uname -m` says `armv8l` or `armv7l`) the cells
have 32 bits, as in the browser. The engine tests were run as 32-bit ARM
under qemu (glibc), not in a 32-bit Termux.

## What differs from Debian

`configure.py` sees Termux (`TERMUX_VERSION`, a `PREFIX` in
`com.termux`, or the `android` platform of Python 3.13 and later):

- It compiles with `clang++` (Termux has no gcc), with `-x c++`, since
  `main.c` is C++, and without two warnings that only clang gives.
- It builds a position independent executable (`-fPIE -pie`, no
  `-no-pie`): Android refuses to run any other kind.
- `strip` falls back on `llvm-strip` when binutils is missing.

Because of the second point, the binary is loaded at another address at
each run (ASLR). An image made by `save` or `remember` holds the
addresses of the code, so `restore` and `revive` refuse an image of
another run ("This image was saved by another run") instead of jumping
into it. Save the source and `include` it again.

## The phone: Termux:API

Needs the app Termux:API (from the same shop as Termux: F-Droid or
GitHub, not one of each) and `pkg install termux-api`.

    lib-needs termux_api
    s" Hello" termux-toast
    termux-battery% .
    s" music" termux-volume@ .
    s" Your name?" termux-ask type

| words | |
|---|---|
| `termux-toast ( a n -- )` `termux-vibrate ( ms -- )` `termux-speak ( a n -- )` `termux-torch ( f -- )` | |
| `termux-battery% ( -- n )` `termux-battery ( -- a n )` | the second one gives the JSON: temperature, status... |
| `termux-clipboard@ ( -- a n )` `termux-clipboard! ( a n -- )` | |
| `termux-notify ( text n title n id -- )` `termux-notify-remove ( id -- )` | the same id replaces it |
| `termux-volume@ ( stream n -- n )` `termux-volume! ( n stream n -- )` | music, ring, alarm, notification, system, call |
| `termux-ask ( title n -- a n )` `termux-confirm ( title n -- f )` | dialogs of Android |
| `termux-cmd ( a n -- )` `termux-arg ( a n -- )` `termux-arg# ( n -- )` `termux-in ( a n -- )` `termux-run ( -- a n )` | any other command: `s" wifi-connectioninfo" termux-cmd termux-run` |
| `termux-ms` `termux-status` | time limit (10000 ms, -1 for none); how the last command ended |
| `json-get ( a n key n -- a n )` `json-nth ( a n i -- a n )` `json-text` `json-number` `json-true?` | reading the answers |

There is no shell between Forth and the command: a text needs no quotes.
Android asks for the permissions (location, SMS...) the first time.

## The `ui` words

The windows of `docs/en/10_UI.md`, in native Android widgets, with the
app Termux:GUI (from the same shop as Termux). `install.sh` builds
`liblugtermux.so` (`lugtermux.c`) into `$PREFIX/lib`, where `ui` finds
it. The programs are those of the other systems, unchanged:

    lugforth-games            # the list of the seven games in windows
    cd examples/games/reversi && lugforth ui_reversi.fs

`lugforth-games` is `examples/games/ui_games.fs`, which `install.sh`
copies with its games into `$PREFIX/share/lugforth/games`. Back on a
game comes back to the list, Back on the list ends it.

- The menu bar is the button at the top left; its menus open under it
  (a tap outside or Back closes them). Back is the close box.
- A row too wide for the screen goes on the next line. A canvas takes
  the room left; with a panel of settings under it, it has the width of
  the screen and the panel scrolls. Turned, the panel goes beside it.
- Light or dark as the phone, then as `ui-dark!` says.
- Not there: the windows inside a window (`ui-area[`, so
  `ui_desktop.fs`), the colours of `ui-code` (a plain box of text), bold
  (the text is larger), the pictures other than PNG. The app tells no
  key: `ui-onkey` never runs. `ui-width!` and `ui-stretch` do nothing.
- While the list of a choice, a question or a file is open, the timers
  wait. An open menu does not stop them.

## Native windows in Forth: Termux:GUI

Needs the app Termux:GUI, from the same shop too. No package.

    lib-needs termux_gui
    0 value name
    : hello ( -- )   name tg-text@ tg-toast ;
    : demo ( -- )
       tg-open tg-activity
       tg-page[
         s" Your name" tg-label drop
         s" " tg-entry to name
         s" Hello" tg-button ['] hello swap tg-on
       ]tg-page
       tg-run ;

`examples/system/termux_demo.fs` is a longer one.

| words | |
|---|---|
| `tg-open` `tg-activity` `tg-run` `tg-quit` `tg-close` | connect, open a window, wait for its end (Back or `tg-quit`) |
| `tg-page[ ]tg-page` `tg-col[ ]tg-col` `tg-row[ ]tg-row` `tg-scroll[ ]tg-scroll` | layouts; a page is a column that scrolls |
| `tg-label` `tg-button` `tg-entry` `tg-textarea ( a n -- id )` `tg-check` `tg-switch ( a n f -- id )` `tg-spinner` `tg-progress ( -- id )` | the views |
| `tg-text@ ( id -- a n )` `tg-text!` `tg-checked!` `tg-progress!` `tg-visible!` `tg-size!` `tg-margin!` `tg-colour!` `tg-background! ( x id -- )` `tg-focus` `tg-delete ( id -- )` | reading and changing them; colours are `$RRGGBB` |
| `tg-dark! ( f -- )` `tg-dark@` `tg-phone-dark? ( -- f )` | a dark page (at first) or a light one, for the views made after it; the choice made in Android |
| `tg-list[ ( id -- )` `tg-item ( a n -- )` `]tg-list` `tg-select ( i id -- )` | the lines of a spinner |
| `tg-on ( xt id -- )` | xt runs at each event of the view |
| `tg-type ( -- a n )` `tg-id` `tg-value ( key n -- a n )` | the event: `s" set" tg-value json-true?` for a check box |
| `tg-notice ( f id a n -- )` | more events: `-1 id s" Text" tg-notice` (LongClick, FocusChange, Touch) |
| `tg-wait ( ms -- f )` `tg-dispatch` `tg-done?` | a loop of your own, instead of `tg-run` |
| `tg-method` `tg-for` `tg-int` `tg-text` `tg-bool` `tg-json` `tg-send` `tg-call` | any other method of the plugin: see its `Protocol.md` |

To change the theme of a page that shows, make it again: `tg-page[`
outside any layout replaces the page and forgets its actions (the switch
"Dark" of the example does so, and keeps the name typed). In a light
page `tg-check` makes a switch, since the plugin draws an empty box in
white. `tg-background!` tints what the view draws (a button, the line of
an entry, the arrow of a spinner): it does not fill a label.

Filling a spinner sends an event `itemselected` for its first line. A
text given by `json-text` or `tg-text@` lives until the fourth next one.

Tests, on Linux and in Termux, without the apps: `make -C ports/termux
test` (false commands, a false plugin). On the phone the real ones were
tried by hand, rotation too; not tried: the commands that ask for a
permission.

## State

Run on a phone on 2026-12-24 (arm64, Android 16, Termux 0.118.3):
`install.sh --test` passes, and the pty tests of the editors. Which `ui`
programs were tried is in `docs/en/dev/PORTS.md`, "Termux". Android
lets nobody write in `/tmp`: a program takes `$TMPDIR`. Bionic, the libc
of Android, has the same layout as glibc on 64 bits for what the Forth
reads (`dirent`, `termios`, `winsize`, the `O_*` and `MAP_*` values),
and `dlsym(RTLD_DEFAULT, ...)` finds its functions. 32-bit phones
(armv7) were not looked at.

The SDL2 words could run under Termux:X11 (`pkg install x11-repo sdl2`),
but Termux names its libraries without the version suffix
(`libSDL2-2.0.so`, not `libSDL2-2.0.so.0`): not done, the APK covers it.

# Quick start

Everything is on the releases page of the project,
<https://github.com/luginf/lugforth/releases>. The web version needs
nothing at all: open <https://luginf.github.io/lugforth/> and use the
terminal page.

| You have | Do this |
|---|---|
| Linux | Download the AppImage, make it executable (`chmod +x`) and run it: from a terminal you get the prompt, a double click opens the console window. Or take the tarball and run `lugforth`. |
| Windows | Unzip the `windows-x64` archive and run `lugforth.exe`, or double click `lugforth-gui.bat` for the console window. Run it from its own folder. |
| macOS | Unzip the `macos` archive; the first time, right click and Open. The graphics need `brew install sdl2 sdl2_ttf`. |
| Android | Install the APK. Its start screen offers three versions: the terminal (web), the SDL2 games and the native windows. |
| Any browser | Open the site above: no installation, the same prompt and the games run in the page. |
| a Raspberry Pi, a PC, a Pico, an ESP32, DOS | See [chapter 15](#15-beyond-the-pc). |
| the sources | `git clone https://github.com/luginf/lugforth`, then `python3 configure.py && ninja posix`; the program is `out/posix/lugforth`. |

Start `lugforth`. A banner, then the prompt `>`. Type this and press
Enter:

```
> 2 3 + .
5  ok
> : hello ." Hello, Forth!" cr ;
> hello
Hello, Forth!
```

If that works, you are ready for chapter 1. The `examples` folder next
to the program holds games and demos to read and run later:
`lugforth examples/games/gfx_snake.fs` plays Snake.

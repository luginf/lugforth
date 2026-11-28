# Lugforth

A small Forth interpreter: a C kernel plus Forth boot code, in the
spirit of (u)eForth.

<div class="cards">
<div class="card"><h3>Download</h3>
<a href="https://github.com/luginf/lugforth/releases/latest">The manual (PDF)</a>.
Builds on the <a
href="https://github.com/luginf/lugforth/releases/latest">latest
release</a>: Linux (tarball, AppImage), Windows (zip, built with MSVC or
MinGW, with the SDL2 DLLs, examples and docs), macOS (zip), Android
(APK), Raspberry Pi and PC UEFI images. The zips carry
<code>examples/</code> and <code>docs/</code>.</div>
<div class="card"><h3>Try it</h3>
The <a href="demo/terminal.html">web version</a>,
<a href="demo/gfx_breakout.html">Breakout</a>,
<a href="demo/gfx_drums.html">drums</a>, a
<a href="demo/gfx_roguelike.html">roguelike</a>, and
<a href="demos.html">more</a>.</div>
<div class="card"><h3>Reference</h3>
<a href="words.html">Words</a>, each with its stack effect, and
<a href="sdl2.html">graphics and sound</a>.</div>
<div class="card"><h3>Platforms</h3>
Linux, macOS, Windows, Haiku / RenkuOS, web, Android, Raspberry Pi, PC
(UEFI), ESP32, Raspberry Pi Pico, pico-ice, Game Boy Advance, Termux, DOS, TIC-80. See <a
href="ports.html">ports</a>.</div>
</div>

## Strong points

* **Standard**: passes the 12 word sets of the Forth 2012 test suite
  run on it (floating point is not run).
* **Small**: one program of about 400 KB on Linux, about 180 KB for the
  mini version.
* **Graphics and sound**: windows, drawing, images, text, sound and ABC
  tunes with the same `gfx` words on the desktop (SDL2) and in the
  browser.
* **Easy to explore**: `see` shows how a word is written (the C code of
  a primitive too), `which` where it comes from, `words-all` everything
  that is loaded. At the prompt, history, cursor keys, Tab completion
  and a pager.
* **Tidy**: the words are in layers, with the standard ones apart.
* **Tools included**: two text editors, <code>ed</code> and
  <code>writhdeck</code>, and a console window
  (<code>lugforth --gui</code>).
* **Many machines**: from a PC or a phone to bare metal, a
  microcontroller or a Game Boy Advance.
* **Examples**: games, 3D wireframes, a Z-machine interpreter for
  interactive fiction, an inference engine, benchmarks.

## Quick start

```
git clone https://github.com/luginf/lugforth.git
cd lugforth
sudo apt install ninja-build
./configure.py
ninja
out/posix/lugforth
```

```
> : square dup * ;
> 12 square .
144  ok
```

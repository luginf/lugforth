# Lugforth

<p class="logo"><img src="logo.png" alt="" width="96" height="96"></p>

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
The <a href="demo/terminal.html?run=ui_live.fs">live version on the web</a>,
the <a href="demo/terminal.html">web console</a>,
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

## Screenshots

<div class="shots">
<figure><a href="shots/roguelike.png"><img src="shots/roguelike.png" alt="A hero with a sword in the lit corridors of a dungeon seen from above, a green potion and a row of hearts" loading="lazy"></a><figcaption><a href="demo/gfx_roguelike.html">Roguelike</a></figcaption></figure>
<figure><a href="shots/pinball.png"><img src="shots/pinball.png" alt="A pinball table drawn in magenta and cyan, titled Night Strike" loading="lazy"></a><figcaption><a href="demo/gfx_pinball.html">Pinball</a></figcaption></figure>
<figure><a href="shots/raycaster.png"><img src="shots/raycaster.png" alt="A maze seen in 3D with a small map in the corner" loading="lazy"></a><figcaption><a href="demo/gfx_raycaster.html">Raycaster</a></figcaption></figure>
<figure><a href="shots/drums.png"><img src="shots/drums.png" alt="A drum machine with a grid of sixteen steps for four drums" loading="lazy"></a><figcaption><a href="demo/gfx_drums.html">Drum machine</a></figcaption></figure>
<figure><a href="shots/fm-synth.png"><img src="shots/fm-synth.png" alt="A synthesizer with sliders and a piano keyboard, a chord held" loading="lazy"></a><figcaption><a href="demo/gfx_fm.html">FM synthesizer</a></figcaption></figure>
<figure><a href="shots/ui-draw.png"><img src="shots/ui-draw.png" alt="A drawing program with tools as pictures and a palette, showing Lugforth written with squares above a house, trees and flowers" loading="lazy"></a><figcaption><a href="demo/terminal.html?run=ui_draw.fs">Drawing</a>, a program in a native window</figcaption></figure>
<figure><a href="shots/writhdeck.png"><img src="shots/writhdeck.png" alt="A text editor on a black screen, with a status line" loading="lazy"></a><figcaption><code>writhdeck</code>, the editor for writing</figcaption></figure>
<figure><a href="shots/console.png"><img src="shots/console.png" alt="The Lugforth console: a word is defined, run and decompiled" loading="lazy"></a><figcaption>The console window, <code>lugforth --gui</code></figcaption></figure>
<figure><a href="shots/lugforth_haiku01.png"><img src="shots/lugforth_haiku01.png" alt="On a Haiku desktop, the source of a program in writhdeck beside its unit converter window" loading="lazy"></a><figcaption>On Haiku: <code>writhdeck</code> and the unit converter</figcaption></figure>
</div>

## Strong points

* **Standard**: passes the 12 word sets of the Forth 2012 test suite,
  and its floating-point tests (with single floats, on some systems,
  three cases that need doubles fail).
* **Small**: one program of about 400 KB on Linux, about 180 KB for the
  mini version.
* **Graphics and sound**: windows, drawing, images, text, sound and ABC
  tunes with the same `gfx` words on the desktop (SDL2) and in the
  browser.
* **Easy to explore**: `help dup` shows what the manual says of a word
  (Linux, macOS, Haiku, Termux), `see` shows how a word is written (the
  C code of a primitive too), `which` where it comes from, `words-all`
  everything that is loaded. At the prompt, history, cursor keys, Tab
  completion and a pager.
* **Packages** (Linux, macOS, Haiku, Termux): `lugforth --pkg` fetches
  programs and libraries made by others, from the git lists you choose.
* **Tidy**: the words are in `layers`, with the standard ones apart.
* **Tools included**: two text editors, <code>ed</code> and
  <code>writhdeck</code>, and a console window
  (<code>lugforth --gui</code>).
* **Many machines**: from a PC or a phone to bare metal, a
  microcontroller or a Game Boy Advance.
* **Easy to give away** (Linux): `lug-turnkey` packs a program and the
  files its sources name into one `.lug` file, with a renamed copy of
  lugforth that runs it.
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

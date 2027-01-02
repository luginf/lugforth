# gfx: graphics, keys and sound (SDL2 on POSIX)

Windows, drawing, keyboard, mouse, images, text and sound for games,
through the shared libraries of SDL2. Nothing is linked into `lugforth`:
the libraries are opened at run time (`dlopen`) the first time you use
them.

```forth
gfx                          \ load, gfx becomes your vocabulary
3 to zoom  320 240 screen     \ 320x240 logical pixels, shown 3 times bigger
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

Examples: `gfx_demo.fs` (tour of the words), `gfx_breakout.fs` (a
game, about 200 lines), `gfx_drums.fs` (16-step drum machine),
`fm/gfx_fm.fs` (two operator FM synthesizer, MIDI in, kept out of the
interpreter: see `fm/README.md`), `music/synth/gfx_synth.fs` (a
synthesizer in stereo, with a chorus and a reverb), `gfx_pianoroll.fs` (piano roll with
soundfont playback and export to `.mid` and ABC, POSIX only),
`gfx_roguelike.fs` (tile sheet, with music), `gfx_3d.fs` (turning
wireframe cube, pyramid and octahedron), `gfx_2048.fs` (2048 with a
slide and pop animation, `--no-anim` turns it off; digits drawn from a
3x5 bitmap), `pinball/pinball.fs` (a pinball in the style of Night
Mission, fixed point physics). Breakout, drums, the FM synthesizer and
roguelike also run in the browser.

`gfx` was first named `sdl2`; the old names still work (see
[Names](#names)). The same short words run without SDL on the boards,
DOS and the web.

All words: [09_GFX-words.md](09_GFX-words.md). The short words also exist in
the web build, see [08_GFX-web.md](08_GFX-web.md).

## Names

The loaders have neutral names, as the words run with or without SDL.
Each old name still works and does the same:

| Loader | Old name | POSIX, Windows, macOS | Boards (Pi, PC) and DOS | Web |
|---|---|---|---|---|
| `gfx` | `sdl2` | loads SDL2: window, drawing, keys, mouse, beeps | the framebuffer, the same words | the canvas, the same words |
| `gfx-image` | `sdl2-image` | loads SDL2_image: images from files | `gfx`: the images are built into the kernel | `gfx`: images by URL |
| `gfx-font` | `sdl2-ttf` | loads SDL2_ttf: TrueType fonts | `gfx`: `load-font` scales the built-in 8x8 font | not there (no text words) |
| `gfx-sound` | `sdl2-mixer` | loads SDL2_mixer: sound files, music, soundfont | `gfx`: no files, the synthesizer only | `gfx`: no MIDI, no soundfont |
| `gfx-abc` | `sdl2-abc` | tunes in ABC notation, through the mixer | the same, by the synthesizer | the same, by WebAudio |

So a program that says `gfx gfx-font` runs on Linux and on a Pi alike.
The raw names of the C libraries (`SDL_Init`, `TTF_OpenFont`,
`Mix_PlayMusic`...) keep their SDL names, on POSIX only.

## Packages

| Loader        | Library needed       | Debian/Ubuntu package  | Adds                        |
|---------------|----------------------|------------------------|-----------------------------|
| `gfx`        | libSDL2-2.0.so.0     | `libsdl2-2.0-0`        | window, drawing, input, beeps |
| `gfx-image`  | libSDL2_image-2.0.so.0 | `libsdl2-image-2.0-0` | sprites (PNG, JPG, BMP...)  |
| `gfx-font`    | libSDL2_ttf-2.0.so.0 | `libsdl2-ttf-2.0-0`    | text with TrueType fonts    |
| `gfx-sound`  | libSDL2_mixer-2.0.so.0 | `libsdl2-mixer-2.0-0` | sound files, music, mixing, soundfont |
| `gfx-abc`    | (`gfx-sound`, and a soundfont for MIDI) | `fluid-soundfont-gm` or your own `.sf2` | tunes in ABC notation |

Typing a loader again puts `gfx` back on top. All words below live in
the `gfx` vocabulary, with the raw C names (`SDL_Init`, ...) for
anything without a short word. `gfx` is also where your definitions go.

## Short words (`gfx`)

Screen: `screen ( w h -- )`, `close-screen`, `zoom` (value, set before
`screen`), `title ( a n -- )`, `fullscreen ( f -- )`, `cursor ( f -- )`,
`width`, `height`.

On a Linux text console (no X, no Wayland) SDL2 draws with its KMSDRM
driver; the windows, keyboard and mouse work and `flip` draws an arrow
for the mouse. You must be in the `input` group, and `SDL_VIDEODRIVER`
is chosen by SDL (or set `SDL_VIDEODRIVER=kmsdrm`). Details and traps:
`docs/en/dev/PORTS.md`.

Colors: `color ( $rrggbb -- )`, `rgb ( r g b -- )`,
`rgba ( r g b a -- )`, `alpha ( a -- )`, and named colors
`black white red green blue yellow cyan magenta orange purple pink brown gray`
(`red color`), and `ink ( n -- )`, a color by number from 0 to 15 (0
black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6 cyan, 7 white...).

Drawing: `cls`, `dot ( x y -- )`, `line ( x1 y1 x2 y2 -- )`,
`box ( x y w h -- )`, `frame ( x y w h -- )`, `hline ( x y w -- )`,
`disc ( cx cy r -- )`, `circle ( cx cy r -- )`, `flip`,
`pixel@ ( x y -- $rrggbb )`.

Pixels from memory: `draw-pixels ( a w h x y dw dh -- )` draws w x h
pixels of 32 bits (`$rrggbb`, as `l!` writes them) from the address a,
stretched to dw x dh at x y; `draw-indexed ( a w h pal x y dw dh -- )`
takes one byte a pixel, the number of a color in the cells at pal (a
palette of `$rrggbb`). A whole frame drawn in memory is shown at once
(the TIC-80 words below do so). `draw-indexed-key ( a w h pal key x y
dw dh -- )` leaves the color number key transparent, so a second layer
goes over the first; `draw-pixels-blend` (POSIX) keeps the alpha byte
of `$aarrggbb`.

Frame loop: `events` (call once per frame), `quit?`, `quit!`, `wait`,
`ticks ( -- ms )`, `delay ( ms -- )`, `dt` (ms taken by the last frame).

Input: `pressed? ( key -- f )` with `[char] a`, `key-left key-right
key-up key-down key-space key-enter key-esc key-tab key-backspace`,
`LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`, `mouse-x`, `mouse-y`,
`last-key`, `wheel`, `typed` (the next typed character, for a prompt in
the window), `unpress`. Same names and meaning as the generic graphics
interface. `scan? ( scancode -- f )` tells whether a key is held by its
place on the keyboard (SDL scancode: 4 is the key A of a QWERTY, 20 is
Q...), whatever the layout: use it for a piano or WASD style row of keys
that must not move on an AZERTY keyboard. `pad-button? ( player button
-- f )`: button 0 to 7 (up, down, left, right, A, B, X, Y) of gamepad 0
to 3, the left stick counting as the arrows (SDL game controllers, the
Gamepad API of the browser; not in the static build, which has no
joystick support).

Beeps (no library beyond libSDL2): `beep ( freq ms -- )` queues a tone,
so several `beep` in a row play as a melody. `wave` sets the shape (0
square, 1 triangle, 2 saw, 3 noise, 4 sine), as `color` sets the color:
`1 wave`, or the words `square triangle saw noise sine`.
`beep-volume ( n -- )` and `pitch-drop ( n -- )` work the same way; read
a setting back with `wave@`, `beep-volume@`, `pitch-drop@`. `to wave`
still works. Also `silence`, `beeping?`. Samples computed by the
program: `audio-queue ( a n -- )` plays n samples of 16 bits (mono,
44100 Hz) after those queued before, `audio-queued ( -- n )` tells how
many wait (the sound of TIC-80 below uses them).

Stereo: the sound has one channel until `audio-stereo` opens two (until
`close-screen`, or `audio-mono`). Then `hit-pan ( n -- )` places the next
hits (see below), from -100, left, to 100, right, as in
`-60 hit-pan  200 80 drum-hit`; `beep` and `play` stay in the middle.
`audio-queue2 ( a n -- )` plays n pairs of 16-bit samples, left then
right, and turns the stereo on by itself. A program that computes its
sound puts a word ( n -- ) in `stereo-hook`: it adds n samples to the
cells of `mix`, the left, and of `mix-right`, as
`music/synth/gfx_synth.fs` does. Not on the boards, and no `stereo-hook`
on the web.

`play ( a n -- )` queues notes written in MML (Music Macro Language, the
`PLAY` of the BASICs of MSX, GW-BASIC and QBasic):
`s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play`.

| Command | Meaning |
|---|---|
| `c d e f g a b` | a note; `#` or `+` after it sharpens, `-` flattens |
| a number after a note | its length: 4 quarter, 8 eighth, 1 whole; a dot adds half (`c4.`) |
| `r` or `p` | a rest (same length syntax) |
| `o4` | the octave, 0 to 8; `o4 c` is the middle C (262 Hz) |
| `<` `>` | one octave down, up |
| `l8` | the default length |
| `t120` | the tempo, in quarters a minute |
| `n49` | a note by number: n1 is the lowest C (octave 0), n49 is the middle C; n0 is a rest |
| `&` | ties a note to the next one of the same pitch: `c4&c8` |
| `v8` | the volume, 0 to 15 (it sets `beep-volume`) |
| `w1` | the wave, as `1 to wave` (not part of the usual MML) |

Spaces are free; the settings stay from one `play` to the next.
Differences from the dialects: the octave numbering is the MSX one
(`o4 c` is the middle C; check a tune written for another dialect, they
differ); no chords, no `m` modes (legato, staccato) and no `x` (play a
string variable). It works at the prompt after `gfx` (the console
window, the boards, the web page).

Several voices: a comma in the string starts another voice, and the
voices start together (`s" o4 e d c d e e e2, o3 c1 g1" play`). 4 voices
at most, 512 notes each; each voice begins with the octave, length,
tempo, wave and volume the `play` started with. On Linux the voices are
mixed into one buffer and queued whole (so a very long tune takes a
moment to prepare); on the boards each voice has its own queue; on the
web page the notes of every voice are scheduled from the same moment.

Envelope: `adsr ( attack decay sustain release -- )` (ms, ms, percent,
ms) shapes every `beep` and every note of `play`; the release is the end
of the note, not added to it. `adsr@` reads the values, `adsr-off`
removes the envelope (the default). Hits and ABC tunes are not affected.

Hits: `drum-hit ( freq ms -- )` starts at once and plays over other
sounds (8 at a time), fading out; `pitch-drop` (percent) makes the pitch
fall, enough for a kick drum. Call `flip` or `delay` regularly, as a
game loop does. Use `beep` or `drum-hit` in a program, not both.

## Images (`gfx-image`)

`load-image ( a n -- img )`, `free-image`, `image-size ( img -- w h )`,
`draw ( img x y -- )`, `draw-size ( img x y w h -- )`,
`draw-part ( img sx sy sw sh x y w h -- )` for sprite sheets,
`image-alpha`, `image-tint`. Load images after `screen`. A name with
directories that is not found is tried again without them, so
`s" examples/tiles.png" load-image` also works from inside `examples/`.

`load-image` takes the name of a file (PNG, JPG, BMP...) and leaves
a number, the image: keep it in a `constant` or a `value`, and give it
to the words that draw. From the top of the sources:

```forth
gfx-image
400 300 screen
s" docs/images/lugforth_logo.png" load-image constant logo
logo image-size . .                        \ 96 96
$202040 color cls
logo 10 10 draw                            \ its own size, corner at 10 10
logo 150 10 192 192 draw-size              \ twice as big
logo 23 14 49 38  10 150 98 76 draw-part   \ a piece of it: the name, x2
flip
```

Nothing shows before `flip`, like the other drawing words. In a
game, draw the images again at each frame, after `cls`. `free-image`
gives the memory back when the image is no longer needed. A name that
cannot be read stops with the error of SDL; `try-image` leaves 0
instead.

## Text (`gfx-font`)

`load-font ( a n pt -- font )`, `font ( font -- )`, `free-font`,
`text ( x y a n -- )` in the current color, `text-size ( a n -- w h )`.

## Sound (`gfx-sound`)

`load-sound ( a n -- snd )`, `play ( snd -- )`, `free-sound`,
`sound-volume`, `stop-sounds`, `sounds-playing`,
`load-music ( a n -- mus )`, `music ( mus -- )` (loops), `music-once`,
`stop-music`, `music-volume`, `music?`, `free-music`. Overlapping sounds
are mixed.

Music files: OGG, MP3, FLAC, Opus, WAV, MOD and MIDI, as far as your
SDL2_mixer has the decoders. MIDI needs a soundfont:
`soundfont ( a n -- )` sets a `.sf2` or `.sf3` (`soundfont?` returns a
flag instead of throwing). The name is tried as given, then in the
current directory, then in the script's directory, so
`s" mygame.sf2" soundfont` finds a file beside the program. Without one,
FluidSynth uses the system soundfont if there is one.

## Tunes (`gfx-abc`)

Tunes written in [ABC notation](https://abcnotation.com/), a text format
for melodies, can be played with the soundfont. Type `gfx-abc` once (it
loads `gfx-sound` if needed). Since ABC uses the bar character, write
the tune with `r~ ... ~`, a multi-line string that ends at a tilde:

```forth
sdl2-abc
s" gm.sf2" soundfont?  drop        \ optional, a soundfont beside the program
: tune r~ X:1
T:Scale
M:4/4
L:1/4
Q:1/4=120
K:C
%%MIDI program 0
C D E F | [CEG]2 z2 |
~ ;
tune abc-play                      \ once; abc-loop repeats; tune-stop stops
```

`abc ( a n -- )` reads the tune; `tune-play`, `tune-loop`, `tune-stop`
and `tune-playing?` play it; `abc-play` and `abc-loop` do both. After
`abc` you can change `tune-bpm` and `tune-program` (General MIDI
instrument), read `tune-ms` and `tune-notes`, or write a MIDI file with
`tune-save`.

Understood: `K:` `L:` `M:` `Q:` and `%%MIDI program n`; notes,
accidentals, octave marks, lengths, rests, chords, ties, broken rhythm,
tuplets, bar lines. Skipped: chord symbols, decorations, grace notes,
comments, lyrics. Not supported: repeats, several voices, tempo changes.
At most 1024 notes. The web build has the same words with a simple
synthesizer.

## Console window (`sdl2_console.fs`)

In the console window, `graphic` makes the drawing words work at the
prompt (`0 0 100 100 line`): a 640x480 texture receives them, drawn
under the text from its top left corner; `cls` clears it, `flip` redraws
the window. It is shown a whole number of times its size, so that its
pixels stay sharp: as many times as the window holds, or `n
graphic-zoom` (`2 graphic-zoom`, 0 for automatic; what does not fit is
cut). A window smaller than the drawing shrinks it. `w h graphic-size`
sets the size of the texture (16 to 4096).
A program that calls `screen`
ends it. The pen is saved and restored around each redraw.

`w h screen` typed at the prompt of the console window (not run by a
program loaded with `include` or from the menu) does the same as `w h
graphic-size`: its own window would be covered by the text at the next
key, so the console takes the window back and the drawing words typed
next draw under the text, as in the example of the images above. `cls`
clears the layer to transparent there: the text stays readable, and the
color of `cls` is not seen.

`n graphic-paper` gives the drawing a background: the next `cls` fills
it with that color instead of clearing it to transparent (`4
graphic-paper cls`: blue paper; `-1 graphic-paper` goes back to
transparent, the default). It changes nothing until the next `cls`.

`fg bg console-colors` sets the colors of the text and of the background
of the console window, as `SCREEN 7,4` in the BASIC of the Thomson TO7:
`7 4 console-colors` writes white on blue. A number from 0 to 15 is a
color of `ink` (0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6
cyan, 7 white, then 8 gray to 15 light gray), any other is `$rrggbb`
(`$ffb000 0 console-colors`), and -1 keeps a color as it is (`-1 1
console-colors`: red background). It is found at the bare prompt, with
no `graphic` first; the text already written takes the new colors, and
so does what the drawing layer leaves transparent. With the menu
(`desktop`), the colors are kept in `lugforth.ini` like those of the
Colors menu. On Android the same word works (same code, not tried on the
phone), but nothing keeps the colors for the next start.

`lugforth --gui [file.fs]` opens a console window (`type` and `key` go
to an SDL window). The code is part of the binary: `gui-load` loads it,
then `desktop console` starts it (Android uses
`gui-load smooth-font console`). Without SDL2 or a display, `--gui` says
so and keeps the terminal.

The menu is hidden: the button at the top right, or F10, shows it (a
right click on the open menu closes it; a right click on the button
hides the button, and on its place shows it again) (Examples, only when
the folder holds `.fs` files, View, Colors, Font, Help). Examples lists
the `.fs` files of `LUGFORTH_EXAMPLES` (default: the current directory).
Colors has a color picker for the text and for the background (a square
of saturation and brightness, a strip of hues, the hex value) and a few
themes. Alt+Enter, or View, toggles full screen. Font lists the fixed
width TrueType and OpenType fonts found in `/usr/share/fonts`,
`~/.local/share/fonts` and `~/.fonts` (the wheel scrolls a long menu).
View also has More margin and Less margin (`margin=` in the `.ini`, in
pixels). Also: mouse selection (copied), middle click or Ctrl+V to
paste, wheel or PageUp/PageDown to scroll back, Ctrl+wheel, Ctrl +/-,
Ctrl 0 for the text size. ASCII only.

Settings are kept in `lugforth.ini` in `~/.config/lugforth` (or
`LUGFORTH_HOME`):

```
size=15
fg=D2D2D2
bg=000000
font=/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf
margin=12
fullscreen=Alt+Enter
```

`fullscreen=` is the key of full screen: `Alt+Enter`, `F11`,
`Ctrl+Shift+F`...

`font=` wins over `LUGFORTH_FONT`, then DejaVu Sans Mono and other
common fonts of the system. `ports/posix/sdl2_console_tests.fs` tests
the settings (dummy drivers, like the other SDL tests).

## TIC-80 words (`gfx-tic80`)

`gfx-tic80` loads the words of the fantasy console TIC-80 into the
vocabulary `tic80`, over `sdl2`, so that a cartridge written for the
Forth of Lugforth inside TIC-80 (`ports/tic80`) also runs in a window
here. On the web page the words are the same: type a cartridge at
the prompt of `terminal.html`, or `include` a file the page serves
(`ports/web/BUILD` copies the files to `out/web`).

```forth
gfx-tic80
include game.fth  \ a cartridge written for TIC-80
tic80-run          \ BOOT once, then TIC 60 times a second; Esc ends it
```

`lugforth game.fth` does it all for a cartridge of TIC-80, known by the
`script: forth` that TIC-80 writes in its header: `gfx-tic80`, the file,
then `tic80-run`. A cartridge can also do it itself, as
`tic80_hello.fth` does, so that `include` alone runs it: `[DEFINED]
gfx-tic80 [IF] gfx-tic80 [THEN]` at the top, `[DEFINED] tic80-run [IF]
tic80-run [THEN]` at the end (TIC-80 has neither word and skips both);
then `lugforth` does not run it a second time.

The names and stack effects are those of `ports/tic80/api.h` (the pForth
binding TIC-80 had), the last argument on top: `CLS ( color -- )`, `PIX
( x y -- color )`, `PIX! ( x y color -- )`, `LINE ( x0 y0 x1 y1 color --
)`, `RECT` and `RECTB ( x y w h color -- )`, `CIRC` and `CIRCB ( x y r
color -- )`, `ELLI` and `ELLIB ( x y a b color -- )`, `TRI` and `TRIB (
x1 y1 x2 y2 x3 y3 color -- )`, `PAINT ( x y color border -- )` (border
-1: the area of the same color), `CLIP ( x y w h -- )`, `CLIP0`, `PRINT
( a n x y color fixed scale alt -- width )` with the font of TIC-80,
`TRACE ( a n color -- )`, `SPR ( id x y colorkey scale flip rotate w h
-- )` (colorkey -1: none; flip 1 across, 2 upside down; rotate 1 to 3
quarter turns), `MAP ( cellx celly cellw cellh sx sy colorkey scale --
)`, `MGET ( x y -- tile )`, `MSET ( x y tile -- )`, `FGET ( id flag -- f
)`, `FSET ( id flag f -- )`, `BTN ( id -- f )`, `BTNP ( id hold period
-- f )`, `BTNR ( id -- f )`, `KEYPRESSED`, `KEYP` and `KEYR` (key codes
1 to 94 of TIC-80), `MOUSE ( -- x y left middle right scrollx scrolly
)`, `TIME ( -- ms )`, `TSTAMP ( -- s )` (not on the web), `EXITGAME`,
`PMEM ( index -- n )` and `PMEM! ( n index -- )` (in memory only, not
kept in a file).

The other words of the API are here too: `PEEK ( addr bits -- n )`,
`POKE ( addr n bits -- )` (bits 8, 4, 2 or 1), `PEEK1` `PEEK2` `PEEK4 (
addr -- n )`, `POKE1` `POKE2` `POKE4 ( addr n -- )`, `MEMCPY ( dst src
size -- )`, `MEMSET ( dst value size -- )`, `VBANK ( bank -- previous
)`, `SYNC ( mask bank tocart -- )`, `RESET`, `FONT ( a n x y chromakey
cw ch fixed scale alt -- width )` (the characters are the sprites 256
to 511), `TTRI ( x1 y1 x2 y2 x3 y3 u1 v1 u2 v2 u3 v3 texsrc colorkey z1
z2 z3 depth -- )` (texsrc 0 the tiles, 1 the map, 2 the other bank),
`RRECT` and `RRECTB ( x y w h color radius exponent -- )`, `SFX ( id
note octave duration channel volume speed -- )` (note -1: the note of
the effect; duration -1: until stopped; id -1 stops the channel),
`MUSIC ( track frame row loop sustain tempo speed -- )` (track -1
stops), `FFT` and `FFTS ( start end -- n )` (always 0 here: no sound
input).

The memory of TIC-80 is there at its addresses, so the usual pokes
work: the screen from 0 (two pixels a byte, the left one in the low
four bits), the palette at `$3FC0`, the palette map at `$3FF0` (a color
drawn becomes another one), the transparent color of bank 1 at
`$3FF8`, the screen offset at `$3FF9`, the tiles and sprites at
`$4000`, the map at `$8000`, the gamepads, mouse and keys at `$FF80`
(written each frame), the sound registers at `$FF9C`, the waves, sound
effects, patterns and tracks from `$FFE4`, `PMEM` at `$14004`, the
flags at `$14404`, the font at `$14604` (`PRINT` reads it). `VBANK 1`
draws on a second screen shown over the first, its transparent color
left out.

The screen is 240x136, shown 3 times its size, in the 16 colors of
SWEETIE-16; colors are numbers from 0 to 15. The buttons of player 1
are the arrows and Z X A S, by their place on a QWERTY keyboard as in
TIC-80; gamepads 1 to 4 are the players 1 to 4 (buttons 0 to 31).
While `tic80` is in the search order its `CLS` and `LINE` hide those of
`sdl2` (Forth ignores case), and the words of the cartridge go into
`tic80`.

The sections a cartridge carries in its comments (`\ <TILES>` ... `\
</TILES>`) are read as the file is included: `TILES` (tiles 0 to 255),
`SPRITES` (256 to 511), `MAP`, `FLAGS`, `PALETTE` (line 000 for both
banks, 001 for bank 1), `WAVES`, `SFX`, `PATTERNS`, `TRACKS` and
`SCREEN`; the banks 1 to 7 (`<TILES1>`...) are skipped. The `\ ` of
`tic80` reads them, so the cartridge must be included with `tic80` in
the search order (after `gfx-tic80`); a cartridge that runs itself
calls `tic80-run` after its sections.

`tic80-run` keeps a copy of the memory as loaded: `RESET` goes back to
it (`PMEM` kept) and runs `BOOT` again, `SYNC` copies parts of it (bank
0 only). Each frame the sound registers are filled (music, then
effects), `TIC` runs, the four channels are played for a sixtieth of a
second, and the screen drawn in memory is shown whole by `flip`
(`draw-indexed`, and `draw-indexed-key` for bank 1).

Not here: the blit segment of `$3FFC` (`SPR` and `FONT` always use 4
bits a pixel), the alternate font of `PRINT`, the remap of `MAP`, the
border around the screen, stereo (the sound is mono), the callbacks
`SCN`, `BDR`, `OVR`. The demos of TIC-80 in Forth
(`demos/forthdemo.fth`, `demos/bunny/forthmark.fth`) run as they are.

## Limits

* Calls pass integers and pointers only: no floats or structs by value
  (`SDL_RenderCopyEx`, rotation...).
* No callbacks from C into Forth: audio uses queues (`beep`, `drum-hit`)
  or the mixer.
* Mouse positions are in logical pixels, whatever the `zoom`.
* `pressed?` reads the held state once per `events`; a press shorter
  than one frame is missed.
* Names ignore case, so the function `SDL_Quit` is bound as
  `sdl-shutdown`; `SDL_QUIT` is the event constant.

## Tests

They need the libraries, so `ninja posix` does not run them:

```sh
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_tests.fs
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth lib/tic80_tests.fs
```

Same for `sdl2_media_tests.fs` (from the top of the sources: it loads
`docs/images/lugforth_logo.png`) and `sdl2_abc_tests.fs`.

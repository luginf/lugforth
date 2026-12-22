# YM2149 emulator

An emulator of the Yamaha YM2149 (SSG), the sound chip of the Atari ST, and of the General Instrument
AY-3-8910 it is compatible with (ZX Spectrum 128, MSX, Amstrad CPC), to test sound generators and to play
their music: three square waves, a noise, a mixer, and one envelope generator shared by the three
channels. Plain standard Forth: it runs under `lugforth`, `lugforth-mini` and `gforth`. It is an example,
not part of the interpreter. The sister of `../ym2612/`.

* `ym2149.fs`: the chip. Every word begins with `ay-`.
* `ym2149_tests.fs`: 31 checks (levels, silence, pitch of three octaves, the period 0, volume, the noise
  register of 2^17 - 1 states, the pitch of the noise, the sixteen shapes of the envelope and their
  timing, the two models, the pan). The last line says `PASS ym2149`.
* `ym2149_wav.fs`: a short tune (arpeggio, bass, drums made of the noise and the envelope) into
  `ym2149_demo.wav` (not kept in the repository: run the file to make it).
* `vgm_ay.fs`: plays the AY8910 commands of a VGM file into a WAV file:
  `lugforth -e "include examples/music/ym2149/vgm_ay.fs" -e "vgm-ay-wav song.vgm song.wav" -e bye`.
  Reads the clock and the chip type of the header, the waits and the loop (`n vgm-loops !`); the
  commands of other chips are skipped; a `.vgz` must be gunzipped first. `vgm_ay_tests.fs` makes a small
  VGM, plays it and counts the pitch.
* `ymf.fs`: plays a **YM file** (the registers written 50 times a second, the music format of the Atari ST
  scene: YM2! YM3! YM3b YM5! YM6!) into a WAV file:
  `lugforth -e "include examples/music/ym2149/ymf.fs" -e "ymf-wav song.ym song.wav" -e bye`. Prints the
  title, author and comment; `n ymf-loops !` plays the loop n more times, `n ymf-limit !` stops after n
  seconds. A 3 minute song takes about 20 s to render. The **effects of YM5/YM6 are not played** (SID
  voices, sync buzzer, digidrums): a song that uses them sounds without them.
* `ymf_play.fs`: the same player straight to the sound card, no WAV (SDL2 build): at the prompt
  `ymf-play song.ym` (Space pauses, any other key stops; `-1 ymf-loops !` loops until a key). It queues
  one 50 Hz frame at a time in the SDL2 audio queue, 0.1 s ahead, mono (the pan is dropped).
  Tried here with the dummy audio driver in a pty (time counter, pause, stop), not heard.
* `ui_ayplayer.fs`: the player of .ym AND .ay files (it looks at the start of the file) in a native window (`lugforth examples/music/ym2149/ui_ayplayer.fs`, needs
  the ui library and SDL2 sound): File > Open... or the Open button (file selector), Play / Pause, Stop,
  progress bar and time, title, author, comment; an Info menu (song info box, About). `ymf-info song.ym` prints the tags only.
* `z80.fs`: a **Z80** processor in plain Forth (all the documented instructions, the CB DD ED FD
  prefixes, flags Y and X in the usual cases, no cycle counting), 64 KiB of memory, `z-in` / `z-out`
  hooks for the ports. `z80_tests.fs`: 42 checks on small programs.
* `ayf.fs`: **.ay files** (ZX Spectrum and Amstrad CPC music, a Z80 program): the file's own player is
  imitated (INIT, then INTERRUPT every 20 ms) over `z80.fs` and the chip: `ayf-info song.ay`,
  `ayf-wav song.ay song.wav` (`n ayf-song-n !` for another song of the file). The register writes of three
  Vortex Tracker songs were compared with the YM files of the same songs: no difference in 17000 frames.
  **Beeper**: `OUT ($FE),A` (bit 4 of any even port) is captured with its time in T-states (`z80.fs` counts
  them) and rendered as a square wave next to the chip; a file whose INIT never returns (a beeper tune) runs
  as it is, 69888 T-states per frame. The memory contention of the real Spectrum is ignored, so the pitch of
  a tune that runs in the slow RAM can be a little high. The Amstrad (ZXAYAMAD) files are not verified.
  `ayf_tests.fs`: small .ay files made by the test, played, and checked (a beeper loop of 2649 T-states
  must give 1321 Hz).
* `lha.fs`: the unpacker for the LHA archives of one file (`-lh5-` and `-lh0-`, level 0 headers) in which
  nearly every `.ym` file comes: `( addr len ) lha-unpack ( -- addr' len' )`. The CRC of the archive is
  checked. Compared byte for byte with `lhasa` on two real YM files of 50 and 130 KB.
  `ymf_tests.fs` makes the checks (two archives made by a small encoder written for the purpose, a stored
  one, a YM6 file packed and played: its pitch and the loop).
* The WAV writer is the one of `../ym2612/wav.fs`.
* Not done: the **SNDH** files of the Atari ST (the music is a program for the 68000 of the machine; playing
  it needs a 68000 emulator and the timers of the ST around the chip) and the effects of the YM files.

Where it comes from: written from the public descriptions of the chip (register map, the counters, the
shapes of the envelope), **not** from the code of another emulator. Nothing was compared with a real chip
or with a reference emulator, and nobody listened to it for faults: it is close to the chip, not claimed
to be bit for bit. The least sure points: the rate of the noise (one shift of the register every 16 times
its period in clocks), the levels of the AY-3-8910 (3 dB steps by the formula, not measured), and the
YM2149 as a 32-step envelope with the fixed volumes on the odd steps.

## Words

```forth
ay-reset                         \ the chip at rest, clock 2000000 Hz, 44100 samples a second
( value reg ) ay!                \ write a register, 0 to 15 (14 and 15, the ports, do nothing)
ay-step ( -- left right )        \ one sample, signed 16 bits (a channel peaks at 8191)
ay-render ( addr n -- )          \ n frames, left then right, 16 bits little endian
( ch midi ) ay-note!             \ the period of a note (channel 0 to 2, A4 = 69)
( ch vol ) ay-vol!               \ 0 to 15, 16 gives the channel to the envelope
( v ) ay-mixer!                  \ a bit set turns a source off: bits 0-2 the tones, 3-5 the noise
( period shape ) ay-envelope!    \ the envelope, shape 0 to 15
ay-clock  ay-rate  ay-model      \ variables: the clock (Hz), the sample rate, 0 = YM2149, 1 = AY-3-8910
```

The mixer is the one of the chip: a source that is turned off counts as high, so a channel with
everything off gives a constant level (that is how a game plays samples through the volume). The
channels are mixed A mostly left, C mostly right (`ay-pan`, the percentage sent to the left). A
high-pass filter takes the constant level away, as the amplifier of a real machine does.

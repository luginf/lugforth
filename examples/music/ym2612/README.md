# YM2612 emulator

An emulator of the Yamaha YM2612 (OPN2), the FM chip of the Sega Mega Drive / Genesis, to test sound
generators: six channels of four operators, the LFO, the SSG-EG, the two timers, the DAC of channel 6.
Plain standard Forth (no Lugforth word beyond the standard): it runs under `lugforth`, `lugforth-mini`
and `gforth`. It is an example, not part of the interpreter.

* `ym2612.fs`: the chip. Every word begins with `ym-`.
* `ym2612_tests.fs`: 42 checks (tables, pitch, multiplier, detune, levels, release, attack, pan,
  the eight algorithms, feedback, LFO, SSG-EG, timer A, DAC). The last line says `PASS ym2612`.
* `ym2612_wav.fs`: plays a few notes with two patches into `ym2612_demo.wav`.
* `sn76489.fs`: the SN76489 (the PSG of the Mega Drive: 3 squares and a noise).
* `vgm.fs`: plays a VGM file (the log of what a game wrote to its chips) into a WAV file with both
  emulators: `lugforth -e "include examples/music/ym2612/vgm.fs" -e "vgm-wav song.vgm song.wav" -e bye`.
  Reads the YM2612 and SN76489 commands, the PCM data of the DAC, the clocks of the header and the
  loop (`n vgm-loops !` plays it n more times). The commands of other chips are skipped; a `.vgz`
  must be gunzipped first. `vgm_tests.fs` makes a small VGM, plays it and counts the pitch.
* `wav.fs`: the writer of WAV files used by both.
* `glitch.fs`, `ui_glitch.fs`: a random drone with glitches played by the YM2612 emulator. The window
  (`lugforth examples/music/ym2612/ui_glitch.fs`, needs a `ui` library, see `docs/en/10_UI.md`, and the
  sound of the SDL2 build) has sliders for the density of the events, the chaos, the root note, the
  brightness (depth of the modulation), the drift of the pitch, the number of voices and the volume;
  buttons: Start / Stop, New drone, Glitch! (events at once), Dice (every parameter at random, then a
  new drone), and File > Save 10 s as WAV. The engine has no window: `lugforth -e "include
  examples/music/ym2612/glitch.fs" -e "gl-new 20 s\" out.wav\" gl-wav" -e bye` writes 20 seconds.
  The events: a voice jumps to another note, the modulation moves, the algorithm or the feedback
  changes, the key stutters, garbage in the registers of an operator, the pan flips, the LFO, and a
  burst of noise through the DAC. `glitch_tests.fs`: 6 checks (heard, no clipping, the same seed gives
  the same sound, volume, density, voices).

Where it comes from: written from the public descriptions of the chip (register map, structure of the
phase generator and of the envelope generator, the usual tables), **not** from the code of another
emulator. The two tables of sines and exponentials come from their formulas (in the header of the
file). Nothing was compared with a real chip or with a reference emulator: it is close to the chip, not
claimed to be bit for bit. The LFO follows the documented depths (vibrato 0 to 80 cents, tremolo 0 to
11.8 dB) and not the table of the chip; the SSG-EG is the least certain part.

## Words

```forth
ym-reset                         \ the chip at rest, clock 7670453 Hz: 53267 samples a second
( value reg ) ym!                \ write a register of the first part (ports 0 and 1 of the chip)
( value reg ) ym2!               \ ... of the second part (channels 4 to 6)
ym-step ( -- left right )        \ one sample, signed 16 bits (a channel peaks at 8191)
ym-render ( addr n -- )          \ n frames, left then right, 16 bits little endian
ym-patch ( addr ch -- )          \ a whole sound of 48 bytes, see below
ym-note! ( ch midi-note -- )     \ pitch, from the clock of the chip
ym-freq! ( ch fnum block -- )    \ or the frequency number and the block of the chip
ym-on  ym-off ( ch -- )          \ key on, key off of the four operators
ym-status @                      \ status: bit 0 timer A, bit 1 timer B
ym-clock                         \ variable: 7670453 (NTSC), 7600489 (PAL)
```

`ym!` takes the registers of the YM2612 as they are written on a Mega Drive: `$22` LFO, `$24 $25 $26`
timers, `$27` mode (channel 3 with a frequency for each operator, CSM), `$28` key on and off,
`$2a $2b` DAC, `$30 ... $90` the operators (the registers go in the order 1 3 2 4), `$a0 ... $b4` the
channels. A patch is the four operators in the order 1 2 3 4 of the manuals, 11 bytes each (`dt mul tl rs
ar am d1r d2r sl rr ssg`, the fields of the registers) then `algorithm feedback ams fms`; see
`ym2612_wav.fs`.

Knobs for comparing with other emulators (all off by default): `ym-mod-shift` (1: the output of an
operator divided by 2 gives the modulation; 0 doubles the depth), `ym-fb-shift` (more feedback when
positive), `ym-dac-bits` (9: the 9 bit DAC of the chip) and `ym-ladder` (the step of the DAC round zero),
and for the player `vgm-clock` (a clock of the YM2612 instead of the header's: 7600489 is PAL),
`vgm-fm-gain`, `vgm-psg-gain` (percent) and `vgm-limit` (stop after n samples of 44100 Hz).

Seen: `garvalf_-_seg_-_temple_of_manasa.vgm` (VGM 1.60, YM2612 and SN76489, 138 s) is played in 68 s,
without clipping; how it sounds was judged by ear by the maintainer only for the first demo.

Speed: about 600 000 frames a second for one channel sounding on a PC (11 times real time), under
`lugforth`; a sound of six channels is a few times real time. Silent channels are skipped.

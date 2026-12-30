# YM2612 emulator

An emulator of the Yamaha YM2612 (OPN2), the FM chip of the Sega Mega Drive / Genesis, to test sound
generators: six channels of four operators, the LFO, the SSG-EG, the two timers, the DAC of channel 6.
Plain standard Forth (no Lugforth word beyond the standard): it runs under `lugforth`, `lugforth-mini`
and `gforth`. It is an example, not part of the interpreter.

* `ym2612.fs`: the chip. Every word begins with `ym-`.
* `ym2612_tests.fs`: 42 checks (tables, pitch, multiplier, detune, levels, release, attack, pan,
  the eight algorithms, feedback, LFO, SSG-EG, timer A, DAC). The last line says `PASS ym2612`.
* `ym2612_wav.fs`: plays a few notes with two patches into `ym2612_demo.wav` (not kept in the repository: run the file to make it).
* `sn76489.fs`: the SN76489 (the PSG of the Mega Drive: 3 squares and a noise).
* `vgm.fs`: plays a VGM file (the log of what a game wrote to its chips) into a WAV file with both
  emulators: `lugforth -e "include examples/music/ym2612/vgm.fs" -e "vgm-wav song.vgm song.wav" -e bye`.
  Reads the YM2612 and SN76489 commands, the PCM data of the DAC, the clocks of the header and the
  loop (`n vgm-loops !` plays it n more times). The commands of other chips are skipped; a `.vgz`
  must be gunzipped first. `vgm_tests.fs` makes a small VGM, plays it and counts the pitch.
* `wav.fs`: the writer of WAV files used by both.
* `glitch.fs`, `ui_glitch.fs`: a random drone with glitches played by the YM2612 emulator. The five FM
  channels are shared by two kinds of voice, kept apart: the DRONE voices (low notes, carriers at the
  ratios 0.5 to 2, key down for good, only a slow drift of the pitch and the modulators breathing) and
  the GLITCH voices (silent until an event fires them: a short high note with a new patch, a jump, a
  new algorithm or feedback, garbage in the registers, the pan, the LFO, and bursts of noise through
  the DAC). Each kind has its number of voices (0 to 5, 5 in all, the drones first) and its own
  volume. The window (`lugforth examples/music/ym2612/ui_glitch.fs`, needs a `ui` library, see
  `docs/en/10_UI.md`, and the sound of the SDL2 build) has nine round dials (the code of `examples/utils/ui_dials.fs`, copied inside the file so that it needs nothing outside its folder) drawn on the canvas (drag
  up or down to turn one; the value is written under it): density, chaos, drone pitch (as a note),
  brightness, drift, the split of the five voices between drones and glitches (one dial: D3 G2; more
  drones means fewer glitch voices), the two volumes and the master volume. Under them, the notes of
  the drones. The pitch dial moves the sounding drones. Buttons Start / Stop, New drone, Glitch!
  (events at once), Dice (the first six dials at random) and File > Save 10 s as WAV. The engine has no window: `lugforth -e "include
  examples/music/ym2612/glitch.fs" -e "gl-new 20 s\" out.wav\" gl-wav" -e bye` writes 20 seconds.
  `glitch_tests.fs`: checks of the sound, the seed, the volumes, the voices, the density, the retuning and that a
  drone stays low whatever the seed.

## On the Pico

The Forth emulator is far too slow for a Pico (15 to 45 times), so the Pico build can define the same
words (after `pico-ym`, once) (`ym!`, `ym2!`, `ym-patch`, `ym-note!`, `ym-freq!`, `ym-on`, `ym-off`, `ym-render`,
`psg-write`, `psg-reset`, `ym-reset`, `ym-rate`, `ym-clock`) made from a C copy of the chip
(`ports/pico/ym.h`): a program written for this emulator runs there unchanged, in real time.
Three more words start and stop the sound: `18 19 24000 ym-start` (pins of the left and right
channels, samples a second; GP18 + GP19 are the audio jack of the Cytron Maker Pi Pico), `ym-stop`,
and `ym-load` (the share of the CPU taken by the sound, in 1/10 %). The loop of a VGM file can be
written in Forth and send its bytes to `ym!`, `ym2!` and `psg-write`. `sh tools/ym_pico_test.sh`
checks in the simulator that the C chip gives the very samples of `ym2612.fs`
(`ym_pico_tests.fs`). Not run on a board. Cost and details: `docs/en/dev/PORTS.md`.

Where it comes from: written from the public descriptions of the chip (register map, structure of the
phase generator and of the envelope generator, the usual tables), **not** from the code of another
emulator. The two tables of sines and exponentials come from their formulas (in the header of the
file). Nothing was compared with a real chip or with a reference emulator: it is close to the chip, not
claimed to be bit for bit. The LFO follows the documented depths (vibrato 0 to 80 cents, tremolo 0 to
11.8 dB) and not the table of the chip; the SSG-EG is the least certain part.

### USB MIDI

Plugged into a computer, the Pico is also a MIDI device: paste
`ym_midi_pico.fs` in its console, then send it notes (`aconnect -l`,
`aplaymidi -p <port> file.mid`, or `aconnect <keyboard> <port>`). Six
voices, one patch, no velocity; a key in the console stops. Not tried on
a board yet (details in `docs/en/dev/PORTS.md`).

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

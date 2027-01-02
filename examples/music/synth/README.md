# A synthesizer in stereo, with a chorus and a reverb

    lugforth examples/music/synth/gfx_synth.fs      the instrument (SDL2, headphones advised)
    lugforth examples/music/synth/synth_wav.fs      writes synth_dry.wav and synth_wide.wav, to compare
    lugforth examples/music/synth/synth_tests.fs    23 tests, without a window or a sound card

* `engine.fs`: the synthesizer, all in Forth: 8 voices of two oscillators (saw, square, triangle, sine), a sub,
  noise, a resonant low-pass filter with its own envelope, vibrato.
* `effects.fs`: the chorus and the reverb, which the FM synthesizer of `../fm` uses too.
* `tune.fs`: a piece of ten seconds for a pad, a bell and a bass, each with its sound and its place.
* `gfx_synth.fs`: twenty sliders, eight sounds, a keyboard on screen, the computer keys, MIDI in (ALSA, through
  `../fm/engine_posix.fs`). Tab turns the effects off and on, Enter plays the piece. At the right of the two
  waves, a vertical line is a sound in the middle, a cloud a sound all around.

## As a MIDI instrument

While it runs, the other programs see a software synthesizer named `Lugforth synth`:
`aplaymidi -p 'Lugforth synth' tune.mid` plays a file on it, `aconnect` or a sequencer connects to it, and it
connects the keyboards it finds by itself. Notes, pedal (CC 64), filter (CC 1), volume (CC 7), reverb (CC 91),
chorus (CC 93), program change (0 to 7, the sounds). All channels play the same sound, the 10th (drums) is ignored.
Your user must be allowed to open `/dev/snd/seq` (the `audio` group on Debian and Ubuntu).

## Use it in a program

    gfx
    include engine.fs
    : synth-mix ( n -- )   0 ?do synth-sample  mix-right i cells + +!  mix i cells + +!  loop ;
    audio-stereo   ' synth-mix to stereo-hook   ' synth-active? to active-hook
    bell-patch synth-all   60 100 synth-on   500 delay   60 synth-off   2000 delay

`flip` and `delay` send the sound: call one of them regularly. Without `gfx`, `synth-sample ( -- left right )`
gives the samples one by one (44100 a second).

| word | stack | |
|---|---|---|
| `synth-on` | `( note velocity -- )` | starts a note (60 is the middle C), in a free voice or the oldest |
| `synth-off` | `( note -- )` | releases it |
| `synth-pedal` | `( f -- )` | the notes released while it is down go on |
| `synth-all-off` | `( -- )` | releases every note |
| `synth-all` | `( patch -- )` | the same sound for the 8 voices, and the settings of the room |
| `synth-load` | `( patch voice -- )` | the sound of one voice, its amounts of chorus and reverb included |
| `synth-room` | `( patch -- )` | the settings the voices share: speed of the chorus, length and clarity of the reverb |
| `synth-pan` | `( percent voice -- )` | the place of a voice: -100 left, 0 middle, 100 right |
| `synth-effects` | `( -- f )` | a value: 0 for the sound without the effects |

A patch is 20 cells (`p-wave`, `p-cutoff`... name them, `pad-patch` is one).

## How it sounds so

* **Chorus**: the voice is copied four times, two for each ear, 9 ms late, and the delays drift slowly. What is
  below 150 Hz stays in the middle.
* **Reverb**: a wait of 25 ms, a few reflections different for each ear, then four delay lines that feed each
  other through a mirror matrix. Each turn is a little weaker and, with a low clarity, duller.
* There is one chorus and one reverb, each voice sends them what it wants: a bass nearly dry in front of a bell
  far away gives the depth. All at the maximum is only fog.
* The jumps of the saw and the square are rounded (polyBLEP), else the high notes bring false ones.

Eight voices with the effects take about 11 % of a core of a PC (measured 2027-01-02), 6 % without them.
The cells must have 64 bits: it does not run in a browser. The FM synthesizer of `../fm` does.

The ideas of the effects (an amount for each voice, one room for all, the lows kept out of the chorus) come from
[Adding depth: chorus and reverb](https://esp32.arduino-forth.com/article/synth_donnerRelief), written for
ESP32forth and a module in C. The code and the piece are ours.

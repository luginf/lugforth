# SID and 6502

The sound of the Commodore 64: a MOS 6502 processor and the SID chip (6581 / 8580) in plain standard Forth.
They run under `lugforth`, `lugforth-mini` and `gforth` (the three give the same WAV, byte for byte). It is
an example, not part of the interpreter. The sister of `../ym2149/` (YM2149, Z80) and `../ym2612/`.

* `mos6502.fs`: the **6502**: all the documented opcodes, decimal mode, the usual undocumented ones (LAX SAX
  SLO RLA SRE RRA DCP ISC ANC ALR ARR AXS and the NOPs), the cycle count (page crossings, taken branches).
  64 KiB in `mm-mem`; a write to $D400-$DCFF calls the hook `m6-out`. `m6-call ( addr -- ok )` runs a routine
  until it returns. `mos6502_tests.fs`: small programs, flags, cycles, decimal.
  Compared with the Python simulator py65 on 1800 random instructions (150 documented opcodes, registers,
  flags, memory and cycles): same results, except DEC abs, where py65 has the wrong cycle count (6 is right),
  and invalid BCD in SBC. Decimal ADC and SBC match py65 on 400 valid BCD cases. The undocumented opcodes are
  NOT compared with anything (the VICE monitor, tried first, shows its registers one instruction late).
* `sid.fs`: the **chip**: three voices (triangle, saw, pulse, noise), sync, ring modulation, ADSR with its
  exponential decay, the state-variable filter (low, band, high, resonance as in reSID), volume. The cutoff
  curve is a guess (an exponential for the 6581, linear for the 8580). Combined waveforms are the AND of their
  parts, not the real tables. `sid_tests.fs`: pitch, envelope, volume, noise, filter.
* `psid.fs`: the player of **PSID / RSID files**: loads the program, calls INIT then PLAY 50 (PAL) or 60
  (NTSC) times a second, or the IRQ vector when PLAY is 0, and follows the CIA timer value INIT writes. The
  writes to the chip are stamped in cycles inside the frame, so the vibratos and arpeggios of fast players
  keep their timing. `psid-info song.sid`, `psid-wav song.sid song.wav` (`n psid-song !` for another song,
  `n psid-limit !` for the length in seconds, default 60; 2 to 4 times faster than real time on lugforth).
* `psid_play.fs`: the same straight to the sound card (SDL2 build): `psid-play song.sid`.
* `psid_pipe.fs`: plays a song with **gforth**, no WAV: the samples go through a pipe (`open-pipe`) to `aplay` (or
  `paplay`, `ffplay`: `s" command" psid-cmd!`). `psid-pipe-play song.sid`. The samples are the same as in the WAV
  (checked), and it was heard to work with aplay (by the maintainer, 2026-12-22).
* `ui_sidplayer.fs` also runs under **gforth** 1.0 (`gforth examples/music/sid/ui_sidplayer.fs`): the window words
  come from `ports/gforth/ui.fs` and the sound from `ports/gforth/audio_pipe.fs` (a pipe to aplay); needs gcc.
* `ui_sidplayer.fs`: the player in a native window, like `../ym2149/ui_ayplayer.fs`: file selector, Play / Pause,
  Stop, Next (the next song of the file), progress bar and time (over `psid-limit` seconds, 3 minutes: a SID
  file has no length), title, author, release, an Info menu (shown in the window, the music goes on).
  Tried under Xvfb with the IUP library and the dummy audio driver: loading, time counter, song info.

Checked against sidplayfp (reSID) on 14 songs, by the loudest pitch of each quarter second: the same in 74 to
100 percent of the windows for 10 of them, at the same tempo (sidplayfp starts after 1.9 s of silence); 56,
61 and 39 percent for three others (not looked into), and one reference was unusable. The sound is not the
same: the filter and the combined waveforms differ, and the volume is only about right. The chip model comes from the header of the file (6581 by default, 8580 when it says so) and only changes the filter
cutoff curve: the combined waveforms, the DC offset and the resonance of each chip are not modelled. Not done: the real RSID files (they
need the CIA and the VIC of a whole C64), the digis that play samples through the volume register, the
reading of $D41B / $D41C is only refreshed once a frame.

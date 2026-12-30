#!/bin/sh
# The YM2612 words of the Pico (ports/pico/ym.fs, the C chip of ports/pico/ym.h) give the very samples of the
# Forth emulator (examples/music/ym2612/ym2612.fs): the same register script is run by both and the hashes
# of the rendered frames must be the same. sh, not Forth: it starts two programs.
#   ninja out/posix/lugforth out/pico-sim/lugforth_pico_sim      (the second one needs the pico-ice build enabled)
#   sh tools/ym_pico_test.sh
cd "$(dirname "$0")/.." || exit 1
L=$PWD/examples/music/ym2612; T=${TMPDIR:-/tmp}/ym_pico_test; mkdir -p "$T"
out/posix/lugforth -e "include $L/ym2612.fs" -e "include $L/ym_pico_tests.fs" -e bye </dev/null 2>&1 | grep '^hash' > "$T/forth.txt"
{ echo "pico-ym"; echo "0 ym-hz !"; grep -v '^\\' "$L/ym_pico_tests.fs" | grep -v '^$'; echo bye; } > "$T/pico_in.fs"
timeout 120 out/pico-sim/lugforth_pico_sim < "$T/pico_in.fs" 2>&1 | grep '^hash' > "$T/pico.txt"
n=$(wc -l < "$T/forth.txt")
if [ "$n" -ge 6 ] && cmp -s "$T/forth.txt" "$T/pico.txt"; then echo "PASS ym pico: $n hashes, the C chip gives the samples of ym2612.fs"; else echo "FAIL ym pico"; diff "$T/forth.txt" "$T/pico.txt"; exit 1; fi
# The MIDI words (midi-read, the six voices of ym-midi), fed by the simulator's midi_feed.
timeout 120 out/pico-sim/lugforth_pico_sim < "$L/midi_pico_tests.fs" 2>&1 |
  tr -d '\r' | grep -E '^(empty|read|system|chord|release|velocity0|drums|alloff|six|seventh|again|depth):' | sed 's/ *$//' > "$T/midi.txt"
cat > "$T/midi_ok.txt" <<'END'
empty: 0
read: -1 100 60 144
system: 0
chord: 60 64 67 0 0 0
release: 60 0 67 0 0 0
velocity0: 0 0 67 0 0 0
drums: 0 0 67 0 0 0
alloff: 0 0 0 0 0 0
six: 66 65 64 61 62 63
seventh: 66 65 64 70 62 63
again: 66 65 64 70 62 63
depth: 0
END
if cmp -s "$T/midi.txt" "$T/midi_ok.txt"; then echo "PASS ym pico midi"; else echo "FAIL ym pico midi"; diff "$T/midi_ok.txt" "$T/midi.txt"; exit 1; fi

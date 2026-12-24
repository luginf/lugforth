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

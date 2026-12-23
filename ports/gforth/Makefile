# Tests of the gforth layer (gforth 1.0 for the C calls; gcc and libSDL2; the window tests need the
# library of ports/iup (make -C ports/iup) and a display, xvfb-run gives one):
#   lugforth.fs (the layer: base.fs, ccall.fs or nocc.fs, redefine.fs; ui.fs and the SDL2 files on demand)
#   make one: out/gforth/lugforth-gforth.fs, the same in one file (tools/pack_gforth.fs), tested too
LIB = ../../out/iup/liblugiup.so
ONE = ../../out/gforth/lugforth-gforth.fs

one:
	@mkdir -p ../../out/gforth
	cd ../.. && gforth tools/pack_gforth.fs -e "pack-gforth out/gforth/lugforth-gforth.fs bye" </dev/null

test: $(LIB) one
	@mkdir -p /tmp/claude
	LUGFORTH_UI=$(abspath $(LIB)) timeout 120 xvfb-run -a gforth ui_tests.fs </dev/null | tee /tmp/claude/gforth_ui_tests.out
	grep -q "ALL TESTS PASSED" /tmp/claude/gforth_ui_tests.out
	SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy timeout 120 gforth lugforth.fs lugforth_tests.fs </dev/null | tee /tmp/claude/gforth_lug_tests.out
	grep -q "ALL TESTS PASSED" /tmp/claude/gforth_lug_tests.out
	TMPDIR=/tmp/claude SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy timeout 120 gforth $(ONE) lugforth_tests.fs </dev/null | tee /tmp/claude/gforth_one_tests.out
	grep -q "ALL TESTS PASSED" /tmp/claude/gforth_one_tests.out
	LUGFORTH_NO_CC=1 timeout 60 gforth lugforth.fs -e 's" r|" find-name 0<> s" sysfunc" find-name 0<> and . bye' </dev/null | grep -q -- -1

.PHONY: test one

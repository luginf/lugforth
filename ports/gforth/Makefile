# Tests of the layers for gforth 1.0 (needs gcc and libSDL2; the window tests need the library of
# ports/iup (make -C ports/iup) and a display, xvfb-run gives one):
#   ui.fs (the `ui` words)  and  lugforth.fs (C calls by name, r| strings, the SDL2 words)
LIB = ../../out/iup/liblugiup.so

test: $(LIB)
	@mkdir -p /tmp/claude
	LUGFORTH_UI=$(abspath $(LIB)) timeout 120 xvfb-run -a gforth ui_tests.fs </dev/null | tee /tmp/claude/gforth_ui_tests.out
	grep -q "ALL TESTS PASSED" /tmp/claude/gforth_ui_tests.out
	SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy timeout 120 gforth lugforth.fs lugforth_tests.fs </dev/null | tee /tmp/claude/gforth_lug_tests.out
	grep -q "ALL TESTS PASSED" /tmp/claude/gforth_lug_tests.out

.PHONY: test

# Tests of the window words under gforth (ports/gforth/ui.fs): needs gforth 1.0, gcc, the library
# of ports/iup (make -C ports/iup) and a display (xvfb-run gives one).
LIB = ../../out/iup/liblugiup.so

test: $(LIB)
	LUGFORTH_UI=$(abspath $(LIB)) timeout 120 xvfb-run -a gforth ui_tests.fs </dev/null | tee /tmp/claude/gforth_ui_tests.out
	grep -q "ALL TESTS PASSED" /tmp/claude/gforth_ui_tests.out

.PHONY: test

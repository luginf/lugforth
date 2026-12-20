# lugforth-tiny: a Forth on 8 primitives (see README.md).
#   make -C ports/tiny           out/tiny: the program, its image and core.fs
#   make -C ports/tiny run       try it (bye or Ctrl-D leaves)
#   make -C ports/tiny test      its own checks, and the Forth 2012 core tests if
#                                out/forth2012-suite is there (ninja forth2012);
#                                the same checks on tiny.js (the web page) if node is there
# A word that is missing prints "name?" and drops its line, which no check sees:
# test fails on such a line.
# FORTH=gforth makes the image with gforth instead of lugforth.

TOP = ../..
OUT = $(TOP)/out/tiny
FORTH ?= out/posix/lugforth
SUITE = $(TOP)/out/forth2012-suite/src

all: $(OUT)/lugforth-tiny $(OUT)/tiny.img $(OUT)/core.fs

$(OUT):
	mkdir -p $@

$(OUT)/lugforth-tiny: main.c | $(OUT)
	$(CC) -O2 -Wall -o $@ $<

$(OUT)/lugforth-tiny9: main.c | $(OUT)
	$(CC) -O2 -Wall -DTINY_LOOP -o $@ $<

$(OUT)/tiny.img: meta.fs kernel.fs | $(OUT)
	cd $(TOP) && $(FORTH) ports/tiny/meta.fs </dev/null

$(OUT)/core.fs: gen.fs prelude.fs rest.fs ans.fs $(TOP)/lib/didactic.fs $(TOP)/common/boot.fs $(TOP)/common/io.fs $(TOP)/common/ansi_compat.fs | $(OUT)
	cd $(TOP) && $(FORTH) ports/tiny/gen.fs </dev/null

run: all
	$(OUT)/lugforth-tiny $(OUT)/tiny.img $(OUT)/core.fs

test: all
	$(OUT)/lugforth-tiny $(OUT)/tiny.img $(OUT)/core.fs tests.fs </dev/null > $(OUT)/tests.log
	cat $(OUT)/tests.log; grep -q "^TINY TESTS PASSED" $(OUT)/tests.log
	! grep -a '?$$' $(OUT)/tests.log
	$(OUT)/lugforth-tiny $(OUT)/tiny.img $(OUT)/core.fs $(OUT)/ans.fs tests_ans.fs </dev/null > $(OUT)/tests_ans.log
	cat $(OUT)/tests_ans.log; grep -q "^ANS TESTS PASSED" $(OUT)/tests_ans.log && ! grep -a '?$$' $(OUT)/tests_ans.log
	@if [ -d $(SUITE) ]; then cd $(SUITE) && \
	  ../../tiny/lugforth-tiny ../../tiny/tiny.img ../../tiny/core.fs tester.fr core.fr \
	    $(CURDIR)/core_end.fs </dev/null > ../../tiny/core.log && \
	  grep "CORE ERRORS: 0" ../../tiny/core.log && ! grep -a '?$$' ../../tiny/core.log; \
	else echo "no $(SUITE): Forth 2012 core tests not run"; fi
	$(MAKE) test-js

# tiny.js (the web page, ports/web/tiny.html) must give the same output as the C one.
test-js: all
	@if command -v node >/dev/null 2>&1; then \
	  node tiny_run.js $(OUT)/tiny.img $(OUT)/core.fs tests.fs > $(OUT)/tests_js.log && \
	  cmp $(OUT)/tests.log $(OUT)/tests_js.log && \
	  node tiny_run.js $(OUT)/tiny.img $(OUT)/core.fs $(OUT)/ans.fs tests_ans.fs > $(OUT)/tests_ans_js.log && \
	  cmp $(OUT)/tests_ans.log $(OUT)/tests_ans_js.log && echo "tiny.js: same output as the C one"; \
	else echo "no node: tiny.js not tested"; fi

# The same with LOOP as a ninth primitive, to measure what it gains.
run9: all $(OUT)/lugforth-tiny9
	$(OUT)/lugforth-tiny9 $(OUT)/tiny.img $(OUT)/core.fs loop9.fs

test9: all $(OUT)/lugforth-tiny9
	$(OUT)/lugforth-tiny9 $(OUT)/tiny.img $(OUT)/core.fs loop9.fs tests.fs </dev/null > $(OUT)/tests9.log
	cat $(OUT)/tests9.log; grep -q "^TINY TESTS PASSED" $(OUT)/tests9.log && ! grep -a '?$$' $(OUT)/tests9.log
	@if [ -d $(SUITE) ]; then cd $(SUITE) && \
	  ../../tiny/lugforth-tiny9 ../../tiny/tiny.img ../../tiny/core.fs $(CURDIR)/loop9.fs tester.fr core.fr \
	    $(CURDIR)/core_end.fs </dev/null > ../../tiny/core9.log && \
	  grep "CORE ERRORS: 0" ../../tiny/core9.log && ! grep -a '?$$' ../../tiny/core9.log; \
	else echo "no $(SUITE): Forth 2012 core tests not run"; fi

.PHONY: all run test test-js run9 test9

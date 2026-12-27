# Copyright 2026 Luginfo10
# https://luginf.github.io/lugforth/
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Lugforth with the inner interpreter and the primitives in assembly (kernel.asm). Linux x86-64,
# nasm and g++:
#   ninja asm                  (from the top of the repository)
#   make -C ports/asm test
# The main program is ports/posix/main.c, unchanged: -I ports/asm comes first, so that its
# "common/interp.h" is ports/asm/common/interp.h.
# out/asm/lugforth-asm-mini boots as lugforth-mini, out/asm/lugforth-asm as lugforth.
ROOT := ../..
OUT := $(ROOT)/out/asm
NASM ?= nasm
# g++, not clang: faults.h then puts its setjmp outside forth_run, which the assembly needs.
ASM_CXX ?= g++
FLAGS := -O2 -I ports/asm -I . -I out -std=c++11 -fwrapv -Wall -Werror -Wno-unused-function -no-pie -s \
         -fno-exceptions -fno-stack-protector -fomit-frame-pointer -DLUGFORTH_MINIMAL -DLUGFORTH_NO_SEE_SOURCE -DLUGFORTH_SINGLE_FLOATS
BOOT := $(ROOT)/out/gen/posix_boot.h
MINI_BOOT := $(ROOT)/out/gen/posix_mini_boot.h
SOURCES := common/interp.h Makefile $(ROOT)/ports/posix/main.c $(wildcard $(ROOT)/common/*.h $(ROOT)/ports/posix/*.h)

all: $(OUT)/lugforth-asm-mini
full: $(OUT)/lugforth-asm $(OUT)/lugforth-asm-full

$(OUT)/kernel.o: kernel.asm
	@mkdir -p $(OUT)
	$(NASM) -f elf64 -Werror $< -o $@

$(OUT)/lugforth-asm-mini: $(OUT)/kernel.o $(SOURCES) $(MINI_BOOT)
	cd $(ROOT) && $(ASM_CXX) $(FLAGS) -DLUGFORTH_MINI=1 ports/posix/main.c out/asm/kernel.o -o out/asm/lugforth-asm-mini -ldl -lm

$(OUT)/lugforth-asm: $(OUT)/kernel.o $(SOURCES) $(BOOT)
	cd $(ROOT) && $(ASM_CXX) $(FLAGS) ports/posix/main.c out/asm/kernel.o -o out/asm/lugforth-asm -ldl -lm

# A copy with the libraries of lib/ glued to it, as lugforth-full: it needs no lib/ folder.
$(OUT)/lugforth-asm-full: $(OUT)/lugforth-asm $(ROOT)/lib/MANIFEST $(wildcard $(ROOT)/lib/*.fs) $(ROOT)/tools/pack_lib.fs
	cp $< $@
	cd $(ROOT) && out/asm/lugforth-asm -e include tools/pack_lib.fs -e pack-append out/asm/lugforth-asm-full bye < /dev/null

# The boot headers are made by the ninja of the repository: asked each time (it does nothing when
# they are up to date), except when it is ninja that runs this Makefile.
ifndef FROM_NINJA
$(BOOT) $(MINI_BOOT): FORCE
	@cd $(ROOT) && { test -f build.ninja || python3 configure.py; } && ninja $(patsubst $(ROOT)/%,%,$@)
FORCE:
endif

test: all full
	cd $(ROOT) && out/asm/lugforth-asm-mini common/all_tests.fs < /dev/null
	cd $(ROOT) && out/asm/lugforth-asm common/all_tests.fs < /dev/null
	cd $(ROOT) && out/asm/lugforth-asm common/primitives_tests.fs < /dev/null
	cd $(ROOT) && echo "layers-all internals see-all bye" | out/asm/lugforth-asm > out/asm/see_all.out
	cd $(ROOT) && echo "layers-all : foosquare dup * ; save out/asm/save.bin bye" | out/asm/lugforth-asm > /dev/null
	cd $(ROOT) && echo "layers-all restore out/asm/save.bin 4 foosquare 16 <> posix sysexit" | out/asm/lugforth-asm > /dev/null

.PHONY: all full test

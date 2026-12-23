# Copyright 2026 Luginfo10
# https://luginf.github.io/lugforth/
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Lugforth with the kernel in Rust (ports/rust/*.rs). Linux x86-64, nightly Rust (explicit tail calls):
#   ninja rust                  (from the top of the repository)
#   make -C ports/rust test
# RUSTC and RUSTUP_HOME can be set for this machine in ports/rust/local.mk (not in the repository).
# out/rust/lugforth-rs-mini boots as lugforth-mini, out/rust/lugforth-rs as lugforth.
ROOT := ../..
OUT := $(ROOT)/out/rust
-include local.mk
RUSTC ?= rustup run nightly rustc
FLAGS := --edition 2021 -C opt-level=3 -C codegen-units=1 -C panic=abort -C overflow-checks=off \
         -C relocation-model=static -C link-arg=-no-pie -C strip=symbols -Z merge-functions=disabled
SOURCES := main.rs dict.rs prims.rs sys.rs
BOOT := $(ROOT)/out/gen/posix_boot.h
MINI_BOOT := $(ROOT)/out/gen/posix_mini_boot.h

all: $(OUT)/lugforth-rs-mini
full: $(OUT)/lugforth-rs $(OUT)/lugforth-rs-full

$(OUT)/lugforth-rs-mini: $(SOURCES) Makefile $(MINI_BOOT)
	@mkdir -p $(OUT)
	LUG_BOOT=$(abspath $(MINI_BOOT)) $(RUSTC) $(FLAGS) --crate-name lugforth_rs main.rs -o $@

$(OUT)/lugforth-rs: $(SOURCES) Makefile $(BOOT)
	@mkdir -p $(OUT)
	LUG_BOOT=$(abspath $(BOOT)) $(RUSTC) $(FLAGS) --crate-name lugforth_rs main.rs -o $@

# A copy with the libraries of lib/ glued to it, as lugforth-full: it needs no lib/ folder.
$(OUT)/lugforth-rs-full: $(OUT)/lugforth-rs $(ROOT)/lib/MANIFEST $(wildcard $(ROOT)/lib/*.fs) $(ROOT)/tools/pack_lib.fs
	cp $< $@
	cd $(ROOT) && out/rust/lugforth-rs -e include tools/pack_lib.fs -e pack-append out/rust/lugforth-rs-full bye < /dev/null

# The boot headers are made by the ninja of the repository: asked each time (it does nothing when
# they are up to date), except when it is ninja that runs this Makefile.
ifndef FROM_NINJA
$(BOOT) $(MINI_BOOT): FORCE
	@cd $(ROOT) && { test -f build.ninja || python3 configure.py; } && ninja $(patsubst $(ROOT)/%,%,$@)
FORCE:
endif

test: all full
	cd $(ROOT) && out/rust/lugforth-rs-mini common/all_tests.fs < /dev/null
	cd $(ROOT) && out/rust/lugforth-rs common/all_tests.fs < /dev/null
	cd $(ROOT) && echo "layers-all : foosquare dup * ; save out/rust/save.bin bye" | out/rust/lugforth-rs > /dev/null
	cd $(ROOT) && echo "layers-all restore out/rust/save.bin 4 foosquare 16 <> posix sysexit" | out/rust/lugforth-rs > /dev/null

.PHONY: all full test

# Copyright 2026 Luginfo10
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Lugforth with the kernel in Rust (ports/rust/*.rs). Linux x86-64, nightly Rust (explicit tail calls):
#   make -C ports/rust test RUSTC="rustup run nightly rustc"
# out/rust/lugforth-rs-mini boots as lugforth-mini, out/rust/lugforth-rs as lugforth.
ROOT := ../..
OUT := $(ROOT)/out/rust
RUSTC ?= rustup run nightly rustc
FLAGS := --edition 2021 -C opt-level=3 -C codegen-units=1 -C panic=abort -C overflow-checks=off \
         -C relocation-model=static -C link-arg=-no-pie -C strip=symbols -Z merge-functions=disabled
SOURCES := main.rs dict.rs prims.rs sys.rs

all: $(OUT)/lugforth-rs-mini
full: $(OUT)/lugforth-rs

$(OUT)/lugforth-rs-mini: $(SOURCES) boots
	@mkdir -p $(OUT)
	LUG_BOOT=$(abspath $(ROOT)/out/gen/posix_mini_boot.h) $(RUSTC) $(FLAGS) --crate-name lugforth_rs main.rs -o $@

$(OUT)/lugforth-rs: $(SOURCES) boots
	@mkdir -p $(OUT)
	LUG_BOOT=$(abspath $(ROOT)/out/gen/posix_boot.h) $(RUSTC) $(FLAGS) --crate-name lugforth_rs main.rs -o $@

boots:
	cd $(ROOT) && test -f build.ninja || python3 configure.py
	cd $(ROOT) && ninja out/gen/posix_boot.h out/gen/posix_mini_boot.h

test: all full
	cd $(ROOT) && out/rust/lugforth-rs-mini common/all_tests.fs < /dev/null
	cd $(ROOT) && out/rust/lugforth-rs common/all_tests.fs < /dev/null
	cd $(ROOT) && echo "layers-all : foosquare dup * ; save out/rust/save.bin bye" | out/rust/lugforth-rs > /dev/null
	cd $(ROOT) && echo "layers-all restore out/rust/save.bin 4 foosquare 16 <> posix sysexit" | out/rust/lugforth-rs > /dev/null

.PHONY: all full boots test

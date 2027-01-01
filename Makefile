# Copyright 2027 Luginfo10
# https://luginf.github.io/lugforth/
#
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.

# Builds with ninja (configure.py, BUILD) and installs on Linux or macOS:
#   make && sudo make install              in /usr/local
#   make && make install PREFIX=~/.local   for you alone
#   make uninstall                         with the same PREFIX
# DESTDIR goes before PREFIX, for those who make a package. In Termux: ports/termux/install.sh.

PREFIX ?= /usr/local
DESTDIR ?=
BIN = $(DESTDIR)$(PREFIX)/bin
LIB = $(DESTDIR)$(PREFIX)/lib
SHARE = $(DESTDIR)$(PREFIX)/share/lugforth
DOC = $(DESTDIR)$(PREFIX)/share/doc/lugforth
OUT = out/posix

all:
	python3 configure.py -q
	ninja $(OUT)/lugforth $(OUT)/lugforth-mini $(OUT)/lugforth-jit
	@if command -v zip >/dev/null; then ninja lug; else echo "no zip: lugforth.lug (the examples) is not made"; fi

test:
	python3 configure.py -q
	ninja posix

# Nothing is built here: under sudo, out/ would belong to root.
install:
	@test -x $(OUT)/lugforth || { echo "Not built yet: run make, then make install"; exit 1; }
	mkdir -p "$(BIN)" "$(SHARE)/lib" "$(DOC)"
	for p in lugforth lugforth-mini lugforth-jit; do \
	  if [ -x $(OUT)/$$p ]; then install -m 755 $(OUT)/$$p "$(BIN)/$$p" || exit 1; fi; done
	sh tools/release_lib.sh "$(SHARE)/lib"
	if [ -f out/lugforth.lug ]; then install -m 644 out/lugforth.lug "$(SHARE)/lugforth.lug"; fi
	if [ -f out/iup/liblugiup.so ]; then mkdir -p "$(LIB)" && install -m 755 out/iup/liblugiup.so "$(LIB)/liblugiup.so"; fi
	install -m 644 docs/en/MANUAL.md docs/fr/MANUAL_fr.md LICENSE NOTICE "$(DOC)"
	@echo
	@echo "Installed: $(BIN)/lugforth"
	@echo "The examples: lugforth $(PREFIX)/share/lugforth/lugforth.lug"
	@case ":$$PATH:" in *":$(PREFIX)/bin:"*) ;; *) echo "$(PREFIX)/bin is not in your PATH" ;; esac

# Only the files of install: with PREFIX=~/.local, share/lugforth also has your settings and packages.
uninstall:
	rm -f "$(BIN)/lugforth" "$(BIN)/lugforth-mini" "$(BIN)/lugforth-jit"
	for f in lib/*.fs; do rm -f "$(SHARE)/$$f"; done
	rm -f "$(SHARE)/lugforth.lug" "$(LIB)/liblugiup.so"
	rm -f "$(DOC)/MANUAL.md" "$(DOC)/MANUAL_fr.md" "$(DOC)/LICENSE" "$(DOC)/NOTICE"
	-rmdir "$(SHARE)/lib" "$(SHARE)" "$(DOC)" 2>/dev/null || true

.PHONY: all test install uninstall

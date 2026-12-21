# Haiku only. out/haiku/liblughaiku.so: the window words of Lugforth (ui-window...)
# written on the Interface Kit, beside the IUP library of ports/iup; nothing to fetch.
#   make -C ports/haiku            build
#   make -C ports/haiku test       the tests of ports/iup/tests.fs with this library
#   make -C ports/haiku package    out/haiku/lugforth-VERSION-1-x86_64.hpkg (package.sh)
#   make -C ports/haiku clean

TOP = ../..
OUT = $(TOP)/out/haiku
LIB = $(OUT)/liblughaiku.so
LUGFORTH = $(TOP)/out/posix/lugforth
PRIVATE = /boot/system/develop/headers/private

all: $(LIB)

$(LIB): lughaiku.cpp ../iup/canvas.h ../iup/pixels.h ../iup/forthcode.h ../baremetal/font8x8.h Makefile
	@mkdir -p $(OUT)
	g++ -Os -fPIC -shared -Wall -Wextra -I$(PRIVATE)/interface -I$(PRIVATE)/shared lughaiku.cpp -o $@ -lbe -ltracker -ltranslation -lshared -lcolumnlistview
	strip $@

# the tests write ../../out/iup/test.png
test: $(LIB)
	@mkdir -p $(TOP)/out/iup
	cd ../iup && LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(abspath $(LUGFORTH)) tests.fs </dev/null | tee $(abspath $(OUT))/tests.out
	grep -q "ALL TESTS PASSED" $(OUT)/tests.out

package: $(LIB)
	sh package.sh

clean:
	rm -rf $(OUT)

.PHONY: all test package clean

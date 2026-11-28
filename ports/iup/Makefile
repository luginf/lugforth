# Builds out/iup/liblugiup.so: IUP at a fixed version, with the relay lugiup.c, for the
# window words of Lugforth (ui-window, ui-button...). Linux with GTK3 and Haiku.
#   make -C ports/iup          fetch (git, network, once) and build
#   make -C ports/iup test     the tests, on the display (Linux without one: under xvfb-run)
#   make -C ports/iup clean
# IUP_SRC=folder uses a copy of https://github.com/gen2brain/iup-go already there.
# Linux needs g++, git, pkg-config and the headers of GTK3 (Debian: libgtk-3-dev).

REPO = https://github.com/gen2brain/iup-go
COMMIT = e9f69fbb44ee442d9ae8f323267f625967b20b12

TOP = ../..
OUT = $(TOP)/out/iup
IUP_SRC ?= $(OUT)/src
E = $(IUP_SRC)/iup/external
LIB = $(OUT)/liblugiup.so

ifeq ($(shell uname -s),Haiku)
PRIVATE = /boot/system/develop/headers/private
DRIVER = $(E)/src/haiku/iuphaiku_*.cpp
UNIX = fdwatch
FLAGS = -DIUP_USE_HAIKU -I$(E)/src/haiku -I$(PRIVATE)/shared -I$(PRIVATE)/interface
LIBS = -lbe -ltracker -ltranslation -lshared -lcolumnlistview -lgame
else
DRIVER = $(E)/src/gtk/iupgtk_*.c
UNIX = notify singleinstance keepawake sharedlg location sensor info help portal sni
FLAGS = -DIUP_USE_GTK3 -DGDK_DISABLE_DEPRECATED -DGTK_DISABLE_DEPRECATED \
        -DIUPDBUS_USE_DLOPEN -DIUPX11_USE_DLOPEN -I$(E)/src/gtk -I$(E)/src/unix $(shell pkg-config --cflags gtk+-3.0)
LIBS = $(shell pkg-config --libs gtk+-3.0) -lz -ldl -lm
endif

CFLAGS_IUP = -Os -fPIC -DIUP_BUILD_LIBRARY -I$(E)/include -I$(E)/src $(FLAGS)

all: $(LIB)

$(OUT)/src/.fetched:
	mkdir -p $(OUT)/src
	git -C $(OUT)/src init -q
	git -C $(OUT)/src fetch -q --depth 1 $(REPO) $(COMMIT)
	git -C $(OUT)/src checkout -q FETCH_HEAD
	touch $@

ifeq ($(IUP_SRC),$(OUT)/src)
FETCHED = $(OUT)/src/.fetched
endif

# The sources are known once fetched: a second make compiles them.
$(LIB): lugiup.c Makefile $(FETCHED)
	$(MAKE) --no-print-directory objects IUP_SRC=$(IUP_SRC)

SOURCES = $(wildcard $(E)/src/iup_*.c) $(E)/src/iup.c $(wildcard $(DRIVER)) \
          $(UNIX:%=$(E)/src/unix/iupunix_%.c)
# not built by the cmake of IUP either: the XEmbed tray of GTK
SKIP = %/iupgtk_tray_xembed.c
OBJECTS = $(patsubst $(E)/src/%,$(OUT)/obj/%.o,$(filter-out $(SKIP),$(SOURCES))) $(OUT)/obj/lugiup.c.o

objects: $(OBJECTS)
	g++ -shared $(OBJECTS) $(LIBS) -o $(LIB)
	strip $(LIB)

$(OUT)/obj/%.c.o: $(E)/src/%.c
	@mkdir -p $(dir $@)
	gcc $(CFLAGS_IUP) -w -c $< -o $@

$(OUT)/obj/%.cpp.o: $(E)/src/%.cpp
	@mkdir -p $(dir $@)
	g++ $(CFLAGS_IUP) -w -c $< -o $@

$(OUT)/obj/lugiup.c.o: lugiup.c
	@mkdir -p $(dir $@)
	gcc $(CFLAGS_IUP) -Wall -Wextra -c $< -o $@

LUGFORTH = $(TOP)/out/posix/lugforth
XVFB = $(if $(DISPLAY)$(filter Haiku,$(shell uname -s)),,xvfb-run -a)

test: $(LIB)
	LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(XVFB) $(LUGFORTH) tests.fs </dev/null | tee $(OUT)/tests.out
	grep -q "ALL TESTS PASSED" $(OUT)/tests.out

clean:
	rm -rf $(OUT)/obj $(LIB)

.PHONY: all objects test clean

# Builds out/iup/liblugiup.so: IUP at a fixed version, with the relay lugiup.c, for the
# window words of Lugforth (ui-window, ui-button...). Linux with GTK3, Haiku, and macOS
# with Cocoa (its own windows; make GTK=1 takes GTK3 there instead).
#   make -C ports/iup          fetch (git, network, once) and build
#   make -C ports/iup test     the tests, on the display (Linux without one: under xvfb-run)
#   make -C ports/iup clean
# IUP_SRC=folder uses a copy of https://github.com/gen2brain/iup-go already there.
# Linux needs g++, git, pkg-config and the headers of GTK3 (Debian: libgtk-3-dev).
# FreeBSD and GhostBSD: pkg install gmake gtk3 pkgconf git, then gmake (the make of the base is not GNU).
# macOS needs the compiler of Xcode (xcode-select --install) and git, nothing else.

# Our own fork (a copy of gen2brain/iup-go, in case the original goes away); IUP_REPO=url to change it.
IUP_REPO ?= https://github.com/luginf/iup-go
REPO = $(IUP_REPO)
COMMIT = e9f69fbb44ee442d9ae8f323267f625967b20b12

TOP = ../..
OUT = $(TOP)/out/iup
IUP_SRC ?= $(OUT)/src
E = $(IUP_SRC)/iup/external
LIB = $(OUT)/liblugiup.so

# gcc and g++ when there are, else clang and clang++ (PureDarwin and Termux have clang only):
# make LUGCC=clang LUGCXX=clang++ to choose.
LUGCC ?= $(shell command -v gcc >/dev/null 2>&1 && echo gcc || echo clang)
LUGCXX ?= $(shell command -v g++ >/dev/null 2>&1 && echo g++ || echo clang++)

UNAME := $(shell uname -s)
ifeq ($(UNAME),Haiku)
PRIVATE = /boot/system/develop/headers/private
DRIVER = $(E)/src/haiku/iuphaiku_*.cpp
UNIX = fdwatch
FLAGS = -DIUP_USE_HAIKU -I$(E)/src/haiku -I$(PRIVATE)/shared -I$(PRIVATE)/interface
LIBS = -lbe -ltracker -ltranslation -lshared -lcolumnlistview -lgame
else ifeq ($(UNAME)$(GTK),Darwin)
# the Cocoa driver of IUP, as iup-go builds it on macOS (bind_cgo.go): the core in C, the
# driver in Objective-C with retain and release (no ARC), the frameworks it imports
DRIVER = $(E)/src/cocoa/*.m
UNIX =
FLAGS = -I$(E)/src/cocoa
LIBS = -framework Cocoa -framework QuartzCore -framework ImageIO -framework CoreServices \
       -framework ApplicationServices -framework UserNotifications -framework SystemConfiguration \
       -framework CoreLocation -framework CoreFoundation
else
DRIVER = $(E)/src/gtk/iupgtk_*.c
UNIX = notify singleinstance keepawake sharedlg location sensor info help portal sni
FLAGS = -DIUP_USE_GTK3 -DLUG_GTK -DGDK_DISABLE_DEPRECATED -DGTK_DISABLE_DEPRECATED \
        -DIUPDBUS_USE_DLOPEN -DIUPX11_USE_DLOPEN -I$(E)/src/gtk -I$(E)/src/unix $(shell pkg-config --cflags gtk+-3.0)
# FreeBSD (GhostBSD) has dlopen in libc, no libdl; GNU make is gmake there (pkg install gmake)
LIBS = $(shell pkg-config --libs gtk+-3.0) -lz $(if $(filter FreeBSD,$(UNAME)),,-ldl) -lm
endif

# macOS with GTK=1 (GTK3 of MacPorts or Homebrew, which wants an X server there: XQuartz
# and DISPLAY): iupunix_info.c asks CoreFoundation for the languages.
# On macOS a plain strip takes out the symbols that lugforth looks up.
STRIP = strip
ifeq ($(UNAME),Darwin)
STRIP = strip -x
ifneq ($(GTK),)
LIBS += -framework CoreFoundation
endif
endif

# An old Cocoa (PureDarwin: before the macOS 10.14 names): make OLD_COCOA=1 gives the old names of
# what iupcocoa_calendar.m uses. `make -k` goes on after a failed file, to list every missing name:
# add each one to the same line as -DNew=Old, or pass it: make EXTRA_FLAGS='-DNew=Old'.
# On macOS the name is tried on the compiler: an AppKit without it sets OLD_COCOA by itself.
ifeq ($(UNAME)$(GTK),Darwin)
ifeq ($(OLD_COCOA),)
OLD_COCOA := $(shell printf '\#import <Cocoa/Cocoa.h>\nint x = NSDatePickerStyleClockAndCalendar;\n' | clang -x objective-c -fsyntax-only -w - >/dev/null 2>&1 || echo 1)
endif
endif
ifneq ($(OLD_COCOA),)
FLAGS += -DNSDatePickerStyleClockAndCalendar=NSClockAndCalendarDatePickerStyle \
         -DNSDatePickerElementFlagYearMonthDay=NSYearMonthDayDatePickerElementFlag
endif
FLAGS += $(EXTRA_FLAGS)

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
$(LIB): lugiup.c canvas.h pixels.h forthcode.h ../baremetal/font8x8.h Makefile $(FETCHED)
	$(MAKE) --no-print-directory objects IUP_SRC=$(IUP_SRC)

SOURCES = $(wildcard $(E)/src/iup_*.c) $(E)/src/iup.c $(wildcard $(DRIVER)) \
          $(UNIX:%=$(E)/src/unix/iupunix_%.c)
# not built by the cmake of IUP either: the XEmbed tray of GTK
SKIP = %/iupgtk_tray_xembed.c
OBJECTS = $(patsubst $(E)/src/%,$(OUT)/obj/%.o,$(filter-out $(SKIP),$(SOURCES))) $(OUT)/obj/lugiup.c.o

objects: $(OBJECTS)
	$(LUGCXX) -shared $(OBJECTS) $(LIBS) -o $(LIB)
	$(STRIP) $(LIB)

$(OUT)/obj/%.c.o: $(E)/src/%.c
	@mkdir -p $(dir $@)
	$(LUGCC) $(CFLAGS_IUP) -w -c $< -o $@

$(OUT)/obj/%.m.o: $(E)/src/%.m
	@mkdir -p $(dir $@)
	clang $(CFLAGS_IUP) -w -c $< -o $@

$(OUT)/obj/%.cpp.o: $(E)/src/%.cpp
	@mkdir -p $(dir $@)
	$(LUGCXX) $(CFLAGS_IUP) -w -c $< -o $@

$(OUT)/obj/lugiup.c.o: lugiup.c canvas.h pixels.h forthcode.h ../baremetal/font8x8.h Makefile
	@mkdir -p $(dir $@)
	$(LUGCC) $(CFLAGS_IUP) -Wall -Wextra -c $< -o $@

LUGFORTH = $(TOP)/out/posix/lugforth
XVFB = $(if $(DISPLAY)$(filter Haiku,$(shell uname -s)),,xvfb-run -a)

test: $(LIB)
	LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(XVFB) $(LUGFORTH) tests.fs </dev/null | tee $(OUT)/tests.out
	grep -q "ALL TESTS PASSED" $(OUT)/tests.out
	@mkdir -p $(OUT)/home   # the games: the settings of the user stay as they are
	LUGFORTH_HOME=$(abspath $(OUT)/home) LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(XVFB) $(LUGFORTH) \
	  ../../examples/games/ui_games_tests.fs </dev/null | tee $(OUT)/tests_games.out
	grep -q "ALL TESTS PASSED" $(OUT)/tests_games.out
	LUGFORTH_HOME=$(abspath $(OUT)/home) LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(XVFB) $(LUGFORTH) \
	  ../../examples/utils/ui_edit_tests.fs </dev/null | tee $(OUT)/tests_edit.out
	grep -q "^PASS " $(OUT)/tests_edit.out
	LUGFORTH_HOME=$(abspath $(OUT)/home) LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(XVFB) $(LUGFORTH) \
	  ../../examples/games/ui_pass_tests.fs </dev/null | tee $(OUT)/tests_pass.out
	grep -q "ALL TESTS PASSED" $(OUT)/tests_pass.out
	@rm -rf $(OUT)/start; mkdir -p $(OUT)/start   # the list of the Android app, its files placed as in the APK
	@ln -s $(abspath ../android/iup)/start*.fs $(abspath ../../examples) $(abspath ../../common) $(abspath ../../lib) $(OUT)/start/
	cd $(OUT)/start && LUGFORTH_HOME=$(abspath $(OUT)/home) LUGFORTH_UI=$(abspath $(LIB)) timeout 60 $(XVFB) $(abspath $(LUGFORTH)) \
	  start_tests.fs </dev/null | tee ../tests_start.out
	grep -q "ALL TESTS PASSED" $(OUT)/tests_start.out

clean:
	rm -rf $(OUT)/obj $(LIB) $(OUT)/windows $(OUT)/liblugiup.dll

# Windows, from Linux with MinGW (Debian: gcc-mingw-w64, g++-mingw-w64):
# make -C ports/iup windows: out/iup/liblugiup.dll, to put beside lugforth.exe. The libraries of gcc are linked in.
WIN = $(OUT)/windows
MINGW = x86_64-w64-mingw32-
DLL = $(OUT)/liblugiup.dll
WIN_FLAGS = -Os -w -D_WIN32_WINNT=0x0601 -DWINVER=0x0601 -DCOBJMACROS -DNOTREEVIEW -DUNICODE \
            -D_UNICODE -DE_BOUNDS=0x8000000BL -DIUP_BUILD_LIBRARY -I$(E)/include -I$(E)/src \
            -I$(E)/src/win -I$(E)/src/win/wdl
WIN_LIBS = -lgdi32 -lcomdlg32 -lcomctl32 -luuid -loleaut32 -lole32

windows: $(DLL)

$(DLL): lugiup.c canvas.h pixels.h forthcode.h ../baremetal/font8x8.h windows.rc windows.manifest Makefile $(FETCHED)
	$(MAKE) --no-print-directory windows-objects IUP_SRC=$(IUP_SRC)

# Windows has its own date picker
WIN_SOURCES = $(filter-out %/iup_datepick.c,$(wildcard $(E)/src/iup_*.c)) $(E)/src/iup.c $(wildcard $(E)/src/win/iupwin_*.c) \
              $(wildcard $(E)/src/win/iupwindows_*.c) $(wildcard $(E)/src/win/wdl/*.c)
WIN_CPP = $(wildcard $(E)/src/win/iupwin_*.cpp)
WIN_OBJECTS = $(WIN_SOURCES:$(E)/src/%.c=$(WIN)/%.c.o) $(WIN_CPP:$(E)/src/%.cpp=$(WIN)/%.cpp.o) $(WIN)/lugiup.c.o $(WIN)/manifest.o

windows-objects: $(WIN_OBJECTS)
	$(MINGW)g++ -shared -static -s $(WIN_OBJECTS) $(WIN_LIBS) -Wl,--export-all-symbols -o $(DLL)

$(WIN)/%.c.o: $(E)/src/%.c
	@mkdir -p $(dir $@)
	$(MINGW)gcc $(WIN_FLAGS) -c $< -o $@

$(WIN)/%.cpp.o: $(E)/src/%.cpp
	@mkdir -p $(dir $@)
	$(MINGW)g++ $(WIN_FLAGS) -c $< -o $@

$(WIN)/lugiup.c.o: lugiup.c canvas.h pixels.h forthcode.h ../baremetal/font8x8.h
	@mkdir -p $(dir $@)
	$(MINGW)gcc $(WIN_FLAGS) -Wall -Wextra -c $< -o $@

$(WIN)/manifest.o: windows.rc windows.manifest
	@mkdir -p $(dir $@)
	$(MINGW)windres $< -o $@

.PHONY: all objects test clean windows windows-objects

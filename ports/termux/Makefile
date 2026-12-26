# liblugtermux.so, the ui words on Termux:GUI (install.sh builds it on the phone), and the tests
# of it, of lib/termux_api.fs and of lib/termux_gui.fs on Linux, without a phone: false termux-*
# commands and a false Termux:GUI (mock_plugin.fs). ninja posix first.
LUGFORTH ?= $(abspath ../../out/posix/lugforth)
OUT := $(abspath ../../out/termux)
FAKES := toast vibrate battery-status clipboard-get clipboard-set notification notification-remove \
         tts-speak torch volume dialog slow

LIB := $(OUT)/liblugtermux.so
CC := $(shell command -v clang || echo gcc)
FAKE = PATH=$(OUT)/bin:$$PATH LUGFORTH=$(LUGFORTH) MOCK=$(abspath mock_plugin.fs) \
  LUGFORTH_LIB=$(abspath ../../lib) FAKE_LOG=$(OUT)/fake.log

.PHONY: all test test-package test-forth test-ui test-ui-all test-games fakes
all: $(LIB)
$(LIB): lugtermux.c ../iup/canvas.h ../iup/pixels.h ../baremetal/font8x8.h
	@mkdir -p $(OUT)
	$(CC) -Wall -Wextra -O2 -shared -fPIC -o $@ lugtermux.c -lz

test: test-package test-forth test-ui test-ui-all test-games
fakes:
	@mkdir -p $(OUT)/bin
	@install -m 755 fake/am $(OUT)/bin/am   # copies: a patch or a file manager may lose the x bit
	@for f in $(FAKES); do install -m 755 fake/termux-any $(OUT)/bin/termux-$$f; done

test-package:   # the install scripts, with a lugforth of their own and with one of a package
	sh package_tests.sh $(OUT)/package

test-forth: fakes
	$(FAKE) MOCK_LOG=$(OUT)/mock.log timeout -s KILL 60 $(LUGFORTH) termux_tests.fs </dev/null

test-ui: fakes $(LIB)
	$(FAKE) MOCK_LOG=$(OUT)/mock_ui.log MOCK_PLAY=1 MOCK_SECONDS=30 LUGFORTH_UI=$(LIB) \
	  timeout -s KILL 40 $(LUGFORTH) ui_tests.fs </dev/null

test-ui-all: fakes $(LIB)
	@mkdir -p ../../out/iup
	$(FAKE) MOCK_LOG=$(OUT)/mock_all.log MOCK_SECONDS=30 LUGFORTH_UI=$(LIB) \
	  timeout -s KILL 40 sh -c 'cd ../iup && exec $(LUGFORTH) -e : skip-desktop ";" include tests.fs' </dev/null

test-games: fakes $(LIB)   # opens and closes each game of the list lugforth-games, twice
	@mkdir -p $(OUT)/home
	$(FAKE) MOCK_LOG=$(OUT)/mock_games.log MOCK_SECONDS=40 LUGFORTH_UI=$(LIB) LUGFORTH_HOME=$(OUT)/home \
	  timeout -s KILL 50 $(LUGFORTH) ../../examples/games/ui_games_tests.fs </dev/null
	$(FAKE) MOCK_LOG=$(OUT)/mock_pass.log MOCK_SECONDS=30 LUGFORTH_UI=$(LIB) LUGFORTH_HOME=$(OUT)/home \
	  timeout -s KILL 40 $(LUGFORTH) ../../examples/games/ui_pass_tests.fs </dev/null

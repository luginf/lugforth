# Tests of lib/termux_api.fs and lib/termux_gui.fs on Linux, without a phone: false termux-*
# commands and a false Termux:GUI (mock_plugin.fs). ninja posix first.
LUGFORTH ?= $(abspath ../../out/posix/lugforth)
OUT := $(abspath ../../out/termux)
FAKES := toast vibrate battery-status clipboard-get clipboard-set notification notification-remove \
         tts-speak torch volume dialog slow

.PHONY: test
test:
	@mkdir -p $(OUT)/bin
	@install -m 755 fake/am $(OUT)/bin/am   # copies: a patch or a file manager may lose the x bit
	@for f in $(FAKES); do install -m 755 fake/termux-any $(OUT)/bin/termux-$$f; done
	PATH=$(OUT)/bin:$$PATH LUGFORTH=$(LUGFORTH) MOCK=$(abspath mock_plugin.fs) LUGFORTH_LIB=$(abspath ../../lib) \
	  FAKE_LOG=$(OUT)/fake.log MOCK_LOG=$(OUT)/mock.log \
	  timeout -s KILL 60 $(LUGFORTH) termux_tests.fs </dev/null

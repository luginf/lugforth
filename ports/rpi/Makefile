# Copyright 2026 Luginfo10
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

# Bare-metal AArch64 lugforth. Needs gcc-aarch64-linux-gnu and
# picolibc-aarch64-linux-gnu (Debian/Ubuntu); qemu-system-arm to run it.
#
#   make              out/rpi/virt/lugforth.elf, out/rpi/pi3/kernel8.img,
#                     out/rpi/pi4/kernel8.img
#   make run          QEMU virt, console in this terminal (Ctrl-A X quits)
#   make run-pi3      QEMU raspi3b, same kernel8.img as a real Pi 3
#   make run-pty      QEMU virt on a pty, for tools/board_evaluate.py -p /dev/pts/N
#   make screen       QEMU raspi3b with its screen in a window, keys from here
#   make gui          the same window as the Forth console itself: text on the
#                     screen, keys from the window (BOARD=virt: with -device ramfb)
#                     ZOOM=1 (640x480) or ZOOM=2 (1280x960, the default) sets its
#                     size at boot; `1 console-zoom` changes it at the prompt
#   make breakout     the same, with examples/games/gfx_breakout.fs sent and started
#   make roguelike    the same with examples/games/gfx_roguelike.fs (images, tunes)
#                     (BOARD=virt: on QEMU virt, -device ramfb, with sound)
#   make disk         out/rpi/disk.img: an SD card image (MBR, FAT32) with the
#                     examples, varvara/ and disk/autoexec.fs (azerty) as autoexec.fs, for DISK=out/rpi/disk.img (needs dosfstools, mtools)
#   make test         boots both under QEMU and checks the answers
#   make stage        /tmp/lugforth-rpi: all a real Pi 3 or 4 needs on its SD card (both
#                     kernels, config.txt, the examples, and the Raspberry Pi firmware,
#                     downloaded once into out/rpi/firmware). STAGE=dir changes the place.

ROOT := ../..
OUT ?= $(ROOT)/out/rpi
CROSS ?= aarch64-linux-gnu-
CC := $(CROSS)gcc
OBJCOPY := $(CROSS)objcopy
QEMU ?= qemu-system-aarch64

VERSION := $(shell sed -n "s/.*version='\([^']*\)'.*/\1/p" $(ROOT)/BUILD | head -1)
REVISION := $(shell git rev-parse HEAD 2>/dev/null || echo unknown)

ZOOM ?= 2
CFLAGS := -DCON_ZOOM=$(ZOOM) --specs=picolibc.specs -mcpu=cortex-a53 -O2 -Wall -Werror -Wno-missing-braces \
  -ffreestanding -fno-stack-protector -fno-exceptions -fno-omit-frame-pointer \
  -I $(ROOT) -I $(OUT)
LDFLAGS := -nostartfiles -T rpi.ld -Wl,--no-warn-rwx-segments

SOURCES := start.S main.c builtins.h $(addprefix $(ROOT)/ports/baremetal/,builtins.h screen.h console.h font8x8.h input.h mixer.h term.h term_run.h) virtio.h usbhid.h usb.h pcie.h xhci.h sound.h storage.h fat.h rpi.ld
# Images built into the kernel for load-image (no filesystem): PNG files.
# The examples keep their folders on the disk (games/, graphics/, music/, utils/, system/varvara/)
EXAMPLE_FILES := $(foreach c,games graphics music utils,$(foreach f,$(wildcard $(ROOT)/examples/$(c)/*.fs),$(f)=$(c)/$(notdir $(f))))
# and the programs in folders of their own (games/chess, music/fm...), all their files
EXAMPLE_FILES += $(foreach f,$(shell cd $(ROOT)/examples && find games graphics music utils -mindepth 2 -type f | sort),$(ROOT)/examples/$(f)=$(f))

ASSETS ?= $(ROOT)/examples/games/gfx_tiles.png $(ROOT)/examples/games/gfx_tiles_alt.png
FORTH := rpi_boot.fs platform.fs layers_start.fs $(wildcard $(ROOT)/ports/baremetal/*.fs) $(wildcard $(ROOT)/common/*.fs)

# virt: RAM at 1G (QEMU's default -m 128M). Pi: loaded at 0x80000 by the
# firmware, the C heap stops at 512M (every Pi 3 and 4 has that much).
VIRT_DEFS := -DRPI_BOARD_VIRT -Wl,--defsym=__load_addr=0x40080000 -Wl,--defsym=__ram_end=0x47E00000
PI3_DEFS := -DRPI_BOARD_PI3 -Wl,--defsym=__load_addr=0x80000 -Wl,--defsym=__ram_end=0x20000000
PI4_DEFS := -DRPI_BOARD_PI4 -Wl,--defsym=__load_addr=0x80000 -Wl,--defsym=__ram_end=0x1FE00000

all: $(OUT)/virt/lugforth.elf $(OUT)/pi3/kernel8.img $(OUT)/pi4/kernel8.img

# Rewritten only when the commit changes, so the banner's revision follows it.
$(OUT)/gen/REVISION: FORCE
	mkdir -p $(OUT)/gen
	printf '%s' '$(REVISION)' | cmp -s - $@ || printf '%s' '$(REVISION)' > $@

$(OUT)/gen/rpi_boot.h: $(FORTH) $(ROOT)/BUILD $(OUT)/gen/REVISION
	printf '%s' '$(REVISION)' | cut -c1-7 > $(OUT)/gen/REVSHORT
	python3 $(ROOT)/tools/importation.py -i rpi_boot.fs -o $@ -I $(ROOT) -I $(OUT) \
	  --name boot --header cpp -DVERSION=$(VERSION) -DSTABLE_VERSION=$(VERSION) \
	  -FREVISION=$(OUT)/gen/REVISION -FREVSHORT=$(OUT)/gen/REVSHORT

$(OUT)/gen/baremetal_assets.h: $(ASSETS) $(ROOT)/tools/baremetal_assets.py
	mkdir -p $(OUT)/gen
	python3 $(ROOT)/tools/baremetal_assets.py -o $@ $(ASSETS)

# Rewritten only when ZOOM changes, so that the kernels are rebuilt then.
$(OUT)/gen/ZOOM: FORCE
	mkdir -p $(OUT)/gen
	printf '%s' '$(ZOOM)' | cmp -s - $@ || printf '%s' '$(ZOOM)' > $@

$(OUT)/virt/lugforth.elf: $(SOURCES) $(OUT)/gen/ZOOM $(OUT)/gen/rpi_boot.h $(OUT)/gen/baremetal_assets.h
	mkdir -p $(dir $@)
	$(CC) $(CFLAGS) $(VIRT_DEFS) $(LDFLAGS) start.S main.c -o $@ -lm

$(OUT)/%/lugforth.elf: $(SOURCES) $(OUT)/gen/ZOOM $(OUT)/gen/rpi_boot.h $(OUT)/gen/baremetal_assets.h
	mkdir -p $(dir $@)
	$(CC) $(CFLAGS) $(if $(filter pi3,$*),$(PI3_DEFS),$(PI4_DEFS)) $(LDFLAGS) \
	  start.S main.c -o $@ -lm

$(OUT)/%/kernel8.img: $(OUT)/%/lugforth.elf
	$(OBJCOPY) -O binary $< $@

# The QEMU runs get a virtual disk with the files of the card (as make stage copies them):
# out/rpi/disk.img, made again when one of those files changes (what was written on it
# is then lost). DISK= runs with no disk, DISK=other.img with another one.
DISK ?= $(OUT)/disk.img
comma := ,
VIRT_DISK := $(if $(DISK),-drive if=none$(comma)id=disk0$(comma)format=raw$(comma)file=$(DISK) -device virtio-blk-device$(comma)drive=disk0)
PI3_DISK := $(if $(DISK),-drive if=sd$(comma)format=raw$(comma)file=$(DISK))

run: $(OUT)/virt/lugforth.elf $(DISK)
	$(QEMU) -M virt -cpu cortex-a53 -m 128M -nographic -global virtio-mmio.force-legacy=false $(VIRT_DISK) -kernel $<

run-pi3: $(OUT)/pi3/kernel8.img $(DISK)
	$(QEMU) -M raspi3b -nographic -no-reboot $(PI3_DISK) -kernel $<

run-pty: $(OUT)/virt/lugforth.elf $(DISK)
	$(QEMU) -M virt -cpu cortex-a53 -m 128M -display none -monitor none -serial pty $(VIRT_DISK) -kernel $<

BOARD ?= pi3
RUN := python3 $(ROOT)/tools/baremetal_qemu_run.py --board $(BOARD) --out $(OUT) $(if $(DISK),--disk $(DISK))
screen: all $(DISK)
	$(RUN)

gui: all $(DISK)
	$(RUN) --gui

breakout: all $(DISK)
	$(RUN) $(ROOT)/examples/games/gfx_breakout.fs

roguelike: all $(DISK)
	$(RUN) $(ROOT)/examples/games/gfx_roguelike.fs

# What goes beside the kernel on the card, as source=name pairs.
DISK_FILES = $(EXAMPLE_FILES) disk/autoexec.fs=autoexec.fs \
  $(ROOT)/editors/editor.fs=lib/editor.fs $(ROOT)/editors/writhdeck.fs=lib/writhdeck.fs \
  $(ROOT)/ports/posix/eval_copy.fs=lib/eval_copy.fs \
  $(foreach f,MANUAL.md WORDS.md GFX.md GFX-words.md GFX-web.md,$(ROOT)/docs/en/$(f)=docs/$(f)) $(foreach f,MANUAL_fr.md GFX_fr.md GFX-words_fr.md GFX-web_fr.md,$(ROOT)/docs/fr/$(f)=docs/$(f)) \
  $(foreach f,$(wildcard $(ROOT)/examples/system/varvara/*.fs $(ROOT)/examples/system/varvara/*.rom),$(f)=system/varvara/$(notdir $(f)))

$(OUT)/disk.img: $(foreach f,$(DISK_FILES),$(firstword $(subst =, ,$(f)))) $(ROOT)/tools/baremetal_mkdisk.py
	mkdir -p $(OUT)
	python3 $(ROOT)/tools/baremetal_mkdisk.py $@ $(DISK_FILES)

disk: $(OUT)/disk.img

# The card of a real board: one for the Pi 3 and the Pi 4, each with its kernel.
# The firmware is Raspberry Pi's, under its own licence (LICENCE.broadcom).
STAGE ?= /tmp/lugforth-rpi
FW_REF ?= master
FW_URL := https://raw.githubusercontent.com/raspberrypi/firmware/$(FW_REF)/boot
FW_DIR := $(OUT)/firmware
FW_FILES := bootcode.bin start.elf fixup.dat start4.elf fixup4.dat LICENCE.broadcom \
  bcm2710-rpi-3-b.dtb bcm2710-rpi-3-b-plus.dtb bcm2711-rpi-4-b.dtb

$(FW_DIR)/%:
	mkdir -p $(FW_DIR)
	curl -fL --retry 3 -o $@.part $(FW_URL)/$*
	mv $@.part $@

stage: $(OUT)/pi3/kernel8.img $(OUT)/pi4/kernel8.img $(addprefix $(FW_DIR)/,$(FW_FILES))
	mkdir -p $(STAGE)
	cp $(addprefix $(FW_DIR)/,$(FW_FILES)) $(STAGE)/
	cp $(OUT)/pi3/kernel8.img $(STAGE)/kernel8-pi3.img
	cp $(OUT)/pi4/kernel8.img $(STAGE)/kernel8-pi4.img
	cp disk/config.txt $(STAGE)/config.txt
	@for f in $(DISK_FILES); do \
	  mkdir -p "$(STAGE)/$$(dirname "$${f#*=}")" && cp "$${f%%=*}" "$(STAGE)/$${f#*=}" || exit 1; \
	done
	@echo "Copy the contents of $(STAGE) to the FAT partition of the SD card."

test: all
	python3 $(ROOT)/tools/baremetal_qemu_test.py $(OUT)

clean:
	rm -rf $(OUT)

.SECONDARY: $(OUT)/pi3/lugforth.elf $(OUT)/pi4/lugforth.elf
.PHONY: all run run-pi3 run-pty screen gui breakout roguelike disk stage test clean FORCE
FORCE:

// Copyright 2026 Luginfo10
// https://luginf.github.io/lugforth/
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

// Peripherals are memory-mapped (UL@ and L! reach them), so only what needs
// C is here: memory, time, the console, leaving, and the board's addresses
// for platform.fs. Files: the FAT of the SD card (or virtio disk), fat.h.

#include <stdlib.h>
#include <string.h>

#define REQUIRED_MEMORY_SUPPORT \
  YV(internals, MALLOC, SET malloc(n0)) \
  YV(internals, SYSFREE, free(a0); DROP) \
  YV(internals, REALLOC, SET realloc(a1, n0); NIP)

#define REQUIRED_SYSTEM_SUPPORT \
  XL("MS-TICKS", MS_TICKS, PUSH ms_ticks()) \
  XV(internals, "RAW-YIELD", RAW_YIELD, snd_pump(); term_poll()) \
  XV(internals, "RAW-TERMINATE", RAW_TERMINATE, if (term_bye()) { DROP; PARK; return rp; } rpi_terminate(n0); DROP) \
  YV(internals, getchar_timeout_us, n0 = getchar_timeout_us(n0)) \
  XV(internals, "RAW-TYPE", RAW_TYPE, if (TERM_FOCUSED()) uart_write(b1, n0); con_write(b1, n0); DROPn(2))

#define RPI_SUPPORT \
  XV(rpi, "US-TICKS", US_TICKS, PUSH us_ticks()) \
  XV(rpi, "UNIX-TIME", UNIX_TIME, PUSH unix_time()) \
  XV(rpi, "UNIX-TIME!", UNIX_TIME_SET, unix_time_set(n0); DROP) \
  XV(rpi, "CNTFRQ", CNTFRQ, PUSH timer_freq()) \
  XV(rpi, "UART-BASE", UART_BASE_OP, PUSH UART_BASE) \
  XV(rpi, "GPIO-BASE", GPIO_BASE_OP, PUSH GPIO_BASE) \
  XV(rpi, "BOARD", BOARD, PUSH BOARD_NAME; PUSH sizeof(BOARD_NAME) - 1) \
  XV(rpi, "SD-REPORT-TEXT", SD_REPORT, { const char *t = sd_report(); PUSH t; PUSH strlen(t); }) \
  XV(rpi, "MOUSE-SPEED!", MOUSE_SPEED_SET, in_rel_gain = n0 < 1 ? 1 : n0 > 1000 ? 1000 : (int) n0; DROP) \
  XV(rpi, "MOUSE-SPEED@", MOUSE_SPEED_GET, PUSH in_rel_gain) \
  XV(rpi, "USB-REPORT", USB_REPORT, { const char *t = usb_report(); PUSH t; PUSH strlen(t); })

#define BM_VOC rpi
#include "ports/baremetal/builtins.h"

#define PLATFORM_OPCODE_LIST \
  REQUIRED_MEMORY_SUPPORT \
  REQUIRED_SYSTEM_SUPPORT \
  RPI_SUPPORT \
  BM_SCREEN_SUPPORT \
  BM_INPUT_SUPPORT \
  BM_SOUND_SUPPORT \
  BM_FILES_SUPPORT \
  CALLING_OPCODE_LIST \
  FLOATING_POINT_LIST

#define VOCABULARY_LIST V(forth) V(internals) V(rpi) V(lugforth)

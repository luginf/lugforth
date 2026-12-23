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

// What the two USB drivers share (usb.h: the DWC2 of the Pi 3; xhci.h: the
// xHCI of the Pi 4 and of QEMU virt): the report printed at boot and shown
// again by usb-devices, and the reading of keyboard and mouse reports.

#include <stdarg.h>

static void delay_ms(uint64_t ms) {
  uint64_t end = us_ticks() + ms * 1000;
  while (us_ticks() < end) {}
}

// ---- the report: what was found, for the screen of a real board ----
static char usb_text[1600];
static int usb_text_len;
// To the screen and the serial line at once: if the boot stops, it shows where.
static void usb_show(const char *s) {
  cell_t n = (cell_t) strlen(s);
  uart_write((const unsigned char *) s, n);
  con_write((const unsigned char *) s, n);
  con_sync();
}

static void usb_say(const char *format, ...) {
  va_list args;
  va_start(args, format);
  int room = (int) sizeof usb_text - usb_text_len;
  int n = vsnprintf(usb_text + usb_text_len, (size_t) room, format, args);
  va_end(args);
  if (n <= 0) return;
  char *added = usb_text + usb_text_len;
  usb_text_len += n < room ? n : room - 1;
  usb_show(added);
}

static uint64_t usb_deadline;            // the boot does not wait for USB for ever
static int usb_late(void) {
  static int said;
  if (us_ticks() < usb_deadline) return 0;
  if (!said) { said = 1; usb_say("usb: too long, given up\r\n"); }
  return 1;
}

enum { HID_KEYBOARD, HID_MOUSE, HID_TABLET };
struct hid_state { int kind; uint8_t last[8]; };

// HID usage (keyboard page) to Linux key code; 0: none.
static int hid_to_linux(int u) {
  static const uint8_t letters[26] = {30, 48, 46, 32, 18, 33, 34, 35, 23, 36, 37, 38, 50,
                                      49, 24, 25, 16, 19, 31, 20, 22, 47, 17, 45, 21, 44};
  static const uint8_t from_0x28[17] = {28, 1, 14, 15, 57, 12, 13, 26, 27, 43, 0, 39, 40, 41, 51, 52, 53};
  if (u >= 0x04 && u <= 0x1D) return letters[u - 0x04];
  if (u >= 0x1E && u <= 0x27) return 2 + (u - 0x1E);       // 1..9 0
  if (u >= 0x28 && u <= 0x38) return from_0x28[u - 0x28];
  switch (u) {
    case 0x3A: return 59;          // F1
    case 0x3B: return 60;          // F2
    case 0x3C: return 61;          // F3
    case 0x3D: return 62;          // F4
    case 0x45: return 88;          // F12
    case 0x49: return KEY_INS;
    case 0x4A: return KEY_HOME;
    case 0x4B: return KEY_PGUP;
    case 0x4C: return KEY_DEL;
    case 0x4D: return KEY_END;
    case 0x4E: return KEY_PGDN;
    case 0x64: return KEY_102ND;   // the key beside the left Shift of an ISO keyboard
    case 0x4F: return KEY_RIGHT;
    case 0x50: return KEY_LEFT;
    case 0x51: return KEY_DOWN;
    case 0x52: return KEY_UP;
  }
  return 0;
}

// A boot keyboard only says what changed: the repeat of a held key is ours.
#define HID_REPEAT_DELAY 400000        // microseconds before the first repeat
#define HID_REPEAT_EVERY 40000         // then 25 a second
static int hid_held;                   // the last key pressed and still down; 0: none
static uint64_t hid_next;

static void hid_repeat(void) {         // from usb_poll
  if (!hid_held || us_ticks() < hid_next) return;
  hid_next = us_ticks() + HID_REPEAT_EVERY;
  input_key(hid_held, 2);
}

static void hid_keyboard_report(struct hid_state *h, const uint8_t *r) {
  static const int mods[8] = {KEY_LEFTCTRL, KEY_LEFTSHIFT, 56, 125, KEY_RIGHTCTRL, KEY_RIGHTSHIFT, 100, 126};
  uint8_t changed = r[0] ^ h->last[0];
  for (int b = 0; b < 8; b++) {
    if (changed & (1 << b)) input_key(mods[b], (r[0] >> b) & 1);
  }
  for (int i = 2; i < 8; i++) {          // released: in the old report, not the new
    int u = h->last[i], still = 0;
    for (int j = 2; j < 8; j++) still |= r[j] == u;
    if (u > 3 && !still && hid_to_linux(u)) {
      if (hid_to_linux(u) == hid_held) hid_held = 0;
      input_key(hid_to_linux(u), 0);
    }
  }
  for (int i = 2; i < 8; i++) {          // pressed: in the new, not the old
    int u = r[i], before = 0;
    for (int j = 2; j < 8; j++) before |= h->last[j] == u;
    if (u > 3 && !before && hid_to_linux(u)) {
      hid_held = hid_to_linux(u);
      hid_next = us_ticks() + HID_REPEAT_DELAY;
      input_key(hid_held, 1);
    }
  }
  memcpy(h->last, r, 8);
}

static void hid_buttons(struct hid_state *h, int b) {
  static const int btn[3] = {BTN_LEFT, BTN_RIGHT, BTN_MIDDLE};
  for (int i = 0; i < 3; i++) {
    if ((b ^ h->last[0]) & (1 << i)) input_key(btn[i], (b >> i) & 1);
  }
  h->last[0] = (uint8_t) b;
}

static void hid_report(struct hid_state *h, const uint8_t *r, int n) {
  if (h->kind == HID_KEYBOARD) {
    if (n >= 8) hid_keyboard_report(h, r);
  } else if (h->kind == HID_MOUSE) {             // boot mouse: buttons, dx, dy, wheel
    if (n < 3) return;
    hid_buttons(h, r[0]);
    input_rel(0, (int8_t) r[1]);
    input_rel(1, (int8_t) r[2]);
    if (n >= 4 && r[3]) input_wheel((int8_t) r[3]);
  } else {                                       // QEMU tablet: buttons, x, y (0..32767), wheel
    if (n < 5) return;
    hid_buttons(h, r[0]);
    input_abs(0, r[1] | (r[2] << 8));
    input_abs(1, r[3] | (r[4] << 8));
    if (n >= 6 && r[5]) input_wheel((int8_t) r[5]);
  }
}

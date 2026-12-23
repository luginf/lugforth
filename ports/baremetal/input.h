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

// A real keyboard and mouse, beside the serial line: key down and up, the
// mouse position and buttons, for the sdl2 words; the keys typed also go
// to the console (key, the prompt). Drivers: virtio-input on QEMU virt
// (below), USB HID on the Pi (usb.h). Both report Linux key codes
// (input-event-codes.h) to input_key(); this file turns them into the
// codes of pressed? and into characters. Polled, no interrupts.

// (The input_ functions are unused on the Pi 4, which has no driver yet.)

// ---- the state read by the sdl2 words ----
static uint8_t in_down[256], in_hit[256], in_snap[256];
static uint8_t in_code_down[128], in_code_hit[128], in_code_snap[128];   // by Linux key code: scan?
static int in_last_key;            // last key pressed, sdl2 code, for last-key
static int64_t in_mouse_x, in_mouse_y, in_mouse_rx, in_mouse_ry, in_wheel, in_wheel_acc;
static int in_mouse_seen;          // a pointer device sent something
static int in_shift, in_ctrl;

// ---- characters for the console ----
static uint8_t in_chars[64];
static unsigned in_chars_head, in_chars_tail;

static void in_put_char(int c) {
  if (in_chars_head - in_chars_tail < sizeof in_chars) in_chars[in_chars_head++ % sizeof in_chars] = (uint8_t) c;
}

// Text for programs that read the keyboard themselves (the varvara port): the
// characters typed, no escape sequences, kept while `events` drops the console's.
static uint8_t in_text[64];
static unsigned in_text_head, in_text_tail;

static void in_put_text(int c) {
  if (in_text_head - in_text_tail < sizeof in_text) in_text[in_text_head++ % sizeof in_text] = (uint8_t) c;
}

static int in_get_text(void) {
  if (!TERM_FOCUSED()) return -1;
  if (in_text_head == in_text_tail) return -1;
  return in_text[in_text_tail++ % sizeof in_text];
}

static int in_get_char(void) {
  if (in_chars_head == in_chars_tail) return -1;
  return in_chars[in_chars_tail++ % sizeof in_chars];
}

// Linux key codes 0..63, US layout: unshifted and shifted characters.
static const char key_plain[64] = {
  0, 27, '1', '2', '3', '4', '5', '6', '7', '8', '9', '0', '-', '=', 8, 9,
  'q', 'w', 'e', 'r', 't', 'y', 'u', 'i', 'o', 'p', '[', ']', 13, 0, 'a', 's',
  'd', 'f', 'g', 'h', 'j', 'k', 'l', ';', '\'', '`', 0, '\\', 'z', 'x', 'c', 'v',
  'b', 'n', 'm', ',', '.', '/', 0, '*', 0, ' ', 0, 0, 0, 0, 0, 0,
};
static const char key_shift[64] = {
  0, 27, '!', '@', '#', '$', '%', '^', '&', '*', '(', ')', '_', '+', 8, 9,
  'Q', 'W', 'E', 'R', 'T', 'Y', 'U', 'I', 'O', 'P', '{', '}', 13, 0, 'A', 'S',
  'D', 'F', 'G', 'H', 'J', 'K', 'L', ':', '"', '~', 0, '|', 'Z', 'X', 'C', 'V',
  'B', 'N', 'M', '<', '>', '?', 0, '*', 0, ' ', 0, 0, 0, 0, 0, 0,
};

// French AZERTY, for the characters sent to the console only (the sdl2 key
// codes stay those of the key positions). Linux key codes; UTF-8 strings, 0:
// the qwerty path (Enter, Backspace, space...). AltGr (right Alt) layer below.
static int in_azerty, in_altgr, in_alt;
static int in_dead;          // a dead key was hit: 1 circumflex (^), 2 diaeresis, 0 none
static const char *const fr_plain[64] = {
  [2] = "&", "\xc3\xa9", "\"", "'", "(", "-", "\xc3\xa8", "_", "\xc3\xa7", "\xc3\xa0", ")", "=",
  [16] = "a", "z", "e", "r", "t", "y", "u", "i", "o", "p", "^", "$",
  [30] = "q", "s", "d", "f", "g", "h", "j", "k", "l", "m", "\xc3\xb9", "\xc2\xb2",
  [43] = "*", "w", "x", "c", "v", "b", "n", ",", ";", ":", "!",
};
static const char *const fr_shift[64] = {
  [2] = "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "\xc2\xb0", "+",
  [16] = "A", "Z", "E", "R", "T", "Y", "U", "I", "O", "P", "\xc2\xa8", "\xc2\xa3",
  [30] = "Q", "S", "D", "F", "G", "H", "J", "K", "L", "M", "%", 0,
  [43] = "\xc2\xb5", "W", "X", "C", "V", "B", "N", "?", ".", "/", "\xc2\xa7",
};
static const char *const fr_altgr[64] = {
  [3] = "~", "#", "{", "[", "|", "`", "\\", "^", "@", "]", "}",
  [51] = "<", ">",     // the key left of W is not seen by every firmware: AltGr+; and AltGr+: as well
};

// Letters that take the accent of a dead key (1 circumflex, 2 diaeresis): the letter, then its UTF-8.
static const struct { char d, base; const char *out; } fr_dead[] = {
  {1,'a',"\xc3\xa2"}, {1,'e',"\xc3\xaa"}, {1,'i',"\xc3\xae"}, {1,'o',"\xc3\xb4"}, {1,'u',"\xc3\xbb"},
  {1,'A',"\xc3\x82"}, {1,'E',"\xc3\x8a"}, {1,'I',"\xc3\x8e"}, {1,'O',"\xc3\x94"}, {1,'U',"\xc3\x9b"},
  {2,'a',"\xc3\xa4"}, {2,'e',"\xc3\xab"}, {2,'i',"\xc3\xaf"}, {2,'o',"\xc3\xb6"}, {2,'u',"\xc3\xbc"}, {2,'y',"\xc3\xbf"},
  {2,'A',"\xc3\x84"}, {2,'E',"\xc3\x8b"}, {2,'I',"\xc3\x8f"}, {2,'O',"\xc3\x96"}, {2,'U',"\xc3\x9c"},
};
static const char *const fr_dead_alone[2] = { "^", "\xc2\xa8" };

static void in_put_utf8(const char *u) {
  for (; *u; u++) { in_put_text((unsigned char) *u); in_put_char((unsigned char) *u); }
}

#define KEY_LEFTCTRL 29
#define KEY_LEFTSHIFT 42
#define KEY_RIGHTSHIFT 54
#define KEY_RIGHTCTRL 97
#define KEY_LEFTALT 56
#define KEY_RIGHTALT 100
#define KEY_HOME 102
#define KEY_END 107
#define KEY_PGUP 104
#define KEY_PGDN 109
#define KEY_INS 110
#define KEY_DEL 111
#define KEY_102ND 86
#define KEY_UP 103
#define KEY_LEFT 105
#define KEY_RIGHT 106
#define KEY_DOWN 108
#define BTN_LEFT 0x110
#define BTN_RIGHT 0x111
#define BTN_MIDDLE 0x112

// The code pressed? uses (ports/baremetal/sdl2.fs): characters in lower case,
// 13 27 9 8 for Enter Esc Tab Backspace, 207..210 for the arrows, 253..255
// for the mouse buttons. 0: not tracked.
static int key_sdl_code(int code) {
  switch (code) {
    case KEY_LEFT: return 208;
    case KEY_RIGHT: return 207;
    case KEY_UP: return 210;
    case KEY_LEFTCTRL: case KEY_RIGHTCTRL: return 224;
    case KEY_LEFTSHIFT: case KEY_RIGHTSHIFT: return 225;
    case KEY_LEFTALT: case KEY_RIGHTALT: return 226;
    case KEY_HOME: return 227;
    case 88: return 228;        // F12
    case 59: return 230;        // F1
    case 60: return 231;        // F2
    case 61: return 232;        // F3
    case 62: return 229;        // F4
    case KEY_DOWN: return 209;
    case BTN_LEFT: return 255;
    case BTN_MIDDLE: return 254;
    case BTN_RIGHT: return 253;
  }
  if (code > 0 && code < 64) return (unsigned char) key_plain[code];
  return 0;
}

// A key or button went down (1), up (0) or repeated (2).
__attribute__((unused)) static void input_key(int code, int value) {
  if (code == KEY_LEFTSHIFT || code == KEY_RIGHTSHIFT) in_shift = value != 0;
  if (code == KEY_LEFTCTRL || code == KEY_RIGHTCTRL) in_ctrl = value != 0;
  if (code == KEY_RIGHTALT) in_altgr = value != 0;
  if (code == KEY_LEFTALT) in_alt = value != 0;
  if (in_alt && value == 1 && code >= 59 && code <= 62) { term_request(code - 59); return; }   // Alt+F1 to F4: a terminal (term.h)
  if (code > 0 && code < 128 && value != 2) {
    in_code_down[code] = value != 0;
    if (value) in_code_hit[code] = 1;
  }
  int k = key_sdl_code(code);
  if (k) {
    if (value == 1) { in_down[k] = 1; in_hit[k] = 1; if (k < 224) in_last_key = k; }
    if (value == 0) in_down[k] = 0;
  }
  if (code == KEY_LEFTSHIFT || code == KEY_RIGHTSHIFT || code == KEY_LEFTCTRL || code == KEY_RIGHTCTRL ||
      code == KEY_LEFTALT || code == KEY_RIGHTALT) return;
  if (!value) return;
  // Characters for the console, as a terminal sends them: arrows, Home, End,
  // PageUp, PageDown, Insert, Delete (CSI, with a modifier parameter 1 + shift
  // + 2 alt + 4 ctrl when one is held) and F1 to F4 (ESC O P to S).
  static const struct { int code; char final; char num; } special[] = {
    {KEY_UP, 'A', 0}, {KEY_DOWN, 'B', 0}, {KEY_RIGHT, 'C', 0}, {KEY_LEFT, 'D', 0},
    {KEY_HOME, 'H', 0}, {KEY_END, 'F', 0}, {KEY_PGUP, '~', 5}, {KEY_PGDN, '~', 6},
    {KEY_INS, '~', 2}, {KEY_DEL, '~', 3},
  };
  for (unsigned n = 0; n < sizeof special / sizeof special[0]; n++) {
    if (special[n].code != code) continue;
    int m = 1 + (in_shift ? 1 : 0) + (in_alt ? 2 : 0) + (in_ctrl ? 4 : 0);
    in_put_char(27); in_put_char('[');
    if (special[n].num) in_put_char('0' + special[n].num);
    if (m > 1) {
      if (!special[n].num) in_put_char('1');
      in_put_char(';'); in_put_char('0' + m);
    }
    in_put_char(special[n].final);
    return;
  }
  if (code >= 59 && code <= 62) { in_put_char(27); in_put_char('O'); in_put_char('P' + code - 59); return; }
  if (k >= 224) return;        // F12, not a character
  if (in_azerty) {
    const char *f = code == KEY_102ND ? (in_shift ? ">" : "<") :
                    code > 0 && code < 64 ?
                    (in_altgr ? fr_altgr[code] : in_shift ? fr_shift[code] : fr_plain[code]) : 0;
    if (in_dead && code == 57 && !in_ctrl && !in_alt) {          // dead key then space: the accent alone
      in_put_utf8(fr_dead_alone[in_dead - 1]);
      in_dead = 0;
      return;
    }
    if (f && code == 26 && !in_altgr && !in_ctrl && !in_alt) {   // the dead key ^ (diaeresis with shift)
      if (in_dead) in_put_utf8(fr_dead_alone[in_dead - 1]);      // twice: the accent itself
      in_dead = in_shift ? 2 : 1;
      return;
    }
    if (f && in_dead) {
      int d = in_dead;
      in_dead = 0;
      const char *out = 0;
      if (f[1] == 0 && !in_ctrl && !in_alt)
        for (unsigned i = 0; i < sizeof fr_dead / sizeof fr_dead[0]; i++)
          if (fr_dead[i].d == d && fr_dead[i].base == f[0]) out = fr_dead[i].out;
      if (out) { in_put_utf8(out); return; }
      in_put_utf8(fr_dead_alone[d - 1]);                         // no such accented letter: both, as typed
    }
    if (f) {
      if (in_ctrl && f[1] == 0 && (f[0] | 32) >= 'a' && (f[0] | 32) <= 'z') in_put_char((f[0] | 32) - 'a' + 1);
      else {
        if (in_alt) in_put_char(27);
        while (*f) { in_put_text((unsigned char) *f); in_put_char((unsigned char) *f++); }
      }
      return;
    }
  }
  if (code <= 0 || code >= 64) return;
  int c = (unsigned char) (in_shift ? key_shift[code] : key_plain[code]);
  if (!c) return;
  if (in_ctrl && ((c | 32) >= 'a' && (c | 32) <= 'z')) c = (c | 32) - 'a' + 1;
  if (!in_ctrl && !in_alt) in_put_text(c);
  if (in_alt) in_put_char(27);                // Alt+key: ESC then the key
  if (c == 8) c = 127;                        // what a terminal sends for Backspace
  in_put_char(c);
}

// Absolute position, 0..32767 on each axis of the whole screen.
__attribute__((unused)) static void input_abs(int x_or_y, int64_t v) {
  in_mouse_seen = 1;
  int z = fb_zoom ? fb_zoom : 1;
  if (x_or_y == 0) { in_mouse_rx = fb_w ? v * fb_w * z / 32768 : 0; in_mouse_x = in_mouse_rx / z; }
  else { in_mouse_ry = fb_h ? v * fb_h * z / 32768 : 0; in_mouse_y = in_mouse_ry / z; }
}

// Relative motion (a mouse), in screen pixels, kept on the screen. in_rel_gain (percent,
// MOUSE-SPEED! on the Pi) scales it; the EFI applies its own gain before and keeps 100.
static int in_rel_gain = 100;
static int64_t in_rel_acc[2];
__attribute__((unused)) static void input_rel(int x_or_y, int64_t d) {
  in_mouse_seen = 1;
  in_rel_acc[x_or_y & 1] += d * in_rel_gain;    // in 1/100 pixel, the rest kept for the next move
  d = in_rel_acc[x_or_y & 1] / 100;
  in_rel_acc[x_or_y & 1] -= d * 100;
  int z = fb_zoom ? fb_zoom : 1;
  int64_t *r = x_or_y == 0 ? &in_mouse_rx : &in_mouse_ry;
  int64_t *p = x_or_y == 0 ? &in_mouse_x : &in_mouse_y;
  int64_t lim = (x_or_y == 0 ? fb_w : fb_h) * z;
  *r += d;
  if (*r < 0) *r = 0;
  if (lim && *r >= lim) *r = lim - 1;
  *p = *r / z;
}

__attribute__((unused)) static void input_wheel(int64_t d) { in_wheel_acc += d; }

// ---- virtio-input on QEMU virt (-device virtio-keyboard-device,
// virtio-tablet-device or virtio-mouse-device): events of 8 bytes, in the
// format of Linux evdev, on queue 0. ----
#ifdef RPI_BOARD_VIRT
# define VIN_MAX 4
# define VIN_BUFS 64
struct vin_event { uint16_t type, code; int32_t value; };
static struct { struct virtq q; volatile struct vin_event *ev; } vin[VIN_MAX];
static int vin_count;

static void vin_init(void) {
  for (int n = 0; n < VIN_MAX; n++) {
    uint64_t b = virtio_find(18, n);
    if (!b) break;
    if (virtio_begin(b)) continue;
    struct virtq *q = &vin[vin_count].q;
    if (virtq_init(q, b, 0, VIN_BUFS)) continue;
    volatile struct vin_event *ev = (volatile struct vin_event *) vio_alloc(q->num * sizeof *ev);
    if (!ev) continue;
    vin[vin_count].ev = ev;
    for (uint32_t i = 0; i < q->num; i++) {
      q->desc[i].addr = (uint64_t) &ev[i];
      q->desc[i].len = sizeof *ev;
      q->desc[i].flags = VQ_WRITE;
      q->desc[i].next = 0;
      virtq_offer(q, (uint16_t) i);
    }
    virtio_ready(b);
    virtq_notify(q);
    vin_count++;
  }
}

static void vin_poll(void) {
  for (int n = 0; n < vin_count; n++) {
    struct virtq *q = &vin[n].q;
    int id, any = 0;
    while ((id = virtq_take(q, 0)) >= 0) {
      volatile struct vin_event *e = &vin[n].ev[id];
      switch (e->type) {
        case 1: input_key(e->code, e->value); break;                // EV_KEY
        case 2:                                                     // EV_REL
          if (e->code <= 1) input_rel(e->code, e->value);
          else if (e->code == 8) input_wheel(e->value);             // REL_WHEEL
          break;
        case 3: if (e->code <= 1) input_abs(e->code, e->value); break;  // EV_ABS
      }
      virtq_offer(q, (uint16_t) id);
      any = 1;
    }
    if (any) virtq_notify(q);
  }
}
#endif

static void usb_poll(void);
static void usb_init(void);

static void input_init(void) {
#ifdef RPI_BOARD_VIRT
  vin_init();
#endif
  usb_init();
}

static void input_poll(void) {
#ifdef RPI_BOARD_VIRT
  vin_poll();
#endif
  usb_poll();
}

// events: the keys held or pressed since the last call, the wheel since.
// The characters typed meanwhile were game keys, not console input: dropped.
static void input_snapshot(void) {
  if (!TERM_FOCUSED()) return;        // the keyboard is the focused terminal's
  input_poll();
  in_chars_tail = in_chars_head;
  for (int k = 0; k < 256; k++) { in_snap[k] = in_down[k] | in_hit[k]; in_hit[k] = 0; }
  for (int k = 0; k < 128; k++) { in_code_snap[k] = in_code_down[k] | in_code_hit[k]; in_code_hit[k] = 0; }
  in_wheel = in_wheel_acc; in_wheel_acc = 0;
}

static cell_t input_last_key(void) { if (!TERM_FOCUSED()) return 0; int k = in_last_key; in_last_key = 0; return k; }
// scan?: a key by its place, whatever the layout. SDL's scancodes are the USB
// usages; here the ones of the main block, as Linux key codes.
__attribute__((unused)) static cell_t input_scan(cell_t scancode) {
  static const uint8_t codes[53] = {            // scancodes 4 (A) to 56 (/)
    30, 48, 46, 32, 18, 33, 34, 35, 23, 36, 37, 38, 50, 49, 24, 25, 16, 19, 31, 20, 22, 47, 17, 45, 21, 44,
    2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 28, 1, 14, 15, 57, 12, 13, 26, 27, 43, 43, 39, 40, 41, 51, 52, 53};
  if (scancode < 4 || scancode > 56) return 0;
  return TERM_FOCUSED() && in_code_snap[codes[scancode - 4]] ? -1 : 0;
}

static cell_t input_down(cell_t k) { return TERM_FOCUSED() && in_snap[k & 255] ? -1 : 0; }

// Copyright 2026 Luginfo10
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

// USB keyboard and mouse on the Pi 3: the DWC2 host controller at
// PERIPHERAL_BASE + 0x980000, in buffer DMA mode (the only one QEMU's
// raspi3b emulates), no interrupts. At boot it powers the controller,
// resets the port, enumerates the device there and, through a hub, the
// devices behind it; it keeps the HID interfaces: boot keyboards, boot
// mice, and QEMU's usb-tablet (absolute). Then usb_poll() asks each one for
// its report, without waiting: a channel per device. Keys go to input.h
// as Linux key codes.
//
// A full or low speed device (most keyboards and mice) behind a high speed
// hub is reached by split transactions: the hub's "transaction translator"
// is asked to start the transfer, then asked for its result. That is how
// the USB ports of a Pi 3 B and B+ are wired.
//
// Tested under QEMU raspi3b (-device usb-kbd, usb-mouse, usb-tablet, with
// its full-speed hub). The split transactions were written blind (QEMU has
// no high speed hub) and work on a real Pi 3 B. The Pi 4's USB-A ports are on an xHCI controller
// (VL805), not handled. At boot, usb_report() says what was found.

#include <stdarg.h>

#ifdef RPI_BOARD_VIRT
static const char *usb_report(void) { return ""; }
#else

#ifdef RPI_BOARD_PI3
# define USB_BASE (PERIPHERAL_BASE + 0x980000UL)
#endif

#ifndef USB_BASE
static const char *usb_report(void) { return ""; }
static void usb_init(void) {}
static void usb_poll(void) {}
#else

#define UREG(off) (*(volatile uint32_t *) (USB_BASE + (off)))
#define HPRT_W1C ((1u << 1) | (1u << 2) | (1u << 3) | (1u << 5))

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

static uint32_t usb_bus(const void *p) { return (uint32_t) (uint64_t) p | 0xC0000000u; }

// ---- one transfer on a channel, waited for ----
enum { PID_DATA0 = 0, PID_DATA1 = 2, PID_SETUP = 3 };
enum { EP_CONTROL = 0, EP_INTERRUPT = 3 };

static uint32_t usb_hcchar(int addr, int ep, int in, int type, int mps, int low_speed) {
  return (uint32_t) (mps & 0x7FF) | ((uint32_t) (ep & 15) << 11) | ((uint32_t) (in ? 1 : 0) << 15) |
         ((uint32_t) (low_speed ? 1 : 0) << 17) | ((uint32_t) type << 18) | (1u << 20) |
         ((uint32_t) (addr & 127) << 22);
}

static void usb_start(int ch, uint32_t split, uint32_t hcchar, int pid, void *buf, int len, int mps) {
  int packets = len ? (len + mps - 1) / mps : 1;
  dcache_clean(buf, len ? (uint64_t) len : 1);
  UREG(0x504 + 0x20 * ch) = split;                        // HCSPLT: 0 without split
  UREG(0x508 + 0x20 * ch) = 0x7FF;                        // HCINT: clear
  UREG(0x514 + 0x20 * ch) = usb_bus(buf);                 // HCDMA
  UREG(0x510 + 0x20 * ch) = (uint32_t) len | ((uint32_t) packets << 19) | ((uint32_t) pid << 29);
  uint32_t odd = (UREG(0x408) & 1) ? 0 : (1u << 29);      // next frame's parity
  UREG(0x500 + 0x20 * ch) = hcchar | odd | (1u << 31);    // enable
}

// The channel's result once halted.
enum { USB_DONE = 0, USB_NAK = 1, USB_BUSY = 2, USB_NYET = 3, USB_ACK = 4, USB_TOGGLE = 5, USB_ERROR = -1 };
static uint32_t usb_last_error;                           // HCINT of the last failure
static uint32_t usb_hcint;                                // HCINT as the last wait ended
static char usb_phase = '-';                              // split phase: S start, C complete
static char usb_why[96];                                  // where the last control transfer failed

static int usb_status(int ch) {
  uint32_t i = UREG(0x508 + 0x20 * ch);
  if (!(i & 2)) return USB_BUSY;                          // not yet halted
  if (i & 1) return USB_DONE;                             // XferCompl
  if (i & 0x40) return USB_NYET;                          // split not finished
  if (i & 0x10) return USB_NAK;
  if (!(i & 0x78C) && (i & 0x20)) return USB_ACK;         // a start split accepted
  usb_last_error = i;
  if (i & 0x400) return USB_TOGGLE;                       // DataTglErr
  return USB_ERROR;                                       // STALL, errors
}

static int usb_wait(int ch) {
  uint64_t end = us_ticks() + 200000;
  for (;;) {
    int r = usb_status(ch);
    if (r != USB_BUSY) { usb_hcint = UREG(0x508 + 0x20 * ch); return r; }
    if (us_ticks() > end) {
      UREG(0x500 + 0x20 * ch) |= (1u << 30) | (1u << 31);   // disable
      usb_last_error = usb_hcint = UREG(0x508 + 0x20 * ch);
      return USB_ERROR;
    }
  }
}

// Bytes received in the last IN transfer of `len` asked.
static int usb_received(int ch, int len) { return len - (int) (UREG(0x510 + 0x20 * ch) & 0x7FFFF); }

enum { SPEED_HIGH = 0, SPEED_FULL = 1, SPEED_LOW = 2 };   // as HPRT says them
// tt_hub and tt_port: the high speed hub, and its port, that translate for a
// full or low speed device; tt_hub 0 when no split is needed.
struct usb_dev { int addr, mps0, speed, tt_hub, tt_port; };

static uint32_t usb_char(const struct usb_dev *d, int ep, int in, int type, int mps) {
  return usb_hcchar(d->addr, ep, in, type, mps, d->speed == SPEED_LOW);
}

static int usb_uframe(void) { return UREG(0x408) & 0x3FFF; }   // HFNUM: microframes at high speed

static void usb_next_uframe(void) {
  int f = usb_uframe();
  uint64_t end = us_ticks() + 300;
  while (usb_uframe() == f && us_ticks() < end) {}
}

// One split transaction (len <= mps): start split, then complete split.
// An interrupt one is timed in microframes and done in one call: the hub
// keeps its result only for a few of them.
static int usb_split(const struct usb_dev *d, int ch, uint32_t hcchar, int pid,
                     void *buf, int len, int mps, int periodic) {
  uint32_t split = (1u << 31) | (3u << 14) | ((uint32_t) d->tt_hub << 7) | (uint32_t) d->tt_port;
  if (periodic) {                       // not so late in a frame that it crosses its end
    uint64_t end = us_ticks() + 2000;
    while ((usb_uframe() & 7) >= 4 && (usb_uframe() & 7) <= 6 && us_ticks() < end) {}
  }
  usb_phase = 'S';
  usb_start(ch, split, hcchar, pid, buf, len, mps);
  int r = usb_wait(ch);
  // The start split is accepted if ACK is there, whatever else the core says.
  if (!(usb_hcint & 0x20)) return r == USB_NAK || r == USB_TOGGLE ? r : USB_ERROR;
  usb_phase = 'C';
  // The data of an OUT or SETUP went with the start split: nothing to send now.
  int clen = (hcchar & (1u << 15)) ? len : 0;
  uint64_t end = us_ticks() + (periodic ? 600 : 20000);
  int tries = 0;
  do {
    // periodic: two microframes after the start split, then one after another
    if (periodic ? tries == 0 : tries > 0) usb_next_uframe();
    usb_start(ch, split | (1u << 16), hcchar, pid, buf, clen, mps);  // CompSplt
    r = usb_wait(ch);
  } while (r == USB_NYET && ++tries < (periodic ? 3 : 1000) && us_ticks() < end);
  return r == USB_NYET ? (periodic ? USB_NAK : USB_ERROR) : r;
}

// A stage of a control transfer on channel 0, NAKs retried. `*got`: bytes
// moved. A split stage goes packet by packet.
static int usb_stage(struct usb_dev *d, int in, int pid, uint8_t *buf, int len, int *got) {
  uint32_t hcchar = usb_char(d, 0, in, EP_CONTROL, d->mps0);
  int r = USB_ERROR, done = 0, errors = 0, naks = 0;
  for (;;) {
    int n = len - done;
    if (d->tt_hub) {
      if (n > d->mps0) n = d->mps0;
      r = usb_split(d, 0, hcchar, pid, buf + done, n, d->mps0, 0);
    } else {
      usb_start(0, 0, hcchar, pid, buf + done, n, d->mps0);
      r = usb_wait(0);
    }
    if (r == USB_NAK && ++naks < 100) { delay_ms(1); continue; }
    if (r == USB_ERROR && d->tt_hub && ++errors < 3) { delay_ms(1); continue; }
    if (r != USB_DONE) break;
    int moved = in ? usb_received(0, n) : n;
    done += moved;
    if (!d->tt_hub || moved < d->mps0 || done >= len) break;
    pid = pid == PID_DATA1 ? PID_DATA0 : PID_DATA1;
    naks = 0;
  }
  if (got) *got = done;
  return r;
}

static void usb_failed(int request, int value, const char *stage, int r) {
  usb_last_error = usb_hcint;
  snprintf(usb_why, sizeof usb_why, "request %02x value %04x, %s stage, split %c, result %d, HCINT %x",
           request, value, stage, usb_phase, r, (unsigned) usb_hcint);
}

// A control transfer: setup, data (IN when the request type says so),
// status. Bytes moved, or -1.
static int usb_control(struct usb_dev *d, int rtype, int req, int value, int index,
                       void *data, int len) {
  static uint8_t setup[8] __attribute__((aligned(64)));
  static uint8_t buf[512] __attribute__((aligned(64)));
  int in = rtype & 0x80;
  setup[0] = (uint8_t) rtype; setup[1] = (uint8_t) req;
  setup[2] = (uint8_t) value; setup[3] = (uint8_t) (value >> 8);
  setup[4] = (uint8_t) index; setup[5] = (uint8_t) (index >> 8);
  setup[6] = (uint8_t) len; setup[7] = (uint8_t) (len >> 8);
  if (len > (int) sizeof buf) return -1;
  int got = 0, r;
  usb_phase = '-';
  if ((r = usb_stage(d, 0, PID_SETUP, setup, 8, 0))) { usb_failed(req, value, "setup", r); return -1; }
  if (len) {
    if (!in) memcpy(buf, data, len);
    if ((r = usb_stage(d, in, PID_DATA1, buf, len, &got))) { usb_failed(req, value, "data", r); return -1; }
    if (in) { dcache_clean(buf, len); memcpy(data, buf, got); }
  }
  if ((r = usb_stage(d, !in || !len, PID_DATA1, buf, 0, 0))) { usb_failed(req, value, "status", r); return -1; }
  return got;
}

// ---- the HID devices kept, each with its own channel ----
enum { HID_KEYBOARD, HID_MOUSE, HID_TABLET };
#define USB_MAX_HID 6
static struct usb_hid {
  struct usb_dev d;
  int kind, ep, mps, interval, toggle, busy;
  uint64_t next_us;
  uint8_t report[64] __attribute__((aligned(64)));
  uint8_t last[8];
  uint32_t reports, naks, errors;
} usb_hids[USB_MAX_HID];
static int usb_hid_count, usb_next_addr = 1;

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

static void hid_keyboard_report(struct usb_hid *h, const uint8_t *r) {
  static const int mods[8] = {KEY_LEFTCTRL, KEY_LEFTSHIFT, 56, 125, KEY_RIGHTCTRL, KEY_RIGHTSHIFT, 100, 126};
  uint8_t changed = r[0] ^ h->last[0];
  for (int b = 0; b < 8; b++) {
    if (changed & (1 << b)) input_key(mods[b], (r[0] >> b) & 1);
  }
  for (int i = 2; i < 8; i++) {          // released: in the old report, not the new
    int u = h->last[i], still = 0;
    for (int j = 2; j < 8; j++) still |= r[j] == u;
    if (u > 3 && !still && hid_to_linux(u)) input_key(hid_to_linux(u), 0);
  }
  for (int i = 2; i < 8; i++) {          // pressed: in the new, not the old
    int u = r[i], before = 0;
    for (int j = 2; j < 8; j++) before |= h->last[j] == u;
    if (u > 3 && !before && hid_to_linux(u)) input_key(hid_to_linux(u), 1);
  }
  memcpy(h->last, r, 8);
}

static void hid_buttons(struct usb_hid *h, int b) {
  static const int btn[3] = {BTN_LEFT, BTN_RIGHT, BTN_MIDDLE};
  for (int i = 0; i < 3; i++) {
    if ((b ^ h->last[0]) & (1 << i)) input_key(btn[i], (b >> i) & 1);
  }
  h->last[0] = (uint8_t) b;
}

static void hid_report(struct usb_hid *h, const uint8_t *r, int n) {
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

// ---- enumeration ----
static int usb_enumerate(struct usb_dev d, int depth);

// Hub class: power each port, reset the ones with a device, enumerate it.
static void usb_hub(struct usb_dev *hub, int depth) {
  uint8_t desc[16];
  if (usb_control(hub, 0xA0, 6, 0x2900, 0, desc, 8) < 3) {          // hub descriptor
    usb_say("  hub %d: no descriptor: %s\r\n", hub->addr, usb_why);
    return;
  }
  int ports = desc[2];
  for (int p = 1; p <= ports; p++) usb_control(hub, 0x23, 3, 8, p, 0, 0);   // SET_FEATURE PORT_POWER
  delay_ms(desc[5] * 2 + 200);                                              // power, then debounce
  for (int p = 1; p <= ports; p++) {
    uint8_t st[4];
    if (usb_control(hub, 0xA3, 0, 0, p, st, 4) != 4) {
      usb_say("  hub %d port %d: no status: %s\r\n", hub->addr, p, usb_why);
      continue;
    }
    if (!(st[0] & 1)) continue;                                                  // connected?
    if (usb_late()) return;
    usb_say("  hub %d port %d:\r\n", hub->addr, p);
    usb_control(hub, 0x23, 3, 4, p, 0, 0);                                    // PORT_RESET
    for (int t = 0; t < 50; t++) {
      delay_ms(10);
      if (usb_control(hub, 0xA3, 0, 0, p, st, 4) == 4 && !(st[0] & 0x10)) break;   // reset over
    }
    usb_control(hub, 0x23, 1, 20, p, 0, 0);                                   // clear C_PORT_RESET
    delay_ms(20);
    if (!(st[0] & 2)) {                                                       // enabled?
      usb_say("    not enabled\r\n");
      continue;
    }
    struct usb_dev child = {0, 8, SPEED_FULL, hub->tt_hub, hub->tt_port};
    if (st[1] & 2) child.speed = SPEED_LOW;                                   // port status bit 9
    if (st[1] & 4) child.speed = SPEED_HIGH;                                  // bit 10
    if (child.speed == SPEED_HIGH) child.tt_hub = child.tt_port = 0;
    else if (hub->speed == SPEED_HIGH) { child.tt_hub = hub->addr; child.tt_port = p; }
    usb_why[0] = 0;
    if (usb_enumerate(child, depth + 1))
      usb_say("    failed: %s\r\n", usb_why[0] ? usb_why : "short answer");
  }
}

// The device now at address 0: give it an address, read its configuration,
// keep its HID interfaces or walk it as a hub. 0: ok.
static int usb_enumerate(struct usb_dev d, int depth) {
  static const char *const speeds[3] = {"high", "full", "low"};
  uint8_t dev[18], cfg[256];
  if (depth > 3 || usb_next_addr > 127 || usb_late()) return -1;
  if (usb_control(&d, 0x80, 6, 0x0100, 0, dev, 8) < 8) return -1;    // device descriptor, start
  d.mps0 = dev[7] ? dev[7] : 8;
  int addr = usb_next_addr++;
  if (usb_control(&d, 0x00, 5, addr, 0, 0, 0) < 0) return -1;        // SET_ADDRESS
  delay_ms(10);
  d.addr = addr;
  if (usb_control(&d, 0x80, 6, 0x0100, 0, dev, 18) < 18) return -1;
  if (usb_control(&d, 0x80, 6, 0x0200, 0, cfg, 9) < 9) return -1;    // configuration
  int total = cfg[2] | (cfg[3] << 8);
  if (total > (int) sizeof cfg) total = sizeof cfg;
  if (usb_control(&d, 0x80, 6, 0x0200, 0, cfg, total) < total) return -1;
  if (usb_control(&d, 0x00, 9, cfg[5], 0, 0, 0) < 0) return -1;      // SET_CONFIGURATION
  usb_say("    device %d: %02x%02x:%02x%02x %s speed%s%s\r\n", addr, dev[9], dev[8], dev[11], dev[10],
          speeds[d.speed], d.tt_hub ? ", split" : "", dev[4] == 9 ? ", hub" : "");
  if (dev[4] == 9) { usb_hub(&d, depth); return 0; }
  int vendor = dev[8] | (dev[9] << 8);
  int iface = -1, iclass = 0, isub = 0, iproto = 0;
  for (int i = 0; i + 2 <= total && cfg[i] >= 2; i += cfg[i]) {
    if (cfg[i + 1] == 4) {                                           // interface
      iface = cfg[i + 2]; iclass = cfg[i + 5]; isub = cfg[i + 6]; iproto = cfg[i + 7];
    } else if (cfg[i + 1] == 5 && iclass == 3 && (cfg[i + 2] & 0x80) &&
               // boot keyboards and mice, and QEMU's tablet: the other interfaces of a
               // real keyboard (media keys...) have reports of their own
               ((isub == 1 && (iproto == 1 || iproto == 2)) || (isub == 0 && vendor == 0x0627)) &&
               (cfg[i + 3] & 3) == 3 && usb_hid_count < USB_MAX_HID) {   // interrupt IN endpoint
      struct usb_hid *h = &usb_hids[usb_hid_count];
      h->kind = isub == 1 && iproto == 1 ? HID_KEYBOARD : isub == 1 && iproto == 2 ? HID_MOUSE : HID_TABLET;
      if (isub == 1) usb_control(&d, 0x21, 0x0B, 0, iface, 0, 0);    // SET_PROTOCOL boot
      usb_control(&d, 0x21, 0x0A, 0, iface, 0, 0);                    // SET_IDLE: only changes
      h->d = d;
      h->ep = cfg[i + 2] & 15;
      h->mps = (cfg[i + 4] | (cfg[i + 5] << 8)) & 0x7FF;
      if (h->mps > (int) sizeof h->report) h->mps = sizeof h->report;
      h->interval = cfg[i + 6] ? cfg[i + 6] : 10;
      usb_hid_count++;
      usb_say("      %s on endpoint %d\r\n",
              h->kind == HID_KEYBOARD ? "keyboard" : h->kind == HID_MOUSE ? "mouse" : "tablet", h->ep);
      iclass = 0;                                                     // one endpoint per interface
    }
  }
  return 0;
}

static void usb_counts(char *text, size_t size);

static void usb_init(void) {
  static volatile uint32_t m[8] __attribute__((aligned(16)));
  m[0] = 8 * 4; m[1] = 0;
  m[2] = 0x28001; m[3] = 8; m[4] = 0; m[5] = 3; m[6] = 3;   // power on device 3 (USB), wait
  m[7] = 0;
  usb_deadline = us_ticks() + 15000000;
  usb_show("usb: power\r\n");
  mbox_call(m);
  usb_show("usb: reset\r\n");
  if ((UREG(0x040) & 0xFFFFF000u) != 0x4F542000u) {         // GSNPSID: "OT2"
    usb_say("usb: no controller\r\n");
    return;
  }
  UREG(0x008) = 0;                                          // GAHBCFG: no interrupts, no DMA yet
  for (int t = 0; t < 1000 && !(UREG(0x010) & (1u << 31)); t++) delay_ms(1);   // GRSTCTL: AHB idle
  UREG(0x010) = 1;                                          // core soft reset
  for (int t = 0; t < 1000 && (UREG(0x010) & 1); t++) delay_ms(1);
  delay_ms(100);
  UREG(0x00C) = (UREG(0x00C) & ~(1u << 30)) | (1u << 29);   // GUSBCFG: force host mode
  delay_ms(50);
  UREG(0x400) = 0;                                          // HCFG: 30/60 MHz UTMI+ PHY clock
  UREG(0x024) = 1024;                                       // receive FIFO, words
  UREG(0x028) = (1024u << 16) | 1024;                       // non-periodic TX FIFO
  UREG(0x100) = (1024u << 16) | 2048;                       // periodic TX FIFO
  UREG(0x010) = (0x10u << 6) | (1u << 5);                   // flush all TX FIFOs
  for (int t = 0; t < 100 && (UREG(0x010) & (1u << 5)); t++) delay_ms(1);
  UREG(0x010) = 1u << 4;                                    // flush RX FIFO
  for (int t = 0; t < 100 && (UREG(0x010) & (1u << 4)); t++) delay_ms(1);
  UREG(0x008) = 1u << 5;                                    // GAHBCFG: DMA
  uint32_t p = UREG(0x440) & ~HPRT_W1C;
  UREG(0x440) = p | (1u << 12);                             // HPRT: port power
  delay_ms(100);
  if (!(UREG(0x440) & 1)) {                                 // nothing connected
    usb_say("usb: nothing connected\r\n");
    return;
  }
  usb_show("usb: root port\r\n");
  p = UREG(0x440) & ~HPRT_W1C;
  UREG(0x440) = p | (1u << 8);                              // port reset
  delay_ms(60);
  UREG(0x440) = p & ~(1u << 8);
  delay_ms(20);
  uint32_t hprt = UREG(0x440);
  UREG(0x440) = (hprt & ~HPRT_W1C) | (hprt & ((1u << 1) | (1u << 3) | (1u << 5)));  // ack changes
  struct usb_dev root = {0, 8, (hprt >> 17) & 3, 0, 0};
  usb_say("usb:\r\n");
  if (usb_enumerate(root, 0)) usb_say("    failed: %s\r\n", usb_why[0] ? usb_why : "short answer");
  uint64_t end = us_ticks() + 300000;     // a few polls, for the report
  while (us_ticks() < end) usb_poll();
  static char counts[6 * 96];
  usb_counts(counts, sizeof counts);
  usb_show(counts);
}

// How the polls of each keyboard or mouse went so far.
static void usb_counts(char *text, size_t size) {
  size_t n = 0;
  text[0] = 0;
  for (int k = 0; k < usb_hid_count && n < size; k++) {
    struct usb_hid *h = &usb_hids[k];
    n += (size_t) snprintf(text + n, size - n, "  device %d: %u reports, %u naks, %u errors\r\n",
                           h->d.addr, (unsigned) h->reports, (unsigned) h->naks, (unsigned) h->errors);
  }
  if (usb_hid_count && usb_last_error && n < size)
    snprintf(text + n, size - n, "  last error: HCINT %x\r\n", (unsigned) usb_last_error);
}

// What was found at boot, and the counts of now.
static const char *usb_report(void) {
  static char text[sizeof usb_text + 6 * 96];
  int n = snprintf(text, sizeof text, "%s", usb_text);
  usb_counts(text + n, sizeof text - (size_t) n);
  return text;
}

// The end of an interrupt transfer on the channel of a HID device.
static void usb_polled(struct usb_hid *h, int ch, int r) {
  if (r == USB_DONE) {
    int got = usb_received(ch, h->mps);
    dcache_clean(h->report, h->mps);
    h->toggle ^= 1;
    h->reports++;
    if (got > 0) hid_report(h, h->report, got);
  } else if (r == USB_NAK) {
    h->naks++;                            // nothing new
  } else {
    if (r == USB_TOGGLE) h->toggle ^= 1;
    h->errors++;
  }
  int ms = h->interval;
  if (h->d.tt_hub && ms < 8) ms = 8;      // each split poll holds the core
  h->next_us = us_ticks() + (uint64_t) ms * 1000;
}

// Ask each HID device for a report, at its own pace. Without split, without
// waiting: a transfer is started on its channel and looked at on a later
// call. A split one is done at once, in less than 2 ms.
static void usb_poll(void) {
  uint64_t now = us_ticks();
  for (int n = 0; n < usb_hid_count; n++) {
    struct usb_hid *h = &usb_hids[n];
    int ch = 1 + n;
    if (h->busy) {
      int r = usb_status(ch);
      if (r == USB_BUSY) continue;
      h->busy = 0;
      usb_polled(h, ch, r);
    }
    if (!h->busy && now >= h->next_us) {
      uint32_t hcchar = usb_char(&h->d, h->ep, 1, EP_INTERRUPT, h->mps);
      int pid = h->toggle ? PID_DATA1 : PID_DATA0;
      if (h->d.tt_hub) {
        int len = h->mps;
        usb_polled(h, ch, usb_split(&h->d, ch, hcchar, pid, h->report, len, h->mps, 1));
      } else {
        usb_start(ch, 0, hcchar, pid, h->report, h->mps, h->mps);
        h->busy = 1;
      }
    }
  }
}

#endif  // USB_BASE
#endif  // RPI_BOARD_VIRT

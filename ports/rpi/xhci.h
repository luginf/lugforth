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

// USB keyboard and mouse through an xHCI controller (pcie.h finds it), polled,
// no interrupts. At boot it resets the controller, enumerates the devices on
// its ports and behind hubs, and keeps boot keyboards, boot mice and QEMU's
// tablet. Then usb_poll() reads the event ring: a report is waiting on each of
// them. Keys go to input.h as Linux key codes. No hot plug, no USB 3 devices
// behind a USB 3 hub.
//
// Everything the controller reads or writes is in a 2 MB block mapped without
// cache (main.c): the PCIe of the Pi 4 does not snoop the cache.
//
// Tested under QEMU virt (qemu-xhci, usb-kbd, usb-mouse, a full speed
// usb-hub). Not testable there: the transaction translator of a high speed
// hub (slow devices behind it), and the Pi 4 itself.

#include "ports/rpi/pcie.h"

// ---- memory for the controller ----
extern char __ram_end[];                // the uncached block starts here
#define XDMA_SIZE 0x200000UL
static uint8_t *xdma_next;

// A ring must not cross a 64 KB boundary, a context a page: each is aligned
// on a power of two not smaller than itself.
static void *xdma_alloc(size_t size, size_t align) {
  uint8_t *p = (uint8_t *) (((uint64_t) xdma_next + align - 1) & ~(uint64_t) (align - 1));
  if (p + size > (uint8_t *) __ram_end + XDMA_SIZE) return 0;
  xdma_next = p + size;
  volatile uint32_t *w = (volatile uint32_t *) p;
  for (size_t i = 0; i < (size + 3) / 4; i++) w[i] = 0;
  return p;
}

// ---- rings of 16 byte blocks (TRB) ----
struct xtrb { uint64_t param; uint32_t status, control; };
enum { TRB_NORMAL = 1, TRB_SETUP = 2, TRB_DATA = 3, TRB_STATUS = 4, TRB_LINK = 6,
       TRB_ENABLE_SLOT = 9, TRB_ADDRESS = 11, TRB_CONFIGURE = 12, TRB_EVALUATE = 13,
       TRB_RESET_EP = 14, TRB_SET_DEQUEUE = 16,
       TRB_EV_TRANSFER = 32, TRB_EV_COMMAND = 33 };
#define XRING 64
struct xring { volatile struct xtrb *trb; int at, cycle; };

static int xring_new(struct xring *r) {
  r->trb = (volatile struct xtrb *) xdma_alloc(XRING * 16, XRING * 16);
  r->at = 0; r->cycle = 1;
  return r->trb ? 0 : -1;
}

// Put a block on a ring; its address, which the event of its end names.
static uint64_t xring_put(struct xring *r, uint64_t param, uint32_t status, uint32_t control) {
  volatile struct xtrb *t = &r->trb[r->at];
  t->param = param; t->status = status;
  __asm__ volatile("dsb sy" ::: "memory");
  t->control = control | (uint32_t) r->cycle;
  uint64_t where = (uint64_t) t;
  if (++r->at == XRING - 1) {                    // the link back to the start
    volatile struct xtrb *l = &r->trb[r->at];
    l->param = (uint64_t) r->trb; l->status = 0;
    __asm__ volatile("dsb sy" ::: "memory");
    l->control = (TRB_LINK << 10) | 2 | (uint32_t) r->cycle;   // toggle cycle
    r->at = 0; r->cycle ^= 1;
  }
  __asm__ volatile("dsb sy" ::: "memory");
  return where;
}

// ---- the controller ----
static uint64_t xcap, xop, xrt, xdb;             // register blocks
static int xctx;                                 // bytes of a context: 32 or 64
static uint64_t *xdcbaa;
static struct xring xcmd;
static volatile struct xtrb *xevents;
static int xevent_at, xevent_cycle = 1;
static uint8_t *xinput, *xbuf;                   // input context, control data

#define XR(a) (*(volatile uint32_t *) (a))
static void xr64(uint64_t a, uint64_t v) { XR(a) = (uint32_t) v; XR(a + 4) = (uint32_t) (v >> 32); }
static void xdoorbell(int slot, int target) { __asm__ volatile("dsb sy" ::: "memory"); XR(xdb + 4 * slot) = (uint32_t) target; }

static int xwait(uint64_t reg, uint32_t mask, uint32_t want, int ms) {
  uint64_t end = us_ticks() + (uint64_t) ms * 1000;
  while ((XR(reg) & mask) != want) if (us_ticks() > end) return -1;
  return 0;
}

#define XMAX_SLOTS 16
#define XMAX_HID 6
struct xslot {
  int id, speed, root_port, depth, tt_slot, tt_port;
  uint32_t route;
  uint8_t *context;                              // the device context, written by the controller
  struct xring ep0;
  int entries;                                   // the highest endpoint configured
};
static struct xslot xslots[XMAX_SLOTS + 1];

static struct xhid {
  struct hid_state state;
  struct xslot *slot;
  int dci, mps, halted, failures, code;
  struct xring ring;
  uint8_t *report;
  uint32_t reports, errors;
} xhids[XMAX_HID];
static int xhid_count;
static uint32_t usb_last_code;

static void xhid_queue(struct xhid *h) {
  xring_put(&h->ring, (uint64_t) h->report, (uint32_t) h->mps, (TRB_NORMAL << 10) | (1 << 5) | (1 << 2));
  xdoorbell(h->slot->id, h->dci);
}

// The next event, taken off the ring. 0: none.
static int xevent_take(struct xtrb *e) {
  volatile struct xtrb *t = &xevents[xevent_at];
  uint32_t control = t->control;
  if ((int) (control & 1) != xevent_cycle) return 0;
  __asm__ volatile("dmb sy" ::: "memory");
  e->param = t->param; e->status = t->status; e->control = control;
  if (++xevent_at == XRING) { xevent_at = 0; xevent_cycle ^= 1; }
  xr64(xrt + 0x20 + 0x18, (uint64_t) &xevents[xevent_at] | 8);   // ERDP, and "handled"
  return 1;
}

// A transfer event of a keyboard or mouse: read it, ask for the next.
static int xhid_event(const struct xtrb *e) {
  int slot = e->control >> 24, dci = (e->control >> 16) & 31, code = e->status >> 24;
  for (int k = 0; k < xhid_count; k++) {
    struct xhid *h = &xhids[k];
    if (h->slot->id != slot || h->dci != dci) continue;
    if (code == 1 || code == 13) {               // success, short packet
      int got = h->mps - (int) (e->status & 0xFFFFFF);
      h->reports++;
      h->failures = 0;
      if (got > 0) hid_report(&h->state, h->report, got);
      xhid_queue(h);
    } else {
      h->errors++; h->code = code;
      h->halted = 1;                             // usb_poll starts it again
    }
    return 1;
  }
  return 0;
}

// Wait for the event of the command or transfer whose block is `trb` (or
// `also`, whose residue goes to *residue). The completion code, -1 on time out.
static int xwait_event(uint64_t trb, uint64_t also, uint32_t *residue, int *slot) {
  uint64_t end = us_ticks() + 500000;
  struct xtrb e;
  while (us_ticks() < end) {
    if (!xevent_take(&e)) continue;
    int type = (e.control >> 10) & 63, code = e.status >> 24;
    if (type == TRB_EV_TRANSFER && xhid_event(&e)) continue;
    if (type != TRB_EV_TRANSFER && type != TRB_EV_COMMAND) continue;
    if (also && e.param == also) {
      if (residue) *residue = e.status & 0xFFFFFF;
      if (code != 1 && code != 13) return code;
      continue;
    }
    if (e.param != trb) continue;
    if (slot) *slot = e.control >> 24;
    return code;
  }
  return -1;
}

static int xcommand(uint64_t param, uint32_t control, int *slot) {
  uint64_t t = xring_put(&xcmd, param, 0, control);
  xdoorbell(0, 0);
  int code = xwait_event(t, 0, 0, slot);
  if (code != 1) usb_last_code = (uint32_t) code;
  return code == 1 ? 0 : -1;
}

// ---- control transfers on endpoint 0 ----
static int xcontrol(struct xslot *s, int rtype, int req, int value, int index, void *data, int len) {
  int in = rtype & 0x80;
  if (len > 512) return -1;
  uint64_t setup = (uint64_t) (uint8_t) rtype | ((uint64_t) (uint8_t) req << 8) |
                   ((uint64_t) (value & 0xFFFF) << 16) | ((uint64_t) (index & 0xFFFF) << 32) |
                   ((uint64_t) len << 48);
  uint32_t trt = !len ? 0 : in ? 3 : 2;
  xring_put(&s->ep0, setup, 8, (TRB_SETUP << 10) | (1 << 6) | (trt << 16));
  uint64_t data_trb = 0;
  if (len) {
    if (!in) memcpy(xbuf, data, (size_t) len);
    data_trb = xring_put(&s->ep0, (uint64_t) xbuf, (uint32_t) len,
                         (TRB_DATA << 10) | (in ? 1u << 16 : 0) | (1 << 2));
  }
  uint64_t last = xring_put(&s->ep0, 0, 0, (TRB_STATUS << 10) | (1 << 5) | (len && in ? 0 : 1u << 16));
  xdoorbell(s->id, 1);
  uint32_t residue = 0;
  int code = xwait_event(last, data_trb, &residue, 0);
  if (code != 1) {
    usb_last_code = (uint32_t) code;
    if (code > 0) {                              // halted (a stall): start it again past the transfer
      xcommand(0, (TRB_RESET_EP << 10) | (1u << 16) | ((uint32_t) s->id << 24), 0);
      xcommand((uint64_t) &s->ep0.trb[s->ep0.at] | (uint64_t) s->ep0.cycle,
               (TRB_SET_DEQUEUE << 10) | (1u << 16) | ((uint32_t) s->id << 24), 0);
    }
    return -1;
  }
  int got = len - (int) residue;
  if (len && in) memcpy(data, xbuf, (size_t) got);
  return got;
}

// ---- contexts ----
static uint32_t *xin(int index) { return (uint32_t *) (xinput + index * xctx); }   // 0 control, 1 slot, 1 + dci

static void xin_clear(void) {
  volatile uint32_t *w = (volatile uint32_t *) xinput;
  for (int i = 0; i < 33 * xctx / 4; i++) w[i] = 0;
}

static void xin_slot(struct xslot *s, int hub_ports) {
  uint32_t *c = xin(1);
  c[0] = (s->route & 0xFFFFF) | ((uint32_t) s->speed << 20) | (hub_ports ? 1u << 26 : 0) |
         ((uint32_t) s->entries << 27);
  c[1] = ((uint32_t) s->root_port << 16) | ((uint32_t) hub_ports << 24);
  c[2] = (uint32_t) s->tt_slot | ((uint32_t) s->tt_port << 8);
  c[3] = 0;
}

static void xin_endpoint(int dci, int type, int mps, int interval, struct xring *ring) {
  uint32_t *c = xin(1 + dci);
  c[0] = (uint32_t) interval << 16;
  c[1] = (3u << 1) | ((uint32_t) type << 3) | ((uint32_t) mps << 16);
  uint64_t at = (uint64_t) &ring->trb[ring->at] | (uint64_t) ring->cycle;
  c[2] = (uint32_t) at; c[3] = (uint32_t) (at >> 32);
  c[4] = (uint32_t) mps | (type == 4 ? 0 : (uint32_t) mps << 16);   // average length, max payload
}

// ---- enumeration ----
// Speeds as the port registers number them.
enum { XFULL = 1, XLOW = 2, XHIGH = 3, XSUPER = 4 };
static const char *const xspeeds[8] = {"?", "full", "low", "high", "super", "super+", "?", "?"};

static void xenumerate(int speed, int root_port, uint32_t route, int depth, int tt_slot, int tt_port);

static void xhub(struct xslot *s) {
  uint8_t desc[16];
  if (xcontrol(s, 0xA0, 6, 0x2900, 0, desc, 8) < 3) {
    usb_say("  hub %d: no descriptor, code %u\r\n", s->id, (unsigned) usb_last_code);
    return;
  }
  int ports = desc[2];
  // Tell the controller it is a hub: its slot context.
  xin_clear();
  xin(0)[1] = 1;
  xin_slot(s, ports);
  if (s->speed == XHIGH) xin(1)[2] |= (uint32_t) ((desc[3] >> 5) & 3) << 16;   // TT think time
  if (xcommand((uint64_t) xinput, (TRB_CONFIGURE << 10) | ((uint32_t) s->id << 24), 0))
    usb_say("  hub %d: not configured as a hub, code %u\r\n", s->id, (unsigned) usb_last_code);
  for (int p = 1; p <= ports; p++) xcontrol(s, 0x23, 3, 8, p, 0, 0);    // PORT_POWER
  delay_ms(desc[5] * 2 + 200);
  for (int p = 1; p <= ports && p <= 15; p++) {
    uint8_t st[4];
    if (usb_late()) return;
    if (xcontrol(s, 0xA3, 0, 0, p, st, 4) != 4) {
      usb_say("  hub %d port %d: no status, code %u\r\n", s->id, p, (unsigned) usb_last_code);
      continue;
    }
    if (!(st[0] & 1)) continue;
    usb_say("  hub %d port %d:\r\n", s->id, p);
    xcontrol(s, 0x23, 3, 4, p, 0, 0);                                    // PORT_RESET
    for (int t = 0; t < 50; t++) {
      delay_ms(10);
      if (xcontrol(s, 0xA3, 0, 0, p, st, 4) == 4 && !(st[0] & 0x10)) break;
    }
    xcontrol(s, 0x23, 1, 20, p, 0, 0);                                   // clear C_PORT_RESET
    delay_ms(20);
    if (!(st[0] & 2)) { usb_say("    not enabled\r\n"); continue; }
    int speed = st[1] & 2 ? XLOW : st[1] & 4 ? XHIGH : XFULL;
    int tt_slot = s->tt_slot, tt_port = s->tt_port;
    if (speed == XHIGH) tt_slot = tt_port = 0;
    else if (s->speed == XHIGH) { tt_slot = s->id; tt_port = p; }
    xenumerate(speed, s->root_port, s->route | ((uint32_t) p << (4 * s->depth)), s->depth + 1, tt_slot, tt_port);
  }
}

static void xenumerate(int speed, int root_port, uint32_t route, int depth, int tt_slot, int tt_port) {
  uint8_t dev[18], cfg[256];
  if (depth > 5 || usb_late()) return;
  int id = 0;
  if (xcommand(0, TRB_ENABLE_SLOT << 10, &id) || id < 1 || id > XMAX_SLOTS) {
    usb_say("    no slot, code %u\r\n", (unsigned) usb_last_code);
    return;
  }
  struct xslot *s = &xslots[id];
  *s = (struct xslot) { .id = id, .speed = speed, .root_port = root_port, .depth = depth,
                        .tt_slot = tt_slot, .tt_port = tt_port, .route = route, .entries = 1 };
  s->context = (uint8_t *) xdma_alloc((size_t) 32 * xctx, 2048);
  if (!s->context || xring_new(&s->ep0)) { usb_say("    no memory\r\n"); return; }
  xdcbaa[id] = (uint64_t) s->context;
  int mps0 = speed == XHIGH ? 64 : speed >= XSUPER ? 512 : 8;
  xin_clear();
  xin(0)[1] = 3;                                 // the slot and endpoint 0
  xin_slot(s, 0);
  xin_endpoint(1, 4, mps0, 0, &s->ep0);
  if (xcommand((uint64_t) xinput, (TRB_ADDRESS << 10) | ((uint32_t) id << 24), 0)) {
    usb_say("    no address, code %u\r\n", (unsigned) usb_last_code);
    return;
  }
  delay_ms(10);
  if (xcontrol(s, 0x80, 6, 0x0100, 0, dev, 8) < 8) {
    usb_say("    no descriptor, code %u\r\n", (unsigned) usb_last_code);
    return;
  }
  int real = speed >= XSUPER ? 1 << dev[7] : dev[7];
  if (real && real != mps0) {                    // a full speed device may say 16, 32 or 64
    xin_clear();
    xin(0)[1] = 2;
    xin_endpoint(1, 4, real, 0, &s->ep0);
    xcommand((uint64_t) xinput, (TRB_EVALUATE << 10) | ((uint32_t) id << 24), 0);
  }
  if (xcontrol(s, 0x80, 6, 0x0100, 0, dev, 18) < 18 || xcontrol(s, 0x80, 6, 0x0200, 0, cfg, 9) < 9) {
    usb_say("    short answer, code %u\r\n", (unsigned) usb_last_code);
    return;
  }
  int total = cfg[2] | (cfg[3] << 8);
  if (total > (int) sizeof cfg) total = sizeof cfg;
  if (xcontrol(s, 0x80, 6, 0x0200, 0, cfg, total) < total) {
    usb_say("    no configuration, code %u\r\n", (unsigned) usb_last_code);
    return;
  }
  int vendor = dev[8] | (dev[9] << 8);
  usb_say("    device %d: %02x%02x:%02x%02x %s speed%s%s\r\n", id, dev[9], dev[8], dev[11], dev[10],
          xspeeds[speed & 7], tt_slot ? ", behind a translator" : "", dev[4] == 9 ? ", hub" : "");
  if (dev[4] == 9) {
    xcontrol(s, 0x00, 9, cfg[5], 0, 0, 0);       // SET_CONFIGURATION
    if (speed < XSUPER) xhub(s);
    return;
  }
  // The interfaces to keep: an interrupt IN endpoint of a boot keyboard or
  // mouse, or of QEMU's tablet.
  int iface = -1, iclass = 0, isub = 0, iproto = 0, first = xhid_count, boot[XMAX_HID];
  int interval[XMAX_HID];
  for (int i = 0; i + 2 <= total && cfg[i] >= 2; i += cfg[i]) {
    if (cfg[i + 1] == 4) {
      iface = cfg[i + 2]; iclass = cfg[i + 5]; isub = cfg[i + 6]; iproto = cfg[i + 7];
    } else if (cfg[i + 1] == 5 && iclass == 3 && (cfg[i + 2] & 0x80) && (cfg[i + 3] & 3) == 3 &&
               ((isub == 1 && (iproto == 1 || iproto == 2)) || (isub == 0 && vendor == 0x0627)) &&
               xhid_count < XMAX_HID) {
      struct xhid *h = &xhids[xhid_count];
      h->state.kind = isub == 1 && iproto == 1 ? HID_KEYBOARD : isub == 1 && iproto == 2 ? HID_MOUSE : HID_TABLET;
      h->slot = s;
      h->dci = 2 * (cfg[i + 2] & 15) + 1;
      h->mps = (cfg[i + 4] | (cfg[i + 5] << 8)) & 0x7FF;
      if (h->mps > 64) h->mps = 64;
      h->report = (uint8_t *) xdma_alloc(64, 64);
      if (!h->report || xring_new(&h->ring)) break;
      boot[xhid_count - first] = isub == 1 ? iface : -1;
      // The interval, as a power of two of 125 us: the descriptor says it so
      // at high speed, in milliseconds below.
      int b = cfg[i + 6] ? cfg[i + 6] : 10, n = 0;
      if (speed >= XHIGH) n = b - 1;
      else { while ((2 << n) <= b * 8) n++; if (n < 3) n = 3; if (n > 10) n = 10; }
      interval[xhid_count - first] = n;
      xhid_count++;
      usb_say("      %s on endpoint %d\r\n", h->state.kind == HID_KEYBOARD ? "keyboard"
              : h->state.kind == HID_MOUSE ? "mouse" : "tablet", cfg[i + 2] & 15);
      iclass = 0;
    }
  }
  if (xhid_count > first) {
    xin_clear();
    xin(0)[1] = 1;
    for (int k = first; k < xhid_count; k++) {
      xin(0)[1] |= 1u << xhids[k].dci;
      if (xhids[k].dci > s->entries) s->entries = xhids[k].dci;
      xin_endpoint(xhids[k].dci, 7, xhids[k].mps, interval[k - first], &xhids[k].ring);
    }
    xin_slot(s, 0);
    if (xcommand((uint64_t) xinput, (TRB_CONFIGURE << 10) | ((uint32_t) id << 24), 0)) {
      usb_say("      endpoints refused, code %u\r\n", (unsigned) usb_last_code);
      xhid_count = first;
      return;
    }
  }
  xcontrol(s, 0x00, 9, cfg[5], 0, 0, 0);         // SET_CONFIGURATION
  for (int k = first; k < xhid_count; k++) {
    if (boot[k - first] >= 0) {
      xcontrol(s, 0x21, 0x0B, 0, boot[k - first], 0, 0);    // SET_PROTOCOL boot
      xcontrol(s, 0x21, 0x0A, 0, boot[k - first], 0, 0);    // SET_IDLE: only changes
    }
    xhid_queue(&xhids[k]);
  }
}

// ---- start ----
static int xreset(uint64_t base) {
  xcap = base;
  uint32_t first = XR(xcap);
  xop = xcap + (first & 0xFF);
  uint32_t p1 = XR(xcap + 0x04), p2 = XR(xcap + 0x08), cp = XR(xcap + 0x10);
  xdb = xcap + (XR(xcap + 0x14) & ~3u);
  xrt = xcap + (XR(xcap + 0x18) & ~31u);
  xctx = cp & 4 ? 64 : 32;
  usb_say("xhci: version %x, params %x %x, %d byte contexts\r\n",
          (unsigned) (first >> 16), (unsigned) p1, (unsigned) p2, xctx);
  if (first == 0xFFFFFFFFu || !(first & 0xFF)) return -1;
  if (xwait(xop + 4, 1 << 11, 0, 1000)) { usb_say("xhci: not ready\r\n"); return -1; }
  XR(xop) &= ~1u;                                              // stop
  if (xwait(xop + 4, 1, 1, 100)) { usb_say("xhci: does not stop\r\n"); return -1; }
  XR(xop) = 2;                                                 // reset
  delay_ms(1);
  if (xwait(xop, 2, 0, 1000) || xwait(xop + 4, 1 << 11, 0, 1000)) { usb_say("xhci: reset not over\r\n"); return -1; }
  usb_say("xhci: reset, status %x\r\n", (unsigned) XR(xop + 4));

  xdma_next = (uint8_t *) __ram_end;
  int slots = p1 & 0xFF;
  if (slots > XMAX_SLOTS) slots = XMAX_SLOTS;
  XR(xop + 0x38) = (uint32_t) slots;                           // CONFIG
  xdcbaa = (uint64_t *) xdma_alloc((XMAX_SLOTS + 1) * 8, 256);
  // Memory the controller asks for itself (scratchpads), in whole pages.
  int pages = (int) (((p2 >> 21) & 31) << 5 | (p2 >> 27));
  uint64_t *scratch = (uint64_t *) xdma_alloc((size_t) (pages ? pages : 1) * 8, 4096);
  if (!xdcbaa || !scratch) return -1;
  for (int i = 0; i < pages; i++) {
    void *page = xdma_alloc(4096, 4096);
    if (!page) { usb_say("xhci: %d pages asked, not enough memory\r\n", pages); return -1; }
    scratch[i] = (uint64_t) page;
  }
  xdcbaa[0] = pages ? (uint64_t) scratch : 0;
  xr64(xop + 0x30, (uint64_t) xdcbaa);

  if (xring_new(&xcmd)) return -1;
  xr64(xop + 0x18, (uint64_t) xcmd.trb | 1);                   // CRCR
  xevents = (volatile struct xtrb *) xdma_alloc(XRING * 16, XRING * 16);
  uint64_t *erst = (uint64_t *) xdma_alloc(16, 64);
  xinput = (uint8_t *) xdma_alloc(33 * 64, 4096);
  xbuf = (uint8_t *) xdma_alloc(512, 64);
  if (!xevents || !erst || !xinput || !xbuf) return -1;
  erst[0] = (uint64_t) xevents; erst[1] = XRING;
  XR(xrt + 0x20 + 0x08) = 1;                                   // one segment
  xr64(xrt + 0x20 + 0x18, (uint64_t) xevents);
  xr64(xrt + 0x20 + 0x10, (uint64_t) erst);
  XR(xop) |= 1;                                                // run
  if (xwait(xop + 4, 1, 0, 100)) { usb_say("xhci: does not start\r\n"); return -1; }
  return 0;
}

// PORTSC: the bits a write must not set by accident (they clear by writing 1).
#define XPORT_KEEP(v) ((v) & ~((1u << 1) | (0x7Fu << 17)))

static void xroot_ports(void) {
  int ports = XR(xcap + 0x04) >> 24;
  for (int p = 1; p <= ports; p++) {
    uint64_t r = xop + 0x400 + 0x10 * (p - 1);
    if (!(XR(r) & (1u << 9))) XR(r) = XPORT_KEEP(XR(r)) | (1u << 9);     // power
  }
  delay_ms(300);
  for (int p = 1; p <= ports; p++) {
    uint64_t r = xop + 0x400 + 0x10 * (p - 1);
    uint32_t v = XR(r);
    if (!(v & 1) || usb_late()) continue;        // nothing there
    if (!(v & 2)) {                              // USB 2: a reset enables the port
      XR(r) = XPORT_KEEP(v) | (1u << 4);
      xwait(r, 1u << 21, 1u << 21, 500);
      XR(r) = XPORT_KEEP(XR(r)) | (1u << 21);
      delay_ms(20);
      v = XR(r);
    }
    usb_say("xhci port %d: status %x\r\n", p, (unsigned) v);
    if (v & 2) xenumerate((v >> 10) & 15, p, 0, 0, 0, 0);
  }
}

static void usb_counts(char *text, size_t size) {
  size_t n = 0;
  text[0] = 0;
  for (int k = 0; k < xhid_count && n < size; k++) {
    struct xhid *h = &xhids[k];
    n += (size_t) snprintf(text + n, size - n, "  device %d: %u reports, %u errors, last code %d\r\n",
                           h->slot->id, (unsigned) h->reports, (unsigned) h->errors, h->code);
  }
}

static const char *usb_report(void) {
  static char text[sizeof usb_text + 6 * 96];
  int n = snprintf(text, sizeof text, "%s", usb_text);
  usb_counts(text + n, sizeof text - (size_t) n);
  return text;
}

// A transfer error halts the endpoint: reset it, move past the block, ask
// again; given up after 10 failures in a row. (Written blind: QEMU makes none.)
static void xhid_recover(struct xhid *h) {
  h->halted = 0;
  if (++h->failures > 10) return;
  uint32_t where = ((uint32_t) h->dci << 16) | ((uint32_t) h->slot->id << 24);
  xcommand(0, (TRB_RESET_EP << 10) | where, 0);
  xcommand((uint64_t) &h->ring.trb[h->ring.at] | (uint64_t) h->ring.cycle,
           (TRB_SET_DEQUEUE << 10) | where, 0);
  xhid_queue(h);
}

static void usb_poll(void) {
  if (!xhid_count) return;
  struct xtrb e;
  while (xevent_take(&e)) {
    if (((e.control >> 10) & 63) == TRB_EV_TRANSFER) xhid_event(&e);
  }
  for (int k = 0; k < xhid_count; k++)
    if (xhids[k].halted) xhid_recover(&xhids[k]);
  hid_repeat();
}

static void usb_init(void) {
  usb_deadline = us_ticks() + 15000000;
  uint64_t base = pcie_find_xhci();
  if (!base) {
#if defined(RPI_BOARD_PI4)
    usb_say("usb: no xHCI controller\r\n");
#endif
    return;                                      // virt without a controller: say nothing
  }
  if (xreset(base)) return;
  xroot_ports();
  static char counts[6 * 96];
  usb_counts(counts, sizeof counts);
  usb_show(counts);
}

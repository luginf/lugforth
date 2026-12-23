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

// Just enough PCIe to reach an xHCI controller, without interrupts: bring up
// the root complex (the Pi 4), walk the bus, open the bridges on the way and
// give the controller's registers an address. pcie_find_xhci() returns the
// address the CPU reads them at, or 0.
//
// - QEMU virt: a generic ECAM, tested (with and without a pcie-root-port).
// - Pi 4 (BCM2711): the root complex at 0xFD500000, the VL805 of the USB-A
//   ports behind it. WRITTEN WITHOUT A BOARD, from the register facts of the
//   Linux and U-Boot drivers (no code of theirs).

#if defined(RPI_BOARD_VIRT)
# define PCIE_ECAM 0x4010000000UL       // QEMU virt, from its device tree
# define PCIE_BUS_ADDR 0x10000000UL     // the 32-bit memory window, as PCI sees it
# define PCIE_CPU_ADDR 0x10000000UL     // and as the CPU does
#else
# define PCIE_RC 0xFD500000UL
# define PCIE_BUS_ADDR 0xF8000000UL
# define PCIE_CPU_ADDR 0x600000000UL
# define PREG(off) (*(volatile uint32_t *) (PCIE_RC + (off)))
#endif

// Configuration space, 32 bits at a time; 0 when there is nothing to read.
static volatile uint32_t *pcie_config(int bus, int dev, int fn, int off) {
#if defined(RPI_BOARD_VIRT)
  return (volatile uint32_t *) (PCIE_ECAM + (((uint64_t) bus << 20) | (dev << 15) | (fn << 12) | off));
#else
  if (!bus) return dev || fn ? 0 : &PREG(off);       // the root port itself
  if (bus > 1 || dev) return 0;                      // one device, the VL805
  if ((PREG(0x4068) & 0x30) != 0x30) return 0;       // no link: a read would abort
  PREG(0x9000) = ((uint32_t) bus << 20) | (fn << 12);
  __asm__ volatile("dsb sy" ::: "memory");
  return &PREG(0x8000 + off);
#endif
}

static uint32_t pcie_read(int bus, int dev, int fn, int off) {
  volatile uint32_t *r = pcie_config(bus, dev, fn, off);
  return r ? *r : 0xFFFFFFFFu;
}

static void pcie_write(int bus, int dev, int fn, int off, uint32_t value) {
  volatile uint32_t *r = pcie_config(bus, dev, fn, off);
  if (r) { *r = value; __asm__ volatile("dsb sy" ::: "memory"); }
}

#if defined(RPI_BOARD_PI4)
// The reset of the root complex, its windows, then the link. 0: the link is up.
static int pcie_start(void) {
  usb_say("pcie: reset\r\n");
  PREG(0x9210) |= 2;                       // bridge held in reset
  PREG(0x9210) |= 1;                       // PERST: the device too
  delay_ms(1);
  PREG(0x9210) &= ~2u;
  PREG(0x4204) &= ~0x08000000u;            // SerDes powered
  delay_ms(1);
  // MISC_CTRL: 128 byte bursts, SCB access, unsupported-request reads, RCB;
  // the size of the memory seen by PCI: 4 GB (17 = log2 - 15).
  uint32_t c = PREG(0x4008);
  c &= ~(0x00300000u | 0xF8000000u);
  c |= 0x1000u | 0x2000u | 0x400u | 0x80u | (17u << 27);
  PREG(0x4008) = c;
  PREG(0x402C) &= ~0x1Fu;                  // inbound windows 1 and 3 off
  PREG(0x403C) &= ~0x1Fu;
  PREG(0x4034) = 0x11;                     // inbound 2: PCI 0 is RAM 0, 4 GB
  PREG(0x4038) = 0;
  PREG(0x4510) = 0xFFFFFFFFu;              // no MSI interrupts
  PREG(0x4508) = 0xFFFFFFFFu;
  PREG(0x9210) &= ~1u;                     // PERST released
  delay_ms(100);
  uint32_t status = 0;
  for (int t = 0; t < 40; t++) {
    status = PREG(0x4068);
    if ((status & 0x30) == 0x30) break;
    delay_ms(5);
  }
  usb_say("pcie: status %x\r\n", (unsigned) status);
  if ((status & 0x30) != 0x30) { usb_say("pcie: no link\r\n"); return -1; }
  if (!(status & 0x80)) { usb_say("pcie: not a root complex\r\n"); return -1; }
  // Outbound window 0: CPU 0x600000000 (64 MB) is PCI 0xF8000000. The base and
  // limit are in MB: their low 12 bits in one register, the rest apart.
  PREG(0x400C) = (uint32_t) PCIE_BUS_ADDR;
  PREG(0x4010) = 0;
  PREG(0x4070) = 0x03F00000u;
  PREG(0x4080) = 6;
  PREG(0x4084) = 6;
  PREG(0x043C) = (PREG(0x043C) & ~0xFFFFFFu) | 0x060400u;    // a PCI to PCI bridge
  PREG(0x0188) &= ~0xCu;                   // inbound window 2: little endian
  return 0;
}

#endif

// Memory decoding and bus mastering for a function.
static void pcie_enable(int bus, int dev, int fn) {
  pcie_write(bus, dev, fn, 0x04, (pcie_read(bus, dev, fn, 0x04) & 0xFFFF) | 0x6);
}

static int pcie_xbus, pcie_xdev, pcie_xfn;     // where the xHCI is

// Its registers at the start of our window, then memory and bus mastering on.
static void pcie_place(int bus, int dev, int fn) {
  uint32_t bar = pcie_read(bus, dev, fn, 0x10);
  pcie_write(bus, dev, fn, 0x10, (uint32_t) PCIE_BUS_ADDR);
  if ((bar & 6) == 4) pcie_write(bus, dev, fn, 0x14, 0);       // a 64-bit BAR
  pcie_enable(bus, dev, fn);
}

#if defined(RPI_BOARD_PI4)
// The VL805 of a board without its own EEPROM gets its firmware from the
// VideoCore, asked once the chip is configured on the bus. Its version, at
// 0x50 of its configuration space, is 0 until it has one.
static void pcie_vl805_firmware(void) {
  uint32_t version = pcie_read(pcie_xbus, pcie_xdev, pcie_xfn, 0x50);
  usb_say("pcie: VL805 firmware %x\r\n", (unsigned) version);
  if (version) return;
  static volatile uint32_t m[8] __attribute__((aligned(16)));
  m[0] = 7 * 4; m[1] = 0;
  m[2] = 0x00030058; m[3] = 4; m[4] = 4;
  m[5] = ((uint32_t) pcie_xbus << 20) | ((uint32_t) pcie_xdev << 15) | ((uint32_t) pcie_xfn << 12);
  m[6] = 0;
  int ok = mbox_call(m);
  usb_say("pcie: asked the VideoCore for it: %d %x\r\n", ok, (unsigned) m[4]);
  uint64_t end = us_ticks() + 1000000;
  do {
    delay_ms(10);
    version = pcie_read(pcie_xbus, pcie_xdev, pcie_xfn, 0x50);
  } while (!version && us_ticks() < end);
  usb_say("pcie: VL805 firmware now %x\r\n", (unsigned) version);
  pcie_place(pcie_xbus, pcie_xdev, pcie_xfn);    // the chip may have been reset
  delay_ms(10);
}
#endif

// Walk a bus, going through bridges. The address of the first xHCI found, or 0.
static uint64_t pcie_scan(int bus, int *last_bus) {
  for (int dev = 0; dev < 32; dev++) {
    for (int fn = 0; fn < 8; fn++) {
      uint32_t id = pcie_read(bus, dev, fn, 0x00);
      if (id == 0xFFFFFFFFu || !id) { if (!fn) break; continue; }
      uint32_t class_code = pcie_read(bus, dev, fn, 0x08) >> 8;
      int header = (pcie_read(bus, dev, fn, 0x0C) >> 16) & 0xFF;
#if defined(RPI_BOARD_PI4)
      usb_say("pcie: %d:%d.%d %04x:%04x class %06x header %x\r\n", bus, dev, fn,
              (unsigned) (id & 0xFFFF), (unsigned) (id >> 16), (unsigned) class_code, (unsigned) header);
#endif
      if ((header & 0x7F) == 1) {                      // a bridge
        int below = ++*last_bus;
        pcie_write(bus, dev, fn, 0x18, (uint32_t) bus | ((uint32_t) below << 8) | (0xFFu << 16));
        // its memory window: the first MB of ours is all the controller needs
        pcie_write(bus, dev, fn, 0x20,
                   ((uint32_t) PCIE_BUS_ADDR & 0xFFF00000u) | ((uint32_t) (PCIE_BUS_ADDR >> 16) & 0xFFF0u));
        pcie_enable(bus, dev, fn);
        uint64_t found = pcie_scan(below, last_bus);
        pcie_write(bus, dev, fn, 0x18, (uint32_t) bus | ((uint32_t) below << 8) | ((uint32_t) *last_bus << 16));
        if (found) return found;
      } else if (class_code == 0x0C0330) {             // USB, xHCI
        usb_say("pcie: xHCI %04x:%04x on bus %d\r\n", (unsigned) (id & 0xFFFF), (unsigned) (id >> 16), bus);
        pcie_xbus = bus; pcie_xdev = dev; pcie_xfn = fn;
        pcie_place(bus, dev, fn);
        return PCIE_CPU_ADDR;
      }
      if (!fn && !(header & 0x80)) break;              // one function only
    }
  }
  return 0;
}

static uint64_t pcie_find_xhci(void) {
#if defined(RPI_BOARD_PI4)
  if (pcie_start()) return 0;
#endif
  int last_bus = 0;
  uint64_t at = pcie_scan(0, &last_bus);
#if defined(RPI_BOARD_PI4)
  if (at) pcie_vl805_firmware();
#endif
  return at;
}

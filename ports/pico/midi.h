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

// USB MIDI in: the Pico is a MIDI device (usb_descriptors.c), a computer sends it the notes.
// TinyUSB calls tud_midi_rx_cb from tud_task, which pico_stdio_usb runs in the background: the
// channel messages go in a ring, and the Forth reads only that ring (no TinyUSB call of its
// own: pico_stdio_usb keeps its mutex to itself). The other messages (clock, active sensing,
// system exclusive) are dropped. In the simulator midi_feed stands for the computer.

#ifndef LUGFORTH_PICO_MIDI_H
#define LUGFORTH_PICO_MIDI_H

#include <stdint.h>

#define MIDI_RING 256                       // messages waiting (a power of 2)
static volatile uint32_t midi_ring[MIDI_RING];
static volatile uint16_t midi_head = 0, midi_tail = 0;

// a packet of USB MIDI: cable and code, status, two data bytes
static void midi_packet(const uint8_t p[4]) {
  int code = p[0] & 15;
  if (code < 0x8 || code > 0xe) return;     // channel messages only
  uint16_t n = (midi_head + 1) & (MIDI_RING - 1);
  if (n == midi_tail) return;               // full: dropped
  midi_ring[midi_head] = p[1] | ((uint32_t) p[2] << 8) | ((uint32_t) p[3] << 16);
  __sync_synchronize();
  midi_head = n;
}
// status, d1 << 8, d2 << 16, or 0 when there is nothing
static uint32_t midi_read(void) {
  if (midi_tail == midi_head) return 0;
  __sync_synchronize();
  uint32_t e = midi_ring[midi_tail];
  midi_tail = (midi_tail + 1) & (MIDI_RING - 1);
  return e;
}

#ifndef LUGFORTH_SIM
# include "tusb.h"
void tud_midi_rx_cb(uint8_t itf) {
  uint8_t p[4];
  while (tud_midi_n_packet_read(itf, p)) midi_packet(p);
}
#else
static void midi_feed(int status, int d1, int d2) {
  uint8_t p[4] = { (uint8_t) (status >> 4), (uint8_t) status, (uint8_t) d1, (uint8_t) d2 };
  midi_packet(p);
}
#endif

#endif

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

// The YM2612 (the FM chip of the Sega Mega Drive) and the SN76489 beside it, in C, for the
// words ym!, ym-patch, ym-note!... of ports/pico/ym.fs. The Forth emulator of
// examples/music/ym2612/ym2612.fs is 15 to 45 times too slow for a Pico: this is the same
// program in C (ym2612_emu.h and sn76489_emu.h, copied from the Garvuino project,
// github.com/luginf/garvuino, tools/ym_host there compares it with the Forth one: the same
// samples at the native rate of the chip).
//
// On the chip a hardware alarm of the timer makes one sample every N microseconds (like
// mixer.h), as a stereo PWM on two pins of the same slice (GP18 + GP19 on a Cytron Maker Pi
// Pico). Register writes of the Forth go through a queue the interrupt empties between two
// samples. In the simulator nothing runs by itself: ym_render makes the samples, and the
// writes are applied at once, so that the same words give the same bytes as ym2612.fs.
//
// Cost, counted for a Cortex-M0+: about 2750 instructions a sample with six channels and the
// PSG (3450 with the LFO), so the Pico at 125 MHz does about 24 kHz, the Pico 2 more.

#ifndef LUGFORTH_PICO_YM_H
#define LUGFORTH_PICO_YM_H

#include <stdint.h>
#include <string.h>

#define YM_PSG
#ifndef LUGFORTH_SIM
# define YM_QUEUED
# define YM_FAST(name) __not_in_flash_func(name)
# define PSG_FAST(name) __not_in_flash_func(name)
# define YM_TABLE            // the tables in RAM: no flash cache miss in the interrupt
# define PSG_TABLE
#endif
// the core has helpers that this port does not use (the build is -Wall -Werror)
#pragma GCC diagnostic push
#pragma GCC diagnostic ignored "-Wunused-function"
#include "ports/pico/ym2612_emu.h"
#pragma GCC diagnostic pop

#ifdef LUGFORTH_SIM
static int ym_active = 0, ym_pin_l = -1, ym_pin_r = -1;
static uint32_t ym_period = 40;
static inline void ym_stop(void) { ym_active = 0; }
static inline void ym_start(int pl, int pr, int us) { ym_pin_l = pl; ym_pin_r = pr; ym_period = us; ym_active = 1; }
static inline int ym_load(void) { return 0; }
#else
#define YM_FIFO 256                   // writes waiting for the interrupt (a power of 2)
static volatile uint32_t ym_fifo[YM_FIFO];
static volatile uint16_t ym_fhead = 0, ym_ftail = 0;
static volatile uint32_t ym_ticks = 0, ym_busy_us = 0;
static uint32_t ym_next = 0, ym_period = 40;
static int ym_slice = 0, ym_alarm = -1, ym_active = 0, ym_pin_l = -1, ym_pin_r = -1;
static uint32_t ym_wrap = 1023;

static void ym_write(uint8_t part, uint8_t reg, uint8_t val)
{
  uint16_t n = (ym_fhead + 1) & (YM_FIFO - 1);
  while (n == ym_ftail) tight_loop_contents();           // full: the interrupt will make room
  ym_fifo[ym_fhead] = ((uint32_t) part << 16) | ((uint32_t) reg << 8) | val;
  __compiler_memory_barrier();
  ym_fhead = n;
}
static void ym_psg_write(uint8_t val) { ym_write(2, 0, val); }     // part 2 of the queue = the SN76489

static void __not_in_flash_func(ym_isr)(void) {
  uint32_t t0 = timer_hw->timerawl;
  timer_hw->intr = 1u << ym_alarm;
  ym_next += ym_period;
  if ((int32_t) (ym_next - t0) < 6) ym_next = t0 + 6;     // late: do not try to catch up
  timer_hw->alarm[ym_alarm] = ym_next;
  uint16_t t = ym_ftail; int n = 0;
  while (t != ym_fhead && n++ < 32) {
    uint32_t e = ym_fifo[t]; t = (t + 1) & (YM_FIFO - 1);
    if ((e >> 16) == 2) psg_write((uint8_t) e);
    else ym_reg_now((int32_t) (e >> 16), (int32_t) ((e >> 8) & 0xff), (int32_t) (e & 0xff));
  }
  ym_ftail = t;
  int32_t l, r;
  ym_step(&l, &r);
  if (ym_pin_l >= 0) pwm_set_gpio_level(ym_pin_l, ((uint32_t) (l + 32768) * (ym_wrap + 1)) >> 16);
  if (ym_pin_r >= 0) pwm_set_gpio_level(ym_pin_r, ((uint32_t) (r + 32768) * (ym_wrap + 1)) >> 16);
  ym_ticks++;
  ym_busy_us += timer_hw->timerawl - t0;
}
static inline void ym_stop(void) {
  ym_active = 0;
  if (ym_alarm < 0) return;
  timer_hw->inte &= ~(1u << ym_alarm);
  if (ym_pin_l >= 0) pwm_set_gpio_level(ym_pin_l, 0);
  if (ym_pin_r >= 0) pwm_set_gpio_level(ym_pin_r, 0);
}
// pins of the two channels (-1: none), one sample every us microseconds (40: 25 kHz)
static inline void ym_start(int pl, int pr, int us) {
  ym_stop();
  ym_pin_l = pl; ym_pin_r = pr; ym_period = us < 8 ? 8 : us; ym_active = 1;
  int pin = pl >= 0 ? pl : pr;
  if (pin < 0) return;
  ym_slice = pwm_gpio_to_slice_num(pin);
  pwm_set_wrap(ym_slice, ym_wrap);
  pwm_set_clkdiv_int_frac(ym_slice, 1, 0);
  if (pl >= 0) gpio_set_function(pl, GPIO_FUNC_PWM);
  if (pr >= 0) gpio_set_function(pr, GPIO_FUNC_PWM);
  pwm_set_enabled(ym_slice, true);
  ym_ftail = ym_fhead;
  if (ym_alarm < 0) {
    ym_alarm = hardware_alarm_claim_unused(true);
    irq_set_exclusive_handler(hardware_alarm_get_irq_num(ym_alarm), ym_isr);
    irq_set_priority(hardware_alarm_get_irq_num(ym_alarm), 0);          // above the USB
  }
  ym_next = timer_hw->timerawl + 100;
  timer_hw->alarm[ym_alarm] = ym_next;
  timer_hw->intr = 1u << ym_alarm;
  timer_hw->inte |= 1u << ym_alarm;
  irq_set_enabled(hardware_alarm_get_irq_num(ym_alarm), true);
}
// share of the CPU taken by the interrupt since the last call, in 1/10 %
static inline int ym_load(void) {
  static uint32_t t0, b0;
  uint32_t t = ym_ticks, b = ym_busy_us, dt = t - t0, db = b - b0;
  t0 = t; b0 = b;
  return dt ? (int) ((uint64_t) db * 1000 / ((uint64_t) dt * ym_period)) : 0;
}
#endif

// The words. Forth words go through the queue on the chip: ym_hw_* are what the primitives call.
static inline void ym_hw_reg(int part, int reg, int val) { ym_write((uint8_t) part, (uint8_t) reg, (uint8_t) val); }
static inline void ym_hw_psg(int val) { ym_psg_write((uint8_t) val); }
// ym_init: the chip at rest with this clock (0: keep it) and this output rate in Hz (0: the native rate of the chip,
// clock / 144, the one of ym2612.fs). The interrupt is paused meanwhile.
static uint32_t ym_hz = 0;
static inline void ym_hw_init(uint32_t clock, uint32_t hz, uint32_t psg_clock) {
  int was = ym_active; if (was) ym_stop();
  if (clock) ym_clock = clock;
  if (psg_clock) ym_psg_clock = psg_clock;
  ym_hz = hz;
  ym_reset();
  ym_set_rate(hz);
  if (was) ym_start(ym_pin_l, ym_pin_r, (int) ym_period);
}
// the SN76489 alone at rest, with this clock (psg-reset of sn76489.fs)
static inline void ym_hw_psg_init(uint32_t clock) {
  int was = ym_active; if (was) ym_stop();
  ym_psg_clock = clock; psg_reset(clock, ym_hz ? ym_hz : ym_clock / 144);
  if (was) ym_start(ym_pin_l, ym_pin_r, (int) ym_period);
}
// n stereo frames of 16 bits, little endian, at addr (ym-render of ym2612.fs; the interrupt is paused meanwhile)
static inline void ym_hw_render(uint8_t *a, int n) {
  int was = ym_active; if (was) ym_stop();
  for (int i = 0; i < n; i++) {
    int32_t l, r; ym_step(&l, &r);
    a[0] = (uint8_t) l; a[1] = (uint8_t) (l >> 8); a[2] = (uint8_t) r; a[3] = (uint8_t) (r >> 8); a += 4;
  }
  if (was) ym_start(ym_pin_l, ym_pin_r, (int) ym_period);
}

#endif

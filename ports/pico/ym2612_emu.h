/*
 * ym2612_emu.h - Yamaha YM2612 (OPN2, the FM chip of the Sega Mega Drive) emulator
 *
 * Six channels of four operators, LFO (vibrato + tremolo), SSG-EG, the two timers
 * and the DAC of channel 6. Plain C++ (no Arduino API needed on a PC); with the
 * arduino-pico core (RP2040 / RP2350) it also drives the PWM audio output.
 *
 * This is a C++ translation of the Forth emulator of the Lugforth project
 * (examples/music/ym2612/ym2612.fs, same author, Apache License 2.0): same tables,
 * same structure, same register behaviour. With the native chip rate (ym_set_rate(0))
 * it gives the very same samples as the Forth one (tools/ym_host/compare_forth.sh).
 * Written from the public descriptions of the chip, not from the code of another
 * emulator; close to the chip, not claimed to be bit for bit.
 *
 *   ym_reset()                          chip at rest (clock 7670453 Hz, NTSC)
 *   ym_write(part, reg, val)            write a register (part 0 = ports 0/1, part 1 = ports 2/3)
 *   ym_step(&l, &r)                     one sample, signed 16 bits (a channel peaks at 8191)
 *   ym_set_rate(hz)                     output sample rate (0 = native 53267 Hz)
 *   ym_patch(addr48, ch)  ym_note(ch, midi)  ym_freq(ch, fnum, block)  ym_on(ch)  ym_off(ch)
 *
 * A patch is 48 bytes: the 4 operators in the order 1 2 3 4 of the manuals, 11 bytes
 * each (dt mul tl rs ar am d1r d2r sl rr ssg: the fields of the registers), then
 * algorithm, feedback, ams, fms.
 *
 * RP2040 (arduino-pico): ym_begin() starts the PWM interrupt, ym_write() is queued
 * and applied by the interrupt between two samples (safe from the main loop).
 *
 * Apache License 2.0 (like the Forth original); fine to use inside the GPL v3 Garvuino.
 */
#ifndef YM2612_EMU_H
#define YM2612_EMU_H

#include <stdint.h>
#include <string.h>
#ifndef __cplusplus
#include <stdbool.h>
#endif

#if !defined(GARV_HOST) && !defined(YM_HOST) && defined(ARDUINO_ARCH_RP2040)
#define YM_PICO
#endif
#ifdef YM_PICO
#include <Arduino.h>
#include "hardware/pwm.h"
#include "hardware/irq.h"
#include "hardware/timer.h"
#define YM_FAST(name) __not_in_flash_func(name)
#define YM_INLINE static inline __attribute__((always_inline))
#define YM_TABLE            /* tables in RAM: no flash cache miss in the interrupt */
#else
// (a host that embeds the core, like Lugforth, may define these before the include)
#ifndef YM_FAST
#define YM_FAST(name) name
#endif
#ifndef YM_INLINE
#define YM_INLINE static inline
#endif
#ifndef YM_TABLE
#define YM_TABLE const
#endif
#endif

// YM_PSG: also emulate the SN76489 of the Mega Drive (sn76489_emu.h, keep it in the sketch folder). It is
// added to both channels like vgm.fs of Lugforth does. ym_psg_write(byte) writes to it.
#ifdef YM_PSG
#ifdef YM_PICO
#define PSG_FAST(name) __not_in_flash_func(name)
#define PSG_TABLE
#endif
#include "sn76489_emu.h"
#endif

#ifndef YM_CLOCK_DEFAULT
#define YM_CLOCK_DEFAULT 7670453UL      // NTSC Mega Drive (PAL: 7600489)
#endif

// ---- tables (from their formulas, see ym2612.fs) ----------------------------
// logsin[i] = round(-log2(sin((2i+1) pi / 1024)) * 256),  exp[i] = round((2^((255-i)/256) - 1) * 1024)
static YM_TABLE uint16_t ym_logsin[256] = {
  2137, 1731, 1543, 1419, 1326, 1252, 1190, 1137, 1091, 1050, 1013, 979, 949, 920, 894, 869,
  846, 825, 804, 785, 767, 749, 732, 717, 701, 687, 672, 659, 646, 633, 621, 609,
  598, 587, 576, 566, 556, 546, 536, 527, 518, 509, 501, 492, 484, 476, 468, 461,
  453, 446, 439, 432, 425, 418, 411, 405, 399, 392, 386, 380, 375, 369, 363, 358,
  352, 347, 341, 336, 331, 326, 321, 316, 311, 307, 302, 297, 293, 289, 284, 280,
  276, 271, 267, 263, 259, 255, 251, 248, 244, 240, 236, 233, 229, 226, 222, 219,
  215, 212, 209, 205, 202, 199, 196, 193, 190, 187, 184, 181, 178, 175, 172, 169,
  167, 164, 161, 159, 156, 153, 151, 148, 146, 143, 141, 138, 136, 134, 131, 129,
  127, 125, 122, 120, 118, 116, 114, 112, 110, 108, 106, 104, 102, 100, 98, 96,
  94, 92, 91, 89, 87, 85, 83, 82, 80, 78, 77, 75, 74, 72, 70, 69,
  67, 66, 64, 63, 62, 60, 59, 57, 56, 55, 53, 52, 51, 49, 48, 47,
  46, 45, 43, 42, 41, 40, 39, 38, 37, 36, 35, 34, 33, 32, 31, 30,
  29, 28, 27, 26, 25, 24, 23, 23, 22, 21, 20, 20, 19, 18, 17, 17,
  16, 15, 15, 14, 13, 13, 12, 12, 11, 10, 10, 9, 9, 8, 8, 7,
  7, 7, 6, 6, 5, 5, 5, 4, 4, 4, 3, 3, 3, 2, 2, 2,
  2, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0,
};
static YM_TABLE uint16_t ym_exp[256] = {
  1018, 1013, 1007, 1002, 996, 991, 986, 980, 975, 969, 964, 959, 953, 948, 942, 937,
  932, 927, 921, 916, 911, 906, 900, 895, 890, 885, 880, 874, 869, 864, 859, 854,
  849, 844, 839, 834, 829, 824, 819, 814, 809, 804, 799, 794, 789, 784, 779, 774,
  770, 765, 760, 755, 750, 745, 741, 736, 731, 726, 722, 717, 712, 708, 703, 698,
  693, 689, 684, 680, 675, 670, 666, 661, 657, 652, 648, 643, 639, 634, 630, 625,
  621, 616, 612, 607, 603, 599, 594, 590, 585, 581, 577, 572, 568, 564, 560, 555,
  551, 547, 542, 538, 534, 530, 526, 521, 517, 513, 509, 505, 501, 496, 492, 488,
  484, 480, 476, 472, 468, 464, 460, 456, 452, 448, 444, 440, 436, 432, 428, 424,
  420, 416, 412, 409, 405, 401, 397, 393, 389, 385, 382, 378, 374, 370, 367, 363,
  359, 355, 352, 348, 344, 340, 337, 333, 329, 326, 322, 318, 315, 311, 308, 304,
  300, 297, 293, 290, 286, 283, 279, 276, 272, 268, 265, 262, 258, 255, 251, 248,
  244, 241, 237, 234, 231, 227, 224, 220, 217, 214, 210, 207, 204, 200, 197, 194,
  190, 187, 184, 181, 177, 174, 171, 168, 164, 161, 158, 155, 152, 148, 145, 142,
  139, 136, 133, 130, 126, 123, 120, 117, 114, 111, 108, 105, 102, 99, 96, 93,
  90, 87, 84, 81, 78, 75, 72, 69, 66, 63, 60, 57, 54, 51, 48, 45,
  42, 40, 37, 34, 31, 28, 25, 22, 20, 17, 14, 11, 8, 6, 3, 0,
};
// envelope increments: 17 rows of 8 steps (the rate gives the row, and how often)
static YM_TABLE uint8_t ym_inc_table[17 * 8] = {
  0, 1, 0, 1, 0, 1, 0, 1,
  0, 1, 0, 1, 1, 1, 0, 1,
  0, 1, 1, 1, 0, 1, 1, 1,
  0, 1, 1, 1, 1, 1, 1, 1,
  1, 1, 1, 1, 1, 1, 1, 1,
  1, 1, 1, 2, 1, 1, 1, 2,
  1, 2, 1, 2, 1, 2, 1, 2,
  1, 2, 2, 2, 1, 2, 2, 2,
  2, 2, 2, 2, 2, 2, 2, 2,
  2, 2, 2, 4, 2, 2, 2, 4,
  2, 4, 2, 4, 2, 4, 2, 4,
  2, 4, 4, 4, 2, 4, 4, 4,
  4, 4, 4, 4, 4, 4, 4, 4,
  4, 4, 4, 8, 4, 4, 4, 8,
  4, 8, 4, 8, 4, 8, 4, 8,
  4, 8, 8, 8, 4, 8, 8, 8,
  8, 8, 8, 8, 8, 8, 8, 8,
};
// detune: 4 lines of 32 (by key code)
static YM_TABLE uint8_t ym_dt_table[128] = {
  0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
  0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
  0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2,
  2, 3, 3, 3, 4, 4, 4, 5, 5, 6, 6, 7, 8, 8, 8, 8,
  1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5,
  5, 6, 6, 7, 8, 8, 9, 10, 11, 12, 13, 14, 16, 16, 16, 16,
  2, 2, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 6, 6, 7,
  8, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 20, 22, 22, 22, 22,
};
static YM_TABLE uint16_t ym_lfo_period[8] = { 105, 75, 69, 65, 60, 43, 9, 6 };   // samples per LFO step
static YM_TABLE uint16_t ym_pm_depth[8]   = { 0, 129, 254, 380, 532, 762, 1532, 3099 };
static YM_TABLE uint8_t  ym_am_shift[4]   = { 8, 3, 1, 0 };
static YM_TABLE uint8_t  ym_slot_of[4]    = { 0, 2, 1, 3 };   // registers go by operators 1, 3, 2, 4
static YM_TABLE uint8_t  ym_k3[3]         = { 1, 2, 0 };      // channel 3 mode: operator 1, 2, 3 -> registers A9 AA A8

// ---- state: o = channel * 4 + operator, c = channel ---------------------------
// one record per operator (o = channel * 4 + operator) and per channel: the fields are small so that a
// Thumb-1 core (Cortex-M0+) reaches them with an immediate offset from one base register
typedef struct YmOp {
  uint32_t phase;                 // 24 bits: 20 bits of the chip + 4 of fraction
  int32_t  pinc;                  // step of the phase, per output sample
  uint16_t env;                   // attenuation 0..1023
  uint8_t  dt, mul, tl, rs, ar, am, d1r, d2r, sl, rr, ssg, state, kon, inv, kc;
  uint8_t  slow;                  // 1 if the attenuation needs the SSG-EG or the tremolo (am or ssg & 8)
} YmOp;
typedef struct YmCh {
  int32_t  fb0, fb1;
  uint16_t fnum;
  uint8_t  block, fb, alg, ams, fms, left, right;
} YmCh;
static YmOp ym_op[24];
static YmCh ym_ch[6];
static int32_t  ym_fnum3[3], ym_block3[3];
static uint32_t ym_clock = YM_CLOCK_DEFAULT;
static int32_t  ym_lfo_on, ym_lfo_freq, ym_lfo_cnt, ym_lfo_sub, ym_pmv, ym_amb;
static int32_t  ym_eg_cnt, ym_eg_sub;
static int32_t  ym_mode, ym_dac_on, ym_dac;
static int32_t  ym_ta, ym_tb, ym_ta_cnt, ym_tb_cnt, ym_tb_sub, ym_tctl, ym_status, ym_csm_off;
static int32_t  ym_lat, ym_lat3;
static int32_t  ym_fb_shift = 0;       // more feedback when positive
static int32_t  ym_mod_shift = 1;      // the modulation is the output of the operator divided by 2^this
static int32_t  ym_dac_bits = 14;      // 14: ideal, 9: the DAC of the chip
static int32_t  ym_ladder = 0;         // crossover step of the DAC round zero
// sample rate handling: chip ticks (LFO, envelope, timers) per output sample, Q16
static uint32_t ym_ratio = 65536;      // 65536 = output at the native chip rate
static uint32_t ym_ratio_lim = 0xffffffffUL;   // below this step the 32 bit product does not overflow
static uint32_t ym_acc;

static int32_t ym_rate_native() { return (int32_t)(ym_clock / 144); }

// ---- frequency: the step of the phase of an operator ---------------------------
static int32_t ym_key_code(int32_t fnum, int32_t block)
{
  int32_t kb = block << 2, n4 = (fnum >> 10) & 1;
  int32_t b9 = (fnum >> 9) & 1, b8 = (fnum >> 8) & 1, b7 = (fnum >> 7) & 1;
  int32_t f = n4 ? (b9 | b8 | b7) : (b9 & b8 & b7);
  return kb | (n4 << 1) | f;
}

static int32_t ym_vibrato(int32_t fnum, int32_t c)           // the LFO bends the frequency number
{
  int32_t d = fnum * (int32_t)ym_pm_depth[ym_ch[c].fms] * ym_pmv;
  int32_t a = d < 0 ? -d : d;
  a /= 2097152;
  return d < 0 ? -a : a;
}

static void ym_inc(int32_t o)
{
  int32_t c = o >> 2, fn, bl;
  if (c == 2 && (ym_mode & 0xC0) != 0 && (o & 3) != 3) {
    int32_t j = ym_k3[o & 3]; fn = ym_fnum3[j]; bl = ym_block3[j];
  } else { fn = ym_ch[c].fnum; bl = ym_ch[c].block; }
  int32_t kc = ym_key_code(fn, bl);
  ym_op[o].kc = kc;
  if (ym_lfo_on && ym_ch[c].fms) fn += ym_vibrato(fn, c);
  int32_t inc = (fn << bl) >> 1;
  int32_t dtv = ym_dt_table[(ym_op[o].dt & 3) * 32 + (kc < 31 ? kc : 31)];
  if (ym_op[o].dt & 4) dtv = -dtv;
  inc = (inc + dtv) & 0x1ffff;
  inc = ym_op[o].mul ? inc * ym_op[o].mul : inc >> 1;
  // 24 bit phase (4 bits of fraction) scaled to the output sample rate
  if (ym_ratio == 65536) ym_op[o].pinc = inc << 4;
  else if ((uint32_t)inc < ym_ratio_lim) ym_op[o].pinc = (int32_t)(((uint32_t)inc * ym_ratio) >> 12);   // 32 bit multiply: no library call on a Cortex-M0+
  else ym_op[o].pinc = (int32_t)(((uint64_t)(uint32_t)inc * ym_ratio) >> 12);
}
static void ym_incs(int32_t c) { for (int32_t k = 0; k < 4; k++) ym_inc(c * 4 + k); }
static void ym_all_incs() { for (int32_t c = 0; c < 6; c++) ym_incs(c); }
static void ym_incs3() { for (int32_t i = 0; i < 3; i++) ym_inc(8 + i); }

#ifdef YM_PSG
static uint32_t ym_psg_clock = 3579545;     // clock of the SN76489, 3579545 Hz on the Mega Drive
#endif
// output sample rate in Hz (0 = native chip rate, the exact Forth behaviour)
static void ym_set_rate(uint32_t hz)
{
  uint32_t nat = ym_clock / 144;
  ym_ratio = (hz == 0 || hz == nat) ? 65536 : (uint32_t)(((uint64_t)nat * 65536 + hz / 2) / hz);
  ym_ratio_lim = 0xffffffffUL / ym_ratio;
  ym_all_incs();
#ifdef YM_PSG
  psg_reset(ym_psg_clock, hz ? hz : nat);
#endif
}

// ---- the envelope ---------------------------------------------------------------
// states of an operator: 0 attack, 1 decay, 2 sustain, 3 release, 4 held (SSG-EG)
YM_INLINE int32_t ym_rate6(int32_t o)
{
  int32_t st = ym_op[o].state, r;
  if (st == 0) r = ym_op[o].ar; else if (st == 1) r = ym_op[o].d1r; else if (st == 2) r = ym_op[o].d2r;
  else r = ym_op[o].rr * 2 + 1;
  if (r == 0) return 0;
  r = r * 2 + (ym_op[o].kc >> (3 - ym_op[o].rs));
  return r < 63 ? r : 63;
}
YM_INLINE int32_t ym_eg_inc(int32_t rate)               // what to add at this tick of the envelope
{
  if (rate == 0) return 0;
  int32_t g = rate >> 2, s = 11 - g;
  if (s < 0) s = 0;
  if (ym_eg_cnt & ((1 << s) - 1)) return 0;
  int32_t idx = (ym_eg_cnt >> s) & 7;
  int32_t row = (g < 12) ? (rate & 3) : (g == 15 ? 16 : g * 4 - 44 + (rate & 3));
  return ym_inc_table[row * 8 + idx];
}
YM_INLINE int32_t ym_sl_env(int32_t sl) { return sl == 15 ? 992 : sl << 5; }

static void YM_FAST(ym_eg_op)(int32_t o)
{
  int32_t st = ym_op[o].state;
  if (st == 0) {                                          // attack
    int32_t rate = ym_rate6(o);
    if (rate < 62) {
      int32_t e = ym_op[o].env;
      e += ((~e) * ym_eg_inc(rate)) >> 4;
      ym_op[o].env = e < 0 ? 0 : e;
    } else ym_op[o].env = 0;
    if (ym_op[o].env == 0) ym_op[o].state = 1;
  } else if (st < 4) {                                    // decay, sustain, release: attenuation grows
    int32_t e = ym_op[o].env + ym_eg_inc(ym_rate6(o));
    ym_op[o].env = e < 1023 ? e : 1023;
    if (st == 1 && ym_op[o].env >= ym_sl_env(ym_op[o].sl)) ym_op[o].state = 2;
  }
  // SSG-EG: at the bottom, loop or hold
  if (!(ym_op[o].ssg & 8) || ym_op[o].state >= 3 || ym_op[o].env < 0x200) return;
  if (ym_op[o].ssg & 1) {
    int32_t a = (ym_op[o].ssg & 2) >> 1, b = (ym_op[o].ssg & 4) >> 2;
    ym_op[o].env = (a ^ b) ? 0 : 1023;
    ym_op[o].state = 4;
  } else {
    if (ym_op[o].ssg & 2) ym_op[o].inv ^= 1; else ym_op[o].phase = 0;
    ym_op[o].env = 0; ym_op[o].state = 1;
  }
}
static void YM_FAST(ym_eg_tick)()
{
  if (++ym_eg_sub < 3) return;
  ym_eg_sub = 0; ym_eg_cnt = (ym_eg_cnt + 1) & 0xfff;
  for (int32_t o = 0; o < 24; o++) {
    int32_t st = ym_op[o].state;                          // released to the end, or held: nothing to do
    if ((st == 3 && ym_op[o].env >= 1023) || st == 4) continue;
    ym_eg_op(o);
  }
}

// ---- the keys -----------------------------------------------------------------
static void ym_key_on(int32_t o)
{
  if (ym_op[o].kon) return;
  ym_op[o].kon = 1; ym_op[o].phase = 0; ym_op[o].state = 0;
  ym_op[o].inv = (ym_op[o].ssg >> 2) & 1;
}
static void ym_key_off(int32_t o)
{
  if (!ym_op[o].kon) return;
  ym_op[o].kon = 0;
  if (ym_op[o].state < 3 && (ym_op[o].ssg & 8) && ym_op[o].inv) { ym_op[o].env = (0x200 - ym_op[o].env) & 0x3ff; ym_op[o].inv = 0; }
  if (ym_op[o].state != 3) ym_op[o].state = 3;
}
static void ym_key(int32_t mask, int32_t c)             // bits 0..3: operators 1..4
{
  for (int32_t i = 0; i < 4; i++) { if (mask & (1 << i)) ym_key_on(c * 4 + i); else ym_key_off(c * 4 + i); }
}

// ---- the LFO ------------------------------------------------------------------
static void ym_lfo_step()
{
  int32_t n = ym_lfo_cnt, x = (n & 64) ? (n & 63) : (63 - (n & 63));
  ym_amb = x * 2;
  ym_pmv = (n < 32) ? n : (n < 96 ? 64 - n : n - 128);
  for (int32_t c = 0; c < 6; c++) if (ym_ch[c].fms) ym_incs(c);   // the others do not depend on the LFO
}
static void ym_lfo_tick()
{
  if (!ym_lfo_on) return;
  if (++ym_lfo_sub < ym_lfo_period[ym_lfo_freq]) return;
  ym_lfo_sub = 0; ym_lfo_cnt = (ym_lfo_cnt + 1) & 127; ym_lfo_step();
}
static void ym_lfo_set(int32_t v)
{
  ym_lfo_on = (v & 8) != 0; ym_lfo_freq = v & 7;
  if (!ym_lfo_on) { ym_lfo_cnt = 0; ym_lfo_sub = 0; ym_pmv = 0; ym_amb = 0; ym_all_incs(); }
}

// ---- the timers ---------------------------------------------------------------
static void ym_timers()
{
  if (ym_tctl & 1) {
    if (++ym_ta_cnt >= 1024) {
      ym_ta_cnt = ym_ta;
      if (ym_tctl & 4) ym_status |= 1;
      if ((ym_mode & 0xC0) == 0x80) { ym_key(0xf, 2); ym_csm_off = 1; }
    }
  }
  if (ym_tctl & 2) {
    if (++ym_tb_sub >= 16) {
      ym_tb_sub = 0;
      if (++ym_tb_cnt >= 256) { ym_tb_cnt = ym_tb; if (ym_tctl & 8) ym_status |= 2; }
    }
  }
}
static void ym_tctl_set(int32_t v)
{
  if ((v & 1) && !(ym_tctl & 1)) ym_ta_cnt = ym_ta;
  if ((v & 2) && !(ym_tctl & 2)) { ym_tb_cnt = ym_tb; ym_tb_sub = 0; }
  if (v & 0x10) ym_status &= 2;
  if (v & 0x20) ym_status &= 1;
  if ((v & 0xC0) != ym_mode) { ym_mode = v & 0xC0; ym_incs3(); }
  ym_tctl = v;
}

// ---- one operator, one channel ------------------------------------------------
YM_INLINE int32_t ym_att(const YmOp *p, int32_t ams)    // total attenuation, 0 = loudest, 1023 = silent
{
  int32_t a = p->env;
  if (p->slow) {                                           // SSG-EG inversion, tremolo
    if ((p->ssg & 8) && p->state < 3 && p->inv) a = (0x200 - a) & 0x3ff;
    if (p->am) a += ym_amb >> ym_am_shift[ams];
  }
  a += p->tl << 3;
  return a < 1023 ? a : 1023;
}
// the operator: the phase moved by mod (1/1024 turn); the result is 14 bits and a sign
YM_INLINE int32_t ym_opv(const YmOp *p, int32_t ams, int32_t mod)
{
  int32_t idx = (int32_t)(((p->phase >> 14) + (uint32_t)mod) & 0x3ff);
  int32_t neg = idx & 0x200, i = idx & 0x1ff;
  if (i & 0x100) i = ~i;
  i &= 0xff;
  int32_t a = ym_logsin[i] + (ym_att(p, ams) << 2);
  int32_t v = ((ym_exp[a & 0xff] | 0x400) << 2) >> (a >> 8);
  return neg ? -v : v;
}
static const YmOp *ym_bp;                               // the four operators of the channel being computed
static int32_t ym_bams;
YM_INLINE int32_t ym_opn(int32_t k, int32_t mod) { return ym_opv(ym_bp + k, ym_bams, mod); }
YM_INLINE int32_t ym_m(int32_t v) { return v >> ym_mod_shift; }

static int32_t YM_FAST(ym_fm)(int32_t c)                // the channel: operator 1 with feedback, then the algorithm
{
  const YmCh *ch = &ym_ch[c];
  ym_bp = &ym_op[c * 4]; ym_bams = ch->ams;
  int32_t mod1 = 0;
  if (ch->fb) mod1 = (ch->fb0 + ch->fb1) >> (10 - ch->fb - ym_fb_shift);
  int32_t o1 = ym_opn(0, mod1);
  ym_ch[c].fb0 = ch->fb1; ym_ch[c].fb1 = o1;
  int32_t o2, o3, o4;
  switch (ch->alg) {
    case 0: return ym_opn(3, ym_m(ym_opn(2, ym_m(ym_opn(1, ym_m(o1))))));
    case 1: o2 = ym_opn(1, 0); return ym_opn(3, ym_m(ym_opn(2, ym_m(o1 + o2))));
    case 2: o2 = ym_opn(1, 0); o3 = ym_opn(2, ym_m(o2)); return ym_opn(3, ym_m(o1 + o3));
    case 3: o2 = ym_opn(1, ym_m(o1)); o3 = ym_opn(2, 0); return ym_opn(3, ym_m(o2 + o3));
    case 4: o2 = ym_opn(1, ym_m(o1)); o3 = ym_opn(2, 0); o4 = ym_opn(3, ym_m(o3)); return o2 + o4;
    case 5: o2 = ym_opn(1, ym_m(o1)); o3 = ym_opn(2, ym_m(o1)); o4 = ym_opn(3, ym_m(o1)); return o2 + o3 + o4;
    case 6: o2 = ym_opn(1, ym_m(o1)); o3 = ym_opn(2, 0); o4 = ym_opn(3, 0); return o2 + o3 + o4;
    default: o2 = ym_opn(1, 0); o3 = ym_opn(2, 0); o4 = ym_opn(3, 0); return o1 + o2 + o3 + o4;
  }
}
YM_INLINE bool ym_silent(int32_t c)                     // all four operators released to the end
{
  for (int32_t k = 0; k < 4; k++) if (!(ym_op[c * 4 + k].state == 3 && ym_op[c * 4 + k].env >= 1023)) return false;
  return true;
}
#ifdef YM_DAC_MODEL                                     // the 9 bit DAC and its crossover step (off by default, as in the Forth)
YM_INLINE int32_t ym_dac_out(int32_t v)
{
  if (ym_dac_bits < 14) { int32_t s = 14 - ym_dac_bits; v = (v >> s) << s; }
  if (ym_ladder) v += v < 0 ? -ym_ladder : ym_ladder;
  return v;
}
#else
YM_INLINE int32_t ym_dac_out(int32_t v) { return v; }
#endif
static int32_t YM_FAST(ym_chan)(int32_t c)
{
  if (c == 5 && ym_dac_on) return (ym_dac - 128) * 64;
  if (ym_silent(c)) return 0;
  int32_t v = ym_fm(c);
  for (int32_t k = 0; k < 4; k++) { int32_t o = c * 4 + k; ym_op[o].phase = (ym_op[o].phase + (uint32_t)ym_op[o].pinc) & 0xffffff; }
  v = v > 8191 ? 8191 : (v < -8192 ? -8192 : v);
  return ym_dac_out(v);
}

// ---- one sample ---------------------------------------------------------------
static void YM_FAST(ym_step)(int32_t *left, int32_t *right)
{
  if (ym_csm_off) { ym_csm_off = 0; ym_key(0, 2); }
  ym_acc += ym_ratio;
  while (ym_acc >= 65536) { ym_acc -= 65536; ym_lfo_tick(); ym_eg_tick(); ym_timers(); }
  int32_t l = 0, r = 0;
  for (int32_t c = 0; c < 6; c++) {
    int32_t v = ym_chan(c);
    if (ym_ch[c].left) l += v;
    if (ym_ch[c].right) r += v;
  }
#ifdef YM_PSG
  int32_t p = psg_step(); l += p; r += p;
#endif
  *left = l > 32767 ? 32767 : (l < -32768 ? -32768 : l);
  *right = r > 32767 ? 32767 : (r < -32768 ? -32768 : r);
}

// ---- the registers --------------------------------------------------------------
static void ym_global(int32_t v, int32_t reg)
{
  switch (reg) {
    case 0x22: ym_lfo_set(v); break;
    case 0x24: ym_ta = (ym_ta & 3) | (v << 2); break;
    case 0x25: ym_ta = (v & 3) | (ym_ta & 0x3fc); break;
    case 0x26: ym_tb = v; break;
    case 0x27: ym_tctl_set(v); break;
    case 0x28: { int32_t c = v & 7; if (c == 3) break; if (c & 4) c--; ym_key(v >> 4, c); break; }
    case 0x2a: ym_dac = v; break;
    case 0x2b: ym_dac_on = (v >> 7) & 1; break;
  }
}
static void ym_op_reg(int32_t v, int32_t reg, int32_t part)         // 30..9f: the registers of an operator
{
  int32_t c = reg & 3;
  if (c == 3) return;
  int32_t o = (c + 3 * part) * 4 + ym_slot_of[(reg >> 2) & 3];
  switch ((reg >> 4) - 3) {
    case 0: ym_op[o].dt = (v >> 4) & 7; ym_op[o].mul = v & 15; ym_inc(o); break;
    case 1: ym_op[o].tl = v & 127; break;
    case 2: ym_op[o].rs = v >> 6; ym_op[o].ar = v & 31; break;
    case 3: ym_op[o].am = v >> 7; ym_op[o].d1r = v & 31; ym_op[o].slow = ym_op[o].am || (ym_op[o].ssg & 8); break;
    case 4: ym_op[o].d2r = v & 31; break;
    case 5: ym_op[o].sl = v >> 4; ym_op[o].rr = v & 15; break;
    case 6: ym_op[o].ssg = v & 15; ym_op[o].slow = ym_op[o].am || (ym_op[o].ssg & 8); break;
  }
}
static void ym_ch_reg(int32_t v, int32_t reg, int32_t part)         // a0..bf: the registers of a channel
{
  int32_t c = reg & 3;
  if (c == 3) return;
  int32_t ch = c + 3 * part;
  switch ((reg - 0xa0) >> 2) {
    case 0: ym_ch[ch].fnum = v | ((ym_lat & 7) << 8); ym_ch[ch].block = (ym_lat >> 3) & 7; ym_incs(ch); break;
    case 1: ym_lat = v; break;
    case 2: if (ch < 3) { ym_fnum3[ch] = v | ((ym_lat3 & 7) << 8); ym_block3[ch] = (ym_lat3 >> 3) & 7; ym_incs3(); } break;
    case 3: ym_lat3 = v; break;
    case 4: ym_ch[ch].alg = v & 7; ym_ch[ch].fb = (v >> 3) & 7; break;
    case 5: ym_ch[ch].fms = v & 7; ym_ch[ch].ams = (v >> 4) & 3; ym_ch[ch].left = (v >> 7) & 1; ym_ch[ch].right = (v >> 6) & 1; ym_incs(ch); break;
  }
}
// a register of the chip, applied at once (part 0 or 1)
static void ym_reg_now(int32_t part, int32_t reg, int32_t v)
{
  v &= 0xff; reg &= 0xff;
  if (reg < 0x30) { if (part == 0) ym_global(v, reg); }
  else if (reg < 0xa0) ym_op_reg(v, reg, part);
  else ym_ch_reg(v, reg, part);
}

static void ym_reset()
{
  for (int o = 0; o < 24; o++) {
    ym_op[o].dt = ym_op[o].mul = ym_op[o].rs = ym_op[o].ar = ym_op[o].am = ym_op[o].d1r = ym_op[o].d2r = ym_op[o].sl = ym_op[o].rr = ym_op[o].ssg = 0;
    ym_op[o].tl = 127; ym_op[o].phase = 0; ym_op[o].pinc = 0; ym_op[o].env = 1023; ym_op[o].state = 3;
    ym_op[o].kon = ym_op[o].inv = ym_op[o].kc = ym_op[o].slow = 0;
  }
  for (int c = 0; c < 6; c++) {
    ym_ch[c].fnum = ym_ch[c].block = ym_ch[c].fb = ym_ch[c].alg = ym_ch[c].ams = ym_ch[c].fms = 0;
    ym_ch[c].left = ym_ch[c].right = 1; ym_ch[c].fb0 = ym_ch[c].fb1 = 0;
  }
  for (int i = 0; i < 3; i++) ym_fnum3[i] = ym_block3[i] = 0;
  ym_lfo_on = ym_lfo_freq = ym_lfo_cnt = ym_lfo_sub = ym_pmv = ym_amb = 0;
  ym_eg_cnt = ym_eg_sub = ym_mode = ym_dac_on = 0; ym_dac = 128;
  ym_ta = ym_tb = ym_ta_cnt = ym_tb_cnt = ym_tb_sub = ym_tctl = ym_status = ym_csm_off = 0;
  ym_lat = ym_lat3 = 0; ym_acc = 0;
}

// ---- sounds and notes ---------------------------------------------------------
static void ym_patch_with(const uint8_t *p, int32_t ch, void (*w)(int32_t part, int32_t reg, int32_t v))
{
  for (int32_t k = 0; k < 4; k++) {
    const uint8_t *q = p + k * 11;
    int32_t part = ch / 3, cc = ch % 3, off = ym_slot_of[k] * 4 + cc;
    w(part, 0x30 + off, (q[0] << 4) | q[1]);
    w(part, 0x40 + off, q[2]);
    w(part, 0x50 + off, (q[3] << 6) | q[4]);
    w(part, 0x60 + off, (q[5] << 7) | q[6]);
    w(part, 0x70 + off, q[7]);
    w(part, 0x80 + off, (q[8] << 4) | q[9]);
    w(part, 0x90 + off, q[10]);
  }
  w(ch / 3, 0xb0 + ch % 3, p[44] | (p[45] << 3));
  w(ch / 3, 0xb4 + ch % 3, 0xc0 | (p[46] << 4) | p[47]);
}
static void ym_freq_with(int32_t ch, int32_t fnum, int32_t block, void (*w)(int32_t, int32_t, int32_t))
{
  w(ch / 3, 0xa4 + ch % 3, (block << 3) | (fnum >> 8));
  w(ch / 3, 0xa0 + ch % 3, fnum & 0xff);
}
static int32_t ym_chcode(int32_t ch) { return ch >= 3 ? ch + 1 : ch; }

// the chip as a whole: queued writes on the RP2040, direct elsewhere
#ifdef YM_PICO
extern void ym_write(uint8_t part, uint8_t reg, uint8_t val);
#ifdef YM_PSG
extern void ym_psg_write(uint8_t val);
#endif
#else
#ifdef YM_QUEUED                      // the host defines ym_write / ym_psg_write itself, after the include (a queue)
static void ym_write(uint8_t part, uint8_t reg, uint8_t val);
#ifdef YM_PSG
static void ym_psg_write(uint8_t val);
#endif
#else
static void ym_write(uint8_t part, uint8_t reg, uint8_t val) { ym_reg_now(part, reg, val); }
#ifdef YM_PSG
static void ym_psg_write(uint8_t val) { psg_write(val); }
#endif
#endif
#endif
static void ym_w3(int32_t part, int32_t reg, int32_t v) { ym_write((uint8_t)part, (uint8_t)reg, (uint8_t)v); }
static void ym_patch(const uint8_t *p, int32_t ch) { ym_patch_with(p, ch, ym_w3); }
static void ym_freq(int32_t ch, int32_t fnum, int32_t block) { ym_freq_with(ch, fnum, block, ym_w3); }
static void ym_on(int32_t ch)  { ym_write(0, 0x28, 0xf0 | ym_chcode(ch)); }
static void ym_off(int32_t ch) { ym_write(0, 0x28, ym_chcode(ch)); }
// frequency in millihertz -> frequency number and block (the lowest block that keeps the number under 2048)
static void ym_fnum_block_milli(uint32_t milli, int32_t *fnum, int32_t *block)
{
  uint64_t rate1000 = (uint64_t)(ym_clock / 144) * 1000;
  for (int32_t b = 0; b < 8; b++) {
    uint64_t n = ((uint64_t)milli << (21 - b)) / rate1000;
    if (n < 2048) { *fnum = (int32_t)n; *block = b; return; }
  }
  *fnum = 2047; *block = 7;
}
// the same for a frequency in Hz*16 (what poly_synth.h gives)
static void ym_fnum_block(uint32_t f16, int32_t *fnum, int32_t *block)
{
  ym_fnum_block_milli((uint32_t)(((uint64_t)f16 * 125) >> 1), fnum, block);
}
// MIDI note (A4 = 69 = 440 Hz)
static void ym_note(int32_t ch, int32_t note)
{
  static const uint16_t c0[12] = { 16352, 17324, 18354, 19445, 20602, 21827, 23125, 24500, 25957, 27500, 29135, 30868 };
  int32_t n = note - 12; if (n < 0) n = 0;
  int32_t fn, bl; ym_fnum_block_milli((uint32_t)c0[n % 12] << (n / 12), &fn, &bl);
  ym_freq(ch, fn, bl);
}

#ifdef YM_PICO
// ---- RP2040 / RP2350 audio: PWM wrap interrupt as the sample clock, stereo on two pins ----
// Output rate in Hz. Measured on a PC with qemu: about 2400 Thumb-1 instructions per sample with the six
// channels sounding (3100 with the LFO), roughly 3300 to 4200 cycles on a Cortex-M0+. So 24 kHz at the
// default 125 MHz of the RP2040 (about 65 to 80 % of the CPU), 44.1 kHz when the CPU runs at 200 MHz or
// more, or on the RP2350. 53267 is the native rate of the chip. YM_PICO_RATE overrides it.
#ifndef YM_PICO_RATE
#if defined(PICO_RP2350) || (F_CPU >= 200000000L)
#define YM_PICO_RATE 44100
#else
#define YM_PICO_RATE 24000
#endif
#endif
#ifndef YM_PIN_L
#define YM_PIN_L 18                  // Maker Pi Pico audio jack: GP18 (left) and GP19 (right)
#endif
#ifndef YM_PIN_R
#define YM_PIN_R 19                  // both pins must be on the same PWM slice (GP18 / GP19 are)
#endif
#define YM_PICO_WRAP ((F_CPU / YM_PICO_RATE) - 1)
#define YM_FIFO 256                  // queue of register writes (power of 2)

static volatile uint32_t ym_fifo[YM_FIFO];
static volatile uint16_t ym_fhead, ym_ftail;
static volatile uint32_t ym_samples;      // samples played so far
static volatile uint32_t ym_busy_us;      // time spent in the interrupt, microseconds
static uint32_t ym_gain = 256;            // output gain, 256 = 1.0
static uint ym_slice;

void ym_write(uint8_t part, uint8_t reg, uint8_t val)
{
  uint16_t n = (ym_fhead + 1) & (YM_FIFO - 1);
  while (n == ym_ftail) tight_loop_contents();            // queue full: wait for the interrupt
  ym_fifo[ym_fhead] = ((uint32_t)part << 16) | ((uint32_t)reg << 8) | val;
  asm volatile("" ::: "memory");
  ym_fhead = n;
}

#ifdef YM_PSG
void ym_psg_write(uint8_t val) { ym_write(2, 0, val); }     // part 2 of the queue = the SN76489
#endif

static void __not_in_flash_func(ym_isr)()
{
  uint32_t t0 = timer_hw->timerawl;
  pwm_clear_irq(ym_slice);
  uint16_t t = ym_ftail, n = 0;
  while (t != ym_fhead && n++ < 32) {                     // register writes between two samples
    uint32_t e = ym_fifo[t]; t = (t + 1) & (YM_FIFO - 1);
#ifdef YM_PSG
    if ((e >> 16) == 2) { psg_write((uint8_t)e); continue; }
#endif
    ym_reg_now((int32_t)(e >> 16), (int32_t)((e >> 8) & 0xff), (int32_t)(e & 0xff));
  }
  ym_ftail = t;
  int32_t l, r;
  ym_step(&l, &r);
  l = (l * (int32_t)ym_gain) >> 8; r = (r * (int32_t)ym_gain) >> 8;
  l = l > 32767 ? 32767 : (l < -32768 ? -32768 : l);
  r = r > 32767 ? 32767 : (r < -32768 ? -32768 : r);
  if (YM_PIN_L >= 0) pwm_set_gpio_level(YM_PIN_L, ((uint32_t)(l + 32768) * (YM_PICO_WRAP + 1)) >> 16);
  if (YM_PIN_R >= 0) pwm_set_gpio_level(YM_PIN_R, ((uint32_t)(r + 32768) * (YM_PICO_WRAP + 1)) >> 16);
  ym_samples++;
  ym_busy_us += timer_hw->timerawl - t0;
}

// Start the chip: PWM on YM_PIN_L / YM_PIN_R and the sample interrupt.
static void ym_begin()
{
  ym_reset();
  ym_set_rate(F_CPU / (YM_PICO_WRAP + 1));
  uint pl = (YM_PIN_L >= 0) ? YM_PIN_L : YM_PIN_R;
  ym_slice = pwm_gpio_to_slice_num(pl);
  pwm_config c = pwm_get_default_config();
  pwm_config_set_clkdiv(&c, 1.0f);
  pwm_config_set_wrap(&c, YM_PICO_WRAP);
  pwm_init(ym_slice, &c, false);
  if (YM_PIN_L >= 0) gpio_set_function(YM_PIN_L, GPIO_FUNC_PWM);
  if (YM_PIN_R >= 0) gpio_set_function(YM_PIN_R, GPIO_FUNC_PWM);
  pwm_clear_irq(ym_slice);
  pwm_set_irq_enabled(ym_slice, true);
  irq_set_exclusive_handler(PWM_IRQ_WRAP, ym_isr);
  irq_set_enabled(PWM_IRQ_WRAP, true);
  pwm_set_enabled(ym_slice, true);
}
// silence and reset the chip (between two songs)
static void ym_hard_reset(uint32_t clock = 0, uint32_t psg_clock = 0)
{
  irq_set_enabled(PWM_IRQ_WRAP, false);
  ym_ftail = ym_fhead;
  if (clock) ym_clock = clock;
#ifdef YM_PSG
  if (psg_clock) ym_psg_clock = psg_clock;
#endif
  ym_reset();
  ym_set_rate(F_CPU / (YM_PICO_WRAP + 1));
  irq_set_enabled(PWM_IRQ_WRAP, true);
}
// share of the CPU taken by the interrupt since the previous call, in 1/10 %
static uint32_t ym_load_permille()
{
  static uint32_t s0, b0;
  uint32_t s = ym_samples, b = ym_busy_us, ds = s - s0, db = b - b0;
  s0 = s; b0 = b;
  if (!ds) return 0;
  return (uint32_t)(((uint64_t)db * 1000 * YM_PICO_RATE) / ((uint64_t)ds * 1000000));
}

#endif

#endif // YM2612_EMU_H

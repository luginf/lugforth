/*
 * sn76489_emu.h - SN76489 PSG (the "beside the YM2612" sound chip of the Mega Drive / Master System)
 *
 * Three square waves and a noise, 4 bits of attenuation each. Companion of ym2612_emu.h for
 * the VGM files of the Mega Drive. Plain C (also compiles as C++), no Arduino API.
 *
 * Apache License 2.0, like ym2612_emu.h (fine inside the GPL v3 Garvuino).
 *
 * It does the same job as the Forth emulator of the Lugforth project (examples/music/ym2612/sn76489.fs,
 * same author, Apache License 2.0) but differently: the Forth one steps the chip every 16 clocks
 * (about 220000 times a second) and averages, which is far too slow for a Pico. Here the counters run in
 * time units of 1/65536 tick and the average of each square wave over one output sample is the area
 * under the wave, computed from the toggle times, so the cost is a few operations per channel and per
 * sample. The result is close to the Forth one, not identical (compare_psg.sh gives the difference).
 *
 *   psg_reset(clock, rate)    clock of the chip (3579545 on the Mega Drive), output rate in Hz
 *   psg_write(byte)           what the CPU writes to the chip
 *   psg_step()                one sample, signed, a channel peaks at 1300
 */
#ifndef SN76489_EMU_H
#define SN76489_EMU_H

#include <stdint.h>

#ifndef PSG_FAST
#define PSG_FAST(name) name
#endif
#ifndef PSG_TABLE
#define PSG_TABLE const
#endif

static PSG_TABLE int16_t psg_vol[16] = { 1300, 1032, 820, 651, 517, 411, 326, 259, 206, 163, 130, 103, 82, 65, 52, 0 };   // 2 dB steps

static uint16_t psg_tone[4];            // 10 bit dividers of the three squares; [3] = noise control (3 bits)
static uint8_t  psg_att[4], psg_latch, psg_lt;
static int32_t  psg_cnt[3];             // 1/65536 tick (= 16 clocks) until each square toggles
static uint8_t  psg_out[3];
static uint8_t  psg_nout;
static uint16_t psg_lfsr;
static int32_t  psg_ncnt;               // 1/65536 tick until the noise changes
static uint32_t psg_inc;                // ticks per output sample, 1/65536
static int32_t  psg_kl;                 // 2^24 / (one sample in 1/256 tick): a division made once
static uint8_t  psg_active;             // 0 until psg_reset: psg_step() is then free

static int32_t psg_noise_period(void)
{
  int32_t nf = psg_tone[3] & 3;
  if (nf == 3) return psg_tone[2] ? psg_tone[2] : 1;
  return 16 << nf;
}
static void psg_reset(uint32_t clock, uint32_t rate)
{
  for (int i = 0; i < 3; i++) { psg_tone[i] = 1; psg_att[i] = 15; psg_cnt[i] = 1 << 16; psg_out[i] = 1; }
  psg_tone[3] = 0; psg_att[3] = 15;
  psg_lfsr = 0x8000; psg_latch = 0; psg_lt = 0; psg_nout = 1;
  psg_ncnt = psg_noise_period() << 16;
  psg_inc = (uint32_t)(((uint64_t)clock * 4096) / rate);
  psg_kl = (int32_t)((1UL << 24) / (psg_inc >> 8));
  psg_active = 1;
}
static void psg_noise_set(int32_t v) { psg_tone[3] = v & 7; psg_lfsr = 0x8000; }
static void psg_write(uint8_t v)
{
  if (v & 0x80) {
    psg_latch = (v >> 5) & 3; psg_lt = (v >> 4) & 1;
    if (psg_lt) psg_att[psg_latch] = v & 15;
    else if (psg_latch == 3) psg_noise_set(v);
    else psg_tone[psg_latch] = (v & 15) | (psg_tone[psg_latch] & 0x3f0);
  } else {
    if (psg_lt) psg_att[psg_latch] = v & 15;
    else if (psg_latch == 3) psg_noise_set(v);
    else psg_tone[psg_latch] = ((v & 0x3f) << 4) | (psg_tone[psg_latch] & 15);
  }
}

static int32_t PSG_FAST(psg_step)(void)
{
  if (!psg_active) return 0;
  int32_t sum = 0;
  for (int i = 0; i < 3; i++) {                    // a counter per square, like the chip: it toggles when it runs out
    int32_t left = (int32_t)psg_inc, area = 0, cur = psg_out[i] ? 1 : -1;
    int32_t c = psg_cnt[i];
    while (c <= left) {                            // the average of the wave over one sample = its area / the length
      area += cur * c; left -= c; cur = -cur;
      c = (int32_t)(psg_tone[i] ? psg_tone[i] : 1) << 16;
    }
    area += cur * left; psg_cnt[i] = c - left; psg_out[i] = cur > 0;
    if (psg_att[i] != 15) {
      int32_t r = ((area >> 8) * psg_kl) >> 12;    // -4096 .. 4096
      sum += (r * psg_vol[psg_att[i]]) >> 12;
    }
  }
  // the noise: the same, and the shift register moves when its output goes high
  int32_t left = (int32_t)psg_inc, area = 0, cur = (psg_lfsr & 1) ? 1 : -1;
  while (psg_ncnt <= left) {
    area += cur * psg_ncnt; left -= psg_ncnt;
    psg_nout ^= 1;
    if (psg_nout) {
      int32_t fb = (psg_tone[3] & 4) ? ((psg_lfsr & 1) ^ ((psg_lfsr >> 3) & 1)) : (psg_lfsr & 1);
      psg_lfsr = (uint16_t)((fb << 15) | (psg_lfsr >> 1));
      cur = (psg_lfsr & 1) ? 1 : -1;
    }
    psg_ncnt = psg_noise_period() << 16;
  }
  area += cur * left; psg_ncnt -= left;
  if (psg_att[3] != 15) {
    int32_t r = ((area >> 8) * psg_kl) >> 12;
    sum += (r * psg_vol[psg_att[3]]) >> 12;
  }
  return sum;
}
#endif // SN76489_EMU_H

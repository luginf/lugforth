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

// The drawing words of the canvas, into the pixels of pixels.h. Included inside
// extern "C" by a C++ library. ports/web/ui.fs has the same algorithms in JavaScript.

void lug_ink(intptr_t rgb) { ink = rgb; }
void lug_pen(intptr_t n) { pen = n < 1 ? 1 : n > 64 ? 64 : n; }

static void set_pixel(intptr_t x, intptr_t y) {
  if (x < 0 || y < 0 || x >= width || y >= height) { return; }
  unsigned char *p = pixels + 4 * (y * width + x);
  p[0] = (ink >> 16) & 255;
  p[1] = (ink >> 8) & 255;
  p[2] = ink & 255;
  p[3] = 255;
}

void lug_dot(intptr_t x, intptr_t y) {   // a round dot as wide as the pen
  if (!pixels) { return; }
  intptr_t lo = -(pen - 1) / 2, hi = pen / 2;
  for (intptr_t j = lo; j <= hi; ++j) {
    for (intptr_t i = lo; i <= hi; ++i) {
      intptr_t u = 2 * i - (lo + hi), v = 2 * j - (lo + hi);
      if (pen < 3 || u * u + v * v <= pen * pen) { set_pixel(x + i, y + j); }
    }
  }
  dirty = 1;
}

static intptr_t bounded(intptr_t v) { return v < -10000 ? -10000 : v > 10000 ? 10000 : v; }

void lug_line(intptr_t x0, intptr_t y0, intptr_t x1, intptr_t y1) {
  x0 = bounded(x0); y0 = bounded(y0); x1 = bounded(x1); y1 = bounded(y1);
  intptr_t dx = labs(x1 - x0), sx = x0 < x1 ? 1 : -1;
  intptr_t dy = -labs(y1 - y0), sy = y0 < y1 ? 1 : -1;
  intptr_t error = dx + dy;
  for (;;) {
    lug_dot(x0, y0);
    if (x0 == x1 && y0 == y1) { break; }
    intptr_t twice = 2 * error;
    if (twice >= dy) { error += dy; x0 += sx; }
    if (twice <= dx) { error += dx; y0 += sy; }
  }
}

void lug_rect(intptr_t x0, intptr_t y0, intptr_t x1, intptr_t y1) {
  lug_line(x0, y0, x1, y0);
  lug_line(x1, y0, x1, y1);
  lug_line(x1, y1, x0, y1);
  lug_line(x0, y1, x0, y0);
}

// a filled rectangle, from two corners, both in it
void lug_fill(intptr_t x0, intptr_t y0, intptr_t x1, intptr_t y1) {
  if (!pixels) { return; }
  if (x0 > x1) { intptr_t t = x0; x0 = x1; x1 = t; }
  if (y0 > y1) { intptr_t t = y0; y0 = y1; y1 = t; }
  if (x0 < 0) { x0 = 0; }
  if (y0 < 0) { y0 = 0; }
  if (x1 >= width) { x1 = width - 1; }
  if (y1 >= height) { y1 = height - 1; }
  for (intptr_t y = y0; y <= y1; ++y) {
    for (intptr_t x = x0; x <= x1; ++x) { set_pixel(x, y); }
  }
  dirty = 1;
}

void lug_circle(intptr_t cx, intptr_t cy, intptr_t r) {
  cx = bounded(cx); cy = bounded(cy); r = bounded(labs(r));
  intptr_t x = r, y = 0, error = 1 - r;
  while (x >= y) {
    lug_dot(cx + x, cy + y); lug_dot(cx - x, cy + y);
    lug_dot(cx + x, cy - y); lug_dot(cx - x, cy - y);
    lug_dot(cx + y, cy + x); lug_dot(cx - y, cy + x);
    lug_dot(cx + y, cy - x); lug_dot(cx - y, cy - x);
    ++y;
    if (error < 0) {
      error += 2 * y + 1;
    } else {
      --x;
      error += 2 * (y - x) + 1;
    }
  }
}

// A filled polygon with smooth edges (even-odd rule): n points, x y pairs, in
// sixteenths of a pixel. Each row of pixels is cut in 4, and the part of each pixel
// that is inside, out of 64, mixes the ink with what was there.
#define LUG_POINTS 256
#define LUG_WIDEST 4096

void lug_polygon(const intptr_t *points, intptr_t n) {
  static unsigned char cover[LUG_WIDEST];
  intptr_t xs[LUG_POINTS], px[LUG_POINTS], py[LUG_POINTS];
  if (!pixels || !points || n < 3 || n > LUG_POINTS) { return; }
  for (intptr_t i = 0; i < n; ++i) {
    px[i] = bounded(points[2 * i] / 16) * 16 + points[2 * i] % 16;
    py[i] = bounded(points[2 * i + 1] / 16) * 16 + points[2 * i + 1] % 16;
  }
  intptr_t top = py[0], bottom = py[0], left = px[0], right = px[0];
  for (intptr_t i = 1; i < n; ++i) {
    if (py[i] < top) { top = py[i]; }
    if (py[i] > bottom) { bottom = py[i]; }
    if (px[i] < left) { left = px[i]; }
    if (px[i] > right) { right = px[i]; }
  }
  intptr_t wide = width < LUG_WIDEST ? width : LUG_WIDEST;
  intptr_t y0 = top < 0 ? 0 : top / 16, y1 = bottom < 0 ? -1 : bottom / 16;
  intptr_t x0 = left < 0 ? 0 : left / 16, x1 = right < 0 ? -1 : right / 16;
  if (y1 >= height) { y1 = height - 1; }
  if (x1 >= wide) { x1 = wide - 1; }
  if (x0 > x1) { return; }
  for (intptr_t y = y0; y <= y1; ++y) {
    memset(cover + x0, 0, x1 - x0 + 1);
    for (int s = 0; s < 4; ++s) {
      intptr_t sy = 16 * y + 2 + 4 * s, count = 0;
      for (intptr_t i = 0, j = n - 1; i < n; j = i++) {
        if ((py[i] > sy) != (py[j] > sy)) {   // where the edge crosses, kept in order
          intptr_t x = px[i] + (intptr_t) ((long long) (sy - py[i]) * (px[j] - px[i])
                                           / (py[j] - py[i]));
          intptr_t k = count++;
          while (k > 0 && xs[k - 1] > x) { xs[k] = xs[k - 1]; --k; }
          xs[k] = x;
        }
      }
      for (intptr_t k = 0; k + 1 < count; k += 2) {
        intptr_t a = xs[k] < 0 ? 0 : xs[k];
        intptr_t b = xs[k + 1] > 16 * wide ? 16 * wide : xs[k + 1];
        for (intptr_t x = a / 16; 16 * x < b; ++x) {
          intptr_t from = a > 16 * x ? a : 16 * x;
          intptr_t to = b < 16 * x + 16 ? b : 16 * x + 16;
          cover[x] += (unsigned char) (to - from);
        }
      }
    }
    for (intptr_t x = x0; x <= x1; ++x) {
      int c = cover[x];
      if (!c) { continue; }
      unsigned char *p = pixels + 4 * (y * width + x);
      p[0] = (unsigned char) ((p[0] * (64 - c) + ((ink >> 16) & 255) * c + 32) / 64);
      p[1] = (unsigned char) ((p[1] * (64 - c) + ((ink >> 8) & 255) * c + 32) / 64);
      p[2] = (unsigned char) ((p[2] * (64 - c) + (ink & 255) * c + 32) / 64);
      p[3] = 255;
    }
  }
  dirty = 1;
}

// The canvas takes another size: what is common stays, the rest is white; 0 when
// nothing changes.
static int resize_pixels(intptr_t w, intptr_t h) {
  if (!pixels) { return 0; }
  w = w < 1 ? 1 : w > LUG_WIDEST ? LUG_WIDEST : w;
  h = h < 1 ? 1 : h > LUG_WIDEST ? LUG_WIDEST : h;
  if (w == width && h == height) { return 0; }
  unsigned char *made = (unsigned char *) malloc(4 * w * h);
  unsigned char *saved = (unsigned char *) malloc(4 * w * h);
  if (!made || !saved) { free(made); free(saved); return 0; }
  memset(made, 255, 4 * w * h);
  memset(saved, 255, 4 * w * h);
  for (intptr_t y = 0; y < h && y < height; ++y) {
    size_t bytes = 4 * (size_t) (w < width ? w : width);
    memcpy(made + 4 * y * w, pixels + 4 * y * width, bytes);
    memcpy(saved + 4 * y * w, kept + 4 * y * width, bytes);
  }
  free(pixels);
  free(kept);
  pixels = made;
  kept = saved;
  width = (int) w;
  height = (int) h;
  dirty = 1;
  return 1;
}

// An image of sw by sh pixels (red, green, blue, opacity), as big as the canvas allows
// with its proportions kept, in the middle; black around it (a screen of gfx).
void lug_pixels_from(const unsigned char *src, intptr_t sw, intptr_t sh) {
  if (!pixels || !src || sw < 1 || sh < 1) { return; }
  intptr_t dw = width, dh = height;
  if (dw * sh <= dh * sw) { dh = sh * dw / sw; } else { dw = sw * dh / sh; }
  if (dw < 1 || dh < 1) { return; }
  intptr_t ox = (width - dw) / 2, oy = (height - dh) / 2;
  const uint32_t black = 0xff000000u;   // bytes 0 0 0 255 (little endian)
  for (intptr_t y = 0; y < height; ++y) {
    uint32_t *row = (uint32_t *) (pixels + 4 * y * width);
    if (y < oy || y >= oy + dh) {
      for (intptr_t x = 0; x < width; ++x) { row[x] = black; }
      continue;
    }
    const uint32_t *from = (const uint32_t *) (src + 4 * ((y - oy) * sh / dh) * sw);
    for (intptr_t x = 0; x < width; ++x) {
      if (x < ox || x >= ox + dw) { row[x] = black; }
      else { row[x] = from[(x - ox) * sw / dw]; }
    }
  }
  dirty = 1;
}

intptr_t lug_canvas_width(void) { return pixels ? width : 0; }
intptr_t lug_canvas_height(void) { return pixels ? height : 0; }

void lug_erase(void) {
  if (pixels) { memset(pixels, 255, 4 * width * height); dirty = 1; }
}
void lug_keep(void) {
  if (pixels) { memcpy(kept, pixels, 4 * width * height); }
}
void lug_restore(void) {
  if (pixels) { memcpy(pixels, kept, 4 * width * height); dirty = 1; }
}

intptr_t lug_pixel(intptr_t x, intptr_t y) {   // $RRGGBB, -1 outside
  if (!pixels || x < 0 || y < 0 || x >= width || y >= height) { return -1; }
  unsigned char *p = pixels + 4 * (y * width + x);
  return ((intptr_t) p[0] << 16) | (p[1] << 8) | p[2];
}

// ---- Text: the 8 by 8 font of the bare-metal screen (public domain), in the ink ----
#include "../baremetal/font8x8.h"
static intptr_t print_scale = 1;
void lug_print_scale(intptr_t n) { print_scale = n < 1 ? 1 : n > 8 ? 8 : n; }

// a n at x y (the top left of the first letter): UTF-8, U+0000 to U+00FF, '?' for the rest;
// each letter 8 pixels wide and high, times the scale; only the strokes are drawn
void lug_print(const char *a, intptr_t n, intptr_t x, intptr_t y) {
  if (!pixels || !a) { return; }
  intptr_t s = print_scale;
  for (intptr_t i = 0; i < n;) {
    unsigned c = (unsigned char) a[i++];
    if (c >= 0xc0) {
      int more = c >= 0xf0 ? 3 : c >= 0xe0 ? 2 : 1;
      unsigned code = c & (0x3f >> more);
      for (; more && i < n && ((unsigned char) a[i] & 0xc0) == 0x80; --more) {
        code = code << 6 | ((unsigned char) a[i++] & 0x3f);
      }
      c = code;
    }
    const unsigned char *g = c < 128 ? font8x8_basic[c]
                           : c >= 0xa0 && c < 0x100 ? font8x8_latin[c - 0xa0] : font8x8_basic['?'];
    for (int row = 0; row < 8; ++row) {
      for (int col = 0; col < 8; ++col) {
        if (!(g[row] >> col & 1)) { continue; }
        for (intptr_t v = 0; v < s; ++v) {
          for (intptr_t u = 0; u < s; ++u) { set_pixel(x + col * s + u, y + row * s + v); }
        }
      }
    }
    x += 8 * s;
  }
  dirty = 1;
}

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

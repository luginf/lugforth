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

// The Forth console on the screen: a text terminal of 80x30 cells (the 8x8
// font, each glyph doubled in height, then CON_ZOOM times larger) drawn
// straight into the framebuffer of screen.h, 1280x960. What RAW-TYPE writes to the UART goes here too, and
// the keys of the keyboard (input.h) already reach KEY, so the QEMU window
// (or an HDMI screen with a USB keyboard) is a complete console. Without a
// framebuffer (virt without -device ramfb) nothing changes: serial only.
// The sdl2 word SCREEN takes the framebuffer over (the console goes quiet);
// CLOSE-SCREEN gives it back. Included by main.c, after screen.h.
//
// Escape sequences understood (what common/lineedit.fs, ansi.fs, ed and
// writhdeck send): CSI A B C D H f J K m (colors 30-37 40-47 90-97 100-107 and
// 38;5;n 48;5;n 38;2;r;g;b 48;2;r;g;b, attributes 0 1 4 7 22 24 27 39 49;
// italic is shown as plain); CSI with ? (cursor show and hide...) and OSC
// (window title) are skipped.

#ifndef CON_ZOOM
# define CON_ZOOM 2                  // the default: 1 is 640x480, 2 is 1280x960
#endif
static int con_zoom = CON_ZOOM;      // CONSOLE-ZOOM changes it
#define CON_W (640 * con_zoom)
#define CON_H (480 * con_zoom)
#define CON_CW (8 * con_zoom)
#define CON_CH (16 * con_zoom)
#define CON_COLS (CON_W / CON_CW)
#define CON_ROWS (CON_H / CON_CH)

static int con_col, con_row, con_shown;      // cursor cell, drawn (XORed) or not
static int con_fgi = 7, con_bgi = 0, con_bold, con_rev, con_ul;
static int64_t con_fgc = -1, con_bgc = -1;    // $rrggbb of a 256-color or true color, or -1
static int con_esc, con_npar, con_par[8];    // 0, 1: after ESC, 2: in a CSI, 3: in an OSC, 4: ESC in an OSC
static int con_d0 = 1 << 30, con_d1 = -1;      // pixel rows written, not yet cleaned
static uint64_t con_synced;
// The console is drawn in RAM (con_shadow, CON_W x CON_H) and only the rows
// that changed since the last sync are copied to the framebuffer (con_front
// is what it holds): reading video memory, as the XORed cursor did, and
// rewriting all of it are both very slow on a real GPU.
static uint32_t *con_shadow, *con_front;
static int con_force;                          // the framebuffer holds something unknown: copy all

static const uint32_t con_pal[16] = {
  0x000000, 0xAA0000, 0x00AA00, 0xAA5500, 0x0000AA, 0xAA00AA, 0x00AAAA, 0xC0C0C0,
  0x555555, 0xFF5555, 0x55FF55, 0xFFFF55, 0x5555FF, 0xFF55FF, 0x55FFFF, 0xFFFFFF,
};

static uint32_t con_hw(uint32_t c) {
  return fb_rgb ? ((c & 255) << 16) | (c & 0xFF00) | ((c >> 16) & 255) : c;
}

static uint32_t *con_px(int x, int y) { return con_shadow + (size_t) y * CON_W + x; }

static void con_mark(int y0, int y1) {
  if (y0 < con_d0) con_d0 = y0;
  if (y1 > con_d1) con_d1 = y1;
}

// Makes the pixels written visible: the GPU / QEMU read memory, not our cache.
// Under the text, the graphics layer of screen.h (fb_gfx): a cell pixel that is 0,
// the default background, shows the drawing there instead.
static uint32_t con_line[640 * 3];
static int con_xmap[640 * 3], con_map_w, con_map_zoom;
static void con_compose(int y, const uint32_t *sh) {
  if (con_map_w != fb_w || con_map_zoom != con_zoom) {       // screen x -> layer x
    for (int x = 0; x < CON_W; x++) con_xmap[x] = (int) ((int64_t) x * fb_w / CON_W);
    con_map_w = fb_w; con_map_zoom = con_zoom;
  }
  const uint32_t *g = fb_back + (size_t) ((int64_t) y * fb_h / CON_H) * fb_w;
  uint32_t last = 0xFFFFFFFFu, d = 0;
  for (int x = 0; x < CON_W; x++) {
    uint32_t c = sh[x];
    if (!c) {
      uint32_t p = g[con_xmap[x]] & 0xFFFFFF;
      if (p != last) { last = p; d = con_hw(p); }
      c = d;
    }
    con_line[x] = c;
  }
}

static void con_sync(void) {
  if (!con_on || !TERM_FOCUSED()) return;
  int gfx = fb_gfx && fb_w && fb_back;
  if (gfx && fb_gfx_dirty) { con_d0 = 0; con_d1 = CON_H - 1; }
  fb_gfx_dirty = 0;
  if (con_d1 < con_d0) return;
  if (con_d1 >= CON_H) con_d1 = CON_H - 1;
  for (int y = con_d0; y <= con_d1; y++) {
    uint32_t *s = con_shadow + (size_t) y * CON_W, *f = con_front + (size_t) y * CON_W;
    if (gfx) { con_compose(y, s); s = con_line; }
    int a = 0, b = CON_W - 1;
    if (!con_force) {                                   // the span that differs
      while (a <= b && s[a] == f[a]) a++;
      if (a > b) continue;
      while (s[b] == f[b]) b--;
      a &= ~1; b |= 1;                                  // 8-byte aligned: the Pi's memcpy needs it
    }
    memcpy(f + a, s + a, (size_t) (b - a + 1) * 4);
    memcpy((uint8_t *) fb_mem + (uint64_t) y * fb_pitch + (size_t) a * 4, s + a, (size_t) (b - a + 1) * 4);
  }
  dcache_clean((const void *) ((volatile uint8_t *) fb_mem + (uint64_t) con_d0 * fb_pitch),
               (uint64_t) (con_d1 - con_d0 + 1) * fb_pitch);
  con_force = 0;
  con_d0 = 1 << 30; con_d1 = -1;
  con_synced = ms_ticks();
}

static uint32_t con_256(int n) {      // xterm's 256 colors: 16 base, a 6x6x6 cube, 24 grays
  if (n < 16) return con_pal[n < 0 ? 0 : n];
  if (n < 232) {
    n -= 16;
    int r = n / 36, g = n / 6 % 6, b = n % 6;
    return (uint32_t) (((r ? 55 + 40 * r : 0) << 16) | ((g ? 55 + 40 * g : 0) << 8) | (b ? 55 + 40 * b : 0));
  }
  int v = 8 + 10 * (n - 232 > 23 ? 23 : n - 232);
  return (uint32_t) ((v << 16) | (v << 8) | v);
}

static void con_colors(uint32_t *fg, uint32_t *bg) {
  uint32_t f = con_fgc >= 0 ? (uint32_t) con_fgc : con_pal[con_fgi + (con_bold && con_fgi < 8 ? 8 : 0)];
  uint32_t b = con_bgc >= 0 ? (uint32_t) con_bgc : con_pal[con_bgi];
  if (con_rev) { uint32_t t = f; f = b; b = t; }
  *fg = con_hw(f);
  *bg = con_hw(b);
}

static void con_fill(int x, int y, int w, int h, uint32_t c) {
  for (int j = y; j < y + h; j++) {
    uint32_t *p = con_px(x, j);
    for (int i = 0; i < w; i++) p[i] = c;
  }
  con_mark(y, y + h - 1);
}

static void con_cursor(void) {      // toggles the block at the cursor
  if (con_col >= CON_COLS) return;
  for (int j = 0; j < CON_CH; j++) {
    uint32_t *p = con_px(con_col * CON_CW, con_row * CON_CH + j);
    for (int i = 0; i < CON_CW; i++) p[i] ^= 0x00FFFFFF;
  }
  con_mark(con_row * CON_CH, con_row * CON_CH + CON_CH - 1);
  con_shown = !con_shown;
}

static void con_glyph(const unsigned char *g) {
  uint32_t fg, bg;
  con_colors(&fg, &bg);
  for (int j = 0; j < CON_CH; j++) {
    uint32_t *p = con_px(con_col * CON_CW, con_row * CON_CH + j);
    unsigned bits = g[j / (2 * con_zoom)];
    if (con_ul && j >= CON_CH - 2 * con_zoom) bits = 0xFF;      // underline: the last two font rows
    for (int i = 0; i < CON_CW; i++) p[i] = (bits >> (i / con_zoom)) & 1 ? fg : bg;
  }
  con_mark(con_row * CON_CH, con_row * CON_CH + CON_CH - 1);
}

static void con_newline(void) {
  con_col = 0;
  if (++con_row < CON_ROWS) return;
  con_row = CON_ROWS - 1;
  memmove(con_shadow, con_px(0, CON_CH), (size_t) (CON_H - CON_CH) * CON_W * 4);
  uint32_t fg, bg;
  con_colors(&fg, &bg);
  con_fill(0, CON_H - CON_CH, CON_W, CON_CH, bg);
  con_mark(0, CON_H - 1);
}

// Clears from cell (c0, r0) to cell (c1, r1), in reading order.
static void con_clear(int c0, int r0, int c1, int r1) {
  uint32_t fg, bg;
  con_colors(&fg, &bg);
  for (int r = r0; r <= r1; r++) {
    int a = r == r0 ? c0 : 0, b = r == r1 ? c1 : CON_COLS - 1;
    if (b >= a) con_fill(a * CON_CW, r * CON_CH, (b - a + 1) * CON_CW, CON_CH, bg);
  }
}

static int con_arg(int i, int def) { return i < con_npar && con_par[i] > 0 ? con_par[i] : def; }
static int con_clamp(int v, int hi) { return v < 0 ? 0 : v > hi ? hi : v; }

static void con_sgr(int p) {
  if (p == 0) { con_fgi = 7; con_bgi = 0; con_bold = con_rev = con_ul = 0; con_fgc = con_bgc = -1; }
  else if (p == 1) con_bold = 1;
  else if (p == 4) con_ul = 1;
  else if (p == 7) con_rev = 1;
  else if (p == 22) con_bold = 0;
  else if (p == 24) con_ul = 0;
  else if (p == 27) con_rev = 0;
  else if (p >= 30 && p <= 37) { con_fgi = p - 30; con_fgc = -1; }
  else if (p == 39) { con_fgi = 7; con_fgc = -1; }
  else if (p >= 40 && p <= 47) { con_bgi = p - 40; con_bgc = -1; }
  else if (p == 49) { con_bgi = 0; con_bgc = -1; }
  else if (p >= 90 && p <= 97) { con_fgi = p - 90 + 8; con_bold = 0; con_fgc = -1; }
  else if (p >= 100 && p <= 107) { con_bgi = p - 100 + 8; con_bgc = -1; }
}

static void con_csi(int final) {
  int c = con_clamp(con_col, CON_COLS - 1), mode = con_npar ? con_par[0] : 0;
  switch (final) {
    case 'A': con_row = con_clamp(con_row - con_arg(0, 1), CON_ROWS - 1); break;
    case 'B': con_row = con_clamp(con_row + con_arg(0, 1), CON_ROWS - 1); break;
    case 'C': con_col = con_clamp(c + con_arg(0, 1), CON_COLS - 1); break;
    case 'D': con_col = con_clamp(c - con_arg(0, 1), CON_COLS - 1); break;
    case 'H': case 'f':
      con_row = con_clamp(con_arg(0, 1) - 1, CON_ROWS - 1);
      con_col = con_clamp(con_arg(1, 1) - 1, CON_COLS - 1);
      break;
    case 'J':
      if (mode == 0) con_clear(c, con_row, CON_COLS - 1, CON_ROWS - 1);
      else if (mode == 1) con_clear(0, 0, c, con_row);
      else con_clear(0, 0, CON_COLS - 1, CON_ROWS - 1);
      break;
    case 'K':
      if (mode == 0) con_clear(c, con_row, CON_COLS - 1, con_row);
      else if (mode == 1) con_clear(0, con_row, c, con_row);
      else con_clear(0, con_row, CON_COLS - 1, con_row);
      break;
    case 'm':
      if (!con_npar) con_sgr(0);
      for (int i = 0; i < con_npar; i++) {
        int p = con_par[i];
        if ((p == 38 || p == 48) && i + 2 < con_npar && con_par[i + 1] == 5) {          // 38;5;n
          int64_t c = con_256(con_par[i + 2]);
          if (p == 38) con_fgc = c; else con_bgc = c;
          i += 2;
        } else if ((p == 38 || p == 48) && i + 4 < con_npar && con_par[i + 1] == 2) {   // 38;2;r;g;b
          int64_t c = ((con_par[i + 2] & 255) << 16) | ((con_par[i + 3] & 255) << 8) | (con_par[i + 4] & 255);
          if (p == 38) con_fgc = c; else con_bgc = c;
          i += 4;
        } else con_sgr(p);
      }
      break;
  }
}

// A UTF-8 character may arrive in pieces (the line editor and the keys give
// one byte at a time): the bytes of an unfinished one wait for the next call.
static unsigned char con_part[4];
static int con_nparts;

static int con_utf8_len(unsigned c) { return c >= 0xF0 ? 4 : c >= 0xE0 ? 3 : c >= 0xC0 ? 2 : 1; }

static void con_put(const unsigned char *g) {
  if (con_col >= CON_COLS) con_newline();
  con_glyph(g);
  con_col++;
}

static void con_write(const unsigned char *s, cell_t n) {
  if (!con_on) return;
  if (con_shown) con_cursor();
  const unsigned char *end = s + n;
  if (con_nparts) {
    int need = con_utf8_len(con_part[0]);
    while (con_nparts < need && s < end && (*s & 0xC0) == 0x80) con_part[con_nparts++] = *s++;
    if (con_nparts < need && s >= end) {
      s = end;                                         // still unfinished
    } else {
      const unsigned char *p = con_part;
      con_put(text_glyph(&p, con_part + con_nparts));
      con_nparts = 0;
    }
  }
  while (s < end) {
    unsigned c = *s;
    if (con_esc == 1) {
      s++;
      if (c == '[') { con_esc = 2; con_npar = 0; con_par[0] = 0; }
      else if (c == ']') con_esc = 3;
      else con_esc = 0;
    } else if (con_esc == 3 || con_esc == 4) {          // an OSC ends at BEL or ESC backslash
      s++;
      if (c == 7 || (con_esc == 4 && c == '\\')) con_esc = 0;
      else con_esc = c == 27 ? 4 : 3;
    } else if (con_esc == 2) {
      s++;
      if (c >= '0' && c <= '9') { if (con_par[con_npar] < 10000) con_par[con_npar] = con_par[con_npar] * 10 + (int) c - '0'; }
      else if (c == ';') { if (con_npar < 7) con_par[++con_npar] = 0; }
      else if (c >= 0x40 && c <= 0x7E) { con_npar++; con_csi((int) c); con_esc = 0; }
      else if (c < 0x20 || c > 0x7E) con_esc = 0;
    } else if (c < 0x20 || c == 127) {
      s++;
      switch (c) {
        case 27: con_esc = 1; break;
        case '\n': con_newline(); break;
        case '\r': con_col = 0; break;
        case 8: case 127: if (con_col > 0) con_col--; break;
        case 9: con_col = (con_col + 8) & ~7; if (con_col >= CON_COLS) con_newline(); break;
      }
    } else if (c >= 0xC0 && end - s < con_utf8_len(c)) {
      const unsigned char *t = s + 1;                  // cut short: keep it for the next call
      while (t < end && (*t & 0xC0) == 0x80) t++;
      if (t < end) { con_put(text_glyph(&s, end)); continue; }
      con_nparts = 0;
      while (s < end) con_part[con_nparts++] = *s++;
    } else {
      con_put(text_glyph(&s, end));
    }
  }
  con_cursor();
  // Else when the console waits for a key. A redraw made of many writes (an
  // editor clears and retypes each row) must not show half done: only a long
  // stream of output is shown while it goes.
  if (ms_ticks() - con_synced >= 100) con_sync();
}

// Opens the framebuffer for the console, if there is one.
static void con_init(void) {
  con_on = 0;
  if (fb_hw_open(CON_W, CON_H)) return;
  size_t px = (size_t) CON_W * CON_H;
  uint32_t *sh = (uint32_t *) realloc(con_shadow, px * 4), *fr;
  if (!sh) return;
  con_shadow = sh;
  fr = (uint32_t *) realloc(con_front, px * 4);
  if (!fr) return;
  con_front = fr;
  con_force = 1;
  con_on = 1;
  con_esc = con_shown = 0;
  con_fgi = 7; con_bgi = 0; con_bold = con_rev = con_ul = 0; con_fgc = con_bgc = -1;
  con_col = con_row = 0;
  con_clear(0, 0, CON_COLS - 1, CON_ROWS - 1);
  con_cursor();
  con_sync();
}

// CONSOLE-ZOOM ( n -- ): 1 (640x480) to 3 (1920x1440); the screen is cleared.
static void con_set_zoom(cell_t n) {
  if (n < 1 || n > 3) return;
  con_zoom = (int) n;
  con_d0 = 1 << 30; con_d1 = -1;
  if (con_on) con_init();
}

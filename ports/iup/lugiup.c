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

// The window words of ports/posix/ui.fs, on top of IUP; linked with it into liblugiup.so.
// Lugforth cannot be called from C: a click puts the number of its action in a queue
// that Forth reads (lug_wait). Strings come as address and length, cells as long.

#include <iup.h>
#include <iupdraw.h>
#include <iupkey.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

// from iup_image.h: the drivers read the picture files
void *iupdrvImageLoad(const char *name, int type);
int iupdrvImageGetInfo(void *handle, int *w, int *h, int *bpp);
void iupdrvImageGetData(void *handle, unsigned char *data);
void iupdrvImageDestroy(void *handle, int type);
#define IMAGE 0        // IUPIMAGE_IMAGE

#define CLOSE_ID (-1)   // the close box of the window
#define QUEUE 256
#define DEPTH 8

static int opened;
static Ihandle *dialog, *column, *bar;
static Ihandle *boxes[DEPTH], *menus[DEPTH];
static int box_top, menu_top;
// an action to run; mouse: 0, or 1 pressed, 2 dragged, 3 released on the canvas at x, y;
// a key has its code in x
typedef struct { long id, mouse, x, y; } Event;
static Event queue[QUEUE], now;
static int head, tail;

// the canvas of the window (one): its pixels, a kept copy, and the image IUP shows
static Ihandle *canvas, *image;
static int width, height, dirty, held;
static unsigned char *pixels, *kept;
static long ink, pen = 1, canvas_id;
static Ihandle *timers[8];
static long key_id;
static char title[256];

static char *text_of(const char *a, long n) {   // a zero terminated copy, to free
  char *z = (char *) malloc(n + 1);
  memcpy(z, a, n);
  z[n] = 0;
  return z;
}

static void set_str(Ihandle *ih, const char *name, const char *a, long n) {
  char *z = text_of(a, n);
  IupSetStrAttribute(ih, name, z);
  free(z);
}

static void push_event(long id, long mouse, long x, long y) {
  int next = (tail + 1) % QUEUE;
  if (next != head) {
    Event e = {id, mouse, x, y};
    queue[tail] = e;
    tail = next;
  }
}
static void push(long id) { push_event(id, 0, 0, 0); }

static int on_event(Ihandle *ih) { push(IupGetInt(ih, "LUGID")); return IUP_DEFAULT; }
static int on_close(Ihandle *ih) { (void) ih; push(CLOSE_ID); return IUP_IGNORE; }

static void watch(Ihandle *ih, const char *callback, long id) {
  IupSetInt(ih, "LUGID", (int) id);
  IupSetCallback(ih, callback, (Icallback) on_event);
}

static Ihandle *empty(Ihandle *(*make)(Ihandle **)) {
  Ihandle *none[1] = {0};
  return make(none);
}

void lug_done(void) {   // forgets the window, shown or not
  if (dialog) { IupDestroy(dialog); }
  else {
    if (column) { IupDestroy(column); }
    if (bar) { IupDestroy(bar); }
  }
  for (int i = 0; i < 8; ++i) {
    if (timers[i]) { IupDestroy(timers[i]); timers[i] = 0; }
  }
  key_id = 0;
  if (image) { IupDestroy(image); }
  free(pixels);
  free(kept);
  dialog = column = bar = canvas = image = 0;
  pixels = kept = 0;
  width = height = dirty = held = 0;
  box_top = menu_top = 0;
  head = tail = 0;
}

long lug_window(const char *a, long n) {   // 0 when there is no display
  if (!opened) {
    if (IupOpen(0, 0) == IUP_ERROR) { return 0; }
    IupSetGlobal("UTF8MODE", "YES");
    opened = 1;
  }
  lug_done();
  if (n > (long) sizeof(title) - 1) { n = sizeof(title) - 1; }
  memcpy(title, a, n);
  title[n] = 0;
  column = empty(IupVboxv);
  IupSetAttribute(column, "MARGIN", "8x8");
  IupSetAttribute(column, "GAP", "6");
  boxes[0] = column;
  return -1;
}

static Ihandle *add(Ihandle *ih) {   // at the end of the row or column being filled
  if (!column) { lug_window("Lugforth", 8); }
  if (column) { IupAppend(boxes[box_top], ih); }
  return ih;
}

static Ihandle *titled(Ihandle *ih, const char *a, long n) {
  set_str(ih, "TITLE", a, n);
  return ih;
}

void lug_label(const char *a, long n) {
  Ihandle *ih = add(IupLabel(0));
  titled(ih, a, n);
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");   // room for a longer text later
}

Ihandle *lug_last(void) {
  if (!column) { return 0; }
  Ihandle *box = boxes[box_top];
  int count = IupGetChildCount(box);
  return count ? IupGetChild(box, count - 1) : 0;
}

void lug_button(const char *a, long n, long id) {
  Ihandle *ih = add(IupButton(0));
  titled(ih, a, n);
  watch(ih, "ACTION", id);
}

Ihandle *lug_entry(void) {
  Ihandle *ih = add(IupText());
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  return ih;
}

Ihandle *lug_textarea(void) {
  Ihandle *ih = add(IupText());
  IupSetAttribute(ih, "MULTILINE", "YES");
  IupSetAttribute(ih, "EXPAND", "YES");
  IupSetAttribute(ih, "VISIBLELINES", "5");
  IupSetAttribute(ih, "VISIBLECOLUMNS", "30");
  return ih;
}

Ihandle *lug_check(const char *a, long n) { return titled(add(IupToggle(0)), a, n); }

Ihandle *lug_list(void) {
  Ihandle *ih = add(IupList());
  IupSetAttribute(ih, "EXPAND", "YES");
  IupSetAttribute(ih, "VISIBLELINES", "5");
  return ih;
}

Ihandle *lug_choice(void) {
  Ihandle *ih = add(IupList());
  IupSetAttribute(ih, "DROPDOWN", "YES");
  return ih;
}

Ihandle *lug_slider(void) {   // 0 to 100
  Ihandle *ih = add(IupVal("HORIZONTAL"));
  IupSetAttribute(ih, "MAX", "100");
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  return ih;
}

static int is(Ihandle *ih, const char *name) { return !strcmp(IupGetClassName(ih), name); }

// The items of a list or choice. LUGCOUNT counts them: before the window is shown the
// list takes them by number, after it by APPENDITEM.
void lug_add(Ihandle *ih, const char *a, long n) {
  if (!ih || !is(ih, "list")) { return; }
  int count = IupGetInt(ih, "LUGCOUNT") + 1;
  char *z = text_of(a, n);
  if (IupGetAttribute(ih, "WID")) {
    IupSetStrAttribute(ih, "APPENDITEM", z);
  } else {
    IupSetStrAttributeId(ih, "", count, z);
  }
  free(z);
  IupSetInt(ih, "LUGCOUNT", count);
  if (count == 1 && IupGetInt(ih, "DROPDOWN")) { IupSetAttribute(ih, "VALUE", "1"); }
}

void lug_clear(Ihandle *ih) {
  if (!ih || !is(ih, "list")) { return; }
  if (IupGetAttribute(ih, "WID")) {
    IupSetAttribute(ih, "REMOVEITEM", "ALL");
  } else {
    IupSetAttribute(ih, "1", 0);
  }
  IupSetInt(ih, "LUGCOUNT", 0);
}

void lug_on_change(Ihandle *ih, long id) {
  if (ih) { watch(ih, "VALUECHANGED_CB", id); }
}

static void open_box(Ihandle *(*make)(Ihandle **)) {
  Ihandle *box = add(empty(make));
  IupSetAttribute(box, "GAP", "6");
  if (box_top + 1 < DEPTH) { boxes[++box_top] = box; }
}

void lug_row(void) { open_box(IupHboxv); }
void lug_col(void) { open_box(IupVboxv); }
void lug_end(void) { if (box_top > 0) { --box_top; } }

void lug_menu(const char *a, long n) {   // a menu of the bar, or a submenu
  if (!column) { lug_window("Lugforth", 8); }
  if (!column || menu_top + 1 >= DEPTH) { return; }
  if (!bar) { bar = empty(IupMenuv); }
  Ihandle *menu = empty(IupMenuv);
  Ihandle *sub = IupSubmenu(0, menu);
  titled(sub, a, n);
  IupAppend(menu_top ? menus[menu_top] : bar, sub);
  menus[++menu_top] = menu;
}

void lug_menu_end(void) { if (menu_top > 0) { --menu_top; } }

void lug_item(const char *a, long n, long id) {
  if (!menu_top) { return; }
  Ihandle *ih = IupMenuItem(0);
  titled(ih, a, n);
  watch(ih, "ACTION", id);
  IupAppend(menus[menu_top], ih);
}

static const char *text_name(Ihandle *ih) {   // the attribute that holds the text of ih
  return is(ih, "label") || is(ih, "button") || is(ih, "toggle") ? "TITLE" : "VALUE";
}

void lug_set_text(Ihandle *ih, const char *a, long n) {
  if (!ih) { return; }
  set_str(ih, text_name(ih), a, n);
  if (dialog) { IupRefresh(ih); }
}

const char *lug_text(Ihandle *ih) {
  const char *z = ih ? IupGetAttribute(ih, text_name(ih)) : 0;
  return z ? z : "";
}

long lug_value(Ihandle *ih) {   // check: -1 or 0; list, choice: the item from 1, 0 for none; slider
  const char *z = ih ? IupGetAttribute(ih, "VALUE") : 0;
  if (!z) { return 0; }
  if (!strcmp(z, "ON")) { return -1; }
  if (!strcmp(z, "OFF")) { return 0; }
  return (long) (atof(z) + (atof(z) < 0 ? -0.5 : 0.5));
}

void lug_set_value(Ihandle *ih, long v) {
  if (!ih) { return; }
  if (is(ih, "toggle")) {
    IupSetAttribute(ih, "VALUE", v ? "ON" : "OFF");
  } else {
    IupSetInt(ih, "VALUE", (int) v);
  }
}

void lug_message(const char *a, long n) {
  if (!opened && !lug_window("Lugforth", 8)) { return; }
  char *z = text_of(a, n);
  IupMessage(title, z);
  free(z);
}

long lug_ask(const char *a, long n) {   // -1 for yes
  if (!opened && !lug_window("Lugforth", 8)) { return 0; }
  char *z = text_of(a, n);
  int answer = IupAlarm(title, z, "Yes", "No", 0);
  free(z);
  return answer == 1 ? -1 : 0;
}

void lug_set_title(const char *a, long n) {
  if (n > (long) sizeof(title) - 1) { n = sizeof(title) - 1; }
  memcpy(title, a, n);
  title[n] = 0;
  if (dialog) { IupSetStrAttribute(dialog, "TITLE", title); }
}

const char *lug_file(long save) {   // the file chosen, empty when cancelled
  static char path[4096];
  path[0] = 0;
  if (!opened && !lug_window("Lugforth", 8)) { return path; }
  Ihandle *ih = IupFileDlg();
  IupSetAttribute(ih, "DIALOGTYPE", save ? "SAVE" : "OPEN");
  if (dialog) { IupSetAttributeHandle(ih, "PARENTDIALOG", dialog); }
  IupPopup(ih, IUP_CENTER, IUP_CENTER);
  const char *value = IupGetAttribute(ih, "VALUE");
  if (IupGetInt(ih, "STATUS") != -1 && value) {
    strncpy(path, value, sizeof(path) - 1);
  }
  IupDestroy(ih);
  return path;
}

static int on_key(Ihandle *ih, int code) {
  (void) ih;
  push_event(key_id, 0, code, 0);
  return IUP_CONTINUE;
}

void lug_on_key(long id) {
  key_id = id;
  if (dialog) { IupSetCallback(dialog, "K_ANY", (Icallback) (void *) on_key); }
}

static int on_timer(Ihandle *ih) {   // once
  IupSetAttribute(ih, "RUN", "NO");
  push(IupGetInt(ih, "LUGID"));
  return IUP_DEFAULT;
}

// The action id once, in ms milliseconds. Asking again before it ran puts it off; 8 at a time.
void lug_after(long ms, long id) {
  for (int i = 0; i < 8; ++i) {
    if (timers[i] && IupGetInt(timers[i], "RUN") && IupGetInt(timers[i], "LUGID") == id) {
      IupSetAttribute(timers[i], "RUN", "NO");
    }
  }
  for (int i = 0; i < 8; ++i) {
    if (!timers[i]) { timers[i] = IupTimer(); }
    if (!IupGetInt(timers[i], "RUN")) {
      IupSetInt(timers[i], "TIME", ms < 1 ? 1 : (int) ms);
      IupSetInt(timers[i], "LUGID", (int) id);
      IupSetCallback(timers[i], "ACTION_CB", on_timer);
      IupSetAttribute(timers[i], "RUN", "YES");
      return;
    }
  }
}

long lug_show(void) {   // 0 when there is nothing to show
  if (!column || dialog) { return 0; }
  dialog = IupDialog(column);
  IupSetStrAttribute(dialog, "TITLE", title);
  if (bar) { IupSetAttributeHandle(dialog, "MENU", bar); }
  IupSetCallback(dialog, "CLOSE_CB", (Icallback) on_close);
  if (key_id) { IupSetCallback(dialog, "K_ANY", (Icallback) (void *) on_key); }
  IupShowXY(dialog, IUP_CENTER, IUP_CENTER);
  return -1;
}

// ---- The canvas: Forth draws into pixels, IUP shows them as an image ----

static void show_pixels(void) {   // a new image: IUP keeps the picture of a name
  Ihandle *old = image;
  image = IupImageRGBA(width, height, pixels);
  IupSetHandle("lugcanvas", image);
  if (old) { IupDestroy(old); }
  dirty = 0;
}

static int on_paint(Ihandle *ih) {
  if (!image || dirty) { show_pixels(); }
  IupDrawBegin(ih);
  IupDrawImage(ih, "lugcanvas", 0, 0, width, height);
  IupDrawEnd(ih);
  return IUP_DEFAULT;
}

static int on_button(Ihandle *ih, int button, int pressed, int x, int y, char *status) {
  (void) ih; (void) status;
  if (button == '1') {
    held = pressed;
    push_event(canvas_id, pressed ? 1 : 3, x, y);
  }
  return IUP_DEFAULT;
}

static int on_motion(Ihandle *ih, int x, int y, char *status) {
  (void) ih; (void) status;
  if (held) { push_event(canvas_id, 2, x, y); }
  return IUP_DEFAULT;
}

void lug_canvas(long w, long h, long id) {
  if (canvas || w < 1 || h < 1 || w > 4096 || h > 4096) { return; }
  char size[32];
  canvas = add(IupCanvas());
  if (!column) { canvas = 0; return; }
  width = (int) w;
  height = (int) h;
  canvas_id = id;
  pixels = (unsigned char *) malloc(4 * w * h);
  kept = (unsigned char *) malloc(4 * w * h);
  memset(pixels, 255, 4 * w * h);
  memcpy(kept, pixels, 4 * w * h);
  snprintf(size, sizeof(size), "%dx%d", width, height);
  IupSetStrAttribute(canvas, "RASTERSIZE", size);
  IupSetAttribute(canvas, "EXPAND", "NO");
  IupSetAttribute(canvas, "BORDER", "NO");
  IupSetCallback(canvas, "ACTION", (Icallback) on_paint);
  IupSetCallback(canvas, "BUTTON_CB", (Icallback) (void *) on_button);
  IupSetCallback(canvas, "MOTION_CB", (Icallback) (void *) on_motion);
  dirty = 1;
}

void lug_ink(long rgb) { ink = rgb; }
void lug_pen(long n) { pen = n < 1 ? 1 : n > 64 ? 64 : n; }

static void set_pixel(long x, long y) {
  if (x < 0 || y < 0 || x >= width || y >= height) { return; }
  unsigned char *p = pixels + 4 * (y * width + x);
  p[0] = (ink >> 16) & 255;
  p[1] = (ink >> 8) & 255;
  p[2] = ink & 255;
  p[3] = 255;
}

void lug_dot(long x, long y) {   // a round dot as wide as the pen
  if (!pixels) { return; }
  long lo = -(pen - 1) / 2, hi = pen / 2;
  for (long j = lo; j <= hi; ++j) {
    for (long i = lo; i <= hi; ++i) {
      long u = 2 * i - (lo + hi), v = 2 * j - (lo + hi);
      if (pen < 3 || u * u + v * v <= pen * pen) { set_pixel(x + i, y + j); }
    }
  }
  dirty = 1;
}

static long bounded(long v) { return v < -10000 ? -10000 : v > 10000 ? 10000 : v; }

void lug_line(long x0, long y0, long x1, long y1) {
  x0 = bounded(x0); y0 = bounded(y0); x1 = bounded(x1); y1 = bounded(y1);
  long dx = labs(x1 - x0), sx = x0 < x1 ? 1 : -1;
  long dy = -labs(y1 - y0), sy = y0 < y1 ? 1 : -1;
  long error = dx + dy;
  for (;;) {
    lug_dot(x0, y0);
    if (x0 == x1 && y0 == y1) { break; }
    long twice = 2 * error;
    if (twice >= dy) { error += dy; x0 += sx; }
    if (twice <= dx) { error += dx; y0 += sy; }
  }
}

void lug_rect(long x0, long y0, long x1, long y1) {
  lug_line(x0, y0, x1, y0);
  lug_line(x1, y0, x1, y1);
  lug_line(x1, y1, x0, y1);
  lug_line(x0, y1, x0, y0);
}

void lug_circle(long cx, long cy, long r) {
  cx = bounded(cx); cy = bounded(cy); r = bounded(labs(r));
  long x = r, y = 0, error = 1 - r;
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

long lug_pixel(long x, long y) {   // $RRGGBB, -1 outside
  if (!pixels || x < 0 || y < 0 || x >= width || y >= height) { return -1; }
  unsigned char *p = pixels + 4 * (y * width + x);
  return ((long) p[0] << 16) | (p[1] << 8) | p[2];
}

long lug_save(const char *a, long n) {   // the canvas as a PNG file, -1 when written
  if (!pixels || n < 1) { return 0; }
  char *path = text_of(a, n);
  Ihandle *picture = IupImageRGBA(width, height, pixels);
  long ok = IupImageSave(picture, path, "PNG");
  IupDestroy(picture);
  free(path);
  return ok ? -1 : 0;
}

// A picture file at the top left of the canvas, cut if larger, on white; -1 when read.
long lug_load(const char *a, long n) {
  if (!pixels || n < 1) { return 0; }
  char *path = text_of(a, n);
  void *handle = iupdrvImageLoad(path, IMAGE);
  free(path);
  if (!handle) { return 0; }
  int w = 0, h = 0, bpp = 0;
  long ok = 0;
  if (iupdrvImageGetInfo(handle, &w, &h, &bpp) && (bpp == 24 || bpp == 32) && w > 0 && h > 0) {
    int channels = bpp / 8;
    unsigned char *data = (unsigned char *) malloc((size_t) w * h * channels);
    iupdrvImageGetData(handle, data);
    lug_erase();
    for (int y = 0; y < h && y < height; ++y) {
      for (int x = 0; x < w && x < width; ++x) {
        unsigned char *from = data + (size_t) channels * (y * w + x);
        unsigned char *to = pixels + 4 * (y * width + x);
        int alpha = channels == 4 ? from[3] : 255;
        for (int c = 0; c < 3; ++c) {
          to[c] = (unsigned char) ((from[c] * alpha + 255 * (255 - alpha)) / 255);
        }
      }
    }
    free(data);
    dirty = 1;
    ok = -1;
  }
  iupdrvImageDestroy(handle, IMAGE);
  return ok;
}

// ---- Events ----

long lug_wait(void) {   // the next action, CLOSE_ID, or 0
  if (head == tail) {
    if (dirty && canvas && dialog) { show_pixels(); IupUpdate(canvas); }
    IupLoopStepWait();
  }
  if (head == tail) { return 0; }
  now = queue[head];
  head = (head + 1) % QUEUE;
  return now.id;
}

long lug_mouse_kind(void) { return now.mouse; }
long lug_mouse_x(void) { return now.x; }
long lug_mouse_y(void) { return now.y; }
long lug_key(void) { return now.x; }

// For the tests: what a click on this button, or on the item of that title, would do,
// and a mouse event on the canvas.
void lug_press(Ihandle *ih) {
  Icallback f = ih ? IupGetCallback(ih, "ACTION") : 0;
  if (f) { f(ih); }
}
void lug_test_key(long code) {
  if (key_id) { push_event(key_id, 0, code, 0); }
}
void lug_test_mouse(long mouse, long x, long y) {
  if (canvas) { push_event(canvas_id, mouse, x, y); }
}

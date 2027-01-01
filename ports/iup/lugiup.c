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

// The window words of ports/posix/ui.fs, on top of IUP; linked with it into liblugiup.so.
// Lugforth cannot be called from C: a click puts the number of its action in a queue
// that Forth reads (lug_wait). Strings come as address and length, cells as intptr_t.

#include <iup.h>
#include <iupdraw.h>
#include <iupkey.h>
#ifdef LUG_GTK
#include <gtk/gtk.h>
#endif
#ifdef __ANDROID__
#include <jni.h>
#include "iupandroid_jnimacros.h"
#endif
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

// from iup_attrib.h: an attribute written without its set function
void iupAttribSet(Ihandle *ih, const char *name, const char *value);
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
// a key has its code in x; win: the window it comes from
typedef struct { intptr_t id, mouse, x, y; int win; } Event;
static Event queue[QUEUE], now;
static int head, tail;

// the canvas of the window (one): its pixels, a kept copy, and the image IUP shows
#include "pixels.h"
#include "forthcode.h"
static Ihandle *canvas, *image;
static int held;
static intptr_t canvas_id;
static intptr_t resize_id;   // not 0: the canvas follows the size of the window
static Ihandle *timers[16];
static intptr_t key_id;
static char title[256];
// the pictures of the buttons: IUP does not destroy them with the
// window; each is kept with the number of its window
#define PICTURES 256
static Ihandle *pictures[PICTURES];
static int picture_win[PICTURES];
static int picture_count;
static int maximized;   // the window is shown maximized
// The desktop (ui_desktop.fs): a window holds an area, and the windows made after it are
// frames inside that area instead of windows of the system, with a title bar, menus as
// buttons and a grip, made of the widgets of the toolkit.
static Ihandle *area, *area_box;   // the area (its windows and icons), 0 for none; its colour
static int host_win = -1;      // the window that holds it
static int area_w, area_h;      // a fixed size of the area, 0 when it fills its window
static int top_win = -1;       // the inner window above the others
static Ihandle *frame, *frame_title, *frame_menus;   // the frame of an inner window
static int inner, frame_hidden, frame_big;   // inner: a frame, not a dialog
static int frame_x, frame_y, frame_w, frame_h;   // its place, and its size before maximized

// ---- Several windows. The state of the window being built, or whose action runs, is in
// the globals above (the code that builds and draws knows one window); the others keep
// theirs here. A window is a number from 0; the globals are swapped by use_window. ----
#define WINDOWS 16
typedef struct {
  Ihandle *dialog, *column, *bar, *boxes[DEPTH], *menus[DEPTH], *canvas, *image;
  Ihandle *frame, *frame_title, *frame_menus;
  int inner, frame_hidden, frame_big, frame_x, frame_y, frame_w, frame_h;
  int box_top, menu_top, held, width, height, dirty, maximized;
  unsigned char *pixels, *kept;
  intptr_t canvas_id, resize_id, key_id;
  char title[256];
} Window;
static Window windows[WINDOWS];
static int used[WINDOWS];
static int current;   // the window whose state is in the globals
static int main_win = -1;   // the first window shown: the others stay above it

static void save_window(void) {
  Window *w = &windows[current];
  w->dialog = dialog; w->column = column; w->bar = bar; w->canvas = canvas; w->image = image;
  w->frame = frame; w->frame_title = frame_title; w->frame_menus = frame_menus;
  w->inner = inner; w->frame_hidden = frame_hidden; w->frame_big = frame_big;
  w->frame_x = frame_x; w->frame_y = frame_y; w->frame_w = frame_w; w->frame_h = frame_h;
  memcpy(w->boxes, boxes, sizeof(boxes));
  memcpy(w->menus, menus, sizeof(menus));
  w->box_top = box_top; w->menu_top = menu_top; w->held = held; w->maximized = maximized;
  w->width = width; w->height = height; w->dirty = dirty; w->pixels = pixels; w->kept = kept;
  w->canvas_id = canvas_id; w->resize_id = resize_id; w->key_id = key_id;
  memcpy(w->title, title, sizeof(title));
}

static void load_window(int i) {
  Window *w = &windows[i];
  dialog = w->dialog; column = w->column; bar = w->bar; canvas = w->canvas; image = w->image;
  frame = w->frame; frame_title = w->frame_title; frame_menus = w->frame_menus;
  inner = w->inner; frame_hidden = w->frame_hidden; frame_big = w->frame_big;
  frame_x = w->frame_x; frame_y = w->frame_y; frame_w = w->frame_w; frame_h = w->frame_h;
  memcpy(boxes, w->boxes, sizeof(boxes));
  memcpy(menus, w->menus, sizeof(menus));
  box_top = w->box_top; menu_top = w->menu_top; held = w->held; maximized = w->maximized;
  width = w->width; height = w->height; dirty = w->dirty; pixels = w->pixels; kept = w->kept;
  canvas_id = w->canvas_id; resize_id = w->resize_id; key_id = w->key_id;
  memcpy(title, w->title, sizeof(title));
  current = i;
}

static void use_window(int i) {
  if (i == current || i < 0 || i >= WINDOWS) { return; }
  save_window();
  load_window(i);
}

static void tag(Ihandle *ih) { IupSetInt(ih, "LUGWIN", current + 1); }   // 0: not ours

static int win_of(Ihandle *ih) {   // the window of a widget, item, timer or dialog
  int k = ih ? IupGetInt(ih, "LUGWIN") : 0;
  if (!k && ih) {
    Ihandle *d = IupGetDialog(ih);
    k = d ? IupGetInt(d, "LUGWIN") : 0;
  }
  return k ? k - 1 : current;
}

static char *text_of(const char *a, intptr_t n) {   // a zero terminated copy, to free
  char *z = (char *) malloc(n + 1);
  memcpy(z, a, n);
  z[n] = 0;
  return z;
}

static void set_str(Ihandle *ih, const char *name, const char *a, intptr_t n) {
  char *z = text_of(a, n);
  IupSetStrAttribute(ih, name, z);
  free(z);
}

#ifdef __ANDROID__
static void wake(void);
#endif
static void push_event(int win, intptr_t id, intptr_t mouse, intptr_t x, intptr_t y) {
  int last = (tail + QUEUE - 1) % QUEUE;
  if (mouse == 7 && head != tail && queue[last].mouse == 7 && queue[last].id == id && queue[last].win == win) {
    queue[last].x = x;   // the mouse hovering: only where it is now matters
    queue[last].y = y;
    return;
  }
  int next = (tail + 1) % QUEUE;
  if (next != head) {
    Event e = {id, mouse, x, y, win};
    queue[tail] = e;
    tail = next;
  }
#ifdef __ANDROID__
  wake();
#endif
}
static void push(int win, intptr_t id) { push_event(win, id, 0, 0, 0); }

#ifdef __ANDROID__
// Android: Java owns the loop of the main thread, where Forth runs too. To wait, IupMainLoop
// handles its messages (IupCommon.modalPumpRun, as a modal IupPopup does) until a callback
// of ours puts an event in the queue: it then ends that pump, not one stacked above it.
JNIEnv *iupAndroid_GetEnvThreadSafe(void);
IUPJNI_DECLARE_CLASS_EXTERN(IupCommon);
static int pump_level = -1;   // the level of IupMainLoop that waits for an event, or -1
static void wake(void) {
  if (pump_level < 0 || IupMainLoopLevel() != pump_level) { return; }
  JNIEnv *env = iupAndroid_GetEnvThreadSafe();
  jclass cls = IUPJNI_FindClass(IupCommon, env, "io/github/gen2brain/iupgo/IupCommon");
  jmethodID m = (*env)->GetStaticMethodID(env, cls, "modalPumpExitTopmost", "()V");
  (*env)->CallStaticVoidMethod(env, cls, m);
  if ((*env)->ExceptionCheck(env)) { (*env)->ExceptionClear(env); }
  (*env)->DeleteLocalRef(env, cls);
  pump_level = -1;
}
static void wait_event(void) {
  static int started = 0;
  int was = pump_level;
  pump_level = IupMainLoopLevel() + 1;
  if (!started) {   // the first call ends the entry at once, unless a modal dialog is open
    started = 1;
    IupMainLoop();
    if (pump_level < 0 || head != tail) { pump_level = was; return; }
  }
  IupMainLoop();
  pump_level = was;
}
#endif

static int on_event(Ihandle *ih) { push(win_of(ih), IupGetInt(ih, "LUGID")); return IUP_DEFAULT; }
static int on_close(Ihandle *ih) { push(win_of(ih), CLOSE_ID); return IUP_IGNORE; }

static void watch(Ihandle *ih, const char *callback, intptr_t id) {
  tag(ih);
  IupSetInt(ih, "LUGID", (int) id);
  IupSetCallback(ih, callback, (Icallback) on_event);
}

static Ihandle *empty(Ihandle *(*make)(Ihandle **)) {
  Ihandle *none[1] = {0};
  return make(none);
}

static void code_forget(void);
static int code_win = -1;   // the window of the ui-code, -1 for none
static void forget_window(void) {   // the current one, shown or not
  if (current == host_win) {   // the inner windows go with the desktop
    int was = current;
    for (int i = 0; i < WINDOWS; ++i) {
      if (i != was && used[i] && windows[i].inner) { use_window(i); forget_window(); }
    }
    use_window(was);
    area = area_box = 0;
    host_win = -1;
  }
#ifdef __ANDROID__
  if (dialog && IupGetAttribute(dialog, "LUGRELAYOUT")) {
    IupDestroy((Ihandle *) IupGetAttribute(dialog, "LUGRELAYOUT"));
  }
#endif
  if (dialog) { IupDestroy(dialog); }
  else if (frame) {
    Ihandle *parent = IupGetParent(frame);
    IupDestroy(frame);
    if (bar) { IupDestroy(bar); }
    if (parent) { IupRefreshChildren(parent); }
  } else {
    if (column) { IupDestroy(column); }
    if (bar) { IupDestroy(bar); }
  }
  frame = frame_title = frame_menus = 0;
  inner = frame_hidden = frame_big = 0;
  for (int i = 0; i < 16; ++i) {
    if (timers[i] && win_of(timers[i]) == current) { IupDestroy(timers[i]); timers[i] = 0; }
  }
  if (code_win == current) { code_forget(); }
  if (image) { IupDestroy(image); }
  for (int i = picture_count - 1; i >= 0; --i) {   // the pictures of this window
    if (picture_win[i] != current) { continue; }
    IupDestroy(pictures[i]);
    pictures[i] = pictures[--picture_count];
    picture_win[i] = picture_win[picture_count];
  }
  free(pixels);
  free(kept);
  dialog = column = bar = canvas = image = 0;
  pixels = kept = 0;
  width = height = dirty = held = maximized = 0;
  resize_id = key_id = 0;
  box_top = menu_top = 0;
  int kept_events = head;   // its events still queued are dropped
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].win != current) { queue[kept_events] = queue[i]; kept_events = (kept_events + 1) % QUEUE; }
  }
  tail = kept_events;
  used[current] = 0;
  if (main_win == current) { main_win = -1; }
}

void lug_close(intptr_t win) {   // forgets that window
  int was = current;
  if (win < 0 || win >= WINDOWS || !used[win]) { return; }
  use_window((int) win);
  forget_window();
  if (was == win) {   // it was the current one: the desktop, or the first window, instead
    was = host_win >= 0 && used[host_win] ? host_win : main_win;
    if (was < 0 || !used[was]) { return; }
  }
  use_window(was);
}

void lug_done(void) {   // forgets every window, shown or not
  for (int i = 0; i < WINDOWS; ++i) {
    if (used[i]) { use_window(i); forget_window(); }
  }
  head = tail = 0;
}

intptr_t lug_this(void) { return current; }   // the window being built, or whose action runs

#ifdef _WIN32
#include <windows.h>
// The controls of today, as the manifest of this DLL (windows.rc) asks: lugforth.exe has none.
static void modern_controls(void) {
  HMODULE self;
  wchar_t path[MAX_PATH];
  ACTCTXW context;
  ULONG_PTR cookie;
  if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS
                          | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                          (LPCWSTR) &opened, &self)
      || !GetModuleFileNameW(self, path, MAX_PATH)) { return; }
  memset(&context, 0, sizeof(context));
  context.cbSize = sizeof(context);
  context.dwFlags = ACTCTX_FLAG_RESOURCE_NAME_VALID;
  context.lpSource = path;
  context.lpResourceName = MAKEINTRESOURCEW(2);
  HANDLE made = CreateActCtxW(&context);
  if (made != INVALID_HANDLE_VALUE) { ActivateActCtx(made, &cookie); }   // for good
}
#endif

intptr_t lug_window(const char *a, intptr_t n) {   // 0 when there is no display
  if (!opened) {
#ifdef _WIN32
    modern_controls();
#endif
    if (IupOpen(0, 0) == IUP_ERROR) { return 0; }
    IupSetGlobal("UTF8MODE", "YES");
    opened = 1;
  }
  int slot = 0;   // a free number; the other windows stay as they are
  while (slot < WINDOWS && used[slot]) { ++slot; }
  if (slot == WINDOWS) { return 0; }
  use_window(slot);
  used[slot] = 1;
  inner = area && host_win >= 0 && used[host_win];   // inside the desktop
  if (n > (intptr_t) sizeof(title) - 1) { n = sizeof(title) - 1; }
  memcpy(title, a, n);
  title[n] = 0;
  column = empty(IupVboxv);
  IupSetAttribute(column, "MARGIN", "8x8");
  IupSetAttribute(column, "GAP", "6");
  boxes[0] = column;
  return -1;
}

// a text or a list keeps the colour of fields: else it takes the one of a window of a
// desktop around it (BGCOLOR is inherited), grey like a field that cannot be typed in
static Ihandle *field(Ihandle *ih) {
  IupSetStrAttribute(ih, "BGCOLOR", IupGetGlobal("TXTBGCOLOR"));
  return ih;
}

static Ihandle *add(Ihandle *ih) {   // at the end of the row or column being filled
  if (!column) { lug_window("Lugforth", 8); }
  if (column) { IupAppend(boxes[box_top], ih); }
  tag(ih);
  return ih;
}

static Ihandle *titled(Ihandle *ih, const char *a, intptr_t n) {
  set_str(ih, "TITLE", a, n);
  return ih;
}

void lug_label(const char *a, intptr_t n) {
  Ihandle *ih = add(IupLabel(0));
  titled(ih, a, n);
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");   // room for a longer text later
}

// A width in pixels for a widget (the list of a history); 0: the width its content asks.
void lug_width(Ihandle *ih, intptr_t w) {
  if (!ih) { return; }
  if (w > 0) { IupSetStrf(ih, "RASTERSIZE", "%dx", (int) w); } else { IupSetAttribute(ih, "RASTERSIZE", NULL); }
}

// A label with its text on the right (the numbers of a calculator).
void lug_right(Ihandle *ih) {
  if (!ih) { return; }
  IupSetAttribute(ih, "ALIGNMENT", "ARIGHT:ACENTER");
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
}

// The text of a label or button in pt points, bold: the result of a calculator (the family stays).
void lug_font(Ihandle *ih, intptr_t pt) {
  if (!ih || pt < 6 || pt > 72) { return; }
  const char *old = IupGetAttribute(ih, "FONT");
  char family[96] = "Sans";
  if (old) {
    const char *comma = strchr(old, ',');
    size_t n = comma ? (size_t) (comma - old) : strlen(old);
    if (n > 0 && n < sizeof(family)) { memcpy(family, old, n); family[n] = 0; }
  }
  IupSetStrf(ih, "FONT", "%s, Bold %d", family, (int) pt);
}

// The widget takes the room the window gives it (the buttons of a calculator): its own size is the least.
void lug_stretch(Ihandle *ih) {
  if (ih) { IupSetAttribute(ih, "EXPAND", "YES"); }
}

// ---- The window zoom: the texts follow the size of the window ----
// lug_zoom asks it for the next window shown. At each resize the fonts of the widgets are the
// ones they had at first, times the smaller of the two ratios of the window to its first size
// (kept a bit lower, so that the new natural size always fits); never smaller than at first.

static int zoom_next = 0;
static int zooming = 0;
void lug_zoom(void) { zoom_next = 1; }

static void zoom_font(Ihandle *ih, double scale) {
  int pt = IupGetInt(ih, "LUGPT");
  if (pt <= 0) {
    pt = IupGetInt(ih, "FONTSIZE");
    if (pt < 4 || pt > 96) { return; }
    IupSetInt(ih, "LUGPT", pt);
  }
  int now = (int) (pt * scale + 0.5);
  if (now < pt) { now = pt; }
  if (now != IupGetInt(ih, "FONTSIZE")) {
    IupSetInt(ih, "FONTSIZE", now);
#ifdef LUG_GTK
    // IUP does not change the font of a button once it is shown: its label, then
    GtkWidget *w = (GtkWidget *) IupGetAttribute(ih, "WID");
    if (w && GTK_IS_BIN(w) && !strcmp(IupGetClassName(ih), "button")) {
      GtkWidget *label = gtk_bin_get_child(GTK_BIN(w));
      if (label && GTK_IS_LABEL(label)) {
        PangoFontDescription *d = pango_font_description_new();
        pango_font_description_set_size(d, now * PANGO_SCALE);
        gtk_widget_override_font(label, d);
        pango_font_description_free(d);
      }
    }
#endif
  }
}

static void zoom_tree(Ihandle *ih, double scale) {
  if (!IupGetChildCount(ih) && strcmp(IupGetClassName(ih), "menu")) { zoom_font(ih, scale); }
  for (Ihandle *c = IupGetNextChild(ih, 0); c; c = IupGetNextChild(ih, c)) { zoom_tree(c, scale); }
}

static int zoom_layout(Ihandle *timer) {
  Ihandle *dlg = (Ihandle *) IupGetAttribute(timer, "LUGDIALOG");
  IupSetAttribute(timer, "RUN", "NO");
  if (dlg) { IupRefresh(dlg); }
  return IUP_DEFAULT;
}

static int on_zoom(Ihandle *dlg, int w, int h) {
  if (zooming) { return IUP_DEFAULT; }
  int cw = w, ch = h, w0 = IupGetInt(dlg, "LUGW0"), h0 = IupGetInt(dlg, "LUGH0");   // the size given: the driver has not taken it yet
  if (w0 <= 0 || h0 <= 0 || cw <= 0 || ch <= 0) { return IUP_DEFAULT; }
  double s = (double) cw / w0, t = (double) ch / h0;
  s = (s < t ? s : t) * 0.94;
  if (s < 1.0) { s = 1.0; }
  zooming = 1;
  zoom_tree(IupGetChild(dlg, 0), s);
  zooming = 0;
  // the layout waits a little: RESIZE_CB comes before the driver has taken the new size
  Ihandle *timer = (Ihandle *) IupGetAttribute(dlg, "LUGZOOMTIMER");
  if (!timer) {
    timer = IupTimer();
    IupSetAttribute(timer, "TIME", "30");
    IupSetCallback(timer, "ACTION_CB", (Icallback) zoom_layout);
    IupSetAttribute(timer, "LUGDIALOG", (char *) dlg);
    IupSetAttribute(dlg, "LUGZOOMTIMER", (char *) timer);
  }
  IupSetAttribute(timer, "RUN", "NO");
  IupSetAttribute(timer, "RUN", "YES");
  return IUP_DEFAULT;
}

// once the window is shown: its size is the least, and the one the ratios start from
static void zoom_start(Ihandle *dlg) {
  int rw = 0, rh = 0, cw = 0, ch = 0;
  IupGetIntInt(dlg, "RASTERSIZE", &rw, &rh);
  IupGetIntInt(dlg, "CLIENTSIZE", &cw, &ch);
  if (rw <= 0 || cw <= 0) { return; }
  IupSetStrf(dlg, "MINSIZE", "%dx%d", rw, rh);
  IupSetInt(dlg, "LUGW0", cw);
  IupSetInt(dlg, "LUGH0", ch);
  IupSetCallback(dlg, "RESIZE_CB", (Icallback) (void *) on_zoom);
}

Ihandle *lug_last(void) {
  if (!column) { return 0; }
  Ihandle *box = boxes[box_top];
  int count = IupGetChildCount(box);
  return count ? IupGetChild(box, count - 1) : 0;
}

static int button_focus = 1;   // 0: the buttons made next cannot take the keyboard focus
void lug_button_focus(intptr_t f) { button_focus = f ? 1 : 0; }

static int button_width = 0;   // pixels of the buttons made next; 0: as wide as the text
void lug_button_width(intptr_t w) { button_width = w > 0 ? (int) w : 0; }

static long button_bg = -1, button_fg = -1;   // $rrggbb of the buttons made next; bg < 0: the colours of the system
void lug_button_color(intptr_t bg, intptr_t fg) { button_bg = bg < 0 ? -1 : (long) (bg & 0xffffff); button_fg = fg < 0 ? -1 : (long) (fg & 0xffffff); }

// The colours of a button: background and letters ($rrggbb), bg < 0 for those of the system.
static void button_colours(Ihandle *ih, long bg, long fg) {
#ifdef __HAIKU__
  // the button of IUP on Haiku draws its text in the colour of the system, whatever FGCOLOR says:
  // letters lighter than the background (white on blue) would be black on dark. Lighter ground then.
  if (bg >= 0 && fg >= 0) {
    int lb = (int) ((bg >> 16) & 255) + (int) ((bg >> 8) & 255) + (int) (bg & 255);
    int lf = (int) ((fg >> 16) & 255) + (int) ((fg >> 8) & 255) + (int) (fg & 255);
    if (lf > lb) {
      long r = ((bg >> 16) & 255), g = ((bg >> 8) & 255), b = (bg & 255);
      r += (255 - r) * 6 / 10;  g += (255 - g) * 6 / 10;  b += (255 - b) * 6 / 10;
      bg = (r << 16) | (g << 8) | b;
      fg = -1;
    }
  }
#endif
  if (bg >= 0) {
    IupSetStrf(ih, "BGCOLOR", "%d %d %d", (int) (bg >> 16) & 255, (int) (bg >> 8) & 255, (int) bg & 255);
    if (fg >= 0) {
      IupSetStrf(ih, "FGCOLOR", "%d %d %d", (int) (fg >> 16) & 255, (int) (fg >> 8) & 255, (int) fg & 255);
    } else {
      IupSetAttribute(ih, "FGCOLOR", NULL);
    }
  } else {
    IupSetAttribute(ih, "BGCOLOR", NULL);
    IupSetAttribute(ih, "FGCOLOR", NULL);
  }
}

// A button that exists already takes other colours (the keys of a calculator change with its page).
void lug_recolor(Ihandle *ih, intptr_t bg, intptr_t fg) {
  if (!ih) { return; }
  button_colours(ih, bg < 0 ? -1 : (long) (bg & 0xffffff), fg < 0 ? -1 : (long) (fg & 0xffffff));
  if (IupGetAttribute(ih, "WID")) { IupRedraw(ih, 0); }
}

void lug_button(const char *a, intptr_t n, intptr_t id) {
  Ihandle *ih = add(IupButton(0));
  if (button_width) { IupSetStrf(ih, "RASTERSIZE", "%dx", button_width); }
  if (button_bg >= 0) { button_colours(ih, button_bg, button_fg); }
  if (!button_focus) { IupSetAttribute(ih, "CANFOCUS", "NO"); }
  titled(ih, a, n);
  watch(ih, "ACTION", id);
}

// A button showing w by h pixels (red, green, blue, opacity), copied.
void lug_picture_button(const unsigned char *rgba, intptr_t w, intptr_t h, intptr_t id) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256 || picture_count >= PICTURES) { return; }
  Ihandle *ih = add(IupButton(0));
  if (!column) { return; }
  if (!button_focus) { IupSetAttribute(ih, "CANFOCUS", "NO"); }
  Ihandle *picture = IupImageRGBA((int) w, (int) h, rgba);
  picture_win[picture_count] = current;
  pictures[picture_count++] = picture;
  IupSetAttributeHandle(ih, "IMAGE", picture);
  watch(ih, "ACTION", id);
}

Ihandle *lug_entry(void) {
  Ihandle *ih = add(field(IupText()));
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  return ih;
}

Ihandle *lug_textarea(void) {
  Ihandle *ih = add(field(IupText()));
  IupSetAttribute(ih, "MULTILINE", "YES");
  IupSetAttribute(ih, "EXPAND", "YES");
  IupSetAttribute(ih, "VISIBLELINES", "5");
  IupSetAttribute(ih, "VISIBLECOLUMNS", "30");
  return ih;
}

// ---- ui-code: a text box for Forth, in colours, beside the list of the words it defines ----
// One per window. A change waits a little (a timer) before the colours are made again.
static Ihandle *code_text, *code_list, *code_timer, *code_focus, *code_left;   // code_left: "Words" and the list
static int code_wrap;   // ui-code-wrap!: long lines go on under
static int code_size = 10;   // the size of the font of the box and the list, in points (ui-code-size!)
static int *code_names;   // start and end of each name defined by :, in characters
static int code_count, code_cap;   // the names found, and room for them (code_size is the font)
static char *code_listed;   // the names shown in the list, one per line, to see a change
static intptr_t code_change_id;   // the action of ui-onchange on it, 0 for none

static void code_forget(void) {
  if (code_timer) { IupDestroy(code_timer); }
  if (code_focus) { IupDestroy(code_focus); }
  code_text = code_list = code_timer = code_focus = code_left = 0;
  free(code_names);
  free(code_listed);
  code_names = 0;
  code_listed = 0;
  code_count = code_cap = 0;
  code_change_id = 0;
  code_win = -1;
}

static int code_theme;

typedef struct { const char *t; int byte, chars; Ihandle *bulk; char *names; int names_len; } Colouring;

static int code_chars(Colouring *c, int to) {   // the character at the byte to (UTF-8)
  for (; c->byte < to; ++c->byte) {
    if (((unsigned char) c->t[c->byte] & 0xc0) != 0x80) { ++c->chars; }
  }
  return c->chars;
}

static void code_piece(void *ctx, int start, int end, int kind) {
  Colouring *c = (Colouring *) ctx;
  int a = code_chars(c, start), b = code_chars(c, end);
  Ihandle *tag = IupUser();
  IupSetStrf(tag, "SELECTIONPOS", "%d:%d", a, b);
  const unsigned char *rgb = CODE_THEMES[code_theme][kind];   // kind 1 to 7: after the paper
  IupSetStrf(tag, "FGCOLOR", "%d %d %d", rgb[0], rgb[1], rgb[2]);
  if (fc_bold(kind)) { IupSetAttribute(tag, "WEIGHT", "BOLD"); }
  if (fc_italic(kind)) { IupSetAttribute(tag, "ITALIC", "YES"); }
  if (fc_underline(kind)) { IupSetAttribute(tag, "UNDERLINE", "SINGLE"); }
  IupAppend(c->bulk, tag);
  if (kind != FC_DEFINED) { return; }
  if (code_count == code_cap) {
    code_cap = code_cap ? 2 * code_cap : 64;
    code_names = (int *) realloc(code_names, 2 * sizeof(int) * code_cap);
  }
  code_names[2 * code_count] = a;
  code_names[2 * code_count + 1] = b;
  ++code_count;
  c->names = (char *) realloc(c->names, c->names_len + (end - start) + 2);
  memcpy(c->names + c->names_len, c->t + start, end - start);
  c->names_len += end - start;
  c->names[c->names_len++] = '\n';
  c->names[c->names_len] = 0;
}

static void code_paper(void) {   // the paper and the plain text of the scheme
  const unsigned char (*t)[3] = CODE_THEMES[code_theme];
  IupSetStrf(code_text, "BGCOLOR", "%d %d %d", t[0][0], t[0][1], t[0][2]);
  IupSetStrf(code_text, "FGCOLOR", "%d %d %d", t[8][0], t[8][1], t[8][2]);
  IupSetStrf(code_list, "BGCOLOR", "%d %d %d", t[0][0], t[0][1], t[0][2]);
  IupSetStrf(code_list, "FGCOLOR", "%d %d %d", t[8][0], t[8][1], t[8][2]);
}

static void code_colour(void) {   // the colours and the list again, once the window is shown
  if (!code_text || !IupGetAttribute(code_text, "WID")) { return; }
  char *t = strdup(IupGetAttribute(code_text, "VALUE") ? IupGetAttribute(code_text, "VALUE") : "");
  Colouring c = {t, 0, 0, IupUser(), 0, 0};
  IupSetAttribute(c.bulk, "BULK", "YES");
  IupSetAttribute(c.bulk, "CLEANOUT", "YES");
  code_count = 0;
  forth_pieces(t, (int) strlen(t), code_piece, &c);
  IupSetAttribute(code_text, "ADDFORMATTAG_HANDLE", (char *) c.bulk);
  const char *names = c.names ? c.names : "";
  if (!code_listed || strcmp(code_listed, names)) {   // the list, when the names changed
    IupSetAttribute(code_list, "REMOVEITEM", "ALL");
    const char *at = names;
    while (*at) {
      const char *line = strchr(at, '\n');
      char *z = text_of(at, line - at);
      IupSetStrAttribute(code_list, "APPENDITEM", z);
      free(z);
      at = line + 1;
    }
    free(code_listed);
    code_listed = strdup(names);
  }
  free(c.names);
  free(t);
}

static int on_code_timer(Ihandle *ih) {
  IupSetAttribute(ih, "RUN", "NO");
  code_colour();
  return IUP_DEFAULT;
}

static int on_code_change(Ihandle *ih) {
  (void) ih;
  IupSetAttribute(code_timer, "RUN", "NO");
  IupSetAttribute(code_timer, "RUN", "YES");
  if (code_change_id) { push(code_win, code_change_id); }
  return IUP_DEFAULT;
}

// a click on a name: it is selected in the text, and shown. The list takes the focus
// after its callback: the text gets it back a moment later, so that typing goes there.
static int code_a, code_b;
static int on_code_focus(Ihandle *ih) {
  IupSetAttribute(ih, "RUN", "NO");
  if (!code_text) { return IUP_DEFAULT; }
  IupSetFocus(code_text);
  IupSetInt(code_text, "SCROLLTOPOS", code_a);
  IupSetStrf(code_text, "SELECTIONPOS", "%d:%d", code_a, code_b);
  return IUP_DEFAULT;
}
static int on_code_word(Ihandle *ih, char *text, int item, int state) {
  (void) ih;
  (void) text;
  if (state != 1 || item < 1 || item > code_count) { return IUP_DEFAULT; }
  code_a = code_names[2 * (item - 1)];
  code_b = code_names[2 * (item - 1) + 1];
  IupSetInt(code_text, "SCROLLTOPOS", code_a);
  IupSetStrf(code_text, "SELECTIONPOS", "%d:%d", code_a, code_b);
  IupSetAttribute(code_focus, "RUN", "YES");
  return IUP_DEFAULT;
}

static void code_font(void) {   // the font of the box (the list keeps the one of the dialog, smaller)
#ifdef _WIN32
  IupSetStrf(code_text, "FONT", "Courier New, %d", code_size);
#else
  IupSetStrf(code_text, "FONT", "Monospace, %d", code_size);
#endif
}

Ihandle *lug_code(void) {
  if (code_text) { return lug_textarea(); }   // one at a time
  code_win = current;
  Ihandle *label = IupLabel("Words");
  code_list = field(IupList());
  IupSetAttribute(code_list, "EXPAND", "VERTICAL");
  IupSetAttribute(code_list, "VISIBLECOLUMNS", "9");
  IupSetAttribute(code_list, "VISIBLELINES", "4");
  IupSetCallback(code_list, "ACTION", (Icallback) (void *) on_code_word);
  code_text = field(IupText());
  IupSetAttribute(code_text, "MULTILINE", "YES");
  IupSetAttribute(code_text, "FORMATTING", "YES");
  IupSetAttribute(code_text, "EXPAND", "YES");
  IupSetAttribute(code_text, "VISIBLELINES", "16");
  IupSetAttribute(code_text, "VISIBLECOLUMNS", "60");
  IupSetAttribute(code_text, "WORDWRAP", code_wrap ? "YES" : "NO");
  code_font();
  IupSetCallback(code_text, "VALUECHANGED_CB", (Icallback) on_code_change);
  code_paper();
  code_timer = IupTimer();
  IupSetAttribute(code_timer, "TIME", "250");
  IupSetCallback(code_timer, "ACTION_CB", (Icallback) on_code_timer);
  code_focus = IupTimer();
  IupSetAttribute(code_focus, "TIME", "30");
  IupSetCallback(code_focus, "ACTION_CB", (Icallback) on_code_focus);
  Ihandle *side[3] = {label, code_list, 0};
  Ihandle *left = IupVboxv(side);
  code_left = left;
  IupSetAttribute(left, "GAP", "2");
  Ihandle *both[3] = {left, code_text, 0};
  Ihandle *row = IupHboxv(both);
  IupSetAttribute(row, "GAP", "6");
  add(row);
  return code_text;
}

Ihandle *lug_check(const char *a, intptr_t n) { return titled(add(IupToggle(0)), a, n); }
// a radio button: IUP makes it one by its parent (lug_radio); the native Haiku library has its own
Ihandle *lug_option(const char *a, intptr_t n) { return lug_check(a, n); }

Ihandle *lug_list(void) {
  Ihandle *ih = add(field(IupList()));
  IupSetAttribute(ih, "EXPAND", "YES");
  IupSetAttribute(ih, "VISIBLELINES", "5");
  return ih;
}

Ihandle *lug_choice(void) {
  Ihandle *ih = add(field(IupList()));
  IupSetAttribute(ih, "DROPDOWN", "YES");
  if (!button_focus) { IupSetAttribute(ih, "CANFOCUS", "NO"); }   // as the buttons: ui-button-focus
  return ih;
}

Ihandle *lug_slider(void) {   // 0 to 100
  Ihandle *ih = add(IupVal("HORIZONTAL"));
  IupSetAttribute(ih, "MAX", "100");
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  return ih;
}

static int is(Ihandle *ih, const char *name) { return !strcmp(IupGetClassName(ih), name); }

// ---- More widgets: frame, radio group, tabs, spin box, progress bar, switch, tree, table ----
// The containers open a column like ui-col[ (lug_end closes any of them); the frame and the
// radio group wrap a box made empty, the tabs hold one box a tab.
static Ihandle *open_inner(Ihandle *wrap, Ihandle *inside) {
  IupSetAttribute(inside, "GAP", "6");
  if (box_top + 1 < DEPTH) { boxes[++box_top] = inside; }
  return wrap;
}

void lug_frame(const char *a, intptr_t n) {
  Ihandle *inside = empty(IupVboxv);
  IupSetAttribute(inside, "MARGIN", "6x6");
  Ihandle *ih = add(IupFrame(inside));
  titled(ih, a, n);
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  open_inner(ih, inside);
}

void lug_radio(void) {
  Ihandle *inside = empty(IupVboxv);
  open_inner(add(IupRadio(inside)), inside);
}

void lug_tabs(void) {
  Ihandle *ih = add(empty(IupTabsv));
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  if (box_top + 1 < DEPTH) { boxes[++box_top] = ih; }
}

void lug_tab(const char *a, intptr_t n) {
  Ihandle *inside = empty(IupVboxv);
  IupSetAttribute(inside, "MARGIN", "6x6");
  set_str(inside, "TABTITLE", a, n);
  add(inside);
  open_inner(inside, inside);
}

// A bar to drag between two panes: ui-split[ opens a row that waits for its two boxes (the
// first two things added), and the end makes them the two sides of an IupSplit, which takes
// the place of that row.
static Ihandle *open_box(Ihandle *(*make)(Ihandle **));
void lug_split(void) { open_box(IupHboxv); }

void lug_split_end(void) {
  if (box_top < 1) { return; }
  Ihandle *holder = boxes[box_top];
  Ihandle *parent = boxes[box_top - 1];
  if (IupGetChildCount(holder) >= 2) {
    Ihandle *left = IupGetChild(holder, 0);
    Ihandle *right = IupGetChild(holder, 1);
    IupDetach(left);
    IupDetach(right);
    IupSetAttribute(left, "EXPAND", "YES");
    IupSetAttribute(right, "EXPAND", "YES");
    Ihandle *split = IupSplit(left, right);
    IupSetAttribute(split, "ORIENTATION", "VERTICAL");   // a vertical bar: the panes side by side
    IupSetAttribute(split, "AUTOHIDE", "NO");
    IupSetAttribute(split, "EXPAND", "YES");
    IupSetAttribute(split, "MINMAX", "50:950");
    IupSetAttribute(split, "BARSIZE", "6");
    IupSetAttribute(split, "VALUE", "600");
    IupSetAttribute(split, "COLOR", "190 190 190");
    IupInsert(parent, holder, split);
    tag(split);
    IupDetach(holder);
    IupDestroy(holder);
  }
  --box_top;
}

Ihandle *lug_spin(void) {   // a number box with arrows, whole numbers
  Ihandle *ih = add(field(IupText()));
  IupSetAttribute(ih, "SPIN", "YES");
  IupSetAttribute(ih, "SPINAUTO", "YES");
  IupSetAttribute(ih, "SPINMIN", "0");
  IupSetAttribute(ih, "SPINMAX", "100");
  IupSetAttribute(ih, "VALUE", "0");
  IupSetAttribute(ih, "VISIBLECOLUMNS", "4");
  return ih;
}

void lug_spin_range(intptr_t lo, intptr_t hi, Ihandle *ih) {
  if (!ih) { return; }
  IupSetInt(ih, "SPINMIN", (int) lo);
  IupSetInt(ih, "SPINMAX", (int) hi);
}

Ihandle *lug_progress(void) {   // 0 to 100
  Ihandle *ih = add(IupProgressBar());
  IupSetAttribute(ih, "MAX", "100");
  IupSetAttribute(ih, "VALUE", "0");
  IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  IupSetAttribute(ih, "RASTERSIZE", "x16");
  return ih;
}

Ihandle *lug_switch(void) {
  Ihandle *ih = add(IupToggle(0));
#ifndef _WIN32   // IUP's switch is an owner drawn button there: Windows keeps no state for it,
  IupSetAttribute(ih, "SWITCH", "YES");   // it would read 0 for ever: a check box instead
#endif
  return ih;
}

// The tree is filled in the order it is shown, each line with its depth (0 for the top):
// the last node made at each depth is kept in LUGP<depth>.
static int on_tree_select(Ihandle *ih, int id, int status) {
  (void) id;
  if (status == 1) { push(win_of(ih), IupGetInt(ih, "LUGID")); }
  return IUP_DEFAULT;
}

Ihandle *lug_tree(void) {
  Ihandle *ih = add(IupTree());
  IupSetAttribute(ih, "ADDROOT", "NO");
  IupSetAttribute(ih, "EXPAND", "YES");
  IupSetAttribute(ih, "RASTERSIZE", "200x120");
  IupSetInt(ih, "LUGLAST", -1);
  return ih;
}

// IUP adds the nodes of a tree only once it is mapped: before the window is shown they wait here
#define PENDING 1024
static struct { Ihandle *ih; char *text; int depth, branch; } pending[PENDING];
static int pending_count;

static void tree_apply(Ihandle *ih, const char *z, int depth, int branch) {
  int last = IupGetInt(ih, "LUGLAST");   // the depth of the line before, -1 for none
  if (depth > last + 1) { depth = last + 1; }
  char key[32];
  const char *what;
  int ref;
  if (depth == 0 && last < 0) {
    ref = -1;
    what = branch ? "ADDBRANCH" : "ADDLEAF";
  } else if (depth > last) {   // first child of the line before
    snprintf(key, sizeof(key), "LUGP%d", depth - 1);
    ref = IupGetInt(ih, key);
    what = branch ? "ADDBRANCH" : "ADDLEAF";
  } else {   // after the last line of its own depth
    snprintf(key, sizeof(key), "LUGP%d", depth);
    ref = IupGetInt(ih, key);
    what = branch ? "INSERTBRANCH" : "INSERTLEAF";
  }
  IupSetStrAttributeId(ih, what, ref, z);
  snprintf(key, sizeof(key), "LUGP%d", depth);
  IupSetInt(ih, key, IupGetInt(ih, "LASTADDNODE"));
  IupSetInt(ih, "LUGLAST", depth);
}

static void tree_flush(void) {   // the lines kept for the trees that are mapped now
  int kept = 0;
  for (int i = 0; i < pending_count; ++i) {
    if (IupGetAttribute(pending[i].ih, "WID")) {
      tree_apply(pending[i].ih, pending[i].text, pending[i].depth, pending[i].branch);
      free(pending[i].text);
    } else {
      pending[kept++] = pending[i];
    }
  }
  pending_count = kept;
}

void lug_tree_add(const char *a, intptr_t n, intptr_t depth, intptr_t branch, Ihandle *ih) {
  if (!ih || !is(ih, "tree") || depth < 0 || depth > 30) { return; }
  if (IupGetAttribute(ih, "WID")) {
    char *z = text_of(a, n);
    tree_apply(ih, z, (int) depth, branch != 0);
    free(z);
  } else if (pending_count < PENDING) {
    pending[pending_count].ih = ih;
    pending[pending_count].text = text_of(a, n);
    pending[pending_count].depth = (int) depth;
    pending[pending_count].branch = branch != 0;
    ++pending_count;
  }
}

Ihandle *lug_table(intptr_t columns) {
  Ihandle *ih = add(IupTable());
  if (columns < 1) { columns = 1; }
  if (columns > 32) { columns = 32; }
  IupSetInt(ih, "NUMCOL", (int) columns);
  IupSetInt(ih, "NUMLIN", 0);
  IupSetAttribute(ih, "EXPAND", "YES");
  IupSetAttribute(ih, "RASTERSIZE", "320x120");
  IupSetAttribute(ih, "SHOWGRID", "YES");
  return ih;
}

// Row 0 is the header; the rows 1... are made by lug_table_add.
void lug_table_cell(const char *a, intptr_t n, intptr_t row, intptr_t col, Ihandle *ih) {
  if (!ih || !is(ih, "table") || col < 1 || row < 0) { return; }
  char *z = text_of(a, n);
  if (row == 0) {
    IupSetStrAttributeId(ih, "TITLE", (int) col, z);
  } else if (row <= IupGetInt(ih, "NUMLIN")) {
    IupSetStrAttributeId2(ih, "IDVALUE", (int) row, (int) col, z);
  }
  free(z);
}

void lug_table_add(Ihandle *ih) {
  if (!ih || !is(ih, "table")) { return; }
  IupSetInt(ih, "NUMLIN", IupGetInt(ih, "NUMLIN") + 1);
}

void lug_label_colour(intptr_t rgb, Ihandle *ih) {
  if (ih) { IupSetStrf(ih, "FGCOLOR", "%d %d %d", (int) (rgb >> 16 & 255), (int) (rgb >> 8 & 255), (int) (rgb & 255)); }
}

void lug_bold(Ihandle *ih) {
  if (!ih) { return; }
  const char *old = IupGetAttribute(ih, "FONT");
  char family[96] = "Sans";
  int pt = 10;
  if (old) {
    const char *comma = strchr(old, ',');
    size_t n = comma ? (size_t) (comma - old) : strlen(old);
    if (n > 0 && n < sizeof(family)) { memcpy(family, old, n); family[n] = 0; }
    const char *size = strrchr(old, ' ');
    if (size && atoi(size + 1) > 0) { pt = atoi(size + 1); }
  }
  IupSetStrf(ih, "FONT", "%s, Bold %d", family, pt);
}


// The items of a list or choice. LUGCOUNT counts them: before the window is shown the
// list takes them by number, after it by APPENDITEM.
void lug_add(Ihandle *ih, const char *a, intptr_t n) {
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

static int on_double(Ihandle *ih) { push(win_of(ih), IupGetInt(ih, "LUGDBL")); return IUP_DEFAULT; }
void lug_on_double(Ihandle *ih, intptr_t id) {   // a double click on a line of a list
  if (!ih) { return; }
  tag(ih);
  IupSetInt(ih, "LUGDBL", (int) id);
  IupSetCallback(ih, "DBLCLICK_CB", (Icallback) on_double);
}
void lug_on_change(Ihandle *ih, intptr_t id) {
  if (ih && ih == code_text) { code_change_id = id; return; }
  if (!ih) { return; }
  if (is(ih, "tree")) {
    tag(ih);
    IupSetInt(ih, "LUGID", (int) id);
    IupSetCallback(ih, "SELECTION_CB", (Icallback) (void *) on_tree_select);
  } else if (is(ih, "table")) {
    watch(ih, "CELLSELECTION_CB", id);
  } else if (is(ih, "tabs")) {
    watch(ih, "TABCHANGE_CB", id);
  } else {
    watch(ih, "VALUECHANGED_CB", id);
  }
}

static Ihandle *open_box(Ihandle *(*make)(Ihandle **)) {
  Ihandle *box = add(empty(make));
  IupSetAttribute(box, "GAP", "6");
  if (box_top + 1 < DEPTH) { boxes[++box_top] = box; }
  return box;
}

#if defined(__ANDROID__) || defined(LUG_ROWS_WRAP)
// on a phone a row goes on the next line where the screen ends: a multibox, as wide as
// the window, its height from the lines it had at the last layout
void lug_row(void) {
  Ihandle *box = open_box(IupMultiBoxv);
  IupSetAttribute(box, "GAPHORIZ", "6");
  IupSetAttribute(box, "GAPVERT", "6");
  IupSetAttribute(box, "EXPAND", "HORIZONTAL");
  IupSetAttribute(box, "LUGROW", "1");   // for rows_expand, once mapped
}
// The layout reads EXPAND of a container in its attributes, but the multibox keeps it
// elsewhere, as a control does, and the map drops it from them: written there again
// after the map, or the row takes all the height left in the window.
static void rows_expand(Ihandle *ih) {
  if (IupGetAttribute(ih, "LUGROW")) { iupAttribSet(ih, "EXPAND", "HORIZONTAL"); }
  for (Ihandle *c = IupGetNextChild(ih, 0); c; c = IupGetNextChild(ih, c)) { rows_expand(c); }
}
#else
void lug_row(void) { open_box(IupHboxv); }
#endif
void lug_col(void) { open_box(IupVboxv); }
void lug_end(void) { if (box_top > 0) { --box_top; } }

// A button that opens its menu under itself: the popup runs inside the click, where GTK
// has the event it needs (a popup asked later, from Forth, is not shown).
static int on_menu_button(Ihandle *ih) {
  Ihandle *menu = (Ihandle *) IupGetAttribute(ih, "LUGMENU");
  if (menu) {
    IupPopup(menu, IupGetInt(ih, "X"), IupGetInt(ih, "Y") + IupGetInt2(ih, "RASTERSIZE"));
  }
  return IUP_DEFAULT;
}

static Ihandle *menu_button(Ihandle *button, Ihandle *menu) {
  IupSetAttribute(button, "LUGMENU", (char *) menu);
  IupSetCallback(button, "ACTION", on_menu_button);
  tag(button);
  if (picture_count < PICTURES) {   // destroyed with the window
    picture_win[picture_count] = current;
    pictures[picture_count++] = menu;
  }
  return button;
}

// A picture button that opens a menu: its items follow, up to lug_menu_end.
void lug_picture_menu(const unsigned char *rgba, intptr_t w, intptr_t h) {
  if (!column) { lug_window("Lugforth", 8); }
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256 || menu_top + 1 >= DEPTH
      || picture_count + 2 >= PICTURES) { return; }
  Ihandle *button = add(IupButton(0));
  Ihandle *picture = IupImageRGBA((int) w, (int) h, rgba);
  picture_win[picture_count] = current;
  pictures[picture_count++] = picture;
  IupSetAttributeHandle(button, "IMAGE", picture);
  Ihandle *menu = empty(IupMenuv);
  menu_button(button, menu);
  menus[++menu_top] = menu;
}

void lug_menu(const char *a, intptr_t n) {   // a menu of the bar, or a submenu
  if (!column) { lug_window("Lugforth", 8); }
  if (!column || menu_top + 1 >= DEPTH) { return; }
  if (inner && !menu_top) {   // inside the desktop: a button of the row of menus
    if (!frame_menus) {
      frame_menus = empty(IupHboxv);
      IupSetAttribute(frame_menus, "GAP", "2");
      IupSetAttribute(frame_menus, "MARGIN", "4x0");
    }
    Ihandle *menu = empty(IupMenuv);
    Ihandle *button = IupButton(0);
    titled(button, a, n);
    IupSetAttribute(button, "FLAT", "YES");
    IupAppend(frame_menus, menu_button(button, menu));
    menus[++menu_top] = menu;
    return;
  }
  if (!bar && !menu_top) { bar = empty(IupMenuv); }
  Ihandle *menu = empty(IupMenuv);
  Ihandle *sub = IupSubmenu(0, menu);
  titled(sub, a, n);
  IupAppend(menu_top ? menus[menu_top] : bar, sub);
  menus[++menu_top] = menu;
}

void lug_menu_end(void) { if (menu_top > 0) { --menu_top; } }


// The widget shown or hidden; hidden, it takes no room.
// For ui-code it is the list of the words that goes (the box stays): more room for the code.
void lug_visible(Ihandle *ih, intptr_t f) {
  if (!ih) { return; }
  int code = ih == code_text && code_left;
  if (code) { ih = code_left; }
  IupSetAttribute(ih, "VISIBLE", f ? "YES" : "NO");
  IupSetAttribute(ih, "FLOATING", f ? "NO" : "IGNORE");
  if (IupGetAttribute(ih, "WID")) {
    Ihandle *dlg = IupGetDialog(ih);   // the window grows or shrinks with what it shows
    int cw = 0, ch = 0, fit = canvas && resize_id && dlg && IupGetDialog(canvas) == dlg && IupGetAttribute(canvas, "WID");
    if (fit) {
      // a canvas that follows the window is as large as it is now for this layout, not 160 pixels
      // (its MINSIZE); afterwards back to 160, so that the window can be made smaller again
      IupGetIntInt(canvas, "RASTERSIZE", &cw, &ch);
      if (cw > 0 && ch > 0) { IupSetStrf(canvas, "RASTERSIZE", "%dx%d", cw, ch); } else { fit = 0; }
    }
    if (dlg && dlg != ih && IupGetAttribute(dlg, "WID") && !IupGetInt(dlg, "MAXIMIZED")) { IupSetAttribute(dlg, "SIZE", NULL); IupSetAttribute(dlg, "RASTERSIZE", NULL); }
    IupRefresh(ih);
    if (dlg && dlg != ih && IupGetAttribute(dlg, "WID") && !IupGetInt(dlg, "MAXIMIZED")) { IupShowXY(dlg, IUP_CURRENT, IUP_CURRENT); }
    if (fit) { IupSetAttribute(canvas, "RASTERSIZE", "160x160"); }
  }
  if (code) {   // the list filled while it was hidden may not be there: made again, and the colours
    free(code_listed);
    code_listed = 0;
    code_colour();
  }
}

static void frame_place(void);
static void frame_raise(void);

void lug_maximize(void) {   // the window being built is shown maximized
  maximized = 1;
  if (dialog) { IupSetAttribute(dialog, "PLACEMENT", "MAXIMIZED"); IupShow(dialog); }
  if (frame && !frame_big) { frame_big = 1; frame_place(); }
}

void lug_front(intptr_t win) {   // that window above the others, and no longer minimized
  if (win < 0 || win >= WINDOWS || !used[win]) { return; }
  if (windows[win].inner || (win == current && inner)) {
    int was = current;
    use_window((int) win);
    if (frame) {
      if (frame_hidden) {
        frame_hidden = 0;
        IupSetAttribute(frame, "VISIBLE", "YES");
        IupSetAttribute(frame, "FLOATING", "NO");
        frame_place();
      }
      frame_raise();
      IupSetFocus(canvas ? canvas : frame);
    }
    use_window(was);
    return;
  }
  Ihandle *d = win == current ? dialog : windows[win].dialog;
  if (!d) { return; }
  if (IupGetAttribute(d, "MINIMIZED") && !strcmp(IupGetAttribute(d, "MINIMIZED"), "YES")) {
    IupSetAttribute(d, "PLACEMENT", "NORMAL");
  }
  IupShow(d);
  IupSetFocus(d);
}

void lug_item(const char *a, intptr_t n, intptr_t id) {
  if (!menu_top) { return; }
  Ihandle *ih = IupMenuItem(0);
  titled(ih, a, n);
  tag(ih);
  watch(ih, "ACTION", id);
  IupAppend(menus[menu_top], ih);
}

Ihandle *lug_check_item(const char *a, intptr_t n, intptr_t id) {   // with a tick, a handle
  if (!menu_top) { return 0; }
  Ihandle *ih = IupMenuItem(0);
  titled(ih, a, n);
  tag(ih);
  IupSetAttribute(ih, "AUTOTOGGLE", "YES");
  IupSetAttribute(ih, "VALUE", "OFF");
  watch(ih, "ACTION", id);
  IupAppend(menus[menu_top], ih);
  return ih;
}

static const char *text_name(Ihandle *ih) {   // the attribute that holds the text of ih
  return is(ih, "label") || is(ih, "button") || is(ih, "toggle") ? "TITLE" : "VALUE";
}

void lug_set_text(Ihandle *ih, const char *a, intptr_t n) {
  if (!ih) { return; }
  set_str(ih, text_name(ih), a, n);
  if (IupGetAttribute(ih, "WID")) { IupRefresh(ih); }   // shown: in any window
  if (ih == code_text) { code_colour(); }
}

const char *lug_text(Ihandle *ih) {
  const char *z = ih ? IupGetAttribute(ih, text_name(ih)) : 0;
  return z ? z : "";
}

intptr_t lug_value(Ihandle *ih) {   // check: -1 or 0; list, choice: the item from 1, 0 for none; slider
  if (ih && is(ih, "tree")) { return IupGetInt(ih, "VALUE") + 1; }   // the line from 1
  if (ih && is(ih, "tabs")) { return IupGetInt(ih, "VALUEPOS") + 1; }
  if (ih && is(ih, "split")) { return IupGetInt(ih, "VALUE"); }   // thousandths of the width
  if (ih && is(ih, "table")) {
    const char *cell = IupGetAttribute(ih, "FOCUSCELL");   // "line:column"
    return cell ? atoi(cell) : 0;
  }
  const char *z = ih ? IupGetAttribute(ih, "VALUE") : 0;
  if (!z) { return 0; }
  if (!strcmp(z, "ON")) { return -1; }
  if (!strcmp(z, "OFF")) { return 0; }
  return (intptr_t) (atof(z) + (atof(z) < 0 ? -0.5 : 0.5));
}

void lug_set_value(Ihandle *ih, intptr_t v) {
  if (!ih) { return; }
  if (is(ih, "toggle") || is(ih, "menuitem")) {
    IupSetAttribute(ih, "VALUE", v ? "ON" : "OFF");
  } else if (is(ih, "tree")) {
    IupSetInt(ih, "VALUE", (int) v - 1);
  } else if (is(ih, "tabs")) {
    IupSetInt(ih, "VALUEPOS", (int) v - 1);
  } else if (is(ih, "table")) {
    IupSetStrf(ih, "FOCUSCELL", "%d:1", (int) v);
  } else {
    IupSetInt(ih, "VALUE", (int) v);
  }
}

void lug_message(const char *a, intptr_t n) {
  if (!opened && !lug_window("Lugforth", 8)) { return; }
  char *z = text_of(a, n);
  IupMessage(title, z);
  free(z);
}

intptr_t lug_ask(const char *a, intptr_t n) {   // -1 for yes
  if (!opened && !lug_window("Lugforth", 8)) { return 0; }
  char *z = text_of(a, n);
  int answer = IupAlarm(title, z, "Yes", "No", 0);
  free(z);
  return answer == 1 ? -1 : 0;
}

void lug_set_title(const char *a, intptr_t n) {
  if (n > (intptr_t) sizeof(title) - 1) { n = sizeof(title) - 1; }
  memcpy(title, a, n);
  title[n] = 0;
  if (dialog) { IupSetStrAttribute(dialog, "TITLE", title); }
  if (frame_title) { IupUpdate(frame_title); }
}

const char *lug_file(intptr_t save) {   // the file chosen, empty when cancelled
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

intptr_t lug_colour(intptr_t rgb) {   // the colour chosen as $RRGGBB, -1 when cancelled
  if (!opened && !lug_window("Lugforth", 8)) { return -1; }
  Ihandle *ih = IupColorDlg();
  char value[32];
  snprintf(value, sizeof(value), "%d %d %d",
           (int) (rgb >> 16 & 255), (int) (rgb >> 8 & 255), (int) (rgb & 255));
  IupSetStrAttribute(ih, "VALUE", value);
  IupSetStrAttribute(ih, "TITLE", title);
  if (dialog) { IupSetAttributeHandle(ih, "PARENTDIALOG", dialog); }
  IupPopup(ih, IUP_CENTER, IUP_CENTER);
  intptr_t chosen = -1;
  int r, g, b;
  const char *z = IupGetAttribute(ih, "VALUE");
  if (IupGetInt(ih, "STATUS") == 1 && z && sscanf(z, "%d %d %d", &r, &g, &b) == 3) {
    chosen = (intptr_t) r << 16 | g << 8 | b;
  }
  IupDestroy(ih);
  return chosen;
}

// Esc is 27, as on the web and Haiku (IUP: K_ESC, $FF1B); the numeric keypad gives the characters
// of the main keys (digits, + - * / . , and its Enter, 13), as in the browser
static int same_key(int code) {
  int key = code & 0xffff, mods = code & ~0xffff;
  if (key == K_ESC) { return mods | 27; }
  if (key >= K_KP_0 && key <= K_KP_9) { return mods | ('0' + key - K_KP_0); }
  switch (key) {
    case K_KP_MULT: return mods | '*';
    case K_KP_PLUS: return mods | '+';
    case K_KP_MINUS: return mods | '-';
    case K_KP_DIV: return mods | '/';
    case K_KP_DECIMAL: return mods | '.';
    case K_KP_SEP: return mods | ',';
    case K_KP_CR: return mods | 13;
    default: return code;
  }
}

static int on_key(Ihandle *ih, int code) {
  Ihandle *focus = IupGetFocus();   // in the desktop: the inner window that has the focus
  int was = current, win = win_of(focus && IupGetInt(focus, "LUGWIN") ? focus : ih);
  if (win == host_win && top_win >= 0 && used[top_win]) {   // else the one above the others
    use_window(top_win);
    if (inner && !frame_hidden) { win = top_win; }
    use_window(was);
  }
  use_window(win);
  intptr_t id = key_id;
  use_window(was);
  if (id) { push_event(win, id, 0, same_key(code), 0); }
  return IUP_CONTINUE;
}

void lug_on_key(intptr_t id) {
  key_id = id;
  if (dialog) { IupSetCallback(dialog, "K_ANY", (Icallback) (void *) on_key); }
  if (inner && windows[host_win].dialog) {   // the keys come to the dialog of the desktop
    IupSetCallback(windows[host_win].dialog, "K_ANY", (Icallback) (void *) on_key);
  }
}

static int on_timer(Ihandle *ih) {   // once
  IupSetAttribute(ih, "RUN", "NO");
  push(win_of(ih), IupGetInt(ih, "LUGID"));
  return IUP_DEFAULT;
}

// The action id once, in ms milliseconds. Asking again before it ran puts it off; 16 at a time.
void lug_after(intptr_t ms, intptr_t id) {
  for (int i = 0; i < 16; ++i) {
    if (timers[i] && IupGetInt(timers[i], "RUN") && IupGetInt(timers[i], "LUGID") == id) {
      IupSetAttribute(timers[i], "RUN", "NO");
    }
  }
  for (int i = 0; i < 16; ++i) {
    if (!timers[i]) { timers[i] = IupTimer(); }
    if (!IupGetInt(timers[i], "RUN")) {
      IupSetInt(timers[i], "TIME", ms < 1 ? 1 : (int) ms);
      tag(timers[i]);
      IupSetInt(timers[i], "LUGID", (int) id);
      IupSetCallback(timers[i], "ACTION_CB", on_timer);
      IupSetAttribute(timers[i], "RUN", "YES");
      return;
    }
  }
}

static intptr_t frame_show(void);

static int on_host_resize(Ihandle *ih, int w, int h) {   // the size it has now, kept
  (void) w;
  (void) h;
  int cw = 0, ch = 0;
  IupGetIntInt(ih, "RASTERSIZE", &cw, &ch);   // once shown: the size it has, not the one asked
  if (cw > 0 && ch > 0) { IupSetStrf(ih, "RASTERSIZE", "%dx%d", cw, ch); }
  return IUP_DEFAULT;
}

#ifdef __ANDROID__
// RESIZE_CB comes before the driver takes the new width: the second layout waits a little
static int on_relayout(Ihandle *timer) {
  Ihandle *dlg = (Ihandle *) IupGetAttribute(timer, "LUGDIALOG");
  IupSetAttribute(timer, "RUN", "NO");
  if (dlg) { IupRefresh(dlg); }
  return IUP_DEFAULT;
}
static int on_android_resize(Ihandle *ih, int w, int h) {
  (void) w; (void) h;
  Ihandle *timer = (Ihandle *) IupGetAttribute(ih, "LUGRELAYOUT");
  if (!timer) {
    timer = IupTimer();
    IupSetAttribute(timer, "TIME", "30");
    IupSetCallback(timer, "ACTION_CB", (Icallback) on_relayout);
    IupSetAttribute(timer, "LUGDIALOG", (char *) ih);
    IupSetAttribute(ih, "LUGRELAYOUT", (char *) timer);
  }
  IupSetAttribute(timer, "RUN", "NO");
  IupSetAttribute(timer, "RUN", "YES");
  return IUP_DEFAULT;
}
#endif

intptr_t lug_show(void) {   // 0 when there is nothing to show
  if (inner) { intptr_t shown = frame_show(); tree_flush(); return shown; }
  if (!column || dialog) { return 0; }
  dialog = IupDialog(column);
  tag(dialog);
  IupSetStrAttribute(dialog, "TITLE", title);
  if (main_win >= 0 && main_win != current && windows[main_win].dialog) {   // above the first
    IupSetAttributeHandle(dialog, "PARENTDIALOG", windows[main_win].dialog);
  }
  if (main_win < 0) { main_win = current; }
  if (maximized) { IupSetAttribute(dialog, "PLACEMENT", "MAXIMIZED"); }
  if (bar) { IupSetAttributeHandle(dialog, "MENU", bar); }
  IupSetCallback(dialog, "CLOSE_CB", (Icallback) on_close);
  if (key_id) { IupSetCallback(dialog, "K_ANY", (Icallback) (void *) on_key); }
#ifdef __ANDROID__
  // the rows (multiboxes) know how many lines they take only after a layout at the width
  // Android gave: a second one at each new size
  IupSetCallback(dialog, "RESIZE_CB", (Icallback) (void *) on_android_resize);
#endif
#if defined(__ANDROID__) || defined(LUG_ROWS_WRAP)
  IupMap(dialog);
  rows_expand(dialog);
#endif
  if (pending_count) { IupMap(dialog); tree_flush(); }
  IupShowXY(dialog, IUP_CENTER, IUP_CENTER);
#ifdef __ANDROID__
  IupRefresh(dialog);
#endif
  code_colour();
  if (zoom_next) { zoom_next = 0; zoom_start(dialog); }
  // the first size was asked for: from now on the window may be made smaller
  if (canvas && resize_id) { IupSetAttribute(canvas, "RASTERSIZE", 0); }
  if (area_box && current == host_win) {
    // A layout of a dialog without a size of its own is made at its natural size, not at
    // the one the system gave it (maximized, only later): its size is kept at each resize.
    IupSetAttribute(dialog, "SHRINK", "YES");
    IupSetCallback(dialog, "RESIZE_CB", (Icallback) (void *) on_host_resize);
    if (area_w <= 0) { IupSetAttribute(area_box, "RASTERSIZE", "640x400"); }
    on_host_resize(dialog, 0, 0);
    IupRefresh(dialog);
  }
  return -1;
}

// ---- The desktop: its area, and the windows inside it ----

// The area of the window being built: the windows made after it go inside. The widgets
// declared up to lug_end go there too, placed with lug_move (the icons of the desktop).
Ihandle *lug_area(void) {
  if (!column) { lug_window("Lugforth", 8); }
  if (!column || area || box_top + 1 >= DEPTH) { return 0; }
  // a desktop: the bar above is as high as its buttons, the area touches the edges of the window
  IupSetAttribute(boxes[0], "MARGIN", "0x0");
  IupSetAttribute(boxes[0], "GAP", "0");
  area = empty(IupCboxv);
  IupSetAttribute(area, "EXPAND", "YES");
  // a container of IUP grows only when one of its children may: icons may not, so an empty
  // label that may keeps the area filling its window with no window open in it
  Ihandle *grow = IupLabel("");
  IupSetAttribute(grow, "EXPAND", "YES");
  IupAppend(area, grow);
  area_box = add(IupBackgroundBox(area));   // its own colour, under the windows
  IupSetAttribute(area_box, "EXPAND", "YES");
  IupSetAttribute(area_box, "RASTERSIZE", "1000x640");   // without a window manager to maximize
  IupSetAttribute(area_box, "BGCOLOR", "42 80 112");
  area_w = area_h = 0;
  host_win = current;
  boxes[++box_top] = area;
  return area;
}

static void area_fit(void) {   // the area at its fixed size, or filling its window
  if (!area_box) { return; }
  Ihandle *d = host_win >= 0 && used[host_win] ? (host_win == current ? dialog : windows[host_win].dialog) : 0;
  if (area_w > 0) {
    IupSetStrf(area_box, "RASTERSIZE", "%dx%d", area_w, area_h);
    IupSetAttribute(area_box, "EXPAND", "NO");
  } else {
    IupSetAttribute(area_box, "EXPAND", "YES");
    IupSetAttribute(area_box, "RASTERSIZE", d && IupGetAttribute(d, "WID") ? "640x400" : "1000x640");
  }
  if (d && IupGetAttribute(d, "WID")) {
    if (area_w > 0) { IupSetAttribute(d, "RASTERSIZE", 0); }   // it fits the area again
    IupRefresh(d);
  }
}

void lug_area_size(intptr_t w, intptr_t h) {   // 0 0: the area fills its window
  area_w = w > 0 && h > 0 ? (int) w : 0;
  area_h = w > 0 && h > 0 ? (int) h : 0;
  area_fit();
}

void lug_area_colour(intptr_t rgb) {   // $RRGGBB
  if (!area_box) { return; }
  IupSetStrf(area_box, "BGCOLOR", "%d %d %d", (int) (rgb >> 16) & 255, (int) (rgb >> 8) & 255,
             (int) rgb & 255);
  IupUpdate(area_box);
}

void lug_move(Ihandle *ih, intptr_t x, intptr_t y) {   // a widget of the area, at x, y
  if (!ih) { return; }
  IupSetInt(ih, "CX", (int) x);
  IupSetInt(ih, "CY", (int) y);
  if (IupGetAttribute(ih, "WID") && IupGetParent(ih)) { IupRefreshChildren(IupGetParent(ih)); }
}

// A flat button with a picture above its text: an icon of the desktop.
// under the mouse the theme lights a flat button: its text is then dark
static int on_icon_enter(Ihandle *ih) { IupSetAttribute(ih, "FGCOLOR", "0 0 0"); return IUP_DEFAULT; }
static int on_icon_leave(Ihandle *ih) { IupSetAttribute(ih, "FGCOLOR", "255 255 255"); return IUP_DEFAULT; }

// An icon dragged more than 4 pixels moves (a timer follows the pointer: a button gets no
// motion) instead of running: its action, kind 6, with its new place.
static void cursor_at(int *x, int *y);
static Ihandle *drag_icon, *drag_timer;
static int drag_x0, drag_y0, drag_cx, drag_cy, drag_moved;

static int on_drag_tick(Ihandle *t) {
  (void) t;
  if (!drag_icon) { return IUP_DEFAULT; }
  int x, y, w = 0, h = 0, aw = 0, ah = 0;
  cursor_at(&x, &y);
  if (!drag_moved && abs(x - drag_x0) + abs(y - drag_y0) < 5) { return IUP_DEFAULT; }
  drag_moved = 1;
  IupGetIntInt(drag_icon, "RASTERSIZE", &w, &h);
  if (area_box) { IupGetIntInt(area_box, "RASTERSIZE", &aw, &ah); }
  x = drag_cx + x - drag_x0;
  y = drag_cy + y - drag_y0;
  if (aw > 0 && x > aw - w) { x = aw - w; }
  if (ah > 0 && y > ah - h) { y = ah - h; }
  if (x < 0) { x = 0; }
  if (y < 0) { y = 0; }
  IupSetInt(drag_icon, "CX", x);
  IupSetInt(drag_icon, "CY", y);
  if (IupGetParent(drag_icon)) { IupRefreshChildren(IupGetParent(drag_icon)); }
  return IUP_DEFAULT;
}

static int on_icon_button(Ihandle *ih, int button, int pressed, int x, int y, char *status) {
  (void) x;
  (void) y;
  (void) status;
  if (button != IUP_BUTTON1) { return IUP_DEFAULT; }
  if (pressed) {
    drag_icon = ih;
    drag_moved = 0;
    cursor_at(&drag_x0, &drag_y0);
    drag_cx = IupGetInt(ih, "CX");
    drag_cy = IupGetInt(ih, "CY");
    if (!drag_timer) {
      drag_timer = IupTimer();
      IupSetAttribute(drag_timer, "TIME", "20");
      IupSetCallback(drag_timer, "ACTION_CB", on_drag_tick);
    }
    IupSetAttribute(drag_timer, "RUN", "YES");
  } else if (drag_icon == ih) {
    IupSetAttribute(drag_timer, "RUN", "NO");
    on_drag_tick(drag_timer);
    if (drag_moved) {
      IupSetAttribute(ih, "LUGMOVED", "1");   // the click that follows is not a click
      push_event(win_of(ih), IupGetInt(ih, "LUGID"), 6, IupGetInt(ih, "CX"), IupGetInt(ih, "CY"));
    }
    drag_icon = 0;
  }
  return IUP_DEFAULT;
}

static int on_icon_action(Ihandle *ih) {
  if (IupGetInt(ih, "LUGMOVED")) { IupSetAttribute(ih, "LUGMOVED", 0); return IUP_DEFAULT; }
  return on_event(ih);
}

void lug_icon(const unsigned char *rgba, intptr_t w, intptr_t h, const char *a, intptr_t n,
              intptr_t id) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256 || picture_count >= PICTURES) { return; }
  Ihandle *ih = add(IupButton(0));
  if (!column) { return; }
  Ihandle *picture = IupImageRGBA((int) w, (int) h, rgba);
  picture_win[picture_count] = current;
  pictures[picture_count++] = picture;
  IupSetAttributeHandle(ih, "IMAGE", picture);
  titled(ih, a, n);
  IupSetAttribute(ih, "IMAGEPOSITION", "TOP");
  IupSetAttribute(ih, "FLAT", "YES");
  IupSetAttribute(ih, "CANFOCUS", "NO");
  IupSetAttribute(ih, "FGCOLOR", "255 255 255");
  IupSetCallback(ih, "ENTERWINDOW_CB", on_icon_enter);
  IupSetCallback(ih, "LEAVEWINDOW_CB", on_icon_leave);
  watch(ih, "ACTION", id);
  IupSetCallback(ih, "ACTION", on_icon_action);
  IupSetCallback(ih, "BUTTON_CB", (Icallback) (void *) on_icon_button);
}


static void area_size(int *w, int *h) {
  *w = *h = 0;
  if (area_box) { IupGetIntInt(area_box, "RASTERSIZE", w, h); }
}

static void frame_place(void) {   // the frame of the current window, where it should be
  if (!frame) { return; }
  int aw, ah;
  area_size(&aw, &ah);
  if (frame_big && aw > 0) {
    IupSetInt(frame, "CX", 0);
    IupSetInt(frame, "CY", 0);
    IupSetStrf(frame, "RASTERSIZE", "%dx%d", aw, ah);
  } else {
    if (aw > 0) {   // its title stays in the area
      if (frame_x > aw - 60) { frame_x = aw - 60; }
      if (frame_y > ah - 24) { frame_y = ah - 24; }
    }
    if (frame_x < 0) { frame_x = 0; }
    if (frame_y < 0) { frame_y = 0; }
    if (aw > 0 && frame_w > 0) {   // as big as the area at most
      if (frame_w > aw - frame_x) { frame_w = aw - frame_x < 120 ? 120 : aw - frame_x; }
      if (frame_h > ah - frame_y) { frame_h = ah - frame_y < 80 ? 80 : ah - frame_y; }
    }
    IupSetInt(frame, "CX", frame_x);
    IupSetInt(frame, "CY", frame_y);
    if (frame_w > 0) { IupSetStrf(frame, "RASTERSIZE", "%dx%d", frame_w, frame_h); }
  }
  if (IupGetParent(frame)) { IupRefreshChildren(IupGetParent(frame)); }
}

// Above the others. GTK draws the children of a container in their order and gives the
// clicks by the stacking of their windows: the frame goes last, and its window on top.
static void frame_raise(void) {
  if (!frame) { return; }
  top_win = current;
#ifdef LUG_GTK
  GtkWidget *w = (GtkWidget *) IupGetAttribute(frame, "WID");
  GtkWidget *outer = w ? gtk_widget_get_parent(w) : 0;
  GtkWidget *fixed = outer ? gtk_widget_get_parent(outer) : 0;
  if (fixed && GTK_IS_FIXED(fixed)) {
    GList *kids = gtk_container_get_children(GTK_CONTAINER(fixed));
    GList *last = g_list_last(kids);
    int above = last && last->data == outer;
    g_list_free(kids);
    // taken out and put back, a text inside loses the focus: a click in it could not type
    GtkWidget *top = gtk_widget_get_toplevel(w);
    GtkWidget *focus = GTK_IS_WINDOW(top) ? gtk_window_get_focus(GTK_WINDOW(top)) : 0;
    if (!above) {   // already above the others: left in its place
      int x = 0, y = 0;
      gtk_container_child_get(GTK_CONTAINER(fixed), outer, "x", &x, "y", &y, NULL);
      g_object_ref(outer);
      gtk_container_remove(GTK_CONTAINER(fixed), outer);
      gtk_fixed_put(GTK_FIXED(fixed), outer, x, y);
      g_object_unref(outer);
      if (focus && gtk_widget_is_ancestor(focus, outer)) { gtk_widget_grab_focus(focus); }
    }
    // the focus left in a window now under it goes: a click there takes it back (on_set_focus)
    if (focus && !gtk_widget_is_ancestor(focus, outer) && GTK_IS_WINDOW(top)) {
      gtk_window_set_focus(GTK_WINDOW(top), NULL);
    }
    if (gtk_widget_get_window(w)) { gdk_window_raise(gtk_widget_get_window(w)); }
    gtk_widget_queue_draw(fixed);
  }
#else
  IupSetAttribute(frame, "ZORDER", "TOP");
#endif
}

#ifdef LUG_GTK
// a click in a text or a list of a window under another one: the widget takes the click,
// the frame does not see it; the focus that comes in brings that window above
static void on_set_focus(GtkWindow *top, GtkWidget *widget, gpointer data) {
  (void) top; (void) data;
  if (!widget) { return; }
  int was = current;
  for (int i = 0; i < WINDOWS; ++i) {
    if (i == top_win || !used[i]) { continue; }
    use_window(i);
    GtkWidget *w = frame ? (GtkWidget *) IupGetAttribute(frame, "WID") : 0;
    GtkWidget *outer = w ? gtk_widget_get_parent(w) : 0;
    if (inner && !frame_hidden && outer && gtk_widget_is_ancestor(widget, outer)) {
      frame_raise();
      break;
    }
  }
  use_window(was);
}

static int frame_under(GtkWidget *widget) {   // the inner window that holds this widget, or -1
  int was = current, found = -1;
  for (int i = 0; i < WINDOWS && widget; ++i) {
    if (!used[i]) { continue; }
    use_window(i);
    GtkWidget *w = frame ? (GtkWidget *) IupGetAttribute(frame, "WID") : 0;
    GtkWidget *outer = w ? gtk_widget_get_parent(w) : 0;
    if (inner && !frame_hidden && outer && (widget == outer || gtk_widget_is_ancestor(widget, outer))) {
      found = i;
    }
  }
  use_window(was);
  return found;
}

// raised once the click is given to its widget: taken out of its container during the
// click, the widget was gone (GTK-CRITICAL) and a text lost it
static gboolean raise_later(gpointer data) {
  int win = GPOINTER_TO_INT(data) - 1;
  if (win >= 0 && win < WINDOWS && used[win] && win != top_win) {
    int was = current;
    use_window(win);
    frame_raise();
    use_window(was);
  }
  return G_SOURCE_REMOVE;
}

static void on_any_press(GtkGestureMultiPress *g, gint n, gdouble x, gdouble y, gpointer data) {
  (void) n; (void) x; (void) y; (void) data;
  (void) g;
  GdkEvent *e = gtk_get_current_event();   // the click being given
  GtkWidget *widget = e ? gtk_get_event_widget(e) : 0;
  if (e) { gdk_event_free(e); }
  int win = frame_under(widget);
  if (win >= 0 && win != top_win) { g_idle_add(raise_later, GINT_TO_POINTER(win + 1)); }
}

static void watch_focus(void) {   // once for the window of the desktop
  GtkWidget *w = frame ? (GtkWidget *) IupGetAttribute(frame, "WID") : 0;
  GtkWidget *top = w ? gtk_widget_get_toplevel(w) : 0;
  if (!top || !GTK_IS_WINDOW(top) || g_object_get_data(G_OBJECT(top), "lug-focus")) { return; }
  g_object_set_data(G_OBJECT(top), "lug-focus", top);
  g_signal_connect(top, "set-focus", G_CALLBACK(on_set_focus), 0);
  GtkGesture *g = gtk_gesture_multi_press_new(top);
  gtk_event_controller_set_propagation_phase(GTK_EVENT_CONTROLLER(g), GTK_PHASE_CAPTURE);
  g_signal_connect(g, "pressed", G_CALLBACK(on_any_press), 0);
  g_object_set_data_full(G_OBJECT(top), "lug-press", g, g_object_unref);
}
#else
static void watch_focus(void) { }
#endif

static void cursor_at(int *x, int *y) {   // the mouse on the screen
  const char *at = IupGetGlobal("CURSORPOS");
  *x = *y = 0;
  if (at) { sscanf(at, "%d%*c%d", x, y); }
}

// dragging the title (moves) or the grip (sizes) of an inner window
static int drag_win = -1, drag_grip, drag_cx, drag_cy, drag_a, drag_b;

static int on_frame_press(Ihandle *ih, int button, int pressed, int x, int y, char *status) {
  (void) x; (void) y;
  if (button != '1') { return IUP_DEFAULT; }
  int was = current, win = win_of(ih);
  use_window(win);
  if (pressed) {
#ifdef LUG_GTK
    // after the click: taken out and put back now, the pressed title lost its window and
    // GTK kept its grab, so that the next click went nowhere
    if (win != top_win) { g_idle_add(raise_later, GINT_TO_POINTER(win + 1)); }
#else
    frame_raise();
#endif
    if (iup_isdouble(status) && !IupGetInt(ih, "LUGGRIP")) {   // a double click: maximized or back
      frame_big = !frame_big;
      frame_place();
    } else if (!frame_big) {
      drag_win = win;
      drag_grip = IupGetInt(ih, "LUGGRIP");
      cursor_at(&drag_cx, &drag_cy);
      if (drag_grip) {
        IupGetIntInt(frame, "RASTERSIZE", &drag_a, &drag_b);
      } else {
        drag_a = frame_x;
        drag_b = frame_y;
      }
    }
  } else {
    drag_win = -1;
  }
  use_window(was);
  return IUP_DEFAULT;
}

static int on_frame_motion(Ihandle *ih, int x, int y, char *status) {
  (void) x; (void) y;
  int win = win_of(ih);
  if (drag_win != win || !iup_isbutton1(status)) { return IUP_DEFAULT; }
  int was = current, cx, cy;
  use_window(win);
  cursor_at(&cx, &cy);
  if (drag_grip) {
    frame_w = drag_a + cx - drag_cx;
    frame_h = drag_b + cy - drag_cy;
    if (frame_w < 120) { frame_w = 120; }
    if (frame_h < 80) { frame_h = 80; }
  } else {
    frame_x = drag_a + cx - drag_cx;
    frame_y = drag_b + cy - drag_cy;
  }
  frame_place();
  use_window(was);
  return IUP_DEFAULT;
}

static int on_frame_button(Ihandle *ih) {   // minimize, maximize, close
  int was = current, win = win_of(ih);
  const char *what = IupGetAttribute(ih, "LUGFRAME");
  use_window(win);
  if (what && *what == 'n') {   // hidden: the task bar brings it back
    frame_hidden = 1;
    IupSetAttribute(frame, "VISIBLE", "NO");
    IupSetAttribute(frame, "FLOATING", "IGNORE");
    IupRefreshChildren(IupGetParent(frame));
  } else if (what && *what == 'x') {
    frame_big = !frame_big;
    frame_place();
    frame_raise();
  } else {
    push(win, CLOSE_ID);
  }
  use_window(was);
  return IUP_DEFAULT;
}

static Ihandle *frame_button(const char *title, const char *what) {
  Ihandle *ih = IupButton(title);
  IupSetAttribute(ih, "LUGFRAME", what);
  IupSetAttribute(ih, "FLAT", "YES");
  IupSetAttribute(ih, "CANFOCUS", "NO");
  IupSetAttribute(ih, "PADDING", "6x0");
  IupSetCallback(ih, "ACTION", on_frame_button);
  tag(ih);
  return ih;
}

// The colour of the title bars of the windows of the desktop, -1 for that of the system.
static intptr_t title_rgb = -1;

static void title_colours(Ihandle *bar) {   // a title bar (its background box) in title_rgb
  if (!bar) { return; }
  char back[32], ink[32];
  if (title_rgb < 0) {
    snprintf(back, sizeof(back), "%s", IupGetGlobal("DLGBGCOLOR"));
    snprintf(ink, sizeof(ink), "%s", IupGetGlobal("DLGFGCOLOR"));
  } else {
    int r = (int) (title_rgb >> 16) & 255, g = (int) (title_rgb >> 8) & 255, b = (int) title_rgb & 255;
    snprintf(back, sizeof(back), "%d %d %d", r, g, b);
    snprintf(ink, sizeof(ink), "%s", r * 299 + g * 587 + b * 114 < 140000 ? "255 255 255" : "0 0 0");
  }
  IupSetStrAttribute(bar, "BGCOLOR", back);
  Ihandle *row = IupGetChild(bar, 0);
  for (int i = 0; row && i < IupGetChildCount(row); ++i) {
    Ihandle *c = IupGetChild(row, i);
    IupSetStrAttribute(c, "BGCOLOR", back);
    IupSetStrAttribute(c, "FGCOLOR", ink);
    IupSetStrAttribute(c, "LUGINK", ink);
    IupUpdate(c);
  }
  IupUpdate(bar);
}

static Ihandle *title_bar_of(Ihandle *f) {   // the background box of its title bar
  Ihandle *box = f ? IupGetChild(f, 0) : 0;
  return box ? IupGetChild(box, 0) : 0;
}

void lug_title_colour(intptr_t rgb) {   // $RRGGBB, or -1
  title_rgb = rgb < 0 ? -1 : rgb & 0xffffff;
  for (int i = 0; i < WINDOWS; ++i) {
    Ihandle *f = i == current ? frame : (used[i] ? windows[i].frame : 0);
    if (f) { title_colours(title_bar_of(f)); }
  }
}

// the title bar and the grip are canvases: a label gets no motion while the button is held
static int on_title_paint(Ihandle *ih) {
  int was = current, w, h;
  use_window(win_of(ih));
  IupDrawBegin(ih);
  IupDrawGetSize(ih, &w, &h);
  int grip = IupGetInt(ih, "LUGGRIP");
  const char *back = !grip && IupGetAttribute(ih, "LUGINK") ? IupGetAttribute(ih, "BGCOLOR") : 0;
  const char *ink = !grip ? IupGetAttribute(ih, "LUGINK") : 0;
  IupSetStrAttribute(ih, "DRAWCOLOR", back ? back : IupGetGlobal("DLGBGCOLOR"));
  IupSetAttribute(ih, "DRAWSTYLE", "FILL");
  IupDrawRectangle(ih, 0, 0, w - 1, h - 1);
  IupSetStrAttribute(ih, "DRAWCOLOR", ink ? ink : IupGetGlobal("DLGFGCOLOR"));
  if (IupGetInt(ih, "LUGGRIP")) {
    for (int i = 0; i < 4; ++i) { IupDrawLine(ih, w - 3 - 3 * i, h - 2, w - 2, h - 3 - 3 * i); }
  } else {
    int tw, th;
    IupSetAttribute(ih, "DRAWFONT", "Sans, Bold 10");
    IupDrawGetTextSize(ih, title, -1, &tw, &th);
    IupDrawText(ih, title, -1, 4, (h - th) / 2, -1, -1);
  }
  IupDrawEnd(ih);
  use_window(was);
  return IUP_DEFAULT;
}

static Ihandle *frame_canvas(int grip) {
  Ihandle *ih = IupCanvas();
  IupSetAttribute(ih, "BORDER", "NO");
  IupSetAttribute(ih, "CANFOCUS", "NO");
  IupSetAttribute(ih, "RASTERSIZE", grip ? "14x14" : "60x24");
  if (grip) {
    IupSetAttribute(ih, "LUGGRIP", "1");
    IupSetAttribute(ih, "CURSOR", "RESIZE_SE");
  } else {
    IupSetAttribute(ih, "EXPAND", "HORIZONTAL");
  }
  IupSetCallback(ih, "ACTION", on_title_paint);
  IupSetCallback(ih, "BUTTON_CB", (Icallback) (void *) on_frame_press);
  IupSetCallback(ih, "MOTION_CB", (Icallback) (void *) on_frame_motion);
  tag(ih);
  return ih;
}

static intptr_t frame_show(void) {
  if (!column || frame || !area) { return 0; }
  frame_title = frame_canvas(0);
  {   // wide enough for its title (about 8 pixels a character, in bold)
    int chars = 0;
    for (const char *c = title; *c; ++c) { if ((*c & 0xc0) != 0x80) { ++chars; } }
    IupSetStrf(frame_title, "RASTERSIZE", "%dx24", chars * 9 + 16 < 60 ? 60 : chars * 9 + 16);
  }
  Ihandle *titlebar = IupHbox(frame_title, frame_button("\xe2\x80\x93", "n"),
                              frame_button("\xe2\x96\xa1", "x"), frame_button("\xc3\x97", "c"), NULL);
  IupSetAttribute(titlebar, "MARGIN", "8x2");
  IupSetAttribute(titlebar, "EXPAND", "HORIZONTAL");
  IupSetAttribute(titlebar, "ALIGNMENT", "ACENTER");
  Ihandle *grip = frame_canvas(1);
  Ihandle *gripbar = IupHbox(IupFill(), grip, NULL);
  IupSetAttribute(gripbar, "MARGIN", "2x0");
  IupSetAttribute(gripbar, "EXPAND", "HORIZONTAL");
  Ihandle *rule = IupLabel(0);
  IupSetAttribute(rule, "SEPARATOR", "HORIZONTAL");
  Ihandle *titlebg = IupBackgroundBox(titlebar);
  IupSetAttribute(titlebg, "EXPAND", "HORIZONTAL");
  tag(titlebg);
  Ihandle *box = IupVbox(titlebg, rule, NULL);
  if (frame_menus) { IupAppend(box, frame_menus); }
  IupAppend(box, column);
  IupAppend(box, gripbar);
  IupSetAttribute(box, "GAP", "0");
  IupSetAttribute(box, "MARGIN", "0x0");
  frame = IupBackgroundBox(box);
  IupSetAttribute(frame, "BORDER", "YES");
  IupSetCallback(frame, "BUTTON_CB", (Icallback) (void *) on_frame_press);   // a click on it: above
  IupSetCallback(frame, "MOTION_CB", (Icallback) (void *) on_frame_motion);
  IupSetStrAttribute(frame, "BGCOLOR", IupGetGlobal("DLGBGCOLOR"));
  tag(frame);
  tag(box);
  tag(titlebar);
  tag(gripbar);
  int shown = 0;   // a little lower and to the right of the one before
  for (int i = 0; i < WINDOWS; ++i) { if (i != current && used[i] && windows[i].frame) { ++shown; } }
  frame_x = 24 + 28 * (shown % 10);
  frame_y = 16 + 28 * (shown % 10);
  frame_w = frame_h = 0;
  IupSetInt(frame, "CX", frame_x);
  IupSetInt(frame, "CY", frame_y);
  IupAppend(area, frame);
  IupMap(frame);
  watch_focus();
  title_colours(titlebg);
  IupRefresh(area);
  IupGetIntInt(frame, "RASTERSIZE", &frame_w, &frame_h);   // kept: the canvas may then shrink
  if (canvas && resize_id) { IupSetAttribute(canvas, "RASTERSIZE", 0); }
  if (maximized) { frame_big = 1; }
  frame_place();
  frame_raise();
  if (canvas) { IupSetFocus(canvas); }
  if (key_id && windows[host_win].dialog) {
    IupSetCallback(windows[host_win].dialog, "K_ANY", (Icallback) (void *) on_key);
  }
  code_colour();
  return -1;
}

// ---- The canvas: Forth draws into pixels, IUP shows them as an image ----

static const char *image_name(void) {   // IUP draws a picture known by its name
  static char name[32];
  snprintf(name, sizeof(name), "lugcanvas%d", current);
  return name;
}

static void show_pixels(void) {   // a new image: IUP keeps the picture of a name
  Ihandle *old = image;
  image = IupImageRGBA(width, height, pixels);
  IupSetHandle(image_name(), image);
  if (old) { IupDestroy(old); }
  dirty = 0;
}

// the callbacks of a canvas: its window is put in the globals, then the one that was back
static int on_paint(Ihandle *ih) {
  int was = current;
  use_window(win_of(ih));
  if (pixels) {
    if (!image || dirty) { show_pixels(); }
    IupDrawBegin(ih);
    IupDrawImage(ih, image_name(), 0, 0, width, height);
    IupDrawEnd(ih);
  }
  use_window(was);
  return IUP_DEFAULT;
}

static int on_button(Ihandle *ih, int button, int pressed, int x, int y, char *status) {
  (void) status;
  if (pressed && IupGetInt(ih, "LUGKEYS")) { IupSetFocus(ih); }   // its keys come here
  if (button == '1') {
    int was = current, win = win_of(ih);
    use_window(win);
    held = pressed;
    intptr_t id = canvas_id;
    use_window(was);
    push_event(win, id, pressed ? 1 : 3, x, y);
  }
  return IUP_DEFAULT;
}

static int on_motion(Ihandle *ih, int x, int y, char *status) {
  (void) status;
  int was = current, win = win_of(ih);
  use_window(win);
  intptr_t id = held ? canvas_id : 0;
  int dragging = held;
  use_window(was);
  if (id) { push_event(win, id, 2, x, y); }
  intptr_t hover = dragging ? 0 : IupGetInt(ih, "LUGHOVER");
  if (hover) { push_event(win, hover, 7, x, y); }
  return IUP_DEFAULT;
}

void lug_canvas(intptr_t w, intptr_t h, intptr_t id) {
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

// the mouse over the canvas with no button held, and the pointer shown there
void lug_on_hover(intptr_t id) { if (canvas) { IupSetInt(canvas, "LUGHOVER", (int) id); } }
void lug_code_theme(intptr_t n) {   // 0 default, 1 colorforth, 2 light, 3 solarized, 4 colorforth and 5 solarized, light
  if (n < 0 || n > 5) { return; }
  code_theme = (int) n;
  if (code_text) { code_paper(); code_colour(); }
}
// long lines go on under, or not; GTK and Windows read WORDWRAP only when the box is made
void lug_code_wrap(intptr_t f) {
  code_wrap = f != 0;
  if (!code_text) { return; }
  IupSetAttribute(code_text, "WORDWRAP", code_wrap ? "YES" : "NO");
  void *box = IupGetAttribute(code_text, "WID");
  if (!box) { return; }   // not shown yet: the attribute will do
#if defined(LUG_GTK)
  gtk_text_view_set_wrap_mode((GtkTextView *) box, code_wrap ? GTK_WRAP_WORD_CHAR : GTK_WRAP_NONE);
#elif defined(_WIN32)
  SendMessage((HWND) box, WM_USER + 72, 0, code_wrap ? 0 : 1);   // EM_SETTARGETDEVICE
#endif
}
void lug_code_size(intptr_t n) {   // the size of the text of the box, in points (6 to 48)
  if (n < 6 || n > 48) { return; }
  code_size = (int) n;
  if (code_text) {
    code_font();
    if (IupGetAttribute(code_text, "WID")) { IupRefresh(code_text); }
    code_colour();
  }
}
// Dark mode of the windows: IUP's APPEARANCE (Android: the native widgets, the menu, the bar and
// the dialogs follow it, whatever the theme of the phone); the other systems keep their theme
void lug_appearance(intptr_t dark) {
#ifdef __ANDROID__
  IupSetGlobal("APPEARANCE", dark ? "DARK" : "LIGHT");
#else
  (void) dark;
#endif
}
void lug_hand(intptr_t hand) { if (canvas) { IupSetAttribute(canvas, "CURSOR", hand ? "HAND" : "ARROW"); } }

// a web address in the browser of the system, -1 when asked: nothing else is opened
intptr_t lug_browse(const char *a, intptr_t n) {
  char *url = text_of(a, n);
  int web = !strncmp(url, "https://", 8) || !strncmp(url, "http://", 7);
  intptr_t ok = web && IupHelp(url) == 1 ? -1 : 0;
  free(url);
  return ok;
}

#include "canvas.h"

// ---- A canvas that follows the size of the window ----

static void resized(intptr_t w, intptr_t h) {   // one event is enough for many sizes
  if (!resize_pixels(w, h)) { return; }
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].id == resize_id && !queue[i].mouse && queue[i].win == current) { return; }
  }
  push(current, resize_id);
}

static int on_resize(Ihandle *ih, int w, int h) {
  int was = current;
  use_window(win_of(ih));
  resized(w, h);
  use_window(was);
  return IUP_DEFAULT;
}

void lug_on_resize(intptr_t id) {
  if (!canvas) { return; }
  char size[32];
  resize_id = id;
  IupSetAttribute(canvas, "EXPAND", "YES");
  snprintf(size, sizeof(size), "%dx%d", width < 160 ? width : 160, height < 160 ? height : 160);
  IupSetStrAttribute(canvas, "MINSIZE", size);
  IupSetCallback(canvas, "RESIZE_CB", (Icallback) (void *) on_resize);
}

void lug_test_resize(intptr_t w, intptr_t h) {
  if (canvas && resize_id) { resized(w, h); }
}

intptr_t lug_save(const char *a, intptr_t n) {   // the canvas as a PNG file, -1 when written
  if (!pixels || n < 1) { return 0; }
  char *path = text_of(a, n);
  Ihandle *picture = IupImageRGBA(width, height, pixels);
  intptr_t ok = IupImageSave(picture, path, "PNG");
  IupDestroy(picture);
  free(path);
  return ok ? -1 : 0;
}

// A picture file at the top left of the canvas, cut if larger, on white; -1 when read.
intptr_t lug_load(const char *a, intptr_t n) {
  if (!pixels || n < 1) { return 0; }
  char *path = text_of(a, n);
  void *handle = iupdrvImageLoad(path, IMAGE);
  free(path);
  if (!handle) { return 0; }
  int w = 0, h = 0, bpp = 0;
  intptr_t ok = 0;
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

static intptr_t next_event(int block) {
  if (head == tail) {
    int was = current;
    for (int i = 0; i < WINDOWS; ++i) {   // the canvases drawn on are shown again
      if (!used[i]) { continue; }
      use_window(i);
      if (dirty && canvas && (dialog || frame)) { show_pixels(); IupUpdate(canvas); }
    }
    use_window(was);
#ifdef __ANDROID__
    if (block) { wait_event(); } else { IupLoopStep(); }
#else
    if (block) { IupLoopStepWait(); } else { IupLoopStep(); }
#endif
  }
  while (head != tail && !used[queue[head].win]) { head = (head + 1) % QUEUE; }
  if (head == tail) { return 0; }
  now = queue[head];
  head = (head + 1) % QUEUE;
  use_window(now.win);
  // a click in an inner window, or one of its actions, brings it above the others
  if (frame && current != top_win && now.mouse != 2 && now.mouse != 3 && now.id != CLOSE_ID
      && !(resize_id && now.id == resize_id)) { frame_raise(); }
  return now.id;
}

intptr_t lug_wait(void) { return next_event(1); }   // the next action, CLOSE_ID, or 0; its window becomes current
intptr_t lug_poll(void) { return next_event(0); }   // the same, without waiting: 0 when there is none

// The pixels of the canvas (red, green, blue, opacity), to be written: shown at the next wait.
unsigned char *lug_pixels(void) {
  if (!pixels) { return 0; }
  dirty = 1;
  return pixels;
}

// Each key pressed and released on the canvas: the action id, with the kind 4 (down) or 5 (up)
static int on_keypress(Ihandle *ih, int code, int press) {
  push_event(win_of(ih), IupGetInt(ih, "LUGKEYS"), press ? 4 : 5, same_key(code), 0);
  return IUP_IGNORE;   // taken: an arrow would else move the focus away from the canvas (GTK)
}

void lug_on_keys(intptr_t id) {
  if (!canvas) { return; }
  IupSetInt(canvas, "LUGKEYS", (int) id);
  IupSetCallback(canvas, "KEYPRESS_CB", (Icallback) (void *) on_keypress);
}

intptr_t lug_mouse_kind(void) { return now.mouse; }
intptr_t lug_mouse_x(void) { return now.x; }
intptr_t lug_mouse_y(void) { return now.y; }
intptr_t lug_key(void) { return now.x; }

// For the tests: what a click on this button, or on the item of that title, would do,
// and a mouse event on the canvas.
void lug_press(Ihandle *ih) {
  Icallback f = ih ? IupGetCallback(ih, "ACTION") : 0;
  if (f) { f(ih); }
}
void lug_test_key(intptr_t code) {
  if (key_id) { push_event(current, key_id, 0, code, 0); }
}
void lug_test_mouse(intptr_t mouse, intptr_t x, intptr_t y) {
  if (!canvas) { return; }
  intptr_t id = mouse == 7 ? IupGetInt(canvas, "LUGHOVER") : canvas_id;
  if (id) { push_event(current, id, mouse, x, y); }
}
void lug_use(intptr_t win) { if (win >= 0 && win < WINDOWS && used[win]) { use_window((int) win); } }   // for the tests

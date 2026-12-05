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
// that Forth reads (lug_wait). Strings come as address and length, cells as intptr_t.

#include <iup.h>
#include <iupdraw.h>
#include <iupkey.h>
#include <stdint.h>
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
typedef struct { intptr_t id, mouse, x, y; } Event;
static Event queue[QUEUE], now;
static int head, tail;

// the canvas of the window (one): its pixels, a kept copy, and the image IUP shows
#include "pixels.h"
#include "forthcode.h"
static Ihandle *canvas, *image;
static int held;
static intptr_t canvas_id;
static intptr_t resize_id;   // not 0: the canvas follows the size of the window
static Ihandle *timers[8];
static intptr_t key_id;
static char title[256];
// the pictures of the buttons: IUP does not destroy them with the window
#define PICTURES 128
static Ihandle *pictures[PICTURES];
static int picture_count;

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

static void push_event(intptr_t id, intptr_t mouse, intptr_t x, intptr_t y) {
  int next = (tail + 1) % QUEUE;
  if (next != head) {
    Event e = {id, mouse, x, y};
    queue[tail] = e;
    tail = next;
  }
}
static void push(intptr_t id) { push_event(id, 0, 0, 0); }

static int on_event(Ihandle *ih) { push(IupGetInt(ih, "LUGID")); return IUP_DEFAULT; }
static int on_close(Ihandle *ih) { (void) ih; push(CLOSE_ID); return IUP_IGNORE; }

static void watch(Ihandle *ih, const char *callback, intptr_t id) {
  IupSetInt(ih, "LUGID", (int) id);
  IupSetCallback(ih, callback, (Icallback) on_event);
}

static Ihandle *empty(Ihandle *(*make)(Ihandle **)) {
  Ihandle *none[1] = {0};
  return make(none);
}

static void code_forget(void);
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
  code_forget();
  if (image) { IupDestroy(image); }
  while (picture_count) { IupDestroy(pictures[--picture_count]); }
  free(pixels);
  free(kept);
  dialog = column = bar = canvas = image = 0;
  pixels = kept = 0;
  width = height = dirty = held = 0;
  resize_id = 0;
  box_top = menu_top = 0;
  head = tail = 0;
}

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
  lug_done();
  if (n > (intptr_t) sizeof(title) - 1) { n = sizeof(title) - 1; }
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

static Ihandle *titled(Ihandle *ih, const char *a, intptr_t n) {
  set_str(ih, "TITLE", a, n);
  return ih;
}

void lug_label(const char *a, intptr_t n) {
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

void lug_button(const char *a, intptr_t n, intptr_t id) {
  Ihandle *ih = add(IupButton(0));
  titled(ih, a, n);
  watch(ih, "ACTION", id);
}

// A button showing w by h pixels (red, green, blue, opacity), copied.
void lug_picture_button(const unsigned char *rgba, intptr_t w, intptr_t h, intptr_t id) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256 || picture_count >= PICTURES) { return; }
  Ihandle *ih = add(IupButton(0));
  if (!column) { return; }
  Ihandle *picture = IupImageRGBA((int) w, (int) h, rgba);
  pictures[picture_count++] = picture;
  IupSetAttributeHandle(ih, "IMAGE", picture);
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

// ---- ui-code: a text box for Forth, in colours, beside the list of the words it defines ----
// One per window. A change waits a little (a timer) before the colours are made again.
static Ihandle *code_text, *code_list, *code_timer, *code_focus;
static int *code_names;   // start and end of each name defined by :, in characters
static int code_count, code_size;
static char *code_listed;   // the names shown in the list, one per line, to see a change
static intptr_t code_change_id;   // the action of ui-onchange on it, 0 for none

static void code_forget(void) {
  if (code_timer) { IupDestroy(code_timer); }
  if (code_focus) { IupDestroy(code_focus); }
  code_text = code_list = code_timer = code_focus = 0;
  free(code_names);
  free(code_listed);
  code_names = 0;
  code_listed = 0;
  code_count = code_size = 0;
  code_change_id = 0;
}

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
  IupSetStrf(tag, "FGCOLOR", "%d %d %d", FC_COLOURS[kind][0], FC_COLOURS[kind][1], FC_COLOURS[kind][2]);
  if (fc_bold(kind)) { IupSetAttribute(tag, "WEIGHT", "BOLD"); }
  if (fc_italic(kind)) { IupSetAttribute(tag, "ITALIC", "YES"); }
  if (fc_underline(kind)) { IupSetAttribute(tag, "UNDERLINE", "SINGLE"); }
  IupAppend(c->bulk, tag);
  if (kind != FC_DEFINED) { return; }
  if (code_count == code_size) {
    code_size = code_size ? 2 * code_size : 64;
    code_names = (int *) realloc(code_names, 2 * sizeof(int) * code_size);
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
  if (code_change_id) { push(code_change_id); }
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

Ihandle *lug_code(void) {
  if (code_text) { return lug_textarea(); }   // one per window
  Ihandle *label = IupLabel("Words");
  code_list = IupList();
  IupSetAttribute(code_list, "EXPAND", "VERTICAL");
  IupSetAttribute(code_list, "VISIBLECOLUMNS", "9");
  IupSetAttribute(code_list, "VISIBLELINES", "4");
  IupSetCallback(code_list, "ACTION", (Icallback) (void *) on_code_word);
  code_text = IupText();
  IupSetAttribute(code_text, "MULTILINE", "YES");
  IupSetAttribute(code_text, "FORMATTING", "YES");
  IupSetAttribute(code_text, "EXPAND", "YES");
  IupSetAttribute(code_text, "VISIBLELINES", "16");
  IupSetAttribute(code_text, "VISIBLECOLUMNS", "60");
  IupSetAttribute(code_text, "WORDWRAP", "NO");
#ifdef _WIN32
  IupSetAttribute(code_text, "FONT", "Courier New, 10");
#else
  IupSetAttribute(code_text, "FONT", "Monospace, 10");
#endif
  IupSetCallback(code_text, "VALUECHANGED_CB", (Icallback) on_code_change);
  code_timer = IupTimer();
  IupSetAttribute(code_timer, "TIME", "250");
  IupSetCallback(code_timer, "ACTION_CB", (Icallback) on_code_timer);
  code_focus = IupTimer();
  IupSetAttribute(code_focus, "TIME", "30");
  IupSetCallback(code_focus, "ACTION_CB", (Icallback) on_code_focus);
  Ihandle *side[3] = {label, code_list, 0};
  Ihandle *left = IupVboxv(side);
  IupSetAttribute(left, "GAP", "2");
  Ihandle *both[3] = {left, code_text, 0};
  Ihandle *row = IupHboxv(both);
  IupSetAttribute(row, "GAP", "6");
  add(row);
  return code_text;
}

Ihandle *lug_check(const char *a, intptr_t n) { return titled(add(IupToggle(0)), a, n); }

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

void lug_on_change(Ihandle *ih, intptr_t id) {
  if (ih && ih == code_text) { code_change_id = id; return; }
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

void lug_menu(const char *a, intptr_t n) {   // a menu of the bar, or a submenu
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

void lug_item(const char *a, intptr_t n, intptr_t id) {
  if (!menu_top) { return; }
  Ihandle *ih = IupMenuItem(0);
  titled(ih, a, n);
  watch(ih, "ACTION", id);
  IupAppend(menus[menu_top], ih);
}

static const char *text_name(Ihandle *ih) {   // the attribute that holds the text of ih
  return is(ih, "label") || is(ih, "button") || is(ih, "toggle") ? "TITLE" : "VALUE";
}

void lug_set_text(Ihandle *ih, const char *a, intptr_t n) {
  if (!ih) { return; }
  set_str(ih, text_name(ih), a, n);
  if (dialog) { IupRefresh(ih); }
  if (ih == code_text) { code_colour(); }
}

const char *lug_text(Ihandle *ih) {
  const char *z = ih ? IupGetAttribute(ih, text_name(ih)) : 0;
  return z ? z : "";
}

intptr_t lug_value(Ihandle *ih) {   // check: -1 or 0; list, choice: the item from 1, 0 for none; slider
  const char *z = ih ? IupGetAttribute(ih, "VALUE") : 0;
  if (!z) { return 0; }
  if (!strcmp(z, "ON")) { return -1; }
  if (!strcmp(z, "OFF")) { return 0; }
  return (intptr_t) (atof(z) + (atof(z) < 0 ? -0.5 : 0.5));
}

void lug_set_value(Ihandle *ih, intptr_t v) {
  if (!ih) { return; }
  if (is(ih, "toggle")) {
    IupSetAttribute(ih, "VALUE", v ? "ON" : "OFF");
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

static int on_key(Ihandle *ih, int code) {
  (void) ih;
  push_event(key_id, 0, code, 0);
  return IUP_CONTINUE;
}

void lug_on_key(intptr_t id) {
  key_id = id;
  if (dialog) { IupSetCallback(dialog, "K_ANY", (Icallback) (void *) on_key); }
}

static int on_timer(Ihandle *ih) {   // once
  IupSetAttribute(ih, "RUN", "NO");
  push(IupGetInt(ih, "LUGID"));
  return IUP_DEFAULT;
}

// The action id once, in ms milliseconds. Asking again before it ran puts it off; 8 at a time.
void lug_after(intptr_t ms, intptr_t id) {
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

intptr_t lug_show(void) {   // 0 when there is nothing to show
  if (!column || dialog) { return 0; }
  dialog = IupDialog(column);
  IupSetStrAttribute(dialog, "TITLE", title);
  if (bar) { IupSetAttributeHandle(dialog, "MENU", bar); }
  IupSetCallback(dialog, "CLOSE_CB", (Icallback) on_close);
  if (key_id) { IupSetCallback(dialog, "K_ANY", (Icallback) (void *) on_key); }
  IupShowXY(dialog, IUP_CENTER, IUP_CENTER);
  code_colour();
  // the first size was asked for: from now on the window may be made smaller
  if (canvas && resize_id) { IupSetAttribute(canvas, "RASTERSIZE", 0); }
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

#include "canvas.h"

// ---- A canvas that follows the size of the window ----

static void resized(intptr_t w, intptr_t h) {   // one event is enough for many sizes
  if (!resize_pixels(w, h)) { return; }
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].id == resize_id && !queue[i].mouse) { return; }
  }
  push(resize_id);
}

static int on_resize(Ihandle *ih, int w, int h) {
  (void) ih;
  resized(w, h);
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

intptr_t lug_wait(void) {   // the next action, CLOSE_ID, or 0
  if (head == tail) {
    if (dirty && canvas && dialog) { show_pixels(); IupUpdate(canvas); }
    IupLoopStepWait();
  }
  if (head == tail) { return 0; }
  now = queue[head];
  head = (head + 1) % QUEUE;
  return now.id;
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
  if (key_id) { push_event(key_id, 0, code, 0); }
}
void lug_test_mouse(intptr_t mouse, intptr_t x, intptr_t y) {
  if (canvas) { push_event(canvas_id, mouse, x, y); }
}

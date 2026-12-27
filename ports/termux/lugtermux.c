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

// The window words of ports/posix/ui.fs inside Termux, on the app Termux:GUI: the functions
// of ports/iup/lugiup.c, in liblugtermux.so. Written from the Protocol.md of the plugin (JSON,
// version 0); lib/termux_gui.fs speaks the same protocol in Forth.
//
// The widgets live here, in a tree: reading one asks nothing to the plugin, changing one marks
// it. The views are made, or changed, when Forth waits for an event (flush) and the window can
// be seen: the plugin makes no view in a stopped window. A page is thus made again at any time
// (a turn of the phone, the theme).

#define _GNU_SOURCE   // accept4
#include <dirent.h>
#include <errno.h>
#include <fcntl.h>
#include <poll.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <sys/socket.h>
#include <sys/stat.h>
#include <sys/un.h>
#include <sys/wait.h>
#include <time.h>
#include <unistd.h>
#include <zlib.h>

#include "../iup/pixels.h"
#include "../iup/canvas.h"

#define CLOSE_ID (-1)
#define QUEUE 256
#define DEPTH 16
#define WINDOWS 16       // those of Forth; the dialogs of this file take the numbers after
#define ALL_WINDOWS 20
#define TIMERS 16
#define ANSWER_MS 10000

typedef struct ucred_ { int pid; unsigned uid, gid; } Cred;

enum { COL, ROW, FRAME, RADIO, TABS, TAB, SPLIT, LABEL, BUTTON, PICTURE, ENTRY, TEXT, CHECK, SWITCH,
       OPTION, LIST, TREE, CHOICE, SLIDER, SPIN, PROGRESS, TABLE, CANVAS, MENU, ITEM, TICK };
enum { D_TEXT = 1, D_VALUE = 2, D_VISIBLE = 4, D_LOOK = 8 };

typedef struct Widget {
  int kind, win, hidden, changed, size, right, cols;
  struct Widget *up, *first, *last, *next, *live;
  char *text, **lines;
  int count;
  intptr_t value, lo, hi, id, change, twice;
  intptr_t bg, fg;               // colours, -1: those of the theme
  int view, outer, more, less, scroll;   // the view, the one around it, the two buttons of a number
  int wide, high;                // its size in pixels, once asked
  int down_y, down;
  int cells[64];                 // a table: the header, then a text for each column
  long long clicked;             // when its line was chosen, for a double click
  unsigned char *rgba;           // the picture of a button
  int pw, ph, bid;
} Widget;

typedef struct {
  int used, dialog, aid, tid, shown, up, built, closing;
  char title[256];
  Widget *page, *bar, *boxes[DEPTH], *menus[DEPTH], *canvas;
  int box_top, menu_top, menu_view;
  int root, scroller, drop, drop_back;   // under them all; the page when it scrolls; the open menu, its first line
  Widget *dropped;
  intptr_t key_id, keys_id, resize_id, hover_id;
  int asked_w, asked_h, bid, bw, bh, no_buffer;
  unsigned char *shared;
  long long measure_at, drawn_at, built_at;
  int width, height, dirty;      // those of pixels.h, for the windows that are not current
  unsigned char *pixels, *kept;
} Window;

typedef struct { intptr_t id, mouse, x, y; int win; } Event;

static Window windows[ALL_WINDOWS];
static Widget *living, *newest;
static int current, main_win = -1;
static Event queue[QUEUE], now;
static int head, tail;
static struct { long long at; intptr_t id; int win; } timers[TIMERS];
static intptr_t button_bg = -1, button_fg = -1;
static int dark = -1, wide_dp = 360, high_dp = 700, landscape;
static double density = 2.75;
static int calls = -1, events = -1;   // the two sockets
static int last_bid = -1, spare_bid = -1;   // the picture shared last, and whether it only waits: drop_buffer

static long long ms_now(void) {
  struct timespec t;
  clock_gettime(CLOCK_MONOTONIC, &t);
  return (long long) t.tv_sec * 1000 + t.tv_nsec / 1000000;
}

static char *text_of(const char *a, intptr_t n) {
  char *z = (char *) malloc(n < 0 ? 1 : n + 1);
  if (n < 0) { n = 0; }
  memcpy(z, a, n);
  z[n] = 0;
  return z;
}

static void use_window(int win) {
  Window *w = &windows[current];
  w->width = width; w->height = height; w->dirty = dirty; w->pixels = pixels; w->kept = kept;
  current = win;
  w = &windows[win];
  width = w->width; height = w->height; dirty = w->dirty; pixels = w->pixels; kept = w->kept;
}

static void push_event(int win, intptr_t id, intptr_t mouse, intptr_t x, intptr_t y) {
  int next = (tail + 1) % QUEUE;
  if (next == head || !id) { return; }
  if ((mouse == 2 || mouse == 7) && head != tail) {   // only the last of many moves
    Event *before = &queue[(tail + QUEUE - 1) % QUEUE];
    if (before->win == win && before->id == id && before->mouse == mouse) { before->x = x; before->y = y; return; }
  }
  Event e = {id, mouse, x, y, win};
  queue[tail] = e;
  tail = next;
}
static void push(int win, intptr_t id) { push_event(win, id, 0, 0, 0); }

// ---- JSON: what the plugin says ----

static const char *skip_string(const char *p) {
  for (++p; *p && *p != '"'; ++p) { if (*p == '\\' && p[1]) { ++p; } }
  return *p ? p + 1 : p;
}
static const char *skip_value(const char *p) {
  int depth = 0;
  for (; *p; ++p) {
    if (*p == '"') { p = skip_string(p); if (!depth) { return p; } --p; continue; }
    if (*p == '{' || *p == '[') { ++depth; continue; }
    if (*p == '}' || *p == ']') { if (!depth) { return p; } if (!--depth) { return p + 1; } continue; }
    if (*p == ',' && !depth) { return p; }
  }
  return p;
}
static const char *member(const char *p, const char *key) {   // the value of that key, 0 when it has none
  size_t n = strlen(key);
  if (!p || *p != '{') { return 0; }
  for (++p; *p == '"';) {
    const char *name = p + 1;
    p = skip_string(p);
    int found = (size_t) (p - name - 1) == n && !strncmp(name, key, n);
    if (*p == ':') { ++p; }
    if (found) { return p; }
    p = skip_value(p);
    if (*p == ',') { ++p; }
  }
  return 0;
}
static int number(const char *p, int other) { return p && (*p == '-' || (*p >= '0' && *p <= '9')) ? atoi(p) : other; }
static int is_true(const char *p) { return p && *p == 't'; }
static int says(const char *p, const char *word) {
  size_t n = strlen(word);
  return p && *p == '"' && !strncmp(p + 1, word, n) && p[n + 1] == '"';
}
static unsigned hex4(const char *p) {
  unsigned v = 0;
  for (int i = 0; i < 4 && p[i]; ++i) {
    char c = p[i];
    v = v * 16 + (unsigned) (c <= '9' ? c - '0' : (c | 32) - 'a' + 10);
  }
  return v;
}
static char *string_of(const char *p) {   // a JSON string as UTF-8, to be freed
  if (!p || *p != '"') { return text_of("", 0); }
  const char *end = skip_string(p);
  char *made = (char *) malloc(end - p + 4), *to = made;   // never longer than its JSON
  for (++p; p < end - 1; ++p) {
    if (*p != '\\') { *to++ = *p; continue; }
    ++p;
    if (*p != 'u') { *to++ = *p == 'n' ? '\n' : *p == 't' ? '\t' : *p == 'r' ? '\r' : *p == 'b' ? 8 : *p == 'f' ? 12 : *p; continue; }
    unsigned c = hex4(p + 1);
    p += 4;
    if (c >= 0xd800 && c < 0xdc00 && p[1] == '\\' && p[2] == 'u') {
      c = 0x10000 + ((c - 0xd800) << 10) + (hex4(p + 3) - 0xdc00);
      p += 6;
    }
    if (c < 0x80) { *to++ = (char) c; }
    else if (c < 0x800) { *to++ = (char) (0xc0 | c >> 6); *to++ = (char) (0x80 | (c & 63)); }
    else if (c < 0x10000) {
      *to++ = (char) (0xe0 | c >> 12); *to++ = (char) (0x80 | (c >> 6 & 63)); *to++ = (char) (0x80 | (c & 63));
    } else {
      *to++ = (char) (0xf0 | c >> 18); *to++ = (char) (0x80 | (c >> 12 & 63));
      *to++ = (char) (0x80 | (c >> 6 & 63)); *to++ = (char) (0x80 | (c & 63));
    }
  }
  *to = 0;
  return made;
}

// ---- The connection ----

static void lost(void) {   // the plugin left: every window is closed, for Forth too
  if (calls >= 0) { close(calls); }
  if (events >= 0) { close(events); }
  calls = events = last_bid = spare_bid = -1;
  for (int i = 0; i < ALL_WINDOWS; ++i) {
    Window *w = &windows[i];
    if (w->used && w->shown) { push(i, CLOSE_ID); }
    if (w->shared) { munmap(w->shared, 4 * (size_t) w->bw * w->bh); w->shared = 0; }
    w->aid = -1; w->up = w->built = 0; w->bid = -1;
  }
}

// exactly n bytes. The descriptor of a shared picture comes with the first byte of an answer:
// a plain read would drop it.
static int fill(int fd, void *to, size_t n, int *passed) {
  char *p = (char *) to;
  while (n) {
    struct pollfd ready = {fd, POLLIN, 0};
    int k = poll(&ready, 1, ANSWER_MS);
    if (k < 0 && errno == EINTR) { continue; }
    if (k < 1) { return 0; }
    union { char room[CMSG_SPACE(sizeof(int))]; struct cmsghdr align; } control;
    struct iovec part = {p, n};
    struct msghdr m;
    memset(&m, 0, sizeof(m));
    m.msg_iov = &part; m.msg_iovlen = 1;
    m.msg_control = control.room; m.msg_controllen = sizeof(control.room);
    ssize_t got = recvmsg(fd, &m, MSG_CMSG_CLOEXEC);
    if (got < 0 && errno == EINTR) { continue; }
    if (got < 1) { return 0; }
    for (struct cmsghdr *c = CMSG_FIRSTHDR(&m); c; c = CMSG_NXTHDR(&m, c)) {
      if (c->cmsg_level != SOL_SOCKET || c->cmsg_type != SCM_RIGHTS) { continue; }
      int came;
      memcpy(&came, CMSG_DATA(c), sizeof(came));
      if (passed && *passed < 0) { *passed = came; } else { close(came); }
    }
    p += got;
    n -= (size_t) got;
  }
  return 1;
}
static char *message(int fd, int *passed) {   // one message, to be freed; 0 when none came
  unsigned char size[4];
  if (!fill(fd, size, 4, passed)) { return 0; }
  size_t n = (size_t) size[0] << 24 | size[1] << 16 | size[2] << 8 | size[3];
  if (n > 64u << 20) { return 0; }
  char *z = (char *) malloc(n + 1);
  z[n] = 0;
  if (!fill(fd, z, n, passed)) { free(z); return 0; }
  return z;
}

static char *out;   // the call being written, after 4 bytes for its length
static size_t out_n, out_max;
static int out_first;
static void put(const char *a, size_t n) {
  if (out_n + n + 1 > out_max) { out_max = 2 * (out_n + n) + 256; out = (char *) realloc(out, out_max); }
  memcpy(out + out_n, a, n);
  out_n += n;
}
static void puts_(const char *z) { put(z, strlen(z)); }
static void quoted(const char *z) {
  puts_("\"");
  for (; *z; ++z) {
    unsigned char c = (unsigned char) *z;
    char code[8];
    if (c == '"' || c == '\\') { put("\\", 1); put(z, 1); }
    else if (c < 32) { snprintf(code, sizeof(code), "\\u%04x", c); puts_(code); }
    else { put(z, 1); }
  }
  puts_("\"");
}
static void key(const char *name) {
  if (!out_first) { puts_(","); }
  out_first = 0;
  quoted(name);
  puts_(":");
}
static void with_int(const char *name, long v) { char z[32]; key(name); snprintf(z, sizeof(z), "%ld", v); puts_(z); }
static void with_bool(const char *name, int f) { key(name); puts_(f ? "true" : "false"); }
static void with_text(const char *name, const char *z) { key(name); quoted(z ? z : ""); }
static void method(const char *name) {
  out_n = 0;
  put("....", 4);
  puts_("{\"method\":"); quoted(name); puts_(",\"params\":{");
  out_first = 1;
}
static void send_it(void) {   // for the methods that answer nothing
  puts_("}}");
  size_t n = out_n - 4;
  for (int i = 0; i < 4; ++i) { out[i] = (char) (n >> (24 - 8 * i)); }
  for (size_t at = 0; calls >= 0 && at < out_n;) {
    ssize_t k = send(calls, out + at, out_n - at, MSG_NOSIGNAL);
    if (k < 0 && errno == EINTR) { continue; }
    if (k < 1) { lost(); return; }
    at += (size_t) k;
  }
}
static const char *call_it(int *passed) {   // its answer, there until the next call; "" when lost
  static char *answer;
  send_it();
  free(answer);
  answer = calls >= 0 ? message(calls, passed) : 0;
  if (!answer) { if (calls >= 0) { lost(); } answer = text_of("", 0); }
  return answer;
}
// The plugin joins the descriptor of the picture it shared last to all its later answers
// (LocalSocket of Android never forgets setFileDescriptorsForSend). Once that picture is deleted
// an answer fails with "Bad file descriptor", when its number is not taken again, and the
// connection ends: the last picture is kept until a newer one is shared.
static void drop_buffer(int bid) {
  if (bid < 0 || calls < 0) { return; }
  if (bid == last_bid) { spare_bid = bid; return; }
  method("deleteBuffer"); with_int("bid", bid); send_it();
}
static void about(int win, int view, const char *name) {
  method(name); with_int("aid", windows[win].aid); with_int("id", view);
}
static void set_int(int win, int view, const char *name, const char *what, long v) {
  about(win, view, name); with_int(what, v); send_it();
}
static void set_text(int win, int view, const char *name, const char *what, const char *z) {
  about(win, view, name); with_text(what, z); send_it();
}
static void notice(int win, int view, const char *name) { about(win, view, name); with_bool("send", 1); send_it(); }

static int listening(const char *name) {   // an abstract name of Linux
  struct sockaddr_un at;
  memset(&at, 0, sizeof(at));
  at.sun_family = AF_UNIX;
  strcpy(at.sun_path + 1, name);
  int fd = socket(AF_UNIX, SOCK_STREAM | SOCK_CLOEXEC, 0);
  if (fd < 0) { return -1; }
  socklen_t n = (socklen_t) (sizeof(sa_family_t) + 1 + strlen(name));
  if (bind(fd, (struct sockaddr *) &at, n) || listen(fd, 1)) { close(fd); return -1; }
  return fd;
}
static int comes(int fd) {   // the plugin, that runs under our own user id
  struct pollfd ready = {fd, POLLIN, 0};
  if (fd < 0 || poll(&ready, 1, 8000) < 1) { return -1; }
  int made = accept4(fd, 0, 0, SOCK_CLOEXEC);
  Cred who;
  socklen_t n = sizeof(who);
  if (made >= 0 && (getsockopt(made, SOL_SOCKET, SO_PEERCRED, &who, &n) || who.uid != getuid())) { close(made); return -1; }
  return made;
}
static void run_quietly(const char *const *arguments, int wait) {
  pid_t child = fork();
  if (child) {
    if (child > 0 && wait) { waitpid(child, 0, 0); }
    return;
  }
  if (!wait && fork()) { _exit(0); }   // nobody waits for it: a child of init
  int nowhere = open("/dev/null", O_RDWR);
  dup2(nowhere, 0); dup2(nowhere, 1); dup2(nowhere, 2);
  execvp(arguments[0], (char *const *) arguments);
  _exit(127);
}
static int connected(void) {
  if (calls >= 0) { return 1; }
  char a[80], b[80];
  static int tries;
  snprintf(a, sizeof(a), "lugui-%d-%lld-%d-a", (int) getpid(), ms_now(), ++tries);
  snprintf(b, sizeof(b), "lugui-%d-%lld-%d-b", (int) getpid(), ms_now(), tries);
  int la = listening(a), lb = listening(b);
  const char *am[] = {"am", "broadcast", "--user", "0", "-n", "com.termux.gui/.GUIReceiver",
                      "--es", "mainSocket", a, "--es", "eventSocket", b, 0};
  if (la >= 0 && lb >= 0) { run_quietly(am, 1); }
  calls = comes(la);
  events = calls < 0 ? -1 : comes(lb);
  if (la >= 0) { close(la); }
  if (lb >= 0) { close(lb); }
  char protocol = 1;   // JSON, version 0
  if (events < 0 || send(calls, &protocol, 1, MSG_NOSIGNAL) != 1 || !fill(calls, &protocol, 1, 0) || protocol) {
    lost();
    fprintf(stderr, "ui: no answer from the app Termux:GUI; is it installed? (ports/termux/README.md)\n");
    return 0;
  }
  return 1;
}

// ---- The tree of widgets ----

static int alive(Widget *w) {
  for (Widget *l = living; l; l = l->live) { if (l == w) { return 1; } }
  return 0;
}
static Widget *widget(int kind, const char *a, intptr_t n) {
  Widget *w = (Widget *) calloc(1, sizeof(Widget));
  w->kind = kind;
  w->win = current;
  w->bg = w->fg = w->bid = -1;
  w->view = w->outer = w->more = w->less = -1;
  w->hi = 100;
  w->text = text_of(a, n);
  w->live = living;
  living = w;
  return w;
}
static void append(Widget *box, Widget *w) {
  w->up = box;
  if (box->last) { box->last->next = w; } else { box->first = w; }
  box->last = w;
}
intptr_t lug_window(const char *a, intptr_t n);
static Widget *add(Widget *w) {   // at the end of the box being filled
  Window *o = &windows[current];
  append(o->boxes[o->box_top], w);
  o->built = 0;
  newest = w;
  return w;
}
static Widget *made(int kind, const char *a, intptr_t n) {
  if (!windows[current].used && !lug_window("Lugforth", 8)) { return 0; }
  return add(widget(kind, a, n));
}
static Widget *box(int kind, const char *a, intptr_t n) {
  Widget *w = made(kind, a, n);
  Window *o = &windows[current];
  if (w && o->box_top + 1 < DEPTH) { o->boxes[++o->box_top] = w; }
  return w;
}
static void clear_lines(Widget *w) {
  for (int i = 0; i < w->count; ++i) { free(w->lines[i]); }
  free(w->lines);
  w->lines = 0;
  w->count = 0;
}
static void add_line(Widget *w, char *z) {
  w->lines = (char **) realloc(w->lines, (w->count + 1) * sizeof(char *));
  w->lines[w->count++] = z;
}
static void forget_window(int win) {
  Window *o = &windows[win];
  if (!o->used) { return; }
  if (o->aid >= 0 && calls >= 0) { method("finishActivity"); with_int("aid", o->aid); send_it(); }
  drop_buffer(o->bid);
  if (o->shared) { munmap(o->shared, 4 * (size_t) o->bw * o->bh); }
  for (Widget **at = &living; *at;) {
    Widget *w = *at;
    if (w->win != win) { at = &w->live; continue; }
    *at = w->live;
    if (w == newest) { newest = 0; }
    clear_lines(w);
    free(w->text);
    free(w->rgba);
    free(w);
  }
  if (win == current) { free(pixels); free(kept); pixels = kept = 0; width = height = dirty = 0; }
  else { free(o->pixels); free(o->kept); }
  memset(o, 0, sizeof(*o));
  o->aid = o->bid = -1;
  for (int i = 0; i < TIMERS; ++i) { if (timers[i].at && timers[i].win == win) { timers[i].at = 0; } }
  int left = head;
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].win != win) { queue[left] = queue[i]; left = (left + 1) % QUEUE; }
  }
  tail = left;
  if (main_win == win) { main_win = -1; }
}
static int window_at(int slot, int end, const char *a, intptr_t n) {
  if (!connected()) { return -1; }
  while (slot < end && windows[slot].used) { ++slot; }
  if (slot == end) { return -1; }
  use_window(slot);
  Window *o = &windows[slot];
  memset(o, 0, sizeof(*o));
  pixels = kept = 0;
  width = height = dirty = 0;
  o->used = 1;
  o->root = o->scroller = o->drop = o->drop_back = o->menu_view = -1;
  o->aid = o->tid = o->bid = -1;
  snprintf(o->title, sizeof(o->title), "%.*s", (int) (n < 0 ? 0 : n), a);
  o->page = o->boxes[0] = widget(COL, "", 0);
  o->bar = o->menus[0] = widget(MENU, "", 0);
  return slot;
}
intptr_t lug_window(const char *a, intptr_t n) { return window_at(0, WINDOWS, a, n) < 0 ? 0 : -1; }
void lug_close(intptr_t win) {
  if (win < 0 || win >= WINDOWS || !windows[win].used) { return; }
  int was = current;
  forget_window((int) win);
  if (was == win) { was = main_win >= 0 ? main_win : 0; }
  use_window(was);
}
void lug_done(void) {
  for (int i = 0; i < ALL_WINDOWS; ++i) { forget_window(i); }
  head = tail = 0;
}
intptr_t lug_this(void) { return current; }
void lug_use(intptr_t win) { if (win >= 0 && win < WINDOWS && windows[win].used) { use_window((int) win); } }
void lug_front(intptr_t win) { (void) win; }   // one window at a time on the screen
void lug_maximize(void) { }                    // they all are

void lug_label(const char *a, intptr_t n) { made(LABEL, a, n); }
void lug_button(const char *a, intptr_t n, intptr_t id) {
  Widget *w = made(BUTTON, a, n);
  if (w) { w->id = id; w->bg = button_bg; w->fg = button_fg; }
}
void lug_picture_button(const unsigned char *rgba, intptr_t w, intptr_t h, intptr_t id) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256) { return; }
  Widget *b = made(PICTURE, "", 0);
  if (!b) { return; }
  b->rgba = (unsigned char *) malloc(4 * w * h);
  memcpy(b->rgba, rgba, 4 * w * h);
  b->pw = (int) w; b->ph = (int) h; b->id = id;
}
Widget *lug_entry(void) { return made(ENTRY, "", 0); }
Widget *lug_textarea(void) { return made(TEXT, "", 0); }
Widget *lug_check(const char *a, intptr_t n) { return made(CHECK, a, n); }
Widget *lug_switch(void) { return made(SWITCH, "", 0); }
Widget *lug_list(void) { return made(LIST, "", 0); }
Widget *lug_choice(void) { return made(CHOICE, "", 0); }
Widget *lug_slider(void) { return made(SLIDER, "", 0); }
Widget *lug_progress(void) { return made(PROGRESS, "", 0); }
Widget *lug_spin(void) { return made(SPIN, "", 0); }
Widget *lug_tree(void) { Widget *w = made(TREE, "", 0); if (w) { w->value = 1; } return w; }
Widget *lug_table(intptr_t cols) { Widget *w = made(TABLE, "", 0); if (w) { w->cols = cols < 1 ? 1 : cols > 32 ? 32 : (int) cols; } return w; }
Widget *lug_last(void) { return newest; }
Widget *lug_option(const char *a, intptr_t n) {
  Widget *w = made(OPTION, a, n);
  if (w && w->up->first == w) { w->value = -1; }   // the first of its group is on
  return w;
}

void lug_row(void) { box(ROW, "", 0); }
void lug_col(void) { box(COL, "", 0); }
void lug_frame(const char *a, intptr_t n) { box(FRAME, a, n); }
void lug_radio(void) { box(RADIO, "", 0); }
void lug_tabs(void) { Widget *w = box(TABS, "", 0); if (w) { w->value = 1; } }
void lug_tab(const char *a, intptr_t n) { box(TAB, a, n); }
void lug_split(void) { Widget *w = box(SPLIT, "", 0); if (w) { w->value = 500; } }
void lug_end(void) {   // ui-last is then the box
  Window *o = &windows[current];
  if (o->box_top > 0) { newest = o->boxes[o->box_top--]; }
}
void lug_split_end(void) { lug_end(); }

void lug_menu(const char *a, intptr_t n) {
  Window *o = &windows[current];
  if (!o->used || o->menu_top + 1 >= DEPTH) { return; }
  Widget *w = widget(MENU, a, n);
  append(o->menus[o->menu_top], w);
  o->menus[++o->menu_top] = w;
  o->built = 0;
}
void lug_menu_end(void) { if (windows[current].menu_top > 0) { --windows[current].menu_top; } }
static Widget *item(int kind, const char *a, intptr_t n, intptr_t id) {
  Window *o = &windows[current];
  if (!o->menu_top) { return 0; }
  Widget *w = widget(kind, a, n);
  w->id = id;
  append(o->menus[o->menu_top], w);
  return w;
}
void lug_item(const char *a, intptr_t n, intptr_t id) { item(ITEM, a, n, id); }
Widget *lug_check_item(const char *a, intptr_t n, intptr_t id) { return item(TICK, a, n, id); }

// ---- Reading and changing them ----

#define NEED(w) if (!alive(w)) { return; }
static int listed(Widget *w) { return w->kind == LIST || w->kind == TREE || w->kind == CHOICE; }

void lug_set_text(Widget *w, const char *a, intptr_t n) {
  NEED(w)
  char *z = text_of(a, n);
  if (!strcmp(z, w->text)) { free(z); return; }
  free(w->text);
  w->text = z;
  w->changed |= D_TEXT;
}
const char *lug_text(Widget *w) {
  if (!alive(w)) { return ""; }
  if (listed(w)) { return w->value > 0 && w->value <= w->count ? w->lines[w->value - 1] : ""; }
  return w->text;
}
intptr_t lug_value(Widget *w) { return alive(w) ? w->value : 0; }
static intptr_t kept_in(Widget *w, intptr_t v) { return v < w->lo ? w->lo : v > w->hi ? w->hi : v; }
void lug_set_value(Widget *w, intptr_t v) {
  NEED(w)
  if (w->kind == CHECK || w->kind == SWITCH || w->kind == TICK || w->kind == OPTION) { v = v ? -1 : 0; }
  if (w->kind == OPTION && v) {
    for (Widget *o = w->up->first; o; o = o->next) {
      if (o->kind == OPTION && o != w && o->value) { o->value = 0; o->changed |= D_VALUE; }
    }
  }
  if (w->kind == SLIDER || w->kind == SPIN || w->kind == PROGRESS) { v = kept_in(w, v); }
  if (listed(w)) { v = v < 0 || v > w->count ? 0 : v; }
  if (v == w->value) { return; }
  w->value = v;
  w->changed |= D_VALUE;
}
void lug_spin_range(intptr_t lo, intptr_t hi, Widget *w) {
  NEED(w)
  w->lo = lo; w->hi = hi;
  lug_set_value(w, w->value);
}
void lug_add(Widget *w, const char *a, intptr_t n) {
  NEED(w)
  if (!listed(w)) { return; }
  add_line(w, text_of(a, n));
  if (w->kind == CHOICE && !w->value) { w->value = 1; }
  w->changed |= D_TEXT;
}
void lug_clear(Widget *w) {
  NEED(w)
  if (!listed(w)) { return; }
  clear_lines(w);
  w->value = 0;
  w->changed |= D_TEXT;
}
void lug_tree_add(const char *a, intptr_t n, intptr_t depth, intptr_t branch, Widget *w) {
  NEED(w)
  if (depth < 0 || depth > 32) { depth = 0; }
  char *z = (char *) malloc(4 * depth + n + 8);   // three spaces a level
  int at = 0;
  for (int i = 0; i < 4 * depth; ++i) { z[at++] = ' '; }
  if (branch) { memcpy(z + at, "\xe2\x96\xbe ", 4); at += 4; }
  memcpy(z + at, a, n);
  z[at + n] = 0;
  add_line(w, z);
  w->changed |= D_TEXT;
}
// a table keeps its cells in lines, the header first
void lug_table_cell(const char *a, intptr_t n, intptr_t row, intptr_t col, Widget *w) {
  NEED(w)
  if (w->kind != TABLE || row < 0 || row > 100000 || col < 1 || col > w->cols) { return; }
  while (w->count < (row + 1) * w->cols) { add_line(w, text_of("", 0)); }
  char **cell = &w->lines[row * w->cols + col - 1];
  free(*cell);
  *cell = text_of(a, n);
  w->changed |= D_TEXT;
}
void lug_table_add(Widget *w) {
  NEED(w)
  if (w->kind != TABLE) { return; }
  for (int i = w->count ? w->cols : 2 * w->cols; i > 0; --i) { add_line(w, text_of("", 0)); }
  w->changed |= D_TEXT;
}
void lug_on_change(Widget *w, intptr_t id) { NEED(w) w->change = id; }
void lug_on_double(Widget *w, intptr_t id) { NEED(w) w->twice = id; }
void lug_visible(Widget *w, intptr_t f) {
  NEED(w)
  if (w->hidden == !f) { return; }
  w->hidden = !f;
  w->changed |= D_VISIBLE;
  windows[w->win].measure_at = ms_now() + 100;   // a canvas that fills the rest has another size
}
void lug_label_colour(intptr_t rgb, Widget *w) { NEED(w) w->fg = rgb & 0xffffff; w->changed |= D_LOOK; }
void lug_recolor(Widget *w, intptr_t bg, intptr_t fg) {
  NEED(w)
  w->bg = bg < 0 ? -1 : bg & 0xffffff;
  w->fg = bg < 0 || fg < 0 ? -1 : fg & 0xffffff;
  w->changed |= D_LOOK;
}
void lug_button_color(intptr_t bg, intptr_t fg) {
  button_bg = bg < 0 ? -1 : bg & 0xffffff;
  button_fg = bg < 0 || fg < 0 ? -1 : fg & 0xffffff;
}
void lug_font(Widget *w, intptr_t pt) { NEED(w) if (pt > 0 && pt < 200) { w->size = (int) pt; w->changed |= D_LOOK; } }
void lug_bold(Widget *w) { NEED(w) if (!w->size) { w->size = 18; w->changed |= D_LOOK; } }   // no bold in the plugin: larger
void lug_right(Widget *w) { NEED(w) w->right = 1; w->changed |= D_LOOK; }
void lug_set_title(const char *a, intptr_t n) {
  Window *o = &windows[current];
  if (!o->used) { return; }
  snprintf(o->title, sizeof(o->title), "%.*s", (int) (n < 0 ? 0 : n), a);
  o->built = 0;
}
void lug_appearance(intptr_t f) {
  dark = f != 0;
  for (int i = 0; i < ALL_WINDOWS; ++i) { windows[i].built = 0; }
}

// ---- The views ----

static long opaque(intptr_t rgb) { return (long) (rgb & 0xffffff) - 0x1000000; }
static intptr_t paper(void) { return dark ? 0x000000 : 0xffffff; }
static intptr_t letters(void) { return dark ? 0xffffff : 0x202020; }
#define ACCENT 0x009688

static int in_col;   // the box being filled stacks its views: each keeps its own height
static int view(int win, int parent, const char *name, const char *text) {
  method(name);
  with_int("aid", windows[win].aid);
  if (parent >= 0) { with_int("parent", parent); }
  if (text) { with_text("text", text); }
  return parent;
}
static int make(int win, int parent) {
  int id = number(call_it(0), -1);
  if (id == -1) { windows[win].built = -1; return -1; }   // the window has just been hidden: later
  if (parent >= 0 && in_col) { set_int(win, id, "setLinearLayoutParams", "weight", 0); }
  return id;
}
static int simple(int win, int parent, const char *name, const char *text) { view(win, parent, name, text); return make(win, parent); }
static int linear(int win, int parent, int vertical) {
  view(win, parent, "createLinearLayout", 0);
  with_bool("vertical", vertical);
  int id = make(win, parent);
  in_col = vertical;
  return id;
}

static int holds_canvas(Widget *w) {
  if (w->kind == CANVAS) { return !w->hidden; }
  for (Widget *c = w->first; c; c = c->next) { if (holds_canvas(c)) { return 1; } }
  return 0;
}
static int letters_of(const char *z) { int n = 0; for (; *z; ++z) { if ((*z & 0xc0) != 0x80) { ++n; } } return n; }
static int room(Widget *w) {   // about the width it wants, in dp
  int n = 0;
  if (w->hidden) { return 0; }
  switch (w->kind) {
    case BUTTON: n = 24 + 8 * letters_of(w->text); return n < 56 ? 56 : n;
    case LABEL: n = 8 + 8 * letters_of(w->text); return n > 200 ? 200 : n;
    case CHECK: case OPTION: return 40 + 8 * letters_of(w->text);
    case PICTURE: return w->pw + 8;
    case COL: case ROW: case FRAME: case RADIO: case SPLIT:
      for (Widget *c = w->first; c; c = c->next) {
        int k = room(c);
        n = w->kind == ROW ? n + k : k > n ? k : n;
      }
      return n;
    case TABLE: return 80 * w->cols;
    case TABS: for (Widget *c = w->first; c; c = c->next) { n += 32 + 8 * letters_of(c->text); } return n;
    default: return 120;
  }
}

static int tall(Widget *w) {   // about its height, in dp
  int n = 0, k;
  if (w->hidden) { return 0; }
  switch (w->kind) {
    case COL: case FRAME: case RADIO: case SPLIT: case TAB: case ROW: case TABS:
      for (Widget *c = w->first; c; c = c->next) {
        k = tall(c);
        n = w->kind == ROW || w->kind == TABS ? (k > n ? k : n) : n + k;
      }
      return w->kind == TABS ? n + 48 : w->kind == FRAME ? n + 20 : n;
    case LABEL: return 20;
    case OPTION: case CHECK: case SWITCH: case PROGRESS: return 28;
    case TEXT: return 100;
    case LIST: case TREE: return 25 * (w->count > 8 ? 8 : w->count);
    case TABLE: n = w->count / w->cols; return 25 * (n > 9 ? 9 : n);
    default: return 48;
  }
}

// The signs are those of the usual font of Android: another one makes higher lines, and the
// line under the finger is found from the height of all
static char *shown_lines(Widget *w) {   // the lines of a list, the one chosen marked
  size_t n = 1;
  for (int i = 0; i < w->count; ++i) { n += strlen(w->lines[i]) + 8; }
  char *z = (char *) malloc(n), *to = z;
  for (int i = 0; i < w->count; ++i) {
    to += sprintf(to, "%s%s%s", i ? "\n" : "", i + 1 == w->value ? "\xe2\x80\xa2 " : "\xe2\x80\x82", w->lines[i]);
  }
  *to = 0;
  for (to = z; *to; ++to) { if (*to == '\r') { *to = ' '; } }
  return z;
}
static char *shown_text(Widget *w) {   // what the view of the widget says
  char number_[32], *z;
  const char *a = "", *b = w->text;
  if (listed(w) && w->kind != CHOICE) { return shown_lines(w); }
  if (w->kind == OPTION) { a = w->value ? "\xe2\x97\x89 " : "\xe2\x97\x8b "; }
  if (w->kind == SPIN) { snprintf(number_, sizeof(number_), "%ld", (long) w->value); b = number_; }
  if (w->kind == CHOICE) {
    b = lug_text(w);
    z = (char *) malloc(strlen(b) + 8);
    sprintf(z, "%s \xe2\x96\xbe", b);
    return z;
  }
  z = (char *) malloc(strlen(a) + strlen(b) + 1);
  strcpy(z, a); strcat(z, b);
  return z;
}
static int buffer(int w, int h, unsigned char **shared) {   // a picture shared with the plugin, -1 for none
  int fd = -1;
  method("addBuffer"); with_text("format", "ARGB888"); with_int("w", w); with_int("h", h);
  int bid = number(call_it(&fd), -1);
  *shared = 0;
  if (fd < 0) { return -1; }
  int spare = spare_bid;
  last_bid = bid; spare_bid = -1;
  drop_buffer(spare);
  size_t n = 4 * (size_t) w * h;
  void *at = mmap(0, n, PROT_READ | PROT_WRITE, MAP_SHARED, fd, 0);
  close(fd);
  if (at == MAP_FAILED) { drop_buffer(bid); return -1; }
  *shared = (unsigned char *) at;
  return bid;
}
static void show_buffer(int win, int view_, int bid) {
  about(win, view_, "setBuffer"); with_int("bid", bid); send_it();
}

static void colour_it(Widget *w) {
  int plain = w->kind == LABEL || w->kind == BUTTON;
  if (!plain) { return; }
  if (w->kind == BUTTON && (w->bg >= 0 || !dark || w->changed & D_LOOK)) {
    set_int(w->win, w->view, "setBackgroundColor", "color", opaque(w->bg >= 0 ? w->bg : dark ? 0x5a595b : 0xe0e0e0));
  }
  if (w->fg >= 0 || w->changed & D_LOOK) { set_int(w->win, w->view, "setTextColor", "color", opaque(w->fg >= 0 ? w->fg : letters())); }
  if (w->size) { set_int(w->win, w->view, "setTextSize", "size", w->size); }
  if (w->right) { about(w->win, w->view, "setGravity"); with_int("horizontal", 2); with_int("vertical", 1); send_it(); }
}
// a column of a table: its header, or its other lines; a cell too long is cut, to stay on one
static char *column_text(Widget *w, int c, int part) {
  int rows = w->count / w->cols, most = wide_dp / w->cols / 8;
  size_t n = 8;
  for (int r = 0; r < rows; ++r) { n += strlen(w->lines[r * w->cols + c]) + 8; }
  char *z = (char *) malloc(n), *to = z;
  *z = 0;
  for (int r = part; r < (part ? rows : rows ? 1 : 0); ++r) {
    const char *a = w->lines[r * w->cols + c];
    if (r > 1) { *to++ = '\n'; }
    if (part && !c && r == w->value) { to += sprintf(to, "\xe2\x80\xa2 "); }
    for (int k = 0; *a && *a != '\n'; ++a) {
      if ((*a & 0xc0) != 0x80 && ++k > most) { to += sprintf(to, "\xe2\x80\xa6"); break; }
      *to++ = *a;
    }
    *to = 0;
  }
  return z;
}
static void list_height(Widget *w) {
  int most = windows[w->win].dialog ? 14 : 8;
  about(w->win, w->kind == TABLE ? w->scroll : w->outer, "setHeight");
  if ((w->kind == TABLE ? w->count / w->cols - 1 : w->count) > most) { with_int("height", 25 * most); } else { with_text("height", "WRAP_CONTENT"); }
  send_it();
}

static void build(Widget *w, int parent);
static void fills(Widget *w, int id) {   // the canvas, and the boxes around it, take the room left
  set_int(w->win, id, "setHeight", "height", 0);
  set_int(w->win, id, "setLinearLayoutParams", "weight", 1);
}
// A canvas takes what the others leave. Under one that would be small then (a panel of
// settings), it has the width of the screen, and what follows it scrolls.
static int fixed_canvas;
static void build_all(Widget *w, int parent) {
  int held = 0, rest = 0, was = fixed_canvas;
  for (Widget *c = w->first; c; c = c->next) { if (held) { rest += tall(c); } else { held = holds_canvas(c); } }
  int scrolls = held && !landscape && !fixed_canvas && rest > high_dp / 4;
  held = 0;
  for (Widget *c = w->first; c; c = c->next) {
    in_col = 1;
    if (scrolls && !held && holds_canvas(c)) {
      held = fixed_canvas = 1;
      build(c, parent);
      fixed_canvas = was;
      in_col = 1;
      parent = simple(w->win, parent, "createNestedScrollView", 0);
      set_int(w->win, parent, "setHeight", "height", 0);
      set_int(w->win, parent, "setLinearLayoutParams", "weight", 1);
      in_col = 0;
      parent = linear(w->win, parent, 1);
      continue;
    }
    build(c, parent);
  }
}
static void build_row(Widget *w, int parent) {   // cut in several lines when the screen is too narrow
  int sum = 0;
  for (Widget *c = w->first; c; c = c->next) { sum += room(c); }
  int cut = sum > wide_dp;
  w->view = linear(w->win, parent, cut);
  int row = w->view, used = 0;
  for (Widget *c = w->first; c; c = c->next) {
    int n = room(c);
    if (cut && (c == w->first || used + n > wide_dp)) { in_col = 1; row = linear(w->win, w->view, 0); used = 0; }
    used += n;
    in_col = 0;
    build(c, row);
  }
}
static void build(Widget *w, int parent) {
  int win = w->win, stacked = in_col, big = holds_canvas(w);
  char *z;
  w->outer = w->view = w->more = w->less = -1;
  w->wide = w->high = 0;
  switch (w->kind) {
    case COL: case RADIO: case SPLIT: case TAB:
      if (w->kind == SPLIT && !(big && !landscape) && wide_dp >= 600) { build_row(w, parent); break; }
      w->view = linear(win, parent, 1);
      build_all(w, w->view);
      break;
    case ROW:
      if (big && !landscape) { w->view = linear(win, parent, 1); build_all(w, w->view); break; }
      if (big) {   // the canvas takes the width left by the others, that scroll
        int row = w->view = linear(win, parent, 0);
        for (Widget *c = w->first; c; c = c->next) {
          int at = row, its = holds_canvas(c), some = room(c) + 16;
          in_col = 0;
          if (!its) { at = simple(win, row, "createNestedScrollView", 0); in_col = 0; }
          build(c, at);
          if (its) { at = c->outer >= 0 ? c->outer : c->view; }
          set_int(win, at, "setWidth", "width", its ? 0 : some > wide_dp / 2 ? wide_dp / 2 : some);
          set_int(win, at, "setLinearLayoutParams", "weight", its);
        }
        break;
      }
      build_row(w, parent);
      break;
    case FRAME: {
      w->view = linear(win, parent, 1);
      int title = simple(win, w->view, "createTextView", w->text);
      set_int(win, title, "setTextColor", "color", opaque(ACCENT));
      build_all(w, w->view);
      break;
    }
    case TABS: {
      w->view = linear(win, parent, 1);
      int bar = linear(win, w->view, 0), n = 0;
      for (Widget *c = w->first; c; c = c->next) {
        in_col = 0;
        c->more = 0;
        int b = simple(win, bar, "createButton", c->text);
        if (++n == w->value) { set_int(win, b, "setTextColor", "color", opaque(ACCENT)); }
        if (!dark) { set_int(win, b, "setBackgroundColor", "color", opaque(0xe0e0e0)); }
        in_col = 1;
        build(c, w->view);
        c->more = b;
        if (n != w->value) { set_int(win, c->view, "setVisibility", "vis", 0); }
      }
      break;
    }
    case LABEL:
      w->view = simple(win, parent, "createTextView", w->text);
      if (!stacked && !w->right) {   // on the line of the buttons beside it
        about(win, w->view, "setGravity"); with_int("horizontal", 0); with_int("vertical", 1); send_it();
      }
      break;
    case BUTTON:
      w->view = simple(win, parent, "createButton", w->text);
      break;
    case PICTURE: {
      unsigned char *shared;
      w->view = simple(win, parent, "createImageView", 0);
      if (w->bid < 0) {
        w->bid = buffer(w->pw, w->ph, &shared);
        if (shared) {
          memcpy(shared, w->rgba, 4 * w->pw * w->ph);
          method("blitBuffer"); with_int("bid", w->bid); send_it();
          munmap(shared, 4 * w->pw * w->ph);
        }
      }
      if (w->bid >= 0) { show_buffer(win, w->view, w->bid); }
      set_int(win, w->view, "setHeight", "height", w->ph < 40 ? 40 : w->ph);
      notice(win, w->view, "sendClickEvent");
      break;
    }
    case ENTRY: case TEXT:
      view(win, parent, "createEditText", w->text);
      if (w->kind == ENTRY) { with_bool("singleline", 1); } else { with_text("type", "textMultiLine"); }
      w->view = make(win, parent);
      if (!dark) { set_int(win, w->view, "setBackgroundColor", "color", opaque(0x606060)); }
      notice(win, w->view, "sendTextEvent");
      break;
    case CHECK: case SWITCH:   // an empty box is drawn white by the plugin: a switch on a light page
      view(win, parent, dark && w->kind == CHECK ? "createCheckbox" : "createSwitch", w->text);
      with_bool("checked", w->value != 0);
      w->view = make(win, parent);
      break;
    case OPTION:
      z = shown_text(w);
      w->view = simple(win, parent, "createTextView", z);
      free(z);
      set_int(win, w->view, "setTextSize", "size", 18);
      notice(win, w->view, "sendClickEvent");
      break;
    case LIST: case TREE: {
      w->outer = simple(win, parent, "createNestedScrollView", 0);
      in_col = 0;
      view(win, w->outer, "createHorizontalScrollView", 0);
      with_bool("fillviewport", 1);
      int across = make(win, w->outer);
      z = shown_text(w);
      w->view = simple(win, across, "createTextView", z);
      free(z);
      set_int(win, w->view, "setTextSize", "size", windows[win].dialog ? 22 : 18);
      list_height(w);
      notice(win, w->view, "sendTouchEvent");
      break;
    }
    case CHOICE:
      z = shown_text(w);
      w->view = simple(win, parent, "createButton", z);
      free(z);
      if (!dark) { set_int(win, w->view, "setBackgroundColor", "color", opaque(0xe0e0e0)); }
      break;
    case PROGRESS:
      w->view = simple(win, parent, "createProgressBar", 0);
      set_int(win, w->view, "setProgress", "progress", w->value);
      break;
    case SLIDER: case SPIN:   // between two buttons: the plugin does not draw the empty part of a bar on a light page
      w->outer = linear(win, parent, 0);
      w->less = simple(win, w->outer, "createButton", "-");
      if (w->kind == SLIDER) {
        w->view = simple(win, w->outer, "createProgressBar", 0);
        set_int(win, w->view, "setProgress", "progress", w->value);
        set_int(win, w->view, "setWidth", "width", 0);
        notice(win, w->view, "sendTouchEvent");
      } else {
        z = shown_text(w);
        w->view = simple(win, w->outer, "createTextView", z);
        free(z);
        about(win, w->view, "setGravity"); with_int("horizontal", 1); with_int("vertical", 1); send_it();
      }
      w->more = simple(win, w->outer, "createButton", "+");
      if (w->kind == SLIDER) {   // the bar has the width the buttons leave
        set_int(win, w->less, "setLinearLayoutParams", "weight", 0);
        set_int(win, w->more, "setLinearLayoutParams", "weight", 0);
      }
      if (!dark) {
        set_int(win, w->less, "setBackgroundColor", "color", opaque(0xe0e0e0));
        set_int(win, w->more, "setBackgroundColor", "color", opaque(0xe0e0e0));
      }
      break;
    case TABLE: {   // the header, then a view for each column: its lines, one a row
      w->more = linear(win, parent, 1);
      for (int part = 0; part < 2; ++part) {
        int into = w->more;
        in_col = 1;
        if (part) { into = w->scroll = simple(win, w->more, "createNestedScrollView", 0); in_col = 0; }
        int row = linear(win, into, 0);
        for (int c = 0; c < w->cols; ++c) {
          in_col = 0;
          z = column_text(w, c, part);
          int cell = w->cells[part * w->cols + c] = simple(win, row, "createTextView", z);
          free(z);
          set_int(win, cell, "setWidth", "width", 0);   // the same for all
          if (!part) { set_int(win, cell, "setTextColor", "color", opaque(ACCENT)); }
        }
        w->view = row;
      }
      list_height(w);
      notice(win, w->view, "sendTouchEvent");
      w->outer = w->more;   // the whole of it is hidden, or takes the room
      break;
    }
    case CANVAS: {
      Window *o = &windows[win];
      w->view = simple(win, parent, "createImageView", 0);
      if (o->bid >= 0) { show_buffer(win, w->view, o->bid); }
      notice(win, w->view, "sendTouchEvent");
      o->measure_at = ms_now() + 30;
      if (win == current) { dirty = 1; } else { o->dirty = 1; }
      break;
    }
  }
  w->changed &= D_LOOK;
  colour_it(w);
  w->changed = 0;
  int outside = w->outer >= 0 ? w->outer : w->view;
  if (big && stacked && !fixed_canvas) { fills(w, outside); }
  if (w->kind == CANVAS && fixed_canvas) {
    int high = wide_dp * windows[win].asked_h / windows[win].asked_w;
    set_int(win, outside, "setHeight", "height", high > high_dp / 2 ? high_dp / 2 : high);
  }
  if (w->hidden) { set_int(win, outside, "setVisibility", "vis", 0); }
}

static void configuration(const char *c) {
  wide_dp = number(member(c, "screenwidth"), wide_dp + 16) - 16;   // less the margins
  high_dp = number(member(c, "screenheight"), high_dp);
  landscape = says(member(c, "orientation"), "landscape");
  const char *d = member(c, "density");
  if (d && atof(d) > 0) { density = atof(d); }
  if (dark < 0) { dark = is_true(member(c, "dark_mode")); }
}

static int size_of(int win, int id, int *w, int *h) {   // in pixels; false before the first layout
  about(win, id, "getDimensions");
  const char *p = call_it(0);
  *w = *h = 0;
  return sscanf(p, "[%d,%d]", w, h) == 2 && *w > 0 && *h > 0;
}

// A menu is a panel of its window, under the button: a dialog would be in the middle of the
// screen, the plugin cannot say where. Behind it a view that shows nothing takes the taps outside.
static void close_menu(int win) {
  Window *o = &windows[win];
  if (o->dropped) { for (Widget *c = o->dropped->first; c; c = c->next) { c->view = -1; } }
  if (o->drop >= 0 && o->built) { about(win, o->drop, "deleteView"); send_it(); }
  o->drop = o->drop_back = -1;
  o->dropped = 0;
}
static int menu_line(int win, int parent, const char *before, const char *text, const char *after) {
  char *z = (char *) malloc(strlen(before) + strlen(text) + strlen(after) + 1);
  sprintf(z, "%s%s%s", before, text, after);
  int id = simple(win, parent, "createTextView", z);
  free(z);
  set_int(win, id, "setTextSize", "size", 18);
  set_int(win, id, "setPadding", "padding", 12);
  notice(win, id, "sendClickEvent");
  return id;
}
static void open_menu(int win, Widget *menu) {
  Window *o = &windows[win];
  int w, h, y = 0;   // 8 of padding above the button, less what both buttons leave empty
  close_menu(win);
  if (size_of(win, o->menu_view, &w, &h)) { y += (int) (h / density); }
  if (o->scroller >= 0) {   // the button goes up with the page
    int x = 0, up = 0;
    about(win, o->scroller, "getScrollPosition");
    if (sscanf(call_it(0), "[%d,%d]", &x, &up) == 2) { y -= (int) (up / density); }
  }
  in_col = 0;
  o->drop = simple(win, o->root, "createFrameLayout", 0);
  notice(win, o->drop, "sendClickEvent");
  int panel = simple(win, o->drop, "createFrameLayout", 0);
  set_text(win, panel, "setWidth", "width", "WRAP_CONTENT");
  set_text(win, panel, "setHeight", "height", "WRAP_CONTENT");
  about(win, panel, "setMargin"); with_int("margin", 8); send_it();
  about(win, panel, "setMargin"); with_int("margin", y < 0 ? 0 : y); with_text("dir", "top"); send_it();
  // Only a button has a background that can be coloured: one without text, behind the lines. It
  // is raised, so alone in a box of its own, or it would hide them. It draws 4 dp inside its
  // sides, 6 inside its top and bottom.
  int back = simple(win, simple(win, panel, "createFrameLayout", 0), "createButton", "");
  set_int(win, back, "setBackgroundColor", "color", opaque(dark ? 0x424242 : 0xffffff));
  panel = simple(win, panel, "createNestedScrollView", 0);
  static const char *const sides[] = {"left", "right", "top", "bottom"};
  for (int i = 0; i < 4; ++i) {
    about(win, panel, "setMargin"); with_int("margin", i < 2 ? 4 : 6); with_text("dir", sides[i]); send_it();
  }
  panel = linear(win, panel, 1);
  if (menu->up && (menu->up->up || menu->up->first->next)) {   // the way back to the menu it comes from
    o->drop_back = menu_line(win, panel, "\xe2\x80\xb9 ", menu->text, "");
    set_int(win, o->drop_back, "setTextColor", "color", opaque(ACCENT));
  }
  o->dropped = menu;
  for (Widget *c = menu->first; c; c = c->next) {
    c->view = menu_line(win, panel, c->kind == TICK && c->value ? "\xe2\x80\xa2 " : "", c->text, c->kind == MENU ? " \xe2\x80\xba" : "");
  }
  if (o->built < 0) { o->built = o->up = 0; }   // hidden meanwhile: without its menu at its next resume
}

static void build_window(int win) {
  Window *o = &windows[win];
  close_menu(win);   // the new page takes the place of all
  o->built = 1;
  o->built_at = ms_now();
  method("getConfiguration"); with_int("aid", o->aid);
  configuration(call_it(0));
  method("setTheme"); with_int("aid", o->aid);
  with_int("statusBarColor", opaque(dark ? 0 : 0x404040));   // its signs are always white
  with_int("colorPrimary", opaque(dark ? 0 : 0x404040));
  with_int("windowBackground", opaque(paper())); with_int("textColor", opaque(letters()));
  with_int("colorAccent", opaque(ACCENT));
  send_it();
  int big = holds_canvas(o->page), top;
  in_col = 0;
  o->root = o->bar->first ? simple(win, -1, "createFrameLayout", 0) : -1;   // the page, then the open menu over it
  o->scroller = -1;
  if (big) {   // no scrolling: it would take the moves of the finger on the canvas
    top = linear(win, o->root, 1);
  } else {
    top = o->scroller = simple(win, o->root, "createNestedScrollView", 0);
    in_col = 0;
    top = linear(win, top, 1);
  }
  set_int(win, top, "setPadding", "padding", o->dialog ? 16 : 8);
  o->menu_view = -1;
  if (o->bar->first || o->title[0]) {
    int head_ = top;
    if (o->bar->first) {
      head_ = linear(win, top, 0);
      o->menu_view = simple(win, head_, "createButton", "\xe2\x98\xb0");
      set_int(win, o->menu_view, "setLinearLayoutParams", "weight", 0);
      if (!dark) { set_int(win, o->menu_view, "setBackgroundColor", "color", opaque(0xe0e0e0)); }
    }
    in_col = head_ == top;
    int title = simple(win, head_, "createTextView", o->title);
    set_int(win, title, "setTextSize", "size", 18);
    set_int(win, title, "setTextColor", "color", opaque(ACCENT));
    if (head_ != top) { about(win, title, "setGravity"); with_int("horizontal", 0); with_int("vertical", 1); send_it(); }
  }
  in_col = 1;
  build(o->page, top);
  if (o->built < 0) { o->built = 0; o->up = 0; }   // it was hidden meanwhile: again at its next resume
}

static void line_seen(Widget *w) {   // a long list goes to the line the program chose
  if (w->count <= 8 || w->value < 1) { return; }
  int line = (int) (21.1 * density), y = (int) (w->value - 4) * line;
  about(w->win, w->outer, "setScrollPosition"); with_int("x", 0); with_int("y", y < 0 ? 0 : y); with_bool("soft", 0); send_it();
}
static void change(Widget *w) {   // the view of a widget says what changed
  int c = w->changed;
  w->changed = 0;
  if (w->view < 0 || w->kind >= MENU) { return; }
  if (c & D_VISIBLE) { set_int(w->win, w->outer >= 0 ? w->outer : w->view, "setVisibility", "vis", w->hidden ? 0 : 2); }
  if (c & D_LOOK) { w->changed = D_LOOK; colour_it(w); w->changed = 0; }
  if (!(c & (D_TEXT | D_VALUE))) { return; }
  if (w->kind == CHECK || w->kind == SWITCH) {
    if (c & D_VALUE) { about(w->win, w->view, "setChecked"); with_bool("checked", w->value != 0); send_it(); }
    if (!(c & D_TEXT)) { return; }
  }
  if (w->kind == PROGRESS || w->kind == SLIDER) { set_int(w->win, w->view, "setProgress", "progress", w->value); return; }
  if (w->kind == TABS || w->kind == FRAME) { windows[w->win].built = 0; return; }
  if (w->kind == PICTURE || w->kind == CANVAS || w->kind < LABEL) { return; }
  if (w->kind == TABLE) {
    for (int i = 0; i < 2 * w->cols; ++i) {
      char *z = column_text(w, i % w->cols, i / w->cols);
      set_text(w->win, w->cells[i], "setText", "text", z);
      free(z);
    }
    if (c & D_TEXT) { list_height(w); }
    return;
  }
  if ((w->kind == ENTRY || w->kind == TEXT || w->kind == LABEL || w->kind == BUTTON) && !(c & D_TEXT)) { return; }
  char *z = shown_text(w);
  set_text(w->win, w->view, "setText", "text", z);
  free(z);
  if (w->outer >= 0 && listed(w)) {
    if (c & D_TEXT) { list_height(w); }
    if (c & D_VALUE) { line_seen(w); }
  }
}
static void resized(intptr_t w, intptr_t h) {   // the canvas of the current window
  if (!resize_pixels(w, h)) { return; }
  intptr_t id = windows[current].resize_id;
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].id == id && !queue[i].mouse && queue[i].win == current) { return; }
  }
  push(current, id);
}
static void measure(void) {   // the canvas fills its place; the size asked always fits in it
  Window *o = &windows[current];
  int w, h;
  o->measure_at = ms_now() - o->built_at < 500 ? o->built_at + 510 : 0;   // the first layout may not be the last
  if (!o->resize_id || !o->canvas || o->canvas->hidden || o->canvas->view < 0) { return; }
  if (!size_of(current, o->canvas->view, &w, &h)) { o->measure_at = ms_now() + 50; return; }
  if ((long) w * o->asked_h < (long) h * o->asked_w) { resized(o->asked_w, (long) h * o->asked_w / w); }
  else { resized((long) w * o->asked_h / h, o->asked_h); }
}
static void draw(void) {   // the canvas of the current window
  Window *o = &windows[current];
  dirty = 0;
  o->drawn_at = ms_now();
  if (o->bw != width || o->bh != height || o->bid < 0) {
    if (o->no_buffer) { return; }
    int old = o->bid;
    if (o->shared) { munmap(o->shared, 4 * (size_t) o->bw * o->bh); }
    o->bid = buffer(width, height, &o->shared);
    o->bw = width; o->bh = height;
    if (o->bid < 0) { o->no_buffer = 1; return; }
    memcpy(o->shared, pixels, 4 * (size_t) width * height);
    method("blitBuffer"); with_int("bid", o->bid); send_it();
    show_buffer(current, o->canvas->view, o->bid);
    drop_buffer(old);
    return;
  }
  if (!o->shared) { return; }
  memcpy(o->shared, pixels, 4 * (size_t) width * height);
  method("blitBuffer"); with_int("bid", o->bid); send_it();
  about(current, o->canvas->view, "refreshImageView"); send_it();
}

static int open_activity(int win) {
  Window *o = &windows[win];
  int beside = -1;
  for (int i = 0; i < ALL_WINDOWS; ++i) { if (i != win && windows[i].used && windows[i].aid >= 0) { beside = windows[i].tid; } }
  method("newActivity");
  if (beside >= 0) { with_int("tid", beside); }
  if (o->dialog) { with_bool("dialog", 1); }
  with_bool("intercept", 1);
  const char *p = call_it(0);
  int tid = beside;
  if (*p == '[') { if (sscanf(p, "[%d,%d]", &o->aid, &tid) < 1) { o->aid = -1; } } else { o->aid = number(p, -1); }
  o->tid = tid;
  o->built = o->up = 0;
  return o->aid >= 0;
}
static long long flush(void) {   // what changed is sent; when to come back for the rest, 0 for never
  long long again = 0;
  int was = current;
  for (int i = 0; i < ALL_WINDOWS && calls >= 0; ++i) {
    Window *o = &windows[i];
    if (!o->used || !o->shown) { continue; }
    if (o->aid < 0 && !o->closing && !open_activity(i)) { continue; }   // closed by the user, kept by the program
    if (!o->up) { continue; }
    if (!o->built) { build_window(i); }
    if (!o->built) { continue; }
    for (Widget *w = living; w; w = w->live) { if (w->win == i && w->changed) { change(w); } }
    if (!o->canvas) { continue; }
    use_window(i);
    if (o->measure_at && o->measure_at <= ms_now()) { measure(); }
    if (dirty && !o->canvas->hidden && o->built && calls >= 0) {   // 60 pictures a second at most
      if (ms_now() - o->drawn_at >= 16) { draw(); }
      else if (!again || o->drawn_at + 16 < again) { again = o->drawn_at + 16; }
    }
    if (o->measure_at && (!again || o->measure_at < again)) { again = o->measure_at; }
  }
  use_window(was);
  return again;
}

// ---- What the plugin tells ----

static int popup(const char *title, char **lines, int count, intptr_t chosen);

static Widget *of_view(int win, int id) {
  for (Widget *w = living; w; w = w->live) {
    if (w->win == win && (w->view == id || w->more == id || w->less == id)) { return w; }
  }
  return 0;
}
static void chosen(Widget *w, intptr_t v) {   // by the user
  long long t = ms_now();
  int again = w->value == v && t - w->clicked < 500;
  w->clicked = again ? 0 : t;
  if (w->value != v) { w->value = v; w->changed |= D_VALUE; push(w->win, w->change); }
  if (again) { push(w->win, w->twice); }
}
static void clicked(int win, int id, const char *value) {
  Widget *w = of_view(win, id);
  if (id == windows[win].menu_view) {
    Widget *bar = windows[win].bar;   // a single menu opens at once
    open_menu(win, bar->first && !bar->first->next ? bar->first : bar);
    return;
  }
  if (windows[win].drop >= 0 && id == windows[win].drop) { close_menu(win); return; }   // a tap outside
  if (windows[win].drop_back >= 0 && id == windows[win].drop_back) { open_menu(win, windows[win].dropped->up); return; }
  if (!w) { return; }
  switch (w->kind) {
    case BUTTON: case PICTURE: push(win, w->id); break;
    case MENU: open_menu(win, w); break;
    case TICK: w->value = ~w->value;   // then as an item
    case ITEM: close_menu(win); push(win, w->id); break;
    case CHECK: case SWITCH: w->value = is_true(member(value, "set")) ? -1 : 0; push(win, w->change); break;
    case OPTION:
      if (!w->value) {
        lug_set_value(w, -1);
        for (Widget *o = w->up->first; o; o = o->next) { push(win, o->change); }
      }
      break;
    case SPIN: case SLIDER: {
      intptr_t was = w->value;
      lug_set_value(w, was + (id == w->more ? 1 : -1));
      if (w->value != was) { push(win, w->change); }
      break;
    }
    case CHOICE: {
      int k = popup("", w->lines, w->count, w->value);
      if (k && alive(w) && k != w->value) { lug_set_value(w, k); push(win, w->change); }
      break;
    }
    case TAB: {
      int n = 1;
      for (Widget *c = w->up->first; c != w; c = c->next) { ++n; }
      if (w->up->value != n) { lug_set_value(w->up, n); push(win, w->up->change); }
      break;
    }
  }
}
static void touched(int win, int id, const char *value) {
  Widget *w = of_view(win, id);
  const char *action = member(value, "action"), *p = member(value, "pointers");
  if (!w || !p) { return; }
  while (*p == '[') { ++p; }
  int x = number(member(p, "x"), 0), y = number(member(p, "y"), 0);   // the first finger
  int kind = says(action, "down") ? 1 : says(action, "move") ? 2 : says(action, "up") || says(action, "cancel") ? 3 : 0;
  if (!kind) { return; }
  if (w->kind == CANVAS) { push_event(win, w->id, kind, x, y); return; }
  if (w->kind == SLIDER) {
    if (!w->wide && !size_of(win, id, &w->wide, &w->high)) { w->wide = 0; return; }
    intptr_t v = kept_in(w, (intptr_t) x * 100 / w->wide);
    if (v != w->value) { w->value = v; w->changed |= D_VALUE; push(win, w->change); }
    return;
  }
  if (kind == 1) { w->down = 1; w->down_y = y; }
  if (kind != 3 || !w->down) { return; }
  w->down = 0;   // a tap; a list that scrolls ends in cancel
  int wide, high, n = w->kind == TABLE ? w->count / w->cols - 1 : w->count;
  if (says(action, "cancel") || abs(y - w->down_y) > 40 || n < 1 || !size_of(win, id, &wide, &high)) { return; }
  int line = y * n / high + 1;
  if (y >= 0 && line <= n) { chosen(w, line); }
}
static void told(const char *e) {
  const char *type = member(e, "type"), *value = member(e, "value");
  int aid = number(member(value, "aid"), -1), id = number(member(value, "id"), -1), win = 0;
  if (says(type, "config")) {   // the phone was turned; it does not always name a window
    int was = landscape, wide = wide_dp;
    configuration(value);
    for (int i = 0; i < ALL_WINDOWS; ++i) {
      if (was != landscape || wide != wide_dp) { windows[i].built = 0; }
      windows[i].measure_at = ms_now() + 300;
    }
    return;
  }
  if (aid < 0) { return; }
  while (win < ALL_WINDOWS && !(windows[win].used && windows[win].aid == aid)) { ++win; }
  if (win == ALL_WINDOWS) { return; }
  Window *o = &windows[win];
  if (says(type, "click")) { clicked(win, id, value); }
  else if (says(type, "touch")) { touched(win, id, value); }
  else if (says(type, "text")) {
    Widget *w = of_view(win, id);
    char *z = string_of(member(value, "text"));
    if (w && (w->kind == ENTRY || w->kind == TEXT) && strcmp(z, w->text) && !(w->changed & D_TEXT)) {
      free(w->text);
      w->text = z;
      push(win, w->change);
    } else { free(z); }
  }
  else if (says(type, "back")) {   // closes the open menu first
    if (o->drop >= 0) { close_menu(win); } else { push(win, CLOSE_ID); }
  }
  else if (says(type, "create")) { o->built = 0; }
  else if (says(type, "start") || says(type, "resume")) { o->up = 1; }
  else if (says(type, "stop")) { o->up = 0; }
  else if (says(type, "destroy") && is_true(member(value, "finishing"))) {
    o->aid = -1; o->up = o->built = 0; o->closing = 1;   // swept away by the user
    push(win, CLOSE_ID);
  }
}

// ---- Events ----

// sends what changed, then reads what came, waiting for it when asked. False when interrupted.
static int step(int block) {
  long long until = flush();
  long long t = ms_now();
  for (int i = 0; i < TIMERS; ++i) {
    if (!timers[i].at) { continue; }
    if (timers[i].at <= t) { timers[i].at = 0; push(timers[i].win, timers[i].id); }
    else if (!until || timers[i].at < until) { until = timers[i].at; }
  }
  if (head != tail) { block = 0; }
  int wait = !block ? 0 : !until ? -1 : until <= t ? 0 : (int) (until - t);
  if (events < 0) {   // no plugin any more: the windows are told to close, not too fast
    usleep(50000);
    if (block && head == tail) { push(main_win >= 0 ? main_win : current, CLOSE_ID); }
    return 1;
  }
  for (;;) {
    struct pollfd ready = {events, POLLIN, 0};
    int k = poll(&ready, 1, wait);
    if (k < 0) { return 0; }
    if (!k) { return 1; }
    char *e = message(events, 0);
    if (!e) { lost(); return 1; }
    told(e);   // may open the list of a choice, and wait there
    free(e);
    if (events < 0) { return 1; }
    wait = 0;
  }
}
static intptr_t next_event(int block) {
  while (head == tail || !block) {
    int ok = step(block);
    if (!block || !ok) { break; }
  }
  while (head != tail && !windows[queue[head].win].used) { head = (head + 1) % QUEUE; }
  if (head == tail) { return 0; }
  now = queue[head];
  head = (head + 1) % QUEUE;
  use_window(now.win);
  if (now.id == CLOSE_ID) { windows[now.win].closing = 0; }   // kept by the program: shown again
  return now.id;
}
intptr_t lug_wait(void) { return next_event(1); }
intptr_t lug_poll(void) { return next_event(0); }
intptr_t lug_show(void) {
  Window *o = &windows[current];
  if (!o->used || o->shown || !connected()) { return 0; }
  o->shown = 1;
  if (main_win < 0 && !o->dialog) { main_win = current; }
  if (!open_activity(current)) { o->shown = 0; return 0; }
  return -1;
}
void lug_after(intptr_t ms, intptr_t id) {   // asked again before it ran: put off
  int slot = -1;
  for (int i = 0; i < TIMERS; ++i) {
    if (timers[i].at && timers[i].id == id) { slot = i; break; }
    if (!timers[i].at && slot < 0) { slot = i; }
  }
  if (slot < 0) { return; }
  timers[slot].at = ms_now() + (ms < 1 ? 1 : ms);
  timers[slot].id = id;
  timers[slot].win = current;
}
void lug_on_key(intptr_t id) { windows[current].key_id = id; }     // the plugin tells no key:
void lug_on_keys(intptr_t id) { windows[current].keys_id = id; }   // only the tests give some
void lug_on_hover(intptr_t id) { windows[current].hover_id = id; }   // no mouse either
void lug_hand(intptr_t f) { (void) f; }
intptr_t lug_mouse_kind(void) { return now.mouse; }
intptr_t lug_mouse_x(void) { return now.x; }
intptr_t lug_mouse_y(void) { return now.y; }
intptr_t lug_key(void) { return now.x; }

void lug_press(Widget *w) { NEED(w) if (w->kind == TICK) { w->value = ~w->value; } push(w->win, w->id); }
void lug_test_key(intptr_t code) { push_event(current, windows[current].key_id, 0, code, 0); }
void lug_test_mouse(intptr_t mouse, intptr_t x, intptr_t y) {
  if (windows[current].canvas) {
    push_event(current, mouse == 7 ? windows[current].hover_id : windows[current].canvas->id, mouse, x, y);
  }
}

// ---- The canvas ----

void lug_canvas(intptr_t w, intptr_t h, intptr_t id) {
  if (windows[current].canvas || w < 1 || h < 1 || w > 4096 || h > 4096) { return; }
  Widget *c = made(CANVAS, "", 0);
  if (!c) { return; }
  Window *o = &windows[current];
  c->id = id;
  o->canvas = c;
  o->asked_w = width = (int) w;
  o->asked_h = height = (int) h;
  pixels = (unsigned char *) malloc(4 * w * h);
  kept = (unsigned char *) malloc(4 * w * h);
  memset(pixels, 255, 4 * w * h);
  memset(kept, 255, 4 * w * h);
  dirty = 1;
}
void lug_on_resize(intptr_t id) { if (windows[current].canvas) { windows[current].resize_id = id; } }
void lug_test_resize(intptr_t w, intptr_t h) { if (windows[current].resize_id) { resized(w, h); } }
unsigned char *lug_pixels(void) { dirty = pixels != 0; return pixels; }

static void put4(unsigned char *p, unsigned v) { for (int i = 0; i < 4; ++i) { p[i] = (unsigned char) (v >> (24 - 8 * i)); } }
static unsigned get4(const unsigned char *p) { return (unsigned) p[0] << 24 | p[1] << 16 | p[2] << 8 | p[3]; }
static void chunk(FILE *f, const char *name, const unsigned char *data, unsigned n) {
  unsigned char b[4];
  put4(b, n);
  fwrite(b, 1, 4, f);
  fwrite(name, 1, 4, f);
  if (n) { fwrite(data, 1, n, f); }
  uLong sum = crc32(0, (const Bytef *) name, 4);
  if (n) { sum = crc32(sum, data, n); }
  put4(b, (unsigned) sum);
  fwrite(b, 1, 4, f);
}
intptr_t lug_save(const char *a, intptr_t n) {   // the canvas as a PNG file, -1 when written
  if (!pixels || n < 1) { return 0; }
  size_t line = 4 * (size_t) width + 1, all = line * height;
  unsigned char *raw = (unsigned char *) malloc(all);
  for (int y = 0; y < height; ++y) {
    raw[y * line] = 0;
    memcpy(raw + y * line + 1, pixels + 4 * (size_t) y * width, line - 1);
  }
  uLongf packed_n = compressBound(all);
  unsigned char *packed = (unsigned char *) malloc(packed_n), header[13] = {0};
  int ok = compress2(packed, &packed_n, raw, all, 6) == Z_OK;
  free(raw);
  char *path = text_of(a, n);
  FILE *f = ok ? fopen(path, "wb") : 0;
  free(path);
  if (f) {
    put4(header, (unsigned) width);
    put4(header + 4, (unsigned) height);
    header[8] = 8; header[9] = 6;
    fwrite("\x89PNG\r\n\x1a\n", 1, 8, f);
    chunk(f, "IHDR", header, 13);
    chunk(f, "IDAT", packed, (unsigned) packed_n);
    chunk(f, "IEND", 0, 0);
    ok = !ferror(f);
    if (fclose(f)) { ok = 0; }
  } else { ok = 0; }
  free(packed);
  return ok ? -1 : 0;
}
static int paeth(int a, int b, int c) {
  int p = a + b - c, pa = abs(p - a), pb = abs(p - b), pc = abs(p - c);
  return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
}
// A PNG file at the top left of the canvas, on white; -1 when read. 8 bits a channel, not
// interlaced: what nearly every program writes.
intptr_t lug_load(const char *a, intptr_t n) {
  if (!pixels || n < 1) { return 0; }
  char *path = text_of(a, n);
  FILE *f = fopen(path, "rb");
  free(path);
  if (!f) { return 0; }
  unsigned char b[25], palette[768] = {0}, *packed = 0, *raw = 0;
  size_t packed_n = 0;
  int w = 0, h = 0, type = 0, ok = 0;
  if (fread(b, 1, 8, f) != 8 || memcmp(b, "\x89PNG\r\n\x1a\n", 8)) { fclose(f); return 0; }
  while (fread(b, 1, 8, f) == 8) {
    unsigned size = get4(b);
    if (size > 256u << 20) { break; }
    if (!memcmp(b + 4, "IEND", 4)) { ok = 1; break; }
    unsigned char *data = (unsigned char *) malloc(size + 4);
    if (fread(data, 1, size + 4, f) != size + 4) { free(data); break; }
    if (!memcmp(b + 4, "IHDR", 4) && size == 13) {
      w = (int) get4(data); h = (int) get4(data + 4); type = data[9];
      if (data[8] != 8 || data[12]) { w = 0; }
    }
    if (!memcmp(b + 4, "PLTE", 4)) { memcpy(palette, data, size > 768 ? 768 : size); }
    if (!memcmp(b + 4, "IDAT", 4)) {
      packed = (unsigned char *) realloc(packed, packed_n + size + 1);
      memcpy(packed + packed_n, data, size);
      packed_n += size;
    }
    free(data);
  }
  fclose(f);
  int channels = type == 0 || type == 3 ? 1 : type == 4 ? 2 : type == 2 ? 3 : type == 6 ? 4 : 0;
  ok = ok && channels && packed && w > 0 && h > 0 && w <= 16384 && h <= 16384;
  size_t line = (size_t) w * channels + 1;
  uLongf all = ok ? line * h : 0;
  if (ok) {
    raw = (unsigned char *) malloc(all);
    ok = uncompress(raw, &all, packed, packed_n) == Z_OK && all == line * h;
  }
  free(packed);
  if (!ok) { free(raw); return 0; }
  lug_erase();
  for (int y = 0; y < h; ++y) {
    unsigned char *row = raw + y * line + 1, *over = y ? row - line : 0;
    for (size_t i = 0; i + 1 < line; ++i) {
      int left = i >= (size_t) channels ? row[i - channels] : 0, up = over ? over[i] : 0;
      int corner = over && i >= (size_t) channels ? over[i - channels] : 0;
      int how = row[-1];
      row[i] = (unsigned char) (row[i] + (how == 1 ? left : how == 2 ? up : how == 3 ? (left + up) / 2 : how == 4 ? paeth(left, up, corner) : 0));
    }
    for (int x = 0; y < height && x < w && x < width; ++x) {
      unsigned char *from = row + x * channels, *to = pixels + 4 * (y * width + x);
      int alpha = channels == 2 ? from[1] : channels == 4 ? from[3] : 255;
      for (int c = 0; c < 3; ++c) {
        int v = type == 3 ? palette[3 * from[0] + c] : channels < 3 ? from[0] : from[c];
        to[c] = (unsigned char) ((v * alpha + 255 * (255 - alpha)) / 255);
      }
    }
  }
  free(raw);
  dirty = 1;
  return -1;
}

// ---- Dialogs: windows of our own, that wait for their answer ----

static int dialog(const char *title) {   // its number, -1 when it cannot be; the current window
  int win = window_at(WINDOWS, ALL_WINDOWS, title, (intptr_t) strlen(title));
  if (win >= 0) { windows[win].dialog = 1; }
  return win;
}
static intptr_t answer(int win) {   // the next action of that window; CLOSE_ID too. The others wait.
  for (;;) {
    for (int i = head; i != tail; i = (i + 1) % QUEUE) {
      if (queue[i].win != win) { continue; }
      intptr_t id = queue[i].id;
      for (int j = (i + 1) % QUEUE; j != tail; i = j, j = (j + 1) % QUEUE) { queue[i] = queue[j]; }
      tail = (tail + QUEUE - 1) % QUEUE;
      return id;
    }
    if (events < 0) { return CLOSE_ID; }
    // step returns at once while the events of the others wait: poll for ours alone
    struct pollfd ready = {events, POLLIN, 0};
    if (head != tail) { poll(&ready, 1, 30); }
    step(1);
  }
}
static void over(int win, int was) {
  forget_window(win);
  use_window(was);
}
static void say(const char *a, intptr_t n) { lug_label(a, n); }
static void choose(const char *z, intptr_t id) {
  intptr_t bg = button_bg, fg = button_fg;
  button_bg = button_fg = -1;
  lug_button(z, (intptr_t) strlen(z), id);
  button_bg = bg; button_fg = fg;
}
static int popup(const char *title, char **lines, int count, intptr_t value) {   // the line chosen from 1, or 0
  int was = current, win = dialog(title);
  if (win < 0) { return 0; }
  Widget *last = newest, *list = lug_list();
  for (int i = 0; i < count; ++i) { lug_add(list, lines[i], (intptr_t) strlen(lines[i])); }
  list->value = value;
  list->change = 1;
  list->twice = 1;
  list->clicked = value ? ms_now() + 1000000 : 0;   // one tap on the line already chosen is enough
  int k = lug_show() && answer(win) == 1 ? (int) list->value : 0;
  over(win, was);
  newest = last;
  return k;
}
void lug_message(const char *a, intptr_t n) {
  int was = current, win = dialog(windows[current].used ? windows[current].title : "");
  if (win < 0) { return; }
  Widget *last = newest;
  say(a, n);
  choose("OK", 1);
  if (lug_show()) { answer(win); }
  over(win, was);
  newest = last;
}
intptr_t lug_ask(const char *a, intptr_t n) {
  int was = current, win = dialog(windows[current].used ? windows[current].title : "");
  if (win < 0) { return 0; }
  Widget *last = newest;
  say(a, n);
  lug_row();
  choose("No", 1);
  choose("Yes", 2);
  lug_end();
  intptr_t yes = lug_show() && answer(win) == 2 ? -1 : 0;
  over(win, was);
  newest = last;
  return yes;
}

static int by_name(const void *a, const void *b) { return strcasecmp(*(char *const *) a, *(char *const *) b); }
static void show_folder(Widget *list, const char *folder) {   // .., the folders with a /, the files
  char **names[2] = {0, 0};
  int counts[2] = {0, 0};
  lug_clear(list);
  lug_add(list, "../", 3);
  DIR *d = opendir(folder);
  for (struct dirent *e; d && (e = readdir(d));) {
    if (e->d_name[0] == '.') { continue; }
    char path[4400];
    struct stat s;
    snprintf(path, sizeof(path), "%s/%s", folder, e->d_name);
    int file = stat(path, &s) || !S_ISDIR(s.st_mode);
    char *z = (char *) malloc(strlen(e->d_name) + 2);
    sprintf(z, "%s%s", e->d_name, file ? "" : "/");
    names[file] = (char **) realloc(names[file], (counts[file] + 1) * sizeof(char *));
    names[file][counts[file]++] = z;
  }
  if (d) { closedir(d); }
  for (int k = 0; k < 2; ++k) {
    if (counts[k]) { qsort(names[k], counts[k], sizeof(char *), by_name); }
    for (int i = 0; i < counts[k]; ++i) { lug_add(list, names[k][i], (intptr_t) strlen(names[k][i])); free(names[k][i]); }
    free(names[k]);
  }
}
const char *lug_file(intptr_t save) {   // the file chosen, empty when cancelled
  static char path[4400], folder[4096];
  path[0] = 0;
  if (!folder[0] && !getcwd(folder, sizeof(folder))) { strcpy(folder, "/"); }
  int was = current, win = dialog(save ? "Save" : "Open");
  if (win < 0) { return path; }
  Widget *last = newest, *where, *list, *name = 0;
  lug_label(folder, (intptr_t) strlen(folder));
  where = newest;
  list = lug_list();
  list->change = 1;
  show_folder(list, folder);
  if (save) { name = lug_entry(); }
  lug_row();
  choose("Cancel", 2);
  if (save) { choose("Save", 3); }
  lug_end();
  for (intptr_t id = lug_show() ? 1 : 2; id == 1 || id == 3;) {
    id = answer(win);
    if (id == 3) {
      if (!name->text[0]) { id = 1; continue; }
      snprintf(path, sizeof(path), "%s/%s", folder[1] ? folder : "", name->text);
      struct stat s;
      if (!stat(path, &s)) {   // it exists: replaced only when the user says so
        char z[4500];
        snprintf(z, sizeof(z), "%s exists. Replace it?", name->text);
        if (!lug_ask(z, (intptr_t) strlen(z))) { path[0] = 0; id = 1; continue; }
      }
      break;
    }
    if (id != 1 || list->value < 1) { continue; }
    char *z = list->lines[list->value - 1];
    size_t n = strlen(z);
    if (z[n - 1] != '/') {
      if (save) { lug_set_text(name, z, (intptr_t) n); continue; }
      snprintf(path, sizeof(path), "%s/%s", folder[1] ? folder : "", z);
      break;
    }
    if (!strcmp(z, "../")) {
      char *cut = strrchr(folder, '/');
      if (cut) { cut[cut == folder] = 0; }
    } else if (strlen(folder) + n + 2 < sizeof(folder)) {
      if (folder[1]) { strcat(folder, "/"); }
      strncat(folder, z, n - 1);
    }
    show_folder(list, folder);
    lug_set_text(where, folder, (intptr_t) strlen(folder));
  }
  over(win, was);
  newest = last;
  return path;
}
intptr_t lug_colour(intptr_t rgb) {   // the colour chosen as $RRGGBB, -1 when cancelled
  static const int some[24] = {
    0x000000, 0x404040, 0x808080, 0xc0c0c0, 0xe8e8e8, 0xffffff, 0x800000, 0xe02020, 0xff8080, 0x804000, 0xff8000, 0xffc080,
    0x808000, 0xf0d000, 0xffff80, 0x006000, 0x20b020, 0x90f090, 0x000080, 0x2060e0, 0x80c0ff, 0x600080, 0xc030c0, 0xffa0ff};
  int was = current, win = dialog("");
  if (win < 0) { return -1; }
  Widget *last = newest;
  intptr_t bg = button_bg, fg = button_fg;
  for (int i = 0; i < 24; ++i) {
    if (i % 6 == 0) { lug_row(); }
    lug_button_color(some[i], some[i]);
    lug_button(" ", 1, i + 1);
    if (i % 6 == 5) { lug_end(); }
  }
  button_bg = bg; button_fg = fg;
  char z[16];
  snprintf(z, sizeof(z), "%06lX", (long) (rgb & 0xffffff));
  Widget *code = lug_entry();
  lug_set_text(code, z, 6);
  lug_row();
  choose("Cancel", 30);
  choose("OK", 31);
  lug_end();
  intptr_t id = lug_show() ? answer(win) : 30, got = -1;
  if (id >= 1 && id <= 24) { got = some[id - 1]; }
  if (id == 31) {
    char *end;
    long v = strtol(code->text, &end, 16);
    if (end != code->text && !*end && v >= 0 && v <= 0xffffff) { got = v; }
  }
  over(win, was);
  newest = last;
  return got;
}
intptr_t lug_browse(const char *a, intptr_t n) {   // -1 when asked: a web address only
  char *url = text_of(a, n);
  int web = !strncmp(url, "https://", 8) || !strncmp(url, "http://", 7);
  const char *open_[] = {"termux-open-url", url, 0};
  if (web) { run_quietly(open_, 0); }
  free(url);
  return web ? -1 : 0;
}

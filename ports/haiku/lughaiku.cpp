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

// The window words of ports/posix/ui.fs written on the Interface Kit of Haiku, without
// IUP: the same lug_ functions as ports/iup/lugiup.c, so ui.fs does not know which
// library it uses. BApplication runs in its own thread (hey answers, the system can
// ask to quit); the windows run in theirs, so every access to a view locks the window,
// and a click only puts the number of its action in a queue that Forth reads.

#include <Alert.h>
#include <Box.h>
#include <Application.h>
#include <Bitmap.h>
#include <BitmapStream.h>
#include <Button.h>
#include <CheckBox.h>
#include <ColorControl.h>
#include <math.h>
#include <ControlLook.h>
#include <Cursor.h>
#include <GroupLayout.h>
#include <String.h>
#include <Entry.h>
#include <File.h>
#include <FilePanel.h>
#include <GroupView.h>
#include <SpaceLayoutItem.h>
#include <SplitView.h>
#include <LayoutBuilder.h>
#include <ListItem.h>
#include <ListView.h>
#include <Locker.h>
#include <MenuBar.h>
#include <MenuField.h>
#include <MenuItem.h>
#include <set>
#include <MessageFilter.h>
#include <MessageRunner.h>
#include <NodeInfo.h>
#include <OS.h>
#include <Path.h>
#include <OutlineListView.h>
#include <PopUpMenu.h>
#include <RadioButton.h>
#include <Roster.h>
#include <Screen.h>
#include <ScrollView.h>
#include <Slider.h>
#include <StatusBar.h>
#include <StringView.h>
#include <TabView.h>
#include <TextControl.h>
#include <ColumnListView.h>
#include <ColumnTypes.h>
#include <Spinner.h>
#include <TextView.h>
#include <TranslationUtils.h>
#include <TranslatorRoster.h>
#include <Window.h>

#include <stdlib.h>
#include <string.h>
#include <map>
#include <string>
#include <vector>

#include "../iup/pixels.h"
#include "../iup/forthcode.h"

#define CLOSE_ID (-1)   // the close box of the window
#define QUEUE 256
#define DEPTH 8
#define SIGNATURE "application/x-vnd.Lugforth"

enum { MSG_ACTION = 'lugA', MSG_CHANGE = 'lugC', MSG_TIMER = 'lugT', MSG_MOVE_BY = 'lugM', MSG_DOUBLE = 'lugD' };

// ---- The queue of events ----

typedef struct { long id, mouse, x, y; int win; } Event;   // win: the window it comes from
static Event queue[QUEUE], now;
static int head, tail;
static BLocker queue_lock("lug queue");
static sem_id events = -1, ready = -1;
static long key_id;
static int main_win = -1;   // the first window shown

static void push_event(int win, long id, long mouse, long x, long y) {
  queue_lock.Lock();
  int last = (tail + QUEUE - 1) % QUEUE;
  if (mouse == 7 && head != tail && queue[last].mouse == 7 && queue[last].id == id && queue[last].win == win) {
    queue[last].x = x;   // the mouse hovering: only where it is now matters
    queue[last].y = y;
    queue_lock.Unlock();
    return;
  }
  int next = (tail + 1) % QUEUE;
  if (next != head) {
    Event e = {id, mouse, x, y, win};
    queue[tail] = e;
    tail = next;
    release_sem(events);
  }
  queue_lock.Unlock();
}
static void push(int win, long id) { push_event(win, id, 0, 0, 0); }

// ---- The application ----

class LugApp : public BApplication {
public:
  LugApp() : BApplication(SIGNATURE) {}
  void ReadyToRun() { release_sem(ready); }
  bool QuitRequested() {   // Deskbar, hey, shutdown: as the close box of the first window
    push(main_win < 0 ? 0 : main_win, CLOSE_ID);
    return false;
  }
};

static int32 run_application(void *) {
  LugApp *app = new LugApp();
  app->Run();
  return 0;
}

static void start(void) {
  if (events < 0) { events = create_sem(0, "lug events"); }
  if (be_app) { return; }   // the SDL console (--gui) has one already
  ready = create_sem(0, "lug ready");
  resume_thread(spawn_thread(run_application, "lug application", B_NORMAL_PRIORITY, 0));
  acquire_sem(ready);
  delete_sem(ready);
}

// ---- The window and what it holds ----

static std::map<BView *, long> changes;   // widget -> action of ui-onchange
static std::map<BView *, long> doubles;   // widget -> action of ui-ondouble
static std::set<BMenuItem *> ticks;   // the lines of ui-check-item: their handles are not views

// A window knows its number, and what its thread needs without the globals of Forth:
// the actions of its keys and of the size of its canvas, the size asked for.
// inner: a window of the desktop (ui-area[), without the border of the system: its title
// bar, its grip and its frame are views of its own; it floats above the desktop only.
class LugWindow : public BWindow {
public:
  int win;
  long key_id, resize_id, wanted_width, wanted_height, keys_id;
  bool inner;
  BView *title_view, *frame_view;
  BPoint last_place;   // where it was: the desktop moves its windows by as much
  bool zoom;   // ui-zoom: the texts follow the size of the window
  float zoom_w, zoom_h;   // the size it was shown at
  std::map<BView *, float> base_size;   // the font size each view had at that size
  LugWindow(const char *title, int win, bool inner = false)
      : BWindow(BRect(100, 100, 300, 200), title,
                inner ? B_NO_BORDER_WINDOW_LOOK : B_TITLED_WINDOW_LOOK,
                inner ? B_FLOATING_SUBSET_WINDOW_FEEL : B_NORMAL_WINDOW_FEEL,
                B_AUTO_UPDATE_SIZE_LIMITS | B_ASYNCHRONOUS_CONTROLS),
        win(win), key_id(0), resize_id(0), wanted_width(0), wanted_height(0), keys_id(0),
        inner(inner), title_view(0), frame_view(0), last_place(100, 100), zoom(false), zoom_w(0), zoom_h(0) {}
  bool QuitRequested() {
    push(win, CLOSE_ID);
    return false;
  }
  void MessageReceived(BMessage *message);
  void FrameMoved(BPoint where);
  void FrameResized(float width, float height);
};

static int win_of(BView *view) {
  LugWindow *w = view ? dynamic_cast<LugWindow *>(view->Window()) : 0;
  return w ? w->win : 0;
}

static void changed(BView *view) {
  std::map<BView *, long>::iterator found = changes.find(view);
  if (found != changes.end()) { push(win_of(view), found->second); }
}

void LugWindow::MessageReceived(BMessage *message) {
    int32 id;
    void *view;
    switch (message->what) {
      case MSG_ACTION:
      case MSG_TIMER: {
        void *tick;   // a line of ui-check-item: ticked or unticked, then its action
        if (message->FindPointer("tick", &tick) == B_OK && ticks.count((BMenuItem *) tick)) {
          BMenuItem *item = (BMenuItem *) tick;
          item->SetMarked(!item->IsMarked());
        }
        if (message->FindInt32("id", &id) == B_OK) { push(win, id); }
        break;
      }
      case MSG_CHANGE:
        if (message->FindPointer("view", &view) == B_OK) { changed((BView *) view); }
        break;
      case MSG_DOUBLE:   // a double click on a line of a list
        if (message->FindPointer("view", &view) == B_OK) {
          std::map<BView *, long>::iterator found = doubles.find((BView *) view);
          if (found != doubles.end()) { push(win, found->second); }
        }
        break;
      case MSG_MOVE_BY: {   // the desktop moved: its windows with it
        BPoint by;
        if (message->FindPoint("by", &by) == B_OK) { MoveBy(by.x, by.y); }
        break;
      }
      default:
        BWindow::MessageReceived(message);
    }
}

// the keys as IUP gives them (ports/iup/lugiup.c): the arrows, Home, End, the pages and
// Delete from $FF50, Ctrl with a letter or-ed with $20000000, Shift with the others $10000000
static long iup_code(long code, int32 modifiers) {
  long shift = modifiers & B_SHIFT_KEY ? 0x10000000 : 0;
  if ((modifiers & B_CONTROL_KEY) && code >= 1 && code <= 26) { return 0x20000000 | ('@' + code); }
  switch (code) {
    case B_LEFT_ARROW: return 0xff51 | shift;
    case B_UP_ARROW: return 0xff52 | shift;
    case B_RIGHT_ARROW: return 0xff53 | shift;
    case B_DOWN_ARROW: return 0xff54 | shift;
    case B_HOME: return 0xff50 | shift;
    case B_END: return 0xff57 | shift;
    case B_PAGE_UP: return 0xff55 | shift;
    case B_PAGE_DOWN: return 0xff56 | shift;
    case B_DELETE: return 0xffff | shift;
    case B_ENTER: return 13;
  }
  return code;
}

static filter_result key_filter(BMessage *message, BHandler **, BMessageFilter *filter) {
  const char *bytes;
  LugWindow *w = dynamic_cast<LugWindow *>(filter->Looper());
  if (!w || (!w->key_id && !w->keys_id) || message->FindString("bytes", &bytes) != B_OK || !bytes[0]) {
    return B_DISPATCH_MESSAGE;
  }
  const unsigned char *b = (const unsigned char *) bytes;
  long code = b[0];
  int32 modifiers = 0;
  message->FindInt32("modifiers", &modifiers);
  if (code >= 0xe0) { code = ((code & 15) << 12) | ((b[1] & 63) << 6) | (b[2] & 63); }
  else if (code >= 0xc0) { code = ((code & 31) << 6) | (b[1] & 63); }
  code = iup_code(code, modifiers);
  if (w->keys_id) {   // ui-onkeys: down (not repeated) and up
    int32 repeat = 0;
    message->FindInt32("be:key_repeat", &repeat);
    if (message->what == B_KEY_UP) { push_event(w->win, w->keys_id, 5, code, 0); }
    else if (!repeat) { push_event(w->win, w->keys_id, 4, code, 0); }
  }
  if (message->what == B_KEY_DOWN && w->key_id
      && (code >= 32 || code == 13 || code == 27 || code == 9 || code == 8)) {
    push_event(w->win, w->key_id, 0, code, 0);
  }
  return B_DISPATCH_MESSAGE;
}

// A text area that says when the user changes it. For ui-code it is also in colours
// (ports/iup/forthcode.h), beside the list of the words defined with `:`.
class LugWords;
class LugText : public BTextView {
public:
  BView *owner;   // the handle
  bool quiet;
  LugWords *words;   // ui-code: the list of the names, 0 for a plain text area
  BView *side;   // ui-code: the label and the list (ui-visible! on the box hides only these)
  std::vector<int32> names;   // start and end of each name, in bytes
  std::string listed;   // the names in the list, one per line
  LugText() : BTextView("textarea"), owner(0), quiet(false), words(0), side(0) {}
  void Colour();
protected:
  void InsertText(const char *text, int32 length, int32 offset, const text_run_array *runs) {
    BTextView::InsertText(text, length, offset, runs);
    Colour();
    if (!quiet) { changed(owner); }
  }
  void DeleteText(int32 from, int32 to) {
    BTextView::DeleteText(from, to);
    Colour();
    if (!quiet) { changed(owner); }
  }
};

// a click on a name selects it in the text and shows it
class LugWords : public BListView {
public:
  LugText *text;
  LugWords(LugText *t) : BListView("codewords"), text(t) {}
  void SelectionChanged() {
    int32 i = CurrentSelection();
    if (i < 0 || 2 * i + 1 >= (int32) text->names.size()) { return; }
    text->Select(text->names[2 * i], text->names[2 * i + 1]);
    text->ScrollToSelection();
    text->MakeFocus(true);
  }
};

static int code_theme;       // ui-code-theme!
static int code_size = 10;   // ui-code-size!, in points as IUP gives them

static rgb_color code_rgb(int kind) {
  const unsigned char *c = CODE_THEMES[code_theme][kind];
  return make_color(c[0], c[1], c[2], 255);
}
static BFont code_face(void) {   // the fixed font at the size asked (a 10 of IUP is a 12 of Haiku)
  BFont font(be_fixed_font);
  font.SetSize(floorf(code_size * be_plain_font->Size() / 10 + 0.5f));
  return font;
}

// a name of the list of words, in the colours of the scheme
class WordItem : public BStringItem {
public:
  WordItem(const char *name) : BStringItem(name) {}
  void DrawItem(BView *view, BRect frame, bool) {
    view->SetHighColor(code_rgb(IsSelected() ? 8 : 0));   // selected: the colours swapped
    view->FillRect(frame);
    view->SetHighColor(code_rgb(IsSelected() ? 0 : 8));
    view->SetLowColor(code_rgb(IsSelected() ? 8 : 0));
    view->DrawString(Text(), BPoint(frame.left + be_control_look->DefaultLabelSpacing(),
                                    frame.top + BaselineOffset()));
  }
};

struct Colouring { LugText *text; std::string names; };

static void colour_piece(void *ctx, int start, int end, int kind) {
  Colouring *c = (Colouring *) ctx;
  BFont font = code_face();
  uint16 face = 0;
  if (fc_bold(kind)) { face |= B_BOLD_FACE; }
  if (fc_italic(kind)) { face |= B_ITALIC_FACE; }
  if (fc_underline(kind)) { face |= B_UNDERSCORE_FACE; }
  font.SetFace(face ? face : (uint16) B_REGULAR_FACE);
  rgb_color colour = code_rgb(kind);
  c->text->SetFontAndColor(start, end, &font, B_FONT_ALL, &colour);
  if (kind != FC_DEFINED) { return; }
  c->text->names.push_back(start);
  c->text->names.push_back(end);
  c->names.append(c->text->Text() + start, end - start);
  c->names += '\n';
}

void LugText::Colour() {
  if (!words) { return; }
  BFont plain = code_face();
  rgb_color ink = code_rgb(8), paper = code_rgb(0);
  SetViewColor(paper);
  SetLowColor(paper);
  words->SetViewColor(paper);
  words->SetLowColor(paper);
  SetFontAndColor(0, TextLength(), &plain, B_FONT_ALL, &ink);
  SetFontAndColor(&plain, B_FONT_ALL, &ink);   // what is typed next, and into an empty box
  Invalidate();
  words->Invalidate();
  Colouring c = {this, ""};
  names.clear();
  forth_pieces(Text(), TextLength(), colour_piece, &c);
  if (c.names == listed) { return; }   // the list, when the names changed
  listed = c.names;
  while (words->CountItems()) { delete words->RemoveItem((int32) 0); }
  size_t at = 0;
  while (at < listed.size()) {
    size_t line = listed.find('\n', at);
    words->AddItem(new WordItem(listed.substr(at, line - at).c_str()));
    at = line + 1;
  }
}

class LugCanvas;

static LugWindow *window;
static BMenuBar *bar;
static BView *boxes[DEPTH], *last;
static BMenu *menus[DEPTH];
static int box_top, menu_top;
static bool shown, maximized;
static LugCanvas *canvas;
static BBitmap *bitmap;
static long canvas_id;
// not 0: the canvas follows the size of the window. The size asked for is written by
// the thread of the window; the pixels change in the thread of Forth, in lug_wait.
static long resize_id;
static void ask_size(LugWindow *w, long width, long height);
#define TIMERS 16
static BMessageRunner *timers[TIMERS];
static long timer_ids[TIMERS];
static int timer_win[TIMERS];
static std::map<BView *, BTextView *> areas;   // scroll view -> its text
static std::map<BView *, BListView *> lists;

// ---- Several windows. The state of the window being built, or whose action runs, is in
// the globals above and those of pixels.h; the others keep theirs here, swapped by
// use_window (as ports/iup/lugiup.c). A window is a number from 0. ----
#define WINDOWS 16
typedef struct {
  LugWindow *window;
  BMenuBar *bar;
  BView *boxes[DEPTH], *last;
  BMenu *menus[DEPTH];
  int box_top, menu_top, width, height, dirty;
  bool shown, maximized;
  LugCanvas *canvas;
  BBitmap *bitmap;
  long canvas_id, resize_id, key_id;
  unsigned char *pixels, *kept;
} Window;
static Window windows[WINDOWS];
static int used[WINDOWS];
static int current;

static void save_window(void) {
  Window *w = &windows[current];
  w->window = window; w->bar = bar; w->last = last; w->canvas = canvas; w->bitmap = bitmap;
  memcpy(w->boxes, boxes, sizeof(boxes));
  memcpy(w->menus, menus, sizeof(menus));
  w->box_top = box_top; w->menu_top = menu_top; w->shown = shown; w->maximized = maximized;
  w->width = width; w->height = height; w->dirty = dirty; w->pixels = pixels; w->kept = kept;
  w->canvas_id = canvas_id; w->resize_id = resize_id; w->key_id = key_id;
}

static void load_window(int i) {
  Window *w = &windows[i];
  window = w->window; bar = w->bar; last = w->last; canvas = w->canvas; bitmap = w->bitmap;
  memcpy(boxes, w->boxes, sizeof(boxes));
  memcpy(menus, w->menus, sizeof(menus));
  box_top = w->box_top; menu_top = w->menu_top; shown = w->shown; maximized = w->maximized;
  width = w->width; height = w->height; dirty = w->dirty; pixels = w->pixels; kept = w->kept;
  canvas_id = w->canvas_id; resize_id = w->resize_id; key_id = w->key_id;
  current = i;
}

static void use_window(int i) {
  if (i == current || i < 0 || i >= WINDOWS) { return; }
  save_window();
  load_window(i);
}

class LugCanvas : public BView {
public:
  bool held;
  long hover_id;
  BBitmap *shown_bitmap;   // set by the thread of Forth, the window locked
  long id;
  LugCanvas(float w, float h, long id)
      : BView("canvas", B_WILL_DRAW), held(false), hover_id(0), shown_bitmap(0), id(id) {
    SetExplicitMinSize(BSize(w - 1, h - 1));
    SetExplicitMaxSize(BSize(w - 1, h - 1));
    SetViewColor(B_TRANSPARENT_COLOR);
  }
  void FrameResized(float w, float h) {
    LugWindow *owner = dynamic_cast<LugWindow *>(Window());
    if (owner && owner->resize_id) { ask_size(owner, (long) w + 1, (long) h + 1); }
  }
  void Draw(BRect) {
    if (shown_bitmap) { DrawBitmap(shown_bitmap, BPoint(0, 0)); }
  }
  void at(BPoint where, long kind) {
    push_event(win_of(this), id, kind, (long) where.x, (long) where.y);
  }
  void MouseDown(BPoint where) {
    int32 buttons = B_PRIMARY_MOUSE_BUTTON;
    if (Window()->CurrentMessage()) { Window()->CurrentMessage()->FindInt32("buttons", &buttons); }
    if (!(buttons & B_PRIMARY_MOUSE_BUTTON)) { return; }
    held = true;
    SetMouseEventMask(B_POINTER_EVENTS, B_LOCK_WINDOW_FOCUS);
    at(where, 1);
  }
  void MouseMoved(BPoint where, uint32 transit, const BMessage *) {
    if (held) { at(where, 2); }
    else if (hover_id && transit != B_EXITED_VIEW && transit != B_OUTSIDE_VIEW) {
      push_event(win_of(this), hover_id, 7, (long) where.x, (long) where.y);
    }
  }
  void MouseUp(BPoint where) {
    if (held) {
      held = false;
      at(where, 3);
    }
  }
};

static std::string text_of(const char *a, long n) { return std::string(a, n < 0 ? 0 : n); }

struct Locked {   // the window of the view (or the current one), while the thread of Forth touches it
  BWindow *locked;
  bool held;
  Locked(BView *view = 0) : locked(view && view->Window() ? view->Window() : window),
                            held(locked && locked->Lock()) {}
  ~Locked() { if (held) { locked->Unlock(); } }
};

static BMessage *action(long id) {
  BMessage *m = new BMessage(MSG_ACTION);
  m->AddInt32("id", id);
  return m;
}
static BMessage *double_click(BView *view) {
  BMessage *m = new BMessage(MSG_DOUBLE);
  m->AddPointer("view", view);
  return m;
}
static BMessage *change(BView *view) {
  BMessage *m = new BMessage(MSG_CHANGE);
  m->AddPointer("view", view);
  return m;
}

// ---- A desktop: an area of the window host_win; the windows made after it are inner
// windows kept on it. Their threads read its place on the screen here. ----
static BLocker area_lock("lug area");
static BRect area_rect;   // the area on the screen
static BView *area_view;
static int host_win = -1;
static LugWindow *inner_windows[16];   // by number, for the thread of the desktop
static rgb_color area_colour = {42, 80, 112, 255};
static long title_rgb = -1;   // the title bars of the windows of the desktop, -1: the system's

static void area_measure(void) {   // the window of the area locked
  if (!area_view || !area_view->Window()) { return; }
  BRect r = area_view->ConvertToScreen(area_view->Bounds());
  area_lock.Lock();
  area_rect = r;
  area_lock.Unlock();
}
static BRect area_now(void) {
  area_lock.Lock();
  BRect r = area_rect;
  area_lock.Unlock();
  return r;
}

void LugWindow::FrameMoved(BPoint where) {
  BPoint by = where - last_place;
  last_place = where;
  if (inner || win != host_win) { return; }
  area_measure();
  area_lock.Lock();
  for (int i = 0; i < 16; ++i) {
    if (inner_windows[i]) {
      BMessage m(MSG_MOVE_BY);
      m.AddPoint("by", by);
      BMessenger(inner_windows[i]).SendMessage(&m);
    }
  }
  area_lock.Unlock();
}
// ui-zoom, as lugiup.c: the fonts are those of the first size times the smaller of the two
// ratios of the window to that size, kept a bit lower so that the new natural size fits (the
// window could not be made smaller again otherwise); never smaller than at first
static void zoom_views(LugWindow *window, BView *view, float scale) {
  for (int32 i = 0; BView *child = view->ChildAt(i); ++i) {
    if (dynamic_cast<BMenuBar *>(child)) { continue; }
    BFont font;
    child->GetFont(&font);
    if (!window->base_size.count(child)) { window->base_size[child] = font.Size(); }
    float base = window->base_size[child], size = floorf(base * scale + 0.5f);
    if (size != font.Size()) {
      child->SetFontSize(size);
      if (BListView *list = dynamic_cast<BListView *>(child)) {
        BFont bigger;
        list->GetFont(&bigger);
        for (int32 k = 0; k < list->CountItems(); ++k) { list->ItemAt(k)->Update(list, &bigger); }
      }
      child->InvalidateLayout();
      child->Invalidate();
    }
    zoom_views(window, child, scale);
  }
}

void LugWindow::FrameResized(float width, float height) {
  if (zoom && zoom_w > 0 && zoom_h > 0) {
    float x = width / zoom_w, y = height / zoom_h, scale = (x < y ? x : y) * 0.95f;
    if (scale < 1) { scale = 1; }
    for (int32 i = 0; BView *child = ChildAt(i); ++i) { zoom_views(this, child, scale); }
  }
  if (!inner && win == host_win) { area_measure(); }
}

class AreaView : public BView {
public:
  AreaView() : BView("area", B_WILL_DRAW | B_FRAME_EVENTS) {
    SetViewColor(area_colour);
    SetExplicitMinSize(BSize(640, 420));
    SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNLIMITED));
    SetExplicitAlignment(BAlignment(B_ALIGN_USE_FULL_WIDTH, B_ALIGN_USE_FULL_HEIGHT));
  }
  void FrameResized(float, float) { area_measure(); }
  void FrameMoved(BPoint) { area_measure(); }
};

static BBitmap *bitmap_of(const unsigned char *rgba, long w, long h) {   // RGBA to BGRA
  BBitmap *picture = new BBitmap(BRect(0, 0, w - 1, h - 1), B_RGBA32);
  for (long y = 0; y < h; ++y) {
    uint8 *to = (uint8 *) picture->Bits() + y * picture->BytesPerRow();
    for (long x = 0; x < w; ++x, rgba += 4, to += 4) {
      to[0] = rgba[2];
      to[1] = rgba[1];
      to[2] = rgba[0];
      to[3] = rgba[3];
    }
  }
  return picture;
}

// an icon of the desktop: its picture above its name, lit under the mouse; a click runs it
class IconView : public BView {
public:
  BBitmap *picture;
  BString label;
  long id;
  bool over, held, moved;
  BPoint grab, start;   // a drag of more than 4 pixels moves it instead (kind 6, its new place)
  IconView(BBitmap *picture, const char *label, long id)
      : BView("icon", B_WILL_DRAW), picture(picture), label(label), id(id), over(false),
        held(false), moved(false) {
    SetViewColor(area_colour);
    font_height fh;
    be_plain_font->GetHeight(&fh);
    float w = picture->Bounds().Width() + 1, tw = be_plain_font->StringWidth(label);
    ResizeTo((w > tw ? w : tw) + 12, picture->Bounds().Height() + 1 + fh.ascent + fh.descent + 12);
  }
  ~IconView() { delete picture; }
  void Draw(BRect) {
    BRect b = Bounds();
    SetDrawingMode(B_OP_ALPHA);
    if (over) {
      SetHighColor(255, 255, 255, 70);
      FillRoundRect(b, 5, 5);
    }
    float pw = picture->Bounds().Width() + 1;
    DrawBitmap(picture, BPoint((b.Width() + 1 - pw) / 2, 4));
    SetDrawingMode(B_OP_OVER);
    SetHighColor(255, 255, 255);
    font_height fh;
    GetFontHeight(&fh);
    DrawString(label.String(), BPoint((b.Width() + 1 - StringWidth(label.String())) / 2,
                                      picture->Bounds().Height() + 1 + 6 + fh.ascent));
  }
  void MouseMoved(BPoint where, uint32 transit, const BMessage *) {
    if (held) {
      BPoint p = ConvertToScreen(where);
      if (!moved && fabs(p.x - grab.x) + fabs(p.y - grab.y) < 5) { return; }
      moved = true;
      BPoint at = start + (p - grab);
      BView *area = Parent();
      if (area) {
        float right = area->Bounds().right - Bounds().Width(), bottom = area->Bounds().bottom - Bounds().Height();
        if (at.x > right) { at.x = right; }
        if (at.y > bottom) { at.y = bottom; }
      }
      if (at.x < 0) { at.x = 0; }
      if (at.y < 0) { at.y = 0; }
      MoveTo(at);
      return;
    }
    bool now = transit == B_ENTERED_VIEW || transit == B_INSIDE_VIEW;
    if (now != over) { over = now; Invalidate(); }
  }
  void MouseDown(BPoint where) {
    held = true;
    moved = false;
    grab = ConvertToScreen(where);
    start = Frame().LeftTop();
    SetMouseEventMask(B_POINTER_EVENTS, B_LOCK_WINDOW_FOCUS);
  }
  void MouseUp(BPoint) {
    if (!held) { return; }
    held = false;
    if (moved) { push_event(win_of(this), id, 6, (long) Frame().left, (long) Frame().top); }
    else { push(win_of(this), id); }
  }
};

// A button that can take colours of its own ($rrggbb; bg < 0: those of the system).
// BButton draws with the colours of the system, so the face and the letters are drawn here.
class ColourButton : public BButton {
public:
  long bg, fg;
  ColourButton(const char *label, BMessage *message, long bg, long fg)
      : BButton("button", label, message), bg(bg), fg(fg) {}
  static rgb_color rgb(long c) { return make_color(c >> 16 & 255, c >> 8 & 255, c & 255, 255); }
  void Draw(BRect update) {
    if (bg < 0) { BButton::Draw(update); return; }
    BRect rect = Bounds();
    rgb_color around = ui_color(B_PANEL_BACKGROUND_COLOR);
    rgb_color base = rgb(bg);
    uint32 flags = be_control_look->Flags(this);
    be_control_look->DrawButtonFrame(this, rect, update, base, around, flags);
    be_control_look->DrawButtonBackground(this, rect, update, base, flags);
    // no letters asked: black or white, whichever shows on this ground
    bool light = 3 * (bg >> 16 & 255) + 6 * (bg >> 8 & 255) + (bg & 255) > 1400;
    rgb_color ink = fg >= 0 ? rgb(fg) : light ? make_color(0, 0, 0, 255) : make_color(255, 255, 255, 255);
    if (!IsEnabled()) { ink = mix_color(ink, base, 128); }
    font_height height;
    GetFontHeight(&height);
    SetHighColor(ink);
    SetDrawingMode(B_OP_OVER);
    DrawString(Label(), BPoint((Bounds().Width() - StringWidth(Label())) / 2,
                               (Bounds().Height() + height.ascent - height.descent) / 2));
    SetDrawingMode(B_OP_COPY);
  }
};

// a picture button that opens its menu below it
class MenuButton : public BButton {
public:
  BPopUpMenu *popup;
  MenuButton(BPopUpMenu *popup) : BButton("menu", "", 0), popup(popup) {}
  ~MenuButton() { delete popup; }
  void MouseDown(BPoint) { popup->Go(ConvertToScreen(BPoint(0, Bounds().bottom + 1)), true, false, true); }
};

// the title bar of an inner window: it moves the window (kept on the desktop); its
// buttons hide it (the task bar brings it back), fill the desktop, close it
class TitleView : public BView {
public:
  BString title;
  bool dragging, big;
  BPoint grab;
  BRect before;
  TitleView(const char *title)
      : BView("title", B_WILL_DRAW | B_FULL_UPDATE_ON_RESIZE), title(title), dragging(false), big(false) {
    SetViewColor(B_TRANSPARENT_COLOR);
    SetExplicitMinSize(BSize(140, 22));
    SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, 22));
  }
  void Draw(BRect) {
    BRect b = Bounds();
    if (title_rgb >= 0) {   // the colour chosen; paler when the window is not the active one
      int r = title_rgb >> 16 & 255, g = title_rgb >> 8 & 255, bl = title_rgb & 255;
      rgb_color back = make_color(r, g, bl, 255);
      if (!Window()->IsActive()) { back = tint_color(back, B_LIGHTEN_1_TINT); }
      SetHighColor(back);
      FillRect(b);
      bool dark = back.red * 299 + back.green * 587 + back.blue * 114 < 140000;
      SetHighColor(dark ? make_color(255, 255, 255, 255) : make_color(0, 0, 0, 255));
    } else {
      SetHighUIColor(Window()->IsActive() ? B_WINDOW_TAB_COLOR : B_WINDOW_INACTIVE_TAB_COLOR);
      FillRect(b);
      SetHighUIColor(Window()->IsActive() ? B_WINDOW_TEXT_COLOR : B_WINDOW_INACTIVE_TEXT_COLOR);
    }
    SetFont(be_bold_font);
    DrawString(title.String(), BPoint(8, b.bottom - 6));
    SetFont(be_plain_font);
    const char *marks[3] = {"\xe2\x80\x93", "\xe2\x96\xa1", "\xc3\x97"};
    for (int i = 0; i < 3; ++i) { DrawString(marks[i], BPoint(b.right - 66 + 22 * i + 7, b.bottom - 6)); }
  }
  void WindowActivated(bool) { Invalidate(); }
  void toggle_big(void) {
    BRect a = area_now();
    if (!a.IsValid()) { return; }
    if (!big) {
      before = Window()->Frame();
      Window()->MoveTo(a.LeftTop());
      Window()->ResizeTo(a.Width(), a.Height());
    } else {
      Window()->MoveTo(before.LeftTop());
      Window()->ResizeTo(before.Width(), before.Height());
    }
    big = !big;
  }
  void MouseDown(BPoint where) {
    LugWindow *w = (LugWindow *) Window();
    float right = Bounds().right;
    if (where.x > right - 66) {
      int k = (int) ((where.x - (right - 66)) / 22);
      if (k == 0) { w->Hide(); }
      else if (k == 1) { toggle_big(); }
      else { push(w->win, CLOSE_ID); }
      return;
    }
    int32 clicks = 1;
    if (w->CurrentMessage()) { w->CurrentMessage()->FindInt32("clicks", &clicks); }
    if (clicks == 2) { toggle_big(); return; }
    if (big) { return; }
    dragging = true;
    grab = ConvertToScreen(where) - w->Frame().LeftTop();
    SetMouseEventMask(B_POINTER_EVENTS, B_LOCK_WINDOW_FOCUS);
  }
  void MouseMoved(BPoint where, uint32, const BMessage *) {
    if (!dragging) { return; }
    BPoint at = ConvertToScreen(where) - grab;
    BRect a = area_now();
    if (a.IsValid()) {   // its title stays on the desktop
      if (at.x > a.right - 60) { at.x = a.right - 60; }
      if (at.y > a.bottom - 24) { at.y = a.bottom - 24; }
      if (at.x < a.left) { at.x = a.left; }
      if (at.y < a.top) { at.y = a.top; }
    }
    Window()->MoveTo(at);
  }
  void MouseUp(BPoint) { dragging = false; }
};

class GripView : public BView {   // the corner that sizes an inner window
public:
  bool held;
  BPoint grab;
  BRect start;
  GripView() : BView("grip", B_WILL_DRAW), held(false) {
    SetViewUIColor(B_PANEL_BACKGROUND_COLOR);
    SetExplicitMinSize(BSize(13, 13));
    SetExplicitMaxSize(BSize(13, 13));
  }
  void Draw(BRect) {
    SetHighUIColor(B_PANEL_TEXT_COLOR);
    for (int i = 0; i < 4; ++i) { StrokeLine(BPoint(12 - 3 * i, 12), BPoint(12, 12 - 3 * i)); }
  }
  void MouseDown(BPoint where) {
    held = true;
    grab = ConvertToScreen(where);
    start = Window()->Frame();
    SetMouseEventMask(B_POINTER_EVENTS, B_LOCK_WINDOW_FOCUS);
  }
  void MouseMoved(BPoint where, uint32, const BMessage *) {
    if (!held) { return; }
    BPoint p = ConvertToScreen(where);
    float w = start.Width() + p.x - grab.x, h = start.Height() + p.y - grab.y;
    BRect a = area_now();
    if (a.IsValid()) {
      if (start.left + w > a.right) { w = a.right - start.left; }
      if (start.top + h > a.bottom) { h = a.bottom - start.top; }
    }
    Window()->ResizeTo(w < 120 ? 120 : w, h < 80 ? 80 : h);
  }
  void MouseUp(BPoint) { held = false; }
};

class FrameView : public BView {   // a line around an inner window
public:
  FrameView() : BView("frame", B_WILL_DRAW | B_FULL_UPDATE_ON_RESIZE, new BGroupLayout(B_VERTICAL, 0)) {
    SetViewUIColor(B_PANEL_BACKGROUND_COLOR);
    ((BGroupLayout *) GetLayout())->SetInsets(1, 1, 1, 1);
  }
  void Draw(BRect) {
    SetHighUIColor(B_PANEL_BACKGROUND_COLOR, B_DARKEN_3_TINT);
    StrokeRect(Bounds());
  }
};

static void show_pixels(void) {   // RGBA to the BGRA of the bitmap
  if (!bitmap || !canvas) { return; }
  Locked locked;
  uint8 *to = (uint8 *) bitmap->Bits();
  int32 stride = bitmap->BytesPerRow();
  for (int y = 0; y < height; ++y) {
    const unsigned char *from = pixels + 4 * y * width;
    uint8 *line = to + y * stride;
    for (int x = 0; x < width; ++x, from += 4, line += 4) {
      line[0] = from[2];
      line[1] = from[1];
      line[2] = from[0];
      line[3] = from[3];
    }
  }
  canvas->Invalidate();
  dirty = 0;
}

static void ask_size(LugWindow *w, long width, long height) {   // one event is enough for many sizes
  queue_lock.Lock();
  w->wanted_width = width;
  w->wanted_height = height;
  bool waiting = false;
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].win == w->win && queue[i].id == w->resize_id && !queue[i].mouse) { waiting = true; }
  }
  queue_lock.Unlock();
  if (!waiting) { push(w->win, w->resize_id); }
}

extern "C" {

#include "../iup/canvas.h"

// a web address in the browser of the system, -1 when asked: nothing else is opened
long lug_browse(const char *a, long n) {
  std::string url = text_of(a, n);
  if (url.rfind("https://", 0) != 0 && url.rfind("http://", 0) != 0) { return 0; }
  char *argv[] = {(char *) url.c_str()};
  status_t s = be_roster->Launch("application/x-vnd.Be.URL.https", 1, argv);
  return s == B_OK || s == B_ALREADY_RUNNING ? -1 : 0;
}

// the mouse over the canvas with no button held, and the pointer shown there
void lug_on_hover(long id) {
  if (!canvas) { return; }
  Locked locked;
  if (locked.held) { canvas->hover_id = id; }
}
void lug_hand(long hand) {
  if (!canvas) { return; }
  Locked locked;
  if (!locked.held) { return; }
  BCursor cursor(hand ? B_CURSOR_ID_FOLLOW_LINK : B_CURSOR_ID_SYSTEM_DEFAULT);
  canvas->SetViewCursor(&cursor);
}

static void take_size(void) {   // new pixels, and a new bitmap to show them
  if (!window) { return; }
  queue_lock.Lock();
  long w = window->wanted_width, h = window->wanted_height;
  queue_lock.Unlock();
  {
    Locked locked;
    if (!resize_pixels(w, h)) { return; }
    delete bitmap;
    bitmap = new BBitmap(BRect(0, 0, width - 1, height - 1), B_RGBA32);
    canvas->shown_bitmap = bitmap;
  }
  show_pixels();
}

void lug_on_resize(long id) {
  if (!canvas) { return; }
  Locked locked;
  resize_id = id;
  window->resize_id = id;
  canvas->SetFlags(canvas->Flags() | B_FRAME_EVENTS | B_FULL_UPDATE_ON_RESIZE);
  canvas->SetExplicitPreferredSize(BSize(width - 1, height - 1));
  canvas->SetExplicitMinSize(BSize((width < 160 ? width : 160) - 1,
                                   (height < 160 ? height : 160) - 1));
  canvas->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNLIMITED));
  canvas->SetExplicitAlignment(BAlignment(B_ALIGN_USE_FULL_WIDTH, B_ALIGN_USE_FULL_HEIGHT));
}

void lug_test_resize(long w, long h) {   // at once, as the other libraries
  if (!canvas || !resize_id) { return; }
  ask_size(window, w, h);
  take_size();
}

static void forget_window(void) {   // the current one, shown or not
  if (current == host_win) {   // the inner windows go with the desktop
    int was = current;
    for (int i = 0; i < WINDOWS; ++i) {
      if (i != was && used[i] && windows[i].window && windows[i].window->inner) { use_window(i); forget_window(); }
    }
    use_window(was);
    area_view = 0;
    host_win = -1;
    area_lock.Lock();
    area_rect = BRect();
    area_lock.Unlock();
  }
  if (window && window->inner) {
    area_lock.Lock();
    inner_windows[current] = 0;
    area_lock.Unlock();
  }
  for (int i = 0; i < TIMERS; ++i) {
    if (timers[i] && timer_win[i] == current) { delete timers[i]; timers[i] = 0; }
  }
  if (window && window->Lock()) {
    for (std::map<BView *, long>::iterator i = changes.begin(); i != changes.end();) {
      if (i->first->Window() == window) { changes.erase(i++); } else { ++i; }
    }
    for (std::map<BView *, long>::iterator i = doubles.begin(); i != doubles.end();) {
      if (i->first->Window() == window) { doubles.erase(i++); } else { ++i; }
    }
    for (std::map<BView *, BTextView *>::iterator i = areas.begin(); i != areas.end();) {
      if (i->first->Window() == window) { areas.erase(i++); } else { ++i; }
    }
    for (std::map<BView *, BListView *>::iterator i = lists.begin(); i != lists.end();) {
      if (i->first->Window() == window) { lists.erase(i++); } else { ++i; }
    }
    window->Quit();
  }
  delete bitmap;
  free(pixels);
  free(kept);
  window = 0;
  bar = 0;
  canvas = 0;
  bitmap = 0;
  last = 0;
  pixels = kept = 0;
  width = height = dirty = 0;
  resize_id = canvas_id = key_id = 0;
  box_top = menu_top = 0;
  shown = maximized = false;
  if (events >= 0) {   // its events still queued are dropped
    queue_lock.Lock();
    int kept_events = head;
    for (int i = head; i != tail; i = (i + 1) % QUEUE) {
      if (queue[i].win != current) { queue[kept_events] = queue[i]; kept_events = (kept_events + 1) % QUEUE; }
    }
    tail = kept_events;
    queue_lock.Unlock();
  }
  used[current] = 0;
  if (main_win == current) { main_win = -1; }
}

void lug_close(long win) {   // forgets that window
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
  if (events >= 0) {
    queue_lock.Lock();
    head = tail = 0;
    while (acquire_sem_etc(events, 1, B_RELATIVE_TIMEOUT, 0) == B_OK) {}
    queue_lock.Unlock();
  }
}

long lug_this(void) { return current; }   // the window being built, or whose action runs
void lug_use(long win) { if (win >= 0 && win < WINDOWS && used[win]) { use_window((int) win); } }

long lug_window(const char *a, long n) {   // a new window, 0 when there are too many
  start();
  int slot = -1;
  for (int i = 0; i < WINDOWS && slot < 0; ++i) { if (!used[i]) { slot = i; } }
  if (slot < 0) { return 0; }
  use_window(slot);
  current = slot;
  used[slot] = 1;
  bool inside = area_view && host_win >= 0 && used[host_win] && windows[host_win].window;
  window = new LugWindow(text_of(a, n).c_str(), slot, inside);
  window->AddCommonFilter(new BMessageFilter(B_KEY_DOWN, key_filter));
  window->AddCommonFilter(new BMessageFilter(B_KEY_UP, key_filter));
  BGroupView *column = new BGroupView(B_VERTICAL, B_USE_SMALL_SPACING);
  column->GroupLayout()->SetInsets(B_USE_WINDOW_SPACING);
  boxes[0] = column;
  if (inside) {   // its title bar, the column, its grip, in a frame; above the desktop only
    FrameView *frame = new FrameView();
    TitleView *title = new TitleView(text_of(a, n).c_str());
    BGroupView *bottom = new BGroupView(B_HORIZONTAL, 0);
    bottom->GroupLayout()->AddItem(BSpaceLayoutItem::CreateGlue());
    bottom->GroupLayout()->AddView(new GripView());
    BGroupLayout *layout = (BGroupLayout *) frame->GetLayout();
    layout->AddView(title);
    layout->AddView(column);
    layout->AddView(bottom);
    BLayoutBuilder::Group<>(window, B_VERTICAL, 0).Add(frame);
    window->title_view = title;
    window->frame_view = frame;
    window->Lock();
    window->AddToSubset(windows[host_win].window);
    window->Unlock();
    area_lock.Lock();
    inner_windows[slot] = window;
    area_lock.Unlock();
  } else {
    BLayoutBuilder::Group<>(window, B_VERTICAL, 0).Add(column);
  }
  return -1;
}

static void need_window(void) {
  if (!window) { lug_window("Lugforth", 8); }
}

static BView *left(BView *view) {   // as the other libraries: not centered, not stretched
  view->SetExplicitAlignment(BAlignment(B_ALIGN_LEFT, B_ALIGN_VERTICAL_CENTER));
  return view;
}

static long add(BView *view) {   // at the end of the row or column being filled
  need_window();
  Locked locked;
  if (boxes[box_top] == area_view) { area_view->AddChild(view); }   // placed by lug_move
  else { boxes[box_top]->GetLayout()->AddView(view); }
  last = view;
  return (long) view;
}

void lug_label(const char *a, long n) {
  BStringView *view = new BStringView("label", text_of(a, n).c_str());
  view->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNSET));
  add(view);
}

void lug_right(BView *view) {   // the text of a label on the right
  BStringView *label = dynamic_cast<BStringView *>(view);
  if (!label) { return; }
  Locked locked(view);
  label->SetAlignment(B_ALIGN_RIGHT);
}

long lug_last(void) { return (long) last; }

static int button_focus = 1;   // 0: the buttons made next cannot take the keyboard focus
void lug_button_focus(long f) { button_focus = f ? 1 : 0; }

static int button_width = 0;   // pixels of the buttons made next; 0: the width of the text
void lug_button_width(long w) { button_width = w > 0 ? (int) w : 0; }

static long button_bg = -1, button_fg = -1;   // $rrggbb of the buttons made next; bg < 0: the colours of the system
void lug_button_color(long bg, long fg) { button_bg = bg < 0 ? -1 : bg & 0xffffff; button_fg = fg < 0 ? -1 : fg & 0xffffff; }

// A button that exists already takes other colours (the keys of a calculator change with its page).
void lug_recolor(BView *view, long bg, long fg) {
  if (!view) { return; }
  Locked locked(view);
  ColourButton *button = dynamic_cast<ColourButton *>(view);
  if (!button) { return; }
  button->bg = bg < 0 ? -1 : bg & 0xffffff;
  button->fg = fg < 0 ? -1 : fg & 0xffffff;
  button->Invalidate();
}

// A width in pixels for a widget (the list of a history); 0: the width its content asks.
void lug_width(BView *view, long w) {
  if (!view) { return; }
  Locked locked(view);
  float wanted = w > 0 ? (float) w : B_SIZE_UNSET;
  view->SetExplicitMinSize(BSize(wanted, B_SIZE_UNSET));
  view->SetExplicitMaxSize(BSize(wanted, B_SIZE_UNSET));
}

// The text of a label or button in pt points, bold (the family stays that of the system). A
// point of IUP is a bit larger than a size of Haiku, whose 12 is IUP's 10.
void lug_font(BView *view, long pt) {
  if (!view || pt < 6 || pt > 72) { return; }
  Locked locked(view);
  BFont font(be_bold_font);
  font.SetSize(floorf(pt * be_plain_font->Size() / 10 + 0.5f));
  view->SetFont(&font);
  if (LugWindow *w = dynamic_cast<LugWindow *>(view->Window())) { w->base_size.erase(view); }
  view->InvalidateLayout();
  view->Invalidate();
}

// The widget takes the room the window gives it (the keys of a calculator): its own size is
// the least. The box that holds it is named, so that lug_end puts no glue beside it.
void lug_stretch(BView *view) {
  if (!view) { return; }
  Locked locked(view);
  view->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNLIMITED));
  view->SetExplicitAlignment(BAlignment(B_ALIGN_USE_FULL_WIDTH, B_ALIGN_USE_FULL_HEIGHT));
  if (view->Parent()) { view->Parent()->SetName("stretch"); }
}

// The colours and the size of every code box, those made already too.
static void code_again(void) {
  for (std::map<BView *, BTextView *>::iterator i = areas.begin(); i != areas.end(); ++i) {
    LugText *text = dynamic_cast<LugText *>(i->second);
    if (!text || !text->words) { continue; }
    Locked locked(i->first);
    text->listed.clear();   // the list too: its names are drawn again
    while (text->words->CountItems()) { delete text->words->RemoveItem((int32) 0); }
    text->Colour();
  }
}
void lug_code_theme(long n) {   // 0 default, 1 colorforth, 2 light, 3 solarized, 4 colorforth and 5 solarized, light
  if (n < 0 || n > 5) { return; }
  code_theme = (int) n;
  code_again();
}
void lug_code_size(long n) {   // in points, 6 to 48
  if (n < 6 || n > 48) { return; }
  code_size = (int) n;
  code_again();
}

static bool zoom_next = false;   // lug_zoom: asked for the next window shown
void lug_zoom(void) { zoom_next = true; }

void lug_button(const char *a, long n, long id) {
  need_window();
  BButton *button = new ColourButton(text_of(a, n).c_str(), action(id), button_bg, button_fg);
  if (button_width) { button->SetExplicitMinSize(BSize(button_width, B_SIZE_UNSET)); button->SetExplicitMaxSize(BSize(button_width, B_SIZE_UNSET)); }
  if (!button_focus) { button->SetFlags(button->Flags() & ~B_NAVIGABLE); }
  add(left(button));
}

// A button showing w by h pixels (red, green, blue, opacity), copied.
void lug_picture_button(const unsigned char *rgba, long w, long h, long id) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256) { return; }
  need_window();
  BBitmap picture(BRect(0, 0, w - 1, h - 1), B_RGBA32);
  for (long y = 0; y < h; ++y) {
    uint8 *to = (uint8 *) picture.Bits() + y * picture.BytesPerRow();
    for (long x = 0; x < w; ++x, rgba += 4, to += 4) {
      to[0] = rgba[2];
      to[1] = rgba[1];
      to[2] = rgba[0];
      to[3] = rgba[3];
    }
  }
  BButton *button = new BButton("picture", "", action(id));
  button->SetIcon(&picture);
  add(left(button));
}

long lug_entry(void) {
  BTextControl *view = new BTextControl("entry", 0, "", 0);
  view->SetModificationMessage(change(view));
  return add(view);
}

long lug_textarea(void) {
  LugText *text = new LugText();
  text->SetExplicitMinSize(BSize(200, 80));
  BScrollView *scroll = new BScrollView("textscroll", text, 0, false, true);
  text->owner = scroll;
  areas[scroll] = text;
  return add(scroll);
}

// ui-code: the list of the words, then the text in colours; the handle is the text's
long lug_code(void) {
  LugText *text = new LugText();
  text->SetStylable(true);
  text->SetWordWrap(false);
  text->SetExplicitMinSize(BSize(460, 260));
  BScrollView *scroll = new BScrollView("codescroll", text, 0, true, true);
  text->owner = scroll;
  areas[scroll] = text;
  LugWords *words = new LugWords(text);
  words->SetExplicitMinSize(BSize(110, 80));
  BScrollView *listed = new BScrollView("wordsscroll", words, 0, false, true);
  listed->SetExplicitMaxSize(BSize(150, B_SIZE_UNLIMITED));
  text->words = words;
  text->Colour();   // the paper of the scheme, before anything is typed
  BGroupView *side = new BGroupView(B_VERTICAL, 2);
  side->GetLayout()->AddView(new BStringView("wordslabel", "Words"));
  side->GetLayout()->AddView(listed);
  text->side = side;
  BGroupView *row = new BGroupView(B_HORIZONTAL, B_USE_SMALL_SPACING);
  row->GetLayout()->AddView(side);
  row->GetLayout()->AddView(scroll);
  add(row);
  last = scroll;
  return (long) scroll;
}

long lug_check(const char *a, long n) {
  BCheckBox *view = new BCheckBox("check", text_of(a, n).c_str(), 0);
  view->SetMessage(change(view));
  return add(left(view));
}

long lug_list(void) {
  BListView *list = new BListView("list");
  list->SetExplicitMinSize(BSize(150, 80));
  BScrollView *scroll = new BScrollView("listscroll", list, 0, false, true);
  list->SetSelectionMessage(change(scroll));
  lists[scroll] = list;
  return add(scroll);
}

long lug_choice(void) {
  BMenuField *choice = new BMenuField("choice", 0, new BPopUpMenu(""));
  if (!button_focus) { choice->SetFlags(choice->Flags() & ~B_NAVIGABLE); }   // as the buttons: ui-button-focus
  return add(choice);
}

long lug_slider(void) {   // 0 to 100
  BSlider *view = new BSlider("slider", 0, 0, 0, 100, B_HORIZONTAL);
  view->SetModificationMessage(change(view));
  return add(view);
}

static void open_box(orientation direction);

// ---- More widgets: frame, radio group, tabs, spin box, progress bar, switch, tree, table ----
// A frame, a radio group and a page of the tabs are boxes that go on the stack of boxes, so
// that lug_end closes any of them (as ports/iup/lugiup.c).

static std::map<BView *, BView *> wrapper;   // the box inside a frame or tabs -> the frame or tabs
static void push_box(BView *box, BView *outer = 0) {
  if (outer) { wrapper[box] = outer; }
  if (box_top + 1 < DEPTH) { boxes[++box_top] = box; }
}

void lug_frame(const char *a, long n) {
  BGroupView *inner = new BGroupView(B_VERTICAL, B_USE_SMALL_SPACING);
  inner->GroupLayout()->SetInsets(B_USE_SMALL_INSETS);
  BBox *box = new BBox("frame", B_WILL_DRAW | B_FRAME_EVENTS | B_NAVIGABLE_JUMP, B_FANCY_BORDER, inner);
  box->SetLabel(text_of(a, n).c_str());
  add(box);
  push_box(inner, box);
}

void lug_radio(void) { open_box(B_VERTICAL); }   // the radio buttons of one parent go together

// A bar to drag between the two boxes that follow: a BSplitView is the box (lug_split_end below).
void lug_split(void) {
  BSplitView *split = new BSplitView(B_HORIZONTAL, B_USE_SMALL_SPACING);
  add(split);
  push_box(split);
}

long lug_option(const char *a, long n) {
  BRadioButton *view = new BRadioButton("option", text_of(a, n).c_str(), 0);
  view->SetMessage(change(view));
  long handle = add(left(view));
  // as IUP: the first button of a group is on
  int radios = 0;
  Locked locked(view);
  for (int32 i = 0; i < boxes[box_top]->CountChildren(); ++i) {
    if (dynamic_cast<BRadioButton *>(boxes[box_top]->ChildAt(i))) { ++radios; }
  }
  if (radios == 1) { view->SetValue(B_CONTROL_ON); }
  return handle;
}

// The tabs: a box holds the tab view (a handle that lug_last gives); the pages are boxes.
class LugTabs : public BTabView {
 public:
  BView *owner;
  bool quiet;
  LugTabs(BView *holder) : BTabView("tabs"), owner(holder), quiet(true) {}
  virtual void Select(int32 index) {
    BTabView::Select(index);
    if (!quiet && owner && owner->Window()) { owner->Window()->PostMessage(change(owner)); }
  }
};
static std::map<BView *, LugTabs *> tabviews;   // the box -> its tab view
static LugTabs *tabs_now;
static std::map<BView *, int> tree_depth;   // scroll view of a tree -> depth of its last line

void lug_tabs(void) {
  BGroupView *holder = new BGroupView(B_VERTICAL, 0);
  tabs_now = new LugTabs(holder);
  holder->GroupLayout()->AddView(tabs_now);
  tabviews[holder] = tabs_now;
  add(holder);
  push_box(holder, holder);
}

void lug_tab(const char *a, long n) {
  if (!tabs_now) { return; }
  Locked locked(tabs_now);
  BGroupView *page = new BGroupView(B_VERTICAL, B_USE_SMALL_SPACING);
  page->GroupLayout()->SetInsets(B_USE_SMALL_INSETS);
  BTab *tab = new BTab();
  tabs_now->AddTab(page, tab);
  tab->SetLabel(text_of(a, n).c_str());
  tabs_now->quiet = false;
  push_box(page);
}

long lug_spin(void) {
  BSpinner *view = new BSpinner("spin", 0, 0);
  view->SetRange(0, 100);
  view->SetValue(0);
  view->SetMessage(change(view));
  return add(left(view));
}

void lug_spin_range(long lo, long hi, BView *view) {
  BSpinner *spin = dynamic_cast<BSpinner *>(view);
  if (!spin) { return; }
  Locked locked(view);
  spin->SetRange((int32) lo, (int32) hi);
}

long lug_progress(void) {   // 0 to 100
  BStatusBar *view = new BStatusBar("progress");
  view->SetMaxValue(100);
  view->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNSET));
  return add(view);
}

long lug_switch(void) {   // Haiku has no switch: a box to tick, without a text
  BCheckBox *view = new BCheckBox("switch", "", 0);
  view->SetMessage(change(view));
  return add(left(view));
}

long lug_tree(void) {
  BOutlineListView *tree = new BOutlineListView("tree");
  tree->SetExplicitMinSize(BSize(200, 120));
  BScrollView *scroll = new BScrollView("treescroll", tree, 0, false, true);
  tree->SetSelectionMessage(change(scroll));
  lists[scroll] = tree;
  tree_depth[scroll] = -1;
  return add(scroll);
}

void lug_tree_add(const char *a, long n, long depth, long branch, BView *view) {
  (void) branch;   // a line with lines under it shows its own arrow
  if (!view || !lists.count(view) || !tree_depth.count(view) || depth < 0 || depth > 30) { return; }
  Locked locked(view);
  BOutlineListView *tree = dynamic_cast<BOutlineListView *>(lists[view]);
  if (!tree) { return; }
  if (depth > tree_depth[view] + 1) { depth = tree_depth[view] + 1; }
  tree_depth[view] = (int) depth;
  tree->AddItem(new BStringItem(text_of(a, n).c_str(), (uint32) depth, true));
  if (tree->CountItems() == 1) {   // as IUP: the first line is chosen
    tree->SetSelectionMessage(0);
    tree->Select(0);
    tree->SetSelectionMessage(change(view));
  }
}

static std::map<BView *, int> table_columns;

long lug_table(long columns) {
  if (columns < 1) { columns = 1; }
  if (columns > 32) { columns = 32; }
  BColumnListView *table = new BColumnListView("table", B_NAVIGABLE, B_FANCY_BORDER, true);
  for (long c = 0; c < columns; ++c) {
    table->AddColumn(new BStringColumn("", 90, 30, 500, B_TRUNCATE_END), (int32) c);
  }
  table->SetSelectionMode(B_SINGLE_SELECTION_LIST);
  table->SetSelectionMessage(change(table));
  table->SetExplicitMinSize(BSize(320, 120));
  table_columns[table] = (int) columns;
  return add(table);
}

void lug_table_add(BView *view) {
  BColumnListView *table = dynamic_cast<BColumnListView *>(view);
  if (!table || !table_columns.count(view)) { return; }
  Locked locked(view);
  BRow *row = new BRow();
  for (int c = 0; c < table_columns[view]; ++c) { row->SetField(new BStringField(""), c); }
  table->AddRow(row);
  if (table->CountRows() == 1) { table->AddToSelection(row); table->SetFocusRow(row, true); }   // as IUP
}

// Row 0 is the header; the rows and columns count from 1.
void lug_table_cell(const char *a, long n, long row, long col, BView *view) {
  BColumnListView *table = dynamic_cast<BColumnListView *>(view);
  if (!table || !table_columns.count(view) || col < 1 || col > table_columns[view] || row < 0) { return; }
  Locked locked(view);
  std::string text = text_of(a, n);
  if (row == 0) {
    BTitledColumn *column = dynamic_cast<BTitledColumn *>(table->ColumnAt((int32) col - 1));
    if (column) { column->SetTitle(text.c_str()); table->Invalidate(); }
  } else if (BRow *line = table->RowAt((int32) row - 1)) {
    BStringField *field = dynamic_cast<BStringField *>(line->GetField((int32) col - 1));
    if (field) { field->SetString(text.c_str()); table->UpdateRow(line); }
  }
}

void lug_label_colour(long rgb, BView *view) {
  if (!view) { return; }
  Locked locked(view);
  rgb_color colour = {(uint8) (rgb >> 16 & 255), (uint8) (rgb >> 8 & 255), (uint8) (rgb & 255), 255};
  view->SetHighColor(colour);
  view->Invalidate();
}

void lug_bold(BView *view) {
  if (!view) { return; }
  Locked locked(view);
  BFont font(be_bold_font);
  font.SetSize(be_plain_font->Size());
  view->SetFont(&font);
  view->InvalidateLayout();
  view->Invalidate();
}

void lug_add(BView *view, const char *a, long n) {
  Locked locked(view);
  std::string text = text_of(a, n);
  if (lists.count(view)) {
    lists[view]->AddItem(new BStringItem(text.c_str()));
  } else if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    BMenuItem *item = new BMenuItem(text.c_str(), change(view));
    field->Menu()->AddItem(item);
    item->SetTarget(view->Window());
    if (field->Menu()->CountItems() == 1) { item->SetMarked(true); }
  }
}

void lug_clear(BView *view) {
  Locked locked(view);
  if (lists.count(view)) {
    BListView *list = lists[view];
    while (list->CountItems()) { delete list->RemoveItem((int32) 0); }
  } else if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    while (field->Menu()->CountItems()) { delete field->Menu()->RemoveItem((int32) 0); }
  }
}

void lug_on_change(BView *view, long id) {
  if (view) { changes[view] = id; }
}

void lug_on_double(BView *view, long id) {   // a double click on a line of a list
  if (!view || !lists.count(view)) { return; }
  doubles[view] = id;
  Locked locked(view);
  lists[view]->SetInvocationMessage(double_click(view));
}

static void open_box(orientation direction) {
  BGroupView *box = new BGroupView(direction, B_USE_SMALL_SPACING);
  add(box);
  if (box_top + 1 < DEPTH) {
    boxes[++box_top] = box;
  }
}
void lug_row(void) { open_box(B_HORIZONTAL); }
void lug_col(void) { open_box(B_VERTICAL); }
// The first pane of a split holds the canvas: no glue there, or it shares the height with the canvas.
static bool first_of_split(BView *box) {
  BView *at = wrapper.count(box) ? wrapper[box] : box;
  BSplitView *split = dynamic_cast<BSplitView *>(at->Parent());
  return split && split->GetLayout()->IndexOfView(at) == 0;
}

void lug_end(void) {
  if (box_top <= 0) { return; }
  // what is in a row stays together on the left, what is in a column at the top
  Locked locked;
  const char *name = boxes[box_top]->Name();   // 0 for a box that was not named
  bool stretched = name && !strcmp(name, "stretch");
  if (stretched) {   // beside a box that stretches, the others keep their own width
    boxes[box_top - 1]->SetName("stretch");
    BGroupLayout *layout = dynamic_cast<BGroupLayout *>(boxes[box_top]->GetLayout());
    for (int32 i = 0; layout && layout->Orientation() == B_HORIZONTAL && i < layout->CountItems(); ++i) {
      BView *child = layout->ItemAt(i)->View();
      const char *other = child ? child->Name() : 0;
      if (dynamic_cast<BGroupView *>(child) && !(other && !strcmp(other, "stretch"))) {
        layout->SetItemWeight(i, 0);   // none of the room to share
      }
    }
  }
  else if (boxes[box_top] != area_view && !dynamic_cast<BSplitView *>(boxes[box_top]) && !first_of_split(boxes[box_top])) { boxes[box_top]->GetLayout()->AddItem(BSpaceLayoutItem::CreateGlue()); }
  // ui-last after the end of a box is that box (as with IUP): the frame, the tabs, or the row or column
  last = wrapper.count(boxes[box_top]) ? wrapper[boxes[box_top]] : boxes[box_top];
  --box_top;
}

void lug_split_end(void) {   // the first box takes more of the room than the second
  if (box_top > 0) {
    if (BSplitView *split = dynamic_cast<BSplitView *>(boxes[box_top])) {
      Locked locked;
      if (split->CountChildren() >= 2) { split->SetItemWeight(0, 3.0f, false); split->SetItemWeight(1, 2.0f, false); }
    }
  }
  lug_end();
}

void lug_menu(const char *a, long n) {   // a menu of the bar, or a submenu
  need_window();
  if (menu_top + 1 >= DEPTH) { return; }
  Locked locked;
  if (!bar) {
    bar = new BMenuBar("menu");
    if (window->inner) { ((BGroupLayout *) window->frame_view->GetLayout())->AddView(1, bar); }   // under the title
    else { window->GetLayout()->AddView(0, bar); }
  }
  BMenu *menu = new BMenu(text_of(a, n).c_str());
  if (menu_top) { menus[menu_top]->AddItem(menu); }
  else { bar->AddItem(menu); }
  menus[++menu_top] = menu;
}
void lug_menu_end(void) { if (menu_top > 0) { --menu_top; } }

void lug_item(const char *a, long n, long id) {
  if (!menu_top) { return; }
  Locked locked;
  BMenuItem *item = new BMenuItem(text_of(a, n).c_str(), action(id));
  menus[menu_top]->AddItem(item);
  item->SetTarget(window);
}

long lug_check_item(const char *a, long n, long id) {   // with a tick, a handle (not a view)
  if (!menu_top) { return 0; }
  Locked locked;
  BMessage *m = action(id);
  BMenuItem *item = new BMenuItem(text_of(a, n).c_str(), m);
  m->AddPointer("tick", item);
  menus[menu_top]->AddItem(item);
  item->SetTarget(window);
  ticks.insert(item);
  return (long) item;
}

// Programs changing a widget do not run its action: the message is taken off meanwhile.
void lug_set_text(BView *view, const char *a, long n) {
  if (!view) { return; }
  Locked locked(view);
  std::string text = text_of(a, n);
  if (areas.count(view)) {
    LugText *area = (LugText *) areas[view];
    area->quiet = true;
    area->SetText(text.c_str());
    area->quiet = false;
  } else if (BStringView *label = dynamic_cast<BStringView *>(view)) {
    label->SetText(text.c_str());
  } else if (BTextControl *entry = dynamic_cast<BTextControl *>(view)) {
    entry->SetModificationMessage(0);
    entry->SetText(text.c_str());
    entry->SetModificationMessage(change(view));
  } else if (BButton *button = dynamic_cast<BButton *>(view)) {
    button->SetLabel(text.c_str());
  } else if (BCheckBox *check = dynamic_cast<BCheckBox *>(view)) {
    check->SetLabel(text.c_str());
  }
}

const char *lug_text(BView *view) {
  static std::string text;
  text.clear();
  if (!view) { return text.c_str(); }
  Locked locked(view);
  const char *z = 0;
  if (areas.count(view)) { z = areas[view]->Text(); }
  else if (BStringView *label = dynamic_cast<BStringView *>(view)) { z = label->Text(); }
  else if (BTextControl *entry = dynamic_cast<BTextControl *>(view)) { z = entry->Text(); }
  else if (BButton *button = dynamic_cast<BButton *>(view)) { z = button->Label(); }
  else if (BCheckBox *check = dynamic_cast<BCheckBox *>(view)) { z = check->Label(); }
  if (z) { text = z; }
  return text.c_str();
}

long lug_value(BView *view) {   // check: -1 or 0; list, choice: the item from 1, 0 for none; slider
  if (!view) { return 0; }
  BMenuItem *tick = (BMenuItem *) (void *) view;
  if (ticks.count(tick)) { Locked locked(tick->Menu()); return tick->IsMarked() ? -1 : 0; }
  Locked locked(view);
  if (BOutlineListView *tree = dynamic_cast<BOutlineListView *>(lists.count(view) ? lists[view] : 0)) {
    return tree->FullListCurrentSelection() + 1;   // the line from 1, folded ones counted
  }
  if (lists.count(view)) { return lists[view]->CurrentSelection() + 1; }
  if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    BMenuItem *item = field->Menu()->FindMarked();
    return item ? field->Menu()->IndexOf(item) + 1 : 0;
  }
  if (BCheckBox *check = dynamic_cast<BCheckBox *>(view)) { return check->Value() ? -1 : 0; }
  if (BRadioButton *radio = dynamic_cast<BRadioButton *>(view)) { return radio->Value() ? -1 : 0; }
  if (BSpinner *spin = dynamic_cast<BSpinner *>(view)) { return spin->Value(); }
  if (BSplitView *split = dynamic_cast<BSplitView *>(view)) {   // thousandths of the width for the first box
    float a = split->ItemWeight(0), b = split->ItemWeight(1);
    return a + b > 0 ? (long) (a * 1000 / (a + b) + 0.5f) : 0;
  }
  if (BStatusBar *progress = dynamic_cast<BStatusBar *>(view)) { return (long) (progress->CurrentValue() + 0.5f); }
  if (tabviews.count(view)) { return tabviews[view]->Selection() + 1; }
  if (BColumnListView *table = dynamic_cast<BColumnListView *>(view)) {
    BRow *row = table->CurrentSelection();
    for (int32 i = 0; row && i < table->CountRows(); ++i) { if (table->RowAt(i) == row) { return i + 1; } }
    return 0;
  }
  if (BSlider *slider = dynamic_cast<BSlider *>(view)) { return slider->Value(); }
  return 0;
}

void lug_set_value(BView *view, long value) {
  if (!view) { return; }
  BMenuItem *tick = (BMenuItem *) (void *) view;
  if (ticks.count(tick)) { Locked locked(tick->Menu()); tick->SetMarked(value != 0); return; }
  Locked locked(view);
  if (lists.count(view)) {
    BListView *list = lists[view];
    list->SetSelectionMessage(0);
    BOutlineListView *tree = dynamic_cast<BOutlineListView *>(list);
    if (tree && value > 0) {   // the line of a tree counts the folded ones too
      BListItem *item = tree->FullListItemAt((int32) value - 1);
      int32 shown = item ? tree->IndexOf(item) : -1;
      if (shown >= 0) { list->Select(shown); }
    } else if (value > 0) { list->Select(value - 1); }
    else { list->DeselectAll(); }
    list->SetSelectionMessage(change(view));
  } else if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    BMenuItem *item = field->Menu()->ItemAt(value - 1);
    if (item) { item->SetMarked(true); }
  } else if (BCheckBox *check = dynamic_cast<BCheckBox *>(view)) {
    check->SetValue(value ? B_CONTROL_ON : B_CONTROL_OFF);
  } else if (BRadioButton *radio = dynamic_cast<BRadioButton *>(view)) {
    radio->SetValue(value ? B_CONTROL_ON : B_CONTROL_OFF);
  } else if (BSplitView *split = dynamic_cast<BSplitView *>(view)) {
    if (value < 0) { value = 0; }
    if (value > 1000) { value = 1000; }
    split->SetItemWeight(0, value / 1000.0f, true);
    split->SetItemWeight(1, (1000 - value) / 1000.0f, true);
  } else if (BSpinner *spin = dynamic_cast<BSpinner *>(view)) {
    spin->SetMessage(0);
    spin->SetValue((int32) value);
    spin->SetMessage(change(view));
  } else if (BStatusBar *progress = dynamic_cast<BStatusBar *>(view)) {
    progress->Reset();
    progress->SetMaxValue(100);
    progress->SetTo((float) value);
  } else if (tabviews.count(view)) {
    LugTabs *tabs = tabviews[view];
    tabs->quiet = true;
    tabs->Select((int32) value - 1);
    tabs->quiet = false;
  } else if (BColumnListView *table = dynamic_cast<BColumnListView *>(view)) {
    table->DeselectAll();
    if (BRow *row = table->RowAt((int32) value - 1)) { table->AddToSelection(row); table->SetFocusRow(row, true); }
  } else if (BSlider *slider = dynamic_cast<BSlider *>(view)) {
    slider->SetValue(value);
  }
}

static std::string title(void) {
  Locked locked;
  return locked.held ? window->Title() : "Lugforth";
}

void lug_message(const char *a, long n) {
  start();
  BAlert *alert = new BAlert(title().c_str(), text_of(a, n).c_str(), "OK");
  alert->SetFlags(alert->Flags() | B_CLOSE_ON_ESCAPE);
  alert->Go();
}

long lug_ask(const char *a, long n) {   // -1 for yes
  start();
  BAlert *alert = new BAlert(title().c_str(), text_of(a, n).c_str(), "No", "Yes");
  alert->SetShortcut(0, B_ESCAPE);
  return alert->Go() == 1 ? -1 : 0;
}

void lug_set_title(const char *a, long n) {
  Locked locked;
  if (locked.held) { window->SetTitle(text_of(a, n).c_str()); }
  if (locked.held && window->title_view) {
    ((TitleView *) window->title_view)->title = text_of(a, n).c_str();
    window->title_view->Invalidate();
  }
}

}   // extern "C"

// Haiku has no colour dialog: a window with its colour control; Forth waits.
class ColourWindow : public BWindow {
public:
  sem_id answered;
  bool done, chosen;
  rgb_color colour;
  BColorControl *control;
  ColourWindow(const char *title, rgb_color start)
      : BWindow(BRect(0, 0, 100, 100), title, B_TITLED_WINDOW,
                B_AUTO_UPDATE_SIZE_LIMITS | B_ASYNCHRONOUS_CONTROLS | B_NOT_RESIZABLE),
        done(false), chosen(false), colour(start) {
    answered = create_sem(0, "lug colour");
    control = new BColorControl(B_ORIGIN, B_CELLS_32x8, 6, "colour");
    control->SetValue(start);
    BButton *cancel = new BButton("Cancel", new BMessage('lugN'));
    BButton *ok = new BButton("OK", new BMessage('lugY'));
    BLayoutBuilder::Group<>(this, B_VERTICAL)
      .SetInsets(B_USE_WINDOW_SPACING)
      .Add(control)
      .AddGroup(B_HORIZONTAL).AddGlue().Add(cancel).Add(ok).End();
    SetDefaultButton(ok);
    AddShortcut('W', B_COMMAND_KEY, new BMessage('lugN'));
  }
  ~ColourWindow() { delete_sem(answered); }
  void answer(bool yes) {
    if (done) { return; }
    done = true;
    chosen = yes;
    colour = control->ValueAsColor();
    release_sem(answered);
  }
  bool QuitRequested() {
    answer(false);
    return false;
  }
  void MessageReceived(BMessage *message) {
    if (message->what == 'lugY') { answer(true); }
    else if (message->what == 'lugN') { answer(false); }
    else { BWindow::MessageReceived(message); }
  }
};

// BFilePanel answers later, with a message: a looper receives it, Forth waits.
class PanelTarget : public BLooper {
public:
  sem_id answered;
  bool done, save;
  std::string path;
  PanelTarget(bool save) : BLooper("lug file panel"), done(false), save(save) {
    answered = create_sem(0, "lug file");
  }
  ~PanelTarget() { delete_sem(answered); }
  void MessageReceived(BMessage *message) {
    entry_ref ref;
    const char *name;
    if (done) { return; }
    if (message->what == B_REFS_RECEIVED && message->FindRef("refs", &ref) == B_OK) {
      path = BPath(&ref).Path();
    } else if (message->what == B_SAVE_REQUESTED && message->FindRef("directory", &ref) == B_OK
               && message->FindString("name", &name) == B_OK) {
      BPath folder(&ref);
      folder.Append(name);
      path = folder.Path();
    } else if (message->what != B_CANCEL) {
      BLooper::MessageReceived(message);
      return;
    }
    done = true;
    release_sem(answered);
  }
};

extern "C" {

const char *lug_file(long save) {   // the file chosen, empty when cancelled
  static std::string path;
  start();
  PanelTarget *target = new PanelTarget(save != 0);
  target->Run();
  BMessenger messenger(target);
  BFilePanel *panel = new BFilePanel(save ? B_SAVE_PANEL : B_OPEN_PANEL, &messenger, 0,
                                     B_FILE_NODE, false);
  panel->Show();
  acquire_sem(target->answered);
  path = target->path;
  delete panel;
  if (target->Lock()) { target->Quit(); }
  return path.c_str();
}

void lug_on_key(long id) {
  need_window();
  Locked locked;
  key_id = id;
  window->key_id = id;
}

long lug_colour(long rgb) {   // the colour chosen as $RRGGBB, -1 when cancelled
  start();
  rgb_color from = make_color(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255, 255);
  ColourWindow *chooser = new ColourWindow(title().c_str(), from);
  chooser->CenterOnScreen();
  chooser->Show();
  acquire_sem(chooser->answered);
  long chosen = -1;
  if (chooser->chosen) {
    rgb_color c = chooser->colour;
    chosen = (long) c.red << 16 | c.green << 8 | c.blue;
  }
  if (chooser->Lock()) { chooser->Quit(); }
  return chosen;
}

// The action id once, in ms milliseconds. Asking again before it ran puts it off; 8 at a time.
void lug_after(long ms, long id) {
  need_window();
  int slot = -1;
  for (int i = 0; i < TIMERS; ++i) {
    if (timers[i] && timer_ids[i] == id && timer_win[i] == current) {
      delete timers[i];
      timers[i] = 0;
    }
  }
  for (int i = 0; i < TIMERS; ++i) {   // a free one, or one that has run
    bigtime_t interval;
    int32 count = 0;
    if (!timers[i] || timers[i]->GetInfo(&interval, &count) != B_OK || count == 0) {
      slot = i;
      break;
    }
  }
  if (slot < 0) { return; }
  delete timers[slot];
  BMessage message(MSG_TIMER);
  message.AddInt32("id", id);
  timer_ids[slot] = id;
  timer_win[slot] = current;
  timers[slot] = new BMessageRunner(BMessenger(window), &message,
                                    (ms < 1 ? 1 : ms) * 1000LL, 1);
}

void lug_canvas(long w, long h, long id) {
  if (canvas || w < 1 || h < 1 || w > 4096 || h > 4096) { return; }
  need_window();
  width = (int) w;
  height = (int) h;
  canvas_id = id;
  pixels = (unsigned char *) malloc(4 * w * h);
  kept = (unsigned char *) malloc(4 * w * h);
  memset(pixels, 255, 4 * w * h);
  memcpy(kept, pixels, 4 * w * h);
  bitmap = new BBitmap(BRect(0, 0, w - 1, h - 1), B_RGBA32);
  canvas = new LugCanvas(w, h, id);
  canvas->shown_bitmap = bitmap;
  add(left(canvas));
  show_pixels();
}

long lug_save(const char *a, long n) {   // the canvas as a PNG file, -1 when written
  if (!pixels || n < 1) { return 0; }
  show_pixels();
  BBitmap *copy = new BBitmap(bitmap);
  BBitmapStream stream(copy);   // deletes the copy
  BFile file(text_of(a, n).c_str(), B_WRITE_ONLY | B_CREATE_FILE | B_ERASE_FILE);
  if (file.InitCheck() != B_OK) { return 0; }
  BTranslatorRoster *roster = BTranslatorRoster::Default();
  if (roster->Translate(&stream, NULL, NULL, &file, B_PNG_FORMAT) != B_OK) { return 0; }
  BNodeInfo(&file).SetType("image/png");
  return -1;
}

// A picture file at the top left of the canvas, cut if larger, on white; -1 when read.
long lug_load(const char *a, long n) {
  if (!pixels || n < 1) { return 0; }
  BBitmap *read = BTranslationUtils::GetBitmapFile(text_of(a, n).c_str());
  if (!read) { return 0; }
  BRect bounds = read->Bounds();
  BBitmap *picture = new BBitmap(bounds, B_RGBA32);
  long ok = 0;
  if (picture->ImportBits(read) == B_OK) {
    lug_erase();
    int w = bounds.IntegerWidth() + 1, h = bounds.IntegerHeight() + 1;
    bool opaque = read->ColorSpace() != B_RGBA32;
    for (int y = 0; y < h && y < height; ++y) {
      const uint8 *from = (const uint8 *) picture->Bits() + y * picture->BytesPerRow();
      for (int x = 0; x < w && x < width; ++x, from += 4) {
        unsigned char *to = pixels + 4 * (y * width + x);
        int alpha = opaque ? 255 : from[3];
        for (int c = 0; c < 3; ++c) {
          to[c] = (unsigned char) ((from[2 - c] * alpha + 255 * (255 - alpha)) / 255);
        }
      }
    }
    dirty = 1;
    ok = -1;
  }
  delete picture;
  delete read;
  return ok;
}

static void fill_screen(void) {   // the window locked
  BRect frame = BScreen(window).Frame();
  window->MoveTo(frame.left, frame.top + 20);   // its tab above stays on the screen
  window->ResizeTo(frame.Width() - 10, frame.Height() - 30);
}

static void to_preferred(void) {   // a canvas that follows the window is laid out at its least
  if (!canvas) { return; }          // size (160): the window grows by what it lacks
  BRect b = canvas->Bounds();
  float dw = (width - 1) - b.Width(), dh = (height - 1) - b.Height();
  if (dw <= 0 && dh <= 0) { return; }
  BRect f = window->Frame();
  window->ResizeTo(f.Width() + (dw > 0 ? dw : 0), f.Height() + (dh > 0 ? dh : 0));
  window->Layout(true);
}

static void show_inside(void) {   // an inner window: on the desktop, below and right of the last
  BRect a = area_now();
  int k = 0;
  for (int i = 0; i < WINDOWS; ++i) { if (i != current && used[i] && windows[i].window && windows[i].window->inner) { ++k; } }
  window->Lock();
  window->Layout(true);
  to_preferred();
  if (a.IsValid()) {
    BRect f = window->Frame();
    float w = f.Width(), h = f.Height();
    if (w > a.Width()) { w = a.Width(); }
    if (h > a.Height()) { h = a.Height(); }
    window->ResizeTo(w, h);
    window->MoveTo(a.left + 24 + 28 * (k % 10), a.top + 16 + 28 * (k % 10));
    if (maximized) { ((TitleView *) window->title_view)->toggle_big(); }
  }
  window->Unlock();
}

long lug_show(void) {   // 0 when there is nothing to show
  if (!window || shown) { return 0; }
  show_pixels();
  if (window->inner) {
    show_inside();
  } else {
    window->Lock();
    window->Layout(true);
    to_preferred();
    window->CenterOnScreen();
    if (maximized) { fill_screen(); }
    window->last_place = window->Frame().LeftTop();
    if (zoom_next) {
      window->zoom = true;
      window->zoom_w = window->Bounds().Width();
      window->zoom_h = window->Bounds().Height();
      zoom_next = false;
    }
    if (current == host_win) { area_measure(); }
    window->Unlock();
  }
  window->Show();
  shown = true;
  if (main_win < 0) { main_win = current; }
  return -1;
}

void lug_maximize(void) {   // the window being built takes the screen
  need_window();
  maximized = true;
  if (shown && window->inner) {
    Locked locked;
    if (!((TitleView *) window->title_view)->big) { ((TitleView *) window->title_view)->toggle_big(); }
  } else if (shown) { Locked locked; fill_screen(); }
}

void lug_front(long win) {   // that window above the others, and no longer minimized
  if (win < 0 || win >= WINDOWS || !used[win]) { return; }
  BWindow *w = win == current ? window : windows[win].window;
  if (!w || !w->Lock()) { return; }
  if (w->IsMinimized()) { w->Minimize(false); }
  LugWindow *lw = dynamic_cast<LugWindow *>(w);
  if (lw && lw->inner && lw->IsHidden()) { lw->Show(); }   // hidden by its title bar
  w->Activate(true);
  w->Unlock();
}

void lug_visible(BView *view, long f) {   // hidden, it takes no room
  if (!view) { return; }
  if (areas.count(view)) {   // ui-code: only the list of the words goes
    LugText *code = (LugText *) areas[view];
    if (code->side) { view = code->side; }
  }
  Locked locked(view);
  if (f && view->IsHidden(view)) { view->Show(); }
  if (!f && !view->IsHidden(view)) { view->Hide(); }
  // a pane of a split keeps its place when hidden: collapse it so that the other one takes the room
  BView *at = view;
  if (wrapper.count(view)) { at = wrapper[view]; }
  if (BSplitView *split = dynamic_cast<BSplitView *>(at->Parent())) {
    int32 index = split->GetLayout()->IndexOfView(at);
    if (index >= 0) { split->SetItemCollapsed(index, !f); }
  }
}

static long next_event(bool block) {
  if (events < 0) { return 0; }
  queue_lock.Lock();
  bool empty = head == tail;
  queue_lock.Unlock();
  if (empty) {   // the canvases drawn on are shown again
    int was = current;
    for (int i = 0; i < WINDOWS; ++i) {
      if (!used[i]) { continue; }
      use_window(i);
      if (dirty && canvas) { show_pixels(); }
    }
    use_window(was);
  }
  if (block ? acquire_sem(events) != B_OK
            : acquire_sem_etc(events, 1, B_RELATIVE_TIMEOUT, 0) != B_OK) { return 0; }
  queue_lock.Lock();
  long id = 0;
  bool got = false;
  while (head != tail && !got) {
    now = queue[head];
    head = (head + 1) % QUEUE;
    got = now.win >= 0 && now.win < WINDOWS && used[now.win];
  }
  if (got) { id = now.id; }
  queue_lock.Unlock();
  if (!got) { return 0; }
  use_window(now.win);
  if (resize_id && id == resize_id && !now.mouse) { take_size(); }
  return id;
}

long lug_wait(void) { return next_event(true); }   // the next action, CLOSE_ID, or 0; its window becomes current
long lug_poll(void) { return next_event(false); }  // the same, without waiting: 0 when there is none

// The pixels of the canvas (red, green, blue, opacity), to be written: shown at the next wait.
unsigned char *lug_pixels(void) {
  if (!pixels) { return 0; }
  dirty = 1;
  return pixels;
}

void lug_on_keys(long id) {   // each key down and up: the action, kind 4 or 5
  need_window();
  Locked locked;
  window->keys_id = id;
}

// ---- The desktop ----
long lug_area(void) {
  need_window();
  if (area_view || box_top + 1 >= DEPTH) { return 0; }
  BView *view = new AreaView();
  add(view);
  area_view = view;
  host_win = current;
  boxes[++box_top] = view;
  return (long) view;
}

void lug_area_size(long w, long h) {   // 0 0: the area fills its window
  if (!area_view) { return; }
  Locked locked(area_view);
  if (w > 0 && h > 0) {
    area_view->SetExplicitMinSize(BSize(w - 1, h - 1));
    area_view->SetExplicitMaxSize(BSize(w - 1, h - 1));
    area_view->SetExplicitAlignment(BAlignment(B_ALIGN_LEFT, B_ALIGN_TOP));
  } else {
    area_view->SetExplicitMinSize(BSize(640, 420));
    area_view->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNLIMITED));
    area_view->SetExplicitAlignment(BAlignment(B_ALIGN_USE_FULL_WIDTH, B_ALIGN_USE_FULL_HEIGHT));
  }
  area_view->InvalidateLayout();
  if (area_view->Window()) { area_view->Window()->Layout(true); }
  area_measure();
}

void lug_title_colour(long rgb) {   // $RRGGBB, or -1
  title_rgb = rgb < 0 ? -1 : rgb & 0xffffff;
  for (int i = 0; i < 16; ++i) {
    area_lock.Lock();
    LugWindow *w = inner_windows[i];
    area_lock.Unlock();
    if (w && w->title_view && w->Lock()) {
      w->title_view->Invalidate();
      w->Unlock();
    }
  }
}

void lug_area_colour(long rgb) {
  if (!area_view) { return; }
  Locked locked(area_view);
  area_colour = make_color(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255, 255);
  area_view->SetViewColor(area_colour);
  for (int32 i = 0; i < area_view->CountChildren(); ++i) {
    BView *child = area_view->ChildAt(i);
    if (dynamic_cast<IconView *>(child)) { child->SetViewColor(area_colour); child->Invalidate(); }
  }
  area_view->Invalidate();
}

void lug_move(BView *view, long x, long y) {
  if (!view) { return; }
  Locked locked(view);
  view->MoveTo(x, y);
}

void lug_icon(const unsigned char *rgba, long w, long h, const char *a, long n, long id) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256) { return; }
  need_window();
  add(new IconView(bitmap_of(rgba, w, h), text_of(a, n).c_str(), id));
}

void lug_picture_menu(const unsigned char *rgba, long w, long h) {
  if (!rgba || w < 1 || h < 1 || w > 256 || h > 256) { return; }
  need_window();
  if (menu_top + 1 >= DEPTH) { return; }
  BBitmap *picture = bitmap_of(rgba, w, h);
  MenuButton *button = new MenuButton(new BPopUpMenu("menu", false, false));
  button->SetIcon(picture);
  delete picture;
  add(left(button));
  menus[++menu_top] = button->popup;
}

long lug_mouse_kind(void) { return now.mouse; }
long lug_mouse_x(void) { return now.x; }
long lug_mouse_y(void) { return now.y; }
long lug_key(void) { return now.x; }

// For the tests: a click on this button, a key and a mouse event on the canvas.
void lug_press(BView *view) {
  Locked locked;
  BButton *button = dynamic_cast<BButton *>(view);
  int32 id;
  if (button && button->Message() && button->Message()->FindInt32("id", &id) == B_OK) { push(win_of(view), id); }
  if (IconView *icon = dynamic_cast<IconView *>(view)) { push(win_of(view), icon->id); }
}
void lug_test_key(long code) {
  if (key_id) { push_event(current, key_id, 0, code, 0); }
}
void lug_test_mouse(long mouse, long x, long y) {
  if (!canvas) { return; }
  long id = mouse == 7 ? canvas->hover_id : canvas_id;
  if (id) { push_event(current, id, mouse, x, y); }
}

}   // extern "C"

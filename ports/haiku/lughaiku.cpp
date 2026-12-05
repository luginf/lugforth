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

// The window words of ports/posix/ui.fs written on the Interface Kit of Haiku, without
// IUP: the same lug_ functions as ports/iup/lugiup.c, so ui.fs does not know which
// library it uses. BApplication runs in its own thread (hey answers, the system can
// ask to quit); the windows run in theirs, so every access to a view locks the window,
// and a click only puts the number of its action in a queue that Forth reads.

#include <Alert.h>
#include <Application.h>
#include <Bitmap.h>
#include <BitmapStream.h>
#include <Button.h>
#include <CheckBox.h>
#include <ColorControl.h>
#include <Entry.h>
#include <File.h>
#include <FilePanel.h>
#include <GroupView.h>
#include <SpaceLayoutItem.h>
#include <LayoutBuilder.h>
#include <ListItem.h>
#include <ListView.h>
#include <Locker.h>
#include <MenuBar.h>
#include <MenuField.h>
#include <MenuItem.h>
#include <MessageFilter.h>
#include <MessageRunner.h>
#include <NodeInfo.h>
#include <OS.h>
#include <Path.h>
#include <PopUpMenu.h>
#include <ScrollView.h>
#include <Slider.h>
#include <StringView.h>
#include <TextControl.h>
#include <TextView.h>
#include <TranslationUtils.h>
#include <TranslatorRoster.h>
#include <Window.h>

#include <stdlib.h>
#include <string.h>
#include <map>
#include <string>
#include <vector>
#include <vector>

#include "../iup/pixels.h"
#include "../iup/forthcode.h"

#define CLOSE_ID (-1)   // the close box of the window
#define QUEUE 256
#define DEPTH 8
#define SIGNATURE "application/x-vnd.Lugforth"

enum { MSG_ACTION = 'lugA', MSG_CHANGE = 'lugC', MSG_TIMER = 'lugT' };

// ---- The queue of events ----

typedef struct { long id, mouse, x, y; } Event;
static Event queue[QUEUE], now;
static int head, tail;
static BLocker queue_lock("lug queue");
static sem_id events = -1, ready = -1;
static long key_id;

static void push_event(long id, long mouse, long x, long y) {
  queue_lock.Lock();
  int next = (tail + 1) % QUEUE;
  if (next != head) {
    Event e = {id, mouse, x, y};
    queue[tail] = e;
    tail = next;
    release_sem(events);
  }
  queue_lock.Unlock();
}
static void push(long id) { push_event(id, 0, 0, 0); }

// ---- The application ----

class LugApp : public BApplication {
public:
  LugApp() : BApplication(SIGNATURE) {}
  void ReadyToRun() { release_sem(ready); }
  bool QuitRequested() {   // Deskbar, hey, shutdown: as the close box
    push(CLOSE_ID);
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

static void changed(BView *view) {
  std::map<BView *, long>::iterator found = changes.find(view);
  if (found != changes.end()) { push(found->second); }
}

class LugWindow : public BWindow {
public:
  LugWindow(const char *title)
      : BWindow(BRect(100, 100, 300, 200), title, B_TITLED_WINDOW,
                B_AUTO_UPDATE_SIZE_LIMITS | B_ASYNCHRONOUS_CONTROLS) {}
  bool QuitRequested() {
    push(CLOSE_ID);
    return false;
  }
  void MessageReceived(BMessage *message) {
    int32 id;
    void *view;
    switch (message->what) {
      case MSG_ACTION:
      case MSG_TIMER:
        if (message->FindInt32("id", &id) == B_OK) { push(id); }
        break;
      case MSG_CHANGE:
        if (message->FindPointer("view", &view) == B_OK) { changed((BView *) view); }
        break;
      default:
        BWindow::MessageReceived(message);
    }
  }
};

static filter_result key_filter(BMessage *message, BHandler **, BMessageFilter *) {
  const char *bytes;
  if (key_id && message->FindString("bytes", &bytes) == B_OK && bytes[0]) {
    const unsigned char *b = (const unsigned char *) bytes;
    long code = b[0];
    if (code >= 0xe0) { code = ((code & 15) << 12) | ((b[1] & 63) << 6) | (b[2] & 63); }
    else if (code >= 0xc0) { code = ((code & 31) << 6) | (b[1] & 63); }
    if (code == B_ENTER) { code = 13; }   // as IUP
    if (code >= 32 || code == 13 || code == 27 || code == 9 || code == 8) {
      push_event(key_id, 0, code, 0);
    }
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
  std::vector<int32> names;   // start and end of each name, in bytes
  std::string listed;   // the names in the list, one per line
  LugText() : BTextView("textarea"), owner(0), quiet(false), words(0) {}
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

struct Colouring { LugText *text; std::string names; };

static void colour_piece(void *ctx, int start, int end, int kind) {
  Colouring *c = (Colouring *) ctx;
  BFont font(be_fixed_font);
  uint16 face = 0;
  if (fc_bold(kind)) { face |= B_BOLD_FACE; }
  if (fc_italic(kind)) { face |= B_ITALIC_FACE; }
  if (fc_underline(kind)) { face |= B_UNDERSCORE_FACE; }
  font.SetFace(face ? face : (uint16) B_REGULAR_FACE);
  rgb_color colour = {FC_COLOURS[kind][0], FC_COLOURS[kind][1], FC_COLOURS[kind][2], 255};
  c->text->SetFontAndColor(start, end, &font, B_FONT_ALL, &colour);
  if (kind != FC_DEFINED) { return; }
  c->text->names.push_back(start);
  c->text->names.push_back(end);
  c->names.append(c->text->Text() + start, end - start);
  c->names += '\n';
}

void LugText::Colour() {
  if (!words) { return; }
  BFont plain(be_fixed_font);
  rgb_color black = {0, 0, 0, 255};
  SetFontAndColor(0, TextLength(), &plain, B_FONT_ALL, &black);
  Colouring c = {this, ""};
  names.clear();
  forth_pieces(Text(), TextLength(), colour_piece, &c);
  if (c.names == listed) { return; }   // the list, when the names changed
  listed = c.names;
  while (words->CountItems()) { delete words->RemoveItem((int32) 0); }
  size_t at = 0;
  while (at < listed.size()) {
    size_t line = listed.find('\n', at);
    words->AddItem(new BStringItem(listed.substr(at, line - at).c_str()));
    at = line + 1;
  }
}

class LugCanvas;

static LugWindow *window;
static BMenuBar *bar;
static BView *boxes[DEPTH], *last;
static BMenu *menus[DEPTH];
static int box_top, menu_top;
static bool shown;
static LugCanvas *canvas;
static BBitmap *bitmap;
static long canvas_id;
// not 0: the canvas follows the size of the window. The size asked for is written by
// the thread of the window; the pixels change in the thread of Forth, in lug_wait.
static long resize_id;
static long wanted_width, wanted_height;
static void ask_size(long w, long h);
static BMessageRunner *timers[8];
static long timer_ids[8];
static std::map<BView *, BTextView *> areas;   // scroll view -> its text
static std::map<BView *, BListView *> lists;

class LugCanvas : public BView {
public:
  bool held;
  LugCanvas(float w, float h) : BView("canvas", B_WILL_DRAW), held(false) {
    SetExplicitMinSize(BSize(w - 1, h - 1));
    SetExplicitMaxSize(BSize(w - 1, h - 1));
    SetViewColor(B_TRANSPARENT_COLOR);
  }
  void FrameResized(float w, float h) {
    if (resize_id) { ask_size((long) w + 1, (long) h + 1); }
  }
  void Draw(BRect) {
    if (bitmap) { DrawBitmap(bitmap, BPoint(0, 0)); }
  }
  void at(BPoint where, long kind) {
    push_event(canvas_id, kind, (long) where.x, (long) where.y);
  }
  void MouseDown(BPoint where) {
    int32 buttons = B_PRIMARY_MOUSE_BUTTON;
    if (Window()->CurrentMessage()) { Window()->CurrentMessage()->FindInt32("buttons", &buttons); }
    if (!(buttons & B_PRIMARY_MOUSE_BUTTON)) { return; }
    held = true;
    SetMouseEventMask(B_POINTER_EVENTS, B_LOCK_WINDOW_FOCUS);
    at(where, 1);
  }
  void MouseMoved(BPoint where, uint32, const BMessage *) {
    if (held) { at(where, 2); }
  }
  void MouseUp(BPoint where) {
    if (held) {
      held = false;
      at(where, 3);
    }
  }
};

static std::string text_of(const char *a, long n) { return std::string(a, n < 0 ? 0 : n); }

struct Locked {   // the window, while a view is touched from the thread of Forth
  bool held;
  Locked() : held(window && window->Lock()) {}
  ~Locked() { if (held) { window->Unlock(); } }
};

static BMessage *action(long id) {
  BMessage *m = new BMessage(MSG_ACTION);
  m->AddInt32("id", id);
  return m;
}
static BMessage *change(BView *view) {
  BMessage *m = new BMessage(MSG_CHANGE);
  m->AddPointer("view", view);
  return m;
}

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

static void ask_size(long w, long h) {   // one event is enough for many sizes
  queue_lock.Lock();
  wanted_width = w;
  wanted_height = h;
  bool waiting = false;
  for (int i = head; i != tail; i = (i + 1) % QUEUE) {
    if (queue[i].id == resize_id && !queue[i].mouse) { waiting = true; }
  }
  queue_lock.Unlock();
  if (!waiting) { push(resize_id); }
}

extern "C" {

#include "../iup/canvas.h"

static void take_size(void) {   // new pixels, and a new bitmap to show them
  queue_lock.Lock();
  long w = wanted_width, h = wanted_height;
  queue_lock.Unlock();
  {
    Locked locked;
    if (!resize_pixels(w, h)) { return; }
    delete bitmap;
    bitmap = new BBitmap(BRect(0, 0, width - 1, height - 1), B_RGBA32);
  }
  show_pixels();
}

void lug_on_resize(long id) {
  if (!canvas) { return; }
  Locked locked;
  resize_id = id;
  canvas->SetFlags(canvas->Flags() | B_FRAME_EVENTS | B_FULL_UPDATE_ON_RESIZE);
  canvas->SetExplicitPreferredSize(BSize(width - 1, height - 1));
  canvas->SetExplicitMinSize(BSize((width < 160 ? width : 160) - 1,
                                   (height < 160 ? height : 160) - 1));
  canvas->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNLIMITED));
  canvas->SetExplicitAlignment(BAlignment(B_ALIGN_USE_FULL_WIDTH, B_ALIGN_USE_FULL_HEIGHT));
}

void lug_test_resize(long w, long h) {   // at once, as the other libraries
  if (!canvas || !resize_id) { return; }
  ask_size(w, h);
  take_size();
}

void lug_done(void) {   // forgets the window, shown or not
  for (int i = 0; i < 8; ++i) {
    delete timers[i];
    timers[i] = 0;
  }
  if (window && window->Lock()) { window->Quit(); }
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
  resize_id = 0;
  box_top = menu_top = 0;
  shown = false;
  key_id = 0;
  changes.clear();
  areas.clear();
  lists.clear();
  if (events >= 0) {
    queue_lock.Lock();
    head = tail = 0;
    while (acquire_sem_etc(events, 1, B_RELATIVE_TIMEOUT, 0) == B_OK) {}
    queue_lock.Unlock();
  }
}

long lug_window(const char *a, long n) {
  start();
  lug_done();
  window = new LugWindow(text_of(a, n).c_str());
  window->AddCommonFilter(new BMessageFilter(B_KEY_DOWN, key_filter));
  BGroupView *column = new BGroupView(B_VERTICAL, B_USE_SMALL_SPACING);
  column->GroupLayout()->SetInsets(B_USE_WINDOW_SPACING);
  boxes[0] = column;
  BLayoutBuilder::Group<>(window, B_VERTICAL, 0).Add(column);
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
  boxes[box_top]->GetLayout()->AddView(view);
  last = view;
  return (long) view;
}

void lug_label(const char *a, long n) {
  BStringView *view = new BStringView("label", text_of(a, n).c_str());
  view->SetExplicitMaxSize(BSize(B_SIZE_UNLIMITED, B_SIZE_UNSET));
  add(view);
}

long lug_last(void) { return (long) last; }

void lug_button(const char *a, long n, long id) {
  need_window();
  add(left(new BButton("button", text_of(a, n).c_str(), action(id))));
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
  BFont plain(be_fixed_font);
  text->SetFontAndColor(&plain);
  text->SetExplicitMinSize(BSize(460, 260));
  BScrollView *scroll = new BScrollView("codescroll", text, 0, true, true);
  text->owner = scroll;
  areas[scroll] = text;
  LugWords *words = new LugWords(text);
  words->SetExplicitMinSize(BSize(110, 80));
  BScrollView *listed = new BScrollView("wordsscroll", words, 0, false, true);
  listed->SetExplicitMaxSize(BSize(150, B_SIZE_UNLIMITED));
  text->words = words;
  BGroupView *side = new BGroupView(B_VERTICAL, 2);
  side->GetLayout()->AddView(new BStringView("wordslabel", "Words"));
  side->GetLayout()->AddView(listed);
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
  return add(new BMenuField("choice", 0, new BPopUpMenu("")));
}

long lug_slider(void) {   // 0 to 100
  BSlider *view = new BSlider("slider", 0, 0, 0, 100, B_HORIZONTAL);
  view->SetModificationMessage(change(view));
  return add(view);
}

void lug_add(BView *view, const char *a, long n) {
  Locked locked;
  std::string text = text_of(a, n);
  if (lists.count(view)) {
    lists[view]->AddItem(new BStringItem(text.c_str()));
  } else if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    BMenuItem *item = new BMenuItem(text.c_str(), change(view));
    field->Menu()->AddItem(item);
    item->SetTarget(window);
    if (field->Menu()->CountItems() == 1) { item->SetMarked(true); }
  }
}

void lug_clear(BView *view) {
  Locked locked;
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

static void open_box(orientation direction) {
  BGroupView *box = new BGroupView(direction, B_USE_SMALL_SPACING);
  add(box);
  if (box_top + 1 < DEPTH) {
    boxes[++box_top] = box;
  }
}
void lug_row(void) { open_box(B_HORIZONTAL); }
void lug_col(void) { open_box(B_VERTICAL); }
void lug_end(void) {
  if (box_top <= 0) { return; }
  // what is in a row stays together on the left, what is in a column at the top
  Locked locked;
  boxes[box_top]->GetLayout()->AddItem(BSpaceLayoutItem::CreateGlue());
  --box_top;
}

void lug_menu(const char *a, long n) {   // a menu of the bar, or a submenu
  need_window();
  if (menu_top + 1 >= DEPTH) { return; }
  Locked locked;
  if (!bar) {
    bar = new BMenuBar("menu");
    window->GetLayout()->AddView(0, bar);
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

// Programs changing a widget do not run its action: the message is taken off meanwhile.
void lug_set_text(BView *view, const char *a, long n) {
  if (!view) { return; }
  Locked locked;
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
  Locked locked;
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
  Locked locked;
  if (lists.count(view)) { return lists[view]->CurrentSelection() + 1; }
  if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    BMenuItem *item = field->Menu()->FindMarked();
    return item ? field->Menu()->IndexOf(item) + 1 : 0;
  }
  if (BCheckBox *check = dynamic_cast<BCheckBox *>(view)) { return check->Value() ? -1 : 0; }
  if (BSlider *slider = dynamic_cast<BSlider *>(view)) { return slider->Value(); }
  return 0;
}

void lug_set_value(BView *view, long value) {
  if (!view) { return; }
  Locked locked;
  if (lists.count(view)) {
    BListView *list = lists[view];
    list->SetSelectionMessage(0);
    if (value > 0) { list->Select(value - 1); }
    else { list->DeselectAll(); }
    list->SetSelectionMessage(change(view));
  } else if (BMenuField *field = dynamic_cast<BMenuField *>(view)) {
    BMenuItem *item = field->Menu()->ItemAt(value - 1);
    if (item) { item->SetMarked(true); }
  } else if (BCheckBox *check = dynamic_cast<BCheckBox *>(view)) {
    check->SetValue(value ? B_CONTROL_ON : B_CONTROL_OFF);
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

void lug_on_key(long id) { key_id = id; }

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
  for (int i = 0; i < 8; ++i) {
    if (timers[i] && timer_ids[i] == id) {
      delete timers[i];
      timers[i] = 0;
    }
  }
  for (int i = 0; i < 8; ++i) {   // a free one, or one that has run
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
  canvas = new LugCanvas(w, h);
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

long lug_show(void) {   // 0 when there is nothing to show
  if (!window || shown) { return 0; }
  show_pixels();
  window->Lock();
  window->Layout(true);
  window->CenterOnScreen();
  window->Unlock();
  window->Show();
  shown = true;
  return -1;
}

long lug_wait(void) {   // the next action, CLOSE_ID, or 0
  if (events < 0) { return 0; }
  queue_lock.Lock();
  bool empty = head == tail;
  queue_lock.Unlock();
  if (empty && dirty) { show_pixels(); }
  if (acquire_sem(events) != B_OK) { return 0; }
  queue_lock.Lock();
  long id = 0;
  if (head != tail) {
    now = queue[head];
    head = (head + 1) % QUEUE;
    id = now.id;
  }
  queue_lock.Unlock();
  if (resize_id && id == resize_id && !now.mouse) { take_size(); }
  return id;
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
  if (button && button->Message() && button->Message()->FindInt32("id", &id) == B_OK) { push(id); }
}
void lug_test_key(long code) {
  if (key_id) { push_event(key_id, 0, code, 0); }
}
void lug_test_mouse(long mouse, long x, long y) {
  if (canvas) { push_event(canvas_id, mouse, x, y); }
}

}   // extern "C"

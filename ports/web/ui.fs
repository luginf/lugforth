\ Copyright 2026 Luginfo10
\
\ Licensed under the Apache License, Version 2.0 (the "License");
\ you may not use this file except in compliance with the License.
\ You may obtain a copy of the License at
\
\     http://www.apache.org/licenses/LICENSE-2.0
\
\ Unless required by applicable law or agreed to in writing, software
\ distributed under the License is distributed on an "AS IS" BASIS,
\ WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
\ See the License for the specific language governing permissions and
\ limitations under the License.

\ The window words in the browser: ui loads them, same names and stack effects as
\ ports/posix/ui.fs (docs/en/UI.md). The window is made of elements of the page; as on
\ posix, a click puts the number of its action in a queue that ui-run reads.
\ NOTE: the block below is a string, so it must not contain a vertical bar,
\ in Forth or in the JavaScript. A tilde ends each JavaScript part.

: ui r|

forth also web also internals

r~
(function() {
  var U = context.ui = {
    widgets: [], box: [], menus: [], root: null, body: null, bar: null, title: 'Lugforth',
    running: false, queue: [], now: {id: 0, mouse: 0, x: 0, y: 0}, timers: {},
    canvas: null, ctx: null, width: 0, height: 0, pixels: null, kept: null, dirty: false,
    ink: 0, pen: 1, keyId: 0, canvasId: 0, held: false, answered: true, answer: 0,
    out: new Uint8Array(0), files: {}
  };
  function el(tag, css, text) {
    var e = document.createElement(tag);
    if (css) { e.style.cssText = css; }
    if (text !== undefined) { e.textContent = text; }
    return e;
  }
  U.el = el;
  var FONT = 'font:14px sans-serif;color:#000;text-align:left;line-height:1.3;';
  var BACK = 'position:fixed;left:0;top:0;right:0;bottom:0;display:flex;overflow:auto;';
  var BOX = 'margin:auto;background:#eee;border:1px solid #777;border-radius:6px;' +
            'box-shadow:0 4px 24px rgba(0,0,0,0.5);max-width:96vw;';
  var COLUMN = 'display:flex;flex-direction:column;gap:6px;';
  var ROW = 'display:flex;flex-direction:row;gap:6px;align-items:center;flex-wrap:wrap;';

  U.push = function(id, mouse, x, y) {
    if (U.queue.length < 256) { U.queue.push({id: id, mouse: mouse, x: x, y: y}); }
  };

  U.done = function() {   // forgets the window, shown or not
    U.closeMenus();
    if (U.root) { U.root.remove(); }
    for (var id in U.timers) { clearTimeout(U.timers[id]); }
    window.removeEventListener('keydown', U.onKey, true);
    window.removeEventListener('keypress', U.swallow, true);
    window.removeEventListener('keyup', U.swallow, true);
    U.widgets = []; U.box = []; U.menus = []; U.timers = {}; U.queue = [];
    U.root = U.body = U.bar = U.canvas = U.ctx = U.pixels = U.kept = null;
    U.keyId = U.width = U.height = 0;
    U.running = U.dirty = U.held = false;
  };

  // the title bar moves the window, which stays on the screen
  function movable(frame, head) {
    var dx = 0, dy = 0, from = null;
    head.style.cssText += 'cursor:move;touch-action:none;user-select:none;';
    head.onpointerdown = function(ev) {
      if (ev.button !== 0) { return; }
      if (ev.target.tagName === 'BUTTON') { return; }
      var r = frame.getBoundingClientRect();
      var width = document.documentElement.clientWidth, height = document.documentElement.clientHeight;
      from = {x: ev.clientX, y: ev.clientY, dx: dx, dy: dy,
              left: Math.min(0, -r.left), right: Math.max(0, width - r.right),
              top: Math.min(0, -r.top), bottom: Math.max(0, height - r.bottom)};
      try { head.setPointerCapture(ev.pointerId); } catch (e) {}
      ev.preventDefault();
    };
    head.onpointermove = function(ev) {
      if (!from) { return; }
      dx = from.dx + Math.max(from.left, Math.min(from.right, ev.clientX - from.x));
      dy = from.dy + Math.max(from.top, Math.min(from.bottom, ev.clientY - from.y));
      frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
    };
    head.onpointerup = head.onpointercancel = function() { from = null; };
  }

  U.window = function(title) {
    if (typeof document === 'undefined') { return 0; }
    U.done();
    U.title = title;
    U.root = el('div', BACK + 'z-index:2000;background:rgba(0,0,0,0.4);' + FONT);
    var frame = el('div', BOX);
    var head = el('div', 'display:flex;gap:12px;align-items:center;padding:4px 8px;background:#cdd7e3;border-radius:6px 6px 0 0;');
    U.name = el('span', 'flex:1;font-weight:bold;', title);
    var close = el('button', 'border:none;background:none;font-size:18px;cursor:pointer;color:#000;', '×');
    close.setAttribute('data-ui', 'close');
    close.onclick = function() { U.push(-1, 0, 0, 0); };
    head.appendChild(U.name);
    head.appendChild(close);
    movable(frame, head);
    U.bar = el('div', 'display:none;gap:2px;padding:2px 4px;border-bottom:1px solid #bbb;');
    U.body = el('div', COLUMN + 'padding:10px;align-items:stretch;');
    frame.appendChild(head);
    frame.appendChild(U.bar);
    frame.appendChild(U.body);
    U.root.appendChild(frame);
    U.root.onclick = function() { U.closeMenus(); };
    U.box = [U.body];
    return -1;
  };

  U.add = function(e) {   // at the end of the row or column being filled; its handle
    if (!U.body) { U.window('Lugforth'); }
    U.box[U.box.length - 1].appendChild(e);
    U.widgets.push(e);
    e.uiHandle = U.widgets.length;
    return U.widgets.length;
  };
  U.get = function(w) { return U.widgets[w - 1]; };
  U.last = function() {
    if (!U.body) { return 0; }
    var e = U.box[U.box.length - 1].lastElementChild;
    return e ? e.uiHandle : 0;
  };
  U.watch = function(e, name, id) {
    e.addEventListener(name, function() { U.push(id, 0, 0, 0); });
  };

  U.make = function(kind) {
    var e;
    if (kind === 'entry') {
      e = el('input', 'font:inherit;');
      e.type = 'text';
    } else if (kind === 'textarea') {
      e = el('textarea', 'font:inherit;');
      e.rows = 5;
      e.cols = 30;
    } else if (kind === 'list') {
      e = el('select', 'font:inherit;');
      e.size = 5;
    } else if (kind === 'choice') {
      e = el('select', 'font:inherit;');
    } else if (kind === 'slider') {
      e = el('input', '');
      e.type = 'range';
      e.min = 0;
      e.max = 100;
      e.value = 0;
    }
    e.setAttribute('data-ui', kind);
    return U.add(e);
  };

  U.check = function(text) {
    var e = el('label', ROW);
    var box = el('input', '');
    box.type = 'checkbox';
    e.appendChild(box);
    e.appendChild(el('span', '', text));
    e.uiBox = box;
    return U.add(e);
  };

  U.button = function(text, id) {
    var e = el('button', 'font:inherit;padding:4px 12px;cursor:pointer;align-self:flex-start;', text);
    e.setAttribute('data-ui', 'button');
    U.watch(e, 'click', id);
    U.add(e);
  };

  U.pictureButton = function(bytes, w, h, id) {
    var e = el('button', 'padding:3px;cursor:pointer;align-self:flex-start;line-height:0;');
    var c = document.createElement('canvas');
    c.width = w;
    c.height = h;
    var g = c.getContext('2d');
    var picture = g.createImageData(w, h);
    picture.data.set(bytes);
    g.putImageData(picture, 0, 0);
    e.appendChild(c);
    e.setAttribute('data-ui', 'picture');
    U.watch(e, 'click', id);
    U.add(e);
  };

  U.open = function(row) {
    var e = el('div', row ? ROW : COLUMN + 'align-self:flex-start;');
    U.add(e);
    U.box.push(e);
  };
  U.end = function() { if (U.box.length > 1) { U.box.pop(); } };

  // ---- Menus: a bar of buttons, each shows its items below ----
  U.closeMenus = function() {
    for (var i = 0; i < U.panels.length; ++i) { U.panels[i].style.display = 'none'; }
  };
  U.panels = [];
  U.menu = function(text) {
    if (!U.body) { U.window('Lugforth'); }
    if (!U.menus.length) {
      U.bar.style.display = 'flex';
      var holder = el('div', 'position:relative;');
      var top = el('button', 'font:inherit;border:none;background:none;padding:4px 8px;cursor:pointer;color:#000;', text);
      var panel = el('div', 'display:none;position:absolute;left:0;top:100%;z-index:1;background:#fff;' +
                            'border:1px solid #888;box-shadow:0 4px 12px rgba(0,0,0,0.3);white-space:nowrap;');
      U.panels.push(panel);
      top.setAttribute('data-ui', 'menu');
      top.onclick = function(ev) {
        ev.stopPropagation();
        var shown = panel.style.display === 'block';
        U.closeMenus();
        panel.style.display = shown ? 'none' : 'block';
      };
      holder.appendChild(top);
      holder.appendChild(panel);
      U.bar.appendChild(holder);
      U.menus.push(panel);
    } else {   // a submenu: a title, then its items, indented
      var sub = el('div', 'padding-left:12px;');
      sub.appendChild(el('div', 'padding:4px 12px 2px 0;font-weight:bold;', text));
      U.menus[U.menus.length - 1].appendChild(sub);
      U.menus.push(sub);
    }
  };
  U.menuEnd = function() { U.menus.pop(); };
  U.item = function(text, id) {
    if (!U.menus.length) { return; }
    var e = el('div', 'padding:5px 18px;cursor:pointer;', text);
    e.setAttribute('data-ui', 'item');
    e.onmouseenter = function() { e.style.background = '#cdd7e3'; };
    e.onmouseleave = function() { e.style.background = ''; };
    U.watch(e, 'click', id);
    U.menus[U.menus.length - 1].appendChild(e);
  };

  // ---- Reading and changing ----
  U.setText = function(w, text) {
    var e = U.get(w);
    if (!e) { return; }
    if (e.uiBox) { e.lastChild.textContent = text; return; }
    if (e.tagName === 'INPUT') { e.value = text; return; }
    if (e.tagName === 'TEXTAREA') { e.value = text; return; }
    if (e.tagName === 'SELECT') { return; }
    e.textContent = text;
  };
  U.getText = function(w) {
    var e = U.get(w);
    if (!e) { return ''; }
    if (e.uiBox) { return e.lastChild.textContent; }
    if (e.tagName === 'INPUT') { return e.value; }
    if (e.tagName === 'TEXTAREA') { return e.value; }
    if (e.tagName === 'SELECT') { return e.selectedIndex < 0 ? '' : e.options[e.selectedIndex].text; }
    return e.textContent;
  };
  U.value = function(w) {   // check: -1 or 0; list, choice: the item from 1, 0 for none; slider
    var e = U.get(w);
    if (!e) { return 0; }
    if (e.uiBox) { return e.uiBox.checked ? -1 : 0; }
    if (e.tagName === 'SELECT') { return e.selectedIndex + 1; }
    var v = Math.round(Number(e.value));
    return isNaN(v) ? 0 : v;
  };
  U.setValue = function(w, v) {
    var e = U.get(w);
    if (!e) { return; }
    if (e.uiBox) { e.uiBox.checked = v !== 0; return; }
    if (e.tagName === 'SELECT') { e.selectedIndex = v - 1; return; }
    e.value = v;
  };
  U.addLine = function(w, text) {
    var e = U.get(w);
    if (!e) { return; }
    if (e.tagName !== 'SELECT') { return; }
    var none = e.selectedIndex < 0;
    e.appendChild(el('option', '', text));
    if (e.size > 1) { if (none) { e.selectedIndex = -1; } }
  };
  U.clear = function(w) {
    var e = U.get(w);
    if (!e) { return; }
    if (e.tagName === 'SELECT') { e.textContent = ''; }
  };
  U.setTitle = function(text) {
    U.title = text;
    if (U.name) { U.name.textContent = text; }
  };
  U.reply = function(text) {   // a string for Forth: its length now, its bytes with copy
    U.out = new TextEncoder().encode(text);
    return U.out.length;
  };

  // ---- Dialogs: a box above the window; Forth waits until answered ----
  function dialog(text, buttons, field) {
    U.flush();
    U.answered = false;
    var back = el('div', BACK + 'z-index:2100;background:rgba(0,0,0,0.3);' + FONT);
    var box = el('div', BOX + COLUMN + 'padding:14px;min-width:220px;');
    box.appendChild(el('div', 'font-weight:bold;', U.title));
    box.appendChild(el('div', 'max-width:420px;', text));
    if (field) { box.appendChild(field); }
    var row = el('div', ROW + 'justify-content:flex-end;');
    var close = function(answer) {
      if (U.answered) { return; }
      back.remove();
      window.removeEventListener('keydown', keys, true);
      U.answer = answer;
      U.answered = true;
    };
    buttons.forEach(function(b) {
      var e = el('button', 'font:inherit;padding:4px 14px;cursor:pointer;', b[0]);
      e.setAttribute('data-ui', 'answer-' + b[0]);
      e.onclick = function() { close(b[1]()); };
      row.appendChild(e);
    });
    var keys = function(ev) {
      ev.stopPropagation();
      var last = buttons[buttons.length - 1];
      if (ev.key === 'Escape') { ev.preventDefault(); close(buttons[0][1]()); }
      if (ev.key === 'Enter') { ev.preventDefault(); close(last[1]()); }
    };
    window.addEventListener('keydown', keys, true);
    box.appendChild(row);
    back.appendChild(box);
    document.body.appendChild(back);
    if (field) { field.focus(); } else { row.lastChild.focus(); }
    return close;
  }
  U.message = function(text) { dialog(text, [['OK', function() { return -1; }]]); };
  U.ask = function(text) {
    dialog(text, [['No', function() { return 0; }], ['Yes', function() { return -1; }]]);
  };

  U.colourAsk = function(rgb) {
    var input = el('input', 'width:120px;height:36px;');
    input.type = 'color';
    input.value = '#' + ('000000' + rgb.toString(16)).slice(-6);
    input.setAttribute('data-ui', 'colour');
    dialog('Choose a colour',
           [['Cancel', function() { return -1; }],
            ['OK', function() { return parseInt(input.value.slice(1), 16); }]], input);
  };

  // A browser gives no paths. To open: a file chosen by the user, read and decoded here,
  // known afterwards by its name. To save: a name, then ui-picture-save downloads it.
  U.fileOpen = function() {
    var input = el('input', 'font:inherit;');
    input.type = 'file';
    input.accept = 'image/*';
    input.setAttribute('data-ui', 'file');
    var chosen = '';
    var close = dialog('Choose a picture', [['Cancel', function() { chosen = ''; U.reply(''); return 0; }]], input);
    input.onchange = function() {
      var file = input.files[0];
      if (!file) { return; }
      var url = URL.createObjectURL(file);
      var image = new Image();
      var finish = function(picture) {
        URL.revokeObjectURL(url);
        U.files[file.name] = picture;
        U.reply(file.name);
        close(0);
      };
      image.onload = function() {
        var c = document.createElement('canvas');
        c.width = image.width;
        c.height = image.height;
        var g = c.getContext('2d');
        g.drawImage(image, 0, 0);
        finish(g.getImageData(0, 0, c.width, c.height));
      };
      image.onerror = function() { finish(null); };
      image.src = url;
    };
    U.reply('');
  };
  U.fileSave = function() {
    var input = el('input', 'font:inherit;');
    input.type = 'text';
    input.setAttribute('data-ui', 'save-name');
    U.reply('');
    dialog('Name of the file (it will be downloaded)',
           [['Cancel', function() { U.reply(''); return 0; }],
            ['Save', function() { U.reply(input.value); return -1; }]], input);
  };

  // ---- The canvas: the same drawing as ports/iup/lugiup.c, into a buffer of pixels ----
  U.newCanvas = function(w, h, id) {
    if (U.canvas) { return; }
    if (w < 1) { return; }
    if (h < 1) { return; }
    if (w > 4096) { return; }
    if (h > 4096) { return; }
    var c = el('canvas', 'background:#fff;max-width:100%;height:auto;touch-action:none;align-self:flex-start;cursor:crosshair;');
    c.width = w;
    c.height = h;
    c.setAttribute('data-ui', 'canvas');
    U.add(c);
    U.canvas = c;
    U.ctx = c.getContext('2d');
    U.width = w;
    U.height = h;
    U.canvasId = id;
    U.pixels = U.ctx.createImageData(w, h);
    U.pixels.data.fill(255);
    U.kept = new Uint8ClampedArray(U.pixels.data);
    U.dirty = true;
    var at = function(ev, kind) {
      var r = c.getBoundingClientRect();
      var x = Math.floor((ev.clientX - r.left) * w / r.width);
      var y = Math.floor((ev.clientY - r.top) * h / r.height);
      U.push(U.canvasId, kind, x, y);
    };
    c.onpointerdown = function(ev) {
      if (ev.button !== 0) { return; }
      try { c.setPointerCapture(ev.pointerId); } catch (e) {}
      U.held = true;
      at(ev, 1);
    };
    c.onpointermove = function(ev) { if (U.held) { at(ev, 2); } };
    c.onpointerup = function(ev) {
      if (!U.held) { return; }
      U.held = false;
      at(ev, 3);
    };
  };
  U.flush = function() {
    if (!U.dirty) { return; }
    if (!U.ctx) { return; }
    U.ctx.putImageData(U.pixels, 0, 0);
    U.dirty = false;
  };
  function setPixel(x, y) {
    if (x < 0) { return; }
    if (y < 0) { return; }
    if (x >= U.width) { return; }
    if (y >= U.height) { return; }
    var i = 4 * (y * U.width + x), d = U.pixels.data;
    d[i] = (U.ink >> 16) & 255;
    d[i + 1] = (U.ink >> 8) & 255;
    d[i + 2] = U.ink & 255;
    d[i + 3] = 255;
  }
  U.dot = function(x, y) {   // a round dot as wide as the pen
    if (!U.pixels) { return; }
    var pen = U.pen;
    var lo = -Math.trunc((pen - 1) / 2), hi = Math.trunc(pen / 2);
    for (var j = lo; j <= hi; ++j) {
      for (var i = lo; i <= hi; ++i) {
        var u = 2 * i - (lo + hi), v = 2 * j - (lo + hi);
        if (pen < 3) { setPixel(x + i, y + j); }
        else if (u * u + v * v <= pen * pen) { setPixel(x + i, y + j); }
      }
    }
    U.dirty = true;
  };
  function bounded(v) { return Math.max(-10000, Math.min(10000, v)); }
  U.line = function(x0, y0, x1, y1) {
    x0 = bounded(x0); y0 = bounded(y0); x1 = bounded(x1); y1 = bounded(y1);
    var dx = Math.abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
    var dy = -Math.abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
    var error = dx + dy;
    for (;;) {
      U.dot(x0, y0);
      if (x0 === x1) { if (y0 === y1) { break; } }
      var twice = 2 * error;
      if (twice >= dy) { error += dy; x0 += sx; }
      if (twice <= dx) { error += dx; y0 += sy; }
    }
  };
  U.rect = function(x0, y0, x1, y1) {
    U.line(x0, y0, x1, y0);
    U.line(x1, y0, x1, y1);
    U.line(x1, y1, x0, y1);
    U.line(x0, y1, x0, y0);
  };
  U.circle = function(cx, cy, r) {
    cx = bounded(cx); cy = bounded(cy); r = bounded(Math.abs(r));
    var x = r, y = 0, error = 1 - r;
    while (x >= y) {
      U.dot(cx + x, cy + y); U.dot(cx - x, cy + y);
      U.dot(cx + x, cy - y); U.dot(cx - x, cy - y);
      U.dot(cx + y, cy + x); U.dot(cx - y, cy + x);
      U.dot(cx + y, cy - x); U.dot(cx - y, cy - x);
      ++y;
      if (error < 0) {
        error += 2 * y + 1;
      } else {
        --x;
        error += 2 * (y - x) + 1;
      }
    }
  };
  U.erase = function() { if (U.pixels) { U.pixels.data.fill(255); U.dirty = true; } };
  U.keep = function() { if (U.pixels) { U.kept.set(U.pixels.data); } };
  U.restore = function() { if (U.pixels) { U.pixels.data.set(U.kept); U.dirty = true; } };
  U.pixel = function(x, y) {   // $RRGGBB, -1 outside
    if (!U.pixels) { return -1; }
    if (x < 0) { return -1; }
    if (y < 0) { return -1; }
    if (x >= U.width) { return -1; }
    if (y >= U.height) { return -1; }
    var i = 4 * (y * U.width + x), d = U.pixels.data;
    return (d[i] << 16) + (d[i + 1] << 8) + d[i + 2];
  };
  U.save = function(name) {   // downloads the canvas as PNG, and keeps it under that name
    if (!U.pixels) { return 0; }
    if (!name) { return 0; }
    U.dirty = true;
    U.flush();
    var copy = U.ctx.createImageData(U.width, U.height);
    copy.data.set(U.pixels.data);
    U.files[name] = copy;
    var a = document.createElement('a');
    a.href = U.canvas.toDataURL('image/png');
    a.download = name.split('/').pop();
    a.click();
    return -1;
  };
  U.load = function(name) {   // a picture already known, at the top left, on white
    if (!U.pixels) { return 0; }
    var from = U.files[name];
    if (!from) { return 0; }
    U.erase();
    var to = U.pixels.data, d = from.data;
    for (var y = 0; y < Math.min(from.height, U.height); ++y) {
      for (var x = 0; x < Math.min(from.width, U.width); ++x) {
        var i = 4 * (y * from.width + x), o = 4 * (y * U.width + x), a = d[i + 3];
        for (var c = 0; c < 3; ++c) { to[o + c] = Math.floor((d[i + c] * a + 255 * (255 - a)) / 255); }
      }
    }
    return -1;
  };

  // ---- Keys and time. While the window runs, the keys stay away from the terminal ----
  var CODES = {Enter: 13, Escape: 27, Tab: 9, Backspace: 8};
  U.swallow = function(ev) { ev.stopPropagation(); };
  U.onKey = function(ev) {
    ev.stopPropagation();
    if (!U.answered) { return; }
    if (!U.keyId) { return; }
    var code = ev.key.length === 1 ? ev.key.codePointAt(0) : CODES[ev.key];
    if (code) { U.push(U.keyId, 0, code, 0); }
  };
  U.after = function(ms, id) {
    clearTimeout(U.timers[id]);
    U.timers[id] = setTimeout(function() { U.push(id, 0, 0, 0); }, ms < 1 ? 1 : ms);
  };

  U.show = function() {
    if (!U.body) { return 0; }
    if (U.running) { return 0; }
    document.body.appendChild(U.root);
    window.addEventListener('keydown', U.onKey, true);
    window.addEventListener('keypress', U.swallow, true);
    window.addEventListener('keyup', U.swallow, true);
    if (document.activeElement) { document.activeElement.blur(); }
    U.running = true;
    return -1;
  };
  U.next = function() {
    if (!U.queue.length) { U.flush(); return 0; }
    U.now = U.queue.shift();
    return U.now.id;
  };
})();
~ jseval

vocabulary ui   also ui definitions

( ---- The same functions as the library of posix ---- )
JSWORD: ui-js-window { a n -- f }
  return context.ui.window(GetString(a, n));
~
JSWORD: ui-js-done { }
  context.ui.done();
~
JSWORD: ui-js-label { a n }
  context.ui.add(context.ui.el('div', '', GetString(a, n)));
~
JSWORD: ui-js-button { a n id }
  context.ui.button(GetString(a, n), id);
~
JSWORD: ui-js-picture-button { a w h id }
  context.ui.pictureButton(u8.subarray(a, a + 4 * w * h), w, h, id);
~
JSWORD: ui-js-colour { rgb }
  context.ui.colourAsk(rgb);
~
JSWORD: ui-entry { -- w }
  return context.ui.make('entry');
~
JSWORD: ui-textarea { -- w }
  return context.ui.make('textarea');
~
JSWORD: ui-check { a n -- w }
  return context.ui.check(GetString(a, n));
~
JSWORD: ui-list { -- w }
  return context.ui.make('list');
~
JSWORD: ui-choice { -- w }
  return context.ui.make('choice');
~
JSWORD: ui-slider { -- w }
  return context.ui.make('slider');
~
JSWORD: ui-last { -- w }
  return context.ui.last();
~
JSWORD: ui-js-add { a n w }
  context.ui.addLine(w, GetString(a, n));
~
JSWORD: ui-clear { w }
  context.ui.clear(w);
~
JSWORD: ui-js-watch { w id }
  var e = context.ui.get(w);
  if (e) {
    var name = e.tagName === 'SELECT' ? 'change' : 'input';
    context.ui.watch(e, name, id);
  }
~
JSWORD: ui-js-row { row }
  context.ui.open(row);
~
JSWORD: ui-js-end { }
  context.ui.end();
~
JSWORD: ui-js-menu { a n }
  context.ui.menu(GetString(a, n));
~
JSWORD: ui-js-menu-end { }
  context.ui.menuEnd();
~
JSWORD: ui-js-item { a n id }
  context.ui.item(GetString(a, n), id);
~
JSWORD: ui-js-set-text { a n w }
  context.ui.setText(w, GetString(a, n));
~
JSWORD: ui-js-text { w -- n }
  return context.ui.reply(context.ui.getText(w));
~
JSWORD: ui-js-copy { a max -- n }
  var bytes = context.ui.out.subarray(0, max);
  u8.set(bytes, a);
  return bytes.length;
~
JSWORD: ui-value@ { w -- n }
  return context.ui.value(w);
~
JSWORD: ui-js-set-value { n w }
  context.ui.setValue(w, n);
~
JSWORD: ui-js-title { a n }
  context.ui.setTitle(GetString(a, n));
~
JSWORD: ui-js-message { a n }
  context.ui.message(GetString(a, n));
~
JSWORD: ui-js-ask { a n }
  context.ui.ask(GetString(a, n));
~
JSWORD: ui-js-answered { -- f }
  return context.ui.answered ? -1 : 0;
~
JSWORD: ui-js-answer { -- f }
  return context.ui.answer;
~
JSWORD: ui-js-file { save }
  if (save) { context.ui.fileSave(); } else { context.ui.fileOpen(); }
~
JSWORD: ui-js-reply-length { -- n }
  return context.ui.out.length;
~
JSWORD: ui-js-show { -- f }
  return context.ui.show();
~
JSWORD: ui-js-next { -- n }
  return context.ui.next();
~
JSWORD: ui-js-canvas { w h id }
  context.ui.newCanvas(w, h, id);
~
JSWORD: ui-ink { rgb }
  context.ui.ink = rgb;
~
JSWORD: ui-pen { n }
  context.ui.pen = n < 1 ? 1 : n > 64 ? 64 : n;
~
JSWORD: ui-dot { x y }
  context.ui.dot(x, y);
~
JSWORD: ui-line { x0 y0 x1 y1 }
  context.ui.line(x0, y0, x1, y1);
~
JSWORD: ui-rect { x0 y0 x1 y1 }
  context.ui.rect(x0, y0, x1, y1);
~
JSWORD: ui-circle { x y r }
  context.ui.circle(x, y, r);
~
JSWORD: ui-erase { }
  context.ui.erase();
~
JSWORD: ui-keep { }
  context.ui.keep();
~
JSWORD: ui-restore { }
  context.ui.restore();
~
JSWORD: ui-pixel@ { x y -- rgb }
  return context.ui.pixel(x, y);
~
JSWORD: ui-picture-save { a n -- f }
  return context.ui.save(GetString(a, n));
~
JSWORD: ui-picture-load { a n -- f }
  return context.ui.load(GetString(a, n));
~
JSWORD: ui-mouse-kind { -- n }
  return context.ui.now.mouse;
~
JSWORD: ui-mouse { -- x y }
  return [context.ui.now.x, context.ui.now.y];
~
JSWORD: ui-key { -- c }
  return context.ui.now.x;
~
JSWORD: ui-js-on-key { id }
  context.ui.keyId = id;
~
JSWORD: ui-js-after { ms id }
  context.ui.after(ms, id);
~
JSWORD: ui-js-press { w }
  var e = context.ui.get(w);
  if (e) { e.click(); }
~
JSWORD: ui-test-key { c }
  var U = context.ui;
  if (U.keyId) { U.push(U.keyId, 0, c, 0); }
~
JSWORD: ui-test-mouse { x y kind }
  var U = context.ui;
  if (U.canvas) { U.push(U.canvasId, kind, x, y); }
~

( ---- Strings given to Forth ---- )
32768 constant ui-text-max
create ui-text-buf ui-text-max allot
: ui-copy ( -- a n )   ui-text-buf dup ui-text-max ui-js-copy ;

( ---- The actions: the page knows them by their number ---- )
256 constant ui-max
create ui-xts ui-max cells allot
0 value ui-n
0 value ui-running
0 value ui-quitting
0 value ui-close-xt   \ what the close box does, 0: it quits
: ui-id ( xt -- n )
   ui-n ui-max >= if ." ui: too many actions" cr -1 throw then
   ui-n cells ui-xts + !   ui-n 1+ dup to ui-n ;
: ui-do ( n -- )
   1- cells ui-xts + @ catch ?dup if ." ui: error " . ." in an action" cr then ;

( ---- The window and what it holds, from top to bottom ---- )
: ui-window ( a n -- )   \ a new window, with this title
   ui-running if ." ui: one window at a time" cr -1 throw then
   0 to ui-n  0 to ui-close-xt  ui-js-window 0= if ." ui: no display" cr -1 throw then ;
: ui-label ( a n -- )   ui-js-label ;
: ui-button ( a n xt -- )   ui-id ui-js-button ;
: ui-picture-button ( a w h xt -- )   ui-id ui-js-picture-button ;
: ui-row[ ( -- )   -1 ui-js-row ;   \ side by side, up to ]ui-row
: ]ui-row ( -- )   ui-js-end ;
: ui-col[ ( -- )   0 ui-js-row ;
: ]ui-col ( -- )   ui-js-end ;
: ui-menu[ ( a n -- )   ui-js-menu ;
: ]ui-menu ( -- )   ui-js-menu-end ;
: ui-item ( a n xt -- )   ui-id ui-js-item ;
: ui-onchange ( xt -- )   ui-id ui-last swap ui-js-watch ;

( ---- Keys and time ---- )
: ui-onkey ( xt -- )   ui-id ui-js-on-key ;   \ xt runs on a key, ui-key is its code
\ xt runs once, ms milliseconds later; the same action keeps its number
: ui-after ( ms xt -- )
   ui-n 0 ?do  dup ui-xts i cells + @ = if drop i 1+ ui-js-after unloop exit then  loop
   ui-id ui-js-after ;

( ---- The canvas ---- )
: ui-canvas ( w h xt -- )   ui-id ui-js-canvas ;   \ xt runs on each mouse event
1 constant ui-down   2 constant ui-drag   3 constant ui-up   \ ui-mouse-kind

( ---- Reading and changing ---- )
: ui-add ( a n w -- )   ui-js-add ;
: ui-text@ ( w -- a n )   ui-js-text drop ui-copy ;
: ui-text! ( a n w -- )   ui-js-set-text ;
: ui-value! ( n w -- )   ui-js-set-value ;
: ui-title! ( a n -- )   ui-js-title ;

( ---- Dialogs: wait for the answer, the page stays alive ---- )
: ui-wait ( -- )   begin yield ui-js-answered until ;
: ui-message ( a n -- )   ui-js-message ui-wait ;
: ui-ask ( a n -- f )   ui-js-ask ui-wait ui-js-answer ;
: ui-file-open ( -- a n )   0 ui-js-file ui-wait ui-copy ;   \ n is 0 when cancelled
: ui-file-save ( -- a n )   -1 ui-js-file ui-wait ui-copy ;
: ui-colour-ask ( rgb -- rgb' )   ui-js-colour ui-wait ui-js-answer ;   \ -1 when cancelled

( ---- Running ---- )
: ui-quit ( -- )   -1 to ui-quitting ;
: ui-onclose ( xt -- )   to ui-close-xt ;   \ xt then calls ui-quit, or not
: ui-run ( -- )   \ shows the window and obeys it until ui-quit or its close box
   ui-running if exit then
   ui-js-show 0= if exit then
   -1 to ui-running  0 to ui-quitting
   begin
     yield ui-js-next
     dup -1 = if
       drop ui-close-xt if
         ui-close-xt catch ?dup if ." ui: error " . ." on closing" cr ui-quit then
       else ui-quit then
     else ?dup if ui-do then then
   ui-quitting until
   0 to ui-running   ui-js-done  0 to ui-n ;

: ui-test-press ( w -- )   ui-js-press ;   \ as a click on that button

( bye cannot start the page again while it runs: the programs end with ui-run bye, )
( so after ui it leaves the terminal and its prompt as they are )
: ui-bye ( n -- )   drop ;
' ui-bye is terminate

previous previous previous forth definitions
ui
| evaluate ;

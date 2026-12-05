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
    ink: 0, pen: 1, keyId: 0, canvasId: 0, resizeId: 0, frame: null, held: false, answered: true, answer: 0,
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
    U.keyId = U.width = U.height = U.resizeId = 0;
    U.frame = null;
    U.running = U.dirty = U.held = false;
  };

  // the title bar moves the window, past the edges of the page too: only the point
  // taken stays in the page, so that the window can always be taken again
  U.z = 10;
  U.front = function(frame) { U.z += 1; frame.style.zIndex = U.z; };
  function movable(frame, head, stack) {
    var dx = 0, dy = 0, from = null;
    head.style.cssText += 'cursor:move;touch-action:none;user-select:none;';
    // a click anywhere in the window puts it above the others
    stack.addEventListener('pointerdown', function() { U.front(stack); }, true);
    head.onpointerdown = function(ev) {
      if (ev.button !== 0) { return; }
      if (ev.target.tagName === 'BUTTON') { return; }
      if (frame.uiBig) { return; }
      from = {x: ev.clientX, y: ev.clientY, dx: dx, dy: dy};
      try { head.setPointerCapture(ev.pointerId); } catch (e) {}
      ev.preventDefault();
    };
    head.onpointermove = function(ev) {
      if (!from) { return; }
      var width = document.documentElement.clientWidth, height = document.documentElement.clientHeight;
      var x = Math.max(0, Math.min(width - 1, ev.clientX)), y = Math.max(0, Math.min(height - 1, ev.clientY));
      dx = from.dx + x - from.x;
      dy = from.dy + y - from.y;
      frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
      if (frame.uiMoved) { frame.uiMoved(dx, dy); }
    };
    // after a change of size: moves the window so that its top left stays at left, top
    frame.uiPlace = function(left, top) {
      if (frame.uiBig) { return; }
      var r = frame.getBoundingClientRect();
      dx += left - r.left;
      dy += top - r.top;
      frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
      if (frame.uiMoved) { frame.uiMoved(dx, dy); }
    };
    frame.uiShift = function(x, y) {
      dx = x; dy = y;
      frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
    };
    frame.uiShift(0, 0);
    head.onpointerup = head.onpointercancel = function() { from = null; };
  }

  // minimize and maximize, as the windows of a desktop: before the close box
  U.minimized = [];
  function windowButtons(frame, head, close, sized) {
    var css = 'border:none;background:none;font-size:16px;cursor:pointer;color:#000;padding:0 4px;';
    var min = el('button', css, '−');
    var max = el('button', css, '□');
    min.setAttribute('data-ui', 'minimize');
    max.setAttribute('data-ui', 'maximize');
    min.title = 'Minimize';
    max.title = 'Maximize';
    head.insertBefore(min, close);
    head.insertBefore(max, close);
    var hidden = [], kept = null;
    function parts() {
      var all = [];
      for (var i = 0; i < frame.children.length; ++i) {
        if (frame.children[i] !== head) { all.push(frame.children[i]); }
      }
      return all;
    }
    frame.uiMinimize = function() {
      if (frame.uiSmall) {
        frame.uiSmall = false;
        for (var i = 0; i < hidden.length; ++i) { hidden[i].e.style.display = hidden[i].d; }
        hidden = [];
        frame.style.width = '';
        U.minimized.splice(U.minimized.indexOf(frame), 1);
        if (!frame.uiBig) { frame.uiPlace(kept.left, kept.top); }
        min.textContent = '−';
        min.title = 'Minimize';
        return;
      }
      var r = frame.getBoundingClientRect();
      kept = {left: r.left, top: r.top};
      var all = parts();
      for (var j = 0; j < all.length; ++j) {
        hidden.push({e: all[j], d: all[j].style.display});
        all[j].style.display = 'none';
      }
      frame.uiSmall = true;
      frame.style.width = '220px';
      U.minimized.push(frame);
      var slot = U.minimized.length - 1;
      if (!frame.uiBig) {
        frame.uiPlace(6 + 228 * slot, document.documentElement.clientHeight - frame.offsetHeight - 6);
      }
      min.textContent = '▭';
      min.title = 'Restore';
    };
    var styles = null;
    frame.uiMaximize = function() {
      if (frame.uiSmall) { frame.uiMinimize(); }
      if (frame.uiBig) {
        frame.uiBig = false;
        for (var i = 0; i < styles.length; ++i) { styles[i].e.style.cssText = styles[i].css; }
        max.textContent = '□';
        max.title = 'Maximize';
      } else {
        frame.uiBig = true;
        styles = [{e: frame, css: frame.style.cssText}];
        frame.style.position = 'fixed';
        frame.style.left = '0';
        frame.style.top = '0';
        frame.style.width = '100vw';
        frame.style.height = '100vh';
        frame.style.maxWidth = 'none';
        frame.style.transform = 'none';
        frame.style.borderRadius = '0';
        frame.style.display = 'flex';
        frame.style.flexDirection = 'column';
        frame.style.boxSizing = 'border-box';
        var all = parts();
        for (var j = 0; j < all.length; ++j) {
          if (all[j].uiBody) {
            styles.push({e: all[j], css: all[j].style.cssText});
            all[j].style.flex = '1 1 0';
            all[j].style.minHeight = '0';
          }
        }
        if (sized) { sized(styles); }
        max.textContent = '❐';
        max.title = 'Restore';
      }
      if (sized) { sized(null); }
    };
    min.onclick = function() { frame.uiMinimize(); };
    max.onclick = function() { frame.uiMaximize(); };
    head.ondblclick = function(ev) { if (ev.target.tagName !== 'BUTTON') { frame.uiMaximize(); } };
  }

  // ui-screen-window: screen opens in a window of the page, of the size asked, that
  // moves by its title bar, instead of over the whole page. Its close box is as quit!.
  // The page around it stays usable: the window of ui (an editor) can be typed in.
  U.screenAt = {dx: 0, dy: 0};
  U.screenFrame = function(title) {
    var back = el('div', 'position:fixed;left:0;top:0;right:0;bottom:0;display:flex;overflow:hidden;' +
                         'pointer-events:none;' + FONT);
    var box = el('div', BOX + 'overflow:hidden;pointer-events:auto;max-width:none;');
    var head = el('div', 'display:flex;gap:6px;align-items:center;padding:4px 8px;background:#cdd7e3;');
    var name = el('span', 'flex:1;font-weight:bold;overflow:hidden;white-space:nowrap;', title);
    var close = el('button', 'border:none;background:none;font-size:18px;cursor:pointer;color:#000;', '×');
    close.setAttribute('data-ui', 'screen-close');
    close.onclick = function() { if (context.sdl) { context.sdl.quit = 1; } };
    head.appendChild(name);
    head.appendChild(close);
    var body = el('div', 'display:flex;align-items:center;justify-content:center;background:#000;');
    body.uiBody = true;
    box.appendChild(head);
    box.appendChild(body);
    back.appendChild(box);
    movable(box, head, back);
    box.uiShift(U.screenAt.dx, U.screenAt.dy);   // where the last one was left
    box.uiMoved = function(x, y) { U.screenAt = {dx: x, dy: y}; };
    var host = {box: back, body: body, name: name, head: head, big: false};
    windowButtons(box, head, close, function() {
      host.big = !!box.uiBig;
      if (context.sdl && context.sdl.layout) { context.sdl.layout(); }
    });
    // beside the window of ui when there is one, so that a click puts either above
    if (U.root && U.root.isConnected) { U.root.appendChild(back); } else { document.body.appendChild(back); back.style.zIndex = 2050; }
    U.front(back);
    return host;
  };

  U.window = function(title) {
    if (typeof document === 'undefined') { return 0; }
    U.done();
    U.title = title;
    U.root = el('div', BACK + 'overflow:hidden;z-index:2000;background:rgba(0,0,0,0.4);' + FONT);
    var frame = el('div', BOX);
    var head = el('div', 'display:flex;gap:6px;align-items:center;padding:4px 8px;background:#cdd7e3;border-radius:6px 6px 0 0;');
    U.name = el('span', 'flex:1;font-weight:bold;overflow:hidden;white-space:nowrap;', title);
    var close = el('button', 'border:none;background:none;font-size:18px;cursor:pointer;color:#000;', '×');
    close.setAttribute('data-ui', 'close');
    close.onclick = function() { U.push(-1, 0, 0, 0); };
    head.appendChild(U.name);
    head.appendChild(close);
    movable(frame, head, frame);
    U.front(frame);
    U.frame = frame;
    U.bar = el('div', 'display:none;gap:2px;padding:2px 4px;border-bottom:1px solid #bbb;');
    U.body = el('div', COLUMN + 'padding:10px;align-items:stretch;');
    U.body.uiBody = true;
    var before = null;
    windowButtons(frame, head, close, function(styles) {
      if (styles) {
        // what grows with the window: the text boxes (and a box of code), the canvas
        for (var i = 0; i < U.body.children.length; ++i) {
          var e = U.body.children[i];
          if (e.uiGrow) { styles.push({e: e, css: e.style.cssText}); e.uiGrow(styles); }
        }
        return;
      }
      if (!U.resizeId) { return; }
      if (frame.uiBig) {
        before = {w: U.width, h: U.height};
        // the room left: below the last element, and right of what sits beside the canvas
        var used = 20, right = U.canvas.getBoundingClientRect().right, row = U.canvas.parentNode;
        for (var j = 0; j < U.body.children.length; ++j) { used += U.body.children[j].offsetHeight + 6; }
        if (row !== U.body) {
          for (var k = 0; k < row.children.length; ++k) { right = Math.max(right, row.children[k].getBoundingClientRect().right); }
        }
        U.resize(U.width + U.body.getBoundingClientRect().right - 10 - right, U.height + U.body.clientHeight - used);
      } else if (before) {
        U.resize(before.w, before.h);
      }
    });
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
      e.uiGrow = function() { e.style.flex = '1 1 0'; e.style.minHeight = '3em'; };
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

  // ---- ui-code: a text box for Forth, in colours, with the list of its words ----
  // The colours are drawn in a pre behind a text box whose letters are transparent.
  // No regular expressions and no backslash here: this text sits in a string of Forth
  // (no bar, no tilde) inside a string of JavaScript (no backslash, no backtick).
  var NL = String.fromCharCode(10), BSL = String.fromCharCode(92), BAR = String.fromCharCode(124);
  var TILDE = String.fromCharCode(126), QUOTE = String.fromCharCode(34);
  var KEYWORDS = {};
  ('if else then do ?do loop +loop begin until while repeat again case of endof endcase ' +
   'exit recurse leave unloop ; does> immediate [if] [else] [then] literal postpone ' +
   '[char] char [ ] { } -> to +to is').split(' ').forEach(function(k) { KEYWORDS[k] = 1; });
  var MAKERS = {};
  ('variable 2variable constant 2constant value create defer vocabulary ' +
   'fvariable fconstant field: +field').split(' ').forEach(function(k) { MAKERS[k] = 1; });
  var STRINGS = {};   // the words that read a text up to a closing character
  STRINGS['."'] = QUOTE; STRINGS['s"'] = QUOTE; STRINGS['z"'] = QUOTE; STRINGS['c"'] = QUOTE;
  STRINGS['abort"'] = QUOTE; STRINGS['r"'] = QUOTE; STRINGS['s' + BSL + QUOTE] = QUOTE;
  STRINGS['.('] = ')'; STRINGS['r' + BAR] = BAR; STRINGS['r' + TILDE] = TILDE;
  var COLOURS = {comment: 'color:#6a737d;font-style:italic;', string: 'color:#22863a;',
                 keyword: 'color:#d73a49;font-weight:bold;', maker: 'color:#d73a49;',
                 name: 'color:#6f42c1;font-weight:bold;text-decoration:underline;', number: 'color:#005cc5;'};
  function blank(c) { return c <= 32; }
  function isNumber(w) {
    var i = 0, digits = '0123456789';
    if (w.charAt(0) === '-') { i = 1; }
    var p = w.charAt(i);
    if (p === '$') { digits = '0123456789abcdef'; ++i; }
    else if (p === '#') { ++i; }
    else if (p === '%') { digits = '01'; ++i; }
    var seen = false;
    for (; i < w.length; ++i) {
      if (digits.indexOf(w.charAt(i)) < 0) { if (w.charAt(i) !== '.') { return false; } } else { seen = true; }
    }
    return seen;
  }
  // pieces of the text: [start, end, kind], and the words defined with :
  U.forthPieces = function(t) {
    var out = [], names = [], i = 0, n = t.length, next = '';
    function piece(a, b, kind) { out.push([a, b, kind]); }
    function upTo(from, ch) { var j = t.indexOf(ch, from); return j < 0 ? n : j + 1; }
    while (i < n) {
      while (i < n) { if (!blank(t.charCodeAt(i))) { break; } ++i; }
      if (i >= n) { break; }
      var a = i;
      while (i < n) { if (blank(t.charCodeAt(i))) { break; } ++i; }
      var w = t.slice(a, i), lw = w.toLowerCase();
      if (next) {
        piece(a, i, next);
        if (next === 'name') { if (lw !== ':noname') { names.push([a, w]); } }
        next = '';
        continue;
      }
      if (lw === BSL) { i = t.indexOf(NL, i); if (i < 0) { i = n; } piece(a, i, 'comment'); continue; }
      if (lw === '(') { i = upTo(i, ')'); piece(a, i, 'comment'); continue; }
      if (STRINGS[lw]) {
        var end = STRINGS[lw];
        i = upTo(i + 1, end);
        piece(a, i, lw === '.(' ? 'comment' : 'string');
        continue;
      }
      if (lw === ':') { piece(a, i, 'keyword'); next = 'name'; continue; }
      if (lw === '[char]') { piece(a, i, 'keyword'); next = 'string'; continue; }
      if (lw === 'char') { piece(a, i, 'keyword'); next = 'string'; continue; }
      if (MAKERS[lw]) { piece(a, i, 'maker'); next = 'name'; continue; }
      if (KEYWORDS[lw]) { piece(a, i, 'keyword'); continue; }
      if (isNumber(lw)) { piece(a, i, 'number'); continue; }
    }
    return {pieces: out, names: names};
  };
  U.code = function() {
    if (!U.body) { U.window('Lugforth'); }
    var MONO = 'font:13px/1.4 monospace;padding:4px 6px;margin:0;border:1px solid transparent;' +
               'white-space:pre;tab-size:3;box-sizing:border-box;letter-spacing:0;';
    var all = el('div', 'display:flex;gap:6px;align-items:stretch;min-height:0;');
    // the list scrolls: out of the flow, it never makes the box taller than the text
    var side = el('div', 'position:relative;width:9em;flex:none;');
    side.appendChild(el('div', 'font-size:12px;color:#444;', 'Words'));
    var list = el('div', 'position:absolute;left:0;right:0;top:18px;bottom:0;overflow:auto;' +
                         'background:#fff;border:1px solid #999;font:12px monospace;');
    list.setAttribute('data-ui', 'code-words');
    side.appendChild(list);
    var area = el('div', 'position:relative;flex:1;min-width:0;background:#fff;border:1px solid #999;');
    var pre = el('pre', MONO + 'position:absolute;left:0;top:0;right:0;bottom:0;overflow:hidden;' +
                        'color:#000;pointer-events:none;');
    var ta = el('textarea', MONO + 'position:relative;display:block;width:min(46em,70vw);height:20em;' +
                            'background:transparent;color:transparent;caret-color:#000;resize:vertical;outline:none;');
    ta.wrap = 'off';
    ta.spellcheck = false;
    ta.setAttribute('autocapitalize', 'off');
    ta.setAttribute('autocomplete', 'off');
    ta.setAttribute('data-ui', 'code');
    area.appendChild(pre);
    area.appendChild(ta);
    all.appendChild(side);
    all.appendChild(area);
    var shown = null;
    function draw() {
      shown = null;
      var t = ta.value, made = U.forthPieces(t), at = 0;
      var f = document.createDocumentFragment();
      made.pieces.forEach(function(p) {
        if (p[0] > at) { f.appendChild(document.createTextNode(t.slice(at, p[0]))); }
        f.appendChild(el('span', COLOURS[p[2]], t.slice(p[0], p[1])));
        at = p[1];
      });
      f.appendChild(document.createTextNode(t.slice(at) + NL + ' '));   // the last empty line
      pre.textContent = '';
      pre.appendChild(f);
      pre.scrollTop = ta.scrollTop;
      pre.scrollLeft = ta.scrollLeft;
      list.textContent = '';
      made.names.forEach(function(d) {
        var item = el('div', 'padding:1px 4px;cursor:pointer;white-space:nowrap;overflow:hidden;', d[1]);
        item.setAttribute('data-ui', 'code-word');
        item.onmouseenter = function() { item.style.background = '#cdd7e3'; };
        item.onmouseleave = function() { item.style.background = ''; };
        item.onclick = function() {   // to the definition: its line at the top, the name selected
          var line = t.slice(0, d[0]).split(NL).length - 1;
          ta.focus();
          ta.setSelectionRange(d[0], d[0] + d[1].length);
          ta.scrollTop = line * parseFloat(getComputedStyle(ta).lineHeight);
          pre.scrollTop = ta.scrollTop;
        };
        list.appendChild(item);
      });
    }
    ta.uiRefresh = draw;
    ta.addEventListener('input', function() {
      if (!shown) { shown = requestAnimationFrame(draw); }
    });
    ta.addEventListener('scroll', function() { pre.scrollTop = ta.scrollTop; pre.scrollLeft = ta.scrollLeft; });
    // Tab puts spaces rather than leaving the box
    ta.addEventListener('keydown', function(ev) {
      if (ev.key !== 'Tab') { return; }
      if (ev.shiftKey) { return; }
      ev.preventDefault();
      ta.setRangeText('   ', ta.selectionStart, ta.selectionEnd, 'end');
      draw();
    });
    all.uiGrow = function(styles) {
      styles.push({e: ta, css: ta.style.cssText});
      all.style.flex = '3 1 0';
      ta.style.width = '100%';
      ta.style.height = '100%';
      ta.style.resize = 'none';
    };
    U.box[U.box.length - 1].appendChild(all);
    U.widgets.push(ta);
    ta.uiHandle = all.uiHandle = U.widgets.length;
    draw();
    return U.widgets.length;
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
    if (e.tagName === 'TEXTAREA') { e.value = text; if (e.uiRefresh) { e.uiRefresh(); } return; }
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

  // A text file: to open, one chosen by the user, its text given to Forth (empty when
  // cancelled); to save, a name asked, then the text downloaded under it.
  U.textOpen = function() {
    var input = el('input', 'font:inherit;');
    input.type = 'file';
    input.accept = '.fs,.fth,.f,.4th,.fb,.txt,text/*';
    input.setAttribute('data-ui', 'file');
    var close = dialog('Choose a text file', [['Cancel', function() { U.reply(''); return 0; }]], input);
    input.onchange = function() {
      var file = input.files[0];
      if (!file) { return; }
      file.text().then(function(text) {
        U.reply(text);
        close(0);
      }, function() { U.reply(''); close(0); });
    };
    U.reply('');
  };
  U.textSave = function(text) {
    var input = el('input', 'font:inherit;');
    input.type = 'text';
    input.value = 'live.fs';
    input.setAttribute('data-ui', 'save-name');
    dialog('Name of the file (it will be downloaded)',
           [['Cancel', function() { return 0; }],
            ['Save', function() {
              var name = input.value.split('/').pop();
              if (!name) { return 0; }
              var a = document.createElement('a');
              var url = URL.createObjectURL(new Blob([text], {type: 'text/plain'}));
              a.href = url;
              a.download = name;
              document.body.appendChild(a);
              a.click();
              a.remove();
              setTimeout(function() { URL.revokeObjectURL(url); }, 1000);
              return -1;
            }]], input);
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
      var x = Math.floor((ev.clientX - r.left) * U.width / r.width);   // its size of now
      var y = Math.floor((ev.clientY - r.top) * U.height / r.height);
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
  // ---- A canvas that follows the size of the window: a grip at its bottom right ----
  U.resize = function(w, h) {
    if (!U.pixels) { return; }
    if (!U.resizeId) { return; }
    w = Math.max(1, Math.min(4096, Math.round(w)));
    h = Math.max(1, Math.min(4096, Math.round(h)));
    if (w === U.width) { if (h === U.height) { return; } }
    var made = U.ctx.createImageData(w, h);
    made.data.fill(255);
    var saved = new Uint8ClampedArray(made.data);
    var bytes = 4 * Math.min(w, U.width);
    for (var y = 0; y < Math.min(h, U.height); ++y) {
      made.data.set(U.pixels.data.subarray(4 * y * U.width, 4 * y * U.width + bytes), 4 * y * w);
      saved.set(U.kept.subarray(4 * y * U.width, 4 * y * U.width + bytes), 4 * y * w);
    }
    var r = U.frame.getBoundingClientRect();
    U.canvas.width = w;
    U.canvas.height = h;
    U.canvas.style.width = w + 'px';
    U.canvas.style.height = h + 'px';
    if (U.root.isConnected) { U.frame.uiPlace(r.left, r.top); }
    U.pixels = made;
    U.kept = saved;
    U.width = w;
    U.height = h;
    U.ctx.putImageData(made, 0, 0);
    U.dirty = false;
    for (var i = 0; i < U.queue.length; ++i) {
      if (U.queue[i].id === U.resizeId) { if (!U.queue[i].mouse) { return; } }
    }
    U.push(U.resizeId, 0, 0, 0);
  };
  U.onResize = function(id) {
    var c = U.canvas;
    if (!c) { return; }
    if (U.resizeId) { U.resizeId = id; return; }
    U.resizeId = id;
    c.style.maxWidth = 'none';
    c.style.alignSelf = 'center';
    c.style.width = U.width + 'px';
    c.style.height = U.height + 'px';
    U.frame.style.maxWidth = 'none';
    U.frame.style.position = 'relative';
    var grip = el('div', 'position:absolute;right:0;bottom:0;width:18px;height:18px;cursor:nwse-resize;' +
                  'touch-action:none;border-radius:0 0 6px 0;background:' +
                  'repeating-linear-gradient(135deg,transparent 0 3px,#666 3px 4px);' +
                  'clip-path:polygon(100% 0,100% 100%,0 100%);');
    grip.setAttribute('data-ui', 'grip');
    var from = null;
    grip.onpointerdown = function(ev) {
      if (ev.button !== 0) { return; }
      // up to the edges of the page: the grip stays where it can be taken again
      var r = U.frame.getBoundingClientRect(), page = document.documentElement;
      from = {x: ev.clientX, y: ev.clientY, w: U.width, h: U.height,
              most: U.width + Math.max(0, page.clientWidth - r.right),
              tallest: U.height + Math.max(0, page.clientHeight - r.bottom)};
      try { grip.setPointerCapture(ev.pointerId); } catch (e) {}
      ev.preventDefault();
    };
    grip.onpointermove = function(ev) {
      if (!from) { return; }
      U.resize(Math.max(160, Math.min(from.most, from.w + ev.clientX - from.x)),
               Math.max(160, Math.min(from.tallest, from.h + ev.clientY - from.y)));
    };
    grip.onpointerup = grip.onpointercancel = function() { from = null; };
    U.frame.appendChild(grip);
    // a narrow screen: the canvas starts at what fits
    var room = document.documentElement.clientWidth - 24;
    if (U.width > room) { U.resize(room, U.height * room / U.width); }
  };

  // ---- A filled polygon with smooth edges, as ports/iup/canvas.h ----
  U.polygon = function(points) {   // x y pairs, in sixteenths of a pixel
    var n = points.length >> 1;
    if (!U.pixels) { return; }
    if (n < 3) { return; }
    var top = points[1], bottom = points[1], left = points[0], right = points[0];
    for (var i = 1; i < n; ++i) {
      left = Math.min(left, points[2 * i]);
      right = Math.max(right, points[2 * i]);
      top = Math.min(top, points[2 * i + 1]);
      bottom = Math.max(bottom, points[2 * i + 1]);
    }
    var y0 = Math.max(0, Math.floor(top / 16)), y1 = Math.min(U.height - 1, Math.floor(bottom / 16));
    var x0 = Math.max(0, Math.floor(left / 16)), x1 = Math.min(U.width - 1, Math.floor(right / 16));
    if (x0 > x1) { return; }
    var cover = new Uint8Array(U.width), d = U.pixels.data;
    var r = (U.ink >> 16) & 255, g = (U.ink >> 8) & 255, b = U.ink & 255;
    for (var y = y0; y <= y1; ++y) {
      cover.fill(0, x0, x1 + 1);
      for (var s = 0; s < 4; ++s) {
        var sy = 16 * y + 2 + 4 * s, xs = [];
        for (var i = 0, j = n - 1; i < n; j = i++) {
          var ax = points[2 * i], ay = points[2 * i + 1], bx = points[2 * j], by = points[2 * j + 1];
          if ((ay > sy) !== (by > sy)) { xs.push(ax + Math.trunc((sy - ay) * (bx - ax) / (by - ay))); }
        }
        xs.sort(function(p, q) { return p - q; });
        for (var k = 0; k + 1 < xs.length; k += 2) {
          var from = Math.max(0, xs[k]), to = Math.min(16 * U.width, xs[k + 1]);
          for (var x = Math.floor(from / 16); 16 * x < to; ++x) {
            cover[x] += Math.min(to, 16 * x + 16) - Math.max(from, 16 * x);
          }
        }
      }
      for (var x = x0; x <= x1; ++x) {
        var c = cover[x];
        if (!c) { continue; }
        var o = 4 * (y * U.width + x);
        d[o] = Math.floor((d[o] * (64 - c) + r * c + 32) / 64);
        d[o + 1] = Math.floor((d[o + 1] * (64 - c) + g * c + 32) / 64);
        d[o + 2] = Math.floor((d[o + 2] * (64 - c) + b * c + 32) / 64);
        d[o + 3] = 255;
      }
    }
    U.dirty = true;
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
JSWORD: ui-code { -- w }
  return context.ui.code();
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
JSWORD: ui-js-text-open { }
  context.ui.textOpen();
~
JSWORD: ui-js-text-save { a n }
  context.ui.textSave(new TextDecoder().decode(u8.slice(a, a + n)));
~
JSWORD: ui-screen-window { f }
  context.screenHost = f ? function(title) { return context.ui.screenFrame(title); } : null;
~
JSWORD: ui-screen-fullscreen { f }
  context.screenFull = f ? true : false;
~
JSWORD: ui-screen-stop { }
  var e = context.ui.get(context.ui.last());
  if (e) { e.addEventListener('click', function() { if (context.sdl) { if (context.sdl.open) { context.sdl.quit = 1; } } }); }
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
JSWORD: ui-polygon { a n }
  if (n >= 3) {
    if (n <= 256) { context.ui.polygon(i32.subarray(a >> 2, (a >> 2) + 2 * n)); }
  }
~
JSWORD: ui-js-on-resize { id }
  context.ui.onResize(id);
~
JSWORD: ui-canvas-size { -- w h }
  return [context.ui.width, context.ui.height];
~
JSWORD: ui-test-resize { w h }
  context.ui.resize(w, h);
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
( a text of any length: the buffer grows in the dictionary, doubling, when one is longer )
( than it; only what the dictionary has no room for is cut, and then it is said )
32768 value ui-text-max
create ui-text-buf0 32768 allot
ui-text-buf0 value ui-text-buf
: ui-room ( n -- )   \ ui-text-buf holds n bytes, if the dictionary has room
   dup ui-text-max > if
     ui-text-max 2* max  remaining 65536 - min
     dup ui-text-max > if  here to ui-text-buf  dup allot  to ui-text-max  exit then
   then drop ;
: ui-copy ( -- a n )
   ui-js-reply-length dup ui-room
   ui-text-buf ui-text-max ui-js-copy
   tuck > if ." ui: text cut to " dup . ." bytes, the dictionary is full" cr then
   ui-text-buf swap ;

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
\ the canvas follows the size of the window, and xt runs when its size changed
: ui-onresize ( xt -- )   ui-id ui-js-on-resize ;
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
\ the text of a file the user chooses (copy it to keep it), n 0 when cancelled
: ui-text-open ( -- a n )   ui-js-text-open ui-wait ui-copy ;
\ asks a name and writes the text a n under it (here: downloads it); false when cancelled
: ui-text-save ( a n -- f )   ui-js-text-save ui-wait ui-js-answer ;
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
| ['] evaluate with-layers ;

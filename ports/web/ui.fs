\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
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
\ ports/posix/ui.fs (docs/en/10_UI.md). The window is made of elements of the page; as on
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

  // win: the window the event comes from; its own when not said
  U.push = function(id, mouse, x, y, win) {
    if (win === undefined) { win = U.cur; }
    var last = U.queue[U.queue.length - 1];
    if (mouse === 7 && last && last.mouse === 7 && last.id === id && last.win === win) {
      last.x = x; last.y = y; return;   // the mouse hovering: only where it is now matters
    }
    if (U.queue.length < 256) { U.queue.push({id: id, mouse: mouse, x: x, y: y, win: win}); }
  };

  // ---- Several windows. The state of the window being built, or whose action runs, is in
  // the fields of U (the code that builds and draws knows one window); the others keep
  // theirs in U.wins. A window is a number from 0; U.use swaps them, as lugiup.c. ----
  var FIELDS = ['root', 'frame', 'stack', 'body', 'bar', 'box', 'menus', 'name', 'title', 'canvas', 'ctx',
                'width', 'height', 'pixels', 'kept', 'dirty', 'keyId', 'canvasId', 'resizeId', 'held',
                'shown', 'big', 'keysId'];
  U.wins = []; U.used = []; U.cur = 0; U.mainWin = -1; U.active = 0;
  U.use = function(i) {
    if (i === U.cur) { return; }
    if (!(i >= 0)) { return; }
    var from = U.wins[U.cur] = U.wins[U.cur] ? U.wins[U.cur] : {};
    FIELDS.forEach(function(f) { from[f] = U[f]; });
    var to = U.wins[i] ? U.wins[i] : {};
    FIELDS.forEach(function(f) { U[f] = to[f] !== undefined ? to[f] : null; });
    U.cur = i;
  };
  U.field = function(i, f) { return i === U.cur ? U[f] : (U.wins[i] ? U.wins[i][f] : null); };
  function blank() {   // the fields of a window that is not there
    U.root = U.body = U.bar = U.canvas = U.ctx = U.pixels = U.kept = U.frame = U.stack = U.name = null;
    U.keyId = U.keysId = U.width = U.height = U.resizeId = U.canvasId = 0;
    U.box = []; U.menus = [];
    U.dirty = U.held = U.shown = U.big = false;
  }
  function forget() {   // the current window, shown or not
    var win = U.cur;
    U.closeMenus();
    if (U.root) { U.root.remove(); }
    for (var id in U.timers) {
      if (U.timers[id].win === win) { clearTimeout(U.timers[id].t); delete U.timers[id]; }
    }
    U.queue = U.queue.filter(function(e) { return e.win !== win; });
    if (U.frame) {
      var m = U.minimized.indexOf(U.frame);
      if (m >= 0) { U.minimized.splice(m, 1); }
    }
    blank();
    U.used[win] = false;
    if (U.hostWin === win) {   // the windows inside the desktop go with it
      U.areaEl = null;
      U.hostWin = -1;
      for (var i = 0; i < U.used.length; ++i) { if (U.used[i] && U.field(i, 'frame') && U.field(i, 'frame').uiInner) { U.close(i); } }
    }
    if (U.mainWin === win) { U.mainWin = -1; }
    if (U.active === win) { U.active = U.mainWin >= 0 ? U.mainWin : 0; }
  }
  U.close = function(win) {   // forgets that window
    if (!U.used[win]) { return; }
    var was = U.cur;
    U.use(win);
    forget();
    U.use(was);
  };
  U.done = function() {   // forgets every window, shown or not
    for (var i = 0; i < U.used.length; ++i) {
      if (U.used[i]) { U.use(i); forget(); }
    }
    window.removeEventListener('keydown', U.onKey, true);
    window.removeEventListener('keypress', U.swallow, true);
    window.removeEventListener('keyup', U.onKeyUp, true);
    for (var id in U.timers) { clearTimeout(U.timers[id].t); }
    U.widgets = []; U.timers = {}; U.queue = []; U.darkId = 0;
    U.wins = []; U.used = []; U.cur = 0; U.mainWin = -1; U.active = 0;
    U.areaEl = null; U.hostWin = -1;
    blank();
    U.running = false;
  };
  // ---- Dark mode: a filter on the boxes of the windows (canvases and pictures turned back, so
  // that a program draws its own colours), a button at the top right of each title bar. The
  // choice is kept in localStorage (lugui-dark), else the page follows the system. ----
  U.dark = false; U.darkId = 0; U.darkButtons = [];
  try {
    var saved = localStorage.getItem('lugui-dark');
    U.dark = saved === null ? !!(window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches) : saved === '1';
  } catch (e) { }
  (function() {
    // The elements of a window are turned one by one (a filter over the whole box, with the canvas
    // and the code turned back, loses the vivid colours: they leave the range of the filter). A canvas
    // and the code box (class lugkeep) are never under a filter, so they show their own colours.
    var flip = '{filter:invert(1) hue-rotate(180deg);}';
    var keep = ':not(:has(canvas,.lugkeep)):not(canvas):not(.lugkeep)';
    var st = document.createElement('style');
    st.textContent = 'html.lugdark .lugbox{background:#1c1c1c !important;border-color:#666 !important;box-shadow:none !important;}' +
      'html.lugdark .lugbox>*' + keep + ':not(.lugbody),' +
      'html.lugdark .lugbody>*' + keep + ',' +
      'html.lugdark .lugbody :has(canvas,.lugkeep)>*' + keep + flip +
      'html.lugdark .lugbox .lugnote{color:#ccc !important;}' +
      // a filter makes a box of its own: the menus open from the bar and from a picture button
      // must stay above what comes after them
      'html.lugdark .lugbar,html.lugdark .lugbody>:has([data-ui=picture-menu]){position:relative;z-index:50;}';
    document.head.appendChild(st);
    document.documentElement.classList.toggle('lugdark', U.dark);
  })();
  U.setDark = function(f, user) {
    U.dark = !!f;
    document.documentElement.classList.toggle('lugdark', U.dark);
    try { localStorage.setItem('lugui-dark', U.dark ? '1' : '0'); } catch (e) { }
    U.darkButtons = U.darkButtons.filter(function(b) { return b.isConnected; });
    U.darkButtons.forEach(function(b) { b.textContent = U.dark ? '☀' : '☾'; });
    if (user && U.darkId) { U.push(U.darkId, 0, 0, 0, U.mainWin >= 0 ? U.mainWin : 0); }
  };
  U.darkButton = function() {
    var b = el('button', 'border:none;background:none;font-size:15px;cursor:pointer;color:#000;padding:0 4px;', U.dark ? '☀' : '☾');
    b.title = 'Dark mode';
    b.setAttribute('data-ui', 'dark');
    b.onclick = function() { U.setDark(!U.dark, true); };
    U.darkButtons.push(b);
    return b;
  };
  U.frontWin = function(win) {   // above the others, and no longer minimized
    if (!U.used[win]) { return; }
    var frame = U.field(win, 'frame'), stack = U.field(win, 'stack');
    if (!frame) { return; }
    if (frame.uiSmall) { frame.uiMinimize(); }
    U.front(stack);
    U.active = win;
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
    // the title bar never goes above the page (or the desktop): it could not be taken again
    function topLimit() {
      return frame.uiInner && frame.parentNode ? frame.parentNode.getBoundingClientRect().top : 0;
    }
    function keepTop() {
      var over = topLimit() - frame.getBoundingClientRect().top;
      if (over > 0) { dy += over; frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)'; }
    }
    frame.uiKeepTop = function() { if (!frame.uiBig) { keepTop(); if (frame.uiMoved) { frame.uiMoved(dx, dy); } } };
    head.onpointermove = function(ev) {
      if (!from) { return; }
      var width = document.documentElement.clientWidth, height = document.documentElement.clientHeight;
      var x = Math.max(0, Math.min(width - 1, ev.clientX)), y = Math.max(0, Math.min(height - 1, ev.clientY));
      dx = from.dx + x - from.x;
      dy = from.dy + y - from.y;
      frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
      frame.uiBack = null;   // moved by hand: no place to go back to after a restore
      keepTop();
      if (frame.uiMoved) { frame.uiMoved(dx, dy); }
    };
    // after a change of size: moves the window so that its top left stays at left, top
    frame.uiPlace = function(left, top) {
      if (frame.uiBig) { return; }
      var r = frame.getBoundingClientRect();
      dx += left - r.left;
      dy += top - r.top;
      frame.style.transform = 'translate(' + dx + 'px,' + dy + 'px)';
      keepTop();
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
    head.insertBefore(U.darkButton(), min);
    var hidden = [], kept = null;
    function parts() {
      var all = [];
      for (var i = 0; i < frame.children.length; ++i) {
        if (frame.children[i] !== head) { all.push(frame.children[i]); }
      }
      return all;
    }
    frame.uiMinimize = function() {
      if (frame.uiInner) {   // inside the desktop: hidden, its button of the bar brings it back
        frame.uiSmall = !frame.uiSmall;
        frame.style.visibility = frame.uiSmall ? 'hidden' : '';
        return;
      }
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
      frame.uiBack = null;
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
        // where it was: the canvas, still big when restored, shrinks later (U.resize) and
        // would keep the top left of the restored window too tall for the page, out of it
        var was = frame.getBoundingClientRect();
        frame.uiBack = {left: was.left, top: was.top};
        styles = [{e: frame, css: frame.style.cssText}];
        frame.style.position = frame.uiInner ? 'absolute' : 'fixed';   // inner: the whole desktop
        frame.style.left = '0';
        frame.style.top = '0';
        frame.style.width = frame.uiInner ? '100%' : '100vw';
        frame.style.height = frame.uiInner ? '100%' : '100vh';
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
      if (!frame.uiBig) {
        if (frame.uiBack) { frame.uiPlace(frame.uiBack.left, frame.uiBack.top); }
        frame.uiKeepTop();
      }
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
    if (U.areaEl && U.areaEl.isConnected) {   // inside the desktop
      back.style.position = 'absolute';
      U.areaEl.appendChild(back);
      U.screenHead = head;
      U.titlePaint(head);
    } else if (U.root && U.root.isConnected) { U.root.appendChild(back); } else { document.body.appendChild(back); back.style.zIndex = 2050; }
    U.front(back);
    return host;
  };

  U.window = function(title) {
    if (typeof document === 'undefined') { return 0; }
    var slot = 0;   // a free number; the other windows stay as they are
    while (U.used[slot]) { ++slot; }
    if (slot >= 16) { return 0; }
    U.use(slot);
    blank();
    U.used[slot] = true;
    U.title = title;
    // the first window shown darkens the page; the next ones sit above it, the page around
    // them still taken by the first
    var beside = U.mainWin >= 0;
    var inner = !!(U.areaEl && U.used[U.hostWin]);   // a window of the desktop: inside its area
    U.root = el('div', BACK + 'overflow:hidden;z-index:2000;background:rgba(0,0,0,0.4);' + FONT);
    if (beside) {
      U.root.style.background = 'transparent';
      U.root.style.pointerEvents = 'none';
    }
    var frame = el('div', BOX);
    frame.className = inner ? 'lugin' : 'lugbox';   // a window of the desktop: turned with its area
    if (inner) {
      U.root.style.position = 'absolute';
      U.root.style.zIndex = '';
      var shown = 0;
      for (var w = 0; w < U.used.length; ++w) { if (w !== slot && U.used[w] && U.field(w, 'frame') && U.field(w, 'frame').uiInner) { ++shown; } }
      frame.style.margin = '0';
      frame.style.position = 'absolute';
      frame.style.left = (24 + 28 * (shown % 10)) + 'px';
      frame.style.top = (16 + 28 * (shown % 10)) + 'px';
      frame.style.maxWidth = 'calc(100% - 8px)';
      frame.uiInner = true;
    }
    var head = el('div', 'display:flex;gap:6px;align-items:center;padding:4px 8px;background:#cdd7e3;border-radius:6px 6px 0 0;');
    U.name = el('span', 'flex:1;font-weight:bold;overflow:hidden;white-space:nowrap;', title);
    var close = el('button', 'border:none;background:none;font-size:18px;cursor:pointer;color:#000;', '×');
    close.setAttribute('data-ui', 'close');
    close.onclick = function() { U.push(-1, 0, 0, 0, slot); };
    head.appendChild(U.name);
    head.appendChild(close);
    frame.uiHead = head;
    U.stack = beside ? U.root : frame;
    if (beside) { frame.style.pointerEvents = 'auto'; }
    movable(frame, head, U.stack);
    frame.addEventListener('pointerdown', function() { U.active = slot; }, true);
    U.front(U.stack);
    U.frame = frame;
    U.bar = el('div', 'display:none;gap:2px;padding:2px 4px;border-bottom:1px solid #bbb;');
    U.bar.className = 'lugbar';
    U.body = el('div', COLUMN + 'padding:10px;align-items:stretch;');
    U.body.uiBody = true;
    U.body.className = 'lugbody';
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
    var win = U.cur;
    e.addEventListener(name, function() { U.push(id, 0, 0, 0, win); });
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
  // The colours of ui-code (ui-code-theme!), the schemes of writhdeck: 0 default, 1 colorforth,
  // 2 light, 3 solarized; then 4 colorforth and 5 solarized for a light paper (solarized light).
  // Each: paper, text, comment, string, word, number, name.
  var THEMES = [
    ['#1e1e1e', '#d0d0d0', '#808080', '#d7af87', '#5fafff', '#af87ff', '#87d787'],
    ['#000000', '#00ff00', '#eeeeee', '#00ffff', '#ffff00', '#ff00ff', '#ff0000'],
    ['#ffffff', '#000000', '#808080', '#af5f00', '#005faf', '#870087', '#008700'],
    ['#002b36', '#839496', '#8a8a8a', '#00afaf', '#5f8700', '#0087ff', '#d75f00'],
    ['#ffffff', '#007000', '#606060', '#008b8b', '#a67c00', '#b000b0', '#d00000'],
    ['#fdf6e3', '#657b83', '#93a1a1', '#2aa198', '#859900', '#268bd2', '#cb4b16']];
  U.codeTheme = 0;
  function codeStyle(kind) {
    var t = THEMES[U.codeTheme];
    if (kind === 'comment') { return 'color:' + t[2] + ';font-style:italic;'; }
    if (kind === 'string') { return 'color:' + t[3] + ';'; }
    if (kind === 'keyword') { return 'color:' + t[4] + ';font-weight:bold;'; }
    if (kind === 'maker') { return 'color:' + t[4] + ';'; }
    if (kind === 'name') { return 'color:' + t[6] + ';font-weight:bold;text-decoration:underline;'; }
    return 'color:' + t[5] + ';';
  }
  U.codeSize = 10;   // points, ui-code-size!
  U.setCodeSize = function(n) {
    if (!(n >= 6 && n <= 48)) { return; }
    U.codeSize = n;
    U.widgets.forEach(function(w) { if (w && w.uiSize) { w.uiSize(); } });
  };
  U.setCodeWrap = function(f) {
    U.codeWrap = f;
    U.widgets.forEach(function(w) { if (w && w.uiWrap) { w.uiWrap(f); } });
  };
  U.setCodeTheme = function(n) {
    if (!(n >= 0 && n < THEMES.length)) { return; }
    U.codeTheme = n;
    U.widgets.forEach(function(w) { if (w && w.uiTheme) { w.uiTheme(); } });
  };
  function spaceCode(c) { return c <= 32; }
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
      while (i < n) { if (!spaceCode(t.charCodeAt(i))) { break; } ++i; }
      if (i >= n) { break; }
      var a = i;
      while (i < n) { if (spaceCode(t.charCodeAt(i))) { break; } ++i; }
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
    var note = el('div', 'font-size:12px;color:#444;', 'Words');
    note.className = 'lugnote';
    side.appendChild(note);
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
    all.className = 'lugkeep';   // dark mode does not turn the colours of the scheme
    all.appendChild(side);
    all.appendChild(area);
    var shown = null;
    function draw() {
      shown = null;
      var t = ta.value, made = U.forthPieces(t), at = 0;
      var f = document.createDocumentFragment();
      made.pieces.forEach(function(p) {
        if (p[0] > at) { f.appendChild(document.createTextNode(t.slice(at, p[0]))); }
        f.appendChild(el('span', codeStyle(p[2]), t.slice(p[0], p[1])));
        at = p[1];
      });
      f.appendChild(document.createTextNode(t.slice(at) + NL + ' '));   // the last empty line
      pre.textContent = '';
      pre.appendChild(f);
      // wrapped, the scroll bar of the text takes room: the colours leave the same
      pre.style.right = ta.wrap === 'soft' ? Math.max(0, ta.offsetWidth - ta.clientWidth - 2) + 'px' : '0';
      pre.scrollTop = ta.scrollTop;
      pre.scrollLeft = ta.scrollLeft;
      list.textContent = '';
      made.names.forEach(function(d) {
        var item = el('div', 'padding:1px 4px;cursor:pointer;white-space:nowrap;overflow:hidden;', d[1]);
        item.setAttribute('data-ui', 'code-word');
        item.onmouseenter = function() { item.style.background = 'rgba(128,128,128,0.35)'; };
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
    ta.uiList = function(f) { side.style.display = f ? '' : 'none'; };   // ui-visible! on the box
    ta.uiWrap = function(f) {   // ui-code-wrap!: both layers must break at the same places
      ta.wrap = f ? 'soft' : 'off';
      ta.style.whiteSpace = pre.style.whiteSpace = f ? 'pre-wrap' : 'pre';
      ta.style.overflowWrap = pre.style.overflowWrap = f ? 'break-word' : 'normal';
      draw();
    };
    if (U.codeWrap) { ta.uiWrap(true); }
    ta.uiSize = function() {   // 13px, 1.4 high is 10 points
      var px = Math.round(U.codeSize * 1.3) + 'px/1.4 monospace';
      ta.style.font = px; pre.style.font = px;
      pre.scrollTop = ta.scrollTop;
    };
    ta.uiSize();
    ta.uiTheme = function() {
      var t = THEMES[U.codeTheme];
      area.style.background = t[0]; list.style.background = t[0]; list.style.color = t[1];
      pre.style.color = t[1]; ta.style.caretColor = t[1];
      draw();
    };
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
    ta.uiTheme();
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


  // ---- More widgets: frame, radio group, tabs, spin box, progress bar, switch, tree, table ----
  var radios = 0;
  U.titledFrame = function(text) {
    var e = el('fieldset', COLUMN + 'margin:0;padding:6px 8px;border:1px solid #aaa;border-radius:3px;');
    e.appendChild(el('legend', 'padding:0 4px;', text));
    e.setAttribute('data-ui', 'frame');
    U.add(e);
    U.box.push(e);
  };
  U.split = function() {   // two boxes side by side with a bar between: the first takes what the second leaves
    var e = el('div', 'display:flex;flex-direction:row;align-items:stretch;gap:0;align-self:stretch;width:100%;');
    e.setAttribute('data-ui', 'split');
    U.add(e);
    U.box.push(e);
  };
  U.splitEnd = function() {
    var e = U.box.length > 1 ? U.box.pop() : null;
    if (!e) { return; }
    var a = e.children[0];
    var b = e.children[1];
    if (!(a && b)) { return; }
    var bar = el('div', 'flex:0 0 6px;margin:0 2px;cursor:col-resize;background:#c4c4c4;border-radius:3px;touch-action:none;');
    bar.setAttribute('data-ui', 'bar');
    e.insertBefore(bar, b);
    a.style.flex = '1 1 0';
    a.style.minWidth = '40px';
    b.style.flex = '0 0 auto';
    b.style.minWidth = '40px';
    b.style.overflow = 'hidden';
    var setWidth = function(w) {   // the width of the second box
      var r = e.getBoundingClientRect();
      var max = r.width - 56;
      if (w > max) { w = max; }
      if (w < 40) { w = 40; }
      b.style.flex = '0 0 auto';
      b.style.width = w + 'px';
    };
    bar.onpointerdown = function(ev) {
      ev.preventDefault();
      bar.setPointerCapture(ev.pointerId);
      var move = function(ev2) { setWidth(e.getBoundingClientRect().right - ev2.clientX - 5); };
      var up = function() {
        bar.removeEventListener('pointermove', move);
        bar.removeEventListener('pointerup', up);
      };
      bar.addEventListener('pointermove', move);
      bar.addEventListener('pointerup', up);
    };
    e.uiGetValue = function() {   // thousandths of the width for the first box
      var r = e.getBoundingClientRect();
      return r.width ? Math.round(a.getBoundingClientRect().width * 1000 / r.width) : 0;
    };
    e.uiSetValue = function(v) { setWidth(e.getBoundingClientRect().width * (1000 - v) / 1000 - 8); };
    b.uiOnShow = function(f) { bar.style.display = f ? '' : 'none'; };
  };
  U.radio = function() {
    var e = el('div', COLUMN);
    e.uiGroup = 'lugradio' + (++radios);
    e.setAttribute('data-ui', 'radio');
    U.add(e);
    U.box.push(e);
  };
  U.option = function(text) {   // a radio button of the group being filled
    var e = el('label', ROW);
    var box = el('input', '');
    box.type = 'radio';
    box.name = 'lugradio0';
    if (U.box[U.box.length - 1].uiGroup) { box.name = U.box[U.box.length - 1].uiGroup; }
    e.appendChild(box);
    e.appendChild(el('span', '', text));
    e.uiBox = box;
    return U.add(e);
  };
  U.tabStack = [];
  U.tabs = function() {
    var e = el('div', COLUMN + 'gap:0;border:1px solid #aaa;background:#f6f6f6;');
    var head = el('div', 'display:flex;flex-wrap:wrap;background:#e0e0e0;border-bottom:1px solid #aaa;');
    e.appendChild(head);
    e.uiHead = head;
    e.uiPages = [];
    e.uiSel = 0;
    e.uiEvent = 'uichange';
    e.uiSelect = function(i) {
      if (!(i >= 0 && i < e.uiPages.length)) { return; }
      e.uiSel = i;
      for (var k = 0; k < e.uiPages.length; ++k) {
        e.uiPages[k].style.display = k === i ? 'flex' : 'none';
        head.children[k].style.background = k === i ? '#f6f6f6' : 'none';
        head.children[k].style.fontWeight = k === i ? 'bold' : 'normal';
      }
    };
    e.uiGetValue = function() { return e.uiSel + 1; };
    e.uiSetValue = function(v) { e.uiSelect(v - 1); };
    e.setAttribute('data-ui', 'tabs');
    U.add(e);
    U.tabStack.push(e);
  };
  U.tab = function(text) {
    var t = U.tabStack[U.tabStack.length - 1];
    if (!t) { return; }
    var page = el('div', COLUMN + 'padding:6px;display:none;');
    var b = el('button', 'font:inherit;border:none;border-right:1px solid #aaa;background:none;padding:4px 12px;cursor:pointer;color:#000;', text);
    var i = t.uiPages.length;
    b.onclick = function() { t.uiSelect(i); t.dispatchEvent(new Event('uichange')); };
    t.uiHead.appendChild(b);
    t.appendChild(page);
    t.uiPages.push(page);
    if (i === 0) { t.uiSelect(0); }
    U.box.push(page);
  };
  U.tabsEnd = function() { U.tabStack.pop(); };
  U.spin = function() {
    var e = el('input', 'font:inherit;width:6em;');
    e.type = 'number';
    e.step = 1;
    e.min = 0;
    e.max = 100;
    e.value = 0;
    e.setAttribute('data-ui', 'spin');
    return U.add(e);
  };
  U.spinRange = function(w, lo, hi) {
    var e = U.get(w);
    if (e) { e.min = lo; e.max = hi; }
  };
  U.progress = function() {
    var e = el('progress', 'width:100%;height:16px;');
    e.max = 100;
    e.value = 0;
    e.setAttribute('data-ui', 'progress');
    return U.add(e);
  };
  U.switchOn = function() {
    var e = el('label', 'display:inline-block;position:relative;width:46px;height:24px;align-self:flex-start;');
    var box = el('input', 'position:absolute;opacity:0;width:100%;height:100%;margin:0;cursor:pointer;');
    box.type = 'checkbox';
    var track = el('span', 'position:absolute;left:0;top:0;right:0;bottom:0;border-radius:12px;background:#ccc;pointer-events:none;');
    var knob = el('span', 'position:absolute;top:2px;left:2px;width:20px;height:20px;border-radius:50%;background:#fff;box-shadow:0 1px 3px rgba(0,0,0,0.4);pointer-events:none;');
    track.appendChild(knob);
    e.appendChild(box);
    e.appendChild(track);
    e.uiBox = box;
    e.uiPaint = function() {
      track.style.background = box.checked ? '#3584e4' : '#ccc';
      knob.style.left = box.checked ? '24px' : '2px';
    };
    box.addEventListener('change', e.uiPaint);
    e.setAttribute('data-ui', 'switch');
    return U.add(e);
  };
  var BOXED = 'border:1px solid #999;background:#fff;color:#000;overflow:auto;';
  var SELECTED = '#3584e4';
  U.tree = function() {
    var e = el('div', BOXED + 'min-height:120px;max-height:220px;padding:2px;');
    e.uiRows = [];
    e.uiSel = -1;
    e.uiLast = -1;
    e.uiEvent = 'uichange';
    e.uiShow = function() {   // the lines under a closed branch are hidden
      var below = -1;
      for (var i = 0; i < e.uiRows.length; ++i) {
        var r = e.uiRows[i];
        if (below >= 0 && r.uiDepth > below) { r.style.display = 'none'; continue; }
        below = -1;
        r.style.display = 'flex';
        if (r.uiBranch && r.uiClosed) { below = r.uiDepth; }
      }
    };
    e.uiSelect = function(i) {
      e.uiSel = i;
      for (var k = 0; k < e.uiRows.length; ++k) {
        e.uiRows[k].style.background = k === i ? SELECTED : '';
        e.uiRows[k].style.color = k === i ? '#fff' : '#000';
      }
    };
    e.uiGetValue = function() { return e.uiSel + 1; };
    e.uiSetValue = function(v) { e.uiSelect(v - 1); };
    e.setAttribute('data-ui', 'tree');
    return U.add(e);
  };
  U.treeAdd = function(w, text, depth, branch) {
    var e = U.get(w);
    if (!(e && e.uiRows && depth >= 0)) { return; }
    if (depth > e.uiLast + 1) { depth = e.uiLast + 1; }
    e.uiLast = depth;
    var r = el('div', 'display:flex;align-items:center;gap:4px;padding:1px 4px;cursor:pointer;white-space:nowrap;');
    r.style.paddingLeft = (4 + depth * 16) + 'px';
    var mark = el('span', 'display:inline-block;width:12px;font-size:10px;', branch ? String.fromCharCode(9660) : '');
    r.appendChild(mark);
    r.appendChild(el('span', '', (branch ? String.fromCodePoint(128193) + ' ' : '') + text));
    r.uiDepth = depth;
    r.uiBranch = !!branch;
    r.uiClosed = false;
    var index = e.uiRows.length;
    mark.onclick = function(ev) {
      if (!r.uiBranch) { return; }
      ev.stopPropagation();
      r.uiClosed = !r.uiClosed;
      mark.textContent = r.uiClosed ? String.fromCharCode(9654) : String.fromCharCode(9660);
      e.uiShow();
    };
    r.onclick = function() { e.uiSelect(index); e.dispatchEvent(new Event('uichange')); };
    e.uiRows.push(r);
    e.appendChild(r);
    if (e.uiSel < 0) { e.uiSelect(0); }
  };
  U.table = function(cols) {
    var wrap = el('div', BOXED + 'min-height:80px;max-height:220px;');
    var t = document.createElement('table');
    t.style.cssText = 'border-collapse:collapse;width:100%;font:inherit;color:#000;';
    var head = document.createElement('tr');
    var n = Math.max(1, Math.min(32, cols));
    for (var c = 0; c < n; ++c) {
      head.appendChild(el('th', 'text-align:left;padding:3px 8px;border-bottom:1px solid #999;background:#eee;font-weight:bold;'));
    }
    var thead = document.createElement('thead');
    thead.appendChild(head);
    var body = document.createElement('tbody');
    t.appendChild(thead);
    t.appendChild(body);
    wrap.appendChild(t);
    wrap.uiCols = n;
    wrap.uiHead = head;
    wrap.uiBody = body;
    wrap.uiSel = -1;
    wrap.uiEvent = 'uichange';
    wrap.uiSelect = function(i) {
      wrap.uiSel = i;
      for (var k = 0; k < body.children.length; ++k) {
        body.children[k].style.background = k === i ? SELECTED : '';
        body.children[k].style.color = k === i ? '#fff' : '#000';
      }
    };
    wrap.uiGetValue = function() { return wrap.uiSel + 1; };
    wrap.uiSetValue = function(v) { wrap.uiSelect(v - 1); };
    wrap.setAttribute('data-ui', 'table');
    return U.add(wrap);
  };
  U.tableAdd = function(w) {
    var e = U.get(w);
    if (!(e && e.uiBody)) { return; }
    var tr = document.createElement('tr');
    tr.style.cursor = 'pointer';
    for (var c = 0; c < e.uiCols; ++c) { tr.appendChild(el('td', 'padding:3px 8px;border-bottom:1px solid #eee;')); }
    var index = e.uiBody.children.length;
    tr.onclick = function() { e.uiSelect(index); e.dispatchEvent(new Event('uichange')); };
    e.uiBody.appendChild(tr);
    if (e.uiSel < 0) { e.uiSelect(0); }
  };
  U.tableCell = function(w, text, row, col) {
    var e = U.get(w);
    if (!(e && e.uiBody && col >= 1 && col <= e.uiCols && row >= 0)) { return; }
    var tr = row === 0 ? e.uiHead : e.uiBody.children[row - 1];
    if (tr) { tr.children[col - 1].textContent = text; }
  };
  U.labelColour = function(w, rgb) {
    var e = U.get(w);
    if (e) { e.style.color = U.rgb(rgb); }
  };
  U.bold = function(w) {
    var e = U.get(w);
    if (e) { e.style.fontWeight = 'bold'; }
  };

  U.btnBg = -1;
  U.btnFg = -1;
  U.rgb = function(c) { return '#' + (0x1000000 + (c & 0xffffff)).toString(16).slice(1); };

  U.button = function(text, id) {
    var e = el('button', 'font:inherit;padding:4px 12px;cursor:pointer;align-self:flex-start;' + (U.btnWidth ? 'width:' + U.btnWidth + 'px;box-sizing:border-box;' : '') + (U.btnBg >= 0 ? 'background:' + U.rgb(U.btnBg) + ';' + (U.btnFg >= 0 ? 'color:' + U.rgb(U.btnFg) + ';' : '') + 'border:1px solid rgba(0,0,0,.35);border-radius:4px;' : ''), text);
    e.setAttribute('data-ui', 'button');
    if (U.noFocus) {   // ui-button-focus false: a click does not give the focus, Tab skips it
      e.tabIndex = -1;
      e.addEventListener('mousedown', function(ev) { ev.preventDefault(); });
    }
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

  // ---- A desktop (ui_desktop.fs): an area for icons, and the windows made after it ----
  U.areaEl = null; U.hostWin = -1;
  U.area = function() {
    if (!U.body) { U.window('Lugforth'); }
    if (U.areaEl) { return 0; }
    var e = el('div', 'position:relative;flex:1 1 auto;min-height:460px;min-width:640px;overflow:hidden;background:#2a5070;');
    e.uiGrow = function() { e.style.flex = '1 1 0'; e.style.minHeight = '0'; };
    U.add(e);
    U.box.push(e);
    U.areaEl = e;
    U.hostWin = U.cur;
    return -1;
  };
  U.areaSize = function(w, h) {   // 0 0: the area fills its window
    var e = U.areaEl;
    if (!e) { return; }
    var fixed = w > 0 && h > 0;
    e.style.flex = fixed ? '0 0 auto' : '1 1 0';
    e.style.width = fixed ? w + 'px' : '';
    e.style.height = fixed ? h + 'px' : '';
    e.style.minWidth = fixed ? '' : '640px';
    e.style.minHeight = fixed ? '' : '0';
    e.style.alignSelf = fixed ? 'flex-start' : '';
  };
  U.titleRgb = -1;   // the title bars of the windows of the desktop, -1 for the usual one
  U.titlePaint = function(head) {
    var rgb = U.titleRgb, dark = false, back = '#cdd7e3';
    if (rgb >= 0) {
      back = '#' + (16777216 + rgb).toString(16).slice(1);
      dark = ((rgb >> 16) & 255) * 299 + ((rgb >> 8) & 255) * 587 + (rgb & 255) * 114 < 140000;
    }
    head.style.background = back;
    head.style.color = dark ? '#fff' : '#000';
    var b = head.querySelectorAll('button');
    for (var i = 0; i < b.length; ++i) { b[i].style.color = dark ? '#fff' : '#000'; }
  };
  U.titleColour = function(rgb) {
    U.titleRgb = rgb < 0 ? -1 : rgb & 16777215;
    for (var i = 0; i < U.used.length; ++i) {
      var f = U.used[i] ? U.field(i, 'frame') : null;
      if (f && f.uiInner && f.uiHead) { U.titlePaint(f.uiHead); }
    }
    if (U.screenHead && U.screenHead.isConnected) { U.titlePaint(U.screenHead); }
  };
  U.areaColour = function(rgb) {
    if (U.areaEl) { U.areaEl.style.background = '#' + (16777216 + rgb).toString(16).slice(1); }
  };
  U.move = function(w, x, y) {
    var e = U.get(w);
    if (!e) { return; }
    e.style.position = 'absolute';
    e.style.left = x + 'px';
    e.style.top = y + 'px';
  };
  function picture(bytes, w, h) {
    var c = document.createElement('canvas');
    c.width = w;
    c.height = h;
    var g = c.getContext('2d');
    var p = g.createImageData(w, h);
    p.data.set(bytes);
    g.putImageData(p, 0, 0);
    return c;
  }
  U.icon = function(bytes, w, h, text, id) {   // a flat button, the picture above its text
    var e = el('button', 'display:flex;flex-direction:column;align-items:center;gap:3px;padding:4px 6px;' +
                         'border:none;border-radius:6px;background:transparent;color:#fff;cursor:pointer;font:inherit;');
    e.appendChild(picture(bytes, w, h));
    e.appendChild(el('span', 'white-space:nowrap;', text));
    e.onmouseenter = function() { e.style.background = 'rgba(255,255,255,0.25)'; };
    e.onmouseleave = function() { e.style.background = 'transparent'; };
    e.setAttribute('data-ui', 'icon');
    // a drag of more than 4 pixels moves it instead (kind 6, its new place)
    var win = U.cur, start = null, moved = false;
    e.addEventListener('pointerdown', function(ev) {
      if (ev.button !== 0) { return; }
      start = {x: ev.clientX, y: ev.clientY, left: e.offsetLeft, top: e.offsetTop};
      moved = false;
      e.setPointerCapture(ev.pointerId);
    });
    e.addEventListener('pointermove', function(ev) {
      if (!start) { return; }
      var dx = ev.clientX - start.x, dy = ev.clientY - start.y;
      if (!moved && Math.abs(dx) + Math.abs(dy) < 5) { return; }
      moved = true;
      var area = e.parentNode;
      var x = Math.max(0, start.left + dx), y = Math.max(0, start.top + dy);
      if (area && area.clientWidth) {
        x = Math.min(x, area.clientWidth - e.offsetWidth);
        y = Math.min(y, area.clientHeight - e.offsetHeight);
      }
      e.style.position = 'absolute';
      e.style.left = Math.max(0, x) + 'px';
      e.style.top = Math.max(0, y) + 'px';
    });
    e.addEventListener('pointerup', function() {
      if (start && moved) { U.push(id, 6, e.offsetLeft, e.offsetTop, win); }
      start = null;
    });
    e.addEventListener('click', function() {
      if (moved) { moved = false; return; }
      U.push(id, 0, 0, 0, win);
    });
    U.add(e);
  };
  U.pictureMenu = function(bytes, w, h) {   // a picture button that opens a menu below it
    if (!U.body) { U.window('Lugforth'); }
    var holder = el('div', 'position:relative;align-self:flex-start;');
    var b = el('button', 'padding:3px;cursor:pointer;line-height:0;');
    b.appendChild(picture(bytes, w, h));
    b.setAttribute('data-ui', 'picture-menu');
    var panel = el('div', 'display:none;position:absolute;left:0;top:100%;z-index:1000000;background:#fff;' +
                          'border:1px solid #888;box-shadow:0 4px 12px rgba(0,0,0,0.3);white-space:nowrap;');
    U.panels.push(panel);
    b.onclick = function(ev) {
      ev.stopPropagation();
      var shown = panel.style.display === 'block';
      U.closeMenus();
      panel.style.display = shown ? 'none' : 'block';
    };
    holder.appendChild(b);
    holder.appendChild(panel);
    U.add(holder);
    U.menus.push(panel);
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
  U.checkItem = function(text, id) {   // a line of the menu with a tick, a handle as a widget
    if (!U.menus.length) { return 0; }
    var e = el('div', 'padding:5px 18px 5px 4px;cursor:pointer;');
    var tick = el('span', 'display:inline-block;width:14px;');
    e.appendChild(tick);
    e.appendChild(document.createTextNode(text));
    e.setAttribute('data-ui', 'item');
    e.uiTick = false;
    e.uiShowTick = function() { tick.textContent = e.uiTick ? '\u2713' : ''; };
    e.onmouseenter = function() { e.style.background = '#cdd7e3'; };
    e.onmouseleave = function() { e.style.background = ''; };
    e.addEventListener('click', function() { e.uiTick = !e.uiTick; e.uiShowTick(); });
    U.watch(e, 'click', id);
    U.menus[U.menus.length - 1].appendChild(e);
    U.widgets.push(e);
    e.uiHandle = U.widgets.length;
    return U.widgets.length;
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
    if (e.uiGetValue) { return e.uiGetValue(); }
    if (e.uiBox) { return e.uiBox.checked ? -1 : 0; }
    if (e.uiTick !== undefined) { return e.uiTick ? -1 : 0; }
    if (e.tagName === 'SELECT') { return e.selectedIndex + 1; }
    var v = Math.round(Number(e.value));
    return isNaN(v) ? 0 : v;
  };
  U.setValue = function(w, v) {
    var e = U.get(w);
    if (!e) { return; }
    if (e.uiSetValue) { e.uiSetValue(v); return; }
    if (e.uiBox) { e.uiBox.checked = v !== 0; if (e.uiPaint) { e.uiPaint(); } return; }
    if (e.uiTick !== undefined) { e.uiTick = v !== 0; e.uiShowTick(); return; }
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
  // The text of a dialog, its https:// addresses as links that open in another tab
  function links(body, text) {
    var parts = String(text).split(/(https:[/][/][!-z]+)/);
    parts.forEach(function(part, i) {
      if (i % 2 === 0) { body.appendChild(document.createTextNode(part)); return; }
      var a = el('a', 'color:#036;', part);
      a.href = part;
      a.target = '_blank';
      a.rel = 'noopener';
      body.appendChild(a);
    });
  }
  function dialog(text, buttons, field) {
    U.flush();
    U.answered = false;
    var back = el('div', BACK + 'z-index:2100;background:rgba(0,0,0,0.3);' + FONT);
    var box = el('div', BOX + COLUMN + 'padding:14px;min-width:220px;');
    box.className = 'lugbox';
    box.appendChild(el('div', 'font-weight:bold;', U.title));
    var body = el('div', 'max-width:420px;white-space:pre-wrap;');
    links(body, text);
    box.appendChild(body);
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
    var win = U.cur, held = false;
    var at = function(ev, kind) {
      var r = c.getBoundingClientRect();
      var x = Math.floor((ev.clientX - r.left) * c.width / r.width);   // its size of now
      var y = Math.floor((ev.clientY - r.top) * c.height / r.height);
      U.push(id, kind, x, y, win);
    };
    c.onpointerdown = function(ev) {
      if (ev.button !== 0) { return; }
      try { c.setPointerCapture(ev.pointerId); } catch (e) {}
      held = true;
      at(ev, 1);
    };
    c.onpointermove = function(ev) {
      if (held) { at(ev, 2); return; }
      if (!c.uiHover) { return; }
      var r = c.getBoundingClientRect();
      U.push(c.uiHover, 7, Math.floor((ev.clientX - r.left) * c.width / r.width),
             Math.floor((ev.clientY - r.top) * c.height / r.height), win);
    };
    c.onpointerup = function(ev) {
      if (!held) { return; }
      held = false;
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
    if (U.frame.uiBack && !U.frame.uiBig) { r = U.frame.uiBack; U.frame.uiBack = null; }   // just restored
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
    var win = U.cur;
    grip.onpointermove = function(ev) {
      if (!from) { return; }
      var was = U.cur;
      U.use(win);
      U.resize(Math.max(160, Math.min(from.most, from.w + ev.clientX - from.x)),
               Math.max(160, Math.min(from.tallest, from.h + ev.clientY - from.y)));
      U.use(was);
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
  U.fill = function(x0, y0, x1, y1) {   // a filled rectangle, from two corners, both in it
    if (!U.pixels) { return; }
    var xa = Math.max(0, Math.min(x0, x1)), xb = Math.min(U.width - 1, Math.max(x0, x1));
    var ya = Math.max(0, Math.min(y0, y1)), yb = Math.min(U.height - 1, Math.max(y0, y1));
    for (var y = ya; y <= yb; ++y) {
      for (var x = xa; x <= xb; ++x) { setPixel(x, y); }
    }
    U.dirty = true;
  };
  U.flushAll = function() {   // the canvases of every window
    var was = U.cur;
    for (var i = 0; i < U.used.length; ++i) {
      if (U.used[i]) { U.use(i); U.flush(); }
    }
    U.use(was);
  };

  // the 8 by 8 font of ports/baremetal/font8x8.h (public domain): U+0000 to U+007F, then
  // U+00A0 to U+00FF, 8 bytes a letter, one a row, bit 0 the left pixel
  var FONT8 = '0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000' +
    '0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000' +
    '0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000' +
    '0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000' +
    '00000000000000000000000000000000000000000000000000000000000000000000000000000000183c3c18180018003636000000000000' +
    '36367f367f3636000c3e031e301f0c00006333180c6663001c361c6e3b336e000606030000000000180c0606060c1800060c1818180c0600' +
    '00663cff3c660000000c0c3f0c0c000000000000000c0c060000003f0000000000000000000c0c006030180c060301003e63737b6f673e00' +
    '0c0e0c0c0c0c3f001e33301c06333f001e33301c30331e00383c36337f3078003f031f3030331e001c06031f33331e003f3330180c0c0c00' +
    '1e33331e33331e001e33333e30180e00000c0c00000c0c00000c0c00000c0c06180c0603060c180000003f00003f0000060c1830180c0600' +
    '1e3330180c000c003e637b7b7b031e000c1e33333f3333003f66663e66663f003c66030303663c001f36666666361f007f46161e16467f00' +
    '7f46161e16060f003c66030373667c003333333f333333001e0c0c0c0c0c1e007830303033331e006766361e366667000f06060646667f00' +
    '63777f7f6b63630063676f7b736363001c36636363361c003f66663e06060f001e3333333b1e38003f66663e366667001e33070e38331e00' +
    '3f2d0c0c0c0c1e003333333333333f0033333333331e0c006363636b7f7763006363361c1c3663003333331e0c0c1e007f6331184c667f00' +
    '1e06060606061e0003060c18306040001e18181818181e00081c36630000000000000000000000ff0c0c18000000000000001e303e336e00' +
    '0706063e66663b0000001e3303331e003830303e33336e0000001e333f031e001c36060f06060f0000006e33333e301f0706366e66666700' +
    '0c000e0c0c0c1e00300030303033331e070666361e3667000e0c0c0c0c0c1e000000337f7f6b630000001f333333330000001e3333331e00' +
    '00003b66663e060f00006e33333e307800003b6e66060f0000003e031e301f00080c3e0c0c2c18000000333333336e0000003333331e0c00' +
    '0000636b7f7f3600000063361c36630000003333333e301f00003f190c263f00380c0c070c0c38001818180018181800070c0c380c0c0700' +
    '6e3b00000000000000000000000000000000000000000000181800181818180018187e03037e18181c36260f06673f000000633e363e6300' +
    '33331e3f0c3f0c0c18181800181818007cc61c36361c331e33000000000000003c4299858599423c3c36367c0000000000cc663366cc0000' +
    '0000003f3030000000000000000000003c429da59da5423c7e000000000000001c36361c0000000018187e1818007e001c30180c3c000000' +
    '1c3018301c000000180c00000000000000006666663e0603fedbdbded8d8d8000000001818000000000000000018301e080c081c00000000' +
    '1c36361c00000000003366cc66330000c36333bdecf6f303c363337bcc6633f003c463b4dbace6800c000c0603331e0007001c36637f6300' +
    '70001c36637f63001c36003e637f63006e3b003e637f6300631c36637f6363000c0c001e333f33007c36337f333373001e3303331e18301e' +
    '07003f061e063f0038003f061e063f000c123f061e063f0036003f061e063f0007001e0c0c0c1e0038001e0c0c0c1e000c12001e0c0c1e00' +
    '33001e0c0c0c1e003f666f6f66663f003f0033373f3b33000e00183c663c18007000183c663c18003c66183c663c18006e3b003e63633e00' +
    'c3183c66663c180000361c081c3600005c36737b6f361d000e00666666663c007000666666663c003c66006666663c003300333333331e00' +
    '700066663c1818000f063e66663e060f001e331f331f030307001e303e337e0038001e303e337e007ec33c607c66fc006e3b1e303e337e00' +
    '33001e303e337e000c0c1e303e337e000000fe30fe33fe0000001e03031e301c07001e333f031e0038001e333f031e007ec33c667e063c00' +
    '33001e333f031e0007000e0c0c0c1e001c000e0c0c0c1e003e631c1818183c0033000e0c0c0c1e001b0e1b303e331e00001f001f33333300' +
    '0007001e33331e000038001e33331e001e33001e33331e006e3b001e33331e000033001e33331e001818007e0018180000603c767e6e3c06' +
    '0007003333337e000038003333337e001e33003333337e000033003333337e0000380033333e301f0000063e663e060000330033333e301f';
  var glyphs = null;
  U.printScale = 1;
  // text in the ink, its top left at x y: 8 by 8 pixels a letter, times the scale
  U.print = function(text, x, y) {
    if (!U.pixels) { return; }
    if (!glyphs) {
      glyphs = new Uint8Array(FONT8.length / 2);
      for (var k = 0; k < glyphs.length; ++k) { glyphs[k] = parseInt(FONT8.substr(2 * k, 2), 16); }
    }
    var s = U.printScale;
    for (var ch of text) {
      var c = ch.codePointAt(0);
      var at = c < 128 ? 8 * c : (c >= 160 ? (c < 256 ? 8 * (c - 32) : 8 * 63) : 8 * 63);
      for (var row = 0; row < 8; ++row) {
        var bits = glyphs[at + row];
        for (var col = 0; col < 8; ++col) {
          if (!((bits >> col) & 1)) { continue; }
          for (var v = 0; v < s; ++v) {
            for (var u = 0; u < s; ++u) { setPixel(x + col * s + u, y + row * s + v); }
          }
        }
      }
      x += 8 * s;
    }
    U.dirty = true;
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
  U.pixelsFrom = function(src, sw, sh) {   // sw by sh pixels, as big as fits, black around
    if (!U.pixels) { return; }
    if (sw < 1) { return; }
    if (sh < 1) { return; }
    const d = U.pixels.data, W = U.width, H = U.height;
    let dw = W, dh = H;
    if (dw * sh <= dh * sw) { dh = Math.floor(sh * dw / sw); } else { dw = Math.floor(sw * dh / sh); }
    if (Math.min(dw, dh) < 1) { return; }
    const ox = Math.floor((W - dw) / 2), oy = Math.floor((H - dh) / 2);
    for (let y = 0; y < H; y++) {
      const sy = Math.floor((y - oy) * sh / dh);
      for (let x = 0; x < W; x++) {
        const o = 4 * (y * W + x);
        const inside = y >= oy && y < oy + dh && x >= ox && x < ox + dw;
        if (!inside) {
          d[o] = 0; d[o + 1] = 0; d[o + 2] = 0; d[o + 3] = 255;
        } else {
          const f = 4 * (sy * sw + Math.floor((x - ox) * sw / dw));
          d[o] = src[f]; d[o + 1] = src[f + 1]; d[o + 2] = src[f + 2]; d[o + 3] = src[f + 3];
        }
      }
    }
    U.dirty = true;
  };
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
  // the codes of IUP (ports/iup/lugiup.c) for the keys that are not characters
  var CODES = {Enter: 13, Escape: 27, Tab: 9, Backspace: 8, ArrowLeft: 65361, ArrowUp: 65362,
               ArrowRight: 65363, ArrowDown: 65364, Home: 65360, End: 65367, PageUp: 65365,
               PageDown: 65366, Delete: 65535};
  U.swallow = function(ev) { ev.stopPropagation(); };
  U.onKeyUp = function(ev) {   // a key up: for ui-onkeys
    ev.stopPropagation();
    var keysId = U.field(U.active, 'keysId');
    var code = ev.key.length === 1 ? ev.key.codePointAt(0) : CODES[ev.key];
    if (keysId) { if (code) { U.push(keysId, 5, code, 0, U.active); } }
  };
  U.onKey = function(ev) {   // to the window clicked last
    ev.stopPropagation();
    if (!U.answered) { return; }
    var keyId = U.field(U.active, 'keyId'), keysId = U.field(U.active, 'keysId');
    var code = ev.key.length === 1 ? ev.key.codePointAt(0) : CODES[ev.key];
    if (keysId) { if (code) { if (!ev.repeat) { U.push(keysId, 4, code, 0, U.active); } ev.preventDefault(); } }
    if (!keyId) { return; }
    if (!code) { return; }
    if (ev.ctrlKey) { if (ev.key.length === 1) { code = 536870912 + ev.key.toUpperCase().codePointAt(0); } }
    if (ev.shiftKey) { if (ev.key.length > 1) { code += 268435456; } }
    // a window that takes the keys keeps them from the page (Tab, arrows), unless a box is typed in
    var t = ev.target ? ev.target.tagName : '';
    if (t !== 'INPUT') { if (t !== 'TEXTAREA') { if (t !== 'SELECT') { ev.preventDefault(); } } }
    U.push(keyId, 0, code, 0, U.active);
  };
  U.after = function(ms, id) {
    var win = U.cur;
    if (U.timers[id]) { clearTimeout(U.timers[id].t); }
    U.timers[id] = {win: win, t: setTimeout(function() { delete U.timers[id]; U.push(id, 0, 0, 0, win); }, ms < 1 ? 1 : ms)};
  };

  U.show = function() {   // the window being built
    if (!U.body) { return 0; }
    if (U.shown) { return 0; }
    U.shown = true;
    U.active = U.cur;
    if (U.frame.uiInner && U.areaEl) {   // inside the desktop
      U.titlePaint(U.frame.uiHead);
      U.areaEl.appendChild(U.root);
      U.front(U.stack);
    } else if (U.mainWin >= 0) {   // beside the first one
      U.field(U.mainWin, 'root').appendChild(U.root);
      U.front(U.stack);
    } else {
      U.mainWin = U.cur;
      document.body.appendChild(U.root);
      window.addEventListener('keydown', U.onKey, true);
      window.addEventListener('keypress', U.swallow, true);
      window.addEventListener('keyup', U.onKeyUp, true);
      if (document.activeElement) { document.activeElement.blur(); }
      U.running = true;
    }
    if (U.big) { U.frame.uiMaximize(); }
    return -1;
  };
  U.maximize = function() {
    U.big = true;
    if (U.shown) { if (!U.frame.uiBig) { U.frame.uiMaximize(); } }
  };
  U.next = function() {
    U.flushAll();
    while (U.queue.length) {
      U.now = U.queue.shift();
      if (U.used[U.now.win]) { U.use(U.now.win); return U.now.id; }
    }
    return 0;
  };
  U.visible = function(w, f) {   // hidden, it takes no room
    var e = U.get(w);
    if (!e) { return; }
    if (e.uiOnShow) { e.uiOnShow(f); }   // the bar of a split goes with its second box
    if (e.uiList) { e.uiList(f); return; }   // ui-code: only its list of words
    if (f) { e.style.display = e.uiDisplay !== undefined ? e.uiDisplay : ''; return; }
    if (e.style.display !== 'none') { e.uiDisplay = e.style.display; }
    e.style.display = 'none';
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
JSWORD: ui-js-frame { a n }
  context.ui.titledFrame(GetString(a, n));
~
JSWORD: ui-js-split { }
  context.ui.split();
~
JSWORD: ui-js-split-end { }
  context.ui.splitEnd();
~
JSWORD: ui-js-radio { }
  context.ui.radio();
~
JSWORD: ui-option { a n -- w }
  return context.ui.option(GetString(a, n));
~
JSWORD: ui-js-tabs { }
  context.ui.tabs();
~
JSWORD: ui-js-tab { a n }
  context.ui.tab(GetString(a, n));
~
JSWORD: ui-js-tabs-end { }
  context.ui.tabsEnd();
~
JSWORD: ui-spin { -- w }
  return context.ui.spin();
~
JSWORD: ui-spin-range! { lo hi w }
  context.ui.spinRange(w, lo, hi);
~
JSWORD: ui-progress { -- w }
  return context.ui.progress();
~
JSWORD: ui-switch { -- w }
  return context.ui.switchOn();
~
JSWORD: ui-tree { -- w }
  return context.ui.tree();
~
JSWORD: ui-tree-add { a n depth folder w }
  context.ui.treeAdd(w, GetString(a, n), depth, folder !== 0);
~
JSWORD: ui-table { cols -- w }
  return context.ui.table(cols);
~
JSWORD: ui-table-add { w }
  context.ui.tableAdd(w);
~
JSWORD: ui-table-cell! { a n row col w }
  context.ui.tableCell(w, GetString(a, n), row, col);
~
JSWORD: ui-label-colour! { rgb w }
  context.ui.labelColour(w, rgb);
~
JSWORD: ui-bold! { w }
  context.ui.bold(w);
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
    if (e.uiEvent) { name = e.uiEvent; }
    context.ui.watch(e, name, id);
  }
~
JSWORD: ui-js-double { w id }
  var e = context.ui.get(w);
  if (e) { context.ui.watch(e, 'dblclick', id); }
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
JSWORD: ui-js-check-item { a n id -- w }
  return context.ui.checkItem(GetString(a, n), id);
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
JSWORD: ui-pixels-from { a w h }
  context.ui.pixelsFrom(u8.subarray(a, a + 4 * w * h), w, h);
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
  if (U.canvas) {
    var id = kind === 7 ? U.canvas.uiHover : U.canvasId;
    if (id) { U.push(id, kind, x, y); }
  }
~
JSWORD: ui-js-on-hover { id }
  if (context.ui.canvas) { context.ui.canvas.uiHover = id; }
~
JSWORD: ui-code-size! { n }
  context.ui.setCodeSize(n);
~
JSWORD: ui-code-wrap! { f }
  context.ui.setCodeWrap(f !== 0);
~
JSWORD: ui-code-theme! { n }
  context.ui.setCodeTheme(n);
~
JSWORD: ui-dark@ { -- f }
  return context.ui.dark ? -1 : 0;
~
JSWORD: ui-js-dark { f }
  context.ui.setDark(f !== 0, false);
~
JSWORD: ui-js-on-dark { id }
  context.ui.darkId = id;
~
JSWORD: ui-button-width { n }
  context.ui.btnWidth = n > 0 ? n : 0;
~
JSWORD: ui-button-color { bg fg }
  context.ui.btnBg = bg < 0 ? -1 : bg & 0xffffff;
  context.ui.btnFg = fg < 0 ? -1 : fg & 0xffffff;
~
JSWORD: ui-button-focus { f }
  context.ui.noFocus = !f;
~
JSWORD: ui-hand { f }
  if (context.ui.canvas) { context.ui.canvas.style.cursor = f ? 'pointer' : 'crosshair'; }
~
JSWORD: ui-this { -- win }
  return context.ui.cur;
~
JSWORD: ui-js-close { win }
  context.ui.close(win);
~
JSWORD: ui-front { win }
  context.ui.frontWin(win);
~
JSWORD: ui-js-area { -- f }
  return context.ui.area();
~
JSWORD: ui-js-area-size { w h }
  context.ui.areaSize(w, h);
~
JSWORD: ui-js-title-colour { rgb }
  context.ui.titleColour(rgb);
~
JSWORD: ui-js-area-colour { rgb }
  context.ui.areaColour(rgb);
~
JSWORD: ui-js-move { x y w }
  context.ui.move(w, x, y);
~
JSWORD: ui-js-icon { a w h ta tn id }
  context.ui.icon(u8.subarray(a, a + 4 * w * h), w, h, GetString(ta, tn), id);
~
JSWORD: ui-js-picture-menu { a w h }
  context.ui.pictureMenu(u8.subarray(a, a + 4 * w * h), w, h);
~
JSWORD: ui-js-on-keys { id }
  context.ui.keysId = id;
~
JSWORD: ui-maximize { }
  context.ui.maximize();
~
JSWORD: ui-stretch { w }
  var e = context.ui.get(w);
  if (e) { e.style.flex = '1 1 auto'; }
~
: ui-zoom ( -- )   ;   \ the texts of the window follow its size: only with the native libraries for now
JSWORD: ui-width! { n w }
  var e = context.ui.get(w);
  if (e) { e.style.minWidth = n > 0 ? n + 'px' : ''; }
~
JSWORD: ui-recolor! { bg fg w }
  var e = context.ui.get(w);
  if (e) {
    e.style.background = bg < 0 ? '' : context.ui.rgb(bg);
    e.style.color = bg < 0 ? '' : fg < 0 ? '' : context.ui.rgb(fg);   // no vertical bar in this file: it ends the Forth string
  }
~
JSWORD: ui-font! { pt w }
  var e = context.ui.get(w);
  if (e) { e.style.fontSize = pt + 'pt'; e.style.fontWeight = 'bold'; }
~
JSWORD: ui-right! { w }
  var e = context.ui.get(w);
  if (e) { e.style.textAlign = 'right'; e.style.display = 'block'; }
~
JSWORD: ui-js-visible { w f }
  context.ui.visible(w, f);
~
JSWORD: ui-print { a n x y }
  context.ui.print(GetString(a, n), x, y);
~
JSWORD: ui-print-scale { n }
  context.ui.printScale = n < 1 ? 1 : n > 8 ? 8 : n;
~
JSWORD: ui-fill { x0 y0 x1 y1 }
  context.ui.fill(x0, y0, x1, y1);
~
JSWORD: ui-use { win }
  if (context.ui.used[win]) { context.ui.use(win); }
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

( ---- The actions: the page knows them by their number; each belongs to a window ---- )
1024 constant ui-max
create ui-xts ui-max cells allot
create ui-owners ui-max cells allot   \ the window of each action
0 value ui-n
0 value ui-running
0 value ui-quitting
0 value ui-main   \ the window shown by ui-run: closing it ends ui-run
16 constant ui-windows
create ui-close-xts ui-windows cells allot   \ what the close box of each window does, 0: it closes
0 value ui-closed-xt   \ ( win -- ) after any window closed, 0 for none
-1 value ui-newest   \ the window made last
: ui-close-xt ( -- a )   ui-this ui-windows 1- and cells ui-close-xts + ;
: ui-id ( xt -- n )   \ a number left free by a closed window, or a new one
   ui-n 0 ?do  i cells ui-xts + @ 0= if  i cells ui-xts + !  ui-this i cells ui-owners + !  i 1+ unloop exit then  loop
   ui-n ui-max >= if ." ui: too many actions" cr -1 throw then
   ui-n cells ui-xts + !   ui-this ui-n cells ui-owners + !   ui-n 1+ dup to ui-n ;
: ui-do ( n -- )
   1- cells ui-xts + @ ?dup if catch ?dup if ." ui: error " . ." in an action" cr then then ;
: ui-forget ( -- )   \ no window, no action
   0 to ui-n  ui-close-xts ui-windows cells erase ;

( ---- Several windows: a window made while ui-run runs is shown by ui-run beside the others ---- )
: ui-close ( win -- )   \ that window goes; the one of ui-run ends ui-run
   ui-running 0= if drop exit then
   dup ui-main = if drop -1 to ui-quitting exit then
   ui-n 0 ?do  dup i cells ui-owners + @ = if 0 i cells ui-xts + ! then  loop
   0 over ui-windows 1- and cells ui-close-xts + !
   dup ui-js-close
   ui-closed-xt if ui-closed-xt catch ?dup if ." ui: error " . ." after closing" cr then else drop then ;
: ui-onclosed ( xt -- )   to ui-closed-xt ;   \ xt ( win -- ) runs after any window closed
: ui-visible! ( f w -- )   swap ui-js-visible ;   \ hidden, a widget takes no room

( ---- The window and what it holds, from top to bottom ---- )
: ui-window ( a n -- )   \ a new window, with this title
   ui-running 0= if ui-js-done  ui-forget then
   ui-js-window 0= if ." ui: no display, or too many windows" cr -1 throw then
   0 ui-close-xt !  ui-this to ui-newest ;
: ui-label ( a n -- )   ui-js-label ;
: ui-button ( a n xt -- )   ui-id ui-js-button ;
: ui-picture-button ( a w h xt -- )   ui-id ui-js-picture-button ;
: ui-row[ ( -- )   -1 ui-js-row ;   \ side by side, up to ]ui-row
: ]ui-row ( -- )   ui-js-end ;
: ui-col[ ( -- )   0 ui-js-row ;
: ]ui-col ( -- )   ui-js-end ;
: ui-frame[ ( a n -- )   ui-js-frame ;   \ a titled frame round what follows, up to ]ui-frame
: ]ui-frame ( -- )   ui-js-end ;
: ui-split[ ( -- )   ui-js-split ;   \ a bar to drag between the two boxes that follow, up to ]ui-split
: ]ui-split ( -- )   ui-js-split-end ;
: ui-radio[ ( -- )   ui-js-radio ;   \ one of the ui-option inside is ticked at a time, up to ]ui-radio
: ]ui-radio ( -- )   ui-js-end ;
: ui-tabs[ ( -- )   ui-js-tabs ;   \ tabs: each ui-tab[ ... ]ui-tab is one page, up to ]ui-tabs
: ]ui-tabs ( -- )   ui-js-tabs-end ;
: ui-tab[ ( a n -- )   ui-js-tab ;
: ]ui-tab ( -- )   ui-js-end ;
: ui-menu[ ( a n -- )   ui-js-menu ;
: ]ui-menu ( -- )   ui-js-menu-end ;
\ a picture button that opens a menu: its ui-item and ui-menu[ follow, up to ]ui-picture-menu
: ui-picture-menu[ ( a w h -- )   ui-js-picture-menu ;
: ]ui-picture-menu ( -- )   ui-js-menu-end ;
\ a desktop: the windows made after ui-area[ are inside it; what is declared up to
\ ]ui-area goes in it too, at the place ui-move gives
: ui-area[ ( -- )   ui-js-area drop ;
: ]ui-area ( -- )   ui-js-end ;
: ui-move ( x y w -- )   ui-js-move ;
: ui-area-size! ( w h -- )   ui-js-area-size ;   \ a fixed size of the area; 0 0: it fills its window
: ui-area-colour! ( rgb -- )   ui-js-area-colour ;
: ui-title-colour! ( rgb -- )   ui-js-title-colour ;   \ the title bars of the windows of the area; -1: the usual one   \ the background of the area, $RRGGBB
\ a flat button with a picture above its text, an icon: a w h as ui-picture-button
: ui-icon ( a w h ta tn xt -- )   ui-id ui-js-icon ;
: ui-item ( a n xt -- )   ui-id ui-js-item ;
\ a line of the menu with a tick: a click ticks or unticks it, then runs xt; ui-value@ ui-value!
: ui-check-item ( a n xt -- w )   ui-id ui-js-check-item ;
: ui-onchange ( xt -- )   ui-id ui-last swap ui-js-watch ;
: ui-ondouble ( xt -- )   ui-id ui-last swap ui-js-double ;   \ xt runs on a double click on a line of the last list

( ---- Keys and time ---- )
: ui-onkey ( xt -- )   ui-id ui-js-on-key ;   \ xt runs on a key, ui-key is its code
4 constant ui-key-down   5 constant ui-key-up   6 constant ui-icon-moved   \ ui-mouse-kind: keys of ui-onkeys; an icon dragged (ui-mouse: its place)
7 constant ui-hover   \ ui-mouse-kind: the mouse over the canvas, no button held (ui-onhover)
: ui-onhover ( xt -- )   ui-id ui-js-on-hover ;
0 value ui-dark-xt
: ui-dark-run ( -- )   ui-dark-xt ?dup if execute then ;
: ui-ondark ( xt -- )   to ui-dark-xt  ['] ui-dark-run ui-id ui-js-on-dark ;   \ xt runs when dark mode changes (the button of the title bar too)
: ui-dark! ( f -- )   ui-js-dark ui-dark-run ;   \ dark mode on or off: the windows follow, the program draws its own colours (ui-dark@)
: ui-onkeys ( xt -- )   ui-id ui-js-on-keys ;   \ xt runs when a key goes down and up: ui-key
\ xt runs once, ms milliseconds later; the same action keeps its number
: ui-after ( ms xt -- )
   ui-n 0 ?do  dup ui-xts i cells + @ = if drop i 1+ ui-js-after unloop exit then  loop
   ui-id ui-js-after ;

( ---- The codes of ui-key beside the characters: those of IUP, the same everywhere ---- )
$ff51 constant ui-k-left   $ff52 constant ui-k-up     $ff53 constant ui-k-right
$ff54 constant ui-k-down   $ff50 constant ui-k-home   $ff57 constant ui-k-end
$ff55 constant ui-k-pgup   $ff56 constant ui-k-pgdn   $ffff constant ui-k-del
$20000000 constant ui-k-ctrl   \ or-ed with the letter, in capitals: Ctrl+Q is ui-k-ctrl [char] Q or
$10000000 constant ui-k-shift   \ with a key that is not a character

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
\ deferred: a desktop (ui_desktop.fs) shows them in windows of its own; ui-native-... stay
: ui-native-message ( a n -- )   ui-js-message ui-wait ;
: ui-native-ask ( a n -- f )   ui-js-ask ui-wait ui-js-answer ;
: ui-native-file-open ( -- a n )   0 ui-js-file ui-wait ui-copy ;
: ui-native-file-save ( -- a n )   -1 ui-js-file ui-wait ui-copy ;
defer ui-message   ' ui-native-message is ui-message
defer ui-ask   ' ui-native-ask is ui-ask
\ a web address: shown in a message, as a link (the page may not open it by itself)
: ui-browse ( a n -- )   ui-message ;
defer ui-file-open   ' ui-native-file-open is ui-file-open   \ n is 0 when cancelled
defer ui-file-save   ' ui-native-file-save is ui-file-save
\ the text of a file the user chooses (copy it to keep it), n 0 when cancelled
: ui-text-open ( -- a n )   ui-js-text-open ui-wait ui-copy ;
\ asks a name and writes the text a n under it (here: downloads it); false when cancelled
: ui-text-save ( a n -- f )   ui-js-text-save ui-wait ui-js-answer ;
: ui-native-colour-ask ( rgb -- rgb' )   ui-js-colour ui-wait ui-js-answer ;
defer ui-colour-ask   ' ui-native-colour-ask is ui-colour-ask   \ -1 when cancelled

( ---- Running ---- )
\ ends ui-run; in an action of another window, closes that window only
: ui-quit ( -- )   ui-running if ui-this ui-close else -1 to ui-quitting then ;
: ui-onclose ( xt -- )   ui-close-xt ! ;   \ xt then calls ui-quit, or not
: ui-closing ( -- )   \ the close box of the window of the event
   ui-close-xt @ ?dup if
     catch ?dup if ." ui: error " . ." on closing" cr ui-quit then
   else ui-quit then ;
\ one event, its action run: for a loop of its own inside an action (a terminal waiting
\ for a key), that keeps the other windows alive
: ui-step ( -- )   yield ui-js-next  dup -1 = if drop ui-closing else ?dup if ui-do then then ;
: ui-poll ( -- )   \ what is waiting, without waiting: for a loop that draws
   yield  begin ui-js-next ?dup while  dup -1 = if drop ui-closing else ui-do then  repeat ;
: ui-run ( -- )   \ shows the window and obeys it until ui-quit or its close box
   ui-running if ui-js-show drop exit then   \ another window: shown, ui-run goes on
   ui-js-show 0= if exit then
   ui-this to ui-main  -1 to ui-running  0 to ui-quitting
   begin ui-step ui-quitting until
   0 to ui-running   ui-js-done  ui-forget ;

: ui-test-press ( w -- )   ui-js-press ;   \ as a click on that button

( bye cannot start the page again while it runs: the programs end with ui-run bye, )
( so after ui it leaves the terminal and its prompt as they are )
: ui-bye ( n -- )   drop ;
' ui-bye is terminate

previous previous previous forth definitions
ui
| ['] evaluate with-layers ;

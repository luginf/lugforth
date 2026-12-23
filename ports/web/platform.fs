\ Copyright 2022 Bradley D. Nelson
\ Modifications Copyright 2026 Luginfo10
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

vocabulary web   web definitions

: jseval! ( a n index -- ) 0 call ;

r~
(function(sp) {
  var slot = i32[sp>>2]; sp -= 4;
  var n = i32[sp>>2]; sp -= 4;
  var a = i32[sp>>2]; sp -= 4;
  var text = GetString(a, n);
  var parts = text.split('\n');
  var args = parts[0].split(' ');
  var code = '(function(sp) {\n';
  code += 'var results = (function() {\n';
  var params = [];
  var results = [];
  var at_results = false;
  for (var i = 0; i < args.length; ++i) {
    if (args[i].length === 0 ||
        args[i] === '{' ||
        args[i] === '}') {
      continue;
    }
    if (args[i] === '--') {
      at_results = true;
      continue;
    }
    if (at_results) {
      results.push(args[i]);
    } else {
      params.push(args[i]);
    }
  }
  for (var i = params.length - 1; i >= 0; --i) {
    code += 'var ' + params[i] + ' = i32[sp>>2]; sp -= 4;\n';
  }
  code += parts.slice(1).join('\n');
  code += '})();\n';
  if (results.length === 1) {
    code += 'sp += 4; i32[sp>>2] = results;\n';
  } else {
    for (var i = 0; i < results.length; ++i) {
      code += 'sp += 4; i32[sp>>2] = results[' + i + '];\n';
    }
  }
  code += 'return sp;\n';
  code += '})\n';
  objects[slot] = eval(code);
  return sp;
})
~ 1 jseval!

2 value jsslot
: JSWORD: ( "args.." )
   create postpone r~ jsslot 1 call jsslot , 1 +to jsslot
   does> @ call ;

JSWORD: jseval { a n }
  var text = GetString(a, n);
  eval(text);
~

r~
globalObj.lugforth = context;
context.inbuffer = [];
context.Update = function() {};
if (!globalObj.write) {
  function AddMeta(name, content) {
    var meta = document.createElement('meta');
    meta.name = name;
    meta.content = content;
    document.head.appendChild(meta);
  }

  AddMeta('mobile-web-app-capable', 'yes');
  AddMeta('apple-mobile-web-app-status-bar-style', 'black-translucent');
  AddMeta('viewport', 'width=device-width, initial-scale=1.0, ' +
                      'maximum-scale=1.0, user-scalable=no, minimal-ui');

  context.screen = document.getElementById('lugforth');
  if (context.screen === null) {
    context.screen = document.createElement('div');
    context.screen.style.width = '100%';
    document.body.appendChild(context.screen);
  }
  context.filler = document.createElement('div');
  document.body.insertBefore(context.filler, document.body.firstChild);
  context.canvas = document.createElement('canvas');
  context.canvas.width = 1000;
  context.canvas.height = 1000;
  context.canvas.style.width = '1px';
  context.canvas.style.height = '1px';
  context.canvas.style.top = 0;
  context.canvas.style.left = 0;
  context.canvas.style.position = 'fixed';
  context.canvas.style.backgroundColor = '#000';
  context.screen.appendChild(context.canvas);
  context.ctx = context.canvas.getContext('2d');

  context.mouse_x = 0;
  context.mouse_y = 0;
  context.mouse_b = 0;
  context.canvas.onpointermove = function(e) {
    context.mouse_x = e.clientX;
    context.mouse_y = e.clientY;
  };
  context.canvas.onpointerdown = function(e) {
    context.mouse_x = e.clientX;
    context.mouse_y = e.clientY;
    context.mouse_b = 1;
    e.target.setPointerCapture(e.pointerId);
  };
  context.canvas.onpointerup = function(e) {
    context.mouse_x = e.clientX;
    context.mouse_y = e.clientY;
    context.mouse_b = 0;
    e.target.releasePointerCapture(e.pointerId);
  };

  context.cursor = null;
  context.cursor_time = new Date().getTime();
  setInterval(function() {
    if (context.cursor) {
      var now = new Date().getTime();
      var state = Math.floor((now - context.cursor_time) / 250) % 2;
      if (state || context.min_text_portion === 0) {
        context.cursor.style.visibility = 'hidden';
      } else {
        context.cursor.style.visibility = 'visible';
      }
    }
  }, 50);

  context.GetRawString = function(data8, addr, len) {
    var data = '';
    for (var i = 0; i < len; ++i) {
      data += String.fromCharCode(data8[addr + i]);
    }
    return data;
  };

  context.handles = [];
  context.free_handles = [];
  context.next_handle = 1;
  context.AllotHandle = function() {
    if (context.free_handles.length) {
      return context.free_handles.pop();
    }
    return context.next_handle++;
  };
  context.ReleaseHandle = function(id) {
    if (context.handles[id] !== null) {
      context.handles[id] = null;
      context.free_handles.push(id);
    }
  };

  context.terminal = document.createElement('div');
  context.terminal.style.width = '100%';
  context.terminal.style.whiteSpace = 'pre-wrap';
  context.screen.appendChild(context.terminal);
  // The colors of the text and of the page: console-colors changes them, localStorage
  // (lugcon-colors) keeps them for the next visit.
  var DEFAULT_FG = 0x000000;
  var DEFAULT_BG = 0xFFFFFF;
  try {
    var savedColors = (localStorage.getItem('lugcon-colors') || '').split(',');
    if (savedColors.length === 2) {
      var sf = parseInt(savedColors[0]), sb = parseInt(savedColors[1]);
      if (sf >= 0 && sb >= 0) { DEFAULT_FG = sf & 0xffffff; DEFAULT_BG = sb & 0xffffff; }
    }
  } catch (e) {}
  context.attrib = [DEFAULT_FG, DEFAULT_BG];
  context.SetColors = function(fg, bg) {   // -1 keeps a color
    var oldF = DEFAULT_FG, oldB = DEFAULT_BG;
    if (fg >= 0) { DEFAULT_FG = fg & 0xffffff; }
    if (bg >= 0) { DEFAULT_BG = bg & 0xffffff; }
    // the text written in the old default colors takes the new ones
    for (var y = 0; y < context.lines.length; ++y) {
      var cells = context.lines[y][1];
      for (var x = 0; x < cells.length; ++x) {
        if ((cells[x][0] & 0xffffff) === oldF) { cells[x][0] = DEFAULT_FG; }
        if ((cells[x][1] & 0xffffff) === oldB) { cells[x][1] = DEFAULT_BG; }
      }
      context.dirty[y] = 1;
    }
    if (context.attrib[0] === oldF) { context.attrib[0] = DEFAULT_FG; }
    if (context.attrib[1] === oldB) { context.attrib[1] = DEFAULT_BG; }
    document.body.style.color = context.toRGB(DEFAULT_FG);
    document.body.style.backgroundColor = context.toRGB(DEFAULT_BG);
    try { localStorage.setItem('lugcon-colors', DEFAULT_FG + ',' + DEFAULT_BG); } catch (e) {}
    context.Update();
  };
  context.lines = [];
  context.escaping = [];

  context.LineFeed = function() {
    var line = document.createElement('pre');
    line.style.width = '100%';
    line.style.whiteSpace = 'pre-wrap';
    line.style.margin = '0px';
    if (context.cy < 0) {
      context.terminal.appendChild(line);
    } else if (context.cy + 1 >= context.lines.length) {
      context.terminal.insertBefore(line, context.lines[context.cy].nextSibling);
    }
    context.cx = 0;  // implicit cr
    if (context.cy >= 0) {
      context.dirty[context.cy] = 1;
    }
    ++context.cy;
    if (context.cy >= context.lines.length) {
      context.lines.splice(context.cy, 0, [line, []]);
    }
    context.dirty[context.cy] = 1;
  };

  context.toRGB = function(col) {
    var r = (col >> 16) & 0xff;
    var g = (col >> 8) & 0xff;
    var b = col & 0xff;
    return 'rgb(' + r + ',' + g + ',' + b + ')';
  };

  context.ResetTerminal = function() {
    // TODO: Make this nicer.
    document.body.style.color = context.toRGB(context.attrib[0]);
    document.body.style.backgroundColor = context.toRGB(context.attrib[1]);
    for (var i = 0; i < context.lines.length; ++i) {
      context.terminal.removeChild(context.lines[i][0]);
    }
    context.lines = [];
    context.cx = 0;
    context.cy = -1;
    context.dirty = {};
    context.LineFeed();
  };
  context.ResetTerminal();

  context.TermColor = function(n) {
    n = n & 0xff;
    if (n < 16) {
      var i = n & 8;
      var r = (n & 1) ? (i ? 255 : 192) : (i ? 128 : 0);
      var g = (n & 2) ? (i ? 255 : 192) : (i ? 128 : 0);
      var b = (n & 4) ? (i ? 255 : 192) : (i ? 128 : 0);
      return (r << 16) | (g << 8) | b;
    } else if (n < 232) {
      n -= 16;
      var r = Math.round((Math.floor(n / 36) % 6) * 255 / 5);
      var g = Math.round((Math.floor(n / 6) % 6) * 255 / 5);
      var b = Math.round((n % 6) * 255 / 5);
      return (r << 16) | (g << 8) | b;
    } else {
      n = Math.round((n - 232) * 255 / 23);
      return (n << 16) | (n << 8) | n;
    }
  };

  context.EscapeCode = function(code) {
    var oldcy = context.cy;
    context.EscapeCode1(code);
    // The cursor moved (arrows, the redraw of a line being edited): draw it again,
    // where it was and where it is, or it stays where it was
    if (oldcy >= 0 && context.lines[oldcy]) { context.dirty[oldcy] = 1; }
    if (context.cy >= 0 && context.lines[context.cy]) { context.dirty[context.cy] = 1; }
  };
  context.EscapeCode1 = function(code) {
    var m;
    if (code == '[2J') {
      context.ResetTerminal();
    } else if (code == '[H') {
      context.cx = 0;
      context.cy = 0;
    } else if (m = code.match(/\[;([0-9]+)H/)) {
      context.cx = parseInt(m[1]) - 1;
    } else if (m = code.match(/\[([0-9]+)H/)) {
      context.cy = parseInt(m[1]) - 1;
    } else if (m = code.match(/\[([0-9]+);H/)) {
      context.cy = parseInt(m[1]) - 1;
    } else if (m = code.match(/\[([0-9]+);([0-9]+)H/)) {
      context.cy = parseInt(m[1]) - 1;
      context.cx = parseInt(m[2]) - 1;
    } else if (m = code.match(/^\[([0-9]*)D$/)) {
      context.cx = Math.max(0, context.cx - (parseInt(m[1]) || 1));
    } else if (m = code.match(/^\[([0-9]*)C$/)) {
      context.cx += parseInt(m[1]) || 1;
    } else if (code == '[K') {
      context.lines[context.cy][1].length = Math.min(context.lines[context.cy][1].length, context.cx);
      context.dirty[context.cy] = 1;
    } else if (code == '[0m') {
      context.attrib = [DEFAULT_FG, DEFAULT_BG];
    } else if (m = code.match(/\[38;5;([0-9]+)m/)) {
      context.attrib[0] = context.TermColor(parseInt(m[1]));
    } else if (m = code.match(/\[48;5;([0-9]+)m/)) {
      context.attrib[1] = context.TermColor(parseInt(m[1]));
    } else {
      console.log('Unknown escape code: ' + code);
    }
  };

  context.Emit = function(ch) {
    if (ch === 27) {
      context.escaping = [27];
      return;
    }
    if (context.escaping.length) {
      context.escaping.push(ch);
      if ((ch >= 65 && ch <= 90) || (ch >= 97 && ch <= 122)) {  // [A-Za-z]
        context.EscapeCode(new TextDecoder('utf-8').decode(new Uint8Array(context.escaping)).slice(1));
        context.escaping = [];
      }
      return;
    }
    if (ch === 12) {
      context.ResetTerminal();
      context.dirty = {};
      return;
    } else if (ch == 10) {
      context.LineFeed();
      return;
    }
    context.dirty[context.cy] = 1;
    if (ch === 8) {
      context.cx = Math.max(0, context.cx - 1);
    } else if (ch === 13) {
      context.lines[context.cy][1].splice(
          context.cx++, 1, [context.attrib[0], context.attrib[1], 32]);
      context.cx = 0;
    } else {
      context.lines[context.cy][1].splice(
          context.cx++, 1, [context.attrib[0], context.attrib[1], ch]);
    }
  };

  context.Update = function() {
    const CURSOR = String.fromCharCode(0x2588);
    var count = 0;
    for (var y in context.dirty) {
      ++count;
      var tag = context.lines[y][0];
      var line = context.lines[y][1];
      var parts = [];
      var p = null;
      for (var x = 0; x < line.length; ++x) {
        if (x == 0 ||
            (x == context.cx && y == context.cy) ||
            p[0] != line[x][0] || p[1] != line[x][1]) {
          parts.push([line[x][0], line[x][1], []]);
          p = parts[parts.length - 1];
          if (x == context.cx && y == context.cy) {
            p[0] |= 0x1000000;
          }
        }
        if (line[x].length >= 2) {
          p[2].push(line[x][2]);
        }
      }
      if (x == context.cx && y == context.cy) {
        if (parts.length > 0) {
          parts.push([parts[parts.length - 1][0] | 0x1000000,
                      parts[parts.length - 1][1], []]);
        } else {
          parts.push([context.attrib[0] | 0x1000000,
                      context.attrib[1], []]);
        }
      }
      var ntag = document.createElement('pre');
      ntag.style.width = '100%';
      ntag.style.whiteSpace = 'pre-wrap';
      ntag.style.margin = '0px';
      for (var i = 0; i < parts.length; ++i) {
        var span = document.createElement('span');
        span.innerText = new TextDecoder('utf-8').decode(new Uint8Array(parts[i][2]));
        span.style.color = context.toRGB(parts[i][0]);
        span.style.backgroundColor = context.toRGB(parts[i][1]);
        if (parts[i][0] & 0x1000000) {
          span.style.position = 'relative';
          var cursor = document.createElement('span');
          cursor.classList.add('cursor');
          cursor.innerText = CURSOR;
          cursor.style.position = 'absolute';
          cursor.style.left = '0px';
          cursor.style.backgroundColor = span.style.backgroundColor;
          span.appendChild(cursor);
          context.cursor = cursor;
          context.cursor.style.visibility = 'hidden';
        }
        ntag.appendChild(span);
        if (i === parts.length - 1) {
          ntag.style.color = span.style.color;
          ntag.style.backgroundColor = span.style.backgroundColor;
        }
      }
      if (context.lines[y].logo) {   // the line of the logo, see web-logo
        var im = document.createElement('img');
        im.src = context.logoSrc;
        im.width = 96;
        im.height = 96;
        im.style.display = 'block';
        im.style.imageRendering = 'pixelated';
        ntag.insertBefore(im, ntag.firstChild);
      }
      context.terminal.replaceChild(ntag, tag);
      context.lines[y][0] = ntag;
    }
    var newline = count > 1 || context.dirty[context.lines.length - 1];
    context.dirty = {};
    // a page with its own controls (lugNoKeyboard) is not scrolled down to the prompt at each output
    if (newline && !window.lugNoKeyboard) {
      window.scrollTo(0, document.body.scrollHeight);
    }
    if (count > 0 && context.mobile) { context.KeepInView(); }
  };

  // The line being typed must stay above the keyboard of a phone. Browsers differ: the
  // keyboard shrinks the page (Firefox) or covers its bottom (Chrome, Brave), and the
  // visual viewport tells what is really seen.
  context.KeepInView = function() {
    if (window.lugNoKeyboard) { return; }
    var cur = context.lines[context.cy];
    if (!cur) { return; }
    var vv = window.visualViewport;
    var bottom = (vv ? vv.offsetTop + vv.height : window.innerHeight) - 6 - context.kbH;
    // a keyboard that covers the page: room below the text, or the last line cannot be scrolled up
    var covered = vv ? Math.max(0, window.innerHeight - vv.offsetTop - vv.height) : 0;
    var pad = covered || context.kbH ? (covered + context.kbH) + 'px' : '';
    if (context.terminal.style.paddingBottom !== pad) { context.terminal.style.paddingBottom = pad; }
    var r = cur[0].getBoundingClientRect();
    if (r.bottom > bottom) { window.scrollBy(0, r.bottom - bottom); }
  };

  // No on-screen keyboard: on mobile a hidden textarea takes the focus so
  // the native keyboard of the device is used.
  context.KEYBOARD_HEIGHT = 0;
  context.kbH = 0;   // height of the built-in keyboard when it is shown (see lugkeyboard below)
  context.Inject = function(text) {
    var data = new TextEncoder().encode(text);
    for (var i = 0; i < data.length; ++i) {
      context.inbuffer.push(data[i]);
    }
  };
  context.Paste = function() {
    navigator.clipboard.readText().then(function(clipText) {
      context.Inject(clipText);
    });
  };
  context.mobile = /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(navigator.userAgent) ? -1 : 0;
  if (context.mobile) {
    const SENTINEL = '\u200b';   // one character, whatever the encoding the page is read in
    var ta = document.createElement('textarea');
    ta.setAttribute('autocomplete', 'off');
    ta.setAttribute('autocorrect', 'off');
    ta.setAttribute('autocapitalize', 'none');
    ta.setAttribute('spellcheck', 'false');
    ta.style.position = 'fixed';
    ta.style.left = '0px';
    ta.style.bottom = '0px';
    ta.style.width = '1px';
    ta.style.height = '1px';
    ta.style.opacity = '0';
    ta.style.border = 'none';
    ta.style.padding = '0';
    ta.style.fontSize = '16px';
    var prev = SENTINEL;
    function Reset() {
      ta.value = SENTINEL;
      prev = SENTINEL;
      ta.setSelectionRange(1, 1);
    }
    ta.addEventListener('input', function(e) {
      var cur = ta.value;
      var n = 0;
      while (n < prev.length && n < cur.length && prev[n] === cur[n]) { ++n; }
      for (var i = n; i < prev.length; ++i) { context.inbuffer.push(8); }
      context.Inject(cur.substring(n).replace(/\n/g, ''));
      context.cursor_time = new Date().getTime();
      prev = cur;
      if (!e.isComposing) { Reset(); }
    });
    ta.addEventListener('compositionend', Reset);
    document.body.appendChild(ta);
    Reset();
    context.focusInput = function(e) {
      // A page with its own controls (window.lugNoKeyboard) wants the keyboard only when the
      // Forth console itself is tapped, not for a tap on a button or on the score.
      if (window.lugNoKeyboard && !(e && e.target && context.screen.contains(e.target))) { return; }
      // Not while a game screen (sdl2.fs) is open: its taps are not typing,
      // and the focus would bring the keyboard over the game.
      if (context.sdl && context.sdl.open && !context.sdl.layer) { return; }
      // Nor while a window of the ui words runs: it takes its keys from the page, and its own
      // entries bring the keyboard when tapped; a tap on its board would bring it for nothing.
      if (context.ui && context.ui.running) { return; }
      if (context.kbH) { return; }
      ta.focus({preventScroll: true});
    };
    document.addEventListener('click', context.focusInput);
    document.addEventListener('touchend', context.focusInput);
    if (!window.lugNoKeyboard) { ta.focus({preventScroll: true}); }
    // The keyboard of the phone comes up and goes down: keep the prompt in view
    if (window.visualViewport) {
      var kb = function() {
        if (window.lugNoKeyboard) { return; }
        window.scrollTo(0, document.body.scrollHeight);
        context.KeepInView();
      };
      window.visualViewport.addEventListener('resize', kb);
      window.visualViewport.addEventListener('scroll', function() { context.KeepInView(); });
    }
  }

  context.text_fraction = context.mobile ? 3000 : 1667;
  context.min_text_portion = 120 + (context.mobile ? context.KEYBOARD_HEIGHT : 0);
  context.mode = 1;
  function setMode(mode) {
    if (context.mode === mode) {
      return ;
    }
    if (mode) {
      context.filler.style.display = '';
      context.canvas.style.display = '';
    } else {
      context.filler.style.display = 'none';
      context.canvas.style.display = 'none';
    }
    context.mode = mode;
  }
  context.setMode = setMode;
  function Resize() {
    var width = window.innerWidth;
    var theight = Math.max(context.min_text_portion,
                           Math.floor(window.innerHeight *
                                      context.min_text_portion / 10000));
    var height = window.innerHeight - theight;
    if (width === context.width && height === context.height) {
      return;
    }
    context.canvas.style.width = width + 'px';
    context.canvas.style.height = height + 'px';
    if (context.text_fraction == 0 &&
        context.min_text_portion == 0) {
      context.filler.style.width = '1px';
      context.filler.style.height = '0px';
    } else {
      context.filler.style.width = '1px';
      context.filler.style.height = height + 'px';
    }
    context.width = width;
    context.height = height;
  }
  context.Resize = Resize;
  function Clear() {
    Resize();
    context.ctx.fillStyle = '#000';
    context.ctx.fillRect(0, 0, context.canvas.width, context.canvas.height);
  }
  context.Clear = Clear;
  window.onresize = function(e) {
    Resize();
  };
  var ctrlNext = false;
  function CtrlLetter(ch) {   // the Ctrl button of the Android app: the next letter is a control code
    if (!ctrlNext || !ch || ch.length != 1 || !/[a-zA-Z]/.test(ch)) return false;
    ctrlNext = false;
    context.inbuffer.push(ch.toUpperCase().charCodeAt(0) - 64);
    return true;
  }
  function KeyPress(e) {
    if (CtrlLetter(String.fromCharCode(e.keyCode))) { e.preventDefault(); return false; }
    // On a phone the characters come from the hidden textarea ('input' event): a keypress
    // must reach it, or a keyboard that sends key events types nothing.
    if (context.mobile) { return; }
    context.cursor_time = new Date().getTime();
    context.inbuffer.push(e.keyCode);
    e.preventDefault();
    return false;
  }
  window.onkeypress = KeyPress;
  function KeyDown(e) {
    const mappings = {
      'ArrowUp': [27, 91, 65],
      'ArrowDown': [27, 91, 66],
      'ArrowRight': [27, 91, 67],
      'ArrowLeft': [27, 91, 68],
      'PageUp': [27, 91, 53, 92],
      'PageDown': [27, 91, 54, 92],
    };
    if (CtrlLetter(e.key)) { e.preventDefault(); return false; }
    if (e.key == 'Ctrl') { ctrlNext = !ctrlNext; return false; }
    if (context.mobile && e.key == 'Enter') {
      context.inbuffer.push(13);
      e.preventDefault();
      return false;
    } else if (context.mobile && e.keyCode == 8) {
      return;
    } else if (e.ctrlKey) {
      if (e.keyCode == 50) {
        context.inbuffer.push(0);
      } else if (e.keyCode >= 65 && e.keyCode <= 90) {
        context.inbuffer.push(e.keyCode - 64);
      }
      e.preventDefault();
      return false;
    } else if (mappings[e.key]) {
      context.inbuffer = context.inbuffer.concat(mappings[e.key]);
      e.preventDefault();
      return false;
    } else if (e.keyCode == 8 || e.keyCode == 9 || e.keyCode == 27) {
      context.cursor_time = new Date().getTime();
      context.inbuffer.push(e.keyCode);
      e.preventDefault();
      return false;
    }
  }
  window.onkeydown = KeyDown;
  // For the buttons of the Android app: lugkey('ArrowUp'|'Tab'...), lugfont(+1|-1), and
  // lugrun('include examples/games/x.fs') which types a line and Enter, as the keyboard would.
  window.lugrun = function(text) {
    var a = [];
    for (var i = 0; i < text.length; i++) a.push(text.charCodeAt(i));
    a.push(13);
    context.inbuffer = context.inbuffer.concat(a);
  };
  window.lugkey = function(k) {
    KeyDown({key: k, keyCode: k == 'Tab' ? 9 : 0, ctrlKey: false,
             preventDefault: function() {}});
  };

  // ---- Built-in keyboard for a phone's browser (not in the Android app, which has its own bar) ----
  // Keys: letters (AZERTY or QWERTY, the button AZ/QW), shift, digits and symbols on two more
  // pages, arrows (numbers page), Tab (letters page), Esc (numbers page), Ctrl (sticky, then a letter), paste, space, Enter and
  // backspace. A hold repeats the arrows and backspace. The button "native" hides it and brings the
  // phone's own keyboard back; the small button at the bottom right shows it again. The choices are
  // kept in localStorage.
  if (context.mobile && !/; wv\)/.test(navigator.userAgent) && !window.lugNoKeyboard) {   // a page can set lugNoKeyboard
    var kbLayout = 'azerty', kbOn = true, kbPage = 0, kbShift = false;
    // A window of the ui words takes its keys from the page, not from the console: the keyboard
    // stays down while one is open, unless asked for with the small button (kbWanted).
    var kbWanted = false;
    function kbUi() { return !!(context.ui && context.ui.running); }
    function kbGame() { return !!(context.sdl && context.sdl.open && !context.sdl.layer); }
    try {
      kbLayout = localStorage.getItem('lugkb-layout') === 'qwerty' ? 'qwerty' : 'azerty';
      kbOn = localStorage.getItem('lugkb-on') !== '0';
    } catch (e) {}
    var kbEl = document.createElement('div');
    var kbShow = document.createElement('button');
    var kbCtrlBtn = null;
    kbEl.style.cssText = 'position:fixed;left:0;right:0;bottom:0;z-index:50;background:#222;padding:2px;' +
      'box-sizing:border-box;touch-action:manipulation;user-select:none;-webkit-user-select:none';
    kbShow.textContent = '⌨';
    kbShow.style.cssText = 'position:fixed;right:6px;bottom:6px;z-index:50;width:44px;height:36px;font-size:22px;' +
      'border:none;border-radius:6px;background:#555;color:#fff;opacity:.85';
    var rows = {
      azerty: ['azertyuiop', 'qsdfghjklm', 'wxcvbn'],
      qwerty: ['qwertyuiop', 'asdfghjkl', 'zxcvbnm'],
    };
    var pages = [
      null,
      ['1234567890', '@#$%&*-+()', '!"\':;/?'],
      [String.fromCharCode(126, 96) + '^|\\{}[]_', '<>=,.%', '!"\':;/?'],
    ];
    var keyH = function() { return Math.max(30, Math.min(42, Math.floor(window.innerHeight / 11))); };
    function kbSend(code) {
      context.cursor_time = new Date().getTime();
      context.inbuffer.push(code);
    }
    function kbChar(ch) {
      if (kbShift) { ch = ch.toUpperCase(); kbShift = false; }
      if (!CtrlLetter(ch)) { kbSend(ch.charCodeAt(0)); }
      kbDraw();
    }
    function kbPaste() { context.Paste(); }
    function kbHide() {
      kbOn = false; kbWanted = false; try { localStorage.setItem('lugkb-on', '0'); } catch (e) {}
      kbDraw(); if (!kbUi()) { ta.focus({preventScroll: true}); }
    }
    function kbOpen() {
      kbOn = true; kbWanted = kbUi(); try { localStorage.setItem('lugkb-on', '1'); } catch (e) {}
      ta.blur(); kbDraw();
    }
    kbShow.addEventListener('pointerdown', function(e) { e.preventDefault(); kbOpen(); });
    // [label, width, action, repeats, id]
    function key(label, w, act, rep) { return {l: label, w: w, a: act, r: rep}; }
    function kbRows() {
      var out = [];
      var top = [
        key(kbPage ? (kbLayout === 'azerty' ? 'AZERTY' : 'QWERTY') : (kbLayout === 'azerty' ? 'az-' : 'qw-'), kbPage ? 1.6 : 1.2, function() {
          kbLayout = kbLayout === 'azerty' ? 'qwerty' : 'azerty';
          try { localStorage.setItem('lugkb-layout', kbLayout); } catch (e) {}
          kbDraw();
        }),
        key('Ctrl', 1.2, function() { KeyDown({key: 'Ctrl', keyCode: 0, ctrlKey: false, preventDefault: function() {}}); kbDraw(); }),
        kbPage ? key('Esc', 1.1, function() { kbSend(27); }) : key('Tab', 1.1, function() { kbSend(9); }),
        key('Paste', 1.4, kbPaste),
        key('native', 1.5, kbHide),
      ];
      out.push(top);
      var set = kbPage ? pages[kbPage] : [rows[kbLayout][0], rows[kbLayout][1], rows[kbLayout][2]];
      for (var r = 0; r < 3; ++r) {
        var line = [];
        if (r === 2) {
          line.push(kbPage ? key(kbPage === 1 ? '#+=' : '123', 1.5, function() { kbPage = kbPage === 1 ? 2 : 1; kbDraw(); })
                           : key(kbShift ? '⇪' : '⇧', 1.5, function() { kbShift = !kbShift; kbDraw(); }));
        }
        var chars = set[r];
        for (var i = 0; i < chars.length; ++i) {
          (function(ch) { line.push(key(kbShift && !kbPage ? ch.toUpperCase() : ch, 1, function() { kbChar(ch); })); })(chars[i]);
        }
        if (r === 2) { line.push(key('⌫', 1.5, function() { kbSend(8); }, true)); }
        out.push(line);
      }
      var arrow = function(l, name) { return key(l, 1, function() { window.lugkey(name); }, true); };
      out.push(kbPage ? [
        key('ABC', 1.4, function() { kbPage = 0; kbShift = false; kbDraw(); }),
        arrow('\u2190', 'ArrowLeft'), arrow('\u2193', 'ArrowDown'), arrow('\u2191', 'ArrowUp'), arrow('\u2192', 'ArrowRight'),
        key('', 2, function() { kbSend(32); }),
        key('\u23CE', 1.4, function() { kbSend(13); }),
      ] : [
        key('?123', 1.4, function() { kbPage = 1; kbShift = false; kbDraw(); }),
        key('', 6, function() { kbSend(32); }),
        key('\u23CE', 1.4, function() { kbSend(13); }),
      ]);
      return out;
    }
    var kbTimer = null;
    function kbStop() { if (kbTimer) { clearTimeout(kbTimer); clearInterval(kbTimer); kbTimer = null; } }
    function kbDraw() {
      kbStop();
      var down = kbGame() ? 2 : (kbUi() && !kbWanted ? 1 : 0);   // 2: nothing over a game, 1: only the button
      var shown = kbOn && !down;
      kbEl.style.display = shown ? '' : 'none';
      kbShow.style.display = !shown && down < 2 ? '' : 'none';
      if (!shown) {
        if (context.kbH) { context.kbH = 0; context.terminal.style.paddingBottom = ''; }
        return;
      }
      var h = keyH();
      kbEl.innerHTML = '';
      var all = kbRows();
      for (var r = 0; r < all.length; ++r) {
        var row = document.createElement('div');
        row.style.cssText = 'display:flex;justify-content:center;gap:3px;margin:2px 0';
        var total = 0;
        for (var i = 0; i < all[r].length; ++i) { total += all[r][i].w; }
        for (var i = 0; i < all[r].length; ++i) {
          (function(k) {
            var b = document.createElement('button');
            b.textContent = k.l;
            var small = r === 0;
            b.style.cssText = 'flex:' + k.w + ' 1 0;height:' + (small ? Math.round(h * 0.7) : h) + 'px;min-width:0;padding:0;' +
              'border:none;border-radius:5px;color:#fff;font:' + (small ? 13 : 18) + 'px monospace;' +
              'background:' + (k.l === 'Ctrl' && ctrlNext ? '#3a6' : (k.l.length > 1 && k.l !== '→' ? '#555' : '#444'));
            b.addEventListener('pointerdown', function(e) {
              e.preventDefault();
              k.a();
              if (k.r) {
                kbTimer = setTimeout(function() { kbTimer = setInterval(k.a, 70); }, 380);
              }
            });
            ['pointerup', 'pointercancel', 'pointerleave'].forEach(function(n) { b.addEventListener(n, kbStop); });
            row.appendChild(b);
          })(all[r][i]);
        }
        kbEl.appendChild(row);
      }
      document.body.appendChild(kbEl);
      context.kbH = kbEl.offsetHeight;
      context.KeepInView();
      window.scrollTo(0, document.body.scrollHeight);
    }
    document.body.appendChild(kbShow);
    window.addEventListener('resize', kbDraw);
    setInterval(function() {   // a game screen takes the whole page: no keyboard over it
      var state = kbGame() ? 'game' : (kbUi() ? 'ui' : '');
      if (state !== (kbEl.dataset.state || '')) {
        if (state !== 'ui') { kbWanted = false; }
        kbEl.dataset.state = state; kbDraw();
      }
    }, 400);
    if (kbOn) { ta.blur(); }
    kbDraw();
  }
  var fontPx = 0;
  function GetFont() {
    return fontPx || parseFloat(getComputedStyle(context.terminal).fontSize) || 16;
  }
  function SetFont(px) {
    fontPx = Math.max(8, Math.min(64, Math.round(px)));
    context.terminal.style.fontSize = fontPx + 'px';
    try { localStorage.setItem('lugfont', fontPx); } catch (e) {}
    window.scrollTo(0, document.body.scrollHeight);
  }
  window.lugfont = function(d) { SetFont(GetFont() + 2 * d); };
  try {
    var savedFont = parseInt(localStorage.getItem('lugfont'));
    if (savedFont) { SetFont(savedFont); }
  } catch (e) {}
  // Pinch out and in change the size of the text.
  var pinch0 = 0, pinchFont = 0;
  function Dist(t) {
    return Math.hypot(t[0].clientX - t[1].clientX, t[0].clientY - t[1].clientY);
  }
  document.addEventListener('touchstart', function(e) {
    if (e.touches.length == 2 && !context.mode) {
      pinch0 = Dist(e.touches); pinchFont = GetFont();
    }
  }, {passive: true});
  document.addEventListener('touchmove', function(e) {
    if (e.touches.length == 2 && pinch0) {
      SetFont(pinchFont * Dist(e.touches) / pinch0);
      e.preventDefault();
    }
  }, {passive: false});
  document.addEventListener('touchend', function(e) {
    if (e.touches.length < 2) { pinch0 = 0; }
  }, {passive: true});
  window.addEventListener('paste', function(e) {
    // a window of the ui words (Live Forth...) has its own text boxes: a paste there stays there
    if (context.ui && context.ui.running) { return; }
    context.Inject(e.clipboardData.getData('text'));
  });
  setMode(0);
  context.Clear();
}
~ jseval

JSWORD: web-type-raw { a n -- yld }
  if (globalObj.write) {
    var text = GetString(a, n);
    write(text);
    return 0;
  } else {
    var newline = false;
    for (var i = 0; i < n; ++i) {
      var ch = u8[a + i];
      if (ch == 10) { newline = true; }
      context.Emit(ch);
    }
    if (newline) {
      context.Update();
    }
    return newline ? -1 : 0;
  }
~

JSWORD: web-key-raw { -- n }
  context.Update();
  if (globalObj.readline && !context.inbuffer.length) {
    var line = unescape(encodeURIComponent(readline()));
    for (var i = 0; i < line.length; ++i) {
      context.inbuffer.push(line.charCodeAt(i));
    }
    context.inbuffer.push(13);
  }
  if (context.inbuffer.length) {
    return context.inbuffer.shift();
  } else {
    return -1;
  }
~

JSWORD: web-key?-raw { -- f }
  context.Update();
  if (globalObj.readline) {
    return -1;
  }
  return context.inbuffer.length ? -1 : 0;
~

JSWORD: web-terminate { retval }
  if (globalObj.quit) {
    quit(retval);
  } else {
    Init();
  }
~

JSWORD: shouldEcho? { -- f }
  if (globalObj.write) {
    return 0;  // Disable echo.
  } else {
    return -1;  // Enable echo.
  }
~
shouldEcho? echo !

JSWORD: grmode { mode }
  context.setMode(mode);
~
: gr   1 grmode ;
: text   0 grmode ;

JSWORD: color! { c }
  function HexDig(n) {
    return ('0' + n.toString(16)).slice(-2);
  }
  context.ctx.fillStyle = '#' + HexDig((c >> 16) & 0xff) +
                                HexDig((c >> 8) & 0xff) +
                                HexDig(c & 0xff);
  context.ctx.strokeStyle = '#' + HexDig((c >> 16) & 0xff) +
                                  HexDig((c >> 8) & 0xff) +
                                  HexDig(c & 0xff);
~

JSWORD: lineWidth { w -- }
  context.ctx.lineWidth = w;
~

JSWORD: box { x y w h }
  context.ctx.fillRect(x, y, w, h);
~

JSWORD: beginPath { }
  context.ctx.beginPath();
~

JSWORD: moveTo { x y }
  context.ctx.moveTo(x, y);
~

JSWORD: lineTo { x y }
  context.ctx.lineTo(x, y);
~

JSWORD: stroke { }
  context.ctx.stroke();
~

JSWORD: fill { }
  context.ctx.fill();
~

: line ( x1 y1 x2 y2 -- )
  beginPath
  >r >r moveTo
  r> r> lineTo
  stroke
;

JSWORD: window { w h }
  context.canvas.width = w;
  context.canvas.height = h;
~

JSWORD: viewport@ { -- w h }
  return [context.width, context.height];
~

JSWORD: textRatios { tf mp }
  context.text_fraction = tf;
  context.min_text_portion = mp;
  context.Resize();
~

JSWORD: mobile { -- f }
  return context.mobile;
~

JSWORD: keys-height { -- n }
  return context.KEYBOARD_HEIGHT;
~

: show-text ( f -- )
  if
    mobile if 3000 120 keys-height + else 1667 120 then
  else
    mobile if 0 keys-height else 0 0 then
  then textRatios ;

JSWORD: translate { x y }
  context.ctx.translate(x, y);
~

JSWORD: scale { x y div }
  context.ctx.scale(x / div, y / div);
~

JSWORD: rotate { angle div }
  context.ctx.rotate(Math.PI * 2 * angle / div);
~

JSWORD: gpush { }
  context.ctx.save();
~

JSWORD: gpop { }
  context.ctx.restore();
~

JSWORD: smooth { f }
  context.canvas.style.imageRendering = f ? '' : 'pixelated';
~

JSWORD: setItem { value value_len key key_len session }
  if (session) {
    sessionStorage.setItem(context.GetRawString(u8, key, key_len),
                           context.GetRawString(u8, value, value_len));
  } else {
    localStorage.setItem(context.GetRawString(u8, key, key_len),
                         context.GetRawString(u8, value, value_len));
  }
~

JSWORD: getItem { dst dst_limit key key_len session -- n }
  if (session) {
    var data = sessionStorage.getItem(context.GetRawString(u8, key, key_len));
  } else {
    var data = localStorage.getItem(context.GetRawString(u8, key, key_len));
  }
  if (data === null) {
    return -1;
  }
  for (var i = 0; i < dst_limit && i < data.length; ++i) {
    u8[dst + i] = data.charCodeAt(i);
  }
  return data.length;
~

JSWORD: removeItem { key key_len session }
  if (session) {
    sessionStorage.removeItem(context.GetRawString(u8, key, key_len));
  } else {
    localStorage.removeItem(context.GetRawString(u8, key, key_len));
  }
~

JSWORD: clearItems { session }
  if (session) {
    sessionStorage.clear();
  } else {
    localStorage.clear();
  }
~

JSWORD: getKey { key key_limit index session -- n }
  if (session) {
    var data = sessionStorage.key(index);
  } else {
    var data = localStorage.key(index);
  }
  if (data === null) {
    return -1;
  }
  for (var i = 0; i < key_limit && i < data.length; ++i) {
    u8[key + i] = data.charCodeAt(i);
  }
  return i;
~

JSWORD: keyCount { session -- n }
  if (session) {
    var len = sessionStorage.length;
  } else {
    var len = localStorage.length;
  }
  return len;
~

JSWORD: release { handle }
  context.ReleaseHandle(handle);
~

JSWORD: importScripts { dst dst_limit -- n }
  if (context.scripts === undefined) {
    return 0;
  }
  var data = context.scripts;
  for (var i = 0; i < dst_limit && i < data.length; ++i) {
    u8[dst + i] = data[i];
  }
  return data.length;
~

r~
context.audio_context = null;
context.audio_channels = [];
context.initAudio = function() {
  if (context.audio_context !== null) {
    return;
  }
  context.audio_context = new AudioContext();
  var master = context.audio_context.createGain();
  master.connect(context.audio_context.destination);
  master.gain.value = 1/8;
  for (var i = 0; i < 8; ++i) {
    var oscillator = context.audio_context.createOscillator();
    oscillator.type = 'sine';
    var gain = context.audio_context.createGain();
    gain.gain.value = 0;
    oscillator.connect(gain);
    gain.connect(master);
    oscillator.start();
    context.audio_channels.push([gain, oscillator]);
  }
};
~ jseval

JSWORD: tone { pitch volume channel -- }
  context.initAudio();
  context.audio_channels[channel][0].gain.value = volume / 100;
  context.audio_channels[channel][1].frequency.value = 27.5 * Math.pow(2, (pitch - 21) / 12);
~
: silence   8 0 do 0 0 i tone loop ;

JSWORD: ms-ticks { -- ms }
  return Date.now();
~

r~
if (!globalObj.write) {
  var filepick = document.createElement('input');
  filepick.type = 'file';
  filepick.name = 'files[]';
  filepick.style.display = 'none';
  document.body.appendChild(filepick);
  context.handleImport = function() {
    document.body.onblur = function() {
      document.body.onfocus = function() {
        document.body.onfocus = null;
        setTimeout(function() {
          if (filepick.files.length === 0) {
            context.filepick_result = 0;
            context.filepick_filename = null;
          }
        }, 500);
      };
    };
  };
  filepick.onchange = function(event) {
    if (event.target.files.length > 0) {
      var reader = new FileReader();
      reader.onload = function(e) {
        var data = context.GetRawString(
           new Uint8Array(e.target.result), 0, e.target.result.byteLength);
        try {
          if (context.filepick_filename === null) { throw 'fail'; }
          localStorage.setItem(context.filepick_filename, data);
          context.filepick_result = -1;
          context.filepick_filename = null;
        } catch (e) {
          context.filepick_result = 0;
          context.filepick_filename = null;
        }
      };
      reader.readAsArrayBuffer(event.target.files[0]);
    } else {
      context.filepick_filename = null;
      context.filepick_result = 0;
    }
  };
  context.filepick = filepick;
  context.filepick_filename = null;
  context.filepick_result = 0;
}
~ jseval

JSWORD: upload-start { filename n }
  context.filepick_filename = context.GetRawString(u8, filename, n);
  context.handleImport();
  context.filepick.click();
~

JSWORD: upload-done? { -- f }
  return context.filepick_filename === null ? -1 : 0;
~

JSWORD: upload-success? { -- f }
  return context.filepick_result;
~

JSWORD: raw-download { data data_n mime mime_n filename filename_n -- }
  var anchor = document.createElement('a');
  var blob = new Blob([u8.slice(data, data + data_n)],
                      {type: context.GetRawString(u8, mime, mime_n)});
  var url = URL.createObjectURL(blob);
  anchor.setAttribute('href', url);
  anchor.setAttribute('download', context.GetRawString(u8, filename, filename_n));
  anchor.click();
~

JSWORD: http-download { url url_n name name_n session done -- }
  i32[done>>2] = -1;
  var request = new XMLHttpRequest();
  request.responseType = 'arraybuffer';
  request.open('GET', context.GetRawString(u8, url, url_n));
  var key = context.GetRawString(u8, name, name_n);
  request.onload = function(e) {
    if (request.status == 200) {
      var bytes = new Uint8Array(request.response);
      var data = context.GetRawString(bytes, 0, bytes.byteLength);
      if (session) {
        sessionStorage.setItem(key, data);
      } else {
        localStorage.setItem(key, data);
      }
      i32[done>>2] = 0;
    } else {
      i32[done>>2] = 1;
    }
  };
  request.onerror = function() {
    i32[done>>2] = 2;
  };
  request.send();
~

JSWORD: raw-http-upload { data data_n url url_n done -- }
  i32[done>>2] = -1;
  var request = new XMLHttpRequest();
  request.open('POST', context.GetRawString(u8, url, url_n));
  request.onload = function(e) {
    if (request.status == 200) {
      i32[done>>2] = 0;
    } else {
      i32[done>>2] = 1;
    }
  };
  request.onerror = function() {
    i32[done>>2] = 2;
  };
  request.send();
~

JSWORD: log { a n -- }
  console.log(GetString(a, n));
~

JSWORD: text-size! { n -- }
  context.terminal.style.fontSize = n + 'px';
~

JSWORD: font { a n -- }
  context.ctx.font = GetString(a, n);
~

JSWORD: fillText { a n x y -- }
  context.ctx.fillText(GetString(a, n), x, y);
~

JSWORD: textWidth { a n -- w }
  return context.ctx.measureText(GetString(a, n)).width;
~

JSWORD: mouse { -- x y }
  return [context.mouse_x, context.mouse_y];
~

JSWORD: button { -- b }
  return context.mouse_b;
~

JSWORD: random { n -- n }
  return Math.floor(Math.random() * n);
~

r~
context.serial_buffer = [];
context.ports = [];
context.port = null;
context.serial_writer = null;
async function RouteSerial(port) {
  await port.open({
    baudRate: 115200,
  });
  if (port.writable) {
    context.serial_writer = port.writable.getWriter();
  }
  while (port.readable) {
    const reader = port.readable.getReader();
    try {
      while (true) {
        const { value, done } = await reader.read();
        if (done) {
          reader.releaseLock();
          break;
        }
        for (var i = 0; i < value.length; ++i) {
          context.serial_buffer.push(value[i]);
        }
      }
    } catch (error) {
    }
  }
}
context.UpdateSerial = function() {
  navigator.serial.getPorts().then((ports) => {
    context.ports = ports;
    if (context.ports.length > 0) {
      context.port = context.ports[0];
    } else {
      context.port = null;
    }
    context.serial_writer = null;
    if (context.port) {
      RouteSerial(context.port);
    }
  });
};
if (!globalObj.write && navigator && navigator.serial) {
  navigator.serial.addEventListener("connect", (e) => {
    context.UpdateSerial();
  });
  navigator.serial.addEventListener("disconnect", (e) => {
    context.UpdateSerial();
  });
  context.UpdateSerial();
}
~ jseval

JSWORD: pairserial { -- }
  navigator.serial
    .requestPort()
    .then((port) => {
      context.UpdateSerial();
    })
    .catch((e) => {
      console.log('No serial port selected.');
      context.UpdateSerial();
    });
~

JSWORD: serial-key-raw { -- n }
  if (context.serial_buffer.length) {
    return context.serial_buffer.shift();
  } else {
    return -1;
  }
~

JSWORD: serial-type { a n -- }
  if (!context.port || !context.serial_writer) {
    return;
  }
  context.serial_writer.write(u8.slice(a, a + n));
~

( ---- The logo that info shows, on a line of its own ---- )
JSWORD: web-logo { -- }
  if (globalObj.write) { return; }
  context.logoSrc = 'data:image/png;base64,' +
// logo: tools/make_logos.fs writes the line below from docs/images/lugforth_logo.png
'iVBORw0KGgoAAAANSUhEUgAAAGAAAABgAgMAAACf9p+rAAAACVBMVEUAAAAAAAD///+D3c/SAAAAAXRSTlMAQObYZgAACWtJREFUeAEBYAmf9gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAFVVVVVAAAAAAAAAAAAAAAAAAAAAAAAAABVaqqqqlUAAAAAAAAAAAAAAAAAAAAAAAAVaqqqqqqqVQAAAAAAAAAAAAAAAAAAAAAFWqqqqqqqqqpAAAAAAAAAAAAAAAAAAAABVqqqqqqqqqqqoAAAAAAAAAAAAAAAAAAAFVaqqqqqqqqqqqkAAAAAAAAAAAAAAAAAAFWqqqqqqqqqqqqqgAAAAAAAAAAAAAAAAAVaqqqqqqqqqqqqqqUAAAAAAAAAAAAAAABVaqqqqqqqqqqqqqqqUAAAAAAAAAAAAAABWqqqqqqqqqqqqppqqlQAAAAAAAAAAAAABVqqpVmmVVVVVVWmmqqVAAAAAAAAAAAAABWqqqqqqqqqqqqqqaaqpUAAAAAAAAAAAABVqqqlWaZVVVVVVaaaqqlQAAAAAAAAAAABWqqqqqqaqqqqqqqaaqqqVAAAAAAAAAAABVqqqqqqqqqqqqqqqqqqqpUAAAAAAAAAABWqqqqqqqqqqqqqqqqqqqqlQAAAAAAAAABWqqqqqqqqqqqqqqqqqqqqpVAAAAAAAAAAWqqqqqVVaqqqqqqqqqqqqqpQAAAAAAAAAVqqqqqpVaqqqqqqqqqqqqqqlAAAAAAAAAVqqqqqqlaqqqqqqqqqqqqqqqUAAAAAAAAVqqqqqqpWqqqqqqqpVWqqqqqlAAAAAAAAFqqqqqqqVqqpVaVWpaVWqqqqqUAAAAAAAFaqqqqqqlaqqlapWpapWqqqqqlAAAAAAABaqqqqqqpWqqqWqVqWqVqqqqqqUAAAAAABaqqqqqqqVqqqlqlalqlaqqqqqlAAAAAAAWqqqqqqqlaqppapWqWlaqqqqqqUAAAAAAFqqqqqqqpWqpaWqVqlVaqqqqqqlAAAAAAFqqqqqqqpValalqValqqqqqqqqqUAAAAABaqqqqqqpVVVWqVWVpVVaqqqqqqlAAAAAAaqqqqqqqqqqqqqqqqWqlqqqqqqpQAAAAAWqqqqqqqqqqqqqqqqWqqaqqqqqqlAAAAAFqqqqqqqqqqqqqqqqlaqWqqqqqqpQAAAABqqqqqqqqqqqqqqqqpWqVqqqqqqqUAAAAAaqqqqqVVVWqqqqqqqlVWqqqqqqqpQAAAAWqqqqqpVqlaqqqqqqqqqqqqqqqqqUAAAAFqqqqqqlaqWqqqqqqqpqlWqqqqqqlAAAABqqqqqqpWqqqqqqqqqpaqVqqqqqqqQAAAAaqqqqqqVqaqlWqlWWlVWlaqqqqqqlAAAAGqqqqqqlaWqVpWqVVaVqpWVqqqqqpQAAABqqqqqqpVVqVqlalamlaqVZWqqqqqUAAAAaqqqqqqVqaVqqVpWqpWqlalaqqqqlAAAAWqqqqqqlaqlaqlaVqqVqpWpWqqqqpQAAAFqqqqqqpWqpWqpWlaqlaqVqVqqqqqkAAABaqqqqqqVqqlapWpWqpWllalaqqqqpAAAAWqqqqqqVaqqVpWqVqqVVpWlWqqqqqQAAAFqqqqqqVVqqqVaqVVqpVpVZVaqqqqkAAABaqqqqqqqqqqqqqqqqqqqqqqqqqqqpAAAAWqqqqqqqqqqqqqqqqqqqqqqqqqqqpQAAABqqqqqqqqqqqqqqqqqqqqqqqqqqqqUAAAAaqqqqqqqqqqqqqqqqqqqWqqqqqqqlAAAAFqqqqqqqqqqqqqqqqqqlaVaqqqqqpQAAABaqqqqqqVVqqqqqqqqpVqqpVaqqqqUAAAAGqqqqqlWqVaqqqqqqVqqqqqlaqqqUAAAABaqqqqWqqqpWqqqqqVqqqqqlWqqqlAAAAAWqqqlWqqqqpVqqqqmlVqqlVVqqqpQAAAABqqqlaqqqqqVaqqqpqqVqlVVqqqpQAAAAAWqqppVqqqpVWqqqqlqqVVVaWqqqUAAAAABqqqaqVqqVVWqqqqlVaqlWqVqqqVAAAAAAWqqpaqVVVWpqqqqppVWpWlVqqqlAAAAAABaqpVaqpValWqqqqaqlValaWqqlQAAAAAAWqqalWqVaVVqqqqpWqpVVaVqqpQAAAAAABaqmqlVlqVVqqqqpVVqpVqVaqpUAAAAAAAWqpWqqVpVqaqqqqalVWapVaqpUAAAAAAAFaqlWqqVVqVqqqqmqqlWVWlqqVAAAAAAAAWqmlVqlWpVaqqqqVaqpVqlaqVAAAAAAAAFapqqVZalVqqqqqaVVqVpVWqlAAAAAAAAAVqVqqlaVVqqqqqmqVVWlVaqlQAAAAAAAABaqWqqlVWqqqqqpVqpVVVqqpQAAAAAAAAAFqpVqpVWqqqqqqqlqqVWqqpQAAAAAAAAABWqqlWVqqqqqqqqqlVlaqqpQAAAAAAAAAAFaqqpVqqqqqqqqqqqVaqqpUAAAAAAAAAAAVqqqqqqqqqqqqqqqqqqqpUAAAAAAAAAAABWqqqqqqqqqqqqqqqqqqpUAAAAAAAAAAAAFaqqqqqqqqqqqqqqqqqpUAAAAAAAAAAAAAVqqqqqqqqqqqqqqqqqpUAAAAAAAAAAAAABWqqqqqqqqqqqqqqqqpUAAAAAAAAAAAAAAFaqqqqqqqqqqqqqqqlUAAAAAAAAAAAAAAAFaqqqqqqqqqqqqqqlQAAAAAAAAAAAAAAAAFqqqqqqqqqqqqqpVQAAAAAAAAAAAAAAAAAFqqqqqqqqqqqqlVAAAAAAAAAAAAAAAAAAAGqqqqqqqqqqqlQAAAAAAAAAAAAAAAAAAAAVqqqqqqqqqqVQAAAAAAAAAAAAAAAAAAAAABaqqqqqqqlUAAAAAAAAAAAAAAAAAAAAAAAAVaqqqqVVAAAAAAAAAAAAAAAAAAAAAAAAAABVVVVVAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAKQxYjFZmb21AAAAAElFTkSuQmCC';
// end of the logo
  if (context.cx > 0) { context.LineFeed(); }
  context.lines[context.cy].logo = 1;
  context.dirty[context.cy] = 1;
  context.LineFeed();
  context.Update();
~

0 0 importScripts constant scripts#
create scripts   scripts# allot
scripts scripts# importScripts drop

JSWORD: js-console-colors { fg bg }
  // 0 to 15: the colors of ink (ink-table of sdl2.fs, those of the Thomson TO7 first)
  var inks = [0x000000, 0xff0000, 0x00c000, 0xffff00, 0x0000ff, 0xff00ff, 0x00ffff, 0xffffff,
              0x808080, 0xff8000, 0xff80c0, 0x804000, 0x800080, 0x80ff80, 0x8080ff, 0xc0c0c0];
  if (fg >= 0) { if (fg < 16) { fg = inks[fg]; } }
  if (bg >= 0) { if (bg < 16) { bg = inks[bg]; } }
  context.SetColors(fg, bg);
~

forth definitions web

: ms-ticks   ms-ticks ;
: console-colors ( fg bg -- )   ( text and page colors: 7 4 console-colors, white on blue )
  js-console-colors ;
: info ( -- ) web-logo info ;   \ the logo above the text
: help ( -- ) info ;

forth definitions

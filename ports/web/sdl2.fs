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

( Lazy load the sdl2 short words for the Web: canvas, keys, mouse, beeps )
\
\ Same words and stack effects as ports/posix/sdl2.fs, so a game written with
\ the short words (see examples/games/gfx_breakout.fs) runs unchanged in both.
\ Only the short words exist here, not the raw SDL_ names nor sdl2-image,
\ sdl2-ttf and sdl2-mixer. See docs/en/08_GFX-web.md.
\ NOTE: the block below is a string, so it must not contain a vertical bar,
\ in Forth or in the JavaScript (write a ternary instead of a logical or).
\ A tilde ends each JavaScript part.

: sdl2 r|

forth also web also internals
vocabulary gfx   also gfx definitions

( ---- State shared by the words, and the event handlers ---- )
r~
(function() {
  var S = context.sdl = {
    open: false, w: 0, h: 0, zoom: 1, overlay: null, canvas: null, ctx: null,
    style: 'rgb(0,0,0)', r: 0, g: 0, b: 0, a: 255,
    down: new Uint8Array(256), hit: new Uint8Array(256), snap: new Uint8Array(256),
    sdown: new Uint8Array(512), shit: new Uint8Array(512), ssnap: new Uint8Array(512),
    mx: 0, my: 0, wheel: 0, pwheel: 0, lastKey: 0, quit: 0, frame: false, typed: [],
    ac: null, beepEnd: 0, hitEnd: 0, nodes: [], noise: null, cursorHidden: false,
    gzoom: 0,   // what graphic-zoom asked for, 0 is automatic
    layer: false, spacer: null,   // layer: the drawing above the text of the terminal (graphic)
    paper: -1   // the color cls gives the layer (graphic-paper), -1: the pen, as before
  };
  S.setColor = function(r, g, b, a) {
    S.r = r & 255; S.g = g & 255; S.b = b & 255; S.a = a & 255;
    S.style = 'rgba(' + S.r + ',' + S.g + ',' + S.b + ',' + (S.a / 255) + ')';
    if (S.ctx) { S.ctx.fillStyle = S.style; }
  };
  S.hex = function(c) {   // $rrggbb as a CSS color
    return 'rgb(' + ((c >> 16) & 255) + ',' + ((c >> 8) & 255) + ',' + (c & 255) + ')';
  };
  S.layout = function() {
    if (!S.open) { return; }
    if (S.layer) {
      // a whole number of screen pixels for each drawing pixel, so that lines stay sharp
      var dpr = window.devicePixelRatio ? window.devicePixelRatio : 1;
      var k = S.gzoom;
      if (!k) { k = Math.floor(Math.min(window.innerWidth * dpr / S.w, window.innerHeight * dpr * 0.5 / S.h)); }
      // half the height is too little for 1: take more of it rather than blur
      if (k < 1) {
        if (S.w <= window.innerWidth * dpr) {
          if (S.h <= window.innerHeight * dpr * 0.75) { k = 1; }
        }
      }
      var sl = k < 1 ? Math.min(window.innerWidth / S.w, window.innerHeight * 0.5 / S.h) : k / dpr;
      S.canvas.style.width = (S.w * sl) + 'px';
      S.canvas.style.height = (S.h * sl) + 'px';
      S.canvas.style.imageRendering = k < 1 ? 'auto' : 'pixelated';   // smooth when reduced: thin lines stay whole
      // what a zoom makes too tall is cut, so that the text stays in sight
      var shown = Math.min(S.h * sl, window.innerHeight * 0.75);
      S.canvas.style.clipPath = 'inset(0 0 ' + (S.h * sl - shown) + 'px 0)';
      if (S.spacer) { S.spacer.style.height = shown + 'px'; }
      return;
    }
    var fw = window.innerWidth, fh = window.innerHeight, most = S.zoom;
    if (S.host) {   // a window of the page: its border and title bar; maximized, as big as fits
      if (S.host.big) { fh -= S.host.head.offsetHeight + 2; most = 64; } else { fw -= 24; fh -= 60; }
    }
    var s = Math.min(most, fw / S.w, fh / S.h);
    S.canvas.style.width = (S.w * s) + 'px';
    S.canvas.style.height = (S.h * s) + 'px';
  };
  S.openLayer = function(w, h) {   // the drawing words at the prompt (graphic), above the text
    if (S.open) { S.close(); }
    S.w = w; S.h = h; S.zoom = 1; S.layer = true;
    var c = document.createElement('canvas');
    c.width = w; c.height = h;
    c.style.cssText = 'position:fixed;left:0;top:0;z-index:5;display:block;' +
        'image-rendering:pixelated;background:#000;pointer-events:none;';
    document.body.appendChild(c);
    var pad = document.createElement('div');
    pad.style.cssText = 'width:1px;';
    document.body.insertBefore(pad, document.body.firstChild);
    S.spacer = pad; S.overlay = c; S.canvas = c; S.ctx = c.getContext('2d');
    S.open = true; S.quit = 0; S.mx = 0; S.my = 0; S.frame = false;
    S.setColor(0, 0, 0, 255);
    if (S.paper >= 0) { S.ctx.fillStyle = S.hex(S.paper); }
    S.ctx.fillRect(0, 0, w, h);
    S.setColor(255, 255, 255, 255);
    S.layout();
    window.scrollTo(0, document.body.scrollHeight);
  };
  S.need = function() {   // a drawing word typed with no screen open: open the layer
    if (!S.open) { S.openLayer(640, 480); }
    return S.open;
  };
  S.ensureAudio = function() {
    if (S.ac) {
      if (S.ac.state === 'suspended') {
        var pr = S.ac.resume();
        if (pr) {
          if (pr.then) { pr.then(function() { if (S.tuneRestart) { S.tuneRestart(); } }); }
        }
      }
      return;
    }
    var AC = window.AudioContext ? window.AudioContext : window.webkitAudioContext;
    if (AC) { S.ac = new AC(); }
  };
  S.silence = function() {
    if (S.tuneStop) { S.tuneStop(); }
    for (var i = 0; i < S.nodes.length; ++i) {
      try { S.nodes[i].stop(); } catch (e) {}
    }
    S.nodes = [];
    S.beepEnd = 0; S.hitEnd = 0; S.pcmEnd = 0;
  };
  S.makeSource = function(w, freq, t) {
    var ac = S.ac;
    var src;
    if (w === 3) {
      if (!S.noise) {
        S.noise = ac.createBuffer(1, ac.sampleRate, ac.sampleRate);
        var data = S.noise.getChannelData(0);
        for (var i = 0; i < data.length; ++i) { data[i] = Math.random() * 2 - 1; }
      }
      src = ac.createBufferSource();
      src.buffer = S.noise; src.loop = true;
    } else {
      src = ac.createOscillator();
      src.type = w === 1 ? 'triangle' : (w === 2 ? 'sawtooth' : (w === 4 ? 'sine' : 'square'));
      src.frequency.setValueAtTime(freq, t);
    }
    return src;
  };
  S.track = function(src) {
    src.onended = function() {
      var k = S.nodes.indexOf(src);
      if (k >= 0) { S.nodes.splice(k, 1); }
    };
    S.nodes.push(src);
  };
  S.images = [null];
  S.loadImage = function(name) {
    var rec = {img: new Image(), state: 0, w: 0, h: 0, tint: 16777215, alpha: 255,
               cache: {}, retried: false};
    var slash = name.lastIndexOf('/');
    rec.img.onload = function() {
      rec.w = rec.img.naturalWidth; rec.h = rec.img.naturalHeight; rec.state = 1;
    };
    rec.img.onerror = function() {
      if (!rec.retried && slash >= 0) {
        rec.retried = true;
        rec.img.src = name.substring(slash + 1);
      } else {
        rec.state = -1;
      }
    };
    rec.img.src = name;
    S.images.push(rec);
    return S.images.length - 1;
  };
  S.tinted = function(rec) {
    if (rec.tint === 16777215) { return rec.img; }
    var c = rec.cache[rec.tint];
    if (!c) {
      c = document.createElement('canvas');
      c.width = rec.w; c.height = rec.h;
      var g = c.getContext('2d');
      g.drawImage(rec.img, 0, 0);
      g.globalCompositeOperation = 'multiply';
      g.fillStyle = 'rgb(' + ((rec.tint >> 16) & 255) + ',' + ((rec.tint >> 8) & 255) +
                    ',' + (rec.tint & 255) + ')';
      g.fillRect(0, 0, rec.w, rec.h);
      g.globalCompositeOperation = 'destination-in';
      g.drawImage(rec.img, 0, 0);
      rec.cache[rec.tint] = c;
    }
    return c;
  };
  S.drawImage = function(h, sx, sy, sw, sh, x, y, w, hh) {
    var rec = S.images[h];
    if (!rec) { return; }
    if (rec.state !== 1) { return; }
    if (!S.ctx) { return; }
    var g = S.ctx;
    var was = g.globalAlpha;
    g.imageSmoothingEnabled = false;
    g.globalAlpha = rec.alpha / 255;
    g.drawImage(S.tinted(rec), sx, sy, sw, sh, x, y, w, hh);
    g.globalAlpha = was;
  };
  S.close = function() {
    if (S.overlay && S.overlay.parentNode) { S.overlay.parentNode.removeChild(S.overlay); }
    if (S.spacer && S.spacer.parentNode) { S.spacer.parentNode.removeChild(S.spacer); }
    S.spacer = null; S.layer = false; S.host = null;
    S.silence();
    S.open = false; S.overlay = null; S.canvas = null; S.ctx = null;
    S.down.fill(0); S.hit.fill(0); S.snap.fill(0);
    S.sdown.fill(0); S.shit.fill(0); S.ssnap.fill(0);
    if (document.fullscreenElement) { document.exitFullscreen(); }
  };
  S.pos = function(e) {
    var r = S.canvas.getBoundingClientRect();
    S.mx = Math.floor((e.clientX - r.left) * S.w / r.width);
    S.my = Math.floor((e.clientY - r.top) * S.h / r.height);
  };
  function keyCode(e) {
    var k = e.key;
    if (k.length === 1) { return k.toLowerCase().charCodeAt(0) & 255; }
    var m = {Enter: 13, Escape: 27, Tab: 9, Backspace: 8,
             ArrowLeft: 208, ArrowRight: 207, ArrowUp: 210, ArrowDown: 209};
    return m[k] === undefined ? 0 : m[k];
  }
  // The SDL scancode of a key by its place on the keyboard (e.code), whatever the layout.
  var SCAN = {Comma: 54, Period: 55, Slash: 56, Semicolon: 51, Quote: 52, Minus: 45,
              Equal: 46, BracketLeft: 47, BracketRight: 48, Backslash: 49, Backquote: 53,
              Space: 44, Enter: 40, Escape: 41, Backspace: 42, Tab: 43,
              ArrowRight: 79, ArrowLeft: 80, ArrowDown: 81, ArrowUp: 82};
  function scanCode(e) {
    var c = e.code;
    if (!c) { return 0; }
    if (/^Key[A-Z]$/.test(c)) { return 4 + c.charCodeAt(3) - 65; }
    if (/^Digit[1-9]$/.test(c)) { return 30 + c.charCodeAt(5) - 49; }
    if (c === 'Digit0') { return 39; }
    return SCAN[c] === undefined ? 0 : SCAN[c];
  }
  // a box of text that has the keys (the editor of ui_live.fs beside a screen): not ours
  function typing() {
    var a = document.activeElement;
    if (!a) { return false; }
    if (!context.ui) { return false; }
    if (!context.ui.root) { return false; }
    if (!context.ui.root.contains(a)) { return false; }   // the terminal's own box: the game keeps the keys
    return a.tagName === 'TEXTAREA' ? true : (a.tagName === 'INPUT' ? true : a.tagName === 'SELECT');
  }
  function ours(e) {
    return S.open && !S.layer && !typing() && !e.ctrlKey && !e.metaKey && !e.altKey && !/^F[0-9]+$/.test(e.key);
  }
  if (!globalObj.write) {
    window.addEventListener('keydown', function(e) {
      S.ensureAudio();   // a key press lets the page play sounds, also at the prompt
      if (!S.open) { return; }
      if (!ours(e)) { return; }
      var c = keyCode(e);
      if (c) {
        if (!S.down[c]) { S.hit[c] = 1; }
        S.down[c] = 1; S.lastKey = c;
      }
      var sc = scanCode(e);
      if (sc) {
        if (!S.sdown[sc]) { S.shit[sc] = 1; }
        S.sdown[sc] = 1;
      }
      var ch = e.key.length === 1 ? e.key.charCodeAt(0) :
        (e.key === 'Enter' ? 13 : (e.key === 'Backspace' ? 8 : (e.key === 'ArrowUp' ? 1 : 0)));
      if (ch > 0 && ch < 256 && S.typed.length < 64) { S.typed.push(ch); }
      e.preventDefault(); e.stopImmediatePropagation();
    }, true);
    window.addEventListener('keyup', function(e) {
      if (!ours(e)) { return; }
      var c = keyCode(e);
      if (c) { S.down[c] = 0; }
      var sc = scanCode(e);
      if (sc) { S.sdown[sc] = 0; }
      e.preventDefault(); e.stopImmediatePropagation();
    }, true);
    window.addEventListener('keypress', function(e) {
      if (!ours(e)) { return; }
      e.preventDefault(); e.stopImmediatePropagation();
    }, true);
    window.addEventListener('blur', function() { S.down.fill(0); S.sdown.fill(0); });
    document.addEventListener('pointerdown', function() { S.ensureAudio(); }, true);
    window.addEventListener('resize', function() { S.layout(); });
  }
})();
~ jseval

( ---- Screen ---- )
1 value zoom   0 value width   0 value height

( The drawing words at the prompt, as in the console window: graphic shows a drawing area
  above the text of the terminal, which stays usable: 10 10 150 140 line, red color, cls )
JSWORD: js-layer { w h }
  context.sdl.openLayer(w, h);
~
: graphic-size ( w h -- ) 2dup to height to width js-layer ;
: graphic-on ( -- ) 640 480 graphic-size ;
JSWORD: js-graphic-zoom { n }
  var S = context.sdl;
  S.gzoom = n < 0 ? 0 : (n > 16 ? 16 : n);
  S.layout();
  if (S.layer) { window.scrollTo(0, document.body.scrollHeight); }
~
: graphic-zoom ( n -- )   ( shows the drawing n times its size, 0 for as many times as fits )
  js-graphic-zoom ;
JSWORD: js-graphic-paper { c }
  context.sdl.paper = c;
~

JSWORD: js-screen { w h z }
  var S = context.sdl;
  if (S.open) { S.close(); }
  S.w = w; S.h = h; S.zoom = z < 1 ? 1 : z;
  var o = document.createElement('div');
  o.style.cssText = 'position:fixed;left:0;top:0;width:100%;height:100%;' +
      'background:#000;z-index:100000;display:flex;align-items:center;' +
      'justify-content:center;touch-action:none;user-select:none;';
  var c = document.createElement('canvas');
  c.width = w; c.height = h;
  c.style.cssText = 'display:block;image-rendering:pixelated;background:#000;';
  o.appendChild(c);
  o.style.cursor = S.cursorHidden ? 'none' : '';
  o.onpointermove = function(e) { S.pos(e); };
  o.onpointerdown = function(e) {
    S.pos(e); S.ensureAudio();
    if (document.activeElement && document.activeElement.blur) { document.activeElement.blur(); }   // the keys come back
    var k = 255 - e.button;
    if (!S.down[k]) { S.hit[k] = 1; }
    S.down[k] = 1;
    o.setPointerCapture(e.pointerId);
    e.preventDefault();
  };
  o.onpointerup = function(e) {
    S.pos(e);
    S.down[255 - e.button] = 0;
    e.preventDefault();
  };
  o.onwheel = function(e) {
    S.pwheel += e.deltaY < 0 ? 1 : (e.deltaY > 0 ? -1 : 0);
    e.preventDefault();
  };
  o.oncontextmenu = function(e) { e.preventDefault(); };
  // with ui-screen-window (ports/web/ui.fs): in a window of the page, of the size asked
  S.host = context.screenHost ? context.screenHost(document.title ? document.title : 'Lugforth') : null;
  if (S.host) {
    o.style.cssText = 'display:block;touch-action:none;user-select:none;';
    S.host.body.appendChild(o);
    S.overlay = S.host.box;
  } else {
    document.body.appendChild(o);
    S.overlay = o;
  }
  S.canvas = c; S.ctx = c.getContext('2d');
  S.open = true; S.quit = 0; S.mx = 0; S.my = 0; S.frame = false;
  // Hide the keyboard of a phone (the terminal's hidden textarea had the focus).
  if (document.activeElement && document.activeElement.blur) { document.activeElement.blur(); }
  S.setColor(0, 0, 0, 255);
  S.ctx.fillRect(0, 0, w, h);
  S.layout();
  // ui-screen-fullscreen (ports/web/ui.fs): the whole screen, if the browser lets it
  if (context.screenFull && !S.host && o.requestFullscreen) {
    try { var asked = o.requestFullscreen(); if (asked && asked.catch) { asked.catch(function() {}); } } catch (e) {}
  }
~
: screen ( w h -- ) 2dup to height to width  zoom js-screen ;

JSWORD: close-screen { }
  context.sdl.close();
~
JSWORD: screen-open? { -- f }
  return context.sdl.open ? -1 : 0;
~
JSWORD: title { a n }
  document.title = GetString(a, n);
  if (context.sdl.host) { context.sdl.host.name.textContent = document.title; }
~
JSWORD: fullscreen { f }
  var S = context.sdl;
  if (!S.open) { return; }
  if (f) {
    S.overlay.requestFullscreen();
  } else if (document.fullscreenElement) {
    document.exitFullscreen();
  }
~
JSWORD: cursor { f }
  var S = context.sdl;
  S.cursorHidden = !f;
  if (S.overlay) { S.overlay.style.cursor = f ? '' : 'none'; }
~

( ---- Colors ---- )
JSWORD: rgba { r g b a }
  context.sdl.setColor(r, g, b, a);
~
: rgb ( r g b -- ) 255 rgba ;
JSWORD: color { c }
  context.sdl.setColor((c >> 16) & 255, (c >> 8) & 255, c & 255, 255);
~
JSWORD: alpha { a }
  var S = context.sdl;
  S.setColor(S.r, S.g, S.b, a);
~

$000000 constant black    $ffffff constant white
$ff0000 constant red      $00c000 constant green
$0000ff constant blue     $ffff00 constant yellow
$00ffff constant cyan     $ff00ff constant magenta
$ff8000 constant orange   $800080 constant purple
$ff80c0 constant pink     $804000 constant brown
$808080 constant gray

create ink-table
  $000000 , $ff0000 , $00c000 , $ffff00 , $0000ff , $ff00ff , $00ffff , $ffffff ,
  $808080 , $ff8000 , $ff80c0 , $804000 , $800080 , $80ff80 , $8080ff , $c0c0c0 ,
: ink ( n -- )   ( a color by number: 0 black 1 red 2 green 3 yellow 4 blue 5 magenta 6 cyan 7 white )
  15 and cells ink-table + @ color ;
: ink-color ( n -- $rrggbb ) dup 0 16 within if cells ink-table + @ then ;
: graphic-paper ( color -- )   ( the color cls gives the drawing area, -1 for the pen: the default )
  dup 0< if drop -1 else ink-color then js-graphic-paper ;

( ---- Drawing ---- )
JSWORD: cls { }
  var S = context.sdl;
  if (!S.need()) { return; }
  S.ctx.save();
  S.ctx.globalCompositeOperation = 'copy';
  if (S.layer && S.paper >= 0) { S.ctx.fillStyle = S.hex(S.paper); }
  S.ctx.fillRect(0, 0, S.w, S.h);
  S.ctx.restore();
~
JSWORD: dot { x y }
  var S = context.sdl;
  if (S.need()) { S.ctx.fillRect(x, y, 1, 1); }
~
0 value line-x   0 value line-y   ( where lineto starts: the end of the last line or plot )
: plot ( x y -- ) 2dup to line-y to line-x dot ;   \ dot, and lineto starts there
JSWORD: line { x1 y1 x2 y2 }
  var S = context.sdl;
  if (!S.need()) { return; }
  var dx = Math.abs(x2 - x1), sx = x1 < x2 ? 1 : -1;
  var dy = -Math.abs(y2 - y1), sy = y1 < y2 ? 1 : -1;
  var err = dx + dy;
  for (;;) {
    S.ctx.fillRect(x1, y1, 1, 1);
    if (x1 === x2 && y1 === y2) { break; }
    var e2 = 2 * err;
    if (e2 >= dy) { err += dy; x1 += sx; }
    if (e2 <= dx) { err += dx; y1 += sy; }
  }
~
: line ( x1 y1 x2 y2 -- ) 2dup to line-y to line-x line ;
: lineto ( x y -- )   ( a line from the end of the last line, or the last plot )
  line-x line-y 2swap line ;
JSWORD: box { x y w h }
  var S = context.sdl;
  if (S.need()) { S.ctx.fillRect(x, y, w, h); }
~
JSWORD: frame { x y w h }
  var S = context.sdl;
  if (!S.need()) { return; }
  if (w <= 0) { return; }
  if (h <= 0) { return; }
  var c = S.ctx;
  c.fillRect(x, y, w, 1);
  if (h > 1) { c.fillRect(x, y + h - 1, w, 1); }
  if (h > 2) {
    c.fillRect(x, y + 1, 1, h - 2);
    if (w > 1) { c.fillRect(x + w - 1, y + 1, 1, h - 2); }
  }
~
JSWORD: hline { x y w }
  var S = context.sdl;
  if (S.need()) { S.ctx.fillRect(x, y, w, 1); }
~
JSWORD: disc { cx cy r }
  var S = context.sdl;
  if (!S.need()) { return; }
  var x = r;
  for (var i = 0; i <= r; ++i) {
    while (x * x + i * i > r * r) { --x; }
    S.ctx.fillRect(cx - x, cy + i, 2 * x + 1, 1);
    if (i !== 0) { S.ctx.fillRect(cx - x, cy - i, 2 * x + 1, 1); }
  }
~
JSWORD: circle { cx cy r }
  var S = context.sdl;
  if (!S.need()) { return; }
  var c = S.ctx;
  var x = r;
  function dots(a, b) {
    c.fillRect(cx + a, cy + b, 1, 1); c.fillRect(cx - a, cy + b, 1, 1);
    c.fillRect(cx + a, cy - b, 1, 1); c.fillRect(cx - a, cy - b, 1, 1);
  }
  for (var i = 0; i <= r; ++i) {
    while (x * x + i * i > r * r) { --x; }
    dots(x, i); dots(i, x);
  }
~
( draw-pixels: w*h pixels of 32 bits, $rrggbb, from memory, stretched to dw dh at x y )
JSWORD: draw-pixels { a w h x y dw dh }
  var S = context.sdl;
  if (!S.need()) { return; }
  if (!S.pixCanvas) { S.pixCanvas = document.createElement('canvas'); }
  var c = S.pixCanvas;
  if (c.width !== w) { c.width = w; }
  if (c.height !== h) { c.height = h; }
  var g = c.getContext('2d');
  var img = g.createImageData(w, h);
  var d = img.data;
  for (var i = 0; i < w * h; i++) {
    d[i * 4] = u8[a + i * 4 + 2];
    d[i * 4 + 1] = u8[a + i * 4 + 1];
    d[i * 4 + 2] = u8[a + i * 4];
    d[i * 4 + 3] = 255;
  }
  g.putImageData(img, 0, 0);
  S.ctx.imageSmoothingEnabled = false;
  S.ctx.drawImage(c, x, y, dw, dh);
~
( draw-indexed: w*h bytes, each the number of a color in pal, cells of $rrggbb )
JSWORD: draw-indexed { a w h pal x y dw dh }
  var S = context.sdl;
  if (!S.need()) { return; }
  if (!S.pixCanvas) { S.pixCanvas = document.createElement('canvas'); }
  var c = S.pixCanvas;
  if (c.width !== w) { c.width = w; }
  if (c.height !== h) { c.height = h; }
  var g = c.getContext('2d');
  var img = g.createImageData(w, h);
  var d = img.data;
  for (var i = 0; i < w * h; i++) {
    var p = pal + u8[a + i] * 4;
    d[i * 4] = u8[p + 2];
    d[i * 4 + 1] = u8[p + 1];
    d[i * 4 + 2] = u8[p];
    d[i * 4 + 3] = 255;
  }
  g.putImageData(img, 0, 0);
  S.ctx.imageSmoothingEnabled = false;
  S.ctx.drawImage(c, x, y, dw, dh);
~
JSWORD: draw-indexed-key { a w h pal key x y dw dh }
  var S = context.sdl;
  if (!S.need()) { return; }
  if (!S.pixCanvas) { S.pixCanvas = document.createElement('canvas'); }
  var c = S.pixCanvas;
  if (c.width !== w) { c.width = w; }
  if (c.height !== h) { c.height = h; }
  var g = c.getContext('2d');
  var img = g.createImageData(w, h);
  var d = img.data;
  for (var i = 0; i < w * h; i++) {
    var k = u8[a + i];
    var p = pal + k * 4;
    d[i * 4] = u8[p + 2];
    d[i * 4 + 1] = u8[p + 1];
    d[i * 4 + 2] = u8[p];
    d[i * 4 + 3] = k === key ? 0 : 255;
  }
  g.putImageData(img, 0, 0);
  S.ctx.imageSmoothingEnabled = false;
  S.ctx.drawImage(c, x, y, dw, dh);
~
JSWORD: pixel@ { x y -- rgb }
  var S = context.sdl;
  if (!S.open) { return 0; }
  var d = S.ctx.getImageData(x, y, 1, 1).data;
  return (d[0] << 16) + (d[1] << 8) + d[2];
~
( paint: the canvas read once, then filled by runs with the pen, as common/flood.fs )
JSWORD: paint { x y }
  var S = context.sdl;
  if (!S.need()) { return; }
  var w = S.w, h = S.h;
  if (x < 0) { return; }   // no bar character in this file: it sits in a string that one ends
  if (y < 0) { return; }
  if (x >= w) { return; }
  if (y >= h) { return; }
  var d = S.ctx.getImageData(0, 0, w, h).data;
  var at = function (i) { return (d[i * 4] << 16) + (d[i * 4 + 1] << 8) + d[i * 4 + 2]; };
  var t = at(y * w + x), seen = new Uint8Array(w * h), st = [x, y];
  var ok = function (px, py) { var i = py * w + px; return !seen[i] && at(i) === t; };
  while (st.length) {
    var py = st.pop(), px = st.pop();
    if (!ok(px, py)) { continue; }
    var l = px, r = px;
    while (l > 0 && ok(l - 1, py)) { l--; }
    while (r < w - 1 && ok(r + 1, py)) { r++; }
    for (var k = l; k <= r; k++) { seen[py * w + k] = 1; }
    S.ctx.fillRect(l, py, r - l + 1, 1);
    for (var dy = -1; dy <= 1; dy += 2) {
      var ny = py + dy, inrun = false;
      if (ny < 0) { continue; }
      if (ny >= h) { continue; }
      for (var k2 = l; k2 <= r; k2++) {
        if (ok(k2, ny)) { if (!inrun) { st.push(k2, ny); inrun = true; } } else { inrun = false; }
      }
    }
  }
~

( ---- Timing: flip waits for the next animation frame ---- )
JSWORD: ticks { -- ms }
  return Math.floor(performance.now());
~
: delay ( ms -- ) ms ;
0 value dt   0 value last-flip
JSWORD: frame-start { }
  var S = context.sdl;
  S.frame = false;
  requestAnimationFrame(function() { S.frame = true; });
~
JSWORD: frame-ready? { -- f }
  return context.sdl.frame ? -1 : 0;
~
: flip ( -- )
  frame-start   begin yield frame-ready? until
  ticks dup last-flip - to dt   to last-flip ;

( ---- Input ---- )
255 constant LEFT-BUTTON
254 constant MIDDLE-BUTTON
253 constant RIGHT-BUTTON
208 constant key-left    207 constant key-right
210 constant key-up      209 constant key-down
32 constant key-space    13 constant key-enter    27 constant key-esc
9 constant key-tab       8 constant key-backspace

JSWORD: events { }
  var S = context.sdl;
  for (var i = 0; i < 256; ++i) {
    S.snap[i] = (S.down[i] + S.hit[i]) > 0 ? 1 : 0;
  }
  S.hit.fill(0);
  for (var j = 0; j < 512; ++j) {
    S.ssnap[j] = (S.sdown[j] + S.shit[j]) > 0 ? 1 : 0;
  }
  S.shit.fill(0);
  S.wheel = S.pwheel; S.pwheel = 0;
~
JSWORD: pressed? { k -- f }
  if (k >= 65 && k <= 90) { k += 32; }
  return context.sdl.snap[k & 255] ? -1 : 0;
~
JSWORD: typed { -- n }
  var c = context.sdl.typed.shift();
  return c ? c : 0;
~
JSWORD: unpress { k -- }
  if (k >= 65 && k <= 90) { k += 32; }
  k &= 255;
  context.sdl.down[k] = 0; context.sdl.hit[k] = 0; context.sdl.snap[k] = 0;
~
JSWORD: scan? { k -- f }
  return context.sdl.ssnap[k & 511] ? -1 : 0;
~
JSWORD: pad-button? { p b -- f }
  if (!navigator.getGamepads) { return 0; }
  var pads = navigator.getGamepads();
  var n = -1;
  var g = null;
  for (var i = 0; i < pads.length; i++) {
    if (pads[i]) { n++; if (n === p) { g = pads[i]; break; } }
  }
  if (!g) { return 0; }
  var map = [12, 13, 14, 15, 0, 1, 2, 3];
  b &= 7;
  var k = g.buttons[map[b]];
  if (k && k.pressed) { return -1; }
  if (b < 4 && g.axes.length >= 2) {
    var v = g.axes[b < 2 ? 1 : 0];
    if ((b & 1) ? v > 0.5 : v < -0.5) { return -1; }
  }
  return 0;
~
JSWORD: quit? { -- f }
  return context.sdl.quit ? -1 : 0;
~
JSWORD: quit! { }
  context.sdl.quit = 1;
~
JSWORD: last-key { -- n }
  return context.sdl.lastKey;
~
JSWORD: mouse-x { -- n }
  return context.sdl.mx;
~
JSWORD: mouse-y { -- n }
  return context.sdl.my;
~
JSWORD: wheel { -- n }
  return context.sdl.wheel;
~

( ---- Beeps are scheduled one after the other, hits play over each other ---- )
: setting ( n "name" -- )   ( a setting: 3000 beep-volume sets it, to beep-volume too; name@ reads it )
  create , does> ! ;
0 setting wave   3000 setting beep-volume
: wave@ ( -- n ) [ ' wave >body ] literal @ ;
: beep-volume@ ( -- n ) [ ' beep-volume >body ] literal @ ;
JSWORD: js-beep { freq ms w vol }
  var S = context.sdl;
  S.ensureAudio();
  var ac = S.ac;
  if (!ac) { return; }
  if (ac.state !== 'running') { return; }
  var t = Math.max(ac.currentTime, S.beepEnd);
  if (t - ac.currentTime > (S.ahead ? S.ahead : 2)) { return; }
  var d = ms / 1000;
  var g = ac.createGain();
  var level = (freq > 0 ? vol : 0) / 32768;
  var env = S.env;
  if (env && freq > 0) {
    // attack, decay to the sustain level, hold, release over the end of the note
    var a = Math.min(env.a, d);
    var dc = Math.min(env.d, Math.max(0, d - a));
    var sl = level * env.s;
    var rs = Math.max(d - env.r, a + dc);
    g.gain.setValueAtTime(a > 0 ? 0 : level, t);
    if (a > 0) { g.gain.linearRampToValueAtTime(level, t + a); }
    if (dc > 0) { g.gain.linearRampToValueAtTime(sl, t + a + dc); } else { g.gain.setValueAtTime(sl, t + a); }
    if (rs > a + dc) { g.gain.setValueAtTime(sl, t + rs); }
    g.gain.linearRampToValueAtTime(0, t + d);
  } else {
    g.gain.setValueAtTime(level, t);
    g.gain.setValueAtTime(level, t + Math.max(0, d - 0.01));
    g.gain.linearRampToValueAtTime(0, t + d);
  }
  g.connect(ac.destination);
  var src = S.makeSource(w, freq, t);
  src.connect(g);
  S.track(src);
  src.start(t); src.stop(t + d);
  S.beepEnd = t + d;
~
JSWORD: js-adsr { on a d s r }
  context.sdl.env = on ? { a: a / 1000, d: d / 1000, s: s / 100, r: r / 1000 } : null;
~
JSWORD: js-ahead { s }
  context.sdl.ahead = s;
~
( Several voices start together: each one is scheduled from the same time )
JSWORD: js-chord-start { }
  var S = context.sdl;
  S.ensureAudio();
  if (!S.ac) { return; }
  S.chordT = Math.max(S.ac.currentTime, S.beepEnd);
  S.chordEnd = S.chordT;
~
JSWORD: js-voice-start { }
  var S = context.sdl;
  if (!S.ac) { return; }
  S.beepEnd = S.chordT;
~
JSWORD: js-voice-end { }
  var S = context.sdl;
  if (!S.ac) { return; }
  S.chordEnd = Math.max(S.chordEnd, S.beepEnd);
~
JSWORD: js-chord-end { }
  var S = context.sdl;
  if (!S.ac) { return; }
  S.beepEnd = S.chordEnd;
~
\ ADSR envelope of the beeps (and of play): attack, decay in ms, sustain in percent, release in ms
\ (the release is the end of the note, not added to it). Off by default: the old short fade.
0 value env-on   0 value env-a   0 value env-d   100 value env-s   0 value env-r
: adsr ( a d s r -- ) 0 max to env-r  0 max 100 min to env-s  0 max to env-d  0 max to env-a  -1 to env-on
  -1 env-a env-d env-s env-r js-adsr ;
: adsr@ ( -- a d s r ) env-a env-d env-s env-r ;
: adsr-off ( -- ) 0 to env-on  0 0 0 0 0 js-adsr ;
: beep ( freq ms -- ) wave@ beep-volume@ js-beep ;

( ---- Waves by name, and play: notes typed fast ---- )
: square 0 wave ;   : triangle 1 wave ;   : saw 2 wave ;   : noise 3 wave ;   : sine 4 wave ;
\ s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play     queues the notes, like beep. Letters c d e f g a b,
\ # or + sharp, - flat, then a length (4 is a quarter, 8 an eighth, a dot lengthens by half);
\ r rest; o4 octave, < and > one down or up; l8 default length; t120 tempo (quarters a minute);
\ w1 the wave; p a rest too; n49 a note by number (n0 a rest, n49 is the middle C); c4&c8 ties two notes of
\ the same pitch; v8 the volume 0 to 15. Spaces are free. The settings stay from one play to the next.
create semis 262 , 277 , 294 , 311 , 330 , 349 , 370 , 392 , 415 , 440 , 466 , 494 ,   ( octave 4 )
create letters 9 c, 11 c, 0 c, 2 c, 4 c, 5 c, 7 c,                                      ( a b c d e f g )
4 value p-oct   4 value p-len   120 value p-tempo   0 value p-a   0 value p-n
defer p-out   ' beep is p-out
: p-peek ( -- c ) p-n 0> if p-a c@ else 0 then ;
: p-next ( -- ) 1 +to p-a  -1 +to p-n ;
: p-num ( -- n f )   ( the digits at the cursor, and whether there were any )
  0 0 { n any }
  begin p-peek dup [char] 0 >= swap [char] 9 <= and while
    n 10 * p-peek [char] 0 - + to n  -1 to any  p-next
  repeat n any ;
: p-acc ( -- n )   ( # + sharps and - flats after a letter )
  0 begin
    p-peek dup [char] # = over [char] + = or if drop 1+ p-next 0
    else [char] - = if 1- p-next 0 else -1 then then
  until ;
: p-dur ( -- ms )   ( a length and its dots )
  p-num 0= if drop p-len then
  240000 p-tempo / swap /
  begin p-peek [char] . = while 3 2 */ p-next repeat ;
: p-freq ( semitones from c4 -- hz )
  120 + 12 /mod 10 - swap cells semis + @ swap
  dup 0< if negate rshift else lshift then ;
0 value p-pf   0 value p-pm   0 value p-tie   ( the note waiting, and a & before the next one )
: p-flush ( -- ) p-pm if p-pf p-pm p-out 0 to p-pm then ;
: p-emit ( freq ms -- )   ( a note tied with & to one of the same pitch is made longer )
  { f m }
  p-tie p-pm 0<> and  f p-pf = and if m +to p-pm 0 to p-tie exit then
  0 to p-tie  p-flush  m to p-pm  f to p-pf ;
: p-note ( c -- )
  [char] a - letters + c@  p-acc +  p-oct 4 - 12 * +  p-freq  p-dur p-emit ;
: p-rest ( -- ) 0 p-dur p-emit ;
: p-number ( -- )   ( n<k>: the note k semitones above the C of octave 0, n0 is a rest )
  p-num 0= if drop exit then
  dup 0= if drop p-rest exit then
  49 - p-freq p-dur p-emit ;
: p-step ( -- )
  p-peek p-next 32 or
  dup [char] a >= over [char] g <= and if p-note exit then
  dup [char] r = over [char] p = or if drop p-rest exit then
  dup [char] n = if drop p-number exit then
  dup [char] & = if drop -1 to p-tie exit then
  dup [char] v = if drop p-flush p-num if 0 max 15 min 400 * beep-volume else drop then exit then
  dup [char] o = if drop p-num if 0 max 8 min to p-oct else drop then exit then
  dup [char] l = if drop p-num if 1 max to p-len else drop then exit then
  dup [char] t = if drop p-num if 20 max to p-tempo else drop then exit then
  dup [char] w = if drop p-flush p-num if wave else drop then exit then
  dup [char] < = if drop p-oct 0> if -1 +to p-oct then exit then
  dup [char] > = if drop p-oct 8 < if 1 +to p-oct then exit then
  drop ;
( ---- Several voices: s" o4 c d e, o3 c2 g2" play ---- )
\ The voices are separated by commas (4 at most, 512 notes each) and start together. Each one
\ begins with the octave, length, tempo, wave and volume the play started with.
4 constant p-voices   512 constant p-max
create p-evs p-voices p-max * 4 * cells allot      ( by note: frequency, ms, wave, volume )
create p-cnt p-voices cells allot                  ( notes of each voice )
0 value p-v   0 value p-nv   0 value p-k
: p-slot ( v k -- a ) swap p-max * + 4 * cells p-evs + ;
: p-rec ( freq ms -- )
  p-v dup cells p-cnt + @ { f m v k }
  k p-max < if
    f  m  wave@  beep-volume@  v k p-slot
    >r r@ 3 cells + ! r@ 2 cells + ! r@ cell+ ! r> !
    1 v cells p-cnt + +!
  then ;
: p-comma ( a n -- i )   ( the index of the first comma, or n )
  { a n } n 0 ?do a i + c@ [char] , = if i unloop exit then loop n ;
: p-run ( a n -- ) to p-n to p-a  begin p-n 0> while p-step repeat p-flush ;
: p-parse ( a n -- )   ( fills p-evs and p-cnt, one voice for each part between commas )
  p-oct p-len p-tempo wave@ beep-volume@ { a n o l t w vol }
  p-cnt p-voices cells erase   0 to p-v
  ['] p-rec is p-out
  begin n 0> p-v p-voices < and while
    o to p-oct  l to p-len  t to p-tempo  w wave  vol beep-volume
    a n p-comma to p-k
    a p-k p-run
    p-k 1+ n min to p-k   p-k +to a   p-k negate +to n
    1 +to p-v
  repeat
  p-v to p-nv   ['] beep is p-out ;
: p-event ( e -- ) { e } e @ e cell+ @ e 2 cells + @ e 3 cells + @ js-beep ;
: p-mix ( -- )   ( schedules the voices from the same moment )
  js-chord-start
  p-nv 0 ?do
    js-voice-start
    i cells p-cnt + @ 0 ?do j i p-slot p-event loop
    js-voice-end
  loop
  js-chord-end ;
\ A tune is scheduled whole, so the usual 2 s look-ahead of a beep is lifted while it is.
: play ( a n -- )
  600 js-ahead
  2dup p-comma over = if p-run 2 js-ahead exit then
  p-parse p-mix 2 js-ahead ;
0 setting pitch-drop
: pitch-drop@ ( -- n ) [ ' pitch-drop >body ] literal @ ;
0 setting hit-pan      ( where the next hits are: -100 left, 0 middle, 100 right )
: hit-pan@ ( -- n ) [ ' hit-pan >body ] literal @ ;
2205 value latency   ( no effect in a browser: WebAudio schedules the sound itself )
JSWORD: js-hit { freq ms w vol fall pan }
  var S = context.sdl;
  S.ensureAudio();
  var ac = S.ac;
  if (!ac) { return; }
  if (ac.state !== 'running') { return; }
  if (S.nodes.length > 24) { return; }
  var t = ac.currentTime;
  var d = ms / 1000;
  var g = ac.createGain();
  g.gain.setValueAtTime(vol / 32768, t);
  g.gain.linearRampToValueAtTime(0, t + d);
  if (pan && ac.createStereoPanner) {
    var place = ac.createStereoPanner();
    place.pan.value = Math.max(-1, Math.min(1, pan / 100));
    g.connect(place); place.connect(ac.destination);
  } else { g.connect(ac.destination); }
  var src = S.makeSource(w, freq, t);
  if (w !== 3) {
    src.frequency.linearRampToValueAtTime(Math.max(1, freq * (100 - fall) / 100), t + d);
  }
  src.connect(g);
  S.track(src);
  src.start(t); src.stop(t + d);
  S.hitEnd = Math.max(S.hitEnd, t + d);
~
: drum-hit ( freq ms -- ) wave@ beep-volume@ pitch-drop@ hit-pan@ js-hit ;
JSWORD: silence { }
  context.sdl.silence();
~
2500 value tune-level   ( amplitude of the notes of a tune, 0 to 32767 )
: music-volume ( 0..128 -- ) 2500 * 128 / to tune-level ;
: soundfont? ( a n -- f ) 2drop 0 ;   ( a browser has no soundfont: tunes use oscillators )
: soundfont ( a n -- ) 2drop ;
JSWORD: audio-queue { a n }
  var S = context.sdl;
  S.ensureAudio();
  var ac = S.ac;
  if (!ac) { return; }
  if (ac.state !== 'running') { return; }
  if (n <= 0) { return; }
  var b = ac.createBuffer(1, n, 44100);
  var d = b.getChannelData(0);
  for (var i = 0; i < n; i++) {
    var v = u8[a + 2 * i] + u8[a + 2 * i + 1] * 256;
    if (v > 32767) { v -= 65536; }
    d[i] = v / 32768;
  }
  var t = Math.max(ac.currentTime + 0.03, S.pcmEnd ? S.pcmEnd : 0);
  var src = ac.createBufferSource();
  src.buffer = b;
  src.connect(ac.destination);
  S.track(src);
  src.start(t);
  S.pcmEnd = t + n / 44100;
~
\ A browser always has two channels: these three only keep the same program running here.
: audio-stereo ( -- ) ;
: audio-mono ( -- ) ;
JSWORD: audio-queue2 { a n }
  var S = context.sdl;
  S.ensureAudio();
  var ac = S.ac;
  if (!ac) { return; }
  if (ac.state !== 'running') { return; }
  if (n <= 0) { return; }
  var b = ac.createBuffer(2, n, 44100);
  for (var c = 0; c < 2; c++) {
    var d = b.getChannelData(c);
    for (var i = 0; i < n; i++) {
      var p = a + 4 * i + 2 * c;
      var v = u8[p] + u8[p + 1] * 256;
      if (v > 32767) { v -= 65536; }
      d[i] = v / 32768;
    }
  }
  var t = Math.max(ac.currentTime + 0.03, S.pcmEnd ? S.pcmEnd : 0);
  var src = ac.createBufferSource();
  src.buffer = b;
  src.connect(ac.destination);
  S.track(src);
  src.start(t);
  S.pcmEnd = t + n / 44100;
~
JSWORD: audio-queued { -- n }
  var S = context.sdl;
  if (!S.ac) { return 0; }
  if (!S.pcmEnd) { return 0; }
  return Math.max(0, Math.floor((S.pcmEnd - S.ac.currentTime) * 44100));
~
JSWORD: beeping? { -- f }
  var S = context.sdl;
  return (S.ac && Math.max(S.beepEnd, S.hitEnd) > S.ac.currentTime) ? -1 : 0;
~
JSWORD: audio-open { }
  context.sdl.ensureAudio();
~
JSWORD: audio-open? { -- f }
  var S = context.sdl;
  return (S.ac && S.ac.state === 'running') ? -1 : 0;
~

( ---- Images, the words of sdl2-image ---- )
\ The browser loads a file in the background: load-image waits for it. A name
\ with directories that is not found is tried again without them, as on Linux.
JSWORD: js-load-image { a n -- h }
  return context.sdl.loadImage(GetString(a, n));
~
JSWORD: image-state { h -- n }
  var r = context.sdl.images[h];
  return r ? r.state : -1;
~
: load-image ( a n -- img )
  js-load-image { h }
  begin h image-state 0= while yield repeat
  h image-state 0< if s" image not found" type cr -1 throw then
  h ;
JSWORD: free-image { h }
  var S = context.sdl;
  if (S.images[h]) { S.images[h] = null; }
~
JSWORD: image-w { h -- n }
  var r = context.sdl.images[h];
  return r ? r.w : 0;
~
JSWORD: image-h { h -- n }
  var r = context.sdl.images[h];
  return r ? r.h : 0;
~
: image-size ( img -- w h ) dup image-w swap image-h ;
JSWORD: draw-part { img sx sy sw sh x y w h }
  context.sdl.drawImage(img, sx, sy, sw, sh, x, y, w, h);
~
JSWORD: draw-size { img x y w h }
  var S = context.sdl;
  var r = S.images[img];
  if (r) { S.drawImage(img, 0, 0, r.w, r.h, x, y, w, h); }
~
JSWORD: draw { img x y }
  var S = context.sdl;
  var r = S.images[img];
  if (r) { S.drawImage(img, 0, 0, r.w, r.h, x, y, r.w, r.h); }
~
JSWORD: image-alpha { img a }
  var r = context.sdl.images[img];
  if (r) { r.alpha = a & 255; }
~
JSWORD: image-tint { img c }
  var r = context.sdl.images[img];
  if (r) { r.tint = c & 16777215; }
~

previous previous previous
forth definitions
: sdl2 ( -- ) gfx definitions ;   \ the first name of gfx: sdl2 definitions, also sdl2 still work
\ called again (a second program), gfx is where the words go, as the first time
: gfx ( -- ) sdl2 ;
gfx definitions
| ['] evaluate with-layers ;
: gfx ( -- ) sdl2 ;   \ loads the drawing, keys and sound words (the vocabulary gfx)
: graphic ( -- )   ( the drawing words at the prompt: 10 10 150 140 line )
  sdl2  s" graphic-on" evaluate ;
( Typed at the prompt before graphic, a drawing word opens the drawing area first: 10 10 150 140 line )
( The sdl2 words, once loaded, are found before these ones. )
: line graphic s" line" evaluate ;
: box graphic s" box" evaluate ;
: dot graphic s" dot" evaluate ;
: plot graphic s" plot" evaluate ;
: lineto graphic s" lineto" evaluate ;
: paint graphic s" paint" evaluate ;
: hline graphic s" hline" evaluate ;
: frame graphic s" frame" evaluate ;
: disc graphic s" disc" evaluate ;
: circle graphic s" circle" evaluate ;
: cls graphic s" cls" evaluate ;
: color graphic s" color" evaluate ;
: rgb graphic s" rgb" evaluate ;
: rgba graphic s" rgba" evaluate ;
: alpha graphic s" alpha" evaluate ;
: ink graphic s" ink" evaluate ;
: black graphic s" black" evaluate ;
: white graphic s" white" evaluate ;
: red graphic s" red" evaluate ;
: green graphic s" green" evaluate ;
: blue graphic s" blue" evaluate ;
: yellow graphic s" yellow" evaluate ;
: cyan graphic s" cyan" evaluate ;
: magenta graphic s" magenta" evaluate ;
: orange graphic s" orange" evaluate ;
: purple graphic s" purple" evaluate ;
: pink graphic s" pink" evaluate ;
: brown graphic s" brown" evaluate ;
: gray graphic s" gray" evaluate ;
: sdl2-image ( -- ) sdl2 ;   ( the image words are part of sdl2 here )
: sdl2-mixer ( -- ) sdl2 ;   ( music and soundfont words, see sdl2-abc for tunes )
: gfx-image ( -- ) sdl2 ;   ( the same, under the names of gfx; no gfx-font: no text words here )
: gfx-sound ( -- ) sdl2 ;

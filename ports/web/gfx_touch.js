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

// The touch layer shared by the game pages (gfx_loderunner.html, gfx_corridor.html,
// gfx_pacman.html): buttons that hold a key, a floating stick, and the "Play again"
// screen. Everything goes through context.sdl.down, the same codes as the keyboard,
// so the game is the very same file as on Linux.
window.LugTouch = (function() {
  function sdl() { return window.lugforth && window.lugforth.sdl; }
  function setkey(code, on) {
    var S = sdl();
    if (!S) { return; }
    if (on && !S.down[code]) { S.hit[code] = 1; }
    S.down[code] = on ? 1 : 0;
  }

  // A button holds the key `code` while a finger (or the mouse) is on it.
  function bind(id, code) {
    var el = document.getElementById(id);
    function down(e) {
      var S = sdl();
      e.preventDefault(); e.stopPropagation();
      if (!S || !S.open) { return; }
      if (S.ensureAudio) { S.ensureAudio(); }
      setkey(code, true);
      el.classList.add('on');
      el.setPointerCapture(e.pointerId);
    }
    function up() { setkey(code, false); el.classList.remove('on'); }
    el.addEventListener('pointerdown', down);
    el.addEventListener('pointerup', up);
    el.addEventListener('pointercancel', up);
    el.addEventListener('lostpointercapture', up);
    el.addEventListener('contextmenu', function(e) { e.preventDefault(); });
  }

  // A floating stick. The finger lands in `zone`: that is the middle of the stick
  // (a ring and a knob show it, a faint ring shows where to put the finger), and
  // while the finger stays on the glass the move from there is read.
  //   mode 'dir'    four arrows (208 207 210 209), nothing for a small move: the
  //                 stronger axis wins, `vbias` below 1 favors up and down (ladders),
  //                 axes 'h' keeps left and right only (Space Invaders), 'hd' left,
  //                 right and down (Tetris), diag: true reads both axes at once
  //   mode 'analog' the pointer of the game moves at a speed that follows the
  //                 push, with the mouse button held: a game that follows a mouse
  //                 drag (Corridor) gets an analog stick; gainx and gainy are the
  //                 pixels of the game screen a frame at full push
  function stick(o) {
    var zone = document.getElementById(o.zone);
    var ring = document.createElement('div'), knob = document.createElement('div');
    var base = 'display:none;position:fixed;z-index:100001;pointer-events:none;border-radius:50%;box-sizing:border-box;';
    var RAD = o.rad || 44, color = o.color || '240,192,32', active = null, cx = 0, cy = 0, vx = 0, vy = 0;
    ring.style.cssText = base + 'width:' + 2 * RAD + 'px;height:' + 2 * RAD + 'px;margin:-' + RAD + 'px 0 0 -' + RAD + 'px;' +
      'border:2px solid rgba(' + color + ',0.55);';
    knob.style.cssText = base + 'width:' + RAD + 'px;height:' + RAD + 'px;margin:-' + RAD / 2 + 'px 0 0 -' + RAD / 2 + 'px;' +
      'background:rgba(' + color + ',0.45);';
    document.body.appendChild(ring); document.body.appendChild(knob);
    function put(el, x, y) { el.style.left = x + 'px'; el.style.top = y + 'px'; }
    function idle() {
      var r = zone.getBoundingClientRect();
      put(ring, r.left + r.width / 2, r.top + r.height / 2);
      ring.style.opacity = 0.35; knob.style.display = 'none';
    }
    function arrows(l, r, u, d) { setkey(208, l); setkey(207, r); setkey(210, u); setkey(209, d); }
    function aim(e) {
      var dx = e.clientX - cx, dy = e.clientY - cy, m = Math.hypot(dx, dy), k = m > RAD ? RAD / m : 1;
      put(knob, cx + dx * k, cy + dy * k);
      if (o.mode === 'analog') {
        vx = Math.abs(dx) < RAD * 0.1 ? 0 : Math.max(-1, Math.min(1, dx / RAD));
        vy = Math.abs(dy) < RAD * 0.1 ? 0 : Math.max(-1, Math.min(1, dy / RAD));
        return;
      }
      if (o.axes === 'hd') { dy = Math.max(dy, 0); m = Math.hypot(dx, dy); }   // left, right and down only (Tetris)
      if (m < RAD * (o.dead || 0.2)) { arrows(0, 0, 0, 0); return; }
      if (o.diag) {   // both axes at once (walking and turning): each one when it is far enough
        var t = RAD * (o.dead || 0.2);
        arrows(dx < -t, dx > t, dy < -t, dy > t); return;
      }
      if (o.axes === 'h') { arrows(dx < 0, dx > 0, 0, 0); return; }
      if (Math.abs(dy) >= (o.vbias || 1) * Math.abs(dx)) { arrows(0, 0, dy < 0, dy > 0); }
      else { arrows(dx < 0, dx > 0, 0, 0); }
    }
    function rest() {
      active = null; vx = vy = 0;
      if (o.mode === 'analog') { setkey(255, false); } else { arrows(0, 0, 0, 0); }
      idle();
    }
    zone.addEventListener('pointerdown', function(e) {
      e.preventDefault(); e.stopPropagation();
      var S = sdl();
      if (!S || !S.open || active !== null) { return; }
      if (S.ensureAudio) { S.ensureAudio(); }
      active = e.pointerId; zone.setPointerCapture(e.pointerId);
      cx = e.clientX; cy = e.clientY;
      put(ring, cx, cy); ring.style.opacity = 1; knob.style.display = 'block';
      if (o.mode === 'analog') { setkey(255, true); }
      aim(e);
    });
    zone.addEventListener('pointermove', function(e) { if (e.pointerId === active) { aim(e); } });
    function end(e) { if (e.pointerId === active) { rest(); } }
    zone.addEventListener('pointerup', end);
    zone.addEventListener('pointercancel', end);
    zone.addEventListener('lostpointercapture', end);
    zone.addEventListener('contextmenu', function(e) { e.preventDefault(); });
    if (o.mode === 'analog') {
      setInterval(function() {
        var S = sdl();
        if (!S || active === null) { return; }
        S.mx += Math.round(vx * (o.gainx || 5)); S.my += Math.round(vy * (o.gainy || 4));
      }, 16);
    }
    return { idle: idle, visible: function(on) { ring.style.display = on ? 'block' : 'none'; if (!on) { knob.style.display = 'none'; } else if (active === null) { idle(); } } };
  }

  // Show the controls while the game screen is open (on a touch screen, or with
  // ?touch), and "Play again" when the game closes it (Esc): the Forth file ends with bye.
  function run(o) {
    var was = false;
    setInterval(function() {
      var S = sdl(), open = !!(S && S.open);
      document.getElementById(o.pad).style.display = open && touch ? 'block' : 'none';
      (o.sticks || []).forEach(function(s) { s.visible(open && touch); });
      if (was && !open) { document.getElementById(o.again).style.display = 'flex'; }
      was = open;
    }, 300);
  }

  var touch = /[?&]touch\b/.test(location.search) || 'ontouchstart' in window || navigator.maxTouchPoints > 0;
  // Press a key for a moment, once the game screen is open (a setting to change at the start)
  function tap(code, after) {
    var t = setInterval(function() {
      var S = sdl();
      if (!S || !S.open) { return; }
      clearInterval(t);
      setTimeout(function() { setkey(code, true); setTimeout(function() { setkey(code, false); }, 120); }, after || 500);
    }, 100);
  }
  return { bind: bind, stick: stick, run: run, touch: touch, tap: tap, setkey: setkey };
})();

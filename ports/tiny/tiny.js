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

// lugforth-tiny in JavaScript: main.c, the same 8 primitives and the same
// image (tiny.img, cells of 64 bits). JavaScript has no 64-bit integer that
// is fast, so a cell is two 32-bit halves, read and written through a
// DataView (a Forth address is any byte: c@ reads a cell at an odd address).
// Browser: <script src="tiny.js">, node: require('./tiny.js').
//
//   var t = new Tiny(imageBytes, { out: function(code) {...} });
//   t.feed(text);           // the sources, then what the user types
//   t.run(maxSteps);        // 'wait' (needs a key), 'bye' or 'budget'
//
// The cell 0 is 1 once the input is a terminal (main.c does it when stdin
// is one, as it starts to read it): { tty: true } does it when the text given
// to feed() is used up, and t.tty() does it by hand.

(function(root) {
  'use strict';
  var SIZE = 1 << 20, MASK = SIZE - 1, SP = 8, RP = 16, START = 24;

  function Tiny(image, opts) {
    opts = opts || {};
    this.mem = new Uint8Array(SIZE + 8);
    this.mem.set(image.subarray(0, Math.min(image.length, SIZE)));
    this.dv = new DataView(this.mem.buffer);
    this.out = opts.out || function() {};
    this.queue = [];          // pending input: strings, one after the other
    this.cur = null;          // the string being read, and where
    this.pos = 0;
    this.ip = this.dv.getInt32(START, true) & MASK;
    this.steps = 0;
    this.ttyOnEmpty = !!opts.tty;   // like main.c with a terminal: cell 0 is set
    this.ttySet = false;            // when the sources run out
  }

  Tiny.prototype.feed = function(text) { this.queue.push(text); };
  Tiny.prototype.tty = function() { this.dv.setInt32(0, 1, true); };

  // Next input byte, or -1 when there is none for now.
  Tiny.prototype.nextChar = function() {
    for (;;) {
      if (this.cur !== null && this.pos < this.cur.length) {
        var c = this.cur.charCodeAt(this.pos++);
        // UTF-8: the Forth reads bytes
        if (c < 128) return c;
        var bytes = unescape(encodeURIComponent(String.fromCharCode(c)));
        // a character above 127 becomes several bytes: put the rest back
        this.cur = this.cur.slice(0, this.pos - 1) + bytes + this.cur.slice(this.pos);
        this.pos--;
        return this.cur.charCodeAt(this.pos++);
      }
      if (this.queue.length) { this.cur = this.queue.shift(); this.pos = 0; continue; }
      // the sources are read and the user is next: the Forth says "ok" (main.c)
      if (this.ttyOnEmpty && !this.ttySet) { this.ttySet = true; this.tty(); }
      return -1;
    }
  };

  // Runs at most maxSteps steps of NEXT. Returns 'budget' (steps used up),
  // 'wait' (KEY with no input: feed, then run again) or 'bye'.
  Tiny.prototype.run = function(maxSteps) {
    var dv = this.dv, ip = this.ip, n = maxSteps, w, a, al, ah, bl, bh, s, r, c;
    var mem = this.mem;
    while (n-- > 0) {
      if (ip === 0) { this.ip = 0; this.steps += maxSteps - n; return 'bye'; }
      w = dv.getInt32(ip & MASK, true) & MASK;
      ip += 8;
      switch (dv.getInt32(w, true)) {
        case 0:   // ENTER
          r = (dv.getInt32(RP, true) - 8) | 0;
          dv.setInt32(RP, r, true); dv.setInt32(RP + 4, 0, true);
          dv.setInt32(r & MASK, ip, true); dv.setInt32((r & MASK) + 4, 0, true);
          ip = w + 8;
          break;
        case 1:   // EXIT
          r = dv.getInt32(RP, true);
          ip = dv.getInt32(r & MASK, true);
          dv.setInt32(RP, (r + 8) | 0, true); dv.setInt32(RP + 4, 0, true);
          break;
        case 2:   // @
          s = dv.getInt32(SP, true) & MASK;
          a = dv.getInt32(s, true) & MASK;
          dv.setInt32(s, dv.getInt32(a, true), true);
          dv.setInt32(s + 4, dv.getInt32(a + 4, true), true);
          break;
        case 3:   // !
          s = dv.getInt32(SP, true) & MASK;
          a = dv.getInt32(s, true) & MASK;
          al = dv.getInt32(s + 8, true); ah = dv.getInt32(s + 12, true);
          // the stack pointer first: ! may write the stack pointer itself
          dv.setInt32(SP, (s + 16) | 0, true); dv.setInt32(SP + 4, 0, true);
          dv.setInt32(a, al, true); dv.setInt32(a + 4, ah, true);
          break;
        case 4:   // sp@
          s = dv.getInt32(SP, true); bh = dv.getInt32(SP + 4, true);
          a = (s - 8) | 0;
          dv.setInt32(SP, a, true); dv.setInt32(SP + 4, 0, true);
          dv.setInt32(a & MASK, s, true); dv.setInt32((a & MASK) + 4, bh, true);
          break;
        case 5:   // rp@
          s = dv.getInt32(SP, true);
          a = (s - 8) | 0;
          dv.setInt32(SP, a, true); dv.setInt32(SP + 4, 0, true);
          dv.setInt32(a & MASK, dv.getInt32(RP, true), true);
          dv.setInt32((a & MASK) + 4, dv.getInt32(RP + 4, true), true);
          break;
        case 6:   // 0=
          s = dv.getInt32(SP, true) & MASK;
          c = (dv.getInt32(s, true) | dv.getInt32(s + 4, true)) ? 0 : -1;
          dv.setInt32(s, c, true); dv.setInt32(s + 4, c, true);
          break;
        case 7:   // +
          s = dv.getInt32(SP, true) & MASK;
          bl = dv.getInt32(s, true); bh = dv.getInt32(s + 4, true);
          al = dv.getInt32(s + 8, true); ah = dv.getInt32(s + 12, true);
          a = (al >>> 0) + (bl >>> 0);
          dv.setInt32(s + 8, a | 0, true);
          dv.setInt32(s + 12, (ah + bh + (a > 0xFFFFFFFF ? 1 : 0)) | 0, true);
          dv.setInt32(SP, (s + 8) | 0, true); dv.setInt32(SP + 4, 0, true);
          break;
        case 8:   // nand
          s = dv.getInt32(SP, true) & MASK;
          dv.setInt32(s + 8, ~(dv.getInt32(s + 8, true) & dv.getInt32(s, true)), true);
          dv.setInt32(s + 12, ~(dv.getInt32(s + 12, true) & dv.getInt32(s + 4, true)), true);
          dv.setInt32(SP, (s + 8) | 0, true); dv.setInt32(SP + 4, 0, true);
          break;
        case 9:   // key
          c = this.nextChar();
          if (c < 0) { ip -= 8; this.ip = ip; this.steps += maxSteps - n; return 'wait'; }
          s = (dv.getInt32(SP, true) - 8) | 0;
          dv.setInt32(SP, s, true); dv.setInt32(SP + 4, 0, true);
          dv.setInt32(s & MASK, c, true); dv.setInt32((s & MASK) + 4, 0, true);
          break;
        case 10:  // emit
          s = dv.getInt32(SP, true) & MASK;
          this.out(dv.getInt32(s, true) & 255);
          dv.setInt32(SP, (s + 8) | 0, true); dv.setInt32(SP + 4, 0, true);
          break;
        default:
          throw new Error('bad code field at ' + w);
      }
    }
    this.ip = ip;
    this.steps += maxSteps;
    return 'budget';
  };

  if (typeof module !== 'undefined' && module.exports) module.exports = Tiny;
  else root.Tiny = Tiny;
})(typeof self !== 'undefined' ? self : this);

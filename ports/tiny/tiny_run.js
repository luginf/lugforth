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

// node tiny_run.js image.bin [source.fs ...]: lugforth-tiny (main.c) with tiny.js,
// the sources read and then the end of the input, as with `</dev/null`.
// TINY_STEPS=1 prints the number of NEXT steps at the end, on stderr.

'use strict';
const fs = require('fs');
const Tiny = require(__dirname + '/tiny.js');

const [image, ...sources] = process.argv.slice(2);
if (!image) { console.error('usage: node tiny_run.js image [source ...]'); process.exit(1); }
const out = [];
const flush = () => { if (out.length) { fs.writeSync(1, Buffer.from(out)); out.length = 0; } };
const t = new Tiny(new Uint8Array(fs.readFileSync(image)), { out: c => { out.push(c); if (out.length > 65536) flush(); } });
// the sources are bytes: read them as such (latin1 keeps each byte a character)
for (const s of sources) t.feed(fs.readFileSync(s, 'latin1'));
let r;
while ((r = t.run(50000000)) === 'budget') ;
flush();
if (process.env.TINY_STEPS) console.error('steps: ' + t.steps);
process.exit(0);

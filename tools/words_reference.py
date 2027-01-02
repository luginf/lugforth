#!/usr/bin/env python3

# Copyright 2026 Luginfo10
# https://luginf.github.io/lugforth/
#
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.

"""Writes docs/en/12_WORDS.md, a reference of the words of Lugforth.

The list of words is taken from the real interpreters (out/posix/lugforth, and
out/web/lugforth.js run by node), so it is exact. Each word is described from
what the project already says about it, in this order:
  1. the reference pages attic/oldsite/*.html,
  2. tools/words_notes.py (short notes for the words the pages leave out),
  3. the stack comment in the Forth sources, or the C function a word calls,
and words of the ANS Forth standard are marked. Build first (ninja posix web).

    python3 tools/words_reference.py
"""

import glob, html, json, os, re, subprocess, sys, tempfile, zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/'
sys.path.insert(0, ROOT + 'tools')
from words_notes import NOTES

POSIX_VOCABS = ['forth', 'internals', 'posix', 'structures', 'streams', 'tasks',
                'ansi', 'editor', 'sockets', 'x11', 'graphics', 'httpd',
                'telnetd', 'web-interface', 'termios', 'visual', 'recognizers', 'threads']
WEB_VOCABS = ['forth', 'internals', 'web', 'structures', 'streams', 'tasks',
              'ansi', 'editor', 'graphics', 'recognizers']

# ---- Names of ANS Forth 2012 words (only those we are sure about) ----
ANS_TEXT = """
! # #> #s ' ( * */ */mod + +! +loop , - . ." / /mod 0< 0= 1+ 1- 2! 2* 2/ 2@ 2drop 2dup 2over 2swap
: ; < <# = > >body >in >number >r ?dup @ abort abort" abs accept align aligned allot and base begin
bl c! c, c@ cell+ cells char char+ chars constant count cr create decimal depth do does> drop dup
else emit environment? evaluate execute exit fill find fm/mod here hold i if immediate invert j key
leave literal loop lshift m* max min mod move negate or over postpone quit r> r@ recurse repeat rot
rshift s" s>d sign sm/rem source space spaces state swap then type u. u< um* um/mod unloop until
variable while word xor [ ['] [char] ]
#tib .( .r 0<> 0> 2>r 2r> 2r@ :noname <> ?do action-of again buffer: c" case compile, defer defer!
defer@ endcase endof erase false hex holds is marker nip of pad parse parse-name pick refill
restore-input roll s\\" save-input source-id to true tuck u.r u> unused value within [compile] \\
2constant 2literal 2variable d+ d- d. d.r d0< d0= d2* d2/ d< d= d>s dabs dmax dmin dnegate m*/ m+ 2rot 2value du<
catch throw at-xy key? page ms
bin close-file create-file delete-file file-position file-size include-file included open-file r/o r/w
read-file read-line reposition-file resize-file w/o write-file write-line flush-file rename-file
file-status include required
f! f* f+ f- f/ f0< f0= f< f>d f>s f@ falign faligned fconstant fdepth fdrop fdup fliteral floor fmax
fmin fnegate fover frot fround fswap fvariable represent d>f df! df@ dfalign dfaligned dfloat+
dfloats f** f. fabs facos facosh falog fasin fasinh fatan fatan2 fatanh fcos fcosh fe. fexp fexpm1
ffield: fln flnp1 flog fs. fsin fsincos fsinh fsqrt ftan ftanh f~ precision set-precision sf! sf@
sfalign sfaligned sfloat+ sfloats s>f float+ floats
(local) locals| {:
allocate free resize
.s ? dump see words [else] [if] [then] ahead assembler bye code forget name>string synonym
also definitions forth get-current get-order only order previous search-wordlist set-current
set-order wordlist
-trailing /string blank cmove cmove> compare search sliteral unescape replaces substitute
block buffer empty-buffers flush list load save-buffers scr thru update blk
"""
ANS = set(w.lower() for w in ANS_TEXT.split())
ANS_NOTES = {}   # name: (stack, description), tools/words_ans.txt
for _l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'words_ans.txt'), encoding='utf-8'):
    if not _l.startswith('# '):
        _n, _s, _d = _l.rstrip('\n').split('\t')
        ANS_NOTES[_n] = (_s, _d)

# ---- Friendly names for the groups of common/forth_namespace_tests.fs ----
GROUPS = {
  'case': 'Case', 'locals': 'Locals', 'highlevel-floats': 'Floating-Point',
  'float-opcodes': 'Floating-Point', 'boot': 'Boot and system',
  'tier0-opcodes': 'Primitives', 'tier1-opcodes': 'Primitives',
  'opcodes': 'Primitives', 'tier2-opcodes': 'Dictionary entries',
  'files-dir': 'Files', 'files-dir-reverse': 'Files', 'files': 'Files',
  'files-reverse': 'Files', 'fileops': 'Files', 'filetools': 'Files',
  'imports': 'Files', 'blocks': 'Blocks', 'vocabulary': 'Vocabularies',
  '[]conds': 'Interpret Time Conditions', 'utils': 'Utilities',
  'phase1': 'Boot and system', 'phase2': 'Utilities', 'snapshots': 'Dictionary images',
  'ansi': 'Terminal colors', 'tasks': 'Tasks', 'args': 'Arguments',
  'allocation': 'Memory allocation', 'desktop': 'Desktop', 'asm': 'Assembler',
}

# the vocabularies of the files of lib/, which are not built in: read them first
LIB_OF = {'httpd': 'httpd.fs', 'telnetd': 'telnetd.fs', 'web-interface': 'httpd.fs lib-needs web_interface.fs',
          'threads': 'pthreads.fs'}

def run_posix(vocab):
    # layers-all: a bare lugforth starts without the layer lugforth (common/layers.fs)
    lib = ('lib-needs %s ' % LIB_OF[vocab]) if vocab in LIB_OF else ''
    out = subprocess.run([ROOT + 'out/posix/lugforth'], input='layers-all %s." @@" also %s words previous ." @@" cr bye\n' % (lib, vocab),
                         capture_output=True, text=True, timeout=60).stdout.replace('\r', '')
    parts = out.split('@@')
    # an error message (previous refuses to leave the last vocabulary) is not a list of words
    return re.sub(r'(?m)^ ERROR.*$', '', parts[-2]).split() if len(parts) >= 4 else None

def version():
    out = subprocess.run([ROOT + 'out/posix/lugforth'], input='info bye\n', capture_output=True,
                         text=True, timeout=30).stdout
    m = re.search(r'Lugforth v\S+ - rev \S+', out)
    return m.group(0) if m else 'Lugforth'

def run_web(vocab, shim):
    out = subprocess.run(['node', shim, ROOT + 'out/web/lugforth.js'],
                         input='layers-all ." @@" also %s words previous ." @@" cr bye\n' % vocab,
                         capture_output=True, text=True, timeout=60).stdout.replace('\r', '')
    parts = out.split('@@')
    if len(parts) < 3 or 'NOT FOUND' in parts[-2]:   # a vocabulary this build lacks
        return None
    return parts[-2].split()

LAYERS = ['lugforth', 'shell', 'apps']   # common/layers.fs: what forth finds once `full`
LAYER_OF = {}

def collect():
    posix = {v: run_posix(v) for v in POSIX_VOCABS}
    for layer in LAYERS:   # the words of the layers count as words of forth, with their layer
        ws = run_posix(layer) or []
        for w in ws:
            LAYER_OF.setdefault(w.lower(), layer)
        posix['forth'] = (posix['forth'] or []) + ws
    web = {}
    if os.path.exists(ROOT + 'out/web/lugforth.js'):
        shim = tempfile.mktemp(suffix='.js')
        open(shim, 'w').write("""const fs = require('fs');
const lines = fs.readFileSync(0, 'utf8').split('\\n');
let i = 0;
globalThis.write = s => process.stdout.write(s);
globalThis.readline = () => (i < lines.length ? lines[i++] : 'bye');
globalThis.quit = c => process.exit(c);
globalThis.load = f => { (0, eval)(fs.readFileSync(f, 'utf8')); };
require(process.argv[2]);""")
        web = {v: run_web(v, shim) for v in WEB_VOCABS}
        for layer in LAYERS:   # the web build has the layers too (ports/web/layers_start.fs)
            web['forth'] = (web['forth'] or []) + (run_web(layer, shim) or [])
        os.unlink(shim)
    return posix, web

def own_words(table):
    """Words a vocabulary adds to forth (a vocabulary lists the ones it chains to)."""
    forth = set(w.lower() for w in table['forth'] or [])
    own = {}
    for v, ws in table.items():
        if ws is None or v == 'forth':
            continue
        own[v] = [w for w in ws if w.lower() not in forth]
    for v in list(own):   # a vocabulary chained to posix or internals lists their words too
        for parent in ('posix', 'internals'):
            if parent in own and v != parent and set(w.lower() for w in own[parent]) <= set(w.lower() for w in own[v]):
                ps = set(w.lower() for w in own[parent])
                own[v] = [w for w in own[v] if w.lower() not in ps]
    return own

def site_entries():
    entries = {}
    for path in sorted(glob.glob(ROOT + 'attic/oldsite/*.html')):
        page = os.path.basename(path)
        s = open(path, encoding='utf-8').read()
        section = ''
        for m in re.finditer(r'<h[1-6][^>]*>(.*?)</h[1-6]>|<pre[^>]*>(.*?)</pre>', s, re.S):
            if m.group(1) is not None:
                section = html.unescape(re.sub(r'<[^>]+>', '', m.group(1))).strip()
                continue
            body = html.unescape(re.sub(r'<[^>]+>', '', m.group(2)))
            cur = None
            for line in body.split('\n'):
                mm = re.match(r'^(\S+)\s+\(\s*([^)]*)\)\s*(.*)$', line)
                if mm:
                    cur = {'stack': '( %s )' % mm.group(2).strip(), 'desc': mm.group(3).strip(),
                           'section': section, 'page': page}
                    key = mm.group(1).lower()
                    if key not in entries or page != 'ESP32forth.html':
                        entries[key] = cur
                elif cur and line.strip() and line.startswith((' ', '\t')):
                    cur['desc'] += ' ' + line.strip()
                else:
                    cur = None
    return entries

def group_map():
    """word -> group friendly name, from the check-* blocks of the namespace tests."""
    text = open(ROOT + 'common/forth_namespace_tests.fs', encoding='utf-8').read()
    result = {}
    for m in re.finditer(r'^e: check-(\S+)\n(.*?)^;e', text, re.S | re.M):
        name = GROUPS.get(m.group(1))
        if not name:
            continue
        for w in re.findall(r'^\s*out: (\S+)', m.group(2), re.M):
            result.setdefault(w.lower(), name)
    return result

DEF_RE = re.compile(r'^(?::|defer|variable|create|value|\d+ value|\d+ constant|-?\d+ constant|2variable|fvariable|\S+ constant)\s+(\S+)?')

def comment_of(lines, i):
    """The comment that explains the definition on lines[i]: after the stack comment on the
    same line (`: w ( a -- b ) ... \\ text` or `( a -- b ) ( text )`), else the lines of `\\ text`
    right above it."""
    line = lines[i].rstrip()
    m = re.match(r'^:\s+\S+\s+\([^)]*\)\s*\(\s*([^)]+?)\s*\)', line)
    if m and '--' not in m.group(1):
        return m.group(1)
    m = re.search(r'\s\\\s+(.+)$', line)
    if m and not re.match(r'^\\', line):
        return m.group(1).strip()
    above = []
    j = i - 1
    while j >= 0 and re.match(r'^\\\s?', lines[j]) and lines[j].strip() != '\\':
        above.insert(0, re.sub(r'^\\\s?', '', lines[j]).strip())
        j -= 1
    text = ' '.join(above).strip()
    if text and not text.lower().startswith(('copyright', 'licensed', 'unless', 'you may', 'see the', 'http')):
        return text
    return ''

def source_info():
    """Stack comments, constants and C bindings found in the Forth and C sources."""
    stack, desc = {}, {}
    comments = {}
    files = sorted(glob.glob(ROOT + 'common/*.fs') + glob.glob(ROOT + 'ports/posix/*.fs') + glob.glob(ROOT + 'ports/web/*.fs') + glob.glob(ROOT + 'lib/*.fs'))
    for f in files:
        base = os.path.basename(f)
        if 'sdl2' in base or base in ('abc.fs',) or base.endswith('_tests.fs'):
            continue
        flines = open(f, encoding='utf-8', errors='ignore').read().split('\n')
        for li, line in enumerate(flines):
            m = re.match(r'^(?::|defer|variable|create|value|\S+ value|\S+ constant|2variable)\s+(\S+)', line)
            if m and m.group(1) not in ('\\', '('):
                c = comment_of(flines, li)
                if c and base != 'didactic.fs':   # the Forth reference of words that run in C
                    comments.setdefault(m.group(1).lower(), c)
            m = re.match(r'^:\s+(\S+)\s+\(([^)]*)\)', line)
            if m:
                stack.setdefault(m.group(1).lower(), '( %s )' % m.group(2).strip())
            m = re.match(r'^:\s+(\S+)\s+\{([^}]*--[^}]*)\}', line)   # locals: { a n -- r } also tells the stack
            if m:
                stack.setdefault(m.group(1).lower(), '( %s )' % m.group(2).strip())
            m = re.match(r'^z" (\w+)" (\d+) (?:sysfunc|sofunc)\s+(\S+)', line)
            if m:
                desc.setdefault(m.group(3).lower(), 'C function `%s`, %s argument%s.' % (m.group(1), m.group(2), '' if m.group(2) == '1' else 's'))
            m = re.match(r'^(-?\d+|\$[0-9a-fA-F]+)\s+constant\s+(\S+)', line)
            if m:
                desc.setdefault(m.group(2).lower(), 'Constant, %s.' % m.group(1))
            m = re.match(r'^(?:sysconst|host:\s+\S+\s+constant)\s+(\S+)', line)   # a value of the C headers
            if m:
                desc.setdefault(m.group(1).lower(), 'Constant of the system, as the C compiler gives it.')
            m = re.match(r'^JSWORD:\s+(\S+)\s+\{([^}]*)\}', line)
            if m:
                args = m.group(2).strip()
                stack.setdefault(m.group(1).lower(), '( %s )' % args)
                desc.setdefault(m.group(1).lower(), 'JavaScript function of the web page.')
    tiers = {}
    for f in glob.glob(ROOT + 'common/primitives.h') + glob.glob(ROOT + 'ports/posix/*.h') + glob.glob(ROOT + 'ports/web/*.h'):
        tier = os.path.basename(f).replace('_opcodes.h', '').replace('.h', '')
        for line in open(f, encoding='utf-8', errors='ignore'):
            lists = re.match(r'#define (TIER\d|FLOATING)\w*_LIST', line)   # the lists of primitives.h
            if lists:
                tier = lists.group(1).lower().replace('floating', 'floats')
            m = re.match(r'^\s*(?:X|Y|YV)\(\s*(?:\w+,\s*)?"?([^",\s]+)"?\s*,', line)
            if m:
                tiers.setdefault(m.group(1).lower(), tier)
    desc_comments.update(comments)
    return stack, desc, tiers

desc_comments = {}

LINEEDIT_VARS = set('cb cl cn cfirst cuniq cand da dl dn dpath ea el en ep fdir fl fmode fname ha hl hist hist-i hist-n hist-save la lf lowc lp lq lup pa pl pool pool-cnt pool-max pool-ptr pool-used sink sj sk upc wlen wsv'.split())
PREFIX_NOTES = [
  ('le-', 'Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called.'),
  ('pg-', 'Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called.'),
  ('hist', 'Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used.'),
  ('pool', 'Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs).'),
]

def cell(text):
    return text.replace('|', '\\|')

def main():
    posix, web = collect()
    pown = own_words(posix)
    wown = own_words(web) if web else {}
    site = site_entries()
    groups = group_map()
    stacks, descs, tiers = source_info()
    pf = set(w.lower() for w in posix['forth'])
    wf = set(w.lower() for w in (web.get('forth') or []))
    names = {}
    for w in posix['forth'] + (web.get('forth') or []):
        names.setdefault(w.lower(), w)
    stats = {'site': 0, 'note': 0, 'ans': 0, 'source': 0, 'none': 0}

    def describe(key, vocab='forth'):
        """(stack, description, kind) for a lower case name."""
        st0, d0, k0 = describe1(key, vocab)
        if not d0:
            for prefix, text in PREFIX_NOTES:
                if key.startswith(prefix) or (key in LINEEDIT_VARS and prefix == 'le-' and not key.startswith(('hist', 'pool'))):
                    return st0, text, 'note'
        return st0, d0, k0

    def describe1(key, vocab='forth'):
        nv = NOTES.get(vocab + ':' + key)   # a note for the word of that vocabulary only
        if nv:
            return nv[0], nv[1], 'note'
        if key in ANS and key in ANS_NOTES:
            return ANS_NOTES[key] + ('ans',)
        s = site.get(key)
        n = NOTES.get(key)
        if s and s['desc'] and s['page'] != 'ESP32forth.html':
            return s['stack'], s['desc'], 'site'
        if n:
            stack = n[0] or (s['stack'] if s else '') or stacks.get(key, '')
            return stack, n[1], 'note'
        if s and s['desc']:
            return s['stack'], s['desc'], 'site'
        st = stacks.get(key, '') or (s['stack'] if s else '')
        d = desc_comments.get(key, '') or descs.get(key, '')
        if not d and key in tiers:
            d = 'Primitive defined in C.'
        if key in ANS and not d:
            d = 'Standard word, see the ANS Forth standard.'
            return st, d, 'ans'
        if st or d:
            return st, d, 'source'
        if s:
            return s['stack'], '', 'site'
        return '', '', 'none'

    T = []
    T.append('# Words of Lugforth\n')
    T.append('![](../images/lugforth_logo.png)\n')
    T.append('The words of the Linux build (`out/posix/lugforth`)%s, as the interpreters themselves list them.\n' %
             (' and of the web build (`out/web/lugforth.js`)' if web else ''))
    T.append('''Generated by `tools/words_reference.py`, which asks the interpreters for their
words, so nothing here can be missing (run it again after adding words: see
docs/en/dev/PITFALLS.md). The descriptions come, in this order, from the reference
pages `attic/oldsite/*.html`, from short notes in `tools/words_notes.py`, and
from the stack comments and bindings in the Forth sources. The words of the ANS Forth standard are marked *ANS*: they do
what the standard says (see the links below), told in short by `tools/words_ans.txt`. At the prompt, `help NAME` shows the line of a word.

The columns: **Word**, **Stack** effect, **What it does**, where the word
exists: **P** Linux (POSIX) build, **W** web build, and its **Layer** on Linux:
`forth` (the Forth 2012 standard, found at a bare prompt), `lugforth`, `shell`
or `apps` (found after `layers-all`, or `also lugforth`...; see the Layers section of
the manual). The web build has the same layers; the column gives the layer on Linux.

The primitives, with their code in C and in Forth, are in [PRIMITIVES.md](PRIMITIVES.md).
''')
    T.append('## Other places to read about the words\n')
    T.append('''* The [Lugforth site](https://luginf.github.io/lugforth/), and the original
  [uEforth](https://github.com/flagxor/ueforth) it comes from (the reference pages of
  `attic/oldsite/` are the source of many descriptions here).
* [ESP32forth glossary](https://esp32forth.forth2020.org/glossary), a spreadsheet
  kept by the community, and the
  [v7.5 list of words](https://esp32forth.wordpress.com/esp32forth-v-7-5-list-of-words/),
  which repeats the reference pages.
* [esp32.arduino-forth.com](https://esp32.arduino-forth.com/index/glossaire), in
  French: a glossary and a lexicon per version
  (for example [v7.0712](https://esp32.arduino-forth.com/article/lexiqueESP32forthV70712)),
  with a help page for each word. It follows ESP32forth, the same language on the
  ESP32, so it also covers hardware words that this build does not have.
* [ANS Forth standard](https://forth-standard.org/standard/words), for the
  standard words.
* The SDL2 words are in [docs/en/09_GFX-words.md](09_GFX-words.md).
''')

    # ---- forth ----
    allforth = sorted(names, key=lambda k: (k.strip('#[]{}()<>:;\'"'), k))
    cats = {}
    for key in allforth:
        s, d, kind = describe(key)
        stats[kind if kind != 'ans' else 'ans'] += 1
        sec = ''
        e = site.get(key)
        if e and e['page'] != 'ESP32forth.html' and e['section']:
            sec = e['section']
        elif key in ANS:
            sec = 'Standard words'
        elif key in groups:
            sec = groups[key]
        elif e and e['section']:
            sec = e['section']
        else:
            sec = 'Other'
        cats.setdefault(sec, []).append((names[key], s, d, key))
    total = len(allforth)
    T.append('## The `forth` vocabulary\n')
    T.append('%d words. %d are described by the reference pages, %d by the notes, %d are standard words told in short, %d have only a stack comment or binding, %d have no description yet.\n' %
             (total, stats['site'], stats['note'], stats['ans'], stats['source'], stats['none']))
    for sec in sorted(cats, key=lambda c: (c == 'Other', c == 'Standard words', c)):
        T.append('\n### %s\n' % sec)
        T.append('| Word | Stack | What it does | P W | Layer |')
        T.append('|------|-------|--------------|-----|-------|')
        for name, s, d, key in sorted(cats[sec], key=lambda t: t[0].lower()):
            where = ('P' if key in pf else '-') + ' ' + ('W' if key in wf else '-')
            if key in ANS:
                d = 'ANS.' if (not d or d.startswith('Standard word')) else 'ANS. ' + d
            layer = LAYER_OF.get(key, 'forth') if key in pf else ''
            T.append('| `%s` | %s | %s | %s | %s |' % (cell(name), ('`%s`' % cell(s)) if s else '', cell(d), where, layer))

    # ---- other vocabularies ----
    def vocab_section(title, note, words, plat, vocab='forth'):
        if not words:
            return
        T.append('\n## %s\n' % title)
        if note:
            T.append(note + '\n')
        T.append('| Word | Stack | What it does | %s |' % plat)
        T.append('|------|-------|--------------|---|')
        for w in sorted(words, key=str.lower):
            key = w.lower()
            s, d, kind = describe(key, vocab)
            T.append('| `%s` | %s | %s | %s |' % (cell(w), ('`%s`' % cell(s)) if s else '', cell(d), plat))
    notes = {
      'internals': 'Words of the inner workings: the interpreter loop, the dictionary, system variables. Use `internals words`, or put `internals` in the search order with `also internals`.',
      'threads': 'Words that run at the same time on several cores, and their messages (`lib/pthreads.fs`, read with `lib-needs pthreads.fs`; see the manual, Threads). A thread must not compile nor throw.',
      'httpd': 'A small HTTP server, in `lib/httpd.fs`: `lib-needs httpd.fs` reads it, then `httpd` (or `also httpd`) loads its words. Example: `examples/system/httpd_sample.fs`.',
      'telnetd': 'A Telnet server, in `lib/telnetd.fs`: `lib-needs telnetd.fs`, then `telnetd`.',
      'web-interface': 'A Forth prompt in a web page, served by httpd, in `lib/web_interface.fs`: `lib-needs httpd.fs lib-needs web_interface.fs`, then `web-interface`.',
      'posix': 'System calls and constants of Linux and macOS, reached with `sysfunc`. `also posix` puts them in the search order.',
    }
    for v in ['internals', 'posix', 'structures', 'streams', 'tasks', 'ansi', 'editor', 'sockets', 'x11', 'graphics',
              'httpd', 'telnetd', 'web-interface', 'termios', 'visual', 'recognizers', 'threads']:
        vocab_section('The `%s` vocabulary (Linux)' % v, notes.get(v, ''), pown.get(v, []), 'P', v)
    for v in ['web', 'internals']:
        ws = [w for w in wown.get(v, []) if w.lower() not in set(x.lower() for x in pown.get(v, []))]
        vocab_section('The `%s` vocabulary (web only)' % v, '', ws, 'W')
    open(ROOT + 'docs/en/12_WORDS.md', 'w').write('\n'.join(T) + '\n')
    print('wrote docs/en/12_WORDS.md:', total, 'forth words;', stats)
    write_french(ROOT + 'docs/en/12_WORDS.md', ROOT + 'docs/fr/12_WORDS_fr.md')
    print('wrote docs/fr/12_WORDS_fr.md')

FRENCH_HEAD = """# Les mots de Lugforth

La référence de tous les mots, tels que les interpréteurs les énumèrent.
Les colonnes : le mot, son effet sur la pile, ce qu'il fait, **P**
version Linux, **W** version web, et sa couche sous Linux. *ANS* marque
les mots de la norme. Les mots graphiques, de fenêtres et OpenGL ont
leurs propres chapitres, comme les primitives, avec leur code en C et en
Forth. À l'invite, `help NOM` montre la ligne d'un mot.

"""

FRENCH_COLORS = {'black': 'noir', 'blue': 'bleu', 'brown': 'marron', 'cyan': 'cyan', 'gray': 'gris', 'green': 'vert', 'magenta': 'magenta',
                 'orange': 'orange', 'pink': 'rose', 'purple': 'violet', 'red': 'rouge', 'white': 'blanc', 'yellow': 'jaune'}

def french_texts():
    """tools/words_fr.txt: the word (or the title) -> (CRC-32 of the English translated, French)."""
    t = {}
    for l in open(ROOT + 'tools/words_fr.txt', encoding='utf-8'):
        if not l.startswith('# '):
            names, crc, text = l.rstrip('\n').split('\t')
            for name in [names] if names.startswith('##') else names.split(' '):
                t[name] = (crc, text)
    return t

def french(keys, text, table, notes):
    """The French of a text, under the first of the keys that has one; the English when there is none. In both
    cases notes gets a line when the translation is to be written or looked at again."""
    if not text:
        return text
    if text.startswith('ANS. '):
        return 'ANS. ' + french(keys, text[5:], table, notes)
    crc = '%08x' % zlib.crc32(text.encode('utf-8'))
    m = re.match(r'^C function (`\w+`), (\d+) arguments?\.$', text)
    if m:
        return 'Fonction C %s, %s argument%s.' % (m.group(1), m.group(2), 's' if int(m.group(2)) > 1 else '')
    m = re.match(r'^Constant, ([-$0-9].*)$', text)
    if m:
        return 'Constante, ' + m.group(1)
    m = re.match(r'^The color (\w+), (.*?): (`.*)$', text)
    if m and m.group(1) in FRENCH_COLORS:
        return 'La couleur %s, %s : %s' % (FRENCH_COLORS[m.group(1)], m.group(2), m.group(3))
    for key in keys:
        if key in table:
            if table[key][0] != crc:
                notes.append('%s: the English changed, look at the French again; number %s: %s' % (key, crc, text))
            return table[key][1]
    notes.append('%s: no French; number %s: %s' % (keys[-1], crc, text))
    return text

def write_french(src, dst):
    """The French twin of the list: the same tables, each description in the French of
    tools/words_fr.txt. A chapter of the manual (docs/fr/MANUAL_fr.md is built from the
    chapters by tools/make_manual.fs)."""
    text = open(src, encoding='utf-8').read()
    table, notes, out, vocab = french_texts(), [], [], 'forth'
    for l in text[text.index('## The `forth` vocabulary'):].split('\n'):
        if l.startswith('| `'):
            c = re.split(r'(?<!\\)\|', l)
            name = c[1].strip().strip('`').lower()
            c[3] = ' ' + french([vocab + ':' + name, name], c[3].strip(), table, notes) + ' '
            l = '|'.join(c)
        elif l.startswith('| Word |'):
            l = l.replace('| Word | Stack | What it does |', "| Mot | Pile | Ce qu'il fait |").replace('| Layer |', '| Couche |')
        elif l.startswith('## '):
            vocab = re.match(r'^## The `(\S+)` vocabulary', l).group(1)
            l = re.sub(r'^## The `(\S+)` vocabulary', r'## Le vocabulaire `\1`', l).replace('(web only)', '(web seulement)')
        elif re.match(r'^[0-9]+ words\. ', l):
            l = l.split(' ')[0] + ' mots.'
        elif l and not l.startswith('|--'):
            l = french([l if l.startswith('#') else '## ' + vocab], l, table, notes)
        out.append(l)
    open(dst, 'w', encoding='utf-8').write(FRENCH_HEAD + '\n'.join(out))
    for n in notes:
        print('tools/words_fr.txt: ' + n)

ANS_DOC_OK = set()
if __name__ == '__main__':
    main()

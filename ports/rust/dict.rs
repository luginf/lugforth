// Copyright 2026 Luginfo10
// https://luginf.github.io/lugforth/
// The dictionary and the outer interpreter, after common/core.h and common/bits.h of
// µEforth (Copyright 2021 Bradley D. Nelson).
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

use crate::*;

pub const CELL: usize = core::mem::size_of::<Cell>();
pub const IMMEDIATE: u8 = 1;
pub const SMUDGE: u8 = 2;
pub const BUILTIN_FORK: u8 = 4;
pub const BUILTIN_MARK: u8 = 8;
const VOCABULARY_DEPTH: usize = 16;

pub const VOC_FORTH: u16 = 0;
pub const VOC_INTERNALS: u16 = 1;
pub const VOC_LUGFORTH: u16 = 2;
pub const VOC_IMMEDIATE: u16 = (IMMEDIATE as u16) << 8;

// The system area at the start of the heap (bits.h). The Forth reads it by offset
// ('heap... in common/primitives.h): the order of the fields is fixed.
#[repr(C)]
pub struct GSys {
    pub heap: P,
    pub current: *mut P,
    pub context: *mut *mut P,
    pub latestxt: P,
    pub notfound: Cell,
    pub heap_start: P,
    pub heap_size: Cell,
    pub stack_cells: Cell,
    pub boot: *const u8,
    pub boot_size: Cell,
    pub tib: *const u8,
    pub ntib: Cell,
    pub tin: Cell,
    pub state: Cell,
    pub base: Cell,
    pub argc: i32,
    pub argv: *mut *mut u8,
    pub runner: unsafe extern "C" fn(P) -> P,
    pub throw_handler: *mut P,
    // Layout not used by Forth.
    pub rp: P,
    pub dolit_xt: Cell,
    pub doflit_xt: Cell,
    pub doexit_xt: Cell,
    pub yield_xt: Cell,
    pub docreate_op: usize,
    pub builtins: *const Builtin,
}

// A builtin word, 3 cells: the name, flags | length | vocabulary, the code.
#[repr(C)]
pub struct Builtin {
    pub name: *const u8,
    pub flags: u8,
    pub name_length: u8,
    pub vocabulary: u16,
    pub pad: u32,
    pub code: usize,
}

pub static mut G: *mut GSys = core::ptr::null_mut();

#[inline(always)]
pub unsafe fn rd(a: Cell) -> Cell {
    (a as *const Cell).read_unaligned()
}
#[inline(always)]
pub unsafe fn wr(a: Cell, v: Cell) {
    (a as *mut Cell).write_unaligned(v)
}

pub fn aligned(a: usize) -> usize {
    (a + CELL - 1) & !(CELL - 1)
}

// ---- The header of a word, below its xt: name, link, flags | length | params, code ----

pub unsafe fn toflags(xt: P) -> *mut u8 {
    xt.sub(1) as *mut u8
}
pub unsafe fn tonamelen(xt: P) -> *mut u8 {
    toflags(xt).add(1)
}
pub unsafe fn toparams(xt: P) -> *mut u16 {
    toflags(xt).add(2) as *mut u16
}
pub unsafe fn tolink(xt: P) -> P {
    xt.sub(2)
}
pub unsafe fn tosize(xt: P) -> usize {
    aligned(*tonamelen(xt) as usize) + CELL * (3 + toparams(xt).read_unaligned() as usize)
}
pub unsafe fn toname(xt: P) -> *const u8 {
    if *toflags(xt) & BUILTIN_MARK != 0 {
        *(tolink(xt) as *const *const u8)
    } else {
        (tolink(xt) as *const u8).sub(aligned(*tonamelen(xt) as usize))
    }
}

pub unsafe fn comma(v: Cell) {
    wr((*G).heap as Cell, v);
    (*G).heap = ((*G).heap as usize + CELL) as P;
}
pub unsafe fn ccomma(c: u8) {
    *((*G).heap as *mut u8) = c;
    (*G).heap = ((*G).heap as usize + 1) as P;
}

fn upper(c: u8) -> u8 {
    c.to_ascii_uppercase()
}

// The number written at pos, n characters: None when it is not one.
pub unsafe fn convert(pos: *const u8, n: Cell, mut base: Cell) -> Option<Cell> {
    let mut s = core::slice::from_raw_parts(pos, n.max(0) as usize);
    let mut negate = false;
    if s.is_empty() {
        return None;
    }
    // 'c' is the code of a character.
    if s.len() == 3 && s[0] == b'\'' && s[2] == b'\'' {
        return Some(s[1] as Cell);
    }
    if s[0] == b'-' {
        negate = true;
        s = &s[1..];
    }
    // The prefixes # (decimal), $ (hex) and % (binary), the sign may follow them.
    if !s.is_empty() && (s[0] == b'$' || s[0] == b'#' || s[0] == b'%') {
        base = match s[0] {
            b'$' => 16,
            b'#' => 10,
            _ => 2,
        };
        s = &s[1..];
        if s.is_empty() {
            return None;
        }
        if !negate && s[0] == b'-' {
            negate = true;
            s = &s[1..];
            if s.is_empty() {
                return None;
            }
        }
    }
    let mut ret: Cell = 0;
    for &c in s {
        let mut d = (upper(c) as usize).wrapping_sub(b'0' as usize);
        if d > 9 {
            d = d.wrapping_sub(7);
            if d < 10 {
                return None;
            }
        }
        if d >= base as usize {
            return None;
        }
        ret = ret.wrapping_mul(base).wrapping_add(d as Cell);
    }
    Some(if negate { ret.wrapping_neg() } else { ret })
}

// The text of a float literal, as fconvert of common/core.h: [sign] digits
// [. digits0] | [sign] . digits, then e or E, [sign], digits0. Gathered in an f64,
// scaled in f64, rounded once to an f32.
pub unsafe fn fconvert(pos: *const u8, n: Cell) -> Option<f32> {
    let s = core::slice::from_raw_parts(pos, n.max(0) as usize);
    let (mut i, mut negate, mut digits, mut scale) = (0usize, false, 0, 0 as Cell);
    let mut m = 0.0f64;
    if i < s.len() && (s[i] == b'-' || s[i] == b'+') {
        negate = s[i] == b'-';
        i += 1;
    }
    while i < s.len() && s[i].is_ascii_digit() {
        if m < 1e17 { m = m * 10.0 + (s[i] - b'0') as f64; } else { scale += 1; }
        i += 1;
        digits += 1;
    }
    if i < s.len() && s[i] == b'.' {
        i += 1;
        while i < s.len() && s[i].is_ascii_digit() {
            if m < 1e17 { m = m * 10.0 + (s[i] - b'0') as f64; scale -= 1; }
            i += 1;
            digits += 1;
        }
    }
    if digits == 0 || i >= s.len() || (s[i] != b'e' && s[i] != b'E') {
        return None; // must have E
    }
    i += 1;
    let mut exp_negate = false;
    if i < s.len() && (s[i] == b'-' || s[i] == b'+') {
        exp_negate = s[i] == b'-';
        i += 1;
    }
    let mut e: Cell = 0;
    while i < s.len() && s[i].is_ascii_digit() {
        if e <= 128 { e = e * 10 + (s[i] - b'0') as Cell; }
        i += 1;
    }
    if i != s.len() || e > 128 {
        return None;
    }
    scale += if exp_negate { -e } else { e };
    let mut p = 1.0f64;
    let mut k = scale.abs();
    while k > 0 && p < 1e300 {
        p *= 10.0;
        k -= 1;
    }
    let v = if scale < 0 { m / p } else { m * p };
    Some((if negate { -v } else { v }) as f32)
}

unsafe fn same(a: *const u8, b: *const u8, len: usize) -> bool {
    (0..len).all(|i| upper(*a.add(i)) == upper(*b.add(i)))
}

pub unsafe fn find(name: *const u8, len: Cell) -> Cell {
    if len == 0 {
        return 0;
    }
    let mut voc = (*G).context;
    while !(*voc).is_null() {
        let mut xt = **voc as P;
        while !xt.is_null() {
            let flags = *toflags(xt);
            if flags & BUILTIN_FORK != 0 {
                let vocab = *tolink(xt).add(3);
                let mut b = (*G).builtins;
                while !(*b).name.is_null() {
                    if (*b).vocabulary as Cell == vocab
                        && len == (*b).name_length as Cell
                        && same(name, (*b).name, len as usize)
                    {
                        return core::ptr::addr_of!((*b).code) as Cell;
                    }
                    b = b.add(1);
                }
            }
            if flags & SMUDGE == 0 && len == *tonamelen(xt) as Cell && same(name, toname(xt), len as usize) {
                return xt as Cell;
            }
            xt = *tolink(xt) as P;
        }
        voc = voc.add(1);
    }
    0
}

pub unsafe fn find_str(name: &str) -> Cell {
    find(name.as_ptr(), name.len() as Cell)
}

pub unsafe fn finish() {
    let xt = (*G).latestxt;
    if !xt.is_null() && toparams(xt).read_unaligned() == 0 {
        let mut sz = ((*G).heap as isize - xt.add(1) as isize) / CELL as isize;
        if !(0..=0xffff).contains(&sz) {
            sz = 0xffff;
        }
        toparams(xt).write_unaligned(sz as u16);
    }
}

pub unsafe fn create(name: *const u8, nlength: Cell, flags: Cell, op: Cell) {
    finish();
    (*G).heap = aligned((*G).heap as usize) as P;
    for i in 0..nlength {
        ccomma(*name.offset(i));
    }
    (*G).heap = aligned((*G).heap as usize) as P;
    comma(*(*G).current as Cell); // link
    comma((nlength << 8) | flags); // flags & length
    *(*G).current = (*G).heap;
    (*G).latestxt = (*G).heap;
    comma(op); // code
}

unsafe fn is_sep(sep: Cell, ch: u8) -> bool {
    sep == ch as Cell || (sep == 32 && (ch == b'\t' || ch == b'\n' || ch == b'\r'))
}

// The next word of the input buffer: its length, its address in *ret.
pub unsafe fn parse(sep: Cell, ret: P) -> Cell {
    let g = &mut *G;
    if sep == 32 {
        while g.tin < g.ntib && is_sep(sep, *g.tib.offset(g.tin)) {
            g.tin += 1;
        }
    }
    let start = g.tin;
    while g.tin < g.ntib && !is_sep(sep, *g.tib.offset(g.tin)) {
        g.tin += 1;
    }
    let len = g.tin - start;
    if g.tin < g.ntib {
        g.tin += 1;
    }
    *ret = g.tib.offset(start) as Cell;
    len
}

// One word of the input: compiled, or left on the stack to be executed (0: not found).
#[inline(never)]
pub unsafe fn evaluate1(mut rp: P) -> P {
    let mut call: Cell = 0;
    // UNPARK
    let mut sp = *rp as P;
    rp = rp.sub(1);
    let mut tos = *sp;
    sp = sp.sub(1);
    let fp = *rp;
    rp = rp.sub(1);
    let ip = *rp;
    rp = rp.sub(1);

    let mut name: Cell = 0;
    let len = parse(32, &mut name);
    let mut push = true;
    if len == 0 {
        sp = sp.add(1);
        *sp = tos;
        tos = 0; // ignore empty
        push = false;
    } else {
        let xt = find(name as *const u8, len);
        if xt != 0 {
            if (*G).state != 0 && *toflags(xt as P) & IMMEDIATE == 0 {
                comma(xt);
            } else {
                call = xt;
            }
        } else {
            if std::env::var_os("LUGFORTH_CANTFIND").is_some() {
                let s = core::slice::from_raw_parts(name as *const u8, len as usize);
                eprintln!("CANT FIND: {}", String::from_utf8_lossy(s));
            }
            // As the C: nothing is done, rp is left as it was.
            return core::ptr::null_mut();
        }
    }
    if push {
        sp = sp.add(1);
        *sp = tos;
        tos = call;
    }
    // PARK
    rp = rp.add(1);
    *rp = ip;
    rp = rp.add(1);
    *rp = fp;
    sp = sp.add(1);
    *sp = tos;
    rp = rp.add(1);
    *rp = sp as Cell;
    rp
}

pub unsafe fn forth_init(argc: i32, argv: *mut *mut u8, heap: P, src: &'static [u8]) {
    G = heap as *mut GSys;
    core::ptr::write_bytes(heap as *mut u8, 0, core::mem::size_of::<GSys>());
    let g = &mut *G;
    g.heap_start = heap;
    g.heap_size = HEAP_SIZE as Cell;
    g.stack_cells = STACK_CELLS as Cell;
    // Start heap after the system area, and leave a little room.
    g.heap = heap.add(core::mem::size_of::<GSys>() / CELL + 4);

    // Allocate stacks.
    let fp = g.heap.add(1) as *mut f32;
    g.heap = g.heap.add(STACK_CELLS);
    let mut rp = g.heap.add(1);
    g.heap = g.heap.add(STACK_CELLS);
    let sp = g.heap.add(1);
    g.heap = g.heap.add(STACK_CELLS);

    // FORTH worldlist (relocated when vocabularies added), then the vocabulary stack.
    let forth_wordlist = g.heap;
    comma(0);
    g.current = forth_wordlist as *mut P;
    g.context = g.heap as *mut *mut P;
    g.latestxt = core::ptr::null_mut();
    comma(forth_wordlist as Cell);
    for _ in 0..VOCABULARY_DEPTH {
        comma(0);
    }

    g.boot = src.as_ptr();
    g.boot_size = src.len() as Cell;
    g.runner = prims::forth_run;
    g.builtins = prims::builtins();
    g.docreate_op = prims::docreate_address();

    for (name, voc) in [("forth-builtins", VOC_FORTH), ("internals-builtins", VOC_INTERNALS),
                        ("lugforth-builtins", VOC_LUGFORTH)] {
        create(name.as_ptr(), name.len() as Cell, BUILTIN_FORK as Cell, g.docreate_op as Cell);
        comma(voc as Cell);
    }
    g.latestxt = core::ptr::null_mut(); // So last builtin doesn't get wrong size.
    g.dolit_xt = find_str("DOLIT");
    g.doflit_xt = find_str("DOFLIT");
    g.doexit_xt = find_str("EXIT");
    g.yield_xt = find_str("YIELD");
    g.notfound = find_str("DROP");

    // Init code.
    let start = g.heap;
    comma(find_str("EVALUATE1"));
    comma(find_str("BRANCH"));
    comma(start as Cell);

    g.argc = argc;
    g.argv = argv;
    g.base = 10;
    g.tib = src.as_ptr();
    g.ntib = src.len() as Cell;

    rp = rp.add(1);
    *rp = start as Cell;
    rp = rp.add(1);
    *rp = fp as Cell;
    rp = rp.add(1);
    *rp = sp as Cell;
    g.rp = rp;
}

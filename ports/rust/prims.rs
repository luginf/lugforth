// Copyright 2026 Luginfo10
// https://luginf.github.io/lugforth/
// The primitives, after common/primitives.h, calls.h and interp.h of
// µEforth (Copyright 2021 Bradley D. Nelson), in the same order.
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

use core::ffi::c_void;
use crate::dict::*;
use crate::sys::*;
use crate::*;

#[derive(Clone, Copy)]
pub struct Regs {
    ip: P,
    sp: P,
    rp: P,
    t: Cell, // the top of the data stack
    w: Cell,
    fp: *mut f32,
}

enum Flow {
    Next,  // the next word of the thread
    Jump,  // the word w
    Yield, // back to the caller of the runner, with rp
}

impl Regs {
    #[inline(always)]
    unsafe fn dup(&mut self) {
        self.sp = self.sp.add(1);
        *self.sp = self.t;
    }
    #[inline(always)]
    unsafe fn push(&mut self, v: Cell) {
        self.dup();
        self.t = v;
    }
    #[inline(always)]
    unsafe fn drop1(&mut self) {
        self.t = *self.sp;
        self.sp = self.sp.sub(1);
    }
    #[inline(always)]
    unsafe fn nip(&mut self, n: usize) {
        self.sp = self.sp.sub(n);
    }
    // The item under the top (n1), and further down.
    #[inline(always)]
    unsafe fn n(&self, i: usize) -> Cell {
        *self.sp.sub(i - 1)
    }
    #[inline(always)]
    unsafe fn set(&mut self, i: usize, v: Cell) {
        *self.sp.sub(i - 1) = v;
    }
    // Takes the item under the top.
    #[inline(always)]
    unsafe fn under(&mut self) -> Cell {
        let v = *self.sp;
        self.sp = self.sp.sub(1);
        v
    }
    #[inline(always)]
    unsafe fn rpush(&mut self, v: Cell) {
        self.rp = self.rp.add(1);
        *self.rp = v;
    }
    #[inline(always)]
    unsafe fn rpop(&mut self) -> Cell {
        let v = *self.rp;
        self.rp = self.rp.sub(1);
        v
    }
    #[inline(always)]
    unsafe fn park(&mut self) {
        self.rpush(self.ip as Cell);
        self.rpush(self.fp as Cell);
        self.dup();
        self.rpush(self.sp as Cell);
    }
    #[inline(always)]
    unsafe fn unpark(&mut self) {
        self.sp = self.rpop() as P;
        self.drop1();
        self.fp = self.rpop() as *mut f32;
        self.ip = self.rpop() as P;
    }
    #[inline(always)]
    unsafe fn throw(&mut self, n: Cell) {
        self.rp = *(*G).throw_handler;
        *(*G).throw_handler = self.rpop() as P;
        self.unpark();
        self.t = n;
    }
    // Floats.
    #[inline(always)]
    unsafe fn f(&self, i: usize) -> f32 {
        *self.fp.sub(i)
    }
    #[inline(always)]
    unsafe fn fset(&mut self, i: usize, v: f32) {
        *self.fp.sub(i) = v;
    }
    #[inline(always)]
    unsafe fn fpush(&mut self, v: f32) {
        self.fp = self.fp.add(1);
        *self.fp = v;
    }
    #[inline(always)]
    unsafe fn fpop(&mut self) -> f32 {
        let v = *self.fp;
        self.fp = self.fp.sub(1);
        v
    }
    #[inline(always)]
    unsafe fn funary(&mut self, op: impl Fn(f64) -> f64) {
        *self.fp = op(*self.fp as f64) as f32;
    }
    #[inline(always)]
    unsafe fn fbinary(&mut self, op: impl Fn(f64, f64) -> f64) {
        let b = self.fpop() as f64;
        *self.fp = op(*self.fp as f64, b) as f32;
    }
    #[inline(always)]
    unsafe fn ftest(&mut self, n: usize, v: bool) {
        self.push(flag(v));
        self.fp = self.fp.sub(n);
    }
    // x = index - limit + the smallest integer: a loop ends on the signed overflow of x + step.
    #[inline(always)]
    unsafe fn loop_step(&mut self, step: Cell) -> bool {
        let x = (*self.rp as usize)
            .wrapping_sub(*self.rp.sub(1) as usize)
            .wrapping_add(1 << (usize::BITS - 1));
        let y = x.wrapping_add(step as usize);
        (((x ^ y) & (step as usize ^ y)) as isize) < 0
    }
}

#[inline(always)]
fn flag(b: bool) -> Cell {
    -(b as Cell)
}

// Floored division of a double cell: remainder and quotient.
#[inline(always)]
fn floored_i128(d: i128, n: Cell) -> (Cell, Cell) {
    let mut a = d.wrapping_div(n as i128) as Cell;
    if (a as i128).wrapping_mul(n as i128) != d {
        a = a.wrapping_sub(((d < 0) ^ (n < 0)) as Cell);
    }
    ((d.wrapping_sub((a as i128).wrapping_mul(n as i128))) as Cell, a)
}
#[inline(always)]
fn floored(d: Cell, n: Cell) -> (Cell, Cell) {
    let mut a = d.wrapping_div(n);
    if a.wrapping_mul(n) != d {
        a = a.wrapping_sub(((d < 0) ^ (n < 0)) as Cell);
    }
    (d.wrapping_sub(a.wrapping_mul(n)), a)
}

macro_rules! prims {
    ($( $f:ident [$voc:expr, $name:literal] |$r:ident| $body:block )*) => {
        $(
            unsafe extern "C" fn $f(ip: P, sp: P, rp: P, t: Cell, w: Cell, fp: *mut f32) -> P {
                #[inline(always)]
                unsafe fn body($r: &mut Regs) -> Flow {
                    $body
                    Flow::Next
                }
                let mut r = Regs { ip, sp, rp, t, w, fp };
                match body(&mut r) {
                    Flow::Next => {
                        let w = *r.ip as P;
                        let op = *(w as *const Op);
                        become op(r.ip.add(1), r.sp, r.rp, r.t, w as Cell, r.fp)
                    }
                    Flow::Jump => {
                        let op = *(r.w as *const Op);
                        become op(r.ip, r.sp, r.rp, r.t, r.w, r.fp)
                    }
                    Flow::Yield => r.rp,
                }
            }
        )*
        const TABLE: &[(u16, &str, Op)] = &[ $( ($voc, $name, $f as Op) ),* ];
    };
}

const F: u16 = VOC_FORTH;
const I: u16 = VOC_INTERNALS;
const L: u16 = VOC_LUGFORTH;
const FI: u16 = VOC_FORTH | VOC_IMMEDIATE;

type C0 = unsafe extern "C" fn() -> Cell;

macro_rules! call {
    ($r:ident, $n:literal, $($arg:literal : $ty:ident),*) => {{
        let f: unsafe extern "C" fn($($ty),*) -> Cell = core::mem::transmute($r.t as usize);
        $r.t = f($($r.n($arg)),*);
        $r.nip($n);
    }};
}

// Out of line: no address of a local may be left in a primitive that ends by become.
#[inline(never)]
unsafe fn call_code(r: &mut Regs) {
    let code: unsafe extern "C" fn(P, *mut *mut f32) -> P =
        core::mem::transmute(*((r.w as usize + CELL) as *const usize));
    let mut fp = r.fp;
    r.dup();
    r.sp = code(r.sp, &mut fp);
    r.fp = fp;
    r.drop1();
}

#[inline(never)]
unsafe fn host_const(a: *const u8, n: Cell) -> Cell {
    let name = core::slice::from_raw_parts(a, n as usize);
    for entry in HOST_CONSTS {
        if entry.0.as_bytes() == name {
            return &entry.1 as *const isize as Cell;
        }
    }
    0
}

prims! {
    // ---- What the posix port adds (main.c, host.h, calls.h) ----
    p_dlsym [L, "DLSYM"] |r| {
        let h = r.n(1) as *mut c_void;
        r.t = dlsym(h, r.t as *const u8) as Cell;
        r.nip(1);
    }
    p_opcode_source [I, "opcode-source"] |r| { r.t = 0; }
    p_host_mac [I, "host-mac?"] |r| { r.push(0); }
    p_host_haiku [I, "host-haiku?"] |r| { r.push(0); }
    p_host_const [I, "host-const"] |r| {
        r.t = host_const(r.n(1) as *const u8, r.t);
        r.nip(1);
    }
    p_dirent_type [I, "dirent-type!"] |r| {
        r.nip(1); // keeps the entry: Linux gives d_type itself
    }
    p_errno [I, "errno"] |r| { r.push(*__errno_location() as Cell); }
    p_callcode [I, "CALLCODE"] |r| { call_code(r); }
    p_call0 [I, "CALL0"] |r| { let f: C0 = core::mem::transmute(r.t as usize); r.t = f(); }
    p_call1 [I, "CALL1"] |r| { call!(r, 1, 1: Cell); }
    p_call2 [I, "CALL2"] |r| { call!(r, 2, 2: Cell, 1: Cell); }
    p_call3 [I, "CALL3"] |r| { call!(r, 3, 3: Cell, 2: Cell, 1: Cell); }
    p_call4 [I, "CALL4"] |r| { call!(r, 4, 4: Cell, 3: Cell, 2: Cell, 1: Cell); }
    p_call5 [I, "CALL5"] |r| { call!(r, 5, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell); }
    p_call6 [I, "CALL6"] |r| { call!(r, 6, 6: Cell, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell); }
    p_call7 [I, "CALL7"] |r| { call!(r, 7, 7: Cell, 6: Cell, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell); }
    p_call8 [I, "CALL8"] |r| { call!(r, 8, 8: Cell, 7: Cell, 6: Cell, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell); }
    p_call9 [I, "CALL9"] |r| {
        call!(r, 9, 9: Cell, 8: Cell, 7: Cell, 6: Cell, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell);
    }
    p_call10 [I, "CALL10"] |r| {
        call!(r, 10, 10: Cell, 9: Cell, 8: Cell, 7: Cell, 6: Cell, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell);
    }
    p_call11 [I, "CALL11"] |r| {
        call!(r, 11, 11: Cell, 10: Cell, 9: Cell, 8: Cell, 7: Cell, 6: Cell, 5: Cell, 4: Cell, 3: Cell,
              2: Cell, 1: Cell);
    }
    p_call12 [I, "CALL12"] |r| {
        call!(r, 12, 12: Cell, 11: Cell, 10: Cell, 9: Cell, 8: Cell, 7: Cell, 6: Cell, 5: Cell, 4: Cell,
              3: Cell, 2: Cell, 1: Cell);
    }
    p_call13 [I, "CALL13"] |r| {
        call!(r, 13, 13: Cell, 12: Cell, 11: Cell, 10: Cell, 9: Cell, 8: Cell, 7: Cell, 6: Cell, 5: Cell,
              4: Cell, 3: Cell, 2: Cell, 1: Cell);
    }
    p_call14 [I, "CALL14"] |r| {
        call!(r, 14, 14: Cell, 13: Cell, 12: Cell, 11: Cell, 10: Cell, 9: Cell, 8: Cell, 7: Cell, 6: Cell,
              5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell);
    }
    p_call15 [I, "CALL15"] |r| {
        call!(r, 15, 15: Cell, 14: Cell, 13: Cell, 12: Cell, 11: Cell, 10: Cell, 9: Cell, 8: Cell, 7: Cell,
              6: Cell, 5: Cell, 4: Cell, 3: Cell, 2: Cell, 1: Cell);
    }

    // ---- Floats (32 bits, a stack of their own) ----
    p_doflit [I, "DOFLIT"] |r| { r.fpush(*(r.ip as *const f32)); r.ip = r.ip.add(1); }
    p_fpat [L, "FP@"] |r| { r.push(r.fp as Cell); }
    p_fpstore [L, "FP!"] |r| { r.fp = r.t as *mut f32; r.drop1(); }
    p_fat [F, "F@"] |r| { r.fpush((r.t as *const f32).read_unaligned()); r.drop1(); }
    p_fstore [F, "F!"] |r| { let v = r.fpop(); (r.t as *mut f32).write_unaligned(v); r.drop1(); }
    p_sfat [F, "SF@"] |r| { r.fpush((r.t as *const f32).read_unaligned()); r.drop1(); }
    p_sfstore [F, "SF!"] |r| { let v = r.fpop(); (r.t as *mut f32).write_unaligned(v); r.drop1(); }
    p_fdup [F, "FDUP"] |r| { r.fpush(r.f(0)); }
    p_fnip [L, "FNIP"] |r| { r.fset(1, r.f(0)); r.fp = r.fp.sub(1); }
    p_fdrop [F, "FDROP"] |r| { r.fp = r.fp.sub(1); }
    p_fover [F, "FOVER"] |r| { r.fpush(r.f(1)); }
    p_fswap [F, "FSWAP"] |r| { let t = r.f(1); r.fset(1, r.f(0)); r.fset(0, t); }
    p_frot [F, "FROT"] |r| { let t = r.f(2); r.fset(2, r.f(1)); r.fset(1, r.f(0)); r.fset(0, t); }
    p_fnegate [F, "FNEGATE"] |r| { r.fset(0, -r.f(0)); }
    p_fzless [F, "F0<"] |r| { let v = r.f(0) < 0.0; r.ftest(1, v); }
    p_fzequal [F, "F0="] |r| { let v = r.f(0) == 0.0; r.ftest(1, v); }
    p_fequal [L, "F="] |r| { let v = r.f(1) == r.f(0); r.ftest(2, v); }
    p_fless [F, "F<"] |r| { let v = r.f(1) < r.f(0); r.ftest(2, v); }
    p_fgreater [L, "F>"] |r| { let v = r.f(1) > r.f(0); r.ftest(2, v); }
    p_fnequal [L, "F<>"] |r| { let v = r.f(1) != r.f(0); r.ftest(2, v); }
    p_flesseq [L, "F<="] |r| { let v = r.f(1) <= r.f(0); r.ftest(2, v); }
    p_fgreatereq [L, "F>="] |r| { let v = r.f(1) >= r.f(0); r.ftest(2, v); }
    p_fplus [F, "F+"] |r| { let b = r.fpop(); r.fset(0, r.f(0) + b); }
    p_fminus [F, "F-"] |r| { let b = r.fpop(); r.fset(0, r.f(0) - b); }
    p_fstar [F, "F*"] |r| { let b = r.fpop(); r.fset(0, r.f(0) * b); }
    p_fslash [F, "F/"] |r| { let b = r.fpop(); r.fset(0, r.f(0) / b); }
    p_finverse [L, "1/F"] |r| { r.fset(0, 1.0 / r.f(0)); }
    p_stof [F, "S>F"] |r| { r.fpush(r.t as f32); r.drop1(); }
    p_ftos [F, "F>S"] |r| {
        let v = r.fpop();
        // As the x86 conversion of C: out of range gives the smallest integer.
        let n = if v >= -9.2233720e18 && v < 9.2233720e18 { v as Cell } else { Cell::MIN };
        r.push(n);
    }
    p_fconvert [I, "S>FLOAT?"] |r| {
        r.fp = r.fp.add(1);
        match fconvert(r.n(1) as *const u8, r.t) {
            Some(v) => { *r.fp = v; r.t = -1; }
            None => { r.fp = r.fp.sub(1); r.t = 0; }
        }
        r.nip(1);
    }
    p_sfloat [L, "SFLOAT"] |r| { r.push(4); }
    p_sfloats [F, "SFLOATS"] |r| { r.t = r.t.wrapping_mul(4); }
    p_sfloatplus [F, "SFLOAT+"] |r| { r.t = r.t.wrapping_add(4); }
    p_pi [L, "PI"] |r| { r.fpush(3.14159265359f64 as f32); }
    p_fsin [F, "FSIN"] |r| { r.funary(f64::sin); }
    p_fcos [F, "FCOS"] |r| { r.funary(f64::cos); }
    p_fsincos [F, "FSINCOS"] |r| {
        let x = r.f(0) as f64;
        r.fpush(x.cos() as f32);
        r.fset(1, x.sin() as f32);
    }
    p_fatan2 [F, "FATAN2"] |r| { r.fbinary(f64::atan2); }
    p_fstarstar [F, "F**"] |r| { r.fbinary(f64::powf); }
    p_floor [F, "FLOOR"] |r| { r.funary(f64::floor); }
    p_fexp [F, "FEXP"] |r| { r.funary(f64::exp); }
    p_fln [F, "FLN"] |r| { r.funary(f64::ln); }
    p_fabs [F, "FABS"] |r| { r.funary(f64::abs); }
    p_fmin [F, "FMIN"] |r| { r.fbinary(f64::min); }
    p_fmax [F, "FMAX"] |r| { r.fbinary(f64::max); }
    p_fsqrt [F, "FSQRT"] |r| { r.funary(f64::sqrt); }

    // ---- Tier 2: headers, DO LOOP ----
    p_toflags [L, ">flags"] |r| { r.t = *toflags(r.t as P) as Cell; }
    p_toflagsat [L, ">flags&"] |r| { r.t = toflags(r.t as P) as Cell; }
    p_toparams [L, ">params"] |r| { r.t = toparams(r.t as P).read_unaligned() as Cell; }
    p_tosize [L, ">size"] |r| { r.t = tosize(r.t as P) as Cell; }
    p_tolinkat [L, ">link&"] |r| { r.t = tolink(r.t as P) as Cell; }
    p_tolink [L, ">link"] |r| { r.t = rd(tolink(r.t as P) as Cell); }
    p_toname [L, ">name"] |r| {
        let xt = r.t as P;
        r.dup();
        *r.sp = toname(xt) as Cell;
        r.t = *tonamelen(xt) as Cell;
    }
    p_aligned [F, "aligned"] |r| { r.t = aligned(r.t as usize) as Cell; }
    p_align [F, "align"] |r| { (*G).heap = aligned((*G).heap as usize) as P; }
    p_fill32 [I, "fill32"] |r| {
        let c = r.t as u32;
        r.drop1();
        let n = r.t;
        r.drop1();
        let a = r.t as *mut u32;
        r.drop1();
        for i in 0..n {
            a.offset(i).write_unaligned(c);
        }
    }
    p_pdo [I, "(DO)"] |r| {
        let limit = r.under();
        r.rpush(limit);
        r.rpush(r.t);
        r.drop1();
    }
    p_pqdo [I, "(?DO)"] |r| {
        if r.t == *r.sp {
            r.nip(1);
            r.drop1();
            r.ip = *r.ip as P;
        } else {
            let limit = r.under();
            r.rpush(limit);
            r.rpush(r.t);
            r.drop1();
            r.ip = r.ip.add(1);
        }
    }
    p_ploop [I, "(LOOP)"] |r| {
        if r.loop_step(1) {
            r.rp = r.rp.sub(2);
            r.ip = r.ip.add(1);
        } else {
            *r.rp = (*r.rp).wrapping_add(1);
            r.ip = *r.ip as P;
        }
    }
    p_pploop [I, "(+LOOP)"] |r| {
        if r.loop_step(r.t) {
            r.rp = r.rp.sub(2);
            r.ip = r.ip.add(1);
        } else {
            *r.rp = (*r.rp).wrapping_add(r.t);
            r.ip = *r.ip as P;
        }
        r.drop1();
    }

    // ---- Tier 1 ----
    p_zero [I, "0"] |r| { r.push(0); }
    p_one [I, "1"] |r| { r.push(1); }
    p_negativeone [I, "-1"] |r| { r.push(-1); }
    p_nip [F, "nip"] |r| { r.nip(1); }
    p_rdrop [L, "rdrop"] |r| { r.rp = r.rp.sub(1); }
    p_starslash [F, "*/"] |r| {
        if r.t == 0 {
            r.throw(-10);
        } else {
            let d = (*r.sp as i128).wrapping_mul(*r.sp.sub(1) as i128);
            r.nip(1);
            let (m, q) = floored_i128(d, r.t);
            *r.sp = m;
            r.t = q;
            r.nip(1);
        }
    }
    p_star [F, "*"] |r| { let a = r.under(); r.t = r.t.wrapping_mul(a); }
    p_slashmod [F, "/mod"] |r| {
        if r.t == 0 {
            r.throw(-10);
        } else {
            let (m, q) = floored(*r.sp, r.t);
            *r.sp = m;
            r.t = q;
        }
    }
    p_slash [F, "/"] |r| {
        if r.t == 0 {
            r.throw(-10);
        } else {
            let d = r.under();
            r.t = floored(d, r.t).1;
        }
    }
    p_mod [F, "mod"] |r| {
        if r.t == 0 {
            r.throw(-10);
        } else {
            let d = r.under();
            r.t = floored(d, r.t).0;
        }
    }
    p_invert [F, "invert"] |r| { r.t = !r.t; }
    p_negate [F, "negate"] |r| { r.t = r.t.wrapping_neg(); }
    p_minus [F, "-"] |r| { let a = r.under(); r.t = a.wrapping_sub(r.t); }
    p_rot [F, "rot"] |r| {
        let w = r.n(2);
        r.set(2, r.n(1));
        r.set(1, r.t);
        r.t = w;
    }
    p_mrot [L, "-rot"] |r| {
        let w = r.t;
        r.t = r.n(1);
        r.set(1, r.n(2));
        r.set(2, w);
    }
    p_qdup [F, "?dup"] |r| { if r.t != 0 { r.dup(); } }
    p_less [F, "<"] |r| { let a = r.under(); r.t = flag(a < r.t); }
    p_greater [F, ">"] |r| { let a = r.under(); r.t = flag(a > r.t); }
    p_lesseq [L, "<="] |r| { let a = r.under(); r.t = flag(a <= r.t); }
    p_greatereq [L, ">="] |r| { let a = r.under(); r.t = flag(a >= r.t); }
    p_equal [F, "="] |r| { let a = r.under(); r.t = flag(a == r.t); }
    p_notequal [F, "<>"] |r| { let a = r.under(); r.t = flag(a != r.t); }
    p_znotequal [F, "0<>"] |r| { r.t = flag(r.t != 0); }
    p_bl [F, "bl"] |r| { r.push(32); }
    p_nl [L, "nl"] |r| { r.push(10); }
    p_oneplus [F, "1+"] |r| { r.t = r.t.wrapping_add(1); }
    p_oneminus [F, "1-"] |r| { r.t = r.t.wrapping_sub(1); }
    p_twostar [F, "2*"] |r| { r.t <<= 1; }
    p_twoslash [F, "2/"] |r| { r.t >>= 1; }
    p_fourstar [L, "4*"] |r| { r.t <<= 2; }
    p_fourslash [L, "4/"] |r| { r.t >>= 2; }
    p_plusstore [F, "+!"] |r| {
        let a = r.under();
        wr(r.t, rd(r.t).wrapping_add(a));
        r.drop1();
    }
    p_cellplus [F, "cell+"] |r| { r.t = r.t.wrapping_add(CELL as Cell); }
    p_cells [F, "cells"] |r| { r.t = r.t.wrapping_mul(CELL as Cell); }
    p_cellslash [L, "cell/"] |r| {
        r.t = if r.t < 0 { !(((!r.t) as usize / CELL) as Cell) } else { (r.t as usize / CELL) as Cell };
    }
    p_twodrop [F, "2drop"] |r| { r.nip(1); r.drop1(); }
    p_twodup [F, "2dup"] |r| {
        r.dup();
        r.t = r.n(2);
        r.dup();
        r.t = r.n(2);
    }
    p_threedup [L, "3dup"] |r| {
        r.sp = r.sp.add(3);
        r.set(3, r.t);
        r.set(2, r.n(5));
        r.set(1, r.n(4));
    }
    p_twoat [F, "2@"] |r| {
        r.dup();
        *r.sp = rd(r.t + CELL as Cell);
        r.t = rd(r.t);
    }
    p_twostore [F, "2!"] |r| {
        wr(r.t, r.n(1));
        wr(r.t + CELL as Cell, r.n(2));
        r.nip(2);
        r.drop1();
    }
    // CMOVE and CMOVE> copy one character at a time, from the low end and from the high end.
    p_cmove [F, "cmove"] |r| {
        let (s, d) = (r.n(2) as *const u8, r.n(1) as *mut u8);
        let mut i = 0;
        while i < r.t {
            d.offset(i).write_volatile(s.offset(i).read_volatile());
            i += 1;
        }
        r.nip(2);
        r.drop1();
    }
    p_cmove2 [F, "cmove>"] |r| {
        let (s, d) = (r.n(2) as *const u8, r.n(1) as *mut u8);
        let mut i = r.t;
        while i > 0 {
            i -= 1;
            d.offset(i).write_volatile(s.offset(i).read_volatile());
        }
        r.nip(2);
        r.drop1();
    }
    p_fill [F, "fill"] |r| {
        core::ptr::write_bytes(r.n(2) as *mut u8, r.t as u8, r.n(1) as usize);
        r.nip(2);
        r.drop1();
    }
    p_erase [F, "erase"] |r| {
        core::ptr::write_bytes(r.n(1) as *mut u8, 0, r.t as usize);
        r.nip(1);
        r.drop1();
    }
    p_blank [F, "blank"] |r| {
        core::ptr::write_bytes(r.n(1) as *mut u8, b' ', r.t as usize);
        r.nip(1);
        r.drop1();
    }
    p_min [F, "min"] |r| { r.t = r.t.min(*r.sp); r.nip(1); }
    p_max [F, "max"] |r| { r.t = r.t.max(*r.sp); r.nip(1); }
    p_abs [F, "abs"] |r| { r.t = r.t.wrapping_abs(); }
    p_here [F, "here"] |r| { r.push((*G).heap as Cell); }
    p_allot [F, "allot"] |r| {
        (*G).heap = (r.t as usize).wrapping_add((*G).heap as usize) as P;
        r.drop1();
    }
    p_comma [F, ","] |r| { comma(r.t); r.drop1(); }
    p_ccomma [F, "c,"] |r| { ccomma(r.t as u8); r.drop1(); }
    p_theap [I, "'heap"] |r| { r.push(core::ptr::addr_of!((*G).heap) as Cell); }
    p_current [L, "current"] |r| { r.push(core::ptr::addr_of!((*G).current) as Cell); }
    p_tcontext [I, "'context"] |r| { r.push(core::ptr::addr_of!((*G).context) as Cell); }
    p_tlatestxt [I, "'latestxt"] |r| { r.push(core::ptr::addr_of!((*G).latestxt) as Cell); }
    p_tnotfound [I, "'notfound"] |r| { r.push(core::ptr::addr_of!((*G).notfound) as Cell); }
    p_theap_start [I, "'heap-start"] |r| { r.push(core::ptr::addr_of!((*G).heap_start) as Cell); }
    p_theap_size [I, "'heap-size"] |r| { r.push(core::ptr::addr_of!((*G).heap_size) as Cell); }
    p_tstack_cells [I, "'stack-cells"] |r| { r.push(core::ptr::addr_of!((*G).stack_cells) as Cell); }
    p_tboot [I, "'boot"] |r| { r.push(core::ptr::addr_of!((*G).boot) as Cell); }
    p_tboot_size [I, "'boot-size"] |r| { r.push(core::ptr::addr_of!((*G).boot_size) as Cell); }
    p_ttib [I, "'tib"] |r| { r.push(core::ptr::addr_of!((*G).tib) as Cell); }
    p_ntib [L, "#tib"] |r| { r.push(core::ptr::addr_of!((*G).ntib) as Cell); }
    p_tin [F, ">in"] |r| { r.push(core::ptr::addr_of!((*G).tin) as Cell); }
    p_state [F, "state"] |r| { r.push(core::ptr::addr_of!((*G).state) as Cell); }
    p_base [F, "base"] |r| { r.push(core::ptr::addr_of!((*G).base) as Cell); }
    p_argc [I, "'argc"] |r| { r.push(core::ptr::addr_of!((*G).argc) as Cell); }
    p_argv [I, "'argv"] |r| { r.push(core::ptr::addr_of!((*G).argv) as Cell); }
    p_runner [I, "'runner"] |r| { r.push(core::ptr::addr_of!((*G).runner) as Cell); }
    p_tthrow_handler [I, "'throw-handler"] |r| { r.push(core::ptr::addr_of!((*G).throw_handler) as Cell); }
    p_context [L, "context"] |r| { r.push((*G).context.add(1) as Cell); }
    p_latestxt [L, "latestxt"] |r| { r.push((*G).latestxt as Cell); }
    p_lbracket [FI, "["] |r| { (*G).state = 0; }
    p_rbracket [FI, "]"] |r| { (*G).state = -1; }
    p_literal [FI, "literal"] |r| { comma((*G).dolit_xt); comma(r.t); r.drop1(); }

    // ---- Tier 0 ----
    p_nop [I, "NOP"] |r| {}
    p_zequal [F, "0="] |r| { r.t = flag(r.t == 0); }
    p_zless [F, "0<"] |r| { r.t = flag(r.t < 0); }
    p_uless [F, "U<"] |r| { r.t = flag((*r.sp as usize) < (r.t as usize)); r.nip(1); }
    p_plus [F, "+"] |r| { let a = r.under(); r.t = r.t.wrapping_add(a); }
    p_usmod [L, "U/MOD"] |r| {
        if r.t == 0 {
            r.throw(-10);
        } else {
            let (a, b) = (*r.sp as usize, r.t as usize);
            *r.sp = (a % b) as Cell;
            r.t = (a / b) as Cell;
        }
    }
    p_ssmod [F, "*/MOD"] |r| {
        if r.t == 0 {
            r.throw(-10);
        } else {
            let d = (*r.sp as i128).wrapping_mul(*r.sp.sub(1) as i128);
            r.nip(1);
            let (m, q) = floored_i128(d, r.t);
            *r.sp = m;
            r.t = q;
        }
    }
    p_lshift [F, "LSHIFT"] |r| { r.t = (*r.sp).wrapping_shl(r.t as u32); r.nip(1); }
    p_rshift [F, "RSHIFT"] |r| { r.t = (*r.sp as usize).wrapping_shr(r.t as u32) as Cell; r.nip(1); }
    p_arshift [L, "ARSHIFT"] |r| { r.t = (*r.sp).wrapping_shr(r.t as u32); r.nip(1); }
    p_and [F, "AND"] |r| { let a = r.under(); r.t &= a; }
    p_or [F, "OR"] |r| { let a = r.under(); r.t |= a; }
    p_xor [F, "XOR"] |r| { let a = r.under(); r.t ^= a; }
    p_altdup [F, "DUP"] |r| { r.dup(); }
    p_swap [F, "SWAP"] |r| { let w = r.t; r.t = *r.sp; *r.sp = w; }
    p_over [F, "OVER"] |r| { r.dup(); r.t = r.n(2); }
    p_altdrop [F, "DROP"] |r| { r.drop1(); }
    p_at [F, "@"] |r| { r.t = rd(r.t); }
    p_slat [L, "SL@"] |r| { r.t = (r.t as *const i32).read_unaligned() as Cell; }
    p_ulat [L, "UL@"] |r| { r.t = (r.t as *const u32).read_unaligned() as Cell; }
    p_swat [L, "SW@"] |r| { r.t = (r.t as *const i16).read_unaligned() as Cell; }
    p_uwat [L, "UW@"] |r| { r.t = (r.t as *const u16).read_unaligned() as Cell; }
    p_cat [F, "C@"] |r| { r.t = *(r.t as *const u8) as Cell; }
    p_store [F, "!"] |r| { let a = r.under(); wr(r.t, a); r.drop1(); }
    p_lstore [L, "L!"] |r| { let a = r.under(); (r.t as *mut i32).write_unaligned(a as i32); r.drop1(); }
    p_wstore [L, "W!"] |r| { let a = r.under(); (r.t as *mut i16).write_unaligned(a as i16); r.drop1(); }
    p_cstore [F, "C!"] |r| { let a = r.under(); *(r.t as *mut u8) = a as u8; r.drop1(); }
    p_spat [L, "SP@"] |r| { r.dup(); r.t = r.sp as Cell; }
    p_spstore [L, "SP!"] |r| { r.sp = r.t as P; r.drop1(); }
    p_rpat [L, "RP@"] |r| { r.push(r.rp as Cell); }
    p_rpstore [L, "RP!"] |r| { r.rp = r.t as P; r.drop1(); }
    p_localat [I, "LOCAL@"] |r| { r.t = rd(r.t.wrapping_add(r.rp as Cell)); }
    p_localstore [I, "LOCAL!"] |r| { let a = r.under(); wr(r.t.wrapping_add(r.rp as Cell), a); r.drop1(); }
    p_localplusstore [I, "LOCAL+!"] |r| {
        let a = r.under();
        let ad = r.t.wrapping_add(r.rp as Cell);
        wr(ad, rd(ad).wrapping_add(a));
        r.drop1();
    }
    p_tor [F, ">R"] |r| { r.rpush(r.t); r.drop1(); }
    p_fromr [F, "R>"] |r| { let v = r.rpop(); r.push(v); }
    p_rat [F, "R@"] |r| { r.push(*r.rp); }
    p_execute [F, "EXECUTE"] |r| { r.w = r.t; r.drop1(); return Flow::Jump; }
    p_branch [I, "BRANCH"] |r| { r.ip = *r.ip as P; }
    p_zbranch [I, "0BRANCH"] |r| {
        if r.t == 0 { r.ip = *r.ip as P; } else { r.ip = r.ip.add(1); }
        r.drop1();
    }
    p_donext [I, "DONEXT"] |r| {
        *r.rp = (*r.rp).wrapping_sub(1);
        if !*r.rp != 0 {
            r.ip = *r.ip as P;
        } else {
            r.rp = r.rp.sub(1);
            r.ip = r.ip.add(1);
        }
    }
    p_dolit [I, "DOLIT"] |r| { r.push(*r.ip); r.ip = r.ip.add(1); }
    p_doset [I, "DOSET"] |r| {
        wr(*r.ip, r.t);
        r.ip = r.ip.add(1);
        r.drop1();
    }
    p_docol [I, "DOCOL"] |r| { r.rpush(r.ip as Cell); r.ip = (r.w + CELL as Cell) as P; }
    p_docon [I, "DOCON"] |r| { r.push(rd(r.w + CELL as Cell)); }
    p_dovar [I, "DOVAR"] |r| { r.push(r.w + CELL as Cell); }
    p_docreate [I, "DOCREATE"] |r| { r.push(r.w + 2 * CELL as Cell); }
    p_dodoes [I, "DODOES"] |r| {
        r.push(r.w + 2 * CELL as Cell);
        r.rpush(r.ip as Cell);
        r.ip = rd(r.w + CELL as Cell) as P;
    }
    p_aliteral [I, "ALITERAL"] |r| { comma((*G).dolit_xt); comma(r.t); r.drop1(); }
    p_cell [L, "CELL"] |r| { r.push(CELL as Cell); }
    p_long_size [I, "LONG-SIZE"] |r| { r.push(8); }
    p_pfind [L, "(FIND)"] |r| { r.t = find(*r.sp as *const u8, r.t); r.nip(1); }
    p_parse [F, "PARSE"] |r| {
        r.dup();
        r.t = parse(r.t, r.sp);
    }
    p_convert [I, "S>NUMBER?"] |r| {
        match convert(*r.sp as *const u8, r.t, (*G).base) {
            Some(v) => { *r.sp = v; r.t = -1; }
            None => { *r.sp = 0; r.t = 0; r.nip(1); }
        }
    }
    p_create [F, "CREATE"] |r| {
        define(r, 0, docreate_address());
        comma(0);
        r.nip(1);
        r.drop1();
    }
    p_variable [F, "VARIABLE"] |r| {
        define(r, 0, p_dovar as Op as usize);
        comma(0);
        r.nip(1);
        r.drop1();
    }
    p_constant [F, "CONSTANT"] |r| {
        define(r, 0, p_docon as Op as usize);
        r.nip(1);
        r.drop1();
        comma(r.t);
        r.drop1();
    }
    p_does [F, "DOES>"] |r| {
        **(*G).current = p_dodoes as Op as usize as Cell;
        *(*(*G).current).add(1) = r.ip as Cell;
        r.ip = r.rpop() as P;
    }
    p_immediate [F, "IMMEDIATE"] |r| { *toflags(*(*G).current) |= IMMEDIATE; }
    p_tobody [F, ">BODY"] |r| {
        let xt = r.t as P;
        let code = *(xt as *const usize);
        let n = if code == docreate_address() || code == p_dodoes as Op as usize { 2 } else { 1 };
        r.t = xt.add(n) as Cell;
    }
    p_sys [I, "'SYS"] |r| { r.push(G as Cell); }
    p_yield [I, "YIELD"] |r| { r.park(); return Flow::Yield; }
    p_colon [F, ":"] |r| {
        define(r, SMUDGE as Cell, p_docol as Op as usize);
        (*G).state = -1;
        r.nip(1);
        r.drop1();
    }
    p_evaluate1 [I, "EVALUATE1"] |r| {
        r.park();
        r.rp = evaluate1(r.rp);
        r.unpark();
        r.w = r.t;
        r.drop1();
        if r.w != 0 {
            return Flow::Jump;
        }
    }
    p_exit [F, "EXIT"] |r| { r.ip = r.rpop() as P; }
    p_tbuiltins [I, "'builtins"] |r| { r.push(core::ptr::addr_of!((*(*G).builtins).code) as Cell); }
    p_semicolon [FI, ";"] |r| {
        comma((*G).doexit_xt);
        *toflags(*(*G).current) &= !SMUDGE;
        finish();
        (*G).state = 0;
    }
}

// DUP; DUP; tos = parse(32, sp); create(*sp, tos, flags, op): the start of the defining words.
#[inline(always)]
unsafe fn define(r: &mut Regs, flags: Cell, op: usize) {
    r.dup();
    r.dup();
    r.t = parse(32, r.sp);
    create(*r.sp as *const u8, r.t, flags, op as Cell);
}

pub fn docreate_address() -> usize {
    p_docreate as Op as usize
}

// The table the dictionary searches, as the one of the C kernel, ended by zeros. Static: a saved
// image holds addresses of its entries, which must be the same at each run.
const END: Builtin = Builtin { name: core::ptr::null(), flags: 0, name_length: 0, vocabulary: 0, pad: 0, code: 0 };
static mut BUILTINS: [Builtin; TABLE.len() + 1] = [END; TABLE.len() + 1];

pub unsafe fn builtins() -> *const Builtin {
    let list = core::ptr::addr_of_mut!(BUILTINS) as *mut Builtin;
    for (i, &(voc, name, code)) in TABLE.iter().enumerate() {
        list.add(i).write(Builtin {
            name: name.as_ptr(),
            flags: (voc >> 8) as u8 | BUILTIN_MARK,
            name_length: name.len() as u8,
            vocabulary: voc & 0xff,
            pad: 0,
            code: code as usize,
        });
    }
    // Two words with the same code would be taken one for the other (see, >BODY).
    for (i, a) in TABLE.iter().enumerate() {
        if TABLE[..i].iter().any(|b| b.2 as usize == a.2 as usize) {
            eprintln!("lugforth-rs: {} shares its code with another primitive", a.1);
        }
    }
    list
}

// ---- Entering the chain of primitives ----

#[no_mangle]
pub static mut SAVED_RSP: u64 = 0;

// The first word: kept out of the assembly of forth_enter, which keeps the registers.
#[no_mangle]
unsafe extern "C" fn lug_dispatch(ip: P, sp: P, rp: P, t: Cell, _w: Cell, fp: *mut f32) -> P {
    let w = *ip as P;
    let op = *(w as *const Op);
    op(ip.add(1), sp, rp, t, w as Cell, fp)
}

// Calls lug_dispatch with the registers of the C ABI kept on the stack, and notes where the
// stack was: after a fault the handler comes back at that depth, and the return finds them.
#[unsafe(naked)]
unsafe extern "C" fn forth_enter(ip: P, sp: P, rp: P, t: Cell, w: Cell, fp: *mut f32) -> P {
    core::arch::naked_asm!(
        "push rbx", "push rbp", "push r12", "push r13", "push r14", "push r15",
        "sub rsp, 8",
        "lea rax, [rsp - 8]",
        "mov qword ptr [rip + SAVED_RSP], rax",
        "call lug_dispatch",
        "add rsp, 8",
        "pop r15", "pop r14", "pop r13", "pop r12", "pop rbp", "pop rbx",
        "ret",
    )
}

// Where a fault goes on (sys::on_fault): the throw, then the thread again.
pub extern "C" fn fault_resume() -> P {
    unsafe {
        let mut r = Regs {
            ip: core::ptr::null_mut(),
            sp: core::ptr::null_mut(),
            rp: core::ptr::null_mut(),
            t: 0,
            w: 0,
            fp: core::ptr::null_mut(),
        };
        r.throw(FAULT_CODE);
        lug_dispatch(r.ip, r.sp, r.rp, r.t, 0, r.fp)
    }
}

pub unsafe extern "C" fn forth_run(rp: P) -> P {
    let mut r = Regs { ip: core::ptr::null_mut(), sp: core::ptr::null_mut(), rp, t: 0, w: 0, fp: core::ptr::null_mut() };
    r.unpark();
    forth_enter(r.ip, r.sp, r.rp, r.t, 0, r.fp)
}

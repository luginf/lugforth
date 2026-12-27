// Copyright 2026 Luginfo10
// https://luginf.github.io/lugforth/
// The kernel in Rust, after common/*.h of µEforth (Copyright 2021 Bradley D. Nelson).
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

// A second core for Linux x86-64, to compare with the C one. The Forth boot is the same
// (the generated header out/gen/posix_boot.h or posix_mini_boot.h, named by LUG_BOOT).
// Each primitive is a function that ends by "become" the next one (a guaranteed tail
// call, nightly Rust): ip, the stacks and the top of stack stay in registers.
// The memory layout (system area, dictionary headers, builtins) is that of the C
// kernel, byte for byte: the Forth reads it. Build: make -C ports/rust

#![feature(explicit_tail_calls)]
#![allow(incomplete_features)]
#![allow(unused_mut, unused_unsafe, unused_assignments, unused_variables, unreachable_code)]

mod dict;
mod prims;
mod sys;

use core::ffi::c_void;
use dict::*;
use sys::*;

pub type Cell = isize;
pub type P = *mut Cell;
// ip, sp, rp, tos, w, fp -> rp (when the thread yields). Six arguments: all in registers.
pub type Op = unsafe extern "C" fn(P, P, P, Cell, Cell, *mut f32) -> P;

const HEAP_SIZE: usize = 10 * 1024 * 1024;
const STACK_CELLS: usize = 8 * 1024;

static BOOT: &str = include_str!(env!("LUG_BOOT"));

// The Forth text between R"""( and )""" of the generated header, with a final NUL.
fn boot_source() -> &'static [u8] {
    let start = BOOT.find("R\"\"\"(").expect("no boot text") + 5;
    let end = BOOT.rfind(")\"\"\"").expect("no end of boot text");
    let mut v = BOOT[start..end].as_bytes().to_vec();
    v.push(0);
    v.leak()
}

fn main() {
    let args: Vec<_> = std::env::args_os().collect();
    let mut argv: Vec<*mut u8> = args
        .iter()
        .map(|a| {
            use std::os::unix::ffi::OsStrExt;
            let mut v = a.as_bytes().to_vec();
            v.push(0);
            v.leak().as_mut_ptr()
        })
        .collect();
    argv.push(core::ptr::null_mut());
    let argc = args.len() as i32;
    let argv = argv.leak().as_mut_ptr();
    unsafe {
        save_terminal(argc, argv);
        let mut heap = mmap(0x70000000 as *mut c_void, HEAP_SIZE, 7, 0x22, -1, 0);
        if heap as isize == -1 {
            heap = mmap(core::ptr::null_mut(), HEAP_SIZE, 3, 0x22, -1, 0);
        }
        forth_init(argc, argv, heap as P, boot_source());
        faults_setup();
        loop {
            (*G).rp = prims::forth_run((*G).rp);
        }
    }
}

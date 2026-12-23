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

// The C library and Linux x86-64 (glibc): no crate. Host constants (host.h), the
// terminal, and the faults.

use core::ffi::c_void;
use crate::*;

extern "C" {
    pub fn mmap(a: *mut c_void, n: usize, prot: i32, flags: i32, fd: i32, off: i64) -> *mut c_void;
    pub fn dlsym(h: *mut c_void, name: *const u8) -> *mut c_void;
    pub fn __errno_location() -> *mut i32;
    fn isatty(fd: i32) -> i32;
    fn tcgetattr(fd: i32, t: *mut u8) -> i32;
    fn tcsetattr(fd: i32, how: i32, t: *const u8) -> i32;
    fn fcntl(fd: i32, cmd: i32, ...) -> i32;
    fn atexit(f: extern "C" fn()) -> i32;
    fn signal(sig: i32, handler: usize) -> usize;
    fn raise(sig: i32) -> i32;
    fn sigaction(sig: i32, act: *const SigAction, old: *mut SigAction) -> i32;
}

// The values that posix.fs asks for by name (ports/posix/host.h).
pub static HOST_CONSTS: &[(&str, isize)] = &[
    ("MAP_FIXED", 16), ("MAP_ANONYMOUS", 32),
    ("O_CREAT", 64), ("O_EXCL", 128), ("O_TRUNC", 512), ("O_APPEND", 1024), ("O_NONBLOCK", 2048),
    ("EAGAIN", 11), ("EPIPE", 32), ("SIGBUS", 7), ("SIGPIPE", 13),
    ("CLOCK_REALTIME", 0), ("CLOCK_MONOTONIC", 1), ("CLOCK_PROCESS_CPUTIME_ID", 2),
    ("CLOCK_THREAD_CPUTIME_ID", 3), ("F_SETFL", 4),
    ("ICANON", 2), ("ECHO", 8), ("TCSAFLUSH", 2), ("VTIME", 5), ("VMIN", 6), ("TIOCGWINSZ", 21523),
    ("AF_INET", 2), ("SOCK_STREAM", 1), ("SOCK_DGRAM", 2), ("SOCK_RAW", 3), ("SOL_SOCKET", 1),
    ("SO_REUSEADDR", 2), ("CLOCK_MONOTONIC_RAW", 4),
    ("d_type", 18), ("d_name", 19), ("sizeof(termios)", 60), ("c_lflag", 12), ("c_cc", 17),
    ("sizeof(winsize)", 8), ("sizeof(sockaddr_in)", 16), ("sin_family", 0), ("h_addr_list", 24),
];

// ---- The terminal is left as found, however we exit (main.c) ----

static mut SAVED_TERMIOS: [u8; 64] = [0; 64];

extern "C" fn restore_terminal() {
    unsafe {
        let flags = fcntl(0, 3);
        fcntl(0, 4, flags & !2048);
        tcsetattr(0, 2, core::ptr::addr_of!(SAVED_TERMIOS) as *const u8);
    }
}

extern "C" fn restore_and_die(sig: i32) {
    restore_terminal();
    unsafe {
        signal(sig, 0);
        raise(sig);
    }
}

pub unsafe fn save_terminal(argc: i32, argv: *mut *mut u8) {
    // lugforth --gui & : the window does not need the terminal (SIGTTOU, SIGTTIN ignored).
    if argc >= 2 && core::ffi::CStr::from_ptr(*argv.add(1) as *const _).to_bytes() == b"--gui" {
        signal(22, 1);
        signal(21, 1);
    }
    if isatty(0) != 0 && tcgetattr(0, core::ptr::addr_of_mut!(SAVED_TERMIOS) as *mut u8) == 0 {
        atexit(restore_terminal);
        signal(15, restore_and_die as extern "C" fn(i32) as usize);
        signal(1, restore_and_die as extern "C" fn(i32) as usize);
    }
}

// ---- Faults: a SIGSEGV, SIGBUS, SIGFPE or SIGINT becomes a throw (faults.h) ----
// No longjmp: the handler changes the interrupted context, which goes on at
// prims::fault_resume with the stack pointer kept by prims::forth_enter.

#[repr(C)]
struct SigAction {
    handler: usize,
    mask: [u64; 16],
    flags: i32,
    restorer: usize,
}

pub static mut FAULT_CODE: isize = 0;

unsafe extern "C" fn on_fault(sig: i32, _info: *mut c_void, context: *mut u8) {
    if (*dict::G).throw_handler.is_null() || (*(*dict::G).throw_handler).is_null() {
        signal(sig, 0); // no catch: the fault happens again and ends the program
        return;
    }
    FAULT_CODE = match sig {
        11 => -9,
        7 => -23,
        2 => -28,
        8 => -10,
        _ => -256 - sig as isize,
    };
    // ucontext_t: the general registers start at byte 40; REG_RSP = 15, REG_RIP = 16.
    let regs = context.add(40) as *mut u64;
    *regs.add(15) = prims::SAVED_RSP;
    *regs.add(16) = prims::fault_resume as extern "C" fn() -> P as usize as u64;
}

pub unsafe fn faults_setup() {
    let sa = SigAction {
        handler: on_fault as unsafe extern "C" fn(i32, *mut c_void, *mut u8) as usize,
        mask: [0; 16],
        flags: 4, // SA_SIGINFO
        restorer: 0,
    };
    for sig in [11, 7, 2, 8] {
        sigaction(sig, &sa, core::ptr::null_mut());
    }
}

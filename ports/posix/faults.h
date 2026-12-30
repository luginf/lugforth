// Copyright 2023 Bradley D. Nelson
// Modifications Copyright 2026 Luginfo10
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

#include <setjmp.h>
#include <signal.h>
#ifdef __linux__   // the registers of a fault: Linux only (macOS refuses it, Haiku has none)
# include <ucontext.h>
#endif

#ifndef FAULT_THREAD
# define FAULT_THREAD __thread
#endif
static FAULT_THREAD jmp_buf g_forth_fault;
static FAULT_THREAD int g_forth_signal;

// A fault comes back as a throw, by longjmp. With clang, forth_run itself does the
// setjmp. gcc then treats every register of forth_run with care and stores ip at
// each NEXT, 2 to 3 times slower: there the setjmp is in a small function around
// forth_run, which does what THROWIT does and enters forth_run again.
#if defined(__GNUC__) && !defined(__clang__)
#define FAULT_ENTRY
#define FORTH_RUNNER forth_run_guarded
static cell_t *forth_run_guarded(cell_t *rp) {
  if (setjmp(g_forth_fault)) {
    rp = *g_sys->throw_handler;
    *g_sys->throw_handler = (cell_t *) *rp--;
    // rp now holds a parked state (see PARK): the code goes where its top of stack is
    **(cell_t **) rp = g_forth_signal;
  }
  return forth_run(rp);   // never a tail call: this function calls setjmp
}
#else
#define FORTH_RUNNER forth_run
#define FAULT_ENTRY \
  if (setjmp(g_forth_fault)) { THROWIT(g_forth_signal); }
#endif

static int g_faults_debug;

// Where the program was when it faulted, for the error message (common/errors.fs): how many
// addresses, the throw code, the addresses, innermost first. ip and rp live in registers whose
// numbers the compiler chose, so they are looked for among the saved ones: rp is the nearest
// address above the frame of catch, ip an address of the heap that follows the xt of the
// primitive whose code holds the program counter. Nothing found, or another system or processor:
// the message says what happened without saying where.
#define TRACE_MAX 24   // trace-max of errors.fs
#if defined(__linux__) && defined(__x86_64__)
# define FAULT_REGS(m) (m)->gregs
# define FAULT_NREGS 16   // r8 to r15, rdi, rsi, rbp, rbx, rdx, rax, rcx, rsp
# define FAULT_PC(m) (m)->gregs[16]
#elif defined(__linux__) && defined(__aarch64__)
# define FAULT_REGS(m) (m)->regs
# define FAULT_NREGS 31
# define FAULT_PC(m) (m)->pc
#elif defined(__linux__) && defined(__arm__)
# define FAULT_REGS(m) &(m)->arm_r0
# define FAULT_NREGS 15
# define FAULT_PC(m) (m)->arm_pc
#elif defined(__linux__) && defined(__i386__)
# define FAULT_REGS(m) (m)->gregs
# define FAULT_NREGS 12   // gs to eax: the segments are too small to pass for an address
# define FAULT_PC(m) (m)->gregs[14]
#endif
static cell_t g_fault_trace[TRACE_MAX + 2];

// A page that nothing may touch near the end of each of the three stacks: a word that calls
// itself for ever, or a loop that never stops pushing, faults there and becomes a throw, instead
// of running over the next stack and the dictionary. Nothing is checked at each call: it costs
// no time. A few cells are left after the page, so that taking too much from the next stack
// still reads plain memory (?stack tells it).
#define GUARD_MARGIN 64
static struct { char *start, *end; cell_t code; } g_guards[3] = {
  { 0, 0, -44 }, { 0, 0, -5 }, { 0, 0, -3 },   // in the order of forth_init: floats, return, data
};

static void forth_guard_stacks(void) {
  uintptr_t page = (uintptr_t) sysconf(_SC_PAGESIZE);
  uintptr_t bytes = g_sys->stack_cells * sizeof(cell_t);
  if (page * 4 > bytes) { return; }   // pages too large for these stacks
  cell_t *stacks = g_sys->heap_start + sizeof(G_SYS) / sizeof(cell_t) + 4;   // see forth_init
  for (int i = 0; i < 3; ++i) {
    uintptr_t end = (uintptr_t) (stacks + (i + 1) * g_sys->stack_cells - GUARD_MARGIN);
    end &= ~(page - 1);
    if (mprotect((void *) (end - page), page, PROT_NONE) == 0) {
      g_guards[i].start = (char *) (end - page);
      g_guards[i].end = (char *) end;
    }
  }
}

static int guard_of(const void *a) {   // the stack whose guard page holds a, or -1
  for (int i = 0; i < 3; ++i) {
    if ((const char *) a >= g_guards[i].start && (const char *) a < g_guards[i].end) { return i; }
  }
  return -1;
}

__attribute__((unused))   // without FAULT_REGS, on x86
static void note_place(cell_t code, cell_t *ip, cell_t *rp) {   // ip 0: not known
  cell_t *base = g_sys->throw_handler ? *g_sys->throw_handler : 0;
  cell_t n = 0;
  // a return stack overflow happens on entering a word: ip is not in the caller any more, and the
  // return stack says it all
  if (code != -5) { g_fault_trace[2 + n++] = (cell_t) ip; }
  if (rp && guard_of(rp) >= 0) { rp = (cell_t *) g_guards[guard_of(rp)].start - 1; }
  for (; base && rp > base + 1 && n < TRACE_MAX; --rp) { g_fault_trace[2 + n++] = *rp; }
  g_fault_trace[1] = code;
  g_fault_trace[0] = n;
}

static void note_fault(cell_t code, void *context) {
  g_fault_trace[0] = 0;
  g_fault_trace[1] = code;
#ifdef FAULT_REGS
  if (!g_sys || !g_sys->throw_handler || !*g_sys->throw_handler) { return; }
  mcontext_t *m = &((ucontext_t *) context)->uc_mcontext;
  const cell_t *regs = (const cell_t *) FAULT_REGS(m);
  uintptr_t pc = (uintptr_t) FAULT_PC(m), nearest = 1024;
  cell_t *base = *g_sys->throw_handler;
  cell_t *heap = g_sys->heap_start, *heap_end = g_sys->heap;
  cell_t *rp = 0, *ip = 0;
  const BUILTIN_WORD *last = g_sys->builtins;
  while (last->name) { ++last; }
  for (int i = 0; i < FAULT_NREGS; ++i) {
    cell_t *r = (cell_t *) regs[i];
    if ((cell_t) r & (sizeof(cell_t) - 1)) { continue; }
    if (r >= base && r < base + g_sys->stack_cells && (!rp || r < rp)) { rp = r; continue; }
    // the compiler may fetch the next word before the primitive has done its work (arm64): the
    // xt is then one cell further back
    for (int back = 1; back <= 2; ++back) {
      if (r <= heap + back || r > heap_end || guard_of(r - back) >= 0) { break; }
      cell_t xt = r[-back];
      if (xt <= (cell_t) g_sys->builtins || xt >= (cell_t) last ||
          (xt & (sizeof(cell_t) - 1))) { continue; }
      uintptr_t into = pc - *(uintptr_t *) xt;
      if (into < nearest) { nearest = into; ip = r - back + 1; }
    }
  }
  if (ip || rp) { note_place(code, ip, rp); }
#endif
}

static void forth_signal_handler(int sig, siginfo_t *info, void *context) {
  if (g_faults_debug) {  // LUGFORTH_FAULTS=1: say that a fault happened
    char m[] = "lugforth: fault, signal 00\n";
    m[24] = '0' + (sig / 10) % 10; m[25] = '0' + sig % 10;
    if (write(2, m, sizeof(m) - 1) < 0) { /* nothing to do */ }
  }
#ifdef FAULT_LOG
  FAULT_LOG(sig, info, context);
#endif
  switch (sig) {
    case SIGSEGV: g_forth_signal = -9; break;
    case SIGBUS: g_forth_signal = -23; break;
    case SIGINT: g_forth_signal = -28; break;
    case SIGFPE: g_forth_signal = -10; break;
    default: g_forth_signal = -256 - sig; break;
  }
  if ((sig == SIGSEGV || sig == SIGBUS) && guard_of(info->si_addr) >= 0) {
    g_forth_signal = g_guards[guard_of(info->si_addr)].code;
  }
  note_fault(g_forth_signal, context);
  sigset_t ss;
  sigemptyset(&ss);
  sigprocmask(SIG_SETMASK, &ss, 0);
  longjmp(g_forth_fault, 1);
}

static void forth_faults_setup(void) {
  g_faults_debug = getenv("LUGFORTH_FAULTS") != 0;
  struct sigaction sa;
  memset(&sa, 0, sizeof(sa));
  sa.sa_sigaction = forth_signal_handler;
  sa.sa_flags = SA_SIGINFO;
  sigaction(SIGSEGV, &sa, 0);
  sigaction(SIGBUS, &sa, 0);
  sigaction(SIGINT, &sa, 0);
  sigaction(SIGFPE, &sa, 0);
}

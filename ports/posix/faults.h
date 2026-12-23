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

static __thread jmp_buf g_forth_fault;
static __thread int g_forth_signal;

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

static void forth_signal_handler(int sig) {
  if (g_faults_debug) {  // LUGFORTH_FAULTS=1: say that a fault happened
    char m[] = "lugforth: fault, signal 00\n";
    m[24] = '0' + (sig / 10) % 10; m[25] = '0' + sig % 10;
    if (write(2, m, sizeof(m) - 1) < 0) { /* nothing to do */ }
  }
  switch (sig) {
    case SIGSEGV: g_forth_signal = -9; break;
    case SIGBUS: g_forth_signal = -23; break;
    case SIGINT: g_forth_signal = -28; break;
    case SIGFPE: g_forth_signal = -10; break;
    default: g_forth_signal = -256 - sig; break;
  }
  sigset_t ss;
  sigemptyset(&ss);
  sigprocmask(SIG_SETMASK, &ss, 0);
  longjmp(g_forth_fault, 1);
}

static void forth_faults_setup(void) {
  g_faults_debug = getenv("LUGFORTH_FAULTS") != 0;
  struct sigaction sa;
  memset(&sa, 0, sizeof(sa));
  sa.sa_handler = forth_signal_handler;
  sigaction(SIGSEGV, &sa, 0);
  sigaction(SIGBUS, &sa, 0);
  sigaction(SIGINT, &sa, 0);
  sigaction(SIGFPE, &sa, 0);
}

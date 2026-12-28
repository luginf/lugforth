// Copyright 2021 Bradley D. Nelson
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

#include <dlfcn.h>
#include <signal.h>
// ARM does not trap an integer division by zero as x86 does (see faults.h): it is thrown here.
#if defined(__aarch64__) || defined(__arm__)
# define DIV0_CHECK if (tos == 0) { note_place(-10, ip, rp); THROWIT(-10); NEXT; }
#endif
#include <errno.h>
#include <fcntl.h>
#include <signal.h>
#include <stdlib.h>
#include <termios.h>
#include <unistd.h>
#include <sys/mman.h>

#ifdef LUGFORTH_STATIC
// A static executable (musl) has no dynamic symbol table: dlsym(RTLD_DEFAULT, "open") finds nothing.
// The C functions that the Forth looks up by name (z" open" 3 sysfunc open...) are listed here.
// A new sysfunc in a .fs file needs its name here too (the static tests fail at load: -38).
#include <dirent.h>
#include <netdb.h>
#include <stdio.h>
#include <sys/stat.h>
#include <poll.h>
#include <string.h>
#include <time.h>
#include <sys/ioctl.h>
#include <sys/socket.h>
#include <sys/wait.h>

// The table is generated from the .fs sources by tools/static_syms.py (out/gen/static_syms.h).
#ifdef LUGFORTH_STATIC_SDL
#include "gen/static_syms_sdl.h"
#else
#include "gen/static_syms.h"
#endif
#ifdef LUGFORTH_STATIC_SDL
// SDL2 and the X11 libraries are linked in (ninja posix-static-sdl). The Forth still "opens" libSDL2 by name:
// give it a handle that means "this executable". SDL2_image, SDL2_ttf and SDL2_mixer are linked in too. The other libraries (pthread...)
// are not linked in: dlopen fails (0) and the Forth falls back (bitmap font, no sound).
static void *lug_static_dlopen(const char *name, int flags) {
  static char self;
  return name && !strncmp(name, "libSDL2", 7) ? (void *) &self : 0;
}
#endif
static const struct { const char *name; void *addr; } lug_syms[] = {
#ifdef LUGFORTH_STATIC_SDL
  {"dlopen", (void *) lug_static_dlopen},
#endif
  LUG_SYMS
};
static void *lug_static_dlsym(void *h, const char *n) {
  for (unsigned i = 0; lug_syms[i].name; ++i)
    if (!strcmp(n, lug_syms[i].name)) return lug_syms[i].addr;
  return h && h != RTLD_DEFAULT ? 0 : dlsym(h, n);
}
#define LUG_DLSYM lug_static_dlsym
#endif

// Layers (common/layers.fs): the non-standard primitives go in the vocabulary lugforth.
#define LUGFORTH_VOC lugforth
// Doubles, where a cell has 64 bits (see bits.h). The assembly kernel asks for singles.
#ifndef LUGFORTH_SINGLE_FLOATS
# define LUGFORTH_DOUBLE_FLOATS
#endif
#include "common/primitives.h"
#include "common/calls.h"

#define HEAP_SIZE (10 * 1024 * 1024)
#define STACK_CELLS (8 * 1024)

// NOTE: errno implemented as opcode to avoid a Linux platform dependency.

// Apple arm64 passes the variadic arguments of open, fcntl and ioctl on the stack, not in registers
// like the other arguments: called through a plain function pointer, as sysfunc does, they read
// garbage (the start looped on a failing fcntl). These wrappers take fixed arguments and make the
// real variadic call.
#if defined(__APPLE__) && defined(__aarch64__)
#include <stdio.h>
#include <string.h>
#include <sys/ioctl.h>
static long lug_open(const char *p, long f, long m) { return open(p, (int) f, (int) m); }
static long lug_fcntl(long fd, long c, long a) { return fcntl((int) fd, (int) c, a); }
static long lug_ioctl(long fd, unsigned long r, void *a) { return ioctl((int) fd, r, a); }
static void *lug_dlsym(void *h, const char *n) {
  if (!strcmp(n, "open")) return (void *) lug_open;
  if (!strcmp(n, "fcntl")) return (void *) lug_fcntl;
  if (!strcmp(n, "ioctl")) return (void *) lug_ioctl;
  return dlsym(h, n);
}
#define LUG_DLSYM lug_dlsym
#elif !defined(LUGFORTH_STATIC)
#define LUG_DLSYM dlsym
#endif
#include "ports/posix/host.h"

#define PLATFORM_OPCODE_LIST \
  YL(DLSYM, tos = (cell_t) LUG_DLSYM(a1 ? a1 : RTLD_DEFAULT, c0); NIP) \
  HOST_OPCODE_LIST \
  XV(internals, "errno", ERRNO_INTERNAL, DUP; tos = (cell_t) errno) \
  XV(internals, "fault-trace", FAULT_TRACE, DUP; tos = (cell_t) g_fault_trace) \
  CALLING_OPCODE_LIST \
  FLOATING_POINT_LIST

#define VOCABULARY_LIST V(forth) V(internals) V(lugforth)

#include "common/bits.h"
#include "common/core.h"
#include "ports/posix/faults.h"
#include "common/calling.h"
#include "common/interp.h"
#include "ports/posix/see_source.h"

#ifdef LUGFORTH_MINI
#include "gen/posix_mini_boot.h"
#elif defined(LUGFORTH_JIT)
#include "gen/posix_jit_boot.h"
#else
#include "gen/posix_boot.h"
#endif

// Leave the terminal as found, however we exit (a library calling exit(), as
// Xlib does when its window is closed, bypasses the Forth terminate hook).
static struct termios g_saved_termios;
static int g_have_termios;

static void restore_terminal(void) {
  if (!g_have_termios) return;
  fcntl(0, F_SETFL, fcntl(0, F_GETFL) & ~O_NONBLOCK);
  tcsetattr(0, TCSAFLUSH, &g_saved_termios);
}

static void restore_and_die(int sig) {
  restore_terminal();
  signal(sig, SIG_DFL);
  raise(sig);
}

#ifdef LUGFORTH_STATIC_SDL
// A static alsa-lib cannot load plugins: the "default" device of a Pulse or PipeWire desktop is such a plugin
// (libasound_module_pcm_pulse.so) and fails. plughw:0,0 (card 0) is the default here, tested on a PipeWire desktop; AUDIODEV (the variable SDL reads
// for ALSA) chooses another device.
// The ALSA error lines (one for each plugin tried) are not printed: SDL says "Couldn't open audio device".
extern void snd_lib_error_set_handler(void (*handler)(const char *, int, const char *, int, const char *, ...));
static void lug_alsa_quiet(const char *f, int l, const char *fn, int e, const char *fmt, ...) {}
#endif

static void lug_say(int fd, const char *t) { if (write(fd, t, strlen(t))) {} }

int main(int argc, char *argv[]) {
#ifdef __HAIKU__
  // Haiku loads every program at a random address: an image made by save could not
  // be restored by another run. Run again without that (if the exec fails, go on).
  if (!getenv("DISABLE_ASLR")) {
    setenv("DISABLE_ASLR", "1", 1);
    execvp(argv[0], argv);
  }
#endif
#ifdef LUGFORTH_STATIC_SDL
  setenv("AUDIODEV", "plughw:0,0", 0);
  snd_lib_error_set_handler(lug_alsa_quiet);
#endif
  // Options before everything else: --help, --zoom PERCENT (the zoom of the SDL2 windows, as LUGFORTH_ZOOM)
  while (argc >= 2) {
    if (strcmp(argv[1], "--help") == 0 || strcmp(argv[1], "-h") == 0) {
      lug_say(1,
        "Lugforth: a Forth (ueForth fork, 64 bits, ignores case)\n"
        "\n"
        "usage:\n"
        "  lugforth                    the prompt, in the terminal\n"
        "  lugforth file.fs [args]     run a file (a TIC-80 cart too), then the prompt\n"
        "  lugforth -e words...        run the words, one line for each -e, then the prompt\n"
        "  lugforth --gui [file.fs]    the console window with a menu (SDL2; lugforth-mini has none)\n"
        "  lugforth --help, -h         this list\n"
        "\n"
        "options, to give first:\n"
        "  --no-banner, -q             no banner (version, logo, hint) before the prompt, only the prompt;\n"
        "                              a program can say it with the word banner-off\n"
        "  --zoom PERCENT              the SDL2 windows PERCENT of their size (50 to 400, 100 is none);\n"
        "                              the menu View of --gui sets the size of the text\n"
        "\n"
        "environment:\n"
        "  LUGFORTH_ZOOM=PERCENT       the same as --zoom\n"
        "  LUGFORTH_NO_BANNER=1        the same as --no-banner\n"
        "  LUGFORTH_FONT=file.ttf      the TrueType font of the console window\n"
        "  LUGFORTH_HOME=folder        where lugforth.ini is kept (else ~/.config/lugforth)\n"
        "\n"
        "type 'info' at the prompt for help, 'words' for the list of the words\n");
      return 0;
    }
    if (strcmp(argv[1], "--no-banner") == 0 || strcmp(argv[1], "-q") == 0) {
      setenv("LUGFORTH_NO_BANNER", "1", 1);
      argv[1] = argv[0]; argv += 1; argc -= 1;
      continue;
    }
    if (strcmp(argv[1], "--zoom") == 0) {
      if (argc < 3) { lug_say(2, "--zoom needs a percentage: lugforth --zoom 150 --gui\n"); return 1; }
      setenv("LUGFORTH_ZOOM", argv[2], 1);
      argv[2] = argv[0]; argv += 2; argc -= 2;
      continue;
    }
    break;
  }
  // lugforth --gui & : a background job is stopped by SIGTTOU/SIGTTIN as soon as it touches the
  // terminal (tcsetattr, a read), and the window never opens. The window does not need the terminal.
  if (argc >= 2 && strcmp(argv[1], "--gui") == 0) {
    signal(SIGTTOU, SIG_IGN);
    signal(SIGTTIN, SIG_IGN);
  }
  // lugforth file.fs & : a background job is stopped by SIGTTOU (the raw mode of the terminal) or
  // SIGTTIN (a read) before its window opens, and it would change the modes of the shell in front.
  // It cannot read the terminal anyway: its input is /dev/null (a script that ends quits).
  if (isatty(0) && tcgetpgrp(0) != getpgrp()) {
    int nul = open("/dev/null", O_RDONLY);
    if (nul >= 0) { dup2(nul, 0); close(nul); }
  }
  if (isatty(0) && tcgetattr(0, &g_saved_termios) == 0) {
    g_have_termios = 1;
    atexit(restore_terminal);
    signal(SIGTERM, restore_and_die);
    signal(SIGHUP, restore_and_die);
  }
  // The same address at each run, so that `restore` can take back the image of another run. On 64
  // bits, above the malloc heap of the C library (brk), which Linux puts anywhere in the first
  // GB: at 0x8000000 it was in the way once in a hundred runs or so.
  void *heap = mmap(
      (void *) (cell_t) (sizeof(cell_t) == 8 ? 0x70000000 : 0x8000000), HEAP_SIZE,
      PROT_EXEC | PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANONYMOUS, -1, 0);
  if (heap == MAP_FAILED) {
    // Some systems (macOS on Apple silicon) refuse a writable and executable
    // mapping, or the address hint. Threaded code never runs from the heap.
    heap = mmap(0, HEAP_SIZE, PROT_READ | PROT_WRITE,
                MAP_PRIVATE | MAP_ANONYMOUS, -1, 0);
  }
  forth_init(argc, argv, heap, HEAP_SIZE, boot, sizeof(boot));
  forth_guard_stacks();
  g_sys->runner = FORTH_RUNNER;   // also where a new thread starts (lib/pthreads.fs)
  for (;;) { g_sys->rp = FORTH_RUNNER(g_sys->rp); }
  return 1;
}

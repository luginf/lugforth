// lugforth for Android as a shared library loaded by SDLActivity (route C).
// Same as ports/posix/main.c except that: the entry point is SDL_main, stdout and
// stderr go to logcat (tag "lugforth"), and dlopen of "libFoo-2.0.so.0" falls
// back to "libFoo.so", the name under which SDL2 libraries ship in an APK.
// With LUG_ANDROID_IUP (ports/android/build_iup_apk.sh) the entry point is IupEntryPoint
// instead: lugforth is linked with IUP and its Android driver, and runs on the main thread.

#include <android/log.h>
#include <dlfcn.h>
#include <errno.h>
#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>
#include <signal.h>
// ARM does not trap an integer division by zero as x86 does: thrown here, as in ports/posix/main.c.
#if defined(__aarch64__) || defined(__arm__)
# define DIV0_CHECK if (tos == 0) { note_place(-10, ip, rp); THROWIT(-10); NEXT; }
#endif

#define LUGFORTH_DOUBLE_FLOATS   // on arm64; singles on 32 bits (see bits.h)
#include "common/primitives.h"
#include "common/calls.h"

#define HEAP_SIZE (10 * 1024 * 1024)
#define STACK_CELLS (8 * 1024)

static void *android_dlopen(const char *name, int flags) {
  void *h = dlopen(name, flags);
  if (h || !name) return h;
  // libSDL2_image-2.0.so.0 -> libSDL2_image.so
  char buf[256];
  const char *dash = strstr(name, "-2.0.so");
  if (!dash || (size_t) (dash - name) + 4 > sizeof(buf)) return h;
  memcpy(buf, name, dash - name);
  strcpy(buf + (dash - name), ".so");
  return dlopen(buf, flags);
}

static void *android_dlsym(void *h, const char *name) {
  if (!strcmp(name, "dlopen")) return (void *) android_dlopen;
  return dlsym(h, name);
}

#include "ports/posix/host.h"

#define PLATFORM_OPCODE_LIST \
  Y(DLSYM, tos = (cell_t) android_dlsym(a1 ? a1 : RTLD_DEFAULT, c0); NIP) \
  XV(internals, "errno", ERRNO_INTERNAL, DUP; tos = (cell_t) errno) \
  XV(internals, "fault-trace", FAULT_TRACE, DUP; tos = (cell_t) g_fault_trace) \
  HOST_OPCODE_LIST \
  CALLING_OPCODE_LIST \
  FLOATING_POINT_LIST

#define VOCABULARY_LIST V(forth) V(internals)

#include "common/bits.h"
#include "common/core.h"
#include "ports/android/app/native/faults_android.h"
#include "common/calling.h"
#include "common/interp.h"
#include "ports/posix/see_source.h"

#include "gen/posix_boot.h"

// Forward what Forth prints to logcat, line by line.
static void *log_pump(void *arg) {
  int fd = (int) (long) arg;
  char line[1024];
  size_t n = 0;
  char c;
  while (read(fd, &c, 1) == 1) {
    if (c == '\n' || n == sizeof(line) - 1) {
      line[n] = 0;
      __android_log_write(ANDROID_LOG_INFO, "lugforth", line);
      n = 0;
    } else if (c != '\r') {
      line[n++] = c;
    }
  }
  return 0;
}

static void redirect_output(void) {
  int p[2];
  if (pipe(p)) return;
  dup2(p[1], 1);
  dup2(p[1], 2);
  setvbuf(stdout, 0, _IONBF, 0);
  setvbuf(stderr, 0, _IONBF, 0);
  pthread_t t;
  pthread_create(&t, 0, log_pump, (void *) (long) p[0]);
  pthread_detach(t);
}

static void *forth_heap(void) {
  void *heap = mmap(
      (void *) 0x8000000, HEAP_SIZE,
      PROT_EXEC | PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANONYMOUS, -1, 0);
  if (heap == MAP_FAILED) {
    __android_log_print(ANDROID_LOG_ERROR, "lugforth", "mmap heap failed: %d", errno);
    return 0;
  }
  __android_log_print(ANDROID_LOG_INFO, "lugforth", "heap at %p", heap);
  return heap;
}

#ifdef LUG_ANDROID_IUP
extern "C" char *IupGetGlobal(const char *name);

// Called by IupLaunchActivity of IUP, on the main thread, once IUP is open. The files of
// the APK (assets/resources: start.fs, examples/, lib/) are copied to RESOURCEDIR, where
// lugforth runs start.fs. The window words find their library in this one (LUGFORTH_UI),
// and their wait lets Java handle its messages (ports/iup/lugiup.c), so the main thread
// stays alive. The end of start.fs and of the input (none) is bye: the process ends.
extern "C" __attribute__((visibility("default")))
void IupEntryPoint(void) {
  redirect_output();
  const char *dir = IupGetGlobal("RESOURCEDIR");
  __android_log_print(ANDROID_LOG_INFO, "lugforth", "IupEntryPoint in %s", dir ? dir : "-");
  if (dir && chdir(dir)) { }
  if (dir) {
    char lib[512];
    snprintf(lib, sizeof(lib), "%s/lib", dir);
    setenv("LUGFORTH_LIB", lib, 1);
    // the settings of the ui programs (examples/games/ui_prefs.fs): beside the resources, which IUP
    // copies again at each update
    char home[512];
    snprintf(home, sizeof(home), "%s/../settings", dir);
    setenv("LUGFORTH_HOME", home, 1);
  }
  setenv("LUGFORTH_UI", "libiupapp.so", 1);
  static char name[] = "lugforth", file[] = "start.fs";
  static char *argv[] = { name, file, 0 };
  void *heap = forth_heap();
  if (!heap) { return; }
  forth_init(2, argv, heap, HEAP_SIZE, boot, sizeof(boot));
  forth_guard_stacks();
  for (;;) { g_sys->rp = forth_run(g_sys->rp); }
}
#else
extern "C" __attribute__((visibility("default")))
int SDL_main(int argc, char *argv[]) {
  __android_log_print(ANDROID_LOG_INFO, "lugforth", "SDL_main argc=%d argv1=%s", argc, argc > 1 ? argv[1] : "-");
  redirect_output();
  if (argc > 1) {  // run from the directory of the Forth file, for relative includes
    char dir[512];
    strncpy(dir, argv[1], sizeof(dir) - 1);
    dir[sizeof(dir) - 1] = 0;
    char *slash = strrchr(dir, '/');
    if (slash) { *slash = 0; if (chdir(dir)) { } }
  }
  const char *cwd = getenv("LUGFORTH_CWD");  // set by SdlActivity: the examples folder
  if (cwd && chdir(cwd)) { }
  void *heap = forth_heap();
  if (!heap) { return 1; }
  forth_init(argc, argv, heap, HEAP_SIZE, boot, sizeof(boot));
  forth_guard_stacks();
  __android_log_print(ANDROID_LOG_INFO, "lugforth", "forth_init done");
  for (;;) { g_sys->rp = forth_run(g_sys->rp); }
  return 1;
}
#endif

// The faults of ports/posix/faults.h (the place of an error, the guarded stacks), and each fault
// goes to logcat too, with its address. Forth runs in one thread here: no __thread, which the
// older Androids emulate with malloc, out of place in a signal handler.
#include <signal.h>
#include <ucontext.h>

// the program counter of the fault, which depends on the processor
#if defined(__aarch64__)
# define LOG_PC(c) ((unsigned long) (c)->uc_mcontext.pc)
#elif defined(__arm__)
# define LOG_PC(c) ((unsigned long) (c)->uc_mcontext.arm_pc)
#elif defined(__x86_64__)
# define LOG_PC(c) ((unsigned long) (c)->uc_mcontext.gregs[REG_RIP])
#elif defined(__i386__)
# define LOG_PC(c) ((unsigned long) (c)->uc_mcontext.gregs[REG_EIP])
#else
# define LOG_PC(c) 0UL
#endif

static cell_t *forth_run(cell_t *init_rp);

static void log_fault(int sig, siginfo_t *info, void *context) {
  static int logged = 0;
  if (logged++ < 20) {
    __android_log_print(ANDROID_LOG_ERROR, "lugforth", "signal %d addr %p pc-forth_run %lx", sig,
        info->si_addr, (long) (LOG_PC((ucontext_t *) context) - (unsigned long) forth_run));
  }
}

#define FAULT_THREAD
#define FAULT_LOG(sig, info, context) log_fault(sig, info, context)
#include "ports/posix/faults.h"

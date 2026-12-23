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

// What the posix Forth sources need to know about the system they were compiled
// for: the values of the system headers, read by name (sysconst and host: in
// posix.fs). Included by every C program that embeds gen/posix_boot.h.

#include <dirent.h>
#include <errno.h>
#include <fcntl.h>
#include <netdb.h>
#include <netinet/in.h>
#include <signal.h>
#include <stddef.h>
#include <stdint.h>
#include <string.h>
#include <sys/ioctl.h>
#include <sys/mman.h>
#include <sys/socket.h>
#include <sys/stat.h>
#include <termios.h>
#include <time.h>
#include <unistd.h>

#ifdef __APPLE__
#define LUG_DARWIN 1
#else
#define LUG_DARWIN 0
#endif

// Haiku: no d_type in a dirent. dirent-type! works it out with fstatat and leaves
// it in the first byte of the entry (in d_dev, which the Forth does not read).
#ifdef __HAIKU__
#define LUG_HAIKU 1
#define LUG_D_TYPE 0
static struct dirent *lug_dirent_type(DIR *dh, struct dirent *e) {
  struct stat st;
  if (e) {
    int dir = fstatat(dirfd(dh), e->d_name, &st, AT_SYMLINK_NOFOLLOW) == 0 && S_ISDIR(st.st_mode);
    *(unsigned char *) e = dir ? 4 : 8;
  }
  return e;
}
#else
#define LUG_HAIKU 0
#define LUG_D_TYPE offsetof(struct dirent, d_type)
#define lug_dirent_type(dh, e) (e)
#endif

#ifdef CLOCK_MONOTONIC_RAW
#define LUG_CLOCK_RAW CLOCK_MONOTONIC_RAW
#else
#define LUG_CLOCK_RAW CLOCK_MONOTONIC
#endif

static const struct { const char *name; intptr_t value; } lug_host_consts[] = {
#define C(x) { #x, (intptr_t) (x) },
  C(MAP_FIXED) C(MAP_ANONYMOUS)
  C(O_CREAT) C(O_EXCL) C(O_TRUNC) C(O_APPEND) C(O_NONBLOCK)
  C(EAGAIN) C(EPIPE) C(SIGBUS) C(SIGPIPE)
  C(CLOCK_REALTIME) C(CLOCK_MONOTONIC) C(CLOCK_PROCESS_CPUTIME_ID) C(CLOCK_THREAD_CPUTIME_ID)
  C(F_SETFL)
  C(ICANON) C(ECHO) C(TCSAFLUSH) C(VTIME) C(VMIN) C(TIOCGWINSZ)
  C(AF_INET) C(SOCK_STREAM) C(SOCK_DGRAM) C(SOCK_RAW) C(SOL_SOCKET) C(SO_REUSEADDR)
#undef C
  { "CLOCK_MONOTONIC_RAW", LUG_CLOCK_RAW },
  { "d_type", LUG_D_TYPE },
  { "d_name", offsetof(struct dirent, d_name) },
  { "sizeof(termios)", sizeof(struct termios) },
  { "c_lflag", offsetof(struct termios, c_lflag) },
  { "c_cc", offsetof(struct termios, c_cc) },
  { "sizeof(winsize)", sizeof(struct winsize) },
  { "sizeof(sockaddr_in)", sizeof(struct sockaddr_in) },
  { "sin_family", offsetof(struct sockaddr_in, sin_family) },
  { "h_addr_list", offsetof(struct hostent, h_addr_list) },
};

// The address of the value named a n, or 0: this system does not give it.
static const intptr_t *lug_host_const(const char *a, intptr_t n) {
  for (size_t i = 0; i < sizeof(lug_host_consts) / sizeof(lug_host_consts[0]); ++i) {
    if ((intptr_t) strlen(lug_host_consts[i].name) == n && !memcmp(lug_host_consts[i].name, a, n)) {
      return &lug_host_consts[i].value;
    }
  }
  return 0;
}

// The C code of the primitive xt, or 0 (see_source.h, included after interp.h).
static const char *lug_opcode_source(intptr_t xt);

#define HOST_OPCODE_LIST \
  XV(internals, "opcode-source", OPCODE_SOURCE, tos = (cell_t) lug_opcode_source(tos)) \
  XV(internals, "host-mac?", DARWIN_P, DUP; tos = LUG_DARWIN ? -1 : 0) \
  XV(internals, "host-haiku?", HAIKU_P, DUP; tos = LUG_HAIKU ? -1 : 0) \
  XV(internals, "host-const", HOST_CONST, tos = (cell_t) lug_host_const((const char *) n1, n0); NIP) \
  XV(internals, "dirent-type!", DIRENT_TYPE, tos = (cell_t) lug_dirent_type((DIR *) n1, (struct dirent *) a0); NIP)

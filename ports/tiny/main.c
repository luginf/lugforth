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

// A Forth on 8 primitives, to see the limits (after the choice of sectorForth,
// github.com/cesarblum/sectorforth: no code of it here).
//
// The counting rule. The primitives are the words written in C:
//     exit  @  !  sp@  rp@  0=  +  nand        and for the terminal: key  emit
// Apart from them this file only has the inner interpreter (the NEXT loop and
// what a code field 0 does: enter a colon word), and the loading of the image
// and of the sources. Parsing, searching, numbers and compiling are in Forth
// (kernel.fs, made into an image by meta.fs).
//
// Memory is one array; a Forth address is an offset in it. The two stack
// pointers are cells of that memory (8 and 16): sp@ and rp@ read them, and ! can
// write them. Cell 0 is 1 once the input is a terminal. key at the end of the input leaves the program, and so does going
// to the address 0 (bye is  0 >r  in Forth: no primitive for it).
//
// lugforth-tiny image.bin [source.fs ...]    the sources are read, then stdin.
// TINY_STEPS=1 prints the number of NEXT steps at the end.

#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>

#define SIZE (1 << 20)
#define SP 8
#define RP 16
#define START 24

enum { ENTER, EXIT, FETCH, STORE, SPAT, RPAT, ZEQ, PLUS, NAND, KEY, EMIT,
       LOOPN };   // the optional ninth, -DTINY_LOOP (see loop9.fs)

static unsigned char mem[SIZE + 8];
static unsigned long long steps;

static uint64_t get(uint64_t a) { uint64_t x; memcpy(&x, mem + (a & (SIZE - 1)), 8); return x; }
static void put(uint64_t a, uint64_t x) { memcpy(mem + (a & (SIZE - 1)), &x, 8); }
static void push(uint64_t x) { uint64_t s = get(SP) - 8; put(SP, s); put(s, x); }
static uint64_t pop(void) { uint64_t s = get(SP), x = get(s); put(SP, s + 8); return x; }
static void rpush(uint64_t x) { uint64_t r = get(RP) - 8; put(RP, r); put(r, x); }
static uint64_t rpop(void) { uint64_t r = get(RP), x = get(r); put(RP, r + 8); return x; }

static char **sources;
static int nsources;
static FILE *in;

static void leave(int code) {
  fflush(stdout);
  if (getenv("TINY_STEPS")) fprintf(stderr, "steps: %llu\n", steps);
  exit(code);
}

static int next_char(void) {
  for (;;) {
    if (!in) {
      if (nsources > 0) {
        in = fopen(*sources, "r");
        if (!in) { perror(*sources); leave(1); }
        ++sources; --nsources;
      } else if (nsources == 0) {
        in = stdin; --nsources;
        if (isatty(0)) put(0, 1);   // someone types: the kernel says ok (cell 0)
      }
      else return EOF;
    }
    int c = getc(in);
    if (c != EOF) return c;
    if (in == stdin) return EOF;
    fclose(in);
    in = 0;
  }
}

int main(int argc, char *argv[]) {
  if (argc < 2) { fprintf(stderr, "usage: %s image [source ...]\n", argv[0]); return 1; }
  FILE *f = fopen(argv[1], "rb");
  if (!f || fread(mem, 1, SIZE, f) < 32) { perror(argv[1]); return 1; }
  fclose(f);
  sources = argv + 2;
  nsources = argc - 2;
  if (isatty(0)) fprintf(stderr, "lugforth-tiny\n");
  uint64_t ip = get(START), w, a;
  int c;
  for (;;) {
    ++steps;
    if (!ip) leave(0);   // bye: nothing of the image is at 0
    w = get(ip);
    ip += 8;
    switch (get(w)) {
      case ENTER: rpush(ip); ip = w + 8; break;
      case EXIT: ip = rpop(); break;
      case FETCH: push(get(pop())); break;
      case STORE: a = pop(); w = pop(); put(a, w); break;
      case SPAT: push(get(SP)); break;
      case RPAT: push(get(RP)); break;
      case ZEQ: push(pop() ? 0 : ~0ull); break;
      case PLUS: a = pop(); push(pop() + a); break;
      case NAND: a = pop(); push(~(pop() & a)); break;
      case KEY: c = next_char(); if (c == EOF) leave(0); push(c); break;
      case EMIT: putchar((int) pop()); fflush(stdout); break;
#ifdef TINY_LOOP
      case LOOPN: a = rpop() + 1;   // the index; the limit is under it
        if (a == get(get(RP))) { rpop(); ip += 8; } else { rpush(a); ip = get(ip); }
        break;
#endif
      default: fprintf(stderr, "bad code field at %llu\n", (unsigned long long) w); leave(1);
    }
  }
}

// Copyright 2021 Bradley D. Nelson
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

#define PRINT_ERRORS 0

#define CELL_MASK (sizeof(cell_t) - 1)
#define CELL_LEN(n) (((n) + CELL_MASK) / sizeof(cell_t))
#define FIND(name) find((name), sizeof(name) - 1)
#define UPPER(ch) (((ch) >= 'a' && (ch) <= 'z') ? ((ch) & 0x5F) : (ch))
#define CELL_ALIGNED(a) ((((cell_t) (a)) + CELL_MASK) & ~CELL_MASK)
#define IMMEDIATE 1
#define SMUDGE 2
#define BUILTIN_FORK 4
#define BUILTIN_MARK 8

// Maximum ALSO layers.
#define VOCABULARY_DEPTH 16

#if PRINT_ERRORS
#include <stdio.h>
#endif

enum {
#define V(name) VOC_ ## name,
  VOCABULARY_LIST
#undef V
};

enum {
#define V(name) VOC_ ## name ## _immediate = VOC_ ## name + (IMMEDIATE << 8),
  VOCABULARY_LIST
#undef V
};

// CMOVE and CMOVE> copy one character at a time, from the low end and from the high end:
// on overlapping regions that is the standard result, not that of memmove.
static void cmove_up(void *d, void *s, cell_t n) {
  char *dc = (char *) d, *sc = (char *) s;
  while (n-- > 0) *dc++ = *sc++;
}
static void cmove_down(void *d, void *s, cell_t n) {
  char *dc = (char *) d, *sc = (char *) s;
  while (n-- > 0) dc[n] = sc[n];
}

static cell_t convert(const char *pos, cell_t n, cell_t base, cell_t *ret) {
  *ret = 0;
  cell_t negate = 0;
  if (!n) { return 0; }
  // 'c' is the code of a character.
  if (n == 3 && pos[0] == '\'' && pos[2] == '\'') { *ret = (unsigned char) pos[1]; return -1; }
  if (*pos == '-') { negate = -1; ++pos; --n; }
  // The prefixes # (decimal), $ (hex) and % (binary) set the base for this number only; the sign may follow them.
  if (n && (*pos == '$' || *pos == '#' || *pos == '%')) {
    base = *pos == '$' ? 16 : *pos == '#' ? 10 : 2;
    ++pos; --n;
    if (!n) { return 0; }
    if (!negate && *pos == '-') { negate = -1; ++pos; --n; if (!n) { return 0; } }
  }
  for (; n; --n) {
    uintptr_t d = UPPER(*pos) - '0';
    if (d > 9) {
      d -= 7;
      if (d < 10) { return 0; }
    }
    if (d >= (uintptr_t) base) { return 0; }
    *ret = *ret * base + d;
    ++pos;
  }
  if (negate) { *ret = -*ret; }
  return -1;
}

// The text of a float literal: [sign] digits [. digits0] | [sign] . digits, then
// e or E, [sign], digits0 (Forth 2012, 12.3.7).
#ifdef FLOATS_ARE_DOUBLES
// The digits go to strtod without their point, which depends on the locale: 3.14e0 is given as
// 314e-2. Past DIGITS_MAX digits, a last 1 stands for all those left out (they only tell on
// which side of a tie the number is).
#include <stdlib.h>
#include <stdio.h>
#define DIGITS_MAX 800
static cell_t fconvert(const char *pos, cell_t n, flt_t *ret) {
  const char *end = pos + n;
  cell_t negate = 0, digits = 0, exp_negate = 0, e = 0, scale = 0, kept = 0, more = 0, point = 0;
  char text[DIGITS_MAX + 32];
  *ret = 0;
  if (pos < end && (*pos == '-' || *pos == '+')) { negate = *pos == '-'; ++pos; }
  for (; pos < end && ((*pos >= '0' && *pos <= '9') || (*pos == '.' && !point)); ++pos) {
    if (*pos == '.') { point = 1; continue; }
    ++digits;
    if (kept == DIGITS_MAX) { more |= *pos != '0'; scale += !point; continue; }
    if (kept || *pos != '0') { text[kept++] = *pos; }
    scale -= point;
  }
  if (!digits) { return 0; }
  if (pos >= end || (*pos != 'e' && *pos != 'E')) { return 0; }  // must have E
  ++pos;
  if (pos < end && (*pos == '-' || *pos == '+')) { exp_negate = *pos == '-'; ++pos; }
  for (; pos < end && *pos >= '0' && *pos <= '9'; ++pos) {
    if (e <= 400) { e = e * 10 + (*pos - '0'); }
  }
  if (pos != end || e > 400) { return 0; }
  scale += exp_negate ? -e : e;
  if (more) { text[kept++] = '1'; --scale; }
  if (!kept) { text[kept++] = '0'; }
  snprintf(text + kept, sizeof(text) - kept, "e%ld", (long) scale);
  *ret = strtod(text, 0);
  if (negate) { *ret = -*ret; }
  return -1;
}
#else
// The digits are gathered in a double and scaled by a power of ten in double, then rounded once
// to a float: the float nearest to the text, as strtof gives it (but for a rare double rounding).
static cell_t fconvert(const char *pos, cell_t n, flt_t *ret) {
  const char *end = pos + n;
  cell_t negate = 0, digits = 0, exp_negate = 0, e = 0, scale = 0, k;
  double m = 0, p = 1;
  *ret = 0;
  if (pos < end && (*pos == '-' || *pos == '+')) { negate = *pos == '-'; ++pos; }
  for (; pos < end && *pos >= '0' && *pos <= '9'; ++pos, ++digits) {
    if (m < 1e17) { m = m * 10 + (*pos - '0'); } else { ++scale; }
  }
  if (pos < end && *pos == '.') {
    for (++pos; pos < end && *pos >= '0' && *pos <= '9'; ++pos, ++digits) {
      if (m < 1e17) { m = m * 10 + (*pos - '0'); --scale; }
    }
  }
  if (!digits) { return 0; }
  if (pos >= end || (*pos != 'e' && *pos != 'E')) { return 0; }  // must have E
  ++pos;
  if (pos < end && (*pos == '-' || *pos == '+')) { exp_negate = *pos == '-'; ++pos; }
  for (; pos < end && *pos >= '0' && *pos <= '9'; ++pos) {
    if (e <= 128) { e = e * 10 + (*pos - '0'); }
  }
  if (pos != end || e > 128) { return 0; }
  scale += exp_negate ? -e : e;
  for (k = scale < 0 ? -scale : scale; k > 0 && p < 1e300; --k) { p *= 10; }
  m = scale < 0 ? m / p : m * p;
  *ret = (float) (negate ? -m : m);
  return -1;
}
#endif

// The words on arrays of floats (vfill v+ v- v* v/ vscale vaxpy vsqrt vclamp
// vdot vgather vscatter+): the loops in C, one case a word, numbered as in
// FARRAY of primitives.h. sp holds their cells (n on top), fp their floats.
// Gives sp once the cells are taken; the floats are moved by the entry.
// The web has the same in JavaScript (Farray, ports/web/web.template.js).
static cell_t *farray(cell_t k, cell_t *sp, flt_t *fp) {
  cell_t n = sp[0], i;
  float *a, *b, *c, s;
  cell_t *idx;
  switch (k) {
  case 0:  // vfill ( a n F: r -- )
    a = (float *) sp[-1];
    for (i = 0; i < n; ++i) { a[i] = *fp; }
    return sp - 2;
  case 1: case 2: case 3: case 4:  // v+ v- v* v/ ( a b c n -- )
    a = (float *) sp[-3]; b = (float *) sp[-2]; c = (float *) sp[-1];
    if (k == 1) { for (i = 0; i < n; ++i) { c[i] = a[i] + b[i]; } }
    if (k == 2) { for (i = 0; i < n; ++i) { c[i] = a[i] - b[i]; } }
    if (k == 3) { for (i = 0; i < n; ++i) { c[i] = a[i] * b[i]; } }
    if (k == 4) { for (i = 0; i < n; ++i) { c[i] = a[i] / b[i]; } }
    return sp - 4;
  case 5:  // vscale ( a c n F: m k -- )   c = a m + k
    a = (float *) sp[-2]; c = (float *) sp[-1];
    for (i = 0; i < n; ++i) { c[i] = a[i] * fp[-1] + fp[0]; }
    return sp - 3;
  case 6:  // vaxpy ( a b c n F: r -- )   c = a + r b
    a = (float *) sp[-3]; b = (float *) sp[-2]; c = (float *) sp[-1];
    for (i = 0; i < n; ++i) { c[i] = a[i] + *fp * b[i]; }
    return sp - 4;
  case 7:  // vsqrt ( a c n -- )
    a = (float *) sp[-2]; c = (float *) sp[-1];
    for (i = 0; i < n; ++i) { c[i] = sqrt(a[i]); }
    return sp - 3;
  case 8:  // vclamp ( a c n F: lo hi -- )
    a = (float *) sp[-2]; c = (float *) sp[-1];
    for (i = 0; i < n; ++i) {
      s = a[i] < fp[-1] ? fp[-1] : a[i];
      c[i] = s > fp[0] ? fp[0] : s;
    }
    return sp - 3;
  case 9:  // vdot ( a b n -- F: r )
    a = (float *) sp[-2]; b = (float *) sp[-1];
    *fp = 0;
    for (i = 0; i < n; ++i) { *fp += (flt_t) a[i] * b[i]; }
    return sp - 3;
  case 10: case 11:  // vgather vscatter+ ( src idx dst n -- )
    a = (float *) sp[-3]; idx = (cell_t *) sp[-2]; c = (float *) sp[-1];
    if (k == 10) { for (i = 0; i < n; ++i) { c[i] = a[idx[i]]; } }
    if (k == 11) { for (i = 0; i < n; ++i) { c[idx[i]] += a[i]; } }
    return sp - 4;
  }
  return sp;
}

static cell_t same(const char *a, const char *b, cell_t len) {
  for (;len && UPPER(*a) == UPPER(*b); --len, ++a, ++b);
  return len == 0;
}

static cell_t find(const char *name, cell_t len) {
  if (len == 0) {
    return 0;
  }
  for (cell_t ***voc = g_sys->context; *voc; ++voc) {
    cell_t xt = (cell_t) **voc;
    while (xt) {
      if ((*TOFLAGS(xt) & BUILTIN_FORK)) {
        cell_t vocab = TOLINK(xt)[3];
        for (int i = 0; g_sys->builtins[i].name; ++i) {
          if (g_sys->builtins[i].vocabulary == vocab &&
              len == g_sys->builtins[i].name_length &&
              same(name, g_sys->builtins[i].name, len)) {
            return (cell_t) &g_sys->builtins[i].code;
          }
        }
      }
      if (!(*TOFLAGS(xt) & SMUDGE) &&
          len == *TONAMELEN(xt) &&
          same(name, TONAME(xt), len)) {
        return xt;
      }
      xt = *TOLINK(xt);
    }
  }
  return 0;
}

static void finish(void) {
  if (g_sys->latestxt && !*TOPARAMS(g_sys->latestxt)) {
    cell_t sz = g_sys->heap - &g_sys->latestxt[1];
    if (sz < 0 || sz > 0xffff) { sz = 0xffff; }
    *TOPARAMS(g_sys->latestxt) = sz;
  }
}

static void create(const char *name, cell_t nlength, cell_t flags, void *op) {
  finish();
  g_sys->heap = (cell_t *) CELL_ALIGNED(g_sys->heap);
  for (cell_t n = nlength; n; --n) { CCOMMA(*name++); }  // name
  g_sys->heap = (cell_t *) CELL_ALIGNED(g_sys->heap);
  COMMA(*g_sys->current);  // link
  COMMA((nlength << 8) | flags);  // flags & length
  *g_sys->current = g_sys->heap;
  g_sys->latestxt = g_sys->heap;
  COMMA(op);  // code
}

static int match(char sep, char ch) {
  return sep == ch || (sep == ' ' && (ch == '\t' || ch == '\n' || ch == '\r'));
}

static cell_t parse(cell_t sep, cell_t *ret) {
  if (sep == ' ') {
    while (g_sys->tin < g_sys->ntib &&
           match(sep, g_sys->tib[g_sys->tin])) { ++g_sys->tin; }
  }
  cell_t start = g_sys->tin;
  while (g_sys->tin < g_sys->ntib &&
         !match(sep, g_sys->tib[g_sys->tin])) { ++g_sys->tin; }
  cell_t len = g_sys->tin - start;
  if (g_sys->tin < g_sys->ntib) { ++g_sys->tin; }
  *ret = (cell_t) (g_sys->tib + start);
  return len;
}

static cell_t *evaluate1(cell_t *rp) {
  cell_t call = 0;
  cell_t tos, *sp, *ip;
  flt_t *fp;
  UNPARK;
  cell_t name;
  cell_t len = parse(' ', &name);
  if (len == 0) { DUP; tos = 0; PARK; return rp; }  // ignore empty
  cell_t xt = find((const char *) name, len);
  if (xt) {
    if (g_sys->state && !(*TOFLAGS(xt) & IMMEDIATE)) {
      COMMA(xt);
    } else {
      call = xt;
    }
  } else {
#if PRINT_ERRORS
    fprintf(stderr, "CANT FIND: ");
    fwrite((void *) name, 1, len, stderr);
    fprintf(stderr, "\n");
#endif
    return 0;
  }
  PUSH call;
  PARK;
  return rp;
}

static cell_t *forth_run(cell_t *initrp);

static void forth_init(int argc, char *argv[],
                       void *heap, cell_t heap_size,
                       const char *src, cell_t src_len) {
  g_sys = (G_SYS *) heap;
  memset(g_sys, 0, sizeof(G_SYS));
  g_sys->heap_start = (cell_t *) heap;
  g_sys->heap_size = heap_size;
  g_sys->stack_cells = STACK_CELLS;

  // Start heap after G_SYS area.
  g_sys->heap = g_sys->heap_start + sizeof(G_SYS) / sizeof(cell_t);
  g_sys->heap += 4;  // Leave a little room.

  // Allocate stacks.
  flt_t *fp = (flt_t *) (g_sys->heap + 1); g_sys->heap += STACK_CELLS;
  cell_t *rp = g_sys->heap + 1; g_sys->heap += STACK_CELLS;
  cell_t *sp = g_sys->heap + 1; g_sys->heap += STACK_CELLS;

  // FORTH worldlist (relocated when vocabularies added).
  cell_t *forth_wordlist = g_sys->heap;
  COMMA(0);
  // Vocabulary stack.
  g_sys->current = (cell_t **) forth_wordlist;
  g_sys->context = (cell_t ***) g_sys->heap;
  g_sys->latestxt = 0;
  COMMA(forth_wordlist);
  for (int i = 0; i < VOCABULARY_DEPTH; ++i) { COMMA(0); }

  // Setup boot text.
  g_sys->boot = src;
  g_sys->boot_size = src_len;

  forth_run(0);
#define V(name) \
  create(#name "-builtins", sizeof(#name "-builtins") - 1, \
      BUILTIN_FORK, g_sys->DOCREATE_OP); \
  COMMA(VOC_ ## name);
  VOCABULARY_LIST
#undef V
  g_sys->latestxt = 0;  // So last builtin doesn't get wrong size.
  g_sys->DOLIT_XT = FIND("DOLIT");
  g_sys->DOFLIT_XT = FIND("DOFLIT");
  g_sys->DOEXIT_XT = FIND("EXIT");
  g_sys->YIELD_XT = FIND("YIELD");
  g_sys->notfound = FIND("DROP");

  // Init code.
  cell_t *start = g_sys->heap;
  COMMA(FIND("EVALUATE1"));
  COMMA(FIND("BRANCH"));
  COMMA(start);

  g_sys->argc = argc;
  g_sys->argv = argv;
  g_sys->base = 10;
  g_sys->tib = src;
  g_sys->ntib = src_len;

  *++rp = (cell_t) start;
  *++rp = (cell_t) fp;
  *++rp = (cell_t) sp;
  g_sys->rp = rp;
  g_sys->runner = forth_run;
}

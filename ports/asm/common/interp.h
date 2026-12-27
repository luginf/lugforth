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

// Takes the place of common/interp.h when ports/posix/main.c is compiled with
// -I ports/asm before -I . (see ports/asm/Makefile): the inner interpreter and the
// primitives are in kernel.asm. Here: the table of builtins, made from the same
// lists as the C kernel (a primitive missing in kernel.asm is a link error), and
// what the assembly asks of C.

#include <stddef.h>

#if !defined(__x86_64__) || defined(__clang__)
# error "the asm kernel is for x86-64, and built by g++ (see faults.h: FORTH_RUNNER)"
#endif

// common/core.h has a constant IMMEDIATE (1): the label of the word IMMEDIATE is OP_1, as the
// C kernel names it.
#define ADDROF(x) ((void *) OP_ ## x)

#define Z(flags, name, op, code) extern "C" const char OP_ ## op[];
PLATFORM_OPCODE_LIST
TIER2_OPCODE_LIST
TIER1_OPCODE_LIST
TIER0_OPCODE_LIST
#undef Z

extern "C" cell_t *lug_asm_run(cell_t *rp, G_SYS *sys);

// The offsets that kernel.asm knows.
#define AT(field, n) static_assert(offsetof(G_SYS, field) == n, #field)
AT(heap, 0); AT(current, 8); AT(context, 16); AT(latestxt, 24); AT(notfound, 32);
AT(heap_start, 40); AT(heap_size, 48); AT(stack_cells, 56); AT(boot, 64); AT(boot_size, 72);
AT(tib, 80); AT(ntib, 88); AT(tin, 96); AT(state, 104); AT(base, 112); AT(argc, 120);
AT(argv, 128); AT(runner, 136); AT(throw_handler, 144); AT(DOLIT_XT, 160); AT(DOEXIT_XT, 176);
AT(builtins, 200);
#undef AT
static_assert(offsetof(BUILTIN_WORD, code) == 16, "BUILTIN_WORD");

static cell_t *forth_run(cell_t *init_rp) {
  static const BUILTIN_WORD builtins[] = {
#define Z(flags, name, op, code) \
    name, ((VOC_ ## flags >> 8) & 0xff) | BUILTIN_MARK, \
    sizeof(name) - 1, (VOC_ ## flags & 0xff), ADDROF(op),
    PLATFORM_OPCODE_LIST
    TIER2_OPCODE_LIST
    TIER1_OPCODE_LIST
    TIER0_OPCODE_LIST
#undef Z
    0, 0, 0, 0, 0,
  };

  if (!init_rp) {
    g_sys->DOCREATE_OP = ADDROF(DOCREATE);
    g_sys->builtins = builtins;
    forth_faults_setup();
    return 0;
  }
  return lug_asm_run(init_rp, g_sys);
}

// ---------------------------------------------------------------------------
// The dictionary and the interpreter stay those of common/core.h
// ---------------------------------------------------------------------------

extern "C" {

cell_t lug_find(const char *name, cell_t len) { return find(name, len); }
cell_t lug_parse(cell_t sep, cell_t *ret) { return parse(sep, ret); }
cell_t lug_convert(const char *pos, cell_t n, cell_t base, cell_t *ret) { return convert(pos, n, base, ret); }
cell_t lug_fault_trace_word(void) { return (cell_t) g_fault_trace; }
cell_t *lug_evaluate1(cell_t *rp) { return evaluate1(rp); }
cell_t lug_fconvert(const char *pos, cell_t n, float *ret) { return fconvert(pos, n, ret) | 0; }
cell_t *lug_farray(cell_t k, cell_t *sp, float *fp) { return farray(k, sp, fp); }

// CREATE VARIABLE CONSTANT : read the next name and make its header.
static void lug_define(cell_t flags, const void *op) {
  cell_t name;
  cell_t len = parse(32, &name);
  create((const char *) name, len, flags, (void *) op);
}
void lug_create(void) { lug_define(0, ADDROF(DOCREATE)); COMMA(0); }
void lug_variable(void) { lug_define(0, ADDROF(DOVAR)); COMMA(0); }
void lug_constant(cell_t n) { lug_define(0, ADDROF(DOCON)); COMMA(n); }
void lug_colon(void) { lug_define(SMUDGE, ADDROF(DOCOL)); g_sys->state = -1; }
void lug_does(cell_t *ip) { DOES(ip); }
void lug_immediate(void) { DOIMMEDIATE(); }
void lug_semicolon(void) { COMMA(g_sys->DOEXIT_XT); UNSMUDGE(); g_sys->state = 0; }

// The words of the port (PLATFORM_OPCODE_LIST of main.c).
cell_t lug_dlsym_word(void *lib, const char *name) {
  return (cell_t) LUG_DLSYM(lib ? lib : RTLD_DEFAULT, name);
}
cell_t lug_host_const_word(const char *a, cell_t n) { return (cell_t) lug_host_const(a, n); }
cell_t lug_opcode_source_word(cell_t xt) { return (cell_t) lug_opcode_source(xt); }
cell_t lug_dirent_type_word(DIR *dh, struct dirent *e) { return (cell_t) lug_dirent_type(dh, e); }

}

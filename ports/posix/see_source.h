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

// The C code of the primitives, as text, for `see` (ports/posix/see.fs). Included
// after common/interp.h, by every C program that embeds gen/posix_boot.h.
// lugforth-mini (and -DLUGFORTH_NO_SEE_SOURCE) leaves the text out.

#if !defined(LUGFORTH_MINI) && !defined(LUGFORTH_NO_SEE_SOURCE)

// The same lists as the table of builtins, in the same order, keeping only the code.
// The text is taken before the macros it uses (DUP, NIP...) are expanded.
#undef XV
#undef YV
#undef X
#undef Y
#undef XL
#undef YL
#define XV(flags, name, op, code) #code,
#define YV(flags, op, code) #code,
#define X(name, op, code) #code,
#define Y(op, code) #code,
#define XL(name, op, code) #code,
#define YL(op, code) #code,

static const char *const lug_sources[] = {
  PLATFORM_OPCODE_LIST
  TIER2_OPCODE_LIST
  TIER1_OPCODE_LIST
  TIER0_OPCODE_LIST
};

static const char *lug_opcode_source(cell_t xt) {
  cell_t at = xt - (cell_t) &g_sys->builtins[0].code;
  cell_t size = sizeof(g_sys->builtins[0]);
  cell_t count = sizeof(lug_sources) / sizeof(lug_sources[0]);
  if (at < 0 || at % size || at / size >= count) return 0;
  return lug_sources[at / size];
}

#else

static const char *lug_opcode_source(cell_t) { return 0; }

#endif

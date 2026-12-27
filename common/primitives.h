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

// The primitives: every word of the kernel written in C, one line each in a list
// that the interpreter (interp.h) expands. Those of the ports (ports/*/main.c) and
// the calls of C functions (calls.h) are apart.

#include <inttypes.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>

// ---------------------------------------------------------------------------
// The types and the C macros of the primitives
// ---------------------------------------------------------------------------

typedef intptr_t cell_t;
typedef uintptr_t ucell_t;

#define XV(flags, name, op, code) Z(flags, name, op, code)
#define YV(flags, op, code) Z(flags, #op, op, code)
#define X(name, op, code) Z(forth, name, op, code)
#define Y(op, code) Z(forth, #op, op, code)
// The primitives that are not in the Forth 2012 standard. Their vocabulary is LUGFORTH_VOC:
// forth by default; a port that splits forth in layers (common/layers.fs) defines it as
// lugforth and adds V(lugforth) to its VOCABULARY_LIST.
#ifndef LUGFORTH_VOC
# define LUGFORTH_VOC forth
#endif
// For tools/primitives_doc.fs only, the compiler drops them. GROUP: a title of
// docs/en/PRIMITIVES.md and of docs/fr/PRIMITIVES_fr.md. FORTH: a line of the same word written in Forth, above
// its C entry; the tool copies these lines to lib/didactic.fs, and
// common/primitives_tests.fs compares both. The Forth of the tier 2 words and of
// DO and the loops runs on the web: it is in tier2a_forth.fs, tier2b_forth.fs
// and boot.fs.
#define GROUP(english, french)
#define FORTH(line)
#define XL(name, op, code) XV(LUGFORTH_VOC, name, op, code)
#define YL(op, code) YV(LUGFORTH_VOC, op, code)

#define NIP (--sp)
#define NIPn(n) (sp -= (n))
#define DROP (tos = *sp--)
#define DROPn(n) (NIPn(n-1), DROP)
#define DUP (*++sp = tos)
#define PUSH DUP; tos = (cell_t)

#ifdef WEB_DUMP
# define flt_t float   // the text of the primitives, which fuse_web.js turns into JavaScript
#endif

#define PARK   *++rp = (cell_t) ip; *++rp = (cell_t) fp; DUP; *++rp = (cell_t) sp;
#define UNPARK sp = (cell_t *) *rp--; DROP; fp = (flt_t *) *rp--; ip = (cell_t *) *rp--;

#define THROWIT(n) \
  rp = *g_sys->throw_handler; *g_sys->throw_handler = (cell_t *) *rp--; UNPARK; tos = (n);

#define TOFLAGS(xt) ((uint8_t *) (((cell_t *) (xt)) - 1))
#define TONAMELEN(xt) (TOFLAGS(xt) + 1)
#define TOPARAMS(xt) ((uint16_t *) (TOFLAGS(xt) + 2))
#define TOSIZE(xt) (CELL_ALIGNED(*TONAMELEN(xt)) + sizeof(cell_t) * (3 + *TOPARAMS(xt)))
#define TOLINK(xt) (((cell_t *) (xt)) - 2)
#define TONAME(xt) ((*TOFLAGS(xt) & BUILTIN_MARK) ? (*(char **) TOLINK(xt)) \
    : (((char *) TOLINK(xt)) - CELL_ALIGNED(*TONAMELEN(xt))))
#define TOBODY(xt) (((cell_t *) xt) + ((void *) *((cell_t *) xt) == ADDROF(DOCREATE) || \
                                       (void *) *((cell_t *) xt) == ADDROF(DODOES) ? 2 : 1))

#ifndef COMMA
# define COMMA(n) *g_sys->heap++ = (cell_t) (n)
# define CCOMMA(n) *(uint8_t *) g_sys->heap = (n); \
                   g_sys->heap = (cell_t *) (1 + ((cell_t) g_sys->heap));
# define DOES(ip) **g_sys->current = (cell_t) ADDROF(DODOES); (*g_sys->current)[1] = (cell_t) ip
# define DOIMMEDIATE() *TOFLAGS(*g_sys->current) |= IMMEDIATE
# define UNSMUDGE() *TOFLAGS(*g_sys->current) &= ~SMUDGE; finish()
#endif

// A division by zero raises SIGFPE on x86, where the fault handler of the port turns it into a throw
// (-10). arm64 does not trap: a port there defines DIV0_CHECK to raise it by hand.
#ifndef DIV0_CHECK
# define DIV0_CHECK
#endif

#ifndef SSMOD_FUNC
# if __SIZEOF_POINTER__ == 8
typedef __int128_t dcell_t;
# elif __SIZEOF_POINTER__ == 4 || defined(_M_IX86)
typedef int64_t dcell_t;
# else
#  error "unsupported cell size"
# endif
# define SSMOD_FUNC DIV0_CHECK dcell_t d = (dcell_t) *sp * (dcell_t) sp[-1]; \
                    --sp; cell_t a = (cell_t) (d / tos); \
                    a = a * tos == d ? a : a - ((d < 0) ^ (tos < 0)); \
                    *sp = (cell_t) (d - ((dcell_t) a) * tos); tos = a
#endif

// The words on arrays of floats: farray() of core.h; on the web, Farray of
// web.template.js, called by the code fuse_web.js puts in place of FARRAY(k).
#ifdef WEB_DUMP
# define FARRAY(k) FARRAY(k)
#else
# define FARRAY(k) DUP; sp = farray(k, sp, fp); DROP
#endif

#ifdef WEB_DUMP
// Use */mod as the base for the web version.
# define SLASHMOD_FUNC DUP; *sp = 1; SSMOD_FUNC
# define SLASH_FUNC SLASHMOD_FUNC; NIP
# define MOD_FUNC SLASHMOD_FUNC; DROP
# define CELLSLASH_FUNC DUP; tos = sizeof(cell_t); SLASH_FUNC
#else
// Use separate versions for non-web so throw has the right depth.
# define SLASHMOD_FUNC DIV0_CHECK cell_t d = *sp; cell_t a = d / tos; \
                       cell_t b = a * tos == d ? a : a - ((d < 0) ^ (tos < 0)); \
                       *sp = d - b * tos; tos = b
# define SLASH_FUNC DIV0_CHECK cell_t d = *sp; cell_t a = d / tos; NIP; \
                    tos = a * tos == d ? a : a - ((d < 0) ^ (tos < 0))
# define MOD_FUNC DIV0_CHECK cell_t d = *sp; cell_t a = d / tos; \
                  cell_t b = a * tos == d ? a : a - ((d < 0) ^ (tos < 0)); \
                  NIP; tos = d - b * tos
# define CELLSLASH_FUNC tos = tos < 0 ? ~(~tos / sizeof(cell_t)) : tos / sizeof(cell_t)
#endif

typedef struct {
  const char *name;
  union {
    struct {
      uint8_t flags, name_length;
      uint16_t vocabulary;
    };
    cell_t multi;  // Forces cell alignment throughout.
  };
  const void *code;
} BUILTIN_WORD;

// ---------------------------------------------------------------------------
// Tier 0, the kernel: what cannot be written in Forth
// ---------------------------------------------------------------------------

#define TIER0_OPCODE_LIST \
  GROUP("The kernel: no operation", "Le noyau : ne rien faire") \
  YV(internals, NOP, ) \
  GROUP("Tests and arithmetic", "Tests et calcul") \
  X("0=", ZEQUAL, tos = !tos ? -1 : 0) \
  X("0<", ZLESS, tos = (tos|0) < 0 ? -1 : 0) \
  X("U<", ULESS, tos = ((ucell_t) *sp) < ((ucell_t) tos) ? -1 : 0; --sp) \
  X("+", PLUS, tos += *sp--) \
  XL("U/MOD", USMOD, DIV0_CHECK w = *sp; *sp = (ucell_t) w % (ucell_t) tos; \
                    tos = (ucell_t) w / (ucell_t) tos) \
  X("*/MOD", SSMOD, SSMOD_FUNC) \
  GROUP("Bits", "Bits") \
  Y(LSHIFT, tos = (*sp << tos); --sp) \
  Y(RSHIFT, tos = (((ucell_t) *sp) >> tos); --sp) \
  YL(ARSHIFT, tos = (*sp >> tos); --sp) \
  Y(AND, tos &= *sp--) \
  Y(OR, tos |= *sp--) \
  Y(XOR, tos ^= *sp--) \
  GROUP("The data stack", "La pile de données") \
  X("DUP", ALTDUP, DUP) \
  Y(SWAP, w = tos; tos = *sp; *sp = w) \
  Y(OVER, DUP; tos = sp[-1]) \
  X("DROP", ALTDROP, DROP) \
  GROUP("Reading and writing memory", "Lire et écrire la mémoire") \
  X("@", AT, tos = *(cell_t *) tos) \
  XL("SL@", SLAT, tos = *(int32_t *) tos) \
  XL("UL@", ULAT, tos = *(uint32_t *) tos) \
  XL("SW@", SWAT, tos = *(int16_t *) tos) \
  XL("UW@", UWAT, tos = *(uint16_t *) tos) \
  X("C@", CAT, tos = *(uint8_t *) tos) \
  X("!", STORE, *(cell_t *) tos = *sp--; DROP) \
  XL("L!", LSTORE, *(int32_t *) tos = *sp--; DROP) \
  XL("W!", WSTORE, *(int16_t *) tos = *sp--; DROP) \
  X("C!", CSTORE, *(uint8_t *) tos = *sp--; DROP) \
  GROUP("The stack pointers and the return stack", "Les pointeurs de pile et la pile de retour") \
  XL("SP@", SPAT, DUP; tos = (cell_t) sp) \
  XL("SP!", SPSTORE, sp = (cell_t *) tos; DROP) \
  XL("RP@", RPAT, DUP; tos = (cell_t) rp) \
  XL("RP!", RPSTORE, rp = (cell_t *) tos; DROP) \
  /* locals (common/locals.fs): rp + offset, with no return address of a colon word: no Forth version */ \
  XV(internals, "LOCAL@", LOCALAT, tos += (cell_t) rp; tos = *(cell_t *) tos) \
  XV(internals, "LOCAL!", LOCALSTORE, tos += (cell_t) rp; *(cell_t *) tos = *sp--; DROP) \
  XV(internals, "LOCAL+!", LOCALPLUSSTORE, tos += (cell_t) rp; *((cell_t *) tos) += *sp--; DROP) \
  X(">R", TOR, *++rp = tos; DROP) \
  X("R>", FROMR, DUP; tos = *rp; --rp) \
  X("R@", RAT, DUP; tos = *rp) \
  GROUP("Running code: jumps, loops, literals", "Exécuter le code : sauts, boucles, littéraux") \
  Y(EXECUTE, w = tos; DROP; JMPW) \
  YV(internals, BRANCH, ip = (cell_t *) *ip) \
  YV(internals, 0BRANCH, if (!tos) ip = (cell_t *) *ip; else ++ip; DROP) \
  YV(internals, DONEXT, *rp = *rp - 1; if (~*rp) ip = (cell_t *) *ip; else (--rp, ++ip)) \
  YV(internals, DOLIT, DUP; tos = *ip++) \
  YV(internals, DOSET, *((cell_t *) *ip) = tos; ++ip; DROP) \
  YV(internals, DOCOL, ++rp; *rp = (cell_t) ip; ip = (cell_t *) (w + sizeof(cell_t))) \
  YV(internals, DOCON, DUP; tos = *(cell_t *) (w + sizeof(cell_t))) \
  YV(internals, DOVAR, DUP; tos = w + sizeof(cell_t)) \
  YV(internals, DOCREATE, DUP; tos = w + sizeof(cell_t) * 2) \
  YV(internals, DODOES, DUP; tos = w + sizeof(cell_t) * 2; \
                        ++rp; *rp = (cell_t) ip; \
                        ip = (cell_t *) *(cell_t *) (w + sizeof(cell_t))) \
  YV(internals, ALITERAL, COMMA(g_sys->DOLIT_XT); COMMA(tos); DROP) \
  GROUP("Cells and words of the dictionary", "Cellules et mots du dictionnaire") \
  YL(CELL, DUP; tos = sizeof(cell_t)) \
  XV(internals, "LONG-SIZE", LONG_SIZE, DUP; tos = sizeof(long)) \
  XL("(FIND)", PFIND, tos = find((const char *) *sp, tos); --sp) \
  GROUP("The interpreter and the defining words", "L'interpréteur et les mots de définition") \
  Y(PARSE, DUP; tos = parse(tos, sp)) \
  XV(internals, "S>NUMBER?", \
      CONVERT, tos = convert((const char *) *sp, tos, g_sys->base, sp); \
      if (!tos) --sp) \
  Y(CREATE, DUP; DUP; tos = parse(32, sp); \
            create((const char *) *sp, tos, 0, ADDROF(DOCREATE)); \
            COMMA(0); DROPn(2)) \
  FORTH(": variable ( name -- )   create 0 , ;") \
  Y(VARIABLE, DUP; DUP; tos = parse(32, sp); \
              create((const char *) *sp, tos, 0, ADDROF(DOVAR)); \
              COMMA(0); DROPn(2)) \
  FORTH(": constant ( n name -- )   create , does> @ ;") \
  Y(CONSTANT, DUP; DUP; tos = parse(32, sp); \
              create((const char *) *sp, tos, 0, ADDROF(DOCON)); \
              DROPn(2); COMMA(tos); DROP) \
  X("DOES>", DOES, DOES(ip); ip = (cell_t *) *rp; --rp) \
  Y(IMMEDIATE, DOIMMEDIATE()) \
  X(">BODY", TOBODY, tos = (cell_t) TOBODY(tos)) \
  XV(internals, "'SYS", SYS, DUP; tos = (cell_t) g_sys) \
  YV(internals, YIELD, PARK; return rp) \
  X(":", COLON, DUP; DUP; tos = parse(32, sp); \
                create((const char *) *sp, tos, SMUDGE, ADDROF(DOCOL)); \
                g_sys->state = -1; --sp; DROP) \
  YV(internals, EVALUATE1, PARK; rp = evaluate1(rp); UNPARK; w = tos; DROP; if (w) JMPW) \
  Y(EXIT, ip = (cell_t *) *rp--) \
  XV(internals, "'builtins", TBUILTINS, DUP; tos = (cell_t) &g_sys->builtins->code) \
  XV(forth_immediate, ";", SEMICOLON, COMMA(g_sys->DOEXIT_XT); UNSMUDGE(); g_sys->state = 0)

// ---------------------------------------------------------------------------
// Tier 1: words that Forth could define from the kernel, in C for speed
// ---------------------------------------------------------------------------

#define TIER1_OPCODE_LIST \
  GROUP("Small numbers", "Petits nombres") \
  XV(internals, "0", ZERO, PUSH 0) \
  XV(internals, "1", ONE, PUSH 1) \
  XV(internals, "-1", NEGATIVEONE, PUSH -1) \
  GROUP("Stack and arithmetic", "Pile et calcul") \
  FORTH(": nip ( a b -- b )   swap drop ;") \
  Y(nip, NIP) \
  FORTH(": rdrop ( r: n -- )   r> r> drop >r ;") \
  YL(rdrop, --rp) \
  FORTH(": */ ( a b c -- a*b/c )   */mod nip ;") \
  XV(forth, "*/", STARSLASH, SSMOD_FUNC; NIP) \
  FORTH(": * ( a b -- a*b )   \ shift and add: the low cell of the product, on overflow too") \
  FORTH("   0 -rot begin dup while") \
  FORTH("      dup 1 and if >r swap over + swap r> then") \
  FORTH("      1 rshift >r dup + r>") \
  FORTH("   repeat 2drop ;") \
  X("*", STAR, tos *= *sp--) \
  FORTH(": /mod ( n d -- rem quot )   1 swap */mod ;") \
  X("/mod", SLASHMOD, SLASHMOD_FUNC) \
  FORTH(": / ( n d -- quot )   /mod nip ;") \
  X("/", SLASH, SLASH_FUNC) \
  FORTH(": mod ( n d -- rem )   /mod drop ;") \
  X("mod", MOD, MOD_FUNC) \
  FORTH(": invert ( n -- ~n )   -1 xor ;") \
  Y(invert, tos = ~tos) \
  FORTH(": negate ( n -- -n )   invert 1 + ;") \
  Y(negate, tos = -tos) \
  FORTH(": - ( a b -- a-b )   negate + ;") \
  X("-", MINUS, tos = (*sp--) - tos) \
  FORTH(": rot ( a b c -- b c a )   >r swap r> swap ;") \
  Y(rot, w = sp[-1]; sp[-1] = *sp; *sp = tos; tos = w) \
  FORTH(": -rot ( a b c -- c a b )   swap >r swap r> ;") \
  XL("-rot", MROT, w = tos; tos = *sp; *sp = sp[-1]; sp[-1] = w) \
  FORTH(": ?dup ( n -- n n | 0 )   dup if dup then ;") \
  X("?dup", QDUP, if (tos) DUP) \
  GROUP("Comparisons: -1 is true, 0 false", "Comparaisons : -1 pour vrai, 0 pour faux") \
  FORTH(": < ( a b -- f )   2dup xor 0< if drop 0< else - 0< then ;   \ other signs: a - b may overflow") \
  X("<", LESS, tos = *sp < tos ? -1 : 0; --sp) \
  FORTH(": > ( a b -- f )   swap < ;") \
  X(">", GREATER, tos = *sp > tos ? -1 : 0; --sp) \
  FORTH(": <= ( a b -- f )   > 0= ;") \
  XL("<=", LESSEQ, tos = *sp <= tos ? -1 : 0; --sp) \
  FORTH(": >= ( a b -- f )   < 0= ;") \
  XL(">=", GREATEREQ, tos = *sp >= tos ? -1 : 0; --sp) \
  FORTH(": = ( a b -- f )   - 0= ;") \
  X("=", EQUAL, tos = *sp == tos ? -1 : 0; --sp) \
  FORTH(": <> ( a b -- f )   = 0= ;") \
  X("<>", NOTEQUAL, tos = *sp != tos ? -1 : 0; --sp) \
  FORTH(": 0<> ( n -- f )   0= 0= ;") \
  X("0<>", ZNOTEQUAL, tos = tos ? -1 : 0) \
  GROUP("Characters", "Caractères") \
  FORTH(": bl ( -- 32 )   32 ;") \
  Y(bl, DUP; tos = ' ') \
  FORTH(": nl ( -- 10 )   10 ;") \
  YL(nl, DUP; tos = '\n') \
  GROUP("Increments, doubles and halves", "Incréments, doubles et moitiés") \
  FORTH(": 1+ ( n -- n+1 )   1 + ;") \
  X("1+", ONEPLUS, ++tos) \
  FORTH(": 1- ( n -- n-1 )   -1 + ;") \
  X("1-", ONEMINUS, --tos) \
  FORTH(": 2* ( n -- n*2 )   dup + ;") \
  X("2*", TWOSTAR, tos = tos << 1) \
  FORTH(": 2/ ( n -- n/2 )   1 arshift ;") \
  X("2/", TWOSLASH, tos = tos >> 1) \
  FORTH(": 4* ( n -- n*4 )   2* 2* ;") \
  XL("4*", FOURSTAR, tos = tos << 2) \
  FORTH(": 4/ ( n -- n/4 )   2/ 2/ ;") \
  XL("4/", FOURSLASH, tos = tos >> 2) \
  GROUP("Memory and cells", "Mémoire et cellules") \
  FORTH(": +! ( n a -- )   swap over @ + swap ! ;") \
  X("+!", PLUSSTORE, *((cell_t *) tos) += *sp--; DROP) \
  FORTH(": cell+ ( a -- a' )   cell + ;") \
  X("cell+", CELLPLUS, tos += sizeof(cell_t)) \
  FORTH(": cells ( n -- bytes )   cell * ;") \
  Y(cells, tos *= sizeof(cell_t)) \
  FORTH(": cell/ ( bytes -- n )   cell / ;") \
  XL("cell/", CELLSLASH, CELLSLASH_FUNC) \
  GROUP("Pairs", "Paires") \
  FORTH(": 2drop ( a b -- )   drop drop ;") \
  X("2drop", TWODROP, NIP; DROP) \
  FORTH(": 2dup ( a b -- a b a b )   over over ;") \
  X("2dup", TWODUP, DUP; tos = sp[-1]; DUP; tos = sp[-1]) \
  FORTH(": 3dup ( a b c -- a b c a b c )   >r 2dup r@ -rot r> ;") \
  XL("3dup", THREEDUP, sp += 3; sp[-2] = tos; sp[-1] = sp[-4]; *sp = sp[-3]) \
  FORTH(": 2@ ( a -- x1 x2 )   dup cell+ @ swap @ ;") \
  X("2@", TWOAT, DUP; *sp = ((cell_t *) tos)[1]; tos = *(cell_t *) tos) \
  FORTH(": 2! ( x1 x2 a -- )   swap over ! cell+ ! ;") \
  X("2!", TWOSTORE, *(cell_t *) tos = *sp; \
      ((cell_t *) tos)[1] = sp[-1]; sp -= 2; DROP) \
  GROUP("Blocks of memory", "Blocs de mémoire") \
  FORTH(": cmove ( from to n -- )   0 max 0 ?do over i + c@ over i + c! loop 2drop ;") \
  Y(cmove, cmove_up((void *) *sp, (void *) sp[-1], tos); sp -= 2; DROP) \
  FORTH(": cmove> ( from to n -- )   begin dup 0 > while 1- >r over r@ + c@ over r@ + c! r> repeat drop 2drop ;") \
  X("cmove>", cmove2, cmove_down((void *) *sp, (void *) sp[-1], tos); sp -= 2; DROP) \
  FORTH(": fill ( a n ch -- )   swap 0 max 0 ?do 2dup swap i + c! loop 2drop ;") \
  Y(fill, memset((void *) sp[-1], tos, *sp); sp -= 2; DROP) \
  FORTH(": erase ( a n -- )   0 fill ;") \
  Y(erase, memset((void *) *sp, 0, tos); NIP; DROP) \
  FORTH(": blank ( a n -- )   bl fill ;") \
  Y(blank, memset((void *) *sp, ' ', tos); NIP; DROP) \
  GROUP("Minimum, maximum, absolute value", "Minimum, maximum, valeur absolue") \
  FORTH(": min ( a b -- n )   2dup < if drop else nip then ;") \
  Y(min, tos = tos < *sp ? tos : *sp; NIP) \
  FORTH(": max ( a b -- n )   2dup < if nip else drop then ;") \
  Y(max, tos = tos > *sp ? tos : *sp; NIP) \
  FORTH(": abs ( n -- +n )   dup 0< if negate then ;") \
  Y(abs, tos = tos < 0 ? -tos : tos) \
  GROUP("The compiler", "Le compilateur") \
  FORTH(": here ( -- a )   'heap @ ;") \
  Y(here, DUP; tos = (cell_t) g_sys->heap) \
  FORTH(": allot ( n -- )   'heap +! ;") \
  Y(allot, g_sys->heap = (cell_t *) (tos + (cell_t) g_sys->heap); DROP) \
  FORTH(": , ( n -- )   here ! cell allot ;") \
  X(",", COMMA, COMMA(tos); DROP) \
  FORTH(": c, ( ch -- )   here c! 1 allot ;") \
  X("c,", CCOMMA, CCOMMA(tos); DROP) \
  GROUP("The system area: 'sys is its address, one cell for each variable", "La zone système") \
  FORTH(": 'heap ( -- a )   'sys ;") \
  XV(internals, "'heap", THEAP, DUP; tos = (cell_t) &g_sys->heap) \
  FORTH(": current ( -- a )   'sys cell+ ;") \
  YL(current, DUP; tos = (cell_t) &g_sys->current) \
  FORTH(": 'context ( -- a )   'sys 2 cells + ;") \
  XV(internals, "'context", TCONTEXT, DUP; tos = (cell_t) &g_sys->context) \
  FORTH(": 'latestxt ( -- a )   'sys 3 cells + ;") \
  XV(internals, "'latestxt", TLATESTXT, DUP; tos = (cell_t) &g_sys->latestxt) \
  FORTH(": 'notfound ( -- a )   'sys 4 cells + ;") \
  XV(internals, "'notfound", TNOTFOUND, DUP; tos = (cell_t) &g_sys->notfound) \
  FORTH(": 'heap-start ( -- a )   'sys 5 cells + ;") \
  XV(internals, "'heap-start", THEAP_START, DUP; tos = (cell_t) &g_sys->heap_start) \
  FORTH(": 'heap-size ( -- a )   'sys 6 cells + ;") \
  XV(internals, "'heap-size", THEAP_SIZE, DUP; tos = (cell_t) &g_sys->heap_size) \
  FORTH(": 'stack-cells ( -- a )   'sys 7 cells + ;") \
  XV(internals, "'stack-cells", TSTACK_CELLS, DUP; tos = (cell_t) &g_sys->stack_cells) \
  FORTH(": 'boot ( -- a )   'sys 8 cells + ;") \
  XV(internals, "'boot", TBOOT, DUP; tos = (cell_t) &g_sys->boot) \
  FORTH(": 'boot-size ( -- a )   'sys 9 cells + ;") \
  XV(internals, "'boot-size", TBOOT_SIZE, DUP; tos = (cell_t) &g_sys->boot_size) \
  FORTH(": 'tib ( -- a )   'sys 10 cells + ;") \
  XV(internals, "'tib", TTIB, DUP; tos = (cell_t) &g_sys->tib) \
  FORTH(": #tib ( -- a )   'sys 11 cells + ;") \
  XL("#tib", NTIB, DUP; tos = (cell_t) &g_sys->ntib) \
  FORTH(": >in ( -- a )   'sys 12 cells + ;") \
  X(">in", TIN, DUP; tos = (cell_t) &g_sys->tin) \
  FORTH(": state ( -- a )   'sys 13 cells + ;") \
  Y(state, DUP; tos = (cell_t) &g_sys->state) \
  FORTH(": base ( -- a )   'sys 14 cells + ;") \
  Y(base, DUP; tos = (cell_t) &g_sys->base) \
  FORTH(": 'argc ( -- a )   'sys 15 cells + ;") \
  XV(internals, "'argc", ARGC, DUP; tos = (cell_t) &g_sys->argc) \
  FORTH(": 'argv ( -- a )   'sys 16 cells + ;") \
  XV(internals, "'argv", ARGV, DUP; tos = (cell_t) &g_sys->argv) \
  FORTH(": 'runner ( -- a )   'sys 17 cells + ;") \
  XV(internals, "'runner", RUNNER, DUP; tos = (cell_t) &g_sys->runner) \
  FORTH(": 'throw-handler ( -- a )   'sys 18 cells + ;") \
  XV(internals, "'throw-handler", TTHROW_HANDLER, DUP; tos = (cell_t) &g_sys->throw_handler) \
  GROUP("The vocabulary and the latest word", "Le vocabulaire et le dernier mot") \
  FORTH(": context ( -- a )   'context @ cell+ ;") \
  YL(context, DUP; tos = (cell_t) (g_sys->context + 1)) \
  FORTH(": latestxt ( -- xt )   'latestxt @ ;") \
  YL(latestxt, DUP; tos = (cell_t) g_sys->latestxt) \
  GROUP("Compile state", "État de compilation") \
  FORTH(": [ ( -- )   0 state ! ; immediate") \
  XV(forth_immediate, "[", LBRACKET, g_sys->state = 0) \
  FORTH(": ] ( -- )   -1 state ! ; immediate") \
  XV(forth_immediate, "]", RBRACKET, g_sys->state = -1) \
  FORTH(": literal ( n -- )   aliteral ; immediate") \
  YV(forth_immediate, literal, COMMA(g_sys->DOLIT_XT); COMMA(tos); DROP)

// ---------------------------------------------------------------------------
// Tier 2: the headers of the words, DO and the loops
// ---------------------------------------------------------------------------

#define TIER2_OPCODE_LIST \
  GROUP("The headers of the words", "Les en-têtes des mots") \
  XL(">flags", TOFLAGS, tos = *TOFLAGS(tos)) \
  XL(">flags&", TOFLAGSAT, tos = (cell_t) TOFLAGS(tos)) \
  XL(">params", TOPARAMS, tos = *TOPARAMS(tos)) \
  XL(">size", TOSIZE, tos = TOSIZE(tos)) \
  XL(">link&", TOLINKAT, tos = (cell_t) TOLINK(tos)) \
  XL(">link", TOLINK, tos = *TOLINK(tos)) \
  XL(">name", TONAME, DUP; *sp = (cell_t) TONAME(tos); tos = *TONAMELEN(tos)) \
  GROUP("Alignment and 32-bit fill", "Alignement et remplissage 32 bits") \
  Y(aligned, tos = CELL_ALIGNED(tos)) \
  Y(align, g_sys->heap = (cell_t *) CELL_ALIGNED(g_sys->heap)) \
  YV(internals, fill32, cell_t c = tos; DROP; cell_t n = tos; DROP; \
                        uint32_t *a = (uint32_t *) tos; DROP; \
                        for (;n;--n) *a++ = c) \
  DO_LOOP_OPCODE_LIST

// DO..LOOP in C: the return stack holds the limit, then the index (I is R@).
// A loop ends when the index crosses from limit-1 to limit, either way, as the
// Forth versions in boot.fs (used where a port has no tier 2, the web).
// With x = index - limit + MIN_INT, that crossing is the signed overflow of
// x + step (a change of sign of index - limit alone would also stop the loop
// half a turn away from the limit when the step is large).
#define LOOP_MIN ((ucell_t) 1 << (sizeof(cell_t) * 8 - 1))
#define LOOP_X ((ucell_t) *rp - (ucell_t) rp[-1] + LOOP_MIN)
#define LOOP_ENDS(s) ((cell_t) ((LOOP_X ^ (LOOP_X + (ucell_t) (s))) & \
                                ((ucell_t) (s) ^ (LOOP_X + (ucell_t) (s)))) < 0)
#define DO_LOOP_OPCODE_LIST \
  GROUP("DO and the loops", "DO et les boucles") \
  XV(internals, "(DO)", PDO, *++rp = *sp--; *++rp = tos; DROP) \
  XV(internals, "(?DO)", PQDO, if (tos == *sp) { --sp; DROP; ip = (cell_t *) *ip; } \
                               else { *++rp = *sp--; *++rp = tos; DROP; ++ip; }) \
  XV(internals, "(LOOP)", PLOOP, if (LOOP_ENDS(1)) { rp -= 2; ++ip; } \
                                 else { *rp = (cell_t) ((ucell_t) *rp + 1); ip = (cell_t *) *ip; }) \
  XV(internals, "(+LOOP)", PPLOOP, if (LOOP_ENDS(tos)) { rp -= 2; ++ip; } \
                                   else { *rp = (cell_t) ((ucell_t) *rp + tos); ip = (cell_t *) *ip; } DROP)

// ---------------------------------------------------------------------------
// Floating point
// ---------------------------------------------------------------------------

#define FLOATING_POINT_LIST \
  GROUP("Floating point: stack and memory", "Flottants : pile et mémoire") \
  YV(internals, DOFLIT, *++fp = *(flt_t *) ip; ++ip) \
  XL("FP@", FPAT, DUP; tos = (cell_t) fp) \
  XL("FP!", FPSTORE, fp = (flt_t *) tos; DROP) \
  X("F@", FLAT, *++fp = *(flt_t *) tos; DROP) \
  X("F!", FLSTORE, *(flt_t *) tos = *fp--; DROP) \
  X("SF@", FAT, *++fp = *(float *) tos; DROP) \
  X("SF!", FSTORE, *(float *) tos = *fp--; DROP) \
  Y(FDUP, fp[1] = *fp; ++fp) \
  FORTH(": FNIP ( F: a b -- b )   fswap fdrop ;") \
  YL(FNIP, fp[-1] = *fp; --fp) \
  Y(FDROP, --fp) \
  Y(FOVER, fp[1] = fp[-1]; ++fp) \
  Y(FSWAP, ft = fp[-1]; fp[-1] = *fp; *fp = ft) \
  Y(FROT, ft = fp[-2]; fp[-2] = fp[-1]; fp[-1] = *fp; *fp = ft) \
  GROUP("Floating point: comparisons and arithmetic", "Flottants : comparaisons et calcul") \
  Y(FNEGATE, *fp = -*fp) \
  X("F0<", FZLESS, DUP; tos = *fp < 0.0f ? -1 : 0; --fp) \
  X("F0=", FZEQUAL, DUP; tos = *fp == 0.0f ? -1 : 0; --fp) \
  XL("F=", FEQUAL, DUP; tos = fp[-1] == fp[0] ? -1 : 0; fp -= 2) \
  X("F<", FLESS, DUP; tos = fp[-1] < fp[0] ? -1 : 0; fp -= 2) \
  FORTH(": F> ( F: a b -- ) ( -- f )   fswap f< ;") \
  XL("F>", FGREATER, DUP; tos = fp[-1] > fp[0] ? -1 : 0; fp -= 2) \
  FORTH(": F<> ( F: a b -- ) ( -- f )   f= 0= ;") \
  XL("F<>", FNEQUAL, DUP; tos = fp[-1] != fp[0] ? -1 : 0; fp -= 2) \
  FORTH(": F<= ( F: a b -- ) ( -- f )   f> 0= ;") \
  XL("F<=", FLESSEQ, DUP; tos = fp[-1] <= fp[0] ? -1 : 0; fp -= 2) \
  FORTH(": F>= ( F: a b -- ) ( -- f )   f< 0= ;") \
  XL("F>=", FGREATEREQ, DUP; tos = fp[-1] >= fp[0] ? -1 : 0; fp -= 2) \
  X("F+", FPLUS, fp[-1] = fp[-1] + *fp; --fp) \
  FORTH(": F- ( F: a b -- a-b )   fnegate f+ ;") \
  X("F-", FMINUS, fp[-1] = fp[-1] - *fp; --fp) \
  X("F*", FSTAR, fp[-1] = fp[-1] * *fp; --fp) \
  X("F/", FSLASH, fp[-1] = fp[-1] / *fp; --fp) \
  FORTH(": 1/F ( F: a -- 1/a )   1e fswap f/ ;") \
  XL("1/F", FINVERSE, *fp = 1.0f / *fp) \
  X("S>F", STOF, *++fp = (flt_t) tos; DROP) \
  X("F>S", FTOS, DUP; tos = (cell_t) *fp--) \
  XV(internals, "S>FLOAT?", FCONVERT, \
      ++fp; tos = fconvert((const char *) *sp, tos, fp)|0; if (!tos) --fp; --sp) \
  GROUP("Floating point: sizes", "Flottants : tailles") \
  YL(SFLOAT, DUP; tos = sizeof(float)) \
  FORTH(": SFLOATS ( n -- bytes )   sfloat * ;") \
  Y(SFLOATS, tos *= sizeof(float)) \
  FORTH(": SFLOAT+ ( a -- a' )   sfloat + ;") \
  X("SFLOAT+", SFLOATPLUS, tos += sizeof(float)) \
  GROUP("Floating point: functions", "Flottants : fonctions") \
  FORTH(": PI ( F: -- pi )   3.14159265359e ;") \
  XL("PI", PI_CONST, *++fp = (flt_t) 3.14159265358979323846) \
  Y(FSIN, *fp = sin(+*fp)) \
  Y(FCOS, *fp = cos(+*fp)) \
  Y(FSINCOS, fp[1] = cos(+*fp); *fp = sin(+*fp); ++fp) \
  Y(FATAN2, fp[-1] = atan2(+fp[-1], +*fp); --fp) \
  X("F**", FSTARSTAR, fp[-1] = pow(+fp[-1], +*fp); --fp) \
  Y(FLOOR, *fp = floor(+*fp)) \
  Y(FEXP, *fp = exp(+*fp)) \
  Y(FLN, *fp = log(+*fp)) \
  Y(FABS, *fp = fabs(+*fp)) \
  Y(FMIN, fp[-1] = fmin(+fp[-1], +*fp); --fp) \
  Y(FMAX, fp[-1] = fmax(+fp[-1], +*fp); --fp) \
  FORTH(": FSQRT ( F: r -- sqrt )   \ Newton, 20 steps") \
  FORTH("   1e 20 0 do fover fover f/ f+ 0.5e f* loop fnip ;") \
  Y(FSQRT, *fp = sqrt(+*fp)) \
  GROUP("Floating point: arrays", "Flottants : tableaux") \
  FORTH(": VFILL ( a n F: r -- )   0 ?do fdup dup i sfloats + sf! loop drop fdrop ;") \
  XL("VFILL", VFILL, FARRAY(0); --fp) \
  FORTH(": V+ ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f+ dup i sfloats + sf! loop drop 2drop ;") \
  XL("V+", VPLUS, FARRAY(1)) \
  FORTH(": V- ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f- dup i sfloats + sf! loop drop 2drop ;") \
  XL("V-", VMINUS, FARRAY(2)) \
  FORTH(": V* ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f* dup i sfloats + sf! loop drop 2drop ;") \
  XL("V*", VSTAR, FARRAY(3)) \
  FORTH(": V/ ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f/ dup i sfloats + sf! loop drop 2drop ;") \
  XL("V/", VSLASH, FARRAY(4)) \
  FORTH(": VSCALE ( a c n F: m k -- )   \ c = a m + k") \
  FORTH("   0 ?do over i sfloats + sf@ frot fdup frot f* frot fswap fover f+ dup i sfloats + sf! loop 2drop fdrop fdrop ;") \
  XL("VSCALE", VSCALE, FARRAY(5); fp -= 2) \
  FORTH(": VAXPY ( a b c n F: r -- )   \ c = a + r b") \
  FORTH("   0 ?do over i sfloats + sf@ fover f* 2 pick i sfloats + sf@ f+ dup i sfloats + sf! loop drop 2drop fdrop ;") \
  XL("VAXPY", VAXPY, FARRAY(6); --fp) \
  FORTH(": VSQRT ( a c n -- )   0 ?do over i sfloats + sf@ fsqrt dup i sfloats + sf! loop 2drop ;") \
  XL("VSQRT", VSQRT, FARRAY(7)) \
  FORTH(": VCLAMP ( a c n F: lo hi -- )") \
  FORTH("   0 ?do over i sfloats + sf@ frot fswap fover fmax frot fswap fover fmin dup i sfloats + sf! loop 2drop fdrop fdrop ;") \
  XL("VCLAMP", VCLAMP, FARRAY(8); fp -= 2) \
  FORTH(": VDOT ( a b n -- F: r )   0e 0 ?do over i sfloats + sf@ dup i sfloats + sf@ f* f+ loop 2drop ;") \
  XL("VDOT", VDOT, ++fp; FARRAY(9)) \
  FORTH(": VGATHER ( src idx dst n -- )   \ dst[i] = src[idx[i]], idx: cells") \
  FORTH("   0 ?do 2 pick 2 pick i cells + @ sfloats + sf@ dup i sfloats + sf! loop drop 2drop ;") \
  XL("VGATHER", VGATHER, FARRAY(10)) \
  FORTH(": VSCATTER+ ( src idx dst n -- )   \ dst[idx[i]] += src[i]") \
  FORTH("   0 ?do 2 pick i sfloats + sf@ dup 2 pick i cells + @ sfloats + dup sf@ f+ sf! loop drop 2drop ;") \
  XL("VSCATTER+", VSCATTERPLUS, FARRAY(11))

# The primitives, in C and in Forth

A primitive is a word the processor runs as machine code, compiled from
C. For most of them Lugforth also has a version written in Forth, which
says what the word does with simpler words. Both give the same results
(`common/primitives_tests.fs`). Lugforth runs the C one.

In the C code, `tos` is the top of the data stack, `sp` points to the
cell below it, `rp` to the top of the return stack, `ip` to the next
word to run. `DUP` pushes a copy of `tos`, `DROP` pops it, `NIP` removes
the cell under it.

This file is made by `tools/primitives_doc.fs`: do not edit it.

## The stacks

### `nip` `( a b -- b )`

C, `common/tier1_opcodes.h`:

```c
NIP
```

Forth:

```forth
: nip ( a b -- b )   swap drop ;
```

### `rdrop` `( r: n -- )`

C, `common/tier1_opcodes.h`:

```c
--rp
```

Forth:

```forth
: rdrop ( r: n -- )   r> r> drop >r ;
```

### `rot` `( a b c -- b c a )`

C, `common/tier1_opcodes.h`:

```c
w = sp[-1];
sp[-1] = *sp;
*sp = tos;
tos = w
```

Forth:

```forth
: rot ( a b c -- b c a )   >r swap r> swap ;
```

### `-rot` `( a b c -- c a b )`

C, `common/tier1_opcodes.h`:

```c
w = tos;
tos = *sp;
*sp = sp[-1];
sp[-1] = w
```

Forth:

```forth
: -rot ( a b c -- c a b )   swap >r swap r> ;
```

### `?dup` `( n -- n n | 0 )`

C, `common/tier1_opcodes.h`:

```c
if (tos) DUP
```

Forth:

```forth
: ?dup ( n -- n n | 0 )   dup if dup then ;
```

### `2drop` `( a b -- )`

C, `common/tier1_opcodes.h`:

```c
NIP;
DROP
```

Forth:

```forth
: 2drop ( a b -- )   drop drop ;
```

### `2dup` `( a b -- a b a b )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = sp[-1];
DUP;
tos = sp[-1]
```

Forth:

```forth
: 2dup ( a b -- a b a b )   over over ;
```

### `3dup` `( a b c -- a b c a b c )`

C, `common/tier1_opcodes.h`:

```c
sp += 3;
sp[-2] = tos;
sp[-1] = sp[-4];
*sp = sp[-3]
```

Forth:

```forth
: 3dup ( a b c -- a b c a b c )   >r 2dup r@ -rot r> ;
```

## Arithmetic

### `*/` `( a b c -- a*b/c )`

C, `common/tier1_opcodes.h`:

```c
SSMOD_FUNC;
NIP
```

Forth:

```forth
: */ ( a b c -- a*b/c )   */mod nip ;
```

### `*` `( a b -- a*b )`

C, `common/tier1_opcodes.h`:

```c
tos *= *sp--
```

Forth:

```forth
: * ( a b -- a*b )   \ shift and add: the low cell of the product, on overflow too
   0 -rot begin dup while
      dup 1 and if >r swap over + swap r> then
      1 rshift >r dup + r>
   repeat 2drop ;
```

### `/mod` `( n d -- rem quot )`

C, `common/tier1_opcodes.h`:

```c
SLASHMOD_FUNC
```

Forth:

```forth
: /mod ( n d -- rem quot )   1 swap */mod ;
```

### `/` `( n d -- quot )`

C, `common/tier1_opcodes.h`:

```c
SLASH_FUNC
```

Forth:

```forth
: / ( n d -- quot )   /mod nip ;
```

### `mod` `( n d -- rem )`

C, `common/tier1_opcodes.h`:

```c
MOD_FUNC
```

Forth:

```forth
: mod ( n d -- rem )   /mod drop ;
```

### `invert` `( n -- ~n )`

C, `common/tier1_opcodes.h`:

```c
tos = ~tos
```

Forth:

```forth
: invert ( n -- ~n )   -1 xor ;
```

### `negate` `( n -- -n )`

C, `common/tier1_opcodes.h`:

```c
tos = -tos
```

Forth:

```forth
: negate ( n -- -n )   invert 1 + ;
```

### `-` `( a b -- a-b )`

C, `common/tier1_opcodes.h`:

```c
tos = (*sp--) - tos
```

Forth:

```forth
: - ( a b -- a-b )   negate + ;
```

### `1+` `( n -- n+1 )`

C, `common/tier1_opcodes.h`:

```c
++tos
```

Forth:

```forth
: 1+ ( n -- n+1 )   1 + ;
```

### `1-` `( n -- n-1 )`

C, `common/tier1_opcodes.h`:

```c
--tos
```

Forth:

```forth
: 1- ( n -- n-1 )   -1 + ;
```

### `2*` `( n -- n*2 )`

C, `common/tier1_opcodes.h`:

```c
tos = tos << 1
```

Forth:

```forth
: 2* ( n -- n*2 )   dup + ;
```

### `2/` `( n -- n/2 )`

C, `common/tier1_opcodes.h`:

```c
tos = tos >> 1
```

Forth:

```forth
: 2/ ( n -- n/2 )   1 arshift ;
```

### `4*` `( n -- n*4 )`

C, `common/tier1_opcodes.h`:

```c
tos = tos << 2
```

Forth:

```forth
: 4* ( n -- n*4 )   2* 2* ;
```

### `4/` `( n -- n/4 )`

C, `common/tier1_opcodes.h`:

```c
tos = tos >> 2
```

Forth:

```forth
: 4/ ( n -- n/4 )   2/ 2/ ;
```

## Comparisons: -1 is true, 0 false

### `<` `( a b -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = *sp < tos ? -1 : 0;
--sp
```

Forth:

```forth
: < ( a b -- f )   2dup xor 0< if drop 0< else - 0< then ;   \ other signs: a - b may overflow
```

### `>` `( a b -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = *sp > tos ? -1 : 0;
--sp
```

Forth:

```forth
: > ( a b -- f )   swap < ;
```

### `<=` `( a b -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = *sp <= tos ? -1 : 0;
--sp
```

Forth:

```forth
: <= ( a b -- f )   > 0= ;
```

### `>=` `( a b -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = *sp >= tos ? -1 : 0;
--sp
```

Forth:

```forth
: >= ( a b -- f )   < 0= ;
```

### `=` `( a b -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = *sp == tos ? -1 : 0;
--sp
```

Forth:

```forth
: = ( a b -- f )   - 0= ;
```

### `<>` `( a b -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = *sp != tos ? -1 : 0;
--sp
```

Forth:

```forth
: <> ( a b -- f )   = 0= ;
```

### `0<>` `( n -- f )`

C, `common/tier1_opcodes.h`:

```c
tos = tos ? -1 : 0
```

Forth:

```forth
: 0<> ( n -- f )   0= 0= ;
```

### `min` `( a b -- n )`

C, `common/tier1_opcodes.h`:

```c
tos = tos < *sp ? tos : *sp;
NIP
```

Forth:

```forth
: min ( a b -- n )   2dup < if drop else nip then ;
```

### `max` `( a b -- n )`

C, `common/tier1_opcodes.h`:

```c
tos = tos > *sp ? tos : *sp;
NIP
```

Forth:

```forth
: max ( a b -- n )   2dup < if nip else drop then ;
```

### `abs` `( n -- +n )`

C, `common/tier1_opcodes.h`:

```c
tos = tos < 0 ? -tos : tos
```

Forth:

```forth
: abs ( n -- +n )   dup 0< if negate then ;
```

## Characters

### `bl` `( -- 32 )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = ' '
```

Forth:

```forth
: bl ( -- 32 )   32 ;
```

### `nl` `( -- 10 )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = ' n'
```

Forth:

```forth
: nl ( -- 10 )   10 ;
```

## Memory

### `+!` `( n a -- )`

C, `common/tier1_opcodes.h`:

```c
*((cell_t *) tos) += *sp--;
DROP
```

Forth:

```forth
: +! ( n a -- )   swap over @ + swap ! ;
```

### `cell+` `( a -- a' )`

C, `common/tier1_opcodes.h`:

```c
tos += sizeof(cell_t)
```

Forth:

```forth
: cell+ ( a -- a' )   cell + ;
```

### `cells` `( n -- bytes )`

C, `common/tier1_opcodes.h`:

```c
tos *= sizeof(cell_t)
```

Forth:

```forth
: cells ( n -- bytes )   cell * ;
```

### `cell/` `( bytes -- n )`

C, `common/tier1_opcodes.h`:

```c
CELLSLASH_FUNC
```

Forth:

```forth
: cell/ ( bytes -- n )   cell / ;
```

### `2@` `( a -- x1 x2 )`

C, `common/tier1_opcodes.h`:

```c
DUP;
*sp = ((cell_t *) tos)[1];
tos = *(cell_t *) tos
```

Forth:

```forth
: 2@ ( a -- x1 x2 )   dup cell+ @ swap @ ;
```

### `2!` `( x1 x2 a -- )`

C, `common/tier1_opcodes.h`:

```c
*(cell_t *) tos = *sp;
((cell_t *) tos)[1] = sp[-1];
sp -= 2;
DROP
```

Forth:

```forth
: 2! ( x1 x2 a -- )   swap over ! cell+ ! ;
```

### `cmove` `( from to n -- )`

C, `common/tier1_opcodes.h`:

```c
cmove_up((void *) *sp, (void *) sp[-1], tos);
sp -= 2;
DROP
```

Forth:

```forth
: cmove ( from to n -- )   0 max 0 ?do over i + c@ over i + c! loop 2drop ;
```

### `cmove>` `( from to n -- )`

C, `common/tier1_opcodes.h`:

```c
cmove_down((void *) *sp, (void *) sp[-1], tos);
sp -= 2;
DROP
```

Forth:

```forth
: cmove> ( from to n -- )   begin dup 0 > while 1- >r over r@ + c@ over r@ + c! r> repeat drop 2drop ;
```

### `fill` `( a n ch -- )`

C, `common/tier1_opcodes.h`:

```c
memset((void *) sp[-1], tos, *sp);
sp -= 2;
DROP
```

Forth:

```forth
: fill ( a n ch -- )   swap 0 max 0 ?do 2dup swap i + c! loop 2drop ;
```

### `erase` `( a n -- )`

C, `common/tier1_opcodes.h`:

```c
memset((void *) *sp, 0, tos);
NIP;
DROP
```

Forth:

```forth
: erase ( a n -- )   0 fill ;
```

### `blank` `( a n -- )`

C, `common/tier1_opcodes.h`:

```c
memset((void *) *sp, ' ', tos);
NIP;
DROP
```

Forth:

```forth
: blank ( a n -- )   bl fill ;
```

## The system area: 'sys is its address, one cell for each variable

### `'heap` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->heap
```

Forth:

```forth
: 'heap ( -- a )   'sys ;
```

### `current` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->current
```

Forth:

```forth
: current ( -- a )   'sys cell+ ;
```

### `'context` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->context
```

Forth:

```forth
: 'context ( -- a )   'sys 2 cells + ;
```

### `'latestxt` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->latestxt
```

Forth:

```forth
: 'latestxt ( -- a )   'sys 3 cells + ;
```

### `'notfound` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->notfound
```

Forth:

```forth
: 'notfound ( -- a )   'sys 4 cells + ;
```

### `'heap-start` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->heap_start
```

Forth:

```forth
: 'heap-start ( -- a )   'sys 5 cells + ;
```

### `'heap-size` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->heap_size
```

Forth:

```forth
: 'heap-size ( -- a )   'sys 6 cells + ;
```

### `'stack-cells` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->stack_cells
```

Forth:

```forth
: 'stack-cells ( -- a )   'sys 7 cells + ;
```

### `'boot` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->boot
```

Forth:

```forth
: 'boot ( -- a )   'sys 8 cells + ;
```

### `'boot-size` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->boot_size
```

Forth:

```forth
: 'boot-size ( -- a )   'sys 9 cells + ;
```

### `'tib` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->tib
```

Forth:

```forth
: 'tib ( -- a )   'sys 10 cells + ;
```

### `#tib` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->ntib
```

Forth:

```forth
: #tib ( -- a )   'sys 11 cells + ;
```

### `>in` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->tin
```

Forth:

```forth
: >in ( -- a )   'sys 12 cells + ;
```

### `state` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->state
```

Forth:

```forth
: state ( -- a )   'sys 13 cells + ;
```

### `base` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->base
```

Forth:

```forth
: base ( -- a )   'sys 14 cells + ;
```

### `'argc` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->argc
```

Forth:

```forth
: 'argc ( -- a )   'sys 15 cells + ;
```

### `'argv` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->argv
```

Forth:

```forth
: 'argv ( -- a )   'sys 16 cells + ;
```

### `'runner` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->runner
```

Forth:

```forth
: 'runner ( -- a )   'sys 17 cells + ;
```

### `'throw-handler` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->throw_handler
```

Forth:

```forth
: 'throw-handler ( -- a )   'sys 18 cells + ;
```

### `context` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) (g_sys->context + 1)
```

Forth:

```forth
: context ( -- a )   'context @ cell+ ;
```

### `latestxt` `( -- xt )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) g_sys->latestxt
```

Forth:

```forth
: latestxt ( -- xt )   'latestxt @ ;
```

## The dictionary and the compiler

### `here` `( -- a )`

C, `common/tier1_opcodes.h`:

```c
DUP;
tos = (cell_t) g_sys->heap
```

Forth:

```forth
: here ( -- a )   'heap @ ;
```

### `allot` `( n -- )`

C, `common/tier1_opcodes.h`:

```c
g_sys->heap = (cell_t *) (tos + (cell_t) g_sys->heap);
DROP
```

Forth:

```forth
: allot ( n -- )   'heap +! ;
```

### `,` `( n -- )`

C, `common/tier1_opcodes.h`:

```c
COMMA(tos);
DROP
```

Forth:

```forth
: , ( n -- )   here ! cell allot ;
```

### `c,` `( ch -- )`

C, `common/tier1_opcodes.h`:

```c
CCOMMA(tos);
DROP
```

Forth:

```forth
: c, ( ch -- )   here c! 1 allot ;
```

### `[` `( -- )`

C, `common/tier1_opcodes.h`:

```c
g_sys->state = 0
```

Forth:

```forth
: [ ( -- )   0 state ! ; immediate
```

### `]` `( -- )`

C, `common/tier1_opcodes.h`:

```c
g_sys->state = -1
```

Forth:

```forth
: ] ( -- )   -1 state ! ; immediate
```

### `literal` `( n -- )`

C, `common/tier1_opcodes.h`:

```c
COMMA(g_sys->DOLIT_XT);
COMMA(tos);
DROP
```

Forth:

```forth
: literal ( n -- )   aliteral ; immediate
```

### `fill32` `( a n v -- )`

C, `common/tier2_opcodes.h`:

```c
cell_t c = tos;
DROP;
cell_t n = tos;
DROP;
uint32_t *a = (uint32_t *) tos;
DROP;
for (;n;--n) *a++ = c
```

Forth:

```forth
: fill32 ( a n v -- )   swap >r swap r> 0 ?do 2dup l! 4 + loop 2drop ;   \ 4 bytes each: l!, not !
```

### `aligned` `( a -- a )`

C, `common/tier2_opcodes.h`:

```c
tos = CELL_ALIGNED(tos)
```

Forth:

```forth
: aligned ( a -- a ) cell 1 - dup >r + r> invert and ;
```

### `align`

C, `common/tier2_opcodes.h`:

```c
g_sys->heap = (cell_t *) CELL_ALIGNED(g_sys->heap)
```

Forth:

```forth
: align   here aligned here - allot ;
```

## Dictionary Format

### `>flags&` `( xt -- a )`

C, `common/tier2_opcodes.h`:

```c
tos = (cell_t) TOFLAGS(tos)
```

Forth:

```forth
: >flags& ( xt -- a ) cell - ;
```

### `>flags` `( xt -- flags )`

C, `common/tier2_opcodes.h`:

```c
tos = *TOFLAGS(tos)
```

Forth:

```forth
: >flags ( xt -- flags ) >flags& c@ ;
```

### `>params` `( xt -- n )`

C, `common/tier2_opcodes.h`:

```c
tos = *TOPARAMS(tos)
```

Forth:

```forth
: >params ( xt -- n ) >flags& 2 + sw@ $ffff and ;
```

### `>size` `( xt -- n )`

C, `common/tier2_opcodes.h`:

```c
tos = TOSIZE(tos)
```

Forth:

```forth
: >size ( xt -- n ) dup >params cells swap >name-length aligned + 3 cells + ;
```

### `>link&` `( xt -- a )`

C, `common/tier2_opcodes.h`:

```c
tos = (cell_t) TOLINK(tos)
```

Forth:

```forth
: >link& ( xt -- a ) 2 cells - ;
```

### `>link` `( xt -- a )`

C, `common/tier2_opcodes.h`:

```c
tos = *TOLINK(tos)
```

Forth:

```forth
: >link ( xt -- a ) >link& @ ;
```

### `>name` `( xt -- a n )`

C, `common/tier2_opcodes.h`:

```c
DUP;
*sp = (cell_t) TONAME(tos);
tos = *TONAMELEN(tos)
```

Forth:

```forth
: >name ( xt -- a n )
  dup >flags 8 and if
    dup >link swap >name-length
  else
    dup >name-length swap >link& over aligned - swap
  then
;
```

## Loops

### `(DO)` `( n n -- .. )`

C, `common/tier2_opcodes.h`:

```c
*++rp = *sp--;
*++rp = tos;
DROP
```

Forth:

```forth
: DO ( n n -- .. ) swap r> -rot >r >r >r ;
```

### `(?DO)` `( n n -- n n f .. )`

C, `common/tier2_opcodes.h`:

```c
if (tos == *sp) {
--sp;
DROP;
ip = (cell_t *) *ip;
}
else {
*++rp = *sp--;
*++rp = tos;
DROP;
++ip;
}
```

Forth:

```forth
: ?DO ( n n -- n n f .. )
   2dup = if 2drop r> @ >r else swap r> cell+ -rot >r >r >r then ;
```

### `(+LOOP)` `( n -- )`

C, `common/tier2_opcodes.h`:

```c
if (LOOP_ENDS(tos)) {
rp -= 2;
++ip;
}
else {
*rp = (cell_t) ((ucell_t) *rp + tos);
ip = (cell_t *) *ip;
}
DROP
```

Forth:

```forth
: +LOOP ( n -- ) r> swap r> 2dup r@ - 1 cells 8 * 1- 1 swap lshift + 2dup + rot over xor -rot xor and 0<
                 if 2drop rdrop cell+ >r else + >r @ >r then ;
```

### `(LOOP)`

C, `common/tier2_opcodes.h`:

```c
if (LOOP_ENDS(1)) {
rp -= 2;
++ip;
}
else {
*rp = (cell_t) ((ucell_t) *rp + 1);
ip = (cell_t *) *ip;
}
```

Forth:

```forth
: LOOP   r> 1 r> 2dup r@ - 1 cells 8 * 1- 1 swap lshift + 2dup + rot over xor -rot xor and 0<
         if 2drop rdrop cell+ >r else + >r @ >r then ;
```

## The kernel: only in C

### `NOP`

C, `common/tier0_opcodes.h`:

```c
/* nothing */
```

### `0=`

C, `common/tier0_opcodes.h`:

```c
tos = !tos ? -1 : 0
```

### `0<`

C, `common/tier0_opcodes.h`:

```c
tos = (tos|0) < 0 ? -1 : 0
```

### `U<`

C, `common/tier0_opcodes.h`:

```c
tos = ((ucell_t) *sp) < ((ucell_t) tos) ? -1 : 0;
--sp
```

### `+`

C, `common/tier0_opcodes.h`:

```c
tos += *sp--
```

### `U/MOD`

C, `common/tier0_opcodes.h`:

```c
DIV0_CHECK w = *sp;
*sp = (ucell_t) w % (ucell_t) tos;
tos = (ucell_t) w / (ucell_t) tos
```

### `*/MOD`

C, `common/tier0_opcodes.h`:

```c
SSMOD_FUNC
```

### `LSHIFT`

C, `common/tier0_opcodes.h`:

```c
tos = (*sp << tos);
--sp
```

### `RSHIFT`

C, `common/tier0_opcodes.h`:

```c
tos = (((ucell_t) *sp) >> tos);
--sp
```

### `ARSHIFT`

C, `common/tier0_opcodes.h`:

```c
tos = (*sp >> tos);
--sp
```

### `AND`

C, `common/tier0_opcodes.h`:

```c
tos &= *sp--
```

### `OR`

C, `common/tier0_opcodes.h`:

```c
tos |= *sp--
```

### `XOR`

C, `common/tier0_opcodes.h`:

```c
tos ^= *sp--
```

### `DUP`

C, `common/tier0_opcodes.h`:

```c
DUP
```

### `SWAP`

C, `common/tier0_opcodes.h`:

```c
w = tos;
tos = *sp;
*sp = w
```

### `OVER`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = sp[-1]
```

### `DROP`

C, `common/tier0_opcodes.h`:

```c
DROP
```

### `@`

C, `common/tier0_opcodes.h`:

```c
tos = *(cell_t *) tos
```

### `SL@`

C, `common/tier0_opcodes.h`:

```c
tos = *(int32_t *) tos
```

### `UL@`

C, `common/tier0_opcodes.h`:

```c
tos = *(uint32_t *) tos
```

### `SW@`

C, `common/tier0_opcodes.h`:

```c
tos = *(int16_t *) tos
```

### `UW@`

C, `common/tier0_opcodes.h`:

```c
tos = *(uint16_t *) tos
```

### `C@`

C, `common/tier0_opcodes.h`:

```c
tos = *(uint8_t *) tos
```

### `!`

C, `common/tier0_opcodes.h`:

```c
*(cell_t *) tos = *sp--;
DROP
```

### `L!`

C, `common/tier0_opcodes.h`:

```c
*(int32_t *) tos = *sp--;
DROP
```

### `W!`

C, `common/tier0_opcodes.h`:

```c
*(int16_t *) tos = *sp--;
DROP
```

### `C!`

C, `common/tier0_opcodes.h`:

```c
*(uint8_t *) tos = *sp--;
DROP
```

### `SP@`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = (cell_t) sp
```

### `SP!`

C, `common/tier0_opcodes.h`:

```c
sp = (cell_t *) tos;
DROP
```

### `RP@`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = (cell_t) rp
```

### `RP!`

C, `common/tier0_opcodes.h`:

```c
rp = (cell_t *) tos;
DROP
```

### `>R`

C, `common/tier0_opcodes.h`:

```c
*++rp = tos;
DROP
```

### `R>`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = *rp;
--rp
```

### `R@`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = *rp
```

### `EXECUTE`

C, `common/tier0_opcodes.h`:

```c
w = tos;
DROP;
JMPW
```

### `BRANCH`

C, `common/tier0_opcodes.h`:

```c
ip = (cell_t *) *ip
```

### `0BRANCH`

C, `common/tier0_opcodes.h`:

```c
if (!tos) ip = (cell_t *) *ip;
else ++ip;
DROP
```

### `DONEXT`

C, `common/tier0_opcodes.h`:

```c
*rp = *rp - 1;
if (~*rp) ip = (cell_t *) *ip;
else (--rp, ++ip)
```

### `DOLIT`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = *ip++
```

### `DOSET`

C, `common/tier0_opcodes.h`:

```c
*((cell_t *) *ip) = tos;
++ip;
DROP
```

### `DOCOL`

C, `common/tier0_opcodes.h`:

```c
++rp;
*rp = (cell_t) ip;
ip = (cell_t *) (w + sizeof(cell_t))
```

### `DOCON`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = *(cell_t *) (w + sizeof(cell_t))
```

### `DOVAR`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = w + sizeof(cell_t)
```

### `DOCREATE`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = w + sizeof(cell_t) * 2
```

### `DODOES`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = w + sizeof(cell_t) * 2;
++rp;
*rp = (cell_t) ip;
ip = (cell_t *) *(cell_t *) (w + sizeof(cell_t))
```

### `ALITERAL`

C, `common/tier0_opcodes.h`:

```c
COMMA(g_sys->DOLIT_XT);
COMMA(tos);
DROP
```

### `CELL`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = sizeof(cell_t)
```

### `LONG-SIZE`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = sizeof(long)
```

### `(FIND)`

C, `common/tier0_opcodes.h`:

```c
tos = find((const char *) *sp, tos);
--sp
```

### `PARSE`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = parse(tos, sp)
```

### `S>NUMBER?`

C, `common/tier0_opcodes.h`:

```c
tos = convert((const char *) *sp, tos, g_sys->base, sp);
if (!tos) --sp
```

### `CREATE`

C, `common/tier0_opcodes.h`:

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, 0, ADDROF(DOCREATE));
COMMA(0);
DROPn(2)
```

### `VARIABLE`

C, `common/tier0_opcodes.h`:

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, 0, ADDROF(DOVAR));
COMMA(0);
DROPn(2)
```

### `CONSTANT`

C, `common/tier0_opcodes.h`:

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, 0, ADDROF(DOCON));
DROPn(2);
COMMA(tos);
DROP
```

### `DOES>`

C, `common/tier0_opcodes.h`:

```c
DOES(ip);
ip = (cell_t *) *rp;
--rp
```

### `IMMEDIATE`

C, `common/tier0_opcodes.h`:

```c
DOIMMEDIATE()
```

### `>BODY`

C, `common/tier0_opcodes.h`:

```c
tos = (cell_t) TOBODY(tos)
```

### `'SYS`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = (cell_t) g_sys
```

### `YIELD`

C, `common/tier0_opcodes.h`:

```c
PARK;
return rp
```

### `:`

C, `common/tier0_opcodes.h`:

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, SMUDGE, ADDROF(DOCOL));
g_sys->state = -1;
--sp;
DROP
```

### `EVALUATE1`

C, `common/tier0_opcodes.h`:

```c
PARK;
rp = evaluate1(rp);
UNPARK;
w = tos;
DROP;
if (w) JMPW
```

### `EXIT`

C, `common/tier0_opcodes.h`:

```c
ip = (cell_t *) *rp--
```

### `'builtins`

C, `common/tier0_opcodes.h`:

```c
DUP;
tos = (cell_t) &g_sys->builtins->code
```

### `;`

C, `common/tier0_opcodes.h`:

```c
COMMA(g_sys->DOEXIT_XT);
UNSMUDGE();
g_sys->state = 0
```

## Other primitives, only in C

### `0`

C, `common/tier1_opcodes.h`:

```c
PUSH 0
```

### `1`

C, `common/tier1_opcodes.h`:

```c
PUSH 1
```

### `-1`

C, `common/tier1_opcodes.h`:

```c
PUSH -1
```


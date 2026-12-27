# Les primitives, en C et en Forth

Une primitive est un mot que le processeur exécute en code machine,
compilé depuis du C. Pour beaucoup d'entre elles il y a aussi une
version écrite en Forth, qui dit ce que fait le mot avec des mots plus
simples. Les deux donnent les mêmes résultats
(`common/primitives_tests.fs`). Lugforth exécute celle en C (le web
celle en Forth pour les mots des en-têtes, `DO` et les boucles).

Dans le code C, `tos` est le sommet de la pile de données, `sp` pointe
sur la cellule en dessous, `rp` sur le sommet de la pile de retour,
`fp` sur celui de la pile flottante, `ip` sur le prochain mot à
exécuter. `DUP` empile une copie de `tos`, `DROP` le dépile, `NIP`
retire la cellule qui est dessous.

`lib-needs didactic` puis `primitives-forth` exécute celles en Forth
(voir le manuel).

Ce fichier est produit par `tools/primitives_doc.fs` à partir de
`common/primitives.h` et des fichiers Forth du web : ne pas le modifier.

## Le noyau : ne rien faire

### `NOP`

```c
/* nothing */
```

## Tests et calcul

### `0=`

```c
tos = !tos ? -1 : 0
```

### `0<`

```c
tos = (tos|0) < 0 ? -1 : 0
```

### `U<`

```c
tos = ((ucell_t) *sp) < ((ucell_t) tos) ? -1 : 0;
--sp
```

### `+`

```c
tos += *sp--
```

### `U/MOD`

```c
DIV0_CHECK w = *sp;
*sp = (ucell_t) w % (ucell_t) tos;
tos = (ucell_t) w / (ucell_t) tos
```

### `*/MOD`

```c
SSMOD_FUNC
```

## Bits

### `LSHIFT`

```c
tos = (*sp << tos);
--sp
```

### `RSHIFT`

```c
tos = (((ucell_t) *sp) >> tos);
--sp
```

### `ARSHIFT`

```c
tos = (*sp >> tos);
--sp
```

### `AND`

```c
tos &= *sp--
```

### `OR`

```c
tos |= *sp--
```

### `XOR`

```c
tos ^= *sp--
```

## La pile de données

### `DUP`

```c
DUP
```

### `SWAP`

```c
w = tos;
tos = *sp;
*sp = w
```

### `OVER`

```c
DUP;
tos = sp[-1]
```

### `DROP`

```c
DROP
```

## Lire et écrire la mémoire

### `@`

```c
tos = *(cell_t *) tos
```

### `SL@`

```c
tos = *(int32_t *) tos
```

### `UL@`

```c
tos = *(uint32_t *) tos
```

### `SW@`

```c
tos = *(int16_t *) tos
```

### `UW@`

```c
tos = *(uint16_t *) tos
```

### `C@`

```c
tos = *(uint8_t *) tos
```

### `!`

```c
*(cell_t *) tos = *sp--;
DROP
```

### `L!`

```c
*(int32_t *) tos = *sp--;
DROP
```

### `W!`

```c
*(int16_t *) tos = *sp--;
DROP
```

### `C!`

```c
*(uint8_t *) tos = *sp--;
DROP
```

## Les pointeurs de pile et la pile de retour

### `SP@`

```c
DUP;
tos = (cell_t) sp
```

### `SP!`

```c
sp = (cell_t *) tos;
DROP
```

### `RP@`

```c
DUP;
tos = (cell_t) rp
```

### `RP!`

```c
rp = (cell_t *) tos;
DROP
```

### `LOCAL@`

```c
tos += (cell_t) rp;
tos = *(cell_t *) tos
```

### `LOCAL!`

```c
tos += (cell_t) rp;
*(cell_t *) tos = *sp--;
DROP
```

### `LOCAL+!`

```c
tos += (cell_t) rp;
*((cell_t *) tos) += *sp--;
DROP
```

### `>R`

```c
*++rp = tos;
DROP
```

### `R>`

```c
DUP;
tos = *rp;
--rp
```

### `R@`

```c
DUP;
tos = *rp
```

## Exécuter le code : sauts, boucles, littéraux

### `EXECUTE`

```c
w = tos;
DROP;
JMPW
```

### `BRANCH`

```c
ip = (cell_t *) *ip
```

### `0BRANCH`

```c
if (!tos) ip = (cell_t *) *ip;
else ++ip;
DROP
```

### `DONEXT`

```c
*rp = *rp - 1;
if (~*rp) ip = (cell_t *) *ip;
else (--rp, ++ip)
```

### `DOLIT`

```c
DUP;
tos = *ip++
```

### `DOSET`

```c
*((cell_t *) *ip) = tos;
++ip;
DROP
```

### `DOCOL`

```c
++rp;
*rp = (cell_t) ip;
ip = (cell_t *) (w + sizeof(cell_t))
```

### `DOCON`

```c
DUP;
tos = *(cell_t *) (w + sizeof(cell_t))
```

### `DOVAR`

```c
DUP;
tos = w + sizeof(cell_t)
```

### `DOCREATE`

```c
DUP;
tos = w + sizeof(cell_t) * 2
```

### `DODOES`

```c
DUP;
tos = w + sizeof(cell_t) * 2;
++rp;
*rp = (cell_t) ip;
ip = (cell_t *) *(cell_t *) (w + sizeof(cell_t))
```

### `ALITERAL`

```c
COMMA(g_sys->DOLIT_XT);
COMMA(tos);
DROP
```

## Cellules et mots du dictionnaire

### `CELL`

```c
DUP;
tos = sizeof(cell_t)
```

### `LONG-SIZE`

```c
DUP;
tos = sizeof(long)
```

### `(FIND)`

```c
tos = find((const char *) *sp, tos);
--sp
```

## L'interpréteur et les mots de définition

### `PARSE`

```c
DUP;
tos = parse(tos, sp)
```

### `S>NUMBER?`

```c
tos = convert((const char *) *sp, tos, g_sys->base, sp);
if (!tos) --sp
```

### `CREATE`

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, 0, ADDROF(DOCREATE));
COMMA(0);
DROPn(2)
```

### `VARIABLE` `( name -- )`

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, 0, ADDROF(DOVAR));
COMMA(0);
DROPn(2)
```

Forth :

```forth
: variable ( name -- )   create 0 , ;
```

### `CONSTANT` `( n name -- )`

```c
DUP;
DUP;
tos = parse(32, sp);
create((const char *) *sp, tos, 0, ADDROF(DOCON));
DROPn(2);
COMMA(tos);
DROP
```

Forth :

```forth
: constant ( n name -- )   create , does> @ ;
```

### `DOES>`

```c
DOES(ip);
ip = (cell_t *) *rp;
--rp
```

### `IMMEDIATE`

```c
DOIMMEDIATE()
```

### `>BODY`

```c
tos = (cell_t) TOBODY(tos)
```

### `'SYS`

```c
DUP;
tos = (cell_t) g_sys
```

### `YIELD`

```c
PARK;
return rp
```

### `:`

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

```c
PARK;
rp = evaluate1(rp);
UNPARK;
w = tos;
DROP;
if (w) JMPW
```

### `EXIT`

```c
ip = (cell_t *) *rp--
```

### `'builtins`

```c
DUP;
tos = (cell_t) &g_sys->builtins->code
```

### `;`

```c
COMMA(g_sys->DOEXIT_XT);
UNSMUDGE();
g_sys->state = 0
```

## Petits nombres

### `0`

```c
PUSH 0
```

### `1`

```c
PUSH 1
```

### `-1`

```c
PUSH -1
```

## Pile et calcul

### `nip` `( a b -- b )`

```c
NIP
```

Forth :

```forth
: nip ( a b -- b )   swap drop ;
```

### `rdrop` `( r: n -- )`

```c
--rp
```

Forth :

```forth
: rdrop ( r: n -- )   r> r> drop >r ;
```

### `*/` `( a b c -- a*b/c )`

```c
SSMOD_FUNC;
NIP
```

Forth :

```forth
: */ ( a b c -- a*b/c )   */mod nip ;
```

### `*` `( a b -- a*b )`

```c
tos *= *sp--
```

Forth :

```forth
: * ( a b -- a*b )   \ shift and add: the low cell of the product, on overflow too
   0 -rot begin dup while
      dup 1 and if >r swap over + swap r> then
      1 rshift >r dup + r>
   repeat 2drop ;
```

### `/mod` `( n d -- rem quot )`

```c
SLASHMOD_FUNC
```

Forth :

```forth
: /mod ( n d -- rem quot )   1 swap */mod ;
```

### `/` `( n d -- quot )`

```c
SLASH_FUNC
```

Forth :

```forth
: / ( n d -- quot )   /mod nip ;
```

### `mod` `( n d -- rem )`

```c
MOD_FUNC
```

Forth :

```forth
: mod ( n d -- rem )   /mod drop ;
```

### `invert` `( n -- ~n )`

```c
tos = ~tos
```

Forth :

```forth
: invert ( n -- ~n )   -1 xor ;
```

### `negate` `( n -- -n )`

```c
tos = -tos
```

Forth :

```forth
: negate ( n -- -n )   invert 1 + ;
```

### `-` `( a b -- a-b )`

```c
tos = (*sp--) - tos
```

Forth :

```forth
: - ( a b -- a-b )   negate + ;
```

### `rot` `( a b c -- b c a )`

```c
w = sp[-1];
sp[-1] = *sp;
*sp = tos;
tos = w
```

Forth :

```forth
: rot ( a b c -- b c a )   >r swap r> swap ;
```

### `-rot` `( a b c -- c a b )`

```c
w = tos;
tos = *sp;
*sp = sp[-1];
sp[-1] = w
```

Forth :

```forth
: -rot ( a b c -- c a b )   swap >r swap r> ;
```

### `?dup` `( n -- n n | 0 )`

```c
if (tos) DUP
```

Forth :

```forth
: ?dup ( n -- n n | 0 )   dup if dup then ;
```

## Comparaisons : -1 pour vrai, 0 pour faux

### `<` `( a b -- f )`

```c
tos = *sp < tos ? -1 : 0;
--sp
```

Forth :

```forth
: < ( a b -- f )   2dup xor 0< if drop 0< else - 0< then ;   \ other signs: a - b may overflow
```

### `>` `( a b -- f )`

```c
tos = *sp > tos ? -1 : 0;
--sp
```

Forth :

```forth
: > ( a b -- f )   swap < ;
```

### `<=` `( a b -- f )`

```c
tos = *sp <= tos ? -1 : 0;
--sp
```

Forth :

```forth
: <= ( a b -- f )   > 0= ;
```

### `>=` `( a b -- f )`

```c
tos = *sp >= tos ? -1 : 0;
--sp
```

Forth :

```forth
: >= ( a b -- f )   < 0= ;
```

### `=` `( a b -- f )`

```c
tos = *sp == tos ? -1 : 0;
--sp
```

Forth :

```forth
: = ( a b -- f )   - 0= ;
```

### `<>` `( a b -- f )`

```c
tos = *sp != tos ? -1 : 0;
--sp
```

Forth :

```forth
: <> ( a b -- f )   = 0= ;
```

### `0<>` `( n -- f )`

```c
tos = tos ? -1 : 0
```

Forth :

```forth
: 0<> ( n -- f )   0= 0= ;
```

## Caractères

### `bl` `( -- 32 )`

```c
DUP;
tos = ' '
```

Forth :

```forth
: bl ( -- 32 )   32 ;
```

### `nl` `( -- 10 )`

```c
DUP;
tos = ' n'
```

Forth :

```forth
: nl ( -- 10 )   10 ;
```

## Incréments, doubles et moitiés

### `1+` `( n -- n+1 )`

```c
++tos
```

Forth :

```forth
: 1+ ( n -- n+1 )   1 + ;
```

### `1-` `( n -- n-1 )`

```c
--tos
```

Forth :

```forth
: 1- ( n -- n-1 )   -1 + ;
```

### `2*` `( n -- n*2 )`

```c
tos = tos << 1
```

Forth :

```forth
: 2* ( n -- n*2 )   dup + ;
```

### `2/` `( n -- n/2 )`

```c
tos = tos >> 1
```

Forth :

```forth
: 2/ ( n -- n/2 )   1 arshift ;
```

### `4*` `( n -- n*4 )`

```c
tos = tos << 2
```

Forth :

```forth
: 4* ( n -- n*4 )   2* 2* ;
```

### `4/` `( n -- n/4 )`

```c
tos = tos >> 2
```

Forth :

```forth
: 4/ ( n -- n/4 )   2/ 2/ ;
```

## Mémoire et cellules

### `+!` `( n a -- )`

```c
*((cell_t *) tos) += *sp--;
DROP
```

Forth :

```forth
: +! ( n a -- )   swap over @ + swap ! ;
```

### `cell+` `( a -- a' )`

```c
tos += sizeof(cell_t)
```

Forth :

```forth
: cell+ ( a -- a' )   cell + ;
```

### `cells` `( n -- bytes )`

```c
tos *= sizeof(cell_t)
```

Forth :

```forth
: cells ( n -- bytes )   cell * ;
```

### `cell/` `( bytes -- n )`

```c
CELLSLASH_FUNC
```

Forth :

```forth
: cell/ ( bytes -- n )   cell / ;
```

## Paires

### `2drop` `( a b -- )`

```c
NIP;
DROP
```

Forth :

```forth
: 2drop ( a b -- )   drop drop ;
```

### `2dup` `( a b -- a b a b )`

```c
DUP;
tos = sp[-1];
DUP;
tos = sp[-1]
```

Forth :

```forth
: 2dup ( a b -- a b a b )   over over ;
```

### `3dup` `( a b c -- a b c a b c )`

```c
sp += 3;
sp[-2] = tos;
sp[-1] = sp[-4];
*sp = sp[-3]
```

Forth :

```forth
: 3dup ( a b c -- a b c a b c )   >r 2dup r@ -rot r> ;
```

### `2@` `( a -- x1 x2 )`

```c
DUP;
*sp = ((cell_t *) tos)[1];
tos = *(cell_t *) tos
```

Forth :

```forth
: 2@ ( a -- x1 x2 )   dup cell+ @ swap @ ;
```

### `2!` `( x1 x2 a -- )`

```c
*(cell_t *) tos = *sp;
((cell_t *) tos)[1] = sp[-1];
sp -= 2;
DROP
```

Forth :

```forth
: 2! ( x1 x2 a -- )   swap over ! cell+ ! ;
```

## Blocs de mémoire

### `cmove` `( from to n -- )`

```c
cmove_up((void *) *sp, (void *) sp[-1], tos);
sp -= 2;
DROP
```

Forth :

```forth
: cmove ( from to n -- )   0 max 0 ?do over i + c@ over i + c! loop 2drop ;
```

### `cmove>` `( from to n -- )`

```c
cmove_down((void *) *sp, (void *) sp[-1], tos);
sp -= 2;
DROP
```

Forth :

```forth
: cmove> ( from to n -- )   begin dup 0 > while 1- >r over r@ + c@ over r@ + c! r> repeat drop 2drop ;
```

### `fill` `( a n ch -- )`

```c
memset((void *) sp[-1], tos, *sp);
sp -= 2;
DROP
```

Forth :

```forth
: fill ( a n ch -- )   swap 0 max 0 ?do 2dup swap i + c! loop 2drop ;
```

### `erase` `( a n -- )`

```c
memset((void *) *sp, 0, tos);
NIP;
DROP
```

Forth :

```forth
: erase ( a n -- )   0 fill ;
```

### `blank` `( a n -- )`

```c
memset((void *) *sp, ' ', tos);
NIP;
DROP
```

Forth :

```forth
: blank ( a n -- )   bl fill ;
```

## Minimum, maximum, valeur absolue

### `min` `( a b -- n )`

```c
tos = tos < *sp ? tos : *sp;
NIP
```

Forth :

```forth
: min ( a b -- n )   2dup < if drop else nip then ;
```

### `max` `( a b -- n )`

```c
tos = tos > *sp ? tos : *sp;
NIP
```

Forth :

```forth
: max ( a b -- n )   2dup < if nip else drop then ;
```

### `abs` `( n -- +n )`

```c
tos = tos < 0 ? -tos : tos
```

Forth :

```forth
: abs ( n -- +n )   dup 0< if negate then ;
```

## Le compilateur

### `here` `( -- a )`

```c
DUP;
tos = (cell_t) g_sys->heap
```

Forth :

```forth
: here ( -- a )   'heap @ ;
```

### `allot` `( n -- )`

```c
g_sys->heap = (cell_t *) (tos + (cell_t) g_sys->heap);
DROP
```

Forth :

```forth
: allot ( n -- )   'heap +! ;
```

### `,` `( n -- )`

```c
COMMA(tos);
DROP
```

Forth :

```forth
: , ( n -- )   here ! cell allot ;
```

### `c,` `( ch -- )`

```c
CCOMMA(tos);
DROP
```

Forth :

```forth
: c, ( ch -- )   here c! 1 allot ;
```

## La zone système

### `'heap` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->heap
```

Forth :

```forth
: 'heap ( -- a )   'sys ;
```

### `current` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->current
```

Forth :

```forth
: current ( -- a )   'sys cell+ ;
```

### `'context` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->context
```

Forth :

```forth
: 'context ( -- a )   'sys 2 cells + ;
```

### `'latestxt` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->latestxt
```

Forth :

```forth
: 'latestxt ( -- a )   'sys 3 cells + ;
```

### `'notfound` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->notfound
```

Forth :

```forth
: 'notfound ( -- a )   'sys 4 cells + ;
```

### `'heap-start` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->heap_start
```

Forth :

```forth
: 'heap-start ( -- a )   'sys 5 cells + ;
```

### `'heap-size` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->heap_size
```

Forth :

```forth
: 'heap-size ( -- a )   'sys 6 cells + ;
```

### `'stack-cells` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->stack_cells
```

Forth :

```forth
: 'stack-cells ( -- a )   'sys 7 cells + ;
```

### `'boot` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->boot
```

Forth :

```forth
: 'boot ( -- a )   'sys 8 cells + ;
```

### `'boot-size` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->boot_size
```

Forth :

```forth
: 'boot-size ( -- a )   'sys 9 cells + ;
```

### `'tib` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->tib
```

Forth :

```forth
: 'tib ( -- a )   'sys 10 cells + ;
```

### `#tib` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->ntib
```

Forth :

```forth
: #tib ( -- a )   'sys 11 cells + ;
```

### `>in` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->tin
```

Forth :

```forth
: >in ( -- a )   'sys 12 cells + ;
```

### `state` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->state
```

Forth :

```forth
: state ( -- a )   'sys 13 cells + ;
```

### `base` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->base
```

Forth :

```forth
: base ( -- a )   'sys 14 cells + ;
```

### `'argc` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->argc
```

Forth :

```forth
: 'argc ( -- a )   'sys 15 cells + ;
```

### `'argv` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->argv
```

Forth :

```forth
: 'argv ( -- a )   'sys 16 cells + ;
```

### `'runner` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->runner
```

Forth :

```forth
: 'runner ( -- a )   'sys 17 cells + ;
```

### `'throw-handler` `( -- a )`

```c
DUP;
tos = (cell_t) &g_sys->throw_handler
```

Forth :

```forth
: 'throw-handler ( -- a )   'sys 18 cells + ;
```

## Le vocabulaire et le dernier mot

### `context` `( -- a )`

```c
DUP;
tos = (cell_t) (g_sys->context + 1)
```

Forth :

```forth
: context ( -- a )   'context @ cell+ ;
```

### `latestxt` `( -- xt )`

```c
DUP;
tos = (cell_t) g_sys->latestxt
```

Forth :

```forth
: latestxt ( -- xt )   'latestxt @ ;
```

## État de compilation

### `[` `( -- )`

```c
g_sys->state = 0
```

Forth :

```forth
: [ ( -- )   0 state ! ; immediate
```

### `]` `( -- )`

```c
g_sys->state = -1
```

Forth :

```forth
: ] ( -- )   -1 state ! ; immediate
```

### `literal` `( n -- )`

```c
COMMA(g_sys->DOLIT_XT);
COMMA(tos);
DROP
```

Forth :

```forth
: literal ( n -- )   aliteral ; immediate
```

## Les en-têtes des mots

### `>flags` `( xt -- flags )`

```c
tos = *TOFLAGS(tos)
```

Forth :

```forth
: >flags ( xt -- flags ) >flags& c@ ;
```

### `>flags&` `( xt -- a )`

```c
tos = (cell_t) TOFLAGS(tos)
```

Forth :

```forth
: >flags& ( xt -- a ) cell - ;
```

### `>params` `( xt -- n )`

```c
tos = *TOPARAMS(tos)
```

Forth :

```forth
: >params ( xt -- n ) >flags& 2 + sw@ $ffff and ;
```

### `>size` `( xt -- n )`

```c
tos = TOSIZE(tos)
```

Forth :

```forth
: >size ( xt -- n ) dup >params cells swap >name-length aligned + 3 cells + ;
```

### `>link&` `( xt -- a )`

```c
tos = (cell_t) TOLINK(tos)
```

Forth :

```forth
: >link& ( xt -- a ) 2 cells - ;
```

### `>link` `( xt -- a )`

```c
tos = *TOLINK(tos)
```

Forth :

```forth
: >link ( xt -- a ) >link& @ ;
```

### `>name` `( xt -- a n )`

```c
DUP;
*sp = (cell_t) TONAME(tos);
tos = *TONAMELEN(tos)
```

Forth :

```forth
: >name ( xt -- a n )
  dup >flags 8 and if
    dup >link swap >name-length
  else
    dup >name-length swap >link& over aligned - swap
  then
;
```

## Alignement et remplissage 32 bits

### `aligned` `( a -- a )`

```c
tos = CELL_ALIGNED(tos)
```

Forth :

```forth
: aligned ( a -- a ) cell 1 - dup >r + r> invert and ;
```

### `align`

```c
g_sys->heap = (cell_t *) CELL_ALIGNED(g_sys->heap)
```

Forth :

```forth
: align   here aligned here - allot ;
```

### `fill32` `( a n v )`

```c
cell_t c = tos;
DROP;
cell_t n = tos;
DROP;
uint32_t *a = (uint32_t *) tos;
DROP;
for (;n;--n) *a++ = c
```

Forth :

```forth
: fill32 ( a n v ) swap >r swap r> 0 ?do 2dup l! 4 + loop 2drop ;   \ 4 bytes each: l!, not !
```

## DO et les boucles

### `(DO)` `( n n -- .. )`

```c
*++rp = *sp--;
*++rp = tos;
DROP
```

Forth :

```forth
: DO ( n n -- .. ) swap r> -rot >r >r >r ;
```

### `(?DO)` `( n n -- n n f .. )`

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

Forth :

```forth
: ?DO ( n n -- n n f .. )
   2dup = if 2drop r> @ >r else swap r> cell+ -rot >r >r >r then ;
```

### `(LOOP)`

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

Forth :

```forth
: LOOP   r> r> 1 + r@ over = if drop rdrop cell+ >r else >r @ >r then ;   \ a step of 1: until index = limit
```

### `(+LOOP)` `( n -- )`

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

Forth :

```forth
: +LOOP ( n -- ) r> swap r> 2dup r@ - 1 cells 8 * 1- 1 swap lshift + 2dup + rot over xor -rot xor and 0<
                 if 2drop rdrop cell+ >r else + >r @ >r then ;
```

## Flottants : pile et mémoire

### `DOFLIT`

```c
*++fp = *(flt_t *) ip;
++ip
```

### `FP@`

```c
DUP;
tos = (cell_t) fp
```

### `FP!`

```c
fp = (flt_t *) tos;
DROP
```

### `F@`

```c
*++fp = *(flt_t *) tos;
DROP
```

### `F!`

```c
*(flt_t *) tos = *fp--;
DROP
```

### `SF@`

```c
*++fp = *(float *) tos;
DROP
```

### `SF!`

```c
*(float *) tos = *fp--;
DROP
```

### `FDUP`

```c
fp[1] = *fp;
++fp
```

### `FNIP` `( F: a b -- b )`

```c
fp[-1] = *fp;
--fp
```

Forth :

```forth
: FNIP ( F: a b -- b )   fswap fdrop ;
```

### `FDROP`

```c
--fp
```

### `FOVER`

```c
fp[1] = fp[-1];
++fp
```

### `FSWAP`

```c
ft = fp[-1];
fp[-1] = *fp;
*fp = ft
```

### `FROT`

```c
ft = fp[-2];
fp[-2] = fp[-1];
fp[-1] = *fp;
*fp = ft
```

## Flottants : comparaisons et calcul

### `FNEGATE`

```c
*fp = -*fp
```

### `F0<`

```c
DUP;
tos = *fp < 0.0f ? -1 : 0;
--fp
```

### `F0=`

```c
DUP;
tos = *fp == 0.0f ? -1 : 0;
--fp
```

### `F=`

```c
DUP;
tos = fp[-1] == fp[0] ? -1 : 0;
fp -= 2
```

### `F<`

```c
DUP;
tos = fp[-1] < fp[0] ? -1 : 0;
fp -= 2
```

### `F>` `( F: a b -- )`

```c
DUP;
tos = fp[-1] > fp[0] ? -1 : 0;
fp -= 2
```

Forth :

```forth
: F> ( F: a b -- ) ( -- f )   fswap f< ;
```

### `F<>` `( F: a b -- )`

```c
DUP;
tos = fp[-1] != fp[0] ? -1 : 0;
fp -= 2
```

Forth :

```forth
: F<> ( F: a b -- ) ( -- f )   f= 0= ;
```

### `F<=` `( F: a b -- )`

```c
DUP;
tos = fp[-1] <= fp[0] ? -1 : 0;
fp -= 2
```

Forth :

```forth
: F<= ( F: a b -- ) ( -- f )   f> 0= ;
```

### `F>=` `( F: a b -- )`

```c
DUP;
tos = fp[-1] >= fp[0] ? -1 : 0;
fp -= 2
```

Forth :

```forth
: F>= ( F: a b -- ) ( -- f )   f< 0= ;
```

### `F+`

```c
fp[-1] = fp[-1] + *fp;
--fp
```

### `F-` `( F: a b -- a-b )`

```c
fp[-1] = fp[-1] - *fp;
--fp
```

Forth :

```forth
: F- ( F: a b -- a-b )   fnegate f+ ;
```

### `F*`

```c
fp[-1] = fp[-1] * *fp;
--fp
```

### `F/`

```c
fp[-1] = fp[-1] / *fp;
--fp
```

### `1/F` `( F: a -- 1/a )`

```c
*fp = 1.0f / *fp
```

Forth :

```forth
: 1/F ( F: a -- 1/a )   1e fswap f/ ;
```

### `S>F`

```c
*++fp = (flt_t) tos;
DROP
```

### `F>S`

```c
DUP;
tos = (cell_t) *fp--
```

### `S>FLOAT?`

```c
++fp;
tos = fconvert((const char *) *sp, tos, fp)|0;
if (!tos) --fp;
--sp
```

## Flottants : tailles

### `SFLOAT`

```c
DUP;
tos = sizeof(float)
```

### `SFLOATS` `( n -- bytes )`

```c
tos *= sizeof(float)
```

Forth :

```forth
: SFLOATS ( n -- bytes )   sfloat * ;
```

### `SFLOAT+` `( a -- a' )`

```c
tos += sizeof(float)
```

Forth :

```forth
: SFLOAT+ ( a -- a' )   sfloat + ;
```

## Flottants : fonctions

### `PI` `( F: -- pi )`

```c
*++fp = (flt_t) 3.14159265358979323846
```

Forth :

```forth
: PI ( F: -- pi )   3.14159265359e ;
```

### `FSIN`

```c
*fp = sin(+*fp)
```

### `FCOS`

```c
*fp = cos(+*fp)
```

### `FSINCOS`

```c
fp[1] = cos(+*fp);
*fp = sin(+*fp);
++fp
```

### `FATAN2`

```c
fp[-1] = atan2(+fp[-1], +*fp);
--fp
```

### `F**`

```c
fp[-1] = pow(+fp[-1], +*fp);
--fp
```

### `FLOOR`

```c
*fp = floor(+*fp)
```

### `FEXP`

```c
*fp = exp(+*fp)
```

### `FLN`

```c
*fp = log(+*fp)
```

### `FABS`

```c
*fp = fabs(+*fp)
```

### `FMIN`

```c
fp[-1] = fmin(+fp[-1], +*fp);
--fp
```

### `FMAX`

```c
fp[-1] = fmax(+fp[-1], +*fp);
--fp
```

### `FSQRT` `( F: r -- sqrt )`

```c
*fp = sqrt(+*fp)
```

Forth :

```forth
: FSQRT ( F: r -- sqrt )   \ Newton, 20 steps
   1e 20 0 do fover fover f/ f+ 0.5e f* loop fnip ;
```

## Flottants : tableaux

### `VFILL` `( a n F: r -- )`

```c
FARRAY(0);
--fp
```

Forth :

```forth
: VFILL ( a n F: r -- )   0 ?do fdup dup i sfloats + sf! loop drop fdrop ;
```

### `V+` `( a b c n -- )`

```c
FARRAY(1)
```

Forth :

```forth
: V+ ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f+ dup i sfloats + sf! loop drop 2drop ;
```

### `V-` `( a b c n -- )`

```c
FARRAY(2)
```

Forth :

```forth
: V- ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f- dup i sfloats + sf! loop drop 2drop ;
```

### `V*` `( a b c n -- )`

```c
FARRAY(3)
```

Forth :

```forth
: V* ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f* dup i sfloats + sf! loop drop 2drop ;
```

### `V/` `( a b c n -- )`

```c
FARRAY(4)
```

Forth :

```forth
: V/ ( a b c n -- )   0 ?do 2 pick i sfloats + sf@ over i sfloats + sf@ f/ dup i sfloats + sf! loop drop 2drop ;
```

### `VSCALE` `( a c n F: m k -- )`

```c
FARRAY(5);
fp -= 2
```

Forth :

```forth
: VSCALE ( a c n F: m k -- )   \ c = a m + k
   0 ?do over i sfloats + sf@ frot fdup frot f* frot fswap fover f+ dup i sfloats + sf! loop 2drop fdrop fdrop ;
```

### `VAXPY` `( a b c n F: r -- )`

```c
FARRAY(6);
--fp
```

Forth :

```forth
: VAXPY ( a b c n F: r -- )   \ c = a + r b
   0 ?do over i sfloats + sf@ fover f* 2 pick i sfloats + sf@ f+ dup i sfloats + sf! loop drop 2drop fdrop ;
```

### `VSQRT` `( a c n -- )`

```c
FARRAY(7)
```

Forth :

```forth
: VSQRT ( a c n -- )   0 ?do over i sfloats + sf@ fsqrt dup i sfloats + sf! loop 2drop ;
```

### `VCLAMP` `( a c n F: lo hi -- )`

```c
FARRAY(8);
fp -= 2
```

Forth :

```forth
: VCLAMP ( a c n F: lo hi -- )
   0 ?do over i sfloats + sf@ frot fswap fover fmax frot fswap fover fmin dup i sfloats + sf! loop 2drop fdrop fdrop ;
```

### `VDOT` `( a b n -- F: r )`

```c
++fp;
FARRAY(9)
```

Forth :

```forth
: VDOT ( a b n -- F: r )   0e 0 ?do over i sfloats + sf@ dup i sfloats + sf@ f* f+ loop 2drop ;
```

### `VGATHER` `( src idx dst n -- )`

```c
FARRAY(10)
```

Forth :

```forth
: VGATHER ( src idx dst n -- )   \ dst[i] = src[idx[i]], idx: cells
   0 ?do 2 pick 2 pick i cells + @ sfloats + sf@ dup i sfloats + sf! loop drop 2drop ;
```

### `VSCATTER+` `( src idx dst n -- )`

```c
FARRAY(11)
```

Forth :

```forth
: VSCATTER+ ( src idx dst n -- )   \ dst[idx[i]] += src[i]
   0 ?do 2 pick i sfloats + sf@ dup 2 pick i cells + @ sfloats + dup sf@ f+ sf! loop drop 2drop ;
```


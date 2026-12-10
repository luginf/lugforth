# eForth en Go et en Rust: points forts, points faibles, ce qu'on peut en retirer

*Note en français seulement.*

Notes du 2026-12-01, prises en lisant les sources (sans les compiler)
de [github.com/ForthHub/eForth](https://github.com/ForthHub/eForth)
(copie de `fdamador/eForth`, dernier commit le 2021-11-13) et en
cherchant les eForth écrits en Rust.

## ForthHub/eForth: ceForth 23 en Go

Le ceForth v23 du Dr C. H. Ting (2017) porté en Go par fdamador:
`vmbasic/vmbasic.go` (environ 720 lignes, la machine virtuelle de 67
codes d'octets), `rom/rom.go` (l'image mémoire `Data[4096]`, 4096
nombres hexadécimaux) et `main.go`. Licence GPL-3.

### Points forts

- Court et lisible pour la machine virtuelle: un tableau de fonctions
  indexé par code d'octet, les piles en tableaux de 256 cellules.
- Une mesure: d'après son README, Go est 10 à 15 % plus rapide que le C
  de ceForth, 30 % avec du code mis en ligne à la main.
- `bye` écrit l'image mémoire modifiée dans un fichier, réutilisable
  comme nouvelle ROM.

### Points faibles

- **Abandonné**: l'auteur le dit (« stale and won't have further
  updates »).
- **Noyau opaque**: l'image a été produite par un métacompilateur en
  F#, et son source Forth n'est pas dans le dépôt. L'auteur lui-même la
  trouve difficile à comprendre. Notre boot, lui, est en Forth lisible
  (`common/*.fs`), compilé au démarrage.
- **Minimal**: 32 bits, base 16 par défaut, pas de fichiers, de
  flottants, de vocabulaires ni d'appel à des bibliothèques C. On est
  loin de Forth 2012.
- **GPL-3**: on ne peut pas en copier de code dans Lugforth (Apache
  2.0).
- La mesure de vitesse compare Go à un C qui fait un `switch`; notre
  noyau saute directement d'une primitive à l'autre (`goto *`, les
  « computed gotos » de GCC), ce que Go n'a pas.

## En Rust

La recherche sur GitHub (« eforth », langage Rust) donne surtout
`howerj/rust-embed-forth` (2020): une petite machine eForth et son
image précompilée, sur le même modèle et avec les mêmes limites que
ci-dessus. `howerj/subleq-rust` fait tourner une image eForth sur une
machine SUBLEQ (une seule instruction): une curiosité.

## Porter Lugforth en Go ou en Rust?

Pas maintenant. Le boot Forth resterait tel quel, mais il faudrait:

- réécrire les primitives des trois niveaux d'opcodes
  (`common/tier*_opcodes.h`, environ 250), les flottants et les
  appels C;
- remplacer les `goto *` par un `switch` en Go (plus lent), ou par des
  pointeurs de fonctions en Rust;
- refaire tout ce qui passe par `sysfunc` et `dlsym` (posix, SDL2, son,
  `ui`, sockets, les fils de `threads`): cgo en Go, une FFI en Rust.

Ce qu'un tel portage apporterait (WebAssembly, binaire portable) existe
déjà: `ninja web` et `ninja posix-static`.

## Ce qu'on en retire

- Rien dans le code.
- Une idée déjà connue: écrire l'image du dictionnaire dans un fichier
  pour la recharger (nous avons `save` et `restore`).
- Chez ForthHub, les archives historiques valent mieux pour des
  leçons ou des notes: `F83`, `cmFORTH`, `FIG-Forth`, `Atlast`.

## Mesures du 2026-12-10: C, assembleur, Rust, Go

Question: des cœurs alternatifs (Rust, assembleur x86-64, Go) à côté
du C, pour comparer les vitesses. PC x86-64, g++ 14.2, clang 18.1,
rustc 1.99, go 1.22, meilleur temps de 3 à 5 essais, démarrage compris.

### Le cœur actuel dépend surtout du compilateur

Le même source (`ports/posix/main.c`), en `-O2`:

| programme | g++ (build actuel) | clang++ | gforth-itc | gforth-fast |
|---|---|---|---|---|
| fib(32) récursif | 285 ms | 145 ms | 123 ms | 51 ms |
| boucle `i + i xor`, 300 M tours | 3936 ms | 1518 ms | 1953 ms | 788 ms |
| crible, 600 passes | 1202 ms | 450 ms | 684 ms | 199 ms |
| QARANTA, un coup au niveau 5 | 2227 ms | 905 ms | | |

Le binaire clang passe `common/all_tests.fs`, les tests de `ed` et de
`writhdeck`, et les 12 jeux Forth 2012. Avec les drapeaux du build
(`-Wall -Werror` compris) plus `-x c++ -Wno-missing-braces
-Wno-deprecated-register`, ceux que `configure.py` ajoute déjà pour
clang, il compile et garde le gain. Avec g++, les primitives finissent
en rangeant `ip` sur la pile et en relisant une valeur par un registre
SSE (`objdump -d`: ce motif apparaît 444 fois avant les 257 sauts, 0
fois avec clang). `-O3` n'y change rien, `-fno-tree-vectorize
-fno-gcse` gagne 5 % environ.

### Prototypes: le seul aiguillage

La boucle `i + i xor` écrite en petite machine à 7 instructions, une
fois par langage. Cela ne mesure que l'aiguillage et les piles, pas un
Forth.

| prototype | temps |
|---|---|
| assembleur x86-64, registres fixes | 1472 ms |
| C, `goto *`, clang | 1484 ms |
| C, `goto *`, gcc | 1490 ms |
| Rust, `match` | 2888 ms |
| Go, `switch` | 3729 ms |

Sur ce petit programme gcc fait aussi bien que clang: le défaut vient
sans doute de la taille de `forth_run` (environ 240 primitives dans une
fonction). Le Lugforth complet compilé par clang est proche du
prototype en assembleur (programmes pas identiques). La version Rust
`match` aiguille par index, celle en C saute directement; voir plus bas
pour `become`.

### Conclusion

- **Assembleur**: rien à gagner avec le même modèle de code enfilé, et
  un cœur par processeur à entretenir.
- **Rust stable, Go**: plus lents à l'aiguillage, et tout est à réécrire
  (environ 240 primitives, `core.h`, les appels C, les fautes
  matérielles changées en `throw`).
- **Un seul binaire**: ce n'est pas un argument pour Go ici. Le C le
  donne déjà (`posix-static`, `posix-static-sdl`, `lugforth-full`);
  Go demanderait cgo pour SDL2, `ui` et `dlsym`.
- **À faire d'abord**: compiler avec clang, ou obtenir de g++ le même
  code. La release Linux appelle g++ elle-même (`release.yml`), celle
  de macOS clang++. À vérifier avant: `lugforth-mini`, les builds
  statiques, arm64, Windows MinGW (gcc aussi, non mesuré).
- **Fait le même jour** (version 2026.12.10.5): `configure.py` et la
  release Linux compilent avec clang. Les builds statiques (musl-gcc)
  gardent le cœur lent; arm64 n'a pas été mesuré.
- Pour rejoindre gforth-fast, il faudrait changer de modèle
  (super-instructions ou code natif), quel que soit le langage.

## Un cœur Rust: étude (2026-12-10)

Pour le plaisir de comparer: un second cœur à côté du C, le même boot
Forth (`common/*.fs`, `ports/posix/*.fs`).

**SDL2: oui, sans rien changer en Forth.** Le Forth charge les
bibliothèques lui-même: `dlsym`, puis `CALL0` à `CALL15`
(`common/calls.h`), des arguments entiers seulement. En Rust c'est un
`transmute` vers `extern "C" fn(isize, ...)`. Essayé en 25 lignes
(`rustc` seul, sans caisse): `SDL_Init` et `SDL_CreateWindow`, pilote
vidéo factice. Il en va de même pour `ui` (IUP), les sockets, OpenGL.

**Aiguillage**, la même boucle qu'au-dessus:

| variante | temps |
|---|---|
| C, `goto *` | 1483 ms |
| Rust stable, `match` | 2889 ms |
| Rust stable, pointeurs de fonctions | 5552 ms |
| Rust nightly, `become` | 1488 ms |

Rust stable n'a ni `goto *` ni appel terminal garanti. Avec `become`
(`#![feature(explicit_tail_calls)]`, rustc 1.102 nightly du
2026-12-09), chaque primitive est une fonction qui saute à la suivante,
`ip`, les deux piles et le sommet en arguments, donc en registres: au
niveau du C (1500 ms au même essai). La fonctionnalité est annoncée
incomplète, et le cœur ne se compilerait qu'avec nightly. Le nightly
est dans `/media/eric/sauvegardes/claude-tools/rustup-nightly`
(`RUSTUP_HOME=... rustup run nightly rustc`).

**Fait le même jour** (version 2026.12.10.6): `ports/rust`, environ
1500 lignes, voir `PORTS_fr.md`. Le Lugforth complet, meilleur temps de
3 essais:

| programme | C (clang) | Rust (`become`) |
|---|---|---|
| fib(32) | 135 ms | 139 ms |
| boucle, 300 M tours | 1404 ms | 1404 ms |
| crible | 427 ms | 467 ms |
| QARANTA, un coup au niveau 5 | 853 ms | 864 ms |

## Plus rapide que le C? (2026-12-10)

C, assembleur et Rust `become` arrivent au même temps: chaque primitive
finit par un saut indirect, et le langage n'y change rien. gforth-fast,
le même jour, avec et sans ses optimisations:

| programme | tel quel | `--ss-number=0` | et `--no-dynamic` |
|---|---|---|---|
| fib(32) | 44 ms | 37 ms | 75 ms |
| boucle, 300 M tours | 721 ms | 714 ms | 1360 ms |
| crible | 178 ms | 173 ms | 292 ms |

Sans code natif (`--no-dynamic`), gforth-fast retombe vers notre
niveau. Mais recopier les primitives sans le saut ne suffit pas à
l'expliquer (voir plus bas): sur la boucle, c'est le cache de pile qui
compte. Avec `--ss-states=1` (sans cache), elle passe à 1386 ms, le
niveau de Lugforth; fib ne bouge pas (43 ms) et son avance a d'autres
causes, dont les mises à jour de `ip` évitées (`--opt-ip-updates=0`:
58 ms; boucle 1009 ms). `--no-super` boucle sans fin sur ce programme,
non examiné.

## x86 ou x86-64? (2026-12-10)

Un port « en x86 » (32 bits) irait-il plus vite? Non. La boucle de
300 M tours:

| essai | 32 bits | 64 bits |
|---|---|---|
| prototype assembleur enfilé | 1405 ms | 1372 ms |
| noyau C complet (clang), boucle | 1422 ms | 1404 ms |
| noyau C complet, fib(32) | 128 ms | 134 ms |
| noyau C complet, crible | 424 ms | 419 ms |

Le C en 32 bits (`-m32 -lm`; ici sans `g++-multilib`, avec en plus
`-isystem` vers les en-têtes C++ 64 bits) passe 318 des 320 tests: les
deux autres (`ctl-allot-kept`, `d.`) attendent des cellules de 64 bits.
g++ y est aussi lent qu'en 64 bits (boucle: 3434 ms). Le x86-64 a huit
registres de plus: c'est lui qu'il faut choisir.

Ce qui compte est le code produit (prototypes x86-64 de la boucle; les
deux derniers simplifient aussi la boucle externe):

| code | temps |
|---|---|
| prototype enfilé (comme aujourd'hui) | 1372 ms |
| natif naïf: primitives mises bout à bout, pile en mémoire | 1415 ms |
| natif, `i +` replié en une instruction | 721 ms |
| natif, indices et sommet en registres | 192 ms |

Supprimer les sauts ne suffit pas: les allers-retours en mémoire
coûtent. Il faut un compilateur qui replie les opérations sur la pile et
garde des valeurs en registres. Ce ne serait pas un nouveau cœur: un
compilateur mot par mot posé sur le noyau C (le tas est exécutable, et
un mot `code` est déjà appelé par `CALLCODE`;
`examples/system/code_x64.fs` en écrit un octet par octet, non essayé
ici).

# Performances : où part le temps, ce qu'on pourrait faire

Mesuré le 2026-12-11 sur un PC x86-64 sous Linux, avec clang sauf
mention, charge inférieure à 3. Ce sont des ordres de grandeur : une
seule machine, de petits programmes.

## Ce qui est en C

| lugforth, normal et mini | mots en C |
|---|---:|
| arithmétique, logique, piles, mémoire (tier 0) | 64 |
| la suite, chaînes, dictionnaire (tier 1) | 76 |
| en-têtes des mots, `DO` et les boucles (tier 2) | 14 |
| flottants | 56 |
| appels de fonctions C | 17 |
| hôte et système (`dlsym`, `errno`...) | 7 |
| **total** | **234** |

Les autres mots sont en Forth. Les primitives et leurs versions Forth
sont listées dans [PRIMITIVES_fr.md](../PRIMITIVES_fr.md).

| mode | mots en C |
|---|---|
| `lugforth`, `lugforth-mini`, statique | 234 |
| `lib-needs didactic` puis `primitives-forth` | 234, dont 108 redéfinis en Forth pour ce qui est compilé ensuite |
| `ports/tiny`, `lugforth-tiny` | 10 : `exit @ ! sp@ rp@ 0= + nand`, `key emit` |
| `lugforth-tiny9` | 11 : les mêmes et `LOOP` |

Les 126 qui restent en C avec `primitives-forth` : 98 n'ont pas de
version Forth (`dup swap over drop`, `@ !` et leurs tailles, `+ and or
xor`, les décalages, les pointeurs de pile, sauts et littéraux,
l'analyseur, `:` et `create`, la plupart des flottants), 24 tiennent au
système (appels C, `dlsym`, `errno`, constantes de l'hôte), et 4,
`(do) (?do) (loop) (+loop)`, en ont une que seule la version web
exécute.

## Les mêmes programmes dans chaque mode

Millisecondes pour un travail fixe, démarrage du programme déduit :

| programme | travail |
|---|---|
| boucle | 100 millions de tours de `do i + loop` |
| fib | 1,66 million d'appels (`fib` récursif de 29) |
| calcul | 1 million de tours de `i x ! x @ 7 * 3 /` et un `c!` |
| crible | 100 cribles des nombres sous 8192 |

| mode | boucle | fib | calcul | crible |
|---|---:|---:|---:|---:|
| C, `gcc -O2` | 36 | 2,2 | 0,35 | 3,1 |
| JavaScript, Node 22 | 69 | 9 | 2,5 | 3,7 |
| `lugforth` | 283 | 20 | 17 | 23 |
| `lugforth-mini` | 285 | 20 | 18 | 23 |
| noyau Rust (`ninja rust`) | 287 | 23 | 16 | 25 |
| statique musl (gcc) | 332 | 24 | 24 | 26 |
| construction g++ | 337 | 26 | 25 | 25 |
| didactique | 292 | 60 | 85 | 32 |
| version web, Chrome | 18750 | 279 | 352 | 963 |
| `lugforth-tiny9` | 28000 | 17300 | 1700000 | 681000 |
| `lugforth-tiny` | 792000 | 17600 | 1760000 | 701000 |

La même chose en multiples de `lugforth` :

| mode | boucle | fib | calcul | crible |
|---|---:|---:|---:|---:|
| C | 0,13 | 0,11 | 0,02 | 0,13 |
| JavaScript | 0,24 | 0,45 | 0,15 | 0,16 |
| didactique | 1 | 3 | 5 | 1,4 |
| version web | 66 | 14 | 20 | 42 |
| `lugforth-tiny9` | 100 | 860 | 99000 | 30000 |
| `lugforth-tiny` | 2800 | 870 | 102000 | 31000 |

* Les chiffres de `tiny` sont extrapolés de mesures plus courtes (le
  travail entier prendrait une demi-heure). Le démarrage de `tiny`
  prend 1,8 s (lecture de `core.fs`), celui de `lugforth` 0,06 s.
* Didactique : `DO` et les boucles restent en C, `+` aussi : seuls les
  programmes qui utilisent des mots redéfinis (`*`, `/`...)
  ralentissent.
* Les versions C et JavaScript sont les mêmes algorithmes écrits à la
  main ; leurs compilateurs peuvent les simplifier (une division par
  une constante).

## Un programme plus gros : la recherche de QARANTA

`examples/games/qaranta`, profondeur 4 depuis la position de départ,
48870 nœuds, même coup et même score partout :

| moteur | temps |
|---|---:|
| porté à la main en JavaScript, Chrome | 73 ms |
| `lugforth` | 905 ms |
| version web, Chrome | 12300 ms |

Le portage JavaScript n'était qu'une mesure, il n'est pas dans le
dépôt.

## Les variables locales

Depuis 2026-12-22.14 `local@ local! local+!` sont des primitives C
(avant : les chiffres de la deuxième colonne).

| `lugforth` natif | temps |
|---|---:|
| `fib` de 32 | 78 ms (84 maintenant) |
| le même avec une locale | 168 ms, maintenant 110 ms |
| 100 millions de `v @ +` (variable) ou `w +` (value) | environ 300 ms |
| 100 millions de `s a + to s` (locales) | 1524 ms, maintenant 661 ms |
| 60 millions de lectures d'une locale (`a b + +`), hors boucle | 244 ms, maintenant 35 ms |

`local@`, `local!` et `local+!` (`common/primitives.h`, 3 entrées, et
aussi `ports/rust/prims.rs`) ajoutent le décalage à `rp` ; c'étaient des
mots Forth (`rp@ + @`) appelés par un mot « deux-points » à chaque
emploi d'un nom. Le décalage compilé par `do-local` est plus grand d'une
cellule, car une primitive ne pose pas d'adresse de retour. Le lecteur
SID (`examples/music/sid`, beaucoup de locales) passe de 3,8 s à 2,5 s
pour 10 s de musique (gforth : 2,2 s), avec le même WAV.

## Mots sur des tableaux de flottants

Ajoutés le 2026-12-19 pour le tissu de `examples/graphics/cloth.fs` : 12
mots qui parcourent des tableaux entiers de flottants, `vfill v+ v- v*
v/ vscale vaxpy vsqrt vclamp vdot vgather vscatter+`, à la manière de
NumPy. En C, une fonction `farray()` de `common/core.h` contient les
boucles ; le web a sa jumelle `Farray` en JavaScript
(`ports/web/web.template.js`), que `fuse_web.js` appelle à la place de
`FARRAY(k)`. Chacun a aussi sa version Forth (`lib/didactic.fs`),
comparée au C par `common/primitives_tests.fs`. Pas dans le noyau
Rust : `cloth.fs` calcule alors un ressort à la fois en Forth.

Une image du tissu (1/60 s), un ressort à la fois en Forth contre des
tableaux entiers d'un coup, mêmes résultats (`cloth_tests.fs`) :

| masses | ressorts | Forth | tableaux | web, Forth | web, tableaux |
|---|---:|---:|---:|---:|---:|
| 20 x 20 | 2202 | 18 ms | 1 ms | environ 150 ms | |
| 40 x 40 | 9202 | 100 ms | 9 ms | 550 à 650 ms | 30 à 43 ms |
| 64 x 64 | 23938 | | 22 ms | | |
| 100 x 100 | 59002 | | 68 ms | | |

Environ 10 fois plus rapide en natif, 15 sur le web (Chromium sans
écran) : les tableaux sont parcourus plusieurs fois (une quarantaine de
passes par pas) mais chaque passe est une boucle en C, pas un mot Forth
par valeur.

## Pourquoi

* Le `lugforth` natif est du code enfilé indirect : chaque mot est lu
  puis on saute dessus. Sur ces programmes, 7 à 50 fois plus lent que le C.
* Le compilateur C compte : avec `setjmp` dans l'interpréteur interne,
  gcc était 2 à 3 fois plus lent que clang jusqu'au 2026-12-11 (voir
  [PITFALLS_fr.md](PITFALLS_fr.md)).
* La version web est cet interpréteur écrit en JavaScript : le
  navigateur compile l'interpréteur, pas les mots Forth, qui ne sont
  pour lui que des données. Ses `DO` et boucles sont en Forth, ce qui
  peut expliquer que sa boucle soit le pire cas (non mesuré à part).

## Face à gforth, PGO, superinstructions (2026-12-23)

Même PC, un essai chacun (démarrage compris), `lugforth` après les
primitives des locales contre `gforth` :

| programme | lugforth | gforth |
|---|---:|---:|
| `do i + loop`, 100 millions de tours | 0,35 s | 0,37 s |
| `fib` de 32 | 0,16 s | 0,10 s |
| 10 millions de `x ! x @ 7 * 3 /` | 0,21 s | 0,12 s |
| 30 millions de tours avec une locale `{ n }` | 0,32 s | 0,24 s |
| lecteur SID, 10 s de musique | 2,5 s | 2,2 s |

Les boucles sont à égalité ; les appels de mots et la mémoire laissent
gforth environ 1,7 fois plus rapide, les locales 1,3 fois, le lecteur
SID 1,15 fois.

**PGO (compilation guidée par profil, clang) : aucun gain, pas fait.**
Construit dans un dossier temporaire avec les options de `ninja posix`,
entraîné sur les bancs d'essai, les tests des locales et un morceau SID :
0 % sur la boucle, 6 à 30 % plus lent ailleurs. L'interpréteur est déjà
fait de `goto` calculés avec `NEXT` dans chaque primitive ; la nouvelle
disposition des blocs perd plus qu'elle ne gagne. gcc n'a pas été
essayé (voir « Pourquoi » : il est plus lent sur ce noyau).

**Superinstructions : comptées, pas faites (on reste simple).** Une
copie de l'interpréteur a compté les paires de mots exécutés l'un après
l'autre, sur 10 programmes (SID, YM2612, cloth, Z-machine, tests de
QARANTA et `chess`, raycaster, 3d, rpn, inférence). Les paires les plus
fréquentes, part moyenne des mots exécutés :

| paire | part |
|---|---:|
| `lit local@` | 3,4 % (9 % pour SID et échecs) |
| `=`, `0=`, `<`, `<>` puis `0branch` | 1,6, 1,1, 1,0, 0,8 % |
| `+ c@`, `+ @` | 1,6, 1,5 % |
| `cells +`, `r@ +` | 1,3, 1,2 % |
| `lit =`, `lit and` | 1,0, 0,8 % |
| `>r >r`, `rdrop rdrop` | 0,8 % chacune |

La queue est longue et chaque programme a la sienne : SID et échecs
`lit local@ / local!`, Z-machine `dup lit` et `lit and`, YM2612 `swap
cells +`, les tests de graphismes et d'inférence `= 0branch`, `+ c@`.
Fusionner les 20 meilleures paires supprimerait au plus 15 à 30 % des
mots exécutés (des paires qui se chevauchent ne peuvent pas toutes être
fusionnées), soit 8 à 15 % du temps : pas assez pour rejoindre gforth,
dont l'avance vient aussi des appels et retours (`docol`, 3 à 10 % des
mots) et de son code natif. Si on le fait un jour, commencer par `lit
local@ / local!` (un décalage en ligne, dans `common/locals.fs`), puis
une comparaison fusionnée avec `0branch`.

## Ce qu'on pourrait améliorer

Du plus petit travail au plus gros ; rien n'est commencé, aucun gain
n'est mesuré.

1. (fait) `local@ local! local+!` en primitives C.
2. `DO` et `LOOP` en primitives du noyau web.
3. Les ports qui gèrent eux-mêmes les fautes (Windows, DOS, EFI, Pi,
   Android, ESP32) ont encore le `setjmp` à l'intérieur : mesurer là.
4. Traduire certains mots Forth en JavaScript ou WebAssembly, surtout
   pour le web : le plus gros gain, et un compilateur à écrire. Ce
   n'est pas la même chose qu'ajouter des primitives C, écrites une à
   une. Un premier pas, avec du C en sortie, est fait : forth2c, plus
   bas.
5. Pour `lugforth-tiny`, seulement pour apprendre : une primitive de
   décalage à droite aiderait le calcul (voir son
   [README](../../../ports/tiny/README.md) et le niveau intermédiaire
   dans [IDEAS_fr.md](IDEAS_fr.md)).

## forth2c : des mots traduits en C (2026-12-26)

Un prototype de l'idée 4, avec du C en sortie :
[examples/utils/forth2c](../../../examples/utils/forth2c/README.md) (en
anglais). `compile-c nom` remplace un mot compilé par du code machine
produit par `cc`. Sur l'i5-4430 : `fib` 32 de 89 à 9 ms, un crible de 194
à 18 ms. L'analyse (parcours du fil, profondeur des piles) est aussi celle
qu'une sortie en JavaScript ou en WebAssembly demanderait.

Un JIT sans changer le programme, `examples/utils/forth2c/jit.fs`
(2026-12-28) : `out/posix/lugforth-jit programme.fs` (forth2c et le JIT
sont dans son démarrage ; `lugforth jit.fs programme.fs` fait pareil)
compte les appels de chaque mot et compile les mots chauds, tous ensemble,
avec un seul `cc`. `forth2c` a appris pour cela les locales `{: :}` et
`?dup if`. Sur QARANTA au niveau 5, la recherche passe de 4,9 s à 1,1 s ;
gforth-fast met 0,95 s. Les limites sont dans le README du dossier.

Depuis 2027.01.01.11 le JIT compte aussi les boucles et lance `cc` en
arrière-plan : un crible qu'il ne compilait jamais passe de 3,1 à 0,5 s.

Depuis 2027.01.02.1 les flottants et les mots `create ... does>` sont
traduits, avec les mêmes résultats au bit près : `cloth.fs` en Forth mot
à mot va 5 fois plus vite, le maillage de `gl_cloth.fs` environ 10 fois.
Sa physique ne change pas : ce sont des mots sur tableaux, déjà en C. Un
mot dont la profondeur de pile dépend du chemin (`( a -- x true |
false )`) est maintenant refusé : le JIT devinait, et pouvait casser un
programme juste.

## Face à BasicForth (2027-01-01)

[BasicForth](https://github.com/bblodget/BasicForth) (Brandon Blodget,
GPL v2 seulement : des idées, pas de code) compile chaque mot en code
machine x86-64 ou ARM64 dès la lecture du `;`, avec le sommet de la
pile, les éléments d'un bloc et l'indice de boucle en registres. Version
0.32.2 contre gforth-fast 1.0.2, en ms, démarrage déduit :

| programme | BasicForth | gforth-fast | `lugforth` |
|---|---:|---:|---:|
| `fib.fs` de gforth | 37 | 77 | 253 |
| `siev.fs` de gforth | 32 | 73 | 186 |
| QARANTA, niveau 5 | 74 | 153 | 669 |
| Reversi, perft 6 | 7,9 | 17 | 84 |
| échecs, perft 4 | 51 | 112 | 595 |

Il est plus rapide que `gcc -O0`, pas que `gcc -O2` (`fib` de 38 :
237 ms, 376 et 96). Sur un programme de plus d'une seconde
`lugforth-jit` est à peu près à égalité : échecs, perft 5, 1,3 s contre
1,4 s.

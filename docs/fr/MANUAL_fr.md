<!-- FICHIER GÉNÉRÉ, NE PAS ÉDITER : construit par tools/make_manual.fs à partir des chapitres
de docs/CHAPTERS (docs/fr/01_INTRO_fr.md, 02_QUICKSTART_fr.md...). Modifier un chapitre, puis :
lugforth -e include tools/make_manual.fs -e make-manuals bye -->

> **Ce fichier est généré.** C'est le manuel entier en un seul fichier, construit à partir des
> chapitres numérotés de [`docs/fr/`](.) listés dans [`docs/CHAPTERS`](../CHAPTERS)
> (`01_INTRO_fr.md`, `02_QUICKSTART_fr.md`, ...). Ne pas l'éditer : modifier un chapitre, puis
> lancer `lugforth -e include tools/make_manual.fs -e make-manuals bye`.

# Manuel de Lugforth

![](../images/lugforth_logo.png)

## Qu'est-ce que Lugforth ?

> **LUGFORTH** n.m. (XXIe siècle ; de *Lug*, « divinité praticienne de
> tous les arts », et de *Forth*, langage). Petit Forth en un seul
> programme.

En Forth, on construit un programme en définissant ses propres mots, les
uns à partir des autres, et on essaie chacun aussitôt, à l'invite.
Lugforth est un Forth moderne fait pour apprendre et pour jouer : on
tape `2 3 + .` et on obtient la réponse, on tape `graphic` et on
dessine, on tape `440 300 beep` et on entend une note.

Il tourne partout de la même façon : sur un PC (Linux, Windows, macOS),
dans un navigateur web, sur un téléphone Android, et sur des cartes
comme le Raspberry Pi, le Raspberry Pi Pico et l'ESP32. Ce qu'on apprend
sur l'un sert sur les autres, et un programme écrit sur le PC tourne le
plus souvent tel quel sur le reste.

Lugforth est un logiciel libre (Apache 2.0). C'est un fork d'ueForth, de
Brad Nelson, à cellules de 64 bits, qui ignore la casse : `DUP`, `dup`
et `Dup` sont le même mot.

## Comment lire ce manuel

Vous pouvez taper les exemples depuis le début, ou aller directement au
chapitre qui vous intéresse. La référence, à la fin, se consulte au
besoin.

* **Démarrage rapide** met Lugforth en marche sur votre machine.
* **Apprendre** (chapitres 1 à 10) est un tutoriel. Commencez au
  chapitre 1 et tapez chaque exemple ; aucune connaissance préalable du
  Forth n'est nécessaire.
* **Lugforth à l'œuvre** (chapitres 11 à 15) montre ce que le système
  fait au-delà du langage : l'invite et les éditeurs, le dessin et le
  son, les fenêtres et la 3D, les cartes. Chaque chapitre se lit seul :
  prenez celui qu'il vous faut.
* **Référence** donne la liste de tous les mots.

**Démarrage rapide** [Installer](#démarrage-rapide) - **Apprendre**
[1 Premiers pas](#1-premiers-pas) - [2 La pile](#2-la-pile) - [3
Nouveaux mots](#3-nouveaux-mots) - [4 Décisions](#4-décisions) - [5
Boucles](#5-boucles) - [6
Mémoire](#6-mémoire-variables-constantes-tableaux) - [7 Texte et
nombres](#7-texte-et-nombres) - [8 Fichiers et
éditeurs](#8-fichiers-et-éditeurs) - [9 Quand ça tourne
mal](#9-quand-ça-tourne-mal) - [10 Trois petits
programmes](#10-trois-petits-programmes) -
[Réponses](#réponses-aux-exercices) - **Lugforth à l'œuvre** [11
L'invite](#11-linvite-et-ses-commodités) - [12
Éditeurs](#12-éditeurs) - [13 Dessin, son et
jeux](#13-dessin-son-et-jeux) - [14 Fenêtres et
3D](#14-fenêtres-et-3d) - [15 Au-delà du PC](#15-au-delà-du-pc)

# Démarrage rapide

Tout se trouve sur la page des publications du projet,
<https://github.com/luginf/lugforth/releases>. La version web n'a besoin
de rien : ouvrez <https://luginf.github.io/lugforth/> et prenez la page
du terminal.

| Vous avez | Faites ceci |
|---|---|
| Linux | Téléchargez l'AppImage, rendez-la exécutable (`chmod +x`) et lancez-la : depuis un terminal vous obtenez l'invite, un double clic ouvre la fenêtre console. Ou prenez l'archive et lancez `lugforth`. |
| Windows | Décompressez l'archive `windows-x64` et lancez `lugforth.exe`, ou double-cliquez `lugforth-gui.bat` pour la fenêtre console. Lancez-le depuis son propre dossier. |
| macOS | Décompressez l'archive `macos` ; la première fois, clic droit puis Ouvrir. Les graphismes demandent `brew install sdl2 sdl2_ttf`. |
| Android | Installez l'APK. Son écran d'accueil propose trois versions : le terminal (web), les jeux SDL2 et les fenêtres natives. |
| Un navigateur | Ouvrez le site ci-dessus : rien à installer, la même invite, et les jeux tournent dans la page. |
| un Raspberry Pi, un PC, un Pico, un ESP32, DOS | Voir le [chapitre 15](#15-au-delà-du-pc). |
| les sources | `git clone https://github.com/luginf/lugforth`, puis `make && sudo make install` (ou `make install PREFIX=~/.local`, pour vous seul) ; `make uninstall` l'enlève. Il faut Python 3, `ninja` et un compilateur C++. |

Lancez `lugforth`. Une bannière, puis l'invite `>`. Tapez ceci et
appuyez sur Entrée :

```
> 2 3 + .
5  ok
> : hello ." Bonjour, Forth!" cr ;
> hello
Bonjour, Forth!
```

Si cela marche, vous êtes prêt pour le chapitre 1. Le dossier
`examples`, à côté du programme, contient des jeux et des démonstrations
à lire et à lancer plus tard : `lugforth examples/games/gfx_snake.fs`
joue à Snake.

## Installer depuis les sources

`make` construit, `make install` copie. Rien n'est construit pendant
l'installation : `sudo` ne laisse donc aucun fichier de root dans les
sources.

```
make
sudo make install                 # dans /usr/local
make install PREFIX=~/.local      # ou pour vous seul, sans sudo
make uninstall                    # avec le même PREFIX
```

Sont installés, sous `PREFIX` :

- `bin/` : `lugforth`, `lugforth-mini` et `lugforth-jit` ;
- `share/lugforth/` : les bibliothèques, et `lugforth.lug`, qui contient
  les exemples : `lugforth ~/.local/share/lugforth/lugforth.lug` ouvre
  leur menu (fait seulement si `zip` est présent) ;
- `share/doc/lugforth/` : ce manuel et les licences ;
- `lib/liblugiup.so`, pour les fenêtres natives, si vous l'avez
  construite.

`make uninstall` garde vos réglages et vos paquets. `make test` lance
les tests. Pour faire un paquet de distribution, `DESTDIR` se met devant
`PREFIX`. Sur Termux, prenez `sh ports/termux/install.sh`.

# Apprendre

Conventions : ce que vous tapez suit l'invite `>` ; la réponse de
Lugforth est sur la ligne suivante ou après votre saisie. La casse n'a
pas d'importance : `DUP`, `dup` et `Dup` sont le même mot. Les mots sont
séparés par des espaces, et presque tout ce qui n'est pas un espace peut
faire partie d'un nom de mot.

## 1. Premiers pas

Lancez `lugforth` (voir le [Démarrage rapide](#démarrage-rapide)).
Vous obtenez une bannière et l'invite :

```
Lugforth v2027.01.02.5
=:;============>>
type 'info' for help
 ok
>
```

Tapez une ligne et appuyez sur Entrée. Lugforth lit chaque mot,
l'exécute, et dit ` ok` quand la ligne est terminée.

```
> 2 3 + .
5  ok
```

Forth s'écrit en **notation postfixée** : les opérandes d'abord, puis
l'opérateur. `2 3 +` veut dire « pose 2, pose 3, additionne ». Le mot
`.` affiche le résultat. Sans lui, le résultat reste invisible :

```
> 2 3 +
 ok
> .
5  ok
```

Le 5 a attendu entre les deux lignes. Où ? Sur la **pile**, sujet du
chapitre suivant. D'abord l'arithmétique :

```
> 10 3 - .
7  ok
> 7 6 * .
42  ok
> 17 5 / .
3  ok
> 17 5 mod .
2  ok
> -7 abs .
7  ok
> 3 9 max .
9  ok
```

Tous les nombres sont entiers (64 bits). `/` supprime la fraction en
arrondissant vers moins l'infini : `-7 2 /` donne `-4`.

Une ligne peut contenir beaucoup de mots : `1 2 + 3 * .` affiche 9,
c'est-à-dire `(1 + 2) * 3`. Il n'y a ni parenthèses ni priorités :
l'ordre des mots est l'ordre du travail.

`info` (ou `help`) montre la révision et la mémoire (et le logo, dans la
fenêtre de `lugforth --gui`), et `bye` quitte.

Ce tutoriel n'a besoin que des mots de la norme Forth 2012. L'invite
trouve aussi les éditeurs, le graphisme, `ls` et `cd`... ; les autres
extensions de Lugforth sont à une couche de là : `layers` les liste et
`layers-all` les allume toutes (voir [Les couches en
bref](#les-couches-en-bref)).

## 2. La pile

Les nombres attendent sur la **pile**. Un nombre tapé est empilé ; un
mot comme `+` dépile ce qu'il lui faut et empile son résultat. `.s`
montre la pile sans la modifier. Le nombre d'éléments est entre
chevrons, le sommet de la pile est à droite :

```
> 1 2 3 .s
<3> 1 2 3  ok
> + .s
<2> 1 5  ok
> . .
5 1  ok
```

Chaque `.` dépile le nombre du sommet et l'affiche, donc les nombres
sortent dans l'ordre inverse.

Les mots qui réarrangent la pile. Le commentaire entre parenthèses est
un **effet de pile** : ce qui est pris avant `--`, et ce qui reste
après. `( a b -- b a )` pour `swap` veut dire « a sous b devient b sous
a ».

| Mot | Effet de pile | Action |
|---|---|---|
| `dup` | `( a -- a a )` | copie le sommet |
| `drop` | `( a -- )` | jette le sommet |
| `swap` | `( a b -- b a )` | échange les deux du dessus |
| `over` | `( a b -- a b a )` | copie le deuxième au sommet |
| `rot` | `( a b c -- b c a )` | amène le troisième au sommet |
| `nip` | `( a b -- b )` | jette le deuxième |
| `tuck` | `( a b -- b a b )` | copie le sommet sous le deuxième |
| `2dup` | `( a b -- a b a b )` | copie la paire du dessus |
| `2drop` | `( a b -- )` | jette la paire du dessus |

Essayez chacun avec `.s` :

```
> 1 2 swap .s
<2> 2 1  ok
> 2drop 5 dup * .
25  ok
```

`dup *` met un nombre au carré. En Forth, on écrit de petits mots qui
travaillent sur la pile, puis on les assemble. La pile déroute souvent
au début : gardez un crayon sous la main et notez-la après chaque mot.

Pour vider la pile, utilisez `drop` jusqu'à ce que `.s` montre `<0>`.
`depth` donne le nombre d'éléments.

**Exercices**

1. Qu'affiche `3 4 swap - .` ?
2. Que contient la pile après `1 2 3 rot` ?
3. Avec seulement les mots ci-dessus, calculez `(5 + 3) * (5 - 3)` en ne
   tapant 5 qu'une seule fois.

## 3. Nouveaux mots

Une **définition** commence par `:` (deux-points), le nom, le corps, et
se termine par `;` (point-virgule). À partir de là, le nouveau mot fait
partie du langage.

```
> : square  dup * ;
 ok
> 5 square .
25  ok
```

Écrivez toujours l'effet de pile juste après le nom ; le compilateur
l'ignore, mais pas vous :

```
: square ( n -- n*n )  dup * ;
: cube ( n -- n*n*n )  dup square * ;
```

Un mot peut utiliser des mots définis avant lui. C'est la
**factorisation** : quand une phrase apparaît deux fois, donnez-lui un
nom. Les mots sont minuscules et testables un par un :

```
> 3 cube .
27  ok
: celsius>f ( c -- f )  9 * 5 / 32 + ;
> 100 celsius>f .
212  ok
```

Deux outils pour regarder autour de soi :

```
> see square
: square 
    DUP * 
; 
 ok
> words
```

`see` décompile un mot. Pour un mot écrit
en C il en montre le code C (pas dans `lugforth-mini`), pour un
vocabulaire son nombre de mots, pour une fonction d'une bibliothèque C
son nombre d'arguments ; un chargeur comme `sdl2` montre les premières
lignes de son source. `words` liste tous les mots du vocabulaire
courant, le plus récent d'abord (votre `square` vient en premier). `\`
commence un commentaire jusqu'à la fin de la ligne, et `( ... )` est un
commentaire à l'intérieur d'une ligne.

Taper une définition à l'invite est possible, mais rien n'est gardé
après `bye`. Le chapitre 8 montre comment garder vos mots dans un
fichier.

**Exercices**

1. Définissez `double-sum ( a b -- n )` qui donne le double de `a + b`.
2. Définissez `area ( w h -- a )` et servez-vous-en pour définir
   `volume ( w h d -- v )`.
3. Définissez `fahrenheit>c ( f -- c )`, l'inverse de `celsius>f`.

## 4. Décisions

Une comparaison laisse un **indicateur** (flag) : `-1` pour vrai, `0`
pour faux.

```
> 3 4 < .
-1  ok
> 4 3 < .
0  ok
> 3 3 = .
-1  ok
> 5 0= .
0  ok
```

Les comparaisons sont `=`, `<>`, `<`, `>`, `<=`, `>=`, et `0=`, `0<`,
`0>` pour une comparaison avec zéro. `and`, `or`, `xor` et `invert`
combinent des indicateurs.

`if ... then` exécute son corps quand l'indicateur est vrai. `else`
ajoute l'autre cas :

```
: sign ( n -- )
  dup 0< if drop ." negative" else
  0= if ." zero" else ." positive" then then ;
> -5 sign
negative ok
> 0 sign
zero ok
> 8 sign
positive ok
```

`if` prend son indicateur sur la pile et le consomme, d'où le `dup`
avant le premier test et le `drop` dans la branche qui n'a pas besoin du
nombre.

Pour plusieurs valeurs d'un même nombre, `case` :

```
: kind ( n -- )
  case
    1 of ." one" endof
    2 of ." two" endof
    ." many"
  endcase ;
> 2 kind
two ok
```

> **Les mots de contrôle hors définition.** `if`, `do`, `begin`, `case`,
> `for` (avec `layers-all` : il est dans la couche lugforth) et leurs >
partenaires fonctionnent aussi tapés à l'invite, au > niveau supérieur
d'un fichier ou dans une chaîne passée à > `evaluate` :
`3 0 do i . loop` affiche `0 1 2`, `1 if ." yes" then` affiche `yes`. La
structure est > compilée dans un mot anonyme temporaire, exécutée dès
qu'elle est > fermée (`loop`, `then`, `until`...), puis oubliée. Elle
peut s'étendre > sur plusieurs lignes, et les éléments laissés sur la
pile avant elle > restent disponibles. Une structure encore ouverte
quand une erreur > survient est abandonnée ; la suivante repart de
zéro. > (`common/interpret_control.fs`.)

**Exercices**

1. Définissez `abs2 ( n -- |n| )` avec `if` et `negate`.
2. Définissez `between? ( n lo hi -- flag )`, vrai quand
   `lo <= n <= hi`.

## 5. Boucles

`do ... loop` répète avec une limite et un départ :
`limite départ do ... loop`. À l'intérieur, `i` est le compteur.

```
: stars ( n -- )  0 ?do 42 emit loop ;
> 5 stars
***** ok
: table ( n -- )  11 1 do dup i * . loop drop ;
> 7 table
7 14 21 28 35 42 49 56 63 70  ok
```

`42 emit` affiche le caractère de code 42 (`*`). `?do` saute la boucle
quand la limite égale le départ ; `do` la ferait tourner un tour complet
de la droite des nombres. Ne donnez pas non plus à `?do` un départ
supérieur à la limite.

* `+loop` ajoute un pas au lieu de 1 : `: t 10 0 do i . 3 +loop ;`
  affiche `0 3 6 9`. Un pas négatif compte à rebours :
  `: t 0 5 do i . -1 +loop ;` affiche `5 4 3 2 1 0`.
* `leave` quitte la boucle aussitôt.
* `j` est le compteur de la boucle englobante dans des boucles
  imbriquées.

Quand le nombre de tours n'est pas connu d'avance, `begin ... until`
boucle jusqu'à ce que l'indicateur soit vrai, et
`begin ... while ... repeat` teste au début :

```
: countdown ( n -- )  begin dup . 1- dup 0= until drop ;
> 5 countdown
5 4 3 2 1  ok
: gcd ( a b -- g )  begin dup while tuck mod repeat drop ;
> 48 18 gcd .
6  ok
```

Un mot peut s'appeler lui-même avec `recurse` :

```
: fact ( n -- n! )  dup 1 > if dup 1- recurse * then ;
> 10 fact .
3628800  ok
```

**Deux mots nommés `do`.** `do`, `loop`, `if`, `begin` et les autres
mots de contrôle agissent à deux moments. Pendant la compilation d'une
définition, le **mot de compilation** `do` s'exécute aussitôt (il est
immédiat) : il écrit dans la définition un appel au **mot d'exécution**
`DO` et retient où la boucle commence, pour `loop`. À chaque exécution
de la définition, le `DO` d'exécution met la limite et le compteur sur
la pile de retour. Seuls les mots d'exécution restent dans le code
compilé, et `see` les montre :

```
: compte  5 0 do i . loop ;
> see compte
: compte
    5 0 DO
        I .
    LOOP
;
```

Les deux ont le même nom (la casse est ignorée), comme dans uEforth : le
mot de compilation, défini en dernier, est celui qu'on trouve quand on
tape `do`, et le mot d'exécution est rangé dans le vocabulaire
`internalized`. Donc `see do` et `see DO` montrent le mot de
compilation ; pour voir celui d'exécution, mettez `internalized` dans
l'ordre de recherche (`internals` est dans la couche lugforth :
`layers-all` d'abord) :

```
> see do
: do
    leaving( POSTPONE DO here
; IMMEDIATE
> layers-all internals internalized see DO forth
C code: DO runs the opcode (DO)
```

`DO ?DO LOOP +LOOP` sont écrits en C sur la plupart des versions ; sur
la version web ce sont des mots Forth, et la même ligne montre leur
définition (`: DO SWAP R> -rot >R >R >R ;`). gforth fait pareil avec
d'autres noms : son mot d'exécution est `(do)`, et son `see` le réécrit
`DO`.

**Exercices**

1. Définissez `sum-to ( n -- sum )` qui donne `1 + 2 + ... + n`, avec
   une boucle.
2. Définissez `triangle ( n -- )` qui affiche un triangle de signes `#`
   de n lignes (`[char] #` donne le code de `#` dans une définition).
3. Affichez la table de multiplication de 1 à 9 sous forme de grille,
   avec deux boucles imbriquées.

## 6. Mémoire (variables, constantes, tableaux)

Une **variable** est une cellule de mémoire nommée. Son nom empile son
*adresse* ; `!` range et `@` lit.

```
> variable score
> 10 score !
> score @ .
10  ok
> 5 score +!
> score @ .
15  ok
```

`?` est le raccourci de `@ .`. Une **constante** est un nom pour une
valeur qui ne change pas :

```
> 42 constant answer
> answer .
42  ok
```

Une **valeur** (`value`) se lit comme une constante et se change avec
`to` ; pratique pour un compteur qu'on lit souvent :

```
> 0 value lives
> 3 to lives
> lives .
3  ok
```

Un **tableau** est un bloc de mémoire créé avec `create`. Une cellule
fait 8 octets, donc utilisez `cells` pour indexer :

```
create primes  2 , 3 , 5 , 7 , 11 ,      \ , range un nombre et avance
> primes 3 cells + @ .
7  ok
create buf 10 allot                       \ 10 octets, remplis de ce qui s'y trouvait
```

Les octets se lisent avec `c@` et s'écrivent avec `c!`. La mémoire n'est
pas mise à zéro pour vous : utilisez `buf 10 erase` ou `buf 10 1 fill`.

Les **locales** donnent des noms aux éléments de pile à l'intérieur
d'une définition :

```
: hyp2 { a b -- r }  a a *  b b * + ;
> 3 4 hyp2 .
25  ok
```

Déclarez-les tout en haut du mot, jamais dans un `if` ou dans le corps
d'une boucle.

**Exercices**

1. Faites une variable `count`, un mot `tick` qui lui ajoute 1, et
   `.count` qui l'affiche.
2. Remplissez un tableau de 5 cellules avec les carrés `0 1 4 9 16` dans
   une boucle, puis affichez-les dans une autre.

## 7. Texte et nombres

```
> : hello ." Hello, world!" ;
> hello
Hello, world! ok
```

`."` affiche le texte jusqu'au guillemet fermant ; à utiliser dans les
définitions. `s"` donne une chaîne sous forme d'adresse et de longueur,
à utiliser avec `type` :

```
> : greet ( a n -- )  ." Hello, " type ." !" ;
> s" Forth" greet
Hello, Forth! ok
```

Mots de sortie : `cr` (nouvelle ligne), `space`, `n spaces`, `n emit`
(un code de caractère), `type`, et `.r` pour aligner un nombre à droite
dans un champ : `5 3 .r 7 3 .r` affiche `  5  7`.

Les nombres utilisent la **base** courante. `hex` et `decimal` la
changent :

```
> 255 hex . decimal
FF  ok
```

Autres opérateurs : `1+ 1- 2* 2/ negate`, `and or xor`, `lshift rshift`,
`/mod` (reste et quotient), `*/` (multiplie, puis divise, sans perdre de
précision : `2 3 4 */` est `2 * 3 / 4`). `u.` affiche un nombre non
signé : `-1 u.` affiche `18446744073709551615`.

Les flottants existent aussi, avec leur propre pile et un `e` final sur
les littéraux :

```
> 1.5e 2.5e f+ f.
4.000000  ok
```

Sous Linux 64 bits, Termux ou Android 64 bits, un flottant a environ 16
chiffres (double précision) ; dans le navigateur et sur les cartes,
environ 7 (simple). `fvariable` avec `f!` et `f@` les garde tous ; `sf!`
et `sf@` n'en gardent que 7 partout. Sur une même variable, prenez une
paire ou l'autre, pas les deux. `17 set-precision` fait afficher plus de
chiffres à `f.`.

Les tableaux de flottants (4 octets chacun, `sfloats` pour l'indice) ont
des mots en C qui parcourent tout un tableau d'un coup, bien plus vite
qu'une boucle en Forth : `vfill v+ v- v* v/ vscale vaxpy vsqrt vclamp
vdot vgather vscatter+` (la liste est dans
[PRIMITIVES_fr.md](PRIMITIVES_fr.md)). L'adresse de chaque tableau vient
d'abord, le nombre d'éléments en dernier :

```
create a 3 sfloats allot   create b 3 sfloats allot
> a 3 2e vfill   b 3 0.5e vfill
> a b 3 vdot f.
3.000000  ok
> a b a 3 v+   a sf@ f.                  \ a = a + b
2.500000  ok
```

Le tissu de `examples/graphics/cloth.fs` est calculé avec eux.

Nombres aléatoires : `n random` donne un nombre de 0 à n-1. Initialisez
d'abord la graine, sinon vous obtenez la même suite à chaque exécution :
`ms-ticks 1 or rand-seed !`.

## 8. Fichiers et éditeurs

Écrivez vos mots dans un fichier avec n'importe quel éditeur, ou avec
celui de Lugforth : `ed mygame.fs` (détails dans [ed](#ed)). Enregistrez
avec Ctrl+S, quittez avec Ctrl+Q. Un fichier est simplement le texte que
vous taperiez :

```
\ squares.fs
: square ( n -- n*n )  dup * ;
: squares ( n -- )  1+ 1 ?do i square . loop ;
```

Chargez-le, puis servez-vous des mots :

```
> include squares.fs
> 5 squares
1 4 9 16 25  ok
```

`include` est relatif au fichier qui le contient. `needs nom` charge une
bibliothèque une seule fois. Pour lancer directement un programme :
`lugforth squares.fs`. Ajoutez `bye` en dernière ligne pour quitter
ensuite.

L'ancienne façon de Forth, les sources gardées dans des blocs
numérotés de 1024 caractères et éditées avec `blocks-editor`, marche
aussi : voir [Blocs](#blocs).

Si une erreur interrompt le chargement, Lugforth dit à quelle ligne et
pourquoi :

    Error including: squares.fs, line 7: division by zero (-10) in half < squares

Ici la ligne 7 a appelé `squares`, qui a appelé `half`, où se trouve la
division.

### Conteneurs de projet (.lug)

Un fichier dont le nom finit par `.lug` est un zip que Lugforth traite
comme un dossier : tous les mots de fichiers marchent dedans, sans rien
d'autre (pas de commande `zip`). Il est créé par la première écriture.

```
: save-line ( a n path n -- )
   w/o create-file throw >r  r@ write-line throw  r> close-file throw ;

s" : hello  .( bonjour du conteneur ) cr ;"  s" demo.lug/lib/hello.fs" save-line
s" include lib/hello.fs  hello"              s" demo.lug/main.fs" save-line

ls demo.lug              \ . .. lib main.fs
ls demo.lug/lib          \ . .. hello.fs
include demo.lug/main.fs
```

`lugforth demo.lug` exécute `main.fs` du conteneur, et un `include`
relatif à l'intérieur reste dans le conteneur. Après un programme lancé
ainsi Lugforth affiche sa bannière et donne l'invite ; `banner-off` dans
le programme (ou `lugforth -e banner-off -e "include x.fs"`), l'option
`--no-banner` (`-q`) ou la variable `LUGFORTH_NO_BANNER=1` la supprime.
`cd demo.lug` y entre : `ls`, `include`, `ed` et `mkdir` travaillent
alors sur ses fichiers avec des noms courts, et `cd ..` en ressort. Tab
complète ses noms. Tout le projet tient en un
fichier à copier ou à envoyer ; `unzip -l demo.lug` le lit aussi. Les
fichiers se lisent et s'écrivent avec `open-file`, `read-line`,
`write-file`, `delete-file`, `rename-file` (aussi depuis ou vers le
disque) et les dossiers avec `open-dir`. Détails et limites :
`docs/fr/dev/FEATURES_fr.md`.

### Un programme sous son propre nom

Un `.lug` se fabrique aussi à partir d'un dossier avec `zip`. Zippez le
contenu du dossier, pas le dossier lui-même, pour que `main.fs` soit à la
racine :

```
cd mon_dossier && zip -r ../mon_jeu.lug .
```

Pour distribuer un programme, renommez le binaire comme son conteneur :
`mon_jeu` (`mon_jeu.exe`) à côté de `mon_jeu.lug` lance au démarrage le
`main.fs` de ce conteneur, comme le ferait `lugforth mon_jeu.lug`, et les
arguments de la commande suivent. `mon_jeu --no-lug` ou `mon_jeu -e ...`
redonne le Forth seul. Le binaire encore nommé `lugforth` ne le fait que
sans argument (ou avec `--gui`) : `lugforth prog.fs` lance toujours
`prog.fs`. Le `.lug` est cherché à côté du binaire, jamais dans le dossier
courant. Non gérés : un lien symbolique vers le binaire (Linux voit le
fichier qu'il désigne) et l'AppImage.

Les bibliothèques que charge le programme (`lib-needs`, et `sdl2` sous
Windows) peuvent aller dans le `.lug`, dans un dossier `lib/` : elles
sont cherchées d'abord à côté du binaire, puis là. Pour un programme
Windows prenez le `lib/` du zip Windows, qui a `sdl2.fs` (le `lib/` des
sources ne l'a pas). Sous Windows les DLL
de SDL2 ne peuvent pas aller dans le `.lug` : posez `SDL2.dll` (et
`SDL2_ttf.dll`, `SDL2_mixer.dll` si le programme écrit du texte ou joue
du son) à côté de `mon_jeu.exe`. Elles sont dans les zips Windows des
versions ; `SDL2_image.dll` n'est pas distribuée. Un programme Windows,
c'est donc `mon_jeu.exe`, `mon_jeu.lug` avec `lib/` dedans, et
`SDL2.dll`.

Un conteneur peut avoir une image : un fichier PNG nommé `icon.png` à sa
racine (`zip mon_jeu.lug icon.png` en ajoute une ; un carré de 64 à 256
pixels convient le mieux). Le gestionnaire de fichiers SDL (`filer`)
l'affiche pour le `.lug` ou le `.zip` sélectionné, quand SDL2_image est
présent, et la page web `play.html` pour le conteneur qu'on y dépose.
`lug-turnkey` la reçoit avec `--icon logo.png`, sinon il prend un
`icon.png` posé à côté du programme. Les icônes du gestionnaire de
fichiers de votre bureau ne viennent pas de là.

Lugforth sait réunir lui-même les fichiers d'un programme, sous Linux
(et en principe macOS) :

```
lugforth -e lug-turnkey jeu.fs mon_jeu --bin -e bye
```

La commande fabrique `mon_jeu.lug` et, avec `--bin`, une copie de
lugforth nommée `mon_jeu`. Les sources sont lues sans être exécutées :
`include`, `needs`, `lib-needs`, les bibliothèques derrière des mots
comme `opengl`, et chaque chaîne `s"` qui nomme un fichier présent. Un
nom construit pendant l'exécution (`level` suivi d'un numéro) échappe à
cette lecture : ajoutez les fichiers ou les dossiers après le nom, comme
dans `lug-turnkey jeu.fs mon_jeu niveaux/`.

Les fichiers gardent leurs places sous le dossier qu'ils partagent, et
un `main.fs` lance le programme. Les données sont ensuite trouvées dans
le conteneur quand elles sont ouvertes en lecture par un nom relatif que
le disque n'a pas ; les sauvegardes vont sur le disque comme avant. Les
sons, musiques, banques de sons et polices sont lus par des
bibliothèques en C qui ne voient pas dans un conteneur : livrez-les à
côté du programme, comme les bibliothèques natives (SDL2,
`liblugiup.so` pour les mots `ui`). Lisez la liste et les avertissements
que la commande affiche, puis essayez le résultat depuis un autre
dossier.

Les gestionnaires de fichiers des exemples (`examples/utils/filer.fs`,
`ui_filer.fs`, et la fenêtre « Files » du bureau) montrent un `.lug`
comme un dossier : on peut y entrer, et copier, déplacer ou supprimer
des fichiers dedans comme dehors.

Un `.zip` ordinaire est traité de la même façon, par ces gestionnaires de
fichiers et par les mots ci-dessus (`cd photos.zip`,
`ed notes.zip/todo.txt`). Écrire dans une archive réécrit tout le
fichier, et son commentaire, s'il y en avait un, est perdu : gardez une
copie d'une archive à laquelle vous tenez. Une archive chiffrée ou zip64
peut être parcourue mais pas modifiée, et ses fichiers chiffrés ne sont
pas lisibles. Pendant l'écriture, l'ancien contenu est gardé à côté, dans
`nom.zip.saving` ; si une écriture est interrompue, ce fichier est
l'archive telle qu'elle était : remettez-le sous son nom. Tant qu'il est
là, Lugforth n'écrit plus dans l'archive.

### Tous les exemples en un fichier

`lugforth.lug`, joint à chaque release, est un tel conteneur : les
exemples de Lugforth avec un lanceur. Posez-le à côté du `lugforth` de la
version et lancez `lugforth` sans argument, ou bien

```
lugforth lugforth.lug
```

Le menu s'ouvre dans une fenêtre SDL2 : les genres à gauche, leurs
programmes à droite, à la souris ou aux flèches, Entrée pour lancer,
Échap pour quitter. Sans SDL2 ni écran, il est affiché dans le terminal ;
`--text` le demande :

```
lugforth lugforth.lug --text
```

`lugforth --gui` (ou `lugforth --gui lugforth.lug`) ouvre le menu du
terminal dans la console SDL. Quand le fichier est à côté,
`lugforth --no-lug` redonne l'invite.

Les programmes sont rangés par genre : jeux (terminal, fenêtre SDL2,
fenêtre native, 3D), graphisme, musique, histoires, outils et les
leçons. Fermer un programme revient au menu. Un programme de terminal
s'ouvre dans sa propre fenêtre ; ceux qui prennent un argument ou des
mots de démarrage tournent dans le terminal d'où le menu a été lancé, et
il en faut un. Dans le menu du terminal, un nombre lance un programme et
`q` quitte. Depuis les sources, le même menu est `lugforth
examples/main.fs`, et `ninja` fabrique le fichier dans `out/` (`ninja
lug` pour ce seul fichier). Il est fait pour Linux. Sous Windows il n'a
été essayé qu'avec wine, avec le zip `-mingw` de la version (pas
l'autre) : lancez `lugforth` à côté de `lugforth.lug`, avec le `lib/` de
la version à côté de `lugforth.exe`. Huit programmes n'y démarrent pas :
le roguelike, la démo TIC-80, les airs aléatoires, le piano roll, le
clavier FM, les deux gestionnaires de fichiers et le bureau. Un
programme seul se lance avec `/` ou `\` : `lugforth
lugforth.lug\lessons\01_hello.fs`. macOS et Haiku lisent aussi les
`.lug`, mais le menu n'y est pas essayé.

Un programme demande ce qu'il demande ailleurs. Avec le seul binaire
`lugforth`, les leçons, les jeux en console et les jeux SDL2 simples
marchent. Les programmes en 3D, le roguelike et les airs aléatoires
chargent une bibliothèque de Lugforth : utilisez `lugforth-full`, ou
posez `lugforth-lib.zip` à côté de `lugforth`. Les fenêtres natives
demandent `liblugiup.so` (voir le chapitre des mots `ui`). La banque de
sons des exemples de musique n'est pas dans le fichier.

La liste est `catalogue.txt`, une ligne par programme ; son en-tête dit
les champs. Un programme ajouté aux exemples y prend une ligne.

Pour désactiver, réactiver ou retirer des programmes, tapez E dans la
fenêtre (ou cliquez sur Edit) : un clic ou espace bascule un programme,
Suppr ou « remove » le retire après une question. Dans un terminal, `e`
dans le menu fait de même, ou bien

```
lugforth lugforth.lug --edit
```

Un programme désactivé reste dans le fichier et peut être réactivé. Un
programme retiré perd sa ligne et, dans un `.lug`, les fichiers que lui
seul utilise : un fichier qu'une autre entrée ou une autre source nomme
est gardé, et le terminal dit lesquels. C'est sans retour : gardez une
copie du `.lug`. Les fichiers que chargeait le programme retiré ne sont
pas recherchés. Depuis les sources, seule la ligne est retirée.

## 9. Quand ça tourne mal

| Message | Signification |
|---|---|
| `ERROR: foo NOT FOUND!` | le mot `foo` n'est pas défini (faute de frappe, ou pas encore chargé) |
| `STACK UNDERFLOW` | un mot voulait plus de nombres que la pile n'en contenait |
| `ERROR: division by zero (-10) in half < squares` | ce qui s'est passé, son code `throw`, et où : dans `half`, appelé par `squares` |
| `ERROR: return stack overflow (-5) in r` | un mot s'est appelé trop de fois, le plus souvent sans fin : `: r recurse ;` (Linux, Termux) |
| `ERROR: exception 99` | un `throw` avec un nombre qui n'a pas de texte à lui |
| `Error including: file, line 7` | une erreur a interrompu le chargement de ce fichier à cette ligne |

Les mots après `in` ne sont connus que sur certains systèmes pour une
mauvaise adresse ou une division par zéro (Linux et Termux) ; pour un
`throw`, ils le sont partout.

Les messages de Forth sont brefs. Après une erreur, Lugforth vide la
pile et rend l'invite. Quelques habitudes font gagner des heures :

* Écrivez d'abord l'effet de pile et vérifiez-le avec `.s` après chaque
  essai.
* Testez chaque mot seul avant de l'utiliser dans un autre.
* `see mot` montre ce qui a réellement été compilé.
* Un mot qui laisse la pile modifiée, ou qui prend plus qu'il ne
  devrait, est la cause de la plupart des bogues.

## 10. Trois petits programmes

**FizzBuzz.** Les nombres de 1 à 15 ; les multiples de 3 donnent Fizz,
ceux de 5 Buzz, ceux des deux FizzBuzz.

```
: fizzbuzz ( -- )
  16 1 do
    i 15 mod 0= if ." FizzBuzz " else
    i 3 mod 0= if ." Fizz " else
    i 5 mod 0= if ." Buzz " else
    i . then then then
  loop ;
> fizzbuzz
1 2 Fizz 4 Buzz Fizz 7 8 Fizz Buzz 11 Fizz 13 14 FizzBuzz  ok
```

**Un crible d'Ératosthène.** Un tableau d'indicateurs, un octet par
nombre ; on raye les multiples de chaque nombre premier trouvé.
Remarquez le test avant `?do` : quand `i * i` dépasse la limite, il n'y
a rien à rayer et `?do` ne doit pas être entré.

```
50 constant limit
create flags limit allot
: sieve ( -- )
  flags limit 1 fill
  limit 2 do
    flags i + c@ if
      i .
      i i * limit < if
        limit i i * do 0 flags i + c! j +loop
      then
    then
  loop ;
> sieve
2 3 5 7 11 13 17 19 23 29 31 37 41 43 47  ok
```

**Un mot qui prend un mot.** `'` (tick) donne l'adresse d'un mot,
`execute` l'exécute. C'est ainsi que Forth passe un comportement en
argument :

```
: .name ( -- ) ." Lugforth" ;
: rep ( n xt -- )  swap 0 ?do dup execute space loop drop ;
> 3 ' .name rep
Lugforth Lugforth Lugforth  ok
```

**La suite.** Les chapitres 11 à 15 montrent le reste de Lugforth : les
éditeurs, le dessin et le son, les jeux, les fenêtres et la 3D, et les
petites cartes. Lisez `examples/games/gfx_snake.fs`, le jeu le plus
court, puis `gfx_tetris.fs` et `gfx_breakout.fs`. `ed` et `writhdeck`
sont aussi écrits en Forth, dans `ports/posix/` : les lire montre les
mêmes mots à plus grande échelle. La dernière partie de ce manuel liste
chaque mot. Pour aller plus loin, les livres classiques sont *Starting
Forth* et *Thinking Forth* de Leo Brodie, tous deux libres en ligne.

## Réponses aux exercices

**2.** (1) `3 4 swap -` donne `4 3 -`, soit 1. (2) `2 3 1`. (3)
`5 dup 3 + swap 3 - * .` affiche 16. Vérifiez avec `.s`.

**3.** (1) `: double-sum ( a b -- n ) + 2* ;` (2)
`: area ( w h -- a ) * ;` puis `: volume ( w h d -- v ) >r area r> * ;`,
ou avec `rot` : `: volume ( w h d -- v ) -rot * * ;` (3)
`: fahrenheit>c ( f -- c ) 32 - 5 * 9 / ;`

**4.** (1) `: abs2 ( n -- |n| ) dup 0< if negate then ;` (2)
`: between? ( n lo hi -- flag ) rot tuck >= -rot <= and ;`

**5.** (1) `: sum-to ( n -- sum ) 0 swap 1+ 1 do i + loop ;`,
`100 sum-to .` affiche 5050. (2)
`: triangle ( n -- ) 1+ 1 ?do i 0 ?do [char] # emit loop cr loop ;` (3)
`: grid ( -- ) 10 1 do 10 1 do i j * 3 .r loop cr loop ;`

**6.** (1) `variable count`, `: tick 1 count +! ;`,
`: .count count @ . ;` (2) `create sq 5 cells allot`,
`: fill5 5 0 do i i * sq i cells + ! loop ;`,
`: show5 5 0 do sq i cells + @ . loop ;`

# Lugforth à l'œuvre

Le tutoriel a enseigné le langage. Ces chapitres montrent ce que
Lugforth ajoute autour. Ils sont indépendants : lisez celui dont vous
avez besoin.

## 11. L'invite et ses commodités

**Éditer une ligne.** Dans un terminal, dans la fenêtre console et sur
les cartes, la ligne tapée peut être corrigée : les flèches, Début et
Fin déplacent le curseur, Haut et Bas rappellent les 64 dernières
lignes, Ctrl+A et Ctrl+E vont au début et à la fin de la ligne. **Tab
complète** un mot, et après `include` il complète un nom de fichier.

**Sorties longues.** Une commande qui affiche beaucoup s'arrête à chaque
écran sur `-- more --` : espace montre la page suivante, Entrée une
ligne, `q` arrête. `pager-off` supprime cet arrêt.

**Lancer un fichier.** `lugforth jeu.fs` charge un fichier et vous
laisse à l'invite ; `lugforth -e "1 2 + . cr bye"` exécute une ligne et
s'arrête. À l'invite, `include jeu.fs` charge un fichier, et `needs
jeu.fs` ne le charge qu'une fois.

**La fenêtre console.** `lugforth --gui` ouvre l'invite dans une
fenêtre, avec une police TrueType, la souris, le copier-coller, et un
menu derrière le bouton en haut à droite (ou F10) : les exemples, la
taille du texte, les couleurs, les polices. Ctrl+ et Ctrl- changent la
taille, Alt+Entrée passe en plein écran. Sur Android et dans le
navigateur, la console est déjà une fenêtre.

**Ligne de commande.** `lugforth --help` liste les options : `lugforth
fichier.fs` exécute un fichier, `lugforth -e mots...` exécute des mots,
`lugforth --gui [fichier.fs]` ouvre la fenêtre console. `--zoom 150`
(en premier sur la ligne, ou la variable `LUGFORTH_ZOOM=150`) montre
chaque fenêtre SDL2 à 150 pour cent de sa taille (50 à 400) : celle de
la console aussi, dont le texte grandit alors avec elle, sauf si une
taille a été choisie dans le menu View. `window-zoom` contient ce
pourcentage.

**S'y retrouver.** `info` montre la bannière et une courte aide,
`help dup` ce que le manuel dit d'un mot (voir [Aide](#aide)), `words`
liste les mots, `see nom` montre comment un mot est écrit. La référence
de tous les mots est la dernière partie de ce manuel.

### Les couches en bref

Lugforth garde les mots de la norme Forth 2012 à part des siens. Une
invite nue connaît les mots standard (`forth`), les commandes de
fichiers (`shell` : `ls`, `cd`, `cat`...) et les programmes (`apps` :
`ed`, `writhdeck`, `gfx`, `ui`...). Les extensions pour les programmes
(`{ locales }`, chaînes `r|`, tâches...) sont à une commande de là :

```
> layers          \ les couches et les autres vocabulaires
> layers-all      \ allumer toutes les couches
> layers-base     \ les mots standard seulement
```

Un fichier chargé par `include` voit toujours toutes les couches : un
programme n'a donc jamais à s'en occuper.

### Aide

`help dup` montre ce que le manuel dit d'un mot : son effet sur la pile,
ce qu'il fait (en anglais), et les sections à lire. `help` suivi du
titre d'une section la montre, et `help topics` énumère les chapitres.
Le fichier lu est `MANUAL_fr.md` si le système est en français, sinon
`MANUAL.md`. Il est cherché à côté de `lugforth`, dans
`share/doc/lugforth` (où `make install` le met) et dans le
`lugforth.lug` à côté. La variable `LUGFORTH_DOC` donne le dossier s'il
est ailleurs.

### Bibliothèques

Quelques grosses bibliothèques ne sont pas intégrées : ce sont des
fichiers du dossier `lib`, lus au besoin. La plupart se chargent
d'elles- mêmes quand on appelle leur mot (`writhdeck`, `opengl`,
`gfx-tic80`). Pour les autres : `lib-needs httpd.fs` charge un petit
serveur web, `lib-needs telnetd.fs` un serveur Telnet, `lib-needs
pthreads.fs` des fils d'exécution sur plusieurs cœurs.

### Paquets

Un paquet est un programme ou une bibliothèque écrit par quelqu'un
d'autre, rangé dans un dépôt git. On le prend dans une *source* : une
liste de paquets à laquelle on a choisi de faire confiance. Il faut
`git` (Linux, macOS, Haiku, Termux).

```
lugforth --pkg add-source NOM https://github.com/quelquun/sa-liste
lugforth --pkg list
lugforth --pkg install hello
lugforth --pkg run hello
```

Une bibliothèque installée se charge par `lib-needs hello`. Les autres
commandes sont `installed`, `remove`, `sources`, `remove-source`, et :

- `refresh` relit les listes. Rien de ce qui est installé ne change ;
- `upgrade` amène un paquet (ou tous) à ce que la liste indique
  maintenant, après une question ;
- `rollback` revient à la version d'avant.

À l'invite, `lib-needs pkg` donne la même chose en mots : `pkg-list`,
`pkg-install hello`, et ainsi de suite.

Un paquet tourne avec tous vos droits, comme tout programme : n'ajoutez
que des sources de confiance. Une liste est lue, jamais exécutée, et
elle donne le commit exact de chaque paquet : ce que vous recevez est ce
que son auteur a regardé.

Pour publier la vôtre, faites un dépôt git avec un fichier nommé
`packages`, une entrée par paquet, et une ligne vide entre elles :

```
Package: hello
Version: 1.0
Repo: https://github.com/vous/hello
Commit: les 40 chiffres que donne git rev-parse HEAD
License: MIT
Description: dit bonjour
```

Le dépôt du paquet `hello` a un fichier `hello.fs` à sa racine.

## 12. Éditeurs

Lugforth porte deux éditeurs de texte, pour le terminal et la fenêtre
console.

### ed

`ed fichier.fs` ouvre ou crée un fichier. Le code est coloré.

| Touches | Action |
|---|---|
| flèches, Début, Fin, PageHaut, PageBas | déplacer |
| Ctrl+flèches | par mot |
| Maj+flèches | sélectionner |
| Ctrl+C, Ctrl+X, Ctrl+V | copier, couper, coller |
| Ctrl+Z, Ctrl+Y | annuler, rétablir |
| Ctrl+F, F3 | chercher, chercher la suite |
| Ctrl+G | aller à une ligne |
| Ctrl+S, Ctrl+Q | enregistrer, quitter |
| Ctrl+T | thème de couleurs suivant |

### writhdeck

`writhdeck notes.md` est le même éditeur tourné vers l'écriture : le
texte est replié dans une colonne centrée, Markdown et txt2tags sont
colorés, et la barre d'état compte vos mots et votre progression vers un
objectif quotidien. La touche Échap ouvre son menu : mode concentration
(seul le paragraphe courant est clair), mode Hemingway (pas de retour en
arrière), minuterie, plan des titres, statistiques, remplacement,
sauvegarde automatique. `writhdeck` seul montre un navigateur de
fichiers.

### Blocs

La plus ancienne façon de garder du source Forth est le **bloc** : 1024
caractères dans un emplacement numéroté d'un fichier. `use carres.fb`
choisit le fichier, `1 list` montre le bloc 1, `1 load` l'exécute, et
`blocks-editor` le modifie avec un éditeur plein écran (voir ci-dessous). Les fichiers
sont plus simples, mais les blocs marchent sur toutes les cartes et
c'est ce qu'utilisaient les premiers Forth.

L'éditeur prend le numéro du bloc comme `list` et `load` :

```
use squares.fb
1 blocks-editor         \ modifie le bloc 1
blocks-editor           \ le dernier bloc affiché (pile vide)
```

Un bloc fait 16 lignes de 63 caractères. `^S` enregistre, `^Q` quitte,
`PgUp` et `PgDn` changent de bloc, `^G` va à un bloc par son numéro, `^L`
enregistre et charge le bloc, `^X` coupe une ligne, `^C` la copie, `^V` la
colle, `^N` ouvre une ligne vide, `^T` active ou coupe l'insertion et `^U`
rétablit le bloc tel qu'il a été enregistré. `blocks-editor 1` marche
aussi.

## 13. Dessin, son et jeux

Trois familles de mots, du plus simple au plus riche : dessiner et jouer
directement à l'invite, écrire un petit programme avec sa propre
fenêtre, ou lancer l'un des jeux fournis avec Lugforth. Tous utilisent
les mots `gfx` : ce qu'on apprend à l'invite est ce que les jeux
emploient.

### Dessiner à l'invite

Tapez `graphic` une fois, puis dessinez comme sur un micro 8 bits : le
dessin apparaît aussitôt, sous le texte. `gfx` tapé à l'invite le fait
aussi.

    graphic
    red color 200 100 50 30 box
    green color 320 240 60 disc
    cyan color 100 300 70 circle
    yellow color 20 20 300 200 line

![Un dessin fait à l'invite](../images/manual_graphic.png)

La zone de dessin fait 640 par 480 points. Les mots :

| Mot | Effet |
|---|---|
| `red color` | choisir la couleur du crayon (`black white red green blue yellow cyan magenta orange purple pink brown gray`) |
| `$ff8800 color`, `r g b rgb` | toute autre couleur |
| `5 ink` | une couleur par son numéro, de 0 à 15 |
| `x y dot` | un point |
| `x1 y1 x2 y2 line` | une ligne ; `lineto` continue depuis le dernier point |
| `x y w h box`, `x y w h frame` | un rectangle plein, vide |
| `x y r disc`, `x y r circle` | un cercle plein, vide |
| `x y paint` | remplir la zone autour de ce point |
| `cls`, `page` | effacer le dessin, effacer le texte |
| `n graphic-zoom` | montrer le dessin n fois plus grand |

Rien n'empêche de mettre ces mots dans une définition et de l'appeler :
c'est ainsi qu'un programme naît. Un dessin n'est qu'une couleur et
quelques nombres.

### Le son à l'invite

Tapez `sound` dans la fenêtre console (ou `gfx` ailleurs), puis :

    440 300 beep                       \ une note: fréquence en Hz, durée en ms
    s" t140 o4 l8 c d e c e4 g4 r4 >c2" play

`play` lit une mélodie écrite en *MML*, la notation des commandes
musicales des vieux BASIC : les lettres `c d e f g a b` sont les notes,
`#` et `-` les dièsent et les bémolisent, un nombre après une note est
sa durée (4 une noire, 8 une croche), `r` est un silence, `o4` choisit
l'octave (`<` et `>` descendent et montent), `t140` le tempo, `v8` le
volume et `w1` la forme d'onde. Une virgule commence une autre voix, et
toutes les voix jouent ensemble :

    s" t120 o4 l8 e d c d e e e4, o3 l4 c g c g c2" play

La forme du son se choisit avec `square triangle saw noise sine`, et
`adsr ( attaque déclin maintien relâche -- )` donne à chaque note une
enveloppe : `10 80 60 120 adsr` est une corde pincée, `300 0 100 300
adsr` une houle lente. `adsr-off` revient à la note simple et `silence`
arrête tout.

### Un premier programme avec une fenêtre

À l'invite, le dessin est immédiat. Un programme refait la même chose
sans cesse, plusieurs fois par seconde : c'est la *boucle d'images*. Ici
un carré rouge suit les flèches du clavier :

```forth
gfx
3 to zoom  320 240 screen        \ 320 x 240 points, montrés 3 fois plus grands
variable x  variable y   100 x !  100 y !

: move ( -- )
  key-left  pressed? if -2 x +! then
  key-right pressed? if  2 x +! then
  key-up    pressed? if -2 y +! then
  key-down  pressed? if  2 y +! then ;

: draw ( -- )  black color cls  red color x @ y @ 20 20 box  flip ;

: run ( -- )  begin events move draw quit? until close-screen ;
run
```

Quatre idées suffisent : `screen` ouvre la fenêtre, `events` lit le
clavier et la souris une fois par image, les mots de dessin peignent une
image cachée, et `flip` la montre. `pressed?` demande si une touche est
enfoncée (`[char] a pressed?` pour une lettre), `mouse-x` et `mouse-y`
donnent le pointeur, et `quit?` devient vrai quand on ferme la fenêtre.

Aller plus loin ne demande que d'autres mots du même genre : `gfx-image`
charge des images, `gfx-font` dessine du texte en TrueType, `gfx-sound`
joue des échantillons et `gfx-abc` joue des airs écrits en notation ABC.
La liste complète, avec l'effet sur la pile de chaque mot, est dans le
chapitre *Référence des mots gfx*.

### Des jeux à lire et à jouer

Le dossier `examples/games` contient des programmes complets, assez
courts pour être lus. Lancez-en un avec
`lugforth examples/games/gfx_breakout.fs`.

![Casse-briques, 200 lignes de Forth](../images/manual_breakout.png)

| Programme | Quoi |
|---|---|
| `gfx_snake.fs` | Snake, le plus court : le meilleur à lire d'abord |
| `gfx_breakout.fs`, `gfx_tetris.fs`, `gfx_2048.fs` | les classiques |
| `gfx_pacman.fs`, `gfx_digger.fs`, `gfx_loderunner.fs` | jeux d'arcade à sprites |
| `gfx_floe.fs` | un casse-tête de glisse, 24 tableaux trouvés par un solveur |
| `gfx_corridor.fs`, `gfx_dungeon.fs`, `gfx_raycaster.fs` | vues 3D dessinées par le programme lui-même |
| `chess/`, `draughts/`, `reversi/`, `qaranta/`, `hexxataxx/` | jeux de plateau contre l'ordinateur |
| `halebarde/`, `mortelle/`, `ur/` | Halebarde et Gonfanon, Mortelle, le Jeu royal d'Ur (aussi en 3D, `ur/gl_ur.fs`) |
| `zmachine.fs` | joue des aventures textuelles (Infocom, Inform) |
| `fm/gfx_fm.fs` | un synthétiseur que l'on joue avec un clavier MIDI |

La plupart tournent aussi dans le navigateur, avec des boutons tactiles
sur téléphone : cherchez-les sur le site.

## 14. Fenêtres et 3D

### Fenêtres natives

Les mots `ui` construisent de vraies fenêtres avec boutons, menus,
listes, zones de texte et une toile de dessin, avec les éléments du
système. Une fenêtre se décrit de haut en bas, puis `ui-run` l'affiche :

```forth
ui
0 value name   0 value answer
: greet   name ui-text@ answer ui-text! ;
: build
  s" Bonjour" ui-window
    s" Votre nom:" ui-label
    ui-entry to name
    s" Saluer" ['] greet ui-button
    s" " ui-label   ui-last to answer
  s" Fichier" ui-menu[
    s" Quitter" ['] ui-quit ui-item
  ]ui-menu ;
build
ui-run
```

Les mots donnés aux boutons et aux menus (ici `greet`) s'exécutent quand
l'utilisateur clique. Les mêmes mots marchent dans le navigateur, sous
Windows et sous Android sans rien installer ; sous Linux ils demandent
une petite bibliothèque, compilée une fois par `make -C ports/iup`. Le
jeu d'échecs des exemples est écrit ainsi : un plateau dessiné sur une
toile, des menus, des boutons, et un moteur en Forth derrière.

![Les échecs dans une fenêtre ui
(examples/games/chess/ui_chess.fs)](../images/manual_chess.png)

Les autres éléments, les dialogues, la toile et la sauvegarde des
réglages sont dans le chapitre *Fenêtres natives*. Lancez `lugforth
examples/utils/ui_live.fs` pour un petit éditeur où l'on tape du Forth
et où l'on voit le résultat dans une fenêtre.

### La 3D

`opengl` dessine avec la carte graphique, sous Linux et dans la version
web. Un programme fournit un petit *shader* (le code qui colore chaque
point) et une liste de sommets. Celui-ci dessine un triangle orange :

```forth
opengl

: vs r|
layout(location = 0) in vec2 place;
void main() { gl_Position = vec4(place, 0.0, 1.0); }
| ;
: fs r|
out vec4 color;
void main() { color = vec4(1.0, 0.6, 0.1, 1.0); }
| ;

create triangle  -0.8e sf, -0.8e sf,  0.8e sf, -0.8e sf,  0e sf, 0.8e sf,
create black  0e sf, 0e sf, 0e sf, 1e sf,

: demo ( -- )
  400 400 gl-screen
  vs fs gl-program gl-use
  triangle 24 gl-buffer drop
  0 2 8 0 gl-pointer
  begin events  black gl-clear  0 3 gl-triangles  gl-flip
  key-esc pressed? quit? or until
  gl-close ;
demo
```

![Le triangle](../images/manual_triangle.png)

Le chargement de modèles `.obj`, les matrices et les textures sont
décrits dans le chapitre *3D : les mots `opengl`*.

## 15. Au-delà du PC

Le même Forth tourne sur de petites machines. Chacune a un README dans
le dossier `ports` des sources avec les étapes exactes ; voici ce qu'il
faut en attendre.

**Android.** L'APK a un écran d'accueil à trois versions : le terminal
(la version web), les jeux SDL2, et les fenêtres natives `ui`. Les
exemples sont copiés dans un dossier que l'on peut modifier. Une barre de clavier donne Tab, les flèches et Ctrl.

**Termux (Android).** `sh ports/termux/install.sh`, dans un clone des
sources, construit Lugforth sur le téléphone. Avec l'application
Termux:GUI les mots `ui` fonctionnent, et `lugforth-games` liste les jeux
en fenêtres, dont le Jeu royal d'Ur et Mortelle.

**Dans une page web.** Tout le système, invite comprise, tourne dans le
navigateur, et les jeux aussi, avec des commandes tactiles sur
téléphone. Les cellules y font 32 bits au lieu de 64, ce qui ne compte
que pour les très grands nombres.

**Raspberry Pi, sans Linux.** Lugforth peut démarrer seul sur un
Raspberry Pi 3 (le Pi 4 est prévu mais moins testé) : il dessine à
l'écran, lit le clavier et la souris, joue du son, et garde ses fichiers
sur la carte SD. `make -C ports/rpi run` l'essaie d'abord sous QEMU sur
un PC. Alt+F1 à Alt+F4 ouvrent quatre terminaux indépendants.

**PC, sans système d'exploitation.** Un programme UEFI sur une clé USB
FAT : démarrez le PC sur la clé (F12 sur beaucoup de machines) et vous
avez l'invite, les mots `gfx`, `include` et les éditeurs. `make -C
ports/efi usb` construit l'image de la clé.

**DOS.** `lugforth.exe` pour un 386 ou mieux, avec graphismes, souris et
son Sound Blaster : les jeux tournent. Essayé sous DOSBox.

**ESP32.** La version ESP32, compilée et envoyée avec l'IDE Arduino,
donne une invite sur la liaison série à 115200 bauds, un petit système
de fichiers en flash (`/spiffs`), un éditeur, et des airs en notation
ABC sur un buzzer.

**Raspberry Pi Pico et Pico 2.** La publication contient un zip avec un
fichier `.uf2` : maintenez BOOTSEL en branchant la carte et copiez le
fichier sur le lecteur qui apparaît. L'invite est sur le port série USB.
Les fichiers survivent à un redémarrage, et des airs jouent sur une
broche.

**Autres cibles.** Une cartouche Game Boy Advance avec un roguelike, un
module pour la console fantasy TIC-80, `lugforth-mini` (la plus petite
version Linux, 110 Ko) et une version statique sans bibliothèque
existent aussi : voir les notes du dépôt.

# Référence

Les chapitres qui suivent listent tous les mots, avec leur effet sur la
pile et une courte description.

* **Les mots fondamentaux par l'exemple** : la pile, l'arithmétique, la
  mémoire, les boucles, le texte, les flottants, chacun avec un exemple
  à taper et sa vraie réponse.
* **Les mots de Lugforth** : chaque mot de chaque vocabulaire.
* **Référence des mots gfx** : dessin, touches, son, images et texte.
* **Fenêtres natives** et **3D** : les mots `ui` et `opengl`.
* **Sous le capot** : un résumé court de la façon dont Lugforth est
  fait, de sa vitesse et d'où il tourne. Les notes détaillées des
  mainteneurs sont dans le dossier `docs/en/dev` du dépôt.

# Les mots fondamentaux par l'exemple

Le Forth s'apprend en essayant. Chaque exemple ci-dessous tient sur une
ligne : tapez-la après l'invite `>` et Lugforth répond sur la ligne
suivante (les réponses montrées viennent d'une vraie exécution). Ce qui
suit `\` n'est qu'un commentaire pour vous. Changez un nombre,
échangez deux mots, cassez tout : la pile ne mord pas.

## La pile

Chaque mot prend ses arguments sur la pile et y laisse ses résultats.
`.s` montre toute la pile sans la modifier : le nombre entre `<>` est le
nombre d'éléments, le sommet est à droite.

```
> 1 2 3 .s                                \ trois nombres empilés
<3> 1 2 3

> 1 2 dup .s                              \ dup copie le sommet
<3> 1 2 2

> 1 2 drop .s                             \ drop jette le sommet
<1> 1

> 1 2 swap .s                             \ swap échange les deux du dessus
<2> 2 1

> 1 2 over .s                             \ over copie le deuxième par-dessus
<3> 1 2 1

> 1 2 3 rot .s                            \ rot amène le troisième au sommet
<3> 2 3 1

> 1 2 3 -rot .s                           \ -rot fait l'inverse
<3> 3 1 2

> 1 2 nip .s                              \ nip retire le deuxième
<1> 2

\ tuck copie le sommet sous le deuxième
> 1 2 tuck .s
<3> 2 1 2

> 1 2 3 4 2swap .s                        \ 2swap échange deux paires
<4> 3 4 1 2

> 1 2 2dup .s                             \ 2dup copie la paire du dessus
<4> 1 2 1 2

\ ?dup ne copie que si ce n'est pas zéro
> 0 ?dup .s
<1> 0

> 5 ?dup .s                               \ ici ce n'est pas zéro
<2> 5 5

> 7 8 9 depth .                           \ depth compte les éléments
3

\ pick copie l'élément de rang n (0 est le sommet)
> 10 20 30 2 pick .
10

\ >r et r> rangent un nombre sur la pile de retour
> : t 1 2 >r 3 r> .s ; t
<3> 1 3 2
```

## Arithmétique et comparaisons

Les nombres sont entiers par défaut. Une comparaison laisse `-1` pour
vrai et `0` pour faux, c'est pourquoi `if` et `and` s'en servent.

```
> 7 3 + .                                 \ addition
10

> 7 3 - .                                 \ soustraction
4

> 7 3 * .                                 \ multiplication
21

> 7 3 / .                                 \ division entière
2

> 7 3 mod .                               \ le reste
1

> 7 3 /mod .s                             \ reste et quotient ensemble
<2> 1 2

\ */ multiplie puis divise, sans dépassement: 10 x 3 / 4
> 10 3 4 */ .
7

> 5 negate .                              \ change le signe
-5

> -5 abs .                                \ valeur absolue
5

> 3 9 min 3 9 max .s                      \ le plus petit et le plus grand
<2> 3 9

> 5 1+ 5 1- .s                            \ ajoute ou retire un
<2> 6 4

> 5 2* 20 2/ .s                           \ double et moitié
<2> 10 10

> 3 4 < .                                 \ 3 est inférieur à 4: vrai
-1

> 3 4 > .                                 \ faux
0

> 3 3 = .                                 \ égal
-1

> 3 4 <> .                                \ différent
-1

> 0 0= .                                  \ 0= teste la nullité
-1

> -3 0< .                                 \ 0< teste la négativité
-1

> 12 10 and .                             \ bit à bit: 1100 et 1010 donne 1000
8

> 12 10 or .                              \ 1100 ou 1010 donne 1110
14

> 12 10 xor .                             \ 1100 xor 1010 donne 0110
6

> 0 invert .                              \ tous les bits inversés
-1

\ décalage à gauche: 1 x 2 quatre fois
> 1 4 lshift .
16

> 256 2 rshift .                          \ décalage à droite: 256 / 4
64

> : t hex 255 . decimal ; t               \ affiche en hexadécimal
FF
```

## Mémoire (variables, constantes, tables)

Une variable donne l'adresse d'une cellule ; `@` la lit, `!` l'écrit.
Une constante ou une valeur donne le nombre lui-même. `create` donne un
nom à la mémoire libre suivante, et `,` y range un nombre.

```
> variable v  5 v !  v @ .                \ ! range, @ lit
5

> variable v  5 v !  3 v +!  v @ .        \ +! ajoute à la cellule
8

\ une constante: le nom donne le nombre
> 10 constant ten  ten 2 * .
20

> 5 value n  n .  8 to n  n .             \ une valeur se change avec to
5 8

\ une table de trois cellules; cells convertit en octets
> create tab 10 , 20 , 30 ,  tab 2 cells + @ .
30

\ allot réserve des octets, c! et c@ travaillent sur un octet
> create buf 4 allot  65 buf c!  buf c@ .
65

\ fill remplit chaque octet
> create b 4 allot  b 4 42 fill  b 3 + c@ .
42

\ votre propre sorte de mot avec create ... does>: ici un tableau
> : array create cells allot does> swap cells + ; 5 array a  9 2 a !  2 a @ .
9
```

## Décisions et boucles

Ces mots s'emploient dans une définition. `if` consomme un indicateur ;
`do` prend la limite et le départ ; `i` est le compteur de boucle.

```
\ if ... else ... then, imbriqués
> : sign dup 0< if drop ." negative" else 0= if ." zero" else ." positive" then then ; -5 sign cr 0 sign cr 3 sign
negative
zero
positive

> : t 5 0 do i . loop ; t                 \ do ... loop compte de 0 à 4
0 1 2 3 4

> : t 10 0 do i . 3 +loop ; t             \ +loop avance par pas de 3
0 3 6 9

\ j est le compteur de la boucle extérieure
> : t 3 1 do 3 1 do j . i . space loop loop ; t
1 1  1 2  2 1  2 2

\ leave sort de la boucle plus tôt
> : t 10 0 do i 5 = if leave then i . loop ; t
0 1 2 3 4

\ begin ... until répète jusqu'à ce que l'indicateur soit vrai
> : t 5 begin dup . 1- dup 0= until drop ; t
5 4 3 2 1

\ begin ... while ... repeat teste au milieu
> : t 1 begin dup 100 < while dup . 2* repeat drop ; t
1 2 4 8 16 32 64

\ case choisit entre des valeurs
> : name case 1 of ." one" endof 2 of ." two" endof ." other" endcase ; 2 name cr 9 name
two
other
```

## Texte

Une chaîne est une adresse et une longueur. `s"` en fabrique une, `type`
l'affiche, `."` affiche un texte directement.

```
\ ." affiche un texte, dans une définition
> : t ." Hello" ; t
Hello

> s" Forth" type                          \ s" puis type
Forth

> s" Forth" nip .                         \ la longueur d'une chaîne
5

\ emit affiche un caractère d'après son code
> 65 emit 66 emit
AB

> char A .                                \ le code d'un caractère
65

> 3 spaces ." x"                          \ spaces affiche des espaces
   x

\ .r affiche un nombre dans un champ de 6
> 42 6 .r
    42

\ /string saute les premiers caractères
> s" hello" 1 /string type
ello

> s" abc" s" abd" compare .               \ compare donne -1, 0 ou 1
-1

\ parcourir une chaîne caractère par caractère
> : t s" abc" 0 do dup i + c@ emit loop drop ; t
abc
```

## Nombres à virgule flottante

Les nombres réels ont leur propre pile. Un nombre est réel s'il porte un
`e` : `2e`, `1.5e`. `s>f` convertit un entier, `f>s` revient, et `f.`
affiche.

```
> 2e 3e f+ f.                             \ addition réelle
5.000000

> 1e 3e f/ f.                             \ division réelle
0.333333

> 2e fsqrt f.                             \ racine carrée
1.414213

\ convertir des entiers, puis diviser
> 10 s>f 4 s>f f/ f.
2.500000

> 7.9e f>s .                              \ f>s supprime les décimales
7
```

## Fabriquer vos propres mots

Une définition n'est qu'un début : le Forth permet de créer de nouvelles
sortes de mots, de choisir un comportement plus tard, ou d'écrire des
mots qui écrivent du code.

```
> : sq dup * ; 5 sq .                     \ une définition simple
25

\ recurse permet à un mot de s'appeler lui-même: 5 x 4 x 3 x 2 x 1
> : fact dup 1 > if dup 1- recurse * then ; 5 fact .
120

\ create ... does>: chaque mot fabriqué garde son propre compte
> : counter create 0 , does> dup @ 1+ dup rot ! ; counter n  n . n . n .
1 2 3

\ :noname fabrique un mot sans nom; execute l'exécute
> :noname 3 3 + . ; execute
6

\ ' trouve un mot, execute l'exécute: ici +
> 2 3 ' + execute .
5

\ defer fabrique un mot dont l'action se choisit plus tard avec is
> defer greet  : hello ." Hello" ; ' hello is greet  greet
Hello

\ immediate et postpone: votre propre nom pour if
> : si postpone if ; immediate  : t 1 si ." yes" then ; t
yes

\ variables locales, nommées au lieu d'être jonglées sur la pile
> : area { w h -- a } w h * ; 3 4 area .
12

\ evaluate interprète une chaîne comme si on l'avait tapée
> s" 2 3 +" evaluate .
5
```

## Regarder à l'intérieur

Le Forth est ouvert : on peut demander comment un mot est fait et
regarder la mémoire.

```
\ see montre comment un mot est défini
> : sq dup * ; see sq
: sq 
    DUP * 
;

\ dump montre les octets: le nombre de gauche est l'adresse, elle varie
> create d 65 c, 66 c, 67 c,  d 3 dump
134682232 65 66 67
```

## Pour continuer

Chaque mot du système, avec son effet sur la pile, est dans le chapitre
*Les mots de Lugforth*. `see nom` montre comment un mot est défini, et
`words` liste les mots utilisables. D'autres exemples, dans le même
esprit, se trouvent dans *Forth is Fun* :
<https://gitlab.com/garvalf/forth-is-fun/>.

# gfx : graphisme, touches et son (SDL2 sous POSIX)

*Traduction française de [docs/en/07_GFX.md](../en/07_GFX.md) (la version
anglaise fait foi).*

Fenêtres, dessin, clavier, souris, images, texte et son pour les jeux,
grâce aux bibliothèques partagées de SDL2. Rien n'est lié dans
`lugforth` : les bibliothèques sont ouvertes à l'exécution (`dlopen`) la
première fois qu'on s'en sert.

```forth
gfx                          \ charge, gfx devient votre vocabulaire
3 to zoom  320 240 screen     \ 320x240 pixels logiques, montrés 3 fois plus gros
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

Exemples : `gfx_demo.fs` (visite des mots), `gfx_breakout.fs` (un jeu,
environ 200 lignes), `gfx_drums.fs` (boîte à rythmes de 16 pas),
`fm/gfx_fm.fs` (synthétiseur FM à deux opérateurs, entrée MIDI, gardé
hors de l'interpréteur : voir `fm/README.md`), `gfx_pianoroll.fs` (piano
roll avec lecture par soundfont et export en `.mid` et ABC, POSIX
seulement), `gfx_roguelike.fs` (planche de tuiles, avec musique),
`gfx_3d.fs` (cube, pyramide et octaèdre en fil de fer qui tournent),
`gfx_2048.fs` (2048 avec une animation de glissement, `--no-anim` la
coupe ; chiffres dessinés à partir d'un bitmap 3x5),
`pinball/pinball.fs` (un flipper dans le style de Night Mission,
physique en virgule fixe). Le casse-briques, les percussions, le
synthétiseur FM et le roguelike tournent aussi dans le navigateur.

`gfx` s'appelait d'abord `sdl2` ; les anciens noms marchent toujours
(voir [Noms](#noms)). Les mêmes mots courts tournent sans SDL sur les
cartes, sous DOS et sur le web.

Tous les mots : [09_GFX-words.md](09_GFX-words_fr.md). Les mots courts
existent aussi dans la version web, voir
[08_GFX-web.md](08_GFX-web_fr.md).

## Noms

Les chargeurs ont des noms neutres, car les mots tournent avec ou sans
SDL. Chaque ancien nom marche toujours et fait la même chose :

| Chargeur | Ancien nom | POSIX, Windows, macOS | Cartes (Pi, PC) et DOS | Web |
|---|---|---|---|---|
| `gfx` | `sdl2` | charge SDL2 : fenêtre, dessin, touches, souris, bips | le framebuffer, les mêmes mots | le canvas, les mêmes mots |
| `gfx-image` | `sdl2-image` | charge SDL2_image : images depuis des fichiers | `gfx` : les images sont intégrées au noyau | `gfx` : images par URL |
| `gfx-font` | `sdl2-ttf` | charge SDL2_ttf : polices TrueType | `gfx` : `load-font` agrandit la police 8x8 intégrée | absent (pas de mots de texte) |
| `gfx-sound` | `sdl2-mixer` | charge SDL2_mixer : fichiers son, musique, soundfont | `gfx` : pas de fichiers, le synthétiseur seul | `gfx` : pas de MIDI ni de soundfont |
| `gfx-abc` | `sdl2-abc` | airs en notation ABC, par le mixeur | pareil, par le synthétiseur | pareil, par WebAudio |

Un programme qui dit `gfx gfx-font` tourne donc aussi bien sous Linux
que sur un Pi. Les noms bruts des bibliothèques C (`SDL_Init`,
`TTF_OpenFont`, `Mix_PlayMusic`...) gardent leurs noms SDL, sous POSIX
seulement.

## Paquets

| Chargeur      | Bibliothèque nécessaire | Paquet Debian/Ubuntu   | Ajoute                      |
|---------------|----------------------|------------------------|-----------------------------|
| `gfx`        | libSDL2-2.0.so.0     | `libsdl2-2.0-0`        | fenêtre, dessin, entrées, bips |
| `gfx-image`  | libSDL2_image-2.0.so.0 | `libsdl2-image-2.0-0` | sprites (PNG, JPG, BMP...)  |
| `gfx-font`    | libSDL2_ttf-2.0.so.0 | `libsdl2-ttf-2.0-0`    | texte avec polices TrueType |
| `gfx-sound`  | libSDL2_mixer-2.0.so.0 | `libsdl2-mixer-2.0-0` | fichiers son, musique, mixage, soundfont |
| `gfx-abc`    | (`gfx-sound`, et une soundfont pour le MIDI) | `fluid-soundfont-gm` ou votre propre `.sf2` | airs en notation ABC |

Retaper un chargeur remet `gfx` au sommet. Tous les mots ci-dessous
vivent dans le vocabulaire `gfx`, avec les noms C bruts (`SDL_Init`,
...) pour tout ce qui n'a pas de mot court. `gfx` est aussi l'endroit
où vont vos définitions.

## Mots courts (`gfx`)

Écran : `screen ( w h -- )`, `close-screen`, `zoom` (valeur, à fixer
avant `screen`), `title ( a n -- )`, `fullscreen ( f -- )`,
`cursor ( f -- )`, `width`, `height`.

Sur une console texte Linux (ni X ni Wayland), SDL2 dessine avec son
pilote KMSDRM ; les fenêtres, le clavier et la souris marchent, et
`flip` dessine une flèche pour la souris. Il faut être dans le groupe
`input`, et `SDL_VIDEODRIVER` est choisi par SDL (ou mettre
`SDL_VIDEODRIVER=kmsdrm`). Détails et pièges : `docs/en/dev/PORTS.md`.

Couleurs : `color ( $rrggbb -- )`, `rgb ( r g b -- )`,
`rgba ( r g b a -- )`, `alpha ( a -- )`, et les couleurs nommées
`black white red green blue yellow cyan magenta orange purple pink brown gray`
(`red color`), et `ink ( n -- )`, une couleur par son numéro de 0 à 15
(0 noir, 1 rouge, 2 vert, 3 jaune, 4 bleu, 5 magenta, 6 cyan, 7
blanc...).

Dessin : `cls`, `dot ( x y -- )`, `line ( x1 y1 x2 y2 -- )`,
`box ( x y w h -- )`, `frame ( x y w h -- )`, `hline ( x y w -- )`,
`disc ( cx cy r -- )`, `circle ( cx cy r -- )`, `flip`,
`pixel@ ( x y -- $rrggbb )`.

Pixels depuis la mémoire : `draw-pixels ( a w h x y dw dh -- )` dessine
w x h pixels de 32 bits (`$rrggbb`, comme les écrit `l!`) depuis
l'adresse a, étirés à dw x dh en x y ;
`draw-indexed ( a w h pal x y dw dh -- )` prend un octet par pixel, le
numéro d'une couleur dans les cellules en pal (une palette de
`$rrggbb`). Une image entière dessinée en mémoire est montrée d'un coup
(ainsi font les mots de TIC-80 ci-dessous).
`draw-indexed-key ( a w h pal key x y dw dh -- )` laisse transparente la
couleur numéro key, pour poser une seconde couche sur la première ;
`draw-pixels-blend` (POSIX) garde l'octet alpha de `$aarrggbb`.

Boucle d'image : `events` (à appeler une fois par image), `quit?`,
`quit!`, `wait`, `ticks ( -- ms )`, `delay ( ms -- )`, `dt` (ms prises
par la dernière image).

Entrées : `pressed? ( key -- f )` avec `[char] a`, `key-left key-right
key-up key-down key-space key-enter key-esc key-tab key-backspace`,
`LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`, `mouse-x`, `mouse-y`,
`last-key`, `wheel`, `typed` (le prochain caractère tapé, pour une
invite dans la fenêtre), `unpress`. Mêmes noms et même sens que
l'interface graphique générique. `scan? ( scancode -- f )` dit si une
touche est tenue d'après sa place sur le clavier (code de balayage SDL :
4 est la touche A d'un QWERTY, 20 est Q...), quelle que soit la
disposition : servez-vous-en pour un piano ou une rangée de touches de
type WASD qui ne doit pas bouger sur un clavier AZERTY. `pad-button? (
player button -- f )` : bouton 0 à 7 (haut, bas, gauche, droite, A, B,
X, Y) de la manette 0 à 3, le stick gauche comptant comme les flèches
(manettes de jeu de SDL, Gamepad API du navigateur ; pas dans le binaire
statique, construit sans manettes).

Bips (aucune bibliothèque au-delà de libSDL2) : `beep ( freq ms -- )`
met une tonalité en file, donc plusieurs `beep` de suite jouent une
mélodie. `wave` fixe la forme (0 carré, 1 triangle, 2 dent de scie, 3
bruit, 4 sinus), comme `color` fixe la couleur : `1 wave`, ou les mots
`square triangle saw noise sine`. `beep-volume ( n -- )` et
`pitch-drop ( n -- )` fonctionnent de la même façon ; relisez un réglage
avec `wave@`, `beep-volume@`, `pitch-drop@`. `to wave` marche toujours.
Aussi `silence`, `beeping?`. Des échantillons calculés par le
programme : `audio-queue ( a n -- )` joue n échantillons de 16 bits
(mono, 44100 Hz) après ceux déjà en file, `audio-queued ( -- n )` dit
combien attendent (le son de TIC-80 ci-dessous s'en sert).

`play ( a n -- )` met en file des notes écrites en MML (Music Macro
Language, le `PLAY` des BASIC du MSX, de GW-BASIC et de QBasic) :
`s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play`.

| Commande | Signification |
|---|---|
| `c d e f g a b` | une note ; `#` ou `+` après elle la diésie, `-` la bémolise |
| un nombre après une note | sa durée : 4 noire, 8 croche, 1 ronde ; un point ajoute la moitié (`c4.`) |
| `r` ou `p` | un silence (même syntaxe de durée) |
| `o4` | l'octave, 0 à 8 ; `o4 c` est le do du milieu (262 Hz) |
| `<` `>` | une octave plus bas, plus haut |
| `l8` | la durée par défaut |
| `t120` | le tempo, en noires par minute |
| `n49` | une note par son numéro : n1 est le do le plus grave (octave 0), n49 est le do du milieu ; n0 est un silence |
| `&` | lie une note à la suivante de même hauteur : `c4&c8` |
| `v8` | le volume, 0 à 15 (il fixe `beep-volume`) |
| `w1` | l'onde, comme `1 to wave` (ne fait pas partie du MML habituel) |

Les espaces sont libres ; les réglages restent d'un `play` au suivant.
Différences avec les dialectes : la numérotation des octaves est celle
du MSX (`o4 c` est le do du milieu ; vérifiez un air écrit pour un autre
dialecte, ils diffèrent) ; pas d'accords, pas de modes `m` (legato,
staccato) et pas de `x` (jouer une variable chaîne). Cela marche à
l'invite après `gfx` (la fenêtre console, les cartes, la page web).

Plusieurs voix : une virgule dans la chaîne commence une autre voix, et
les voix démarrent ensemble (`s" o4 e d c d e e e2, o3 c1 g1" play`). 4
voix au plus, 512 notes chacune ; chaque voix commence avec l'octave, la
durée, le tempo, l'onde et le volume avec lesquels le `play` a démarré.
Sous Linux les voix sont mélangées dans un seul tampon et mises en file
entières (donc un air très long demande un instant de préparation) ; sur
les cartes chaque voix a sa propre file ; sur la page web les notes de
chaque voix sont programmées à partir du même instant.

Enveloppe : `adsr ( attack decay sustain release -- )` (ms, ms,
pourcentage, ms) façonne chaque `beep` et chaque note de `play` ; le
relâchement est la fin de la note, il ne s'y ajoute pas. `adsr@` lit les
valeurs, `adsr-off` supprime l'enveloppe (le défaut). Les coups et les
airs ABC ne sont pas touchés.

Coups : `drum-hit ( freq ms -- )` démarre aussitôt et joue par-dessus
les autres sons (8 à la fois), en s'éteignant ; `pitch-drop`
(pourcentage) fait tomber la hauteur, assez pour une grosse caisse.
Appelez `flip` ou `delay` régulièrement, comme le fait une boucle de
jeu. Utilisez `beep` ou `drum-hit` dans un programme, pas les deux.

## Images (`gfx-image`)

`load-image ( a n -- img )`, `free-image`, `image-size ( img -- w h )`,
`draw ( img x y -- )`, `draw-size ( img x y w h -- )`,
`draw-part ( img sx sy sw sh x y w h -- )` pour les planches de sprites,
`image-alpha`, `image-tint`. Chargez les images après `screen`. Un nom
avec des dossiers qui n'est pas trouvé est réessayé sans eux, donc
`s" examples/tiles.png" load-image` marche aussi depuis `examples/`.

`load-image` prend le nom d'un fichier (PNG, JPG, BMP...) et laisse un
nombre, l'image : gardez-le dans une `constant` ou une `value`, et
donnez-le aux mots qui dessinent. Depuis le haut des sources :

```forth
gfx-image
400 300 screen
s" docs/images/lugforth_logo.png" load-image constant logo
logo image-size . .                        \ 96 96
$202040 color cls
logo 10 10 draw                            \ à sa taille, coin en 10 10
logo 150 10 192 192 draw-size              \ deux fois plus grand
logo 23 14 49 38  10 150 98 76 draw-part   \ un morceau: le nom, x2
flip
```

Rien ne s'affiche avant `flip`, comme pour les autres mots de dessin.
Dans un jeu, redessinez les images à chaque image du jeu, après `cls`.
`free-image` rend la mémoire quand l'image ne sert plus. Un nom
illisible s'arrête sur l'erreur de SDL ; `try-image` laisse 0 à la
place.

## Texte (`gfx-font`)

`load-font ( a n pt -- font )`, `font ( font -- )`, `free-font`,
`text ( x y a n -- )` dans la couleur courante,
`text-size ( a n -- w h )`.

## Son (`gfx-sound`)

`load-sound ( a n -- snd )`, `play ( snd -- )`, `free-sound`,
`sound-volume`, `stop-sounds`, `sounds-playing`,
`load-music ( a n -- mus )`, `music ( mus -- )` (en boucle),
`music-once`, `stop-music`, `music-volume`, `music?`, `free-music`. Les
sons qui se chevauchent sont mélangés.

Fichiers de musique : OGG, MP3, FLAC, Opus, WAV, MOD et MIDI, dans la
mesure où votre SDL2_mixer a les décodeurs. Le MIDI demande une
soundfont : `soundfont ( a n -- )` fixe un `.sf2` ou `.sf3`
(`soundfont?` renvoie un indicateur au lieu de lever une exception). Le
nom est essayé tel quel, puis dans le dossier courant, puis dans le
dossier du script, donc `s" mygame.sf2" soundfont` trouve un fichier à
côté du programme. Sans soundfont, FluidSynth utilise celle du système
s'il y en a une.

## Airs (`gfx-abc`)

Les airs écrits en [notation ABC](https://abcnotation.com/), un format
texte pour les mélodies, peuvent être joués avec la soundfont. Tapez
`gfx-abc` une fois (il charge `gfx-sound` si besoin). Comme l'ABC
emploie la barre verticale, écrivez l'air avec `r~ ... ~`, une chaîne
multiligne qui se termine à un tilde :

```forth
sdl2-abc
s" gm.sf2" soundfont?  drop        \ facultatif, une soundfont à côté du programme
: tune r~ X:1
T:Scale
M:4/4
L:1/4
Q:1/4=120
K:C
%%MIDI program 0
C D E F | [CEG]2 z2 |
~ ;
tune abc-play                      \ une fois; abc-loop répète; tune-stop arrête
```

`abc ( a n -- )` lit l'air ; `tune-play`, `tune-loop`, `tune-stop` et
`tune-playing?` le jouent ; `abc-play` et `abc-loop` font les deux.
Après `abc` on peut changer `tune-bpm` et `tune-program` (instrument
General MIDI), lire `tune-ms` et `tune-notes`, ou écrire un fichier MIDI
avec `tune-save`.

Compris : `K:` `L:` `M:` `Q:` et `%%MIDI program n` ; notes,
altérations, marques d'octave, durées, silences, accords, liaisons,
rythme brisé, nolets, barres de mesure. Ignorés : symboles d'accords,
décorations, appoggiatures, commentaires, paroles. Non gérés : reprises,
plusieurs voix, changements de tempo. 1024 notes au plus. La version web
a les mêmes mots avec un synthétiseur simple.

## Fenêtre console (`sdl2_console.fs`)

Dans la fenêtre console, `graphic` fait marcher les mots de dessin à
l'invite (`0 0 100 100 line`) : une texture de 640x480 les reçoit,
dessinée sous le texte depuis son coin en haut à gauche ; `cls`
l'efface, `flip` redessine la fenêtre. Elle est montrée un nombre entier
de fois sa taille, pour que ses pixels restent nets : autant de fois que
la fenêtre en contient, ou `n graphic-zoom` (`2 graphic-zoom`, 0 pour
automatique ; ce qui dépasse est coupé). Une fenêtre plus petite que le
dessin le réduit. `w h graphic-size` fixe la taille de la texture (16 à
4096).
Un programme qui
appelle `screen` y met fin. Le crayon est sauvegardé et restauré autour
de chaque redessin.

`w h screen` tapé à l'invite de la fenêtre console (pas lancé par un
programme chargé avec `include` ou depuis le menu) fait comme `w h
graphic-size` : sa propre fenêtre serait couverte par le texte à la
touche suivante, alors la console reprend la fenêtre, et les mots de
dessin tapés ensuite dessinent sous le texte, comme dans l'exemple des
images plus haut. `cls` y efface la couche en transparent : le texte
reste lisible, et la couleur de `cls` ne se voit pas.

`n graphic-paper` donne un fond au dessin : le `cls` suivant le remplit
de cette couleur au lieu de l'effacer en transparent (`4 graphic-paper
cls` : papier bleu ; `-1 graphic-paper` revient au transparent, le
défaut). Rien ne change avant le `cls` suivant.

`fg bg console-colors` fixe les couleurs du texte et du fond de la
fenêtre console, comme `SCREEN 7,4` dans le BASIC du Thomson TO7 : `7 4
console-colors` écrit en blanc sur bleu. Un nombre de 0 à 15 est une
couleur de `ink` (0 noir, 1 rouge, 2 vert, 3 jaune, 4 bleu, 5 magenta, 6
cyan, 7 blanc, puis 8 gris à 15 gris clair), tout autre est `$rrggbb`
(`$ffb000 0 console-colors`), et -1 garde une couleur telle quelle (`-1
1 console-colors` : fond rouge). Il est trouvé à l'invite nue, sans
`graphic` avant ; le texte déjà écrit prend les nouvelles couleurs,
ainsi que ce que la couche de dessin laisse transparent. Avec le menu
(`desktop`), les couleurs sont gardées dans `lugforth.ini` comme celles
du menu Couleurs. Sur Android le même mot marche (même code, pas essayé
sur le téléphone), mais rien ne garde les couleurs pour le démarrage
suivant.

`lugforth --gui [fichier.fs]` ouvre une fenêtre console (`type` et `key`
vont vers une fenêtre SDL). Le code fait partie du binaire : `gui-load`
le charge, puis `desktop console` le démarre (Android utilise
`gui-load smooth-font console`). Sans SDL2 ou sans écran, `--gui` le dit
et garde le terminal.

Le menu est caché : le bouton en haut à droite, ou F10, le montre (un
clic droit sur le menu ouvert le ferme ; un clic droit sur le bouton
cache le bouton, et à sa place le montre de nouveau) (Examples,
seulement quand le dossier contient des fichiers `.fs`, View, Colors,
Font, Help). Examples liste les fichiers `.fs` de `LUGFORTH_EXAMPLES`
(par défaut : le dossier courant). Colors a un sélecteur de couleur pour
le texte et pour le fond (un carré de saturation et de luminosité, une
bande de teintes, la valeur hexadécimale) et quelques thèmes.
Alt+Entrée, ou View, bascule le plein écran. Font liste les polices
TrueType et OpenType à chasse fixe trouvées dans `/usr/share/fonts`,
`~/.local/share/fonts` et `~/.fonts` (la molette fait défiler un long
menu). View a aussi More margin et Less margin (`margin=` dans le
`.ini`, en pixels). Aussi : sélection à la souris (copiée), clic du
milieu ou Ctrl+V pour coller, molette ou Page préc./Page suiv. pour
remonter, Ctrl+molette, Ctrl +/-, Ctrl 0 pour la taille du texte. ASCII
seulement.

Les réglages sont gardés dans `lugforth.ini` dans
`~/.config/lugforth` (ou `LUGFORTH_HOME`) :

```
size=15
fg=D2D2D2
bg=000000
font=/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf
margin=12
fullscreen=Alt+Enter
```

`fullscreen=` est la touche du plein écran : `Alt+Enter`, `F11`,
`Ctrl+Shift+F`...

`font=` l'emporte sur `LUGFORTH_FONT`, puis DejaVu Sans Mono et d'autres
polices courantes du système. `ports/posix/sdl2_console_tests.fs` teste
les réglages (pilotes factices, comme les autres tests SDL).

## Mots de TIC-80 (`gfx-tic80`)

`gfx-tic80` charge les mots de la console imaginaire TIC-80 dans le
vocabulaire `tic80`, par-dessus `sdl2`, pour qu'une cartouche écrite
pour le Forth de Lugforth dans TIC-80 (`ports/tic80`) tourne aussi ici
dans une fenêtre. Sur la page web les mots sont les mêmes : taper une
cartouche à l'invite de `terminal.html`, ou faire `include` d'un fichier
que la page sert (`ports/web/BUILD` copie les fichiers dans `out/web`).

```forth
gfx-tic80
include jeu.fth   \ une cartouche écrite pour TIC-80
tic80-run          \ BOOT une fois, puis TIC 60 fois par seconde; Échap arrête
```

`lugforth jeu.fth` fait tout cela pour une cartouche de TIC-80, reconnue
au `script: forth` que TIC-80 écrit dans son en-tête : `gfx-tic80`, le
fichier, puis `tic80-run`. Une cartouche peut aussi le faire elle-même,
comme `tic80_hello.fth`, pour que `include` seul la lance : `[DEFINED]
gfx-tic80 [IF] gfx-tic80 [THEN]` en tête, `[DEFINED] tic80-run [IF]
tic80-run [THEN]` à la fin (TIC-80 n'a aucun des deux mots et saute les
deux) ; `lugforth` ne la lance alors pas une seconde fois.

Les noms et les effets de pile sont ceux de `ports/tic80/api.h` (le
binding pForth qu'avait TIC-80), le dernier argument au sommet : `CLS (
color -- )`, `PIX ( x y -- color )`, `PIX! ( x y color -- )`, `LINE ( x0
y0 x1 y1 color -- )`, `RECT` et `RECTB ( x y w h color -- )`, `CIRC` et
`CIRCB ( x y r color -- )`, `ELLI` et `ELLIB ( x y a b color -- )`,
`TRI` et `TRIB ( x1 y1 x2 y2 x3 y3 color -- )`, `PAINT ( x y color
border -- )` (border -1 : la zone de même couleur), `CLIP ( x y w h --
)`, `CLIP0`, `PRINT ( a n x y color fixed scale alt -- width )` avec la
police de TIC-80, `TRACE ( a n color -- )`, `SPR ( id x y colorkey scale
flip rotate w h -- )` (colorkey -1 : aucune ; flip 1 en miroir, 2 à
l'envers ; rotate 1 à 3 quarts de tour), `MAP ( cellx celly cellw cellh
sx sy colorkey scale -- )`, `MGET ( x y -- tile )`, `MSET ( x y tile --
)`, `FGET ( id flag -- f )`, `FSET ( id flag f -- )`, `BTN ( id -- f )`,
`BTNP ( id hold period -- f )`, `BTNR ( id -- f )`, `KEYPRESSED`, `KEYP`
et `KEYR` (codes de touche 1 à 94 de TIC-80), `MOUSE ( -- x y left
middle right scrollx scrolly )`, `TIME ( -- ms )`, `TSTAMP ( -- s )`
(pas sur le web), `EXITGAME`, `PMEM ( index -- n )` et `PMEM! ( n index
-- )` (en mémoire seulement, pas gardés dans un fichier).

Les autres mots de l'API sont là aussi : `PEEK ( addr bits -- n )`,
`POKE ( addr n bits -- )` (bits 8, 4, 2 ou 1), `PEEK1` `PEEK2` `PEEK4 (
addr -- n )`, `POKE1` `POKE2` `POKE4 ( addr n -- )`, `MEMCPY ( dst src
size -- )`, `MEMSET ( dst value size -- )`, `VBANK ( bank -- previous
)`, `SYNC ( mask bank tocart -- )`, `RESET`, `FONT ( a n x y chromakey
cw ch fixed scale alt -- width )` (les caractères sont les sprites 256
à 511), `TTRI ( x1 y1 x2 y2 x3 y3 u1 v1 u2 v2 u3 v3 texsrc colorkey z1
z2 z3 depth -- )` (texsrc 0 les tuiles, 1 la carte, 2 l'autre banque),
`RRECT` et `RRECTB ( x y w h color radius exponent -- )`, `SFX ( id
note octave duration channel volume speed -- )` (note -1 : la note de
l'effet ; duration -1 : jusqu'à l'arrêt ; id -1 arrête la voie),
`MUSIC ( track frame row loop sustain tempo speed -- )` (track -1
arrête), `FFT` et `FFTS ( start end -- n )` (toujours 0 ici : pas
d'entrée sonore).

La mémoire de TIC-80 est là, à ses adresses, donc les POKE habituels
marchent : l'écran à partir de 0 (deux pixels par octet, celui de gauche
dans les quatre bits du bas), la palette en `$3FC0`, la table de
couleurs en `$3FF0` (une couleur dessinée en devient une autre), la
couleur transparente de la banque 1 en `$3FF8`, le décalage de l'écran
en `$3FF9`, les tuiles et sprites en `$4000`, la carte en `$8000`, les
manettes, la souris et les touches en `$FF80` (écrits à chaque image),
les registres du son en `$FF9C`, les ondes, effets, motifs et pistes à
partir de `$FFE4`, `PMEM` en `$14004`, les drapeaux en `$14404`, la
police en `$14604` (`PRINT` la lit). `VBANK 1` dessine sur un second
écran montré par-dessus le premier, sans sa couleur transparente.

L'écran fait 240x136, montré 3 fois sa taille, dans les 16 couleurs de
SWEETIE-16 ; les couleurs sont des nombres de 0 à 15. Les boutons du
joueur 1 sont les flèches et Z X A S, par leur place sur un clavier
QWERTY comme dans TIC-80 ; les manettes 1 à 4 sont les joueurs 1 à 4
(boutons 0 à 31). Tant que `tic80` est dans l'ordre de recherche, ses
`CLS` et `LINE` cachent ceux de `sdl2` (Forth ignore la casse), et les
mots de la cartouche vont dans `tic80`.

Les sections qu'une cartouche porte dans ses commentaires (`\ <TILES>`
... `\ </TILES>`) sont lues pendant l'inclusion du fichier : `TILES`
(tuiles 0 à 255), `SPRITES` (256 à 511), `MAP`, `FLAGS`, `PALETTE` (la
ligne 000 pour les deux banques, 001 pour la banque 1), `WAVES`, `SFX`,
`PATTERNS`, `TRACKS` et `SCREEN` ; les banques 1 à 7 (`<TILES1>`...)
sont sautées. C'est le `\ ` de `tic80` qui les lit : la cartouche doit
être incluse avec `tic80` dans l'ordre de recherche (après
`gfx-tic80`) ; une cartouche qui se lance elle-même appelle `tic80-run`
après ses sections.

`tic80-run` garde une copie de la mémoire telle que chargée : `RESET` y
revient (`PMEM` gardée) et relance `BOOT`, `SYNC` en copie des parties
(banque 0 seulement). À chaque image les registres du son sont remplis
(la musique, puis les effets), `TIC` tourne, les quatre voies jouent un
soixantième de seconde, et l'écran dessiné en mémoire est montré entier
par `flip` (`draw-indexed`, et `draw-indexed-key` pour la banque 1).

Absents : le segment de blit de `$3FFC` (`SPR` et `FONT` prennent
toujours 4 bits par pixel), la police alternative de `PRINT`, le remap
de `MAP`, la bordure autour de l'écran, la stéréo (le son est mono), les
rappels `SCN`, `BDR`, `OVR`. Les démos de TIC-80 en Forth
(`demos/forthdemo.fth`, `demos/bunny/forthmark.fth`) tournent telles
quelles.

## Limites

* Les appels ne passent que des entiers et des pointeurs : pas de
  flottants ni de structures par valeur (`SDL_RenderCopyEx`,
  rotation...).
* Pas de rappels de C vers Forth : l'audio utilise des files (`beep`,
  `drum-hit`) ou le mixer.
* Les positions de la souris sont en pixels logiques, quel que soit le
  `zoom`.
* `pressed?` lit l'état tenu une fois par `events` ; un appui plus court
  qu'une image est manqué.
* Les noms ignorent la casse, donc la fonction `SDL_Quit` est liée sous
  le nom `sdl-shutdown` ; `SDL_QUIT` est la constante d'événement.

## Tests

Ils demandent les bibliothèques, donc `ninja posix` ne les lance pas :

```sh
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_tests.fs
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth lib/tic80_tests.fs
```

Pareil pour `sdl2_media_tests.fs` (depuis le haut des sources : il
charge `docs/images/lugforth_logo.png`) et `sdl2_abc_tests.fs`.

# Mots courts gfx pour le web

*Traduction française de [docs/en/08_GFX-web.md](../en/08_GFX-web.md) (la
version anglaise fait foi).*

La version web a les mêmes mots courts `gfx` que la version Linux
([07_GFX.md](07_GFX_fr.md)), dessinés sur un canevas HTML. Un jeu écrit
avec eux tourne sans changement dans les deux :
`examples/games/gfx_breakout.fs` est chargé tel quel par
`ports/web/gfx_breakout.html`, `examples/music/gfx_drums.fs` par
`ports/web/gfx_drums.html`, `examples/music/fm/gfx_fm.fs` (un
synthétiseur FM avec entrée MIDI, voir `examples/music/fm/README.md`)
par `examples/music/fm/gfx_fm.html`, `examples/games/gfx_roguelike.fs`
(avec sa planche de tuiles `examples/games/gfx_tiles.png`) par
`ports/web/gfx_roguelike.html` et `examples/games/pinball/` par
`ports/web/gfx_pinball.html`, et `examples/games/gfx_raycaster.fs` (un
labyrinthe 3D, dirigé à la souris) par `ports/web/gfx_raycaster.html`.
Les cellules de la version web font 32 bits : un jeu qui calcule en
virgule fixe 16.16 doit multiplier par `*/` (voir le raycaster).

À l'invite de `terminal.html`, comme dans la fenêtre console sous Linux,
`graphic` ouvre une zone de dessin au-dessus du texte (640x480 ;
`w h graphic-size` pour une autre taille). Chacun de ses pixels prend un
nombre entier de pixels d'écran, dans la moitié de la hauteur de la
page, ou jusqu'aux trois quarts pour du un pour un ; une page plus
étroite la réduit en la lissant. `n graphic-zoom` demande n pixels
d'écran pour chacun (0 : automatique comme ci-dessus) ; ce qui dépasse
de la page ou des trois quarts de sa hauteur est coupé. Les mots de
dessin marchent depuis l'invite, le terminal restant utilisable, aussi
sur un téléphone : `graphic`, puis `10 10 150 140 line`,
`red color 200 20 100 60 box`, `cls`. `gfx` seul donne aussi les mots de
son à l'invite (`s" t200 o4 c d e" play`, `440 300 beep`) : la première
touche pressée ou le premier toucher permet à la page de jouer des sons.

`n graphic-paper` fixe la couleur dont le `cls` suivant remplit la zone
de dessin (un nombre de 0 à 15 est une couleur de `ink` ; -1, le défaut,
garde la couleur du crayon, comme avant). `fg bg console-colors` fixe
les couleurs du texte et de la page, comme `SCREEN 7,4` sur un Thomson
TO7 (`7 4 console-colors` : blanc sur bleu ; 0 à 15 sont les couleurs de
`ink`, un autre nombre est `$rrggbb`, -1 en garde une telle quelle) ; le
navigateur les garde pour la visite suivante (localStorage
`lugcon-colors`). `gfx-tic80` donne ici aussi les mots de TIC-80 (voir
[07_GFX_fr.md](07_GFX_fr.md)), sans `TSTAMP`.

La version web a les couches de Linux (`layers`, `layers-all`,
`layers-base`, `without`, `which`) : `terminal.html` démarre comme un
`lugforth` nu, avec forth, shell (vide ici) et apps, et une page qui
lance un script Forth (un jeu, `?run=`) garde toutes les couches.

```forth
gfx                          \ se charge au premier usage, comme sous Linux
3 to zoom  320 240 screen     \ ouvre un canevas sur la page
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

## Essayer les jeux

La page charge son fichier Forth avec un XMLHttpRequest, que les
navigateurs refusent sur `file://`, donc servez le dossier de
compilation en http :

```sh
ninja web
cd out/web && python3 -m http.server
# puis ouvrez http://localhost:8000/gfx_breakout.html
# ou            http://localhost:8000/gfx_drums.html
# ou            http://localhost:8000/gfx_fm.html
# ou            http://localhost:8000/gfx_roguelike.html
# ou            http://localhost:8000/gfx_pinball.html
```

Les flèches, la souris ou le toucher déplacent la raquette. Espace, clic
ou toucher lance la balle. Échap quitte, et la page propose alors « Play
again ».

Dans la boîte à rythmes, tout se fait à la souris : cliquer ou glisser
sur la grille, boutons play/stop, tempo
- et + (1 bpm avec le bouton gauche, 5 avec le droit, maintenir pour
  répéter), CLR et X (quitter), et les pads colorés à gauche jouent les
  percussions. Le clavier marche aussi : espace, haut/bas (5 bpm), 1 2 3
  4, c, Échap.

Dans le roguelike, les flèches ou w a s d déplacent, espace attend et un
clic avance vers la case cliquée.

Dans le flipper (Night Raid), z et m ou les flèches bougent les
palettes, bas maintenu puis relâché lance la balle, espace ou n secoue
et Entrée démarre une partie. Sur un écran tactile (ou avec `?touch`
dans l'adresse) la page montre des boutons sur le jeu : les deux
palettes en bas, LAUNCH, START et NUDGE. Chacun suit son propre doigt et
fixe la touche dans `context.sdl.down` (les mêmes codes que le clavier),
donc les deux palettes peuvent être tenues à la fois, ce que le pointeur
unique du canevas ne peut pas faire.

Les autres jeux (Lode Runner, Corridor, Pac-Man, Digger, Space Invaders,
Snake, Tetris, Donjon, Raycaster, Floe) montrent sur écran tactile un
levier flottant en bas à gauche, centré là où le doigt se pose, et les
boutons dont ils ont besoin. Dans Corridor le levier est analogique et
un glissement n'importe où pilote aussi le vaisseau ; le Démineur a un
bouton FLAG qui change les touchers en drapeaux.

## Ce qui existe

Ces mots ont les mêmes noms et les mêmes effets de pile que sous Linux,
voir [09_GFX-words.md](09_GFX-words_fr.md) pour ce que fait chacun :

* Écran :
  `screen close-screen screen-open? zoom width height title fullscreen cursor`
* Couleurs : `color rgb rgba alpha ink` et les couleurs nommées
  `black white red green blue yellow cyan magenta orange purple pink brown gray`
* Dessin : `cls dot line box frame hline disc circle flip pixel@`,
  `draw-pixels draw-indexed`
* Temps : `ticks delay dt`
* Entrées :
  `events quit? quit! pressed? scan? last-key mouse-x mouse-y wheel`,
  les constantes `key-`
  (`key-left key-right key-up key-down key-space key-enter key-esc key-tab key-backspace`)
  et `LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`
* Images (les mots de `gfx-image`, qui ne fait rien ici) :
  `load-image free-image image-size draw draw-size draw-part image-alpha image-tint`
* Bips et coups :
  `beep drum-hit pitch-drop silence beeping? wave beep-volume audio-open audio-open? latency`

## Ce qui est différent

* **Non disponibles :** les mots bruts `SDL_`, `gfx-font`, les fichiers
  de sons et de musique de `gfx-sound` (`load-sound`, `play`,
  `load-music`, `music`...), et quelques aides :
  `wait sdl-error window-handle renderer pen pen-r pen-g pen-b pen-a sample-rate`.
* **`screen`** met une couche noire avec son propre canevas sur toute la
  page, donc le terminal est caché pendant que le jeu tourne. Le canevas
  garde son rapport d'aspect, montré à `zoom` fois sa taille ou plus
  petit si la fenêtre est trop petite. `close-screen` le retire.
* **`flip`** attend l'image d'animation suivante, donc les jeux tournent
  à la fréquence de rafraîchissement de l'écran, et s'arrêtent quand
  l'onglet est caché.
* **Les touches** sont prises au terminal tant qu'un écran est ouvert :
  elles n'y sont pas tapées. Les combinaisons avec Ctrl, Alt ou Meta et
  les touches F ne sont pas interceptées (les combinaisons Ctrl restent
  traitées par le terminal, comme dans toute page de la version web).
* **`pressed?`** voit aussi une touche ou un bouton pressé et relâché
  entre deux `events`, ce que la version Linux manque.
* **Les positions de la souris et du toucher** sont en pixels logiques,
  comme sous Linux, et un toucher compte comme `LEFT-BUTTON`.
* **Sur un téléphone**, le clavier de l'appareil ne monte pas tant qu'un
  écran est ouvert : le terminal ne donne le focus à son champ de texte
  caché, sur un toucher, que lorsqu'aucun écran n'est ouvert, et
  `screen` le lui retire.
* **Les images** sont chargées par le navigateur, donc tout format qu'il
  lit convient. `load-image` attend le fichier (l'interpréteur cède la
  main entre-temps) et lève une exception s'il ne peut pas être chargé.
  Comme sous Linux, un nom avec des dossiers qui n'est pas trouvé est
  réessayé sans eux : `s" examples/games/gfx_tiles.png"` trouve
  `gfx_tiles.png` à côté de la page. `image-tint` multiplie les
  couleurs, comme dans SDL, avec une copie de l'image gardée pour chaque
  couleur.
* **Le son** démarre après la première touche pressée ou le premier
  clic, parce que les navigateurs refusent de jouer du son avant. Les
  bips d'avant sont perdus, et une file de plus de deux secondes n'est
  pas allongée. Un `drum-hit` joue aussitôt par-dessus les autres sons,
  avec 24 sons vivants au plus.
* **Les airs** (`gfx-abc`, le lecteur de notation ABC, voir
  [07_GFX.md](07_GFX_fr.md)) ont les mêmes mots que sous Linux :
  `abc abc-play abc-loop tune-play tune-loop tune-stop tune-playing? tune-bpm tune-program tune-ms tune-notes`,
  mais il n'y a ni synthétiseur MIDI ni soundfont dans un navigateur.
  Chaque note est jouée par un oscillateur (l'onde triangle, ou celle
  choisie avec `wave`), donc l'instrument de `%%MIDI program` est
  ignoré, et `tune-midi` et `tune-save` n'existent pas. `soundfont?`
  répond toujours faux et `soundfont` ne fait rien, donc un programme
  qui nomme une soundfont tourne sans changement ; `gfx-sound` n'existe
  que pour être tapé et donne `music-volume`. Un air en boucle attend
  que le son soit permis et démarre à sa répétition suivante s'il ne
  l'était pas encore. Le volume est `music-volume` (0 à 128, comme sous
  Linux).
* **`scan?`** prend la place d'une touche (`KeyboardEvent.code`), donc
  une rangée de touches de piano ne bouge pas sur un clavier AZERTY.
  Seuls les lettres, les chiffres, la virgule, le point, la barre
  oblique, le point-virgule, l'apostrophe, les crochets, le moins, le
  égal, l'espace, entrée, échap, tab, retour arrière et les flèches ont
  ici un code de balayage.
* **`line`** emploie l'algorithme de Bresenham et peut différer d'un
  pixel de celui de SDL.
* **`bye`** arrête l'interpréteur web. Un fichier de jeu qui se termine
  par `bye`, comme le casse-briques, laisse la page inerte quand `run`
  rend la main (la console du navigateur montre une erreur
  `objects[op] is not a function`, qu'un simple `bye` dans la page
  terminal donne aussi). Rechargez la page pour recommencer.

## Tests

Vérifié avec Chrome 150 sans écran, piloté par le protocole DevTools :
la page se charge sans erreur de console, le casse-briques est dessiné,
bouger le pointeur et tenir une touche déplacent la raquette, un très
court appui sur espace lance la balle, un robot qui suit la balle à la
souris casse des briques et programme du son, Échap ferme l'écran. La
page de la boîte à rythmes a été vérifiée de la même façon : un clic sur
la grille bascule un pas, les boutons démarrent et arrêtent le
séquenceur (des sons sont programmés, plusieurs à la fois), changent le
tempo, vident la grille et quittent, et un clic sur un pad joue sa
percussion. La page du roguelike aussi : la planche de tuiles se charge
(64x8), les touches et les clics jouent un tour sans atteindre le
terminal, les cases mémorisées sont plus sombres, les monstres
poursuivent et blessent, Échap ferme l'écran. Sa musique aussi : l'air
est lu (37 notes, 21,8 s à 88 bpm), toutes ses notes sont programmées et
répétées, `m` l'arrête et le relance, et Échap l'arrête. Firefox et
Safari ne sont pas testés.

## Jeux sans page à eux

`terminal.html?run=<fichier>.fs` lance tout fichier de jeu servi à côté
de la page (plusieurs fichiers, chargés dans cet ordre :
`?run=2048.fs,gfx_2048.fs`). Testé avec Chromium sans écran le
2026-10-30 (l'écran s'ouvre et se dessine) : `gfx_2048` (avec
`2048.fs`), `gfx_snake`, `gfx_digger`, `gfx_corridor`, `gfx_loderunner`,
`gfx_dungeon` (avec `dungeon_levels.fs`), `gfx_tetris`,
`gfx_minesweeper`, `gfx_mastermind`, `gfx_invaders`, `gfx_magnoquill`,
`gfx_demo`, `gfx_3d` (avec `3d.fs`), `gfx_turtle` (les commandes se
tapent dans une invite sous le dessin). `ports/web/BUILD` les copie dans
`out/web` et la page d'accueil les relie. Ne tournent pas sur le web :
`gfx_mouse_test` (demande `gfx-font`), `gfx_pianoroll` (une soundfont ;
pas essayé). Un fichier qui fait `include` demande la garde
`[undefined] mot [if] include fichier.fs [then]` et son fichier inclus
placé en premier dans `run=` : `gfx_digger` demande
`?run=gfx_spr.fs,gfx_digger_sprites.fs,gfx_digger.fs`, `gfx_loderunner`
`?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`. Une
bibliothèque chargée ainsi doit commencer par `gfx`, sinon son `color`
et son `box` sont ceux du graphisme de la console.

# Référence des mots gfx

*Traduction française de [docs/en/09_GFX-words.md](../en/09_GFX-words.md)
(la version anglaise fait foi). Les noms de mots et les colonnes « Pile
» sont ceux de Forth et restent tels quels.*

Chaque mot du vocabulaire `gfx`, pour la version POSIX
(`out/posix/lugforth`). Pour une visite guidée avec des exemples, lisez
d'abord [07_GFX.md](07_GFX_fr.md). Cette page est la liste complète. `gfx`
s'appelait d'abord `sdl2`, et chaque chargeur a un ancien nom qui marche
toujours (`sdl2`, `sdl2-image`, `sdl2-ttf`, `sdl2-mixer`, `sdl2-abc` ;
`sdl2 definitions` et `also sdl2` aussi) : voir
[Noms](07_GFX_fr.md#noms) pour ce que fait chacun sur chaque plateforme.

Les mots viennent de cinq chargeurs, chacun chargeant sa source la
première fois qu'on le tape. Tous ajoutent au même vocabulaire `gfx` :

| Chargeur | Bibliothèque | Section |
|--------|---------|---------|
| `gfx` | `libSDL2-2.0.so.0` | [Noyau](#noyau-gfx) |
| `gfx-image` | `libSDL2_image-2.0.so.0` | [Images](#images-gfx-image) |
| `gfx-font` | `libSDL2_ttf-2.0.so.0` | [Texte](#texte-gfx-font) |
| `gfx-sound` | `libSDL2_mixer-2.0.so.0` | [Son](#son-gfx-sound) |
| `gfx-abc` | (charge `gfx-sound`) | [Airs](#airs-gfx-abc) |

Notation de pile : `x y` sont des coordonnées en pixels, `w h` des
tailles, `a n` une chaîne Forth (adresse, longueur), `z` une chaîne C
terminée par zéro, `f` un indicateur, `$rrggbb` une couleur.
`img snd mus font` sont des poignées renvoyées par les mots `load-`. Les
valeurs se lisent par leur nom et se changent avec `to` : `3 to zoom`.

Les liaisons C brutes gardent le nom et l'ordre des arguments du C.
Chacune empile exactement un résultat. Quand le tableau dit `void`, la
fonction C ne renvoie rien mais une valeur est quand même empilée :
faites-lui `drop`. Les résultats entiers qui peuvent être négatifs (`-1`
pour une erreur) doivent passer par `sign-extend` du vocabulaire
`posix`.

Listes de mots : [index alphabétique](#index-alphabétique).

## Noyau (gfx)


### Écran

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `screen` | `( w h -- )` | Ouvre une fenêtre de w*`zoom` par h*`zoom` pixels dont la zone de dessin fait w par h pixels logiques (mise à l'échelle, rapport conservé). Ferme d'abord l'écran précédent. Utilise un moteur de rendu accéléré avec synchro verticale, ou le logiciel si cela échoue. Lève une exception avec le message de SDL en cas d'échec. |
| `close-screen` | `( -- )` | Détruit le moteur de rendu et la fenêtre, exécute `close-hook`, ferme le périphérique audio et appelle `sdl-shutdown` (la fonction C `SDL_Quit`). |
| `screen-open?` | `( -- f )` | Vrai tant qu'un écran est ouvert. |
| `zoom` | `( -- n )` | Valeur, 1 par défaut. Facteur d'échelle de la fenêtre utilisé par le prochain `screen` : `3 to zoom`. |
| `width` | `( -- n )` | Valeur. Largeur logique donnée au dernier `screen`. |
| `height` | `( -- n )` | Valeur. Hauteur logique donnée au dernier `screen`. |
| `title` | `( a n -- )` | Fixe le titre de la fenêtre. |
| `fullscreen` | `( f -- )` | Active (vrai) ou désactive (faux) le plein écran du bureau. |
| `cursor` | `( f -- )` | Montre (vrai) ou cache (faux) le curseur de la souris. |
| `window-handle` | `( -- a )` | Valeur. Le `SDL_Window*`, 0 quand aucun écran n'est ouvert. |
| `renderer` | `( -- a )` | Valeur. Le `SDL_Renderer*`, 0 quand aucun écran n'est ouvert. À passer aux appels bruts. |
| `sdl-error` | `( -- a n )` | Texte de la dernière erreur SDL. |

### Couleurs

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `color` | `( $rrggbb -- )` | Fixe la couleur de dessin, opaque. `red color`, `$102030 color`. |
| `rgb` | `( r g b -- )` | Fixe la couleur de dessin à partir de composantes de 0 à 255, opaque. |
| `rgba` | `( r g b a -- )` | Fixe la couleur de dessin et l'alpha. Un alpha inférieur à 255 se mélange à ce qui est déjà dessiné. |
| `alpha` | `( a -- )` | Change seulement l'alpha de la couleur courante. |
| `black` `white` `red` `green` `blue` `yellow` `cyan` `magenta` `orange` `purple` `pink` `brown` `gray` | `( -- $rrggbb )` | Couleurs nommées, constantes : `$000000 $ffffff $ff0000 $00c000 $0000ff $ffff00 $00ffff $ff00ff $ff8000 $800080 $ff80c0 $804000 $808080`. À utiliser ainsi : `red color`. |
| `pen-r` `pen-g` `pen-b` `pen-a` | `( -- n )` | Valeurs. Composantes de la couleur courante. Lisez-les, fixez la couleur avec `rgba`. |
| `ink` | `( n -- )` | Fixe la couleur de dessin par son numéro, comme sur un micro 8 bits : 0 noir, 1 rouge, 2 vert, 3 jaune, 4 bleu, 5 magenta, 6 cyan, 7 blanc, 8 à 15 gris, orange, rose, marron, violet, vert clair, bleu clair, gris clair. `1 ink` est `red color`. Opaque. |
| `pen` | `( -- n )` | Valeur. Couleur courante empaquetée en `r + g<<8 + b<<16 + a<<24`, la disposition d'un `SDL_Color` passé par valeur (utilisé par `text`). |

### Dessin

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `cls` | `( -- )` | Remplit tout l'écran avec la couleur courante. |
| `dot` | `( x y -- )` | Dessine un pixel. `plot` fait de même, et c'est de là que part le `lineto` suivant. |
| `line` | `( x1 y1 x2 y2 -- )` | Dessine une ligne, les deux extrémités comprises. |
| `lineto` | `( x y -- )` | Une ligne depuis la fin du dernier `line`, `lineto` ou `plot` jusqu'à x y : `10 10 plot 50 10 lineto 50 50 lineto`. Le point est dans `line-x` et `line-y`. |
| `box` | `( x y w h -- )` | Rectangle plein. |
| `frame` | `( x y w h -- )` | Contour de rectangle. |
| `hline` | `( x y w -- )` | Ligne horizontale de largeur w à partir de x y. |
| `disc` | `( cx cy r -- )` | Cercle plein de rayon r. |
| `circle` | `( cx cy r -- )` | Contour de cercle de rayon r. |
| `flip` | `( -- )` | Montre ce qui a été dessiné depuis le dernier `flip`. Attend la synchro verticale quand elle existe, et met à jour `dt`. Complète aussi le son de `drum-hit`. |
| `pixel@` | `( x y -- $rrggbb )` | Relit un pixel de l'écran. Utile pour les collisions par la couleur. |
| `paint` | `( x y -- )` | Remplissage : la zone de la couleur trouvée en x y, jusqu'à toute autre couleur, prend la couleur du crayon (`common/flood.fs` ; sur le web en JavaScript). Sous SDL2 il relit l'écran comme `pixel@`, donc pas sous `zoom` ni dans une fenêtre redimensionnée. |

### Temps

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `ticks` | `( -- ms )` | Millisecondes depuis le démarrage de SDL. |
| `delay` | `( ms -- )` | Dort ms millisecondes, en complétant entre-temps le son de `drum-hit`. |
| `dt` | `( -- ms )` | Valeur. Millisecondes entre les deux derniers `flip`. |

### Entrées

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `events` | `( -- )` | Traite tous les événements en attente : touches, souris, fermeture de la fenêtre. À appeler une fois par image, avant de lire les entrées. |
| `wait` | `( -- )` | Bloque jusqu'à l'arrivée d'un événement et le traite. |
| `quit?` | `( -- f )` | Vrai une fois la fenêtre fermée ou `quit!` appelé. |
| `quit!` | `( -- )` | Fixe l'indicateur de sortie, comme si la fenêtre était fermée. |
| `pressed?` | `( key -- f )` | Vrai tant que la touche ou le bouton de souris est tenu, d'après le dernier `events`. La touche est un caractère (`[char] a`, casse ignorée), une constante `key-`, ou une constante `-BUTTON`. Un appui relâché dans la même image n'est pas vu. |
| `scan?` | `( scancode -- f )` | Vrai tant que la touche à cette place du clavier est tenue (code de balayage SDL : 4 à 29 sont A à Z d'un QWERTY, 30 à 39 sont 1 à 9 et 0, 54 55 56 sont virgule, point, barre oblique), quelle que soit la disposition. |
| `last-key` | `( -- n )` | Valeur. Code de la dernière touche pressée. |
| `typed` | `( -- c )` | Le prochain caractère tapé, ou 0 s'il n'y en a pas. Les caractères imprimables viennent des événements de saisie de texte (majuscules, accents et AltGr sont donc justes), plus 13 pour Entrée, 8 pour Retour arrière et 1 pour la flèche haut. À lire en boucle après `events` pour une invite dans la fenêtre (examples/graphics/gfx_turtle.fs). Les plus anciens sont perdus si le programme ne les lit pas. |
| `unpress` | `( key -- )` | Oublie une touche enfoncée : `pressed?` dit non jusqu'à ce qu'elle soit pressée de nouveau (pour prendre un Échap une seule fois). |
| `mouse-x` `mouse-y` | `( -- n )` | Valeurs. Dernière position de la souris vue dans les événements, en pixels logiques (la taille de `screen`), quel que soit le `zoom`. |
| `wheel` | `( -- n )` | Valeur. Mouvement de la molette traité par le dernier `events` (vers le haut est positif). |
| `key-left` `key-right` `key-up` `key-down` | `( -- n )` | Constantes. Flèches, pour `pressed?`. |
| `key-space` `key-enter` `key-esc` `key-tab` `key-backspace` | `( -- n )` | Constantes. `32 13 27 9 8`, pour `pressed?`. |
| `LEFT-BUTTON` `MIDDLE-BUTTON` `RIGHT-BUTTON` | `( -- n )` | Constantes `255 254 253`, pour `pressed?`. Mêmes valeurs que l'interface graphique générique. |

### Bips et coups

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `beep` | `( freq ms -- )` | Met en file une tonalité de freq Hz durant ms millisecondes. Les tonalités jouent l'une après l'autre, donc une série de `beep` est une mélodie. Silencieux si aucun périphérique audio n'a pu être ouvert. |
| `drum-hit` | `( freq ms -- )` | Joue un son percussif tout de suite, par-dessus ce qui joue déjà : il s'éteint linéairement et sa hauteur peut tomber (`pitch-drop`). Jusqu'à 8 à la fois, un neuvième coupe le plus ancien. Utilise `wave` et `beep-volume`. Le mélange est mis en file environ 50 ms à l'avance par `drum-hit`, `flip` et `delay`, donc appelez régulièrement `flip` ou `delay`. Un `beep` attend la file alors qu'un coup non, ne comptez donc pas sur leur alignement. |
| `pitch-drop` | `( n -- )` | Réglage (`pitch-drop@` le lit), 0 par défaut. Pourcentage dont la hauteur des prochains coups tombe pendant qu'ils jouent, de 0 à 100. Le bruit n'a pas de hauteur. |
| `silence` | `( -- )` | Abandonne tous les bips en file et arrête tous les coups. |
| `latency` | `( -- n )` | Valeur, 2205 par défaut. Échantillons gardés en file par `flip`, `delay` et `drum-hit` (50 ms) ; baissez-la pour un instrument plus réactif. |
| `render-hook` `active-hook` | `( -- xt )` | Valeurs, 0 par défaut. Sources supplémentaires pour le mélange de `pump` : `render-hook` est exécuté comme `( n -- )` et ajoute n échantillons au tableau de cellules `mix`, `active-hook` comme `( -- f )` dit qu'il a du son à donner. `sdl2-fm` s'en sert. |
| `beeping?` | `( -- f )` | Vrai tant qu'il reste des bips ou des coups en file. |
| `wave` | `( n -- )` | Réglage. Forme des prochains bips : 0 carré, 1 triangle, 2 dent de scie, 3 bruit, 4 sinus (`wave@` le lit ; `to wave` marche aussi). |
| `beep-volume` | `( n -- )` | Réglage (`beep-volume@` le lit), 3000 par défaut. Amplitude des bips, 0 à 32767. |
| `square` `triangle` `saw` `noise` `sine` | `( -- )` | Choisissent l'onde des prochains bips par leur nom : `0 wave`, `1 wave`, `2 wave`, `3 wave`, `4 wave`. |
| `play` | `( a n -- )` | Joue une mélodie écrite en texte (MML, comme sur le MSX), mise en file comme `beep` : `s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play`. Notes `c d e f g a b`, `#` ou `+` dièse, `-` bémol, puis une durée (4 noire, 8 croche, un point rallonge de moitié) ; `r` ou `p` un silence ; `o4` octave, `<` une octave plus bas, `>` une plus haut ; `l8` durée par défaut ; `t120` tempo en noires par minute ; `w1` l'onde ; `v8` le volume 0 à 15 ; `n49` une note par son numéro (`n0` un silence, 49 est le do du milieu) ; `c4&c8` lie deux notes de même hauteur. Les espaces sont libres ; les réglages restent d'un `play` au suivant. Une virgule commence une autre voix, jouée avec les autres (4 voix, 512 notes chacune, chacune commence avec l'octave, la durée, le tempo, l'onde et le volume avec lesquels le `play` a démarré). Seulement dans les mots courts (`gfx`), pas dans le mixer : avec `gfx-sound`, `play` est le mot qui joue un son. |
| `adsr` | `( a d s r -- )` | Enveloppe des bips et de `play` : attaque et décroissance en ms, maintien en pourcentage du pic, relâchement en ms (la fin de la note, il ne s'y ajoute pas). Les coups et les airs ABC ne sont pas touchés. Désactivée par défaut. |
| `adsr@` | `( -- a d s r )` | Les quatre valeurs de `adsr`. |
| `adsr-off` | `( -- )` | Retour à la note simple, sans enveloppe. |
| `setting` | `( n "name" -- )` | Définit un réglage, comme le sont `wave`, `beep-volume` et `pitch-drop` : `3000 beep-volume` range, `to beep-volume` aussi, et `beep-volume@` lit. |
| `audio-open` | `( -- )` | Ouvre le périphérique audio des bips tout de suite au lieu du premier `beep`. |
| `audio-open?` | `( -- f )` | Vrai quand le périphérique audio des bips est ouvert. |
| `sample-rate` | `( -- n )` | Constante 44100. Fréquence d'échantillonnage des bips. |
| `sdl` | `( z n "name" -- )` | Poignée de libSDL2 faite par `shared-library`. `z" SDL_Init" 1 sdl SDL_Init` définit un mot qui appelle cette fonction C avec n arguments. |

### Constantes (noyau)

| Constante | Valeur |
|----------|-------|
| `SDL_INIT_AUDIO` | `$00000010` |
| `SDL_INIT_VIDEO` | `$00000020` |
| `SDL_INIT_EVENTS` | `$00004000` |
| `SDL_WINDOW_SHOWN` | `$00000004` |
| `SDL_WINDOW_RESIZABLE` | `$00000020` |
| `SDL_WINDOW_FULLSCREEN_DESKTOP` | `$00001001` |
| `SDL_WINDOWPOS_CENTERED` | `$2FFF0000` |
| `SDL_RENDERER_SOFTWARE` | `$00000001` |
| `SDL_RENDERER_ACCELERATED` | `$00000002` |
| `SDL_RENDERER_PRESENTVSYNC` | `$00000004` |
| `SDL_BLENDMODE_NONE` | `0` |
| `SDL_BLENDMODE_BLEND` | `1` |
| `SDL_BLENDMODE_ADD` | `2` |
| `SDL_PIXELFORMAT_ARGB8888` | `$16362004` |
| `SDL_QUIT` | `$0100` |
| `SDL_KEYDOWN` | `$0300` |
| `SDL_KEYUP` | `$0301` |
| `SDL_MOUSEMOTION` | `$0400` |
| `SDL_MOUSEBUTTONDOWN` | `$0401` |
| `SDL_MOUSEBUTTONUP` | `$0402` |
| `SDL_MOUSEWHEEL` | `$0403` |
| `AUDIO_S16SYS` | `$8010` |
| `#voices` | `8` |

### Liaisons C brutes (noyau)

`sdl-shutdown` est la fonction C `SDL_Quit` : lugforth ignore la casse,
elle ne pouvait donc pas partager son nom avec la constante d'événement
`SDL_QUIT`.

| Mot | Pile | Args |
|------|-------|------|
| `SDL_Init` | `( n -- n )` | 1 |
| `SDL_InitSubSystem` | `( n -- n )` | 1 |
| `sdl-shutdown` | `( -- void )` | 0 |
| `SDL_GetError` | `( -- z )` | 0 |
| `SDL_SetHint` | `( z z -- n )` | 2 |
| `SDL_GetTicks` | `( -- n )` | 0 |
| `SDL_Delay` | `( n -- void )` | 1 |
| `SDL_CreateWindow` | `( z x y w h flags -- a )` | 6 |
| `SDL_DestroyWindow` | `( a -- void )` | 1 |
| `SDL_SetWindowTitle` | `( a z -- void )` | 2 |
| `SDL_SetWindowFullscreen` | `( a n -- n )` | 2 |
| `SDL_ShowCursor` | `( n -- n )` | 1 |
| `SDL_CreateRenderer` | `( a n n -- a )` | 3 |
| `SDL_DestroyRenderer` | `( a -- void )` | 1 |
| `SDL_RenderSetLogicalSize` | `( a n n -- n )` | 3 |
| `SDL_SetRenderDrawColor` | `( a r g b a -- n )` | 5 |
| `SDL_SetRenderDrawBlendMode` | `( a n -- n )` | 2 |
| `SDL_RenderClear` | `( a -- n )` | 1 |
| `SDL_RenderPresent` | `( a -- void )` | 1 |
| `SDL_RenderDrawPoint` | `( a x y -- n )` | 3 |
| `SDL_RenderDrawLine` | `( a x y x y -- n )` | 5 |
| `SDL_RenderDrawRect` | `( a a -- n )` | 2 |
| `SDL_RenderFillRect` | `( a a -- n )` | 2 |
| `SDL_RenderCopy` | `( a a a a -- n )` | 4 |
| `SDL_RWFromFile` | `( z z -- a )` | 2 |
| `SDL_RenderReadPixels` | `( a a n a n -- n )` | 5 |
| `SDL_CreateTexture` | `( a n n n n -- a )` | 5 |
| `SDL_CreateTextureFromSurface` | `( a a -- a )` | 2 |
| `SDL_UpdateTexture` | `( a a a n -- n )` | 4 |
| `SDL_QueryTexture` | `( a a a a a -- n )` | 5 |
| `SDL_SetTextureColorMod` | `( a r g b -- n )` | 4 |
| `SDL_SetTextureAlphaMod` | `( a n -- n )` | 2 |
| `SDL_SetTextureBlendMode` | `( a n -- n )` | 2 |
| `SDL_DestroyTexture` | `( a -- void )` | 1 |
| `SDL_FreeSurface` | `( a -- void )` | 1 |
| `SDL_PollEvent` | `( a -- n )` | 1 |
| `SDL_WaitEvent` | `( a -- n )` | 1 |
| `SDL_PushEvent` | `( a -- n )` | 1 |
| `SDL_GetMouseState` | `( a a -- n )` | 2 |
| `SDL_GetKeyboardState` | `( a -- a )` | 1 |
| `SDL_OpenAudioDevice` | `( z n a a n -- n )` | 5 |
| `SDL_CloseAudioDevice` | `( n -- void )` | 1 |
| `SDL_PauseAudioDevice` | `( n n -- void )` | 2 |
| `SDL_QueueAudio` | `( n a n -- n )` | 3 |
| `SDL_GetQueuedAudioSize` | `( n -- n )` | 1 |
| `SDL_ClearQueuedAudio` | `( n -- void )` | 1 |

### Mots internes (noyau)

Utilisés par les mots ci-dessus. Listés parce qu'ils sont dans le
vocabulaire et peuvent cacher vos propres noms ou être cachés par eux.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `8bit` | `( n -- n )` | Garde les 8 bits de poids faible. |
| `?sdl` | `( n -- )` | Lève une exception avec le texte d'erreur de SDL quand un résultat entier est négatif. |
| `ev` | `( -- a )` | Tampon contenant le `SDL_Event` courant, 64 octets. |
| `ev-type` | `( -- n )` | Type de l'événement dans `ev`. |
| `rect` | `( -- a )` | Tampon `SDL_Rect` partagé (quatre int32 : x y w h). |
| `rect-at!` | `( x y w h a -- )` | Remplit un `SDL_Rect` à l'adresse a. |
| `rect!` | `( x y w h -- )` | Remplit `rect`. |
| `px` | `( -- a )` | Tampon de 4 octets utilisé par `pixel@`. |
| `span-x` | `( -- n )` | Valeur. Demi-largeur courante utilisée par `disc` et `circle`. |
| `span-step` | `( i r -- )` | Réduit `span-x` jusqu'à ce qu'il tienne dans le cercle de rayon r à la rangée i. |
| `dots4` | `( cx cy a b -- )` | Trace les quatre points symétriques cx+-a, cy+-b. |
| `key-index` | `( sym scancode -- n )` | Transforme une touche SDL en code de 0 à 255 utilisé par `pressed?` : ASCII tel quel, touches spéciales en 128 plus le code de balayage. |
| `key-event` | `( f -- )` | Range un appui (1) ou un relâchement (0) de touche d'après `ev`. |
| `button-event` | `( f -- )` | Range un appui ou un relâchement de bouton de souris d'après `ev`. |
| `handle-event` | `( -- )` | Aiguille l'événement de `ev` selon son type. |
| `keys` | `( -- a )` | Table de 256 octets des touches et boutons tenus. |
| `fold-case` | `( k -- k )` | Met en minuscule le code d'une lettre majuscule. |
| `quitting` | `( -- n )` | Valeur. Indicateur de sortie derrière `quit?`. |
| `close-hook` | `( -- xt )` | Valeur. xt facultatif exécuté par `close-screen` ; le mixer s'en sert. |
| `last-flip` | `( -- ms )` | Valeur. Heure du dernier `flip`. |
| `make-renderer` | `( -- a )` | Crée le moteur de rendu, accéléré avec synchro verticale, sinon logiciel. |
| `audio-dev` | `( -- n )` | Valeur. Identifiant du périphérique audio des bips, 0 quand fermé. |
| `audio-spec` | `( -- a )` | Tampon `SDL_AudioSpec`, 32 octets. |
| `seed` | `( -- n )` | Valeur. État du générateur de bruit. |
| `noise-sample` | `( -- n )` | Échantillon de bruit suivant. |
| `wave-sample` | `( phase -- n )` | Échantillon de la `wave` courante à la phase 0 à 65535. |
| `fill-beep` | `( freq n buf -- )` | Écrit n échantillons d'une tonalité dans buf, avec un court fondu de sortie. |
| `base-name` | `( a n -- a' n' )` | Un nom de fichier sans ses dossiers. |
| `audio-hook` | `( -- xt )` | Valeur. xt facultatif exécuté par `flip` et `delay` ; il est fixé à `pump`. |
| `run-audio-hook` | `( -- )` | Exécute `audio-hook` s'il est fixé. |
| `#voices` | `( -- 8 )` | Constante. Nombre de coups pouvant jouer à la fois. |
| `voice-size` | `( -- n )` | Constante. Octets d'une voix : 7 cellules (phase, fréquence, échantillons restants, échantillons au total, onde, chute de hauteur, volume). |
| `voices` | `( -- a )` | Table des voix. |
| `voice` | `( i -- a )` | Adresse de la voix i. |
| `clear-voices` | `( -- )` | Arrête tous les coups sans toucher à la file audio. |
| `left@` | `( i -- n )` | Échantillons restant à jouer dans la voix i, 0 quand elle est inactive. |
| `voices-active` | `( -- n )` | Nombre de coups en train de jouer. |
| `voice-free` | `( -- i )` | Une voix inactive, sinon celle qui est la plus proche de sa fin. |
| `start-voice` | `( freq ms -- )` | Démarre un coup dans une voix sans le mélanger encore (`drum-hit` est ceci plus `pump`). |
| `pitch-at` | `( freq drop elapsed total -- hz )` | Fréquence en cours de route d'un coup dont la hauteur tombe de drop pour cent. |
| `mix` | `( -- a )` | 4096 cellules où les voix sont additionnées. |
| `mixed` | `( -- a )` | 4096 échantillons de 16 bits, le mélange prêt à être mis en file. |
| `latency` | `( -- n )` | Constante 2205. Échantillons gardés en file à l'avance, 50 ms. |
| `mix-voice` | `( v n -- )` | Additionne jusqu'à n échantillons de la voix v dans `mix`. |
| `render` | `( n buf -- )` | Mélange les voix dans n échantillons de 16 bits de buf, écrêtés. |
| `pump` | `( -- )` | Complète la file audio jusqu'à `latency` échantillons avec le mélange des voix, sauf si aucune ne joue. |

## Images (gfx-image)

Tapez `gfx-image` une fois, puis chargez les images après `screen`.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `load-image` | `( a n -- img )` | Charge un fichier PNG, JPG, BMP... dans une texture. Un nom avec des dossiers qui n'est pas trouvé est réessayé sans eux, donc un programme retrouve ses fichiers à côté de lui. Lève une exception avec le message de SDL en cas d'échec. Ouvrez d'abord l'écran. |
| `free-image` | `( img -- )` | Détruit la texture. |
| `image-size` | `( img -- w h )` | Taille de l'image en pixels. |
| `draw` | `( img x y -- )` | Dessine l'image à sa taille naturelle, coin supérieur gauche en x y. |
| `draw-size` | `( img x y w h -- )` | Dessine l'image étirée à w par h. |
| `draw-part` | `( img sx sy sw sh x y w h -- )` | Dessine la partie sx sy sw sh de l'image dans x y w h. Pour les planches de sprites et les tuiles. |
| `image-alpha` | `( img a -- )` | Fixe l'opacité de l'image, 0 à 255. |
| `image-tint` | `( img $rrggbb -- )` | Multiplie les couleurs de l'image par une couleur. |
| `sdlimg` | `( z n "name" -- )` | Poignée de libSDL2_image faite par `shared-library`. |

### Liaisons C brutes (image)

| Mot | Pile | Args |
|------|-------|------|
| `IMG_LoadTexture` | `( a z -- a )` | 2 |

### Mots internes (image)

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `try-image` | `( a n -- img, or 0 )` | Charge une texture depuis un nom de fichier, 0 si cela échoue. |
| `srect` | `( -- a )` | Tampon `SDL_Rect` source utilisé par `draw-part`. |
| `isize` | `( -- a )` | Tampon de 8 octets utilisé par `image-size`. |

## Texte (gfx-font)

Tapez `gfx-font` une fois. Le texte est dessiné dans la couleur
courante.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `load-font` | `( a n pt -- font )` | Ouvre un fichier TrueType à pt points, en initialisant SDL_ttf la première fois. Lève une exception en cas d'échec. |
| `font` | `( font -- )` | Choisit la police utilisée par `text` et `text-size`. |
| `free-font` | `( font -- )` | Ferme la police. |
| `text` | `( x y a n -- )` | Dessine la chaîne avec la police et la couleur courantes, coin supérieur gauche en x y. Construit une texture à chaque appel : bien pour les scores et les menus. |
| `text-size` | `( a n -- w h )` | Taille que prendrait la chaîne avec la police courante. |
| `sdlttf` | `( z n "name" -- )` | Poignée de libSDL2_ttf faite par `shared-library`. |

### Liaisons C brutes (texte)

L'argument `SDL_Color` de `TTF_RenderUTF8_Blended` est passé empaqueté,
comme `pen`.

| Mot | Pile | Args |
|------|-------|------|
| `TTF_Init` | `( -- n )` | 0 |
| `TTF_Quit` | `( -- void )` | 0 |
| `TTF_OpenFont` | `( z n -- a )` | 2 |
| `TTF_CloseFont` | `( a -- void )` | 1 |
| `TTF_SizeUTF8` | `( a z a a -- n )` | 4 |
| `TTF_RenderUTF8_Blended` | `( a z n -- a )` | 3 |

### Mots internes (texte)

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `current-font` | `( -- font )` | Valeur. Police choisie par `font`. |
| `tsize` | `( -- a )` | Tampon de 8 octets utilisé pour les tailles. |

## Son (gfx-sound)

Tapez `gfx-sound` une fois. À ne pas confondre avec `beep`, qui est
dans le noyau.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `soundfont` | `( a n -- )` | Utilise un fichier soundfont (.sf2 ou .sf3) pour la musique MIDI. Le nom est essayé tel quel, puis sans ses dossiers dans le dossier courant, puis dans le dossier du script, donc une soundfont posée à côté du programme est trouvée de partout. Lève une exception si elle n'est pas trouvée. Sans elle FluidSynth utilise la soundfont du système. |
| `soundfont?` | `( a n -- f )` | Pareil, mais renvoie un indicateur au lieu de lever une exception : vrai quand le fichier a été trouvé et fixé. |
| `load-sound` | `( a n -- snd )` | Charge un effet WAV, OGG, MP3 ou FLAC. Ouvre le mixer la première fois. Lève une exception en cas d'échec. |
| `play` | `( snd -- )` | Joue le son sur un canal libre. Les sons se chevauchent et sont mélangés. |
| `free-sound` | `( snd -- )` | Libère le son. |
| `sound-volume` | `( n -- )` | Volume de tous les canaux, 0 à 128. |
| `stop-sounds` | `( -- )` | Arrête tous les sons en cours. |
| `sounds-playing` | `( -- n )` | Nombre de canaux en train de jouer. |
| `load-music` | `( a n -- mus )` | Charge un fichier de musique. Ouvre le mixer la première fois. Lève une exception en cas d'échec. |
| `music` | `( mus -- )` | Joue la musique, en boucle jusqu'à `stop-music`. |
| `music-once` | `( mus -- )` | Joue la musique une seule fois. |
| `stop-music` | `( -- )` | Arrête la musique. |
| `music-volume` | `( n -- )` | Volume de la musique, 0 à 128. |
| `music?` | `( -- f )` | Vrai tant que la musique joue. |
| `free-music` | `( mus -- )` | Libère la musique. |
| `sdlmix` | `( z n "name" -- )` | Poignée de libSDL2_mixer faite par `shared-library`. |

### Constantes (son)

| Constante | Valeur |
|----------|-------|
| `MIX_RATE` | `44100` |
| `MIX_CHANNELS` | `2` |

### Liaisons C brutes (son)

| Mot | Pile | Args |
|------|-------|------|
| `Mix_OpenAudio` | `( n n n n -- n )` | 4 |
| `Mix_CloseAudio` | `( -- void )` | 0 |
| `Mix_LoadWAV_RW` | `( a n -- a )` | 2 |
| `Mix_FreeChunk` | `( a -- void )` | 1 |
| `Mix_PlayChannelTimed` | `( n a n n -- n )` | 4 |
| `Mix_Volume` | `( n n -- n )` | 2 |
| `Mix_HaltChannel` | `( n -- n )` | 1 |
| `Mix_Playing` | `( n -- n )` | 1 |
| `Mix_LoadMUS` | `( z -- a )` | 1 |
| `Mix_FreeMusic` | `( a -- void )` | 1 |
| `Mix_PlayMusic` | `( a n -- n )` | 2 |
| `Mix_HaltMusic` | `( -- n )` | 0 |
| `Mix_VolumeMusic` | `( n -- n )` | 1 |
| `Mix_PlayingMusic` | `( -- n )` | 0 |
| `Mix_SetSoundFonts` | `( z -- n )` | 1 |

### Mots internes (son)

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `path-buf` | `( -- a )` | Tampon de 512 octets contenant le nom trouvé à côté du script. |
| `beside-script` | `( a n -- a' n' f )` | Le nom de fichier dans le dossier du script en cours ; f est vrai quand ce fichier existe. |
| `find-file` | `( a n -- a' n' f )` | Cherche un fichier tel que donné, puis par son seul nom dans le dossier courant, puis à côté du script. |
| `mixer-init` | `( -- )` | Ouvre le mixer à 44100 Hz, 16 bits, stéréo, s'il n'est pas déjà ouvert. |
| `mixer-open?` | `( -- f )` | Vrai quand le mixer est ouvert. |
| `mixer-open` | `( -- n )` | Valeur. Indicateur d'ouverture du mixer. |
| `mixer-close` | `( -- )` | Ferme le mixer. Installé dans `close-hook`. |

## Airs (gfx-abc)

Tapez `gfx-abc` une fois (il charge `gfx-sound` si besoin). Un air
écrit en notation ABC (voir abcnotation.com) est lu, transformé en
fichier MIDI dans un fichier temporaire (supprimé une fois chargé) et
joué par SDL2_mixer via FluidSynth, avec la soundfont donnée par
`soundfont` ou celle du système. Les mêmes mots existent dans la version
web, où de simples oscillateurs jouent les notes.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `abc` | `( a n -- )` | Lit un air écrit en notation ABC (une chaîne, plusieurs lignes). Compris : les champs K : (tonalité et mode), L:, M:, Q:, la ligne `%%MIDI program n` ; les notes `A`-`G` et `a`-`g` avec `^ _ =` et `, '`, des durées comme `2`, `/2`, `3/2` ; les silences `z x` ; les accords `[CEG]` ; les liaisons `-` ; le rythme brisé `> <` ; les nolets `(3` ; les barres de mesure. Paroles, décorations, appoggiatures, reprises, voix et autres champs sont ignorés : une voix, une ligne mélodique. Fixe `tune-bpm` et `tune-program` d'après l'air. Utilisez `r~ ... ~` pour une chaîne multiligne, car l'ABC emploie la barre verticale. |
| `tune-play` | `( -- )` | Joue une fois l'air lu par `abc`, en MIDI par la soundfont. |
| `tune-loop` | `( -- )` | Le rejoue sans cesse jusqu'à `tune-stop`. |
| `tune-stop` | `( -- )` | Arrête l'air. |
| `tune-playing?` | `( -- f )` | Vrai tant que l'air joue. |
| `abc-play` | `( a n -- )` | `abc` puis `tune-play`. |
| `abc-loop` | `( a n -- )` | `abc` puis `tune-loop`. |
| `tune-notes` | `( -- n )` | Nombre de notes de l'air (chaque note d'un accord compte). 1024 au plus sont gardées. |
| `tune-ms` | `( -- ms )` | Durée de l'air en millisecondes à `tune-bpm`. |
| `tune-bpm` | `( -- n )` | Valeur. Noires par minute, fixé par `Q:` (120 par défaut). Changez-le après `abc` pour jouer plus vite ou plus lentement. |
| `tune-program` | `( -- n )` | Valeur. Instrument General MIDI 0 à 127, fixé par `%%MIDI program` (0 par défaut). Changez-le après `abc` pour en choisir un autre. |
| `tune-midi` | `( -- a n )` | L'air sous forme des octets d'un fichier MIDI standard (format 0, 480 ticks par noire). |
| `tune-save` | `( a n -- )` | Écrit l'air dans un fichier `.mid` de ce nom. |

### Mots internes (airs)

Le lecteur lui-même vit dans le vocabulaire `abc-int`, qui n'est pas
cherché par défaut.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `abc-int` | `( -- )` | Vocabulaire contenant le lecteur de notation ABC : environ 80 mots (`token`, `note`, `chord`, `read-key`, les tableaux `nt nd nk` des notes...). Gardé à part pour ne pas cacher vos propres noms ; `also abc-int words` les liste. |
| `smf` | `( -- a )` | Tampon de 32 Ko où le fichier MIDI est construit. |
| `smf-n` | `( -- n )` | Valeur. Octets écrits dans `smf`. |
| `smf-t` | `( -- n )` | Valeur. Heure du dernier événement écrit, en ticks. |
| `smf-len` | `( -- n )` | Valeur. Endroit où la longueur de la piste est écrite. |
| `sb,` | `( byte -- )` | Ajoute un octet au fichier MIDI. |
| `sbe32,` | `( n -- )` | Ajoute un nombre de 32 bits, octet de poids fort d'abord. |
| `(vlq)` | `( n flag -- )` | Ajoute un nombre de longueur variable, groupes de poids fort d'abord. |
| `vlq,` | `( n -- )` | Ajoute un nombre de longueur variable MIDI. |
| `emit-group` | `( first -- next )` | Écrit les notes qui commencent ensemble : toutes allumées, puis toutes éteintes. |
| `build-smf` | `( -- )` | Construit dans `smf` le fichier MIDI de l'air. |
| `tune-music` | `( -- mus )` | Valeur. La musique en train de jouer, 0 pour aucune. |
| `tune-path` | `( -- a n )` | Crée un nouveau fichier vide avec un nom propre dans `/tmp` (avec `mkstemps`, donc sans conflit possible avec un autre utilisateur ou une autre exécution) et donne son nom. |
| `tune-load` | `( -- )` | Écrit le fichier MIDI dans un fichier temporaire, le charge comme musique et supprime le fichier. |
| `c-mkstemps` | `( z n -- n )` | Le `mkstemps` du C : fait un fichier unique à partir d'un modèle finissant par XXXXXX. |
| `c-close` | `( n -- n )` | Le `close` du C. |
| `tmpl` | `( -- a )` | Tampon de 64 octets pour le modèle et le nom du fichier temporaire. |
| `tune-code` | `( -- n )` | Valeur. Code d'erreur gardé pendant la suppression du fichier temporaire. |

## Dessiner à l'invite, et les cartes (rpi, efi, web)

`graphic` fait marcher les mots de dessin à l'invite de la console en
matériel nu (Raspberry Pi, PC UEFI), de la fenêtre console (`--gui`) et
du terminal web, sans `screen` : une zone de dessin est montrée sous
(web : au-dessus de) le texte, qui reste utilisable. `0 0 100 100 line`,
`red color`, `cls`. Les mots ci-dessous existent dans les mots courts de
ces versions ; ils sont listés ici avec les autres.

### Zone de dessin

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `graphic` | `( -- )` | Met `gfx` dans l'ordre de recherche et ouvre la zone de dessin (`gfx-on`), 640 par 480 pixels logiques. |
| `gfx-on` | `( -- )` | Ouvre la zone de dessin sous le texte de la console (matériel nu) et fixe `width`, `height` et `gfx-mode`. |
| `graphic-size` | `( w h -- )` | Ouvre la zone de dessin avec une autre taille, jusqu'à 1920 par 1440. L'écran de la console lui-même fait 640 par 480 fois `console-zoom`. Web : `graphic-on` fait la même chose avec 640 par 480. |
| `gfx-mode` | `( -- f )` | Valeur. Vrai (-1) tant que les mots de dessin marchent sous la console. |
| `gfx-cls` | `( -- )` | À l'invite : efface la zone de dessin en noir, quel que soit le crayon. `cls` l'appelle. |
| `graphic-zoom` | `( n -- )` | Web, et fenêtre console de Linux, macOS, Windows, Haiku : montre la zone de dessin n fois sa taille (1 à 16), ce qui dépasse est coupé ; 0, par défaut, prend autant de fois entières que la fenêtre en contient. Le dessin lui-même ne change pas. |
| `graphic-on` | `( -- )` | Web seulement : `640 480 graphic-size`. |

### Touches sur les cartes (interne)

La ligne série des cartes est lue comme un flot de caractères, sans
relâchements de touches (un clavier USB est lu par du code C, voir
`pressed?`) : une touche compte comme tenue pendant `key-hold`
millisecondes après son dernier appui.

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `key-hold` | `( -- n )` | Valeur, 120 par défaut. Durée pendant laquelle une touche compte comme tenue après son dernier appui, en ms. |
| `key-times` | `( -- a )` | Tableau de 256 cellules : l'heure (`ticks`) du dernier appui de chaque code de touche. |
| `key-hit` | `( k -- )` | Note l'appui de la touche k : fixe `last-key` et `key-times`. |
| `forget-keys` | `( -- )` | Marque toutes les touches comme non pressées. |
| `key-within` | `( ms -- k\|-1 )` | Attend au plus ms un octet de la ligne série : l'octet, ou -1 s'il n'en vient pas à temps. |
| `one-key` | `( c -- )` | Note un caractère c reçu sur la ligne série comme un appui de touche (`key-hit`) : les lettres deviennent minuscules, 10 est `key-enter`, 127 `key-backspace`, ESC lance `escape`. |
| `escape` | `( -- c\|-1 )` | Après un ESC : lit ce qui suit, une flèche ou la touche Échap. |
| `arrow` | `( c -- )` | Note la flèche nommée par la lettre qui termine une séquence d'échappement : A `key-up`, B `key-down`, C `key-right`, D `key-left`. |
| `ticks>ms` | `( ticks -- ms )` | Convertit la durée d'une note en ticks en millisecondes, d'après `tune-bpm` (airs ABC). |
| `tune-level` | `( -- n )` | Valeur, 2500 par défaut. Amplitude des notes d'un air, 0 à 32767. |
| `tune-send` | `( loop -- )` | Envoie les notes de l'air courant au mixer, une fois (0) ou en boucle (-1). Utilisé par `tune-play` et `tune-loop`. |

### Le son sur le PC (efi)

| Mot | Pile | Ce qu'il fait |
|------|-------|--------------|
| `sound-off` | `( -- )` | Arrête le son (le contrôleur Intel HD Audio est réinitialisé) et écrit `sound = off` dans `lugforth.ini` à la racine de la clé : lu au démarrage. Pour un PC dont le codec fait du bruit. |
| `sound` `sound-on` | `( -- )` | Permet de nouveau le son, écrit `sound = on`. Le contrôleur démarre au prochain mot de son. |
| `snd-ok` | `( -- f )` | Démarre le son si besoin et dit si un contrôleur a répondu. |

## Alias

Autres noms d'un même mot, comme les appellent d'autres Forth et BASIC.
Un alias est une simple définition en deux-points qui appelle le mot,
donc il marche partout où `gfx` marche (Linux, web, rpi, efi).
Ajoutez-en ici.

Où les changer : un alias tient en une ligne, `: plot ( x y -- ) dot ;`,
écrite juste après le mot qu'elle renomme dans chacune des trois sources
des mots courts, qui doivent rester égales :

| Version | Source |
|-------|--------|
| Linux (et la fenêtre console) | `ports/posix/sdl2.fs` |
| Raspberry Pi et PC (UEFI) | `ports/baremetal/sdl2.fs` |
| Web | `ports/web/sdl2.fs` (la version web a aussi une souche plus bas, `: plot graphic s" plot" evaluate ;`, pour que le mot marche à l'invite avant `graphic`) |

Ajoutez ensuite la ligne au tableau ci-dessus, et le mot à l'index
alphabétique à la fin de cette page.

D'où viennent les autres sections de cette page : ce fichier est écrit à
la main, section par section, d'après les sources : Noyau, Images,
Texte, Son et Airs (`ports/posix/sdl2.fs`, `sdl2_image.fs`,
`sdl2_ttf.fs`, `sdl2_mixer.fs`, `sdl2_abc.fs`) ; les mots des cartes et
de la page web (`ports/baremetal/sdl2.fs`, `ports/web/sdl2.fs`,
`ports/web/sdl2_abc.fs`) ; `sound-off` et `snd-ok`
(`ports/efi/sound_ini.fs`, `ports/efi/hda.h`). La liste générée des
autres mots est `docs/en/12_WORDS.md` (voir `docs/en/dev/PITFALLS.md`,
« Adding words »).

| Alias | Pareil que | Pourquoi |
|-------|---------|-----|
| `plot` | `dot` `( x y -- )` | Les programmes Forth et BASIC disent `plot` pour un pixel ; il fixe aussi le départ de `lineto`. |
| `sdl2` | `gfx` | Le premier nom du vocabulaire, quand les mots venaient de SDL2 seul. |
| `sdl2-image` | `gfx-image` | Premier nom du chargeur d'images. |
| `sdl2-ttf` | `gfx-font` | Premier nom du chargeur de polices. |
| `sdl2-mixer` | `gfx-sound` | Premier nom du chargeur de sons. |
| `sdl2-abc` | `gfx-abc` | Premier nom du chargeur d'airs. |

## Index alphabétique

`abc` `abc-loop` `abc-play` `active-hook` `alpha` `arrow` `audio-open`
`audio-open?` `beep` `beep-volume` `beeping?` `black` `blue` `box`
`brown` `c-close` `c-mkstemps` `circle` `close-screen` `cls` `color`
`cursor` `cyan` `delay` `disc` `dot` `draw` `draw-part` `draw-size`
`drum-hit` `dt` `escape` `events` `flip` `font` `forget-keys` `frame`
`free-font` `free-image` `free-music` `free-sound` `fullscreen` `gfx`
`gfx-abc` `gfx-cls` `gfx-font` `gfx-image` `gfx-mode` `gfx-on`
`gfx-sound` `graphic` `graphic-on` `graphic-size` `graphic-zoom` `gray`
`green` `height` `hline` `image-alpha` `image-size` `image-tint`
`IMG_LoadTexture` `ink` `key-backspace` `key-down` `key-enter` `key-esc`
`key-hit` `key-hold` `key-left` `key-right` `key-space` `key-tab`
`key-times` `key-up` `key-within` `last-key` `latency` `LEFT-BUTTON`
`line` `line-x` `line-y` `lineto` `load-font` `load-image` `load-music`
`load-sound` `magenta` `MIDDLE-BUTTON` `Mix_CloseAudio` `Mix_FreeChunk`
`Mix_FreeMusic` `Mix_HaltChannel` `Mix_HaltMusic` `Mix_LoadMUS`
`Mix_LoadWAV_RW` `Mix_OpenAudio` `Mix_PlayChannelTimed` `Mix_Playing`
`Mix_PlayingMusic` `Mix_PlayMusic` `Mix_SetSoundFonts` `Mix_Volume`
`Mix_VolumeMusic` `mouse-x` `mouse-y` `music` `music-once`
`music-volume` `music?` `noise` `one-key` `orange` `paint` `pen` `pen-a`
`pen-b` `pen-g` `pen-r` `pink` `pitch-drop` `pixel@` `play` `plot`
`pressed?` `purple` `quit!` `quit?` `red` `render-hook` `renderer` `rgb`
`rgba` `RIGHT-BUTTON` `sample-rate` `saw` `scan?` `screen`
`screen-open?` `sdl` `sdl-error` `sdl-shutdown` `SDL_ClearQueuedAudio`
`SDL_CloseAudioDevice` `SDL_CreateRenderer` `SDL_CreateTexture`
`SDL_CreateTextureFromSurface` `SDL_CreateWindow` `SDL_Delay`
`SDL_DestroyRenderer` `SDL_DestroyTexture` `SDL_DestroyWindow`
`SDL_FreeSurface` `SDL_GetError` `SDL_GetKeyboardState`
`SDL_GetMouseState` `SDL_GetQueuedAudioSize` `SDL_GetTicks` `SDL_Init`
`SDL_InitSubSystem` `SDL_OpenAudioDevice` `SDL_PauseAudioDevice`
`SDL_PollEvent` `SDL_PushEvent` `SDL_QueryTexture` `SDL_QueueAudio`
`SDL_RenderClear` `SDL_RenderCopy` `SDL_RenderDrawLine`
`SDL_RenderDrawPoint` `SDL_RenderDrawRect` `SDL_RenderFillRect`
`SDL_RenderPresent` `SDL_RenderReadPixels` `SDL_RenderSetLogicalSize`
`SDL_RWFromFile` `SDL_SetHint` `SDL_SetRenderDrawBlendMode`
`SDL_SetRenderDrawColor` `SDL_SetTextureAlphaMod`
`SDL_SetTextureBlendMode` `SDL_SetTextureColorMod`
`SDL_SetWindowFullscreen` `SDL_SetWindowTitle` `SDL_ShowCursor`
`SDL_UpdateTexture` `SDL_WaitEvent` `sdlimg` `sdlmix` `sdlttf` `setting`
`silence` `sine` `snd-ok` `sound` `sound-off` `sound-on` `sound-volume`
`soundfont` `soundfont?` `sounds-playing` `square` `stop-music`
`stop-sounds` `text` `text-size` `ticks` `ticks>ms` `title` `triangle`
`TTF_CloseFont` `TTF_Init` `TTF_OpenFont` `TTF_Quit`
`TTF_RenderUTF8_Blended` `TTF_SizeUTF8` `tune-bpm` `tune-level`
`tune-loop` `tune-midi` `tune-ms` `tune-notes` `tune-play`
`tune-playing?` `tune-program` `tune-save` `tune-send` `tune-stop`
`typed` `unpress` `wait` `wave` `wheel` `white` `width` `window-handle`
`yellow` `zoom`

# Fenêtres natives, les mots `ui`

*Traduction française de [docs/en/10_UI.md](../en/10_UI.md).*

Des fenêtres avec boutons, menus, listes, une toile de dessin et le
sélecteur de fichier du système, pour de petits programmes. Linux
(GTK3), Windows, Haiku/RenkuOS et la version web (voir "Dans le
navigateur"). Pas dans les binaires statiques (ils ne peuvent pas ouvrir
de bibliothèque).

Le travail est fait par une bibliothèque, ouverte quand on tape `ui` :
rien de tout cela n'est dans `lugforth`. Il y en a deux, avec les mêmes
mots :

* `out/iup/liblugiup.so`, Linux et Haiku (`liblugiup.dll` sous
  Windows) : [IUP](https://github.com/gen2brain/iup-go) (la bibliothèque
  C du projet iup-go, licence MIT) et un petit relais,
  `ports/iup/lugiup.c`.
* `out/haiku/liblughaiku.so`, Haiku seulement : écrite avec l'Interface
  Kit (`ports/haiku/lughaiku.cpp`), rien à télécharger.

Sous Android, `ports/android/build_iup_apk.sh` construit un APK à part
où lugforth, IUP avec son pilote Android et le relais forment une seule
bibliothèque : les programmes `ui` tournent dans des widgets Android
natifs, choisis dans une liste (voir ports/android/README.md).

Dans Termux, sous Android aussi, la bibliothèque est `liblugtermux.so`
(`ports/termux/lugtermux.c`), que `ports/termux/install.sh` compile ; elle
affiche avec l'app Termux:GUI. Ce qui change là est dans
ports/termux/README.md : pas de `ui-area[` (pas de bureau), pas de
touches, pas de gras.

## Compiler la bibliothèque

La version web n'en a pas besoin : ses mots sont dans `lugforth.js`.

```sh
make -C ports/iup         # télécharge IUP à une version fixe, une fois, et compile
make -C ports/iup test    # il faut un écran (ou xvfb-run)
make -C ports/iup windows # sous Linux avec MinGW : out/iup/liblugiup.dll
make -C ports/haiku       # Haiku : la bibliothèque native
make -C ports/haiku test
make -C ports/haiku package   # Haiku : un .hpkg avec lugforth dedans
```

Linux demande `g++`, `git`, `pkg-config` et les en-têtes de GTK3 (Debian,
Ubuntu : `libgtk-3-dev`). Haiku ne demande que son compilateur et `git`.
macOS ne demande que le compilateur de Xcode (`xcode-select --install`)
et `git` : les fenêtres sont celles de Cocoa, le pilote d'IUP qu'iup-go
y compile (`ports/iup/Makefile` ; écrit pour macOS, pas compilé ici).
`make -C ports/iup GTK=1` prend GTK3 à la place (MacPorts `gtk3` ou
Homebrew `gtk+3`, avec `pkg-config`), qui y demande un serveur X :
XQuartz et `DISPLAY`, sinon `ui` dit "no display".

Sous Haiku, `ninja posix` construit lui-même la bibliothèque native, et
`ninja haiku-iup` celle d'IUP.

`ui` prend la bibliothèque nommée par `LUGFORTH_UI` (le nom complet du
fichier). Sans cela, il cherche dans `../haiku/` et `../iup/` à côté de
`lugforth`, dans le dossier de `lugforth`, puis dans les dossiers du
système, la bibliothèque native (Haiku, Termux) avant IUP à chaque
fois.

Une bibliothèque plus ancienne que `lugforth` (celle d'un paquet plus
ancien, par exemple) se charge quand même : un mot dont elle n'a pas la
fonction le dit quand il s'exécute (`ui: the library has no
lug_polygon...`), et `ui-code` devient un simple `ui-textarea`.
Recompilez la bibliothèque pour les avoir.

Sous Windows les versions publiées ont `liblugiup.dll` à côté de
`lugforth.exe`, et il n'y a rien à compiler. `ui` prend `LUGFORTH_UI`,
ou `liblugiup.dll` là où Windows cherche : le dossier de `lugforth.exe`
d'abord.

Sous Linux l'archive publiée et l'AppImage (depuis 2026.12.18.11) ont
`liblugiup.so` à côté de `lugforth`, compilée avec le GTK3 3.24 de
Debian 10. GTK3 lui-même n'y est pas : c'est celui du bureau, présent
sur presque tous les bureaux Linux.

## Une première fenêtre

```forth
ui

0 value nom   0 value reponse

: saluer   nom ui-text@ reponse ui-text! ;

: construire
  s" Bonjour" ui-window
    s" Votre nom :" ui-label
    ui-entry to nom
    s" Saluer" ['] saluer ui-button
    s" " ui-label   ui-last to reponse
  s" Fichier" ui-menu[
    s" Quitter" ['] ui-quit ui-item
  ]ui-menu ;

construire
ui-run
```

On décrit la fenêtre de haut en bas, puis `ui-run` l'affiche et exécute
les mots donnés aux boutons, menus et autres événements, jusqu'à
`ui-quit` ou la case de fermeture. Ces mots, les *actions*, ne prennent
et ne laissent rien.

Dans une définition on écrit `['] saluer` ; `' saluer` sert à l'invite
et au premier niveau d'un fichier.

## Éléments

Une *poignée* `w` désigne un élément, pour le lire ou le changer ensuite.
Les éléments s'empilent en colonne ; `ui-row[` ... `]ui-row` les met
côte à côte, `ui-col[` ... `]ui-col` les empile de nouveau dans une
ligne.

| mot | pile | quoi |
|---|---|---|
| `ui-window` | `( a n -- )` | une nouvelle fenêtre avec ce titre |
| `ui-label` | `( a n -- )` | une ligne de texte |
| `ui-button` | `( a n xt -- )` | un bouton qui exécute xt |
| `ui-picture-button` | `( a w h xt -- )` | un bouton montrant une image, qui exécute xt |
| `ui-entry` | `( -- w )` | une ligne de saisie |
| `ui-textarea` | `( -- w )` | plusieurs lignes, avec ascenseurs |
| `ui-code` | `( -- w )` | une boîte de texte pour Forth, en couleurs, à côté de la liste des mots qu'il définit (`: nom`, un clic y mène) ; une par fenêtre |
| `ui-check` | `( a n -- w )` | une case à cocher |
| `ui-list` | `( -- w )` | une liste, avec ascenseur |
| `ui-choice` | `( -- w )` | une liste déroulante |
| `ui-slider` | `( -- w )` | un curseur de 0 à 100 |
| `ui-menu[` | `( a n -- )` | un menu de la barre, ou un sous-menu |
| `]ui-menu` | `( -- )` | sa fin |
| `ui-item` | `( a n xt -- )` | une ligne du menu, qui exécute xt |
| `ui-check-item` | `( a n xt -- w )` | une ligne du menu avec une coche : un clic la met ou l'enlève, puis exécute xt ; `ui-value@` et `ui-value!` la lisent et la posent |
| `ui-last` | `( -- w )` | l'élément qui vient d'être ajouté |
| `ui-onchange` | `( xt -- )` | xt s'exécute quand le dernier élément change |
| `ui-ondouble` | `( xt -- )` | xt s'exécute sur un double clic sur une ligne de la dernière liste (`ui-value@` est cette ligne). Une bibliothèque plus ancienne l'ignore |

## Plus d'éléments

Des cadres, des boutons radio, des onglets, une boîte de nombre, une
barre de progression, un interrupteur, un arbre et un tableau.
`examples/utils/ui_widgets.fs` les montre tous dans une fenêtre (la
disposition de la fenêtre "Sample" d'iup-go).

| mot | pile | rôle |
|---|---|---|
| `ui-frame[` | `( a n -- )` | un cadre de ce titre autour de ce qui suit, jusqu'à `]ui-frame` |
| `ui-split[` | `( -- )` | une barre à tirer entre les deux boîtes qui suivent (`ui-col[` ... `]ui-col`), jusqu'à `]ui-split` ; `ui-last` est le séparateur, `ui-value@` et `ui-value!` donnent ou fixent la largeur de la première boîte en millièmes |
| `ui-radio[` | `( -- )` | un groupe de boutons radio, jusqu'à `]ui-radio` : un seul de ses `ui-option` est allumé à la fois |
| `ui-option` | `( a n -- w )` | un bouton radio du groupe ; `ui-value@` est vrai pour celui qui est allumé |
| `ui-tabs[` | `( -- )` | des onglets, jusqu'à `]ui-tabs` ; chaque page est `ui-tab[` ... `]ui-tab` |
| `ui-tab[` | `( a n -- )` | une page des onglets, avec ce titre ; les éléments déclarés jusqu'à `]ui-tab` sont dessus |
| `ui-spin` | `( -- w )` | une boîte avec un nombre entier et deux flèches ; `ui-value@`, `ui-value!` |
| `ui-spin-range!` | `( lo hi w -- )` | le plus petit et le plus grand nombre d'un `ui-spin` (0 et 100 au départ) |
| `ui-progress` | `( -- w )` | une barre de progression de 0 à 100 ; `ui-value!` la fait avancer |
| `ui-switch` | `( -- w )` | un interrupteur, allumé ou éteint comme une case (dessiné ainsi sous Windows) : `ui-value@`, `ui-value!` |
| `ui-tree` | `( -- w )` | un arbre |
| `ui-tree-add` | `( a n depth folder w -- )` | une ligne de l'arbre, dans l'ordre où elles s'affichent : la profondeur 0 est le haut, folder vrai pour une ligne qui en contient d'autres |
| `ui-table` | `( cols -- w )` | un tableau de cols colonnes, sans ligne encore |
| `ui-table-add` | `( w -- )` | une ligne de plus à la fin |
| `ui-table-cell!` | `( a n row col w -- )` | le texte d'une cellule ; la ligne 0 est l'en-tête ; lignes et colonnes se comptent depuis 1 |
| `ui-label-colour!` | `( rgb w -- )` | la couleur du texte d'une étiquette, `$RRGGBB` |
| `ui-bold!` | `( w -- )` | le texte d'une étiquette ou d'un bouton en gras |

Pour les onglets, l'arbre et le tableau, `ui-value@` est la page, la
ligne ou la rangée choisie, à partir de 1 (0 pour aucune) et `ui-value!`
en choisit une ; `ui-onchange` s'exécute quand l'utilisateur en choisit
une autre. Dans un arbre, les lignes sont numérotées dans l'ordre où
elles s'affichent, un dossier avant ce qu'il contient.

```forth
s" Options" ui-frame[
  ui-radio[
    s" Petit" ui-option drop   s" Grand" ui-option drop
  ]ui-radio
]ui-frame
ui-tree to arbre
s" Figures" 0 -1 arbre ui-tree-add   s" triangle" 1 0 arbre ui-tree-add
```

## Lire et changer

| mot | pile | quoi |
|---|---|---|
| `ui-text@` | `( w -- a n )` | le texte : le copier pour le garder |
| `ui-text!` | `( a n w -- )` | le change |
| `ui-value@` | `( w -- n )` | case : vrai ou faux ; liste et choix : la ligne à partir de 1, 0 pour aucune ; curseur |
| `ui-value!` | `( n w -- )` | la change |
| `ui-add` | `( a n w -- )` | une ligne de plus dans une liste ou un choix |
| `ui-clear` | `( w -- )` | la vide |
| `ui-title!` | `( a n -- )` | le titre de la fenêtre |

## Boîtes de dialogue

| mot | pile | quoi |
|---|---|---|
| `ui-message` | `( a n -- )` | montre un message |
| `ui-ask` | `( a n -- f )` | une question, vrai pour Yes |
| `ui-file-open` | `( -- a n )` | le sélecteur de fichier ; n vaut 0 si annulé |
| `ui-file-save` | `( -- a n )` | le même, pour enregistrer |
| `ui-text-open` | `( -- a n )` | le texte d'un fichier choisi par l'utilisateur ; n vaut 0 si annulé |
| `ui-text-save` | `( a n -- f )` | demande un nom et y écrit le texte ; faux si annulé |
| `ui-screen-window` | `( f -- )` | dans le navigateur, `screen` s'ouvre dans une fenêtre de la page (voir plus bas) |
| `ui-screen-fullscreen` | `( f -- )` | dans le navigateur, `screen` prend toute la page, et tout l'écran si le navigateur le permet |
| `ui-screen-stop` | `( -- )` | dans le navigateur, un clic sur le dernier bouton arrête aussi l'écran qui tourne |
| `ui-colour-ask` | `( rgb -- rgb' )` | un choix de couleur, partant de rgb ; -1 si annulé |

`ui-message`, `ui-ask`, `ui-file-open`, `ui-file-save` et
`ui-colour-ask` sont différés : un bureau les montre dans des fenêtres à
lui (`ui_desktop.fs` le fait, pour ses programmes aussi).
`ui-native-message` et les autres mots `ui-native-...` restent ceux du
système ou du navigateur.

Un message de plusieurs lignes s'écrit entre `r|` et `|` (ou avec `s\"`
et `\n`, 255 caractères au plus). Dans le navigateur, une adresse
`https://` d'un message ou d'une question est un lien qui s'ouvre dans
un autre onglet ; avec IUP ou sur Haiku c'est du texte.

L'image de `ui-picture-button` a w sur h pixels à partir de l'adresse a,
4 octets chacun : rouge, vert, bleu, opacité (0 à 255, jusqu'à 256 sur
256). Elle est copiée : le même tampon sert pour le bouton suivant.

## Exécution, touches, temps

| mot | pile | quoi |
|---|---|---|
| `ui-run` | `( -- )` | affiche la fenêtre et lui obéit |
| `ui-quit` | `( -- )` | termine `ui-run` |
| `ui-onclose` | `( xt -- )` | la case de fermeture exécute xt, qui appelle `ui-quit` ou non |
| `ui-onkey` | `( xt -- )` | xt s'exécute sur une touche |
| `ui-key` | `( -- c )` | son code |
| `ui-after` | `( ms xt -- )` | xt s'exécute une fois, ms millisecondes plus tard |
| `ui-step` | `( -- )` | attend un événement et exécute son action |
| `ui-poll` | `( -- )` | exécute les actions en attente, sans attendre |
| `ui-onkeys` | `( xt -- )` | xt s'exécute quand une touche s'enfonce (`ui-mouse-kind` vaut `ui-key-down`) et se relâche (`ui-key-up`) sur la toile |

Redemander `ui-after` pour le même mot avant son exécution la repousse. Un
mot qui se redemande lui-même a besoin d'un `defer`.

`ui-step` sert à une boucle à soi dans une action, un terminal qui
attend une touche par exemple : les autres fenêtres restent vivantes
pendant ce temps. `ui-poll` sert à une boucle qui dessine sans attendre
(un jeu) : il exécute ce qui attend et rend la main aussitôt.

À côté des caractères, `ui-key` donne les mêmes codes sur tous les
systèmes (ceux d'IUP) : `ui-k-left`, `ui-k-right`, `ui-k-up`,
`ui-k-down`, `ui-k-home`, `ui-k-end`, `ui-k-pgup`, `ui-k-pgdn`,
`ui-k-del` ; Ctrl avec une lettre vaut `ui-k-ctrl` combiné (`or`) avec
la lettre en capitale (`ui-k-ctrl [char] Q or`), Maj avec l'une de ces
touches ajoute `ui-k-shift`. Entrée vaut 13, Échap 27 (IUP donne
`K_ESC`, changé en 27 par `lugiup.c`), Tab 9, retour arrière 8.

## Plusieurs fenêtres

`ui-window` appelé pendant que `ui-run` tourne (dans une action) crée
une autre fenêtre ; `ui-run` l'affiche alors et rend la main aussitôt,
et le premier `ui-run` obéit aux deux. Chaque fenêtre a ses éléments,
sa toile, ses touches et sa case de fermeture ; une action s'exécute
avec sa fenêtre courante, donc les mots de dessin et `ui-quit` vont à
elle.

| mot | pile | quoi |
|---|---|---|
| `ui-this` | `( -- win )` | la fenêtre en construction, ou dont l'action s'exécute |
| `ui-close` | `( win -- )` | cette fenêtre s'en va (la première termine `ui-run`) |
| `ui-onclosed` | `( xt -- )` | xt `( win -- )` s'exécute après la fermeture de toute fenêtre |
| `ui-front` | `( win -- )` | au-dessus des autres, plus réduite |
| `ui-use` | `( win -- )` | le dessin va à cette fenêtre, jusqu'au prochain événement |
| `ui-maximize` | `( -- )` | la fenêtre en construction prend tout l'écran |
| `ui-visible!` | `( f w -- )` | montre ou cache un élément ; caché, il ne prend pas de place, et la fenêtre s'agrandit ou se réduit avec ce qu'elle montre ; sur la poignée de `ui-code`, montre ou cache la liste des mots (la zone reste) |

`ui-quit` dans une seconde fenêtre ne ferme qu'elle. Jusqu'à 16
fenêtres.

## Un bureau, des fenêtres dans une fenêtre

`ui-area[` ... `]ui-area` place une zone dans la fenêtre en
construction. Les éléments déclarés entre les deux y vont, à l'endroit
que leur donne `ui-move` (les icônes d'un bureau), et chaque fenêtre
créée après est une fenêtre dans cette zone, encadrée par les éléments
de la boîte à outils : une barre de titre qui la déplace (un double clic
remplit la zone), des boutons qui la cachent (`ui-front` la ramène), lui
font remplir la zone ou la ferment, un coin qui la redimensionne. Elle
reste sur la zone, se ferme avec la fenêtre de la zone, et ses touches
et ses actions sont les siennes, comme pour les autres fenêtres.

| mot | pile | quoi |
|---|---|---|
| `ui-area[` | `( -- )` | une zone : les fenêtres créées après sont dedans |
| `]ui-area` | `( -- )` | la fin de ce qui y va |
| `ui-move` | `( x y w -- )` | un élément de la zone en x, y |
| `ui-icon` | `( a w h ta tn xt -- )` | un bouton plat, l'image au-dessus du texte ta tn, qui exécute xt ; glissé, il se déplace et xt s'exécute avec `ui-mouse-kind` = `ui-icon-moved`, `ui-mouse` sa nouvelle place |
| `ui-area-colour!` | `( rgb -- )` | la couleur de la zone |
| `ui-area-size!` | `( w h -- )` | une taille fixe de la zone, en pixels ; `0 0` : elle remplit sa fenêtre (au départ) |
| `ui-title-colour!` | `( rgb -- )` | la couleur des barres de titre des fenêtres intérieures ; -1 : l'habituelle |
| `ui-picture-menu[` | `( a w h -- )` | un bouton avec une image qui ouvre un menu : ses `ui-item` suivent |
| `]ui-picture-menu` | `( -- )` | sa fin |

Avec IUP les fenêtres intérieures sont faites d'éléments IUP dans la
zone (Linux ; Windows pas essayé) ; dans le navigateur ce sont des
boîtes de la page à l'intérieur ; sous Haiku ce sont des fenêtres sans
la bordure du système, flottant au-dessus de la seule fenêtre de la
zone, gardées sur sa zone et déplacées avec elle.

## La toile

Une par fenêtre. Elle commence blanche ; les couleurs sont en
`$RRGGBB` ; l'origine est en haut à gauche.

| mot | pile | quoi |
|---|---|---|
| `ui-canvas` | `( w h xt -- )` | une toile de cette taille ; xt s'exécute sur la souris |
| `ui-mouse` | `( -- x y )` | où est la souris, dans xt |
| `ui-mouse-kind` | `( -- n )` | `ui-down`, `ui-drag` ou `ui-up` (bouton gauche) ; `ui-hover` dans l'action de `ui-onhover` |
| `ui-onhover` | `( xt -- )` | xt s'exécute quand la souris bouge sur la toile sans bouton enfoncé : voir `ui-mouse` |
| `ui-browse` | `( a n -- )` | ouvre une adresse web (`http`, `https`) dans le navigateur ; sur le web, et quand c'est impossible, l'affiche dans un message |
| `ui-hand` | `( f -- )` | vrai : le pointeur sur la toile est une main, comme sur un lien ; faux : celui d'habitude |
| `ui-button-width` | `( n -- )` | les boutons faits après font n pixels de large, pour aligner des touches de textes différents ; 0 : la largeur du texte. Une bibliothèque plus ancienne l'ignore |
| `ui-button-color` | `( bg fg -- )` | les boutons faits après ont le fond bg et les lettres fg, en `$rrggbb` (`$d07818 $101010 ui-button-color`) ; un bg négatif rend les couleurs du système. Les couleurs ne suivent pas le mode sombre. Une bibliothèque plus ancienne l'ignore |
| `ui-stretch` | `( w -- )` | le widget w prend la place que la fenêtre lui laisse ; sa taille propre est le minimum (les touches d'une calculatrice). Aussi dans le navigateur. Une bibliothèque plus ancienne l'ignore |
| `ui-zoom` | `( -- )` | la fenêtre montrée ensuite : ses textes grandissent avec elle (selon le rapport de sa taille à la première) et elle n'est jamais plus petite qu'au début. Bibliothèques natives seulement (le navigateur ne fait rien) |
| `ui-width!` | `( n w -- )` | une largeur de n pixels pour le widget w (une liste) ; 0 rend la largeur de son contenu. Une bibliothèque plus ancienne l'ignore |
| `ui-recolor!` | `( bg fg w -- )` | le bouton w, déjà fait, prend le fond bg et les lettres fg (`$rrggbb`) ; un bg négatif rend les couleurs du système. Une bibliothèque plus ancienne l'ignore |
| `ui-font!` | `( pt w -- )` | le texte de l'étiquette ou du bouton w en pt points, en gras, même famille (le résultat d'une calculatrice). Une bibliothèque plus ancienne l'ignore |
| `ui-right!` | `( w -- )` | le texte d'une étiquette à droite (des nombres). Une bibliothèque plus ancienne l'ignore |
| `ui-button-focus` | `( f -- )` | faux : les boutons et listes déroulantes faits ensuite ne prennent pas le focus du clavier (un clic ou Tab le laisse où il était), si bien qu'une touche comme Entrée lue par `ui-onkey` n'appuie pas aussi sur un bouton ; vrai rétablit l'usage. Une bibliothèque plus ancienne que ce mot l'ignore |
| `ui-code-size!` | `( n -- )` | la taille du texte de `ui-code`, en points, de 6 à 48 (10 au départ) |
| `ui-code-theme!` | `( n -- )` | les couleurs de `ui-code` : 0 défaut, 1 colorforth, 2 défaut sur fond clair, 3 solarized, 4 colorforth et 5 solarized sur fond clair (les thèmes de `writhdeck`, avec leur fond) |
| `ui-code-wrap!` | `( f -- )` | les longues lignes de `ui-code` continuent dessous, ou non |
| `ui-dark@` | `( -- f )` | vrai en mode sombre. Sur le web il suit le bouton de chaque barre de titre (gardé par le navigateur, sinon le choix du système), et les fenêtres foncent ; ailleurs c'est seulement un état que fixe `ui-dark!`, les fenêtres gardent les couleurs du système |
| `ui-dark!` | `( f -- )` | mode sombre ou non ; lance l'action de `ui-ondark` |
| `ui-ondark` | `( xt -- )` | xt s'exécute quand le mode sombre change (le bouton, ou `ui-dark!`) : le programme redessine avec ses propres couleurs. La bibliothèque n'assombrit jamais une toile ni ses images |
| `ui-ink` | `( rgb -- )` | la couleur |
| `ui-pen` | `( n -- )` | l'épaisseur, de 1 à 64 |
| `ui-dot` | `( x y -- )` | un point |
| `ui-line` | `( x0 y0 x1 y1 -- )` | une ligne |
| `ui-rect` | `( x0 y0 x1 y1 -- )` | un rectangle, par deux coins |
| `ui-fill` | `( x0 y0 x1 y1 -- )` | un rectangle plein |
| `ui-circle` | `( x y r -- )` | un cercle |
| `ui-polygon` | `( a n -- )` | une forme pleine aux bords lissés |
| `ui-print` | `( a n x y -- )` | du texte dans l'encre, 8 sur 8 pixels par caractère |
| `ui-print-scale` | `( n -- )` | la taille de `ui-print`, 1 à 8 fois |
| `ui-erase` | `( -- )` | tout en blanc |
| `ui-keep` | `( -- )` | garde l'image, |
| `ui-restore` | `( -- )` | et la ramène : pour une forme en cours de tracé |
| `ui-pixel@` | `( x y -- rgb )` | un pixel, -1 en dehors |
| `ui-picture-save` | `( a n -- f )` | écrit un fichier PNG |
| `ui-picture-load` | `( a n -- f )` | lit une image en haut à gauche |
| `ui-pixels` | `( -- a )` | l'adresse des pixels, pour y écrire (pas dans le navigateur) |
| `ui-pixels-from` | `( a w h -- )` | une image de w sur h pixels, aussi grande que la toile le permet, ses proportions gardées, du noir autour |

`ui-polygon` prend n points à l'adresse a, une cellule x puis une
cellule y pour chacun, en seizièmes de pixel (`16 *` pour des pixels
entiers), 256 au plus. La forme est remplie avec la couleur, selon la
règle pair-impair.

`ui-pixels` donne les pixels de la toile, 4 octets chacun (rouge, vert,
bleu, opacité) depuis le haut à gauche, ligne après ligne : un programme
qui les écrit lui-même les voit à la prochaine attente (`ui-step`,
`ui-poll`). `ui-pixels-from` prend des pixels de la même sorte, de
n'importe quelle taille : le bureau montre ainsi les images de `gfx`,
pour qu'on puisse agrandir ou réduire leur fenêtre.

## Une toile qui suit la fenêtre

| mot | pile | quoi |
|---|---|---|
| `ui-onresize` | `( xt -- )` | la toile suit la fenêtre ; xt s'exécute à chaque taille |
| `ui-canvas-size` | `( -- w h )` | sa taille actuelle, en pixels |

Dire `ui-onresize` juste après `ui-canvas`. La fenêtre peut alors être
redimensionnée, par ses bords ou, dans le navigateur, par le coin en bas
à droite. Le dessin reste en haut à gauche et le reste est blanc : xt
redessine en général le tout.

## Programmes

* `examples/utils/ui_convert.fs` : températures, longueurs et poids,
  choisis par un menu.
* `examples/utils/ui_widgets.fs` : un de chaque élément dans une fenêtre
  (boutons, étiquettes, cases, un interrupteur, des boutons radio, des
  boîtes de texte, une boîte de nombre, des listes, un tableau, des
  onglets, un curseur, une barre de progression, une toile, un arbre).
* `examples/graphics/ui_draw.fs` : dessin libre, lignes, rectangles,
  cercles ; fichiers PNG ouverts et enregistrés.
* `examples/games/pig/ui_pig.fs` : le jeu de dés du cochon.
* `examples/games/chess/ui_chess.fs` : les échecs contre l'ordinateur,
  avec le moteur de `chess.fs` (voir `examples/games/chess/README.md`).
* `examples/games/draughts/ui_draughts.fs` : les dames sur 10x10, règles
  françaises, contre l'ordinateur (voir son README).
* `examples/games/qaranta/ui_qaranta.fs` : QARANTA, le jeu de Steve
  Gardner, contre l'ordinateur (voir son README).
* `examples/utils/ui_edit.fs` : un éditeur de texte à la manière de
  SciTE : jusqu'à huit fichiers en onglets, le Forth en couleurs avec la
  liste de ses mots, Ctrl+N, O, S, W, Ctrl+PgPréc et PgSuiv, le retour à
  la ligne dans le menu View (`ui-code-wrap!`). Les
  fichiers à ouvrir peuvent être nommés à la suite. Un fichier qui n'est
  pas du texte UTF-8 n'est pas ouvert. Tous les fichiers ont les
  couleurs du Forth, et un changement d'onglet remet le curseur en haut.
* `examples/utils/ui_live.fs` : Forth en direct : coller du code, "Run"
  montre ce qu'il a affiché et laissé sur la pile, Load et Save un
  fichier texte ; une cartouche TIC-80 tourne comme telle. Le code est
  en couleurs, avec à côté la liste des mots qu'il définit (`: nom`),
  un clic y mène ; "Clear window" vide le code et la sortie après une
  question. Dans le navigateur, la case "Run windowed" (cochée au
  départ) ouvre l'écran dans une fenêtre à côté de l'éditeur ;
  décochée, l'écran prend toute la page.
* `examples/utils/ui_desktop.fs` : un bureau fait de ces fenêtres, à
  l'aspect de la boîte à outils. Le logo en haut à gauche est un bouton
  avec son menu (les programmes des icônes, Lugforth live, un terminal
  Forth, les fichiers, les réglages, Quit) ; la barre à côté a un bouton
  par fenêtre qu'il a ouverte, un clic remet cette fenêtre au-dessus des
  autres. Ses icônes sont celles du bureau SDL (lignes `desk` de
  `lugforth.ini`), des boutons plats avec un emoji devant leur nom
  (gardé sans lui dans l'ini, que lit aussi le bureau SDL) : un clic (ou
  un double clic, au choix dans les réglages) en lance une, un glisser
  la déplace (sa place est gardée). Ce qu'elles lancent s'ouvre dans une
  fenêtre à l'intérieur du bureau : Lugforth live et les autres
  programmes des mots `ui`, les fichiers, les réglages, writhdeck dans
  une fenêtre de terminal (ed se tape dans la Console, il n'a pas
  d'icône ici, pas plus que le terminal Forth du bureau SDL : Console
  est la même invite), et l'écran d'un programme `gfx` (SDL dessine dans
  une fenêtre cachée, chaque `flip` copie l'image, les touches et la
  souris de cette fenêtre vont à `gfx` ; un à la fois), mis à l'échelle
  en gardant ses proportions, pour qu'on puisse réduire ou agrandir sa
  fenêtre, et plus petit qu'un bureau de taille fixe. Console ouvre la
  console SDL (celle de `lugforth --gui`) dans une telle fenêtre aussi,
  avec ce qu'elle lance (un jeu y tourne, Échap ou sa case de fermeture
  ramène l'invite). Les fichiers ont un bouton Delete, après une
  question (un dossier doit être vide). Les réglages choisissent la
  couleur du bureau, celle des barres de titre, une taille fixe du
  bureau (ou qui remplit la fenêtre), la taille des lettres du terminal
  Forth et un ou deux clics pour les icônes, et les icônes à cacher (une
  icône cachée reste dans le menu du logo), gardés dans `lugforth.ini`
  avec la taille de la dernière fenêtre de terminal (`desk-bg`,
  `desk-title`, `desk-area`, `desk-term`, `desk-term-font`,
  `desk-click`, `desk-hide` ; pas gardées dans le navigateur). Messages,
  questions, le choix d'une couleur et, hors du navigateur, le choix
  d'un fichier s'ouvrent aussi dans des fenêtres du bureau, ceux de ses
  programmes aussi. Dans le navigateur il n'y a ni fichiers ni
  éditeurs : leurs icônes sont écartées, et l'écran de `gfx` s'ouvre
  dans une fenêtre de la page à l'intérieur du bureau.

```sh
out/posix/lugforth examples/graphics/ui_draw.fs
```

Sur le web ce sont `terminal.html?run=ui_convert.fs`, `ui_draw.fs`,
`ui_pig.fs`, `ui_chess.fs`, `ui_draughts.fs`, `ui_live.fs`,
`ui_widgets.fs` et `ui_desktop.fs`.

## Dans le navigateur

`terminal.html?run=ui_draw.fs` lance un programme : la fenêtre est
dessinée dans la page, par-dessus le terminal, avec les éléments du
navigateur. Les mêmes mots, avec ces différences :

* La fenêtre se déplace par sa barre de titre, au-delà des bords de
  la page aussi (le point saisi reste dans la page, pour qu'on puisse
  la reprendre). Avec `ui-onresize` elle a une poignée dans son coin en
  bas à droite.
* Sa barre de titre a, comme sur un bureau, un bouton pour réduire (la
  fenêtre devient sa barre de titre, en bas à gauche) et un pour
  agrandir (toute la page ; un double clic sur le titre fait de même).
  Agrandie, les boîtes de texte grandissent, et un canevas avec
  `ui-onresize` prend la place qui reste.

* Il n'y a pas de chemins de fichiers. `ui-file-open` demande une image
  à l'utilisateur, que `ui-picture-load` connaît ensuite par son nom.
  `ui-file-save` demande un nom, et `ui-picture-save` télécharge le
  fichier PNG. `ui-text-open` lit le fichier texte choisi,
  `ui-text-save` télécharge le texte sous le nom donné.
* Un texte donné à Forth (`ui-text@`, `ui-text-open`) passe par un
  tampon de 32 Ko qui grandit dans le dictionnaire pour un texte plus
  long ; il n'est coupé, avec un message, que si le dictionnaire (4 Mo
  en tout) n'a plus de place.
* `-1 ui-screen-window` : `screen` (gfx, TIC-80) s'ouvre alors dans une
  fenêtre de la page, de la taille demandée, déplacée par sa barre de
  titre, sa case de fermeture valant `quit!`, au lieu de couvrir toute
  la page ; `0 ui-screen-window` revient en arrière. Ailleurs il ne
  fait rien : SDL ouvre déjà une fenêtre. Cette fenêtre a aussi les
  boutons réduire et agrandir (agrandie, l'image grandit pour remplir),
  et laisse la page utilisable : on peut taper dans une boîte de texte
  de la fenêtre `ui` pendant que le programme tourne (les touches
  reviennent au programme après un clic sur son image).
* `ui-screen-stop`, après un bouton : un clic dessus pendant qu'un
  écran est ouvert arrête le programme comme sa case de fermeture, puis
  son action s'exécute. `ui_live.fs` s'en sert pour que Run relance le
  programme avec le code tel qu'il est, au même endroit.
* Les boîtes de dialogue sont des boîtes de la page, avec les mêmes
  boutons.
* `bye` après `ui` ne fait rien : les programmes finissent par
  `ui-run bye`, et l'invite est là une fois la fenêtre fermée.
* Les cellules ont 32 bits : un programme qui a besoin de grands nombres
  utilise des doubles cellules, comme le convertisseur.
* `include nom` lit un fichier servi à côté de la page
  (`include media/dice.f`) ; les autres systèmes l'ont déjà.

## Sous gforth

Les mêmes mots tournent sous gforth 1.0 ou plus, sur la même
bibliothèque `liblugiup.so` :
`gforth ports/gforth/ui.fs votre_programme.fs` (ou `require` depuis le
programme). La bibliothèque n'appelle jamais Forth, donc gforth n'a qu'à
appeler ses fonctions, ce que fait son interface C (gcc est nécessaire
au premier chargement). La bibliothèque est cherchée dans
`$LUGFORTH_UI`, sinon dans `out/iup`. Le fichier est une copie de
`ports/posix/ui.fs` avec la liste des fonctions à la manière de gforth ;
`make -C ports/gforth test` lance ses tests ;
`gforth ports/gforth/lugforth.fs programme.fs` est la couche générale,
qui le charge à `ui` (un écran ou `xvfb-run`). Le son et le minuteur de
SDL2 n'y sont pas : `ports/gforth/audio_pipe.fs` donne `audio-queue` et
les autres par un tube vers `aplay`, et
`examples/music/sid/ui_sidplayer.fs` tourne dessus. La couche existe
aussi en un seul fichier, `lugforth-gforth-VERSION.fs` parmi les
fichiers d'une release (ou `make -C ports/gforth one`) :
`gforth lugforth-gforth.fs programme.fs`, avec `liblugiup.so` à côté
pour `ui`.

## Limites

* Une toile par fenêtre. Les éléments d'une fenêtre se déclarent tous
  avant son `ui-run`.
* Pendant qu'un programme `gfx` lancé du bureau tourne, les autres
  fenêtres ne répondent que quand il appelle `flip` ou `events`.
* Pendant qu'une action s'exécute, la fenêtre attend : un long calcul la
  fige.
* Avec la fenêtre console (`--gui`), la console n'est pas redessinée
  pendant `ui-run`.
* Avec `--gui`, taper `ui` avant de définir ses propres mots : il change
  l'ordre de recherche, et ce qui était défini avant n'est plus trouvé.
* Haiku avec IUP : l'application ne répond pas à `hey`, et sans doute ni
  au "Quitter" de la Deskbar ni à l'arrêt du système, pendant `ui-run`.
  La case de fermeture de la fenêtre marche. La bibliothèque native
  répond, et une demande de fermeture fait comme la case (essayé depuis
  un terminal, pas avec `--gui`).

# 3D : les mots `opengl`

Quelques mots pour dessiner en 3D avec la carte graphique, les mêmes
sous Linux (OpenGL ES 3.0, via SDL2) et dans la page web (WebGL 2).
C'est un premier jeu, réduit : shaders, tampons de flottants, uniformes
et triangles. Pas encore de textures.

```
lugforth examples/graphics/gl_demo.fs
```

L'exemple dessine les lettres `: LugForth ;`, une petite maison
construite par le programme, et une maison lue dans un modèle OBJ.
Glisser pour tourner, espace ou un clic pour la scène suivante, Échap
pour quitter. Sur le web, c'est la page `gl_demo.html`, avec le même
fichier Forth.

Il faut : sous Linux, libSDL2 et un pilote OpenGL ES 3.0 ; sous Windows,
un pilote OpenGL ES 3.0 ou OpenGL 3.3 (la DLL SDL2 est dans le zip) ;
dans un navigateur, WebGL 2. Pas dans les binaires statiques. Cela ne
marchera pas tel quel sous macOS, qui n'a pas OpenGL ES. Pas essayé sous
Haiku ni Termux.

## Fenêtre et images

`opengl` charge les mots, et `gfx` avec eux : `events`, `pressed?`,
`mouse-x`, `mouse-y`, `quit?`, `title`, `dt` marchent comme dans
[07_GFX_fr.md](07_GFX_fr.md). Les mots de dessin de `gfx` (`box`, `line`,
`text`...) ne dessinent pas dans une fenêtre 3D.

| mot | pile | effet |
|---|---|---|
| `gl-screen` | `( w h -- )` | ouvre la fenêtre (le canvas), test de profondeur actif |
| `gl-close` | `( -- )` | la ferme |
| `gl-size` | `( -- w h )` | pixels du dessin (suit la fenêtre) |
| `gl-clear` | `( couleur -- )` | efface avec les 4 flottants à `couleur`, et la profondeur |
| `gl-flip` | `( -- )` | montre le dessin, attend l'écran |
| `gl-version` | `( -- a n )` | le texte de version du pilote |

## Shaders et uniformes

| mot | pile | effet |
|---|---|---|
| `gl-program` | `( va vn fa fn -- programme )` | compile les shaders de sommets et de fragments, les lie ; en cas d'erreur affiche le journal et lève -1 |
| `gl-use` | `( programme -- )` | le programme des dessins suivants |
| `gl-delete-program` | `( programme -- )` | |
| `gl-uniform` | `( programme a n -- emplacement )` | -1 s'il n'y a pas d'uniforme de ce nom |
| `gl-vec3`, `gl-vec4` | `( emplacement a -- )` | le règle avec 3 ou 4 flottants |
| `gl-matrix` | `( emplacement a -- )` | une matrice 4x4 : 16 flottants, colonne par colonne |

Les shaders sont en GLSL ES 3.00. N'écris ni leur ligne `#version` ni
une précision par défaut : `gl-program` les ajoute.

## Sommets et dessin

| mot | pile | effet |
|---|---|---|
| `gl-buffer` | `( a n -- tampon )` | copie `n` octets de flottants sur la carte, le laisse lié |
| `gl-bind` | `( tampon -- )` | le tampon que lit `gl-pointer` |
| `gl-delete-buffer` | `( tampon -- )` | |
| `gl-pointer` | `( index taille pas décalage -- )` | l'attribut `index` (`layout(location = n)`) prend `taille` flottants tous les `pas` octets |
| `gl-triangles` | `( premier nombre -- )` | dessine `nombre` sommets en triangles |
| `gl-lines` | `( premier nombre -- )` | de même, en segments |
| `gl-cull` | `( f -- )` | écarte les faces arrière si `f` n'est pas 0 |
| `gl-error` | `( -- n )` | 0 si tout va bien |
| `gl-pixel@` | `( x y -- $rrvvbb )` | lit un pixel avant `gl-flip` |

Rappelle `gl-pointer` après chaque `gl-bind`.

## Fichiers et modèles OBJ

| mot | pile | effet |
|---|---|---|
| `gl-file` | `( a n -- a' n' )` | lit un fichier entier dans le dictionnaire (sur le web : chargé à côté de la page) |

`examples/graphics/gl_obj.fs` lit les modèles Wavefront OBJ avec leurs
couleurs MTL. C'est du Forth seul : aucune fenêtre n'est nécessaire.

```
opengl
include gl_obj.fs
s" model.mtl" gl-file obj-colors
2e obj-scale sf!
s" model.obj" gl-file obj-mesh   ( -- a octets )
gl-buffer                        ( après gl-screen : la carte les a )
```

`obj-mesh` donne trois sommets par triangle, chacun de 9 flottants
(position, normale, couleur ; `obj-corner` est sa taille en octets). Les
positions sont multipliées par `obj-scale` puis déplacées de `obj-dx`,
`obj-dy`, `obj-dz`. Il lit `v`, `vn`, `f` (avec autant de sommets qu'on
veut, indices négatifs compris), `usemtl`, `newmtl` et `Kd` ; il laisse
les textures de côté.

Beaucoup de modèles prennent leurs couleurs dans une image, une palette.
`tools/obj_bake.py` en fait des matériaux `Kd` unis (il lui faut Python
et Pillow). La maison et l'arbre de l'exemple viennent ainsi de « City
Kit Suburban » de [Kenney](https://www.kenney.nl) (CC0).

## Un visualiseur de modèles

```
lugforth examples/graphics/gl_viewer.fs
```

Une fenêtre de boutons (les [mots ui](10_UI_fr.md)) à côté d'une fenêtre
3D. `Open...` cherche un fichier OBJ avec le sélecteur du système ; le
fichier MTL qu'il nomme est lu dans le même dossier, et le modèle est
centré et mis à l'échelle. `Zoom +` et `Zoom -` (ou la molette), `Spin`
(rotation), `Turn upright` (pour les modèles dont le haut est z), `Reset
view`, `Quit` ; glisser dans la fenêtre 3D pour tourner.

Il faut la bibliothèque ui (`make -C ports/iup`) en plus d'OpenGL ES.
Pas sur le web. Les textures ne sont pas affichées : un modèle qui prend
ses couleurs dans une image sort uni (voir `tools/obj_bake.py`
ci-dessus). Un modèle de plus d'un huitième environ de la mémoire libre
est refusé.

## Un triangle

```
opengl

: vs r|
layout(location = 0) in vec2 place;
void main() { gl_Position = vec4(place, 0.0, 1.0); }
| ;
: fs r|
out vec4 color;
void main() { color = vec4(1.0, 0.6, 0.1, 1.0); }
| ;

create triangle  -0.8e sf, -0.8e sf,  0.8e sf, -0.8e sf,  0e sf, 0.8e sf,
create black  0e sf, 0e sf, 0e sf, 1e sf,

: demo ( -- )
  400 400 gl-screen
  vs fs gl-program gl-use
  triangle 24 gl-buffer drop
  0 2 8 0 gl-pointer
  begin events  black gl-clear  0 3 gl-triangles  gl-flip
  key-esc pressed? quit? or until
  gl-close ;
demo
```

## Les flottants

Couleurs, matrices et sommets sont lus en mémoire, en flottants 32 bits
écrits par `sf!` et `sf,`. Les appels C de Lugforth ne savent pas passer
un flottant par valeur : aucune fonction GL qui en prend un n'est liée
(`glClearColor`, `glUniform1f`...). Les matrices sont calculées en
Forth : voir `examples/graphics/gl_demo.fs`.

## Une illusion : le carrousel

`lugforth examples/graphics/spin_illusion/gl_carousel.fs` dessine un
carrousel sans indice de profondeur : il tourne dans un sens ou dans
l'autre, selon ce que l'oeil décide. Gauche et droite poussent la
rotation de ce côté (en passant par le point mort, elle repart dans
l'autre sens), Espace l'inverse, haut et bas l'inclinaison, `p` montre
la profondeur.

`lugforth examples/graphics/spin_illusion/gl_bowl.fs` est une boule
granuleuse coupée par une couronne de cinq pointes, au bord lumineux et
fin : l'intérieur, vu par l'ouverture, est dessiné comme l'extérieur,
donc elle peut tourner dans les deux sens. Mêmes touches que la flèche.

`lugforth examples/graphics/spin_illusion/gl_crescent.fs` est un oeil
plat, courbé en un arc de cercle régulier plus profond qu'un demi-cercle
(de profil une demi-lune, de face un oeil), granuleux, au bord violet
lumineux et aux nervures discrètes, tournant autour de la verticale.
Rien ne dit quelle face est proche, donc il peut tourner dans les deux
sens. Une barre en haut a des boutons - et + pour l'arc (degrés), la
largeur (pour cent) et la vitesse. Gauche et droite changent la rotation
par petits pas (une poussée contre elle l'arrête d'abord), Espace arrête
puis repart dans l'autre sens, haut et bas inclinent, un glissé de
souris le tourne et l'incline à la main, Échap quitte. Sur le web, c'est
la page `gl_crescent.html`. Les quatre illusions sont dans
`examples/graphics/spin_illusion/`.

`lugforth examples/graphics/spin_illusion/gl_arrow.fs` est la même
illusion avec une flèche en 3D : un contour lumineux et un pointillé,
rien ne dit quel bout vient vers vous. Mêmes touches, sauf `p` (pas de
profondeur à montrer).

`lugforth examples/games/qaranta/gl_qaranta.fs` est le jeu de plateau
QARANTA en 3D, contre l'ordinateur : glisser tourne le plateau, cliquer
une pièce puis une case (les disques verts montrent où elle peut aller).

`lugforth examples/games/chess/gl_chess.fs` est les échecs en 3D contre
l'ordinateur, les pièces tournées au tour ; les touches et la souris sont
celles de QARANTA.

## Un tissu sur une forme

`lugforth examples/graphics/gl_cloth.fs` fait tomber un tissu de masses
et de ressorts sur une boule, un cube, un cône, une pyramide ou une
trémie (touche `s` ou bouton `shp` ; la forme suivante à chaque chute),
calculé avec les mots sur des tableaux
de flottants (ou un ressort à la fois en Forth : touche `f`), les
triangles refaits à chaque image (page `gl_cloth.html`). Il prend un
maillage plus fin à chaque chute tant qu'il suit, jusqu'à 100 x 100 ;
+ et - le choisissent. Les flèches déplacent la forme sur le sol, un
glissé de la souris tourne la vue à 360°, dans tous les sens.
`gfx_cloth.fs` dessine le même tissu en lignes, sans carte graphique.

## Tests

```
xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null
out/posix/lugforth examples/graphics/gl_obj_tests.fs </dev/null
```

# Les mots de Lugforth

La référence de tous les mots, tels que les interpréteurs les énumèrent.
**Les descriptions sont en anglais.** Colonnes : **Word** le mot,
**Stack** son effet sur la pile, **What it does** ce qu'il fait, **P**
version Linux, **W** version web, **Layer** sa couche sous Linux. Les
mots graphiques, de fenêtres et OpenGL ont leurs propres chapitres,
comme les primitives, avec leur code en C et en Forth.

## Le vocabulaire `forth`

654 mots.


### Arguments

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `argc` | `( -- n )` | The number of command line arguments. | P - | lugforth |
| `argv` | `( n -- a n )` | Command line argument number n, as a string (0 is the program, 1 the script). | P - | lugforth |

### Assembler

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `asm` | `( -- )` | Vocabulary of the inline assembler for the native CPU. See `common/assembler.fs`. | P W | apps |

### Blocks

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `block` | `( n -- a )` | ANS. Get a 1024 byte block | P - | forth |
| `block-fid` | `( -- n )` | Value. The file handle of the file that holds the blocks, -1 if none. | P - | lugforth |
| `block-id` | `( -- n )` | Value. The number of the block now in the block buffer, -1 if none. | P - | lugforth |
| `buffer` | `( n -- a )` | ANS. Get a 1024 byte block without regard to old contents | P - | forth |
| `copy` | `( from to -- )` | Copies a block to another block. | P - | lugforth |
| `default-use` | `( -- )` | Deferred word run to open the default block file, `blocks.fb`. | P - | lugforth |
| `editor` | `( -- )` | Vocabulary of the block editor. | P - | forth |
| `empty-buffers` | `( -- )` | ANS. Empty all buffers | P - | forth |
| `flush` | `( -- )` | ANS. Save and empty all buffers | P - | forth |
| `list` | `( n -- )` | ANS. List a block | P - | forth |
| `load` | `( n -- )` | ANS. Evaluate a block | P - | forth |
| `save-buffers` | `( -- )` | ANS. Save all buffers | P - | forth |
| `scr` | `( -- a )` | ANS. Pointer to last listed block | P - | forth |
| `thru` | `( a b -- )` | ANS. Load blocks a thru b | P - | forth |
| `update` | `( -- )` | ANS. Mark the last block modified | P - | forth |
| `use` | `( "name" -- )` | Use "name" as the blockfile, e.g. USE /spiffs/foo | P - | lugforth |

### Boot and system

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `#!` | `( -- )` | Skips the rest of the line, so a script can start with `#! /usr/bin/env lugforth`. Immediate. | P W | lugforth |
| `aft` | `( -- )` | eForth loop word: in `n for A aft B then C next`, A runs only the first time round, B every other time, C every time. | P W | lugforth |
| `binary` | `( -- )` | Sets the number base to 2. | P W | lugforth |
| `echo` | `( -- a )` | Variable. Typed characters are echoed while it is true. | P W | lugforth |
| `extend-line` | `( -- f )` | the input goes on to the end of the next line: false at the end of the file | P W | lugforth |
| `extract` | `( n base -- n2 c )` | Pictured numeric output: splits off the last digit of n. | P W | lugforth |
| `for` | `( n -- )` | eForth counted loop: `n for ... next` runs the body n+1 times, `r@` gives the count from n down to 0. | P W | lugforth |
| `fp0` | `( -- a )` | The float stack pointer at the start. | P W | lugforth |
| `help` | `( -- )` | Same as `info`. | P W | forth |
| `hld` | `( -- a )` | Variable. The position in the pictured numeric output buffer. | P W | lugforth |
| `info` | `( -- )` | Prints the version, the revision and the date of the build, the free dictionary, the stacks and a few hints. | P W | forth |
| `K` | `( -- n )` | The index of the third enclosing `do` loop, after `i` and `j`. | P W | lugforth |
| `n.` | `( n -- )` | Prints a number without a trailing space. | P W | lugforth |
| `next` | `( -- )` | Ends a `for` loop. | P W | lugforth |
| `octal` | `( -- )` | Sets the number base to 8. | P W | lugforth |
| `parse-more` | `( ch -- a n )` | as parse, but over as many lines of a file as it takes to find ch | P W | lugforth |
| `parse-name-more` | `( -- a n )` | the next name, over as many lines of a file as it takes: empty at the end | P W | lugforth |
| `postpone,` | `( xt -- )` | Compiles a word the way `postpone` would. | P W | lugforth |
| `prompt` | `( -- )` | Deferred word that prints the input prompt. | P W | lugforth |
| `rp0` | `( -- a )` | The return stack pointer at the start. | P W | lugforth |
| `r~` | `( "string~" -- a n )` | Raw string ending with `~`, on several lines if needed: `r~ text with \| bars ~`. Like `r"` and `r\|`, it needs no escapes. | P W | lugforth |
| `s>zt` | `( a n -- z )` | a transient s>z: here stays where it was, so a file word does not move pad | P W | lugforth |
| `script-bye` | `( -- )` | Ends a script: leaves the program when it ran from a file, and does nothing at the prompt. | P W | lugforth |
| `sp0` | `( -- a )` | The data stack pointer at the start. | P W | lugforth |
| `str` | `( n -- a u )` | Converts a signed number to a string in the current base. | P W | lugforth |
| `structures` | `( -- )` | Vocabulary for building C-style structures. | P W | lugforth |
| `tib` | `( -- a )` | The address of the terminal input buffer. | P W | lugforth |
| `used` | `( -- n )` | The number of bytes of the dictionary in use. | P W | lugforth |

### Desktop

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `graphics` | `( -- )` | Lazy loaded generic graphics interface (a window and a back buffer, on X11 or the web). See `common/graphics.fs`, `lib/x11_graphics.fs`. | P - | apps |

### Dictionary Images and Startup

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `remember` | `( -- )` | Save a snapshot to the default file (./myforth or /spiffs/myforth on ESP32). | P - | lugforth |
| `reset` | `( -- )` | Delete the default filename. | P - | lugforth |
| `restore` | `( "name" -- )` | Restore a snapshot from a file. | P - | lugforth |
| `revive` | `( -- )` | Restore the default filename. | P - | lugforth |
| `save` | `( "name" -- )` | Saves a snapshot of the current dictionary to a file. | P - | lugforth |
| `startup:` | `( "name" -- )` | Save a snapshot to the default file arranging for "name" to be run on startup. | P - | lugforth |

### Dictionary entries

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `>flags` | `( xt -- n )` | The flag byte of a definition (bit 0 is set for immediate words). | P W | lugforth |
| `>flags&` | `( xt -- a )` | The address of the flag byte of a definition. | P W | lugforth |
| `>link` | `( xt -- xt2 )` | The definition that comes before this one in its vocabulary. | P W | lugforth |
| `>link&` | `( xt -- a )` | The address of the link field of a definition. | P W | lugforth |
| `>name` | `( xt -- a n )` | The name of a definition, as a string. | P W | lugforth |
| `>params` | `( xt -- n )` | The number of parameter cells a definition keeps in its header. | P W | lugforth |
| `>size` | `( xt -- n )` | The size in bytes of a definition header: name, flags, link and its parameter cells. | P W | lugforth |

### Files

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `BIN` | `( fam -- fam' )` | ANS. The same way of opening a file, for bytes and not text: `r/o bin`. | P - | forth |
| `blocks-editor` | `( n -- )` | Full screen editor of block n of the file chosen with use, as in `1 blocks-editor`; with an empty stack, the block last listed. `blocks-editor 1` works too. Compiled on first use. | P - | apps |
| `close-dir` | `( dh -- ior )` | Closes a directory opened with `open-dir`. | P - | lugforth |
| `close-file` | `( fh -- ior )` | ANS. Closes a file; ior is 0 when all went well. | P - | forth |
| `create-file` | `( a n fam -- fh ior )` | ANS. Makes the file named a n, empty, and opens it. | P - | forth |
| `delete-file` | `( a n -- ior )` | ANS. Deletes the file named a n. | P - | forth |
| `file-exists?` | `( a n -- f )` | True if the named file can be opened. | P - | lugforth |
| `file-position` | `( fh -- ud ior )` | ANS. Where the next read or write will be, in characters from the start (a double). | P - | forth |
| `file-size` | `( fh -- ud ior )` | ANS. The size of an open file (a double). | P - | forth |
| `included?` | `( a n -- f )` | True if the file was already included. | P - | lugforth |
| `needs` | `( "name" -- )` | Includes a file unless it was already included. | P - | forth |
| `NON-BLOCK` | `( fh -- ior )` | Puts an open file or socket in non-blocking mode. | P - | lugforth |
| `open-dir` | `( a n -- dh ior )` | Opens a directory by name. | P - | lugforth |
| `open-file` | `( a n fam -- fh ior )` | ANS. Opens the file named a n; fam is `r/o`, `w/o` or `r/w`. ior is 0 when all went well. | P - | forth |
| `R/O` | `( -- fam )` | ANS. To open a file for reading only. | P - | forth |
| `R/W` | `( -- fam )` | ANS. To open a file for reading and writing. | P - | forth |
| `read-dir` | `( dh -- a n )` | The name of the next entry of an open directory, or 0 at the end. | P - | lugforth |
| `read-file` | `( a n fh -- n2 ior )` | ANS. Reads up to n characters to a; n2 is how many came, 0 at the end of the file. | P - | forth |
| `reposition-file` | `( ud fh -- ior )` | ANS. The next read or write will be at the place ud. | P - | forth |
| `require` | `( "name" -- )` |  | P - | forth |
| `streams` | `( -- )` | Vocabulary of byte streams (ring buffers). | P - | lugforth |
| `visual` | `( -- )` | Lazy loaded visual (full screen) editor. | P - | apps |
| `W/O` | `( -- fam )` | ANS. To open a file for writing only. | P - | forth |
| `write-file` | `( a n fh -- ior )` | ANS. Writes the n characters at a. | P - | forth |

### Floating-Point

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `#fs` | `( r -- )` | Pictured numeric output for a float: adds its digits (and a minus sign) to the number being built. Used by `f.`. | P W | lugforth |
| `1/F` | `( r -- r2 )` | The inverse of a float, 1/r. | P W | lugforth |
| `afliteral` | `( r -- )` | Compiles a float as a literal. Immediate. | P W | lugforth |
| `F*` | `( F: r1 r2 -- r3 )` | ANS. Multiplies two floats. | P W | forth |
| `F+` | `( F: r1 r2 -- r3 )` | ANS. Adds two floats. | P W | forth |
| `f,` | `( r -- )` |  | P W | lugforth |
| `F-` | `( F: r1 r2 -- r3 )` | ANS. Subtracts: r1 - r2. | P W | forth |
| `f.s` | `( -- )` | Print float stack. | P W | lugforth |
| `F/` | `( F: r1 r2 -- r3 )` | ANS. Divides: r1 / r2. | P W | forth |
| `F0<` | `( F: r -- ) ( -- f )` | ANS. True when r is below zero. | P W | forth |
| `F0=` | `( F: r -- ) ( -- f )` | ANS. True when r is zero. | P W | forth |
| `F<` | `( F: r1 r2 -- ) ( -- f )` | ANS. True when r1 is smaller than r2. | P W | forth |
| `F<=` | `( r1 r2 -- f )` | True if r1 is less than or equal to r2. | P W | lugforth |
| `F<>` | `( r1 r2 -- f )` | True if r1 and r2 are different. | P W | lugforth |
| `F=` | `( r1 r2 -- f )` | True if r1 and r2 are equal. | P W | lugforth |
| `F>` | `( r1 r2 -- f )` | True if r1 is greater than r2. | P W | lugforth |
| `F>=` | `( r1 r2 -- f )` | True if r1 is greater than or equal to r2. | P W | lugforth |
| `F>S` | `( F: r -- ) ( -- n )` | ANS. The float as an integer; what is after the point is dropped. | P W | forth |
| `fconstant` | `( F: r "name" -- )` | ANS. Makes a constant that holds a float: `3.14e fconstant about-pi`. | P W | forth |
| `FDROP` | `( F: r -- )` | ANS. Drops the top float. | P W | forth |
| `FDUP` | `( F: r -- r r )` | ANS. Copies the top float. | P W | forth |
| `fliteral` | `( r -- )` | ANS. IMMEDIATE | P W | forth |
| `FNIP` | `( ra rb -- rb )` | Drops the float below the top of the float stack. | P W | lugforth |
| `FOVER` | `( F: r1 r2 -- r1 r2 r1 )` | ANS. Copies the second float to the top. | P W | forth |
| `FP!` | `( a -- )` | Sets the float stack pointer. | P W | lugforth |
| `FP@` | `( -- a )` | The float stack pointer. | P W | lugforth |
| `FSQRT` | `( F: r1 -- r2 )` | ANS. The square root. | P W | forth |
| `FSWAP` | `( F: r1 r2 -- r2 r1 )` | ANS. Swaps the two top floats. | P W | forth |
| `fvariable` | `( "name" -- )` | ANS. Makes a variable that holds a float, read with `f@` and written with `f!`. | P W | forth |
| `PI` | `( -- r )` | The constant pi. | P W | lugforth |
| `S>F` | `( n -- ) ( F: -- r )` | ANS. The integer as a float. | P W | forth |
| `SF!` | `( r a -- )` | ANS. Single precision store | P W | forth |
| `sf,` | `( r -- )` | Compiles a float into the dictionary. | P W | lugforth |
| `SF@` | `( a -- r )` | ANS. Single precision load | P W | forth |
| `SFLOAT` | `( -- 4 )` | Constant, the size in bytes of a float (single precision). | P W | lugforth |
| `SFLOAT+` | `( a -- a2 )` | ANS. The next address in an array of 4 byte floats. | P W | forth |
| `SFLOATS` | `( n -- n2 )` | ANS. The size of n floats of 4 bytes. | P W | forth |
| `V*` | `( a b c n -- )` |  | P W | lugforth |
| `V+` | `( a b c n -- )` |  | P W | lugforth |
| `V-` | `( a b c n -- )` |  | P W | lugforth |
| `V/` | `( a b c n -- )` |  | P W | lugforth |
| `VAXPY` | `( a b c n F: r -- )` |  | P W | lugforth |
| `VCLAMP` | `( a c n F: lo hi -- )` |  | P W | lugforth |
| `VDOT` | `( a b n -- F: r )` |  | P W | lugforth |
| `VFILL` | `( a n F: r -- )` |  | P W | lugforth |
| `VGATHER` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSCALE` | `( a c n F: m k -- )` |  | P W | lugforth |
| `VSCATTER+` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSQRT` | `( a c n -- )` |  | P W | lugforth |

### Interpret Time Conditions

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `[ELSE]` | `( -- )` | ANS. Interpret time ELSE. | P W | forth |
| `[IF]` | `( f -- )` | ANS. Conditionally interpret the text the follows. | P W | forth |
| `[THEN]` | `( -- )` | ANS. Interpret time THEN. | P W | forth |
| `banner-off` | `( -- )` | A script run from the command line calls it: no banner (version, logo, hint) is printed after it, the prompt only. | P W | lugforth |
| `DEFINED?` | `( "name" -- xt\|0 )` | Check if a word exists (works at compile time too). | P W | lugforth |

### Linux Opcodes

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `DLSYM` | `( module name-z -- fn )` | C `dlsym`: the address of a symbol in a shared library, or of the main program's symbols when module is 0. | P - | lugforth |

### Locals

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `+to` | `( n "name" -- )` | Adds n to a `value` or a local: `1 +to count`. | P W | lugforth |
| `{` | `( "names" -- )` | Declares locals: `{ a b -- c }`. The values are taken from the stack; what follows `--` is only a comment. | P W | lugforth |

### Null Terminated Strings

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `s>z` | `( a n -- z )` | Conver a counted string string to null terminated (copies string to heap) | P W | lugforth |
| `z"` | `( "string" -- z )` | Creates a null terminated string on the heap | P W | lugforth |
| `z>s` | `( z -- a n )` | Convert a null terminated string to a counted string | P W | lugforth |

### Primitives

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `(FIND)` |  |  | P W | lugforth |
| `-rot` | `( a b c -- c a b )` | The reverse of `rot`. | P W | lugforth |
| `3dup` | `( a b c -- a b c a b c )` | Duplicates the top three cells. | P W | lugforth |
| `4*` | `( n -- n*4 )` | Multiplies by 4. | P W | lugforth |
| `4/` | `( n -- n/4 )` | Divides by 4 with an arithmetic shift. | P W | lugforth |
| `<=` | `( a b -- f )` | True if a is less than or equal to b. | P W | lugforth |
| `>=` | `( a b -- f )` | True if a is greater than or equal to b. | P W | lugforth |
| `ARSHIFT` | `( n u -- n2 )` | Shifts n right by u bits, keeping the sign. | P W | lugforth |
| `CELL` | `( -- n )` | The size of a cell in bytes. | P W | lugforth |
| `cell/` | `( n -- n2 )` | Divides a size in bytes by the size of a cell. | P W | lugforth |
| `context` | `( -- a )` | The address of the top of the search order. | P W | lugforth |
| `current` | `( -- a )` | The address of the variable that says which vocabulary `definitions` go to. | P W | lugforth |
| `L!` | `( n a -- )` | Stores the low 32 bits of n at address a. | P W | lugforth |
| `latestxt` | `( -- xt )` | The execution token of the word defined last. | P W | lugforth |
| `nl` | `( -- n )` | The newline character, 10. | P W | lugforth |
| `rdrop` | `( r: n -- )` |  | P W | lugforth |
| `RP!` | `( a -- )` | Sets the return stack pointer. | P W | lugforth |
| `RP@` | `( -- a )` | The return stack pointer. | P W | lugforth |
| `SL@` | `( a -- n )` | Fetches a signed 32 bit number. | P W | lugforth |
| `SP!` | `( a -- )` | Sets the data stack pointer. | P W | lugforth |
| `SP@` | `( -- a )` | The data stack pointer. | P W | lugforth |
| `SW@` | `( a -- n )` | Fetches a signed 16 bit number. | P W | lugforth |
| `U/MOD` | `( u u2 -- rem quot )` | Unsigned division with the remainder. | P W | lugforth |
| `UL@` | `( a -- u )` | Fetches an unsigned 32 bit number. | P W | lugforth |
| `UW@` | `( a -- u )` | Fetches an unsigned 16 bit number. | P W | lugforth |
| `W!` | `( n a -- )` | Stores the low 16 bits of n at address a. | P W | lugforth |

### Raw Strings

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `r"` | `( "string" -- a n )` | Creates a temporary counted string | P W | lugforth |
| `r\|` | `( string\| -- a n )` | Creates a temporary counted string ending with \| | P W | lugforth |

### Shell Utilities

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `cat` | `( "path" -- )` | Print contents of "path" file. | P - | shell |
| `cd` | `( "path" -- )` | Change director to "path". | P - | shell |
| `cp` | `( "src" "dst" -- )` | Copy "src" file to "dst". | P - | shell |
| `ls` | `( "path" -- )` | List files or directories in "path". | P - | shell |
| `mkdir` | `( "path" -- )` | Create directory "path". | P - | shell |
| `mv` | `( "src" "dst" -- )` | Rename "src" file to "dst". | P - | shell |
| `pwd` | `( -- )` | Print current directory. | P - | shell |
| `rm` | `( "path" -- )` | Remove "path" file. | P - | shell |
| `rmdir` | `( "path" -- )` | Remove directory "path". | P - | shell |
| `touch` | `( "path" -- )` | Create "path" file if it doesn't exist. | P - | shell |

### System

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `ms` | `( n -- )` | ANS. Pause for some number of milliseconds. | P W | forth |
| `ms-ticks` | `( -- n )` | Time since start in milliseconds. | P W | lugforth |
| `terminate` | `( n -- )` | Call system exit. | P W | lugforth |

### Tasks

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `pause` | `( -- )` | Yield to other tasks. | P W | lugforth |
| `pause?` | `( -- f )` | True if another task is waiting to run. | P W | lugforth |
| `start-task` | `( task -- )` | Activate a task. | P W | lugforth |
| `task` | `( xt dsz rsz "name" -- )` | Create a new task with dsz size data stack and rsz size return stack running xt. | P W | lugforth |
| `tasks` | `( -- )` | Vocabulary of the cooperative tasks. | P W | lugforth |

### Terminal colors

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `ansi` | `( -- )` | Vocabulary of terminal escape sequences: colors, cursor, screen. | P W | lugforth |
| `bg` | `( n -- )` | Sets the terminal background color, 0 to 255 (ANSI escape sequence). | P W | lugforth |
| `fg` | `( n -- )` | Sets the terminal text color, 0 to 255 (ANSI escape sequence). | P W | lugforth |
| `normal` | `( -- )` | Resets the terminal colors and attributes. | P W | lugforth |
| `set-title` | `( a n -- )` | Sets the title of the terminal window. | P W | lugforth |

### Utilities

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `assert` | `( f -- )` | Testing framework: throws if the flag is false. See `common/testing.fs`. | P W | lugforth |
| `dump` | `( a n -- )` | ANS. Dump a memory region | P W | forth |
| `dump-file` | `( data data# fn fn# -- )` | Write contents of a file throws on error. | P - | shell |
| `remaining` | `( -- n )` | Bytes remaining in Forth heap. | P W | lugforth |
| `see` | `( "name" -- )` | ANS. Attempt to decompile a word | P W | forth |
| `startswith?` | `( a n a2 n2 -- f )` | True if the first string starts with the second. | P W | lugforth |
| `str=` | `( a n a2 n2 -- f )` | True if two strings are equal. | P W | lugforth |

### Vocabularies

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `also` | `( -- )` | ANS. Duplicate the vocabulary at the top of the vocabulary stack | P W | forth |
| `definitions` | `( -- )` | ANS. Make the context vocabulary the current vocabulary | P W | forth |
| `FORTH` | `( -- )` | ANS. Make the FORTH vocabulary the context vocabulary | P W | forth |
| `internals` | `( -- )` | Vocabulary of the inner workings of the system. | P W | lugforth |
| `only` | `( -- )` | ANS. Reset context stack to one item, the FORTH dictionary Non-standard, as there's no distinct ONLY vocabulary | P W | forth |
| `order` | `( -- )` | ANS. Print the vocabulary search order | P W | forth |
| `previous` | `( -- )` | ANS. Drop the vocabulary at the top of the vocabulary stack | P W | forth |
| `recognizers` | `( -- )` | Vocabulary of the recognizers, which decide what to do with a word that is not found. | P W | lugforth |
| `sealed` | `( -- )` | Alter the last vocabulary defined so it doesn't chain | P W | lugforth |
| `transfer` | `( "name" )` | Move a word from its current dictionary to the current vocabulary Useful for "hiding" built-in words | P W | lugforth |
| `transfer{` | `( -- )` | Starts a list of names to copy into the current vocabulary, ended by `}transfer`: `transfer{ dup drop }transfer`. | P W | lugforth |
| `vlist` | `( -- )` | List the words in the context vocabulary (not chains) | P W | lugforth |
| `vocabulary` | `( "name" )` | Create a vocabulary with the current vocabulary as parent | P W | lugforth |
| `with-layers` | `( i*x xt -- j*x )` | Runs xt with every layer on, then off again if they were off and xt did not say `layers-all` or `layers-base`: what `include` and the loaders do. `execute` where there are no layers. | P W | lugforth |
| `words` | `( -- )` | ANS. List the words in the context vocabulary (including chains) | P W | forth |
| `}transfer` | `( -- )` | Ends a `transfer{` list. | P W | lugforth |

### µEforth Internals

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `CREATE` | `( "name" -- )` | ANS. Makes a word that gives the address of the memory that follows it: `create table 1 , 2 , 3 ,`. See `does>`. | P W | forth |
| `find` | `( a -- a 0 / xt 1 / xt -1 )` | ANS. Looks for the word whose counted name is at a: 1 for an immediate word, -1 for another, 0 when there is none. | P W | forth |
| `PARSE` | `( c "text" -- a n )` | ANS. The text of the input up to the character c. | P W | forth |

### Standard words

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `!` | `( x a -- )` | ANS. Stores x in the cell at a: `5 count !`. | P W | forth |
| `#` | `( ud1 -- ud2 )` | ANS. Between `<#` and `#>`: adds the next digit, from the right. | P W | forth |
| `#>` | `( ud -- a n )` | ANS. Ends the writing of a number that `<#` began, and gives its text. | P W | forth |
| `#s` | `( ud -- 0 0 )` | ANS. Between `<#` and `#>`: adds all the digits left, at least one. | P W | forth |
| `#tib` | `( -- a )` | ANS. Variable: the number of characters in the input line (old name, see `source`). | P W | lugforth |
| `'` | `( "name" -- xt )` | ANS. The execution token of a word, which `execute` runs. Inside a definition, use `[']`. | P W | forth |
| `(` | `( "text)" -- )` | ANS. A comment, up to the closing parenthesis. | P W | forth |
| `(local)` | `( a n -- )` | ANS. Makes one local variable; `{:` is the way to write it. | P W | forth |
| `*` | `( n1 n2 -- n3 )` | ANS. Multiplies. | P W | forth |
| `*/` | `( n1 n2 n3 -- n4 )` | ANS. n1 * n2 / n3, with a product twice as wide so that it does not overflow: `200 15 100 */` is 30. | P W | forth |
| `*/MOD` | `( n1 n2 n3 -- rem quot )` | ANS. As `*/`, with the remainder too. | P W | forth |
| `+` | `( n1 n2 -- n3 )` | ANS. Adds. | P W | forth |
| `+!` | `( n a -- )` | ANS. Adds n to the cell at a: `1 count +!`. | P W | forth |
| `+loop` | `( n -- )` | ANS. Ends `do` with a step of n: `10 0 do i . 2 +loop` shows 0 2 4 6 8. | P W | forth |
| `,` | `( x -- )` | ANS. Adds a cell that holds x at the end of the dictionary. | P W | forth |
| `-` | `( n1 n2 -- n3 )` | ANS. Subtracts: n1 - n2. | P W | forth |
| `-trailing` | `( a n -- a n2 )` | ANS. The same text without the spaces at its end. | P W | forth |
| `.` | `( n -- )` | ANS. Shows a number and a space. | P W | forth |
| `."` | `( "text" -- )` | ANS. Inside a definition: shows the text, up to the closing quote, when the word runs. | P W | forth |
| `.(` | `( "text)" -- )` | ANS. Shows the text at once, even while compiling. | P W | forth |
| `.r` | `( n width -- )` | ANS. Shows a number at the right of a field of that width. | P W | forth |
| `.s` | `( -- )` | ANS. Shows the whole stack without changing it, the top at the right. | P W | forth |
| `/` | `( n1 n2 -- n3 )` | ANS. Divides, rounded down: `-7 2 /` is -4. | P W | forth |
| `/mod` | `( n1 n2 -- rem quot )` | ANS. The remainder and the quotient. | P W | forth |
| `/string` | `( a n k -- a2 n2 )` | ANS. The text without its first k characters. | P W | forth |
| `0<` | `( n -- f )` | ANS. True when n is below zero. | P W | forth |
| `0<>` | `( n -- f )` | ANS. True when n is not zero. | P W | forth |
| `0=` | `( n -- f )` | ANS. True when n is zero; turns a flag over. | P W | forth |
| `0>` | `( n -- f )` | ANS. True when n is above zero. | P W | forth |
| `1+` | `( n -- n+1 )` | ANS. Adds one. | P W | forth |
| `1-` | `( n -- n-1 )` | ANS. Takes one away. | P W | forth |
| `2!` | `( x1 x2 a -- )` | ANS. Stores two cells, x2 first. | P W | forth |
| `2*` | `( n -- n2 )` | ANS. Twice n (a shift to the left). | P W | forth |
| `2/` | `( n -- n2 )` | ANS. Half of n, rounded down (a shift to the right that keeps the sign). | P W | forth |
| `2>r` | `( x1 x2 -- ) ( R: -- x1 x2 )` | ANS. Moves two cells to the return stack. | P W | forth |
| `2@` | `( a -- x1 x2 )` | ANS. Reads two cells; x2 is the one at a. | P W | forth |
| `2constant` | `( x1 x2 "name" -- )` | ANS. Makes a constant of two cells. | P W | forth |
| `2drop` | `( x1 x2 -- )` | ANS. Drops two cells. | P W | forth |
| `2dup` | `( x1 x2 -- x1 x2 x1 x2 )` | ANS. Copies the two top cells. | P W | forth |
| `2literal` | `( x1 x2 -- )` | ANS. Inside a definition: compiles the two cells as numbers. | P W | forth |
| `2over` | `( x1 x2 x3 x4 -- x1 x2 x3 x4 x1 x2 )` | ANS. Copies the second pair to the top. | P W | forth |
| `2r>` | `( -- x1 x2 ) ( R: x1 x2 -- )` | ANS. Takes two cells back from the return stack. | P W | forth |
| `2r@` | `( -- x1 x2 ) ( R: x1 x2 -- x1 x2 )` | ANS. Copies two cells of the return stack. | P W | forth |
| `2rot` | `( x1 x2 x3 x4 x5 x6 -- x3 x4 x5 x6 x1 x2 )` | ANS. Brings the third pair to the top. | P W | forth |
| `2swap` | `( x1 x2 x3 x4 -- x3 x4 x1 x2 )` | ANS. Swaps the two top pairs. | P W | forth |
| `2value` | `( x1 x2 "name" -- )` | ANS. A value of two cells, changed with `to`. | P W | forth |
| `2variable` | `( "name" -- )` | ANS. A variable of two cells, for `2@` and `2!`. | P W | forth |
| `:` | `( "name" -- )` | ANS. Starts the definition of a word: `: square dup * ;`. | P W | forth |
| `:noname` | `( -- xt )` | ANS. Starts a word with no name; its execution token is left on the stack. | P W | forth |
| `;` | `( -- )` | ANS. Ends a definition. | P W | forth |
| `<` | `( n1 n2 -- f )` | ANS. True when n1 is smaller than n2. | P W | forth |
| `<#` | `( -- )` | ANS. Begins the writing of a number, digit by digit from the right, ended by `#>`: `0 <# # # #>`. | P W | forth |
| `<>` | `( x1 x2 -- f )` | ANS. True when the two are different. | P W | forth |
| `=` | `( x1 x2 -- f )` | ANS. True when the two are the same. | P W | forth |
| `>` | `( n1 n2 -- f )` | ANS. True when n1 is larger than n2. | P W | forth |
| `>BODY` | `( xt -- a )` | ANS. The address of the data of a word made by `create`. | P W | forth |
| `>in` | `( -- a )` | ANS. Variable: how far the input line has been read. | P W | forth |
| `>number` | `( ud1 a n -- ud2 a2 n2 )` | ANS. Reads digits in the current `base` and adds them to ud1; stops at the first character that is not one. | P W | forth |
| `>R` | `( x -- ) ( R: -- x )` | ANS. Moves the top cell to the return stack. Take it back with `r>` before the word ends. | P W | forth |
| `?` | `( a -- )` | ANS. Shows the cell at a. | P W | forth |
| `?do` | `( limit start -- )` | ANS. As `do`, but the loop does not run at all when limit and start are equal. | P W | forth |
| `?dup` | `( x -- 0 / x x )` | ANS. Copies the top cell only when it is not zero; handy before `if`. | P W | forth |
| `@` | `( a -- x )` | ANS. Reads the cell at a. | P W | forth |
| `[` | `( -- )` | ANS. Inside a definition: what follows runs at once, up to `]`. | P W | forth |
| `[']` | `( "name" -- )` | ANS. Inside a definition: the execution token of the word, as a number. | P W | forth |
| `[char]` | `( "c" -- )` | ANS. Inside a definition: the code of the next character, as a number. | P W | forth |
| `[compile]` | `( "name" -- )` | ANS. Compiles an immediate word instead of running it (old, see `postpone`). | P W | forth |
| `\` | `( "line" -- )` | ANS. A comment, up to the end of the line. | P W | forth |
| `]` | `( -- )` | ANS. Goes back to compiling after `[`. | P W | forth |
| `abort` | `( -- )` | ANS. Empties the stacks and goes back to the prompt. | P W | forth |
| `abort"` | `( f "text" -- )` | ANS. Inside a definition: when f is true, shows the text and aborts. | P W | forth |
| `abs` | `( n -- u )` | ANS. The value without its sign. | P W | forth |
| `accept` | `( a n -- n2 )` | ANS. Reads a line from the keyboard, n characters at most, to a; n2 is how many came. | P W | forth |
| `action-of` | `( "name" -- xt )` | ANS. The word that a `defer` word runs now. | P W | forth |
| `again` | `( -- )` | ANS. Ends a `begin` loop that never stops by itself. | P W | forth |
| `ahead` | `( -- )` | ANS. A jump forward to `then`, always taken; for those who build control words. | P W | forth |
| `align` | `( -- )` | ANS. Moves the end of the dictionary to an address where a cell can be. | P W | forth |
| `aligned` | `( a -- a2 )` | ANS. The first address from a where a cell can be. | P W | forth |
| `allocate` | `( n -- a ior )` | ANS. Asks the system for n bytes of memory; ior is 0 when they are given. See `free`. | P - | forth |
| `allot` | `( n -- )` | ANS. Keeps n bytes at the end of the dictionary: `create buf 100 allot`. | P W | forth |
| `AND` | `( x1 x2 -- x3 )` | ANS. The bits set in both; also "and" between two flags. | P W | forth |
| `at-xy` | `( x y -- )` | ANS. Moves the cursor of the terminal to column x, line y. | P W | forth |
| `base` | `( -- a )` | ANS. Variable: the base in which numbers are read and shown (10 by default). | P W | forth |
| `begin` | `( -- )` | ANS. Starts a loop ended by `until`, `again`, or `while` and `repeat`. | P W | forth |
| `bl` | `( -- c )` | ANS. The code of the space, 32. | P W | forth |
| `blank` | `( a n -- )` | ANS. Fills n characters with spaces. | P W | forth |
| `blk` | `( -- a )` | ANS. Variable: the block being read, 0 when it is not a block. | P W | forth |
| `buffer:` | `( n "name" -- )` | ANS. Makes a word that gives the address of n bytes kept for it. | P W | forth |
| `bye` | `( -- )` | ANS. Leaves Lugforth. | P W | forth |
| `C!` | `( c a -- )` | ANS. Stores one byte at a. | P W | forth |
| `c"` | `( "text" -- a )` | ANS. Inside a definition: the text as a counted string (its length in the first byte). | P W | forth |
| `c,` | `( c -- )` | ANS. Adds one byte at the end of the dictionary. | P W | forth |
| `C@` | `( a -- c )` | ANS. Reads one byte at a. | P W | forth |
| `CASE` | `( -- )` | ANS. Starts a choice on a value: `case 1 of ... endof 2 of ... endof ... endcase`. | P W | forth |
| `catch` | `( i*x xt -- j*x 0 / i*x n )` | ANS. Runs xt. Gives 0 when it ended well, else the number given to `throw`, the stacks back at their depth. | P W | forth |
| `cell+` | `( a -- a2 )` | ANS. The address of the next cell. | P W | forth |
| `cells` | `( n -- n2 )` | ANS. The size of n cells in bytes (8 each on a 64-bit machine). | P W | forth |
| `char` | `( "c" -- c )` | ANS. The code of the next character. Inside a definition, use `[char]`. | P W | forth |
| `char+` | `( a -- a2 )` | ANS. The address of the next character. | P W | forth |
| `chars` | `( n -- n2 )` | ANS. The size of n characters: n. | P W | forth |
| `cmove` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, the lowest first. | P W | forth |
| `cmove>` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, the highest first: for a move upward that overlaps. | P W | forth |
| `compare` | `( a1 n1 a2 n2 -- n )` | ANS. Compares two texts: 0 when they are the same, -1 when the first comes before, 1 after. | P W | forth |
| `compile,` | `( xt -- )` | ANS. Adds the word to the definition being compiled. | P W | forth |
| `CONSTANT` | `( x "name" -- )` | ANS. Makes a word that gives x: `7 constant days`. | P W | forth |
| `count` | `( a -- a+1 n )` | ANS. The text of a counted string (its length is in the first byte). | P W | forth |
| `cr` | `( -- )` | ANS. Goes to the next line. | P W | forth |
| `d+` | `( d1 d2 -- d3 )` | ANS. Adds two doubles (numbers of two cells). | P W | forth |
| `d-` | `( d1 d2 -- d3 )` | ANS. Subtracts two doubles. | P W | forth |
| `d.` | `( d -- )` | ANS. Shows a double and a space. | P W | forth |
| `d.r` | `( d width -- )` | ANS. Shows a double at the right of a field of that width. | P W | forth |
| `d0<` | `( d -- f )` | ANS. True when the double is below zero. | P W | forth |
| `d0=` | `( d -- f )` | ANS. True when the double is zero. | P W | forth |
| `d2*` | `( d -- d2 )` | ANS. Twice a double. | P W | forth |
| `d2/` | `( d -- d2 )` | ANS. Half of a double. | P W | forth |
| `d<` | `( d1 d2 -- f )` | ANS. True when the double d1 is smaller than d2. | P W | forth |
| `d=` | `( d1 d2 -- f )` | ANS. True when the two doubles are the same. | P W | forth |
| `d>f` | `( d -- ) ( F: -- r )` | ANS. The double as a float. | P W | forth |
| `d>s` | `( d -- n )` | ANS. The double as one cell. | P W | forth |
| `dabs` | `( d -- ud )` | ANS. The double without its sign. | P W | forth |
| `decimal` | `( -- )` | ANS. Numbers are read and shown in base 10. | P W | forth |
| `defer` | `( "name" -- )` | ANS. Makes a word whose action is given later with `is`: a name to call before its definition, or to change. | P W | forth |
| `defer!` | `( xt1 xt2 -- )` | ANS. Gives the action xt1 to the deferred word xt2. | P W | forth |
| `defer@` | `( xt1 -- xt2 )` | ANS. The action of the deferred word xt1. | P W | forth |
| `depth` | `( -- n )` | ANS. How many cells were on the stack. | P W | forth |
| `df!` | `( a -- ) ( F: r -- )` | ANS. Stores a float in 8 bytes (double precision). | P W | forth |
| `df@` | `( a -- ) ( F: -- r )` | ANS. Reads a float of 8 bytes (double precision). | P W | forth |
| `dfalign` | `( -- )` | ANS. Moves the end of the dictionary to an address where an 8 byte float can be. | P W | forth |
| `dfaligned` | `( a -- a2 )` | ANS. The first address from a where an 8 byte float can be. | P W | forth |
| `dfloat+` | `( a -- a2 )` | ANS. The next address in an array of 8 byte floats. | P W | forth |
| `dfloats` | `( n -- n2 )` | ANS. The size of n floats of 8 bytes. | P W | forth |
| `dmax` | `( d1 d2 -- d3 )` | ANS. The larger of two doubles. | P W | forth |
| `dmin` | `( d1 d2 -- d3 )` | ANS. The smaller of two doubles. | P W | forth |
| `dnegate` | `( d -- -d )` | ANS. The double with the other sign. | P W | forth |
| `do` | `( limit start -- )` | ANS. Starts a loop that counts from start up to limit, not included; `i` is the count: `5 0 do i . loop` shows 0 1 2 3 4. Runs at least once, see `?do`. | P W | forth |
| `does>` | `( -- )` | ANS. In a word that uses `create`: what follows is what the words it makes will do, with the address of their data on the stack. | P W | forth |
| `DROP` | `( x -- )` | ANS. Drops the top cell. | P W | forth |
| `du<` | `( ud1 ud2 -- f )` | ANS. As `d<`, for doubles without a sign. | P W | forth |
| `DUP` | `( x -- x x )` | ANS. Copies the top cell: `: square dup * ;`. | P W | forth |
| `else` | `( -- )` | ANS. The other branch of `if`. | P W | forth |
| `emit` | `( c -- )` | ANS. Shows the character of code c. | P W | forth |
| `ENDCASE` | `( x -- )` | ANS. Ends `case`; drops the value when no `of` matched. | P W | forth |
| `ENDOF` | `( -- )` | ANS. Ends the branch of an `of`; goes on after `endcase`. | P W | forth |
| `environment?` | `( a n -- i*x -1 / 0 )` | ANS. Asks what this Forth can do, by the name of a feature or a limit of the standard. | P W | forth |
| `erase` | `( a n -- )` | ANS. Fills n bytes with zeros. | P W | forth |
| `evaluate` | `( i*x a n -- j*x )` | ANS. Runs a text as if it were typed. | P W | forth |
| `EXECUTE` | `( i*x xt -- j*x )` | ANS. Runs the word of this execution token (see `'`). | P W | forth |
| `exit` | `( -- )` | ANS. Leaves the word at once. Inside `do`, put `unloop` before. | P W | forth |
| `F!` | `( a -- ) ( F: r -- )` | ANS. Stores a float. | P W | forth |
| `F**` | `( F: r1 r2 -- r3 )` | ANS. r1 to the power r2. | P W | forth |
| `f.` | `( F: r -- )` | ANS. Shows a float, with the number of digits of `precision`. | P W | forth |
| `f>d` | `( F: r -- ) ( -- d )` | ANS. The float as a double integer. | P W | forth |
| `F@` | `( a -- ) ( F: -- r )` | ANS. Reads a float. | P W | forth |
| `FABS` | `( F: r1 -- r2 )` | ANS. The float without its sign. | P W | forth |
| `facos` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose cosine is r1. | P W | forth |
| `facosh` | `( F: r1 -- r2 )` | ANS. The inverse of `fcosh`. | P W | forth |
| `falign` | `( -- )` | ANS. Moves the end of the dictionary to an address where a float can be. | P W | forth |
| `faligned` | `( a -- a2 )` | ANS. The first address from a where a float can be. | P W | forth |
| `falog` | `( F: r1 -- r2 )` | ANS. 10 to the power r1. | P W | forth |
| `false` | `( -- 0 )` | ANS. The false flag, 0. | P W | forth |
| `fasin` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose sine is r1. | P W | forth |
| `fasinh` | `( F: r1 -- r2 )` | ANS. The inverse of `fsinh`. | P W | forth |
| `fatan` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose tangent is r1. | P W | forth |
| `FATAN2` | `( F: y x -- r )` | ANS. The angle of the point x y seen from the origin, in radians. | P W | forth |
| `fatanh` | `( F: r1 -- r2 )` | ANS. The inverse of `ftanh`. | P W | forth |
| `FCOS` | `( F: r1 -- r2 )` | ANS. The cosine of an angle in radians. | P W | forth |
| `fcosh` | `( F: r1 -- r2 )` | ANS. The hyperbolic cosine. | P W | forth |
| `fdepth` | `( -- n )` | ANS. How many floats are on the float stack. | P W | forth |
| `fe.` | `( F: r -- )` | ANS. Shows a float with an exponent that is a multiple of 3. | P W | forth |
| `FEXP` | `( F: r1 -- r2 )` | ANS. e to the power r1. | P W | forth |
| `fexpm1` | `( F: r1 -- r2 )` | ANS. e to the power r1, less 1. | P W | forth |
| `ffield:` | `( n "name" -- n2 )` | ANS. Adds a field for a float to a structure. | P W | forth |
| `file-status` | `( a n -- x ior )` | ANS. ior is 0 when the file named a n is there. | P - | forth |
| `fill` | `( a n c -- )` | ANS. Fills n bytes with c. | P W | forth |
| `FLN` | `( F: r1 -- r2 )` | ANS. The natural logarithm. | P W | forth |
| `flnp1` | `( F: r1 -- r2 )` | ANS. The natural logarithm of r1 + 1. | P W | forth |
| `float+` | `( a -- a2 )` | ANS. The next address in an array of floats. | P W | forth |
| `floats` | `( n -- n2 )` | ANS. The size of n floats in bytes. | P W | forth |
| `flog` | `( F: r1 -- r2 )` | ANS. The logarithm in base 10. | P W | forth |
| `FLOOR` | `( F: r1 -- r2 )` | ANS. The whole number just below r1, or r1. | P W | forth |
| `flush-file` | `( fh -- ior )` | ANS. Makes the system write now what was given to `write-file`. | P - | forth |
| `fm/mod` | `( d n -- rem quot )` | ANS. Divides a double by a cell, rounded down. | P W | forth |
| `FMAX` | `( F: r1 r2 -- r3 )` | ANS. The larger of two floats. | P W | forth |
| `FMIN` | `( F: r1 r2 -- r3 )` | ANS. The smaller of two floats. | P W | forth |
| `FNEGATE` | `( F: r -- -r )` | ANS. The float with the other sign. | P W | forth |
| `forget` | `( "name" -- )` | ANS. Removes the word and all those defined after it. See `marker`. | P W | forth |
| `free` | `( a -- ior )` | ANS. Gives back the memory taken by `allocate`. | P - | forth |
| `FROT` | `( F: r1 r2 r3 -- r2 r3 r1 )` | ANS. Brings the third float to the top. | P W | forth |
| `fround` | `( F: r1 -- r2 )` | ANS. The nearest whole number. | P W | forth |
| `fs.` | `( F: r -- )` | ANS. Shows a float with an exponent: 1.5E3. | P W | forth |
| `FSIN` | `( F: r1 -- r2 )` | ANS. The sine of an angle in radians. | P W | forth |
| `FSINCOS` | `( F: r -- sine cosine )` | ANS. The sine and the cosine of an angle in radians. | P W | forth |
| `fsinh` | `( F: r1 -- r2 )` | ANS. The hyperbolic sine. | P W | forth |
| `ftan` | `( F: r1 -- r2 )` | ANS. The tangent of an angle in radians. | P W | forth |
| `ftanh` | `( F: r1 -- r2 )` | ANS. The hyperbolic tangent. | P W | forth |
| `f~` | `( F: r1 r2 r3 -- ) ( -- f )` | ANS. True when r1 and r2 differ by less than r3; r3 = 0: the same bits; r3 below zero: relative to their size. | P W | forth |
| `get-current` | `( -- wid )` | ANS. The word list where new words go. | P W | forth |
| `get-order` | `( -- widn ... wid1 n )` | ANS. The word lists searched, wid1 first, and how many. | P W | forth |
| `here` | `( -- a )` | ANS. The end of the dictionary, where `,` and `allot` add. | P W | forth |
| `hex` | `( -- )` | ANS. Numbers are read and shown in base 16. | P W | forth |
| `hold` | `( c -- )` | ANS. Between `<#` and `#>`: adds the character c. | P W | forth |
| `holds` | `( a n -- )` | ANS. Between `<#` and `#>`: adds a text. | P W | forth |
| `I` | `( -- n )` | ANS. The count of the `do` loop being run. | P W | forth |
| `if` | `( f -- )` | ANS. Runs what follows when f is not zero, up to `else` or `then`: `if ... else ... then`. | P W | forth |
| `IMMEDIATE` | `( -- )` | ANS. The last word defined runs even inside a definition. | P W | forth |
| `include` | `( "file" -- )` | ANS. Reads a file as if it were typed. | P W | forth |
| `include-file` | `( i*x fh -- j*x )` | ANS. As `include`, for an open file. | P - | forth |
| `included` | `( i*x a n -- j*x )` | ANS. As `include`, for the file named a n. | P W | forth |
| `invert` | `( x -- x2 )` | ANS. Turns every bit over. | P W | forth |
| `is` | `( xt "name" -- )` | ANS. Gives its action to a `defer` word: `' dup is action`. | P W | forth |
| `J` | `( -- n )` | ANS. The count of the `do` loop around the one being run. | P W | forth |
| `key` | `( -- c )` | ANS. Waits for a key and gives its code. | P W | forth |
| `key?` | `( -- f )` | ANS. True when a key was pressed; `key` will not wait. | P W | forth |
| `leave` | `( -- )` | ANS. Leaves the `do` loop at once. | P W | forth |
| `literal` | `( x -- )` | ANS. Inside a definition: compiles x as a number: `[ 60 60 * ] literal`. | P W | forth |
| `locals\|` | `( x1 ... xn "names\|" -- )` | ANS. Local variables, the first name takes the top of the stack (old, see `{:`). | P W | forth |
| `loop` | `( -- )` | ANS. Ends `do`, with a step of 1. | P W | forth |
| `LSHIFT` | `( x u -- x2 )` | ANS. Shifts the bits u places to the left. | P W | forth |
| `m*` | `( n1 n2 -- d )` | ANS. Multiplies two cells, to a double. | P W | forth |
| `m*/` | `( d n1 n2 -- d2 )` | ANS. d * n1 / n2, with a product three cells wide. | P W | forth |
| `m+` | `( d n -- d2 )` | ANS. Adds a cell to a double. | P W | forth |
| `marker` | `( "name" -- )` | ANS. Makes a word that, when run, removes itself and all that was defined after it. | P W | forth |
| `max` | `( n1 n2 -- n3 )` | ANS. The larger of the two. | P W | forth |
| `min` | `( n1 n2 -- n3 )` | ANS. The smaller of the two. | P W | forth |
| `mod` | `( n1 n2 -- n3 )` | ANS. The remainder of n1 / n2, with the sign of n2. | P W | forth |
| `move` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, right even when they overlap. | P W | forth |
| `name>string` | `( nt -- a n )` | ANS. The name of a word. | P W | forth |
| `negate` | `( n -- -n )` | ANS. The number with the other sign. | P W | forth |
| `nip` | `( x1 x2 -- x2 )` | ANS. Drops the second cell. | P W | forth |
| `OF` | `( x1 x2 -- / x1 )` | ANS. In a `case`: runs what follows, up to `endof`, when the two are the same. | P W | forth |
| `OR` | `( x1 x2 -- x3 )` | ANS. The bits set in one or the other; also "or" between two flags. | P W | forth |
| `OVER` | `( x1 x2 -- x1 x2 x1 )` | ANS. Copies the second cell to the top. | P W | forth |
| `pad` | `( -- a )` | ANS. A place for a text of passage; it moves with `here`. | P W | forth |
| `page` | `( -- )` | ANS. Clears the screen. | P W | forth |
| `parse-name` | `( "name" -- a n )` | ANS. The next word of the input, without the spaces around it. | P W | forth |
| `pick` | `( xu ... x0 u -- xu ... x0 xu )` | ANS. Copies the cell u places under the top: `0 pick` is `dup`. | P W | forth |
| `postpone` | `( "name" -- )` | ANS. Inside a definition: the word will be compiled when the definition runs; to write words that compile. | P W | forth |
| `precision` | `( -- n )` | ANS. How many digits `f.` shows after the point. | P W | forth |
| `quit` | `( -- )` | ANS. Goes back to the prompt without a message; the stack is kept. | P W | forth |
| `R>` | `( -- x ) ( R: x -- )` | ANS. Takes a cell back from the return stack. | P W | forth |
| `R@` | `( -- x ) ( R: x -- x )` | ANS. Copies the top of the return stack. | P W | forth |
| `read-line` | `( a n fh -- n2 f ior )` | ANS. Reads a line of n characters at most to a; f is false at the end of the file. | P - | forth |
| `recurse` | `( -- )` | ANS. Calls the word being defined. | P W | forth |
| `refill` | `( -- f )` | ANS. Reads the next line of the input; false when there is none. | P W | forth |
| `rename-file` | `( a1 n1 a2 n2 -- ior )` | ANS. Gives the file a1 n1 the name a2 n2. | P - | forth |
| `repeat` | `( -- )` | ANS. Ends `begin ... while`: goes back to `begin`. | P W | forth |
| `replaces` | `( a1 n1 a2 n2 -- )` | ANS. In the texts given to `substitute`, %name% (a2 n2) becomes a1 n1. | P W | forth |
| `represent` | `( a n -- exp f1 f2 ) ( F: r -- )` | ANS. The first n digits of a float at a, its exponent, its sign, and whether it is a number. | P W | forth |
| `required` | `( i*x a n -- j*x )` | ANS. As `included`, only the first time for a file. | P - | forth |
| `resize` | `( a n -- a2 ior )` | ANS. Changes the size of a memory taken by `allocate`; it may move. | P - | forth |
| `resize-file` | `( ud fh -- ior )` | ANS. Changes the size of an open file. | P - | forth |
| `restore-input` | `( xn ... x1 n -- f )` | ANS. Goes back to the place of the input kept by `save-input`; false when it went well. | P W | forth |
| `roll` | `( xu ... x0 u -- xu-1 ... x0 xu )` | ANS. Brings the cell u places under the top to the top: `2 roll` is `rot`. | P W | forth |
| `rot` | `( x1 x2 x3 -- x2 x3 x1 )` | ANS. Brings the third cell to the top. | P W | forth |
| `RSHIFT` | `( x u -- x2 )` | ANS. Shifts the bits u places to the right; zeros come in. | P W | forth |
| `s"` | `( "text" -- a n )` | ANS. A text: its address and its length: `s" hello" type`. | P W | forth |
| `s>d` | `( n -- d )` | ANS. The cell as a double. | P W | forth |
| `s\"` | `( "text" -- a n )` | ANS. As `s"`, with codes such as `\n` (new line), `\t` (tab) and `\"`. | P W | forth |
| `save-input` | `( -- xn ... x1 n )` | ANS. Describes the place reached in the input, for `restore-input`. | P W | forth |
| `search` | `( a1 n1 a2 n2 -- a3 n3 f )` | ANS. Looks for the text a2 n2 in a1 n1; when found, a3 n3 is what remains from there. | P W | forth |
| `search-wordlist` | `( a n wid -- 0 / xt 1 / xt -1 )` | ANS. Looks for a word in one word list: 1 immediate, -1 not. | P W | forth |
| `set-current` | `( wid -- )` | ANS. New words go in this word list. | P W | forth |
| `set-order` | `( widn ... wid1 n -- )` | ANS. Sets the word lists searched, wid1 first. | P W | forth |
| `set-precision` | `( n -- )` | ANS. How many digits `f.` will show after the point. | P W | forth |
| `sfalign` | `( -- )` | ANS. Moves the end of the dictionary to an address where a 4 byte float can be. | P W | forth |
| `sfaligned` | `( a -- a2 )` | ANS. The first address from a where a 4 byte float can be. | P W | forth |
| `sign` | `( n -- )` | ANS. Between `<#` and `#>`: adds a minus when n is below zero. | P W | forth |
| `sliteral` | `( a n -- )` | ANS. Inside a definition: compiles the text, given again when the word runs. | P W | forth |
| `sm/rem` | `( d n -- rem quot )` | ANS. Divides a double by a cell, rounded toward zero. | P W | forth |
| `source` | `( -- a n )` | ANS. The input being read, a whole line. | P W | forth |
| `source-id` | `( -- x )` | ANS. Where the input comes from: 0 the keyboard, -1 `evaluate`, else a file. | P W | forth |
| `space` | `( -- )` | ANS. Shows a space. | P W | forth |
| `spaces` | `( n -- )` | ANS. Shows n spaces. | P W | forth |
| `state` | `( -- a )` | ANS. Variable: not zero while a definition is being compiled. | P W | forth |
| `substitute` | `( a1 n1 a2 n2 -- a2 n3 n )` | ANS. Copies a1 n1 to a2 with its %names% replaced (see `replaces`); n is how many were. | P W | forth |
| `SWAP` | `( x1 x2 -- x2 x1 )` | ANS. Swaps the two top cells. | P W | forth |
| `synonym` | `( "new" "old" -- )` | ANS. Gives a second name to a word. | P W | forth |
| `then` | `( -- )` | ANS. Ends `if`. | P W | forth |
| `throw` | `( n -- )` | ANS. Does nothing when n is 0; else goes back to the last `catch`, which gives n. | P W | forth |
| `to` | `( x "name" -- )` | ANS. Changes a `value` or a local variable: `5 to speed`. | P W | forth |
| `true` | `( -- -1 )` | ANS. The true flag, -1: every bit set. | P W | forth |
| `tuck` | `( x1 x2 -- x2 x1 x2 )` | ANS. Copies the top cell under the second. | P W | forth |
| `type` | `( a n -- )` | ANS. Shows a text. | P W | forth |
| `u.` | `( u -- )` | ANS. Shows a number without a sign, and a space. | P W | forth |
| `u.r` | `( u width -- )` | ANS. Shows a number without a sign at the right of a field of that width. | P W | forth |
| `U<` | `( u1 u2 -- f )` | ANS. As `<`, for numbers without a sign; also for addresses. | P W | forth |
| `u>` | `( u1 u2 -- f )` | ANS. As `>`, for numbers without a sign. | P W | forth |
| `um*` | `( u1 u2 -- ud )` | ANS. Multiplies two cells without a sign, to a double. | P W | forth |
| `um/mod` | `( ud u -- rem quot )` | ANS. Divides a double by a cell, all without a sign. | P W | forth |
| `unescape` | `( a1 n1 a2 -- a2 n2 )` | ANS. Copies a text with each % doubled, so that `substitute` leaves it as it is. | P W | forth |
| `UNLOOP` | `( -- )` | ANS. Drops the count of the `do` loop, before `exit`. | P W | forth |
| `until` | `( f -- )` | ANS. Ends `begin`: goes back to it until f is true. | P W | forth |
| `unused` | `( -- n )` | ANS. The bytes left in the dictionary. | P W | forth |
| `value` | `( x "name" -- )` | ANS. Makes a word that gives x and can be changed with `to`. | P W | forth |
| `VARIABLE` | `( "name" -- )` | ANS. Makes a word that gives the address of a cell, read with `@` and written with `!`. | P W | forth |
| `while` | `( f -- )` | ANS. In `begin ... while ... repeat`: goes on when f is true, else leaves the loop. | P W | forth |
| `within` | `( n low high -- f )` | ANS. True when low <= n < high. | P W | forth |
| `word` | `( c "text" -- a )` | ANS. The next text of the input up to the character c, as a counted string (see `parse-name`). | P W | forth |
| `wordlist` | `( -- wid )` | ANS. Makes a new, empty word list. | P W | forth |
| `write-line` | `( a n fh -- ior )` | ANS. Writes the text and a new line. | P - | forth |
| `XOR` | `( x1 x2 -- x3 )` | ANS. The bits set in only one of the two. | P W | forth |
| `{:` | `( x1 ... xn "names" -- )` | ANS. Local variables: `{: a b \| c -- :}` takes two cells from the stack, b the top, and c starts at 0. | P W | forth |

### Other

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `+field` | `( n1 n2 "name" -- n3 )` |  | P W | forth |
| `2+` | `( n -- n )` | Adds 2 to a number. | P W | lugforth |
| `2-` | `( n -- n )` | Subtracts 2 from a number. | P W | lugforth |
| `>float` | `( a n -- r true \| false )` | The standard text of a float (12.6.1.0558): [sign] digits [. digits0] or [sign] . digits, then an exponent that may be left out: e E d D, or a sign alone, then digits0. A text of blanks is 0; any other blank makes it no float. | P W | forth |
| `>name-length` | `( xt -- n )` | The length in bytes of the name of a definition. | - W |  |
| `[defined]` | `( "name" -- f )` | True when the next word is found in the dictionary. Mostly used with [if]: [defined] foo [if] ... [then]. As the standard has it, the flag is left on the stack in any state: in a definition it is for a [if] (or [ [defined] foo ] literal). | P W | forth |
| `[undefined]` | `( "name" -- f )` | True when the next word is not found in the dictionary: the reverse of [defined]. | P W | forth |
| `alpha` | `( a -- )` | Sets the opacity of the drawing color, 0 to 255 (after `color`, which resets it). | - W |  |
| `anew` | `( "name" -- )` | Like marker, but first forgets the word of that name and everything after it if it exists, so a file can be loaded again without piling up its words. | P W | lugforth |
| `apps` | `( -- )` | The layer of the programs loaded when called, `ed writhdeck gfx x11 visual asm lib-needs`... (vocabulary): `also apps` adds it. | P W | forth |
| `begin-structure` | `( "name" -- addr 0 )` |  | P W | forth |
| `black` | `( -- $rrggbb )` | The color black, $000000: `black color`. | - W |  |
| `blue` | `( -- $rrggbb )` | The color blue, $0000ff: `blue color`. | - W |  |
| `box` | `( x y w h -- )` | Fills a rectangle. At the web prompt it opens the drawing area first. | - W |  |
| `brown` | `( -- $rrggbb )` | The color brown, $804000: `brown color`. | - W |  |
| `CALL` | `( xt -- )` | Calls a foreign function through the FFI. Used by `sofunc`, `sysfunc` (POSIX) and `JSWORD:` (web). | - W |  |
| `cell-` | `( a -- a )` | The address of the previous cell: a minus the size of a cell (8 bytes). | P W | lugforth |
| `cfield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `circle` | `( cx cy r -- )` | Draws the outline of a circle. | - W |  |
| `cls` | `( -- )` | Clears the drawing area to black. | - W |  |
| `color` | `( $rrggbb -- )` | Sets the drawing color: `red color`, `$ff8000 color`. | - W |  |
| `colors` | `( -- )` | Web build: prints all 256 terminal colors, to see what `fg` and `bg` give. | - W |  |
| `console-colors` | `( fg bg -- )` | Sets the colors of the text and of the background of the console window or web page, as `SCREEN 7,4` on a Thomson TO7: 0 to 15 are colors of `ink`, another number is `$rrggbb`, -1 keeps a color. | - W |  |
| `cs-pick` | `( n -- )` |  | P W | forth |
| `cs-roll` | `( n -- )` |  | P W | forth |
| `cyan` | `( -- $rrggbb )` | The color cyan, $00ffff: `cyan color`. | - W |  |
| `d>` | `( d d -- f )` | True when the signed double d1 is greater than d2. | P W | lugforth |
| `default-key` | `( -- c )` | The standard input `key` of the platform, what `key` does by default. | P - | lugforth |
| `default-type` | `( a n -- )` | The standard output `type` of the platform, what `type` does by default. | P - | lugforth |
| `dffield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `disc` | `( cx cy r -- )` | Fills a disc. | - W |  |
| `dot` | `( x y -- )` | Draws a pixel. At the web prompt it opens the drawing area first. | - W |  |
| `ed` | `( "file" -- )` | The text editor written in Forth. See the manual. | P - | apps |
| `ed-arg` |  |  | P - | lugforth |
| `ed-arg-n` | `( -- n )` | Length of the file name kept in `ed-arg` (the name typed after `ed` or `writhdeck`). | P - | lugforth |
| `ed-go` |  |  | P - | lugforth |
| `ed-loaded` |  |  | P - | lugforth |
| `ed-src` |  |  | P - | lugforth |
| `ekey` | `( -- u )` |  | P W | forth |
| `ekey>char` | `( u -- u false \| ch true )` |  | P W | forth |
| `ekey?` | `( -- f )` |  | P W | forth |
| `emit?` | `( -- f )` |  | P W | forth |
| `end-structure` | `( addr n -- )` |  | P W | forth |
| `eval-copy` | `( a n -- )` | Evaluates the string a n after copying it to the heap, then restores the input source. Used for code kept as a string that evaluating would overwrite (the code of ed, writhdeck and the console window). | P - | lugforth |
| `field:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `fill32` | `( a n v )` | 4 bytes each: l!, not ! | - W |  |
| `form` | `( -- h w )` | The height and width of the terminal, in characters. | P - | lugforth |
| `forth-builtins` | `( -- )` | The vocabulary at the bottom of `forth`, holding the words defined in C. They are moved into `forth` when the system starts. | P W | forth |
| `forth-wordlist` |  |  | P W | forth |
| `frame` | `( x y w h -- )` | Draws the outline of a rectangle. | - W |  |
| `ftrunc` | `( r -- r' )` |  | P W | forth |
| `fvalue` | `( r "name" -- )` |  | P W | forth |
| `gfx` | `( -- )` | Lazy loaded drawing, keys and sound words for games (SDL2 on Linux, Windows and macOS; the framebuffer on the boards and DOS; the canvas on the web); then the vocabulary they are in. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-abc` | `( -- )` | Lazy loaded reader and player of tunes in ABC notation (the same as `sdl2-abc`). See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-font` | `( -- )` | Loads the font words: SDL2_ttf (TrueType) on Linux, Windows and macOS; on the boards and DOS the built-in 8x8 font of `gfx`. Old name `sdl2-ttf`. See `docs/en/07_GFX.md`. | P - | apps |
| `gfx-image` | `( -- )` | Loads the image words: SDL2_image (files) on Linux, Windows and macOS; on the boards, DOS and the web those of `gfx`. Old name `sdl2-image`. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-sound` | `( -- )` | Loads the sound and music file words: SDL2_mixer on Linux, Windows and macOS; on the boards, DOS and the web those of `gfx`. Old name `sdl2-mixer`. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-tic80` | `( -- )` | Lazy loaded words of the fantasy console TIC-80 (`CLS`, `PIX`, `RECT`, `CIRC`, `PRINT`, `BTN`...) in the vocabulary `tic80`, with the names and stack effects of `ports/tic80/api.h`; `tic80-run` calls `BOOT` and `TIC` at 60 frames a second. See `docs/en/07_GFX.md`. | P W | apps |
| `graphic` | `( -- )` | Loads `sdl2` and makes the drawing words (`line`, `box`, `color`, `cls`...) work at the prompt: in the console window under the text, on the web page in a drawing area above it. | - W |  |
| `gray` | `( -- $rrggbb )` | The color gray, $808080: `gray color`. | - W |  |
| `green` | `( -- $rrggbb )` | The color green, $00c000: `green color`. | - W |  |
| `gui-load` | `( -- )` | Compiles the code of the console window (`gui-src`) if it is not yet. | P - | lugforth |
| `gui-src` | `( -- a n )` | The source of the console window (`lugforth --gui`), a string compiled when the window is first opened. | P - | lugforth |
| `gui-ttf-src` | `( -- a n )` | The source of the TrueType font part of the console window, compiled only when a font is asked for. | P - | lugforth |
| `gui-tty?` | `( -- f )` | True when standard input is a terminal (then the window is not needed). | P - | lugforth |
| `hline` | `( x y w -- )` | Draws a horizontal line of w pixels. | - W |  |
| `ink` | `( n -- )` | Sets the drawing color by number, 0 to 15 (0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6 cyan, 7 white...). | - W |  |
| `layers` | `( -- )` | Every vocabulary with its number of words; + : in the search order, or a layer that is on. | P W | forth |
| `layers-all` | `( -- )` | Every layer: forth finds every word. | P W | forth |
| `layers-base` | `( -- )` | No layer: forth holds the standard words only; also NAME adds one vocabulary. | P W | forth |
| `lib-again` | `( a n -- )` | the library redefined the word a n: run the new one, which parses the line itself | P - | apps |
| `lib-include` | `( a n -- )` | Includes the file a n of lib/ once (what `lib-needs` does with a parsed name): from a folder, else from the zip glued to lugforth (lugforth-full) or lugforth-lib.zip beside it. | P - | apps |
| `lib-needs` | `( "name" -- )` | Includes the file of lib/ once, as needs does, from any folder: `lib-needs httpd.fs`, `lib-needs pthreads.fs`. | P - | apps |
| `lib-path` | `( a n -- a2 n2 )` | The whole path of the file a n of lib/, the libraries that are not built in, from any folder: $LUGFORTH_LIB, beside lugforth, ../../lib (the source tree), ../share/lugforth/lib, ../data/lugforth/lib (Haiku), $LUGFORTH_EXAMPLES/../lib. Throws when it is nowhere. | P - | apps |
| `line` | `( x1 y1 x2 y2 -- )` | Draws a line in the current color. Typed at the web prompt before `graphic`, it opens the drawing area first. | - W |  |
| `lineto` | `( x y -- )` | A line from the end of the last `line`, `lineto` or `plot` to x y (gfx short words). See docs/en/09_GFX-words.md. | - W |  |
| `lug-turnkey` | `( "program" "name" [ "file" ... ] -- )` | Packs a program and the files its sources name into name.lug, with `--bin` also a copy of lugforth named name (lib/turnkey.fs, Linux): `lug-turnkey game.fs mygame levels/ --bin`. `--icon logo.png` gives the container its icon.png. | P - | apps |
| `lugforth` | `( -- )` | The layer of the extensions of Lugforth and uEforth (vocabulary): `also lugforth` adds it to the search order, `layers-all` turns every layer on. See the Layers section of the manual. | P W | forth |
| `lugforth-builtins` |  | The fork that holds the primitives of C that are not standard (`sp@ -rot >link`...), in the layer lugforth. | P W | lugforth |
| `magenta` | `( -- $rrggbb )` | The color magenta, $ff00ff: `magenta color`. | - W |  |
| `n>r` | `( i*x n -- )` |  | P W | forth |
| `name>compile` | `( nt -- x xt )` |  | P W | forth |
| `name>interpret` | `( nt -- xt )` |  | P W | forth |
| `noop` | `( -- )` | Does nothing. Handy as the default of a defer. | P W | lugforth |
| `not` | `( f -- f )` | Flag inversion (same as 0=): 0 gives -1 (true), any other value gives 0 (false). | P W | lugforth |
| `nr>` | `( -- i*x n )` |  | P W | forth |
| `ok` | `( -- )` | Prints the ` ok` after a line is interpreted. | P W | lugforth |
| `opengl` | `( -- )` | loads the 3D words (OpenGL ES 3.0, WebGL 2) and gfx | P W | apps |
| `orange` | `( -- $rrggbb )` | The color orange, $ff8000: `orange color`. | - W |  |
| `order-keep` | `( i*x xt -- j*x )` | Runs xt; after it, even after a throw, the search order and current are as before. | P - | lugforth |
| `order-restore` | `( buf -- )` | Gives back the search order and the current vocabulary of order-save, and frees its copy. | P - | lugforth |
| `order-save` | `( -- buf )` | Copies the search order and the current vocabulary to the heap. | P - | lugforth |
| `pager-off` | `( -- )` | Turns the pager off. | P - | lugforth |
| `pager-on` | `( -- )` | Stops the output at each screenful at the prompt (space, Enter or q). | P - | lugforth |
| `paint` | `( x y -- )` | Flood fill with the pen: the area of the color found at x y, up to any other color (gfx short words, common/flood.fs). See docs/en/09_GFX-words.md. | - W |  |
| `pink` | `( -- $rrggbb )` | The color pink, $ff80c0: `pink color`. | - W |  |
| `place` | `( a n dst -- )` | Copies the string a n to dst as a counted string: the length in the first byte, then the characters. | P W | lugforth |
| `plot` | `( x y -- )` | Alias of `dot` (gfx short words): draws one pixel, and `lineto` starts there. See docs/en/09_GFX-words.md. | - W |  |
| `posix` | `( -- )` | Vocabulary of the system calls and constants of Linux and macOS. | P - | lugforth |
| `purple` | `( -- $rrggbb )` | The color purple, $800080: `purple color`. | - W |  |
| `rand-seed` |  | The seed of random (a linear congruential generator). Change it to get another sequence: ms-ticks 1 or rand-seed ! | P W | lugforth |
| `random` | `( n -- r )` | JavaScript function of the web page. | P W | lugforth |
| `red` | `( -- $rrggbb )` | The color red, $ff0000: `red color`. | - W |  |
| `rgb` | `( r g b -- )` | Sets the drawing color from its three components, 0 to 255. | - W |  |
| `rgba` | `( r g b a -- )` | Same as `rgb`, with the alpha (opacity). | - W |  |
| `scan` | `( a n ch -- a n )` | Skips characters of the string a n until the first ch. Leaves the rest, starting at that character (n is 0 if ch is not found). | P W | lugforth |
| `sdl2` | `( -- )` | The first name of `gfx`: loads the same words, and once they are loaded selects their vocabulary. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-abc` | `( -- )` | Lazy loaded reader and player of tunes in ABC notation. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-image` | `( -- )` | Lazy loaded SDL2_image sprites. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-mixer` | `( -- )` | Lazy loaded SDL2_mixer sound, music and soundfont. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-ttf` | `( -- )` | Lazy loaded SDL2_ttf text. See `docs/en/07_GFX.md`. | P - | apps |
| `shell` | `( -- )` | The layer of the shell commands, `ls cd pwd cat cp mv rm mkdir rmdir touch dump-file` (vocabulary): `also shell` adds it. | P W | forth |
| `skip` | `( a n ch -- a n )` | Skips the leading characters ch of the string a n. Leaves the rest, starting at the first character that is not ch. | P W | lugforth |
| `sockets` | `( -- )` | Lazy loaded BSD sockets. | P - | lugforth |
| `spleen-b64` | `( -- a n )` | The glyphs of Spleen in base64: 27008 bytes once decoded (8x16, then 12x24, then 16x32). | P - | lugforth |
| `system` | `( a n -- )` | runs a shell command: the SYSTEM of Forth 2012 (its status is lost) | P - | forth |
| `termios` | `( -- )` | Vocabulary of terminal handling. | P - | lugforth |
| `tic80-loader` | `( -- )` | The vocabulary of what finds and loads the words and the cartridges of TIC-80 (`tic80-cart?`, `tic80-included`, `tic80-source`...): `also tic80-loader`. | P W | lugforth |
| `traverse-wordlist` | `( i*x xt wid -- j*x )` | Calls xt ( nt -- f ) on each word of wid, the newest first, while it gives true. The words of the kernel (the builtins of C) and the smudged ones are not in the walk. | P W | forth |
| `ud.` | `( ud -- )` | Prints an unsigned double number followed by a space. | P W | lugforth |
| `ui` | `( -- )` | Lazy loaded words for windows (the web version; Linux and Haiku after `make -C ports/iup`); then the vocabulary they are in. See `docs/en/10_UI.md`. | P W | apps |
| `web` | `( -- )` | Web build: the vocabulary of the words specific to the browser (the JS interpreter, `JSWORD:`...). | - W |  |
| `which` | `( "name" -- )` | The vocabularies that hold a word of this name, and how to reach those not searched. | P W | forth |
| `white` | `( -- $rrggbb )` | The color white, $ffffff: `white color`. | - W |  |
| `without` | `( "name" -- )` | Takes the layer name (lugforth, shell or apps) away from what `forth` finds; `layers-all` or `also name` brings it back. | P W | forth |
| `words-all` | `( -- )` | Like `words`, for every vocabulary where `forth` looks (the search order, then the layers that are on), each under its name. | P W | forth |
| `words-of` | `( "name" -- )` | Like `words`, for the layer or vocabulary of this name (`words-of lugforth`), whether it is searched or not; every vocabulary of that name. | P W | forth |
| `writhdeck` | `( "file" -- )` | The writing editor (port of WrithDeck) built on `ed`, with a file browser when called alone. See the manual. | P - | apps |
| `x11` | `( -- )` | Lazy loaded X11 bindings. | P - | apps |
| `yellow` | `( -- $rrggbb )` | The color yellow, $ffff00: `yellow color`. | - W |  |

## Le vocabulaire `internals` (Linux)

Words of the inner workings: the interpreter loop, the dictionary, system variables. Use `internals words`, or put `internals` in the search order with `also internals`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `#f+s` | `( r -- )` |  | P |
| `#places` | `( u -- u' )` | the digits after the point, and the point: u' is what is left | P |
| `$@` |  |  | P |
| `$copy` | `( a n -- a' n )` |  | P |
| `$place` | `( a n -- )` |  | P |
| `'argc` | `( -- a )` |  | P |
| `'argv` | `( -- a )` |  | P |
| `'boot` | `( -- a )` |  | P |
| `'boot-size` | `( -- a )` |  | P |
| `'builtins` |  |  | P |
| `'cold` | `( -- a )` | Address of the word that will be run on startup. | P |
| `'context` | `( -- a )` |  | P |
| `'heap` | `( -- a )` |  | P |
| `'heap-size` | `( -- a )` |  | P |
| `'heap-start` | `( -- a )` |  | P |
| `'latestxt` | `( -- a )` |  | P |
| `'ls-why` |  | a port may say why a folder cannot be read (no disk) | P |
| `'notfound` | `( -- a )` |  | P |
| `'runner` | `( -- a )` |  | P |
| `'see-builtin` |  | a port: ( xt -- ) says what a primitive is | P |
| `'see-does` |  | a port: ( xt -- f ) true when it has said what xt is | P |
| `'stack-cells` | `( -- a )` |  | P |
| `'SYS` |  |  | P |
| `'throw-handler` | `( -- a )` |  | P |
| `'throw-hook` |  |  | P |
| `'tib` | `( -- a )` |  | P |
| `'with-layers` |  |  | P |
| `(+LOOP)` |  |  | P |
| `(+to)` | `( xt -- )` |  | P |
| `(.where)` | `( -- )` |  | P |
| `(?DO)` |  |  | P |
| `(defined?)` | `( "name" -- xt\|0 )` | the xt of the next word, in any state | P |
| `(DO)` |  |  | P |
| `(evaluate)` | `( a n -- )` | evaluate, the block being loaded stays: see load | P |
| `(LOOP)` |  |  | P |
| `(search)` | `( a1 n1 a2 n2 a0 n0 -- a n f )` | Helper of `search`: looks for the string a2 n2 in a1 n1, starting at a0 n0. | P |
| `(to)` | `( xt -- )` |  | P |
| `(um*)` | `( a b lo hi ah -- lo hi )` | Helper of `um*`: one step of the unsigned multiplication of two cells into a double. | P |
| `)leaving` |  |  | P |
| `*emit` | `( n -- )` |  | P |
| `*key` | `( -- n )` |  | P |
| `+evaluate1` |  |  | P |
| `+TAB` |  | Constant, 32. | P |
| `--?` | `( a n -- )` |  | P |
| `-1` |  |  | P |
| `-TAB` |  | Constant, 64. | P |
| `.error` | `( n -- )` |  | P |
| `.where` | `( n -- )` | the words that were running at the throw n, the last one called first | P |
| `.why` | `( n -- )` |  | P |
| `/float` |  |  | P |
| `0` |  |  | P |
| `0BRANCH` |  | Primitive defined in C. | P |
| `1` |  |  | P |
| `10^n` | `( k -- u )` |  | P |
| `10^places` | `( -- u )` |  | P |
| `2^cell` | `( -- r )` |  | P |
| `2value-sample` |  |  | P |
| `:}?` | `( a n -- f )` |  | P |
| `<>locals` |  |  | P |
| `>digit` | `( ch -- n\|-1 )` |  | P |
| `>vocnext` | `( xt -- xt )` |  | P |
| `?arrow.` |  |  | P |
| `?echo` | `( n -- )` |  | P |
| `?ins.` | `( xt -- xt )` |  | P |
| `?room` |  |  | P |
| `?see-flags` |  |  | P |
| `?stack` |  |  | P |
| `?where` | `( -- )` |  | P |
| `@line` | `( n -- )` |  | P |
| `[SKIP]` |  |  | P |
| `[SKIP]'` |  |  | P |
| `ALITERAL` |  | Primitive defined in C. | P |
| `ARGS_MARK` |  | Constant, 128. | P |
| `arrow` |  |  | P |
| `autoexec` |  |  | P |
| `banner-hidden` |  |  | P |
| `block-data` |  |  | P |
| `block-dirty` |  |  | P |
| `boot-prompt` |  |  | P |
| `boot-set-title` |  |  | P |
| `BRANCH` |  | Primitive defined in C. | P |
| `builtin-xt?` | `( xt -- f )` | is it a primitive of the table of C | P |
| `BUILTIN_FORK` |  | Constant, 4. | P |
| `BUILTIN_MARK` |  | Constant, 8. | P |
| `c"buf` |  |  | P |
| `ca@` | `( a -- n )` |  | P |
| `CALL0` | `( fn -- n )` |  | P |
| `CALL1` | `( n fn -- n )` |  | P |
| `CALL10` | `( n n n n n n n n n n fn -- n )` |  | P |
| `CALL11` |  |  | P |
| `CALL12` |  |  | P |
| `CALL13` |  |  | P |
| `CALL14` |  |  | P |
| `CALL15` |  |  | P |
| `CALL2` | `( n n fn -- n )` |  | P |
| `CALL3` | `( n n n fn -- n )` |  | P |
| `CALL4` | `( n n n n fn -- n )` |  | P |
| `CALL5` | `( n n n n n fn -- n )` |  | P |
| `CALL6` | `( n n n n n n fn -- n )` |  | P |
| `CALL7` | `( n n n n n n n n fn -- n )` |  | P |
| `CALL8` |  |  | P |
| `CALL9` | `( n n n n n n n n n fn -- n )` |  | P |
| `CALLCODE` |  |  | P |
| `cand` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cases` |  |  | P |
| `cat-loop` | `( fh -- )` | Helper of `cat`: copies the open file fh to the terminal until its end. | P |
| `cb` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cell-base` | `( a -- a )` |  | P |
| `cell-mask` |  |  | P |
| `cell-shift` | `( a -- a )` |  | P |
| `cfirst` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `clobber` | `( a -- )` |  | P |
| `clobber-line` | `( a -- a' )` |  | P |
| `close-throw` | `( n ior -- )` | Throws the first error of the two (n from the work, ior from closing the file), else does nothing. | P |
| `cn` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `code-mark` | `( -- n )` |  | P |
| `code.` | `( n -- )` |  | P |
| `colon-holding?` | `( a xt -- f )` | is a inside the body of this colon definition | P |
| `common-default-use` |  |  | P |
| `count-lines` | `( a a' -- n )` | the number of the line that holds a', in a text that starts at a | P |
| `cremit` | `( ch -- )` |  | P |
| `crtype` | `( a n -- )` |  | P |
| `ctl-abort` | `( -- )` | an error left an unnamed word half built | P |
| `ctl-add` | `( delta xt -- )` |  | P |
| `ctl-buf` |  | the unnamed word is compiled here, so the dictionary is untouched | P |
| `ctl-compile` | `( xt -- )` | in the unnamed word: the structure word runs, and the depth follows | P |
| `ctl-delta` | `( xt -- delta -1 \| 0 )` | 2 starts a temporary word, 1 opens, -1 closes | P |
| `ctl-depth` |  | structures opened and not yet closed | P |
| `ctl-finish` | `( -- )` |  | P |
| `ctl-heap` |  | the real heap pointer, while the unnamed word is built in ctl-buf | P |
| `ctl-install` | `( -- )` | Asked before the others (the stack of recognizers is read from its bottom) | P |
| `ctl-latest` |  | the last dictionary entry before the unnamed word | P |
| `ctl-live?` | `( -- f )` | a temporary word is the one being compiled | P |
| `ctl-n` |  |  | P |
| `ctl-open` | `( xt -- )` | if, do... met outside a definition | P |
| `ctl-restore` | `( -- )` | back to the real dictionary | P |
| `ctl-size` |  | Constant, 8192. | P |
| `ctl-table` |  | pairs: xt, delta | P |
| `ctl-xt` |  | the unnamed word being compiled, 0 when none | P |
| `ctl:` | `( delta "name" -- )` |  | P |
| `cuniq` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `da` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dbuf` | `( -- a )` | Buffer of 80 characters where `ud>s` builds the digits. | P |
| `default-fprompt` |  |  | P |
| `default-prompt` |  |  | P |
| `default-remember-filename` |  |  | P |
| `definer` | `( a -- xt \| 0 )` | the colon definition that holds this address | P |
| `digit` | `( u -- c )` |  | P |
| `digit-at` | `( a n -- d -1 \| 0 )` |  | P |
| `digit-char` | `( n -- ch )` | The character of a digit 0 to 35: 0-9 then A-Z. | P |
| `dirent-type!` | `( dh ent -- ent )` | Internal: on Haiku, writes the type of a directory entry where `.d_type` reads it. | P |
| `dirname` | `( a n -- )` |  | P |
| `dl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dlit` | `( lo hi -- )` |  | P |
| `dn` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dnum?` | `( a n -- lo hi f )` |  | P |
| `do-local` | `( n -- )` | + cell: no return address of a colon word | P |
| `do-notfound` | `( a n -- )` |  | P |
| `DOCOL` |  | Primitive defined in C. | P |
| `DOCON` |  | Primitive defined in C. | P |
| `DOCREATE` |  | Primitive defined in C. | P |
| `DODOES` |  | Primitive defined in C. | P |
| `does-like?` | `( xt xt' -- f )` |  | P |
| `DOFLIT` | `( --- )` | Puts a float from the next cell onto float stack. | P |
| `DOLIT` |  | Primitive defined in C. | P |
| `DONEXT` |  | Primitive defined in C. | P |
| `DOSET` |  | Primitive defined in C. | P |
| `DOVAR` |  | Primitive defined in C. | P |
| `dpath` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dpos` | `( -- a )` | Variable: the position in `dbuf` of the digits being built. | P |
| `dprefix` | `( ch -- base \| 0 )` |  | P |
| `dump-line` | `( a -- a )` |  | P |
| `e'` | `( n -- )` |  | P |
| `e-add` | `( buf n i -- buf n' )` | the argument i and a blank, after the n bytes already there | P |
| `e-is-e?` | `( i -- f )` |  | P |
| `e-line` | `( from -- a n next )` | the arguments from there up to the next -e, one line of Forth | P |
| `e-run` | `( -- )` | lugforth -e words... [-e words...]: each -e starts a line, run in order | P |
| `ea` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `eat-till-cr` |  |  | P |
| `edit-accept` | `( -- )` | Deferred word: the line input used by the prompt. Set to `accept` by default, to the line editor when it is loaded. | P |
| `el` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `en` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `ends/` | `( a n -- f )` |  | P |
| `eol-char` |  |  | P |
| `ep` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `errno` | `( -- err )` | -- ESP32 only as of v7.0.7.2 | P |
| `error-line` |  | where the file being read failed, see evaluate-lines | P |
| `error-said?` | `( n -- f )` | abort says nothing, abort" ?stack and notfound have already spoken | P |
| `error-text` | `( n -- a n \| 0 0 )` |  | P |
| `error-told` |  | include has already explained the -38 it throws | P |
| `evaluate&fill` |  |  | P |
| `evaluate-buffer` |  |  | P |
| `evaluate-lines` | `( a n fh -- )` | the text a n, one line at a time: SOURCE is the line being read | P |
| `EVALUATE1` | `( -- )` | Primitive defined in C. | P |
| `explain-throw` |  |  | P |
| `f*10^` | `( n -- )` | in steps past 10^30, where 10^n alone could overflow | P |
| `f10^` | `( n -- )` | 10 to the power n, read as the text 1En: the nearest float | P |
| `f>s-near` | `( r -- n )` | to the nearest integer | P |
| `fault-trace` |  |  | P |
| `fbuf` |  |  | P |
| `fbuf#` |  |  | P |
| `fbuf-c` | `( i -- c )` |  | P |
| `fdir` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fexp10` | `( r -- r' n )` | r' from 1 up to 10; the power of ten in one step, not one digit at a time | P |
| `fexponent` | `( r -- n )` |  | P |
| `file-end` |  |  | P |
| `fill32` | `( a n v )` | 4 bytes each: l!, not ! | P |
| `first-lines` | `( a n -- )` | the first lines of a text, and how many there are | P |
| `fl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fl-bit` | `( x y -- a mask )` |  | P |
| `fl-fill` | `( lx rx y -- )` | a run of row y, then the rows above and below | P |
| `fl-h` |  |  | P |
| `fl-left` | `( x y -- lx )` |  | P |
| `fl-mark` | `( x y -- )` |  | P |
| `fl-max` |  | Constant, 16384. | P |
| `fl-ok?` | `( x y -- f )` | not filled yet, and of the color found at the start | P |
| `fl-pop` | `( -- x y )` |  | P |
| `fl-push` | `( x y -- )` |  | P |
| `fl-right` | `( x y -- rx )` |  | P |
| `fl-row` | `( lx rx y -- )` | the start of each run to fill on row y, between lx and rx | P |
| `fl-run` | `( x y -- )` | the whole run around x on row y | P |
| `fl-seen` |  |  | P |
| `fl-sp` |  |  | P |
| `fl-stack` |  |  | P |
| `fl-step` | `( x y -- )` |  | P |
| `fl-target` |  |  | P |
| `fl-w` |  |  | P |
| `float-digits` |  |  | P |
| `flood-fill` | `( x y w h -- )` | the area of the color at x y, inside w h, through flood-get and flood-span | P |
| `flood-get` | `( x y -- $rrggbb )` | Deferred: how `flood-fill` reads a pixel (each sdl2.fs points it at its own reading before `paint`). | P |
| `flood-span` | `( x y w -- )` | Deferred: how `flood-fill` fills a run of w pixels (`hline` in each sdl2.fs). | P |
| `fmarker` | `( -- i )` | where the exponent starts (e E d D or a sign past the first char), else the length | P |
| `fmode` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fname` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fork-size` | `( voc -- n )` | the primitives of C that are in this vocabulary | P |
| `free.` | `( nf nu -- )` |  | P |
| `fvalue-sample` |  |  | P |
| `f~a` |  |  | P |
| `f~b` |  |  | P |
| `f~c` |  |  | P |
| `grow-blocks` | `( n -- )` |  | P |
| `gui-folder` |  |  | P |
| `gui-folder!` | `( f -- )` |  | P |
| `gui-folder@` | `( -- f )` |  | P |
| `gui-open` | `( -- )` | Opens the console window (`--gui`): loads its code and runs `console`. | P |
| `gui-restore` | `( -- )` | Puts the search order back as the interpreter had it before the console window. | P |
| `gui-start` | `( -- )` | Starts the console window at boot for `lugforth --gui`; prints a message and ends when the build has no window (lugforth-mini). | P |
| `ha` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `handler` |  |  | P |
| `heap-mark` | `( -- a )` |  | P |
| `help-for` |  | what help shows for a name: the manual, where there is one (ports/posix/help.fs) | P |
| `help-load` | `( a n -- )` | lib/help.fs puts its own word in help-for | P |
| `hist` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-add` | `( a n -- )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-avail` | `( -- n )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-i` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-max` |  | Constant, 64. | P |
| `hist-n` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-save` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-slot` | `( k -- a )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist@` | `( k -- a n )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `host-const` | `( a n -- a \| 0 )` | Internal: the address of the value of that name in the C table of the system (ports/posix/host.h), or 0. | P |
| `host-haiku?` | `( -- f )` | Internal: true when the C program was built for Haiku (read by `on-haiku?`). | P |
| `host-mac?` | `( -- f )` | Internal: true when the C program was built for macOS (read by `on-mac?`). | P |
| `icr` |  |  | P |
| `image-head` |  |  | P |
| `image-ok?` | `( a n -- f )` | the image was saved where the code is now | P |
| `immediate?` | `( xt -- f )` |  | P |
| `IMMEDIATE_MARK` |  | Constant, 1. | P |
| `in-voc?` | `( xt voc -- f )` | is this word in the list of that vocabulary | P |
| `iname=` | `( a n b m -- f )` | the same name, case ignored | P |
| `include+` |  |  | P |
| `include-fid` | `( fh -- )` |  | P |
| `included-files` |  |  | P |
| `indent` |  |  | P |
| `indent+!` | `( n -- )` |  | P |
| `input-buffer` |  |  | P |
| `input-limit` |  | Constant, 200. | P |
| `int-max` | `( -- r )` |  | P |
| `internal?` | `( xt -- f )` | the words of the interpreter itself, of no use to the reader | P |
| `internalized` |  |  | P |
| `internals-builtins` |  |  | P |
| `interpret0` |  |  | P |
| `iz-bb` |  |  | P |
| `iz-bc` |  |  | P |
| `iz-bits` | `( n -- v )` | n bits, the first one is the lowest | P |
| `iz-code` |  |  | P |
| `iz-codes` | `( -- )` | the symbols of a block, with the tables iz-lc and iz-dc | P |
| `iz-construct` | `( h lens n -- )` | the table h of the n code lengths (cells) at lens | P |
| `iz-dbase` |  |  | P |
| `iz-dc` |  |  | P |
| `iz-decode` | `( h -- sym )` | a table: 16 counts, then the symbols in code order | P |
| `iz-dext` |  |  | P |
| `iz-distc` |  |  | P |
| `iz-dynamic` | `( -- )` |  | P |
| `iz-fill` | `( v a b -- )` |  | P |
| `iz-first` |  |  | P |
| `iz-fixed` | `( -- )` |  | P |
| `iz-h` |  |  | P |
| `iz-hcl` |  |  | P |
| `iz-i` |  |  | P |
| `iz-idx` |  |  | P |
| `iz-in` |  |  | P |
| `iz-lbase` |  |  | P |
| `iz-lc` |  |  | P |
| `iz-len` |  |  | P |
| `iz-lenc` |  | ---- inflate (RFC 1951, after puff.c by Mark Adler): a zip made by zip(1) is deflated | P |
| `iz-lens` |  |  | P |
| `iz-lext` |  |  | P |
| `iz-ls` |  |  | P |
| `iz-n` |  |  | P |
| `iz-nc` |  |  | P |
| `iz-nd` |  |  | P |
| `iz-nl` |  |  | P |
| `iz-offs` |  |  | P |
| `iz-order` |  |  | P |
| `iz-out` |  |  | P |
| `iz-rep` | `( len rep -- )` |  | P |
| `iz-run` | `( src dst -- )` | inflates the deflate data at src to dst | P |
| `iz-stored` | `( -- )` |  | P |
| `iz-tables` | `( n m -- )` | the lengths are in iz-lens: n for the symbols, then m for the distances | P |
| `known-xt?` | `( x -- f )` | True when x is the xt of a word: of a vocabulary, or a builtin of C. | P |
| `la` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `last-vocabulary` |  |  | P |
| `lay-apps` | `( -- wid )` |  | P |
| `lay-bare` |  | true when lugforth starts with no program (no file, no -e): set by the autoboot of the port | P |
| `lay-boot` | `( -- )` |  | P |
| `lay-boot-head` |  |  | P |
| `lay-boot0` |  |  | P |
| `lay-child?` | `( xt wid -- f )` | wid 0: a root | P |
| `lay-column` |  | width used on a line of 'layers' | P |
| `lay-count` |  |  | P |
| `lay-find` | `( a n -- xt \| 0 )` | the newest word named a n in the list of forth itself | P |
| `lay-forth` | `( -- wid )` |  | P |
| `lay-help0` |  |  | P |
| `lay-in-order?` | `( wid -- f )` |  | P |
| `lay-info0` |  |  | P |
| `lay-kid` | `( xt wid -- xt \| 0 )` | from xt on, the first vocabulary that is a child of wid | P |
| `lay-layer?` | `( xt -- f )` |  | P |
| `lay-length` |  | length of the word being named | P |
| `lay-link` | `( mask -- )` | forth goes on into the layers of the mask, in this order | P |
| `lay-lugforth` | `( -- wid )` |  | P |
| `lay-mask` |  | the layers of a state that is not layers-all: 1 lugforth, 2 shell, 4 apps | P |
| `lay-more` |  | for each depth: does another child follow | P |
| `lay-move` | `( a n -- )` | every word a n of forth goes to the current vocabulary, | P |
| `lay-name=` | `( a n b m -- f )` |  | P |
| `lay-names` | `( a n wid -- )` |  | P |
| `lay-now` | `( -- mask )` |  | P |
| `lay-others` | `( -- count total )` | the vocabularies that are not layers, as a tree | P |
| `lay-parent` | `( xt -- wid \| 0 )` | the vocabulary its list goes on into, 0 if sealed | P |
| `lay-root?` | `( wid -- f )` | no parent of its own: sealed, or going on into forth or a layer | P |
| `lay-row` | `( xt d -- )` | one line of the tree: + \|   \|-- name   count | P |
| `lay-say` | `( a m wid -- )` | names the word if this build has it; a full line goes on below, under the first name | P |
| `lay-set` | `( mask -- )` |  | P |
| `lay-shell` | `( -- wid )` |  | P |
| `lay-start-mask` |  | a bare lugforth: forth, shell and apps | P |
| `lay-tail` | `( wid -- a )` | the link that ends the list of this vocabulary | P |
| `lay-token` |  |  | P |
| `lay-total` |  |  | P |
| `lay-tree` | `( wid d -- )` | the children of wid, each followed by its own | P |
| `lay-unlink` | `( xt -- )` | takes xt out of the list of forth | P |
| `lay-upper` | `( c -- c )` |  | P |
| `lay-with` | `( i*x xt -- j*x )` |  | P |
| `lay.` | `( wid a n bit -- count )` | one line of layers | P |
| `layers-of` |  |  | P |
| `layers-on` |  | -1: every layer (layers-all); 0: the layers of lay-mask; 1: every layer, for a file or a loader | P |
| `layer{` | `( "name..." "}layer" -- )` | a name absent from this build is skipped | P |
| `lc` | `( ch -- ch' )` |  | P |
| `le-accept` | `( a n -- n )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-back` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-bs` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-c0` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cand` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-end` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-eol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-screen` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cmp` | `( p q -- -1\|0\|1 )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-collect` | `( -- )` | send each candidate to sink | P |
| `le-cols` | `( from to -- n )` | the letters, so the columns, between two positions of the line | P |
| `le-common` | `( a n -- c )` | length in common with cand | P |
| `le-complete` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-complete1` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cont?` | `( p -- f )` | the byte at p goes on a letter of several bytes (UTF-8) | P |
| `le-cr` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-del` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-down` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-dpath` | `( a n -- )` | the directory typed, ~ expanded, "." when empty | P |
| `le-each` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-emit` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-end` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-entry` | `( ent -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-esc[` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-escape` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-filectx?` | `( a n -- f )` | a word that takes a file name | P |
| `le-files` | `( dir-a dir-n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-final` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-fix` | `( cols -- )` | text ending at the end of a row: the cursor goes to the next one | P |
| `le-fold` | `( c -- c' )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-force` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-forward` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-getenv` |  | C function `getenv`, 1 argument. | P |
| `le-goto` | `( p -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-hidden?` | `( a n -- f )` | a dot file, not wanted unless the typed name starts with a dot | P |
| `le-home` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-ieq` | `( a b n -- f )` | same text, ignoring case | P |
| `le-ins` | `( xt -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-insert` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-insert-str` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-is?` | `( a n b m -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-key` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-kill-bol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-kill-eol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-lc` | `( c -- c' )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-left` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-line` | `( -- a n )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-list` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-match?` | `( a n -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-move` | `( from to -- )` | the cursor, from a column of the line to another | P |
| `le-n.` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-name` | `( a n -- )` | a name of the folder, fdir says whether it is a folder itself | P |
| `le-next` | `( -- p )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-pathy?` | `( -- f )` | looks like a path: starts with . or ~, or has a / | P |
| `le-place` |  | Lines longer than a row: a console that knows its width and where the line starts puts the xt of ( -- cols col ) in le-place; the cursor then goes up and down the rows. | P |
| `le-pool` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-prev` | `( -- p )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-prevword` | `( -- a n )` | the word before it | P |
| `le-print` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-quoter?` | `( a n -- f )` | s" z" r\| r~ | P |
| `le-reading` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-redraw` | `( oldcols -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-right` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-rows` | `( n c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-set` | `( a n -- )` | replace the whole line | P |
| `le-sort` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-space` |  | a space after a completed word; if one follows already, step over it | P |
| `le-split` | `( -- dir-a dir-n )` | the word is dir/name: pa pl get the name | P |
| `le-start` | `( -- )` | at the prompt: the width of the rows, the column of the line | P |
| `le-tty?` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-type` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-uc` | `( c -- C )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-up` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-upper?` | `( a n -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-vins` | `( voc -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-virtual` | `( dh -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-virtual?` | `( dh -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-wid` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-word-cb` | `( xt -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-wstart` | `( -- n )` | start of the word before the cursor | P |
| `leaving` |  |  | P |
| `leaving(` |  |  | P |
| `leaving,` |  |  | P |
| `lf` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lib+` | `( a n -- )` | adds to the path being made, always zero terminated | P |
| `lib-abs` |  |  | P |
| `lib-at?` | `( a n b m -- f )` | the name in the folder a n followed by b m: does it open? | P |
| `lib-buf` |  |  | P |
| `lib-buf#` |  |  | P |
| `lib-chmod` |  | C function `chmod`, 2 arguments. | P |
| `lib-current` |  |  | P |
| `lib-dot?` | `( a n -- f )` |  | P |
| `lib-env` | `( z -- a n )` | a variable of the environment, 0 0 when it is not set | P |
| `lib-exe` |  | the whole name of lugforth: a n | P |
| `lib-exe-dir` | `( -- a n )` | the folder of the running lugforth, with its last /, or 0 0 | P |
| `lib-find` | `( -- f )` | the name in each folder, in the order above, until one opens | P |
| `lib-found` | `( -- a n )` | the file lib-find opened, as an absolute path: a relative one would be read from the folder of the including file | P |
| `lib-getenv` |  | C function `getenv`, 1 argument. | P |
| `lib-load` | `( -- )` |  | P |
| `lib-missing` | `( -- )` |  | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | the file name of a shared library on this system | P |
| `lib-on-path` | `( a n -- a2 n2 )` | the folder of PATH that holds the command a n, or 0 0 | P |
| `lib-order` |  |  | P |
| `lib-pkg-root` | `( -- a n )` | $LUGFORTH_PKG, else the folder of data of the user; 0 characters with no HOME | P |
| `lib-pkg?` | `( -- f )` | lib-wanted is NAME.fs, and the package NAME is there: its path is in lib-buf | P |
| `lib-realpath` |  | C function `realpath`, 2 arguments. | P |
| `lib-root` |  | ---- the packages of the user (lib/pkg.fs): packages/NAME/NAME.fs in lib-pkg-root | P |
| `lib-seen` |  | the names already run from a zip (a file goes through required) | P |
| `lib-seen#` |  |  | P |
| `lib-seen+` | `( -- )` |  | P |
| `lib-seen?` | `( -- f )` |  | P |
| `lib-self` |  |  | P |
| `lib-system` |  | C function `system`, 1 argument. | P |
| `lib-wanted` |  |  | P |
| `lib-zip` | `( -- a n )` | lib-wanted from the zip glued to lugforth, else from lugforth-lib.zip | P |
| `line-end` | `( a -- a' )` | after the last character that is not blank | P |
| `line-pos` |  |  | P |
| `line-width` |  |  | P |
| `loader-text?` | `( a -- f )` | A loader keeps its source as a string and gives it to evaluate: a address, n length, then evaluate or ['] evaluate. a points at the first literal. | P |
| `LOCAL!` |  |  | P |
| `LOCAL+!` |  |  | P |
| `local-op` |  |  | P |
| `LOCAL@` |  |  | P |
| `locals-area` |  |  | P |
| `locals-capacity` |  | Constant, 1280. | P |
| `locals-gap` |  |  | P |
| `locals-here` |  |  | P |
| `LONG-SIZE` |  |  | P |
| `lowc` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lp` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lp-a` |  |  | P |
| `lp-cut` | `( -- k )` | the length of the first folder of what is left of PATH | P |
| `lp-n` |  |  | P |
| `lp-p` |  |  | P |
| `lp-p#` |  |  | P |
| `lq` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `ls-loop` | `( dh -- )` | Helper of `ls`: prints the entries of the open directory dh. | P |
| `lug-del` | `( e en c cn -- f )` | takes the entry out of the container: true when it was there | P |
| `lug-get` | `( c cn e en -- a n f )` | the bytes of the entry in a buffer of its own (one more byte after them), true when it is there | P |
| `lug-included` | `( a n -- )` | a project container: its main.fs runs, the other files are name.lug/x.fs | P |
| `lug-list` | `( c cn d dn -- a n f )` |  | P |
| `lug-main` |  |  | P |
| `lug-put` | `( d dn  e en  c cn -- )` | the text d dn becomes the entry e en of the container c cn | P |
| `lug?` | `( a n -- f )` | the name ends with .lug or .zip | P |
| `lup` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `m-neg` |  |  | P |
| `m-rem` |  |  | P |
| `m-t0` |  |  | P |
| `m-t1` |  |  | P |
| `m-t2` |  |  | P |
| `mark-bare` | `( f -- )` | a boot with no layers | P |
| `mem=` | `( a a n -- f )` |  | P |
| `name=` | `( a1 n1 a2 n2 -- f )` | the names of a substitution: the case does not count, as for the words | P |
| `nest-depth` |  |  | P |
| `node-at` |  |  | P |
| `node-name` | `( node -- a n )` |  | P |
| `node-text` | `( node -- a n )` |  | P |
| `NONAMED` |  | Constant, 16. | P |
| `nonvoc?` | `( xt -- f )` |  | P |
| `NOP` |  | Primitive defined in C. | P |
| `note-throw` | `( n -- )` |  | P |
| `notfound` | `( a n n -- )` |  | P |
| `nr-ret` |  |  | P |
| `onlines` | `( xt -- xt )` |  | P |
| `opcode-as` | `( "op" "name" -- )` | A port with tier 2 opcodes has DO ?DO LOOP +LOOP in C: opcode-as (DO) DO gives the Forth DO the code field of the opcode, as BEGIN and IF are made above, so it stays the one word that see and utils.fs mark. Without them, on the web, the Forth versions run. | P |
| `opcode-of` | `( xt -- xt' \| 0 )` | The builtin of C whose code field a word of the dictionary has, made by opcode-as as DO from (DO), or by create as BEGIN from NOP: 0 if none. | P |
| `opcode-source` |  |  | P |
| `open-blocks` | `( a n -- )` | Open a file as the block file | P |
| `own-arg-insert` |  |  | P |
| `own-arg-remove` |  |  | P |
| `own-arg?` | `( i a n -- f )` |  | P |
| `own-at` | `( -- i )` |  | P |
| `own-base` | `( -- a n )` |  | P |
| `own-dir#` |  |  | P |
| `own-exe` | `( a n -- a n2 )` | without its .exe | P |
| `own-load?` | `( i -- f )` | the container goes in at the argument i | P |
| `own-lower` | `( c -- c )` |  | P |
| `own-lug` |  |  | P |
| `own-lug#` |  |  | P |
| `own-lug-check` | `( -- )` |  | P |
| `own-path!` | `( -- f )` | own-lug gets the folder and the name of the binary, with .lug | P |
| `own-plain?` | `( -- f )` |  | P |
| `own-same?` |  |  | P |
| `pa` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `park-code` | `( -- a )` |  | P |
| `park-forth` | `( -- a )` |  | P |
| `park-heap` | `( -- a )` |  | P |
| `parse-quote` | `( -- a n )` |  | P |
| `path-join` | `( a a# b b# -- a n )` |  | P |
| `pg-active?` | `( -- f )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-emit` | `( c -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-enabled` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-esc[` | `( -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-f` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-height` | `( -- rows )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-install` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-k` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-key` | `( -- c )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-key?` | `( -- f )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-limit` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-lines` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-key` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-key?` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-prompt` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-type` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-pause` | `( -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-prompt` | `( -- )` | the screen height, asked once per prompt | P |
| `pg-raw` | `( a n -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-scan` | `( a n -- k f )` | k characters up to and including the first newline, f: found | P |
| `pg-type` | `( a n -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-wait` | `( -- c )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pl` | `( a n -- )` | Prints the text a n on the next row of the outline in writhdeck. | P |
| `places` | `( -- n )` |  | P |
| `places-max` |  |  | P |
| `pm-start` |  |  | P |
| `pool` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-cnt` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-max` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-ptr` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-size` |  | Constant, 8192. | P |
| `pool-used` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool@` | `( p -- a n )` | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `postponed?` | `( a -- f )` | What postpone compiles for a word that is not immediate: the xt as a literal, then , | P |
| `prog-lug!` | `( a n -- )` | the container the program comes from, x.lug or x.lug/prog.fs, kept as a whole path: the libraries are looked for in its lib/ too (ports/posix/lib_path.fs, ports/windows/windows_sdl2.fs) | P |
| `r-copy` | `( -- a )` | Variable: set at the end of the boot, from then `r"`, `r\|` and `r~` copy their text as `s"` does. | P |
| `r-lit` | `( a n -- a n \| )` |  | P |
| `raw-included` | `( a n -- )` |  | P |
| `raw-ok` |  |  | P |
| `raw.s` |  |  | P |
| `rawf.s` |  |  | P |
| `rec-ctl` | `( a n -- xt rectype \| rectype-none )` |  | P |
| `RECTYPE-CTL` |  |  | P |
| `refill-file` | `( -- f )` | the next line of the file is the input: false at the end of the file | P |
| `refill-keys` |  |  | P |
| `remember-filename` | `( -- a n )` | Deferred word specifying the platform specific default snapshot filename. | P |
| `rep-digits` | `( k -- N )` | r rounded to k digits, as an integer; rep-e set right | P |
| `rep-e` |  |  | P |
| `rep-text` | `( a u a' n' -- )` |  | P |
| `restore-name` | `( a n -- )` | Restore a snapshot from a file. | P |
| `rethrow` | `( n -- )` | pass on what catch gave: the words noted by the first throw stay | P |
| `return-word` | `( x -- xt \| 0 )` | the word that x returns to; the return stack holds loop counters too | P |
| `rounds-to-10?` | `( r -- f )` |  | P |
| `run-lines` |  |  | P |
| `S>FLOAT?` |  |  | P |
| `S>NUMBER?` | `( a n -- n f \| 0 )` |  | P |
| `s\buf` |  |  | P |
| `s\c` | `( ch -- )` |  | P |
| `s\esc` | `( ch -- )` |  | P |
| `s\hex` | `( -- n )` |  | P |
| `s\len` |  |  | P |
| `s\next` | `( -- ch \| -1 )` |  | P |
| `s\parse` | `( "ccc<quote>" -- a n )` |  | P |
| `save-name` | `( a n -- )` | Save a snapshot if the current vocabulary to a file. | P |
| `saved-order` |  |  | P |
| `saving-base` |  |  | P |
| `say-builtin` | `( xt -- )` |  | P |
| `scope` |  |  | P |
| `scope-clear` |  |  | P |
| `scope-create` | `( a n -- )` |  | P |
| `scope-depth` |  |  | P |
| `scope-exit` |  |  | P |
| `script-included` | `( a n -- )` | Runs the file given on the command line: `included`, or `tic80-included` for a cartridge of TIC-80. | P |
| `see-all` |  |  | P |
| `see-cfunction` | `( xt -- f )` | The data of such a word: the address of the function, then call0 to call15. | P |
| `see-code` | `( a end -- )` |  | P |
| `see-does` | `( xt -- )` |  | P |
| `see-loop` |  |  | P |
| `see-one` | `( xt -- xt+1 )` |  | P |
| `see-primitive` | `( xt -- )` |  | P |
| `see-vocabulary` | `( voc )` |  | P |
| `see-xt` | `( xt -- )` |  | P |
| `see.` | `( xt -- )` |  | P |
| `setup-saving-base` |  |  | P |
| `sh-a` |  | True when a word of the list, from head up to stop, is named a n: a newer word hides it. | P |
| `sh-n` |  |  | P |
| `shadowed?` | `( a n stop head -- f )` |  | P |
| `sink` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `size-all` |  |  | P |
| `size-vocabulary` | `( voc )` |  | P |
| `sj` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `sk` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `skip-:}` | `( "... :}" -- )` |  | P |
| `SMUDGE` |  | Constant, 2. | P |
| `sofunc-code` |  |  | P |
| `sourcedirname` | `( -- a n )` |  | P |
| `sourcefilename` | `( -- a n )` |  | P |
| `sourcefilename!` | `( a n -- )` |  | P |
| `sourcefilename#` |  |  | P |
| `sourcefilename&` |  |  | P |
| `sp-limit` |  |  | P |
| `src-fid` |  |  | P |
| `src-ref` | `( -- a )` | Variable: set when a string literal points into the text being read (see `include-file`). | P |
| `starts../` | `( a n -- f )` |  | P |
| `starts./` | `( a n -- f )` |  | P |
| `sub-c` | `( ch -- )` |  | P |
| `sub-cap` |  |  | P |
| `sub-count` |  |  | P |
| `sub-dst` |  |  | P |
| `sub-len` |  |  | P |
| `sub-over` |  |  | P |
| `sub-pct` | `( a n -- a' n' )` | a is on a % | P |
| `sub-s` | `( a n -- )` |  | P |
| `subst-find` | `( a n -- node \| 0 )` |  | P |
| `subst-run` | `( a1 n1 a2 n2 -- a2 n3 n4 )` |  | P |
| `substitutions` |  |  | P |
| `text-lines` |  | Constant, 12. | P |
| `thrown` | `( -- a )` | Variable: the last value passed to `throw`, kept for the prompt. | P |
| `tib-setup` |  |  | P |
| `trace,` | `( x -- )` |  | P |
| `trace-max` |  | TRACE_MAX of faults.h | P |
| `u>f` | `( u -- r )` |  | P |
| `ud/base` | `( lo hi -- rem lo hi )` | divide by the current base | P |
| `ud>s` | `( lo hi -- a n )` | Converts an unsigned double to a string in the current base, in a buffer of 80 characters. | P |
| `up-char` | `( c -- c )` |  | P |
| `upc` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `use?!` |  |  | P |
| `value-bind` | `( xt-val xt )` |  | P |
| `vfs-abs` | `( a n -- a2 n2 )` |  | P |
| `vfs-abs-cwd` | `( a n -- a2 n2 )` | a relative path while the current folder is in a container: made whole | P |
| `vfs-absolute?` | `( a n -- f )` |  | P |
| `vfs-backslash` |  | separates too, and C: begins an absolute path ) | P |
| `vfs-bb` |  |  | P |
| `vfs-blk` |  |  | P |
| `vfs-bs-a` |  |  | P |
| `vfs-bs-b` |  |  | P |
| `vfs-bs-flip` |  |  | P |
| `vfs-bs-turn` | `( a n -- )` |  | P |
| `vfs-buf` | `( r -- a )` |  | P |
| `vfs-cap` | `( r -- a )` |  | P |
| `vfs-cd` | `( a n -- )` |  | P |
| `vfs-close` | `( r -- ior )` |  | P |
| `vfs-close-dir` | `( dh -- ior )` |  | P |
| `vfs-close-file` | `( fh -- ior )` |  | P |
| `vfs-closedir` | `( dh -- n )` |  | P |
| `vfs-closedir-virtual` | `( r -- )` |  | P |
| `vfs-cn` | `( r -- a )` |  | P |
| `vfs-comp-end` | `( -- j )` |  | P |
| `vfs-component` | `( a n -- )` |  | P |
| `vfs-copy-fids` | `( from to -- ior )` |  | P |
| `vfs-create` | `( c cn e en -- fh ior )` |  | P |
| `vfs-create-file` | `( a n fam -- fh ior )` |  | P |
| `vfs-cwd` |  | the current folder inside a container (cd name.lug): a relative path is then made whole before it is used | P |
| `vfs-cwd#` |  |  | P |
| `vfs-data` |  | Folders of a container where a file only read is looked for when the disk has none of that relative name: the main.fs that lug-turnkey writes names them (two at most), so that the data of a program packed with it is found. None, the usual case: nothing is looked for. Writes go to the disk as before. | P |
| `vfs-data#` |  |  | P |
| `vfs-data-at` | `( i -- a )` |  | P |
| `vfs-data-in` |  |  | P |
| `vfs-data-n` |  |  | P |
| `vfs-data-set` |  |  | P |
| `vfs-del` |  |  | P |
| `vfs-delete-file` | `( a n -- ior )` |  | P |
| `vfs-dir-slash` |  |  | P |
| `vfs-dir?` | `( dh -- f )` |  | P |
| `vfs-dirs` |  | folders: open-dir on name.lug or name.lug/folder lists the entries one level down (and . and ..) cells of a folder handle: 0 next, 1 the names (one per line), 2 their size, 3 the place of the next one, 4 the last one was a folder | P |
| `vfs-dn` |  |  | P |
| `vfs-drive?` | `( a n -- f )` | C: alone, on Windows | P |
| `vfs-en` | `( r -- a )` |  | P |
| `vfs-ext?` | `( a -- f )` | the four characters at a are .lug or .zip, in any case | P |
| `vfs-f` |  |  | P |
| `vfs-file-position` | `( fh -- ud ior )` |  | P |
| `vfs-file-size` | `( fh -- ud ior )` |  | P |
| `vfs-fill` | `( r -- )` |  | P |
| `vfs-flags` | `( r -- a )` |  | P |
| `vfs-flip` |  |  | P |
| `vfs-flush` | `( r -- ior )` |  | P |
| `vfs-flush-file` | `( fh -- ior )` |  | P |
| `vfs-get` |  |  | P |
| `vfs-grow` | `( want r -- )` | the buffer gets want bytes | P |
| `vfs-has\` | `( a n -- f )` |  | P |
| `vfs-head` |  | an open file: a record, which is its handle cells: 0 next, 1 buffer, 2 size, 3 capacity, 4 position, 5 flags (1 may write, 2 changed), 6 names, 7 length of the container name, 8 of the entry name | P |
| `vfs-here` | `( -- a n )` | the current folder of the system | P |
| `vfs-i` |  |  | P |
| `vfs-in?` | `( a n -- f )` |  | P |
| `vfs-j` |  |  | P |
| `vfs-jn` |  |  | P |
| `vfs-join` | `( a n b bn -- a2 n2 )` | the path a n under the folder b bn, whole and normal | P |
| `vfs-keep` | `( a n -- a2 n2 )` | a copy that two calls in a row do not overwrite | P |
| `vfs-last-dir?` | `( dh -- f )` | the last name read-dir gave is a folder | P |
| `vfs-list` |  |  | P |
| `vfs-lug?` | `( a n -- f )` |  | P |
| `vfs-mkdir` | `( a n -- )` |  | P |
| `vfs-names` | `( r -- a )` |  | P |
| `vfs-new` | `( buf size cap flags c cn e en -- r )` |  | P |
| `vfs-newdir` | `( a n -- dh )` | the names a n | P |
| `vfs-no-del` | `( e en c cn -- f )` |  | P |
| `vfs-no-get` | `( c cn e en -- a n f )` |  | P |
| `vfs-no-list` | `( c cn d dn -- a n f )` |  | P |
| `vfs-no-private` | `( a n -- )` |  | P |
| `vfs-no-put` | `( d dn e en c cn -- )` |  | P |
| `vfs-normalize` | `( a n -- a2 n2 )` | an absolute path without . .. and doubled slashes, in vfs-out | P |
| `vfs-old` |  |  | P |
| `vfs-open` | `( c cn e en fam -- fh ior )` |  | P |
| `vfs-open-dir` | `( a n -- dh ior )` |  | P |
| `vfs-open-file` | `( a n fam -- fh ior )` | the files of the system, taken before they are redefined below (the code that comes later binds to the new ones) | P |
| `vfs-opendir` | `( c cn d dn -- dh ior )` |  | P |
| `vfs-out` |  |  | P |
| `vfs-out#` |  |  | P |
| `vfs-path?` | `( a n -- f )` |  | P |
| `vfs-pop` | `( -- )` | the last component of vfs-out goes, with its slash; a drive stays | P |
| `vfs-pos` | `( r -- a )` |  | P |
| `vfs-private` |  |  | P |
| `vfs-prog` |  |  | P |
| `vfs-prog#` |  |  | P |
| `vfs-prog$` | `( -- a n )` |  | P |
| `vfs-push` | `( a n -- )` | a component, after a slash, at the end of vfs-out | P |
| `vfs-put` |  |  | P |
| `vfs-put-rec` | `( r -- )` |  | P |
| `vfs-pwd` | `( -- )` |  | P |
| `vfs-read` | `( a n r -- n ior )` |  | P |
| `vfs-read-dir` | `( dh -- a n )` |  | P |
| `vfs-read-file` | `( a n fh -- n ior )` |  | P |
| `vfs-readdir` | `( dh -- ent )` |  | P |
| `vfs-readdir-virtual` | `( r -- a n )` |  | P |
| `vfs-rec` | `( fh -- r\|0 )` |  | P |
| `vfs-rename` | `( a n b m -- ior )` | copy, then delete the old one: the two paths may be in other places; made after the new words, which it calls | P |
| `vfs-rename-file` | `( a n b m -- ior )` |  | P |
| `vfs-reposition-file` | `( ud fh -- ior )` |  | P |
| `vfs-resize-file` | `( ud fh -- ior )` |  | P |
| `vfs-room` | `( n r -- )` |  | P |
| `vfs-sep?` | `( c -- f )` |  | P |
| `vfs-set-size` | `( n r -- )` |  | P |
| `vfs-size` | `( r -- a )` |  | P |
| `vfs-sl` |  |  | P |
| `vfs-slash` | `( a n -- a2 n2 )` | the folder entry of a zip ends with a slash | P |
| `vfs-slashes` | `( a n -- a2 n2 )` | Windows: the entries of a zip are named with /. A copy, only when needed | P |
| `vfs-split` | `( a n -- c cn e en true \| false )` | the container and the entry of a path, as name.lug/entry | P |
| `vfs-src` |  |  | P |
| `vfs-sys-chdir` | `( a n -- )` |  | P |
| `vfs-sys-mkdir` | `( a n -- )` |  | P |
| `vfs-t` |  |  | P |
| `vfs-tmp-a` |  |  | P |
| `vfs-tmp-b` |  |  | P |
| `vfs-try-data` | `( a n fam -- fh ior )` |  | P |
| `vfs-try-in` | `( a n fam i -- fh ior )` |  | P |
| `vfs-unlink` | `( r -- )` |  | P |
| `vfs-unlink-dir` | `( r -- )` |  | P |
| `vfs-write` | `( a n r -- ior )` |  | P |
| `vfs-write-file` | `( a n fh -- ior )` |  | P |
| `vfs?` | `( fh -- f )` |  | P |
| `vins.` | `( fork -- )` | the builtins of the fork, but those that a word of the list hides | P |
| `voc-size` | `( xt -- n )` | the words of this vocabulary, not those of the one it chains to | P |
| `voc-stack-end` | `( -- a )` |  | P |
| `voc.` | `( voc -- )` |  | P |
| `voc?` | `( xt -- f )` |  | P |
| `voclist` |  |  | P |
| `voclist-from` | `( voc -- )` |  | P |
| `vocs.` | `( voc -- )` |  | P |
| `wa-add` | `( wid -- )` | once, the first place wins | P |
| `wa-collect` | `( -- )` |  | P |
| `wa-list` | `( wid -- )` |  | P |
| `wa-n` |  |  | P |
| `wa-vocs` |  | words-all: the vocabularies where forth looks, the search order first, then the layers on | P |
| `wascr` |  |  | P |
| `wbuf` | `( -- a )` | Buffer of 256 characters used by `compare` and `search`. | P |
| `wh-bit` | `( wid -- bit \| 0 )` |  | P |
| `wh-in?` | `( a n wid -- f )` | the vocabulary holds this name | P |
| `wh-prim?` | `( a n v -- f )` | a primitive of C of the vocabulary number v | P |
| `wh-say` | `( wid -- )` |  | P |
| `which-of` | `( a n count -- count )` |  | P |
| `wlen` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `words-fork` |  |  | P |
| `words-head` |  |  | P |
| `wsv` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `xt-find&` | `( xt -- xt& )` |  | P |
| `xt-hide` | `( xt -- )` |  | P |
| `xt-transfer` | `( xt -- )` |  | P |
| `YIELD` |  | Primitive defined in C. | P |
| `zl-add` |  |  | P |
| `zl-buf` |  |  | P |
| `zl-c` |  |  | P |
| `zl-child` | `( ra rl -- )` | the first part of what follows the folder name | P |
| `zl-eol` | `( a -- n )` |  | P |
| `zl-found` |  |  | P |
| `zl-hash` | `( a n -- h )` |  | P |
| `zl-line?` | `( a n o -- f )` | the line at o of the buffer is the name a n | P |
| `zl-mask` |  |  | P |
| `zl-n` |  |  | P |
| `zl-nm` |  |  | P |
| `zl-p` |  |  | P |
| `zl-pbuf` |  |  | P |
| `zl-pre` |  | the names of a folder: one level down, each once, a line each; . and .. first | P |
| `zl-rec` | `( rec -- )` |  | P |
| `zl-tab` |  | for each name, its place in the buffer + 1 | P |
| `zl-table` | `( names -- )` | room for twice as many | P |
| `zp-base` |  |  | P |
| `zp-cd` |  |  | P |
| `zp-cd#` |  |  | P |
| `zp-clen` |  |  | P |
| `zp-close` | `( -- )` |  | P |
| `zp-data` | `( -- a n )` | the text of the entry (stored or deflated), 0 0 for another method | P |
| `zp-ent` |  |  | P |
| `zp-eocd` | `( -- i )` | where the end record sits in zp-tail, -1 when there is none | P |
| `zp-exact` |  | true: the entry must be named exactly lib-wanted (a project container), no folder before it allowed | P |
| `zp-fid` |  | ---- a zip: glued to lugforth (lugforth-full) or lugforth-lib.zip beside it | P |
| `zp-find` | `( -- f )` | the entry named lib-wanted: zp-ent holds it | P |
| `zp-get` | `( a n -- a2 n2 )` | the entry lib-wanted of the zip file a n, 0 0 when it is not there | P |
| `zp-k` |  |  | P |
| `zp-len` |  |  | P |
| `zp-lh` |  |  | P |
| `zp-load` | `( -- f )` | reads the central directory of the open file; true when it is a zip | P |
| `zp-meth` |  |  | P |
| `zp-name?` | `( e -- f )` | the entry is lib-wanted, with or without a folder before it (lib/x.fs) | P |
| `zp-off` |  |  | P |
| `zp-open` | `( a n -- f )` |  | P |
| `zp-read` | `( a n -- )` |  | P |
| `zp-same?` | `( e -- f )` | the entry is named exactly lib-wanted | P |
| `zp-seek` | `( n -- )` |  | P |
| `zp-size` |  |  | P |
| `zp-tail` |  |  | P |
| `zp-u16` | `( a -- n )` |  | P |
| `zp-u32` | `( a -- n )` |  | P |
| `zplace` | `( a n -- )` |  | P |
| `zw-bak` |  | The archive is rewritten where it is (its permissions and links stay). Its old bytes are first kept beside it, in name.saving, which is removed once the new file is written. The copy is made as name.saving~ and renamed when complete, so that a name.saving is always the whole archive. One already there is what a write that was cut left: it is never written over. | P |
| `zw-bak#` |  |  | P |
| `zw-bak$` | `( -- a n )` |  | P |
| `zw-buf` |  |  | P |
| `zw-c` |  |  | P |
| `zw-cdn` |  |  | P |
| `zw-chunk` |  |  | P |
| `zw-clean` | `( -- )` |  | P |
| `zw-compact` | `( -- )` | the new file begins with what lay before the zip, then the entries kept one after the other: no dead space | P |
| `zw-copy` | `( -- )` |  | P |
| `zw-copy-cd` | `( -- )` | the records of the old directory but the one of the new name | P |
| `zw-copy-entry` | `( rec -- )` | the local header, the name and the data of an entry kept, to the new file; its place in the directory follows | P |
| `zw-crc` |  |  | P |
| `zw-crc32` | `( a n -- crc )` | the CRC-32 of a zip, bit by bit | P |
| `zw-d` |  | lug-put writes a file into a container: the new entry goes where the central directory was (stored, not deflated), the directory is written again after it, the old entry of that name (if any) just drops out of the directory, its bytes stay as dead space. A container that is not there is made. | P |
| `zw-del` |  | true: no new entry, the directory is only written again without one | P |
| `zw-e` |  |  | P |
| `zw-empty` | `( a n -- )` | a zip with no entry | P |
| `zw-eocd` |  |  | P |
| `zw-h` |  |  | P |
| `zw-img` |  |  | P |
| `zw-ip` |  |  | P |
| `zw-keep` | `( -- )` |  | P |
| `zw-local` | `( -- )` | the local header, the name and the data, in zw-out | P |
| `zw-n` |  |  | P |
| `zw-old` |  |  | P |
| `zw-out` |  |  | P |
| `zw-outn` | `( -- n )` |  | P |
| `zw-over` | `( -- )` |  | P |
| `zw-part$` | `( -- a n )` |  | P |
| `zw-plain?` | `( rec -- f )` | not encrypted, not zip64: what a new directory can keep | P |
| `zw-pos` |  |  | P |
| `zw-pour` | `( in out -- )` | all of in, read from the disk: the bytes in memory have been patched | P |
| `zw-r` |  |  | P |
| `zw-rec-len` | `( rec -- n )` |  | P |
| `zw-record` | `( -- )` | the directory record of the new entry, after the old ones | P |
| `zw-slurp` | `( -- )` | the whole old file, in memory | P |
| `zw-t` |  |  | P |
| `zw-u16!` | `( n a -- )` |  | P |
| `zw-u32!` | `( n a -- )` |  | P |
| `zw-unstream` | `( -- )` | an entry written as a stream has its crc and sizes after the data, which is | P |
| `zw-writable?` | `( -- f )` | the open zip can be written again without losing anything of its entries | P |
| `zw-write` | `( -- )` | the new file: the kept entries, the new one, the directory, the end record | P |
| `{:uninit` | `( "names" -- )` |  | P |
| `}?` | `( a n -- )` |  | P |

## Le vocabulaire `posix` (Linux)

System calls and constants of Linux and macOS, reached with `sysfunc`. `also posix` puts them in the search order.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `'dlopen` |  |  | P |
| `.d_name` | `( a -- z )` |  | P |
| `.d_type` | `( a -- n )` |  | P |
| `0777` |  |  | P |
| `0<ior` | `( n -- ior )` |  | P |
| `0=ior` | `( n -- ior )` |  | P |
| `calls` |  |  | P |
| `chdir` |  | C function `chdir`, 1 argument. | P |
| `CLOCK_BOOTTIME` |  | Constant, 7. | P |
| `CLOCK_BOOTTIME_ALARM` |  | Constant, 9. | P |
| `clock_gettime` |  | C function `clock_gettime`, 2 arguments. | P |
| `CLOCK_MONOTONIC` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_MONOTONIC_COARSE` |  | Constant, 6. | P |
| `CLOCK_MONOTONIC_RAW` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_PROCESS_CPUTIME_ID` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_REALTIME` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_REALTIME_ALARM` |  | Constant, 8. | P |
| `CLOCK_REALTIME_COARSE` |  | Constant, 5. | P |
| `CLOCK_THREAD_CPUTIME_ID` |  | Constant of the system, as the C compiler gives it. | P |
| `close` |  | C function `close`, 1 argument. | P |
| `closedir` | `( dh -- n )` | C function `closedir`, 1 argument. | P |
| `creat` |  | C function `creat`, 2 arguments. | P |
| `d0<ior` | `( n -- n ior )` |  | P |
| `d0=ior` | `( n -- n ior )` |  | P |
| `dlopen` | `( z n -- a )` |  | P |
| `dup2` |  | C function `dup2`, 2 arguments. | P |
| `EAGAIN` |  | Constant of the system, as the C compiler gives it. | P |
| `EPIPE` |  | Constant of the system, as the C compiler gives it. | P |
| `errno` | `( -- err )` | -- ESP32 only as of v7.0.7.2 | P |
| `execvp` |  | C function `execvp`, 2 arguments. | P |
| `F_SETFL` |  | Constant of the system, as the C compiler gives it. | P |
| `fcntl` |  | C function `fcntl`, 3 arguments. | P |
| `FNDELAY` |  | Constant of the system, as the C compiler gives it. | P |
| `fork` |  | C function `fork`, 0 arguments. | P |
| `fsync` |  | C function `fsync`, 1 argument. | P |
| `ftruncate` |  | C function `ftruncate`, 2 arguments. | P |
| `getcwd` |  | C function `getcwd`, 2 arguments. | P |
| `host:` | `( "name" -- n )` | The value of that constant or structure offset in the C headers of this system; throws if the table does not have it. | P |
| `inode64` | `( z64 z -- z )` | macOS on Intel keeps an old readdir under the plain name, whose dirent is not the one the C compiler describes, d_name and d_type of host.h: its $INODE64 functions agree with it. Apple silicon, Linux and Haiku have only the plain name. | P |
| `isatty` |  | C function `isatty`, 1 argument. | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | the file name of a shared library on this system | P |
| `lib-try` | `( file-a file-n prefix-a prefix-n -- z or 0 )` | the name made at here, when that library opens | P |
| `library-missing` | `( z -- )` | says which library, instead of a silent "Error including" | P |
| `lseek` |  | C function `lseek`, 3 arguments. | P |
| `mac-lib` | `( a n -- z )` | a library of macOS: in the system, else in the Homebrew or MacPorts folders | P |
| `malloc` | `( n -- a \| 0 )` | System malloc | P |
| `MAP_ANONYMOUS` |  | Constant of the system, as the C compiler gives it. | P |
| `MAP_FIXED` |  | Constant of the system, as the C compiler gives it. | P |
| `MAP_PRIVATE` |  | Constant, $2. | P |
| `mmap` |  | C function `mmap`, 6 arguments. | P |
| `mprotect` |  | C function `mprotect`, 3 arguments. | P |
| `munmap` |  | C function `munmap`, 2 arguments. | P |
| `O_APPEND` |  | Constant of the system, as the C compiler gives it. | P |
| `O_CREAT` |  | Constant of the system, as the C compiler gives it. | P |
| `O_EXCL` |  | Constant of the system, as the C compiler gives it. | P |
| `O_NONBLOCK` |  | Constant of the system, as the C compiler gives it. | P |
| `O_RDONLY` |  | Constant, 0. | P |
| `O_RDWR` |  | Constant, 2. | P |
| `O_TRUNC` |  | Constant of the system, as the C compiler gives it. | P |
| `O_WRONLY` |  | Constant, 1. | P |
| `on-haiku?` | `( -- f )` | True when Lugforth runs on Haiku, for its differences of behaviour. | P |
| `on-mac?` | `( -- f )` | True when Lugforth runs on macOS: the library names and some behaviours follow it. | P |
| `open` |  | C function `open`, 3 arguments. | P |
| `opendir` |  |  | P |
| `pipe` |  | C function `pipe`, 1 argument. | P |
| `PROT_EXEC` |  | Constant, 4. | P |
| `PROT_NONE` |  | Constant, 0. | P |
| `PROT_READ` |  | Constant, 1. | P |
| `PROT_WRITE` |  | Constant, 2. | P |
| `read` |  | C function `read`, 3 arguments. | P |
| `readdir` | `( dh -- ent )` |  | P |
| `realloc` | `( a n -- a \| 0 )` | System realloc | P |
| `rename` |  | C function `rename`, 2 arguments. | P |
| `RTLD_LAZY` |  | Constant, 1. | P |
| `RTLD_NOW` |  | Constant, 2. | P |
| `sdl2-image-lib` | `( -- z )` | the file name of libSDL2_image on this system | P |
| `sdl2-lib` | `( -- z )` | the file name of libSDL2 on this system | P |
| `sdl2-mixer-lib` | `( -- z )` | the file name of libSDL2_mixer on this system | P |
| `sdl2-ttf-lib` | `( -- z )` | the file name of libSDL2_ttf on this system | P |
| `SEEK_CUR` |  | Constant, 1. | P |
| `SEEK_END` |  | Constant, 2. | P |
| `SEEK_SET` |  | Constant, 0. | P |
| `shared-library` | `( z "name" -- )` |  | P |
| `SIG_DFL` |  | Constant, 0. | P |
| `SIG_IGN` |  | Constant, 1. | P |
| `SIGBUS` |  | Constant of the system, as the C compiler gives it. | P |
| `SIGHUP` |  | Constant, 1. | P |
| `SIGINT` |  | Constant, 2. | P |
| `SIGKILL` |  | Constant, 9. | P |
| `sign-extend` | `( n -- n )` |  | P |
| `signal` |  | C function `signal`, 2 arguments. | P |
| `SIGPIPE` |  | Constant of the system, as the C compiler gives it. | P |
| `sofunc` | `( z n a "name" -- )` |  | P |
| `stderr` |  | Constant, 2. | P |
| `stdin` |  | Constant, 0. | P |
| `stdin-end` | `( -- n )` | The end of an input that is not a terminal: a newline the first time, then `bye`. | P |
| `stdin-ended` | `( -- a )` | Variable: the end of the input that is not a terminal was met once (see `stdin-end`). | P |
| `stdin-key` | `( -- n )` |  | P |
| `stdout` |  | Constant, 1. | P |
| `stdout-write` | `( a n -- )` |  | P |
| `strerror` |  | C function `strerror`, 1 argument. | P |
| `sysconst` | `( "name" -- )` | Defines a constant of that name with the value of the C headers of this system. | P |
| `sysexit` |  | C function `exit`, 1 argument. | P |
| `sysfree` | `( a -- )` | System free | P |
| `sysfunc` | `( z n "name" -- )` |  | P |
| `timespec` | `( "name" )` |  | P |
| `unlink` |  | C function `unlink`, 1 argument. | P |
| `usleep` | `( us -- n )` | C function `usleep`, 1 argument. | P |
| `wait` |  | C function `wait`, 1 argument. | P |
| `waitpid` |  | C function `waitpid`, 3 arguments. | P |
| `write` |  | C function `write`, 3 arguments. | P |

## Le vocabulaire `structures` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `!field` | `( n "name" -- )` |  | P |
| `@field` | `( "name" -- n )` |  | P |
| `align-by` | `( a n -- a )` |  | P |
| `field` | `( n "name" )` | Defines a field of n bytes in the structure being built (see `struct`): `name` adds the offset of the field to an address. | P |
| `field-op` | `( n "name" -- )` |  | P |
| `i16` |  |  | P |
| `i32` |  |  | P |
| `i64` |  |  | P |
| `i8` |  |  | P |
| `last-align` |  |  | P |
| `last-struct` |  |  | P |
| `last-typer` |  |  | P |
| `long` |  |  | P |
| `max!` | `( n a -- )` |  | P |
| `ptr` |  |  | P |
| `sc@` | `( a -- c )` |  | P |
| `struct` | `( "name" )` |  | P |
| `struct-align` | `( n -- )` |  | P |
| `typer` | `( xt@ xt! sz "name" -- )` |  | P |
| `u16` |  |  | P |
| `u32` |  |  | P |
| `u8` |  |  | P |

## Le vocabulaire `streams` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `>offset` | `( n st -- a )` |  | P |
| `>read` |  |  | P |
| `>stream` | `( a n st -- )` |  | P |
| `>write` | `( st -- wr )` |  | P |
| `ch>stream` | `( ch st -- )` |  | P |
| `empty?` | `( st -- f )` |  | P |
| `full?` | `( st -- f )` |  | P |
| `stream` | `( n "name" )` |  | P |
| `stream#` | `( sz -- n )` |  | P |
| `stream>` | `( a n st -- )` |  | P |
| `stream>ch` | `( st -- ch )` |  | P |
| `wait-read` | `( st -- )` |  | P |
| `wait-write` | `( st -- )` |  | P |

## Le vocabulaire `tasks` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `.tasks` | `( -- )` | List running tasks. | P |
| `main-task` |  |  | P |
| `task-list` |  |  | P |

## Le vocabulaire `ansi` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bel` |  |  | P |
| `clear-to-eol` |  |  | P |
| `esc` |  |  | P |
| `hide` |  |  | P |
| `scroll-down` |  |  | P |
| `scroll-up` |  |  | P |
| `show` | `( fb key vars -- )` | the screen offset of $3ff9 scrolls it round | P |
| `terminal-restore` |  |  | P |
| `terminal-save` |  |  | P |

## Le vocabulaire `editor` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `a` | `( n "text" -- )` | Add (insert) a line in the current block | P |
| `d` | `( n -- )` | Delete a line in the current block | P |
| `e` | `( n -- )` | Clear a line in the current block | P |
| `l` | `( -- )` | List the current block | P |
| `n` | `( -- )` | Move to the next block | P |
| `p` | `( -- )` | Move to the previous block | P |
| `r` | `( n "text" -- )` | Replace a line in the current block | P |
| `wipe` | `( -- )` | Blank out the current block | P |

## Le vocabulaire `sockets` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `->addr!` | `( n a -- )` | set big-endian address in sockaddr | P |
| `->addr@` | `( a -- n )` | get big-endian address from sockaddr | P |
| `->h_addr` | `( hostent -- n )` |  | P |
| `->port!` | `( n a -- )` | set port in sockaddr | P |
| `->port@` | `( a -- n )` | get port from sockaddr | P |
| `AF_INET` |  | Constant of the system, as the C compiler gives it. | P |
| `bind` | `( sock addr addrlen -- 0/err )` | C function `bind`, 3 arguments. | P |
| `bs,` | `( n -- )` |  | P |
| `connect` | `( sock addr addrlen -- 0/err )` | C function `connect`, 3 arguments. | P |
| `gethostbyname` | `( hostnamez -- hostent/0 )` | C function `gethostbyname`, 1 argument. | P |
| `ip#` | `( n -- n )` |  | P |
| `ip.` | `( n -- )` | Print address as x.y.z.w IP address. | P |
| `l,` | `( n -- )` |  | P |
| `listen` | `( sock connections -- 0/err )` | C function `listen`, 2 arguments. | P |
| `poll` | `( pollfds n timeout -- fd/err )` | C function `poll`, 3 arguments. | P |
| `recv` | `( sock a n flags -- n/err )` | C function `recv`, 4 arguments. | P |
| `recvfrom` | `( sock a n flags addr addrlen -- n/err )` | C function `recvfrom`, 6 arguments. | P |
| `recvmsg` | `( sock msg flags -- n/err )` | C function `recvmsg`, 3 arguments. | P |
| `s,` | `( n -- )` |  | P |
| `send` | `( sock a n flags -- n/err )` | C function `send`, 4 arguments. | P |
| `sendmsg` | `( sock msg flags -- n/err )` | C function `sendmsg`, 3 arguments. | P |
| `sendto` | `( sock a n flags addr addrlen -- n/err )` | C function `sendto`, 6 arguments. | P |
| `setsockopt` | `( sock level optname optval optlen -- 0/err )` | C function `setsockopt`, 5 arguments. | P |
| `sizeof(sockaddr_in)` |  | Constant of the system, as the C compiler gives it. | P |
| `SO_REUSEADDR` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_DGRAM` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_RAW` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_STREAM` |  | Constant of the system, as the C compiler gives it. | P |
| `sockaccept` | `( sock addr addrlen -- sock/err )` | -- varies from bsd socks | P |
| `sockaddr` | `( "name" -- )` | creates a sockaddr structure | P |
| `socket` | `( domain type protocol -- sock/err )` | C function `socket`, 3 arguments. | P |
| `SOL_SOCKET` |  | Constant of the system, as the C compiler gives it. | P |

## Le vocabulaire `x11` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bool` |  |  | P |
| `Button1MotionMask` |  |  | P |
| `Button2MotionMask` |  |  | P |
| `Button3MotionMask` |  |  | P |
| `Button4MotionMask` |  |  | P |
| `Button5MotionMask` |  |  | P |
| `ButtonMotionMask` |  |  | P |
| `ButtonPress` |  |  | P |
| `ButtonPressMask` |  |  | P |
| `ButtonRelease` |  |  | P |
| `ButtonReleaseMask` |  |  | P |
| `CirculateNotify` |  |  | P |
| `CirculateRequest` |  |  | P |
| `ClientMessage` |  |  | P |
| `ColormapChangeMask` |  |  | P |
| `ColormapNotify` |  |  | P |
| `ConfigureNotify` |  |  | P |
| `ConfigureRequest` |  |  | P |
| `CreateNotify` |  |  | P |
| `DestroyNotify` |  |  | P |
| `EnterNotify` |  |  | P |
| `EnterWindowMask` |  |  | P |
| `Expose` |  |  | P |
| `ExposureMask` |  |  | P |
| `FocusChangeMask` |  |  | P |
| `FocusIn` |  |  | P |
| `FocusOut` |  |  | P |
| `GenericEvent` |  |  | P |
| `GraphicsExpose` |  |  | P |
| `GravityNotify` |  |  | P |
| `KeymapNotify` |  |  | P |
| `KeymapStateMask` |  |  | P |
| `KeyPress` |  |  | P |
| `KeyPressMask` |  |  | P |
| `KeyRelease` |  |  | P |
| `KeyReleaseMask` |  |  | P |
| `LeaveNotify` |  |  | P |
| `LeaveWindowMask` |  |  | P |
| `MapNotify` |  |  | P |
| `MappingNotify` |  |  | P |
| `MapRequest` |  |  | P |
| `MotionNotify` |  |  | P |
| `NoEventMask` |  | Constant, 0. | P |
| `NoExpose` |  |  | P |
| `NULL` |  | Constant, 0. | P |
| `OwnerGrabButtonMask` |  |  | P |
| `PointerMotionHintMask` |  |  | P |
| `PointerMotionMask` |  |  | P |
| `PropertyChangeMask` |  |  | P |
| `PropertyNotify` |  |  | P |
| `ReparentNotify` |  |  | P |
| `ResizeRedirectMask` |  |  | P |
| `ResizeRequest` |  |  | P |
| `SelectionClear` |  |  | P |
| `SelectionNotify` |  |  | P |
| `SelectionRequest` |  |  | P |
| `StructureNotifyMask` |  |  | P |
| `SubstructureNotifyMask` |  |  | P |
| `SubstructureRedirectMask` |  |  | P |
| `time` | `( -- ms )` |  | P |
| `UnmapNotify` |  |  | P |
| `VisibilityChangeMask` |  |  | P |
| `VisibilityNotify` |  |  | P |
| `win` |  |  | P |
| `xany` |  |  | P |
| `XBlackPixel` |  |  | P |
| `xbutton` |  |  | P |
| `XCheckMaskEvent` |  |  | P |
| `xconfigure` |  |  | P |
| `XCreateGC` |  |  | P |
| `XCreateImage` |  |  | P |
| `XCreateSimpleWindow` |  |  | P |
| `XDefaultColormap` |  |  | P |
| `XDefaultDepth` |  |  | P |
| `XDefaultScreen` |  |  | P |
| `XDefaultVisual` |  |  | P |
| `XDestroyImage` |  |  | P |
| `XDisplayOfScreen` |  |  | P |
| `XDrawString` |  |  | P |
| `xevent#` |  |  | P |
| `xevent-size` |  |  | P |
| `xexposure` |  |  | P |
| `XFillRectangle` |  |  | P |
| `XFlush` |  |  | P |
| `xkey` |  |  | P |
| `xlib` |  |  | P |
| `XLookupString` |  |  | P |
| `XMapWindow` |  |  | P |
| `xmask` |  |  | P |
| `xmotion` |  |  | P |
| `XNextEvent` |  |  | P |
| `XOpenDisplay` |  |  | P |
| `XPutImage` |  |  | P |
| `XRootWindow` |  |  | P |
| `XScreenOfDisplay` |  |  | P |
| `XSelectInput` |  |  | P |
| `XSetBackground` |  |  | P |
| `XSetForeground` |  |  | P |
| `XWhitePixel` |  |  | P |
| `XYBitmap` |  | Constant, 0. | P |
| `XYPixmap` |  | Constant, 1. | P |
| `ZPixmap` |  | Constant, 2. | P |

## Le vocabulaire `graphics` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `box` | `( x y w h -- )` | Fills a rectangle. At the web prompt it opens the drawing area first. | P |
| `color` | `( $rrggbb -- )` | Sets the drawing color: `red color`, `$ff8000 color`. | P |
| `event` |  |  | P |
| `EXPOSED` |  | Constant, 2. | P |
| `FINISHED` |  | Constant, 7. | P |
| `g{` |  |  | P |
| `heart` |  |  | P |
| `height` |  |  | P |
| `IDLE` |  | Constant, 0. | P |
| `last-char` |  |  | P |
| `last-key` |  |  | P |
| `LEFT-BUTTON` |  | Constant, 255. | P |
| `MIDDLE-BUTTON` |  | Constant, 254. | P |
| `MOTION` |  | Constant, 3. | P |
| `mouse-x` |  |  | P |
| `mouse-y` |  |  | P |
| `pixel` | `( w h -- a )` |  | P |
| `PRESSED` |  | Constant, 4. | P |
| `pressed?` | `( k -- f )` |  | P |
| `RELEASED` |  | Constant, 5. | P |
| `RESIZED` |  | Constant, 1. | P |
| `RIGHT-BUTTON` |  | Constant, 253. | P |
| `scale` | `( nx dx ny dy -- )` | JavaScript function of the web page. | P |
| `screen>g` | `( x y -- x' y' )` |  | P |
| `translate` | `( x y -- )` | JavaScript function of the web page. | P |
| `TYPED` |  | Constant, 6. | P |
| `vertical-flip` |  |  | P |
| `viewport` |  |  | P |
| `width` |  |  | P |
| `window` | `( w h -- )` | a window on X11: graphics -1 -1 window | P |
| `}g` |  |  | P |

## Le vocabulaire `httpd` (Linux)

A small HTTP server, in `lib/httpd.fs`: `lib-needs httpd.fs` reads it, then `httpd` (or `also httpd`) loads its words. Example: `examples/system/httpd_sample.fs`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bad-response` | `( -- )` | Response with HTTP 400 Bad request. | P |
| `body` | `( -- a n )` | Rquest body. | P |
| `body-1st-read` |  |  | P |
| `body-chunk` |  |  | P |
| `body-chunk-size` |  | Constant, 256. | P |
| `body-read` |  |  | P |
| `chunk` |  |  | P |
| `chunk-filled` |  |  | P |
| `chunk-size` |  | Constant, 2048. | P |
| `client` |  |  | P |
| `client-cr` |  |  | P |
| `client-emit` | `( ch -- )` |  | P |
| `client-len` |  |  | P |
| `client-read` | `( -- n )` |  | P |
| `client-type` | `( a n -- )` |  | P |
| `clientfd` |  |  | P |
| `completed?` | `( -- f )` |  | P |
| `content-length` | `( -- n )` |  | P |
| `crnl=` | `( n -- f )` |  | P |
| `eat` | `( n ch -- n a n )` |  | P |
| `end<` | `( n -- f )` |  | P |
| `goal` |  |  | P |
| `goal#` |  |  | P |
| `handleClient` | `( -- )` | Get next request. | P |
| `hasHeader` | `( a n -- f )` |  | P |
| `header` | `( a n -- a n )` | Contents of header (or empty string). | P |
| `httpd-port` |  |  | P |
| `in@<>` | `( n ch -- f )` |  | P |
| `max-connections` |  | Constant, 1. | P |
| `method` | `( -- a n )` | Request method, e.g. GET | P |
| `notfound-response` | `( -- )` | Response with HTTP 404 Not found. | P |
| `ok-response` | `( mime mime# )` | Response with a HTTP 200. | P |
| `path` | `( -- a n )` | Request path, e.g. /foo | P |
| `read-headers` |  |  | P |
| `response` | `( mime mime# result result# status -- )` | Respond with a particular mime type result and status. | P |
| `send` | `( a n -- )` | C function `send`, 4 arguments. | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `skipover` | `( n ch -- n )` |  | P |
| `skipto` | `( n ch -- n )` |  | P |
| `sockfd` |  |  | P |
| `strcase=` | `( a n a n -- f )` |  | P |
| `upper` | `( ch -- ch )` |  | P |

## Le vocabulaire `telnetd` (Linux)

A Telnet server, in `lib/telnetd.fs`: `lib-needs telnetd.fs`, then `telnetd`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `broker` |  |  | P |
| `broker-connection` |  |  | P |
| `client` |  |  | P |
| `client-len` |  |  | P |
| `clientfd` |  |  | P |
| `connection` | `( n -- )` |  | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `sockfd` |  |  | P |
| `telnet-emit` | `( ch -- )` |  | P |
| `telnet-key` | `( -- n )` |  | P |
| `telnet-port` |  |  | P |
| `telnet-type` | `( a n -- )` |  | P |
| `wait-for-connection` |  |  | P |

## Le vocabulaire `web-interface` (Linux)

A Forth prompt in a web page, served by httpd, in `lib/web_interface.fs`: `lib-needs httpd.fs lib-needs web_interface.fs`, then `web-interface`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `do-serve` |  |  | P |
| `handle-index` |  |  | P |
| `handle-input` |  |  | P |
| `handle1` |  |  | P |
| `index-html` |  |  | P |
| `index-html#` |  |  | P |
| `input-stream` |  |  | P |
| `out-size` |  | Constant, 2000. | P |
| `out-string` |  |  | P |
| `output-stream` |  |  | P |
| `serve-key` | `( -- n )` |  | P |
| `serve-type` | `( a n -- )` |  | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `webserver` |  |  | P |
| `webserver-task` |  |  | P |

## Le vocabulaire `termios` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `.c_cc[]` |  |  | P |
| `.c_lflag` |  |  | P |
| `_ECHO` |  | Constant of the system, as the C compiler gives it. | P |
| `delay-mode` |  |  | P |
| `form-hook` | `( -- xt\|0 )` | Value: 0, or the xt of a word giving the size ( h w ) of a console that is not the tty (the console window sets it), used by `form`. | P |
| `ICANON` |  | Constant of the system, as the C compiler gives it. | P |
| `ioctl` |  | C function `ioctl`, 3 arguments. | P |
| `new-termios` |  |  | P |
| `nodelay-mode` |  |  | P |
| `normal-mode` |  |  | P |
| `old-termios` |  |  | P |
| `pending` |  |  | P |
| `raw-mode` |  |  | P |
| `sizeof(termios)` |  | Constant of the system, as the C compiler gives it. | P |
| `sizeof(winsize)` |  | Constant of the system, as the C compiler gives it. | P |
| `tcgetattr` |  | C function `tcgetattr`, 2 arguments. | P |
| `TCSAFLUSH` |  | Constant of the system, as the C compiler gives it. | P |
| `tcsetattr` |  | C function `tcsetattr`, 3 arguments. | P |
| `termios!` | `( a -- )` |  | P |
| `termios-key` | `( -- n )` |  | P |
| `termios-key?` | `( -- f )` |  | P |
| `termios-terminate` | `( n -- )` |  | P |
| `termios@` | `( a -- )` |  | P |
| `TIOCGWINSZ` |  | Constant of the system, as the C compiler gives it. | P |
| `VMIN` |  | Constant of the system, as the C compiler gives it. | P |
| `VTIME` |  | Constant of the system, as the C compiler gives it. | P |
| `winsize` |  |  | P |

## Le vocabulaire `visual` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `edit` | `( <filename> )` |  | P |
| `insides` |  |  | P |

## Le vocabulaire `recognizers` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `+RECOGNIZER` | `( xt -- )` |  | P |
| `-RECOGNIZER` | `( -- )` |  | P |
| `GET-RECOGNIZERS` | `( -- xtn..xt1 n )` |  | P |
| `REC-DNUM` | `( c-addr len -- lo hi xt addr1 \| addr2 )` |  | P |
| `REC-FIND` | `( c-addr len -- xt addr1 \| addr2 )` |  | P |
| `REC-FNUM` | `( c-addr len -- f addr1 \| addr2 )` |  | P |
| `REC-NUM` | `( c-addr len -- n addr1 \| addr2 )` |  | P |
| `RECOGNIZE` | `( c-addr len addr1 -- i*x addr2 )` |  | P |
| `RECSTACK` |  |  | P |
| `RECTYPE-IMM` |  |  | P |
| `RECTYPE-NONE` |  |  | P |
| `RECTYPE-NUM` |  |  | P |
| `RECTYPE-WORD` |  |  | P |
| `RECTYPE:` | `( xt-interpret xt-compile xt-postpone "name" -- )` |  | P |
| `SET-RECOGNIZERS` | `( xtn..xt1 n -- )` |  | P |

## Le vocabulaire `threads` (Linux)

Words that run at the same time on several cores, and their messages (`lib/pthreads.fs`, read with `lib-needs pthreads.fs`; see the manual, Threads). A thread must not compile nor throw.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `join` | `( t -- )` | Waits for the end of thread t, then frees it. | P |
| `lock` | `( -- )` | Takes the one lock shared by every thread (around a `.` or a `type`); `unlock` gives it back. | P |
| `mailbox-size` | `( -- n )` | The messages a mailbox of a thread holds (64). | P |
| `main-thread` | `( -- t )` | The first thread, the one of the prompt. | P |
| `me` | `( -- t )` | The thread running: `main-thread` for the first one. | P |
| `recv` | `( -- x )` | The oldest message for the thread running; waits for one. | P |
| `recv?` | `( -- x -1 \| 0 )` | The oldest message for the thread running, or 0 at once when there is none. | P |
| `send` | `( x t -- )` | Puts x in the mailbox of thread t; waits while it is full (`mailbox-size` messages). | P |
| `thread` | `( xt -- t )` | A new thread runs xt ( -- ) at the same time, with stacks of its own (`thread-cells`, `thread-floats`). | P |
| `thread-cells` | `( -- n )` | A value: the cells of the data and return stacks of a new thread (1024). | P |
| `thread-floats` | `( -- n )` | A value: the floats of the float stack of a new thread (256). | P |
| `thread-parts` | `( -- )` | Vocabulary of the inside of `threads`. | P |
| `unlock` | `( -- )` | Gives back the lock taken by `lock`. | P |

## Le vocabulaire `web` (web seulement)

| Word | Stack | What it does | W |
|------|-------|--------------|---|
| `beginPath` | `(  )` | JavaScript function of the web page. | W |
| `button` | `( -- b )` | JavaScript function of the web page. | W |
| `cat` | `( "path" -- )` | Print contents of "path" file. | W |
| `clearItems` | `( session )` | JavaScript function of the web page. | W |
| `color!` | `( c )` | JavaScript function of the web page. | W |
| `download` | `( "filename" )` |  | W |
| `fillText` | `( a n x y -- )` | JavaScript function of the web page. | W |
| `font` | `( a n x y chromakey cw ch fixed scale alt -- width )` | JavaScript function of the web page. | W |
| `getItem` | `( dst dst_limit key key_len session -- n )` | JavaScript function of the web page. | W |
| `getKey` | `( key key_limit index session -- n )` | JavaScript function of the web page. | W |
| `gpop` | `(  )` | JavaScript function of the web page. | W |
| `gpush` | `(  )` | JavaScript function of the web page. | W |
| `gr` |  |  | W |
| `grmode` | `( mode )` | JavaScript function of the web page. | W |
| `http-download` | `( url url_n name name_n session done -- )` | JavaScript function of the web page. | W |
| `import` |  |  | W |
| `importScripts` | `( dst dst_limit -- n )` | JavaScript function of the web page. | W |
| `include-file` | `( i*x fh -- j*x )` | As `include`, for an open file. | W |
| `js-console-colors` | `( fg bg -- )` | The JavaScript of `console-colors` on the web page. | W |
| `jseval` | `( a n )` | JavaScript function of the web page. | W |
| `jseval!` | `( a n index -- )` |  | W |
| `jsslot` |  |  | W |
| `JSWORD:` | `( "args.." )` |  | W |
| `keyCount` | `( session -- n )` | JavaScript function of the web page. | W |
| `keys-height` | `( -- n )` | JavaScript function of the web page. | W |
| `lineWidth` | `( w -- )` | JavaScript function of the web page. | W |
| `log` | `( a n -- )` | JavaScript function of the web page. | W |
| `ls` | `( "path" -- )` | List files or directories in "path". | W |
| `mobile` | `( -- f )` | JavaScript function of the web page. | W |
| `mouse` | `( -- x y left middle right scrollx scrolly )` | JavaScript function of the web page. | W |
| `moveTo` | `( x y )` | JavaScript function of the web page. | W |
| `pairserial` | `( -- )` | JavaScript function of the web page. | W |
| `raw-download` | `( data data_n mime mime_n filename filename_n -- )` | JavaScript function of the web page. | W |
| `raw-http-upload` | `( data data_n url url_n done -- )` | JavaScript function of the web page. | W |
| `release` | `( handle )` | JavaScript function of the web page. | W |
| `removeItem` | `( key key_len session )` | JavaScript function of the web page. | W |
| `rm` | `( "path" -- )` | Remove "path" file. | W |
| `rotate` | `( angle div )` | JavaScript function of the web page. | W |
| `scale` | `( nx dx ny dy -- )` | JavaScript function of the web page. | W |
| `scripts` |  |  | W |
| `scripts#` |  |  | W |
| `serial` |  |  | W |
| `serial-key-raw` | `( -- n )` | JavaScript function of the web page. | W |
| `serial-type` | `( a n -- )` | JavaScript function of the web page. | W |
| `session?` |  |  | W |
| `setItem` | `( value value_len key key_len session )` | JavaScript function of the web page. | W |
| `shouldEcho?` | `( -- f )` | JavaScript function of the web page. | W |
| `show-text` | `( f -- )` |  | W |
| `silence` |  |  | W |
| `smooth` | `( f )` | JavaScript function of the web page. | W |
| `stroke` | `(  )` | JavaScript function of the web page. | W |
| `text` |  |  | W |
| `text-size!` | `( n -- )` | JavaScript function of the web page. | W |
| `textRatios` | `( tf mp )` | JavaScript function of the web page. | W |
| `textWidth` | `( a n -- w )` | JavaScript function of the web page. | W |
| `tone` | `( pitch volume channel -- )` | JavaScript function of the web page. | W |
| `translate` | `( x y -- )` | JavaScript function of the web page. | W |
| `upload` | `( "filename" )` |  | W |
| `upload-done?` | `( -- f )` | JavaScript function of the web page. | W |
| `upload-file` | `( a n -- )` |  | W |
| `upload-start` | `( filename n )` | JavaScript function of the web page. | W |
| `upload-success?` | `( -- f )` | JavaScript function of the web page. | W |
| `viewport@` | `( -- w h )` | JavaScript function of the web page. | W |
| `web-fetch-end` | `(  )` | JavaScript function of the web page. | W |
| `web-fetch-start` | `( a n )` | JavaScript function of the web page. | W |
| `web-fetched-copy` | `( a )` | JavaScript function of the web page. | W |
| `web-fetched-length` | `( -- n )` | JavaScript function of the web page. | W |
| `web-fetched?` | `( -- f )` | JavaScript function of the web page. | W |
| `web-key` | `( -- n )` |  | W |
| `web-key-raw` | `( -- n )` | JavaScript function of the web page. | W |
| `web-key?` | `( -- f )` |  | W |
| `web-key?-raw` | `( -- f )` | JavaScript function of the web page. | W |
| `web-logo` | `( -- )` | JavaScript function of the web page. | W |
| `web-terminate` | `( retval )` | JavaScript function of the web page. | W |
| `web-type` | `( a n -- )` |  | W |
| `web-type-raw` | `( a n -- yld )` | JavaScript function of the web page. | W |
| `window` | `( w h -- )` | a window on X11: graphics -1 -1 window | W |
| `yielding` |  |  | W |
| `yielding-task` |  |  | W |

## Le vocabulaire `internals` (web seulement)

| Word | Stack | What it does | W |
|------|-------|--------------|---|
| `abc-parser` | `( -- )` | The source of the reader of ABC notation (lib/abc.fs), a string compiled when `sdl2-abc` or `abc` is first used. | W |
| `bits-df` | `( u -- )` |  | W |
| `df-bits` | `( F: r -- )` |  | W |
| `df-e` |  |  | W |
| `df-m` |  |  | W |
| `df-round?` | `( m rest half -- f )` | the rest past the kept bits rounds m up: to the nearest, a tie to even | W |
| `df-s` |  |  | W |
| `df-tiny` | `( -- u )` | below the smallest normal single: a subnormal single or zero | W |
| `df-x` |  |  | W |
| `web-boot` | `( -- )` | The boot prompt hook of the web build: a page with no Forth script starts with the layers of a bare lugforth (forth, shell, apps). See `ports/web/layers_start.fs`. | W |

# Sous le capot

Un guide court pour qui veut savoir comment Lugforth est fait, où il
tourne, quelle est sa vitesse et ce qu'il vaut mieux éviter. Rien de
tout cela n'est nécessaire pour apprendre le Forth avec le manuel. Les
notes de travail détaillées des mainteneurs (construction, tests,
portages, pièges, mesures, idées) restent dans le dépôt, dans le dossier
`docs/en/dev/` (et `docs/fr/dev/` pour une partie en français), à
l'adresse <https://github.com/luginf/lugforth>.

## Un petit noyau, le reste en Forth

Lugforth est un fork d'ueForth (Brad Nelson), de la famille d'eForth :
un interpréteur à code enfilé écrit en C, aux cellules de 64 bits, qui
ignore la casse. Le noyau compte 234 mots en C (pile, arithmétique,
mémoire, analyseur, flottants, appels de fonctions C) ; tous les autres
mots sont écrits en Forth. La liste des mots en C, chacun avec sa
définition en Forth quand elle existe, se trouve dans
`docs/fr/PRIMITIVES_fr.md` dans le dépôt.

À la construction, les sources Forth sont compilées dans le binaire
sous forme de texte. Au démarrage, l'interpréteur les lit dans un ordre
fixe : les mots de base, ceux de la plateforme (fichiers, appels
système, sockets), les outils de plus haut niveau (variables locales,
`case`, structures), puis les *couches*. Les mots qui ne sont pas dans
la norme Forth 2012 vivent dans trois vocabulaires nommés, `lugforth`,
`shell` et `apps`, que l'invite nue consulte après `forth` : un
programme standard voit un système standard, et `layers-all` montre
tout.

Les mêmes sources, avec une autre partie en C, donnent les autres
cibles. Le C et le Forth communs sont dans `common/`, chaque plateforme
dans `ports/<nom>/`.

## Construire et tester

    python3 configure.py && ninja posix

construit l'interpréteur Linux dans `out/posix/` et passe au passage
tous les tests des fichiers `.fs` : une construction qui se termine est
une construction qui réussit. Les autres cibles (`ninja web`, `ninja
windows-mingw`...) sont listées par `ninja -t targets`. Le système
passe aussi la suite de tests Forth 2012 de Gerry Jackson (`ninja
forth2012`).

## Où il tourne

| plateforme | en quelques mots |
|---|---|
| Linux | la version de référence, avec SDL2 et les fenêtres natives (`ui`) |
| macOS, Haiku | les mêmes sources, construites sur place |
| Windows | `lugforth.exe`, construit avec MinGW et testé sous wine |
| Web | l'interpréteur en JavaScript, dans une page ; cellules de 32 bits |
| Android | un seul APK : version web, version SDL2, fenêtres natives `ui` |
| Termux | la version terminal, construite sur le téléphone |
| Raspberry Pi | sans système (AArch64) : écran, clavier, USB, son |
| PC | sans système, par UEFI, depuis une clé USB |
| DOS | `lugforth.exe`, construit avec DJGPP |
| ESP32, Pico, Pico 2 | microcontrôleurs, fichiers gardés en flash, musique sur buzzer |
| TIC-80 | un module WebAssembly pour la console fantasy |
| Game Boy Advance | un prototype avec un petit roguelike |
| Statique, Rust | un fichier sans bibliothèque ; un second noyau écrit en Rust |

Tous les portages n'ont pas été essayés sur du vrai matériel : les
notes du dépôt disent lesquels l'ont été.

## Quelle vitesse

Mesures sur un PC, en millisecondes, pour un travail fixe. Le programme
`loop` fait 100 millions de tours de `do i + loop`, `fib` est le
Fibonacci récursif de 29 (1,66 million d'appels).

| mode | loop | fib |
|---|---:|---:|
| C, `gcc -O2` | 36 | 2,2 |
| JavaScript (Node 22) | 69 | 9 |
| Lugforth | 283 | 20 |
| version web (Chrome) | 18750 | 279 |

Lugforth est 7 à 50 fois plus lent que du C compilé, ce qui est normal
pour du code enfilé ; la version web fait tourner l'interpréteur
lui-même dans le navigateur et est environ 15 à 65 fois plus lente que
la version native. Les variables locales (`{ a b }`) coûtent plus cher
que les variables ordinaires : dans une boucle critique, préférez la
pile. Quand un mot compte vraiment, on peut en faire une primitive en C.

## Les pièges à connaître

Quelques pièges attrapent tous les nouveaux venus :

* déclarez les `{ locales }` en tête de définition, jamais dans une
  condition ou une boucle ;
* `[char]` ne marche que dans une définition ;
* `?do` avec un début supérieur à la limite ne saute pas la boucle, il
  tourne presque indéfiniment : testez les bornes avant ;
* `if`, `do` et `begin` marchent aussi à l'invite (hors définition),
  sauf sur les plus petits microcontrôleurs ;
* sur le web les cellules font 32 bits : un produit en virgule fixe
  passe par `*/` ;
* une erreur nomme les mots en cours, le dernier appelé en premier :
  `throw` copie la pile de retour avant de la défaire.

## Ce qui reste à faire

Les notes gardent une liste de questions ouvertes et d'idées : écrire
une plus grande part du noyau en Forth, traduire certains mots en
JavaScript ou en WebAssembly pour la version web, de nouveaux
portages, d'autres jeux et programmes. Rien de tout cela n'est promis.
Les suggestions sont les bienvenues sur la page du dépôt.

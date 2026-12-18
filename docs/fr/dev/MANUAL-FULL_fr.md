# Le manuel complet avant la refonte (gardé pour les mainteneurs)

Le manuel publié ne garde que ce qu'un lecteur doit savoir; ceci est la
version précédente avec tous les détails.

# Manuel de Lugforth (ancien)

![](../images/lugforth_logo.png)

*Traduction française de [docs/en/MANUAL.md](../en/MANUAL.md) (la
version anglaise fait foi). La liste des mots,
[WORDS.md](../en/WORDS.md), reste en anglais: elle est générée à partir
des interpréteurs.*

## Objectif

Lugforth est un terrain de jeu pour apprendre et expérimenter Forth, et
pour y construire des applications: virtuelles, sur PC (Linux, Windows,
navigateur web) et sur Android, et réelles, sur des cartes comme le
Raspberry Pi Pico et l'ESP32 (et directement sur du matériel Raspberry
Pi et PC, sans système). Le même langage et les mêmes mots fonctionnent
partout: on essaie une idée à l'invite, on la garde dans un fichier, et
on l'emporte sur une autre cible.

Deux parties. **Apprendre** est un tutoriel: commencez au chapitre 1 et
tapez chaque exemple. **Référence** détaille Lugforth lui-même
(binaires, éditeurs, exemples, ports, compilation). Référence des mots:
[docs/en/WORDS.md](../en/WORDS.md) ; les primitives, en C et en Forth :
[docs/fr/PRIMITIVES_fr.md](PRIMITIVES_fr.md). Pièges:
[docs/en/dev/PITFALLS.md](dev/PITFALLS_fr.md).

**Apprendre** [1 Premiers pas](#1-premiers-pas) - [2 La
pile](#2-la-pile) - [3 Nouveaux mots](#3-nouveaux-mots) - [4
Décisions](#4-décisions) - [5 Boucles](#5-boucles) - [6
Mémoire](#6-mémoire-variables-constantes-tableaux) - [7 Texte et
nombres](#7-texte-et-nombres) - [8 Fichiers et
éditeurs](#8-fichiers-et-éditeurs) - [9 Quand ça tourne
mal](#9-quand-ça-tourne-mal) - [10 Trois petits
programmes](#10-trois-petits-programmes) -
[Réponses](#réponses-aux-exercices)

**Référence** [Arborescence](#arborescence) - [Binaires](#binaires) -
[Couches](#couches) - [Fenêtre console](#fenêtre-console) - [Version
mini](#version-mini) -
[Édition de ligne](#édition-de-ligne) - [Pagineur](#pagineur) -
[ed](#ed) - [writhdeck](#writhdeck) - [Blocs](#blocs) -
[Exemples](#exemples) -
[Varvara](#varvara-exécuter-des-roms-uxn) - [Matériel
nu](#matériel-nu) - [DOS](#dos) - [ESP32](#esp32) -
[Compilation](#compilation)

# Apprendre

Conventions: ce que vous tapez suit l'invite `>`; la réponse de Lugforth
est sur la ligne suivante ou après votre saisie. La casse n'a pas
d'importance: `DUP`, `dup` et `Dup` sont le même mot. Les mots sont
séparés par des espaces, et presque tout ce qui n'est pas un espace peut
faire partie d'un nom de mot.

## 1. Premiers pas

Lancez `lugforth` (voir [Binaires](#binaires), ou compilez-le avec
`ninja posix`). Vous obtenez une bannière et l'invite:

```
Lugforth v2026.12.13.5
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

Forth s'écrit en **notation postfixée**: les opérandes d'abord, puis
l'opérateur. `2 3 +` veut dire « pose 2, pose 3, additionne ». Le mot
`.` affiche le résultat. Sans lui, le résultat reste invisible:

```
> 2 3 +
 ok
> .
5  ok
```

Le 5 a attendu entre les deux lignes. Où? Sur la **pile**, sujet du
chapitre suivant. D'abord l'arithmétique:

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
arrondissant vers moins l'infini: `-7 2 /` donne `-4`.

Une ligne peut contenir beaucoup de mots: `1 2 + 3 * .` affiche 9,
c'est-à-dire `(1 + 2) * 3`. Il n'y a ni parenthèses ni priorités:
l'ordre des mots est l'ordre du travail.

`info` (ou `help`) montre la révision et la mémoire (et le logo, dans la
fenêtre de `lugforth --gui`), et `bye` quitte.

Ce tutoriel n'a besoin que des mots de la norme Forth 2012. L'invite
trouve aussi les éditeurs, le graphisme, `ls` et `cd`...; les autres
extensions de Lugforth sont à une couche de là: `layers` les liste et
`layers-all` les allume toutes (voir [Couches](#couches)).

## 2. La pile

Les nombres attendent sur la **pile**. Un nombre tapé est empilé; un mot
comme `+` dépile ce qu'il lui faut et empile son résultat. `.s` montre
la pile sans la modifier. Le nombre d'éléments est entre chevrons, le
sommet de la pile est à droite:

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
un **effet de pile**: ce qui est pris avant `--`, et ce qui reste après.
`( a b -- b a )` pour `swap` veut dire « a sous b devient b sous a ».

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

Essayez chacun avec `.s`:

```
> 1 2 swap .s
<2> 2 1  ok
> 2drop 5 dup * .
25  ok
```

`dup *` met un nombre au carré. Voilà toute l'idée de Forth: de petits
mots qui travaillent sur la pile, collés ensemble. Gardez un crayon sous
la main et notez la pile après chaque mot, jusqu'à ce que ça devienne
naturel.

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

Écrivez toujours l'effet de pile juste après le nom; le compilateur
l'ignore, mais pas vous:

```
: square ( n -- n*n )  dup * ;
: cube ( n -- n*n*n )  dup square * ;
```

Un mot peut utiliser des mots définis avant lui. C'est la
**factorisation**: quand une phrase apparaît deux fois, donnez-lui un
nom. Les mots sont minuscules et testables un par un:

```
> 3 cube .
27  ok
: celsius>f ( c -- f )  9 * 5 / 32 + ;
> 100 celsius>f .
212  ok
```

Deux outils pour regarder autour de soi:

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
son nombre d'arguments; un chargeur comme `sdl2` montre les premières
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

Une comparaison laisse un **indicateur** (flag): `-1` pour vrai, `0`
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
ajoute l'autre cas:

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

Pour plusieurs valeurs d'un même nombre, `case`:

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
> `for` (avec `layers-all`: il est dans la couche lugforth) et leurs
> partenaires fonctionnent aussi tapés à l'invite, au
> niveau supérieur d'un fichier ou dans une chaîne passée à
> `evaluate`: `3 0 do i . loop` affiche `0 1 2`, `1 if ." yes" then` affiche `yes`. La structure est
> compilée dans un mot anonyme temporaire, exécutée dès qu'elle est
> fermée (`loop`, `then`, `until`...), puis oubliée. Elle peut s'étendre
> sur plusieurs lignes, et les éléments laissés sur la pile avant elle
> restent disponibles. Une structure encore ouverte quand une erreur
> survient est abandonnée; la suivante repart de zéro.
> (`common/interpret_control.fs`.)

**Exercices**

1. Définissez `abs2 ( n -- |n| )` avec `if` et `negate`.
2. Définissez `between? ( n lo hi -- flag )`, vrai quand
   `lo <= n <= hi`.

## 5. Boucles

`do ... loop` répète avec une limite et un départ:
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
quand la limite égale le départ; `do` la ferait tourner un tour complet
de la droite des nombres. Ne donnez pas non plus à `?do` un départ
supérieur à la limite.

* `+loop` ajoute un pas au lieu de 1: `: t 10 0 do i . 3 +loop ;`
  affiche `0 3 6 9`. Un pas négatif compte à rebours:
  `: t 0 5 do i . -1 +loop ;` affiche `5 4 3 2 1 0`.
* `leave` quitte la boucle aussitôt.
* `j` est le compteur de la boucle englobante dans des boucles
  imbriquées.

Quand le nombre de tours n'est pas connu d'avance, `begin ... until`
boucle jusqu'à ce que l'indicateur soit vrai, et
`begin ... while ... repeat` teste au début:

```
: countdown ( n -- )  begin dup . 1- dup 0= until drop ;
> 5 countdown
5 4 3 2 1  ok
: gcd ( a b -- g )  begin dup while tuck mod repeat drop ;
> 48 18 gcd .
6  ok
```

Un mot peut s'appeler lui-même avec `recurse`:

```
: fact ( n -- n! )  dup 1 > if dup 1- recurse * then ;
> 10 fact .
3628800  ok
```

**Deux mots nommés `do`.** `do`, `loop`, `if`, `begin` et les autres
mots de contrôle agissent à deux moments. Pendant la compilation d'une
définition, le **mot de compilation** `do` s'exécute aussitôt (il est
immédiat): il écrit dans la définition un appel au **mot d'exécution**
`DO` et retient où la boucle commence, pour `loop`. À chaque exécution
de la définition, le `DO` d'exécution met la limite et le compteur sur
la pile de retour. Seuls les mots d'exécution restent dans le code
compilé, et `see` les montre:

```
: compte  5 0 do i . loop ;
> see compte
: compte
    5 0 DO
        I .
    LOOP
;
```

Les deux ont le même nom (la casse est ignorée), comme dans uEforth: le
mot de compilation, défini en dernier, est celui qu'on trouve quand on
tape `do`, et le mot d'exécution est rangé dans le vocabulaire
`internalized`. Donc `see do` et `see DO` montrent le mot de
compilation; pour voir celui d'exécution, mettez `internalized` dans
l'ordre de recherche (`internals` est dans la couche lugforth:
`layers-all` d'abord):

```
> see do
: do
    leaving( POSTPONE DO here
; IMMEDIATE
> layers-all internals internalized see DO forth
C code: DO runs the opcode (DO)
```

`DO ?DO LOOP +LOOP` sont écrits en C sur la plupart des versions; sur la
version web ce sont des mots Forth, et la même ligne montre leur
définition (`: DO SWAP R> -rot >R >R >R ;`). gforth fait pareil avec
d'autres noms: son mot d'exécution est `(do)`, et son `see` le réécrit
`DO`.

**Exercices**

1. Définissez `sum-to ( n -- sum )` qui donne `1 + 2 + ... + n`, avec
   une boucle.
2. Définissez `triangle ( n -- )` qui affiche un triangle de signes `#`
   de n lignes (`[char] #` donne le code de `#` dans une définition).
3. Affichez la table de multiplication de 1 à 9 sous forme de grille,
   avec deux boucles imbriquées.

## 6. Mémoire: variables, constantes, tableaux

Une **variable** est une cellule de mémoire nommée. Son nom empile son
*adresse*; `!` range et `@` lit.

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
valeur qui ne change pas:

```
> 42 constant answer
> answer .
42  ok
```

Une **valeur** (`value`) se lit comme une constante et se change avec
`to`; pratique pour un compteur qu'on lit souvent:

```
> 0 value lives
> 3 to lives
> lives .
3  ok
```

Un **tableau** est un bloc de mémoire créé avec `create`. Une cellule
fait 8 octets, donc utilisez `cells` pour indexer:

```
create primes  2 , 3 , 5 , 7 , 11 ,      \ , range un nombre et avance
> primes 3 cells + @ .
7  ok
create buf 10 allot                       \ 10 octets, remplis de ce qui s'y trouvait
```

Les octets se lisent avec `c@` et s'écrivent avec `c!`. La mémoire n'est
pas mise à zéro pour vous: utilisez `buf 10 erase` ou `buf 10 1 fill`.

Les **locales** donnent des noms aux éléments de pile à l'intérieur
d'une définition:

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

`."` affiche le texte jusqu'au guillemet fermant; à utiliser dans les
définitions. `s"` donne une chaîne sous forme d'adresse et de longueur,
à utiliser avec `type`:

```
> : greet ( a n -- )  ." Hello, " type ." !" ;
> s" Forth" greet
Hello, Forth! ok
```

Mots de sortie: `cr` (nouvelle ligne), `space`, `n spaces`, `n emit` (un
code de caractère), `type`, et `.r` pour aligner un nombre à droite dans
un champ: `5 3 .r 7 3 .r` affiche `  5  7`.

Les nombres utilisent la **base** courante. `hex` et `decimal` la
changent:

```
> 255 hex . decimal
FF  ok
```

Autres opérateurs: `1+ 1- 2* 2/ negate`, `and or xor`, `lshift rshift`,
`/mod` (reste et quotient), `*/` (multiplie, puis divise, sans perdre de
précision: `2 3 4 */` est `2 * 3 / 4`). `u.` affiche un nombre non
signé: `-1 u.` affiche `18446744073709551615`.

Les flottants existent aussi, avec leur propre pile et un `e` final sur
les littéraux:

```
> 1.5e 2.5e f+ f.
4.000000  ok
```

Nombres aléatoires: `n random` donne un nombre de 0 à n-1. Initialisez
d'abord la graine, sinon vous obtenez la même suite à chaque exécution:
`ms-ticks 1 or rand-seed !`.

## 8. Fichiers et éditeurs

Écrivez vos mots dans un fichier avec n'importe quel éditeur, ou avec
celui de Lugforth: `ed mygame.fs` (détails dans [ed](#ed)). Enregistrez
avec Ctrl+S, quittez avec Ctrl+Q. Un fichier est simplement le texte que
vous taperiez:

```
\ squares.fs
: square ( n -- n*n )  dup * ;
: squares ( n -- )  1+ 1 ?do i square . loop ;
```

Chargez-le, puis servez-vous des mots:

```
> include squares.fs
> 5 squares
1 4 9 16 25  ok
```

`include` est relatif au fichier qui le contient. `needs nom` charge une
bibliothèque une seule fois. Pour lancer directement un programme:
`lugforth squares.fs`. Ajoutez `bye` en dernière ligne pour quitter
ensuite.

L'ancienne façon de Forth, les sources gardées dans des blocs
numérotés de 1024 caractères et éditées avec `blocks-editor`, marche
aussi: voir [Blocs](#blocs).

Si un fichier produit `Error including: file` et rien d'autre, une
erreur a été levée pendant le chargement: procédez par dichotomie en
mettant des lignes `.` ou `.s` dans le fichier pour trouver où il
s'arrête.

## 9. Quand ça tourne mal

| Message | Signification |
|---|---|
| `ERROR: foo NOT FOUND!` | le mot `foo` n'est pas défini (faute de frappe, ou pas encore chargé) |
| `STACK UNDERFLOW` | un mot voulait plus de nombres que la pile n'en contenait |
| `Error including: file` | une erreur a interrompu le chargement de ce fichier |

Après une erreur, Lugforth vide la pile et rend l'invite. Quelques
habitudes font gagner des heures:

* Écrivez d'abord l'effet de pile et vérifiez-le avec `.s` après chaque
  essai.
* Testez chaque mot seul avant de l'utiliser dans un autre.
* `see mot` montre ce qui a réellement été compilé.
* Un mot qui laisse la pile modifiée, ou qui prend plus qu'il ne
  devrait, est la cause de la plupart des bogues.
* Plus de pièges dans [docs/en/dev/PITFALLS.md](dev/PITFALLS_fr.md).

## 10. Trois petits programmes

**FizzBuzz.** Les nombres de 1 à 15; les multiples de 3 donnent Fizz,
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
nombre; on raye les multiples de chaque nombre premier trouvé. Remarquez
le test avant `?do`: quand `i * i` dépasse la limite, il n'y a rien à
rayer et `?do` ne doit pas être entré.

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
argument:

```
: .name ( -- ) ." Lugforth" ;
: rep ( n xt -- )  swap 0 ?do dup execute space loop drop ;
> 3 ' .name rep
Lugforth Lugforth Lugforth  ok
```

**Fenêtres.** `ui` donne boutons, menus, listes, une toile et un
sélecteur de fichier: dans la version web, dans les versions Windows
publiées, et sous Linux et Haiku une fois sa bibliothèque compilée
(`make -C ports/iup`, ou sous Haiku `make -C ports/haiku`). Voir
[UI.md](UI_fr.md).

**3D.** `opengl` dessine avec la carte graphique, sous Linux et dans la
version web. Voir [GL.md](GL_fr.md).

**La suite.** Les jeux avec graphismes et sons utilisent les mots SDL2
([GFX.md](GFX_fr.md) est la visite guidée,
[GFX-words.md](GFX-words_fr.md) la liste de tous les mots,
[GFX-web.md](GFX-web_fr.md) la version web): lisez
`examples/games/gfx_snake.fs`, le plus court, puis `gfx_tetris.fs` et
`gfx_breakout.fs` ([Exemples](#exemples)). `ed` et `writhdeck` sont
aussi écrits en Forth, dans `ports/posix/`: les lire montre les mêmes
mots à plus grande échelle. Pour le reste du langage,
[docs/en/WORDS.md](../en/WORDS.md) liste chaque mot avec une courte
description. Pour aller plus loin, les livres classiques sont *Starting
Forth* et *Thinking Forth* de Leo Brodie, tous deux libres en ligne.

## Réponses aux exercices

**2.** (1) `3 4 swap -` donne `4 3 -`, soit 1. (2) `2 3 1`. (3)
`5 dup 3 + swap 3 - * .` affiche 16. Vérifiez avec `.s`.

**3.** (1) `: double-sum ( a b -- n ) + 2* ;` (2)
`: area ( w h -- a ) * ;` puis `: volume ( w h d -- v ) >r area r> * ;`,
ou avec `rot`: `: volume ( w h d -- v ) -rot * * ;` (3)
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

# Référence

## Arborescence

```
common/      noyau partagé (sources Forth et en-têtes C)
ports/       un dossier par plateforme: posix, web, windows, esp32, pico,
             pico-ice, gba, android, termux, rpi (matériel nu: QEMU, Raspberry Pi 3/4), efi (PC x86-64 nu)
examples/    programmes d'exemple et bancs d'essai
tools/       scripts de compilation et de conversion
docs/        MANUAL.md, WORDS.md, fr/ (traduction française), dev/ (notes pour les développeurs), pages/ (site web), site/ (pages uEforth), images/
lib/         bibliothèques Forth partagées (hachage)
attic/       anciennes expériences
```

## Binaires

Pousser une étiquette comme `v7.0.8.1` (ou lancer
`.github/workflows/release.yml` à la main) les compile et les publie.
Dans chaque archive, les licences et notices sont dans un dossier
`licenses/`: celles de Lugforth (`LICENSE`, `NOTICE`) et, sous Windows,
celles de SDL2, SDL2_ttf, SDL2_mixer et IUP.

| Plateforme | Notes |
|---|---|
| Linux | Archive tar et AppImage, compilés sur Debian 10 (glibc 2.27 ou plus récente). L'AppImage contient les bibliothèques SDL2, les exemples et une police. Depuis une console elle donne l'interface terminal; un clic sur le bureau ouvre la fenêtre de `lugforth --gui` (un terminal si elle ne peut pas s'ouvrir). Les exemples sont copiés au premier lancement dans `~/.local/share/lugforth/examples` (`LUGFORTH_HOME` change le dossier), jamais écrasés. |
| Android | `lugforth-VERSION-android.apk` (arm64), compilé à la main avec `ports/android/build_apk.sh` et joint à la publication. Signé avec une clé de débogage gardée dans `out/android/debug.keystore`: conservez ce fichier pour pouvoir mettre à jour une copie installée. |
| Termux (Android) | Pas de binaire: `sh ports/termux/install.sh` compile le Lugforth du terminal dans Termux depuis un clone git et le met dans `$PREFIX/bin` (voir `ports/termux/README.md`). `restore` refuse une image sauvée par une autre exécution: Android charge le binaire à une autre adresse chaque fois. |
| Windows x64 | `lugforth-<version>-windows-x64.zip`: `lugforth.exe`, `SDL2.dll` et `SDL2_ttf.dll` (licences zlib et FreeType), les liaisons Forth dans `lib/` et `examples/`. `gfx` et `gfx-font` les chargent, et `lugforth.exe --gui`, le `lugforth-gui.bat` du zip (un double clic) ou `gui` à l'invite ouvrent la même fenêtre console que sous Linux, avec son menu, ses couleurs, ses polices (Consolas) et le menu Examples; ses réglages sont dans `%APPDATA%\lugforth`. Testé en CI avec le pilote vidéo factice, pas encore par le mainteneur sur un vrai écran. Lancez lugforth depuis son dossier. `ls`, `dir`, `cd`, `pwd`, l'éditeur de ligne et `/` ou `\` dans les chemins fonctionnent. `ed`, `writhdeck` et le son (`play`) ne sont que sous POSIX. |
| macOS | `lugforth-<version>-macos-universal.zip` (Apple silicon et Intel, macOS 11 ou plus récent). Non signé: clic droit, Ouvrir, ou `xattr -d com.apple.quarantine lugforth`. Testé en CI sur Apple silicon: l'invite, les tests, la complétion par Tab et les mots SDL2 (38 tests, sans écran) après `brew install sdl2 sdl2_ttf` (les bibliothèques sont cherchées dans le système et dans `/opt/homebrew/lib`, `/usr/local/lib`, et `/opt/local/lib` pour MacPorts). La fenêtre console a servi sur Intel avec MacPorts. `smooth-font` prend Menlo, SF Mono ou Monaco dans `/System/Library/Fonts`. Les éditeurs et les sockets n'ont pas été essayés. |
| Haiku, RenkuOS | Pas de binaire: compiler depuis un clone git avec `./configure.py && ninja posix` (`pkgman install python3.12 ninja`, et une commande `python3`; 64 bits seulement). Testé sur RenkuOS seulement, un fork de Haiku: l'invite, les tests, les éditeurs et la plupart des exemples SDL2. Les fichiers MIDI et les airs ABC y sont refusés; les sockets ne sont pas testés (voir `docs/en/dev/PORTS.md`). |

Les binaires statiques ne sont pas possibles: Lugforth atteint libc,
SDL2 et X11 par `dlopen`/`dlsym`.

## Couches

Les mots de la norme Forth 2012 sont dans `forth`; les autres mots de
Lugforth sont dans trois couches, des vocabulaires qu'on peut ajouter ou
retirer. Un `lugforth` lancé seul (ou `lugforth --gui` sans fichier)
démarre avec `forth`, `shell` et `apps`, sans `lugforth`.

| couche | contient |
|---|---|
| `forth` | la norme Forth 2012 (tous les jeux de mots), et `info help needs layers layers-all layers-base without words-all words-of which` |
| `lugforth` | les extensions de Lugforth et d'uEforth: `r\|` `z"` `s>z` `str=` `{ locales }` `+to` `for next`, `vocabulary`, `DEFINED?`, `argc argv`, les tâches, les images (`save restore remember`), des primitives comme `sp@ -rot >link`, et les autres vocabulaires (`posix internals structures sockets ansi`...) |
| `shell` | `ls cat cd pwd mkdir rmdir cp mv rm touch dump-file` |
| `apps` | les programmes et les grosses bibliothèques, chargés à l'appel: `ed writhdeck gfx gfx-tic80 ui opengl sdl2 sdl2-image sdl2-ttf sdl2-mixer x11 visual asm blocks-editor graphics lib-needs lib-path` |

```
> gfx-tic80 layers
layers
  + forth           404  the Forth 2012 standard
  - lugforth        169  extensions: r| z-strings str= { locals } posix
                         all of them: words-of lugforth
  + shell            11  ls cd pwd cat cp mv rm mkdir rmdir touch
  + apps             25  ed writhdeck gfx gfx-tic80 ui opengl x11 visual asm
                         graphics blocks-editor
other vocabularies (a program such as gfx adds its own when it is loaded;
  |-- a vocabulary that goes on into the one above it)
  + gfx             318
  + `-- tic80       441
  - sockets          33
  ...
total: 1456 words in 17 vocabularies
> without shell        \ toutes les couches sauf celle-là
> layers-all           \ toutes les couches
> layers-base         \ les seuls mots standard
```

- `layers` liste tous les vocabulaires avec leur nombre de mots (les
  chiffres dépendent de la version et de ce qui est chargé). `+` marque
  une couche allumée, ou un vocabulaire de l'ordre de recherche. Deux
  vocabulaires s'appellent `internals`. Les autres vocabulaires sont
  dessinés en arbre, comme la commande `tree` de Linux dessine les
  dossiers: sous `gfx`, `tic80` (chargé par `gfx-tic80`) est un
  vocabulaire dont la liste se prolonge dans `gfx`, il trouve donc aussi
  les mots de `gfx`.
- `without NOM` retire une couche (`lugforth`, `shell` ou `apps`);
  `layers-all` ou `also NOM` la fait revenir.
- `also NOM` met un vocabulaire dans l'ordre de recherche, `previous` le
  retire: c'est ainsi qu'on ajoute seule une couche éteinte. Seule, une
  couche ne contient que ses propres mots: écrivez `also shell`, pas
  `shell`, qui remplace `forth` en haut de l'ordre. `previous` n'éteint
  pas une couche allumée: utilisez `without`.
- `layers-all` allume toutes les couches: la liste de `forth` se
  prolonge dans `lugforth`, `shell` et `apps`, et tous les mots sont
  trouvés. L'ordre de recherche reste `FORTH`: `order`, `only forth` et
  `get-order` sont ceux de la norme. `layers-base` éteint toutes les
  couches.
- Un fichier voit toutes les couches. `include`, `needs`, `lugforth
  fichier.fs` et `lugforth -e ...` chargent avec les couches allumées.
  Après un `include` tapé à une invite qui n'est pas `layers-all`, les
  couches sont comme avant, sauf si le fichier a dit lui-même
  `layers-all` ou `layers-base`. Un chargeur fait de même: `gfx` charge
  les mots de dessin et laisse le vocabulaire `gfx` dans l'ordre de
  recherche, par-dessus les couches allumées.
- Après `lugforth fichier.fs` ou `lugforth -e ...`, l'invite garde
  toutes les couches: `lugforth -e layers-all` démarre avec toutes.
- `words` liste le premier vocabulaire de l'ordre de recherche
  seulement, comme le veut la norme (une couche allumée est trouvée, pas
  listée), sans les mots qu'un mot plus récent du même nom cache:
  `words-of lugforth` liste la couche lugforth.
- `words-all` liste les mots de chaque vocabulaire où `forth` cherche,
  chacun sous son nom: l'ordre de recherche d'abord, puis les couches
  allumées. `which NOM` dit quels vocabulaires ont un mot de ce nom, et
  comment atteindre ceux où l'on ne cherche pas. `words-of NOM` liste
  les mots d'une couche ou d'un vocabulaire, qu'on y cherche ou non
  (`words-of apps`, `words-of tic80`; les deux `internals`).
- Les versions POSIX (`lugforth`, `lugforth-mini`, les statiques),
  Windows, DOS, le Raspberry Pi et la page web ont des couches. Sur les
  cartes à microcontrôleur et le PC EFI, `forth` contient tous les mots,
  comme avant.

### À quoi sert chaque vocabulaire

Les quatre couches rangent les mots selon qui en a besoin: `forth` ce
que tout Forth a, `lugforth` ce que Lugforth et uEforth ajoutent pour
un programme, `shell` les commandes tapées à l'invite, `apps` les
programmes. Les autres vocabulaires contiennent chacun un outil, à
part pour que leurs noms n'encombrent pas `forth`; `also NOM` en
ajoute un, `words-of NOM` le liste.

| vocabulaire | ce qu'il contient | présent |
|---|---|---|
| `forth` | la norme Forth 2012, et les mots des couches | toujours |
| `lugforth` | les extensions pour les programmes: `r\|` `{ locals }` `str=` tâches, images... | toujours |
| `shell` | `ls cd cat cp mv rm`...: les fichiers, tapés à l'invite | avec des fichiers |
| `apps` | les programmes et bibliothèques, chargés à l'appel: `ed gfx gfx-tic80`... | toujours |
| `internals` | la machinerie: les outils avec lesquels le système est construit | toujours |
| `internalized` | les versions internes de `if do begin`... que les mots de la norme ont remplacées | toujours |
| `recognizers` | comment l'interpréteur lit un mot ou un nombre | toujours |
| `structures` | `struct` et les champs, pour les structures du C | toujours |
| `tasks` | la liste des tâches (`.tasks main-task`); `task start-task pause` sont dans `lugforth` | toujours |
| `streams` | des files d'octets entre tâches | toujours |
| `ansi` | les codes d'échappement du terminal: couleurs, curseur | toujours |
| `editor` | l'éditeur de blocs (`l n p`) | toujours |
| `graphics` | les mots graphiques génériques d'uEforth; son propre `internals` sous lui | toujours |
| `posix` | les appels du système: `open read getenv`... (Windows a le sien) | POSIX, Windows |
| `termios` | le mode brut du terminal (les touches une à une) | POSIX |
| `sockets` | le réseau | POSIX |
| `threads` | les threads sur plusieurs cœurs; `thread-parts` sous lui, leur intérieur | POSIX |
| `web` | le JavaScript de la page | web |
| `gfx` | les mots graphiques courts (`gfx`, `sdl2`) | une fois chargé |
| `tic80` | les mots de TIC-80, sous `gfx` (`gfx-tic80`) | une fois chargé |
| `tic80-loader` | ce qui reconnaît et charge les mots et les cartouches de TIC-80 (`lugforth jeu.fth`) | avec SDL2 ou le web |
| `asm`, `visual`, `ui`... | l'assembleur, l'éditeur visuel, les fenêtres natives: leurs propres mots | une fois chargé |

`internals` est la place de ce qu'un programme n'appelle pas: un seul
vocabulaire pour toute la machinerie, pas une famille de mots. Il a
deux parties. Celle d'uEforth (le démarrage, `see`, l'entrée). Et les
outils de Lugforth: `lay-` pour les couches, `wa-` pour `words-all`,
`abc-parser` et le texte des chargeurs compilés à la demande. Un outil
propre à un programme a plutôt son vocabulaire à lui (`tic80-loader`).
Un mot à utiliser n'est jamais seulement dans `internals`.

## Bibliothèques de lib/

Quelques bibliothèques ne sont pas intégrées à `lugforth`: ce sont des
fichiers du dossier `lib/`, lus quand un programme les demande.
`lib-needs NOM` en inclut une, une seule fois, depuis n'importe quel
dossier, comme `needs`; `lib-path ( a n -- a2 n2 )` donne le chemin
complet d'un fichier de `lib/`.

| fichier | quoi | comment |
|---|---|---|
| `lib/tic80.fs` | les mots de TIC-80 | `gfx-tic80` le lit la première fois |
| `lib/pthreads.fs` | fils d'exécution (plus bas) | `lib-needs pthreads.fs also threads` |
| `lib/gl.fs` | les mots 3D (`opengl`) | `opengl` le lit la première fois |
| `lib/writhdeck.fs` | l'éditeur d'écriture (`ed` reste intégré) | `writhdeck` le lit la première fois |
| `lib/visual.fs`, `lib/blocks_editor.fs` | l'éditeur visuel, l'éditeur de blocs | `visual`, `blocks-editor` les lisent la première fois (le mini aussi) |
| `lib/x11.fs`, `lib/x11_graphics.fs` | les liaisons Xlib, la fenêtre de `graphics` | `x11`, `graphics -1 -1 window` les lisent la première fois |
| `lib/abc.fs`, `lib/sdl2_abc.fs` | airs en notation ABC | `sdl2-abc` les lit la première fois |
| `lib/httpd.fs` | un petit serveur HTTP | `lib-needs httpd.fs` puis `httpd` |
| `lib/telnetd.fs` | un serveur Telnet | `lib-needs telnetd.fs` puis `telnetd` |
| `lib/web_interface.fs` | une invite Forth dans une page web | `lib-needs httpd.fs lib-needs web_interface.fs` puis `web-interface` |

`lib/` est cherché dans `$LUGFORTH_LIB`, à côté de `lugforth` (une
archive de version), dans `../../lib` depuis lui (l'arbre des sources :
`out/posix/lugforth`), dans `../share/lugforth/lib` (l'AppImage, une
installation dans `/usr/local`), dans `../data/lugforth/lib` (Haiku),
puis dans `$LUGFORTH_EXAMPLES/../lib`. Ainsi
`examples/system/httpd_sample.fs` se lance depuis n'importe quel
dossier. La page web a `lib/tic80.fs` à côté d'elle. Windows, les cartes
et les disques sans système n'ont pas `lib-needs`: l'ESP32 garde httpd,
telnetd et web-interface intégrés.

Pas de dossier `lib/` sous la main ? Alors `lib-needs` lit un zip, fait
par `zip` (compressé ou non, avec ou sans le nom du dossier devant les
noms) : celui collé à la fin de `lugforth` lui-même (`lugforth-full`),
sinon `lugforth-lib.zip` dans le dossier de `lugforth`. On les fabrique
avec `zip lugforth-lib.zip lib/*.fs`, ou avec le script Forth
`tools/pack_lib.fs` (Forth standard : `lugforth`, `lugforth-mini` et
`gforth` le lancent tous, depuis la racine des sources) : `lugforth -e
include tools/pack_lib.fs -e pack-lib lugforth-lib.zip bye` ; pour
`lugforth-full`, `cp lugforth lugforth-full` puis la même chose avec
`pack-append lugforth-full` (le système ignore ce qui suit le programme,
et `unzip -l` le lit toujours). `ninja posix` fabrique les deux dans
`out/posix/`. Les bibliothèques empaquetées sont les lignes de
`lib/MANIFEST`. On peut y ajouter ses propres fichiers : `lib-needs
mien.fs` trouve `mien.fs` dans le zip. Un fichier d'un dossier passe
avant le zip.



## Fils d'exécution

Sur POSIX (`lugforth`, pas `lugforth-mini`), le vocabulaire `threads`
fait tourner des mots en même temps sur plusieurs cœurs, et leur permet
de s'envoyer des messages (d'après le multitâche de [l'eForth de
chochain](https://github.com/chochain/eforth)). Il est dans
`lib/pthreads.fs`: `lib-needs pthreads.fs`, puis `also threads`.

| mot | pile | rôle |
|---|---|---|
| `thread` | `( xt -- t )` | un nouveau fil exécute `xt ( -- )`, avec ses propres piles |
| `join` | `( t -- )` | attend la fin de `t`, puis le libère |
| `me` | `( -- t )` | le fil qui tourne; `main-thread` pour le premier |
| `send` | `( x t -- )` | met `x` dans la boîte aux lettres de `t` (64 messages; attend quand elle est pleine) |
| `recv` | `( -- x )` | le plus ancien message pour moi (en attend un) |
| `recv?` | `( -- x -1 \| 0 )` | pareil, sans attendre |
| `lock` `unlock` | `( -- )` | un verrou pour tous les fils, autour d'un `.` ou d'un `type` |

```forth
lib-needs pthreads.fs also threads
: part ( -- )   recv recv 0 -rot do i + loop main-thread send ;
create ws 4 cells allot
: sum ( -- n )   \ 0 + 1 + ... + 99999999 sur quatre cœurs
   4 0 do ['] part thread ws i cells + ! loop
   4 0 do i 25000000 * dup 25000000 + ws i cells + @ tuck send send loop
   0 4 0 do recv + loop  4 0 do ws i cells + @ join loop ;
sum .
```

Sur un PC à quatre cœurs, cette somme prend 110 ms contre 355 ms sur
un seul fil. Les fils partagent le dictionnaire et la mémoire: un fil ne
doit pas compiler, changer `base`, ni lever d'erreur. `catch` et `throw`
gardent leur gestionnaire dans une seule variable, donc une erreur dans
un fil (une division par zéro aussi) arrête Lugforth. Deux fils qui
affichent des nombres en même temps mélangent leurs chiffres: mettre
`lock` et `unlock` autour. `ms` peut servir dans un fil tant qu'aucune
tâche coopérative (`task`, `start-task`) ne tourne. Tests:
`lib/pthreads_tests.fs`.

## Fenêtre console

`lugforth -e mots...` (POSIX) exécute le reste de la ligne de commande
comme une ligne de Forth, comme `gforth -e`:
`lugforth -e writhdeck notes.txt` ouvre l'éditeur,
`lugforth -e "1 2 + . cr bye"` calcule et quitte (sans `bye`
l'interpréteur reste ouvert). `-e` doit être le premier argument; chaque
`-e` suivant commence une nouvelle ligne, exécutée dans l'ordre
(`lugforth -e ": t 7 . ;" -e "t cr bye"`).

`lugforth --gui [fichier.fs]` (toute version Linux avec SDL2) ouvre une
fenêtre console avec une police TrueType, la sélection et le collage à
la souris, et le défilement arrière. Le menu est caché jusqu'à ce qu'on
utilise le bouton en haut à droite (ou F10): exemples, taille du texte,
couleurs (avec un sélecteur), polices du système, aide. Le menu Examples
n'existe que si le dossier courant (ou `LUGFORTH_EXAMPLES`) contient des
fichiers `.fs`. Un clic droit sur le bouton le cache, un clic droit à sa
place le montre de nouveau; F10 ouvre toujours le menu. Un clic du
milieu colle la sélection X11, comme dans les autres programmes Linux:
le texte qui vient d'être sélectionné dans cette fenêtre ou dans un
autre programme (pas le presse-papiers, que Ctrl+V colle; SDL2 2.26 ou
plus récent, avec une version plus ancienne le clic du milieu colle le
presse-papiers). Le texte sélectionné ici à la souris est proposé de la
même façon aux autres programmes. Ctrl + et Ctrl - changent la taille du
texte, Ctrl 0 la remet à zéro. Alt+Entrée met en plein écran.

Les réglages sont gardés dans `~/.config/lugforth/lugforth.ini`
(`$XDG_CONFIG_HOME/lugforth` s'il est défini, `%APPDATA%\lugforth` sous
Windows; `LUGFORTH_HOME` change le dossier). Le bureau `desk` garde ses
réglages dans le même fichier (`desk-bg=`, `desk-size=`, `desk-icon=`),
et les éditeurs rangent `editor.ini` et `writhdeck.ini` à côté. Les
versions précédentes gardaient les réglages de la console et des
éditeurs dans `~/.local/share/lugforth`: ces fichiers sont lus tant que
les nouveaux n'existent pas, et laissés tels quels.

| Clé | Valeur |
|---|---|
| `size=` | taille du texte |
| `margin=` | marge |
| `fg=`, `bg=` | couleurs, RRGGBB en hexadécimal |
| `font=` | un fichier TrueType |
| `fullscreen=` | la touche, `Alt+Enter` par défaut |

## Dessiner à l'invite

Les mots de cette section et ceux du son plus bas sont les mots courts
de `gfx`, décrits un par un dans [GFX-words.md](GFX-words_fr.md)
(visite guidée: [GFX.md](GFX_fr.md), version web:
[GFX-web.md](GFX-web_fr.md)); les autres noms d'un même mot, comme
`plot` pour `dot`, y sont listés sous « Aliases ». Ils se chargent avec
`gfx` (dans la couche apps, allumée au démarrage, voir
[Couches](#couches); SDL2 sous Linux, Windows et macOS, le framebuffer
sur les cartes et sous DOS, le canvas sur le web), et les compléments
avec `gfx-image`, `gfx-font`, `gfx-sound` et `gfx-abc`. Leurs premiers
noms, `sdl2`, `sdl2-image`, `sdl2-ttf`, `sdl2-mixer` et `sdl2-abc`,
marchent toujours; le tableau « Noms » de GFX.md dit ce que fait chacun
sur chaque plateforme.

Tapez `graphic` une fois, puis dessinez comme en BASIC sur un micro 8
bits: le dessin apparaît aussitôt, sous le texte, sans `screen` ni
`flip`.

    graphic
    0 0 100 100 line
    red color 200 100 50 30 box
    5 ink 320 240 60 circle \ une couleur par son numéro
    cls \ efface le dessin, `page` efface le texte
    10 10 plot 100 10 lineto 100 80 lineto \ lineto repart du dernier point
    white color 300 300 80 60 frame  green color 320 320 paint \ remplit

La zone de dessin fait 640x480 par défaut, quelle que soit la taille de
la console; `n graphic-zoom` la montre n fois plus grosse (0, par
défaut, prend autant de fois entières que la fenêtre en contient);
`w h graphic-size` change la zone (plus elle est grande, plus
c'est fin: `1280 960 graphic-size` sur une console de 1280x960 donne un
pixel de dessin par pixel d'écran, et sur le bureau
`1024 640 graphic-size` remplit une fenêtre de cette taille); `dot`,
`line`, `lineto`, `box`, `frame`, `disc`, `circle`, `paint` (et `text`
sur les cartes) sont ceux des mots `gfx`. `ink` prend 0 noir, 1 rouge,
2 vert, 3 jaune, 4 bleu, 5 magenta, 6 cyan, 7 blanc, 8 à 15 gris,
orange, rose, marron, violet et couleurs claires; `$rrggbb color` et
`r g b rgb` donnent n'importe quelle autre. Fonctionne dans la fenêtre
console (`lugforth --gui`, et l'application Android) et sur les écrans
du Pi et du PC. Un programme qui ouvre son propre `screen` remplace la
couche. Dans un terminal il n'y a pas de fenêtre: `graphic` le dit.

## Le son à l'invite

Dans la fenêtre console (`lugforth --gui`) tapez `sound` une fois;
ailleurs tapez `gfx` (rien à ouvrir, pas besoin de fenêtre
sous Linux, le son sort par les haut-parleurs):

    440 300 beep                          \ une note: fréquence en Hz, durée en ms
    sine \ la forme: square triangle saw noise sine
    s" t140 o4 l8 c d e c e4 g4 r4 >c2" play

`play` prend des notes écrites en MML (Music Macro Language, le `PLAY`
du MSX et du GW-BASIC): les lettres `c d e f g a b`, `#` dièse, `-`
bémol, une durée après la note (4 noire, 8 croche, un point rallonge de
moitié), `r` ou `p` un silence, `o4` l'octave (`<` et `>` descendent et
montent; `o4 c` est le do du milieu), `l8` la durée par défaut, `t120`
le tempo, `n49` une note par son numéro (n49 est le do du milieu, n0 un
silence), `&` lie deux notes de même hauteur (`c4&c8`), `v8` le volume
(0 à 15), `w1` l'onde. La table complète est dans [GFX.md](GFX_fr.md).

**Plusieurs voix.** Une virgule dans la chaîne commence une autre voix,
et toutes les voix démarrent ensemble (4 au plus, 512 notes chacune; le
son dure autant que la plus longue):

    s" t120 o4 l8 e d c d e e e4, o3 l4 c g c g c2" play

Exemples (chacun tient sur une seule ligne à taper après `gfx`):

    \ une mélodie sur une basse: la basse a son octave, son onde et son volume
    s" t140 o4 l8 w2 v10 c d e f g4 g4, w0 v6 o3 l4 c g c g, w1 v8 o2 l2
    c c" play

    \ un canon: la deuxième voix attend une ronde (r1) et joue les mêmes quatre notes
    s" t120 o4 l4 c d e c, r1 c d e c" play

    \ un accord de trois voix, une note chacune: do, mi et sol
    s" l1 o4 c, o4 e, o4 g" play

    \ une note tenue pendant qu'une autre bouge: le son dure autant que la voix la plus longue
    s" t120 l8 o4 v12 w4 e g b >e4 <b4, v7 w1 o3 l1 e" play

Chaque voix commence avec l'octave, la durée, le tempo, l'onde et le
volume avec lesquels `play` a démarré; répétez donc `t` ou `w` dans les
voix qui en ont besoin. Après le `play`, les réglages sont ceux de la
dernière voix. Sur le web, sur le Pi et sur le PC, les notes de toutes
les voix sont mises en file d'un coup; avec `gfx-sound`, `play` est un
autre mot (voir [GFX.md](GFX_fr.md)).

**Enveloppe.** `adsr ( attack decay sustain release -- )` façonne chaque
note de `beep` et `play`: l'attaque et la décroissance sont en ms, le
maintien est un niveau en pourcentage du pic, le relâchement en ms est
la fin de la note (il ne la rallonge pas). `10 80 60 120 adsr` est un
son pincé, `300 0 100 300 adsr` une lente houle. Exemples:

    10 80 60 120 adsr                      \ pincé: attaque rapide, retombe à 60 %
    s" t160 o4 l8 c e g >c4" play

    300 0 100 300 adsr                     \ houle: attaque lente, relâchement lent
    s" t80 o3 l2 c g" play

    5 0 100 40 adsr  sine                  \ orgue doux: pas de clic, relâchement court
    s" t120 o4 l4 e g e c2" play

    20 150 40 400 adsr                     \ comme une cloche, avec des voix ensemble
    s" t90 o5 l2 e c, o3 l2 c g" play

    adsr-off                               \ retour à la note simple

`adsr@` relit les quatre valeurs et `adsr-off` revient à la note simple
(par défaut: une note plate avec un très court fondu à sa fin). Les
coups (`drum-hit`) et les airs ABC ne sont pas touchés.

`wave`, `beep-volume` et `pitch-drop` prennent leur valeur sur la pile,
comme `color`: `1 wave`, `5000 beep-volume` (relisez-les avec `wave@`,
`beep-volume@`, `pitch-drop@`; `to wave` marche toujours). `silence`
arrête. Airs en notation ABC: `gfx-abc`, `abc-play`.

## Version mini

`lugforth-mini` (dans l'archive tar, aussi seul) est la version POSIX
sans les éditeurs, SDL2, X11, la fenêtre console et les serveurs web et
telnet: environ 110 Ko contre 260 Ko. `ninja posix` compile les deux
(`out/posix/lugforth-mini`); `--gui` dit qu'il n'y a pas de fenêtre. Une
partie peut encore être chargée depuis une copie des sources:
`needs ports/posix/sdl2.fs`, puis `gfx` (SDL2 lui-même doit être
installé).

## Édition de ligne

Disponible dans un terminal, dans le terminal web, dans la console SDL
de l'application Android et sur le Pi et le PC en matériel nu
(`common/lineedit.fs`).

* Touches de curseur, Début, Fin, Suppr, Ctrl-A/E/B/F/D/K/U/L.
* Historique de 64 lignes (haut, bas), non conservé entre les sessions.
* Tab complète les mots. Après `include`, `needs`, `required`,
  `included`, `s"`, `z"`, `r|` et `r~` il complète plutôt les noms de
  fichiers (pas sur le web).
* L'entrée redirigée et les autres ports utilisent le simple `accept`.
  Sous POSIX, la fin d'une entrée redirigée (ou d'un fichier donné avec
  `<`) termine la session comme `bye`, après la dernière ligne, même
  sans retour à la ligne.

## Pagineur

Sur un terminal POSIX et sur les consoles en matériel nu
(`common/pager.fs`), la sortie d'une ligne tapée à l'invite s'arrête à
chaque écran avec `-- more --`: espace pour la page suivante, Entrée
pour une ligne, `q` ou Échap pour arrêter.

* Actif par défaut. `pager-off` et `pager-on` le basculent; mettez
  `pager-off` dans `autoexec.fs` pour le garder éteint.
* Inactif sur un tube, pendant l'inclusion d'un fichier, dans un
  programme qui lit les touches, ou dans la console SDL.
* Les lignes plus larges que l'écran comptent pour une seule. La fin
  d'une session telnet remet le `type` ordinaire.

## ed

`ed fichier.fs` (version POSIX, dans un terminal ou dans la fenêtre
`--gui`) ouvre ou crée un fichier texte. `ed` est dans la couche apps,
allumée au démarrage (voir [Couches](#couches)). Code:
`editors/editor.fs`, compilé au premier usage; tests:
`editors/editor_tests.fs`.

| Touches | Action |
|---|---|
| flèches, Début, Fin, Page préc., Page suiv., Suppr | déplacement et suppression |
| Ctrl+flèches, Ctrl+Début/Fin | par mot, début/fin du texte |
| Tab, Entrée | deux espaces; saut de ligne en gardant l'indentation |
| Maj+flèches, Ctrl+K | sélectionner (Ctrl+K commence et arrête une sélection) |
| Ctrl+C, Ctrl+X, Ctrl+V | copier, couper, coller |
| Ctrl+Z, Ctrl+Y | annuler, rétablir |
| Ctrl+F, Ctrl+N ou F3 | chercher, suivant |
| Ctrl+G | aller à la ligne |
| Ctrl+S, Ctrl+Q | enregistrer, quitter (deux fois si le texte a changé) |
| Ctrl+T | thème de couleurs suivant |

Les fichiers `.fs`, `.fth` et `.4th` sont colorés (commentaires,
chaînes, mots du langage, nombres, le nom après `:`) dans un terminal
avec couleurs. Thèmes: `default`, `colorforth` (définitions en rouge,
mots en vert), `light`, `solarized`, `mono`. Le thème est gardé dans
`editor.ini` à côté de `lugforth.ini`, au format des fichiers ini de
WrithDeck (voir [writhdeck.ini](#writhdeckini)); les clés qu'il contient
aussi (`limit_width`, `word_goal`, `wrap`) sont celles de `writhdeck`,
qui les lit une fois s'il n'a pas encore de `writhdeck.ini`. Sur les
cartes (Pi, PC) il est à la racine du disque.

## writhdeck

`writhdeck fichier.t2t` (couche apps, comme `ed`) est le même éditeur
pour écrire, d'après
[WrithDeck](https://github.com/luginf/writhdeck)
(`editors/writhdeck.fs`, construit sur `editor.fs`: les deux fichiers
sont nécessaires). Les lignes sont repliées dans une colonne centrée;
txt2tags et Markdown sont colorés (titres, listes, `**gras**`,
`//italique//`, `__souligné__`, commentaires `%`). La barre d'état
montre les mots, les mots de la session et la progression vers
l'objectif du jour.

Menu Échap:

| Touche | Action |
|---|---|
| `w` | repli des lignes |
| `f` | focus: atténue tous les paragraphes sauf le courant, la ligne reste au milieu |
| `h` | Hemingway: ni suppression ni retour en arrière |
| `t` | minuteur, chronomètre ou compte à rebours |
| `o` | plan (table des matières) des titres |
| `v` | occurrences des mots, les plus utilisés d'abord |
| `s` | statistiques |
| `r` | tout remplacer |
| `g` | objectif du jour |
| `a` | enregistrement automatique |
| `+` `-` | largeur |
| `c` | thème de couleurs |
| `q` | quitter |
| `?` | aide |

Ctrl+Y rétablit. Ctrl+O enregistre et retourne au navigateur de
fichiers, où `writhdeck` seul démarre: Entrée ouvre, `n` nouveau, `/`
filtre, `r` renomme, `d` supprime, `b` sauvegarde.

### writhdeck.ini

Les réglages sont dans `writhdeck.ini`, au format de
[WrithDeck](https://github.com/luginf/writhdeck) (le programme Tcl):
lignes `clé = valeur`, titres `[editor]`, `[behaviour]` et `[misc]`
(ignorés à la lecture), `#` ou `%` pour les commentaires (seuls sur une
ligne, ou après un blanc), `yes`/`no` pour les booléens. Seules les clés
que cet éditeur utilise sont écrites. Le fichier est lu à chaque
ouverture d'un texte et réécrit quand un réglage change dans le menu
Échap. Ce n'est **pas** le fichier du programme Tcl
(`~/Documents/writhdeck/writhdeck.ini`): il se trouve à côté de
`lugforth.ini` (`~/.config/lugforth`, ou `LUGFORTH_HOME`), et à la
racine du disque sur le Pi et le PC. Comme dans WrithDeck, un fichier
nommé `writhdec.ini`, `writhd.ini`, `wrid.ini` ou `writhdeck.ini` dans
le dossier courant l'emporte (le premier trouvé, dans cet ordre). À
défaut, l'`editor.ini` des versions plus anciennes est lu une fois.

| Clé | Défaut | Signification |
|---|---|---|
| `scheme` | `default` | `default`, `colorforth`, `light`, `solarized`, `mono` (propres à cet éditeur, pas ceux de Tcl) |
| `limit_width` | `72` | colonnes de la colonne de texte centrée (30 à 300) |
| `wrap` | `yes` | lignes repliées en douceur dans cette colonne (cet éditeur seulement) |
| `hemingway_mode` | `no` | démarrer en mode Hemingway |
| `word_goal` | `500` | objectif du jour en mots, `0` pour aucun |
| `bar` | `yes` | barre d'état; `no` la cache, un message s'y affiche quand même |
| `help_bar` | `Esc: menu` | texte du jeton `help_bar` quand il n'y a pas de message |
| `status_left`, `status_center`, `status_right` | voir plus bas | les jetons de chaque zone de la barre d'état |
| `autosave_enabled` | `no` | enregistrement automatique (le défaut de Tcl est `yes`) |
| `autosave_interval` | `1` | minutes entre deux enregistrements automatiques (1 à 60) |

La barre d'état a trois zones, chacune une liste de jetons séparés par
des blancs. Le défaut est
`status_left = filename dirty words session goal timer modes help_bar`,
les deux autres vides. `filename` `dirty` `words` `goal` `timer`
`help_bar` et `space` sont les jetons de WrithDeck. `session` (mots
écrits depuis l'ouverture du texte) et `modes` (`[focus]`, `[hem]`,
`[auto]`) sont propres à cet éditeur; les autres jetons de WrithDeck
(`ln`, `col`, `chars`, `clock`...) ne sont pas implémentés, et tout mot
inconnu est affiché tel quel. Pour cacher l'objectif, retirez `goal` de
la liste, ou mettez `word_goal = 0`. Un message (`Wrap on`,
`Autosaved`...) s'affiche à la place de `help_bar`, ou après la zone de
droite s'il n'y en a pas. Exemple, le nom à gauche, les mots au milieu,
l'objectif à droite:

```
status_left   = filename dirty
status_center = words
status_right  = goal help_bar
```

## Les primitives en Forth

Les primitives de Lugforth sont écrites en C. La plupart peuvent aussi se
lire, et s'exécuter, en Forth, pour voir de quoi elles sont faites :

    lib-needs didactic
    primitives-forth
    see *
    : carre dup * ;
    7 carre .
    primitives-c

Après `primitives-forth`, ce que vous tapez et compilez utilise les
versions Forth : `see *` montre une multiplication faite de décalages et
d'additions, et `carre` l'appelle. `primitives-c` revient à celles en C.
Les mots compilés avant ne changent pas, `DO` et les boucles restent en
C, et une version Forth peut encore appeler la version C d'un mot défini
après elle dans la bibliothèque. C'est beaucoup plus lent : pour
apprendre. Toutes les primitives, avec leur code C, sont dans
[PRIMITIVES_fr.md](PRIMITIVES_fr.md).

Les mêmes mots avant et après (les `ok` sont omis) :

    > : square dup * ;
    > see *
    Primitive * written in C:
      tos *= *sp--
    > see nip
    Primitive nip written in C:
      NIP

    > primitives-forth
    > see *
    : *
        0 -rot BEGIN
            DUP
        WHILE
            DUP 1 AND IF
                >R SWAP OVER + SWAP R>
            THEN
            1 RSHIFT >R DUP + R>
        REPEAT
        2drop
    ;
    > see nip
    : nip
        SWAP DROP
    ;
    > : square2 dup * ;
    > see square
    : square
        DUP *
    ;
    > see square2
    : square2
        DUP *
    ;
    > 7 square . 7 square2 .
    49 49  ok

    > primitives-c
    > see *
    Primitive * written in C:
      tos *= *sp--

`see square` et `see square2` montrent tous deux `DUP *`, mais ils ne
sont pas pareils : `square` appelle le `*` en C, `square2` celui en
Forth. Les deux donnent 49 pour 7 ; un mot garde ce avec quoi il a été
compilé.

Des 222 mots en C de `lugforth`, 96 sont redéfinis ainsi. Ces 98
n'ont pas de version Forth et restent en C :

| groupe | mots |
|---|---|
| Rien | `NOP` |
| Tests et calcul | `0= 0< U< + U/MOD */MOD` |
| Bits | `AND OR XOR LSHIFT RSHIFT ARSHIFT` |
| Pile de données | `DUP SWAP OVER DROP` |
| Mémoire | `@ ! C@ C! W! L! SW@ UW@ SL@ UL@` |
| Pile de retour | `SP@ SP! RP@ RP! >R R> R@` |
| Exécution | `EXECUTE BRANCH 0BRANCH DONEXT DOLIT DOSET DOCOL DOCON DOVAR DOCREATE DODOES ALITERAL` |
| Dictionnaire | `CELL LONG-SIZE (FIND)` |
| Interpréteur et définitions | `PARSE S>NUMBER? CREATE DOES> IMMEDIATE >BODY 'SYS YIELD : ; EXIT EVALUATE1 'builtins` |
| Petits nombres | `0 1 -1` |
| Flottants : pile et mémoire | `DOFLIT FP@ FP! SF@ SF! FDUP FDROP FOVER FSWAP FROT` |
| Flottants : calcul et tests | `FNEGATE F0< F0= F= F< F+ F* F/ S>F F>S S>FLOAT? SFLOAT` |
| Flottants : fonctions | `FSIN FCOS FSINCOS FATAN2 F** FLOOR FEXP FLN FABS FMIN FMAX` |

28 autres restent en C : 24 tiennent au système (17 pour appeler des
fonctions C, 5 constantes de l'hôte, `DLSYM`, `errno`), et `(do)`
`(?do)` `(loop)` `(+loop)`, dont seule la version web exécute la version
Forth. Sans version Forth ne veut pas dire impossible à écrire :
`ports/tiny` écrit `dup`, `swap`, `drop`, `and`, `or`, `c@` et `c!` en
Forth à partir de 8 primitives, et c'est beaucoup plus lent (voir
[dev/PERFORMANCE_fr.md](dev/PERFORMANCE_fr.md)).

## Blocs

Avant les fichiers, Forth gardait ses sources dans des **blocs**: 1024
caractères, montrés en 16 lignes de 64. Lugforth les a sur toutes les
versions qui ont des fichiers (PC, Windows, Raspberry Pi, PC UEFI,
ESP32; code `common/blocks.fs`, venu d'uEforth). Un fichier de blocs
est un fichier ordinaire de blocs de 1024 octets numérotés à partir de
0. Dans Lugforth le 64e caractère de chaque ligne est un saut de ligne:
le fichier se lit aussi comme un texte, 63 caractères par ligne. Les
mots de blocs sont standard; `use` est dans la couche lugforth et
`blocks-editor` dans apps: `layers-all` d'abord à une invite sans elles.

| Mot | Action |
|---|---|
| `use nom` | choisit le fichier de blocs (créé s'il manque); sans lui, le premier mot de bloc ouvre `blocks.fb` dans le répertoire courant |
| `block ( n -- a )` | adresse des 1024 caractères du bloc n, lus dans le fichier |
| `buffer ( n -- a )` | pareil sans lire, pour le remplir en entier |
| `update` | le bloc en mémoire a changé: il est écrit avant d'en lire un autre |
| `save-buffers`, `flush` | l'écrit tout de suite; `flush` l'oublie aussi |
| `empty-buffers` | l'oublie sans l'écrire |
| `load ( n -- )`, `thru ( a b -- )` | interprète le bloc n, ou les blocs a à b, comme s'ils étaient tapés |
| `copy ( de vers -- )` | copie un bloc sur un autre |
| `list ( n -- )` | montre un bloc; `scr` garde son numéro |

Un seul bloc est en mémoire: une adresse donnée par `block` vaut
jusqu'à la lecture d'un autre bloc. Un bloc ne peut donc pas en
charger un autre par `load` (le texte en cours de lecture est
remplacé): lancez `thru` à l'invite ou depuis un fichier. Lire un bloc
au-delà de la fin allonge le fichier.

L'éditeur de lignes d'uEforth travaille sur le dernier bloc listé,
après `editor` (`forth` en sort): `l` le liste à nouveau, `n` / `p`
passent au suivant / précédent, `3 r texte` remplace la ligne 3,
`3 a texte` insère une ligne à cet endroit, `3 d` la supprime, `3 e`
la vide, `wipe` vide le bloc.

```
> use squares.fb  1 list
> editor
> 0 r : square ( n -- n*n )  dup * ;
> 1 r : squares ( n -- )  1+ 1 ?do i square . loop ;
> flush forth
> 1 load  5 squares
1 4 9 16 25  ok
```

### blocks-editor

`blocks-editor` édite le dernier bloc listé, `blocks-editor 5` le bloc
5 du fichier choisi avec `use`, en plein écran: une ligne de titre
(numéro du bloc, blocs du fichier, insertion ou remplacement,
`modified`), les 16 lignes numérotées, une ligne de message et un
rappel des touches. Code: `lib/blocks_editor.fs`, lu au premier
usage; test: `python3 tools/blocks_editor_pty_test.py
out/posix/lugforth`.

| Touches | Action |
|---|---|
| flèches, Début, Fin (Ctrl+A, Ctrl+E), Tab | déplacement; Fin va après le dernier caractère de la ligne, Tab quatre places à droite |
| Entrée | début de la ligne suivante |
| Retour arrière, Suppr (Ctrl+D) | efface avant ou sous le curseur, la fin de la ligne revient à gauche |
| Inser, Ctrl+T | insertion ou remplacement (par défaut); insérer pousse la ligne à droite, son dernier caractère est perdu |
| Page préc., Page suiv. | bloc précédent, suivant |
| Ctrl+G | aller à un bloc: tapez son numéro, Entrée (Échap annule) |
| Ctrl+X, Ctrl+C, Ctrl+V | couper, copier la ligne; la coller au-dessus du curseur |
| Ctrl+N | insérer une ligne vide (la dernière ligne du bloc est perdue) |
| Ctrl+U | annuler les changements depuis la dernière écriture du bloc |
| Ctrl+S | enregistrer |
| Ctrl+L | enregistrer et charger le bloc (`load`), montrer ce qu'il affiche jusqu'à une touche |
| Ctrl+Q | enregistrer et quitter |

Les changements sont écrits par Ctrl+S, Ctrl+L, Ctrl+Q, ou quand un
autre bloc est affiché. Les mots définis par Ctrl+L restent après la
sortie. Les caractères sous l'espace s'affichent en espaces, ceux
au-delà de `~` en points; seul l'ASCII simple peut être tapé. Testé
dans un terminal (test pty) et sur le PC UEFI sous QEMU
(`make -C ports/efi test`); pas essayé dans la fenêtre `--gui`, sur le
Raspberry Pi, Windows ni l'ESP32.

## Exemples

`examples/` contient des jeux, des bancs d'essai et des démos; voir
[examples/README.md](../../examples/README.md).

| Programme | Quoi |
|---|---|
| `gfx_breakout.fs` | casse-briques |
| `gfx_roguelike.fs` | roguelike |
| `gfx_pacman.fs` | pac-man : quatre fantômes avec leur propre cible, dispersion et poursuite, super pastilles, tunnel, 3 vies ; flèches ou wasd, `p` pause ; aussi sur le web et sous DOS |
| `gfx_digger.fs` | digger : creuser la terre pour les émeraudes et l'or, sacs qui tombent, nobbins et hobbins, boule de feu, cerise ; flèches ou wasd, espace ou `f` tire, `p` pause ; aussi sur le web |
| `gfx_corridor.fs` | jeu de tir sur rails en 3D filaire : un canyon de tours vers un soleil rouge, piliers et barres à éviter, chasseurs à abattre ; flèches ou wasd, espace ou `f` tire, `p` pause ; aussi sur le web, avec des commandes tactiles sur téléphone: glisser pour voler (`gfx_corridor.html`) |
| `gfx_loderunner.fs` | un Lode Runner : or, échelles, cordes, gardes qui vous chassent, trous creusés dans les briques (cinq niveaux à nous, sprites dans `gfx_loderunner_sprites.fs`) ; flèches ou wasd, `z`/`x` creusent à gauche/droite, `p` pause, `m` le menu (difficulté facile, moyenne ou difficile ; les six touches sont modifiables), `k` abandonne une vie ; aussi sur le web, avec des boutons tactiles sur téléphone (`gfx_loderunner.html`, ou `terminal.html?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`) |
| `gfx_dungeon.fs` | un jeu de donjon en vue subjective (Dungeon Master, Captive, Bard's Tale) : vue en perspective case par case, trois niveaux de 20x20 (données dans `dungeon_levels.fs`, faites par `dungeon_gen.py`), clés et portes, escaliers, des rats aux liches qui vous chassent en temps réel, faim, potions, l'Amulette ; wasd déplacent, qe tournent, espace frappe, `h` potion, `m` carte, `v` passe en vue roguelike de dessus, `k` change les touches (préréglages QWERTY ou AZERTY) ; aussi sur le web (`?run=dungeon_levels.fs,gfx_dungeon.fs`) ; `gfx_dungeon_edit.fs` est son éditeur de niveaux (souris et clavier, vérification, test, sauvegarde ; POSIX seulement) |
| `gfx_tetris.fs`, `gfx_snake.fs`, `gfx_minesweeper.fs` | réécrits d'après les jeux de r3forth |
| `gfx_mastermind.fs` | mastermind: quatre couleurs sur six en dix essais, clavier ou souris |
| `chess/` | les échecs contre l'ordinateur, trois fois sur un même moteur écrit en Forth standard: `chess_console.fs` dans le terminal (coups tapés comme `e2e4`, mots standard seuls), `gfx_chess.fs` avec SDL2 (souris, sons), `ui_chess.fs` dans une fenêtre native (`ui`, deux jeux de pièces: vectorielles ou en pixels); niveaux 1 à 6, toutes les règles sauf la répétition (README dans le dossier) |
| `draughts/` | le jeu de dames sur 10x10 aux règles françaises (internationales) contre l'ordinateur, des mêmes trois façons sur un moteur en Forth standard: `draughts_console.fs` (coups tapés comme `32-28`), `gfx_draughts.fs`, `ui_draughts.fs`; prise obligatoire et majoritaire, dames volantes (README dans le dossier) |
| `qaranta/` | QARANTA, le jeu de Steve Gardner (règles CC BY-NC 4.0) : quatre pièces chacun qui glissent selon la forme de leurs coins, chaque case quittée s'effondre, 7 coups par pièce, qui ne peut plus jouer perd ; un moteur en Forth standard, la fenêtre `ui_qaranta.fs` (dans le navigateur aussi) contre l'ordinateur (README dans le dossier) |
| `gfx_3d.fs` | fils de fer qui tournent |
| `gfx_sprited.fs` | éditeur de sprites (avec `gfx_spr.fs`, les mots de sprites; POSIX): dessine les sprites de `gfx_digger_sprites.fs` (ou de tout fichier de sprites, `o` en ouvre un autre) et les sauvegarde |
| `gfx_2048.fs` | tuiles coulissantes; `--no-anim` coupe l'animation |
| `2048.fs` | 2048 dans le terminal |
| `zmachine.fs` | interpréteur de Z-machine en un seul fichier: joue les histoires Infocom et Inform (`.z3 .z4 .z5 .z8`), `zplay story.z5` (essayez `lugforth examples/games/zmachine.fs examples/games/zmachine/cave.z5`, ou `cave_fr.z5` en français); aussi sous gforth (`ports/gforth/zmachine-gforth.fs`) |
| `fm/gfx_fm.fs` | synthétiseur FM, clavier MIDI sous Linux et dans le navigateur |
| `inference/` | petit moteur d'inférence à règles, README en anglais et en français, Makefile avec des scénarios |
| `lessons/` | les 18 leçons du Dr C. H. Ting (hello, le grand F, les boucles, un poème, la monnaie, les températures, un calendrier, les sinus, les racines carrées, les bases, la table ASCII, les nombres au hasard, les tableaux, `create does>`), en Forth standard |

Licences: 2048, 3d et le moteur d'inférence sont des portages de projets
de Marc Petremann ([eForth
Windows](https://github.com/MPETREMANN11/eForth-Windows), GPL); tetris,
snake et minesweeper suivent [r3forth](https://github.com/phreda4/r3) de
Pablo Hugo Reda (MIT, le code de Lugforth est réécrit). Le reste du
dépôt est sous Apache 2.0. Voir [NOTICE](../../NOTICE).

Tests: `make -C examples test-ports` lance les tests de logique,
`make -C examples smoke` charge chaque exemple SDL2 sans écran.

## Varvara: exécuter des ROMs Uxn

`examples/system/varvara/` est une machine virtuelle
[Uxn/Varvara](https://100r.co/site/uxn.html) écrite en Lugforth.

* `lugforth examples/system/varvara/varvara.fs programme.rom` exécute
  une ROM dans une fenêtre SDL2, comme `uxnemu` (Screen, Controller,
  Mouse, Datetime, Audio, File, entrée Console). F1 zoom, F3 capture
  d'écran, F4 redémarrage; on peut déposer une ROM sur la fenêtre. Sans
  ROM, elle montre un écran d'utilisation.
* `uxncli.fs` exécute une ROM dans le terminal, comme `uxncli`.
* `launch.fs` est un lanceur avec options: `-c` terminal, `-z` zoom,
  `-s LxH` taille de l'écran, `--no-mouse`, `-q`, et des jetons pour
  writhdeck-uxn.
* `uxntal.fs` est un assembleur Uxntal, comme `uxnasm`: `lugforth
  examples/system/varvara/uxntal.fs in.tal out.rom` donne la même ROM
  octet pour octet.

Le test des opcodes de la version d'origine (`opctest.rom`) passe. C'est
environ 60 fois plus lent que l'uxn en C, donc cela convient aux ROMs
qui attendent surtout des événements. Voir
`examples/system/varvara/README.md`.

## Plusieurs terminaux (Alt+F1 à Alt+F4)

Sur les ports en matériel nu (rpi et efi, pas le bureau) `Alt+F2` ouvre
un deuxième terminal: un autre Forth, avec son propre dictionnaire, ses
piles et son écran, pendant que le premier continue de tourner. `Alt+F1`
revient au premier, `Alt+F3` et `Alt+F4` ouvrent un troisième et un
quatrième. `n term` fait la même chose au clavier (Alt+Fn peut être pris
par l'hôte ou le micrologiciel), `terminal` donne le numéro de celui-ci
et `terminals` combien sont ouverts. `bye` dans un terminal autre que le
premier le ferme (dans le premier il éteint).

Un programme peut donc tourner dans un terminal pendant que le manuel
(`cat MANUAL.md`) ou un éditeur est ouvert dans un autre. Les terminaux
se relaient à chaque `pause` (attente d'une touche, `ms` et l'attente
d'image des jeux le font): un calcul qui ne fait jamais de pause bloque
les autres. Un programme qui a l'écran le garde pendant qu'un autre
terminal est montré et le retrouve, redessiné, au retour. Le clavier, la
souris et la ligne série sont ceux du terminal affiché; les fichiers et
le son sont partagés. Un terminal après le premier a un tas de 32 Mo, et
n'exécute pas `autoexec.fs`.

## Matériel nu

### Raspberry Pi et QEMU (`ports/rpi`)

Lugforth tourne sans système d'exploitation sur ARM 64 bits: QEMU `virt`
et `raspi3b` (qui tournent sur un PC Linux x86_64), un Raspberry Pi 3,
et un Pi 4 (écrit à l'aveugle). La console est la ligne série. Les mots
`gfx` sont là: écran, texte, images, clavier et souris, bips et airs
ABC. Les fichiers sont sur la carte SD (FAT12/16/32): `include`, `ls`,
et un `autoexec.fs` exécuté au démarrage.
`examples/games/gfx_breakout.fs` et `gfx_roguelike.fs` tournent sans
changement.

```
sudo apt install gcc-aarch64-linux-gnu picolibc-aarch64-linux-gnu qemu-system-arm
make -C ports/rpi run                   # l'invite, sous QEMU virt
make -C ports/rpi roguelike BOARD=virt  # une fenêtre QEMU, avec le son
make -C ports/rpi test                  # démarre les deux machines et vérifie 121 choses
```

Ce qui marche où, ce qui est testé, ce qui demande une vraie carte:
[ports/rpi/README.md](../../ports/rpi/README.md).

### PC x86-64, UEFI (`ports/efi`)

Une application UEFI, `EFI/BOOT/BOOTX64.EFI` sur une clé USB FAT32,
lancée par le micrologiciel (Secure Boot désactivé, puis le menu de
démarrage ponctuel du micrologiciel, F12 sur beaucoup de PC). Elle
utilise l'écran, le clavier et les fichiers du micrologiciel: console à
l'écran, mots `gfx`, `include` et éditeurs depuis la clé. Son par Intel
HD Audio (essayé seulement sous QEMU), pas de souris.

```
sudo apt install gnu-efi ovmf qemu-system-x86 dosfstools mtools
make -C ports/efi usb     # out/efi/usb.img, à copier avec dd sur une clé
make -C ports/efi run     # la même image sous QEMU avec OVMF
make -C ports/efi test    # 129 vérifications sous QEMU
```

Plusieurs clés: `volumes` liste les volumes FAT (`*` marque celui en
usage), `n mount` en fait le disque de `include`, `ls`, `cd`; une clé
branchée après le démarrage est trouvée. Voir le README du port.

Autres systèmes de fichiers (exFAT, ext2/3/4, NTFS...): le micrologiciel
ne lit que le FAT, mais des pilotes UEFI de systèmes de fichiers peuvent
être chargés depuis la clé. Copiez les pilotes x64 d'
[EfiFs](https://github.com/pbatard/efifs/releases) (GPL, ne fait pas
partie de lugforth) dans `EFI/drivers/` sur la clé: `exfat_x64.efi` pour
exFAT, `ext2_x64.efi` pour ext2, ext3 et ext4. Puis:

```
include drivers.fs   \ charge chaque .efi de /EFI/drivers/, puis montre les volumes
2 mount ls           \ un volume ext4 ou exFAT, maintenant dans la liste
0 mount              \ retour à la clé
```

`drivers.fs` (sur la clé faite par `make usb`) n'est pas exécuté au
démarrage: ajoutez la ligne `include drivers.fs` à `autoexec.fs` pour
avoir les pilotes à chaque fois. Ils ne font que lire: `include`, `cat`,
`ls` marchent sur ces volumes, écrire un fichier échoue. Un pilote à la
main: `s" /EFI/drivers/ext2_x64.efi" pc load-driver . forth` (0 chargé,
-1 fichier non lu, -2 refusé par le micrologiciel: pas une image UEFI
x64 ou Secure Boot actif, -3 son démarrage a échoué). La clé elle-même
reste en FAT32.

Voir [ports/efi/README.md](../../ports/efi/README.md).

## DOS

`ports/dos` construit `lugforth.exe` pour DOS avec le compilateur croisé
DJGPP: un programme en mode protégé 32 bits pour un 386 ou mieux, avec
environ 5 Mo de mémoire et un hôte DPMI. L'invite en mode texte, les
fichiers, et les mots `gfx`: le graphisme dans un mode VESA, le clavier
et la souris, le son d'une Sound Blaster 16; les jeux de
`examples/games` tournent donc.

```
make -C ports/dos djgpp      # installe le compilateur croisé DJGPP (pas de paquet Debian)
make -C ports/dos            # out/dos/lugforth.exe
make -C ports/dos hdpmi      # out/dos/HDPMI32.EXE, un hôte DPMI
make -C ports/dos stage      # out/dos/disk: le programme, exemples, éditeurs
make -C ports/dos run        # dans DOSBox, sur out/dos/disk
make -C ports/dos test       # 38 vérifications dans DOSBox
```

DOSBox n'a pas d'hôte DPMI: lancez `hdpmi32 -r` une fois, puis
`lugforth`. Sur un vrai DOS, `CWSDPMI.EXE` à côté de `lugforth.exe`
suffit. L'édition de ligne, le pagineur, les blocs et `blocks-editor`
marchent sur l'écran texte sans ANSI.SYS; `cd`, `pwd`, `md`, `rd`, `ls`
et les mots de fichiers utilisent les disques de DOS (noms en 8.3 sauf
si DOS a les noms longs). `autoexec.fs` du répertoire courant s'exécute
au démarrage. `lugforth < in.txt > out.txt` exécute les lignes d'un
fichier. Ctrl+Pause arrête un mot en cours. `screen` prend le plus petit
mode VESA de 32 bits qui contient l'écran et son zoom; `close-screen`
rend le mode texte. Le son demande une Sound Blaster 16 (la variable
`BLASTER`, que DOSBox définit). Copiez le dossier `out/dos/disk` sur le
disque DOS: ses noms sont coupés en 8.3 comme DOS les coupe, si bien que
`include games/gfx_breakout.fs` marche sans noms longs; `ed` et
`writhdeck` viennent de son LIB. `lugforth prog.fs` inclut le fichier au
démarrage. Essayé dans DOSBox et DOSBox-X. Voir
[ports/dos/README.md](../../ports/dos/README.md).

## ESP32

Le build ESP32 est ESP32forth avec les ajouts de Lugforth (morceaux
ABC, un petit éditeur). `ninja esp32` fabrique
`out/esp32/ESP32forth/ESP32forth.ino` : ouvrez-le dans l'IDE Arduino,
choisissez la carte et, dans Outils, un schéma de partition avec SPIFFS
(« Default 4MB with spiffs »), compilez et téléversez. L'invite est sur
la liaison série à 115200 bauds : le moniteur série de l'IDE suffit,
mais `ed` demande minicom, picocom ou screen. Notes sur les fichiers,
l'éditeur et la musique, avec les commandes à essayer ; écrites pour
un ESP32-C3 et essayées dessus, sauf mention contraire.

### Des fichiers qui survivent à un reset

La flash contient un système de fichiers (SPIFFS), monté sur `/spiffs`
à chaque démarrage et formaté par le premier. Téléverser un nouveau
programme depuis l'IDE le conserve (sauf si « Erase All Flash Before
Sketch Upload » est coché, ou si le schéma de partition change).

```
> s" /spiffs/t.txt" w/o create-file throw  dup s" bonjour" rot write-file throw  close-file drop
> ls /spiffs
t.txt
> cat /spiffs/t.txt
bonjour
> s" /spiffs/t.txt" delete-file drop
> also SPIFFS SPIFFS.totalBytes . SPIFFS.usedBytes . previous
```

`/spiffs/autoexec.fs` est inclus à chaque démarrage (une touche dans
les 100 ms le saute). On inclut un fichier avec son chemin complet :
`include /spiffs/melody.fs`. L'invite lit 200 caractères par ligne au
plus, et `r~ ... ~` ne continue pas sur la ligne suivante quand on tape
(il le fait dans un fichier) : les textes longs vont dans un fichier.

### Envoyer des fichiers depuis le PC

`tools/esp32_put.py` (nom court de `tools/board_put.py`, que le Pico
utilise aussi, voir plus bas) envoie des fichiers par la liaison série,
moniteur série fermé (`pip install pyserial` une fois) :

```
$ tools/esp32_put.py /dev/ttyACM0 melody.fs canon.abc     # COM3 sous Windows
melody.fs [##############################] 100%
melody.fs: 412 bytes sent, the board reads 412
canon.abc: 230 bytes sent, the board reads 230
```

Chaque fichier arrive dans `/spiffs` sous son nom, un ancien du même
nom étant remplacé ; tous les octets passent (hexadécimal, 90 octets
par ligne, chaque ligne attendue), la barre de progression va au
terminal, et le dernier nombre est la taille relue par la carte.
`tools/esp32_put.py --print fichier` écrit les mêmes lignes Forth sur la
sortie standard, à coller dans un moniteur série. L'outil de l'IDE pour
les images SPIFFS marche aussi mais réécrit toute la partition.

### L'éditeur ed

L'ed des autres ports demande environ 140 Ko de tas pendant son
chargement et un C3 en a environ 70 Ko : l'ESP32 en a un petit,
`ports/esp32/miniedit.fs` (environ 6 Ko compilés), envoyé une fois :

```
$ tools/esp32_put.py /dev/ttyACM0 ports/esp32/miniedit.fs
> ed /spiffs/melody.fs
> 40 120 terminal-size        \ lignes, colonnes : 24 x 80 par défaut
```

Le premier `ed` inclut le fichier, qui redéfinit `ed`. Touches :
flèches, Début, Fin, PageHaut, PageBas, Suppr, Retour arrière, Entrée,
Tab (deux espaces) ; Ctrl+S (ou Ctrl+O) enregistre ; Ctrl+Q (ou Ctrl+X)
quitte, deux fois si le texte n'est pas enregistré ; Ctrl+A et Ctrl+E
vont au début et à la fin de la ligne, Ctrl+K efface jusqu'à sa fin. Le
fichier est en mémoire, plus 8 Ko, et enregistré en le réécrivant. À
lancer depuis minicom, pas depuis le moniteur série de l'IDE (pas de
codes d'échappement).

### Des morceaux ABC sur un buzzer

Un piézo passif se branche entre un GPIO et la masse (un buzzer actif
ne fait que biper). Sur le C3 prenez 0, 1, 3, 4, 5, 6, 7 ou 10 ; évitez
2, 8, 9 (broches de démarrage), 18, 19 (USB) et 11 à 17 (flash).

```
> esp32-abc               \ une fois par démarrage : charge le lecteur ABC (12 Ko)
> 4 buzzer                \ le piézo est sur le GPIO 4
> r~ X:1 K:C CDEF GABc ~ abc-play
```

`abc-play` mélange jusqu'à quatre notes à la fois (les voix `V:1`,
`V:2`... et les accords) par logiciel et envoie la somme sur la broche
en PWM ; une touche tapée sur la liaison série l'arrête. Le tempo et la
tonalité viennent des lignes `Q:` et `K:`. Un morceau plus long va dans
un fichier sur le PC, `canon.fs` :

```
esp32-abc
4 buzzer
: canon r~ X:1
L:1/4
Q:1/4=100
K:D
V:1
f2 e2|d2 c2|B2 A2|B2 c2|f2 e2|d2 c2|B2 A2|B2 c2|
V:2
z4 z4 f2 e2|d2 c2|B2 A2|B2 c2|f2 e2|d2 c2|
V:3
z4 z4 z4 z4 f2 e2|d2 c2|B2 A2|B2 c2|
V:4
D,2 A,2|B,2 F,2|G,2 D,2|G,2 A,2|D,2 A,2|B,2 F,2|G,2 D,2|G,2 A,2|
~ ;
canon abc-play
```

```
$ tools/esp32_put.py /dev/ttyACM0 canon.fs
> include /spiffs/canon.fs
```

Pour jouer un morceau stocké en texte ABC (`canon.abc`), lisez d'abord
le fichier en mémoire (ce mot a été essayé sur un Forth de PC, pas sur
une carte) :

```
variable sf
: slurp ( a n -- a' u )          \ tout le fichier en mémoire
  r/o open-file throw sf !
  sf @ file-size throw drop dup allocate throw
  swap 2dup sf @ read-file throw drop
  sf @ close-file drop ;
```
```
> s" /spiffs/canon.abc" slurp abc-play
```

Pour jouer un morceau à chaque démarrage, écrivez les trois lignes
`esp32-abc`, `4 buzzer` et `include /spiffs/canon.fs` dans
`autoexec.fs` et envoyez-le. `abc-arp` joue le même morceau à tour de
rôle, une note à la fois, si le mélange sonne mal. Le même fichier joué
sur un PC (`gfx-abc`, `abc-play`) fait maintenant aussi sonner les
voix ensemble. Détails :
[dev/PORTS_fr.md](dev/PORTS_fr.md) et
[ports/esp32/README.txt](../../ports/esp32/README.txt).

## Raspberry Pi Pico

La version Pico est un micrologiciel à part : les releases le livrent
dans `lugforth-<version>-pico.zip` (et `-pico2.zip` pour le Pico 2,
RP2350), et `ninja pico` le construit
(`out/pico/lugforth-pico/lugforth-pico.uf2`). Maintenir BOOTSEL en
branchant la carte, puis copier le fichier UF2 sur le disque qui
apparaît. L'invite est sur le port série USB (`/dev/ttyACM0` ; minicom,
picocom ou screen). Le dictionnaire est en RAM, 180 Ko de tas. Écrit
pour un Raspberry Pi Pico (RP2040) sur une Cytron Maker Pi Pico V1, où
le buzzer et la prise audio sont sur GP18 ; le son a été entendu là, les
fichiers ci-dessous n'ont été essayés que dans le simulateur
(`out/pico-sim/lugforth_pico_sim`).

### Des fichiers qui survivent au redémarrage

Le dernier Mo de la flash contient un petit système de fichiers. Les
mots habituels fonctionnent (`open-file`, `create-file`, `read-file`,
`write-file`, `close-file`, `delete-file`, `rename-file`, `include`),
ainsi que les commandes `ls`, `cat` et `rm` :

```
> s" t.txt" w/o create-file throw  dup s" hello" rot write-file throw  close-file drop
> ls
t.txt
> cat t.txt
hello
> include melody.fs
> rm t.txt
> pico ffs_free_sectors . forth     \ secteurs libres de 4 Ko : 253 si vide
```

À savoir avant de s'en servir :

- Les noms ont 23 caractères au plus, sans dossiers (un `/` initial est
  ignoré). 119 fichiers au plus, environ 1 Mo en tout. Un seul fichier
  est ouvert en écriture à la fois, 4 fichiers ouverts au plus.
- Un fichier est écrit dans des secteurs libres et le répertoire est
  écrit par `close-file` : une coupure de courant pendant l'écriture
  laisse l'ancien fichier tel qu'il était, et un fichier jamais fermé
  n'est jamais conservé.
- L'écriture est lente. Effacer et programmer un secteur de 4 Ko prend
  environ 50 ms, interruptions coupées : la console USB s'arrête un
  instant à chaque 4 Ko écrits. La lecture se fait directement dans la
  mémoire de la puce.
- La flash s'use, environ 100 000 effacements par secteur. Sauver un
  petit fichier efface 2 secteurs (ses données et le répertoire, qui
  alterne entre deux secteurs) : ne pas sauver à chaque touche.
- Charger un nouveau micrologiciel avec un fichier UF2 n'écrit que les
  secteurs du programme, donc les fichiers devraient rester (pas essayé
  sur une carte). Effacer toute la flash (`flash_nuke.uf2`,
  `picotool erase`) les supprime. Il n'y a pas d'`autoexec.fs` : un
  fichier cassé ne pourrait être retiré que de cette façon.
- Les blocs (`use`, `block`) ne marchent pas : `resize-file` n'accepte
  qu'une taille qui n'est pas plus grande.

### Envoyer des fichiers depuis le PC

```
$ tools/pico_put.py /dev/ttyACM0 melody.fs canon.abc
```

`tools/pico_put.py` et `tools/esp32_put.py` sont deux noms courts qui
appellent le même script, `tools/board_put.py` (il accepte aussi
`--pico` ou `--esp32`). Moniteur série fermé, `pip install pyserial` une
fois ; sur le Pico les noms n'ont pas de `/spiffs/`. Chaque fichier est
envoyé en hexadécimal, 90 octets par ligne, un ancien du même nom étant
remplacé. Pour lancer un programme sans le garder,
`tools/pico_evaluate.py fichier.fs` l'évalue tout de suite (un texte sur
plusieurs lignes, comme un morceau `r~ ... ~`, passe par le mot
`paste`). Les noms distinguent les deux métiers : `put` copie un fichier
dans la flash de la carte, `evaluate` (`tools/pico_evaluate.py`,
`tools/esp32_evaluate.py`, qui appellent `tools/board_evaluate.py`) tape
un programme à l'invite sans rien garder, donc un `include` ultérieur
échoue. Celui de l'ESP32 n'a pas de `paste` et envoie ligne par ligne ;
il n'a pas été essayé sur une carte.

### Morceaux ABC sur GP18

```
> pico-abc                  \ une fois par démarrage : charge le lecteur ABC (12 Ko)
> 18 buzzer                 \ la sortie est sur GP18
> r~ X:1 K:C CDEF GABc ~ abc-play
> 440 tone  0 tone          \ une note simple, puis le silence
```

`abc-play` mélange jusqu'à quatre notes à la fois (les voix `V:1`,
`V:2`... et les accords) par logiciel et écrit la somme comme niveau
d'un PWM de 8 bits ; une touche tapée sur la ligne série l'arrête.
`abc-arp` joue les notes à tour de rôle. Un morceau va dans un fichier
envoyé avec `pico_put.py`, puis `include canon.fs` (voir la section
ESP32 pour la forme de `canon.fs` ; les deux premières lignes sont
`pico-abc` et `18 buzzer`). Sur un Pico nu, mettre un piézo passif, ou
un petit haut-parleur avec une résistance, entre un GPIO et GND. Détails
: [dev/PORTS_fr.md](dev/PORTS_fr.md) et
[ports/pico/README.txt](../../ports/pico/README.txt). Sur le Pico le
mélange est fait en C par une interruption du minuteur à 31250
échantillons par seconde et chaque note s'éteint doucement pendant
qu'elle sonne : `90 abc-decay` règle de combien (0 à 256), `0 abc-decay`
donne un volume plat.

### Musique aléatoire, avec un bouton

`examples/music/abc_random.fs` fait un nouveau morceau à chaque fois :
12 mesures dans une tonalité tirée au sort, la mélodie (voix 1) étant un
arpège de l'accord de chaque mesure, l'accompagnement (voix 2) des
accords plaqués, une ligne de basse ou un contrepoint contre la mélodie.
Le morceau se répète jusqu'à ce qu'on en demande un autre. Sur un Pico
avec un bouton entre GP20 et la masse (la résistance de rappel interne
est utilisée) :

```
$ tools/pico_put.py /dev/ttyACM0 examples/music/abc_random.fs
> pico-abc
> 18 buzzer
> include abc_random.fs
> 20 music-button
> random-music
tune 296102114
```

Le bouton lance un autre morceau ; une touche tapée sur la liaison série
termine `random-music`. Le nombre est la graine du morceau : `296102114
music-seed` rejoue ce morceau (puis d'autres après un appui sur le
bouton), et `296102114 rand-seed ! new-tune type` l'écrit en texte ABC,
à garder dans un fichier ou à jouer avec `abc-play`. Ne pas fixer la
graine puis appeler `random-music` : il mélange l'horloge à la graine
pour donner un nouveau morceau à chaque fois. Sur un ESP32 c'est pareil
avec `esp32-abc`, `4 buzzer` et `5 music-button` (un bouton sur le GPIO
5). Sur un PC (`gfx-abc` d'abord, puis `include
examples/music/abc_random.fs`) il n'y a pas de bouton : une touche
quelconque donne un autre morceau et Ctrl-C termine. La musique
n'utilise que des notes de la tonalité, en 4/4 et 3 phrases de 4
mesures, la dernière finissant sur V puis I. Un autre bouton ou capteur
peut arrêter un morceau : `' mon-test abc-halt-with` donne à `abc-play`
un mot qui rend vrai pour s'arrêter (par défaut, une touche sur la
liaison série). Pour garder un morceau dans un fichier : `296102114
rand-seed ! save-tune t1.abc` (puis `cat t1.abc` l'affiche sur un Pico,
et on peut le copier depuis le terminal). Dans le navigateur,
`demo/abc_random.html` (la démo du site) le joue avec WebAudio et dessine
la partition, avec le texte ABC et une case pour la graine ; ses
boutons (New tune, Play this seed, Stop) sont aussi ce qui permet au
navigateur d'un téléphone de démarrer le son.
`terminal.html?run=abc_random.fs,abc_random_web.fs` donne la version
console (une touche : un autre morceau). `save-tune` n'existe pas (pas
de fichiers) : on copie le texte ABC depuis la page.


## Compilation

```
sudo apt install ninja-build gcc-arm-none-eabi
git clone git@github.com:luginf/lugforth.git
cd lugforth
./configure.py
ninja
```

La sortie va dans `out/`: `posix`, `web`, `windows`, `esp32`,
`pico-ice`, `pages` (le site GitHub Pages, `tools/make_pages.py`), plus
des versions `*-sim` utilisées pour les tests. Une seule plateforme:
`ninja posix`, `ninja web`, `ninja win64`...

* `./configure.py -f` saute les composants les plus lents (web,
  windows).
* `ninja install` installe la version posix dans `/usr/bin`.
* ESP32: `ninja esp32-flash` (aussi `esp32s2-flash`, `esp32s3-flash`,
  `esp32c3-flash`, `esp32cam-flash`); mettez `PORT=com3` etc. pour
  choisir le port.

# Manuel de Lugforth

![](../images/lugforth_logo.png)

## Qu'est-ce que Lugforth?

Le Forth est un petit langage porteur d'une grande idée: on construit un
programme en définissant ses propres mots, les uns sur les autres, et on
essaie chacun aussitôt, à l'invite. Lugforth est un Forth moderne fait
pour apprendre et pour jouer: on tape `2 3 + .` et on obtient la
réponse, on tape `graphic` et on dessine, on tape `440 300 beep` et on
entend une note.

Il tourne partout de la même façon: sur un PC (Linux, Windows, macOS),
dans un navigateur web, sur un téléphone Android, et sur des cartes
comme le Raspberry Pi, le Raspberry Pi Pico et l'ESP32. Ce qu'on apprend
sur l'un sert sur les autres, et un programme écrit sur le PC tourne le
plus souvent tel quel sur le reste.

Lugforth est un logiciel libre (Apache 2.0). C'est un fork d'ueForth, de
Brad Nelson, à cellules de 64 bits, qui ignore la casse: `DUP`, `dup` et
`Dup` sont le même mot.

## Comment lire ce manuel

* **Démarrage rapide** met Lugforth en marche sur votre machine.
* **Apprendre** (chapitres 1 à 10) est un tutoriel. Commencez au
  chapitre 1 et tapez chaque exemple; aucune connaissance préalable du
  Forth n'est nécessaire.
* **Lugforth à l'œuvre** (chapitres 11 à 15) montre ce que le système
  fait au-delà du langage: l'invite et les éditeurs, le dessin et le
  son, les fenêtres et la 3D, les cartes. Chaque chapitre se lit seul:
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
de rien: ouvrez <https://luginf.github.io/lugforth/> et prenez la page
du terminal.

| Vous avez | Faites ceci |
|---|---|
| Linux | Téléchargez l'AppImage, rendez-la exécutable (`chmod +x`) et lancez-la: depuis un terminal vous obtenez l'invite, un double clic ouvre la fenêtre console. Ou prenez l'archive et lancez `lugforth`. |
| Windows | Décompressez l'archive `windows-x64` et lancez `lugforth.exe`, ou double-cliquez `lugforth-gui.bat` pour la fenêtre console. Lancez-le depuis son propre dossier. |
| macOS | Décompressez l'archive `macos`; la première fois, clic droit puis Ouvrir. Les graphismes demandent `brew install sdl2 sdl2_ttf`. |
| Android | Installez l'APK. Son écran d'accueil propose trois versions: le terminal (web), les jeux SDL2 et les fenêtres natives. |
| Un navigateur | Ouvrez le site ci-dessus: rien à installer, la même invite, et les jeux tournent dans la page. |
| un Raspberry Pi, un PC, un Pico, un ESP32, DOS | Voir le [chapitre 15](#15-au-delà-du-pc). |
| les sources | `git clone https://github.com/luginf/lugforth`, puis `python3 configure.py && ninja posix`; le programme est `out/posix/lugforth`. |

Lancez `lugforth`. Une bannière, puis l'invite `>`. Tapez ceci et
appuyez sur Entrée:

```
> 2 3 + .
5  ok
> : hello ." Bonjour, Forth!" cr ;
> hello
Bonjour, Forth!
```

Si cela marche, vous êtes prêt pour le chapitre 1. Le dossier
`examples`, à côté du programme, contient des jeux et des démonstrations
à lire et à lancer plus tard: `lugforth examples/games/gfx_snake.fs`
joue à Snake.

# Apprendre

Conventions: ce que vous tapez suit l'invite `>`; la réponse de Lugforth
est sur la ligne suivante ou après votre saisie. La casse n'a pas
d'importance: `DUP`, `dup` et `Dup` sont le même mot. Les mots sont
séparés par des espaces, et presque tout ce qui n'est pas un espace peut
faire partie d'un nom de mot.

## 1. Premiers pas

Lancez `lugforth` (voir le [Démarrage rapide](#démarrage-rapide)).
Vous obtenez une bannière et l'invite:

```
Lugforth v2026.12.19.15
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
`layers-all` les allume toutes (voir [Les couches en
bref](#les-couches-en-bref)).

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
> `for` (avec `layers-all`: il est dans la couche lugforth) et leurs >
partenaires fonctionnent aussi tapés à l'invite, au > niveau supérieur
d'un fichier ou dans une chaîne passée à > `evaluate`: `3 0 do i . loop`
affiche `0 1 2`, `1 if ." yes" then` affiche `yes`. La structure est >
compilée dans un mot anonyme temporaire, exécutée dès qu'elle est >
fermée (`loop`, `then`, `until`...), puis oubliée. Elle peut s'étendre >
sur plusieurs lignes, et les éléments laissés sur la pile avant elle >
restent disponibles. Une structure encore ouverte quand une erreur >
survient est abandonnée; la suivante repart de zéro. >
(`common/interpret_control.fs`.)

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

**La suite.** Les chapitres 11 à 15 montrent le reste de Lugforth: les
éditeurs, le dessin et le son, les jeux, les fenêtres et la 3D, et les
petites cartes. Lisez `examples/games/gfx_snake.fs`, le jeu le plus
court, puis `gfx_tetris.fs` et `gfx_breakout.fs`. `ed` et `writhdeck`
sont aussi écrits en Forth, dans `ports/posix/`: les lire montre les
mêmes mots à plus grande échelle. La dernière partie de ce manuel liste
chaque mot. Pour aller plus loin, les livres classiques sont *Starting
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

# Lugforth à l'œuvre

Le tutoriel a enseigné le langage. Ces chapitres montrent ce que
Lugforth ajoute autour. Ils sont indépendants: lisez celui dont vous
avez besoin.

## 11. L'invite et ses commodités

**Éditer une ligne.** Dans un terminal, dans la fenêtre console et sur
les cartes, la ligne tapée peut être corrigée: les flèches, Début et Fin
déplacent le curseur, Haut et Bas rappellent les 64 dernières lignes,
Ctrl+A et Ctrl+E vont au début et à la fin de la ligne. **Tab complète**
un mot, et après `include` il complète un nom de fichier.

**Sorties longues.** Une commande qui affiche beaucoup s'arrête à chaque
écran sur `-- more --`: espace montre la page suivante, Entrée une
ligne, `q` arrête. `pager-off` supprime cet arrêt.

**Lancer un fichier.** `lugforth jeu.fs` charge un fichier et vous
laisse à l'invite; `lugforth -e "1 2 + . cr bye"` exécute une ligne et
s'arrête. À l'invite, `include jeu.fs` charge un fichier, et `needs
jeu.fs` ne le charge qu'une fois.

**La fenêtre console.** `lugforth --gui` ouvre l'invite dans une
fenêtre, avec une police TrueType, la souris, le copier-coller, et un
menu derrière le bouton en haut à droite (ou F10): les exemples, la
taille du texte, les couleurs, les polices. Ctrl+ et Ctrl- changent la
taille, Alt+Entrée passe en plein écran. Sur Android et dans le
navigateur, la console est déjà une fenêtre.

**Ligne de commande.** `lugforth --help` liste les options: `lugforth
fichier.fs` exécute un fichier, `lugforth -e mots...` exécute des mots,
`lugforth --gui [fichier.fs]` ouvre la fenêtre console. `--zoom 150`
(en premier sur la ligne, ou la variable `LUGFORTH_ZOOM=150`) montre
chaque fenêtre SDL2 à 150 pour cent de sa taille (50 à 400): celle de la
console aussi, dont le texte grandit alors avec elle, sauf si une taille
a été choisie dans le menu View. `window-zoom` contient ce pourcentage.

**S'y retrouver.** `info` montre la bannière et une courte aide, `words`
liste les mots, `see nom` montre comment un mot est écrit. La référence
de tous les mots est la dernière partie de ce manuel.

### Les couches en bref

Lugforth garde les mots de la norme Forth 2012 à part des siens. Une
invite nue connaît les mots standard (`forth`), les commandes de
fichiers (`shell`: `ls`, `cd`, `cat`...) et les programmes (`apps`:
`ed`, `writhdeck`, `gfx`, `ui`...). Les extensions pour les programmes
(`{ locales }`, chaînes `r|`, tâches...) sont à une commande de là:

```
> layers          \ les couches et les autres vocabulaires
> layers-all      \ allumer toutes les couches
> layers-base     \ les mots standard seulement
```

Un fichier chargé par `include` voit toujours toutes les couches: un
programme n'a donc jamais à s'en occuper.

### Bibliothèques

Quelques grosses bibliothèques ne sont pas intégrées: ce sont des
fichiers du dossier `lib`, lus au besoin. La plupart se chargent
d'elles- mêmes quand on appelle leur mot (`writhdeck`, `opengl`,
`gfx-tic80`). Pour les autres: `lib-needs httpd.fs` charge un petit
serveur web, `lib-needs telnetd.fs` un serveur Telnet, `lib-needs
pthreads.fs` des fils d'exécution sur plusieurs cœurs.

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

`writhdeck notes.md` est le même éditeur tourné vers l'écriture: le
texte est replié dans une colonne centrée, Markdown et txt2tags sont
colorés, et la barre d'état compte vos mots et votre progression vers un
objectif quotidien. La touche Échap ouvre son menu: mode concentration
(seul le paragraphe courant est clair), mode Hemingway (pas de retour en
arrière), minuterie, plan des titres, statistiques, remplacement,
sauvegarde automatique. `writhdeck` seul montre un navigateur de
fichiers.

### Blocs

La plus ancienne façon de garder du source Forth est le **bloc**: 1024
caractères dans un emplacement numéroté d'un fichier. `use carres.fb`
choisit le fichier, `1 list` montre le bloc 1, `1 load` l'exécute, et
`blocks-editor` le modifie avec un éditeur plein écran. Les fichiers
sont plus simples, mais les blocs marchent sur toutes les cartes et
c'est ce qu'utilisaient les premiers Forth.

## 13. Dessin, son et jeux

Trois familles de mots, du plus simple au plus riche: dessiner et jouer
directement à l'invite, écrire un petit programme avec sa propre
fenêtre, ou lancer l'un des jeux fournis avec Lugforth. Tous utilisent
les mots `gfx`: ce qu'on apprend à l'invite est ce que les jeux
emploient.

### Dessiner à l'invite

Tapez `graphic` une fois, puis dessinez comme sur un micro 8 bits: le
dessin apparaît aussitôt, sous le texte. `gfx` tapé à l'invite le fait aussi.

    graphic
    red color 200 100 50 30 box
    green color 320 240 60 disc
    cyan color 100 300 70 circle
    yellow color 20 20 300 200 line

![Un dessin fait à l'invite](../images/manual_graphic.png)

La zone de dessin fait 640 par 480 points. Les mots:

| Mot | Effet |
|---|---|
| `red color` | choisir la couleur du crayon (`black white red green blue yellow cyan magenta orange purple pink brown gray`) |
| `$ff8800 color`, `r g b rgb` | toute autre couleur |
| `5 ink` | une couleur par son numéro, de 0 à 15 |
| `x y dot` | un point |
| `x1 y1 x2 y2 line` | une ligne; `lineto` continue depuis le dernier point |
| `x y w h box`, `x y w h frame` | un rectangle plein, vide |
| `x y r disc`, `x y r circle` | un cercle plein, vide |
| `x y paint` | remplir la zone autour de ce point |
| `cls`, `page` | effacer le dessin, effacer le texte |
| `n graphic-zoom` | montrer le dessin n fois plus grand |

Rien n'empêche de mettre ces mots dans une définition et de l'appeler:
c'est ainsi qu'un programme naît. Un dessin n'est qu'une couleur et
quelques nombres.

### Le son à l'invite

Tapez `sound` dans la fenêtre console (ou `gfx` ailleurs), puis:

    440 300 beep                       \ une note: fréquence en Hz, durée en ms
    s" t140 o4 l8 c d e c e4 g4 r4 >c2" play

`play` lit une mélodie écrite en *MML*, la notation des commandes
musicales des vieux BASIC: les lettres `c d e f g a b` sont les notes,
`#` et `-` les dièsent et les bémolisent, un nombre après une note est
sa durée (4 une noire, 8 une croche), `r` est un silence, `o4` choisit
l'octave (`<` et `>` descendent et montent), `t140` le tempo, `v8` le
volume et `w1` la forme d'onde. Une virgule commence une autre voix, et
toutes les voix jouent ensemble:

    s" t120 o4 l8 e d c d e e e4, o3 l4 c g c g c2" play

La forme du son se choisit avec `square triangle saw noise sine`, et
`adsr ( attaque déclin maintien relâche -- )` donne à chaque note une
enveloppe: `10 80 60 120 adsr` est une corde pincée, `300 0 100 300
adsr` une houle lente. `adsr-off` revient à la note simple et `silence`
arrête tout.

### Un premier programme avec une fenêtre

À l'invite, le dessin est immédiat. Un programme refait la même chose
sans cesse, plusieurs fois par seconde: c'est la *boucle d'images*. Ici
un carré rouge suit les flèches du clavier:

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

Quatre idées suffisent: `screen` ouvre la fenêtre, `events` lit le
clavier et la souris une fois par image, les mots de dessin peignent une
image cachée, et `flip` la montre. `pressed?` demande si une touche est
enfoncée (`[char] a pressed?` pour une lettre), `mouse-x` et `mouse-y`
donnent le pointeur, et `quit?` devient vrai quand on ferme la fenêtre.

Aller plus loin ne demande que d'autres mots du même genre: `gfx-image`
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
| `gfx_snake.fs` | Snake, le plus court: le meilleur à lire d'abord |
| `gfx_breakout.fs`, `gfx_tetris.fs`, `gfx_2048.fs` | les classiques |
| `gfx_pacman.fs`, `gfx_digger.fs`, `gfx_loderunner.fs` | jeux d'arcade à sprites |
| `gfx_corridor.fs`, `gfx_dungeon.fs`, `gfx_raycaster.fs` | vues 3D dessinées par le programme lui-même |
| `chess/`, `draughts/`, `qaranta/` | jeux de plateau contre l'ordinateur |
| `zmachine.fs` | joue des aventures textuelles (Infocom, Inform) |
| `fm/gfx_fm.fs` | un synthétiseur que l'on joue avec un clavier MIDI |

La plupart tournent aussi dans le navigateur, avec des boutons tactiles
sur téléphone: cherchez-les sur le site.

## 14. Fenêtres et 3D

### Fenêtres natives

Les mots `ui` construisent de vraies fenêtres avec boutons, menus,
listes, zones de texte et une toile de dessin, avec les éléments du
système. Une fenêtre se décrit de haut en bas, puis `ui-run` l'affiche:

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
Windows et sous Android sans rien installer; sous Linux ils demandent
une petite bibliothèque, compilée une fois par `make -C ports/iup`. Le
jeu d'échecs des exemples est écrit ainsi: un plateau dessiné sur une
toile, des menus, des boutons, et un moteur en Forth derrière.

![Les échecs dans une fenêtre ui (examples/games/chess/ui_chess.fs)](../images/manual_chess.png)

Les autres éléments, les dialogues, la toile et la sauvegarde des
réglages sont dans le chapitre *Fenêtres natives*. Lancez `lugforth
examples/utils/ui_live.fs` pour un petit éditeur où l'on tape du Forth
et où l'on voit le résultat dans une fenêtre.

### La 3D

`opengl` dessine avec la carte graphique, sous Linux et dans la version
web. Un programme fournit un petit *shader* (le code qui colore chaque
point) et une liste de sommets. Celui-ci dessine un triangle orange:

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
le dossier `ports` des sources avec les étapes exactes; voici ce qu'il
faut en attendre.

**Android.** L'APK a un écran d'accueil à trois versions: le terminal
(la version web), les jeux SDL2, et les fenêtres natives `ui`. Les
exemples sont copiés dans un dossier que l'on peut modifier. Une barre
de clavier donne Tab, les flèches et Ctrl.

**Dans une page web.** Tout le système, invite comprise, tourne dans le
navigateur, et les jeux aussi, avec des commandes tactiles sur
téléphone. Les cellules y font 32 bits au lieu de 64, ce qui ne compte
que pour les très grands nombres.

**Raspberry Pi, sans Linux.** Lugforth peut démarrer seul sur un
Raspberry Pi 3 (le Pi 4 est prévu mais moins testé): il dessine à
l'écran, lit le clavier et la souris, joue du son, et garde ses fichiers
sur la carte SD. `make -C ports/rpi run` l'essaie d'abord sous QEMU sur
un PC. Alt+F1 à Alt+F4 ouvrent quatre terminaux indépendants.

**PC, sans système d'exploitation.** Un programme UEFI sur une clé USB
FAT: démarrez le PC sur la clé (F12 sur beaucoup de machines) et vous
avez l'invite, les mots `gfx`, `include` et les éditeurs. `make -C
ports/efi usb` construit l'image de la clé.

**DOS.** `lugforth.exe` pour un 386 ou mieux, avec graphismes, souris et
son Sound Blaster: les jeux tournent. Essayé sous DOSBox.

**ESP32.** La version ESP32, compilée et envoyée avec l'IDE Arduino,
donne une invite sur la liaison série à 115200 bauds, un petit système
de fichiers en flash (`/spiffs`), un éditeur, et des airs en notation
ABC sur un buzzer.

**Raspberry Pi Pico et Pico 2.** La publication contient un zip avec un
fichier `.uf2`: maintenez BOOTSEL en branchant la carte et copiez le
fichier sur le lecteur qui apparaît. L'invite est sur le port série USB.
Les fichiers survivent à un redémarrage, et des airs jouent sur une
broche.

**Autres cibles.** Une cartouche Game Boy Advance avec un roguelike, un
module pour la console fantasy TIC-80, `lugforth-mini` (la plus petite
version Linux, 110 Ko) et une version statique sans bibliothèque
existent aussi: voir les notes du dépôt.

# Référence

Les chapitres qui suivent listent tous les mots, avec leur effet sur la
pile et une courte description.

* **Les mots fondamentaux par l'exemple**: la pile, l'arithmétique, la
  mémoire, les boucles, le texte, les flottants, chacun avec un exemple
  à taper et sa vraie réponse.
* **Les mots de Lugforth**: chaque mot de chaque vocabulaire.
* **Référence des mots gfx**: dessin, touches, son, images et texte.
* **Fenêtres natives** et **3D**: les mots `ui` et `opengl`.
* **Sous le capot**: un résumé court de la façon dont Lugforth est fait,
  de sa vitesse et d'où il tourne. Les notes détaillées des mainteneurs
  sont dans le dossier `docs/en/dev` du dépôt.

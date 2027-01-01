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
Lugforth v2027.01.01.12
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

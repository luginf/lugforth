# Sous le capot

Un guide court pour qui veut savoir comment Lugforth est fait, où il
tourne, quelle est sa vitesse et ce qu'il vaut mieux éviter. Rien de
tout cela n'est nécessaire pour apprendre le Forth avec le manuel. Les
notes de travail détaillées des mainteneurs (construction, tests,
portages, pièges, mesures, idées) restent dans le dépôt, dans le
dossier `docs/en/dev/` (et `docs/fr/dev/` pour une partie en
français), à l'adresse <https://github.com/luginf/lugforth>.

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
* un `include` qui s'arrête sur un simple « Error including: file »
  cache une exception levée dans le fichier : coupez le fichier en deux
  jusqu'à voir la ligne fautive.

## Ce qui reste à faire

Les notes gardent une liste de questions ouvertes et d'idées : écrire
une plus grande part du noyau en Forth, traduire certains mots en
JavaScript ou en WebAssembly pour la version web, de nouveaux
portages, d'autres jeux et programmes. Rien de tout cela n'est promis.
Les suggestions sont les bienvenues sur la page du dépôt.

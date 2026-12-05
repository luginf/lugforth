# Fenêtres natives: les mots `ui`

*Traduction française de [docs/en/UI.md](../en/UI.md).*

Des fenêtres avec boutons, menus, listes, une toile de dessin et le
sélecteur de fichier du système, pour de petits programmes. Linux
(GTK3), Windows, Haiku/RenkuOS et la version web (voir "Dans le
navigateur"). Pas dans les binaires statiques (ils ne peuvent pas ouvrir
de bibliothèque).

Le travail est fait par une bibliothèque, ouverte quand on tape `ui`:
rien de tout cela n'est dans `lugforth`. Il y en a deux, avec les mêmes
mots:

* `out/iup/liblugiup.so`, Linux et Haiku (`liblugiup.dll` sous Windows):
  [IUP](https://github.com/gen2brain/iup-go) (la bibliothèque C du
  projet iup-go, licence MIT) et un petit relais, `ports/iup/lugiup.c`.
* `out/haiku/liblughaiku.so`, Haiku seulement: écrite avec l'Interface
  Kit (`ports/haiku/lughaiku.cpp`), rien à télécharger.

## Compiler la bibliothèque

La version web n'en a pas besoin: ses mots sont dans `lugforth.js`.

```sh
make -C ports/iup         # télécharge IUP à une version fixe, une fois, et compile
make -C ports/iup test    # il faut un écran (ou xvfb-run)
make -C ports/iup windows # sous Linux avec MinGW : out/iup/liblugiup.dll
make -C ports/haiku       # Haiku : la bibliothèque native
make -C ports/haiku test
make -C ports/haiku package   # Haiku : un .hpkg avec lugforth dedans
```

Linux demande `g++`, `git`, `pkg-config` et les en-têtes de GTK3 (Debian,
Ubuntu: `libgtk-3-dev`). Haiku ne demande que son compilateur et `git`.

`ui` prend la bibliothèque nommée par `LUGFORTH_UI` (le nom complet du
fichier). Sans cela, il cherche dans `../haiku/` et `../iup/` à côté de
`lugforth`, dans le dossier de `lugforth`, puis dans les dossiers du
système, la bibliothèque native avant IUP à chaque fois.

Une bibliothèque plus ancienne que `lugforth` (celle d'un paquet plus
ancien, par exemple) se charge quand même: un mot dont elle n'a pas la
fonction le dit quand il s'exécute (`ui: the library has no
lug_polygon...`), et `ui-code` devient un simple `ui-textarea`.
Recompilez la bibliothèque pour les avoir.

Sous Windows les versions publiées ont `liblugiup.dll` à côté de
`lugforth.exe`, et il n'y a rien à compiler. `ui` prend `LUGFORTH_UI`,
ou `liblugiup.dll` là où Windows cherche: le dossier de `lugforth.exe`
d'abord.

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

Dans une définition on écrit `['] saluer`; `' saluer` sert à l'invite et
au premier niveau d'un fichier.

## Éléments

Une *poignée* `w` désigne un élément, pour le lire ou le changer ensuite.
Les éléments s'empilent en colonne; `ui-row[` ... `]ui-row` les met côte à
côte, `ui-col[` ... `]ui-col` les empile de nouveau dans une ligne.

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
| `ui-last` | `( -- w )` | l'élément qui vient d'être ajouté |
| `ui-onchange` | `( xt -- )` | xt s'exécute quand le dernier élément change |

## Lire et changer

| mot | pile | quoi |
|---|---|---|
| `ui-text@` | `( w -- a n )` | le texte: le copier pour le garder |
| `ui-text!` | `( a n w -- )` | le change |
| `ui-value@` | `( w -- n )` | case: vrai ou faux; liste et choix: la ligne à partir de 1, 0 pour aucune; curseur |
| `ui-value!` | `( n w -- )` | la change |
| `ui-add` | `( a n w -- )` | une ligne de plus dans une liste ou un choix |
| `ui-clear` | `( w -- )` | la vide |
| `ui-title!` | `( a n -- )` | le titre de la fenêtre |

## Boîtes de dialogue

| mot | pile | quoi |
|---|---|---|
| `ui-message` | `( a n -- )` | montre un message |
| `ui-ask` | `( a n -- f )` | une question, vrai pour Yes |
| `ui-file-open` | `( -- a n )` | le sélecteur de fichier; n vaut 0 si annulé |
| `ui-file-save` | `( -- a n )` | le même, pour enregistrer |
| `ui-text-open` | `( -- a n )` | le texte d'un fichier choisi par l'utilisateur; n vaut 0 si annulé |
| `ui-text-save` | `( a n -- f )` | demande un nom et y écrit le texte; faux si annulé |
| `ui-screen-window` | `( f -- )` | dans le navigateur, `screen` s'ouvre dans une fenêtre de la page (voir plus bas) |
| `ui-screen-fullscreen` | `( f -- )` | dans le navigateur, `screen` prend toute la page, et tout l'écran si le navigateur le permet |
| `ui-screen-stop` | `( -- )` | dans le navigateur, un clic sur le dernier bouton arrête aussi l'écran qui tourne |
| `ui-colour-ask` | `( rgb -- rgb' )` | un choix de couleur, partant de rgb ; -1 si annulé |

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

Redemander `ui-after` pour le même mot avant son exécution la repousse. Un
mot qui se redemande lui-même a besoin d'un `defer`.

## La toile

Une par fenêtre. Elle commence blanche; les couleurs sont en `$RRGGBB`;
l'origine est en haut à gauche.

| mot | pile | quoi |
|---|---|---|
| `ui-canvas` | `( w h xt -- )` | une toile de cette taille; xt s'exécute sur la souris |
| `ui-mouse` | `( -- x y )` | où est la souris, dans xt |
| `ui-mouse-kind` | `( -- n )` | `ui-down`, `ui-drag` ou `ui-up` (bouton gauche) |
| `ui-ink` | `( rgb -- )` | la couleur |
| `ui-pen` | `( n -- )` | l'épaisseur, de 1 à 64 |
| `ui-dot` | `( x y -- )` | un point |
| `ui-line` | `( x0 y0 x1 y1 -- )` | une ligne |
| `ui-rect` | `( x0 y0 x1 y1 -- )` | un rectangle, par deux coins |
| `ui-circle` | `( x y r -- )` | un cercle |
| `ui-polygon` | `( a n -- )` | une forme pleine aux bords lissés |
| `ui-erase` | `( -- )` | tout en blanc |
| `ui-keep` | `( -- )` | garde l'image, |
| `ui-restore` | `( -- )` | et la ramène: pour une forme en cours de tracé |
| `ui-pixel@` | `( x y -- rgb )` | un pixel, -1 en dehors |
| `ui-picture-save` | `( a n -- f )` | écrit un fichier PNG |
| `ui-picture-load` | `( a n -- f )` | lit une image en haut à gauche |

`ui-polygon` prend n points à l'adresse a, une cellule x puis une
cellule y pour chacun, en seizièmes de pixel (`16 *` pour des pixels
entiers), 256 au plus. La forme est remplie avec la couleur, selon la
règle pair-impair.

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

* `examples/utils/ui_convert.fs`: températures, longueurs et poids,
  choisis par un menu.
* `examples/graphics/ui_draw.fs`: dessin libre, lignes, rectangles,
  cercles; fichiers PNG ouverts et enregistrés.
* `examples/games/pig/ui_pig.fs`: le jeu de dés du cochon.
* `examples/games/chess/ui_chess.fs`: les échecs contre l'ordinateur,
  avec le moteur de `chess.fs` (voir `examples/games/chess/README.md`).
* `examples/games/draughts/ui_draughts.fs`: les dames sur 10x10, règles
  françaises, contre l'ordinateur (voir son README).
* `examples/utils/ui_live.fs`: Forth en direct: coller du code, "Run"
  montre ce qu'il a affiché et laissé sur la pile, Load et Save un
  fichier texte; une cartouche TIC-80 tourne comme telle. Le code est
  en couleurs, avec à côté la liste des mots qu'il définit (`: nom`),
  un clic y mène; "Clear window" vide le code et la sortie après une
  question. Dans le navigateur, la case "Run windowed" (cochée au
  départ) ouvre l'écran dans une fenêtre à côté de l'éditeur;
  décochée, l'écran prend toute la page.

```sh
out/posix/lugforth examples/graphics/ui_draw.fs
```

Sur le web ce sont `terminal.html?run=ui_convert.fs`, `ui_draw.fs`,
`ui_pig.fs`, `ui_chess.fs`, `ui_draughts.fs` et `ui_live.fs`.

## Dans le navigateur

`terminal.html?run=ui_draw.fs` lance un programme: la fenêtre est
dessinée dans la page, par-dessus le terminal, avec les éléments du
navigateur. Les mêmes mots, avec ces différences:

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
* `bye` après `ui` ne fait rien: les programmes finissent par
  `ui-run bye`, et l'invite est là une fois la fenêtre fermée.
* Les cellules ont 32 bits: un programme qui a besoin de grands nombres
  utilise des doubles cellules, comme le convertisseur.
* `include nom` lit un fichier servi à côté de la page
  (`include media/dice.f`); les autres systèmes l'ont déjà.

## Limites

* Une fenêtre à la fois, avec une toile. Tous les éléments se déclarent
  avant `ui-run`.
* Pendant qu'une action s'exécute, la fenêtre attend: un long calcul la
  fige.
* Avec la fenêtre console (`--gui`), la console n'est pas redessinée
  pendant `ui-run`.
* Avec `--gui`, taper `ui` avant de définir ses propres mots: il change
  l'ordre de recherche, et ce qui était défini avant n'est plus trouvé.
* Haiku avec IUP: l'application ne répond pas à `hey`, et sans doute ni
  au "Quitter" de la Deskbar ni à l'arrêt du système, pendant `ui-run`.
  La case de fermeture de la fenêtre marche. La bibliothèque native
  répond, et une demande de fermeture fait comme la case (essayé depuis
  un terminal, pas avec `--gui`).

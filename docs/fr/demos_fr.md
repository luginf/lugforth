# Essayer : d'autres démonstrations

Tout tourne dans le navigateur, sans rien installer. Voir aussi la
[version web](demo/terminal.html) (la console Forth elle-même), et
[lugforth-tiny](demo/tiny.html), un Forth sur 8 primitives (le départ
prend quelques secondes).

## Vos propres programmes

* [Exécuter un programme](demo/play.html) : déposez un fichier `.fs` ou un
  conteneur `.lug` sur la page, il s'exécute dans le navigateur (rien
  n'est envoyé)

## Jeux et jouets

* [Casse-briques](demo/gfx_breakout.html)
* [Roguelike](demo/gfx_roguelike.html)
* [Flipper](demo/gfx_pinball.html) (boutons tactiles sur téléphone)
* [3D](demo/gl_demo.html) : les lettres `: LugForth ;` et deux petites
  maisons (dont un modèle OBJ de Kenney, CC0), avec la carte graphique
  (WebGL 2)
* [Un tissu sur une forme](demo/gl_cloth.html) : masses et ressorts
  sur une boule, un cube, un cône, une pyramide ou une trémie (bouton
  `shp`), avec des mots en C sur des tableaux de flottants ou en Forth seul
  (bouton `c`/`fth`), un maillage plus fin à chaque chute (WebGL 2),
  aussi [dessiné en lignes](demo/gfx_cloth.html)
* [Illusion du croissant](demo/gl_crescent.html) : un croissant granuleux
  qui tourne dans un sens ou dans l'autre, selon l'oeil (WebGL 2) ; une
  barre règle l'arc, la largeur et la vitesse, un glissé le tourne à la
  main
* [Le tour de Dirac](demo/gl_dirac.html) : un cube tenu par six rubans
  tourne sans fin et ils ne s'emmêlent jamais ; après deux tours tout
  est revenu (WebGL 2) ; un glissé tourne la vue, un bouton le rend
  transparent
* [Raycaster](demo/gfx_raycaster.html) (commandes tactiles sur
  téléphone) : un labyrinthe 3D, dirigé à la souris
* [Échecs](demo/chess.html) contre l'ordinateur, aussi
  [dans le terminal](demo/terminal.html?run=chess_console.fs) (coups tapés
  comme e2e4, Forth standard seul)
* [Dames](demo/draughts.html) sur 10x10, règles françaises, aussi
  [dans le terminal](demo/terminal.html?run=draughts_console.fs) (coups
  tapés comme 32-28)
* [Hnefatafl](demo/hnefatafl.html), le jeu de plateau nordique, sur
  11x11, aussi [dans le terminal](demo/terminal.html?run=hnefatafl_console.fs)
* [Reversi](demo/reversi.html) (Othello) sur 8x8, aussi
  [dans le terminal](demo/terminal.html?run=reversi_console.fs) (coups
  tapés comme d3)
* [Hexxataxx](demo/hexxataxx.html) : Ataxx sur des carrés ou Hexxagon sur
  un hexagone, contre l'ordinateur
* [Mortelle](demo/mortelle.html) : le jeu de stratégie d'un abandonware
  (fictif) de 1958, en noir et blanc ; règles tirées de
  [alephnetarchive.org/mortelle](https://alephnetarchive.org/mortelle)
* [Jeu royal d'Ur](demo/ur.html) : la course sur 20 cases, vieille de
  quelque 4500 ans, contre l'ordinateur (plateau en hauteur sur
  téléphone)
* [2048](demo/terminal.html?run=2048.fs,gfx_2048.fs)
* [Snake](demo/gfx_snake.html) (commandes tactiles sur téléphone)
* [Tetris](demo/gfx_tetris.html) (commandes tactiles sur téléphone)
* [Démineur](demo/gfx_minesweeper.html) (commandes tactiles sur téléphone)
* [Mastermind](demo/terminal.html?run=gfx_mastermind.fs)
* [Space Invaders](demo/gfx_invaders.html) (commandes tactiles sur téléphone)
* [Pac-Man](demo/gfx_pacman.html) (commandes tactiles sur téléphone)
* [Digger](demo/gfx_digger.html) (commandes tactiles sur téléphone)
* [Floe](demo/gfx_floe.html) (commandes tactiles sur téléphone) : un
  casse-tête sur la banquise, un manchot et un phoque qui glissent
  jusqu'à ce que quelque chose les arrête
* [Corridor](demo/gfx_corridor.html) (commandes tactiles sur
  téléphone) : un jeu de tir en fil de fer 3D
* [Lode Runner](demo/gfx_loderunner.html) (commandes tactiles sur
  téléphone) : de l'or, des échelles, des cordes et des gardiens, avec
  des trous creusés dans les briques
* [Donjon](demo/gfx_dungeon.html) (commandes tactiles sur téléphone) : un
  jeu de donjon à la première personne dans le style de Dungeon Master,
  case par case, sur trois niveaux

## Graphismes

* [Un cube en 3D](demo/terminal.html?run=3d.fs,gfx_3d.fs)
* [La tortue Logo](demo/terminal.html?run=gfx_turtle.fs) (les commandes
  se tapent sous le dessin)
* [Visite des mots graphiques](demo/terminal.html?run=gfx_demo.fs)
* [Magnoquill](demo/terminal.html?run=gfx_magnoquill.fs) : 4000 points
  tracés d'après les formules d'un shader
* [Feuilles](demo/terminal.html?run=gfx_leaves.fs) : des feuilles qui
  tombent, d'après *Leaves* de
  [rostok](https://www.lexaloffle.com/bbs/?pid=157099) (flèches : vitesse
  et nombre de feuilles)

## Programmes dans une fenêtre

Les mots `ui` (boutons, menus, une toile), les mêmes que sous Linux et
Haiku.

* [Forth en direct](demo/terminal.html?run=ui_live.fs) : coller du code,
  Run, Load, Save
* [Bureau](demo/terminal.html?run=ui_desktop.fs) : des fenêtres, un menu
  sous le logo, Forth en direct, un terminal Forth, des jeux
* [Convertisseur d'unités](demo/terminal.html?run=ui_convert.fs)
* [Dessin](demo/terminal.html?run=ui_draw.fs) : les images s'enregistrent
  en PNG
* [Tous les éléments](demo/terminal.html?run=ui_widgets.fs) : cadres, boutons
  radio, onglets, tableau, arbre, interrupteur, boîte numérique
* [Le jeu de dés du cochon](demo/terminal.html?run=ui_pig.fs)
* [Les échecs](demo/terminal.html?run=ui_chess.fs), avec menus et boutons
* [Les échecs en 3D](demo/gl_chess.html) (WebGL 2) : glisser tourne le plateau
* [Les dames](demo/terminal.html?run=ui_draughts.fs), avec menus et boutons
* [Hnefatafl](demo/terminal.html?run=ui_hnefatafl.fs), avec menus et
  boutons
* [Hnefatafl en 3D](demo/gl_hnefatafl.html) (WebGL 2) : glisser tourne le
  plateau
* [Reversi](demo/terminal.html?run=ui_reversi.fs), avec un score, un tableau
  des coups et des pions qui se retournent
* [Hexxataxx](demo/terminal.html?run=ui_hexxataxx.fs), Ataxx et Hexxagon,
  avec un score et un tableau des coups
* [Mortelle](demo/terminal.html?run=ui_mortelle.fs), avec un score et un
  tableau des coups
* [Jeu royal d'Ur](demo/terminal.html?run=ui_ur.fs), avec un tableau des
  tours
* [Le jeu royal d'Ur en 3D](demo/gl_ur.html) (WebGL 2) : glisser tourne
  le plateau
* [QARANTA](demo/terminal.html?run=ui_qaranta.fs), le jeu de Steve
  Gardner : chaque pas laisse un vide derrière lui (règles CC BY-NC 4.0)
* [QARANTA en 3D](demo/gl_qaranta.html) : le même jeu sur un plateau de
  blocs (WebGL 2) : glisser tourne le plateau
* [Halebarde et Gonfanon](demo/terminal.html?run=ui_halebarde.fs),
  d'après le jeu de plateau d'Éric Forgeot, contre l'ordinateur (en
  anglais ou en français)
* [Calculatrice RPN](demo/terminal.html?run=ui_rpn.fs) : une pile, une liste
  de fonctions et l'historique des opérations

## Musique

* [Boîte à rythmes](demo/gfx_drums.html)
* [Synthétiseur FM](demo/gfx_fm.html)
* [Musique aléatoire](demo/abc_random.html) : un nouvel air à chaque
  fois, avec sa partition, son texte ABC et une case pour la graine

## Dessiner depuis du HTML

* [Un mot Forth appelé par un bouton](demo/button.html)
* [Lettres vectorielles](demo/vector_logo.html)
* [Lettres en contour](demo/vector_logo_outline.html)
* [String art](demo/string_art.html)

Sources :
[examples/web](https://github.com/luginf/lugforth/tree/main/examples/web).

## Lancer son propre fichier

Tout fichier de jeu des exemples tourne aussi dans la page de la console
avec `terminal.html?run=gfx_roguelike.fs`. Plusieurs fichiers se
séparent par des virgules : `?run=2048.fs,gfx_2048.fs`.

## Tous les exemples

Les programmes du dépôt, dossier par dossier, ceux pour ordinateur
compris : [la liste des exemples](examples.html) (en anglais).

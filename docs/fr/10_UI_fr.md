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

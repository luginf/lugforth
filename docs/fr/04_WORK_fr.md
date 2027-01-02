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
ce qu'il fait, et les sections à lire. `help` suivi du
titre d'une section la montre, et `help topics` énumère les chapitres.
Le fichier lu est `MANUAL_fr.md` si le système est en français, sinon
`MANUAL.md`. Il est cherché à côté de `lugforth`, dans
`share/doc/lugforth` (où `make install` le met) et dans le
`lugforth.lug` à côté. La variable `LUGFORTH_DOC` donne le dossier s'il
est ailleurs.

Le système est en français quand `LC_ALL`, `LC_MESSAGES` ou `LANG`
commence par `fr`. `help-fr` et `help-en` choisissent la langue jusqu'à
ce que vous quittiez.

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
| `synth/gfx_synth.fs` | un synthétiseur en stéréo, avec chorus et réverbération |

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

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
maillage plus fin à chaque chute tant qu'il suit, jusqu'à 100 x 100 ; les
touches `+` et `-` le choisissent. Les flèches déplacent la forme sur le sol, un
glissé de la souris tourne la vue à 360°, dans tous les sens.
`gfx_cloth.fs` dessine le même tissu en lignes, sans carte graphique.

## Tests

```
xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null
out/posix/lugforth examples/graphics/gl_obj_tests.fs </dev/null
```

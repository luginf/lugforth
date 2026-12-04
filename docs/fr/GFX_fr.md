# gfx : graphisme, touches et son (SDL2 sous POSIX)

*Traduction française de [docs/en/GFX.md](../en/GFX.md) (la version
anglaise fait foi).*

Fenêtres, dessin, clavier, souris, images, texte et son pour les jeux,
grâce aux bibliothèques partagées de SDL2. Rien n'est lié dans
`lugforth`: les bibliothèques sont ouvertes à l'exécution (`dlopen`) la
première fois qu'on s'en sert.

```forth
gfx                          \ charge, gfx devient votre vocabulaire
3 to zoom  320 240 screen     \ 320x240 pixels logiques, montrés 3 fois plus gros
: frame  events  black color cls  red color 10 10 50 50 box  flip ;
: run  begin frame quit? until close-screen ;
run
```

Exemples: `gfx_demo.fs` (visite des mots), `gfx_breakout.fs` (un jeu,
environ 200 lignes), `gfx_drums.fs` (boîte à rythmes de 16 pas),
`fm/gfx_fm.fs` (synthétiseur FM à deux opérateurs, entrée MIDI, gardé
hors de l'interpréteur: voir `fm/README.md`), `gfx_pianoroll.fs` (piano
roll avec lecture par soundfont et export en `.mid` et ABC, POSIX
seulement), `gfx_roguelike.fs` (planche de tuiles, avec musique),
`gfx_3d.fs` (cube, pyramide et octaèdre en fil de fer qui tournent),
`gfx_2048.fs` (2048 avec une animation de glissement, `--no-anim` la
coupe; chiffres dessinés à partir d'un bitmap 3x5), `pinball/pinball.fs`
(un flipper dans le style de Night Mission, physique en virgule fixe).
Le casse-briques, les percussions, le synthétiseur FM et le roguelike
tournent aussi dans le navigateur.

`gfx` s'appelait d'abord `sdl2`; les anciens noms marchent toujours
(voir [Noms](#noms)). Les mêmes mots courts tournent sans SDL sur les
cartes, sous DOS et sur le web.

Tous les mots: [GFX-words.md](GFX-words_fr.md). Les mots courts
existent aussi dans la version web, voir [GFX-web.md](GFX-web_fr.md).

## Noms

Les chargeurs ont des noms neutres, car les mots tournent avec ou sans
SDL. Chaque ancien nom marche toujours et fait la même chose:

| Chargeur | Ancien nom | POSIX, Windows, macOS | Cartes (Pi, PC) et DOS | Web |
|---|---|---|---|---|
| `gfx` | `sdl2` | charge SDL2: fenêtre, dessin, touches, souris, bips | le framebuffer, les mêmes mots | le canvas, les mêmes mots |
| `gfx-image` | `sdl2-image` | charge SDL2_image: images depuis des fichiers | `gfx`: les images sont intégrées au noyau | `gfx`: images par URL |
| `gfx-font` | `sdl2-ttf` | charge SDL2_ttf: polices TrueType | `gfx`: `load-font` agrandit la police 8x8 intégrée | absent (pas de mots de texte) |
| `gfx-sound` | `sdl2-mixer` | charge SDL2_mixer: fichiers son, musique, soundfont | `gfx`: pas de fichiers, le synthétiseur seul | `gfx`: pas de MIDI ni de soundfont |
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

Écran: `screen ( w h -- )`, `close-screen`, `zoom` (valeur, à fixer
avant `screen`), `title ( a n -- )`, `fullscreen ( f -- )`,
`cursor ( f -- )`, `width`, `height`.

Sur une console texte Linux (ni X ni Wayland), SDL2 dessine avec son
pilote KMSDRM; les fenêtres, le clavier et la souris marchent, et `flip`
dessine une flèche pour la souris. Il faut être dans le groupe `input`,
et `SDL_VIDEODRIVER` est choisi par SDL (ou mettre
`SDL_VIDEODRIVER=kmsdrm`). Détails et pièges: `docs/en/dev/PORTS.md`.

Couleurs: `color ( $rrggbb -- )`, `rgb ( r g b -- )`,
`rgba ( r g b a -- )`, `alpha ( a -- )`, et les couleurs nommées
`black white red green blue yellow cyan magenta orange purple pink brown gray`
(`red color`), et `ink ( n -- )`, une couleur par son numéro de 0 à 15
(0 noir, 1 rouge, 2 vert, 3 jaune, 4 bleu, 5 magenta, 6 cyan, 7
blanc...).

Dessin: `cls`, `dot ( x y -- )`, `line ( x1 y1 x2 y2 -- )`,
`box ( x y w h -- )`, `frame ( x y w h -- )`, `hline ( x y w -- )`,
`disc ( cx cy r -- )`, `circle ( cx cy r -- )`, `flip`,
`pixel@ ( x y -- $rrggbb )`.

Boucle d'image: `events` (à appeler une fois par image), `quit?`,
`quit!`, `wait`, `ticks ( -- ms )`, `delay ( ms -- )`, `dt` (ms prises
par la dernière image).

Entrées: `pressed? ( key -- f )` avec `[char] a`, `key-left key-right
key-up key-down key-space key-enter key-esc key-tab key-backspace`,
`LEFT-BUTTON MIDDLE-BUTTON RIGHT-BUTTON`, `mouse-x`, `mouse-y`,
`last-key`, `wheel`, `typed` (le prochain caractère tapé, pour une
invite dans la fenêtre), `unpress`. Mêmes noms et même sens que
l'interface graphique générique. `scan? ( scancode -- f )` dit si une
touche est tenue d'après sa place sur le clavier (code de balayage SDL:
4 est la touche A d'un QWERTY, 20 est Q...), quelle que soit la
disposition: servez-vous-en pour un piano ou une rangée de touches de
type WASD qui ne doit pas bouger sur un clavier AZERTY.

Bips (aucune bibliothèque au-delà de libSDL2): `beep ( freq ms -- )` met
une tonalité en file, donc plusieurs `beep` de suite jouent une mélodie.
`wave` fixe la forme (0 carré, 1 triangle, 2 dent de scie, 3 bruit, 4
sinus), comme `color` fixe la couleur: `1 wave`, ou les mots
`square triangle saw noise sine`. `beep-volume ( n -- )` et
`pitch-drop ( n -- )` fonctionnent de la même façon; relisez un réglage
avec `wave@`, `beep-volume@`, `pitch-drop@`. `to wave` marche toujours.
Aussi `silence`, `beeping?`.

`play ( a n -- )` met en file des notes écrites en MML (Music Macro
Language, le `PLAY` des BASIC du MSX, de GW-BASIC et de QBasic):
`s" t140 o4 l8 c d e c  e4 g4 r4 >c2" play`.

| Commande | Signification |
|---|---|
| `c d e f g a b` | une note; `#` ou `+` après elle la diésie, `-` la bémolise |
| un nombre après une note | sa durée: 4 noire, 8 croche, 1 ronde; un point ajoute la moitié (`c4.`) |
| `r` ou `p` | un silence (même syntaxe de durée) |
| `o4` | l'octave, 0 à 8; `o4 c` est le do du milieu (262 Hz) |
| `<` `>` | une octave plus bas, plus haut |
| `l8` | la durée par défaut |
| `t120` | le tempo, en noires par minute |
| `n49` | une note par son numéro: n1 est le do le plus grave (octave 0), n49 est le do du milieu; n0 est un silence |
| `&` | lie une note à la suivante de même hauteur: `c4&c8` |
| `v8` | le volume, 0 à 15 (il fixe `beep-volume`) |
| `w1` | l'onde, comme `1 to wave` (ne fait pas partie du MML habituel) |

Les espaces sont libres; les réglages restent d'un `play` au suivant.
Différences avec les dialectes: la numérotation des octaves est celle du
MSX (`o4 c` est le do du milieu; vérifiez un air écrit pour un autre
dialecte, ils diffèrent); pas d'accords, pas de modes `m` (legato,
staccato) et pas de `x` (jouer une variable chaîne). Cela marche à
l'invite après `gfx` (la fenêtre console, les cartes, la page web).

Plusieurs voix: une virgule dans la chaîne commence une autre voix, et
les voix démarrent ensemble (`s" o4 e d c d e e e2, o3 c1 g1" play`). 4
voix au plus, 512 notes chacune; chaque voix commence avec l'octave, la
durée, le tempo, l'onde et le volume avec lesquels le `play` a démarré.
Sous Linux les voix sont mélangées dans un seul tampon et mises en file
entières (donc un air très long demande un instant de préparation); sur
les cartes chaque voix a sa propre file; sur la page web les notes de
chaque voix sont programmées à partir du même instant.

Enveloppe: `adsr ( attack decay sustain release -- )` (ms, ms,
pourcentage, ms) façonne chaque `beep` et chaque note de `play`; le
relâchement est la fin de la note, il ne s'y ajoute pas. `adsr@` lit les
valeurs, `adsr-off` supprime l'enveloppe (le défaut). Les coups et les
airs ABC ne sont pas touchés.

Coups: `drum-hit ( freq ms -- )` démarre aussitôt et joue par-dessus les
autres sons (8 à la fois), en s'éteignant; `pitch-drop` (pourcentage)
fait tomber la hauteur, assez pour une grosse caisse. Appelez `flip` ou
`delay` régulièrement, comme le fait une boucle de jeu. Utilisez `beep`
ou `drum-hit` dans un programme, pas les deux.

## Images (`gfx-image`)

`load-image ( a n -- img )`, `free-image`, `image-size ( img -- w h )`,
`draw ( img x y -- )`, `draw-size ( img x y w h -- )`,
`draw-part ( img sx sy sw sh x y w h -- )` pour les planches de sprites,
`image-alpha`, `image-tint`. Chargez les images après `screen`. Un nom
avec des dossiers qui n'est pas trouvé est réessayé sans eux, donc
`s" examples/tiles.png" load-image` marche aussi depuis `examples/`.

`load-image` prend le nom d'un fichier (PNG, JPG, BMP...) et laisse un
nombre, l'image: gardez-le dans une `constant` ou une `value`, et
donnez-le aux mots qui dessinent. Depuis le haut des sources:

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
illisible s'arrête sur l'erreur de SDL; `try-image` laisse 0 à la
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

Fichiers de musique: OGG, MP3, FLAC, Opus, WAV, MOD et MIDI, dans la
mesure où votre SDL2_mixer a les décodeurs. Le MIDI demande une
soundfont: `soundfont ( a n -- )` fixe un `.sf2` ou `.sf3` (`soundfont?`
renvoie un indicateur au lieu de lever une exception). Le nom est essayé
tel quel, puis dans le dossier courant, puis dans le dossier du script,
donc `s" mygame.sf2" soundfont` trouve un fichier à côté du programme.
Sans soundfont, FluidSynth utilise celle du système s'il y en a une.

## Airs (`gfx-abc`)

Les airs écrits en [notation ABC](https://abcnotation.com/), un format
texte pour les mélodies, peuvent être joués avec la soundfont. Tapez
`gfx-abc` une fois (il charge `gfx-sound` si besoin). Comme l'ABC
emploie la barre verticale, écrivez l'air avec `r~ ... ~`, une chaîne
multiligne qui se termine à un tilde:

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

`abc ( a n -- )` lit l'air; `tune-play`, `tune-loop`, `tune-stop` et
`tune-playing?` le jouent; `abc-play` et `abc-loop` font les deux. Après
`abc` on peut changer `tune-bpm` et `tune-program` (instrument General
MIDI), lire `tune-ms` et `tune-notes`, ou écrire un fichier MIDI avec
`tune-save`.

Compris: `K:` `L:` `M:` `Q:` et `%%MIDI program n`; notes, altérations,
marques d'octave, durées, silences, accords, liaisons, rythme brisé,
nolets, barres de mesure. Ignorés: symboles d'accords, décorations,
appoggiatures, commentaires, paroles. Non gérés: reprises, plusieurs
voix, changements de tempo. 1024 notes au plus. La version web a les
mêmes mots avec un synthétiseur simple.

## Fenêtre console (`sdl2_console.fs`)

Dans la fenêtre console, `graphic` fait marcher les mots de dessin à
l'invite (`0 0 100 100 line`): une texture de 640x480 les reçoit,
dessinée sous le texte depuis son coin en haut à gauche; `cls`
l'efface, `flip` redessine la fenêtre. Elle est montrée un nombre entier
de fois sa taille, pour que ses pixels restent nets: autant de fois que
la fenêtre en contient, ou `n graphic-zoom` (`2 graphic-zoom`, 0 pour
automatique; ce qui dépasse est coupé). Une fenêtre plus petite que le
dessin le réduit. `w h graphic-size` fixe la taille de la texture (16 à
4096).
Un programme qui
appelle `screen` y met fin. Le crayon est sauvegardé et restauré autour
de chaque redessin.

`w h screen` tapé à l'invite de la fenêtre console (pas lancé par un
programme chargé avec `include` ou depuis le menu) fait comme `w h
graphic-size`: sa propre fenêtre serait couverte par le texte à la
touche suivante, alors la console reprend la fenêtre, et les mots de
dessin tapés ensuite dessinent sous le texte, comme dans l'exemple des
images plus haut. `cls` y efface la couche en transparent: le texte
reste lisible, et la couleur de `cls` ne se voit pas.

`lugforth --gui [fichier.fs]` ouvre une fenêtre console (`type` et `key`
vont vers une fenêtre SDL). Le code fait partie du binaire: `gui-load`
le charge, puis `desktop console` le démarre (Android utilise
`gui-load smooth-font console`). Sans SDL2 ou sans écran, `--gui` le dit
et garde le terminal.

Le menu est caché: le bouton en haut à droite, ou F10, le montre (un
clic droit sur le menu ouvert le ferme; un clic droit sur le bouton
cache le bouton, et à sa place le montre de nouveau) (Examples,
seulement quand le dossier contient des fichiers `.fs`, View, Colors,
Font, Help). Examples liste les fichiers `.fs` de `LUGFORTH_EXAMPLES`
(par défaut: le dossier courant). Colors a un sélecteur de couleur pour
le texte et pour le fond (un carré de saturation et de luminosité, une
bande de teintes, la valeur hexadécimale) et quelques thèmes.
Alt+Entrée, ou View, bascule le plein écran. Font liste les polices
TrueType et OpenType à chasse fixe trouvées dans `/usr/share/fonts`,
`~/.local/share/fonts` et `~/.fonts` (la molette fait défiler un long
menu). View a aussi More margin et Less margin (`margin=` dans le
`.ini`, en pixels). Aussi: sélection à la souris (copiée), clic du
milieu ou Ctrl+V pour coller, molette ou Page préc./Page suiv. pour
remonter, Ctrl+molette, Ctrl +/-, Ctrl 0 pour la taille du texte. ASCII
seulement.

Les réglages sont gardés dans `lugforth.ini` dans
`~/.config/lugforth` (ou `LUGFORTH_HOME`):

```
size=15
fg=D2D2D2
bg=000000
font=/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf
margin=12
fullscreen=Alt+Enter
```

`fullscreen=` est la touche du plein écran: `Alt+Enter`, `F11`,
`Ctrl+Shift+F`...

`font=` l'emporte sur `LUGFORTH_FONT`, puis DejaVu Sans Mono et d'autres
polices courantes du système. `ports/posix/sdl2_console_tests.fs` teste
les réglages (pilotes factices, comme les autres tests SDL).

## Limites

* Les appels ne passent que des entiers et des pointeurs: pas de
  flottants ni de structures par valeur (`SDL_RenderCopyEx`,
  rotation...).
* Pas de rappels de C vers Forth: l'audio utilise des files (`beep`,
  `drum-hit`) ou le mixer.
* Les positions de la souris sont en pixels logiques, quel que soit le
  `zoom`.
* `pressed?` lit l'état tenu une fois par `events`; un appui plus court
  qu'une image est manqué.
* Les noms ignorent la casse, donc la fonction `SDL_Quit` est liée sous
  le nom `sdl-shutdown`; `SDL_QUIT` est la constante d'événement.

## Tests

Ils demandent les bibliothèques, donc `ninja posix` ne les lance pas:

```sh
SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_tests.fs
```

Pareil pour `sdl2_media_tests.fs` (depuis le haut des sources: il
charge `docs/images/lugforth_logo.png`) et `sdl2_abc_tests.fs`.

# Idées, questions ouvertes et autres Forth

*Traduction française de [docs/en/dev/IDEAS.md](../../en/dev/IDEAS.md)
(l'anglais fait foi).*

Décisions en attente et choses non faites. Fait partie de
[README.md](README_fr.md). La liste de choses à faire des éditeurs est
dans [FEATURES.md](FEATURES_fr.md).

## Structures de contrôle hors définition - fait le 2026-10-23

`common/interpret_control.fs` (tests dans `interpret_control_tests.fs`)
met en œuvre l'option 3 ci-dessous: un reconnaisseur (`rec-ctl`, premier
dans `RECSTACK`) attrape `if begin do ?do for case aft ahead` en état
d'interprétation, ouvre un `:noname`, compile chaque mot jusqu'au
`then until again repeat loop +loop next endcase` correspondant
(profondeur comptée à partir d'une table de deltas), l'exécute, puis le
récupère (gardé si la structure a alloué des données). Chargé par les
démarrages posix, web, efi, rpi et windows; PAS par esp32, pico,
pico-ice, gba (non compilés ici). Limite connue: une erreur de
compilation à l'intérieur de la structure laisse l'interpréteur en état
de compilation jusqu'à `[`, comme pour n'importe quelle définition;
l'ouvreur suivant repart proprement.

Le standard laisse indéfinie la sémantique d'interprétation de ces mots.
gforth les rend réservés à la compilation (erreur) et propose à la place
les crochets `[DO] [?DO] [LOOP] [BEGIN] [UNTIL]...` (point 2). Autres
options examinées:

1. Erreur seulement (`-14 throw`). 2. Boucles entre crochets qui
   relisent la source. 3. Définition anonyme temporaire (choisie). 4.
   Citations (RetroForth, Factor).

## Idées restantes, d'après DurexForth (à décider plus tard)

DurexForth (https://github.com/jkotlinski/durexforth, C64; manuel
https://jkotlinski.github.io/durexforth/, lu le 2026-10-20; licence MIT,
vérifiée le 2026-12-09, voir [C64.md](C64_fr.md)) suggère, pour
`graphic` et `play`:
- dessin: `pen` en mode inverse (XOR). Fait le 2026-11-06: `paint
  ( x y -- )` remplissage (common/flood.fs, le web en JavaScript),
  `lineto ( x y -- )` la ligne depuis le dernier point; `plot` était
  déjà un alias de `dot`, et `peek` est notre `pixel@`;
- tortue: fait le 2026-11-06 dans examples/graphics/gfx_turtle.fs,
  `back`, `turtle@` / `turtle!` (l'état sauvé et rendu exactement,
  `tree` s'en sert), `moveto ( x y deg -- )`;
- son: `voice! note! cutoff! filter!` à la SID (l'enveloppe ADSR,
  `adsr`, et les voix de `play`, séparées par des virgules, sont faites
  depuis 7.0.11.11);
- les autres réglages (`zoom`, `width`, `height`, `key-hold`) sont
  encore des valeurs avec `to`, contrairement à `color`, `wave`,
  `beep-volume`.

## Autres projets à créditer ou dont s'inspirer

Vérifiez un projet en ligne avant de le nommer dans le README («
Inspiration »), NOTICE ou une liste d'idées. Bifurcan, un temps suggéré
comme Forth pour Uxn, est un programme Tal (une horloge), pas un Forth.

Autres candidats de r3forth: bdash (Boulder Dash, sprites propres
nécessaires), sokoban (niveaux de licence peu claire), démos de terminal
(feu, matrix, tore), util/penner.r3 (assouplissements), lib/sdl2poly.r3
(remplissage de polygones). D'eForth Windows: plus d'exemples
d'inférence (`INFERENCE/docs/*.odt`), extras `3Dmodelisation` /
`dumpTool`, autres projets en amont (lotto, 6809, flog, BMP, HTTP).

## Autres Forth, pour comparaison (ne font pas partie de ce dépôt)

- gforth 0.7.9 n'embarque pas SDL. Il existe des liaisons:
  `JeremiahCheatham/Gforth-SDL2-Bindings` (52 fichiers, SDL2 + image +
  mixer + ttf, API brute, énumérations d'événements suffixées `_ENUM`),
  `foggynight/gforth-sdl2` (généré par SWIG, copie dans
  `garvalf/forth-is-fun` `gforth/lib` avec seulement SDL, événements,
  rendu, scancode, timer, vidéo, plus une petite aide `sdl_init.fth` et
  la tortue `forthtoise.fth`), et la cartouche `magnoquill-gforth.fth`.
- Elles utilisent `c-library` (du C compilé au chargement, demande gcc +
  libsdl2-dev; flottants et structures possibles) et sont en
  correspondance 1:1 avec l'API C; gforth a besoin de listes de mots
  sensibles à la casse (`table >order`) pour éviter le même conflit
  `SDL_Quit`/`SDL_QUIT`. Cette branche utilise `dlopen` (seul le `.so`
  est nécessaire), a un vocabulaire de haut niveau, et est la seule qui
  tourne aussi dans un navigateur.

## Portages vers des plateformes rétro (analyse du 2026-10-29)

Faite à la lecture du dépôt, sans rien compiler. Ce qui compte: un
compilateur C 32 bits pour la cible, assez de RAM, l'ordre des octets.
Le noyau est en C/C++ avec des cellules de la taille d'un pointeur (32
bits minimum); le port GBA tient dans 288 Ko de RAM sur un ARM7 à 16,8
MHz; `lugforth-mini` fait 150 Ko sur PC. `common/*.h` ne gère pas
l'ordre des octets: tout a été testé en petit-boutiste.

Réalistes, du plus utile au moins utile:

1. **Atari ST** (68000, 8 MHz, 512 Ko à 4 Mo): le meilleur candidat.
   Compilateur `m68k-atari-mint-gcc`; fichiers par GEMDOS, console et
   clavier par BIOS/XBIOS, écran par la mémoire vidéo. Risques: le 68000
   est gros-boutiste (accès par octet à une cellule, `w@`, `l@`,
   chaînes, dictionnaire) et refuse les accès mot à adresse impaire (`@`
   et `,` s'ils le supposent permis). Hatari est installé sur ce PC; le
   compilateur croisé manque.
2. **Amiga** (68000, 512 Ko ou plus): mêmes risques, chaîne
   `m68k-amigaos-gcc`; FS-UAE est installé ici.
3. **DOS 386** (DJGPP, 32 bits protégé): le plus facile, cellules de 32
   bits, petit-boutiste, mode VGA 13h. Commencé le 2026-10-31:
   `ports/dos`, voir [PORTS_fr.md](PORTS_fr.md).
4. **Nintendo DS** (ARM9, 4 Mo): très proche de la GBA (devkitARM).
5. **PlayStation 1, N64, Dreamcast, PSP** (MIPS, SH4, GCC): faisables
   mais lourds en pilotes pour peu d'intérêt.

Peu réalistes:

- **C64, Atari 8 bits, ZX Spectrum, Amstrad** (6502, Z80, 64 Ko):
  cellules de 32 bits trop lentes, noyau de 150 Ko trop gros pour 64 Ko,
  chaînes C limitées (cc65 est un C89 partiel, llvm-mos plus complet).
  Il faudrait un autre Forth à cellules de 16 bits écrit en assembleur,
  comme DurexForth (cité plus haut): un projet à part (voir
  [C64.md](C64_fr.md)).
- **Sega Mega Drive**: 68000 correct mais 64 Ko de RAM, seulement avec
  un noyau réduit.
- **Atari Falcon, TT**: un Atari ST en plus gros.

Autre voie pour les machines très anciennes: la machine virtuelle
Uxn/Varvara que Lugforth exécute déjà (`examples/system/varvara`);
plusieurs plateformes anciennes ont une implémentation Uxn (à vérifier
lesquelles).

Pour un Atari ST: installer le compilateur croisé 68k; compiler le noyau
en simulateur POSIX avec un ordre d'octets inversé fictif, ou sous
`qemu-m68k` / `hatari`, pour trouver les accès non portables; écrire
`crt0` et les mots d'entrée/sortie et d'écran sur le modèle du port GBA.

## C64

Étudié le 2026-12-09 (prérequis, DurexForth): voir
[C64.md](C64_fr.md).

## Unifier les mots graphiques, sortir du nom `sdl2` (2026-10-29)

Décision de principe, renommage plus tard. Les mots courts (`dot`,
`box`, `line`, `flip`, `pressed?`...) tournent déjà là où il n'y a pas
de SDL: le framebuffer du matériel nu (`ports/baremetal/sdl2.fs`,
`screen.h`), le canvas du web (`ports/web/sdl2.fs`), à côté du vrai SDL2
chargé par `dlopen` sous Linux, Windows et macOS. Le nom `sdl2` et les
fichiers `sdl2_*.fs` sont trompeurs. Seuls `sdl2-image`, `sdl2-ttf` et
`sdl2-mixer` sont vraiment liés à SDL2.

Fait le 2026-10-30 pour les exemples: les programmes
`examples/*/sdl2_*.fs` (jeux, graphismes, musique, le synthé FM, les
planches de tuiles, les pages web) sont maintenant `gfx_*.fs`, toutes
les références changées; aucun alias gardé (les URL des pages de démo web
ont changé, et le fichier `.ini` du bureau qui nomme un ancien chemin
est à corriger). Le vocabulaire `sdl2` et les fichiers de bibliothèque
(`ports/posix/sdl2*.fs`, `ports/web/sdl2.fs`) gardent leur nom. Décidé:

- Les mots directement inspirés de SDL2 gardent une API compatible avec
  SDL2 (noms et arguments), pour ceux qui portent du code C.
- Le reste passe au préfixe `gfx_`: fichiers d'exemples `gfx_*.fs` au
  lieu de `sdl2_*.fs`, et un vocabulaire neutre (`gfx`; `gfx-on` existe
  déjà pour `graphic`). `sdl2` reste un alias qui charge la nouvelle
  couche, pour que ni exemple ni doc ne casse; les anciens noms de
  fichiers restent des alias un temps.
- Le son va sous le même parapluie: `gfx_` partout (décision du
  2026-10-29, l'idée d'un vocabulaire `snd` est abandonnée).
- `graphic` (dessin à l'invite) est déjà la moitié de cette couche
  neutre: les réconcilier.
- Les docs (`07_GFX.md`, `09_GFX-words.md`, `08_GFX-web.md`) deviennent des
  docs graphiques avec une section pour les liaisons SDL2.

Fait le 2026-11-06: le vocabulaire est `gfx` (posix, web, les cartes et
DOS: `vocabulary gfx` dans chaque sdl2.fs). Avant le chargement, `gfx`
et `sdl2` sont tous deux le chargeur; la source chargée finit par
`: sdl2 ( -- ) gfx ;`, donc `sdl2`, `sdl2 definitions` et `also sdl2`
marchent toujours, et `gfx-abc` est `sdl2-abc`. Les exemples, les tests
qui tapent des commandes (EFI, Pi, DOS) et les docs des utilisateurs
disent `gfx`; les docs `SDL2*.md` sont maintenant `GFX*.md` (avec
`_fr`), et disent que l'ancien nom marche toujours. Gardés exprès: les
noms de fichiers `ports/*/sdl2*.fs` (que les utilisateurs ne voient
pas), le vocabulaire caché `sdl2` des lecteurs ABC de l'esp32 et du
pico, et le `also sdl2 definitions` de lib/abc.fs (son test simule un
vocabulaire `sdl2`). Les chargeurs des compléments ont eu aussi des noms
neutres, puisque sur les cartes et le web ils ne font que choisir `gfx`:
`gfx-image`, `gfx-font`, `gfx-sound` (anciens noms `sdl2-image`,
`sdl2-ttf`, `sdl2-mixer` gardés; pas de `gfx-font` sur le web, qui n'a
pas de mots de texte); le tableau « Noms » de 07_GFX.md dit ce que fait
chacun et où. Encore ouvert: `graphic` et `gfx` ne font qu'une couche en
pratique (`graphic` charge `gfx`), la taille de l'écran ci-dessous.

Ouvert, pour plus tard: où se définit la taille de l'écran. Les
programmes supposent une taille (Space Invaders 224x240, magnoquill
800x800), mais la GBA fait 240x160, la console EFI 640x480 et le canvas
web est choisi par la page. Le contrat devrait dire comment un programme
demande la taille (`screen-w`, `screen-h`?) et s'il doit s'adapter
(magnoquill a déjà un mode petit écran) ou si la couche met à l'échelle.

Ouvert, pour plus tard (2026-11-30): un port rétro sur une machine « 16
bits », l'Atari ST d'abord. Le noyau veut GCC (goto calculés, `&&
OP_...`) et des cellules d'au moins 32 bits: le 8086/286 (segments,
`gcc-ia16`) et les processeurs 8 bits (6502, Z80, 65816: pas de GCC
utilisable) sont exclus; le 68000 a des registres de 32 bits et un
espace plat. Candidats: Atari ST (`m68k-atari-mint-gcc`, TOS/GEMDOS,
essai dans Hatari; un 1040ST, ou un 520ST pour le noyau seul) et Amiga
(`m68k-amigaos-gcc` de bebbo, dos.library, son et graphisme; 1 Mo). But:
les mots du Forth 2012 (les 406 d'ANS), pas ceux de posix. Un strict
minimum pour l'ST: les trois niveaux d'opcodes, `phase1`, `phase2`,
`interpret_control`, les fichiers, l'édition de ligne; pas de flottants
(les primitives flottantes font environ 3 Ko: les ~50 mots de FLOATING manqueraient), pas de
layers, `see` sans son source C (`-DLUGFORTH_NO_SEE_SOURCE`), pas
d'éditeurs, de graphisme ni de son. Mesure: `lugforth-mini` de posix
fait 178 Ko (64 bits, avec symboles); le source du noyau C
(`common/*.h`) fait 36 Ko, l'essentiel du poids est le Forth de
démarrage compilé dans le binaire. Pas essayé: la première étape est
d'installer le cross-compilateur et de voir si le noyau mini compile sans
flottants (cellules de 32 bits comme sur le web: `*/` pour le 16.16).

## Mots de TIC-80: ce qui reste à porter (2026-12-04)

`gfx-tic80` (lib/tic80.fs) a toute l'API du Forth de TIC-80 sauf
ceci, dans l'ordre où cela compterait pour une cartouche:

* La stéréo: le son est mixé en mono; l'octet de stéréo (`$14000`) et
  les volumes gauche et droit de `SFX` et des registres sont lus comme
  un seul.
* Le segment de blit (`$3FFC`): `SPR`, `MAP` et `FONT` lisent toujours
  les tuiles à 4 bits par pixel, jamais 2 ou 1, et jamais les autres
  pages.
* Le rappel de remap de `MAP` et les rappels `SCN`, `BDR`, `OVR` (les
  effets par ligne en ont besoin).
* La bordure autour de l'écran (TIC-80 dessine 8 pixels de la couleur
  de bordure autour des 240x136) et sa couleur par ligne.
* La police alternative de `PRINT` (`alt` vrai: altfont.inl de TIC-80,
  des caractères plus petits).
* `PMEM` gardée dans un fichier d'une partie à l'autre (TIC-80 la garde
  par cartouche).
* `SYNC` des banques 1 à 7 (et les sections `<TILES1>`... qu'une
  cartouche porte pour elles, sautées au chargement aujourd'hui).
* `FFT` et `FFTS` (toujours 0: pas d'entrée sonore).
* Sur le web, un `MAP` plein avec une couleur transparente coûte ~25 ms
  par image (une boucle Forth par pixel): un mot JS le ramènerait près
  de 3 ms.
* Sur le Raspberry Pi et le PC EFI: leur démarrage ne charge pas
  common/tic80.fs. Il faut, dans ports/baremetal/sdl2.fs,
  `draw-indexed` et `draw-indexed-key` (une copie par la palette vers
  le framebuffer), `audio-queue` et `audio-queued` (sur mixer.h /
  sound.h), `pad-button?` (toujours 0 sans pilote de manette USB), puis
  `needs ../../common/tic80.fs` au démarrage. L'image est calculée en
  Forth: peut-être assez rapide sur un vrai Pi 3, lent sous QEMU
  raspi3b.

## Taille et complexité (revue du 2026-12-05)

Une revue après les mots de TIC-80 et les layers en arbre
(2026.12.04.15). Aucune régression trouvée : `ninja posix`, `make -C
examples test-ports`, les tests de TIC-80 et de la console,
`editors_pty_test.py`, `ninja forth2012` et les 15 pages de jeux dans
Chromium sans écran passent tous. `make -C examples smoke` échoue sur 5
exemples seulement là où SDL2_image et SDL2_mixer manquent (pareil
avant le changement).

Croissance du 2026-11-06 au 2026-12-04 (lignes, tests exclus du cœur) :

| | 2026-11-06 | 2026-12-04 |
|---|---|---|
| cœur : `common/`, `ports/posix`, `ports/web` | 12985 | 17292 (+33 %) |
| `examples/` (`.fs`) | 19739 | 25279 (+28 %) |
| `docs/en` (sans 12_WORDS.md) | 5094 | 6768 (+33 %) |

89 commits en novembre ; 1575 mots dans 20 vocabulaires à l'invite.

Ce qui reste sain : le noyau reste petit, les gros ajouts se chargent à
la demande (`gfx-tic80` est une chaîne source compilée quand on le
demande), `layers-base` donne le standard seul et Forth 2012 passe
toujours, et chaque ajout vient avec ses tests.

Ce qui pèse :

- Trois fichiers portent l'essentiel du risque :
  `ports/posix/sdl2_console.fs` (1565 lignes), `ports/web/platform.fs`
  (1367), `common/tic80.fs` (1052). Les découper par sujet avant d'y
  ajouter.
- Un mot existe souvent en deux ou trois exemplaires (posix, web, Haiku
  ou IUP) : chaque changement se fait et se teste plusieurs fois.
- Les notes de développement atteignent 3600 lignes : `FEATURES.md`
  (1343) et `PORTS.md` (1043) se lisent mal d'un bloc. Découper
  `FEATURES.md` par domaine (jeux, graphisme, son, éditeurs).
- La layer `apps` mélange des jeux de mots très différents (éditeurs,
  TIC-80, httpd, OpenGL).
- Jamais testé en vrai : les manettes (`pad-button?`), Android, les
  pages tactiles sur un vrai téléphone.
- Petits points : `graphics` a son propre vocabulaire nommé
  `internals`, si bien que l'arbre de `layers` montre `graphics` et
  dessous `internals`, facile à confondre avec l'autre ; `words-of
  tic80-loader` montre des noms d'aides (`ts-m`, `ts-b`, `ts-a`).

Conseil : consolider avant le prochain gros ajout.

## Un noyau minimal : combien de primitives en C au moins ?

Fait le 2026-12-11 : `ports/tiny` (voir son `README.md`) démarre sur 8
primitives, `exit @ ! sp@ rp@ 0= + nand`, plus `key` et `emit`, avec
l'interpréteur et le compilateur en Forth, et passe les tests core de
Forth 2012. Ses mots communs viennent des sources de `lugforth`.

Le prix est la vitesse : les tests core prennent 14 s contre 0,15 s. Le
`LOOP` commun de `boot.fs` prenait ici 82000 pas par tour : écrit avec le
test « index = limite » il en prend 2000 (fait), et en neuvième primitive
200 (voir le `README.md`).

sectorForth emploie les mêmes primitives, mais son interpréteur et `:`
`;` sont en assembleur (vérifié dans son source).

Ce qui pourrait suivre :

- Un niveau intermédiaire d'environ 39 primitives (pile de retour, `c@
  c!`, décalages, analyse du source et `:` en C) : assez petit pour être
  lu, bien plus rapide. Estimé d'après la liste de
  `common/primitives.h`, pas construit.
- Prendre plus de mots à la source commune : donner une ligne `FORTH()`
  aux mots qui n'existent qu'en C, pour que `prelude.fs` et `rest.fs`
  rétrécissent.

## minos2, l'interface graphique de Gforth 1.0: ne vaut pas un portage (2026-12-14)

Compté avec Gforth 1.0.2 (`require minos2/widgets.fs`, mots avant et
après): environ 1 090 mots en propre (vocabulaires `minos` 1 076 et
`m2c` 12), 190 de plus dans `forth`, et les liaisons qu'il charge:
`opengl` 2 379 mots, `freetype-gl` 215. Environ 3 870 en tout, trop
pour Lugforth.

- Les liaisons sont inutiles: Lugforth a ses propres mots `opengl`
  (`lib/gl.fs`) et le texte SDL2.
- Les widgets reposent sur le système d'objets de Gforth
  (`objects`/`oof`), et Lugforth a déjà les mots `ui` (IUP, web,
  Haiku).
- Si une idée est voulue, la prendre seule, au-dessus de `ui`: des
  boîtes qui s'étirent (`hbox`/`vbox` avec ressorts), en quelques
  dizaines de mots.

## Le tissu : un pas entier en C, ou sur la carte graphique (2026-12-19, pas fait)

`examples/graphics/cloth.fs` calcule un pas avec les mots sur des
tableaux de flottants : une cinquantaine de passages sur les tableaux
par pas, 66 à 82 ms par image en 100 x 100. Taichi fait 128 x 128 en
temps réel sur une carte graphique.

- Un mot en C pour tout le pas (ressorts, vitesses, contacts) : deux
  boucles au lieu de cinquante passages, peut-être 3 à 5 fois plus vite
  (pas mesuré). Écarté par le mainteneur : un mot pour une seule démo
  dans le noyau de toutes les plateformes, son jumeau en JS pour le
  web, les formes écrites en C (ou une table de plans passée au mot),
  la démo qui ne montre plus Forth. Une bibliothèque à part (FFI, comme
  `ports/iup`) ne marcherait pas sur le web.
- Plus petit et général : des mots sur des vecteurs 3D (une longueur,
  une normalisation, un gather de x y z d'un coup) qui réduisent les
  passages, peut-être 1,5 à 2 fois plus vite, utiles ailleurs aussi.
- La vraie façon de Taichi : le pas dans un shader avec les mots
  `opengl` (natif et WebGL 2), en démo à part, sans toucher au noyau.

## Un conteneur de projet : plusieurs fichiers en un (2026-12-19, prototype fait)

Demande : une « image disque » pour travailler ou exécuter sur
plusieurs fichiers dans un seul objet, comme Smalltalk. Décision du
mainteneur : un **conteneur de fichiers**, pas une image mémoire. Raisons
d'écarter l'image mémoire (`save-image`) : les adresses absolues, les
mots différés et tout ce qui est hors de la mémoire Forth (fenêtre
SDL2, tampons OpenGL, fichiers ouverts, fils, sons) ne survivent pas à
un rechargement ; les cellules font 64 bits sur POSIX et 32 sur le web,
donc une image ne voyagerait pas d'une plateforme à l'autre ; et c'est
un blob sans `git diff`, le contraire de ce dépôt. Ce qu'elle
donnerait (un démarrage sans `include`, une session reprise au milieu)
est étroit. Le repli pour l'état d'une session : un mot qui ré-écrit en
source les mots définis depuis le démarrage, relus par `include`.

Ce qui existe : `ports/posix/lib_path.fs` lit un zip (noms à plat,
entrées stockées ou compressées, collé à lugforth ou à côté) et
`tools/pack_lib.fs` en écrit un (stocké, mêmes octets sous tout Forth) ;
les blocs (`blocks.fb`) sont l'autre vieux conteneur.

Fait en prototype (voir FEATURES_fr.md, « Conteneurs de projet ») : pas
de point de montage, le conteneur est un dossier qui porte son nom, et
tous les mots de fichiers et `open-dir` prennent ses chemins
(`projet.lug/main.fs`) : fichiers et dossiers lus et écrits comme sur un
disque, sans commande zip. L'esquisse ci-dessous était le plan.

Esquisse :
- `lugforth projet.lug` (un zip) monte le conteneur : `include`,
  `needs` et les mots de fichiers lisent dedans d'abord, puis sur le
  disque ;
- un mot pour réécrire une entrée (un zip stocké réécrit à la fin, avec
  l'ancien répertoire central remplacé) ;
- des noms avec dossiers (`src/jeu.fs`), pas seulement à plat ;
- le web : le conteneur en mémoire ou dans le stockage du navigateur ;
- à trancher d'abord : un point de montage (la racine du conteneur ou
  un préfixe), le sens d'un `include` relatif à l'intérieur, et si les
  éditeurs (`ed`, `writhdeck`) sauvent dedans.

## Ataxx et Hexxagon : portés sous le nom Hexxataxx (2026-12-24, fait)

Étudié, puis fait: `examples/games/hexxataxx/` (voir FEATURES_fr.md).
Ataxx (Leland 1990, d'après *Infection* 1988) est un plateau 7x7 où une
pièce se clone sur une case à distance 1 ou saute à distance 2, et
retourne les pièces autour de son arrivée; Hexxagon (Argo Games 1993) est
le même jeu sur un hexagone de cases. Un seul moteur sert les deux, car il
ne connaît que deux tables par case (les voisins à distance 1 et 2)
construites à partir des coordonnées; les carrés et l'hexagone ne
diffèrent que dans ce code. Il reste en Forth standard avec des tableaux,
sans bitboards (les cellules du web font 32 bits).

Ouvert: la disposition de l'hexagone (cases bloquées, coins de départ) a
été écrite de mémoire, et l'original en a plusieurs; une vérification sur
le vrai jeu trancherait. Le perft 5 des carrés vaut ici 4752684, comme
dans un second programme, et non les 4752668 dont je me souvenais. Un
retournement animé des pièces comme à Reversi et un livre d'ouvertures
n'ont pas été faits. Les noms « Ataxx » et « Hexxagon » peuvent être des
marques, d'où le nom Hexxataxx.

## Gemlug: un navigateur Gemini, en terminal, gfx et ui (2026-12-24, console faite)

Gemini est un petit protocole pour le texte: `gemini://hôte/chemin` et
une ligne envoyée en TLS sur le port 1965, une ligne d'état et un corps
en retour, des pages en gemtext. Gemlug (`examples/utils/gemlug/`) se
fait comme les jeux: un moteur en Forth standard, puis les interfaces.
Le moteur et le terminal existent (FEATURES_fr.md); les fenêtres non.

Le TLS est le seul point dur. Les options, dans l'ordre de ce qui a été
essayé:

1. `libssl.so.3` par `shared-library`, comme SDL2: essayé, ça marche en
   30 lignes (SNI, TLS 1.2 et plus, le certificat par `X509_digest`).
   Linux et macOS avec OpenSSL; le nom du fichier varie (`.so.1.1`).
2. GnuTLS ou mbedTLS: de la même façon, ou dans le binaire statique
   (`posix-static-sdl`): plus lourd, et une seconde liaison à écrire.
3. `openssl s_client` comme processus: il faut savoir lancer un
   processus, ce que le moteur ne sait pas; pas sous Windows non plus.
4. Le web ne peut pas: un navigateur n'ouvre pas de socket TCP. Il
   faudrait une passerelle (WebSocket ou HTTP vers Gemini) qui n'est
   pas à nous; le site est servi en fichiers statiques. Donc pas de
   page web, ou une page où l'on règle à la main l'adresse d'une
   passerelle.

Les certificats de Gemini sont auto-signés et acceptés à la première
visite (TOFU, comme SSH): `cert-check` garde l'empreinte SHA-256 de
chaque hôte dans `$HOME/.gemlug_known_hosts`, et la console demande
quand elle change.

Pour les fenêtres: `gfx` n'a qu'une police 3x5 en ASCII (`gfx-font`
demande SDL2_ttf et un fichier de police), donc la fenêtre `ui` vient en
premier (une étiquette pour la barre d'adresse, `ui-textarea` pour le
texte ou un canvas pour des liens cliquables, `ui-list` pour les liens,
l'historique dans un menu). La lecture du réseau bloque: une courte
requête avec 10 secondes de délai va bien au terminal; dans une fenêtre
il faut `NON-BLOCK` avec `poll` et `ui-after`, ou un fil
(`lib/pthreads`), pour que la fenêtre ne gèle pas. Pas prévu: les
certificats client (6x), les images, des signets au-delà d'un fichier
d'adresses.

## Liaisons Termux:API et Termux:GUI (2026-12-24, étudié, pas fait)

À faire par une autre session, en trois étapes, chacune testée sans
téléphone puis, par le mainteneur, dans Termux. Sources lues le
2026-12-24 (GitHub): `termux/termux-gui` (`Protocol.md`),
`termux/termux-api`, `termux/termux-api-package` (`scripts/`),
`tareksander/termux-gui-c-bindings` et `-python-bindings`. La page
wiki.termux.com n'a pas pu être lue depuis la session. Rien de ce qui
suit n'a été exécuté sur Android.

Licences: les applications Termux:GUI et Termux:API sont en GPL (3.0);
les scripts de `termux-api-package` en MIT; les liaisons C et Python de
Termux:GUI en MPL-2.0. Notre code est écrit d'après le protocole, sans
copie de code: le dire dans le README et citer les projets dans NOTICE.

**Étape 1, `termux_api.fs`.** Chaque commande `termux-*` (une
cinquantaine: toast, vibrate, battery-status, clipboard-get/set,
tts-speak, notification, dialog, location, sensor, camera-photo, sms-*,
wifi-*, torch, share, saf-*, volume, brightness...) est un script shell
qui finit par `libexec/termux-api <Nom>`; l'aide lance l'application par
`am broadcast` et deux sockets Unix abstraites, la réponse arrive sur la
sortie standard. Les scripts ne montrent pas le format de la réponse: ce
doit être du JSON pour la plupart, à vérifier sur un téléphone. La
liaison lance donc les commandes: `system` (sans code de retour), la
sortie envoyée dans un fichier temporaire par `>` puis lue avec les mots
de fichiers (ou `pipe`, `fork`, `execvp`, qui existent comme appels C).
Un mot par commande (`toast ( a n -- )`, `vibrate`, `battery`,
`clipboard@`, `clipboard!`, `speak`, `notify`, `location`...) et un
petit lecteur d'un champ d'un texte JSON. Le texte d'un toast passe par
l'entrée standard, les options sont `-s -c -b -g`. Test sur Debian avec
de faux scripts `termux-*` dans un dossier placé en tête du `PATH`, qui
impriment du JSON et notent leurs arguments. Demande `pkg install
termux-api` et l'application Termux:API.

**Étape 2, `termux_gui.fs`: le client de Termux:GUI.** Le protocole
(`Protocol.md`):

1. Ouvrir deux sockets serveur `AF_UNIX` `SOCK_STREAM` dans l'espace de
   noms abstrait (l'adresse est la famille (2 octets), un octet nul,
   puis le nom; la longueur donnée à `bind` est 3 + la longueur du nom)
   et faire `listen` sur les deux: la socket principale (les appels) et
   celle des événements.
2. `am broadcast --user 0 -n com.termux.gui/.GUIReceiver --es mainSocket
   NOM1 --es eventSocket NOM2` (les noms sans l'octet nul). Le module
   se connecte aux deux. Vérifier que son uid est le nôtre
   (`SO_PEERCRED`).
3. Octet de protocole: 4 bits bas 0 binaire (protobuf) ou 1 JSON, 4 bits
   hauts la version, 0. Le module répond un octet, 0 pour accepté.
   Prendre le JSON.
4. Un message est 4 octets de longueur (non signée, gros-boutiste) puis
   un objet JSON `{"method": "...", "params": {...}}`; la réponse est
   encadrée de la même façon, une valeur ou un tableau. Les événements
   arrivent sur la socket des événements sous la forme `{"type": "...",
   "value": {...}}`.

Méthodes rencontrées: `newActivity` (répond l'id de l'activité, -1 en
cas d'erreur), `finishActivity`, une famille `create*` qui fait une vue
et répond son id (le genre de vue est un paramètre: LinearLayout,
FrameLayout, TextView, EditText, Button, Checkbox, Switch, Spinner,
ImageView, ProgressBar, WebView...; paramètres `parent`, `aid`, `text`,
`vertical`, `type`...), `setText`, `getText`, `setVisibility`,
`setList`, `selectItem`, `setChecked`, `deleteView`, et les événements
de cycle de vie et de saisie `create start resume pause stop destroy`,
`click` (`id`, `aid`, et `set` pour une case ou un interrupteur),
`longClick`, `text`, `itemselected`, `back`, `touch`. `Protocol.md` n'a
aucun exemple JSON et ne dit pas les noms exacts des méthodes qui font
un bouton ou une disposition: lire d'abord les liaisons Python
(`tareksander/termux-gui-python-bindings`) pour avoir les bons noms et
paramètres, et les écrire dans cette note.

En Forth: `tg-connect`, `tg-call ( json-a n -- reply-a reply-n )`,
`tg-wait-event` (`poll` sur les deux sockets; la socket des événements
est aussi lue pendant qu'un appel attend sa réponse), des mots pour
l'activité, les dispositions, les textes, les boutons, les champs, les
cases et les listes. Les vues faites avant que l'activité soit affichée
(événement `resume`) échouent: les créer après. Les méthodes qui
répondent échouent tant que l'activité est cachée; au plus 100 méthodes
sans réponse sont mises en file. Test avec un faux module: un programme
Forth ou shell sous Debian qui écoute les deux noms, est « diffusé »
par un faux `am` placé dans le `PATH` (il se connecte aux sockets),
prend l'octet de protocole, et répond aux méthodes avec des ids et un
scénario d'événements.

**Étape 3, un backend des mots `ui` sur Termux:GUI**
(`ports/termux/ui_gui.fs`, choisi quand `TERMUX_VERSION` existe et qu'il
n'y a pas de `liblugiup.so`): `ui-window`, `ui-label`, `ui-button`,
`ui-entry`, `ui-textarea`, `ui-check`, `ui-list` (`setList`), `ui-spin`,
`ui-progress`, les lignes et colonnes, le menu (une colonne de boutons:
Termux:GUI n'a pas de barre de menus), `ui-message` et `ui-ask` (une
activité `dialog`), `ui-after` (un minuteur fait avec l'attente des
événements), `ui-text@ ui-text! ui-value@ ui-value!`, `ui-onchange
ui-ondouble ui-onkey ui-ondark`. Voir `docs/fr/10_UI_fr.md` et
`ports/posix/ui.fs` pour les mots, et la règle de CLAUDE.md: un mot `ui`
changé va dans tous les backends. Au début sans le canevas (`ui-canvas`,
`ui-ink`, `ui-line`...): les jeux en ont besoin. Un canevas demande
`addBuffer` (un tampon `ARGB8888` en mémoire partagée; le module envoie
le descripteur de fichier par `SCM_RIGHTS`, à lire avec `recvmsg` et à
projeter avec `mmap`), un rastériseur en Forth pour les lignes, cercles
et polygones (le `ui-polygon` des jeux), et `blitBuffer`; ou une WebView
avec une page qui dessine, pilotée par `evaluateJS`. Une étape à part, à
chiffrer avant de la commencer. Ensuite `ui_widgets.fs`, `ui_gemlug.fs`
(sans canevas) et les autres fenêtres sans canevas devraient tourner
dans Termux.

À comparer avant l'étape 3: l'APK de `ports/android/build_iup_apk.sh`
donne déjà des widgets natifs (le pilote Android d'IUP), avec un
canevas; Termux:GUI sert à ceux qui font tourner Lugforth dans Termux
sans installer d'APK de chez nous. Règles à garder: la version montée à
chaque changement de code (`BUILD`, la bannière du manuel), des tests
dans `make -C examples test-ports` ou `ports/termux`, le build web non
touché (ces fichiers sont POSIX seulement), les 72 colonnes des docs et
le jumeau français de chaque note.

## Un noyau en Rattle : prouvé, mais x86-64 Linux seulement (2026-12-20, pas fait)

[Rattle](https://github.com/anthropics/rattle) (Anthropic, un aperçu de
recherche, « non maintenu, ne reçoit pas de contributions ») est un
langage proche de Rust, à types dépendants. Une fonction a des contrats
`requires` et `ensures`, écrits en AnTT, son assistant de preuve, et le
compilateur prouve que les octets x86 produits gardent le sens du
source. Un noyau de Lugforth écrit ainsi serait le seul du dépôt à avoir
une preuve : aucun accès hors des piles ou de la mémoire, `+` dépile
toujours deux cellules et empile leur somme.

Pourquoi pas un noyau pris en charge, à côté du C et du Rust :
- une seule cible, x86-64 Linux (ni web, ni Android, ni Pi, ni DOS, ni
  EFI, ni GBA) ;
- pas d'appel terminal garanti ni d'assembleur en ligne trouvé dans son
  guide, ce qui garde `ip` et les piles dans des registres dans
  `ports/rust` (`become`) ; la vitesse de `NEXT` est inconnue ;
- le compilateur s'amorce depuis les sources (pas de binaire fourni) :
  4 à 6 heures sur 12 cœurs et 32 Gio, avec Rust nightly
  `nightly-2026-08-15` ; pas pour la CI ;
- son propre README déconseille la production et liste des failles
  connues ; les preuves s'arrêtent à un modèle de x86 et de Linux,
  testé et non prouvé ;
- un interpréteur threadé qui réécrit son dictionnaire (`create`
  `does>`) est lourd à spécifier.

Ce qui vaut l'essai : `ports/tiny` (`main.c`, environ 110 lignes,
8 primitives) refait en `ports/rattle/main.rt`, hors de `ninja posix`.
La bibliothèque standard de Rattle a ce qu'il faut (`std::fs`,
`std::env`, les flux). Un tableau de mémoire, deux pointeurs de pile
rangés dedans, la boucle de `NEXT` sur `ENTER EXIT FETCH STORE SPAT RPAT
ZEQ PLUS NAND KEY EMIT`. Premier contrat à prouver : chaque accès
`get(a)` `put(a, x)` reste dans le tableau (déjà masqué par
`a & (SIZE - 1)` dans le C). Les images et `core.fs` restent les mêmes
fichiers que pour `tiny`.

Pour le compiler ici : voir la note sur le coût de l'amorçage ci-dessus ;
le compilateur ne se reconstruit pas dans une session, il faudrait un
binaire construit une fois ailleurs.

Une preuve ne garantit pas non plus le comportement voulu : le
2026-12-19, [un article](https://modulovalue.com/blog/bugs-in-a-verified-parser/)
a montré trois bogues dans la syntaxe de Rattle, dont le parseur est
prouvé. La preuve tient, mais la spécification (une grammaire écrite
comme un programme) dit autre chose que ce que ses auteurs voulaient :
un `#[allow(...)]` avant un littéral caractère dans un `match` fait
échouer le fichier, le même avant un nombre non. Le frontal (source vers
MIR) est la partie que le README de Rattle dit déjà être de confiance.
Pour un noyau Forth c'est pareil : un « jamais hors de la mémoire »
prouvé ne dit pas que `+` est le `+` voulu, seuls les tests Forth 2012
le disent. Aucun compilateur préconstruit n'est publié (versions
vérifiées à la main le 2026-12-20 : aucune).

## Un noyau en Zig : peu à y gagner (2026-12-20, pas fait)

D'après ce qu'on sait de Zig, pas essayé ici (pas de Zig sur cette
machine, `ziglang.org` n'est pas dans les hôtes permis ; le paquet
`ziglang` de PyPI pourrait suffire).

Ce que ça donnerait de plus que le C et le Rust :
- des appels terminaux garantis sans nightly : `@call(.always_tail, f,
  args)` est le `NEXT` en saut, ce que fait `become` dans `ports/rust`
  et que le C ne promet pas (le cas de g++ de `docs/fr/dev/PITFALLS_fr.md`) ;
- une seule chaîne d'outils pour beaucoup de cibles (ARM, RISC-V,
  Windows, wasm32, sans système, petits binaires statiques), là où
  `ports/` demande MinGW, musl, emsdk et le NDK ;
- `comptime` pourrait construire la table des primitives sans les
  macros `FORTH("...")` de `common/primitives.h`.

Ce que ça ne donnerait pas : pas de vitesse (LLVM, donc proche de
clang, et le C est déjà à 15 % du Rust) ; un noyau de plus à tenir à
jour avec `common/primitives.h` ; un langage encore en 0.x, dont les
versions cassent le code, le même ennui que le Rust nightly.

Mieux d'abord : `zig cc` comme compilateur C croisé pour le noyau qui
existe (ARM, RISC-V, Windows sans chaîne séparée). Un noyau Zig
seulement pour essayer `NEXT` avec des appels terminaux garantis, si le
Rust nightly devient un fardeau.

## Cellules de 64 bits sur le web, pour porter plus facilement les applications (2026-12-21, pas fait)

Le web a des cellules de 32 bits, les autres builds de 64. Les
programmes écrits sous Linux y cassent donc, ou doivent être changés:
un produit 16.16 passe par `*/` (`gfx_raycaster.fs`), et
`examples/graphics/gfx_world.fs` (hash et bruit des coordonnées) est
laissé hors du web pour cette raison. Des cellules de 64 bits là-bas
permettraient de faire tourner le même `.fs` des deux côtés.

WebAssembly le permet: les valeurs `i64` existent dès l'origine, et la
mémoire 64 bits (memory64, WebAssembly 3.0) n'est pas nécessaire, un
Forth n'utilisant pas plus de 4 Gio. Pas vérifié en ligne. Pas encore
su: comment le noyau web code sa pile et ses cellules (ni `emcc` ni
`wasm` dans `ports/web/BUILD`); en JavaScript un entier de 64 bits est
un `BigInt`, lent et lourd aux frontières avec `JSWORD:`. Lire d'abord
le noyau web (`ports/web/`, `common/`) et mesurer avant de décider. Le
chemin moins cher, s'il ne s'agit que de quelques programmes: les
écrire avec des hash de 32 bits et `*/`.

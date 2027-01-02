# Fonctionnalités et exemples: ce qui existe et comment ça a été testé

*Traduction française de
[docs/en/dev/FEATURES.md](../../en/dev/FEATURES.md) (l'anglais fait
foi).*

Éditeurs, mots SDL2, jeux et portages d'exemples, avec ce qui a été
vérifié ou non. Fait partie de [README.md](README_fr.md).

## Multimédia SDL2

Des mots courts orientés jeu au-dessus de libSDL2, pour la version POSIX
et (même source, mêmes mots) la version web. Docs complètes:
`docs/en/07_GFX.md`, `docs/en/09_GFX-words.md` (chaque mot),
`docs/en/08_GFX-web.md`. Exemples: `examples/graphics/gfx_demo.fs`,
`examples/games/gfx_breakout.fs` et `examples/music/gfx_drums.fs` (une
boîte à rythmes de 16 pas); ces deux derniers tournent aussi sans
changement dans le navigateur par `ports/web/gfx_breakout.html` et
`ports/web/gfx_drums.html`. `examples/games/gfx_roguelike.fs` utilise la
planche de tuiles `examples/games/gfx_tiles.png` (dessinée par
`examples/games/make_gfx_tiles.fs`, un programme lugforth qui écrit le
PNG à la main avec CRC-32, Adler-32 et un bloc zlib non compressé:
aucune ressource extérieure; `examples/games/make_gfx_tiles.py` est le
même programme en Python, gardé pour comparer les deux, mêmes pixels)
par `sdl2-image` (`draw-part`, `image-tint`); `ports/web/sdl2.fs` a les
mêmes mots d'image sur canevas et `ports/web/gfx_roguelike.html` exécute
le même fichier. `load-image` réessaie un nom manquant sans ses dossiers
sur les deux plateformes. `examples/music/synth/` (2027.01.02.8) est un
synthétiseur soustractif en stéréo avec chorus et réverbération, en
Forth et en virgule fixe : 23 tests sans carte son, la fenêtre essayée
avec les pilotes dummy seulement (images regardées, touches et souris
simulées), le son mesuré et pas écouté. Pour lui `gfx` a deux canaux :
`audio-stereo`, `hit-pan`, `audio-queue2`, `stereo-hook` et `mix-right`.
Tout le son mono passe par `audio-send`, qui double les échantillons ;
sur le web seuls les trois premiers existent (WebAudio).
Depuis 2027.01.02.9 le synthétiseur FM est en stéréo aussi
(`fm-spread`, `fm-chorus`, `fm-reverb`) : `music/synth/effects.fs` sous
Linux, WebAudio sur le web (mesuré dans Firefox, dans un
`OfflineAudioContext`), rien sans système. Les deux sont des clients
ALSA à leur propre nom (`midi-name`), déclarés comme synthétiseurs
logiciels, et suivent les changements de programme : les événements sont
testés avec des faux, pas avec un vrai séquenceur.
`examples/music/fm/` est un synthétiseur FM à
deux opérateurs avec clavier à l'écran et entrée MIDI, sur les deux
plateformes, volontairement gardé hors de l'interpréteur (voir son
README); l'interpréteur n'a que les crochets `render-hook`,
`active-hook`, `latency` et `scan?`. `examples/music/gfx_pianoroll.fs`
est un séquenceur piano-roll (4 pistes, motifs de 16 pas chaînables,
lecture MIDI+soundfont, export `.mid` et ABC); POSIX seulement, pas
porté sur le web. `examples/music/abc_random.fs` fait des airs
aléatoires en ABC (12 mesures, voix 1 en arpège, voix 2 en accords ou
contrepoint) et les joue en boucle sur le PC, le Pico et l'ESP32 (voir
docs/fr/dev/PORTS_fr.md); ses tests sont dans
`make -C examples test-ports`.

### Fichiers

- `ports/posix/sdl2.fs` - noyau, chargé paresseusement: taper `sdl2`
  compile le vocabulaire. Les extras se chargent de la même façon:
  `sdl2-image` (`ports/posix/sdl2_image.fs`), `sdl2-ttf`, `sdl2-mixer`.
  Tous sont tirés par `ports/posix/posix_boot.fs`.
- `ports/web/sdl2.fs` - même nom de vocabulaire et mêmes mots sur un
  canevas (état JS dans `context.sdl`, primitives `JSWORD:`). Seuls les
  mots courts y existent: pas de mots bruts `SDL_`, pas
  d'image/ttf/mixer, pas de
  `wait sdl-error window-handle renderer pen sample-rate`. Tiré par
  `ports/web/web_boot.fs`; `ports/web/BUILD` copie les pages et fichiers
  d'exemple dans `out/web`.
- Les tests ne sont PAS dans la compilation ninja. À lancer à la main:
  `SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_tests.fs`
  (22 tests) `ports/posix/sdl2_media_tests.fs` (8 tests; images: un
  BMP qu'il écrit et, depuis 2026.12.03.3, le PNG du logo à palette
  1 bit, `docs/images/lugforth_logo.png`: le lancer depuis le haut des
  sources),
  `ports/posix/sdl2_abc_tests.fs` (18 tests) et
  `examples/music/fm/gfx_fm_tests.fs` (30 tests: lecteur MIDI et
  événements ALSA, voix, hauteur). `common/forth_namespace_tests.fs`
  liste les nouveaux vocabulaires.

### Musique: soundfont et airs ABC

- `ports/posix/sdl2_mixer.fs` a `soundfont ( a n -- )` et `soundfont?`
  (`Mix_SetSoundFonts`): un fichier `.sf2` ou `.sf3`, cherché tel que
  donné, puis par son nom de base dans le dossier courant, puis dans le
  dossier du script (`1 argv`). FluidSynth ne lit que des fichiers, donc
  une soundfont ne peut pas venir de la mémoire. Charger un MIDI depuis
  la mémoire (`SDL_RWFromConstMem`, `Mix_LoadMUS_RW`) a échoué avec «
  Unrecognized audio format » et n'a pas été poursuivi.
- `sdl2-abc` (`lib/sdl2_abc.fs`, `ports/web/sdl2_abc.fs`) lit
  des airs en notation ABC et les joue. Le lecteur est partagé:
  `lib/abc.fs` définit `abc-parser` dans `internals`, un mot qui
  renvoie le source du lecteur sous forme de chaîne, que chaque chargeur
  de plateforme évalue (mots dans le vocabulaire `abc-int`, les publics
  dans `sdl2`). POSIX écrit un fichier MIDI standard dans un fichier
  temporaire fait par `mkstemps` (un nom fixe dans `/tmp` échouait quand
  un autre utilisateur l'avait créé), le supprime une fois chargé et le
  joue avec le mixer; le chargeur web programme des oscillateurs
  WebAudio. Tests: `ports/posix/sdl2_abc_tests.fs` (18). Un air s'écrit
  avec `r~ ... ~` parce que l'ABC emploie `|`.

## Éditeurs: `ed` et `writhdeck` (editors/editor.fs, writhdeck.fs, *_tests.fs)

Les éditeurs sont passés de `ports/posix/` à `editors/` (2026-10-25):
les deux mêmes fichiers servent au démarrage POSIX
(`ports/posix/posix_boot.fs`), à Windows, aux disques EFI et Raspberry
Pi (`lib/`), aux paquets de publication et au chargeur gforth.
`editor.fs` charge `eval_copy.fs` (gardé dans `ports/posix/`) seulement
quand `eval-copy` n'est pas encore défini: le démarrage PC l'a déjà, une
carte l'a dans `lib/`. Sous gforth `type` et `emit` sont des defers lus
avec `defer@`, et `emit` ne passe pas par `type` (le cache de rangées
redirige les deux là).

`ed` est un éditeur de texte en Forth; `writhdeck` est un portage de
WrithDeck (original dans `~/src/writhdeck`, Tcl/C, manuel
`writhdeck_MANUAL.md`) construit par-dessus. Les deux sont des chaînes
compilées au premier usage (`ed-src`, `wd-src`), donc pas de `|` dans le
source.

Fait dans writhdeck: lignes repliées dans une colonne centrée, mode
focus, Hemingway, mots et objectif du jour, chronomètre et compte à
rebours, plan (Échap o), tout remplacer, enregistrement automatique,
coloration txt2tags/Markdown, thèmes, menu Échap
(`w f h t o v s r g a + - c x q ?`), occurrences des mots (Échap v),
rétablir (Ctrl+Y, aussi dans ed), navigateur de fichiers (`writhdeck`
seul ou Ctrl+O: Entrée, n nouveau, / filtre, r renomme, d supprime, b
sauvegarde dans `backups/`, f favori, v fait défiler dossier / favoris /
fichiers récents; les deux listes sont gardées dans `writhdeck.rec` à
côté de l'ini, lignes `F chemin` et `R chemin`, 20 favoris et 10
fichiers récents, les fichiers choisis dans le navigateur sont notés
comme récents; `*` marque un favori dans la vue du dossier). Vitesse sur
un gros texte (670 Ko): les couleurs Markdown ne sont calculées que pour
les lignes à l'écran (`md-window`; une marque ne quitte jamais sa ligne;
`wd-scroll` marque les couleurs périmées quand `top` ou le nombre de
rangées change), pas pour tout le texte à chaque touche (c'était 0,56
s); le décompte de mots de la barre d'état est refait au plus tous les
20 fois son propre coût (`word-count`, le `word-count!` exact sert aux
statistiques). La clé ini `highlight` (yes/no) coupe les couleurs.

Seules les rangées changées sont envoyées (vue repliée): `wrap-row`
dessine une rangée dans un tampon en redirigeant `type` (`rc-type`) et
ne l'envoie que si elle diffère de la dernière rangée envoyée à cette
ligne (`rc-cache`, `rc-send`); une touche coûte environ 170 octets au
lieu de 1400. Le cache est vidé (`rc-reset`) avant et après le menu
Échap (tout recouvrement en part), quand la taille change et à chaque
chargement. La vue simple (non repliée) redessine encore tout. Un saut
loin sous le haut compte les rangées en remontant depuis le curseur
(`wrap-scroll`), pas en descendant depuis l'ancien haut. Clé ini
`open_last` (yes/no): sans fichier donné, le premier démarrage ouvre le
fichier le plus récent de `writhdeck.rec` s'il existe encore (le
WrithDeck Tcl ouvre son navigateur).

Pas de scintillement: `tick` (une fois par seconde) ne redessine que si
le minuteur tourne, si un message a été posé, si le décompte de mots est
périmé ou si la taille a changé (au repos = 0 octet envoyé au terminal;
il redessinait tout l'écran chaque seconde), et `wrap-row` écrit le
texte d'abord et efface le reste de la rangée après (il effaçait la
rangée avant d'écrire).

Numéros de ligne (Ctrl+L, clé ini `line_numbers`, vue repliée
seulement): montrés sur la première rangée de chaque paragraphe, dans
une marge de 6 colonnes; le décompte de la première ligne montrée est
gardé du dernier dessin (`line-at`, `cl-pos`/`cl-line`/`cl-len`), donc
une touche coûte quelques lignes, pas un parcours du texte (le cache est
abandonné quand le texte change avant le curseur, au chargement et après
« tout remplacer »). Position du curseur: `writhdeck.rec` garde aussi
des lignes `P position chemin` (position en octets, 50 fichiers, le plus
ancien abandonné), donc un fichier s'ouvre là où on l'avait laissé
(`cp-start` au chargement, `cur-mem` suit le curseur, enregistré par
`stats-hook` et par `cp-flush` à la fin de chaque session d'édition). Le
WrithDeck Tcl garde son propre `.writhdeck.json` (curseurs en
ligne/colonne, favoris, récents); Lugforth ne le lit ni ne l'écrit,
exprès, pour ne pas risquer de le corrompre.

Statistiques quotidiennes: les mots écrits dans chaque fichier chaque
jour (jamais diminués, sessions plus tôt dans la journée comprises) sont
gardés sous forme de lignes `S jour mots chemin` dans `writhdeck.rec`
(jour = jours depuis 1970, décalé par la clé ini `utc_offset` en heures;
seules les entrées d'aujourd'hui et celles des favoris sont gardées).
Notées toutes les 10 s pendant l'édition et sur Ctrl+S, Ctrl+O, Ctrl+Q.
`Échap s` ajoute « Today, this file / all files »; `s` dans le
navigateur liste les 14 derniers jours. Testé dans les tests unitaires
(`dstr`, `st-put`) et le test pty, nativement et sous gforth
(`python3 tools/editors_pty_test.py ports/gforth/writhdeck-gforth.fs`:
les éditeurs doivent continuer à s'y charger, lancez-le après chaque
changement de writhdeck.fs ou editor.fs). Page préc./Page suiv. marchent
(vérifié dans un pty, ed et writhdeck).

Reste à faire, d'après l'original (par ordre de priorité):
1. Détection de répétitions (même mot dans un intervalle) et correcteur
   orthographique (Hunspell par un tube `hunspell -a` ?).
2. Deuxième espace de travail (F10) et vue partagée verticalement
   (F3/F4).
3. Ctrl+Q dans un texte édité retourne au navigateur (maintenant il
   quitte); commandes modales `t s w q` de l'original.
4. Profils/schémas INI, i18n. Échap suivi aussitôt d'une lettre est lu
   comme Alt+lettre: les tests pty attendent 0,5 s entre les deux.
   Réglages: `ed` garde `editor.ini`, `writhdeck` `writhdeck.ini`, tous
   deux au format ini de WrithDeck (Tcl): `clé = valeur`, commentaires
   `%`/`#`, `[sections]` ignorées, analyseur `ini-text` dans editor.fs,
   `ini-kv` / `ini-body` / `ini-defname` / `ini-load` sont différés et
   `wd-install` / `ed-plain` les échangent. Jamais le propre
   `~/Documents/writhdeck/writhdeck.ini` du programme Tcl (ses `[keys]`,
   `[schemes]`, `[profiles]` seraient perdus). Zones de la barre d'état
   `status_left/center/right` avec des jetons (`session`, `modes` sont
   les nôtres); `dry` fait que `stype` ne fait que compter, pour mesurer
   une zone. Tests: `test-wd-ini` écrit dans out/tests, pas dans le
   répertoire personnel de l'utilisateur. Pas lancé sur les cartes (pas
   de chaîne d'outils aarch64 ni gnu-efi ici). Les deux tournent aussi
   sur la carte en matériel nu (ports/rpi, mots `ed` / `writhdeck`,
   fichiers dans /lib): les parties propres à POSIX sont sous
   `[defined] posix [if] ... [else] ... [then]` dans les chaînes de
   source, gardez-les ainsi. Les éditeurs finissent par
   `only forth ...`: un fichier qu'on `include` doit sauvegarder
   `current @` et le remettre (`current !`) à sa fin si l'appelant peut
   avoir empilé un vocabulaire (`sdl2` à l'invite en empile un), comme
   le fait varvara_rpi.fs: `definitions` après `previous` laisserait
   sinon l'appelant définir dans `sdl2`.

## Blocs et `blocks-editor` (common/blocks.fs, blocks_editor.fs) - 2026-10-31

`common/blocks.fs` (uEforth) a les mots de blocs standard et un éditeur
de lignes (vocabulaire `editor`: `l n p r a d e wipe`). Un seul tampon:
un bloc qui en charge un autre casse (la suite du premier est lue dans
le second), vérifié. `block` n'agrandit le fichier qu'à n*1024 octets,
l'écriture de `save-buffers` le porte à (n+1)*1024: `blocks-editor`
affiche `max(blocs du fichier, n+1)`. Avant `use`, tout mot de bloc crée
`blocks.fb` dans le répertoire courant (un `1 list` dans le dépôt en
laisse un).

`blocks-editor [n]` (`lib/blocks_editor.fs`, chargé par
phase_filetools.fs après visual.fs, donc dans toute amorce avec
fichiers) est une chaîne compilée au premier usage, comme `visual`: pas
de barre verticale dedans (`124 emit` dessine les barres). 63 places
éditables par ligne (la 64e est le saut de ligne de blocks.fs, déplacé
avec la ligne par couper/coller). Touches et usage: MANUAL_fr.md,
section Blocs. Mode brut comme `editor-raw` de ed (IXON et ISIG coupés,
pour que Ctrl+S, Ctrl+Q, Ctrl+C lui arrivent). Pièges rencontrés:
`vocabulary x x definitions` sans `also` remplace le haut de l'ordre de
recherche (ici termios: `[defined] new-termios` devenait faux et Ctrl+S
gelait le pty); les mots de l'éditeur sont liés à la compilation, donc
Ctrl+L charge avec l'ordre de l'appelant. Testé:
`tools/blocks_editor_pty_test.py` (17 vérifications, posix) et
`blocks()` dans tools/efi_qemu_test.py (3 vérifications: frappe sur la
ligne série, Ctrl+C/Ctrl+V, écrit sur la FAT, chargé). Pas essayé: la
fenêtre `--gui`, le Pi, Windows, l'ESP32 (la chaîne ajoute environ 7 Ko
à l'amorce).

## Portages d'eForth Windows (Marc Petremann, GPL) - fait le 2026-10-13

Source: https://github.com/MPETREMANN11/eForth-Windows (à cloner dans le
bloc-notes pour le lire). Son eForth est un ueForth (7.0.7.x), donc
lugforth (7.0.11) en charge la plupart tel quel: `value/to`, `{ }`,
`vocabulary`, `:noname`, flottants. Seules les parties Windows (GDI,
`Kernel32`, `structures` avec `L,`) ont dû être remplacées. Le projet
frère `~/src/forks/uf-9` a fait de même pour un Forth 16 bits (son
`PORTS-EFORTH.txt`).

Dans `examples/` (GPL, listés dans NOTICE; `make -C examples test-ports`
lance les tests de logique, `make smoke` celui de SDL2):
- `zmachine.fs` (+ `zmachine_tests.fs`, histoires dans `zmachine/`:
  `test.inf` v3/v5 nu, `cave.inf` un petit jeu avec la bibliothèque
  Inform 6, v5, à jouer:
  `lugforth examples/games/zmachine.fs examples/games/zmachine/cave.z5`;
  `cave_fr.inf` le même jeu en français, écrit pour la bibliothèque
  française de Lionel Ange (gitlab.com/auraes/inform6lib_fr, CC BY-SA,
  par-dessus la bibliothèque anglaise 6.12.x; PAS dans ce dépôt),
  compilé avec Inform 6.45 `-Cu`: voir l'en-tête du fichier; l'histoire
  apporte son propre alphabet et sa propre table Unicode, que
  `zmachine.fs` lit): interpréteur de Z-machine écrit d'après le
  standard 1.1, un fichier, versions 3, 4, 5 et 8, `zplay story.z5`.
  Texte seulement (pas de fenêtre haute: une ligne d'état v5 est
  abandonnée; celle de la v3 avec `-1 zm-status !`), format de
  sauvegarde propre, accents en UTF-8. Vérifié contre `dfrotz` sur
  `test.inf` (v3, v5, v8) et sur un petit jeu de la bibliothèque Inform
  6 (v5, v8: même texte, sauvegarde, restauration, redémarrage). Environ
  2 millions d'instructions par seconde. Tourne aussi sous gforth 0.7.9
  (`gforth ports/gforth/zmachine-gforth.fs story.z5`, tests:
  `gforth examples/games/zmachine_tests.fs`): trois endroits
  `[defined] gforth` dans le fichier (accept sur un terminal ou
  read-line, file-size double, ms-ticks); sortie identique à celle de
  Lugforth sur test.z3, test.z5 et le jeu de la bibliothèque z5/z8. Pas
  fait: versions 6 et 7, annulation, couleurs, son, saisie chronométrée,
  Quetzal. Fortz (GPL) n'a été qu'une inspiration, aucun code n'en est
  utilisé.
- `2048.fs` (+ `2048_tests.fs`): jeu en terminal, `2048-play`. Testé
  dans un pty; couleurs/disposition pas vues à l'œil.
- `3d.fs` (+ `3d_tests.fs`) et `gfx_3d.fs`: mathématiques, objets,
  rotation, perspective; dessin SDL2 vérifié seulement avec le pilote
  vidéo factice (comptes de pixels), pas sur un vrai écran.
- `gfx_plants.fs`: arbres et fougères 3D en fil de fer sur une grille,
  poussés au hasard (pile explicite de branches, sans récursion); les
  flèches tournent et inclinent, `p`/`o` près/loin, espace de nouvelles
  plantes; la souris aussi (glisser avec le bouton gauche pour tourner et
  incliner, molette pour zoomer). Vu sous Xvfb (2026-12-21); SDL2
  seulement, pas de page web.
- `gfx_world.fs`: dérivé de `gfx_plants.fs`, un monde en fil de fer sans
  fin où marcher: sol vallonné (trois octaves de bruit de valeur, hash des
  coordonnées) et des plantes par carré de 100 unités, poussées quand le
  carré passe à moins de 300 unités et gardées dans un cache de 64 places
  (une plante par image), qui s'estompent avec la distance. Souris: glisser
  à gauche pour regarder, molette pour zoomer, bouton droit pour avancer;
  `i` inverse le sens de la caméra à la souris (tourner la tête, par défaut
  <-> saisir le monde); touches w a s d, flèches, espace pour courir. Vu sous Xvfb avec xdotool
  (marche, glisser, molette); 3 ms par image avec le pilote factice (sans
  vrai tracé); le hash et le bruit supposent des cellules de 64 bits, donc
  pas pour le web (cellules de 32 bits).
- `inference/` (inference.fs, weather.fs, lamp_diagnosis.fs, tests,
  Makefile, READMEs): faits, règles, `infer`.
- `gfx_2048.fs`: interface SDL2 de 2048.fs (chiffres en bitmap,
  flèches/wasd/glissement à la souris, animation de glissement+pop,
  `--no-anim`); vérifié avec le pilote factice (couleurs de pixels des
  tuiles et des chiffres), pas à l'œil. Pourrait être ajouté à la liste
  Examples d'Android. Idées restantes: plus d'exemples d'inférence tirés
  de ses docs (`INFERENCE/docs/*.odt`), extras
  `3Dmodelisation`/`dumpTool`, autres projets en amont (lotto, 6809,
  flog, BMP, HTTP). Vérifié dans une vraie fenêtre X (affichage :0) pour
  gfx_2048: voir [PITFALLS.md](PITFALLS_fr.md), derniers points. Pièges
  rencontrés: `include` est relatif au fichier qui inclut; `if` au
  niveau supérieur ne marche pas (enveloppez-le dans un mot); `<# #s #>`
  prend un double, comme dans le standard (depuis 2026.10.27.2; avant,
  une cellule comme dans eForth): `n 0 <# #s #>`; `.r`, `random` ( n --
  r ) sont dans `ansi_compat.fs`, `ms-ticks 1 or rand-seed !`
  l'initialise.

## Mots ANS ajoutés à common/ansi_compat.fs - 2026-10-27

Les mots de Forth 2012 qui manquaient encore, vérifiés ensemble de mots
par ensemble de mots d'après les listes du standard avec `[defined]`:
CORE EXT, DOUBLE, LOCALS, SEARCH, STRING, MEMORY et EXCEPTION sont
maintenant complets; FACILITY n'a pas TIME&DATE (une horloge par port),
FLOATING seulement REPRESENT et les mots en double précision (les
flottants ici sont simples, F@ est SF@), TOOLS seulement CODE ;CODE
ASSEMBLER, FILE cinq mots qui vont avec les fichiers (READ-LINE
WRITE-LINE INCLUDE-FILE FILE-STATUS REQUIRE). Choix: `TO` est redéfini
en dernier, pour ranger aussi dans un 2VALUE et un FVALUE (il les
reconnaît à leur code DOES>); `C"` est compilé comme un `s"` dont le
texte commence par l'octet de comptage, donc `see` le lit;
SEARCH-WORDLIST met la liste de mots seule dans l'ordre de recherche
autour de FIND; TRAVERSE-WORDLIST saute les builtins du C (forks) et les
mots masqués (smudged); `{: a b | c -- d :}` est construit sur
`(local)`, les locales `|` commencent à 0. Tests dans
`ansi_compat_tests.fs` (posix); sur la version web ils ont été vérifiés
à la main (le cadre de test n'y tourne pas). La suite de tests forth2012
de Gerry Jackson n'a pas encore été lancée. La sortie numérique mise en
forme prend un double depuis 2026.10.27.2 (`#` divise par la base avec
trois u/mod sur des demi-cellules, `pad` fait 160 octets au-dessus de
`here` pour les 128 chiffres d'un double binaire).

## DO LOOP en C - 2026-10-27

`DO ?DO LOOP +LOOP` étaient des mots Forth (`common/boot.fs`, une
vingtaine de primitives par tour pour `LOOP`). Ce sont maintenant des
opcodes du niveau 2 (`(DO) (?DO) (LOOP) (+LOOP)` dans `internals`,
`common/primitives.h`); `opcode-as (DO) DO` dans boot.fs donne au
`DO` Forth le champ de code de l'opcode, comme `BEGIN` et `IF` sont
faits, donc `see` et les marques de utils.fs trouvent toujours un seul
mot. La pile de retour est disposée comme avant (limite, puis indice:
`I` est `R@`, `J`, `K`, `LEAVE`, `UNLOOP` inchangés). La version web n'a
pas de niveau 2 et garde les versions Forth. `see` (2026.10.27.3): un
mot dont le champ de code est celui d'un builtin, comme `DO` ou `I`,
montre `C code: DO runs the opcode (DO)` au lieu de `Unsupported`
(`opcode-of` dans utils.fs), et le xt littéral que `postpone` compile
avant `,` s'affiche `POSTPONE DO` (`known-xt?` parcourt les vocabulaires
et les builtins). `see DO` trouve le mot de compilation `do` (la casse
est ignorée); le `DO` d'exécution est dans le vocabulaire
`internalized`: `internals internalized see DO forth`. 1e7 tours de
`0 10000000 0 do i + loop` sous posix: 554 ms avant, 71 ms après. Mêmes
résultats que gforth pour `+LOOP` avec des pas négatifs et `LEAVE`.

## Jeux d'après r3forth (examples/games/gfx_tetris.fs, gfx_snake.fs, gfx_minesweeper.fs) - fait le 2026-10-19

r3forth (https://github.com/phreda4/r3, Pablo Reda, MIT, crédité dans
NOTICE) a sa propre syntaxe (`cond? ( ... )`, `:mot`, virgule fixe
48.16): son code ne se charge pas ici, les jeux sont réécrits en gardant
ses idées. Chiffres du bitmap 3x5 du casse-briques, pas de polices.
`games_tests.fs` (dans `make test-ports`) les charge avec
`tetris-no-run` etc. définis, ce qui saute la boucle de jeu
(`[defined] x [if] [else] ... [then]` à la fin de chaque fichier).
tools/efi_qemu_test.py les joue depuis la clé (vérifications par copie
d'écran). Pas vus sur le Pi sous QEMU (même sdl2.fs). `color` remet
l'alpha à 255: fixez `alpha` après `color`. Fronts des touches: `just`
garde le dernier état par touche. `gfx_mastermind.fs` (le nôtre, pas de
r3) suit le même schéma: `mastermind-no-run`, tests dans games_tests.fs,
test efi. Autres candidats de r3: bdash (Boulder Dash, sprites propres
nécessaires), sokoban (niveaux de licence peu claire), raycaster, démos
de terminal (feu, matrix, tore), util/penner.r3 (assouplissements),
lib/sdl2poly.r3 (remplissage de polygones).

## Digger (examples/games/gfx_digger.fs) - fait le 2026-11-02

Un jeu façon Digger (le jeu PC de 1983), écrit d'après les règles telles
qu'elles sont largement décrites; les niveaux sont tirés au hasard et
les images sont des rectangles. POSIX et web
(`terminal.html?run=gfx_spr.fs,gfx_digger_sprites.fs,gfx_digger.fs`);
il tourne aussi sur le port DOS (signalé par le mainteneur, le
2026-11-04).

- Le terrain fait 15 x 10 cellules de 20 x 18 pixels. La terre est
  gardée en sous-cellules d'une demi-cellule (30 x 20), si bien qu'un
  tunnel avance d'une demi-cellule et que les monstres peuvent le
  suivre: un lien entre deux cellules est ouvert quand les quatre
  sous-cellules des deux sont libres (`link?`). Les positions sont en
  pixels, 2 par pas (3 pour un sac qui tombe), un pas toutes les 16 ms
  avec la boucle à pas fixe de `gfx_pacman.fs`; un personnage ne choisit
  sa route que lorsqu'il est aligné sur une cellule.
- Les nobbins suivent une carte de distances en largeur jusqu'au digger
  (`bfs`), les hobbins vont droit sur le digger en creusant. Un sac
  au-dessus d'une cellule qui se libère vacille, tombe, se brise en or
  après plus d'une cellule, et peut être poussé le long d'un tunnel (pas
  vers le haut ni le bas). Un digger arrivé juste sous un sac et qui
  continue de pousser vers le haut le retient : il tremble mais ne tombe
  pas tant que le digger part ou lâche la touche, puis tremble encore 10
  pas (`held?`, `bag-wobble`) pour lui laisser le temps de partir. Tirer
  en poussant vers le haut contre un sac envoie le tir vers le bas.
- Les mots sont préfixés `dg-` ou ont des noms peu courants (`bag.st`,
  `mon.t`...): un nom comme celui d'un mot `sdl2` est masqué sur le web
  et sous DOS (voir PITFALLS). `walk-to ( d -- )` et `fire!` portent la
  logique pour que les tests les pilotent sans touches.
- Tests: la section « Digger » de `examples/games/games_tests.fs`
  (niveaux, tunnels, repas, série de huit, sacs, écrasement, poussée,
  carte des distances, choix des monstres, boule de feu, repas du bonus,
  apparition, vies, niveau fini). Regardé dans une vraie fenêtre X
  (Xvfb + `xdotool` + `import`) et dans Chromium sans écran par CDP
  (l'écran se dessine, les monstres sortent, le digger creuse et meurt).
- Les images ne sont plus du code: elles sont dans
  `gfx_digger_sprites.fs`, faites avec `gfx_spr.fs` et dessinées avec
  `gfx_sprited.fs` (section suivante). Le corps du digger est le
  caractère `R`: le jeu change sa couleur (`spr-pal`) pour le
  clignotement et la mort.
- Laissé de côté par rapport à l'original: la musique du mode bonus, le
  second joueur, les niveaux dessinés à la main (les 8 cartes), le
  détail des vies gagnées avec les cerises; les sons sont des bips.

## Aide (lib/help.fs) - fait le 2027-01-02

`help NOM`, `help TITRE`, `help topics`. Rien du manuel n'est dans le
binaire : `ports/posix/help.fs` est une amorce qui charge `lib/help.fs`,
qui lit `MANUAL_fr.md` (ou `MANUAL.md`) au premier appel.

- Les endroits cherchés sont dans `hp-find` : `$LUGFORTH_DOC`, à côté de
  `lugforth`, l'arbre des sources, `../share/doc/lugforth`, `/usr`, puis
  `docs/` dans `lugforth.lug`.
- Un mot est trouvé dans la première colonne des tableaux du manuel ;
  puis les sections qui le nomment sont énumérées. Sinon le nom est un
  titre.
- Le texte des mots standard est dans `tools/words_ans.txt`, lu par
  `tools/words_reference.py` pour faire `12_WORDS.md`.
- La langue est celle du système, ou celle de `help-fr` / `help-en`. Les
  descriptions en français sont dans `tools/words_fr.txt` : le mot, le
  CRC-32 de l'anglais traduit, le français. `words_reference.py` nomme
  les mots qui n'en ont pas, ou dont l'anglais a changé depuis.
- Sur un terminal ou dans la fenêtre console, le mot est en rouge,
  « À lire : » en couleurs inversées, les sections en italique
  (`hp-sgr`). Rien de cela dans un tube, ni avec `NO_COLOR` ou
  `TERM=dumb`. La fenêtre console n'a pas d'italique.
- Sans l'amorce (Windows, web, cartes) `help NOM` montre `info`.
- Tests : `lib/help_tests.fs`, dans `ninja posix`.

## Paquets (lib/pkg.fs) et make install - fait le 2027-01-02

`lugforth --pkg commande`, ou `lib-needs pkg` et les mots `pkg-...`.
L'idée est celle de BasicForth (des sources, un commit de 40 chiffres) ;
le code est à nous. L'option est prise dans `ports/posix/autoboot.fs`,
qui charge la bibliothèque et lance `pkg-main`.

- `lib-needs NOM` trouve `packages/NOM/NOM.fs` (`lib-pkg?`,
  `ports/posix/lib_path.fs`) après `lib/` et les zips : un paquet ne
  peut pas remplacer une bibliothèque de lugforth.
- Ce que dit une liste entre dans des commandes du shell : noms, commits
  et adresses sont vérifiés caractère par caractère (`e-good?`), puis
  mis entre guillemets (`cq`). git ne lance aucun hook et ne demande
  rien. Les descriptions sont affichées sans caractères de contrôle.
- Un paquet est cloné à part (`packages/.new-NOM`), vérifié, puis
  déplacé. Des fichiers changés à la main arrêtent `remove`, `upgrade`
  et `rollback`.
- Pas de dépendances entre paquets : celui qui a besoin d'un autre le
  dit par `lib-needs`, qui échoue s'il manque.
- Aucune source n'est livrée avec lugforth : il n'y a pas encore de
  liste officielle.
- Tests : `lib/pkg_tests.fs` (40 commandes, dans `ninja posix`), dépôts
  locaux seulement. Essayé à la main en https. Pas essayé sur macOS,
  Haiku ou Termux. Windows n'a pas `--pkg`.

Le `Makefile` ne fait qu'appeler ninja. `make install` ne construit
rien, pour que `sudo` ne laisse pas de fichiers de root dans `out/`.
`uninstall` enlève les fichiers par leur nom : avec `PREFIX=~/.local`,
`share/lugforth` contient aussi les réglages et les paquets.

## Floe (examples/games/gfx_floe.fs) - fait le 2027-01-01

Un casse-tête de glisse sur la banquise, demandé après avoir vu Dark
Star pour BasicForth
(https://github.com/bblodget/basicforth-dark-star, GPL v2 ; ses niveaux,
son histoire et ses dessins viennent de jeux plus anciens sans licence
indiquée). Seule la mécanique est gardée, celle de The Tinies
(Macintosh, 1991) : le code, les 24 tableaux et les dessins sont à nous.
Un manchot glisse et mange les poissons au passage ; un phoque glisse
aussi, s'arrête devant un poisson, et sert de butée au manchot. Pas de
chronomètre : les coups sont comptés face à la plus courte solution.

- `floe.fs` : les règles, en Forth standard (`fl-can? fl-step
  fl-slide`), et la lecture des tableaux. Un tableau finit par sa plus
  courte solution, `rdlu` pour le manchot et `RDLU` pour le phoque ; le
  jeu la montre (`h`).
- `floe_solve.fs` : recherche en largeur sur les positions (manchot,
  phoque, poissons restants, dans une cellule) avec une table de
  hachage. Il tourne aussi sous gforth.
- `floe_make.fs` : tire des tableaux au hasard, en miroir pour qu'ils
  semblent faits à la main, et garde ceux dont la solution a la longueur
  et les coups du phoque demandés. Les 24 prennent environ 3 s avec
  `lugforth-jit` ; un autre `fm-seed` en donne d'autres. Sa sortie, la
  licence en tête, est `floe_levels.fs`.
- `gfx_floe_sprites.fs` : des dessins 16x16 pour `gfx_spr.fs`, tramés.
  Les ombres, la traînée, le titre et son aurore sont tramés par le
  programme (`fg-dither`, `fg-row` : une table de Bayer 4x4).
- Une image n'est dessinée que si quelque chose a bougé (`fg-dirty`), et
  tous les 24 pas pour les poissons : la trame coûte des milliers de
  petits rectangles (environ 4 ms l'image sur un PC).
- Tests : `floe_tests.fs` (règles, chaque tableau résolu de nouveau et
  sa solution jouée, reprise au-delà des 256 coups retenus, solution
  montrée). Images lues avec `SDL_RenderReadPixels`. La page
  `gfx_floe.html` a été jouée dans Firefox sans fenêtre : tableau 1 aux
  flèches, SWAP et HELP dans une fenêtre de 390x780. Le stick n'y a pas
  été essayé, ni la page sur un téléphone.

## Sprites et éditeur de sprites - fait le 2026-11-02

`examples/graphics/gfx_spr.fs` (POSIX et web): un sprite est une grille
de caractères (jusqu'à 63 x 63), un par pixel; `.` est transparent, tout
autre caractère est une couleur d'une palette commune
(`$rrggbb caractère spr-pal`, lue à chaque dessin: une couleur peut
changer). Un fichier de sprites est du Forth ordinaire:

    $b89a58 98 spr-pal              \ la couleur de 'b'
    16 16 sprite: coin
      s" ....bbbb........" spr-row   ...
    ;sprite
    coin 10 20 spr-draw             \ aussi spr-drawn ( spr x y échelle -- )

`;sprite` découpe la grille en une courte liste de rectangles
(gloutonne, une couleur chacun, `spr-build`): un sprite coûte quelques
`box`, pas un par pixel; `spr-source` réécrit le texte. Les sprites sont
listés dans `spr-all` / `spr-count`. Testé dans la partie "Digger" de
`examples/games/games_tests.fs` (découpage, aller-retour du source).

`examples/graphics/gfx_sprited.fs` (POSIX, SDL2) est l'éditeur:
`lugforth examples/graphics/gfx_sprited.fs` ouvre
`examples/games/gfx_digger_sprites.fs` (un autre fichier: voir l'en-tête
de l'éditeur). Souris: le bouton gauche peint, le droit efface, le
milieu prend la couleur; un clic sur une couleur ou sur un nom la
choisit. Touches: `s` sauvegarde (les lignes de commentaire du début
sont gardées), `u` annule (un pas), `c` efface, `h` `v` retournent, `r`
`e` tournent d'un quart (dans le sens des aiguilles, ou à l'inverse; un
sprite qui n'est pas carré tourne au milieu de sa propre taille et ce
qui dépasse est coupé), les flèches décalent (en rebouclant), `y` copie
le sprite et `p` le colle sur un autre sprite existant choisi ensuite
(depuis le coin haut gauche, ce qui manque est transparent), `d`
duplique le sprite, `n` une nouvelle couleur, `1 2` `3 4` `5 6` rouge,
vert, bleu en moins et en plus, Tab sprite suivant, Échap quitte sans
sauvegarder. `o` (ou le bouton OPEN en haut à droite) ouvre un autre
fichier: une liste des dossiers et des fichiers qui ne contiennent que
des sprites (chaque ligne d'un candidat est lue d'abord, car inclure un
autre fichier l'exécuterait), flèches et Entrée ou un clic, Échap
annule, `..` remonte; avec des changements non sauvegardés, `o` demande
deux fois. Si le fichier ne peut pas être chargé, l'ancien revient. La fenêtre montre le sprite sur la couleur de la terre, à
taille réelle et agrandi, avec le nombre de boîtes. Essayé dans une
vraie fenêtre X (Xvfb): les sprites se chargent, un pixel est peint, le
fichier est écrit et se recharge à l'identique. Pour importer une image,
rien encore: un PNG pourrait être lu avec `load-image` et un moyen de
lire les pixels (pas regardé). Pas fait: créer un sprite d'une taille
donnée depuis l'éditeur (dupliquer un sprite, ou commencer le fichier à
la main), une version web de l'éditeur (il faut écrire des fichiers).

Pièges rencontrés en route (aussi dans PITFALLS): sur le web `color` et
`box` ne sont les vrais qu'après `sdl2`; une bibliothèque chargée en
premier (`run=` liste les fichiers dans l'ordre) recevait les versions
du graphisme de la console, qui font `evaluate` à chaque appel et
mouraient après une cinquantaine d'appels avec
`objects[op] is not a function`. Mettre `sdl2` en tête d'une
bibliothèque. Dans une bibliothèque partagée par des jeux, ne pas
prendre de noms courts qu'un jeu peut définir (`cell`, `bx`): les tests
des jeux en chargeaient un qui changeait `cell` au milieu de
`spr-build`.

## Corridor, un jeu de tir sur rails en fil de fer (examples/games/gfx_corridor.fs) - fait le 2026-11-02

Un jeu de tir dans l'esprit de Star Fox sur un écran vectoriel, d'après
une maquette de l'utilisateur (lignes cyan, soleil rouge, tours des deux
côtés, grille au sol, un petit vaisseau blanc). POSIX et web
(`gfx_corridor.html`, ou `terminal.html?run=gfx_corridor.fs`); il tourne
aussi sur le port DOS (signalé par le mainteneur, le 2026-11-04). Que
des lignes, pas d'élimination des parties cachées.

Sur téléphone `gfx_corridor.html` ajoute la couche tactile (plus bas):
un glissement n'importe où sur le jeu pilote le vaisseau comme une
raquette dans Breakout (`cr-touch`: le vaisseau suit le mouvement du
pointeur, en relatif, donc le doigt ne le cache pas), un levier
analogique en bas à gauche fait pareil à une vitesse qui suit la
poussée (la page déplace le pointeur du jeu bouton tenu, le fichier
Forth n'en sait rien), et des boutons TIR, PAUSE, OK. Un toucher après
la fin rejoue.

- La 3D tient en une division de perspective: un point (x y z), z étant
  la distance à la caméra, va à la colonne `cx + (x - camx) * f / z` et
  à la ligne `hy - (y - camy) * f / z` (f = 120). `cr-wline` coupe
  d'abord le segment au plan proche (z = 20, interpolation entière: cela
  marche avec des cellules de 32 bits), puis le trace avec `line`. La
  caméra suit les 3/4 du x du vaisseau et la moitié de son y: le
  vaisseau reste bas et le monde glisse.
- Le monde vient vers la caméra: chaque chose a un `z` qui diminue de la
  vitesse à chaque pas (la même boucle à pas fixe de 16 ms que le
  digger). Les choses: tours (deux rangées, créées au loin quand la
  dernière défile), piliers (hauts ou bas) et barres flottantes à
  éviter, chasseurs (un octaèdre qui tourne et se balance, 12 arêtes)
  qui tirent un projectile visé sur le vaisseau, nos lasers (deux, aux
  ailes), explosions (huit rayons qui grandissent). Les emplacements
  sont des tableaux de drapeaux (`bd.on`, `ob.on`, `en.on`...) et
  `cr-free` en trouve un.
- Coups: un laser tue un chasseur (100) ou brise un pilier ou une barre
  (50); toucher un obstacle, un chasseur ou un projectile coûte un
  bouclier sur six et donne 50 pas d'invulnérabilité (le vaisseau
  clignote); plus de bouclier, fin de partie. La vitesse et le rythme
  des choses montent avec le niveau (un niveau tous les 12000 unités de
  trajet).
- La barre rouge du bas est la jauge de bouclier. Le vaisseau s'incline
  (ses ailes sont décalées par `cr-bank`, un cran par pas) quand il
  tourne.
- Touches: flèches ou wasd, espace ou `f` tire (maintenu: une rafale),
  `p` pause, Échap quitte, `r`, espace ou entrée après la fin.
- Les mots sont préfixés `cr-` (un nom partagé comme `cell` ou `just` a
  une fois heurté un autre jeu dans les tests). Le soleil est un disque
  de lignes d'un pixel avec deux bandes noires.
- Tests: la partie "Corridor" de `examples/games/games_tests.fs`
  (projection, appels de coupe, tours, laser et chasseur, chocs avec
  pilier et barre, invulnérabilité, fin de partie, un vol de 3000 pas
  qui laisse la pile propre, projectiles visés). Regardé dans une vraie
  fenêtre X (Xvfb) avec les touches maintenues.

## Lode Runner (examples/games/gfx_loderunner.fs) - fait le 2026-11-04

Un Lode Runner (le jeu de plateformes de 1983), écrit d'après les règles
telles qu'on les décrit; les cinq niveaux sont les nôtres, aucun ne
vient de l'original. POSIX et web
(`terminal.html?run=gfx_spr.fs,gfx_loderunner_sprites.fs,gfx_loderunner.fs`).
Les images sont 17 sprites de 10x10 pixels
(`gfx_loderunner_sprites.fs`, modifiables avec `gfx_sprited.fs`)
dessinés par `gfx_spr.fs`; la couleur du costume est la lettre de
palette `B`, que le jeu règle avant chaque corps (coureur blanc, gardes
rouges).

- Le terrain fait 28x16 cases de 10 pixels sur un écran de 320x200
  (zoom 3), gardé à raison d'un octet par case dans `lr-map`: espace,
  `#` brique (peut être creusée), `@` plein, `H` échelle, `-` corde, `$`
  or, `S` une échelle qui n'apparaît que quand tout l'or est pris, `&` le
  coureur et `0` un garde (ces deux-là sont retirés de la carte au
  chargement d'un niveau). La rangée 0 est la sortie: y monter par
  l'échelle. Un niveau est fait de 16 chaînes de 28 caractères
  (`lr-row`).
- Les corps (tableaux `le.*`, 0 est le coureur, 1 à 6 les gardes) ont une
  position en pixels, pas en cases. Un pas dure 16 ms: le coureur avance
  d'un pixel, un garde trois pas sur quatre, une chute fait deux pixels.
  `lr-go` est l'unique règle de déplacement, pour tout le monde: la case
  sous le centre du corps décide (`lr-support?`: une échelle ou une corde
  ici, un mur ou une échelle dessous, ou un garde coincé dans un trou
  dessous); au début d'une montée le corps est d'abord ramené au milieu
  de la case; les pas de côté n'ont lieu que sur une rangée entière.
  `lr-moves` donne les mêmes règles sous forme de masque (1 gauche,
  2 droite, 4 haut, 8 bas) pour une case entière, pour les gardes et les
  tests.
- Un garde ne décide que lorsqu'il est exactement sur une case: `lr-bfs`
  est un parcours en largeur sur `lr-moves` de sa case à celle du
  coureur et donne le premier pas. On ne lui dit pas comment grimper: la
  recherche trouve les échelles et les cordes. Un garde ramasse l'or sur
  lequel il passe et le repose plus tard (`le.c` est le temps restant),
  ou tout de suite s'il tombe dans un trou. Les gardes partent 100 pas
  après le début du niveau.
- Difficulté (menu, `lr-diff`): la recherche voit un trou comme une
  impasse, donc un garde qui a un autre chemin vers le coureur le prend
  et fait demi-tour dès que le trou est creusé. FACILE (comme le jeu
  d'origine) cache tous les trous à la recherche (`lr-hide-holes`
  change les cases des trous en brique le temps d'un `lr-bfs`,
  `lr-show-holes` les rouvre): le garde continue et tombe dedans.
  MOYEN cache un trou plus proche que `lr-near` (4 cases, distance de
  Manhattan au garde) et montre un trou plus loin: il faut creuser quand
  le garde est près. DIFFICILE ne cache rien (le comportement d'avant
  les niveaux). MOYEN est le défaut.
- Creuser (`z` à gauche, `x` à droite par défaut; `,` et `.` toujours): la brique sous la
  case voisine disparaît, le coureur est occupé 12 pas, le trou dure 300
  pas et ses briques clignotent pendant les 40 derniers. Un garde qui y
  tombe est coincé 140 pas (75 points), puis il sort et fait un pas de
  côté vers le coureur; si le trou se referme avant, il est écrasé et
  revient en haut. Le coureur dans un trou qui se ferme meurt. Un sol
  mince (une brique avec du vide dessous) laisse tout le monde tomber à
  travers: un trou ne piège que là où le sol a deux briques d'épaisseur
  ou repose sur la rangée du bas.
- Score: 250 par or, 75 par garde piégé, 1500 par niveau. Cinq vies;
  toucher un garde libre en coûte une (`k` en abandonne une quand on est
  coincé). Les niveaux recommencent après le cinquième.
- Touches: flèches ou wasd, `z` `x` creusent, `p` pause, `m` le menu,
  `k` abandonne une vie, Échap quitte, `r`, espace ou entrée après la
  fin. Les mots sont préfixés `lr-`. Le menu (états 3 à 5 de
  `lr-state`, montré en premier) règle la difficulté et les six touches
  de `lr-kmap` (gauche, droite, haut, bas, creuser à gauche, creuser à
  droite; wasd et z x par défaut, `lr-kdef`; on choisit une ligne de
  KEYS, entrée, puis la touche suivante appuyée, Échap annule; p k m r
  et les majuscules ne sont pas proposées). `lr-kfix` (flèches, `,`
  `.`) marche toujours, ce dont les boutons tactiles ont besoin. Les
  choix ne durent que la session.
- Tactile: `ports/web/gfx_loderunner.html` (la couche tactile, plus
  bas): un levier à quatre flèches (une petite zone morte, un biais vers
  le haut et le bas pour qu'une échelle se monte même si le doigt dérive
  de côté), CREUSER à gauche et à droite, PAUSE, MENU, OK. Un toucher
  sur une ligne du menu (SKILL, KEYS, PLAY, ou l'écran des touches) la
  choisit, un toucher après la fin rejoue (`lr-tap-row`). CREUSER creuse
  tout de suite, quoi que fasse le levier: `lr-dig` remet le coureur sur
  sa case s'il est entre deux (une montée en cours ne creuse pas).
- Tests: la partie « Lode Runner » de `examples/games/games_tests.fs`:
  un remplissage avec `lr-moves` vérifie que chaque niveau peut être
  fini sans creuser (tout l'or et la sortie atteignables), la marche, les
  murs, la gravité, les échelles, l'or, le trou (creusé, rebouché), un
  garde qui y tombe, est coincé et écrasé, le contact d'un garde, une
  partie de 3000 pas qui laisse la pile propre, les trois niveaux de
  difficulté devant un trou (de quel côté va un garde), la table des
  touches. Regardé dans une vraie
  fenêtre X (Xvfb) et dans Chromium sans écran (la page web tourne et se
  joue).

## La couche tactile des pages de jeux (ports/web/gfx_touch.js)

`gfx_loderunner.html`, `gfx_corridor.html`, `gfx_pacman.html`,
`gfx_digger.html`, `gfx_invaders.html`, `gfx_snake.html`,
`gfx_tetris.html`, `gfx_dungeon.html`, `gfx_minesweeper.html`,
`gfx_raycaster.html` (et la page du flipper, avec son propre code) dessinent des commandes sur le
jeu sur un écran tactile ou avec `?touch`. `gfx_touch.js` garde ce
qu'elles partagent: `LugTouch.bind` (un bouton qui tient une touche
dans `context.sdl.down`, les mêmes codes que le clavier, donc plusieurs
doigts marchent à la fois), `LugTouch.stick` (un levier flottant dans
une zone en bas à gauche: le doigt se pose là où le levier est centré,
un anneau et un bouton le montrent, un anneau pâle montre la zone; le
mode `dir` donne les quatre flèches, le mode `analog` déplace le
pointeur du jeu bouton tenu) et `LugTouch.run` (les commandes
seulement tant que l'écran du jeu est ouvert, et « Play again » quand
il se ferme). Les jeux sont les mêmes fichiers que sous Linux; les
commandes envoient les touches qui marchent toujours (flèches, `,` `.`).
Essayé dans Chromium sans écran avec un téléphone émulé et des
évènements tactiles par le protocole DevTools (les flèches et la
dérive analogique relues dans `context.sdl`), pas sur un vrai
téléphone.

Par jeu: Space Invaders a un levier gauche/droite (`axes: 'h'`, car
haut tire), Tetris gauche, droite et bas (`'hd'`) et des boutons TOURNER
et CHUTE, le Donjon les quatre flèches (avancer, tourner) et des boutons
pour les pas de côté, frapper, potion, carte, vue (les touches QWERTY
par défaut, donc elles ne suivent pas le préréglage AZERTY), le
Raycaster les deux axes à la fois (`diag`: marcher et tourner
ensemble) et des boutons SLIDE, avec sa souris coupée au départ
(`LugTouch.tap`: un doigt parti de la vitre garderait la dernière place
du pointeur et la vue continuerait de tourner). Le Démineur n'a pas de
levier: FLAG est une bascule; allumée, un écouteur en phase de capture
change un toucher en clic droit (`context.sdl.down[253]`) avant que le
jeu le voie; 1 2 3 lancent une nouvelle partie.

## Dungeon (examples/games/gfx_dungeon.fs) - fait le 2026-11-05

Un jeu de donjon en vue subjective dans l'esprit de Dungeon Master,
Captive et Bard's Tale: on est sur une case d'une grille, un pas est
une case entière, un virage un quart de tour, et la vue est dessinée en
perspective case par case (les plus lointaines d'abord). POSIX et web
(`terminal.html?run=dungeon_levels.fs,gfx_dungeon.fs`). Les mots portent
le préfixe `dg-`.

- Les niveaux sont des données: `dungeon_levels.fs` contient 20 lignes
  de 20 caractères par niveau (`dg-row`), de la place pour 8 niveaux
  (`dg-cap`), trois pour commencer (`dg-nlev`). `python3 dungeon_gen.py
  N > dungeon_levels.fs` en fabrique N (un labyrinthe et des salles, une
  porte verrouillée sur le chemin des escaliers avec sa clé du bon côté,
  des portes, des torches, des monstres et des objets; graines fixes, un
  vérificateur refuse un niveau où quelque chose est inatteignable). Un
  éditeur de niveaux (prévu, en Lugforth) devra écrire ce même fichier.
  Légende: `#` mur, `T` mur avec torche, `.` sol, `D` porte, `L` porte
  verrouillée, `<` `>` escaliers (on marche dedans), `@` le départ
  (niveau 1), `1`-`5` rat, squelette, orc, troll, liche, et au sol `k`
  clé, `h` potion, `f` nourriture, `w` arme, `a` armure, `g` or, `*`
  l'Amulette (dernier niveau: la prendre fait gagner).
- La vue (`dg-draw-3d`): 16 unités par case, un point à la latérale x et
  à la distance z est en `cx + 64 x / z`, la demi-hauteur d'un mur est
  `768 / z` pixels. Pour chaque distance de 4 à 0 (et -1 pendant la
  glissade d'un pas), les cases de l'extérieur vers le milieu: une case
  pleine donne sa face avant (`dg-face`: briques, porte, escalier,
  torche) et sa face latérale vers le milieu (`dg-side`, colonne par
  colonne: la hauteur est linéaire en x), une case ouverte ses objets et
  son monstre (`dg-ent`, un sprite mis à l'échelle). Un pas en avant
  glisse en 150 ms (`dg-eo`). Les sprites sont des lettres dans le
  source (`dg-srow`, monstres 16x16, objets 8x8): aucun fichier.
- Temps réel, pas de 50 ms (`dg-step`): les monstres vous chassent par
  un parcours en largeur depuis le joueur (`dg-bfs`, à moins de 9 pas)
  et ne frappent que depuis la case voisine; il faut leur faire face
  pour frapper (espace). Faim (nourriture 1000, une ration mangée seule
  quand elle baisse), soin lent, potions (+20), niveaux d'expérience,
  armes (dague, épée, hache) et armures (quatre degrés). Les monstres d'un
  niveau attendent quand vous êtes ailleurs.
- Touches (par défaut, QWERTY): wasd ou haut/bas avancent, a d pas de
  côté, q e ou gauche/droite tournent, espace frappe, `h` boit, `m` la
  carte, `p` pause, `v` ou Tab change de vue, Échap quitte, `r`, espace
  ou entrée après la fin. `k` ouvre l'écran des touches
  (`dg-cfg-draw`): 11 actions (`dg-kb`), haut/bas choisissent, Entrée
  puis une touche la change, `1` QWERTY et `2` AZERTY sont des
  préréglages (`dg-p-qwerty`, `dg-p-azerty`), `k` ou Échap enregistre
  les 11 codes dans `dungeon_keys.txt` là où le jeu a été lancé (relu au
  démarrage suivant; seulement là où `dump-file` existe, donc pas sur le
  web). Les flèches marchent toujours. `dg-act?` (maintenue) et
  `dg-act-just?` (vient d'être pressée) sont les seuls lecteurs des
  touches.
- Deux vues de la même partie (`dg-toggle-view`, `dg-rogue?`): la vue
  subjective ci-dessus, et une vue roguelike (`dg-draw-rogue`: la carte
  vue de dessus, 8 pixels la case, les mêmes sprites, monstres montrés à
  moins de 7 pas). Là, les flèches et les touches de déplacement vont
  au nord, à l'est, au sud et à l'ouest, et marcher sur un monstre le
  frappe (`dg-rmove`); les cases vues sont celles des quatre
  directions (`dg-ray`).
- Pièges: `dg-keys` a nommé à la fois le gestionnaire de touches et le
  nombre de clés (une définition `:` a remplacé la valeur sans bruit);
  la valeur par défaut d'un `case` doit laisser le sélecteur; `[char]`
  ne marche pas dans le fichier de test hors d'une définition; un `box`
  à cinq arguments au lieu de quatre perdait une cellule par appel et la
  vue roguelike plantait après quelques pas: après avoir écrit un mot de
  dessin, afficher `depth` après lui dans un fichier de brouillon avec
  une fenêtre (les tests de logique ne dessinent pas).
- Tests: la partie « Dungeon » de `games_tests.fs`: chaque niveau a un
  escalier montant, un descendant (le dernier l'Amulette), une clé par
  porte verrouillée, tout est atteignable portes ouvertes; pas, chocs,
  portes, clés, objets, escaliers dans les deux sens, combats, faim,
  mort, l'Amulette, une partie de 3000 pas. Regardé dans une vraie
  fenêtre X (Xvfb) avec des touches de `xdotool`; pas essayé sur un
  téléphone (clavier seulement pour l'instant).

### Éditeur de niveaux (examples/games/gfx_dungeon_edit.fs)

`lugforth examples/games/gfx_dungeon_edit.fs`, POSIX seulement (il lit
et écrit un fichier; pas sur le web). Il inclut le jeu (avec
`dungeon-no-run`): les images et les règles sont celles du jeu. Il
trouve `dungeon_levels.fs` dans le dossier courant, dans
`examples/games` ou dans `games`, et réécrit le fichier entier (le
format de `dungeon_gen.py`), avec une copie `.bak` de l'ancien, une
seule fois. Jusqu'à 32 niveaux (`de-cap`); le `dg-cap` du fichier
devient `max(8, niveaux)`.

- Écran: la grille 20x20 à 8 pixels la case, la palette de 20 tuiles,
  huit boutons (PREV NEXT NEW DEL UNDO SAVE CHECK TEST), une ligne
  d'état. Souris: gauche peint (glisser), droite prend la tuile, clic
  sur une tuile ou un bouton. Touches: flèches et espace, `e` prend,
  Tab et Retour arrière la tuile, `l` et `b` les niveaux, `n` nouveau,
  `x` efface (deux fois en 3 s), `u` annule (un trait), `c` vérifie,
  `t` teste, `s` sauve, Échap quitte (deux fois s'il reste des
  changements non sauvés).
- Le départ `@` n'existe qu'au niveau 1 (le peindre le déplace); les
  autres niveaux commencent près de leur escalier `<`. Un nouveau niveau
  est une petite salle avec son escalier.
- La vérification (`de-check`) réutilise les mots du jeu (`dg-bfs`,
  `dg-arrive`): le départ, chaque objet, monstre et escalier est
  atteignable portes ouvertes, au moins une clé par porte verrouillée,
  escaliers montant et descendant, l'Amulette au dernier niveau.
- Test (`t`): copie le niveau dans la case 0 de `dg-levels` et le joue
  avec `dg-play` et `dg-embed` (Échap sort de la boucle au lieu de
  fermer l'écran), puis l'éditeur revient.
- Pièges: des locaux `{ }` après `color` dans un mot de dessin, deux
  `to` échangés dans la boucle de la palette, `dg-text` à la place de
  `dg-num` (un throw dans le mot de dessin), des temps « armés »
  comparés avec `ticks` alors qu'ils valent 0 au départ.
- Tests: la partie « Dungeon editor » de `games_tests.fs` (vérification
  des trois niveaux, peinture, départ unique, annulation, nouveau,
  effacement, construction et sauvegarde dans un fichier temporaire).
  Regardé sous Xvfb (clic, touches, vérification, sauvegarde, test et
  retour); pas essayé sur écran tactile.

## Forth is Fun (tortue)

Forth is Fun (https://gitlab.com/garvalf/forth-is-fun, Eric Forgeot,
MIT/Apache): `examples/graphics/gfx_turtle.fs` est écrit d'après son
forthtoise.fs (mêmes noms de mots, anglais et français; traits gardés
dans une liste et redessinés à chaque image), tests dans
`turtle_tests.fs` (`make -C examples test-ports`). L'exécuter lance un
shell (`logo`): les lignes tapées dans une invite dessinée sous l'image
(une police 8x8 faite de `box`, donc sans fichier de police; `typed` et
`unpress` de sdl2.fs lisent les touches; `type` est redirigé vers le
journal avec `['] type >body !`) s'exécutent tout de suite et sont
gardées comme un programme si elles marchent; `go` / `play` le
redessinent (compilé comme un mot `logo-prog`; `safe-eval` restaure le
source après une exception, `evaluate` non). Le shell marche sur POSIX
(Xvfb, saisie par xdotool) et sur le web (Chrome headless, touches par
CDP), non automatisé. Pièges rencontrés: un `)` dans un commentaire
`( ... )` le ferme (le reste s'exécutait: STACK UNDERFLOW au
chargement); deux `{ }` dans une définition cassent; le web n'a pas
`fold-case`. Reste à emprunter: bresenham, le CYOA (livre dont vous êtes
le héros, aussi en français), les motifs glitch. Piège rencontré:
`fdup f>s s>f f< if` laissait une mauvaise valeur ici; arrondissez avec
`fdup f0< if 0.5e f- else 0.5e f+ then f>s`. Ajouté le 2026-11-06,
d'après DurexForth: `back`, `moveto ( x y deg -- )`, `turtle@` /
`turtle!` (les trois cellules flottantes copiées telles quelles, donc
une branche revient exactement) et le dessin `tree`. Piège rencontré
dans `tree`: après `turtle@` les trois cellules sont au sommet, donc un
`dup` de la longueur prend le cap à la place: gardez la longueur dans
une variable locale.

`paint` et `lineto` (2026-11-06): `lineto ( x y -- )` trace depuis
`line-x line-y`, mis par `line`, `lineto` et `plot`, dans chaque sdl2.fs
(posix, web, baremetal). `paint ( x y -- )` est common/flood.fs (chargé
par phase_desktop.fs et les démarrages efi, rpi et dos): l'algorithme
par lignes, un bitmap des pixels remplis (donc remplir avec la couleur
déjà là se termine), une pile de 16384 segments allouée pour l'appel
(au-delà, une partie reste vide), l'image lue par le mot différé
`flood-get` et remplie par `flood-span`. POSIX lit l'écran une fois avec
`SDL_RenderReadPixels`, les cartes lisent `fb-pixel`, le web fait tout
en JavaScript (un seul `getImageData`). Testé:
`ports/posix/sdl2_tests.fs` (test-paint, test-lineto), le test EFI sous
QEMU (3 vérifications), la console web dans Chromium headless à la main.
Piège rencontré en testant: `hex` avant les coordonnées les lisait en
hexadécimal.

## Dessiner à l'invite (`graphic`) - fait le 2026-10-20

`graphic` (charge aussi sdl2) fait marcher `0 0 100 100 line`,
`red color ... box`, `n ink`, `cls` à l'invite de la console, dessinés
sous le texte, comme le BASIC d'un MO5. Matériel nu (ports/baremetal,
rpi + efi): `gfx_ensure` dans screen.h fait une couche 640x480 dans
`fb_back` (`fb_gfx`), chaque fonction C de dessin l'appelle; `con_sync`
(console.h) la montre à travers les pixels de cellule valant 0 (fond par
défaut, mis à l'échelle par `con_zoom`); `fb_flip` ne fait alors que
synchroniser; `fb_open` / `fb_close` y mettent fin. Forth: `gfx-on`,
`graphic`, `gfx-mode`, `graphic-size` (GFX-SIZE, `gfx_size` dans
screen.h; `con_compose` associe pixels d'écran et pixels de la couche)
et un `cls` qui efface en noir dans sdl2.fs. Console posix
(sdl2_console.fs): une texture cible `gfx-tex`, `con-draw` la rend entre
le fond et les cellules (crayon sauvegardé autour du redessin), `cls` et
`flip` sont redéfinis, `con-key` marque la fenêtre sale pour qu'un
dessin fait entre deux touches s'affiche. Testé: test efi QEMU (9
vérifications), la console posix à la main sous Xvfb (xdotool;
`python3 tools/gui_graphic_test.py out/posix/lugforth` l'automatise),
pas rpi (pas de chaîne d'outils aarch64), pas l'application Android.
Console web (ports/web, 2026-10-22): `graphic` met la zone de dessin
au-dessus du texte de terminal.html (canevas fixe + cale, S.layer dans
sdl2.fs), vérifié dans Chromium sans écran par CDP sur ordinateur et
téléphone émulé.

## Couleurs de la console, papier du dessin, mots de TIC-80 - 2026-12-04

Demandé par Alan comme dans le BASIC du Thomson TO7 (`SCREEN 7,4`). `fg
bg console-colors` (sdl2_console.fs, dans apps à côté de `graphic`; web:
platform.fs, `context.SetColors`) fixe `fg-col`/`bg-col` (0 à 15 par
`ink-table`, -1 garde), redessine, et `save-ini` les garde quand le menu
est là. Sur le web les cellules gardent des couleurs absolues: celles
égales à l'ancien défaut prennent le nouveau, `[0m` prend le nouveau
défaut, le localStorage `lugcon-colors` les garde. `graphic-paper`
(vocabulaire sdl2, après `graphic`): `gpaper`, utilisé par `gfx-clear`
(SDL) et le `cls` de la couche (web); -1, le défaut, garde l'ancien
comportement (transparent en SDL, le crayon sur le web). Le gfx du web
n'avait pas `ink` (le relais de forth s'appelait lui-même sans fin):
`ink-table`, `ink`, `ink-color` ajoutés. Testé: `sdl2_console_tests.fs`
(13), capture Xvfb de la console (blanc sur bleu, papier jaune, ligne
rouge, `lugforth.ini` écrit), Chrome headless (couleurs, gardées au
rechargement, `graphic-paper`). Pas essayé sur le téléphone Android, et
Android ne garde pas de fichier de réglages.

`gfx-tic80` (lib/tic80.fs depuis 2026.12.05.18, lu au premier appel par
le chargeur common/tic80.fs des démarrages
posix et web): chaque pixel va dans `tic-fb` (un octet par pixel, coupé
par `tic-span`), et le `flip` de `tic80` envoie l'image entière par
`draw-indexed` (nouveau dans sdl2, avec `draw-pixels`: une texture créée
et détruite à chaque appel sous posix, un canvas et putImageData sur le
web). La première version dessinait chaque suite par `box`: une carte de
tuiles bruitées prenait 35 ms par image. Maintenant (Xvfb, 30x17
tuiles): MAP 0,6 ms (1,7 avec une couleur transparente), l'image envoyée
1,5 ms; sur le web MAP 3 ms mais 25 ms avec une couleur transparente
(une boucle Forth par pixel: la limite qui reste), l'image 0,5 ms.
Cercles et ellipses remplissent des rangées de bords comme drawEllipse
de TIC-80; `TRI` de même avec des bords de Bresenham; `PRINT` rogne les
colonnes du glyphe comme drawChar (espace 4, fixe 6). SPR et MAP suivent
drawSprite et drawTile (bits d'orientation: 1 miroir en x, 2 en y, 4
échange), avec un chemin rapide (taille 1, droit, dans la découpe:
rangées copiées dans `tic-fb`). Les sections de la cartouche sont lues
par un `\` défini dans `tic80`, immédiat: `10 parse` donne le reste de
la ligne, que le fichier vienne ligne à ligne (posix) ou entier (web).
`BTNP`/`KEYP` suivent io.c. `tic80-run` trouve TIC et BOOT par
`defined?` via `with-layers` (`defined?` est dans lugforth: l'invite nue
de la console ne le voyait pas), et dans la fenêtre console il remet
`scr-typed` à 0. Testé: lib/tic80_tests.fs (14),
`demos/forthdemo.fth` de TIC-80 sans changement et
`examples/graphics/tic80_hello.fth` sous Xvfb (aussi depuis `--gui`),
dans Chrome headless, et la cartouche hello dans
`ports/tic80/test_host.js`. Pièges rencontrés: un `|` dans un
commentaire à l'intérieur de la chaîne (`( a n -- xt|0 )`) la terminait;
sur le web une chaîne de démarrage cassée ne montre que `objects[op] is
not a function`; `common/testing.fs` définit son propre `>in`, que le
`\` de tic80 prenait quand il était compilé après lui (d'où `parse`).
`lugforth cartouche.fth` lance une cartouche sans changement
(`script-included` dans ports/posix/autoboot.fs: `script: forth` dans
les 1024 premiers octets; pas de second `tic80-run` quand le fichier en
contient un).

Le reste de l'API (même jour): la mémoire de TIC-80 est `tic-ram` (96K)
à ses adresses. L'écran reste à un octet par pixel dans `fb-0` / `fb-1`
et les tuiles dans `tic-tiles`: `PEEK`/`POKE` sur 4 bits (et 2 et 1) les
voient comme les quartets de la RAM, les autres adresses sont de simples
octets; carte, drapeaux, palette, table de couleurs, police, registres
du son, ondes, sfx, motifs, pistes et PMEM vivent dans `tic-ram` même.
Son: un portage de sound.c de TIC-80 (ticks et boucles des sfx, lignes
et commandes de la musique), les quatre voies synthétisées à chaque
image (735 échantillons, mono) et envoyées par `audio-queue`. `VBANK`
échange les pointeurs d'écran et les 64 octets de palette, table,
bordure et décalage; la banque 1 est montrée sur la banque 0 par
`draw-indexed-key`. `TTRI` suit ttri de draw.c (16.16, perspective avec
un tampon z), `RRECT` sa super-ellipse (flottants), `FONT` drawChar avec
les sprites. `tic80-run` prend une copie (RAM, tuiles, écran) pour
`RESET` et `SYNC`. Manettes: `pad-button?` dans sdl2 (SDL_GameController
sous posix, Gamepad API sur le web), sur les boutons 0-31; aucune vraie
manette essayée. Testé: lib/tic80_tests.fs (24) sous posix et dans
Chrome sans tête, forthdemo, landscape et Bunnymark (forthmark.fth, 60
images par seconde sur les deux), la cartouche hello avec un bip, et
une cartouche plus ancienne écrite pour TIC-80 par Garvalf (dungeon23.fth,
432 lignes, pas dans le dépôt), lancée telle quelle par `lugforth
dungeon23.fth`. Coûts:
le son 0,17 ms par image sous posix, 2,4 ms sur le web (3 voies); un
TTRI d'un demi-écran 8,8 ms sous posix. Laissés de côté: la stéréo, le
segment de blit, la police alternative, la bordure, FFT (0), PMEM gardée
en mémoire seulement, SYNC de la banque 0 seulement (la liste, avec ce
que chacun demanderait: IDEAS_fr.md). Pièges: `||` dans
le JS de sdl2.fs web terminait sa chaîne `r|` (la page disait `| NOT
FOUND`); `allocate`, `r/o` et les fichiers n'existent pas sur le web,
d'où `tic80-file` derrière `[defined] r/o` et la copie statique.

## `play` et les ondes par leur nom - fait le 2026-10-20

`play ( a n -- )` (MML, numérotation d'octaves du MSX, avec p n & v w;
analyseur `p-step` et consorts, sortie par le `p-out` différé, `beep`
par défaut) est écrit dans les trois sdl2.fs: ports/posix (tests dans
sdl2_tests.fs), ports/baremetal, ports/web: gardez les copies égales.
`wave`, `beep-volume`, `pitch-drop` sont des réglages (`: setting` =
`create , does> !`: `1 wave` et `1 to wave` rangent tous deux; lecture
avec `wave@` etc.), comme `color` prend sa valeur;
`square triangle saw noise sine` fixent `wave`. Le sinus est l'onde 4
(table dans sdl2.fs posix, `snd_wave` dans ports/rpi/sound.h,
oscillateur 'sine' sur le web). Un silence est un bip de fréquence 0
(muet). Pas entendu sur les cartes ni dans le navigateur, seul l'analyse
est testée (posix).

## Gestionnaire de fichiers (`filer`) et bureau (`desk`) - premières versions 2026-10-24

`examples/utils/filer.fs` (SDL2 + SDL2_ttf, chemin de DejaVuSans dans
`font-file`): liste du dossier courant (dossiers d'abord, en jaune),
clic ou flèches pour sélectionner, double clic ou Entrée pour ouvrir
(dossier: chdir; `.fs`: `included` après la fermeture de la fenêtre;
autre fichier: `ed`), Retour arrière = parent, `D` puis `Y` supprime un
fichier, la molette fait défiler. La liste se dessine dans un rectangle
(`fl-w` `fl-h`, origine 0 0) et reçoit les événements sous forme
d'appels (`fl-click`, `fl-key`, `fl-wheel`, `fl-open` est un defer),
donc un bureau peut l'héberger.

`examples/utils/desktop.fs` (`lugforth examples/utils/desktop.fs`, ou
`desk`): 800x600, icônes en deux colonnes (`icon`: genre 0 fenêtre du
gestionnaire de fichiers, 1 une commande dans une fenêtre de terminal, 2
un programme Forth), un double clic en lance une; fenêtres avec barre de
titre, glisser, amener devant, x; barre des tâches avec les fenêtres et
Quit. Une fenêtre de texte est un petit émulateur de terminal (mots
`t-*`: grille de points de code + attributs, UTF-8, CSI H J K A B C D G
s u m avec 16/256 couleurs, `?25l/h`): `ed` et `writhdeck` y tournent
sans changement. Comment: `type`, `key`, `key?` et `form-hook` sont
redirigés pendant que l'éditeur tourne (`run-in-terminal`), et
`key`/`key?` exécutent une image du bureau (événements, dessin, flip)
chaque fois que la file de touches est vide. Donc un seul terminal à la
fois (un deuxième lancement le dit dans la barre des tâches), les autres
fenêtres restent vivantes. Touches: `on-key` pour les spéciales et
Ctrl+lettre, SDL_TEXTINPUT pour le reste (AZERTY, accents). Le x d'un
terminal envoie Ctrl+Q (un texte non enregistré demande deux fois). Un
programme Forth (`.fs` depuis une icône ou depuis le gestionnaire de
fichiers) ferme le bureau, s'exécute avec `argc` fixé à 1 (donc
`script-bye` ne quitte pas) et le bureau revient; le programme est lancé
avec les mots du bureau hors de l'ordre de recherche (tous sont dans le
vocabulaire `fm`, `desk` et `filer` sont dans forth). Testé sous Xvfb
avec xdotool (mousedown/mouseup avec une pause, keydown/keyup): icônes,
fenêtre du gestionnaire de fichiers, glisser, writhdeck dans une fenêtre
(nouveau fichier, saisie avec accents, Ctrl+S, x), ed, README.md ouvert
depuis le gestionnaire de fichiers, Snake, 2048 et la démo lancés et
quittés avec Échap, Quit. CPU au repos environ 5 pour cent (une image
n'est dessinée que quand quelque chose a changé). L'icône Forth (`repl`)
exécute l'éditeur de ligne de la console (`edit-accept` avec `le-force`,
historique, flèches, Tab) et `evaluate` dans une fenêtre de terminal; le
x tape `bye`; `screen` ou `graphic` tapés là remplaceraient la fenêtre
du bureau (non géré). Non testé: Windows, la version web, l'application
Android, un deuxième terminal, l'usage de la souris dans ed/writhdeck,
les caractères larges (un caractère fait une cellule). Pièges
rencontrés: un mot nommé `scan`, `top`, `step`, `frame` ou `key-down`
remplace le mot du système ou de sdl2 de même nom, même pour les
programmes chargés plus tard (les jeux utilisent `key-down`);
`{ locales }` dans un corps de boucle; `!` écrit 8 octets (utilisez `l!`
et `ul@` pour des cellules de 32 bits d'un tableau); `0 { x }` est la
façon d'ajouter des locales après les arguments; `catch` ne restaure pas
les locales; un programme qui touche au vrai tty (editor-raw) est arrêté
quand il est lancé dans un pipeline: utilisez `timeout --foreground` et
`< /dev/null` dans les tests. Réglages (2026-10-24): les icônes se
déplacent et leurs places, la couleur de fond (8 échantillons) et la
taille du bureau (4 tailles, l'écran est rouvert) sont enregistrées.
Depuis le 2026-11-28 ce sont les lignes `desk-` de `lugforth.ini` dans
`~/.config/lugforth` (`desk-bg=0B3D4D`, `desk-size=1024x768`, une ligne
`desk-icon=genre|x|y|label|commande` par icône); la fenêtre console garde
ces lignes quand elle écrit le fichier, et `desk` garde les autres.
L'ancien `desktop.ini` n'est pas lu (personne ne s'en servait).
Les genres 0 gestionnaire de fichiers, 1 commande dans une fenêtre de
terminal (`ed`, `writhdeck`, `repl`), 2 programme Forth (chemin depuis
le dossier du projet, absolu s'il commence par `/`), 3 réglages, 4
console Forth SDL (le bureau se ferme, la console s'ouvre comme avec
`--gui`, `desk` ramène le bureau); le fichier peut être édité à la main.
Le dossier du projet est trouvé en cherchant `examples/utils/desktop.fs`
dans `./`, `../`, `../../`, `../../../`, donc `desk` démarre depuis
examples/utils comme depuis la racine. Testé sous Xvfb (glisser,
échantillon, taille, redémarrage depuis la racine, Snake). Étapes
suivantes: renommer, copier, nouveau dossier dans le gestionnaire de
fichiers (demande un champ de texte), sélection à la souris dans les
fenêtres de terminal.

Double clic et ouverture des fichiers (2026-12-17) : les listes
appellent `ui-ondouble` (nouveau mot de la bibliothèque `ui` : IUP
`DBLCLICK_CB`, message d'invocation sous Haiku, `dblclick` sur le
web ; une bibliothèque plus ancienne l'ignore, Ouvrir et Entrée
marchent donc toujours). Un dossier est ouvert. Un fichier est
regardé (512 premiers octets : ni zéro ni caractère de contrôle =
texte) : un texte va à `fx-open-text` (bureau : writhdeck dans une
fenêtre terminal ; hors bureau : un terminal à part, `x-terminal-emulator -e lugforth -e "writhdeck chemin"`, `lugforth` doit être dans le PATH), le reste demande «
Open with » : Writhdeck, Run (Forth) (`fx-open-forth`, le `run-file`
du bureau), l'application par défaut, ou une commande tapée dans la
case. Les `.fs` sont des textes, donc ouverts dans writhdeck.
Essayé sur IUP/GTK sous Xvfb seulement ; le code Haiku n'est pas
compilé. La fenêtre terminal ouverte par le bureau peut rester sous
le gestionnaire jusqu'au clic sur son bouton de la barre.

Le `examples/utils/filer.fs` SDL2 ouvre de la même façon (2026-12-17) :
un texte (regardé par son contenu) va dans writhdeck, un dossier est
ouvert, tout autre fichier montre un choix, que `O` donne aussi sur le
fichier choisi : W writhdeck, R lancer en Forth, A application par
défaut (`xdg-open`), E ed. `fl-launch ( a n how -- )` est le nouveau
defer ; un hôte qui ne fixe que `fl-open` (le bureau SDL2) reçoit
toujours tous les fichiers là.

Le même fichier a deux panneaux quand il est seul dans sa fenêtre
(`2 to panels` ; un hôte qui place la liste dans sa propre fenêtre, le
bureau SDL2, en garde un) : Tab ou un clic passe à l'autre panneau, `C`
copie et `M` déplace le fichier ou le dossier choisi dans le dossier de
l'autre panneau (refusé si le nom y est déjà), `D` puis `Y` efface un
fichier ou un dossier avec tout son contenu. Le travail est fait par
`filer_ops.fs`. L'autre panneau dort dans `o-ents`/`o-cwd` et `exch`
l'échange avec le panneau des globales. Essayé sous Xvfb : une copie,
un déplacement, une copie de dossier et deux suppressions.

## Unicode dans la fenêtre console (`lugforth --gui`)

Une cellule de la grille contient un point de code Unicode (4 octets:
`grid` a un pas de 4, `gfill` vide les cellules, lecture avec `sl@`,
écriture avec `l!`). `con-putc` décode l'UTF-8 que les programmes `type`
(`u-byte`; une mauvaise séquence montre `?`). La police TrueType
(`sdl2_console_ttf.fs`) fait les glyphes 33 à 126 d'un coup et toute
autre lettre à sa première apparition (`ttf-other`: une table de 1024
textures indexées par point de code modulo 1021, un conflit remplace);
la couleur du texte est donnée à un glyphe quand il est dessiné
(`ttf-tint` ne fait que la ranger). Une lettre absente de la police
montre la boîte vide de la police (DejaVu Sans Mono n'a ni CJK ni
emoji); les lettres larges prennent encore une cellule. La police
intégrée est Spleen (Frederic Cambus, BSD, voir NOTICE):
`ports/posix/spleen_font.fs` contient 211 glyphes (ASCII, Latin-1 et les
20 signes de `extra-cp`; U+2260 est son = et son / superposés) en 8x16,
12x24 et 16x32, en base64, décodés à la première ouverture de la fenêtre
(`sp-decode`) en une texture par taille et par fenêtre (`sp-tex@`). Une
taille n est une cellule d'environ 4n x 8n pixels: `sp-fit` prend la
taille et l'échelle entière qui la remplissent le mieux, une taille plus
grande quand elle perd au plus 4 pixels, pour un texte toujours net
(`bm-next` saute les tailles qui donneraient la même cellule). Toute
autre lettre est dessinée en lettre simple (`bm-base`, `base-map`),
sinon `?`. Spleen est en tête du menu Font (`builtin-first`); la choisir
écrit `font=builtin` dans `lugforth.ini`, et le démarrage suivant la
garde (`builtin?`, lu par `ttf-install`). Passer d'une police à l'autre
garde à peu près la hauteur de ligne. Testé dans `sdl2_console_tests.fs`
(`test-spleen-*`) et sous Xvfb (le menu, dans les deux sens, Ctrl + et
Ctrl -). Une sélection est copiée en UTF-8 (`sel-cell`). Les lettres
tapées arrivent en octets UTF-8 (saisie de texte SDL). Testé dans
`sdl2_console_tests.fs` (sans écran) et par capture sous Xvfb (latin,
grec, cyrillique, symboles; avec l'ancienne police bitmap 8x16 par
`gui-load sdl2 console`).

Éditeur de ligne à l'invite (`common/lineedit.fs`): les déplacements,
retour arrière et suppression agissent sur une lettre, pas un octet
(`le-prev`, `le-next`), et les séquences de curseur comptent des
colonnes, c'est-à-dire des lettres (`le-cols`); c'était aussi faux sur
un vrai terminal. Testé dans `lineedit_tests.fs`.

Une ligne plus longue qu'une rangée de la fenêtre console passe à la
rangée suivante, et le curseur la suit d'une rangée à l'autre (gauche
depuis le début d'une rangée, Début, une ligne rappelée par la flèche
haut, insertion avant la fin). La console donne sa largeur et la
colonne après l'invite (`con-place`, mis dans `le-place` par `le-on`);
`le-move` monte ou descend alors les rangées (`ESC[nA`, `ESC[nB`,
ajoutés à la console avec `ESC[J` du curseur à la fin), revient au début
de la rangée et va à droite. Une ligne qui finit juste au bout d'une
rangée laisse le curseur après la dernière colonne, comme dans xterm:
`le-fix` écrit un espace et CR pour qu'il se place sur la rangée
suivante. Entrée au milieu d'une telle ligne va d'abord à sa fin, pour
que la sortie commence dessous. Les autres consoles laissent
`le-place` à 0 et gardent les anciens déplacements dans une rangée: les
vrais terminaux de Linux et Windows, le terminal web (une ligne y est
un bloc que le navigateur coupe), DOS, EFI et le Pi (qui connaissent
aussi `ESC[A` et `ESC[J`, un `le-place` y suffirait). Testé dans
`lineedit_tests.fs` (`test-edit-rows`) et dans la fenêtre sous Xvfb.

Le curseur de la console clignote depuis `blink-tick`, appelé par
`con-key` et par `con-key?`: un programme qui interroge avec `key?`
(writhdeck) avait une phase figée, souvent l'invisible, donc pas de
curseur.

## Le logo (docs/images/lugforth_logo.png) - 2026-12-03

Le logo est un PNG de 96x96, noir et blanc, transparent autour du
cercle (depuis le 2026-12-04). `tools/make_logos.fs`, en Lugforth
(`SDL_VIDEODRIVER=dummy out/posix/lugforth tools/make_logos.fs` depuis
le haut des sources: il lit le logo avec les mots d'image, il lui faut
donc SDL2_image), en tire le reste, agrandi par des nombres entiers
seulement pour rester net. Il dessine le logo sur noir, puis sur blanc:
un pixel qui suit le fond est transparent, et le reste dans tout ce
qu'il écrit. Un logo sans transparence (le premier) a le blanc autour
du cercle trouvé d'après les pixels noirs à la place (le bord extérieur
du cercle: son trait a des trous d'un pixel, un remplissage depuis les
coins fuyait dedans); cette estimation différait du dessin d'un pixel. Il écrit les PNG à la
main, comme `examples/games/make_gfx_tiles.fs` (blocs zlib stockés,
non compressés, d'où une palette de 3 couleurs sur 2 bits par pixel):
`docs/images/lugforth_256.png` (AppImage, 2x dans 256x256),
`docs/pages/logo.png` (favicon du site, et le logo sous le titre de la
page d'accueil, de la page des mots et du manuel, montré en 96: les
docs pointent sur `../images/lugforth_logo.png`, que `make_pages.py`
change en `logo.png`), `docs/pages/logo_name.png` (l'en-tête du site:
le nom et le signe au-dessus, découpés dans le logo sur blanc, sans le
trait du cercle),
`docs/images/eforth.ico` (Windows: entrées PNG de 16, 32, 48, moyennes
de carrés de pixels, et 96), les
`ic_launcher.png` d'Android dans `drawable-xhdpi` (96) et
`drawable-xxxhdpi` (192, l'ancien `drawable-xxhdpi` est parti; Android 7
seulement, car le lanceur d'un Android plus récent réduit une telle
icône dans sa propre forme), l'icône adaptative d'Android 8 et après
(`drawable-anydpi-v26/ic_launcher.xml`: un fond blanc,
`ic_launcher_foreground.png` avec le logo 3 fois, 288 pixels sur 432,
les 72 dp du milieu que le lanceur découpe dans sa forme, pour que le
cercle en touche presque le bord, et `ic_launcher_monochrome.png`, les
pixels noirs seulement, pour les icônes à thème d'Android 13; fait
comme dans Zettelium; installé sur le téléphone, pas encore regardé), et les
bits de la console dans `ports/posix/sdl2_console.fs` (entre
`( logo: tools/make_logos` et `( end of the logo )`). À relancer après
un changement du logo. La première version, en Python avec Pillow, est
gardée dans `attic/tools/make_logos.py`: celle en Lugforth donne les
mêmes pixels, sauf les 16, 32 et 48 de l'icône (Lanczos là-bas).

Il écrit aussi l'icône de Haiku, `ports/haiku/lugforth.hvif`
(vectorielle): les pixels noirs deviennent leurs contours (`trace`: les
bords entre un pixel et ses voisins, le noir à leur droite, pour que les
trous tournent dans l'autre sens et que les deux règles de remplissage
s'accordent; à un coin où deux pixels ne se touchent que par un point,
le virage à droite les garde séparés), sur un contour blanc, l'intérieur
du cercle. 61 chemins, le plus long de 176 coins (HVIF compte chemins et
coins sur un octet); un pixel vaut 2/3 d'unité des 64 d'une icône.
Vérifié en décodant le fichier en Python et en le dessinant, pas encore
vu dans Haiku. Le dessin de l'ancien logo, en Python avec fontTools,
est `attic/tools/haiku_icon.py`.

`info` et `help` dans la fenêtre console (redéfinis dans `sdl2`, donc
seulement quand `sdl2` est dans l'ordre de recherche, comme après
`lugforth --gui`) laissent des lignes vides et y dessinent le logo
(`pic-place`), un nombre entier de fois sa taille, environ 6 lignes de
haut (`pic-scale`). C'est une texture accrochée à une ligne de la
grille (`pic-row`, remontée par `con-scroll`, cachée par `page`),
dessinée par `pic-draw` après le texte: elle défile avec lui. La
texture vient du PNG par les mots d'image (`sdl2-image`, `try-image`)
quand ils existent (pas sous Windows) et que le fichier est trouvé
(`$LUGFORTH_LOGO`, que pose l'AppImage, `lugforth_logo.png` dans le
dossier courant, `docs/images/lugforth_logo.png`), sinon des bits
(`logo-bitmap`): deux tables écrites par `make_logos.fs`, les pixels
noirs (`logo-bits`) et les transparents autour du cercle
(`logo-outs`), pour que le cercle soit détouré sur le fond de la
console là aussi (Android, qui n'a pas SDL2_image, montrait un carré
blanc autour avant 2026.12.04.6). Testé: `sdl2_console_tests.fs` (bits, texture, place,
défilement), par capture sous Xvfb sous Linux (PNG et bits) et avec
l'exe MinGW sous wine (bits, police TrueType). Pas testé: Android,
Haiku, macOS.

Le terminal web le montre aussi: `info` et `help` de
`ports/web/platform.fs` appellent `web-logo`, qui marque une ligne du
terminal; `context.Update` met dans cette ligne un `<img>` de 96 pixels
(le PNG de 96 en base 64, écrit entre `// logo: tools/make_logos` et
`// end of the logo` par `make_logos.fs`). Testé dans Chrome sans
écran (`terminal.html?run=` un fichier avec `info`).

## Histoires Inform 6

Les histoires vivent dans `examples/games/zmachine/` (source `.inf`,
`.z3`/`.z5` compilés, les deux commités). Les compilateurs et
bibliothèques ne sont PAS dans le dépôt.

### Ce qui est installé ici (vérifié le 2026-10-26)

- `/usr/bin/inform` = Inform 6.31 (2006), bibliothèque 6/11 dans
  `/usr/share/inform/6.31/module`. Sources en Latin-1 seulement, pas de
  `-Cu`. Convient pour un test rapide en anglais
  (`inform -v5 +/usr/share/inform/6.31/module x.inf x.z5`), mais la 6/11
  n'a pas de « (first opening the chest) » automatique: `cave.inf` a été
  construit avec la 6.12 et `zmachine_tests.fs` attend ses messages.
- Rien d'autre. Procurez-vous ce qu'il faut dans un dossier de travail
  (jamais dans le dépôt):
  - compilateur:
    `git clone --depth 1 https://github.com/DavidKinder/Inform6.git && make`
    (6.45, a `-Cu`)
  - bibliothèque anglaise 6.12.x + fichiers français:
    `git clone https://gitlab.com/auraes/inform6lib_fr` et décompressez
    son `libI6_Windows.zip` (donne `inform6lib/` = anglais 6.12.6,
    `inform6lib_fr/` = `french.h`, `frenchg.h`, `translation.h`, et
    l'exemple `cqvdle.inf`, un bon deuxième test de l'interpréteur).

### Compiler

    inform6 cave.inf cave.z5 -v5 +/chemin/inform6lib/ # anglais, version
    5 (la bibliothèque ne tient pas en v3)
    inform6 cave_fr.inf cave_fr.z5 +/chemin/inform6lib/
    ++/chemin/inform6lib_fr/ # français (demande 6.35+ pour l'en-tête !%
    -Cu)

Le source français commence par `!% -Cu`, `!% -~S`,
`!% +Language_name=french` et est en UTF-8. Conventions de la
bibliothèque française: verbes à l'infinitif (`prendre`, `ouvrir`,
`allumer`, `regarder`, pas `regarde`), les accents doivent être tapés,
genres par `has male` / `has female` (la bibliothèque gère elle-même
élisions et accords, pas besoin d'`articles`),
`Include "parser"; Include "verblib";` puis `Include "frenchg";` en
dernier. La bibliothèque française est CC BY-SA 4.0: ne la copiez pas
dans le dépôt (si jamais: NOTICE avec son texte).

### Tester

    out/posix/lugforth examples/games/zmachine_tests.fs        # finit par PASS (49 vérifications)
    gforth examples/games/zmachine_tests.fs -e bye # pareil, sous gforth
    printf 'regarder\ninventaire\n' | out/posix/lugforth
    examples/games/zmachine.fs story.z5 # à la main; l'EOF de stdin
    affiche des déchets à la fin, ignorez

`zmachine_tests.fs`: `s" cmd" iline` met une commande en file, `play`
l'exécute, `has?` cherche dans la capture (`ocap`, 16 Ko), le tampon
d'entrée `icap` fait 600 octets. Une vérification sur un texte que
l'interpréteur replie à 78 colonnes peut échouer (le saut de ligne
remplace une espace): testez un court fragment. Le compte de tours
exclut les méta-commandes comme `score`.

### Pièges

- Les histoires `-Cu` d'Inform apportent leur propre table d'alphabet
  (mot d'en-tête $34) et table Unicode (mot 3 de l'extension d'en-tête,
  via $36); `zmachine.fs` lit les deux dans `zsetup` (`zuni`, `zun`,
  `zalpha`, `afind`, `ez-char`). Des accents faux (« Apr7s ») = ce code
  est cassé.
- Les messages purement affichés dans une routine `before` de
  `LibraryMessages` doivent finir par `rtrue`, sinon le message anglais
  est affiché après.
- Les constantes de la bibliothèque comme `AND__TX` ne peuvent pas être
  redéfinies sans fichier de langue: utilisez une vraie bibliothèque de
  langue plutôt que de rapiécer l'anglaise (le premier `cave_fr.inf` le
  faisait, avec `BeforeParsing` associant des mots français à des mots
  anglais: abandonné).
- Reconstruisez les disques EFI/Pi après avoir ajouté un `.z5`:
  `ports/efi/Makefile` prend `examples/games/zmachine/*.z3|*.z5` par
  joker.

## Échecs (examples/games/chess) - fait le 2026-11-29

Un moteur en Forth standard (`chess.fs`) et trois interfaces: le
terminal (`chess_console.fs`, en mots standard aussi), SDL2
(`gfx_chess.fs`) et les mots `ui` (`ui_chess.fs`). `chess_art.fs`
(pièces 12x12, police 3x5) et `chess_play.fs` (la partie à la souris:
pièce prise, retour en arrière, camps) sont partagés par les deux
fenêtres. Détails dans `examples/games/chess/README.md`.

- Testé: `chess_tests.fs` (101 vérifications, dans
  `make -C examples test-ports`): perft de la position de départ
  (jusqu'à 3), de Kiwipete (jusqu'à 2) et de trois autres positions,
  roque, prise en passant, promotion, les quatre fins de partie, mats
  en 1 trouvés, les commandes de la console, la partie à la souris.
  Perft 4 du départ et 3 de Kiwipete vérifiés à la main (197281,
  97862). Le moteur, la console, les dessins et la partie à la souris
  sont lus ligne à ligne avec `layers-base`: un mot hors de la norme
  fait échouer le test (vérifié avec un `-rot` ajouté exprès).
- `gfx_chess.fs` dans `make -C examples smoke`, et joué sous Xvfb avec
  xdotool (coups, annulation, niveau, changement de camp; captures
  d'écran).
- `ui_chess.fs` joué sous Xvfb avec IUP (GTK3): coups, réponse de
  l'ordinateur, bouton « Change sides ». Les touches n'ont pas été vues
  sous Xvfb sans gestionnaire de fenêtres (xdotool ne peut pas donner
  le focus); pas essayé sous Windows, Haiku ni sur le web.
- Vitesse sur un PC: niveau 4 environ une seconde, niveau 5 quelques
  secondes, niveau 6 dix secondes ou plus en milieu de partie.
- Web (2026-11-29): `chess.html` joue `gfx_chess.fs`; la console et la
  fenêtre tournent avec `terminal.html?run=chess_console.fs` et
  `?run=ui_chess.fs` (elles incluent le moteur, servi à côté de la
  page). Les trois joués dans Chromium sans écran, un coup et la réponse
  de l'ordinateur chacun (le niveau 3 y répond en une demi-seconde).
- Console à flèches (2026-11-30): `chess_cursor.fs`, une quatrième
  interface sur le même moteur. Les flèches (ou hjkl) déplacent un
  curseur, Entrée sur une pièce du camp qui joue la marque `[P]` et
  montre ses cases (`*` vide, `( )` prise), Entrée sur l'une d'elles
  joue le coup (question pour la promotion), Échap relâche; u, n, w, b,
  t, + -, q en commandes. Séquences ANSI et `key?` pour lire `ESC [ A`;
  charge `chess_console.fs` pour la partie moteur. Joué dans un pty
  (sélection, coup, réponse de l'ordinateur); `chess_tests.fs` le charge
  avec les mots standard et vérifie les cases. Pas essayé sur la console
  EFI/Pi ni le terminal web.
- Deux skins dans `ui_chess.fs` (2026-11-29), choisis dans le menu
  Pieces ou avec `s`: « Vector », par défaut, les pièces de
  `chess_art_vec.fs` (des formes sur 360 unités, remplies rangée par
  rangée à toute taille, en Forth standard; la fenêtre fournit `vspan`,
  `vstroke`, `vink`), et « Pixels », les 12x12 de `chess_art.fs` quatre
  fois plus grands. Les cases passent à 56 pixels. Essayé sous Xvfb
  avec IUP (les deux skins, le menu, un coup) et dans Chromium sans
  écran; les tests vérifient que chaque segment des six pièces reste
  dans sa case. Pas d'anticrénelage: la toile de `ui` n'en a pas, et
  les bords sont nets à cette taille.
- Reste: la répétition d'une position (il faut un hachage des
  positions), une bibliothèque d'ouvertures.
- Pièges rencontrés: un mot défini au niveau supérieur d'un fichier
  avec `s"` et `here ... allot` recopie sur sa propre chaîne (la
  chaîne est à `here`): allouer la table d'abord. Un commentaire
  `( ... )` qui contient une parenthèse se ferme trop tôt. Les noms du
  moteur ne doivent pas cacher un mot que d'autre code trouve par son
  nom: `search` (STRING) et `mv` (shell) ont été renommés.

## Dames (examples/games/draughts) - fait le 2026-11-29

Le jeu de dames sur 10x10 aux règles françaises (internationales), fait
comme les échecs: un moteur en Forth standard (`draughts.fs`), le
terminal (`draughts_console.fs`, en mots standard aussi), SDL2
(`gfx_draughts.fs`), les mots `ui` (`ui_draughts.fs`), la partie à la
souris partagée par les deux fenêtres (`draughts_play.fs`), et les trois
sur le web (`draughts.html`, `terminal.html?run=draughts_console.fs`,
`?run=ui_draughts.fs`). Détails dans
`examples/games/draughts/README.md`.

- Règles: prise obligatoire et majoritaire, dames volantes, pièces
  prises retirées à la fin de la rafle et non sautées deux fois,
  promotion seulement à la fin d'un coup, perte sans coup possible;
  nulles par 25 coups de dames et dame contre dame. Pas fait: la
  répétition, les finales de 16 coups.
- Testé: `draughts_tests.fs` (103 vérifications, dans
  `make -C examples test-ports`): perft du départ jusqu'à 4 (jusqu'à 7
  à la main: 1049442), les règles de prise une à une, la fin de partie,
  l'ordinateur, la console, la partie à la souris; le moteur, la console
  et la partie à la souris sont lus avec `layers-base` (vérifié avec un
  `-rot` ajouté exprès).
- `gfx_draughts.fs` dans `make -C examples smoke`, joué sous Xvfb (un
  coup, une prise et la reprise); `ui_draughts.fs` joué sous Xvfb avec
  IUP; les trois dans Chromium sans écran (le niveau 6 y répond en deux
  secondes environ, une sur un PC; le niveau 8 prend plusieurs
  secondes).
- Pièges rencontrés: un `case` dont le cas par défaut laisse une valeur
  (`0 swap` avant `endcase` là où rien ne doit rester) ne se voit que
  par une pile qui grandit dans les tests; `p-num` et `p-next` sont
  aussi des mots de gfx, renommés.
- Console à flèches (2026-11-30): `draughts_cursor.fs`, comme
  `chess_cursor.fs`. Entrée sur une pièce la marque `[w]` et montre ses
  cases (`*`); le curseur sur l'une d'elles, les pièces prises par ce
  coup sont montrées `(b)`. Tab choisit entre deux prises qui finissent
  sur la même case (le moteur garde les deux). Le numéro de la case sous
  le curseur est écrit en dessous. Joué dans un pty; `draughts_tests.fs`
  le charge avec les mots standard et vérifie les cases, la prise
  obligatoire et les pièces prises. Pas essayé sur la console EFI/Pi ni
  le terminal web.

## Reversi (examples/games/reversi) - fait le 2026-12-19

Reversi (Othello) sur 8x8, fait comme les dames: un moteur en Forth
standard (`reversi.fs`), le terminal (`reversi_console.fs`, mots
standard aussi), SDL2 (`gfx_reversi.fs`), les mots `ui`
(`ui_reversi.fs`) et le jeu à la souris qu'ils partagent
(`reversi_play.fs`). Détails dans `examples/games/reversi/README.md`.

- Testé: `reversi_tests.fs` (142 vérifications, dans `make -C examples
  test-ports`): perft du départ jusqu'à 6, les retournements, une passe
  et la fin d'une partie, l'ordinateur (il prend un coin), une partie de
  deux ordinateurs, la console et le jeu à la souris; le moteur, la
  console et le jeu à la souris sont lus avec `layers-base`.
- `gfx_reversi.fs` dans `make -C examples smoke`, joué sous Xvfb (un
  coup et la réponse); `ui_reversi.fs` joué sous Xvfb avec IUP.
- `ui_reversi.fs` refait le 2026-12-21 avec les nouveaux éléments (cadres,
  barre de progression pour le score, boutons radio, boîte numérique,
  interrupteur, onglets et tableau des coups ; le tableau a 36 rangées
  faites au départ, car on ne peut pas en retirer, et un coup écrit sa
  cellule) et un retournement des pions pris (une ellipse de 10, 4, 4, 10
  seizièmes de la largeur, 25 ms chacune, `flip-step` ; l'ordinateur
  l'attend). Les éléments sont réglés d'après la partie avec `syncing`
  vrai pour que leurs propres actions ne tournent pas ; un bouton radio
  prévient aussi celui qu'on quitte, donc un gestionnaire n'agit que si
  son option est allumée. Testé avec IUP sous Xvfb (un coup, les images du
  retournement, les boutons radio, la boîte numérique, l'interrupteur) et
  dans Chrome sans tête (un coup, le camp). Pas lancé sur Haiku, macOS ni
  FreeBSD.
- Menus de `ui_reversi.fs` (le même jour) : Game (jouer en, niveau en
  sous-menus) et View (panneau de droite, retournement, points, 4
  plateaux, 3 jeux de pions, mode sombre), tout gardé en préférences. Les
  sous-menus (`ui-menu[` dans `ui-menu[`) et les lignes à cocher marchent
  avec IUP (GTK) et dans le navigateur (une ligne cochée y est « ✓Nom » :
  un test la trouve par le texte après la marque). Avec IUP,
  `ui-visible!` cache un élément et la fenêtre se réduit à la taille
  naturelle du reste ; le canevas de `ui-onresize` n'avait qu'une taille
  naturelle de 160 (son MINSIZE), donc cacher puis montrer le panneau de
  droite laissait un plateau minuscule. `lug_visible` fixe maintenant le
  canevas à sa taille du moment avant (version 2026.12.21.16) : le plateau
  garde sa taille et la fenêtre se réduit autour de lui (805 à 332
  pixels de large puis 665 sous Xvfb). Dans le navigateur la fenêtre garde
  sa taille et le plateau grandit. Ensuite le canevas
  revient à une taille naturelle de 160, sinon on ne pouvait plus
  réduire la fenêtre (le panneau était coupé à droite). Sous Haiku,
  `ui-last` après `]ui-col` ou `]ui-row` était le dernier élément à
  l'intérieur, pas la boîte, donc l'interrupteur de Reversi ne cachait que
  les onglets : `lug_end` de `lughaiku.cpp` le fixe maintenant à la boîte,
  comme IUP (pas recompilé ni lancé depuis : la VM était fermée).
- Web: `reversi.html` joue `gfx_reversi.fs`; la console et la fenêtre
  tournent avec `terminal.html?run=reversi_console.fs` et
  `?run=ui_reversi.fs` (captures sous Chrome sans tête: les trois
  montrent le plateau; aucun coup joué là).
- Console aux flèches: `reversi_cursor.fs` (séquences ANSI et `key?`,
  comme `draughts_cursor.fs`), jouée dans un pty (un coup et la
  réponse); `reversi_tests.fs` la charge avec les mots standard et
  vérifie les cases, un coup, les bords et une passe. Pas essayée sur la
  console EFI/Pi ni le terminal web.
- Pas fait: un livre d'ouvertures. Le niveau 8 prend environ 3 secondes
  depuis la position de départ.

## Hexxataxx (examples/games/hexxataxx) - fait le 2026-12-24

Ataxx (carrés 7x7) et Hexxagon (un hexagone de 61 cases) sur un seul
moteur, fait comme Reversi: `hexxataxx.fs` (Forth standard), le jeu à la
souris `hexxataxx_play.fs`, SDL2 (`gfx_hexxataxx.fs`) et les mots `ui`
(`ui_hexxataxx.fs`). Le nom est le nôtre: « Ataxx » et « Hexxagon »
peuvent être des marques (les règles ne sont pas protégées). Détails dans
`examples/games/hexxataxx/README.md`.

- Le moteur ne connaît aucune forme: les voisins à distance 1 et 2 sont
  des tables construites à partir des coordonnées des cases
  (`use-ataxx`, `use-hexxagon`). Un coup est `to + 64 * from`, `from` = 63
  pour un clone. L'hexagone utilise des coordonnées axiales; le web a des
  cellules de 32 bits, donc pas de bitboards.
- Testé: `hexxataxx_tests.fs` (217 vérifications, dans `make -C examples
  test-ports`): perft 16, 256, 6460, 155888 sur les carrés et 24, 570,
  16548, 476262 sur l'hexagone, le clone et le saut, les pièces
  retournées et reprises, les passes, les fins (plateau plein, plus de
  pièces, une case bloquée), la notation, l'ordinateur (une partie de
  deux niveaux contre lui-même finit, toutes les cases comptées) et le
  jeu à la souris; le moteur et le jeu à la souris sont lus avec
  `layers-base`. Le perft 5 des carrés (4752684) et les perft 1 à 4 de
  l'hexagone concordent avec un second programme en Python; le chiffre
  dont je me souvenais pour le perft 5 était 4752668: il n'a donc pas
  servi de référence.
- Une recherche jusqu'à la fin de partie (exacte avec 5 cases vides) ne
  finissait jamais: un saut ne remplit pas de case, la partie peut durer
  longtemps; la recherche s'arrête à la profondeur seulement.
- `gfx_hexxataxx.fs` est dans `make -C examples smoke`; joué sous Xvfb par
  un script qui envoyait les clics aux mots du jeu (pas de vrais
  événements souris): les lumières (points pour les clones, anneaux pour
  les sauts), un clone, le plateau hexagonal. `ui_hexxataxx.fs` n'a été
  joué que dans Chrome sans écran (`terminal.html?run=ui_hexxataxx.fs`:
  un clone et la réponse, l'autre plateau); IUP n'a pas pu être construit
  là (pas d'en-têtes GTK).
- `case` dans ce Forth: la branche par défaut doit laisser une valeur à
  `endcase` (`drop 0`), pas `drop` seul; j'en avais retiré une et la pile
  a débordé vers un mot parasite de l'ui (JS: « objects[op] is not a
  function ») alors que la version SDL2 semblait marcher.
- Corrigé le 2026-12-25: dans la fenêtre `ui`, la partie s'arrêtait quand
  vous deviez passer (« Blue passed. Red to play. », personne ne joue):
  `think-step` remettait `thinking` à zéro après le coup de l'ordinateur,
  donc `ui-changed` ne le rappelait pas. Reversi avait le même défaut.
  `examples/games/ui_pass_tests.fs` joue les deux cas (`make -C
  ports/termux test-games`, `make -C ports/iup test`).
- Pas fait: la disposition de l'hexagone vient de ma mémoire (l'original
  en a plusieurs); pas de livre d'ouvertures; pas de retournement animé
  des pièces dans la fenêtre.

## Jeu royal d'Ur (examples/games/ur) - fait le 2026-12-29

Les règles d'Irving Finkel (4 dés, 7 pions, parcours de 14 cases,
rosaces en 4, 8 et 14, celle du milieu est un refuge), découpé comme les
autres jeux de plateau: `ur.fs` (Forth standard), le jeu à la souris
`ur_play.fs`, SDL2 (`gfx_ur.fs`) et les mots `ui` (`ui_ur.fs`). Règles
et fichiers: son `README.md`.

- L'ordinateur est un expectiminimax sur les cinq lancers, la profondeur
  comptée en tours, niveau 1 à 4. Sur 200 parties aux deux couleurs,
  le niveau 2 en a gagné 130 contre le niveau 1, et le niveau 3 en a
  gagné 135. Le niveau 4 prend environ 0,1 s
  en natif, 2 s sur le web (le niveau 5 y prenait 30 s : écarté).
- Un lancer fait une entrée de l'historique, et les lancers sont gardés:
  annuler rejoue les mêmes dés.
- Testé: `ur_tests.fs` (dans `make -C examples test-ports`) sous
  lugforth, lugforth-mini et gforth; `gfx_ur.fs` et `ui_ur.fs` joués
  sous Xvfb.
- Piège rencontré: un local nommé `to` masque le mot `to`.
- Web: `ur.html` joue `gfx_ur.fs`, `terminal.html?run=ui_ur.fs` celui en
  `ui`. Les mots du panneau sont cliquables, pour les téléphones. Un
  bouton dans `ports/android/iup/start.fs` et dans `ui_games.fs`.
- Pas fait: pas d'autre jeu de règles (Masters, Bell); pas essayé sur un
  téléphone.

## Mortelle (examples/games/mortelle) - fait le 2026-12-27

Un jeu de stratégie trouvé comme « abandonware de 1958 » sur l'AlephNet
Archive (<https://alephnetarchive.org/mortelle>; une fiction, à coup sûr), porté comme les autres jeux de
plateau: `mortelle.fs` (Forth standard), le jeu à la souris
`mortelle_play.fs`, SDL2 (`gfx_mortelle.fs`) et les mots `ui`
(`ui_mortelle.fs`). La première
version a été écrite d'après le seul texte de la page et a deviné le
plateau; la page porte aussi son moteur de règles en JavaScript (l'«
émulateur » « Doorframe v0.62 » est un canvas de 388x448 pixels avec une
palette EGA, sans DOS ni WebAssembly; l'ordinateur est un petit réseau
de neurones avec une mémoire du joueur gardée dans `localStorage`). Les
règles ont été lues là et les nôtres les suivent: un losange de 41
cases (rangées de 1, 3, 5, 7, 9, 7, 5, 3, 1), Monstres et Maçons vont et
prennent en diagonale, un Maçon construit sur ses 8 voisines près de son
Monarque, un Monstre détruit toute Structure (la sienne aussi), à égalité
quand un Monarque est pris la victoire va à celui qui l'a pris, 200
demi-coups au plus. Seul l'ordinateur est à nous (une recherche
alpha-bêta). La page ne donne ni nom de développeur ni licence (seulement
l'inventé « Hecate Software, 1958 »): aucun code ni dessin n'en est
repris; la mention qu'elle donne (« COPYRIGHT (C) 1958 HECATE
SOFTWARE », « public domain works and abandonware ») et son adresse sont
gardées dans `NOTICE` et `examples/games/mortelle/README.md`.

- Prendre le Monarque en étant derrière aux Structures fait perdre: la
  recherche le voit tout de suite (la fin est exacte, sans heuristique),
  vérifié par un test.
- Testé: `mortelle_tests.fs` (250 vérifications, dans `make -C examples
  test-ports`): le losange et ses voisines, les 18 coups du départ
  (comptés à la main), chaque pièce (le Monarque ne prend
  rien, un Monstre prend et détruit, un Ministre saute et n'atterrit
  jamais sur une Structure, un Maçon ne construit que près de son
  Monarque), les coups repris avec les comptes, la fin par Monarque
  pris, par manque de coups et par `plies-limit`, les passes, les coups en
  texte, l'ordinateur (il prend le Monarque quand il est devant, pas
  derrière) et le jeu à la souris; le moteur et le jeu à la souris sont
  lus avec `layers-base`. Perft 2 et 3 (324, 7506) ne sont que des
  chiffres de non-régression: aucun autre programme ne les compte.
- `gfx_mortelle.fs` est dans `make -C examples smoke`; joué sous Xvfb
  avec `xdotool` (les lumières, le mode construction avec `b`, une
  construction) et de même `ui_mortelle.fs` avec IUP (un clic sur une
  pièce, un pas, la réponse de l'ordinateur, le tableau des coups). Il
  est aussi dans la liste de `ui_games.fs`.
- `gfx_mortelle.fs` est en noir et blanc avec contours par défaut (un
  camp blanc, un camp noir, le plateau en deux gris, les lumières en
  noir); `c` rend les couleurs. La page web `mortelle.html` joue ce
  fichier, et `terminal.html?run=ui_mortelle.fs` celui en `ui`. La
  fenêtre `ui` a le même aspect dans View, « Black and white » (en
  couleurs au départ): pièces cernées, plateau gris; vérifié sous Xvfb.
- Dans la liste Android (`ports/android/iup/start.fs`) depuis le
  2026-12-29.
- Pas fait: pas de livre d'ouvertures; les pièces sont dessinées avec des
  rectangles et des disques, pas des sprites.
- `case` et les mots de ce Forth: `>=` et `<=` n'existent pas ici (`<`
  et `0=`); un commentaire `(` ne peut pas contenir de `)`.

## Gemlug (examples/utils/gemlug) - moteur et console faits le 2026-12-24

Un navigateur du protocole Gemini (gemini://, TLS, port 1965): le moteur
en Forth standard (`gemlug.fs`: URL et liens relatifs, ligne d'état,
gemtext, historique, TOFU), le réseau pour Linux (`gemlug_tls.fs`) et un
navigateur en terminal (`gemlug_console.fs`). Détails dans
`examples/utils/gemlug/README.md`; le plan dans IDEAS_fr.md.

- Testé: `gemlug_tests.fs` (147 vérifications, dans `make -C examples
  test-ports`, aussi sous `lugforth-mini`): les morceaux d'une URL et
  les hôtes IPv6, 15 liens relatifs (`..`, `.`, `?q`, `//hôte`, autres
  schémas), l'encodage en pourcentage, la ligne de réponse (état, meta,
  sans meta, mal formée), chaque sorte de ligne gemtext, les
  redirections et leur boucle, l'historique et la confiance des
  empreintes (un fichier écrit puis relu), le tout avec un `transport`
  factice. Pas essayé sous gforth (absent ici).
- Le réseau: `gemlug_tls.fs` appelle `libssl.so.3` et `libcrypto.so.3`
  par `shared-library`, comme les mots SDL2 (SNI par `SSL_ctrl` 55, TLS
  1.2 au minimum par `SSL_CTX_ctrl` 123, l'empreinte par `X509_digest`).
  Essayé contre `openssl s_server -quiet` avec un certificat
  auto-signé: une page, une empreinte égale à celle de `openssl x509
  -fingerprint -sha256`, une seconde visite, un certificat changé
  (refusé, ou demandé dans la console). Aucun vrai hôte Gemini n'a été
  atteint (le réseau de la machine n'en autorise aucun).
- L'appel d'une fonction C laisse son résultat sur la pile même quand la
  fonction ne renvoie rien: `X509_free` et `SSL_free` veulent un `drop`.
  Je l'ai oublié deux fois: `2 =` comparait alors un reste de pile et un
  certificat changé était accepté, et `close` recevait le résultat de
  `SSL_free` comme descripteur de fichier.
- Le Forth standard n'a ni `>=`, ni `-rot`, ni `leave` hors d'une boucle
  `do`, et les locales `{: a n :}` retirent les arguments de la pile
  d'un coup: je me suis trompé une fois sur chacun dans le moteur; les
  tests les ont trouvés et le moteur se charge maintenant avec
  `layers-base`.
- `ui_gemlug.fs` (2026-12-24): l'adresse, Retour, Recharger et Go, une
  zone de texte pour la page, une liste des liens (un double clic suit),
  une ligne pour répondre à une question du site (état 1x), Fichier >
  Enregistrer la page. Les hôtes connus sont passés dans
  `gemlug_known.fs` (mots de fichiers): le web n'a ni mots de fichiers
  ni `allocate`, le moteur les garde donc derrière `defer tofu-save`.
  Essayé seulement dans Chrome sans écran (`terminal.html`) avec un
  `transport` factice: une page, un lien suivi, la question et sa
  réponse, Retour; pas avec IUP (pas d'en-têtes GTK ici). La page est
  lue pendant que la fenêtre attend, 10 secondes au plus, après avoir
  montré « Loading... » par `ui-after`.
- Pas fait: la fenêtre SDL2 (`gfx`) (il faut de l'UTF-8: la
  police 3x5 de `gfx` est en ASCII seulement, `gfx-font` demande
  SDL2_ttf), les certificats client (6x), les noms IPv6
  (`gethostbyname`), pas de délai sur `connect`, le web (un navigateur
  n'ouvre pas de socket TCP).

## Fils d'exécution et messages (lib/pthreads.fs) - 2026-12-01

Le vocabulaire `threads` (dans lib/ depuis 2026.12.05.18: `lib-needs
pthreads.fs`; avant, couche `lugforth`, chargé au démarrage POSIX): `thread join me send recv recv? lock
unlock main-thread`, d'après le multitâche de l'eForth de chochain (note
`docs/fr/dev/inspirations/eforth_chochain_fr.md`). Le fichier
d'uEforth du même nom n'était plus chargé et plantait: sa pile de
retour pour `forth_run` n'avait pas le pointeur de la pile flottante
(`UNPARK` dépile sp, fp et ip), il prenait le lanceur à `'sys 11 cells
+` et cherchait `libpthread.so`.

- `thread` alloue avec `malloc` (pas `here`): un enregistrement, des
  piles de données et de retour de `thread-cells`, une pile flottante de
  `thread-floats`, et deux cellules de code `[ thread-run ][ yield ]`.
  La pile de retour contient ip, fp, sp pour `UNPARK`; la pile de
  données contient l'enregistrement, où `thread-run` trouve le xt.
  `pthread_create` appelle `'runner @` (`forth_run`) avec cette pile de
  retour; `yield` en sort et le fil se termine.
- `me` parcourt la liste des fils et trouve celui dont la pile de
  données contient `sp@`. Chaque boîte aux lettres a un mutex et une
  condition (128 octets chacun, `pthread_mutex_init`,
  `pthread_cond_init`).
- Les fonctions C rendent un `int`: `sign-extend` avant `throw`.
- Limites: `handler` (common/boot.fs) est une seule variable, donc
  `catch` et `throw` ne sont pas propres à chaque fil, et une erreur
  dans un fil arrête Lugforth. `<# #>` et `base` sont partagés aussi
  (`lock` autour des affichages). `pause` (common/tasks.fs) ne fait plus
  rien quand `main-task` est seule, donc un fil peut appeler `ms`; avec
  des tâches coopératives lancées, il ne le peut pas.
- Testé: `lib/pthreads_tests.fs` (9 tests, dans `ninja posix`,
  passés 30 fois de suite), une somme sur 4 cœurs 3,2 fois plus rapide
  que sur un. Pas essayé: macOS, Termux, `lugforth-static` (les noms
  sont dans sa table de symboles générée).

## Forth en direct dans une fenêtre (examples/utils/ui_live.fs) - 2026-12-05

- Une fenêtre `ui` : une zone de texte pour le code, Load, Save et Run,
  une zone pour la sortie. Sur le web : `terminal.html?run=ui_live.fs` ;
  la page n'y charge aucun code d'un autre site (`?run=` ne prend que
  les fichiers à côté de la page) : le code d'ailleurs est collé ou
  chargé par l'utilisateur.
- Run copie le texte dans le dictionnaire (les chaînes faites par `s"`
  peuvent pointer dedans ; le web n'a pas `allocate`), dirige le `type`
  différé vers un mot qui garde la sortie et l'affiche quand même,
  évalue le texte `with-layers` sous `catch`, puis remet `type`. Il
  montre la sortie, puis `ok` et ce que le code a laissé sur la pile
  (retiré : chaque Run part d'une pile vide), ou `error N`. Les
  définitions restent, comme à l'invite.
- Un texte dont les 1024 premiers octets disent `script: forth` est une
  cartouche TIC-80 : `gfx-tic80`, le texte, puis `tic80-run` sauf si le
  texte l'appelle (comme `tic80-included`). Échap la termine et la
  fenêtre revient.
- Nouveaux mots `ui` pour cela, en Forth au-dessus des boîtes de
  fichiers : `ui-text-open ( -- a n )` et `ui-text-save ( a n -- f )`.
  `ports/posix/ui.fs` lit et écrit le fichier (IUP, Haiku et Windows
  n'ont rien à changer en C) ; `ports/web/ui.fs` lit le fichier choisi
  avec `File.text()` et enregistre par un téléchargement.
- Web, textes de toute longueur (2026-12-05) : `ui-copy` demande d'abord
  la longueur de la réponse et agrandit `ui-text-buf` (une value) dans
  le dictionnaire, en doublant à partir de 32 Ko ; il ne coupe, avec un
  message, que ce qui laisserait moins de 64 Ko de dictionnaire (la
  version web a 4 Mo et pas d'`allocate`). Avant, tout texte de plus de
  32 Ko était coupé sans rien dire, `ui-text@` compris.
- Web, `ui-screen-window` (2026-12-05) : règle `context.screenHost` ;
  `js-screen` (ports/web/sdl2.fs) met alors son canvas dans un cadre de
  `U.screenFrame` (barre de titre déplaçable, × règle `quit`),
  `S.overlay` est ce cadre pour que `close-screen` l'enlève, `S.layout`
  laisse la place de la bordure. Run ne le règle que pendant le code.
  Posix : un mot qui ne fait rien.
- Testé : `examples/utils/ui_live_tests.fs` (13, posix avec IUP sous
  Xvfb : sortie, pile, erreurs, `type` remis, un fichier lu), un clic
  sur Run sous Xvfb ; dans Chromium sans écran : Run, un mot inconnu,
  Load de `tic80_hello.fth`, Save (le téléchargement égale le fichier),
  la cartouche lancée et Échap. Pas essayé : Haiku, Windows, un
  téléphone.
- Web seulement (2026-12-05) : le bouton "Run"
  devient "Run in a new window", et "Run fullscreen"
  (`ui-screen-fullscreen` : le cache de toute la page, puis
  `requestFullscreen`, refusé sans bruit quand le clic est trop ancien
  ou le navigateur sans écran). Les cadres de `movable`
  (ports/web/ui.fs) ne sont plus retenus dans la page : seul le point
  saisi y est borné. `windowButtons` ajoute réduire (les autres enfants
  cachés, 220 px de large, `uiPlace` en bas à gauche, empilés dans
  `U.minimized`) et agrandir (fixed, 100vw sur 100vh, l'ancien
  `cssText` de chaque élément gardé pour le remettre ; les enfants
  marqués `uiBody` et ceux qui ont `uiGrow` grandissent ; un canevas
  avec `ui-onresize` est redimensionné par `U.resize` à la place qui
  reste ; le cadre de l'écran règle `host.big`, et `S.layout` lève
  alors la limite `S.zoom`).
- Web, la fenêtre du programme à côté de l'éditeur : le fond du cadre
  de l'écran a `pointer-events:none` et va dans `U.root` quand une
  fenêtre `ui` est affichée, un clic met l'une ou l'autre devant
  (`U.front`, z-index). Le cadre se souvient d'où il a été laissé
  (`U.screenAt`). `ours()` dans sdl2.fs laisse les touches à un
  TEXTAREA, INPUT ou SELECT qui a le focus ; un clic sur l'image le lui
  retire. Pendant que le programme tourne, Forth est encore dans
  `ui-do` : les clics ne font que s'empiler. `ui-screen-stop` (un
  gestionnaire de clic JS sur le dernier bouton) règle `quit` quand un
  écran est ouvert, donc Run arrête le programme, et le Run en attente
  le relance avec le code modifié : une relance, pas un rechargement
  sur place.
- Web, `ui-code` : un `pre` derrière une zone de texte aux lettres
  transparentes (même police à chasse fixe, marges, `white-space:pre`,
  `wrap=off`, défilement synchronisé, une dernière ligne ajoutée), des
  spans faits par `createTextNode`, pas d'`innerHTML`.
  `U.forthPieces` découpe aux blancs, sans expression régulière ni
  barre oblique inverse (le code est dans une chaîne `r|` elle-même
  dans une chaîne modèle JS : `String.fromCharCode` pour la barre
  oblique inverse, la barre et le tilde) : commentaires `\` et `( )`,
  chaînes (`." s" z" c" abort" r" s\" .( r| r~`), le nom après `:`
  et après les mots de définition, les mots de contrôle, les nombres.
  Les noms après `:` (pas `:noname`) font la liste "Words" à côté ; un
  clic sélectionne le nom et amène sa ligne en haut. `setText` appelle
  `uiRefresh`. Posix : `ui-screen-fullscreen` et `ui-screen-stop` ne
  font rien, le bouton "Run fullscreen" n'existe que sur le web
  (`ui-code` : voir plus bas).
- Testé dans Chrome sans écran (1200x800) : couleurs et liste, un clic
  sur un mot, une cartouche lancée dans une fenêtre, "abc" tapé dans
  l'éditeur pendant qu'elle tourne (rien n'est arrivé à la cartouche),
  le cadre tiré au-delà du bord droit, Run de nouveau avec `4 CLS` (la
  nouvelle couleur, le cadre au même endroit), réduire et agrandir les
  deux fenêtres, "Run fullscreen" puis Échap ; `ui_chess.fs` agrandi
  (le plateau de 448 à 813 sur 626, puis retour). `ui_live_tests.fs`
  14 sous Xvfb avec IUP. Pas essayé : un téléphone, un vrai
  `requestFullscreen` (refusé sans écran).
- Plus tard le même jour : `ui-code` partout. Les règles passent en C
  dans `ports/iup/forthcode.h` (`forth_pieces`, positions en octets,
  les couleurs), partagé par `lugiup.c` et `ports/haiku/lughaiku.cpp` ;
  le web garde sa copie JavaScript (`U.forthPieces`), mêmes règles.
  - IUP (`lug_code`) : une `IupList` à côté d'un `IupText` avec
    `FORMATTING=YES`, à chasse fixe. Un changement lance une minuterie
    (250 ms) qui applique une étiquette de format `BULK` + `CLEANOUT`
    avec une étiquette enfant par morceau (`SELECTIONPOS` en
    caractères : les positions en octets sont comptées en UTF-8), et ne
    refait la liste que si les noms ont changé. Un clic sur un nom le
    sélectionne ; la liste prend le focus après son callback, donc une
    seconde minuterie (30 ms) le rend au texte. `ui-onchange` dessus
    garde la minuterie (`code_change_id`). Une par fenêtre : un second
    `ui-code` est un simple `ui-textarea`.
  - Haiku : `LugText` reçoit `words` (un `LugWords`, une `BListView`
    dont `SelectionChanged` sélectionne le nom) et se colore dans
    `InsertText` / `DeleteText` par `SetFontAndColor` (stylable,
    `be_fixed_font`). Compilé et essayé dans la VM : `make -C
    ports/haiku test` (11) et `ui_live_tests.fs` passent, les couleurs
    et la liste s'affichent. Pas essayé là : un clic dans la liste, la
    frappe.
  - Web : la liste est hors du flux (absolue, sous son titre), pour
    que beaucoup de mots défilent au lieu d'agrandir la fenêtre.
  - `ui_live.fs` : "Clear window" demande (`ui-ask`) puis vide les deux
    boîtes ; l'exemple ne revient pas.
  - Testé : GTK sous Xvfb (60 définitions avec accents : couleurs à
    leur place, la liste défile, un clic sélectionne et fait défiler,
    la frappe va dans le texte et se colore, Clear window et sa
    question), la DLL Windows sous wine (couleurs à leur place jusqu'à
    la dernière ligne ; wine n'a pas Courier New), le web dans Chrome
    sans écran (80 mots : la liste de 242 px défile sur 1280 ; agrandie
    468 ; Clear window). `make -C ports/iup test` passe (une fois
    `test-key-timer` a reçu une touche de trop, puis trois passages de
    suite ont réussi, comme sans le changement).
- Ensuite (2026-12-05) : les deux boutons de lancement n'en font plus
  qu'un, "Run", avec à côté une case "Run windowed" (web seulement,
  cochée au départ, `ui-check`) : cochée, `ui-screen-window` comme
  avant ; décochée, l'écran prend toute la page comme avant les
  fenêtres, sans `requestFullscreen` (`ui-screen-fullscreen` reste un
  mot, ui_live ne s'en sert plus). `ui-screen-stop` suit "Run", la case
  vient après. Testé : `ui_live_tests.fs` 15 avec IUP sous Xvfb et sur
  Haiku, Chrome sans écran (cochée : la fenêtre de l'écran ; décochée :
  toute la page, pas de plein écran).
- Ensuite : sur Haiku, `ui` échouait en entier ("Error including") avec
  la bibliothèque du paquet v2026.11.29.1, qui n'a pas `lug_code`,
  `lug_polygon` ni les fonctions de redimensionnement.
  `ports/posix/ui.fs` lie chaque fonction par `ui-fn` : une absente
  devient un mot qui le dit quand il s'exécute (`ui-missing`), et
  `ui-code` retombe sur `ui-textarea`. Essayé dans la VM avec la
  bibliothèque du système : ui_live et ui_convert s'ouvrent ; sous wine
  la DLL se charge toujours.

## Un bureau de fenêtres ui (examples/utils/ui_desktop.fs) - 2026-12-05

Demandé : « un nouveau mode desktop avec ui, qui reprendrait le
desktop existant et pourrait lancer lugforth live, avec une barre de
menu et tâche en haut de l'écran, desktop et web ; le menu démarrer à
gauche aurait le logo » (le nom et le signe de l'en-tête du site,
`docs/pages/logo_name.png`, pas celui dans le rond).

- Plusieurs fenêtres dans `ui`, sur IUP (`ports/iup/lugiup.c`), Haiku
  (`ports/haiku/lughaiku.cpp`) et le web (`ports/web/ui.fs`) : l'état
  d'une fenêtre est dans des globales, échangées avec une copie
  (`use_window`, `U.use`) ; chaque événement porte sa fenêtre et
  `lug_wait` la rend courante. `ui-window` dans une action crée une
  seconde fenêtre, dont le `ui-run` l'affiche et rend la main. Les
  numéros d'action appartiennent à une fenêtre et resservent à sa
  fermeture. Sur IUP les autres dialogues ont la première pour
  PARENTDIALOG ; sur le web ils sont dans sa racine, qui laisse passer
  les clics. Sur Haiku chaque BWindow a son fil : ce qu'il lui faut
  (action des touches, du redimensionnement, taille voulue) est un
  membre de `LugWindow`, et un élément se verrouille par sa propre
  fenêtre.
- Mots nouveaux : `ui-this`, `ui-close`, `ui-onclosed`, `ui-front`,
  `ui-use`, `ui-maximize`, `ui-visible!`, `ui-step`, `ui-fill`,
  `ui-print` / `ui-print-scale` (la police 8x8 de
  `ports/baremetal/font8x8.h`, UTF-8 jusqu'à U+00FF), les codes de
  touches `ui-k-...` (les valeurs d'IUP, traduites sur le web et
  Haiku).
- Un menu surgissant (`IupPopup`) demandé depuis une action Forth ne
  s'est jamais montré avec GTK sous Xvfb ("no trigger event for menu
  popup" : l'action s'exécute après le clic). Appelé dans le callback C
  du clic du bouton, il se montre : `ui-picture-menu[` fait cela
  (`on_menu_button` dans lugiup.c) ; le logo est un tel bouton.
- Partagé avec `desktop.fs` : `examples/utils/desk_icons.fs` (les
  icônes et les lignes `desk-` de `lugforth.ini`, un type 5 pour les
  programmes ui, icône par défaut « Live ») et
  `examples/utils/term_grid.fs` (la grille de caractères, l'analyse
  CSI/SGR et la file des touches du terminal). `desktop.fs` se charge
  toujours avec eux (SDL dummy).
- La fenêtre de terminal : `type`, `key`, `key?` et `form-hook`
  échangés pendant qu'ed, writhdeck ou l'invite Forth tournent ; `key`
  attend avec `ui-step`. Le `bye` d'un programme lancé lève une
  exception par le `terminate` différé, et un drapeau le distingue
  d'une erreur. `included` changerait cette exception en -38 et
  afficherait « Error including » : les deux bureaux incluent par
  `quiet-included` (desk_icons.fs), qui garde le code et ne dit rien.
  Dans `desktop.fs` aussi, le `bye` d'un programme revient maintenant
  au bureau au lieu de quitter Lugforth (ui_live.fs finit par un ; essayé
  avec un petit programme ui sous Xvfb).
- Le logo : `tools/make_logos.fs` écrit ses lignes (56x40, la découpe
  de `logo_name.png` en 1x) entre `( logo: ...` et `( end of the logo )`
  dans ui_desktop.fs ; ses autres sorties sont restées identiques.
- Dans le navigateur : pas d'icône Files ni d'icône dont la commande
  n'est pas un mot (ed, writhdeck) ; les icônes sont replacées.
- Demandé ensuite : "ce qui est lancé depuis ui_desktop reste dans la
  même fenêtre que le desktop, comme un bureau virtuel, comme dans
  ui_live", partout, les programmes gfx aussi, et "tout le bureau à
  l'aspect du toolkit ui". Mots `ui-area[` `]ui-area` `ui-move`
  `ui-icon` `ui-area-colour!` `ui-picture-menu[` `]ui-picture-menu`, et
  pour l'écran de gfx `ui-poll`, `ui-onkeys` (touche enfoncée et
  relâchée) et `ui-pixels` (pas sur le web).
- IUP : la zone est un `IupCbox` dans un `IupBackgroundBox` (sa
  couleur). Une fenêtre créée après est un cadre (`IupBackgroundBox`)
  dans le cbox : une barre de titre et une poignée dessinées dans des
  toiles (un `IupLabel` ne reçoit pas de mouvement bouton enfoncé), des
  boutons plats cacher, remplir, fermer, la colonne, une rangée de
  boutons plats pour ses menus. GTK dessine les enfants d'un conteneur
  dans l'ordre de sa liste et donne les clics selon l'empilement de
  leurs GdkWindow : `frame_raise` retire le cadre du GtkFixed et le
  remet au même endroit, puis monte sa GdkWindow (`ZORDER` seul montait
  les clics, pas le dessin) ; `LUG_GTK` dans le Makefile, ailleurs
  `ZORDER` seul (Windows pas essayé). Les touches arrivent au dialogue
  du bureau (`K_ANY`) et vont au cadre de l'élément qui a le focus,
  sinon à celui du dessus. Une fois montré, le dialogue du bureau garde
  sa taille (RASTERSIZE, SHRINK) : sans cela chaque mise en page le
  réduisait à sa taille naturelle sans gestionnaire de fenêtres. Une
  fenêtre courante fermée rend le bureau courant : un minuteur créé
  ensuite appartenait à la fenêtre fermée et ne partait jamais.
- Web : la zone est une boîte de la page ; les fenêtres créées après s'y
  placent (position absolue), la remplissent agrandies, sont cachées par
  leur bouton réduire ; l'écran de `ui-screen-window` s'y ouvre aussi.
  Les touches relâchées vont à `ui-onkeys` (elles étaient avalées).
- Haiku : des vues qui se chevauchent dans une fenêtre se dessinent
  l'une dans l'autre (essayé dans la VM), donc une fenêtre du bureau est
  une BWindow `B_NO_BORDER_WINDOW_LOOK` et
  `B_FLOATING_SUBSET_WINDOW_FEEL`, `AddToSubset` du bureau : une vue
  titre (glisser gardé sur la zone, ses marques cacher, remplir,
  fermer), une poignée, une vue cadre. Le `FrameMoved` du bureau leur
  envoie `MSG_MOVE_BY` ; leurs threads lisent la place de la zone à
  l'écran sous un `BLocker`. Les icônes sont des vues à elles (image,
  nom blanc, éclairées sous la souris) ; le logo est un `BButton` dont
  `MouseDown` ouvre un `BPopUpMenu` en asynchrone. SDL démarre avec le
  `be_app` de la bibliothèque déjà là (sonde dans la VM : init, fenêtre
  cachée, `SDL_RenderReadPixels` juste).
- gfx dans le bureau : `ports/posix/sdl2.fs` a quatre crochets,
  `host-open` `host-flip` `host-events` `host-close`. Avec eux `screen`
  crée une fenêtre cachée à la taille avec le zoom, un renderer sans
  vsync, et `flip` donne l'image à `host-flip` au lieu de
  `SDL_RenderPresent` ; `events` et `wait` appellent `host-events`. Le
  bureau charge `gfx` d'abord, depuis l'ordre de forth, et garde son
  vocabulaire (chargé depuis le vocabulaire du bureau, un `gfx`
  ultérieur perdait forth). La toile de sa fenêtre reçoit l'image par
  `SDL_RenderReadPixels` (ABGR8888, octets R V B A) dans `ui-pixels` ;
  touches et souris vont à `keys`, `typed`, `mouse-x` / `mouse-y`
  (divisés par le zoom) ; la case de fermeture met `quit!` et Échap, ou
  ferme un écran resté ouvert ; après `bye` ou une erreur l'écran est
  fermé. Un à la fois.
- Trouvé en route : un second `gfx` (un autre programme) ne faisait que
  remettre le vocabulaire en tête, sans `definitions`, donc les mots du
  programme allaient dans forth derrière ceux de gfx (le `px` de Tetris
  caché derrière celui de gfx : partie perdue d'emblée). `gfx` est
  maintenant un mot qui fixe aussi les définitions, sur posix et le web
  (baremetal a son propre `gfx`, inchangé). C'était déjà le cas pour le
  second jeu de desktop.fs.
- Testé : `ui_desktop_tests.fs` (10 : aussi un écran de gfx avec son
  bouton, son image dans la fenêtre, partis après close-screen) avec IUP
  sous Xvfb et sur Haiku dans la VM ; `make -C ports/iup test` 14 (un
  bureau : icône, fenêtre intérieure, son menu, agrandir, un minuteur
  après sa fermeture) sur les deux ; `ui_live_tests.fs` 15 ; `make -C
  examples test-ports`. À la main sous Xvfb, avec et sans openbox :
  icônes, menu du logo, Files, Settings, le terminal Forth tapé, Live,
  glisser par le titre, poignée, cacher et le bouton de tâche, fermer,
  Snake aux flèches et la case de fermeture, Tetris (zoom 3) ; le bureau
  reste agrandi sous openbox. Chrome sans tête : le bureau, le menu du
  logo, Live dans le bureau, cacher, le bouton de tâche, agrandir,
  Settings, le terminal Forth, Snake dans le bureau. Haiku (captures) :
  les icônes, Live et Snake dans des fenêtres du bureau. Pas essayé :
  clics et glisser sous Haiku (la VM n'a pas de pointeur à piloter),
  Windows (IUP sans la remontée GTK), un téléphone. Un écran plus grand
  que le bureau (Tetris au zoom 3 sur un petit) est coupé.
- Ensuite : "certains programmes changent la taille du bureau et on perd
  le desktop" (la zone rétrécie à ses icônes), "une taille de bureau
  fixe dans les settings", et "la couleur de la barre de titre,
  sauvegardée, depuis les settings". La cause : un conteneur IUP ne
  grandit que si l'un de ses enfants le peut ; la zone (`IupCbox`) ne
  contenait que des icônes, donc elle ne remplissait sa fenêtre que tant
  qu'une fenêtre intérieure (des toiles qui grandissent) était ouverte,
  et retombait à ses icônes à la fermeture de la dernière. Un `IupLabel`
  vide `EXPAND=YES` dans la zone la garde extensible. Aussi : la mise en
  page d'un dialogue sans taille à lui se fait à sa taille naturelle,
  pas à celle que le gestionnaire de fenêtres lui a donnée (agrandi,
  seulement après l'affichage) : le dialogue du bureau prend sa taille
  courante comme la sienne à chaque `RESIZE_CB`. Mots nouveaux
  `ui-area-size!` (une taille fixe, la fenêtre s'y ajuste ; `0 0`
  remplit) et `ui-title-colour!` (IUP : la barre de titre est dans une
  boîte de fond, la toile dessine dans sa couleur, le texte noir ou
  blanc selon la luminosité ; web : l'en-tête des fenêtres intérieures
  et de l'écran gfx ; Haiku : `TitleView` la dessine, plus pâle quand
  elle n'est pas active). Réglages : des boutons pour la couleur des
  titres et l'habituelle, une liste de tailles (remplir, 800x600 à
  1920x1080) ; clés de l'ini `desk-area=LxH` (0x0 remplit) et
  `desk-title=RRVVBB` (absente : l'habituelle). Testé : sous Xvfb avec
  et sans openbox (remplit au départ, gardé après la fermeture d'une
  fenêtre, 800x600, titres violets), Chrome sans tête (800x600 depuis la
  liste, titres violets par le choix de couleur), Haiku dans la VM
  (tests 14 et 10, capture en 800x600 aux titres violets). Pas essayé
  avec le gestionnaire de fenêtres de l'utilisateur.
- Ensuite : "le color picker est celui natif de mon pc et s'ouvre en
  dehors du bureau : tout devrait s'ouvrir à l'intérieur du bureau
  virtuel", "pouvoir déplacer les icônes", et "peut-être des emoji ou de
  l'Unicode pour les décorer". `ui-message`, `ui-ask`, `ui-file-open`,
  `ui-file-save`, `ui-colour-ask` sont devenus des `defer` sur posix et
  le web (`ui-native-...` gardent les anciens ; `ui-text-open` /
  `ui-text-save` de posix passent par les mots de fichier).
  ui_desktop.fs les remplace (`desk-dialogs`) par des fenêtres faites
  des mots ui, les mêmes sur tous les ports : un message, une question,
  un choix de couleur (12 teintes du pâle au sombre et une rangée de
  gris dans une toile, la couleur dessous, son hexadécimal dans une
  entrée), et hors du navigateur un choix de fichier (dossier, liste,
  nom, OK, Up, Cancel). Ils attendent avec `ui-step`, comme le terminal
  ; un appel imbriqué garde l'extérieur ; la fermeture du bureau les
  annule (`window-gone`) ; avant `ui-run` les natifs servent. Icônes :
  un glisser de plus de 4 pixels en déplace une au lieu de la lancer ;
  son action s'exécute alors avec `ui-mouse-kind` = `ui-icon-moved` (6)
  et `ui-mouse` sa place, que le bureau écrit dans `lugforth.ini` telle
  quelle (pas bornée par le `dk-w` du bureau SDL). IUP : un bouton ne
  reçoit pas de mouvement, donc `BUTTON_CB` lance un `IupTimer` de 20 ms
  qui suit `CURSORPOS`, et le clic après un glisser est ignoré
  (`LUGMOVED`) ; web : événements pointer avec capture ; Haiku :
  `IconView` avec `SetMouseEventMask`. Aussi : la toile du titre d'une
  fenêtre du bureau est aussi large que son titre (une fenêtre
  "Question" le coupait). Emoji : Noto Color Emoji est installé ici et
  dans la VM Haiku, et IUP/GTK montre les emoji en couleur dans les
  libellés et boutons (essayé) ; rien n'est encore décoré, le choix
  revient à l'utilisateur. Testé : `ui_desktop_tests.fs` 12 (une
  question répondue par un minuteur, les couleurs en hexadécimal) avec
  IUP sous Xvfb et sur Haiku ; sous Xvfb avec openbox et xdotool : choix
  de couleur (une case, OK : $00FF00), question, choix de fichier (un
  fichier, OK : son chemin), message fermé par sa case, Tetris glissé
  (gardé dans l'ini d'un LUGFORTH_HOME de test, pas lancé) ; Chrome sans
  tête : le choix dans le bureau, Snake glissé par des événements souris
  et pas lancé ; capture Haiku : le choix dans le bureau. Pas essayé :
  un glisser à la main sous Haiku, le choix de fichier sous Haiku.
- Puis l'utilisateur a choisi la première option des emoji : un emoji
  devant les noms que montre le bureau (icônes, menu du logo, barre des
  tâches, titres de ses fenêtres et dialogues). Seulement à l'affichage
  : `lugforth.ini` garde les noms tels quels, le bureau SDL dessine ses
  libellés avec une police bitmap. `icon-emoji` le choisit selon la
  sorte et la commande (📁 fichiers, 💻 le terminal Forth, 🖥️ la console,
  ✏️ ed, 📝 writhdeck, ⚙️ réglages, ⚡ Lugforth live, 🪟 un autre programme
  ui, et pour gfx selon le nom du fichier : 🐍 snake, 🧱 tetris, 🔢 2048, 💣
  mines, ✨ demo, 🎯 pinball, 👾 invaders, 👻 pacman, ♟️ chess, 🎵 music,
  sinon 🎮) ; `with-emoji` le met devant un nom dans l'un de quatre
  tampons tour à tour. Piège rencontré de nouveau : `>r` dans un mot à
  locales (elles sont sur la pile de retour) donnait une longueur fausse
  et une erreur -9 au démarrage, muette sous la forme "Error including".
  Les tests cherchent une tâche par `search` maintenant. Testé : tests
  12 sur IUP et Haiku ; captures sous Xvfb (menu, barre des tâches,
  icônes, titres), Chrome sans tête (menu, icônes) et Haiku (icônes,
  tâches, titres). Vu sous Haiku : le terminal Forth s'y ouvrait plus
  petit que ses 80x30 caractères (corrigé plus bas).
- Ensuite : le bouton des réglages "Usual title bar" renommé "Default
  title colour" ; "sous Haiku, avec un petit bureau, la fenêtre de
  Minesweeper dépasse ; il faudrait pouvoir l'agrandir et la réduire,
  les pixels sont gros" ; "pas compris la différence entre Console et
  Forth" (dans le bureau ui, les deux lançaient l'invite Forth ; Console
  est la console SDL de desktop.fs) ; "une taille de police par défaut
  pour le terminal Forth, dans les réglages", "la fenêtre console sous
  Haiku est un peu petite, idéalement garder la taille de la dernière
  ouverture", "Ed ne sert à rien sur le bureau, writhdeck est mieux",
  "simple ou double clic dans les réglages", et "ouvrir la console SDL
  (lugforth --gui) depuis le bureau ui". Nouveau mot `ui-pixels-from ( a
  w h -- )` (`ports/iup/canvas.h`, donc IUP et Haiku ; un jumeau JS sur
  le web) : une image de n'importe quelle taille, aussi grande que la
  toile le permet en gardant ses proportions, du noir autour. La fenêtre
  gfx garde la dernière image lue par `SDL_RenderReadPixels` dans un
  tampon à elle et la montre avec ce mot à chaque `flip` et à chaque
  redimensionnement (`ui-onresize`) ; `mouse-x` / `mouse-y` repassent
  par le même ajustement ; dans un bureau de taille fixe la fenêtre ne
  s'ouvre pas plus grande que lui (`fit-size`). Console (sorte 4)
  lançait d'abord `system("'lugforth' --gui </dev/null >/dev/null
  2>&1 &")`, le chemin
  de lugforth rendu absolu au départ (un programme gfx peut changer de
  dossier sous Haiku) ; dans le navigateur, elle reste le terminal
  Forth. Ed (sorte 1, commande `ed`) n'est pas montré dans le bureau ui
  (`icon-shown?`) mais reste dans `lugforth.ini` pour desktop.fs.
  Terminal : une case fait 8x12 fois `dk-term-font` (1 à 3,
  `ui-print-scale`) ; la taille de la toile est retenue à chaque
  redimensionnement et écrite à la fermeture du terminal. Double clic :
  le second clic sur la même icône en moins de 500 ms (`ms-ticks`).
  Nouvelles clés de l'ini `desk-term=LxH`, `desk-term-font=N`,
  `desk-click=N`. Haiku : le petit terminal venait de la mise en page,
  qui donnait à une toile qui suit sa fenêtre sa plus petite taille
  (160) au lieu de celle demandée ; `to_preferred` dans `lug_show`
  agrandit la fenêtre de ce qui manque à la toile (le `PreferredSize` de
  la mise en page faisait 220 de haut, donc pas utilisé). Testé :
  `ui_desktop_tests.fs` 17 (aussi l'image mise à l'échelle dans une
  fenêtre plus large, pas de ed, le double clic, l'ajustement dans un
  bureau de 640x480, de plus grandes lettres) sur IUP sous Xvfb et sur
  Haiku dans la VM ; `make -C ports/iup test` 14 et `make -C ports/haiku
  test` ; sous Xvfb : Minesweeper dans un bureau de 800x600, puis réduit
  par sa poignée (l'image mise à l'échelle, la souris sur la bonne
  case) ; Console a lancé un processus `lugforth --gui` ; capture sous
  Haiku : le terminal en 800x480. Pas essayé : un redimensionnement à la
  main sous Haiku, la console SDL lancée sous Haiku, le jumeau web de
  `ui-pixels-from` (pas de fenêtre gfx dans le bureau du navigateur).
- Puis (v2026.12.05.14) : "la console s'ouvre en dehors de la fenêtre",
  "un bouton effacer (avec confirmation) dans le gestionnaire de
  fichiers", "Ouvrir sur un fichier texte (LICENSE) plante lugforth".
  Console lance maintenant la console SDL de `sdl2_console.fs` dans le
  bureau, dans le même processus : les crochets `host-open` /
  `host-flip` / `host-events` de la fenêtre gfx, et les touches, le
  texte et la souris de la fenêtre ui changés en événements SDL
  (`SDL_PushEvent` : TEXTINPUT, KEYDOWN avec son scancode, que
  `key-index` lit pour les flèches, boutons et mouvements de souris,
  SIZE_CHANGED quand la fenêtre change de taille, SDL_QUIT pour sa case
  de fermeture). Le code de la console est évalué une fois (`sdl2
  gui-src eval-copy`, pas `gui-load`, qui rechargeait sdl2 et perdait
  les crochets) ; `type`, `key`, `key?` et les crochets de l'éditeur de
  ligne sont gardés et remis après. `argc` vaut 1 pendant ce temps, pour
  que `script-bye` à la fin d'un jeu inclus ne fasse pas `bye` (il
  donnait "Error including ... -38"), et `sourcefilename` vaut `./-`,
  pour que `include` lise les chemins depuis le dossier du bureau. Haiku
  : SDL remontrait sa fenêtre cachée après `SDL_SetWindowSize` (cachée à
  nouveau), et change de dossier pour celui de lugforth à l'ouverture
  d'un écran (`cwd-keep` au début, `cwd-back` à chaque écran).
  `sdl2_console.fs` : `screen` oublie `con-renderer`, un nouveau
  renderer à la même adresse faisait croire à la console qu'elle était
  encore montrée. `lugiup.c` : Échap donnait `K_ESC` (`$FF1B`) au lieu
  de 27, et la fonction des touches rend maintenant `IUP_IGNORE`, sinon
  GTK ôtait le focus de la toile sur une flèche et les touches suivantes
  étaient perdues. Le "plantage" de LICENSE était un blocage : writhdeck
  attend avec `key?`, qui ne traitait aucun événement ui ; `t-key?`
  dessine maintenant le terminal et appelle `ui-poll`. Fichiers : Delete
  demande avec `ui-ask`, puis `delete-file` ou `rmdir`. Testé :
  `ui_desktop_tests.fs` 18 (Delete répondu par une minuterie) sur IUP
  sous Xvfb et sous Haiku ; `make -C ports/iup test` 14 ;
  `sdl2_console_tests.fs` 13 ; sous Xvfb : dans la console, `words`, un
  redimensionnement (le texte remis en page), 2048 avec ses flèches,
  Échap qui ramène l'invite, la case de fermeture qui ramène au bureau,
  LICENSE ouvert dans writhdeck ; `lugforth --gui` seul inchangé ;
  captures sous Haiku : la console avec `6 7 * .` et 2048 dans le
  bureau. Pas essayé : les touches sous Haiku (rien pour les envoyer
  dans la VM), le web (Console y reste le terminal Forth).
- Puis (v2026.12.05.15) : "je ne peux plus taper du texte dans Lugforth
  live (mais le charger depuis le disque, oui)" et "cacher certaines
  icônes du bureau". Le texte de Lugforth live, et tout texte ou liste
  d'une fenêtre du bureau, ne prenait aucune touche sous IUP/GTK (la
  v.12 commitée faisait pareil). Causes dans `lugiup.c` : une fenêtre
  est remontée en la retirant de son `GtkFixed` puis en l'y remettant,
  ce qui faisait perdre le focus à son texte ; c'était fait à chaque
  action d'une fenêtre qui n'était pas au-dessus (un changement du texte
  en est une) et pendant le clic sur son titre, dont la toile perdait
  alors sa fenêtre pendant que GTK gardait sa capture, si bien que le
  clic suivant n'allait nulle part. Maintenant `frame_raise` laisse en
  place une fenêtre déjà au-dessus, rend le focus au widget qui l'avait,
  et ôte le focus d'une fenêtre qui passe dessous ; un clic sur un cadre
  et tout clic dans une fenêtre sous une autre (pris par un
  `GtkGestureMultiPress` en phase de capture sur la fenêtre du bureau,
  puisqu'un texte ou une liste prend le clic avant le cadre) la
  remontent depuis `g_idle_add`, après le clic. Textes et listes gardent
  la couleur des champs (`TXTBGCOLOR`) : ils prenaient le gris du cadre,
  hérité par `BGCOLOR`, qui ressemblait à un champ où l'on ne peut pas
  taper. Icônes cachées : l'octet 95 de la fiche d'une icône, des lignes
  `desk-hide=nom` (écrites par le bureau ui seulement) ; l'icône est
  faite puis cachée par `ui-visible!`, donc Hide or show dans les
  réglages agit tout de suite ; une icône cachée reste dans le menu du
  logo. desktop.fs garde maintenant, quand il enregistre, les lignes
  `desk-` qu'il n'écrit pas (`desk-area`, `desk-term`, `desk-hide`...) :
  il les effaçait. Les réglages mettent leurs trois choix sur une ligne
  et tiennent dans un bureau de 800x600. Le bureau web ne se chargeait
  plus depuis la v.14 (`sourcefilename!` et `'argc` n'y existent pas) :
  protégé. Testé : `ui_desktop_tests.fs` 22 (cacher, la ligne de l'ini,
  relue, remontrée) sur IUP sous Xvfb et sous Haiku ; `make -C ports/iup
  test` ; sous Xvfb à la main : taper dans Lugforth live dans le bureau,
  Files remonté par son titre puis Live remonté par un clic dans son
  texte et tapé dedans, Writhdeck caché depuis les réglages et encore
  caché après un redémarrage, la console toujours tapée ;
  l'enregistrement de desktop.fs garde l'ini tel quel ; le bureau web se
  charge dans Chrome sans écran. Pas essayé : taper sous Haiku (pas de
  touches dans la VM), les réglages dans le navigateur, IUP sous
  Windows.
- Puis (v2026.12.05.16) : "pour Console, laisse le prompt habituel de
  lugforth, pas besoin de rappeler bye or the x closes it", "idem pour
  Forth". `repl` de ui_desktop.fs écrit la bannière du démarrage
  (`Lugforth vVERSION`, `=:;============>>`, `type 'info' for help`) ;
  la version est la première ligne de `info` jusqu'à " - rev", attrapée
  en mettant `type` de côté un instant (aucun mot du noyau ne la donne
  seule). Testé : `ui_desktop_tests.fs` 22 (la ligne 0 du terminal
  commence par `Lugforth v`), captures sous Xvfb de Console et de Forth.
  Le terminal Forth du bureau SDL (desktop.fs) fait de même.
- Puis (v2026.12.05.17) : "en mode web console se lance, mais reste
  bloqué si on le lance une seconde fois ; au final ne garde que
  console". Toute fenêtre ouverte une seconde fois restait invisible sur
  le web (terminal, réglages...) : `ports/web/ui.fs` avait deux
  fonctions JS `blank` dans la même portée depuis les couleurs de
  ui_live (dc4ab92) ; la seconde, `blank(c)` de la coloration du code,
  remplaçait celle qui remet à zéro les champs d'une fenêtre, donc
  `U.shown` restait vrai et `U.show` refusait la nouvelle fenêtre.
  Renommée `spaceCode`. L'icône Forth (sorte 1, commande `repl`) n'est
  plus montrée dans le bureau ui (`icon-shown?`, comme Ed) : Console est
  la même invite ; elle reste dans `lugforth.ini` pour desktop.fs. Testé
  : Chrome sans écran par CDP, Forth puis Console deux fois de suite
  avec `bye`, `6 7 * .` dans la dernière, Lugforth live avec ses mots en
  couleurs ; `ui_desktop_tests.fs` 23 sur IUP sous Xvfb (un local `i` du
  test de masquage cachait l'indice de boucle, corrigé).


## Le dossier lib/: bibliothèques hors du binaire - 2026-12-05

Alan a demandé un état des lieux des mots intégrés utilisés par un ou
deux exemples, puis: "Sors tic-80 pour voir, on verra ensuite si tout
fonctionne pareillement avec include (web, haiku, linux). Sors également
httpd, web-interface, telnetd et pthreads dans lib dédiée", dans un seul
`lib/` à la racine, chargeable depuis n'importe quel dossier. Fait en
v2026.12.05.18:

- `lib/tic80.fs`: le corps de l'ancienne chaîne `tic80-source` (58 Ko).
  `common/tic80.fs` ne garde que le chargeur (`tic80-loader`,
  `gfx-tic80`, la détection des cartouches `tic80-cart?`
  `tic80-included` `tic80-forth?`), donc `lugforth cart.fth` et les
  cartouches de Lugforth live marchent comme avant; `tic80-lib` lit le
  fichier (`lib-path` sous POSIX, `include lib/tic80.fs` sur le web,
  copié dans `out/web/lib/` et dans `demo/lib/` du site).
- `lib/httpd.fs`, `lib/telnetd.fs`, `lib/web_interface.fs`: déplacés
  tels quels de ports/posix, toujours des chaînes paresseuses. Le
  démarrage ESP32 les intègre de là (`needs ../../lib/...`:
  l'importateur développe un `needs` partout, vérifié avec
  tools/importation.py). `lib/pthreads.fs` (et ses tests): il était
  compilé au démarrage, le vocabulaire `threads` n'est donc plus dans le
  binaire ni dans layers.fs.
- `ports/posix/lib_path.fs` (démarrages posix et mini): `lib-path ( a n
  -- a2 n2 )` et `lib-needs ( "nom" -- )` (couche apps). Ordre:
  $LUGFORTH_LIB, à côté de lugforth, ../../lib, ../share/lugforth/lib,
  ../data/lugforth/lib, $LUGFORTH_EXAMPLES/../lib,
  ~/config/data/lugforth/lib et /boot/system/data/lugforth/lib (Haiku).
  Le dossier de lugforth: readlink de /proc/self/exe (cherché avec dlsym
  à l'exécution), sinon argv 0, sinon PATH pour un nom nu (Haiku,
  macOS). Son premier tampon s'appelait `lib-name`, qui masquait le
  `lib-name` de posix.fs (noms des bibliothèques SDL): renommé
  `lib-wanted`.
- Paquets: tools/release_lib.sh (lib/ sans les tests) dans l'archive
  Linux et le zip macOS (à côté de lugforth), Haiku (data/lugforth/lib)
  ; make_appimage.sh `--lib DIR` (usr/share/lugforth/lib).
  tools/static_syms.py lit aussi lib/ (fonctions pthread du binaire
  statique). Windows n'a pas lib-needs (son propre lib/ et lib-include).
- Tailles: out/posix/lugforth 518392 -> 452856 octets; lugforth-mini
  182520 -> 186616 (lib_path.fs).
- Testé: ninja posix (tous les tests, pthreads 9 depuis lib/),
  tic80_tests 24 depuis un autre dossier, `lugforth tic80_hello.fth`
  depuis un autre dossier, gfx-tic80 à une invite nue, lib-needs
  httpd/telnetd/pthreads avec LUGFORTH_LIB, LUGFORTH_EXAMPLES et les
  dispositions archive, AppImage et Haiku simulées; lugforth-static
  (threads, lib-path); ui_live_tests 15 sous Xvfb; gfx-tic80 sur le web
  dans Chrome sans écran par CDP. VM Haiku: lib-path par chemin complet
  et par nom nu via PATH, pthreads_tests 9 (premier essai des threads
  sous Haiku), tic80_tests 23/24, le même échec test-pmem-time qu'avant
  le changement.
- Android (écrit à l'aveugle, sa chaîne de compilation n'est pas sur ce
  PC): build_apk.sh met lib/ dans les assets (assets/lib, et
  assets/web/lib/tic80.fs pour la page web), Files.java le copie dans
  <home>/lib à chaque démarrage, SdlActivity fixe LUGFORTH_LIB. Termux:
  install.sh copie lib/ dans $PREFIX/share/lugforth/lib
  (../share/lugforth/lib depuis $PREFIX/bin). NOTICE nomme lib/tic80.fs
  (la police de TIC-80) et lib/pthreads.fs. Web: une cartouche (`\
  script: forth`, `: TIC 2 CLS ... RECT ;`) lancée depuis Lugforth live
  dans Chrome sans écran dessine dans sa fenêtre (les mots de TIC-80
  arrivent maintenant par une lecture asynchrone).

### lib/ depuis un zip: lugforth-full et lugforth-lib.zip - 2026-12-06

Alan: trois versions (mini, normale, "full" avec toutes les libs), et
les libs en zip ou embarquées dans le binaire? Fait en v2026.12.06.1,
dans ports/posix/lib_path.fs (environ 60 lignes de Forth, sans inflate):

- Quand aucun dossier n'a le fichier, `lib-include ( a n -- )` (ce
  qu'appellent maintenant `lib-needs` et `gfx-tic80`) lit un zip:
  d'abord celui collé à la fin de lugforth lui-même (`lib-self`, le nom
  complet du programme qui tourne), puis `lugforth-lib.zip` dans son
  dossier. Le texte de l'entrée est évalué avec les couches
  (`with-layers`). Un nom
  déjà exécuté est retenu (`lib-seen`), car `required` ne connaît que
  les fichiers. Le texte n'est jamais libéré: les chaînes r| y pointent.
- Le lecteur trouve l'enregistrement de fin dans les 600 derniers
  octets, puis le répertoire central, et calcule combien d'octets
  précèdent le zip (`zp-base`: où le répertoire se trouve vraiment moins
  son champ de décalage), donc un zip seul et un zip collé à un ELF se
  lisent pareil. Seules les entrées de méthode 0 (stockées); une
  entrée compressée est "introuvable". Noms sans dossier.
- tools/pack_lib.fs (premier outil en Forth standard, voir CLAUDE.md):
  `pack-lib FICHIER` écrit le zip, `pack-append FICHIER` l'ajoute à la
  fin d'un fichier existant (cp fait la copie, donc le bit exécutable
  reste: le Forth ANS ne sait pas faire chmod). Les fichiers sont les
  lignes de lib/MANIFEST (le Forth ANS ne sait pas lister un dossier).
  Entrées stockées, datées du 1980-01-01, décalages relatifs au début
  du zip: lugforth, lugforth-mini et gforth écrivent les mêmes octets
  (`cmp`), `unzip -t` est content. `unzip -l lugforth-full` marche avec
  un avertissement sur des octets en trop, comme pour toute archive
  auto-extractible. Il a d'abord existé en pack_lib.py (jamais
  commité).
- release.yml ajoute `lugforth-lib.zip` et
  `lugforth-full-VERSION-linux-x86_64` aux fichiers de la release (le
  tarball garde son dossier lib/). tools/lib_zip_test.fs (un TestCommand
  de ports/posix/BUILD; en Forth, ses commandes passent par SYSTEM)
  vérifie le zip à côté d'une copie de lugforth, le zip collé, un zip de
  zip(1), les mêmes octets sous gforth, le message d'un nom introuvable,
  loin de tout lib/, et que lib/MANIFEST nomme chaque bibliothèque.
- Testé: Linux (ces trois cas, un lien vers le binaire full, un nom nu
  trouvé par PATH, gfx-tic80 depuis le zip avec le pilote vidéo dummy),
  ninja posix. Non testé: Haiku (la VM était éteinte), Windows (pas de
  lib-needs), macOS (ajouter à un binaire signé casse la signature:
  signer après le collage, ou garder le zip à côté).
- Idée restante: la même colle donne un programme en un seul fichier
  (lugforth plus un zip avec un main.fs lancé au démarrage), et permet
  d'ajouter ses propres libs à n'importe quel lugforth.

Même jour, v2026.12.06.2 (Alan: "j'ai mis lib/ dans
/tmp/lugforth-lib.zip et cela ne détecte pas"; son zip venait de `zip`,
donc compressé):

- ports/posix/lib_path.fs décompresse maintenant (RFC 1951 d'après
  puff.c, environ 90 lignes: blocs stockés, fixes et dynamiques, tables
  `iz-*`), donc un zip de zip(1) marche tel quel. Une entrée est aussi
  trouvée avec un dossier devant son nom (`lib/tic80.fs`, par `zip -r
  x.zip lib`): `zp-name?` compare la fin du nom et veut un `/` avant.
  lugforth-mini a grossi d'environ 4 Ko (190712 -> 194808).
- gl.fs, abc.fs et sdl2_abc.fs déplacés dans lib/ (Alan d'accord; les
  mots ANS restent intégrés). Trois petits chargeurs dans
  ports/posix/lib_stubs.fs gardent les noms `opengl`, `sdl2-abc`,
  `gfx-abc`: chacun appelle `lib-include` et le fichier redéfinit le
  mot, donc aucun exemple n'a changé. lib/abc.fs est l'ancien
  common/abc.fs: les boots web, pico, esp32, efi, dos et rpi le lisent
  dans lib/ (`needs ../../lib/abc.fs`, vérifié seulement par
  l'importateur). Binaire 456952 -> 436472 octets. Le test
  examples/music/abc_random_tests lance d'abord `lib-needs abc.fs`,
  avant `also internals` (lib-include rétablit l'ordre de recherche, un
  `also internals` placé avant serait perdu).
  ports/posix/lineedit_tests.fs complète sdl2_co au lieu de sdl2_a.
- Testé: sdl2_abc_tests 19, abc_random_tests 3, gl_tests 8 sous Xvfb,
  `make -C examples smoke` (gfx_pianoroll, gfx_roguelike), ninja posix,
  tools/lib_zip_test.fs avec un zip de zip(1), sdl2-abc et opengl lus
  depuis un zip compressé loin de lib/. Non lancés: ninja web, les
  cartes.

Même jour (v2026.12.06.3): la nouvelle règle de CLAUDE.md, des outils
en Forth standard, a été appliquée à ces deux outils. `system ( a n --
)`, le SYSTEM de Forth 2012, manquait à lugforth: ajouté dans
ports/posix/lib_path.fs (et `system` dans la liste standard de
common/layers_tests.fs). Le statut de la commande est perdu, donc
lib_zip_test.fs lit les fichiers que ses commandes écrivent. Lancé avec
lugforth, lugforth-mini et gforth: les trois passent.

Le même jour (v2026.12.06.8): visual, blocks-editor, x11, graphics (sa
fenêtre) et writhdeck passent aussi dans lib/ (Alan d'accord). git mv:
common/visual.fs et blocks_editor.fs, ports/posix/x11.fs,
ports/posix/graphics.fs (devenu lib/x11_graphics.fs, la partie générique
reste dans common/graphics.fs) et editors/writhdeck.fs avec ses tests.
Sur POSIX les noms restent des mots-relais: `visual` et `blocks-editor`
dans ports/posix/lib_stubs_base.fs (le mini les a aussi: il perd 12 Ko
de source et garde les mots), `x11`, `graphics ... window` et
`writhdeck` dans lib_stubs.fs. Un relais appelle `lib-include`, puis
`lib-again ( a n -- )`, qui trouve le mot que le fichier a redéfini et
l'exécute: le mot lit donc encore la suite de la ligne (`writhdeck
notes.txt`, `blocks-editor 5`). Deux pièges: `lib-include` garde
maintenant l'ordre de recherche de l'appelant (un fichier inclus le
laissait tel qu'il était à sa fin, et `graphics -1 -1 window` perdait
`graphics`), et le relais ne doit pas évaluer la suite de la ligne (dans
une chaîne évaluée, c'est toute la chaîne).

2026-12-07 (v2026.12.07.4 et .5): le même piège a mordu de nouveau.
`lib-include` garde l'ordre de recherche, donc une bibliothèque ne peut
plus s'y installer: une cartouche TIC-80 (`lugforth leaves.fth`, `script:
forth`) définissait ses mots dans le vocabulaire tic80, hors de l'ordre
(`bh NOT FOUND`), et `opengl` (gl.fs) n'entrait pas dans son vocabulaire.
Maintenant `lib-include` garde aussi le vocabulaire courant (gl.fs le
laissait dans apps), `gfx-tic80` dit `also tic80 definitions` après le
chargement, le relais `opengl` lance le nouveau mot par `lib-again`, et
`lib-needs` prend un nom avec ou sans `.fs`. Un test au chargement dans
lib/tic80_tests.fs vérifie qu'un mot défini après `gfx-tic80` est trouvé.

Web, v2026.12.07.6: un collage dans une zone de texte d'une fenêtre des
mots `ui` (Live Forth) allait aussi à la console, car `platform.fs`
écoute `paste` sur toute la fenêtre; le texte sortait dans la console à
la fermeture de la fenêtre. L'écouteur ignore maintenant un collage tant
qu'une fenêtre ui est ouverte (`context.ui.running`). Vérifié par CDP: un
événement `paste` sur la zone de code de ui_live.fs, puis le bouton de
fermeture, en cherchant le texte dans la page.

Les amorces sans lib-needs (windows, pico, efi, esp32, rpi, dos) gardent
visual et blocks-editor intégrés par le nouveau common/phase_visual.fs
(needs ../lib/visual.fs et blocks_editor.fs), après phase_filetools.fs.
writhdeck.fs ne fait `needs editor.fs` que si ed-src n'est pas défini:
sur POSIX il utilise le ed intégré. Les constructeurs de disque
(Makefile efi et rpi, efi_qemu_test, baremetal_qemu_test, dos_stage,
release.yml) le prennent dans lib/. Testé: ninja posix (writhdeck_tests
depuis lib/, lib_zip_test avec le nouveau MANIFEST), editors_pty_test
sur lugforth et sur writhdeck-gforth.fs, blocks_editor_pty_test,
`visual` dans lugforth et lugforth-mini, `graphics -1 -1 window` et
`x11` sous Xvfb, importateur des six amorces, ninja web. Non lancé: les
cartes et la version Windows.

### Android vérifié sur une Nexus 7 (2012), LineageOS 14.1 - 2026-12-06

La chaîne Android est maintenant sur ce PC (NDK 26.1, build-tools 34),
donc le code de la v2026.12.05.18 (lib/ dans les assets, Files.java,
SdlActivity) a compilé pour la première fois, en v2026.12.06.4. La
tablette n'a que armeabi-v7a (ARM 32 bits, API 25; l'APK demande
l'API 24). Trouvé et corrigé:

- faults_android.h lisait `uc_mcontext.pc`, qui n'existe qu'en arm64:
  `FAULT_PC` choisit maintenant le registre de arm, arm64, x86_64 et
  i386.
- AndroidManifest.xml fixait `versionCode="1"`, et aapt2 n'injecte
  `--version-code` que si le manifeste n'en a pas, donc tous les APK
  disaient 1. Retiré: le code est maintenant 2026120604 (de BUILD), le
  nom 2026.12.06.4.
- build.sh (le binaire en ligne de commande) liait libc++_shared et
  échouait sur l'appareil: maintenant `-static-libstdc++`, comme
  build_apk.sh.

Vérifié sur la tablette par `adb shell` (le binaire en ligne de
commande): arithmétique, `1 cells` = 4, flottants, fils, `lib-needs` de
httpd, pthreads et web_interface depuis un zip de zip(1) (compressé,
noms avec lib/), donc l'inflate marche avec des cellules de 32 bits.
L'APK s'installe (`adb install -r`, primaryCpuAbi armeabi-v7a). Pas
fait: ouvrir les écrans de l'application (installation seulement,
comme pour le téléphone), donc la console SDL en 32 bits (décalages de
SDL_Surface et autres, appels avec des valeurs de 64 bits) reste à
essayer: sdl2.fs lit le SDL_Event par des décalages d'entiers, qui ne
dépendent pas de la taille des pointeurs.

Couleurs de la console SDL d'Android, v2026.12.06.5 (Alan: changer les
couleurs du texte et du fond de l'écran; `bg` ne colore que les
caractères existants). `bg` et `fg` (common/ansi.fs) envoient les
séquences ANSI 48;5;n et 38;5;n, donc règlent la couleur de ce qui est
affiché ensuite, dans un terminal comme dans la console SDL. Le mot pour
toute la fenêtre existait déjà: `console-colors ( fg bg -- )` de
ports/posix/sdl2_console.fs (0 à 15 ou $rrggbb, -1 garde une couleur,
il enregistre le choix dans l'ini), comme `graphic-paper` pour le
dessin. Il manquait un moyen d'y accéder sur un téléphone: la carte du
bouton ⋮ d'Android a maintenant "Colors" (MenuBar.java: des préréglages,
ou deux listes des huit encres), qui tape `F B console-colors` par
`Target.command` (SdlActivity.command, le code de `run`). L'activité web
n'a pas cette entrée (`canColor` faux). Compilé et installé sur la Nexus
7, pas ouvert d'ici.

Version web d'Android, tous les exemples, v2026.12.06.6 (Alan: côté web
il y avait très peu d'exemples, il faut atteindre ceux du côté SDL). Ce
sont les mêmes fichiers: build_apk.sh met `examples/` une seule fois
dans `assets/examples`; l'activité SDL le copie dans les fichiers de
l'application, l'activité web sert `examples/...` depuis les assets
(WebActivity, shouldInterceptRequest) et les liste dans la carte ⋮. Un
appui lance `lugrun('include examples/...')`, une nouvelle fonction de
platform.fs qui pousse les codes d'une ligne et Entrée dans
`context.inbuffer` (testé dans Chrome sans fenêtre: `1 2 + .` et
`include examples/lessons/01_hello.fs`). L'APK porte maintenant tout
out/web (il n'avait que trois jeux), et index.html liste les jeux,
`ui_desktop` et `ui_live`: les mots `ui` existent côté web d'Android par
ports/web/ui.fs. Certains exemples ont besoin de mots propres à SDL
(mixer, SDL_image) et s'arrêtent sur une erreur là. Compilé et installé
sur la Nexus 7, pas ouvert d'ici.

`ninja posix` fabrique aussi le zip et le binaire full, v2026.12.06.7
(Alan: ninja peut-il faire lugforth-full ?): deux règles `Command` de
ports/posix/BUILD lancent tools/pack_lib.fs avec le lugforth qui vient
d'être construit (`out/posix/lugforth-lib.zip`, et
`out/posix/lugforth-full`, un `cp` de lugforth plus `pack-append`).
Elles dépendent de lib/MANIFEST, des fichiers de lib/ et de pack_lib.fs,
donc une modification d'une bibliothèque les refait. Le workflow de
release construit encore son propre binaire avec gcc et lance les deux
mêmes commandes.

## Un assembleur Uxntal (examples/system/varvara/uxntal.fs) - 2026-12-06

Alan a demandé un compilateur (assembleur) Uxntal en Lugforth, dans
examples/system/varvara. uxntal.fs lit un fichier .tal et écrit le .rom
et le .rom.sym, et affiche ce qu'affiche uxnasm. C'est tout le langage
d'uxnasm du 2025-01-15: tous les runes, les 32 opcodes et leurs modes 2
k r, les macros, `~fichier`, les sous-labels, les lambdas, les
références en avant (corrigées à la fin). Les noms sont dans un pool,
les labels et les macros dans une seule table de hachage (les macros
sous la clé `%nom`), les références dans une liste, les macros sont des
tranches du texte source (jamais libéré).

Vérifié contre l'uxnasm installé: la ROM, le .sym et les messages de
boot, devtest, tone, des fichiers tal de bench, xo-fixed, un fichier
avec tous les runes, et writhdeck.tal et writhdeck-cli.tal de writhdeck-
uxn (1725 lignes, 16 Ko, 1019 labels; 0,14 s) sont identiques. Ce qu'il
a fallu copier: les octets nuls à la fin de la ROM sont supprimés, mais
une référence compte en entier (`=x` finissant par 00 garde les deux
octets); un label qui est un nombre hexadécimal ou un opcode est refusé
(`@a` est une erreur); le label d'une lambda s'appelle lambda grec et
deux chiffres hexa dans le .sym; `'x` n'est pas un caractère littéral
dans cet uxnasm; le pourcentage est arrondi; `:` est obsolète avec un
avertissement. uxntal_tests.fs a 49 vérifications (`make -C examples
test-ports`). Mots standard: il tourne aussi sous gforth et lugforth-
mini (la ligne de commande, argv, est gardée par `[defined] terminate`).
Pièges: `r@` dans une boucle `?do` est l'indice de la boucle (le fichier
des symboles garde son identifiant dans une variable); `bounds` et
`scan` n'existent pas dans lugforth. Pas fait: fichier et numéro de
ligne dans les erreurs (uxnasm donne `nom.tal:60`), l'option -v, le .sym
d'une macro.

Comparaison avec Drifblim (l'assembleur officiel écrit en Uxntal,
2026-12-06, source dans /tmp/drifblim): drifblim.rom a été refait depuis
etc/drifblim.rom.txt avec xh.rom et uxncli, puis utilisé sur les mêmes
sources que uxnasm et uxntal.fs. Les octets de code sont les mêmes sur
tout le corpus (boot, devtest, tone, bench, xo-fixed, writhdeck et
writhdeck-cli); drifblim écrit un octet de plus (00) et un .sym un peu
différent (une entrée Top, des noms de lambdas à quatre chiffres), et
d'autres messages. drifblim.tal, drifloon.tal et acid.tal ne passent pas
dans uxnasm du 2025-01-15: ils emploient des macros nommées scope/nom
appelées /nom, ?{ dans le corps d'une macro, un label comme opérande de
| et $, `|/p1`, des modes répétés (INCkkrr) et des noms qui ne doivent
ressembler ni à un nombre, ni à un opcode, ni à un rune. uxntal.fs
accepte maintenant tout cela et refuse ce que refuse tests.sh de
Drifblim (59 cas, tous d'accord; labels et macros partagent les noms).
Résultat: acid.tal donne les mêmes 1005 octets que drifblim et passe (19
vérifications) dans le vrai uxncli et dans uxncli.fs; drifblim.tal donne
les 3190 octets de drifblim.rom; drifblim.rom lancé par uxncli.fs se
reconstruit à l'identique, ce qui vérifie aussi le processeur Uxn et le
périphérique File de ce dossier. Le `:` de Drifblim est refusé, le nôtre
est obsolète avec un avertissement (comme uxnasm). Pas fait: les
messages de Drifblim, drif.tal (l'assembleur graphique, que Drifblim ne
sait pas non plus assembler).

## QARANTA (examples/games/qaranta) - 2026-12-10

Un portage de QARANTA, le jeu de Steve Gardner (explaya,
qarantagame.itch.io/qaranta), dont les règles sont sous CC BY-NC 4.0 :
les portages non commerciaux sont bienvenus avec attribution (crédit
dans les fichiers, le README du dossier, le menu Help et `NOTICE`).
Tout le dossier est lui aussi sous CC BY-NC 4.0, pas sous Apache 2.0. Les
règles viennent de la feuille papier-crayon de l'auteur (un PDF de la
page itch.io) ; ce qu'elle laisse ouvert (l'avant du Triangle, qui
commence, les pièces bloquent une glissade) a été vérifié dans le
JavaScript de son jeu. Aucun code n'en est repris. Détails dans
`examples/games/qaranta/README.md`.

- Fait comme les dames, mais avec l'interface à part dès le début : le
  moteur `qaranta.fs` et le jeu à la souris `qaranta_play.fs` sont en
  Forth standard et ne dessinent rien ; `ui_qaranta.fs` ne fait que
  dessiner et écouter. Une version SDL2 ou terminal est une nouvelle
  interface sur ces deux fichiers (pas encore écrite).
- La recherche : alpha-bêta en approfondissement itératif, historique
  des coupures, fenêtres nulles ; une évaluation par les coups que
  chaque camp peut encore jouer (une pièce bloquée l'est pour de bon).
- Niveaux (2026-12-10) : cinq, une profondeur de 1 à 4 et un bruit sur
  le choix du coup pour le niveau 1, réglés par des matchs aux
  ouvertures tirées au hasard, dans les deux couleurs (README, « The
  levels »). Le niveau 5 met 6 s pour la première réponse dans
  Chromium. Piège rencontré : sans ouvertures au hasard les matchs
  rejouent la même partie, un « 10 sur 10 » était une seule partie ; et
  un mot `pick` dans le moteur cachait le PICK standard pour les tests.
  La recherche exacte en fin de partie ne changeait aucun coup : retirée.
- Testé : `qaranta_tests.fs` (102 vérifications, dans `make -C
  examples test-ports`), lu avec `layers-base` (vérifié avec un `-rot`
  ajouté exprès) ; la fenêtre dans Chromium sans écran (Playwright : un
  clic sur une pièce montre ses points, un coup, la réponse de
  l'ordinateur) ; la fenêtre avec IUP sous Xvfb (elle s'ouvre et
  dessine, 2026-12-10). Pas sur Haiku.
- Piège rencontré à nouveau (PITFALLS) : une locale nommée `i` cachait
  l'indice d'une boucle `do` ; le tri des coups ne faisait rien, sans
  erreur.
- Les pièces absentes d'une position (`clear-board`) ne doivent pas
  bouger : elles n'ont pas d'endurance, sinon le générateur lit hors de
  la grille.
- 2026-12-10 : Two players est un `ui-check-item` (un nouveau mot,
  PORTS_fr.md, section ui dans le navigateur), sa coche suit
  `computer` ; le menu Pieces (touche `p`) ajoute des jetons en noir et
  blanc et des formes nues à l'encre, bordées de l'autre couleur ; sur
  un téléphone le clavier intégré ne monte plus par-dessus la fenêtre.
  Essayé dans Chromium sans écran, bureau et profil Pixel 5.

## Une calculatrice RPN (examples/utils/rpn) - 2026-12-14

Portée de `rpn_minos.fs` (MINOS2, forth-is-fun) comme les jeux : un
moteur en Forth standard (`rpn.fs`) et trois fronts, le terminal
(`rpn_console.fs`), SDL2 (`gfx_rpn.fs`) et les mots `ui`
(`ui_rpn.fs`). Détails dans `examples/utils/rpn/README.md`.

- Les fonctions sont une table remplie par `rpn-op!` (nom, xt, genre) ;
  une nouvelle apparaît dans la liste de la console, dans les pages
  `fn` de la fenêtre SDL2 et dans la liste déroulante de la fenêtre
  `ui`. L'historique garde une ligne par opération (`3 4 + = 7`),
  `hist-max` lignes (200) dans `rpn.fs`.
- Nombres : les flottants de Lugforth sont en simple précision, six
  chiffres sont donc montrés (`fnum$`, formatage maison : pas de
  `represent` ici) ; une opération qui donne un infini ou un NaN est
  annulée, avec « math error ».
- Testé : `rpn_tests.fs` (99 vérifications, dans `make -C examples
  test-ports`), le moteur et la console lus avec `layers-base`.
  `gfx_rpn.fs` (dans `make -C examples smoke`) joué sous Xvfb avec des
  clics xdotool (un calcul, les pages `fn`, l'historique) ; `ui_rpn.fs`
  sous Xvfb avec IUP (boutons, liste de l'historique, liste
  déroulante). Pas essayé : le clavier des deux fenêtres (xdotool ne
  donne pas le focus sans gestionnaire de fenêtres), le web (pas de
  page), gforth pour les tests (boucles `do` hors définition).
- Pièges rencontrés : `>=` et `<=` ne sont pas des mots de Forth 2012,
  `f=` non plus (un NaN se repère par `fabs 3e38 f<`) ; un mot nommé
  `depth` cache le standard (ici `rpn-depth`) ; `[char]` à l'invite
  d'un fichier de test ne fait rien d'utile : `char` ; un `case` dont
  le défaut laisse une valeur se voit à une pile qui grandit.
- `ui-button-focus ( f -- )` (2026-12-14, `lugiup.c`, `lughaiku.cpp`,
  `ports/posix/ui.fs`, `ports/web/ui.fs`) : dans `ui_rpn.fs`, Entrée
  poussait le nombre et appuyait aussi sur le premier bouton qui avait
  le focus (`clear`). Avec `0 ui-button-focus`, les boutons faits
  ensuite ne prennent pas le focus. Essayé avec IUP sous Xvfb (clics,
  puis Entrée une fois : la pile reste) ; les versions Haiku et web sont
  écrites, pas lancées. La liste déroulante des fonctions prend encore
  le focus.
- Focus et Entrée dans `ui_rpn.fs` (2026-12-14) : `ui-button-focus`
  couvre aussi les listes déroulantes (IUP, Haiku), la liste des
  fonctions prenait le focus et Entrée l'ouvrait. Entrée et l'espace ne
  sont lus que par `ui-onkey` (`rpn-return` : envoie ce qui est tapé,
  sinon duplique le dessus, comme une HP 48) ; aucun widget ne prend le
  focus. Essayé sous Xvfb avec IUP : 3, Entrée, Entrée, 4, Entrée donne
  3 3 4.

- QARANTA en SDL2 (2026-12-15, `gfx_qaranta.fs`) : le même moteur et le
  même jeu au pointeur que `ui_qaranta.fs`, cases de 28 pixels, jetons
  blancs en rouge et noirs en bleu, les points des coups restants sous
  chaque pièce, un vide dessiné en trou sombre, le dernier coup encadré
  d'ambre, un panneau et les sons de `gfx`. Touches n, u, f, t, 1 à 5,
  Échap. Pas de version console (le plateau s'y joue mal) ; ni les
  thèmes, pièces et chiffres de la fenêtre `ui`. Dans `make -C examples
  smoke` ; joué sous Xvfb avec des clics xdotool (un coup, la réponse de
  l'ordinateur, des vides). La pièce choisie est un numéro de pièce et
  non une case (la première version éclairait toutes les cases vides :
  `-1 = -1`).

- QARANTA en 3D (2026-12-19, `gl_qaranta.fs`) : le même moteur et le
  même jeu au pointeur, dessinés avec les mots `opengl` et les matrices
  de `gl_scene.fs`. Le maillage est refait quand la position change (à
  chaque image au début : bien trop lent dans le navigateur pour les
  échecs ; tourner le plateau ne change que les matrices) (environ 6400
  sommets : un bloc par case, une case effondrée est un bloc bas qui
  fait une marche, un cylindre et un symbole par pièce - barres pour +
  et x, un anneau, un prisme qui pointe vers l'avant - un cube par coup
  restant, un disque vert par destination) ; le texte est fait des
  carrés de `tiny_font.fs` à plat sur l'écran, comme `gl_cloth.fs`. Un
  clic : le centre de chaque case est projeté avec `mvp` et la plus
  proche à moins de 50 pixels est prise ; un glissement de plus de 8
  pixels tourne le plateau à la place. Pièges rencontrés : une `value`
  nommée `moved` cachait le `moved` différé de `qaranta_play.fs` (la
  couche de jeu gardait l'ancien, jamais réglé : -1 levé après le
  premier coup) ; un `swap` en trop après un `s>f` lisait la pile de
  données en dessous (le premier appel donnait un x absurde, les
  suivants étaient justes, et un maillage avec un sommet faux ne
  dessinait rien) ; un `{: j :}` dans une boucle `do`. Essayé sous Xvfb
  (llvmpipe) : le plateau, les points d'une pièce, un coup qui laisse
  un vide, la réponse de l'ordinateur ; la page `gl_qaranta.html` dans
  Chromium sans interface (le plateau ; aucun clic essayé). Pas sur une
  vraie carte graphique.
- Les échecs en 3D (2026-12-19, `gl_chess.fs`) : la même mécanique (le
  maillage refait quand la position change, un clic trouvé en projetant les cases),
  tous les mots en `ch3-` après le piège de `moved`. Une pièce est un
  profil de rayon et de hauteur tourné au tour (16 tranches, quadrilatères
  plats, 5 à 14 anneaux : pion, tour avec un anneau et quatre dents, fou,
  dame, roi avec une croix) ; le cavalier est fait de blocs sur un pied
  rond. Le maillage tient 60000 sommets (le départ en demande environ
  30000) : avec 20000 le camp noir était coupé sans aucune erreur, la
  garde de `tri-out` revient simplement. Roi en échec : sa case en rouge ;
  destinations : des anneaux verts, visibles aussi sur une pièce à
  prendre. Essayé sous Xvfb (e2e4, la réponse b8c6) et dans Chromium sans
  interface (`gl_chess.html`, le plateau seulement). Pas de nouveau test :
  le moteur et la couche de jeu sont ceux de `chess_tests.fs`.

- Pavé RPN (2026-12-15) : les touches sont dans `rpn_pad.fs`, partagé
  par `gfx_rpn.fs` et `ui_rpn.fs`, qui dessine maintenant le même pavé
  sur un canvas (touches alignées, aucun widget ne prend le focus, plus
  besoin de `ui-button-focus` ici). ENTER, NEG, SWP, `<-` sur la
  première ligne ; C et DRP sont sous SWP et `<-` dans les pages de FN,
  qui ne listent que les fonctions sans touche sur le pavé principal.
  Le `*` de la police 3x5 a perdu son pixel de trop. QARANTA SDL2 : le
  Triangle était dessiné avec `r@` dans une boucle `do` (l'indice, pas
  mon drapeau) : les deux camps pointaient en haut, avec une barre sur
  la première ligne ; le noir pointe maintenant en bas. `rpn_tests.fs` :
  147 vérifications. Pièges : deux fichiers qui font `include rpn.fs`
  sous les tests définissent le moteur deux fois, les mots du premier
  gardent les premières variables ; un mot nommé `press` est caché par
  une des couches complètes.

- Pavé RPN, plus tard le même jour : `ui_rpn.fs` revient à de vrais
  boutons (le problème de focus est réglé par `ui-button-focus`) :
  chaque touche est un `ui-picture-button` dont la face (84x32, la
  couleur de la touche, la police 3x5 de `rpn_font.fs` partagée avec
  gfx) est dessinée au départ ; les pages (principale, pages de FN) sont
  des rangées de boutons montrées ou cachées par `ui-visible!`.
  L'historique est un panneau replié au départ (HIST, jaune, à la place
  de SWP dans les pages de FN ; `h`) : gfx refait sa fenêtre à 196 ou
  340 de large, ui montre ou cache la liste, et `lug_visible` de
  `lugiup.c` laisse maintenant la fenêtre s'agrandir (avant, elle gardait
  sa taille). ENTER est orange. INV est sur le pavé principal, les
  pages de FN ont 16 touches. Web et Haiku non testés.

- Pavé RPN, même jour, troisième passe : `ui_rpn.fs` utilise des
  `ui-button` ordinaires dans la police du système (un bouton image ne
  pouvait pas), tous larges de 78 pixels par le nouveau
  `ui-button-width` ; la pile est alignée à droite par le nouveau
  `ui-right!` ; `ui-picture-button` obéit maintenant à
  `ui-button-focus` (il ne le faisait pas : Tab déplaçait le focus sur
  les touches). Coût : les couleurs d'ENTER (orange) et de HIST (jaune)
  ont disparu dans la fenêtre ui : un bouton natif n'a pas de mot de
  couleur. Mots nouveaux dans IUP, posix, web et Haiku (Haiku et web non
  testés).

## La liste des jeux (examples/games/ui_games.fs) - 2026-12-24

Une fenêtre avec un bouton par jeu fait avec les mots `ui` (échecs,
dames, Reversi, QARANTA, Hexxataxx, Halebarde, Pig); dans Termux, la
commande `lugforth-games`. Les fichiers des jeux sont inclus tels quels,
dans l'action du bouton: leur fenêtre s'ouvre à côté de la liste, leur
`ui-run` revient aussitôt, et leur `bye` ne fait rien.

- Un jeu à la fois: ils partagent un seul Forth, et `ui_prefs.fs` ne
  garde le nom que d'un programme (deux jeux mêleraient leurs réglages).
- Un jeu prend 100 à 600 Ko sur les 10 Mo: le suivant prend la place du
  dernier (`games-forget`), dont la fenêtre, les actions et les minuteurs
  ont disparu. Cela tient tant que les jeux ne définissent des mots que
  dans `forth`.
- `ui_halebarde.fs` change de langue en refaisant sa fenêtre après son
  `ui-run`: depuis la liste, celui-ci était déjà revenu; il la refait
  donc tout de suite (`again-here`).
- Un jeu de plus: une ligne `game:`, un mot, un bouton, `#g` et `g-games`
  dans les tests, et la boucle de `ports/termux/install.sh`.
- Testé: `ui_games_tests.fs` ouvre et ferme chaque jeu deux fois, avec
  IUP (`make -C ports/iup test`) et le faux plugin de Termux
  (`make -C ports/termux test`), et à la main sur un téléphone. Pas
  essayé: Windows, Haiku, le web.

## Halebarde et Gonfanon (examples/games/halebarde) - 2026-12-16

Le jeu de plateau d'Éric Forgeot, récrit de zéro d'après le
pyhalebarde en Python : règles et ordinateur dans `halebarde.fs` (Forth
standard, l'état dans un bloc de 160 octets qu'on copie pour chercher et
pour reprendre un coup), `halebarde_play.fs`, `ui_halebarde.fs` (textes
en français ou en anglais). Les règles telles que jouées, les choix faits là où les
sources divergeaient, les niveaux et l'outil de parties entre
ordinateurs : son `README.md`.

- La recherche porte sur des tours (paires d'actions), pas sur des
  actions comme l'IA en Python, qui ne voyait jamais la réponse.
- Testé : `halebarde_tests.fs` (94 contrôles, dans
  `make -C examples test-ports`), la fenêtre sous Xvfb avec des clics
  xdotool (IUP, Linux). Sur le site : `terminal.html?run=ui_halebarde.fs`.
  Pas essayé : Windows, Haiku.
- `gfx_halebarde.fs` : le même jeu avec SDL2. Il définit les mots `ui`
  dont `ui_halebarde.fs` et `board_themes.fs` se servent (barre de menus,
  boutons, textes, zone de dessin, remplissage de polygones, police de 3
  sur 5) puis charge ce fichier : changer la fenêtre change les deux.
  Piège rencontré : un `?do` qui part au-delà de sa limite écrasait la
  mémoire. Essayé sous Xvfb (Linux).
- Depuis, le même jour : un corps entier (règle 2) par défaut ; toute
  pièce appuie une attaque sur un guetteur ; ouvertures au hasard (2
  guetteurs au plus) ; guetteurs menacés vus ; menu Affichage (symboles
  du premier plateau, plateau complet avec les camps) ; ordinateur contre
  ordinateur. La règle 2 donne alors : 44 à 54 au niveau 2, 15 à 23 au
  niveau 3 (Blancs contre Noirs), voir le README.
- Quatre règles de tour (menu Variantes, `turn-rule`) : celle d'origine
  (tous les pions de deux corps) a donné 40 victoires sur 40 aux Blancs
  au niveau 3 ; un corps entier donne des parties courtes, équilibrées au
  niveau 3 (20 à 18) mais pas au niveau 2 (75 à 24). Tableau dans le README.
  Les tours de plus de 2 actions se cherchent en faisceau (`beam`) ; sur
  la règle 0 il a donné les mêmes résultats qu'essayer toutes les paires
  (100 parties chacun).
- 2026-12-18 : une traduction anglaise, par défaut, le français se
  choisit au bas du menu Affichage (préférence `lang`). `ui` ne sait pas
  renommer un élément de menu : un changement refait la fenêtre.
  L'action appelle `ui-quit`, et `again`, après `ui-run`, la reconstruit
  dans l'autre langue (`rebuild`) ; la partie continue où elle en était.
  `gfx_halebarde.fs` règle le mot différé `relabel` pour refaire ses
  menus dans la même fenêtre SDL. Testé : IUP sous Xvfb avec xdotool
  (clics de menu, un coup gardé, l'ordinateur qui joue ensuite,
  Quitter), SDL sous Xvfb (les règles en anglais tiennent dans le
  cadre), la page web dans Chromium sans écran. Pas essayé : Haiku,
  Windows.

## L'illusion du carrousel (examples/graphics/spin_illusion/gl_carousel.fs) - 2026-12-16

Un carrousel qui semble tourner dans un sens ou dans l'autre, d'après
une vidéo (« Reverse the spin », FlipSight ; vue seulement par ses
images fixes). Les mots `opengl` le dessinent à plat : les positions
sont calculées par le processeur (projection orthographique, vue de 18
degrés au-dessus), envoyées comme des sommets 2D à un petit shader, sans
test de profondeur ni lumière, avec des traits blancs par-dessus tout.
Le moucheté est fait de vrais points du plancher, du toit et des boules
(tampon fixe, `GL_POINTS`, tournés par un second shader) : il tourne
avec eux. Rien ne dit ce qui est devant : l'oeil
choisit. Touches : espace inverse, gauche/droite poussent la rotation de ce côté
(vitesse signée, qui passe dans l'autre sens), haut/bas
l'inclinaison (de 36 degrés au-dessus à 36 au-dessous, en passant à
plat), `p` montre la profondeur (le fond plus petit et plus
sombre, dessiné en premier). Essayé sous Xvfb (Mesa llvmpipe) :
captures, `gl-error` 0 ; les touches, une vraie carte graphique et le
web non essayés (pas de page web).

### La flèche (examples/graphics/spin_illusion/gl_arrow.fs) - 2026-12-19

La même illusion avec une flèche en 3D, d'après une vidéo du mainteneur
(un short YouTube; la page n'a pas pu être lue d'ici, seule une image
fixe a été donnée: un contour cyan lumineux avec un pointillé). Une
flèche plate de 7 coins, épaisse, tournée autour de la verticale et
dessinée à plat comme le carrousel (orthographique, sans lumière, sans
test de profondeur): les 21 arêtes en trois largeurs (sombre, moyenne,
vive) pour l'éclat, 16000 points de pointillé (de vrais points de la
flèche, tournés par le shader) près des arêtes, ramenés un peu vers
l'intérieur. Mêmes touches que le carrousel sauf `p`. Vue sous Xvfb
(Mesa): captures sous plusieurs angles; le basculement pour un oeil,
un vrai GPU et la version web pas essayés. La vidéo elle-même n'a pas
été vue: c'est une supposition d'après l'image.

### Le bol (examples/graphics/spin_illusion/gl_bowl.fs) - 2026-12-20

D'après une image fixe du mainteneur : une boule bleue granuleuse
coupée par une couronne de pointes, un fin trait jaune le long de la
coupe. Les trois illusions de rotation (carrousel, flèche, bol) sont
maintenant dans `examples/graphics/spin_illusion/`. 140000 points tirés
uniformément sur la boule unité, gardés s'ils sont sous le bord
`y = low + (high - low) * (1 - |sin(2.5 a)|)` (5 pointes, pointues en
haut, rondes dans les creux ; `a` l'angle autour de la verticale) ; la
teinte de chaque point (du bleu sombre au clair) vient d'un hachage de
sa place dans le vertex shader. Le bord est une ligne brisée de 160
segments, en trois largeurs de jaune. Mêmes touches que la flèche. Vu
sous Xvfb (Mesa) : captures, aucune erreur. Un vrai GPU, la façon dont
elle bascule pour un œil et la version web ne sont pas essayés. Piège :
un commentaire `( )` qui contient une `)` se termine trop tôt (la
formule du bord) : le chargement échouait par un dépassement de pile.

## Le plateau « wobbly » des échecs et des dames - 2026-12-16

D'après une image fournie par le mainteneur : des cases droites, une
croix à chaque coin, noire ou blanche, la couleur donnée par la
diagonale `(i - j)` modulo 8 (lue dans les pixels de l'image, puis
inversée car notre case en haut à gauche est claire). `board-wobble`
dans `games/board_themes.fs` (plateau 7, `wobbly-board`, non compté dans
`board-themes` : les dames, QARANTA et Halebarde ne tombent pas dessus)
pour `ui_chess.fs` ; `gfx_chess.fs` a ses quelques lignes à lui et la
touche `w`. Les croix sont dessinées après les cases et avant les
pièces. Seulement 7 x 7 coins, et des pièces sur le plateau :
l'ondulation est plus faible que sur l'image de 13 x 13. Les dames
l'ont aussi (`ui_draughts.fs`, `gfx_draughts.fs`, `w`) : 9 x 9 coins. Vu sous Xvfb ;
la page web non essayée.

## Un gestionnaire de fichiers à deux panneaux (examples/utils/ui_filer.fs) - 2026-12-17

Midnight Commander dans une fenêtre `ui`, avec les boutons de xfe :
deux listes, chacune sous son dossier ; la dernière cliquée est le
panneau actif (un `>` devant son chemin), et Copier et Déplacer envoient
la ligne choisie vers le dossier de l'autre. Les dossiers sont
`[entre crochets]` et viennent d'abord, triés sans tenir compte de la
casse ; `[..]` remonte. Boutons : Open (Entrée), Up (Retour arrière),
Copy, Move, Delete (il demande ; un dossier part avec tout son contenu),
et une case pour le nom de New folder et de Rename, ou le chemin de Go.
Un nom déjà là est demandé avant d'être remplacé ; un dossier ne peut
pas aller dans lui-même. Une seule ligne est choisie à la fois.

- `filer_ops.fs` fait le travail sans fenêtre (`fo-copy`, `fo-move`,
  `fo-delete`, `fo-mkdir` : les dossiers descendent de 14 niveaux, un
  lien est retiré et jamais ce qu'il désigne). `filer_ops_tests.fs` (32
  contrôles, dans `make -C examples test-ports`) travaille dans un
  dossier de `/tmp/claude`.
- L'icône Files du bureau l'ouvre maintenant (l'ancienne fenêtre à une
  liste a disparu). Ses mots sont dans le vocabulaire `filer-ui`, et il
  n'est inclus qu'une fois, même si la fenêtre s'ouvre souvent.
- Pièges rencontrés : `fo-join` répond dans un seul tampon, il faut donc
  copier deux chemins ; `r@` dans une boucle `do` est l'indice de la
  boucle, pas le fichier gardé avant.
- Les listes montrent 5 lignes tant que la fenêtre n'est pas agrandie (la
  bibliothèque n'a pas de hauteur pour une liste : le bouton d'agrandir
  du bureau le fait). Essayé sous Xvfb avec IUP : copie, déplacement et
  suppression de fichiers et de dossiers, nouveau dossier, renommer,
  Entrée, Retour arrière, dans le bureau aussi (`ui_desktop_tests.fs`).
  Pas essayé : Haiku, Windows, le navigateur (il n'a pas de dossiers : le
  bureau y garde son message).

## Un tissu sur une boule et d'autres formes (examples/graphics/cloth.fs) - 2026-12-19

D'après un message du groupe Forth2020 : un tissu de masses et de
ressorts qui tombe sur une boule, fait en pforth (lent en Forth pur,
plus rapide avec NumPy), lui-même d'après l'exemple
`mass_spring_3d_ggui.py` de [Taichi](https://github.com/taichi-
dev/taichi) (Apache 2.0 ; rien de copié, le même modèle réécrit).
`cloth.fs` calcule, sans rien dessiner : n x n masses de 1 kg sur un
carré de 1 m, chacune liée à ses 12 plus proches voisines (4 à côté, 4
en diagonale, 4 à deux pas), un ressort tirant selon son allongement
(`young` 1000) et freinant le long de lui-même, la pesanteur, un
frottement de l'air, la boule (rayon 0,3 : la vitesse vers son centre
est retirée, le reste frotte) et un sol. Euler semi-implicite ; le pas
raccourcit avec le maillage (0,25 sur la racine de 4 k) pour rester
stable, et `cloth-frame` calcule toujours 1/60 s. Chaque ressort est
calculé une fois et pousse ses deux masses. Pas de collision du tissu
avec lui-même.

`gfx_cloth.fs` le dessine en lignes (SDL2 et la page `gfx_cloth.html`) :
sa propre perspective, les lignes derrière la boule dessinées avant
elle. Le texte vient de `tiny_font.fs` (carrés de 3 x 5, le web n'ayant
pas `gfx-font`). `gl_cloth.fs` le dessine en 3D (`opengl`, page
`gl_cloth.html`) : les triangles refaits à chaque image (un tampon neuf,
dessiné puis supprimé), la normale de chaque masse tirée de ses
voisines, la lumière sur les deux faces, le damier de Taichi ; légende
et boutons sont les carrés de `tiny_font.fs` changés en triangles
(`tiny-box` est différé). Les deux partagent `cloth_controls.fs` : ils
commencent à 6 x 6 et prennent la taille suivante à chaque chute (5 s) ;
+ et - ou les boutons choisissent à la main.

Deux façons de calculer un pas, qui donnent le même tissu
(`cloth_tests.fs` les compare) : un ressort à la fois en Forth (`cloth-
step-forth`), ou des tableaux entiers d'un coup avec les mots en C
`vgather v- v* vsqrt vscatter+...` (`cloth-step-arrays`, voir
PERFORMANCE_fr.md). Les contacts avec la boule et le sol deviennent des
masques de 0 et de 1 faits par `vscale` et `vclamp`. Les tableaux
servent quand le système a ces mots (pas le noyau Rust) ; le bouton
`c`/`fth` ou la touche `f` change. Jusqu'à 100 x 100 masses en natif
(tailles 6 10 14 20 26 32 40 50 64 80 100), 40 x 40 sur le web (cellules
de 32 bits, 4 Mo de mémoire). La légende montre le temps du tissu et
celui de l'image entière ; le maillage grandit tant qu'une image entière
prend moins de 45 ms. Temps d'une image de tissu, ce PC : 20 x 20 18 ms
en Forth, 1 ms avec les tableaux ; 40 x 40 100 ms et 9 ms ; 100 x 100 68
ms (59002 ressorts, 42 pas), l'image entière environ 110 ms (le dessin
en Forth). Web, Chromium sans écran, 40 x 40 : 550 à 650 ms en Forth, 30
à 43 ms avec les tableaux. Taichi fait 128 x 128 sur une carte
graphique. Essayé : `cloth_tests.fs` (20 vérifications), les deux
programmes sous Xvfb (les touches, des clics sur les boutons, 100 x 100,
le passage en Forth), les deux pages dans Chromium sans écran (40 x 40,
le passage). Pas essayé : un téléphone, une vraie carte graphique.

Cinq formes (2026-12-19) : la boule, un cube, un cône et une pyramide
posés sur le sol, une trémie (un entonnoir à quatre faces, ouvert en
bas : le tissu tombe dedans et pend par le trou). Chacune est dite par
sa distance (`shape-dist` : `sh-d` combien en dehors, moins 1 cm, et le
sens de la sortie) : une face plate est un plan, un solide à faces
plates le plus grand de ses plans (un masque fait par `vscale vclamp`
garde le plus grand, plan par plan), le cône un plan et son côté rond,
la trémie les parois autour de sa pyramide intérieure (`shell` : la
valeur absolue avec le signe d'un masque) et deux couvercles. Les mêmes
mots de forme calculent une masse en Forth ou toutes sur des tableaux :
six mots différés (`plane0 plane cone-side ball-dist shell margin`)
prennent une façon ou l'autre. Une masse en contact est remise à la
surface (la boule ne l'était pas avant : seulement sa vitesse), perd sa
vitesse vers l'intérieur et frotte, dans une bande de 2 mm (sinon la
remise perdait aussitôt le contact, et le frottement). Seules les masses
touchent : sur un maillage grossier les ressorts traversent une arête
(6 x 6 sur le cube), plus à partir de 20 x 20. Les dessins prennent les
triangles de `shape-triangles` (`cloth_controls.fs`, `triangle`
différé) : `gl_cloth.fs` les met sur la carte quand la forme change,
`gfx_cloth.fs` les remplit ligne par ligne (`hline`), les plus loin
d'abord, sans le dos des formes fermées, éclairés comme le fait le
shader. Touche `s`, bouton `shp` ; en mode automatique la forme suivante
à chaque chute. Une image de 100 x 100 sur les tableaux : 66 ms sur la
boule, 71 le cône, 79 la pyramide, 82 le cube ou la trémie (un plan
fait environ 20 passages sur les tableaux). Essayé : `cloth_tests.fs` (45 vérifications : des points
dans et hors de chaque forme, les deux façons d'accord sur chacune, des
chutes de 5 s), les deux programmes sous Xvfb sur chaque forme (6 x 6 et
32 x 32), les deux pages dans Chromium sans écran (26 x 26, sans
erreur).

La forme se déplace sur le sol avec les flèches (1 cm par image, en
s'éloignant de l'œil ou vers sa droite, à moins de 0,9 m du milieu ; un
glissé de la souris tourne maintenant la vue, à 360° dans tous les sens,
par-dessus et par-dessous ; les flèches la tournaient avant, et
l'inclinaison était bornée ; vue à l'envers, haut s'éloigne toujours
vers le haut de l'écran). Cela coûte deux passages par pas (`rx rz` : les places
depuis le centre de la forme, que les mots de forme lisent au lieu de
`xs zs` ; en Forth `shape-at` l'enlève) ; `gl_cloth.fs` dessine la forme
avec une matrice déplacée de sa place, sans refaire le maillage,
`gfx_cloth.fs` y met ses coins (`at-x at-z`). Le tissu est poussé par la
surface seulement, il ne prend pas la vitesse de la forme : un
mouvement rapide traverse un maillage grossier. Essayé :
`cloth_tests.fs` (49 vérifications : les deux façons d'accord avec le
cube déplacé, le cube à 0,9 m laisse tomber le tissu, le bord du sol),
les deux programmes sous Xvfb (un cube poussé aux flèches), les
directions vérifiées avec `seen` dans `gfx_cloth.fs` sous trois angles.

## Conteneurs de projet : name.lug comme un dossier (2026-12-19, prototype)

Un `.lug` est un zip (entrées stockées ou compressées, dossiers permis)
et ses fichiers forment un dossier qui porte son nom :
`/chemin/projet.lug/src/jeu.fs` est l'entrée `src/jeu.fs` de
`/chemin/projet.lug`. Tous les mots de fichiers prennent un tel chemin
comme un autre : `open-file`, `create-file`, `read-file`, `write-file`,
`write-line`, `read-line`, `close-file`, `flush-file`, `file-size`,
`file-position`, `reposition-file`, `resize-file`, `delete-file`,
`rename-file` (aussi depuis ou vers le disque), `file-status`, et pour
les dossiers `open-dir`, `read-dir`, `close-dir` (`ls projet.lug/src`
marche, et le test de dossier du gestionnaire de fichiers aussi). Aucune
commande zip n'est nécessaire : le conteneur est créé par la première
écriture (`create-file` sur un chemin dedans). `include`, `needs` et les
éditeurs marchent donc dedans sans changement, et `lugforth projet.lug`
exécute son `main.fs` ; un `include y.fs` relatif à l'intérieur va à
`projet.lug/y.fs`, puisque le fichier qui inclut est
`projet.lug/main.fs`.

Comment c'est fait : `common/vfs.fs` (chargé par les deux démarrages
POSIX entre `fileops.fs` et `filetools.fs`, pour que tout le code qui
suit appelle les nouveaux mots) redéfinit les mots de fichiers. Un
chemin qui contient `.lug/` va à un enregistrement en mémoire : toute
l'entrée est lue dans un tampon à l'ouverture, et un fichier écrit
retourne dans le zip à `close-file` ou `flush-file`. Le zip est lu et
écrit par trois mots différés que `ports/posix/lib_path.fs` fixe :
`lug-get` (le lecteur de `lib-needs` : stocké ou décompressé),
`lug-put` et `lug-del`. Une écriture refait tout le fichier, en
mémoire puis sur le disque : ce qui précédait le zip, les entrées
gardées, la nouvelle (stockée, CRC-32 calculé ici), le répertoire, la
fin. Aucun espace mort ne reste : une première version ajoutait
seulement la nouvelle entrée et sortait l'ancienne du répertoire, et un
lecteur qui parcourt les en-têtes locaux l'un après l'autre (un
gestionnaire de fichiers) montrait un fichier deux fois, avec deux
tailles. Le prix est un passage sur tout le conteneur à chaque
fermeture d'un fichier écrit, sans souci pour des sources. `unzip -t`
accepte le résultat ; les entrées écrites avec un descripteur de données
(un zip fait sur un tube) ne sont pas gérées par la copie. Les dossiers sont implicites, comme dans un zip :
un dossier existe tant qu'une entrée est dedans. `open-dir` sur
`name.lug` ou `name.lug/dossier` liste les entrées d'un niveau, avec `.`
et `..`.

`cd name.lug` entre dans le conteneur : `cd`, `pwd` et `mkdir`
(`common/vfs.fs`) tiennent un dossier courant à eux (`vfs-cwd`), et tout
mot de fichier complète un chemin relatif avec lui avant de s'en servir,
donc `ls`, `include x.fs`, `ed lib/x.fs` et `create-file` marchent
depuis là ; `cd ..` à la racine du conteneur ressort vers le dossier qui
le contient (le `chdir` du système). Le vrai dossier courant ne change
pas tant qu'on est dedans. `mkdir` écrit une entrée de dossier (`dir/`,
comme `zip`), donc un dossier vide reste. La complétion par Tab
(`lineedit.fs`) liste un conteneur comme un dossier (`le-virtual`) et
termine un nom en `.lug` par `/`, aussi après `cd`. Pas fait : `rmdir`
dans un conteneur (effacer l'entrée `dir/` avec `delete-file`).

Test : `ports/posix/lug_tests.fs` (dans `ninja posix`) : un conteneur
fait avec les seuls mots de fichiers, lancé par une copie de lugforth,
des entrées réécrites (et chaque entrée une seule fois dans le fichier), `rename-file` dedans et vers le disque, un
fichier qui grandit jusqu'à 4000 octets, la liste des dossiers, et
`unzip -t` sur le résultat. Pièges rencontrés : un mot compilé avant le
nouveau `open-file` garde l'ancien (la boucle de copie de `rename-file`
a d'abord tourné sur les mots du système et n'échouait que dans un
conteneur), donc il vient après ; `r@` dans une boucle `do` est
l'indice, pas le descripteur ; `/main.fs` fait 8 caractères, pas 9 ;
`readdir` et `closedir` sont dans le vocabulaire `posix`, que les
appelants bruts (`lineedit.fs`, la console SDL2) utilisent : sur un
dossier de conteneur `readdir` ne donne aucune entrée plutôt qu'un
mauvais descripteur, donc la complétion par Tab ne liste pas encore un
conteneur. Pas fait : `mkdir` d'un
dossier vide, un lecteur pour le web (son `included` est le sien),
Windows et macOS (non essayés ici), une seconde ouverture d'un fichier
en cours d'écriture (chaque ouverture a son tampon, la dernière
fermeture gagne), `ed` et `writhdeck` non essayés dans un conteneur
(ils n'emploient que les mots ci-dessus).

### Pas de bannière après un script (2026-12-19)

La bannière (version, logo, aide) est affichée par `ok`/`raw-ok` une
fois le programme de la ligne de commande exécuté : un script ne peut
donc pas l'éviter en affichant seulement. Le mot `banner-off`
(`common/io.fs`, dans la couche `lugforth`) met un drapeau que `raw-ok`
et le `ok` POSIX lisent. Le programme peut le dire, ou la ligne de
commande avec `lugforth -e banner-off ...` (les lignes `-e` passent
avant la bannière) ; `lugforth --no-banner fichier`, `-q` et
`LUGFORTH_NO_BANNER=1` l'appellent d'abord (`autoexec` dans
`ports/posix/autoboot.fs`, l'option elle-même dans `main.c`). L'invite
reste. POSIX seulement : les autres ports ont leur propre `ok`.

## Le manuel construit à partir de chapitres (2026-12-20)

Le manuel n'est plus un seul fichier écrit à la main. `docs/CHAPTERS`
liste les chapitres dans l'ordre du manuel final, chacun un fichier
`docs/en/NN_NAME.md` (en français : `docs/fr/NN_NAME_fr.md`) :
01_INTRO, 02_QUICKSTART, 03_LEARN, 04_WORK, 05_REFERENCE (l'ancien
`MANUAL.md`, coupé à ses quatre titres de premier niveau), puis
06_CORE, 07_GFX, 08_GFX-web, 09_GFX-words, 10_UI, 11_GL, 12_WORDS
(produit par `tools/words_reference.py`, qui écrit maintenant aussi
`12_WORDS_fr.md`, là où `make_pdf.sh` et `make_pages.py` faisaient
chacun le cadre français au vol) et 13_INTERNALS. `docs/en/MANUAL.md` et
`docs/fr/MANUAL_fr.md` sont **générés** à partir d'eux, en entier, par
`tools/make_manual.fs` (`lugforth -e include tools/make_manual.fs -e
make-manuals bye` ; les mêmes octets sortent sous `lugforth-mini` et
`gforth`), avec en tête une note disant que le fichier est généré. Ce
sont eux que les disques (Raspberry Pi, EFI, DOS) et les paquets
emportent, pour qu'une release ait le manuel complet en un seul fichier
Markdown ; le PDF est construit à partir des mêmes chapitres. `ninja
posix` lance `posix_manual_test`, qui les refait tous les deux et
échoue quand un fichier commité diffère : modifier un chapitre, lancer
l'outil, commiter les deux. Le PDF contient maintenant aussi `07_GFX` et
`08_GFX-web` (il les laissait de côté) : 116 pages au lieu d'environ 105
en anglais.
Pièges rencontrés : une chaîne de `s\"` est coupée à 255 caractères (l'en-tête
disparaissait sans erreur : il est écrit en petits morceaux) ; un
chapitre absent (`12_WORDS_fr.md` pas encore fait) arrêtait l'outil
sans bruit sous `-e`, jusqu'à ce qu'il dise quel fichier il ne peut lire.

## Émulateur YM2149 (examples/music/ym2149) - 2026-12-21

La soeur de celui du YM2612, demandée par le mainteneur: `ym2149.fs`, le
Yamaha YM2149 (Atari ST) et le General Instrument AY-3-8910 (ZX 128, MSX,
CPC) en Forth simple (lugforth, lugforth-mini et gforth, même résultat):
trois tons, le bruit (registre de 17 bits), le mélangeur, l'enveloppe et
ses seize formes (32 pas pour le YM2149, 16 pour l'AY), les niveaux, une
interface `ay-` par registres (`ay!`) et par `ay-note!`, `ay-vol!`,
`ay-mixer!`, `ay-envelope!`. Écrit d'après les descriptions publiques de
la puce, pas d'après le code d'un autre émulateur; la table des niveaux
vient d'une formule (pas de 1,5 dB), donnée dans l'en-tête.
- Tests: `ym2149_tests.fs` et `vgm_ay_tests.fs`, dans `make -C examples
  test-ports`. `ym2149_wav.fs` écrit `ym2149_demo.wav` (7,7 s): la basse
  et l'arpège ont été vérifiés au spectre (110 et 220 Hz). `vgm_ay.fs`
  joue les commandes AY8910 d'un fichier VGM dans un WAV.
- NON vérifié: le son face à une vraie puce ou à un émulateur de
  référence, la qualité à l'oreille, un vrai fichier VGM (seulement celui
  du test), le rythme du bruit (pris comme un décalage du registre tous
  les 16 périodes d'horloge), les niveaux de l'AY-3-8910 (pas de 3 dB par
  formule), le web.
- Z80 et fichiers `.ay` (`z80.fs`, `ayf.fs`, 2026-12-22): un Z80 en
  Forth simple (environ 500 lignes, cycles comptés) et un
  lecteur de fichiers ZXAYEMUL (ports FFFD et BFFD du Spectrum 128; les
  ports PPI F4xx et F6xx de l'Amstrad sont écrits mais NON vérifiés). Le
  contrôle qui compte: les écritures AY de trois morceaux Vortex Tracker
  (etendard, joy in sadness, ghost in the clearing) sont égales, image
  par image, aux registres des fichiers YM faits des mêmes morceaux: 0
  différence sur 3120, 8320 et 5920 images. `z80_tests.fs` (45 tests) a été
  complété par une comparaison ponctuelle avec ZEsarUX 8.1 (ZRCP, une
  instruction aléatoire par opcode, 2767 vecteurs: registres, drapeaux,
  une fenêtre mémoire et cycles): elle a trouvé les drapeaux faux de
  BIT n,r, corrigés. Les écarts restants sont compris: lectures de la
  ROM, mémoire contendue, X/Y de BIT et LDI (ZEsarUX diffère), DD EB.
  Pas de zexdoc ici. Le beeper (OUT $FE, bit 4) est joué: ses changements sont
  datés en cycles, un fichier dont INIT ne rend jamais la main tourne tel
  quel, 69888 cycles par image (3,5 MHz), et le test vérifie une boucle de
  2649 cycles = 1321 Hz. La contention mémoire du Spectrum n'est pas
  modélisée. Pas fait: les fichiers Amstrad
  (celui du disque, View_To_A_Kill.ay, a un en-tête que ce lecteur lit
  mal). Pièges: un commentaire `( ... )` qui contient `(HL)` s'arrête
  au premier `)` et la suite s'exécute comme du code; `ym2149.fs` inclus
  deux fois (par ymf.fs et ayf.fs) fait une seconde puce et le premier
  lecteur écrit dans l'ancienne: les include testent `[undefined]`.
- Format YM affiché (2026-12-22): `ymf-info` et la boîte Info donnent
  YM2! à YM6!. Pour YM5/YM6 ils disent que le support est incomplet et
  devinent si le morceau utilise des effets (bits que les morceaux
  simples laissent à 0 dans les registres 1 3 6 8 9 10 14 15: une
  estimation, vérifiée sur quelques fichiers; tigre.ym et silkworm.ym
  sont signalés, aha.ym non). Les `.ay` (ZX Spectrum, ZXAYEMUL) ne sont
  pas lus: chaque fichier est un programme Z80, il faut donc un
  émulateur Z80, que le dépôt n'a pas.
- `ui_ayplayer.fs` (2026-12-22): le lecteur de fichiers YM et AY dans
  une seule fenêtre `ui`, renommé depuis ui_ymplayer.fs (un bouton Next
  pour les morceaux d'un .ay; (menu Info: fiche du morceau et À propos;
  sélecteur de fichier, Lecture/Pause, Stop, barre de progression).
  Essayé sous Xvfb avec la bibliothèque IUP et le pilote audio factice:
  chargement, compteur, pause; la boîte du sélecteur n'a pas été
  pilotée, seulement le mot qui reçoit son résultat. Pièges: un mot
  nommé `play` ou `stop` est celui de la bibliothèque; un fichier donné
  en premier (`lugforth ymf.fs -e ...`) n'exécute pas les `-e` suivants,
  utiliser `lugforth -e "include ymf.fs" -e ...`.
- SID et 6502 (`examples/music/sid`, 2026-12-22): `mos6502.fs` (un 6502
  avec les opcodes documentés, le mode décimal, les non documentés
  usuels, les cycles), `sid.fs` (trois voix, ADSR, sync, ring, filtre),
  `psid.fs` (lecteur PSID/RSID vers un WAV, écritures datées en cycles
  dans l'image) et `psid_play.fs` (vers la carte son). Le 6502 a été
  comparé à py65 sur 1800 instructions aléatoires (150 opcodes
  documentés: mêmes registres, drapeaux, mémoire et cycles; py65 se
  trompe sur les cycles de DEC abs) et sur 400 ADC/SBC décimaux. Les
  opcodes non documentés ne sont comparés à rien (le moniteur de VICE
  montre ses registres une instruction en retard: cet essai est
  abandonné). Le son face à sidplayfp sur 14 morceaux: la hauteur la
  plus forte de chaque quart de seconde est la même dans 74 à 100 % des
  fenêtres pour 10 morceaux, 39 à 61 % pour trois, une référence
  inutilisable; les trois interpréteurs donnent le même WAV octet pour
  octet. Pas encore écouté par le mainteneur. La courbe de coupure du
  filtre et les formes d'onde combinées sont des estimations; RSID, les
  digis par le registre de volume et le niveau d'un vrai 6581 ne sont
  pas faits. `psid_pipe.fs`: gforth joue un morceau par un tube vers
  aplay (les échantillons égalent ceux du WAV; entendu fonctionner avec aplay par le
  mainteneur). Le modèle de puce (6581 ou 8580, d'après l'en-tête) ne
  change que la courbe de coupure du filtre. `ui_sidplayer.fs`: la même fenêtre `ui` que ui_ayplayer.fs
  (Open, Play/Pause, Stop, morceau suivant, Info), essayée sous Xvfb avec
  le pilote audio factice, pas écoutée. Pièges: `rshift` est logique, un état de filtre négatif
  explosait (utiliser `/`); `last` et `0<=` ne sont pas ce qu'on croit
  dans lugforth (`last` est un mot du noyau, `0<=` n'existe pas); une
  liste `{ }` veut autant de valeurs que de noms, les manquantes
  poussées en `0`.
- `ymf_play.fs` (2026-12-22): `ymf-play morceau.ym` joue un fichier YM
  directement dans la file audio SDL2 (une image à 50 Hz à la fois, 0,1 s
  d'avance, mono). Espace met en pause, une autre touche arrête. Essayé
  avec `SDL_AUDIODRIVER=dummy` dans un pty (module Python pty: ne pas
  nommer le script `pty.py`), pas écouté. `key?` est vrai aussitôt quand
  stdin est en fin de fichier: ça s'arrête donc tout de suite.
- Fichiers YM (`ymf.fs`, `lha.fs`, 2026-12-22): les fichiers de musique
  de la scène Atari ST, compressés en LHA `-lh5-`. `lha.fs` les
  décompresse en Forth simple (codes de Huffman canoniques lus bit à bit,
  fenêtre de 8 Kio, en-tête de niveau 0, CRC vérifié): comparé octet par
  octet à `lhasa` sur deux vrais fichiers (50 et 130 Ko); les tests du
  dépôt utilisent deux archives faites par un petit encodeur Python à
  moi, gardé hors du dépôt (lhasa les décompresse aussi). `ymf-wav` joue
  YM2! à YM6! dans un WAV: un morceau de 203 s en 21 s avec lugforth.
  NON joués: les effets de YM5/YM6 (SID, sync buzzer, digidrums); pas
  écouté face à un autre lecteur. La valeur de `NC` est 510, pas 509
  (le premier essai a échoué dessus). SNDH n'est pas fait: c'est un
  programme 68000, il faut donc un émulateur 68000 et les timers de
  l'ST (un projet à part).
- Pièges rencontrés: Forth ignore la casse, donc une valeur `cap` entrait
  en conflit avec une constante `CAP` (et `flip`, le mot SDL, dans
  `gfx_world.fs`); `?dup if` ne laisse rien quand la valeur est 0 (prendre
  `dup if` quand le 0 est la réponse); la branche par défaut d'un `case`
  ne doit pas jeter le sélecteur, `endcase` le fait.

## Émulateur YM2612 (examples/music/ym2612) - 2026-12-20

Demandé par le mainteneur pour tester des générateurs de son plus tard :
`ym2612.fs`, un Yamaha YM2612 (OPN2) en Forth standard (lugforth,
lugforth-mini et gforth, même résultat). Six canaux de quatre
opérateurs, les huit algorithmes, le feedback, le détune et le
multiplicateur, l'enveloppe (taux, key scaling, niveau de sustain,
SSG-EG), le LFO, les timers A et B, le CSM, le mode du canal 3 et le DAC,
pilotés par les registres du chip (`ym!`, `ym2!`) ou par `ym-patch` et
`ym-note!`. Écrit d'après les descriptions publiques du chip, **pas**
d'après le code d'un autre émulateur. Sur la licence : le fichier
`ymfm_opn.cpp` indiqué par le mainteneur, dans Furnace (GPL), est sous
BSD 3 clauses (Aaron Giles, 2021) : on pourrait lui emprunter avec sa
notice dans `NOTICE` ; rien n'a été emprunté, et seuls son en-tête et
ses premières lignes ont été lus. Les deux tables de sinus viennent de
leurs formules (données en tête du fichier). Les tables de détune et
d'enveloppe sont les tables publiques du chip.
- Tests (`ym2612_tests.fs`, 36 vérifications, dans `make -C examples
  test-ports`) : hauteur par passages à zéro (La3, La4, La5), MUL, DT, TL
  (24 dB), release, attaque, pan, chaque algorithme, feedback, LFO,
  SSG-EG 9 et 11, timer A, DAC. `ym2612_wav.fs` écrit `ym2612_demo.wav`
  (10 s en 1,5 s).
- NON vérifié : le son contre un vrai chip ou un émulateur de référence
  (pas au bit près : le LFO suit des profondeurs documentées, le SSG-EG
  est la partie la moins sûre), la qualité à l'oreille (seuls la hauteur,
  les niveaux et la forme des enveloppes ont été contrôlés), les cellules
  de 32 bits du web (non essayé), l'horloge PAL.
- Pièges rencontrés : `r@` dans une boucle `do` est l'indice de la boucle
  (un remplissage de tableau plantait) ; une `)` dans un commentaire
  `( )` le termine ; les drapeaux d'un mixage stéréo demandent un
  `else drop`.

### Lecteur VGM (examples/music/ym2612/vgm.fs) - 2026-12-20

Sur demande du mainteneur (« pourrais-tu lire des fichiers VGM ? ») :
`vgm.fs` lit un fichier VGM (version 1.x, non compressé) et le joue dans
un fichier WAV avec `ym2612.fs` et un petit SN76489 (`sn76489.fs`, trois
carrés et un bruit : le PSG de la Mega Drive, 4 bits d'atténuation,
registre à décalage de 16 bits du bruit), car les fichiers de la Mega
Drive utilisent les deux. Les horloges viennent de l'en-tête, la boucle
est suivie `vgm-loops` fois, les blocs de données PCM et les commandes
`8n` alimentent le DAC, les commandes des autres chips sont sautées
d'après leur taille. Le WAV est au taux du YM2612 (53267 Hz), donc pas de
rééchantillonnage. `wav.fs` est l'écrivain.
- Essayé sur `garvalf_-_seg_-_temple_of_manasa.vgm` (VGM 1.60, 138 s,
  YM2612 + SN76489) : joué en 68 s (deux fois le temps réel, 6 canaux),
  sans écrêtage, niveau régulier ; le rendu n'a PAS été jugé (seule la
  première démo a été écoutée par le mainteneur). `vgm_tests.fs` (4
  vérifications, VGM fabriqués, hauteur comptée dans le WAV) passe sous
  lugforth, lugforth-mini et gforth ; il écrit dans `/tmp/claude/`
  (`make test-ports` le crée).
- Pas fait : .vgz (gzip), les autres chips, la lecture en temps réel, les
  tags GD3.
- Le SN76489 n'est pas comparé à un vrai chip (hauteur seulement) ; son
  niveau face à la FM est une estimation (crête 1300 contre 8191).

### Comparaison avec un mp3 du même morceau - 2026-12-20

Le mainteneur a donné un mp3 de `temple_of_manasa` fait par un autre
moteur de rendu (162 s, avec un fondu ; le VGM fait 138 s) et demandé
des corrections. Mesures (30 premières secondes de chacun, mono,
spectre de Welch en 29 bandes logarithmiques, sans alignement : les deux
formes d'onde ne se corrèlent pas, donc l'arrangement ou le tempo diffère,
ou les phases du LFO) :
- Le fichier n'utilise que le YM2612 (4 écritures au PSG, toutes des
  silences), pas de PCM, le LFO une fois (`$22` = 8) avec FMS 1 et 2 et
  AMS 1 sur quelques canaux, SSG-EG de forme 9 une fois, pan à droite
  sur certains canaux.
- Niveau et forme concordent à 3 dB près (écart 3 dB, décalage -1,5 dB) ;
  le mien est 3 à 5 dB plus faible entre 1,6 et 7,6 kHz et 2 dB plus fort
  sous 200 Hz. Essayés sans gain net : une modulation deux fois plus
  profonde (`ym-mod-shift` 0 : écart 3,16 dB contre 3,08), plus ou moins
  de feedback (pire), le DAC de 9 bits et la marche autour de zéro
  (`ym-dac-bits`, `ym-ladder` : moins de 0,5 dB). Les valeurs par défaut
  sont gardées.
- Les partiels de la basse sont environ 1 pour cent plus bas dans le mp3
  (87,0 contre 87,5 Hz, 172,3 contre 172,9) : l'horloge PAL (7600489 Hz)
  donnerait 0,9 pour cent. L'en-tête dit NTSC (7670454), donc le fichier
  est joué à cette horloge ; `vgm-clock` en impose une autre.
- Donc aucun défaut n'a été trouvé que ces mesures puissent montrer : il
  faudrait un émulateur de référence ou un enregistrement du vrai chip.
  Reste non vérifié : les durées d'enveloppe face au chip, la table du
  LFO, le SSG-EG.

## Le générateur de drones et de glitches (examples/music/ym2612/ui_glitch.fs) - 2026-12-20

Demandé par le mainteneur après le lecteur VGM : un petit générateur
aléatoire de drones et de glitches, aux paramètres changés depuis une
fenêtre (IUP). `glitch.fs` est le moteur, sans fenêtre : chaque voix
(canaux 1 à 5) est un patch FM aléatoire (algorithme, rapports de 0,5 à
15, modulateurs aussi forts que le dit `gl-bright`, enveloppes lentes, un
SSG-EG une fois sur dix), sur une note de base (`gl-pitch`, 36 à 72) plus
un intervalle, la touche enfoncée pour de bon. Tous les 256 échantillons,
un événement arrive avec une chance `gl-density` (0 à environ 29 par
seconde) : une voix saute de hauteur (`gl-chaos` donne l'ampleur), un
niveau de modulateur bouge, un nouvel algorithme, un nouveau feedback,
la touche bégaie, du bruit dans les registres DT/MUL et AR, le pan
bascule, le LFO, ou une rafale d'octets aléatoires par le DAC. La hauteur
dérive (`gl-drift` : une marche aléatoire bornée sur le nombre de
fréquence). Les échantillons sont rééchantillonnés par interpolation
linéaire des 53267 Hz du chip vers la file mono de SDL à 44100 Hz
(`audio-queue`). `ui_glitch.fs` est la fenêtre : sept curseurs et les
boutons Start / Stop, New drone, Glitch!, Dice, et le menu File > Save
10 s as WAV (les dix secondes suivantes, calculées d'un coup, sans son
pendant ce temps). Toutes les 20 ms, `ui-after` remplit la file jusqu'à
100 ms.
- Essayé sous Xvfb avec xdotool (clics sur les boutons) et
  `SDL_AUDIODRIVER=disk` : 15 s de son continu, aucun sous-débit après le
  départ, crête 19800 sur 32767. Le calcul coûte environ un tiers du
  temps réel avec 4 voix. La sauvegarde WAV par le sélecteur de fichier,
  les curseurs à la souris, Windows, le web et le son à l'oreille : non
  essayés. `glitch_tests.fs` (6 vérifications) passe sous lugforth, mini
  et gforth.
- Pièges rencontrés : après `ui`, `gfx` cache les mots de ui : écrire
  `also gfx` puis `also forth definitions previous` ; un état gardé dans
  des variables (celui du rééchantillonneur) doit être remis à zéro par
  le mot qui démarre un son, sinon la même graine ne donne pas le même
  son.

### Voix manquantes : le registre de touche - 2026-12-20

Le mainteneur a entendu des voix manquantes et de mauvaises répétitions
dans le rendu du VGM. La première cause était un vrai bogue : le registre
`$28` code les canaux 0 1 2 par 0 1 2 et les canaux 3 4 5 par 4 5 6, et le
code retirait 3 au lieu de 1, si bien que les canaux 4 à 6 déclenchaient
les mauvais. Corrigé, avec un test (`t-channels` : chaque canal sonne, et
lui seul). Après la correction, le rendu est 2 dB plus fort de 70 Hz à
1,6 kHz face au mp3, et 5 à 17 dB plus fort au-dessus de 3 kHz (le mp3
est filtré passe-bas, la sortie du chip aussi, et rien de cela n'est
modélisé). Les répétitions (boucles) ne sont pas encore expliquées : le
fichier boucle à 122,88 s, `vgm-loops` et `vgm-limit` diffèrent peut-être
du lecteur qui a fait le mp3.

### Voix de drone et de glitch séparées - 2026-12-20

La première version tirait toutes les voix de la même façon : un
« drone » pouvait avoir des porteuses au rapport 15 ou une octave plus
haut, et sonner aigu. Maintenant les cinq canaux FM sont partagés :
`gl-drones` voix (les premiers canaux ; note de base 28 à 52 plus 0, 5, 7,
12 ou -5 ; porteuses seulement aux rapports 0,5, 1, 2 ; modulateurs
libres ; touche enfoncée pour de bon ; la hauteur dérive et le niveau
d'un modulateur respire) et `gl-glitchers` voix (les derniers canaux ;
silencieuses jusqu'à un événement ; notes à partir de 52 ; les anciens
rapports). Les événements ne touchent que les voix de glitch ; sans
elles, la densité ne fait rien. Chaque sorte a un volume, fait en
ajoutant de l'atténuation au TL des porteuses (0 à 30 dB, 0 = muet ;
`gl-volumes` l'applique en direct). Les nombres de voix s'appliquent avec
un nouveau drone (la fenêtre le fait quand un curseur bouge). Vérifié :
un drone seul a 99 pour cent de son énergie sous 500 Hz pour toutes les
graines essayées (un test en fait 20), la fenêtre marche sous Xvfb avec
des clics (pilote audio disque : son continu pendant les curseurs). Non
essayé à l'oreille.

### Cadrans, noms de notes, un seul partage des voix - 2026-12-20

La bibliothèque `ui` n'a pas de cadran (IUP a `IupDial`, mais un nouveau
widget demanderait les quatre endroits de `ui` : lugiup.c, les `ui.fs`
posix et web, Haiku), donc `ui_glitch.fs` dessine ses neuf cadrans sur
le canevas : un anneau et une aiguille bleue (sinus de Bhaskara, 0,2
pour cent), le nom au-dessus, la valeur dessous en `ui-print` à
l'échelle 2. Un glissé vers le haut ou le bas tourne le cadran sous la
souris (un pixel, une unité). Un cadran partage les cinq voix : n drones
et 5 - n voix de glitch, donc plus des unes, c'est moins des autres ;
l'étiquette sous le canevas donne les notes des drones
(`gl-drone-notes-text`, `gl-note-name` ; MIDI 60 est C4). Le cadran de
hauteur réaccorde les drones qui sonnent (`gl-retune`) ; un changement du
partage refait un drone. Essayé sous Xvfb avec des glissés xdotool
(partage 3/2 vers 5/0, hauteur B1 vers F2, son continu avec le pilote
audio disque) ; pas à l'oreille.

### Les cadrans en bibliothèque - 2026-12-20

Les cadrans du générateur de glitches existent en bibliothèque,
`examples/utils/ui_dials.fs` (mots `dials-init`, `dials-canvas`,
`dials-draw`, `dial@`, `dial!`, `dial-steps!` ; les noms, les textes et
l'action d'un changement sont passés en xt), avec `ui_dials_demo.fs`
(quatre cadrans) à côté. `ui_glitch.fs` en contient une copie : le
mainteneur préfère un programme qui ne demande que les fichiers de son
dossier à un fichier partagé (pas de fragmentation), au prix du code
répété, donc un correctif va dans les deux. Essayé sous Xvfb : la démo,
et des glissés sur la fenêtre du générateur.

### Cadrans en 3D - 2026-12-20

Les cadrans sont ombrés en un seul gris, d'après une image donnée par le
mainteneur (un bouton clair, un petit repère près du bord, des tirets
autour, pas de couleur) : une ombre douce, un bord fin, et douze disques
de `ui-polygon` (40 points, bords lissés) qui rétrécissent vers le haut à
gauche en s'éclaircissant, si bien que le bouton semble éclairé d'en haut
à gauche ; un court repère sombre montre la valeur, et 21 tirets autour
du cadran sont sombres jusqu'à la valeur, gris clair après. Pas d'image ni
de nouveau mot de `ui`, seulement `ui-polygon` et `ui-line` (environ 110
polygones pour les neuf cadrans, redessinés à chaque mouvement de souris :
aucun retard vu sous Xvfb). Le même code est dans `ui_dials.fs` et dans la
copie de `ui_glitch.fs`.

### Halebarde : niveaux 4 et 5 - 2026-12-20

Le mainteneur battait facilement le niveau 3. `halebarde.fs` a
maintenant 5 niveaux (`levels`, `strengths` et `long-strengths` ont 5
lignes ; les tables longues ont deux colonnes de plus). Élargir le niveau
3 (faisceau de 48 à 96, plus de tours gardés) n'a rien donné (niveau 4 :
8 sur 20, niveau 5 : 4 sur 10 contre le niveau 3), donc les niveaux 4 et
5 voient plus loin : après chacun de ses meilleurs tours et des k2
meilleures réponses, `deeper` (nouveau) lance un faisceau pour son propre
tour suivant, et la réponse est jugée par cela (un troisième coup) ;
`bank-best` est devenu `best-bank`, un pointeur, pour que les tours gardés
des deux coups tiennent dans deux banques. Niveau 4 : faisceau 24, 8
gardés, réponse large de 6, 3 réponses, mon tour large de 6 ; niveau 5 :
24, 12, 8, 5, 10. Mesuré avec `halebarde_selfplay.fs`, 10 parties par
couleur, règle 2 : 4 contre 3 : 12 sur 20 (+1 nulle) ; 5 contre 4 : 12 sur
20. Environ 11 points d'incertitude : « un peu mieux ». Un tour coûte
quelques secondes (niveau 5 environ 0,8 s par tour en auto-jeu sur le PC
de dev). Le menu Niveau a cinq lignes par camp (coches 24 à 27), les
touches 1 à 5 règlent les deux camps, les préférences acceptent 1 à 5 ;
`halebarde_tests.fs` 96 vérifications. Pas mesuré contre un humain ; pas
essayé sur le web ni avec SDL2 (`gfx_halebarde.fs` partage les menus).

### Halebarde avec SDL2 : un conflit de noms - 2026-12-20

`gfx_halebarde.fs` ouvrait une fenêtre de 1 pixel sur 1 (écran noir), sous
Linux et sous PureDarwin. Depuis le 2026-12-19, `sdl2.fs` définit `win-w`
et `win-h` (la taille de la fenêtre avec le zoom global), et les constantes
du fichier portant les mêmes noms (1092 et 462), cherchées après `gfx`,
perdaient : `screen` recevait 0 sur 0. Elles s'appellent maintenant
`hb-win-w` et `hb-win-h`. Le menu SDL2 tient aussi 64 entrées
(`#items-max` ; les niveaux 4 et 5 en ont ajouté 4). `make -C examples
smoke` ne fait que charger le fichier, il ne l'a pas vu : une fenêtre d'un
pixel est un cas à vérifier avec Xvfb et `xdotool getwindowgeometry`.

### Le croissant (examples/graphics/spin_illusion/gl_crescent.fs) - 2026-12-20

D'après une image du mainteneur : un croissant granuleux au halo violet,
de faibles lignes en travers. Lu comme un fuseau de la boule unité entre
deux méridiens (longitude 0 à 1,35 rad) : vu de côté, son bord intérieur
est une demi-ellipse, le bord extérieur un demi-cercle, les pointes sont
les pôles et les lignes en travers des parallèles. 45000 points tirés
uniformément sur le fuseau (y uniforme, longitude uniforme : l'aire d'une
sphère est uniforme en y) ; les bords sont deux polylignes de 80 segments
en trois largeurs de violet, plus 7 parallèles discrets. Mêmes touches et
même code que le bol. Vu sous Xvfb (Mesa) : captures à deux angles
ressemblant à l'image (même le croisement des bords à une pointe), pas
d'erreur. C'est une supposition à partir d'une image ; un vrai GPU, la
façon dont elle bascule pour l'oeil et le web non essayés. Piège : `span`
et `height` sont des mots existants (`span` est standard), d'où
`arc-span` et `level-y`.

Croissant, deuxième passe (2026-12-20) : le fuseau était trop rond pour
le mainteneur, la profondeur (z) est donc multipliée par `flat` (0,55),
bords et points : un ellipsoïde aplati. Une poussée contre la rotation
l'arrête d'abord à zéro (`push`), et Espace arrête puis repart dans
l'autre sens (`resume`). Vérifié sous Xvfb avec xdotool (touche
maintenue) : Espace fige l'image, Droite la relance.

Croissant, troisième passe (2026-12-20) : ni un morceau de sphère, ni
une feuille courbée : l'image est une plaque plate en croissant (une
lune de deux demi-ellipses, pointes en y = -1 et 1) tournant autour de
son milieu vertical ; elle passe de chant (un trait) et revient en
miroir. Ligne médiane `bend * env`, demi-largeur `wide * env`, `env =
sqrt(1 - y y)` ; les points sont gardés avec la probabilité `env`
(uniformes sur la plaque), 45000, bords et 7 nervures comme avant. Les
versions sphère et cylindre (passes précédentes) ont disparu. Vu sous
Xvfb à plusieurs angles, comme l'image.

Croissant, quatrième passe (2026-12-20) : le mainteneur voulait la
première version (le fuseau de sphère) mais avec une surface plane :
« tout ce qui bouge est l'extérieur ». Les 45000 points sont donc fixes
dans le disque unité, jamais déplacés, et le vertex shader ne garde un
point que là où est le fuseau : à la hauteur y, x entre les extrêmes de
`r cos(a)`, `a` de `spin` à `spin + span` (`r = sqrt(1 - y y)` ; le bord
`+-r` compte quand l'intervalle contient un multiple de pi). Le contour
reste les deux méridiens, plus le demi-cercle du bord quand c'en est un
(`silhouette`). Plus d'inclinaison (haut et bas supprimés) : les points
plats ne la suivraient pas. Un `||` dans un shader `r|` termine la
chaîne : l'écrire avec un booléen. Vu sous Xvfb à six angles ; les
versions plate, courbée et cylindre ont disparu.

Croissant, cinquième passe (2026-12-21) : le mainteneur a dessiné la
forme, un oeil plat (lentille de deux arcs), « enroulé sur une sphère,
la forme reste plate ». L'oeil est donc posé sur la boule unité :
latitude phi dans +-1,30 rad, longitude `t * half-lon * (1 - (phi /
lat-max)^2)` pour t en travers de -1 à 1 (demi-largeur 0,65 rad au
milieu, 0 aux pointes). 45000 points, gardés avec la probabilité
`cos(phi) * share` (uniformes sur la boule) ; bords, 7 nervures,
inclinaison, arrêt à zéro et Espace comme avant. À spin 0 l'oeil est sur
le bord droit de la boule : un croissant ; ailleurs une lentille ou une
feuille. Vu sous Xvfb à six angles. Les quatre passes précédentes
(fuseau, plaque, points fixes, plat) ont disparu.

Croissant, sixième passe (2026-12-21) : « relier deux points des bords
doit faire une ligne, pas un arc de cercle ». Les deux bords restent sur
la boule (longitude +-demi-largeur), mais la surface entre eux est
réglée par des cordes droites : le point t est `(cos(phi) cos(L),
sin(phi), t cos(phi) sin(L))`, L la demi-largeur en phi, donc une
nervure est une droite. Points gardés avec la probabilité `cos(phi)
sin(L) / sin(half-lon)` (la longueur de la corde). Vu sous Xvfb à 8
angles : des croissants aux bords, des feuilles ailleurs, comme avant.

Croissant, septième passe (2026-12-21) : le profil doit être un arc de
cercle régulier. La bande est définie par sa vue de côté : à la hauteur
y (-1 à 1) x est un arc de cercle de rayon 1,17 par les pointes (bombé
à gauche, centré sur l'axe), la demi-profondeur vaut `0,5 (1 - y y)` et
en travers c'est la nervure droite ; de chant (spin 0) c'est l'arc, de
face un oeil. Points gardés avec la probabilité `1 - y y`. Aussi : la
vitesse de départ est 0,3 rad/s (0,9 avant), les pas 0,05 rad/s
(centièmes, 0,2 avant), l'inclinaison part de 8 degrés, et un glissé du
bouton gauche tourne (dx * 0,01 rad, droite = la face proche va à
droite) et incline (dy / 2 degrés) à la main ; la rotation attend tant
que le bouton est tenu. Vérifié sous Xvfb avec xdotool : l'image est
immobile tant qu'il est tenu.

Croissant, huitième passe (2026-12-21) : « accentue la demi-lune, regarde
le dessin » : l'arc de côté est plus profond qu'un demi-cercle. C'est
maintenant le cercle unité sur l'angle +-`arc-half` (2,0 rad, 115
degrés), la place `u` le long de la bande étant l'angle (donc les
points, gardés avec `1 - u u`, sont uniformes sur l'arc) ; les pointes
s'enroulent comme sur le dessin. Nervures un peu plus claires. `arc-r`
a disparu. Vu sous Xvfb à 8 angles ; les formes ressemblent au dessin
aux mêmes angles.

Croissant, neuvième passe (2026-12-21) : une barre en haut de la fenêtre,
avec des boutons - et + pour l'arc (5 degrés, de 30 à 175), la largeur
(5 pour cent, de 5 à 150) et la vitesse (0,05 rad/s). `arc-half`,
`half-depth` et `sag` sont maintenant des mots sur deux fvariables. Les
points ne gardent plus la place 3D : ils gardent (u, t) et le vertex
shader construit le point avec l'uniform `shape` (arc et profondeur),
donc un changement remodèle les 45000 points d'un coup. La barre est
dessinée avec le lot de triangles (`ui-box`) et `tiny_font.fs`
(`tiny-box` vaut `ui-box`) ; un appui sur la barre se répète après
0,4 s, puis toutes les 0,09 s (`ticks` ; `ms-ticks` n'existe pas ici),
et ne démarre pas un glissé. Vérifié sous Xvfb avec des clics xdotool :
ARC est passé de 115 à 130 en trois clics, le bouton SPEED tenu se
répète.

Le croissant sur le web (2026-12-21) : page `gl_crescent.html` (WebGL 2),
le même `.fs` que sous Linux, dans `ports/web/BUILD`,
`tools/make_pages.py`, `pages.yml` et la liste des démos. Les mots
`opengl` du web n'ont pas `glBufferData`, `glDrawArrays` (points),
`glEnable`/`glDisable` ni `gl-desktop`, et gardent le test de profondeur
actif ; le fichier a donc changé pour les deux : chaque lot de triangles
est un buffer à lui (`gl-buffer`, puis `gl-delete-buffer`) ; chaque lot
est un peu plus proche que le précédent (z de `size`, 0,0003 par pas,
les points à 0,99) au lieu de couper le test de profondeur ; les points
sont des carrés de deux triangles faits par le vertex shader à partir de
`gl_VertexID` (un hachage entier donne u, t, la teinte et le rejet avec
la probabilité `1 - u u` ; 68000 candidats, environ 45000 gardés), donc
plus de tableau de points (un tableau de 6 coins chacun, 3 Mo dans le
dictionnaire, cassait le build web selon la taille du code). Piège :
quand le buffer d'un lot est supprimé, l'attribut 0 resté actif n'a plus
de buffer et WebGL refuse tout dessin (« no buffer is bound to enabled
attribute ») : les points lient d'abord un petit buffer `dummy`. Essayé
dans Chrome sans écran (SwiftShader) : l'image, et des clics par CDP
(ARC de 115 à 130, WIDTH de 50 à 45).

Le croissant, une fenêtre de toute forme (2026-12-21) : sur le web, le
canvas était une image fixe de 800 sur 600 réduite à la largeur, petite
sur un téléphone tenu droit. `gl_crescent.html` donne maintenant au
canvas (et à `S.w`, `S.h`, puis `S.layout()`) la taille de la fenêtre,
un pixel de dessin pour un pixel d'écran (240 à 1600), tout de suite et
à chaque `resize` ; le fichier ne fait que lire `gl-size` à chaque
image. Sous 700 pixels de large la barre a deux rangées (les noms au
dessus, les boutons dessous, trois colonnes d'un tiers de la largeur),
`bar-h` et `btn-y` sont des mots, et le croissant est centré sous la
barre. Sous Linux la fenêtre suivait déjà sa taille ; la barre étroite
y est la même. Chrome sans écran à 390 sur 800 et 1000 sur 600, avec un
clic sur ARC + dans la barre étroite (115 à 120). Un `)` dans un
commentaire `( ... )` l'a encore terminé (« bar NOT FOUND »).

### ui: cadres, radios, onglets, spin, progression, interrupteur, arbre, tableau - 2026-12-21

Vingt mots ajoutés à la couche `ui`, demandés pour porter la fenêtre
"Sample" d'iup-go (`examples/utils/ui_widgets.fs`): `ui-frame[`,
`ui-radio[` et `ui-option`, `ui-tabs[` et `ui-tab[`, `ui-spin` et
`ui-spin-range!`, `ui-progress`, `ui-switch`, `ui-tree` et
`ui-tree-add`, `ui-table`, `ui-table-add` et `ui-table-cell!`,
`ui-label-colour!`, `ui-bold!` (avec les mots de fermeture). Faits dans
`ports/iup/lugiup.c` avec `ports/posix/ui.fs`, et dans
`ports/web/ui.fs`. Aussi dans `ports/haiku/lughaiku.cpp` (BBox,
BRadioButton, BTabView, BSpinner et BColumnListView des en-têtes privés,
BStatusBar, BOutlineListView): les 17 tests de `make -C ports/haiku
test` passent sur la VM RenkuOS et `ui_widgets.fs` y a été vu. Écarts:
l'interrupteur est une case sans texte; une ligne d'arbre montre sa
propre flèche (l'indicateur de dossier est ignoré); le curseur est petit
dans un cadre. Le Makefile de ports/haiku a maintenant `-I` pour les
en-têtes privés du kit d'interface et `-lshared -lcolumnlistview`
(bibliothèques statiques du système, comme le build d'IUP). IUP fait un
bouton radio d'après son parent, Haiku d'après sa classe: `ui-option` a
sa propre fonction (`lug_option`, la même que `lug_check` dans IUP).
Comme IUP, le premier bouton radio d'un groupe, la première ligne d'un
arbre et la première rangée d'un tableau sont choisis au départ, et
`ui-last` après `]ui-frame` ou `]ui-tabs` est le cadre ou les onglets
(`wrapper` dans lughaiku.cpp).

Ce qui a été trouvé en route:

* iup-go a un vrai `IupTable` (cœur et pilote sur chaque plateforme):
  pas besoin d'IupMatrix. L'arbre est un `IupTree` avec `ADDROOT=NO`.
* IUP n'ajoute les nœuds d'un arbre qu'une fois celui-ci mappé.
  `lug_tree_add` garde les lignes d'une fenêtre pas encore montrée et
  les fait dans `lug_show` (`IupMap`, puis les lignes); montré, il les
  fait aussitôt. Une ligne plus profonde que la précédente en devient
  l'enfant, sinon elle est insérée après la dernière ligne de sa
  profondeur (`LASTADDNODE` donne le numéro à retenir).
* Un cadre, un groupe radio et un onglet enveloppent une colonne vide
  mise sur la pile des boîtes: `]ui-frame`, `]ui-radio` et `]ui-tab`
  sont tous `lug_end`. `ui-option` est la même fonction C que
  `ui-check` (IUP décide d'après le parent). Sur le web les onglets ont
  leur propre pile (`]ui-tabs` la dépile, `]ui-tab` dépile la page).
* `ui-value@` sur un arbre, des onglets ou un tableau donne la ligne, la
  page ou la rangée à partir de 1; la rangée d'un tableau se lit dans
  `FOCUSCELL` ("ligne:colonne").
* Le fichier web `ports/web/ui.fs` est une seule chaîne `r|`: pas un
  seul `|` dans le JavaScript, donc `||` devient `!(a && b)`. Une
  propriété `U.frame` existait déjà (le cadre de la toile): la nouvelle
  est `U.titledFrame`.
* Tests: `ports/iup/tests.fs` (`test-more`, fenêtre montrée, puisque les
  lignes de l'arbre y sont faites); la page web vérifiée dans Chrome
  sans écran en cliquant un onglet, une ligne d'arbre, une rangée,
  l'interrupteur et un bouton radio.
* Forth, dans l'exemple: un mot à sept `{ locals }` appelé depuis une
  boucle `do` imbriquée a levé -9 (cause non trouvée: le même mot hors
  boucle marchait); les pixels s'écrivent avec des mots de pile simples.
  `r@` dans une boucle est l'indice de la boucle.

Une bibliothèque partagée absente ne termine plus un chargement par un
simple "Error including": `shared-library` (ports/posix/posix.fs)
affiche le nom de la bibliothèque, et pour libSDL2... les paquets Debian
à installer.

Séparateur (2026-12-21): `ui-split[` et `]ui-split` mettent une barre à
tirer entre deux boîtes (`IupSplit` d'IUP, `BSplitView` sous Haiku, une
ligne flex avec une barre sur le web). Utilisé par `ui_reversi.fs` entre
le plateau et le panneau. Testé sous IUP (Xvfb, un glisser déplace la
barre) et dans Chrome sans écran; la version Haiku compile et passe
`make -C ports/haiku test`, mais le glisser n'y a pas été vu. Sous IUP la
position est `VALUE` en millièmes.

- `ui` sous gforth (2026-12-23, `ports/gforth/ui.fs`) : les mots de
  fenêtre de `ports/posix/ui.fs` sur `liblugiup.so`, appelés par le
  libcc de gforth (gforth 1.0.2, gcc à l'exécution ; la bibliothèque est
  trouvée grâce à un rpath donné à libcc : sans lui le pont ne la
  trouve pas). `ui_tests.fs` (une partie des tests d'IUP : texte,
  valeurs, appuis, `ui-run`, `ui-after`, dessin) passe sous Xvfb.
  `audio_pipe.fs` donne `audio-queue` et les autres par un tube vers
  aplay (la file est calculée d'après l'horloge), et
  `examples/music/sid/ui_sidplayer.fs` tourne sous gforth avec lui :
  fenêtre et compteur vus sous Xvfb, échantillons cadencés en temps réel ;
  pas entendu avec un vrai aplay. Non testé : les widgets au-delà des
  tests, les autres lecteurs.

- Une couche générale pour gforth (2026-12-23, `ports/gforth/lugforth.fs`) :
  `gforth ports/gforth/lugforth.fs programme.fs` fait tourner beaucoup de
  programmes de lugforth sous gforth 1.0.2. Elle donne les appels C par nom
  (`z" nom" n sysfunc`, `shared-library`, par un seul pont libcc à 6
  arguments entiers au plus : `snprintf` marche aussi), `z"`, les `r| r" r~`
  sur plusieurs lignes, les vocabulaires (`posix`, `internals`...),
  `rand-seed`/`random` (même suite), `defined?`, `ms-ticks` et quelques
  autres. `ui` charge `ports/gforth/ui.fs`, `gfx` charge lui-même
  `ports/posix/sdl2.fs` (son texte est évalué tel quel) après
  `common/flood.fs`, et `gfx-image gfx-sound gfx-font` les autres fichiers
  SDL2. Tests : `make -C ports/gforth test`.
  La source est en parties (2026.12.23.6) : `lugforth.fs` lit `base.fs`
  (sans C, gforth 0.7.9 suffit), `ccall.fs` (le pont libcc) ou, sans gcc
  ou avec `LUGFORTH_NO_CC`, `nocc.fs` (les quelques appels C des
  éditeurs, dits en gforth), puis `redefine.fs` (`to`, `if`... hors
  définition, `>name`, `read-dir`, `key`, `terminate`) ; `compat.fs`, la
  couche de `writhdeck-gforth.fs`, y est fondu. `tools/pack_gforth.fs`
  (Forth ANS : lugforth, lugforth-mini et gforth donnent les mêmes
  octets) fait `out/gforth/lugforth-gforth.fs`, un seul fichier à
  distribuer (`make -C ports/gforth one` ; joint à la release) : les
  parties à la place de leur ligne `lug-include`, puis `ui.fs`, les
  fichiers SDL2, `lib/sdl2_abc.fs` et `audio_pipe.fs` en sections après
  une ligne `lug-skip-rest`. `lug-load` recopie une section dans un
  fichier de `$TMPDIR` (ou `/tmp`), l'inclut et l'efface. Un piège :
  lire la section directement dans le fichier unique avec `include-file`
  dérapait dès que libcc lançait gcc dedans (`ui.fs`) : la lecture
  continuait au-delà de la fin de la section. Cause probable, non
  vérifiée : les processus enfants partagent la position du fichier.
  Copié seul dans un autre dossier, avec `liblugiup.so` à côté (`ui` y
  cherche aussi), il passe les tests de la couche et de `ui`.
  Un piège : un fichier de démarrage personnel de gforth peut laisser sa
  propre liste de mots comme liste courante ; `vocabulary posix` y allait
  et `forth also posix` échouait : les fichiers commencent par
  `forth-wordlist set-current`.
  Essayé sans écran (SDL_VIDEODRIVER=dummy pour gfx, Xvfb pour ui), 8 à 12
  secondes chacun, « tourne » voulant dire que la boucle principale est
  atteinte sans erreur (aucun clic, aucune touche, rien vu pour la plupart) :
  les programmes `ui_*.fs`, 16 sur 17 tournent (`ui_dials.fs` est une
  bibliothèque, non comptée ; `ui_desktop.fs` va jusqu'à sa ligne 849 et
  bute sur l'éditeur de ligne de lugforth, `le-place`), les programmes
  `gfx_*.fs`, 30 sur 39 tournent (deux des autres sont des fichiers de
  données de sprites, pas des programmes), et les 29 tests de
  `make -C examples test-ports` passent tous. Les derniers s'arrêtent sur
  les fichiers abc et soundfont (`abc-parser`, `dump-file` :
  `gfx_roguelike`, `gfx_pianoroll`), `assert` de `common/testing.fs`
  (`gfx_fm_tests`), `edit-sprites` et la démo du tissu (ses flottants).
  La couche donne aussi `if do ?do begin case` hors définition (un
  `:noname` compilé jusqu'au `then loop` ... qui lui répond, puis lancé :
  un mot qui lit la suite, `char`, y lit quand il tourne, donc écrire
  `[char]`), les `>name ( xt -- a n )` et `read-dir ( dh -- a n )` de
  lugforth, `key` et `terminate` en defer, `info`. `to` sur `wave` et
  `beep-volume` (des réglages faits avec `create ... does> !`) marche par
  un `to` de la couche qui laisse les valeurs et les locales à celui de
  gforth ; `argc`, `argv` et `option?` comptent comme dans lugforth (0
  l'interpréteur, 1 le programme, puis ses arguments). Pas fait : ce qui
  demande le dictionnaire de lugforth (`see`, couches, `lib-needs`), les
  arguments flottants des appels C, et les autres fichiers de `common/`
  tels que le boot les lit.

# Pièges appris à la dure

*Traduction française de
[docs/en/dev/PITFALLS.md](../../en/dev/PITFALLS.md) (l'anglais fait
foi).*

À lire avant de toucher aux sources Forth, aux chargeurs, à la version
web ou à une nouvelle plateforme. Fait partie de
[README.md](README_fr.md).

## Forth, chargeurs et SDL2

- Windows a aussi un vocabulaire `posix` (`windows_sdl2.fs`, pour SDL2),
  sans la plupart des mots POSIX, et démarre avec `autoboot.fs` et
  `ui.fs`: `DEFINED? posix` ne distingue pas les systèmes.
- Haiku: SDL change le dossier courant pour celui de l'exécutable à son
  ouverture. `gui-open` (ports/posix/autoboot.fs) revient; un programme
  qui charge `sdl2` depuis un terminal se déplace toujours.

- Avec une cible de rendu (`SDL_SetRenderTarget`),
  `SDL_GetRendererOutputSize` donne la taille de la texture, pas celle de
  la fenêtre. Et sous Haiku les événements de fenêtre sont traités dans
  un autre fil: un redimensionnement avec une cible posée utilise OpenGL
  depuis celui-ci (« UnlockGL is called from wrong thread ») et arrête le
  programme. La fenêtre console rend la cible pendant qu'elle lit les
  événements (`gfx-release`, `gfx-take`). Le rendu logiciel de SDL n'est
  pas une issue sous Haiku: la fenêtre s'est figée au premier
  redimensionnement.
- Dans un chargeur (une définition en deux-points compilée au
  démarrage), un nom comme `sdl2` ou `sdl2-mixer` écrit hors de la
  chaîne évaluée est lié au chargeur qui existait alors: l'exécuter de
  nouveau recharge tout et crée un nouveau vocabulaire vide. Mettez ces
  noms dans une chaîne exécutée par `evaluate`.
- Une structure de contrôle (`if`, `do`, `begin`) hors définition marche
  depuis 7.0.11.11 (`common/interpret_control.fs`), mais pas sur les
  démarrages esp32, pico, pico-ice, gba. `2swap`, `0>` et `within`
  existent (`common/ansi_compat.fs`).
- Des locales déclarées avec `{ }` dans une branche `if` corrompent la
  pile de retour quand la branche est sautée (un -9 silencieux);
  déclarez-les en haut du mot ou utilisez des valeurs.
- `dump-file` prend les données d'abord et le nom du fichier en dernier.
- Un `( ... )` imbriqué dans un commentaire de pile ferme le commentaire
  au premier `)`: `( optional xt ( n -- ): text )` laisse `: text )` à
  compiler, ce qui commençait une définition et donnait « n NOT FOUND »
  au chargement de `sdl2` (trouvé en ajoutant `render-hook`). Écrivez
  `( xt, n -- : text )`. `ninja posix` ne charge pas `sdl2`, donc lancez
  les tests SDL après avoir touché à `ports/posix/sdl2.fs`.
- Un `render-hook` (voir `examples/music/fm`) ajoute dans `mix`, qui
  contient 4096 cellules: ne lui demandez jamais plus d'échantillons
  (`latency` vaut 2205, et un test qui appelle `fm-render` directement
  reste sous 4096 sinon il écrase la mémoire après `mix` et échoue dans
  des tests sans rapport).

- **r| copie** (changé le 2026-10-13). `r"`, `r|` et `r~` gardaient,
  dans une définition, l'adresse du texte d'où ils avaient été lus, pas
  une copie. C'est bien tant que le texte reste: le texte de démarrage
  vit dans le binaire. C'est faux pour un fichier lu avec `include` ou
  `needs` (libéré après le chargement: un chargeur paresseux comme
  `: sdl2 r| ... | evaluate ;` trouvait des déchets plus tard, vus comme
  « he NOT FOUND » dans lugforth-mini), pour une ligne tapée à l'invite
  (écrasée par la ligne suivante) et pour une chaîne évaluée puis
  libérée. Maintenant `r-copy` (une variable de `internals`, mise à -1
  par `common/fini.fs` à la fin du démarrage) les fait copier leur texte
  exactement comme `s"`; pendant le démarrage ils gardent encore des
  adresses, donc le démarrage ne coûte rien de plus, et sur ESP32 ou
  Pico seul ce que l'utilisateur définit ensuite est copié.
  `include-file` garde aussi vivant le texte d'un fichier quand une
  adresse a été prise (`src-ref`), ce qui n'arrive que si `r-copy`
  vaut 0. Test: `test-r-copy` dans `common/ansi_compat_tests.fs`. **Pour
  revenir** aux seules adresses: supprimez la ligne `-1 r-copy !` dans
  `common/fini.fs` (le reste devient inerte; `include-file` protège
  toujours les fichiers inclus). Effets de bord possibles à surveiller:
  un programme qui comptait sur `r|` donnant une adresse dans son propre
  source (aucun dans ce dépôt), et l'utilisation du dictionnaire par les
  chaînes définies après le démarrage (un `r|` de 60 Ko est copié une
  fois).
- `ms` (`common/tasks.fs`) gardait un processeur à 100 % (une boucle sur
  `ms-ticks` avec `pause`); sous POSIX il dort maintenant 1 ms entre
  deux `pause`. Les autres ports attendent encore activement. Dans un
  programme qui interroge (`key?` dans une boucle, un jeu ou un éditeur
  qui attend une touche), dormez plutôt avec `usleep`, qui est dans le
  vocabulaire `posix`: `50000 usleep drop` pour 50 ms (voir `wd-wait`
  dans `lib/writhdeck.fs`). Aussi, la fenêtre console SDL ne se
  redessine que dans `key` et dans `key?`, donc une boucle qui n'appelle
  ni l'un ni l'autre ne montre rien.
- lugforth ignore la casse. `SDL_Quit` (fonction) et `SDL_QUIT`
  (constante d'événement) sont le même nom, donc la fonction est liée
  sous le nom `sdl-shutdown`. Vérifiez les nouvelles liaisons pour de
  tels conflits.
- Le FFI (`shared-library` + `sofunc`) ne passe que des cellules: pas de
  flottant ni de structure par valeur, pas de rappels de C vers Forth
  (l'audio utilise `SDL_QueueAudio`, pas un rappel).
- `beep` met en file une tonalité entière, donc les bips ne se
  chevauchent jamais. `drum-hit` (percussif, 8 voix, `pitch-drop`) est
  mélangé en Forth par `pump`, que `drum-hit`, `flip` et `delay`
  appellent par `audio-hook` et qui garde environ 50 ms en file: une
  boucle qui n'appelle jamais `flip` ni `delay` n'obtient aucun son des
  coups. Sur le web `drum-hit` est simplement un nœud WebAudio démarré
  tout de suite.
- Un `|` n'importe où dans un bloc `r|` (même dans un commentaire de
  pile comme `( -- img | 0 )`, ou un `||` JS) termine la chaîne trop tôt
  et bloque le démarrage ou la page (« ERROR: | NOT FOUND! »).
- Des locales déclarées avec `{ }` dans un corps de boucle cassent («
  Error including » silencieux): déclarez-les en haut du mot.
  `SDL_Color` marche parce qu'il tient dans un registre.
- Tout appel C empile un résultat, même les `void`: faites-lui `drop`.
  Les résultats `int` demandent `sign-extend`.
- Les chargeurs paresseux sont `: nom r| ...source... | evaluate ;`,
  donc le source ne doit pas contenir `|`. Ils finissent par
  `gfx definitions` pour que les mots de l'utilisateur atterrissent
  dans le vocabulaire `gfx` et ne soient pas masqués par des noms de la
  bibliothèque (`px`...).
- `do` tourne ~65k fois quand le compte est 0: utilisez `?do`. `roll`,
  `0>`, `2constant`, `within` n'existent pas. Mais `?do` ne saute
  proprement que quand `start = limit` (un compte de 0); `start > limit`
  n'est pas un saut sûr et peut s'emballer (vu avec
  `limit start dup * ?do`, où `start` est une valeur au carré qui peut
  dépasser `limit`) ou corrompre la mémoire au lieu de ne rien faire:
  gardez explicitement (`start limit < if ... then`) chaque fois que
  start peut légitimement dépasser limit, ne comptez pas sur `?do` pour
  ce cas.
- Une locale `{ }` portant le même nom qu'un mot intégré (par exemple
  `{ pat trk anchor from to }`) le masque silencieusement pour le reste
  de ce mot: `from 1+ to et-c` empile alors simplement deux nombres au
  lieu d'affecter, sans aucune erreur (`et-c` garde tranquillement son
  ancienne valeur). Trouvé dans `examples/music/gfx_pianoroll.fs` (une
  locale appelée `to` cassait son propre `to et-c`, si bien qu'un geste
  de glisser pour allonger une note tenue l'allongeait toujours jusqu'à
  la colonne 0). Évitez les noms de mots courants (`to`, `over`, `n`,
  ...) pour des locales; quand un mot se comporte mal sans aucune
  erreur, comparez d'abord sa propre liste de locales avec la liste des
  mots.
- Web: les corps de `JSWORD:` vivent aussi dans un bloc `r|`, donc pas
  de `||` dans le JS. `flip` doit faire `yield` (il attend
  requestAnimationFrame). `bye` sur la version web lève
  `objects[op] is not a function` (déjà vrai pour le `terminal.html`
  d'origine), donc la page est inerte ensuite: la page du casse-briques
  montre un bouton « Play again » qui recharge.
- Les vrais événements de souris sont convertis en pixels logiques par
  `SDL_RenderSetLogicalSize`; les injectés (`SDL_PushEvent`) ne le sont
  pas. `pressed?` lit l'état une fois par `events`, donc un toucher plus
  court qu'une image est manqué sous POSIX (la version web l'attrape
  aussi).
- Un mot de votre cru nommé comme un mot sdl2 (`draw`, `text`, `box`,
  `line`, `step`...) le masque pour le code défini après, et `sdl2`
  vient en premier dans l'ordre de recherche, donc vos appels ultérieurs
  au nom exécutent celui de sdl2: sur les démarrages en matériel nu
  `draw` (images, `img x y --`) donnait « stack underflow » dans
  gfx_mouse_test.fs alors que POSIX allait bien. Utilisez `paint`,
  `render`... pour les vôtres.
- Astuces de test: `SDL_RenderReadPixels` pour vérifier des pixels,
  `SDL_PushEvent` pour simuler des entrées, Xvfb + `xdotool` pour un
  vrai pointeur, Chrome sans écran par CDP pour la page web (il faut
  http, pas `file://`: `cd out/web && python3 -m http.server`).
- `[char]` n'existe qu'en compilation: bien dans une définition `:`,
  mais utilisé directement (par exemple dans un
  `create ... [char] C , ...` de niveau supérieur) il lève un
  sous-dépassement de pile silencieux sans message. Utilisez le simple
  `char` hors définition.
- Une fois que `sdl2` (et `sdl2-mixer`, ...) ont fini de se charger,
  `posix` n'est plus dans l'ordre de recherche du code qui suit (les
  `previous` du chargeur le retirent): un exemple simple qui veut
  `sysfunc`/`sofunc` directement (par exemple pour son propre
  `mkstemps`) a besoin de son propre `also posix` d'abord, comme le fait
  en interne le chargeur de `sdl2_abc.fs`. **Danger**: ce `also posix`
  reste en vigueur pour le reste du fichier et peut décaler l'ordre de
  recherche assez pour qu'un mot ultérieur de votre cru portant un nom
  courant (`remember`, ...) soit masqué par un mot sans rapport déjà
  défini dans `forth`/`internals` (par exemple `common/filetools.fs` a
  son propre `remember`, pour `rm`/`reset`). Appeler le mauvais mot
  corrompt silencieusement l'état au lieu de lever une erreur normale,
  et le symptôme est un simple « Error including » sans message, depuis
  l'endroit où la pile ou la mémoire corrompue est touchée ensuite, pas
  depuis le vrai site d'appel (`ports/posix/faults.h` convertit aussi un
  vrai SIGSEGV/SIGBUS/SIGFPE/SIGINT en la même exception silencieuse,
  donc vérifiez d'abord avec `gdb -batch -ex run -ex bt`: une sortie
  propre du processus, pas un signal attrapé, désigne exactement ce
  cas). Trouvé une fois dans `examples/music/gfx_pianoroll.fs` (son
  propre `remember` entrait ainsi en collision, visible seulement quand
  l'application était lancée depuis un dossier où l'ordre d'évaluation
  l'exposait), la correction fut de renommer le mot (`key-remember`).
  Donnez à tout mot défini après `also posix` un nom qui a peu de
  chances d'exister déjà (ou vérifiez avec `see`/un vocabulaire neuf).
  Mieux : terminez la partie qui en a besoin par `previous`. `posix` se
  poursuit dans `forth`, donc en tête de l'ordre il cache aussi les mots
  de `gfx` derrière tout mot du même nom dans `forth`. Revu le
  2026-12-05 : le piano roll lancé depuis `ui_live.fs` trouvait le `run`
  de ui_live au lieu du sien, et Run relançait tout le texte sans fin
  (pas de fenêtre, un processeur à 100 %). Les deux parties posix du
  piano roll finissent maintenant par `previous`.
- Tester avec Xvfb + `xdotool`: `xdotool mousemove --window <id> x y`
  est relatif à la fenêtre et insensible à sa position à l'écran,
  contrairement aux coordonnées de la racine avec `import -window root`
  (une fenêtre n'est pas toujours en 0,0: vérifiez avec
  `xdotool getwindowgeometry`). Un `click` (appui+relâchement en un
  appel) peut être plus rapide qu'une image et manqué; un
  `mousedown`/`sleep 0.2`/`mouseup` séparés, avec le pointeur déjà posé
  un instant avant, est fiable. Une capture prise juste après un clic
  peut montrer l'image d'avant le clic (retard de redessin): refaites la
  capture, ou vérifiez les effets de bord (un fichier audio enregistré
  qui grossit, un fichier de test écrit) au lieu de croire une seule
  image.

## Autres pièges et astuces de test

- Trouvé en portant eForth Windows et les éditeurs (2026-10): un `if`,
  `begin` ou `do` au niveau supérieur (hors définition) ne marche pas,
  sans erreur: `s" --x" option? if false to flag then` exécutait sa
  partie `then` à chaque fois, ce qui coupait silencieusement
  l'animation de `gfx_2048.fs`. Mettez-le dans un mot. `<# #s #>` prend
  un double, comme en ANS depuis 2026.10.27.2 (il prenait une cellule
  avant, comme dans eForth): écrivez `n 0 <# #s #>`, ou `s>d` pour un
  nombre signé. `include` est relatif au fichier qui inclut, pas au
  dossier de travail. `b@` et `b!` dans `ed`/`writhdeck` prennent une
  position dans le texte, pas une adresse. `ms-ticks 1 or rand-seed !`
  initialise `random` ( n -- r ); `rnd` n'existe pas.
- Regardez la vraie chose: cette machine peut avoir un affichage X
  (`echo $DISPLAY`). Lancez le programme, `xdotool windowfocus`, appuyez
  sur une touche avec `keydown`, un court `sleep`, `keyup`
  (`xdotool key` est plus rapide qu'une image et manqué par `pressed?`),
  et `import -window $(xdotool search --name TITRE | head -1) shot.png`.
  Une copie ralentie d'une animation (3 s au lieu de 0,2 s) la rend
  visible sur les captures. Ne faites pas `pkill -f` d'un motif qui
  apparaît dans votre propre ligne de commande.
- Un Makefile qui vérifie les résultats:
  `examples/utils/inference/Makefile` lance des scénarios, affiche les
  faits et cherche avec grep ceux attendus (`-> OK` ou `-> FAIL`).
  Retirez les `\r` de la sortie de lugforth avant de faire le grep.

- Pièges du web (ports/web) rencontrés le 2026-10-22, plus les suivants
  (clavier d'un téléphone): un corps de JSWORD ne doit pas déclarer une
  variable nommée `sp` (elle masque le pointeur de pile: le mot
  s'exécute mais ne dépile pas ses arguments);
  `[defined] x [if] ... [then]` à l'intérieur d'une définition en
  deux-points casse l'interpréteur web (enveloppez des définitions
  entières au niveau supérieur); un source JS avec un caractère non
  ASCII littéral est lu en Windows-1252 quand la page n'a pas de
  `<meta charset>` et que le serveur n'en envoie pas (utilisez `'​'`);
  un gestionnaire `keypress` qui appelle preventDefault sur un téléphone
  empêche le champ de texte caché de recevoir le caractère. Testez la
  page web avec Chromium sans écran par CDP
  (`chromium --headless=new --remote-debugging-port`, `websockets` en
  python, `Input.dispatchKeyEvent`,
  `Emulation.setDeviceMetricsOverride mobile`), après `ninja web` et
  depuis `out/web`.

- Une page sans `<meta charset>` servie sans encodage lit un source JS
  en Windows-1252: aucun caractère non ASCII littéral dans les sources
  web.
- Sur un téléphone, un clavier qui recouvre la page laisse la dernière
  ligne inaccessible s'il n'y a rien en dessous: ajoutez un remplissage
  sous le texte (`context.KeepInView`).
- Ne faites pas `pkill -f` d'un motif qui apparaît dans votre propre
  ligne de commande (cela tue le shell); listez les processus avec `ps`
  et tuez par PID.

## Nouveaux ports de plateformes (ports/gba): pièges de la chaîne de démarrage

Détail complet dans `ports/gba/README.md`; en bref, puisque cela vaut
pour le `builtins.h`/`platform.fs`/fichier `.fs` de la chaîne de
démarrage de toute nouvelle plateforme, pas seulement GBA:

- Un mot compilé dans `internals` (par
  `also internals definitions ... previous`) au lieu de `forth` (par
  `forth definitions internals ... forth`, un nom de vocabulaire nu
  étant un changement d'ordre de recherche, pas un changement de cible
  de compilation) disparaît quand `internals` sort de l'ordre de
  recherche: `' default-type` (ou autre) ne trouve alors silencieusement
  rien, et l'erreur « not found » est elle-même impossible à afficher à
  ce moment-là, puisque `type` est justement le mot pas encore lié.
  `ports/pico-ice/platform.fs` le fait bien; copiez son idiome exact
  pour la mise en place des E/S d'une nouvelle plateforme.
- Un commentaire `\` placé *avant* la première ligne `needs` d'un
  fichier **d'entrée** de la chaîne de démarrage n'est pas sûr: `\` et
  `(` sont eux-mêmes définis par `phase1.fs`, pas disponibles avant son
  `needs`, et (contrairement à l'en-tête `\ Copyright ...` de tous les
  autres fichiers) un commentaire autre que Copyright n'y est pas retiré
  par `tools/importation.py`, donc il atterrit dans le texte de
  démarrage final avant même que la gestion des commentaires existe.
- Chaque plateforme doit définir `ok` elle-même
  (`internals : ok ." <bannière>" raw-ok ; forth`, comme
  `ports/posix/posix.fs`/`ports/pico-ice/platform.fs`); il n'y a aucun
  défaut dans `common/*.fs`. Le dernier acte de `common/fini.fs` est
  d'`execute` le xt que `autoboot.fs` laisse sur la pile, puis d'évaluer
  le mot nu `ok` — oublier de le définir veut dire que `' ok` dans un
  `autoboot.fs` minimal ne trouve rien, un autre plantage silencieux.
- Les trois symptômes ci-dessus sont le *même* `SIGSEGV` silencieux,
  sans texte d'erreur, parce que ce qui manque est, transitivement,
  `type`. Si une chaîne de démarrage écrite de zéro plante sans aucune
  sortie, soupçonnez l'un d'eux avant toute autre chose;
  `gdb -batch -ex run -ex bt` montrera juste un cadre générique
  `forth_run`/`TIER0_OPCODE_LIST` dans les deux cas, pas la vraie cause.
- **Celui qui a vraiment cassé du vrai matériel** (les quatre ci-dessus
  n'ont touché que le simulateur POSIX): un `crt0.s` écrit à la main
  pour une nouvelle cible en matériel nu doit copier `.data` de son
  image ROM/flash vers son adresse d'exécution en RAM, pas seulement
  mettre `.bss` à zéro. `.data` est l'endroit où peut vivre l'état
  interne d'une bibliothèque C — avec newlib, `_impure_ptr` et tout ce
  qu'il désigne (errno, la comptabilité de malloc) — et sauter la copie
  laisse ce pointeur désigner les déchets qui se trouvaient déjà en RAM.
  Rien ici n'appelle newlib directement, mais quelque chose dans la mise
  en place de `forth_init()` le fait apparemment, et le résultat fut une
  écriture sauvage par ce pointeur de déchets, atterrissant dans la RAM
  vidéo: un vrai écran GBA/mgba restait uniformément blanc sans aucune
  sortie d'erreur, reproduit avec `forth_init()` seul, avant que le
  moindre texte Forth ne soit interprété. Correction standard, manquante
  ici jusqu'à sa découverte: ajouter les symboles
  `__data_load`/`__data_start`/`__data_end` au script d'édition de liens
  et une boucle de copie dans `crt0.s`, avant la mise à zéro de `.bss`.
  La section « Fixed, and confirmed booting » de `ports/gba/README.md` a
  toute la piste de la dichotomie. Séparément: un émulateur qui tourne
  bien plus lentement que le vrai matériel (ici, mgba dans un bac à
  sable partagé sans GPU) peut ressembler exactement à ce même bogue sur
  une capture prise trop tôt — laissez-lui du vrai temps d'horloge avant
  de conclure que l'écran est réellement bloqué.
- **Trouvé en portant `examples/games/gfx_roguelike.fs` vers
  `ports/gba/roguelike.fs`** (les locales `{ local }` et les chaînes
  booléennes de ce Forth ont deux autres arêtes vives, aucune propre à
  la GBA):
  - Une chaîne booléenne `and`/`or` de plus de deux termes a besoin d'un
    combinateur *par paire*, pas un par terme supplémentaire: combiner
    quatre indicateurs demande trois `and`/`or` en tout (par exemple
    `a b or  c d or  or`), pas deux. En écrire un de moins laisse un
    indicateur égaré sur la pile pour toujours — pas de plantage au site
    d'appel lui-même, juste une lente fuite de profondeur de pile qui
    déborde plus tard, arbitrairement loin, d'apparence sans rapport.
    Attrapé deux fois dans le même fichier (deux vérifications de bornes
    de la fenêtre, chacune un `and` de deux `or`), la pire des deux
    étant appelée sur chaque case visible de chaque image, débordant en
    quelques dizaines d'images sous la forme d'une erreur de bus.
  - Une `{ local }` déclarée **dans** un corps `do ... loop` n'est pas
    sûre: `common/locals.fs` implémente les locales avec `>r` sur la
    pile de retour, déroulée une seule fois, au `;` du *mot englobant*,
    pas une fois par itération — donc un corps de boucle qui en déclare
    une fuit une cellule de la pile de retour à chaque tour, corrompant
    silencieusement l'indice et la limite de la boucle, qui vivent sur
    cette même pile. Le `draw-bar` d'origine de
    `examples/games/gfx_roguelike.fs` l'évite en employant un mot
    `shade` à état au lieu d'une locale par itération dans sa boucle de
    cœurs; la correction en portant est soit la même (laisser la valeur
    sur la pile de données au lieu de la nommer), soit de factoriser le
    corps de boucle dans son propre mot, appelé une fois par itération,
    pour qu'il ait sa propre portée nettoyée à son propre `;`.
  - Aucun des deux bogues ne produit un plantage répétable dès le
    premier appel: il faut assez d'itérations pour faire déborder une
    pile, donc ils apparaissent comme un plantage après N images (N
    variant d'une exécution à l'autre, puisqu'il dépend d'un état
    accessoire comme la disposition de la carte) plutôt qu'immédiatement
    — trompeur si l'on s'attend à une reproduction déterministe. Une
    dichotomie avec des affichages `." CHECKPOINT" cr` entre les appels
    suspects (même technique que pour les cas de `SIGSEGV` silencieux
    ci-dessus) les trouve vite une fois qu'on sait chercher cette forme
    de bogue, pas seulement un mot manquant ou mal placé.
  - **Une fois correct, c'était injouablement lent: ~20 s par redessin
    sur un vrai mgba**, confirmé par l'utilisateur. Une boucle Forth par
    pixel (`gba-dot`/`tint`/`tile-pixel`, un aiguillage de mot
    interprété par pixel) convient pour une poignée de tuiles statiques
    (la démo de démarrage) mais pas pour plus de 30000 pixels par tour
    (toute la fenêtre de 30x18 tuiles du roguelike). Correction:
    déplacer seulement la boucle interne chaude — un blit de tuile, un
    remplissage de rectangle — dans du C compilé simple
    (`gba_blit_tile`/ `gba_fill_rect` dans `main.c`, deux nouveaux
    opcodes), en gardant tout ce qui est au-dessus (quoi dessiner,
    caméra, état du jeu) en Forth; `draw-tile-tinted`/`gba-box` de
    `platform.fs` ont gardé leurs noms et effets de pile exacts, donc
    rien de ce qui les appelait n'a changé. Leçon générale pour tout
    futur port sur un matériel aussi modeste: prévoyez que la boucle
    chaude de mélange de pixels/octets doive être du C, pas du Forth,
    dès qu'elle tourne par pixel à une résolution réelle — détail
    complet, avec les chiffres exacts, dans la section « Performance »
    de `ports/gba/README.md`.

## Pièges rencontrés avec writhdeck, la console et l'éditeur de ligne (2026-10)

- Un `|` n'importe où dans un bloc `r|` le termine, **un commentaire de
  pile aussi**: `( cp -- texture|0 )` dans `sdl2_console_ttf.fs` faisait
  bloquer tous les lugforth au démarrage (les tests de tous les ports se
  bloquaient, c'est le signe). Écrivez `texture or 0`. Pareil pour `)`
  dans un `( commentaire )`: le texte qui suit est compilé
  (`ERROR: ---- NOT FOUND!`).
- `>r ... r@` dans un mot qui a des `{ locales }` lit le cadre des
  locales: les résultats sont des déchets. Utilisez une locale ou une
  `value`.
- Des `{ locales }` dans un corps `if` / boucle cassent (écrites dans un
  conditionnel elles échouaient silencieusement: writhdeck
  n'enregistrait pas). Déclarez-les en haut du mot, même quand cela
  semble inoffensif.
- Il n'y a pas de `l@` (utilisez `sl@`, signé, ou `l!` pour écrire), pas
  de `defer@` (le xt d'un defer est `' nom >body @`), pas de `bytes`
  hors de `editor.fs`. `?do` avec start > limit s'emballe: gardez-le.
- Un mot tel que `: ttf-one ( i -- )` laisse une valeur sous son travail
  (l'original utilisait `dup`): remplacer sa première ligne doit garder
  la forme de la pile (un sous-dépassement -4 ne se voyait que comme
  `--gui: cannot open a window`).
- Les mots de `sdl2_console.fs` sont compilés par `eval-copy` à
  l'ouverture de la fenêtre, pas par la compilation: `ninja posix` ne
  les vérifie pas. Lancez
  `SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy out/posix/lugforth ports/posix/sdl2_console_tests.fs`
  après l'avoir modifié, et regardez une capture (Xvfb a besoin de
  `xdotool windowfocus` avant de taper).
- Le curseur de la console, une attente de touche qui interroge (`key?`)
  et tout état gardé seulement dans `con-key` se figent quand un
  programme interroge: gardez cet état dans un mot que `con-key` et
  `con-key?` appellent tous les deux (`blink-tick`).
- Python dans un heredoc: `\xc3` dans une chaîne normale devient le
  caractère U+00C3, pas un octet; écrivez les vrais caractères dans les
  sources Forth (UTF-8), et lisez et écrivez les fichiers avec
  `encoding='utf-8'`.
- `tools/words_reference.py` trouve les constantes avec une expression
  régulière sur la ligne de source: `11 35 os constant EAGAIN` (valeurs
  Linux et macOS) a son propre motif; une nouvelle façon d'écrire des
  constantes en demande un aussi, sinon les descriptions disparaissent
  silencieusement de `docs/en/12_WORDS.md`.

## Ajouter des mots

Une nouvelle fonction C cherchée par `sysfunc` va aussi dans la table de
`ports/posix/main.c` (version statique, voir PORTS.md).

Après avoir ajouté des mots à l'interpréteur, compilez
(`ninja posix web`) et lancez `python3 tools/words_reference.py`: il
interroge les vrais interpréteurs sur leurs mots et réécrit
`docs/en/12_WORDS.md` (descriptions tirées de `attic/oldsite/*.html`,
`tools/words_notes.py`, des commentaires de pile des sources; ajoutez
une note dans `words_notes.py` pour un mot qu'il laisse sans
description).

Écrivez l'explication d'un nouveau mot dans le source:
`: nom ( pile ) ( ce qu'il fait )` ou `: nom ( pile )   \ ce qu'il fait`
sur la même ligne, ou des lignes `\` juste au-dessus de la définition.
`words_reference.py` les prend (pas depuis les fichiers `*sdl2*` ni
`_tests.fs`). Les aides qui ont un préfixe commun (`le-`, `pg-`, `hist`,
`pool`) reçoivent une note par famille (`PREFIX_NOTES` dans
`words_reference.py`). Les mots de `sdl2` sont écrits à la main dans
`docs/en/09_GFX-words.md` (`docs/en/07_GFX.md` est la visite guidée,
`docs/en/08_GFX-web.md` la version web): ajoutez-y une ligne quand un mot
court est ajouté dans l'un des trois `sdl2.fs`.

## Couches (common/layers.fs)

- Un `lugforth` lancé seul démarre sans la couche `lugforth`: un test
  qui tape à l'invite (tests pty, `echo ... | lugforth` dans un BUILD)
  envoie d'abord `layers-all`, sinon `use`, `internals`, `posix`... sont
  introuvables. Un fichier donné en ligne de commande et `-e` gardent
  toutes les couches.
- Deux programmes écrivent `lugforth.ini` (la fenêtre console, `desk`):
  chacun garde les lignes qui ne sont pas à lui. Un troisième doit faire
  de même. Le `lugforth.ini` de la clé EFI (`ports/efi/sound_ini.fs`)
  est un fichier à part, d'une autre plateforme.
- Ouvrir un fichier au nom vide échoue sous Linux, pas sous DOS: testez
  la longueur avant `open-file`.
- Les variables locales `{ }` n'ont pas de forme `|`: `{ | a }` prend `|`
  pour un nom et consomme la pile. `common/utils.fs` est chargé avant
  qu'elles existent.
- Un nouveau mot qui n'est pas standard va dans une couche: ajoutez son
  nom à une liste `layer{ ... }layer` de `common/layers.fs`, sinon
  `common/layers_tests.fs` échoue (« not standard, in forth »).
- Un chargeur gardé en chaîne évalue son texte avec
  `['] evaluate with-layers`, pas `evaluate`: à une invite sans elles son
  `only forth also posix` ne trouverait ni `posix` ni `{`.
- Un mot d'`internals` est vu par toute source qui dit `also internals`
  (les éditeurs, la console): une aide nommée `count-words` y cachait
  celle de writhdeck et cassait ses tests. Les aides de layers.fs
  s'appellent `lay-...`.
- `layer{` déplace tous les mots d'un nom; fait du plus récent au plus
  ancien, l'ancien `+to` se retrouvait au-dessus et cachait le nouveau.
  Il déplace maintenant le plus ancien d'abord.

## Pièges Forth rencontrés encore et encore

- `b@` dans l'éditeur prend une *position dans le texte*, pas une
  adresse.
- `{ locales }` dans un corps de conditionnelle ou de boucle cassent:
  déclarez-les en haut du mot.
- Un `|` dans un bloc `r|` le termine. `[char]` seulement dans les
  définitions. `?do` avec start > limit s'emballe.
- Un « Error including: file » silencieux est une exception quelque
  part: dichotomie avec un fichier brouillon contenant des affichages
  `.`.

- Un opcode utilisé par un fichier Forth partagé doit exister dans
  chaque `main*.c` qui le charge: l'application Android a sa propre
  liste (ports/android/app/native/main_android.cpp). `host-mac?`
  (utilisé dans ports/posix/posix.fs) y manquait dans la v0.5.0 et la
  console SDL2 restait noire, sans message ; `host-haiku?` y a manqué à
  son tour dans la 2026.11.28.1. Les opcodes sur le système sont
  désormais partagés (`HOST_OPCODE_LIST`, ports/posix/host.h) : mettez-y
  les nouveaux. Pour un autre opcode, ajoutez-le aux deux `main`, et
  essayez l'APK sur un téléphone (`adb logcat` ne montre rien du côté
  Forth).
- Un nombre ou un décalage tiré d'un en-tête système ne s'écrit pas dans
  un `.fs` : `sysconst` / `host:` (posix.fs) et une ligne dans
  ports/posix/host.h. Le décalage de `c_cc` écrit à la main valait 16 là
  où glibc a 17, sans que personne le voie pendant des mois.

- Une bibliothèque partagée par plusieurs jeux
  (`examples/graphics/gfx_spr.fs`) ne doit pas prendre de noms courts
  qu'un jeu peut définir: `cell` (un mot de `gfx_tetris.fs`) changeait
  au milieu du fichier de tests et les rectangles d'un sprite tombaient
  sur sa grille; ses valeurs auxiliaires sont préfixées `sp-`. Écrire
  `1 cells` et non `cell`.
- Sur le web, `color`, `box` et les autres mots de dessin ne sont les
  vrais qu'après `sdl2`. Un fichier chargé en premier par
  `?run=a.fs,b.fs` qui les utilise sans `sdl2` recevait les versions du
  graphisme de la console, qui appellent `evaluate` à chaque fois: la
  page mourait après une cinquantaine d'appels avec
  `TypeError: objects[op] is not a function` et le Forth n'affichait
  rien. Mettre `sdl2` en tête d'une telle bibliothèque.
- Un commentaire `( ... )` doit finir sur la ligne où il commence: dans
  un fichier inclus la ligne suivante est lue comme du code
  (`STACK UNDERFLOW` ou `NOT FOUND` sur un mot du commentaire). Un `)`
  à l'intérieur, même dans `(tx,ty)`, le termine aussi.
- En mode interprétation `s"` utilise l'espace après `here`: ranger des
  lignes de texte l'une après l'autre avec `here r@ cmove ... allot`
  laisse des trous entre elles; copier dans un tampon avec un pointeur
  qui avance (`lr-row` dans `gfx_loderunner.fs`).
## Mots web dans les fichiers Forth (2026-11-28)

* Un accent grave dans un *commentaire* de tout fichier Forth que charge
  le démarrage web (un `~` dans un fichier à blocs `r~`) casse aussi
  toutes les pages: tout le démarrage est une chaîne à gabarit JS.
  `common/layers.fs` en avait jusqu'à son arrivée sur le web
  (2026.12.04.14). Vérifier avec `node --check out/web/lugforth.js`.
* Une chaîne de chargeur compilée à la demande (`gfx-tic80`,
  `abc-parser`) l'est après ce que l'utilisateur a chargé: un mot qu'il
  a redéfini dans forth est celui qu'elle prend. `common/testing.fs`
  définit son propre `>in`, et le `\` de tic80 lisait le mauvais dans
  les tests (-9). Préférer des mots que personne ne redéfinit (`10
  parse` plutôt que `source >in`).
* Un `|` dans un *commentaire Forth* à l'intérieur d'une chaîne de
  chargeur `r|` la termine aussi (`( a n -- xt|0 )` dans
  common/tic80.fs): sous POSIX la suite est lue comme du code, sur le
  web la page reste blanche avec `objects[op] is not a function`. Vérifier
  que la chaîne ne contient pas de `|`.
* Un commentaire `( ... )` finit à la première `)`: un `(0)` imbriqué
  laisse la suite comme du code (common/tic80.fs s'arrêtait sur STACK
  UNDERFLOW au chargement). Sur le web, une chaîne `r|` coupée trop tôt
  affiche `ERROR: | NOT FOUND!` à l'invite (sdl2.fs: `||` dans son JS).
  Les mots du web diffèrent: pas d'`allocate`, pas de fichiers (`r/o`),
  et `0>=` n'existe nulle part.
* Le corps d'un `JSWORD:` commence à la ligne qui suit ses arguments:
  sur la même ligne il est lu comme un argument et le mot ne fait rien.
* Dans un chargeur paresseux (`: nom r| ... | evaluate ;`) le JavaScript
  ne peut pas non plus contenir de `|` (`||`, `|0`), et un `previous` de
  trop laisse un ordre de recherche vide: la page s'arrête avec
  `objects[op] is not a function`.
* `fuse_web.js` réécrit le C des opcodes par des règles de texte
  ordonnées: une règle générale placée avant cache une règle précise.
  `rshift` gardait ainsi le signe jusqu'à la 2026.11.28.14 (`-1 u.`
  arrêtait la page).
* Les cellules ont 32 bits et les résultats de `m*/` 64: ce qui passe en
  posix (64 et 128) peut déborder. Comparer les mêmes entrées sur les
  deux.

## `include` web d'un fichier d'un autre dossier (2026-11-29)

La version web copie les programmes à plat à côté de la page, et le site
les sert dans un sous-dossier : `include ../nom.fs` demandait au serveur
un dossier au-dessus. `included` (ports/web/utils.fs) cherche maintenant
un tel nom à côté de la page, par sa dernière partie. Un essai avec
`out/web` comme racine du serveur le cache (`/../x` devient `/x`) :
servir `out/` et ouvrir `/web/terminal.html`.

## Appels C et flottants (2026-11-30)

`CALL0`..`CALL15` (common/calls.h) passent des cells, donc des registres
entiers : une fonction C qui prend un `float` ou un `double` par valeur
reçoit n'importe quoi. Lier la forme à pointeur (`glUniform4fv`,
`glClearBufferfv`) ou écrire un relais en C.
Dans un chargeur `r|`, des locales `{: a | b :}` ferment le bloc à la
barre, et le démarrage tourne alors en boucle.

Une locale nommée `i` ou `j` masque l'indice d'une boucle `do` du même
mot : `3 0 do ... i ... loop` lit alors la locale, sans erreur.

DMA du BCM2835 (le son du Pi) : un canal recopie le NEXTCONBK d'un bloc
de contrôle quand il le charge ; chaîner le suivant en mémoire pendant
qu'il joue ne fait rien, et la chaîne s'arrête là. Chaîner avant le
départ.

## Flottants : les tests flottants de la suite Forth 2012 (2026-12-23)

`ninja forth2012` lance aussi `src/fp/` de la suite, par
`tools/forth2012_fp.fs` (en Forth, comme le veut `tools/` ;
`paranoia.4th` est laissé de côté, il cherche pendant des minutes avec
des flottants simples). Les lancer à la main a trouvé, et 2026.12.23.8 a
corrigé :

- `environment?` ne répondait pas à `FLOATING`, `FLOATING-EXT`,
  `FLOATING-STACK` ni `MAX-FLOAT` : `ttester.fs` croyait qu'il n'y avait
  pas de flottants et sautait ses propres vérifications flottantes. Un
  fichier de tests peut passer en ne vérifiant rien.
- Un littéral avec un `+` (`+0e`, `+1.5e`) n'était pas un nombre.
- `>FLOAT` répondait vrai pour `.`, `E`, `+`, `-` et `9 ` (un blanc à
  la fin). Seul un texte de blancs vaut 0 ; un blanc ailleurs en fait un
  non-flottant. Un signe seul peut commencer l'exposant (`2-1` vaut 0.2),
  et `d D` sont des exposants comme `e E`.
- `F~` avec 0 compare les bits : `+0` et `-0` diffèrent, un NaN est égal
  à lui-même.
- `fconvert` mettait les chiffres à l'échelle en flottants simples, un
  produit par `0.1f` par chiffre : `3.14159265e` était faux de 2 ulp,
  `1e-30` de 8. Il les rassemble et les met à l'échelle dans un double,
  puis arrondit une fois. Le même lecteur existe trois fois : `fconvert`
  dans `common/core.h`, `fconvert` dans `ports/rust/dict.rs`, `FConvert`
  dans `ports/web/web.template.js` : changer les trois ensemble.
- `DF@ DF! DFLOAT+ DFLOATS DFALIGN DFALIGNED DFFIELD:` et `REPRESENT`
  manquaient. `DF@` et `DF!` sont en Forth dans `common/ansi_compat.fs`,
  construits à partir des bits en arithmétique 32 bits seulement, pour
  que le build web (cellules de 32 bits) passe par le même code ;
  vérifiés contre le C sur 20 000 valeurs. `REPRESENT` donne 7 chiffres
  exacts, puis des zéros : l'entier de 8 ou 9 chiffres fait dans un
  flottant simple est déjà faux.

Trois échecs restent, écrits dans `tools/forth2012_fp.fs`, tous dus aux
flottants simples : `d>f f>d` sur 52 bits, `1.00005E` lu 1.0000499, et
`1.00000005960464477550e0`, à 1e-19 au-dessus d'une égalité entre deux
simples : le double où il est lu tombe sur l'égalité, qui va au pair.
gforth (des doubles) passe les trois.

## C : un débordement signé est indéfini, Forth fait le tour (2026-12-23)

`+ - * negate lshift` et `+loop` débordent exprès (Forth calcule modulo
2^cellule), et en C c'est un comportement indéfini : clang et gcc font
le tour aujourd'hui, mais peuvent supprimer un test qu'ils croient
toujours vrai. Le noyau est compilé avec `-fwrapv` (`configure.py`, les
Makefile de dos, efi, rpi, tic80, les scripts Android ; même vitesse,
mesurée). Les builds gba, pico et esp32 viennent de leurs SDK et ne l'ont
pas encore. UBSan (`-fsanitize=address,undefined`, puis
`common/all_tests.fs`) ne trouve plus que ce qui est voulu : la division
par zéro (SIGFPE devient un `throw`), les cellules mal alignées des
tests de fautes, `F>S` d'un infini.

## FROUND : une égalité va à l'entier pair (2026-12-23)

`FROUND` arrondit au plus proche, et le 12.3.2 de la norme dit lequel de
deux entiers aussi proches : celui dont le dernier bit est zéro, donc
`2.5e` donne `2e`, `3.5e` `4e`, `-2.5e` `-2e` (gforth fait de même).
Jusqu'à 2026.12.23.5 c'était `0.5e f+ floor` : 2.5e donnait 3e, et
0.49999997e donnait 1e (la somme s'arrondit à 1). Les tests Forth 2012
ne l'ont pas vu : `ninja forth2012` ne lançait pas alors `src/fp/`, et
`ak-fp-test.fth` y butait sur `df!` bien avant ses lignes `FROUND`,
dont le cas `2.5E` est de toute façon en commentaire. La calculatrice de `examples/utils/rpn` garde une
moitié qui s'éloigne de zéro, comme les calculatrices, dans son propre
`f-round`.

## AppImage : une bibliothèque embarquée a ses dépendances (2026-12-01)

L'AppImage contenait les bibliothèques SDL2 de Debian 10 mais pas ce
qu'elles demandent : `libSDL2` réclame `libsndio.so.7.0`, absente
d'Ubuntu, donc `dlopen` échouait, `--gui` abandonnait et le test du
catalogue appimage.github.io ne voyait aucune fenêtre.
`tools/make_appimage.sh --bundle` suit maintenant les entrées `NEEDED`,
en laissant à l'hôte ce que liste `tools/appimage_excludelist`. Le
catalogue lance le fichier sans argument, sans terminal et sans réseau.
Pour imiter sur ce PC une bibliothèque absente, sous Xvfb :

    APPIMAGE_EXTRACT_AND_RUN=1 bwrap --dev-bind / / \
      --ro-bind /dev/null /usr/lib/x86_64-linux-gnu/libsndio.so.7.2 \
      ./nom.AppImage </dev/null >log 2>&1

## Un mot lié au boot doit exister sur la plus vieille glibc (2026-12-01)

`pthreads.fs`, chargé au démarrage, cherchait `pthread_create` avec
`dlsym`. Avant glibc 2.34 il est dans `libpthread`, que la compilation
de release (Debian 10, `-ldl` seul) ne lie pas : le démarrage échouait
et les tests du workflow de release restaient bloqués jusqu'au délai.
Sur un PC récent tout passait. Charger d'abord la bibliothèque (`dlopen`
avec `RTLD_GLOBAL`), et lancer le workflow de release à la main (il ne
publie rien sans tag) avant de poser un tag.

## readdir sur un Mac Intel : dlsym donne l'ancien (2026-12-18)

Sous macOS x86-64, `dlsym("readdir")` donne le readdir de l'ancien
dirent à inode de 32 bits, alors que le compilateur C (`offsetof` dans
`ports/posix/host.h`) décrit celui à inode de 64 bits, lu par
`readdir$INODE64` : `d_name` était lu au mauvais endroit, la complétion
des fichiers et les menus de la console ne trouvaient rien (cinq tests
de `lineedit_tests.fs` échouaient sur un iMac Intel). Le CI tourne sur
Apple silicon, qui n'a que le nouveau. `posix.fs` prend
`opendir$INODE64` et `readdir$INODE64` quand ils existent (`inode64`).
Toute autre fonction d'une structure qui a changé (`stat`, `fstat`)
demandera la même chose si elle est un jour liée avec `dlsym`.

Les autres tests de `ninja posix` qui échouaient sur ce Mac : tout
binaire de macOS est indépendant de sa position, donc `restore` refuse
l'image d'un autre lancement, comme sous Termux (`ports/posix/BUILD`
l'attend là aussi) ; macOS n'a pas `timeout` (GNU), que
`tools/lib_zip_test.fs` n'emploie plus que s'il existe ; et `lugforth`
et `lugforth-mini` lancent `ansi_compat_tests.fs` en même temps dans le
même dossier, donc ses fichiers temporaires portent le nom de `here`
(`tmp-name`), qui diffère de l'un à l'autre : une VM lente a montré la
course.

## Tactile sur le web: le pointeur reste, une table de touches se périme (2026-12-04)

Un doigt qui quitte la vitre laisse le pointeur à sa dernière place
(`mouse-x`, `mouse-y`): un jeu qui tourne selon la distance de la souris
au milieu (le Raycaster) continue de tourner. Les pages tactiles
coupent cela au départ (`LugTouch.tap`). Autres limites rencontrées: un
toucher n'a pas de bouton droit (Démineur: une bascule FLAG qui change
le toucher en `down[253]` avant que le jeu le voie), et un levier doit
envoyer les touches qui marchent toujours (flèches, `,` `.`), pas
celles que le joueur a pu changer. Une table « était appuyée au dernier
regard » pour `just` se périme si elle n'est mise à jour que là où les
touches sont lues: une touche relâchée dans un autre état est manquée
à l'appui suivant. Prendre l'instantané de toutes les touches à la fin
de chaque image (`lr-snap`), et lire une fois par pas un drapeau
(`cr-tap`) pour un clic commencé dans un autre état.

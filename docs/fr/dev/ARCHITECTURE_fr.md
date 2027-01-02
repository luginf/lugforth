# Architecture, compilation et tests

*Traduction française de
[docs/en/dev/ARCHITECTURE.md](../../en/dev/ARCHITECTURE.md) (l'anglais
fait foi).*

Comment l'interpréteur est construit et testé. Fait partie des notes
pour les développeurs (et pour Claude): voir [README.md](README_fr.md).

## Vue d'ensemble

µEforth est une implémentation de Forth inspirée d'EForth, amorcée à
partir d'un noyau C minimaliste. Elle vise plusieurs plateformes:
POSIX/Linux, ESP32 (Arduino), pico-ice, Web (WASM/JS) et Windows.

[12_WORDS.md](../../en/12_WORDS.md) est une référence générée des mots du
vocabulaire `forth` et des autres vocabulaires
Linux/web, avec effets de pile et descriptions quand ils sont connus
(`tools/words_reference.py`, relancez-le après avoir ajouté des mots).
Les mots SDL2 ont leur propre référence,
[docs/en/09_GFX-words.md](../09_GFX-words_fr.md).

## Système de compilation

La compilation se fait en deux temps: `configure.py` génère
`build.ninja`, puis `ninja` compile.

```sh
./configure.py        # détecte les outils, génère build.ninja
ninja                 # compile toutes les plateformes activées

./configure.py -f     # configuration rapide, exclut les composants lents (web, windows)
```

Cibles par plateforme:
```sh
ninja posix
ninja esp32
ninja pico-ice
ninja win32
ninja win64
ninja web
ninja install         # installe la version posix dans /usr/bin/lugforth
```

Cibles de flashage ESP32: `ninja esp32-flash`, `ninja esp32s2-flash`,
`ninja esp32s3-flash`, `ninja esp32c3-flash`, `ninja esp32cam-flash`.
Mettez `PORT=com3` etc. pour choisir la carte.

Paquets nécessaires: `sudo apt install ninja-build clang
gcc-arm-none-eabi` (les outils arm sont nécessaires pour pico-ice;
nodejs pour le web). Sous Linux les builds posix prennent `clang++`
s'il est là, `g++` sinon: le noyau compilé par g++ est 10 à 40 % plus
lent (mesuré avec g++ 14 et clang 18 sur x86-64; 2 à 3 fois plus lent
avant le 2026-12-11, voir `PITFALLS.md`). Les builds statiques restent
faits par `musl-gcc`.

## Fabriquer les manuels (Markdown et PDF)

Les sources sont les chapitres, `docs/en/NN_NOM.md` et
`docs/fr/NN_NOM_fr.md`, dans l'ordre de `docs/CHAPTERS`. Les fichiers de
`docs/en/dev/` et `docs/fr/dev/`, celui-ci compris, ne sont pas des
chapitres : ils restent sur GitHub et ne sont dans aucun manuel.

1. La liste des mots, après en avoir ajouté ou décrit un (l'outil
   interroge les interpréteurs construits, celui du web aussi, d'où
   node) :

   ```
   ninja posix web
   python3 tools/words_reference.py
   ```

   Il nomme les mots de `tools/words_fr.txt` dont le français manque ou
   n'est plus à jour, avec le nombre à y écrire.
2. `MANUAL.md` et `MANUAL_fr.md`, après tout changement d'un chapitre
   (`ninja posix` échoue quand ils ne sont pas à jour) :

   ```
   out/posix/lugforth -e include tools/make_manual.fs -e make-manuals bye
   ```

3. Les deux PDF, `docs/lugforth_manual.pdf` et
   `docs/lugforth_manuel.pdf` (git les ignore, chaque publication les
   contient) :

   ```
   sh tools/make_pdf.sh
   sh tools/make_pdf.sh --fr
   ```

Le PDF demande `pandoc`, les polices DejaVu et un moteur LaTeX :

- [Tectonic](https://tectonic-typesetting.github.io/), un seul programme
  à mettre dans le `PATH`. Il va chercher les paquets LaTeX nécessaires
  la première fois (quelques minutes, avec le réseau), puis les garde
  dans son cache.
- ou `xelatex`, comme le fait la publication sur GitHub : sous Debian et
  Ubuntu, `apt install pandoc texlive-xetex texlive-latex-recommended
  texlive-latex-extra lmodern fonts-dejavu`.

`xelatex` est pris quand les deux sont là ;
`PDF_ENGINE=/chemin/vers/tectonic` permet de choisir. `pdflatex` ne
convient pas : le manuel utilise les polices du système et des
caractères absents de ses tables.

L'apparence est dans deux fichiers. `tools/pdf_header.tex` contient les
couleurs (les lignes `\definecolor` du début), les bandeaux, les titres
et les cadres de code. `tools/pdf_style.lua` écrit la couverture, le
sommaire et les tableaux avec ces commandes. Pour voir le LaTeX
lui-même, donner un nom qui finit par `.tex` :
`sh tools/make_pdf.sh --fr /tmp/manuel.tex`.

## Tests

Les tests s'exécutent pendant la compilation de la plateforme (par
exemple `ninja posix` compile et lance tous les tests POSIX). Il n'y a
pas de commande de test séparée.

Pour lancer les tests à la main après la compilation:
```sh
out/posix/lugforth common/all_tests.fs   # lance tous les tests communs
out/posix/lugforth common/base_tests.fs  # lance un seul fichier de test
```

Chaque fichier de test `common/*_tests.fs` définit des mots préfixés par
`test-`. Le cadre de test (`common/testing.fs`) découvre et lance tous
les mots `test-*` du vocabulaire courant avec `run-tests`. Mots
d'assertion principaux: `=assert`, `assert`, `<assert`, `>assert`.

## Architecture

### Noyau C + amorçage Forth

Le système est un interpréteur à code enfilé écrit en C avec des
extensions propres à chaque plateforme, amorcé par des sources Forth
compilées dans le binaire sous forme d'en-têtes C.

**Couche C** (`common/`):
- `primitives.h` — les types des cellules, les macros C (PUSH, DROP, DUP,
  PARK/UNPARK, THROWIT) et toutes les primitives, en cinq listes : le
  noyau (niveau 0), niveau 1, niveau 2, DO et les boucles, les flottants.
  Chaque mot qui peut s'écrire en Forth a des lignes `FORTH("...")`
  au-dessus de son entrée C ; `tools/primitives_doc.fs` en tire
  `lib/didactic.fs` et [PRIMITIVES_fr.md](../PRIMITIVES_fr.md)
- `common/interp.h` — la boucle de l'interpréteur avec l'aiguillage GNU
  « computed goto » (`goto **(void **) w`)
- `core.h` — recherche dans le dictionnaire, conversion des nombres,
  disposition de l'en-tête de mot
- `bits.h` — aides pour la taille des cellules
- `calls.h` — opcodes des appels étrangers

Chaque plateforme définit `PLATFORM_OPCODE_LIST` (ses propres macros C
pour les opcodes spécifiques) et `VOCABULARY_LIST`, puis fait un
`#include` des en-têtes communs. Par exemple `ports/posix/main.c` (en
fait `ports/posix/interp.h`) ajoute `DLSYM`, `ERRNO` et
`CALLING_OPCODE_LIST`.

**Couche d'amorçage Forth**: Le source Forth n'est jamais chargé depuis
des fichiers à l'exécution — il est compilé dans le binaire sous la
forme d'un en-tête C `const char[]` avec `tools/importation.py`. Pour
POSIX: `ports/posix/posix_boot.fs` → `out/gen/posix_boot.h`.

Séquence de démarrage (plateforme, par exemple posix):
1. `common/phase1.fs` — mots Forth de base (contrôle de flot,
   reconnaisseurs, vocabulaires, flottants, structures)
2. `ports/posix/posix.fs` propre à la plateforme — liaisons avec les
   appels système POSIX
3. `common/phase2.fs` — utilitaires de plus haut niveau, génération de
   code, locales, case
4. `common/phase_filetools.fs`, `common/phase_desktop.fs` — E/S de
   fichiers, intégration au bureau
5. `common/layers.fs` (posix et windows, avant `autoboot.fs`; rpi et
   dos, après) - sort de
   `forth` les mots qui ne sont pas dans la norme Forth 2012, vers les
   vocabulaires `lugforth`, `shell` et `apps`; voir « Couches » plus bas
6. `common/fini.fs` — transfère les mots intégrés dans le dictionnaire,
   installe la base de sauvegarde/restauration, exécute le xt d'autoboot

### Couches (posix, windows, rpi, dos et web)

`common/layers.fs` tourne à la fin des démarrages posix, une fois tous
les mots définis. `layer{ noms }layer` déplace chaque mot nommé, par son
nom, de la liste de `forth` vers le vocabulaire courant (tous les mots
de ce nom, le plus ancien d'abord, pour qu'un plus récent cache encore
un plus ancien): le code compilé garde ses xt, seuls changent les noms
que trouve l'interpréteur. Les trois couches sont des vocabulaires
scellés (tête à 0, drapeau 2 sur leur pseudo-en-tête pour que `order` ne
les montre pas comme chaînés). `layers-all` relie la fin de la liste de
`forth` à `lugforth`, sa fin à `shell`, et celle-ci à `apps`;
`layers-base` coupe les trois liens. L'ordre de recherche lui-même ne
change pas (`only forth` donne `FORTH`, comme le veut la norme), ce qui
garde telles quelles la suite Forth 2012 et les tests des vocabulaires.

Les primitives C qui ne sont pas standard sont déclarées avec `XL`/`YL`
(`common/primitives.h`): leur vocabulaire est `LUGFORTH_VOC`,
`forth` par défaut. `ports/posix/main.c` le met à `lugforth` et ajoute
`V(lugforth)` à son `VOCABULARY_LIST`: la fourche `lugforth-builtins`
est déplacée dans `lugforth` comme les mots Forth. Les autres ports ne
changent pas: leur `forth` contient toujours tous les mots.

`with-layers ( i*x xt -- j*x )` (`common/vocabulary.fs`, `execute` sauf
là où layers.fs le change) exécute xt couches allumées, et les éteint de
nouveau après s'il étaient éteintes et que xt n'a pas dit `layers-all`
ou `layers-base`. `included` et `include-file` s'en servent, ainsi que
les chargeurs gardés en chaînes (`| ['] evaluate with-layers ;` dans
`code.fs`, `visual.fs`, `x11.fs`, `sdl2*.fs`, `httpd.fs`,
`eval-copy`...). Un démarrage nu (`lugforth`, `lugforth --gui`:
`lay-bare`, posé par `autoexec`) ne garde que `shell` et `apps`
(`lay-start-mask`) dès la première invite (le crochet `boot-prompt`).
`lay-mask` est l'état qui n'est pas `layers-all` (bit 1 lugforth, 2
shell, 4 apps): `without` retire un bit. `ports/posix/autoboot.fs` pose
`lay-bare` par `mark-bare` (qui jette le drapeau dans un démarrage sans
couches). Les chargeurs de `sdl2.fs` ne déplacent leurs noms dans `apps`
que là où il existe. `see` (`common/utils.fs`) a deux crochets dans
`internals`, `'see-does` et `'see-builtin`, posés par
`ports/posix/see.fs`. Le code C des primitives vient de
`ports/posix/see_source.h`: les listes d'opcodes développées une seconde
fois, en chaînes, dans l'ordre de la table des primitives
(`opcode-source`); vide dans `lugforth-mini` ou avec
`-DLUGFORTH_NO_SEE_SOURCE`. `common/layers_tests.fs` vérifie que `forth`
contient les mots standard et les quelques autres listés à côté, et que
chaque mot standard est trouvé couches éteintes.

Le démarrage du Pi le charge après `ports/baremetal/autoboot.fs` (dont
il accroche le `boot-prompt`), puis `ports/rpi/layers_start.fs` range
les mots propres au Pi et pose `lay-bare` : chaque démarrage y est nu.
`rpi` et `gfx` sont dans `apps`, `also rpi` se tape donc au prompt.
Le démarrage DOS fait de même avec `ports/dos/layers_start.fs` (`dos`,
`azerty`, `turnkey`... dans `apps`, `md` et `rd` dans `shell`), mais
seul un démarrage sans programme ni turnkey est nu: `dos-boot` pose
`lay-bare` d'après `argc` avant le prompt de démarrage.
`tools/dos_test.py` envoie `layers-all` d'abord.

Windows (depuis 2026.12.03.1) le charge à la fin de
`windows_boot_extra.fs`, une fois tous les mots définis et avant
`autoboot.fs`, comme posix; `ports/windows/layers_start.fs` range les
mots du port (`windows` et `gui` dans `apps`, `dir` dans `shell`, les
aides de la console et de `lib/` dans `lugforth`), et `main.c` pose
`LUGFORTH_VOC`. Un démarrage nu est `lugforth` ou `lugforth --gui`,
comme sur posix. Les chargeurs de `lib/` (`ed`, `writhdeck`, `sdl2`,
`sdl2-ttf`, `gui-load` dans `ports/windows/windows_sdl2.fs`) passent par
`lib-include`: le fichier est chargé une fois (`required`) dans `apps`,
où sont les chargeurs, pour que ses mots les cachent; `order-keep`
(`ports/posix/eval_copy.fs`) rend à l'appelant son ordre de recherche et
son vocabulaire courant, même après un throw. Avant, le fichier était
compilé dans le vocabulaire courant, `sdl2` dans la fenêtre console, que
le code d'`ed` retire de l'ordre: `ed-go not found`. `gui-load` exécute
le corps du nouveau `gui-load`, pas son nom: `layers.fs` range le
chargeur dans `lugforth`, cherché avant `apps`.

Le démarrage web (depuis 2026.12.04.14) les charge depuis
`ports/web/fini.fs`, après `transfer forth` (`layers.fs` déplace
`transfer` dans `lugforth`, et le web y transfère ses primitives) et
avant les scripts de la page; `ports/web/layers_start.fs` range les mots
du web dans les couches (`web`, `colors` et les primitives JS non
standard dans `lugforth`; `graphic`, `console-colors` et les raccourcis
de dessin dans `apps`) et met `lay-bare` quand la page n'a pas de script
Forth (`scripts#` vaut 0): `terminal.html` démarre nu, une page de jeu
garde toutes les couches. `ports/web/dump_web_opcodes.c` fixe
`LUGFORTH_VOC` et `V(lugforth)` comme `main.c`: les primitives `XL`/`YL`
(et `CALL`) vont dans `lugforth-builtins`. Tout le texte de démarrage
est dans une chaîne modèle JavaScript: pas d'accent grave inverse
(backtick) dans un fichier que le web charge, même en commentaire
(`layers.fs` en avait). Un chargeur écrit pour posix qui teste
`[defined] apps` prend maintenant cette branche sur le web aussi
(`ports/web/gl.fs` comptait ses `previous` sans elle). Les chargeurs du
web (`gfx`, `ui`, `sdl2-abc`, `opengl`) et `included` évaluent par
`with-layers`, comme sous posix: à l'invite nue `web` et `vocabulary`
sont cachés. Le démarrage EFI n'a pas de couches.

Un commentaire dans `layer{ ... }layer` est lu comme des noms à
déplacer: un `\` y sort `\` lui-même de `forth` (les listes du Pi et de
DOS en avaient un jusqu'à 2026.12.03.1).

### L'outil `importation.py`

`tools/importation.py` est le préprocesseur de compilation. Il:
- Résout les directives `needs fichier.fs` (comme un include-once pour
  les fichiers Forth)
- Résout les `#include "fichier.h"` dans les fichiers C/C++
- Fait les substitutions de chaînes `-D` (par exemple `VERSION`,
  `STABLE_VERSION`)
- Fait les substitutions par contenu de fichier `-F` (par exemple
  `REVISION`)
- Peut émettre des en-têtes C qui enveloppent le contenu assemblé
  (options `--name`, `--header`)

### Fichiers BUILD

`configure.py` évalue les fichiers `BUILD` (un DSL Python) pour générer
`build.ninja`. Le `BUILD` racine appelle `Include('ports/posix')`,
`Include('ports/esp32')`, etc. Chaque `BUILD` de plateforme utilise des
fonctions comme `Importation()`, `Compile()`, `ForthTest()`, `Alias()`,
`Default()`.

`ForthTest(target, forth_binary, test_file)` lance un test Forth en
exécutant `interp forth test` et en capturant la sortie dans `target`.

### Structure des plateformes

- `common/` — sources Forth et en-têtes C partagés par toutes les
  plateformes
- `editors/` — `ed` (partagé par posix, windows, efi, rpi, gforth);
  `writhdeck` est dans `lib/`
- `ports/posix/` — Linux/macOS: point d'entrée C, liaisons POSIX,
  sockets, X11
- `lib/` - bibliothèques hors du binaire, lues à la demande depuis
  n'importe quel dossier (`lib-needs`, `ports/posix/lib_path.fs`):
  tic80, pthreads, httpd, telnetd, web_interface
- `ports/esp32/` — `.ino` Arduino + builtins C++; extensions
  facultatives dans `ports/esp32/optional/`
- `ports/pico-ice/` — carte FPGA à base de RP2040
- `ports/web/` — cible JavaScript/WASM
- `ports/tic80/` — module wasm32 pour la console TIC-80 (wasm3), en bac
  à sable: voir PORTS.md
- `ports/windows/` — version Win32 par compilation croisée MSVC depuis
  WSL
- `tools/` — scripts Python de compilation
- `docs/pages/` — le site GitHub Pages (Markdown, construit par
  `tools/make_pages.py`); `attic/oldsite/` — le site de documentation
  hérité d'uEforth (voir son README); `docs/en/dev/` — ces notes

# C64: étude d'un portage (commencée le 2026-12-09)

*Traduction française de
[docs/en/dev/C64.md](../../en/dev/C64.md).*

État: **étude seulement**, pas encore de code dans le dépôt. Tout ce
qu'il faut pour la reprendre sur un autre ordinateur est ici.

## Pourquoi Lugforth tel quel ne rentre pas

- **Mémoire**: 64 Ko en tout, environ 38 Ko libres sous BASIC. Le module
  TIC-80 fait environ 75 Ko avec son texte de démarrage,
  `lugforth-mini` 176 Ko.
- **Démarrage**: les sources Forth sont interprétées à chaque lancement,
  texte et dictionnaire ensemble en RAM. Il faut au C64 une image toute
  prête.
- **Noyau C**: les cellules sont des `intptr_t`, ici 16 bits; pas de
  flottants. L'interpréteur utilise le *computed goto* de GNU: pas de
  cc65; llvm-mos non vérifié.
- **Plateforme**: PETSCII (pas de `{ } | ~ _`, `\` s'affiche comme une
  livre), console et disque par le KERNAL, pas de tas, une pile de
  retour de 256 octets.

## DurexForth

- https://github.com/jkotlinski/durexforth, manuel
  https://jkotlinski.github.io/durexforth/
- Étudié au commit `b41c99a` (2026-06-24), 19 commits après la version
  `v5.0.0` (2024-11-19). Essayé: le disque publié
  https://github.com/jkotlinski/durexforth/releases/download/v5.0.0/durexforth-v5_0_0.d64
- **Licence**: MIT, avec des parties du domaine public et un `MOVE` venu
  de cc65 (licence zlib). La reprise est permise, textes dans NOTICE.
- **Sources**: environ 3200 lignes d'assembleur ACME 6510 (`asm/`:
  `core`, `math`, `interpreter`, `compiler`, `control`, `io`, `disk`,
  `exception`...), puis du Forth (`forth/base.fs`, puis les modules
  `compat`, `v`, `gfx`, `turtle`, `sprite`, `sid`, `mml`, `see`, `io`,
  `open`, `dos`, `turnkey`...). Enchaînement par sous-programmes; pile
  de données en page zéro, octets bas et hauts séparés, X en pointeur
  de pile.
- **Dictionnaire**: les en-têtes descendent depuis `$9fff`, le code
  monte depuis `$801`. Un en-tête: longueur+drapeaux, nom, xt.
  `$a000-$cbff` est le tampon de l'éditeur, `$e000` l'image graphique.
- **Le problème de l'image est résolu**: le noyau compile `base.fs` dans
  l'émulateur puis se sauve lui-même (`save-pack`). Pas besoin de
  métacompilateur; `turnkey` sauve une application de la même façon.
- **Proche de Lugforth**: les noms sont trouvés quelle que soit la
  casse, `value` / `to`, `marker`, `required`, `-rot`, `include`, noyau
  Forth 2012.

## Ce qui a été mesuré (version 5.0.0, dans VICE)

- Libre à l'invite (`latest here - u.`): 23787 octets; 23160 après
  `include compat`. `$cbff top!` donne en plus le tampon de l'éditeur.
- Tous les mots core essayés sont là après `include compat`.
- Un nom défini en majuscules est trouvé en minuscules. `$10` et `'a'`
  passent. `-7 2 /` donne -4 (arrondi vers le bas). Les cellules
  débordent à 16 bits.
- Introuvables (base et `compat` seuls):
  - extensions core: `.r 0> 2>r 2r> 2r@ buffer: c" defer@ holds`
    `restore-input roll s\" save-input u.r unused [compile]`
  - exceptions: `catch throw`
  - outils: `ahead cs-pick synonym [if] [else] [then] [defined]`
    `[undefined]` (`see` est un module à inclure)
  - chaînes: `-trailing blank cmove cmove> compare search sliteral`
    `replaces`
  - double: `d- d. 2constant 2variable 2literal d>s m*/`
  - fichiers: `open-file close-file create-file read-file read-line`
    `write-file write-line file-size file-position reposition-file`
    `delete-file rename-file bin r/o w/o r/w`
  - mémoire, terminal: `allocate free resize at-xy ms time&date`
  - ordre de recherche: `wordlist get-order set-order only also`
    `previous definitions vocabulary search-wordlist`
  - locales, quotations: `{: [:`
- Absents aussi des sources: `+to`, `{ locals }`. `timer` ne fait que
  chronométrer. `float.fs` appelle la ROM BASIC et se dit lui-même peu
  sûr. `io` et `open` ont les appels KERNAL (`open chkin chrin close`).
- **Bogue de la 5.0.0**: `s"` tapé hors définition plante (écran en
  damier, `err`). `catch` / `throw` et `s"` hors définition sont dans le
  dépôt depuis (voir son `CHANGELOG.md`, "Unreleased"), à construire
  avec `acme`.

## La suite

1. Ne pas écrire un nouveau Forth: partir de DurexForth et ajouter un
   **fichier de compatibilité** en Forth (`.r`, `at-xy`, `+to`, `ms`,
   `cmove`, `compare`, `[if]`, codes des touches).
2. Premier programme: `examples/games/2048.fs`. Il lui manque `.r`,
   `at-xy`, `+to`, `also ansi` (couleurs et curseur); vérifier ses
   flèches et les 40 colonnes. Peu de choses de `common/*.fs` se
   reprennent (ils dépendent des en-têtes et des vocabulaires
   d'ueForth);
   les trois outils de `tools/` ont besoin de fichiers: pas candidats en
   l'état.
3. Construire le DurexForth non publié (`make`: `acme`, `c1541`,
   `petcat`, `x64sc`; voir son `Makefile`) et mesurer à nouveau.
4. À décider: où vit le fichier de compatibilité (`ports/c64/` avec un
   `Makefile`, comme `ports/dos`), et si DurexForth est récupéré à un
   commit fixé, comme `ports/iup` le fait pour IUP.

## Essayer dans VICE

Il faut: `vice` (ici 3.7.1: `x64sc`, `c1541`, `petcat`), `xvfb`, les ROM
du C64; `acme` pour construire DurexForth. Le PC de l'étude n'avait pas
la ROM du 1541, d'où `+drive8truedrive -virtualdev8`, ni `acme`.

Ne pas prendre l'écran du mainteneur (affichage virtuel) et ménager le
processeur: pas de `-warp`, `nice`, des essais courts et peu nombreux.
Un essai prend alors une à deux minutes.

Mettre une source sur une copie du disque sous le nom `t`, l'inclure,
prendre une capture (`t.sh nom.fs`, `df.d64` = le disque publié):

```sh
#!/bin/sh
set -e
n=${1%.fs}
cp df.d64 "$n.d64"
printf aa | cat - "$n.fs" | petcat -text -w2 -o "$n.pet" -
c1541 -attach "$n.d64" -write "$n.pet" t >/dev/null
timeout 300 env -u WAYLAND_DISPLAY GDK_BACKEND=x11 xvfb-run -a \
  nice -n 19 x64sc -default +sound +drive8truedrive -virtualdev8 \
  -limitcycles "${2:-80000000}" -keybuf "include t\n" \
  -exitscreenshot "$n.png" -autostart "$n.d64" >"$n.log" 2>&1 || true
```

(`petcat` saute une adresse de chargement de deux octets, d'où le `aa`.
`x64sc` finit en échec à la limite de cycles.)

Pour lister les mots manquants d'un jeu, afficher ceux non trouvés:

```forth
include compat
: chk parse-name 2dup find-name if 2drop else type space then ;
chk dup chk compare chk at-xy
```

Garder chaque fichier court: l'écran a 25 lignes et ne remonte pas. Dans
un script shell qui fabrique la liste, `set -f` (`*` est un mot).

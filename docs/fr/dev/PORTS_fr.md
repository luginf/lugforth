# Ports et plateformes: état, limites, ce qui a été testé

*Traduction française de [docs/en/dev/PORTS.md](../../en/dev/PORTS.md)
(l'anglais fait foi).*

Android, Raspberry Pi, PC UEFI, la console web et la Game Boy Advance.
Fait partie de [README.md](README_fr.md).

## Android (ports/android, ne se compile pas ici)

`MenuBar.java` est la barre des deux consoles: Tab, flèches, Ctrl
(collant: la lettre suivante est un code de contrôle; envoie F9, que
`ports/posix/sdl2_console.fs` transforme en `ctrl-next`; la page web
fait de même par `lugkey('Ctrl')` dans `ports/web/platform.fs`), un
bouton « ⋮ » pour Examples/A-/A+/Help, et l'accueil. À vérifier une fois
compilé: le bouton Ctrl sur un vrai clavier logiciel (les lettres
peuvent arriver comme des événements de touche plutôt que comme saisie
de texte), et que rien n'indique que Ctrl est armé (un indicateur
aiderait).

## Android, version IUP (ports/android/build_iup_apk.sh) - 2026-12-13

Un second APK, `org.lugforth.iup`: les mots `ui` en widgets Android
natifs, par le pilote Android d'IUP (iup-go, le commit de
ports/iup/Makefile). Une `libiupapp.so` par ABI contient lugforth
(`main_android.cpp` avec `LUG_ANDROID_IUP`, entrée `IupEntryPoint`),
IUP et le relais; la partie Java vient compilée dans l'APK modèle
d'iup-go, réempaqueté par `ports/android/iup/pack.go` (NDK et Go
seulement). Forth tourne sur le fil principal: `lug_wait` fait tourner
les messages Java avec `IupMainLoop` jusqu'à ce qu'un rappel mette un
événement en file. Les rangées passent à la ligne (`IupMultiBox`, avec
deux pièges: EXPAND perdu au map, et RESIZE_CB avant la nouvelle
largeur). Détails et ce qui a été testé: ports/android/README.md.

## Android, l'écran de départ - 2026-12-26

Une quatrième carte, toujours affichée, mène à Lugforth dans Termux:
sans l'application, elle le dit et ouvre la page F-Droid; avec elle,
elle copie une commande et ouvre Termux. L'APK contient lugforth pour
Termux (`assets/termux`, `build_termux.sh`): la commande le lit dans
l'APK, l'installe s'il est plus récent que celui de Termux
(`ports/termux/install_apk.sh`), puis le lance. Rien n'est lancé dans Termux depuis
l'application (`RUN_COMMAND` demande une permission et un réglage de
Termux). La version SDL2 renouvelle maintenant, après une mise à jour,
les exemples que l'utilisateur n'a pas changés (CRC de chacun,
`Files.java`); la liste IUP lance ses programmes avec `games-run` de
`ui_games.fs`, qui rend le dictionnaire. Le bureau y est à part: il
prend `ui-newest`, `ui-onclosed` et les dialogues, donc ses mots
restent. Détails: ports/android/README.md.

## Termux (ports/termux) - 2026-11-03

Le Lugforth du terminal compilé dans Termux avec
`ports/termux/install.sh` (`configure.py` puis `ninja`, voir
ports/termux/README.md). `configure.py` met `TERMUX` (`TERMUX_VERSION`,
un `PREFIX` dans `com.termux`, ou `sys.platform == 'android'`, à partir
de Python 3.13) et prend alors `clang++ -x c++` avec
`-Wno-missing-braces -Wno-deprecated-register` (gcc ne donne ni l'un ni
l'autre), remplace `-no-pie` par `-fPIE -pie` (Android ne lance que du
PIE), et `llvm-strip` quand `strip` manque. Avec l'ASLR une image de
`save` ne correspond plus au code: `filetools.fs` écrit l'adresse du
code de `dup` dans la quatrième cellule de l'image et `restore` refuse
une image dont la marque diffère (le test `posix_save_restore` vérifie
ce refus quand `TERMUX` est mis). Vérifié sur Debian avec
`TERMUX_VERSION` (clang, PIE): `ninja posix`, les tests pty des
éditeurs, de `blocks-editor` et du pager. SDL2 sous Termux:X11 pas fait
(noms de bibliothèques sans version).

Lancé sur un téléphone le 2026-12-24 (arm64, Android 16, Termux
0.118.3): `install.sh --test` passe, et `tools/editors_pty_test.py`.
Android ne laisse personne écrire dans `/tmp`: les tests qui y ont
besoin d'un fichier prennent `$TMPDIR` (`ports/posix/tmp_path.fs`, le
mot `tmp"`).

`lib/termux_api.fs` et `lib/termux_gui.fs` (Termux:API 0.54.1,
Termux:GUI 0.1.6) sont décrits dans `ports/termux/README.md`. Ce que le
téléphone a montré, parfois contre `Protocol.md`:

- La connexion prend 0,25 s, une commande `termux-*` 0,3 s.
- Les couleurs sont `$AARRGGBB`, pas le bleu d'abord comme le dit le
  document.
- Le plugin donne le poids 1 à chaque vue d'une colonne, elles se
  partagent donc la hauteur de l'écran: `tg-made` le remet à 0.
- `getVersion` répond, puis envoie aussi l'événement `invalidMethod` (un
  `continue` oublié dans le plugin); la valeur de cet événement est une
  chaîne, pas un objet. Une méthode inconnue n'envoie que cet événement,
  sans réponse: `tg-call` abandonne après `tg-ms` et ferme la connexion.
- Les événements du cycle de vie ont `finishing`, pas `finish`. Une vue
  ne se fait qu'après `resume`: `tg-activity` l'attend.
- `setList` envoie un `itemselected` que personne n'a demandé, et
  `setText` un événement `text` quand ils sont activés. `selected` est le
  texte de la ligne, pas son numéro.
- L'`aid` 0 est une bonne activité, seul -1 est une erreur.
- `setTheme` ne colore que le texte des vues faites ensuite, et
  `setBackgroundColor` est une teinte. Le plugin est dessiné pour une
  page sombre: la ligne choisie d'un spinner et le contour d'une case
  vide sont toujours blancs. Dans une page claire (`tg-dark!`),
  `tg-spinner` pose sur le spinner une étiquette que `tg-wait` tient à
  jour, et `tg-check` fait un interrupteur.
- Ctrl+C dans le terminal finit par "Error including": pas un plantage.
- L'écriture du JSON ne doit pas utiliser `<# #>`: le texte de l'appelant
  peut être dans ce tampon (un label montrait 720 pour 57%).

`ports/termux/lugtermux.c` est une bibliothèque pour les mots `ui`, comme
`lughaiku.cpp`: les fonctions de `lugiup.c`, `canvas.h` pour le dessin.
`ports/posix/ui.fs` cherche son nom à côté de `lugforth` et dans le
système, avant IUP, mais pas dans `../termux/`: les tests la compilent
aussi sous Linux, où elle cacherait l'erreur "no library". Comment elle
marche, et ce que le téléphone a appris:

- Les widgets sont gardés ici, en arbre. Un changement marque le widget;
  `flush` envoie les changements quand Forth attend un événement et que
  la fenêtre se voit. Le plugin ne fait pas de vue dans une fenêtre
  arrêtée (-1) et ne garde que 100 appels: la page est refaite entière au
  retour.
- L'image de la toile est en mémoire partagée: `addBuffer` passe son
  descripteur avec le premier octet de la réponse, lu par `recvmsg`. Le
  faux plugin répond -1: seul le téléphone montre une toile.
- La dernière image partagée ne doit pas être effacée: le plugin joint
  son descripteur à toutes ses réponses suivantes (`LocalSocket`
  d'Android n'oublie jamais `setFileDescriptorsForSend`). Une fois fermé,
  une réponse échoue ("Bad file descriptor") si son numéro n'a pas été
  repris, et la connexion s'arrête, de temps en temps. `drop_buffer`
  attend qu'il y en ait une plus récente.
- L'événement `config` (téléphone tourné) ne nomme pas de fenêtre.
- `getDimensions` donne 0 avant la première mise en page, et peut changer
  après: redemandé 0,5 s plus tard.
- Une liste est un seul texte de plusieurs lignes, la ligne trouvée par
  la hauteur du doigt: une vue par ligne coûte un appel chacune. Ses
  signes doivent être dans la police habituelle, sinon les lignes ont des
  hauteurs différentes.
- Dans une page claire la partie vide d'une barre ne se voit pas: un
  curseur est entre deux boutons.
- Un menu est un panneau par-dessus la page, dans la même fenêtre, placé
  sous le bouton par ses marges (2026-12-27): Android met un dialogue au
  milieu de l'écran et le plugin ne peut pas dire autrement. La racine
  d'une fenêtre qui a une barre de menus est un `FrameLayout`: la page,
  puis le menu. `setBackgroundColor` ne fait que teinter un fond qui
  existe: un bouton sans texte est derrière les lignes. Les listes des
  choix et les questions restent des dialogues. Vu dans l'émulateur
  (Android 11) avec Termux:GUI compilé de ses sources, en clair, en
  sombre et tourné.
- Une fonction absente ici (`lug_area`) ne doit pas être exportée:
  `ui.fs` le dit alors, ou s'en passe.

`make -C ports/termux test` essaie tout sans téléphone: `fake/` a de
fausses commandes `termux-*` et un faux `am`, qui lance
`mock_plugin.fs`; `MOCK_PLAY=1` le fait cliquer, taper et toucher. Les
tests de `ports/iup/tests.fs` y passent aussi, sauf le bureau.

Essayé sur le téléphone (2026-12-24):

- Utilisés: le convertisseur, Reversi (un coup et sa réponse), `ui_draw`
  (un dessin au doigt, les couleurs, un PNG enregistré); les menus, les
  questions, le thème sombre, le téléphone tourné, deux fenêtres, un
  minuteur, le retour par l'accueil, la fenêtre balayée des applis
  récentes.
- Seulement ouverts, bien affichés, pas vraiment utilisés: les échecs,
  Qaranta, la calculatrice, `ui_filer`, `ui_live`, `ui_widgets`.
- `install.sh` (2026.12.24.7): la bibliothèque compilée, l'ancien lien
  enlevé, Reversi ouvert depuis le clone.
- `lugforth-games` (2026.12.24.8): les sept jeux ouverts depuis la liste
  et fermés par Retour, un coup aux échecs, l'autre langue de Halebarde;
  Hexxataxx puis Halebarde 8 fois de suite.
- Pas essayés: les lecteurs de musique, les permissions
  (position, appareil photo, SMS).

## AArch64 en matériel nu (ports/rpi) et code partagé (ports/baremetal)

`ports/baremetal` contient ce que le Pi et le PC (ports/efi) partagent:
screen.h (framebuffer, mots `sdl2` en C), console.h, input.h, font8x8.h,
sdl2.fs, files.fs, allocation.fs, autoboot.fs; tools/baremetal_*.py
(images de disque, ressources, lanceur/test QEMU) servent aux deux. Les
fichiers propres au matériel restent dans ports/rpi (start.S, usb.h,
virtio.h, sound.h, storage.h, fat.h) et ports/efi.

Vitesse de la souris et bureau (2026-12-04): `input_rel` d'input.h
multiplie le mouvement relatif par `in_rel_gain` (pour cent, 100 par
défaut, le reste gardé), fixé par `MOUSE-SPEED!` sur le Pi; le PC y
garde 100 et applique son propre `ptr_gain` avant. Le Pi charge
maintenant aussi `ports/efi/sound_ini.fs` (`mouse-save`, `mouse = n` lu
au démarrage; `snd-enable` manque sur le Pi, la ligne du son ne change
donc rien). `desktop_bm.fs` demandait `mouse-speed!`, absent du Pi
jusque-là. `examples/utils/desktop.fs` inclus sans `posix` charge
`desktop_bm.fs` à sa place. Vérifié sous QEMU virt avec une souris USB
derrière xHCI (gain 100 et 50, l'ini écrit, le bureau dessiné, Échap),
pas sur un vrai Pi. Sous QEMU virt le disque demande `-global
virtio-mmio.force-legacy=false`, sinon tous les mots de fichier échouent
(erreur 5).

Les cibles QEMU de ports/rpi (`run`, `run-pi3`, `screen`, `gui`,
`breakout`, `roguelike`) branchent `out/rpi/disk.img`, les fichiers que
`make stage` met sur une carte, refaite quand l'un d'eux change;
`DISK=` démarre sans disque. Sans disque, `ls` le dit au lieu d'un
simple `ERROR` (`'ls-why` dans common/filetools.fs).

`make -C ports/rpi test` construit
out/rpi/{virt/lugforth.elf,pi3/kernel8.img,pi4/kernel8.img} et démarre
les deux premiers sous QEMU (`virt`, `raspi3b`), en vérifiant les
réponses sur la ligne série (tools/baremetal_qemu_test.py). Demande
`gcc-aarch64-linux-gnu picolibc-aarch64-linux-gnu qemu-system-arm` (apt,
installable dans le conteneur du nuage). Pas de système, picolibc,
console PL011, table de pages MMU en identité (nécessaire: les accès non
alignés plantent sans elle), les fautes deviennent THROW. Tourne sur un
vrai 3 B et un 4 B (2026-11-30) ; QEMU 8.2 n'a pas raspi4b. Voir
ports/rpi/README.md. Graphismes: mots courts `sdl2` sur le framebuffer
de la boîte aux lettres (ports/baremetal/sdl2.fs, screen.h), touches
venant de l'UART; `make -C ports/rpi breakout` joue
examples/games/gfx_breakout.fs dans une fenêtre QEMU raspi3b
(`BOARD=virt`: virt avec `-device ramfb`, configuré par fw_cfg),
`make test` vérifie les deux par copie d'écran. Texte (font8x8), images
(PNG intégrés par tools/baremetal_assets.py), clavier/souris
(virtio-input sur virt avec `-global virtio-mmio.force-legacy=false`,
USB HID DWC2 sur pi3; testé par input-send-event de QMP ; les « split
transactions » pour le hub rapide d'un vrai Pi 3 B/B+ écrites à l'aveugle
et marchant sur un 3 B le 2026-11-30, le hub de QEMU étant « full speed » : le compte rendu de
démarrage de usb.h sert à les déboguer d'après une photo ; pcie.h et
xhci.h pour les ports USB-A d'un Pi 4, testés sur virt avec qemu-xhci,
la mise en route PCIe du BCM2711 écrite à l'aveugle ; leurs tampons
sont dans 2 Mo non mis en cache à __ram_end), son (mixer de
sound.h, virtio-sound sur virt vérifié depuis un fichier
`-audiodev wav`; PWM+DMA du Pi 3, qui marche sur un 3 B ; PWM1 du Pi 4,
qui marche ; les voix V: des airs ABC y sonnent ensemble, mixer.h
gardant
les notes dans l'ordre du temps), `sd-report` dit comment la carte SD a
démarré, `paste` (un fichier
entier sur la ligne série, puis Ctrl-D: les chaînes multilignes
marchent). `make roguelike` lance examples/games/gfx_roguelike.fs. QEMU
lance d'un coup toute une chaîne DMA bcm2835: une chaîne qui boucle le
bloque (même par SIGTERM), donc n'en démarrez jamais une à l'aveugle.
Fichiers: storage.h (SDHCI/EMMC du Pi par scrutation, virtio-blk de
virt) + fat.h (FAT12/16/32, avec ou sans MBR, noms longs lus et écrits,
mkdir/rmdir/chdir, dates d'après l'horloge), les mots de fichiers
standard, donc include/ls/cat marchent; autoexec.fs s'exécute au
démarrage. tools/baremetal_mkdisk.py fabrique les images (demande
dosfstools mtools); make test les vérifie ensuite avec mtools et
fsck.fat.

## PC x86-64 en matériel nu, UEFI (ports/efi)

Décision (2026-10-18): pas de port x86 sans UEFI (démarrage propre,
framebuffer VBE/Multiboot2, PS/2, pilotes AHCI/NVMe et FAT dessus): trop
de travail pour une cible étroite. Si jamais voulu, Multiboot2 par GRUB
serait le raccourci. Le pointeur est gardé en vrais pixels d'écran
(`in_mouse_rx/ry`) et dessiné par `fb_cursor_flip` directement dans le
framebuffer après le `flip` zoomé, donc sous `3 to zoom` il avance d'un
pixel, pas de trois (`mouse-x` donne toujours des pixels logiques). Pas
encore vu sur une vraie souris. Limites connues: OVMF n'interroge jamais
les souris USB (pas de souris sous QEMU, seulement sur le matériel:
`n mouse-speed`, 20 par défaut = 0,20 pixel par pas); pas de relâchement
de touche venant d'UEFI, la répétition du micrologiciel commence 500 ms
après l'appui (le casse-briques saccade au clavier au début). La mémoire
vidéo est en écriture combinée: gardez le `sfence` dans `dcache_clean`
(screen.h). La console se synchronise au plus toutes les 100 ms pendant
la sortie (console.h), sinon à l'attente d'une touche: plus court montre
les redessins des éditeurs à moitié faits. `common/lineedit.fs`
(historique, Tab sur les mots et les fichiers) et `common/pager.fs`
(arrête la sortie à chaque écran, espace/Entrée/q, `pager-off`) sont
chargés par les deux démarrages en matériel nu et par les démarrages
posix. Le pagineur enveloppe `type`, `key`, `key?`, `prompt`; il n'agit
que tant que `'tib` est le tampon de la console (pas dans un fichier
inclus), sur un tty (posix) ou quand `con-rows` n'est pas 0; `q` est
`-28 throw`, silencieux dans `quit` (`ls` et `cat` ferment leur poignée
sur une exception). tools/pager_pty_test.py vérifie le côté posix. Les
opcodes d'écran, d'entrée, de son et de fichiers sont partagés dans
ports/baremetal/builtins.h (`BM_VOC` = rpi ou pc, `input_flush` défini
par chaque main.c). Duplication restante: la partie commune des deux
platform.fs (azerty, console-zoom, touches).

`make -C ports/efi test` construit out/efi/BOOTX64.EFI (gcc + gnu-efi)
et le démarre sous QEMU q35 + OVMF depuis une image de clé USB (MBR +
FAT32, tools/baremetal_mkdisk.py), 132 vérifications
(tools/efi_qemu_test.py, qui réutilise baremetal_qemu_test.py). Demande
`gnu-efi ovmf qemu-system-x86 dosfstools mtools`. Reste dans les
services de démarrage: écran GOP, clavier ConIn (pas de relâchements:
une touche est tenue 120 ms après son dernier appui; le test utilise
`-device usb-kbd`, PS/2 ne répète pas), le FAT de la clé par Simple File
System (ports/efi/files.h, même API que fat.h). Réutilise
ports/baremetal (screen.h, console.h, input.h, font8x8.h, sdl2.fs,
files.fs...), partagé avec ports/rpi; vocabulaire `pc` avec l'alias
`rpi`. La console et `fb_flip` (ports/baremetal) dessinent en RAM et
n'écrivent que les pixels changés, sans jamais lire la mémoire vidéo; la
souris est interrogée depuis les pointeurs du micrologiciel (intestable
sous OVMF, le pavé tactile peut ne pas être exposé). Vitesse sur du vrai
matériel non mesurée. efi_main est appelé en SysV par le crt0 de gnu-efi
(PAS EFIAPI: cela plantait); libc propre dans libc.h (mathématiques
x87), setjmp et souches de fautes dans start.S (copie corrigée de l'IDT
du micrologiciel). Son: pilote Intel HD Audio minimal (ports/efi/hda.h,
mixer partagé dans ports/baremetal/mixer.h avec rpi/sound.h), vérifié
par le test avec `-audiodev wav` et QEMU intel-hda + hda-duplex
(`make run` les a aussi, AUDIODEV=pa); `sound-off` / `sound` gardent le
choix dans lugforth.ini (ports/efi/sound_ini.fs); pas essayé sur un vrai
PC. Démarré depuis une vraie clé USB (l'invite, gfx_3d, roguelike
marchent); ports/efi/README.md donne les étapes (Secure Boot désactivé,
menu de démarrage ponctuel). Autres systèmes de fichiers: `load-driver`
(pc, files.h: LoadImage depuis un tampon, StartImage, connect_all) et
ports/efi/disk/drivers.fs (sur la clé, PAS exécuté au démarrage)
chargent les pilotes EfiFs depuis EFI/drivers/ (exfat_x64.efi,
ext2_x64.efi: lecture seule, GPL, pas dans le dépôt). EFIFS=dir make
test ajoute 7 vérifications (disques exFAT et ext4 faits avec mkfs.exfat
/ mkfs.ext4 -d; exfatprogs s'installe avec apt). `volumes` / `n mount`
(files.h, platform.fs) changent le volume FAT des mots de fichiers
(refusé tant qu'un fichier est ouvert, l'ancien volume vidé): testé avec
une deuxième clé et une clé branchée à chaud sous QEMU, pas sur le
matériel. Le test efi se compile ici avec gnu-efi et ovmf décompressés
d'un `apt download` (sans root):
`make EFIINC=<racine>/usr/include/efi EFILIB=<racine>/usr/lib OVMF=<racine>/usr/share/OVMF/OVMF_CODE_4M.fd test`.
Le test de la touche morte est instable.

## Terminaux (Alt+F1..F4) sur rpi et efi - fait le 2026-10-20

`ports/baremetal/term.h` (tôt: `term_cur`, `term_foc`, `TERM_FOCUSED()`)
et `term_run.h` (tard: l'ordonnanceur). Chaque terminal est un autre
`forth_init` sur son propre tas (32 Mo après le premier; tout l'état de
l'interpréteur est dans `g_sys` et ce tas) et a son propre état d'écran,
échangé par `term_save`/`term_load` (la liste `TERM_FIELDS`:
curseur/couleurs de la console/`con_shadow`, `fb_back`, `fb_w`...,
`images`). `forth_run` rend la main à la boucle principale à chaque
`pause`, où `term_next()` choisit le terminal suivant (coopératif: une
boucle qui ne fait jamais de pause bloque les autres). Partagés et
écrits seulement par le terminal qui a le focus: `con_front`,
`fb_front`, `fb_mem` (`con_sync`, `fb_flip`, `fb_hw_open` rendent la
main quand il n'a pas le focus), le clavier (`getchar_timeout_us`,
`console_extra_char`, `input_snapshot`...), la sortie série
(`RAW-TYPE`). Un changement de focus redessine tout l'écran
(`term_present`). Alt+Fn est attrapé dans `input_key` (input.h,
partagé); `term_poll` (dans `RAW-YIELD`) lit le clavier à chaque pause
pour qu'un programme qui ne lit jamais les touches puisse quand même
être quitté. Mots: `term`, `terminal`, `terminals`
(ports/baremetal/terms.fs, numérotés depuis 1). `bye` hors du premier
ferme le terminal (`term_bye`). `autoexec.fs` ne s'exécute que dans le
premier. Pièges: la macro d'opcode `X` entre en conflit avec une liste
X-macro (utilisez `F`); `also rpi` dans une définition en deux-points se
compile, il ne cherche pas (utilisez une aide définie après un
`also rpi` de niveau supérieur); un mot que l'interpréteur ne trouve pas
n'interrompt pas le reste de la ligne (`v @` avec un `v` inconnu plante
sur les déchets laissés). Testé: `terminals()` du test efi (10
vérifications) et à la main avec un jeu quitté puis retrouvé; rpi non
compilé (pas de chaîne d'outils aarch64). Pas fait: un indicateur à
l'écran du numéro du terminal, le partage de `cwd`, la fermeture du
premier tant que d'autres vivent, les terminaux F5+.

## Web (ports/web)

- Les cellules font 32 bits (les autres versions 64): un produit en
  virgule fixe 16.16 doit passer par `*/` (voir
  `examples/games/gfx_raycaster.fs`). Les pages sont copiées dans
  `out/web` par `ports/web/BUILD` et doivent être servies de là
  (`ninja web && cd out/web && python3 -m http.server`);
  `tools/make_pages.py` les copie dans `demo/` sur le site.
- `tiny.html` (2026-12-20) n'est pas le Forth de `lugforth.js`: il
  fait tourner `ports/tiny` (8 primitives) avec `ports/tiny/tiny.js`
  (cellules de 64 bits, en deux moitiés); l'image et `core.fs` sont
  faits par `out/posix/lugforth`, donc `ninja out/web/tiny.img` en a
  besoin. Voir `ports/tiny/README.md`.
- Console web, 2026-10-22: `graphic` et les mots de dessin tapés à
  l'invite ouvrent une zone de dessin au-dessus du texte (`S.layer`,
  `S.need` dans `ports/web/sdl2.fs`; un canevas fixe et une cale); une
  touche pressée ou un toucher déverrouille le son; sur un téléphone un
  champ de texte caché prend les caractères (`ports/web/platform.fs`),
  l'invite est gardée au-dessus du clavier (`context.KeepInView`), et le
  curseur est redessiné après chaque code d'échappement. Vérifié dans
  Chromium sans écran par CDP, sur ordinateur et avec un téléphone
  émulé; pas avec un vrai clavier.
- Les pièges sont dans [PITFALLS.md](PITFALLS_fr.md) (le pointeur de
  pile `sp`, `[defined]` dans une définition, l'encodage, keypress).

## TIC-80 (ports/tic80) - commencé le 2026-10-27

Un module wasm32 pour la console fantaisie TIC-80. TIC-80 a retiré sa
liaison pForth de ses publications (nesbox/TIC-80#3133) parce que pForth
lit et écrit la mémoire de l'hôte; ici chaque adresse est un décalage
dans la mémoire linéaire du module, un accès au-delà provoque un piège,
et les seules sorties sont les imports du module `tic80` (`api`, `type`,
`ticks`, les fonctions mathématiques), dont l'hôte vérifie les adresses.
Pas de mots CALL, DLSYM, fichiers ni tâches.

- Compilation: `make -C ports/tic80` (clang avec la cible wasm32 et
  wasm-ld, sans sysroot: `include/` et `libc.h` sont les morceaux de
  bibliothèque C dont le noyau a besoin, avec un `malloc`
  premier-ajustement sur `memory.grow`). Donne
  `out/tic80/lugforth-tic80.wasm` (environ 75 Kio avec le texte de
  démarrage). `-mcpu=mvp`; la mémoire peut grandir jusqu'à 16 Mio
  (`--max-memory`), une limite dans le module. L'en-tête de démarrage
  est du C simple (`importation.py --header c`).
- TIC-80 n'interprète pas le module: `make -C ports/tic80 c` le traduit
  en C avec wasm2c (paquet wabt), et TIC-80 compile cela avec
  l'environnement d'exécution wasm2c en mode vérification des bornes
  (son `vendor/lugforth/`). D'abord essayé avec wasm3, l'interpréteur
  que TIC-80 a pour son langage wasm: un interpréteur qui exécute un
  interpréteur, 25 fois plus lent que Lugforth natif (1e6 DO LOOP: 1,3
  s; démarrage 90 ms). Avec wasm2c: 13,5 ms (Lua dans TIC-80: 10,5 ms),
  démarrage 11 ms.
- L'interpréteur interne aiguille sur l'opcode (`ports/tic80/interp.h`,
  comme la version MSVC): wasm n'a pas de computed goto. Une division
  par zéro lève -10 (`DIV0_CHECK`); un xt forgé ou un pointeur de pile
  placé n'importe où reste dans le module.
- Exports: `lf_init`, `lf_alloc`/`lf_free`, `lf_eval`, `lf_find`,
  `lf_call`, `lf_call1` (SCN, BDR, MENU prennent la rangée), `lf_depth`.
  Les commandes passent par `'host`, lu par `host-loop`
  (`ports/tic80/platform.fs`), qui rend la main à l'hôte après chacune;
  la pile est vidée avant chaque commande, donc un TIC qui laisse des
  cellules se voit dans `lf_depth`. Après un piège l'instance est à
  mi-chemin d'un mot: l'hôte la laisse tomber.
- `api.h` est la liste des 56 mots de l'API, avec les noms et effets de
  pile de la liaison pForth de TIC-80 (`src/api/forth.c` là-bas):
  EXITGAME et KEYPRESSED, pas EXIT et KEY. TIC-80 en garde une copie.
- Test: `make -C ports/tic80 test` (node: démarrage, commandes, effets
  de pile de l'API, pièges). Avec une cartouche en deuxième argument,
  `node ports/tic80/test_host.js out/tic80/lugforth-tic80.wasm cart.fth`
  la charge et appelle BOOT et TIC. Vérifié le 2026-10-27 avec
  `demos/forthdemo.fth`, `demos/bunny/forthmark.fth` et
  `tests/conformance/probes/forth.fth` de TIC-80 (334 appels d'API,
  aucune sonde n'a levé d'exception; dans TIC-80, aucune divergence avec
  Lua).
- Les cellules font 32 bits, comme sur le web.
- Les mêmes cartouches hors de TIC-80 (2026.12.04.14): `gfx-tic80`
  (`lib/tic80.fs`, lu au premier appel, POSIX et web)
  donne les mots de dessin, de sprites, de carte, de texte, d'entrée et
  de temps d'`api.h`, mêmes noms et effets de pile, par-dessus sdl2, lit
  les sections TILES, SPRITES, MAP, FLAGS et PALETTE de la cartouche
  pendant son inclusion, et `tic80-run` appelle BOOT et TIC 60 fois par
  seconde dans une fenêtre de 240x136, 3 fois sa taille. Ni son, ni
  mémoire de TIC-80 là. `demos/forthdemo.fth` de TIC-80 tourne sans
  changement, aussi par `lugforth forthdemo.fth` (une cartouche est
  reconnue à `script: forth`); `examples/graphics/tic80_hello.fth`
  tourne dans les deux (vérifié avec `test_host.js` et sous Xvfb); les
  formes suivent `src/core/draw.c` (ellipses de Zingl, rangées de bords,
  drawTile et drawSprite pour miroirs et quarts de tour), sans
  comparaison pixel à pixel avec TIC-80. Voir `docs/fr/07_GFX_fr.md`.

## Game Boy Advance (ports/gba)

Un prototype avec un roguelike. Voir `ports/gba/README.md`; les pièges
de la chaîne de démarrage rencontrés sont dans
[PITFALLS.md](PITFALLS_fr.md).

Depuis 2026.10.30.7, une seconde cartouche, `gba_magnoquill_boot.fs`:
le nuage de points de `gfx_magnoquill.fs`, ses calculs en C en virgule
fixe (`GBA-MAGNO`), à environ 20 images par seconde pour 400 points sous
mgba (vérifié là, pas sur une console). Le script de liens a
maintenant une section IWRAM et aligne les images ROM que `crt0.s`
copie; le roguelike et la démo des tuiles démarrent toujours après cela
(captures sous mgba).

## ESP32 : tunes ABC sur un buzzer

`ports/esp32/abc.fs` (chargé après lib/abc.fs) : `esp32-abc` évalue
le lecteur à la demande (ses mots vont dans un vocabulaire caché `sdl2`
de internals, que lib/abc.fs attend ; seuls `buzzer`, `tone`,
`abc-play`, `abc-arp` et `tune-play` sont mis dans forth). `N buzzer`
règle un piézo passif ou un haut-parleur sur le GPIO N (core Arduino 3 :
broche et Hz ; core 2 : canal 0 et milli-Hz, choisis par `DEFINED?
ledcAttach`). Une touche sur la liaison série arrête un morceau.

Voix : lib/abc.fs lit `V:n` (et `[V:n]`) quand `voices?` vaut -1 (le
chargeur ESP32 et sdl2_abc.fs POSIX le mettent ; le build web les saute)
: chaque voix a son temps, les événements portent `nv@`, `n-voices` les
compte, et ils ne sont alors plus dans l'ordre du temps. `gather` liste
les notes qui sonnent à un tick (voix et notes d'accord, la voix 1 avec
`melody-weight`) et quand la liste change.

`abc-play` en mélange 4 au plus (la voix n a la case n-1, donc son onde
continue d'une note à l'autre ; le volume d'une voix est fixe pour le
morceau, `vol-unit` fois son poids, partagé entre les notes de son
accord ; la voix 1 est un carré de demi-période, les autres une
impulsion d'un quart) : `mix-sample` additionne 4 accumulateurs de phase
(24 bits, ondes carrées) et écrit 128 + la somme comme rapport cyclique
d'un LEDC 8 bits à 78 kHz (`ledcChangeFrequency`, `ledcSetup` en core
2). La boucle n'a pas d'horloge : `mix-rate!` compte les échantillons
faits en 50 ms et les incréments en sont tirés. Elle tourne par blocs de
128 échantillons, lit `ms-ticks` entre eux et appelle `pause` tous les
16 blocs (le chien de garde de la tâche inactive est un risque sur un
C3, non essayé). `abc-arp` est la première version : une tonalité LEDC,
la note suivante qui sonne toutes les `slice-ms`. Testé dans
out/esp32-sim avec les mots `ledc` remplacés par des bouchons (le
simulateur n'a pas d'opcodes LEDC) : 439 Hz pour 440, quatre niveaux
pour deux voix ; pas sur une carte. Pièges : les tests de noms de
common/forth_namespace_tests.fs listent les mots du boot esp32, donc un
mot de plus veut une ligne `out:` ; `abc-parser` est dans internals et
son texte fait `also sdl2`, qui doit être atteignable quand on l'évalue
; une `)` dans un commentaire ( ... ) du texte le ferme et la suite est
exécutée comme du code.

### ESP32 : fichiers, éditeur, envoi de fichiers

`/spiffs` est monté par `platform.fs` (`SPIFFS.begin`, formatage si ça
échoue) ; `autoboot.fs` inclut `/spiffs/autoexec.fs` (une touche dans
les 100 ms le saute) et `remember` garde `/spiffs/myforth`. Les mots
`SPIFFS.` sont dans le vocabulaire `SPIFFS` (`also SPIFFS` d'abord).
`ls` et `cat` viennent de common/filetools.fs. Un téléversement depuis
l'IDE garde la partition, un changement de schéma de partition ou
« Erase All Flash » non.

`tools/board_put.py PORT fichier...` (appelé par les noms courts
`tools/esp32_put.py`, noms sous `/spiffs/`, et `tools/pico_put.py`, noms
sans lui ; ou `--esp32` / `--pico`) envoie des fichiers : DTR haut et
RTS bas à l'ouverture (un port USB natif n'envoie rien sans DTR, RTS
haut remet à zéro une carte à auto-reset : les deux ont donné un port
muet ou qui disparaît), un réveil par des lignes vides jusqu'à « ok »,
puis des lignes Forth : `hx` (lit un mot hexadécimal, écrit ses octets
avec `write-file`), 90 octets par ligne, chaque ligne attendue jusqu'à «
ok » et l'invite « > » (une attente fixe après chaque ligne rendait
l'envoi 4 fois plus lent). L'invite prend 200 caractères par ligne
(`input-limit`, common/io.fs), ce qui coupe aussi un long `s" ..."
abc-play` tapé à la main ; `r~ ... ~` ne continue pas sur la ligne
suivante à l'invite, seulement dans un fichier. Essayé contre un
pseudo-terminal qui répond comme la carte et dans lugforth POSIX ; les
envois sur la carte de l'utilisateur marchent (un fichier de 30 Ko en
quelques secondes).

`ports/esp32/editors.fs` (dans le boot) : `ed` inclut
`/spiffs/miniedit.fs`, qui redéfinit `ed`, puis évalue `ed nom`
(`lz-run`) ; `terminal-size`, `form`. L'ed des autres ports
(editors/editor.fs, writhdeck.fs) a été essayé d'abord : il se compile
dans le simulateur (il lui faut un vocabulaire `rpi` avec `mkdir`) mais
prend environ 80 Ko compilé et 140 Ko pendant son chargement (le
fichier lu en mémoire, sa chaîne r| copiée, la copie d'`eval-copy`, le
code), et un ESP32-C3 n'avait que 71 Ko d'`unused` : « Error including »
sur la carte. D'où `ports/esp32/miniedit.fs`, un petit ed à lui (environ
6 Ko compilés, sans vocabulaire ANSI : il écrit lui-même les codes
d'échappement, ne redessine que si aucune touche n'attend, lit les
séquences ESC [ A B C D H F et ESC [ n ~). Son édition est testée dans
out/esp32-sim en remplaçant `key` et `key?` (seulement dans le mot qui
le lance : l'invite lit aussi avec `key`) ; les mots fichiers ne sont
pas dans le simulateur et ont été essayés dans lugforth POSIX. Le
fonctionnement sur la carte est celui de l'utilisateur. Pièges : `?do`
veut (limite début) : `2dup < if swap ?do` après `a b` ; pas de locals
`{ }` dans les boucles ; envoyer au simulateur par un tube coupe les
lignes à 200 caractères comme la carte.

Les morceaux POSIX (`lib/sdl2_abc.fs`) mettent maintenant aussi
`voices?` : le fichier MIDI est fait des événements triés par temps
(une fin avant un début au même instant) au lieu de groupes de notes
qui commencent ensemble, et `tune-ms` est la fin de la voix la plus
longue (`tune-end` dans lib/abc.fs). `test-voices` est dans
sdl2_abc_tests.fs. Le build web met maintenant aussi `voices?` (WebAudio joue chaque note
avec son propre oscillateur, donc les voix sonnent ensemble).

## M5Stack Cardputer (ports/esp32/cardputer) - commencé le 2026-12-07

Le port ESP32 compile pour l'ESP32-S3 du Cardputer (PlatformIO, carte
`m5stack-stamps3`, `-DARDUINO_USB_CDC_ON_BOOT=1` pour que `Serial` soit
le port USB-C) : `sh ports/esp32/cardputer/build.sh` après `ninja
esp32`, 1,0 Mo de flash, 50 Ko de RAM. Jamais lancé sur une carte (on
n'en a pas) ; on cherche des testeurs. `options.h` répétait le bloc
`LUGFORTH_PLATFORM_IS_*` de `platform.h` (avertissement de redéfinition
à chaque build) : supprimé. Étape 2 (le même jour) :
`ports/esp32/cardputer.fs`, une console texte ST7789 (30 x 16, font8x8)
au-dessus de nouveaux mots SPI (`SPI.begin`, `SPI.writeBytes`...,
vocabulaire SPI) ; `cardputer_tests.fs` la vérifie contre un faux
contrôleur dans le simulateur. Étape 3 : le clavier du modèle d'origine
(`kbd-console` : balayage de la matrice, deux balayages doivent
concorder, Maj, Ctrl, couche Fn avec flèches en séquences Esc [), testé
avec une fausse matrice ; disposition et broches de la bibliothèque
M5Cardputer (MIT). Étape 4 : la carte SD (`sd-init`, second bus SPI
`SPI2`, montée sur /sd) et le haut-parleur (vocabulaire I2S sur le
pilote historique de l'IDF, `beep` en signaux carrés, trames stéréo),
vérifiés seulement dans le simulateur (les trames sont interceptées) ;
les mots C compilent contre le vrai SDK. Ensuite : le TCA8418 de l'Adv,
l'ABC par le haut-parleur. Les broches viennent du M5CardForth public
(https://github.com/ryu10/M5CardForth : ESP32forth 7.0.7, LovyanGFX, pas
de fichier LICENSE : lu, rien copié).

## Pico : morceaux ABC sur une broche

`ports/pico/builtins.h` a maintenant les mots PWM du pico-sdk dans le
vocabulaire `pico` (`pwm_gpio_to_slice_num`, `pwm_set_wrap`,
`pwm_set_clkdiv_int_frac`, `pwm_set_gpio_level`, `pwm_set_enabled` ;
`hardware_pwm` dans CMakeLists.txt), et `ports/pico/abc.fs` est
`ports/esp32/abc.fs` avec cette couche matérielle : `pico-abc` charge le
lecteur à la demande, `18 buzzer` règle la broche, puis `abc-play`,
`abc-arp`, `tone`. Le mélange est la même boucle (4 ondes carrées,
phases de 24 bits, cadence calibrée avec `ms-ticks`) écrite comme niveau
d'un PWM 8 bits (wrap 255, diviseur 1, environ 488 kHz) ; une note seule
utilise un compteur à 1 MHz (diviseur 125) et un wrap de 1e6/hz - 1. La
carte des premiers essais est un Raspberry Pi Pico de 2020 (RP2040) sur
une Cytron Maker Pi Pico V1, buzzer et prise jack étant sur GP18.
Compilé ici (le pico-sdk est le sous-module de ports/pico-ice ; `ninja
pico`) et la partie Forth a tourné dans out/pico-sim avec les mots
`pwm_` simulés, et le son a été entendu sur la carte. Piège : une `)`
dans un ( commentaire ) du texte évalué par `pico-abc` le termine, comme
pour l'ESP32.

`paste` (ports/pico/platform.fs, comme dans ports/rpi) : le texte jusqu'à
Ctrl-D est gardé et évalué d'un coup, donc une chaîne sur plusieurs
lignes ou une ligne de plus de 200 caractères passe ; tools/pico_evaluate.py
l'utilise tout seul pour un tel fichier (un envoi ligne à ligne donnait
NOT FOUND à la deuxième ligne d'un morceau en r~). Essayé contre une
fausse carte et dans out/pico-sim, pas sur une carte.

### Pico : le mélangeur en C (ports/pico/mixer.h)

Le mélange du lecteur ABC est maintenant fait en C par une interruption
d'une alarme du minuteur, toutes les 32 microsecondes (31250
échantillons par seconde), quoi que fasse le Forth : `mix_start`,
`mix_slot` et `mix_stop` dans le vocabulaire `pico`. Une première
version faisait des blocs de 512 échantillons dans une boucle en C, et
la milliseconde que le Forth prenait entre deux blocs s'entendait comme
un trémolo (60 coupures par seconde) ; l'interruption n'a pas de trou.
L'interruption s'arrête seule 128 ms après le dernier `mix_slot` (une
erreur au milieu d'un morceau). Les hauteurs sont exactes (pas de
calibrage) et la fréquence d'échantillonnage est haute, donc les notes
aiguës se replient bien moins. Chaque note s'éteint aussi doucement
pendant qu'elle sonne (`abc-decay`, 90/256 par défaut, 0 pour un volume
plat), et `0 to c-mix` (vocabulaire caché) ramène la boucle Forth.
Essayé dans out/pico-sim seulement (niveaux d'un bloc comparés à une
copie Python de la boucle ; valeurs de l'enveloppe) ; la version à interruption a été écoutée sur une Maker Pi Pico V1 : le trémolo de la version par blocs a disparu. Détails dans
docs/fr/dev/ABC_fr.md.

### Pico : le YM2612 et le SN76489 en C (ports/pico/ym.h)

Les mots de `examples/music/ym2612/ym2612.fs` et `sn76489.fs` (`ym!`
`ym2!` `ym-patch` `ym-note!` `ym-freq!` `ym-on` `ym-off` `ym-render`
`psg-write`...) existent sur le Pico avec les mêmes noms et les mêmes
effets sur la pile, dans `ports/pico/ym.fs`, chargés à la demande par `pico-ym` (comme `pico-abc` : les mots sont du texte dans l'image, définis seulement quand on le demande, de sorte que les autres programmes ne voient pas de `ym!`, qu'on pourrait prendre pour le YM2149 de l'AY), faits à partir de
primitives C du vocabulaire `pico` (`ym_reg`, `ym_patch`, `ym_start`...).
L'émulateur Forth est 15 à 45 fois trop lent pour un Pico (six canaux
coûtent 3,4 fois le temps réel sur un PC) : la puce est donc le même
programme en C, `ports/pico/ym2612_emu.h` et `sn76489_emu.h`, copiés du
projet Garvuino (github.com/luginf/garvuino,
`arduino_sketches/libs/garvuino/`, même auteur, Apache-2.0), où
`tools/ym_host/` le compare à cet émulateur Forth. `ports/pico/ym.h` est
la colle, comme `mixer.h` : une alarme matérielle du timer produit un
échantillon stéréo toutes les N microsecondes (`18 19 24000 ym-start` :
GP18 à gauche, GP19 à droite, la prise audio de la Cytron Maker Pi Pico,
24000 échantillons par seconde), deux niveaux PWM de 10 bits ; les
écritures de registres du Forth passent par une file de 256 entrées que
l'interruption vide entre deux échantillons (32 au plus). L'interruption
tourne de `ym-start` à `ym-stop` et rien ne l'arrête seul ; `ym-load`
donne la part du processeur qu'elle a prise, en 1/10 %. Compté pour un
Cortex-M0+ (code Thumb-1 sous qemu-user) : environ 2750 instructions par
échantillon avec six canaux et le PSG, 3450 avec le LFO, soit à peu près
1,3 à 1,4 cycle chacune : un Pico à 125 MHz fait environ 24 kHz avec 70
à 90 % du processeur pour l'interruption (le Forth a le reste), un Pico
2 fait 44,1 kHz. Rien n'a tourné sur une carte.

Dans le simulateur, `ym-start` et `ym-stop` ne font rien et les
écritures sont appliquées tout de suite ; `ym-render` fabrique les
échantillons. `sh tools/ym_pico_test.sh` fait tourner un même script de
registres (six canaux, LFO, relâchement, panoramique, DAC) dans
l'émulateur Forth et dans `out/pico-sim` (`0 ym-hz !`, la fréquence
native de la puce) : les six empreintes des trames sont les mêmes, donc
`ym!` sur le Pico donne exactement les échantillons de `ym2612.fs`. Le
SN76489 n'est pas identique à `sn76489.fs` : mêmes compteurs, mais la
moyenne de chaque carré sur un échantillon est calculée à partir des
instants de bascule au lieu d'avancer toutes les 16 horloges (corrélation
de 0,90 à 0,995 avec le Forth sur des scripts aléatoires, la différence
est dans les échantillons où tombe un front).

### Pico : MIDI USB en entrée (ports/pico/midi.h)

Le Pico est un **périphérique** MIDI USB de l'ordinateur sur lequel il
est branché, sur le même câble que la console (périphérique composite
CDC + MIDI, plus l'interface de redémarrage de picotool).
`ports/pico/usb_descriptors.c` est le fichier de descripteurs de
`pico_stdio_usb` avec l'interface MIDI en plus ; la compilation définit
`PICO_STDIO_USB_USE_DEFAULT_DESCRIPTORS=0` et `CFG_TUD_MIDI=1`, et ne
lie pas `tinyusb_device` (cela couperait le `tusb_init` et la tâche de
fond de la console).

`tud_midi_rx_cb` (appelé par `tud_task`, en tâche de fond) range les
messages de canal dans un anneau ; le Forth n'appelle jamais TinyUSB
lui-même. Après `pico-ym` : `midi-read ( -- status d1 d2 -1 | 0 )` et
`ym-midi`, qui joue les notes sur les six canaux (un canal libre, sinon
le plus ancien est repris) jusqu'à ce qu'on tape une touche ; note on et
off, vélocité 0, CC 120 et 123 ; le canal 10 est ignoré, la vélocité
aussi (pas de volume par note). Il faut d'abord charger le patch dans les
six canaux : `examples/music/ym2612/ym_midi_pico.fs` fait tout. Sous
Linux : `aconnect -l`, puis `aplaymidi -p <port> fichier.mid` ou
`aconnect <clavier> <port>`.

`sh tools/ym_pico_test.sh` vérifie aussi ces mots dans `out/pico-sim`
(`midi_feed` tient lieu d'ordinateur). Construit pour le Pico et le
Pico 2, **pas essayé sur une carte**. Le Pico en **hôte** USB (un clavier
branché dessus) n'est pas fait.

### Pico : fichiers dans la flash (ports/pico/flashfs.h)

Les mots de fichiers de la version Pico (`REQUIRED_FILES_SUPPORT` dans
`ports/pico/builtins.h`) sont un petit système de fichiers dans le
dernier Mio de la flash (décalage tiré de `PICO_FLASH_SIZE_BYTES` ; une
garde le refuse si `__flash_binary_end` dépasse). 256 secteurs de 4 Ko :
les secteurs 0 et 1 contiennent deux copies du répertoire (magique
`LFFS`, numéro de séquence, CRC32), les autres les données, chaînées
comme une FAT par une table `next[256]` (0 libre, 255 fin de chaîne).
119 entrées de 32 octets (nom de 23 caractères, premier secteur,
taille). Les fichiers 0, 1 et 2 restent la console (`write` et `read` de
newlib : le `type` de Forth est un `write-file` sur le fid 2) ; ceux de
la flash sont numérotés de 10 à 13.

L'écriture passe par un tampon de 4 Ko en RAM vers des secteurs que le
répertoire en cours marque libres ; `close-file` écrit le répertoire
dans la copie inutilisée avec un numéro de séquence plus grand :
remplacer un fichier est atomique, et une coupure de courant laisse
l'ancien état (le montage prend la copie la plus récente dont le CRC est
bon). La lecture utilise directement la mémoire XIP. Chaque secteur est
effacé puis programmé par `flash_range_erase` / `flash_range_program`,
interruptions coupées (environ 45 ms et 7 ms), ce qui arrête un instant
l'USB. `ls`, `cat`, `rm` viennent de `common/filetools.fs` par
`OPEN-DIR` et `READDIR` (`ports/pico/bindings.fs` donne `read-dir`) ;
`resize-file` n'accepte qu'une taille non plus grande et `flush-file` ne
fait rien (les données sont écrites à la fermeture), donc les blocs ne
marchent pas. Le tas de la puce est de 180 Ko (le démarrage avec
`phase_filetools.fs` prend environ 17 Ko de plus qu'avant).

Dans `out/pico-sim` la flash est un tableau de 1 Mio avec la sémantique
d'une flash NOR (une écriture ne peut que mettre des bits à 0, un
effacement les met à 1), gardé entre deux lancements dans le fichier
nommé par `LUGFORTH_PICO_FLASH`. Essayé là : créer, remplacer, lire,
`ls`, `cat`, `rename-file`, `delete-file`, `include`, le nombre de
secteurs libres, 48000 octets dans un fichier, un nom de 24 caractères
(erreur 22), un fichier absent (erreur 2), un fichier laissé ouvert à la
sortie (l'ancien reste), les fichiers après un redémarrage, et 10000
octets au hasard envoyés par `tools/pico_put.py` (comparés à
l'image de la flash). Pas essayé sur une carte : les vrais appels
d'effacement et de programmation, les arrêts de l'USB, et si un
reflashage par UF2 garde les fichiers (il devrait : il n'efface que les
secteurs qu'il écrit, alors que `flash_nuke` et `picotool erase`
effacent tout). Un piège rencontré : la première version envoyait le
`write-file` de la console vers la flash, et le simulateur plantait au
démarrage, avant la bannière.
### Morceaux aléatoires (examples/music/abc_random.fs)

Un petit générateur de texte ABC pour le PC, le Pico et l'ESP32. Il
n'utilise que `random` et `rand-seed` de common/ansi_compat.fs, dont les
bits de poids faible donnent la même suite en cellules de 32 et 64 bits
: la graine 1234 donne le même morceau sur le PC et dans out/pico-sim.
Un morceau fait 12 mesures à 4/4 avec les notes d'une des dix tonalités
(pas d'altérations à écrire : les notes sont des degrés de la gamme de
do et la ligne K: met les dièses et bémols), trois phrases de quatre
mesures tirées de cinq progressions d'accords (majeur ou mineur
naturel), la dernière phrase finissant sur V puis I. La voix 1 est un
arpège de l'accord en croches et noires, montant et descendant sur la
fondamentale, la tierce, la quinte et l'octave ; la voix 2 est, mesure
par mesure et selon un mode choisi pour le morceau, un accord entier ou
deux demis, une basse fondamentale-quinte, ou quatre noires de l'accord
allant à l'inverse de la mélodie. Le texte va dans deux tampons (1600 et
1000 octets), le second étant ajouté au premier.

Le lecteur est celui de la carte. ports/pico/abc.fs et
ports/esp32/abc.fs appellent `halt?` tous les 16 blocs du mélange (et
dans l'arpège) : le mot donné à `abc-halt-with` ou, par défaut, une
touche sur la liaison série. `random-music` donne son propre mot, qui
regarde le bouton (`music-button` : un GPIO avec rappel au plus, appuyé
à 0) et les touches. Écrit pour le Pico et essayé dans out/pico-sim, où
les mots gpio et pwm sont des bouchons : le mot du bouton rend vrai et
pose la demande, une touche termine la boucle. Sur le PC et dans le
navigateur le lecteur boucle lui-même le morceau (`abc-loop`) et on
interroge les touches, une touche quelconque demandant un autre morceau
; le fichier charge `sdl2-abc` tout seul s'il n'y a pas de lecteur. La
page web est `abc_random.html` (ports/web) : ses boutons tapent `N
web-tune` à l'invite (`abc_random_page.fs` : fait le morceau de la
graine N, envoie son texte ABC à la page, le boucle avec `abc-loop`), et
la page dessine elle-même la partition en SVG (deux portées, sans
ligatures) et montre le texte et une case pour la graine. Les boutons
appellent `ensureAudio` dans le clic ou le toucher : sur Firefox pour
Android le son ne démarrait pas depuis la console `?run=`, où rien n'est
touché avant le début du morceau ; la page se charge avec
`lugNoKeyboard` pour que le clavier intégré du téléphone ne la couvre
pas. La version console reste
`terminal.html?run=abc_random.fs,abc_random_web.fs` (`abc_random_web.fs`
appelle seulement `random-music`) ; essayé dans
Chromium sans écran par le protocole DevTools (le morceau est annoncé,
une touche en donne un autre), le son lui-même pas entendu. `save-tune`
n'est défini que là où `w/o` existe, donc pas dans le navigateur.
examples/music/abc_random_tests.fs lit 200 morceaux avec le lecteur de
lib/abc.fs (deux voix, 12 mesures chacune) et vérifie qu'une graine
donne le même texte (`make -C examples test-ports`). Pas essayé avec un
vrai bouton, ni sur une carte ESP32. Pièges : `defined?` ne s'emploie
pas dans une définition (les parties conditionnelles sont compilées au
niveau supérieur) ; `?do` avec un compte négatif part dans le décor
(`t+note` teste d'abord l'octave) ; l'invite du Pico coupe une ligne à
200 caractères, ce qui a aussi coupé un long bouchon de test.


## Pico 2 (RP2350) - 2026-12-05

`ninja pico` construit aussi `out/pico2/lugforth-pico2.zip` : les
mêmes sources de `ports/pico`, configurées avec `-DPICO_BOARD=pico2`
(plateforme `rp2350-arm-s`, les cœurs Cortex-M33 : FPU simple
précision, et les flottants de Lugforth sont des `float` ; les cœurs
RISC-V Hazard3 n'en ont pas). Il a fallu :

- Passer le sous-module pico-sdk (partagé avec pico-ice) de 1.5.1 à
  2.3.1, le RP2350 n'existant qu'à partir de 2.0.0. Avec 2.x, pico-ice
  ne passait plus l'édition des liens : `unlink` et `rename` de newlib
  demandent `_unlink` et `_link`, que 1.5 fournissait vides ;
  `ports/pico-ice/main.c` a maintenant des fonctions qui échouent avec
  ENOSYS.
- `ports/pico/mixer.h` : `TIMER_IRQ_0 + alarme` n'existe pas sur le
  RP2350 (deux minuteries) ; `hardware_alarm_get_irq_num(alarme)`
  marche sur les deux.
- `ports/pico/main.c` : un tas de 400 Ko avec `PICO_RP2350` (l'édition
  des liens laisse 476 Ko entre la fin du bss et la pile), 180 Ko sur
  le RP2040.

Vérifié : les deux `.uf2` et pico-ice se construisent ; le fichier du
Pico 2 a 664 blocs de la famille `rp2350-arm-s` et le bloc absolu que le
SDK met en tête (erratum E10) ; `readelf` donne `8-M.MAIN` avec `FPv5`.
Le simulateur démarre et ses fichiers marchent. Le Pico (RP2040)
recompilé avec le SDK 2.3.1 fonctionne sur sa carte (2026-12-05). Pico 2
pas essayé sur une carte : la console USB, les fichiers en flash (flash
de 4 Mo, le dernier mégaoctet), l'alarme du mélangeur, l'ADC et le PWM.
L'erratum E9 (une résistance de tirage interne vers la masse peut
bloquer une entrée à l'état haut) est signalé dans
`ports/pico/README.txt`.

## DOS (ports/dos) - commencé le 2026-10-31

`lugforth.exe` construit avec le compilateur croisé DJGPP (gcc 12.2,
des versions de github.com/andrewwutw/build-djgpp; Debian et Ubuntu
n'ont que `binutils-djgpp`, ni gcc ni libc: `ports/dos/install-djgpp.sh`,
ou `make -C ports/dos djgpp`, le télécharge, vérifie son SHA-256 et le
décompresse dans `/opt/djgpp-x` ou `~/.local/djgpp-x`, où le Makefile
le cherche): mode protégé
32 bits, cellules de 32 bits, tas de 4 Mo. Première étape faite:
l'invite en mode texte et les fichiers. `main.c` interprète les codes
ANSI en appels conio (sans ANSI.SYS), traduit les touches spéciales du
BIOS en séquences de terminal, utilise `uclock` pour MS-TICKS, les
signaux pour les fautes (`setjmp` dans FAULT_ENTRY), stdout en binaire
quand il est redirigé. `files.h` donne l'API `fat_*` des cartes sur la
libc de DJGPP (errno ramené aux numéros d'Unix, répertoires lus par
findfirst/findnext), si bien que BM_FILES_SUPPORT de
ports/baremetal/builtins.h et ports/baremetal/files.fs servent tels
quels; le vocabulaire `dos` s'appelle aussi `rpi` pour
common/pager.fs. La libm de DJGPP n'a pas `fmin` / `fmax` (définis dans
main.c).

Deuxième étape faite le même jour: les mots `sdl2`. `video.h` choisit
le plus petit mode VESA de 32 bits à framebuffer linéaire qui contient
l'écran (projeté par `__dpmi_physical_address_mapping`, écrit par un
pointeur proche: `_CRT0_FLAG_NONMOVE_SBRK` le garde valable) et laisse
ports/baremetal/screen.h y dessiner comme sur les cartes; tant qu'il
est ouvert, le clavier est lu par interruption (IRQ 1, enchaînée par
`_go32_dpmi_chain_protected_mode_interrupt_vector`, si bien que le
Ctrl+Pause de DJGPP et le BIOS tournent encore; la copie du BIOS est
vidée) et les codes de balayage du jeu 1 vont à input.h comme codes de
touches Linux; la souris par l'INT 33h. `close-screen` remet le mode
texte 3 (et `atexit`). `sb16.h` est une sortie Sound Blaster 16 pour
ports/baremetal/mixer.h, sur le modèle de hda.h: 44100 Hz 16 bits
stéréo, DMA auto-init sur le canal haut de `BLASTER`, un anneau de
8192 trames en mémoire conventionnelle rempli derrière la position du
DMA à chaque pause. screen.h se compile maintenant sur un i386 32 bits:
`line_wide` (int64_t sans `__int128`) et pas de `sfence` sans SSE. Dans
DOSBox 0.74 le casse-briques tourne au zoom 2: aucun mode 32 bits à
framebuffer linéaire ne contenait ses 960x720 au zoom 3, et `screen`
baisse le zoom.

Troisième étape: `make stage` (tools/dos_stage.py) fait out/dos/disk
avec tous les noms coupés en 8.3 comme DOS les coupe (base 8, extension
3): un DOS sans noms longs (DOSBox compris, vérifié) coupe de la même
façon les noms qu'un programme ouvre, si bien que les noms longs des
sources (`include games/gfx_breakout.fs`, `needs eval_copy.fs` dans
editor.fs) trouvent les fichiers; deux noms qui se confondraient sont
signalés. `ed` et `writhdeck` sont lus dans LIB à côté du programme
(`home`: le dossier de argv 0). `lugforth prog.fs` (autoboot.fs, comme
sous Linux). L'interpréteur ANSI de main.c a le retour à la ligne
différé d'un terminal: un caractère dans la dernière colonne ne passe à
la ligne suivante qu'au caractère suivant (la ligne d'état de ed sur la
dernière ligne faisait défiler l'écran et cachait le texte).
editors/editor.fs garde maintenant les couleurs de ses thèmes dans une
table d'octets: le littéral de 48 bits d'avant ne tenait pas dans une
cellule de 32 bits (mauvaises couleurs des nombres et des noms avec des
cellules de 32 bits).

Quatrième étape: DOSBox-X (apt) comme second émulateur:
`DOSBOX=dosbox-x` lance le même test (tout sauf l'enregistrement des
bips: ses raccourcis sont F12 + ..., pas Ctrl+F6), `DOS_LFN=1` avec DOS
7.1 et les noms longs. Avec les noms longs DOS ne coupe plus les noms:
files.h réessaie un chemin qui n'existe pas coupé en 8.3 (`path_short`,
la règle de dos_stage.py). Un mode VESA 16 bits (5-6-5) quand aucun mode
32 bits ne contient l'écran même au zoom 1 (les 484x640 de 2048: le S3
de DOSBox n'a le 1024x768 qu'en 16 bits): screen.h dessine dans une
copie en RAM, `dos_fb_flip` convertit les lignes qui ont changé (memcmp
avec la copie du flip précédent); `dos_fb_open` refuse le 16 bits tant
qu'un mode 32 bits existe au zoom 1, si bien que sdl2.fs baisse plutôt
le zoom (le casse-briques reste au zoom 2 en 32 bits: convertir
960x720 à chaque flip était trop lent dans DOSBox, la balle ne bougeait
pas). Les deux sont des macros sur les fonctions de screen.h (`#define
fb_flip dos_fb_flip` après screen.h, avant builtins.h). Pièges
rencontrés: un programme qui ne finit jamais avec stdin redirigé (un
jeu) a rempli le disque de sa sortie, lancer DOSBox sous `ulimit -f`;
un Xvfb tué par SIGKILL laisse /tmp/.X<n>-lock et le suivant ne démarre
pas sur cet affichage (le test utilise `-displayfd` et SIGTERM).

Turnkey : `lugforth --turnkey prog.fs [prog.exe [données...]]` (autoboot.fs
pour la liste et l'écriture, `bundle_*` de files.h pour la lecture) : le
.exe est lugforth.exe + les fichiers + un index + un trailer de 16 octets
("LFTK", offset de l'index, nombre, fichier principal) ; au démarrage
main.c le cherche dans argv[0] (DJGPP donne le chemin complet) ; `ok`
(platform.fs) saute alors la bannière et autoexec inclut le fichier
principal puis dit bye. Les fichiers sont trouvés par le nom que reçoit
`open-file` (minuscules, `/`, sans `./`) ; la liste vient d'un balayage
du texte des sources, pas de leur exécution.

Test: `make -C ports/dos test` (tools/dos_test.py, 47 vérifications):
DOSBox 0.74 sans fenêtre, `lugforth < in.txt > out.txt`, puis DOSBox
dans une fenêtre de Xvfb où xdotool tape, l'écran relu par le mot
`screen-char`, deux bips enregistrés par DOSBox lui-même (Ctrl+F6 écrit
un wav dans le dossier `captures` de sa configuration, mesuré avec les
fonctions de baremetal_qemu_test.py), le casse-briques par captures
d'écran (`import -window root rgb:`). DOSBox a besoin ici de
`SDL_AUDIODRIVER=dummy`, sinon il s'arrête faute de carte son. DOSBox n'a pas d'hôte DPMI: `make hdpmi` télécharge
HDPMI32 (extenseur DOS HX, freeware) depuis sa version sur GitHub
(delorie.com, d'où vient CWSDPMI, n'est pas joignable depuis les
sessions dans le cloud). Les fichiers créés par DOSBox ont des noms en
capitales côté Linux.

Fait le 2026-11-06: `make image` (tools/dos_image.py: MBR + une
partition FAT16 de 32 Mo faite avec mtools, `mformat -i img@@offset`;
DOSBox 0.74 demande `imgmount -size 512,63,16,65`, DOSBox-X lit le MBR;
le test y lance Lugforth). Le haut-parleur du PC (sb16.h, `spk_*`):
utilisé quand aucune Sound Blaster 16 ne répond, ou après `snd-speaker`;
mixer.h a gagné `snd_skip` (le mélangeur avancé de n trames sans
calculer ses échantillons) et `snd_tone` (le son unique à jouer); le son
ne change qu'à chaque `snd_pump`, et un son lancé après un silence
compte depuis le premier pompage. DOSBox enregistre le haut-parleur
éteint comme un niveau constant, pas zéro: le test cherche le son là où
les échantillons bougent, et mesure le milieu de chaque note avec 0,1 s
de marge (le haut-parleur suit le temps du processeur émulé,
l'enregistrement celui du mélangeur). VGA 13h (video.h, `vga13_*`):
quand aucun mode VESA de 32 ou 16 bits ne contient l'écran au zoom 1, ou
après `-1 vga13`; une copie en RAM à la taille du programme, réduite à
chaque flip dans le 320x200 (pixel le plus proche, proportions gardées),
palette 3-3-2 (les bleus foncés deviennent noirs). `make bootimage`
(2026-11-06): notre code de MBR (ports/dos/mbr.S, 177 octets, LBA sinon
CHS), le noyau FreeDOS 2043 (téléchargé, SHA-256 vérifié, pas dans le
dépôt), son secteur de démarrage FAT16 fait par son SYS dans DOSBox-X
(`sys c:\ d: c:\bs.bin /BOOTONLY /OEM:FD /FORCE:BIOSDRV`: DOSBox 0.74
refuse, « Sector size is not 512 but 0 »; sys.com est compressé, ses
secteurs de démarrage ne s'en extraient pas), un CONFIG.SYS avec
`INSTALL=C:\HDPMI32.EXE -r` et `SHELL=C:\LUGFORTH.EXE` (pas besoin de
COMMAND.COM). Testé dans QEMU (SeaBIOS): l'invite s'affiche, autoexec.fs
s'exécute. Piège rencontré dans le test: `>r` tapé hors d'une définition
(dans autoexec.fs) ne garde pas la valeur; prendre une `value`. Pas
prévu (2026-11-06): `graphic`, qui demanderait une console graphique;
l'invite reste en mode texte. La souris n'est pas testée (celle de
DOSBox suit le pointeur X, pas essayé). Pas essayé sur un vrai PC,
FreeDOS ni Windows 9x.

## Le disque en matériel nu et la clé USB

Les dossiers de `examples/` sont gardés (`include games/gfx_snake.fs`,
`system/varvara/varvara_rpi.fs`), avec `lib/` (éditeurs), `MANUAL.md` et
`12_WORDS.md` (docs/), `autoexec.fs`. Construit par les Makefile de
ports/rpi (`disk`) et ports/efi (`usb`, `stage`).

## SDL2 sur une console texte Linux (KMSDRM, sans X)

Signalé le 2026-10-29, testé par le mainteneur sur un tty (Ubuntu
24.04, SDL 2.30.0, pilote NVIDIA propriétaire 595): `out/posix/lugforth`
lancé depuis un tty, sans serveur X ni Wayland, ouvre ses fenêtres
`sdl2`. Le binaire est lié à la libSDL2 du système, qui a sous
Debian/Ubuntu le pilote vidéo KMSDRM (libdrm, libgbm): sans `DISPLAY`
ni `WAYLAND_DISPLAY`, SDL le choisit seul et dessine par DRM/KMS.
Clavier et souris viennent alors d'evdev: il faut être dans le groupe
`input` (ou root). Pour le forcer: `SDL_VIDEODRIVER=kmsdrm`.
`lugforth-static-sdl` ne peut pas: son SDL est compilé pour X11
seulement. Depuis 2026.10.29.5, `con-open` (`sdl2_console.fs`) ne
refuse plus d'ouvrir la fenêtre de la console quand `DISPLAY`,
`WAYLAND_DISPLAY` et `SDL_VIDEODRIVER` sont tous absents. Impossible à
tester depuis une session graphique (`kmsdrm not available` tant qu'un
autre client tient le maître DRM).

Ce qu'on a trouvé sur ce tty (2026-10-30):

- `gfx_magnoquill.fs`, `gfx_mouse_test.fs`, `gfx_demo.fs` et
  `desktop.fs` tournent, avec le son, sans `SDL_AUDIODRIVER` ni
  `AUDIODEV` (`alsa`, `pulseaudio` et `pipewire` marchent tous). Les
  premiers essais du démo et du bureau se sont figés; avec
  `SDL_AUDIODRIVER=dummy` non, et les essais suivants non plus: la
  cause n'a pas été trouvée. Ouvrir et jouer du son seul n'a jamais
  bloqué, quel que soit le pilote.
- SDL n'affiche **aucun curseur de souris** sous KMSDRM (les clics
  marchent). Depuis 2026.10.30.6, `flip` (`ports/posix/sdl2.fs`) dessine
  une petite flèche en `mouse-x mouse-y` quand `screen` a trouvé le
  pilote `KMSDRM` (`soft-cursor`; SDL écrit le nom en majuscules, la
  première version comparait avec `kmsdrm` et ne marchait jamais), sauf
  si le programme a demandé `0 cursor` (comme `gfx_mouse_test.fs`, qui
  dessine sa propre croix). Le bureau y montre aussi son image cinq
  fois par seconde. Pas dessinée par la console SDL (`sdl2_console.fs`)
  ni par `varvara.fs`, qui présentent l'image eux-mêmes.
- `Error including: ...gfx_demo.fs` après Échap est un `-9` intercepté
  (erreur de segmentation) dans `SDL_DestroyWindow`, et aussi dans
  `SDL_Quit` (qui détruit les fenêtres), une fois des images
  affichées (une fenêtre ouverte et refermée sans rien dessiner ne
  plante pas). Sans doute un défaut KMSDRM/GBM de SDL 2.30.0 avec le
  pilote NVIDIA (pas prouvé). Fermer l'audio d'abord, attendre 300 ms
  ou détruire la fenêtre avant le renderer n'a rien changé. Le message
  est sans gravité: le tty reste utilisable.
- **Ne pas sauter `SDL_DestroyWindow` ni `SDL_Quit` sous KMSDRM** pour
  éviter ce message (essayé en 2026.10.30.2, annulé): le démo s'est
  affiché, puis le tty était mort (plus de clavier; le mainteneur a dû
  tuer lightdm), très probablement parce que `SDL_Quit` rend la console
  et le clavier. Pareil après avoir tué un programme qui tient l'écran.
  Si le clavier est mort, depuis une autre console `sudo kbd_mode -u -C
  /dev/tty1` peut aider (non testé).
- Carte son: `AUDIODEV=plughw:0,0`, que `main.c` impose au binaire
  statique, serait faux sur ce PC (la carte 0 est le HDMI NVIDIA, sans
  périphérique 0; la carte son est la carte 1, `plughw:1,0`).
- `make -C examples smoke`: `gfx_magnoquill.fs` ne s'est pas arrêté
  sous `timeout 5` sur ce PC (pilotes factices, aussi avec l'ancien
  `sdl2.fs`), alors qu'il tourne bien à la main. Non compris.

## SDL2 sur Windows et macOS

Les liaisons de `ports/posix/sdl2*.fs` demandent leur bibliothèque par
un mot (`sdl2-lib`, `sdl2-ttf-lib`... dans `ports/posix/posix.fs`: noms
Linux `.so.0`, `.dylib` de macOS cherchés dans le système puis dans les
dossiers de Homebrew). Sous Windows `ports/windows/windows_sdl2.fs` fait
un petit vocabulaire `posix` (`shared-library` = `dll`, `sign-extend`,
`SDL2.dll`...) et `sdl2` / `sdl2-ttf` incluent `lib/sdl2.fs`,
`lib/sdl2_ttf.fs` (copies des fichiers posix, mises dans le zip par le
job `windows`: les sources sont trop grosses pour la chaîne MSVC du
démarrage). Ce job télécharge les DLL officielles de SDL2 et SDL2_ttf et
lance `ports/windows/sdl2_test.fs` (pilotes factices). Testé: Windows
(fenêtre, pixel, TTF) et macOS (`sdl2_tests.fs`, 38) en CI le
2026-10-23, version 2026.10.23.2. Non embarqués: SDL2_image, SDL2_mixer.
La fenêtre console (`--gui`, `gui`) est le `sdl2_console.fs` et le
`sdl2_console_ttf.fs` de posix, copiés dans `lib/`, avec plus de mots
dans la cale `posix` (`sysfunc` par msvcrt.dll, `dlsym`, `readdir`,
`.d_name`, `.d_type`, `isatty`, un `termios` avec `form-hook`) et `win?`
dans la console (OS=Windows_NT: pas de test DISPLAY,
`%APPDATA%\lugforth`, `C:/Windows/Fonts`). Le menu Examples parcourt
trois niveaux de dossiers sur toutes les plateformes. Dossiers Windows:
`ports/windows/windows_dirs.fs` (FindFirstFile); chemins: `/` devient
une barre oblique inverse dans `open-file`, `ends/` connaît les deux.
Pièges rencontrés en testant sous wine (`wine lugforth.exe t.fs` avec la
sortie écrite dans un fichier: la sortie de la console n'est pas sur
stdout): `[']` ne marche pas à l'invite (utilisez `'`), et (avant
2026.10.27.2) `<# #s #>` prenait une seule cellule.

## macOS (ports/posix)

Corrigé en 7.0.11.16 sans Mac sous la main, en lançant le job `macos` de
`.github/workflows/release.yml` (la branche `macos-fix` avait un job
`macos-test.yml` avec des étapes de traçage: `fs_usage`, `sample`, une
session pty). Le démarrage bouclait à cause d'Apple arm64:
- un appel par un pointeur `(...)` met chaque argument sur la pile, donc
  `common/calls.h` a, pour `__APPLE__` + `__aarch64__`, une conversion
  par nombre d'arguments; `open`, `fcntl` et `ioctl` sont variadiques,
  donc `DLSYM` (ports/posix/main.c) fournit pour eux des enveloppes à
  arguments fixes;
- arm64 ne piège pas une division entière par zéro: `DIV0_CHECK`
  (common/primitives.h, défini pour aarch64 dans main.c) lève SIGFPE;
- les nombres que Darwin change (options de `open`, `EAGAIN`, la
  disposition de `termios`, les sockets, les décalages de `dirent`...)
  viennent des en-têtes C depuis la version 2026.11.28.4 (`sysconst`,
  ports/posix/host.h). Vérifié en CI, avant ce changement, sur
  macos-latest (arm64): tous les tests passent (229), et une session pty
  (invite, `1 2 + .`, complétion par Tab, `bye`). Non vérifié: la
  console SDL2, les éditeurs, les sockets (sockets.fs a les constantes
  Linux; `sockaddr` a un octet de longueur sous Darwin), x86_64 (seule
  la moitié arm64 du binaire universel a tourné), une vraie taille de
  terminal (`form` donnait 0 0 dans le pty de la CI). Le binaire n'est
  pas signé: `xattr -d com.apple.quarantine lugforth` ou clic droit,
  Ouvrir. Un commentaire `( ... )` ne doit contenir aucun `)` interne:
  il terminait un commentaire trop tôt et le démarrage plantait sans
  message.

## Haiku et RenkuOS (ports/posix) - 2026-11-28

RenkuOS est un fork de Haiku ; son `uname` annonce Haiku. La suite dit
Haiku pour les deux, et n'a été testée que sur RenkuOS (R1
beta6+development, hrev60072+1284, x86_64, dans VirtualBox, g++ 15.3).
Il faut `pkgman install python3.12 ninja` et une commande
`python3`
(`ln -s /boot/system/bin/python3.12 ~/config/non-packaged/bin/python3`).
64 bits seulement : pas le système `x86_gcc2h`.
- Liaison avec `-lnetwork`, sans `-ldl` (`configure.py`).
- Les programmes sont chargés à une adresse aléatoire : `main.c` pose
  `DISABLE_ASLR` et se relance, pour que `restore` accepte l'image d'une
  autre exécution. Les processus fils héritent de la variable.
- Haiku numérote beaucoup de constantes à sa façon (drapeaux d'ouverture
  et de `mmap`, `errno` négatifs, signaux, horloges, `termios`,
  sockets). Les fichiers de ports/posix ne contiennent presque plus de
  nombres qui changent avec le système : ils les demandent au
  compilateur C par leur nom, `sysconst O_CREAT` (une constante) ou `[
  host: d_name ] literal` (posix.fs) ; la table est dans
  ports/posix/host.h. `on-mac?` et `on-haiku?` restent pour les
  différences de comportement. Encore écrits à la main : `RTLD_LAZY` et
  `RTLD_NOW` (posix.fs ; 0 et 1 sur Haiku), et les drapeaux Linux du
  terminal dans editors/editor.fs et lib/blocks_editor.fs (`IEXTEN`
  vaut $200 sur Haiku, pas $8000).
- Un `dirent` n'a pas de `d_type` : `dirent-type!` (main.c) le calcule
  avec `fstatat`.
- Le mode brut met `VMIN` à 1 (tous les systèmes) : avec 0, une lecture
  bloquante revient aussitôt et `key` répond -1 sans fin.
- `fcntl` refuse les drapeaux sur `/dev/null` : `delay-mode` et
  `nodelay-mode` ignorent son résultat.
Vérifié : `ninja posix` (tous les tests), une session dans un terminal
par ssh (saisie, historique, `ms`, `bye`), `ed` et `writhdeck` dans
`tools/editors_pty_test.py` (sa mesure du processeur au repos demande
`/proc`, que Haiku n'a pas). SDL2 : la plupart des exemples marchent
dans une fenêtre. Pas vérifié : les sockets. Les fils d'exécution
(`lib-needs pthreads.fs`, `lib/pthreads_tests.fs` : 9 passent,
2026-12-05) marchent bien que `libpthread.so` n'y existe pas.

Polices de la fenêtre console: cherchées dans `/boot/system/data/fonts`,
`/boot/system/non-packaged/data/fonts` et les deux dossiers de
`~/config`; Noto Sans Mono est celle par défaut. Elle ne se déclare pas à
chasse fixe: une police nommée `Mono` dont le `i` est aussi large que le
`M` compte donc aussi. `desk` cherche encore les polices DejaVu de Linux.

Redimensionner la fenêtre console avec `graphic` ouvert: sans problème à
l'invite (essayé avec
`hey lugforth set Frame of Window 0 to "BRect(...)"`); pendant qu'un
programme Forth tourne avec le dessin ouvert, un redimensionnement peut
encore arrêter Lugforth (voir PITFALLS_fr.md, cible de rendu). Une
fenêtre `screen` redimensionnée pendant sa boucle a tenu.

Le MIDI par SDL2_mixer y est refusé (`midi-guard`, sdl2_mixer.fs), airs
ABC compris ; les sons (WAV) et `beep` ne sont pas concernés. Constaté
avec un programme C, sans Lugforth (SDL2_mixer 2.8.1, fluidsynth
2.1.8) :
- sans soundfont : le MIDI Kit lance `MidiEventThread` (priorité 120) et
  `MidiRunThread` (110), temps réel, environ 37 % d'un processeur chacun
  pour trois notes. Dans une machine virtuelle à un processeur,
  `gfx_roguelike.fs` a figé tout le système ; avec deux il reste
  utilisable.
- avec un soundfont dans `SDL_SOUNDFONTS` : erreur de segmentation.
  `new_fluid_synth` de libfluidsynth appelle `delete_fluid_synth` de
  `libmidi.so`, que SDL2_mixer lie et qui exporte sa propre copie de
  FluidSynth.
Que ce soient les fils temps réel qui figent un processeur unique est
déduit, pas mesuré.

## ed et writhdeck sous gforth

`gforth ports/gforth/writhdeck-gforth.fs` (puis `ed fichier`,
`writhdeck fichier` à l'invite; testé avec gforth 0.7.9). Les fichiers
de `ports/posix` ne sont pas changés: le chargeur découpe le texte Forth
entre `r|` et la barre fermante, l'écrit dans
`/tmp/lugforth-gforth-body.fs` et l'inclut, par-dessus la couche gforth
`ports/gforth/lugforth.fs` (depuis 2026.12.23.6 ; avant, `compat.fs`,
fondu dedans). Sans gcc, ou avec `LUGFORTH_NO_CC`, la couche lit
`nocc.fs` à la place des appels C de `ccall.fs`. Elle fournit ce qui
manque à gforth: les vocabulaires
`ansi internals posix termios`, `z"` et `z>s`, `bytes`, `sysfunc`
(associé à des mots `sf-*`: getenv, mkdir, chdir, getcwd, remove,
rename, time), `readdir` / `.d_name` / `.d_type` sur `read-dir`, les
mots ANSI de `common/ansi.fs`, `ms-ticks`, et `<#` prenant une cellule
comme dans ueForth (plus nécessaire depuis 2026.10.27.2: `<#` prend un
double, comme dans gforth). Le mode brut est `stty raw -echo`. Pièges:
gforth compile dans une liste de mots hors de `forth` au démarrage
(`forth-wordlist set-current` d'abord, sinon `only forth` perd les
vocabulaires); les `{ locales }` sont refusées hors d'une définition;
les chemins de `included` sont relatifs au fichier qui inclut.
`python3 tools/editors_pty_test.py ports/gforth/writhdeck-gforth.fs`
lance le même test pty que pour la version native (tous passent).

## Exécutable Windows compilé avec MinGW (sans Visual Studio)

`ninja windows-mingw` (demande `x86_64-w64-mingw32-gcc` et `windres`)
construit `out/windows-mingw/lugforth.exe` sous Linux à partir du même
`ports/windows/main.c`, puis lance `ports/windows/mingw_test.fs` sous
wine. Différences avec la version MSVC, toutes dans `main.c` /
`interp.h`: `*/` emploie `__int128` au lieu de `_mul128/_div128`; MinGW
n'a pas de `__try`, donc un gestionnaire d'exceptions vectorisé fait un
`longjmp` vers `forth_run` (la division par zéro donne -10, une adresse
invalide -9, comme avec MSVC); l'exe est un programme *console*
(`-DLUGFORTH_CONSOLE`, `main` appelle `WinMain`), donc stdout, les tubes
et la sortie sous wine marchent. La CI compile encore avec MSVC. Avec
cet exe, tout `ports/windows/sdl2_test.fs` de la CI passe sous wine
(SDL2.dll et SDL2_ttf.dll du paquet de la CI, un TTF quelconque copié
dans `drive_c/windows/Fonts/arial.ttf` et `consola.ttf`). L'exe MSVC
n'affiche rien sous wine (sous-système graphique).

## Exécutable statique, musl (ports/posix)

`ninja posix-static` -> `out/posix/lugforth-static` (environ 400 Ko,
aucune bibliothèque, tourne sur n'importe quel Linux quelle que soit sa
libc). Demande le paquet `musl-dev` (`x86_64-linux-musl-gcc`;
configure.py le dit quand il manque). Même `main.c` et même démarrage
que `lugforth`, compilé avec `-DLUGFORTH_STATIC`: le Forth du terminal,
`ed`, `writhdeck`, fichiers, sockets, `-e`.

- Un exécutable statique n'a pas de table de symboles dynamique, donc
  `dlsym(RTLD_DEFAULT, "open")` ne trouve rien et le premier `sysfunc`
  faisait boucler le démarrage. `main.c` contient une table (`lug_syms`)
  des fonctions C que les sources `.fs` cherchent par leur nom,
  consultée avant `dlsym`. **Un nouveau `z" nom" n sysfunc` demande son
  nom dans cette table** (les tests de `posix-static` échouent alors au
  chargement, erreur -38).
- `lugforth-static` n'a ni SDL2, ni son, ni fenêtre: ceux-ci font un
  `dlopen` de bibliothèques partagées, ce qu'un exécutable musl statique
  ne peut pas faire. Pour eux voir `lugforth-static-sdl` plus bas.
- La table de noms est générée, pas écrite à la main:
  `tools/static_syms.py` parcourt les `.fs` de `common/` et
  `ports/posix/` à la recherche de `z" nom" n sysfunc|sdl|sofunc` et
  `... dlsym` et écrit `out/gen/static_syms*.h` (déclarations extern par
  étiquette asm, donc pas de conflit d'en-têtes). Une nouvelle liaison
  n'a besoin de rien d'autre que d'être écrite dans un `.fs`.
- Testé: `common/all_tests.fs`, les tests de l'éditeur et de writhdeck,
  `tools/editors_pty_test.py out/posix/lugforth-static`. Pas encore dans
  le workflow de publication (le conteneur Debian 10 n'a pas
  `x86_64-linux-musl-gcc`).

### lugforth-static-sdl (SDL2 dans l'exécutable statique)

`ninja posix-static-sdl` -> `out/posix/lugforth-static-sdl` (environ 5,2
Mo): pareil, avec SDL2 2.30.0, SDL2_image 2.8.2, SDL2_ttf 2.22.0,
SDL2_mixer 2.8.0, freetype 2.13.2, alsa-lib 1.2.11, libX11, libXext,
libxcb et libXau liés dedans. `--gui` (console SDL, police TrueType),
les jeux et exemples graphiques `sdl2` marchent sur n'importe quel Linux
avec un serveur X, quelle que soit sa libc.

- `tools/build_musl_sdl.sh` (lancé par ninja, idempotent) télécharge les
  sources (sha256 vérifié) et les compile contre musl dans
  `out/musl-deps/` (ignoré par git): demande `curl`, `cmake`, `make`,
  `pkg-config`, le réseau la première fois, quelques minutes. X11,
  freetype et alsa-lib sont construits avec autotools
  (`--enable-static`), les bibliothèques SDL avec cmake.
- SDL est construit pour X11 seulement (lié, sans `dlopen`), moteur de
  rendu logiciel (`sdl2.fs` retombe déjà d'ACCELERATED), pilotes vidéo
  dummy et offscreen (donc `SDL_VIDEODRIVER=dummy` et les tests de fumée
  marchent). SDL2_image décode avec stb_image (PNG, JPEG, BMP, GIF...;
  pas de SVG, TIFF, WEBP). SDL2_mixer: WAV, MP3, FLAC, OGG (stb_vorbis)
  et MIDI avec son timidity intégré (demande des patchs d'instruments
  sur l'hôte, sinon silencieux). freetype n'a ni harfbuzz, ni png, ni
  bzip2, ni brotli, ni zlib. **Laissés de côté:** manette, Wayland,
  OpenGL, Vulkan, extensions X11 (xcursor, xrandr, xinput...),
  PulseAudio, PipeWire.
- **Son (alsa-lib):** le coût est d'environ 1 Mo. alsa-lib est LGPL 2.1
  (voir NOTICE: qui distribue le binaire doit permettre le réédition de
  liens, les fichiers objets et le script de compilation suffisent). Une
  alsa-lib statique ne peut pas charger de greffons (`--with-libdl=no`).
  Sur un bureau PipeWire/Pulse (Ubuntu 24.04) le périphérique `default`
  est le greffon pipewire, une bibliothèque partagée: il échoue («
  Cannot open shared library libasound_module_pcm_pipewire.so ») et SDL
  ne trouve aucun périphérique audio. `main.c` fixe donc
  `AUDIODEV=plughw:0,0` (carte 0, avec conversion de format) sauf si la
  variable est déjà fixée; **testé par le mainteneur sur un bureau
  PipeWire: le son marche**. Une autre carte: `AUDIODEV=plughw:1,0 ...`.
  Les lignes ALSA sur le greffon manquant sont réduites au silence; le «
  Couldn't open audio device » de SDL reste. Si PipeWire tenait un jour
  la carte (« busy »), la sortie serait le pilote `disk` de SDL envoyé
  dans `pw-play`. Pas entendu par moi (la session du PC de test n'a pas
  accès à la carte son).
- Le test cmake de Xlib ne peut pas lier une libX11 statique, donc deux
  résultats sont donnés à la main (`HAVE_XGENERICEVENT`,
  `SDL_VIDEO_DRIVER_X11_HAS_XKBKEYCODETOKEYSYM`); sans eux la
  compilation s'arrête dans `SDL_x11events.c` (`XGenericEventCookie` en
  conflit). Le `sdl2.pc` d'une version statique liste les bibliothèques
  comme `-l/chemin/libX11.a`, ce qui ne se lie pas: la ligne d'édition
  de liens est écrite dans `configure.py`.
- `main.c` (`LUGFORTH_STATIC_SDL`): `dlopen("libSDL2...")` (SDL2, image,
  ttf, mixer) renvoie une poignée qui veut dire « cet exécutable »,
  toute autre bibliothèque renvoie 0; `dlsym` avec une telle poignée ne
  cherche que dans la table. `tools/static_syms.py` écrit dans la table
  les noms `SDL_`, `IMG_`, `TTF_`, `Mix_` des mots `sdl`, `sdlimg`,
  `sdlttf`, `sdlmix` (seulement pour cette version).
- Testé ici: `all_tests`, `sdl2_console_tests`, `editors_pty_test.py`,
  `--gui` sous Xvfb (accent tapé avec xdotool, dessiné avec la police
  TrueType), le raycaster, `gfx_roguelike.fs` (planche d'images
  chargée, mixer ouvert) sous Xvfb, un programme C lié de la même façon.
  Non testé: une machine sans bibliothèques X (elle ne devrait pas en
  avoir besoin), les bureaux Wayland seul (XWayland nécessaire), le son
  audible, d'autres claviers que celui de xdotool.
- Pas dans le workflow de publication (le conteneur Debian 10 n'a pas de
  musl-gcc): décision du mainteneur.

## Fenêtres natives (ports/iup, ports/posix/ui.fs) - 2026-11-28

Les mots sont dans `docs/fr/10_UI_fr.md`. `ports/iup/Makefile` télécharge le
dépôt iup-go à un commit fixe et compile sa bibliothèque C (IUP 4.1.0)
avec le relais `lugiup.c` en un seul `out/iup/liblugiup.so`, sans cmake
(Haiku n'en a pas par défaut). Linux: le pilote GTK3; Haiku: le pilote
Interface Kit. Pour passer à un autre commit, comparer les listes de
sources avec `cmake/IUPDriver*.cmake`.

* Lugforth ne peut pas être appelé depuis le C: le relais met clics,
  touches, souris et temporisations dans une file, `ui-run` la lit après
  chaque `IupLoopStepWait` et exécute le mot Forth du numéro.
* Les chaînes vont au C par adresse et longueur. `IupSetAttribute` garde
  le pointeur: le relais utilise `IupSetStrAttribute`.
* La toile est un tampon RGBA du relais, montré comme une image IUP; les
  fichiers PNG sont écrits par `IupImageSave` et lus par le pilote.
* Haiku: `BApplication` ne tourne que dans `IupMainLoop`, qui n'est pas
  utilisé: `hey` se bloque sur l'application, et les demandes d'arrêt du
  système restent sans doute sans réponse. La bibliothèque native
  ci-dessous n'a aucun de ces deux défauts.
* Testé: `make -C ports/iup test` sous Linux et RenkuOS (8 tests). Les
  trois programmes `ui_*` ont été manipulés à la souris et au clavier
  sous Linux avec Xvfb; sous RenkuOS ils ont seulement été affichés. Non
  testé: GTK4, Qt, un fichier choisi dans le sélecteur de Haiku.

### Dans le navigateur (ports/web/ui.fs) - 2026-11-28

Sur un téléphone, le clavier intégré de `platform.fs` tape dans la
console, pas dans une fenêtre : il reste baissé tant qu'une fenêtre
tourne (`context.ui.running`), seul son petit bouton reste, qui le
rappelle jusqu'à la fermeture des fenêtres (2026-12-10, il couvrait le
plateau de `ui_qaranta.fs` au démarrage). Un tap ne donne plus non plus
le focus au champ caché de la console tant qu'une fenêtre tourne : avec
le clavier intégré fermé (« native »), chaque tap sur le plateau
faisait monter le clavier du téléphone (vu sur Android). Essayé avec le
profil Pixel 5 de Playwright, pas sur un vrai téléphone.

`ui-check-item ( a n xt -- w )` (2026-12-10) : une ligne de menu avec
une coche, qu'un clic met ou enlève avant que xt tourne ; `ui-value@`
et `ui-value!` la lisent et la posent. Dans le navigateur un `div` avec
la coche, rangé parmi les widgets pour que son numéro serve comme tel ;
IUP : un item avec `AUTOTOGGLE` (`lug_set_value` traite "item" comme
"toggle") ; Haiku : un `BMenuItem` marqué par la fenêtre à l'arrivée de
son message, son numéro gardé dans un ensemble car ce n'est pas une vue
(écrit à l'aveugle, pas compilé).

Les dialogues du navigateur gardent les retours à la ligne de leur
texte (`pre-wrap`) et font de ses adresses `https://` des liens vers un
autre onglet (2026-12-10). Ni échappement de regex ni barre verticale à
cet endroit : le code est dans une chaîne gabarit JS, dans un bloc Forth
`r|`.

Les mêmes mots, faits d'éléments du DOM, chargés par `ui` (dans
`lugforth.js`). La file des actions et les algorithmes de dessin sont
ceux de `lugiup.c`, donc `ui-pixel@` donne les mêmes valeurs: après un
changement dans l'un, changer l'autre. Tant que la fenêtre tourne, un
écouteur en capture sur `window` garde les touches loin du terminal, qui
les prendrait aux champs de saisie. Les boîtes de dialogue sont des
boîtes de la page: Forth attend avec `yield`. `include`
(`ports/web/utils.fs`) va chercher un fichier servi à côté de la page.
`bye` sur le web relance l'interpréteur pendant qu'il tourne et arrête
la page (les jeux qui finissent par lui demandent un rechargement): `ui`
fait que `terminate` ne fait rien.

Testé dans Chrome sans écran: les vérifications de `ports/iup/tests.fs`
(lancées à la main, `testing.fs` ne s'y charge pas), les trois
programmes à la souris et au clavier, un agent utilisateur de téléphone.
Non testé: Firefox, Safari, un vrai téléphone.


### Windows (liblugiup.dll) - 2026-11-28

`make -C ports/iup windows` compile avec MinGW (gcc et g++) le pilote
Win32 d'IUP et le relais en une seule DLL de 1,3 Mo, qui ne demande que
les DLL de Windows. Le démarrage Windows inclut `ports/posix/ui.fs`; le
vocabulaire posix de `windows_sdl2.fs` donne ce qu'il demande. Les
cellules du relais sont des `intptr_t`: `long` a 32 bits sous Windows.
La DLL porte un manifeste (`windows.rc`) et l'active avant `IupOpen`,
pour les contrôles d'aujourd'hui (comctl32 6), `lugforth.exe` n'en ayant
pas. Dans `release.yml`, `mingw-build` compile la DLL; les deux jobs
Windows lancent les tests de `ports/iup/tests.fs` et
`ports/windows/ui_test.fs` sur la machine, et mettent la DLL et les
licences d'IUP dans leur zip (les contrôles à l'ancienne ne donnent
qu'un avertissement).

Testé sous wine 9: les 8 tests, les trois programmes `ui_*` affichés.
Non testé: un vrai Windows (la release sera la première fois), comctl32
6 (wine répond 5.81 même à un programme avec manifeste), les programmes
manipulés à la main, les noms de fichiers accentués, un écran à haute
résolution, la fenêtre console (`--gui`) avec `ui`.

### Bibliothèque Haiku native et paquet (ports/haiku) - 2026-11-28

`lughaiku.cpp` exporte les fonctions `lug_*` de `lugiup.c`, écrites sur
l'Interface Kit: `ui.fs` est le même, et `ui-find` la prend avant IUP.
Les pixels et les algorithmes de dessin sont partagés
(`ports/iup/pixels.h`, `canvas.h`). BApplication tourne dans son propre
fil, les fenêtres dans les leurs: chaque accès à une vue verrouille la
fenêtre, et les messages ne font que mettre des numéros dans la file,
que `lug_wait` lit. Avec `--gui` l'application est celle de SDL, et les
fenêtres s'y rattachent.

`make -C ports/haiku package` (`package.sh`) écrit
`out/haiku/lugforth-VERSION-1-x86_64.hpkg`: `bin/lugforth`,
`lib/liblughaiku.so`, `data/lugforth/examples`, la documentation,
`apps/Lugforth` (un script, `lugforth --gui`) et son entrée de Deskbar.
`IUP=1` ajoute `liblugiup.so` avec les licences d'IUP. Il n'exige pas
SDL2: Lugforth marche sans dans le Terminal, la description dit quoi
installer (les paquets n'ont pas de champ "recommends") et l'entrée de
Deskbar l'affiche dans une alerte. Rien ne le publie: HaikuPorts n'est pas visé
(il refuserait sans doute du code écrit avec des outils d'IA), et Spritz
Depot, le dépôt tiers de RenkuOS, ne compile rien: l'auteur fournit le
`.hpkg` (par exemple un fichier de release) et une petite fiche avec un
identifiant qui ne change jamais et le sha256,
<https://spritzdepot.desktoponfire.com/publish>.

Testé sous RenkuOS: les 8 tests de `ports/iup/tests.fs`; les quatre
boîtes de dialogue ouvertes et fermées avec `hey`; les trois programmes
`ui_*` affichés et vus; le paquet listé, extrait dans un dossier
temporaire et lancé de là. Non testé: les programmes manipulés à la main
(souris, clavier), un fichier choisi dans le sélecteur, le paquet
installé, son entrée de Deskbar.

### Le paquet dans la CI

`release.yml` a un job `haiku`: GitHub n'a pas de machine Haiku, l'action
`vmactions/haiku-vm` (<https://github.com/vmactions/haiku-vm>, MIT,
figée sur un commit, avec un jeton qui ne fait que lire) démarre donc une
machine virtuelle Haiku r1beta6 x86_64, où tournent `ninja posix` et
`make -C ports/haiku test package`; les tests `ui` y passent. Le paquet
prend le nom `lugforth-vX-haiku-x86_64.hpkg`. La release attend ce job
(Spritz Depot suit la dernière release et cherche ce fichier): s'il casse
pour une raison extérieure au projet, le relancer, ou retirer `haiku` des
`needs` de `release` et ajouter le paquet à la main.
Vu une fois: `lugforth-mini` a fini `common/all_tests.fs` avec le code
255, le second passage a réussi (25 passages dans la VM RenkuOS sans
échec); le job montre maintenant la fin des sorties des tests.

Le lanceur `apps/Lugforth` démarre `lugforth --gui` (et `alert`) comme
une nouvelle équipe, jamais avec `exec`: lancé depuis le menu, le script
est enregistré par le roster sous son propre fichier, et une
BApplication qui prend sa place (celle de SDL) reste à deux fils,
attendant qu'on lui dise qu'elle est prête, sans fenêtre. Pour l'essayer
sans la Deskbar, appeler `BRoster::Launch` sur un lien symbolique vers le
script sans résoudre le lien d'abord: résolu, le problème n'apparaît pas.

Le paquet porte l'icône `ports/haiku/lugforth.hvif` (le format vectoriel
de Haiku, écrit par `tools/make_logos.fs`) dans l'attribut `BEOS:ICON` de
`apps/Lugforth` et `bin/lugforth`.

## Cœur Rust (ports/rust) - 2026-12-10

Un second noyau en Rust pour Linux x86-64, pour comparer avec celui en
C: le même boot Forth, la même disposition en mémoire.

```sh
make -C ports/rust test RUSTC="rustup run nightly rustc"
```

`ninja rust` construit aussi, seulement si quelque chose a changé. Une
machine qui garde son nightly ailleurs le dit dans `ports/rust/local.mk`
(`export RUSTUP_HOME := ...`, hors du dépôt).

Il donne `out/rust/lugforth-rs` (démarre comme `lugforth`) et
`lugforth-rs-mini`; `make -C ports/rust full` fait aussi
`lugforth-rs-full`, les bibliothèques de `lib/` collées à la fin. Il demande un Rust **nightly** (`become`,
`explicit_tail_calls`, annoncé incomplet par le compilateur), aucune
caisse. Construit et testé avec rustc 1.102.0-nightly du 2026-12-09.

- Chaque primitive est une fonction `extern "C"` à six arguments (`ip`,
  les piles, le sommet, `w`, `fp`): tout est en registres, et `become`
  fait de `NEXT` un saut.
- `-Z merge-functions=disabled`: les primitives identiques (`dup` et
  `DUP`) doivent garder chacune leur adresse.
- La table des primitives est statique: les images sauvées contiennent
  des adresses de ses entrées.
- Pas de `setjmp`: le gestionnaire de fautes modifie le contexte
  interrompu, qui reprend à `fault_resume` avec le pointeur de pile noté
  par la fonction nue `forth_enter`.
- Les constantes de `ports/posix/host.h` sont écrites à la main dans
  `sys.rs` (x86-64 glibc seulement).
- Testé: `common/all_tests.fs` (320, les deux boots), la suite Forth
  2012, les tests de `ed` et `writhdeck`, `save`/`restore`, SDL2
  (`gfx_demo.fs` tourne, pilote factice), `lib/pthreads_tests.fs`.
- Limite connue: une faute dans un second fil Forth n'est pas traitée
  (le C garde l'état des fautes par fil, ici il est partagé).
- Manque: `see` ne montre pas le source d'une primitive (comme
  `lugforth-mini`); une nouvelle primitive en C doit être ajoutée ici
  aussi; absent des releases.

### Construire IUP avec clang seul - 2026-12-20

`ports/iup/Makefile` appelait `gcc` et `g++` par leur nom, donc échouait
là où il n'y a que clang (le PureDarwin du mainteneur ; Termux aussi). Il
prend maintenant `gcc`/`g++` s'ils existent et `clang`/`clang++` sinon
(`LUGCC`, `LUGCXX`, à fixer à la main si besoin). Vérifié sous Linux avec
les deux paires : les tests de `ui` passent. Pas vérifié sur PureDarwin.
Attention : le pilote Cocoa (les fichiers `.m`, les frameworks) demande
l'AppKit de macOS, que PureDarwin n'a pas : seul `make GTK=1`, avec GTK3
et un serveur X, peut y marcher.

Le pilote Cocoa sur PureDarwin (2026-12-20, l'essai du mainteneur) : les
fichiers `.m` compilent jusqu'à `iupcocoa_calendar.m`, qui emploie des
noms d'un AppKit plus récent (`NSDatePickerStyleClockAndCalendar`,
`NSDatePickerElementFlagYearMonthDay`). `make` essaie maintenant le nom au compilateur et, s'il échoue, fixe
`OLD_COCOA` tout seul (on peut le donner à la main) ; il les définit
comme les anciens noms (`NSClockAndCalendarDatePickerStyle`,
`NSYearMonthDayDatePickerElementFlag`) ; `make -k` liste tous les fichiers
qui échouent, `EXTRA_FLAGS='-DNouveau=Ancien'` en ajoute. Pas essayé là-bas
au-delà de la première erreur : d'autres fichiers peuvent demander la même
chose.

### macOS, PureDarwin et ce qui y tourne - 2026-12-21

Le cœur, les éditeurs et les exemples SDL2 tournent sur les systèmes
Darwin.

* **macOS** : `ninja posix` et le job `macos` du workflow de release
  (voir « macOS (ports/posix) » plus haut). Le changement de
  `ports/iup/Makefile` du 2026-12-20 garde les compilateurs choisis
  avant (le `gcc` et le `g++` d'Apple sont clang) et ne fixe `OLD_COCOA`
  que si l'AppKit n'a pas les nouveaux noms ; pas relancé sur un vrai
  Mac.
* **PureDarwin 26.5** (x86_64, dans une VM quickemu ; celui du
  mainteneur) : le cœur se construit avec `ninja posix` (clang, python3,
  ninja, make et git y sont ; ni gcc, ni gestionnaire de paquets, ni
  X11). `libSDL2` est installée et les exemples SDL2 (`gfx_chess.fs`...)
  ouvrent une fenêtre. `libSDL2_image` manquait : un programme qui en a
  besoin s'arrête, et depuis le 2026-12-21 `shared-library` dit quelle
  bibliothèque elle n'a pas pu ouvrir. Son clang ne sait pas compiler et
  lier en une seule commande (`-c`, puis l'édition de liens) : cela
  compte pour une bibliothèque C construite à la main. Les fenêtres
  `ui` n'y marchent pas encore, mais on n'en était pas loin : PureDarwin
  fournit bien AppKit, donc le pilote Cocoa d'IUP va loin (les fichiers
  `.m` compilent jusqu'aux premiers noms d'un AppKit plus récent, voir
  « Construire IUP avec clang seul »), mais cet AppKit est trop vieux
  pour le pilote. GTK3 demande un serveur X, qui n'y est pas.
* **macOS Tahoe** (26, x86_64, VM quickemu, 2026-12-21) : tous les tests
  passent, `ninja posix` et les tests `ui` de `ports/iup` (le pilote
  Cocoa se construit avec `make -C ports/iup` et `ui_widgets.fs` ouvre
  une fenêtre avec tous les éléments : cadres, boutons radio, onglets,
  spin, tableau, arbre, barre de progression, interrupteur). Le premier
  `ninja posix` a fait échouer deux tests de `posix_lug_test` parce que
  macOS n'a pas `timeout(1)` ; corrigé en 2026.12.21.11 (`gtimeout` ou
  rien). La VM elle-même a demandé du soin : sa session se terminait au
  démarrage (barre de menus absente, puis la fenêtre se fermait) quand
  macOS cherchait des mises à jour ; elle a redémarré après la remise à
  zéro de la NVRAM du menu OpenCore et sans vérification des mises à
  jour (`AutomaticCheckEnabled` à false dans `com.apple.SoftwareUpdate`,
  réseau coupé dans le `.conf` de quickemu), et l'hôte avait son
  échange plein (2 Gio) : donner sa RAM à la VM et garder Firefox
  fermé.

* **FreeBSD** (GhostBSD 26.3 sur FreeBSD 15.1, x86_64, VM quickemu,
  2026-12-21) : `ninja posix` passe (tous les tests) et `ports/iup`
  construit son pilote GTK3 et passe les 17 tests des mots `ui`. Il a
  fallu trois changements au build : pas de `-no-pie` (un argument
  inutile pour le clang de la base, une erreur avec `-Werror`), pas de
  `-ldl` (dlopen est dans la libc) et `-pthread` (`pthread_create` est
  dans libthr, que `lib/pthreads.fs` ne trouve pas sinon). Les outils à
  installer avec `pkg` : `ninja`, `python3`, `git`, et pour IUP `gmake`
  (le `make` de la base est le make BSD, qui ne lit pas nos Makefile),
  `gtk3` et `pkgconf`. Pas essayé : les exemples SDL2 (`pkg install
  sdl2 sdl2_image sdl2_ttf sdl2_mixer` ; les bibliothèques sont dans
  `/usr/local/lib`), les éditeurs, le build web.

## Noyau en assembleur (ports/asm) - 2026-12-26

L'interpréteur interne et les primitives en assembleur x86-64 (NASM),
pour expérimenter. Même démarrage, même disposition mémoire,
`ports/posix/main.c` inchangé. Voir
[ports/asm/README.md](../../../ports/asm/README.md) (en anglais) : ce qui
reste en C, les registres, la vitesse, pourquoi le noyau de Reva n'est
pas utilisé.

```sh
ninja asm                   # out/asm/lugforth-asm, -mini, -full
make -C ports/asm test
```

Vérifié le 2026-12-26 : les tests communs, des primitives, de l'éditeur
de ligne, des pthreads, des éditeurs et de writhdeck, la suite Forth 2012
(les 12 jeux et les tests fp), `make -C examples smoke test-ports`, et la
comparaison avec le noyau C des sorties de l'arithmétique, des
comparaisons, de `*/mod` sur des valeurs limites, des flottants avec NaN
et infini, et d'appels C à 10 et 11 arguments. Pas essayé : la console
SDL2 et les exemples dans une vraie fenêtre.

- Compilé par `g++` : `faults.h` met alors son `setjmp` dans une
  fonction autour de `forth_run`, une faute quitte donc l'assembleur par
  `longjmp`.
- `rsp` reste aligné sur 16 dans toutes les primitives, prêt pour un
  appel.
- `common/core.h` a une constante `IMMEDIATE` (1) : le préprocesseur C
  nomme `OP_1` l'étiquette du mot `IMMEDIATE`, `kernel.asm` doit faire de
  même.
- Une primitive nouvelle, ou un changement dans le C de l'une d'elles,
  se fait aussi dans `kernel.asm` (une primitive absente est une erreur
  d'édition de liens).

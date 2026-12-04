# Lugforth sur Raspberry Pi / QEMU : manuel

Ce manuel décrit comment utiliser la version « bare-metal » de Lugforth
(`ports/rpi`) : sans système d'exploitation, sous QEMU ou sur un Raspberry Pi 3.
Pour les détails techniques (registres, DMA, tests), voir `README.md` (en anglais).

Les commandes `make` ci-dessous se tapent dans `ports/rpi`. Depuis la racine du
dépôt, ajouter `-C ports/rpi` (par exemple `make -C ports/rpi gui`).

## 1. Prérequis

```sh
sudo apt install gcc-aarch64-linux-gnu picolibc-aarch64-linux-gnu qemu-system-arm
sudo apt install dosfstools mtools        # pour fabriquer l'image de la carte SD
```

## 2. Lancer

| commande | effet |
|---|---|
| `make gui` | fenêtre QEMU (raspi3b) : la console Forth est **dans la fenêtre**, le clavier est celui de la fenêtre |
| `make gui BOARD=virt` | pareil sur la carte QEMU `virt` (écran `ramfb`) |
| `make gui DISK=` | sans carte SD (par défaut, toutes ces commandes en donnent une, voir §4) |
| `make run` | QEMU `virt`, console dans le terminal (Ctrl-A puis X pour quitter) |
| `make run-pi3` | QEMU raspi3b, console dans le terminal |
| `make screen` | fenêtre pour les graphiques, console dans le terminal |
| `make breakout` | idem, avec le jeu `examples/games/gfx_breakout.fs` |
| `make test` | démarre les cartes sous QEMU et vérifie tout (écran, clavier, fichiers, son, Varvara) |

Pour quitter la fenêtre de `make gui` : fermer la fenêtre QEMU.

## 3. La console à l'écran

Quand la carte a un écran (la fenêtre QEMU, ou un écran HDMI), la console Forth
y est dessinée en plus de la liaison série : 80×30 caractères, curseur, défilement,
couleurs ANSI, historique avec les flèches.

### Taille

Par défaut 1280×960 (zoom 2). Au choix :

- à la compilation : `make gui ZOOM=1` (640×480) ou `ZOOM=2` ;
- au prompt : `1 console-zoom`, `2 console-zoom` ou `3 console-zoom` (1920×1440).
  L'écran est effacé.

### Clavier

Au départ le clavier est US (QWERTY) tant qu'aucun réglage n'est fait ; avec
`make disk` (§4) l'AZERTY est mis par défaut.

- `azerty` : disposition française. `qwerty` : retour à la disposition US.
- AltGr (Alt droit) donne `~ # { [ | ` \ ^ @ ] }`. Les lettres `é è ç à ù` et
  `² ° £ µ §` fonctionnent. La touche `<` `>` (à côté de Maj gauche) aussi.
- QEMU envoie les positions des touches : c'est la carte qui décide de la
  disposition, quelle que soit celle de la machine hôte.

### Préparer la carte SD d'un vrai Pi

`make stage` rassemble dans `/tmp/lugforth-rpi` tout ce qu'il faut : copier
son contenu sur la partition FAT32 de la carte SD. La même carte sert au Pi 3
et au Pi 4. Le firmware de Raspberry Pi est téléchargé une fois.

### USB sur une vraie carte

Pi 3 : brancher clavier et souris avant d'allumer (pas de branchement à
chaud). Au démarrage, la liste de ce qui a été trouvé s'affiche au-dessus de la
bannière ; `usb-devices` la redonne. Derrière le hub d'un Pi 3 B ou B+, le
clavier passe par des « split transactions » (QEMU ne les émule pas) : écran,
clavier et souris marchent sur un 3 B (2026-11-30), le B+ reste à essayer. En
cas d'échec, une photo de ces lignes permet de corriger. Le clavier USB du
Pi 4 (ports USB-A) passe par un autre pilote (`pcie.h`, `xhci.h`), testé sous
QEMU `virt` ; le clavier marche sur un Pi 4 B (2026-11-30). Le démarrage
affiche chaque étape, une photo dit où il s'arrête. Une touche maintenue se
répète. Les couches de mots sont celles de Linux (`layers`, `layers-all`).

### Quand un programme prend l'écran

Les programmes graphiques (`sdl2`, jeux, Varvara) prennent l'écran à la console.
Quand ils se terminent (`close-screen`, ou F12 pour Varvara), la console revient,
effacée.

## 4. La carte SD (fichiers)

Les commandes QEMU (`make run`, `run-pi3`, `screen`, `gui`, `breakout`,
`roguelike`) branchent d'office la carte `out/rpi/disk.img`, avec les
fichiers que `make stage` met sur une vraie carte. Elle est refaite
quand un de ces fichiers change (ce qu'on y avait écrit est alors
perdu). `DISK=` démarre sans carte, `DISK=autre.img` avec une autre.
Sans carte, les mots fichiers répondent `ERROR`, et `ls` dit qu'il n'y
a pas de carte.

```sh
make gui                                    # fait out/rpi/disk.img si besoin
make disk                                   # la refait seule
```

`make disk` fabrique une image (partition MBR, FAT32, 64 Mo) avec :

- les exemples `examples/*.fs` à la racine ;
- le dossier `examples/system/varvara/` (programmes et ROM Uxn) sous `varvara/` ;
- `disk/autoexec.fs` sous le nom `autoexec.fs` (voir ci-dessous).

Dans la console : `ls` (racine), `ls varvara`, `include 2048.fs`, `cat fichier`...

Les noms longs, avec majuscules et accents, se lisent et s'écrivent (`mon_fichier_très_long.txt`).
Un nom qui tient en 8.3 en une seule casse reste un nom court ; tout autre nom reçoit des
entrées « noms longs » et un alias court `BASE~1.EXT`, comme sous Windows et Linux.

Dossiers : `md nom` (ou `s" nom" mkdir`, dans le vocabulaire `rpi`) crée un dossier, `rd nom` le
supprime s'il est vide. Les dates des fichiers viennent de l'horloge de la carte (voir §6,
Heure).

### autoexec.fs : ce qui s'exécute au démarrage

Si la carte contient `autoexec.fs` à la racine, il est exécuté après la bannière
et avant le premier prompt. Celui de `make disk` contient une seule ligne :

```forth
azerty
```

Pour le changer, **éditer `ports/rpi/disk/autoexec.fs`** (n'importe quel éditeur de
l'hôte) puis refaire `make disk`. On peut y mettre ce qu'on veut, par exemple :

```forth
azerty
1 console-zoom
include system/varvara/varvara_rpi.fs
s" system/varvara/xo5.rom" varvara
```

Sans refaire toute l'image, on peut aussi remplacer le fichier directement :

```sh
mcopy -o -i out/rpi/disk.img@@1M mon_autoexec.fs ::autoexec.fs
```

(`@@1M` : la partition commence à 1 Mo. QEMU doit être arrêté.)

Depuis la console Forth, on peut écrire le fichier sans éditeur :

```forth
s" autoexec.fs" w/o create-file throw
dup s" azerty" rot write-file throw
close-file throw
```

### Répertoire courant : `cd` et `pwd`

```forth
cd varvara        \ entre dans un dossier
pwd               \ affiche /varvara
cd ..             \ remonte
cd /              \ retourne à la racine
```

Les noms relatifs (`ls`, `include`, `open-file`...) partent du répertoire courant.
Les mots Forth correspondants : `chdir ( a n -- ior )` et `getcwd ( -- a n )`.

### Éditeurs : `ed` et `writhdeck`

Les deux éditeurs en Forth de Linux tournent sur la carte, dans la console de la
fenêtre. `make disk` les copie dans `/lib` ; le premier appel les charge.

```forth
ed notes.txt          \ éditeur simple (coloration Forth), Ctrl+S sauve, Ctrl+Q quitte
writhdeck             \ éditeur d'écriture : sans nom, le navigateur de fichiers
writhdeck lettre.txt  \ avec un fichier
```

Les touches sont celles de l'éditeur sous Linux (voir `writhdeck_MANUAL.md` du projet
WrithDeck pour la liste) : Origine, Fin, Page préc., Page suiv., Suppr, Ctrl
et Maj avec les flèches (sélection, mot par mot), Alt+lettre ou Échap puis lettre pour
le menu de writhdeck (`Échap ?` pour l'aide). Le navigateur entre dans les dossiers
(Entrée) et remonte avec `../`.

Différences avec Linux, dues à la FAT de la carte :

- la sauvegarde `b` du navigateur crée le dossier `backups/` et un fichier
  `nom_<secondes Unix>` ;
- `editor.ini` (thème, largeur de colonne, objectif de mots) est écrit à la racine ;
- l'écran fait 80×30 caractères, quelle que soit la taille de la fenêtre.

## 5. Graphiques : les mots `sdl2`

Les mêmes mots courts que sous Linux et sur le web (`screen`, `color`, `box`,
`line`, `text`, `flip`, `events`, `pressed?`, `beep`...). `examples/games/gfx_breakout.fs`
tourne sans changement.

```forth
sdl2  2 to zoom  160 120 screen
$101830 color cls  red color 10 10 50 30 box  white color 120 20 15 circle  flip
```

Détails (images intégrées au noyau, police 8×8, sons, ABC) : `README.md`.

## 6. Varvara : lancer des ROM Uxn

Varvara/Uxn est une petite machine virtuelle ([100r.co](https://100r.co/site/uxn.html)).
Ici elle est écrite en Forth (`examples/system/varvara/`) et tourne sur la carte avec tous
ses périphériques : écran, clavier, souris, console, fichiers, son, date.

Avec la carte SD de `make disk` :

```forth
include system/varvara/varvara_rpi.fs
s" system/varvara/boot.rom" varvara              \ la ROM de démonstration
s" system/varvara/xo5.rom" varvara               \ un morpion 5x5 : cliquer dans la grille
s" notes.txt" s" ma.rom" varvara-open     \ une ROM à qui l'on donne un fichier
```

### Touches pendant l'exécution

| touche | rôle |
|---|---|
| Ctrl | bouton A |
| Alt | bouton B |
| Maj | Select |
| Origine (Home) | Start |
| flèches | croix directionnelle |
| texte tapé | envoyé à la ROM |
| F1 | change le zoom (1, 2, 3) |
| F2 | affiche les piles (sur la liaison série) |
| F3 | enregistre une capture dans `varvara.bmp` |
| F4 | recharge la ROM (remise à zéro) |
| F12 | quitte, retour à la console Forth |

La souris est celle de la fenêtre QEMU (cliquer d'abord dans la fenêtre).

### Réglages

- Zoom : `3 to varvara-zoom` avant de lancer (par défaut 2).
- Arguments donnés à la ROM : `s" texte" varvara-arg` (autant que voulu,
  `varvara-args-clear` pour les effacer). Les touches reçues par la liaison série
  vont à l'entrée de la console de la ROM.
- Heure : la carte n'a pas de pile d'horloge. Elle démarre à la date de
  compilation du noyau (ou à l'heure de l'hôte sous QEMU `virt`), en UTC.
  `also rpi 1800000000 unix-time! previous` règle l'heure (secondes Unix),
  `60 tz!` donne UTC+1 (minutes de décalage).
- Fichiers : la racine de la carte est le répertoire de travail ; un nom contenant
  `..` est refusé ; les noms longs sont acceptés.
- Son : QEMU `virt` (virtio-sound) joue le son. Sur un Pi 3 il passe par la prise
  jack (PWM) et marche sur un 3 B (2026-11-30) ; celui du Pi 4 aussi
  (2026-11-30). QEMU raspi3b est muet.

### Lenteur

Sous QEMU, un Pi 3 est émulé en logiciel : redessiner un grand écran (par exemple
l'éditeur writhdeck-uxn en 960×576) prend environ une demi-seconde par touche. Un
vrai Pi devrait être nettement plus rapide.

## 7. Ce qui reste à faire

- Renommer un dossier ; un `fsck` de la carte après un arrêt brutal.
- Tester sur un vrai Pi 3 (graphismes, carte SD, série) ; le Pi 4 est
  écrit sans carte pour l'essai.
- Varvara : déposer un fichier sur la fenêtre (glisser-déposer) n'existe pas.

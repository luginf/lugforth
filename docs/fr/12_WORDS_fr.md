# Les mots de Lugforth

La référence de tous les mots, tels que les interpréteurs les énumèrent.
Les colonnes : le mot, son effet sur la pile, ce qu'il fait, **P**
version Linux, **W** version web, et sa couche sous Linux. *ANS* marque
les mots de la norme. Les mots graphiques, de fenêtres et OpenGL ont
leurs propres chapitres, comme les primitives, avec leur code en C et en
Forth. À l'invite, `help NOM` montre la ligne d'un mot.

## Le vocabulaire `forth`

656 mots.


### Arguments

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `argc` | `( -- n )` | Le nombre d'arguments de la ligne de commande. | P - | lugforth |
| `argv` | `( n -- a n )` | L'argument numéro n de la ligne de commande, en chaîne (0 est le programme, 1 le script). | P - | lugforth |

### Assembleur

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `asm` | `( -- )` | Vocabulaire de l'assembleur en ligne pour le processeur de la machine. Voir `common/assembler.fs`. | P W | apps |

### Blocs

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `block` | `( n -- a )` | ANS. L'adresse en mémoire du bloc n (1024 caractères), lu dans le fichier de blocs s'il n'est pas encore là. | P - | forth |
| `block-fid` | `( -- n )` | Value. Le descripteur du fichier qui contient les blocs, -1 s'il n'y en a pas. | P - | lugforth |
| `block-id` | `( -- n )` | Value. Le numéro du bloc qui est dans le tampon, -1 s'il n'y en a pas. | P - | lugforth |
| `buffer` | `( n -- a )` | ANS. Comme `block`, sans lire le fichier : pour un bloc qu'on va écrire en entier. | P - | forth |
| `copy` | `( from to -- )` | Copie un bloc dans un autre. | P - | lugforth |
| `default-use` | `( -- )` | Mot différé lancé pour ouvrir le fichier de blocs par défaut, `blocks.fb`. | P - | lugforth |
| `editor` | `( -- )` | Vocabulaire de l'éditeur de blocs. | P - | forth |
| `empty-buffers` | `( -- )` | ANS. Oublie les blocs en mémoire sans enregistrer leurs changements. | P - | forth |
| `flush` | `( -- )` | ANS. Enregistre les blocs changés (`save-buffers`), puis les oublie tous. | P - | forth |
| `list` | `( n -- )` | ANS. Montre le bloc n en 16 lignes de 64 caractères, et garde n dans `scr`. | P - | forth |
| `load` | `( n -- )` | ANS. Exécute le texte du bloc n. | P - | forth |
| `save-buffers` | `( -- )` | ANS. Écrit dans le fichier de blocs ceux que `update` a marqués. | P - | forth |
| `scr` | `( -- a )` | ANS. Variable : le dernier bloc montré par `list`. | P - | forth |
| `thru` | `( n1 n2 -- )` | ANS. Charge les blocs n1 à n2, l'un après l'autre. | P - | forth |
| `update` | `( -- )` | ANS. Marque le dernier bloc utilisé comme changé, pour que `save-buffers` l'écrive. | P - | forth |
| `use` | `( "name" -- )` | Prend "name" comme fichier de blocs, par exemple USE /spiffs/foo | P - | lugforth |

### Démarrage et système

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `#!` | `( -- )` | Saute le reste de la ligne, pour qu'un script puisse commencer par `#! /usr/bin/env lugforth`. Immédiat. | P W | lugforth |
| `aft` | `( -- )` | Mot de boucle d'eForth : dans `n for A aft B then C next`, A ne s'exécute qu'au premier tour, B à tous les autres, C à chaque tour. | P W | lugforth |
| `binary` | `( -- )` | Passe en base 2. | P W | lugforth |
| `echo` | `( -- a )` | Variable. Les caractères tapés sont affichés tant qu'elle est vraie. | P W | lugforth |
| `extend-line` | `( -- f )` | l'entrée continue jusqu'au bout de la ligne suivante : faux à la fin du fichier | P W | lugforth |
| `extract` | `( n base -- n2 c )` | Écriture d'un nombre : détache le dernier chiffre de n. | P W | lugforth |
| `for` | `( n -- )` | Boucle comptée d'eForth : `n for ... next` exécute le corps n+1 fois, `r@` donne le compte, de n jusqu'à 0. | P W | lugforth |
| `fp0` | `( -- a )` | Le pointeur de la pile des flottants au départ. | P W | lugforth |
| `help` | `( "name" -- )` | help NOM : ce que le manuel dit de ce mot, ou la section de ce titre ; help topics : ses chapitres (lib/help.fs). Seul, pareil qu'`info`. | P W | forth |
| `hld` | `( -- a )` | Variable. La position dans le tampon où s'écrivent les nombres. | P W | lugforth |
| `info` | `( -- )` | Affiche la version, la révision et la date de construction, le dictionnaire libre, les piles et quelques conseils. | P W | forth |
| `K` | `( -- n )` | L'indice de la troisième boucle `do` englobante, après `i` et `j`. | P W | lugforth |
| `n.` | `( n -- )` | Affiche un nombre sans espace après lui. | P W | lugforth |
| `next` | `( -- )` | Termine une boucle `for`. | P W | lugforth |
| `octal` | `( -- )` | Passe en base 8. | P W | lugforth |
| `parse-more` | `( ch -- a n )` | comme parse, mais sur autant de lignes d'un fichier qu'il en faut pour trouver ch | P W | lugforth |
| `parse-name-more` | `( -- a n )` | le nom suivant, sur autant de lignes d'un fichier qu'il en faut : vide à la fin | P W | lugforth |
| `postpone,` | `( xt -- )` | Compile un mot comme le ferait `postpone`. | P W | lugforth |
| `prompt` | `( -- )` | Mot différé qui affiche l'invite. | P W | lugforth |
| `rp0` | `( -- a )` | Le pointeur de la pile de retour au départ. | P W | lugforth |
| `r~` | `( "string~" -- a n )` | Chaîne brute terminée par `~`, sur plusieurs lignes au besoin : `r~ texte avec des \| barres ~`. Comme `r"` et `r\|`, elle ne demande aucun échappement. | P W | lugforth |
| `s>zt` | `( a n -- z )` | un s>z passager : here reste où il était, un mot de fichier ne déplace donc pas pad | P W | lugforth |
| `script-bye` | `( -- )` | Termine un script : quitte le programme quand il venait d'un fichier, et ne fait rien à l'invite. | P W | lugforth |
| `sp0` | `( -- a )` | Le pointeur de la pile de données au départ. | P W | lugforth |
| `str` | `( n -- a u )` | Convertit un nombre signé en chaîne, dans la base courante. | P W | lugforth |
| `structures` | `( -- )` | Vocabulaire pour construire des structures comme en C. | P W | lugforth |
| `tib` | `( -- a )` | L'adresse du tampon d'entrée du terminal. | P W | lugforth |
| `used` | `( -- n )` | Le nombre d'octets utilisés du dictionnaire. | P W | lugforth |

### Bureau

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `graphics` | `( -- )` | Interface graphique générique chargée à la demande (une fenêtre et un tampon d'image, sous X11 ou sur le web). Voir `common/graphics.fs`, `lib/x11_graphics.fs`. | P - | apps |

### Images du dictionnaire et démarrage

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `remember` | `( -- )` | Enregistre un instantané dans le fichier par défaut (./myforth, ou /spiffs/myforth sur ESP32). | P - | lugforth |
| `reset` | `( -- )` | Efface le nom de fichier par défaut. | P - | lugforth |
| `restore` | `( "name" -- )` | Reprend un instantané dans un fichier. | P - | lugforth |
| `revive` | `( -- )` | Reprend l'instantané du fichier par défaut. | P - | lugforth |
| `save` | `( "name" -- )` | Enregistre dans un fichier un instantané du dictionnaire courant. | P - | lugforth |
| `startup:` | `( "name" -- )` | Enregistre un instantané dans le fichier par défaut, en faisant en sorte que "name" soit lancé au démarrage. | P - | lugforth |

### Entrées du dictionnaire

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `>flags` | `( xt -- n )` | L'octet de drapeaux d'une définition (le bit 0 est mis pour les mots immédiats). | P W | lugforth |
| `>flags&` | `( xt -- a )` | L'adresse de l'octet de drapeaux d'une définition. | P W | lugforth |
| `>link` | `( xt -- xt2 )` | La définition qui précède celle-ci dans son vocabulaire. | P W | lugforth |
| `>link&` | `( xt -- a )` | L'adresse du champ de lien d'une définition. | P W | lugforth |
| `>name` | `( xt -- a n )` | Le nom d'une définition, en chaîne. | P W | lugforth |
| `>params` | `( xt -- n )` | Le nombre de cellules de paramètres qu'une définition garde dans son en-tête. | P W | lugforth |
| `>size` | `( xt -- n )` | La taille en octets de l'en-tête d'une définition : nom, drapeaux, lien et ses cellules de paramètres. | P W | lugforth |

### Fichiers

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `BIN` | `( fam -- fam' )` | ANS. La même façon d'ouvrir un fichier, pour des octets et non du texte : `r/o bin`. | P - | forth |
| `blocks-editor` | `( n -- )` | Éditeur plein écran du bloc n du fichier choisi par use, comme dans `1 blocks-editor` ; avec une pile vide, le dernier bloc montré. `blocks-editor 1` marche aussi. Compilé à la première utilisation. | P - | apps |
| `close-dir` | `( dh -- ior )` | Ferme un dossier ouvert par `open-dir`. | P - | lugforth |
| `close-file` | `( fh -- ior )` | ANS. Ferme un fichier ; ior vaut 0 quand tout s'est bien passé. | P - | forth |
| `create-file` | `( a n fam -- fh ior )` | ANS. Crée le fichier nommé a n, vide, et l'ouvre. | P - | forth |
| `delete-file` | `( a n -- ior )` | ANS. Supprime le fichier nommé a n. | P - | forth |
| `file-exists?` | `( a n -- f )` | Vrai si le fichier de ce nom peut être ouvert. | P - | lugforth |
| `file-position` | `( fh -- ud ior )` | ANS. L'endroit de la prochaine lecture ou écriture, en caractères depuis le début (un double). | P - | forth |
| `file-size` | `( fh -- ud ior )` | ANS. La taille d'un fichier ouvert (un double). | P - | forth |
| `included?` | `( a n -- f )` | Vrai si le fichier a déjà été inclus. | P - | lugforth |
| `needs` | `( "name" -- )` | Inclut un fichier, sauf s'il l'a déjà été. | P - | forth |
| `NON-BLOCK` | `( fh -- ior )` | Met un fichier ou un socket ouvert en mode non bloquant. | P - | lugforth |
| `open-dir` | `( a n -- dh ior )` | Ouvre un dossier par son nom. | P - | lugforth |
| `open-file` | `( a n fam -- fh ior )` | ANS. Ouvre le fichier nommé a n ; fam est `r/o`, `w/o` ou `r/w`. ior vaut 0 quand tout s'est bien passé. | P - | forth |
| `R/O` | `( -- fam )` | ANS. Pour ouvrir un fichier en lecture seule. | P - | forth |
| `R/W` | `( -- fam )` | ANS. Pour ouvrir un fichier en lecture et en écriture. | P - | forth |
| `read-dir` | `( dh -- a n )` | Le nom de l'entrée suivante d'un dossier ouvert, ou 0 à la fin. | P - | lugforth |
| `read-file` | `( a n fh -- n2 ior )` | ANS. Lit au plus n caractères vers a ; n2 dit combien sont venus, 0 à la fin du fichier. | P - | forth |
| `reposition-file` | `( ud fh -- ior )` | ANS. La prochaine lecture ou écriture se fera à l'endroit ud. | P - | forth |
| `require` | `( "name" -- )` |  | P - | forth |
| `streams` | `( -- )` | Vocabulaire des flux d'octets (tampons circulaires). | P - | lugforth |
| `visual` | `( -- )` | Éditeur visuel (plein écran) chargé à la demande. | P - | apps |
| `W/O` | `( -- fam )` | ANS. Pour ouvrir un fichier en écriture seule. | P - | forth |
| `write-file` | `( a n fh -- ior )` | ANS. Écrit les n caractères qui sont à a. | P - | forth |

### Flottants

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `#fs` | `( r -- )` | Écriture d'un flottant : ajoute ses chiffres (et un signe moins) au nombre en cours. Utilisé par `f.`. | P W | lugforth |
| `1/F` | `( r -- r2 )` | L'inverse d'un flottant, 1/r. | P W | lugforth |
| `afliteral` | `( r -- )` | Compile un flottant comme littéral. Immédiat. | P W | lugforth |
| `F*` | `( F: r1 r2 -- r3 )` | ANS. Multiplie deux flottants. | P W | forth |
| `F+` | `( F: r1 r2 -- r3 )` | ANS. Additionne deux flottants. | P W | forth |
| `f,` | `( r -- )` |  | P W | lugforth |
| `F-` | `( F: r1 r2 -- r3 )` | ANS. Soustrait : r1 - r2. | P W | forth |
| `f.s` | `( -- )` | Affiche la pile des flottants. | P W | lugforth |
| `F/` | `( F: r1 r2 -- r3 )` | ANS. Divise : r1 / r2. | P W | forth |
| `F0<` | `( F: r -- ) ( -- f )` | ANS. Vrai quand r est au-dessous de zéro. | P W | forth |
| `F0=` | `( F: r -- ) ( -- f )` | ANS. Vrai quand r est nul. | P W | forth |
| `F<` | `( F: r1 r2 -- ) ( -- f )` | ANS. Vrai quand r1 est plus petit que r2. | P W | forth |
| `F<=` | `( r1 r2 -- f )` | Vrai si r1 est plus petit que r2 ou égal. | P W | lugforth |
| `F<>` | `( r1 r2 -- f )` | Vrai si r1 et r2 sont différents. | P W | lugforth |
| `F=` | `( r1 r2 -- f )` | Vrai si r1 et r2 sont égaux. | P W | lugforth |
| `F>` | `( r1 r2 -- f )` | Vrai si r1 est plus grand que r2. | P W | lugforth |
| `F>=` | `( r1 r2 -- f )` | Vrai si r1 est plus grand que r2 ou égal. | P W | lugforth |
| `F>S` | `( F: r -- ) ( -- n )` | ANS. Le flottant en entier ; ce qui suit la virgule est perdu. | P W | forth |
| `fconstant` | `( F: r "name" -- )` | ANS. Crée une constante qui contient un flottant : `3.14e fconstant about-pi`. | P W | forth |
| `FDROP` | `( F: r -- )` | ANS. Retire le flottant du sommet. | P W | forth |
| `FDUP` | `( F: r -- r r )` | ANS. Copie le flottant du sommet. | P W | forth |
| `fliteral` | `( F: r -- )` | ANS. Dans une définition : compile comme un nombre le flottant qui est sur la pile. | P W | forth |
| `FNIP` | `( ra rb -- rb )` | Retire le flottant qui est sous le sommet de la pile des flottants. | P W | lugforth |
| `FOVER` | `( F: r1 r2 -- r1 r2 r1 )` | ANS. Copie le deuxième flottant au sommet. | P W | forth |
| `FP!` | `( a -- )` | Fixe le pointeur de la pile des flottants. | P W | lugforth |
| `FP@` | `( -- a )` | Le pointeur de la pile des flottants. | P W | lugforth |
| `FSQRT` | `( F: r1 -- r2 )` | ANS. La racine carrée. | P W | forth |
| `FSWAP` | `( F: r1 r2 -- r2 r1 )` | ANS. Échange les deux flottants du sommet. | P W | forth |
| `fvariable` | `( "name" -- )` | ANS. Crée une variable qui contient un flottant, lue par `f@` et écrite par `f!`. | P W | forth |
| `PI` | `( -- r )` | La constante pi. | P W | lugforth |
| `S>F` | `( n -- ) ( F: -- r )` | ANS. L'entier en flottant. | P W | forth |
| `SF!` | `( a -- ) ( F: r -- )` | ANS. Range un flottant sur 4 octets (simple précision). | P W | forth |
| `sf,` | `( r -- )` | Ajoute un flottant au dictionnaire. | P W | lugforth |
| `SF@` | `( a -- ) ( F: -- r )` | ANS. Lit un flottant de 4 octets (simple précision). | P W | forth |
| `SFLOAT` | `( -- 4 )` | Constante, la taille en octets d'un flottant (simple précision). | P W | lugforth |
| `SFLOAT+` | `( a -- a2 )` | ANS. L'adresse suivante dans un tableau de flottants de 4 octets. | P W | forth |
| `SFLOATS` | `( n -- n2 )` | ANS. La taille de n flottants de 4 octets. | P W | forth |
| `V*` | `( a b c n -- )` |  | P W | lugforth |
| `V+` | `( a b c n -- )` |  | P W | lugforth |
| `V-` | `( a b c n -- )` |  | P W | lugforth |
| `V/` | `( a b c n -- )` |  | P W | lugforth |
| `VAXPY` | `( a b c n F: r -- )` |  | P W | lugforth |
| `VCLAMP` | `( a c n F: lo hi -- )` |  | P W | lugforth |
| `VDOT` | `( a b n -- F: r )` |  | P W | lugforth |
| `VFILL` | `( a n F: r -- )` |  | P W | lugforth |
| `VGATHER` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSCALE` | `( a c n F: m k -- )` |  | P W | lugforth |
| `VSCATTER+` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSQRT` | `( a c n -- )` |  | P W | lugforth |

### Conditions à l'interprétation

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `[ELSE]` | `( -- )` | ANS. L'autre branche de `[if]`. | P W | forth |
| `[IF]` | `( f -- )` | ANS. Ne lit la suite que si f est vrai, sinon saute à `[else]` ou à `[then]`. Marche aussi hors d'une définition, pour choisir ce qui est compilé. | P W | forth |
| `[THEN]` | `( -- )` | ANS. Termine `[if]`. | P W | forth |
| `banner-off` | `( -- )` | Un script lancé depuis la ligne de commande l'appelle : aucune bannière (version, logo, conseil) n'est affichée après lui, seulement l'invite. | P W | lugforth |
| `DEFINED?` | `( "name" -- xt\|0 )` | Dit si un mot existe (marche aussi à la compilation). | P W | lugforth |

### Appels de Linux

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `DLSYM` | `( module name-z -- fn )` | Le `dlsym` du C : l'adresse d'un symbole dans une bibliothèque partagée, ou parmi les symboles du programme quand le module vaut 0. | P - | lugforth |

### Variables locales

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `+to` | `( n "name" -- )` | Ajoute n à une `value` ou à une locale : `1 +to count`. | P W | lugforth |
| `{` | `( "names" -- )` | Déclare des locales : `{ a b -- c }`. Les valeurs sont prises sur la pile ; ce qui suit `--` n'est qu'un commentaire. | P W | lugforth |

### Chaînes terminées par zéro

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `s>z` | `( a n -- z )` | Convertit une chaîne avec longueur en chaîne terminée par zéro (la copie sur le tas) | P W | lugforth |
| `z"` | `( "string" -- z )` | Crée sur le tas une chaîne terminée par zéro | P W | lugforth |
| `z>s` | `( z -- a n )` | Convertit une chaîne terminée par zéro en chaîne avec longueur | P W | lugforth |

### Mots primitifs

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `(FIND)` |  |  | P W | lugforth |
| `-rot` | `( a b c -- c a b )` | L'inverse de `rot`. | P W | lugforth |
| `3dup` | `( a b c -- a b c a b c )` | Copie les trois cellules du sommet. | P W | lugforth |
| `4*` | `( n -- n*4 )` | Multiplie par 4. | P W | lugforth |
| `4/` | `( n -- n/4 )` | Divise par 4 par un décalage arithmétique. | P W | lugforth |
| `<=` | `( a b -- f )` | Vrai si a est plus petit que b ou égal. | P W | lugforth |
| `>=` | `( a b -- f )` | Vrai si a est plus grand que b ou égal. | P W | lugforth |
| `ARSHIFT` | `( n u -- n2 )` | Décale n de u bits vers la droite, en gardant le signe. | P W | lugforth |
| `CELL` | `( -- n )` | La taille d'une cellule en octets. | P W | lugforth |
| `cell/` | `( n -- n2 )` | Divise une taille en octets par celle d'une cellule. | P W | lugforth |
| `context` | `( -- a )` | L'adresse du sommet de l'ordre de recherche. | P W | lugforth |
| `current` | `( -- a )` | L'adresse de la variable qui dit dans quel vocabulaire vont les définitions. | P W | lugforth |
| `L!` | `( n a -- )` | Range les 32 bits de poids faible de n à l'adresse a. | P W | lugforth |
| `latestxt` | `( -- xt )` | Le jeton d'exécution du dernier mot défini. | P W | lugforth |
| `nl` | `( -- n )` | Le caractère de nouvelle ligne, 10. | P W | lugforth |
| `rdrop` | `( r: n -- )` |  | P W | lugforth |
| `RP!` | `( a -- )` | Fixe le pointeur de la pile de retour. | P W | lugforth |
| `RP@` | `( -- a )` | Le pointeur de la pile de retour. | P W | lugforth |
| `SL@` | `( a -- n )` | Lit un nombre signé de 32 bits. | P W | lugforth |
| `SP!` | `( a -- )` | Fixe le pointeur de la pile de données. | P W | lugforth |
| `SP@` | `( -- a )` | Le pointeur de la pile de données. | P W | lugforth |
| `SW@` | `( a -- n )` | Lit un nombre signé de 16 bits. | P W | lugforth |
| `U/MOD` | `( u u2 -- rem quot )` | Division non signée, avec le reste. | P W | lugforth |
| `UL@` | `( a -- u )` | Lit un nombre non signé de 32 bits. | P W | lugforth |
| `UW@` | `( a -- u )` | Lit un nombre non signé de 16 bits. | P W | lugforth |
| `W!` | `( n a -- )` | Range les 16 bits de poids faible de n à l'adresse a. | P W | lugforth |

### Chaînes brutes

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `r"` | `( "string" -- a n )` | Crée une chaîne temporaire, avec sa longueur | P W | lugforth |
| `r\|` | `( string\| -- a n )` | Crée une chaîne temporaire, avec sa longueur, terminée par \| | P W | lugforth |

### Commandes de fichiers

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `cat` | `( "path" -- )` | Affiche le contenu du fichier "path". | P - | shell |
| `cd` | `( "path" -- )` | Va dans le dossier "path". | P - | shell |
| `cp` | `( "src" "dst" -- )` | Copie le fichier "src" vers "dst". | P - | shell |
| `ls` | `( "path" -- )` | Énumère les fichiers et les dossiers de "path". | P - | shell |
| `mkdir` | `( "path" -- )` | Crée le dossier "path". | P - | shell |
| `mv` | `( "src" "dst" -- )` | Renomme le fichier "src" en "dst". | P - | shell |
| `pwd` | `( -- )` | Affiche le dossier courant. | P - | shell |
| `rm` | `( "path" -- )` | Supprime le fichier "path". | P - | shell |
| `rmdir` | `( "path" -- )` | Supprime le dossier "path". | P - | shell |
| `touch` | `( "path" -- )` | Crée le fichier "path" s'il n'existe pas. | P - | shell |

### Système

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `ms` | `( n -- )` | ANS. Attend au moins n millisecondes. | P W | forth |
| `ms-ticks` | `( -- n )` | Le temps écoulé depuis le départ, en millisecondes. | P W | lugforth |
| `terminate` | `( n -- )` | Appelle l'exit du système. | P W | lugforth |

### Tâches

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `pause` | `( -- )` | Laisse la main aux autres tâches. | P W | lugforth |
| `pause?` | `( -- f )` | Vrai si une autre tâche attend de tourner. | P W | lugforth |
| `start-task` | `( task -- )` | Active une tâche. | P W | lugforth |
| `task` | `( xt dsz rsz "name" -- )` | Crée une tâche qui exécute xt, avec une pile de données de taille dsz et une pile de retour de taille rsz. | P W | lugforth |
| `tasks` | `( -- )` | Vocabulaire des tâches coopératives. | P W | lugforth |

### Couleurs du terminal

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `ansi` | `( -- )` | Vocabulaire des séquences d'échappement du terminal : couleurs, curseur, écran. | P W | lugforth |
| `bg` | `( n -- )` | Fixe la couleur de fond du terminal, 0 à 255 (séquence d'échappement ANSI). | P W | lugforth |
| `fg` | `( n -- )` | Fixe la couleur du texte du terminal, 0 à 255 (séquence d'échappement ANSI). | P W | lugforth |
| `normal` | `( -- )` | Remet les couleurs et les attributs du terminal par défaut. | P W | lugforth |
| `set-title` | `( a n -- )` | Fixe le titre de la fenêtre du terminal. | P W | lugforth |

### Utilitaires

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `assert` | `( f -- )` | Pour les tests : lance une erreur si le drapeau est faux. Voir `common/testing.fs`. | P W | lugforth |
| `dump` | `( a n -- )` | ANS. Montre n octets de la mémoire, en hexadécimal et en caractères. | P W | forth |
| `dump-file` | `( data data# fn fn# -- )` | Écrit le contenu d'un fichier ; lance une erreur si cela échoue. | P - | shell |
| `remaining` | `( -- n )` | Les octets qui restent dans le tas de Forth. | P W | lugforth |
| `see` | `( "name" -- )` | ANS. Montre le source d'un mot, reconstitué à partir de ce qui a été compilé. | P W | forth |
| `startswith?` | `( a n a2 n2 -- f )` | Vrai si la première chaîne commence par la deuxième. | P W | lugforth |
| `str=` | `( a n a2 n2 -- f )` | Vrai si les deux chaînes sont égales. | P W | lugforth |

### Vocabulaires

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `also` | `( -- )` | ANS. Copie le premier vocabulaire de l'ordre de recherche, pour que le prochain nommé prenne la place de la copie : `also gfx`. | P W | forth |
| `definitions` | `( -- )` | ANS. Les nouveaux mots vont dans le vocabulaire cherché en premier. | P W | forth |
| `FORTH` | `( -- )` | ANS. Met le vocabulaire `forth` en tête de l'ordre de recherche. | P W | forth |
| `internals` | `( -- )` | Vocabulaire des rouages du système. | P W | lugforth |
| `only` | `( -- )` | ANS. Réduit l'ordre de recherche au minimum. | P W | forth |
| `order` | `( -- )` | ANS. Montre les vocabulaires où l'on cherche, et celui où vont les nouveaux mots. | P W | forth |
| `previous` | `( -- )` | ANS. Retire le premier vocabulaire de l'ordre de recherche. | P W | forth |
| `recognizers` | `( -- )` | Vocabulaire des recognizers, qui décident quoi faire d'un mot qui n'est pas trouvé. | P W | lugforth |
| `sealed` | `( -- )` | Coupe la chaîne du dernier vocabulaire défini | P W | lugforth |
| `transfer` | `( "name" )` | Déplace un mot de son dictionnaire vers le vocabulaire courant ; utile pour « cacher » des mots intégrés | P W | lugforth |
| `transfer{` | `( -- )` | Commence une liste de noms à copier dans le vocabulaire courant, terminée par `}transfer` : `transfer{ dup drop }transfer`. | P W | lugforth |
| `vlist` | `( -- )` | Énumère les mots du vocabulaire de contexte (sans suivre la chaîne) | P W | lugforth |
| `vocabulary` | `( "name" )` | Crée un vocabulaire dont le parent est le vocabulaire courant | P W | lugforth |
| `with-layers` | `( i*x xt -- j*x )` | Exécute xt avec toutes les couches, puis les retire si elles ne l'étaient pas et si xt n'a pas dit `layers-all` ou `layers-base` : ce que font `include` et les chargeurs. `execute` là où il n'y a pas de couches. | P W | lugforth |
| `words` | `( -- )` | ANS. Énumère les mots qu'on peut trouver. | P W | forth |
| `}transfer` | `( -- )` | Termine une liste `transfer{`. | P W | lugforth |

### Rouages d'µEforth

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `CREATE` | `( "name" -- )` | ANS. Crée un mot qui donne l'adresse de la mémoire qui le suit : `create table 1 , 2 , 3 ,`. Voir `does>`. | P W | forth |
| `find` | `( a -- a 0 / xt 1 / xt -1 )` | ANS. Cherche le mot dont le nom (avec sa longueur) est à a : 1 pour un mot immédiat, -1 pour un autre, 0 s'il n'y en a pas. | P W | forth |
| `PARSE` | `( c "text" -- a n )` | ANS. Le texte de l'entrée jusqu'au caractère c. | P W | forth |

### Mots standard

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `!` | `( x a -- )` | ANS. Range x dans la cellule à a : `5 count !`. | P W | forth |
| `#` | `( ud1 -- ud2 )` | ANS. Entre `<#` et `#>` : ajoute le chiffre suivant, en partant de la droite. | P W | forth |
| `#>` | `( ud -- a n )` | ANS. Termine l'écriture d'un nombre commencée par `<#`, et donne son texte. | P W | forth |
| `#s` | `( ud -- 0 0 )` | ANS. Entre `<#` et `#>` : ajoute tous les chiffres qui restent, au moins un. | P W | forth |
| `#tib` | `( -- a )` | ANS. Variable : le nombre de caractères de la ligne d'entrée (ancien nom, voir `source`). | P W | lugforth |
| `'` | `( "name" -- xt )` | ANS. Le jeton d'exécution d'un mot, que `execute` exécute. Dans une définition, prendre `[']`. | P W | forth |
| `(` | `( "text)" -- )` | ANS. Un commentaire, jusqu'à la parenthèse fermante. | P W | forth |
| `(local)` | `( a n -- )` | ANS. Crée une variable locale ; `{:` est la façon de l'écrire. | P W | forth |
| `*` | `( n1 n2 -- n3 )` | ANS. Multiplie. | P W | forth |
| `*/` | `( n1 n2 n3 -- n4 )` | ANS. n1 * n2 / n3, avec un produit deux fois plus large pour qu'il ne déborde pas : `200 15 100 */` donne 30. | P W | forth |
| `*/MOD` | `( n1 n2 n3 -- rem quot )` | ANS. Comme `*/`, avec le reste en plus. | P W | forth |
| `+` | `( n1 n2 -- n3 )` | ANS. Additionne. | P W | forth |
| `+!` | `( n a -- )` | ANS. Ajoute n à la cellule à a : `1 count +!`. | P W | forth |
| `+loop` | `( n -- )` | ANS. Termine `do` avec un pas de n : `10 0 do i . 2 +loop` affiche 0 2 4 6 8. | P W | forth |
| `,` | `( x -- )` | ANS. Ajoute à la fin du dictionnaire une cellule qui contient x. | P W | forth |
| `-` | `( n1 n2 -- n3 )` | ANS. Soustrait : n1 - n2. | P W | forth |
| `-trailing` | `( a n -- a n2 )` | ANS. Le même texte sans les espaces de la fin. | P W | forth |
| `.` | `( n -- )` | ANS. Affiche un nombre et un espace. | P W | forth |
| `."` | `( "text" -- )` | ANS. Dans une définition : affiche le texte, jusqu'au guillemet fermant, quand le mot s'exécute. | P W | forth |
| `.(` | `( "text)" -- )` | ANS. Affiche le texte tout de suite, même pendant la compilation. | P W | forth |
| `.r` | `( n width -- )` | ANS. Affiche un nombre à droite d'un champ de cette largeur. | P W | forth |
| `.s` | `( -- )` | ANS. Montre toute la pile sans la changer, le sommet à droite. | P W | forth |
| `/` | `( n1 n2 -- n3 )` | ANS. Divise, arrondi vers le bas : `-7 2 /` donne -4. | P W | forth |
| `/mod` | `( n1 n2 -- rem quot )` | ANS. Le reste et le quotient. | P W | forth |
| `/string` | `( a n k -- a2 n2 )` | ANS. Le texte sans ses k premiers caractères. | P W | forth |
| `0<` | `( n -- f )` | ANS. Vrai quand n est au-dessous de zéro. | P W | forth |
| `0<>` | `( n -- f )` | ANS. Vrai quand n n'est pas nul. | P W | forth |
| `0=` | `( n -- f )` | ANS. Vrai quand n est nul ; retourne un drapeau. | P W | forth |
| `0>` | `( n -- f )` | ANS. Vrai quand n est au-dessus de zéro. | P W | forth |
| `1+` | `( n -- n+1 )` | ANS. Ajoute un. | P W | forth |
| `1-` | `( n -- n-1 )` | ANS. Enlève un. | P W | forth |
| `2!` | `( x1 x2 a -- )` | ANS. Range deux cellules, x2 en premier. | P W | forth |
| `2*` | `( n -- n2 )` | ANS. Deux fois n (un décalage vers la gauche). | P W | forth |
| `2/` | `( n -- n2 )` | ANS. La moitié de n, arrondie vers le bas (un décalage vers la droite qui garde le signe). | P W | forth |
| `2>r` | `( x1 x2 -- ) ( R: -- x1 x2 )` | ANS. Déplace deux cellules vers la pile de retour. | P W | forth |
| `2@` | `( a -- x1 x2 )` | ANS. Lit deux cellules ; x2 est celle qui est à a. | P W | forth |
| `2constant` | `( x1 x2 "name" -- )` | ANS. Crée une constante de deux cellules. | P W | forth |
| `2drop` | `( x1 x2 -- )` | ANS. Retire deux cellules. | P W | forth |
| `2dup` | `( x1 x2 -- x1 x2 x1 x2 )` | ANS. Copie les deux cellules du sommet. | P W | forth |
| `2literal` | `( x1 x2 -- )` | ANS. Dans une définition : compile les deux cellules comme des nombres. | P W | forth |
| `2over` | `( x1 x2 x3 x4 -- x1 x2 x3 x4 x1 x2 )` | ANS. Copie la deuxième paire au sommet. | P W | forth |
| `2r>` | `( -- x1 x2 ) ( R: x1 x2 -- )` | ANS. Reprend deux cellules de la pile de retour. | P W | forth |
| `2r@` | `( -- x1 x2 ) ( R: x1 x2 -- x1 x2 )` | ANS. Copie deux cellules de la pile de retour. | P W | forth |
| `2rot` | `( x1 x2 x3 x4 x5 x6 -- x3 x4 x5 x6 x1 x2 )` | ANS. Amène la troisième paire au sommet. | P W | forth |
| `2swap` | `( x1 x2 x3 x4 -- x3 x4 x1 x2 )` | ANS. Échange les deux paires du sommet. | P W | forth |
| `2value` | `( x1 x2 "name" -- )` | ANS. Une valeur de deux cellules, changée par `to`. | P W | forth |
| `2variable` | `( "name" -- )` | ANS. Une variable de deux cellules, pour `2@` et `2!`. | P W | forth |
| `:` | `( "name" -- )` | ANS. Commence la définition d'un mot : `: square dup * ;`. | P W | forth |
| `:noname` | `( -- xt )` | ANS. Commence un mot sans nom ; son jeton d'exécution reste sur la pile. | P W | forth |
| `;` | `( -- )` | ANS. Termine une définition. | P W | forth |
| `<` | `( n1 n2 -- f )` | ANS. Vrai quand n1 est plus petit que n2. | P W | forth |
| `<#` | `( -- )` | ANS. Commence l'écriture d'un nombre, chiffre par chiffre depuis la droite, terminée par `#>` : `0 <# # # #>`. | P W | forth |
| `<>` | `( x1 x2 -- f )` | ANS. Vrai quand les deux sont différents. | P W | forth |
| `=` | `( x1 x2 -- f )` | ANS. Vrai quand les deux sont pareils. | P W | forth |
| `>` | `( n1 n2 -- f )` | ANS. Vrai quand n1 est plus grand que n2. | P W | forth |
| `>BODY` | `( xt -- a )` | ANS. L'adresse des données d'un mot créé par `create`. | P W | forth |
| `>in` | `( -- a )` | ANS. Variable : jusqu'où la ligne d'entrée a été lue. | P W | forth |
| `>number` | `( ud1 a n -- ud2 a2 n2 )` | ANS. Lit des chiffres dans la `base` courante et les ajoute à ud1 ; s'arrête au premier caractère qui n'en est pas un. | P W | forth |
| `>R` | `( x -- ) ( R: -- x )` | ANS. Déplace la cellule du sommet vers la pile de retour. La reprendre par `r>` avant la fin du mot. | P W | forth |
| `?` | `( a -- )` | ANS. Affiche la cellule qui est à a. | P W | forth |
| `?do` | `( limit start -- )` | ANS. Comme `do`, mais la boucle ne s'exécute pas du tout quand la limite et le départ sont égaux. | P W | forth |
| `?dup` | `( x -- 0 / x x )` | ANS. Copie la cellule du sommet seulement si elle n'est pas nulle ; pratique avant `if`. | P W | forth |
| `@` | `( a -- x )` | ANS. Lit la cellule qui est à a. | P W | forth |
| `[` | `( -- )` | ANS. Dans une définition : ce qui suit s'exécute tout de suite, jusqu'à `]`. | P W | forth |
| `[']` | `( "name" -- )` | ANS. Dans une définition : le jeton d'exécution du mot, comme un nombre. | P W | forth |
| `[char]` | `( "c" -- )` | ANS. Dans une définition : le code du caractère suivant, comme un nombre. | P W | forth |
| `[compile]` | `( "name" -- )` | ANS. Compile un mot immédiat au lieu de l'exécuter (ancien, voir `postpone`). | P W | forth |
| `\` | `( "line" -- )` | ANS. Un commentaire, jusqu'à la fin de la ligne. | P W | forth |
| `]` | `( -- )` | ANS. Revient à la compilation après `[`. | P W | forth |
| `abort` | `( -- )` | ANS. Vide les piles et revient à l'invite. | P W | forth |
| `abort"` | `( f "text" -- )` | ANS. Dans une définition : quand f est vrai, affiche le texte et abandonne. | P W | forth |
| `abs` | `( n -- u )` | ANS. La valeur sans son signe. | P W | forth |
| `accept` | `( a n -- n2 )` | ANS. Lit au clavier une ligne de n caractères au plus, vers a ; n2 dit combien sont venus. | P W | forth |
| `action-of` | `( "name" -- xt )` | ANS. Le mot qu'un mot `defer` exécute en ce moment. | P W | forth |
| `again` | `( -- )` | ANS. Termine une boucle `begin` qui ne s'arrête jamais d'elle-même. | P W | forth |
| `ahead` | `( -- )` | ANS. Un saut en avant jusqu'à `then`, toujours pris ; pour qui construit des mots de contrôle. | P W | forth |
| `align` | `( -- )` | ANS. Avance la fin du dictionnaire à une adresse où une cellule peut se mettre. | P W | forth |
| `aligned` | `( a -- a2 )` | ANS. La première adresse à partir de a où une cellule peut se mettre. | P W | forth |
| `allocate` | `( n -- a ior )` | ANS. Demande n octets de mémoire au système ; ior vaut 0 quand ils sont donnés. Voir `free`. | P - | forth |
| `allot` | `( n -- )` | ANS. Réserve n octets à la fin du dictionnaire : `create buf 100 allot`. | P W | forth |
| `AND` | `( x1 x2 -- x3 )` | ANS. Les bits mis dans les deux ; aussi le « et » entre deux drapeaux. | P W | forth |
| `at-xy` | `( x y -- )` | ANS. Place le curseur du terminal à la colonne x, ligne y. | P W | forth |
| `base` | `( -- a )` | ANS. Variable : la base dans laquelle les nombres sont lus et affichés (10 par défaut). | P W | forth |
| `begin` | `( -- )` | ANS. Commence une boucle terminée par `until`, `again`, ou `while` et `repeat`. | P W | forth |
| `bl` | `( -- c )` | ANS. Le code de l'espace, 32. | P W | forth |
| `blank` | `( a n -- )` | ANS. Remplit n caractères d'espaces. | P W | forth |
| `blk` | `( -- a )` | ANS. Variable : le bloc en cours de lecture, 0 quand ce n'est pas un bloc. | P W | forth |
| `buffer:` | `( n "name" -- )` | ANS. Crée un mot qui donne l'adresse de n octets réservés pour lui. | P W | forth |
| `bye` | `( -- )` | ANS. Quitte Lugforth. | P W | forth |
| `C!` | `( c a -- )` | ANS. Range un octet à a. | P W | forth |
| `c"` | `( "text" -- a )` | ANS. Dans une définition : le texte précédé de sa longueur (dans le premier octet). | P W | forth |
| `c,` | `( c -- )` | ANS. Ajoute un octet à la fin du dictionnaire. | P W | forth |
| `C@` | `( a -- c )` | ANS. Lit un octet à a. | P W | forth |
| `CASE` | `( -- )` | ANS. Commence un choix selon une valeur : `case 1 of ... endof 2 of ... endof ... endcase`. | P W | forth |
| `catch` | `( i*x xt -- j*x 0 / i*x n )` | ANS. Exécute xt. Donne 0 si tout s'est bien fini, sinon le nombre donné à `throw`, les piles revenues à leur profondeur. | P W | forth |
| `cell+` | `( a -- a2 )` | ANS. L'adresse de la cellule suivante. | P W | forth |
| `cells` | `( n -- n2 )` | ANS. La taille de n cellules en octets (8 chacune sur une machine 64 bits). | P W | forth |
| `char` | `( "c" -- c )` | ANS. Le code du caractère suivant. Dans une définition, prendre `[char]`. | P W | forth |
| `char+` | `( a -- a2 )` | ANS. L'adresse du caractère suivant. | P W | forth |
| `chars` | `( n -- n2 )` | ANS. La taille de n caractères : n. | P W | forth |
| `cmove` | `( a1 a2 n -- )` | ANS. Copie n octets de a1 vers a2, le plus bas en premier. | P W | forth |
| `cmove>` | `( a1 a2 n -- )` | ANS. Copie n octets de a1 vers a2, le plus haut en premier : pour un déplacement vers le haut qui se recouvre. | P W | forth |
| `compare` | `( a1 n1 a2 n2 -- n )` | ANS. Compare deux textes : 0 s'ils sont pareils, -1 si le premier vient avant, 1 s'il vient après. | P W | forth |
| `compile,` | `( xt -- )` | ANS. Ajoute le mot à la définition en cours. | P W | forth |
| `CONSTANT` | `( x "name" -- )` | ANS. Crée un mot qui donne x : `7 constant days`. | P W | forth |
| `count` | `( a -- a+1 n )` | ANS. Le texte d'une chaîne précédée de sa longueur (dans le premier octet). | P W | forth |
| `cr` | `( -- )` | ANS. Va à la ligne. | P W | forth |
| `d+` | `( d1 d2 -- d3 )` | ANS. Additionne deux doubles (des nombres de deux cellules). | P W | forth |
| `d-` | `( d1 d2 -- d3 )` | ANS. Soustrait deux doubles. | P W | forth |
| `d.` | `( d -- )` | ANS. Affiche un double et un espace. | P W | forth |
| `d.r` | `( d width -- )` | ANS. Affiche un double à droite d'un champ de cette largeur. | P W | forth |
| `d0<` | `( d -- f )` | ANS. Vrai quand le double est au-dessous de zéro. | P W | forth |
| `d0=` | `( d -- f )` | ANS. Vrai quand le double est nul. | P W | forth |
| `d2*` | `( d -- d2 )` | ANS. Deux fois un double. | P W | forth |
| `d2/` | `( d -- d2 )` | ANS. La moitié d'un double. | P W | forth |
| `d<` | `( d1 d2 -- f )` | ANS. Vrai quand le double d1 est plus petit que d2. | P W | forth |
| `d=` | `( d1 d2 -- f )` | ANS. Vrai quand les deux doubles sont pareils. | P W | forth |
| `d>f` | `( d -- ) ( F: -- r )` | ANS. Le double en flottant. | P W | forth |
| `d>s` | `( d -- n )` | ANS. Le double en une cellule. | P W | forth |
| `dabs` | `( d -- ud )` | ANS. Le double sans son signe. | P W | forth |
| `decimal` | `( -- )` | ANS. Les nombres sont lus et affichés en base 10. | P W | forth |
| `defer` | `( "name" -- )` | ANS. Crée un mot dont l'action est donnée plus tard par `is` : un nom à appeler avant sa définition, ou à changer. | P W | forth |
| `defer!` | `( xt1 xt2 -- )` | ANS. Donne l'action xt1 au mot différé xt2. | P W | forth |
| `defer@` | `( xt1 -- xt2 )` | ANS. L'action du mot différé xt1. | P W | forth |
| `depth` | `( -- n )` | ANS. Le nombre de cellules qui étaient sur la pile. | P W | forth |
| `df!` | `( a -- ) ( F: r -- )` | ANS. Range un flottant sur 8 octets (double précision). | P W | forth |
| `df@` | `( a -- ) ( F: -- r )` | ANS. Lit un flottant de 8 octets (double précision). | P W | forth |
| `dfalign` | `( -- )` | ANS. Avance la fin du dictionnaire à une adresse où un flottant de 8 octets peut se mettre. | P W | forth |
| `dfaligned` | `( a -- a2 )` | ANS. La première adresse à partir de a où un flottant de 8 octets peut se mettre. | P W | forth |
| `dfloat+` | `( a -- a2 )` | ANS. L'adresse suivante dans un tableau de flottants de 8 octets. | P W | forth |
| `dfloats` | `( n -- n2 )` | ANS. La taille de n flottants de 8 octets. | P W | forth |
| `dmax` | `( d1 d2 -- d3 )` | ANS. Le plus grand de deux doubles. | P W | forth |
| `dmin` | `( d1 d2 -- d3 )` | ANS. Le plus petit de deux doubles. | P W | forth |
| `dnegate` | `( d -- -d )` | ANS. Le double avec l'autre signe. | P W | forth |
| `do` | `( limit start -- )` | ANS. Commence une boucle qui compte du départ jusqu'à la limite, non comprise ; `i` est le compte : `5 0 do i . loop` affiche 0 1 2 3 4. S'exécute au moins une fois, voir `?do`. | P W | forth |
| `does>` | `( -- )` | ANS. Dans un mot qui utilise `create` : ce qui suit est ce que feront les mots qu'il crée, avec l'adresse de leurs données sur la pile. | P W | forth |
| `DROP` | `( x -- )` | ANS. Retire la cellule du sommet. | P W | forth |
| `du<` | `( ud1 ud2 -- f )` | ANS. Comme `d<`, pour des doubles sans signe. | P W | forth |
| `DUP` | `( x -- x x )` | ANS. Copie la cellule du sommet : `: square dup * ;`. | P W | forth |
| `else` | `( -- )` | ANS. L'autre branche de `if`. | P W | forth |
| `emit` | `( c -- )` | ANS. Affiche le caractère de code c. | P W | forth |
| `ENDCASE` | `( x -- )` | ANS. Termine `case` ; retire la valeur quand aucun `of` ne convenait. | P W | forth |
| `ENDOF` | `( -- )` | ANS. Termine la branche d'un `of` ; continue après `endcase`. | P W | forth |
| `environment?` | `( a n -- i*x -1 / 0 )` | ANS. Demande ce que ce Forth sait faire, par le nom d'une possibilité ou d'une limite de la norme. | P W | forth |
| `erase` | `( a n -- )` | ANS. Remplit n octets de zéros. | P W | forth |
| `evaluate` | `( i*x a n -- j*x )` | ANS. Exécute un texte comme s'il était tapé. | P W | forth |
| `EXECUTE` | `( i*x xt -- j*x )` | ANS. Exécute le mot de ce jeton d'exécution (voir `'`). | P W | forth |
| `exit` | `( -- )` | ANS. Quitte le mot tout de suite. Dans un `do`, mettre `unloop` avant. | P W | forth |
| `F!` | `( a -- ) ( F: r -- )` | ANS. Range un flottant. | P W | forth |
| `F**` | `( F: r1 r2 -- r3 )` | ANS. r1 à la puissance r2. | P W | forth |
| `f.` | `( F: r -- )` | ANS. Affiche un flottant, avec le nombre de chiffres de `precision`. | P W | forth |
| `f>d` | `( F: r -- ) ( -- d )` | ANS. Le flottant en entier double. | P W | forth |
| `F@` | `( a -- ) ( F: -- r )` | ANS. Lit un flottant. | P W | forth |
| `FABS` | `( F: r1 -- r2 )` | ANS. Le flottant sans son signe. | P W | forth |
| `facos` | `( F: r1 -- r2 )` | ANS. L'angle, en radians, dont le cosinus est r1. | P W | forth |
| `facosh` | `( F: r1 -- r2 )` | ANS. L'inverse de `fcosh`. | P W | forth |
| `falign` | `( -- )` | ANS. Avance la fin du dictionnaire à une adresse où un flottant peut se mettre. | P W | forth |
| `faligned` | `( a -- a2 )` | ANS. La première adresse à partir de a où un flottant peut se mettre. | P W | forth |
| `falog` | `( F: r1 -- r2 )` | ANS. 10 à la puissance r1. | P W | forth |
| `false` | `( -- 0 )` | ANS. Le drapeau faux, 0. | P W | forth |
| `fasin` | `( F: r1 -- r2 )` | ANS. L'angle, en radians, dont le sinus est r1. | P W | forth |
| `fasinh` | `( F: r1 -- r2 )` | ANS. L'inverse de `fsinh`. | P W | forth |
| `fatan` | `( F: r1 -- r2 )` | ANS. L'angle, en radians, dont la tangente est r1. | P W | forth |
| `FATAN2` | `( F: y x -- r )` | ANS. L'angle du point x y vu de l'origine, en radians. | P W | forth |
| `fatanh` | `( F: r1 -- r2 )` | ANS. L'inverse de `ftanh`. | P W | forth |
| `FCOS` | `( F: r1 -- r2 )` | ANS. Le cosinus d'un angle en radians. | P W | forth |
| `fcosh` | `( F: r1 -- r2 )` | ANS. Le cosinus hyperbolique. | P W | forth |
| `fdepth` | `( -- n )` | ANS. Le nombre de flottants sur la pile des flottants. | P W | forth |
| `fe.` | `( F: r -- )` | ANS. Affiche un flottant avec un exposant multiple de 3. | P W | forth |
| `FEXP` | `( F: r1 -- r2 )` | ANS. e à la puissance r1. | P W | forth |
| `fexpm1` | `( F: r1 -- r2 )` | ANS. e à la puissance r1, moins 1. | P W | forth |
| `ffield:` | `( n "name" -- n2 )` | ANS. Ajoute à une structure un champ pour un flottant. | P W | forth |
| `file-status` | `( a n -- x ior )` | ANS. ior vaut 0 quand le fichier nommé a n est là. | P - | forth |
| `fill` | `( a n c -- )` | ANS. Remplit n octets de c. | P W | forth |
| `FLN` | `( F: r1 -- r2 )` | ANS. Le logarithme naturel. | P W | forth |
| `flnp1` | `( F: r1 -- r2 )` | ANS. Le logarithme naturel de r1 + 1. | P W | forth |
| `float+` | `( a -- a2 )` | ANS. L'adresse suivante dans un tableau de flottants. | P W | forth |
| `floats` | `( n -- n2 )` | ANS. La taille de n flottants en octets. | P W | forth |
| `flog` | `( F: r1 -- r2 )` | ANS. Le logarithme en base 10. | P W | forth |
| `FLOOR` | `( F: r1 -- r2 )` | ANS. Le nombre entier juste au-dessous de r1, ou r1. | P W | forth |
| `flush-file` | `( fh -- ior )` | ANS. Fait écrire maintenant par le système ce qui a été donné à `write-file`. | P - | forth |
| `fm/mod` | `( d n -- rem quot )` | ANS. Divise un double par une cellule, arrondi vers le bas. | P W | forth |
| `FMAX` | `( F: r1 r2 -- r3 )` | ANS. Le plus grand de deux flottants. | P W | forth |
| `FMIN` | `( F: r1 r2 -- r3 )` | ANS. Le plus petit de deux flottants. | P W | forth |
| `FNEGATE` | `( F: r -- -r )` | ANS. Le flottant avec l'autre signe. | P W | forth |
| `forget` | `( "name" -- )` | ANS. Retire le mot et tous ceux qui ont été définis après lui. Voir `marker`. | P W | forth |
| `free` | `( a -- ior )` | ANS. Rend la mémoire prise par `allocate`. | P - | forth |
| `FROT` | `( F: r1 r2 r3 -- r2 r3 r1 )` | ANS. Amène le troisième flottant au sommet. | P W | forth |
| `fround` | `( F: r1 -- r2 )` | ANS. Le nombre entier le plus proche. | P W | forth |
| `fs.` | `( F: r -- )` | ANS. Affiche un flottant avec un exposant : 1.5E3. | P W | forth |
| `FSIN` | `( F: r1 -- r2 )` | ANS. Le sinus d'un angle en radians. | P W | forth |
| `FSINCOS` | `( F: r -- sine cosine )` | ANS. Le sinus et le cosinus d'un angle en radians. | P W | forth |
| `fsinh` | `( F: r1 -- r2 )` | ANS. Le sinus hyperbolique. | P W | forth |
| `ftan` | `( F: r1 -- r2 )` | ANS. La tangente d'un angle en radians. | P W | forth |
| `ftanh` | `( F: r1 -- r2 )` | ANS. La tangente hyperbolique. | P W | forth |
| `f~` | `( F: r1 r2 r3 -- ) ( -- f )` | ANS. Vrai quand r1 et r2 diffèrent de moins de r3 ; r3 = 0 : les mêmes bits ; r3 au-dessous de zéro : par rapport à leur taille. | P W | forth |
| `get-current` | `( -- wid )` | ANS. La liste de mots où vont les nouveaux mots. | P W | forth |
| `get-order` | `( -- widn ... wid1 n )` | ANS. Les listes de mots où l'on cherche, wid1 en premier, et leur nombre. | P W | forth |
| `here` | `( -- a )` | ANS. La fin du dictionnaire, là où `,` et `allot` ajoutent. | P W | forth |
| `hex` | `( -- )` | ANS. Les nombres sont lus et affichés en base 16. | P W | forth |
| `hold` | `( c -- )` | ANS. Entre `<#` et `#>` : ajoute le caractère c. | P W | forth |
| `holds` | `( a n -- )` | ANS. Entre `<#` et `#>` : ajoute un texte. | P W | forth |
| `I` | `( -- n )` | ANS. Le compte de la boucle `do` en cours. | P W | forth |
| `if` | `( f -- )` | ANS. Exécute ce qui suit quand f n'est pas nul, jusqu'à `else` ou `then` : `if ... else ... then`. | P W | forth |
| `IMMEDIATE` | `( -- )` | ANS. Le dernier mot défini s'exécute même dans une définition. | P W | forth |
| `include` | `( "file" -- )` | ANS. Lit un fichier comme s'il était tapé. | P W | forth |
| `include-file` | `( i*x fh -- j*x )` | ANS. Comme `include`, pour un fichier ouvert. | P - | forth |
| `included` | `( i*x a n -- j*x )` | ANS. Comme `include`, pour le fichier nommé a n. | P W | forth |
| `invert` | `( x -- x2 )` | ANS. Retourne chaque bit. | P W | forth |
| `is` | `( xt "name" -- )` | ANS. Donne son action à un mot `defer` : `' dup is action`. | P W | forth |
| `J` | `( -- n )` | ANS. Le compte de la boucle `do` qui entoure celle en cours. | P W | forth |
| `key` | `( -- c )` | ANS. Attend une touche et donne son code. | P W | forth |
| `key?` | `( -- f )` | ANS. Vrai quand une touche a été pressée ; `key` n'attendra pas. | P W | forth |
| `leave` | `( -- )` | ANS. Quitte la boucle `do` tout de suite. | P W | forth |
| `literal` | `( x -- )` | ANS. Dans une définition : compile x comme un nombre : `[ 60 60 * ] literal`. | P W | forth |
| `locals\|` | `( x1 ... xn "names\|" -- )` | ANS. Des variables locales, le premier nom prend le sommet de la pile (ancien, voir `{:`). | P W | forth |
| `loop` | `( -- )` | ANS. Termine `do`, avec un pas de 1. | P W | forth |
| `LSHIFT` | `( x u -- x2 )` | ANS. Décale les bits de u places vers la gauche. | P W | forth |
| `m*` | `( n1 n2 -- d )` | ANS. Multiplie deux cellules, en un double. | P W | forth |
| `m*/` | `( d n1 n2 -- d2 )` | ANS. d * n1 / n2, avec un produit de trois cellules. | P W | forth |
| `m+` | `( d n -- d2 )` | ANS. Ajoute une cellule à un double. | P W | forth |
| `marker` | `( "name" -- )` | ANS. Crée un mot qui, exécuté, se retire avec tout ce qui a été défini après lui. | P W | forth |
| `max` | `( n1 n2 -- n3 )` | ANS. Le plus grand des deux. | P W | forth |
| `min` | `( n1 n2 -- n3 )` | ANS. Le plus petit des deux. | P W | forth |
| `mod` | `( n1 n2 -- n3 )` | ANS. Le reste de n1 / n2, avec le signe de n2. | P W | forth |
| `move` | `( a1 a2 n -- )` | ANS. Copie n octets de a1 vers a2, juste même s'ils se recouvrent. | P W | forth |
| `name>string` | `( nt -- a n )` | ANS. Le nom d'un mot. | P W | forth |
| `negate` | `( n -- -n )` | ANS. Le nombre avec l'autre signe. | P W | forth |
| `nip` | `( x1 x2 -- x2 )` | ANS. Retire la deuxième cellule. | P W | forth |
| `OF` | `( x1 x2 -- / x1 )` | ANS. Dans un `case` : exécute ce qui suit, jusqu'à `endof`, quand les deux sont pareils. | P W | forth |
| `OR` | `( x1 x2 -- x3 )` | ANS. Les bits mis dans l'un ou l'autre ; aussi le « ou » entre deux drapeaux. | P W | forth |
| `OVER` | `( x1 x2 -- x1 x2 x1 )` | ANS. Copie la deuxième cellule au sommet. | P W | forth |
| `pad` | `( -- a )` | ANS. Une place pour un texte de passage ; elle se déplace avec `here`. | P W | forth |
| `page` | `( -- )` | ANS. Efface l'écran. | P W | forth |
| `parse-name` | `( "name" -- a n )` | ANS. Le mot suivant de l'entrée, sans les espaces autour. | P W | forth |
| `pick` | `( xu ... x0 u -- xu ... x0 xu )` | ANS. Copie la cellule qui est u places sous le sommet : `0 pick` est `dup`. | P W | forth |
| `postpone` | `( "name" -- )` | ANS. Dans une définition : le mot sera compilé quand la définition s'exécutera ; pour écrire des mots qui compilent. | P W | forth |
| `precision` | `( -- n )` | ANS. Le nombre de chiffres que `f.` montre après la virgule. | P W | forth |
| `quit` | `( -- )` | ANS. Revient à l'invite sans message ; la pile est gardée. | P W | forth |
| `R>` | `( -- x ) ( R: x -- )` | ANS. Reprend une cellule de la pile de retour. | P W | forth |
| `R@` | `( -- x ) ( R: x -- x )` | ANS. Copie le sommet de la pile de retour. | P W | forth |
| `read-line` | `( a n fh -- n2 f ior )` | ANS. Lit vers a une ligne de n caractères au plus ; f est faux à la fin du fichier. | P - | forth |
| `recurse` | `( -- )` | ANS. Appelle le mot en cours de définition. | P W | forth |
| `refill` | `( -- f )` | ANS. Lit la ligne suivante de l'entrée ; faux quand il n'y en a plus. | P W | forth |
| `rename-file` | `( a1 n1 a2 n2 -- ior )` | ANS. Donne au fichier a1 n1 le nom a2 n2. | P - | forth |
| `repeat` | `( -- )` | ANS. Termine `begin ... while` : retourne à `begin`. | P W | forth |
| `replaces` | `( a1 n1 a2 n2 -- )` | ANS. Dans les textes donnés à `substitute`, %nom% (a2 n2) devient a1 n1. | P W | forth |
| `represent` | `( a n -- exp f1 f2 ) ( F: r -- )` | ANS. Les n premiers chiffres d'un flottant à a, son exposant, son signe, et s'il est un nombre. | P W | forth |
| `required` | `( i*x a n -- j*x )` | ANS. Comme `included`, seulement la première fois pour un fichier. | P - | forth |
| `resize` | `( a n -- a2 ior )` | ANS. Change la taille d'une mémoire prise par `allocate` ; elle peut se déplacer. | P - | forth |
| `resize-file` | `( ud fh -- ior )` | ANS. Change la taille d'un fichier ouvert. | P - | forth |
| `restore-input` | `( xn ... x1 n -- f )` | ANS. Revient à l'endroit de l'entrée gardé par `save-input` ; faux quand tout s'est bien passé. | P W | forth |
| `roll` | `( xu ... x0 u -- xu-1 ... x0 xu )` | ANS. Amène au sommet la cellule qui est u places sous lui : `2 roll` est `rot`. | P W | forth |
| `rot` | `( x1 x2 x3 -- x2 x3 x1 )` | ANS. Amène la troisième cellule au sommet. | P W | forth |
| `RSHIFT` | `( x u -- x2 )` | ANS. Décale les bits de u places vers la droite ; des zéros entrent. | P W | forth |
| `s"` | `( "text" -- a n )` | ANS. Un texte : son adresse et sa longueur : `s" hello" type`. | P W | forth |
| `s>d` | `( n -- d )` | ANS. La cellule en double. | P W | forth |
| `s\"` | `( "text" -- a n )` | ANS. Comme `s"`, avec des codes tels que `\n` (nouvelle ligne), `\t` (tabulation) et `\"`. | P W | forth |
| `save-input` | `( -- xn ... x1 n )` | ANS. Décrit l'endroit atteint dans l'entrée, pour `restore-input`. | P W | forth |
| `search` | `( a1 n1 a2 n2 -- a3 n3 f )` | ANS. Cherche le texte a2 n2 dans a1 n1 ; s'il est trouvé, a3 n3 est ce qui reste à partir de là. | P W | forth |
| `search-wordlist` | `( a n wid -- 0 / xt 1 / xt -1 )` | ANS. Cherche un mot dans une seule liste : 1 immédiat, -1 non. | P W | forth |
| `set-current` | `( wid -- )` | ANS. Les nouveaux mots vont dans cette liste de mots. | P W | forth |
| `set-order` | `( widn ... wid1 n -- )` | ANS. Fixe les listes de mots où l'on cherche, wid1 en premier. | P W | forth |
| `set-precision` | `( n -- )` | ANS. Le nombre de chiffres que `f.` montrera après la virgule. | P W | forth |
| `sfalign` | `( -- )` | ANS. Avance la fin du dictionnaire à une adresse où un flottant de 4 octets peut se mettre. | P W | forth |
| `sfaligned` | `( a -- a2 )` | ANS. La première adresse à partir de a où un flottant de 4 octets peut se mettre. | P W | forth |
| `sign` | `( n -- )` | ANS. Entre `<#` et `#>` : ajoute un signe moins quand n est au-dessous de zéro. | P W | forth |
| `sliteral` | `( a n -- )` | ANS. Dans une définition : compile le texte, redonné quand le mot s'exécute. | P W | forth |
| `sm/rem` | `( d n -- rem quot )` | ANS. Divise un double par une cellule, arrondi vers zéro. | P W | forth |
| `source` | `( -- a n )` | ANS. L'entrée en cours de lecture, une ligne entière. | P W | forth |
| `source-id` | `( -- x )` | ANS. D'où vient l'entrée : 0 le clavier, -1 `evaluate`, sinon un fichier. | P W | forth |
| `space` | `( -- )` | ANS. Affiche un espace. | P W | forth |
| `spaces` | `( n -- )` | ANS. Affiche n espaces. | P W | forth |
| `state` | `( -- a )` | ANS. Variable : non nulle pendant qu'une définition est compilée. | P W | forth |
| `substitute` | `( a1 n1 a2 n2 -- a2 n3 n )` | ANS. Copie a1 n1 vers a2 en remplaçant ses %noms% (voir `replaces`) ; n dit combien l'ont été. | P W | forth |
| `SWAP` | `( x1 x2 -- x2 x1 )` | ANS. Échange les deux cellules du sommet. | P W | forth |
| `synonym` | `( "new" "old" -- )` | ANS. Donne un second nom à un mot. | P W | forth |
| `then` | `( -- )` | ANS. Termine `if`. | P W | forth |
| `throw` | `( n -- )` | ANS. Ne fait rien quand n vaut 0 ; sinon revient au dernier `catch`, qui donne n. | P W | forth |
| `to` | `( x "name" -- )` | ANS. Change une `value` ou une variable locale : `5 to speed`. | P W | forth |
| `true` | `( -- -1 )` | ANS. Le drapeau vrai, -1 : tous les bits mis. | P W | forth |
| `tuck` | `( x1 x2 -- x2 x1 x2 )` | ANS. Copie la cellule du sommet sous la deuxième. | P W | forth |
| `type` | `( a n -- )` | ANS. Affiche un texte. | P W | forth |
| `u.` | `( u -- )` | ANS. Affiche un nombre sans signe, et un espace. | P W | forth |
| `u.r` | `( u width -- )` | ANS. Affiche un nombre sans signe à droite d'un champ de cette largeur. | P W | forth |
| `U<` | `( u1 u2 -- f )` | ANS. Comme `<`, pour des nombres sans signe ; aussi pour des adresses. | P W | forth |
| `u>` | `( u1 u2 -- f )` | ANS. Comme `>`, pour des nombres sans signe. | P W | forth |
| `um*` | `( u1 u2 -- ud )` | ANS. Multiplie deux cellules sans signe, en un double. | P W | forth |
| `um/mod` | `( ud u -- rem quot )` | ANS. Divise un double par une cellule, le tout sans signe. | P W | forth |
| `unescape` | `( a1 n1 a2 -- a2 n2 )` | ANS. Copie un texte en doublant chaque %, pour que `substitute` le laisse tel quel. | P W | forth |
| `UNLOOP` | `( -- )` | ANS. Retire le compte de la boucle `do`, avant `exit`. | P W | forth |
| `until` | `( f -- )` | ANS. Termine `begin` : y retourne jusqu'à ce que f soit vrai. | P W | forth |
| `unused` | `( -- n )` | ANS. Les octets qui restent dans le dictionnaire. | P W | forth |
| `value` | `( x "name" -- )` | ANS. Crée un mot qui donne x et peut être changé par `to`. | P W | forth |
| `VARIABLE` | `( "name" -- )` | ANS. Crée un mot qui donne l'adresse d'une cellule, lue par `@` et écrite par `!`. | P W | forth |
| `while` | `( f -- )` | ANS. Dans `begin ... while ... repeat` : continue quand f est vrai, sinon quitte la boucle. | P W | forth |
| `within` | `( n low high -- f )` | ANS. Vrai quand low <= n < high. | P W | forth |
| `word` | `( c "text" -- a )` | ANS. Le texte suivant de l'entrée jusqu'au caractère c, précédé de sa longueur (voir `parse-name`). | P W | forth |
| `wordlist` | `( -- wid )` | ANS. Crée une liste de mots, nouvelle et vide. | P W | forth |
| `write-line` | `( a n fh -- ior )` | ANS. Écrit le texte et une nouvelle ligne. | P - | forth |
| `XOR` | `( x1 x2 -- x3 )` | ANS. Les bits mis dans un seul des deux. | P W | forth |
| `{:` | `( x1 ... xn "names" -- )` | ANS. Des variables locales : `{: a b \| c -- :}` prend deux cellules de la pile, b le sommet, et c commence à 0. | P W | forth |

### Autres

| Mot | Pile | Ce qu'il fait | P W | Couche |
|------|-------|--------------|-----|-------|
| `+field` | `( n1 n2 "name" -- n3 )` |  | P W | forth |
| `2+` | `( n -- n )` | Ajoute 2 à un nombre. | P W | lugforth |
| `2-` | `( n -- n )` | Enlève 2 à un nombre. | P W | lugforth |
| `>float` | `( a n -- r true \| false )` | Le texte standard d'un flottant (12.6.1.0558) : [signe] chiffres [. chiffres0] ou [signe] . chiffres, puis un exposant facultatif : e E d D, ou un signe seul, puis chiffres0. Un texte fait de blancs vaut 0 ; tout autre blanc fait que ce n'est pas un flottant. | P W | forth |
| `>name-length` | `( xt -- n )` | La longueur en octets du nom d'une définition. | - W |  |
| `[defined]` | `( "name" -- f )` | Vrai quand le mot suivant est dans le dictionnaire. Sert surtout avec [if] : [defined] foo [if] ... [then]. Comme le veut la norme, le drapeau reste sur la pile dans tous les états : dans une définition, il est pour un [if] (ou [ [defined] foo ] literal). | P W | forth |
| `[undefined]` | `( "name" -- f )` | Vrai quand le mot suivant n'est pas dans le dictionnaire : l'inverse de [defined]. | P W | forth |
| `alpha` | `( a -- )` | Fixe l'opacité de la couleur de dessin, 0 à 255 (après `color`, qui la remet au maximum). | - W |  |
| `anew` | `( "name" -- )` | Comme marker, mais oublie d'abord le mot de ce nom et tout ce qui le suit s'il existe : un fichier peut ainsi être rechargé sans empiler ses mots. | P W | lugforth |
| `apps` | `( -- )` | La couche des programmes chargés quand on les appelle, `ed writhdeck gfx x11 visual asm lib-needs`... (vocabulaire) : `also apps` l'ajoute. | P W | forth |
| `begin-structure` | `( "name" -- addr 0 )` |  | P W | forth |
| `black` | `( -- $rrggbb )` | La couleur noir, $000000 : `black color`. | - W |  |
| `blue` | `( -- $rrggbb )` | La couleur bleu, $0000ff : `blue color`. | - W |  |
| `box` | `( x y w h -- )` | Remplit un rectangle. À l'invite du web, ouvre d'abord la zone de dessin. | - W |  |
| `brown` | `( -- $rrggbb )` | La couleur marron, $804000 : `brown color`. | - W |  |
| `CALL` | `( xt -- )` | Appelle une fonction étrangère. Utilisé par `sofunc`, `sysfunc` (POSIX) et `JSWORD:` (web). | - W |  |
| `cell-` | `( a -- a )` | L'adresse de la cellule précédente : a moins la taille d'une cellule (8 octets). | P W | lugforth |
| `cfield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `circle` | `( cx cy r -- )` | Trace le contour d'un cercle. | - W |  |
| `cls` | `( -- )` | Efface la zone de dessin en noir. | - W |  |
| `color` | `( $rrggbb -- )` | Fixe la couleur de dessin : `red color`, `$ff8000 color`. | - W |  |
| `colors` | `( -- )` | Version web : affiche les 256 couleurs du terminal, pour voir ce que donnent `fg` et `bg`. | - W |  |
| `console-colors` | `( fg bg -- )` | Fixe les couleurs du texte et du fond de la fenêtre console ou de la page web, comme `SCREEN 7,4` sur un Thomson TO7 : de 0 à 15, les couleurs de `ink` ; un autre nombre est `$rrggbb` ; -1 garde la couleur. | - W |  |
| `cs-pick` | `( n -- )` |  | P W | forth |
| `cs-roll` | `( n -- )` |  | P W | forth |
| `cyan` | `( -- $rrggbb )` | La couleur cyan, $00ffff : `cyan color`. | - W |  |
| `d>` | `( d d -- f )` | Vrai quand le double signé d1 est plus grand que d2. | P W | lugforth |
| `default-key` | `( -- c )` | L'entrée standard `key` de la plateforme, ce que fait `key` par défaut. | P - | lugforth |
| `default-type` | `( a n -- )` | La sortie standard `type` de la plateforme, ce que fait `type` par défaut. | P - | lugforth |
| `dffield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `disc` | `( cx cy r -- )` | Remplit un disque. | - W |  |
| `dot` | `( x y -- )` | Dessine un pixel. À l'invite du web, ouvre d'abord la zone de dessin. | - W |  |
| `ed` | `( "file" -- )` | L'éditeur de texte écrit en Forth. Voir le manuel. | P - | apps |
| `ed-arg` |  |  | P - | lugforth |
| `ed-arg-n` | `( -- n )` | La longueur du nom de fichier gardé dans `ed-arg` (le nom tapé après `ed` ou `writhdeck`). | P - | lugforth |
| `ed-go` |  |  | P - | lugforth |
| `ed-loaded` |  |  | P - | lugforth |
| `ed-src` |  |  | P - | lugforth |
| `ekey` | `( -- u )` |  | P W | forth |
| `ekey>char` | `( u -- u false \| ch true )` |  | P W | forth |
| `ekey?` | `( -- f )` |  | P W | forth |
| `emit?` | `( -- f )` |  | P W | forth |
| `end-structure` | `( addr n -- )` |  | P W | forth |
| `eval-copy` | `( a n -- )` | Évalue la chaîne a n après l'avoir copiée sur le tas, puis rétablit l'entrée. Sert pour du code gardé en chaîne et que l'évaluation écraserait (celui d'ed, de writhdeck et de la fenêtre console). | P - | lugforth |
| `field:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `fill32` | `( a n v )` | 4 octets chacun : l!, pas ! | - W |  |
| `form` | `( -- h w )` | La hauteur et la largeur du terminal, en caractères. | P - | lugforth |
| `forth-builtins` | `( -- )` | Le vocabulaire tout au fond de `forth`, avec les mots définis en C. Ils sont déplacés dans `forth` au démarrage. | P W | forth |
| `forth-wordlist` |  |  | P W | forth |
| `frame` | `( x y w h -- )` | Trace le contour d'un rectangle. | - W |  |
| `ftrunc` | `( r -- r' )` |  | P W | forth |
| `fvalue` | `( r "name" -- )` |  | P W | forth |
| `gfx` | `( -- )` | Mots de dessin, de clavier et de son pour les jeux, chargés à la demande (SDL2 sous Linux, Windows et macOS ; le framebuffer sur les cartes et DOS ; le canvas sur le web) ; ensuite, le vocabulaire où ils sont. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `gfx-abc` | `( -- )` | Lecteur d'airs en notation ABC, chargé à la demande (le même que `sdl2-abc`). Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `gfx-font` | `( -- )` | Charge les mots des polices : SDL2_ttf (TrueType) sous Linux, Windows et macOS ; sur les cartes et DOS, la police 8x8 intégrée de `gfx`. Ancien nom : `sdl2-ttf`. Voir `docs/fr/07_GFX_fr.md`. | P - | apps |
| `gfx-image` | `( -- )` | Charge les mots des images : SDL2_image (fichiers) sous Linux, Windows et macOS ; sur les cartes, DOS et le web, ceux de `gfx`. Ancien nom : `sdl2-image`. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `gfx-sound` | `( -- )` | Charge les mots des fichiers de son et de musique : SDL2_mixer sous Linux, Windows et macOS ; sur les cartes, DOS et le web, ceux de `gfx`. Ancien nom : `sdl2-mixer`. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `gfx-tic80` | `( -- )` | Mots de la console imaginaire TIC-80 (`CLS`, `PIX`, `RECT`, `CIRC`, `PRINT`, `BTN`...), chargés à la demande dans le vocabulaire `tic80`, avec les noms et les effets de pile de `ports/tic80/api.h` ; `tic80-run` appelle `BOOT` et `TIC` à 60 images par seconde. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `graphic` | `( -- )` | Charge `sdl2` et fait marcher les mots de dessin (`line`, `box`, `color`, `cls`...) à l'invite : sous le texte dans la fenêtre console, dans une zone de dessin au-dessus de lui sur la page web. | - W |  |
| `gray` | `( -- $rrggbb )` | La couleur gris, $808080 : `gray color`. | - W |  |
| `green` | `( -- $rrggbb )` | La couleur vert, $00c000 : `green color`. | - W |  |
| `gui-load` | `( -- )` | Compile le code de la fenêtre console (`gui-src`) s'il ne l'est pas encore. | P - | lugforth |
| `gui-src` | `( -- a n )` | Le source de la fenêtre console (`lugforth --gui`), une chaîne compilée à la première ouverture de la fenêtre. | P - | lugforth |
| `gui-ttf-src` | `( -- a n )` | Le source de la partie TrueType de la fenêtre console, compilé seulement quand une police est demandée. | P - | lugforth |
| `gui-tty?` | `( -- f )` | Vrai quand l'entrée standard est un terminal (la fenêtre n'est alors pas nécessaire). | P - | lugforth |
| `help-en` | `( -- )` | `help` d'après le manuel anglais, jusqu'à la fin de la session. | P - | apps |
| `help-fr` | `( -- )` | `help` d'après le manuel français, jusqu'à la fin de la session. | P - | apps |
| `hline` | `( x y w -- )` | Dessine une ligne horizontale de w pixels. | - W |  |
| `ink` | `( n -- )` | Fixe la couleur de dessin par son numéro, 0 à 15 (0 noir, 1 rouge, 2 vert, 3 jaune, 4 bleu, 5 magenta, 6 cyan, 7 blanc...). | - W |  |
| `layers` | `( -- )` | Chaque vocabulaire avec son nombre de mots ; + : dans l'ordre de recherche, ou une couche active. | P W | forth |
| `layers-all` | `( -- )` | Toutes les couches : forth trouve tous les mots. | P W | forth |
| `layers-base` | `( -- )` | Aucune couche : forth n'a que les mots standard ; also NOM ajoute un vocabulaire. | P W | forth |
| `lib-again` | `( a n -- )` | la bibliothèque a redéfini le mot a n : exécute le nouveau, qui lit lui-même la ligne | P - | apps |
| `lib-include` | `( a n -- )` | Inclut une fois le fichier a n de lib/ (ce que fait `lib-needs` avec un nom lu) : depuis un dossier, sinon depuis le zip collé à lugforth (lugforth-full) ou lugforth-lib.zip à côté. | P - | apps |
| `lib-needs` | `( "name" -- )` | Inclut une fois le fichier de lib/, comme needs, depuis n'importe quel dossier : `lib-needs httpd.fs`, `lib-needs pthreads.fs`. | P - | apps |
| `lib-path` | `( a n -- a2 n2 )` | Le chemin entier du fichier a n de lib/, les bibliothèques qui ne sont pas intégrées, depuis n'importe quel dossier : $LUGFORTH_LIB, à côté de lugforth, ../../lib (l'arbre des sources), ../share/lugforth/lib, ../data/lugforth/lib (Haiku), $LUGFORTH_EXAMPLES/../lib. Lance une erreur s'il n'est nulle part. | P - | apps |
| `line` | `( x1 y1 x2 y2 -- )` | Trace une ligne dans la couleur courante. Tapé à l'invite du web avant `graphic`, ouvre d'abord la zone de dessin. | - W |  |
| `lineto` | `( x y -- )` | Une ligne depuis la fin du dernier `line`, `lineto` ou `plot` jusqu'à x y (mots courts de gfx). Voir docs/fr/09_GFX-words_fr.md. | - W |  |
| `lug-turnkey` | `( "program" "name" [ "file" ... ] -- )` | Réunit un programme et les fichiers que ses sources nomment dans name.lug ; avec `--bin`, aussi une copie de lugforth nommée name (lib/turnkey.fs, Linux) : `lug-turnkey game.fs mygame levels/ --bin`. `--icon logo.png` donne au conteneur son icon.png. | P - | apps |
| `lugforth` | `( -- )` | La couche des extensions de Lugforth et d'uEforth (vocabulaire) : `also lugforth` l'ajoute à l'ordre de recherche, `layers-all` active toutes les couches. Voir la partie sur les couches du manuel. | P W | forth |
| `lugforth-builtins` |  | La branche qui contient les primitives en C non standard (`sp@ -rot >link`...), dans la couche lugforth. | P W | lugforth |
| `magenta` | `( -- $rrggbb )` | La couleur magenta, $ff00ff : `magenta color`. | - W |  |
| `n>r` | `( i*x n -- )` |  | P W | forth |
| `name>compile` | `( nt -- x xt )` |  | P W | forth |
| `name>interpret` | `( nt -- xt )` |  | P W | forth |
| `noop` | `( -- )` | Ne fait rien. Pratique comme action par défaut d'un defer. | P W | lugforth |
| `not` | `( f -- f )` | Retourne un drapeau (pareil que 0=) : 0 donne -1 (vrai), toute autre valeur donne 0 (faux). | P W | lugforth |
| `nr>` | `( -- i*x n )` |  | P W | forth |
| `ok` | `( -- )` | Affiche le ` ok` après l'interprétation d'une ligne. | P W | lugforth |
| `opengl` | `( -- )` | charge les mots de la 3D (OpenGL ES 3.0, WebGL 2) et gfx | P W | apps |
| `orange` | `( -- $rrggbb )` | La couleur orange, $ff8000 : `orange color`. | - W |  |
| `order-keep` | `( i*x xt -- j*x )` | Exécute xt ; après lui, même après un throw, l'ordre de recherche et le vocabulaire courant sont comme avant. | P - | lugforth |
| `order-restore` | `( buf -- )` | Rétablit l'ordre de recherche et le vocabulaire courant d'order-save, et libère sa copie. | P - | lugforth |
| `order-save` | `( -- buf )` | Copie sur le tas l'ordre de recherche et le vocabulaire courant. | P - | lugforth |
| `pager-off` | `( -- )` | Arrête le pagineur. | P - | lugforth |
| `pager-on` | `( -- )` | À l'invite, arrête la sortie à chaque écran plein (espace, Entrée ou q). | P - | lugforth |
| `paint` | `( x y -- )` | Remplissage au crayon : la zone de la couleur trouvée en x y, jusqu'à toute autre couleur (mots courts de gfx, common/flood.fs). Voir docs/fr/09_GFX-words_fr.md. | - W |  |
| `pink` | `( -- $rrggbb )` | La couleur rose, $ff80c0 : `pink color`. | - W |  |
| `place` | `( a n dst -- )` | Copie la chaîne a n vers dst précédée de sa longueur : la longueur dans le premier octet, puis les caractères. | P W | lugforth |
| `plot` | `( x y -- )` | Autre nom de `dot` (mots courts de gfx) : dessine un pixel, et `lineto` part de là. Voir docs/fr/09_GFX-words_fr.md. | - W |  |
| `posix` | `( -- )` | Vocabulaire des appels système et des constantes de Linux et de macOS. | P - | lugforth |
| `purple` | `( -- $rrggbb )` | La couleur violet, $800080 : `purple color`. | - W |  |
| `rand-seed` |  | La graine de random (un générateur congruentiel linéaire). La changer donne une autre suite : ms-ticks 1 or rand-seed ! | P W | lugforth |
| `random` | `( n -- r )` | Fonction JavaScript de la page web. | P W | lugforth |
| `red` | `( -- $rrggbb )` | La couleur rouge, $ff0000 : `red color`. | - W |  |
| `rgb` | `( r g b -- )` | Fixe la couleur de dessin par ses trois composantes, 0 à 255. | - W |  |
| `rgba` | `( r g b a -- )` | Pareil que `rgb`, avec l'opacité (alpha). | - W |  |
| `scan` | `( a n ch -- a n )` | Saute les caractères de la chaîne a n jusqu'au premier ch. Laisse le reste, à partir de ce caractère (n vaut 0 si ch n'est pas trouvé). | P W | lugforth |
| `sdl2` | `( -- )` | Le premier nom de `gfx` : charge les mêmes mots et, une fois qu'ils le sont, choisit leur vocabulaire. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `sdl2-abc` | `( -- )` | Lecteur d'airs en notation ABC, chargé à la demande. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `sdl2-image` | `( -- )` | Images par SDL2_image, chargées à la demande. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `sdl2-mixer` | `( -- )` | Son, musique et soundfont par SDL2_mixer, chargés à la demande. Voir `docs/fr/07_GFX_fr.md`. | P W | apps |
| `sdl2-ttf` | `( -- )` | Texte par SDL2_ttf, chargé à la demande. Voir `docs/fr/07_GFX_fr.md`. | P - | apps |
| `shell` | `( -- )` | La couche des commandes du shell, `ls cd pwd cat cp mv rm mkdir rmdir touch dump-file` (vocabulaire) : `also shell` l'ajoute. | P W | forth |
| `skip` | `( a n ch -- a n )` | Saute les caractères ch du début de la chaîne a n. Laisse le reste, à partir du premier caractère qui n'est pas ch. | P W | lugforth |
| `sockets` | `( -- )` | Sockets BSD, chargés à la demande. | P - | lugforth |
| `spleen-b64` | `( -- a n )` | Les dessins des lettres de Spleen en base64 : 27008 octets une fois décodés (8x16, puis 12x24, puis 16x32). | P - | lugforth |
| `system` | `( a n -- )` | exécute une commande du shell : le SYSTEM de Forth 2012 (son résultat est perdu) | P - | forth |
| `termios` | `( -- )` | Vocabulaire de la gestion du terminal. | P - | lugforth |
| `tic80-loader` | `( -- )` | Le vocabulaire de ce qui trouve et charge les mots et les cartouches de TIC-80 (`tic80-cart?`, `tic80-included`, `tic80-source`...) : `also tic80-loader`. | P W | lugforth |
| `traverse-wordlist` | `( i*x xt wid -- j*x )` | Appelle xt ( nt -- f ) sur chaque mot de wid, le plus récent en premier, tant qu'il donne vrai. Les mots du noyau (écrits en C) et ceux en cours de définition ne sont pas parcourus. | P W | forth |
| `ud.` | `( ud -- )` | Affiche un double non signé suivi d'un espace. | P W | lugforth |
| `ui` | `( -- )` | Mots pour les fenêtres, chargés à la demande (la version web ; Linux et Haiku après `make -C ports/iup`) ; ensuite, le vocabulaire où ils sont. Voir `docs/fr/10_UI_fr.md`. | P W | apps |
| `web` | `( -- )` | Version web : le vocabulaire des mots propres au navigateur (l'interpréteur JS, `JSWORD:`...). | - W |  |
| `which` | `( "name" -- )` | Les vocabulaires qui ont un mot de ce nom, et comment atteindre ceux où l'on ne cherche pas. | P W | forth |
| `white` | `( -- $rrggbb )` | La couleur blanc, $ffffff : `white color`. | - W |  |
| `without` | `( "name" -- )` | Retire la couche de ce nom (lugforth, shell ou apps) de ce que `forth` trouve ; `layers-all` ou `also nom` la ramène. | P W | forth |
| `words-all` | `( -- )` | Comme `words`, pour chaque vocabulaire où `forth` cherche (l'ordre de recherche, puis les couches actives), chacun sous son nom. | P W | forth |
| `words-of` | `( "name" -- )` | Comme `words`, pour la couche ou le vocabulaire de ce nom (`words-of lugforth`), qu'on y cherche ou non ; tous les vocabulaires de ce nom. | P W | forth |
| `writhdeck` | `( "file" -- )` | L'éditeur pour écrire (un portage de WrithDeck) bâti sur `ed`, avec un navigateur de fichiers quand il est appelé seul. Voir le manuel. | P - | apps |
| `x11` | `( -- )` | Liaisons avec X11, chargées à la demande. | P - | apps |
| `yellow` | `( -- $rrggbb )` | La couleur jaune, $ffff00 : `yellow color`. | - W |  |

## Le vocabulaire `internals` (Linux)

Les rouages : la boucle de l'interpréteur, le dictionnaire, les variables du système. Prendre `internals words`, ou mettre `internals` dans l'ordre de recherche par `also internals`.

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `#f+s` | `( r -- )` |  | P |
| `#places` | `( u -- u' )` | les chiffres après la virgule, et la virgule : u' est ce qui reste | P |
| `$@` |  |  | P |
| `$copy` | `( a n -- a' n )` |  | P |
| `$place` | `( a n -- )` |  | P |
| `'argc` | `( -- a )` |  | P |
| `'argv` | `( -- a )` |  | P |
| `'boot` | `( -- a )` |  | P |
| `'boot-size` | `( -- a )` |  | P |
| `'builtins` |  |  | P |
| `'cold` | `( -- a )` | L'adresse du mot qui sera exécuté au démarrage. | P |
| `'context` | `( -- a )` |  | P |
| `'heap` | `( -- a )` |  | P |
| `'heap-size` | `( -- a )` |  | P |
| `'heap-start` | `( -- a )` |  | P |
| `'latestxt` | `( -- a )` |  | P |
| `'ls-why` |  | un portage peut dire pourquoi un dossier ne peut pas être lu (pas de disque) | P |
| `'notfound` | `( -- a )` |  | P |
| `'runner` | `( -- a )` |  | P |
| `'see-builtin` |  | un portage : ( xt -- ) dit ce qu'est une primitive | P |
| `'see-does` |  | un portage : ( xt -- f ) vrai quand il a dit ce qu'est xt | P |
| `'stack-cells` | `( -- a )` |  | P |
| `'SYS` |  |  | P |
| `'throw-handler` | `( -- a )` |  | P |
| `'throw-hook` |  |  | P |
| `'tib` | `( -- a )` |  | P |
| `'with-layers` |  |  | P |
| `(+LOOP)` |  |  | P |
| `(+to)` | `( xt -- )` |  | P |
| `(.where)` | `( -- )` |  | P |
| `(?DO)` |  |  | P |
| `(defined?)` | `( "name" -- xt\|0 )` | le xt du mot suivant, dans tous les états | P |
| `(DO)` |  |  | P |
| `(evaluate)` | `( a n -- )` | evaluate, le bloc en cours de chargement reste : voir load | P |
| `(LOOP)` |  |  | P |
| `(search)` | `( a1 n1 a2 n2 a0 n0 -- a n f )` | Aide de `search` : cherche la chaîne a2 n2 dans a1 n1, à partir de a0 n0. | P |
| `(to)` | `( xt -- )` |  | P |
| `(um*)` | `( a b lo hi ah -- lo hi )` | Aide de `um*` : une étape de la multiplication non signée de deux cellules en un double. | P |
| `)leaving` |  |  | P |
| `*emit` | `( n -- )` |  | P |
| `*key` | `( -- n )` |  | P |
| `+evaluate1` |  |  | P |
| `+TAB` |  | Constante, 32. | P |
| `--?` | `( a n -- )` |  | P |
| `-1` |  |  | P |
| `-TAB` |  | Constante, 64. | P |
| `.error` | `( n -- )` |  | P |
| `.where` | `( n -- )` | les mots en cours au moment du throw n, le dernier appelé en premier | P |
| `.why` | `( n -- )` |  | P |
| `/float` |  |  | P |
| `0` |  |  | P |
| `0BRANCH` |  | Primitive définie en C. | P |
| `1` |  |  | P |
| `10^n` | `( k -- u )` |  | P |
| `10^places` | `( -- u )` |  | P |
| `2^cell` | `( -- r )` |  | P |
| `2value-sample` |  |  | P |
| `:}?` | `( a n -- f )` |  | P |
| `<>locals` |  |  | P |
| `>digit` | `( ch -- n\|-1 )` |  | P |
| `>vocnext` | `( xt -- xt )` |  | P |
| `?arrow.` |  |  | P |
| `?echo` | `( n -- )` |  | P |
| `?ins.` | `( xt -- xt )` |  | P |
| `?room` |  |  | P |
| `?see-flags` |  |  | P |
| `?stack` |  |  | P |
| `?where` | `( -- )` |  | P |
| `@line` | `( n -- )` |  | P |
| `[SKIP]` |  |  | P |
| `[SKIP]'` |  |  | P |
| `ALITERAL` |  | Primitive définie en C. | P |
| `ARGS_MARK` |  | Constante, 128. | P |
| `arrow` |  |  | P |
| `autoexec` |  |  | P |
| `banner-hidden` |  |  | P |
| `block-data` |  |  | P |
| `block-dirty` |  |  | P |
| `boot-prompt` |  |  | P |
| `boot-set-title` |  |  | P |
| `BRANCH` |  | Primitive définie en C. | P |
| `builtin-xt?` | `( xt -- f )` | est-ce une primitive de la table du C ? | P |
| `BUILTIN_FORK` |  | Constante, 4. | P |
| `BUILTIN_MARK` |  | Constante, 8. | P |
| `c"buf` |  |  | P |
| `ca@` | `( a -- n )` |  | P |
| `CALL0` | `( fn -- n )` |  | P |
| `CALL1` | `( n fn -- n )` |  | P |
| `CALL10` | `( n n n n n n n n n n fn -- n )` |  | P |
| `CALL11` |  |  | P |
| `CALL12` |  |  | P |
| `CALL13` |  |  | P |
| `CALL14` |  |  | P |
| `CALL15` |  |  | P |
| `CALL2` | `( n n fn -- n )` |  | P |
| `CALL3` | `( n n n fn -- n )` |  | P |
| `CALL4` | `( n n n n fn -- n )` |  | P |
| `CALL5` | `( n n n n n fn -- n )` |  | P |
| `CALL6` | `( n n n n n n fn -- n )` |  | P |
| `CALL7` | `( n n n n n n n n fn -- n )` |  | P |
| `CALL8` |  |  | P |
| `CALL9` | `( n n n n n n n n n fn -- n )` |  | P |
| `CALLCODE` |  |  | P |
| `cand` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `cases` |  |  | P |
| `cat-loop` | `( fh -- )` | Aide de `cat` : copie le fichier ouvert fh sur le terminal jusqu'à sa fin. | P |
| `cb` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `cell-base` | `( a -- a )` |  | P |
| `cell-mask` |  |  | P |
| `cell-shift` | `( a -- a )` |  | P |
| `cfirst` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `cl` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `clobber` | `( a -- )` |  | P |
| `clobber-line` | `( a -- a' )` |  | P |
| `close-throw` | `( n ior -- )` | Lance la première erreur des deux (n du travail, ior de la fermeture du fichier), sinon ne fait rien. | P |
| `cn` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `code-mark` | `( -- n )` |  | P |
| `code.` | `( n -- )` |  | P |
| `colon-holding?` | `( a xt -- f )` | a est-il dans le corps de cette définition ? | P |
| `common-default-use` |  |  | P |
| `count-lines` | `( a a' -- n )` | le numéro de la ligne qui contient a', dans un texte qui commence à a | P |
| `cremit` | `( ch -- )` |  | P |
| `crtype` | `( a n -- )` |  | P |
| `ctl-abort` | `( -- )` | une erreur a laissé un mot sans nom à moitié construit | P |
| `ctl-add` | `( delta xt -- )` |  | P |
| `ctl-buf` |  | le mot sans nom est compilé ici, le dictionnaire n'est donc pas touché | P |
| `ctl-compile` | `( xt -- )` | dans le mot sans nom : le mot de structure s'exécute, et la profondeur suit | P |
| `ctl-delta` | `( xt -- delta -1 \| 0 )` | 2 commence un mot temporaire, 1 ouvre, -1 ferme | P |
| `ctl-depth` |  | les structures ouvertes et pas encore fermées | P |
| `ctl-finish` | `( -- )` |  | P |
| `ctl-heap` |  | le vrai pointeur du tas, pendant que le mot sans nom se construit dans ctl-buf | P |
| `ctl-install` | `( -- )` | Interrogé avant les autres (la pile des recognizers se lit depuis le fond) | P |
| `ctl-latest` |  | la dernière entrée du dictionnaire avant le mot sans nom | P |
| `ctl-live?` | `( -- f )` | c'est un mot temporaire qui est en train d'être compilé | P |
| `ctl-n` |  |  | P |
| `ctl-open` | `( xt -- )` | if, do... rencontrés hors d'une définition | P |
| `ctl-restore` | `( -- )` | retour au vrai dictionnaire | P |
| `ctl-size` |  | Constante, 8192. | P |
| `ctl-table` |  | des paires : xt, delta | P |
| `ctl-xt` |  | le mot sans nom en cours de compilation, 0 s'il n'y en a pas | P |
| `ctl:` | `( delta "name" -- )` |  | P |
| `cuniq` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `da` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `dbuf` | `( -- a )` | Tampon de 80 caractères où `ud>s` construit les chiffres. | P |
| `default-fprompt` |  |  | P |
| `default-prompt` |  |  | P |
| `default-remember-filename` |  |  | P |
| `definer` | `( a -- xt \| 0 )` | la définition qui contient cette adresse | P |
| `digit` | `( u -- c )` |  | P |
| `digit-at` | `( a n -- d -1 \| 0 )` |  | P |
| `digit-char` | `( n -- ch )` | Le caractère d'un chiffre de 0 à 35 : 0-9 puis A-Z. | P |
| `dirent-type!` | `( dh ent -- ent )` | Interne : sous Haiku, écrit le type d'une entrée de dossier là où `.d_type` le lit. | P |
| `dirname` | `( a n -- )` |  | P |
| `dl` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `dlit` | `( lo hi -- )` |  | P |
| `dn` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `dnum?` | `( a n -- lo hi f )` |  | P |
| `do-local` | `( n -- )` | + cellule : pas d'adresse de retour d'un mot défini par : | P |
| `do-notfound` | `( a n -- )` |  | P |
| `DOCOL` |  | Primitive définie en C. | P |
| `DOCON` |  | Primitive définie en C. | P |
| `DOCREATE` |  | Primitive définie en C. | P |
| `DODOES` |  | Primitive définie en C. | P |
| `does-like?` | `( xt xt' -- f )` |  | P |
| `DOFLIT` | `( --- )` | Met sur la pile des flottants le flottant de la cellule suivante. | P |
| `DOLIT` |  | Primitive définie en C. | P |
| `DONEXT` |  | Primitive définie en C. | P |
| `DOSET` |  | Primitive définie en C. | P |
| `DOVAR` |  | Primitive définie en C. | P |
| `dpath` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `dpos` | `( -- a )` | Variable : la position dans `dbuf` des chiffres en construction. | P |
| `dprefix` | `( ch -- base \| 0 )` |  | P |
| `dump-line` | `( a -- a )` |  | P |
| `e'` | `( n -- )` |  | P |
| `e-add` | `( buf n i -- buf n' )` | ajoute l'argument i et un blanc, après les n octets déjà là | P |
| `e-is-e?` | `( i -- f )` |  | P |
| `e-line` | `( from -- a n next )` | les arguments à partir de là jusqu'au prochain -e, une ligne de Forth | P |
| `e-run` | `( -- )` | lugforth -e mots... [-e mots...] : chaque -e commence une ligne, exécutées dans l'ordre | P |
| `ea` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `eat-till-cr` |  |  | P |
| `edit-accept` | `( -- )` | Mot différé : la saisie de ligne de l'invite. C'est `accept` par défaut, et l'éditeur de ligne une fois chargé. | P |
| `el` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `en` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `ends/` | `( a n -- f )` |  | P |
| `eol-char` |  |  | P |
| `ep` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `errno` | `( -- err )` | -- ESP32 seulement à partir de v7.0.7.2 | P |
| `error-line` |  | où le fichier en cours de lecture a échoué, voir evaluate-lines | P |
| `error-said?` | `( n -- f )` | abort ne dit rien ; abort" ?stack et notfound ont déjà parlé | P |
| `error-text` | `( n -- a n \| 0 0 )` |  | P |
| `error-told` |  | include a déjà expliqué le -38 qu'il lance | P |
| `evaluate&fill` |  |  | P |
| `evaluate-buffer` |  |  | P |
| `evaluate-lines` | `( a n fh -- )` | le texte a n, une ligne à la fois : SOURCE est la ligne en cours de lecture | P |
| `EVALUATE1` | `( -- )` | Primitive définie en C. | P |
| `explain-throw` |  |  | P |
| `f*10^` | `( n -- )` | par étapes au-delà de 10^30, où 10^n seul pourrait déborder | P |
| `f10^` | `( n -- )` | 10 à la puissance n, lu comme le texte 1En : le flottant le plus proche | P |
| `f>s-near` | `( r -- n )` | vers l'entier le plus proche | P |
| `fault-trace` |  |  | P |
| `fbuf` |  |  | P |
| `fbuf#` |  |  | P |
| `fbuf-c` | `( i -- c )` |  | P |
| `fdir` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `fexp10` | `( r -- r' n )` | r' de 1 à 10 ; la puissance de dix en une étape, et non un chiffre à la fois | P |
| `fexponent` | `( r -- n )` |  | P |
| `file-end` |  |  | P |
| `fill32` | `( a n v )` | 4 octets chacun : l!, pas ! | P |
| `first-lines` | `( a n -- )` | les premières lignes d'un texte, et leur nombre | P |
| `fl` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `fl-bit` | `( x y -- a mask )` |  | P |
| `fl-fill` | `( lx rx y -- )` | un segment de la ligne y, puis les lignes au-dessus et au-dessous | P |
| `fl-h` |  |  | P |
| `fl-left` | `( x y -- lx )` |  | P |
| `fl-mark` | `( x y -- )` |  | P |
| `fl-max` |  | Constante, 16384. | P |
| `fl-ok?` | `( x y -- f )` | pas encore rempli, et de la couleur trouvée au départ | P |
| `fl-pop` | `( -- x y )` |  | P |
| `fl-push` | `( x y -- )` |  | P |
| `fl-right` | `( x y -- rx )` |  | P |
| `fl-row` | `( lx rx y -- )` | le début de chaque segment à remplir sur la ligne y, entre lx et rx | P |
| `fl-run` | `( x y -- )` | tout le segment autour de x sur la ligne y | P |
| `fl-seen` |  |  | P |
| `fl-sp` |  |  | P |
| `fl-stack` |  |  | P |
| `fl-step` | `( x y -- )` |  | P |
| `fl-target` |  |  | P |
| `fl-w` |  |  | P |
| `float-digits` |  |  | P |
| `flood-fill` | `( x y w h -- )` | la zone de la couleur en x y, dans w h, par flood-get et flood-span | P |
| `flood-get` | `( x y -- $rrggbb )` | Différé : comment `flood-fill` lit un pixel (chaque sdl2.fs le dirige vers sa propre lecture avant `paint`). | P |
| `flood-span` | `( x y w -- )` | Différé : comment `flood-fill` remplit un segment de w pixels (`hline` dans chaque sdl2.fs). | P |
| `fmarker` | `( -- i )` | où l'exposant commence (e E d D, ou un signe après le premier caractère), sinon la longueur | P |
| `fmode` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `fname` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `fork-size` | `( voc -- n )` | les primitives en C qui sont dans ce vocabulaire | P |
| `free.` | `( nf nu -- )` |  | P |
| `fvalue-sample` |  |  | P |
| `f~a` |  |  | P |
| `f~b` |  |  | P |
| `f~c` |  |  | P |
| `grow-blocks` | `( n -- )` |  | P |
| `gui-folder` |  |  | P |
| `gui-folder!` | `( f -- )` |  | P |
| `gui-folder@` | `( -- f )` |  | P |
| `gui-open` | `( -- )` | Ouvre la fenêtre console (`--gui`) : charge son code et exécute `console`. | P |
| `gui-restore` | `( -- )` | Remet l'ordre de recherche que l'interpréteur avait avant la fenêtre console. | P |
| `gui-start` | `( -- )` | Lance la fenêtre console au démarrage pour `lugforth --gui` ; affiche un message et s'arrête quand la version n'a pas de fenêtre (lugforth-mini). | P |
| `ha` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `handler` |  |  | P |
| `heap-mark` | `( -- a )` |  | P |
| `help-for` |  | ce que help montre pour un nom : le manuel, là où il y en a un (ports/posix/help.fs) | P |
| `help-lang` | `( -- n )` | Interne : la langue choisie par `help-fr` (1) ou `help-en` (2), 0 pour celle du système. | P |
| `help-load` | `( a n -- )` | lib/help.fs met son propre mot dans help-for | P |
| `hist` |  | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist-add` | `( a n -- )` | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist-avail` | `( -- n )` | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist-i` |  | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist-max` |  | Constante, 64. | P |
| `hist-n` |  | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist-save` |  | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist-slot` | `( k -- a )` | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hist@` | `( k -- a n )` | État interne ou aide de l'historique des lignes tapées (common/lineedit.fs). À ne pas utiliser. | P |
| `hl` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `host-const` | `( a n -- a \| 0 )` | Interne : l'adresse de la valeur de ce nom dans la table en C du système (ports/posix/host.h), ou 0. | P |
| `host-haiku?` | `( -- f )` | Interne : vrai quand le programme en C a été construit pour Haiku (lu par `on-haiku?`). | P |
| `host-mac?` | `( -- f )` | Interne : vrai quand le programme en C a été construit pour macOS (lu par `on-mac?`). | P |
| `icr` |  |  | P |
| `image-head` |  |  | P |
| `image-ok?` | `( a n -- f )` | l'image a été enregistrée là où le code est maintenant | P |
| `immediate?` | `( xt -- f )` |  | P |
| `IMMEDIATE_MARK` |  | Constante, 1. | P |
| `in-voc?` | `( xt voc -- f )` | ce mot est-il dans la liste de ce vocabulaire ? | P |
| `iname=` | `( a n b m -- f )` | le même nom, capitales ou non | P |
| `include+` |  |  | P |
| `include-fid` | `( fh -- )` |  | P |
| `included-files` |  |  | P |
| `indent` |  |  | P |
| `indent+!` | `( n -- )` |  | P |
| `input-buffer` |  |  | P |
| `input-limit` |  | Constante, 200. | P |
| `int-max` | `( -- r )` |  | P |
| `internal?` | `( xt -- f )` | les mots de l'interpréteur lui-même, sans intérêt pour qui lit | P |
| `internalized` |  |  | P |
| `internals-builtins` |  |  | P |
| `interpret0` |  |  | P |
| `iz-bb` |  |  | P |
| `iz-bc` |  |  | P |
| `iz-bits` | `( n -- v )` | n bits, le premier est le plus bas | P |
| `iz-code` |  |  | P |
| `iz-codes` | `( -- )` | les symboles d'un bloc, avec les tables iz-lc et iz-dc | P |
| `iz-construct` | `( h lens n -- )` | la table h des n longueurs de code (des cellules) à lens | P |
| `iz-dbase` |  |  | P |
| `iz-dc` |  |  | P |
| `iz-decode` | `( h -- sym )` | une table : 16 comptes, puis les symboles dans l'ordre des codes | P |
| `iz-dext` |  |  | P |
| `iz-distc` |  |  | P |
| `iz-dynamic` | `( -- )` |  | P |
| `iz-fill` | `( v a b -- )` |  | P |
| `iz-first` |  |  | P |
| `iz-fixed` | `( -- )` |  | P |
| `iz-h` |  |  | P |
| `iz-hcl` |  |  | P |
| `iz-i` |  |  | P |
| `iz-idx` |  |  | P |
| `iz-in` |  |  | P |
| `iz-lbase` |  |  | P |
| `iz-lc` |  |  | P |
| `iz-len` |  |  | P |
| `iz-lenc` |  | ---- inflate (RFC 1951, d'après puff.c de Mark Adler) : un zip fait par zip(1) est compressé | P |
| `iz-lens` |  |  | P |
| `iz-lext` |  |  | P |
| `iz-ls` |  |  | P |
| `iz-n` |  |  | P |
| `iz-nc` |  |  | P |
| `iz-nd` |  |  | P |
| `iz-nl` |  |  | P |
| `iz-offs` |  |  | P |
| `iz-order` |  |  | P |
| `iz-out` |  |  | P |
| `iz-rep` | `( len rep -- )` |  | P |
| `iz-run` | `( src dst -- )` | décompresse vers dst les données deflate qui sont à src | P |
| `iz-stored` | `( -- )` |  | P |
| `iz-tables` | `( n m -- )` | les longueurs sont dans iz-lens : n pour les symboles, puis m pour les distances | P |
| `known-xt?` | `( x -- f )` | Vrai quand x est le xt d'un mot : d'un vocabulaire, ou une primitive en C. | P |
| `la` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `last-vocabulary` |  |  | P |
| `lay-apps` | `( -- wid )` |  | P |
| `lay-bare` |  | vrai quand lugforth démarre sans programme (ni fichier, ni -e) : mis par l'autoboot du portage | P |
| `lay-boot` | `( -- )` |  | P |
| `lay-boot-head` |  |  | P |
| `lay-boot0` |  |  | P |
| `lay-child?` | `( xt wid -- f )` | wid 0 : une racine | P |
| `lay-column` |  | la largeur utilisée sur une ligne de « layers » | P |
| `lay-count` |  |  | P |
| `lay-find` | `( a n -- xt \| 0 )` | le mot le plus récent nommé a n dans la liste de forth lui-même | P |
| `lay-forth` | `( -- wid )` |  | P |
| `lay-help0` |  |  | P |
| `lay-in-order?` | `( wid -- f )` |  | P |
| `lay-info0` |  |  | P |
| `lay-kid` | `( xt wid -- xt \| 0 )` | à partir de xt, le premier vocabulaire qui est un enfant de wid | P |
| `lay-layer?` | `( xt -- f )` |  | P |
| `lay-length` |  | la longueur du mot qu'on est en train de nommer | P |
| `lay-link` | `( mask -- )` | forth continue dans les couches du masque, dans cet ordre | P |
| `lay-lugforth` | `( -- wid )` |  | P |
| `lay-mask` |  | les couches d'un état qui n'est pas layers-all : 1 lugforth, 2 shell, 4 apps | P |
| `lay-more` |  | pour chaque profondeur : un autre enfant suit-il ? | P |
| `lay-move` | `( a n -- )` | chaque mot a n de forth va dans le vocabulaire courant, | P |
| `lay-name=` | `( a n b m -- f )` |  | P |
| `lay-names` | `( a n wid -- )` |  | P |
| `lay-now` | `( -- mask )` |  | P |
| `lay-others` | `( -- count total )` | les vocabulaires qui ne sont pas des couches, en arbre | P |
| `lay-parent` | `( xt -- wid \| 0 )` | le vocabulaire dans lequel sa liste continue, 0 s'il est fermé | P |
| `lay-root?` | `( wid -- f )` | pas de parent à lui : fermé, ou qui continue dans forth ou dans une couche | P |
| `lay-row` | `( xt d -- )` | une ligne de l'arbre : + \|   \|-- nom   nombre | P |
| `lay-say` | `( a m wid -- )` | nomme le mot si cette version l'a ; une ligne pleine continue dessous, sous le premier nom | P |
| `lay-set` | `( mask -- )` |  | P |
| `lay-shell` | `( -- wid )` |  | P |
| `lay-start-mask` |  | un lugforth seul : forth, shell et apps | P |
| `lay-tail` | `( wid -- a )` | le lien qui termine la liste de ce vocabulaire | P |
| `lay-token` |  |  | P |
| `lay-total` |  |  | P |
| `lay-tree` | `( wid d -- )` | les enfants de wid, chacun suivi des siens | P |
| `lay-unlink` | `( xt -- )` | retire xt de la liste de forth | P |
| `lay-upper` | `( c -- c )` |  | P |
| `lay-with` | `( i*x xt -- j*x )` |  | P |
| `lay.` | `( wid a n bit -- count )` | une ligne de layers | P |
| `layers-of` |  |  | P |
| `layers-on` |  | -1 : toutes les couches (layers-all) ; 0 : celles de lay-mask ; 1 : toutes, pour un fichier ou un chargeur | P |
| `layer{` | `( "name..." "}layer" -- )` | un nom absent de cette version est sauté | P |
| `lc` | `( ch -- ch' )` |  | P |
| `le-accept` | `( a n -- n )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-back` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-bs` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-c0` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-cand` | `( a n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-clear-end` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-clear-eol` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-clear-screen` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-cmp` | `( p q -- -1\|0\|1 )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-collect` | `( -- )` | envoie chaque candidat à sink | P |
| `le-cols` | `( from to -- n )` | les lettres, donc les colonnes, entre deux positions de la ligne | P |
| `le-common` | `( a n -- c )` | la longueur en commun avec cand | P |
| `le-complete` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-complete1` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-cont?` | `( p -- f )` | l'octet à p continue une lettre de plusieurs octets (UTF-8) | P |
| `le-cr` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-del` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-down` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-dpath` | `( a n -- )` | le dossier tapé, ~ développé, "." quand il est vide | P |
| `le-each` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-emit` | `( c -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-end` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-entry` | `( ent -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-esc[` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-escape` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-filectx?` | `( a n -- f )` | un mot qui prend un nom de fichier | P |
| `le-files` | `( dir-a dir-n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-final` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-fix` | `( cols -- )` | un texte qui finit au bout d'une ligne d'écran : le curseur va à la suivante | P |
| `le-fold` | `( c -- c' )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-force` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-forward` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-getenv` |  | Fonction C `getenv`, 1 argument. | P |
| `le-goto` | `( p -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-hidden?` | `( a n -- f )` | un fichier caché, écarté sauf si le nom tapé commence par un point | P |
| `le-home` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-ieq` | `( a b n -- f )` | le même texte, capitales ou non | P |
| `le-ins` | `( xt -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-insert` | `( c -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-insert-str` | `( a n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-is?` | `( a n b m -- f )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-key` | `( c -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-kill-bol` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-kill-eol` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-lc` | `( c -- c' )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-left` | `( n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-line` | `( -- a n )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-list` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-match?` | `( a n -- f )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-move` | `( from to -- )` | le curseur, d'une colonne de la ligne à une autre | P |
| `le-n.` | `( n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-name` | `( a n -- )` | un nom du dossier, fdir dit s'il est lui-même un dossier | P |
| `le-next` | `( -- p )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-pathy?` | `( -- f )` | ressemble à un chemin : commence par . ou ~, ou contient un / | P |
| `le-place` |  | Lignes plus longues que l'écran : une console qui connaît sa largeur et l'endroit où commence la ligne met dans le-place le xt de ( -- cols col ) ; le curseur monte et descend alors d'une ligne d'écran à l'autre. | P |
| `le-pool` | `( a n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-prev` | `( -- p )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-prevword` | `( -- a n )` | le mot d'avant | P |
| `le-print` | `( a n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-quoter?` | `( a n -- f )` | s" z" r\| r~ | P |
| `le-reading` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-redraw` | `( oldcols -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-right` | `( n -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-rows` | `( n c -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-set` | `( a n -- )` | remplace toute la ligne | P |
| `le-sort` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-space` |  | un espace après un mot complété ; s'il y en a déjà un, passe par-dessus | P |
| `le-split` | `( -- dir-a dir-n )` | le mot est dossier/nom : pa pl reçoivent le nom | P |
| `le-start` | `( -- )` | à l'invite : la largeur de l'écran, la colonne de la ligne | P |
| `le-tty?` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-type` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-uc` | `( c -- C )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-up` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-upper?` | `( a n -- f )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-vins` | `( voc -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-virtual` | `( dh -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-virtual?` | `( dh -- f )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-wid` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-word-cb` | `( xt -- )` | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `le-wstart` | `( -- n )` | le début du mot avant le curseur | P |
| `leaving` |  |  | P |
| `leaving(` |  |  | P |
| `leaving,` |  |  | P |
| `lf` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `lib+` | `( a n -- )` | ajoute au chemin en construction, toujours terminé par zéro | P |
| `lib-abs` |  |  | P |
| `lib-at?` | `( a n b m -- f )` | le nom dans le dossier a n suivi de b m : s'ouvre-t-il ? | P |
| `lib-buf` |  |  | P |
| `lib-buf#` |  |  | P |
| `lib-chmod` |  | Fonction C `chmod`, 2 arguments. | P |
| `lib-current` |  |  | P |
| `lib-dot?` | `( a n -- f )` |  | P |
| `lib-env` | `( z -- a n )` | une variable d'environnement, 0 0 quand elle n'est pas définie | P |
| `lib-exe` |  | le nom entier de lugforth : a n | P |
| `lib-exe-dir` | `( -- a n )` | le dossier du lugforth en cours, avec son dernier /, ou 0 0 | P |
| `lib-find` | `( -- f )` | le nom dans chaque dossier, dans l'ordre ci-dessus, jusqu'à ce qu'un s'ouvre | P |
| `lib-found` | `( -- a n )` | le fichier que lib-find a ouvert, en chemin absolu : un chemin relatif serait lu depuis le dossier du fichier qui inclut | P |
| `lib-getenv` |  | Fonction C `getenv`, 1 argument. | P |
| `lib-load` | `( -- )` |  | P |
| `lib-missing` | `( -- )` |  | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | le nom de fichier d'une bibliothèque partagée sur ce système | P |
| `lib-on-path` | `( a n -- a2 n2 )` | le dossier de PATH qui contient la commande a n, ou 0 0 | P |
| `lib-order` |  |  | P |
| `lib-pkg-root` | `( -- a n )` | $LUGFORTH_PKG, sinon le dossier de données de l'utilisateur ; 0 caractère s'il n'y a pas de HOME | P |
| `lib-pkg?` | `( -- f )` | lib-wanted est NOM.fs, et le paquet NOM est là : son chemin est dans lib-buf | P |
| `lib-realpath` |  | Fonction C `realpath`, 2 arguments. | P |
| `lib-root` |  | ---- les paquets de l'utilisateur (lib/pkg.fs) : packages/NOM/NOM.fs dans lib-pkg-root | P |
| `lib-seen` |  | les noms déjà exécutés depuis un zip (un fichier passe par required) | P |
| `lib-seen#` |  |  | P |
| `lib-seen+` | `( -- )` |  | P |
| `lib-seen?` | `( -- f )` |  | P |
| `lib-self` |  |  | P |
| `lib-system` |  | Fonction C `system`, 1 argument. | P |
| `lib-wanted` |  |  | P |
| `lib-zip` | `( -- a n )` | lib-wanted dans le zip collé à lugforth, sinon dans lugforth-lib.zip | P |
| `line-end` | `( a -- a' )` | après le dernier caractère qui n'est pas un blanc | P |
| `line-pos` |  |  | P |
| `line-width` |  |  | P |
| `loader-text?` | `( a -- f )` | Un chargeur garde son source en chaîne et le donne à evaluate : a l'adresse, n la longueur, puis evaluate ou ['] evaluate. a désigne le premier littéral. | P |
| `LOCAL!` |  |  | P |
| `LOCAL+!` |  |  | P |
| `local-op` |  |  | P |
| `LOCAL@` |  |  | P |
| `locals-area` |  |  | P |
| `locals-capacity` |  | Constante, 1280. | P |
| `locals-gap` |  |  | P |
| `locals-here` |  |  | P |
| `LONG-SIZE` |  |  | P |
| `lowc` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `lp` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `lp-a` |  |  | P |
| `lp-cut` | `( -- k )` | la longueur du premier dossier de ce qui reste de PATH | P |
| `lp-n` |  |  | P |
| `lp-p` |  |  | P |
| `lp-p#` |  |  | P |
| `lq` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `ls-loop` | `( dh -- )` | Aide de `ls` : affiche les entrées du dossier ouvert dh. | P |
| `lug-del` | `( e en c cn -- f )` | retire l'entrée du conteneur : vrai quand elle y était | P |
| `lug-get` | `( c cn e en -- a n f )` | les octets de l'entrée dans un tampon à part (un octet de plus après eux), vrai quand elle est là | P |
| `lug-included` | `( a n -- )` | un conteneur de projet : son main.fs s'exécute, les autres fichiers sont name.lug/x.fs | P |
| `lug-list` | `( c cn d dn -- a n f )` |  | P |
| `lug-main` |  |  | P |
| `lug-put` | `( d dn  e en  c cn -- )` | le texte d dn devient l'entrée e en du conteneur c cn | P |
| `lug?` | `( a n -- f )` | le nom finit par .lug ou .zip | P |
| `lup` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `m-neg` |  |  | P |
| `m-rem` |  |  | P |
| `m-t0` |  |  | P |
| `m-t1` |  |  | P |
| `m-t2` |  |  | P |
| `mark-bare` | `( f -- )` | un démarrage sans couches | P |
| `mem=` | `( a a n -- f )` |  | P |
| `name=` | `( a1 n1 a2 n2 -- f )` | les noms d'une substitution : les capitales ne comptent pas, comme pour les mots | P |
| `nest-depth` |  |  | P |
| `node-at` |  |  | P |
| `node-name` | `( node -- a n )` |  | P |
| `node-text` | `( node -- a n )` |  | P |
| `NONAMED` |  | Constante, 16. | P |
| `nonvoc?` | `( xt -- f )` |  | P |
| `NOP` |  | Primitive définie en C. | P |
| `note-throw` | `( n -- )` |  | P |
| `notfound` | `( a n n -- )` |  | P |
| `nr-ret` |  |  | P |
| `onlines` | `( xt -- xt )` |  | P |
| `opcode-as` | `( "op" "name" -- )` | Un portage qui a les opcodes du niveau 2 a DO ?DO LOOP +LOOP en C : opcode-as (DO) DO donne au DO de Forth le champ de code de l'opcode, comme BEGIN et IF sont faits plus haut ; il reste ainsi le seul mot que marquent see et utils.fs. Sans eux, sur le web, les versions en Forth s'exécutent. | P |
| `opcode-of` | `( xt -- xt' \| 0 )` | La primitive en C dont un mot du dictionnaire a le champ de code, fait par opcode-as comme DO à partir de (DO), ou par create comme BEGIN à partir de NOP : 0 s'il n'y en a pas. | P |
| `opcode-source` |  |  | P |
| `open-blocks` | `( a n -- )` | Ouvre un fichier comme fichier de blocs | P |
| `own-arg-insert` |  |  | P |
| `own-arg-remove` |  |  | P |
| `own-arg?` | `( i a n -- f )` |  | P |
| `own-at` | `( -- i )` |  | P |
| `own-base` | `( -- a n )` |  | P |
| `own-dir#` |  |  | P |
| `own-exe` | `( a n -- a n2 )` | sans son .exe | P |
| `own-load?` | `( i -- f )` | le conteneur entre à l'argument i | P |
| `own-lower` | `( c -- c )` |  | P |
| `own-lug` |  |  | P |
| `own-lug#` |  |  | P |
| `own-lug-check` | `( -- )` |  | P |
| `own-path!` | `( -- f )` | own-lug reçoit le dossier et le nom du binaire, avec .lug | P |
| `own-plain?` | `( -- f )` |  | P |
| `own-same?` |  |  | P |
| `pa` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `park-code` | `( -- a )` |  | P |
| `park-forth` | `( -- a )` |  | P |
| `park-heap` | `( -- a )` |  | P |
| `parse-quote` | `( -- a n )` |  | P |
| `path-join` | `( a a# b b# -- a n )` |  | P |
| `pg-active?` | `( -- f )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-emit` | `( c -- )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-enabled` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-esc[` | `( -- )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-f` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-height` | `( -- rows )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-install` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-k` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-key` | `( -- c )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-key?` | `( -- f )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-limit` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-lines` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-old-key` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-old-key?` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-old-prompt` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-old-type` |  | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-pause` | `( -- )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-prompt` | `( -- )` | la hauteur de l'écran, demandée une fois par invite | P |
| `pg-raw` | `( a n -- )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-scan` | `( a n -- k f )` | k caractères jusqu'à la première nouvelle ligne comprise, f : trouvée | P |
| `pg-type` | `( a n -- )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pg-wait` | `( -- c )` | Aide interne du pagineur (common/pager.fs), qui arrête la sortie d'une ligne tapée à chaque écran plein. À ne pas appeler. | P |
| `pl` | `( a n -- )` | Affiche le texte a n sur la ligne suivante du plan dans writhdeck. | P |
| `places` | `( -- n )` |  | P |
| `places-max` |  |  | P |
| `pm-start` |  |  | P |
| `pool` |  | État interne ou aide de la liste des mots candidats que garde la complétion par Tab (common/lineedit.fs). | P |
| `pool-cnt` |  | État interne ou aide de la liste des mots candidats que garde la complétion par Tab (common/lineedit.fs). | P |
| `pool-max` |  | État interne ou aide de la liste des mots candidats que garde la complétion par Tab (common/lineedit.fs). | P |
| `pool-ptr` |  | État interne ou aide de la liste des mots candidats que garde la complétion par Tab (common/lineedit.fs). | P |
| `pool-size` |  | Constante, 8192. | P |
| `pool-used` |  | État interne ou aide de la liste des mots candidats que garde la complétion par Tab (common/lineedit.fs). | P |
| `pool@` | `( p -- a n )` | État interne ou aide de la liste des mots candidats que garde la complétion par Tab (common/lineedit.fs). | P |
| `postponed?` | `( a -- f )` | Ce que postpone compile pour un mot qui n'est pas immédiat : le xt comme littéral, puis , | P |
| `prog-lug!` | `( a n -- )` | le conteneur d'où vient le programme, x.lug ou x.lug/prog.fs, gardé en chemin entier : les bibliothèques sont aussi cherchées dans son lib/ (ports/posix/lib_path.fs, ports/windows/windows_sdl2.fs) | P |
| `r-copy` | `( -- a )` | Variable : mise à la fin du démarrage ; dès lors `r"`, `r\|` et `r~` copient leur texte comme le fait `s"`. | P |
| `r-lit` | `( a n -- a n \| )` |  | P |
| `raw-included` | `( a n -- )` |  | P |
| `raw-ok` |  |  | P |
| `raw.s` |  |  | P |
| `rawf.s` |  |  | P |
| `rec-ctl` | `( a n -- xt rectype \| rectype-none )` |  | P |
| `RECTYPE-CTL` |  |  | P |
| `refill-file` | `( -- f )` | la ligne suivante du fichier est l'entrée : faux à la fin du fichier | P |
| `refill-keys` |  |  | P |
| `remember-filename` | `( -- a n )` | Mot différé qui donne le nom de fichier par défaut des instantanés, propre à la plateforme. | P |
| `rep-digits` | `( k -- N )` | r arrondi à k chiffres, en entier ; rep-e mis comme il faut | P |
| `rep-e` |  |  | P |
| `rep-text` | `( a u a' n' -- )` |  | P |
| `restore-name` | `( a n -- )` | Reprend un instantané dans un fichier. | P |
| `rethrow` | `( n -- )` | transmet ce que catch a donné : les mots notés par le premier throw restent | P |
| `return-word` | `( x -- xt \| 0 )` | le mot où x retourne ; la pile de retour contient aussi des compteurs de boucle | P |
| `rounds-to-10?` | `( r -- f )` |  | P |
| `run-lines` |  |  | P |
| `S>FLOAT?` |  |  | P |
| `S>NUMBER?` | `( a n -- n f \| 0 )` |  | P |
| `s\buf` |  |  | P |
| `s\c` | `( ch -- )` |  | P |
| `s\esc` | `( ch -- )` |  | P |
| `s\hex` | `( -- n )` |  | P |
| `s\len` |  |  | P |
| `s\next` | `( -- ch \| -1 )` |  | P |
| `s\parse` | `( "ccc<quote>" -- a n )` |  | P |
| `save-name` | `( a n -- )` | Enregistre dans un fichier un instantané du vocabulaire courant. | P |
| `saved-order` |  |  | P |
| `saving-base` |  |  | P |
| `say-builtin` | `( xt -- )` |  | P |
| `scope` |  |  | P |
| `scope-clear` |  |  | P |
| `scope-create` | `( a n -- )` |  | P |
| `scope-depth` |  |  | P |
| `scope-exit` |  |  | P |
| `script-included` | `( a n -- )` | Exécute le fichier donné sur la ligne de commande : `included`, ou `tic80-included` pour une cartouche de TIC-80. | P |
| `see-all` |  |  | P |
| `see-cfunction` | `( xt -- f )` | Les données d'un tel mot : l'adresse de la fonction, puis call0 à call15. | P |
| `see-code` | `( a end -- )` |  | P |
| `see-does` | `( xt -- )` |  | P |
| `see-loop` |  |  | P |
| `see-one` | `( xt -- xt+1 )` |  | P |
| `see-primitive` | `( xt -- )` |  | P |
| `see-vocabulary` | `( voc )` |  | P |
| `see-xt` | `( xt -- )` |  | P |
| `see.` | `( xt -- )` |  | P |
| `setup-saving-base` |  |  | P |
| `sh-a` |  | Vrai quand un mot de la liste, de head jusqu'à stop, est nommé a n : un mot plus récent le cache. | P |
| `sh-n` |  |  | P |
| `shadowed?` | `( a n stop head -- f )` |  | P |
| `sink` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `size-all` |  |  | P |
| `size-vocabulary` | `( voc )` |  | P |
| `sj` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `sk` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `skip-:}` | `( "... :}" -- )` |  | P |
| `SMUDGE` |  | Constante, 2. | P |
| `sofunc-code` |  |  | P |
| `sourcedirname` | `( -- a n )` |  | P |
| `sourcefilename` | `( -- a n )` |  | P |
| `sourcefilename!` | `( a n -- )` |  | P |
| `sourcefilename#` |  |  | P |
| `sourcefilename&` |  |  | P |
| `sp-limit` |  |  | P |
| `src-fid` |  |  | P |
| `src-ref` | `( -- a )` | Variable : mise quand une chaîne littérale désigne le texte en cours de lecture (voir `include-file`). | P |
| `starts../` | `( a n -- f )` |  | P |
| `starts./` | `( a n -- f )` |  | P |
| `sub-c` | `( ch -- )` |  | P |
| `sub-cap` |  |  | P |
| `sub-count` |  |  | P |
| `sub-dst` |  |  | P |
| `sub-len` |  |  | P |
| `sub-over` |  |  | P |
| `sub-pct` | `( a n -- a' n' )` | a est sur un % | P |
| `sub-s` | `( a n -- )` |  | P |
| `subst-find` | `( a n -- node \| 0 )` |  | P |
| `subst-run` | `( a1 n1 a2 n2 -- a2 n3 n4 )` |  | P |
| `substitutions` |  |  | P |
| `text-lines` |  | Constante, 12. | P |
| `thrown` | `( -- a )` | Variable : la dernière valeur donnée à `throw`, gardée pour l'invite. | P |
| `tib-setup` |  |  | P |
| `trace,` | `( x -- )` |  | P |
| `trace-max` |  | TRACE_MAX de faults.h | P |
| `u>f` | `( u -- r )` |  | P |
| `ud/base` | `( lo hi -- rem lo hi )` | divise par la base courante | P |
| `ud>s` | `( lo hi -- a n )` | Convertit un double non signé en chaîne dans la base courante, dans un tampon de 80 caractères. | P |
| `up-char` | `( c -- c )` |  | P |
| `upc` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `use?!` |  |  | P |
| `value-bind` | `( xt-val xt )` |  | P |
| `vfs-abs` | `( a n -- a2 n2 )` |  | P |
| `vfs-abs-cwd` | `( a n -- a2 n2 )` | un chemin relatif quand le dossier courant est dans un conteneur : rendu entier | P |
| `vfs-absolute?` | `( a n -- f )` |  | P |
| `vfs-backslash` |  | \ sépare aussi, et C: commence un chemin absolu ) | P |
| `vfs-bb` |  |  | P |
| `vfs-blk` |  |  | P |
| `vfs-bs-a` |  |  | P |
| `vfs-bs-b` |  |  | P |
| `vfs-bs-flip` |  |  | P |
| `vfs-bs-turn` | `( a n -- )` |  | P |
| `vfs-buf` | `( r -- a )` |  | P |
| `vfs-cap` | `( r -- a )` |  | P |
| `vfs-cd` | `( a n -- )` |  | P |
| `vfs-close` | `( r -- ior )` |  | P |
| `vfs-close-dir` | `( dh -- ior )` |  | P |
| `vfs-close-file` | `( fh -- ior )` |  | P |
| `vfs-closedir` | `( dh -- n )` |  | P |
| `vfs-closedir-virtual` | `( r -- )` |  | P |
| `vfs-cn` | `( r -- a )` |  | P |
| `vfs-comp-end` | `( -- j )` |  | P |
| `vfs-component` | `( a n -- )` |  | P |
| `vfs-copy-fids` | `( from to -- ior )` |  | P |
| `vfs-create` | `( c cn e en -- fh ior )` |  | P |
| `vfs-create-file` | `( a n fam -- fh ior )` |  | P |
| `vfs-cwd` |  | le dossier courant à l'intérieur d'un conteneur (cd name.lug) : un chemin relatif est alors rendu entier avant de servir | P |
| `vfs-cwd#` |  |  | P |
| `vfs-data` |  | Dossiers d'un conteneur où un fichier seulement lu est cherché quand le disque n'en a pas de ce nom relatif : le main.fs qu'écrit lug-turnkey les nomme (deux au plus), pour que les données d'un programme emballé avec lui soient trouvées. Aucun, le cas habituel : rien n'est cherché. Les écritures vont sur le disque comme avant. | P |
| `vfs-data#` |  |  | P |
| `vfs-data-at` | `( i -- a )` |  | P |
| `vfs-data-in` |  |  | P |
| `vfs-data-n` |  |  | P |
| `vfs-data-set` |  |  | P |
| `vfs-del` |  |  | P |
| `vfs-delete-file` | `( a n -- ior )` |  | P |
| `vfs-dir-slash` |  |  | P |
| `vfs-dir?` | `( dh -- f )` |  | P |
| `vfs-dirs` |  | les dossiers : open-dir sur name.lug ou name.lug/dossier énumère les entrées un niveau plus bas (et . et ..) ; cellules d'un descripteur de dossier : 0 le suivant, 1 les noms (un par ligne), 2 leur taille, 3 la place du prochain, 4 le dernier était un dossier | P |
| `vfs-dn` |  |  | P |
| `vfs-drive?` | `( a n -- f )` | C: seul, sous Windows | P |
| `vfs-en` | `( r -- a )` |  | P |
| `vfs-ext?` | `( a -- f )` | les quatre caractères à a sont .lug ou .zip, capitales ou non | P |
| `vfs-f` |  |  | P |
| `vfs-file-position` | `( fh -- ud ior )` |  | P |
| `vfs-file-size` | `( fh -- ud ior )` |  | P |
| `vfs-fill` | `( r -- )` |  | P |
| `vfs-flags` | `( r -- a )` |  | P |
| `vfs-flip` |  |  | P |
| `vfs-flush` | `( r -- ior )` |  | P |
| `vfs-flush-file` | `( fh -- ior )` |  | P |
| `vfs-get` |  |  | P |
| `vfs-grow` | `( want r -- )` | le tampon prend want octets | P |
| `vfs-has\` | `( a n -- f )` |  | P |
| `vfs-head` |  | un fichier ouvert : un enregistrement, qui est son descripteur ; cellules : 0 le suivant, 1 le tampon, 2 la taille, 3 la capacité, 4 la position, 5 les drapeaux (1 peut écrire, 2 changé), 6 les noms, 7 la longueur du nom du conteneur, 8 celle du nom de l'entrée | P |
| `vfs-here` | `( -- a n )` | le dossier courant du système | P |
| `vfs-i` |  |  | P |
| `vfs-in?` | `( a n -- f )` |  | P |
| `vfs-j` |  |  | P |
| `vfs-jn` |  |  | P |
| `vfs-join` | `( a n b bn -- a2 n2 )` | le chemin a n sous le dossier b bn, entier et normalisé | P |
| `vfs-keep` | `( a n -- a2 n2 )` | une copie que deux appels de suite n'écrasent pas | P |
| `vfs-last-dir?` | `( dh -- f )` | le dernier nom donné par read-dir est un dossier | P |
| `vfs-list` |  |  | P |
| `vfs-lug?` | `( a n -- f )` |  | P |
| `vfs-mkdir` | `( a n -- )` |  | P |
| `vfs-names` | `( r -- a )` |  | P |
| `vfs-new` | `( buf size cap flags c cn e en -- r )` |  | P |
| `vfs-newdir` | `( a n -- dh )` | les noms a n | P |
| `vfs-no-del` | `( e en c cn -- f )` |  | P |
| `vfs-no-get` | `( c cn e en -- a n f )` |  | P |
| `vfs-no-list` | `( c cn d dn -- a n f )` |  | P |
| `vfs-no-private` | `( a n -- )` |  | P |
| `vfs-no-put` | `( d dn e en c cn -- )` |  | P |
| `vfs-normalize` | `( a n -- a2 n2 )` | un chemin absolu sans . ni .. ni barres doublées, dans vfs-out | P |
| `vfs-old` |  |  | P |
| `vfs-open` | `( c cn e en fam -- fh ior )` |  | P |
| `vfs-open-dir` | `( a n -- dh ior )` |  | P |
| `vfs-open-file` | `( a n fam -- fh ior )` | les fichiers du système, pris avant d'être redéfinis plus bas (le code qui vient ensuite se lie aux nouveaux) | P |
| `vfs-opendir` | `( c cn d dn -- dh ior )` |  | P |
| `vfs-out` |  |  | P |
| `vfs-out#` |  |  | P |
| `vfs-path?` | `( a n -- f )` |  | P |
| `vfs-pop` | `( -- )` | le dernier composant de vfs-out s'en va, avec sa barre ; un lecteur reste | P |
| `vfs-pos` | `( r -- a )` |  | P |
| `vfs-private` |  |  | P |
| `vfs-prog` |  |  | P |
| `vfs-prog#` |  |  | P |
| `vfs-prog$` | `( -- a n )` |  | P |
| `vfs-push` | `( a n -- )` | un composant, après une barre, à la fin de vfs-out | P |
| `vfs-put` |  |  | P |
| `vfs-put-rec` | `( r -- )` |  | P |
| `vfs-pwd` | `( -- )` |  | P |
| `vfs-read` | `( a n r -- n ior )` |  | P |
| `vfs-read-dir` | `( dh -- a n )` |  | P |
| `vfs-read-file` | `( a n fh -- n ior )` |  | P |
| `vfs-readdir` | `( dh -- ent )` |  | P |
| `vfs-readdir-virtual` | `( r -- a n )` |  | P |
| `vfs-rec` | `( fh -- r\|0 )` |  | P |
| `vfs-rename` | `( a n b m -- ior )` | copie, puis supprime l'ancien : les deux chemins peuvent être à des endroits différents ; fait après les nouveaux mots, qu'il appelle | P |
| `vfs-rename-file` | `( a n b m -- ior )` |  | P |
| `vfs-reposition-file` | `( ud fh -- ior )` |  | P |
| `vfs-resize-file` | `( ud fh -- ior )` |  | P |
| `vfs-room` | `( n r -- )` |  | P |
| `vfs-sep?` | `( c -- f )` |  | P |
| `vfs-set-size` | `( n r -- )` |  | P |
| `vfs-size` | `( r -- a )` |  | P |
| `vfs-sl` |  |  | P |
| `vfs-slash` | `( a n -- a2 n2 )` | l'entrée d'un dossier dans un zip finit par une barre | P |
| `vfs-slashes` | `( a n -- a2 n2 )` | Windows : les entrées d'un zip sont nommées avec /. Une copie, seulement s'il le faut | P |
| `vfs-split` | `( a n -- c cn e en true \| false )` | le conteneur et l'entrée d'un chemin, comme name.lug/entrée | P |
| `vfs-src` |  |  | P |
| `vfs-sys-chdir` | `( a n -- )` |  | P |
| `vfs-sys-mkdir` | `( a n -- )` |  | P |
| `vfs-t` |  |  | P |
| `vfs-tmp-a` |  |  | P |
| `vfs-tmp-b` |  |  | P |
| `vfs-try-data` | `( a n fam -- fh ior )` |  | P |
| `vfs-try-in` | `( a n fam i -- fh ior )` |  | P |
| `vfs-unlink` | `( r -- )` |  | P |
| `vfs-unlink-dir` | `( r -- )` |  | P |
| `vfs-write` | `( a n r -- ior )` |  | P |
| `vfs-write-file` | `( a n fh -- ior )` |  | P |
| `vfs?` | `( fh -- f )` |  | P |
| `vins.` | `( fork -- )` | les primitives de la branche, sauf celles qu'un mot de la liste cache | P |
| `voc-size` | `( xt -- n )` | les mots de ce vocabulaire, sans ceux du vocabulaire auquel il est chaîné | P |
| `voc-stack-end` | `( -- a )` |  | P |
| `voc.` | `( voc -- )` |  | P |
| `voc?` | `( xt -- f )` |  | P |
| `voclist` |  |  | P |
| `voclist-from` | `( voc -- )` |  | P |
| `vocs.` | `( voc -- )` |  | P |
| `wa-add` | `( wid -- )` | une fois, la première place l'emporte | P |
| `wa-collect` | `( -- )` |  | P |
| `wa-list` | `( wid -- )` |  | P |
| `wa-n` |  |  | P |
| `wa-vocs` |  | words-all : les vocabulaires où forth cherche, l'ordre de recherche d'abord, puis les couches actives | P |
| `wascr` |  |  | P |
| `wbuf` | `( -- a )` | Tampon de 256 caractères utilisé par `compare` et `search`. | P |
| `wh-bit` | `( wid -- bit \| 0 )` |  | P |
| `wh-in?` | `( a n wid -- f )` | le vocabulaire a ce nom | P |
| `wh-prim?` | `( a n v -- f )` | une primitive en C du vocabulaire numéro v | P |
| `wh-say` | `( wid -- )` |  | P |
| `which-of` | `( a n count -- count )` |  | P |
| `wlen` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `words-fork` |  |  | P |
| `words-head` |  |  | P |
| `wsv` |  | Aide interne de l'éditeur de ligne (common/lineedit.fs) : l'historique, les déplacements du curseur et la complétion par Tab de la ligne tapée à l'invite. À ne pas appeler. | P |
| `xt-find&` | `( xt -- xt& )` |  | P |
| `xt-hide` | `( xt -- )` |  | P |
| `xt-transfer` | `( xt -- )` |  | P |
| `YIELD` |  | Primitive définie en C. | P |
| `zl-add` |  |  | P |
| `zl-buf` |  |  | P |
| `zl-c` |  |  | P |
| `zl-child` | `( ra rl -- )` | la première partie de ce qui suit le nom du dossier | P |
| `zl-eol` | `( a -- n )` |  | P |
| `zl-found` |  |  | P |
| `zl-hash` | `( a n -- h )` |  | P |
| `zl-line?` | `( a n o -- f )` | la ligne à o du tampon est le nom a n | P |
| `zl-mask` |  |  | P |
| `zl-n` |  |  | P |
| `zl-nm` |  |  | P |
| `zl-p` |  |  | P |
| `zl-pbuf` |  |  | P |
| `zl-pre` |  | les noms d'un dossier : un niveau plus bas, chacun une fois, un par ligne ; . et .. en premier | P |
| `zl-rec` | `( rec -- )` |  | P |
| `zl-tab` |  | pour chaque nom, sa place dans le tampon + 1 | P |
| `zl-table` | `( names -- )` | de la place pour deux fois plus | P |
| `zp-base` |  |  | P |
| `zp-cd` |  |  | P |
| `zp-cd#` |  |  | P |
| `zp-clen` |  |  | P |
| `zp-close` | `( -- )` |  | P |
| `zp-data` | `( -- a n )` | le texte de l'entrée (tel quel ou compressé), 0 0 pour une autre méthode | P |
| `zp-ent` |  |  | P |
| `zp-eocd` | `( -- i )` | où se trouve l'enregistrement de fin dans zp-tail, -1 s'il n'y en a pas | P |
| `zp-exact` |  | vrai : l'entrée doit se nommer exactement lib-wanted (un conteneur de projet), aucun dossier permis devant | P |
| `zp-fid` |  | ---- un zip : collé à lugforth (lugforth-full), ou lugforth-lib.zip à côté | P |
| `zp-find` | `( -- f )` | l'entrée nommée lib-wanted : zp-ent la garde | P |
| `zp-get` | `( a n -- a2 n2 )` | l'entrée lib-wanted du fichier zip a n, 0 0 quand elle n'y est pas | P |
| `zp-k` |  |  | P |
| `zp-len` |  |  | P |
| `zp-lh` |  |  | P |
| `zp-load` | `( -- f )` | lit le répertoire central du fichier ouvert ; vrai quand c'est un zip | P |
| `zp-meth` |  |  | P |
| `zp-name?` | `( e -- f )` | l'entrée est lib-wanted, avec ou sans dossier devant (lib/x.fs) | P |
| `zp-off` |  |  | P |
| `zp-open` | `( a n -- f )` |  | P |
| `zp-read` | `( a n -- )` |  | P |
| `zp-same?` | `( e -- f )` | l'entrée se nomme exactement lib-wanted | P |
| `zp-seek` | `( n -- )` |  | P |
| `zp-size` |  |  | P |
| `zp-tail` |  |  | P |
| `zp-u16` | `( a -- n )` |  | P |
| `zp-u32` | `( a -- n )` |  | P |
| `zplace` | `( a n -- )` |  | P |
| `zw-bak` |  | L'archive est réécrite sur place (ses permissions et ses liens restent). Ses anciens octets sont d'abord gardés à côté, dans name.saving, supprimé une fois le nouveau fichier écrit. La copie se fait sous le nom name.saving~ et elle est renommée quand elle est complète : un name.saving est donc toujours l'archive entière. S'il y en a déjà un, c'est ce qu'a laissé une écriture interrompue : il n'est jamais écrasé. | P |
| `zw-bak#` |  |  | P |
| `zw-bak$` | `( -- a n )` |  | P |
| `zw-buf` |  |  | P |
| `zw-c` |  |  | P |
| `zw-cdn` |  |  | P |
| `zw-chunk` |  |  | P |
| `zw-clean` | `( -- )` |  | P |
| `zw-compact` | `( -- )` | le nouveau fichier commence par ce qui était avant le zip, puis les entrées gardées l'une après l'autre : aucun espace mort | P |
| `zw-copy` | `( -- )` |  | P |
| `zw-copy-cd` | `( -- )` | les enregistrements de l'ancien répertoire, sauf celui du nouveau nom | P |
| `zw-copy-entry` | `( rec -- )` | l'en-tête local, le nom et les données d'une entrée gardée, vers le nouveau fichier ; sa place dans le répertoire suit | P |
| `zw-crc` |  |  | P |
| `zw-crc32` | `( a n -- crc )` | le CRC-32 d'un zip, bit par bit | P |
| `zw-d` |  | lug-put écrit un fichier dans un conteneur : la nouvelle entrée va là où était le répertoire central (telle quelle, non compressée), le répertoire est réécrit après elle, l'ancienne entrée de ce nom (s'il y en a une) disparaît seulement du répertoire, ses octets restent comme espace mort. Un conteneur qui n'existe pas est créé. | P |
| `zw-del` |  | vrai : pas de nouvelle entrée, le répertoire est seulement réécrit sans une | P |
| `zw-e` |  |  | P |
| `zw-empty` | `( a n -- )` | un zip sans entrée | P |
| `zw-eocd` |  |  | P |
| `zw-h` |  |  | P |
| `zw-img` |  |  | P |
| `zw-ip` |  |  | P |
| `zw-keep` | `( -- )` |  | P |
| `zw-local` | `( -- )` | l'en-tête local, le nom et les données, dans zw-out | P |
| `zw-n` |  |  | P |
| `zw-old` |  |  | P |
| `zw-out` |  |  | P |
| `zw-outn` | `( -- n )` |  | P |
| `zw-over` | `( -- )` |  | P |
| `zw-part$` | `( -- a n )` |  | P |
| `zw-plain?` | `( rec -- f )` | ni chiffré, ni zip64 : ce qu'un nouveau répertoire peut garder | P |
| `zw-pos` |  |  | P |
| `zw-pour` | `( in out -- )` | tout in, lu sur le disque : les octets en mémoire ont été modifiés | P |
| `zw-r` |  |  | P |
| `zw-rec-len` | `( rec -- n )` |  | P |
| `zw-record` | `( -- )` | l'enregistrement de la nouvelle entrée dans le répertoire, après les anciens | P |
| `zw-slurp` | `( -- )` | tout l'ancien fichier, en mémoire | P |
| `zw-t` |  |  | P |
| `zw-u16!` | `( n a -- )` |  | P |
| `zw-u32!` | `( n a -- )` |  | P |
| `zw-unstream` | `( -- )` | une entrée écrite en flux a son crc et ses tailles après les données, ce qui est | P |
| `zw-writable?` | `( -- f )` | le zip ouvert peut être réécrit sans rien perdre de ses entrées | P |
| `zw-write` | `( -- )` | le nouveau fichier : les entrées gardées, la nouvelle, le répertoire, l'enregistrement de fin | P |
| `{:uninit` | `( "names" -- )` |  | P |
| `}?` | `( a n -- )` |  | P |

## Le vocabulaire `posix` (Linux)

Les appels système et les constantes de Linux et de macOS, atteints par `sysfunc`. `also posix` les met dans l'ordre de recherche.

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `'dlopen` |  |  | P |
| `.d_name` | `( a -- z )` |  | P |
| `.d_type` | `( a -- n )` |  | P |
| `0777` |  |  | P |
| `0<ior` | `( n -- ior )` |  | P |
| `0=ior` | `( n -- ior )` |  | P |
| `calls` |  |  | P |
| `chdir` |  | Fonction C `chdir`, 1 argument. | P |
| `CLOCK_BOOTTIME` |  | Constante, 7. | P |
| `CLOCK_BOOTTIME_ALARM` |  | Constante, 9. | P |
| `clock_gettime` |  | Fonction C `clock_gettime`, 2 arguments. | P |
| `CLOCK_MONOTONIC` |  | Constante du système, telle que le compilateur C la donne. | P |
| `CLOCK_MONOTONIC_COARSE` |  | Constante, 6. | P |
| `CLOCK_MONOTONIC_RAW` |  | Constante du système, telle que le compilateur C la donne. | P |
| `CLOCK_PROCESS_CPUTIME_ID` |  | Constante du système, telle que le compilateur C la donne. | P |
| `CLOCK_REALTIME` |  | Constante du système, telle que le compilateur C la donne. | P |
| `CLOCK_REALTIME_ALARM` |  | Constante, 8. | P |
| `CLOCK_REALTIME_COARSE` |  | Constante, 5. | P |
| `CLOCK_THREAD_CPUTIME_ID` |  | Constante du système, telle que le compilateur C la donne. | P |
| `close` |  | Fonction C `close`, 1 argument. | P |
| `closedir` | `( dh -- n )` | Fonction C `closedir`, 1 argument. | P |
| `creat` |  | Fonction C `creat`, 2 arguments. | P |
| `d0<ior` | `( n -- n ior )` |  | P |
| `d0=ior` | `( n -- n ior )` |  | P |
| `dlopen` | `( z n -- a )` |  | P |
| `dup2` |  | Fonction C `dup2`, 2 arguments. | P |
| `EAGAIN` |  | Constante du système, telle que le compilateur C la donne. | P |
| `EPIPE` |  | Constante du système, telle que le compilateur C la donne. | P |
| `errno` | `( -- err )` | -- ESP32 seulement à partir de v7.0.7.2 | P |
| `execvp` |  | Fonction C `execvp`, 2 arguments. | P |
| `F_SETFL` |  | Constante du système, telle que le compilateur C la donne. | P |
| `fcntl` |  | Fonction C `fcntl`, 3 arguments. | P |
| `FNDELAY` |  | Constante du système, telle que le compilateur C la donne. | P |
| `fork` |  | Fonction C `fork`, 0 argument. | P |
| `fsync` |  | Fonction C `fsync`, 1 argument. | P |
| `ftruncate` |  | Fonction C `ftruncate`, 2 arguments. | P |
| `getcwd` |  | Fonction C `getcwd`, 2 arguments. | P |
| `host:` | `( "name" -- n )` | La valeur de cette constante ou de ce décalage de structure dans les en-têtes C de ce système ; lance une erreur si la table ne l'a pas. | P |
| `inode64` | `( z64 z -- z )` | macOS sur Intel garde sous le nom simple un ancien readdir, dont le dirent n'est pas celui que décrit le compilateur C, d_name et d_type de host.h : ses fonctions $INODE64 lui correspondent. Apple silicon, Linux et Haiku n'ont que le nom simple. | P |
| `isatty` |  | Fonction C `isatty`, 1 argument. | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | le nom de fichier d'une bibliothèque partagée sur ce système | P |
| `lib-try` | `( file-a file-n prefix-a prefix-n -- z or 0 )` | le nom construit à here, quand cette bibliothèque s'ouvre | P |
| `library-missing` | `( z -- )` | dit quelle bibliothèque, au lieu d'un « Error including » muet | P |
| `lseek` |  | Fonction C `lseek`, 3 arguments. | P |
| `mac-lib` | `( a n -- z )` | une bibliothèque de macOS : dans le système, sinon dans les dossiers de Homebrew ou de MacPorts | P |
| `malloc` | `( n -- a \| 0 )` | Le malloc du système | P |
| `MAP_ANONYMOUS` |  | Constante du système, telle que le compilateur C la donne. | P |
| `MAP_FIXED` |  | Constante du système, telle que le compilateur C la donne. | P |
| `MAP_PRIVATE` |  | Constante, $2. | P |
| `mmap` |  | Fonction C `mmap`, 6 arguments. | P |
| `mprotect` |  | Fonction C `mprotect`, 3 arguments. | P |
| `munmap` |  | Fonction C `munmap`, 2 arguments. | P |
| `O_APPEND` |  | Constante du système, telle que le compilateur C la donne. | P |
| `O_CREAT` |  | Constante du système, telle que le compilateur C la donne. | P |
| `O_EXCL` |  | Constante du système, telle que le compilateur C la donne. | P |
| `O_NONBLOCK` |  | Constante du système, telle que le compilateur C la donne. | P |
| `O_RDONLY` |  | Constante, 0. | P |
| `O_RDWR` |  | Constante, 2. | P |
| `O_TRUNC` |  | Constante du système, telle que le compilateur C la donne. | P |
| `O_WRONLY` |  | Constante, 1. | P |
| `on-haiku?` | `( -- f )` | Vrai quand Lugforth tourne sous Haiku, pour ses différences de comportement. | P |
| `on-mac?` | `( -- f )` | Vrai quand Lugforth tourne sous macOS : les noms des bibliothèques et certains comportements en dépendent. | P |
| `open` |  | Fonction C `open`, 3 arguments. | P |
| `opendir` |  |  | P |
| `pipe` |  | Fonction C `pipe`, 1 argument. | P |
| `PROT_EXEC` |  | Constante, 4. | P |
| `PROT_NONE` |  | Constante, 0. | P |
| `PROT_READ` |  | Constante, 1. | P |
| `PROT_WRITE` |  | Constante, 2. | P |
| `read` |  | Fonction C `read`, 3 arguments. | P |
| `readdir` | `( dh -- ent )` |  | P |
| `realloc` | `( a n -- a \| 0 )` | Le realloc du système | P |
| `rename` |  | Fonction C `rename`, 2 arguments. | P |
| `RTLD_LAZY` |  | Constante, 1. | P |
| `RTLD_NOW` |  | Constante, 2. | P |
| `sdl2-image-lib` | `( -- z )` | le nom de fichier de libSDL2_image sur ce système | P |
| `sdl2-lib` | `( -- z )` | le nom de fichier de libSDL2 sur ce système | P |
| `sdl2-mixer-lib` | `( -- z )` | le nom de fichier de libSDL2_mixer sur ce système | P |
| `sdl2-ttf-lib` | `( -- z )` | le nom de fichier de libSDL2_ttf sur ce système | P |
| `SEEK_CUR` |  | Constante, 1. | P |
| `SEEK_END` |  | Constante, 2. | P |
| `SEEK_SET` |  | Constante, 0. | P |
| `shared-library` | `( z "name" -- )` |  | P |
| `SIG_DFL` |  | Constante, 0. | P |
| `SIG_IGN` |  | Constante, 1. | P |
| `SIGBUS` |  | Constante du système, telle que le compilateur C la donne. | P |
| `SIGHUP` |  | Constante, 1. | P |
| `SIGINT` |  | Constante, 2. | P |
| `SIGKILL` |  | Constante, 9. | P |
| `sign-extend` | `( n -- n )` |  | P |
| `signal` |  | Fonction C `signal`, 2 arguments. | P |
| `SIGPIPE` |  | Constante du système, telle que le compilateur C la donne. | P |
| `sofunc` | `( z n a "name" -- )` |  | P |
| `stderr` |  | Constante, 2. | P |
| `stdin` |  | Constante, 0. | P |
| `stdin-end` | `( -- n )` | La fin d'une entrée qui n'est pas un terminal : une nouvelle ligne la première fois, puis `bye`. | P |
| `stdin-ended` | `( -- a )` | Variable : la fin de l'entrée qui n'est pas un terminal a été rencontrée une fois (voir `stdin-end`). | P |
| `stdin-key` | `( -- n )` |  | P |
| `stdout` |  | Constante, 1. | P |
| `stdout-write` | `( a n -- )` |  | P |
| `strerror` |  | Fonction C `strerror`, 1 argument. | P |
| `sysconst` | `( "name" -- )` | Définit une constante de ce nom avec la valeur des en-têtes C de ce système. | P |
| `sysexit` |  | Fonction C `exit`, 1 argument. | P |
| `sysfree` | `( a -- )` | Le free du système | P |
| `sysfunc` | `( z n "name" -- )` |  | P |
| `timespec` | `( "name" )` |  | P |
| `unlink` |  | Fonction C `unlink`, 1 argument. | P |
| `usleep` | `( us -- n )` | Fonction C `usleep`, 1 argument. | P |
| `wait` |  | Fonction C `wait`, 1 argument. | P |
| `waitpid` |  | Fonction C `waitpid`, 3 arguments. | P |
| `write` |  | Fonction C `write`, 3 arguments. | P |

## Le vocabulaire `structures` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `!field` | `( n "name" -- )` |  | P |
| `@field` | `( "name" -- n )` |  | P |
| `align-by` | `( a n -- a )` |  | P |
| `field` | `( n "name" )` | Définit un champ de n octets dans la structure en construction (voir `struct`) : `name` ajoute le décalage du champ à une adresse. | P |
| `field-op` | `( n "name" -- )` |  | P |
| `i16` |  |  | P |
| `i32` |  |  | P |
| `i64` |  |  | P |
| `i8` |  |  | P |
| `last-align` |  |  | P |
| `last-struct` |  |  | P |
| `last-typer` |  |  | P |
| `long` |  |  | P |
| `max!` | `( n a -- )` |  | P |
| `ptr` |  |  | P |
| `sc@` | `( a -- c )` |  | P |
| `struct` | `( "name" )` |  | P |
| `struct-align` | `( n -- )` |  | P |
| `typer` | `( xt@ xt! sz "name" -- )` |  | P |
| `u16` |  |  | P |
| `u32` |  |  | P |
| `u8` |  |  | P |

## Le vocabulaire `streams` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `>offset` | `( n st -- a )` |  | P |
| `>read` |  |  | P |
| `>stream` | `( a n st -- )` |  | P |
| `>write` | `( st -- wr )` |  | P |
| `ch>stream` | `( ch st -- )` |  | P |
| `empty?` | `( st -- f )` |  | P |
| `full?` | `( st -- f )` |  | P |
| `stream` | `( n "name" )` |  | P |
| `stream#` | `( sz -- n )` |  | P |
| `stream>` | `( a n st -- )` |  | P |
| `stream>ch` | `( st -- ch )` |  | P |
| `wait-read` | `( st -- )` |  | P |
| `wait-write` | `( st -- )` |  | P |

## Le vocabulaire `tasks` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `.tasks` | `( -- )` | Énumère les tâches en cours. | P |
| `main-task` |  |  | P |
| `task-list` |  |  | P |

## Le vocabulaire `ansi` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `bel` |  |  | P |
| `clear-to-eol` |  |  | P |
| `esc` |  |  | P |
| `hide` |  |  | P |
| `scroll-down` |  |  | P |
| `scroll-up` |  |  | P |
| `show` | `( fb key vars -- )` | le décalage d'écran de $3ff9 la fait défiler en rond | P |
| `terminal-restore` |  |  | P |
| `terminal-save` |  |  | P |

## Le vocabulaire `editor` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `a` | `( n "text" -- )` | Ajoute (insère) une ligne dans le bloc courant | P |
| `d` | `( n -- )` | Supprime une ligne du bloc courant | P |
| `e` | `( n -- )` | Efface une ligne du bloc courant | P |
| `l` | `( -- )` | Montre le bloc courant | P |
| `n` | `( -- )` | Passe au bloc suivant | P |
| `p` | `( -- )` | Passe au bloc précédent | P |
| `r` | `( n "text" -- )` | Remplace une ligne du bloc courant | P |
| `wipe` | `( -- )` | Vide le bloc courant | P |

## Le vocabulaire `sockets` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `->addr!` | `( n a -- )` | écrit l'adresse gros-boutiste dans sockaddr | P |
| `->addr@` | `( a -- n )` | lit l'adresse gros-boutiste de sockaddr | P |
| `->h_addr` | `( hostent -- n )` |  | P |
| `->port!` | `( n a -- )` | écrit le port dans sockaddr | P |
| `->port@` | `( a -- n )` | lit le port de sockaddr | P |
| `AF_INET` |  | Constante du système, telle que le compilateur C la donne. | P |
| `bind` | `( sock addr addrlen -- 0/err )` | Fonction C `bind`, 3 arguments. | P |
| `bs,` | `( n -- )` |  | P |
| `connect` | `( sock addr addrlen -- 0/err )` | Fonction C `connect`, 3 arguments. | P |
| `gethostbyname` | `( hostnamez -- hostent/0 )` | Fonction C `gethostbyname`, 1 argument. | P |
| `ip#` | `( n -- n )` |  | P |
| `ip.` | `( n -- )` | Affiche l'adresse IP sous la forme x.y.z.w. | P |
| `l,` | `( n -- )` |  | P |
| `listen` | `( sock connections -- 0/err )` | Fonction C `listen`, 2 arguments. | P |
| `poll` | `( pollfds n timeout -- fd/err )` | Fonction C `poll`, 3 arguments. | P |
| `recv` | `( sock a n flags -- n/err )` | Fonction C `recv`, 4 arguments. | P |
| `recvfrom` | `( sock a n flags addr addrlen -- n/err )` | Fonction C `recvfrom`, 6 arguments. | P |
| `recvmsg` | `( sock msg flags -- n/err )` | Fonction C `recvmsg`, 3 arguments. | P |
| `s,` | `( n -- )` |  | P |
| `send` | `( sock a n flags -- n/err )` | Fonction C `send`, 4 arguments. | P |
| `sendmsg` | `( sock msg flags -- n/err )` | Fonction C `sendmsg`, 3 arguments. | P |
| `sendto` | `( sock a n flags addr addrlen -- n/err )` | Fonction C `sendto`, 6 arguments. | P |
| `setsockopt` | `( sock level optname optval optlen -- 0/err )` | Fonction C `setsockopt`, 5 arguments. | P |
| `sizeof(sockaddr_in)` |  | Constante du système, telle que le compilateur C la donne. | P |
| `SO_REUSEADDR` |  | Constante du système, telle que le compilateur C la donne. | P |
| `SOCK_DGRAM` |  | Constante du système, telle que le compilateur C la donne. | P |
| `SOCK_RAW` |  | Constante du système, telle que le compilateur C la donne. | P |
| `SOCK_STREAM` |  | Constante du système, telle que le compilateur C la donne. | P |
| `sockaccept` | `( sock addr addrlen -- sock/err )` | -- diffère des sockets BSD | P |
| `sockaddr` | `( "name" -- )` | crée une structure sockaddr | P |
| `socket` | `( domain type protocol -- sock/err )` | Fonction C `socket`, 3 arguments. | P |
| `SOL_SOCKET` |  | Constante du système, telle que le compilateur C la donne. | P |

## Le vocabulaire `x11` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `bool` |  |  | P |
| `Button1MotionMask` |  |  | P |
| `Button2MotionMask` |  |  | P |
| `Button3MotionMask` |  |  | P |
| `Button4MotionMask` |  |  | P |
| `Button5MotionMask` |  |  | P |
| `ButtonMotionMask` |  |  | P |
| `ButtonPress` |  |  | P |
| `ButtonPressMask` |  |  | P |
| `ButtonRelease` |  |  | P |
| `ButtonReleaseMask` |  |  | P |
| `CirculateNotify` |  |  | P |
| `CirculateRequest` |  |  | P |
| `ClientMessage` |  |  | P |
| `ColormapChangeMask` |  |  | P |
| `ColormapNotify` |  |  | P |
| `ConfigureNotify` |  |  | P |
| `ConfigureRequest` |  |  | P |
| `CreateNotify` |  |  | P |
| `DestroyNotify` |  |  | P |
| `EnterNotify` |  |  | P |
| `EnterWindowMask` |  |  | P |
| `Expose` |  |  | P |
| `ExposureMask` |  |  | P |
| `FocusChangeMask` |  |  | P |
| `FocusIn` |  |  | P |
| `FocusOut` |  |  | P |
| `GenericEvent` |  |  | P |
| `GraphicsExpose` |  |  | P |
| `GravityNotify` |  |  | P |
| `KeymapNotify` |  |  | P |
| `KeymapStateMask` |  |  | P |
| `KeyPress` |  |  | P |
| `KeyPressMask` |  |  | P |
| `KeyRelease` |  |  | P |
| `KeyReleaseMask` |  |  | P |
| `LeaveNotify` |  |  | P |
| `LeaveWindowMask` |  |  | P |
| `MapNotify` |  |  | P |
| `MappingNotify` |  |  | P |
| `MapRequest` |  |  | P |
| `MotionNotify` |  |  | P |
| `NoEventMask` |  | Constante, 0. | P |
| `NoExpose` |  |  | P |
| `NULL` |  | Constante, 0. | P |
| `OwnerGrabButtonMask` |  |  | P |
| `PointerMotionHintMask` |  |  | P |
| `PointerMotionMask` |  |  | P |
| `PropertyChangeMask` |  |  | P |
| `PropertyNotify` |  |  | P |
| `ReparentNotify` |  |  | P |
| `ResizeRedirectMask` |  |  | P |
| `ResizeRequest` |  |  | P |
| `SelectionClear` |  |  | P |
| `SelectionNotify` |  |  | P |
| `SelectionRequest` |  |  | P |
| `StructureNotifyMask` |  |  | P |
| `SubstructureNotifyMask` |  |  | P |
| `SubstructureRedirectMask` |  |  | P |
| `time` | `( -- ms )` |  | P |
| `UnmapNotify` |  |  | P |
| `VisibilityChangeMask` |  |  | P |
| `VisibilityNotify` |  |  | P |
| `win` |  |  | P |
| `xany` |  |  | P |
| `XBlackPixel` |  |  | P |
| `xbutton` |  |  | P |
| `XCheckMaskEvent` |  |  | P |
| `xconfigure` |  |  | P |
| `XCreateGC` |  |  | P |
| `XCreateImage` |  |  | P |
| `XCreateSimpleWindow` |  |  | P |
| `XDefaultColormap` |  |  | P |
| `XDefaultDepth` |  |  | P |
| `XDefaultScreen` |  |  | P |
| `XDefaultVisual` |  |  | P |
| `XDestroyImage` |  |  | P |
| `XDisplayOfScreen` |  |  | P |
| `XDrawString` |  |  | P |
| `xevent#` |  |  | P |
| `xevent-size` |  |  | P |
| `xexposure` |  |  | P |
| `XFillRectangle` |  |  | P |
| `XFlush` |  |  | P |
| `xkey` |  |  | P |
| `xlib` |  |  | P |
| `XLookupString` |  |  | P |
| `XMapWindow` |  |  | P |
| `xmask` |  |  | P |
| `xmotion` |  |  | P |
| `XNextEvent` |  |  | P |
| `XOpenDisplay` |  |  | P |
| `XPutImage` |  |  | P |
| `XRootWindow` |  |  | P |
| `XScreenOfDisplay` |  |  | P |
| `XSelectInput` |  |  | P |
| `XSetBackground` |  |  | P |
| `XSetForeground` |  |  | P |
| `XWhitePixel` |  |  | P |
| `XYBitmap` |  | Constante, 0. | P |
| `XYPixmap` |  | Constante, 1. | P |
| `ZPixmap` |  | Constante, 2. | P |

## Le vocabulaire `graphics` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `box` | `( x y w h -- )` | Remplit un rectangle. À l'invite du web, ouvre d'abord la zone de dessin. | P |
| `color` | `( $rrggbb -- )` | Fixe la couleur de dessin : `red color`, `$ff8000 color`. | P |
| `event` |  |  | P |
| `EXPOSED` |  | Constante, 2. | P |
| `FINISHED` |  | Constante, 7. | P |
| `g{` |  |  | P |
| `heart` |  |  | P |
| `height` |  |  | P |
| `IDLE` |  | Constante, 0. | P |
| `last-char` |  |  | P |
| `last-key` |  |  | P |
| `LEFT-BUTTON` |  | Constante, 255. | P |
| `MIDDLE-BUTTON` |  | Constante, 254. | P |
| `MOTION` |  | Constante, 3. | P |
| `mouse-x` |  |  | P |
| `mouse-y` |  |  | P |
| `pixel` | `( w h -- a )` |  | P |
| `PRESSED` |  | Constante, 4. | P |
| `pressed?` | `( k -- f )` |  | P |
| `RELEASED` |  | Constante, 5. | P |
| `RESIZED` |  | Constante, 1. | P |
| `RIGHT-BUTTON` |  | Constante, 253. | P |
| `scale` | `( nx dx ny dy -- )` | Fonction JavaScript de la page web. | P |
| `screen>g` | `( x y -- x' y' )` |  | P |
| `translate` | `( x y -- )` | Fonction JavaScript de la page web. | P |
| `TYPED` |  | Constante, 6. | P |
| `vertical-flip` |  |  | P |
| `viewport` |  |  | P |
| `width` |  |  | P |
| `window` | `( w h -- )` | une fenêtre sous X11 : graphics -1 -1 window | P |
| `}g` |  |  | P |

## Le vocabulaire `httpd` (Linux)

Un petit serveur HTTP, dans `lib/httpd.fs` : `lib-needs httpd.fs` le lit, puis `httpd` (ou `also httpd`) charge ses mots. Exemple : `examples/system/httpd_sample.fs`.

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `bad-response` | `( -- )` | Répond par HTTP 400 Bad request. | P |
| `body` | `( -- a n )` | Le corps de la requête. | P |
| `body-1st-read` |  |  | P |
| `body-chunk` |  |  | P |
| `body-chunk-size` |  | Constante, 256. | P |
| `body-read` |  |  | P |
| `chunk` |  |  | P |
| `chunk-filled` |  |  | P |
| `chunk-size` |  | Constante, 2048. | P |
| `client` |  |  | P |
| `client-cr` |  |  | P |
| `client-emit` | `( ch -- )` |  | P |
| `client-len` |  |  | P |
| `client-read` | `( -- n )` |  | P |
| `client-type` | `( a n -- )` |  | P |
| `clientfd` |  |  | P |
| `completed?` | `( -- f )` |  | P |
| `content-length` | `( -- n )` |  | P |
| `crnl=` | `( n -- f )` |  | P |
| `eat` | `( n ch -- n a n )` |  | P |
| `end<` | `( n -- f )` |  | P |
| `goal` |  |  | P |
| `goal#` |  |  | P |
| `handleClient` | `( -- )` | Prend la requête suivante. | P |
| `hasHeader` | `( a n -- f )` |  | P |
| `header` | `( a n -- a n )` | Le contenu de l'en-tête (ou une chaîne vide). | P |
| `httpd-port` |  |  | P |
| `in@<>` | `( n ch -- f )` |  | P |
| `max-connections` |  | Constante, 1. | P |
| `method` | `( -- a n )` | La méthode de la requête, par exemple GET | P |
| `notfound-response` | `( -- )` | Répond par HTTP 404 Not found. | P |
| `ok-response` | `( mime mime# )` | Répond par HTTP 200. | P |
| `path` | `( -- a n )` | Le chemin de la requête, par exemple /foo | P |
| `read-headers` |  |  | P |
| `response` | `( mime mime# result result# status -- )` | Répond avec un type mime, un résultat et un statut donnés. | P |
| `send` | `( a n -- )` | Fonction C `send`, 4 arguments. | P |
| `server` | `( port -- )` | Lance le serveur telnet sur ce port. | P |
| `skipover` | `( n ch -- n )` |  | P |
| `skipto` | `( n ch -- n )` |  | P |
| `sockfd` |  |  | P |
| `strcase=` | `( a n a n -- f )` |  | P |
| `upper` | `( ch -- ch )` |  | P |

## Le vocabulaire `telnetd` (Linux)

Un serveur Telnet, dans `lib/telnetd.fs` : `lib-needs telnetd.fs`, puis `telnetd`.

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `broker` |  |  | P |
| `broker-connection` |  |  | P |
| `client` |  |  | P |
| `client-len` |  |  | P |
| `clientfd` |  |  | P |
| `connection` | `( n -- )` |  | P |
| `server` | `( port -- )` | Lance le serveur telnet sur ce port. | P |
| `sockfd` |  |  | P |
| `telnet-emit` | `( ch -- )` |  | P |
| `telnet-key` | `( -- n )` |  | P |
| `telnet-port` |  |  | P |
| `telnet-type` | `( a n -- )` |  | P |
| `wait-for-connection` |  |  | P |

## Le vocabulaire `web-interface` (Linux)

Une invite Forth dans une page web, servie par httpd, dans `lib/web_interface.fs` : `lib-needs httpd.fs lib-needs web_interface.fs`, puis `web-interface`.

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `do-serve` |  |  | P |
| `handle-index` |  |  | P |
| `handle-input` |  |  | P |
| `handle1` |  |  | P |
| `index-html` |  |  | P |
| `index-html#` |  |  | P |
| `input-stream` |  |  | P |
| `out-size` |  | Constante, 2000. | P |
| `out-string` |  |  | P |
| `output-stream` |  |  | P |
| `serve-key` | `( -- n )` |  | P |
| `serve-type` | `( a n -- )` |  | P |
| `server` | `( port -- )` | Lance le serveur telnet sur ce port. | P |
| `webserver` |  |  | P |
| `webserver-task` |  |  | P |

## Le vocabulaire `termios` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `.c_cc[]` |  |  | P |
| `.c_lflag` |  |  | P |
| `_ECHO` |  | Constante du système, telle que le compilateur C la donne. | P |
| `delay-mode` |  |  | P |
| `form-hook` | `( -- xt\|0 )` | Value : 0, ou le xt d'un mot qui donne la taille ( h w ) d'une console qui n'est pas le tty (la fenêtre console le met), utilisé par `form`. | P |
| `ICANON` |  | Constante du système, telle que le compilateur C la donne. | P |
| `ioctl` |  | Fonction C `ioctl`, 3 arguments. | P |
| `new-termios` |  |  | P |
| `nodelay-mode` |  |  | P |
| `normal-mode` |  |  | P |
| `old-termios` |  |  | P |
| `pending` |  |  | P |
| `raw-mode` |  |  | P |
| `sizeof(termios)` |  | Constante du système, telle que le compilateur C la donne. | P |
| `sizeof(winsize)` |  | Constante du système, telle que le compilateur C la donne. | P |
| `tcgetattr` |  | Fonction C `tcgetattr`, 2 arguments. | P |
| `TCSAFLUSH` |  | Constante du système, telle que le compilateur C la donne. | P |
| `tcsetattr` |  | Fonction C `tcsetattr`, 3 arguments. | P |
| `termios!` | `( a -- )` |  | P |
| `termios-key` | `( -- n )` |  | P |
| `termios-key?` | `( -- f )` |  | P |
| `termios-terminate` | `( n -- )` |  | P |
| `termios@` | `( a -- )` |  | P |
| `TIOCGWINSZ` |  | Constante du système, telle que le compilateur C la donne. | P |
| `VMIN` |  | Constante du système, telle que le compilateur C la donne. | P |
| `VTIME` |  | Constante du système, telle que le compilateur C la donne. | P |
| `winsize` |  |  | P |

## Le vocabulaire `visual` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `edit` | `( <filename> )` |  | P |
| `insides` |  |  | P |

## Le vocabulaire `recognizers` (Linux)

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `+RECOGNIZER` | `( xt -- )` |  | P |
| `-RECOGNIZER` | `( -- )` |  | P |
| `GET-RECOGNIZERS` | `( -- xtn..xt1 n )` |  | P |
| `REC-DNUM` | `( c-addr len -- lo hi xt addr1 \| addr2 )` |  | P |
| `REC-FIND` | `( c-addr len -- xt addr1 \| addr2 )` |  | P |
| `REC-FNUM` | `( c-addr len -- f addr1 \| addr2 )` |  | P |
| `REC-NUM` | `( c-addr len -- n addr1 \| addr2 )` |  | P |
| `RECOGNIZE` | `( c-addr len addr1 -- i*x addr2 )` |  | P |
| `RECSTACK` |  |  | P |
| `RECTYPE-IMM` |  |  | P |
| `RECTYPE-NONE` |  |  | P |
| `RECTYPE-NUM` |  |  | P |
| `RECTYPE-WORD` |  |  | P |
| `RECTYPE:` | `( xt-interpret xt-compile xt-postpone "name" -- )` |  | P |
| `SET-RECOGNIZERS` | `( xtn..xt1 n -- )` |  | P |

## Le vocabulaire `threads` (Linux)

Des mots qui s'exécutent en même temps sur plusieurs cœurs, et leurs messages (`lib/pthreads.fs`, lu par `lib-needs pthreads.fs` ; voir les fils d'exécution dans le manuel). Un fil ne doit ni compiler ni lancer d'erreur.

| Mot | Pile | Ce qu'il fait | P |
|------|-------|--------------|---|
| `join` | `( t -- )` | Attend la fin du fil t, puis le libère. | P |
| `lock` | `( -- )` | Prend le verrou unique partagé par tous les fils (autour d'un `.` ou d'un `type`) ; `unlock` le rend. | P |
| `mailbox-size` | `( -- n )` | Le nombre de messages que contient la boîte aux lettres d'un fil (64). | P |
| `main-thread` | `( -- t )` | Le premier fil, celui de l'invite. | P |
| `me` | `( -- t )` | Le fil en cours : `main-thread` pour le premier. | P |
| `recv` | `( -- x )` | Le plus ancien message pour le fil en cours ; en attend un. | P |
| `recv?` | `( -- x -1 \| 0 )` | Le plus ancien message pour le fil en cours, ou 0 tout de suite quand il n'y en a pas. | P |
| `send` | `( x t -- )` | Met x dans la boîte aux lettres du fil t ; attend tant qu'elle est pleine (`mailbox-size` messages). | P |
| `thread` | `( xt -- t )` | Un nouveau fil exécute xt ( -- ) en même temps, avec ses propres piles (`thread-cells`, `thread-floats`). | P |
| `thread-cells` | `( -- n )` | Une value : les cellules des piles de données et de retour d'un nouveau fil (1024). | P |
| `thread-floats` | `( -- n )` | Une value : les flottants de la pile des flottants d'un nouveau fil (256). | P |
| `thread-parts` | `( -- )` | Vocabulaire de l'intérieur de `threads`. | P |
| `unlock` | `( -- )` | Rend le verrou pris par `lock`. | P |

## Le vocabulaire `web` (web seulement)

| Mot | Pile | Ce qu'il fait | W |
|------|-------|--------------|---|
| `beginPath` | `(  )` | Fonction JavaScript de la page web. | W |
| `button` | `( -- b )` | Fonction JavaScript de la page web. | W |
| `cat` | `( "path" -- )` | Affiche le contenu du fichier "path". | W |
| `clearItems` | `( session )` | Fonction JavaScript de la page web. | W |
| `color!` | `( c )` | Fonction JavaScript de la page web. | W |
| `download` | `( "filename" )` |  | W |
| `fillText` | `( a n x y -- )` | Fonction JavaScript de la page web. | W |
| `font` | `( a n x y chromakey cw ch fixed scale alt -- width )` | Fonction JavaScript de la page web. | W |
| `getItem` | `( dst dst_limit key key_len session -- n )` | Fonction JavaScript de la page web. | W |
| `getKey` | `( key key_limit index session -- n )` | Fonction JavaScript de la page web. | W |
| `gpop` | `(  )` | Fonction JavaScript de la page web. | W |
| `gpush` | `(  )` | Fonction JavaScript de la page web. | W |
| `gr` |  |  | W |
| `grmode` | `( mode )` | Fonction JavaScript de la page web. | W |
| `http-download` | `( url url_n name name_n session done -- )` | Fonction JavaScript de la page web. | W |
| `import` |  |  | W |
| `importScripts` | `( dst dst_limit -- n )` | Fonction JavaScript de la page web. | W |
| `include-file` | `( i*x fh -- j*x )` | Comme `include`, pour un fichier ouvert. | W |
| `js-console-colors` | `( fg bg -- )` | Le JavaScript de `console-colors` sur la page web. | W |
| `jseval` | `( a n )` | Fonction JavaScript de la page web. | W |
| `jseval!` | `( a n index -- )` |  | W |
| `jsslot` |  |  | W |
| `JSWORD:` | `( "args.." )` |  | W |
| `keyCount` | `( session -- n )` | Fonction JavaScript de la page web. | W |
| `keys-height` | `( -- n )` | Fonction JavaScript de la page web. | W |
| `lineWidth` | `( w -- )` | Fonction JavaScript de la page web. | W |
| `log` | `( a n -- )` | Fonction JavaScript de la page web. | W |
| `ls` | `( "path" -- )` | Énumère les fichiers et les dossiers de "path". | W |
| `mobile` | `( -- f )` | Fonction JavaScript de la page web. | W |
| `mouse` | `( -- x y left middle right scrollx scrolly )` | Fonction JavaScript de la page web. | W |
| `moveTo` | `( x y )` | Fonction JavaScript de la page web. | W |
| `pairserial` | `( -- )` | Fonction JavaScript de la page web. | W |
| `raw-download` | `( data data_n mime mime_n filename filename_n -- )` | Fonction JavaScript de la page web. | W |
| `raw-http-upload` | `( data data_n url url_n done -- )` | Fonction JavaScript de la page web. | W |
| `release` | `( handle )` | Fonction JavaScript de la page web. | W |
| `removeItem` | `( key key_len session )` | Fonction JavaScript de la page web. | W |
| `rm` | `( "path" -- )` | Supprime le fichier "path". | W |
| `rotate` | `( angle div )` | Fonction JavaScript de la page web. | W |
| `scale` | `( nx dx ny dy -- )` | Fonction JavaScript de la page web. | W |
| `scripts` |  |  | W |
| `scripts#` |  |  | W |
| `serial` |  |  | W |
| `serial-key-raw` | `( -- n )` | Fonction JavaScript de la page web. | W |
| `serial-type` | `( a n -- )` | Fonction JavaScript de la page web. | W |
| `session?` |  |  | W |
| `setItem` | `( value value_len key key_len session )` | Fonction JavaScript de la page web. | W |
| `shouldEcho?` | `( -- f )` | Fonction JavaScript de la page web. | W |
| `show-text` | `( f -- )` |  | W |
| `silence` |  |  | W |
| `smooth` | `( f )` | Fonction JavaScript de la page web. | W |
| `stroke` | `(  )` | Fonction JavaScript de la page web. | W |
| `text` |  |  | W |
| `text-size!` | `( n -- )` | Fonction JavaScript de la page web. | W |
| `textRatios` | `( tf mp )` | Fonction JavaScript de la page web. | W |
| `textWidth` | `( a n -- w )` | Fonction JavaScript de la page web. | W |
| `tone` | `( pitch volume channel -- )` | Fonction JavaScript de la page web. | W |
| `translate` | `( x y -- )` | Fonction JavaScript de la page web. | W |
| `upload` | `( "filename" )` |  | W |
| `upload-done?` | `( -- f )` | Fonction JavaScript de la page web. | W |
| `upload-file` | `( a n -- )` |  | W |
| `upload-start` | `( filename n )` | Fonction JavaScript de la page web. | W |
| `upload-success?` | `( -- f )` | Fonction JavaScript de la page web. | W |
| `viewport@` | `( -- w h )` | Fonction JavaScript de la page web. | W |
| `web-fetch-end` | `(  )` | Fonction JavaScript de la page web. | W |
| `web-fetch-start` | `( a n )` | Fonction JavaScript de la page web. | W |
| `web-fetched-copy` | `( a )` | Fonction JavaScript de la page web. | W |
| `web-fetched-length` | `( -- n )` | Fonction JavaScript de la page web. | W |
| `web-fetched?` | `( -- f )` | Fonction JavaScript de la page web. | W |
| `web-key` | `( -- n )` |  | W |
| `web-key-raw` | `( -- n )` | Fonction JavaScript de la page web. | W |
| `web-key?` | `( -- f )` |  | W |
| `web-key?-raw` | `( -- f )` | Fonction JavaScript de la page web. | W |
| `web-logo` | `( -- )` | Fonction JavaScript de la page web. | W |
| `web-terminate` | `( retval )` | Fonction JavaScript de la page web. | W |
| `web-type` | `( a n -- )` |  | W |
| `web-type-raw` | `( a n -- yld )` | Fonction JavaScript de la page web. | W |
| `window` | `( w h -- )` | une fenêtre sous X11 : graphics -1 -1 window | W |
| `yielding` |  |  | W |
| `yielding-task` |  |  | W |

## Le vocabulaire `internals` (web seulement)

| Mot | Pile | Ce qu'il fait | W |
|------|-------|--------------|---|
| `abc-parser` | `( -- )` | Le source du lecteur de notation ABC (lib/abc.fs), une chaîne compilée à la première utilisation de `sdl2-abc` ou d'`abc`. | W |
| `bits-df` | `( u -- )` |  | W |
| `df-bits` | `( F: r -- )` |  | W |
| `df-e` |  |  | W |
| `df-m` |  |  | W |
| `df-round?` | `( m rest half -- f )` | le reste au-delà des bits gardés arrondit m vers le haut : au plus proche, et au pair en cas d'égalité | W |
| `df-s` |  |  | W |
| `df-tiny` | `( -- u )` | au-dessous du plus petit simple normal : un simple dénormalisé, ou zéro | W |
| `df-x` |  |  | W |
| `web-boot` | `( -- )` | Le crochet de démarrage de la version web : une page sans script Forth commence avec les couches d'un lugforth seul (forth, shell, apps). Voir `ports/web/layers_start.fs`. | W |

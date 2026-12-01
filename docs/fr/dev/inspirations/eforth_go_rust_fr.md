# eForth en Go et en Rust: points forts, points faibles, ce qu'on peut en retirer

*Note en français seulement.*

Notes du 2026-12-01, prises en lisant les sources (sans les compiler)
de [github.com/ForthHub/eForth](https://github.com/ForthHub/eForth)
(copie de `fdamador/eForth`, dernier commit le 2021-11-13) et en
cherchant les eForth écrits en Rust.

## ForthHub/eForth: ceForth 23 en Go

Le ceForth v23 du Dr C. H. Ting (2017) porté en Go par fdamador:
`vmbasic/vmbasic.go` (environ 720 lignes, la machine virtuelle de 67
codes d'octets), `rom/rom.go` (l'image mémoire `Data[4096]`, 4096
nombres hexadécimaux) et `main.go`. Licence GPL-3.

### Points forts

- Court et lisible pour la machine virtuelle: un tableau de fonctions
  indexé par code d'octet, les piles en tableaux de 256 cellules.
- Une mesure: d'après son README, Go est 10 à 15 % plus rapide que le C
  de ceForth, 30 % avec du code mis en ligne à la main.
- `bye` écrit l'image mémoire modifiée dans un fichier, réutilisable
  comme nouvelle ROM.

### Points faibles

- **Abandonné**: l'auteur le dit (« stale and won't have further
  updates »).
- **Noyau opaque**: l'image a été produite par un métacompilateur en
  F#, et son source Forth n'est pas dans le dépôt. L'auteur lui-même la
  trouve difficile à comprendre. Notre boot, lui, est en Forth lisible
  (`common/*.fs`), compilé au démarrage.
- **Minimal**: 32 bits, base 16 par défaut, pas de fichiers, de
  flottants, de vocabulaires ni d'appel à des bibliothèques C. On est
  loin de Forth 2012.
- **GPL-3**: on ne peut pas en copier de code dans Lugforth (Apache
  2.0).
- La mesure de vitesse compare Go à un C qui fait un `switch`; notre
  noyau saute directement d'une primitive à l'autre (`goto *`, les
  « computed gotos » de GCC), ce que Go n'a pas.

## En Rust

La recherche sur GitHub (« eforth », langage Rust) donne surtout
`howerj/rust-embed-forth` (2020): une petite machine eForth et son
image précompilée, sur le même modèle et avec les mêmes limites que
ci-dessus. `howerj/subleq-rust` fait tourner une image eForth sur une
machine SUBLEQ (une seule instruction): une curiosité.

## Porter Lugforth en Go ou en Rust?

Pas maintenant. Le boot Forth resterait tel quel, mais il faudrait:

- réécrire les primitives des trois niveaux d'opcodes
  (`common/tier*_opcodes.h`, environ 250), les flottants et les
  appels C;
- remplacer les `goto *` par un `switch` en Go (plus lent), ou par des
  pointeurs de fonctions en Rust;
- refaire tout ce qui passe par `sysfunc` et `dlsym` (posix, SDL2, son,
  `ui`, sockets, les fils de `threads`): cgo en Go, une FFI en Rust.

Ce qu'un tel portage apporterait (WebAssembly, binaire portable) existe
déjà: `ninja web` et `ninja posix-static`.

## Ce qu'on en retire

- Rien dans le code.
- Une idée déjà connue: écrire l'image du dictionnaire dans un fichier
  pour la recharger (nous avons `save` et `restore`).
- Chez ForthHub, les archives historiques valent mieux pour des
  leçons ou des notes: `F83`, `cmFORTH`, `FIG-Forth`, `Atlast`.

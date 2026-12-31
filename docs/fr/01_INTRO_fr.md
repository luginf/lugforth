# Manuel de Lugforth

![](../images/lugforth_logo.png)

## Qu'est-ce que Lugforth ?

> **LUGFORTH** n.m. (XXIe siècle ; de *Lug*, « divinité praticienne de
> tous les arts », et de *Forth*, langage). Petit Forth en un seul
> programme.

En Forth, on construit un programme en définissant ses propres mots, les
uns à partir des autres, et on essaie chacun aussitôt, à l'invite.
Lugforth est un Forth moderne fait pour apprendre et pour jouer : on
tape `2 3 + .` et on obtient la réponse, on tape `graphic` et on
dessine, on tape `440 300 beep` et on entend une note.

Il tourne partout de la même façon : sur un PC (Linux, Windows, macOS),
dans un navigateur web, sur un téléphone Android, et sur des cartes
comme le Raspberry Pi, le Raspberry Pi Pico et l'ESP32. Ce qu'on apprend
sur l'un sert sur les autres, et un programme écrit sur le PC tourne le
plus souvent tel quel sur le reste.

Lugforth est un logiciel libre (Apache 2.0). C'est un fork d'ueForth, de
Brad Nelson, à cellules de 64 bits, qui ignore la casse : `DUP`, `dup`
et `Dup` sont le même mot.

## Comment lire ce manuel

Vous pouvez taper les exemples depuis le début, ou aller directement au
chapitre qui vous intéresse. La référence, à la fin, se consulte au
besoin.

* **Démarrage rapide** met Lugforth en marche sur votre machine.
* **Apprendre** (chapitres 1 à 10) est un tutoriel. Commencez au
  chapitre 1 et tapez chaque exemple ; aucune connaissance préalable du
  Forth n'est nécessaire.
* **Lugforth à l'œuvre** (chapitres 11 à 15) montre ce que le système
  fait au-delà du langage : l'invite et les éditeurs, le dessin et le
  son, les fenêtres et la 3D, les cartes. Chaque chapitre se lit seul :
  prenez celui qu'il vous faut.
* **Référence** donne la liste de tous les mots.

**Démarrage rapide** [Installer](#démarrage-rapide) - **Apprendre**
[1 Premiers pas](#1-premiers-pas) - [2 La pile](#2-la-pile) - [3
Nouveaux mots](#3-nouveaux-mots) - [4 Décisions](#4-décisions) - [5
Boucles](#5-boucles) - [6
Mémoire](#6-mémoire-variables-constantes-tableaux) - [7 Texte et
nombres](#7-texte-et-nombres) - [8 Fichiers et
éditeurs](#8-fichiers-et-éditeurs) - [9 Quand ça tourne
mal](#9-quand-ça-tourne-mal) - [10 Trois petits
programmes](#10-trois-petits-programmes) -
[Réponses](#réponses-aux-exercices) - **Lugforth à l'œuvre** [11
L'invite](#11-linvite-et-ses-commodités) - [12
Éditeurs](#12-éditeurs) - [13 Dessin, son et
jeux](#13-dessin-son-et-jeux) - [14 Fenêtres et
3D](#14-fenêtres-et-3d) - [15 Au-delà du PC](#15-au-delà-du-pc)

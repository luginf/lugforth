# Forth face à Lisp et Smalltalk, et écrire du Forth avec un LLM

Notes d'une discussion du 19/12/2026, pendant que Claude écrivait les
jeux en 3D (QARANTA, échecs). Courtes, pour qui (personne ou agent)
travaille ici.

## Forth face à Lisp et Smalltalk

Les trois sont des systèmes vivants : un REPL, un langage qui
s'étend lui-même, un petit noyau écrit dans le langage.

| | Lugforth | Lisp | Smalltalk |
|---|---|---|---|
| données | cellules brutes, flottants à part | listes, symboles, GC | objets, classes |
| syntaxe | postfixée, pile explicite | préfixée, parenthèses | messages |
| mémoire | à la main (`allot`) | automatique | automatique |
| environnement | modeste (`ed`, `writhdeck`, console SDL2, `ui`) | riche | le plus riche (navigateur, inspecteur) |
| état sauvé | fichiers source (`include`) | source ou image | l'image entière |

Ce qui distingue Lugforth : il est proche de la machine (appels C,
SDL2, OpenGL), un noyau d'une dizaine de primitives suffit
(`ports/tiny`), donc il va partout (POSIX, Windows, web, GBA, EFI,
ESP32). Le prix est l'abstraction : un arbre ou une liste s'écrit à la
main, et une erreur de pile est silencieuse là où Lisp et Smalltalk
lèvent une erreur.

## Écrire du Forth avec un LLM

Un LLM enlève le fastidieux (tables, profils, code répété) et les mots
courts se testent facilement au REPL. Il n'enlève pas les erreurs
silencieuses, qui sont celles qu'il fait le plus : elles paraissent
justes à la lecture. Rencontrées le 19/12/2026 :

- un `swap` en trop après `s>f` : la première valeur était absurde,
  les suivantes justes, et tout le maillage était invisible ;
- un `value moved` qui cachait le `moved` différé d'un fichier inclus :
  la couche de jeu lançait -1 après le premier coup, sans autre message ;
- une variable nommée `cr` qui cachait `cr` ;
- un tampon de maillage trop petit (20000 sommets) : le camp noir était
  coupé sans erreur, la garde de `tri-out` revient simplement ;
- `{: j :}` dans une boucle `do`, et un commentaire `( ... (x) ... )`
  fermé au `)` intérieur.

Il existe peu de données d'entraînement sur ueForth ou Lugforth : le
modèle doit s'appuyer sur `CLAUDE.md` et `PITFALLS.md`, pas sur sa
mémoire. Dix mots à la suite se simulent mal « de tête ».

Ce qui fait que ça marche :

1. des tests qui s'exécutent d'un coup (`chess_tests.fs`, perft), ils
   attrapent ce que la relecture rate ;
2. exécuter et regarder : `depth` et `fdepth` après un mot, un rendu
   sous Xvfb, des captures (sans cela, une page blanche aurait été
   livrée) ;
3. un préfixe sur chaque mot d'un exemple (`qa3-`, `ch3-`), qui met fin
   à la classe d'erreurs « mot caché » (pas de nom générique, le sujet
   d'abord) ;
4. un commentaire de pile `( n -- f )` sur chaque mot, comparé au
   corps ;
5. des mots courts, essayés un par un.

La boucle qui marche : écrire, exécuter, regarder. L'avis du modèle à
qui l'on a demandé « un autre langage ? » : Rust ou TypeScript pour un
projet neuf sans besoin de portabilité (le compilateur signale
l'erreur), Forth pour celui-ci, dont le but est de faire tourner Forth
partout.

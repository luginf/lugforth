# eForth de chochain: points forts, points faibles, ce qu'on peut en retirer

*Note en français seulement.*

Notes du 2026-12-01, prises sur la branche `master` de
[github.com/chochain/eforth](https://github.com/chochain/eforth)
(dernier commit le 2026-11-15, version 5), en lisant les sources sans
les compiler. Auteur: Chochain Lee, qui a travaillé avec le Dr C. H.
Ting sur ses derniers eForth (ceForth, esp32forth, ooeForth, jeForth)
jusqu'à son décès. Licence MIT.

## Les documents du Dr Ting

Le dépôt garde, dans `docs/`, les textes de référence de la lignée
eForth, lisibles en ligne:

- [eForth and Zen](https://chochain.github.io/eforth/docs/eForthAndZen.pdf):
  la genèse d'eForth (Bill Muench, puis le Dr Ting), le modèle à
  quelques primitives et le reste en Forth;
- [eForth Overview v5](https://chochain.github.io/eforth/docs/eForthOverviewv5.pdf):
  le tour d'ensemble du système;
- [ceForth 4.03](https://chochain.github.io/eforth/docs/ceforth_403.pdf):
  le ceForth en C++ du Dr Ting et de Chochain Lee, présenté au Forth2020;
- l'histoire des versions (`orig/README.md`, et
  [la page des sources](https://chochain.github.io/eforth/orig/index.html)):
  ceForth 1.0 (2009) à 4.10 (2024), « Forth without Forth ».

## Points forts

- **Pédagogique**: environ 800 lignes de C++ commentées dans la
  version 4.2, un dictionnaire qui est un tableau d'objets `Code`
  (nom, lambda pour une primitive, tableau de paramètres pour un mot
  composé). On lit l'interpréteur interne et l'externe en une page.
- **Portable**: Linux, macOS, Windows (Visual Studio), WASM
  (Emscripten), ESP32 (Arduino), avec le même code.
- **Multitâche vrai** (v5, `DO_MULTITASK`): une réserve de VM sur
  pthreads, chacune avec ses piles, et des mots pour se parler:
  `task start join rank`, `send recv pull`, `lock unlock`, `clock`.
  Le passage de messages évite la plupart des verrous.
- **Des leçons**: `tests/demo/1_hello.fs` à `18_does.fs`, les exemples
  d'apprentissage du Dr Ting, plus ChaCha20 et une FFT, en parallèle.

## Points faibles

- **Pas de mémoire linéaire**: chaque mot a son propre tableau de
  paramètres; `narr 2 cells +` ne donne pas une adresse (il faut le mot
  `th`). Un programme Forth ordinaire qui fait `here`, `allot`, `move`
  ne marche pas.
- **Loin du standard**: environ 150 mots, pas de vocabulaires, pas de
  `s"`, de fichiers (sauf `include`), de locales, de `catch`; boucles
  `for next`; sensible à la casse par défaut.
- Pas de bibliothèques (graphisme, son, réseau en dehors du serveur web
  de l'ESP32).

## Ce qu'on en a retiré

1. **Les messages entre fils** (2026-12-01): le vocabulaire `threads`
   de `ports/posix/pthreads.fs` (`thread join me send recv recv? lock
   unlock`), écrit à neuf sur nos pthreads. Le vieux `pthreads.fs`
   d'uEforth n'était plus chargé et plantait (il datait d'avant la pile
   flottante). Limite qui reste: le gestionnaire de `catch` est une
   seule variable pour tous les fils (`handler` de `common/boot.fs`),
   donc un fil ne doit pas lever d'erreur. Le rendre propre à chaque fil
   demanderait un `__thread` dans le noyau C et un `handler` primitif
   sur tous les ports (le web compris).
2. **Les leçons du Dr Ting**, réécrites en Forth standard dans
   `examples/lessons/` (testées avec les seuls mots du standard).
3. Ces liens.

Pas repris: le dictionnaire en tableau d'objets (incompatible avec la
mémoire linéaire de Forth 2012), les `for next` et `th`.

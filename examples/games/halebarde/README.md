# Halebarde et Gonfanon

A two player strategy game after the board game of Éric Forgeot, against
the computer. A new version, from scratch, of the game first written in
Python (pyhalebarde): no code and no picture of it is reused.

    lugforth examples/games/halebarde/ui_halebarde.fs

A window of the `ui` words (IUP on Linux and Windows, or the native
library on Haiku). Its texts are in English, or in French, chosen at
the end of the menu View (Affichage), kept for the next time. At first
you play white against the computer. The menu Game gives you either
side, two players, or the computer against itself (with a pause); Level
gives each side of the computer its level (1 to 5), Variants the rule of a turn.

The menu View draws the pieces as pictures or with the symbols of
the first board (soldier a cross, archer a cross between two bars,
watchman a square with a double mark), and the battlefield alone, in its
corridor of one square that no piece enters, or the whole board with both
camps, the reserves on their squares. This changes the drawing only. The
symbols and the whole board follow
<http://anamnese.online.fr/site2/divers/Halebarde_Gonfanon_export.svg>,
drawn again with the words of `ui`.

A watchman that has entered the enemy camp is drawn in grey beside the
column where it entered (after O for white, before A for black), on its
row. The row numbers and column letters can be hidden.

Soldiers and archers removed for good are shown in grey: beside the
reserve with their number, or on the whole board on their squares of the
camp, where they cannot be taken.

With SDL2 alone (no `ui` library), the same game, menus, keys and
settings:

    lugforth examples/games/halebarde/gfx_halebarde.fs

Its font has no accents and only capitals. Esc closes a menu or the
rules, then quits.

## Rules, as played here

The field is 15 columns (A to O) by 6 rows. Each side has 4 soldiers,
2 archers and 4 watchmen (guetteurs), first in reserve. White enters on
column A, black on column O. The aim: 4 watchmen onto the other side's
column, where they enter its camp.

First turn of a side: up to 6 entries. Then, as chosen in the menu
Variants (`turn-rule` in the engine), a piece acting once a turn at
most:

| rule | a turn |
|---|---|
| 0 | 2 pieces of two kinds |
| 1 | 3 pieces, one of each kind |
| 2 (at first) | every piece of one kind |
| 3 | every piece of two kinds: the rules as first written |

For rules 0 and 1, a side that has lost all its soldiers or all its
archers may use two pieces of one kind. The menu also gives both rules
"any": the same numbers of pieces, of any kinds, from the start.
An action is an entry, a move or an attack. A turn may end early.

| piece | moves | attacks |
|---|---|---|
| soldier | 3 points in 8 directions, plain to hill costs 2 | takes the place of a soldier or archer; of a watchman only if another piece of its side, of any kind, stands next to it |
| archer | 2 squares straight or 1 diagonally | from a hill only, same squares, without moving, over anything |
| watchman | 2 steps, plain only | none |

One goes through friends, not through enemies. A soldier or an archer hit
is out for good; a watchman goes back to reserve.

### The sources

The [rules as first written]
(http://anamnese.online.fr/site2/index.php?page=halebarde_et_gonfanon),
under the zlib/libpng licence, give rule 3, and so did the first
pyhalebarde. Its later versions came down to 2 actions. In this version
an archer moving 2 squares does not jump over an enemy (pyhalebarde
does).

## Files

| file | what |
|---|---|
| `halebarde.fs` | the rules and the computer player, standard Forth |
| `halebarde_play.fs` | a game by pointing: selection, take back, the computer's turn |
| `ui_halebarde.fs` | the window |
| `gfx_halebarde.fs` | the same with SDL2: the few `ui` words the window uses, said with `gfx` |
| `halebarde_tests.fs` | `lugforth halebarde_tests.fs` ends with PASS |
| `halebarde_selfplay.fs` | the computer against itself: levels, variants |

## The computer

Its first turn is drawn at random: 32 openings with at most 2 watchmen,
judged with a large random part, the best liked played. After that it
looks at every pair of actions (rule 0) or builds its turn action by
action, and judges the position: watchmen in the camp and how far
the others are by the plain, fighters kept, archers on hills, fighters
near the enemy watchmen. A watchman the other side could hurt next turn
counts for little more than one in reserve.

| level | looks at |
|---|---|
| 1 | its turn, with a large random part |
| 2 | its turn |
| 3 (at first) | its best turns and the reply of the other side |
| 4 | the same, then its own best turn after each of the best replies (three turns deep) |
| 5 | the same with more turns kept at each step, and slower |

Turns of more than 2 actions are built action by action, keeping only
the best beginnings, so a turn that needs a dull first step to pay can
be missed.

Matches under rule 2 on 2026-12-16, "turns" counting both sides, "none"
the games without a winner after 160 turns:

| white level | black level | games | white | black | none | turns a game |
|---|---|---|---|---|---|---|
| 2 | 2 | 100 | 44 | 54 | 2 | 43 |
| 3 | 3 | 40 | 15 | 23 | 2 | 52 |
| 3 | 2 | 20 | 13 | 7 | 0 | 42 |
| 2 | 3 | 20 | 4 | 15 | 1 | 46 |

Levels 4 and 5 (2026-12-20), rule 2, 10 games with each colour (white
moves first and wins less): level 4 won 12 games of 20 against level 3
(and 1 draw), level 5 won 12 of 20 against level 4. Those are few games
(about 11 points either way), so they say "a little better", not how
much. A first try that only widened the search of level 3 (more turns
kept, a wider reply) won no more than level 3 (8 of 20 for level 4, 4
of 10 as white for level 5): the judgement of a position, not the width,
was the limit, so the levels 4 and 5 look one turn further. A turn of
level 5 takes a few seconds on a PC (the web build is slower).

Level 3 wins 28 games of 40 against level 2. At equal level neither side
is far ahead, black a little.

## The other rules

They were compared before the watchmen could support an attack and
before the computer learnt to see a threatened watchman, so those figures
no longer stand as they are: rule 3 (every piece of two kinds) then gave
white, who moves first, 40 wins of 40 at level 3; rule 1 left many games
without a winner. Rules 0, 1 and 3 have not been measured since.

## Measuring the rules

To change a rule and see what it does, set the constants and load the
self play tool:

    20 constant games-to-play  3 constant white-level  3 constant black-level
    2 constant rule     \ 0 to 3
    1 constant twin     \ two pieces of one kind always allowed
    include examples/games/halebarde/halebarde_selfplay.fs

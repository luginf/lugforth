# Les eForth de forth.org: les portages historiques

*Note en français seulement.*

Notes du 2026-12-01, prises sur la page
[www.forth.org/eforth.html](https://www.forth.org/eforth.html) du Forth
Interest Group (mise à jour en 2009). Les archives (`.zip`, parfois
`.arc`, `.lzh`) sont sous `https://www.forth.org/library/eforth_SOC/eforth_SOC_source/`.
Seule la page a été lue: les archives n'ont été ni téléchargées ni
ouvertes.

La page dit de la collection qu'elle a été « placed in the public domain
by the eForth Group », pour encourager l'étude du modèle eForth. Il
faudra vérifier le texte de chaque archive avant d'en reprendre quoi que
ce soit.

## L'histoire, d'après la page

eForth vient de Bill Muench: un Forth métacompilé dont le but était la
portabilité, avec une trentaine de routines très simples en code
machine, écrites à la main, puis le reste en Forth. Le Dr C. H. Ting a
voulu en faire le nouveau FIG-Forth, à diffuser et à enseigner dans son
« Firmware Engineering Workshop »; à sa demande, Bill Muench l'a écrit
en MASM pour produire un listing comme celui de FIG-Forth. Le modèle a
ensuite été porté sur beaucoup de processeurs, puis réécrit en C
(ceForth, voir [eforth_chochain_fr.md](eforth_chochain_fr.md)).

## Ce que la page propose

**eForth 1** (le modèle de la version 1), dossier
`eForth1/`:

| archive | cible | auteur |
|---|---|---|
| `eforth86` | PC sous DOS, le modèle d'origine | Bill Muench et C. H. Ting |
| `386ef402` | 80x86 en mode protégé | C. H. Ting |
| `eforth32` | PC en mode 32 bits | Rick VanNorman |
| `68eforth`, `68se4th` | 68000 et 68HC11 (le second en sous-routines) | Richard Haskell |
| `HC11e4th`, `e4th6811` | 68HC11 | Karl Lunt; Wolfgang Schemmert |
| `eforth16` | 68HC16 | Pete Zawasky |
| `z80efort` | Z80 | Ken Chen |
| `eforth51`, `e4th8051` | 8051 | C. H. Ting; Wolfgang Schemmert |
| `eforth98` | 8096/8098 | Kezhong Ting |
| `efppc` | PowerPC | C. H. Ting |
| `eforthmp` | MIPS | C. H. Ting |
| `eforth17` | PIC 17C42 | C. H. Ting |
| `eforth78` | NEC 78C10 | John Talbert |
| `eforth56` | DSP Motorola 56002 | Dave Taliaferro |
| `eforthh8` | Hitachi H8/532 | Bernie Mentink |
| `transpef` | Transputer | Bob Barr |
| `eforthjv` | Java | Michael A. Losh |

**eForth 2** (en sous-routines, avec l'assembleur natif de chaque
processeur, tout par C. H. Ting), dossier `eForth2/`: `51se22e` (8051),
`6805ef13` (6805), `6812ef` (68HC12), `ef2181` (DSP Analog Devices
AD2181), `eforth86` (PC sous DOS, 32 bits), `eforthxa` (Philips 80C51XA),
et `workshop` (les leçons du Firmware Engineering Workshop).

**Processeurs Forth** (dossier `P-series/`): les puces MuP21 (`p21-4th`
de Jeff Fox, `p21ef208` de C. H. Ting) et les processeurs P8, P16 et P24
de C. H. Ting pour FPGA Xilinx (schémas ou VHDL), avec le manuel du P24.

**Textes d'apprentissage**: `zenforth` (eForth and Zen), `zen` (la
traduction anglaise du Sûtra de l'Estrade), `1course` à `3course` (cours
de C. H. Ting: général, entrées-sorties, système), `4course` (cours
universitaire de Richard Haskell), *Inside F83* (en PDF:
`f83/InsideF83.zip`), *Systems Guide to figForth* (`figforth/guide.ZIP`,
et le chapitre 7 en texte: `library/ch7_1st_ed.txt`).

**Autres Forth**: F-PC (Tom Zimmer et Robert Smith, avec ses manuels et
le compilateur croisé `tcom25`), F83 (Henry Laxen et Mike Perry, pour
CP/M 8080 et 68000 et pour MS-DOS), FIG-Forth (8086, 8088, PDP-11), et
le manuel de Win32Forth par C. H. Ting.

## Ce qu'on peut en retirer

1. **Le portage 68000** (`68eforth`, `68se4th`), pour l'idée d'un
   portage sur Atari ST ou Amiga notée dans `docs/en/dev/IDEAS.md`: on y
   voit comment un Forth complet tient avec une trentaine de primitives
   en assembleur 68000. Notre noyau, lui, reste en C (GCC pour 68000).
2. **`eforth86` et `386ef402`**, à comparer à notre port DOS
   (`ports/dos`, DJGPP): même machine, modèle opposé (assembleur à la
   main contre C).
3. **Les cours de C. H. Ting** (`1course` à `3course`, `workshop`) et
   *Inside F83*, pour d'autres leçons dans `examples/lessons/` si leur
   licence le permet.
4. Pas pour le noyau: ces eForth sont 16 ou 32 bits, en assembleur,
   loin de Forth 2012.

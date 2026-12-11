#!/bin/sh
# Copyright 2026 Luginfo10
#
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.

# docs/lugforth_manual.pdf: every Markdown file of docs/en (not docs/pages, which is the
# website) in one PDF, with pandoc and xelatex. --fr: docs/lugforth_manuel.pdf from docs/fr,
# with the list of the words of docs/en/WORDS.md under French titles.
# Usage: sh tools/make_pdf.sh [--fr] [output.pdf]
set -eu

fr=
if [ "${1:-}" = --fr ]; then fr=1; shift; fi
root=$(cd "$(dirname "$0")/.." && pwd)
docs=$root/docs
if [ -n "$fr" ]; then out=${1:-$docs/lugforth_manuel.pdf}; title='Manuel de Lugforth'
else out=${1:-$docs/lugforth_manual.pdf}; title='Lugforth manual'; fi
case $out in /*) ;; *) out=$PWD/$out ;; esac
version=$(sed -n "s/.*version='\([0-9.]*\)'.*/\1/p" "$root/BUILD" | head -n 1)
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

order='MANUAL GFX GFX-words GFX-web UI GL WORDS PRIMITIVES'
dev='README ARCHITECTURE FEATURES PORTS ABC PITFALLS IDEAS'   # ABC: French only

# The list of the words in French: the titles and a short introduction. The tables stay as
# they are, their descriptions come from English sources (as on the French website).
words_fr() {
  cat <<'FIN'
# Les mots de Lugforth

La référence de tous les mots, tels que les interpréteurs les énumèrent.
**Les descriptions sont en anglais.** Colonnes : **Word** le mot,
**Stack** son effet sur la pile, **What it does** ce qu'il fait, **P**
version Linux, **W** version web, **Layer** sa couche sous Linux. Les
mots graphiques, de fenêtres et OpenGL ont leurs propres chapitres.

FIN
  sed -n '/^## The `forth` vocabulary/,$p' "$docs/en/WORDS.md" | sed \
    -e 's/^## The `\(.*\)` vocabulary (Linux)$/## Le vocabulaire `\1` (Linux)/' \
    -e 's/^## The `\(.*\)` vocabulary (web only)$/## Le vocabulaire `\1` (web seulement)/' \
    -e 's/^## The `forth` vocabulary$/## Le vocabulaire `forth`/' \
    -e 's/^\([0-9][0-9]*\) words\. .*$/\1 mots./'
}

# The primitives in French: the same, under French titles.
prims_fr() {
  cat <<'FIN'
# Les primitives, en C et en Forth

Une primitive est un mot que le processeur exécute en code machine,
compilé depuis du C. Pour beaucoup d'entre elles il y a aussi une
version écrite en Forth, qui dit ce que fait le mot avec des mots plus
simples. Les deux donnent les mêmes résultats
(`common/primitives_tests.fs`). Lugforth exécute celle en C (le web
celle en Forth pour les mots des en-têtes, `DO` et les boucles).

Dans le code C, `tos` est le sommet de la pile de données, `sp` pointe
sur la cellule en dessous, `rp` sur le sommet de la pile de retour, `fp`
sur celui de la pile flottante, `ip` sur le prochain mot à exécuter. `DUP` empile une copie de `tos`, `DROP`
le dépile, `NIP` retire la cellule qui est dessous.

FIN
  sed -n '/^## /,$p' "$docs/en/PRIMITIVES.md" | sed \
    -e 's/^## The kernel: no operation$/## Le noyau : ne rien faire/' \
    -e 's/^## Tests and arithmetic$/## Tests et calcul/' \
    -e 's/^## Bits$/## Bits/' \
    -e 's/^## The data stack$/## La pile de données/' \
    -e 's/^## Reading and writing memory$/## Lire et écrire la mémoire/' \
    -e 's/^## The stack pointers and the return stack$/## Les pointeurs de pile et la pile de retour/' \
    -e 's/^## Running code: jumps, loops, literals$/## Exécuter le code : sauts, boucles, littéraux/' \
    -e 's/^## Cells and words of the dictionary$/## Cellules et mots du dictionnaire/' \
    -e "s/^## The interpreter and the defining words$/## L'interpréteur et les mots de définition/" \
    -e 's/^## Small numbers$/## Petits nombres/' \
    -e 's/^## Stack and arithmetic$/## Pile et calcul/' \
    -e 's/^## Comparisons.*$/## Comparaisons : -1 pour vrai, 0 pour faux/' \
    -e 's/^## Characters$/## Caractères/' \
    -e 's/^## Increments, doubles and halves$/## Incréments, doubles et moitiés/' \
    -e 's/^## Memory and cells$/## Mémoire et cellules/' \
    -e 's/^## Pairs$/## Paires/' \
    -e 's/^## Blocks of memory$/## Blocs de mémoire/' \
    -e 's/^## Minimum, maximum, absolute value$/## Minimum, maximum, valeur absolue/' \
    -e 's/^## The compiler$/## Le compilateur/' \
    -e 's/^## The system area.*$/## La zone système/' \
    -e 's/^## The vocabulary and the latest word$/## Le vocabulaire et le dernier mot/' \
    -e 's/^## Compile state$/## État de compilation/' \
    -e 's/^## The headers of the words$/## Les en-têtes des mots/' \
    -e 's/^## Alignment and 32-bit fill$/## Alignement et remplissage 32 bits/' \
    -e 's/^## DO and the loops$/## DO et les boucles/' \
    -e 's/^## Floating point: stack and memory$/## Flottants : pile et mémoire/' \
    -e 's/^## Floating point: comparisons and arithmetic$/## Flottants : comparaisons et calcul/' \
    -e 's/^## Floating point: sizes$/## Flottants : tailles/' \
    -e 's/^## Floating point: functions$/## Flottants : fonctions/' \
    -e 's/^Forth:$/Forth :/'
}

# The files, in order, as the arguments of pandoc.
set --
add() { if [ -f "$1" ]; then set_add=$1; else set_add=; fi; }
if [ -n "$fr" ]; then
  words_fr > "$tmp/WORDS_fr.md"
  prims_fr > "$tmp/PRIMITIVES_fr.md"
  for f in $order; do
    case $f in WORDS|PRIMITIVES) add "$tmp/${f}_fr.md" ;; *) add "$docs/fr/${f}_fr.md" ;; esac
    [ -z "$set_add" ] || set -- "$@" "$set_add"
  done
  for f in $dev; do add "$docs/fr/dev/${f}_fr.md"; [ -z "$set_add" ] || set -- "$@" "$set_add"; done
else
  for f in $order; do add "$docs/en/$f.md"; [ -z "$set_add" ] || set -- "$@" "$set_add"; done
  for f in $dev; do add "$docs/en/dev/$f.md"; [ -z "$set_add" ] || set -- "$@" "$set_add"; done
  # then the other notes
  for p in "$docs"/en/dev/*.md; do
    f=$(basename "$p" .md)
    case " $dev " in *" $f "*) ;; *) set -- "$@" "$p" ;; esac
  done
fi

cd "$docs"
pandoc -f gfm --pdf-engine=xelatex --toc --toc-depth=2 -V geometry:margin=2cm \
  -V fontsize=10pt -V 'mainfont=DejaVu Sans' -V 'monofont=DejaVu Sans Mono' \
  -V colorlinks=true -M "title=$title" -M "subtitle=version $version" -M "date=$(date +%Y-%m-%d)" \
  --resource-path="$docs:$docs/en:$docs/fr" --lua-filter="$root/tools/pdf_tables.lua" \
  -H "$root/tools/pdf_header.tex" -o "$out" "$@"
echo "wrote $out"

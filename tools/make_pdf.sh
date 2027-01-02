#!/bin/sh
# Copyright 2026 Luginfo10
# https://luginf.github.io/lugforth/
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

# docs/lugforth_manual.pdf: the whole manual in one PDF, with pandoc and xelatex: the chapters of docs/CHAPTERS
# (docs/en/NN_NAME.md: the tutorial, the references of the words, the "Under the hood" appendix), in order, from docs/en
# (not docs/pages, the website; not docs/en/dev, the working notes, which stay on GitHub; not the C bindings
# and the primitives: GitHub). --fr: docs/lugforth_manuel.pdf from docs/fr (NN_NAME_fr.md).
# The chapters, not docs/en/MANUAL.md: that file is built from the same chapters (tools/make_manual.fs).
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

# The files, in order, as the arguments of pandoc.
set --
add() { if [ -f "$1" ]; then set_add=$1; else set_add=; fi; }
# the names of docs/CHAPTERS, one a line, # for a comment
names=$(grep -v '^#' "$docs/CHAPTERS" | grep -v '^$')
for f in $names; do
  if [ -n "$fr" ]; then add "$docs/fr/${f}_fr.md"; else add "$docs/en/$f.md"; fi
  [ -z "$set_add" ] || set -- "$@" "$set_add"
done

# the engine: xelatex, else tectonic (the same one, which fetches its packages itself), or PDF_ENGINE
engine=${PDF_ENGINE:-}
if [ -z "$engine" ]; then
  if command -v xelatex >/dev/null; then engine=xelatex
  elif command -v tectonic >/dev/null; then engine=tectonic
  else echo "make_pdf.sh: needs xelatex (texlive-xetex, texlive-latex-extra) or tectonic" >&2; exit 1; fi
fi
if [ -n "$fr" ]; then lang=fr contents='Table des matières'; else lang=en contents=Contents; fi
{
  cat "$root/tools/pdf_header.tex"
  printf '\\newcommand{\\manualtitle}{%s}\n\\newcommand{\\manualversion}{%s}\n\\renewcommand{\\contentsname}{%s}\n' \
    "$title" "$version" "$contents"
  printf '\\newcommand{\\manuallogo}{%s}\n' "$docs/images/lugforth_256.png"
  printf '\\AtBeginDocument{\\hypersetup{pdftitle={%s, %s}}}\n' "$title" "$version"
} > "$tmp/header.tex"

cd "$docs"
# an output named x.tex gives what goes to the engine
pandoc -f gfm --pdf-engine="$engine" --top-level-division=chapter -V documentclass=report \
  -V geometry:a4paper,left=22mm,right=22mm,top=28mm,bottom=24mm,headheight=10mm,headsep=18mm,footskip=11mm \
  -V fontsize=10pt -V 'mainfont=DejaVu Sans Condensed' -V 'monofont=DejaVu Sans Mono' -V monofontoptions=Scale=0.86 \
  -V colorlinks=true -V linkcolor=accent -V urlcolor=accent \
  -M "manual-lang=$lang" -M "manual-date=$(date +%Y-%m-%d)" \
  --resource-path="$docs:$docs/en:$docs/fr" --lua-filter="$root/tools/pdf_hide.lua" --lua-filter="$root/tools/pdf_tables.lua" \
  --lua-filter="$root/tools/pdf_style.lua" -H "$tmp/header.tex" -s -o "$out" "$@"
echo "wrote $out"

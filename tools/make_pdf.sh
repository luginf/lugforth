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

cd "$docs"
pandoc -f gfm --pdf-engine=xelatex --toc --toc-depth=2 -V geometry:margin=2cm \
  -V fontsize=10pt -V 'mainfont=DejaVu Sans' -V 'monofont=DejaVu Sans Mono' \
  -V colorlinks=true -M "title=$title" -M "subtitle=version $version" -M "date=$(date +%Y-%m-%d)" \
  --resource-path="$docs:$docs/en:$docs/fr" --lua-filter="$root/tools/pdf_tables.lua" --lua-filter="$root/tools/pdf_hide.lua" \
  -H "$root/tools/pdf_header.tex" -o "$out" "$@"
echo "wrote $out"

#!/bin/sh
# Makes out/lugforth.lug (or $1): the examples and the launcher
# (examples/main.fs) in one project container, a zip. The files git knows go
# in, and the new ones it does not ignore (no generated sound, picture or binary),
# plus the licence and NOTICE.
#   sh tools/make_examples_lug.sh && out/posix/lugforth out/lugforth.lug
set -e
cd "$(dirname "$0")/.."
out=${1:-out/lugforth.lug}
case $out in /*) ;; *) out=$PWD/$out ;; esac
mkdir -p "$(dirname "$out")"
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
git ls-files --cached --others --exclude-standard examples | grep -vE '^examples/(bench/|Makefile$)' |
while IFS= read -r f; do
  [ -f "$f" ] || continue
  d=$tmp/${f#examples/}
  mkdir -p "$(dirname "$d")"
  cp "$f" "$d"
done
# the launcher and its list, committed or not
cp examples/main.fs examples/catalogue*.fs examples/menu_gfx.fs examples/catalogue.txt "$tmp"/
cp LICENSE NOTICE "$tmp"/
# the manual, for help NAME (lib/help.fs)
mkdir -p "$tmp"/docs
cp docs/en/MANUAL.md docs/fr/MANUAL_fr.md "$tmp"/docs/
# the picture of the container: icon.png at its root
cp docs/images/lugforth_logo.png "$tmp"/icon.png
# each file the catalogue names must be there (the paths of field 2, field 5)
missing=$(grep -E '^[a-z]+\|' "$tmp"/catalogue.txt | awk -F'|' '{ print $2; print $5 }' |
  tr ' ' '\n' | grep . |
  while IFS= read -r p; do [ -f "$tmp/$p" ] || echo "$p"; done)
if [ -n "$missing" ]; then
  echo "in catalogue.txt but not in the bundle:" >&2
  echo "$missing" >&2
  exit 1
fi
rm -f "$out"
(cd "$tmp" && zip -X -q -r "$out" .)
echo "wrote $out ($(wc -c <"$out") bytes)"

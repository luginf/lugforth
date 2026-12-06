#!/bin/sh
# Kept as a reference: tools/lib_zip_test.fs (standard Forth) replaced it.
# Usage: lib_zip_test.sh out/posix/lugforth   (from the root of the sources)
# lib-needs finds httpd.fs in lugforth-lib.zip beside a copy of lugforth, in a zip glued to the
# copy (attic/tools/pack_lib.py), in a zip made by zip(1), far from any lib/ folder; and says so
# when a name is nowhere.
set -e
EXE=$(cd "$(dirname "$1")" && pwd)/$(basename "$1")
SRC=$(cd "$(dirname "$0")/../.." && pwd)
T=$(mktemp -d)
trap 'rm -rf "$T"' EXIT
mkdir "$T/a" "$T/b"
cp "$EXE" "$T/a/lugforth"
python3 "$SRC/attic/tools/pack_lib.py" "$T/a/lugforth-lib.zip" > /dev/null
python3 "$SRC/attic/tools/pack_lib.py" "$T/b/lugforth-full" --glue "$EXE" > /dev/null
cat > "$T/t.fs" <<'FS'
lib-needs httpd.fs
lib-needs httpd.fs
[defined] httpd [if] .( zip-ok ) [then] cr
FS
if command -v zip > /dev/null; then   # a zip made by zip(1): deflated, with the folder lib/ in the names
  mkdir "$T/c"; cp "$EXE" "$T/c/lugforth"
  (cd "$SRC" && zip -q -r "$T/c/lugforth-lib.zip" lib)
  (cd /tmp && timeout 30 "$T/c/lugforth" "$T/t.fs" < /dev/null 2>&1) | grep -q zip-ok || { echo "FAIL deflated"; exit 1; }
  echo "ok deflated"
fi
echo "lib-needs nothere.fs bye" > "$T/n.fs"
unset LUGFORTH_LIB LUGFORTH_EXAMPLES
for x in a/lugforth b/lugforth-full; do
  (cd /tmp && timeout 30 "$T/$x" "$T/t.fs" < /dev/null 2>&1) | grep -q zip-ok || { echo "FAIL $x"; exit 1; }
  echo "ok $x"
done
(cd /tmp && timeout 30 "$T/a/lugforth" "$T/n.fs" < /dev/null 2>&1 | grep -q "lib: no nothere.fs") || { echo "FAIL missing"; exit 1; }
echo "ok missing"

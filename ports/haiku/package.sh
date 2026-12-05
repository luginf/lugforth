#!/bin/sh
# Haiku only: out/haiku/lugforth-VERSION-1-x86_64.hpkg, from out/posix/lugforth
# (ninja posix) and out/haiku/liblughaiku.so (make -C ports/haiku package does both
# steps after the first). IUP=1 adds out/iup/liblugiup.so (make -C ports/iup) and its
# licenses, chosen at run time with LUGFORTH_UI. REVISION=2: a new package of the same
# version. Nothing is installed or published.
set -e
cd "$(dirname "$0")/../.."
[ "$(uname -s)" = Haiku ] || { echo "package.sh: run it on Haiku" >&2; exit 1; }
[ -x out/posix/lugforth ] || { echo "package.sh: first: ninja posix" >&2; exit 1; }

version=$(sed -n "s/^ *version='\([0-9.]*\)',.*/\1/p" BUILD)
[ -n "$version" ] || { echo "package.sh: no version in BUILD" >&2; exit 1; }
root=out/haiku/package
revision=${REVISION:-1}
out=out/haiku/lugforth-$version-$revision-x86_64.hpkg
rm -rf $root $out
mkdir -p $root/bin $root/lib $root/apps $root/data/deskbar/menu/Applications \
  $root/data/lugforth $root/documentation/packages/lugforth

cp out/posix/lugforth $root/bin/
cp out/haiku/liblughaiku.so $root/lib/
cp LICENSE NOTICE README.md docs/en/MANUAL.md docs/en/WORDS.md docs/en/UI.md \
  docs/fr/MANUAL_fr.md docs/fr/UI_fr.md $root/documentation/packages/lugforth/
sh tools/release_examples.sh $root/data/lugforth/examples
sh tools/release_lib.sh $root/data/lugforth/lib
if [ "$IUP" = 1 ]; then
  cp out/iup/liblugiup.so $root/lib/
  cp out/iup/src/LICENSE $root/documentation/packages/lugforth/IUP-GO-LICENSE
  cp out/iup/src/iup/external/COPYRIGHT $root/documentation/packages/lugforth/IUP-COPYRIGHT
fi

# the console window, from the Deskbar menu, its Examples menu on the installed ones
cat > $root/apps/Lugforth <<'LAUNCH'
#!/bin/sh
for d in "$HOME/config/data" /boot/system/data; do
  if [ -z "$LUGFORTH_EXAMPLES" ] && [ -d "$d/lugforth/examples" ]; then
    export LUGFORTH_EXAMPLES="$d/lugforth/examples"
  fi
done
cd "$HOME"
# No exec below: the roster registers the Deskbar entry as the program of this script,
# and a window program that takes its place waits for ever to be told it is ready
# (nothing on the screen). A new team has no such registration.
# SDL2 is not required by the package: say what is missing, the Deskbar shows no output
sdl=
for d in /boot/system/lib /boot/system/non-packaged/lib "$HOME/config/lib" "$HOME/config/non-packaged/lib"; do
  [ -e "$d/libSDL2-2.0.so.0" ] && sdl=yes
done
if [ -z "$sdl" ]; then
  alert "The Lugforth window needs SDL2. In a Terminal:
pkgman install libsdl2 sdl2_ttf sdl2_image sdl2_mixer

lugforth also works in the Terminal, without it." OK </dev/null >/dev/null 2>&1 &
  exit 0
fi
lugforth --gui </dev/null >/dev/null 2>&1 &
LAUNCH
chmod 755 $root/apps/Lugforth
ln -s ../../../../apps/Lugforth $root/data/deskbar/menu/Applications/Lugforth

# the icon (tools/make_logos.fs): of the menu entry, and of the program while it runs
for f in $root/apps/Lugforth $root/bin/lugforth; do
  addattr -f ports/haiku/lugforth.hvif -t "'VICN'" BEOS:ICON $f
done

cat > $root/.PackageInfo <<INFO
name		lugforth
version		$version-$revision
architecture	x86_64
summary		"A small Forth with editors, graphics, sound and native windows"
description	"Lugforth is a 64 bit Forth, a fork of ueForth: terminal and console
window, the editors ed and writhdeck, SDL2 graphics and sound, windows made with
the ui words, and many examples (in data/lugforth/examples).

Lugforth works in the Terminal as it is. For its window, the graphics, the
fonts, the pictures and the sound, add SDL2:
pkgman install libsdl2 sdl2_ttf sdl2_image sdl2_mixer"
packager	"Luginfo10"
vendor		"Luginfo10"
copyrights {
	"2021 Bradley D. Nelson"
	"2026 Luginfo10"
}
licenses {
	"Apache v2"
}
urls {
	"https://github.com/luginf/lugforth"
}
provides {
	lugforth = $version-$revision
	cmd:lugforth = $version-$revision
}
requires {
	haiku
	lib:libgcc_s
	lib:libstdc++
}
INFO

package create -q -C $root $out
echo "$out"

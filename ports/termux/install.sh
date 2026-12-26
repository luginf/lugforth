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

# Builds the terminal Lugforth inside Termux (Android) and puts it in
# $PREFIX/bin, so that `lugforth` runs from any folder. From a git clone of
# the repository (the build reads the revision with git):
#
#   pkg install git && git clone https://github.com/luginf/lugforth
#   sh lugforth/ports/termux/install.sh          # build and install
#   sh lugforth/ports/termux/install.sh --test   # also run the tests (ninja posix)
#
# It installs what is missing (clang, python, ninja), runs configure.py, which
# sees Termux and builds with clang as a position independent executable, the
# only kind Android runs. See ports/termux/README.md.

set -e

case "$TERMUX_VERSION$PREFIX" in
  *com.termux*|[0-9]*) ;;
  *) echo "This is for Termux (Android); elsewhere: python3 configure.py && ninja posix" >&2
     exit 1 ;;
esac

# true when the lugforth of Termux belongs to a package (pkg install lugforth): dpkg, or pacman
packaged() {
  dpkg -S "$PREFIX/bin/lugforth" >/dev/null 2>&1 || pacman -Qo "$PREFIX/bin/lugforth" >/dev/null 2>&1
}
if packaged; then
  echo "The lugforth of this Termux is a package; nothing was changed." >&2
  echo "To build this one in its place: pkg uninstall lugforth, then this script again" >&2
  exit 1
fi

case "$(uname -m)" in
  aarch64|x86_64) ;;
  *) echo "Note: $(uname -m) has 32-bit cells, as the web version." >&2 ;;
esac

need=
for tool in clang:clang python3:python ninja:ninja git:git; do
  command -v "${tool%%:*}" >/dev/null || need="$need ${tool#*:}"
done
if [ -n "$need" ]; then
  echo "Installing$need"
  pkg install -y $need
fi

# A tool newer than the libraries beside it does not start ("CANNOT LINK EXECUTABLE ninja:
# cannot locate symbol..."): a Termux that was not upgraded for long, seen on a Meebook M6.
broken() {
  for tool in clang++ python3 ninja git; do
    "$tool" --version >/dev/null 2>&1 || { echo "$tool"; return; }
  done
}
if [ -n "$(broken)" ]; then
  echo "$(broken) does not start: the packages of Termux are not of the same age. Upgrading them"
  pkg upgrade -y
  if [ -n "$(broken)" ]; then
    echo "$(broken) still does not start:" >&2
    "$(broken)" --version >&2 || true
    echo "Try: termux-change-repo, then pkg upgrade, then this script again" >&2
    exit 1
  fi
fi

cd "$(dirname "$0")/../.."
[ -d .git ] || { echo "Run this from a git clone of lugforth (the build reads the revision with git)" >&2; exit 1; }

python3 configure.py -q
if [ "$1" = "--test" ]; then
  ninja posix
else
  ninja out/posix/lugforth out/posix/lugforth-mini
fi
install -m 755 out/posix/lugforth "$PREFIX/bin/lugforth"
install -m 755 out/posix/lugforth-mini "$PREFIX/bin/lugforth-mini"
sh ports/termux/files.sh "$PREFIX"   # lib/, the games and lugforth-games
# the ui words on the app Termux:GUI; ui looks for this name in the folders of the system
[ -f "$PREFIX/include/zlib.h" ] || pkg install -y zlib
clang -O2 -shared -fPIC -o "$PREFIX/lib/liblugtermux.so" ports/termux/lugtermux.c -lz
# the link of 2026.12.24.6, no longer needed; a real liblugiup.so is left alone
[ "$(readlink "$PREFIX/lib/liblugiup.so")" != liblugtermux.so ] || rm "$PREFIX/lib/liblugiup.so"
echo "Installed: $PREFIX/bin/lugforth (and lugforth-mini). Type lugforth."
echo "The games in windows (they need the app Termux:GUI): lugforth-games"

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

# Installs in Termux the lugforth that the Android app carries (assets/termux of its APK,
# made by ports/android/build_termux.sh): nothing to fetch nor to build. The card "Termux
# version" of the app copies the command, to be pasted in Termux:
#
#   A=/data/app/.../base.apk; unzip -p $A assets/termux/install.sh | sh -s $A && lugforth
#
# Termux can read the APK of another app, as any app. A lugforth already there is
# replaced only by a newer version, so one built from git (install.sh) stays. One that
# belongs to a package (pkg install lugforth) is never replaced: pkg upgrade renews it.
set -e
apk=$1
: "${PREFIX:?This is for Termux}"
case "$(uname -m)" in
  aarch64) abi=arm64-v8a ;;
  armv7*|armv8l) abi=armeabi-v7a ;;
  *) abi=$(uname -m) ;;
esac
version=$(unzip -p "$apk" assets/termux/version)
# the version of the lugforth of Termux: empty when there is none, or when it does not run
here=
if [ -x "$PREFIX/bin/lugforth" ]; then
  here=$("$PREFIX/bin/lugforth" -e info -e bye </dev/null 2>/dev/null |
    sed -n 's/^Lugforth v\([0-9.]*\).*/\1/p' | head -n 1) || here=
fi
newest=$(printf '%s\n%s\n' "$here" "$version" | sort -V | tail -n 1)
if [ -n "$here" ] && [ "$newest" = "$here" ]; then exit 0; fi

# true when the lugforth of Termux belongs to a package (pkg install lugforth): dpkg, or pacman
packaged() {
  dpkg -S "$PREFIX/bin/lugforth" >/dev/null 2>&1 || pacman -Qo "$PREFIX/bin/lugforth" >/dev/null 2>&1
}
if packaged; then
  echo "The lugforth of this Termux is a package${here:+ ($here)}: kept. The app has $version; pkg upgrade renews the package."
  exit 0
fi

new=$PREFIX/tmp/lugforth-new.$$
trap 'rm -rf "$new"' EXIT
mkdir -p "$new"
if ! unzip -p "$apk" "assets/termux/lugforth-$abi.tar" > "$new/lugforth.tar" 2>/dev/null; then
  echo "This app has no lugforth for the processor of this Termux ($abi)." >&2
  echo "Build it: see https://github.com/luginf/lugforth, ports/termux/README.md" >&2
  exit 1
fi
(cd "$new" && tar xf lugforth.tar && rm lugforth.tar)
"$new/bin/lugforth" -e bye </dev/null >/dev/null || {
  echo "The lugforth of the app does not run here; nothing was changed." >&2; exit 1; }
mkdir -p "$PREFIX/bin" "$PREFIX/lib" "$PREFIX/share/lugforth"
rm -rf "$PREFIX/share/lugforth/lib" "$PREFIX/share/lugforth/games"
mv "$new/share/lugforth/lib" "$new/share/lugforth/games" "$PREFIX/share/lugforth/"
mv -f "$new/lib/liblugtermux.so" "$PREFIX/lib/"
mv -f "$new/bin/lugforth-games" "$PREFIX/bin/"
mv -f "$new/bin/lugforth" "$PREFIX/bin/"   # the last one: its version says that all is there
echo "Lugforth $version installed from the app${here:+ (it was $here)}"

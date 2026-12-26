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
# install.sh, install_apk.sh and uninstall.sh leave alone a lugforth that belongs to a
# package. Without a phone: a false $PREFIX, a false APK, false dpkg and pacman that own
# the file named in $OWNED (or nothing). Usage: package_tests.sh folder
set -e
here=$(cd "$(dirname "$0")" && pwd)
rm -rf "$1"; mkdir -p "$1/fake" "$1/apk/assets/termux" "$1/tree/bin" "$1/tree/lib" "$1/tree/share/lugforth/lib" "$1/tree/share/lugforth/games"
T=$(cd "$1" && pwd)
export PREFIX=$T/com.termux/files/usr HOME=$T/home
unset XDG_CONFIG_HOME
for tool in dpkg:DPKG_OWNS pacman:PACMAN_OWNS; do
  printf '#!/bin/sh\n[ -n "$%s" ] && [ "$2" = "$%s" ]\n' "${tool#*:}" "${tool#*:}" > "$T/fake/${tool%%:*}"
done
false_lugforth() { printf '#!/bin/sh\necho "Lugforth v%s - rev test"\n' "$1"; }
false_lugforth 2.0 > "$T/tree/bin/lugforth"
echo games > "$T/tree/bin/lugforth-games"
echo lib > "$T/tree/lib/liblugtermux.so"
chmod 755 "$T"/fake/* "$T"/tree/bin/*
PATH=$T/fake:$PATH
for abi in arm64-v8a armeabi-v7a x86_64; do tar -C "$T/tree" -cf "$T/apk/assets/termux/lugforth-$abi.tar" bin lib share; done
echo 2.0 > "$T/apk/assets/termux/version"
(cd "$T/apk" && zip -q -r ../app.apk assets)

old() {   # a Termux that has lugforth 1.0
  rm -rf "$PREFIX"; mkdir -p "$PREFIX/bin" "$PREFIX/lib" "$PREFIX/tmp" "$PREFIX/share/lugforth/lib"
  false_lugforth 1.0 > "$PREFIX/bin/lugforth"; chmod 755 "$PREFIX/bin/lugforth"
}
bad=0
check() {   # name, expected, found
  if [ "$2" = "$3" ]; then echo "$1 OK"; else echo "$1 FAILED: expected $2, found $3"; bad=1; fi
}
run() { if "$@" > "$T/log" 2>&1; then echo 0; else echo $?; fi; }
version() { [ ! -x "$PREFIX/bin/lugforth" ] || "$PREFIX/bin/lugforth" | sed 's/.* v\([0-9.]*\) .*/\1/'; }

for owner in DPKG_OWNS PACMAN_OWNS; do
  export "$owner=$PREFIX/bin/lugforth"
  old
  check "$owner: the app starts the package" 0 "$(run sh "$here/install_apk.sh" "$T/app.apk")"
  check "$owner: the app keeps it" 1.0 "$(version)"
  check "$owner: the app says it" 1 "$(grep -c 'is a package (1.0): kept' "$T/log")"
  check "$owner: install.sh stops" 1 "$(run sh "$here/install.sh")"
  check "$owner: install.sh says it" 1 "$(grep -c 'pkg uninstall lugforth' "$T/log")"
  check "$owner: uninstall.sh stops" 1 "$(run sh "$here/uninstall.sh")"
  check "$owner: uninstall.sh keeps it" 1.0 "$(version)"
  unset "$owner"
done

old
check "no package: the app installs" 0 "$(run sh "$here/install_apk.sh" "$T/app.apk")"
check "no package: the newer one" 2.0 "$(version)"
check "no package: uninstall.sh" 0 "$(run sh "$here/uninstall.sh")"
check "no package: nothing left" "" "$(cd "$PREFIX" && find . -name '*lug*')"
[ $bad = 0 ] && echo "package_tests: all ok"

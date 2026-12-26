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

# Removes from Termux the lugforth put there by install.sh or by the Android app
# (install_apk.sh): the commands, liblugtermux.so and $PREFIX/share/lugforth. No clone needed:
#
#   sh ports/termux/uninstall.sh
#
# The settings (~/.config/lugforth), the git clone and the packages that install.sh added
# (clang, python, ninja...) stay: they may hold your work, or serve something else.
set -e
case "$PREFIX" in
  */com.termux/*) ;;
  *) echo "This is for Termux (Android)" >&2; exit 1 ;;
esac

# true when the lugforth of Termux belongs to a package (pkg install lugforth): dpkg, or pacman
packaged() {
  dpkg -S "$PREFIX/bin/lugforth" >/dev/null 2>&1 || pacman -Qo "$PREFIX/bin/lugforth" >/dev/null 2>&1
}
if packaged; then
  echo "The lugforth of this Termux is a package; to remove it: pkg uninstall lugforth" >&2
  exit 1
fi

found=
for f in bin/lugforth bin/lugforth-mini bin/lugforth-games lib/liblugtermux.so share/lugforth; do
  [ -e "$PREFIX/$f" ] || continue
  rm -rf "${PREFIX:?}/$f"
  echo "Removed $PREFIX/$f"
  found=1
done
# the link of 2026.12.24.6; a real liblugiup.so is left alone
if [ "$(readlink "$PREFIX/lib/liblugiup.so")" = liblugtermux.so ]; then
  rm "$PREFIX/lib/liblugiup.so"
  echo "Removed $PREFIX/lib/liblugiup.so"
  found=1
fi
[ -n "$found" ] || echo "No lugforth in $PREFIX"

settings=${XDG_CONFIG_HOME:-$HOME/.config}/lugforth
[ ! -d "$settings" ] || echo "Your settings stay in $settings; to remove them too: rm -r \"$settings\""

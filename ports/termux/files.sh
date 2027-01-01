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

# The files that go with lugforth in Termux: lib/ and the games of the command
# lugforth-games, into $1/share/lugforth and $1/bin. Used by install.sh (in Termux) and by
# ports/android/build_termux.sh (the copy that the Android app carries).
#   sh ports/termux/files.sh $PREFIX
set -e
cd "$(dirname "$0")/../.."
to=$1
mkdir -p "$to/bin" "$to/share/lugforth"
rm -rf "$to/share/lugforth/lib"   # lib/ (lib-needs, gfx-tic80): found from bin as ../share/lugforth/lib
sh tools/release_lib.sh "$to/share/lugforth/lib"
mkdir -p "$to/share/doc/lugforth"   # for help NAME
cp docs/en/MANUAL.md docs/fr/MANUAL_fr.md "$to/share/doc/lugforth/"
# lugforth-games: the list of the games made with the ui words; copied, the clone may go
games="$to/share/lugforth/games"
rm -rf "$games"
mkdir -p "$games"
cp examples/games/ui_games.fs examples/games/ui_prefs.fs examples/games/ui_panel.fs examples/games/board_themes.fs "$games"
for game in chess draughts reversi qaranta hexxataxx halebarde pig mortelle ur; do
  cp -r "examples/games/$game" "$games"
done
termux=/data/data/com.termux/files/usr
printf '#!%s/bin/sh\nexec lugforth "%s/share/lugforth/games/ui_games.fs"\n' "$termux" "$termux" > "$to/bin/lugforth-games"
chmod 755 "$to/bin/lugforth-games"

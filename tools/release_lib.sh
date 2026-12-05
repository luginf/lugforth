#!/bin/sh
# Copies lib/ into $1 for a release, without its tests: the libraries that are not built in
# (lib-needs httpd.fs, gfx-tic80...), found by ports/posix/lib_path.fs beside lugforth.
set -e
mkdir -p "$1"
for f in lib/*.fs; do
  case "$f" in *_tests.fs) ;; *) cp "$f" "$1/" ;; esac
done

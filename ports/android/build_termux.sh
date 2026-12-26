#!/bin/bash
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

# The terminal Lugforth for Termux, built with the NDK as ports/termux/install.sh builds it
# on the phone, for the APK to carry: lugforth, liblugtermux.so (the ui words on Termux:GUI),
# lib/ and the games, in lugforth-<abi>.tar, with the version and the script that installs them
# (ports/termux/install_apk.sh).
# Usage: ports/android/build_termux.sh folder [arm64-v8a|x86_64|armeabi-v7a]
# Needs out/gen/posix_boot.h (ninja).
set -e
cd "$(dirname "$0")/../.."
OUT=$1
ABI=${2:-arm64-v8a}
case $ABI in
  arm64-v8a) TRIPLE=aarch64-linux-android ;;
  x86_64)    TRIPLE=x86_64-linux-android ;;
  armeabi-v7a) TRIPLE=armv7a-linux-androideabi ;;
  *) echo "unknown abi $ABI"; exit 1 ;;
esac
API=24
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}
NDK=${ANDROID_NDK_HOME:-$SDK/ndk/$(ls $SDK/ndk | sort -V | tail -1)}
BIN=$NDK/toolchains/llvm/prebuilt/linux-x86_64/bin
[ -f out/gen/posix_boot.h ] || { echo "run ninja first"; exit 1; }
# ui looks for liblugtermux.so by its name: as the binaries of Termux, with its folder in the file
LIBDIR=-Wl,-rpath,/data/data/com.termux/files/usr/lib,--enable-new-dtags,-z,max-page-size=16384
T=out/android/termux-$ABI
rm -rf $T; mkdir -p $T/bin $T/lib "$OUT"
# the flags of configure.py for Termux
$BIN/$TRIPLE$API-clang++ -x c++ -std=c++11 -O2 -fwrapv -w -DLUGFORTH_MINIMAL -fno-exceptions \
  -fno-stack-protector -fomit-frame-pointer -ffunction-sections -fdata-sections -fmerge-all-constants \
  -fPIE -pie -s -Wl,--gc-sections,--build-id=none $LIBDIR -I. -Iout ports/posix/main.c \
  -o $T/bin/lugforth -static-libstdc++ -ldl -lm
$BIN/$TRIPLE$API-clang -O2 -shared -fPIC -s -Wl,--build-id=none $LIBDIR \
  -o $T/lib/liblugtermux.so ports/termux/lugtermux.c -lz
sh ports/termux/files.sh $T
tar -C $T --owner=0 --group=0 --numeric-owner -cf "$OUT/lugforth-$ABI.tar" bin lib share
cp ports/termux/install_apk.sh "$OUT/install.sh"
sed -n "s/.*version='\([0-9.]*\)'.*/\1/p" BUILD | head -1 > "$OUT/version"
ls -l "$OUT"

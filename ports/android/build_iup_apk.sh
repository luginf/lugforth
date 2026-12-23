#!/bin/bash
# The IUP version of lugforth for Android: the `ui` words in native Android widgets
# (buttons, menus, canvas) through the Android driver of IUP (iup-go, the commit of
# ports/iup/Makefile). A separate APK, org.lugforth.iup, beside the WebView/SDL2 one.
#   - lugforth, IUP and its driver, the relay ports/iup/lugiup.c: one libiupapp.so per ABI,
#     built with the NDK only;
#   - the Java part of IUP (with AndroidX) comes compiled in the template APK of iup-go:
#     ports/android/iup/pack.go renames it and adds the libraries and the files. It needs
#     Go (1.26, fetched by go itself), no SDK, gradle or javac.
# At start, IUP copies assets/resources to the files of the app and lugforth runs
# start.fs there (ports/android/iup/start.fs): a list of the ui programs.
# Usage: ports/android/build_iup_apk.sh [abi...]   (default arm64-v8a; also armeabi-v7a x86_64)
# Needs out/gen/posix_boot.h (run ninja). Result: out/android/lugforth-iup.apk
# KEY_PEM=file.pem signs with that key (PEM, key and certificate), else iupkg's debug key.
set -e
cd "$(dirname "$0")/../.."
ABIS=${*:-arm64-v8a}
API=24
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}
NDK=${ANDROID_NDK_HOME:-$SDK/ndk/$(ls $SDK/ndk 2>/dev/null | sort -V | tail -1)}
[ -d "$NDK/toolchains" ] || { echo "no NDK: set ANDROID_NDK_HOME"; exit 1; }
BIN=$NDK/toolchains/llvm/prebuilt/linux-x86_64/bin
[ -f out/gen/posix_boot.h ] || { echo "run ninja first"; exit 1; }
[ -f out/iup/src/.fetched ] || make -C ports/iup ../../out/iup/src/.fetched
IUP=out/iup/src
E=$IUP/iup/external
[ -f $IUP/iup/libs/android/template.apk ] || { echo "no template.apk in $IUP"; exit 1; }
O=out/android/iup

LIBS=
for ABI in $ABIS; do
  case $ABI in
    arm64-v8a) TRIPLE=aarch64-linux-android ;;
    x86_64)    TRIPLE=x86_64-linux-android ;;
    armeabi-v7a) TRIPLE=armv7a-linux-androideabi ;;
    *) echo "unknown abi $ABI"; exit 1 ;;
  esac
  CC=$BIN/$TRIPLE$API-clang
  OBJ=$O/obj/$ABI
  mkdir -p $OBJ
  FLAGS="-Os -fPIC -DIUP_BUILD_LIBRARY -DIUP_USE_ANDROID -I$E/include -I$E/src -I$E/src/android"
  # IUP: the core (its date picker is the driver's) and the Android driver; only what changed
  for c in $E/src/iup_*.c $E/src/iup.c $E/src/android/iupandroid_*.c; do
    case $c in */iup_datepick.c) continue ;; esac
    o=$OBJ/$(basename $c).o
    [ $o -nt $c ] || echo "$CC $FLAGS -w -c $c -o $o"
  done | xargs -r -P"$(nproc)" -I{} sh -c "{}"
  $CC $FLAGS -Wall -Wextra -c ports/iup/lugiup.c -o $OBJ/lugiup.o
  # lugforth, its entry point IupEntryPoint
  $BIN/$TRIPLE$API-clang++ -fPIC -x c++ -std=c++11 -O2 -fwrapv -w -DLUG_ANDROID_IUP \
    -DLUGFORTH_MINIMAL -D__thread= -fno-exceptions -fno-stack-protector -I. -Iout \
    -c ports/android/app/native/main_android.cpp -o $OBJ/main.o
  $BIN/$TRIPLE$API-clang++ -shared -Wl,-soname,libiupapp.so -Wl,-z,max-page-size=16384 \
    $OBJ/*.o -o $OBJ/libiupapp.so -static-libstdc++ -llog -landroid -ljnigraphics -ldl -lm
  $BIN/llvm-strip $OBJ/libiupapp.so
  LIBS="$LIBS $ABI=$PWD/$OBJ/libiupapp.so"
done

# The files: start.fs, the examples that use `ui` (with what they include) and lib/
R=$O/resources
rm -rf $R; mkdir -p $R
cp ports/android/iup/start.fs $R/
cp -R examples $R/examples
(cd $R/examples && rm -rf bench Makefile music/*.sf2 music/*.mid games/*.py)
sh tools/release_lib.sh $R/lib >/dev/null

# The APK, by the packager of iup-go with our pack.go
bash ports/android/make_adaptive_icon.sh $PWD/$IUP/iup/libs/android/template.apk out/android/adaptive.xml
mkdir -p $IUP/cmd/iupkg/lugpack
cp ports/android/iup/pack.go $IUP/cmd/iupkg/lugpack/main.go
LUGVER=$(sed -n "s/.*version='\([0-9.]*\)'.*/\1/p" BUILD | head -1)
(cd $IUP/cmd/iupkg && go run ./lugpack -template ../../iup/libs/android/template.apk \
  -out "$OLDPWD/out/android/lugforth-iup.apk" -version "$LUGVER" \
  -icon "$OLDPWD/ports/android/app/res/drawable-xxxhdpi/ic_launcher.png" \
  -foreground "$OLDPWD/ports/android/app/res/drawable-xxxhdpi/ic_launcher_foreground.png" \
  -adaptive "$OLDPWD/out/android/adaptive.xml" \
  -files "$OLDPWD/$R" ${KEY_PEM:+-sign "$KEY_PEM"} $LIBS)
ls -l out/android/lugforth-iup.apk

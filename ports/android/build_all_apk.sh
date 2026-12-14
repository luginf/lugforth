#!/bin/bash
# One APK with the three versions of lugforth: the web version, the SDL2 version and the IUP
# version (the `ui` words in native Android widgets). The start screen has a card for each.
# It is the IUP APK (ports/android/build_iup_apk.sh: the template of iup-go, with IUP's Java,
# AndroidX and resources) to which the Java of the classic APK (build_apk.sh: classes2.dex),
# its assets (web, examples, lib, forth) and its libraries (SDL2, SDL2_ttf, libmain) are added.
# The manifest is made by aapt2 from ports/android/app/AndroidManifest_all.xml, looking its
# resources up in the template (their ids stay those of the template's resources.arsc).
# Usage: SDL_SRC=/path/to/SDL2-2.32.x ports/android/build_all_apk.sh [abi]  (default arm64-v8a)
# Needs ninja, ninja web, the SDK (build-tools, android-36), the NDK, Go, like the two scripts.
# Result: out/android/lugforth-all.apk, package org.lugforth.app: it replaces the classic APK
# when signed by the same key (the one of out/android/debug.keystore, as build_apk.sh).
set -e
cd "$(dirname "$0")/../.."
ABI=${1:-arm64-v8a}
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}
BT=$(ls -d $SDK/build-tools/* | sort -V | tail -1)
JAR=$(ls -d $SDK/platforms/android-* | sort -V | tail -1)/android.jar
O=out/android; W=$O/apk-$ABI
IUP=out/iup/src
TEMPLATE=$PWD/$IUP/iup/libs/android/template.apk

bash ports/android/build_apk.sh $ABI          # $W: classes.dex, assets, pack/lib; the SDL libraries
bash ports/android/build_iup_apk.sh $ABI      # libiupapp.so and the resources of the IUP version

# the manifest
LUGVER=$(sed -n "s/.*version='\([0-9.]*\)'.*/\1/p" BUILD | head -1)
LUGCODE=$(printf '%s' "$LUGVER" | awk -F. '{printf "%d%02d%02d%02d", $1, $2, $3, $4}')
mkdir -p $O/all
$BT/aapt2 link -o $O/all/manifest.apk -I $JAR -I $TEMPLATE \
  --manifest ports/android/app/AndroidManifest_all.xml --version-name "$LUGVER" \
  --version-code "$LUGCODE" --min-sdk-version 24 --target-sdk-version 35
unzip -p $O/all/manifest.apk AndroidManifest.xml > $O/all/AndroidManifest.xml

# the assets of the classic APK, and the logo of the start screen (no drawable in this APK)
rm -rf $O/all/assets; mkdir -p $O/all/assets
cp -R $W/assets/. $O/all/assets/
cp ports/android/app/res/drawable-xxxhdpi/ic_launcher.png $O/all/assets/logo.png

# the adaptive launcher icon (the launcher shrinks a plain PNG: the logo looked tiny)
bash ports/android/make_adaptive_icon.sh $TEMPLATE $O/all/adaptive.xml

# the key of the classic APK, as a PEM for the packager (KEY_PEM=file.pem picks another)
if [ -z "$KEY_PEM" ]; then
  KS=${KEYSTORE:-$O/debug.keystore}
  KEY_PEM=$PWD/$O/all/key.pem
  keytool -importkeystore -srckeystore $KS -srcstorepass ${KEYSTORE_PASS:-android} \
    -destkeystore $O/all/key.p12 -deststoretype PKCS12 -deststorepass android -noprompt \
    -srcalias ${KEY_ALIAS:-debug} >/dev/null 2>&1 || rm -f $O/all/key.p12
  [ -f $O/all/key.p12 ] || { echo "no key in $KS"; exit 1; }
  openssl pkcs12 -in $O/all/key.p12 -passin pass:android -nodes -out $KEY_PEM 2>/dev/null
  rm -f $O/all/key.p12
fi

# the APK: the template, our manifest, the dex of the Java, the assets, the libraries
mkdir -p $IUP/cmd/iupkg/lugpack
cp ports/android/iup/pack.go $IUP/cmd/iupkg/lugpack/main.go
HERE=$PWD
LIBS="$ABI=$HERE/out/android/iup/obj/$ABI/libiupapp.so"
for l in libSDL2.so libSDL2_ttf.so libmain.so; do LIBS="$LIBS $ABI=$HERE/$W/pack/lib/$ABI/$l"; done
(cd $IUP/cmd/iupkg && go run ./lugpack -template $TEMPLATE -out "$HERE/$O/lugforth-all.apk" \
  -id org.lugforth.app -version "$LUGVER" -manifest "$HERE/$O/all/AndroidManifest.xml" \
  -dex "$HERE/$W/classes.dex" -assets "$HERE/$O/all/assets" -files "$HERE/$O/iup/resources" \
  -icon "$HERE/ports/android/app/res/drawable-xxxhdpi/ic_launcher.png" -foreground "$HERE/ports/android/app/res/drawable-xxxhdpi/ic_launcher_foreground.png" -adaptive "$HERE/$O/all/adaptive.xml" -sign "$KEY_PEM" $LIBS)
ls -l $O/lugforth-all.apk

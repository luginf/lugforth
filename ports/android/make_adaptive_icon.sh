#!/bin/bash
# Compiles ports/android/iup/adaptive_icon.xml to the binary XML that pack.go puts in the APK
# (-adaptive). Its reference to mipmap/ic_launcher gets the id of the template (0x7f0d0000).
# Usage: make_adaptive_icon.sh template.apk out.xml
set -e
cd "$(dirname "$0")/../.."
SDK=${ANDROID_HOME:-$HOME/Android/Sdk}
BT=$(ls -d $SDK/build-tools/* | sort -V | tail -1)
JAR=$(ls -d $SDK/platforms/android-* | sort -V | tail -1)/android.jar
D=$(mktemp -d /tmp/claude/adaptive.XXXXXX 2>/dev/null || { mkdir -p /tmp/claude; mktemp -d /tmp/claude/adaptive.XXXXXX; })
mkdir -p $D/res/xml
cp ports/android/iup/adaptive_icon.xml $D/res/xml/adaptive.xml
echo '<manifest xmlns:android="http://schemas.android.com/apk/res/android" package="x.y"><application/></manifest>' > $D/m.xml
$BT/aapt2 compile --dir $D/res -o $D/r.zip
$BT/aapt2 link -o $D/o.apk -I $JAR -I "$1" --min-sdk-version 26 --manifest $D/m.xml $D/r.zip
unzip -p $D/o.apk res/xml/adaptive.xml > "$2"
rm -rf $D

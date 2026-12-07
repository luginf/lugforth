#!/bin/sh
# Builds out/esp32/cardputer/.pio/build/cardputer/firmware.bin for the Cardputer.
# Run `ninja esp32` first (it generates out/esp32/ESP32forth/ESP32forth.ino).
set -e
root=$(cd "$(dirname "$0")/../../.." && pwd)
dst="$root/out/esp32/cardputer"
mkdir -p "$dst/src"
{ echo '#include <Arduino.h>'; cat "$root/out/esp32/ESP32forth/ESP32forth.ino"; } > "$dst/src/main.cpp"
cp "$root/ports/esp32/cardputer/platformio.ini" "$dst/platformio.ini"
[ -d "$root/out/esp32/ESP32forth/optional" ] && cp -r "$root/out/esp32/ESP32forth/optional" "$dst/src/"
cd "$dst" && pio run
echo "firmware: $dst/.pio/build/cardputer/firmware.bin"

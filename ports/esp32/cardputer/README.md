# Lugforth on the M5Stack Cardputer

First step of the port (2026-12-07): the ESP32 port compiles for the
Cardputer's ESP32-S3 (StampS3, 8 MB flash). **Not tried on a board
yet**; testers are welcome. The prompt is on the USB-C port, as a
serial console at 115200 baud. Second step: a text console on the
screen; the keyboard is not driven yet.

Build (PlatformIO; the first run downloads the S3 toolchain):

    python3 configure.py && ninja esp32
    sh ports/esp32/cardputer/build.sh
    pio run -d out/esp32/cardputer -t upload

The firmware is 1.0 MB (31 % of the partition), 50 KB of RAM at start
(of 320 KB). With the Arduino IDE: board "M5Stack StampS3", USB CDC On
Boot enabled, partition scheme 8 MB; open `ESP32forth.ino` from
`out/esp32/ESP32forth` (the zip is `out/esp32/ESP32forth.zip`).

What to report: does the board show up as a serial port, does the
prompt answer (`1 2 + .`), `info`, `esp32-abc` is not useful here (no
buzzer pin known).

The screen (`ports/esp32/cardputer.fs`, in the firmware, words in the
vocabulary `cardputer`): ST7789 over SPI (MOSI 35, SCLK 36, DC 34, CS
37, RST 33, backlight 38), 30 columns of 16 lines (8 x 8 font):

    also cardputer  lcd-init  lcd-console

Then what you type and print is drawn on the screen too (and still goes
to the USB line). `lcd-colors ( fg bg -- )` takes two RGB565 colors
(`255 128 0 lcd-rgb`), `lcd-cls` clears, `lcd-fill ( x y w h color -- )`
draws a rectangle, `lcd-console-off` goes back to the serial line only.
**Tried only against a pretend controller in the simulator** (the bytes,
the window and the picture are checked, not the real panel). If the
picture is shifted or the colors are inverted, tell us: the corner is
`lcd-x0` and `lcd-y0` (`40 to lcd-x0  53 to lcd-y0` before `lcd-init`).
A newline at the bottom redraws the cells that changed, so scrolling a
full screen is slow (a fifth of a second or so, not measured).

The keyboard of the original Cardputer (a 4 x 14 matrix: select pins
8, 9, 11, lines 13, 15, 3, 4, 5, 6, 7):

    also cardputer  kbd-console

Now `key` and `key?` read the keys (and still the USB line). Shift
gives the upper layer, Ctrl a letter gives its control code, Fn with
`` ` `` is Esc, Fn with backspace is Del, Fn with `;` `,` `.` `/` are
the arrows (sent as Esc [ A, D, B, C). A key counts when two scans
agree, and there is no auto-repeat yet. **Tried only with a pretend
matrix in the simulator.** The Cardputer Adv has a TCA8418 chip on I2C
instead of this matrix (address 0x34, interrupt on GPIO 11): not
driven yet. Layout and pins follow the M5Cardputer library (MIT).

The SD card (second SPI bus: SCK 40, MISO 39, MOSI 14, CS 12):

    also cardputer  sd-init .

`sd-init` leaves true when the card is mounted; its files are then
under `/sd` (`include /sd/game.fs`, `open-file`). The speed is
`sd-hz` (20 MHz; `4000000 to sd-hz` before `sd-init` if the card
fails).

The speaker (NS4168 amplifier on I2S: BCLK 41, WS 43, DATA 42):

    also cardputer  speaker-init  440 500 beep

`beep ( hz ms -- )` plays a square wave and waits as long as it
plays; `0 500 beep` is a rest; `speaker-volume ( 0..100 -- )`;
`speaker-off` frees the I2S port. Not tied to the ABC player yet
(`esp32-abc` drives a buzzer pin). **Tried only in the simulator**
(the frames sent to the amplifier are checked, no sound was heard;
the C words are compiled against the real SDK).

Another Forth for this machine: M5CardForth
(https://github.com/ryu10/M5CardForth, ESP32forth 7.0.7 with
LovyanGFX).

# Lugforth sur le M5Stack Cardputer

Première étape du port (2026-12-07) : le port ESP32 compile pour
l'ESP32-S3 du Cardputer (StampS3, 8 Mo de flash). **Pas encore essayé
sur une carte** ; les testeurs sont bienvenus. Le prompt est sur le
port USB-C, en console série à 115200 bauds. Deuxième étape : une
console texte sur l'écran ; le clavier n'est pas encore piloté.

Compilation (PlatformIO ; le premier passage télécharge la chaîne
pour le S3) :

    python3 configure.py && ninja esp32
    sh ports/esp32/cardputer/build.sh
    pio run -d out/esp32/cardputer -t upload

Le firmware fait 1,0 Mo (31 % de la partition), 50 Ko de RAM au
départ (sur 320 Ko). Avec l'IDE Arduino : carte "M5Stack StampS3",
USB CDC On Boot activé, partition 8 Mo ; ouvrir `ESP32forth.ino` de
`out/esp32/ESP32forth` (le zip est `out/esp32/ESP32forth.zip`).

À signaler : la carte apparaît-elle comme port série, le prompt
répond-il (`1 2 + .`), `info`. `esp32-abc` ne sert pas ici (aucune
broche de buzzer connue).

L'écran (`ports/esp32/cardputer.fs`, dans le firmware, mots dans le
vocabulaire `cardputer`) : ST7789 en SPI (MOSI 35, SCLK 36, DC 34, CS
37, RST 33, rétro-éclairage 38), 30 colonnes de 16 lignes (police
8 x 8) :

    also cardputer  lcd-init  lcd-console

Ce que l'on tape et affiche est alors dessiné aussi sur l'écran (et va
toujours sur la ligne USB). `lcd-colors ( fg bg -- )` prend deux
couleurs RGB565 (`255 128 0 lcd-rgb`), `lcd-cls` efface,
`lcd-fill ( x y w h color -- )` dessine un rectangle, `lcd-console-off`
revient à la ligne série seule. **Essayé seulement contre un faux
contrôleur dans le simulateur** (les octets, la fenêtre et l'image sont
vérifiés, pas le vrai panneau). Si l'image est décalée ou les couleurs
inversées, dites-le : le coin est `lcd-x0` et `lcd-y0`
(`40 to lcd-x0  53 to lcd-y0` avant `lcd-init`). Un retour à la ligne
en bas redessine les cases qui ont changé : faire défiler un écran
plein est lent (un cinquième de seconde environ, non mesuré).

Prévu : le clavier de 56 touches
(Cardputer v1 : matrice de GPIO ; Adv : TCA8418 en I2C), la carte SD
(SCK 40, MISO 39, MOSI 14, CS 12), le haut-parleur.

Un autre Forth pour cette machine : M5CardForth
(https://github.com/ryu10/M5CardForth, ESP32forth 7.0.7 avec
LovyanGFX).

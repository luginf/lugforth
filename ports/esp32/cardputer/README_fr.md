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

Le clavier du Cardputer d'origine (une matrice 4 x 14 : broches de
sélection 8, 9, 11, lignes 13, 15, 3, 4, 5, 6, 7) :

    also cardputer  kbd-console

`key` et `key?` lisent alors les touches (et toujours la ligne USB).
Maj donne la couche haute, Ctrl avec une lettre donne son code de
contrôle, Fn avec `` ` `` est Échap, Fn avec effacer est Suppr, Fn avec
`;` `,` `.` `/` sont les flèches (envoyées en Esc [ A, D, B, C). Une
touche compte quand deux balayages concordent, et il n'y a pas encore
de répétition automatique. **Essayé seulement avec une fausse matrice
dans le simulateur.** Le Cardputer Adv a une puce TCA8418 en I2C à la
place de cette matrice (adresse 0x34, interruption sur GPIO 11) : pas
encore piloté. La disposition et les broches suivent la bibliothèque
M5Cardputer (MIT).

La carte SD (second bus SPI : SCK 40, MISO 39, MOSI 14, CS 12) :

    also cardputer  sd-init .

`sd-init` laisse vrai quand la carte est montée ; ses fichiers sont
alors sous `/sd` (`include /sd/jeu.fs`, `open-file`). La vitesse est
`sd-hz` (20 MHz ; `4000000 to sd-hz` avant `sd-init` si la carte
échoue).

Le haut-parleur (amplificateur NS4168 en I2S : BCLK 41, WS 43,
DATA 42) :

    also cardputer  speaker-init  440 500 beep

`beep ( hz ms -- )` joue un signal carré et attend sa durée ;
`0 500 beep` est un silence ; `speaker-volume ( 0..100 -- )` ;
`speaker-off` libère le port I2S. Pas encore relié au lecteur ABC
(`esp32-abc` pilote une broche de buzzer). **Essayé seulement dans le
simulateur** (les trames envoyées à l'amplificateur sont vérifiées,
aucun son n'a été entendu ; les mots C compilent contre le vrai SDK).

Un autre Forth pour cette machine : M5CardForth
(https://github.com/ryu10/M5CardForth, ESP32forth 7.0.7 avec
LovyanGFX).

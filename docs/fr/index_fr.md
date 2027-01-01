# Lugforth

<p class="logo"><img src="logo.png" alt="" width="96" height="96"></p>

Un petit interpréteur Forth : un noyau en C et du code de démarrage en
Forth, dans l'esprit d'(u)eForth.

<div class="cards">
<div class="card"><h3>Télécharger</h3>
<a href="https://github.com/luginf/lugforth/releases/latest">Le manuel (PDF)</a>.
Les versions de la <a
href="https://github.com/luginf/lugforth/releases/latest">dernière
publication</a> : Linux (archive, AppImage), Windows (zip, compilé avec
MSVC ou MinGW, avec les DLL SDL2, les exemples et la documentation),
macOS (zip), Android (APK), images Raspberry Pi et PC UEFI. Les zips
contiennent <code>examples/</code> et <code>docs/</code>.</div>
<div class="card"><h3>Essayer</h3>
La <a href="demo/terminal.html?run=ui_live.fs">version live sur le web</a>,
la <a href="demo/terminal.html">console web</a>, le
<a href="demo/gfx_breakout.html">casse-briques</a>, la
<a href="demo/gfx_drums.html">boîte à rythmes</a>, un
<a href="demo/gfx_roguelike.html">roguelike</a>, et
<a href="demos.html">d'autres</a>.</div>
<div class="card"><h3>Référence</h3>
Les <a href="words.html">mots</a>, chacun avec son effet sur la pile, et
les <a href="sdl2.html">graphismes et le son</a>.</div>
<div class="card"><h3>Plateformes</h3>
Linux, macOS, Windows, Haiku / RenkuOS, web, Android, Raspberry Pi, PC
(UEFI), ESP32, Raspberry Pi Pico, pico-ice, Game Boy Advance, Termux,
DOS, TIC-80. Voir les <a href="ports.html">portages</a>.</div>
</div>

## Captures d'écran

<div class="shots">
<figure><a href="shots/roguelike.png"><img src="shots/roguelike.png" alt="Un héros muni d'une épée dans les couloirs éclairés d'un donjon vu de dessus, une potion verte et une rangée de coeurs" loading="lazy"></a><figcaption><a href="demo/gfx_roguelike.html">Roguelike</a></figcaption></figure>
<figure><a href="shots/pinball.png"><img src="shots/pinball.png" alt="Un flipper dessiné en magenta et cyan, intitulé Night Strike" loading="lazy"></a><figcaption><a href="demo/gfx_pinball.html">Flipper</a></figcaption></figure>
<figure><a href="shots/raycaster.png"><img src="shots/raycaster.png" alt="Un labyrinthe vu en 3D avec un petit plan dans le coin" loading="lazy"></a><figcaption><a href="demo/gfx_raycaster.html">Raycaster</a></figcaption></figure>
<figure><a href="shots/drums.png"><img src="shots/drums.png" alt="Une boîte à rythmes : une grille de seize pas pour quatre instruments" loading="lazy"></a><figcaption><a href="demo/gfx_drums.html">Boîte à rythmes</a></figcaption></figure>
<figure><a href="shots/fm-synth.png"><img src="shots/fm-synth.png" alt="Un synthétiseur avec des curseurs et un clavier de piano, un accord tenu" loading="lazy"></a><figcaption><a href="demo/gfx_fm.html">Synthétiseur FM</a></figcaption></figure>
<figure><a href="shots/ui-draw.png"><img src="shots/ui-draw.png" alt="Un programme de dessin avec des outils en images et une palette : Lugforth écrit en carrés au-dessus d'une maison, d'arbres et de fleurs" loading="lazy"></a><figcaption><a href="demo/terminal.html?run=ui_draw.fs">Dessin</a>, un programme dans une fenêtre native</figcaption></figure>
<figure><a href="shots/writhdeck.png"><img src="shots/writhdeck.png" alt="Un éditeur de texte sur écran noir, avec une ligne d'état" loading="lazy"></a><figcaption><code>writhdeck</code>, l'éditeur pour écrire</figcaption></figure>
<figure><a href="shots/console.png"><img src="shots/console.png" alt="La console de Lugforth : un mot est défini, exécuté et décompilé" loading="lazy"></a><figcaption>La fenêtre console, <code>lugforth --gui</code></figcaption></figure>
<figure><a href="shots/lugforth_haiku01.png"><img src="shots/lugforth_haiku01.png" alt="Sur un bureau Haiku, le source d'un programme dans writhdeck à côté de sa fenêtre de conversion d'unités" loading="lazy"></a><figcaption>Sous Haiku : <code>writhdeck</code> et le convertisseur d'unités</figcaption></figure>
</div>

## Points forts

* **Standard** : passe les 12 jeux de mots de la suite de tests Forth
  2012, ainsi que ses tests de calcul flottant (avec des flottants
  simples, sur certains systèmes, trois cas qui exigent la double
  précision échouent).
* **Petit** : un programme d'environ 400 Ko sous Linux, environ 180 Ko
  pour la version mini.
* **Graphismes et son** : fenêtres, dessin, images, texte, son et airs
  en ABC avec les mêmes mots `gfx` sur ordinateur (SDL2) et dans le
  navigateur.
* **Facile à explorer** : `help dup` montre ce que le manuel dit d'un
  mot (Linux, macOS, Haiku, Termux), `see` montre comment un mot est
  écrit (le code C d'une primitive aussi), `which` d'où il vient,
  `words-all` tout ce qui est chargé. À l'invite, l'historique, les
  touches de curseur, la complétion par Tab et un pagineur.
* **Des paquets** (Linux, macOS, Haiku, Termux) : `lugforth --pkg` va
  chercher des programmes et des bibliothèques faits par d'autres, dans
  les listes git que vous choisissez.
* **Rangé** : les mots sont dans des `layers` (couches), les mots
  standard à part.
* **Outils fournis** : deux éditeurs de texte, `ed` et `writhdeck`, et
  une fenêtre console (`lugforth --gui`).
* **De nombreuses machines** : d'un PC ou d'un téléphone au matériel nu,
  à un microcontrôleur ou à une Game Boy Advance.
* **Facile à distribuer** (Linux) : `lug-turnkey` réunit un programme
  et les fichiers que ses sources nomment dans un seul fichier `.lug`,
  avec une copie de lugforth renommée qui le lance.
* **Exemples** : des jeux, des fils de fer 3D, un interpréteur de
  Z-machine pour la fiction interactive, un moteur d'inférence, des
  bancs d'essai.

## Démarrage rapide

```
git clone https://github.com/luginf/lugforth.git
cd lugforth
sudo apt install ninja-build
./configure.py
ninja
out/posix/lugforth
```

```
> : square dup * ;
> 12 square .
144  ok
```

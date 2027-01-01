# Démarrage rapide

Tout se trouve sur la page des publications du projet,
<https://github.com/luginf/lugforth/releases>. La version web n'a besoin
de rien : ouvrez <https://luginf.github.io/lugforth/> et prenez la page
du terminal.

| Vous avez | Faites ceci |
|---|---|
| Linux | Téléchargez l'AppImage, rendez-la exécutable (`chmod +x`) et lancez-la : depuis un terminal vous obtenez l'invite, un double clic ouvre la fenêtre console. Ou prenez l'archive et lancez `lugforth`. |
| Windows | Décompressez l'archive `windows-x64` et lancez `lugforth.exe`, ou double-cliquez `lugforth-gui.bat` pour la fenêtre console. Lancez-le depuis son propre dossier. |
| macOS | Décompressez l'archive `macos` ; la première fois, clic droit puis Ouvrir. Les graphismes demandent `brew install sdl2 sdl2_ttf`. |
| Android | Installez l'APK. Son écran d'accueil propose trois versions : le terminal (web), les jeux SDL2 et les fenêtres natives. |
| Un navigateur | Ouvrez le site ci-dessus : rien à installer, la même invite, et les jeux tournent dans la page. |
| un Raspberry Pi, un PC, un Pico, un ESP32, DOS | Voir le [chapitre 15](#15-au-delà-du-pc). |
| les sources | `git clone https://github.com/luginf/lugforth`, puis `make && sudo make install` (ou `make install PREFIX=~/.local`, pour vous seul) ; `make uninstall` l'enlève. Il faut Python 3, `ninja` et un compilateur C++. |

Lancez `lugforth`. Une bannière, puis l'invite `>`. Tapez ceci et
appuyez sur Entrée :

```
> 2 3 + .
5  ok
> : hello ." Bonjour, Forth!" cr ;
> hello
Bonjour, Forth!
```

Si cela marche, vous êtes prêt pour le chapitre 1. Le dossier
`examples`, à côté du programme, contient des jeux et des démonstrations
à lire et à lancer plus tard : `lugforth examples/games/gfx_snake.fs`
joue à Snake.

## Installer depuis les sources

`make` construit, `make install` copie. Rien n'est construit pendant
l'installation : `sudo` ne laisse donc aucun fichier de root dans les
sources.

```
make
sudo make install                 # dans /usr/local
make install PREFIX=~/.local      # ou pour vous seul, sans sudo
make uninstall                    # avec le même PREFIX
```

Sont installés, sous `PREFIX` :

- `bin/` : `lugforth`, `lugforth-mini` et `lugforth-jit` ;
- `share/lugforth/` : les bibliothèques, et `lugforth.lug`, qui contient
  les exemples : `lugforth ~/.local/share/lugforth/lugforth.lug` ouvre
  leur menu (fait seulement si `zip` est présent) ;
- `share/doc/lugforth/` : ce manuel et les licences ;
- `lib/liblugiup.so`, pour les fenêtres natives, si vous l'avez
  construite.

`make uninstall` garde vos réglages et vos paquets. `make test` lance
les tests. Pour faire un paquet de distribution, `DESTDIR` se met devant
`PREFIX`. Sur Termux, prenez `sh ports/termux/install.sh`.

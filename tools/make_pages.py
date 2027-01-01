#!/usr/bin/env python3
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

"""Builds the GitHub Pages site into out/pages.

    ninja posix web          (the word lists and the web demo come from there)
    python3 tools/make_pages.py

Needs pandoc. The pages come from the Markdown files of the repository
(docs/en/12_WORDS.md, ports/posix/SDL2*.md, README files, NOTICE) plus
docs/pages/*.md.
"""

import html, os, re, shutil, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/'

OUT = ROOT + 'out/pages/'
REPO = 'https://github.com/luginf/lugforth/blob/main/'

# examples.html is linked at the bottom of the demos, credits.html at the bottom of every page
NAV = [('index.html', 'Home'), ('demo/terminal.html', 'Try it'),
       ('https://github.com/luginf/lugforth/releases', 'Get it'),
       ('demos.html', 'Demos'), ('words.html', 'Words'),
       ('sdl2.html', 'Graphics and sound'), ('ports.html', 'Ports')]

# The same pages in French, under fr/ (credits and examples stay in English)
NAV_FR = [('index.html', 'Accueil'), ('demo/terminal.html', 'Essayer'),
          ('https://github.com/luginf/lugforth/releases', 'Télécharger'),
          ('demos.html', 'Démos'), ('words.html', 'Mots'),
          ('sdl2.html', 'Graphismes et son'), ('ports.html', 'Portages')]
PAGES_FR = {
  'index.html': ('Lugforth', ['docs/fr/index_fr.md']),
  'words.html': ('Mots', ['docs/en/12_WORDS.md']),   # french_words() translates the frame
  'primitives.html': ('Primitives', ['docs/fr/PRIMITIVES_fr.md']),
  'sdl2.html': ('Graphismes et son', ['docs/fr/07_GFX_fr.md', 'docs/fr/09_GFX-words_fr.md', 'docs/fr/08_GFX-web_fr.md']),
  'ports.html': ('Portages', ['docs/fr/ports_fr.md']),
  'demos.html': ('Essayer : les démonstrations', ['docs/fr/demos_fr.md']),
}
LINKS_FR = {'07_GFX_fr.md': 'sdl2.html', '09_GFX-words_fr.md': 'sdl2.html',
            '08_GFX-web_fr.md': 'sdl2.html', 'index_fr.md': 'index.html',
            'PRIMITIVES_fr.md': 'primitives.html', 'ports_fr.md': 'ports.html'}

# page file -> (title, source Markdown files; several are joined)
PAGES = {
  'index.html': ('Lugforth', ['docs/pages/index.md']),
  'words.html': ('Words', ['docs/en/12_WORDS.md']),
  'primitives.html': ('Primitives', ['docs/en/PRIMITIVES.md']),   # linked from words.html
  'sdl2.html': ('Graphics and sound', ['docs/en/07_GFX.md', 'docs/en/09_GFX-words.md', 'docs/en/08_GFX-web.md']),
  'ports.html': ('Ports', ['docs/pages/ports.md', 'ports/android/README.md', 'ports/gba/README.md']),
  'demos.html': ('Try it: more demos', ['docs/pages/demos.md']),
  'examples.html': ('Examples', ['examples/README.md']),
  'credits.html': ('Credits', ['NOTICE']),
}
SITE_PAGES = set(['index.html', 'demos.html', 'words.html', 'primitives.html', 'sdl2.html', 'ports.html',
                  'examples.html', 'credits.html'])
# Markdown sources that have a page: links to them stay on the site
LINKS = {'docs/en/12_WORDS.md': 'words.html', '12_WORDS.md': 'words.html',
         'docs/en/PRIMITIVES.md': 'primitives.html', 'PRIMITIVES.md': 'primitives.html',
         'docs/en/09_GFX-words.md': 'sdl2.html', 'docs/en/07_GFX.md': 'sdl2.html', 'docs/en/08_GFX-web.md': 'sdl2.html',
         'README.md': 'index.html', 'NOTICE': 'credits.html'}


def pandoc(md):
  return subprocess.run(['pandoc', '-f', 'gfm', '-t', 'html'], input=md, text=True,
                        capture_output=True, check=True).stdout


def site_logo(body):
  """The logo under the title of a doc (../images/lugforth_logo.png) is the logo.png of the site."""
  return body.replace('src="../images/lugforth_logo.png"', 'src="logo.png"')


def fix_links(page, source, body):
  """Relative links go to the site when the target has a page, else to GitHub."""
  base = os.path.dirname(source)
  def repl(m):
    url = m.group(1)
    if re.match(r'^(https?:|mailto:|#)', url) or url.split('#')[0] in SITE_PAGES \
        or url.startswith(('demo/', 'shots/')):
      return m.group(0)
    path, _, frag = url.partition('#')
    full = os.path.normpath(os.path.join(base, path))
    if full in LINKS:
      return 'href="%s%s"' % (LINKS[full], '#' + frag if frag else '')
    return 'href="%s%s"' % (REPO + full, '#' + frag if frag else '')
  return re.sub(r'href="([^"]*)"', repl, body)


def french_links(source, body):
  """The links of a page under fr/: what the site holds is one folder up."""
  base = os.path.dirname(source)
  def repl(m):
    attr, url = m.group(1), m.group(2)
    path, _, frag = url.partition('#')
    tail = '#' + frag if frag else ''
    if re.match(r'^(https?:|mailto:|#)', url):
      return m.group(0)
    if url.startswith(('demo/', 'shots/')) or path in ('examples.html', 'logo.png', 'logo_name.png'):
      return '%s="../%s"' % (attr, url)
    if url == '../ports.html' or path in PAGES_FR:
      return m.group(0)
    if path in LINKS_FR:
      return '%s="%s%s"' % (attr, LINKS_FR[path], tail)
    return '%s="%s%s%s"' % (attr, REPO, os.path.normpath(os.path.join(base, path)), tail)
  return re.sub(r'\b(href|src)="([^"]*)"', repl, body)


def french_words(text):
  """The French twin: the headings and the explanations in French, the tables as they are
  (the descriptions of the words come from English sources)."""
  start = text.index('## The `forth` vocabulary')
  head = '''# Les mots de Lugforth

![](../images/lugforth_logo.png)

Les mots de la version Linux (`out/posix/lugforth`) et de la version web
(`out/web/lugforth.js`), tels que les interpréteurs les énumèrent
eux-mêmes. **Les descriptions des mots sont en anglais.**

La liste est produite par `tools/words_reference.py`.

Les colonnes : **Word** le mot, **Stack** son effet sur la pile, **What
it does** ce qu'il fait, puis là où il existe : **P** version Linux
(POSIX), **W** version web, et sa couche sous Linux (**Layer**) : `forth`
(le standard Forth 2012, trouvé à l'invite), `lugforth`, `shell` ou
`apps` (trouvés après `layers-all`, ou `also lugforth`... ; voir les
couches dans le manuel). La version web n'a pas de couches : tous les
mots sont dans forth.

## Ailleurs sur les mots

* Le [site de Lugforth](https://luginf.github.io/lugforth/), et
  [uEforth](https://github.com/flagxor/ueforth), dont il vient.
* [esp32.arduino-forth.com](https://esp32.arduino-forth.com/index/glossaire),
  en français : un glossaire et un lexique par version d'ESP32forth, le
  même langage, avec une page d'aide par mot.
* Le [glossaire ESP32forth](https://esp32forth.forth2020.org/glossary).
* La [norme ANS Forth](https://forth-standard.org/standard/words), pour
  les mots standard (marqués *ANS*).
* Les mots graphiques sont dans [09_GFX-words_fr.md](09_GFX-words_fr.md).
* Les primitives, avec leur code en C et en Forth :
  [PRIMITIVES_fr.md](PRIMITIVES_fr.md).

'''
  body = text[start:]
  body = re.sub(r'^## The `(\S+)` vocabulary \(Linux\)$', r'## Le vocabulaire `\1` (Linux)', body, flags=re.M)
  body = re.sub(r'^## The `(\S+)` vocabulary \(web only\)$', r'## Le vocabulaire `\1` (web seulement)', body, flags=re.M)
  body = body.replace('## The `forth` vocabulary', '## Le vocabulaire `forth`')
  body = re.sub(r'^(\d+) words\. .*$', r'\1 mots.', body, count=1, flags=re.M)
  return head + body


def layout_fr(page, title, body):
  nav = ''.join('<a href="%s"%s>%s</a>' % ('../' + h if h.startswith('demo/') else h,
                ' class="here"' if h == page else '', t) for h, t in NAV_FR)
  return """<!DOCTYPE html>
<html lang="fr"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>%s - Lugforth</title><link rel="icon" type="image/png" href="../logo.png"><script src="../theme.js"></script><link rel="stylesheet" href="../style.css"></head>
<body><header><a class="brand" href="index.html"><img src="../logo_name.png" alt="Lugforth" width="55" height="40"></a><nav>%s</nav><a class="lang" href="../%s" hreflang="en" lang="en">English</a><button id="theme-toggle" class="theme-toggle" type="button" hidden aria-label="Thème clair ou sombre" title="Thème clair ou sombre"></button></header>
<main>%s</main>
<footer>Source : <a href="https://github.com/luginf/lugforth">github.com/luginf/lugforth</a>.
Licence Apache 2.0.<br>
<a href="../credits.html">Crédits</a></footer></body></html>
""" % (html.escape(title), nav, page, body)


def layout(page, title, body):
  nav = ''.join('<a href="%s"%s>%s</a>' % (h, ' class="here"' if h == page else '', t)
                for h, t in NAV)
  lang = '<a class="lang" href="fr/%s" hreflang="fr" lang="fr">Français</a>' % (page if page in PAGES_FR else 'index.html')
  return """<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>%s - Lugforth</title><link rel="icon" type="image/png" href="logo.png"><script src="theme.js"></script><link rel="stylesheet" href="style.css"></head>
<body><header><a class="brand" href="index.html"><img src="logo_name.png" alt="Lugforth" width="55" height="40"></a><nav>%s</nav>%s<button id="theme-toggle" class="theme-toggle" type="button" hidden aria-label="Toggle light/dark theme" title="Toggle light/dark theme"></button></header>
<main>%s</main>
<footer>Source: <a href="https://github.com/luginf/lugforth">github.com/luginf/lugforth</a>.
Apache License 2.0.<br>
<a href="credits.html">Credits</a></footer></body></html>
""" % (html.escape(title), nav, lang, body)


def main():
  if os.path.isdir(OUT):
    shutil.rmtree(OUT)
  os.makedirs(OUT)
  shutil.copy(ROOT + 'docs/pages/style.css', OUT + 'style.css')
  shutil.copy(ROOT + 'docs/pages/theme.js', OUT + 'theme.js')
  shutil.copy(ROOT + 'docs/pages/logo.png', OUT + 'logo.png')   # made by tools/make_logos.fs
  shutil.copy(ROOT + 'docs/pages/logo_name.png', OUT + 'logo_name.png')   # the header: the name and its sign
  shutil.copytree(ROOT + 'docs/pages/shots', OUT + 'shots')   # the screenshots of the home page
  shutil.copy(ROOT + 'docs/images/lugforth_haiku01.png', OUT + 'shots/')
  jobs = dict(PAGES)
  for page, (title, sources) in jobs.items():
    parts = []
    for src in sources:
      path = ROOT + src
      if not os.path.exists(path):
        continue
      parts.append(fix_links(page, src, site_logo(pandoc(open(path, encoding='utf-8').read()))))
    open(OUT + page, 'w', encoding='utf-8').write(layout(page, title, '\n<hr>\n'.join(parts)))
  os.makedirs(OUT + 'fr')
  for page, (title, sources) in PAGES_FR.items():
    parts = []
    for src in sources:
      text = open(ROOT + src, encoding='utf-8').read()
      if src == 'docs/en/12_WORDS.md':   # its links are those of a file of docs/fr
        text, src = french_words(text), 'docs/fr/12_WORDS.md'
      parts.append(french_links(src, site_logo(pandoc(text))))
    open(OUT + 'fr/' + page, 'w', encoding='utf-8').write(layout_fr(page, title, '\n<hr>\n'.join(parts)))
  # the web version, with its games
  demo = ROOT + 'out/web/'
  if os.path.isdir(demo):
    os.makedirs(OUT + 'demo')
    for name in ('terminal.html', 'lugforth.js', 'tiny.html', 'tiny.js', 'tiny.img', 'tiny_core.fs', 'tiny_ans.fs', 'gfx_breakout.html', 'gfx_breakout.fs',
                 'gfx_drums.html', 'gfx_drums.fs', 'gfx_fm.html', 'gfx_fm.fs',
                 'fm_midi_parser.fs', 'fm_engine_web.fs', 'gfx_roguelike.html',
                 'gfx_roguelike.fs', 'gfx_tiles.png', 'gfx_raycaster.html', 'gfx_raycaster.fs', 'gl_demo.html', 'gl_demo.fs', 'gl_newyear.html', 'gl_newyear.fs', 'gl_scene.fs', 'gl_obj.fs',
                 'gl_house.obj', 'gl_house.mtl', 'gl_tree.obj', 'gl_tree.mtl',
                 'gfx_cloth.html', 'gl_cloth.html', 'gfx_cloth.fs', 'gl_cloth.fs', 'gl_crescent.html', 'gl_crescent.fs', 'gl_dirac.html', 'gl_dirac.fs', 'cloth.fs', 'cloth_controls.fs', 'tiny_font.fs', 'small_font.fs',
                 'gfx_pinball.html', 'gfx_loderunner.html', 'gfx_corridor.html', 'gfx_pacman.html', 'gfx_digger.html', 'gfx_floe.html', 'gfx_tetris.html', 'gfx_dungeon.html', 'gfx_minesweeper.html', 'gfx_invaders.html', 'gfx_snake.html', 'gfx_touch.js',
                 'pinball_common.fs', 'pinball_raid.fs', 'pinball_night.fs',
                 'pinball_menu.fs',
                 # games without a page of their own: terminal.html?run=<file>.fs
                 'gfx_2048.fs', '2048.fs', 'gfx_snake.fs', 'gfx_pacman.fs', 'gfx_digger.fs', 'gfx_corridor.fs', 'gfx_digger_sprites.fs', 'gfx_floe.fs', 'gfx_floe_sprites.fs', 'floe.fs', 'floe_levels.fs', 'gfx_loderunner.fs', 'gfx_loderunner_sprites.fs', 'gfx_dungeon.fs', 'dungeon_levels.fs', 'gfx_spr.fs', 'abc_random.fs', 'abc_random_web.fs', 'abc_random.html', 'abc_random_page.fs', 'gfx_tetris.fs',
                 'gfx_minesweeper.fs', 'gfx_mastermind.fs', 'gfx_invaders.fs',
                 'gfx_magnoquill.fs', 'gfx_demo.fs', 'gfx_3d.fs', '3d.fs',
                 'gfx_turtle.fs', 'gfx_leaves.fs',
                 'ui_convert.fs', 'ui_draw.fs', 'ui_pig.fs', 'ui_live.fs',
                 'ui_desktop.fs', 'desk_icons.fs', 'term_grid.fs', 'ui_widgets.fs',
                 'chess.html', 'gfx_chess.fs', 'chess.fs', 'chess_art.fs', 'chess_art_vec.fs', 'chess_play.fs',
                 'chess_console.fs', 'ui_chess.fs', 'gl_chess.html', 'gl_chess.fs', 'board_themes.fs', 'ui_prefs.fs', 'ui_panel.fs',
                 'draughts.html', 'gfx_draughts.fs', 'draughts.fs', 'draughts_play.fs',
                 'draughts_console.fs', 'ui_draughts.fs',
                 'reversi.html', 'gfx_reversi.fs', 'reversi.fs', 'reversi_play.fs',
                 'reversi_console.fs', 'ui_reversi.fs',
                 'hexxataxx.html', 'gfx_hexxataxx.fs', 'hexxataxx.fs', 'hexxataxx_play.fs', 'ui_hexxataxx.fs',
                 'mortelle.html', 'gfx_mortelle.fs', 'mortelle.fs', 'mortelle_play.fs', 'ui_mortelle.fs',
                 'ur.html', 'gfx_ur.fs', 'ur.fs', 'ur_play.fs', 'ur_art.fs', 'ui_ur.fs', 'gl_ur.html', 'gl_ur.fs',
                 'play.html', 'run.html',
                 'hnefatafl.html', 'gfx_hnefatafl.fs', 'board_menu.fs', 'hnefatafl.fs', 'hnefatafl_play.fs', 'hnefatafl_rules.fs', 'hnefatafl_console.fs', 'ui_hnefatafl.fs', 'gl_hnefatafl.html', 'gl_hnefatafl.fs',
                 'qaranta.fs', 'qaranta_play.fs', 'ui_qaranta.fs', 'gl_qaranta.html', 'gl_qaranta.fs',
                 'halebarde.fs', 'halebarde_play.fs', 'ui_halebarde.fs',
                 'rpn.fs', 'rpn_font.fs', 'rpn_pad.fs', 'rpn_console.fs', 'ui_rpn.fs'):
      if os.path.exists(demo + name):
        shutil.copy(demo + name, OUT + 'demo/' + name)
    if os.path.isdir(demo + 'media'):   # the pictures of Pig
      shutil.copytree(demo + 'media', OUT + 'demo/media')
    if os.path.isdir(demo + 'lib'):   # lib/tic80.fs, read by gfx-tic80
      shutil.copytree(demo + 'lib', OUT + 'demo/lib')
  # the HTML examples of examples/web, which load lugforth.js from out/web in the repository
  exdir = ROOT + 'examples/web/'
  if os.path.isdir(OUT + 'demo') and os.path.isdir(exdir):
    for name in sorted(os.listdir(exdir)):
      if name.endswith('.html'):
        text = open(exdir + name, encoding='utf-8').read()
        text = text.replace('../../out/web/lugforth.js', 'lugforth.js')
        open(OUT + 'demo/' + name, 'w', encoding='utf-8').write(text)
  open(OUT + '.nojekyll', 'w').close()
  print('wrote', OUT, len(os.listdir(OUT)), 'files')


if __name__ == '__main__':
  main()

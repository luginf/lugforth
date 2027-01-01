# Copyright 2023 Bradley D. Nelson
# Modifications Copyright 2026 Luginfo10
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

if not WEB_ENABLED:
  Return()

Importation('$dst/gen/web_boot.js', '$src/ports/web/web_boot.fs', header_mode='web', name='boot')
Compile('$dst/gen/dump_web_opcodes', '$src/ports/web/dump_web_opcodes.c')
GenRun('$dst/gen/web_cases.js', '$dst/gen/dump_web_opcodes', 'cases', [])
GenRun('$dst/gen/web_dict.js', '$dst/gen/dump_web_opcodes', 'dict', [])
GenRun('$dst/gen/web_sys.js', '$dst/gen/dump_web_opcodes', 'sys', [])

WEB_ITEMS = [
  GenRun('$dst/web/lugforth.js', '$src/ports/web/fuse_web.js', '', [
      '$src/ports/web/web.template.js',
      '$dst/gen/web_boot.js',
      '$dst/gen/web_dict.js',
      '$dst/gen/web_cases.js',
      '$dst/gen/web_sys.js',
  ]),
  Copy('$dst/web/terminal.html', '$src/ports/web/terminal.html'),
  Copy('$dst/web/play.html', '$src/ports/web/play.html'),
  Copy('$dst/web/run.html', '$src/ports/web/run.html'),
  Copy('$dst/web/lazy_terminal.html', '$src/ports/web/lazy_terminal.html'),
  Copy('$dst/web/script_lite_test.html', '$src/ports/web/script_lite_test.html'),
  Copy('$dst/web/script_test.html', '$src/ports/web/script_test.html'),
  Copy('$dst/web/script_test.fs', '$src/ports/web/script_test.fs'),
  Copy('$dst/web/serial.html', '$src/ports/web/serial.html'),
  Copy('$dst/web/gfx_breakout.html', '$src/ports/web/gfx_breakout.html'),
  Copy('$dst/web/gfx_breakout.fs', '$src/examples/games/gfx_breakout.fs'),
  Copy('$dst/web/abc_random.html', '$src/ports/web/abc_random.html'),
  Copy('$dst/web/abc_random.fs', '$src/examples/music/abc_random.fs'),
  Copy('$dst/web/abc_random_page.fs', '$src/examples/music/abc_random_page.fs'),
  Copy('$dst/web/gfx_drums.html', '$src/ports/web/gfx_drums.html'),
  Copy('$dst/web/gfx_drums.fs', '$src/examples/music/gfx_drums.fs'),
  Copy('$dst/web/gfx_fm.html', '$src/examples/music/fm/gfx_fm.html'),
  Copy('$dst/web/gfx_fm.fs', '$src/examples/music/fm/gfx_fm.fs'),
  Copy('$dst/web/fm_midi_parser.fs', '$src/examples/music/fm/midi_parser.fs'),
  Copy('$dst/web/fm_engine_web.fs', '$src/examples/music/fm/engine_web.fs'),
  Copy('$dst/web/gl_demo.html', '$src/ports/web/gl_demo.html'),
  Copy('$dst/web/gl_demo.fs', '$src/examples/graphics/gl_demo.fs'),
  Copy('$dst/web/gl_newyear.html', '$src/ports/web/gl_newyear.html'),
  Copy('$dst/web/gl_newyear.fs', '$src/examples/graphics/gl_newyear.fs'),
  Copy('$dst/web/gl_scene.fs', '$src/examples/graphics/gl_scene.fs'),
  Copy('$dst/web/gl_obj.fs', '$src/examples/graphics/gl_obj.fs'),
  Copy('$dst/web/gl_house.obj', '$src/examples/graphics/gl_house.obj'),
  Copy('$dst/web/gl_house.mtl', '$src/examples/graphics/gl_house.mtl'),
  Copy('$dst/web/gl_tree.obj', '$src/examples/graphics/gl_tree.obj'),
  Copy('$dst/web/gl_tree.mtl', '$src/examples/graphics/gl_tree.mtl'),
  Copy('$dst/web/gfx_cloth.html', '$src/ports/web/gfx_cloth.html'),
  Copy('$dst/web/gl_cloth.html', '$src/ports/web/gl_cloth.html'),
  Copy('$dst/web/gfx_cloth.fs', '$src/examples/graphics/gfx_cloth.fs'),
  Copy('$dst/web/gl_cloth.fs', '$src/examples/graphics/gl_cloth.fs'),
  Copy('$dst/web/gl_crescent.html', '$src/ports/web/gl_crescent.html'),
  Copy('$dst/web/gl_crescent.fs', '$src/examples/graphics/spin_illusion/gl_crescent.fs'),
  Copy('$dst/web/gl_dirac.html', '$src/ports/web/gl_dirac.html'),
  Copy('$dst/web/gl_dirac.fs', '$src/examples/graphics/spin_illusion/gl_dirac.fs'),
  Copy('$dst/web/cloth.fs', '$src/examples/graphics/cloth.fs'),
  Copy('$dst/web/cloth_controls.fs', '$src/examples/graphics/cloth_controls.fs'),
  Copy('$dst/web/tiny_font.fs', '$src/examples/graphics/tiny_font.fs'),
  Copy('$dst/web/small_font.fs', '$src/examples/graphics/small_font.fs'),
  Copy('$dst/web/gfx_raycaster.html', '$src/ports/web/gfx_raycaster.html'),
  Copy('$dst/web/gfx_raycaster.fs', '$src/examples/games/gfx_raycaster.fs'),
  Copy('$dst/web/gfx_roguelike.html', '$src/ports/web/gfx_roguelike.html'),
  Copy('$dst/web/gfx_roguelike.fs', '$src/examples/games/gfx_roguelike.fs'),
  Copy('$dst/web/gfx_tiles.png', '$src/examples/games/gfx_tiles.png'),
  Copy('$dst/web/gfx_loderunner.html', '$src/ports/web/gfx_loderunner.html'),
  Copy('$dst/web/gfx_corridor.html', '$src/ports/web/gfx_corridor.html'),
  Copy('$dst/web/gfx_pacman.html', '$src/ports/web/gfx_pacman.html'),
  Copy('$dst/web/gfx_digger.html', '$src/ports/web/gfx_digger.html'),
  Copy('$dst/web/gfx_floe.html', '$src/ports/web/gfx_floe.html'),
  Copy('$dst/web/gfx_tetris.html', '$src/ports/web/gfx_tetris.html'),
  Copy('$dst/web/gfx_dungeon.html', '$src/ports/web/gfx_dungeon.html'),
  Copy('$dst/web/gfx_minesweeper.html', '$src/ports/web/gfx_minesweeper.html'),
  Copy('$dst/web/gfx_invaders.html', '$src/ports/web/gfx_invaders.html'),
  Copy('$dst/web/gfx_snake.html', '$src/ports/web/gfx_snake.html'),
  Copy('$dst/web/gfx_touch.js', '$src/ports/web/gfx_touch.js'),
  Copy('$dst/web/gfx_pinball.html', '$src/ports/web/gfx_pinball.html'),
  Copy('$dst/web/pinball_common.fs', '$src/examples/games/pinball/common.fs'),
  Copy('$dst/web/pinball_raid.fs', '$src/examples/games/pinball/raid.fs'),
  Copy('$dst/web/pinball_night.fs', '$src/examples/games/pinball/night.fs'),
  Copy('$dst/web/pinball_menu.fs', '$src/examples/games/pinball/pinball.fs'),
]

# Chess: chess.html plays gfx_chess.fs; the console and the window run with
# terminal.html?run=chess_console.fs and ?run=ui_chess.fs. They include the
# engine and its parts, read beside the page.
WEB_ITEMS += [Copy('$dst/web/chess.html', '$src/ports/web/chess.html')]
for _name in ['gfx_chess', 'chess', 'chess_art', 'chess_art_vec', 'chess_play', 'chess_console', 'ui_chess', 'gl_chess']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/chess/%s.fs' % _name)]
# the 3D one, gl_chess.html (gl_scene.fs and tiny_font.fs are copied for gl_cloth).
WEB_ITEMS += [Copy('$dst/web/gl_chess.html', '$src/ports/web/gl_chess.html')]

# Draughts, the same way: draughts.html plays gfx_draughts.fs, and
# terminal.html?run=draughts_console.fs or ?run=ui_draughts.fs.
WEB_ITEMS += [Copy('$dst/web/draughts.html', '$src/ports/web/draughts.html')]
for _name in ['gfx_draughts', 'draughts', 'draughts_play', 'draughts_console', 'ui_draughts']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/draughts/%s.fs' % _name)]

# Reversi, the same way: reversi.html plays gfx_reversi.fs, and
# terminal.html?run=reversi_console.fs or ?run=ui_reversi.fs.
WEB_ITEMS += [Copy('$dst/web/reversi.html', '$src/ports/web/reversi.html')]
for _name in ['gfx_reversi', 'reversi', 'reversi_play', 'reversi_console', 'ui_reversi']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/reversi/%s.fs' % _name)]

# Hexxataxx (Ataxx and Hexxagon): hexxataxx.html plays gfx_hexxataxx.fs, and
# terminal.html?run=ui_hexxataxx.fs.
WEB_ITEMS += [Copy('$dst/web/hexxataxx.html', '$src/ports/web/hexxataxx.html')]
for _name in ['gfx_hexxataxx', 'hexxataxx', 'hexxataxx_play', 'ui_hexxataxx']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/hexxataxx/%s.fs' % _name)]

# Mortelle (the game of https://alephnetarchive.org/mortelle): mortelle.html
# plays gfx_mortelle.fs, and terminal.html?run=ui_mortelle.fs.
WEB_ITEMS += [Copy('$dst/web/mortelle.html', '$src/ports/web/mortelle.html')]
for _name in ['gfx_mortelle', 'mortelle', 'mortelle_play', 'ui_mortelle']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/mortelle/%s.fs' % _name)]

# The Royal Game of Ur: ur.html plays gfx_ur.fs, and terminal.html?run=ui_ur.fs.
WEB_ITEMS += [Copy('$dst/web/ur.html', '$src/ports/web/ur.html')]
for _name in ['gfx_ur', 'ur', 'ur_play', 'ur_art', 'ui_ur', 'gl_ur']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/ur/%s.fs' % _name)]
# the 3D one, gl_ur.html (gl_scene.fs and tiny_font.fs are copied for gl_cloth).
WEB_ITEMS += [Copy('$dst/web/gl_ur.html', '$src/ports/web/gl_ur.html')]

# Hnefatafl: hnefatafl.html plays gfx_hnefatafl.fs, gl_hnefatafl.html the 3D
# one, and terminal.html?run=hnefatafl_console.fs or ?run=ui_hnefatafl.fs.
WEB_ITEMS += [Copy('$dst/web/board_menu.fs', '$src/examples/games/board_menu.fs')]
for _name in ['hnefatafl.html', 'gl_hnefatafl.html']:
  WEB_ITEMS += [Copy('$dst/web/%s' % _name, '$src/ports/web/%s' % _name)]
for _name in ['gfx_hnefatafl', 'hnefatafl', 'hnefatafl_play', 'hnefatafl_rules', 'hnefatafl_console', 'ui_hnefatafl', 'gl_hnefatafl']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/hnefatafl/%s.fs' % _name)]

# QARANTA (rules by Steve Gardner, CC BY-NC 4.0): terminal.html?run=ui_qaranta.fs.
for _name in ['qaranta', 'qaranta_play', 'ui_qaranta', 'gl_qaranta']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/qaranta/%s.fs' % _name)]
# the 3D one, gl_qaranta.html (gl_scene.fs and tiny_font.fs are copied for gl_cloth).
WEB_ITEMS += [Copy('$dst/web/gl_qaranta.html', '$src/ports/web/gl_qaranta.html')]
# Halebarde et Gonfanon (after Eric Forgeot): terminal.html?run=ui_halebarde.fs.
for _name in ['halebarde', 'halebarde_play', 'ui_halebarde']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/games/halebarde/%s.fs' % _name)]
# The RPN calculator: terminal.html?run=ui_rpn.fs (or rpn_console.fs), the engine included as rpn.fs.
for _name in ['rpn', 'rpn_font', 'rpn_pad', 'rpn_console', 'ui_rpn']:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/utils/rpn/%s.fs' % _name)]
# The boards of the windows above, included as ../board_themes.fs.
WEB_ITEMS += [Copy('$dst/web/board_themes.fs', '$src/examples/games/board_themes.fs')]
# The settings they keep (localStorage on the web), included as ../ui_prefs.fs; Lugforth live too.
WEB_ITEMS += [Copy('$dst/web/ui_prefs.fs', '$src/examples/games/ui_prefs.fs')]
# The panel at the right of the games, closed at first.
WEB_ITEMS += [Copy('$dst/web/ui_panel.fs', '$src/examples/games/ui_panel.fs')]

# Other games and demos: no page of their own, they run with
# terminal.html?run=<file>.fs (the pages of the site link them like that).
for _name, _dir in [
    ('gfx_2048', 'games'), ('2048', 'games'), ('gfx_snake', 'games'),
    ('gfx_pacman', 'games'), ('gfx_digger', 'games'), ('gfx_corridor', 'games'), ('gfx_digger_sprites', 'games'), ('gfx_floe', 'games'), ('gfx_floe_sprites', 'games'), ('floe', 'games'), ('floe_levels', 'games'), ('gfx_loderunner', 'games'), ('gfx_loderunner_sprites', 'games'), ('gfx_dungeon', 'games'), ('dungeon_levels', 'games'),
    ('gfx_spr', 'graphics'),
    ('abc_random_web', 'music'),
    ('gfx_tetris', 'games'), ('gfx_minesweeper', 'games'),
    ('gfx_mastermind', 'games'), ('gfx_invaders', 'games'),
    ('gfx_magnoquill', 'graphics'), ('gfx_demo', 'graphics'),
    ('gfx_turtle', 'graphics'), ('gfx_leaves', 'graphics'), ('gfx_3d', 'graphics'), ('3d', 'graphics')]:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/%s/%s.fs' % (_dir, _name))]

# The programs in a window (the ui words of ports/web/ui.fs) and the pictures
# that Pig loads with include.
for _name, _dir in [('ui_convert', 'utils'), ('ui_draw', 'graphics'), ('ui_pig', 'games/pig'),
                    ('ui_live', 'utils'), ('ui_desktop', 'utils'), ('desk_icons', 'utils'),
                    ('term_grid', 'utils'), ('ui_widgets', 'utils')]:
  WEB_ITEMS += [Copy('$dst/web/%s.fs' % _name, '$src/examples/%s/%s.fs' % (_dir, _name))]
# lugforth-tiny in the browser (ports/tiny/tiny.js runs the image of the 8 primitives): tiny.html reads
# tiny.img, tiny_core.fs and tiny_ans.fs beside it. The image and the sources are made by lugforth
# (make -C ports/tiny), so this needs out/posix/lugforth; the one command writes the three files.
WEB_ITEMS += [
  Copy('$dst/web/tiny.html', '$src/ports/web/tiny.html'),
  Copy('$dst/web/tiny.js', '$src/ports/tiny/tiny.js'),
  Command('$dst/web/tiny.img', '$src/ports/tiny/kernel.fs',
          'make -s -C $src/ports/tiny && cp $src/out/tiny/tiny.img $dst/web/tiny.img && '
          'cp $src/out/tiny/core.fs $dst/web/tiny_core.fs && cp $src/out/tiny/ans.fs $dst/web/tiny_ans.fs',
          implicit=['$dst/posix/lugforth']),
]
# lib/: what gfx-tic80 reads the first time (include lib/tic80.fs, beside the page)
WEB_ITEMS += [Copy('$dst/web/lib/tic80.fs', '$src/lib/tic80.fs')]
for _name in ['pig08x08'] + ['dice0%d-10x08' % i for i in range(1, 7)]:
  WEB_ITEMS += [Copy('$dst/web/media/%s.f' % _name, '$src/examples/games/pig/media/%s.f' % _name)]

if D8_AVAILABLE:
  WEB_ITEMS += [
    TestCommand('$dst/tests/web_sanity_test.out',
                ' '.join([
                    '$dst/web/lugforth.js',
                    '$src/tools/check_web_sanity.py',
                ]),
                'echo "120 3 + . cr bye" | ' + D8 + ' $dst/web/lugforth.js | '
                '$src/tools/check_web_sanity.py ' +
                '$dst/tests/web_sanity_test.out'),
  ]

Alias('web', ' '.join(WEB_ITEMS))
Default('web')

if D8_AVAILABLE:
  OneShot('d8',
          '$dst/web/lugforth.js',
          D8 + ' $dst/web/lugforth.js $in',
          pool='console')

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

Importation('$dst/gen/posix_boot.h', '$src/ports/posix/posix_boot.fs', name='boot')
Compile('$dst/posix/lugforth', '$src/ports/posix/main.c',
        implicit=['$dst/gen/posix_boot.h'])

# lugforth-mini: the same without the editors, SDL2, X11, the console window and the servers
Importation('$dst/gen/posix_mini_boot.h', '$src/ports/posix/posix_mini_boot.fs', name='boot')
CompileMini('$dst/posix/lugforth-mini', '$src/ports/posix/main.c',
            implicit=['$dst/gen/posix_mini_boot.h'])

# lugforth-jit: lugforth with forth2c and the JIT in its boot (examples/utils/forth2c): the hot colon
# words of any program are compiled to C by themselves. Linux 64 bits, needs cc at run time.
Importation('$dst/gen/posix_jit_boot.h', '$src/ports/posix/posix_jit_boot.fs', name='boot')
CompileJit('$dst/posix/lugforth-jit', '$src/ports/posix/main.c',
           implicit=['$dst/gen/posix_jit_boot.h'])

# lugforth-static: one executable with no library (musl), for any Linux whatever its libc.
# No SDL2, sound or window (they are shared libraries loaded at run time): the terminal Forth, ed, writhdeck.
# ninja posix-static; needs the package musl-dev (x86_64-linux-musl-gcc).
if MUSL_ENABLED:
  # the .fs files static_syms.py reads: a word that looks up a new C function needs the table again,
  # or the static binary crashes at boot
  import glob
  SYMS_SOURCES = ['$src/tools/static_syms.py']
  for d in ('common', 'ports/posix', 'editors', 'lib'):
    for f in sorted(glob.glob(d + '/*.fs')):
      if not f.endswith('_tests.fs'):
        SYMS_SOURCES.append('$src/' + f)
  StaticSyms('$dst/gen/static_syms.h', implicit=SYMS_SOURCES)
  CompileStatic('$dst/posix/lugforth-static', '$src/ports/posix/main.c',
                implicit=['$dst/gen/posix_boot.h', '$dst/gen/static_syms.h'])
  Alias('posix-static', ' '.join([
    ForthTest('$dst/tests/posix_static_all_tests.out',
              '$dst/posix/lugforth-static', '$src/common/all_tests.fs'),
    ForthTest('$dst/tests/posix_static_editor_tests.out',
              '$dst/posix/lugforth-static', '$src/editors/editor_tests.fs'),
    ForthTest('$dst/tests/posix_static_writhdeck_tests.out',
              '$dst/posix/lugforth-static', '$src/lib/writhdeck_tests.fs'),
  ]))

  # lugforth-static-sdl: the same with SDL2 and X11 linked in (no sound, no TrueType: see docs/en/dev/PORTS.md).
  # ninja posix-static-sdl builds SDL2 and the X11 libraries against musl first (tools/build_musl_sdl.sh, needs curl,
  # cmake and the network the first time), then links.
  StaticSyms('$dst/gen/static_syms_sdl.h', flags='--sdl', implicit=SYMS_SOURCES)
  MuslSdl('$dst/musl-deps/sdl.stamp')
  CompileStaticSdl('$dst/posix/lugforth-static-sdl', '$src/ports/posix/main.c',
                   implicit=['$dst/gen/posix_boot.h', '$dst/gen/static_syms_sdl.h', '$dst/musl-deps/sdl.stamp'])
  Alias('posix-static-sdl', '$dst/posix/lugforth-static-sdl')

# lugforth-lib.zip: the libraries of lib/ (lib/MANIFEST) in a zip to put beside lugforth, and
# lugforth-full: a copy of lugforth with that zip glued to its end, so that lib-needs finds them
# with no lib/ folder. Both are made by tools/pack_lib.fs, run by the lugforth just built.
import glob
LIB_FILES = ['$src/lib/MANIFEST', '$src/tools/pack_lib.fs'] + sorted(
    '$src/' + f for f in glob.glob('lib/*.fs') if not f.endswith('_tests.fs'))
# the chapters of the manual: the generated MANUAL.md files depend on them (tools/make_manual.fs)
import glob
MANUAL_CHAPTERS = ['$src/docs/en/MANUAL.md', '$src/docs/fr/MANUAL_fr.md'] + sorted('$src/' + f for f in glob.glob('docs/en/[0-9][0-9]_*.md') + glob.glob('docs/fr/[0-9][0-9]_*_fr.md'))
Command('$dst/posix/lugforth-lib.zip', '$dst/posix/lugforth',
        '$dst/posix/lugforth -e include tools/pack_lib.fs -e pack-lib $dst/posix/lugforth-lib.zip bye '
        '< /dev/null > /dev/null && chmod 644 $dst/posix/lugforth-lib.zip', implicit=LIB_FILES)
Command('$dst/posix/lugforth-full', '$dst/posix/lugforth',
        'cp $dst/posix/lugforth $dst/posix/lugforth-full && '
        '$dst/posix/lugforth -e include tools/pack_lib.fs -e pack-append $dst/posix/lugforth-full bye '
        '< /dev/null > /dev/null', implicit=LIB_FILES)
# lugforth-jit-full: the same for lugforth-jit (the JIT in its boot, and the libraries glued to it)
Command('$dst/posix/lugforth-jit-full', '$dst/posix/lugforth-jit',
        'cp $dst/posix/lugforth-jit $dst/posix/lugforth-jit-full && '
        '$dst/posix/lugforth -e include tools/pack_lib.fs -e pack-append $dst/posix/lugforth-jit-full bye '
        '< /dev/null > /dev/null', implicit=LIB_FILES + ['$dst/posix/lugforth'])

# On Haiku `ninja posix` also builds the native library of the `ui` words (make does the work,
# ports/haiku/Makefile). The IUP one fetches its sources: only on request, `ninja haiku-iup`.
HAIKU_UI = []
if HAIKU:
  HAIKU_UI.append(Command(
      '$dst/haiku/liblughaiku.so', '$src/ports/haiku/lughaiku.cpp', 'make -s -C $src/ports/haiku',
      implicit=['$src/ports/haiku/Makefile', '$src/ports/iup/canvas.h', '$src/ports/iup/pixels.h',
                '$src/ports/iup/forthcode.h', '$src/ports/baremetal/font8x8.h']))
  # its output is never written: make runs each time it is asked for, and finds what changed
  Alias('haiku-iup', Command('$dst/haiku/iup.always', '$src/ports/iup/lugiup.c',
                             'make -C $src/ports/iup'))

Alias('posix', ' '.join([
  '$dst/posix/lugforth-lib.zip', '$dst/posix/lugforth-full', '$dst/posix/lugforth-jit', '$dst/posix/lugforth-jit-full', *HAIKU_UI,
  ForthTest('$dst/tests/posix_all_tests.out',
            '$dst/posix/lugforth', '$src/common/all_tests.fs'),
  ForthTest('$dst/tests/posix_primitives_tests.out',
            '$dst/posix/lugforth', '$src/common/primitives_tests.fs'),
  ForthTest('$dst/tests/posix_mini_all_tests.out',
            '$dst/posix/lugforth-mini', '$src/common/all_tests.fs'),
  ForthTest('$dst/tests/posix_lineedit_tests.out',
            '$dst/posix/lugforth', '$src/ports/posix/lineedit_tests.fs'),
  ForthTest('$dst/tests/posix_pthreads_tests.out',
            '$dst/posix/lugforth', '$src/lib/pthreads_tests.fs'),
  ForthTest('$dst/tests/posix_editor_tests.out',
            '$dst/posix/lugforth', '$src/editors/editor_tests.fs'),
  ForthTest('$dst/tests/posix_writhdeck_tests.out',
            '$dst/posix/lugforth', '$src/lib/writhdeck_tests.fs'),
  TestCommand('$dst/tests/posix_see_all_test.out',
              '$dst/posix/lugforth',
              'echo layers-all internals see-all bye | $dst/posix/lugforth '
              '>$dst/tests/posix_see_all_test.out 2>&1'),
  # lib-needs reads lib/ from lugforth-lib.zip beside lugforth, or from a zip glued to it (lugforth-full)
  TestCommand('$dst/tests/posix_lib_zip_test.out',
              '$dst/posix/lugforth',
              '$dst/posix/lugforth -e include tools/lib_zip_test.fs -e lib-zip-test $dst/posix/lugforth bye '
              '< /dev/null > $dst/tests/posix_lib_zip_test.out 2>&1 && '
              'grep -q "lib_zip_test: all ok" $dst/tests/posix_lib_zip_test.out'),
  # project containers: lug-put writes files into a .lug, lugforth name.lug runs its main.fs
  TestCommand('$dst/tests/posix_lug_test.out',
              '$dst/posix/lugforth $src/ports/posix/lug_tests.fs $src/ports/posix/tmp_path.fs',
              '$dst/posix/lugforth ports/posix/lug_tests.fs '
              '< /dev/null > $dst/tests/posix_lug_test.out 2>&1 && '
              'grep -q "lug_tests: all ok" $dst/tests/posix_lug_test.out'),
  # the packages (lib/pkg.fs): git repositories made in a temporary folder, no network
  TestCommand('$dst/tests/posix_pkg_test.out',
              '$dst/posix/lugforth $src/lib/pkg.fs $src/lib/pkg_tests.fs',
              '$dst/posix/lugforth lib/pkg_tests.fs '
              '< /dev/null > $dst/tests/posix_pkg_test.out 2>&1 && '
              'grep -q "pkg_tests: all ok" $dst/tests/posix_pkg_test.out'),
  # help NAME, which reads the manual (lib/help.fs)
  TestCommand('$dst/tests/posix_help_test.out',
              '$dst/posix/lugforth $src/lib/help.fs $src/lib/help_tests.fs $src/docs/en/MANUAL.md',
              '$dst/posix/lugforth lib/help_tests.fs '
              '< /dev/null > $dst/tests/posix_help_test.out 2>&1 && '
              'grep -q "help_tests: all ok" $dst/tests/posix_help_test.out'),
  # the whole manual (docs/en/MANUAL.md, docs/fr/MANUAL_fr.md) is generated from its chapters: it must be up to date
  TestCommand('$dst/tests/posix_manual_test.out',
              '$dst/posix/lugforth $src/tools/make_manual.fs $src/docs/CHAPTERS',
              '$dst/posix/lugforth -e include tools/make_manual.fs '
              '-e \'s" $dst/tests/MANUAL.en.md" 0 manual-to\' -e \'s" $dst/tests/MANUAL.fr.md" -1 manual-to\' -e bye '
              '< /dev/null > /dev/null 2>&1 && '
              'cmp docs/en/MANUAL.md $dst/tests/MANUAL.en.md && cmp docs/fr/MANUAL_fr.md $dst/tests/MANUAL.fr.md '
              '&& echo "manual up to date" > $dst/tests/posix_manual_test.out '
              '|| (echo "docs/en/MANUAL.md or docs/fr/MANUAL_fr.md is out of date: lugforth -e include tools/make_manual.fs -e make-manuals bye" ; exit 1)',
              implicit=MANUAL_CHAPTERS),
  # A position independent binary (Termux: Android wants one; macOS: all its binaries) is
  # loaded elsewhere at each run: restore must then refuse the image of another run
  # instead of jumping into it.
  TestCommand(' '.join(['$dst/tests/posix_save_restore_test.out',
                        '$dst/tests/posix_save_restore.bin']),
              '$dst/posix/lugforth',
              'echo "layers-all : foosquare dup * ; save $dst/tests/posix_save_restore.bin bye" | '
              '$dst/posix/lugforth > $dst/tests/posix_save_restore_test.out && ' +
              ('echo "layers-all restore $dst/tests/posix_save_restore.bin bye" | '
               '$dst/posix/lugforth >> $dst/tests/posix_save_restore_test.out 2>&1 && '
               'grep -q "saved by another run" $dst/tests/posix_save_restore_test.out'
               if TERMUX or sys.platform == 'darwin' else
               'echo "layers-all restore $dst/tests/posix_save_restore.bin 4 foosquare 16 <> posix sysexit" | '
               '$dst/posix/lugforth >> $dst/tests/posix_save_restore_test.out')),
]))

# The Forth 2012 test suite (Hayes, Gerry Jackson): not part of `posix` as it is not in this repository.
# ninja forth2012 uses $F2012_DIR or clones it into out/forth2012-suite (network). See tools/forth2012_test.py,
# then the floating point tests (src/fp/) with tools/forth2012_fp.fs (an absolute folder: include is relative).
OneShot('forth2012',
        '$dst/posix/lugforth',
        'python3 $src/tools/forth2012_test.py $dst/posix/lugforth && '
        '$dst/posix/lugforth -e ": fp-dir s\\" $$(cd $${F2012_DIR:-$dst/forth2012-suite} && pwd)/src/fp/\\" ;" '
        '-e "include $src/tools/forth2012_fp.fs" >$dst/tests/forth2012_fp.out 2>&1; '
        'grep "forth2012 fp:" $dst/tests/forth2012_fp.out && grep -q "fp: all pass" $dst/tests/forth2012_fp.out',
        pool='console')

OneShot('install',
        '$dst/posix/lugforth',
        'sudo cp $dst/posix/lugforth /usr/bin/lugforth',
        pool='console')

Default('posix')

# out/lugforth.lug: the examples and their launcher in one project container (`ninja`, or
# `ninja lug` for it alone). It needs git (the list of the files) and zip. The output named
# here is never written, so the script runs each time: a file added, changed or removed in
# examples/ is taken with no new configure.
if shutil.which('zip') and shutil.which('git') and os.path.exists(os.path.join(ROOT_DIR, '.git')):
  Command('$dst/lug.always', '$src/tools/make_examples_lug.sh',
          'sh $src/tools/make_examples_lug.sh $dst/lugforth.lug')
  Alias('lug', '$dst/lug.always')
  Default('lug')

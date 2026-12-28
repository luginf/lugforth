#! /usr/bin/env python3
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

import argparse
import os
import sys
import shutil
import subprocess

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT_DIR = SCRIPT_DIR
NINJA_BUILD = os.path.join(ROOT_DIR, 'build.ninja')

FAST = False

SRC_DIR = os.path.relpath(ROOT_DIR, os.getcwd())
if SRC_DIR == '.':
  DST_DIR = 'out'
  NINJA_DIR = '.'
else:
  DST_DIR = '.'
  NINJA_DIR = '.'

CFLAGS_COMMON = [
  '-O2',
  '-I', '$src',
  '-I', '$dst',
]

CFLAGS_MINIMIZE = [
  '-s',
  '-DLUGFORTH_MINIMAL',
  '-fno-exceptions',
  '-fno-stack-protector',
  '-fomit-frame-pointer',
  '-fno-ident',
  '-ffunction-sections', '-fdata-sections',
  '-fmerge-all-constants',
]

# Termux (Android): a Linux with Bionic for libc, clang and no gcc, and an Android
# that refuses an executable that is not position independent (no -no-pie).
# Its Python says 'android' from 3.13 on, 'linux' before.
TERMUX = (sys.platform == 'android' or 'TERMUX_VERSION' in os.environ or
          'com.termux' in os.environ.get('PREFIX', ''))
LINUX = sys.platform in ('linux', 'android')

if LINUX:
  CFLAGS_MINIMIZE.append('-Wl,--build-id=none')

CFLAGS = CFLAGS_COMMON + CFLAGS_MINIMIZE + [
  '-std=c++11',
  '-fwrapv',  # Forth wraps around: + - * negate lshift overflow modulo 2^cell, no UB
  '-Wall',
  '-Werror',
  '-no-pie',
  '-Wl,--gc-sections',
]

if sys.platform == 'darwin':
  # The linker of Apple knows neither --gc-sections (-dead_strip does it) nor -s, and
  # warns at -no-pie; the release build of the CI (release.yml) does without them.
  CFLAGS = [f for f in CFLAGS if f not in ('-Wl,--gc-sections', '-no-pie', '-s')] + [
    '-Wl,-dead_strip',
    '-D_GNU_SOURCE',
  ]
elif LINUX:
  CFLAGS += [
    '-s',
    '-Wl,--gc-sections',
    '-no-pie',
    '-Wl,--build-id=none',
  ]
if TERMUX:
  CFLAGS = [f for f in CFLAGS if f != '-no-pie'] + ['-fPIE', '-pie']

# FreeBSD (and GhostBSD): clang of the base, LLVM linker, no -no-pie (an unused argument,
# which -Werror turns into an error), dlopen in libc (no libdl) and the threads in libthr
# (-pthread, or lib/pthreads.fs does not find pthread_create).
FREEBSD = sys.platform.startswith('freebsd')
if FREEBSD:
  CFLAGS = [f for f in CFLAGS if f != '-no-pie']

STRIP_ARGS = ['-S']
if sys.platform == 'darwin':
  STRIP_ARGS += ['-x']
elif LINUX:
  STRIP_ARGS += [
    '--strip-unneeded',
    '--remove-section=.note.gnu.gold-version',
    '--remove-section=.comment',
    '--remove-section=.note',
    '--remove-section=.note.gnu.build-id',
    '--remove-section=.note.ABI-tag',
  ]

# Haiku has dlopen in libroot (no libdl) and the sockets in libnetwork.
HAIKU = sys.platform.startswith('haiku')
LIBS = ['-lnetwork'] if HAIKU else ['-pthread'] if FREEBSD else ['-ldl']

# The C++ compiler and strip of the posix builds. Linux takes clang when it is there:
# the same kernel runs 10 to 40 % faster than built by g++ (g++ 14 against clang 18,
# x86-64). For gcc see also FAULT_ENTRY in ports/posix/faults.h and the flags below.
# macOS too: its g++ is clang under another name, which wants -x c++ for main.c.
# llvm-strip where binutils are missing (Termux).
CLANG_FIRST = (LINUX or TERMUX or sys.platform == 'darwin') and shutil.which('clang++')
CXX = 'clang++' if CLANG_FIRST or not shutil.which('g++') else 'g++'
STRIP = 'strip' if shutil.which('strip') else 'llvm-strip'
if CXX == 'g++':
  # Its vectorizer packs the stack pointers of the primitives into SSE registers: slower.
  CFLAGS += ['-fno-tree-vectorize', '-fno-tree-slp-vectorize']
if CXX == 'clang++':
  # main.c is C++ (clang compiles a .c as C++ only with -x); the opcode tables have flat
  # initializers and interp.h keeps the registers in 'register' variables: warnings of clang only.
  CFLAGS = ['-x', 'c++'] + CFLAGS + ['-Wno-missing-braces', '-Wno-deprecated-register']

WIN_CFLAGS = CFLAGS_COMMON
WIN_LIBS = ['user32.lib']
WIN_LFLAGS32 = []
WIN_LFLAGS64 = []

WEB_ENABLED = False
PICO_ICE_ENABLED = False

D8_AVAILABLE = False
D8 = 'UNSUPPORTED'

WINDOWS_ENABLED = False
MINGW_ENABLED = False
MINGW_CC = 'x86_64-w64-mingw32-gcc'
MUSL_ENABLED = False
MUSL_CC = 'x86_64-linux-musl-gcc'
MINGW_RC = 'x86_64-w64-mingw32-windres'
WINTMP = '/UNSUPPORTED'
WIN_CL32 = 'UNSUPPORTED'
WIN_CL64 = 'UNSUPPORTED'
WIN_LINK32 = 'UNSUPPORTED'
WIN_LINK64 = 'UNSUPPORTED'
WIN_RC32 = 'UNSUPPORTED'
WIN_RC64 = 'UNSUPPORTED'

ARDUINO_CLI = 'UNSUPPORTED'

# Mutable global state.
build_files = []
output = ''
defaults = []
versions = {}

def Escape(path):
  return path.replace(' ', '\\ ').replace('(', '\\(').replace(')', '\\)')

def LSQ(path):
  return '"' + str(subprocess.check_output('ls ' + Escape(path), shell=True,
                                           stderr=subprocess.DEVNULL), 'ascii').splitlines()[0] + '"'

def DetectWindowsTools(args):
  global WINDOWS_ENABLED
  global WINTMP, ARDUINO_CLI
  global WIN_CL32, WIN_CL64, WIN_LINK32, WIN_LINK64, WIN_RC32, WIN_RC64
  try:
    LOCALAPPDATAR = str(subprocess.check_output('cmd.exe /c echo "%LOCALAPPDATA%"', shell=True,
                                                stderr=subprocess.DEVNULL).splitlines()[0], 'ascii').replace('\\', '/')
  except:
    if not args.quiet:
      sys.stderr.write('Windows %LOCALAPPDATA% not available, Windows support disabled.\n')
    return
  LOCALAPPDATA = LOCALAPPDATAR.replace('C:/', '/mnt/c/')
  ARDUINO_CLI = LSQ(LOCALAPPDATA + '/Programs/*rduino*/resources/app/lib/backend/resources/arduino-cli.exe')
  WINTMP = LOCALAPPDATA + '/Temp'
  WINTMPR = LOCALAPPDATAR + '/Temp'
  PROGFILES = '/mnt/c/Program Files'
  PROGFILES_X86 = '/mnt/c/Program Files (x86)'
  MSVS = PROGFILES + '/Microsoft Visual Studio'
  MSKITS = PROGFILES_X86 + '/Windows Kits'
  try:
    WIN_CL32 = LSQ(MSVS + '/*/*/VC/Tools/MSVC/*/bin/Hostx86/x86/cl.exe')
    WIN_CL64 = LSQ(MSVS + '/*/*/VC/Tools/MSVC/*/bin/Hostx86/x64/cl.exe')
    WIN_LINK32 = LSQ(MSVS + '/*/*/VC/Tools/MSVC/*/bin/Hostx86/x86/link.exe')
    WIN_LINK64 = LSQ(MSVS + '/*/*/VC/Tools/MSVC/*/bin/Hostx86/x64/link.exe')
    WIN_RC32 = LSQ(MSKITS + '/*/bin/*/x86/rc.exe')
    WIN_RC64 = LSQ(MSKITS + '/*/bin/*/x64/rc.exe')
    WIN_TOOL_ROOT = WIN_CL32.replace('/mnt/c/', 'c:/').replace('/bin/Hostx86/x86/cl.exe', '').replace('"', '')
    WINDOWS_H = LSQ(MSKITS + '/*/Include/*/um/windows.h')
    WINKIT_HEADERS = WINDOWS_H.replace('/mnt/c/', 'c:/').replace('/um/windows.h', '').replace('"', '')
    WINKIT_LIBS = WINKIT_HEADERS.replace('/Include/', '/Lib/')
    WIN_CFLAGS.extend([
      '-I', '"%s/include"' % WIN_TOOL_ROOT,
      '-I', '"%s/um"' % WINKIT_HEADERS,
      '-I', '"%s/ucrt"' % WINKIT_HEADERS,
      '-I', '"%s/shared"' % WINKIT_HEADERS,
    ])
    WIN_LFLAGS32.extend([
      '/LIBPATH:"%s/lib/x86"' % WIN_TOOL_ROOT,
      '/LIBPATH:"%s/ucrt/x86"' % WINKIT_LIBS,
      '/LIBPATH:"%s/um/x86"' % WINKIT_LIBS,
    ])
    WIN_LFLAGS64.extend([
      '/LIBPATH:"%s/lib/x64"' % WIN_TOOL_ROOT,
      '/LIBPATH:"%s/ucrt/x64"' % WINKIT_LIBS,
      '/LIBPATH:"%s/um/x64"' % WINKIT_LIBS,
    ])
  except:
    if not args.quiet:
      sys.stderr.write('Windows tools not available, Windows support disabled.\n')
    return
  try:
    LSQ('/usr/bin/convert')
  except:
    if not args.quiet:
      sys.stderr.write('Windows build requires ImageMagick (/usr/bin/convert).\n')
      sys.stderr.write('Windows support disabled.\n')
    return
  WINDOWS_ENABLED = True


def DetectGenericTools(args):
  global D8, D8_AVAILABLE, WEB_ENABLED, PICO_ICE_ENABLED
  try:
    D8 = LSQ('${HOME}/src/v8/v8/out/x64.release/d8')
    D8_AVAILABLE = True
  except:
    if not args.quiet:
      sys.stderr.write('V8 checkout in $HOME/src/v8 not found, '
                       'disabling asm.js tests.\n')
  global MINGW_ENABLED, MUSL_ENABLED
  if shutil.which(MUSL_CC):
    MUSL_ENABLED = True
  elif not args.quiet:
    sys.stderr.write('musl (x86_64-linux-musl-gcc, package musl-dev) not found, posix-static disabled.\n')
  if shutil.which(MINGW_CC) and shutil.which(MINGW_RC):
    MINGW_ENABLED = True
  elif not args.quiet:
    sys.stderr.write('MinGW (x86_64-w64-mingw32-gcc, windres) not found, windows-mingw disabled.\n')
  try:
    LSQ('/usr/bin/nodejs')
    WEB_ENABLED = True
  except:
    if not args.quiet:
      sys.stderr.write('/usr/bin/nodejs not found, disabling web.\n')
  try:
    LSQ('/usr/bin/arm-none-eabi-gcc')
    PICO_ICE_ENABLED = True
  except:
    if not args.quiet:
      sys.stderr.write('Missing package gcc-arm-none-eabi, pico-ice disabled.\n')


def FastOption():
  if FAST:
    return '-f'
  else:
    return ''


def SetVersions(**kwargs):
  versions.update(kwargs)


def SelectHeader():
  version = versions['version']
  stable = versions['stable']
  date = versions.get('date', 'unknown')
  return f"""
ninja_required_version = 1.1
VERSION = {version}
STABLE_VERSION = {stable}
DATE = {date}
"""


def InitOutput():
  global output
  output = f"""
src = {SRC_DIR}
dst = {DST_DIR}
ninjadir = {NINJA_DIR}
builddir = $dst
CFLAGS = {' '.join(CFLAGS)}
STRIP_ARGS = {' '.join(STRIP_ARGS)}
LIBS = {' '.join(LIBS)}
CXX = {CXX}
STRIP = {STRIP}

WIN_CL32 = {WIN_CL32}
WIN_CL64 = {WIN_CL64}
MINGW_CC = {MINGW_CC}
MUSL_CC = {MUSL_CC}
MINGW_RC = {MINGW_RC}
WIN_LINK32 = {WIN_LINK32}
WIN_LINK64 = {WIN_LINK64}
WIN_RC32 = {WIN_RC32}
WIN_RC64 = {WIN_RC64}

D8 = {D8}

WIN_CFLAGS = {' '.join(WIN_CFLAGS)}
WIN_LFLAGS32 = {' '.join(WIN_LFLAGS32)}
WIN_LFLAGS64 = {' '.join(WIN_LFLAGS64)}
WIN_LIBS = {' '.join(WIN_LIBS)}

rule config
  description = CONFIG
  command = $src/configure.py -q {FastOption()}

rule revstamp
  description = REVSTAMP
  command = $in $src $out

build $dst/gen/REVISION $dst/gen/REVSHORT: revstamp $src/tools/revstamp.py

rule importation
  description = IMPORTATION $in
  depfile = $out.d
  deps = gcc
  command = $src/tools/importation.py -i $in -o $out -I $dst -I $src $options \
  --depsout $depfile \
  -DVERSION=$VERSION \
  -DSTABLE_VERSION=$STABLE_VERSION \
  -DDATE=$DATE \
  -FREVISION=$dst/gen/REVISION \
  -FREVSHORT=$dst/gen/REVSHORT

rule compile
  description = CXX $in
  depfile = $out.d
  deps = gcc
  command = $CXX $CFLAGS $in -o $out $LIBS -MD -MF $depfile && $STRIP $STRIP_ARGS $out

rule compile_sim
  description = CXX_SIM $in
  depfile = $out.d
  deps = gcc
  command = $CXX -DLUGFORTH_SIM=1 $CFLAGS $in -o $out $LIBS -MD -MF $depfile && $STRIP $STRIP_ARGS $out

rule compile_jit
  description = CXX_JIT $in
  depfile = $out.d
  deps = gcc
  command = $CXX -DLUGFORTH_JIT=1 $CFLAGS $in -o $out $LIBS -MD -MF $depfile && $STRIP $STRIP_ARGS $out

rule compile_mini
  description = CXX_MINI $in
  depfile = $out.d
  deps = gcc
  command = $CXX -DLUGFORTH_MINI=1 $CFLAGS $in -o $out $LIBS -MD -MF $depfile && $STRIP $STRIP_ARGS $out

rule compile_win32
  description = WIN_CL32 $in
  deps = msvc
  command = $WIN_CL32 /showIncludes /nologo /c /Fo$out $WIN_CFLAGS $in | $src/tools/posixify.py && touch $out

rule compile_win64
  description = WIN_CL64 $in
  deps = msvc
  command = $WIN_CL64 /showIncludes /nologo /c /Fo$out $WIN_CFLAGS $in | $src/tools/posixify.py && touch $out

rule link_win32
  description = WIN_LINK32 $in
  command = $WIN_LINK32 /nologo /OUT:$out $WIN_LFLAGS32 $WIN_LIBS $in && touch $out && chmod a+x $out

rule link_win64
  description = WIN_LINK64 $in
  command = $WIN_LINK64 /nologo /OUT:$out $WIN_LFLAGS64 $WIN_LIBS $in && touch $out && chmod a+x $out

rule rc_win32
  description = WIN_RC32 $in
  command = $WIN_RC32 /nologo /i $src /fo $out $in && touch $out

rule compile_static
  description = MUSL_CC $in
  depfile = $out.d
  deps = gcc
  command = $MUSL_CC -O2 -fwrapv -fno-tree-vectorize -fno-tree-slp-vectorize -w -DLUGFORTH_MINIMAL -DLUGFORTH_STATIC -I $src -I $dst -static -no-pie -fno-stack-protector -ffunction-sections -fdata-sections -Wl,--gc-sections -Wl,--build-id=none -s $in -o $out -lm -MD -MF $depfile

rule static_syms
  description = STATIC_SYMS $out
  command = LUG_ROOT=$src/ python3 $src/tools/static_syms.py $out $flags

rule musl_sdl
  description = MUSL_SDL (SDL2 and X11 static, a few minutes the first time)
  command = sh $src/tools/build_musl_sdl.sh && touch $out
  pool = console

rule compile_static_sdl
  description = MUSL_CC (SDL2) $in
  depfile = $out.d
  deps = gcc
  command = $MUSL_CC -O2 -fwrapv -fno-tree-vectorize -fno-tree-slp-vectorize -w -DLUGFORTH_MINIMAL -DLUGFORTH_STATIC -DLUGFORTH_STATIC_SDL -I $src -I $dst -static -no-pie -fno-stack-protector -ffunction-sections -fdata-sections -Wl,--gc-sections -Wl,--build-id=none -s $in -o $out -L$dst/musl-deps/stage/usr/lib/x86_64-linux-gnu -L$dst/musl-deps/stage/usr/lib -lSDL2_mixer -lSDL2_ttf -lSDL2_image -lfreetype -lSDL2 -lasound -lXext -lX11 -lxcb -lXau -lm -pthread -MD -MF $depfile

rule cc_mingw
  description = MINGW_CC $in
  depfile = $out.d
  deps = gcc
  command = $MINGW_CC -O2 -fwrapv -w -DLUGFORTH_CONSOLE -I $src -I $dst -MD -MF $depfile -c $in -o $out

rule link_mingw
  description = MINGW_LINK $out
  command = $MINGW_CC -mconsole -static -s -o $out $in -luser32

rule rc_mingw
  description = MINGW_RC $in
  command = $MINGW_RC -I $src $in $out

rule rc_win64
  description = WIN_RC64 $in
  command = $WIN_RC64 /nologo /i $src /fo $out $in && touch $out

rule run
  description = RUN $in
  command = $in >$out

rule cmd
  description = CMD $out
  command = $cmd

rule resize
  description = RESIZE $size
  command = convert -resize $size $in $out

rule convert_image
  description = IMAGE_CONVERT $in
  command = convert $in $out

rule zip
  description = ZIP
  command = rm -f $out && cd $base && zip $relout $relin >/dev/null

rule copy
  description = COPY $in
  command = cp $in $out

rule gen_run
  description = GEN_RUN $script
  command = $script $options $infiles >$out

rule oneshot
  description = ONESHOT
  command = echo oneshot

# a failed test shows its failing lines: the output file is not always easy to read (a VM)
rule forth_test
  description = FORTH_TEST $test
  depfile = $out.d
  deps = gcc
  command = $src/tools/importation.py -i $test -o $out --depsout $depfile --no-out && ( $interp $forth $test >$out 2>&1 || ( grep -n -i -e fail -e error $out | head -20; tail -n 5 $out; exit 1 ) )

rule publish
  description = PUBLISH $pubpath
  command = $src/tools/publish.py --src $in --dst "$pubpath" \
  -DVERSION=$VERSION \
  -DSTABLE_VERSION=$STABLE_VERSION \
  -DDATE=$DATE \
  -FREVISION=$dst/gen/REVISION \
  -FREVSHORT=$dst/gen/REVSHORT >/dev/null 2>&1

rule clean
  description = CLEAN
  command = rm -rf $dst/

build clean: clean

rule all_clean
  description = ALL_CLEAN
  command = rm -rf $dst/ && rm build.ninja

build allclean: all_clean

pool serial
  depth = 1
"""


def Importation(target, source, header_mode='cpp', name=None, keep=False, deps=None, implicit=[], options=''):
  global output
  if keep:
    options += ' --keep-first-comment'
  if name:
    options += ' --name ' + name + ' --header ' + header_mode
  implicit = ' '.join(implicit)
  output += f'build {target}: importation {source} | $dst/gen/REVISION $dst/gen/REVSHORT {implicit}\n'
  if options:
    output += f'  options = {options}\n'
  if deps:
    output += f'  depfile = {deps}\n'
  return target


def Simple(op, target, source, implicit=[]):
  global output
  implicit = ' '.join(implicit)
  output += f'build {target}: {op} {source} | {implicit}\n'
  return target


def Compile(target, source, implicit=[]):
  return Simple('compile', target, source, implicit)


def CompileJit(target, source, implicit=[]):
  return Simple('compile_jit', target, source, implicit)


def CompileMini(target, source, implicit=[]):
  return Simple('compile_mini', target, source, implicit)


def CompileSim(target, source, implicit=[]):
  return Simple('compile_sim', target, source, implicit)


def CompileW32(target, source, implicit=[]):
  return Simple('compile_win32', target, source, implicit)


def CompileW64(target, source, implicit=[]):
  return Simple('compile_win64', target, source, implicit)


def LinkW32(target, source, implicit=[]):
  return Simple('link_win32', target, source, implicit)


def LinkW64(target, source, implicit=[]):
  return Simple('link_win64', target, source, implicit)


def ResizeImage(target, source, size, implicit=[]):
  global output
  Simple('resize', target, source, implicit)
  output += f'  size={size}\n'
  return target


def ConvertImage(target, source, implicit=[]):
  return Simple('convert_image', target, source, implicit)


def CompileStatic(target, source, implicit=[]):
  return Simple('compile_static', target, source, implicit)


def StaticSyms(target, flags='', implicit=[]):
  global output
  Simple('static_syms', target, '', implicit)
  output += f'  flags={flags}\n'
  return target


def MuslSdl(target):
  return Simple('musl_sdl', target, '')


def CompileStaticSdl(target, source, implicit=[]):
  return Simple('compile_static_sdl', target, source, implicit)


def CompileMingw(target, source, implicit=[]):
  return Simple('cc_mingw', target, source, implicit)


def LinkMingw(target, source, implicit=[]):
  return Simple('link_mingw', target, source, implicit)


def ResourceMingw(target, source, implicit=[]):
  return Simple('rc_mingw', target, source, implicit)


def CompileResource32(target, source, implicit=[]):
  return Simple('rc_win32', target, source, implicit)


def CompileResource64(target, source, implicit=[]):
  return Simple('rc_win64', target, source, implicit)


def Run(target, source, implicit=[]):
  return Simple('run', target, source, implicit)


def Zip(target, sources, base):
  global output
  ret = Simple('zip', target, ' '.join(sources))
  relin = ' '.join([os.path.relpath(i, base) for i in sources])
  relout = os.path.relpath(target, base)
  output += f'  base = {base}\n'
  output += f'  relout = {relout}\n'
  output += f'  relin = {relin}\n'
  return ret


def Alias(target, source):
  global output
  output += f'build {target}: phony {source}\n'
  return target


def Shortcut(target, source, command, **kwargs):
  return Alias(target, Command('$dst/gen/' + target + '.not', source, command, **kwargs))


def Copy(target, source):
  global output
  output += f'build {target}: copy {source}\n'
  return target


def GenRun(target, script, options, sources):
  sources = ' '.join(sources)
  global output
  output += f'build {target}: gen_run {script} {sources}\n'
  output += f'  options = {options}\n'
  output += f'  script = {script}\n'
  output += f'  infiles = {sources}\n'
  return target


def OneShot(target, source, command, pool=None):
  global output
  output += f'build {target}: oneshot {source}\n'
  output += f'  command = {command}\n'
  if pool:
    output += f'  pool = {pool}\n'
  return target


def ForthTest(target, forth, test, interp='', pool=None):
  global output
  output += f'build {target}: forth_test {forth} {test}\n'
  output += f'  forth = {forth}\n'
  output += f'  test = {test}\n'
  output += f'  interp = {interp}\n'
  if pool:
    output += f'  pool = {pool}\n'
  return target


def Command(target, source, command, implicit=[], pool=None):
  global output
  implicit = ' '.join(implicit)
  output += f'build {target}: cmd {source} | {implicit}\n'
  output += f'  cmd = {command}\n'
  if pool:
    output += f'  pool = {pool}\n'
  return target


def TestCommand(*args, **kwargs):
  return Command(*args, **kwargs)


def Publish(target, source, pubpath):
  global output
  implicit = ' '.join([
    '$src/tools/publish.py',
    '$dst/gen/REVISION',
    '$dst/gen/REVSHORT',
  ])
  output += f'build {target}: publish {source} | {implicit}\n'
  output += f'  pubpath = {pubpath}\n'
  return target


def Default(target):
  global defaults
  defaults.append(target)
  return target


class SkipFileException(Exception):
  pass


def Return():
  raise SkipFileException()


def Include(path):
  build_files.append(os.path.join('$src', path, 'BUILD'))
  path = os.path.join(ROOT_DIR, path, 'BUILD')
  data = open(path).read()
  try:
    exec(data)
  except SkipFileException:
    pass
  except Exception as e:
    sys.stderr.write('Failure in: ' + path + '\n')
    raise e


def Main():
  parser = argparse.ArgumentParser(
    prog='configure',
    description='Generate ninja.build')
  parser.add_argument('-q', '--quiet', action='store_true')
  parser.add_argument('-f', '--fast', action='store_true')
  args = parser.parse_args()
  global FAST
  FAST = args.fast
  DetectGenericTools(args)
  DetectWindowsTools(args)
  InitOutput()
  Include('.')
  header = SelectHeader()
  with open('build.ninja', 'w') as fh:
    fh.write(header)
    fh.write(output)
    fh.write(f'build all: phony ' + ' '.join(defaults) + '\n')
    fh.write('default all\n')
    fh.write(f'build $ninjadir/build.ninja: config $src/configure.py ' + ' '.join(build_files) + '\n')
  if not args.quiet:
    print('TO BUILD RUN: ninja')


if __name__ == '__main__':
  Main()

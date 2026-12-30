# Copyright 2024 Bradley D. Nelson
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

# Plain Raspberry Pi Pico (RP2040) and Pico 2 (RP2350) port, adapted by Luginfo10 from ports/pico-ice/BUILD.
# This port is not part of upstream uEforth and is not endorsed by its author.
# Shares the pico-sdk submodule (and its checkout rules) with pico-ice.

if not PICO_ICE_ENABLED:
  Return()

PICO_FILES = []
PICO_ZIP_FILES = []
# the C of the port: without them here a change would not rebuild the uf2
PICO_SOURCES = ['$src/ports/pico/' + f for f in (
    'CMakeLists.txt', 'main.c', 'builtins.h', 'flashfs.h', 'midi.h', 'mixer.h',
    'usb_descriptors.c', 'ym.h', 'ym2612_emu.h', 'sn76489_emu.h')]

# Main files.
PICO_ZIP_FILES += [
  Importation('$dst/pico/lugforth-pico/README.txt',
              '$src/ports/pico/README.txt'),
  Copy('$dst/pico/lugforth-pico/lugforth-pico.uf2',
       '$dst/pico/lugforth_pico.uf2'),
  Copy('$dst/pico/lugforth-pico/licenses/LICENSE', '$src/LICENSE'),
  Copy('$dst/pico/lugforth-pico/licenses/NOTICE', '$src/NOTICE'),
  Copy('$dst/pico/lugforth-pico/licenses/pico-sdk-LICENSE.TXT',
       '$src/ports/pico-ice/pico-sdk/LICENSE.TXT'),
]

# Build the uf2.
Command(' '.join(['$dst/pico/lugforth_pico.uf2',
                  '$dst/pico/lugforth_pico.err']),
        ' '.join(['$dst/pico/build.ninja',
                  '$dst/gen/pico_boot.h'] +
                 PICO_SOURCES),
        'ninja -C $dst/pico lugforth_pico >$dst/pico/lugforth_pico.err 2>&1')
Command(' '.join(['$dst/pico/build.ninja',
                  '$dst/pico/cmake.err']),
        ' '.join(['$src/ports/pico-ice/pico-sdk/README.md',
                  '$src/ports/pico-ice/pico-sdk/lib/tinyusb/README.rst']),
        'cmake $dst/pico -G Ninja -S ports/pico -B $dst/pico >$dst/pico/cmake.err 2>&1')

# Zip it.
PICO_FILES += [
  Zip('$dst/pico/lugforth-pico.zip', PICO_ZIP_FILES,
      base='$dst/pico/lugforth-pico'),
]

# The Raspberry Pi Pico 2 (RP2350, its ARM Cortex-M33 cores): the same sources, built
# for the board pico2 in out/pico2. Needs the pico-sdk 2.x.
PICO2_ZIP_FILES = [
  Importation('$dst/pico2/lugforth-pico2/README.txt',
              '$src/ports/pico/README.txt'),
  Copy('$dst/pico2/lugforth-pico2/lugforth-pico2.uf2',
       '$dst/pico2/lugforth_pico.uf2'),
  Copy('$dst/pico2/lugforth-pico2/licenses/LICENSE', '$src/LICENSE'),
  Copy('$dst/pico2/lugforth-pico2/licenses/NOTICE', '$src/NOTICE'),
  Copy('$dst/pico2/lugforth-pico2/licenses/pico-sdk-LICENSE.TXT',
       '$src/ports/pico-ice/pico-sdk/LICENSE.TXT'),
]
Command(' '.join(['$dst/pico2/lugforth_pico.uf2',
                  '$dst/pico2/lugforth_pico.err']),
        ' '.join(['$dst/pico2/build.ninja',
                  '$dst/gen/pico_boot.h'] +
                 PICO_SOURCES),
        'ninja -C $dst/pico2 lugforth_pico >$dst/pico2/lugforth_pico.err 2>&1')
Command(' '.join(['$dst/pico2/build.ninja',
                  '$dst/pico2/cmake.err']),
        ' '.join(['$src/ports/pico-ice/pico-sdk/README.md',
                  '$src/ports/pico-ice/pico-sdk/lib/tinyusb/README.rst']),
        'cmake $dst/pico2 -G Ninja -S ports/pico -B $dst/pico2 -DPICO_BOARD=pico2 >$dst/pico2/cmake.err 2>&1')
PICO_FILES += [
  Zip('$dst/pico2/lugforth-pico2.zip', PICO2_ZIP_FILES,
      base='$dst/pico2/lugforth-pico2'),
]

# Simulator.
PICO_FILES += [
  CompileSim('$dst/pico-sim/lugforth_pico_sim', '$src/ports/pico/main.c',
             implicit=['$dst/gen/pico_boot.h'])
]
Importation('$dst/gen/pico_boot.h', '$src/ports/pico/pico_boot.fs', name='boot')

# Main Alias.
Alias('pico', ' '.join(PICO_FILES))   # the Pico (RP2040) and the Pico 2 (RP2350)
if not FAST:
  Default('pico')

\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ Licensed under the Apache License, Version 2.0 (the "License");
\ you may not use this file except in compliance with the License.
\ You may obtain a copy of the License at
\
\     http://www.apache.org/licenses/LICENSE-2.0
\
\ Unless required by applicable law or agreed to in writing, software
\ distributed under the License is distributed on an "AS IS" BASIS,
\ WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
\ See the License for the specific language governing permissions and
\ limitations under the License.

needs ../../common/phase1.fs
needs ../baremetal/allocation.fs
needs ../../common/phase2.fs
needs ../../common/interpret_control.fs
needs ../baremetal/files.fs
needs ../../common/phase_filetools.fs
needs ../../common/phase_visual.fs
needs platform.fs
needs ../../common/lineedit.fs
needs ../../common/pager.fs
needs ../../lib/abc.fs
needs ../../common/flood.fs
needs ../baremetal/sdl2.fs
needs ../baremetal/terms.fs
needs ../baremetal/autoboot.fs
needs ../efi/sound_ini.fs   \ lugforth.ini: the mouse speed (mouse-save), read at boot
needs ../../common/layers.fs   \ after autoboot.fs: it hooks the boot prompt
needs layers_start.fs
needs ../../common/fini.fs

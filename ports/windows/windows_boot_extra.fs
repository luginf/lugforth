\ Copyright 2023 Bradley D. Nelson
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

needs windows_dirs.fs
needs ../../common/lug.fs   \ name.lug read and written as a folder (common/vfs.fs)
needs ../../common/lineedit.fs
needs ../posix/eval_copy.fs
needs windows_launch.fs
needs windows_sdl2.fs
needs ../posix/ui.fs
needs windows_term.fs
needs windows_vt.fs
needs windows_user.fs
needs windows_gdi.fs
needs windows_messages.fs
needs graphics.fs
needs ../../common/layers.fs   \ every word is defined; before autoboot.fs, as on posix
needs layers_start.fs

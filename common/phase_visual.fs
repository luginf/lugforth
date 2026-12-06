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

( visual and blocks-editor, built in: the boots with no lib/ folder to read them from )
\ The POSIX boots leave them in lib/ (lib-needs, ports/posix/lib_stubs.fs); the others have no
\ lib-needs, so they read the same files here, after phase_filetools.fs.

needs ../lib/visual.fs
needs ../lib/blocks_editor.fs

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

\ The words of the DOS port go in the layers (common/layers.fs). A bare start (no
\ program on the command line, not a turnkey) has a prompt of forth, shell and apps.
internals definitions also internals   \ twice: a layer name takes the top of the order

lugforth definitions
layer{
  lz-buf lz-run default-key? home bundle-name
}layer
shell definitions
layer{
  md rd
}layer
\ rpi: `also rpi` stays typable at the prompt (no comment inside layer{ }layer:
\ it would read \ as a name to move)
apps definitions
layer{
  azerty qwerty turnkey turnkey-file
  dos rpi
}layer

internals definitions
: dos-boot ( -- )   argc 1 = bundle-name nip 0= and to lay-bare  lay-boot ;
' dos-boot boot-prompt !
only forth definitions

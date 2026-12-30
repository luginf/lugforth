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

\ The words of the Windows port go in the layers (common/layers.fs). As on posix, a bare
\ start (lugforth, lugforth --gui: mark-bare in ports/posix/autoboot.fs) has a prompt of
\ forth, shell and apps.
internals definitions also internals   \ twice: a layer name takes the top of the order

lugforth definitions
layer{
  in-mode csbi input-key? inrn inrec default-key? win-path dir-pattern find-next
  lazy-run lazy-buf lib-run lib-include lib-included lib-place lib-abs lib-join
}layer
shell definitions
layer{
  dir
}layer
\ windows in apps: `also windows` stays typable at the prompt
\ (no comment inside layer{ }layer: it would read \ as a name to move)
apps definitions
layer{
  gui windows
}layer

only forth definitions

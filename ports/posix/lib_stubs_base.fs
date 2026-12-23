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

( The words that load a library of lib/ the first time they are used: in the mini too )
\ visual and blocks-editor are names of the language, but their code is in lib/visual.fs and
\ lib/blocks_editor.fs (lib-include: a folder, lugforth-lib.zip or the zip glued to lugforth).
\ Each file redefines the word, so the next use goes straight to the real one.

: visual ( -- )   \ the visual editor: visual, then edit file
   s" visual.fs" lib-include  s" visual" lib-again ;
: blocks-editor ( "n" -- )   \ full screen editor of block n, or of the block last listed
   s" blocks_editor.fs" lib-include  s" blocks-editor" lib-again ;

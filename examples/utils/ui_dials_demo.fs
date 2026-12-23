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

\ Four dials in a window: the library ui_dials.fs on its own.
\   lugforth examples/utils/ui_dials_demo.fs
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md). Drag a dial up or down; the last one
\ takes six positions only.

ui
include ui_dials.fs

: name ( i -- a u )
   dup 0 = if drop s" VOLUME" exit then
   dup 1 = if drop s" TONE" exit then
   dup 2 = if drop s" SPEED" exit then
   drop s" SIX STEPS" ;
: text ( i -- a u )   dial@ 0 <# #s #> ;
: changed ( i -- )   drop ;

s" Dials" ui-window
4 2 ' name ' text ' changed dials-init
5 3 dial-steps!   50 0 dial!   50 1 dial!   20 2 dial!   40 3 dial!
dials-canvas
ui-run
bye

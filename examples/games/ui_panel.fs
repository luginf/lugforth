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
\ The panel at the right of a game (the ui words): closed at first, opened and
\ closed by an item of the menu, closed by the cross at its top right. The
\ choice is kept (ui_prefs.fs: call prefs-app before panel-load).
\   ui-col[ panel-cross panel ]ui-col  ui-last panel-is
\   s" Side panel" ' side-panel! ui-check-item to panel-tick
\   panel-load                         at the end of the build

include ui_prefs.fs

0 value panel-box   0 value panel-tick
0 value panel-open
: panel-apply ( -- )
   panel-box if panel-open panel-box ui-visible! then
   panel-tick if panel-open panel-tick ui-value! then ;
: panel-set ( f -- )
   0<> to panel-open  panel-open 1 and s" panel" pref!  panel-apply ;
: side-panel! ( -- )   panel-open 0= panel-set ;
: panel-close ( -- )   0 panel-set ;
: panel-cross ( -- )   \ the row at the top of the panel
   ui-row[
     s" " ui-label  ui-last ui-stretch
     s" ×" ['] panel-close ui-button
   ]ui-row ;
: panel-is ( w -- )   to panel-box ;
: panel-load ( -- )   0 s" panel" pref@ 0<> to panel-open  panel-apply ;

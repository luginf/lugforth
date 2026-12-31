\ Copyright 2022 Bradley D. Nelson
\ Modifications Copyright 2026 Luginfo10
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

web definitions

: web-type ( a n -- ) web-type-raw if pause then ;
' web-type is type
: web-key ( -- n ) begin pause? if pause else yield then web-key-raw dup 0< 0= if exit then drop again ;
' web-key is key
: web-key? ( -- f ) pause? if pause else yield then web-key?-raw ;
' web-key? is key?
' web-terminate is terminate

0 value session?

( ---- include: a file served beside the page ---- )
JSWORD: web-fetch-start { a n }
  var f = context.fetched = {done: false, data: null};
  var name = GetString(a, n);
  // the files beside the page are flat: a name that goes up a folder is looked for there
  if (name.indexOf('../') === 0) { name = name.slice(name.lastIndexOf('/') + 1); }
  // run.html (play.html) serves the files dropped on it
  if (window.lugHost) {
    window.lugHost.fetch(GetString(a, n)).then(function(d) { f.data = d; f.done = true; });
    return;
  }
  fetch(name).then(function(r) {
    if (!r.ok) { throw new Error(r.status); }
    return r.arrayBuffer();
  }).then(function(b) {
    f.data = new Uint8Array(b);
    f.done = true;
  }).catch(function() { f.done = true; });
~
JSWORD: web-fetched? { -- f }
  return context.fetched.done ? -1 : 0;
~
JSWORD: web-fetched-length { -- n }
  return context.fetched.data ? context.fetched.data.length : -1;
~
JSWORD: web-fetched-copy { a }
  u8.set(context.fetched.data, a);
~
JSWORD: web-fetch-end { }
  if (window.lugHost) { window.lugHost.end(); }
~
also forth definitions previous   ( include is a word of forth )
: included { a n -- }
  a n web-fetch-start   begin yield web-fetched? until
  web-fetched-length { len }
  len 0< if ." include: no file " a n type cr -38 throw then
  here { buf } len allot   buf web-fetched-copy
  buf len ['] evaluate with-layers   \ a file runs with every layer, as on posix
  web-fetch-end ;
: include ( "name" -- )   bl parse included ;
web definitions

: upload-file ( a n -- )
   upload-start
   begin yield upload-done? until
   upload-success? assert
;

: upload ( "filename" ) bl parse dup assert upload-file ;

: include-file { a n -- }
  0 0 a n session? getItem { len }
  here { buf } len allot
  buf len a n session? getItem len = assert
  buf len evaluate
;

: cat ( "filename" )
  bl parse { name name# }
  0 0 name name# session? getItem { len }
  here len name name# session? getItem len = assert
  here len type
;

: download ( "filename" )
  bl parse { name name# }
  0 0 name name# session? getItem { len }
  here len name name# session? getItem len = assert
  here len s" application/octet-stream"
    name name# raw-download
;

: ls
  session? keyCount 0 ?do
    pad 80 i session? getKey pad swap type cr
  loop
;

: rm   bl parse session? removeItem ;

: import
  s" _temp.fs" 2dup upload-file
  2dup >r >r include-file
  r> r> session? removeItem
;

: yielding  begin pause yield again ;
' yielding 10 10 task yielding-task
yielding-task start-task

: serial
  begin
    pause
    begin serial-key-raw dup 0< 0= while emit repeat drop
    begin key? while key >r rp@ 1 serial-type rdrop repeat
  again
;

forth definitions

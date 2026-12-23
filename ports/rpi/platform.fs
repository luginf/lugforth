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

( Add a yielding task so pause yields )
internals definitions
: yield-step   raw-yield yield ;
' yield-step 100 100 task yield-task
yield-task start-task
forth definitions

( Basic I/O: the PL011 UART, see main.c. Files: fat.h, see files.fs. )
also internals definitions
: setup-saving-base ;  ( no saved image )
variable last-key  -1 last-key !
forth definitions internals
: default-type ( a n -- ) raw-type ;
: default-key? ( -- f )
   last-key @ 0< if 1000 getchar_timeout_us last-key ! then
   last-key @ 0< 0=
;
: default-key ( -- ch )
   begin default-key? 0= while pause repeat
   last-key @ -1 last-key !
;
previous

' default-type is type
' default-key is key
' default-key? is key?
' raw-terminate is terminate
-1 echo !

( The board: name, timer, and the Pi's GPIO, memory-mapped 32-bit registers )
vocabulary rpi   rpi definitions
transfer rpi-builtins
: ?gpio   gpio-base 0= if -21 throw then ;   ( qemu virt has no Pi GPIO )
: gpio-mode ( mode pin -- )   ( 0 input, 1 output, 4 alt0 ... )
   ?gpio 10 /mod 4 * gpio-base + swap 3 *
   rot over lshift -rot 7 swap lshift invert
   over ul@ and rot or swap l! ;
: gpio-reg ( pin offset -- mask a )
   ?gpio swap 32 /mod 4 * rot + gpio-base + >r 1 swap lshift r> ;
: gpio-on ( pin -- )    $1c gpio-reg l! ;
: gpio-off ( pin -- )   $28 gpio-reg l! ;
: gpio@ ( pin -- f )    $34 gpio-reg ul@ and 0<> ;
forth definitions

( Keyboard layout of the console: US by default, or French AZERTY with AltGr )
also rpi
: azerty ( -- )   1 keyboard! ;
: qwerty ( -- )   0 keyboard! ;
previous

( Size of the console on the screen: 1 is 640x480, 2 is 1280x960, 3 is 1920x1440 )
also rpi
: console-zoom ( n -- )   con-zoom! ;
previous

( Speed of a USB mouse: percent of a screen pixel per count of the device, 100 by default )
also rpi
: mouse-speed ( n -- )   mouse-speed! ;
previous

( The current directory of the disk: cd, pwd )
also rpi
: cd ( "dir" -- )   bl parse chdir if ." no such directory" cr then ;
: pwd ( -- )   getcwd type cr ;
: md ( "dir" -- )   bl parse mkdir if ." cannot make the directory" cr then ;
: rd ( "dir" -- )   bl parse rmdir if ." cannot remove the directory (not empty?)" cr then ;
previous

( The editors ed and writhdeck, from the disk: /lib/editor.fs and /lib/writhdeck.fs )
\ The first use includes the file, which redefines the word, then runs it with
\ the file name typed. The console is the terminal: 80 columns by 30 rows.
: form ( -- rows cols ) 30 80 ;
create lz-buf 300 allot
: lz-run ( na nn wa wn -- )   \ evaluates "word name"
  { na nn wa wn }
  wa lz-buf wn cmove  32 lz-buf wn + c!  na lz-buf wn + 1+ nn cmove
  lz-buf wn 1+ nn + ['] evaluate with-layers ;
: ed ( "file" -- )   \ edit a file
  bl parse 200 min { na nn }
  s" /lib/editor.fs" included
  na nn s" ed" lz-run ;
: writhdeck ( "file" -- )   \ edit a text for writing; no name opens the file browser
  bl parse 200 min { na nn }
  s" /lib/writhdeck.fs" included
  na nn s" writhdeck" lz-run ;

( paste: a whole file over the serial line, evaluated as include would )
\ Without an SD card: send `paste`, then the text, then Ctrl-D (4). The
\ text is kept and evaluated at once, so strings and comments may span
\ lines (r~ ... ~ tunes, for example), which line by line sending breaks.
\ tools/baremetal_qemu_run.py sends files this way.
262144 value paste-max
: paste ( -- )
  paste-max allocate throw 0 { buf n }
  begin key dup 4 <> while
    n paste-max < if buf n + c! n 1+ to n else drop then
  repeat drop
  buf n ['] evaluate ['] with-layers catch  buf free drop  throw ;

( ls with no card: say so, rather than a bare ERROR; common/filetools.fs )
internals definitions also rpi
: ls-no-disk ( -- )
  disk? if exit then
  ." no SD card (under QEMU, make -C ports/rpi run, screen or gui give one:" cr
  ." out/rpi/disk.img, the files of make stage; unless DISK= is empty)" cr ;
' ls-no-disk 'ls-why !
previous forth definitions

( USB: the devices found at boot, and how their polls went; see usb.h )
also rpi
: usb-devices ( -- ) usb-report type ;
: sd-report ( -- ) sd-report-text type ;   ( the SD card and its volume; see storage.h )
previous

( Setup entry )
internals also rpi
: ok   ." Lugforth (" board type ." )" raw-ok ;
previous forth

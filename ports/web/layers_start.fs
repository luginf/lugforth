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

\ The words of the web port go in the layers (common/layers.fs). A page with no Forth
\ script (terminal.html) starts bare, as a bare lugforth: forth, shell and apps. A page
\ that runs a script (a game, ?run=) keeps every layer, for the script and after it.
internals definitions also internals   \ twice: a layer name takes the top of the order

lugforth definitions
layer{
  colors web fill32 >name >link >link& >size >params >name-length >flags >flags& CALL
  FP@ FP! FNIP F= F> F<> F<= F>= 1/F SFLOAT PI rdrop -rot <= >= nl 4* 4/ cell/ 3dup
  current #tib context latestxt U/MOD ARSHIFT SL@ UL@ SW@ UW@ L! W! SP@ SP! RP@ RP!
  CELL (FIND)
}layer
apps definitions
layer{
  graphic console-colors line box dot plot lineto paint hline frame disc circle cls
  color rgb rgba alpha ink black white red green blue yellow cyan magenta orange
  purple pink brown gray
}layer

internals definitions
: web-boot ( -- )   [ web ] scripts# [ forth ] 0= to lay-bare  lay-boot ;
' web-boot boot-prompt !
only forth definitions

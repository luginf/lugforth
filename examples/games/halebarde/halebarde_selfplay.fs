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

\ The computer against itself, to measure the levels and the rules:
\   lugforth examples/games/halebarde/halebarde_selfplay.fs
\ Set before loading it:  games-to-play  white-level  black-level  twin
\   20 constant games-to-play   include .../halebarde_selfplay.fs
\ and rule (0 to 3, see halebarde.fs).
\ A game without a winner after turn-cap turns is a draw.

include halebarde.fs

[defined] games-to-play 0= [if] 10 constant games-to-play [then]
[defined] white-level 0= [if] 3 constant white-level [then]
[defined] black-level 0= [if] 3 constant black-level [then]
[defined] twin 0= [if] 0 constant twin [then]
[defined] turn-cap 0= [if] 160 constant turn-cap [then]
[defined] rule 0= [if] 2 constant rule [then]
[defined] long-search [if] -1 to beam-always [then]
twin to twin-rule   rule to turn-rule

variable white-wins   variable black-wins   variable draws
variable turns-won    variable invaders
variable all-turns    variable all-actions    variable late-turns
: one-game ( -- )
   new-game
   begin winner 0<  st-turns c@ turn-cap <  and while
     side if black-level else white-level then to level
     think-turn  st-turns c@ 1 > if dup all-actions +!  1 late-turns +! then
     0 ?do i turn@ play-action loop
     winner 0< if end-turn then
   repeat
   winner case
     0 of 1 white-wins +!  st-turns c@ turns-won +! endof
     1 of 1 black-wins +!  st-turns c@ turns-won +! endof
     1 draws +!
   endcase
   st-turns c@ all-turns +!
   0 entered 1 entered + invaders +! ;
: .tenths ( n d -- )   >r 10 * r> / s>d <# # [char] . hold #s #> type ;
: match ( -- )
   games-to-play 0 ?do one-game [char] . emit loop cr
   ." white (level " white-level 0 .r ." ) " white-wins @ .
   ."  black (level " black-level 0 .r ." ) " black-wins @ .
   ."  draws " draws @ . cr
   ." turns a game: " all-turns @ games-to-play / .
   ." ; actions a turn: " all-actions @ late-turns @ .tenths cr
   white-wins @ black-wins @ + ?dup if ." turns of a won game: " turns-won @ swap / . cr then
   ." watchmen entered per game, out of 8: " invaders @ 10 * games-to-play / s>d <# # [char] . hold #s #> type cr ;
match
bye

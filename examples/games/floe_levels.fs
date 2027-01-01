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

\ Levels of Floe, drawn by floe_make.fs: see floe.fs for the letters. The line after a level is
\ its shortest solution: the game counts your moves against it, and can play it (h).

s" ##############" fl-row
s" #.......o....#" fl-row
s" #.......P.o..#" fl-row
s" #.....##.....#" fl-row
s" #.S...##.....#" fl-row
s" #o#.#....#.#.#" fl-row
s" #.#.#....#.#.#" fl-row
s" ###........###" fl-row
s" ##..........##" fl-row
s" ##############" fl-row
s" ruld" fl-solution   \ 4 moves

s" ##############" fl-row
s" #..#......#S.#" fl-row
s" #..o.........#" fl-row
s" #...P......o.#" fl-row
s" #............#" fl-row
s" ##o.##..##..##" fl-row
s" ##..#....#..##" fl-row
s" #...##..##...#" fl-row
s" #.#.#....#.#.#" fl-row
s" ##############" fl-row
s" rlurdru" fl-solution   \ 7 moves

s" ##############" fl-row
s" #.##........##" fl-row
s" #o...#####..##" fl-row
s" #..#...##....#" fl-row
s" #........o..S#" fl-row
s" #............#" fl-row
s" #o...##...#P.#" fl-row
s" ##..#####....#" fl-row
s" ##....o...##.#" fl-row
s" ##############" fl-row
s" dludluld" fl-solution   \ 8 moves

s" ##############" fl-row
s" #............#" fl-row
s" #.#...##.#...#" fl-row
s" #o....#..#...#" fl-row
s" #.#.o#.....#.#" fl-row
s" #.#.....#..#.#" fl-row
s" #...#..#.....#" fl-row
s" #oS.#.##...#.#" fl-row
s" #...........P#" fl-row
s" ##############" fl-row
s" lurRUld" fl-solution   \ 7 moves

s" ##############" fl-row
s" ##.##..#.#...#" fl-row
s" ##.#.P##....o#" fl-row
s" #.S...##.....#" fl-row
s" #............#" fl-row
s" #............#" fl-row
s" #.....##.....#" fl-row
s" #.oo..##..#.##" fl-row
s" #o..#.#..##.##" fl-row
s" ##############" fl-row
s" ldldLuru" fl-solution   \ 8 moves

s" ##############" fl-row
s" #..#o.....#..#" fl-row
s" #.....o.....o#" fl-row
s" #..o.........#" fl-row
s" ##...####...##" fl-row
s" #............#" fl-row
s" #............#" fl-row
s" #.P..####....#" fl-row
s" ####..##.S####" fl-row
s" ##############" fl-row
s" rudULurdl" fl-solution   \ 9 moves

s" ##############" fl-row
s" #o...........#" fl-row
s" #..###..###..#" fl-row
s" ##.##....##.##" fl-row
s" #.o...o......#" fl-row
s" #.....##.....#" fl-row
s" #..##....##..#" fl-row
s" #.###.P..###.#" fl-row
s" #.So.........#" fl-row
s" ##############" fl-row
s" dlruLUlul" fl-solution   \ 9 moves

s" ##############" fl-row
s" #............#" fl-row
s" #............#" fl-row
s" #...#....#.P.#" fl-row
s" #..........o.#" fl-row
s" ##.o.oS.o...##" fl-row
s" ##..##o.##..##" fl-row
s" ###.##..##.###" fl-row
s" #............#" fl-row
s" ##############" fl-row
s" duRUldlurd" fl-solution   \ 10 moves

s" ##############" fl-row
s" ##........S.##" fl-row
s" ##..........##" fl-row
s" #.o..........#" fl-row
s" #...##..##...#" fl-row
s" #...##..##P..#" fl-row
s" ###.##..##.###" fl-row
s" #...........o#" fl-row
s" ###....oo.o###" fl-row
s" ##############" fl-row
s" dluldrDLdr" fl-solution   \ 10 moves

s" ##############" fl-row
s" #..P##.......#" fl-row
s" #.#S#........#" fl-row
s" #.o.o..##....#" fl-row
s" ##....##....##" fl-row
s" ##....##....##" fl-row
s" #..o.##.....o#" fl-row
s" #........#.#.#" fl-row
s" #....o..##...#" fl-row
s" ##############" fl-row
s" ldrDLUldrur" fl-solution   \ 11 moves

s" ##############" fl-row
s" ###........###" fl-row
s" #....P.......#" fl-row
s" ###..#..#..###" fl-row
s" ##.o.####...##" fl-row
s" #.....##S....#" fl-row
s" #............#" fl-row
s" #.....o.o....#" fl-row
s" ###......o.###" fl-row
s" ##############" fl-row
s" urdluRDLDLdr" fl-solution   \ 12 moves

s" ##############" fl-row
s" #....o.......#" fl-row
s" #..S.........#" fl-row
s" #..o...o.....#" fl-row
s" #.##.#..#.##.#" fl-row
s" #..o.#..#....#" fl-row
s" #....####....#" fl-row
s" #.##o.##.P##.#" fl-row
s" #.##...o..##.#" fl-row
s" ##############" fl-row
s" uURldrlDLdrdr" fl-solution   \ 13 moves

s" ##############" fl-row
s" ##..##.o.#..##" fl-row
s" #......#.#.###" fl-row
s" #..o........S#" fl-row
s" #..o.......o.#" fl-row
s" #.o..........#" fl-row
s" #...........P#" fl-row
s" ###.#.#......#" fl-row
s" ##..#...##..##" fl-row
s" ##############" fl-row
s" ulLDLdrulurur" fl-solution   \ 13 moves

s" ##############" fl-row
s" ##...........#" fl-row
s" #.....P.S#...#" fl-row
s" #..o...###...#" fl-row
s" ##..#..##....#" fl-row
s" #....##..#o.##" fl-row
s" #...###....o.#" fl-row
s" #...#........#" fl-row
s" #...o...o..o##" fl-row
s" ##############" fl-row
s" uldruULlDRdru" fl-solution   \ 13 moves

s" ##############" fl-row
s" #.#.P####..#.#" fl-row
s" #o#........#.#" fl-row
s" #.....S......#" fl-row
s" #..o......o..#" fl-row
s" #............#" fl-row
s" #..###..###o.#" fl-row
s" #o#.##..##.#.#" fl-row
s" #....o.......#" fl-row
s" ##############" fl-row
s" drRulDrUludrul" fl-solution   \ 14 moves

s" ##############" fl-row
s" #....##......#" fl-row
s" #............#" fl-row
s" #...#.o..#...#" fl-row
s" #.....o#.....#" fl-row
s" #.....#S.....#" fl-row
s" #...#.Po.#...#" fl-row
s" #.....o...o..#" fl-row
s" #......##....#" fl-row
s" ##############" fl-row
s" rdlruldlRULDrd" fl-solution   \ 14 moves

s" ##############" fl-row
s" #.#####......#" fl-row
s" #oP.#...#....#" fl-row
s" #.##.oo.##...#" fl-row
s" #...#oo.##...#" fl-row
s" #...##...#...#" fl-row
s" #...##..S.##.#" fl-row
s" #.o..#...#...#" fl-row
s" #....o.#####.#" fl-row
s" ##############" fl-row
s" ldrluLDLdrdruld" fl-solution   \ 15 moves

s" ##############" fl-row
s" #.#.#....#.#.#" fl-row
s" #..o##..##...#" fl-row
s" #...#....#...#" fl-row
s" #...#....#..o#" fl-row
s" #...#o.o.#...#" fl-row
s" #............#" fl-row
s" #...S.......P#" fl-row
s" #..oo.##.....#" fl-row
s" ##############" fl-row
s" LlurdruRDLUrdru" fl-solution   \ 15 moves

s" ##############" fl-row
s" #........#..##" fl-row
s" #.##...####.##" fl-row
s" ###.........S#" fl-row
s" #..oo#...#..o#" fl-row
s" #..P#...#....#" fl-row
s" #..o....o..###" fl-row
s" ##.####o..##.#" fl-row
s" ##..#..o.....#" fl-row
s" ##############" fl-row
s" LurldrDRurdlDdld" fl-solution   \ 16 moves

s" ##############" fl-row
s" #......o.....#" fl-row
s" #o....o.o...o#" fl-row
s" #............#" fl-row
s" ##.#....o.#P##" fl-row
s" ##..#....#..##" fl-row
s" #............#" fl-row
s" #.#S.......#.#" fl-row
s" #...##..##...#" fl-row
s" ##############" fl-row
s" dRURUulruLldlur" fl-solution   \ 15 moves

s" ##############" fl-row
s" #S......o....#" fl-row
s" ##o.##..##..##" fl-row
s" ##..#....#..##" fl-row
s" ##....##....##" fl-row
s" #....o.......#" fl-row
s" #P##.o....##.#" fl-row
s" #..#......#..#" fl-row
s" #o......o..o.#" fl-row
s" ##############" fl-row
s" dRDRDrLDlURUulur" fl-solution   \ 16 moves

s" ##############" fl-row
s" #..#......#..#" fl-row
s" #.#.....P..#S#" fl-row
s" #.#..o....o#.#" fl-row
s" #............#" fl-row
s" #.o.######.o.#" fl-row
s" #.....##.....#" fl-row
s" #.o...##.....#" fl-row
s" #.o.######oo.#" fl-row
s" ##############" fl-row
s" rdDruLdUluldlLDru" fl-solution   \ 17 moves

s" ##############" fl-row
s" #.#........#.#" fl-row
s" #....P.....o.#" fl-row
s" #......S.....#" fl-row
s" #.#........#.#" fl-row
s" #.o..........#" fl-row
s" #.....o.o...o#" fl-row
s" #.#...o....#o#" fl-row
s" ####......####" fl-row
s" ##############" fl-row
s" urdlRDLurRUulDLdrd" fl-solution   \ 18 moves

s" ##############" fl-row
s" #........o..o#" fl-row
s" ###........###" fl-row
s" #..oo.##.....#" fl-row
s" #....####....#" fl-row
s" #..........P.#" fl-row
s" #....#.o#.o..#" fl-row
s" #..#......#..#" fl-row
s" #..#o....S#..#" fl-row
s" ##############" fl-row
s" lururUldDlLdRUlDru" fl-solution   \ 18 moves


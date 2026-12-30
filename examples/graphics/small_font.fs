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

\ Letters of 5 x 7 squares, finer than tiny_font.fs for the same width on the
\ screen. Drawn with small-box, a run of lit squares in one go.
\   x y s" Hello" 2 small-type   ( squares of 2 pixels )
\ Capitals, digits and - + ( ) , . : / % ! ? ' ; small letters are drawn as
\ capitals, any other character as a space. A character is 6 squares wide.

defer small-box ( x y w h -- )   ' box is small-box
create small-glyphs 96 7 * allot   small-glyphs 96 7 * erase
: small-bits ( a -- v )   \ the 5 dots at a, the left one in bit 4
  0 5 0 do  2*  over i + c@ [char] # = 1 and or  loop nip ;
: small: ( "c" "35 dots" -- )   ( the 7 rows of 5 dots, # lit )
  parse-name drop c@ 32 - 7 * small-glyphs +  parse-name drop
  7 0 do
    dup i 5 * + small-bits  2 pick i + c!
  loop 2drop ;
small: A .###.#...##...#######...##...##...#
small: B ####.#...##...#####.#...##...#####.
small: C .###.#...##....#....#....#...#.###.
small: D ####.#...##...##...##...##...#####.
small: E ######....#....####.#....#....#####
small: F ######....#....####.#....#....#....
small: G .###.#...##....#.####...##...#.####
small: H #...##...##...#######...##...##...#
small: I .###...#....#....#....#....#...###.
small: J ..###...#....#....#....#.#..#..##..
small: K #...##..#.#.#..##...#.#..#..#.#...#
small: L #....#....#....#....#....#....#####
small: M #...###.###.#.##.#.##...##...##...#
small: N #...##...###..##.#.##..###...##...#
small: O .###.#...##...##...##...##...#.###.
small: P ####.#...##...#####.#....#....#....
small: Q .###.#...##...##...##.#.##..#..##.#
small: R ####.#...##...#####.#.#..#..#.#...#
small: S .#####....#.....###.....#....#####.
small: T #####..#....#....#....#....#....#..
small: U #...##...##...##...##...##...#.###.
small: V #...##...##...##...##...#.#.#...#..
small: W #...##...##...##.#.##.#.##.#.#.#.#.
small: X #...##...#.#.#...#...#.#.#...##...#
small: Y #...##...#.#.#...#....#....#....#..
small: Z #####....#...#...#...#...#....#####
small: 0 .###.#...##..###.#.###..##...#.###.
small: 1 ..#...##....#....#....#....#...###.
small: 2 .###.#...#....#...#...#...#...#####
small: 3 #####...#...#.....#.....##...#.###.
small: 4 ...#...##..#.#.#..#.#####...#....#.
small: 5 ######....####.....#....##...#.###.
small: 6 ..##..#...#....####.#...##...#.###.
small: 7 #####....#...#...#...#....#....#...
small: 8 .###.#...##...#.###.#...##...#.###.
small: 9 .###.#...##...#.####....#...#..##..
small: - ...............#####...............
small: + .......#....#..#####..#....#.......
small: ( ...#...#...#....#....#.....#.....#.
small: ) .#.....#.....#....#....#...#...#...
small: , .....................##....#...#...
small: . ..........................##...##..
small: : ......##...##........##...##.......
small: / .........#...#...#...#...#.........
small: % ##...##..#...#...#...#...#..##...##
small: ! ..#....#....#....#....#.........#..
small: ? .###.#...#....#...#...#.........#..
small: ' ..#....#...#.......................
: small-row {: bits x y s | from :}   ( bits x y s -- )
  -1 to from
  6 0 do
    bits 16 i rshift and ( the 5th bit is the left one ) 0<> i 5 < and if
      from 0< if i to from then
    else
      from 0< 0= if x from s * +  y  i from - s *  s small-box  -1 to from then
    then
  loop ;
: small-char {: c x y s | g :}   ( c x y s -- )
  c [char] a [char] z 1+ within if c 32 - to c then
  c 32 - to g   g 0 96 within 0= if exit then
  g 7 * small-glyphs + to g
  7 0 do  g i + c@  x  y i s * +  s small-row  loop ;
: small-width ( n s -- pixels ) 6 * * ;
: small-type {: x y a n s :}   ( x y a n s -- )
  n 0 ?do  a i + c@  x i s 6 * * +  y s small-char  loop ;

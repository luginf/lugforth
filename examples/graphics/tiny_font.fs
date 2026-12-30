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

\ Letters of 3 x 5 squares drawn with box, so that a gfx program shows
\ text without gfx-font (which the web page and some boots do not have).
\   x y s" Hello" 2 tiny-type   ( squares of 2 pixels, in the current color )
\ Capitals, digits, space and - + ( ) , . / : % x; small letters are drawn
\ as capitals, any other character as a space.

defer tiny-box ( x y w h -- )   ' box is tiny-box   \ OpenGL may draw them otherwise
create tiny-glyphs 96 cells allot   tiny-glyphs 96 cells erase
: tiny: ( "c" "15 dots" -- )   ( the 5 rows of 3 dots, # lit )
  parse-name drop c@ 32 - cells tiny-glyphs + >r
  parse-name drop 0  15 0 do  2*  over i + c@ [char] # = 1 and or  loop nip
  r> ! ;
tiny: A .#.#.#####.##.#   tiny: B ##.#.###.#.###.   tiny: C .###..#..#...##
tiny: D ##.#.##.##.###.   tiny: E ####..##.#..###   tiny: F ####..##.#..#..
tiny: G .###..#.##.#.##   tiny: H #.##.#####.##.#   tiny: I ###.#..#..#.###
tiny: J ..#..#..##.#.#.   tiny: K #.##.###.#.##.#   tiny: L #..#..#..#..###
tiny: M #.########.##.#   tiny: N ##.#.##.##.##.#   tiny: O .#.#.##.##.#.#.
tiny: P ##.#.###.#..#..   tiny: Q .#.#.##.###..##   tiny: R ##.#.###.#.##.#
tiny: S .###...#...###.   tiny: T ###.#..#..#..#.   tiny: U #.##.##.##.####
tiny: V #.##.##.##.#.#.   tiny: W #.##.########.#   tiny: X #.##.#.#.#.##.#
tiny: Y #.##.#.#..#..#.   tiny: Z ###..#.#.#..###   tiny: 0 ####.##.##.####
tiny: 1 .#.##..#..#.###   tiny: 2 ###..#####..###   tiny: 3 ###..####..####
tiny: 4 #.##.####..#..#   tiny: 5 ####..###..####   tiny: 6 ####..####.####
tiny: 7 ###..#..#..#..#   tiny: 8 ####.#####.####   tiny: 9 ####.####..####
tiny: - ......###......   tiny: + ....#.###.#....   tiny: ( ..#.#..#..#...#
tiny: ) #...#..#..#.#..   tiny: , ..........#.#..   tiny: . .............#.
tiny: / ..#..#.#.#..#..   tiny: % #.#..#.#.#..#.#
tiny: : ....#.....#....   tiny: x ......#.#.#.#.#
: tiny-glyph ( c -- bits )
  dup [char] x <>  over [char] a [char] z 1+ within and if bl - then   ( a small letter as a capital, but x )
  32 - dup 0 96 within if cells tiny-glyphs + @ else drop 0 then ;
: tiny-char { c x y s }   ( c x y s -- )
  c tiny-glyph { bits }
  15 0 do
    bits 14 i - rshift 1 and if  x i 3 mod s * +  y i 3 / s * +  s s tiny-box  then
  loop ;
: tiny-width ( n s -- pixels ) 4 * * ;
: tiny-type { x y a n s }   ( x y a n s -- )
  n 0 ?do  a i + c@  x i s 4 * * +  y s tiny-char  loop ;

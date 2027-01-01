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

\ The pictures of gfx_floe.fs, with dithering (two colors in a pattern make a third one).
\ gfx_sprited.fs edits them.

$F4FAFF 119 spr-pal   \ w
$C8E8F8 105 spr-pal   \ i
$8CC4E8 99 spr-pal   \ c
$5090C8 98 spr-pal   \ b
$2C5C98 115 spr-pal   \ s
$1C3866 110 spr-pal   \ n
$101828 107 spr-pal   \ k
$F09020 111 spr-pal   \ o
$F8D048 121 spr-pal   \ y
$F0603C 102 spr-pal   \ f
$A83028 114 spr-pal   \ r
$7C86A0 103 spr-pal   \ g
$B4BED0 71 spr-pal   \ G
$4C5470 100 spr-pal   \ d

16 16 sprite: ice-block
  s" nccccccccccccccn" spr-row
  s" cciciciccciicbbn" spr-row
  s" ciccccccciicbbsn" spr-row
  s" cciciccciicbcbbn" spr-row
  s" ccccbcbiccbcbbsn" spr-row
  s" cccccciicbcbcsbn" spr-row
  s" ccbcbiccbcbbbssn" spr-row
  s" cccciicbcbcbcssn" spr-row
  s" ccbicbbbbbbbbssn" spr-row
  s" cbcbcbcbbbbbbssn" spr-row
  s" ccbbbbbbbbsbssnn" spr-row
  s" cbcbcbbbbbbbbssn" spr-row
  s" cbbbbbbbsbsbssnn" spr-row
  s" csbssssssnsnsnsn" spr-row
  s" csssssnsnsnsnsnn" spr-row
  s" nnnnnnnnnnnnnnnn" spr-row
;sprite

16 16 sprite: ice-snow
  s" wwwwwwwwwwwwwwww" spr-row
  s" wwwwwwwwwwwwwwww" spr-row
  s" iwwwiwwwwwiwiwww" spr-row
  s" wiwibiwwwiwibiwi" spr-row
  s" bwibbbiwiwbbbbib" spr-row
  s" cbbcccbiwbcbcsbn" spr-row
  s" ccbcbicbbcbbbssn" spr-row
  s" cccciicbcbcbcssn" spr-row
  s" ccbicbbbbbbbbssn" spr-row
  s" cbcbcbcbbbbbbssn" spr-row
  s" ccbbbbbbbbsbssnn" spr-row
  s" cbcbcbbbbbbbbssn" spr-row
  s" cbbbbbbbsbsbssnn" spr-row
  s" csbssssssnsnsnsn" spr-row
  s" csssssnsnsnsnsnn" spr-row
  s" nnnnnnnnnnnnnnnn" spr-row
;sprite

16 16 sprite: penguin
  s" ................" spr-row
  s" .....kkkkkk....." spr-row
  s" ....kkkdkdkk...." spr-row
  s" ....kwwkkwwk...." spr-row
  s" ....kwkwwkwk...." spr-row
  s" ....kwwoowwk...." spr-row
  s" ...kkwwoowwkk..." spr-row
  s" ..kkkwwwwwwkkk.." spr-row
  s" ..kkwwwwwwwwkk.." spr-row
  s" ..kkwwwwwwiwkk.." spr-row
  s" ..k.wwwwwiwi.k.." spr-row
  s" ....wwwwiwiw...." spr-row
  s" ....kwwiwiwk...." spr-row
  s" .....kkkkkk....." spr-row
  s" ....ooo..ooo...." spr-row
  s" ................" spr-row
;sprite

16 16 sprite: penguin-r
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" .........kkkk..." spr-row
  s" ........kkdkkk.." spr-row
  s" ........kkkkwk.." spr-row
  s" .kkkkkkkkkkkkooo" spr-row
  s" kkkdkdkkkkkkkoo." spr-row
  s" okkkdkdkdkkwwk.." spr-row
  s" okkkkkkkkwwwww.." spr-row
  s" okwwwwwwwwwwww.." spr-row
  s" ..wwiwiwiwiww..." spr-row
  s" ...iwiwiwiwi...." spr-row
  s" ................" spr-row
  s" ................" spr-row
;sprite

16 16 sprite: penguin-d
  s" ................" spr-row
  s" .....oo..oo....." spr-row
  s" ......kkkk......" spr-row
  s" .....kkkkkk....." spr-row
  s" ....kkdkdkkk...." spr-row
  s" ...kkkkdkdkkk..." spr-row
  s" ..kkkkdkdkkkkk.." spr-row
  s" ..kk.kkkkkk.kk.." spr-row
  s" .kk..kkdkdk..kk." spr-row
  s" .....kkkkkk....." spr-row
  s" .....kkkkkk....." spr-row
  s" .....kwkkwk....." spr-row
  s" ......kkkk......" spr-row
  s" .......oo......." spr-row
  s" .......oo......." spr-row
  s" ................" spr-row
;sprite

16 16 sprite: penguin-u
  s" ................" spr-row
  s" .......oo......." spr-row
  s" .......oo......." spr-row
  s" ......kkkk......" spr-row
  s" .....kkkkkk....." spr-row
  s" .....kkkkkk....." spr-row
  s" .....kkkkkk....." spr-row
  s" .kk..kkdkdk..kk." spr-row
  s" ..kk.kkkkkk.kk.." spr-row
  s" ..kkkkdkdkkkkk.." spr-row
  s" ...kkkkdkdkkk..." spr-row
  s" ....kkdkdkkk...." spr-row
  s" .....kkkkkk....." spr-row
  s" ......kkkk......" spr-row
  s" .....oo..oo....." spr-row
  s" ................" spr-row
;sprite

16 16 sprite: seal-r
  s" ................" spr-row
  s" ................" spr-row
  s" ..........dddd.." spr-row
  s" .........dGGGGd." spr-row
  s" ........dGGkGGkd" spr-row
  s" ........dGGGGGkk" spr-row
  s" .dd.....dGGGwwwd" spr-row
  s" dggd...dGGGGwwd." spr-row
  s" dgggd.dgGGGGGd.." spr-row
  s" .dggdddgGgGGGd.." spr-row
  s" .dgggggGgGGGGd.." spr-row
  s" ..dgGgGgGgGGwd.." spr-row
  s" ..ddgGgGgGwwwgd." spr-row
  s" ...dddggggggdggd" spr-row
  s" .....ddddddd.dd." spr-row
  s" ................" spr-row
;sprite

16 16 sprite: herring
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ......rrrr......" spr-row
  s" .r..rrfffyrrr..." spr-row
  s" .frrffyffffffr.." spr-row
  s" .ffffyfyfffkffr." spr-row
  s" .ffffffyfyfffff." spr-row
  s" .frrfyfyfyffyr.." spr-row
  s" .r..rrfyfyyrr..." spr-row
  s" ......rrrr......" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
;sprite

16 16 sprite: penguin-l
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ................" spr-row
  s" ...kkkk........." spr-row
  s" ..kkkdkk........" spr-row
  s" ..kwkkkk........" spr-row
  s" oookkkkkkkkkkkk." spr-row
  s" .ookkkkkkkdkdkkk" spr-row
  s" ..kwwkkdkdkdkkko" spr-row
  s" ..wwwwwkkkkkkkko" spr-row
  s" ..wwwwwwwwwwwwko" spr-row
  s" ...wwiwiwiwiww.." spr-row
  s" ....iwiwiwiwi..." spr-row
  s" ................" spr-row
  s" ................" spr-row
;sprite

16 16 sprite: seal-l
  s" ................" spr-row
  s" ................" spr-row
  s" ..dddd.........." spr-row
  s" .dGGGGd........." spr-row
  s" dkGGkGGd........" spr-row
  s" kkGGGGGd........" spr-row
  s" dwwwGGGd.....dd." spr-row
  s" .dwwGGGGd...dggd" spr-row
  s" ..dGGGGGgd.dgggd" spr-row
  s" ..dGGGgGgdddggd." spr-row
  s" ..dGGGGgGgggggd." spr-row
  s" ..dwGGgGgGgGgd.." spr-row
  s" .dgwwwGgGgGgdd.." spr-row
  s" dggdggggggddd..." spr-row
  s" .dd.ddddddd....." spr-row
  s" ................" spr-row
;sprite

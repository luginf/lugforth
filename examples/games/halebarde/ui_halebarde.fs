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

\ Halebarde et Gonfanon in a window of the ui words, against the computer:
\ the rules of halebarde.fs, the game of halebarde_play.fs. This file only
\ draws and listens. Its texts are in English or in French (menu View).
\   lugforth examples/games/halebarde/ui_halebarde.fs
\ The menu View gives the symbols of the first board for the pieces, and
\ the whole board with both camps (the camps are only drawn: the rules are
\ those of the field alone).
\ Click a piece (on the field, or in your reserve at the side), then where
\ it goes: a dot is a move, a red frame an attack.
\ Keys: space end of turn, u take back, n new game, f sides, p pause,
\ 1 to 5 the level of the computer.

\ gfx_halebarde.fs says these ui words with SDL2, then loads this file.
[defined] halebarde-gfx 0= [if] ui [then]

include halebarde.fs
include halebarde_play.fs
include ../board_themes.fs
include ../ui_prefs.fs

44 value cell-size
0 value board-x   0 value board-y     \ the top left of the field on the canvas
0 value w-status   0 value w-info
create w-ticks 28 cells allot   \ levels of white 0-2 and 24-25 (4, 5), of black 3-5 and 26-27, the four games 6-9,
   \ pause 10, rules 12-15 (2 and 3 pieces of any corps: 11 and 21), pieces 16-17,
   \ board 18-19, numbers 20, languages 22-23
0 value hide-coords   \ true: no row numbers, no column letters
0 value piece-style   \ 0 pictures, 1 the symbols of the first board
0 value full-board    \ true: the whole board with both camps, as first drawn
: tick-at ( i -- a )   cells w-ticks + ;
0 value phase       \ the computer: 0 waiting, 1 about to think, 2 playing its actions
0 value wait-ticks   0 value paused
: thinking ( -- f )   phase 0<> ;

: layout ( -- )   \ the battlefield: a corridor of one square round the 15 by 6, the
   \ reserves and the lost pieces outside it, 24.8 squares across; the whole board: 29
   ui-canvas-size
   8 /  swap 10 * full-board if 292 else 248 then /  min  1 max to cell-size
   ui-canvas-size  cell-size 8 * - 2/ cell-size + to board-y
   full-board if cell-size 29 * - 2/ cell-size 7 * +
   else cell-size 17 * - 2/ cell-size + then to board-x ;

( ---- Shapes, in 72nds of a square around the middle of the piece ---- )
0 value cx   0 value cy
: part ( n -- r )   cell-size 16 * * 72 / ;
: pt ( dx dy -- )   part cy + swap part cx + swap board-point ;
: quad {: x0 y0 x1 y1 x2 y2 x3 y3 -- :}
   0 to board-count  x0 y0 pt x1 y1 pt x2 y2 pt x3 y3 pt  board-fill ;
: tri {: x0 y0 x1 y1 x2 y2 -- :}
   0 to board-count  x0 y0 pt x1 y1 pt x2 y2 pt  board-fill ;
: halberd ( -- )
   -2 -18  2 -18  2 24  -2 24 quad                 \ the shaft
   0 -27  -4 -18  4 -18 tri                        \ the point
   2 -18  15 -14  15 0  2 -5 quad                  \ the blade
   -2 -13  -13 -9  -2 -5 tri ;                     \ the hook
: bow-and-arrow ( -- )
   -12 -22  -6 -23  8 -10  3 -8 quad               \ the bow, three pieces
   3 -8  8 -10  8 10  3 8 quad
   3 8  8 10  -6 23  -12 22 quad
   -11 -22  -9 -22  -9 22  -11 22 quad             \ the string
   -18 -2  15 -2  15 2  -18 2 quad                 \ the arrow
   24 0  13 -7  13 7 tri
   -18 -2  -24 -8  -18 -8  -12 -2 quad
   -18 2  -24 8  -18 8  -12 2 quad ;
: watch-eye ( paper -- )
   0 to board-count
   -24 0 pt  -12 -11 pt  0 -14 pt  12 -11 pt  24 0 pt  12 11 pt  0 14 pt  -12 11 pt
   board-fill
   >r cx cy 10 part r> board-disc ;

0 value greyed   \ true: the pieces drawn are lost ones, in greys
: body-colour ( s -- rgb )   if greyed if $b4b4b4 else $23232c then else greyed if $ececec else $f6f1e2 then then ;
: rim-colour ( s -- rgb )    greyed if drop $a4a4a4 exit then  if $8fa4d8 else $8a2f22 then ;
: ink-colour ( s -- rgb )    if greyed if $ececec else $b9c8f0 then else greyed if $a4a4a4 else $8a2f22 then then ;
: draw-piece {: s kind x y | -- :}   \ x y: the top left of its square
   x cell-size 2/ + 16 * to cx   y cell-size 2/ + 16 * to cy
   cx cy 33 part s rim-colour board-disc
   cx cy 30 part s body-colour board-disc
   s ink-colour ui-ink
   kind case
     soldier of halberd endof
     archer of bow-and-arrow endof
     watchman of
       s body-colour  watch-eye
       cx cy 4 part s ink-colour board-disc endof
   endcase ;

( ---- The pieces of the first board: a cross, a cross between two bars, a
  square with a double mark; white in a double circle, black in a thick one ---- )
$ffffff constant classic-paper
: classic-ink ( -- rgb )   greyed if $b0b0b0 else $1e1a18 then ;
: cross {: a b -- :}
   a negate 1- b negate 1+   a negate 1+ b negate 1-   a 1+ b 1-   a 1- b 1+   quad
   a negate 1- b 1-   a negate 1+ b 1+   a 1+ b negate 1+   a 1- b negate 1-   quad ;
: box {: x0 y0 x1 y1 -- :}   x0 y0  x1 y0  x1 y1  x0 y1  quad ;
: symbol ( kind -- )
   classic-ink ui-ink
   case
     soldier of 15 15 cross endof
     archer of 13 15 cross   -14 -15 -11 15 box   11 -15 14 15 box endof
     watchman of
       -15 -15 15 -12 box   -15 12 15 15 box   -15 -15 -12 15 box   12 -15 15 15 box
       -9 -1 9 2 box   -6 -6 -3 7 box   3 -6 6 7 box endof
   endcase ;
: classic-piece {: s kind x y | -- :}
   x cell-size 2/ + 16 * to cx   y cell-size 2/ + 16 * to cy
   cx cy 33 part classic-ink board-disc
   s if cx cy 22 part classic-paper board-disc
   else
     cx cy 30 part classic-paper board-disc
     cx cy 25 part classic-ink board-disc
     cx cy 22 part classic-paper board-disc
   then
   kind symbol ;
: show-piece ( s kind x y -- )   piece-style if classic-piece else draw-piece then ;

( ---- The field ---- )
$b9c08a constant plain-light   $aeb67f constant plain-dark
$8a6f4a constant hill-colour   $a68a60 constant hill-top
$f2d640 constant chosen-colour   $f0a018 constant last-colour
$1d5fd0 constant dot-colour-h    $d02818 constant attack-colour
: sq>xy ( sq -- x y )   15 /mod  cell-size * board-y +  swap cell-size * board-x +  swap ;
: frame {: x y rgb | b :}
   cell-size 14 / 2 max to b
   x y cell-size b rgb board-rect   x y cell-size + b - cell-size b rgb board-rect
   x y b cell-size rgb board-rect   x cell-size + b - y b cell-size rgb board-rect ;
: last-square? {: sq :}
   last-n 0 ?do
     last-from i cells + @ sq =  last-to i cells + @ sq = or if -1 unloop exit then
   loop 0 ;
: draw-hill {: x y :}
   x y cell-size cell-size hill-colour board-rect
   0 to board-count  hill-top ui-ink
   x 16 * cell-size 2 * +       y cell-size + 16 * cell-size 2 * -  board-point
   x cell-size 2/ + 16 *        y 16 * cell-size 3 * +             board-point
   x cell-size + 16 * cell-size 2 * -   y cell-size + 16 * cell-size 2 * -  board-point
   board-fill ;
: draw-ground {: sq x y :}
   full-board if
     x 1+ y 1+ cell-size 1- cell-size 1-  \ the lines of the grid stay
     sq hill-sq? if $727070 else $ffffff then board-rect exit
   then
   sq hill-sq? if x y draw-hill exit then
   x y cell-size cell-size  sq 15 /mod + 1 and if plain-dark else plain-light then board-rect ;

( ---- Lines, in squares from the top left of the field ---- )
$c3c3c2 constant grid-colour   $1e1a18 constant edge-colour
: >px ( col row -- x y )   cell-size * board-y +  swap cell-size * board-x +  swap ;
: grid {: col row cols rows | x y -- :}   \ the light lines of the squares
   col row >px to y to x
   cols 1+ 0 do  x i cell-size * +  y  1  rows cell-size * 1+  grid-colour board-rect  loop
   rows 1+ 0 do  x  y i cell-size * +  cols cell-size * 1+  1  grid-colour board-rect  loop ;
: outline {: col row cols rows | x y w h -- :}
   col row >px to y to x   cols cell-size * to w   rows cell-size * to h
   x y w 1+ 2 edge-colour board-rect   x y h + w 1+ 2 edge-colour board-rect
   x y 2 h 1+ edge-colour board-rect   x w + y 2 h 1+ edge-colour board-rect ;
: draw-square {: sq | x y p :}
   sq sq>xy to y to x
   sq x y draw-ground
   sq selected = if x y cell-size cell-size chosen-colour board-rect then
   sq last-square? if x y last-colour frame then
   sq piece-at to p
   p if
     p p-side p p-kind x y show-piece
     p p-done? if   \ already played this turn
       x cell-size + cell-size 7 / - 16 *  y cell-size 7 / + 16 *
       2dup cell-size 5 2 */ $ffffff board-disc  cell-size 2 * $404040 board-disc
     then
   then
   sq target? if
     p if x y attack-colour frame
     else x cell-size 2/ + 16 *  y cell-size 2/ + 16 *  cell-size 2 * dot-colour-h board-disc then
   then ;

( ---- The reserves ---- )
create text 100 allot   0 value text#
: text0 ( -- )   0 to text# ;
: text+ ( a n -- )   100 text# - min 0 max  >r text text# + r@ move  r> text# + to text# ;
: bl-text ( -- )   s"  " text+ ;
: num+ ( n -- )   s>d <# #s #> text+ ;
: show ( w -- )   >r text text# r> ui-text! ;
: print-scale ( -- n )   cell-size 34 / 1 max 4 min ;
: write ( x y rgb -- )   ui-ink  print-scale ui-print-scale  >r >r text text# r> r> ui-print  1 ui-print-scale ;
: reserve-x ( s -- x )   if board-x cell-size 16 * + cell-size 4 / + else board-x cell-size 3 * - then ;
: reserve-y ( kind -- y )   1- cell-size 3 2 */ * board-y + ;
: chosen-kind? ( s kind -- f )   selected swap negate =  swap side = and ;

\ on the whole board each piece of a camp has its square: the soldiers at
\ the back, the archers, the watchmen in front; inside the other camp, in
\ the middle column, the watchmen that have entered it
: camp-col ( s col -- col' )   swap if 4 swap - 16 + else -6 + then ;   \ from the field
: home-cell ( s kind i -- col row )
   >r dup soldier = if drop 0 r> 1+ else archer = if 3 r> 2 + else 4 r> 1+ then then
   >r camp-col r> ;
: kind-total ( kind -- n )   archer = if 2 else 4 then ;
: lost@ ( s kind -- n )   dup kind-total >r alive@ r> swap - ;   \ removed for good
: draw-camp {: s | col row n :}
   4 1 do
     s i reserve@ 0 ?do
       s j i home-cell to row to col
       s j chosen-kind? if col row >px cell-size cell-size chosen-colour board-rect then
       s j col row >px show-piece
     loop
     s i lost@ to n   \ greyed on the last squares of their kind, not to be taken
     n 0 ?do
       s j  j kind-total 1- i -  home-cell to row to col
       -1 to greyed   s j col row >px show-piece   0 to greyed
     loop
   loop
 ;
: lost-x ( s -- x )   dup reserve-x swap if cell-size 7 4 */ + else cell-size 3 2 */ - then ;
: draw-lost {: s kind y | x n full :}   \ smaller and grey, beside the reserve
   s kind lost@ to n   n 0= if exit then
   s lost-x to x   cell-size to full
   full 3 4 */ to cell-size   -1 to greyed
   s kind x  y full 8 / +  show-piece
   0 to greyed   full to cell-size
   text0 s" x" text+ n num+
   x full 3 4 */ + 2 +  y full 2/ + 4 -  $808080 write ;
: draw-entered {: s | col x y full :}   \ the watchmen in the enemy camp: grey,
   s if -1 else 15 then to col             \ beside the column where they entered
   cell-size to full
   6 0 do
     s i arrived? if
       col i >px to y to x
       x full 8 / + to x
       full 3 4 */ to cell-size   -1 to greyed
       s watchman x  y full 8 / +  show-piece
       0 to greyed   full to cell-size
     then
   loop ;
: draw-reserve {: s | x y :}
   full-board if s draw-camp exit then
   s reserve-x to x
   4 1 do
     i reserve-y to y
     s i reserve@ if
       s i chosen-kind? if x y cell-size cell-size chosen-colour board-rect then
       s i x y show-piece
     then
     text0 s" x" text+ s i reserve@ num+
     x cell-size + 2 +  y cell-size 2/ + 4 -  $202020 write
     s i y draw-lost
   loop
   text0 s" camp " text+  s entered num+  s" /4" text+
   x  board-y cell-size 5 * + cell-size 3 / +  $202020 write ;
: letter ( a n col row -- )   \ written in the middle of that square
   >px  cell-size 2/ + 4 print-scale * - >r  cell-size 2/ + 4 print-scale * - >r
   text0 text+  r> r> $404040 write ;
: coordinates ( -- )
   15 0 do
     s" ABCDEFGHIJKLMNO" drop i + 1  i -1 letter
     s" ABCDEFGHIJKLMNO" drop i + 1  i 6 letter
   loop
   6 0 do
     s" 654321" drop i + 1  -1 i letter
     s" 654321" drop i + 1  15 i letter
   loop ;
: draw-board ( -- )
   full-board if -7 -1 29 8 grid else -1 -1 17 8 grid then
   90 0 do i draw-square loop
   0 0 15 6 outline
   full-board if -7 -1 29 8 outline   -6 0 5 6 outline   16 0 5 6 outline
   else -1 -1 17 8 outline then
   hide-coords 0= if coordinates then
   0 draw-reserve  1 draw-reserve  0 draw-entered  1 draw-entered ;

( ---- What the labels say, in French or in English ---- )
1 value lang   \ 0 French, 1 English (at first): chosen in the menu View, kept in the prefs
: tr ( fr-a fr-n en-a en-n -- a n )   lang if 2swap then 2drop ;
: tr+ ( fr-a fr-n en-a en-n -- )   tr text+ ;
: side+ ( s -- )   if s" Les Noirs" s" Black" else s" Les Blancs" s" White" then tr+ ;
: corps+ ( kind -- )
   case soldier of s" soldats" s" soldiers" tr+ endof  archer of s" archers" text+ endof
        watchman of s" guetteurs" s" watchmen" tr+ endof endcase ;
: used+ ( -- )   \ the corps already chosen this turn
   4 1 do i kind-used? if bl-text i corps+ then loop ;
: left+ ( -- )   \ what the side to play may still do
   st-turns c@ 2 < turn-rule 2 < or if
     actions-left num+  actions-left 1 > if s"  actions" else s"  action" then text+
     st-turns c@ 2 < if s"  (mise en place)" s"  (setting up)" tr+ then exit
   then
   st-kinds c@ 0= if
     turn-rule 2 = if s" choisissez un corps" s" choose one kind"
     else s" choisissez deux corps" s" choose two kinds" then tr+
   else
     s" corps joués :" s" kinds played:" tr+ used+
     turn-rule 3 = kinds-used 2 < and if s"  (encore un au choix)" s"  (one more, any)" tr+ then
   then ;
: rule-name+ ( -- )
   twin-rule turn-rule 2 < and if
     turn-rule if s" trois pions au choix" s" three pieces, any"
     else s" deux pions au choix" s" two pieces, any" then tr+ exit
   then
   turn-rule case
     0 of s" deux pions" s" two pieces" tr+ endof
     1 of s" trois pions" s" three pieces" tr+ endof
     2 of s" un corps entier" s" a whole kind" tr+ endof
     3 of s" deux corps entiers" s" two whole kinds" tr+ endof
   endcase ;
: status ( -- )
   text0
   over? if winner side+ s"  gagnent !" s"  wins!" tr+
   else computer both-sides = paused 0<> and thinking 0= and if s" En pause" s" Paused" tr+
   else thinking computer both-sides = or if side side+ s"  jouent..." s"  is playing..." tr+
   else
     computer 0< if side side+ s"  : " s" : " tr+ else s" À vous : " s" Your turn: " tr+ then
     left+
   then then then
   w-status show
   text0
   computer case
     -1 of s" Deux joueurs" s" Two players" tr+ endof
     both-sides of
       s" Ordinateur contre ordinateur (Blancs niveau " s" Computer against computer (White level " tr+
       0 side-level@ num+
       s" , Noirs niveau " s" , Black level " tr+ 1 side-level@ num+ s" )" text+ endof
     s" Vous avez " s" You have " tr+
     dup if s" les Blancs (à gauche)" s" White (left)" else s" les Noirs (à droite)" s" Black (right)" then tr+
     s" , niveau " s" , level " tr+ dup side-level@ num+
   endcase
   s" . Par tour : " s" . Each turn: " tr+ rule-name+
   w-info show ;
: ticked? ( i -- f )
   dup 3 < if 1+ 0 side-level@ = exit then
   dup 6 < if 2 - 1 side-level@ = exit then
   dup 24 28 within if   \ the levels 4 and 5: white 24, 25, black 26, 27
     24 - 2 /mod swap 4 + swap side-level@ = exit then
   dup 12 16 within if   \ with twin-rule, rules 0 and 1 are the other two lines
     12 - dup turn-rule =  swap 2 < twin-rule 0<> and 0= and exit then
   dup 11 = if drop turn-rule 0= twin-rule 0<> and exit then
   dup 21 = if drop turn-rule 1 = twin-rule 0<> and exit then
   case 6 of computer 1 = endof  7 of computer 0= endof  8 of computer 0< endof
        9 of computer both-sides = endof  10 of paused 0<> endof
        20 of hide-coords 0= endof
        16 of piece-style 0= endof  17 of piece-style 1 = endof
        18 of full-board 0= endof  19 of full-board 0<> endof
        22 of lang 0= endof  23 of lang 0<> endof  0 swap endcase ;
: ticks ( -- )   28 0 do i ticked? i tick-at @ ui-value! loop ;
: refresh ( -- )   layout ui-erase board-backdrop draw-board status ;

( ---- The computer: one action after the other, to be seen ---- )
\ One timer, running all along: a new game or another choice of players
\ only has to set phase to 0, no late action of the computer can follow.
: on-changed ( -- )   refresh ;
' on-changed is changed
: computer-acts ( -- )
   computer-step if plan-n 3 > if 4 else 6 then to wait-ticks
   else 0 to phase  computer both-sides = if 6 to wait-ticks then  refresh then ;
: tick-work ( -- )
   wait-ticks 0> if wait-ticks 1- to wait-ticks exit then
   phase case
     0 of computer-turn? paused 0= and if 1 to phase  2 to wait-ticks  refresh then endof
     1 of computer-thinks  2 to phase  computer-acts endof
     2 of computer-acts endof
   endcase ;
defer next-tick
: tick ( -- )   tick-work  100 ['] next-tick ui-after ;
' tick is next-tick
: halt ( -- )   0 to phase  0 to wait-ticks  drop-plan ;

( ---- Mouse, keys, menus ---- )
: square-at {: x y | c r :}   \ the square of the field, -1 for none
   x board-x < y board-y < or if -1 exit then
   x board-x - cell-size / to c   y board-y - cell-size / to r
   c 15 < r 6 < and if r 15 * c + else -1 then ;
: in-square? {: x y sx sy -- f :}
   x sx < 0=  x sx cell-size + < and  y sy < 0= and  y sy cell-size + < and ;
: camp-at {: x y | row col :}   \ the whole board: the kind of the piece of your camp there
   4 1 do
     side i reserve@ 0 ?do
       side j i home-cell to row to col
       x y col row >px in-square? if j unloop unloop exit then
     loop
   loop 0 ;
: reserve-at {: x y -- :}   \ the reserve of the side to play: the kind, 0 for none
   full-board if x y camp-at exit then
   4 1 do
     x y side reserve-x i reserve-y in-square? if i unloop exit then
   loop 0 ;
: on-mouse ( -- )
   ui-mouse-kind ui-down <> thinking or if exit then
   ui-mouse 2dup square-at dup 0< 0= if nip nip click-square exit then drop
   reserve-at ?dup if click-reserve then ;
: idle? ( -- f )   thinking 0= computer both-sides <> and ;   \ your turn to act
: end-turn! ( -- )   idle? if pass then ;
: undo! ( -- )   \ between two computers: one turn back, and pause
   computer both-sides = if halt -1 to paused  take-back ticks
   else idle? if take-back then then ;
: new-game! ( -- )   halt  0 to paused  restart ticks ;
: players ( n -- )   halt  0 to paused  players! ticks ;
: play-white ( -- )   1 players ;   : play-black ( -- )   0 players ;
: two! ( -- )   -1 players ;        : computers! ( -- )   both-sides players ;
: pause! ( -- )   paused 0= to paused  refresh ticks ;
: level! ( n s -- )   2dup side-level!  if s" levelb" else s" levelw" then pref!  refresh ticks ;
: white-1 1 0 level! ;   : white-2 2 0 level! ;   : white-3 3 0 level! ;   : white-4 4 0 level! ;   : white-5 5 0 level! ;
: black-1 1 1 level! ;   : black-2 2 1 level! ;   : black-3 3 1 level! ;   : black-4 4 1 level! ;   : black-5 5 1 level! ;
: both-levels ( n -- )   dup 0 level!  1 level! ;
: pieces! ( n -- )   dup to piece-style  s" pieces" pref!  refresh ticks ;
: pictures 0 pieces! ;   : symbols 1 pieces! ;
: board! ( n -- )   dup to full-board  s" view" pref!  refresh ticks ;
: battlefield 0 board! ;   : whole-board 1 board! ;
: coords! ( -- )   hide-coords 0= to hide-coords  hide-coords 0<> 1 and s" nocoords" pref!  refresh ticks ;
: no-action ( -- ) ;
: sides! ( -- )   computer 0= if play-white else computer 1 = if play-black then then ;
: rule! ( rule twin -- )   \ a new game with that rule
   dup to twin-rule  1 and s" twin" pref!
   dup to turn-rule  s" rule" pref!  new-game! ;
: rule-0 0 0 rule! ;   : rule-1 1 0 rule! ;   : rule-2 2 0 rule! ;   : rule-3 3 0 rule! ;
: any-2 0 -1 rule! ;   : any-3 1 -1 rule! ;
: on-key ( -- )
   ui-key case
     32 of end-turn! endof
     [char] u of undo! endof
     [char] n of new-game! endof
     [char] f of sides! endof
     [char] p of pause! endof
     dup [char] 1 [char] 6 within if dup [char] 0 - both-levels then
   endcase ;
\ The menus cannot be renamed: another language makes the window again.
\ Here ui-run ends and the end of this file builds the window again;
\ gfx_halebarde.fs makes its menus again in the window it has.
0 value rebuild
\ Started from another ui program (../ui_games.fs) its ui-run has returned long ago:
\ ui-quit closes only its window, which is built again here.
defer again-here   ' noop is again-here
[defined] ui-main [if]
: relaunch ( -- )   ui-this ui-main <>  -1 to rebuild  ui-quit  if again-here then ;
[else]
: relaunch ( -- )   -1 to rebuild  ui-quit ;
[then]
defer relabel   ' relaunch is relabel
: lang! ( n -- )
   dup lang = if drop ticks exit then
   dup to lang  s" lang" pref!  halt  relabel ;
: french 0 lang! ;   : english 1 lang! ;
: rules ( -- )
   lang if
r| Aim: bring your 4 watchmen into the enemy camp (the column at the far
end, opposite).

First turn: up to 6 pieces enter on your column.
Then, as chosen in the menu Variants: 2 pieces of two kinds, 3 pieces
(one of each kind), the same of any kinds, every piece of one kind, or
every piece of two kinds.
A piece acts once a turn at most: it enters, moves or attacks.
A soldier wounds a watchman only if another piece of its side, of any
kind, touches that watchman.
A turn may end early.

Soldier (halberd): 3 movement points, climbing a hill costs 2. Attacks
by taking the place of a soldier or an archer; of a watchman only with
a support (see above).

Archer (bow): 2 squares in a straight line or 1 diagonally. From a
hill, it shoots at the same range without moving.

Watchman (eye): 2 steps, on the plain only, does not attack. Wounded,
it goes back to the reserve.

One goes through one's own pieces, not through those of the enemy.|
   else
r| But : faire entrer vos 4 guetteurs dans le camp adverse (la colonne
du bout, en face).

Premier tour : jusqu'à 6 pions entrent sur votre colonne.
Ensuite, au choix dans le menu Variantes : 2 pions de deux corps, 3 pions
(un par corps), les mêmes au choix (corps libres), tous les pions d'un
corps, ou tous ceux de deux corps.
Un pion agit une fois par tour au plus : entrer, avancer ou attaquer.
Un soldat ne blesse un guetteur que si une autre pièce de son camp, quelle
qu'elle soit, touche ce guetteur.
On peut finir son tour plus tôt.

Soldat (hallebarde) : 3 points de déplacement, monter sur une colline
en coûte 2. Attaque en prenant la place d'un soldat ou d'un archer ;
d'un guetteur seulement avec un appui (voir plus haut).

Archer (arc) : 2 cases en ligne droite ou 1 en diagonale. Depuis une
colline, il tire à la même portée sans bouger.

Guetteur (oeil) : 2 pas, en plaine seulement, n'attaque pas. Blessé, il
retourne en réserve.

On traverse ses pions, pas ceux de l'adversaire.|
   then ui-message ;

: build ( -- )
   s" Halebarde et Gonfanon" ui-window
     s" " ui-label   ui-last to w-status
     cell-size 248 * 10 /  cell-size 8 *  ['] on-mouse ui-canvas
     ['] refresh ui-onresize
     ui-row[
       s" Fin du tour" s" End turn" tr ['] end-turn! ui-button
       s" Annuler" s" Undo" tr ['] undo! ui-button
       s" Nouvelle partie" s" New game" tr ['] new-game! ui-button
     ]ui-row
     s" " ui-label   ui-last to w-info
   s" Jeu" s" Game" tr ui-menu[
     s" Nouvelle partie" s" New game" tr ['] new-game! ui-item
     s" Fin du tour" s" End turn" tr ['] end-turn! ui-item
     s" Annuler" s" Undo" tr ['] undo! ui-item
     s" Vous (Blancs) contre l'ordinateur" s" You (White) against the computer" tr
       ['] play-white ui-check-item 6 tick-at !
     s" Vous (Noirs) contre l'ordinateur" s" You (Black) against the computer" tr
       ['] play-black ui-check-item 7 tick-at !
     s" Deux joueurs" s" Two players" tr ['] two! ui-check-item 8 tick-at !
     s" Ordinateur contre ordinateur" s" Computer against computer" tr
       ['] computers! ui-check-item 9 tick-at !
     s" Pause de l'ordinateur" s" Computer paused" tr ['] pause! ui-check-item 10 tick-at !
     s" Quitter" s" Quit" tr ['] ui-quit ui-item
   ]ui-menu
   s" Niveau" s" Level" tr ui-menu[
     s" Ordinateur blanc : 1 (facile)" s" White computer: 1 (easy)" tr
       ['] white-1 ui-check-item 0 tick-at !
     s" Ordinateur blanc : 2" s" White computer: 2" tr ['] white-2 ui-check-item 1 tick-at !
     s" Ordinateur blanc : 3" s" White computer: 3" tr ['] white-3 ui-check-item 2 tick-at !
     s" Ordinateur blanc : 4 (fort)" s" White computer: 4 (strong)" tr
       ['] white-4 ui-check-item 24 tick-at !
     s" Ordinateur blanc : 5 (très fort, lent)" s" White computer: 5 (strongest, slow)" tr
       ['] white-5 ui-check-item 25 tick-at !
     s" Ordinateur noir : 1 (facile)" s" Black computer: 1 (easy)" tr
       ['] black-1 ui-check-item 3 tick-at !
     s" Ordinateur noir : 2" s" Black computer: 2" tr ['] black-2 ui-check-item 4 tick-at !
     s" Ordinateur noir : 3" s" Black computer: 3" tr ['] black-3 ui-check-item 5 tick-at !
     s" Ordinateur noir : 4 (fort)" s" Black computer: 4 (strong)" tr
       ['] black-4 ui-check-item 26 tick-at !
     s" Ordinateur noir : 5 (très fort, lent)" s" Black computer: 5 (strongest, slow)" tr
       ['] black-5 ui-check-item 27 tick-at !
   ]ui-menu
   s" Variantes" s" Variants" tr ui-menu[
     s" Tout un corps (règle actuelle)" s" A whole kind (current rule)" tr
       ['] rule-2 ui-check-item 14 tick-at !
     s" ────────────────" ['] no-action ui-item   \ a separating line: ui has none
     s" 2 pions, de deux corps" s" 2 pieces, of two kinds" tr ['] rule-0 ui-check-item 12 tick-at !
     s" 2 pions, au choix" s" 2 pieces, any" tr ['] any-2 ui-check-item 11 tick-at !
     s" 3 pions, un par corps" s" 3 pieces, one of each kind" tr ['] rule-1 ui-check-item 13 tick-at !
     s" 3 pions, au choix" s" 3 pieces, any" tr ['] any-3 ui-check-item 21 tick-at !
     s" Deux corps entiers (règle d'origine)" s" Two whole kinds (first rule)" tr
       ['] rule-3 ui-check-item 15 tick-at !
   ]ui-menu
   s" Affichage" s" View" tr ui-menu[
     s" Pions illustrés" s" Pictured pieces" tr ['] pictures ui-check-item 16 tick-at !
     s" Pions d'origine" s" Pieces of the first board" tr ['] symbols ui-check-item 17 tick-at !
     s" Champ de bataille" s" Battlefield" tr ['] battlefield ui-check-item 18 tick-at !
     s" Plateau complet" s" Whole board" tr ['] whole-board ui-check-item 19 tick-at !
     s" Numéros et lettres" s" Numbers and letters" tr ['] coords! ui-check-item 20 tick-at !
     s" ────────────────" ['] no-action ui-item
     s" Français" ['] french ui-check-item 22 tick-at !   \ each in its own language
     s" English" ['] english ui-check-item 23 tick-at !
   ]ui-menu
   s" Aide" s" Help" tr ui-menu[
     s" Les règles" s" The rules" tr ['] rules ui-item
   ]ui-menu
   ['] on-key ui-onkey ;

: load-prefs ( -- )
   s" halebarde" prefs-app
   3 s" levelw" pref@  dup 1 6 within if 0 side-level! else drop then
   3 s" levelb" pref@  dup 1 6 within if 1 side-level! else drop then
   0 s" twin" pref@  0<> to twin-rule
   0 s" pieces" pref@  0<> 1 and to piece-style
   0 s" view" pref@  0<> to full-board
   0 s" nocoords" pref@  0<> to hide-coords
   1 s" lang" pref@  0<> 1 and to lang
   turn-rule s" rule" pref@  dup 0 4 within if to turn-rule else drop then ;
\ the window again, in the other language: the game goes on where it was
: again ( -- )   begin rebuild while  0 to rebuild  build refresh ticks tick ui-run  repeat ;
' again is again-here

[defined] halebarde-no-run [if] [else]
ms-ticks halebarde-seed !
load-prefs
build
restart
ticks
tick
ui-run
again
bye
[then]

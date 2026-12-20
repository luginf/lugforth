\ Game of Pig in a native window, against the computer.
\ Adapted from the version for UF Forth (Uxn) of
\ https://gitlab.com/garvalf/forth-is-fun : same rules, same pictures (media/).
\ Rules: http://cs.gettysburg.edu/projects/pig/piggame.html
\
\ Each turn a player rolls a die until they hold or roll a 1. A 1 loses all
\ the points of the turn, "Hold" adds them to the score. The first player
\ with 100 points wins. The computer holds at 20 points.
\ Keys: r roll, h hold, n new game.
\
\ Needs a ui library (make -C ports/iup, docs/en/10_UI.md), or the web build:
\   lugforth examples/games/pig/ui_pig.fs
\   terminal.html?run=ui_pig.fs

ui

include media/pig08x08.f
include media/dice01-10x08.f
include media/dice02-10x08.f
include media/dice03-10x08.f
include media/dice04-10x08.f
include media/dice05-10x08.f
include media/dice06-10x08.f
decimal

create faces   dice01-10x08 , dice02-10x08 , dice03-10x08 ,
               dice04-10x08 , dice05-10x08 , dice06-10x08 ,

( ---- Game state ---- )
100 constant maxscore   \ points needed to win
20 constant holdat      \ the computer holds with this many turn points
700 constant pause-ms   \ between two rolls of the computer

0 value score           0 value computer-score
0 value turn-score      \ points of the turn, not yet in a score
0 value turn            \ 0 player, 1 computer
2 value winner          \ 0 player, 1 computer, 2 no one
0 value mynumber        \ last die value
0 value pmsg            0 value pgain    \ the player's last turn
0 value cmsg            0 value gain     \ the computer's last turn
0 value before          \ computer score before its turn
0 value cpu             \ true while the computer plays

: game-over? ( -- f )   winner 2 < ;

( ---- Pictures: 1 bit per pixel, tiles of 8x8, drawn twice as large ---- )
0 value tiles-at   0 value across   0 value left-x   0 value top-y
0 value dot-x   0 value dot-y
: bits ( byte x y -- )   \ a line of 8 pixels
   to dot-y  to dot-x
   8 0 do  dup 128 i rshift and if dot-x i 2* + dot-y ui-dot then  loop drop ;
: picture ( data across x y -- )   \ across tiles wide, 8 tiles high
   to top-y  to left-x  to across  to tiles-at
   $000000 ui-ink  2 ui-pen
   across 8 * 0 do
     8 0 do
       tiles-at j 8 * + i + c@
       j across mod 16 * left-x +
       j across / 8 * i + 2* top-y +
       bits
     loop
   loop ;

: draw-table
   ui-erase
   mynumber 0> if mynumber 1- cells faces + @ 16 0 6 picture then
   pig08x08 8 264 6 picture ;

( ---- What the labels say ---- )
create text 160 allot   0 value text#
: text0   0 to text# ;
: text+ ( a n -- )   160 text# - min 0 max  >r text text# + r@ cmove  r> +to text# ;
: number+ ( n -- )   0 <# #s #> text+ ;
: show ( w -- )   >r text text# r> ui-text! ;

0 value w-turn   0 value w-turn-score   0 value w-score   0 value w-computer
0 value w-you    0 value w-it           0 value w-winner

: refresh
   draw-table
   text0  turn 0= if s" Your turn" else s" Computer's turn" then text+
   game-over? if text0 s" Game over" text+ then  w-turn show
   text0  s" Turn score: " text+  turn-score number+  w-turn-score show
   text0  s" Your score: " text+  score number+  w-score show
   text0  s" Computer score: " text+  computer-score number+  w-computer show
   text0
   pmsg 1 = if s" You rolled a 1, too bad!" text+ then
   pmsg 4 = if s" You hold " text+ pgain number+ s"  points" text+ then
   w-you show
   text0
   cmsg 2 = if s" The computer rolled a 1" text+ then
   cmsg 3 = if s" The computer got " text+ gain number+ s"  points" text+ then
   w-it show
   text0
   winner 0= if s" You won! Roll or n for a new game." text+ then
   winner 1 = if s" The computer won! Roll or n for a new game." text+ then
   w-winner show ;

( ---- Rules ---- )
: d6 ( -- n )   6 random 1+ ;
: switch-turn   1 turn - to turn ;
: total ( -- n )   turn if computer-score else score then  turn-score + ;
: bank   turn if turn-score +to computer-score else turn-score +to score then
   0 to turn-score ;
: end-turn   \ bank the points, declare the winner or pass the turn
   total maxscore >= if turn to winner then
   bank
   game-over? 0= if switch-turn then ;
: roll-die
   d6 to mynumber
   mynumber 1 = if
     0 to turn-score
     turn if 2 to cmsg else 1 to pmsg then
     switch-turn
   else
     mynumber +to turn-score
     total maxscore >= if end-turn then
   then ;

: computer-done? ( -- f )
   turn 0= game-over? or if -1 exit then
   turn-score holdat >= if end-turn -1 exit then
   0 ;

defer next-roll
: computer-step   \ one roll, then the next one after a pause
   cpu 0= if exit then
   roll-die
   computer-done? if
     0 to cpu
     computer-score before - to gain
     game-over? 0=  gain 0<> and if 3 to cmsg then
   else pause-ms ['] next-roll ui-after then
   refresh ;
' computer-step is next-roll

: after-player-move
   game-over? 0=  turn 1 = and if
     0 to turn-score   computer-score to before   -1 to cpu
     pause-ms ['] next-roll ui-after
   then ;

: new-game
   0 to score  0 to computer-score  0 to turn-score  0 to turn
   2 to winner  0 to mynumber  0 to pmsg  0 to cmsg  0 to gain  0 to pgain
   0 to cpu
   refresh ;

: roll-it
   cpu if exit then
   game-over? if new-game exit then
   turn 0= if 0 to pmsg  0 to cmsg  roll-die  after-player-move then
   refresh ;

: hold-turn
   game-over?  turn 0<> or  turn-score 0= or  cpu or if exit then
   turn-score to pgain  4 to pmsg  0 to cmsg
   end-turn  after-player-move
   refresh ;

( ---- The window ---- )
: on-key
   ui-key case
     [char] r of roll-it endof
     [char] h of hold-turn endof
     [char] n of new-game endof
   endcase ;
: no-mouse ;
: rules
   s" Roll the die as long as you like, then hold to keep the points of your turn. A 1 loses them all. The first to 100 wins."
   ui-message ;

: build
   s" Game of Pig" ui-window
     s" " ui-label   ui-last to w-turn
     400 140 ['] no-mouse ui-canvas
     ui-row[
       s" Roll" ['] roll-it ui-button
       s" Hold" ['] hold-turn ui-button
     ]ui-row
     s" " ui-label   ui-last to w-turn-score
     s" " ui-label   ui-last to w-score
     s" " ui-label   ui-last to w-computer
     s" " ui-label   ui-last to w-you
     s" " ui-label   ui-last to w-it
     s" " ui-label   ui-last to w-winner
   s" Game" ui-menu[
     s" New game" ['] new-game ui-item
     s" Quit" ['] ui-quit ui-item
   ]ui-menu
   s" Help" ui-menu[
     s" Rules" ['] rules ui-item
   ]ui-menu
   ['] on-key ui-onkey
   new-game ;

ms-ticks 1 or rand-seed !
build
ui-run
bye

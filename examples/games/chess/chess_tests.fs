\ Tests of the chess engine chess.fs:  lugforth examples/games/chess/chess_tests.fs
\ (the output ends with PASS). The engine is read line by line and each line
\ evaluated with the layers of Lugforth off (layers-base): it uses the words
\ of the Forth 2012 standard only.

variable tn   variable tfail
: t= ( actual expected -- )
  1 tn +!  2dup <> if
    ." FAIL test " tn @ . ." got " over . ." expected " dup . cr  1 tfail +!
  then 2drop ;

( ---- Loading the engine with the standard words alone ---- )
create line-buf 256 allot
create path-buf 80 allot
: open-here ( a n -- fid )   \ a file of this folder, from the root of the repository or from here
   >r  s" examples/games/chess/" path-buf swap move  path-buf 21 + r@ move
   path-buf r@ 21 + r/o open-file 0= if r> drop exit then drop
   path-buf 21 + r> r/o open-file throw ;
: load-standard ( a n -- )   \ evaluates each line, as a Forth with the standard words only
   open-here >r
   begin line-buf 256 r@ read-line throw while line-buf swap evaluate repeat drop
   r> close-file throw ;
: chess-no-run ;   \ chess_console.fs loads without playing
: chess-cursor-no-run ;   \ so does chess_cursor.fs
[defined] layers-base [if] layers-base [then]   \ the standard words alone
s" chess.fs" ' load-standard catch [   \ [: a line that failed may have left a definition open
s" chess_console.fs" ' load-standard catch [
s" chess_cursor.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=  0 t=  0 t=   \ 1, 2, 3: the engine, the console and the cursor console loaded with the standard words only

( ---- The rules: positions counted by perft, compared with known numbers ---- )
new-game  1 perft 20 t=   2 perft 400 t=   3 perft 8902 t=
\ "Kiwipete": castling, en passant, promotions, pins
s" r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1" fen!
1 perft 48 t=   2 perft 2039 t=
s" 8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1" fen!   3 perft 2812 t=
s" r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1" fen!   2 perft 264 t=
s" rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8" fen!   2 perft 1486 t=

( ---- Moves typed and taken back ---- )
: move! ( a n -- f )   >move if make-move true else false then ;
new-game  eval-score 0 t=   side 1 t=
s" e2e4" move! -1 t=   side -1 t=   4 3 piece@ pawn t=   4 1 piece@ 0 t=
s" e7e5" move! -1 t=   s" e1e3" move! 0 t=   s" x9y9" move! 0 t=   s" e4" move! 0 t=
unmake-move unmake-move   eval-score 0 t=   4 1 piece@ pawn t=   moves# 0 t=
\ castling moves the rook; taking it back puts it again
s" r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1" fen!
s" e1g1" move! -1 t=   6 0 piece@ king t=   5 0 piece@ rook t=   7 0 piece@ 0 t=
s" e8c8" move! -1 t=   2 7 piece@ king negate t=   3 7 piece@ rook negate t=
unmake-move unmake-move   7 0 piece@ rook t=   0 7 piece@ rook negate t=
\ en passant takes the pawn beside
s" 4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1" fen!
s" e5d6" move! -1 t=   3 4 piece@ 0 t=   3 5 piece@ pawn t=
unmake-move   3 4 piece@ pawn negate t=
\ promotion: queen by default, or the piece asked for
s" 8/4P3/8/8/8/8/8/k3K3 w - - 0 1" fen!
s" e7e8" move! -1 t=   4 7 piece@ queen t=   unmake-move
s" e7e8n" move! -1 t=   4 7 piece@ knight t=   unmake-move   4 6 piece@ pawn t=
s" e7e8" >move drop move>s s" e7e8q" compare 0 t=

( ---- The end of a game ---- )
new-game  outcome 0 t=
s" f2f3" move! drop  s" e7e5" move! drop  s" g2g4" move! drop  s" d8h4" move! drop
in-check? -1 t=   outcome 1 t=   legal 0 t=           \ the fool's mate
s" 7k/5Q2/6K1/8/8/8/8/8 b - - 0 1" fen!   outcome 2 t=   \ stalemate
s" 7k/8/6K1/8/8/8/8/5B2 b - - 0 1" fen!   outcome 4 t=   \ king and bishop
s" 7k/8/6K1/8/8/8/8/5R2 b - - 99 1" fen!   s" h8g8" move! drop  outcome 3 t=

( ---- The computer ---- )
2 to level
s" 6k1/5ppp/8/8/8/8/5PPP/R5K1 w - - 0 1" fen!   think move>s s" a1a8" compare 0 t=
s" r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 4 4" fen!
think move>s s" h5f7" compare 0 t=                     \ the scholar's mate
s" 4k3/8/8/8/8/8/3q4/4K3 w - - 0 1" fen!   think move>s s" e1d2" compare 0 t=   \ take the queen
3 to level  new-game  think dup 0<> -1 t=  make-move  side -1 t=  eval-score 0 > -1 t=
s" 7k/5Q2/6K1/8/8/8/8/8 b - - 0 1" fen!   think 0 t=     \ no move

( ---- The console ---- )
: cmd ( a n -- )   command ;
s" two" cmd  computer 0 t=   s" new" cmd  s" e2e4" cmd  4 3 piece@ pawn t=  side -1 t=
s" e7e5" cmd  s" undo" cmd  side -1 t=  4 6 piece@ pawn negate t=
s" level 2" cmd  level 2 t=   s" level 9" cmd  level 2 t=
s" black" cmd  computer 1 t=  flipped -1 t=   s" white" cmd  computer -1 t=
s" fen 4k3/8/8/8/8/8/8/4K2R w K - 0 1" cmd  s" e1g1" cmd  6 0 piece@ king t=
s" quit" cmd  quitting -1 t=

( ---- The cursor console: taking a piece, the squares it can go to ---- )
s" two" cmd  s" new" cmd  home-cursor   cur-c cur-r scr>sq 4 1 >sq t=
4 1 >sq enter-sq   sel 4 1 >sq t=   4 3 >sq target? -1 t=   4 5 >sq target? 0 t=
0 4 >sq enter-sq   msg 1 t=   sel 4 1 >sq t=            \ a square it cannot reach
4 3 >sq enter-sq   4 3 piece@ pawn t=   sel 0 t=   side -1 t=
4 6 >sq enter-sq   sel 4 6 >sq t=   0 to sel
4 3 >sq enter-sq   msg 4 t=   sel 0 t=                  \ not a piece of black
1 to flipped   0 0 scr>sq 7 0 >sq t=   0 to flipped
s" fen 4k3/P7/8/8/8/8/8/4K3 w - - 0 1" cmd   0 6 >sq to sel
0 7 >sq move-to m-promo queen t=   0 6 >sq move-to 0 t=   0 to sel

( ---- The game played with the mouse, chess_play.fs, and the pictures ---- )
\ loaded after the tests of the console: both have computer and flipped
[defined] layers-base [if] layers-base [then]
s" chess_art.fs" ' load-standard catch [
s" chess_art_vec.fs" ' load-standard catch [
s" chess_play.fs" ' load-standard catch [
[defined] layers-all [if] layers-all [then]
0 t=  0 t=  0 t=   \ the two sets of pictures and the game: standard words only too
variable moves-heard   variable redraws
: heard ( capture? -- )   drop 1 moves-heard +! ;   ' heard is moved
: redrawn ( -- )   1 redraws +! ;   ' redrawn is changed
1 to level  restart  -1 to computer  0 to flipped
12 click   selected 0 t=                     \ a square off the board, or empty: nothing
4 1 >sq click   selected 4 1 >sq t=   4 3 >sq target? -1 t=   4 4 >sq target? 0 t=
4 3 >sq click   4 3 piece@ pawn t=   moves-heard @ 1 t=   selected 0 t=   last-move m-to 4 3 >sq t=
computer-turn? -1 t=   computer-plays   side 1 t=   moves-heard @ 2 t=
take-back   moves# 0 t=   side 1 t=
\ the keyboard cursor
0 to computer  0 to flipped  restart  0 to kbd
1 0 cursor-move  kbd -1 t=  kbd-x 4 t=  kbd-y 6 t=
kbd-play selected kbd-sq t=  0 -1 cursor-move  0 -1 cursor-move  kbd-play  moves# 1 t=
-9 -9 cursor-move  kbd-x 0 t=  kbd-y 0 t=   kbd-off  kbd 0 t=
-1 to computer  restart
-1 play-as   computer 1 t=   flipped -1 t=   change-sides   computer -1 t=   flipped 0 t=
two-players computer 0 t=   two-players computer side negate t=
\ the squares on the screen, seen from white then from black
0 0 40 >screen 280 t= 0 t=   5 285 40 screen> -1 t= 21 t=   320 0 40 screen> 0 t=
-1 to flipped   0 0 40 >screen 0 t= 280 t=   5 285 40 screen> drop 98 t=   0 to flipped
\ the pictures: a row of the king, the glyph of A
king 0 art-row 12 s" .....xx....." compare 0 t=
\ the vector pieces: the polygons in the square (a pixel more), the three inks used
variable polygons   variable outside   variable inks
: in? ( n -- f )   -16 785 within ;   \ 48 pixels in sixteenths, and a pixel around
: t-polygon ( a n -- )
   1 polygons +!
   2* 0 do dup i cells + @ in? 0= if 1 outside +! then loop drop ;
: t-ink ( class -- )   1 swap lshift inks @ or inks ! ;
' t-polygon is vpolygon   ' t-ink is vink
7 1 do 0 polygons ! 0 outside ! 0 inks !  i 0 0 48 vector-piece
  polygons @ 5 > -1 t=  outside @ 0 t=  inks @ 7 t= loop
char A glyph 31725 t=   char a glyph 31725 t=

depth 0 t=
: report ( -- )   tfail @ 0= if ." PASS " tn @ . cr else ." FAILED " tfail @ . cr then ;
report
bye

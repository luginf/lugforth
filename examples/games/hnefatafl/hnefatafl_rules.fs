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

\ The rules of Hnefatafl as played here, a line at a time, for the four
\ front ends: xt ( a n -- ) takes each line.

: tafl-rules {: xt :}   ( xt -- )
   s" HNEFATAFL, THE RULES OF FETLAR (11 X 11)" xt execute
   s" " xt execute
   s" 24 attackers along the edges, the king and 12" xt execute
   s" defenders in the middle. The attackers begin." xt execute
   s" " xt execute
   s" Every piece moves like the rook of chess." xt execute
   s" Only the king may stop on the throne (the" xt execute
   s" centre) or on a corner. The others may cross" xt execute
   s" the empty throne." xt execute
   s" " xt execute
   s" A piece is taken when the other side closes it" xt execute
   s" between two of its pieces, or between one and a" xt execute
   s" corner or the empty throne. Moving between two" xt execute
   s" enemies is safe. The king takes too." xt execute
   s" " xt execute
   s" The king is taken when four attackers surround" xt execute
   s" it, or three and the empty throne." xt execute
   s" On the edge it cannot be taken." xt execute
   s" " xt execute
   s" The king wins by reaching a corner." xt execute
   s" The attackers win by taking the king, or by" xt execute
   s" surrounding all the defenders." xt execute
   s" A side that cannot move loses." xt execute
   s" " xt execute
   s" Draw: the same position three times, or 100" xt execute
   s" half moves without a capture." xt execute
;

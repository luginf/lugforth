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

\ A reader of Wavefront OBJ models and of their MTL colors, from texts in
\ memory. It gives corners of 9 floats (place, normal, color), three for
\ each triangle, laid in the dictionary: what gl-buffer takes.
\   mtl-a mtl-n obj-colors              \ the materials first
\   obj-a obj-n obj-mesh ( -- a bytes )
\ Read: v, vn, f (polygons are cut in triangles; v, v/t, v//n, v/t/n,
\ counted from the end when negative), usemtl, newmtl, Kd. Left aside:
\ textures, groups, smoothing, lines, curves, and the mtllib line.
\ A face without normals gets the one of its plane. -24 is thrown for a
\ number or an index that cannot be read.

36 constant obj-corner      ( bytes of a corner )
fvariable obj-scale         ( the places are multiplied by it, )
fvariable obj-dx            ( then moved )
fvariable obj-dy
fvariable obj-dz
1e obj-scale sf!   0e obj-dx sf!   0e obj-dy sf!   0e obj-dz sf!

( ---- Lines and words ---- )
0 value obj-at   0 value obj-end    ( what is left of the text )
0 value obj-ln   0 value obj-ln-end ( what is left of the line )
: obj-text ( a n -- )   over + to obj-end  to obj-at ;
: obj-more? ( -- f )   obj-at obj-end < if obj-at c@ 10 <> else 0 then ;
: obj-line ( -- f )   ( takes the next line; 0 when there is none )
  obj-at obj-end >= if 0 exit then
  obj-at to obj-ln
  begin obj-more? while 1 +to obj-at repeat
  obj-at to obj-ln-end   1 +to obj-at   -1 ;
: obj-blank? ( -- f )   obj-ln c@ 33 < ;
: obj-skip? ( -- f )   obj-ln obj-ln-end < if obj-blank? else 0 then ;
: obj-in? ( -- f )   obj-ln obj-ln-end < if obj-blank? 0= else 0 then ;
: obj-word ( -- a n )   ( n is 0 at the end of the line )
  begin obj-skip? while 1 +to obj-ln repeat
  obj-ln
  begin obj-in? while 1 +to obj-ln repeat
  obj-ln over - ;
: obj-float ( -- ) ( F: -- r )   obj-word dup 0= if -24 throw then  >float 0= if -24 throw then ;

( ---- Materials ---- )
128 constant obj-materials
32 constant obj-name-size
obj-name-size 2 cells + constant obj-material-size
create obj-table obj-materials obj-material-size * allot
0 value obj-materials#
$c0c0c0 constant obj-plain      ( the color of a face with no material )
: obj-material ( i -- a )   obj-material-size * obj-table + ;
: obj-color@ ( i -- rgb )   obj-material @ ;
: obj-name@ ( i -- a n )   obj-material cell+ dup cell+ swap @ ;
: obj-add {: a n | m :}   ( a n -- )
  obj-materials# obj-materials = if -24 throw then
  obj-materials# obj-material to m
  obj-plain m !
  n obj-name-size min to n   n m cell+ !
  a m 2 cells + n move
  obj-materials# 1+ to obj-materials# ;
: obj-find {: a n | i :}   ( a n -- rgb )
  begin i obj-materials# < while
    i obj-name@ a n compare 0= if i obj-color@ exit then
    i 1+ to i
  repeat obj-plain ;
: obj-byte ( F: v -- ) ( -- n )   255e f* 0.5e f+ f>s 0 max 255 min ;
: obj-kd ( -- )
  obj-materials# 0= if exit then
  obj-float obj-byte 16 lshift   obj-float obj-byte 8 lshift or   obj-float obj-byte or
  obj-materials# 1- obj-material ! ;
: obj-mtl-line ( -- )
  obj-word
  2dup s" newmtl" compare 0= if 2drop obj-word obj-add exit then
  s" Kd" compare 0= if obj-kd then ;
: obj-colors ( a n -- )   ( the text of an MTL; forgets the earlier materials )
  0 to obj-materials#  obj-text
  begin obj-line while obj-mtl-line repeat ;

( ---- Places and normals ---- )
0 value obj-v     0 value obj-vn      ( the tables, 3 floats each )
0 value obj-v#    0 value obj-vn#     ( how many are read )
: obj-count {: a n tag tag# | found :}   ( a n tag tag# -- found )
  a n obj-text
  begin obj-line while
    obj-word tag tag# compare 0= if found 1+ to found then
  repeat found ;
: obj-triple, ( a -- )
  obj-float dup sf!   obj-float dup 4 + sf!   obj-float 8 + sf! ;
: obj-v-line ( -- )   obj-v# 12 * obj-v + obj-triple,  obj-v# 1+ to obj-v# ;
: obj-vn-line ( -- )   obj-vn# 12 * obj-vn + obj-triple,  obj-vn# 1+ to obj-vn# ;

( ---- Faces ---- )
64 constant obj-most                  ( corners of a face )
create obj-fv obj-most cells allot    ( the place of each corner, from 0 )
create obj-fn obj-most cells allot    ( its normal, -1 for none )
0 value obj-f#
0 value obj-tone                      ( the color of the faces that come )
0 value obj-p   0 value obj-p-end     ( what is left of a corner )
: obj-peek ( -- c )   obj-p obj-p-end < if obj-p c@ else 0 then ;
: obj-step ( -- )   obj-p 1+ to obj-p ;
: obj-digit? ( -- f )   obj-peek [char] 0 [char] 9 1+ within ;
: obj-integer {: | n sign :}   ( -- n )   ( 0 when there is no digit )
  obj-peek [char] - = to sign
  sign if obj-step then
  begin obj-digit? while n 10 * obj-peek [char] 0 - + to n obj-step repeat
  sign if 0 n - else n then ;
: obj-slash ( -- f )   obj-peek [char] / = dup if obj-step then ;
: obj-index {: i count -- j :}   ( the index of the file, made to count from 0 )
  i 0< if count i + else i 1- then
  dup 0< over count >= or if -24 throw then ;
: obj-face-corner {: a n | v vn :}   ( a n -- )
  obj-f# obj-most = if -24 throw then
  a to obj-p   a n + to obj-p-end
  obj-integer obj-v# obj-index to v
  -1 to vn
  obj-slash if
    obj-integer drop
    obj-slash if obj-integer dup if obj-vn# obj-index to vn else drop then then
  then
  v obj-f# cells obj-fv + !   vn obj-f# cells obj-fn + !
  obj-f# 1+ to obj-f# ;
: obj-place ( k -- a )   cells obj-fv + @ 12 * obj-v + ;
create obj-flat 12 allot              ( the normal of the plane of the face )
create obj-e1 12 allot   create obj-e2 12 allot
: obj-edge {: k e :}   ( from corner 0 to corner k )
  3 0 do
    k obj-place i 4 * + sf@   0 obj-place i 4 * + sf@   f-   e i 4 * + sf!
  loop ;
: obj-cross {: a b :}   ( -- ) ( F: -- e1[a]*e2[b] - e1[b]*e2[a] )
  obj-e1 a + sf@ obj-e2 b + sf@ f*   obj-e1 b + sf@ obj-e2 a + sf@ f*   f- ;
: obj-plane ( -- )
  1 obj-e1 obj-edge   2 obj-e2 obj-edge
  4 8 obj-cross obj-flat sf!
  8 0 obj-cross obj-flat 4 + sf!
  0 4 obj-cross obj-flat 8 + sf! ;
: obj-moved {: a d :}   ( a d -- ) ( appends one coordinate of a place )
  a sf@ obj-scale sf@ f*  d sf@ f+  sf, ;
: obj-part, ( n -- )   $ff and s>f 255e f/ sf, ;
: obj-put {: k | p n :}   ( k -- )   ( appends the corner k of the face )
  k obj-place to p
  p obj-dx obj-moved   p 4 + obj-dy obj-moved   p 8 + obj-dz obj-moved
  k cells obj-fn + @ dup 0< if drop obj-flat else 12 * obj-vn + then to n
  n sf@ sf,   n 4 + sf@ sf,   n 8 + sf@ sf,
  obj-tone 16 rshift obj-part,  obj-tone 8 rshift obj-part,  obj-tone obj-part, ;
: obj-triangle ( k -- )   0 obj-put  dup obj-put  1+ obj-put ;
: obj-f-line ( -- )
  0 to obj-f#
  begin obj-word dup while obj-face-corner repeat 2drop
  obj-f# 3 < if exit then
  obj-plane
  obj-f# 1- 1 do i obj-triangle loop ;

( ---- The model ---- )
: obj-obj-line ( -- )
  obj-word
  2dup s" v" compare 0= if 2drop obj-v-line exit then
  2dup s" vn" compare 0= if 2drop obj-vn-line exit then
  2dup s" f" compare 0= if 2drop obj-f-line exit then
  s" usemtl" compare 0= if obj-word obj-find to obj-tone then ;
: obj-mesh {: a n | start :}   ( a n -- a' bytes )
  align here to obj-v    a n s" v" obj-count 12 * allot
  align here to obj-vn   a n s" vn" obj-count 12 * allot
  0 to obj-v#   0 to obj-vn#   obj-plain to obj-tone
  align here to start
  a n obj-text
  begin obj-line while obj-obj-line repeat
  start here start - ;

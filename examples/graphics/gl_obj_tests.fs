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

\ Tests of the OBJ reader, with no window:
\   lugforth examples/graphics/gl_obj_tests.fs </dev/null

include gl_obj.fs

0 value checks
: check ( f n -- )
  swap if drop checks 1+ to checks else ." FAIL: check " . cr 1 terminate then ;
: near? ( F: r s -- ) ( -- f )   f- fabs 0.001e f< ;

create text 600 allot   0 value text#
: line+ ( a n -- )   dup >r text text# + swap move  r> text# + to text#
  10 text text# + c!  text# 1+ to text# ;

( the materials )
0 to text#
s" # a comment" line+
s" newmtl red" line+   s" Kd 1 0 0" line+
s" newmtl half" line+  s" Kd 0.5 0.25 1.0" line+
text text# obj-colors
obj-materials# 2 = 1 check
s" red" obj-find $ff0000 = 2 check
s" half" obj-find $8040ff = 3 check
s" none" obj-find obj-plain = 4 check

( a square cut in two triangles, then the same by negative indices, with CR and a normal )
0 to text#
s" mtllib elsewhere.mtl" line+
s" v 0 0 0 1 1 1" line+   s" v 1 0 0" line+   s" v 1 1 0" line+   s" v 0 1 0" line+
s" vn 0 0 -1" line+
s" usemtl red" line+
s" f 1 2 3 4" line+
s" usemtl half" line+
s" f -4//-1 -3/7/1 -2//1" line+   13 text text# 1- + c!   10 text text# + c!  text# 1+ to text#   ( ends in CR LF )
0 value mesh   0 value bytes
text text# obj-mesh to bytes to mesh
bytes 9 obj-corner * = 5 check
obj-v# 4 = 6 check
: at@ ( corner float -- ) ( F: -- r )   4 * swap obj-corner * + mesh + sf@ ;
0 0 at@ 0e near? 7 check
1 0 at@ 1e near? 8 check
2 1 at@ 1e near? 9 check
5 1 at@ 1e near? 10 check          ( the second triangle of the square ends on corner 4 )
0 5 at@ 1e near? 11 check          ( no normal in the file: the one of the plane, toward z )
0 6 at@ 1e near? 12 check          ( red )
6 5 at@ -1e near? 13 check         ( the normal of the file )
6 6 at@ 128e 255e f/ near? 14 check

( scale and move )
2e obj-scale sf!   10e obj-dy sf!
text text# obj-mesh drop to mesh
1 0 at@ 2e near? 15 check
1 1 at@ 10e near? 16 check

( what cannot be read )
: bad ( a n -- ior )   0 to text#  line+  text text# ['] obj-mesh catch ;
s" f 1 2 3" bad -24 = 17 check
2drop
s" v 0 zero 0" bad -24 = 18 check
2drop

." PASS " checks . cr
bye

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

\ Dirac's belt trick: a cube held by six ribbons turns for ever, and they never
\ tangle. After one turn the cube is back but the ribbons are not; after two
\ turns, everything is. So an electron, of spin 1/2.
\   lugforth examples/graphics/spin_illusion/gl_dirac.fs
\ Space: stop, go. Left, Right: the speed (through zero: the other way). Up,
\ Down: look from higher or lower. Mouse: drag to turn the view; the buttons
\ at the top: - and + for the speed. T, or the button at the bottom right:
\ glass, as the other illusions here (grains seen through, glowing edges, no
\ light, a cavalier projection, no line under another: nothing says what is in
\ front, so which way does it turn?) and back. R: the first view. Esc leaves.
\
\ How: a point of a ribbon at the distance r from the middle is turned by the
\ rotation q(s), s going from 0 at the cube to 1 at the fixed end:
\     q(s) = a b(s) a b(s)^-1
\ a is the turn of a quarter of the cube's angle round the upright axis, b(s)
\ the turn of s half turns (as a quaternion) round a level axis. At s = 0, b is
\ 1 and q is a a, the turn of the cube. At s = 1, b flips the axis of a, q is 1:
\ the end does not move. Each sphere round the middle turns as one piece, so
\ two ribbons never cross. All that is done by the vertex shader; the Forth
\ makes the flat mesh once and gives an angle at each frame.

opengl
include ../tiny_font.fs

( ---- The shaders ---- )
: vertex-source r|
layout(location = 0) in vec4 place;   // u along (0..1), w across (-1..1), which, 0
uniform vec4 state;                   // the cube's angle, yaw, pitch, glass
uniform vec4 size;                    // width, height, height of the bar, 0
out vec2 uv;
flat out int which;
out vec3 where;
const float H = 0.42;                 // half a side of the cube
const float R = 2.05;                 // where the ribbons are held

vec4 mul(vec4 a, vec4 b) {
  return vec4(a.w * b.xyz + b.w * a.xyz + cross(a.xyz, b.xyz), a.w * b.w - dot(a.xyz, b.xyz));
}
vec3 turned(vec4 q, vec3 p) { return p + 2.0 * cross(q.xyz, cross(q.xyz, p) + q.w * p); }
vec4 about(float r) {                 // the rotation at the distance r
  float s = smoothstep(0.74, 1.92, r) * 1.5707963;
  float h = state.x * 0.25;
  vec4 a = vec4(0.0, sin(h), 0.0, cos(h));
  vec4 b = vec4(sin(s), 0.0, 0.0, cos(s));
  return mul(mul(a, b), mul(a, vec4(-b.xyz, b.w)));
}
vec3 dirs[6] = vec3[6](vec3(1, 0, 0), vec3(-1, 0, 0), vec3(0, 1, 0), vec3(0, -1, 0),
                       vec3(0, 0, 1), vec3(0, 0, -1));
vec3 sides[6] = vec3[6](vec3(0, 1, 0), vec3(0, 0, 1), vec3(1, 0, 0), vec3(0, 0, 1),
                        vec3(1, 0, 0), vec3(0, 1, 0));
vec3 ribbon(int k, float u, float w) {
  float r = H + (R - H) * u;
  float half_w = 0.14 + 0.08 * smoothstep(0.86, 0.98, u);   // wider at the held end
  return turned(about(r), dirs[k] * r + sides[k] * (w * half_w));
}
void main() {
  float u = place.x, w = place.y;
  int k = int(place.z + 0.5);
  vec3 p;
  if (k < 6) {
    p = ribbon(k, u, w);
  } else {                            // a face of the cube: u and w across it
    int f = k - 6;
    vec3 n = dirs[f], t = sides[f], v = cross(n, t);
    p = turned(about(0.0), (n + t * (u * 2.0 - 1.0) + v * w) * H);
  }
  uv = vec2(u, w);
  which = k;
  // glass: a cavalier projection, face on at the first view (a drag still turns)
  bool flatly = state.w > 0.5;
  float yaw = flatly ? state.y - 0.55 : state.y, pitch = flatly ? state.z - 0.45 : state.z;
  float cy = cos(yaw), sy = sin(yaw), cp = cos(pitch), sp = sin(pitch);
  p = vec3(p.x * cy + p.z * sy, p.y, p.z * cy - p.x * sy);
  p = vec3(p.x, p.y * cp - p.z * sp, p.y * sp + p.z * cp);
  where = p;
  float free_h = size.y - size.z;
  float unit = min(size.x, free_h) / 4.5;            // pixels for one unit
  float wide = 1.0 - p.z * 0.09;                      // a little perspective
  if (flatly) {                                        // none: depth slants, at 45, by half
    wide = 1.0;
    p.xy -= vec2(0.354, 0.354) * p.z;
  }
  vec2 px = vec2(size.x * 0.5, size.z + free_h * 0.5) + vec2(p.x, -p.y) * unit / wide;
  gl_Position = vec4(px.x / size.x * 2.0 - 1.0, 1.0 - px.y / size.y * 2.0, -p.z * 0.2, 1.0);
}
| ;
: fragment-source r|
in vec2 uv;
flat in int which;
in vec3 where;
out vec4 color;
uniform vec4 state;
float hash(vec2 p) {
  highp uint h = uint(int(p.x) + 4096) * 747796405u + uint(int(p.y) + 4096) * 2891336453u
           + uint(which) * 1181783497u;
  h = ((h >> ((h >> 28u) + 4u)) ^ h) * 277803737u;
  return float((h >> 22u) ^ h) / 4294967296.0;
}
// grains fixed on the surface, the rest left open; the edges glow. The depth
// is by kind, not by place: a line is never under another, nor under grains,
// so nothing says what is in front.
void glass() {
  float rim = which < 6 ? (1.0 - abs(uv.y)) / fwidth(uv.y)
                        : min((1.0 - abs(uv.y)) / fwidth(uv.y),
                              (1.0 - abs(uv.x * 2.0 - 1.0)) / (2.0 * fwidth(uv.x)));
  if (which < 6 && uv.x > 0.975) rim = 0.0;
  if (rim < 1.3) { color = vec4(1.00, 0.86, 1.00, 1.0); gl_FragDepth = 0.1; return; }
  if (rim < 2.6) { color = vec4(0.55, 0.30, 0.62, 1.0); gl_FragDepth = 0.2; return; }
  gl_FragDepth = 0.5;
  vec2 cell = floor(uv * (which < 6 ? vec2(80.0, 7.0) : vec2(34.0, 17.0)));
  if (hash(cell) > 0.34) discard;
  float k = hash(cell + 137.0);
  color = vec4(mix(vec3(0.22, 0.17, 0.32), vec3(0.97, 0.94, 1.0), k * k), 1.0);
}
const vec3 paints[6] = vec3[6](vec3(0.72, 0.16, 0.17), vec3(0.45, 0.18, 0.68),
                               vec3(0.15, 0.55, 0.53), vec3(0.62, 0.70, 0.90),
                               vec3(0.92, 0.79, 0.55), vec3(0.24, 0.62, 0.36));
void main() {
  if (state.w > 0.5) { glass(); return; }
  gl_FragDepth = gl_FragCoord.z;
  vec3 n = normalize(cross(dFdx(where), dFdy(where)));
  if (n.z < 0.0) n = -n;
  float light = 0.72 + 0.28 * max(dot(n, normalize(vec3(-0.3, 0.6, 0.75))), 0.0);
  vec3 c;
  bool edge;
  if (which < 6) {
    c = paints[which];
    if (!gl_FrontFacing) c = mix(c, vec3(1.0), 0.42);        // the other side is paler
    edge = abs(uv.y) > 1.0 - 1.6 * fwidth(uv.y);
    if (uv.x > 0.975) c = vec3(0.06, 0.08, 0.20);            // held here
  } else {
    c = vec3(0.80, 0.82, 0.86);
    edge = any(bvec2(abs(uv.y) > 1.0 - 2.0 * fwidth(uv.y),
                     abs(uv.x * 2.0 - 1.0) > 1.0 - 4.0 * fwidth(uv.x)));
  }
  color = vec4(edge ? c * 0.35 : c * light, 1.0);
}
| ;
\ the bar: places in pixels, one colour
: bar-vertex r|
layout(location = 0) in vec2 place;
uniform vec4 size;
void main() {
  gl_Position = vec4(place.x / size.x * 2.0 - 1.0, 1.0 - place.y / size.y * 2.0, -0.9 - size.w, 1.0);
}
| ;
: bar-fragment r|
uniform vec4 paint;
out vec4 color;
void main() { color = vec4(paint.rgb, 1.0); }
| ;

0 value program   0 value u-state   0 value u-size
0 value bar-program   0 value u-bar-size   0 value u-paint
create state 4 sfloats allot   create size 4 sfloats allot   create paint 4 sfloats allot
create paper 4 sfloats allot
0.975e paper sf!  0.975e paper 4 + sf!  0.96e paper 8 + sf!  1e paper 12 + sf!

( ---- The mesh, made once: six ribbons and the six faces of the cube ---- )
96 constant segments
6 segments * 6 + 6 * constant corners#   \ two triangles a piece
create mesh corners# 4 * sfloats allot
mesh value pen
: f>pen ( F: r -- )   pen sf!  sfloat +to pen ;
0 value which
: corner ( u w -- )   \ u in 96ths, w -1 or 1
   swap s>f segments s>f f/ f>pen   s>f f>pen   which s>f f>pen   0e f>pen ;
: quad {: u0 u1 :}   \ across, from u0 to u1 along
   u0 -1 corner  u1 -1 corner  u1 1 corner   u0 -1 corner  u1 1 corner  u0 1 corner ;
: make-mesh ( -- )
   mesh to pen
   6 0 do  i to which  segments 0 do  i i 1+ quad  loop  loop
   12 6 do  i to which  0 segments quad  loop ;
0 value mesh-buffer   0 value bar-buffer

( ---- The state ---- )
fvariable angle        \ the cube, radians, 0 to 4 pi
fvariable yaw   fvariable pitch
60 value speed         \ degrees a second, negative: the other way
0 value resume
0 value glassy
create night 4 sfloats allot
0.02e night sf!  0.01e night 4 + sf!  0.04e night 8 + sf!  1e night 12 + sf!
: first-view ( -- )   0.55e yaw sf!   0.45e pitch sf! ;
first-view
12.5663706e fconstant two-turns
: advance ( F: seconds -- )
   speed s>f f* 3.14159265e f* 180e f/  angle sf@ f+
   fdup two-turns f> if two-turns f- then
   fdup f0< if two-turns f+ then  angle sf! ;
: degrees ( -- n )   angle sf@ 180e f* 3.14159265e f/ f>s ;

( ---- The bar: speed, and where the cube is in its two turns ---- )
40000 constant bar-max
create bar-corners bar-max sfloats allot
0 value used
: v, ( x y -- )
   used bar-max 2 - > if 2drop exit then
   swap s>f bar-corners used sfloats + sf!   s>f bar-corners used 1+ sfloats + sf!   2 +to used ;
: ui-box {: x y w h :}
   x y v,  x w + y v,  x y h + v,   x w + y v,  x w + y h + v,  x y h + v, ;
' ui-box is tiny-box
fvariable depth-now
: paint! ( F: r g b -- )   paint 8 + sf!  paint 4 + sf!  paint sf!  1e paint 12 + sf! ;
: flush-bar ( -- )   \ what was collected, in the colour of paint, a little nearer each time
   used if
      depth-now sf@ 0.001e f+ fdup depth-now sf!  size 12 + sf!
      u-bar-size size gl-vec4  u-paint paint gl-vec4
      bar-corners used 4 * gl-buffer   0 2 8 0 gl-pointer
      0 used 2/ gl-triangles   gl-delete-buffer
   then
   0 to used ;
36 constant bar-h
: glass-x ( -- x )   gl-size drop 80 - ;   \ the button, at the bottom right
: glass-y ( -- y )   gl-size nip 34 - ;
: num-str ( n -- a n )   dup abs s>d <# #s rot sign #> ;
: say ( x y a n -- )   2 tiny-type ;
: draw-bar ( -- )
   bar-program gl-use   0e depth-now sf!
   0.16e 0.20e 0.30e paint!   0 0 gl-size drop bar-h ui-box flush-bar
   0.30e 0.36e 0.50e paint!   86 6 24 24 ui-box   168 6 24 24 ui-box  flush-bar
   0.96e 0.96e 0.94e paint!
   10 13 s" SPEED" say   94 13 s" -" say   176 13 s" +" say   120 13 speed num-str say
   210 13 degrees num-str say   262 13 s" OF 720" say
   flush-bar
   0.30e 0.36e 0.50e paint!   glass-x glass-y 72 26 ui-box  flush-bar
   0.96e 0.96e 0.94e paint!
   glass-x 16 +  glass-y 8 +  glassy if s" SOLID" else s" GLASS" then say
   flush-bar ;

( ---- Drawing ---- )
: draw ( -- )
   glassy if night else paper then gl-clear
   gl-size swap s>f size sf!  s>f size 4 + sf!  bar-h s>f size 8 + sf!  0e size 12 + sf!
   angle sf@ state sf!  yaw sf@ state 4 + sf!  pitch sf@ state 8 + sf!
   glassy if 1e else 0e then state 12 + sf!
   program gl-use
   u-state state gl-vec4   u-size size gl-vec4
   mesh-buffer gl-bind   0 4 16 0 gl-pointer
   0 corners# gl-triangles
   draw-bar ;
: prepare ( -- )   \ after gl-screen
   vertex-source fragment-source gl-program to program
   program s" state" gl-uniform to u-state
   program s" size" gl-uniform to u-size
   bar-vertex bar-fragment gl-program to bar-program
   bar-program s" size" gl-uniform to u-bar-size
   bar-program s" paint" gl-uniform to u-paint
   make-mesh   mesh corners# 16 * gl-buffer to mesh-buffer ;

( ---- The keys and the mouse ---- )
: key-hit ( k -- f )   dup pressed? if unpress -1 else drop 0 then ;
: faster ( n -- )   speed + 360 min -360 max to speed ;
0 value down   0 value turning   0 value last-x   0 value last-y
: other-look ( -- )   glassy 0= to glassy ;
: bar-press {: mx :}
   mx 86 110 within if -15 faster then
   mx 168 192 within if 15 faster then ;
: on-button? ( x y -- f )   glass-y >=  swap glass-x >=  and ;
: mouse-turn ( -- )
   LEFT-BUTTON pressed? if
      down 0= if
         -1 to down
         mouse-y bar-h < if mouse-x bar-press else
            mouse-x mouse-y on-button? if other-look else -1 to turning then then
      else
         turning if
            mouse-x last-x - s>f 0.01e f* yaw sf@ f+ yaw sf!
            mouse-y last-y - s>f 0.01e f* pitch sf@ f+ 1.5e fmin -1.5e fmax pitch sf!
         then
      then
      mouse-x to last-x  mouse-y to last-y
   else  0 to down  0 to turning  then ;
: control ( -- )
   mouse-turn
   key-space key-hit if speed if speed to resume 0 to speed else resume to speed then then
   key-left key-hit if -15 faster then
   key-right key-hit if 15 faster then
   key-up key-hit if pitch sf@ 0.1e f+ 1.5e fmin pitch sf! then
   key-down key-hit if pitch sf@ 0.1e f- -1.5e fmax pitch sf! then
   [char] t key-hit if other-look then
   [char] r key-hit if first-view then ;
: step ( -- )   dt 0 max 100 min s>f 1000e f/ advance ;

: demo ( -- )
   800 700 gl-screen   s" It turns for ever and never tangles" title
   prepare  0e angle sf!
   ." Space: stop, go. Left Right: speed. Up Down, or drag: the view. T: glass. R: first view. Esc: leave." cr
   begin
      events control step draw gl-flip
   key-esc pressed? quit? or until
   gl-close ;

[defined] gl-dirac-no-run [if] [else]
demo bye
[then]

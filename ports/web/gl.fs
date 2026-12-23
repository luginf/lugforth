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

\ The opengl words in the web page, on WebGL 2: same words and stack effects
\ as lib/gl.fs, which does them with OpenGL ES 3.0. See docs/en/11_GL.md.
\ NOTE: the block below is a string, so it must not contain a vertical bar,
\ in Forth or in the JavaScript. A tilde ends each JavaScript part.

: opengl r|

sdl2
forth also web also internals also gfx
vocabulary opengl
[defined] apps [if]   also apps definitions previous   transfer opengl previous   [then]
also opengl definitions

r~
(function() {
  var G = context.gl3d = { gl: null, objects: [null] };
  G.keep = function(o) { G.objects.push(o); return G.objects.length - 1; };
  G.get = function(h) { return h > 0 ? G.objects[h] : null; };
})();
~ jseval

( ---- The canvas: the screen of gfx, with a WebGL canvas in place of its 2D one ---- )
JSWORD: gl-js-open { -- f }
  var S = context.sdl, G = context.gl3d;
  var c = document.createElement('canvas');
  c.width = S.w; c.height = S.h;
  c.style.cssText = S.canvas.style.cssText;
  S.canvas.parentNode.replaceChild(c, S.canvas);
  S.canvas = c; S.ctx = null;
  S.layout();
  G.objects = [null];
  G.gl = c.getContext('webgl2', {antialias: true});
  if (!G.gl) { return 0; }
  G.gl.enable(G.gl.DEPTH_TEST);
  return -1;
~
: gl-close ( -- ) close-screen ;
: gl-screen ( w h -- )
  screen  gl-js-open 0= if close-screen ." gl-screen: this browser gives no WebGL 2" cr -1 throw then ;
: gl-flip ( -- ) flip ;

JSWORD: gl-js-version { a -- n }
  var t = context.gl3d.gl.getParameter(context.gl3d.gl.VERSION).slice(0, 120);
  for (var i = 0; i < t.length; ++i) { u8[a + i] = t.charCodeAt(i) & 127; }
  return t.length;
~
create gl-text 128 allot
: gl-version ( -- a n ) gl-text dup gl-js-version ;
JSWORD: gl-size { -- w h }
  return [context.gl3d.gl.drawingBufferWidth, context.gl3d.gl.drawingBufferHeight];
~
JSWORD: gl-clear { color }
  var g = context.gl3d.gl, p = color >> 2;
  g.viewport(0, 0, g.drawingBufferWidth, g.drawingBufferHeight);
  g.clearColor(f32[p], f32[p + 1], f32[p + 2], f32[p + 3]);
  g.clear(g.COLOR_BUFFER_BIT + g.DEPTH_BUFFER_BIT);
~

( ---- Files: fetched from beside the page ---- )
: gl-fetched { len buf }   ( len buf -- buf len )
  len allot  buf web-fetched-copy  buf len ;
: gl-file ( a n -- a' n' )   ( the whole file, kept in the dictionary )
  2dup web-fetch-start  begin yield web-fetched? until
  web-fetched-length dup 0< if drop ." gl-file: no file " type cr -38 throw then
  nip nip  align here  gl-fetched ;

( ---- Shaders ---- )
JSWORD: gl-js-program { va vn fa fn log -- p n }
  var G = context.gl3d, g = G.gl;
  var head = '#version 300 es' + String.fromCharCode(10) +
             'precision highp float;' + String.fromCharCode(10);
  var why = '';
  function compile(type, source) {
    var s = g.createShader(type);
    g.shaderSource(s, head + source);
    g.compileShader(s);
    if (!g.getShaderParameter(s, g.COMPILE_STATUS)) { why = why + g.getShaderInfoLog(s); }
    return s;
  }
  var vs = compile(g.VERTEX_SHADER, GetString(va, vn));
  var fs = compile(g.FRAGMENT_SHADER, GetString(fa, fn));
  var p = g.createProgram();
  g.attachShader(p, vs); g.attachShader(p, fs);
  g.linkProgram(p);
  g.deleteShader(vs); g.deleteShader(fs);
  if (g.getProgramParameter(p, g.LINK_STATUS)) { return [G.keep(p), 0]; }
  if (!why) { why = g.getProgramInfoLog(p); }
  why = why.slice(0, 1000);
  for (var i = 0; i < why.length; ++i) { u8[log + i] = why.charCodeAt(i) & 127; }
  return [0, why.length];
~
create gl-log 1024 allot
: gl-program ( vertex-a n fragment-a n -- program )   ( GLSL ES 3.00, without its first two lines )
  gl-log gl-js-program  over if drop exit then
  ." gl-program: " gl-log swap type cr  drop -1 throw ;
JSWORD: gl-use { p }
  context.gl3d.gl.useProgram(context.gl3d.get(p));
~
JSWORD: gl-delete-program { p }
  context.gl3d.gl.deleteProgram(context.gl3d.get(p));
~

( ---- Uniforms ---- )
JSWORD: gl-uniform { p a n -- loc }
  var G = context.gl3d;
  var at = G.gl.getUniformLocation(G.get(p), GetString(a, n));
  return at ? G.keep(at) : -1;
~
JSWORD: gl-vec3 { loc a }
  var G = context.gl3d;
  G.gl.uniform3fv(G.get(loc), f32.subarray(a >> 2, (a >> 2) + 3));
~
JSWORD: gl-vec4 { loc a }
  var G = context.gl3d;
  G.gl.uniform4fv(G.get(loc), f32.subarray(a >> 2, (a >> 2) + 4));
~
JSWORD: gl-matrix { loc a }
  var G = context.gl3d;
  G.gl.uniformMatrix4fv(G.get(loc), false, f32.subarray(a >> 2, (a >> 2) + 16));
~

( ---- Vertices ---- )
JSWORD: gl-bind { b }
  var G = context.gl3d;
  G.gl.bindBuffer(G.gl.ARRAY_BUFFER, G.get(b));
~
JSWORD: gl-buffer { a n -- b }
  var G = context.gl3d, g = G.gl;
  var b = g.createBuffer();
  g.bindBuffer(g.ARRAY_BUFFER, b);
  g.bufferData(g.ARRAY_BUFFER, f32.subarray(a >> 2, (a + n) >> 2), g.STATIC_DRAW);
  return G.keep(b);
~
JSWORD: gl-delete-buffer { b }
  context.gl3d.gl.deleteBuffer(context.gl3d.get(b));
~
JSWORD: gl-pointer { index size stride offset }
  var g = context.gl3d.gl;
  g.enableVertexAttribArray(index);
  g.vertexAttribPointer(index, size, g.FLOAT, false, stride, offset);
~

( ---- Drawing ---- )
JSWORD: gl-triangles { first count }
  context.gl3d.gl.drawArrays(context.gl3d.gl.TRIANGLES, first, count);
~
JSWORD: gl-lines { first count }
  context.gl3d.gl.drawArrays(context.gl3d.gl.LINES, first, count);
~
JSWORD: gl-cull { f }
  var g = context.gl3d.gl;
  if (f) { g.enable(g.CULL_FACE); } else { g.disable(g.CULL_FACE); }
~
JSWORD: gl-error { -- n }
  return context.gl3d.gl.getError();
~
JSWORD: gl-pixel@ { x y -- rgb }
  var g = context.gl3d.gl, d = new Uint8Array(4);
  g.readPixels(x, g.drawingBufferHeight - 1 - y, 1, 1, g.RGBA, g.UNSIGNED_BYTE, d);
  return (d[0] << 16) + (d[1] << 8) + d[2];
~

previous previous previous
[defined] apps 0= [if] previous [then]   \ with the layers, the line of apps above took gfx out
forth definitions
[defined] apps [if]   also apps definitions previous   [then]
: opengl ( -- ) gfx also opengl ;   \ loads the 3D words (OpenGL ES 3.0, WebGL 2) and gfx
gfx also opengl definitions
|
  ['] evaluate with-layers ;

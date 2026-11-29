# 3D: the `opengl` words

A few words to draw in 3D with the graphics card, the same on Linux
(OpenGL ES 3.0, through SDL2) and in the web page (WebGL 2). They are a
first, small set: shaders, buffers of floats, uniforms and triangles.
No textures yet.

```
lugforth examples/graphics/gl_demo.fs
```

The demo draws the letters `: LugForth ;` and a small house. Drag to
turn, space or a click for the other scene, Esc to leave. On the web it
is the page `gl_demo.html`, with the same Forth file.

Needs: on Linux, libSDL2 and a driver with OpenGL ES 3.0; in a browser,
WebGL 2. Not on Windows (no loader there), nor in the static binaries. It
will not work as it is on macOS, which has no OpenGL ES. Not tried on
Haiku or Termux.

## Window and frames

`opengl` loads the words, and `gfx` with them: `events`, `pressed?`,
`mouse-x`, `mouse-y`, `quit?`, `title`, `dt` work as in
[GFX.md](GFX.md). The drawing words of `gfx` (`box`, `line`, `text`...)
do not draw in a 3D window.

| word | stack | what it does |
|---|---|---|
| `gl-screen` | `( w h -- )` | opens the window (the canvas), depth test on |
| `gl-close` | `( -- )` | closes it |
| `gl-size` | `( -- w h )` | pixels of the drawing (follows the window) |
| `gl-clear` | `( color -- )` | clears with 4 floats at `color`, and the depth |
| `gl-flip` | `( -- )` | shows what was drawn, waits for the screen |
| `gl-version` | `( -- a n )` | the version text of the driver |

## Shaders and uniforms

| word | stack | what it does |
|---|---|---|
| `gl-program` | `( va vn fa fn -- program )` | compiles the vertex and fragment shaders, links; prints the log and throws -1 on an error |
| `gl-use` | `( program -- )` | the program of the next drawings |
| `gl-delete-program` | `( program -- )` | |
| `gl-uniform` | `( program a n -- location )` | -1 when there is no uniform of that name |
| `gl-vec3`, `gl-vec4` | `( location a -- )` | sets it from 3 or 4 floats |
| `gl-matrix` | `( location a -- )` | sets a 4x4 matrix: 16 floats, column by column |

The shaders are GLSL ES 3.00. Do not write their `#version` line nor a
default precision: `gl-program` adds them.

## Vertices and drawing

| word | stack | what it does |
|---|---|---|
| `gl-buffer` | `( a n -- buffer )` | copies `n` bytes of floats to the card, leaves it bound |
| `gl-bind` | `( buffer -- )` | the buffer that `gl-pointer` reads |
| `gl-delete-buffer` | `( buffer -- )` | |
| `gl-pointer` | `( index size stride offset -- )` | attribute `index` (`layout(location = n)`) takes `size` floats every `stride` bytes |
| `gl-triangles` | `( first count -- )` | draws `count` vertices as triangles |
| `gl-lines` | `( first count -- )` | the same, as lines |
| `gl-cull` | `( f -- )` | drops the back faces when `f` is not 0 |
| `gl-error` | `( -- n )` | 0 when all went well |
| `gl-pixel@` | `( x y -- $rrggbb )` | reads a pixel before `gl-flip` |

Call `gl-pointer` again after each `gl-bind`.

## A triangle

```
opengl

: vs r|
layout(location = 0) in vec2 place;
void main() { gl_Position = vec4(place, 0.0, 1.0); }
| ;
: fs r|
out vec4 color;
void main() { color = vec4(1.0, 0.6, 0.1, 1.0); }
| ;

create triangle  -0.8e sf, -0.8e sf,  0.8e sf, -0.8e sf,  0e sf, 0.8e sf,
create black  0e sf, 0e sf, 0e sf, 1e sf,

: demo ( -- )
  400 400 gl-screen
  vs fs gl-program gl-use
  triangle 24 gl-buffer drop
  0 2 8 0 gl-pointer
  begin events  black gl-clear  0 3 gl-triangles  gl-flip
  key-esc pressed? quit? or until
  gl-close ;
demo
```

## Floats

Colors, matrices and vertices are read from memory, as 32 bit floats
written by `sf!` and `sf,`. The C calls of Lugforth cannot pass a float
by value, so no GL function taking one is bound (`glClearColor`,
`glUniform1f`...). Matrices are made in Forth: see
`examples/graphics/gl_demo.fs`.

## Tests

```
xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null
```

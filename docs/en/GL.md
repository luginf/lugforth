# 3D: the `opengl` words

A few words to draw in 3D with the graphics card, the same on Linux
(OpenGL ES 3.0, through SDL2) and in the web page (WebGL 2). They are a
first, small set: shaders, buffers of floats, uniforms and triangles.
No textures yet.

```
lugforth examples/graphics/gl_demo.fs
```

The demo draws the letters `: LugForth ;`, a small house made by the
program, and a house read from an OBJ model. Drag to turn, space or a
click for the next scene, Esc to leave. On the web it
is the page `gl_demo.html`, with the same Forth file.

Needs: on Linux, libSDL2 and a driver with OpenGL ES 3.0; on Windows, a
driver with OpenGL ES 3.0 or OpenGL 3.3 (the SDL2 DLL is in the zip); in
a browser, WebGL 2. Not in the static binaries.
It will not work as it is on macOS, which has no OpenGL ES. Not tried on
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

## Files and OBJ models

| word | stack | what it does |
|---|---|---|
| `gl-file` | `( a n -- a' n' )` | reads a whole file into the dictionary (on the web: fetched from beside the page) |

`examples/graphics/gl_obj.fs` reads Wavefront OBJ models with their MTL
colors. It is plain Forth: no window is needed.

```
opengl
include gl_obj.fs
s" model.mtl" gl-file obj-colors
2e obj-scale sf!
s" model.obj" gl-file obj-mesh   ( -- a bytes )
gl-buffer                        ( after gl-screen: the card has them )
```

`obj-mesh` gives three corners for each triangle, each of 9 floats
(place, normal, color; `obj-corner` is its size in bytes). The places
are multiplied by `obj-scale` then moved by `obj-dx`, `obj-dy`,
`obj-dz`. It reads `v`, `vn`, `f` (any number of corners, negative
indices too), `usemtl`, `newmtl` and `Kd`; it leaves textures aside.

Many models take their colors from one picture, a palette.
`tools/obj_bake.py` makes plain `Kd` materials of it (it needs Python
and Pillow). The demo's house and tree were made that way, from "City
Kit Suburban" by [Kenney](https://www.kenney.nl) (CC0).

## A viewer of models

```
lugforth examples/graphics/gl_viewer.fs
```

A window of buttons (the [ui words](UI.md)) beside a 3D window.
`Open...` looks for an OBJ file with the selector of the system; the MTL
file it names is read from the same folder, and the model is centered
and scaled to fit. `Zoom +` and `Zoom -` (or the wheel), `Spin`, `Turn
upright` (for models with z up), `Reset view`, `Quit`; drag in the 3D
window to turn.

Needs the ui library (`make -C ports/iup`) as well as OpenGL ES. Not on
the web. Textures are not shown: a model that takes its colors from a
picture comes out plain (see `tools/obj_bake.py` above). A model larger
than about an eighth of the free memory is refused.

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

## An illusion: the carousel

`lugforth examples/graphics/gl_carousel.fs` draws a carousel with no
depth cue: it turns one way or the other, as the eye decides. Left and
Right push the spin that way (through the stop, it turns the other
way), Space reverses it, Up and Down the tilt,
`p` shows the depth.

`lugforth examples/graphics/gl_arrow.fs` is the same illusion with a 3D
arrow: a glowing outline and a speckle, nothing to say which end comes
to you. Same keys, except `p` (no depth to show).

`lugforth examples/games/qaranta/gl_qaranta.fs` is the board game
QARANTA in 3D, against the computer: drag to turn the board, click a
piece and a square (the green discs show where it may go).

`lugforth examples/games/chess/gl_chess.fs` is chess in 3D against the
computer, the pieces turned on a lathe; the keys and the mouse are those
of QARANTA.

## A cloth on a shape

`lugforth examples/graphics/gl_cloth.fs` drops a cloth of masses and
springs on a ball, a cube, a cone, a pyramid or a hopper (key `s` or the
button `shp`; the next shape at each fall), computed with the words on
arrays of floats (or one spring at a time in Forth: key `f`), the
triangles made again at each frame (page `gl_cloth.html`). It takes a
finer mesh at each fall while it keeps up, up to 100 x 100; + and -
choose it. The arrows move the shape on the floor, a drag turns the view
all around, every way. `gfx_cloth.fs` draws the same cloth with lines,
without the graphics card.

## Tests

```
xvfb-run -a out/posix/lugforth ports/posix/gl_tests.fs </dev/null
out/posix/lugforth examples/graphics/gl_obj_tests.fs </dev/null
```

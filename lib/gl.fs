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

( 3D words common to OpenGL ES 3.0, here through SDL2, and to WebGL 2,
  ports/web/gl.fs. See docs/en/11_GL.md. )
\
\   opengl                  \ load: the vocabulary opengl, over gfx
\   640 480 gl-screen
\   ... gl-program  gl-buffer  gl-pointer ...
\   begin events  background gl-clear  0 36 gl-triangles  gl-flip  quit? until
\
\ The keys and the mouse are those of gfx: events pressed? mouse-x quit?
\ No GL function here takes a float by value, which the C calls of Lugforth
\ cannot pass: floats go in memory, as 32 bit cells written by sf! and sf,
\ Read by the word opengl of lugforth (ports/posix/lib_stubs.fs) or by lib-needs gl.fs.


sdl2
forth also posix also gfx
vocabulary opengl
[defined] apps [if]   also apps definitions previous   transfer opengl previous   [then]
also opengl definitions

z" SDL_GL_SetAttribute" 2 sdl SDL_GL_SetAttribute ( n n -- n )
z" SDL_GL_CreateContext" 1 sdl SDL_GL_CreateContext ( a -- a )
z" SDL_GL_DeleteContext" 1 sdl SDL_GL_DeleteContext ( a -- void )
z" SDL_GL_SwapWindow" 1 sdl SDL_GL_SwapWindow ( a -- void )
z" SDL_GL_SetSwapInterval" 1 sdl SDL_GL_SetSwapInterval ( n -- n )
z" SDL_GL_GetProcAddress" 1 sdl SDL_GL_GetProcAddress ( z -- a )
z" SDL_GL_GetDrawableSize" 3 sdl SDL_GL_GetDrawableSize ( a a a -- void )

( ---- The GL functions: SDL finds each one at its first call ---- )
: gl-keep ( z -- z' )   ( a copy that stays )
  z>s here >r  2dup r@ swap cmove  nip  r@ over + 0 swap c!  1+ allot align  r> ;
: glfunc ( z n "name" -- )
  cells calls + @  swap gl-keep swap  create swap , , 0 ,
  does> dup 2 cells + @ 0= if
      dup @ SDL_GL_GetProcAddress dup 0= -38 and throw  over 2 cells + !
    then
    dup 2 cells + @ swap cell+ @ execute ;

z" glGetString" 1 glfunc glGetString
z" glGetError" 0 glfunc glGetError
z" glViewport" 4 glfunc glViewport
z" glEnable" 1 glfunc glEnable
z" glDisable" 1 glfunc glDisable
z" glFinish" 0 glfunc glFinish
z" glReadPixels" 7 glfunc glReadPixels
z" glClearBufferfv" 3 glfunc glClearBufferfv
z" glCreateShader" 1 glfunc glCreateShader
z" glShaderSource" 4 glfunc glShaderSource
z" glCompileShader" 1 glfunc glCompileShader
z" glGetShaderiv" 3 glfunc glGetShaderiv
z" glGetShaderInfoLog" 4 glfunc glGetShaderInfoLog
z" glDeleteShader" 1 glfunc glDeleteShader
z" glCreateProgram" 0 glfunc glCreateProgram
z" glAttachShader" 2 glfunc glAttachShader
z" glLinkProgram" 1 glfunc glLinkProgram
z" glGetProgramiv" 3 glfunc glGetProgramiv
z" glGetProgramInfoLog" 4 glfunc glGetProgramInfoLog
z" glUseProgram" 1 glfunc glUseProgram
z" glDeleteProgram" 1 glfunc glDeleteProgram
z" glGetUniformLocation" 2 glfunc glGetUniformLocation
z" glUniform3fv" 3 glfunc glUniform3fv
z" glUniform4fv" 3 glfunc glUniform4fv
z" glUniformMatrix4fv" 4 glfunc glUniformMatrix4fv
z" glGenVertexArrays" 2 glfunc glGenVertexArrays
z" glBindVertexArray" 1 glfunc glBindVertexArray
z" glGenBuffers" 2 glfunc glGenBuffers
z" glBindBuffer" 2 glfunc glBindBuffer
z" glBufferData" 4 glfunc glBufferData
z" glDeleteBuffers" 2 glfunc glDeleteBuffers
z" glVertexAttribPointer" 6 glfunc glVertexAttribPointer
z" glEnableVertexAttribArray" 1 glfunc glEnableVertexAttribArray
z" glDrawArrays" 3 glfunc glDrawArrays

( ---- The window and its context ---- )
0 value gl-context
create gl-int 4 allot   create gl-int2 4 allot
: gl-int@ ( -- n ) gl-int sl@ ;
: gl-uint ( n -- n ) $ffffffff and ;
: gl-attr ( attribute value -- ) SDL_GL_SetAttribute drop ;

: gl-close ( -- )
  gl-context if gl-context SDL_GL_DeleteContext drop  0 to gl-context then
  close-screen ;

: gl-window ( samples -- window or 0 )
  dup if 1 else 0 then 13 swap gl-attr   14 swap gl-attr   ( multisample buffers and samples )
  z" Lugforth" SDL_WINDOWPOS_CENTERED SDL_WINDOWPOS_CENTERED width height
  SDL_WINDOW_SHOWN SDL_WINDOW_RESIZABLE or 2 ( OPENGL ) or SDL_CreateWindow ;

0 value gl-desktop   ( -1: no OpenGL ES here, the desktop OpenGL 3.3 core is used )
: gl-profile ( -- )   ( what the next window and context are asked to be )
  gl-desktop if 21 1 gl-attr  17 3 gl-attr  18 3 gl-attr
  else 21 4 gl-attr  17 3 gl-attr  18 0 gl-attr then ;
: gl-try ( -- f )   ( a window and its context, or nothing )
  gl-profile  4 gl-window ?dup 0= if 0 gl-window then
  dup 0= if exit then to window-handle
  window-handle SDL_GL_CreateContext to gl-context
  gl-context if -1 else window-handle SDL_DestroyWindow drop  0 to window-handle  0 then ;
: gl-screen ( w h -- )
  gl-context if gl-close then   screen-open? if close-screen then
  to height to width
  SDL_INIT_VIDEO SDL_INIT_EVENTS or SDL_Init ?sdl
  6 24 gl-attr   ( bits of depth )
  0 to gl-desktop
  gl-try 0= if   ( Windows without ANGLE and with a driver that has no ES )
    -1 to gl-desktop
    gl-try 0= if sdl-error type cr -1 throw then
  then
  1 SDL_GL_SetSwapInterval drop
  1 gl-int glGenVertexArrays drop   gl-int@ glBindVertexArray drop
  $0B71 glEnable drop   ( the depth test )
  SDL_StartTextInput drop
  ticks to last-flip   0 to quitting ;

: gl-version ( -- a n ) $1F02 glGetString z>s ;
: gl-size ( -- w h )   ( the pixels of the drawing, which follow the window )
  window-handle gl-int gl-int2 SDL_GL_GetDrawableSize drop  gl-int@ gl-int2 sl@ ;

: gl-flip ( -- )   ( shows what was drawn )
  window-handle SDL_GL_SwapWindow drop
  ticks last-flip - 10 < if 10 delay then   ( where the screen does not make us wait )
  ticks { now }  now last-flip - to dt  now to last-flip ;

create gl-one 4 allot   1e gl-one sf!
: gl-clear ( color -- )   ( color: 4 floats, red green blue alpha; the depth is cleared too )
  { color }
  gl-size 0 0 2swap glViewport drop
  $1800 0 color glClearBufferfv drop
  $1801 0 gl-one glClearBufferfv drop ;

( ---- Files: shaders, models... ---- )
: gl-read { fid size buf }   ( fid size buf -- buf size )
  size allot  buf size fid read-file throw drop  fid close-file throw  buf size ;
: gl-file { a n }   ( a n -- a' n' )   ( the whole file, kept in the dictionary )
  a n r/o open-file if drop ." gl-file: no file " a n type cr -38 throw then
  dup file-size throw d>s  align here  gl-read ;

( ---- Shaders: GLSL ES 3.00, the two first lines are added here ---- )
create gl-head 80 allot   0 value gl-head#
: gl-head+ ( a n -- ) dup >r gl-head gl-head# + swap cmove  r> +to gl-head# ;
: gl-line+ ( a n -- ) gl-head+   10 gl-head gl-head# + c!  1 +to gl-head# ;
: gl-head! ( -- )
  0 to gl-head#
  gl-desktop if s" #version 330 core" gl-line+ else s" #version 300 es" gl-line+ then
  s" precision highp float;" gl-line+ ;
create gl-sources 2 cells allot   create gl-lengths 8 allot
create gl-log 1024 allot
: gl-compile { a n type }
  gl-head!
  type glCreateShader gl-uint { s }
  gl-head gl-sources !   a gl-sources cell+ !
  gl-head# gl-lengths l!   n gl-lengths 4 + l!
  s 2 gl-sources gl-lengths glShaderSource drop
  s glCompileShader drop
  s $8B81 gl-int glGetShaderiv drop
  gl-int@ 0= if
    s 1024 gl-int gl-log glGetShaderInfoLog drop
    ." gl-program: " gl-log gl-int@ type cr -1 throw
  then
  s ;
: gl-link { vs fs p }
  p vs glAttachShader drop   p fs glAttachShader drop
  p glLinkProgram drop
  vs glDeleteShader drop   fs glDeleteShader drop
  p $8B82 gl-int glGetProgramiv drop
  gl-int@ 0= if
    p 1024 gl-int gl-log glGetProgramInfoLog drop
    ." gl-program: " gl-log gl-int@ type cr -1 throw
  then
  p ;
: gl-program { va vn fa fn }   ( vertex-a n fragment-a n -- program )
  va vn $8B31 gl-compile  fa fn $8B30 gl-compile  glCreateProgram gl-uint  gl-link ;
: gl-use ( program -- ) glUseProgram drop ;
: gl-delete-program ( program -- ) glDeleteProgram drop ;

( ---- Uniforms ---- )
: gl-uniform ( program a n -- location )   ( -1 when the program has no uniform of that name )
  s>z glGetUniformLocation sign-extend ;
: gl-vec3 ( location a -- ) 1 swap glUniform3fv drop ;
: gl-vec4 ( location a -- ) 1 swap glUniform4fv drop ;
: gl-matrix ( location a -- ) 1 0 rot glUniformMatrix4fv drop ;   ( 16 floats, column by column )

( ---- Vertices ---- )
: gl-bind ( buffer -- ) $8892 swap glBindBuffer drop ;
: gl-buffer { a n } ( a n -- buffer )   ( n bytes of floats, copied; the buffer is left bound )
  1 gl-int glGenBuffers drop   gl-int@ gl-uint { b }
  b gl-bind
  $8892 n a $88E4 glBufferData drop
  b ;
: gl-delete-buffer ( buffer -- ) gl-int l!  1 gl-int glDeleteBuffers drop ;
: gl-pointer { index size stride offset }   ( floats of the bound buffer, offsets in bytes )
  index glEnableVertexAttribArray drop
  index size $1406 0 stride offset glVertexAttribPointer drop ;

( ---- Drawing ---- )
: gl-triangles ( first count -- ) 4 -rot glDrawArrays drop ;
: gl-lines ( first count -- ) 1 -rot glDrawArrays drop ;
: gl-cull ( f -- ) $0B44 swap if glEnable else glDisable then drop ;
: gl-error ( -- n ) glGetError gl-uint ;
create gl-pixel 4 allot
: gl-pixel@ ( x y -- $rrggbb )   ( of what is drawn and not yet shown, from the top left )
  gl-size nip 1- swap - 1 1 $1908 $1401 gl-pixel glReadPixels drop
  gl-pixel c@ 16 lshift  gl-pixel 1+ c@ 8 lshift or  gl-pixel 2 + c@ or ;

only forth   \ not previous: on Windows the order is shorter here (lib-include puts it back)
forth definitions
[defined] apps [if]   also apps definitions previous   [then]
: opengl ( -- ) gfx also opengl ;   \ loads the 3D words (OpenGL ES 3.0, WebGL 2) and gfx
gfx also opengl definitions

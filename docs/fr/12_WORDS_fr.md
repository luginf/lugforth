# Les mots de Lugforth

La référence de tous les mots, tels que les interpréteurs les énumèrent.
**Les descriptions sont en anglais.** Colonnes : **Word** le mot,
**Stack** son effet sur la pile, **What it does** ce qu'il fait, **P**
version Linux, **W** version web, **Layer** sa couche sous Linux. Les
mots graphiques, de fenêtres et OpenGL ont leurs propres chapitres,
comme les primitives, avec leur code en C et en Forth.

## Le vocabulaire `forth`

654 mots.


### Arguments

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `argc` | `( -- n )` | The number of command line arguments. | P - | lugforth |
| `argv` | `( n -- a n )` | Command line argument number n, as a string (0 is the program, 1 the script). | P - | lugforth |

### Assembler

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `asm` | `( -- )` | Vocabulary of the inline assembler for the native CPU. See `common/assembler.fs`. | P W | apps |

### Blocks

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `block` | `( n -- a )` | ANS. Get a 1024 byte block | P - | forth |
| `block-fid` | `( -- n )` | Value. The file handle of the file that holds the blocks, -1 if none. | P - | lugforth |
| `block-id` | `( -- n )` | Value. The number of the block now in the block buffer, -1 if none. | P - | lugforth |
| `buffer` | `( n -- a )` | ANS. Get a 1024 byte block without regard to old contents | P - | forth |
| `copy` | `( from to -- )` | Copies a block to another block. | P - | lugforth |
| `default-use` | `( -- )` | Deferred word run to open the default block file, `blocks.fb`. | P - | lugforth |
| `editor` | `( -- )` | Vocabulary of the block editor. | P - | forth |
| `empty-buffers` | `( -- )` | ANS. Empty all buffers | P - | forth |
| `flush` | `( -- )` | ANS. Save and empty all buffers | P - | forth |
| `list` | `( n -- )` | ANS. List a block | P - | forth |
| `load` | `( n -- )` | ANS. Evaluate a block | P - | forth |
| `save-buffers` | `( -- )` | ANS. Save all buffers | P - | forth |
| `scr` | `( -- a )` | ANS. Pointer to last listed block | P - | forth |
| `thru` | `( a b -- )` | ANS. Load blocks a thru b | P - | forth |
| `update` | `( -- )` | ANS. Mark the last block modified | P - | forth |
| `use` | `( "name" -- )` | Use "name" as the blockfile, e.g. USE /spiffs/foo | P - | lugforth |

### Boot and system

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `#!` | `( -- )` | Skips the rest of the line, so a script can start with `#! /usr/bin/env lugforth`. Immediate. | P W | lugforth |
| `aft` | `( -- )` | eForth loop word: in `n for A aft B then C next`, A runs only the first time round, B every other time, C every time. | P W | lugforth |
| `binary` | `( -- )` | Sets the number base to 2. | P W | lugforth |
| `echo` | `( -- a )` | Variable. Typed characters are echoed while it is true. | P W | lugforth |
| `extend-line` | `( -- f )` | the input goes on to the end of the next line: false at the end of the file | P W | lugforth |
| `extract` | `( n base -- n2 c )` | Pictured numeric output: splits off the last digit of n. | P W | lugforth |
| `for` | `( n -- )` | eForth counted loop: `n for ... next` runs the body n+1 times, `r@` gives the count from n down to 0. | P W | lugforth |
| `fp0` | `( -- a )` | The float stack pointer at the start. | P W | lugforth |
| `help` | `( -- )` | Same as `info`. | P W | forth |
| `hld` | `( -- a )` | Variable. The position in the pictured numeric output buffer. | P W | lugforth |
| `info` | `( -- )` | Prints the version, the revision and the date of the build, the free dictionary, the stacks and a few hints. | P W | forth |
| `K` | `( -- n )` | The index of the third enclosing `do` loop, after `i` and `j`. | P W | lugforth |
| `n.` | `( n -- )` | Prints a number without a trailing space. | P W | lugforth |
| `next` | `( -- )` | Ends a `for` loop. | P W | lugforth |
| `octal` | `( -- )` | Sets the number base to 8. | P W | lugforth |
| `parse-more` | `( ch -- a n )` | as parse, but over as many lines of a file as it takes to find ch | P W | lugforth |
| `parse-name-more` | `( -- a n )` | the next name, over as many lines of a file as it takes: empty at the end | P W | lugforth |
| `postpone,` | `( xt -- )` | Compiles a word the way `postpone` would. | P W | lugforth |
| `prompt` | `( -- )` | Deferred word that prints the input prompt. | P W | lugforth |
| `rp0` | `( -- a )` | The return stack pointer at the start. | P W | lugforth |
| `r~` | `( "string~" -- a n )` | Raw string ending with `~`, on several lines if needed: `r~ text with \| bars ~`. Like `r"` and `r\|`, it needs no escapes. | P W | lugforth |
| `s>zt` | `( a n -- z )` | a transient s>z: here stays where it was, so a file word does not move pad | P W | lugforth |
| `script-bye` | `( -- )` | Ends a script: leaves the program when it ran from a file, and does nothing at the prompt. | P W | lugforth |
| `sp0` | `( -- a )` | The data stack pointer at the start. | P W | lugforth |
| `str` | `( n -- a u )` | Converts a signed number to a string in the current base. | P W | lugforth |
| `structures` | `( -- )` | Vocabulary for building C-style structures. | P W | lugforth |
| `tib` | `( -- a )` | The address of the terminal input buffer. | P W | lugforth |
| `used` | `( -- n )` | The number of bytes of the dictionary in use. | P W | lugforth |

### Desktop

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `graphics` | `( -- )` | Lazy loaded generic graphics interface (a window and a back buffer, on X11 or the web). See `common/graphics.fs`, `lib/x11_graphics.fs`. | P - | apps |

### Dictionary Images and Startup

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `remember` | `( -- )` | Save a snapshot to the default file (./myforth or /spiffs/myforth on ESP32). | P - | lugforth |
| `reset` | `( -- )` | Delete the default filename. | P - | lugforth |
| `restore` | `( "name" -- )` | Restore a snapshot from a file. | P - | lugforth |
| `revive` | `( -- )` | Restore the default filename. | P - | lugforth |
| `save` | `( "name" -- )` | Saves a snapshot of the current dictionary to a file. | P - | lugforth |
| `startup:` | `( "name" -- )` | Save a snapshot to the default file arranging for "name" to be run on startup. | P - | lugforth |

### Dictionary entries

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `>flags` | `( xt -- n )` | The flag byte of a definition (bit 0 is set for immediate words). | P W | lugforth |
| `>flags&` | `( xt -- a )` | The address of the flag byte of a definition. | P W | lugforth |
| `>link` | `( xt -- xt2 )` | The definition that comes before this one in its vocabulary. | P W | lugforth |
| `>link&` | `( xt -- a )` | The address of the link field of a definition. | P W | lugforth |
| `>name` | `( xt -- a n )` | The name of a definition, as a string. | P W | lugforth |
| `>params` | `( xt -- n )` | The number of parameter cells a definition keeps in its header. | P W | lugforth |
| `>size` | `( xt -- n )` | The size in bytes of a definition header: name, flags, link and its parameter cells. | P W | lugforth |

### Files

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `BIN` | `( fam -- fam' )` | ANS. The same way of opening a file, for bytes and not text: `r/o bin`. | P - | forth |
| `blocks-editor` | `( n -- )` | Full screen editor of block n of the file chosen with use, as in `1 blocks-editor`; with an empty stack, the block last listed. `blocks-editor 1` works too. Compiled on first use. | P - | apps |
| `close-dir` | `( dh -- ior )` | Closes a directory opened with `open-dir`. | P - | lugforth |
| `close-file` | `( fh -- ior )` | ANS. Closes a file; ior is 0 when all went well. | P - | forth |
| `create-file` | `( a n fam -- fh ior )` | ANS. Makes the file named a n, empty, and opens it. | P - | forth |
| `delete-file` | `( a n -- ior )` | ANS. Deletes the file named a n. | P - | forth |
| `file-exists?` | `( a n -- f )` | True if the named file can be opened. | P - | lugforth |
| `file-position` | `( fh -- ud ior )` | ANS. Where the next read or write will be, in characters from the start (a double). | P - | forth |
| `file-size` | `( fh -- ud ior )` | ANS. The size of an open file (a double). | P - | forth |
| `included?` | `( a n -- f )` | True if the file was already included. | P - | lugforth |
| `needs` | `( "name" -- )` | Includes a file unless it was already included. | P - | forth |
| `NON-BLOCK` | `( fh -- ior )` | Puts an open file or socket in non-blocking mode. | P - | lugforth |
| `open-dir` | `( a n -- dh ior )` | Opens a directory by name. | P - | lugforth |
| `open-file` | `( a n fam -- fh ior )` | ANS. Opens the file named a n; fam is `r/o`, `w/o` or `r/w`. ior is 0 when all went well. | P - | forth |
| `R/O` | `( -- fam )` | ANS. To open a file for reading only. | P - | forth |
| `R/W` | `( -- fam )` | ANS. To open a file for reading and writing. | P - | forth |
| `read-dir` | `( dh -- a n )` | The name of the next entry of an open directory, or 0 at the end. | P - | lugforth |
| `read-file` | `( a n fh -- n2 ior )` | ANS. Reads up to n characters to a; n2 is how many came, 0 at the end of the file. | P - | forth |
| `reposition-file` | `( ud fh -- ior )` | ANS. The next read or write will be at the place ud. | P - | forth |
| `require` | `( "name" -- )` |  | P - | forth |
| `streams` | `( -- )` | Vocabulary of byte streams (ring buffers). | P - | lugforth |
| `visual` | `( -- )` | Lazy loaded visual (full screen) editor. | P - | apps |
| `W/O` | `( -- fam )` | ANS. To open a file for writing only. | P - | forth |
| `write-file` | `( a n fh -- ior )` | ANS. Writes the n characters at a. | P - | forth |

### Floating-Point

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `#fs` | `( r -- )` | Pictured numeric output for a float: adds its digits (and a minus sign) to the number being built. Used by `f.`. | P W | lugforth |
| `1/F` | `( r -- r2 )` | The inverse of a float, 1/r. | P W | lugforth |
| `afliteral` | `( r -- )` | Compiles a float as a literal. Immediate. | P W | lugforth |
| `F*` | `( F: r1 r2 -- r3 )` | ANS. Multiplies two floats. | P W | forth |
| `F+` | `( F: r1 r2 -- r3 )` | ANS. Adds two floats. | P W | forth |
| `f,` | `( r -- )` |  | P W | lugforth |
| `F-` | `( F: r1 r2 -- r3 )` | ANS. Subtracts: r1 - r2. | P W | forth |
| `f.s` | `( -- )` | Print float stack. | P W | lugforth |
| `F/` | `( F: r1 r2 -- r3 )` | ANS. Divides: r1 / r2. | P W | forth |
| `F0<` | `( F: r -- ) ( -- f )` | ANS. True when r is below zero. | P W | forth |
| `F0=` | `( F: r -- ) ( -- f )` | ANS. True when r is zero. | P W | forth |
| `F<` | `( F: r1 r2 -- ) ( -- f )` | ANS. True when r1 is smaller than r2. | P W | forth |
| `F<=` | `( r1 r2 -- f )` | True if r1 is less than or equal to r2. | P W | lugforth |
| `F<>` | `( r1 r2 -- f )` | True if r1 and r2 are different. | P W | lugforth |
| `F=` | `( r1 r2 -- f )` | True if r1 and r2 are equal. | P W | lugforth |
| `F>` | `( r1 r2 -- f )` | True if r1 is greater than r2. | P W | lugforth |
| `F>=` | `( r1 r2 -- f )` | True if r1 is greater than or equal to r2. | P W | lugforth |
| `F>S` | `( F: r -- ) ( -- n )` | ANS. The float as an integer; what is after the point is dropped. | P W | forth |
| `fconstant` | `( F: r "name" -- )` | ANS. Makes a constant that holds a float: `3.14e fconstant about-pi`. | P W | forth |
| `FDROP` | `( F: r -- )` | ANS. Drops the top float. | P W | forth |
| `FDUP` | `( F: r -- r r )` | ANS. Copies the top float. | P W | forth |
| `fliteral` | `( r -- )` | ANS. IMMEDIATE | P W | forth |
| `FNIP` | `( ra rb -- rb )` | Drops the float below the top of the float stack. | P W | lugforth |
| `FOVER` | `( F: r1 r2 -- r1 r2 r1 )` | ANS. Copies the second float to the top. | P W | forth |
| `FP!` | `( a -- )` | Sets the float stack pointer. | P W | lugforth |
| `FP@` | `( -- a )` | The float stack pointer. | P W | lugforth |
| `FSQRT` | `( F: r1 -- r2 )` | ANS. The square root. | P W | forth |
| `FSWAP` | `( F: r1 r2 -- r2 r1 )` | ANS. Swaps the two top floats. | P W | forth |
| `fvariable` | `( "name" -- )` | ANS. Makes a variable that holds a float, read with `f@` and written with `f!`. | P W | forth |
| `PI` | `( -- r )` | The constant pi. | P W | lugforth |
| `S>F` | `( n -- ) ( F: -- r )` | ANS. The integer as a float. | P W | forth |
| `SF!` | `( r a -- )` | ANS. Single precision store | P W | forth |
| `sf,` | `( r -- )` | Compiles a float into the dictionary. | P W | lugforth |
| `SF@` | `( a -- r )` | ANS. Single precision load | P W | forth |
| `SFLOAT` | `( -- 4 )` | Constant, the size in bytes of a float (single precision). | P W | lugforth |
| `SFLOAT+` | `( a -- a2 )` | ANS. The next address in an array of 4 byte floats. | P W | forth |
| `SFLOATS` | `( n -- n2 )` | ANS. The size of n floats of 4 bytes. | P W | forth |
| `V*` | `( a b c n -- )` |  | P W | lugforth |
| `V+` | `( a b c n -- )` |  | P W | lugforth |
| `V-` | `( a b c n -- )` |  | P W | lugforth |
| `V/` | `( a b c n -- )` |  | P W | lugforth |
| `VAXPY` | `( a b c n F: r -- )` |  | P W | lugforth |
| `VCLAMP` | `( a c n F: lo hi -- )` |  | P W | lugforth |
| `VDOT` | `( a b n -- F: r )` |  | P W | lugforth |
| `VFILL` | `( a n F: r -- )` |  | P W | lugforth |
| `VGATHER` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSCALE` | `( a c n F: m k -- )` |  | P W | lugforth |
| `VSCATTER+` | `( src idx dst n -- )` |  | P W | lugforth |
| `VSQRT` | `( a c n -- )` |  | P W | lugforth |

### Interpret Time Conditions

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `[ELSE]` | `( -- )` | ANS. Interpret time ELSE. | P W | forth |
| `[IF]` | `( f -- )` | ANS. Conditionally interpret the text the follows. | P W | forth |
| `[THEN]` | `( -- )` | ANS. Interpret time THEN. | P W | forth |
| `banner-off` | `( -- )` | A script run from the command line calls it: no banner (version, logo, hint) is printed after it, the prompt only. | P W | lugforth |
| `DEFINED?` | `( "name" -- xt\|0 )` | Check if a word exists (works at compile time too). | P W | lugforth |

### Linux Opcodes

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `DLSYM` | `( module name-z -- fn )` | C `dlsym`: the address of a symbol in a shared library, or of the main program's symbols when module is 0. | P - | lugforth |

### Locals

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `+to` | `( n "name" -- )` | Adds n to a `value` or a local: `1 +to count`. | P W | lugforth |
| `{` | `( "names" -- )` | Declares locals: `{ a b -- c }`. The values are taken from the stack; what follows `--` is only a comment. | P W | lugforth |

### Null Terminated Strings

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `s>z` | `( a n -- z )` | Conver a counted string string to null terminated (copies string to heap) | P W | lugforth |
| `z"` | `( "string" -- z )` | Creates a null terminated string on the heap | P W | lugforth |
| `z>s` | `( z -- a n )` | Convert a null terminated string to a counted string | P W | lugforth |

### Primitives

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `(FIND)` |  |  | P W | lugforth |
| `-rot` | `( a b c -- c a b )` | The reverse of `rot`. | P W | lugforth |
| `3dup` | `( a b c -- a b c a b c )` | Duplicates the top three cells. | P W | lugforth |
| `4*` | `( n -- n*4 )` | Multiplies by 4. | P W | lugforth |
| `4/` | `( n -- n/4 )` | Divides by 4 with an arithmetic shift. | P W | lugforth |
| `<=` | `( a b -- f )` | True if a is less than or equal to b. | P W | lugforth |
| `>=` | `( a b -- f )` | True if a is greater than or equal to b. | P W | lugforth |
| `ARSHIFT` | `( n u -- n2 )` | Shifts n right by u bits, keeping the sign. | P W | lugforth |
| `CELL` | `( -- n )` | The size of a cell in bytes. | P W | lugforth |
| `cell/` | `( n -- n2 )` | Divides a size in bytes by the size of a cell. | P W | lugforth |
| `context` | `( -- a )` | The address of the top of the search order. | P W | lugforth |
| `current` | `( -- a )` | The address of the variable that says which vocabulary `definitions` go to. | P W | lugforth |
| `L!` | `( n a -- )` | Stores the low 32 bits of n at address a. | P W | lugforth |
| `latestxt` | `( -- xt )` | The execution token of the word defined last. | P W | lugforth |
| `nl` | `( -- n )` | The newline character, 10. | P W | lugforth |
| `rdrop` | `( r: n -- )` |  | P W | lugforth |
| `RP!` | `( a -- )` | Sets the return stack pointer. | P W | lugforth |
| `RP@` | `( -- a )` | The return stack pointer. | P W | lugforth |
| `SL@` | `( a -- n )` | Fetches a signed 32 bit number. | P W | lugforth |
| `SP!` | `( a -- )` | Sets the data stack pointer. | P W | lugforth |
| `SP@` | `( -- a )` | The data stack pointer. | P W | lugforth |
| `SW@` | `( a -- n )` | Fetches a signed 16 bit number. | P W | lugforth |
| `U/MOD` | `( u u2 -- rem quot )` | Unsigned division with the remainder. | P W | lugforth |
| `UL@` | `( a -- u )` | Fetches an unsigned 32 bit number. | P W | lugforth |
| `UW@` | `( a -- u )` | Fetches an unsigned 16 bit number. | P W | lugforth |
| `W!` | `( n a -- )` | Stores the low 16 bits of n at address a. | P W | lugforth |

### Raw Strings

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `r"` | `( "string" -- a n )` | Creates a temporary counted string | P W | lugforth |
| `r\|` | `( string\| -- a n )` | Creates a temporary counted string ending with \| | P W | lugforth |

### Shell Utilities

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `cat` | `( "path" -- )` | Print contents of "path" file. | P - | shell |
| `cd` | `( "path" -- )` | Change director to "path". | P - | shell |
| `cp` | `( "src" "dst" -- )` | Copy "src" file to "dst". | P - | shell |
| `ls` | `( "path" -- )` | List files or directories in "path". | P - | shell |
| `mkdir` | `( "path" -- )` | Create directory "path". | P - | shell |
| `mv` | `( "src" "dst" -- )` | Rename "src" file to "dst". | P - | shell |
| `pwd` | `( -- )` | Print current directory. | P - | shell |
| `rm` | `( "path" -- )` | Remove "path" file. | P - | shell |
| `rmdir` | `( "path" -- )` | Remove directory "path". | P - | shell |
| `touch` | `( "path" -- )` | Create "path" file if it doesn't exist. | P - | shell |

### System

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `ms` | `( n -- )` | ANS. Pause for some number of milliseconds. | P W | forth |
| `ms-ticks` | `( -- n )` | Time since start in milliseconds. | P W | lugforth |
| `terminate` | `( n -- )` | Call system exit. | P W | lugforth |

### Tasks

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `pause` | `( -- )` | Yield to other tasks. | P W | lugforth |
| `pause?` | `( -- f )` | True if another task is waiting to run. | P W | lugforth |
| `start-task` | `( task -- )` | Activate a task. | P W | lugforth |
| `task` | `( xt dsz rsz "name" -- )` | Create a new task with dsz size data stack and rsz size return stack running xt. | P W | lugforth |
| `tasks` | `( -- )` | Vocabulary of the cooperative tasks. | P W | lugforth |

### Terminal colors

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `ansi` | `( -- )` | Vocabulary of terminal escape sequences: colors, cursor, screen. | P W | lugforth |
| `bg` | `( n -- )` | Sets the terminal background color, 0 to 255 (ANSI escape sequence). | P W | lugforth |
| `fg` | `( n -- )` | Sets the terminal text color, 0 to 255 (ANSI escape sequence). | P W | lugforth |
| `normal` | `( -- )` | Resets the terminal colors and attributes. | P W | lugforth |
| `set-title` | `( a n -- )` | Sets the title of the terminal window. | P W | lugforth |

### Utilities

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `assert` | `( f -- )` | Testing framework: throws if the flag is false. See `common/testing.fs`. | P W | lugforth |
| `dump` | `( a n -- )` | ANS. Dump a memory region | P W | forth |
| `dump-file` | `( data data# fn fn# -- )` | Write contents of a file throws on error. | P - | shell |
| `remaining` | `( -- n )` | Bytes remaining in Forth heap. | P W | lugforth |
| `see` | `( "name" -- )` | ANS. Attempt to decompile a word | P W | forth |
| `startswith?` | `( a n a2 n2 -- f )` | True if the first string starts with the second. | P W | lugforth |
| `str=` | `( a n a2 n2 -- f )` | True if two strings are equal. | P W | lugforth |

### Vocabularies

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `also` | `( -- )` | ANS. Duplicate the vocabulary at the top of the vocabulary stack | P W | forth |
| `definitions` | `( -- )` | ANS. Make the context vocabulary the current vocabulary | P W | forth |
| `FORTH` | `( -- )` | ANS. Make the FORTH vocabulary the context vocabulary | P W | forth |
| `internals` | `( -- )` | Vocabulary of the inner workings of the system. | P W | lugforth |
| `only` | `( -- )` | ANS. Reset context stack to one item, the FORTH dictionary Non-standard, as there's no distinct ONLY vocabulary | P W | forth |
| `order` | `( -- )` | ANS. Print the vocabulary search order | P W | forth |
| `previous` | `( -- )` | ANS. Drop the vocabulary at the top of the vocabulary stack | P W | forth |
| `recognizers` | `( -- )` | Vocabulary of the recognizers, which decide what to do with a word that is not found. | P W | lugforth |
| `sealed` | `( -- )` | Alter the last vocabulary defined so it doesn't chain | P W | lugforth |
| `transfer` | `( "name" )` | Move a word from its current dictionary to the current vocabulary Useful for "hiding" built-in words | P W | lugforth |
| `transfer{` | `( -- )` | Starts a list of names to copy into the current vocabulary, ended by `}transfer`: `transfer{ dup drop }transfer`. | P W | lugforth |
| `vlist` | `( -- )` | List the words in the context vocabulary (not chains) | P W | lugforth |
| `vocabulary` | `( "name" )` | Create a vocabulary with the current vocabulary as parent | P W | lugforth |
| `with-layers` | `( i*x xt -- j*x )` | Runs xt with every layer on, then off again if they were off and xt did not say `layers-all` or `layers-base`: what `include` and the loaders do. `execute` where there are no layers. | P W | lugforth |
| `words` | `( -- )` | ANS. List the words in the context vocabulary (including chains) | P W | forth |
| `}transfer` | `( -- )` | Ends a `transfer{` list. | P W | lugforth |

### µEforth Internals

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `CREATE` | `( "name" -- )` | ANS. Makes a word that gives the address of the memory that follows it: `create table 1 , 2 , 3 ,`. See `does>`. | P W | forth |
| `find` | `( a -- a 0 / xt 1 / xt -1 )` | ANS. Looks for the word whose counted name is at a: 1 for an immediate word, -1 for another, 0 when there is none. | P W | forth |
| `PARSE` | `( c "text" -- a n )` | ANS. The text of the input up to the character c. | P W | forth |

### Standard words

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `!` | `( x a -- )` | ANS. Stores x in the cell at a: `5 count !`. | P W | forth |
| `#` | `( ud1 -- ud2 )` | ANS. Between `<#` and `#>`: adds the next digit, from the right. | P W | forth |
| `#>` | `( ud -- a n )` | ANS. Ends the writing of a number that `<#` began, and gives its text. | P W | forth |
| `#s` | `( ud -- 0 0 )` | ANS. Between `<#` and `#>`: adds all the digits left, at least one. | P W | forth |
| `#tib` | `( -- a )` | ANS. Variable: the number of characters in the input line (old name, see `source`). | P W | lugforth |
| `'` | `( "name" -- xt )` | ANS. The execution token of a word, which `execute` runs. Inside a definition, use `[']`. | P W | forth |
| `(` | `( "text)" -- )` | ANS. A comment, up to the closing parenthesis. | P W | forth |
| `(local)` | `( a n -- )` | ANS. Makes one local variable; `{:` is the way to write it. | P W | forth |
| `*` | `( n1 n2 -- n3 )` | ANS. Multiplies. | P W | forth |
| `*/` | `( n1 n2 n3 -- n4 )` | ANS. n1 * n2 / n3, with a product twice as wide so that it does not overflow: `200 15 100 */` is 30. | P W | forth |
| `*/MOD` | `( n1 n2 n3 -- rem quot )` | ANS. As `*/`, with the remainder too. | P W | forth |
| `+` | `( n1 n2 -- n3 )` | ANS. Adds. | P W | forth |
| `+!` | `( n a -- )` | ANS. Adds n to the cell at a: `1 count +!`. | P W | forth |
| `+loop` | `( n -- )` | ANS. Ends `do` with a step of n: `10 0 do i . 2 +loop` shows 0 2 4 6 8. | P W | forth |
| `,` | `( x -- )` | ANS. Adds a cell that holds x at the end of the dictionary. | P W | forth |
| `-` | `( n1 n2 -- n3 )` | ANS. Subtracts: n1 - n2. | P W | forth |
| `-trailing` | `( a n -- a n2 )` | ANS. The same text without the spaces at its end. | P W | forth |
| `.` | `( n -- )` | ANS. Shows a number and a space. | P W | forth |
| `."` | `( "text" -- )` | ANS. Inside a definition: shows the text, up to the closing quote, when the word runs. | P W | forth |
| `.(` | `( "text)" -- )` | ANS. Shows the text at once, even while compiling. | P W | forth |
| `.r` | `( n width -- )` | ANS. Shows a number at the right of a field of that width. | P W | forth |
| `.s` | `( -- )` | ANS. Shows the whole stack without changing it, the top at the right. | P W | forth |
| `/` | `( n1 n2 -- n3 )` | ANS. Divides, rounded down: `-7 2 /` is -4. | P W | forth |
| `/mod` | `( n1 n2 -- rem quot )` | ANS. The remainder and the quotient. | P W | forth |
| `/string` | `( a n k -- a2 n2 )` | ANS. The text without its first k characters. | P W | forth |
| `0<` | `( n -- f )` | ANS. True when n is below zero. | P W | forth |
| `0<>` | `( n -- f )` | ANS. True when n is not zero. | P W | forth |
| `0=` | `( n -- f )` | ANS. True when n is zero; turns a flag over. | P W | forth |
| `0>` | `( n -- f )` | ANS. True when n is above zero. | P W | forth |
| `1+` | `( n -- n+1 )` | ANS. Adds one. | P W | forth |
| `1-` | `( n -- n-1 )` | ANS. Takes one away. | P W | forth |
| `2!` | `( x1 x2 a -- )` | ANS. Stores two cells, x2 first. | P W | forth |
| `2*` | `( n -- n2 )` | ANS. Twice n (a shift to the left). | P W | forth |
| `2/` | `( n -- n2 )` | ANS. Half of n, rounded down (a shift to the right that keeps the sign). | P W | forth |
| `2>r` | `( x1 x2 -- ) ( R: -- x1 x2 )` | ANS. Moves two cells to the return stack. | P W | forth |
| `2@` | `( a -- x1 x2 )` | ANS. Reads two cells; x2 is the one at a. | P W | forth |
| `2constant` | `( x1 x2 "name" -- )` | ANS. Makes a constant of two cells. | P W | forth |
| `2drop` | `( x1 x2 -- )` | ANS. Drops two cells. | P W | forth |
| `2dup` | `( x1 x2 -- x1 x2 x1 x2 )` | ANS. Copies the two top cells. | P W | forth |
| `2literal` | `( x1 x2 -- )` | ANS. Inside a definition: compiles the two cells as numbers. | P W | forth |
| `2over` | `( x1 x2 x3 x4 -- x1 x2 x3 x4 x1 x2 )` | ANS. Copies the second pair to the top. | P W | forth |
| `2r>` | `( -- x1 x2 ) ( R: x1 x2 -- )` | ANS. Takes two cells back from the return stack. | P W | forth |
| `2r@` | `( -- x1 x2 ) ( R: x1 x2 -- x1 x2 )` | ANS. Copies two cells of the return stack. | P W | forth |
| `2rot` | `( x1 x2 x3 x4 x5 x6 -- x3 x4 x5 x6 x1 x2 )` | ANS. Brings the third pair to the top. | P W | forth |
| `2swap` | `( x1 x2 x3 x4 -- x3 x4 x1 x2 )` | ANS. Swaps the two top pairs. | P W | forth |
| `2value` | `( x1 x2 "name" -- )` | ANS. A value of two cells, changed with `to`. | P W | forth |
| `2variable` | `( "name" -- )` | ANS. A variable of two cells, for `2@` and `2!`. | P W | forth |
| `:` | `( "name" -- )` | ANS. Starts the definition of a word: `: square dup * ;`. | P W | forth |
| `:noname` | `( -- xt )` | ANS. Starts a word with no name; its execution token is left on the stack. | P W | forth |
| `;` | `( -- )` | ANS. Ends a definition. | P W | forth |
| `<` | `( n1 n2 -- f )` | ANS. True when n1 is smaller than n2. | P W | forth |
| `<#` | `( -- )` | ANS. Begins the writing of a number, digit by digit from the right, ended by `#>`: `0 <# # # #>`. | P W | forth |
| `<>` | `( x1 x2 -- f )` | ANS. True when the two are different. | P W | forth |
| `=` | `( x1 x2 -- f )` | ANS. True when the two are the same. | P W | forth |
| `>` | `( n1 n2 -- f )` | ANS. True when n1 is larger than n2. | P W | forth |
| `>BODY` | `( xt -- a )` | ANS. The address of the data of a word made by `create`. | P W | forth |
| `>in` | `( -- a )` | ANS. Variable: how far the input line has been read. | P W | forth |
| `>number` | `( ud1 a n -- ud2 a2 n2 )` | ANS. Reads digits in the current `base` and adds them to ud1; stops at the first character that is not one. | P W | forth |
| `>R` | `( x -- ) ( R: -- x )` | ANS. Moves the top cell to the return stack. Take it back with `r>` before the word ends. | P W | forth |
| `?` | `( a -- )` | ANS. Shows the cell at a. | P W | forth |
| `?do` | `( limit start -- )` | ANS. As `do`, but the loop does not run at all when limit and start are equal. | P W | forth |
| `?dup` | `( x -- 0 / x x )` | ANS. Copies the top cell only when it is not zero; handy before `if`. | P W | forth |
| `@` | `( a -- x )` | ANS. Reads the cell at a. | P W | forth |
| `[` | `( -- )` | ANS. Inside a definition: what follows runs at once, up to `]`. | P W | forth |
| `[']` | `( "name" -- )` | ANS. Inside a definition: the execution token of the word, as a number. | P W | forth |
| `[char]` | `( "c" -- )` | ANS. Inside a definition: the code of the next character, as a number. | P W | forth |
| `[compile]` | `( "name" -- )` | ANS. Compiles an immediate word instead of running it (old, see `postpone`). | P W | forth |
| `\` | `( "line" -- )` | ANS. A comment, up to the end of the line. | P W | forth |
| `]` | `( -- )` | ANS. Goes back to compiling after `[`. | P W | forth |
| `abort` | `( -- )` | ANS. Empties the stacks and goes back to the prompt. | P W | forth |
| `abort"` | `( f "text" -- )` | ANS. Inside a definition: when f is true, shows the text and aborts. | P W | forth |
| `abs` | `( n -- u )` | ANS. The value without its sign. | P W | forth |
| `accept` | `( a n -- n2 )` | ANS. Reads a line from the keyboard, n characters at most, to a; n2 is how many came. | P W | forth |
| `action-of` | `( "name" -- xt )` | ANS. The word that a `defer` word runs now. | P W | forth |
| `again` | `( -- )` | ANS. Ends a `begin` loop that never stops by itself. | P W | forth |
| `ahead` | `( -- )` | ANS. A jump forward to `then`, always taken; for those who build control words. | P W | forth |
| `align` | `( -- )` | ANS. Moves the end of the dictionary to an address where a cell can be. | P W | forth |
| `aligned` | `( a -- a2 )` | ANS. The first address from a where a cell can be. | P W | forth |
| `allocate` | `( n -- a ior )` | ANS. Asks the system for n bytes of memory; ior is 0 when they are given. See `free`. | P - | forth |
| `allot` | `( n -- )` | ANS. Keeps n bytes at the end of the dictionary: `create buf 100 allot`. | P W | forth |
| `AND` | `( x1 x2 -- x3 )` | ANS. The bits set in both; also "and" between two flags. | P W | forth |
| `at-xy` | `( x y -- )` | ANS. Moves the cursor of the terminal to column x, line y. | P W | forth |
| `base` | `( -- a )` | ANS. Variable: the base in which numbers are read and shown (10 by default). | P W | forth |
| `begin` | `( -- )` | ANS. Starts a loop ended by `until`, `again`, or `while` and `repeat`. | P W | forth |
| `bl` | `( -- c )` | ANS. The code of the space, 32. | P W | forth |
| `blank` | `( a n -- )` | ANS. Fills n characters with spaces. | P W | forth |
| `blk` | `( -- a )` | ANS. Variable: the block being read, 0 when it is not a block. | P W | forth |
| `buffer:` | `( n "name" -- )` | ANS. Makes a word that gives the address of n bytes kept for it. | P W | forth |
| `bye` | `( -- )` | ANS. Leaves Lugforth. | P W | forth |
| `C!` | `( c a -- )` | ANS. Stores one byte at a. | P W | forth |
| `c"` | `( "text" -- a )` | ANS. Inside a definition: the text as a counted string (its length in the first byte). | P W | forth |
| `c,` | `( c -- )` | ANS. Adds one byte at the end of the dictionary. | P W | forth |
| `C@` | `( a -- c )` | ANS. Reads one byte at a. | P W | forth |
| `CASE` | `( -- )` | ANS. Starts a choice on a value: `case 1 of ... endof 2 of ... endof ... endcase`. | P W | forth |
| `catch` | `( i*x xt -- j*x 0 / i*x n )` | ANS. Runs xt. Gives 0 when it ended well, else the number given to `throw`, the stacks back at their depth. | P W | forth |
| `cell+` | `( a -- a2 )` | ANS. The address of the next cell. | P W | forth |
| `cells` | `( n -- n2 )` | ANS. The size of n cells in bytes (8 each on a 64-bit machine). | P W | forth |
| `char` | `( "c" -- c )` | ANS. The code of the next character. Inside a definition, use `[char]`. | P W | forth |
| `char+` | `( a -- a2 )` | ANS. The address of the next character. | P W | forth |
| `chars` | `( n -- n2 )` | ANS. The size of n characters: n. | P W | forth |
| `cmove` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, the lowest first. | P W | forth |
| `cmove>` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, the highest first: for a move upward that overlaps. | P W | forth |
| `compare` | `( a1 n1 a2 n2 -- n )` | ANS. Compares two texts: 0 when they are the same, -1 when the first comes before, 1 after. | P W | forth |
| `compile,` | `( xt -- )` | ANS. Adds the word to the definition being compiled. | P W | forth |
| `CONSTANT` | `( x "name" -- )` | ANS. Makes a word that gives x: `7 constant days`. | P W | forth |
| `count` | `( a -- a+1 n )` | ANS. The text of a counted string (its length is in the first byte). | P W | forth |
| `cr` | `( -- )` | ANS. Goes to the next line. | P W | forth |
| `d+` | `( d1 d2 -- d3 )` | ANS. Adds two doubles (numbers of two cells). | P W | forth |
| `d-` | `( d1 d2 -- d3 )` | ANS. Subtracts two doubles. | P W | forth |
| `d.` | `( d -- )` | ANS. Shows a double and a space. | P W | forth |
| `d.r` | `( d width -- )` | ANS. Shows a double at the right of a field of that width. | P W | forth |
| `d0<` | `( d -- f )` | ANS. True when the double is below zero. | P W | forth |
| `d0=` | `( d -- f )` | ANS. True when the double is zero. | P W | forth |
| `d2*` | `( d -- d2 )` | ANS. Twice a double. | P W | forth |
| `d2/` | `( d -- d2 )` | ANS. Half of a double. | P W | forth |
| `d<` | `( d1 d2 -- f )` | ANS. True when the double d1 is smaller than d2. | P W | forth |
| `d=` | `( d1 d2 -- f )` | ANS. True when the two doubles are the same. | P W | forth |
| `d>f` | `( d -- ) ( F: -- r )` | ANS. The double as a float. | P W | forth |
| `d>s` | `( d -- n )` | ANS. The double as one cell. | P W | forth |
| `dabs` | `( d -- ud )` | ANS. The double without its sign. | P W | forth |
| `decimal` | `( -- )` | ANS. Numbers are read and shown in base 10. | P W | forth |
| `defer` | `( "name" -- )` | ANS. Makes a word whose action is given later with `is`: a name to call before its definition, or to change. | P W | forth |
| `defer!` | `( xt1 xt2 -- )` | ANS. Gives the action xt1 to the deferred word xt2. | P W | forth |
| `defer@` | `( xt1 -- xt2 )` | ANS. The action of the deferred word xt1. | P W | forth |
| `depth` | `( -- n )` | ANS. How many cells were on the stack. | P W | forth |
| `df!` | `( a -- ) ( F: r -- )` | ANS. Stores a float in 8 bytes (double precision). | P W | forth |
| `df@` | `( a -- ) ( F: -- r )` | ANS. Reads a float of 8 bytes (double precision). | P W | forth |
| `dfalign` | `( -- )` | ANS. Moves the end of the dictionary to an address where an 8 byte float can be. | P W | forth |
| `dfaligned` | `( a -- a2 )` | ANS. The first address from a where an 8 byte float can be. | P W | forth |
| `dfloat+` | `( a -- a2 )` | ANS. The next address in an array of 8 byte floats. | P W | forth |
| `dfloats` | `( n -- n2 )` | ANS. The size of n floats of 8 bytes. | P W | forth |
| `dmax` | `( d1 d2 -- d3 )` | ANS. The larger of two doubles. | P W | forth |
| `dmin` | `( d1 d2 -- d3 )` | ANS. The smaller of two doubles. | P W | forth |
| `dnegate` | `( d -- -d )` | ANS. The double with the other sign. | P W | forth |
| `do` | `( limit start -- )` | ANS. Starts a loop that counts from start up to limit, not included; `i` is the count: `5 0 do i . loop` shows 0 1 2 3 4. Runs at least once, see `?do`. | P W | forth |
| `does>` | `( -- )` | ANS. In a word that uses `create`: what follows is what the words it makes will do, with the address of their data on the stack. | P W | forth |
| `DROP` | `( x -- )` | ANS. Drops the top cell. | P W | forth |
| `du<` | `( ud1 ud2 -- f )` | ANS. As `d<`, for doubles without a sign. | P W | forth |
| `DUP` | `( x -- x x )` | ANS. Copies the top cell: `: square dup * ;`. | P W | forth |
| `else` | `( -- )` | ANS. The other branch of `if`. | P W | forth |
| `emit` | `( c -- )` | ANS. Shows the character of code c. | P W | forth |
| `ENDCASE` | `( x -- )` | ANS. Ends `case`; drops the value when no `of` matched. | P W | forth |
| `ENDOF` | `( -- )` | ANS. Ends the branch of an `of`; goes on after `endcase`. | P W | forth |
| `environment?` | `( a n -- i*x -1 / 0 )` | ANS. Asks what this Forth can do, by the name of a feature or a limit of the standard. | P W | forth |
| `erase` | `( a n -- )` | ANS. Fills n bytes with zeros. | P W | forth |
| `evaluate` | `( i*x a n -- j*x )` | ANS. Runs a text as if it were typed. | P W | forth |
| `EXECUTE` | `( i*x xt -- j*x )` | ANS. Runs the word of this execution token (see `'`). | P W | forth |
| `exit` | `( -- )` | ANS. Leaves the word at once. Inside `do`, put `unloop` before. | P W | forth |
| `F!` | `( a -- ) ( F: r -- )` | ANS. Stores a float. | P W | forth |
| `F**` | `( F: r1 r2 -- r3 )` | ANS. r1 to the power r2. | P W | forth |
| `f.` | `( F: r -- )` | ANS. Shows a float, with the number of digits of `precision`. | P W | forth |
| `f>d` | `( F: r -- ) ( -- d )` | ANS. The float as a double integer. | P W | forth |
| `F@` | `( a -- ) ( F: -- r )` | ANS. Reads a float. | P W | forth |
| `FABS` | `( F: r1 -- r2 )` | ANS. The float without its sign. | P W | forth |
| `facos` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose cosine is r1. | P W | forth |
| `facosh` | `( F: r1 -- r2 )` | ANS. The inverse of `fcosh`. | P W | forth |
| `falign` | `( -- )` | ANS. Moves the end of the dictionary to an address where a float can be. | P W | forth |
| `faligned` | `( a -- a2 )` | ANS. The first address from a where a float can be. | P W | forth |
| `falog` | `( F: r1 -- r2 )` | ANS. 10 to the power r1. | P W | forth |
| `false` | `( -- 0 )` | ANS. The false flag, 0. | P W | forth |
| `fasin` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose sine is r1. | P W | forth |
| `fasinh` | `( F: r1 -- r2 )` | ANS. The inverse of `fsinh`. | P W | forth |
| `fatan` | `( F: r1 -- r2 )` | ANS. The angle, in radians, whose tangent is r1. | P W | forth |
| `FATAN2` | `( F: y x -- r )` | ANS. The angle of the point x y seen from the origin, in radians. | P W | forth |
| `fatanh` | `( F: r1 -- r2 )` | ANS. The inverse of `ftanh`. | P W | forth |
| `FCOS` | `( F: r1 -- r2 )` | ANS. The cosine of an angle in radians. | P W | forth |
| `fcosh` | `( F: r1 -- r2 )` | ANS. The hyperbolic cosine. | P W | forth |
| `fdepth` | `( -- n )` | ANS. How many floats are on the float stack. | P W | forth |
| `fe.` | `( F: r -- )` | ANS. Shows a float with an exponent that is a multiple of 3. | P W | forth |
| `FEXP` | `( F: r1 -- r2 )` | ANS. e to the power r1. | P W | forth |
| `fexpm1` | `( F: r1 -- r2 )` | ANS. e to the power r1, less 1. | P W | forth |
| `ffield:` | `( n "name" -- n2 )` | ANS. Adds a field for a float to a structure. | P W | forth |
| `file-status` | `( a n -- x ior )` | ANS. ior is 0 when the file named a n is there. | P - | forth |
| `fill` | `( a n c -- )` | ANS. Fills n bytes with c. | P W | forth |
| `FLN` | `( F: r1 -- r2 )` | ANS. The natural logarithm. | P W | forth |
| `flnp1` | `( F: r1 -- r2 )` | ANS. The natural logarithm of r1 + 1. | P W | forth |
| `float+` | `( a -- a2 )` | ANS. The next address in an array of floats. | P W | forth |
| `floats` | `( n -- n2 )` | ANS. The size of n floats in bytes. | P W | forth |
| `flog` | `( F: r1 -- r2 )` | ANS. The logarithm in base 10. | P W | forth |
| `FLOOR` | `( F: r1 -- r2 )` | ANS. The whole number just below r1, or r1. | P W | forth |
| `flush-file` | `( fh -- ior )` | ANS. Makes the system write now what was given to `write-file`. | P - | forth |
| `fm/mod` | `( d n -- rem quot )` | ANS. Divides a double by a cell, rounded down. | P W | forth |
| `FMAX` | `( F: r1 r2 -- r3 )` | ANS. The larger of two floats. | P W | forth |
| `FMIN` | `( F: r1 r2 -- r3 )` | ANS. The smaller of two floats. | P W | forth |
| `FNEGATE` | `( F: r -- -r )` | ANS. The float with the other sign. | P W | forth |
| `forget` | `( "name" -- )` | ANS. Removes the word and all those defined after it. See `marker`. | P W | forth |
| `free` | `( a -- ior )` | ANS. Gives back the memory taken by `allocate`. | P - | forth |
| `FROT` | `( F: r1 r2 r3 -- r2 r3 r1 )` | ANS. Brings the third float to the top. | P W | forth |
| `fround` | `( F: r1 -- r2 )` | ANS. The nearest whole number. | P W | forth |
| `fs.` | `( F: r -- )` | ANS. Shows a float with an exponent: 1.5E3. | P W | forth |
| `FSIN` | `( F: r1 -- r2 )` | ANS. The sine of an angle in radians. | P W | forth |
| `FSINCOS` | `( F: r -- sine cosine )` | ANS. The sine and the cosine of an angle in radians. | P W | forth |
| `fsinh` | `( F: r1 -- r2 )` | ANS. The hyperbolic sine. | P W | forth |
| `ftan` | `( F: r1 -- r2 )` | ANS. The tangent of an angle in radians. | P W | forth |
| `ftanh` | `( F: r1 -- r2 )` | ANS. The hyperbolic tangent. | P W | forth |
| `f~` | `( F: r1 r2 r3 -- ) ( -- f )` | ANS. True when r1 and r2 differ by less than r3; r3 = 0: the same bits; r3 below zero: relative to their size. | P W | forth |
| `get-current` | `( -- wid )` | ANS. The word list where new words go. | P W | forth |
| `get-order` | `( -- widn ... wid1 n )` | ANS. The word lists searched, wid1 first, and how many. | P W | forth |
| `here` | `( -- a )` | ANS. The end of the dictionary, where `,` and `allot` add. | P W | forth |
| `hex` | `( -- )` | ANS. Numbers are read and shown in base 16. | P W | forth |
| `hold` | `( c -- )` | ANS. Between `<#` and `#>`: adds the character c. | P W | forth |
| `holds` | `( a n -- )` | ANS. Between `<#` and `#>`: adds a text. | P W | forth |
| `I` | `( -- n )` | ANS. The count of the `do` loop being run. | P W | forth |
| `if` | `( f -- )` | ANS. Runs what follows when f is not zero, up to `else` or `then`: `if ... else ... then`. | P W | forth |
| `IMMEDIATE` | `( -- )` | ANS. The last word defined runs even inside a definition. | P W | forth |
| `include` | `( "file" -- )` | ANS. Reads a file as if it were typed. | P W | forth |
| `include-file` | `( i*x fh -- j*x )` | ANS. As `include`, for an open file. | P - | forth |
| `included` | `( i*x a n -- j*x )` | ANS. As `include`, for the file named a n. | P W | forth |
| `invert` | `( x -- x2 )` | ANS. Turns every bit over. | P W | forth |
| `is` | `( xt "name" -- )` | ANS. Gives its action to a `defer` word: `' dup is action`. | P W | forth |
| `J` | `( -- n )` | ANS. The count of the `do` loop around the one being run. | P W | forth |
| `key` | `( -- c )` | ANS. Waits for a key and gives its code. | P W | forth |
| `key?` | `( -- f )` | ANS. True when a key was pressed; `key` will not wait. | P W | forth |
| `leave` | `( -- )` | ANS. Leaves the `do` loop at once. | P W | forth |
| `literal` | `( x -- )` | ANS. Inside a definition: compiles x as a number: `[ 60 60 * ] literal`. | P W | forth |
| `locals\|` | `( x1 ... xn "names\|" -- )` | ANS. Local variables, the first name takes the top of the stack (old, see `{:`). | P W | forth |
| `loop` | `( -- )` | ANS. Ends `do`, with a step of 1. | P W | forth |
| `LSHIFT` | `( x u -- x2 )` | ANS. Shifts the bits u places to the left. | P W | forth |
| `m*` | `( n1 n2 -- d )` | ANS. Multiplies two cells, to a double. | P W | forth |
| `m*/` | `( d n1 n2 -- d2 )` | ANS. d * n1 / n2, with a product three cells wide. | P W | forth |
| `m+` | `( d n -- d2 )` | ANS. Adds a cell to a double. | P W | forth |
| `marker` | `( "name" -- )` | ANS. Makes a word that, when run, removes itself and all that was defined after it. | P W | forth |
| `max` | `( n1 n2 -- n3 )` | ANS. The larger of the two. | P W | forth |
| `min` | `( n1 n2 -- n3 )` | ANS. The smaller of the two. | P W | forth |
| `mod` | `( n1 n2 -- n3 )` | ANS. The remainder of n1 / n2, with the sign of n2. | P W | forth |
| `move` | `( a1 a2 n -- )` | ANS. Copies n bytes from a1 to a2, right even when they overlap. | P W | forth |
| `name>string` | `( nt -- a n )` | ANS. The name of a word. | P W | forth |
| `negate` | `( n -- -n )` | ANS. The number with the other sign. | P W | forth |
| `nip` | `( x1 x2 -- x2 )` | ANS. Drops the second cell. | P W | forth |
| `OF` | `( x1 x2 -- / x1 )` | ANS. In a `case`: runs what follows, up to `endof`, when the two are the same. | P W | forth |
| `OR` | `( x1 x2 -- x3 )` | ANS. The bits set in one or the other; also "or" between two flags. | P W | forth |
| `OVER` | `( x1 x2 -- x1 x2 x1 )` | ANS. Copies the second cell to the top. | P W | forth |
| `pad` | `( -- a )` | ANS. A place for a text of passage; it moves with `here`. | P W | forth |
| `page` | `( -- )` | ANS. Clears the screen. | P W | forth |
| `parse-name` | `( "name" -- a n )` | ANS. The next word of the input, without the spaces around it. | P W | forth |
| `pick` | `( xu ... x0 u -- xu ... x0 xu )` | ANS. Copies the cell u places under the top: `0 pick` is `dup`. | P W | forth |
| `postpone` | `( "name" -- )` | ANS. Inside a definition: the word will be compiled when the definition runs; to write words that compile. | P W | forth |
| `precision` | `( -- n )` | ANS. How many digits `f.` shows after the point. | P W | forth |
| `quit` | `( -- )` | ANS. Goes back to the prompt without a message; the stack is kept. | P W | forth |
| `R>` | `( -- x ) ( R: x -- )` | ANS. Takes a cell back from the return stack. | P W | forth |
| `R@` | `( -- x ) ( R: x -- x )` | ANS. Copies the top of the return stack. | P W | forth |
| `read-line` | `( a n fh -- n2 f ior )` | ANS. Reads a line of n characters at most to a; f is false at the end of the file. | P - | forth |
| `recurse` | `( -- )` | ANS. Calls the word being defined. | P W | forth |
| `refill` | `( -- f )` | ANS. Reads the next line of the input; false when there is none. | P W | forth |
| `rename-file` | `( a1 n1 a2 n2 -- ior )` | ANS. Gives the file a1 n1 the name a2 n2. | P - | forth |
| `repeat` | `( -- )` | ANS. Ends `begin ... while`: goes back to `begin`. | P W | forth |
| `replaces` | `( a1 n1 a2 n2 -- )` | ANS. In the texts given to `substitute`, %name% (a2 n2) becomes a1 n1. | P W | forth |
| `represent` | `( a n -- exp f1 f2 ) ( F: r -- )` | ANS. The first n digits of a float at a, its exponent, its sign, and whether it is a number. | P W | forth |
| `required` | `( i*x a n -- j*x )` | ANS. As `included`, only the first time for a file. | P - | forth |
| `resize` | `( a n -- a2 ior )` | ANS. Changes the size of a memory taken by `allocate`; it may move. | P - | forth |
| `resize-file` | `( ud fh -- ior )` | ANS. Changes the size of an open file. | P - | forth |
| `restore-input` | `( xn ... x1 n -- f )` | ANS. Goes back to the place of the input kept by `save-input`; false when it went well. | P W | forth |
| `roll` | `( xu ... x0 u -- xu-1 ... x0 xu )` | ANS. Brings the cell u places under the top to the top: `2 roll` is `rot`. | P W | forth |
| `rot` | `( x1 x2 x3 -- x2 x3 x1 )` | ANS. Brings the third cell to the top. | P W | forth |
| `RSHIFT` | `( x u -- x2 )` | ANS. Shifts the bits u places to the right; zeros come in. | P W | forth |
| `s"` | `( "text" -- a n )` | ANS. A text: its address and its length: `s" hello" type`. | P W | forth |
| `s>d` | `( n -- d )` | ANS. The cell as a double. | P W | forth |
| `s\"` | `( "text" -- a n )` | ANS. As `s"`, with codes such as `\n` (new line), `\t` (tab) and `\"`. | P W | forth |
| `save-input` | `( -- xn ... x1 n )` | ANS. Describes the place reached in the input, for `restore-input`. | P W | forth |
| `search` | `( a1 n1 a2 n2 -- a3 n3 f )` | ANS. Looks for the text a2 n2 in a1 n1; when found, a3 n3 is what remains from there. | P W | forth |
| `search-wordlist` | `( a n wid -- 0 / xt 1 / xt -1 )` | ANS. Looks for a word in one word list: 1 immediate, -1 not. | P W | forth |
| `set-current` | `( wid -- )` | ANS. New words go in this word list. | P W | forth |
| `set-order` | `( widn ... wid1 n -- )` | ANS. Sets the word lists searched, wid1 first. | P W | forth |
| `set-precision` | `( n -- )` | ANS. How many digits `f.` will show after the point. | P W | forth |
| `sfalign` | `( -- )` | ANS. Moves the end of the dictionary to an address where a 4 byte float can be. | P W | forth |
| `sfaligned` | `( a -- a2 )` | ANS. The first address from a where a 4 byte float can be. | P W | forth |
| `sign` | `( n -- )` | ANS. Between `<#` and `#>`: adds a minus when n is below zero. | P W | forth |
| `sliteral` | `( a n -- )` | ANS. Inside a definition: compiles the text, given again when the word runs. | P W | forth |
| `sm/rem` | `( d n -- rem quot )` | ANS. Divides a double by a cell, rounded toward zero. | P W | forth |
| `source` | `( -- a n )` | ANS. The input being read, a whole line. | P W | forth |
| `source-id` | `( -- x )` | ANS. Where the input comes from: 0 the keyboard, -1 `evaluate`, else a file. | P W | forth |
| `space` | `( -- )` | ANS. Shows a space. | P W | forth |
| `spaces` | `( n -- )` | ANS. Shows n spaces. | P W | forth |
| `state` | `( -- a )` | ANS. Variable: not zero while a definition is being compiled. | P W | forth |
| `substitute` | `( a1 n1 a2 n2 -- a2 n3 n )` | ANS. Copies a1 n1 to a2 with its %names% replaced (see `replaces`); n is how many were. | P W | forth |
| `SWAP` | `( x1 x2 -- x2 x1 )` | ANS. Swaps the two top cells. | P W | forth |
| `synonym` | `( "new" "old" -- )` | ANS. Gives a second name to a word. | P W | forth |
| `then` | `( -- )` | ANS. Ends `if`. | P W | forth |
| `throw` | `( n -- )` | ANS. Does nothing when n is 0; else goes back to the last `catch`, which gives n. | P W | forth |
| `to` | `( x "name" -- )` | ANS. Changes a `value` or a local variable: `5 to speed`. | P W | forth |
| `true` | `( -- -1 )` | ANS. The true flag, -1: every bit set. | P W | forth |
| `tuck` | `( x1 x2 -- x2 x1 x2 )` | ANS. Copies the top cell under the second. | P W | forth |
| `type` | `( a n -- )` | ANS. Shows a text. | P W | forth |
| `u.` | `( u -- )` | ANS. Shows a number without a sign, and a space. | P W | forth |
| `u.r` | `( u width -- )` | ANS. Shows a number without a sign at the right of a field of that width. | P W | forth |
| `U<` | `( u1 u2 -- f )` | ANS. As `<`, for numbers without a sign; also for addresses. | P W | forth |
| `u>` | `( u1 u2 -- f )` | ANS. As `>`, for numbers without a sign. | P W | forth |
| `um*` | `( u1 u2 -- ud )` | ANS. Multiplies two cells without a sign, to a double. | P W | forth |
| `um/mod` | `( ud u -- rem quot )` | ANS. Divides a double by a cell, all without a sign. | P W | forth |
| `unescape` | `( a1 n1 a2 -- a2 n2 )` | ANS. Copies a text with each % doubled, so that `substitute` leaves it as it is. | P W | forth |
| `UNLOOP` | `( -- )` | ANS. Drops the count of the `do` loop, before `exit`. | P W | forth |
| `until` | `( f -- )` | ANS. Ends `begin`: goes back to it until f is true. | P W | forth |
| `unused` | `( -- n )` | ANS. The bytes left in the dictionary. | P W | forth |
| `value` | `( x "name" -- )` | ANS. Makes a word that gives x and can be changed with `to`. | P W | forth |
| `VARIABLE` | `( "name" -- )` | ANS. Makes a word that gives the address of a cell, read with `@` and written with `!`. | P W | forth |
| `while` | `( f -- )` | ANS. In `begin ... while ... repeat`: goes on when f is true, else leaves the loop. | P W | forth |
| `within` | `( n low high -- f )` | ANS. True when low <= n < high. | P W | forth |
| `word` | `( c "text" -- a )` | ANS. The next text of the input up to the character c, as a counted string (see `parse-name`). | P W | forth |
| `wordlist` | `( -- wid )` | ANS. Makes a new, empty word list. | P W | forth |
| `write-line` | `( a n fh -- ior )` | ANS. Writes the text and a new line. | P - | forth |
| `XOR` | `( x1 x2 -- x3 )` | ANS. The bits set in only one of the two. | P W | forth |
| `{:` | `( x1 ... xn "names" -- )` | ANS. Local variables: `{: a b \| c -- :}` takes two cells from the stack, b the top, and c starts at 0. | P W | forth |

### Other

| Word | Stack | What it does | P W | Layer |
|------|-------|--------------|-----|-------|
| `+field` | `( n1 n2 "name" -- n3 )` |  | P W | forth |
| `2+` | `( n -- n )` | Adds 2 to a number. | P W | lugforth |
| `2-` | `( n -- n )` | Subtracts 2 from a number. | P W | lugforth |
| `>float` | `( a n -- r true \| false )` | The standard text of a float (12.6.1.0558): [sign] digits [. digits0] or [sign] . digits, then an exponent that may be left out: e E d D, or a sign alone, then digits0. A text of blanks is 0; any other blank makes it no float. | P W | forth |
| `>name-length` | `( xt -- n )` | The length in bytes of the name of a definition. | - W |  |
| `[defined]` | `( "name" -- f )` | True when the next word is found in the dictionary. Mostly used with [if]: [defined] foo [if] ... [then]. As the standard has it, the flag is left on the stack in any state: in a definition it is for a [if] (or [ [defined] foo ] literal). | P W | forth |
| `[undefined]` | `( "name" -- f )` | True when the next word is not found in the dictionary: the reverse of [defined]. | P W | forth |
| `alpha` | `( a -- )` | Sets the opacity of the drawing color, 0 to 255 (after `color`, which resets it). | - W |  |
| `anew` | `( "name" -- )` | Like marker, but first forgets the word of that name and everything after it if it exists, so a file can be loaded again without piling up its words. | P W | lugforth |
| `apps` | `( -- )` | The layer of the programs loaded when called, `ed writhdeck gfx x11 visual asm lib-needs`... (vocabulary): `also apps` adds it. | P W | forth |
| `begin-structure` | `( "name" -- addr 0 )` |  | P W | forth |
| `black` | `( -- $rrggbb )` | The color black, $000000: `black color`. | - W |  |
| `blue` | `( -- $rrggbb )` | The color blue, $0000ff: `blue color`. | - W |  |
| `box` | `( x y w h -- )` | Fills a rectangle. At the web prompt it opens the drawing area first. | - W |  |
| `brown` | `( -- $rrggbb )` | The color brown, $804000: `brown color`. | - W |  |
| `CALL` | `( xt -- )` | Calls a foreign function through the FFI. Used by `sofunc`, `sysfunc` (POSIX) and `JSWORD:` (web). | - W |  |
| `cell-` | `( a -- a )` | The address of the previous cell: a minus the size of a cell (8 bytes). | P W | lugforth |
| `cfield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `circle` | `( cx cy r -- )` | Draws the outline of a circle. | - W |  |
| `cls` | `( -- )` | Clears the drawing area to black. | - W |  |
| `color` | `( $rrggbb -- )` | Sets the drawing color: `red color`, `$ff8000 color`. | - W |  |
| `colors` | `( -- )` | Web build: prints all 256 terminal colors, to see what `fg` and `bg` give. | - W |  |
| `console-colors` | `( fg bg -- )` | Sets the colors of the text and of the background of the console window or web page, as `SCREEN 7,4` on a Thomson TO7: 0 to 15 are colors of `ink`, another number is `$rrggbb`, -1 keeps a color. | - W |  |
| `cs-pick` | `( n -- )` |  | P W | forth |
| `cs-roll` | `( n -- )` |  | P W | forth |
| `cyan` | `( -- $rrggbb )` | The color cyan, $00ffff: `cyan color`. | - W |  |
| `d>` | `( d d -- f )` | True when the signed double d1 is greater than d2. | P W | lugforth |
| `default-key` | `( -- c )` | The standard input `key` of the platform, what `key` does by default. | P - | lugforth |
| `default-type` | `( a n -- )` | The standard output `type` of the platform, what `type` does by default. | P - | lugforth |
| `dffield:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `disc` | `( cx cy r -- )` | Fills a disc. | - W |  |
| `dot` | `( x y -- )` | Draws a pixel. At the web prompt it opens the drawing area first. | - W |  |
| `ed` | `( "file" -- )` | The text editor written in Forth. See the manual. | P - | apps |
| `ed-arg` |  |  | P - | lugforth |
| `ed-arg-n` | `( -- n )` | Length of the file name kept in `ed-arg` (the name typed after `ed` or `writhdeck`). | P - | lugforth |
| `ed-go` |  |  | P - | lugforth |
| `ed-loaded` |  |  | P - | lugforth |
| `ed-src` |  |  | P - | lugforth |
| `ekey` | `( -- u )` |  | P W | forth |
| `ekey>char` | `( u -- u false \| ch true )` |  | P W | forth |
| `ekey?` | `( -- f )` |  | P W | forth |
| `emit?` | `( -- f )` |  | P W | forth |
| `end-structure` | `( addr n -- )` |  | P W | forth |
| `eval-copy` | `( a n -- )` | Evaluates the string a n after copying it to the heap, then restores the input source. Used for code kept as a string that evaluating would overwrite (the code of ed, writhdeck and the console window). | P - | lugforth |
| `field:` | `( n1 "name" -- n2 )` |  | P W | forth |
| `fill32` | `( a n v )` | 4 bytes each: l!, not ! | - W |  |
| `form` | `( -- h w )` | The height and width of the terminal, in characters. | P - | lugforth |
| `forth-builtins` | `( -- )` | The vocabulary at the bottom of `forth`, holding the words defined in C. They are moved into `forth` when the system starts. | P W | forth |
| `forth-wordlist` |  |  | P W | forth |
| `frame` | `( x y w h -- )` | Draws the outline of a rectangle. | - W |  |
| `ftrunc` | `( r -- r' )` |  | P W | forth |
| `fvalue` | `( r "name" -- )` |  | P W | forth |
| `gfx` | `( -- )` | Lazy loaded drawing, keys and sound words for games (SDL2 on Linux, Windows and macOS; the framebuffer on the boards and DOS; the canvas on the web); then the vocabulary they are in. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-abc` | `( -- )` | Lazy loaded reader and player of tunes in ABC notation (the same as `sdl2-abc`). See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-font` | `( -- )` | Loads the font words: SDL2_ttf (TrueType) on Linux, Windows and macOS; on the boards and DOS the built-in 8x8 font of `gfx`. Old name `sdl2-ttf`. See `docs/en/07_GFX.md`. | P - | apps |
| `gfx-image` | `( -- )` | Loads the image words: SDL2_image (files) on Linux, Windows and macOS; on the boards, DOS and the web those of `gfx`. Old name `sdl2-image`. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-sound` | `( -- )` | Loads the sound and music file words: SDL2_mixer on Linux, Windows and macOS; on the boards, DOS and the web those of `gfx`. Old name `sdl2-mixer`. See `docs/en/07_GFX.md`. | P W | apps |
| `gfx-tic80` | `( -- )` | Lazy loaded words of the fantasy console TIC-80 (`CLS`, `PIX`, `RECT`, `CIRC`, `PRINT`, `BTN`...) in the vocabulary `tic80`, with the names and stack effects of `ports/tic80/api.h`; `tic80-run` calls `BOOT` and `TIC` at 60 frames a second. See `docs/en/07_GFX.md`. | P W | apps |
| `graphic` | `( -- )` | Loads `sdl2` and makes the drawing words (`line`, `box`, `color`, `cls`...) work at the prompt: in the console window under the text, on the web page in a drawing area above it. | - W |  |
| `gray` | `( -- $rrggbb )` | The color gray, $808080: `gray color`. | - W |  |
| `green` | `( -- $rrggbb )` | The color green, $00c000: `green color`. | - W |  |
| `gui-load` | `( -- )` | Compiles the code of the console window (`gui-src`) if it is not yet. | P - | lugforth |
| `gui-src` | `( -- a n )` | The source of the console window (`lugforth --gui`), a string compiled when the window is first opened. | P - | lugforth |
| `gui-ttf-src` | `( -- a n )` | The source of the TrueType font part of the console window, compiled only when a font is asked for. | P - | lugforth |
| `gui-tty?` | `( -- f )` | True when standard input is a terminal (then the window is not needed). | P - | lugforth |
| `hline` | `( x y w -- )` | Draws a horizontal line of w pixels. | - W |  |
| `ink` | `( n -- )` | Sets the drawing color by number, 0 to 15 (0 black, 1 red, 2 green, 3 yellow, 4 blue, 5 magenta, 6 cyan, 7 white...). | - W |  |
| `layers` | `( -- )` | Every vocabulary with its number of words; + : in the search order, or a layer that is on. | P W | forth |
| `layers-all` | `( -- )` | Every layer: forth finds every word. | P W | forth |
| `layers-base` | `( -- )` | No layer: forth holds the standard words only; also NAME adds one vocabulary. | P W | forth |
| `lib-again` | `( a n -- )` | the library redefined the word a n: run the new one, which parses the line itself | P - | apps |
| `lib-include` | `( a n -- )` | Includes the file a n of lib/ once (what `lib-needs` does with a parsed name): from a folder, else from the zip glued to lugforth (lugforth-full) or lugforth-lib.zip beside it. | P - | apps |
| `lib-needs` | `( "name" -- )` | Includes the file of lib/ once, as needs does, from any folder: `lib-needs httpd.fs`, `lib-needs pthreads.fs`. | P - | apps |
| `lib-path` | `( a n -- a2 n2 )` | The whole path of the file a n of lib/, the libraries that are not built in, from any folder: $LUGFORTH_LIB, beside lugforth, ../../lib (the source tree), ../share/lugforth/lib, ../data/lugforth/lib (Haiku), $LUGFORTH_EXAMPLES/../lib. Throws when it is nowhere. | P - | apps |
| `line` | `( x1 y1 x2 y2 -- )` | Draws a line in the current color. Typed at the web prompt before `graphic`, it opens the drawing area first. | - W |  |
| `lineto` | `( x y -- )` | A line from the end of the last `line`, `lineto` or `plot` to x y (gfx short words). See docs/en/09_GFX-words.md. | - W |  |
| `lug-turnkey` | `( "program" "name" [ "file" ... ] -- )` | Packs a program and the files its sources name into name.lug, with `--bin` also a copy of lugforth named name (lib/turnkey.fs, Linux): `lug-turnkey game.fs mygame levels/ --bin`. `--icon logo.png` gives the container its icon.png. | P - | apps |
| `lugforth` | `( -- )` | The layer of the extensions of Lugforth and uEforth (vocabulary): `also lugforth` adds it to the search order, `layers-all` turns every layer on. See the Layers section of the manual. | P W | forth |
| `lugforth-builtins` |  | The fork that holds the primitives of C that are not standard (`sp@ -rot >link`...), in the layer lugforth. | P W | lugforth |
| `magenta` | `( -- $rrggbb )` | The color magenta, $ff00ff: `magenta color`. | - W |  |
| `n>r` | `( i*x n -- )` |  | P W | forth |
| `name>compile` | `( nt -- x xt )` |  | P W | forth |
| `name>interpret` | `( nt -- xt )` |  | P W | forth |
| `noop` | `( -- )` | Does nothing. Handy as the default of a defer. | P W | lugforth |
| `not` | `( f -- f )` | Flag inversion (same as 0=): 0 gives -1 (true), any other value gives 0 (false). | P W | lugforth |
| `nr>` | `( -- i*x n )` |  | P W | forth |
| `ok` | `( -- )` | Prints the ` ok` after a line is interpreted. | P W | lugforth |
| `opengl` | `( -- )` | loads the 3D words (OpenGL ES 3.0, WebGL 2) and gfx | P W | apps |
| `orange` | `( -- $rrggbb )` | The color orange, $ff8000: `orange color`. | - W |  |
| `order-keep` | `( i*x xt -- j*x )` | Runs xt; after it, even after a throw, the search order and current are as before. | P - | lugforth |
| `order-restore` | `( buf -- )` | Gives back the search order and the current vocabulary of order-save, and frees its copy. | P - | lugforth |
| `order-save` | `( -- buf )` | Copies the search order and the current vocabulary to the heap. | P - | lugforth |
| `pager-off` | `( -- )` | Turns the pager off. | P - | lugforth |
| `pager-on` | `( -- )` | Stops the output at each screenful at the prompt (space, Enter or q). | P - | lugforth |
| `paint` | `( x y -- )` | Flood fill with the pen: the area of the color found at x y, up to any other color (gfx short words, common/flood.fs). See docs/en/09_GFX-words.md. | - W |  |
| `pink` | `( -- $rrggbb )` | The color pink, $ff80c0: `pink color`. | - W |  |
| `place` | `( a n dst -- )` | Copies the string a n to dst as a counted string: the length in the first byte, then the characters. | P W | lugforth |
| `plot` | `( x y -- )` | Alias of `dot` (gfx short words): draws one pixel, and `lineto` starts there. See docs/en/09_GFX-words.md. | - W |  |
| `posix` | `( -- )` | Vocabulary of the system calls and constants of Linux and macOS. | P - | lugforth |
| `purple` | `( -- $rrggbb )` | The color purple, $800080: `purple color`. | - W |  |
| `rand-seed` |  | The seed of random (a linear congruential generator). Change it to get another sequence: ms-ticks 1 or rand-seed ! | P W | lugforth |
| `random` | `( n -- r )` | JavaScript function of the web page. | P W | lugforth |
| `red` | `( -- $rrggbb )` | The color red, $ff0000: `red color`. | - W |  |
| `rgb` | `( r g b -- )` | Sets the drawing color from its three components, 0 to 255. | - W |  |
| `rgba` | `( r g b a -- )` | Same as `rgb`, with the alpha (opacity). | - W |  |
| `scan` | `( a n ch -- a n )` | Skips characters of the string a n until the first ch. Leaves the rest, starting at that character (n is 0 if ch is not found). | P W | lugforth |
| `sdl2` | `( -- )` | The first name of `gfx`: loads the same words, and once they are loaded selects their vocabulary. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-abc` | `( -- )` | Lazy loaded reader and player of tunes in ABC notation. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-image` | `( -- )` | Lazy loaded SDL2_image sprites. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-mixer` | `( -- )` | Lazy loaded SDL2_mixer sound, music and soundfont. See `docs/en/07_GFX.md`. | P W | apps |
| `sdl2-ttf` | `( -- )` | Lazy loaded SDL2_ttf text. See `docs/en/07_GFX.md`. | P - | apps |
| `shell` | `( -- )` | The layer of the shell commands, `ls cd pwd cat cp mv rm mkdir rmdir touch dump-file` (vocabulary): `also shell` adds it. | P W | forth |
| `skip` | `( a n ch -- a n )` | Skips the leading characters ch of the string a n. Leaves the rest, starting at the first character that is not ch. | P W | lugforth |
| `sockets` | `( -- )` | Lazy loaded BSD sockets. | P - | lugforth |
| `spleen-b64` | `( -- a n )` | The glyphs of Spleen in base64: 27008 bytes once decoded (8x16, then 12x24, then 16x32). | P - | lugforth |
| `system` | `( a n -- )` | runs a shell command: the SYSTEM of Forth 2012 (its status is lost) | P - | forth |
| `termios` | `( -- )` | Vocabulary of terminal handling. | P - | lugforth |
| `tic80-loader` | `( -- )` | The vocabulary of what finds and loads the words and the cartridges of TIC-80 (`tic80-cart?`, `tic80-included`, `tic80-source`...): `also tic80-loader`. | P W | lugforth |
| `traverse-wordlist` | `( i*x xt wid -- j*x )` | Calls xt ( nt -- f ) on each word of wid, the newest first, while it gives true. The words of the kernel (the builtins of C) and the smudged ones are not in the walk. | P W | forth |
| `ud.` | `( ud -- )` | Prints an unsigned double number followed by a space. | P W | lugforth |
| `ui` | `( -- )` | Lazy loaded words for windows (the web version; Linux and Haiku after `make -C ports/iup`); then the vocabulary they are in. See `docs/en/10_UI.md`. | P W | apps |
| `web` | `( -- )` | Web build: the vocabulary of the words specific to the browser (the JS interpreter, `JSWORD:`...). | - W |  |
| `which` | `( "name" -- )` | The vocabularies that hold a word of this name, and how to reach those not searched. | P W | forth |
| `white` | `( -- $rrggbb )` | The color white, $ffffff: `white color`. | - W |  |
| `without` | `( "name" -- )` | Takes the layer name (lugforth, shell or apps) away from what `forth` finds; `layers-all` or `also name` brings it back. | P W | forth |
| `words-all` | `( -- )` | Like `words`, for every vocabulary where `forth` looks (the search order, then the layers that are on), each under its name. | P W | forth |
| `words-of` | `( "name" -- )` | Like `words`, for the layer or vocabulary of this name (`words-of lugforth`), whether it is searched or not; every vocabulary of that name. | P W | forth |
| `writhdeck` | `( "file" -- )` | The writing editor (port of WrithDeck) built on `ed`, with a file browser when called alone. See the manual. | P - | apps |
| `x11` | `( -- )` | Lazy loaded X11 bindings. | P - | apps |
| `yellow` | `( -- $rrggbb )` | The color yellow, $ffff00: `yellow color`. | - W |  |

## Le vocabulaire `internals` (Linux)

Words of the inner workings: the interpreter loop, the dictionary, system variables. Use `internals words`, or put `internals` in the search order with `also internals`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `#f+s` | `( r -- )` |  | P |
| `#places` | `( u -- u' )` | the digits after the point, and the point: u' is what is left | P |
| `$@` |  |  | P |
| `$copy` | `( a n -- a' n )` |  | P |
| `$place` | `( a n -- )` |  | P |
| `'argc` | `( -- a )` |  | P |
| `'argv` | `( -- a )` |  | P |
| `'boot` | `( -- a )` |  | P |
| `'boot-size` | `( -- a )` |  | P |
| `'builtins` |  |  | P |
| `'cold` | `( -- a )` | Address of the word that will be run on startup. | P |
| `'context` | `( -- a )` |  | P |
| `'heap` | `( -- a )` |  | P |
| `'heap-size` | `( -- a )` |  | P |
| `'heap-start` | `( -- a )` |  | P |
| `'latestxt` | `( -- a )` |  | P |
| `'ls-why` |  | a port may say why a folder cannot be read (no disk) | P |
| `'notfound` | `( -- a )` |  | P |
| `'runner` | `( -- a )` |  | P |
| `'see-builtin` |  | a port: ( xt -- ) says what a primitive is | P |
| `'see-does` |  | a port: ( xt -- f ) true when it has said what xt is | P |
| `'stack-cells` | `( -- a )` |  | P |
| `'SYS` |  |  | P |
| `'throw-handler` | `( -- a )` |  | P |
| `'throw-hook` |  |  | P |
| `'tib` | `( -- a )` |  | P |
| `'with-layers` |  |  | P |
| `(+LOOP)` |  |  | P |
| `(+to)` | `( xt -- )` |  | P |
| `(.where)` | `( -- )` |  | P |
| `(?DO)` |  |  | P |
| `(defined?)` | `( "name" -- xt\|0 )` | the xt of the next word, in any state | P |
| `(DO)` |  |  | P |
| `(evaluate)` | `( a n -- )` | evaluate, the block being loaded stays: see load | P |
| `(LOOP)` |  |  | P |
| `(search)` | `( a1 n1 a2 n2 a0 n0 -- a n f )` | Helper of `search`: looks for the string a2 n2 in a1 n1, starting at a0 n0. | P |
| `(to)` | `( xt -- )` |  | P |
| `(um*)` | `( a b lo hi ah -- lo hi )` | Helper of `um*`: one step of the unsigned multiplication of two cells into a double. | P |
| `)leaving` |  |  | P |
| `*emit` | `( n -- )` |  | P |
| `*key` | `( -- n )` |  | P |
| `+evaluate1` |  |  | P |
| `+TAB` |  | Constant, 32. | P |
| `--?` | `( a n -- )` |  | P |
| `-1` |  |  | P |
| `-TAB` |  | Constant, 64. | P |
| `.error` | `( n -- )` |  | P |
| `.where` | `( n -- )` | the words that were running at the throw n, the last one called first | P |
| `.why` | `( n -- )` |  | P |
| `/float` |  |  | P |
| `0` |  |  | P |
| `0BRANCH` |  | Primitive defined in C. | P |
| `1` |  |  | P |
| `10^n` | `( k -- u )` |  | P |
| `10^places` | `( -- u )` |  | P |
| `2^cell` | `( -- r )` |  | P |
| `2value-sample` |  |  | P |
| `:}?` | `( a n -- f )` |  | P |
| `<>locals` |  |  | P |
| `>digit` | `( ch -- n\|-1 )` |  | P |
| `>vocnext` | `( xt -- xt )` |  | P |
| `?arrow.` |  |  | P |
| `?echo` | `( n -- )` |  | P |
| `?ins.` | `( xt -- xt )` |  | P |
| `?room` |  |  | P |
| `?see-flags` |  |  | P |
| `?stack` |  |  | P |
| `?where` | `( -- )` |  | P |
| `@line` | `( n -- )` |  | P |
| `[SKIP]` |  |  | P |
| `[SKIP]'` |  |  | P |
| `ALITERAL` |  | Primitive defined in C. | P |
| `ARGS_MARK` |  | Constant, 128. | P |
| `arrow` |  |  | P |
| `autoexec` |  |  | P |
| `banner-hidden` |  |  | P |
| `block-data` |  |  | P |
| `block-dirty` |  |  | P |
| `boot-prompt` |  |  | P |
| `boot-set-title` |  |  | P |
| `BRANCH` |  | Primitive defined in C. | P |
| `builtin-xt?` | `( xt -- f )` | is it a primitive of the table of C | P |
| `BUILTIN_FORK` |  | Constant, 4. | P |
| `BUILTIN_MARK` |  | Constant, 8. | P |
| `c"buf` |  |  | P |
| `ca@` | `( a -- n )` |  | P |
| `CALL0` | `( fn -- n )` |  | P |
| `CALL1` | `( n fn -- n )` |  | P |
| `CALL10` | `( n n n n n n n n n n fn -- n )` |  | P |
| `CALL11` |  |  | P |
| `CALL12` |  |  | P |
| `CALL13` |  |  | P |
| `CALL14` |  |  | P |
| `CALL15` |  |  | P |
| `CALL2` | `( n n fn -- n )` |  | P |
| `CALL3` | `( n n n fn -- n )` |  | P |
| `CALL4` | `( n n n n fn -- n )` |  | P |
| `CALL5` | `( n n n n n fn -- n )` |  | P |
| `CALL6` | `( n n n n n n fn -- n )` |  | P |
| `CALL7` | `( n n n n n n n n fn -- n )` |  | P |
| `CALL8` |  |  | P |
| `CALL9` | `( n n n n n n n n n fn -- n )` |  | P |
| `CALLCODE` |  |  | P |
| `cand` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cases` |  |  | P |
| `cat-loop` | `( fh -- )` | Helper of `cat`: copies the open file fh to the terminal until its end. | P |
| `cb` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cell-base` | `( a -- a )` |  | P |
| `cell-mask` |  |  | P |
| `cell-shift` | `( a -- a )` |  | P |
| `cfirst` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `cl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `clobber` | `( a -- )` |  | P |
| `clobber-line` | `( a -- a' )` |  | P |
| `close-throw` | `( n ior -- )` | Throws the first error of the two (n from the work, ior from closing the file), else does nothing. | P |
| `cn` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `code-mark` | `( -- n )` |  | P |
| `code.` | `( n -- )` |  | P |
| `colon-holding?` | `( a xt -- f )` | is a inside the body of this colon definition | P |
| `common-default-use` |  |  | P |
| `count-lines` | `( a a' -- n )` | the number of the line that holds a', in a text that starts at a | P |
| `cremit` | `( ch -- )` |  | P |
| `crtype` | `( a n -- )` |  | P |
| `ctl-abort` | `( -- )` | an error left an unnamed word half built | P |
| `ctl-add` | `( delta xt -- )` |  | P |
| `ctl-buf` |  | the unnamed word is compiled here, so the dictionary is untouched | P |
| `ctl-compile` | `( xt -- )` | in the unnamed word: the structure word runs, and the depth follows | P |
| `ctl-delta` | `( xt -- delta -1 \| 0 )` | 2 starts a temporary word, 1 opens, -1 closes | P |
| `ctl-depth` |  | structures opened and not yet closed | P |
| `ctl-finish` | `( -- )` |  | P |
| `ctl-heap` |  | the real heap pointer, while the unnamed word is built in ctl-buf | P |
| `ctl-install` | `( -- )` | Asked before the others (the stack of recognizers is read from its bottom) | P |
| `ctl-latest` |  | the last dictionary entry before the unnamed word | P |
| `ctl-live?` | `( -- f )` | a temporary word is the one being compiled | P |
| `ctl-n` |  |  | P |
| `ctl-open` | `( xt -- )` | if, do... met outside a definition | P |
| `ctl-restore` | `( -- )` | back to the real dictionary | P |
| `ctl-size` |  | Constant, 8192. | P |
| `ctl-table` |  | pairs: xt, delta | P |
| `ctl-xt` |  | the unnamed word being compiled, 0 when none | P |
| `ctl:` | `( delta "name" -- )` |  | P |
| `cuniq` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `da` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dbuf` | `( -- a )` | Buffer of 80 characters where `ud>s` builds the digits. | P |
| `default-fprompt` |  |  | P |
| `default-prompt` |  |  | P |
| `default-remember-filename` |  |  | P |
| `definer` | `( a -- xt \| 0 )` | the colon definition that holds this address | P |
| `digit` | `( u -- c )` |  | P |
| `digit-at` | `( a n -- d -1 \| 0 )` |  | P |
| `digit-char` | `( n -- ch )` | The character of a digit 0 to 35: 0-9 then A-Z. | P |
| `dirent-type!` | `( dh ent -- ent )` | Internal: on Haiku, writes the type of a directory entry where `.d_type` reads it. | P |
| `dirname` | `( a n -- )` |  | P |
| `dl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dlit` | `( lo hi -- )` |  | P |
| `dn` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dnum?` | `( a n -- lo hi f )` |  | P |
| `do-local` | `( n -- )` | + cell: no return address of a colon word | P |
| `do-notfound` | `( a n -- )` |  | P |
| `DOCOL` |  | Primitive defined in C. | P |
| `DOCON` |  | Primitive defined in C. | P |
| `DOCREATE` |  | Primitive defined in C. | P |
| `DODOES` |  | Primitive defined in C. | P |
| `does-like?` | `( xt xt' -- f )` |  | P |
| `DOFLIT` | `( --- )` | Puts a float from the next cell onto float stack. | P |
| `DOLIT` |  | Primitive defined in C. | P |
| `DONEXT` |  | Primitive defined in C. | P |
| `DOSET` |  | Primitive defined in C. | P |
| `DOVAR` |  | Primitive defined in C. | P |
| `dpath` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `dpos` | `( -- a )` | Variable: the position in `dbuf` of the digits being built. | P |
| `dprefix` | `( ch -- base \| 0 )` |  | P |
| `dump-line` | `( a -- a )` |  | P |
| `e'` | `( n -- )` |  | P |
| `e-add` | `( buf n i -- buf n' )` | the argument i and a blank, after the n bytes already there | P |
| `e-is-e?` | `( i -- f )` |  | P |
| `e-line` | `( from -- a n next )` | the arguments from there up to the next -e, one line of Forth | P |
| `e-run` | `( -- )` | lugforth -e words... [-e words...]: each -e starts a line, run in order | P |
| `ea` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `eat-till-cr` |  |  | P |
| `edit-accept` | `( -- )` | Deferred word: the line input used by the prompt. Set to `accept` by default, to the line editor when it is loaded. | P |
| `el` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `en` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `ends/` | `( a n -- f )` |  | P |
| `eol-char` |  |  | P |
| `ep` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `errno` | `( -- err )` | -- ESP32 only as of v7.0.7.2 | P |
| `error-line` |  | where the file being read failed, see evaluate-lines | P |
| `error-said?` | `( n -- f )` | abort says nothing, abort" ?stack and notfound have already spoken | P |
| `error-text` | `( n -- a n \| 0 0 )` |  | P |
| `error-told` |  | include has already explained the -38 it throws | P |
| `evaluate&fill` |  |  | P |
| `evaluate-buffer` |  |  | P |
| `evaluate-lines` | `( a n fh -- )` | the text a n, one line at a time: SOURCE is the line being read | P |
| `EVALUATE1` | `( -- )` | Primitive defined in C. | P |
| `explain-throw` |  |  | P |
| `f*10^` | `( n -- )` | in steps past 10^30, where 10^n alone could overflow | P |
| `f10^` | `( n -- )` | 10 to the power n, read as the text 1En: the nearest float | P |
| `f>s-near` | `( r -- n )` | to the nearest integer | P |
| `fault-trace` |  |  | P |
| `fbuf` |  |  | P |
| `fbuf#` |  |  | P |
| `fbuf-c` | `( i -- c )` |  | P |
| `fdir` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fexp10` | `( r -- r' n )` | r' from 1 up to 10; the power of ten in one step, not one digit at a time | P |
| `fexponent` | `( r -- n )` |  | P |
| `file-end` |  |  | P |
| `fill32` | `( a n v )` | 4 bytes each: l!, not ! | P |
| `first-lines` | `( a n -- )` | the first lines of a text, and how many there are | P |
| `fl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fl-bit` | `( x y -- a mask )` |  | P |
| `fl-fill` | `( lx rx y -- )` | a run of row y, then the rows above and below | P |
| `fl-h` |  |  | P |
| `fl-left` | `( x y -- lx )` |  | P |
| `fl-mark` | `( x y -- )` |  | P |
| `fl-max` |  | Constant, 16384. | P |
| `fl-ok?` | `( x y -- f )` | not filled yet, and of the color found at the start | P |
| `fl-pop` | `( -- x y )` |  | P |
| `fl-push` | `( x y -- )` |  | P |
| `fl-right` | `( x y -- rx )` |  | P |
| `fl-row` | `( lx rx y -- )` | the start of each run to fill on row y, between lx and rx | P |
| `fl-run` | `( x y -- )` | the whole run around x on row y | P |
| `fl-seen` |  |  | P |
| `fl-sp` |  |  | P |
| `fl-stack` |  |  | P |
| `fl-step` | `( x y -- )` |  | P |
| `fl-target` |  |  | P |
| `fl-w` |  |  | P |
| `float-digits` |  |  | P |
| `flood-fill` | `( x y w h -- )` | the area of the color at x y, inside w h, through flood-get and flood-span | P |
| `flood-get` | `( x y -- $rrggbb )` | Deferred: how `flood-fill` reads a pixel (each sdl2.fs points it at its own reading before `paint`). | P |
| `flood-span` | `( x y w -- )` | Deferred: how `flood-fill` fills a run of w pixels (`hline` in each sdl2.fs). | P |
| `fmarker` | `( -- i )` | where the exponent starts (e E d D or a sign past the first char), else the length | P |
| `fmode` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fname` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `fork-size` | `( voc -- n )` | the primitives of C that are in this vocabulary | P |
| `free.` | `( nf nu -- )` |  | P |
| `fvalue-sample` |  |  | P |
| `f~a` |  |  | P |
| `f~b` |  |  | P |
| `f~c` |  |  | P |
| `grow-blocks` | `( n -- )` |  | P |
| `gui-folder` |  |  | P |
| `gui-folder!` | `( f -- )` |  | P |
| `gui-folder@` | `( -- f )` |  | P |
| `gui-open` | `( -- )` | Opens the console window (`--gui`): loads its code and runs `console`. | P |
| `gui-restore` | `( -- )` | Puts the search order back as the interpreter had it before the console window. | P |
| `gui-start` | `( -- )` | Starts the console window at boot for `lugforth --gui`; prints a message and ends when the build has no window (lugforth-mini). | P |
| `ha` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `handler` |  |  | P |
| `heap-mark` | `( -- a )` |  | P |
| `help-for` |  | what help shows for a name: the manual, where there is one (ports/posix/help.fs) | P |
| `help-load` | `( a n -- )` | lib/help.fs puts its own word in help-for | P |
| `hist` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-add` | `( a n -- )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-avail` | `( -- n )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-i` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-max` |  | Constant, 64. | P |
| `hist-n` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-save` |  | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist-slot` | `( k -- a )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hist@` | `( k -- a n )` | Internal state or helper of the history of typed lines (common/lineedit.fs). Not meant to be used. | P |
| `hl` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `host-const` | `( a n -- a \| 0 )` | Internal: the address of the value of that name in the C table of the system (ports/posix/host.h), or 0. | P |
| `host-haiku?` | `( -- f )` | Internal: true when the C program was built for Haiku (read by `on-haiku?`). | P |
| `host-mac?` | `( -- f )` | Internal: true when the C program was built for macOS (read by `on-mac?`). | P |
| `icr` |  |  | P |
| `image-head` |  |  | P |
| `image-ok?` | `( a n -- f )` | the image was saved where the code is now | P |
| `immediate?` | `( xt -- f )` |  | P |
| `IMMEDIATE_MARK` |  | Constant, 1. | P |
| `in-voc?` | `( xt voc -- f )` | is this word in the list of that vocabulary | P |
| `iname=` | `( a n b m -- f )` | the same name, case ignored | P |
| `include+` |  |  | P |
| `include-fid` | `( fh -- )` |  | P |
| `included-files` |  |  | P |
| `indent` |  |  | P |
| `indent+!` | `( n -- )` |  | P |
| `input-buffer` |  |  | P |
| `input-limit` |  | Constant, 200. | P |
| `int-max` | `( -- r )` |  | P |
| `internal?` | `( xt -- f )` | the words of the interpreter itself, of no use to the reader | P |
| `internalized` |  |  | P |
| `internals-builtins` |  |  | P |
| `interpret0` |  |  | P |
| `iz-bb` |  |  | P |
| `iz-bc` |  |  | P |
| `iz-bits` | `( n -- v )` | n bits, the first one is the lowest | P |
| `iz-code` |  |  | P |
| `iz-codes` | `( -- )` | the symbols of a block, with the tables iz-lc and iz-dc | P |
| `iz-construct` | `( h lens n -- )` | the table h of the n code lengths (cells) at lens | P |
| `iz-dbase` |  |  | P |
| `iz-dc` |  |  | P |
| `iz-decode` | `( h -- sym )` | a table: 16 counts, then the symbols in code order | P |
| `iz-dext` |  |  | P |
| `iz-distc` |  |  | P |
| `iz-dynamic` | `( -- )` |  | P |
| `iz-fill` | `( v a b -- )` |  | P |
| `iz-first` |  |  | P |
| `iz-fixed` | `( -- )` |  | P |
| `iz-h` |  |  | P |
| `iz-hcl` |  |  | P |
| `iz-i` |  |  | P |
| `iz-idx` |  |  | P |
| `iz-in` |  |  | P |
| `iz-lbase` |  |  | P |
| `iz-lc` |  |  | P |
| `iz-len` |  |  | P |
| `iz-lenc` |  | ---- inflate (RFC 1951, after puff.c by Mark Adler): a zip made by zip(1) is deflated | P |
| `iz-lens` |  |  | P |
| `iz-lext` |  |  | P |
| `iz-ls` |  |  | P |
| `iz-n` |  |  | P |
| `iz-nc` |  |  | P |
| `iz-nd` |  |  | P |
| `iz-nl` |  |  | P |
| `iz-offs` |  |  | P |
| `iz-order` |  |  | P |
| `iz-out` |  |  | P |
| `iz-rep` | `( len rep -- )` |  | P |
| `iz-run` | `( src dst -- )` | inflates the deflate data at src to dst | P |
| `iz-stored` | `( -- )` |  | P |
| `iz-tables` | `( n m -- )` | the lengths are in iz-lens: n for the symbols, then m for the distances | P |
| `known-xt?` | `( x -- f )` | True when x is the xt of a word: of a vocabulary, or a builtin of C. | P |
| `la` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `last-vocabulary` |  |  | P |
| `lay-apps` | `( -- wid )` |  | P |
| `lay-bare` |  | true when lugforth starts with no program (no file, no -e): set by the autoboot of the port | P |
| `lay-boot` | `( -- )` |  | P |
| `lay-boot-head` |  |  | P |
| `lay-boot0` |  |  | P |
| `lay-child?` | `( xt wid -- f )` | wid 0: a root | P |
| `lay-column` |  | width used on a line of 'layers' | P |
| `lay-count` |  |  | P |
| `lay-find` | `( a n -- xt \| 0 )` | the newest word named a n in the list of forth itself | P |
| `lay-forth` | `( -- wid )` |  | P |
| `lay-help0` |  |  | P |
| `lay-in-order?` | `( wid -- f )` |  | P |
| `lay-info0` |  |  | P |
| `lay-kid` | `( xt wid -- xt \| 0 )` | from xt on, the first vocabulary that is a child of wid | P |
| `lay-layer?` | `( xt -- f )` |  | P |
| `lay-length` |  | length of the word being named | P |
| `lay-link` | `( mask -- )` | forth goes on into the layers of the mask, in this order | P |
| `lay-lugforth` | `( -- wid )` |  | P |
| `lay-mask` |  | the layers of a state that is not layers-all: 1 lugforth, 2 shell, 4 apps | P |
| `lay-more` |  | for each depth: does another child follow | P |
| `lay-move` | `( a n -- )` | every word a n of forth goes to the current vocabulary, | P |
| `lay-name=` | `( a n b m -- f )` |  | P |
| `lay-names` | `( a n wid -- )` |  | P |
| `lay-now` | `( -- mask )` |  | P |
| `lay-others` | `( -- count total )` | the vocabularies that are not layers, as a tree | P |
| `lay-parent` | `( xt -- wid \| 0 )` | the vocabulary its list goes on into, 0 if sealed | P |
| `lay-root?` | `( wid -- f )` | no parent of its own: sealed, or going on into forth or a layer | P |
| `lay-row` | `( xt d -- )` | one line of the tree: + \|   \|-- name   count | P |
| `lay-say` | `( a m wid -- )` | names the word if this build has it; a full line goes on below, under the first name | P |
| `lay-set` | `( mask -- )` |  | P |
| `lay-shell` | `( -- wid )` |  | P |
| `lay-start-mask` |  | a bare lugforth: forth, shell and apps | P |
| `lay-tail` | `( wid -- a )` | the link that ends the list of this vocabulary | P |
| `lay-token` |  |  | P |
| `lay-total` |  |  | P |
| `lay-tree` | `( wid d -- )` | the children of wid, each followed by its own | P |
| `lay-unlink` | `( xt -- )` | takes xt out of the list of forth | P |
| `lay-upper` | `( c -- c )` |  | P |
| `lay-with` | `( i*x xt -- j*x )` |  | P |
| `lay.` | `( wid a n bit -- count )` | one line of layers | P |
| `layers-of` |  |  | P |
| `layers-on` |  | -1: every layer (layers-all); 0: the layers of lay-mask; 1: every layer, for a file or a loader | P |
| `layer{` | `( "name..." "}layer" -- )` | a name absent from this build is skipped | P |
| `lc` | `( ch -- ch' )` |  | P |
| `le-accept` | `( a n -- n )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-back` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-bs` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-c0` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cand` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-end` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-eol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-clear-screen` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cmp` | `( p q -- -1\|0\|1 )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-collect` | `( -- )` | send each candidate to sink | P |
| `le-cols` | `( from to -- n )` | the letters, so the columns, between two positions of the line | P |
| `le-common` | `( a n -- c )` | length in common with cand | P |
| `le-complete` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-complete1` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-cont?` | `( p -- f )` | the byte at p goes on a letter of several bytes (UTF-8) | P |
| `le-cr` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-del` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-down` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-dpath` | `( a n -- )` | the directory typed, ~ expanded, "." when empty | P |
| `le-each` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-emit` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-end` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-entry` | `( ent -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-esc[` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-escape` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-filectx?` | `( a n -- f )` | a word that takes a file name | P |
| `le-files` | `( dir-a dir-n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-final` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-fix` | `( cols -- )` | text ending at the end of a row: the cursor goes to the next one | P |
| `le-fold` | `( c -- c' )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-force` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-forward` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-getenv` |  | C function `getenv`, 1 argument. | P |
| `le-goto` | `( p -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-hidden?` | `( a n -- f )` | a dot file, not wanted unless the typed name starts with a dot | P |
| `le-home` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-ieq` | `( a b n -- f )` | same text, ignoring case | P |
| `le-ins` | `( xt -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-insert` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-insert-str` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-is?` | `( a n b m -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-key` | `( c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-kill-bol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-kill-eol` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-lc` | `( c -- c' )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-left` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-line` | `( -- a n )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-list` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-match?` | `( a n -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-move` | `( from to -- )` | the cursor, from a column of the line to another | P |
| `le-n.` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-name` | `( a n -- )` | a name of the folder, fdir says whether it is a folder itself | P |
| `le-next` | `( -- p )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-pathy?` | `( -- f )` | looks like a path: starts with . or ~, or has a / | P |
| `le-place` |  | Lines longer than a row: a console that knows its width and where the line starts puts the xt of ( -- cols col ) in le-place; the cursor then goes up and down the rows. | P |
| `le-pool` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-prev` | `( -- p )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-prevword` | `( -- a n )` | the word before it | P |
| `le-print` | `( a n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-quoter?` | `( a n -- f )` | s" z" r\| r~ | P |
| `le-reading` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-redraw` | `( oldcols -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-right` | `( n -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-rows` | `( n c -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-set` | `( a n -- )` | replace the whole line | P |
| `le-sort` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-space` |  | a space after a completed word; if one follows already, step over it | P |
| `le-split` | `( -- dir-a dir-n )` | the word is dir/name: pa pl get the name | P |
| `le-start` | `( -- )` | at the prompt: the width of the rows, the column of the line | P |
| `le-tty?` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-type` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-uc` | `( c -- C )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-up` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-upper?` | `( a n -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-vins` | `( voc -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-virtual` | `( dh -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-virtual?` | `( dh -- f )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-wid` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-word-cb` | `( xt -- )` | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `le-wstart` | `( -- n )` | start of the word before the cursor | P |
| `leaving` |  |  | P |
| `leaving(` |  |  | P |
| `leaving,` |  |  | P |
| `lf` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lib+` | `( a n -- )` | adds to the path being made, always zero terminated | P |
| `lib-abs` |  |  | P |
| `lib-at?` | `( a n b m -- f )` | the name in the folder a n followed by b m: does it open? | P |
| `lib-buf` |  |  | P |
| `lib-buf#` |  |  | P |
| `lib-chmod` |  | C function `chmod`, 2 arguments. | P |
| `lib-current` |  |  | P |
| `lib-dot?` | `( a n -- f )` |  | P |
| `lib-env` | `( z -- a n )` | a variable of the environment, 0 0 when it is not set | P |
| `lib-exe` |  | the whole name of lugforth: a n | P |
| `lib-exe-dir` | `( -- a n )` | the folder of the running lugforth, with its last /, or 0 0 | P |
| `lib-find` | `( -- f )` | the name in each folder, in the order above, until one opens | P |
| `lib-found` | `( -- a n )` | the file lib-find opened, as an absolute path: a relative one would be read from the folder of the including file | P |
| `lib-getenv` |  | C function `getenv`, 1 argument. | P |
| `lib-load` | `( -- )` |  | P |
| `lib-missing` | `( -- )` |  | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | the file name of a shared library on this system | P |
| `lib-on-path` | `( a n -- a2 n2 )` | the folder of PATH that holds the command a n, or 0 0 | P |
| `lib-order` |  |  | P |
| `lib-pkg-root` | `( -- a n )` | $LUGFORTH_PKG, else the folder of data of the user; 0 characters with no HOME | P |
| `lib-pkg?` | `( -- f )` | lib-wanted is NAME.fs, and the package NAME is there: its path is in lib-buf | P |
| `lib-realpath` |  | C function `realpath`, 2 arguments. | P |
| `lib-root` |  | ---- the packages of the user (lib/pkg.fs): packages/NAME/NAME.fs in lib-pkg-root | P |
| `lib-seen` |  | the names already run from a zip (a file goes through required) | P |
| `lib-seen#` |  |  | P |
| `lib-seen+` | `( -- )` |  | P |
| `lib-seen?` | `( -- f )` |  | P |
| `lib-self` |  |  | P |
| `lib-system` |  | C function `system`, 1 argument. | P |
| `lib-wanted` |  |  | P |
| `lib-zip` | `( -- a n )` | lib-wanted from the zip glued to lugforth, else from lugforth-lib.zip | P |
| `line-end` | `( a -- a' )` | after the last character that is not blank | P |
| `line-pos` |  |  | P |
| `line-width` |  |  | P |
| `loader-text?` | `( a -- f )` | A loader keeps its source as a string and gives it to evaluate: a address, n length, then evaluate or ['] evaluate. a points at the first literal. | P |
| `LOCAL!` |  |  | P |
| `LOCAL+!` |  |  | P |
| `local-op` |  |  | P |
| `LOCAL@` |  |  | P |
| `locals-area` |  |  | P |
| `locals-capacity` |  | Constant, 1280. | P |
| `locals-gap` |  |  | P |
| `locals-here` |  |  | P |
| `LONG-SIZE` |  |  | P |
| `lowc` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lp` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `lp-a` |  |  | P |
| `lp-cut` | `( -- k )` | the length of the first folder of what is left of PATH | P |
| `lp-n` |  |  | P |
| `lp-p` |  |  | P |
| `lp-p#` |  |  | P |
| `lq` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `ls-loop` | `( dh -- )` | Helper of `ls`: prints the entries of the open directory dh. | P |
| `lug-del` | `( e en c cn -- f )` | takes the entry out of the container: true when it was there | P |
| `lug-get` | `( c cn e en -- a n f )` | the bytes of the entry in a buffer of its own (one more byte after them), true when it is there | P |
| `lug-included` | `( a n -- )` | a project container: its main.fs runs, the other files are name.lug/x.fs | P |
| `lug-list` | `( c cn d dn -- a n f )` |  | P |
| `lug-main` |  |  | P |
| `lug-put` | `( d dn  e en  c cn -- )` | the text d dn becomes the entry e en of the container c cn | P |
| `lug?` | `( a n -- f )` | the name ends with .lug or .zip | P |
| `lup` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `m-neg` |  |  | P |
| `m-rem` |  |  | P |
| `m-t0` |  |  | P |
| `m-t1` |  |  | P |
| `m-t2` |  |  | P |
| `mark-bare` | `( f -- )` | a boot with no layers | P |
| `mem=` | `( a a n -- f )` |  | P |
| `name=` | `( a1 n1 a2 n2 -- f )` | the names of a substitution: the case does not count, as for the words | P |
| `nest-depth` |  |  | P |
| `node-at` |  |  | P |
| `node-name` | `( node -- a n )` |  | P |
| `node-text` | `( node -- a n )` |  | P |
| `NONAMED` |  | Constant, 16. | P |
| `nonvoc?` | `( xt -- f )` |  | P |
| `NOP` |  | Primitive defined in C. | P |
| `note-throw` | `( n -- )` |  | P |
| `notfound` | `( a n n -- )` |  | P |
| `nr-ret` |  |  | P |
| `onlines` | `( xt -- xt )` |  | P |
| `opcode-as` | `( "op" "name" -- )` | A port with tier 2 opcodes has DO ?DO LOOP +LOOP in C: opcode-as (DO) DO gives the Forth DO the code field of the opcode, as BEGIN and IF are made above, so it stays the one word that see and utils.fs mark. Without them, on the web, the Forth versions run. | P |
| `opcode-of` | `( xt -- xt' \| 0 )` | The builtin of C whose code field a word of the dictionary has, made by opcode-as as DO from (DO), or by create as BEGIN from NOP: 0 if none. | P |
| `opcode-source` |  |  | P |
| `open-blocks` | `( a n -- )` | Open a file as the block file | P |
| `own-arg-insert` |  |  | P |
| `own-arg-remove` |  |  | P |
| `own-arg?` | `( i a n -- f )` |  | P |
| `own-at` | `( -- i )` |  | P |
| `own-base` | `( -- a n )` |  | P |
| `own-dir#` |  |  | P |
| `own-exe` | `( a n -- a n2 )` | without its .exe | P |
| `own-load?` | `( i -- f )` | the container goes in at the argument i | P |
| `own-lower` | `( c -- c )` |  | P |
| `own-lug` |  |  | P |
| `own-lug#` |  |  | P |
| `own-lug-check` | `( -- )` |  | P |
| `own-path!` | `( -- f )` | own-lug gets the folder and the name of the binary, with .lug | P |
| `own-plain?` | `( -- f )` |  | P |
| `own-same?` |  |  | P |
| `pa` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `park-code` | `( -- a )` |  | P |
| `park-forth` | `( -- a )` |  | P |
| `park-heap` | `( -- a )` |  | P |
| `parse-quote` | `( -- a n )` |  | P |
| `path-join` | `( a a# b b# -- a n )` |  | P |
| `pg-active?` | `( -- f )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-emit` | `( c -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-enabled` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-esc[` | `( -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-f` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-height` | `( -- rows )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-install` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-k` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-key` | `( -- c )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-key?` | `( -- f )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-limit` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-lines` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-key` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-key?` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-prompt` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-old-type` |  | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-pause` | `( -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-prompt` | `( -- )` | the screen height, asked once per prompt | P |
| `pg-raw` | `( a n -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-scan` | `( a n -- k f )` | k characters up to and including the first newline, f: found | P |
| `pg-type` | `( a n -- )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pg-wait` | `( -- c )` | Internal helper of the pager (common/pager.fs), which stops the output of a typed line at each screenful. Not meant to be called. | P |
| `pl` | `( a n -- )` | Prints the text a n on the next row of the outline in writhdeck. | P |
| `places` | `( -- n )` |  | P |
| `places-max` |  |  | P |
| `pm-start` |  |  | P |
| `pool` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-cnt` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-max` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-ptr` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool-size` |  | Constant, 8192. | P |
| `pool-used` |  | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `pool@` | `( p -- a n )` | Internal state or helper of the list of candidate words kept by the Tab completion (common/lineedit.fs). | P |
| `postponed?` | `( a -- f )` | What postpone compiles for a word that is not immediate: the xt as a literal, then , | P |
| `prog-lug!` | `( a n -- )` | the container the program comes from, x.lug or x.lug/prog.fs, kept as a whole path: the libraries are looked for in its lib/ too (ports/posix/lib_path.fs, ports/windows/windows_sdl2.fs) | P |
| `r-copy` | `( -- a )` | Variable: set at the end of the boot, from then `r"`, `r\|` and `r~` copy their text as `s"` does. | P |
| `r-lit` | `( a n -- a n \| )` |  | P |
| `raw-included` | `( a n -- )` |  | P |
| `raw-ok` |  |  | P |
| `raw.s` |  |  | P |
| `rawf.s` |  |  | P |
| `rec-ctl` | `( a n -- xt rectype \| rectype-none )` |  | P |
| `RECTYPE-CTL` |  |  | P |
| `refill-file` | `( -- f )` | the next line of the file is the input: false at the end of the file | P |
| `refill-keys` |  |  | P |
| `remember-filename` | `( -- a n )` | Deferred word specifying the platform specific default snapshot filename. | P |
| `rep-digits` | `( k -- N )` | r rounded to k digits, as an integer; rep-e set right | P |
| `rep-e` |  |  | P |
| `rep-text` | `( a u a' n' -- )` |  | P |
| `restore-name` | `( a n -- )` | Restore a snapshot from a file. | P |
| `rethrow` | `( n -- )` | pass on what catch gave: the words noted by the first throw stay | P |
| `return-word` | `( x -- xt \| 0 )` | the word that x returns to; the return stack holds loop counters too | P |
| `rounds-to-10?` | `( r -- f )` |  | P |
| `run-lines` |  |  | P |
| `S>FLOAT?` |  |  | P |
| `S>NUMBER?` | `( a n -- n f \| 0 )` |  | P |
| `s\buf` |  |  | P |
| `s\c` | `( ch -- )` |  | P |
| `s\esc` | `( ch -- )` |  | P |
| `s\hex` | `( -- n )` |  | P |
| `s\len` |  |  | P |
| `s\next` | `( -- ch \| -1 )` |  | P |
| `s\parse` | `( "ccc<quote>" -- a n )` |  | P |
| `save-name` | `( a n -- )` | Save a snapshot if the current vocabulary to a file. | P |
| `saved-order` |  |  | P |
| `saving-base` |  |  | P |
| `say-builtin` | `( xt -- )` |  | P |
| `scope` |  |  | P |
| `scope-clear` |  |  | P |
| `scope-create` | `( a n -- )` |  | P |
| `scope-depth` |  |  | P |
| `scope-exit` |  |  | P |
| `script-included` | `( a n -- )` | Runs the file given on the command line: `included`, or `tic80-included` for a cartridge of TIC-80. | P |
| `see-all` |  |  | P |
| `see-cfunction` | `( xt -- f )` | The data of such a word: the address of the function, then call0 to call15. | P |
| `see-code` | `( a end -- )` |  | P |
| `see-does` | `( xt -- )` |  | P |
| `see-loop` |  |  | P |
| `see-one` | `( xt -- xt+1 )` |  | P |
| `see-primitive` | `( xt -- )` |  | P |
| `see-vocabulary` | `( voc )` |  | P |
| `see-xt` | `( xt -- )` |  | P |
| `see.` | `( xt -- )` |  | P |
| `setup-saving-base` |  |  | P |
| `sh-a` |  | True when a word of the list, from head up to stop, is named a n: a newer word hides it. | P |
| `sh-n` |  |  | P |
| `shadowed?` | `( a n stop head -- f )` |  | P |
| `sink` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `size-all` |  |  | P |
| `size-vocabulary` | `( voc )` |  | P |
| `sj` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `sk` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `skip-:}` | `( "... :}" -- )` |  | P |
| `SMUDGE` |  | Constant, 2. | P |
| `sofunc-code` |  |  | P |
| `sourcedirname` | `( -- a n )` |  | P |
| `sourcefilename` | `( -- a n )` |  | P |
| `sourcefilename!` | `( a n -- )` |  | P |
| `sourcefilename#` |  |  | P |
| `sourcefilename&` |  |  | P |
| `sp-limit` |  |  | P |
| `src-fid` |  |  | P |
| `src-ref` | `( -- a )` | Variable: set when a string literal points into the text being read (see `include-file`). | P |
| `starts../` | `( a n -- f )` |  | P |
| `starts./` | `( a n -- f )` |  | P |
| `sub-c` | `( ch -- )` |  | P |
| `sub-cap` |  |  | P |
| `sub-count` |  |  | P |
| `sub-dst` |  |  | P |
| `sub-len` |  |  | P |
| `sub-over` |  |  | P |
| `sub-pct` | `( a n -- a' n' )` | a is on a % | P |
| `sub-s` | `( a n -- )` |  | P |
| `subst-find` | `( a n -- node \| 0 )` |  | P |
| `subst-run` | `( a1 n1 a2 n2 -- a2 n3 n4 )` |  | P |
| `substitutions` |  |  | P |
| `text-lines` |  | Constant, 12. | P |
| `thrown` | `( -- a )` | Variable: the last value passed to `throw`, kept for the prompt. | P |
| `tib-setup` |  |  | P |
| `trace,` | `( x -- )` |  | P |
| `trace-max` |  | TRACE_MAX of faults.h | P |
| `u>f` | `( u -- r )` |  | P |
| `ud/base` | `( lo hi -- rem lo hi )` | divide by the current base | P |
| `ud>s` | `( lo hi -- a n )` | Converts an unsigned double to a string in the current base, in a buffer of 80 characters. | P |
| `up-char` | `( c -- c )` |  | P |
| `upc` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `use?!` |  |  | P |
| `value-bind` | `( xt-val xt )` |  | P |
| `vfs-abs` | `( a n -- a2 n2 )` |  | P |
| `vfs-abs-cwd` | `( a n -- a2 n2 )` | a relative path while the current folder is in a container: made whole | P |
| `vfs-absolute?` | `( a n -- f )` |  | P |
| `vfs-backslash` |  | separates too, and C: begins an absolute path ) | P |
| `vfs-bb` |  |  | P |
| `vfs-blk` |  |  | P |
| `vfs-bs-a` |  |  | P |
| `vfs-bs-b` |  |  | P |
| `vfs-bs-flip` |  |  | P |
| `vfs-bs-turn` | `( a n -- )` |  | P |
| `vfs-buf` | `( r -- a )` |  | P |
| `vfs-cap` | `( r -- a )` |  | P |
| `vfs-cd` | `( a n -- )` |  | P |
| `vfs-close` | `( r -- ior )` |  | P |
| `vfs-close-dir` | `( dh -- ior )` |  | P |
| `vfs-close-file` | `( fh -- ior )` |  | P |
| `vfs-closedir` | `( dh -- n )` |  | P |
| `vfs-closedir-virtual` | `( r -- )` |  | P |
| `vfs-cn` | `( r -- a )` |  | P |
| `vfs-comp-end` | `( -- j )` |  | P |
| `vfs-component` | `( a n -- )` |  | P |
| `vfs-copy-fids` | `( from to -- ior )` |  | P |
| `vfs-create` | `( c cn e en -- fh ior )` |  | P |
| `vfs-create-file` | `( a n fam -- fh ior )` |  | P |
| `vfs-cwd` |  | the current folder inside a container (cd name.lug): a relative path is then made whole before it is used | P |
| `vfs-cwd#` |  |  | P |
| `vfs-data` |  | Folders of a container where a file only read is looked for when the disk has none of that relative name: the main.fs that lug-turnkey writes names them (two at most), so that the data of a program packed with it is found. None, the usual case: nothing is looked for. Writes go to the disk as before. | P |
| `vfs-data#` |  |  | P |
| `vfs-data-at` | `( i -- a )` |  | P |
| `vfs-data-in` |  |  | P |
| `vfs-data-n` |  |  | P |
| `vfs-data-set` |  |  | P |
| `vfs-del` |  |  | P |
| `vfs-delete-file` | `( a n -- ior )` |  | P |
| `vfs-dir-slash` |  |  | P |
| `vfs-dir?` | `( dh -- f )` |  | P |
| `vfs-dirs` |  | folders: open-dir on name.lug or name.lug/folder lists the entries one level down (and . and ..) cells of a folder handle: 0 next, 1 the names (one per line), 2 their size, 3 the place of the next one, 4 the last one was a folder | P |
| `vfs-dn` |  |  | P |
| `vfs-drive?` | `( a n -- f )` | C: alone, on Windows | P |
| `vfs-en` | `( r -- a )` |  | P |
| `vfs-ext?` | `( a -- f )` | the four characters at a are .lug or .zip, in any case | P |
| `vfs-f` |  |  | P |
| `vfs-file-position` | `( fh -- ud ior )` |  | P |
| `vfs-file-size` | `( fh -- ud ior )` |  | P |
| `vfs-fill` | `( r -- )` |  | P |
| `vfs-flags` | `( r -- a )` |  | P |
| `vfs-flip` |  |  | P |
| `vfs-flush` | `( r -- ior )` |  | P |
| `vfs-flush-file` | `( fh -- ior )` |  | P |
| `vfs-get` |  |  | P |
| `vfs-grow` | `( want r -- )` | the buffer gets want bytes | P |
| `vfs-has\` | `( a n -- f )` |  | P |
| `vfs-head` |  | an open file: a record, which is its handle cells: 0 next, 1 buffer, 2 size, 3 capacity, 4 position, 5 flags (1 may write, 2 changed), 6 names, 7 length of the container name, 8 of the entry name | P |
| `vfs-here` | `( -- a n )` | the current folder of the system | P |
| `vfs-i` |  |  | P |
| `vfs-in?` | `( a n -- f )` |  | P |
| `vfs-j` |  |  | P |
| `vfs-jn` |  |  | P |
| `vfs-join` | `( a n b bn -- a2 n2 )` | the path a n under the folder b bn, whole and normal | P |
| `vfs-keep` | `( a n -- a2 n2 )` | a copy that two calls in a row do not overwrite | P |
| `vfs-last-dir?` | `( dh -- f )` | the last name read-dir gave is a folder | P |
| `vfs-list` |  |  | P |
| `vfs-lug?` | `( a n -- f )` |  | P |
| `vfs-mkdir` | `( a n -- )` |  | P |
| `vfs-names` | `( r -- a )` |  | P |
| `vfs-new` | `( buf size cap flags c cn e en -- r )` |  | P |
| `vfs-newdir` | `( a n -- dh )` | the names a n | P |
| `vfs-no-del` | `( e en c cn -- f )` |  | P |
| `vfs-no-get` | `( c cn e en -- a n f )` |  | P |
| `vfs-no-list` | `( c cn d dn -- a n f )` |  | P |
| `vfs-no-private` | `( a n -- )` |  | P |
| `vfs-no-put` | `( d dn e en c cn -- )` |  | P |
| `vfs-normalize` | `( a n -- a2 n2 )` | an absolute path without . .. and doubled slashes, in vfs-out | P |
| `vfs-old` |  |  | P |
| `vfs-open` | `( c cn e en fam -- fh ior )` |  | P |
| `vfs-open-dir` | `( a n -- dh ior )` |  | P |
| `vfs-open-file` | `( a n fam -- fh ior )` | the files of the system, taken before they are redefined below (the code that comes later binds to the new ones) | P |
| `vfs-opendir` | `( c cn d dn -- dh ior )` |  | P |
| `vfs-out` |  |  | P |
| `vfs-out#` |  |  | P |
| `vfs-path?` | `( a n -- f )` |  | P |
| `vfs-pop` | `( -- )` | the last component of vfs-out goes, with its slash; a drive stays | P |
| `vfs-pos` | `( r -- a )` |  | P |
| `vfs-private` |  |  | P |
| `vfs-prog` |  |  | P |
| `vfs-prog#` |  |  | P |
| `vfs-prog$` | `( -- a n )` |  | P |
| `vfs-push` | `( a n -- )` | a component, after a slash, at the end of vfs-out | P |
| `vfs-put` |  |  | P |
| `vfs-put-rec` | `( r -- )` |  | P |
| `vfs-pwd` | `( -- )` |  | P |
| `vfs-read` | `( a n r -- n ior )` |  | P |
| `vfs-read-dir` | `( dh -- a n )` |  | P |
| `vfs-read-file` | `( a n fh -- n ior )` |  | P |
| `vfs-readdir` | `( dh -- ent )` |  | P |
| `vfs-readdir-virtual` | `( r -- a n )` |  | P |
| `vfs-rec` | `( fh -- r\|0 )` |  | P |
| `vfs-rename` | `( a n b m -- ior )` | copy, then delete the old one: the two paths may be in other places; made after the new words, which it calls | P |
| `vfs-rename-file` | `( a n b m -- ior )` |  | P |
| `vfs-reposition-file` | `( ud fh -- ior )` |  | P |
| `vfs-resize-file` | `( ud fh -- ior )` |  | P |
| `vfs-room` | `( n r -- )` |  | P |
| `vfs-sep?` | `( c -- f )` |  | P |
| `vfs-set-size` | `( n r -- )` |  | P |
| `vfs-size` | `( r -- a )` |  | P |
| `vfs-sl` |  |  | P |
| `vfs-slash` | `( a n -- a2 n2 )` | the folder entry of a zip ends with a slash | P |
| `vfs-slashes` | `( a n -- a2 n2 )` | Windows: the entries of a zip are named with /. A copy, only when needed | P |
| `vfs-split` | `( a n -- c cn e en true \| false )` | the container and the entry of a path, as name.lug/entry | P |
| `vfs-src` |  |  | P |
| `vfs-sys-chdir` | `( a n -- )` |  | P |
| `vfs-sys-mkdir` | `( a n -- )` |  | P |
| `vfs-t` |  |  | P |
| `vfs-tmp-a` |  |  | P |
| `vfs-tmp-b` |  |  | P |
| `vfs-try-data` | `( a n fam -- fh ior )` |  | P |
| `vfs-try-in` | `( a n fam i -- fh ior )` |  | P |
| `vfs-unlink` | `( r -- )` |  | P |
| `vfs-unlink-dir` | `( r -- )` |  | P |
| `vfs-write` | `( a n r -- ior )` |  | P |
| `vfs-write-file` | `( a n fh -- ior )` |  | P |
| `vfs?` | `( fh -- f )` |  | P |
| `vins.` | `( fork -- )` | the builtins of the fork, but those that a word of the list hides | P |
| `voc-size` | `( xt -- n )` | the words of this vocabulary, not those of the one it chains to | P |
| `voc-stack-end` | `( -- a )` |  | P |
| `voc.` | `( voc -- )` |  | P |
| `voc?` | `( xt -- f )` |  | P |
| `voclist` |  |  | P |
| `voclist-from` | `( voc -- )` |  | P |
| `vocs.` | `( voc -- )` |  | P |
| `wa-add` | `( wid -- )` | once, the first place wins | P |
| `wa-collect` | `( -- )` |  | P |
| `wa-list` | `( wid -- )` |  | P |
| `wa-n` |  |  | P |
| `wa-vocs` |  | words-all: the vocabularies where forth looks, the search order first, then the layers on | P |
| `wascr` |  |  | P |
| `wbuf` | `( -- a )` | Buffer of 256 characters used by `compare` and `search`. | P |
| `wh-bit` | `( wid -- bit \| 0 )` |  | P |
| `wh-in?` | `( a n wid -- f )` | the vocabulary holds this name | P |
| `wh-prim?` | `( a n v -- f )` | a primitive of C of the vocabulary number v | P |
| `wh-say` | `( wid -- )` |  | P |
| `which-of` | `( a n count -- count )` |  | P |
| `wlen` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `words-fork` |  |  | P |
| `words-head` |  |  | P |
| `wsv` |  | Internal helper of the line editor (common/lineedit.fs): history, cursor moves and Tab completion of the line typed at the prompt. Not meant to be called. | P |
| `xt-find&` | `( xt -- xt& )` |  | P |
| `xt-hide` | `( xt -- )` |  | P |
| `xt-transfer` | `( xt -- )` |  | P |
| `YIELD` |  | Primitive defined in C. | P |
| `zl-add` |  |  | P |
| `zl-buf` |  |  | P |
| `zl-c` |  |  | P |
| `zl-child` | `( ra rl -- )` | the first part of what follows the folder name | P |
| `zl-eol` | `( a -- n )` |  | P |
| `zl-found` |  |  | P |
| `zl-hash` | `( a n -- h )` |  | P |
| `zl-line?` | `( a n o -- f )` | the line at o of the buffer is the name a n | P |
| `zl-mask` |  |  | P |
| `zl-n` |  |  | P |
| `zl-nm` |  |  | P |
| `zl-p` |  |  | P |
| `zl-pbuf` |  |  | P |
| `zl-pre` |  | the names of a folder: one level down, each once, a line each; . and .. first | P |
| `zl-rec` | `( rec -- )` |  | P |
| `zl-tab` |  | for each name, its place in the buffer + 1 | P |
| `zl-table` | `( names -- )` | room for twice as many | P |
| `zp-base` |  |  | P |
| `zp-cd` |  |  | P |
| `zp-cd#` |  |  | P |
| `zp-clen` |  |  | P |
| `zp-close` | `( -- )` |  | P |
| `zp-data` | `( -- a n )` | the text of the entry (stored or deflated), 0 0 for another method | P |
| `zp-ent` |  |  | P |
| `zp-eocd` | `( -- i )` | where the end record sits in zp-tail, -1 when there is none | P |
| `zp-exact` |  | true: the entry must be named exactly lib-wanted (a project container), no folder before it allowed | P |
| `zp-fid` |  | ---- a zip: glued to lugforth (lugforth-full) or lugforth-lib.zip beside it | P |
| `zp-find` | `( -- f )` | the entry named lib-wanted: zp-ent holds it | P |
| `zp-get` | `( a n -- a2 n2 )` | the entry lib-wanted of the zip file a n, 0 0 when it is not there | P |
| `zp-k` |  |  | P |
| `zp-len` |  |  | P |
| `zp-lh` |  |  | P |
| `zp-load` | `( -- f )` | reads the central directory of the open file; true when it is a zip | P |
| `zp-meth` |  |  | P |
| `zp-name?` | `( e -- f )` | the entry is lib-wanted, with or without a folder before it (lib/x.fs) | P |
| `zp-off` |  |  | P |
| `zp-open` | `( a n -- f )` |  | P |
| `zp-read` | `( a n -- )` |  | P |
| `zp-same?` | `( e -- f )` | the entry is named exactly lib-wanted | P |
| `zp-seek` | `( n -- )` |  | P |
| `zp-size` |  |  | P |
| `zp-tail` |  |  | P |
| `zp-u16` | `( a -- n )` |  | P |
| `zp-u32` | `( a -- n )` |  | P |
| `zplace` | `( a n -- )` |  | P |
| `zw-bak` |  | The archive is rewritten where it is (its permissions and links stay). Its old bytes are first kept beside it, in name.saving, which is removed once the new file is written. The copy is made as name.saving~ and renamed when complete, so that a name.saving is always the whole archive. One already there is what a write that was cut left: it is never written over. | P |
| `zw-bak#` |  |  | P |
| `zw-bak$` | `( -- a n )` |  | P |
| `zw-buf` |  |  | P |
| `zw-c` |  |  | P |
| `zw-cdn` |  |  | P |
| `zw-chunk` |  |  | P |
| `zw-clean` | `( -- )` |  | P |
| `zw-compact` | `( -- )` | the new file begins with what lay before the zip, then the entries kept one after the other: no dead space | P |
| `zw-copy` | `( -- )` |  | P |
| `zw-copy-cd` | `( -- )` | the records of the old directory but the one of the new name | P |
| `zw-copy-entry` | `( rec -- )` | the local header, the name and the data of an entry kept, to the new file; its place in the directory follows | P |
| `zw-crc` |  |  | P |
| `zw-crc32` | `( a n -- crc )` | the CRC-32 of a zip, bit by bit | P |
| `zw-d` |  | lug-put writes a file into a container: the new entry goes where the central directory was (stored, not deflated), the directory is written again after it, the old entry of that name (if any) just drops out of the directory, its bytes stay as dead space. A container that is not there is made. | P |
| `zw-del` |  | true: no new entry, the directory is only written again without one | P |
| `zw-e` |  |  | P |
| `zw-empty` | `( a n -- )` | a zip with no entry | P |
| `zw-eocd` |  |  | P |
| `zw-h` |  |  | P |
| `zw-img` |  |  | P |
| `zw-ip` |  |  | P |
| `zw-keep` | `( -- )` |  | P |
| `zw-local` | `( -- )` | the local header, the name and the data, in zw-out | P |
| `zw-n` |  |  | P |
| `zw-old` |  |  | P |
| `zw-out` |  |  | P |
| `zw-outn` | `( -- n )` |  | P |
| `zw-over` | `( -- )` |  | P |
| `zw-part$` | `( -- a n )` |  | P |
| `zw-plain?` | `( rec -- f )` | not encrypted, not zip64: what a new directory can keep | P |
| `zw-pos` |  |  | P |
| `zw-pour` | `( in out -- )` | all of in, read from the disk: the bytes in memory have been patched | P |
| `zw-r` |  |  | P |
| `zw-rec-len` | `( rec -- n )` |  | P |
| `zw-record` | `( -- )` | the directory record of the new entry, after the old ones | P |
| `zw-slurp` | `( -- )` | the whole old file, in memory | P |
| `zw-t` |  |  | P |
| `zw-u16!` | `( n a -- )` |  | P |
| `zw-u32!` | `( n a -- )` |  | P |
| `zw-unstream` | `( -- )` | an entry written as a stream has its crc and sizes after the data, which is | P |
| `zw-writable?` | `( -- f )` | the open zip can be written again without losing anything of its entries | P |
| `zw-write` | `( -- )` | the new file: the kept entries, the new one, the directory, the end record | P |
| `{:uninit` | `( "names" -- )` |  | P |
| `}?` | `( a n -- )` |  | P |

## Le vocabulaire `posix` (Linux)

System calls and constants of Linux and macOS, reached with `sysfunc`. `also posix` puts them in the search order.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `'dlopen` |  |  | P |
| `.d_name` | `( a -- z )` |  | P |
| `.d_type` | `( a -- n )` |  | P |
| `0777` |  |  | P |
| `0<ior` | `( n -- ior )` |  | P |
| `0=ior` | `( n -- ior )` |  | P |
| `calls` |  |  | P |
| `chdir` |  | C function `chdir`, 1 argument. | P |
| `CLOCK_BOOTTIME` |  | Constant, 7. | P |
| `CLOCK_BOOTTIME_ALARM` |  | Constant, 9. | P |
| `clock_gettime` |  | C function `clock_gettime`, 2 arguments. | P |
| `CLOCK_MONOTONIC` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_MONOTONIC_COARSE` |  | Constant, 6. | P |
| `CLOCK_MONOTONIC_RAW` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_PROCESS_CPUTIME_ID` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_REALTIME` |  | Constant of the system, as the C compiler gives it. | P |
| `CLOCK_REALTIME_ALARM` |  | Constant, 8. | P |
| `CLOCK_REALTIME_COARSE` |  | Constant, 5. | P |
| `CLOCK_THREAD_CPUTIME_ID` |  | Constant of the system, as the C compiler gives it. | P |
| `close` |  | C function `close`, 1 argument. | P |
| `closedir` | `( dh -- n )` | C function `closedir`, 1 argument. | P |
| `creat` |  | C function `creat`, 2 arguments. | P |
| `d0<ior` | `( n -- n ior )` |  | P |
| `d0=ior` | `( n -- n ior )` |  | P |
| `dlopen` | `( z n -- a )` |  | P |
| `dup2` |  | C function `dup2`, 2 arguments. | P |
| `EAGAIN` |  | Constant of the system, as the C compiler gives it. | P |
| `EPIPE` |  | Constant of the system, as the C compiler gives it. | P |
| `errno` | `( -- err )` | -- ESP32 only as of v7.0.7.2 | P |
| `execvp` |  | C function `execvp`, 2 arguments. | P |
| `F_SETFL` |  | Constant of the system, as the C compiler gives it. | P |
| `fcntl` |  | C function `fcntl`, 3 arguments. | P |
| `FNDELAY` |  | Constant of the system, as the C compiler gives it. | P |
| `fork` |  | C function `fork`, 0 arguments. | P |
| `fsync` |  | C function `fsync`, 1 argument. | P |
| `ftruncate` |  | C function `ftruncate`, 2 arguments. | P |
| `getcwd` |  | C function `getcwd`, 2 arguments. | P |
| `host:` | `( "name" -- n )` | The value of that constant or structure offset in the C headers of this system; throws if the table does not have it. | P |
| `inode64` | `( z64 z -- z )` | macOS on Intel keeps an old readdir under the plain name, whose dirent is not the one the C compiler describes, d_name and d_type of host.h: its $INODE64 functions agree with it. Apple silicon, Linux and Haiku have only the plain name. | P |
| `isatty` |  | C function `isatty`, 1 argument. | P |
| `lib-name` | `( z-linux a-mac n-mac -- z )` | the file name of a shared library on this system | P |
| `lib-try` | `( file-a file-n prefix-a prefix-n -- z or 0 )` | the name made at here, when that library opens | P |
| `library-missing` | `( z -- )` | says which library, instead of a silent "Error including" | P |
| `lseek` |  | C function `lseek`, 3 arguments. | P |
| `mac-lib` | `( a n -- z )` | a library of macOS: in the system, else in the Homebrew or MacPorts folders | P |
| `malloc` | `( n -- a \| 0 )` | System malloc | P |
| `MAP_ANONYMOUS` |  | Constant of the system, as the C compiler gives it. | P |
| `MAP_FIXED` |  | Constant of the system, as the C compiler gives it. | P |
| `MAP_PRIVATE` |  | Constant, $2. | P |
| `mmap` |  | C function `mmap`, 6 arguments. | P |
| `mprotect` |  | C function `mprotect`, 3 arguments. | P |
| `munmap` |  | C function `munmap`, 2 arguments. | P |
| `O_APPEND` |  | Constant of the system, as the C compiler gives it. | P |
| `O_CREAT` |  | Constant of the system, as the C compiler gives it. | P |
| `O_EXCL` |  | Constant of the system, as the C compiler gives it. | P |
| `O_NONBLOCK` |  | Constant of the system, as the C compiler gives it. | P |
| `O_RDONLY` |  | Constant, 0. | P |
| `O_RDWR` |  | Constant, 2. | P |
| `O_TRUNC` |  | Constant of the system, as the C compiler gives it. | P |
| `O_WRONLY` |  | Constant, 1. | P |
| `on-haiku?` | `( -- f )` | True when Lugforth runs on Haiku, for its differences of behaviour. | P |
| `on-mac?` | `( -- f )` | True when Lugforth runs on macOS: the library names and some behaviours follow it. | P |
| `open` |  | C function `open`, 3 arguments. | P |
| `opendir` |  |  | P |
| `pipe` |  | C function `pipe`, 1 argument. | P |
| `PROT_EXEC` |  | Constant, 4. | P |
| `PROT_NONE` |  | Constant, 0. | P |
| `PROT_READ` |  | Constant, 1. | P |
| `PROT_WRITE` |  | Constant, 2. | P |
| `read` |  | C function `read`, 3 arguments. | P |
| `readdir` | `( dh -- ent )` |  | P |
| `realloc` | `( a n -- a \| 0 )` | System realloc | P |
| `rename` |  | C function `rename`, 2 arguments. | P |
| `RTLD_LAZY` |  | Constant, 1. | P |
| `RTLD_NOW` |  | Constant, 2. | P |
| `sdl2-image-lib` | `( -- z )` | the file name of libSDL2_image on this system | P |
| `sdl2-lib` | `( -- z )` | the file name of libSDL2 on this system | P |
| `sdl2-mixer-lib` | `( -- z )` | the file name of libSDL2_mixer on this system | P |
| `sdl2-ttf-lib` | `( -- z )` | the file name of libSDL2_ttf on this system | P |
| `SEEK_CUR` |  | Constant, 1. | P |
| `SEEK_END` |  | Constant, 2. | P |
| `SEEK_SET` |  | Constant, 0. | P |
| `shared-library` | `( z "name" -- )` |  | P |
| `SIG_DFL` |  | Constant, 0. | P |
| `SIG_IGN` |  | Constant, 1. | P |
| `SIGBUS` |  | Constant of the system, as the C compiler gives it. | P |
| `SIGHUP` |  | Constant, 1. | P |
| `SIGINT` |  | Constant, 2. | P |
| `SIGKILL` |  | Constant, 9. | P |
| `sign-extend` | `( n -- n )` |  | P |
| `signal` |  | C function `signal`, 2 arguments. | P |
| `SIGPIPE` |  | Constant of the system, as the C compiler gives it. | P |
| `sofunc` | `( z n a "name" -- )` |  | P |
| `stderr` |  | Constant, 2. | P |
| `stdin` |  | Constant, 0. | P |
| `stdin-end` | `( -- n )` | The end of an input that is not a terminal: a newline the first time, then `bye`. | P |
| `stdin-ended` | `( -- a )` | Variable: the end of the input that is not a terminal was met once (see `stdin-end`). | P |
| `stdin-key` | `( -- n )` |  | P |
| `stdout` |  | Constant, 1. | P |
| `stdout-write` | `( a n -- )` |  | P |
| `strerror` |  | C function `strerror`, 1 argument. | P |
| `sysconst` | `( "name" -- )` | Defines a constant of that name with the value of the C headers of this system. | P |
| `sysexit` |  | C function `exit`, 1 argument. | P |
| `sysfree` | `( a -- )` | System free | P |
| `sysfunc` | `( z n "name" -- )` |  | P |
| `timespec` | `( "name" )` |  | P |
| `unlink` |  | C function `unlink`, 1 argument. | P |
| `usleep` | `( us -- n )` | C function `usleep`, 1 argument. | P |
| `wait` |  | C function `wait`, 1 argument. | P |
| `waitpid` |  | C function `waitpid`, 3 arguments. | P |
| `write` |  | C function `write`, 3 arguments. | P |

## Le vocabulaire `structures` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `!field` | `( n "name" -- )` |  | P |
| `@field` | `( "name" -- n )` |  | P |
| `align-by` | `( a n -- a )` |  | P |
| `field` | `( n "name" )` | Defines a field of n bytes in the structure being built (see `struct`): `name` adds the offset of the field to an address. | P |
| `field-op` | `( n "name" -- )` |  | P |
| `i16` |  |  | P |
| `i32` |  |  | P |
| `i64` |  |  | P |
| `i8` |  |  | P |
| `last-align` |  |  | P |
| `last-struct` |  |  | P |
| `last-typer` |  |  | P |
| `long` |  |  | P |
| `max!` | `( n a -- )` |  | P |
| `ptr` |  |  | P |
| `sc@` | `( a -- c )` |  | P |
| `struct` | `( "name" )` |  | P |
| `struct-align` | `( n -- )` |  | P |
| `typer` | `( xt@ xt! sz "name" -- )` |  | P |
| `u16` |  |  | P |
| `u32` |  |  | P |
| `u8` |  |  | P |

## Le vocabulaire `streams` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `>offset` | `( n st -- a )` |  | P |
| `>read` |  |  | P |
| `>stream` | `( a n st -- )` |  | P |
| `>write` | `( st -- wr )` |  | P |
| `ch>stream` | `( ch st -- )` |  | P |
| `empty?` | `( st -- f )` |  | P |
| `full?` | `( st -- f )` |  | P |
| `stream` | `( n "name" )` |  | P |
| `stream#` | `( sz -- n )` |  | P |
| `stream>` | `( a n st -- )` |  | P |
| `stream>ch` | `( st -- ch )` |  | P |
| `wait-read` | `( st -- )` |  | P |
| `wait-write` | `( st -- )` |  | P |

## Le vocabulaire `tasks` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `.tasks` | `( -- )` | List running tasks. | P |
| `main-task` |  |  | P |
| `task-list` |  |  | P |

## Le vocabulaire `ansi` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bel` |  |  | P |
| `clear-to-eol` |  |  | P |
| `esc` |  |  | P |
| `hide` |  |  | P |
| `scroll-down` |  |  | P |
| `scroll-up` |  |  | P |
| `show` | `( fb key vars -- )` | the screen offset of $3ff9 scrolls it round | P |
| `terminal-restore` |  |  | P |
| `terminal-save` |  |  | P |

## Le vocabulaire `editor` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `a` | `( n "text" -- )` | Add (insert) a line in the current block | P |
| `d` | `( n -- )` | Delete a line in the current block | P |
| `e` | `( n -- )` | Clear a line in the current block | P |
| `l` | `( -- )` | List the current block | P |
| `n` | `( -- )` | Move to the next block | P |
| `p` | `( -- )` | Move to the previous block | P |
| `r` | `( n "text" -- )` | Replace a line in the current block | P |
| `wipe` | `( -- )` | Blank out the current block | P |

## Le vocabulaire `sockets` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `->addr!` | `( n a -- )` | set big-endian address in sockaddr | P |
| `->addr@` | `( a -- n )` | get big-endian address from sockaddr | P |
| `->h_addr` | `( hostent -- n )` |  | P |
| `->port!` | `( n a -- )` | set port in sockaddr | P |
| `->port@` | `( a -- n )` | get port from sockaddr | P |
| `AF_INET` |  | Constant of the system, as the C compiler gives it. | P |
| `bind` | `( sock addr addrlen -- 0/err )` | C function `bind`, 3 arguments. | P |
| `bs,` | `( n -- )` |  | P |
| `connect` | `( sock addr addrlen -- 0/err )` | C function `connect`, 3 arguments. | P |
| `gethostbyname` | `( hostnamez -- hostent/0 )` | C function `gethostbyname`, 1 argument. | P |
| `ip#` | `( n -- n )` |  | P |
| `ip.` | `( n -- )` | Print address as x.y.z.w IP address. | P |
| `l,` | `( n -- )` |  | P |
| `listen` | `( sock connections -- 0/err )` | C function `listen`, 2 arguments. | P |
| `poll` | `( pollfds n timeout -- fd/err )` | C function `poll`, 3 arguments. | P |
| `recv` | `( sock a n flags -- n/err )` | C function `recv`, 4 arguments. | P |
| `recvfrom` | `( sock a n flags addr addrlen -- n/err )` | C function `recvfrom`, 6 arguments. | P |
| `recvmsg` | `( sock msg flags -- n/err )` | C function `recvmsg`, 3 arguments. | P |
| `s,` | `( n -- )` |  | P |
| `send` | `( sock a n flags -- n/err )` | C function `send`, 4 arguments. | P |
| `sendmsg` | `( sock msg flags -- n/err )` | C function `sendmsg`, 3 arguments. | P |
| `sendto` | `( sock a n flags addr addrlen -- n/err )` | C function `sendto`, 6 arguments. | P |
| `setsockopt` | `( sock level optname optval optlen -- 0/err )` | C function `setsockopt`, 5 arguments. | P |
| `sizeof(sockaddr_in)` |  | Constant of the system, as the C compiler gives it. | P |
| `SO_REUSEADDR` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_DGRAM` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_RAW` |  | Constant of the system, as the C compiler gives it. | P |
| `SOCK_STREAM` |  | Constant of the system, as the C compiler gives it. | P |
| `sockaccept` | `( sock addr addrlen -- sock/err )` | -- varies from bsd socks | P |
| `sockaddr` | `( "name" -- )` | creates a sockaddr structure | P |
| `socket` | `( domain type protocol -- sock/err )` | C function `socket`, 3 arguments. | P |
| `SOL_SOCKET` |  | Constant of the system, as the C compiler gives it. | P |

## Le vocabulaire `x11` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bool` |  |  | P |
| `Button1MotionMask` |  |  | P |
| `Button2MotionMask` |  |  | P |
| `Button3MotionMask` |  |  | P |
| `Button4MotionMask` |  |  | P |
| `Button5MotionMask` |  |  | P |
| `ButtonMotionMask` |  |  | P |
| `ButtonPress` |  |  | P |
| `ButtonPressMask` |  |  | P |
| `ButtonRelease` |  |  | P |
| `ButtonReleaseMask` |  |  | P |
| `CirculateNotify` |  |  | P |
| `CirculateRequest` |  |  | P |
| `ClientMessage` |  |  | P |
| `ColormapChangeMask` |  |  | P |
| `ColormapNotify` |  |  | P |
| `ConfigureNotify` |  |  | P |
| `ConfigureRequest` |  |  | P |
| `CreateNotify` |  |  | P |
| `DestroyNotify` |  |  | P |
| `EnterNotify` |  |  | P |
| `EnterWindowMask` |  |  | P |
| `Expose` |  |  | P |
| `ExposureMask` |  |  | P |
| `FocusChangeMask` |  |  | P |
| `FocusIn` |  |  | P |
| `FocusOut` |  |  | P |
| `GenericEvent` |  |  | P |
| `GraphicsExpose` |  |  | P |
| `GravityNotify` |  |  | P |
| `KeymapNotify` |  |  | P |
| `KeymapStateMask` |  |  | P |
| `KeyPress` |  |  | P |
| `KeyPressMask` |  |  | P |
| `KeyRelease` |  |  | P |
| `KeyReleaseMask` |  |  | P |
| `LeaveNotify` |  |  | P |
| `LeaveWindowMask` |  |  | P |
| `MapNotify` |  |  | P |
| `MappingNotify` |  |  | P |
| `MapRequest` |  |  | P |
| `MotionNotify` |  |  | P |
| `NoEventMask` |  | Constant, 0. | P |
| `NoExpose` |  |  | P |
| `NULL` |  | Constant, 0. | P |
| `OwnerGrabButtonMask` |  |  | P |
| `PointerMotionHintMask` |  |  | P |
| `PointerMotionMask` |  |  | P |
| `PropertyChangeMask` |  |  | P |
| `PropertyNotify` |  |  | P |
| `ReparentNotify` |  |  | P |
| `ResizeRedirectMask` |  |  | P |
| `ResizeRequest` |  |  | P |
| `SelectionClear` |  |  | P |
| `SelectionNotify` |  |  | P |
| `SelectionRequest` |  |  | P |
| `StructureNotifyMask` |  |  | P |
| `SubstructureNotifyMask` |  |  | P |
| `SubstructureRedirectMask` |  |  | P |
| `time` | `( -- ms )` |  | P |
| `UnmapNotify` |  |  | P |
| `VisibilityChangeMask` |  |  | P |
| `VisibilityNotify` |  |  | P |
| `win` |  |  | P |
| `xany` |  |  | P |
| `XBlackPixel` |  |  | P |
| `xbutton` |  |  | P |
| `XCheckMaskEvent` |  |  | P |
| `xconfigure` |  |  | P |
| `XCreateGC` |  |  | P |
| `XCreateImage` |  |  | P |
| `XCreateSimpleWindow` |  |  | P |
| `XDefaultColormap` |  |  | P |
| `XDefaultDepth` |  |  | P |
| `XDefaultScreen` |  |  | P |
| `XDefaultVisual` |  |  | P |
| `XDestroyImage` |  |  | P |
| `XDisplayOfScreen` |  |  | P |
| `XDrawString` |  |  | P |
| `xevent#` |  |  | P |
| `xevent-size` |  |  | P |
| `xexposure` |  |  | P |
| `XFillRectangle` |  |  | P |
| `XFlush` |  |  | P |
| `xkey` |  |  | P |
| `xlib` |  |  | P |
| `XLookupString` |  |  | P |
| `XMapWindow` |  |  | P |
| `xmask` |  |  | P |
| `xmotion` |  |  | P |
| `XNextEvent` |  |  | P |
| `XOpenDisplay` |  |  | P |
| `XPutImage` |  |  | P |
| `XRootWindow` |  |  | P |
| `XScreenOfDisplay` |  |  | P |
| `XSelectInput` |  |  | P |
| `XSetBackground` |  |  | P |
| `XSetForeground` |  |  | P |
| `XWhitePixel` |  |  | P |
| `XYBitmap` |  | Constant, 0. | P |
| `XYPixmap` |  | Constant, 1. | P |
| `ZPixmap` |  | Constant, 2. | P |

## Le vocabulaire `graphics` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `box` | `( x y w h -- )` | Fills a rectangle. At the web prompt it opens the drawing area first. | P |
| `color` | `( $rrggbb -- )` | Sets the drawing color: `red color`, `$ff8000 color`. | P |
| `event` |  |  | P |
| `EXPOSED` |  | Constant, 2. | P |
| `FINISHED` |  | Constant, 7. | P |
| `g{` |  |  | P |
| `heart` |  |  | P |
| `height` |  |  | P |
| `IDLE` |  | Constant, 0. | P |
| `last-char` |  |  | P |
| `last-key` |  |  | P |
| `LEFT-BUTTON` |  | Constant, 255. | P |
| `MIDDLE-BUTTON` |  | Constant, 254. | P |
| `MOTION` |  | Constant, 3. | P |
| `mouse-x` |  |  | P |
| `mouse-y` |  |  | P |
| `pixel` | `( w h -- a )` |  | P |
| `PRESSED` |  | Constant, 4. | P |
| `pressed?` | `( k -- f )` |  | P |
| `RELEASED` |  | Constant, 5. | P |
| `RESIZED` |  | Constant, 1. | P |
| `RIGHT-BUTTON` |  | Constant, 253. | P |
| `scale` | `( nx dx ny dy -- )` | JavaScript function of the web page. | P |
| `screen>g` | `( x y -- x' y' )` |  | P |
| `translate` | `( x y -- )` | JavaScript function of the web page. | P |
| `TYPED` |  | Constant, 6. | P |
| `vertical-flip` |  |  | P |
| `viewport` |  |  | P |
| `width` |  |  | P |
| `window` | `( w h -- )` | a window on X11: graphics -1 -1 window | P |
| `}g` |  |  | P |

## Le vocabulaire `httpd` (Linux)

A small HTTP server, in `lib/httpd.fs`: `lib-needs httpd.fs` reads it, then `httpd` (or `also httpd`) loads its words. Example: `examples/system/httpd_sample.fs`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `bad-response` | `( -- )` | Response with HTTP 400 Bad request. | P |
| `body` | `( -- a n )` | Rquest body. | P |
| `body-1st-read` |  |  | P |
| `body-chunk` |  |  | P |
| `body-chunk-size` |  | Constant, 256. | P |
| `body-read` |  |  | P |
| `chunk` |  |  | P |
| `chunk-filled` |  |  | P |
| `chunk-size` |  | Constant, 2048. | P |
| `client` |  |  | P |
| `client-cr` |  |  | P |
| `client-emit` | `( ch -- )` |  | P |
| `client-len` |  |  | P |
| `client-read` | `( -- n )` |  | P |
| `client-type` | `( a n -- )` |  | P |
| `clientfd` |  |  | P |
| `completed?` | `( -- f )` |  | P |
| `content-length` | `( -- n )` |  | P |
| `crnl=` | `( n -- f )` |  | P |
| `eat` | `( n ch -- n a n )` |  | P |
| `end<` | `( n -- f )` |  | P |
| `goal` |  |  | P |
| `goal#` |  |  | P |
| `handleClient` | `( -- )` | Get next request. | P |
| `hasHeader` | `( a n -- f )` |  | P |
| `header` | `( a n -- a n )` | Contents of header (or empty string). | P |
| `httpd-port` |  |  | P |
| `in@<>` | `( n ch -- f )` |  | P |
| `max-connections` |  | Constant, 1. | P |
| `method` | `( -- a n )` | Request method, e.g. GET | P |
| `notfound-response` | `( -- )` | Response with HTTP 404 Not found. | P |
| `ok-response` | `( mime mime# )` | Response with a HTTP 200. | P |
| `path` | `( -- a n )` | Request path, e.g. /foo | P |
| `read-headers` |  |  | P |
| `response` | `( mime mime# result result# status -- )` | Respond with a particular mime type result and status. | P |
| `send` | `( a n -- )` | C function `send`, 4 arguments. | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `skipover` | `( n ch -- n )` |  | P |
| `skipto` | `( n ch -- n )` |  | P |
| `sockfd` |  |  | P |
| `strcase=` | `( a n a n -- f )` |  | P |
| `upper` | `( ch -- ch )` |  | P |

## Le vocabulaire `telnetd` (Linux)

A Telnet server, in `lib/telnetd.fs`: `lib-needs telnetd.fs`, then `telnetd`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `broker` |  |  | P |
| `broker-connection` |  |  | P |
| `client` |  |  | P |
| `client-len` |  |  | P |
| `clientfd` |  |  | P |
| `connection` | `( n -- )` |  | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `sockfd` |  |  | P |
| `telnet-emit` | `( ch -- )` |  | P |
| `telnet-key` | `( -- n )` |  | P |
| `telnet-port` |  |  | P |
| `telnet-type` | `( a n -- )` |  | P |
| `wait-for-connection` |  |  | P |

## Le vocabulaire `web-interface` (Linux)

A Forth prompt in a web page, served by httpd, in `lib/web_interface.fs`: `lib-needs httpd.fs lib-needs web_interface.fs`, then `web-interface`.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `do-serve` |  |  | P |
| `handle-index` |  |  | P |
| `handle-input` |  |  | P |
| `handle1` |  |  | P |
| `index-html` |  |  | P |
| `index-html#` |  |  | P |
| `input-stream` |  |  | P |
| `out-size` |  | Constant, 2000. | P |
| `out-string` |  |  | P |
| `output-stream` |  |  | P |
| `serve-key` | `( -- n )` |  | P |
| `serve-type` | `( a n -- )` |  | P |
| `server` | `( port -- )` | Start telnet daemon on port. | P |
| `webserver` |  |  | P |
| `webserver-task` |  |  | P |

## Le vocabulaire `termios` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `.c_cc[]` |  |  | P |
| `.c_lflag` |  |  | P |
| `_ECHO` |  | Constant of the system, as the C compiler gives it. | P |
| `delay-mode` |  |  | P |
| `form-hook` | `( -- xt\|0 )` | Value: 0, or the xt of a word giving the size ( h w ) of a console that is not the tty (the console window sets it), used by `form`. | P |
| `ICANON` |  | Constant of the system, as the C compiler gives it. | P |
| `ioctl` |  | C function `ioctl`, 3 arguments. | P |
| `new-termios` |  |  | P |
| `nodelay-mode` |  |  | P |
| `normal-mode` |  |  | P |
| `old-termios` |  |  | P |
| `pending` |  |  | P |
| `raw-mode` |  |  | P |
| `sizeof(termios)` |  | Constant of the system, as the C compiler gives it. | P |
| `sizeof(winsize)` |  | Constant of the system, as the C compiler gives it. | P |
| `tcgetattr` |  | C function `tcgetattr`, 2 arguments. | P |
| `TCSAFLUSH` |  | Constant of the system, as the C compiler gives it. | P |
| `tcsetattr` |  | C function `tcsetattr`, 3 arguments. | P |
| `termios!` | `( a -- )` |  | P |
| `termios-key` | `( -- n )` |  | P |
| `termios-key?` | `( -- f )` |  | P |
| `termios-terminate` | `( n -- )` |  | P |
| `termios@` | `( a -- )` |  | P |
| `TIOCGWINSZ` |  | Constant of the system, as the C compiler gives it. | P |
| `VMIN` |  | Constant of the system, as the C compiler gives it. | P |
| `VTIME` |  | Constant of the system, as the C compiler gives it. | P |
| `winsize` |  |  | P |

## Le vocabulaire `visual` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `edit` | `( <filename> )` |  | P |
| `insides` |  |  | P |

## Le vocabulaire `recognizers` (Linux)

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `+RECOGNIZER` | `( xt -- )` |  | P |
| `-RECOGNIZER` | `( -- )` |  | P |
| `GET-RECOGNIZERS` | `( -- xtn..xt1 n )` |  | P |
| `REC-DNUM` | `( c-addr len -- lo hi xt addr1 \| addr2 )` |  | P |
| `REC-FIND` | `( c-addr len -- xt addr1 \| addr2 )` |  | P |
| `REC-FNUM` | `( c-addr len -- f addr1 \| addr2 )` |  | P |
| `REC-NUM` | `( c-addr len -- n addr1 \| addr2 )` |  | P |
| `RECOGNIZE` | `( c-addr len addr1 -- i*x addr2 )` |  | P |
| `RECSTACK` |  |  | P |
| `RECTYPE-IMM` |  |  | P |
| `RECTYPE-NONE` |  |  | P |
| `RECTYPE-NUM` |  |  | P |
| `RECTYPE-WORD` |  |  | P |
| `RECTYPE:` | `( xt-interpret xt-compile xt-postpone "name" -- )` |  | P |
| `SET-RECOGNIZERS` | `( xtn..xt1 n -- )` |  | P |

## Le vocabulaire `threads` (Linux)

Words that run at the same time on several cores, and their messages (`lib/pthreads.fs`, read with `lib-needs pthreads.fs`; see the manual, Threads). A thread must not compile nor throw.

| Word | Stack | What it does | P |
|------|-------|--------------|---|
| `join` | `( t -- )` | Waits for the end of thread t, then frees it. | P |
| `lock` | `( -- )` | Takes the one lock shared by every thread (around a `.` or a `type`); `unlock` gives it back. | P |
| `mailbox-size` | `( -- n )` | The messages a mailbox of a thread holds (64). | P |
| `main-thread` | `( -- t )` | The first thread, the one of the prompt. | P |
| `me` | `( -- t )` | The thread running: `main-thread` for the first one. | P |
| `recv` | `( -- x )` | The oldest message for the thread running; waits for one. | P |
| `recv?` | `( -- x -1 \| 0 )` | The oldest message for the thread running, or 0 at once when there is none. | P |
| `send` | `( x t -- )` | Puts x in the mailbox of thread t; waits while it is full (`mailbox-size` messages). | P |
| `thread` | `( xt -- t )` | A new thread runs xt ( -- ) at the same time, with stacks of its own (`thread-cells`, `thread-floats`). | P |
| `thread-cells` | `( -- n )` | A value: the cells of the data and return stacks of a new thread (1024). | P |
| `thread-floats` | `( -- n )` | A value: the floats of the float stack of a new thread (256). | P |
| `thread-parts` | `( -- )` | Vocabulary of the inside of `threads`. | P |
| `unlock` | `( -- )` | Gives back the lock taken by `lock`. | P |

## Le vocabulaire `web` (web seulement)

| Word | Stack | What it does | W |
|------|-------|--------------|---|
| `beginPath` | `(  )` | JavaScript function of the web page. | W |
| `button` | `( -- b )` | JavaScript function of the web page. | W |
| `cat` | `( "path" -- )` | Print contents of "path" file. | W |
| `clearItems` | `( session )` | JavaScript function of the web page. | W |
| `color!` | `( c )` | JavaScript function of the web page. | W |
| `download` | `( "filename" )` |  | W |
| `fillText` | `( a n x y -- )` | JavaScript function of the web page. | W |
| `font` | `( a n x y chromakey cw ch fixed scale alt -- width )` | JavaScript function of the web page. | W |
| `getItem` | `( dst dst_limit key key_len session -- n )` | JavaScript function of the web page. | W |
| `getKey` | `( key key_limit index session -- n )` | JavaScript function of the web page. | W |
| `gpop` | `(  )` | JavaScript function of the web page. | W |
| `gpush` | `(  )` | JavaScript function of the web page. | W |
| `gr` |  |  | W |
| `grmode` | `( mode )` | JavaScript function of the web page. | W |
| `http-download` | `( url url_n name name_n session done -- )` | JavaScript function of the web page. | W |
| `import` |  |  | W |
| `importScripts` | `( dst dst_limit -- n )` | JavaScript function of the web page. | W |
| `include-file` | `( i*x fh -- j*x )` | As `include`, for an open file. | W |
| `js-console-colors` | `( fg bg -- )` | The JavaScript of `console-colors` on the web page. | W |
| `jseval` | `( a n )` | JavaScript function of the web page. | W |
| `jseval!` | `( a n index -- )` |  | W |
| `jsslot` |  |  | W |
| `JSWORD:` | `( "args.." )` |  | W |
| `keyCount` | `( session -- n )` | JavaScript function of the web page. | W |
| `keys-height` | `( -- n )` | JavaScript function of the web page. | W |
| `lineWidth` | `( w -- )` | JavaScript function of the web page. | W |
| `log` | `( a n -- )` | JavaScript function of the web page. | W |
| `ls` | `( "path" -- )` | List files or directories in "path". | W |
| `mobile` | `( -- f )` | JavaScript function of the web page. | W |
| `mouse` | `( -- x y left middle right scrollx scrolly )` | JavaScript function of the web page. | W |
| `moveTo` | `( x y )` | JavaScript function of the web page. | W |
| `pairserial` | `( -- )` | JavaScript function of the web page. | W |
| `raw-download` | `( data data_n mime mime_n filename filename_n -- )` | JavaScript function of the web page. | W |
| `raw-http-upload` | `( data data_n url url_n done -- )` | JavaScript function of the web page. | W |
| `release` | `( handle )` | JavaScript function of the web page. | W |
| `removeItem` | `( key key_len session )` | JavaScript function of the web page. | W |
| `rm` | `( "path" -- )` | Remove "path" file. | W |
| `rotate` | `( angle div )` | JavaScript function of the web page. | W |
| `scale` | `( nx dx ny dy -- )` | JavaScript function of the web page. | W |
| `scripts` |  |  | W |
| `scripts#` |  |  | W |
| `serial` |  |  | W |
| `serial-key-raw` | `( -- n )` | JavaScript function of the web page. | W |
| `serial-type` | `( a n -- )` | JavaScript function of the web page. | W |
| `session?` |  |  | W |
| `setItem` | `( value value_len key key_len session )` | JavaScript function of the web page. | W |
| `shouldEcho?` | `( -- f )` | JavaScript function of the web page. | W |
| `show-text` | `( f -- )` |  | W |
| `silence` |  |  | W |
| `smooth` | `( f )` | JavaScript function of the web page. | W |
| `stroke` | `(  )` | JavaScript function of the web page. | W |
| `text` |  |  | W |
| `text-size!` | `( n -- )` | JavaScript function of the web page. | W |
| `textRatios` | `( tf mp )` | JavaScript function of the web page. | W |
| `textWidth` | `( a n -- w )` | JavaScript function of the web page. | W |
| `tone` | `( pitch volume channel -- )` | JavaScript function of the web page. | W |
| `translate` | `( x y -- )` | JavaScript function of the web page. | W |
| `upload` | `( "filename" )` |  | W |
| `upload-done?` | `( -- f )` | JavaScript function of the web page. | W |
| `upload-file` | `( a n -- )` |  | W |
| `upload-start` | `( filename n )` | JavaScript function of the web page. | W |
| `upload-success?` | `( -- f )` | JavaScript function of the web page. | W |
| `viewport@` | `( -- w h )` | JavaScript function of the web page. | W |
| `web-fetch-end` | `(  )` | JavaScript function of the web page. | W |
| `web-fetch-start` | `( a n )` | JavaScript function of the web page. | W |
| `web-fetched-copy` | `( a )` | JavaScript function of the web page. | W |
| `web-fetched-length` | `( -- n )` | JavaScript function of the web page. | W |
| `web-fetched?` | `( -- f )` | JavaScript function of the web page. | W |
| `web-key` | `( -- n )` |  | W |
| `web-key-raw` | `( -- n )` | JavaScript function of the web page. | W |
| `web-key?` | `( -- f )` |  | W |
| `web-key?-raw` | `( -- f )` | JavaScript function of the web page. | W |
| `web-logo` | `( -- )` | JavaScript function of the web page. | W |
| `web-terminate` | `( retval )` | JavaScript function of the web page. | W |
| `web-type` | `( a n -- )` |  | W |
| `web-type-raw` | `( a n -- yld )` | JavaScript function of the web page. | W |
| `window` | `( w h -- )` | a window on X11: graphics -1 -1 window | W |
| `yielding` |  |  | W |
| `yielding-task` |  |  | W |

## Le vocabulaire `internals` (web seulement)

| Word | Stack | What it does | W |
|------|-------|--------------|---|
| `abc-parser` | `( -- )` | The source of the reader of ABC notation (lib/abc.fs), a string compiled when `sdl2-abc` or `abc` is first used. | W |
| `bits-df` | `( u -- )` |  | W |
| `df-bits` | `( F: r -- )` |  | W |
| `df-e` |  |  | W |
| `df-m` |  |  | W |
| `df-round?` | `( m rest half -- f )` | the rest past the kept bits rounds m up: to the nearest, a tie to even | W |
| `df-s` |  |  | W |
| `df-tiny` | `( -- u )` | below the smallest normal single: a subnormal single or zero | W |
| `df-x` |  |  | W |
| `web-boot` | `( -- )` | The boot prompt hook of the web build: a page with no Forth script starts with the layers of a bare lugforth (forth, shell, apps). See `ports/web/layers_start.fs`. | W |

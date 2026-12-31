# Lugforth manual

![](../images/lugforth_logo.png)

## What is Lugforth?

> **LUGFORTH** n. (21st century; from *Lug*, "a deity who practises all
> the arts", and *Forth*, a language). A small Forth in a single
> program.

In Forth you build a program by defining your own words, one from
another, and you try each one at once, at a prompt. Lugforth is a modern
Forth made for learning and for playing: you type `2 3 + .` and get the
answer, you type `graphic` and draw, you type `440 300 beep` and hear a
note.

It runs the same way everywhere: on a PC (Linux, Windows, macOS), in a
web browser, on an Android phone, and on boards such as the Raspberry
Pi, the Raspberry Pi Pico and the ESP32. What you learn on one carries
to the others, and a program written on the PC usually runs unchanged
on the rest.

Lugforth is free software (Apache 2.0). It is a fork of ueForth by Brad
Nelson, with 64-bit cells, and it ignores case: `DUP`, `dup` and `Dup`
are the same word.

## How to read this manual

You can type the examples from the start, or go straight to the chapter
you care about. The reference, at the end, is there to look things up.

* **Quick start** gets Lugforth running on your machine.
* **Learn** (chapters 1 to 10) is a tutorial. Start at chapter 1 and
  type every example; it needs no other knowledge of Forth.
* **Lugforth at work** (chapters 11 to 15) shows what the system does
  beyond the language: the prompt and the editors, drawing and sound,
  windows and 3D, and the boards. Each chapter stands alone: pick the
  one you want.
* **Reference** lists every word, with a pointer to the files that
  describe them.

**Quick start** [Install](#quick-start) - **Learn** [1 First
steps](#1-first-steps) - [2 The stack](#2-the-stack) - [3 New
words](#3-new-words) - [4 Decisions](#4-decisions) - [5
Loops](#5-loops) - [6 Memory](#6-memory-variables-constants-arrays) -
[7 Text and numbers](#7-text-and-numbers) - [8 Files and
editors](#8-files-and-editors) - [9 When it goes
wrong](#9-when-it-goes-wrong) - [10 Three small
programs](#10-three-small-programs) -
[Answers](#answers-to-the-exercises) - **Lugforth at work** [11 The
prompt](#11-the-prompt-and-its-comforts) - [12 Editors](#12-editors) -
[13 Drawing, sound and games](#13-drawing-sound-and-games) - [14
Windows and 3D](#14-windows-and-3d) - [15 Beyond the
PC](#15-beyond-the-pc)

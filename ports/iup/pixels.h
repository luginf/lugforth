// Copyright 2026 Luginfo10
// https://luginf.github.io/lugforth/
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

// The pixels of the canvas (RGBA, from the top left), shared by the libraries of the
// ui words: this one (IUP) and ports/haiku/lughaiku.cpp.
#include <stdint.h>   // the cells of Lugforth are intptr_t: long is too short on Windows

static int width, height, dirty;
static unsigned char *pixels, *kept;
static intptr_t ink, pen = 1;

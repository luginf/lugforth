// Copyright 2026 Luginfo10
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

// The pieces of a Forth text to colour, for ui-code: shared by lugiup.c (IUP) and
// ports/haiku/lughaiku.cpp. The same rules as U.forthPieces in ports/web/ui.fs: words split
// by blanks; comments, strings, control words, numbers, and the names that are defined.
// Offsets are in bytes.

#ifndef FORTHCODE_H
#define FORTHCODE_H

enum { FC_COMMENT = 1, FC_STRING, FC_KEYWORD, FC_MAKER, FC_NAME, FC_DEFINED, FC_NUMBER };

// a piece of the text, from start to end (excluded); FC_DEFINED: a name after `:`
typedef void (*fc_piece_fn)(void *ctx, int start, int end, int kind);

static int fc_lower(int c) { return c >= 'A' && c <= 'Z' ? c + 32 : c; }

static int fc_is(const char *w, int n, const char *z) {   // w n is z, case ignored
  int i = 0;
  for (; i < n && z[i]; ++i) {
    if (fc_lower((unsigned char) w[i]) != z[i]) { return 0; }
  }
  return i == n && !z[i];
}

static int fc_among(const char *w, int n, const char *list) {   // list: words, one space apart
  while (*list) {
    int len = 0;
    while (list[len] && list[len] != ' ') { ++len; }
    if (len == n) {
      int i = 0;
      while (i < n && fc_lower((unsigned char) w[i]) == list[i]) { ++i; }
      if (i == n) { return 1; }
    }
    list += len;
    while (*list == ' ') { ++list; }
  }
  return 0;
}

static int fc_number(const char *w, int n) {
  const char *digits = "0123456789";
  int i = 0, seen = 0;
  if (n && w[0] == '-') { i = 1; }
  if (i < n && w[i] == '$') { digits = "0123456789abcdef"; ++i; }
  else if (i < n && w[i] == '#') { ++i; }
  else if (i < n && w[i] == '%') { digits = "01"; ++i; }
  for (; i < n; ++i) {
    int c = fc_lower((unsigned char) w[i]), ok = 0;
    for (const char *d = digits; *d; ++d) { if (*d == c) { ok = 1; } }
    if (ok) { seen = 1; }
    else if (c != '.') { return 0; }
  }
  return seen;
}

static const char *FC_KEYWORDS =
    "if else then do ?do loop +loop begin until while repeat again case of endof endcase "
    "exit recurse leave unloop ; does> immediate [if] [else] [then] literal postpone "
    "[char] char [ ] { } -> to +to is";
static const char *FC_MAKERS =
    "variable 2variable constant 2constant value create defer vocabulary "
    "fvariable fconstant field: +field";

// the character that ends the text read by the word w n, 0 for none; *comment for .(
static char fc_closer(const char *w, int n, int *comment) {
  *comment = 0;
  if (fc_among(w, n, ".\" s\" z\" c\" abort\" r\" s\\\"")) { return '"'; }
  if (fc_is(w, n, ".(")) { *comment = 1; return ')'; }
  if (fc_is(w, n, "r|")) { return '|'; }
  if (fc_is(w, n, "r~")) { return '~'; }
  return 0;
}

static void forth_pieces(const char *t, int n, fc_piece_fn piece, void *ctx) {
  int i = 0, next = 0;
  while (i < n) {
    while (i < n && (unsigned char) t[i] <= ' ') { ++i; }
    if (i >= n) { break; }
    int a = i;
    while (i < n && (unsigned char) t[i] > ' ') { ++i; }
    const char *w = t + a;
    int len = i - a, comment;
    char end;
    if (next) {
      piece(ctx, a, i, next);
      next = 0;
      continue;
    }
    if (fc_is(w, len, "\\")) {
      while (i < n && t[i] != '\n') { ++i; }
      piece(ctx, a, i, FC_COMMENT);
    } else if (fc_is(w, len, "(")) {
      while (i < n && t[i] != ')') { ++i; }
      if (i < n) { ++i; }
      piece(ctx, a, i, FC_COMMENT);
    } else if ((end = fc_closer(w, len, &comment))) {
      if (i < n) { ++i; }
      while (i < n && t[i] != end) { ++i; }
      if (i < n) { ++i; }
      piece(ctx, a, i, comment ? FC_COMMENT : FC_STRING);
    } else if (fc_is(w, len, ":")) {
      piece(ctx, a, i, FC_KEYWORD);
      next = FC_DEFINED;
    } else if (fc_is(w, len, "[char]") || fc_is(w, len, "char")) {
      piece(ctx, a, i, FC_KEYWORD);
      next = FC_STRING;
    } else if (fc_among(w, len, FC_MAKERS)) {
      piece(ctx, a, i, FC_MAKER);
      next = FC_NAME;
    } else if (fc_among(w, len, FC_KEYWORDS)) {
      piece(ctx, a, i, FC_KEYWORD);
    } else if (fc_number(w, len)) {
      piece(ctx, a, i, FC_NUMBER);
    }
  }
}

// the colours, as the web: red, green, blue
static const unsigned char FC_COLOURS[8][3] = {
  {0, 0, 0}, {0x6a, 0x73, 0x7d}, {0x22, 0x86, 0x3a}, {0xd7, 0x3a, 0x49},
  {0xd7, 0x3a, 0x49}, {0x6f, 0x42, 0xc1}, {0x6f, 0x42, 0xc1}, {0x00, 0x5c, 0xc5}
};
static int fc_bold(int kind) { return kind == FC_KEYWORD || kind == FC_NAME || kind == FC_DEFINED; }
static int fc_italic(int kind) { return kind == FC_COMMENT; }
static int fc_underline(int kind) { return kind == FC_NAME || kind == FC_DEFINED; }

#endif

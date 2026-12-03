#!/usr/bin/env python3
# Copyright 2026 Luginfo10
#
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.
"""The icons of Lugforth, made from docs/images/lugforth_logo.png (96x96, 1 bit).

The drawing is enlarged by whole numbers only (each pixel becomes 2x2), so that it stays
sharp; the white around the circle becomes transparent, the white inside stays (the logo
reads on a dark page too). Writes:
  docs/images/lugforth_256.png        the AppImage icon: 192x192 in the middle of 256x256
  docs/pages/logo.png                 the website (header and favicon): 192x192
  docs/images/eforth.ico              the Windows icon: 16, 32, 48 (reduced), 96, 192
  ports/android/app/res/drawable-xhdpi/ic_launcher.png     96x96
  ports/android/app/res/drawable-xxxhdpi/ic_launcher.png   192x192
  ports/posix/sdl2_console.fs         the bitmap of `info` in the console window, between
                                      the lines `( logo: ...` and `( end of the logo )`
Needs Pillow. Usage: python3 attic/tools/make_logos.py
Kept for reference: the tool is now tools/make_logos.fs, in Lugforth (same pixels for the
enlarged pictures; its 16, 32, 48 of the icon are averages, not Lanczos, and the icon has
no 192).
"""
import os
import re
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
SRC = os.path.join(ROOT, 'docs/images/lugforth_logo.png')


def path(p):
  return os.path.join(ROOT, p)


def inside_ring(black, x, y, cx, cy):
  """True when a black pixel of the circle lies farther out on the ray from the center."""
  dx, dy = x - cx, y - cy
  n = int(max(abs(dx), abs(dy)) * 2) + 2
  for k in range(1, 60):
    px, py = int(round(x + dx * k / n)), int(round(y + dy * k / n))
    if not (0 <= px < len(black[0]) and 0 <= py < len(black)):
      return False
    if black[py][px]:
      return True
  return False


def load():
  """The logo as RGBA: black, white, and transparent outside the circle."""
  gray = Image.open(SRC).convert('L')
  w, h = gray.size
  black = [[gray.getpixel((x, y)) < 128 for x in range(w)] for y in range(h)]
  # the circle: its outer edge from the black pixels farthest out (its line has gaps of
  # one pixel, so a fill from the edges would leak inside)
  xs = [x for y in range(h) for x in range(w) if black[y][x]]
  ys = [y for y in range(h) for x in range(w) if black[y][x]]
  cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
  r = max(max(xs) - min(xs), max(ys) - min(ys)) / 2 + 0.5
  outside = [[not black[y][x] and (x - cx) ** 2 + (y - cy) ** 2 > (r - 1.5) ** 2 and
              not inside_ring(black, x, y, cx, cy) for x in range(w)] for y in range(h)]
  img = Image.new('RGBA', (w, h))
  for y in range(h):
    for x in range(w):
      img.putpixel((x, y), (0, 0, 0, 0) if outside[y][x] else
                   (0, 0, 0, 255) if black[y][x] else (255, 255, 255, 255))
  return img, black


def times(img, n):
  return img.resize((img.width * n, img.height * n), Image.NEAREST)


def centered(img, size):
  canvas = Image.new('RGBA', (size, size), (0, 0, 0, 0))
  canvas.paste(img, ((size - img.width) // 2, (size - img.height) // 2))
  return canvas


def forth_bitmap(black):
  """One line per row: hex-row and the bits of the row in hex, 1 for black."""
  lines = []
  for row in black:
    bits = ''.join('1' if b else '0' for b in row)
    lines.append('hex-row ' + ''.join('%X' % int(bits[i:i + 4], 2) for i in range(0, len(bits), 4)))
  return lines


def main():
  img, black = load()
  x2 = times(img, 2)
  centered(x2, 256).save(path('docs/images/lugforth_256.png'), optimize=True)
  x2.save(path('docs/pages/logo.png'), optimize=True)
  for folder, im in (('drawable-xhdpi', img), ('drawable-xxxhdpi', x2)):
    os.makedirs(path('ports/android/app/res/' + folder), exist_ok=True)
    im.save(path('ports/android/app/res/%s/ic_launcher.png' % folder), optimize=True)
  small = [img.resize((s, s), Image.LANCZOS) for s in (16, 32, 48)]
  x2.save(path('docs/images/eforth.ico'), format='ICO', sizes=[(16, 16), (32, 32), (48, 48), (96, 96), (192, 192)],
          append_images=small + [img])
  con = path('ports/posix/sdl2_console.fs')
  text = open(con).read()
  begin = text.index('( logo: tools/make_logos')
  begin = text.index('\n', begin) + 1
  end = text.index('( end of the logo )')
  text = text[:begin] + '\n'.join(forth_bitmap(black)) + '\n' + text[end:]
  open(con, 'w').write(text)
  print('icons and the console bitmap written from', os.path.relpath(SRC, ROOT))


if __name__ == '__main__':
  main()

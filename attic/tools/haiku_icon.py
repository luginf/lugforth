#!/usr/bin/env python3
"""The Lugforth icon of Haiku, in its vector format (HVIF): writes lugforth.hvif.

Replaced by tools/make_logos.fs (the new logo, 2026.12.04.1); was ports/haiku/icon.py.
The drawing of the old logo (docs/images/lugforth_256.png before 2026.12.03.3): "Lug" over "4th" in DejaVu Sans Mono Bold on a dark
rounded square. Run it again only to change the icon: the result is in the repository, so that
building the package needs neither fontTools nor the font. Usage: icon.py [font.ttf]
"""
import math, os, sys
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen

FONT = sys.argv[1] if len(sys.argv) > 1 else '/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf'
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'ports', 'haiku', 'lugforth.hvif')
S = 64 / 256   # the icon is 64 units wide, the drawing it copies 256 pixels

class Flat(BasePen):
    """The contours of a glyph as polygons: each curve cut in a few straight lines."""
    def __init__(self, glyphs):
        super().__init__(glyphs)
        self.paths, self.cur = [], []
    def _moveTo(self, p): self.cur = [p]
    def _lineTo(self, p): self.cur.append(p)
    def _qCurveToOne(self, c, p):
        a = self.cur[-1]
        for k in range(1, 5):
            t = k / 4
            self.cur.append(tuple((1-t)**2*a[i] + 2*(1-t)*t*c[i] + t*t*p[i] for i in (0, 1)))
    def _curveToOne(self, c, d, p):
        a = self.cur[-1]
        for k in range(1, 5):
            t = k / 4
            self.cur.append(tuple((1-t)**3*a[i] + 3*(1-t)**2*t*c[i] + 3*(1-t)*t*t*d[i] + t**3*p[i] for i in (0, 1)))
    def _closePath(self):
        if self.cur[-1] == self.cur[0]: self.cur.pop()
        self.paths.append(self.cur)
        self.cur = []

font = TTFont(FONT)
glyphs, cmap = font.getGlyphSet(), font.getBestCmap()

def word(text, box):
    """The polygons of text, stretched to box (left, top, right, bottom in pixels of the drawing)."""
    pen, x = Flat(glyphs), 0
    paths = []
    for ch in text:
        g = glyphs[cmap[ord(ch)]]
        pen.paths = []
        g.draw(pen)
        paths += [[(px + x, py) for px, py in p] for p in pen.paths]
        x += g.width
    xs = [p[0] for path in paths for p in path]
    ys = [p[1] for path in paths for p in path]
    l, t, r, b = box
    return [[((l + (px - min(xs)) * (r - l) / (max(xs) - min(xs))) * S,
              (t + (max(ys) - py) * (b - t) / (max(ys) - min(ys))) * S) for px, py in p] for p in paths]

def rounded(l, t, r, b, radius):
    pts = []
    for cx, cy, start in ((r-radius, t+radius, -90), (r-radius, b-radius, 0),
                          (l+radius, b-radius, 90), (l+radius, t+radius, 180)):
        for k in range(9):
            a = math.radians(start + k * 90 / 8)
            pts.append(((cx + radius * math.cos(a)) * S, (cy + radius * math.sin(a)) * S))
    return pts

def coord(v):
    if v == int(v) and -32 <= v <= 95:
        return bytes([int(v) + 32])
    n = round((v + 128) * 102)
    return bytes([0x80 | (n >> 8), n & 255])

layers = [((24, 30, 44), [rounded(8, 8, 249, 249, 48)]),
          ((240, 240, 240), word('Lug', (55, 65, 205, 151))),
          ((120, 200, 120), word('4th', (50, 137, 204, 208)))]

data = bytearray(b'ncif')
data.append(len(layers))                       # styles
for rgb, _ in layers:
    data += bytes([3, *rgb])                   # a plain colour without alpha
allpaths = [p for _, paths in layers for p in paths]
data.append(len(allpaths))                     # paths
for p in allpaths:
    assert len(p) < 256
    data += bytes([(1 << 1) | (1 << 3), len(p)])   # closed, no curves
    for x, y in p:
        data += coord(x) + coord(y)
data.append(len(layers))                       # shapes
n = 0
for i, (_, paths) in enumerate(layers):
    data += bytes([10, i, len(paths), *range(n, n + len(paths)), 0])
    n += len(paths)
open(OUT, 'wb').write(data)
print(OUT, len(data), 'bytes')

#!/usr/bin/env python3
# Copyright 2026 Luginfo10
# https://luginf.github.io/lugforth/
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
"""A textured OBJ whose picture is a palette of colors, made into an OBJ with plain colors.

    python3 tools/obj_bake.py model.obj colormap.png out-name "credit line" [swatch]

writes out-name.obj and out-name.mtl: each face takes the color of the picture at
the middle of its texture coordinates, as a material with a Kd. `swatch` is for a
palette of swatches that many pixels wide, plain on the left and shaded on the
right (Kenney's are 64): the plain color of the swatch is taken, so that a wall
cut in many triangles stays of one color. Needs Pillow."""

import os
import sys

from PIL import Image


def main(source, picture, out, credit, swatch=0):
    image = Image.open(picture).convert('RGB')
    width, height = image.size
    vertices, normals, uvs, faces = [], [], [], []
    for line in open(source, encoding='utf-8', errors='replace'):
        words = line.split()
        if not words:
            continue
        if words[0] == 'v':
            vertices.append(words[1:4])
        elif words[0] == 'vn':
            normals.append(words[1:4])
        elif words[0] == 'vt':
            uvs.append((float(words[1]), float(words[2])))
        elif words[0] == 'f':
            faces.append([[int(x) if x else 0 for x in (c + '//').split('/')[:3]] for c in words[1:]])

    def color(face):
        u = sum(uvs[c[1] - 1][0] for c in face) / len(face)
        v = sum(uvs[c[1] - 1][1] for c in face) / len(face)
        x = min(width - 1, int(u % 1.0 * width))
        if swatch:
            x = x // swatch * swatch + swatch // 4
        y = min(height - 1, int((1.0 - v % 1.0) % 1.0 * height))
        # steps of 8: the shades of one swatch become one material
        return tuple(min(255, (p + 4) // 8 * 8) for p in image.getpixel((x, y)))

    painted = sorted(((color(f), f) for f in faces), key=lambda p: p[0])
    colors = sorted(set(c for c, f in painted))
    number = {c: '%02x%02x%02x' % c for c in colors}

    def short(text):
        return ('%.4f' % float(text)).rstrip('0').rstrip('.')

    name = os.path.basename(out)
    with open(out + '.mtl', 'w') as mtl:
        mtl.write('# %s\n' % credit)
        for c in colors:
            mtl.write('newmtl c%s\nKd %.4f %.4f %.4f\n' % ((number[c],) + tuple(p / 255 for p in c)))
    with open(out + '.obj', 'w') as obj:
        obj.write('# %s\nmtllib %s.mtl\n' % (credit, name))
        for v in vertices:
            obj.write('v %s\n' % ' '.join(short(x) for x in v))
        for n in normals:
            obj.write('vn %s\n' % ' '.join(short(x) for x in n))
        last = None
        for c, face in painted:
            if c != last:
                obj.write('usemtl c%s\n' % number[c])
                last = c
            obj.write('f %s\n' % ' '.join('%d//%d' % (k[0], k[2]) for k in face))
    print('%s: %d vertices, %d faces, %d colors' % (name, len(vertices), len(faces), len(colors)))
    for axis in range(3):
        values = [float(v[axis]) for v in vertices]
        print('  axis %s: %.3f .. %.3f' % ('xyz'[axis], min(values), max(values)))


if __name__ == '__main__':
    if len(sys.argv) not in (5, 6):
        sys.exit(__doc__)
    main(*sys.argv[1:5], swatch=int(sys.argv[5]) if len(sys.argv) == 6 else 0)

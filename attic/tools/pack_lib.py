#!/usr/bin/env python3
"""Packs lib/*.fs (no tests) into a zip the lib-needs of lugforth reads: entries stored, flat names.

Kept as a reference and for comparison: tools/pack_lib.fs (standard Forth) replaced it, and
writes other bytes only in the order of the files (this one sorts them, the Forth one follows
lib/MANIFEST).

  python3 attic/tools/pack_lib.py lugforth-lib.zip                 the zip, to put beside lugforth
  python3 attic/tools/pack_lib.py lugforth-full --glue lugforth    a copy of lugforth with the zip glued to its end
"""
import argparse, glob, io, os, shutil, zipfile

ap = argparse.ArgumentParser()
ap.add_argument('out')
ap.add_argument('--glue', metavar='EXE', help='copy this lugforth into OUT and append the zip')
ap.add_argument('--lib', default=os.path.join(os.path.dirname(__file__), '..', '..', 'lib'))
a = ap.parse_args()
names = sorted(f for f in glob.glob(os.path.join(a.lib, '*.fs')) if not f.endswith('_tests.fs'))
buf = io.BytesIO()
with zipfile.ZipFile(buf, 'w', zipfile.ZIP_STORED) as z:
    for n in names:
        z.write(n, os.path.basename(n))
if a.glue:   # the offsets stay relative to the start of the zip: lib-needs finds where it begins
    shutil.copyfile(a.glue, a.out)
    shutil.copymode(a.glue, a.out)
    f = open(a.out, 'ab')
else:
    f = open(a.out, 'wb')
f.write(buf.getvalue())
f.close()
print('%s: %d files' % (a.out, len(names)))

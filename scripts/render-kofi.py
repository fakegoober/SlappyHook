#!/usr/bin/env python3
"""makes Data/kofi.a8.gz, a cup with a heart drawn after ko-fi's mark, as a 256 x 256 alpha mask.

usage: scripts/render-kofi.py [preview.png]
"""
import gzip, math, os, sys
from PIL import Image, ImageChops, ImageDraw

OUT = 256
BIG = 2048
U = BIG / 32  # 32 units across
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")


def box(x0, y0, x1, y1):
    return [x0 * U, y0 * U, x1 * U, y1 * U]


cup = Image.new("L", (BIG, BIG), 0)
d = ImageDraw.Draw(cup)
# the handle, half of it behind the cup
d.rounded_rectangle(box(15, 7.5, 27.5, 19.5), radius=6 * U, fill=255)
d.rounded_rectangle(box(18.5, 11, 24, 16), radius=2.5 * U, fill=0)
# the cup
d.rounded_rectangle(box(3, 6, 22, 26), radius=6 * U, fill=255)
d.rounded_rectangle(box(3, 6, 22, 14), radius=1.5 * U, fill=255)

# the heart, cut out of the cup
heart = Image.new("L", (BIG, BIG), 0)
cx, cy, w = 12.5, 15.6, 9.0  # centre and width in units
pts = []
for i in range(720):
    t = i / 720 * math.tau
    x = 16 * math.sin(t) ** 3
    y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
    pts.append(((cx + x / 32 * w) * U, (cy - y / 32 * w) * U))
ImageDraw.Draw(heart).polygon(pts, fill=255)
img = ImageChops.subtract(cup, heart)

ink = img.crop(img.getbbox())
side = max(ink.size)
square = Image.new("L", (side, side), 0)
square.paste(ink, ((side - ink.width) // 2, (side - ink.height) // 2))
mask = square.resize((OUT, OUT), Image.BOX)
with open(os.path.join(root, "Data", "kofi.a8.gz"), "wb") as out, gzip.GzipFile(fileobj=out, mode="wb", mtime=0) as g:
    g.write(mask.tobytes())
if len(sys.argv) > 1:
    mask.save(sys.argv[1])
print(f"ink {ink.size}, mask {OUT} x {OUT}")

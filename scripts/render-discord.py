#!/usr/bin/env python3
"""makes Data/discord.a8.gz, the discord logo as a 256 x 256 alpha mask.

from Font Awesome Free brands (CC BY 4.0), taken out of an installed Nerd Font (fa-discord, U+F1FF).
usage: scripts/render-discord.py [font file]
"""
import glob, gzip, os, sys
from PIL import Image, ImageDraw, ImageFont

OUT = 256
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
font = sys.argv[1] if len(sys.argv) > 1 else sorted(glob.glob("/usr/share/fonts/**/*NerdFont-Regular.ttf", recursive=True))[0]
big = 2048
f = ImageFont.truetype(font, big)
img = Image.new("L", (big * 2, big * 2), 0)
ImageDraw.Draw(img).text((big // 2, big // 2), "", font=f, fill=255)
ink = img.crop(img.getbbox())
side = max(ink.size)
square = Image.new("L", (side, side), 0)
square.paste(ink, ((side - ink.width) // 2, (side - ink.height) // 2))
mask = square.resize((OUT, OUT), Image.BOX)
with open(os.path.join(root, "Data", "discord.a8.gz"), "wb") as out, gzip.GzipFile(fileobj=out, mode="wb", mtime=0) as g:
    g.write(mask.tobytes())
print(f"{font}: ink {ink.size}, mask {OUT} x {OUT}")

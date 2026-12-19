#!/usr/bin/env python3
"""makes Data/dps-<name>.a8.gz from Data/dps/*.svg, the icons on the dps buttons as 256 x 256 alpha masks.

needs rsvg-convert and Pillow.
"""
import glob, gzip, io, os, re, subprocess
from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = 256


def melons(svg):
    """twemoji's melon in one colour with its stripes cut out, twice, the front one half over the back one"""
    def render(body, stripes, stem):
        out = svg.replace("#a6d388", body).replace("#77b255", stripes).replace("#5c913b", stem)
        out = re.sub(r'width="[^"]*" height="[^"]*"', 'width="36" height="36"', out, count=1)
        png = subprocess.run(["rsvg-convert", "-w", "1024", "-h", "1024", "-b", "#000000"], input=out.encode(),
                             stdout=subprocess.PIPE, check=True).stdout
        return Image.open(io.BytesIO(png)).convert("L")
    whole, stripes = render("#ffffff", "#ffffff", "#ffffff"), render("#000000", "#ffffff", "#000000")
    box = whole.getbbox()
    whole, stripes = whole.crop(box), stripes.crop(box)
    inside = whole.filter(ImageFilter.MinFilter(41))
    one = ImageChops.subtract(whole, ImageChops.multiply(stripes, inside))
    w, h = one.size
    off = w // 2
    back, front = Image.new("L", (w + off, h), 0), Image.new("L", (w + off, h), 0)
    back.paste(one, (0, 0))
    front.paste(one, (off, 0))
    solid = Image.new("L", front.size, 0)
    solid.paste(whole, (off, 0))
    gap = solid.filter(ImageFilter.MaxFilter(21))
    return ImageChops.lighter(ImageChops.subtract(back, gap), front)
data = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Data")
for path in sorted(glob.glob(os.path.join(data, "dps", "*.svg"))):
    name = os.path.splitext(os.path.basename(path))[0]
    svg = open(path).read()
    svg = re.sub(r'<path d="M0 0h512v512H0z"[^>]*/>', "", svg)   # the black square game-icons.net puts behind it
    png = subprocess.run(["rsvg-convert", "-w", "2048", "-h", "2048"], input=svg.encode(), stdout=subprocess.PIPE, check=True).stdout
    img = Image.open(io.BytesIO(png)).getchannel("A")
    if name == "melons":
        img = melons(svg)
    if name == "eggplant":
        # only an outline, so fill the body and keep a gap to the leaf. reads better at button size
        def holes(m):
            around = Image.new("L", (m.width + 2, m.height + 2), 0)
            around.paste(m.point(lambda v: 255 if v > 127 else 0), (1, 1))
            ImageDraw.floodfill(around, (0, 0), 128)
            return around.crop((1, 1, m.width + 1, m.height + 1)).point(lambda v: 255 if v == 0 else 0)
        small = img.resize((512, 512), Image.BOX)
        leaf = small.filter(ImageFilter.MinFilter(45)).filter(ImageFilter.MaxFilter(45))   # whatever is thicker than the outline
        whole = ImageChops.lighter(small, holes(small).filter(ImageFilter.MaxFilter(5)))
        body = ImageChops.subtract(whole, leaf.filter(ImageFilter.MaxFilter(43)))
        img = ImageChops.lighter(body, ImageChops.darker(leaf, small)).resize(img.size, Image.BICUBIC)
    ink = img.crop(img.getbbox())
    side = max(ink.size)
    square = Image.new("L", (side, side), 0)
    square.paste(ink, ((side - ink.width) // 2, (side - ink.height) // 2))
    with open(os.path.join(data, f"dps-{name}.a8.gz"), "wb") as out, gzip.GzipFile(fileobj=out, mode="wb", mtime=0) as g:
        g.write(square.resize((OUT, OUT), Image.BOX).tobytes())
    print(f"{name}: ink {ink.size}")

"""pairs.py <out.jpg> <width> <columns> <picture> ... : a small sheet, names on it"""
import sys
from PIL import Image, ImageDraw
out, w, cols, names = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4:]
ims = []
for n in names:
    im = Image.open(n).convert("RGB"); im = im.resize((w, im.height * w // im.width))
    ImageDraw.Draw(im).text((6, 6), n.replace("\\", "/").split("/")[-1], fill="yellow"); ims.append(im)
h = max(i.height for i in ims)
s = Image.new("RGB", (w * cols, h * -(-len(ims) // cols)))
for i, im in enumerate(ims): s.paste(im, (i % cols * w, i // cols * h))
s.save(out, quality=80)

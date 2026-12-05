"""python -I tools/make_icon.py
Draws release/icon.png (256x256) with code alone: a ceiling spike trap over a simple turret on its stand, crossed out by a "no" sign."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
K = 4  # drawn 4 times bigger, then shrunk, so the edges are smooth
N = 256 * K
s = lambda *v: [x * K for x in v]
im = Image.new("RGB", (N, N), (13, 16, 20))
d = ImageDraw.Draw(im)
for i in range(0, N, 32 * K):  # a faint grid
    d.line([(i, 0), (i, N)], fill=(24, 30, 37), width=K)
    d.line([(0, i), (N, i)], fill=(24, 30, 37), width=K)

METAL, DARK, TEAL, RED = (150, 160, 170), (90, 98, 108), (64, 214, 196), (232, 86, 72)
# the stand: a tripod
d.line(s(128, 150, 92, 212), fill=DARK, width=9 * K)
d.line(s(128, 150, 164, 212), fill=DARK, width=9 * K)
d.line(s(128, 150, 128, 214), fill=DARK, width=9 * K)
d.rectangle(s(116, 138, 140, 156), fill=METAL)
# the body and the barrel
d.rounded_rectangle(s(84, 92, 160, 140), radius=10 * K, fill=METAL)
for y in (98, 120):  # two barrels
    d.rectangle(s(158, y, 214, y + 10), fill=METAL)
    d.rectangle(s(208, y - 3, 218, y + 13), fill=DARK)
# a spike roof trap above it: a plate with spikes pointing down
d.rectangle(s(70, 50, 186, 60), fill=DARK)
for x in range(74, 184, 14):
    d.polygon([((x) * K, 60 * K), ((x + 10) * K, 60 * K), ((x + 5) * K, 80 * K)], fill=METAL)
# its sensor light
d.ellipse(s(98, 104, 120, 126), fill=TEAL)
# the "no" sign over it
d.ellipse(s(26, 26, 230, 230), outline=RED, width=16 * K)
d.line(s(56, 56, 200, 200), fill=RED, width=16 * K)
os.makedirs(os.path.join(ROOT, "release"), exist_ok=True)
out = os.path.join(ROOT, "release", "icon.png")
im.resize((256, 256), Image.LANCZOS).save(out)
print("saved", out, os.path.getsize(out), "bytes")

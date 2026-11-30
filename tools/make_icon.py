"""python -I tools/make_icon.py
Draws release/icon.png (256x256) with code alone: a box that's been turned inside out (dashed, with a minus sign), an
arrow, then the same box the right way round (solid, with a plus sign)."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
K = 4  # drawn 4 times bigger, then shrunk, so the edges are smooth
N = 256 * K
im = Image.new("RGB", (N, N), (13, 16, 20))
d = ImageDraw.Draw(im)
for i in range(0, N, 32 * K):  # a faint grid, like an editor's
    d.line([(i, 0), (i, N)], fill=(24, 30, 37), width=K)
    d.line([(0, i), (N, i)], fill=(24, 30, 37), width=K)


def line(a, b, colour, dashed):
    a = [v * K for v in a]; b = [v * K for v in b]
    if not dashed:
        d.line([tuple(a), tuple(b)], fill=colour, width=5 * K)
        for x, y in (a, b): d.ellipse([x - 2.5 * K, y - 2.5 * K, x + 2.5 * K, y + 2.5 * K], fill=colour)
        return
    far = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5
    dash = 11 * K; n = max(1, int(far // dash))
    for i in range(0, n + 1, 2):
        s, e = i * dash / far, min(1, (i + 1) * dash / far)
        if s < 1: d.line([(a[0] + (b[0] - a[0]) * s, a[1] + (b[1] - a[1]) * s), (a[0] + (b[0] - a[0]) * e, a[1] + (b[1] - a[1]) * e)], fill=colour, width=5 * K)


def box(x, y, w, h, dx, dy, colour, dashed):
    front = [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]
    back = [(p + dx, q - dy) for p, q in front]
    for f in (back, front):
        for i in range(4): line(f[i], f[(i + 1) % 4], colour, dashed)
    for p, q in zip(front, back): line(p, q, colour, dashed)
    return x + w / 2, y + h / 2


def sign(x, y, colour, plus):
    r, t = 15, 4
    d.rectangle([(x - r) * K, (y - t) * K, (x + r) * K, (y + t) * K], fill=colour)
    if plus: d.rectangle([(x - t) * K, (y - r) * K, (x + t) * K, (y + r) * K], fill=colour)


RED, GREEN, WHITE = (232, 86, 72), (104, 226, 128), (225, 232, 238)
sign(*box(42, 40, 72, 72, -22, 18, RED, True), RED, False)
sign(*box(134, 152, 78, 78, 24, 20, GREEN, False), GREEN, True)
# the arrow between them
line((128, 96), (172, 96), WHITE, False); line((172, 96), (172, 112), WHITE, False)
d.polygon([(160 * K, 108 * K), (184 * K, 108 * K), (172 * K, 124 * K)], fill=WHITE)
os.makedirs(os.path.join(ROOT, "release"), exist_ok=True)
out = os.path.join(ROOT, "release", "icon.png")
im.resize((256, 256), Image.LANCZOS).save(out)
print("saved", out, os.path.getsize(out), "bytes")

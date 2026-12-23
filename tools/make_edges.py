"""
Draws the block edge pictures in the colours of the ground tiles.
Usage: python3 -I make_edges.py <assets_dir>
edges.png: one row per ground kind (village, sea, mangrove, coral), 64 px tiles.
  columns 0-3  right side of a block, four variants      columns 4-7  the same for the surface tile (below the grass)
  columns 8-11 underside of a block, four variants
The block edge runs through the middle of every tile, so half of the picture covers the block and half sticks out.
The left side is the right side mirrored.
"""
import random, sys
from pathlib import Path
import numpy as np
from PIL import Image

N = 32                                  # drawn at 32 px, saved at 64 px, to match the size of the tile art pixels
NAVY = np.array((22, 28, 92))
# stone palettes (dark to light) and accent colours
KINDS = [
    dict(tones=[(176, 104, 78), (214, 140, 84), (236, 172, 102), (250, 202, 134)], accent=[(150, 142, 170), (188, 182, 204), (222, 216, 230)], chance=.22),
    dict(tones=[(76, 98, 186), (98, 128, 208), (126, 156, 224), (164, 190, 238)], accent=[(196, 160, 170), (236, 206, 176), (252, 232, 200)], chance=.10),
    dict(tones=[(70, 46, 62), (104, 66, 62), (140, 86, 62), (178, 114, 72)], accent=[(52, 120, 74), (94, 168, 70), (156, 210, 88)], chance=.30),
    dict(tones=[(74, 60, 178), (96, 82, 208), (120, 110, 226), (152, 148, 240)], accent=[(196, 58, 160), (238, 96, 178), (252, 156, 206)], chance=.30),
]


def lump(img, cx, cy, rx, ry, tones, rng, inside, point=0.0):
    """A shaded stone; the rim is dark outside the block and soft inside it. point > 0 narrows it towards the bottom."""
    y, x = np.mgrid[0:img.shape[0], 0:img.shape[1]] + 0.5
    v = (y - cy) / ry
    width = rx * (1 - point * np.clip(v, 0, 1) ** 1.3 * 0.75)
    ang = np.arctan2(v, (x - cx) / width)
    p1, p2 = rng.uniform(0, 6.3), rng.uniform(0, 6.3)
    r = np.hypot((x - cx) / width, v) / (1 + 0.05 * np.sin(3 * ang + p1) + 0.04 * np.sin(5 * ang + p2))
    body = r < 1
    rim = body & (r > 1 - 1.35 / min(rx, ry))
    light = -0.55 * (x - cx) / rx - 0.8 * v + 0.12 * np.sin(x * 1.7 + p1) * np.sin(y * 1.3 + p2)
    shade = np.digitize(light, (-0.45, 0.12, 0.62))
    col = np.array(tones)[np.minimum(shade, len(tones) - 1)]
    img[body] = np.dstack([col, np.full(shade.shape, 255)])[body]
    img[rim] = (*NAVY, 255)
    img[rim & inside(x, y)] = (*(np.array(tones[0]) * 0.86).astype(int), 255)


def side(kind, seed, surface):
    """Right side: the block is on the left half."""
    rng = random.Random(seed)
    img = np.zeros((N, N, 4), np.uint8)
    y = 7.0 if surface else 0.0
    sizes = {0: (19, 13), 1: (9, 23), 2: (15, 17), 3: (22, 10)}[seed % 4]
    scale = (N - y) / sum(sizes)
    spots = []
    for h in sizes:
        h *= scale
        spots.append((y + h / 2, h / 2 + 1.0))
        y += h
    for cy, ry in sorted(spots, key=lambda s: s[1]):
        use = kind['accent'] if rng.random() < kind['chance'] else kind['tones']
        rx = min(ry * rng.uniform(0.95, 1.25), 9.5)
        cy = min(max(cy, ry), N - ry)
        lump(img, 16.5 - rx * 0.42 + rng.uniform(-0.8, 0.8), cy, rx, ry, use, rng, lambda x, y: x < 14)
    return img


def under(kind, seed):
    """Underside: the block is on the upper half, rounded stones hang down."""
    rng = random.Random(seed + 50)
    img = np.zeros((N, N, 4), np.uint8)
    sizes = {0: (19, 13), 1: (10, 22), 2: (17, 15), 3: (8, 14, 10)}[seed % 4]
    x = 0.0
    spots = []
    for w in sizes:
        spots.append((x + w / 2, w / 2 + 1.0))
        x += w
    for cx, rx in sorted(spots, key=lambda s: s[1]):
        use = kind['accent'] if rng.random() < kind['chance'] else kind['tones']
        cx = min(max(cx, rx), N - rx)
        lump(img, cx, 15.5 - rx * 0.2 + rng.uniform(-1, 1), rx, min(rx * rng.uniform(0.95, 1.3), 12), use, rng, lambda x, y: y < 14, 0.35)
    return img


def row(atlas, m, kind):
    """One row of the edge atlas: four sides, four surface sides, four undersides."""
    cells = [side(kind, m * 100 + k, False) for k in range(4)] + [side(kind, m * 100 + k, True) for k in range(4)] + [under(kind, m * 100 + k) for k in range(4)]
    for c, img in enumerate(cells):
        atlas.paste(Image.fromarray(img, 'RGBA').resize((64, 64), Image.NEAREST), (c * 64, m * 64))


if __name__ == '__main__':
    atlas = Image.new('RGBA', (12 * 64, 4 * 64))
    for m, kind in enumerate(KINDS): row(atlas, m, kind)
    atlas.save(Path(sys.argv[1]) / 'tiles/edges.png')

"""The arch of cooled lava the volcano lizard hangs from, laid out of zone 3's ground tiles. Usage: python3 make_lizard_arch.py <project>"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(sys.argv[1])
LAVA = 12                                                   # first row of the volcano's own block in the sheet
SIZE = 64                                                   # a tile in the sheet; drawn at a quarter
tiles = Image.open(ROOT / 'assets/tiles/ground_3.png').convert('RGBA')
edges = Image.open(ROOT / 'assets/tiles/edges_3.png').convert('RGBA')
tile = lambda x, row: tiles.crop((x % 8 * SIZE, row * SIZE, (x % 8 + 1) * SIZE, (row + 1) * SIZE))

WIDE, TALL, THICK = 34, 12, 4                               # tiles: the roof reaches from 12 to 7.5 tiles above the floor
arch = Image.new('RGBA', (WIDE * SIZE, TALL * SIZE))
inside = np.zeros((TALL, WIDE), bool)
inside[:THICK] = True
inside[:, :2] = inside[:, -2:] = True
for y, x in np.argwhere(inside):
    arch.alpha_composite(tile(x, LAVA + 2 + y % 4), (x * SIZE, y * SIZE))
half = SIZE // 2
rough = np.random.default_rng(3)
bottom = np.repeat(THICK * SIZE + rough.integers(-1, 7, WIDE * SIZE // 16) * 4 + half - 8, 16)
data = np.array(arch)
fill = np.array(arch.crop((0, SIZE, WIDE * SIZE, 2 * SIZE)))
data[THICK * SIZE:THICK * SIZE + SIZE] = np.where(np.arange(THICK * SIZE, THICK * SIZE + SIZE)[:, None, None] < bottom[None, :, None], fill, data[THICK * SIZE:THICK * SIZE + SIZE])
solid = data[..., 3] > 0
near = solid.copy()
for shift, axis in ((4, 0), (-4, 0), (4, 1), (-4, 1)):
    near &= np.roll(solid, shift, axis)
data[solid & ~near] = (38, 22, 44, 255)                     # the same dark outline the blocks have
data[..., :3] = (data[..., :3] * .72 + np.array([60, 34, 56]) * .16).astype(np.uint8)
Image.fromarray(data).save(ROOT / 'assets/sprites/boss/lizard_arch.png')

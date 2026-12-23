"""
Final boss art. Cuts the figures out of the source GIFs and pictures, and draws the tentacle.
Usage: python3 -I make_boss.py <assets_dir>     (reads sprites/boss/source, writes sprites/boss)
Figures are saved at their real pixel size, facing right. Strips hold FRAMES equal cells side by side.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.cluster.vq import kmeans2

OUT = Path(sys.argv[1]) / 'sprites/boss'
SRC = OUT / 'source'
FRAMES = 12
# name: file, screen px per art px, length of one cycle in GIF frames
GIFS = {'cloak_walk': ('cloak_walk_v2.gif', 4, 24), 'cloak_float': ('cloak_float_v2.gif', 4, 72),
        'armor_walk': ('armor_walk_v2.gif', 5, 24), 'armor_float': ('armor_float_v2.gif', 5, 72)}
KRAKEN_WIDTH, KRAKEN_COLOURS = 480, 26


def code(a):
    a = a.astype(np.int64)
    return a[..., 0] << 16 | a[..., 1] << 8 | a[..., 2]


def strip(name, file, block, cycle):
    gif = Image.open(SRC / file)
    frames = []
    for k in range(gif.n_frames):
        gif.seek(k)
        frames.append(np.array(gif.convert('RGB'))[block // 2::block, block // 2::block])
    frames = np.stack(frames)
    colours = code(frames)
    m = frames.shape[2] // 9                                # the figure never reaches the side margins
    sky = np.unique(np.concatenate([colours[:, :, :m], colours[:, :, -m:]], 2))
    blue = np.array([c for c in sky if (c & 255) - (c >> 16) > 25])
    cut = []
    for k in range(0, cycle, cycle // FRAMES):
        lab, _ = ndi.label(np.isin(colours[k], sky))
        rim = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
        back = np.isin(lab, rim[rim > 0])
        holes, n = ndi.label(np.isin(colours[k], blue) & ~back)   # sky seen between the arms and legs
        size = ndi.sum(holes > 0, holes, range(n + 1))
        back |= size[holes] >= 5
        parts, n = ndi.label(~back, np.ones((3, 3)))
        size = ndi.sum(parts > 0, parts, range(n + 1))
        solid = size[parts] >= 30
        cut.append(np.dstack([frames[k] * solid[..., None], solid * 255]).astype(np.uint8))
    cut = np.stack(cut)
    ys, xs = np.nonzero(cut[..., 3].any(0))
    cut = cut[:, ys.min():ys.max() + 1, xs.min():xs.max() + 1, :][:, :, ::-1]
    cut = np.pad(cut, ((0, 0), (1, 0), (1, 1), (0, 0)))
    Image.fromarray(np.concatenate(list(cut), 1), 'RGBA').save(OUT / f'{name}.png')
    print(name, 'cell', cut.shape[2], 'x', cut.shape[1])


def reduced(rgb, solid, width, colours, seed=0):
    """Area average onto big pixels, then few colours."""
    h, w = solid.shape
    height = round(h * width / w)
    a = np.dstack([rgb * solid[..., None], solid * 255]).astype(np.uint8)
    small = np.array(Image.fromarray(a, 'RGBA').convert('RGBa').resize((width, height), Image.BOX).convert('RGBA'))
    on = small[..., 3] > 127
    px = small[on][:, :3].astype(float)
    pal, lab = kmeans2(px, colours, minit='++', seed=seed)
    small[on, :3] = pal[lab]
    small[..., 3] = on * 255
    small[~on] = 0
    return small


def human():
    rgb = np.array(Image.open(SRC / 'human.png').convert('RGB'))
    pale = rgb.min(-1) > 235
    lab, _ = ndi.label(pale)
    back = lab == lab[0, 0]
    solid = ~back
    for _ in range(4):                                      # pale rim left by the smooth upscaling
        solid &= ~(ndi.binary_dilation(~solid) & (rgb.min(-1) > 150))
    holes, n = ndi.label(rgb.min(-1) > 246)                 # white paper seen between the arm and the body
    size = ndi.sum(holes > 0, holes, range(n + 1))
    solid &= ~((size[holes] > 150) & (holes > 0))
    parts, n = ndi.label(solid, np.ones((3, 3)))
    size = ndi.sum(solid, parts, range(n + 1))
    solid &= size[parts] > 400
    ys, xs = np.nonzero(solid)
    box = np.s_[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    small = reduced(rgb[box], solid[box], round((xs.max() - xs.min()) / 6), 40)[:, ::-1]
    small = np.pad(small, ((1, 0), (1, 1), (0, 0)))
    Image.fromarray(small, 'RGBA').save(OUT / 'human.png')
    print('human', small.shape[1], 'x', small.shape[0])


def kraken():
    rgb = np.array(Image.open(SRC / 'kraken.png').convert('RGB'))
    lab, n = ndi.label(rgb.min(-1) > 222)
    size = ndi.sum(lab > 0, lab, range(n + 1))
    solid = ~((size[lab] > 2500) & (lab > 0))
    solid = ndi.binary_opening(solid, iterations=2)
    small = reduced(rgb, solid, KRAKEN_WIDTH, KRAKEN_COLOURS)
    small[..., :3] = (small[..., :3] * (0.80, 0.80, 0.86)).astype(np.uint8)
    Image.fromarray(small, 'RGBA').save(OUT / 'kraken.png')
    r, g, b = (small[..., i].astype(int) for i in range(3))
    dead = small.copy()
    grey = small[..., :3].mean(-1, keepdims=True)
    dead[..., :3] = (small[..., :3] * 0.45 + grey * (0.30, 0.32, 0.36)).astype(np.uint8)
    glow = (g > 120) & (b > 150) & (g - r > 45)             # the lights go out
    dead[glow, :3] = (22, 24, 40)
    rng = np.random.default_rng(4)
    on = small[..., 3] > 0
    for x, y, n in ((250, 60, 9), (300, 95, 11), (215, 170, 9), (330, 190, 10), (110, 60, 7), (420, 120, 9), (120, 250, 9), (380, 300, 8)):
        for branch in range(3):
            px, py, way = float(x), float(y), rng.uniform(0, 6.28)
            for step in range(n * 5):
                if step % 6 == 0: way += rng.uniform(-0.9, 0.9)
                px += np.cos(way); py += np.sin(way)
                for d in range(3 if step < n * 2 else 1):
                    i, j = int(py) + d, int(px)
                    if 0 <= i < dead.shape[0] and 0 <= j < dead.shape[1] and on[i, j]:
                        dead[i, j, :3] = (255, 150, 60) if d == 1 and step < n else (10, 9, 22)
    Image.fromarray(dead, 'RGBA').save(OUT / 'kraken_broken.png')
    ys, xs = np.nonzero(glow[60:150, 240:340])
    print('kraken', small.shape[1], 'x', small.shape[0])


def tentacle():
    """Hangs down from its base at the top; four frames of one wave."""
    H, W, cells = 420, 96, []
    for k in range(4):
        a = np.zeros((H, W, 4), np.uint8)
        yy, xx = np.mgrid[0:H, 0:W].astype(float)
        t = yy / H
        mid = W / 2 + np.sin(t * 5.2 + k * np.pi / 2) * 13 * t
        half = 27 * (1 - t) ** 0.62 + 4
        u = (xx - mid) / half
        on = (np.abs(u) <= 1) & (yy < H - 3)
        a[on] = (34, 42, 108, 255)
        a[on & (u > 0.30)] = (22, 27, 78, 255)
        a[on & (u > 0.72)] = (13, 16, 52, 255)
        a[on & (np.abs(u - 0.12) < 0.07)] = (78, 98, 190, 255)
        a[on & (u < -0.35)] = (112, 104, 200, 255)
        a[on & (u < -0.88)] = (76, 70, 160, 255)
        ring = (yy % 34 < 2) & on & (u > -0.35)             # armour plates
        a[ring] = (13, 16, 52, 255)
        lamp = (yy % 68 > 14) & (yy % 68 < 26) & (np.abs(u - 0.48) < 0.10) & (t < 0.85)
        a[lamp & on] = (60, 220, 255, 255)
        y = 12.0
        while y < H - 16:                                   # suckers
            row = int(y); c, h2 = mid[row, 0], half[row, 0]
            cx, rad = c - h2 * 0.64, max(2.0, h2 * 0.27)
            d = np.hypot(xx - cx, (yy - y) * 1.05)
            a[on & (d < rad)] = (172, 164, 240, 255)
            a[on & (d < rad * 0.45)] = (70, 62, 150, 255)
            y += rad * 2.5
        body = a[..., 3] > 0
        a[ndi.binary_dilation(body, iterations=2) & ~body] = (8, 9, 30, 255)
        cells.append(a)
    Image.fromarray(np.concatenate(cells, 1), 'RGBA').save(OUT / 'tentacle.png')
    print('tentacle cell', W, 'x', H)


if __name__ == '__main__':
    for n, spec in GIFS.items(): strip(n, *spec)
    human(); kraken(); tentacle()
